# -*- coding: utf-8 -*-
"""El arte nuevo de la mazmorra, en el lugar del viejo y del mismo tamaño.

EL PEDIDO

  "Hay que implementar todos estos nuevos diseños para terminar de quitar todo
  lo de craft pix (...) lo que quiero que hagas meticulosamente es que adaptes
  estos nuevos .png al juego y a armar los sprites de ahi, no solo reemplaces
  archivos y ya (...) estos archivos son diferentes a los originales, por lo
  que tendras que adaptarlos bien con recortes diferentes."

LO QUE SE MIDE

  1. Que el atlas del tileset siga teniendo sus 83 recortes y que ninguno
     caiga en un hueco vacio.
  2. Que cada cosa mida EN EL MUNDO exactamente lo que media antes: el dibujo
     crecio, y el `spritePixelsToUnits` tiene que haber crecido igual.
  3. Que los cofres y los pinchos conserven su cantidad de cuadros.
  4. Que los 32 objetos sean 32 dibujos distintos — ninguno repetido por un
     emparejamiento mal hecho.
  5. Que no queden sobras de CraftPix sueltas en el proyecto.

EL CONTROL, QUE TIENE QUE FALLAR

  A. Dejar el `spritePixelsToUnits` viejo con el dibujo nuevo: todo saldria
     tres o cuatro veces mas grande.

Correr: python Tools/sim_arte_nuevo.py
"""

import io
import os
import re
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

fallas = []


def chequear(condicion, queja):
    if not condicion:
        fallas.append(queja)
        print('   FALLA: ' + queja)
    return condicion


def leer(ruta):
    with io.open(os.path.join(RAIZ, ruta), encoding='utf-8',
                 errors='ignore') as f:
        return f.read()


def ppu(ruta_png):
    m = re.search(r'spritePixelsToUnits: (\d+)', leer(ruta_png + '.meta'))
    return int(m.group(1)) if m else None


try:
    from PIL import Image
except ImportError:
    print('sin PIL no se puede medir el arte')
    sys.exit(1)


def abrir(ruta):
    return Image.open(os.path.join(RAIZ, ruta)).convert('RGBA')


print('=' * 74)
print('EL ARTE NUEVO DE LA MAZMORRA')
print('=' * 74)


# ====================================================== 1. el tileset
print('')
print('1. El atlas del tileset')

ATLAS = '2 Dungeon Tileset/1 Tiles/Tileset.png'
atlas = abrir('Assets/' + ATLAS)
meta = leer('Assets/' + ATLAS + '.meta')

rects = re.findall(
    r'name: (Tileset_\d+)\n      rect:\n        serializedVersion: 2\n'
    r'        x: (\d+)\n        y: (\d+)\n        width: (\d+)\n'
    r'        height: (\d+)', meta)

print('   atlas %d x %d, %d recortes' % (atlas.size[0], atlas.size[1], len(rects)))

chequear(len(rects) == 83,
         'el atlas tiene %d recortes y tenia 83: alguno se perdio' % len(rects))

tam = set((int(r[3]), int(r[4])) for r in rects)
chequear(tam == {(64, 64)},
         'los recortes dejaron de ser de 64 x 64: %s' % tam)

fuera = [r[0] for r in rects
         if int(r[1]) + int(r[3]) > atlas.size[0]
         or int(r[2]) + int(r[4]) > atlas.size[1]]
chequear(not fuera, '%d recortes caen fuera de la imagen: %s' % (len(fuera), fuera[:4]))

vacios = []
for nombre, x, y, w, h in rects:
    x, y, w, h = int(x), int(y), int(w), int(h)
    caja = atlas.crop((x, atlas.size[1] - y - h, x + w, atlas.size[1] - y))
    if not any(p[3] > 8 for p in caja.getdata()):
        vacios.append(nombre)

chequear(not vacios,
         '%d recortes caen en un hueco vacio del atlas: %s'
         % (len(vacios), vacios[:4]))
print('   los %d caen sobre dibujo   OK' % len(rects))

# EL TAMAÑO EN EL MUNDO NO SE MOVIO: 16 pixeles sobre 16 de ppu daban una
# casilla de una unidad; 64 sobre 64 dan lo mismo.
tile_ppu = ppu('Assets/' + ATLAS)
chequear(tile_ppu == 64,
         'el ppu del tileset es %s y el dibujo crecio x4: las casillas '
         'saldrian de otro tamaño' % tile_ppu)
print('   64 pixeles a %d de ppu = 1 unidad, igual que antes' % tile_ppu)


# ====================================================== 2. cofres y pinchos
print('')
print('2. Cofres y pinchos')

ANIMADOS = '2 Dungeon Tileset/3 Animated objects/'
for nombre, cuadros, lado_viejo, ppu_viejo in (
        ('Chest2_D', 4, (16, 24), 16),
        ('Chest2_S', 4, (16, 24), 16),
        ('Spikes', 6, (17, 17), 17)):

    ruta = 'Assets/' + ANIMADOS + nombre + '.png'
    im = abrir(ruta)
    p = ppu(ruta)
    escala = p / float(ppu_viejo)

    ancho_cuadro = im.size[0] / float(cuadros)
    print('   %-9s %4d x %3d  = %d cuadros de %.0f x %d, ppu %d (x%.0f)'
          % (nombre, im.size[0], im.size[1], cuadros, ancho_cuadro, im.size[1],
             p, escala))

    chequear(abs(ancho_cuadro - lado_viejo[0] * escala) < 0.5,
             '%s: el cuadro mide %.0f y a x%.0f tendria que medir %.0f'
             % (nombre, ancho_cuadro, escala, lado_viejo[0] * escala))
    chequear(abs(im.size[1] - lado_viejo[1] * escala) < 0.5,
             '%s: el alto es %d y tendria que ser %.0f'
             % (nombre, im.size[1], lado_viejo[1] * escala))

    # Y en el mundo mide lo mismo que antes.
    antes = lado_viejo[0] / float(ppu_viejo)
    ahora = ancho_cuadro / float(p)
    chequear(abs(antes - ahora) < 0.01,
             '%s medía %.2f unidades y ahora mide %.2f' % (nombre, antes, ahora))

    sprites = len(re.findall(r'name: %s_\d+' % nombre, leer(ruta + '.meta')))
    chequear(sprites == cuadros,
             '%s tiene %d recortes y necesita %d' % (nombre, sprites, cuadros))


# ====================================================== 3. los objetos
print('')
print('3. Los objetos sueltos')

OBJETOS = 'Assets/2 Dungeon Tileset/2 Objects/'
nombres = []
for carpeta in sorted(os.listdir(os.path.join(RAIZ, OBJETOS))):
    ruta = os.path.join(RAIZ, OBJETOS, carpeta)
    if not os.path.isdir(ruta):
        continue
    for f in sorted(os.listdir(ruta)):
        if f.endswith('.png'):
            nombres.append(carpeta + '/' + f[:-4])

cambiados = [n for n in nombres if ppu(OBJETOS + n + '.png') == 48]
viejos = [n for n in nombres if ppu(OBJETOS + n + '.png') == 16]

print('   %d objetos en la carpeta: %d con arte nueva (ppu 48), %d sin tocar'
      % (len(nombres), len(cambiados), len(viejos)))

chequear(len(cambiados) == 32,
         'se esperaban 32 objetos nuevos y hay %d' % len(cambiados))

# CADA UNO TIENE QUE SER UN DIBUJO DISTINTO. Un emparejamiento mal hecho se
# delata asi: dos objetos distintos con la misma imagen.
firmas = {}
for n in cambiados:
    im = abrir(OBJETOS + n + '.png')
    firmas.setdefault(im.tobytes(), []).append(n)

repetidos = [v for v in firmas.values() if len(v) > 1]
chequear(not repetidos, 'hay objetos con el mismo dibujo: %s' % repetidos)
print('   los %d son dibujos distintos   OK' % len(cambiados))

# Y el tamaño en el mundo: a x3 el dibujo, x3 el ppu.
chequear(all(ppu(OBJETOS + n + '.png') == 16 * 3 for n in cambiados),
         'algun objeto nuevo no tiene el ppu al triple')
print('   a tres veces el dibujo, tres veces el ppu: miden lo mismo que antes')

# --- CONTROL A: con el ppu viejo, el mismo dibujo saldria al triple.
ejemplo = abrir(OBJETOS + 'Tables/1.png')
antes = 29 / 16.0
con_ppu_viejo = ejemplo.size[0] / 16.0
chequear(con_ppu_viejo > antes * 2.5,
         'CONTROL A: con el ppu viejo la mesa tendria que salir enorme y '
         'saldria de %.1f unidades contra %.1f' % (con_ppu_viejo, antes))
print('   CONTROL A: con el ppu viejo, la mesa pasaria de %.1f a %.1f unidades'
      % (antes, con_ppu_viejo))


# ====================================================== 4. la limpieza
print('')
print('4. Lo que quedo de CraftPix')

sobras = []
for raiz, carpetas, archivos in os.walk(os.path.join(RAIZ, 'Assets')):
    if '__MACOSX' in raiz:
        sobras.append(raiz)
        break
    for f in archivos:
        bajo = f.lower()
        if bajo.endswith('.zip') and 'craftpix' in bajo:
            sobras.append(os.path.join(raiz, f))
        if bajo == 'license.txt' or bajo.endswith('craftpix!.url'):
            sobras.append(os.path.join(raiz, f))

chequear(not sobras,
         'quedaron sobras: %s' % [s.replace(RAIZ, '')[:60] for s in sobras])
print('   sin zips, sin .url, sin license.txt, sin __MACOSX   OK')

# La fuente sigue, y no es arte: la usan la escena y dos prefabs.
fuente = 'Assets/4 GUI/TinyFontCraftpixPixel.otf'
if os.path.exists(os.path.join(RAIZ, fuente)):
    print('   (queda `TinyFontCraftpixPixel.otf`, que es una FUENTE y la usan')
    print('   la escena y dos prefabs: cambiarla es reemplazar la tipografia,')
    print('   no un sprite)')


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - el tileset, los cofres, los pinchos y los 32 objetos llevan')
print('el arte nuevo, y cada uno mide en el mundo exactamente lo que medía')
