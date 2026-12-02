# -*- coding: utf-8 -*-
"""La Flecha de Luz convierte hasta tres.

EL PEDIDO

  "Flechas de luz que solo puedan atravesar hasta 3 enemigos, hasta la 3era
   explosion de luz; la flecha para. Es que si se dispara a muchos enemigos en
   bola es mucho atravesar todo convirtiendo a todos."

LO QUE SE MIDE

  Una fila de ocho enemigos y una flecha que los cruza. Y despues la fila
  mezclada con aliados ya convertidos, slimes y una pared, que es donde se ve
  la diferencia entre contar CONVERSIONES y contar colisiones.

  Controles: el atravesado sin tope de hoy, y la version que cuenta golpes.

    python Tools/sim_flecha_luz_tope.py
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


ARROW = read('Arrow.cs')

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


TOPE = int(re.search(r'MaxLightConversions = (\d+)', ARROW).group(1))


# ======================================================================
# El vuelo
# ======================================================================
#
# `modo`:  'sin'      lo de antes, atraviesa todo
#          'golpes'   cuenta cualquier colision
#          'convers'  cuenta solo estallidos  <- el implementado

def vuelo(fila, modo):
    """Devuelve (convertidos, cuantos cruzo antes de parar)."""
    convertidos = 0
    golpes = 0
    cruzados = 0

    for cosa in fila:
        cruzados += 1

        if cosa == 'pared':
            break

        if cosa == 'enemigo':
            convertidos += 1

        golpes += 1

        if modo == 'convers' and convertidos >= TOPE:
            break
        if modo == 'golpes' and golpes >= TOPE:
            break

    return convertidos, cruzados


print('--- una bola de ocho enemigos ---')
bola = ['enemigo'] * 8

print('')
print('     %-26s %-14s %s' % ('version', 'convertidos', 'cruzo'))
for nombre, modo in (('sin tope (lo de antes)', 'sin'),
                     ('contando golpes', 'golpes'),
                     ('contando estallidos (ahora)', 'convers')):
    c, x = vuelo(bola, modo)
    print('     %-26s %-14d %d de 8' % (nombre, c, x))

conv, _ = vuelo(bola, 'convers')
check(conv == TOPE,
      'contra una bola de ocho se convierten %d y el tope es %d' % (conv, TOPE))

viejo, _ = vuelo(bola, 'sin')
control(viejo > TOPE,
        'sin tope una sola flecha deja %d aliados de una bola de ocho - el '
        'defecto reportado' % viejo)


# ======================================================================
# Conversiones, no colisiones
# ======================================================================
print('')
print('--- lo que NO gasta cupo ---')

# Una flecha disparada hacia atras de la linea: primero cruza los aliados que
# ella misma fabrico, despues un slime, y recien despues llega a los enemigos.
mezcla = ['aliado', 'aliado', 'slime', 'enemigo', 'enemigo', 'enemigo']

print('     fila: %s' % ', '.join(mezcla))
print('')
print('     %-26s %s' % ('version', 'convertidos'))
for nombre, modo in (('contando golpes', 'golpes'),
                     ('contando estallidos (ahora)', 'convers')):
    c, _ = vuelo(mezcla, modo)
    print('     %-26s %d' % (nombre, c))

conv_mezcla, _ = vuelo(mezcla, 'convers')
check(conv_mezcla == 3,
      'cruzar aliados y slimes le come el cupo: convirtio %d de 3'
      % conv_mezcla)

golpes_mezcla, _ = vuelo(mezcla, 'golpes')
control(golpes_mezcla < 3,
        'contando colisiones, los dos aliados y el slime se comen el cupo y '
        'la flecha solo convierte %d' % golpes_mezcla)

# La pared la para igual, sin gastar nada: eso ya lo hacia y tiene que seguir.
conv_pared, cruz_pared = vuelo(['enemigo', 'pared', 'enemigo'], 'convers')
check(conv_pared == 1 and cruz_pared == 2,
      'la pared dejo de parar la flecha, o le cobra cupo')
print('     la pared la para sin cobrarle cupo   OK')


# ======================================================================
# En el codigo
# ======================================================================
print('')
print('--- donde esta el contador ---')

cuerpo = chr(10).join(l for l in ARROW.splitlines()
                      if not l.strip().startswith(('///', '//')))

# Sube SOLO en el estallido de Luz, o sea dentro de su `case` de `ApplyHit`.
aplicar = cuerpo[cuerpo.index('private void ApplyHit('):]
caso = aplicar[aplicar.index('case ArrowType.Luz:'):]
caso = caso[:caso.index('case ArrowType.Telarana:')]
check('lightConversions++;' in caso,
      'el cupo no se gasta en el estallido de Luz')
check(cuerpo.count('lightConversions++') == 1,
      'el cupo se gasta en mas de un lugar: alguno de esos no es una '
      'conversion')

# Y la flecha muere DESPUES de aplicar el impacto, asi que la tercera si
# convierte. El orden que importa es el de EJECUCION, no el del archivo:
# `ApplyHit` se llama unas lineas antes del corte, y el `case` de arriba vive
# adentro de `ApplyHit`.
trigger = cuerpo[:cuerpo.index('private void ApplyHit(')]
pos_aplicar = trigger.index('ApplyHit(health, other.transform.position')
pos_corte = trigger.index('lightConversions >= MaxLightConversions')
check(pos_aplicar < pos_corte,
      'la flecha se corta antes de llamar a `ApplyHit`: el tope seria de '
      '%d aliados y no de %d' % (TOPE - 1, TOPE))

# Y NO se remata con `BurstIntoLight`, que convierte a los cercanos: seria
# regalar justo lo que el tope limita.
corte = trigger[pos_corte:]
corte = corte[:corte.index('return;')]
check('BurstIntoLight' not in corte,
      'al agotarse el cupo se llama a `BurstIntoLight`, que convierte a '
      'todos los cercanos: el tope no limitaria nada')

# El resto de las flechas que atraviesan no se tocan.
check('arrowType == ArrowType.Luz' in trigger[pos_corte - 120:pos_corte],
      'el tope se aplica a cualquier flecha que atraviese, no solo a la de '
      'Luz: la Perforante y las Tridente perderian su alcance')
print('     solo la de Luz, solo en el estallido, y la tercera si convierte   OK')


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
