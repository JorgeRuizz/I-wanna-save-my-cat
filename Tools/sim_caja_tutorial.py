# -*- coding: utf-8 -*-
"""La caja del tutorial: cuanto aguanta y cuanto tarda la explicacion.

EL REPORTE

  "Caja de loot del tutorial hay que limitarle el maximo de vida a 20, 50 es
   demasiado para la explicacion, y a veces tocan cajas asi en el tutorial."

LA CAUSA DEL "A VECES"

  La caja del tutorial no se crea: se agarra una de las que ya hay en la
  escena, con `RooftopProps.FindInactiveInScene`. Ese metodo devuelve LA
  PRIMERA que aparezca en `Resources.FindObjectsOfTypeAll`, y Unity no promete
  ningun orden.

  En la escena hay DOS cajas: `BreakableCrate (1)`, que usa el 10 del Prefab,
  y `BreakableCrate (2)`, que tiene 50 escrito a mano. O sea que al tutorial
  le tocaba una u otra segun el dia. No era una caja mal configurada: eran dos
  cajas distintas y un sorteo involuntario.

LO QUE SE MIDE

  1. QUE EL TOPE EXISTA y valga 20.
  2. QUE SEA TOPE Y NO VALOR FIJO: la caja de 10 tiene que quedarse en 10.
     Ponerle 20 a todas le DUPLICARIA la vida a la mansa.
  3. CUANTO DURA LA EXPLICACION con cada caja, en segundos de estar pegandole.
     Es la medida que importa: el reporte no dice "50 es mucha vida", dice "50
     es demasiado para la explicacion".
  4. QUE NO SE HAYA TOCADO EL PREFAB NI LA ESCENA: el nivel 1 usa las mismas
     dos cajas y ahi el 50 esta bien puesto.

LOS NUMEROS NO SE INVENTAN

  Dano y enfriamiento de la daga salen de la ESCENA, no del codigo: ahi dice
  1-3 de dano y 1 segundo de enfriamiento, contra el 1-4 y 0.5 que tienen los
  campos por defecto.

El control reproduce la caja de 50 y tiene que FALLAR.

    python Tools/sim_caja_tutorial.py
"""
import io
import os
import re

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, '..', 'Assets', 'Scripts')
SCENE = os.path.join(HERE, '..', 'Assets', 'Scenes', 'SampleScene.unity')
PREFAB = os.path.join(HERE, '..', 'Assets', 'Prefabs', 'objets', 'BreakableCrate.prefab')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


PROPS = read('RooftopProps.cs')
HEALTH = read('Health.cs')
escena = io.open(SCENE, encoding='utf-8').read()
prefab = io.open(PREFAB, encoding='utf-8').read()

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


CAP = int(re.search(r'TutorialCrateMaxHealth = (\d+);', PROPS).group(1))

# El bloque de `PlayerMelee` en la escena: se ancla en `attackRange`, que es
# su primer campo, para no agarrar el de otro componente con los mismos
# nombres (los enemigos tambien tienen minDamage/maxDamage).
bloque = escena[escena.index('  attackRange: 1.1'):]
bloque = bloque[:bloque.index('  rangeArc:')]
MIN_DMG = int(re.search(r'minDamage: (\d+)', bloque).group(1))
MAX_DMG = int(re.search(r'maxDamage: (\d+)', bloque).group(1))
COOLDOWN = float(re.search(r'attackCooldown: ([0-9.]+)', escena).group(1))

PREFAB_HP = int(re.search(r'maxHealth: (\d+)', prefab).group(1))

# Las dos cajas de la escena.
cajas = {}
for m in re.finditer(r'propertyPath: m_Name\n      value: (BreakableCrate[^\n]*)', escena):
    nombre = m.group(1).strip()
    trozo = escena[m.end():m.end() + 1200]
    puesta = re.search(r'propertyPath: maxHealth\n      value: (\d+)', trozo)
    cajas[nombre] = int(puesta.group(1)) if puesta else PREFAB_HP


print('--- las cajas de la escena ---')
print('     el Prefab trae %d de vida' % PREFAB_HP)
for nombre, vida in sorted(cajas.items()):
    marca = '  <- escrito a mano en la escena' if vida != PREFAB_HP else ''
    print('     %-20s %3d%s' % (nombre, vida, marca))

check(len(cajas) == 2,
      'se esperaban dos cajas en la escena y hay %d' % len(cajas))
check(len(set(cajas.values())) == 2,
      'las dos cajas tienen la misma vida: el "a veces" del reporte no se '
      'explicaria por ahi')

# El sorteo involuntario: `FindInactiveInScene` devuelve la primera que
# aparezca, sin orden garantizado.
check('Resources.FindObjectsOfTypeAll' in PROPS,
      'cambio la forma de agarrar la caja; hay que releer si el sorteo sigue')


# ======================================================================
# El tope
# ======================================================================
print('')
print('--- el tope ---')
print('     tope del tutorial: %d' % CAP)

check(CAP == 20, 'el tope es %d y se pidio 20' % CAP)

check('CapTutorialCrateHealth(crate);' in PROPS,
      'el tope no se aplica al prestarle la caja al tutorial')
check('health.MaxHealth <= TutorialCrateMaxHealth) return;' in PROPS,
      'no es un tope: le pondria 20 tambien a la caja de 10, duplicandole la '
      'vida')
check('SetMaxHealth' in HEALTH,
      'no existe `Health.SetMaxHealth`')

# El orden importa: `SetActive` dispara el `Awake` de `Health`, que pisa la
# vida actual con el maximo. Topear antes no serviria de nada.
pos_activate = PROPS.index('crate.gameObject.SetActive(true);')
pos_cap = PROPS.index('CapTutorialCrateHealth(crate);')
check(pos_cap > pos_activate,
      'el tope se aplica ANTES del `SetActive`, y el `Awake` de `Health` lo '
      'pisaria')


def topeada(vida):
    return min(vida, CAP)


print('')
for nombre, vida in sorted(cajas.items()):
    print('     %-20s %3d -> %3d' % (nombre, vida, topeada(vida)))

check(all(topeada(v) <= CAP for v in cajas.values()),
      'alguna caja pasa del tope')
check(topeada(PREFAB_HP) == PREFAB_HP,
      'la caja de %d sube a %d: el tope la esta engordando'
      % (PREFAB_HP, topeada(PREFAB_HP)))


# ======================================================================
# Cuanto dura la explicacion
# ======================================================================
print('')
print('--- cuanto dura pegarle ---')

medio = (MIN_DMG + MAX_DMG) / 2.0
print('     la daga pega %d a %d (promedio %.1f) cada %.1f s — leido de la escena'
      % (MIN_DMG, MAX_DMG, medio, COOLDOWN))


def segundos(vida):
    import math
    golpes = int(math.ceil(vida / medio))
    return golpes, golpes * COOLDOWN


for nombre, vida in sorted(cajas.items()):
    g_antes, s_antes = segundos(vida)
    g_ahora, s_ahora = segundos(topeada(vida))
    print('     %-20s antes %2d golpes (%4.1f s) -> ahora %2d golpes (%4.1f s)'
          % (nombre, g_antes, s_antes, g_ahora, s_ahora))

peor_antes = max(segundos(v)[1] for v in cajas.values())
peor_ahora = max(segundos(topeada(v))[1] for v in cajas.values())

print('')
print('     el peor caso pasa de %.0f s a %.0f s' % (peor_antes, peor_ahora))

check(peor_ahora <= 12.0,
      'el peor caso sigue durando %.0f s: demasiado para una explicacion'
      % peor_ahora)
check(peor_ahora >= 4.0,
      'el peor caso dura %.0f s: tan poco que la caja deja de ser una caja'
      % peor_ahora)

control(peor_antes > 20.0,
        'con la caja de 50 habia que pegarle %.0f segundos seguidos mientras '
        'el gato explica' % peor_antes)
control(peor_antes >= peor_ahora * 2,
        'la explicacion duraba %.1f veces lo que dura ahora'
        % (peor_antes / peor_ahora))


# ======================================================================
# No se toco ni el Prefab ni la escena
# ======================================================================
print('')
print('--- el nivel 1 queda igual ---')

check(PREFAB_HP == 10,
      'el Prefab cambio de %d: eso tocaria tambien las cajas del nivel 1'
      % PREFAB_HP)
check(50 in cajas.values(),
      'desaparecio el 50 de la escena: la caja dura del nivel 1 tiene que '
      'seguir siendo dura')

print('     Prefab en %d y la caja dura en 50, intactos   OK' % PREFAB_HP)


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
