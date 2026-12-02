# -*- coding: utf-8 -*-
"""El infinito del librero, al tamanio EXACTO que lo ve el jugador.

Hace falta un dibujo y no solo numeros porque la mitad del reporte era "casi
no se mira", y eso no se juzga leyendo constantes.

La escala no se inventa: la camara usa `baseZoom = 5.4` de tamanio
ortografico sobre una pantalla de 600 px de alto, asi que una unidad de mundo
son 600 / (2 * 5.4) = 55.6 px. El fondo es el gris claro del piso del
calabozo, que es sobre lo que el ocho tiene que destacar.

Izquierda el de antes (tres unidades de ancho, colgado del librero, apagado
al 25%). Derecha el de ahora, encima de los tres candados.

    python Tools/render_infinito.py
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


def num(src, name, suf='f'):
    m = re.search(r'%s = ([0-9.]+)%s' % (name, suf), src)
    assert m, name
    return float(m.group(1))


CELLS = int(num(INF, 'Cells', ';'))
FINE = int(num(INF, 'Fine', ';'))
DOT = num(INF, 'DotSize')
LIFT = num(INF, 'LiftOverLocks')
OFF_A = float(re.search(r'Off = new Color\([0-9.f, ]*?([0-9.]+)f\);', INF).group(1))
_a = re.search(r'LobeAspect = ([0-9.]+)f / ([0-9.]+)f;', INF)
ASPECT = float(_a.group(1)) / float(_a.group(2))

SPACING = num(DOOR, 'lockIconSpacing')
SCALE = num(DOOR, 'lockIconScale')
LOCKS = 3

PPU = 600.0 / (2 * 5.4)
ROW = (LOCKS - 1) * SPACING + SCALE

FLOOR = (118, 112, 104)
LIGHT = (225, 232, 250)
BLACK = (13, 10, 18)


def even(lw, lh, n):
    """Las `n` luces repartidas por distancia recorrida. Igual que `SpaceEvenly`."""
    fine = [(math.cos(i / FINE * 2 * math.pi) * lw,
             math.sin(i / FINE * 2 * math.pi) * math.cos(i / FINE * 2 * math.pi) * lh * 2)
            for i in range(FINE + 1)]
    run = [0.0]
    for i in range(FINE):
        run.append(run[-1] + math.hypot(fine[i + 1][0] - fine[i][0],
                                        fine[i + 1][1] - fine[i][1]))
    step = run[FINE] / n
    out, at = [], 0
    for i in range(n):
        target = i * step
        while at < FINE and run[at + 1] < target:
            at += 1
        out.append(fine[at])
    return out


def by_angle(lw, lh, n):
    """Como se repartian antes: el mismo pedazo de vuelta a cada una."""
    return [(math.cos(i / n * 2 * math.pi) * lw,
             math.sin(i / n * 2 * math.pi) * math.cos(i / n * 2 * math.pi) * lh * 2)
            for i in range(n)]


def blocked_cells(n):
    """Los huecos, repartidos desde la entrada y esquivando los cruces.

    Es el mismo reparto que `BookshelfInfinity.LayOutSlots`. Antes aca habia
    la formula vieja (`n*(2g+1)/6`), que dejo de ser la del codigo cuando el
    circuito paso a entrar por la punta que mira al librero — y entonces este
    dibujo mostraba los huecos donde ya no estan."""
    entry = 0
    cross = (n // 4, n * 3 // 4)
    slots = []
    for game in range(LOCKS):
        base = (entry + (game + 1) * n // (LOCKS + 1)) % n
        chosen = base
        for d in [0] + [x for k in range(1, 4) for x in (k, -k)]:
            cell = (base + d) % n
            if cell == entry or cell in cross or cell in slots:
                continue
            chosen = cell
            break
        slots.append(chosen)
    return set(slots)


def main():
    W, H = 460, 230
    img = Image.new('RGB', (W, H), FLOOR)
    px = img.load()

    def blit(cx, cy, pts, dot, off, n):
        blocked = blocked_cells(n)
        r = max(1, int(round(dot * PPU * 0.5)))
        for i, (x0, y0) in enumerate(pts):
            x, y = cx + x0 * PPU, cy - y0 * PPU
            col, a = (BLACK, 0.95) if i in blocked else (LIGHT, off)
            for dy in range(-r, r + 1):
                for dx in range(-r, r + 1):
                    if dx * dx + dy * dy > r * r:
                        continue
                    A, B = int(x + dx), int(y + dy)
                    if 0 <= A < W and 0 <= B < H:
                        b = px[A, B]
                        px[A, B] = tuple(int(b[k] * (1 - a) + col[k] * a) for k in range(3))

    def locks(cx, ly):
        tint = [(170, 60, 60), (60, 95, 180), (195, 175, 60)]
        for i in range(LOCKS):
            x = cx + (-(LOCKS - 1) * SPACING * 0.5 + i * SPACING) * PPU
            for yy in range(int(ly - SCALE * PPU / 2), int(ly + SCALE * PPU / 2)):
                for xx in range(int(x - SCALE * PPU / 2), int(x + SCALE * PPU / 2)):
                    if 0 <= xx < W and 0 <= yy < H:
                        px[xx, yy] = tint[i]

    blit(118, 95, by_angle(1.5, 0.62, 44), 0.1, 0.25, 44)

    lw, lh = ROW * 0.5, ROW * 0.5 * ASPECT
    ly = 195
    locks(340, ly)
    blit(340, ly - (SCALE * 0.5 + lh + LIFT) * PPU, even(lw, lh, CELLS), DOT, OFF_A, CELLS)

    out = os.path.join(HERE, 'infinito.png')
    img.save(out)

    print('escala: %.1f px por unidad de mundo' % PPU)
    print('ANTES  %2d luces de %.1f px | ocho de %3.0f px de ancho | apagado al %d%%'
          % (44, 0.1 * PPU, 3.0 * PPU, 25))
    print('AHORA  %2d luces de %.1f px | ocho de %3.0f px de ancho | apagado al %d%%'
          % (CELLS, DOT * PPU, lw * 2 * PPU, OFF_A * 100))
    print('la fila de candados mide %.2f u (%.0f px): el ocho mide lo mismo'
          % (ROW, ROW * PPU))
    print(out)


if __name__ == '__main__':
    main()
