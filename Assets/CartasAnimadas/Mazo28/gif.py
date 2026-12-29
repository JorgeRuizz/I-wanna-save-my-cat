# -*- coding: utf-8 -*-
"""El GIF del mazo, a partir de los mismos 336 cuadros que el MP4.

POR QUE UN GIF ADEMAS DEL MP4

El MP4 es lo que sube a Reels, Shorts y TikTok. El GIF es para donde no hay
reproductor: la pagina de itch.io, un README, Discord, un correo. Sale de los
MISMOS cuadros, asi que nunca puede decir algo distinto que el video.

LAS TRES COSAS QUE HAY QUE NEGOCIAR

1. EL TAMANIO. A 1080x1920 el GIF pesaria cientos de megas: el formato guarda
   cada cuadro sin compresion entre cuadros. Se baja a un cuarto de lado
   (270x480), que es donde todavia se leen los titulos de las cartas.

2. LOS COLORES. El GIF admite 256 por cuadro. Se calcula UNA paleta para toda
   la animacion y se reusa — con una por cuadro, el fondo morado cambiaria de
   tono en cada corte y se veria un parpadeo.

3. EL REMUESTREO. Reducir con suavizado le mete medios tonos al pixel art y lo
   ensucia. LANCZOS para el texto de las cartas (que es lo unico que hay que
   poder leer) y nada de dithering al cuantizar, que agrega ruido punto a
   punto justo donde el dibujo es plano.

Correr:  python gif.py ES
         python gif.py EN            (o los dos sin argumentos)
"""

import io
import os
import sys
from PIL import Image

AQUI = os.path.dirname(os.path.abspath(__file__))

# Los mismos de `Reel.cs` y `Movie.cs`: 336 cuadros a 40 ms.
CUADROS = 336
MILIS = 40

# Un cuarto de lado. Mas chico y los titulos de dos lineas se empastan.
ANCHO, ALTO = 270, 480

# De donde sale la paleta: un cuadro por cada carta del primer reparto, mas
# unos cuantos del medio. Con las 28 cartas adentro, ninguna estrena colores.
def muestras():
    paso = max(1, CUADROS // 40)
    return list(range(0, CUADROS, paso))


def construir(lang):
    carpeta = os.path.join(AQUI, lang)
    if not os.path.isdir(carpeta):
        print('no esta la carpeta %s' % lang)
        return

    print('%s: leyendo %d cuadros...' % (lang, CUADROS))

    chicos = []
    for f in range(CUADROS):
        ruta = os.path.join(carpeta, 'Frame-%d.png' % f)
        with Image.open(ruta) as img:
            chicos.append(img.convert('RGB').resize((ANCHO, ALTO), Image.LANCZOS))

    # UNA paleta para toda la animacion, sacada de un muestreo repartido.
    tira = Image.new('RGB', (ANCHO, ALTO * len(muestras())))
    for n, f in enumerate(muestras()):
        tira.paste(chicos[f], (0, ALTO * n))

    paleta = tira.quantize(colors=256, method=Image.MEDIANCUT)
    tira.close()

    print('%s: paleta de 256 tomada de %d cuadros' % (lang, len(muestras())))

    pegados = [c.quantize(palette=paleta, dither=Image.NONE) for c in chicos]
    for c in chicos:
        c.close()

    destino = os.path.join(AQUI, '..', '..', 'CartasDeLaFrame-28-%s.gif' % lang)
    destino = os.path.normpath(destino)

    pegados[0].save(destino, save_all=True, append_images=pegados[1:],
                    duration=MILIS, loop=0, optimize=True, disposal=1)

    peso = os.path.getsize(destino) / 1048576.0
    print('%s: %s  %dx%d  %.1f s  %.1f MB'
          % (lang, os.path.basename(destino), ANCHO, ALTO,
             CUADROS * MILIS / 1000.0, peso))

    return peso


if __name__ == '__main__':
    idiomas = sys.argv[1:] or ['ES', 'EN']
    for lang in idiomas:
        construir(lang)
