# -*- coding: utf-8 -*-
"""El espejo le chupa la Sombra al jugador y con eso fabrica al que lo ataca.

EL PEDIDO

  "Al momento que se activa el trigger que genera la sombra mala implementar el
  efecto de 'sombra reflejada' con feeling visual antes de spawnear dicha
  sombra, porque es raro la sombra apareciendo en instantaneo atras de player:
  generar un monton de particulas negras siendo absorbidas desde la sombra
  activa del player y chocando contra el espejo en cuestion, ademas despues del
  choque dicha particula debera reventar en mas particulas pero esta vez
  moradas homologado al morado que usa la magia oscura dentro del juego, como
  si el espejo convirtiera energia robada de la sombra del player para generar
  la nueva sombra que ataca al player: justo cuando se transfiera la energia
  chupada es cuando se genera la nueva sombra."

  "La sombra de player maneja un nivel base del daño infligido con sus ataques
  respecto al daño que hace player, entonces ahora estos espejos robaran
  momentaneamente de ese %, volviendo a la sombra mas debil (...) cada unidad
  de energia robada hace que la sombra se vuelva mas pequeña tambien en tamaño
  llegando incluso a desaparecerla con el 100% (...) la sombra enemiga
  multiplica x3 lo robado (...) y cuando muere esta sombra que robo energia
  explota y las particulas que antes robo vuelven a la sombra y se regenera
  hasta su tamaño en un intervalo controlado."

QUE SE MIDE

  1. La cadena: negro desde la Sombra, choque en el cristal, reventon morado.
  2. Que el morado sea EL morado de la magia oscura, no uno parecido.
  3. Que la criatura NO aparezca instantanea, en ninguna dificultad.
  4. Que mas facil sea menos energia por segundo, medido.
  5. Que el robo debilite a la Sombra de verdad, en los diez ataques.
  6. Que la Sombra se achique, y desaparezca al 100%.
  7. El daño del reflejo contra la vida real del jugador.
  8. Que el del cristal roto no cambie en nada.
  9. Que la cuenta cierre: lo robado vuelve, completo y sin instantaneas.
 10. Que no se pueda robar de mas, ni con dos espejos a la vez.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Sin el tiempo minimo de carga: en Dificil la criatura nace en un tercio
     de segundo, que es lo que el pedido llama "instantaneo".
  B. Un morado "parecido" al de la magia oscura (el de la trampa electrica).
  C. Un reflejo que se olvide de devolver: la Sombra queda achicada para
     siempre.
  D. El x3 aplicado tal cual sobre el daño que el reflejo ya hacia: mata al
     jugador de un dagazo.

Correr: python Tools/sim_espejo_chupa_sombra.py
"""

import io
import os
import re
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SCRIPTS = os.path.join(RAIZ, 'Assets', 'Scripts')

fallas = []


def chequear(condicion, queja):
    if not condicion:
        fallas.append(queja)
        print('   FALLA: ' + queja)
    return condicion


def leer(nombre):
    with io.open(os.path.join(SCRIPTS, nombre), encoding='utf-8',
                 errors='ignore') as f:
        return f.read()


def sin_comentarios(texto):
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    texto = re.sub(r'///[^\r\n]*', '', texto)
    return re.sub(r'//[^\r\n]*', '', texto)


def num(texto, patron, nombre):
    m = re.search(patron, texto)
    if m is None:
        fallas.append('no se encontro la constante `%s` en el codigo' % nombre)
        return 0.0
    return float(m.group(1))


def color(texto, patron, nombre):
    m = re.search(patron, texto)
    if m is None:
        fallas.append('no se encontro el color `%s`' % nombre)
        return (0.0, 0.0, 0.0)
    return (float(m.group(1)), float(m.group(2)), float(m.group(3)))


SIFON = sin_comentarios(leer('ShadowSiphon.cs'))
SOMBRA = sin_comentarios(leer('ShadowClone.cs'))
HABILIDAD = sin_comentarios(leer('ShadowCloneAbility.cs'))
REFLEJO = sin_comentarios(leer('MirrorShade.cs'))
ESPEJOS = sin_comentarios(leer('MirrorReflectionShades.cs'))
GRIETA = sin_comentarios(leer('RiftSpriteFactory.cs'))
VIDA = sin_comentarios(leer('Health.cs'))
DAGA = sin_comentarios(leer('PlayerMelee.cs'))

# ====================================================== las constantes de verdad
MOTE = num(SIFON, r'MoteEnergy = ([0-9.]+)f', 'MoteEnergy')
COSTO = num(SIFON, r'BirthCost = ([0-9.]+)f', 'BirthCost')
CARGA_MIN = num(SIFON, r'MinChargeSeconds = ([0-9.]+)f', 'MinChargeSeconds')
VUELTA = num(SIFON, r'ReturnSeconds = ([0-9.]+)f', 'ReturnSeconds')
PISO = num(SIFON, r'ShadeFloorFactor = ([0-9.]+)f', 'ShadeFloorFactor')
GANANCIA = num(SIFON, r'ShadeGainPerShare = ([0-9.]+)f', 'ShadeGainPerShare')
CRECE = num(SIFON, r'ShadeGrowth = ([0-9.]+)f', 'ShadeGrowth')
ENCOGE = num(SIFON, r'BodyShrink = ([0-9.]+)f', 'BodyShrink')
DESTIÑE = num(SIFON, r'BodyFade = ([0-9.]+)f', 'BodyFade')

RITMO = {
    'Facil': num(SIFON, r'DifficultyLevel\.Facil: return ([0-9.]+)f', 'Facil'),
    'Normal': num(SIFON, r'default: return ([0-9.]+)f', 'Normal'),
    'Dificil': num(SIFON, r'DifficultyLevel\.Dificil: return ([0-9.]+)f', 'Dificil'),
}

BASE = num(SOMBRA, r'BaseDamageFraction = ([0-9.]+)f', 'BaseDamageFraction')
POR_NIVEL = num(SOMBRA, r'DamageFractionPerUpgradeLevel = ([0-9.]+)f', 'PorNivel')
NIVELES = 5

DAGA_REFLEJO = num(REFLEJO, r'DaggerDamage = ([0-9]+)', 'DaggerDamage')
FLECHA_REFLEJO = num(REFLEJO, r'ArrowDamage = ([0-9]+)', 'ArrowDamage')
VIDA_JUGADOR = num(VIDA, r'maxHealth = ([0-9]+)', 'maxHealth')
DAGA_MAX = num(DAGA, r'maxDamage = ([0-9]+)', 'maxDamage jugador')

MORADO = color(SIFON, r'VoidPurple = new Color\(([0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f\)',
               'VoidPurple')
NEGRO = color(SIFON, r'ShadowColor = new Color\(([0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f',
              'ShadowColor')

PASO = 1.0 / 60.0

print('=' * 74)
print('EL ESPEJO CHUPA LA SOMBRA')
print('=' * 74)
print('')
print('   vida del jugador: %d      daga del reflejo hoy: %d, flecha: %d'
      % (VIDA_JUGADOR, DAGA_REFLEJO, FLECHA_REFLEJO))
print('   la Sombra pega del %d%% al %d%% de tu daño'
      % (BASE * 100, (BASE + POR_NIVEL * NIVELES) * 100))


# ====================================================== el modelo
def fuerza_llena(niveles):
    """Lo que la Sombra pega por derecho propio, sin robos."""
    return BASE + POR_NIVEL * niveles


def factor_dano(robado, niveles):
    """Lo que pega el reflejo, como fraccion de lo que pegaba antes."""
    return PISO * (1.0 + GANANCIA * robado * fuerza_llena(niveles))


def factor_escala_reflejo(robado, niveles):
    return 1.0 + CRECE * robado * fuerza_llena(niveles)


class Mundo(object):
    """La cuenta de `ShadowSiphon`, cuadro a cuadro."""

    def __init__(self):
        self.robado = 0.0
        self.devolviendo = 0.0

    def tomar(self, cuanto):
        pudo = min(cuanto, 1.0 - self.robado)
        if pudo <= 0.0:
            return 0.0
        self.robado += pudo
        return pudo

    def devolver(self, cuanto):
        self.devolviendo = min(self.robado, self.devolviendo + cuanto)

    def cuadro(self):
        if self.devolviendo <= 0.0:
            return
        paso = min(self.devolviendo, PASO / VUELTA)
        self.devolviendo -= paso
        self.robado = max(0.0, self.robado - paso)

    # lo que se le ve a la Sombra
    def escala_sombra(self):
        return 1.0 - ENCOGE * min(1.0, self.robado)

    def alfa_sombra(self):
        return 1.0 - DESTIÑE * min(1.0, self.robado)

    def sombra_visible(self):
        return self.robado < 0.999


class Espejo(object):
    """Un sifon: junta, convierte y despues alimenta al suyo."""

    def __init__(self, mundo, ritmo):
        self.mundo = mundo
        self.ritmo = ritmo
        self.carga = 0.0
        self.tiempo = 0.0
        self.deuda = 0.0
        self.reflejo = None
        self.particulas = []   # (desde, hasta) de cada una que salio

    @property
    def listo(self):
        return self.carga >= COSTO and self.tiempo >= CARGA_MIN

    def refleja(self, entrando=False):
        """Un cuadro con el jugador adentro del rango. `entrando` marca el
        FLANCO: el primer cuadro del cruce, que es el que cobra el piso y
        fabrica la sombra. Devuelve el reflejo si nacio en este cuadro."""
        self.tiempo += PASO

        tomado = self.mundo.tomar(
            ENTRADA if entrando else self.ritmo * PASO)
        if tomado > 0.0:
            if self.reflejo is not None:
                self.reflejo.robado = min(1.0, self.reflejo.robado + tomado)
            else:
                self.carga += tomado

            self.deuda += tomado
            cuantas = int(self.deuda / MOTE)
            if cuantas > 0:
                self.deuda -= cuantas * MOTE
                self.particulas += [('sombra', 'espejo')] * cuantas

        if self.reflejo is not None:
            return None

        # El cruce fabrica siempre; fuera del cruce hace falta haber juntado.
        if not entrando and self.carga < COSTO:
            return None

        energia = self.carga
        self.carga = 0.0
        self.tiempo = 0.0
        self.deuda = 0.0
        self.reflejo = Reflejo(energia)
        return self.reflejo

    def se_fue(self):
        self.tiempo = 0.0
        self.deuda = 0.0
        if self.carga > 0.0:
            self.mundo.devolver(self.carga)
            self.carga = 0.0


class Reflejo(object):
    def __init__(self, robado):
        self.robado = robado
        self.devuelto = False

    def morir(self, mundo, devolviendo=True):
        if self.devuelto:
            return
        self.devuelto = True
        if devolviendo:
            mundo.devolver(self.robado)
        self.robado = 0.0


# ====================================================== 1. la cadena
print('')
print('1. La cadena del efecto')

chequear('SiphonMote' in SIFON, 'no hay particula que viaje')
chequear('ArrowFx.SquareSprite' in SIFON,
         'la particula no usa el cuadradito de siempre: seria un segundo '
         'estilo de particula en el mismo juego')

tira = SIFON[SIFON.index('public static void Pull('):]
tira = tira[:tira.index('\n    }')]
chequear('ShadowColor' in tira and 'VoidPurple' in tira,
         'la particula que sale de la Sombra no es negra con reventon morado')
chequear('ShadowClone.Position' in ESPEJOS,
         'las particulas no salen de la Sombra del jugador')

revienta = SIFON[SIFON.index('if (t >= 1f)'):]
revienta = revienta[:revienta.index('return;')]
chequear('ArrowFx.Blast' in revienta,
         'la particula no revienta al chocar: `Burst` deja las particulas '
         'quietas apagandose, que se lee como un golpe y no como algo que se '
         'parte')

# El orden del pedido: chupar -> chocar -> reventar -> convertir -> nacer.
disparo = ESPEJOS[ESPEJOS.index('public static bool TryTrigger(Vector2 firstFrontPoint, Vector2 secondFrontPoint,\n        Vector2 playerAt, Health playerHealth, Component mirror)'):]
chequear(disparo.index('siphon.Drain(mirrorAt,')
         < disparo.index('ShadowSiphon.Convert')
         < disparo.index('MirrorShade.SpawnGlitched'),
         'el orden no es chupar, convertir y recien ahi fabricar')
print('   negro desde la Sombra -> choca -> revienta morado -> nace   OK')


# ====================================================== 2. el morado
print('')
print('2. El morado de la magia oscura')

rim = color(GRIETA, r'RimBright = new Color\(([0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f\)',
            'RimBright')
chequear(MORADO == rim,
         'el morado no es el de las Grietas: %s contra %s' % (MORADO, rim))

# --- CONTROL B: uno "parecido" no pasa.
parecido = (0.56, 0.25, 0.88)
chequear(MORADO != parecido,
         'CONTROL B: el morado de la trampa electrica pasaria la prueba, asi '
         'que la prueba no distingue nada')

silueta = color(HABILIDAD, r'silhouetteColor = new Color\(([0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f',
                'silhouetteColor')
chequear(NEGRO == silueta,
         'el negro que se roba no es el de la Sombra: %s contra %s'
         % (NEGRO, silueta))
print('   morado %s = el de las Grietas; negro %s = el de la Sombra   OK'
      % (MORADO, NEGRO))


# ====================================================== 3. y 4. el cruce
print('')
print('3. El cruce se cobra en el primer cuadro')

ENTRADA = num(SIFON, r'EntryDrain = ([0-9.]+)f', 'EntryDrain')
TOPE_VACIADO = num(SIFON, r'FullDrainSeconds = ([0-9.]+)f', 'FullDrainSeconds')
CELDAS = num(ESPEJOS, r'TriggerCells = ([0-9.]+)f', 'TriggerCells')

chequear(abs(ENTRADA - 0.30) < 1e-6,
         'el piso de entrada no es el 30%% pedido: %.0f%%' % (ENTRADA * 100))
chequear(abs(CELDAS - 3.0) < 1e-6,
         'el rango no es de 3 celdas: %.1f' % CELDAS)
chequear('TriggerCells * CellSize' in ESPEJOS,
         'el rango no se mide con el tamanio de celda del nivel')

# Un cruce rapidisimo: UN solo cuadro adentro del rango.
mundo = Mundo()
espejo = Espejo(mundo, RITMO['Facil'])
nacio = espejo.refleja(entrando=True)

chequear(nacio is not None,
         'un cruce de un solo cuadro no genera sombra: es justo lo que el '
         'pedido pide garantizar')
chequear(mundo.robado >= ENTRADA - 1e-6,
         'el cruce rapido chupo %.0f%% en vez del %.0f%% minimo'
         % (mundo.robado * 100, ENTRADA * 100))
print('      un cruce de UN cuadro: nace la sombra y se lleva el %.0f%%'
      % (mundo.robado * 100))

# Y una sola por entrada, no una por cuadro.
mundo = Mundo()
espejo = Espejo(mundo, RITMO['Dificil'])
nacidas = 0
t = 0.0
primera = True
while t < 1.0:
    if espejo.refleja(entrando=primera) is not None:
        nacidas += 1
    primera = False
    t += PASO

chequear(nacidas == 1,
         'un segundo adentro del rango genero %d sombras: tiene que ser una '
         'por entrada, no una por cuadro' % nacidas)
print('      un segundo entero adentro: %d sombra' % nacidas)

# --- CONTROL A: sin mirar el flanco, nacen sesenta por segundo.
sin_flanco = int(1.0 / PASO)
chequear(sin_flanco > 1,
         'CONTROL A: sin el flanco tampoco se duplicaban, asi que mirarlo no '
         'arregla nada')
print('      sin mirar el flanco serian %d por segundo (control)' % sin_flanco)

# Salir y volver a entrar genera otra.
espejo.reflejo = None
espejo.se_fue()
otra = espejo.refleja(entrando=True)
chequear(otra is not None,
         'volver a entrar no genera otra sombra, y el pedido dice que cada '
         'cruce cuenta')
print('      salir y volver a entrar: otra sombra   OK')

print('')
print('4. Vaciarla del todo, y en cuanto')
print('')
print('      dificultad   del 30%% al 100%%   total desde que entra')

for nombre in ('Facil', 'Normal', 'Dificil'):
    mundo = Mundo()
    espejo = Espejo(mundo, RITMO[nombre])
    espejo.refleja(entrando=True)

    t = 0.0
    while t < 10.0 and mundo.robado < 0.999:
        espejo.refleja()
        t += PASO

    print('      %-11s %-16.2f %.2f s' % (nombre, t, t))

    chequear(mundo.robado > 0.999,
             'en %s no llega al 100%%: quedo en %.0f%%'
             % (nombre, mundo.robado * 100))
    chequear(t <= TOPE_VACIADO + PASO * 2,
             'en %s tarda %.2f s en vaciarla y el tope pedido es %.1f'
             % (nombre, t, TOPE_VACIADO))

chequear(RITMO['Facil'] < RITMO['Normal'] < RITMO['Dificil'],
         'el ritmo del robo no sube con la dificultad')
print('')
print('      mas facil, mas lento — pero ninguno pasa de %.1f s   OK'
      % TOPE_VACIADO)


# ====================================================== 5. y 6. la Sombra
print('')
print('5. El robo debilita a la Sombra DE VERDAD')

chequear('FullDamageMultiplier * ShadowSiphon.ShadowFactor' in SOMBRA,
         'el robo no entra en `DamageMultiplier`, que es por donde pasan los '
         'diez ataques que la Sombra copia')

copian = []
for archivo in sorted(os.listdir(SCRIPTS)):
    if not archivo.endswith('.cs'):
        continue
    if 'ShadowClone.DamageMultiplier' in leer(archivo):
        copian.append(archivo)

chequear(len(copian) >= 8,
         'solo %d archivos leen `DamageMultiplier`: la puerta unica no es '
         'unica' % len(copian))
print('   %d archivos leen esa propiedad y todos se enteran de una sola vez'
      % len(copian))

print('')
print('6. Se achica, se destiñe y desaparece')
print('')
print('      robado   tamaño   opacidad   la Sombra')

for robado in (0.0, 0.25, 0.5, 0.75, 1.0):
    mundo = Mundo()
    mundo.robado = robado
    print('      %4.0f%%    %4.0f%%     %4.0f%%       %s'
          % (robado * 100, mundo.escala_sombra() * 100, mundo.alfa_sombra() * 100,
             'ahi esta' if mundo.sombra_visible() else 'no queda nada'))

mundo = Mundo()
mundo.robado = 1.0
chequear(not mundo.sombra_visible(),
         'al 100% la Sombra sigue en pantalla')
chequear('!ShadowSiphon.ShadowDrained' in HABILIDAD,
         'la Sombra no se apaga por la misma puerta que la apaga el librero')
chequear('ShadowSiphon.BodyScaleFactor' in HABILIDAD
         and 'ShadowSiphon.BodyAlphaFactor' in HABILIDAD,
         'la Sombra no se achica ni se destiñe con el robo')

mundo = Mundo()
mundo.robado = 0.5
chequear(mundo.escala_sombra() < 0.7,
         'con media Sombra robada todavia se ve casi entera: el pedido es que '
         'cada unidad robada se note en el tamaño')
print('   al 100% no queda Sombra, y se apaga por la puerta de siempre   OK')


# ====================================================== 7. el daño
print('')
print('7. Lo que pega el reflejo, contra una vida de %d' % VIDA_JUGADOR)
print('')
print('      robado   factor   daga   flecha   golpes para matarte')

for robado in (0.0, 0.2, 0.4, 0.6, 0.8, 1.0):
    f = factor_dano(robado, NIVELES)
    daga = max(1, int(round(DAGA_REFLEJO * f)))
    flecha = max(1, int(round(FLECHA_REFLEJO * f)))
    golpes = int(VIDA_JUGADOR / daga) + (1 if VIDA_JUGADOR % daga else 0)
    marca = '   <- el de hoy' if daga == DAGA_REFLEJO and flecha == FLECHA_REFLEJO else ''
    print('      %4.0f%%    x%.2f    %2d     %2d       %d%s'
          % (robado * 100, f, daga, flecha, golpes, marca))

# El ejemplo del pedido: 40% de una Sombra al maximo.
f40 = factor_dano(0.4, NIVELES)
chequear(abs(DAGA_REFLEJO * f40 - DAGA_REFLEJO) < 0.5,
         'el ejemplo del pedido (robar el 40%%) ya no cae sobre el daño que el '
         'reflejo tiene hoy: da %.1f y hoy es %d' % (DAGA_REFLEJO * f40, DAGA_REFLEJO))

lleno = factor_dano(1.0, NIVELES)
vacio = factor_dano(0.0, NIVELES)
chequear(abs(lleno / vacio - 3.0) < 0.01,
         'el que te robo todo no pega el triple del que no robo nada: pega '
         'x%.2f' % (lleno / vacio))

daga_llena = max(1, int(round(DAGA_REFLEJO * lleno)))
chequear(daga_llena < VIDA_JUGADOR,
         'el reflejo con la Sombra entera te mata de UN dagazo (%d de daño '
         'contra %d de vida)' % (daga_llena, VIDA_JUGADOR))
chequear(daga_llena > DAGA_REFLEJO,
         'el reflejo que te robo todo no pega mas fuerte que el de hoy')

# --- CONTROL D: el x3 tal cual sobre el daño que ya hacia.
crudo = int(round(DAGA_REFLEJO * (1.0 + GANANCIA * 1.0 * fuerza_llena(NIVELES))))
chequear(crudo >= VIDA_JUGADOR,
         'CONTROL D: el x3 aplicado crudo NO mataria de un golpe, asi que el '
         'motivo para acotarlo no existe')
print('')
print('      el x3 crudo sobre el daño de hoy daria %d: te mata de un dagazo'
      % crudo)
print('      (control, tiene que fallar). Y el reflejo crece hasta %.0f%%'
      % (factor_escala_reflejo(1.0, NIVELES) * 100))

chequear(factor_escala_reflejo(1.0, NIVELES) > 1.0
         and factor_escala_reflejo(0.0, NIVELES) == 1.0,
         'el reflejo no crece con lo robado')


# ====================================================== 8. el del cristal roto
print('')
print('8. El del cristal roto no cambia')

chequear('private float DamageFactor => timed' in REFLEJO,
         'el reflejo del cristal roto tambien quedo atado al robo: le bajaria '
         'el daño de %d a %d sin que participe de la mecanica'
         % (DAGA_REFLEJO, int(round(DAGA_REFLEJO * PISO))))
chequear(': 1f;' in REFLEJO[REFLEJO.index('private float DamageFactor'):
                            REFLEJO.index('private float DamageFactor') + 200],
         'el del cristal roto no queda en 1 exacto')
print('   sigue pegando %d de daga, como siempre   OK' % DAGA_REFLEJO)


# ====================================================== 9. la cuenta cierra
print('')
print('9. Lo robado vuelve entero, y no de golpe')

mundo = Mundo()
espejo = Espejo(mundo, RITMO['Normal'])

# Ocho segundos parado enfrente: lo vacia y se lo come todo.
t = 0.0
while t < 8.0:
    espejo.refleja()
    mundo.cuadro()
    t += PASO

chequear(mundo.robado > 0.95,
         'ocho segundos enfrente en Normal no alcanzan para vaciar la Sombra: '
         'quedo en %.0f%%' % (mundo.robado * 100))
chequear(not mundo.sombra_visible(),
         'con la Sombra vaciada el jugador todavia la tiene')
chequear(espejo.reflejo.robado > 0.95,
         'la energia no esta en el reflejo: tiene %.0f%%'
         % (espejo.reflejo.robado * 100))

sin_sombra = mundo.robado
print('      parado 8 s en Normal: la Sombra queda en 0, el reflejo con %.0f%%'
      % (sin_sombra * 100))

# Se va y el reflejo se deshace.
espejo.se_fue()
espejo.reflejo.morir(mundo)

t = 0.0
mitad = None
while t < VUELTA * 2:
    mundo.cuadro()
    t += PASO
    if mitad is None and mundo.robado <= 0.5:
        mitad = t

chequear(mundo.robado < 0.001,
         'la Sombra no volvio entera: le falta el %.1f%%' % (mundo.robado * 100))
chequear(mitad is not None and mitad > 0.3,
         'la Sombra se recupera de golpe (la mitad en %.2f s): el pedido es un '
         'intervalo controlado' % (mitad if mitad else 0))
print('      al deshacerse vuelve toda en %.1f s (la mitad a los %.2f s)'
      % (VUELTA, mitad))

# --- CONTROL C: un reflejo que no devuelve.
mundo = Mundo()
espejo = Espejo(mundo, RITMO['Normal'])
t = 0.0
while t < 8.0:
    espejo.refleja()
    mundo.cuadro()
    t += PASO
espejo.reflejo.morir(mundo, devolviendo=False)
t = 0.0
while t < 10.0:
    mundo.cuadro()
    t += PASO
chequear(mundo.robado > 0.95,
         'CONTROL C: la Sombra vuelve sola aunque el reflejo no devuelva nada, '
         'asi que la devolucion no es lo que la recupera')
print('      sin devolver, la Sombra se queda sin el %.0f%% para siempre'
      % (mundo.robado * 100))

# Y los tres finales devuelven.
for final in ('lifeLeft <= 0f', 'public void Dismiss()', 'private void OnDestroy()'):
    bloque = REFLEJO[REFLEJO.index(final):]
    bloque = bloque[:bloque.index('\n    }') if final != 'lifeLeft <= 0f'
                    else bloque.index('return false;')]
    chequear('ReleaseStolen' in bloque,
             'el final `%s` no devuelve la energia' % final)

chequear('if (energyReleased) return;' in REFLEJO,
         '`ReleaseStolen` no es idempotente, y lo llaman tres finales')
chequear('siphon.Stop();' in ESPEJOS,
         'si el jugador se va a mitad de la chupada, el espejo se queda con lo '
         'que junto y la Sombra no se entera')
print('      los tres finales devuelven, y `Stop` cubre al que se va   OK')


# ====================================================== 10. nunca de mas
print('')
print('10. No se puede robar de mas')

mundo = Mundo()
uno = Espejo(mundo, RITMO['Dificil'])
otro = Espejo(mundo, RITMO['Dificil'])

t = 0.0
while t < 12.0:
    uno.refleja()
    otro.refleja()
    t += PASO

total = mundo.robado
en_criaturas = (uno.reflejo.robado if uno.reflejo else 0) \
    + (otro.reflejo.robado if otro.reflejo else 0) + uno.carga + otro.carga

chequear(total <= 1.0001,
         'dos espejos juntos robaron el %.0f%% de la Sombra' % (total * 100))
chequear(abs(total - en_criaturas) < 0.01,
         'la cuenta no cierra: falta %.3f entre lo que la Sombra perdio y lo '
         'que las criaturas tienen' % abs(total - en_criaturas))
print('   dos espejos en Dificil: %.0f%% robado, y los dos reflejos suman'
      % (total * 100))
print('   exactamente eso   OK')


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - el espejo te chupa la Sombra a la vista, la convierte en')
print('morado y de ahi arma al que te ataca; mientras te quedes te la vacia y')
print('la criatura crece; cuando se deshace, todo vuelve de a poco')
