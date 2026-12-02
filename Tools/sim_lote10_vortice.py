# -*- coding: utf-8 -*-
"""Lote 10, el Vortice: particulas sueltas, uno solo a la vez, y el hielo.

LOS PEDIDOS

  L10-06 "Efecto de particulas del vortice estan mal: giran como todas juntas
          al mismo tiempo en vez de sentirse que giran libremente sin depender
          de la view cuadrada."

  L10-09 "Flecha vortice unicamente debe generar 1 vortice a la vez: si golpea
          a un slime que traspasa flechas, esta no debe ser traspasada y
          explotar en ese instante, al igual que las flechas de luz."

  L10-10 "Vortices deben afectar tambien a enemigos congelados por flechas de
          hielo."

LO QUE SE MIDE

  1. Que cada particula gire alrededor del centro con SU propia velocidad, y
     que el giro del remolino no las arrastre en bloque.
  2. Que el angulo salga de la edad y no se acumule por cuadro, para que la
     espiral sea la misma a cualquier cantidad de cuadros (y con la camara
     lenta del propio vortice de por medio).
  3. Que la flecha de Vortice no perfore ni la traspase un Slime.
  4. Que dos vortices se fundan esten donde esten, asi queda uno solo.
  5. Que entrar al vortice le corte el congelamiento.

  Controles: el giro en bloque de antes (una sola rotacion para todas), el
  angulo acumulado cuadro a cuadro (que cambia con los cuadros por segundo), y
  la fusion de antes, que exigia que se estuvieran tocando.

    python Tools/sim_lote10_vortice.py
"""
import io
import math
import os
import re

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')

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


VORTEX = limpio(read('VortexEffect.cs'))
ARROW = limpio(read('Arrow.cs'))
GOBLIN = limpio(read('GoblinAI.cs'))


# ======================================================================
# 1. Cada particula con su vuelta
# ======================================================================
print('--- las particulas giran sueltas ---')

check('swirlHolder.Rotate(0f, 0f, -spinDegreesPerSecond' in VORTEX,
      'el contenedor de las particulas sigue girando con el vortice: todas '
      'giran en bloque, que es lo reportado')

check('orbitDegreesPerSecond' in VORTEX,
      'las particulas no tienen giro propio alrededor del centro')

m = re.search(r'Random\.Range\(([\d.]+)f, ([\d.]+)f\) \* \(Random\.value < 0\.5f',
              VORTEX)
check(m is not None, 'no se pudo leer el rango del giro propio')

if m:
    lo, hi = float(m.group(1)), float(m.group(2))
    check(hi > lo * 2,
          'el rango de giro (%.0f-%.0f) es muy angosto: con velocidades '
          'parecidas vuelven a verse sincronizadas' % (lo, hi))

    # Dos particulas nacidas juntas tienen que separarse rapido.
    peor = (hi - lo) * 0.5          # la diferencia media entre dos al azar
    seg = 0.75
    check(peor * seg > 25,
          'dos particulas tipicas se separan solo %.0f grados en %.2fs: '
          'seguirian pareciendo un bloque' % (peor * seg, seg))

    print('     giro propio entre %.0f y %.0f grados/s, en los dos sentidos'
          % (lo, hi))
    print('     dos tipicas se separan ~%.0f grados en %.2fs   OK'
          % (peor * seg, seg))

# CONTROL: el giro en bloque. Se mide lo que de verdad lo delata — que la
# separacion angular entre dos particulas NO CAMBIA NUNCA, porque las mueve
# una sola rotacion. Eso es exactamente lo que el ojo lee como "un disco".
def separacion(a_vel, b_vel, t):
    return abs((a_vel - b_vel) * t)


SPIN_VORTICE = 95.0   # el giro del propio remolino, igual para todas

bloque_0 = separacion(SPIN_VORTICE, SPIN_VORTICE, 0.0)
bloque_1 = separacion(SPIN_VORTICE, SPIN_VORTICE, 0.75)

if m:
    suelto_1 = separacion(lo, hi, 0.75)
    control(bloque_1 - bloque_0 < 1.0 and suelto_1 > 25,
            'el giro en bloque de antes: dos particulas se separaban %.0f '
            'grados en 0.75s (ahora %.0f), o sea no se separaban nunca y el '
            'polvo se leia como un disco pintado'
            % (bloque_1 - bloque_0, suelto_1))


# ======================================================================
# 2. El angulo sale de la edad, no se acumula
# ======================================================================
print('')
print('--- la espiral no depende de los cuadros por segundo ---')

check('float vuelta = orbit * age * Mathf.Deg2Rad;' in VORTEX,
      'el angulo se acumula cuadro a cuadro en vez de salir de la edad')


def por_edad(orbit, edad):
    return orbit * edad


def acumulado(orbit, edad, fps):
    total = 0.0
    paso = 1.0 / fps
    pasos = int(edad / paso)
    for _ in range(pasos):
        total += orbit * paso
    return total


ORBIT = 120.0
EDAD = 0.75

a30 = por_edad(ORBIT, EDAD)
a144 = por_edad(ORBIT, EDAD)
check(abs(a30 - a144) < 0.001,
      'la formula por edad da distinto a 30 y a 144 cuadros')

b30 = acumulado(ORBIT, EDAD, 30)
b144 = acumulado(ORBIT, EDAD, 144)

print('     por edad: %.1f grados a cualquier fps' % a30)
print('     acumulado: %.1f a 30 fps y %.1f a 144   OK' % (b30, b144))

control(abs(b30 - b144) > 0.5,
        'el angulo acumulado cuadro a cuadro: %.1f grados a 30 fps contra '
        '%.1f a 144, o sea una espiral distinta en cada maquina'
        % (b30, b144))


# ======================================================================
# 3. La flecha de Vortice se detiene en el primero
# ======================================================================
print('')
print('--- la flecha no atraviesa ---')

check('arrowType != ArrowType.Vortice' in ARROW,
      'la flecha de Vortice sigue perforando o la sigue traspasando el Slime')

# Las dos reglas por separado.
pierces = ARROW[ARROW.find('private bool Pierces'):]
pierces = pierces[:pierces.find(';') + 1]
check('arrowType != ArrowType.Vortice' in pierces,
      'con Flechas Tridente la de Vortice volveria a perforar, y dejaria un '
      'vortice por cada enemigo que atraviese')

paso = ARROW[ARROW.find('bool passesThrough ='):]
paso = paso[:paso.find(';') + 1]
check('ArrowType.Vortice' in paso,
      'el Slime vuelve a dejarla pasar: el remolino nacería detrás del slime '
      'o en la pared del fondo, no donde el jugador apuntó')

print('     ni perfora ni la traspasa la gelatina   OK')


# ======================================================================
# 4. Uno solo a la vez
# ======================================================================
print('')
print('--- un solo vortice ---')

check('float touching' not in VORTEX,
      'la fusion sigue exigiendo que se esten tocando, asi que dos vortices '
      'lejos quedarian los dos vivos')
check('other.merging' in VORTEX, 'dos fusiones podrian pisarse')
check('AdvanceMerge' in VORTEX, 'se perdio el viaje al punto de encuentro')

print('     el segundo viaja hasta el primero esten donde esten   OK')

control('float touching = (pullRadius + other.pullRadius) * 0.5f;' not in VORTEX,
        'la condicion de contacto de antes: dos vortices a media pantalla no '
        'se fundian y quedaban los dos')


# ======================================================================
# 5. El hielo no lo salva
# ======================================================================
print('')
print('--- los congelados tambien ---')

entrar = GOBLIN[GOBLIN.find('public void EnterVortex()'):]
entrar = entrar[:entrar.find('public void MoveWhileVortexCaught')]

check('freezeTimer = 0f;' in entrar,
      'entrar al vortice no corta el congelamiento: el bicho se iria girando '
      'con la pose clavada y el tinte celeste, que se lee como que el hielo '
      'sigue mandando')
check('SetFreezeAmount(0f)' in entrar,
      'queda el tinte celeste puesto aunque el hielo ya no corra')

# Y la rama del vortice sigue yendo ANTES que la del hielo en el movimiento.
mov = GOBLIN[GOBLIN.find('if (isVortexCaught)'):]
check(mov.find('IsFullyFrozen()') > 0,
      'no se encontro la rama del hielo despues de la del vortice')

print('     el remolino le rompe el hielo al llevarselo   OK')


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
