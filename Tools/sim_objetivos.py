# -*- coding: utf-8 -*-
"""El panel de objetivos, abajo a la derecha y creciendo hacia arriba.

QUE SE MIDE

  1. QUE NO TAPE LOS HUEVOS. El contador de huevos vive en la misma esquina.
     El panel tiene que apoyarse ARRIBA de el, y seguir apoyado ahi por
     muchos objetivos que se agreguen.

  2. QUE CREZCA HACIA ARRIBA. Es lo que pidio el reporte y es lo que hace el
     pivote: con el borde de abajo clavado, cada renglon nuevo sube el techo
     en vez de bajar el piso.

  3. QUE NO SE SALGA POR ARRIBA. Crecer hacia arriba sin limite terminaria
     chocando contra la fila de habilidades y la carta de maldiciones, que
     viven en la esquina de ARRIBA a la derecha.

El control es el pivote centrado de antes, que tiene que FALLAR el primer
punto: cada objetivo nuevo le baja el piso medio renglon.
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def number(source, name):
    m = re.search(r'%s\s*=\s*(-?[0-9.]+)f' % name, source)
    assert m, name
    return float(m.group(1))


PANEL = read('LevelObjectivesPanel.cs')
EGGS = read('SecretEggCounter.cs')

ROW = number(PANEL, 'RowHeight')
PAD = number(PANEL, 'Padding')
BOTTOM = number(PANEL, 'BottomOffset')
RIGHT = number(PANEL, 'RightMargin')

# El contador de huevos: `anchoredPosition` y `sizeDelta` del C#.
#
# El `+ MobileHudSpace.ColumnLift` del final es opcional a proposito: en el
# celular esa esquina es del boton de daga y la columna entera sube (ver
# `Tools/sim_daga_esquina.py`). Lo que se mide aca es el reparto de la
# esquina, que no cambia — el contador y el panel suben LO MISMO, asi que la
# distancia entre los dos es la misma en los dos modos.
m = re.search(r'rect\.anchoredPosition = new Vector2\(-([0-9.]+)f, ([0-9.]+)f'
              r'(?: \+ MobileHudSpace\.ColumnLift)?\);\s*\n'
              r'\s*rect\.sizeDelta = new Vector2\(([0-9.]+)f, ([0-9.]+)f\);', EGGS)
assert m, 'no se pudo leer el contador de huevos'

EGG_RIGHT = float(m.group(1))
EGG_Y = float(m.group(2))
EGG_H = float(m.group(4))
EGG_TOP = EGG_Y + EGG_H

# La pantalla de referencia del Canvas (800x600, ConstantPixelSize).
SCREEN_H = 600.0

# Lo que ocupa la esquina de ARRIBA a la derecha: el reloj y debajo la fila
# de habilidades (`AbilitiesHudIconStyler.topMarginY`).
TOP_TAKEN = abs(number(read('AbilitiesHudIconStyler.cs'), 'topMarginY')) + 70.0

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


def height(rows, expanded):
    """La cuenta de `Resize`."""
    content = ROW * rows
    return (ROW + 6.0 + content + PAD) if expanded else (ROW + 8.0)


def edges(rows, expanded, centred):
    """Borde de abajo y de arriba del panel, en pixeles desde el piso."""
    h = height(rows, expanded)

    if centred:
        # El viejo: pivote (1, 0.5) anclado al medio de la pantalla.
        middle = SCREEN_H / 2.0
        return middle - h / 2.0, middle + h / 2.0

    # El nuevo: pivote (1, 0), borde de abajo clavado en BottomOffset.
    return BOTTOM, BOTTOM + h


print('--- la esquina de abajo a la derecha ---')
print('     contador de huevos: de y=%.0f a y=%.0f, margen derecho %.0f'
      % (EGG_Y, EGG_TOP, EGG_RIGHT))
print('     panel: apoya en y=%.0f, margen derecho %.0f' % (BOTTOM, RIGHT))

check(RIGHT == EGG_RIGHT,
      'los margenes derechos no coinciden (%.0f contra %.0f): se ve corrido'
      % (RIGHT, EGG_RIGHT))

check(BOTTOM >= EGG_TOP,
      'el panel apoya en %.0f y los huevos llegan hasta %.0f: lo pisa'
      % (BOTTOM, EGG_TOP))

print('')
print('--- crece hacia arriba ---')

for rows in (1, 3, 5, 8, 12):
    low, high = edges(rows, True, False)
    print('     %2d objetivos: de y=%.0f a y=%.0f  (alto %.0f)'
          % (rows, low, high, high - low))

    check(low >= EGG_TOP,
          'con %d objetivos el panel baja hasta %.0f y tapa los huevos'
          % (rows, low))

# El piso tiene que ser SIEMPRE el mismo: eso es crecer hacia arriba.
floors = set(round(edges(r, True, False)[0], 3) for r in (1, 3, 5, 8, 12))
check(len(floors) == 1,
      'el borde de abajo se mueve (%s): no esta creciendo hacia arriba'
      % sorted(floors))

# Y plegado tampoco se despega del contador.
low, high = edges(5, False, False)
print('     plegado:      de y=%.0f a y=%.0f' % (low, high))
check(low >= EGG_TOP, 'plegado tambien tapa los huevos')

print('')
print('--- no choca con lo de arriba ---')

low, high = edges(12, True, False)
print('     doce objetivos llegan a y=%.0f; arriba hay cosas desde y=%.0f'
      % (high, SCREEN_H - TOP_TAKEN))

check(high <= SCREEN_H - TOP_TAKEN,
      'con doce objetivos el panel llega a %.0f y se mete en la esquina de '
      'arriba, que empieza en %.0f' % (high, SCREEN_H - TOP_TAKEN))

# ---- el control: el pivote centrado de antes ----
print('')
print('--- CONTROL: el pivote centrado de antes ---')

old_floors = set(round(edges(r, True, True)[0], 3) for r in (1, 3, 5, 8, 12))
low1, _ = edges(1, True, True)
low12, _ = edges(12, True, True)

print('     con 1 objetivo apoya en y=%.0f; con 12, en y=%.0f' % (low1, low12))

control(len(old_floors) > 1,
        'centrado, el borde de abajo se movia con cada objetivo (%d alturas '
        'distintas)' % len(old_floors))

control(low12 < low1,
        'centrado, cada objetivo nuevo BAJABA el panel: de %.0f a %.0f'
        % (low1, low12))

print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 2:
    print('RESULTADO: OK (el nuevo pasa, el control falla)')
else:
    print('RESULTADO: MAL')
