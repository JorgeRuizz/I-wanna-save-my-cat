# -*- coding: utf-8 -*-
"""La coneja guia: que de verdad lleve a algo y que no se pierda de vista.

El Gato promete en el tutorial que seguirla es buena idea porque "va a donde
hay algo que vale la pena". Esto mide si eso pasa, y las dos formas en que
podria no pasar:

  1. QUE NO GUIE. Si se queda orbitando al jugador, el jugador le hace caso
     una vez, no llega a nada, y nunca mas la mira.
  2. QUE SE ESCAPE. Si se planta al lado de la jaula, se sale de la pantalla
     y la unica lectura posible es que se fue. Una acompaniante que
     desaparece no acompania.

====================== LA MEDIDA DEL "GUIA" ES EL SESGO, NO EL MAXIMO ======================

El primer intento media lo MAS que la coneja se adelantaba hacia la jaula, y
daba 2.9 u en las tres versiones — incluida la que orbita al jugador y no
guia nada. Obvio en retrospectiva: una orbita de hasta 3 u en direccion al
azar, repetida doscientas veces, en algun momento cae apuntando a la jaula.
El maximo de un proceso aleatorio no dice nada de su tendencia.

Lo que se mide es el PROMEDIO de cuanto se corre hacia la jaula. Orbitando al
jugador da cero (las direcciones se cancelan); guiando da el adelanto. Eso si
distingue.

Los dos controles tienen que fallar: el comportamiento anterior (orbitar
siempre al jugador) no sesga nada, y el primer intento de este arreglo
(anclar directo en la jaula, sin tope de pantalla) se escapa del cuadro.
"""
import io
import math
import os
import random
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def number(source, name, suffix='f'):
    """Lee la constante del C# en vez de repetirla aca: si alguien la cambia
    alla, este simulador mide el valor nuevo y no uno inventado."""
    m = re.search(r'%s\s*=\s*([0-9.]+)%s' % (name, suffix), source)
    assert m, name
    return float(m.group(1))


RAB = read('EasterRabbit.cs')
GUIDE_RANGE = number(RAB, 'GuideRange')
HOP_DURATION = number(RAB, 'HopDuration')
MIN_PAUSE = number(RAB, 'MinHopPause')
MAX_PAUSE = number(RAB, 'MaxHopPause')
HALF_WIDTH = number(RAB, 'ViewHalfWidth')
HALF_HEIGHT = number(RAB, 'ViewHalfHeight')
MARGIN = number(RAB, 'ViewMargin')
ORBIT_MAX = number(RAB, 'OrbitCells', suffix=';')
ORBIT_MIN = 1.0

LEAD_X = HALF_WIDTH - ORBIT_MAX - MARGIN
LEAD_Y = HALF_HEIGHT - ORBIT_MAX - MARGIN

PLAYER_SPEED = number(read('PlayerController.cs'), 'moveSpeed')

# Dentro del alcance de la guia (si no, ninguna version hace nada) y fuera
# del adelanto permitido (si no, el tope de pantalla no se pone a prueba).
CAGE = (8.0, 1.0)

SEEDS = (3, 7, 11, 19, 23)


def anchor_for(mode, player):
    """El ancla alrededor de la que orbita, segun la version."""
    if mode == 'orbita':                      # control: como estaba antes
        return player

    distance = math.hypot(CAGE[0] - player[0], CAGE[1] - player[1])
    if distance > GUIDE_RANGE:
        return player

    if mode == 'pegada':                      # control: primer intento
        return CAGE

    lead_x = CAGE[0] - player[0]
    lead_y = CAGE[1] - player[1]

    return (player[0] + max(-LEAD_X, min(LEAD_X, lead_x)),
            player[1] + max(-LEAD_Y, min(LEAD_Y, lead_y)))


def simulate(mode, follows, seed, seconds=45.0):
    rng = random.Random(seed)

    player = [0.0, 0.0]
    rabbit = [0.9, -0.35]

    offscreen = 0.0
    bias_sum = 0.0
    bias_time = 0.0
    reached = None

    t = 0.0
    while t < seconds:
        anchor = anchor_for(mode, tuple(player))

        angle = rng.uniform(0, 2 * math.pi)
        radius = rng.uniform(ORBIT_MIN, ORBIT_MAX)
        target = (anchor[0] + math.cos(angle) * radius,
                  anchor[1] + math.sin(angle) * radius)

        steps = max(1, int(math.hypot(target[0] - rabbit[0],
                                      target[1] - rabbit[1])))
        for i in range(steps):
            k = (i + 1.0) / steps
            rabbit = [rabbit[0] + (target[0] - rabbit[0]) * k,
                      rabbit[1] + (target[1] - rabbit[1]) * k]

            dt = HOP_DURATION + rng.uniform(MIN_PAUSE, MAX_PAUSE)
            t += dt

            # ---- el jugador le hace caso ----
            if follows:
                dx = rabbit[0] - player[0]
                dy = rabbit[1] - player[1]
                gap = math.hypot(dx, dy)

                if gap > 1.2:
                    step = min(PLAYER_SPEED * dt, gap - 1.2)
                    player[0] += dx / gap * step
                    player[1] += dy / gap * step

            dx = rabbit[0] - player[0]
            dy = rabbit[1] - player[1]

            # ---- se sale del cuadro? la camara sigue al jugador ----
            if abs(dx) > HALF_WIDTH or abs(dy) > HALF_HEIGHT:
                offscreen += dt

            toward_x = CAGE[0] - player[0]
            toward_y = CAGE[1] - player[1]
            length = math.hypot(toward_x, toward_y)

            # ---- cuanto se corre HACIA la jaula, promediado en el tiempo ----
            if length > 0.01:
                bias_sum += (dx * toward_x + dy * toward_y) / length * dt
                bias_time += dt

            if reached is None and length < 1.5:
                reached = t

    bias = bias_sum / bias_time if bias_time > 0 else 0.0
    return offscreen, bias, reached


def average(mode, follows):
    off = bias = 0.0
    arrivals = []

    for seed in SEEDS:
        o, b, r = simulate(mode, follows, seed)
        off += o
        bias += b
        arrivals.append(r)

    return off / len(SEEDS), bias / len(SEEDS), arrivals


def run(mode, label):
    bad = []

    # ---- jugador quieto: se nota que invita? se queda a la vista? ----
    offscreen, bias, _ = average(mode, follows=False)
    print('     %-7s quieto:      se corre %+.1f u hacia la jaula,'
          ' %.1f s fuera de pantalla' % (label, bias, offscreen))

    # Media celda de sesgo es el minimo para que el ojo lo lea como "se fue
    # para alla" y no como que deambula.
    if bias < 0.5:
        bad.append('%s: no invita a nada (sesgo %+.1f u)' % (label, bias))
    if offscreen > 0.0:
        bad.append('%s: se sale de la pantalla %.1f s' % (label, offscreen))

    # ---- jugador que la sigue: llega? ----
    offscreen, _, arrivals = average(mode, follows=True)
    missed = arrivals.count(None)
    times = [a for a in arrivals if a is not None]
    when = ('%.0f s' % (sum(times) / len(times))) if times else 'nunca'

    print('     %-7s siguiendola: llega a la jaula en %s (%d de %d partidas),'
          ' %.1f s fuera de pantalla'
          % (label, when, len(times), len(arrivals), offscreen))

    if missed:
        bad.append('%s: siguiendola no llega a la jaula en %d de %d partidas'
                   % (label, missed, len(arrivals)))
    if offscreen > 0.0:
        bad.append('%s: se sale de la pantalla %.1f s siguiendola'
                   % (label, offscreen))

    return bad


def source_checks():
    bad = []

    if 'TrappedCat.CagedCats' not in RAB:
        bad.append('los gatitos enjaulados no son destino')
    if 'FindAvailableEggs()' not in RAB:
        bad.append('los huevos secretos no son destino')
    if 'Mathf.Clamp(lead.x' not in RAB:
        bad.append('el adelanto no esta topeado al cuadro')

    # El radio de orbita no puede estar escrito dos veces: la cuenta del
    # borde y la llamada que elige la celda tienen que mover el mismo numero.
    if '1, OrbitCells, true' not in RAB:
        bad.append('la orbita de la guia no usa OrbitCells')

    if GUIDE_RANGE < HALF_WIDTH:
        bad.append('el alcance (%.1f) es menor que media pantalla (%.1f)'
                   % (GUIDE_RANGE, HALF_WIDTH))

    return bad


print('--- la coneja guia ---')
print('     pantalla +-%.1f x +-%.1f u   alcance %.1f u   adelanto %.1f x %.1f u'
      % (HALF_WIDTH, HALF_HEIGHT, GUIDE_RANGE, LEAD_X, LEAD_Y))
print('     jaula a %.1f u, %d partidas por escenario'
      % (math.hypot(CAGE[0], CAGE[1]), len(SEEDS)))

problems = source_checks() + run('guia', 'guia')

for p in problems:
    print('  FALLA: %s' % p)
if not problems:
    print('  OK: se adelanta hasta el borde, espera ahi, y lleva al jugador')
    print('      hasta la jaula sin salirse nunca de cuadro')

print('--- CONTROLES, los dos TIENEN que fallar ---')
control_orbit = run('orbita', 'orbita')
control_glued = run('pegada', 'pegada')

for p in control_orbit + control_glued:
    print('  falla esperada: %s' % p)

print('')
if not problems and control_orbit and control_glued:
    print('RESULTADO: OK (el nuevo pasa, los dos controles fallan)')
else:
    print('RESULTADO: MAL')
