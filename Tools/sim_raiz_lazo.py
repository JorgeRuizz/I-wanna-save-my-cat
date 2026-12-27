# -*- coding: utf-8 -*-
"""De donde sale el rayo del Centro de Energia: de la raiz, no de la cara.

EL PEDIDO

  "El rayo del centro del sprite ahora le sale de la cara y debe salirle de
   abajo simbolizando la 'raiz', en la zona pelvica."

LO QUE SE MIDE

  Todo contra el ARTE, no contra numeros elegidos a ojo:

  1. Donde esta la cara en la hoja (pixeles de piel) y donde la pelvis (la
     fila en que la silueta se parte en dos piernas).
  2. Que descartar el ancla en el torso y en la cara siga siendo necesario
     al cambiar la silueta del mago.
  3. Que el ancla nueva caiga en la pelvis y por debajo de la cara.
  4. Que el dibujo de la cuerda use el ancla, y que las cuentas de alcance
     NO la usen: mover el extremo visual no tiene que mover el tiron.

  Controles: anclar en el transform (lo de antes) y anclar en los pies.

    python Tools/sim_raiz_lazo.py
"""
import io
import os
import re
import sys

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')
HOJA = os.path.join(RAIZ, 'Assets', '1 Characters', '3',
                    'Hooded_Idle_sheet.png')

try:
    from PIL import Image
except ImportError:
    print('hace falta Pillow: pip install Pillow')
    sys.exit(1)

fallos = []
controles = []

if not os.path.exists(HOJA):
    print('no existe %s: si cambio el arte, hay que reapuntar este simulador'
          % os.path.basename(HOJA))
    sys.exit(1)


def check(ok, msg):
    if not ok:
        fallos.append(msg)


def control(ok, msg):
    if ok:
        controles.append(msg)
    else:
        fallos.append('CONTROL SIN DIENTES: ' + msg)


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


JUGADOR = limpio(read('PlayerController.cs'))
CENTRO = limpio(read('EnergyCenterEffects.cs'))


# ======================================================================
# 1. El arte: donde esta la cara y donde la pelvis
# ======================================================================
print('--- lo que dice la hoja ---')

im = Image.open(HOJA).convert('RGBA')
F = im.size[1]
px = im.crop((0, 0, F, F)).load()


# Paleta del guardián. Los tonos del pelo y de la hebilla no son piel.
PIEL = {tuple(bytes.fromhex(rgb)) for rgb in
        ('371320', '55222a', '80372d', '9b4931', 'bf6540')}


def piel(p):
    return p[3] > 8 and p[:3] in PIEL


filas_piel = [y for y in range(F) if any(piel(px[x, y]) for x in range(F))]
cara = [y for y in filas_piel if y < F // 2]
manos = [y for y in filas_piel if y >= F // 2]
if not cara or not manos:
    sys.exit('FALLA: se esperaba piel en la cara y en las manos del mago')

CARA = (min(cara), max(cara))
MANOS = min(manos)


def entre_las_piernas(y):
    """La abertura central tiene silueta a ambos lados. La capa deja huecos laterales."""
    mitad = F // 2
    return (px[mitad, y][3] <= 8
            and any(px[x, y][3] > 8 for x in range(F // 4, mitad))
            and any(px[x, y][3] > 8 for x in range(mitad + 1, 3 * F // 4)))


# Seguir el espacio entre las botas hacia arriba evita detectar la capa
# o una mota transparente aislada como la bifurcación de las piernas.
pelvis = F - 2
if not entre_las_piernas(pelvis):
    sys.exit('FALLA: no se distinguen las dos botas en el reposo lateral')
while pelvis > F // 2 and entre_las_piernas(pelvis - 1):
    pelvis -= 1
PELVIS = pelvis
check(PELVIS > max(manos), 'la separación de piernas debe quedar debajo de las manos')

print('     cara en las filas %d-%d, manos desde la %d' % (CARA[0], CARA[1], MANOS))
print('     pelvis (se parten las piernas) en la fila %d' % PELVIS)


# ======================================================================
# 2. Una salida a la altura de la cara reproduce el error.
# ======================================================================
def en_la_cara(fila):
    return CARA[0] <= fila <= CARA[1]


def en_la_raiz(fila):
    return abs(fila - PELVIS) < 0.001


# ======================================================================
# 3. El ancla nueva cae en la pelvis
# ======================================================================
print('')
print('--- donde quedo ---')

m = re.search(r'PelvisRowFraction = ([\d.]+)f / ([\d.]+)f', JUGADOR)
check(m is not None, 'no se pudo leer `PelvisRowFraction`')

if m:
    fila_codigo = float(m.group(1))
    alto_codigo = float(m.group(2))

    check(abs(alto_codigo - F) < 0.001,
          'el codigo cuenta sobre un cuadro de %.0f px y la hoja mide %d'
          % (alto_codigo, F))
    check(en_la_raiz(fila_codigo),
          'el codigo usa la fila %.0f y la pelvis medida sobre el arte esta '
          'en la %d' % (fila_codigo, PELVIS))

    check(not en_la_cara(fila_codigo),
          'la fila %.0f sigue cayendo en la cara' % fila_codigo)

# Y la distancia sale del alto mundial, no de un numero suelto.
ALTO = float(re.search(r'GoblinReferenceWorldHeight = ([\d.]+)f', JUGADOR).group(1))
check('Vector3.down * BelowTransform(PelvisRowFraction)' in JUGADOR,
      '`RootAnchor` dejo de derivarse del alto mundial: una distancia fija '
      'hay que volver a medirla cada vez que el jugador cambie de tamanio')

# SE MIDE DESDE LOS PIES. El pivote del sprite ya no esta al centro del
# cuadro —se corrio para que los pies apoyen en el borde de la celda—, asi
# que el punto fijo es la linea de los pies, a media celda del transform.
m_pies = re.search(r'FeetRowFraction = ([\d.]+)f / ([\d.]+)f', JUGADOR)
check(m_pies is not None, 'no se pudo leer la fila de los pies')
FILA_PIES = float(m_pies.group(1)) if m_pies else 0.0

check(FILA_PIES > PELVIS,
      'los pies (%0.f) tendrian que estar por debajo de la pelvis (%d)'
      % (FILA_PIES, PELVIS))

baja = 0.5 - (FILA_PIES - PELVIS) / float(F) * ALTO
print('     baja %.3f unidades (%d px de arte) y queda en la pelvis   OK'
      % (baja, round(baja * F / ALTO)))

fila_cara = cara[len(cara) // 2]
fila_transform = FILA_PIES - 0.5 * F / ALTO
control(en_la_cara(fila_cara) and not en_la_raiz(fila_cara),
        'un ancla sobre la cara (fila %d) reproduce el fallo' % fila_cara)
control(CARA[1] < fila_transform < MANOS and not en_la_raiz(fila_transform),
        'anclar en el transform deja el rayo en el torso (fila %.1f)' % fila_transform)
control(F - 1 > PELVIS and not en_la_raiz(F - 1),
        'anclar en los pies (fila %d): quedaria por debajo del cuerpo y el '
        'rayo se leeria saliendo del piso, no de la raiz' % (F - 1))


# ======================================================================
# 4. Cambio el dibujo, no el alcance
# ======================================================================
print('')
print('--- que se movio y que no ---')

check('Vector3 a = YoYoPlayerAnchor() + Vector3.forward * -0.1f;' in CENTRO,
      'la cuerda no sale del ancla')
check('yoYoPlayerController.RootAnchor' in CENTRO,
      '`YoYoPlayerAnchor` no usa la raiz del jugador')

# EL ANCLA SE LLAMA UNA SOLA VEZ, Y EN EL DIBUJO. Si apareciera en las
# cuentas de alcance, mover el extremo visual moveria el tiron.
# TODAS LAS LLAMADAS, DENTRO DEL DIBUJO. Contar que fuera UNA era de mas:
# el rayo tiene dos extremos que dibujar —la cuerda y las chispas que la
# recorren— y las dos tienen que salir del mismo punto. Lo que importa no
# es cuantas veces se pida el ancla, sino que no se pida FUERA del dibujo,
# porque ahi moveria el alcance.
llamadas = (CENTRO.count('YoYoPlayerAnchor()')
            - CENTRO.count('private Vector3 YoYoPlayerAnchor()'))

dibujo = CENTRO[CENTRO.find('private void UpdateYoYoBolt()'):]
dibujo = dibujo[:dibujo.find('private void FinishYoYo()')]

check(llamadas >= 1, 'nadie pide el ancla')
check(dibujo.count('YoYoPlayerAnchor()') == llamadas,
      'de las %d llamadas al ancla, %d estan fuera de `UpdateYoYoBolt`: ahi '
      'moverian el alcance y no solo el dibujo'
      % (llamadas, llamadas - dibujo.count('YoYoPlayerAnchor()')))

# Y LA RAIZ SE LEE EN UN SOLO LUGAR. Es el embudo: si alguien la copiara a
# las cuentas de distancia, el alcance se movería con el dibujo.
check(CENTRO.count('RootAnchor') == 1,
      'la raiz se lee en %d lugares y tiene que leerse en uno'
      % CENTRO.count('RootAnchor'))

# Las cuentas de alcance siguen midiendo contra el transform del jugador.
check('float RopeLength => GetYoYoMaxDistance();' in CENTRO,
      'cambio el largo de la cuerda')
check(CENTRO.count('yoYoPlayer.position') >= 3,
      'las cuentas de alcance dejaron de medir contra el transform: quedan '
      'solo %d usos de `yoYoPlayer.position`'
      % CENTRO.count('yoYoPlayer.position'))

print('     la raiz se lee 1 vez, dentro de `UpdateYoYoBolt`')
print('     y quedan %d cuentas midiendo contra el transform   OK'
      % CENTRO.count('yoYoPlayer.position'))


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 3:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
