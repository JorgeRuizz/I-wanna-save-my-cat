# -*- coding: utf-8 -*-
"""Dibuja el librero leyendo el C#, para poder mirarlo sin abrir Unity.

====================== POR QUE RE-EJECUTAR EL DIBUJO Y NO DESCRIBIRLO ======================

La leccion del escarabajo: un sprite se puede razonar perfecto y verse mal.
Lo unico que dice si un mueble de 40x48 se lee es MIRARLO al tamanio que lo
ve el jugador, y a 32 pixeles por unidad eso son 40x48 pixeles en pantalla —
nada.

Asi que este script reimplementa el dibujo del C# en PIL. Es una copia, con
todo lo que eso tiene de malo, y por eso toma del C# todo lo que se puede
leer de ahi (medidas, tablas de libros, colores): lo copiado es la forma de
pintar, no los numeros.

Saca tres PNG: el sprite crudo, el sprite a escala 8 para poder contar
pixeles, y una tira con el mueble al lado de una casilla de piso para juzgar
el tamanio real.
"""
import io
import os
import re

from PIL import Image

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')
OUT = os.path.join(RAIZ, 'Tools')

FAC = io.open(os.path.join(SRC, 'BookshelfSpriteFactory.cs'),
              encoding='utf-8').read()


def entero(nombre):
    m = re.search(r'const int %s = (\d+);' % nombre, FAC)
    assert m, nombre
    return int(m.group(1))


def color(nombre):
    """Lee `new Color(r, g, b)` del C# y lo pasa a 0..255."""
    m = re.search(r'Color %s = new Color\(([\d.f, ]+)\)' % nombre, FAC)
    assert m, nombre

    parts = [float(v.strip().rstrip('f')) for v in m.group(1).split(',')]
    return tuple(int(round(min(1.0, max(0.0, v)) * 255)) for v in parts[:3])


def escalar(rgb, k):
    return tuple(int(round(min(255, max(0, v * k)))) for v in rgb)


W = entero('W')
H = entero('H')
SIDE = entero('FrameSide')
BOTTOM = entero('FrameBottom')
CREST = entero('CrestHeight')
BT = entero('BoardThickness')
SLOTW = entero('SlotWidth')

m = re.search(r'BoardY\s*=\s*\{\s*(\d+)\s*,\s*(\d+)\s*\}', FAC)
BOARDS = [int(m.group(1)), int(m.group(2))]

PPU = float(re.search(r'PixelsPerUnit = ([\d.]+)f', FAC).group(1))

OUTLINE = color('Outline')
HOLLOW = color('Hollow')
WOOD_DARK = color('WoodDark')
WOOD = color('Wood')
WOOD_LIGHT = color('WoodLight')
PLINTH = color('Plinth')
BOARD = color('Board')
BOARD_LIGHT = color('BoardLight')
RUNE = color('Rune')
RUNE_DIM = color('RuneDim')
NICHE = HOLLOW   # el C# lo define como `= Hollow`
PAGES = color('Pages')
CHEST_BODY = color('ChestBody')
CHEST_LID = color('ChestLid')
CHEST_IRON = color('ChestIron')
POT_CLAY = color('PotClay')
POT_DARK = color('PotDark')
LEAF_DARK = color('LeafDark')
LEAF = color('Leaf')

# Los lomos salen de la tabla del C#.
SPINES = [tuple(int(round(float(v.strip().rstrip('f')) * 255))
                for v in fila.split(','))
          for fila in re.findall(r'new Color\(([\d.f, ]+)\),\s*//',
                                 FAC[FAC.index('Color[] Spines'):
                                     FAC.index('Color Pages')])]
assert len(SPINES) >= 4, SPINES


def tomos(nombre):
    """Lee una tabla `Tome[] NOMBRE = { new Tome(...), ... }` del C#."""
    bloque = FAC[FAC.index('Tome[] %s' % nombre):]
    bloque = bloque[:bloque.index('};')]

    out = []
    for x, w, h, c, lean in re.findall(
            r'new Tome\((\d+), (\d+), (\d+), (\d+), Lean\.(\w+)\)', bloque):
        out.append((int(x), int(w), int(h), int(c), lean))

    assert out, nombre
    return out


INTERIOR_BOTTOM = BOTTOM
INTERIOR_TOP = H - CREST
ROW_BOTTOM = [INTERIOR_BOTTOM, BOARDS[0] + BT, BOARDS[1] + BT]
ROW_TOP = [BOARDS[0], BOARDS[1], INTERIOR_TOP]


class Lienzo(object):
    """Mismo sistema de coordenadas que el C#: y=0 abajo."""

    def __init__(self, width, height):
        self.w = width
        self.h = height
        self.px = [[None] * width for _ in range(height)]

    def put(self, x, y, rgb):
        if x < 0 or y < 0 or x >= self.w or y >= self.h:
            return
        self.px[y][x] = rgb

    def imagen(self):
        img = Image.new('RGBA', (self.w, self.h), (0, 0, 0, 0))
        for y in range(self.h):
            for x in range(self.w):
                c = self.px[y][x]
                if c is not None:
                    img.putpixel((x, self.h - 1 - y), c + (255,))
        return img


def mueble():
    c = Lienzo(W, H)

    for y in range(H):
        for x in range(W):
            c.put(x, y, WOOD)

    for y in range(BOTTOM):
        for x in range(W):
            c.put(x, y, PLINTH)

    for x in range(W):
        c.put(x, BOTTOM, WOOD_DARK)
        c.put(x, H - 2, WOOD_LIGHT)

    for y in range(H):
        c.put(1, y, WOOD_LIGHT)
        c.put(W - 2, y, WOOD_DARK)

    for y in range(INTERIOR_BOTTOM + 1, INTERIOR_TOP):
        for x in range(SIDE, W - SIDE):
            c.put(x, y, HOLLOW)

    for tabla in BOARDS:
        for t in range(BT):
            y = tabla + t
            col = BOARD_LIGHT if t == BT - 1 else BOARD
            for x in range(SIDE, W - SIDE):
                c.put(x, y, col)

    for x in range(SIDE, W - SIDE):
        c.put(x, H - 4, RUNE)

    # ---- el decorado ----
    estante(c, tomos('BottomShelf'), ROW_BOTTOM[0] + 1)
    estante(c, tomos('MiddleShelf'), ROW_BOTTOM[1] + 1)
    planta(c, ROW_BOTTOM[2] + 1)
    cofre(c, SIDE, ROW_BOTTOM[0] + 1)

    for x in range(W):
        c.put(x, 0, OUTLINE)
        c.put(x, H - 1, OUTLINE)
    for y in range(H):
        c.put(0, y, OUTLINE)
        c.put(W - 1, y, OUTLINE)

    return c


def estante(c, tabla, floor_y):
    for x0, w, h, ci, lean in tabla:
        if lean == 'Flat':
            apilados(c, x0, w, h, ci, floor_y)
            continue

        spine = SPINES[ci % len(SPINES)]
        rise = 1 if lean == 'Tilted' else 0

        for column in range(w):
            x = x0 + column
            bottom = floor_y + column * rise
            top = bottom + h - 1 - (w - 1) * rise

            for y in range(bottom, top + 1):
                seam = column == w - 1
                c.put(x, y, escalar(spine, 0.62) if seam else spine)

            if column < w - 1:
                c.put(x, top, PAGES)


def apilados(c, x0, w, h, ci, floor_y):
    capas = max(1, h // 2)
    for capa in range(capas):
        spine = SPINES[(ci + capa) % len(SPINES)]
        y = floor_y + capa * 2

        for x in range(x0, x0 + w):
            c.put(x, y, spine)
            c.put(x, y + 1, PAGES)

        c.put(x0 + w - 1, y, escalar(spine, 0.6))
        c.put(x0 + w - 1, y + 1, escalar(spine, 0.6))


def cofre(c, x0, floor_y):
    cw, body, lid = 10, 4, 3

    for y in range(floor_y, floor_y + body):
        for x in range(x0, x0 + cw):
            c.put(x, y, CHEST_BODY)

    for y in range(floor_y + body, floor_y + body + lid):
        for x in range(x0, x0 + cw):
            c.put(x, y, CHEST_LID)

    c.put(x0, floor_y + body + lid - 1, WOOD)
    c.put(x0 + cw - 1, floor_y + body + lid - 1, WOOD)

    for y in range(floor_y, floor_y + body + lid - 1):
        c.put(x0 + 2, y, CHEST_IRON)
        c.put(x0 + cw - 3, y, CHEST_IRON)

    c.put(x0 + cw // 2 - 1, floor_y + body, CHEST_IRON)
    c.put(x0 + cw // 2, floor_y + body, CHEST_IRON)

    for x in range(x0, x0 + cw):
        c.put(x, floor_y + body - 1, CHEST_IRON)


def planta(c, floor_y):
    pot_x, pot_w, pot_h = 28, 7, 4

    for y in range(floor_y, floor_y + pot_h):
        inset = 1 if y == floor_y else 0
        for x in range(pot_x + inset, pot_x + pot_w - inset):
            c.put(x, y, POT_CLAY if y >= floor_y + pot_h - 1 else POT_DARK)

    for x in range(pot_x - 1, pot_x + pot_w + 1):
        c.put(x, floor_y + pot_h - 1, POT_CLAY)

    base = floor_y + pot_h
    spread = [2, 3, 3, 2, 1]

    for row, half in enumerate(spread):
        y = base + row
        center = pot_x + pot_w // 2
        for x in range(center - half, center + half + 1):
            c.put(x, y, LEAF if row >= len(spread) - 2 else LEAF_DARK)

    c.put(pot_x + 1, base + 1, LEAF)
    c.put(pot_x + pot_w - 2, base + 2, LEAF)


def nichos(c):
    left = W // 2 - SLOTW // 2
    right = left + SLOTW - 1

    for row in range(3):
        bottom = ROW_BOTTOM[row] + 1
        top = ROW_TOP[row] - 1

        for y in range(bottom, top + 1):
            for x in range(left, right + 1):
                c.put(x, y, NICHE)

        for x in range(left, right + 1):
            c.put(x, bottom, RUNE_DIM)
            c.put(x, top, RUNE)

        for y in range(bottom, top + 1):
            c.put(left, y, RUNE_DIM)
            c.put(right, y, RUNE_DIM)


c = mueble()
nichos(c)
img = c.imagen()

img.save(os.path.join(OUT, 'librero.png'))
img.resize((W * 8, H * 8), Image.NEAREST).save(
    os.path.join(OUT, 'librero_x8.png'))

# ---- al lado de una casilla de piso, para juzgar el tamanio ----
celda = int(PPU)
tira = Image.new('RGBA', (W + celda * 2 + 12, H + 8), (26, 24, 30, 255))

for i in range(2):
    piso = Image.new('RGBA', (celda, celda), (54, 52, 62, 255))
    tira.paste(piso, (W + 8 + i * (celda + 2), tira.height - celda - 4))

tira.paste(img, (4, 4), img)
tira.resize((tira.width * 6, tira.height * 6), Image.NEAREST).save(
    os.path.join(OUT, 'librero_escala.png'))

print('librero %dx%d px  =  %.2f x %.2f casillas'
      % (W, H, W / PPU, H / PPU))
print('estantes (piso..techo): %s'
      % [(ROW_BOTTOM[i] + 1, ROW_TOP[i] - 1) for i in range(3)])
print('nicho x: %d..%d' % (W // 2 - SLOTW // 2, W // 2 - SLOTW // 2 + SLOTW - 1))
print('escrito: Tools/librero.png, librero_x8.png, librero_escala.png')
