# -*- coding: utf-8 -*-
"""El circuito del librero, a escala real, con cero, uno, dos y tres libros.

Los numeros los comprueba `sim_circuito_librero.py`. Esto es para lo otro:
que se VEA que la corriente llega mas lejos con cada libro, que el hueco se
lee como hueco y que el libro puesto se lee como una pieza encajada.

La escala no se inventa: la camara usa `baseZoom = 5.4` de tamanio
ortografico sobre una pantalla de 600 px de alto, asi que una unidad de mundo
son 600 / (2 * 5.4) = 55.6 px. El dibujo se amplia x3 al final para poder
mirarlo, pero todo se calcula a tamanio de juego.

    python Tools/render_circuito_librero.py
"""
import io
import math
import os
import re

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


INF = read('BookshelfInfinity.cs')
DOOR = read('LevelExitDoor.cs')
LOCKS = read('LockColors.cs')


def num(src, name, suf='f'):
    m = re.search(r'%s = ([0-9.]+)%s' % (name, suf), src)
    assert m, name
    return float(m.group(1))


CELLS = int(num(INF, 'Cells', ';'))
GAMES = 3
DOT = num(INF, 'DotSize')
BALL = DOT * 2.6
BOOK_H = num(INF, 'BookHeight')
LIFT = num(INF, 'LiftOverLocks')
OFF_A = float(re.search(r'Off = new Color\([0-9.f, ]*?([0-9.]+)f\);', INF).group(1))
_a = re.search(r'LobeAspect = ([0-9.]+)f / ([0-9.]+)f;', INF)
ASPECT = float(_a.group(1)) / float(_a.group(2))

SPACING = num(DOOR, 'lockIconSpacing')
SCALE = num(DOOR, 'lockIconScale')

PPU = 600.0 / (2 * 5.4)
ROW = 2 * SPACING + SCALE
LW, LH = ROW * 0.5, ROW * 0.5 * ASPECT

CROSS_A, CROSS_B = CELLS // 4, CELLS * 3 // 4

# El librero se dibuja a la IZQUIERDA del ocho, asi que la corriente entra por
# la punta izquierda — que es lo que decide `BookshelfInfinity.BuildRing`
# (`transform.position.x < ring.position.x ? FarTip : 0`). Poner la entrada en
# la otra punta dibujaria un cable cruzando todo el ocho, que es justamente lo
# que el codigo evita.
ENTRY = CELLS // 2

FLOOR = (118, 112, 104)
LIGHT = (225, 232, 250)
ON = (255, 255, 255)
GAP = (13, 10, 18)
SPARK = (140, 229, 255)

# LockColors.Palette, leida del C#.
PALETTE = [tuple(int(float(v) * 255) for v in m)
           for m in re.findall(r'new Color\(([0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f\)', LOCKS)][:3]


def even_points():
    fine = [(math.cos(i / 2048 * 2 * math.pi) * LW,
             math.sin(i / 2048 * 2 * math.pi) * math.cos(i / 2048 * 2 * math.pi) * LH * 2)
            for i in range(2049)]
    run = [0.0]
    for i in range(2048):
        run.append(run[-1] + math.hypot(fine[i + 1][0] - fine[i][0],
                                        fine[i + 1][1] - fine[i][1]))
    step = run[2048] / CELLS
    out, at = [], 0
    for i in range(CELLS):
        while at < 2048 and run[at + 1] < i * step:
            at += 1
        out.append(fine[at])
    return out


def lay_out(entry):
    slots = []
    for game in range(GAMES):
        base = (entry + (game + 1) * CELLS // (GAMES + 1)) % CELLS
        chosen = base
        for d in [0] + [x for n in range(1, 4) for x in (n, -n)]:
            cell = (base + d) % CELLS
            if cell in (entry, CROSS_A, CROSS_B) or cell in slots:
                continue
            chosen = cell
            break
        slots.append(chosen)
    return slots


def reach(slots, delivered):
    for step in range(1, CELLS):
        cell = (ENTRY + step) % CELLS
        for game, at in enumerate(slots):
            if at == cell and game not in delivered:
                return step
    return CELLS


def main():
    pts = even_points()
    slots = lay_out(ENTRY)

    panel_w, panel_h = 150, 150
    img = Image.new('RGB', (panel_w * 4, panel_h), FLOOR)
    px = img.load()

    def disc(cx, cy, r, col, a=1.0):
        for dy in range(-r, r + 1):
            for dx in range(-r, r + 1):
                if dx * dx + dy * dy > r * r:
                    continue
                x, y = int(cx + dx), int(cy + dy)
                if not (0 <= x < img.size[0] and 0 <= y < img.size[1]):
                    continue
                b = px[x, y]
                px[x, y] = tuple(int(b[k] * (1 - a) + col[k] * a) for k in range(3))

    def box(cx, cy, w, h, col):
        for y in range(int(cy - h / 2), int(cy + h / 2)):
            for x in range(int(cx - w / 2), int(cx + w / 2)):
                if 0 <= x < img.size[0] and 0 <= y < img.size[1]:
                    px[x, y] = col

    for panel in range(4):
        ox = panel * panel_w
        delivered = set(range(panel))
        got = reach(slots, delivered)
        closed = got >= CELLS

        cx = ox + panel_w / 2.0
        lock_y = panel_h - 30
        ring_y = lock_y - (SCALE * 0.5 + LH + LIFT) * PPU

        # los tres candados
        for i in range(3):
            box(cx + (-SPACING + i * SPACING) * PPU, lock_y,
                SCALE * PPU, SCALE * PPU, PALETTE[i])

        # el cable a los candados: solo cuando cerro
        if closed:
            for y in range(int(ring_y), int(lock_y)):
                for d in (-1, 0, 1):
                    if 0 <= int(cx + d) < img.size[0]:
                        px[int(cx + d), y] = SPARK

        # el ocho
        lit_cells = {(ENTRY + s) % CELLS for s in range(got + 1)} if got > 0 else set()
        if closed:
            lit_cells = set(range(CELLS))

        for i, (x0, y0) in enumerate(pts):
            x, y = cx + x0 * PPU, ring_y - y0 * PPU
            gap = i in slots and slots.index(i) not in delivered
            r = max(1, int(round(DOT * PPU * 0.5)))

            if gap:
                disc(x, y, r, GAP)
            elif i in lit_cells:
                disc(x, y, r, ON)
            else:
                disc(x, y, r, LIGHT, OFF_A)

        # los libros puestos
        for game in delivered:
            x, y = cx + pts[slots[game]][0] * PPU, ring_y - pts[slots[game]][1] * PPU
            w = int(BOOK_H * PPU * 0.72)
            h = int(BOOK_H * PPU)
            col = PALETTE[game] if not (slots[game] in lit_cells) else tuple(
                int(PALETTE[game][k] * 0.4 + 255 * 0.6) for k in range(3))
            box(x, y, w, h, col)

        # la bola, donde murio el pulso
        if not closed:
            cell = (ENTRY + got) % CELLS
            bx, by = cx + pts[cell][0] * PPU, ring_y - pts[cell][1] * PPU
            disc(bx, by, max(2, int(round(BALL * PPU * 0.5))), SPARK)

        # el cable del librero, saliendo de la esquina de arriba
        ex, ey = cx + pts[ENTRY][0] * PPU, ring_y - pts[ENTRY][1] * PPU
        shelf_x, shelf_y = ox + 16, ring_y + 26
        box(shelf_x, shelf_y, 22, 30, (96, 66, 42))
        corner = (shelf_x + 11, shelf_y - 15)
        steps = 26
        for s in range(steps + 1):
            t = s / float(steps)
            x = corner[0] + (ex - corner[0]) * t
            y = corner[1] + (ey - corner[1]) * t
            if 0 < s < steps and not closed:
                x += math.sin(s * 1.9) * 2.0
                y += math.cos(s * 1.4) * 2.0
            disc(x, y, 1, SPARK)

        # separador
        if panel > 0:
            for y in range(panel_h):
                px[ox, y] = (70, 66, 62)

    img = img.resize((img.size[0] * 3, img.size[1] * 3), Image.NEAREST)
    out = os.path.join(HERE, 'circuito_librero.png')
    img.save(out)

    print('huecos en %s | entrada %d | cruces %d y %d' % (slots, ENTRY, CROSS_A, CROSS_B))
    for n in range(4):
        got = reach(slots, set(range(n)))
        print('  %d libro(s): la corriente llega al paso %2d de %d%s'
              % (n, got, CELLS, '  (vuelta completa, pasa a la puerta)'
                 if got >= CELLS else ''))
    print(out)


if __name__ == '__main__':
    main()
