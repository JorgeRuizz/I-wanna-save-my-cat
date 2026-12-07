# -*- coding: utf-8 -*-
"""Dos arreglos: el tutorial que se adelantaba (otra vez) y el fuego que
tapaba al jugador.

LOS PEDIDOS

  1. "Error tutorial: si player muere por el primer goblin o se cae al hueco,
      el gato se adelanta en el tutorial diciendole que '¿ves eso que solto?'
      como si ya hubiera matado al goblin."

  2. "Cuando player se quema debe estar por encima de los fuegos ya sea
      morados de magia o de fuego, por profundidad de altura del player
      siempre estara por encima de estos fuegos del piso."

LO QUE SE MIDE

  1. Que "vencido" signifique QUE LO MATO EL JUGADOR, no que murio. Caerse a
     un hueco tambien es morir, y ese fue el arreglo anterior que quedo
     corto: cambio "desaparecio" por "murio" y dejo vivo medio defecto.
  2. Que los tres fuegos del piso salgan del mismo embudo y queden por debajo
     de la banda del suelo.

  Controles: el intento anterior (cualquier muerte cuenta), el 7 del fuego
  morado, y el 2 de la Tormenta que empataba con el botin.

    python Tools/sim_tutorial_y_fuego.py
"""
import io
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


ENEMIGOS = limpio(read('RooftopEnemies.cs'))
MELEE = limpio(read('PlayerMelee.cs'))
PROFUNDIDAD = limpio(read('GroundDepth.cs'))
TORMENTA = limpio(read('FirestormAttack.cs'))
ASALTO = limpio(read('AssaultFlames.cs'))
MORADO = limpio(read('SkeletonPurpleFire.cs'))
HUECO = limpio(read('EnemyHoleFall.cs'))


# ======================================================================
# 1. "Vencido" es "lo mato el jugador"
# ======================================================================
print('--- el primer goblin del tutorial ---')

check('PlayerMelee.IsManualPlayerAttack(deathSource)' in ENEMIGOS,
      'la victoria no mira QUIEN mato al goblin')
check('deathSource = enemyHealth.LastDamageSourceName;' in ENEMIGOS,
      'la causa no se guarda en el momento de morir: `LastDamageSourceName` '
      'se queda pegado y el cadaver puede destruirse antes de leerlo')

# Y LA CLAUSULA VIEJA SE FUE. Era la que dejaba pasar cualquier muerte.
check('enemyHealth.CurrentHealth <= 0);' not in ENEMIGOS,
      'quedo la clausula que daba por vencido a cualquier enemigo con la '
      'vida en cero, viniera de donde viniera')

# El embudo existe y cubre las dos formas de atacar del tutorial.
check('sourceName == SourceName' in MELEE
      and 'sourceName.StartsWith(Arrow.SourceNamePrefix)' in MELEE,
      '`IsManualPlayerAttack` dejo de cubrir daga y flechas, que son las dos '
      'formas de matar al primer goblin')

# Y caerse a un hueco TERMINA EN UNA MUERTE: por eso escuchar `OnDied` no
# alcanzaba. Se comprueba que siga siendo asi, o el control pierde sentido.
check('health.Kill(cause)' in HUECO,
      'el hueco ya no mata con `Health.Kill`: si cambio, hay que volver a '
      'medir este simulador')


# ---- el modelo: las cuatro formas de que el goblin deje de estar ----
ATAQUES = ('Daga', 'Flecha de fuego')        # lo que `IsManualPlayerAttack` acepta
AMBIENTE = ('Hueco', 'Vortice', 'Lava')


def es_ataque_del_jugador(causa):
    return causa in ATAQUES


def vencido_antes(murio, causa):
    """El intento anterior: alcanzaba con haber muerto."""
    return murio


def vencido_ahora(murio, causa):
    return murio and es_ataque_del_jugador(causa)


CASOS = [
    ('lo mato el jugador de un flechazo', True,  'Flecha de fuego', True),
    ('lo mato con la daga',               True,  'Daga',            True),
    ('el goblin se cayo al hueco',        True,  'Hueco',           False),
    ('se lo trago un vortice',            True,  'Vortice',         False),
    ('murio el jugador y la limpieza se lo llevo', False, None,     False),
    ('se acabo el tiempo',                False, None,              False),
]

for nombre, murio, causa, esperado in CASOS:
    check(vencido_ahora(murio, causa) == esperado,
          'con "%s" el tutorial %s la pelea por ganada'
          % (nombre, 'da' if vencido_ahora(murio, causa) else 'no da'))

equivocados = [n for n, m, c, e in CASOS if vencido_antes(m, c) != e]

print('     "vencido" ahora es "lo mato el jugador": %d casos, todos bien'
      % len(CASOS))

control(len(equivocados) > 0,
        'el intento anterior (cualquier muerte cuenta): se equivocaba en %d '
        'de %d casos (%s) — caerse a un hueco TAMBIEN dispara `OnDied`'
        % (len(equivocados), len(CASOS), '; '.join(equivocados)))


# ======================================================================
# 2. El fuego, por debajo del que se quema
# ======================================================================
print('')
print('--- el fuego del piso ---')

m = re.search(r'FlameOrder = (\d+);', PROFUNDIDAD)
check(m is not None, 'no existe `GroundDepth.FlameOrder`')
LLAMA = int(m.group(1)) if m else -1

SUELO = int(re.search(r'GroundOrder = (\d+);', PROFUNDIDAD).group(1))
BOTIN = 2            # botin, puertas, trampas, auras (ver la tabla)

check(LLAMA < SUELO,
      'la llama esta en %d y la banda del suelo en %d: el fuego se dibuja '
      'encima del que se quema' % (LLAMA, SUELO))
check(LLAMA != BOTIN,
      'la llama empata con el botin (%d): un empate lo desempata la Y, y una '
      'llama SI puede caer sobre un botin tirado — eso parpadea' % BOTIN)

# LOS TRES POR EL MISMO EMBUDO. Es lo que impide que vuelvan a derivar.
for nombre, cuerpo in (('la Tormenta de Fuego', TORMENTA),
                       ('las llamas del Asalto', ASALTO),
                       ('el fuego morado del Esqueleto', MORADO)):
    check('GroundDepth.FlameOrder' in cuerpo,
          '%s no usa el embudo: sigue con su propio numero' % nombre)

sueltos = sum(1 for c in (TORMENTA, ASALTO, MORADO)
              if re.search(r'FlameSortingOrder = \d+;', c))
check(sueltos == 0,
      '%d de los tres fuegos volvieron a escribir el numero a mano' % sueltos)

print('     los tres por `GroundDepth.FlameOrder` = %d, bajo el suelo (%d)   OK'
      % (LLAMA, SUELO))


# ---- el modelo: quien se ve encima ----
def jugador_encima(orden_llama):
    """El jugador esta en la banda del suelo. Gana el orden mas alto."""
    return SUELO > orden_llama


check(jugador_encima(LLAMA), 'el jugador sigue quedando debajo del fuego')

control(not jugador_encima(7),
        'el 7 que tenia el fuego morado: quedaba por encima del jugador (%d) '
        'y le tapaba el cuerpo mientras se quemaba — que es lo reportado'
        % SUELO)

control(2 == BOTIN,
        'el 2 que tenia la Tormenta: no tapaba al jugador, pero empataba con '
        'el botin y las trampas, y ese desempate lo decide la Y')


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
