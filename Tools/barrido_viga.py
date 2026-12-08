# -*- coding: utf-8 -*-
"""Cuanto se puede acelerar la viga de "La cura que cae" sin romperla.

EL PEDIDO

  "Quiero que sea mas rapido el giro de la plataforma y el mundo girando:
   actualmente se siente muy pesado el minijuego."

DE DONDE SALE EL MODELO

  De `sim_plataforma.py`, que ya tiene portado un cuadro de `TickBalance` y
  —lo que mas importa— un jugador decente (`player_input`: elige un angulo y
  sostiene, como un humano con un volante) y la medida de cuantos botiquines
  intercepta. Se importa en vez de volver a escribirlo: un modelo propio
  escrito al apuro mide mal y no se nota.

QUE SE MIDE

  "Pesado" es una queja de RESPUESTA, asi que se mide el tiempo que tarda la
  viga en obedecer:

    1. ACUSE: segundos desde que se aprieta hasta la mitad del angulo maximo.
    2. VUELTA: segundos en volver cerca de la horizontal al soltar.
    3. TRAVESIA: segundos en cruzar el mundo de punta a punta.

  Y LA COTA: la interceptacion que mide `sim_plataforma` no puede empeorar.
  Esa es la unica medida que dice si se puede jugar, y es la que impide que
  "mas rapido" se convierta en "incontrolable".

    python Tools/barrido_viga.py
"""
import io
import math
import os
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)

# `sim_plataforma` imprime su informe al importarse: se calla un momento.
_stdout = sys.stdout
sys.stdout = io.StringIO()
try:
    import sim_plataforma as sim
finally:
    sys.stdout = _stdout

AHORA = {
    'gain': sim.INPUT_GAIN,
    'spring': sim.SPRING,
    'damping': sim.DAMPING,
    'slope': sim.SLOPE,
}

HALF = sim.HALF
DT = sim.DT
MAX_TILT = sim.MAX_TILT


def aplicar(p):
    """Mete los numeros en el modelo. `step` los lee de los globales del
    modulo, asi que se cambian ahi y se devuelven al terminar."""
    sim.SPRING = p['spring']
    sim.DAMPING = p['damping']
    sim.SLOPE = p['slope']


def acuse(p):
    """Segundos hasta la mitad del angulo maximo, apretando desde quieto."""
    aplicar(p)
    x = vx = tilt = tv = 0.0

    for i in range(600):
        x, vx, tilt, tv = sim.step(x, vx, tilt, tv, 1.0, gain=p['gain'])
        if abs(tilt) >= MAX_TILT * 0.5:
            return (i + 1) * DT

    return 10.0


def vuelta(p):
    """Segundos en volver a la horizontal al soltar desde el maximo.

    El umbral son 3 grados y no 1: con el mundo apoyado en una punta, su peso
    (`TiltGain`) sostiene un angulo de equilibrio que no es cero, asi que
    pedir cero seria pedir algo que el juego no hace ni ahora.
    """
    aplicar(p)
    x, vx, tilt, tv = 0.0, 0.0, MAX_TILT, 0.0

    for i in range(900):
        x, vx, tilt, tv = sim.step(x, vx, tilt, tv, 0.0, gain=p['gain'])
        if abs(tilt) <= 3.0:
            return (i + 1) * DT

    return 15.0


def travesia(p):
    """Segundos en cruzar de punta a punta.

    EL SIGNO: apretar +1 BAJA el angulo (`acc = -inp * gain`), y el mundo
    rueda hacia el lado bajo. Con +1 la derecha baja y el mundo va a la
    derecha, asi que se arranca a la izquierda.
    """
    aplicar(p)
    x, vx, tilt, tv = -HALF * 0.9, 0.0, 0.0, 0.0

    for i in range(1800):
        x, vx, tilt, tv = sim.step(x, vx, tilt, tv, 1.0, gain=p['gain'])
        if x >= HALF * 0.9:
            return (i + 1) * DT
        if x < -HALF:
            return 30.0

    return 30.0


def jugable(p):
    """La interceptacion de `sim_plataforma`, con la lluvia lenta y la rapida.
    """
    aplicar(p)

    return (sim.intercept_rate(sim.LENTO, gain=p['gain'], trials=160),
            sim.intercept_rate(sim.RAPIDO, gain=p['gain'], trials=160))


def medir(p):
    return acuse(p), vuelta(p), travesia(p), jugable(p)


def mostrar(nombre, m):
    a, v, t, (lento, rapido) = m
    print('   %-12s acuse %.2f s   vuelta %.2f s   travesia %.2f s   '
          'intercepta %.0f%% / %.0f%%' % (nombre, a, v, t, lento * 100,
                                          rapido * 100))


BASE = medir(AHORA)

print('')
print('COMO ESTA HOY:')
mostrar('ahora', BASE)
print('')

# ======================================================================
# El barrido
# ======================================================================
#
# Cuatro perillas, cada una con su porque:
#
#   gain    la fuerza de la tecla: es lo que ataca el "pesado" de frente.
#   spring  cuanto tira de vuelta a la horizontal.
#   damping el freno del giro: bajarlo acelera, pero de menos oscila.
#   slope   cuanto rueda el mundo por la cuesta — "el mundo girando mas
#           rapido" de la segunda mitad del pedido.
GANANCIAS = [AHORA['gain'], 340.0, 420.0, 520.0]
RESORTES = [AHORA['spring'], 10.0, 13.0]
FRENOS = [AHORA['damping'], 6.0, 5.0]
CUESTAS = [AHORA['slope'], 18.0, 21.0]

candidatas = []
total = 0

for g in GANANCIAS:
    for r in RESORTES:
        for f in FRENOS:
            for c in CUESTAS:
                total += 1
                p = {'gain': g, 'spring': r, 'damping': f, 'slope': c}

                a, v, t, (lento, rapido) = medir(p)

                # LAS COTAS, las dos de `sim_plataforma`: con la lluvia lenta
                # tiene que llegar a casi todos, y con la rapida NO.
                if lento < 0.85 or rapido > 0.80:
                    continue

                # Y que la viga no quede oscilando sola.
                if v > 2.0:
                    continue

                candidatas.append((a + t, a, v, t, lento, rapido, g, r, f, c))

candidatas.sort()

print('LAS OCHO MAS RAPIDAS QUE SIGUEN SIENDO JUGABLES:')
print('   %-7s %-7s %-9s %-9s %-6s %-7s %-8s %s'
      % ('acuse', 'vuelta', 'travesia', 'lento/rap', 'gain', 'spring',
         'damping', 'slope'))

for fila in candidatas[:8]:
    suma, a, v, t, lento, rapido, g, r, f, c = fila
    print('   %-7.2f %-7.2f %-9.2f %-9s %-6.0f %-7.0f %-8.0f %.0f'
          % (a, v, t, '%.0f%%/%.0f%%' % (lento * 100, rapido * 100), g, r, f, c))

print('')
print('pasan las cotas: %d de %d' % (len(candidatas), total))
