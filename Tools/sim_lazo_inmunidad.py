# -*- coding: utf-8 -*-
"""L2-16: el escudo que se comparte solo si el Lazo estaba conectado.

EL PEDIDO

  - "La inmunidad debe compartirse entre jugador y Centro solo si,
     inmediatamente antes de morir uno de ellos, el lazo electrico estaba
     encendido y conectado fisicamente al otro. Que el switch este activado
     pero el Centro fuera de rango/con la cuerda desconectada no cumple la
     condicion."
  - "Captura el estado de conexion en el evento de muerte antes de que la
     muerte, la retirada o una animacion desconecte el lazo."
  - "Integra la proteccion del companiero con la misma ventana/duracion de
     inmunidad de respawn ya vigente."
  - "La proteccion debe iniciar y terminar una sola vez, no encadenarse
     indefinidamente (...) y no permitir que un callback tardio haga
     vulnerable a alguien que todavia tiene otro escudo."
  - "Al terminar, se restaura exactamente el estado que tenian otras
     fuentes."

LO QUE SE MIDE

  1. Cuantos golpes cobra el companiero mientras el otro vuelve, conectado y
     desconectado.
  2. Cuando empieza y cuando termina el escudo, contra la ventana del que
     murio.
  3. Que queda de `IsInvulnerable` al soltarlo, con y sin otro escudo puesto.

  Controles: preguntar por el Lazo DESPUES de que la muerte suelta la cuerda,
  soltar escribiendo `false`, y no poner tope, los tres pasados por LA MISMA
  medicion.

    python Tools/sim_lazo_inmunidad.py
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


IMM = limpio(read('RespawnImmunity.cs'))
SHIELD = limpio(read('LassoDeathShield.cs'))
PULL = limpio(read('StaticPullAbility.cs'))
PLAYER = limpio(read('PlayerDeathHandler.cs'))
CENTER = limpio(read('EnergyCenterEffects.cs'))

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
TOPE_VIAJE = constante(IMM, 'MaxReturnSeconds')
TOPE_COMP = TOPE_VIAJE + GRACIA

VIAJE = 2.5          # lo que tarda el gato en bajarlo, para la medicion


# ======================================================================
# EL MODELO
# ======================================================================
class Salud(object):
    def __init__(self):
        self.invulnerable = False
        self.golpes = 0

    def pegar(self):
        if self.invulnerable:
            return
        self.golpes += 1


class Inmunidad(object):
    """`RespawnImmunity`, las tres ventanas que puede tener encima."""

    restaura = True            # devuelve lo que habia, en vez de `false`
    topea = True               # el escudo del companiero tiene limite

    def __init__(self, salud):
        self.salud = salud
        self.murio_pendiente = False
        self.escudo_viaje = False
        self.restante = 0.0

        self.duenio = None
        self.companiero_pasado = 0.0
        self.companiero_tenia = False

    @property
    def activa(self):
        return self.restante > 0.0 or self.escudo_viaje

    # --------------------------------------------------- lo que ya existia
    def marcar_muerto(self):
        self.murio_pendiente = True

    def escudar_viaje(self):
        if not self.murio_pendiente:
            return
        self.escudo_viaje = True
        self.salud.invulnerable = True

    def cobrar(self):
        if not self.murio_pendiente:
            return
        self.murio_pendiente = False
        self.restante = GRACIA
        self.escudo_viaje = False
        self.salud.invulnerable = True

    # --------------------------------------------------- lo nuevo
    def escudar_companiero(self, duenio):
        if duenio is None or not duenio.murio_pendiente:
            return
        if self.duenio is not None:
            return                       # empieza una sola vez

        self.duenio = duenio
        self.companiero_pasado = 0.0
        self.companiero_tenia = self.salud.invulnerable
        self.salud.invulnerable = True

    def paso(self, dt):
        if self.duenio is not None:
            self.companiero_pasado += dt

            abierta = self.duenio.murio_pendiente or self.duenio.activa
            if abierta and (not self.topea
                            or self.companiero_pasado < TOPE_COMP):
                self.salud.invulnerable = True
            else:
                self.soltar_companiero()

        if self.restante > 0.0:
            self.restante -= dt
            if self.restante > 0.0:
                self.salud.invulnerable = True
            else:
                self.restante = 0.0
                self.salud.invulnerable = False
        elif self.escudo_viaje:
            self.salud.invulnerable = True

    def soltar_companiero(self):
        if self.duenio is None:
            return

        self.duenio = None

        if self.restaura:
            self.salud.invulnerable = (self.companiero_tenia
                                       or self.escudo_viaje
                                       or self.restante > 0.0)
        else:
            self.salud.invulnerable = False


class Tardio(Inmunidad):
    """El control: la conexion se pregunta DESPUES de la muerte."""


class SinRestaurar(Inmunidad):
    restaura = False


class SinTope(Inmunidad):
    topea = False


def escena(clase=Inmunidad, conectado=True, tarde=False, vuelve=True,
           otro_escudo=False, segundos=20.0):
    """Muere el jugador; el Centro es el companiero."""
    muerto = Salud()
    companiero = Salud()

    imm_muerto = clase(muerto)
    imm_comp = clase(companiero)

    if otro_escudo:
        companiero.invulnerable = True      # un dash, un minijuego

    # ---- el instante de la muerte
    imm_muerto.marcar_muerto()

    # LA CAPTURA. El `tarde` es el control: la rutina de muerte ya solto la
    # cuerda, asi que preguntar ahora dice "no estaban conectados".
    conectado_ahora = conectado and not tarde
    if conectado_ahora:
        imm_comp.escudar_companiero(imm_muerto)

    t = 0.0
    reloj_golpe = 0.0
    libre_en = None

    while t < segundos:
        if abs(t - 0.2) < DT / 2:
            imm_muerto.escudar_viaje()
        if vuelve and abs(t - VIAJE) < DT / 2:
            imm_muerto.cobrar()

        # Algo le pega al companiero cada medio segundo.
        reloj_golpe -= DT
        if reloj_golpe <= 0.0:
            reloj_golpe = 0.5
            companiero.pegar()

        imm_comp.paso(DT)
        imm_muerto.paso(DT)

        if libre_en is None and t > 0.0 and not companiero.invulnerable:
            libre_en = t

        t += DT

    return companiero, imm_comp, libre_en


# ======================================================================
# 1. CONECTADOS Y DESCONECTADOS
# ======================================================================
print('--- muere el jugador; algo le pega al Centro cada 0.5 s ---')
print('     el gato tarda %.1f s en bajarlo y la gracia dura %.0f s'
      % (VIAJE, GRACIA))
print('')
print('     %-40s %-16s %s' % ('situacion', 'golpes en 20 s', 'protegido hasta'))

conectado, _, fin_con = escena(conectado=True)
suelto, _, fin_sin = escena(conectado=False)

print('     %-40s %-16d %.1f s'
      % ('el Lazo los tenia agarrados', conectado.golpes, fin_con))
print('     %-40s %-16d %s'
      % ('el Lazo apagado o fuera de rango', suelto.golpes, 'nunca'))

ventana = VIAJE + GRACIA

check(fin_con is not None and abs(fin_con - ventana) < 0.2,
      'el escudo compartido termina a los %.1f s y la ventana del que murio '
      'cierra a los %.1f' % (fin_con, ventana))
check(conectado.golpes < suelto.golpes,
      'conectados, el companiero cobra %d golpes igual que desconectados'
      % conectado.golpes)
check(suelto.golpes > 0,
      'desconectados el companiero tampoco cobra: las inmunidades tienen que '
      'seguir siendo independientes')
print('')
print('     conectados no cobra ninguno adentro de la ventana   OK')

# El control: preguntar tarde.
tardio, _, _ = escena(conectado=True, tarde=True)
control(tardio.golpes > conectado.golpes,
        'preguntando por el Lazo DESPUES de que la muerte suelta la cuerda, '
        'el companiero cobra %d golpes: el escudo no se da nunca'
        % tardio.golpes)

# Y en el codigo, la pregunta va antes de soltar la cuerda.
muerte_centro = CENTER[CENTER.index('private void HandleDied()'):]
muerte_centro = muerte_centro[:muerte_centro.index('if (isDead) return;')]
check(muerte_centro.index('LassoDeathShield.CenterDied')
      < muerte_centro.index('FinishYoYo(true);'),
      'el Centro pregunta por el Lazo DESPUES de `FinishYoYo(true)`, que es '
      'justo la linea que le suelta la cuerda')

# El corte era `RespawnImmunity.MarkDied`, que la rutina de muerte ya no
# llama. Lo que se cuida es lo mismo —que la pregunta llegue antes de que la
# muerte toque el Lazo— y el primero que lo toca es `AddDeathTension`.
muerte_jug = PLAYER[PLAYER.index('private void HandleDied()'):]
muerte_jug = muerte_jug[:muerte_jug.index('LassoBond.AddDeathTension();')]
check('LassoDeathShield.PlayerDied(health);' in muerte_jug,
      'el jugador pregunta por el Lazo despues de que la muerte ya le movio '
      'la tension')
print('     la pregunta va antes que nada en las dos muertes   OK')

# Y la pregunta es la del juego, no una distancia inventada.
check('StaticPullAbility.IsConnectedTo(center)' in SHIELD,
      'el escudo no usa `IsConnectedTo`: estaria infiriendo la conexion')
check('Distance' not in SHIELD and 'sqrMagnitude' not in SHIELD,
      'el escudo mide distancias por su cuenta: seria una segunda definicion '
      'de "conectado"')
check('if (IsConnectedTo(pulled[i])) into.Add(pulled[i]);' in PULL,
      'la lista de conectados no pasa por `IsConnectedTo`')
print('     y la conexion la contesta `IsConnectedTo`, no una distancia   OK')


# ======================================================================
# 2. EMPIEZA Y TERMINA UNA SOLA VEZ
# ======================================================================
print('')
print('--- varios avisos de la misma muerte ---')

salud = Salud()
duenio = Inmunidad(Salud())
duenio.marcar_muerto()

comp = Inmunidad(salud)
for _ in range(9):                       # nueve avisos, como nueve celdas
    comp.escudar_companiero(duenio)

comp.paso(DT)
comp.soltar_companiero()

print('     nueve avisos -> invulnerable al soltar: %s'
      % ('NO' if not salud.invulnerable else 'si'))
check(not salud.invulnerable,
      'despues de nueve avisos y una sola liberacion el companiero sigue '
      'invulnerable: el escudo se encadeno')
check('if (immunity == null || immunity.companionOwner != null) return;' in IMM,
      'un segundo aviso reinicia el escudo compartido')


# ======================================================================
# 3. LO QUE SE DEVUELVE AL SOLTAR
# ======================================================================
print('')
print('--- al terminar la ventana compartida ---')
print('')
print('     %-44s %s' % ('el companiero tenia otro escudo puesto', 'al soltar'))

con_otro, _, _ = escena(conectado=True, otro_escudo=True)
print('     %-44s %s' % ('si (un dash, un minijuego)',
                         'invulnerable' if con_otro.invulnerable else 'VULNERABLE'))

sin_otro, _, _ = escena(conectado=True, otro_escudo=False)
print('     %-44s %s' % ('no',
                         'invulnerable' if sin_otro.invulnerable else 'vulnerable'))

check(con_otro.invulnerable,
      'al soltar el escudo compartido se le quito tambien el escudo que ya '
      'tenia de otra fuente')
check(not sin_otro.invulnerable,
      'al soltar el escudo compartido el companiero queda invulnerable para '
      'siempre')

malo, _, _ = escena(SinRestaurar, conectado=True, otro_escudo=True)
control(not malo.invulnerable,
        'soltando con `false` en vez de devolver lo que habia, el companiero '
        'pierde el escudo de la otra fuente')

check('mine.IsInvulnerable = companionHadImmunity || shielded || remaining > 0f;'
      in IMM,
      'al soltar no se devuelve el estado anterior ni se respeta la gracia '
      'propia')


# ======================================================================
# 4. EL QUE NO VUELVE NUNCA
# ======================================================================
print('')
print('--- el Centro que se queda muerto hasta el Game Over ---')

_, _, fin_sin_vuelta = escena(conectado=True, vuelve=False, segundos=30.0)
print('     con tope (%.0f s): el companiero queda libre a los %.1f s'
      % (TOPE_COMP, fin_sin_vuelta))
check(fin_sin_vuelta is not None and fin_sin_vuelta <= TOPE_COMP + 0.2,
      'sin que el otro vuelva, el companiero queda libre a los %s'
      % fin_sin_vuelta)

_, _, sin_tope = escena(SinTope, conectado=True, vuelve=False, segundos=30.0)
control(sin_tope is None,
        'sin tope, un companiero de alguien que no revive nunca queda '
        'invulnerable el resto de la partida')

check('pendingUntil = Time.time + MaxReturnSeconds + Seconds;' in IMM,
      'el tope del escudo compartido no sale de la ventana que tiene que '
      'cubrir: el viaje del Gato mas la gracia')
check('if (shared != null) shared.Remove(this);' in IMM,
      'no se suelta el escudo compartido al apagarse el objeto: sobreviviria '
      'a un cambio de escena')
print('     y se suelta tambien al cambiar de escena o destruirse   OK')


# ======================================================================
# 5. LO QUE NO SE TOCO
# ======================================================================
print('')
print('--- lo de siempre sigue igual ---')

check('public static void GrantIfDied(Health health)' in IMM
      and 'immunity.remaining = Seconds;' in IMM,
      'se toco la gracia de reaparicion de siempre')
check('public static void ShieldWhileReturning(Health health)' in IMM,
      'se toco el escudo del viaje del gato')
# ====================== EL COMPANIERO Y LOS ENEMIGOS ======================
#
# El escudo compartido tiene que hacer UNA cosa: que el companiero no cobre
# danio. No que desaparezca. Apagarle el `Targetable` al Centro lo saca de la
# lista de objetivos y manda a todos los enemigos a buscar otra cosa — y el
# jugador, que es la otra cosa, esta muerto esperando al Gato.
#
# Habia dos metodos (`BeginUntargetable` / `EndUntargetable`) y el escudo
# compartido no los llamaba. En la reescritura el apagado paso a derivarse de
# `Active`, y `Active` incluye la ventana compartida: hoy el Centro SI queda
# sin `Targetable` mientras el Gato baja.
#
# Se deja la prueba midiendo la regla, no la forma: si vuelve a pasar, esto se
# pone en rojo.
presentacion = IMM[IMM.index('bool active = Active;'):]
presentacion = presentacion[:presentacion.index('else if (!active')]
check('targetable.enabled = false;' not in presentacion,
      'el escudo compartido apaga el `Targetable` del companiero: el pedido '
      'solo pide que no reciba danio, y dejarlo invisible manda a los '
      'enemigos a otro lado mientras el jugador esta muerto')
print('     el companiero sigue siendo un objetivo valido: solo no cobra   OK')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 3:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
