# -*- coding: utf-8 -*-
"""Los ojos del hueco, en huecos de tres tamanios, a escala real de pantalla.

Los numeros los comprueba `sim_ojos_hueco.py`. Esto es para lo otro: que se
VEA que el pozo esta ocupado de punta a punta y que los ojos no quedan
amontonados sobre la escalera.

Arriba, como estaba: tres pares en 0.44 unidades, siempre, mida lo que mida
el hueco. Abajo, como queda.

La escala no se inventa: la camara usa `baseZoom = 5.4` sobre una pantalla de
600 px de alto, asi que una unidad de mundo son 55.6 px. Se amplia x2 al
final para poder mirarlo.

    python Tools/render_ojos_hueco.py
"""
import io
import math
import os
import random
import re

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, '..', 'Assets', 'Scripts')

MARKER = io.open(os.path.join(SRC, 'LadderSpawnMarker.cs'), encoding='utf-8').read()


def num(name, suf='f'):
    m = re.search(r'%s = ([0-9.]+)%s' % (name, suf), MARKER)
    assert m, name
    return float(m.group(1))


PER_CELL = num('PairsPerCell')
MIN_PAIRS = int(num('MinPairs', ';'))
MAX_PAIRS = int(num('MaxPairs', ';'))
JITTER = num('JitterInCell')
EYE_SPACING = num('EyeSpacing')
EYE_SIZE = num('EyeSize')

PPU = 600.0 / (2 * 5.4)

RIM = (96, 84, 76)          # la ceja de ladrillo: opaca
DARK = (16, 13, 18)         # el fondo del hueco
FLOOR = (118, 112, 104)
EYE = (255, 115, 51)
LADDER = (140, 104, 62)


def hole_cells(w, h):
    """Un hueco rectangular: `rim` es la fila de arriba, el resto `interior`.

    Es la misma particion que hace `ProceduralLevelGenerator.PaintHole`: una
    celda es ceja si la de arriba NO es del hueco y la de abajo SI."""
    rim, interior = [], []
    for x in range(w):
        for y in range(h):
            arriba_fuera = (y + 1) >= h
            abajo_dentro = (y - 1) >= 0
            if arriba_fuera and abajo_dentro:
                rim.append((x, y))
            else:
                interior.append((x, y))
    return rim, interior


def spread(cells, rng):
    """`LadderSpawnMarker.BuildPairsOver`: reparto, no sorteo."""
    wanted = max(MIN_PAIRS, min(MAX_PAIRS, int(round(len(cells) * PER_CELL))))
    bag = list(cells)
    rng.shuffle(bag)

    out = []
    for i in range(wanted):
        if i > 0 and i % len(bag) == 0:
            rng.shuffle(bag)
        cx, cy = bag[i % len(bag)]
        out.append((cx + rng.uniform(-JITTER, JITTER),
                    cy + rng.uniform(-JITTER, JITTER)))
    return out


def old_spread(ladder_cell, rng):
    """Como estaba: tres pares entre -0.22 y +0.22 bajo la escalera."""
    out = []
    for i in range(3):
        x = -0.22 + 0.44 * (i / 2.0)
        y = -0.34 - rng.uniform(0, 0.12)
        out.append((ladder_cell[0] + x, ladder_cell[1] + y))
    return out


def main():
    rng = random.Random(20261125)

    sizes = [(1, 2), (3, 3), (7, 5)]
    cell_px = int(PPU)
    pad = 10

    panel_w = max(w for w, _ in sizes) * cell_px + pad * 2
    panel_h = max(h for _, h in sizes) * cell_px + pad * 2
    img = Image.new('RGB', (panel_w * 3, panel_h * 2), FLOOR)
    px = img.load()

    def box(x0, y0, w, h, col):
        for y in range(int(y0), int(y0 + h)):
            for x in range(int(x0), int(x0 + w)):
                if 0 <= x < img.size[0] and 0 <= y < img.size[1]:
                    px[x, y] = col

    def eye_pair(ox, oy, cx, cy, hole_h):
        """Un par, en coordenadas de celda del hueco."""
        r = max(1, int(round(EYE_SIZE * PPU * 0.5)))
        for side in (-1, 1):
            wx = ox + pad + (cx + 0.5 + side * EYE_SPACING * 0.5) * cell_px
            wy = oy + pad + (hole_h - 1 - cy + 0.5) * cell_px
            for dy in range(-r, r + 1):
                for dx in range(-r, r + 1):
                    if dx * dx + dy * dy > r * r:
                        continue
                    x, y = int(wx + dx), int(wy + dy)
                    if 0 <= x < img.size[0] and 0 <= y < img.size[1]:
                        px[x, y] = EYE

    for col, (w, h) in enumerate(sizes):
        rim, interior = hole_cells(w, h)
        ladder = rim[len(rim) // 2]

        for row in range(2):
            ox = col * panel_w
            oy = row * panel_h

            # el hueco
            for (cx, cy) in rim + interior:
                color = RIM if (cx, cy) in rim else DARK
                if (cx, cy) == ladder:
                    color = LADDER
                box(ox + pad + cx * cell_px, oy + pad + (h - 1 - cy) * cell_px,
                    cell_px, cell_px, color)

            pares = old_spread(ladder, rng) if row == 0 else spread(interior or rim, rng)

            for (ex, ey) in pares:
                eye_pair(ox, oy, ex, ey, h)

            # separadores
            for y in range(img.size[1]):
                if ox > 0:
                    px[ox, y] = (70, 66, 62)
        for x in range(img.size[0]):
            px[x, panel_h] = (70, 66, 62)

    img = img.resize((img.size[0] * 2, img.size[1] * 2), Image.NEAREST)
    out = os.path.join(HERE, 'ojos_hueco.png')
    img.save(out)

    print('arriba como estaba, abajo como queda')
    print('%-10s %-8s %-8s %s' % ('hueco', 'ceja', 'oscuras', 'pares de ojos'))
    for (w, h) in sizes:
        rim, interior = hole_cells(w, h)
        n = max(MIN_PAIRS, min(MAX_PAIRS,
                               int(round(len(interior or rim) * PER_CELL))))
        print('%-10s %-8d %-8d antes 3  ->  ahora %d'
              % ('%dx%d' % (w, h), len(rim), len(interior), n))
    print(out)


if __name__ == '__main__':
    main()
