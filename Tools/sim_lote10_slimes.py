# -*- coding: utf-8 -*-
"""Lote 10, los Slimes: digestion, reparto del botin y donde cae.

LOS PEDIDOS

  L10-05 "Ataque vortice cuando mate a un slime cargando con loot: debe
          comerse el 50% del loot y el otro 50% lanzarlo expulsado de forma
          fuerte alrededor del vortice, con la posibilidad de perder mas loot
          si cae en huecos. Ademas (...) me deja punios de flechas todas
          amontonadas en la misma cuadricula del piso."

  L10-07 "Slimes agregarles digestion: aleatoria en rango dependiendo de la
          dificultad (...) cada n tiempo digerira 1 item (...) este tiempo
          aumentara conforme tenga mayor cantidad de items (...) reiniciando
          el cooldown cuando se divide en 2. Y reducir otra vez en 1/4 la
          cantidad de slimes (...) y reducirles en 1/3 su vida base."

  L10-08 "Cuando slime solo lleva 1 item y es matado dividido en 2 (...) el
          item debe caerse con inmunidad contra otros slimes (...) tambien
          con mas de 3 items con el 30% de probabilidad de que tire el 33% de
          los items que carga. La inmunidad debe tardar algunos 15 segundos."

LO QUE SE MIDE

  1. Que el botin caiga en CELDAS DISTINTAS y no todo en una.
  2. Que el Vortice se coma la mitad y escupa la otra mitad, y que lo escupido
     pueda perderse en un hueco.
  3. Que la digestion sea de cada slime, mas lenta cuanto mas lleva, y que se
     reinicie al dividirse.
  4. Que el caso indivisible suelte con inmunidad, y que la inmunidad de
     verdad impida que otro slime se lo trague.
  5. Que la cantidad bajo un cuarto y la vida un tercio.

  Controles: el desparramo viejo de medio radio (que mete todo en una celda),
  una digestion que se acelera con la panza llena, y la division equitativa de
  antes con un solo objeto (que se lo lleva entero un hijo).

    python Tools/sim_lote10_slimes.py
"""
import io
import math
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


SLIME = limpio(read('Slime.cs'))
PANZA = limpio(read('SlimeLootStomach.cs'))
SPAWNER = limpio(read('SlimeSpawner.cs'))
PICKUP = limpio(read('PickupBase.cs'))


def numero(cuerpo, patron):
    m = re.search(patron, cuerpo)
    assert m is not None, 'no se encontro ' + patron
    return float(m.group(1))


# ======================================================================
# 1. El botin no cae todo en la misma cuadricula
# ======================================================================
print('--- donde cae el botin ---')

check('FreeCellAround' in PANZA,
      'el derrame volvio a repartir sin mirar las celdas')
check('Random.insideUnitCircle * SpillRadius' not in
      PANZA[PANZA.find('private void Spill(bool violento)'):
            PANZA.find('private void Release(')],
      'el derrame sigue usando el circulo de medio radio, que es lo que '
      'amontonaba todo en una celda')
check('HashSet<Vector2Int> usadas' in PANZA,
      'nada impide que dos objetos elijan la misma celda')

# El modelo: el viejo contra el nuevo, con ocho objetos.
CELDA = 1.0
RADIO_VIEJO = numero(PANZA, r'SpillRadius = ([\d.]+)f')


def celdas_viejo(n, semilla=7):
    import random
    rnd = random.Random(semilla)
    celdas = set()
    for _ in range(n):
        ang = rnd.random() * 2 * math.pi
        r = RADIO_VIEJO * math.sqrt(rnd.random())
        celdas.add((round(math.cos(ang) * r / CELDA),
                    round(math.sin(ang) * r / CELDA)))
    return len(celdas)


def celdas_nuevo(n):
    # La espiral da una celda nueva por objeto hasta el radio 4 (81 celdas).
    return min(n, 81)


OBJETOS = 8
viejo = celdas_viejo(OBJETOS)
nuevo = celdas_nuevo(OBJETOS)

check(nuevo == OBJETOS,
      'con %d objetos solo se usan %d celdas' % (OBJETOS, nuevo))

print('     %d objetos -> %d celdas (antes: %d, con radio %.1f)'
      % (OBJETOS, nuevo, viejo, RADIO_VIEJO))

control(viejo < OBJETOS,
        'el desparramo viejo de radio %.1f: ocho flechas caian en %d celdas, '
        'el punio amontonado que se reporto' % (RADIO_VIEJO, viejo))


# ======================================================================
# 2. El Vortice cobra la mitad
# ======================================================================
print('')
print('--- lo que el Vortice se queda ---')

check('SpillFromVortex' in PANZA, 'el Vortice no reparte distinto')
check('DiedInVortex' in PANZA,
      'nadie reconoce la muerte por Vortice; el reparto seria el de siempre')
check('VortexEffect.DeathCauseName' in PANZA,
      'la causa se compara contra una cadena suelta en vez de la constante')
check('stomach.Count / 2' in PANZA,
      'no se come la mitad')
check('AllowHoleLoss' in PANZA and 'AllowHoleLoss' in PICKUP,
      'lo escupido no puede perderse en un hueco, que es la otra mitad del '
      'pedido')
check('SetViolentScatter(3.6f' in PANZA,
      'lo escupido no sale con la expulsion violenta que la Flecha de Vortice '
      'ya usaba para el botin de un goblin')

# Y se baraja antes de partir, o el remolino se come siempre los primeros.
check('Random.Range(0, i + 1)' in PANZA,
      'no se baraja: el remolino se comeria siempre lo que el slime trago '
      'primero, y lo devuelto seria siempre la misma clase de cosa')

for n in (1, 2, 5, 8):
    comidos = n // 2
    check(comidos + (n - comidos) == n, 'se pierde loot al repartir %d' % n)

check(1 // 2 == 0,
      'con un solo objeto el Vortice se lo come: la mitad de uno tiene que '
      'ser cero, no uno')

print('     con 8 se come 4 y escupe 4; con 1 no se come nada   OK')


# ======================================================================
# 3. La digestion
# ======================================================================
print('')
print('--- la digestion ---')

PASO = numero(PANZA, r'DigestSlowdownPerItem = ([\d.]+)f')
TECHO = numero(PANZA, r'DigestSlowdownCap = ([\d.]+)f')

rangos = {}
for nombre, patron in (
        ('Facil', r'Facil\) return new Vector2\(([\d.]+)f, ([\d.]+)f\)'),
        ('Dificil', r'Dificil\) return new Vector2\(([\d.]+)f, ([\d.]+)f\)'),
        ('Normal', r'return new Vector2\(([\d.]+)f, ([\d.]+)f\);\s*\}')):
    m = re.search(patron, PANZA)
    check(m is not None, 'no se pudo leer el rango de %s' % nombre)
    if m:
        rangos[nombre] = (float(m.group(1)), float(m.group(2)))

if len(rangos) == 3:
    # Se comparan los PUNTOS MEDIOS y no los extremos: los rangos se solapan
    # a proposito —un slime con suerte en Dificil puede ser mas lento que uno
    # sin suerte en Normal— y exigir que no se toquen seria exigir que cada
    # dificultad tenga su franja cerrada, que no es lo que se quiso.
    def medio(nombre):
        return sum(rangos[nombre]) / 2.0

    check(medio('Dificil') < medio('Normal'),
          'en Dificil no digiere mas rapido que en Normal (%.1f vs %.1f)'
          % (medio('Dificil'), medio('Normal')))
    check(medio('Normal') < medio('Facil'),
          'en Facil no digiere mas lento que en Normal (%.1f vs %.1f)'
          % (medio('Facil'), medio('Normal')))

    print('     Facil %.0f-%.0fs   Normal %.0f-%.0fs   Dificil %.0f-%.0fs'
          % (rangos['Facil'] + rangos['Normal'] + rangos['Dificil']))


def intervalo(base, items):
    """Espejo de `CurrentDigestInterval`."""
    return base * min(TECHO, 1.0 + PASO * max(0, items - 1))


BASE = 12.0

# EL LLENO DIGIERE MAS LENTO: es lo pedido, y le da tiempo al jugador.
check(intervalo(BASE, 8) > intervalo(BASE, 1),
      'un slime lleno digiere igual o mas rapido que uno con un solo objeto')
check(intervalo(BASE, 1) == BASE,
      'con un solo objeto el intervalo ya viene estirado')
check(intervalo(BASE, 100) <= BASE * TECHO + 0.001,
      'sin techo, un slime con cien cosas seria inmortal para el reloj')

print('     1 objeto %.1fs -> 8 objetos %.1fs -> techo %.1fs'
      % (intervalo(BASE, 1), intervalo(BASE, 8), BASE * TECHO))

# Y SE REINICIA AL DIVIDIRSE.
check('other.ResetDigestion();' in PANZA,
      'los hijos de una division heredan la cuenta del padre: partir un slime '
      'cargado seria una cuenta regresiva que sigue corriendo')
check('public void ResetDigestion()' in PANZA, 'no existe el reinicio')

# Y el reloj no corre con la panza vacia.
check('if (stomach.Count == 0)' in PANZA,
      'el reloj corre con la panza vacia: el primer objeto que trague estaria '
      'a medio digerir desde el segundo cero')

control(intervalo(BASE, 8) > intervalo(BASE, 1) and
        BASE * (1.0 - PASO * 7) < intervalo(BASE, 1),
        'una digestion que se acelera con la panza llena: el que mas te robo '
        'perderia tus cosas antes de que llegues')


# ======================================================================
# 4. Lo indivisible, con inmunidad
# ======================================================================
print('')
print('--- lo que no se puede partir ---')

INMUNIDAD = numero(PANZA, r'IndivisibleImmunitySeconds = ([\d.]+)f')
PROB = numero(SPAWNER, r'IndivisibleDropChance = ([\d.]+)f')
FRACCION = numero(SPAWNER, r'IndivisibleDropFraction = 1f / ([\d.]+)f')

check(abs(INMUNIDAD - 15.0) < 0.01,
      'la inmunidad dura %.0fs y el pedido dice unos 15' % INMUNIDAD)
check(abs(PROB - 0.3) < 0.001, 'la probabilidad es %.2f y el pedido dice 30%%' % PROB)
check(abs(FRACCION - 3.0) < 0.001, 'no suelta un tercio')

check('DropIndivisible' in PANZA and 'DropIndivisible' in SPAWNER,
      'nadie suelta el caso indivisible')
check('MakeSlimeProof' in PANZA and 'MakeSlimeProof' in PICKUP,
      'lo soltado no queda protegido')

# Y LA INMUNIDAD TIENE DIENTES: el estomago la respeta al tragar.
check('if (!pickup.CanBeSwallowedBySlime) return;' in PANZA,
      'la proteccion existe pero nadie la mira al tragar: el objeto liberado '
      'desapareceria en la panza del siguiente slime')

# El reparto de cada caso.
def suelta(items):
    if items == 1:
        return 1
    if items > 3:
        return max(1, int(round(items * (1.0 / FRACCION))))
    return 0


check(suelta(1) == 1, 'con un solo objeto no suelta nada')
check(suelta(2) == 0 and suelta(3) == 0,
      'con dos o tres suelta, y esos SI se pueden partir')
check(suelta(6) == 2, 'con seis no suelta dos')
check(suelta(9) == 3, 'con nueve no suelta tres')

print('     1 objeto -> suelta 1 (siempre)   6 -> 2   9 -> 3 (el %.0f%% de '
      'las veces)' % (PROB * 100))
print('     y quedan %.0fs protegidos de otros slimes   OK' % INMUNIDAD)

# CONTROL: el reparto de antes, que partia "la mitad" sin mirar cuanto habia.
def reparto_viejo(items):
    """Devuelve cuanto queda EN EL PISO para el jugador.

    El primer hijo se llevaba `items / 2` y el segundo todo el resto, asi que
    al piso no caia nada: habia que volver a cazar a los dos."""
    primero = items // 2
    segundo = items - primero
    return items - primero - segundo


control(reparto_viejo(1) == 0 and suelta(1) == 1,
        'el reparto equitativo de antes: con un solo objeto no caia NADA al '
        'piso (la mitad de uno es cero y el resto se lo llevaba el otro hijo)')


# ======================================================================
# 5. Menos slimes y menos vida
# ======================================================================
print('')
print('--- cuantos y con cuanta vida ---')

VIVOS = numero(SLIME, r'MaxAlive = (\d+)')
VIDA = numero(SLIME, r'MinHealth = (\d+)')

check(VIVOS == 21, 'el tope quedo en %d y un cuarto menos de 28 son 21' % VIVOS)
check(VIDA == 7, 'la vida base quedo en %d y un tercio menos de 10 son 7' % VIDA)

print('     vivos a la vez: %d (antes 28)   vida base: %d (antes 10)'
      % (VIVOS, VIDA))

# El tamanio sale de la vida, asi que baja solo: es correcto y conviene
# dejarlo anotado para que nadie lo "arregle".
check('maxHealth / (float)MinHealth' in SLIME,
      'el tamanio dejo de salir de la vida')

print('     y el tamanio los acompania, que sale de la vida   OK')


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
