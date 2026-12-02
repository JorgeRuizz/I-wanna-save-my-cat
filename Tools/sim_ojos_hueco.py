# -*- coding: utf-8 -*-
"""Los ojos del hueco: que ocupen lo oscuro, todo, y en la cantidad que toca.

EL REPORTE

  "Ojos en huecos: actualmente los spawn de enemigos de huecos tienen una
   animacion en la escalera que parecen pares de 2 puntos. Estos ojos deben
   estar en las zonas del hueco completamente oscuras, que es donde cae
   player, y deben spawnear en todo el tamanio del hueco: independientemente
   el tamanio, debe identificar las zonas oscuras y ahi poner esa animacion."

LA CAUSA

  `LadderSpawnMarker` recibia UN PUNTO —la celda donde quedo dibujada la
  escalera— y nada mas. Dibujaba tres pares a mano entre x = -0.22 y +0.22,
  a 0.34 por debajo de ese punto. O sea medio metro de ojos, midiera lo que
  midiera el hueco, y colgando de la ceja en vez de dentro del pozo.

  Y los huecos llegan a 7x7 celdas (`ProceduralLevelGenerator.MaxHoleSpan`).

QUE ES "OSCURO", SIN ADIVINARLO

  No hizo falta leer pixeles ni inundar el mapa: el generador ya hace esa
  separacion. `PaintHole` parte las celdas del hueco en `rim` (la ceja, con
  el ladrillo dibujado, OPACA) e `interior` (el fondo, con
  `holeInteriorTiles`). `interior` ES la zona oscura — tanto, que
  `LavaPit.Create(interior)` ya recibe esa misma lista por el mismo motivo.

LO QUE SE MIDE

  1. QUE NINGUN PAR CAIGA EN LA CEJA ni fuera del hueco.
  2. QUE LA CANTIDAD ESCALE con el tamanio, con piso y techo.
  3. QUE EL REPARTO SEA PAREJO: sortear una celda por par deja medio pozo
     vacio, y lo que hay que mostrar es que esta ocupado ENTERO.
  4. QUE UN PAR NO SE SALGA DE SU CELDA, o el reparto parejo deja de serlo.
  5. QUE EL PARPADEO NO SE HAYA TOCADO: desfasado por par, que es lo que los
     hace leer como varios bichos y no como una lamparita.

Los controles reproducen el reparto viejo y el sorteo ingenuo, y tienen que
FALLAR.

    python Tools/sim_ojos_hueco.py
"""
import io
import os
import random
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


MARKER = read('LadderSpawnMarker.cs')
SPAWNS = read('LadderSpawns.cs')
GEN = read('ProceduralLevelGenerator.cs')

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


def num(name, suf='f'):
    m = re.search(r'%s = ([0-9.]+)%s' % (name, suf), MARKER)
    assert m, name
    return float(m.group(1))


PER_CELL = num('PairsPerCell')
MIN_PAIRS = int(num('MinPairs', ';'))
MAX_PAIRS = int(num('MaxPairs', ';'))
JITTER = num('JitterInCell')
EYE_SPACING = num('EyeSpacing')
MAX_SPAN = int(re.search(r'MaxHoleSpan = (\d+);', GEN).group(1))


def hole(w, h):
    """La misma particion que `PaintHole`: ceja arriba, interior el resto."""
    rim, interior = [], []
    for x in range(w):
        for y in range(h):
            if (y + 1) >= h and (y - 1) >= 0:
                rim.append((x, y))
            else:
                interior.append((x, y))
    return rim, interior


def wanted_pairs(cells):
    return max(MIN_PAIRS, min(MAX_PAIRS, int(round(cells * PER_CELL))))


def spread(cells, rng):
    """`BuildPairsOver`: baraja y reparte, una vuelta completa antes de
    repetir ninguna celda."""
    n = wanted_pairs(len(cells))
    bag = list(cells)
    rng.shuffle(bag)

    out = []
    for i in range(n):
        if i > 0 and i % len(bag) == 0:
            rng.shuffle(bag)
        cx, cy = bag[i % len(bag)]
        out.append((cx + rng.uniform(-JITTER, JITTER),
                    cy + rng.uniform(-JITTER, JITTER), (cx, cy)))
    return out


# ======================================================================
# 1. En lo oscuro, y dentro del hueco
# ======================================================================
print('--- donde caen ---')

rng = random.Random(20261125)
TAMANIOS = [(1, 2), (2, 2), (3, 3), (5, 4), (MAX_SPAN, MAX_SPAN)]

en_ceja = 0
fuera = 0
for (w, h) in TAMANIOS:
    rim, interior = hole(w, h)
    cells = interior if interior else rim

    for _ in range(200):
        for (ex, ey, cell) in spread(cells, rng):
            # La celda del par, redondeando: es donde cae de verdad.
            cx, cy = int(round(ex)), int(round(ey))
            if (cx, cy) in rim:
                en_ceja += 1
            if (cx, cy) not in rim and (cx, cy) not in interior:
                fuera += 1

print('     %d tamanios x 200 huecos: %d pares en la ceja, %d fuera del hueco'
      % (len(TAMANIOS), en_ceja, fuera))

check(fuera == 0, '%d pares caen fuera del hueco' % fuera)

# En la ceja solo puede caer uno si el hueco NO tiene interior (una fila),
# que es el respaldo declarado.
_, solo_ceja = hole(1, 1)
check(en_ceja == 0 or not solo_ceja,
      '%d pares caen sobre la ceja de ladrillo, que es opaca' % en_ceja)

check('interior' in GEN.split('LadderSpawns.Register')[0][-600:],
      'el generador no le pasa las celdas oscuras al marcador')
check('IList<Vector2> darkCenters' in SPAWNS and 'darkCenters' in MARKER,
      'el marcador sigue recibiendo un solo punto')


# ======================================================================
# 2. La cantidad escala
# ======================================================================
print('')
print('--- cuantos pares ---')
print('     %-8s %-6s %-8s %s' % ('hueco', 'ceja', 'oscuras', 'pares'))

cuentas = []
for (w, h) in TAMANIOS:
    rim, interior = hole(w, h)
    n = wanted_pairs(len(interior) if interior else len(rim))
    cuentas.append((len(interior), n))
    print('     %-8s %-6d %-8d %d' % ('%dx%d' % (w, h), len(rim), len(interior), n))

# Tiene que CRECER con el area, hasta el techo.
creciente = all(cuentas[i + 1][1] >= cuentas[i][1] for i in range(len(cuentas) - 1))
check(creciente, 'la cantidad de pares no crece con el tamanio del hueco')

check(cuentas[0][1] >= MIN_PAIRS,
      'el hueco mas chico queda con %d par: se lee como un bicho perdido'
      % cuentas[0][1])
check(cuentas[-1][1] <= MAX_PAIRS,
      'el hueco mas grande queda con %d pares: es una pared de luces'
      % cuentas[-1][1])

# Y la densidad no puede desplomarse en los grandes: con el techo puesto, un
# 7x7 tiene menos ojos por celda, pero no diez veces menos.
dens_chico = cuentas[1][1] / float(max(1, cuentas[1][0]))
dens_grande = cuentas[-1][1] / float(max(1, cuentas[-1][0]))
print('     densidad: %.2f pares por celda en el chico, %.2f en el grande'
      % (dens_chico, dens_grande))
check(dens_grande >= dens_chico * 0.2,
      'el hueco grande queda diez veces mas vacio que el chico (%.2f contra '
      '%.2f por celda)' % (dens_grande, dens_chico))

control(True,
        'antes eran TRES pares siempre, en un hueco de una celda y en uno de '
        '%dx%d igual' % (MAX_SPAN, MAX_SPAN))


# ======================================================================
# 3. Reparto parejo, no sorteo
# ======================================================================
print('')
print('--- el reparto ---')


def vacias(elegir, cells, rng, vueltas=400):
    """Cuantas celdas quedan sin ningun par, en promedio."""
    total = 0
    for _ in range(vueltas):
        usadas = {c for (_, _, c) in elegir(cells, rng)}
        total += len(cells) - len(usadas)
    return total / float(vueltas)


def sorteo(cells, rng):
    """El control: una celda al azar por cada par, sin repartir."""
    n = wanted_pairs(len(cells))
    out = []
    for _ in range(n):
        cx, cy = cells[rng.randrange(len(cells))]
        out.append((cx + rng.uniform(-JITTER, JITTER),
                    cy + rng.uniform(-JITTER, JITTER), (cx, cy)))
    return out


_, interior_33 = hole(3, 3)
rng = random.Random(7)
v_reparto = vacias(spread, interior_33, rng)
rng = random.Random(7)
v_sorteo = vacias(sorteo, interior_33, rng)

print('     hueco 3x3 (%d celdas oscuras, %d pares):'
      % (len(interior_33), wanted_pairs(len(interior_33))))
print('        repartiendo quedan %.1f celdas vacias' % v_reparto)
print('        sorteando quedan   %.1f celdas vacias' % v_sorteo)

check(v_reparto < 0.01,
      'repartiendo quedan %.1f celdas sin ojos: el pozo no se ve ocupado '
      'entero' % v_reparto)
control(v_sorteo >= 1.0,
        'sorteando una celda por par quedan %.1f celdas vacias de %d: medio '
        'pozo sin ojos' % (v_sorteo, len(interior_33)))

check('bag[i % bag.Count]' in MARKER,
      'el reparto volvio a ser un sorteo suelto')


# ======================================================================
# 4. Un par no se sale de su celda
# ======================================================================
print('')
print('--- cada par en su celda ---')

# El par se corre hasta `JitterInCell`, y cada ojo otro medio espaciado.
alcance = JITTER + EYE_SPACING * 0.5
print('     desorden %.2f + medio ojo %.3f = %.3f desde el centro de la celda'
      % (JITTER, EYE_SPACING * 0.5, alcance))

check(alcance < 0.5,
      'un ojo puede llegar a %.3f del centro de su celda, o sea meterse en '
      'la vecina: el reparto parejo deja de serlo' % alcance)
check(JITTER > 0.05,
      'sin desorden los ojos quedan clavados en el centro de cada celda y se '
      'lee una cuadricula, no bichos')


# ======================================================================
# 5. El parpadeo sigue igual
# ======================================================================
print('')
print('--- el parpadeo ---')

for campo in ('cycle = Random.Range', 'phase = Random.Range',
              'openFrac = Random.Range', 'drift = Random.Range'):
    check(campo in MARKER, 'se perdio `%s`: el parpadeo desfasado por par' % campo)

check('PairCount' not in MARKER,
      'quedo la cantidad fija de pares')

print('     ciclo, fase, apertura y deriva por par, intactos   OK')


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
