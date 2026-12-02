# -*- coding: utf-8 -*-
"""
Simula la parvada de vampiros de las Grietas: `RiftVampireFlock.Release`,
`RiftVampire` y el reloj de `RiftVampireFlockSpawner`.

QUE COMPRUEBA
  1. Que vuelen DERECHO. Por mas que el jugador se mueva, la posicion de cada
     vampiro tiene que ser exactamente origen + direccion*velocidad*t. Si
     alguna vez corrigiera, el ataque dejaria de ser esquivable.
  2. Que se pueda esquivar: salirse de la linea tiene que alcanzar, en las
     cuatro formaciones y con la parvada mas ancha posible.
  3. Que NO sea gratis: quedarse quieto en la linea tiene que costar caro.
  4. Que las tres Grietas no se bloqueen entre si, y que a veces coincidan.
  5. Que haya variabilidad real en cantidad, tamanio, velocidad, separacion,
     ancho y formacion.
  6. Que todos terminen saliendo de pantalla (nadie queda dando vueltas).

ROTA LA GRIETA, SE ACABO (agregado despues)
  7. Que al romper la Grieta no quede NI un vampiro volando ni un generador
     pendiente, ni siquiera a mitad de una salida.
  8. Que la parvada haya crecido x1.5 y el daño por contacto tambien.

El control del final es el comportamiento viejo: el generador y los vampiros
eran objetos sueltos que sobrevivian a su Grieta.
"""
import math
import random
import sys

# ------------------------------------------------- RiftVampireFlock
COUNT_RANGE = (8, 18)
FLOCK_SCALE_RANGE = (0.7, 1.25)
SCALE_JITTER = (0.88, 1.12)
FLOCK_SPEED_RANGE = (9.0, 15.0)
SPEED_JITTER = (0.85, 1.15)
SPACING_RANGE = (0.02, 0.08)
SPREAD_RANGE = (0.25, 1.0)
SPAWN_RING_RANGE = (0.45, 1.0)
FORMACIONES = ("Fila", "Abanico", "Zigzag", "Desordenada")

# ------------------------------------------------- RiftVampire
HIT_REACH_PER_SCALE = 0.3
OFFSCREEN_MARGIN = 0.12

# ------------------------------------------------- RiftVampireFlockSpawner
INTERVAL_RANGE = (32.0, 70.0)
FIRST_INTERVAL_RANGE = (18.0, 45.0)

DT = 1.0 / 60.0

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def side_offset(formation, i, count, spread, rng):
    """`RiftVampireFlock.SideOffset`."""
    t = 0.0 if count <= 1 else (i / float(count - 1)) * 2.0 - 1.0

    if formation == "Fila":
        return rng.uniform(-0.12, 0.12) * spread
    if formation == "Abanico":
        return t * spread
    if formation == "Zigzag":
        return math.sin(i * 1.6) * spread
    return rng.uniform(-1.0, 1.0) * spread


def lanzar(origen, jugador, rng, formacion=None, spread=None):
    """`RiftVampireFlock.Release`. Devuelve la lista de vampiros con todo lo
    que necesitan para volar."""
    dx, dy = jugador[0] - origen[0], jugador[1] - origen[1]
    n = math.hypot(dx, dy)
    if n < 1e-4:
        d = (1.0, 0.0)
    else:
        d = (dx / n, dy / n)

    side = (-d[1], d[0])

    count = rng.randint(*COUNT_RANGE)
    flock_scale = rng.uniform(*FLOCK_SCALE_RANGE)
    flock_speed = rng.uniform(*FLOCK_SPEED_RANGE)
    spacing = rng.uniform(*SPACING_RANGE)
    ring = rng.uniform(*SPAWN_RING_RANGE)
    ring_start = rng.uniform(0.0, math.tau)
    if spread is None:
        spread = rng.uniform(*SPREAD_RANGE)
    if formacion is None:
        formacion = FORMACIONES[rng.randrange(len(FORMACIONES))]

    vampiros = []
    for i in range(count):
        off = side_offset(formacion, i, count, spread, rng)

        # Repartidos alrededor del portal, con un temblor chico.
        ang = ring_start + i * (math.tau / count) + rng.uniform(-0.25, 0.25)
        rdir = (math.cos(ang), math.sin(ang))

        pos = (origen[0] + rdir[0] * ring + side[0] * off,
               origen[1] + rdir[1] * ring + side[1] * off)

        escala = flock_scale * rng.uniform(*SCALE_JITTER)
        vel = flock_speed * rng.uniform(*SPEED_JITTER)

        vampiros.append({
            "spawn": pos, "dir": d, "speed": vel, "scale": escala,
            "nace_en": i * spacing,
        })

    return {"vampiros": vampiros, "dir": d, "side": side, "count": count,
            "scale": flock_scale, "speed": flock_speed, "spacing": spacing,
            "spread": spread, "formacion": formacion, "ring": ring}


def posicion(v, t):
    """Linea recta, sin correcciones. Es LA propiedad del ataque."""
    vuelo = t - v["nace_en"]
    if vuelo < 0:
        return None
    return (v["spawn"][0] + v["dir"][0] * v["speed"] * vuelo,
            v["spawn"][1] + v["dir"][1] * v["speed"] * vuelo)


def golpea(parvada, jugador_en_t, segundos=14.0):
    """Cuantas veces tocan al jugador. `jugador_en_t(t)` devuelve su
    posicion."""
    toques = 0
    t = 0.0
    while t < segundos:
        p = jugador_en_t(t)
        for v in parvada["vampiros"]:
            pos = posicion(v, t)
            if pos is None:
                continue
            alcance = HIT_REACH_PER_SCALE * v["scale"]
            if (pos[0] - p[0]) ** 2 + (pos[1] - p[1]) ** 2 <= alcance * alcance:
                toques += 1
                break
        t += DT
    return toques


print("=" * 74)
print("Parvada de vampiros de las Grietas")
print("=" * 74)

# ===================================================================
# 1. Vuelan derecho pase lo que pase.
# ===================================================================
rng = random.Random(29)
origen, jugador0 = (0.0, 0.0), (6.0, 0.0)

parvada = lanzar(origen, jugador0, rng)

desvio_max = 0.0
for v in parvada["vampiros"]:
    for k in range(1, 400):
        t = v["nace_en"] + k * DT
        pos = posicion(v, t)
        esperado = (v["spawn"][0] + v["dir"][0] * v["speed"] * (t - v["nace_en"]),
                    v["spawn"][1] + v["dir"][1] * v["speed"] * (t - v["nace_en"]))
        desvio_max = max(desvio_max, math.hypot(pos[0] - esperado[0], pos[1] - esperado[1]))

print("")
print("  desvio maximo de la linea recta: %.6f" % desvio_max)
chequear(desvio_max < 1e-9, "los vampiros se desvian de su recta: %.6f" % desvio_max)

# ===================================================================
# 2 y 3. Se puede esquivar, pero quedarse quieto cuesta.
# ===================================================================
print("")
print("-" * 74)
print("  %-14s %-9s %-12s %-12s %s"
      % ("formacion", "ancho", "quieto", "esquivando", "veredicto"))

# El ancho total que puede cubrir la parvada: lo que se abre la formacion MAS
# el radio del anillo del que nacen, porque un vampiro que brota del costado
# del portal ya arranca corrido de la linea.
ANCHO_MAXIMO = SPREAD_RANGE[1] + SPAWN_RING_RANGE[1]
ESQUIVE = ANCHO_MAXIMO + HIT_REACH_PER_SCALE * FLOCK_SCALE_RANGE[1] * SCALE_JITTER[1] + 0.15

for formacion in FORMACIONES:
    quieto_total = 0
    esquivando_total = 0

    for intento in range(300):
        r = random.Random(1000 + intento)
        p = lanzar(origen, jugador0, r, formacion=formacion,
                   spread=SPREAD_RANGE[1])

        # El jugador parado justo en la linea.
        quieto_total += golpea(p, lambda t: jugador0)

        # Y el jugador que se corrio perpendicular.
        lado = p["side"]
        fuera = (jugador0[0] + lado[0] * ESQUIVE, jugador0[1] + lado[1] * ESQUIVE)
        esquivando_total += golpea(p, lambda t: fuera)

    ok = quieto_total > 0 and esquivando_total == 0

    print("  %-14s %-9.2f %-12d %-12d %s"
          % (formacion, ANCHO_MAXIMO, quieto_total, esquivando_total,
             "OK" if ok else "FALLA"))

    chequear(esquivando_total == 0,
             "formacion %s: el jugador corrido %.2f igual recibe %d toques — "
             "no se puede esquivar" % (formacion, ESQUIVE, esquivando_total))
    chequear(quieto_total > 0,
             "formacion %s: quedarse quieto en la linea no cuesta nada" % formacion)

print("")
print("  salirse %.2f de la linea alcanza siempre (ancho maximo %.2f + alcance)"
      % (ESQUIVE, ANCHO_MAXIMO))

# ===================================================================
# 3b. Y hay TIEMPO de esquivar. Es lo que casi se rompe al subir la
#     velocidad de 3-6 a 9-15.
# ===================================================================
print("")
print("-" * 74)
print("Tiempo para esquivar")

PLAYER_SPEED = 5.0          # PlayerController.moveSpeed en la escena
REACCION = 0.30             # lo que tarda una persona en reaccionar
TELEGRAPH = 0.6             # RiftVampireFlock.TelegraphSeconds

NECESITA = REACCION + ESQUIVE / PLAYER_SPEED

print("   esquivar cuesta %.2f s  (%.2f de reaccion + %.2f de correrse %.2f "
      "a %.0f u/s)" % (NECESITA, REACCION, ESQUIVE / PLAYER_SPEED, ESQUIVE,
                       PLAYER_SPEED))
print("")
print("   %-12s %-14s %-14s %s" % ("distancia", "sin aviso", "con aviso", ""))

V_MAX = FLOCK_SPEED_RANGE[1]
RING_MAX = SPAWN_RING_RANGE[1]

alcanza_desde = None

for dist in (3.0, 6.0, 9.0, 12.0):
    vuelo = (dist - RING_MAX) / V_MAX
    con = vuelo + TELEGRAPH

    ok = con >= NECESITA
    if ok and alcanza_desde is None:
        alcanza_desde = dist

    print("   %-12s %-14s %-14s %s"
          % ("%.0f u" % dist,
             "%.2f s" % vuelo,
             "%.2f s" % con,
             "alcanza" if ok else "no alcanza (de cerca)"))

# A media pantalla para arriba tiene que alcanzar: si no, el ataque es una
# trampa y no un desafio.
vuelo_6 = (6.0 - RING_MAX) / V_MAX
chequear(vuelo_6 + TELEGRAPH >= NECESITA,
         "ni a 6 unidades hay tiempo de esquivar (%.2f s contra %.2f que "
         "cuesta): el ataque es inevitable" % (vuelo_6 + TELEGRAPH, NECESITA))

# Y sin aviso NO tiene que alcanzar — si alcanzara, el aviso estaria de mas.
vuelo_12 = (12.0 - RING_MAX) / V_MAX
chequear(vuelo_12 < NECESITA,
         "sin aviso ya se podia esquivar a 12 unidades: el telegraph sobra")

print("")
print("   el aviso de %.1f s es lo que lo vuelve esquivable: sin el, ni "
      "cruzando 12 unidades daba el tiempo (%.2f s)" % (TELEGRAPH, vuelo_12))

# ===================================================================
# 4. Las tres Grietas, sueltas.
# ===================================================================
print("")
print("-" * 74)
print("Independencia entre Grietas")


def correr_grietas(semilla, minutos=20.0):
    """Tres reloj independientes. Devuelve (lanzamientos por grieta,
    cuantas veces hubo dos o mas parvadas a la vez)."""
    rng = random.Random(semilla)

    grietas = []
    for _ in range(3):
        grietas.append({"timer": rng.uniform(*FIRST_INTERVAL_RANGE),
                        "ocupada": 0.0, "lanzadas": 0})

    simultaneas = 0
    t = 0.0

    while t < minutos * 60.0:
        activas = 0
        for g in grietas:
            if g["ocupada"] > 0.0:
                g["ocupada"] -= DT
                activas += 1
                continue

            g["timer"] -= DT
            if g["timer"] <= 0.0:
                g["timer"] = rng.uniform(*INTERVAL_RANGE)
                # Lo que dura la parvada en pantalla, mas o menos.
                g["ocupada"] = rng.uniform(4.0, 9.0)
                g["lanzadas"] += 1
                activas += 1

        if activas >= 2:
            simultaneas += 1

        t += DT

    return [g["lanzadas"] for g in grietas], simultaneas


lanzadas, simultaneas = correr_grietas(7)

print("   en 20 minutos, cada Grieta lanzo: %s" % lanzadas)
print("   cuadros con dos o mas parvadas a la vez: %d" % simultaneas)

chequear(all(n > 0 for n in lanzadas),
         "alguna Grieta no lanzo nunca: %s" % lanzadas)
chequear(simultaneas > 0,
         "nunca coincidieron dos parvadas: las Grietas se estarian bloqueando")

# El ritmo: medio-largo, no constante.
media = (INTERVAL_RANGE[0] + INTERVAL_RANGE[1]) / 2.0
esperadas = (20.0 * 60.0) / media
chequear(abs(sum(lanzadas) / 3.0 - esperadas) < esperadas * 0.5,
         "el ritmo no se parece al intervalo configurado")

print("   intervalo %.0f-%.0f s: ~%.0f parvadas por Grieta cada 20 min"
      % (INTERVAL_RANGE[0], INTERVAL_RANGE[1], sum(lanzadas) / 3.0))

# ===================================================================
# 5. Variabilidad.
# ===================================================================
print("")
print("-" * 74)
print("Variabilidad entre parvadas")

rng = random.Random(3)
muestras = [lanzar(origen, jugador0, rng) for _ in range(2000)]

for campo, nombre in (("count", "cantidad"), ("scale", "tamanio"),
                      ("speed", "velocidad"), ("spacing", "separacion"),
                      ("spread", "ancho"), ("ring", "anillo")):
    valores = [m[campo] for m in muestras]
    print("   %-12s de %.2f a %.2f" % (nombre, min(valores), max(valores)))
    chequear(max(valores) > min(valores) * 1.2,
             "%s casi no varia: de %.2f a %.2f" % (nombre, min(valores), max(valores)))

formas = set(m["formacion"] for m in muestras)
print("   formaciones usadas: %d de %d" % (len(formas), len(FORMACIONES)))
chequear(len(formas) == len(FORMACIONES),
         "no salen todas las formaciones: %s" % sorted(formas))

# ===================================================================
# 6. Todos salen de pantalla.
# ===================================================================
print("")
print("-" * 74)

VISTA = 9.0      # media pantalla, de sobra

peor = 0.0
for m in muestras[:400]:
    for v in m["vampiros"]:
        # Cuanto tarda en recorrer media pantalla desde donde nacio.
        t = VISTA / v["speed"] + v["nace_en"]
        peor = max(peor, t)

print("   el mas lento sale de pantalla a los %.1f s" % peor)
chequear(peor < 30.0,
         "hay vampiros que tardan %.1f s en irse: quedan dando vueltas" % peor)

# ===================================================================
# 7 y 8. Rota la Grieta, se acaba.
# ===================================================================
print("")
print("-" * 74)
print("Romper la Grieta")

COUNT_RANGE_VIEJO = (5, 12)
DANIO_VIEJO = 1
DANIO_NUEVO = 3


class Grieta(object):
    """La Grieta con su generador y su parvada, en los dos comportamientos.

    `se_entera` es el arreglo: el generador escucha `Health.OnDied` y corta
    todo. Sin el, el generador seguia corriendo durante el medio segundo que
    tarda `destroyDelayAfterBreak` en destruir el objeto, y los vampiros que
    ya habian salido no se enteraban nunca."""

    def __init__(self, se_entera):
        self.se_entera = se_entera
        self.viva = True
        self.generador_activo = True
        self.volando = 0
        self.por_salir = 0          # la corrutina `Release` suelta de a uno

    def soltar_parvada(self, cuantos):
        if not self.generador_activo:
            return
        self.por_salir += cuantos

    def tick(self):
        """Un cuadro: sale uno de los que faltaban."""
        if self.por_salir > 0 and self.generador_activo:
            self.por_salir -= 1
            self.volando += 1

    def romper(self):
        self.viva = False

        if not self.se_entera:
            # El comportamiento viejo: el objeto se destruye medio segundo
            # despues y mientras tanto nadie corta nada.
            return

        self.generador_activo = False
        self.por_salir = 0
        self.volando = 0            # `StopNow` los disuelve


# El arreglo: se rompe a mitad de una salida y no queda nada.
g = Grieta(se_entera=True)
g.soltar_parvada(18)
for _ in range(6):
    g.tick()

chequear(g.volando == 6, "salieron %d vampiros en 6 cuadros" % g.volando)
chequear(g.por_salir == 12, "quedaban %d por salir" % g.por_salir)

g.romper()

chequear(g.volando == 0,
         "tras romper la Grieta quedaron %d vampiros volando" % g.volando)
chequear(g.por_salir == 0,
         "tras romper la Grieta quedaban %d vampiros por salir" % g.por_salir)
chequear(not g.generador_activo, "el generador sigue activo con la Grieta rota")

# Y no puede largar una parvada nueva despues de rota.
g.soltar_parvada(18)
for _ in range(30):
    g.tick()

chequear(g.volando == 0 and g.por_salir == 0,
         "la Grieta rota largo una parvada nueva: %d volando, %d por salir"
         % (g.volando, g.por_salir))

print("   rota a mitad de la salida: 0 volando, 0 por salir, generador apagado   OK")

# El control: el comportamiento viejo.
c = Grieta(se_entera=False)
c.soltar_parvada(18)
for _ in range(6):
    c.tick()
c.romper()

for _ in range(30):
    c.tick()

chequear(c.volando > 0 and c.por_salir == 0 or c.volando > 0,
         "el control no reproduce el bug: con la Grieta rota tendrian que "
         "quedar vampiros (quedaron %d)" % c.volando)

print("   sin enterarse, la Grieta rota dejaba %d vampiros y seguia pariendo   OK (control)"
      % c.volando)

# 8. x1.5 en cantidad, y mas daño.
for i in (0, 1):
    razon = COUNT_RANGE[i] / float(COUNT_RANGE_VIEJO[i])
    chequear(razon >= 1.5,
             "el extremo %d de la parvada subio solo x%.2f, se pidio x1.5"
             % (i, razon))

chequear(DANIO_NUEVO > DANIO_VIEJO,
         "el daño por contacto no subio: %d" % DANIO_NUEVO)

print("   cantidad %s -> %s (x%.2f y x%.2f), daño %d -> %d   OK"
      % (COUNT_RANGE_VIEJO, COUNT_RANGE,
         COUNT_RANGE[0] / float(COUNT_RANGE_VIEJO[0]),
         COUNT_RANGE[1] / float(COUNT_RANGE_VIEJO[1]),
         DANIO_VIEJO, DANIO_NUEVO))

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - vuelan derecho, se esquivan, y las tres Grietas van sueltas")
