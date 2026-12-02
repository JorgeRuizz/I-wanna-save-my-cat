# -*- coding: utf-8 -*-
"""Simula el reparto de casillas de GridCrowding: mismo orden de candidatos,
misma capacidad, mismos desplazamientos y el mismo recorte por alcance."""
import math, random

CAPACITY = 3
SPREAD = 0.36
BACK = 0.5
MARGIN = 0.05
REACH = 1.05          # GridMovementMode.MeleeReachPerAxisOnRails
BODY = 0.64           # ancho del cuerpo de un goblin (medido del sprite)

NEIGHBOURS = [(1,0),(-1,0),(0,1),(0,-1),(1,1),(1,-1),(-1,1),(-1,-1)]


def offset_for(index, count, from_target):
    if count <= 1:
        return (0.0, 0.0)
    n = math.hypot(*from_target) or 1.0
    ux, uy = from_target[0] / n, from_target[1] / n
    vx, vy = -uy, ux
    if count == 2:
        k = -SPREAD if index == 0 else SPREAD
        return (vx * k, vy * k)
    if index == 0:
        return (-vx * SPREAD, -vy * SPREAD)
    if index == 1:
        return (vx * SPREAD, vy * SPREAD)
    return (-ux * BACK, -uy * BACK)


def clamp_to_reach(point, target):
    lim = REACH - MARGIN
    dx = max(-lim, min(lim, point[0] - target[0]))
    dy = max(-lim, min(lim, point[1] - target[1]))
    return (target[0] + dx, target[1] + dy)


def run(n_enemies, blocked=(), seed=1):
    random.seed(seed)
    target = (0.5, 0.5)                      # el jugador, en el centro de su celda
    target_cell = (0, 0)
    occupants = {}                           # celda -> [enemigos]
    no_slot = []

    for e in range(n_enemies):
        angle = random.uniform(0, 2 * math.pi)
        dist = random.uniform(2.5, 7.0)
        pos = (target[0] + math.cos(angle) * dist, target[1] + math.sin(angle) * dist)

        best, best_d = None, float('inf')
        for dx, dy in NEIGHBOURS:
            cell = (target_cell[0] + dx, target_cell[1] + dy)
            if cell in blocked:
                continue
            if len(occupants.get(cell, [])) >= CAPACITY:
                continue
            center = (cell[0] + 0.5, cell[1] + 0.5)
            d = (center[0] - pos[0]) ** 2 + (center[1] - pos[1]) ** 2
            if d < best_d:
                best_d, best = d, cell

        if best is None:
            no_slot.append(e)
            continue
        occupants.setdefault(best, []).append(e)

    stands = {}
    for cell, members in occupants.items():
        center = (cell[0] + 0.5, cell[1] + 0.5)
        for i, e in enumerate(members):
            off = offset_for(i, len(members), (center[0] - target[0], center[1] - target[1]))
            stands[e] = clamp_to_reach((center[0] + off[0], center[1] + off[1]), target)

    used = len(occupants)
    worst_cell = max((len(v) for v in occupants.values()), default=0)

    pairs = list(stands.items())
    min_gap = float('inf')
    for i in range(len(pairs)):
        for j in range(i + 1, len(pairs)):
            a, b = pairs[i][1], pairs[j][1]
            min_gap = min(min_gap, math.hypot(a[0] - b[0], a[1] - b[1]))

    out_of_reach = [e for e, p in stands.items()
                    if max(abs(p[0] - target[0]), abs(p[1] - target[1])) > REACH + 1e-6]

    return dict(colocados=len(stands), sin_casilla=len(no_slot), celdas=used,
                max_por_celda=worst_cell,
                sep_min=(0.0 if min_gap == float('inf') else min_gap),
                fuera_de_alcance=len(out_of_reach))


print("enemigos | colocados | sin casilla | celdas | max/celda | separacion min | fuera de alcance")
print("-" * 95)
for n in (2, 3, 4, 6, 8, 12, 18, 24, 25, 30):
    r = run(n)
    print("%8d | %9d | %11d | %6d | %9d | %14.2f | %s" %
          (n, r['colocados'], r['sin_casilla'], r['celdas'], r['max_por_celda'],
           r['sep_min'], r['fuera_de_alcance']))

print()
print("Con 3 de las 8 vecinas tapadas (pared / hueco):")
print("enemigos | colocados | sin casilla | celdas | max/celda | separacion min | fuera de alcance")
print("-" * 95)
for n in (6, 12, 15, 16):
    r = run(n, blocked={(1, 0), (1, 1), (0, 1)})
    print("%8d | %9d | %11d | %6d | %9d | %14.2f | %s" %
          (n, r['colocados'], r['sin_casilla'], r['celdas'], r['max_por_celda'],
           r['sep_min'], r['fuera_de_alcance']))

print()
print("Cuerpo de un goblin: %.2f de ancho. Separacion minima aceptable para que se" % BODY)
print("vean dos siluetas y no una: algo por encima de la mitad de eso (%.2f)." % (BODY / 2))
