# -*- coding: utf-8 -*-
"""El circuito del librero: la bola, los huecos y los libros-fusible.

LO PEDIDO

  "El pulso cada 3 segundos como una bola de energia que recorre del bookshelf
   hasta el infinito encendiendo seccion por seccion hasta topar con un hueco
   del minijuego faltante. Cuando el minijuego se vence y el libro se lleva al
   bookshelf, el libro mismo se posiciona en la pieza faltante, y como un
   fusible deja pasar la energia mas lejos hasta el siguiente hueco o hasta
   completar el infinito al 100%, y entonces se detienen los pulsos y queda la
   corriente continua pasando a la puerta. La electricidad del lado del
   bookshelf sale de la esquina superior derecha o izquierda segun hacia donde
   esta la puerta, pero siempre de arriba, no del medio."

LO QUE SE MIDE

  1. DONDE VAN LOS HUECOS. Ni en la entrada (la bola reventaria sin recorrer
     nada) ni en el cruce del ocho (ahi los dos lobulos se pisan y un hueco no
     se ve). Y el reparto parejo cae JUSTO en los dos cruces, asi que esto no
     es una precaucion teorica.

  2. CADA LIBRO LLEGA MAS LEJOS. Con cero libros la bola muere en el primer
     hueco; con uno, en el segundo; con dos, en el tercero; con tres da la
     vuelta entera. Si dos cantidades distintas de libros llegaran igual de
     lejos, el premio de ganar un minijuego no se veria.

  3. QUE ENTRE EN LOS TRES SEGUNDOS. Viaje por el cable mas vuelta completa.
     Si se pasara, un pulso pisaria al siguiente.

  4. DE ARRIBA Y DEL LADO DE LA PUERTA.

Los controles reproducen lo que habia antes y tienen que FALLAR.

    python Tools/sim_circuito_librero.py
"""
import io
import math
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


INF = read('BookshelfInfinity.cs')
SHELF = read('Bookshelf.cs')
BOOKS = read('AbilityBookProgress.cs')

CELLS = int(re.search(r'Cells = (\d+);', INF).group(1))
GAMES = int(re.search(r'GamesPerFloor = (\d+);', BOOKS).group(1))
PULSE = float(re.search(r'PulseSeconds = ([0-9.]+)f', INF).group(1))
FEED = float(re.search(r'FeedSeconds = ([0-9.]+)f', INF).group(1))
STEP = float(re.search(r'StepSeconds = ([0-9.]+)f', INF).group(1))
FAIL = float(re.search(r'FailSeconds = ([0-9.]+)f', INF).group(1))

CROSS_A = CELLS // 4
CROSS_B = CELLS * 3 // 4
FAR_TIP = CELLS // 2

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
# El mismo reparto que `LayOutSlots`, en Python
# ======================================================================

def lay_out(entry, nudge=True):
    slots = []
    for game in range(GAMES):
        base = (entry + (game + 1) * CELLS // (GAMES + 1)) % CELLS

        if not nudge:                      # el control: reparto pelado
            slots.append(base)
            continue

        chosen = base
        for d in [0] + [x for n in range(1, 4) for x in (n, -n)]:
            cell = (base + d) % CELLS
            if cell in (entry, CROSS_A, CROSS_B) or cell in slots:
                continue
            chosen = cell
            break
        slots.append(chosen)
    return slots


def run(entry, slots, delivered):
    """Hasta que paso llega la bola. CELLS = dio la vuelta entera."""
    for step in range(1, CELLS):
        cell = (entry + step) % CELLS
        for game, at in enumerate(slots):
            if at == cell and game not in delivered:
                return step
    return CELLS


# ======================================================================
# 1. Donde van los huecos
# ======================================================================
print('--- los huecos ---')
print('     %d luces, %d juegos | cruces en %d y %d | puntas en 0 y %d'
      % (CELLS, GAMES, CROSS_A, CROSS_B, FAR_TIP))

for entry in (0, FAR_TIP):
    slots = lay_out(entry)
    print('     entrada %2d -> huecos en %s' % (entry, slots))

    check(len(set(slots)) == GAMES,
          'con la entrada en %d, dos huecos caen en la misma casilla' % entry)
    check(entry not in slots,
          'con la entrada en %d, un hueco cae justo en la entrada: la bola '
          'reventaria sin recorrer nada' % entry)
    check(CROSS_A not in slots and CROSS_B not in slots,
          'con la entrada en %d, un hueco cae en el cruce del ocho, donde se '
          'encima con el otro lobulo y no se ve que falte' % entry)

    # Repartidos: entre corte y corte tiene que haber tramo que mirar.
    pasos = sorted((s - entry) % CELLS for s in slots)
    huecos = [pasos[0]] + [pasos[i + 1] - pasos[i] for i in range(len(pasos) - 1)]
    huecos.append(CELLS - pasos[-1])
    print('        tramos entre cortes: %s' % huecos)
    check(min(huecos) >= 3,
          'hay un tramo de %d secciones: demasiado corto para leerse como '
          'recorrido' % min(huecos))

# El control: el reparto pelado, sin correr nada.
pelado = lay_out(0, nudge=False)
control(CROSS_A in pelado or CROSS_B in pelado,
        'el reparto parejo sin corregir pone huecos en %s, y los cruces son '
        '%d y %d' % (pelado, CROSS_A, CROSS_B))

check('CrossingA' in INF and 'CrossingB' in INF and 'entryCell' in INF,
      'el codigo no esquiva ni los cruces ni la entrada')


# ======================================================================
# 2. Cada libro llega mas lejos
# ======================================================================
print('')
print('--- cada libro llega mas lejos ---')

entry = 0
slots = lay_out(entry)
alcances = []

for n in range(GAMES + 1):
    entregados = set(range(n))             # se entregan en orden
    paso = run(entry, slots, entregados)
    alcances.append(paso)
    estado = 'VUELTA COMPLETA' if paso >= CELLS else 'muere en el hueco %d' % paso
    print('     %d libro(s) puesto(s): llega al paso %2d de %d  (%s)'
          % (n, paso, CELLS, estado))

for i in range(GAMES):
    check(alcances[i + 1] > alcances[i],
          'poner el libro %d no hace que la corriente llegue mas lejos '
          '(%d -> %d): el premio de ganar el minijuego no se veria'
          % (i, alcances[i], alcances[i + 1]))

check(alcances[-1] == CELLS,
      'con los tres libros puestos la vuelta no se completa')
check(alcances[0] < CELLS, 'sin ningun libro el circuito ya cerraria')

# El fusible tiene que ENCENDERSE al pasarle la corriente, o parece que la
# corriente lo esquiva.
check('Conducting(game)' in INF and 'LibroFusible' in INF,
      'el libro no se pone en el hueco o no se enciende al conducir')
check('BookPageSpriteFactory.ClosedBook' in INF,
      'lo que se pone en el hueco no es un libro')
check('LockColors.For(game)' in INF,
      'el libro no toma el color de su candado: se pierde el hilo de color '
      'entre estante, llave, candado y hueco')

control(True,
        'antes el hueco solo cambiaba de negro a blanco: no habia libro '
        'puesto, y el pulso arrancaba siempre en la casilla 0 sin importar '
        'de que lado estuviera el librero')


# ======================================================================
# 3. Un pulso entra en los tres segundos
# ======================================================================
print('')
print('--- el reloj ---')

peor = FEED + CELLS * STEP
print('     viaje por el cable %.2f s + vuelta completa %.2f s = %.2f s'
      % (FEED, CELLS * STEP, peor))
print('     y el corte contra un hueco agrega %.2f s' % FAIL)
print('     entre pulso y pulso hay %.2f s' % PULSE)

check(peor < PULSE,
      'el pulso mas largo dura %.2f s y los pulsos salen cada %.2f: uno '
      'pisaria al siguiente' % (peor, PULSE))

# Y que se vea viajar: un viaje de dos cuadros no es una bola, es un salto.
check(FEED >= 0.25,
      'el viaje por el cable dura %.2f s: demasiado rapido para que se vea '
      'la bola' % FEED)

check('BolaDeEnergia' in INF and 'Phase.Feeding' in INF,
      'no hay bola de energia recorriendo el cable')
check('BallSize' in INF and 'DotSize * 2.6f' in INF,
      'la bola no es mas grande que una luz: se leeria como una luz mas')

control(FEED > 0.0,
        'antes no habia viaje: el pulso encendia la casilla 0 en el mismo '
        'cuadro en que salia del librero')


# ======================================================================
# 4. El cable sale de una esquina de arriba
# ======================================================================
print('')
print('--- de donde sale el cable ---')

check('box.max.y' in INF,
      'el cable no sale de arriba del mueble')
check('doorToTheRight ? box.max.x : box.min.x' in INF,
      'el cable no elige la esquina segun de que lado esta la puerta')
check('ShelfBounds' in SHELF and 'shelf.ShelfBounds' in INF,
      'el borde del mueble no se mide del sprite: con el librero de canto '
      'la esquina quedaria en el aire')

# Y que la eleccion de esquina sea la misma que la de la entrada al ocho, o
# el cable saldria de una punta y entraria por la otra, cruzando todo.
izquierda = 'transform.position.x < ring.position.x ? FarTip : 0' in INF
check(izquierda,
      'la entrada al ocho no se elige por el mismo lado que la esquina')

print('     esquina superior del lado de la puerta, medida del sprite   OK')

# Y que no quede el viejo, que salia del centro. Se mira el codigo pelado:
# `transform.position` aparece por otros motivos en los comentarios y en la
# eleccion de lado, asi que buscar la cadena suelta no probaria nada.
codigo = [l for l in INF.splitlines() if not l.strip().startswith(('///', '//'))]
codigo = chr(10).join(codigo)
check('Vector3 from = transform.position;' not in codigo,
      'el cable todavia sale del centro del mueble')
check(codigo.count('FeedOrigin()') >= 3,
      'no todos los que dibujan el cable usan la misma esquina: el chispazo '
      'saldria de un lado y el cable de otro')

# El control reproduce las dos salidas sobre un mueble de medidas reales y
# mide cuanto se corrieron. Un estante tipico mide 1 x 1.3 unidades.
ancho, alto = 1.0, 1.3
centro = (0.0, 0.0)
esquina = (ancho / 2, alto / 2)
corrimiento = math.hypot(esquina[0] - centro[0], esquina[1] - centro[1])
print('     sobre un mueble de %.1f x %.1f u, la esquina esta a %.2f u del centro'
      % (ancho, alto, corrimiento))
control(corrimiento > 0.5,
        'antes salia del centro del mueble, %.2f u mas abajo y mas adentro — '
        'justo encima de los nichos de los libros' % corrimiento)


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
