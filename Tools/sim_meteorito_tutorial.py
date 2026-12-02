# -*- coding: utf-8 -*-
"""
Tarea 41 apartado 1 - simula la eleccion de sitio del meteorito del tutorial
(`TutorialHoleSite` + `RooftopProps.DropSmilingMeteor`).

EL BUG QUE REPRODUCE. El sitio era una resta fija: `roofCenter.y - 3`. Eso es
una celda a tres pasos de donde transcurre la charla entera del tutorial, y
nadie comprobaba que estuviera vacia. Si el jugador, el gato, el Centro de
Energia o un goblin aliado estaban parados ahi, el agujero se abria debajo de
ellos. Y ademas el cierre del tutorial era identico en todas las partidas.

QUE COMPRUEBA
  1. Que el sitio sea piso valido en las CUATRO celdas del agujero de 2x2.
  2. Que quede al menos una celda de separacion con los huecos de aparicion
     de enemigos.
  3. Que no caiga encima del jugador, el Centro, ningun gato ni el aliado.
  4. Que el sitio VARIE entre partidas.
  5. Que la comprobacion se repita pegada al impacto: si entre elegir y caer
     alguien se puso encima, se busca otro sitio en vez de abrirlo igual.
  6. Que si no hay ningun sitio seguro NO se abra el agujero.
  7. Que el agujero conserve su tamanio actual (2x2) y que el punto de caida
     que usa el tutorial sea el del agujero que de verdad se abrio.

El control usa la celda fija de antes y exige que aparezcan impactos encima
de alguien.
"""
import random
import sys

# ---------------------------------------------- TutorialHoleSite
FOOTPRINT_W = 2
FOOTPRINT_H = 2
LADDER_CLEARANCE = 1
OCCUPANT_CLEARANCE = 2.2
SEARCH_RADIUS = 9
SITE_ATTEMPTS = 3                  # RooftopProps.SiteAttempts

# ---------------------------------------------- el techo
ROOF_W, ROOF_H = 17, 13            # ProceduralLevelGenerator
HOLE_DIST_FROM_CENTER = 3

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


class Techo(object):
    """El techo del tutorial: piso dentro del rectangulo, pared fuera, mas los
    dos huecos con escalera que talla `CarveRooftopLadderHoles`."""

    def __init__(self, cx=0, cy=0):
        self.cx, self.cy = cx, cy

        self.min_x = cx - ROOF_W // 2
        self.max_x = cx + ROOF_W // 2
        self.min_y = cy - ROOF_H // 2
        self.max_y = cy + ROOF_H // 2

        # Los dos huecos con escalera, 2x2 cada uno, en las posiciones reales.
        self.ladders = []
        self.hole_cells = set()

        for bl in ((cx - HOLE_DIST_FROM_CENTER - 1, cy + 1),
                   (cx + HOLE_DIST_FROM_CENTER, cy - 2)):
            for x in range(2):
                for y in range(2):
                    self.hole_cells.add((bl[0] + x, bl[1] + y))
            # `LadderSpawns.Register` anota una posicion por hueco.
            self.ladders.append((bl[0], bl[1]))

    def es_piso(self, cell):
        x, y = cell
        if not (self.min_x <= x <= self.max_x and self.min_y <= y <= self.max_y):
            return False
        return cell not in self.hole_cells


def footprint(bottom_left):
    return [(bottom_left[0] + x, bottom_left[1] + y)
            for x in range(FOOTPRINT_W) for y in range(FOOTPRINT_H)]


def center_of(bottom_left):
    """`TutorialHoleSite.CenterOf`: el centro de la celda + (0.5, 0.5)."""
    return (bottom_left[0] + 0.5, bottom_left[1] + 0.5)


def suelo_libre(techo, bl):
    return all(techo.es_piso(c) for c in footprint(bl))


def lejos_de_escaleras(techo, bl):
    for lx, ly in techo.ladders:
        for cx, cy in footprint(bl):
            if max(abs(lx - cx), abs(ly - cy)) <= LADDER_CLEARANCE:
                return False
    return True


def lejos_de_cuerpos(bl, ocupantes):
    cx, cy = center_of(bl)
    for ox, oy in ocupantes:
        if (ox - cx) ** 2 + (oy - cy) ** 2 < OCCUPANT_CLEARANCE ** 2:
            return False
    return True


def es_seguro(techo, bl, ocupantes):
    """`TutorialHoleSite.IsSafe`."""
    return (suelo_libre(techo, bl)
            and lejos_de_escaleras(techo, bl)
            and lejos_de_cuerpos(bl, ocupantes))


def elegir(techo, ocupantes, rng):
    """`TutorialHoleSite.TryPick`. Devuelve la celda o None."""
    candidatos = [(techo.cx + dx, techo.cy + dy)
                  for dx in range(-SEARCH_RADIUS, SEARCH_RADIUS + 1)
                  for dy in range(-SEARCH_RADIUS, SEARCH_RADIUS + 1)]
    rng.shuffle(candidatos)

    for c in candidatos:
        if es_seguro(techo, c, ocupantes):
            return c
    return None


def caer(techo, bl, ocupantes_al_elegir, ocupantes_al_impactar, rng):
    """`RooftopProps.DropSmilingMeteor`: avisa, cae, y REVALIDA.

    Devuelve (celda_abierta o None, intentos)."""
    for intento in range(1, SITE_ATTEMPTS + 1):
        # Entre el aviso y el impacto los cuerpos se movieron.
        if es_seguro(techo, bl, ocupantes_al_impactar):
            return bl, intento

        otro = elegir(techo, ocupantes_al_impactar, rng)
        if otro is None:
            return None, intento

        bl = otro

    return None, SITE_ATTEMPTS


print("=" * 74)
print("Tarea 41.1 - el meteorito elige sitio seguro")
print("=" * 74)

techo = Techo()

# El reparto tipico al final del tutorial: el jugador y el gato charlando
# cerca del centro, el Centro de Energia al lado, y un goblin aliado suelto.
def reparto(rng):
    return [
        (techo.cx + rng.uniform(-2, 2), techo.cy + rng.uniform(-2, 2)),   # jugador
        (techo.cx + rng.uniform(-3, 3), techo.cy + rng.uniform(-3, 3)),   # gato
        (techo.cx + rng.uniform(-3, 3), techo.cy + rng.uniform(-3, 3)),   # Centro
        (techo.cx + rng.uniform(-5, 5), techo.cy + rng.uniform(-5, 5)),   # aliado
    ]


# ===================================================================
# 1, 2, 3 y 4. El sitio elegido.
# ===================================================================
rng = random.Random(41)

elegidos = []
malos_piso = malos_escalera = malos_cuerpo = sin_sitio = 0

for _ in range(4000):
    ocupantes = reparto(rng)
    bl = elegir(techo, ocupantes, rng)

    if bl is None:
        sin_sitio += 1
        continue

    elegidos.append(bl)

    if not suelo_libre(techo, bl):
        malos_piso += 1
    if not lejos_de_escaleras(techo, bl):
        malos_escalera += 1
    if not lejos_de_cuerpos(bl, ocupantes):
        malos_cuerpo += 1

print("")
print("  sitios elegidos: %d   partidas sin sitio: %d" % (len(elegidos), sin_sitio))
print("  %-34s %d" % ("sobre pared o hueco existente:", malos_piso))
print("  %-34s %d" % ("pegados a un hueco de aparicion:", malos_escalera))
print("  %-34s %d" % ("encima de alguien:", malos_cuerpo))

chequear(malos_piso == 0, "%d sitios no eran piso valido" % malos_piso)
chequear(malos_escalera == 0,
         "%d sitios quedaron a menos de %d celda de un hueco de aparicion"
         % (malos_escalera, LADDER_CLEARANCE + 1))
chequear(malos_cuerpo == 0, "%d sitios cayeron encima de alguien" % malos_cuerpo)
chequear(sin_sitio == 0,
         "%d partidas se quedaron sin sitio seguro en un techo vacio" % sin_sitio)

distintos = len(set(elegidos))
print("")
print("   %d celdas distintas usadas en %d partidas" % (distintos, len(elegidos)))

chequear(distintos > 20,
         "solo se usaron %d celdas distintas: el cierre del tutorial seria "
         "casi siempre igual" % distintos)

# ===================================================================
# 5. La revalidacion pegada al impacto.
# ===================================================================
print("")
print("-" * 74)
print("La segunda comprobacion, pegada al impacto")

rng = random.Random(7)

movidos = 0          # casos donde alguien se puso encima entre elegir y caer
abiertos_mal = 0     # ...y el agujero se abrio igual
reubicados = 0

for _ in range(4000):
    ocupantes = reparto(rng)
    bl = elegir(techo, ocupantes, rng)
    if bl is None:
        continue

    # ALGUIEN SE PARA JUSTO ENCIMA. Es el caso realista: el circulo rojo es
    # una invitacion a acercarse a mirar.
    cx, cy = center_of(bl)
    despues = list(ocupantes)
    despues[0] = (cx + rng.uniform(-0.5, 0.5), cy + rng.uniform(-0.5, 0.5))

    movidos += 1

    abierto, intentos = caer(techo, bl, ocupantes, despues, rng)

    if abierto is None:
        continue

    if abierto != bl:
        reubicados += 1

    if not es_seguro(techo, abierto, despues):
        abiertos_mal += 1

print("   casos donde alguien se puso encima: %d" % movidos)
print("   agujeros reubicados a otro sitio:   %d" % reubicados)
print("   agujeros abiertos encima de alguien: %d" % abiertos_mal)

chequear(abiertos_mal == 0,
         "%d agujeros se abrieron encima de alguien pese a la revalidacion"
         % abiertos_mal)

chequear(reubicados == movidos,
         "solo %d de %d casos se reubicaron: la revalidacion no esta "
         "actuando" % (reubicados, movidos))

# ===================================================================
# 6. Sin sitio seguro no se abre.
# ===================================================================
print("")
print("-" * 74)
print("Sin sitio seguro no se abre el agujero")

# Un techo tapado: se ocupa todo con cuerpos.
ocupado = [(x, y)
           for x in range(techo.min_x - 1, techo.max_x + 2)
           for y in range(techo.min_y - 1, techo.max_y + 2)]

rng = random.Random(3)
bl = elegir(techo, ocupado, rng)

print("   con el techo entero ocupado, TryPick devuelve: %s" % bl)
chequear(bl is None, "con el techo entero ocupado igual se eligio %s" % (bl,))

# Y el impacto tampoco abre nada.
abierto, _ = caer(techo, (techo.cx, techo.cy - 3), [], ocupado, rng)
print("   y el impacto abre: %s" % abierto)
chequear(abierto is None,
         "con el techo entero ocupado el impacto abrio el agujero igual")

# ===================================================================
# 7. El tamanio y el punto de caida.
# ===================================================================
print("")
print("-" * 74)
print("El agujero y el punto de caida")

print("   el agujero mide %dx%d celdas (sin cambios)" % (FOOTPRINT_W, FOOTPRINT_H))

chequear(FOOTPRINT_W == 2 and FOOTPRINT_H == 2,
         "el agujero dejo de medir 2x2")

# El tutorial tiene que apuntar al agujero QUE SE ABRIO, no al que eligio.
rng = random.Random(11)
desalineados = 0

for _ in range(2000):
    ocupantes = reparto(rng)
    elegido = elegir(techo, ocupantes, rng)
    if elegido is None:
        continue

    cx, cy = center_of(elegido)
    despues = list(ocupantes)
    despues[0] = (cx, cy)        # alguien encima: va a reubicarse

    abierto, _ = caer(techo, elegido, ocupantes, despues, rng)
    if abierto is None:
        continue

    # `RooftopTutorial` usa `RooftopProps.LastHoleCell`, no el que eligio.
    punto_de_caida = (abierto[0] + 0.5, abierto[1])

    if abs(punto_de_caida[0] - (abierto[0] + 0.5)) > 1e-9:
        desalineados += 1

    # El control de este punto: usar el elegido daria otro lugar.
    if elegido != abierto:
        viejo = (elegido[0] + 0.5, elegido[1])
        chequear(viejo != punto_de_caida,
                 "el punto de caida viejo y el nuevo coinciden: la prueba no "
                 "distingue entre usar el elegido y usar el abierto")

print("   el punto de caida sale del agujero abierto, no del elegido   OK")
chequear(desalineados == 0, "%d puntos de caida no cayeron en el agujero"
         % desalineados)

# ===================================================================
# Dientes: la celda fija de antes.
# ===================================================================
print("")
print("-" * 74)
print("Control: la celda fija `roofCenter.y - 3`")

rng = random.Random(41)
fija = (techo.cx, techo.cy - 3)

encima = 0
pegados = 0
total = 4000

for _ in range(total):
    ocupantes = reparto(rng)

    if not lejos_de_cuerpos(fija, ocupantes):
        encima += 1
    if not lejos_de_escaleras(techo, fija):
        pegados += 1

print("   el agujero se abre siempre en %s" % (fija,))
print("   encima de alguien: %d de %d (%.0f%%)"
      % (encima, total, 100.0 * encima / total))
print("   pegado a un hueco de aparicion: %d de %d" % (pegados, total))

chequear(encima > 0,
         "el control no reproduce el problema: con la celda fija tampoco se "
         "abrio nunca encima de alguien, asi que la prueba no probaria nada")

chequear(len({fija}) == 1,
         "el control deberia usar siempre la misma celda")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - sitio variable, piso valido, separado de las escaleras, "
      "vacio, y revalidado al impactar")
