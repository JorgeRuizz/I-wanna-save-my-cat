# -*- coding: utf-8 -*-
"""El arte nuevo del goblin normal, conectado sin romper los clips.

EL PEDIDO

  "descargue los 3 sheets del goblin, ya los reemplace en la carpeta
   Assets/3 Dungeon Enemies/2 (donde estaban los viejos sheets) pero no se
   si deba hacer algo mas para aplicarlos"

LO QUE SE MIDE

  1. Que los tres clips de `Goblin.controller` sigan resolviendo: referencian
     IDs de sprite que viven en el .meta, no el PNG. Cambiar el tamanio de
     cuadro obliga a reescribir los recortes, y si se pierde un ID el clip
     se queda sin dibujo.
  2. Que los recortes cubran la hoja entera, sin huecos ni solapes.
  3. Que el rojo de los ojos sea EXACTAMENTE el de `EnemyEyeColor`. Si no,
     `AllyEyeRecolor` no lo encuentra y al goblin convertido en aliado no se
     le apagan los ojos.
  4. Que los pies caigan a la misma altura de mundo en las tres direcciones,
     o el goblin da un salto al girar.
  5. Que no se haya tocado el arte de los otros dos goblins, que viven en
     otras carpetas y comparten nombre de archivo.

  Controles: el arte viejo de 224 colores, y un PPU por hoja como el que
  habia antes.

    python Tools/sim_arte_goblin.py
"""
import io
import os
import re
import sys

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
HOJAS = os.path.join(RAIZ, 'Assets', '3 Dungeon Enemies', '2')
CLIPS = os.path.join(RAIZ, 'Assets', 'animations', 'Goblin')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')

try:
    from PIL import Image
except ImportError:
    print('hace falta Pillow: pip install Pillow')
    sys.exit(1)

fallos = []
controles = []


def check(ok, msg):
    if not ok:
        fallos.append(msg)


def control(ok, msg):
    if ok:
        controles.append(msg)
    else:
        fallos.append('CONTROL SIN DIENTES: ' + msg)


PARES = [('Walk_Down', 'Goblin_Walk_Down_sheet.png'),
         ('Walk_Up', 'Goblin_Walk_Up_sheet.png'),
         ('Walk_Side', 'character_front_walk_walk_sheet.png')]


# ======================================================================
# 1. Los clips siguen resolviendo
# ======================================================================
print('--- los clips y sus sprites ---')

for clip, hoja in PARES:
    meta = io.open(os.path.join(HOJAS, hoja + '.meta'), encoding='utf-8').read()
    anim = io.open(os.path.join(CLIPS, clip + '.anim'), encoding='utf-8').read()

    guid = re.search(r'^guid: ([0-9a-f]{32})', meta, re.M).group(1)
    ids = set(re.findall(r'internalID: (-?\d+)', meta))
    refs = set(re.findall(r'fileID: (-?\d+), guid: ' + guid, anim))

    check(len(refs) == 8,
          '%s referencia %d sprites y el ciclo es de 8' % (clip, len(refs)))
    check(refs and not (refs - ids),
          '%s referencia sprites que ya no estan en %s: los recortes se '
          'reescribieron perdiendo IDs y el clip se quedaria sin dibujo'
          % (clip, hoja))

print('     los tres clips, 8 sprites cada uno, todos resuelven   OK')


# ======================================================================
# 2. Los recortes cubren la hoja
# ======================================================================
print('')
print('--- los recortes ---')

NL = chr(10)
RECT = (r'        x: (\d+)' + NL + r'        y: (\d+)' + NL
        + r'        width: (\d+)' + NL + r'        height: (\d+)')

altos = {}
ppus = {}
for clip, hoja in PARES:
    ruta = os.path.join(HOJAS, hoja)
    W, H = Image.open(ruta).size
    meta = io.open(ruta + '.meta', encoding='utf-8').read()
    rects = [tuple(int(v) for v in r) for r in re.findall(RECT, meta)]

    check(len(rects) == 8, '%s tiene %d recortes' % (hoja, len(rects)))
    altos[clip] = H
    ppus[clip] = float(re.search(r'spritePixelsToUnits: ([\d.]+)', meta).group(1))

    # Cubren la tira entera, en orden, sin huecos ni solapes.
    esperados = [(i * H, 0, H, H) for i in range(len(rects))]
    check(sorted(rects) == sorted(esperados),
          '%s: los recortes no son %d cuadros de %dx%d pegados'
          % (hoja, W // H, H, H))
    check(W == H * len(rects),
          '%s mide %d de ancho y sus %d recortes de %d no la cubren'
          % (hoja, W, len(rects), H))

    print('     %-36s 8 de %dx%d, PPU %.0f' % (hoja, H, H, ppus[clip]))


# ======================================================================
# 3. El rojo es el del juego
# ======================================================================
print('')
print('--- los ojos ---')

OJO = io.open(os.path.join(SRC, 'EnemyEyeColor.cs'), encoding='utf-8').read()
m = re.search(r'Red32 = new Color32\((\d+), (\d+), (\d+)', OJO)
check(m is not None, 'no se pudo leer `EnemyEyeColor.Red32`')
ROJO = tuple(int(x) for x in m.groups()) if m else (0, 0, 0)


def rojizo(p):
    r, g, b, a = p
    return a > 8 and r > 110 and r > g * 2 and r > b * 2


for clip, hoja in PARES:
    im = Image.open(os.path.join(HOJAS, hoja)).convert('RGBA')
    tonos = set(p[:3] for p in im.getdata() if rojizo(p))

    if clip == 'Walk_Up':
        check(not tonos,
              'la hoja de espaldas tiene rojo: no se le ve la cara, no deberia '
              'tener ojos')
        continue

    check(tonos == {ROJO},
          '%s usa %s y `AllyEyeRecolor` busca exactamente %s: al goblin '
          'convertido en aliado no se le apagarian los ojos'
          % (hoja, sorted(tonos), (ROJO,)))

print('     el rojo de las dos hojas con cara es %s, el de `EnemyEyeColor`'
      % (ROJO,))
print('     y la de espaldas no tiene ojos   OK')

# CONTROL: el rojo que traia el arte descargado.
control((218, 33, 33) != ROJO,
        'el rojo que venia en el arte nuevo (218, 33, 33): `AllyEyeRecolor` '
        'busca %s exacto, asi que no lo habria encontrado y los ojos '
        'quedarian rojos para siempre' % (ROJO,))


# ======================================================================
# 4. Los pies a la misma altura
# ======================================================================
print('')
print('--- el goblin no salta al girar ---')


def pies_bajo_el_centro(hoja, ppu):
    """A cuantas unidades de mundo quedan los pies por debajo del transform.

    El pivote esta al centro del cuadro, asi que lo que importa es la
    distancia del centro a la fila mas baja dibujada."""
    im = Image.open(os.path.join(HOJAS, hoja)).convert('RGBA')
    H = im.size[1]
    px = im.crop((0, 0, H, H)).load()
    filas = [y for y in range(H) if any(px[x, y][3] > 8 for x in range(H))]
    return (max(filas) - H / 2.0) / ppu * 2.0        # escala raiz 2


alturas = dict((c, pies_bajo_el_centro(h, ppus[c])) for c, h in PARES)
peor = max(alturas.values()) - min(alturas.values())

check(peor < 0.04,
      'los pies varian %.3f unidades entre direcciones (%s): el goblin '
      'saltaria al girar'
      % (peor, ', '.join('%s %.3f' % kv for kv in sorted(alturas.items()))))

print('     pies a %.2f unidades bajo el transform, +-%.3f entre las tres   OK'
      % (sum(alturas.values()) / 3.0, peor))

# CONTROL: los PPU distintos que tenia cada hoja antes (73, 77, 70).
VIEJOS = {'Walk_Down': 73.0, 'Walk_Up': 77.0, 'Walk_Side': 70.0}
antes = dict((c, pies_bajo_el_centro(h, VIEJOS[c])) for c, h in PARES)
peor_antes = max(antes.values()) - min(antes.values())

control(peor_antes > peor,
        'un PPU por hoja como el de antes (73/77/70): los pies variarian '
        '%.3f unidades en vez de %.3f' % (peor_antes, peor))


# ======================================================================
# 4b. Del tamanio del jugador
# ======================================================================
print('')
print('--- que midan como el mago ---')

# POR QUE NO SE COMPARA LA ALTURA TOTAL. Se comparo, y daba al reves de lo
# que se ve: el goblin medía 1.07 y el mago 1.12, o sea el goblin "mas
# chico" — y en pantalla el goblin se veia mas grande. El mago gasta casi
# media altura en el SOMBRERO, que es silueta vacia; el goblin es cabeza y
# cuerpo macizos.
#
# Lo que el ojo pesa es el BLOQUE SOLIDO: desde donde la silueta alcanza el
# 55% de su ancho maximo —ahi empieza la cabeza de verdad, no la punta del
# sombrero ni la de las orejas— hasta los pies.
JUGADOR_HOJA = os.path.join(RAIZ, 'Assets', '1 Characters', '3',
                            'Hooded_Idle_Breathing_sheet.png')


def bloque_solido(ruta, alto_mundial):
    im = Image.open(ruta).convert('RGBA')
    F = im.size[1]
    px = im.crop((0, 0, F, F)).load()

    anchos = {}
    for y in range(F):
        xs = [x for x in range(F) if px[x, y][3] > 8]
        if xs:
            anchos[y] = max(xs) - min(xs) + 1
    if not anchos:
        return 0.0

    amax = max(anchos.values())
    solidas = [y for y, w in anchos.items() if w >= 0.55 * amax]
    return (max(anchos) - min(solidas) + 1) / float(F) * alto_mundial


ALTO_JUGADOR = float(re.search(r'GoblinReferenceWorldHeight = ([\d.]+)f',
    io.open(os.path.join(SRC, 'PlayerController.cs'), encoding='utf-8').read()).group(1))

check(os.path.exists(JUGADOR_HOJA), 'no se encontro la hoja del jugador')
REF = bloque_solido(JUGADOR_HOJA, ALTO_JUGADOR)

for clip, hoja in PARES:
    ruta = os.path.join(HOJAS, hoja)
    H = Image.open(ruta).size[1]
    alto = H / ppus[clip] * 2.0
    b = bloque_solido(ruta, alto)
    dif = b / REF - 1.0

    check(abs(dif) <= 0.06,
          '%s mide %.2f de bloque contra %.2f del mago (%+.0f%%): se tiene '
          'que parecer' % (hoja, b, REF, dif * 100))

print('     el mago mide %.2f de bloque; los tres goblins quedan a +-6%%   OK'
      % REF)

# CONTROL: el PPU 60 con el que quedaron al entrar el arte nuevo.
def bloque_con_ppu(hoja, ppu):
    ruta = os.path.join(HOJAS, hoja)
    H = Image.open(ruta).size[1]
    return bloque_solido(ruta, H / float(ppu) * 2.0)


antes = bloque_con_ppu('Goblin_Walk_Down_sheet.png', 60)
control(antes / REF - 1.0 > 0.06,
        'el PPU 60 con el que entro el arte nuevo: el bloque del goblin daba '
        '%.2f contra %.2f del mago (%+.0f%%) — mas grande, que es lo '
        'reportado' % (antes, REF, (antes / REF - 1) * 100))


# ======================================================================
# 4c. LOS TRES goblins, no solo el normal
# ======================================================================
print('')
print('--- los tres tipos de goblin ---')

# Cada tipo vive en su carpeta y tiene su propio PPU por hoja. Se comprueban
# todos contra el mismo patron —el bloque del mago— porque el pedido fue
# "ajustarles el tamanio mas parecido al del player", no "que entre ellos se
# parezcan".
TODOS = [
    ('Goblin', '2', ['Goblin_Walk_Down_sheet.png', 'Goblin_Walk_Up_sheet.png',
                     'character_front_walk_walk_sheet.png']),
    ('GoblinSword', '3', ['D_Walk.png', 'U_Walk.png', 'S_Walk.png']),
    ('GoblinFireball', '4', ['Goblin_Walk_Down_sheet.png', 'Goblin_Walk_Up_sheet.png',
                             'character_front_walk_walk_sheet.png',
                             'Goblin_Purple_Spell_sheet.png']),
]

TOLERANCIA = 0.06


def ppu_de(ruta):
    return float(re.search(r'spritePixelsToUnits: ([\d.]+)',
                 io.open(ruta + '.meta', encoding='utf-8').read()).group(1))


for prefab, carpeta, hojas in TODOS:
    pies = []
    peor = 0.0
    for hoja in hojas:
        ruta = os.path.join(RAIZ, 'Assets', '3 Dungeon Enemies', carpeta, hoja)
        check(os.path.exists(ruta), 'falta %s/%s' % (carpeta, hoja))
        if not os.path.exists(ruta):
            continue

        im = Image.open(ruta).convert('RGBA')
        H = im.size[1]
        p = ppu_de(ruta)
        alto = H / p * 2.0

        b = bloque_solido(ruta, alto)
        dif = b / REF - 1.0
        peor = max(peor, abs(dif))

        check(abs(dif) <= TOLERANCIA,
              '%s/%s mide %.2f de bloque contra %.2f del mago (%+.0f%%)'
              % (prefab, hoja, b, REF, dif * 100))

        px = im.crop((0, 0, H, H)).load()
        filas = [y for y in range(H) if any(px[x, y][3] > 8 for x in range(H))]
        pies.append((max(filas) - H / 2.0) / p * 2.0)

    # Y QUE NO SALTE AL GIRAR: los pies de un mismo goblin, a la misma altura.
    salto = max(pies) - min(pies) if pies else 0.0
    check(salto < 0.04,
          '%s mueve los pies %.3f unidades al cambiar de direccion: saltaria '
          'al girar' % (prefab, salto))

    print('     %-16s %d hojas, bloque a +-%.0f%%, pies a +-%.3f   OK'
          % (prefab, len(hojas), peor * 100, salto))

# CONTROL: `GoblinFireball` estaba 15% por debajo y los otros dos por encima.
# Un control con dientes tiene que distinguir los dos sentidos del error.
antes_fireball = bloque_solido(
    os.path.join(RAIZ, 'Assets', '3 Dungeon Enemies', '4',
                 'Goblin_Walk_Down_sheet.png'),
    112 / 238.0 * 2)

control(antes_fireball / REF - 1.0 < -TOLERANCIA,
        'el PPU 238 que tenia `GoblinFireball`: su bloque daba %.2f contra '
        '%.2f del mago (%+.0f%%) — al reves que los otros dos, que estaban de '
        'mas' % (antes_fireball, REF, (antes_fireball / REF - 1) * 100))


# ======================================================================
# 5. Los otros dos goblins no se tocaron
# ======================================================================
print('')
print('--- los otros dos goblins ---')

mapa = {}
for r, _, fs in os.walk(os.path.join(RAIZ, 'Assets')):
    for a in fs:
        if not a.endswith('.meta'):
            continue
        try:
            t = io.open(os.path.join(r, a), encoding='utf-8').read()
        except (IOError, UnicodeDecodeError):
            continue
        g = re.search(r'^guid: ([0-9a-f]{32})', t, re.M)
        if g:
            mapa[g.group(1)] = os.path.join(r, a)[:-5].replace(os.sep, '/')

for pre, carpeta in (('GoblinFireball', '/4/'), ('GoblinSword', '/3/')):
    s = io.open(os.path.join(RAIZ, 'Assets', 'prefabs', 'enemies', pre + '.prefab'),
                encoding='utf-8', errors='ignore').read()
    pngs = [mapa[g] for g in re.findall(r'guid: ([0-9a-f]{32})', s)
            if mapa.get(g, '').endswith('.png')]

    check(bool(pngs), '%s se quedo sin arte' % pre)
    check(all(carpeta in p for p in set(pngs)),
          '%s usa arte de la carpeta 2, que es la que se reemplazo: %s'
          % (pre, sorted(set(p for p in pngs if carpeta not in p))))

print('     `GoblinFireball` sigue en la carpeta 4 y `GoblinSword` en la 3,')
print('     o sea que reemplazar la 2 no los tocó   OK')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 2:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
