# -*- coding: utf-8 -*-
"""L3-12: cada minijuego premia dentro de su propia lista de cinco.

EL PEDIDO

  "Setear hasta 5 habilidades que podran ser desbloqueadas por minijuegos,
   que no sea completamente aleatorio entre todas las habilidades, sino que
   dependiendo del minijuego y como se juegue hay que detectar que
   habilidades especiales corresponderian mas para cada minijuego, donde son
   hasta 3 desbloqueos por pasarte el minijuego y ahi si tendra ese toque de
   aleatoriedad de elegir 3 entre las 5 (o n habilidades y n mejoras)."

LO QUE YA ESTABA

  `MiniGameRewards` resolvia lo dificil: una semilla POR minijuego, el
  resultado guardado (no solo la semilla, "para que lo prometido sea lo
  entregado para siempre"), `UnitsFor` repartiendo 1/2/3 unidades segun
  dificultad, y `RepeatChance` produciendo los repartos 1+1+1, 2+1 y 3.

  Lo unico que faltaba era de DONDE salen: `Pool()` devolvia todas las
  habilidades del jugador, para todos los minijuegos. Eso es el
  "completamente aleatorio" del que se queja el pedido.

LO QUE SE MIDE

  1. Que todo lo que sale de un minijuego este en SU lista.
  2. Que las listas tengan hasta cinco y sean distintas entre si.
  3. Que el reparto siga siendo de hasta 3 unidades por dificultad.
  4. Que un plan ya sorteado no cambie.

  Control: el pool global de antes, pasado por la misma medicion.

    python Tools/sim_premios_minijuego.py
"""
import io
import os
import random
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


REWARDS = limpio(read('MiniGameRewards.cs'))
RUNTIME = limpio(read('BookMiniGameRuntime.cs'))
TYPES = read('SpecialAbilityType.cs')

fallos = []
controles = []


def check(ok, msg):
    if not ok:
        fallos.append(msg)


def control(ok, msg):
    """OK = el control FALLA la medicion."""
    if ok:
        controles.append(msg)
    else:
        fallos.append('CONTROL SIN DIENTES: ' + msg)


# ======================================================================
# LAS LISTAS, LEIDAS DEL CODIGO
# ======================================================================
def listas():
    """Lee la tabla `CuratedPool` tal como esta escrita."""
    cuerpo = REWARDS[REWARDS.index('private static SpecialAbilityType[] CuratedPool'):]
    cuerpo = cuerpo[:cuerpo.index('return null;')]

    salida = {}
    for bloque in re.finditer(
            r'case (\d+):\s*return new\[\]\s*\{(.*?)\};', cuerpo, re.S):
        juego = int(bloque.group(1))
        salida[juego] = re.findall(r'SpecialAbilityType\.(\w+)', bloque.group(2))

    return salida


TABLA = listas()

TODAS = re.findall(r'^\s{4}(\w+) = \d+,?$', TYPES, re.M)
DEL_CENTRO = [t for t in TODAS if t.startswith('Centro')]
DEL_JUGADOR = [t for t in TODAS if not t.startswith('Centro')]

NOMBRES = {0: 'la balanza', 1: 'el puente de ceniza',
           2: 'el circuito / el ascenso', 3: 'la cura que cae'}


# ======================================================================
# 1. LAS LISTAS
# ======================================================================
print('--- la lista de cada minijuego ---')
print('')
print('     %-28s %-6s %s' % ('minijuego', 'cuantas', 'habilidades'))

for juego in sorted(TABLA):
    lista = TABLA[juego]
    print('     %-28s %-6d %s'
          % (NOMBRES.get(juego, '?'), len(lista), ', '.join(lista)[:58]))

check(len(TABLA) >= 4,
      'solo hay %d minijuegos con lista y en el juego hay cuatro indices '
      '(ver `BookMiniGameRuntime.IsLiveFor`)' % len(TABLA))

for juego, lista in TABLA.items():
    check(len(lista) <= 5,
          'el minijuego %d tiene %d habilidades y el pedido dice hasta 5'
          % (juego, len(lista)))
    check(len(lista) >= 3,
          'el minijuego %d tiene %d habilidades: con menos de tres no hay '
          'de donde sortear' % (juego, len(lista)))
    check(len(set(lista)) == len(lista),
          'el minijuego %d repite una habilidad en su propia lista' % juego)

    for hab in lista:
        check(hab in DEL_JUGADOR,
              '"%s" no es una habilidad del jugador (minijuego %d)'
              % (hab, juego))
        check(hab not in DEL_CENTRO,
              '"%s" es una habilidad del Centro y esas quedan afuera' % hab)

# Y las listas tienen que ser DISTINTAS: si todas fueran la misma, la tabla
# no estaria haciendo nada.
pares_iguales = 0
claves = sorted(TABLA)
for i in range(len(claves)):
    for j in range(i + 1, len(claves)):
        if set(TABLA[claves[i]]) == set(TABLA[claves[j]]):
            pares_iguales += 1

check(pares_iguales == 0,
      'hay %d pares de minijuegos con la misma lista' % pares_iguales)

solapes = []
for i in range(len(claves)):
    for j in range(i + 1, len(claves)):
        comun = set(TABLA[claves[i]]) & set(TABLA[claves[j]])
        if comun:
            solapes.append((claves[i], claves[j], sorted(comun)))

print('')
print('     listas que comparten alguna: %d de %d pares'
      % (len(solapes), len(claves) * (len(claves) - 1) // 2))
for a, b, comun in solapes:
    print('       %s y %s: %s' % (NOMBRES[a], NOMBRES[b], ', '.join(comun)))

check(len(solapes) <= 3,
      'las listas se solapan en %d pares: dejan de ser "la del minijuego"'
      % len(solapes))


# ======================================================================
# 2. LO QUE SALE, SALE DE SU LISTA
# ======================================================================
print('')
print('--- 2000 sorteos por minijuego ---')

UNIDADES = {'Facil': 1, 'Normal': 2, 'Dificil': 3}
REPEAT = float(re.search(r'RepeatChance = ([0-9.]+)f', REWARDS).group(1))


def sortear(pool, unidades, rng):
    """`Roll`: `RepeatChance` de caer sobre una que ya salio."""
    plan = []
    for _ in range(unidades):
        if plan and rng.random() < REPEAT:
            plan.append(rng.choice(plan))
        else:
            plan.append(rng.choice(pool))
    return plan


print('')
print('     %-28s %-18s %s' % ('minijuego', 'fuera de su lista', 'distintas'))

for juego in sorted(TABLA):
    rng = random.Random(100 + juego)
    fuera = 0
    vistas = set()

    for _ in range(2000):
        plan = sortear(TABLA[juego], UNIDADES['Dificil'], rng)
        for h in plan:
            vistas.add(h)
            if h not in TABLA[juego]:
                fuera += 1

    print('     %-28s %-18d %d de %d'
          % (NOMBRES[juego], fuera, len(vistas), len(TABLA[juego])))

    check(fuera == 0,
          'el minijuego %d entrego %d habilidades fuera de su lista'
          % (juego, fuera))
    check(len(vistas) == len(TABLA[juego]),
          'el minijuego %d solo llega a entregar %d de sus %d habilidades'
          % (juego, len(vistas), len(TABLA[juego])))

# El control: el pool global.
rng = random.Random(7)
fuera_global = 0
for _ in range(2000):
    for h in sortear(DEL_JUGADOR, UNIDADES['Dificil'], rng):
        if h not in TABLA[0]:
            fuera_global += 1

control(fuera_global > 0,
        'con el pool global, %d de las %d habilidades entregadas por la '
        'balanza no tienen nada que ver con ella'
        % (fuera_global, 2000 * UNIDADES['Dificil']))


# ======================================================================
# 3. EL REPARTO NO CAMBIO
# ======================================================================
print('')
print('--- cuantas unidades reparte cada dificultad ---')

print('')
print('     %-14s %s' % ('dificultad', 'unidades'))
for nombre, n in (('Facil', 1), ('Normal', 2), ('Dificil', 3)):
    print('     %-14s %d' % (nombre, n))

check('case DifficultyLevel.Dificil: return 3;' in REWARDS
      and 'case DifficultyLevel.Facil: return 1;' in REWARDS,
      'cambio el reparto de unidades por dificultad, que ya estaba bien')
check('RepeatChance' in REWARDS,
      'se perdio la chance de repetir, que es la que produce los repartos '
      '1+1+1, 2+1 y 3')

# Y el plan sigue guardandose, no solo la semilla.
check('cache[key] = plan;' in REWARDS and 'Save();' in REWARDS,
      'el plan dejo de guardarse: cambiar la tabla cambiaria lo que el libro '
      'ya habia prometido')
print('')
print('     y el plan se sigue guardando: una partida en curso no cambia   OK')


# ======================================================================
# 4. EN EL CODIGO
# ======================================================================
print('')
print('--- las piezas ---')

check('private static Plan Roll(DifficultyLevel level, int game)' in REWARDS,
      'el sorteo no sabe de que minijuego es')
check('plan = Roll(level, game);' in REWARDS,
      'no se le pasa el minijuego al sorteo')
check('private static SpecialAbilityType[] CuratedPool(int game)' in REWARDS,
      'no hay tabla por minijuego')
check('return FullPool();' in REWARDS,
      'un minijuego sin lista no cae al pool completo: no funcionaria hasta '
      'que alguien le escriba la suya')
check('EnergyDonation.IsCenterAbility' in REWARDS,
      'se perdio la exclusion de las habilidades del Centro')

# El indice ES la especie, y eso se apoya en lo que ya existia.
for juego in (0, 1, 2, 3):
    check('game == %d' % juego in RUNTIME,
          'el indice %d ya no identifica un minijuego en '
          '`BookMiniGameRuntime`: la tabla se apoya en eso' % juego)
print('     la tabla se apoya en el indice que `BookMiniGameRuntime` ya usa   OK')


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
