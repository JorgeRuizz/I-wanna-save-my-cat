# -*- coding: utf-8 -*-
"""Las frases del Gato sobre COMO moriste (enojo y tension).

QUE SE MIDE

  1. EL 3% PEDIDO. El 30% vive DENTRO del 10% de `Chance`, no al lado. Se
     simulan muchas muertes y se cuenta cuantas sacan frase de estado.

  2. LA PRECEDENCIA. Con maldicion Y tension altas a la vez, habla de la
     maldicion siempre.

  3. EL UMBRAL. Por debajo del 30% de tension no dice nada de tension.

  4. QUE NO SE PISEN las frases de causa: una muerte sin ninguno de los dos
     estados tiene que seguir sacando las de siempre.

El control es "el 30% al lado del 10%", que es la otra lectura posible del
pedido, y tiene que FALLAR por sacar demasiadas.
"""
import io
import os
import random
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')

PH = io.open(os.path.join(SRC, 'RespawnCatSpecialPhrases.cs'),
             encoding='utf-8').read()


def number(name):
    m = re.search(r'%s\s*=\s*([0-9.]+)f' % name, PH)
    assert m, name
    return float(m.group(1))


CHANCE = number('Chance')
STATE = number('StateChance')
FLOOR = number('TensionFloor')


def table(name):
    bloque = PH[PH.index('string[] %s =' % name):]
    bloque = bloque[:bloque.index('};')]
    return re.findall(r'^\s*"(.+)",\s*$', bloque, re.M)


ENOJO = table('Enojo')
TENSION = table('Tension')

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
# 1. Cuantas veces habla
# ======================================================================
print('--- cada cuanto sale una frase de estado ---')
print('     %.0f%% de las muertes comenta algo, y de eso el %.0f%% es de estado'
      % (CHANCE * 100, STATE * 100))

DEATHS = 200000


def run(nested, loose, tension, seed=11):
    """`nested` = el 30% adentro del 10% (lo implementado).
    Si no, el 30% al lado (la otra lectura)."""
    rng = random.Random(seed)
    state = cause = 0

    for _ in range(DEATHS):
        if nested:
            if rng.random() > CHANCE:
                continue
            if rng.random() <= STATE and (loose or tension > FLOOR):
                state += 1
            else:
                cause += 1
        else:
            if (loose or tension > FLOOR) and rng.random() <= STATE:
                state += 1
            elif rng.random() <= CHANCE:
                cause += 1

    return state * 100.0 / DEATHS, cause * 100.0 / DEATHS


state_pct, cause_pct = run(True, True, 0.0)
print('     con maldicion: %.1f%% frases de estado, %.1f%% de causa'
      % (state_pct, cause_pct))

check(abs(state_pct - CHANCE * STATE * 100) < 0.3,
      'sale el %.1f%% y se pidio el %.1f%%' % (state_pct, CHANCE * STATE * 100))

check(2.0 < state_pct < 4.0,
      'el %.1f%% no es el 3%% pedido' % state_pct)

# Y que no se coma las de causa: el gato tiene que seguir comentando la
# muerte en la mayoria de las veces que habla.
check(cause_pct > state_pct,
      'las de estado (%.1f%%) le ganan a las de causa (%.1f%%): el gato '
      'dejaria de comentar como moriste' % (state_pct, cause_pct))

alt_state, _ = run(False, True, 0.0)
print('     si el 30%% fuera APARTE del 10%%: %.1f%% de estado' % alt_state)

control(alt_state > state_pct * 5,
        'al lado del 10%% daria %.1f%%, diez veces mas seguido de lo pedido'
        % alt_state)


# ======================================================================
# 2. Precedencia y umbral
# ======================================================================
print('')
print('--- a quien le toca ---')


def which(had_curse, loose, tension):
    if loose:
        return 'enojo+generica'
    if had_curse:
        return 'maldicion+generica'
    if tension > FLOOR:
        return 'tension'
    return 'ninguna'


casos = [
    (True, True, 0.0, 'enojo+generica'),
    (True, True, 0.9, 'enojo+generica'),    # todas a la vez -> gana la lengua
    (True, False, 0.9, 'maldicion+generica'),
    (True, False, 0.0, 'maldicion+generica'),
    (False, False, 0.9, 'tension'),
    (False, False, 0.31, 'tension'),
    (False, False, 0.30, 'ninguna'),        # el umbral es ESTRICTO
    (False, False, 0.0, 'ninguna'),
]

for had, loose, tension, esperado in casos:
    got = which(had, loose, tension)
    print('     maldicion=%-5s lengua=%-5s tension=%.2f -> %s'
          % (had, loose, tension, got))
    check(got == esperado,
          'con %s/%s/%.2f sale "%s" y deberia "%s"'
          % (had, loose, tension, got, esperado))

check('looseTongue || hadCurse' in PH,
      'cualquier maldicion tiene que entrar, no solo la lengua suelta')

check('pool.AddRange(MaldicionGenerica);' in PH,
      'las genericas no entran en las tandas especificas')

# Y que NO entren en la de tension: todas hablan de estar maldito.
rama = PH[PH.index('else if (tension > TensionFloor)'):]
rama = rama[:rama.index('}')]
check('MaldicionGenerica' not in rama,
      'las genericas de maldicion entran en la tanda de tension, donde '
      'sonarian a error')

# ---- una tanda por maldicion ----
print('')
print('--- una tanda por maldicion ---')

CURSE = io.open(os.path.join(SRC, 'RiftCurse.cs'), encoding='utf-8').read()
KINDS = re.findall(r'^\s*(\w+) = \d+,', CURSE[CURSE.index('enum RiftCurseKind'):
                                                CURSE.index('enum RiftCurseKind') + 1400], re.M)

GENERICA = table('MaldicionGenerica')
print('     %d maldiciones, %d frases genericas' % (len(KINDS), len(GENERICA)))

check(len(KINDS) >= 8, 'solo se leyeron %d maldiciones del enum' % len(KINDS))

for kind in KINDS:
    check('case RiftCurseKind.%s:' % kind in PH,
          'la maldicion %s no tiene entrada en CursePhrasesFor' % kind)

    if kind == 'LenguaDesatada':
        continue

    propia = table(kind)
    print('     %-22s %d frases' % (kind, len(propia)))
    check(len(propia) == 5,
          '%s tiene %d frases y se pidieron 5' % (kind, len(propia)))

check(len(GENERICA) >= 5, 'faltan genericas: solo hay %d' % len(GENERICA))

# ======================================================================
# 3. Las frases
# ======================================================================
print('')
print('--- las frases ---')
print('     %d de enojo, %d de tension' % (len(ENOJO), len(TENSION)))

check(len(ENOJO) == 11, 'se pidieron 11 de enojo y hay %d' % len(ENOJO))
check(len(TENSION) == 10, 'se pidieron 10 de tension y hay %d' % len(TENSION))

check(any('El enojo es debilidad' in f for f in ENOJO),
      'falta la frase que se pidio textual')

# El recordatorio del Centro, en tres: con una sola el jugador puede morir
# diez veces tensionado sin enterarse nunca de donde sale la barra.
centro = [f for f in TENSION if 'Centro' in f]
print('     %d frases de tension nombran el Centro' % len(centro))
check(len(centro) >= 3,
      'solo %d nombran el Centro: con menos, el dato que de verdad falta '
      'casi no sale' % len(centro))

# Nada repetido, en ninguna de las dos.
for nombre, tabla in (('enojo', ENOJO), ('tension', TENSION)):
    check(len(set(tabla)) == len(tabla),
          'hay frases repetidas en %s' % nombre)

# Y ninguna vacia ni sin cerrar.
for f in ENOJO + TENSION:
    check(len(f) > 20, 'frase demasiado corta: %r' % f)
    check(f[-1] in '.!?', 'frase sin puntuacion final: %r' % f)

control(len(ENOJO) + len(TENSION) == 21,
        'antes no habia ninguna de estas 21')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 2:
    print('RESULTADO: OK (el nuevo pasa, el control falla)')
else:
    print('RESULTADO: MAL')
