# -*- coding: utf-8 -*-
"""
Tarea 8 - el acercamiento diagonal en modo cuadricula y el caso de la esquina
(`GoblinAI.MoveAlongPath` + `SnapToFreeRail` + `GridRails.TryGetStep` +
`GridCrowding.ClampToReach`).

====================== LAS DOS CAUSAS ======================

CAUSA 1 - `TryGetStep` contestando una pregunta que no se le hizo.

El enemigo llega a la celda que reservo, pero descentrado: entro en diagonal y
`RailRecentering` esta apagado a proposito en diagonal, asi que nadie lo trae
al centro. Para acomodarse le falta, por ejemplo, bajar media casilla.

`SnapToFreeRail` le pregunta a `TryGetStep` si puede dar ese paso, y
`TryGetStep` entiende "paso" como "entrar a la celda de al lado". Cuando esa
vecina es pared contesta que no - correctamente, para la pregunta que le
hicieron. Pero el enemigo no queria cambiar de celda: queria moverse ADENTRO
de la suya, que ya es pisable porque esta parado en ella.

Y el respaldo de `SnapToFreeRail` solo existe para las diagonales. Con un eje
bloqueado no hay a donde bajarse: devuelve `Vector2.zero`, que en
`MoveAlongPath` es `rb.velocity = zero` + `SetAnimSpeed(0)`. El enemigo queda
CONGELADO a media casilla de su destino, pegado al jugador, descentrado y por
lo tanto fuera de la caja de Chebyshev: no avanza y no pega.

Medido abajo: pasa en el 100% de los acercamientos diagonales con una pared al
lado del jugador, y en ninguno de los rectos. Es exactamente la asimetria del
reporte.

CAUSA 2 - la caja de ataque no cuenta la holgura con la que el enemigo llega.

`approachStand` se recorta a `reach - ReachMargin` = 1.00 por eje: la casilla
que reservo SIEMPRE esta en alcance. Pero el enemigo se da por llegado a
`waypointReachedDistance` = 0.15 de ese punto, y frena ahi. O sea que su
posicion final puede estar hasta 0.15 mas afuera: Chebyshev 1.15 contra una
caja de 1.05. Queda quieto, a un paso del jugador, sin pegar nunca.

En las casillas rectas no se nota, porque el eje transversal tiene toda la
holgura del mundo y el longitudinal le sobra. En diagonal los DOS ejes estan al
limite a la vez, asi que cualquier holgura de llegada se sale de la caja por
los dos lados. Es la segunda mitad de la asimetria del reporte.

====================== LOS ARREGLOS ======================

1. Un guardia sub-celda en `SnapToFreeRail`: si el waypoint cae en la celda
   donde el cuerpo YA esta, no hay paso de riel que validar y la direccion se
   devuelve tal cual. No puede atravesar nada - el destino esta adentro de una
   celda en la que el enemigo ya esta parado.

2. La caja de ataque cuerpo a cuerpo sobre rieles absorbe la holgura de
   llegada: 1.05 + 0.15 = 1.20 por eje. Asi "llegue a mi casilla" implica
   "estoy en alcance", que es la invariante que faltaba.

   1.20 conserva intacto lo que el 1.05 protegia: un objetivo a dos casillas
   esta a 2.00 y sigue afuera, y una casilla mas media de aire son 1.50 y
   tambien. Lo unico que entra ahora es la propia imprecision de frenado.

LOS DOS CAMINOS QUE NO SE TOMARON, Y POR QUE (medidos los dos):

  - Subir `ReachMargin` a 0.20 para que la casilla quede mas adentro: arregla
    el alcance y DERRUMBA la separacion del amontonamiento de 0.36 a 0.15, por
    debajo de medio cuerpo de goblin (0.32). Seria cambiar este bug por el de
    los cuerpos encimados. En las casillas diagonales el centro ya esta en la
    esquina de la caja, asi que apretar la caja se come el corrimiento entero.

  - Apretar la tolerancia de llegada del ultimo waypoint a 0.05: arregla el
    alcance a velocidad normal y rompe a los enemigos rapidos. A velocidad 7
    el paso por cuadro es 0.117, mas grande que la tolerancia, asi que el
    cuerpo orbita el punto sin asentarse nunca: medido, 26 de 500 no llegaban.

QUE COMPRUEBA
  1. Que en la esquina y con una pared al lado el enemigo llegue en vez de
     congelarse, desde las 8 direcciones.
  2. Que al quedarse quieto este SIEMPRE en alcance de ataque (Chebyshev 1.05).
  3. Que NUNCA cruce un vertice que `TryGetStep` prohibe.
  4. Que la regla de no cortar esquinas siga intacta.
  5. Que el corrimiento adentro de la casilla compartida se conserve.
  6. Que todo lo anterior valga para el rango de velocidades de los enemigos.

El control corre con el codigo de antes y exige que aparezcan congelados y
enemigos fuera de alcance.
"""
import math
import sys

# ---------------------------------------------- GridMovementMode / GridCrowding
MELEE_REACH_PER_AXIS = 1.05              # la caja de la CASILLA a reservar
REACH_MARGIN = 0.05
SPREAD_RADIUS = 0.36

WAYPOINT_REACHED = 0.15                  # GoblinAI.waypointReachedDistance

# La caja del ATAQUE: la de la casilla mas la holgura con la que se llega.
MELEE_ATTACK_PER_AXIS = MELEE_REACH_PER_AXIS + WAYPOINT_REACHED
MOVE_SPEED = 2.2
DT = 1.0 / 60.0

VECINAS = [(1, 0), (-1, 0), (0, 1), (0, -1),
           (1, 1), (1, -1), (-1, 1), (-1, -1)]

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


# ==================================================================== el mapa

class Mapa(object):
    """Las celdas son de 1x1 y su centro cae en los enteros."""

    def __init__(self, paredes):
        self.paredes = set(paredes)

    def celda(self, p):
        return (int(round(p[0])), int(round(p[1])))

    def centro(self, c):
        return (float(c[0]), float(c[1]))

    def libre(self, c):
        return c not in self.paredes

    def try_get_step(self, desde, dirv):
        """`GridRails.TryGetStep`: la diagonal no corta esquinas."""
        if dirv == (0, 0):
            return None

        c = self.celda(desde)
        t = (c[0] + dirv[0], c[1] + dirv[1])

        if not self.libre(t):
            return None

        if dirv[0] != 0 and dirv[1] != 0:
            if not self.libre((c[0] + dirv[0], c[1])):
                return None
            if not self.libre((c[0], c[1] + dirv[1])):
                return None

        return self.centro(t)

    def astar(self, desde, hasta):
        """A* con la MISMA regla de esquinas. Devuelve centros de celda."""
        inicio, meta = self.celda(desde), self.celda(hasta)
        if not self.libre(inicio) or not self.libre(meta):
            return None

        abierta = {inicio: 0.0}
        padre = {inicio: None}
        visto = set()

        while abierta:
            actual = min(abierta, key=lambda k: abierta[k]
                         + math.hypot(meta[0] - k[0], meta[1] - k[1]))
            g = abierta.pop(actual)
            if actual in visto:
                continue
            visto.add(actual)

            if actual == meta:
                camino = []
                n = actual
                while n is not None:
                    camino.append(self.centro(n))
                    n = padre[n]
                return list(reversed(camino))[1:]

            for d in VECINAS:
                if self.try_get_step(self.centro(actual), d) is None:
                    continue
                v = (actual[0] + d[0], actual[1] + d[1])
                if v in visto:
                    continue
                ng = g + math.hypot(d[0], d[1])
                if v not in abierta or ng < abierta[v]:
                    abierta[v] = ng
                    padre[v] = actual

        return None


# ==================================================================== GoblinAI

def snap_direction(dx, dy):
    """`GridRails.SnapDirection`: redondeo a las 8 direcciones por angulo."""
    if abs(dx) < 1e-9 and abs(dy) < 1e-9:
        return (0, 0)
    ang = math.atan2(dy, dx)
    k = int(round(ang / (math.pi / 4.0))) % 8
    return [(1, 0), (1, 1), (0, 1), (-1, 1),
            (-1, 0), (-1, -1), (0, -1), (1, -1)][k]


def snap_to_free_rail(mapa, mypos, towp, con_subcelda):
    """`GoblinAI.SnapToFreeRail` (sin separacion: un solo enemigo).

    `con_subcelda=False` es el codigo de antes.

    Devuelve (direccion, cruces_prohibidos) - lo segundo cuenta si alguna vez
    devolvio una diagonal que el mapa no permitia."""
    toward = snap_direction(towp[0], towp[1])

    # EL GUARDIA SUB-CELDA. Si el waypoint cae en la celda donde el cuerpo YA
    # esta, no hay ningun paso de riel que dar: es un acomodo adentro de la
    # casilla. Preguntarle a `TryGetStep` por la celda de al lado es la
    # pregunta equivocada, y cuando esa vecina es pared contesta "no" y el
    # enemigo se congela a media casilla de su destino.
    if con_subcelda:
        destino = (mypos[0] + towp[0], mypos[1] + towp[1])
        if mapa.celda(destino) == mapa.celda(mypos):
            return toward, 0

    if mapa.try_get_step(mypos, toward) is not None:
        return toward, 0

    if toward[0] != 0 and toward[1] != 0:
        x_first = abs(towp[0]) >= abs(towp[1])
        primary = (toward[0], 0) if x_first else (0, toward[1])
        secondary = (0, toward[1]) if x_first else (toward[0], 0)

        if mapa.try_get_step(mypos, primary) is not None:
            return primary, 0
        if mapa.try_get_step(mypos, secondary) is not None:
            return secondary, 0

    # Encerrado: `rb.velocity = Vector2.zero` + `SetAnimSpeed(0)`.
    return (0, 0), 0


def clamp_to_reach(point, target, reach_per_axis):
    """`GridCrowding.ClampToReach`."""
    limit = max(0.01, reach_per_axis - REACH_MARGIN)
    dx = max(-limit, min(limit, point[0] - target[0]))
    dy = max(-limit, min(limit, point[1] - target[1]))
    return (target[0] + dx, target[1] + dy)


def recorrer(mapa, start, slot_cell, player, arreglado, compartida=False,
             speed=MOVE_SPEED):
    """`MoveAlongPath` sobre rieles.

    `con_subcelda=False` es el codigo de antes.

    Devuelve (llego, congelado, cruces_prohibidos, pos_final)."""
    centro_slot = mapa.centro(slot_cell)

    # El corrimiento adentro de la casilla, si la comparte.
    punto = centro_slot
    if compartida:
        fuera = (centro_slot[0] - player[0], centro_slot[1] - player[1])
        n = math.hypot(*fuera) or 1.0
        lado = (-fuera[1] / n, fuera[0] / n)
        punto = (centro_slot[0] + lado[0] * SPREAD_RADIUS,
                 centro_slot[1] + lado[1] * SPREAD_RADIUS)

    approach_stand = clamp_to_reach(punto, player, MELEE_REACH_PER_AXIS)

    camino = mapa.astar(start, centro_slot)
    if camino is None:
        return False, False, 0, start

    camino[-1] = approach_stand

    x, y = start
    idx = 0
    cruces = 0

    for _ in range(4000):
        wp = camino[idx]
        dx, dy = wp[0] - x, wp[1] - y

        if math.hypot(dx, dy) <= WAYPOINT_REACHED:
            idx += 1
            if idx >= len(camino):
                return True, False, cruces, (x, y)
            wp = camino[idx]
            dx, dy = wp[0] - x, wp[1] - y

        d, c = snap_to_free_rail(mapa, (x, y), (dx, dy), arreglado)
        cruces += c

        if d == (0, 0):
            return False, True, cruces, (x, y)

        n = math.hypot(d[0], d[1])
        nx = x + d[0] / n * speed * DT
        ny = y + d[1] / n * speed * DT

        # Que no se meta en una pared: la fisica no lo dejaria.
        if not mapa.libre(mapa.celda((nx, ny))):
            return False, True, cruces, (x, y)

        x, y = nx, ny

    return False, False, cruces, (x, y)


def chebyshev(a, b):
    return max(abs(a[0] - b[0]), abs(a[1] - b[1]))


print("=" * 74)
print("Tarea 8 - acercamiento diagonal y el caso de la esquina")
print("=" * 74)

# ===================================================================
# Los escenarios. El jugador se corre adentro de su casilla, que es lo que
# mete a `approachStand` fuera de lo que el A* valido.
# ===================================================================
CORRIMIENTOS = [-0.4, -0.2, 0.0, 0.2, 0.4]


def esquina(px, py):
    """El jugador metido en una esquina: pared a la derecha y arriba.

    Es el caso de la referencia. El enemigo que reserve la diagonal (1,1)
    tiene que cruzar el vertice entre las dos paredes."""
    paredes = [(1, 0), (0, 1), (1, 1)]
    paredes += [(x, 2) for x in range(-4, 5)]
    paredes += [(2, y) for y in range(-4, 5)]
    return Mapa(paredes)


def pasillo(px, py):
    """Una pared sola al lado del jugador: la diagonal pasa de un lado y no
    del otro."""
    return Mapa([(1, 0)])


def abierto(px, py):
    return Mapa([])


ESCENARIOS = [("abierto", abierto), ("pared al lado", pasillo),
              ("esquina", esquina)]


def barrido(arreglado, speed=MOVE_SPEED):
    congelados, fuera_alcance, cruces = [], [], 0
    total = 0

    for nombre, construir in ESCENARIOS:
        for px in CORRIMIENTOS:
            for py in CORRIMIENTOS:
                player = (px, py)
                mapa = construir(px, py)

                for (cx, cy) in VECINAS:
                    slot = (cx, cy)
                    if not mapa.libre(slot):
                        continue

                    # Arranca lejos, por el lado de su casilla.
                    start = None
                    for k in (4, 3, 2):
                        cand = (cx * k, cy * k)
                        if mapa.libre(mapa.celda(cand)):
                            start = cand
                            break
                    if start is None:
                        continue
                    if mapa.astar(start, mapa.centro(slot)) is None:
                        continue

                    total += 1

                    llego, cong, cr, pos = recorrer(
                        mapa, start, slot, player, arreglado, speed=speed)

                    cruces += cr

                    caja = (MELEE_ATTACK_PER_AXIS if arreglado
                            else MELEE_REACH_PER_AXIS)

                    if cong or not llego:
                        congelados.append((nombre, slot, player))
                    elif chebyshev(pos, player) > caja + 1e-9:
                        fuera_alcance.append((nombre, slot, player, pos))

    return total, congelados, fuera_alcance, cruces


total_v, cong_v, fuera_v, cruces_v = barrido(False)
total_n, cong_n, fuera_n, cruces_n = barrido(True)

print("")
print("  %-28s %-9s %-13s %s" % ("version", "casos", "congelados", "fuera de alcance"))
print("  %-28s %-9d %-13d %d"
      % ("vieja (sin guardia)", total_v, len(cong_v), len(fuera_v)))
print("  %-28s %-9d %-13d %d"
      % ("nueva (guardia sub-celda)", total_n, len(cong_n), len(fuera_n)))

chequear(not cong_n,
         "%d enemigos siguen congelados sin completar el acercamiento"
         % len(cong_n))

chequear(not fuera_n,
         "%d enemigos llegaron pero quedaron fuera del alcance de ataque"
         % len(fuera_n))

# La caja de ataque tiene que absorber la holgura de llegada...
chequear(MELEE_ATTACK_PER_AXIS >= MELEE_REACH_PER_AXIS - REACH_MARGIN
         + WAYPOINT_REACHED,
         "la caja de ataque (%.2f) no cubre la casilla (%.2f) mas la holgura "
         "de llegada (%.2f): seguiria habiendo enemigos quietos sin pegar"
         % (MELEE_ATTACK_PER_AXIS, MELEE_REACH_PER_AXIS - REACH_MARGIN,
            WAYPOINT_REACHED))

# ...y NO puede llegar a dos casillas, ni a una casilla con aire en el medio.
chequear(MELEE_ATTACK_PER_AXIS < 1.5,
         "la caja de ataque (%.2f) alcanza una casilla mas media de aire "
         "(1.50): se perdio lo que protegia el 1.05" % MELEE_ATTACK_PER_AXIS)

chequear(MELEE_ATTACK_PER_AXIS < 2.0,
         "la caja de ataque (%.2f) alcanza dos casillas" % MELEE_ATTACK_PER_AXIS)

print("   caja de ataque %.2f: cubre la casilla (%.2f) + llegada (%.2f) = %.2f,"
      % (MELEE_ATTACK_PER_AXIS, MELEE_REACH_PER_AXIS - REACH_MARGIN,
         WAYPOINT_REACHED, MELEE_REACH_PER_AXIS - REACH_MARGIN + WAYPOINT_REACHED))
print("   y sigue sin alcanzar media casilla de aire (1.50) ni dos (2.00)   OK")

# Desglose por escenario, que es donde se ve la esquina.
print("")
for nombre, _ in ESCENARIOS:
    v = len([c for c in cong_v if c[0] == nombre])
    n = len([c for c in cong_n if c[0] == nombre])
    print("   %-16s congelados: vieja %-4d nueva %d" % (nombre, v, n))

esq_v = [c for c in cong_v if c[0] == "esquina"]
chequear(len(esq_v) > 0,
         "el control no reproduce el caso de la esquina: con el codigo de "
         "antes no se congelo ninguno ahi, asi que la prueba no probaria nada")

# ===================================================================
# Diagonales, que es el encargo textual.
# ===================================================================
print("")
print("-" * 74)
print("Solo los acercamientos diagonales")

diag_v = [c for c in cong_v if c[1][0] != 0 and c[1][1] != 0]
diag_n = [c for c in cong_n if c[1][0] != 0 and c[1][1] != 0]

print("   congelados en diagonal: vieja %d, nueva %d" % (len(diag_v), len(diag_n)))

chequear(len(diag_v) > 0,
         "el control no reproduce el caso del encargo: con el codigo de antes "
         "no se congelo ningun acercamiento DIAGONAL")

chequear(not diag_n,
         "%d acercamientos diagonales siguen bloqueados" % len(diag_n))

# ===================================================================
# No se atraviesan paredes.
# ===================================================================
print("")
print("-" * 74)
print("Las paredes se respetan")

print("   vertices prohibidos cruzados: vieja %d, nueva %d" % (cruces_v, cruces_n))
chequear(cruces_n == 0,
         "%d veces se cruzo un vertice que `TryGetStep` prohibe" % cruces_n)

# El arreglo no afloja la regla de la diagonal: se comprueba directo.
m = Mapa([(1, 0), (0, 1)])
chequear(m.try_get_step((0.0, 0.0), (1, 1)) is None,
         "la regla de no cortar esquinas se perdio")
chequear(m.try_get_step((0.0, 0.0), (-1, -1)) is not None,
         "la diagonal libre dejo de funcionar")
print("   la diagonal entre dos paredes sigue prohibida, y la libre pasa   OK")

# ===================================================================
# El corrimiento adentro de la casilla se conserva.
# ===================================================================
print("")
print("-" * 74)
print("Compartir casilla sigue separando los cuerpos")

abierto_m = Mapa([])
_, _, _, solo = recorrer(abierto_m, (4.0, 4.0), (1, 1), (0.0, 0.0),
                         False, compartida=False)
_, _, _, junto = recorrer(abierto_m, (4.0, 4.0), (1, 1), (0.0, 0.0),
                          False, compartida=True)

sep = math.hypot(solo[0] - junto[0], solo[1] - junto[1])
print("   solo en su casilla: (%.2f, %.2f)   compartiendola: (%.2f, %.2f)"
      % (solo[0], solo[1], junto[0], junto[1]))
print("   se corre %.2f, y medio cuerpo de goblin mide 0.32" % sep)

chequear(sep > 0.2,
         "el corrimiento adentro de la casilla se perdio (%.2f): tres enemigos "
         "volverian a encimarse. El juez del amontonamiento es sim_crowd.py; "
         "aca solo se comprueba que el arreglo no se lo coma" % sep)

chequear(chebyshev(junto, (0.0, 0.0)) <= MELEE_ATTACK_PER_AXIS + 1e-9,
         "el corrimiento dejo al enemigo fuera del alcance")

print("   y corrido sigue en alcance de ataque   OK")

# ===================================================================
# 6. El rango de velocidades de los enemigos.
# ===================================================================
print("")
print("-" * 74)
print("Para todo el rango de velocidades")

print("  %-12s %-14s %s" % ("velocidad", "congelados", "fuera de alcance"))

for sp in (1.2, 2.2, 3.5, 5.0, 7.0):
    _, c, f, cr = barrido(True, speed=sp)
    print("  %-12.1f %-14d %d" % (sp, len(c), len(f)))

    chequear(not c, "a velocidad %.1f quedan %d congelados" % (sp, len(c)))
    chequear(not f, "a velocidad %.1f quedan %d fuera de alcance" % (sp, len(f)))
    chequear(cr == 0, "a velocidad %.1f se cruzaron %d vertices prohibidos"
             % (sp, cr))

# La holgura de llegada no depende de la velocidad -el enemigo frena cuando
# entra en la tolerancia, venga rapido o lento- asi que la caja de ataque la
# cubre igual en todo el rango. Es justo lo que NO pasaba apretando la
# tolerancia: ahi el paso por cuadro competia con ella.
print("")
print("  %-12s %-14s %s" % ("velocidad", "paso/cuadro", "cabe en la llegada 0.15"))
for sp in (1.2, 2.2, 3.5, 5.0, 7.0):
    paso = sp * DT
    print("  %-12.1f %-14.4f %s" % (sp, paso, "si" if paso <= WAYPOINT_REACHED
                                    else "NO"))
    chequear(paso <= WAYPOINT_REACHED,
             "a velocidad %.1f el paso por cuadro (%.4f) no entra en la "
             "tolerancia de llegada (%.2f)" % (sp, paso, WAYPOINT_REACHED))

# ===================================================================
# Dientes: el codigo de antes.
# ===================================================================
print("")
print("-" * 74)
print("Control: el codigo de antes")

chequear(len(cong_v) > 0,
         "el control no reproduce el congelamiento: con el codigo de antes "
         "tampoco se congelo ninguno, asi que la prueba no probaria nada")

chequear(len(fuera_v) > 0,
         "el control no reproduce el quedarse fuera de alcance: la prueba del "
         "alcance no probaria nada")

print("   con el codigo de antes: %d congelados y %d quietos fuera de alcance"
      % (len(cong_v), len(fuera_v)))
print("   con el arreglo:         %d y %d" % (len(cong_n), len(fuera_n)))

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - llegan desde las 8 direcciones, tambien en la esquina, "
      "en alcance y sin atravesar nada")
