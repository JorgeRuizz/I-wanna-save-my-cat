# -*- coding: utf-8 -*-
"""Las dos perillas del lote 5, punto 12. Barridas, no elegidas a ojo.

  J1. Los drops de flecha dan el DOBLE a un tipo que el jugador ya tiene.
      Lo que hay que comprobar no es que el numero sea 2 —eso es copiar la
      constante— sino que el sesgo PRODUZCA lo que se buscaba: que el jugador
      junte suficientes de algo como para que ese algo cambie como pelea, en
      vez de una flecha suelta de cada clase.

  J2. Los escarabajos que desertan de la horda, a la mitad.

Los controles son los valores viejos y tienen que FALLAR.
"""
import io
import os
import random
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def number(source, name, suffix='f'):
    m = re.search(r'%s\s*=\s*([0-9.]+)%s' % (name, suffix), source)
    assert m, name
    return float(m.group(1))


GOBLIN = read('GoblinAI.cs')
SWARM = read('RiftScarabSwarm.cs')

BIAS = number(GOBLIN, 'KnownArrowBias')
DROP = number(GOBLIN, 'arrowDropChance')
MULT = number(GOBLIN, 'specialArrowDropChanceMultiplier')
DESERT = number(SWARM, 'FocusSwarmChance')

BASE = DROP * MULT          # probabilidad por tipo y por goblin
TYPES = 6                   # Fuego, Veneno, Explosiva, Rayo, Hielo, Luz
KILLS = 400                 # una partida larga
SHOTS_PER_KILL = 0.35       # cuantas flechas especiales gasta entre muertes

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


def run_drops(bias, seed):
    """Una partida: mata goblins, junta flechas y las gasta."""
    rng = random.Random(seed)
    quiver = [0] * TYPES
    best_ever = 0

    for _ in range(KILLS):
        for t in range(TYPES):
            chance = BASE * (bias if quiver[t] > 0 else 1.0)
            if rng.random() <= min(1.0, chance):
                quiver[t] += rng.randint(1, 4)

        # Gasta del tipo del que mas tiene, que es lo que haria cualquiera.
        if rng.random() < SHOTS_PER_KILL:
            top = quiver.index(max(quiver))
            if quiver[top] > 0:
                quiver[top] -= 1

        best_ever = max(best_ever, max(quiver))

    return quiver, best_ever


def summarize(bias, label):
    stocks = []
    tops = []
    spread = []

    for seed in range(12):
        quiver, best = run_drops(bias, seed)
        stocks.append(sum(quiver))
        tops.append(best)
        # Cuantos tipos llegaron a ser "usables" (5+ flechas a la vez)
        spread.append(sum(1 for q in quiver if q >= 5))

    avg_top = sum(tops) / float(len(tops))
    avg_total = sum(stocks) / float(len(stocks))
    avg_usable = sum(spread) / float(len(spread))

    print('     %-7s pico del tipo favorito %.0f   total %.0f   '
          'tipos usables a la vez %.1f'
          % (label, avg_top, avg_total, avg_usable))

    return avg_top, avg_usable


print('--- drops de flecha ---')
print('     %.1f%% por tipo y por goblin, sesgo x%.0f para lo que ya tenes'
      % (BASE * 100, BIAS))

new_top, new_usable = summarize(BIAS, 'nuevo')
old_top, old_usable = summarize(1.0, 'viejo')

# El punto del cambio: que se forme un favorito de verdad.
check(new_top > old_top * 1.25,
      'el favorito apenas crece (%.0f contra %.0f): el sesgo no esta '
      'haciendo lo que se pidio' % (new_top, old_top))

# Y que no lo haga a costa de dejarte sin variedad: con seis tipos, quedarse
# con uno solo seria tan malo como el reparto parejo.
check(new_usable >= 2.0,
      'solo %.1f tipos usables: el sesgo dejo al jugador con un solo tipo'
      % new_usable)

control(old_top <= new_top / 1.25,
        'con reparto parejo el favorito se quedaba en %.0f flechas' % old_top)


print('')
print('--- escarabajos desertores ---')
print('     %.0f%% de las oleadas traen desertores' % (DESERT * 100))

OLEADAS = 60     # las que ve un jugador en un piso largo

for label, chance in (('nuevo', DESERT), ('viejo', 0.18)):
    rng = random.Random(5)
    runs = [sum(1 for _ in range(OLEADAS) if rng.random() < chance)
            for _ in range(30)]
    avg = sum(runs) / float(len(runs))
    print('     %-6s %.1f oleadas con desertores de %d' % (label, avg, OLEADAS))

    if label == 'nuevo':
        nuevo_avg = avg
    else:
        viejo_avg = avg

check(abs(DESERT - 0.09) < 0.001,
      'la probabilidad quedo en %.3f y se pidio la mitad de 0.18' % DESERT)

# Tiene que seguir pasando: a la mitad, no apagado.
check(nuevo_avg >= 3.0,
      'con %.1f oleadas por piso el ataque casi no se ve: se pidio la mitad, '
      'no quitarlo' % nuevo_avg)

control(viejo_avg > nuevo_avg * 1.6,
        'antes salia %.1f veces por piso, casi el doble' % viejo_avg)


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
