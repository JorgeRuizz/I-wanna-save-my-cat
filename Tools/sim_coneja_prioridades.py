# -*- coding: utf-8 -*-
"""La coneja guia: a QUE va, en que orden, y cada cuanto no va a nada.

EL REPORTE

  "Conejo de pascua siempre esta siguiendo al player en el primer nivel y
   deberia comportarse normal: seguir cosas utiles para el player con
   prioridad; 1 huevos, 2 alternar entre gatitos enjaulados y cofre abierto
   sin recoger, 3 cajas de loot."

LO QUE SE MIDE

  1. EL ORDEN. Escenarios armados a mano donde se sabe cual tiene que ganar.

  2. ALTERNAR SIN IR Y VENIR. Si el escalon 2 sorteara en cada replanteo,
     una jaula a la izquierda y un cofre a la derecha la harian oscilar sin
     llevar a ningun lado. Se comprueba que se queda con lo elegido hasta
     que desaparece, y que recien ahi cambia de tipo.

  3. CADA CUANTO NO TIENE NADA. Esto es el defecto reportado: si el ancla se
     cae al jugador, la coneja orbita al jugador y se lee como que lo sigue.
     Se mide sobre pisos al azar con los numeros reales del proyecto.

LOS NUMEROS NO SE INVENTAN

  Mapa: lado corto 42-56 celdas (`minShortSide`/`maxShortSide`) con
  `referenceArea` 726 -> del orden de 45 x 48 unidades.
  Huevos: 3 a 13 por piso (`EggHuntProgress.Min/MaxEggsPerFloor`).
  Gatitos: 1 a 3 (`maxTrappedCats`), mas rescates de jefe.
  Cajas: 2, contadas en `SampleScene.unity`.
  Cofres: 2, idem — y solo cuentan si estan abiertos sin recoger.

Los controles reproducen lo viejo y tienen que FALLAR.

    python Tools/sim_coneja_prioridades.py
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


RABBIT = read('EasterRabbit.cs')
CHEST = read('Chest.cs')

GUIDE_RANGE = float(re.search(r'GuideRange = ([0-9.]+)f', RABBIT).group(1))
ORBIT = float(re.search(r'OrbitCells = (\d+)', RABBIT).group(1))
HALF_W = float(re.search(r'ViewHalfWidth = ([0-9.]+)f', RABBIT).group(1))
HALF_H = float(re.search(r'ViewHalfHeight = ([0-9.]+)f', RABBIT).group(1))
MARGIN = float(re.search(r'ViewMargin = ([0-9.]+)f', RABBIT).group(1))

LEAD_X = HALF_W - ORBIT - MARGIN
LEAD_Y = HALF_H - ORBIT - MARGIN

MAP_W, MAP_H = 45.0, 48.0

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
# El mismo algoritmo que `EasterRabbit.TryPickTarget`, en Python
# ======================================================================

class Guide(object):
    """Un candidato es (x, y, clase): 'huevo', 'gato', 'cofre' o 'caja'."""

    def __init__(self, rango=GUIDE_RANGE, escalones=None):
        self.rango = rango
        # El control vuelve a las dos listas de antes, mezcladas y sin orden.
        self.escalones = escalones or [['huevo'], ['gato', 'cofre'], ['caja']]
        self.tier2_id = None
        self.tier2_cat = True

    def _nearest(self, player, items):
        best, pick = self.rango ** 2, None
        for it in items:
            d = (it[0] - player[0]) ** 2 + (it[1] - player[1]) ** 2
            if d < best:
                best, pick = d, it
        return pick

    def pick(self, player, world):
        for escalon in self.escalones:
            if len(escalon) == 2:
                got = self._tier_two(player, world, escalon)
            else:
                got = self._nearest(player, [w for w in world if w[2] in escalon])
            if got is not None:
                return got
        return None

    def _tier_two(self, player, world, escalon):
        gatos = [w for w in world if w[2] == escalon[0]]
        cofres = [w for w in world if w[2] == escalon[1]]

        # Lo elegido sigue valiendo mientras exista y este cerca.
        if self.tier2_id is not None:
            viven = gatos if self.tier2_cat else cofres
            for it in viven:
                if id(it) != self.tier2_id:
                    continue
                d = (it[0] - player[0]) ** 2 + (it[1] - player[1]) ** 2
                if d <= self.rango ** 2:
                    return it
                break
            # Se perdio: le toca al otro tipo.
            self.tier2_cat = not self.tier2_cat
            self.tier2_id = None

        for intento in range(2):
            cats = self.tier2_cat if intento == 0 else not self.tier2_cat
            got = self._nearest(player, gatos if cats else cofres)
            if got is not None:
                self.tier2_id = id(got)
                self.tier2_cat = cats
                return got
        return None


def anchor(player, target):
    """El ancla, con el tope de pantalla. Igual que `GuideAnchor`."""
    if target is None:
        return player
    lx = max(-LEAD_X, min(LEAD_X, target[0] - player[0]))
    ly = max(-LEAD_Y, min(LEAD_Y, target[1] - player[1]))
    return (player[0] + lx, player[1] + ly)


# ======================================================================
# 1. El orden
# ======================================================================
print('--- el orden de prioridades ---')
print('     alcance: %.0f u   adelanto maximo: %.1f x %.1f u' % (GUIDE_RANGE, LEAD_X, LEAD_Y))

P = (0.0, 0.0)

casos = [
    ('un huevo lejos le gana a una caja al lado',
     [(8.0, 0.0, 'huevo'), (1.0, 0.0, 'caja')], 'huevo'),
    ('un huevo lejos le gana a un gatito al lado',
     [(8.0, 0.0, 'huevo'), (1.0, 0.0, 'gato')], 'huevo'),
    ('sin huevos, el gatito le gana a la caja',
     [(8.0, 0.0, 'gato'), (1.0, 0.0, 'caja')], 'gato'),
    ('sin huevos, el cofre abierto le gana a la caja',
     [(8.0, 0.0, 'cofre'), (1.0, 0.0, 'caja')], 'cofre'),
    ('si solo queda la caja, va a la caja',
     [(3.0, 0.0, 'caja')], 'caja'),
]

for titulo, mundo, esperado in casos:
    got = Guide().pick(P, mundo)
    ok = got is not None and got[2] == esperado
    print('     %-45s -> %s' % (titulo, got[2] if got else 'NADA'))
    check(ok, 'rompe la prioridad: %s (eligio %s)'
          % (titulo, got[2] if got else 'nada'))

# Sin nada, vuelve al jugador. Es el unico caso en que debe seguirlo.
check(Guide().pick(P, []) is None,
      'con el piso vacio deberia volver al jugador')


# ======================================================================
# 2. Alternar sin ir y venir
# ======================================================================
print('')
print('--- alternar ---')

gato = (6.0, 0.0, 'gato')
cofre = (-6.0, 0.0, 'cofre')
mundo = [gato, cofre]

g = Guide()
primera = g.pick(P, mundo)
estable = [g.pick(P, mundo)[2] for _ in range(8)]
print('     ocho replanteos seguidos con un gatito y un cofre: %s'
      % ' '.join(estable))
check(len(set(estable)) == 1,
      'oscila entre los dos tipos en vez de quedarse con uno: la coneja '
      'iria y vendria sin llevar a ningun lado')

# Cuando el elegido desaparece, le toca al otro tipo.
sin_el_elegido = [w for w in mundo if w[2] != primera[2]]
segunda = g.pick(P, sin_el_elegido)
print('     cuando %s desaparece, pasa a: %s' % (primera[2], segunda[2]))
check(segunda[2] != primera[2],
      'al perder el elegido no cambia de tipo: no alterna')

# Y si del tipo que toca no hay nada, usa el otro en vez de perder el turno.
g2 = Guide()
g2.tier2_cat = False                       # le "tocaria" cofre
solo_gato = [gato]
check(g2.pick(P, solo_gato) is not None,
      'si del tipo que toca no hay nada, se queda sin destino pudiendo ir '
      'al otro')
print('     con un solo tipo disponible, no pierde el turno   OK')


# ======================================================================
# 3. Cada cuanto no tiene nada que mostrar
# ======================================================================
print('')
print('--- cada cuanto se queda sin destino ---')


def piso(rng):
    """Un piso al azar con los numeros reales del proyecto."""
    mundo = []
    for _ in range(rng.randint(3, 13)):
        mundo.append((rng.uniform(0, MAP_W), rng.uniform(0, MAP_H), 'huevo'))
    for _ in range(rng.randint(1, 3)):
        mundo.append((rng.uniform(0, MAP_W), rng.uniform(0, MAP_H), 'gato'))
    for _ in range(2):
        mundo.append((rng.uniform(0, MAP_W), rng.uniform(0, MAP_H), 'caja'))
    # Los cofres solo cuentan abiertos sin recoger: no siempre los hay.
    if rng.random() < 0.3:
        mundo.append((rng.uniform(0, MAP_W), rng.uniform(0, MAP_H), 'cofre'))
    return mundo


def medir(rango, escalones, pisos=400, pasos=120):
    """Devuelve (fraccion sin destino, adelanto medio hacia el destino)."""
    rng = random.Random(20261124)
    sin_destino = 0
    total = 0
    sesgo = 0.0

    for _ in range(pisos):
        mundo = piso(rng)
        guide = Guide(rango, [list(e) for e in escalones])
        player = [rng.uniform(5, MAP_W - 5), rng.uniform(5, MAP_H - 5)]

        for _ in range(pasos):
            # El jugador deambula; lo que se mide es la coneja, no el.
            player[0] = min(MAP_W, max(0.0, player[0] + rng.uniform(-0.9, 0.9)))
            player[1] = min(MAP_H, max(0.0, player[1] + rng.uniform(-0.9, 0.9)))

            p = (player[0], player[1])
            target = guide.pick(p, mundo)
            total += 1

            if target is None:
                sin_destino += 1
                continue

            a = anchor(p, target)
            d = math.hypot(target[0] - p[0], target[1] - p[1])
            if d > 0.01:
                # Cuanto del camino hacia la cosa recorre el ancla.
                avance = ((a[0] - p[0]) * (target[0] - p[0])
                          + (a[1] - p[1]) * (target[1] - p[1])) / d
                sesgo += avance

    return sin_destino / float(total), sesgo / float(total)


VIEJO = [['huevo', 'gato']]          # las dos listas de antes, sin orden
NUEVO = [['huevo'], ['gato', 'cofre'], ['caja']]

sin_viejo, sesgo_viejo = medir(9.0, VIEJO)
sin_nuevo, sesgo_nuevo = medir(GUIDE_RANGE, NUEVO)

print('     antes (alcance 9, huevos+gatitos sin orden):')
print('        sin destino el %.0f%% del tiempo, adelanto medio %.2f u'
      % (sin_viejo * 100, sesgo_viejo))
print('     ahora (alcance %.0f, tres escalones):' % GUIDE_RANGE)
print('        sin destino el %.0f%% del tiempo, adelanto medio %.2f u'
      % (sin_nuevo * 100, sesgo_nuevo))

check(sin_nuevo <= 0.05,
      'se queda sin destino el %.0f%% del tiempo: con el ancla en el '
      'jugador, orbitar al jugador ES seguirlo' % (sin_nuevo * 100))

check(sesgo_nuevo >= LEAD_X * 0.8,
      'el adelanto medio es %.2f u sobre un tope de %.2f: no se lee como '
      'que va a algun lado' % (sesgo_nuevo, LEAD_X))

control(sin_viejo > 0.15,
        'con el alcance de 9 y solo huevos y gatitos, la coneja se quedaba '
        'sin destino el %.0f%% del tiempo — y ese rato orbita al jugador, '
        'que es el defecto reportado' % (sin_viejo * 100))

control(sesgo_viejo < sesgo_nuevo * 0.9,
        'y cuando lo tenia se adelantaba %.2f u contra las %.2f de ahora'
        % (sesgo_viejo, sesgo_nuevo))


# ======================================================================
# 4. Que el cableado exista de verdad
# ======================================================================
print('')
print('--- el cableado ---')

check('IsOpenAndUncollected' in CHEST,
      'el cofre no dice si quedo abierto sin recoger')
check('pendingAutoOpenClose' in CHEST.split('IsOpenAndUncollected')[1][:200],
      'la bandera del cofre no es la que se prende al abrirse solo')
check('IsOpenAndUncollected' in RABBIT, 'la coneja no mira los cofres')
check('BreakableCrate' in RABBIT, 'la coneja no mira las cajas de loot')
check('TrappedCat.CagedCats' in RABBIT, 'la coneja dejo de mirar los gatitos')
check('FindAvailableEggs' in RABBIT, 'la coneja dejo de mirar los huevos')

# Y que siga sin salirse de la pantalla: era el arreglo anterior y no puede
# perderse al cambiar la eleccion de destino.
check('Mathf.Clamp(lead.x' in RABBIT and 'Mathf.Clamp(lead.y' in RABBIT,
      'se perdio el tope de pantalla: la coneja volveria a escaparse')

print('     huevos, gatitos, cofres, cajas y el tope de pantalla   OK')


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
