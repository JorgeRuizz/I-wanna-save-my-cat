# -*- coding: utf-8 -*-
"""Comprueba que el mapa del minijuego 1 sea UN pasillo y no un laberinto.

LO QUE SE PIDIO Y HAY QUE DEMOSTRAR: "un unico camino principal, sin cruces ni
bifurcaciones". Eso no se ve mirando una captura — un mapa puede verse
perfectamente lineal y tener una segunda abertura entre dos carriles que lo
convierte en un atajo. Y tampoco alcanza con leer el generador: lo que importa
es el resultado despues de tallar los peligros encima.

LA PRUEBA QUE DE VERDAD LO DEMUESTRA son las paredes entre carriles. Si entre
un carril y el siguiente hay EXACTAMENTE una abertura, y es contigua y del
ancho del pasillo, entonces no existe una segunda ruta: para pasar de un
carril al otro hay un solo lugar. Con dos aberturas habria un bucle, y con un
bucle hay bifurcacion aunque el dibujo parezca un pasillo.

Ademas se comprueba lo de siempre: que el recorrido completo —inicio, llave,
candado— siga siendo caminable despues de repartir huecos y lava.

Mirror de AbilityBookMiniMap.CarveSerpentine / Dig / CarveHoles / CarveLava.
"""
import random
import sys
from collections import deque

CORRIDOR = 3                  # AbilityBookMiniMap.CorridorWidth
WALL = 2                      # AbilityBookMiniMap.WallThickness
MARGIN = 2                    # AbilityBookMiniMap.Margin
LANE_LEN = 46                 # AbilityBookMiniMap.LaneLength


def dims(lanes):
    w = LANE_LEN + MARGIN * 2
    h = MARGIN * 2 + lanes * CORRIDOR + (lanes - 1) * WALL
    return w, h


def carve(lanes):
    """Mirror exacto de CarveSerpentine, con el recorte de Dig."""
    W, H = dims(lanes)
    solid = [[True] * H for _ in range(W)]

    def dig(x, y):
        if x <= 1 or y <= 1 or x >= W - 2 or y >= H - 2:
            return
        solid[x][y] = False

    def rect(x0, y0, w, h):
        for y in range(y0, y0 + h):
            for x in range(x0, x0 + w):
                dig(x, y)

    route = []
    left, right = MARGIN, W - 1 - MARGIN

    for lane in range(lanes):
        bottom = MARGIN + lane * (CORRIDOR + WALL)
        middle = bottom + CORRIDOR // 2

        rect(left, bottom, right - left + 1, CORRIDOR)

        to_right = lane % 2 == 0
        xs = range(left, right + 1) if to_right else range(right, left - 1, -1)
        for x in xs:
            route.append((x, middle))

        if lane == lanes - 1:
            break

        turn_x = right - CORRIDOR + 1 if to_right else left
        next_bottom = bottom + CORRIDOR + WALL

        rect(turn_x, bottom, CORRIDOR, next_bottom + CORRIDOR - bottom)

        turn_middle = turn_x + CORRIDOR // 2
        next_middle = next_bottom + CORRIDOR // 2
        for y in range(middle + 1, next_middle + 1):
            route.append((turn_middle, y))

    return solid, route, W, H


def openings_between_lanes(solid, lanes, W, H):
    """Cuantas aberturas hay en cada tabique entre carriles, y si son
    contiguas. Es la prueba de que no hay segunda ruta."""
    report = []

    for lane in range(lanes - 1):
        bottom = MARGIN + lane * (CORRIDOR + WALL)
        wall_rows = range(bottom + CORRIDOR, bottom + CORRIDOR + WALL)

        # Una columna esta "abierta" si TODO el tabique esta tallado ahi.
        open_cols = [x for x in range(W)
                     if all(not solid[x][y] for y in wall_rows)]

        contiguous = (len(open_cols) == 0 or
                      open_cols == list(range(open_cols[0], open_cols[0] + len(open_cols))))

        report.append((len(open_cols), contiguous))

    return report


def floor_hugs_path(solid, route, W, H):
    """Todo el piso esta pegado al recorrido: no hay salas ni recovecos."""
    near = set()
    half = CORRIDOR // 2

    for (x, y) in route:
        for dy in range(-half, half + 1):
            for dx in range(-half, half + 1):
                near.add((x + dx, y + dy))

    extra = 0
    for y in range(H):
        for x in range(W):
            if not solid[x][y] and (x, y) not in near:
                extra += 1

    return extra


def hazards(rng, solid, route, W, H, key, start, goal):
    holes, lava = set(), set()

    def walkable(a, b):
        seen = {a}
        q = deque([a])
        while q:
            c = q.popleft()
            if c == b:
                return True
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                n = (c[0] + dx, c[1] + dy)
                if n in seen or not (0 <= n[0] < W and 0 <= n[1] < H):
                    continue
                if solid[n[0]][n[1]] or n in holes or n in lava:
                    continue
                seen.add(n)
                q.append(n)
        return False

    def route_ok():
        return walkable(start, key) and walkable(key, goal)

    # CarveHoles
    wanted, placed = rng.randint(10, 18), 0
    for _ in range(70):
        if placed >= wanted:
            break
        c = (rng.randrange(2, W - 2), rng.randrange(2, H - 2))
        if solid[c[0]][c[1]] or c in holes:
            continue
        if (c[0] - start[0]) ** 2 + (c[1] - start[1]) ** 2 < 16:
            continue
        if (c[0] - goal[0]) ** 2 + (c[1] - goal[1]) ** 2 < 16:
            continue
        holes.add(c)
        if not route_ok():
            holes.discard(c)
        else:
            placed += 1

    # CarveLava: charcos de 2 a 4
    pools = 3 + 1 * 3
    for _ in range(pools * 6):
        if pools <= 0:
            break
        c = (rng.randrange(2, W - 2), rng.randrange(2, H - 2))
        if solid[c[0]][c[1]] or c in holes or c in lava:
            continue
        if (c[0] - start[0]) ** 2 + (c[1] - start[1]) ** 2 < 25:
            continue
        if (c[0] - goal[0]) ** 2 + (c[1] - goal[1]) ** 2 < 25:
            continue
        pool = [c]
        for _ in range(rng.randint(1, 3)):
            g = pool[rng.randrange(len(pool))]
            n = (g[0] + rng.randint(-1, 1), g[1] + rng.randint(-1, 1))
            if 0 <= n[0] < W and 0 <= n[1] < H and not solid[n[0]][n[1]] \
                    and n not in holes and n not in lava and n not in pool:
                pool.append(n)
        for n in pool:
            lava.add(n)
        if route_ok():
            pools -= 1
        else:
            for n in pool:
                lava.discard(n)

    return holes, lava, route_ok()


def shelters_on(solid, route, holes, lava, snow, W, H):
    """Mirror de CarveShelters: una cruz de 5 cada `spacing` casillas."""
    placed = []
    taken = set()
    spacing = max(24, min(60, len(route) // 7))

    def fits(c):
        for n in (c, (c[0], c[1] + 1), (c[0], c[1] - 1), (c[0] - 1, c[1]), (c[0] + 1, c[1])):
            if n[0] <= 0 or n[1] <= 0 or n[0] >= W - 1 or n[1] >= H - 1:
                return False
            if solid[n[0]][n[1]] or n in holes or n in lava or n in snow or n in taken:
                return False
        return True

    for i in range(spacing, len(route) - CORRIDOR, spacing):
        c = route[i]
        if not fits(c):
            continue
        for n in (c, (c[0], c[1] + 1), (c[0], c[1] - 1), (c[0] - 1, c[1]), (c[0] + 1, c[1])):
            taken.add(n)
        placed.append(c)

    return placed


# BalanceMiniGame.TimeLimit, en segundos
LIMITS = {"Facil": 360, "Normal": 300, "Dificil": 240}

# Velocidad efectiva en un pasillo con codos: mas baja que las 5.5 casillas/s
# de linea recta, porque cada giro de 180 grados cuesta frenar y reorientar.
SPEED = 3.0


def main():
    print("geometria del minijuego 1: un pasillo, no un laberinto")
    print()
    print("%-9s %7s %9s %8s %9s %9s %9s" %
          ("dificultad", "carriles", "mapa", "camino", "min (3/s)", "reloj", "refugios"))
    print("-" * 70)

    tight = []
    bad_openings = 0
    bad_routes = 0
    extra_total = 0
    maps = 0

    for label, factor in (("Facil", 2.2), ("Normal", 2.55), ("Dificil", 2.8)):
        lanes = max(4, min(12, int(round(3.2 * factor))))
        solid, route, W, H = carve(lanes)

        # 1) Las aberturas entre carriles: una sola y contigua.
        for count, contiguous in openings_between_lanes(solid, lanes, W, H):
            if count != CORRIDOR or not contiguous:
                bad_openings += 1

        # 2) Nada de piso fuera del pasillo.
        extra = floor_hugs_path(solid, route, W, H)
        extra_total += extra

        # 3) El recorrido sobrevive a los peligros, en muchos sorteos.
        key = route[max(1, min(len(route) - 2, int(round(len(route) * 0.6))))]
        for seed in range(40):
            rng = random.Random(seed)
            _, _, ok = hazards(rng, solid, route, W, H, key, route[0], route[-1])
            maps += 1
            if not ok:
                bad_routes += 1

        rng = random.Random(1)
        holes, lv, _ = hazards(rng, solid, route, W, H, key, route[0], route[-1])
        nests = shelters_on(solid, route, holes, lv, set(), W, H)

        minutes = len(route) / SPEED / 60.0
        limit = LIMITS[label] / 60.0

        if minutes > limit * 0.8:
            tight.append((label, minutes, limit))

        print("%-9s %7d %9s %8d %9.1f %8.1f' %9d" %
              (label, lanes, "%dx%d" % (W, H), len(route), minutes, limit, len(nests)))

    print()
    print("tabiques con mas de una abertura:  %d" % bad_openings)
    print("piso fuera del pasillo:            %d casillas" % extra_total)
    print("mapas con el recorrido cortado:    %d de %d" % (bad_routes, maps))

    for label, minutes, limit in tight:
        print("AJUSTADO: %s pide %.1f min de los %.1f del reloj" % (label, minutes, limit))

    ok = bad_openings == 0 and extra_total == 0 and bad_routes == 0 and not tight
    print()
    print("RESULTADO: " + ("OK" if ok else "FALLA"))
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
