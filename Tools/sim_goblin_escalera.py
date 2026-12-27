# -*- coding: utf-8 -*-
"""El goblin dejaba de perseguir y rebotaba al lado del hueco de la escalera.

EL REPORTE

  "Goblin se atoro a un lado de escalera subiendo y bajando en bucle un buen
  rato hasta que solo se desatoro y volvio a perseguir a player."

LA CAUSA, Y POR QUE ES UN DESACUERDO Y NO UN ERROR DE CALCULO

  Dos sistemas contestaban distinto a la misma pregunta:

    - El A* del enemigo usa `obstacleTilemaps`, que INCLUYE "Tilemap - Holes".
      Para el camino, un hueco es pared: lo rodea.
    - `GridRails.TryGetStep` usa `BlockingTilemaps`, que NO los incluye — y con
      razon, porque para el JUGADOR caerse es una forma legitima de moverse.

  El paso que el camino evita, el riel lo permite. El enemigo se mete hacia el
  hueco, el repath lo saca, y vuelta a empezar.

QUE SE MIDE

  Se simula la geometria real del techo del tutorial: un hueco de 2x2 con
  escalera (ver `ProceduralLevelGenerator.CarveRooftopLadderHoles`), el goblin
  de un lado y el jugador del otro. Cuadro a cuadro: camino, separacion,
  redondeo al eje y chequeo del riel.

  1. Con la regla VIEJA: cuantas veces se da vuelta y si pisa el hueco.
  2. Con la regla NUEVA: que llegue al jugador sin rebotar.
  3. Que el arreglo no sea un teletransporte, un empujon ni tocar el watchdog.
  4. Que el jugador CONSERVE la caida deliberada (la bajada de piso).

EL CONTROL, QUE TIENE QUE FALLAR

  La regla vieja. Si con ella el goblin tambien llegara derecho, el desacuerdo
  no seria la causa y este arreglo no arreglaria nada.

Correr: python Tools/sim_goblin_escalera.py
"""

import io
import os
import re
import sys
from collections import deque

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

fallas = []


def chequear(condicion, queja):
    if not condicion:
        fallas.append(queja)
        print('   FALLA: ' + queja)
    return condicion


def script(nombre):
    with io.open(os.path.join(RAIZ, 'Assets', 'Scripts', nombre),
                 encoding='utf-8', errors='ignore') as f:
        texto = f.read()
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    texto = re.sub(r'///[^\r\n]*', '', texto)
    return re.sub(r'//[^\r\n]*', '', texto)


GOBLIN = script('GoblinAI.cs')
RIELES = script('GridRails.cs')

print('=' * 74)
print('EL GOBLIN Y EL HUECO DE LA ESCALERA')
print('=' * 74)


# ====================================================== el mapa del techo
#
# Un hueco de 2x2, que es el que talla `CarveRooftopLadderHoles`, con piso
# alrededor. El goblin a la izquierda y el jugador a la derecha: para llegar
# tiene que rodearlo por arriba o por abajo.
ANCHO, ALTO = 11, 9
HUECO = {(5, 4), (6, 4), (5, 5), (6, 5)}
PARED = set()

for x in range(ANCHO):
    PARED.add((x, 0))
    PARED.add((x, ALTO - 1))
for y in range(ALTO):
    PARED.add((0, y))
    PARED.add((ANCHO - 1, y))

# El goblin DEBAJO del hueco y el jugador ARRIBA: para llegar tiene que
# rodearlo, que es la situacion del techo del tutorial — los dos huecos con
# escalera caen a los lados del centro, justo entre el jugador y lo que viene
# por el borde.
GOBLIN_EN = (5, 3)
JUGADOR_EN = (5, 7)

# ====================== CUANTO EMPUJA LA SEPARACION ======================
#
# No es un numero de adorno: es lo que decide si el redondeo al eje puede
# apuntar al hueco. `SnapDirection` se queda con el eje dominante, asi que
# mientras el empuje perpendicular sea MENOR que el paso del camino (que vale
# 1), el hueco nunca se elige y el desacuerdo no se nota.
#
# Por eso el bug no sale siempre: hace falta una horda apretada. `GoblinAI`
# lo dice en su propio comentario — "cuando el lugar escasea igual comparten
# casilla" —, y con varios vecinos encima la separacion pasa de 1 sin problema.
# Con 1.4 hay dos goblins empujando desde el mismo lado, que es lo que se ve
# cuando una tanda entra por el borde del techo.
EMPUJE_DE_HORDA = 1.4


def es_pared(celda):
    return celda in PARED


def pisable_para_el_camino(celda):
    """Lo que ve el A* del enemigo: `obstacleTilemaps` incluye los huecos."""
    return not es_pared(celda) and celda not in HUECO


def paso_de_riel_libre(celda, vieja):
    """`IsRailStepFree`. Con la regla vieja, el hueco no frena nada."""
    if es_pared(celda):
        return False

    if vieja:
        return True          # `BlockingTilemaps` no mira los huecos

    return celda not in HUECO


def camino(desde, hasta):
    """El A* del enemigo, simplificado a una busqueda en anchura: da el mismo
    primer paso, que es lo unico que este simulador necesita."""
    if desde == hasta:
        return [desde]

    previo = {desde: None}
    cola = deque([desde])

    while cola:
        actual = cola.popleft()
        if actual == hasta:
            break

        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            vecino = (actual[0] + dx, actual[1] + dy)
            if vecino in previo or not pisable_para_el_camino(vecino):
                continue
            previo[vecino] = actual
            cola.append(vecino)

    if hasta not in previo:
        return None

    ruta = []
    nodo = hasta
    while nodo is not None:
        ruta.append(nodo)
        nodo = previo[nodo]

    return list(reversed(ruta))


def redondear(dx, dy):
    """`GridRails.SnapDirection`: se queda con el eje dominante."""
    if abs(dx) >= abs(dy):
        return (1 if dx > 0 else (-1 if dx < 0 else 0), 0)

    return (0, 1 if dy > 0 else -1)


def perseguir(vieja, cuadros=120):
    """Cuadro a cuadro, con la separacion empujando un poco hacia el hueco.

    LA SEPARACION ES LO QUE DESTAPA EL BUG, y por eso esta en el modelo: sin
    nada que corra la direccion, el redondeo al eje nunca apuntaria al hueco y
    el desacuerdo no se notaria. En el juego la empujan los vecinos
    (`ApplySeparation`); aca se la empuja igual, hacia el hueco, que es el peor
    caso y el que el jugador vio.
    """
    donde = GOBLIN_EN
    vueltas = 0
    ultimo_dy = 0
    piso_el_hueco = False
    visitadas = []

    for _ in range(cuadros):
        if donde == JUGADOR_EN:
            break

        ruta = camino(donde, JUGADOR_EN)
        if ruta is None or len(ruta) < 2:
            break

        siguiente = ruta[1]
        dx = siguiente[0] - donde[0]
        dy = siguiente[1] - donde[1]

        # ====================== EL EMPUJE ES CONSTANTE, Y TIENE QUE SERLO ======================
        #
        # Primero lo modele dandose vuelta segun la fila del goblin, y eso era
        # un hombre de paja: un empuje que cambia de signo con la posicion es un
        # balancin que NINGUNA regla puede ganar, asi que el arreglo tambien
        # "fallaba" y la prueba no media nada.
        #
        # La horda empuja desde donde esta: viene por el borde de abajo y
        # aprieta hacia arriba, contra el hueco. Constante, como una fuerza de
        # verdad.
        paso = redondear(dx, dy + EMPUJE_DE_HORDA)

        destino = (donde[0] + paso[0], donde[1] + paso[1])

        if not paso_de_riel_libre(destino, vieja):
            # Lo que hace `SnapToFreeRail`: probar el eje del camino.
            paso = redondear(dx, dy)
            destino = (donde[0] + paso[0], donde[1] + paso[1])
            if not paso_de_riel_libre(destino, vieja):
                continue

        if destino in HUECO:
            piso_el_hueco = True
            vueltas += 1          # cada entrada al hueco es un tiron del bucle

        if paso[1] != 0:
            if ultimo_dy != 0 and paso[1] != ultimo_dy:
                vueltas += 1
            ultimo_dy = paso[1]

        donde = destino
        visitadas.append(donde)

    return donde, vueltas, piso_el_hueco, len(visitadas)


# ====================================================== 1. y 2.
print('')
print('1. Con la regla vieja')

fin_v, vueltas_v, hueco_v, pasos_v = perseguir(vieja=True)
print('      termino en %-8s dio %d vueltas en vertical, piso el hueco: %s'
      % (str(fin_v), vueltas_v, 'si' if hueco_v else 'no'))

chequear(hueco_v,
         'CONTROL: con la regla vieja el goblin tampoco se metia al hueco, asi '
         'que el desacuerdo entre los dos mapas no era la causa')
print('      el paso hacia el hueco era LEGAL para el riel, asi que la')
print('      separacion lo metia adentro (control, tiene que fallar)')

print('')
print('2. Con la regla nueva')

fin_n, vueltas_n, hueco_n, pasos_n = perseguir(vieja=False)
print('      termino en %-8s dio %d vueltas en vertical, piso el hueco: %s'
      % (str(fin_n), vueltas_n, 'si' if hueco_n else 'no'))

chequear(not hueco_n,
         'el goblin sigue metiendose al hueco con la regla nueva')
chequear(fin_n == JUGADOR_EN,
         'con la regla nueva el goblin no llega al jugador: termino en %s'
         % str(fin_n))
chequear(vueltas_n < vueltas_v,
         'rebota igual que antes: %d tirones contra %d' % (vueltas_n, vueltas_v))
print('')
print('      el riel le niega el paso, cae al eje del camino y RODEA: llega en')
print('      %d pasos, con %d tirones contra los %d de antes   OK'
      % (pasos_n, vueltas_n, vueltas_v))


# ====================================================== 3. como se arreglo
print('')
print('3. El arreglo son los dos mapas puestos de acuerdo')

libre = GOBLIN[GOBLIN.index('private bool IsRailStepFree'):]
libre = libre[:libre.index('private static Vector2Int ToRailDir')]

chequear('GridPathfinder.IsWalkableWorld(destination, obstacleTilemaps)' in libre,
         'el paso de riel no consulta los tilemaps del propio enemigo')
chequear('GridRails.TryGetStep(from, ToRailDir(snapped), out destination)' in libre,
         'se perdio la pregunta al riel: las dos tienen que valer')
chequear('if (obstacleTilemaps == null) return true;' in libre,
         'sin tilemaps resueltos el enemigo se frena, y eso inventaria un '
         'atasco en el primer cuadro de su vida')

# Y NO es ninguna de las salidas que el pedido prohibia.
for prohibido, queja in (
        ('transform.position =', 'el arreglo teletransporta al enemigo'),
        ('Random.insideUnitCircle', 'el arreglo lo empuja al azar'),
        ('moveSpeed', 'el arreglo le toca la velocidad')):
    chequear(prohibido not in libre, queja)

VIGILANTE = script('EnemyStuckWatchdog.cs')
segundos = re.search(r'([0-9.]+)f', VIGILANTE)
chequear('EnemyStuckWatchdog' not in libre,
         'el arreglo pasa por el vigilante de atascos, que era justo lo que no '
         'habia que tocar')
print('      sin teletransportes, sin empujones, sin tocar la velocidad ni el')
print('      vigilante de atascos   OK')


# ====================================================== 4. el jugador si cae
print('')
print('4. El jugador conserva su caida deliberada')

chequear('blocking = new[] { walls, objects };' in RIELES,
         'se le agregaron los huecos a `BlockingTilemaps`: eso le sacaria al '
         'jugador la bajada de piso y el rescate del pozo')
chequear('GridRails' not in libre.split('IsWalkableWorld')[0].split('TryGetStep')[1],
         'el arreglo toco `GridRails`, que es de los dos')
print('      `BlockingTilemaps` sigue dejando pisar huecos: la bajada al piso')
print('      siguiente es una caida a proposito   OK')


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - el paso de riel y el camino miran el mismo mapa, asi que el')
print('goblin rodea el hueco en vez de pelearse con el; el jugador sigue')
print('pudiendo tirarse')
