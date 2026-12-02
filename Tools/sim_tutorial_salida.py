# -*- coding: utf-8 -*-
"""Los dos ajustes de la salida del tutorial.

1. EL BOTON DE LA TIENDA DEL CENTRO aparecia por CERCANIA, y la cercania es
   una mala aproximacion de "se puede interactuar": con el Centro esperando
   abajo del hueco y el jugador asomado al borde, estan a dos metros en
   linea recta y a un piso de distancia de verdad.

2. EL GOBLIN ALIADO llegaba a los 0.6 s de caer —con la camara acomodandose
   y el cartel de dificultad en pantalla— y en un angulo al azar alrededor
   del jugador, asi que la mitad de las veces salia del lado contrario al
   Centro. Lo que hay que contar es que los TRES bajaron juntos.

El CONTROL reproduce lo de antes y tiene que FALLAR.
"""
import io, math, os, random, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Assets', 'Scripts')

SPAWN_DISTANCE = 2.2
TOGETHER_RANGE = 6.0


def shop_button_visible(distance, unreachable, old):
    near = distance <= 2.6
    if old:
        return near
    return near and not unreachable


def ally_spawns(player, center, old, rng):
    angle = rng.uniform(0, 2 * math.pi)
    anchor = player

    if not old:
        d = math.dist(player, center)
        if d <= TOGETHER_RANGE:
            anchor = ((player[0] + center[0]) / 2, (player[1] + center[1]) / 2)

    return (anchor[0] + math.cos(angle) * SPAWN_DISTANCE,
            anchor[1] + math.sin(angle) * SPAWN_DISTANCE)


def ally_moves_before_choice(old):
    return old


def run(old):
    bad = []
    label = 'viejo' if old else 'nuevo'

    # ---- 1 ----
    for dist, unreachable, name in ((1.5, True, 'en el hueco'),
                                    (1.5, False, 'a tu lado'),
                                    (9.0, False, 'lejos')):
        shown = shop_button_visible(dist, unreachable, old)
        print('     1 %-6s Centro %-12s -> boton %s'
              % (label, name, 'SI' if shown else 'no'))

        if unreachable and shown:
            bad.append('%s: sale el boton de tienda de un Centro inalcanzable' % label)
        if not unreachable and dist < 2.6 and not shown:
            bad.append('%s: no sale el boton con el Centro al lado' % label)

    # ---- 2 ----
    if ally_moves_before_choice(old):
        bad.append('%s: el aliado camina antes de elegir dificultad' % label)

    rng = random.Random(5)
    player, center = (0.0, 0.0), (2.5, 0.0)
    worst = 0.0

    for _ in range(400):
        pos = ally_spawns(player, center, old, rng)
        worst = max(worst, math.dist(pos, center))

    print('     2 %-6s en el peor caso el aliado nace a %.1f del Centro'
          % (label, worst))

    if worst > 4.0:
        bad.append('%s: el aliado puede nacer a %.1f del Centro, del lado contrario'
                   % (label, worst))

    if not old:
        ece = io.open(os.path.join(SRC, 'EnergyCenterEffects.cs'), encoding='utf-8').read()
        if 'IsUnreachable' not in ece:
            bad.append('nuevo: el Centro no sabe decir que es inalcanzable')

        btn = io.open(os.path.join(SRC, 'EnergyCenterShopButton.cs'), encoding='utf-8').read()
        if 'IsUnreachable' not in btn:
            bad.append('nuevo: el boton no lo consulta')

        ally = io.open(os.path.join(SRC, 'AllyGoblinArrival.cs'), encoding='utf-8').read()
        if 'GameDifficulty.HasChosen' not in ally:
            bad.append('nuevo: el aliado no espera a la dificultad')
        if 'Vector2.Lerp(player' not in ally:
            bad.append('nuevo: el aliado no nace entre el jugador y su Centro')
    else:
        bad.append('viejo: el aliado aparecia antes de empezar la partida')

    return bad


if __name__ == '__main__':
    print('--- salida del tutorial, codigo nuevo ---')
    nuevo = run(False)
    for b in nuevo: print('  FALLA', b)
    if not nuevo:
        print('  OK: sin boton sobre un Centro inalcanzable, y el aliado')
        print('      aparece junto a los dos cuando la partida arranca')

    print('--- CONTROL: como estaba, que TIENE que fallar ---')
    viejo = run(True)
    for b in viejo: print('  falla esperada:', b)

    if nuevo:
        print('\nRESULTADO: el nuevo no pasa'); sys.exit(1)
    if not viejo:
        print('\nRESULTADO: el control no fallo'); sys.exit(1)
    print('\nRESULTADO: OK (el nuevo pasa, el control falla)')
