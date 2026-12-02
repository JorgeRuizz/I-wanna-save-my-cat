# -*- coding: utf-8 -*-
"""E3: calibra "La cura que cae".

LO QUE SE PIDIO. Cada picadura de serpiente sube la intensidad del veneno
PARA SIEMPRE en esa partida, y hay un punto de no retorno por dificultad:
con Facil a las 7 picaduras todavia se puede ganar jugando bien, Normal a
las 5, Dificil a las 3. Pasado ese numero, ni agarrando TODOS los botiquines
alcanza para compensar el veneno hasta el final del reloj.

COMO SE CALIBRA. Es un cruce de dos tasas:

  curacion maxima = (botiquines por segundo) x KitHeal
  veneno          = (PoisonBite x (1 + stacks x growth)) / PoisonEvery

Se busca el `growth` que hace que esas dos se crucen EXACTAMENTE en N
picaduras. No se elige a ojo: se barre.

Las dos tasas se miden sobre la partida entera, no en un instante, porque
los botiquines caen cada vez mas seguido y las serpientes cada vez son mas
(`SpawnInterval` y la rampa del sorteo), asi que el equilibrio del principio
no es el del final — y lo que importa es si LLEGA al final del reloj.
"""
import io, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Assets', 'Scripts')

DT = 0.05

KIT_HEAL = 7
POISON_BITE = 5
POISON_EVERY = 1.6
MAX_HEALTH = 100

# Lo que ya estaba en el C#.
SPAWN_START = {'facil': 1.3, 'normal': 1.0, 'dificil': 0.75}
SURVIVAL = {'facil': 42.5, 'normal': 62.5, 'dificil': 92.5}   # medio del rango
SNAKE_SHARE = (0.08, 0.33)

TARGET_BITES = {'facil': 7, 'normal': 5, 'dificil': 3}


def spawn_interval(diff, elapsed, target):
    ramp = min(1.0, elapsed / max(1.0, target))
    start = SPAWN_START[diff]
    return start + (start * 0.35 - start) * ramp


def snake_chance(elapsed, target):
    ramp = min(1.0, elapsed / max(1.0, target))
    return SNAKE_SHARE[0] + (SNAKE_SHARE[1] - SNAKE_SHARE[0]) * ramp


def play(diff, growth, forced_bites, perfect=True):
    """Una partida con juego PERFECTO: agarra todo botiquin que cae.

    `forced_bites` son las picaduras que ya se comio (el jugador no las
    esquivo). Devuelve True si sobrevive hasta el final del reloj.
    """
    target = SURVIVAL[diff]
    health = float(MAX_HEALTH)
    stacks = forced_bites
    elapsed = 0.0
    spawn_timer = spawn_interval(diff, 0.0, target)
    poison_timer = POISON_EVERY

    while elapsed < target:
        elapsed += DT

        # ---- caen cosas ----
        spawn_timer -= DT
        if spawn_timer <= 0.0:
            spawn_timer = spawn_interval(diff, elapsed, target)
            # Juego perfecto: esquiva toda serpiente y agarra todo botiquin.
            # Las picaduras forzadas ya estan contadas en `stacks`.
            if snake_chance(elapsed, target) < 1.0 and perfect:
                health = min(MAX_HEALTH, health + KIT_HEAL)

        # ---- el veneno muerde ----
        poison_timer -= DT
        if poison_timer <= 0.0:
            poison_timer = POISON_EVERY
            health -= POISON_BITE * (1.0 + stacks * growth)

        if health <= 0.0:
            return False

    return True


def break_even(diff, growth):
    """La primera cantidad de picaduras con la que YA NO se puede ganar."""
    for bites in range(0, 30):
        if not play(diff, growth, bites):
            return bites
    return 99


def calibrate(diff):
    """Barre `growth` y devuelve el que pone el corte en el numero pedido."""
    want = TARGET_BITES[diff]
    best = None

    g = 0.02
    while g <= 2.0:
        if break_even(diff, g) == want:
            if best is None:
                best = g
        g += 0.01

    return best


# ======================================================================

def source_checks(growths):
    bad = []
    p = os.path.join(SRC, 'MedkitRushMiniGame.cs')
    s = io.open(p, encoding='utf-8').read()

    if 'poisonStacks' not in s:
        bad.append('la picadura no sube la intensidad del veneno')
    if 'PoisonGrowth' not in s:
        bad.append('no existe el crecimiento del veneno por dificultad')

    for diff, g in growths.items():
        if g is None:
            continue
        if ('%.2f' % g) not in s:
            bad.append('el C# no tiene el crecimiento calibrado de %s (%.2f)'
                       % (diff, g))

    return bad


if __name__ == '__main__':
    print('--- calibrando el crecimiento del veneno ---')

    growths = {}
    for diff in ('facil', 'normal', 'dificil'):
        g = calibrate(diff)
        growths[diff] = g
        if g is None:
            print('  %-8s NO se encontro un crecimiento que corte en %d'
                  % (diff, TARGET_BITES[diff]))
        else:
            print('  %-8s growth %.2f -> aguanta %d picaduras, muere con %d'
                  % (diff, g, TARGET_BITES[diff] - 1, TARGET_BITES[diff]))

    print('--- comprobando el C# ---')
    bad = source_checks(growths)
    for b in bad: print('  FALLA', b)

    print('--- CONTROL: sin crecimiento (como estaba) ---')
    flat = {d: break_even(d, 0.0) for d in ('facil', 'normal', 'dificil')}
    for d, n in flat.items():
        print('  %-8s corte en %s picaduras' % (d, 'nunca' if n == 99 else n))

    control_failed = any(n != TARGET_BITES[d] for d, n in flat.items())

    if any(g is None for g in growths.values()) or bad:
        print('\nRESULTADO: el nuevo no pasa'); sys.exit(1)
    if not control_failed:
        print('\nRESULTADO: el control no fallo, las pruebas no miden nada')
        sys.exit(1)
    print('\nRESULTADO: OK (el nuevo pasa, el control falla)')
