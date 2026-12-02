# -*- coding: utf-8 -*-
"""Comprueba los rayos de la Grieta: rebote, velocidad y escala de la
inmovilizacion.

LAS DOS COSAS QUE HAY QUE DEMOSTRAR Y NO SE VEN JUGANDO:

1. QUE LA VELOCIDAD NO BAJA. Se pidio que el proyectil conserve su velocidad e
   inercia "sin perder velocidad por los rebotes", y a ojo eso es indistinguible
   de perder un 5% por choque. Aca se mide el modulo en cada paso de una
   trayectoria larga con muchos rebotes.

2. QUE UN DIRECTO SIEMPRE INMOVILIZA MAS QUE UNO REBOTADO. La duracion es
   ALEATORIA (se pidio asi), y en cuanto hay azar las bandas se pueden pisar:
   un rebotado con suerte podria durar mas que un directo con mala suerte, y el
   criterio 4 dejaria de cumplirse sin que nadie lo note. Aca se comprueba que
   las cuatro bandas no se solapen.

Mirror de RiftBolt.Advance / IsSolid y de sus tablas.
"""
import math
import random
import sys

SPEED = 7.2
MAX_BOUNCES = 3

SCALE = [1.0, 0.78, 0.60, 0.46]
STUN = [1.6, 1.1, 0.8, 0.55]
DAMAGE = [10, 8, 6, 5]

# RiftBolt.StunJitter
JITTER = 0.14

DT = 1.0 / 60.0


def make_room(w, h):
    """Una sala cerrada con un par de rocas adentro."""
    solid = [[False] * h for _ in range(w)]

    for x in range(w):
        solid[x][0] = solid[x][h - 1] = True
    for y in range(h):
        solid[0][y] = solid[w - 1][y] = True

    # Rocas sueltas: lo mismo que bloquea la nieve (DynamicObstacles).
    for (rx, ry) in ((5, 4), (9, 7), (3, 8), (12, 3)):
        if 0 < rx < w - 1 and 0 < ry < h - 1:
            solid[rx][ry] = True

    return solid


def fly(solid, w, h, start, heading, steps=4000):
    """Mirror de RiftBolt.Advance. Devuelve los modulos de velocidad vistos,
    cuantos rebotes hubo y si en algun momento quedo dentro de una pared."""
    x, y = start
    dx, dy = heading
    n = math.hypot(dx, dy)
    dx, dy = dx / n, dy / n

    bounces = 0
    speeds = []
    inside_wall = False
    alive_steps = 0

    def cell(px, py):
        return int(math.floor(px)), int(math.floor(py))

    def is_solid(px, py):
        cx, cy = cell(px, py)
        if cx < 0 or cy < 0 or cx >= w or cy >= h:
            return True
        return solid[cx][cy]

    for _ in range(steps):
        alive_steps += 1
        speeds.append(math.hypot(dx, dy) * SPEED)

        sx, sy = dx * SPEED * DT, dy * SPEED * DT
        nx, ny = x + sx, y + sy

        bx = is_solid(nx, y)
        by = is_solid(x, ny)
        bd = is_solid(nx, ny)

        if not bx and not by and not bd:
            x, y = nx, ny
            if is_solid(x, y):
                inside_wall = True
            continue

        if bounces >= MAX_BOUNCES:
            return speeds, bounces, inside_wall, alive_steps, "descargado"

        if bx:
            dx = -dx
        if by:
            dy = -dy
        if not bx and not by:
            dx, dy = -dx, -dy

        n = math.hypot(dx, dy)
        dx, dy = dx / n, dy / n

        bounces += 1

    return speeds, bounces, inside_wall, alive_steps, "sin chocar"


def main():
    print("rayos de la Grieta: rebote, velocidad e inmovilizacion")
    print()

    W, H = 16, 11
    solid = make_room(W, H)

    random.seed(3)

    worst_speed_drift = 0.0
    too_many = 0
    through_wall = 0
    flights = 0
    bounce_hist = [0, 0, 0, 0]

    for _ in range(4000):
        # Se lanza desde cualquier celda libre, en cualquier direccion.
        while True:
            sx = random.uniform(1.2, W - 1.2)
            sy = random.uniform(1.2, H - 1.2)
            if not solid[int(sx)][int(sy)]:
                break

        angle = random.uniform(0, 2 * math.pi)
        speeds, bounces, inside, steps, how = fly(
            solid, W, H, (sx, sy), (math.cos(angle), math.sin(angle)))

        flights += 1
        bounce_hist[min(bounces, 3)] += 1

        if bounces > MAX_BOUNCES:
            too_many += 1
        if inside:
            through_wall += 1

        drift = max(abs(s - SPEED) for s in speeds)
        worst_speed_drift = max(worst_speed_drift, drift)

    print("vuelos simulados:            %d" % flights)
    print("rebotes (0/1/2/3):           %s" % " / ".join(str(n) for n in bounce_hist))
    print("vuelos con mas de 3 rebotes: %d" % too_many)
    print("vuelos que entraron a pared: %d" % through_wall)
    print("mayor desvio de velocidad:   %.10f casillas/s" % worst_speed_drift)
    print()

    # ------------------------------------- las bandas de inmovilizacion
    print("%-10s %8s %8s %8s %7s" % ("rebotes", "tamanio", "min", "max", "dano"))
    print("-" * 46)

    bands = []
    for i in range(4):
        lo = STUN[i] * (1 - JITTER)
        hi = STUN[i] * (1 + JITTER)
        bands.append((lo, hi))
        print("%-10d %7.0f%% %8.2f %8.2f %7d" % (i, SCALE[i] * 100, lo, hi, DAMAGE[i]))

    overlaps = []
    for i in range(len(bands) - 1):
        if bands[i][0] <= bands[i + 1][1]:
            overlaps.append((i, i + 1))

    scale_drops = all(SCALE[i] > SCALE[i + 1] for i in range(len(SCALE) - 1))
    damage_drops = all(DAMAGE[i] > DAMAGE[i + 1] for i in range(len(DAMAGE) - 1))

    print()
    rows = [
        ("la velocidad no cambia en ningun rebote", worst_speed_drift < 1e-9),
        ("nunca mas de 3 rebotes", too_many == 0),
        ("nunca atraviesa una pared", through_wall == 0),
        ("el tamanio baja con cada rebote", scale_drops),
        ("el dano baja con cada rebote", damage_drops),
        ("un directo SIEMPRE inmoviliza mas que uno rebotado", not overlaps),
    ]

    ok = True
    for label, passed in rows:
        print("  [%s] %s" % ("OK" if passed else "FALLA", label))
        ok = ok and passed

    if overlaps:
        for a, b in overlaps:
            print("      se pisan las bandas de %d y %d rebotes: %.2f-%.2f contra %.2f-%.2f"
                  % (a, b, bands[a][0], bands[a][1], bands[b][0], bands[b][1]))

    print()
    print("RESULTADO: " + ("OK" if ok else "FALLA"))
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
