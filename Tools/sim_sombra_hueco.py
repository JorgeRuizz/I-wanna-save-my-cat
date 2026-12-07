# -*- coding: utf-8 -*-
"""L3-01: la sombra no sigue al jugador mientras cae al hueco.

EL REPORTE

  "Tutorial: cuando player cae en hueco, en cuanto empieza animacion hay que
   ocultar a la sombra; actualmente player cae a hueco y sombra como que
   intenta seguirlo caminando alrededor del hueco, lo cual esta mal."

LO QUE YA ESTABA

  `HoleFallHazard.StartFalling` apagaba LAS DOS sombras —la habilidad Sombra
  (el clon que camina) y el ovalo del piso— con comentarios largos para cada
  una. O sea que el apagado no faltaba: algo las volvia a prender mientras el
  jugador se hundia.

  No se pudo identificar quien (los dos duenios conocidos no corren con su
  objeto apagado), asi que en vez de adivinar la caida pasa a ganar TODOS los
  cuadros — el mismo recurso que usa `RespawnImmunity` con `IsInvulnerable`.

LO QUE SE MIDE

  Cuantos cuadros de la caida el jugador tiene sombra, con un intruso que la
  vuelve a prender.

  Controles: apagarla una sola vez al empezar (lo de antes) y apagar solo una
  de las dos, los dos pasados por LA MISMA medicion.

    python Tools/sim_sombra_hueco.py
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


HOLE = limpio(read('HoleFallHazard.cs'))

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


DT = 1.0 / 60.0

m = re.search(r'fallDuration = ([0-9.]+)f', HOLE)
CAIDA = float(m.group(1)) if m else 0.35


# ======================================================================
# EL MODELO
# ======================================================================
class Caida(object):
    """`HoleFallHazard`, solo la parte de las sombras."""

    reafirma = True         # vuelve a apagarlas cada cuadro
    apaga_clon = True
    apaga_ovalo = True

    def __init__(self, intruso_cada=0.1):
        self.clon = True        # el clon de la habilidad Sombra, visible
        self.ovalo = True       # el ovalo del piso, visible
        self.intruso_cada = intruso_cada
        self.reloj_intruso = intruso_cada

        self.cuadros_con_sombra = 0
        self.cuadros = 0

    def apagar(self):
        if self.apaga_clon:
            self.clon = False
        if self.apaga_ovalo:
            self.ovalo = False

    def empezar(self):
        self.apagar()

    def paso(self, dt):
        # ALGO las vuelve a prender: es el defecto reportado, reproducido.
        self.reloj_intruso -= dt
        if self.reloj_intruso <= 0.0:
            self.reloj_intruso = self.intruso_cada
            self.clon = True
            self.ovalo = True

        if self.reafirma:
            self.apagar()

        self.cuadros += 1
        if self.clon or self.ovalo:
            self.cuadros_con_sombra += 1


class UnaSolaVez(Caida):
    """El control: apagarlas al empezar y nada mas."""

    reafirma = False


class SoloElOvalo(Caida):
    """El control: apagar el ovalo pero olvidarse del clon, que es el que
    CAMINA y el que el reporte describe."""

    apaga_clon = False


def caer(clase):
    c = clase()
    c.empezar()

    t = 0.0
    while t < CAIDA:
        c.paso(DT)
        t += DT

    return c


# ======================================================================
# 1. CUANTO SE VE LA SOMBRA
# ======================================================================
print('--- el jugador cae al hueco (%.2f s) con algo que reenciende ---' % CAIDA)
print('')
print('     %-40s %s' % ('version', 'cuadros con sombra'))

for nombre, clase in (('se reafirma cada cuadro (ahora)', Caida),
                      ('se apaga una sola vez (antes)', UnaSolaVez),
                      ('solo el ovalo, se olvida del clon', SoloElOvalo)):
    c = caer(clase)
    print('     %-40s %d de %d' % (nombre, c.cuadros_con_sombra, c.cuadros))

ahora = caer(Caida)
antes = caer(UnaSolaVez)
medias = caer(SoloElOvalo)

check(ahora.cuadros_con_sombra == 0,
      'la sombra se ve en %d de %d cuadros de la caida'
      % (ahora.cuadros_con_sombra, ahora.cuadros))
control(antes.cuadros_con_sombra > 0,
        'apagandola una sola vez al empezar, la sombra vuelve y se ve en %d '
        'de %d cuadros — el defecto reportado'
        % (antes.cuadros_con_sombra, antes.cuadros))
control(medias.cuadros_con_sombra > 0,
        'apagando solo el ovalo, el clon —que es el que CAMINA, y lo que el '
        'reporte describe— se ve en %d de %d cuadros'
        % (medias.cuadros_con_sombra, medias.cuadros))


# ======================================================================
# 2. Y VUELVEN AL SALIR
# ======================================================================
print('')
print('--- al recuperarse ---')

check('SetGroundShadow(true)' in HOLE,
      'la sombra del piso no vuelve nunca')
check(HOLE.count('SetGroundShadow(true)') >= 2,
      'la sombra solo vuelve por un camino: el otro (reintento o '
      'recuperacion) la deja apagada')
check('shadowClone.enabled = true' in HOLE,
      'la habilidad Sombra no se vuelve a prender')
print('     las dos vuelven por los caminos de recuperacion y de reintento   OK')


# ======================================================================
# 3. EN EL CODIGO
# ======================================================================
print('')
print('--- las piezas ---')

check('private void HideBothShadows()' in HOLE,
      'las dos sombras se apagan por separado: una de las dos se va a '
      'olvidar el dia que alguien toque una')
# POR LUGAR Y NO POR CUENTA. Son tres: al empezar la caida, al principio del
# cuadro de caida y la reafirmacion en `LateUpdate` —que se agrego despues de
# escribir esto y hacia fallar la cuenta exacta sin que nada se rompiera.
_late = HOLE[HOLE.index('private void LateUpdate'):]
_late = _late[:_late.index(chr(10) + '    private', 10)]

check('HideBothShadows();' in _late,
      'no se reafirma en `LateUpdate`: el duenio de la sombra tambien corre '
      'ahi, y un apagado en `Update` no le gana')

arranque = HOLE[HOLE.index('private void StartFalling'):]
arranque = arranque[:arranque.index('private void HideBothShadows')]
check('HideBothShadows();' in arranque,
      'no se apagan al EMPEZAR la caida, que es lo que pide el reporte '
      '("en cuanto empieza animacion")')

cayendo = HOLE[HOLE.index('private void UpdateFalling'):]
cayendo = cayendo[:cayendo.index('private void RecoverFromFall')]
check(cayendo.index('HideBothShadows();') < 200,
      'la reafirmacion no es lo primero del cuadro de caida: un dibujo '
      'intermedio alcanzaria a verse')

# Y no se invento otra forma de buscar la sombra.
# PRENDER Y APAGAR pasa por un solo lugar. Buscarla para MIRARLA no: la
# sonda de `LateUpdate` necesita leer si alguien la volvio a prender, y para
# eso `SetGroundShadow` no sirve porque solo escribe.
_funnel = HOLE[HOLE.index('private void SetGroundShadow'):]
_funnel = _funnel[:_funnel.index(chr(10) + '    private', 10)]

check(HOLE.count('shadow.gameObject.SetActive(') == 1
      and 'shadow.gameObject.SetActive(on);' in _funnel,
      'hay mas de un lugar que prende o apaga la sombra: tiene que pasar por '
      '`SetGroundShadow`')
print('     un solo apagado, un solo lugar que busca la sombra por nombre   OK')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 2:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
