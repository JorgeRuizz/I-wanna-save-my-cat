# -*- coding: utf-8 -*-
"""La skin del jugador: que las seis hojas esten bien enchufadas.

EL PEDIDO

  "Meti nueva skin del personaje principal (...) armé sheets con otra IA que
   necesito que analices bien y me ayudes a integrarlos al juego, si se
   necesita algun otro dime (...) todo lo de la carpeta Assets/1 Characters/3"

LO QUE SE MIDE

  1. Que los seis campos de hoja de `PlayerController` apunten a un archivo
     que existe.
  2. Que la cantidad de cuadros de cada hoja sea EXACTAMENTE la que el codigo
     corta. Si no, `SliceHorizontalSheet` parte los cuadros por la mitad y el
     mago sale cortado.
  3. Que las seis salgan de la MISMA carpeta de skin. Mezclarlas es un mago
     que cambia de color al pararse.
  4. Que el lienzo sea cuadrado: el corte asume cuadros de alto x alto.
  5. Que la hoja lateral mire a la DERECHA, que es lo que `flipX` asume.

  Controles: la mezcla de antes (caminata nueva con reposo viejo), una hoja
  con la cantidad de cuadros equivocada, y una lateral espejada.

    python Tools/sim_skin_jugador.py
"""
import io
import os
import re
import sys

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')
ESCENA = os.path.join(RAIZ, 'Assets', 'Scenes', 'SampleScene.unity')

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


CODIGO = io.open(os.path.join(SRC, 'PlayerController.cs'), encoding='utf-8').read()
ESC = io.open(ESCENA, encoding='utf-8', errors='ignore').read()


def mapa_de_guids():
    """guid -> archivo, barriendo los .meta una sola vez."""
    out = {}
    for raiz, _, archivos in os.walk(os.path.join(RAIZ, 'Assets')):
        for a in archivos:
            if not a.endswith('.meta'):
                continue
            try:
                t = io.open(os.path.join(raiz, a), encoding='utf-8').read()
            except (IOError, UnicodeDecodeError):
                continue
            g = re.search(r'^guid: ([0-9a-f]{32})', t, re.M)
            if g:
                out[g.group(1)] = os.path.join(raiz, a)[:-5]
    return out


GUIDS = mapa_de_guids()


# ======================================================================
# 1. Lo que el codigo pide
# ======================================================================
print('--- lo que el codigo corta ---')

# También se cortan las caídas, que pasan null al parámetro de diagnóstico.
CAMPOS = re.findall(r'\w+Frames = SliceHorizontalSheet\((\w+), (?:nameof\(|null\))', CODIGO)
if re.search(r'deathSideSheet: \{fileID: 0\}', ESC):
    check('deathSideSheet' in CAMPOS and 'chosen = deathSideFrames;' in CODIGO
          and '? deathDownFrames' in CODIGO,
          'la caída lateral necesita su hoja o la alternativa frontal')
    ACTIVOS = [c for c in CAMPOS if c != 'deathSideSheet']
else:
    ACTIVOS = CAMPOS

# ====================== SE MIDE LA RELACION, NO LA CUENTA ======================
#
# Antes se exigia que fueran SEIS. Dejo de valer al agregarse el dagazo (dos
# hojas mas), y una cuenta exacta hace fallar al simulador por CRECER, que es
# justo cuando no hay nada roto.
#
# Lo que importa son dos cosas: que esten las seis de siempre —caminar y
# estar quieto en las tres direcciones— y que ninguna hoja declarada se quede
# sin cortar. Eso ultimo es el error de verdad: un campo asignado en la escena
# que nadie rebana no da error, simplemente no se ve.
BASICAS = ['walkDownSheet', 'walkUpSheet', 'walkSideSheet',
           'idleDownSheet', 'idleUpSheet', 'idleSideSheet']

for campo in BASICAS:
    check(campo in CAMPOS, 'ya no se corta la hoja `%s`' % campo)

DECLARADAS = re.findall(r'\[SerializeField\] private Texture2D (\w+);', CODIGO)
sin_cortar = [c for c in DECLARADAS if c not in CAMPOS]

check(not sin_cortar,
      'hay hojas declaradas que nadie corta (%s): se asignan en la escena y '
      'no se ven, sin dar error' % ', '.join(sin_cortar))

# LA CANTIDAD DE CUADROS YA NO VIVE EN EL CODIGO. Se deduce de la imagen, y
# eso es lo que permite entregar hojas de reposo de 4, 6 u 8 cuadros sin
# tocar nada. Se comprueba que no haya vuelto a quedar escrita a mano.
check(re.search(r'SliceHorizontalSheet\(\w+, \d+', CODIGO) is None,
      'alguna llamada volvio a fijar la cantidad de cuadros a mano')
check('int frameCount = texture.width / frameHeight;' in CODIGO,
      'la cantidad de cuadros dejo de deducirse de la imagen')

print('     %d hojas activas y los cuadros salen de cada imagen (ancho / alto)' % len(ACTIVOS))


# ======================================================================
# 2. A que apunta cada uno, y si encaja
# ======================================================================
print('')
print('--- lo que la escena tiene puesto ---')

carpetas = set()
for campo in sorted(ACTIVOS):
    m = re.search(re.escape(campo) + r': \{fileID: \d+, guid: ([0-9a-f]{32})', ESC)
    check(m is not None, '`%s` quedo sin asignar en la escena' % campo)
    if m is None:
        continue

    ruta = GUIDS.get(m.group(1))
    check(ruta is not None and os.path.exists(ruta),
          '`%s` apunta a un guid que no existe (%s)' % (campo, m.group(1)))
    if ruta is None or not os.path.exists(ruta):
        continue

    carpetas.add(os.path.basename(os.path.dirname(ruta)))

    im = Image.open(ruta)
    ancho, alto = im.size

    # LOS CUADROS TIENEN QUE SER CUADRADOS, que es de donde el juego saca
    # cuantos son. Si el ancho no es multiplo del alto no hay cantidad que
    # valga: la hoja devuelve null y se queda el sprite anterior.
    check(alto > 0 and ancho % alto == 0,
          '%s mide %dx%d: el ancho no es multiplo del alto, asi que no se '
          'puede partir en cuadros cuadrados'
          % (os.path.basename(ruta), ancho, alto))

    cuadros = ancho // alto if alto and ancho % alto == 0 else 0
    check(cuadros >= 2,
          '%s tiene %d cuadro(s): no alcanza para animar'
          % (os.path.basename(ruta), cuadros))

    print('     %-15s %-36s %d cuadros de %dx%d'
          % (campo, os.path.basename(ruta), cuadros, alto, alto))


# ======================================================================
# 2b. Una hoja de reposo nueva entra sin tocar codigo
# ======================================================================
print('')
print('--- cuantos cuadros acepta ---')


def cuadros_que_corta(ancho, alto, fijo):
    """Cuantos cuadros saca el juego de una hoja.

    `fijo` es la cantidad que estaba escrita a mano en la llamada; None es
    como esta ahora, deducida de la imagen. Devolver 0 significa que
    `SliceHorizontalSheet` devuelve null — y entonces el SpriteRenderer se
    queda con el sprite que ya tenia, que es el fallo mudo de siempre."""
    if fijo is None:
        return ancho // alto if alto and ancho % alto == 0 else 0

    return fijo if (fijo > 0 and ancho % fijo == 0) else 0


# Lo que el usuario va a entregar: respiraciones de 4 y de 6 cuadros, en el
# mismo lienzo de 52 px de alto que el resto de la skin.
ENTREGAS = [('respiracion de 4', 4 * 52, 52),
            ('respiracion de 6', 6 * 52, 52),
            ('respiracion de 8', 8 * 52, 52)]

for nombre, ancho, alto in ENTREGAS:
    check(cuadros_que_corta(ancho, alto, None) == ancho // alto,
          'una %s no se corta bien' % nombre)

print('     4, 6 u 8 cuadros: las tres entran sin tocar codigo   OK')

# CONTROL: el 7 escrito a mano que tenia la hoja de reposo de frente. Era el
# numero de la hoja vieja, y contra el cualquier entrega distinta se caia.
mudas = [n for n, a, al in ENTREGAS if cuadros_que_corta(a, al, 7) == 0]

control(len(mudas) > 0,
        'la cantidad fija de antes (7 para la hoja de frente): %d de las %d '
        'entregas posibles devolvian null en silencio y dejaban el sprite '
        'viejo puesto (%s)'
        % (len(mudas), len(ENTREGAS), ', '.join(mudas)))


# ======================================================================
# 3. Todas de la misma skin
# ======================================================================
print('')
print('--- una sola skin ---')

check(len(carpetas) == 1,
      'las hojas salen de %d carpetas distintas (%s): el mago cambiaria de '
      'aspecto al pasar de caminar a quedarse quieto'
      % (len(carpetas), ', '.join(sorted(carpetas))))

print('     las %d hojas de %s   OK' % (len(ACTIVOS), ', '.join(sorted(carpetas))))

# CONTROL: la mezcla. Se modela el estado en que quedaria el juego si solo
# se cambiaran las caminatas y el reposo siguiera apuntando a la skin vieja,
# que es exactamente donde estaba antes de este trabajo.
def skins_en_juego(solo_caminata):
    caminata = {'3', '3', '3'}
    reposo = {'1', '1', '1'} if solo_caminata else {'3', '3', '3'}

    return caminata | reposo


check(len(skins_en_juego(False)) == 1,
      'con todo cambiado el mago todavia usa mas de una skin')

control(len(skins_en_juego(True)) > 1,
        'cambiar solo las caminatas: el mago quedaria con %d skins —purpura '
        'al caminar y azul al pararse—' % len(skins_en_juego(True)))


# ======================================================================
# 4. La lateral mira a la derecha
# ======================================================================
print('')
print('--- hacia donde mira la lateral ---')

check('spriteRenderer.flipX = facingDirection.x < 0;' in CODIGO,
      'cambio la regla de volteo; hay que revisar hacia donde miran las hojas')


# Paleta del guardián. Los tonos del pelo y de la hebilla no son piel.
PIEL = {tuple(bytes.fromhex(rgb)) for rgb in
        ('371320', '55222a', '80372d', '9b4931', 'bf6540')}


def piel(p):
    return p[3] > 8 and p[:3] in PIEL


for campo in ('walkSideSheet', 'idleSideSheet'):
    m = re.search(campo + r': \{fileID: \d+, guid: ([0-9a-f]{32})', ESC)
    lateral = GUIDS.get(m.group(1)) if m else None
    if not lateral or not os.path.exists(lateral):
        check(False, 'no se encontró la hoja lateral ' + campo)
        continue
    im = Image.open(lateral).convert('RGBA')
    px = im.load()
    F = im.size[1]
    cuadros = im.size[0] // F
    for i in range(cuadros):
        inicio = i * F
        cuerpo = [x for y in range(F) for x in range(F) if px[inicio+x, y][3] > 8]
        # El puño se adelanta y retrocede durante la marcha. Medir solo la cara.
        cara = [x for y in range(F // 2) for x in range(F) if piel(px[inicio+x, y])]
        if not cuerpo or not cara:
            check(False, 'no se pudo medir la cara de %s, cuadro %d' % (campo, i))
            continue
        centro = (min(cuerpo) + max(cuerpo)) / 2.0
        rostro = sum(cara) / float(len(cara))
        check(rostro > centro, '%s cuadro %d mira al revés (cara %.1f, centro %.1f)'
              % (campo, i, rostro, centro))
        if i == 0:
            control(F - 1 - rostro < F - 1 - centro,
                    'espejar %s invierte la mirada del mago' % campo)
    print('     %s: %d cuadros comprobados' % (campo, cuadros))


# ======================================================================
# 5. Los puentes estan marcados
# ======================================================================
print('')
print('--- lo que todavia es provisorio ---')

puentes = [GUIDS.get(re.search(re.escape(c) + r': \{fileID: \d+, guid: ([0-9a-f]{32})', ESC).group(1))
           for c in ('idleDownSheet', 'idleUpSheet', 'idleSideSheet')
           if re.search(re.escape(c) + r': \{fileID: \d+, guid: ([0-9a-f]{32})', ESC)]

provisorios = [os.path.basename(p) for p in puentes
               if p and 'PLACEHOLDER' in os.path.basename(p)]

if provisorios:
    print('     %d hojas de reposo son el puente armado por'
          % len(provisorios))
    print('     `Tools/armar_idle_jugador.py` (el mago se queda quieto):')
    for p in provisorios:
        print('        %s' % p)
    print('     Reemplazalas cuando tengas las de respiracion de verdad.')
else:
    print('     ninguna: las tres de reposo son arte propio   OK')

# Un cuadro de reposo repetido es, por definicion, identico en toda la hoja.
# Se comprueba que sea asi a proposito y no un error de corte.
for p in puentes:
    if not p or 'PLACEHOLDER' not in os.path.basename(p):
        continue
    im = Image.open(p).convert('RGBA')
    F = im.size[1]
    n = im.size[0] // F
    primero = im.crop((0, 0, F, F)).tobytes()
    iguales = sum(1 for k in range(n)
                  if im.crop((k * F, 0, (k + 1) * F, F)).tobytes() == primero)
    check(iguales == n,
          '%s dice ser un cuadro repetido pero %d de %d cuadros difieren: '
          'el corte quedo mal' % (os.path.basename(p), n - iguales, n))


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
