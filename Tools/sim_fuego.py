# -*- coding: utf-8 -*-
"""
Simula la andanada coordinada de la tormenta de fuego:
`FirestormAttack.TryCoordinatedVolley` + `TryPickVolleyCenter` + `DropRing`,
contra la misma validacion que usa el fuego al aterrizar (`IsValidFireCell`).

QUE COMPRUEBA
  1. Que NUNCA caiga fuego en una celda invalida: pared, objeto, pozo, roca o
     una celda que ya esta ardiendo.
  2. Que el centro elegido sea siempre valido y entre en la pantalla con
     margen.
  3. Que el anillo deje el centro LIBRE — es el hueco que lo hace esquivable y
     reconocible.
  4. Que sea OCASIONAL: una tormenta tipica trae una andanada, a veces dos, a
     veces ninguna, y el fuego al azar sigue siendo la mayor parte.
  5. Que haya tiempo de salir del anillo antes de que se cierre.

Al final se corre un control SIN el filtro de celdas y se exige que falle.
"""
import math
import random
import sys

# ------------------------------------------------- FirestormAttack
VOLLEY_INTERVAL = (3.5, 6.5)
VOLLEY_CHANCE = 0.55
VOLLEY_RADIUS = (2, 3)
VOLLEY_SPREAD = 0.5
VOLLEY_CENTER_ATTEMPTS = 24
VOLLEY_EDGE_MARGIN = 3.5
STORM_DURATION = (9.0, 14.0)
MAX_FLAMES = 45

# ------------------------------------------------- Fireball / jugador
FALL_SPEED = (8.0, 14.0)
PLAYER_SPEED = 5.0
REACCION = 0.30

# ------------------------------------------------- camara
HALF_HEIGHT = 5.6
HALF_WIDTH = HALF_HEIGHT * (16.0 / 9.0)

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


class Mapa(object):
    """Celdas bloqueadas por pared/objeto/pozo/roca, mas las que ya arden."""

    def __init__(self, bloqueadas):
        self.bloqueadas = set(bloqueadas)
        self.ardiendo = set()

    def valida(self, cell):
        """`FirestormAttack.IsValidFireCell`."""
        if cell in self.bloqueadas:
            return False
        return cell not in self.ardiendo


def pick_center(mapa, rng):
    """`TryPickVolleyCenter`. Devuelve None si no encuentra."""
    for _ in range(VOLLEY_CENTER_ATTEMPTS):
        x = rng.uniform(-HALF_WIDTH + VOLLEY_EDGE_MARGIN, HALF_WIDTH - VOLLEY_EDGE_MARGIN)
        y = rng.uniform(-HALF_HEIGHT + VOLLEY_EDGE_MARGIN, HALF_HEIGHT - VOLLEY_EDGE_MARGIN)

        cell = (int(math.floor(x)), int(math.floor(y)))
        if mapa.valida(cell):
            return cell
    return None


def build_ring(mapa, center, radius, filtrar=True):
    """`DropRing`: el borde del cuadrado, ordenado alrededor del centro."""
    ring = []
    for dx in range(-radius, radius + 1):
        for dy in range(-radius, radius + 1):
            if max(abs(dx), abs(dy)) != radius:
                continue
            cell = (center[0] + dx, center[1] + dy)
            if filtrar and not mapa.valida(cell):
                continue
            ring.append(cell)

    ring.sort(key=lambda c: math.atan2(c[1] - center[1], c[0] - center[0]))
    return ring


def aterrizan(mapa, ring, llamas_vivas):
    """`PlaceFireAt` al tocar el piso: vuelve a preguntar lo mismo, y respeta
    el tope de llamas."""
    caidas = []
    for cell in ring:
        if llamas_vivas + len(caidas) >= MAX_FLAMES:
            break
        if not mapa.valida(cell):
            continue
        caidas.append(cell)
    return caidas


print("=" * 74)
print("Tormenta de fuego: andanada coordinada")
print("=" * 74)

# ===================================================================
# Un mapa con paredes de verdad: bordes, una columna y unas rocas.
# ===================================================================
bloqueadas = set()
for x in range(-12, 13):
    bloqueadas.add((x, -7))
    bloqueadas.add((x, 6))
for y in range(-7, 7):
    bloqueadas.add((-12, y))
    bloqueadas.add((12, y))
for y in range(-4, 3):
    bloqueadas.add((3, y))
for roca in ((-5, 1), (-4, 1), (7, -3), (0, 4)):
    bloqueadas.add(roca)

# ===================================================================
# 1, 2 y 3. Ninguna celda invalida, centro valido, centro libre.
# ===================================================================
rng = random.Random(41)

invalidas = 0
centros_invalidos = 0
centros_ocupados = 0
anillos = 0
mordidos = 0
total_celdas = 0

for intento in range(5000):
    mapa = Mapa(bloqueadas)

    # Algo de fuego al azar ya ardiendo, como en una tormenta de verdad.
    for _ in range(rng.randint(0, 14)):
        c = (rng.randint(-11, 11), rng.randint(-6, 5))
        if mapa.valida(c):
            mapa.ardiendo.add(c)

    center = pick_center(mapa, rng)
    if center is None:
        continue

    if not mapa.valida(center):
        centros_invalidos += 1

    radius = rng.randint(*VOLLEY_RADIUS)
    ring = build_ring(mapa, center, radius)
    caidas = aterrizan(mapa, ring, len(mapa.ardiendo))

    anillos += 1
    total_celdas += len(caidas)

    completo = (2 * radius + 1) ** 2 - (2 * radius - 1) ** 2
    if len(caidas) < completo:
        mordidos += 1

    for cell in caidas:
        if cell in bloqueadas or cell in mapa.ardiendo:
            invalidas += 1
        if cell == center:
            centros_ocupados += 1

print("")
print("  anillos lanzados: %d   celdas encendidas: %d" % (anillos, total_celdas))
print("  celdas invalidas usadas: %d" % invalidas)
print("  centros invalidos elegidos: %d" % centros_invalidos)
print("  veces que el centro quedo tapado: %d" % centros_ocupados)
print("  anillos mordidos por una pared: %d de %d (%.0f%%)"
      % (mordidos, anillos, 100.0 * mordidos / max(anillos, 1)))

chequear(invalidas == 0, "se encendieron %d celdas invalidas" % invalidas)
chequear(centros_invalidos == 0, "se eligieron %d centros invalidos" % centros_invalidos)
chequear(centros_ocupados == 0,
         "el centro del anillo se tapo %d veces: deja de ser el hueco que lo "
         "hace esquivable" % centros_ocupados)
chequear(anillos > 4000, "casi nunca se encontro un centro valido: %d" % anillos)

# ===================================================================
# 4. Ocasional: el fuego al azar sigue siendo el grueso.
# ===================================================================
print("")
print("-" * 74)
print("Que tan ocasional es")

rng = random.Random(8)
por_tormenta = []

for _ in range(20000):
    duracion = rng.uniform(*STORM_DURATION)
    t = rng.uniform(*VOLLEY_INTERVAL)
    salidas = 0

    while t < duracion:
        if rng.random() <= VOLLEY_CHANCE:
            salidas += 1
        t += rng.uniform(*VOLLEY_INTERVAL)

    por_tormenta.append(salidas)

media = sum(por_tormenta) / float(len(por_tormenta))
ninguna = por_tormenta.count(0) / float(len(por_tormenta))
una = por_tormenta.count(1) / float(len(por_tormenta))
dosmas = sum(1 for n in por_tormenta if n >= 2) / float(len(por_tormenta))

print("   andanadas por tormenta: %.2f de promedio" % media)
print("   ninguna %.0f%%   una %.0f%%   dos o mas %.0f%%"
      % (ninguna * 100, una * 100, dosmas * 100))

chequear(0.5 <= media <= 2.0,
         "salen %.2f andanadas por tormenta: dejo de ser ocasional" % media)
chequear(ninguna > 0.10,
         "solo el %.0f%% de las tormentas sale sin andanada: es parte del "
         "ataque, no una variante" % (ninguna * 100))

# ===================================================================
# 5. Da tiempo a salir.
#
#    LA PREGUNTA CORRECTA NO ES "cuanto cuesta llegar al centro". Quien
#    esta en el centro no tiene que escapar de nada: el centro no se
#    prende. El unico que corre peligro es el que esta parado sobre una
#    celda que VA a arder, o sea sobre el anillo, y ese tiene la salida a
#    UNA celda — para afuera o para adentro, las dos sirven.
# ===================================================================
print("")
print("-" * 74)
print("Tiempo para salir del anillo")

caida_min = 4.0 / FALL_SPEED[1]        # al menos cuatro unidades de caida
cierre = VOLLEY_SPREAD + caida_min

# Un paso de una celda, desde que se ve la primera bola.
salir = REACCION + 1.0 / PLAYER_SPEED

print("   el anillo tarda %.2f s en cerrarse (%.2f de reparto + %.2f de caida)"
      % (cierre, VOLLEY_SPREAD, caida_min))
print("   salir de una celda cuesta %.2f s (%.2f de reaccion + %.2f de paso)"
      % (salir, REACCION, 1.0 / PLAYER_SPEED))

chequear(cierre >= salir,
         "el anillo se cierra en %.2f s y salir cuesta %.2f: el que queda "
         "sobre el no puede moverse a tiempo" % (cierre, salir))

print("")
for radius in (VOLLEY_RADIUS[0], VOLLEY_RADIUS[1]):
    celdas = (2 * radius + 1) ** 2 - (2 * radius - 1) ** 2
    adentro = (2 * radius - 1) ** 2

    print("   radio %d: %d celdas de fuego, %d celdas libres adentro  %s"
          % (radius, celdas, adentro, "OK" if cierre >= salir else "FALLA"))

    chequear(celdas <= MAX_FLAMES,
             "un anillo de radio %d son %d celdas, mas que el tope de %d "
             "llamas" % (radius, celdas, MAX_FLAMES))

    chequear(adentro >= 9,
             "radio %d deja solo %d celdas adentro: el refugio del medio es "
             "demasiado chico para meterse" % (radius, adentro))

# Y que el anillo se siga leyendo como anillo aunque le falten celdas.
completitud = total_celdas / float(sum(
    (2 * r + 1) ** 2 - (2 * r - 1) ** 2 for r in [2.5] * anillos))

print("")
print("   los anillos salen completos al %.0f%% en promedio" % (completitud * 100))

chequear(completitud > 0.75,
         "los anillos salen al %.0f%%: tan mordidos que dejan de leerse como "
         "un anillo" % (completitud * 100))

# ===================================================================
# Dientes: sin el filtro, el anillo pisa paredes.
# ===================================================================
print("")
print("-" * 74)
print("Control: sin filtrar las celdas del anillo")

rng = random.Random(41)
sin_filtro = 0

for _ in range(5000):
    mapa = Mapa(bloqueadas)
    center = pick_center(mapa, rng)
    if center is None:
        continue

    radius = rng.randint(*VOLLEY_RADIUS)
    for cell in build_ring(mapa, center, radius, filtrar=False):
        if cell in bloqueadas:
            sin_filtro += 1

print("   celdas de pared que se habrian encendido: %d  %s"
      % (sin_filtro, "(como se esperaba)" if sin_filtro else "<-- no detecta nada"))

chequear(sin_filtro > 0,
         "el control no reproduce el problema: el filtro no estaria probando "
         "nada")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - el anillo nunca pisa una celda invalida, y es ocasional")
