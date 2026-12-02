# -*- coding: utf-8 -*-
"""La sombra de la coneja, al lado de las del jugador y el goblin.

Lo que hay que juzgar es la PROPORCION: una sombra correcta en numeros
absolutos puede verse mal si no guarda la misma relacion con su cuerpo que
las de al lado, y eso no se ve en una tabla.

Los numeros no se inventan: los del jugador y el goblin salen de la escena,
los de la coneja de `EasterRabbit`. Escala real de pantalla (55.6 px por
unidad de mundo), ampliada x3 para poder mirarla.

Arriba, como estaba la coneja: sin ovalo.

    python Tools/render_sombra_coneja.py
"""
import io
import os
import re

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, '..', 'Assets', 'Scripts')
SCENE = os.path.join(HERE, '..', 'Assets', 'Scenes', 'SampleScene.unity')

RABBIT = io.open(os.path.join(SRC, 'EasterRabbit.cs'), encoding='utf-8').read()
escena = io.open(SCENE, encoding='utf-8').read()


def num(src, name):
    m = re.search(r'%s = ([0-9.]+)f' % name, src)
    assert m, name
    return float(m.group(1))


PPU = 600.0 / (2 * 5.4)

# ---- la coneja ----
R_W = num(RABBIT, 'ShadowWidth')
R_H = num(RABBIT, 'ShadowHeight')
R_Y = num(RABBIT, 'ShadowYOffset')
R_BODY = 1.0            # 16 px a 16 por unidad, ver `RabbitSpriteFactory`

# ---- el jugador, de la escena ----
_i = escena.index('m_Name: Shadow')
_trozo = escena[_i:_i + 4000]
_size = re.search(r'm_Size: \{x: ([0-9.]+), y: ([0-9.]+)\}', _trozo)
_scale = re.search(r'm_LocalScale: \{x: ([0-9.]+), y: ([0-9.]+)', escena[_i - 600:_i + 600])
PLAYER_SCALE = 2.0      # el Player tiene escala 2 en la escena
P_W = float(_size.group(1)) * PLAYER_SCALE
P_H = float(_size.group(2)) * float(_scale.group(2)) * PLAYER_SCALE
P_BODY = 2.0

# ---- el goblin, de la escena ----
G_W = float(re.search(r'\n  groundShadowWidth: ([0-9.]+)', escena).group(1)) * 2.0
G_H = float(re.search(r'\n  groundShadowHeight: ([0-9.]+)', escena).group(1)) * 2.0
G_BODY = 2.0

FONDO = (118, 112, 104)
CUERPO = (214, 212, 224)
SOMBRA = (34, 30, 36)


def main():
    filas = [
        ('coneja (antes)', R_BODY, None, None),
        ('coneja', R_BODY, R_W, R_H),
        ('goblin', G_BODY, G_W, G_H),
        ('jugador', P_BODY, P_W, P_H),
    ]

    W, H = 520, 190
    img = Image.new('RGB', (W, H), FONDO)
    px = img.load()

    def ellipse(cx, cy, rw, rh, col):
        for dy in range(-int(rh) - 1, int(rh) + 2):
            for dx in range(-int(rw) - 1, int(rw) + 2):
                if rw <= 0 or rh <= 0:
                    continue
                if (dx / rw) ** 2 + (dy / rh) ** 2 > 1.0:
                    continue
                x, y = int(cx + dx), int(cy + dy)
                if 0 <= x < W and 0 <= y < H:
                    px[x, y] = col

    def box(cx, bottom, w, h, col):
        for y in range(int(bottom - h), int(bottom)):
            for x in range(int(cx - w / 2), int(cx + w / 2)):
                if 0 <= x < W and 0 <= y < H:
                    px[x, y] = col

    suelo = H - 40
    paso = W // len(filas)

    print('%-16s %-10s %-12s %s' % ('', 'cuerpo', 'sombra', '% del cuerpo'))

    for i, (nombre, body, sw, sh) in enumerate(filas):
        cx = paso * i + paso // 2

        if sw:
            ellipse(cx, suelo, sw * PPU / 2, sh * PPU / 2, SOMBRA)

        # El cuerpo, como una caja: lo que se juzga es la sombra, no el dibujo.
        box(cx, suelo + 2, body * PPU * 0.5, body * PPU * 0.85, CUERPO)

        if sw:
            # La mitad de abajo del ovalo, otra vez encima: una sombra se ve
            # por delante de los pies.
            for dy in range(0, int(sh * PPU / 2) + 2):
                for dx in range(-int(sw * PPU / 2) - 1, int(sw * PPU / 2) + 2):
                    rw, rh = sw * PPU / 2, sh * PPU / 2
                    if (dx / rw) ** 2 + (dy / rh) ** 2 > 1.0:
                        continue
                    x, y = int(cx + dx), int(suelo + dy)
                    if 0 <= x < W and 0 <= y < H:
                        px[x, y] = SOMBRA

        print('%-16s %-10.2f %-12s %s'
              % (nombre, body,
                 ('%.2f x %.2f' % (sw, sh)) if sw else 'ninguna',
                 ('%.0f%%' % (sw / body * 100)) if sw else '-'))

    img = img.resize((W * 3, H * 3), Image.NEAREST)
    out = os.path.join(HERE, 'sombra_coneja.png')
    img.save(out)
    print(out)


if __name__ == '__main__':
    main()
