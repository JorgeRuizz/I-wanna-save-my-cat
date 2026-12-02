# -*- coding: utf-8 -*-
"""L2-18: la apertura de partida protegida, y lo que no pisa.

EL PEDIDO

  - "Protege temporalmente al jugador y al Centro mientras termina la
     presentacion de camara y durante los primeros segundos jugables."
  - "Al crear una partida nueva, empezar al terminar la seleccion de
     dificultad; al reanudar una ranura, empezar cuando se abre el gameplay
     cargado. Debe cubrir toda la animacion de camara y aniadir una gracia
     breve despues de que el gameplay quede disponible."
  - "Si la partida empieza pausada, el tiempo de proteccion no debe
     consumirse mientras el juego siga pausado."
  - "Las rutinas repetidas de inicializacion no deben alargarla
     indefinidamente."
  - "No escribir/restablecer `Health.IsInvulnerable` a ciegas si otra fuente
     ya la controla (...) el escudo inicial termina por su propia duracion y
     no borra una inmunidad de respawn, del lazo, de minijuego o de otra
     habilidad."

LO QUE SE MIDE

  1. Cuanto dura la proteccion en los dos caminos: partida nueva (hay cartel
     de dificultad) y ranura cargada (no lo hay).
  2. Que pasa si el juego arranca pausado.
  3. Que queda de `IsInvulnerable` al soltar, con y sin otra fuente puesta.
  4. Cuantas veces le pega una trampa de pinchos en la apertura.

  Controles: el viejo `ProtectPlayerUntilChosen` (solo el jugador, sin gracia,
  nada en una ranura cargada, y un `false` a ciegas al final) y una version
  que cuenta el tiempo durante la intro, pasados por LA MISMA medicion.

    python Tools/sim_inmunidad_apertura.py
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


OPEN = limpio(read('OpeningImmunity.cs'))
INTRO = limpio(read('LevelIntroSequence.cs'))
PROMPT = limpio(read('DifficultyPrompt.cs'))
IMM = limpio(read('RespawnImmunity.cs'))

fallos = []
controles = []


def check(ok, msg):
    if not ok:
        fallos.append(msg)


def control(ok, msg):
    """OK = el control FALLA la medicion."""
    if ok:
        controles.append(msg)
    else:
        fallos.append('CONTROL SIN DIENTES: ' + msg)


def constante(src, nombre):
    m = re.search(r'\b' + nombre + r'\s*=\s*([0-9.]+)f?\s*;', src)
    assert m, 'no esta ' + nombre
    return float(m.group(1))


DT = 1.0 / 60.0

GRACIA = constante(IMM, 'Seconds')
TOPE = constante(OPEN, 'MaxOpeningSeconds')

INTRO_CAMARA = 6.0        # lo que dura el paseo, para la medicion
CARTEL = 4.0              # lo que tarda el jugador en contestar la dificultad


# ======================================================================
# EL MODELO
# ======================================================================
class Salud(object):
    def __init__(self):
        self.invulnerable = False
        self.golpes = 0
        self.momentos = []
        self.viva = True

    def pinchar(self, t):
        if self.invulnerable or not self.viva:
            return
        self.golpes += 1
        self.momentos.append(t)

    def golpes_antes_de(self, limite):
        """Los pinchazos que entraron adentro de la ventana que se mide."""
        return len([m for m in self.momentos if m < limite])


class Escudo(object):
    """`OpeningImmunity`."""

    cuenta_en_apertura = False      # el control: gastar la ventana en la intro
    protege_centros = True
    restaura = True

    def __init__(self, salud):
        self.salud = salud
        self.restante = GRACIA
        self.apertura = 0.0
        self.tenia = salud.invulnerable
        self.tomado = True
        self.vivo = True

        salud.invulnerable = True

    def paso(self, dt, abriendo, otra_fuente=False):
        if not self.vivo:
            return

        if abriendo:
            self.apertura += dt

            if self.cuenta_en_apertura:
                self.restante -= dt

            if self.apertura < TOPE and self.restante > 0.0:
                self.salud.invulnerable = True
                return

            if self.apertura < TOPE:
                self.soltar(otra_fuente)
                return

        self.restante -= dt

        if self.restante > 0.0:
            self.salud.invulnerable = True
            return

        self.soltar(otra_fuente)

    def soltar(self, otra_fuente=False):
        if not self.vivo:
            return

        self.vivo = False

        if self.restaura:
            self.salud.invulnerable = self.tenia or otra_fuente
        else:
            self.salud.invulnerable = False


class Viejo(Escudo):
    """El control: `ProtectPlayerUntilChosen`.

    Se sostiene hasta que se contesta la dificultad y ahi escribe `false`.
    Sin gracia, y en una ranura cargada (donde ya hay dificultad elegida) no
    se prende nunca.
    """

    restaura = False
    protege_centros = False

    def paso(self, dt, abriendo, otra_fuente=False):
        if not self.vivo:
            return

        if abriendo:
            self.salud.invulnerable = True
            return

        self.soltar(otra_fuente)


class Gastador(Escudo):
    cuenta_en_apertura = True


def escena(clase=Escudo, nueva=True, pausa_hasta=0.0, otra_fuente_desde=None,
           segundos=30.0):
    """Arranca la partida; una trampa de pinchos pica cada 0.4 s."""
    salud = Salud()

    # El viejo escudo no existia en una ranura cargada: no habia cartel de
    # dificultad que contestar, asi que `ProtectPlayerUntilChosen` salia por
    # el `if (GameDifficulty.HasChosen) return;`.
    if clase is Viejo and not nueva:
        escudo = None
        salud.invulnerable = False
    else:
        escudo = clase(salud)

    t = 0.0
    reloj = 0.0
    libre_en = None
    otra = False

    while t < segundos:
        pausado = t < pausa_hasta

        # La apertura: la pantalla de partidas y el paseo de camara siempre;
        # el cartel de dificultad solo en una partida nueva.
        fin_intro = pausa_hasta + INTRO_CAMARA
        fin_cartel = fin_intro + (CARTEL if nueva else 0.0)
        abriendo = t < fin_cartel

        if otra_fuente_desde is not None and t >= otra_fuente_desde:
            otra = True

        # LA PAUSA NO CORRE EL RELOJ: `Time.deltaTime` vale 0.
        paso = 0.0 if pausado else DT

        if escudo is not None:
            escudo.paso(paso, abriendo, otra)

        if not pausado:
            reloj -= DT
            if reloj <= 0.0:
                reloj = 0.4
                salud.pinchar(t)

        if libre_en is None and t > 0.0 and not salud.invulnerable:
            libre_en = t

        t += DT

    return salud, libre_en


# ======================================================================
# 1. LOS DOS CAMINOS
# ======================================================================
print('--- el mago nace sobre una trampa de pinchos ---')
print('     el paseo de camara dura %.1f s y contestar el cartel %.1f s'
      % (INTRO_CAMARA, CARTEL))
print('')
print('     %-34s %-18s %s' % ('camino', 'protegido hasta',
                               'pinchazos en la ventana'))

nueva, fin_nueva = escena(nueva=True)
cargada, fin_cargada = escena(nueva=False)

print('     %-34s %-18s %d' % ('partida nueva', '%.1f s' % fin_nueva,
                               nueva.golpes_antes_de(INTRO_CAMARA + CARTEL + GRACIA)))
print('     %-34s %-18s %d' % ('ranura cargada', '%.1f s' % fin_cargada,
                               cargada.golpes_antes_de(INTRO_CAMARA + GRACIA)))

check(abs(fin_nueva - (INTRO_CAMARA + CARTEL + GRACIA)) < 0.2,
      'la partida nueva queda libre a los %.1f y la ventana tendria que '
      'cerrar a los %.1f' % (fin_nueva, INTRO_CAMARA + CARTEL + GRACIA))
check(abs(fin_cargada - (INTRO_CAMARA + GRACIA)) < 0.2,
      'la ranura cargada queda libre a los %.1f y tendria que cerrar a los '
      '%.1f' % (fin_cargada, INTRO_CAMARA + GRACIA))
VENTANA_NUEVA = INTRO_CAMARA + CARTEL + GRACIA
VENTANA_CARGADA = INTRO_CAMARA + GRACIA

check(nueva.golpes_antes_de(VENTANA_NUEVA) == 0,
      'en una partida nueva cobra %d pinchazos adentro de la ventana'
      % nueva.golpes_antes_de(VENTANA_NUEVA))
check(cargada.golpes_antes_de(VENTANA_CARGADA) == 0,
      'en una ranura cargada cobra %d pinchazos adentro de la ventana'
      % cargada.golpes_antes_de(VENTANA_CARGADA))
print('')
print('     los dos caminos cubren la camara MAS %.0f s de gracia jugable   OK'
      % GRACIA)

# El control: el escudo viejo.
viejo_nueva, fin_viejo_nueva = escena(Viejo, nueva=True)
viejo_cargada, fin_viejo_cargada = escena(Viejo, nueva=False)

print('')
print('     el viejo `ProtectPlayerUntilChosen`:')
print('     %-34s %-18s %d' % ('  partida nueva', '%.1f s' % fin_viejo_nueva,
                               viejo_nueva.golpes_antes_de(VENTANA_NUEVA)))
print('     %-34s %-18s %d' % ('  ranura cargada',
                               'nunca' if fin_viejo_cargada is None
                               else '%.1f s' % fin_viejo_cargada,
                               viejo_cargada.golpes_antes_de(VENTANA_CARGADA)))

control(viejo_cargada.golpes_antes_de(VENTANA_CARGADA) > 0,
        'el escudo viejo no se prendia en una ranura cargada: %d pinchazos '
        'adentro de la ventana contra 0'
        % viejo_cargada.golpes_antes_de(VENTANA_CARGADA))
control(viejo_nueva.golpes_antes_de(VENTANA_NUEVA) > 0,
        'con el escudo viejo, una partida nueva cobra %d pinchazos en los '
        'segundos jugables que ahora estan cubiertos'
        % viejo_nueva.golpes_antes_de(VENTANA_NUEVA))
control(fin_viejo_nueva < fin_nueva - 0.2,
        'el escudo viejo se terminaba al contestar el cartel (%.1f s) y no '
        'daba ningun segundo jugable' % fin_viejo_nueva)


# ======================================================================
# 2. LA PAUSA NO LA GASTA
# ======================================================================
print('')
print('--- la partida arranca pausada 8 s ---')

pausada, fin_pausada = escena(nueva=False, pausa_hasta=8.0, segundos=40.0)
print('     protegido hasta los %.1f s (la pausa suelta a los 8.0)' % fin_pausada)

check(abs(fin_pausada - (8.0 + INTRO_CAMARA + GRACIA)) < 0.3,
      'con 8 s de pausa la proteccion termina a los %.1f: se gasto durante '
      'la pausa' % fin_pausada)
print('     la ventana empieza a contar cuando el juego corre   OK')

gastador, fin_gastador = escena(Gastador, nueva=False)
control(fin_gastador < INTRO_CAMARA,
        'contando el tiempo durante el paseo de camara la proteccion se '
        'termina a los %.1f s, con la camara todavia de paseo' % fin_gastador)


# ======================================================================
# 3. LO QUE SE DEVUELVE
# ======================================================================
print('')
print('--- al cerrarse la ventana ---')
print('')
print('     %-44s %s' % ('otra fuente puesta mientras tanto', 'al soltar'))

con_otra, _ = escena(nueva=False, otra_fuente_desde=2.0)
print('     %-44s %s' % ('si (reaparicion, Lazo, Dash, minijuego)',
                         'invulnerable' if con_otra.invulnerable else 'VULNERABLE'))

sin_otra, _ = escena(nueva=False)
print('     %-44s %s' % ('no',
                         'invulnerable' if sin_otra.invulnerable else 'vulnerable'))

check(con_otra.invulnerable,
      'al cerrarse la apertura se borro la inmunidad de otra fuente')
check(not sin_otra.invulnerable,
      'al cerrarse la apertura el jugador queda invulnerable para siempre')

malo, _ = escena(Viejo, nueva=True, otra_fuente_desde=2.0)
control(not malo.invulnerable,
        'el escudo viejo escribia `false` a ciegas y se llevaba puesta la '
        'inmunidad de la otra fuente')

check('health.IsInvulnerable = hadImmunity || RespawnImmunity.IsActiveFor(health);'
      in OPEN,
      'al soltar no se devuelve lo que habia ni se respeta `RespawnImmunity`')
check('ProtectPlayerUntilChosen' not in PROMPT
      and 'SetPlayerProtected' not in PROMPT,
      'el booleano a ciegas sigue vivo en `DifficultyPrompt`')
check('OpeningImmunity.GrantForRunStart();' in INTRO,
      'la presentacion del nivel no arranca la proteccion')
print('')
print('     y el booleano a ciegas de `DifficultyPrompt` ya no existe   OK')


# ======================================================================
# 4. LO DEMAS
# ======================================================================
print('')
print('--- el resto de las condiciones ---')

check('foreach (EnergyCenterEffects center in Object.FindObjectsOfType<EnergyCenterEffects>())'
      in OPEN,
      'la proteccion no alcanza a los Centros')
check('if (health.GetComponent<OpeningImmunity>() != null) return;' in OPEN,
      'una segunda llamada de inicializacion reinicia la ventana')
check('private const float GraceSeconds = RespawnImmunity.Seconds;' in OPEN,
      'la gracia no sale de la duracion de reaparicion que el pedido manda '
      'usar de referencia')
check('if (health == null || health.CurrentHealth <= 0)' in OPEN,
      'morir durante la apertura no suelta el escudo')
check('private void OnDisable()' in OPEN,
      'no hay red de seguridad para el cambio de escena')
check('Time.unscaledDeltaTime' not in OPEN,
      'usa tiempo sin escalar: la ventana se gastaria durante la pausa')

# Y no pinta nada: ese campo tiene dueno.
check('SpriteRenderer' not in OPEN and '.color' not in OPEN,
      'la proteccion de apertura escribe color o alfa: eso ya tiene dueno '
      '(`RespawnImmunity` el alfa, `ShadowForm` el RGB)')
print('     cubre a los Centros, no se reinicia, no pinta y no usa tiempo')
print('     sin escalar   OK')

# El techo sigue afuera, que es deliberado.
guarda = INTRO[INTRO.index('private void Start()'):]
guarda = guarda[:guarda.index('StartCoroutine(WaitForRunChoice());')]
check(guarda.index('if (TutorialLevel.IsActive)')
      < guarda.index('OpeningImmunity.GrantForRunStart();'),
      'la proteccion se pide ANTES de la guarda del techo: ahi no se pregunta '
      'la dificultad y el jugador quedaria invulnerable para siempre')
print('     y el tutorial del techo sigue fuera de la regla, a proposito   OK')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 4:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
