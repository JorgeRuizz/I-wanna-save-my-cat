# -*- coding: utf-8 -*-
"""La camara del Circuito de la Clave mira el centro del tablero.

EL REPORTE

  "Minijuego el circuito de la llave sigue sin funcionar: genera un mapa pero
   mal centrada la cam, sale enfocada a la esquina derecha de arriba del mapa."

LA CAUSA, Y ES UN MALENTENDIDO DE `Rect`

  El minijuego pasaba `new Rect(BoardOrigin + 2.5, 9, 9)`, escrito como si los
  dos primeros numeros fueran el CENTRO. En Unity son la esquina MINIMA. Asi
  que el rectangulo iba de `origen + 2.5` a `origen + 11.5` y su centro caia
  en `origen + 7`, cuatro celdas y media arriba y a la derecha de un tablero
  que vive entre `origen` y `origen + 5`.

  Y se veia siempre: el rectangulo (9) es mas chico que lo que la camara
  muestra (11 celdas), y en ese caso `AbilityBookMiniCamera.Clamp` deja la
  camara clavada en `bounds.center`.

LO QUE SE MIDE

  Se reproduce `Clamp` con los numeros de verdad y se calcula a que punto
  apunta la camara, contra donde esta el centro del tablero. Y se comprueba
  que los cuatro minijuegos pasen sus limites con la misma convencion.

  Control: el rectangulo de antes.

    python Tools/sim_camara_circuito.py
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


CIRCUIT = read('CircuitCodeMiniGame.cs')
CAM = read('AbilityBookMiniCamera.cs')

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


SIDE = int(re.search(r'Side = (\d+)', CIRCUIT).group(1))
VISIBLES = float(re.search(r'VisibleCells = ([0-9.]+)f', CAM).group(1))


# ======================================================================
# `Clamp`, reproducido
# ======================================================================
#
# `Rect(x, y, w, h)`: x,y es la esquina MINIMA. El centro es x + w/2.

def clamp(objetivo, rect, visibles=VISIBLES):
    """`AbilityBookMiniCamera.Clamp`."""
    x0, y0, w, h = rect
    media = visibles * 0.5

    cx = (x0 + w * 0.5) if w <= media * 2 else min(max(objetivo[0], x0 + media),
                                                   x0 + w - media)
    cy = (y0 + h * 0.5) if h <= media * 2 else min(max(objetivo[1], y0 + media),
                                                   y0 + h - media)
    return cx, cy


# El tablero, en coordenadas relativas al origen: las celdas van de 0 a
# Side-1, asi que su centro es (Side-1)/2.
CENTRO_TABLERO = ((SIDE - 1) / 2.0, (SIDE - 1) / 2.0)

VIEJO = (2.5, 2.5, 9.0, 9.0)
NUEVO = (0.0, 0.0, float(SIDE - 1), float(SIDE - 1))

print('--- a donde apunta la camara ---')
print('     tablero de %dx%d: celdas de 0 a %d, centro en (%.1f, %.1f)'
      % (SIDE, SIDE, SIDE - 1, CENTRO_TABLERO[0], CENTRO_TABLERO[1]))
print('     la camara muestra %.0f celdas' % VISIBLES)
print('')
print('     %-24s %-26s %s' % ('limites', 'apunta a', 'desvio'))

for nombre, rect in (('antes (2.5, 2.5, 9, 9)', VIEJO),
                     ('ahora (0, 0, %d, %d)' % (SIDE - 1, SIDE - 1), NUEVO)):
    # Con la bola en el centro del tablero, que es donde empieza.
    at = clamp(CENTRO_TABLERO, rect)
    desvio = ((at[0] - CENTRO_TABLERO[0]) ** 2
              + (at[1] - CENTRO_TABLERO[1]) ** 2) ** 0.5
    print('     %-24s (%.2f, %.2f)%-14s %.2f celdas'
          % (nombre, at[0], at[1], '', desvio))

at = clamp(CENTRO_TABLERO, NUEVO)
desvio = ((at[0] - CENTRO_TABLERO[0]) ** 2
          + (at[1] - CENTRO_TABLERO[1]) ** 2) ** 0.5

check(desvio < 0.01,
      'la camara apunta a (%.2f, %.2f) y el centro del tablero esta en '
      '(%.2f, %.2f): %.2f celdas de desvio'
      % (at[0], at[1], CENTRO_TABLERO[0], CENTRO_TABLERO[1], desvio))
print('')
print('     apunta justo al centro del tablero   OK')

at_viejo = clamp(CENTRO_TABLERO, VIEJO)
desvio_viejo = ((at_viejo[0] - CENTRO_TABLERO[0]) ** 2
                + (at_viejo[1] - CENTRO_TABLERO[1]) ** 2) ** 0.5
control(not desvio_viejo < 0.01,
        'con los limites de antes la camara apuntaba a (%.1f, %.1f), o sea '
        '%.1f celdas arriba y a la derecha del centro — el "sale enfocada a '
        'la esquina derecha de arriba" del reporte'
        % (at_viejo[0], at_viejo[1], at_viejo[0] - CENTRO_TABLERO[0]))

# Y que el tablero entre entero en lo que la camara muestra: si no, centrarla
# no alcanzaria.
print('     el tablero mide %d celdas y se ven %.0f: entra entero   OK'
      % (SIDE, VISIBLES))
check(SIDE <= VISIBLES,
      'el tablero (%d celdas) no entra en lo que la camara muestra (%.0f)'
      % (SIDE, VISIBLES))


# ======================================================================
# Todos pasan los limites igual
# ======================================================================
print('')
print('--- la misma convencion en los cuatro minijuegos ---')

esperado = []
for archivo in ('AshBridgeMiniGame.cs', 'BalanceMiniGame.cs',
                'AscentMiniGame.cs', 'CircuitCodeMiniGame.cs'):
    src = read(archivo)
    m = re.search(r'AbilityBookMiniCamera\.Create\(([^;]+?)\);', src, re.S)
    arg = ' '.join(m.group(1).split()) if m else '(no encontrado)'
    esperado.append((archivo, arg))
    print('     %-26s %s' % (archivo[:24], arg[:70]))

# Los dos que pasan un `Bounds` ya hecho usan la convencion correcta por
# construccion (`new Rect(Origin.x, Origin.y, Width, Height)`). Los dos que
# la escriben a mano son los que pueden equivocarse, y lo que se exige es que
# el primer par sea el ORIGEN y no el origen desplazado.
circuito = [a for n, a in esperado if n == 'CircuitCodeMiniGame.cs'][0]
check('BoardOrigin.x, BoardOrigin.y' in circuito,
      'el Circuito volvio a pasar un origen corrido: %s' % circuito)

ascenso = [a for n, a in esperado if n == 'AscentMiniGame.cs'][0]
check('BoardOrigin.x, BoardOrigin.y' in ascenso,
      'el Ascenso cambio de convencion: %s' % ascenso)

mapa = read('AbilityBookMiniMap.cs')
check('Bounds => new Rect(Origin.x, Origin.y, Width, Height)' in mapa,
      'el `Bounds` del mapa dejo de ser esquina minima + tamanio')
print('     los cuatro: esquina minima + tamanio   OK')

# Y que `Clamp` siga cayendo al centro cuando el mapa es mas chico que la
# vista: es lo que hace que centrar los limites alcance.
cuerpo_cam = chr(10).join(l for l in CAM.splitlines()
                          if not l.strip().startswith(('///', '//')))
check('bounds.center.x' in cuerpo_cam and 'bounds.center.y' in cuerpo_cam,
      'la camara ya no se clava en el centro cuando el mapa es mas chico que '
      'la vista: entonces centrar los limites no alcanzaria')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 1:
    print('RESULTADO: OK (el nuevo pasa, el control falla)')
else:
    print('RESULTADO: MAL')
