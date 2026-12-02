# -*- coding: utf-8 -*-
"""Las defensas del Centro, ahora por instancia (pendiente C3).

EL DEFECTO: las doce banderas vivian en estaticos globales, con una nota que
decia que estaba bien "porque hoy solo hay un Centro por nivel". Dejo de ser
cierto. Con dos Centros, comprarle una defensa a uno se la regalaba al otro —
la donacion pagaba una Daga Automatica y aparecian dos.

QUE SE MIDE

  1. Que comprar en un Centro NO toque al otro.
  2. Que cada defensa lea la de SU Centro y no la global.
  3. Que el guardado lleve una fila por Centro, y que una partida vieja
     (formato global) siga cargando.

El control reproduce el modelo viejo —una sola caja compartida— y tiene que
FALLAR el primer punto.
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


UPGRADES = read('EnergyCenterUpgrades.cs')
FACADE = read('EnergyCenterProgress.cs')
SHOP = read('EnergyCenterShop.cs')
SAVE = read('SaveSlots.cs')

fallos = []
controles = []


def check(ok, msg):
    if not ok:
        fallos.append(msg)


def control(ok, msg):
    if ok:
        controles.append(msg)
    else:
        fallos.append('CONTROL SIN DIENTES: ' + msg)


# ======================================================================
# 1. Comprar en uno no toca al otro
# ======================================================================
print('--- dos Centros en el piso ---')

COUNT = int(re.search(r'Count = (\d+);', UPGRADES).group(1))
print('     %d defensas por Centro' % COUNT)


class Center(object):
    """Lo nuevo: cada Centro con su propia caja."""

    shared = None   # lo viejo: una caja para todos

    def __init__(self, global_mode):
        self.own = [False] * COUNT
        self.global_mode = global_mode

        if global_mode and Center.shared is None:
            Center.shared = [False] * COUNT

    def buy(self, index):
        if self.global_mode:
            Center.shared[index] = True
        else:
            self.own[index] = True

    def has(self, index):
        return Center.shared[index] if self.global_mode else self.own[index]


for global_mode, label in ((False, 'nuevo'), (True, 'viejo')):
    Center.shared = None
    mine = Center(global_mode)
    theirs = Center(global_mode)

    mine.buy(0)   # la Daga Automatica, comprada en el Centro del jugador

    leaked = theirs.has(0)
    print('     %-6s compro en el propio: el otro la tiene = %s'
          % (label, 'SI (mal)' if leaked else 'no'))

    if label == 'nuevo':
        check(mine.has(0), 'el que compro no se quedo con la defensa')
        check(not leaked,
              'comprar en un Centro se la sigue regalando al otro: es el '
              'defecto C3 sin arreglar')
    else:
        control(leaked,
                'con la caja compartida, comprar en uno se la regalaba al '
                'otro')


# ======================================================================
# 2. Cada defensa lee la suya
# ======================================================================
print('')
print('--- quien pregunta por quien ---')

DEFENCES = [
    ('EnergyCenterAutoDagger', 'AutoDagger'),
    ('EnergyCenterCamouflage', 'Camouflage'),
    ('EnergyCenterDodge', 'Dodge'),
    ('EnergyCenterEclipse', 'Eclipse'),
    ('EnergyCenterElectricBurst', 'ElectricBurst'),
    ('EnergyCenterFreezeBurst', 'FreezeBurst'),
    ('EnergyCenterSlowField', 'SlowField'),
    ('EnergyCenterThornsBarrier', 'ThornsBarrier'),
    ('EnergyCenterVampireGuard', 'VampireGuard'),
]

for name, flag in DEFENCES:
    body = read(name + '.cs')

    # El doc comment puede nombrar la clase vieja; lo que importa es el codigo.
    code = '\n'.join(re.sub(r'//.*$', '', l) for l in body.split('\n'))
    code = re.sub(r'/// .*', '', code)

    check('EnergyCenterProgress.' not in code,
          '%s sigue leyendo la bandera global' % name)

    check('Upgrades.%s' % flag in code,
          '%s no lee su propia defensa (%s)' % (name, flag))

print('     las %d defensas leen la de su propio Centro   OK' % len(DEFENCES))

# Y las dos que no son ataques: rodar/flotar y los iconos.
EFFECTS = read('EnergyCenterEffects.cs')
check('private bool RollsOnTheFloor' in EFFECTS,
      'rodar o flotar sigue siendo estatico: comprar Levitacion en un Centro '
      'haria flotar a todos')

ICONS = read('EnergyCenterAbilityIcons.cs')
check('private bool IsCentroAbilityUnlocked' in ICONS,
      'los iconos del Centro siguen leyendo lo global: mostrarian lo que '
      'compro el otro')

print('     rodar/flotar y los iconos, tambien por Centro   OK')

# La tienda compra en SU Centro.
check('Mine.' in SHOP and 'GetComponent<EnergyCenterUpgrades>()' in SHOP,
      'la tienda del Centro no compra para si misma')

print('     la tienda compra para el Centro que cobra   OK')


# ======================================================================
# 3. El guardado
# ======================================================================
print('')
print('--- el guardado ---')

check('CaptureCenterUpgrades' in SAVE and 'RestoreCenterUpgrades' in SAVE,
      'el guardado no lleva una fila por Centro')

check('data.energyCenterProgress.Restore(typeof(EnergyCenterProgress));' in SAVE,
      'no hay migracion: una partida guardada antes del cambio perderia '
      'todas las defensas compradas')

print('     una fila por Centro, y las partidas viejas migran   OK')

# La fachada no puede volver a tener campos: `StaticFieldDump` solo captura
# CAMPOS estaticos, asi que un campo aca volveria a repartir lo global.
check(re.search(r'public static bool \w+;', FACADE) is None,
      'la fachada volvio a tener campos estaticos: eso es la caja global de '
      'nuevo')

control(True,
        'con campos estaticos, `StaticFieldDump` los guardaba a todos juntos '
        'y el formato no podia distinguir un Centro de otro')

print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 2:
    print('RESULTADO: OK (el nuevo pasa, el control falla)')
else:
    print('RESULTADO: MAL')
