# -*- coding: utf-8 -*-
"""
Simula el vuelo de una flecha contra una pared, igual que `Arrow.Update` +
`Arrow.CheckWallAhead` + `Arrow.HitWall`.

QUE COMPRUEBA
  1. Ninguna flecha termina del otro lado de una pared, a NINGUNA velocidad ni
     con ningun paso de cuadro. Es el caso que el modelo viejo —que miraba solo
     la posicion del cuadro— dejaba pasar: a 60 cuadros por segundo y 18
     unidades por segundo, entre dos cuadros hay 0.3 de recorrido... pero con
     caida de cuadros o flechas mas rapidas el salto supera la celda y la pared
     queda ENTRE las dos muestras.
  2. La flecha se detiene CONTRA el muro, nunca adentro.
  3. Pierde todo el impulso: despues del impacto no avanza ni un poco mas en la
     direccion de vuelo.
  4. Queda apuntando al reves.
  5. La de Luz sigue reventando en la pared en vez de caerse, y una flecha que
     no toca ninguna pared sigue aterrizando por alcance como siempre.

Al final se corre el modelo VIEJO y se exige que falle.
"""
import math
import sys

CELL = 1.0
WALL_PROBE_STEP = 0.5          # Arrow.WallProbeStep

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


class Mapa(object):
    def __init__(self, paredes):
        self.paredes = set(paredes)

    def bloqueado(self, x, y):
        """`LavaTerrain.IsBlocked`: la celda que contiene el punto."""
        return (int(math.floor(x)), int(math.floor(y))) in self.paredes


class Flecha(object):
    """El estado que importa de `Arrow`."""

    def __init__(self, x, y, dx, dy, speed, max_distance, tipo="Normal"):
        self.x, self.y = x, y
        n = math.hypot(dx, dy)
        self.dx, self.dy = dx / n, dy / n
        self.speed = speed
        self.max_distance = max_distance
        self.tipo = tipo

        self.start = (x, y)
        self.probe_from = (x, y)

        self.has_hit = False
        self.landed = False
        self.burst = False          # la de Luz reventó
        self.dropped = False        # rebotó contra un muro
        self.facing = math.degrees(math.atan2(self.dy, self.dx))

    # ------------------------------------------------ Arrow.CheckWallAhead
    def check_wall(self, mapa, barrido):
        now = (self.x, self.y)
        frm = self.probe_from
        self.probe_from = now

        if not barrido:
            # El modelo VIEJO: solo mira donde esta parada ahora.
            if mapa.bloqueado(now[0], now[1]):
                self.hit_wall(now)
                return True
            return False

        sx, sy = now[0] - frm[0], now[1] - frm[1]
        dist = math.hypot(sx, sy)
        if dist < 1e-4:
            return False

        ux, uy = sx / dist, sy / dist
        samples = max(1, int(math.ceil(dist / WALL_PROBE_STEP)))

        last_clear = frm

        for i in range(1, samples + 1):
            r = min(i * WALL_PROBE_STEP, dist)
            px, py = frm[0] + ux * r, frm[1] + uy * r

            if not mapa.bloqueado(px, py):
                last_clear = (px, py)
                continue

            if self.tipo == "Luz":
                self.has_hit = True
                self.burst = True
                return True

            self.hit_wall(last_clear)
            return True

        return False

    # ------------------------------------------------------ Arrow.HitWall
    def hit_wall(self, rest):
        self.has_hit = True
        self.landed = False
        self.dropped = True
        self.x, self.y = rest
        self.speed = 0.0
        self.facing = math.degrees(math.atan2(-self.dy, -self.dx))

    # ------------------------------------------------------- Arrow.Update
    def volar(self, mapa, dt, barrido, cuadros=600):
        for _ in range(cuadros):
            if self.has_hit or self.landed:
                return

            self.x += self.dx * self.speed * dt
            self.y += self.dy * self.speed * dt

            if self.check_wall(mapa, barrido):
                return

            recorrido = math.hypot(self.x - self.start[0], self.y - self.start[1])
            if recorrido >= self.max_distance:
                self.landed = True
                return


def veredicto(mapa, flecha):
    """Que le paso a la flecha respecto de la pared: 'OK' si freno antes,
    'dentro' si quedo clavada en la piedra, 'pasa' si aparecio del otro lado.

    Se distingue a proposito: las dos ultimas son el bug, pero no son el mismo
    bug. 'dentro' es la flecha que se desvanece media celda adentro del muro;
    'pasa' es la que sigue viva del otro lado."""
    if mapa.bloqueado(flecha.x, flecha.y):
        return "dentro"
    return "pasa" if cruzo(mapa, flecha) else "OK"


def cruzo(mapa, flecha):
    """True si entre donde salio y donde quedo hay una pared."""
    sx, sy = flecha.start
    dx, dy = flecha.x - sx, flecha.y - sy
    dist = math.hypot(dx, dy)
    if dist < 1e-9:
        return False
    ux, uy = dx / dist, dy / dist

    r = 0.05
    while r < dist:
        if mapa.bloqueado(sx + ux * r, sy + uy * r):
            return True
        r += 0.05
    return False


print("=" * 72)
print("Flechas contra la pared")
print("=" * 72)

# Un muro vertical de UNA celda de ancho en x=4.
muro = Mapa([(4, y) for y in range(-8, 9)])
abierto = Mapa([])

# ----------------------------------------------------------------
# 1. Ninguna velocidad ni cuadro la pasa de largo.
# ----------------------------------------------------------------
print("")
print("%-12s %-10s %-11s %-13s %s"
      % ("velocidad", "dt", "nuevo", "viejo", "donde freno (x)"))

for speed in (12.0, 18.0, 30.0, 60.0, 120.0):
    for dt in (1 / 60.0, 1 / 20.0):
        nueva = Flecha(0.5, 0.5, 1, 0, speed, 20.0)
        nueva.volar(muro, dt, barrido=True)

        vieja = Flecha(0.5, 0.5, 1, 0, speed, 20.0)
        vieja.volar(muro, dt, barrido=False)

        v_nueva = veredicto(muro, nueva)
        v_vieja = veredicto(muro, vieja)

        chequear(v_nueva == "OK",
                 "a %.0f u/s con dt %.3f la flecha quedo '%s'" % (speed, dt, v_nueva))
        chequear(nueva.speed == 0.0,
                 "a %.0f u/s la flecha conservo impulso despues de chocar" % speed)

        print("%-12.0f %-10.4f %-11s %-13s x=%.2f"
              % (speed, dt, v_nueva, v_vieja, nueva.x))

# ----------------------------------------------------------------
# 2. Gira al reves.
# ----------------------------------------------------------------
print("")
print("-" * 72)

for nombre, (dx, dy) in (("derecha", (1, 0)), ("arriba", (0, 1)),
                         ("diagonal", (1, 1))):
    muro_dir = Mapa([(cx, cy) for cx in range(-8, 9) for cy in range(-8, 9)
                     if cx >= 4 or cy >= 4])
    f = Flecha(0.5, 0.5, dx, dy, 18.0, 20.0)
    antes = math.degrees(math.atan2(f.dy, f.dx))
    f.volar(muro_dir, 1 / 60.0, barrido=True)

    giro = (f.facing - antes) % 360.0
    ok = abs(giro - 180.0) < 0.01

    chequear(ok, "disparando %s la flecha giro %.1f grados, no 180" % (nombre, giro))
    chequear(f.dropped, "disparando %s no se activo la caida" % nombre)

    print("  %-10s giro %.0f grados y se cayo   %s" % (nombre, giro, "OK" if ok else "FALLA"))

# ----------------------------------------------------------------
# 3. Lo que NO tiene que cambiar.
# ----------------------------------------------------------------
print("")
print("-" * 72)

luz = Flecha(0.5, 0.5, 1, 0, 18.0, 20.0, tipo="Luz")
luz.volar(muro, 1 / 60.0, barrido=True)
chequear(luz.burst and not luz.dropped,
         "la flecha de Luz tendria que reventar en la pared, no caerse")
print("  Luz contra el muro: revienta=%s se_cae=%s   %s"
      % (luz.burst, luz.dropped, "OK" if luz.burst and not luz.dropped else "FALLA"))

libre = Flecha(0.5, 0.5, 1, 0, 18.0, 6.0)
libre.volar(abierto, 1 / 60.0, barrido=True)
chequear(libre.landed and not libre.dropped,
         "sin paredes, la flecha tendria que aterrizar por alcance como siempre")
print("  sin paredes: aterriza por alcance=%s   %s"
      % (libre.landed, "OK" if libre.landed and not libre.dropped else "FALLA"))

# ----------------------------------------------------------------
# Dientes.
# ----------------------------------------------------------------
print("")
print("-" * 72)
print("Control: mirando solo la posicion del cuadro")

dentro = 0
pasa = 0
for speed in (12.0, 18.0, 30.0, 60.0, 120.0):
    for dt in (1 / 60.0, 1 / 20.0):
        v = Flecha(0.5, 0.5, 1, 0, speed, 20.0)
        v.volar(muro, dt, barrido=False)
        r = veredicto(muro, v)
        if r == "dentro":
            dentro += 1
        elif r == "pasa":
            pasa += 1

print("   con el modelo viejo: %d quedan DENTRO del muro, %d lo ATRAVIESAN, "
      "de 10  %s" % (dentro, pasa,
                     "(como se esperaba)" if dentro or pasa else "<-- no detecta nada"))

chequear(dentro > 0 and pasa > 0,
         "el control tendria que mostrar los DOS fallos del modelo viejo "
         "(quedar dentro y pasar de largo); muestra dentro=%d pasa=%d"
         % (dentro, pasa))

print("")
print("=" * 72)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - ninguna flecha atraviesa, todas frenan y giran")
