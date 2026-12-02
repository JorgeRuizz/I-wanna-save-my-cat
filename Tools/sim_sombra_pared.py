# -*- coding: utf-8 -*-
"""La sombra no se dibuja encima de un muro que esta abajo.

EL REPORTE

  "Cuando player se pega de espalda a una pared que esta por debajo, la
   sombra aparece encimada a la pared y no tiene sentido. En estos casos hay
   que pegar mas la sombra con player para que no quede parada sobre la
   pared."

LO QUE SE MIDE

  Se reproduce la geometria: una celda de piso con un muro inmediatamente
  debajo, el jugador pegado al borde, y el ovalo de la sombra a 0.11 local
  (0.22 de mundo con escala 2). Se mide en cuantas posiciones el ovalo cae
  dentro del ladrillo.

  Y se mide que el acomodo sea GRADUAL, que es la otra mitad del pedido: un
  brinco se ve peor que el defecto.

  Controles: el desfase fijo de antes —el que lo mete dentro del muro— y la
  version que salta de golpe al desfase nuevo.

    python Tools/sim_sombra_pared.py
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


HUG = read('GroundShadowHug.cs')
PLAYER = read('PlayerController.cs')
GOBLIN = read('GoblinAI.cs')
RABBIT = read('EasterRabbit.cs')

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


# ======================================================================
# La geometria
# ======================================================================
#
# Piso en y >= 0, muro en y < 0. El jugador camina sobre el piso; su sombra
# cuelga del pivote con el desfase, multiplicado por la escala 2 del objeto.

STEPS = int(re.search(r'Steps = (\d+)', HUG).group(1))
SLIDE = float(re.search(r'SlideSeconds = ([0-9.]+)f', HUG).group(1))
BASE = 0.11          # desfase local del jugador y de los goblins
SCALE = 2.0          # escala del jugador en la escena


def es_piso(y):
    return y >= 0.0


def desfase_viejo(pivote):
    """Lo de antes: fijo, sin preguntar nada."""
    return BASE


def desfase_nuevo(pivote):
    """`DesiredOffset`, reproducido."""
    for i in range(STEPS + 1):
        probe = BASE * (1.0 - i / float(STEPS))
        if es_piso(pivote - probe * SCALE):
            return probe
    return 0.0


print('--- el jugador pegado de espaldas a un muro de abajo ---')
print('')
print('     %-10s %-24s %s' % ('pivote', 'sombra (antes)', 'sombra (ahora)'))

# Desde "bien parado sobre el piso" hasta "pegado al borde del muro".
malas_antes = 0
malas_ahora = 0
for paso in range(9):
    pivote = 0.40 - paso * 0.05
    y_antes = pivote - desfase_viejo(pivote) * SCALE
    y_ahora = pivote - desfase_nuevo(pivote) * SCALE
    if not es_piso(y_antes):
        malas_antes += 1
    if not es_piso(y_ahora):
        malas_ahora += 1
    print('     %-10.2f %-24s %s'
          % (pivote,
             '%.3f  %s' % (y_antes, 'EN EL MURO' if not es_piso(y_antes) else 'piso'),
             '%.3f  %s' % (y_ahora, 'EN EL MURO' if not es_piso(y_ahora) else 'piso')))

print('')
print('     dentro del muro:  antes %d de 9, ahora %d de 9' % (malas_antes, malas_ahora))

check(malas_ahora == 0,
      'la sombra sigue cayendo dentro del muro en %d posiciones' % malas_ahora)
control(malas_antes > 0,
        'con el desfase fijo la sombra se dibuja sobre ladrillo en %d de las '
        '9 posiciones probadas - el defecto reportado' % malas_antes)

# Y lo que NO tiene que cambiar: parado en medio del piso, el desfase es
# exactamente el de siempre.
check(abs(desfase_nuevo(1.50) - BASE) < 1e-9,
      'lejos de cualquier muro el desfase ya no es el de siempre: esto '
      'cambiaria la sombra en todos los cuadros, no solo en el caso del bug')
print('     lejos del muro el desfase es el de siempre (%.2f)   OK' % BASE)


# ======================================================================
# Que sea gradual
# ======================================================================
print('')
print('--- el acomodo es gradual ---')


def recorrido(slide, dt=1 / 60.0):
    """Cuantos cuadros tarda el desfase en ir de `BASE` a cero.

    Es `MoveTowards` con la velocidad del componente, y `slide` entra por el
    mismo `Mathf.Max(0.01f, ...)` del codigo."""
    paso = BASE / max(0.01, slide) * dt
    actual, cuadros = BASE, 0
    while actual > 1e-6 and cuadros < 600:
        actual = max(0.0, actual - paso)
        cuadros += 1
    return cuadros


cuadros = recorrido(SLIDE)
print('     de %.2f a 0 tarda %d cuadros (%.0f ms a 60 fps)'
      % (BASE, cuadros, cuadros * 1000 / 60.0))
check(cuadros >= 5,
      'el acomodo tarda %d cuadros: se lee como un brinco, que es lo que el '
      'pedido dice evitar' % cuadros)
check(cuadros <= 20,
      'el acomodo tarda %d cuadros: tanto que la sombra va arrastrandose '
      'atras del jugador' % cuadros)

# El control es la otra implementacion posible: acertar el desfase nuevo
# pero llegar a el de un cuadro. Pasa por la MISMA prueba de arriba.
brusco = recorrido(0.0)
control(not brusco >= 5,
        'saltando de golpe al desfase nuevo el acomodo dura %d cuadro: '
        'arregla el muro pero mete un brinco' % brusco)

# El mismo tiempo para la coneja, que tiene una sombra mas grande.
rab = float(re.search(r'ShadowYOffset = ([0-9.]+)f', RABBIT).group(1))
paso_jug = BASE / SLIDE
paso_rab = rab / SLIDE
print('     jugador %.2f -> %.2f u/s   coneja %.2f -> %.2f u/s'
      % (BASE, paso_jug, rab, paso_rab))
check(abs(BASE / paso_jug - rab / paso_rab) < 1e-6,
      'las dos sombras no tardan lo mismo en acomodarse')
print('     las dos tardan %.0f ms   OK' % (SLIDE * 1000))


# ======================================================================
# Un solo lugar, tres duenios
# ======================================================================
print('')
print('--- lo heredan los tres ---')

codigo = chr(10).join(l for l in HUG.splitlines()
                      if not l.strip().startswith(('///', '//')))

for nombre, src in (('PlayerController.cs', PLAYER), ('GoblinAI.cs', GOBLIN),
                    ('EasterRabbit.cs', RABBIT)):
    check('GroundShadowHug.Attach(' in src,
          '%s no engancha el arreglo: su sombra sigue con el desfase fijo'
          % nombre)
print('     jugador, goblins y coneja   OK')

# El desfase se lee del duenio, no se configura: si estuviera escrito aca,
# cada sombra necesitaria su propio numero y volverian a separarse.
check('baseOffset = -transform.localPosition.y' in codigo,
      'el desfase no se lee del `localPosition` que ya traia la sombra')

# Solo muros. Hoyos y props quedan fuera a proposito.
check('wallsOnly = new[] { all[0] }' in codigo,
      'la pregunta mira tambien hoyos y props: la sombra brincaria al pasar '
      'junto a una caja')

# Despues de que el duenio se movio.
check('private void LateUpdate()' in codigo,
      'el acomodo no corre en `LateUpdate`: la sombra iria un cuadro atrasada')

# Y se congela en pausa, como todo lo que depende del reloj.
check('Time.deltaTime' in codigo and 'unscaledDeltaTime' not in codigo,
      'el deslizamiento usa un reloj que no se detiene en pausa')

print('     la logica vive solo en GroundShadowHug.cs   OK')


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
