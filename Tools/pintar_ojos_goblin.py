# -*- coding: utf-8 -*-
"""Les pone a los tres goblins el rojo de los ojos del agujero.

====================== POR QUE UN SCRIPT Y NO A MANO ======================

Los goblins son los unicos enemigos que NO se dibujan por codigo: usan las
hojas importadas de `Assets/3 Dungeon Enemies/2|3|4/`. El color tiene que ser
el mismo de `EnemyEyeColor.Red`, y si ese valor cambia alguna vez las hojas
tienen que poder seguirlo. Por eso esto es un script que se vuelve a correr en
vez de un retoque manual que nadie puede repetir.

Es idempotente: correrlo dos veces no cambia nada la segunda.

====================== DONDE ESTAN LOS OJOS ======================

Estaban a la vista y casi se me pasan: **los ojos de los goblins son los dos
pixeles OSCUROS de la cara**, del mismo color que el contorno (24, 20, 37).
A simple vista, en una cabeza de cinco pixeles de ancho, se confunden con el
borde del dibujo.

El primer intento los busco donde no estaban. Las tres carpetas son el mismo
cuerpo con distinto equipo, y la 3 tiene dos marcas rojas en la cara que
parecian ser los ojos — pero estan **una fila mas arriba** y son una ceja o
pintura de guerra: la fila de abajo, con los pixeles oscuros, es identica en
la 2 y en la 3. Pintar la marca roja dejaba el ojo negro con un punto rojo
encima, que es exactamente lo que se vio en el juego.

QUIEN DESEMPATA ES LA CARPETA 4. Su goblin lleva una mascara blanca de
calavera, y ahi las cuencas no se pueden confundir con nada: son dos pixeles
oscuros rodeados de blanco. En las coordenadas donde la mascara tiene sus
cuencas, las carpetas 2 y 3 tienen el pixel oscuro en **60 de 64** casos (los
cuatro restantes son cuadros de muerte, donde la mascara ya salio volando por
su lado). Mismo cuerpo, mismos ojos, misma posicion.

Asi que las coordenadas se sacan de la mascara y se pintan en las tres. Donde
la carpeta 2 o la 3 no tengan el pixel oscuro, no se pinta nada: el script
solo escribe encima de lo que esperaba encontrar.

====================== LO QUE NO SE TOCA ======================

  - Las hojas `U_*` (de espaldas): no se le ve la cara.
  - Las marcas rojas de la carpeta 3 en la fila de arriba. No son ojos, son
    del artista, y nadie pidio cambiarlas.
  - El contorno de la silueta, el tamanio, la cantidad de cuadros, el alfa y
    cualquier otro pixel.
"""
import os
import shutil
import sys

from PIL import Image

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
HOJAS = os.path.join(RAIZ, 'Assets', '3 Dungeon Enemies')
RESPALDO = os.path.join(RAIZ, 'Tools', 'originales_goblin')
F = 32

# `EnemyEyeColor.Red32`. El proyecto esta en espacio Gamma
# (`m_ActiveColorSpace: 0`), asi que el byte es el componente por 255 — y los
# decimales de alla estan elegidos para caer justo en estos bytes.
ROJO = (166, 26, 23, 255)

OSCURO = (24, 20, 37)          # el color de los ojos, y tambien del contorno
BLANCO = (255, 255, 255)       # la mascara de calavera de la carpeta 4
GRIS = (192, 203, 220)         # su borde

VERDE = (99, 199, 77)
VERDE_OSC = (62, 137, 72)
VERDE_LAD = (38, 92, 66)
CEJA = (228, 59, 68)           # la marca roja de la carpeta 3, que NO es ojo

# De que esta hecha la cabeza de cada carpeta. Hace falta para comprobar, en
# la hoja que se va a pintar, que el pixel sea de verdad un ojo.
CABEZA = {
    '2': (VERDE, VERDE_OSC, VERDE_LAD, CEJA),
    '3': (VERDE, VERDE_OSC, VERDE_LAD, CEJA),
    '4': (BLANCO, GRIS),
}

ACCIONES = ('Idle', 'Walk', 'Attack', 'Hurt', 'Death')
VISTAS = ('D', 'S')            # `U` nunca: no se le ve la cara
CARPETAS = ('2', '3', '4')


def respaldar(carpeta, nombre):
    """Guarda la hoja original una sola vez, antes de tocarla.

    Fuera de `Assets/`, o Unity importaria treinta texturas que nadie usa."""
    destino = os.path.join(RESPALDO, carpeta)
    if not os.path.isdir(destino):
        os.makedirs(destino)
    copia = os.path.join(destino, nombre)
    if not os.path.exists(copia):
        shutil.copy2(os.path.join(HOJAS, carpeta, nombre), copia)
    return copia


def original(carpeta, nombre):
    """La hoja como estaba antes de que este script existiera.

    Las cuencas se leen SIEMPRE del original: si se leyeran de la hoja ya
    pintada, en la segunda corrida serian del color nuevo y no se
    encontrarian."""
    return Image.open(respaldar(carpeta, nombre)).convert('RGBA')


def cuencas_de_la_mascara(nombre):
    """Las cuencas de la mascara de la carpeta 4, cuadro por cuadro.

    Un pixel oscuro que tiene mascara JUSTO ENCIMA y vecinos opacos a los dos
    lados. Las dos condiciones hacen falta:

      - "mascara encima" lo separa del contorno de abajo de la cabeza.
      - "opaco a los dos lados" lo separa del contorno de los costados, que es
        el error que tuvo la primera version: el borde de la silueta tiene
        aire de un lado y los ojos no."""
    im = original('4', nombre)
    px = im.load()
    cabeza = (BLANCO, GRIS)

    salida = []
    for f in range(im.size[0] // F):
        x0 = f * F

        filas = {}
        for y in range(F):
            xs = [x for x in range(x0, x0 + F)
                  if px[x, y][3] > 0 and px[x, y][:3] in cabeza]
            if xs:
                filas[y] = xs
        if not filas:
            salida.append([])
            continue

        tope = min(filas)
        span = [x for y in range(tope, tope + 4) if y in filas for x in filas[y]]
        if not span:
            salida.append([])
            continue
        lo, hi = min(span), max(span)

        hallados = []
        for y in range(tope + 1, tope + 5):
            if y + 1 >= F:
                break
            fila = [x for x in range(max(lo, x0 + 1), min(hi, x0 + F - 2) + 1)
                    if px[x, y][3] > 0 and px[x, y][:3] == OSCURO
                    and px[x, y - 1][3] > 0 and px[x, y - 1][:3] in cabeza
                    and px[x - 1, y][3] > 0 and px[x + 1, y][3] > 0]
            if fila:
                hallados = [(x, y) for x in fila]
                break

        salida.append(hallados)

    return salida


def es_ojo(px, ancho, x, y, carpeta):
    """True si ESE pixel, en ESTA hoja, es un ojo y no contorno.

    Las coordenadas salen de la mascara de la carpeta 4, pero no alcanza con
    confiar en ellas: en los ultimos cuadros de muerte cada variante se
    desarma distinto y la mascara sale volando por su lado, asi que el mismo
    punto puede caer sobre el borde de la silueta de las otras. Lo destapo
    `Tools/sim_ojos_rojos.py`, que mide esto mismo sobre el resultado.

    Un ojo tiene cara justo ENCIMA y dibujo a los DOS lados. El contorno de
    los costados tiene aire de un lado."""
    if px[x, y][3] == 0 or px[x, y][:3] != OSCURO:
        return False
    if y == 0 or x == 0 or x + 1 >= ancho:
        return False

    arriba = px[x, y - 1]
    if arriba[3] == 0 or arriba[:3] not in CABEZA[carpeta]:
        return False

    return px[x - 1, y][3] > 0 and px[x + 1, y][3] > 0


def pintar(carpeta, nombre, puntos):
    """Pone el rojo donde esta hoja tenga un ojo, y solo ahi."""
    ruta = os.path.join(HOJAS, carpeta, nombre)
    respaldar(carpeta, nombre)

    im = Image.open(ruta).convert('RGBA')
    px = im.load()
    ancho = im.size[0]

    pintados = 0
    saltados = 0
    for x, y in puntos:
        if px[x, y] == ROJO:
            continue                       # ya estaba: idempotencia
        if not es_ojo(px, ancho, x, y, carpeta):
            saltados += 1                  # ahi no hay ojo: no se inventa uno
            continue
        px[x, y] = ROJO
        pintados += 1

    if pintados:
        im.save(ruta)
    return pintados, saltados


def main():
    total = 0
    perdidos = 0

    for accion in ACCIONES:
        for pre in VISTAS:
            nombre = '%s_%s.png' % (pre, accion)
            if not os.path.exists(os.path.join(HOJAS, '4', nombre)):
                continue

            porcuadro = cuencas_de_la_mascara(nombre)
            puntos = [p for cuadro in porcuadro for p in cuadro]

            fila = []
            for carpeta in CARPETAS:
                p, s = pintar(carpeta, nombre, puntos)
                total += p
                perdidos += s
                fila.append('%s: %2d' % (carpeta, p))

            print('  %-14s  %s   (%d cuadros con ojos)'
                  % (nombre, '   '.join(fila),
                     sum(1 for c in porcuadro if c)))

    print('')
    print('pixeles pintados: %d   (si corres de nuevo, cero)' % total)
    print('puntos sin pixel oscuro debajo, salteados: %d' % perdidos)
    return 0


if __name__ == '__main__':
    sys.exit(main())
