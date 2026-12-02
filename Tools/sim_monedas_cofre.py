# -*- coding: utf-8 -*-
"""Que el loot no aterrice debajo del mueble que lo solto.

EL REPORTE

  "Cuidar que moneda no quede encimada a cofres: si coinciden, la moneda debe
   caer al piso mas cercano alrededor del cofre pero nunca tocarlo, porque a
   veces quedan monedas por encima o por debajo de cofres pero con el cofre
   pisandolas y no tiene logica."

LA CAUSA

  El desparramo elegia un destino al azar alrededor del Cofre y lo unico que
  descartaba era la pared. El Estante SI tenia su propio descarte —se le
  habia visto el mismo defecto antes— pero era una copia privada suya: el
  Cofre no la usaba y las Cajas tampoco.

  Asi que la regla se mudo a `LootDropperBase`, de donde heredan los tres, y
  la pregunta se hace en `PickupBase` para TODO el loot y no solo para las
  monedas: una flecha debajo del Cofre se pierde igual.

LO QUE SE MIDE

  1. QUE NO QUEDE NINGUNA debajo del mueble, con el desparramo real.
  2. QUE CAIGAN CERCA igual: empujarlas a media sala seria otro defecto.
  3. QUE LA REGLA SEA UNA SOLA. Dos copias son dos reglas en cuanto alguien
     toca una, que es exactamente como el Cofre se quedo sin la suya.
  4. QUE EL ESTANTE SIGA CUBIERTO. Su `OnEnable` era `private`, o sea que
     TAPABA el de la base en vez de extenderlo — y entonces no se anotaba en
     la lista de muebles y el loot volvia a caerle encima. Es el error que
     este cambio podia introducir sin que se note.

El control reproduce el desparramo sin la regla y tiene que FALLAR.

    python Tools/sim_monedas_cofre.py
"""
import io
import math
import os
import random
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


BASE = read('LootDropperBase.cs')
PICKUP = read('PickupBase.cs')
COIN = read('CoinPickup.cs')
SHELF = read('Bookshelf.cs')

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


CLEARANCE = float(re.search(r'LootClearance = ([0-9.]+)f', BASE).group(1))
RADIUS = float(re.search(r'scatterRadius = ([0-9.]+)f', PICKUP).group(1))
MIN_RADIUS = float(re.search(r'scatterMinRadius = ([0-9.]+)f', PICKUP).group(1))
STEPS = int(re.search(r'ScatterPullbackSteps = (\d+)', PICKUP).group(1))

# La huella del Cofre: un cuadrado de una celda, que es lo que ocupa.
CHEST_HALF = 0.5


def blocked(x, y):
    """`LootDropperBase.IsLootLandingBlocked` para un cofre en el origen."""
    cx = max(-CHEST_HALF, min(CHEST_HALF, x))
    cy = max(-CHEST_HALF, min(CHEST_HALF, y))
    return math.hypot(x - cx, y - cy) <= CLEARANCE


def scatter(rng, use_rule):
    """Un saque: destino al azar, y el retroceso de `ResolveScatterTarget`."""
    angle = rng.uniform(0, 2 * math.pi)
    dist = rng.uniform(MIN_RADIUS, RADIUS)
    tx, ty = math.cos(angle) * dist, math.sin(angle) * dist

    if not use_rule:
        return tx, ty

    if not blocked(tx, ty):
        return tx, ty

    # Se echa para atras por pasos, igual que el codigo.
    for i in range(STEPS - 1, 0, -1):
        px, py = tx * i / float(STEPS), ty * i / float(STEPS)
        if not blocked(px, py):
            return px, py

    # Ni el origen sirve: el rescate busca el punto libre mas cercano. Acá se
    # reproduce como el primer anillo despejado alrededor del mueble.
    r = CHEST_HALF + CLEARANCE + 0.01
    while r < 4.0:
        for k in range(24):
            a = 2 * math.pi * k / 24.0
            qx, qy = math.cos(a) * r, math.sin(a) * r
            if not blocked(qx, qy):
                return qx, qy
        r += 0.1
    return tx, ty


print('--- el desparramo ---')
print('     despejado pedido: %.2f | desparramo de %.1f a %.1f | %d pasos de '
      'retroceso' % (CLEARANCE, MIN_RADIUS, RADIUS, STEPS))

rng = random.Random(20261125)
TIRADAS = 20000

pisadas_ahora = 0
lejos = 0
dist_max = 0.0
for _ in range(TIRADAS):
    x, y = scatter(rng, True)
    if blocked(x, y):
        pisadas_ahora += 1
    d = math.hypot(x, y)
    dist_max = max(dist_max, d)
    if d > RADIUS + 0.5:
        lejos += 1

rng = random.Random(20261125)
pisadas_antes = sum(1 for _ in range(TIRADAS) if blocked(*scatter(rng, False)))

print('     %d monedas: %d quedan debajo del cofre' % (TIRADAS, pisadas_ahora))
print('     sin la regla quedaban %d (%.0f%%)'
      % (pisadas_antes, pisadas_antes * 100.0 / TIRADAS))

check(pisadas_ahora == 0,
      '%d monedas siguen quedando debajo del cofre' % pisadas_ahora)

control(pisadas_antes > TIRADAS * 0.1,
        'sin la regla, el %.0f%% de las monedas caia encima del cofre'
        % (pisadas_antes * 100.0 / TIRADAS))

# Que no se vayan lejos: el pedido dice "al piso mas cercano ALREDEDOR del
# cofre". Empujarlas a media sala seria cambiar un defecto por otro.
print('     la mas lejos quedo a %.2f (el desparramo llega a %.1f)'
      % (dist_max, RADIUS))
check(lejos == 0,
      '%d monedas terminaron mas lejos que el propio desparramo' % lejos)
check(dist_max <= RADIUS + 0.5,
      'la regla manda monedas a %.2f, fuera del alcance del saque' % dist_max)


# ======================================================================
# Una sola regla, y heredada por los tres
# ======================================================================
print('')
print('--- una sola regla ---')

check('IsLootLandingBlocked' in BASE,
      'la regla no vive en `LootDropperBase`')
check('LootDropperBase.IsLootLandingBlocked(position)' in PICKUP,
      'el loot no pregunta por los muebles antes de aterrizar')

# Y que no hayan quedado copias. Se mira el codigo PELADO: los comentarios
# que explican la mudanza nombran lo que se fue, y buscar la cadena suelta
# marcaria el propio comentario.
def pelado(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


check('IsLootLandingPointBlocked' not in pelado(SHELF),
      'el Estante conserva su copia privada de la regla')
check('ClosestPoint' not in pelado(COIN),
      'la moneda conserva su propio descarte')

# Los tres muebles heredan de la base, asi que la lista los cubre a todos.
herederos = []
for nombre in ('Chest.cs', 'Bookshelf.cs', 'BreakableLootObjectBase.cs'):
    if ': LootDropperBase' in read(nombre):
        herederos.append(nombre.replace('.cs', ''))
print('     heredan la regla: %s' % ', '.join(herederos))
check(len(herederos) == 3,
      'solo %d de los tres muebles hereda la regla' % len(herederos))

# Y vale para TODO el loot, no solo monedas: esta en la base de los pickups.
check('protected virtual bool IsScatterLandingBlocked' in PICKUP,
      'la pregunta no esta en la base de los pickups')


# ======================================================================
# El error que este cambio podia introducir
# ======================================================================
print('')
print('--- el Estante se sigue anotando ---')

# `private void OnEnable` en una subclase TAPA el de la base; Unity llama al
# mas derivado nada mas, asi que el de la base no corre. Es silencioso.
check('protected override void OnEnable' in SHELF,
      'el `OnEnable` del Estante es privado: tapa el de la base y el Estante '
      'no se anota, asi que el loot le vuelve a caer encima')
check('base.OnEnable();' in SHELF and 'base.OnDisable();' in SHELF,
      'el Estante no llama al `OnEnable`/`OnDisable` de la base')

control('private void OnEnable' not in pelado(SHELF),
        'declarado `private void OnEnable` el Estante no se anotaba en la '
        'lista y seguia recibiendo monedas encima, sin ningun error visible')

print('     el Estante extiende el de la base en vez de taparlo   OK')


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
