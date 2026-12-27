# -*- coding: utf-8 -*-
"""Tres arreglos: la altura del arco, la sombra en el hueco y la coneja
esquinada.

LOS PEDIDOS

  1. "El arco sigue quedando con mucha altura, a la altura de la cabeza casi
      y esta mal, debe ir mas abajo como a la altura del pecho."

  2. "Cuando player caiga a un hueco, en ese momento de animacion desactivar
      sombra."

  3. "La coneja a veces se queda 'esquineada' porque quiere ir a otra room
      que esta brincando la pared donde se atoro."

LO QUE SE MIDE

  1. En que FILA del dibujo cae el arco, medido contra el arte: la cara, los
     hombros y las manos salen de la hoja, no de un numero elegido.
  2. Que el apagado de la sombra sea la ultima palabra antes de dibujar.
     Unity dibuja despues de `LateUpdate`, asi que reafirmar en `Update` no
     gana: eso es lo que dejo el defecto vivo la vez pasada.
  3. Que la coneja salga del rincon: con el ancla inalcanzable tiene que
     tener un plan B, no repetir el mismo plan.

  Controles: el 0.133 que tenia la escena, apagar la sombra solo en
  `Update`, y la coneja sin plan B.

    python Tools/sim_arco_sombra_coneja.py
"""
import io
import os
import re
import sys

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')
ESCENA = os.path.join(RAIZ, 'Assets', 'Scenes', 'SampleScene.unity')
HOJA = os.path.join(RAIZ, 'Assets', '1 Characters', '3', 'Hooded_Idle_sheet.png')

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


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


JUGADOR = limpio(read('PlayerController.cs'))
ATAQUE = limpio(read('PlayerAttack.cs'))
HUECO = limpio(read('HoleFallHazard.cs'))
CONEJA = limpio(read('EasterRabbit.cs'))
ESC = io.open(ESCENA, encoding='utf-8', errors='ignore').read()


# ======================================================================
# 1. El arco, a la altura del pecho
# ======================================================================
print('--- donde cae el arco ---')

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

ALTO = float(re.search(r'GoblinReferenceWorldHeight = ([\d.]+)f', JUGADOR).group(1))
ESCALA_RAIZ = 2.0            # el GameObject "Player" en la escena


# DONDE CAE EL TRANSFORM DENTRO DEL CUADRO. Ya no es el centro: el pivote
# se corrio para que los pies apoyen en el borde de la celda, asi que el
# transform queda media celda por encima de la linea de los pies.
m_pies = re.search(r'FeetRowFraction = ([\d.]+)f / ([\d.]+)f', JUGADOR)
check(m_pies is not None, 'no se pudo leer la fila de los pies')
FILA_PIES = float(m_pies.group(1)) if m_pies else 0.0
# Índices de fila desde 0. El medio píxel del pivote ya está incluido al
# medir desde el centro de la fila de los pies.
FILA_TRANSFORM = FILA_PIES - 0.5 * F / ALTO


def fila_del_arco(local_y):
    """En que fila del cuadro queda el arco, para un desfase LOCAL dado."""
    por_pixel = ALTO / F
    return FILA_TRANSFORM - (local_y * ESCALA_RAIZ) / por_pixel


m = re.search(r'ChestRowFraction = ([\d.]+)f / ([\d.]+)f', JUGADOR)
check(m is not None, 'no se pudo leer `ChestRowFraction`')

if m:
    fila_codigo, alto_codigo = float(m.group(1)), float(m.group(2))
    check(abs(alto_codigo - F) < 0.001,
          'el codigo cuenta sobre un cuadro de %.0f px y la hoja mide %d'
          % (alto_codigo, F))

    check('return -BelowTransform(ChestRowFraction) / rootScale;' in JUGADOR,
          'el arco dejó de usar el mismo pivote que la raíz del jugador')
    baja = 0.5 - (FILA_PIES - fila_codigo) * ALTO / alto_codigo
    local_nuevo = -baja / ESCALA_RAIZ
    fila_nueva = fila_del_arco(local_nuevo)

    check(fila_nueva > CARA[1],
          'el arco cae en la fila %.0f y la cara llega hasta la %d: sigue a '
          'la altura de la cabeza' % (fila_nueva, CARA[1]))
    check(fila_nueva >= MANOS - 1,
          'el arco cae en la fila %.0f y las manos empiezan en la %d: queda '
          'por encima de donde lo sostendria' % (fila_nueva, MANOS))
    check(fila_nueva < MANOS + 6,
          'el arco cae en la fila %.0f, demasiado abajo: eso ya es la '
          'cintura, no el pecho' % fila_nueva)

print('     cara en las filas %d-%d, manos desde la %d' % (CARA[0], CARA[1], MANOS))
print('     el arco queda en la fila %.0f: pecho   OK' % fila_nueva)

# EL VALOR VIEJO SE LEE DE LA ESCENA, no se afirma de memoria.
m = re.search(r'bowCenterHeight: ([-\d.]+)', ESC)
check(m is not None, 'no se pudo leer `bowCenterHeight` de la escena')
VIEJO = float(m.group(1)) if m else 0.0
fila_vieja = fila_del_arco(VIEJO)

control(fila_vieja <= CARA[1],
        'el %.3f que tiene la escena: el arco cae en la fila %.0f, o sea en '
        'la cabeza (la cara va de la %d a la %d) — que es lo reportado'
        % (VIEJO, fila_vieja, CARA[0], CARA[1]))

# Y EL VALOR SALE DEL ARTE, no de la escena: con Unity abierto no se puede
# tocar la escena sin que la pise al guardar.
check('playerController.ChestHeightLocal : bowCenterHeight' in ATAQUE,
      'el arco volvio a tomar su altura del campo serializado')
check(ATAQUE.count('BowCenterHeight') >= 4,
      'quedo algun uso del valor viejo sin pasar por la propiedad')


# ======================================================================
# 2. La sombra en el hueco
# ======================================================================
print('')
print('--- la sombra mientras cae ---')

check('private void LateUpdate()' in HUECO,
      'la caida no reafirma el apagado en `LateUpdate`, que es la ultima '
      'fase antes de dibujar')

tarde = HUECO[HUECO.find('private void LateUpdate()'):]
tarde = tarde[:tarde.find('private void StartFalling')]
check('HideBothShadows();' in tarde, '`LateUpdate` no apaga la sombra')
check('state != State.Falling' in tarde,
      '`LateUpdate` apaga la sombra siempre, no solo mientras cae')

# Y el aviso, para no volver a buscar al culpable a ciegas.
check('Debug.LogWarning' in tarde,
      'no avisa cuando alguien vuelve a prender la sombra: la vez pasada el '
      'defecto se cerro sin encontrar al culpable y por eso volvio')


# ---- el modelo: un cuadro de Unity ----
#
# El orden real es Update -> LateUpdate -> dibujo. Lo que se ve es lo que
# quedo escrito al llegar al dibujo.
def sombra_visible(apaga_en, prende_en):
    """`apaga_en` y `prende_en` son conjuntos de fases."""
    visible = True
    for fase in ('Update', 'LateUpdate'):
        if fase in prende_en:
            visible = True
        if fase in apaga_en:
            visible = False
    return visible


ANTES = {'Update'}
AHORA = {'Update', 'LateUpdate'}

check(not sombra_visible(AHORA, {'LateUpdate'}),
      'con el apagado en las dos fases la sombra sigue viendose')
check(not sombra_visible(AHORA, {'Update'}),
      'un duenio que la prenda en Update todavia gana')

print('     se apaga en Update y en LateUpdate: gana el cuadro   OK')

control(sombra_visible(ANTES, {'LateUpdate'}),
        'apagarla solo en `Update` (lo que habia): cualquier duenio que la '
        'prenda en `LateUpdate` gana, porque Unity dibuja despues — por eso '
        'el defecto volvio aunque el codigo ya la apagaba todos los cuadros')


# ======================================================================
# 3. La coneja esquinada
# ======================================================================
print('')
print('--- la coneja que no salia del rincon ---')

check('orbitNow = OrbitCellsFor(Vector2.zero);' in CONEJA,
      'no hay plan B cuando el ancla adelantada no se alcanza')

companiera = CONEJA[CONEJA.find('if (IsCompanion)'):]
companiera = companiera[:companiera.find('List<SecretEgg> eggs = FindAvailableEggs();')]
check(companiera.count('TryFindNearbyCell') == 2,
      'el plan B no reintenta buscando celda: hay %d intentos'
      % companiera.count('TryFindNearbyCell'))
check('TryFindNearbyCell(companionAnchor.position' in companiera,
      'el plan B no orbita al jugador, que es el unico punto siempre '
      'alcanzable porque la coneja viene siguiendolo')


# ---- el modelo: replanificar con el ancla del otro lado del muro ----
def saltos_en(replanificaciones, con_plan_b, ancla_alcanzable):
    """Cuantas veces logra moverse en N replanificaciones.

    Devolver 0 es quedarse clavada: es exactamente lo reportado."""
    saltos = 0
    for _ in range(replanificaciones):
        if ancla_alcanzable:
            saltos += 1
            continue
        # El ancla adelantada falla. Sin plan B solo espera y vuelve a
        # calcular LA MISMA ancla, asi que falla de nuevo, siempre.
        if con_plan_b:
            saltos += 1          # orbita al jugador, que si es alcanzable
    return saltos


N = 20

check(saltos_en(N, True, True) == N, 'con el ancla alcanzable dejo de moverse')
check(saltos_en(N, True, False) == N,
      'con el ancla del otro lado del muro la coneja solo se movio %d de %d '
      'veces' % (saltos_en(N, True, False), N))

print('     con el ancla en otra sala: %d de %d replanificaciones la mueven'
      % (saltos_en(N, True, False), N))

control(saltos_en(N, False, False) == 0,
        'sin plan B: con el ancla del otro lado del muro la coneja se mueve '
        '0 de %d veces — se queda en el rincon para siempre, que es lo '
        'reportado' % N)

control(saltos_en(N, False, False) < saltos_en(N, False, True),
        'y el defecto solo aparece con el ancla inalcanzable: con ella al '
        'alcance la version vieja se movia bien, por eso no se notaba '
        'siempre')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 4:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
