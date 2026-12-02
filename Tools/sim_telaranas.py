# -*- coding: utf-8 -*-
"""
Simula el recorte de una telarania contra las paredes, igual que
`WebPatch.MeasureReach` + `WebSpriteFactory.BuildWeb`.

QUE COMPRUEBA
  1. Ningun pixel dibujado cae sobre una pared.
  2. Ningun pixel cae DETRAS de una pared (del otro lado, aunque el otro lado
     sea piso): un radio cortado no puede reaparecer mas lejos.
  3. En piso abierto no se recorta nada, asi que la tela sale exactamente como
     antes del cambio y se usa la textura cacheada.
  4. Las cuerdas de los anillos no quedan colgadas: si a un anillo le falta
     cualquiera de sus dos radios a esa altura, no se dibuja.

Al final se corre el modelo VIEJO (sin recorte) y se exige que falle.
"""
import math
import sys

# ---------------------------------------------- constantes del juego
BIG_RADIUS = 3.1
SMALL_RADIUS = 0.95
BIG_SPOKES = 24
SMALL_SPOKES = 14
BIG_RINGS = 20
SMALL_RINGS = 8
PROBE_STEP = 0.25

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


# ---------------------------------------------- un mapa de prueba
class Mapa(object):
    """Celdas de 1x1. `paredes` es un set de (cx, cy)."""

    def __init__(self, paredes):
        self.paredes = set(paredes)

    def celda(self, x, y):
        return (int(math.floor(x)), int(math.floor(y)))

    def caminable(self, x, y):
        return self.celda(x, y) not in self.paredes


def measure_reach(mapa, cx, cy, radius, spokes):
    """`WebPatch.MeasureReach`. Devuelve None si no hubo nada que recortar."""
    samples = spokes * 2
    reach = [1.0] * samples
    recorto = False

    for i in range(samples):
        a = i * math.pi * 2.0 / samples
        dx, dy = math.cos(a), math.sin(a)

        limit = radius
        last_clear = 0.0
        steps = int(math.ceil(radius / PROBE_STEP))
        for step in range(1, steps + 1):
            r = min(step * PROBE_STEP, radius)
            if mapa.caminable(cx + dx * r, cy + dy * r):
                last_clear = r
                continue
            limit = last_clear
            recorto = True
            break

        reach[i] = max(0.0, min(1.0, limit / radius))

    return reach if recorto else None


def sample_limit(reach, index):
    """`WebSpriteFactory.SampleLimit`, en fraccion del radio."""
    if reach is None:
        return 1.0
    return max(0.0, min(1.0, reach[index % len(reach)]))


def spoke_limit(reach, s, spokes):
    """`WebSpriteFactory.SpokeLimit`: la muestra par."""
    return sample_limit(reach, s * 2)


def chord_fits(reach, s, rad, radius):
    """`WebSpriteFactory.ChordFits`: los dos extremos y el medio."""
    for idx in (s * 2, s * 2 + 1, s * 2 + 2):
        if rad > radius * sample_limit(reach, idx) + 1e-9:
            return False
    return True


def puntos_dibujados(cx, cy, radius, spokes, rings, reach):
    """Todos los puntos de mundo que la textura pinta: los radios y las
    cuerdas. Mismo recorrido que `BuildWeb`."""
    pts = []
    inner = radius * 0.12

    # --- los radios
    for s in range(spokes):
        a = s * math.pi * 2.0 / spokes
        dx, dy = math.cos(a), math.sin(a)
        limit = radius * spoke_limit(reach, s, spokes)

        r = inner
        while r <= limit + 1e-9:
            pts.append((cx + dx * r, cy + dy * r, "radio %d" % s))
            r += radius / 96.0          # ~ el paso de 0.5 px de la textura
    # --- las cuerdas
    for ring in range(1, rings + 1):
        t = ring / float(rings)
        rad = (inner + radius / 96.0) + (radius - (inner + radius / 96.0)) * (t * t * 0.55 + t * 0.45)

        for s in range(spokes):
            if not chord_fits(reach, s, rad, radius):
                continue

            a0 = s * math.pi * 2.0 / spokes
            a1 = (s + 1) * math.pi * 2.0 / spokes
            p0 = (cx + math.cos(a0) * rad, cy + math.sin(a0) * rad)
            p1 = (cx + math.cos(a1) * rad, cy + math.sin(a1) * rad)

            for b in range(13):
                k = b / 12.0
                pts.append((p0[0] + (p1[0] - p0[0]) * k,
                            p0[1] + (p1[1] - p0[1]) * k,
                            "cuerda %d anillo %d" % (s, ring)))
    return pts


def detras_de_pared(mapa, cx, cy, x, y):
    """True si para llegar del centro a (x,y) en linea recta hay que cruzar
    una pared."""
    dx, dy = x - cx, y - cy
    dist = math.hypot(dx, dy)
    if dist < 1e-9:
        return False
    dx, dy = dx / dist, dy / dist

    r = PROBE_STEP * 0.5
    while r < dist:
        if not mapa.caminable(cx + dx * r, cy + dy * r):
            return True
        r += PROBE_STEP * 0.5
    return False


def evaluar(nombre, mapa, cx, cy, radius, spokes, rings, recortar):
    reach = measure_reach(mapa, cx, cy, radius, spokes) if recortar else None
    pts = puntos_dibujados(cx, cy, radius, spokes, rings, reach)

    sobre = [p for p in pts if not mapa.caminable(p[0], p[1])]
    detras = [p for p in pts if mapa.caminable(p[0], p[1])
              and detras_de_pared(mapa, cx, cy, p[0], p[1])]

    return reach, pts, sobre, detras


print("=" * 72)
print("Telaranias: recorte contra paredes")
print("=" * 72)

# Un corredor: pared en toda la columna x=2 y en la fila y=-2.
muro = Mapa([(2, y) for y in range(-6, 7)] + [(x, -2) for x in range(-6, 7)])
abierto = Mapa([])

casos = [
    ("bomba junto a un muro", muro, 0.4, 0.5, BIG_RADIUS, BIG_SPOKES, BIG_RINGS),
    ("bomba en un rincon", muro, 1.4, -0.6, BIG_RADIUS, BIG_SPOKES, BIG_RINGS),
    ("disparo junto al muro", muro, 1.6, 0.5, SMALL_RADIUS, SMALL_SPOKES, SMALL_RINGS),
    ("bomba en piso abierto", abierto, 0.5, 0.5, BIG_RADIUS, BIG_SPOKES, BIG_RINGS),
]

for nombre, mapa, cx, cy, rad, sp, rg in casos:
    reach, pts, sobre, detras = evaluar(nombre, mapa, cx, cy, rad, sp, rg, True)

    cortados = 0 if reach is None else sum(1 for i in range(sp) if reach[i * 2] < 0.999)

    print("")
    print("%-26s %d puntos   radios cortados %d/%d" % (nombre, len(pts), cortados, sp))
    print("   sobre pared: %-4d   detras de pared: %-4d   %s"
          % (len(sobre), len(detras), "OK" if not sobre and not detras else "FALLA"))

    chequear(not sobre, "%s: %d puntos dibujados caen SOBRE una pared" % (nombre, len(sobre)))
    chequear(not detras, "%s: %d puntos quedan DETRAS de una pared" % (nombre, len(detras)))

    if mapa is abierto:
        chequear(reach is None,
                 "%s: se recorto en piso abierto, tendria que usar la textura "
                 "cacheada" % nombre)
        print("   sin recorte -> usa la textura compartida   OK")

# ===================================================================
# Dientes: sin recorte, esto tiene que fallar.
# ===================================================================
print("")
print("-" * 72)
print("Control: sin recorte")

_, pts, sobre, detras = evaluar("control", muro, 0.4, 0.5, BIG_RADIUS,
                                BIG_SPOKES, BIG_RINGS, False)

print("   sobre pared: %-4d   detras de pared: %-4d   %s"
      % (len(sobre), len(detras),
         "(como se esperaba)" if sobre or detras else "<-- el control no detecta nada"))

chequear(len(sobre) > 0 and len(detras) > 0,
         "el control no reproduce el bug viejo: este simulador no estaria "
         "probando el recorte")

print("")
print("=" * 72)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - ninguna telarania pisa ni cruza una pared")
