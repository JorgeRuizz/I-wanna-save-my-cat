# -*- coding: utf-8 -*-
"""
Simula las ocho patas de la Arania, igual que `SpiderLegs`.

QUE MIDE. Para cada pata: a que distancia queda el pie de la cadera cuando
recien lo planta, cuanto puede avanzar el cuerpo antes de que le toque dar otro
paso, que fraccion del tiempo pasa en el aire, y que tan doblada se ve la
rodilla.

DE DONDE SALIO. El reporte fue "las patas se ven estiradas y sin articular al
caminar, y cuando esta herida a veces camina bien". Las dos mitades de esa
frase salian de numeros que se pueden calcular sin abrir Unity:

- Una pata que nace mas estirada que `StepTriggerDistance` pide un paso nuevo
  apenas termina el anterior. Nunca tiene fase plantada, y como la rodilla se
  dobla segun lo ENCOGIDA que este la pata (ver `DrawLeg`), una pata siempre
  estirada se dibuja como una linea recta: sin articulacion. Eran SIETE de las
  ocho.
- Herida, el paso dura mas (`StepDurationRange`), asi que la pata pasa mas
  tiempo en el vuelo —la unica parte del ciclo donde el pie se acerca a la
  cadera y la rodilla se dobla—. Por eso ahi si se alcanzaba a ver.

LA INVARIANTE QUE CUIDA: ninguna pata puede nacer pasada de su umbral de paso.
Al final se vuelve a correr la geometria VIEJA y se exige que falle — si pasara,
este archivo no estaria probando nada.
"""
import math
import sys

# ------------------------------------------------- constantes de SpiderLegs
LEG_COUNT = 8
STEP_TRIGGER_DISTANCE = 1.24
HIP_RADIUS = 0.2
LEG_REACH = 1.40
REST_REACH = 0.80              # desde la CADERA, no desde el cuerpo
FORWARD_OFFSET = 0.16          # RestFootPosition: facing * RestForwardLead

STEP_DURATION_RANGE = (0.15, 0.09)   # (arrastrandose, entera)
STEP_LIFT_RANGE = (0.08, 0.21)

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def lerp(a, b, t):
    return a + (b - a) * t


def rotate(v, degrees):
    rad = math.radians(degrees)
    c, s = math.cos(rad), math.sin(rad)
    return (v[0] * c - v[1] * s, v[0] * s + v[1] * c)


def sub(a, b):
    return (a[0] - b[0], a[1] - b[1])


def add(a, b):
    return (a[0] + b[0], a[1] + b[1])


def scale(a, k):
    return (a[0] * k, a[1] * k)


def length(a):
    return math.hypot(a[0], a[1])


def angles():
    """hipAngle y restAngle de cada pata, como los arma `SpiderLegs`."""
    out = []
    for i in range(LEG_COUNT):
        right = i < 4
        t = (i % 4) / 3.0
        a = lerp(38.0, 142.0, t)
        if not right:
            a = -a
        out.append((a, a * 1.25))
    return out


def step_duration(liveliness):
    return lerp(STEP_DURATION_RANGE[0], STEP_DURATION_RANGE[1], liveliness)


def bend_of(stretch):
    """`DrawLeg`: cuanto se separa la rodilla de la recta cadera-pie."""
    return min(max(1.0 - stretch, 0.0), 1.0) * 0.42 + 0.1


# ===================================================================
# 1. La geometria en reposo, que es donde esta el problema.
# ===================================================================
print("=" * 72)
print("Patas de la Arania — geometria en reposo")
print("=" * 72)
print("")
print("  trigger de paso = %.2f    alcance = %.2f    cadera = %.2f"
      % (STEP_TRIGGER_DISTANCE, LEG_REACH, HIP_RADIUS))
print("")
print("  %-5s %-9s %-11s %-11s %-9s" % ("pata", "hip->pie", "margen", "estiramiento", "rodilla"))

facing = (1.0, 0.0)
body = (0.0, 0.0)

sin_margen = []

for i, (hip_angle, rest_angle) in enumerate(angles()):
    hip = add(body, rotate((0.0, HIP_RADIUS), hip_angle))
    foot = add(add(hip, scale(rotate(facing, rest_angle), REST_REACH)),
               scale(facing, FORWARD_OFFSET))

    d = length(sub(foot, hip))
    margen = STEP_TRIGGER_DISTANCE - d
    stretch = d / LEG_REACH

    marca = ""
    if margen <= 0:
        marca = "  <-- nace YA pasada: nunca se planta"
        sin_margen.append(i)

    print("  %-5d %-9.3f %-11.3f %-11.3f %-9.3f%s"
          % (i, d, margen, stretch, bend_of(stretch), marca))

print("")
print("  patas sin fase plantada: %d de %d" % (len(sin_margen), LEG_COUNT))

chequear(not sin_margen,
         "hay %d patas que nacen mas estiradas que el trigger (%s): piden paso "
         "apenas terminan el anterior, asi que se dibujan rectas"
         % (len(sin_margen), sin_margen))


# ===================================================================
# 2. Cuanto tiempo pasa cada pata en el aire. El vuelo es la UNICA
#    parte donde el pie se acerca a la cadera y la rodilla se dobla.
# ===================================================================
def simular(velocidad, liveliness, segundos=6.0, dt=1.0 / 60.0):
    """Corre `LateUpdate` tal cual, con el cuerpo avanzando en linea recta."""
    dur = step_duration(liveliness)
    lift = lerp(STEP_LIFT_RANGE[0], STEP_LIFT_RANGE[1], liveliness)

    patas = []
    for (hip_angle, rest_angle) in angles():
        hip0 = rotate((0.0, HIP_RADIUS), hip_angle)
        foot = add(add(hip0, scale(rotate(facing, rest_angle), REST_REACH)),
                   scale(facing, FORWARD_OFFSET))
        patas.append({"hip_a": hip_angle, "rest_a": rest_angle, "foot": foot,
                      "timer": 0.0, "from": foot, "to": foot,
                      "aire": 0.0, "pasos": 0, "bend_min": 9.9, "bend_max": 0.0})

    pos = (0.0, 0.0)
    t = 0.0

    while t < segundos:
        pos = add(pos, scale(facing, velocidad * dt))

        for p in patas:
            hip = add(pos, rotate((0.0, HIP_RADIUS), p["hip_a"]))

            if p["timer"] > 0.0:
                p["timer"] -= dt
                p["aire"] += dt

                k = min(max(1.0 - p["timer"] / dur, 0.0), 1.0)
                flat = (lerp(p["from"][0], p["to"][0], k),
                        lerp(p["from"][1], p["to"][1], k))
                p["foot"] = (flat[0], flat[1] + math.sin(k * math.pi) * lift)

                if p["timer"] <= 0.0:
                    p["foot"] = p["to"]
            else:
                if length(sub(p["foot"], hip)) > STEP_TRIGGER_DISTANCE:
                    p["from"] = p["foot"]
                    p["to"] = add(add(hip, scale(rotate(facing, p["rest_a"]), REST_REACH)),
                                  scale(facing, FORWARD_OFFSET))
                    p["timer"] = dur
                    p["pasos"] += 1

            stretch = length(sub(p["foot"], hip)) / LEG_REACH
            b = bend_of(stretch)
            p["bend_min"] = min(p["bend_min"], b)
            p["bend_max"] = max(p["bend_max"], b)

        t += dt

    aire = sum(p["aire"] for p in patas) / (LEG_COUNT * segundos)
    pasos = sum(p["pasos"] for p in patas) / float(LEG_COUNT) / segundos
    rango = sum(p["bend_max"] - p["bend_min"] for p in patas) / LEG_COUNT

    return {"aire": aire, "pasos": pasos, "rango_rodilla": rango, "dur": dur}


print("")
print("-" * 72)
print("Cuanto se articula, segun el brio")
print("")
print("  %-26s %-8s %-10s %-11s %s"
      % ("caso", "paso(s)", "en el aire", "pasos/s", "juego de rodilla"))

VELOCIDAD = 1.9       # ~1.3 del prefab * 1.45 de SpiderSpawner

casos = [
    ("entera (brio 1.0)", VELOCIDAD, 1.0),
    ("malherida (brio 0.25)", VELOCIDAD, 0.25),
]

resultados = {}
for nombre, v, br in casos:
    r = simular(v, br)
    resultados[nombre] = r
    print("  %-26s %-8.3f %-10.0f%% %-11.1f %.3f"
          % (nombre, r["dur"], r["aire"] * 100, r["pasos"], r["rango_rodilla"]))

entera = resultados["entera (brio 1.0)"]
herida = resultados["malherida (brio 0.25)"]

print("")
print("  La malherida articula %.1fx mas que la entera."
      % (herida["rango_rodilla"] / max(entera["rango_rodilla"], 1e-6)))

# Lo que el usuario reporto: entera se articula MENOS que herida.
chequear(entera["rango_rodilla"] >= herida["rango_rodilla"] * 0.9,
         "a vida completa la rodilla se mueve %.3f y malherida %.3f: por eso "
         "'camina bien' solo cuando esta herida"
         % (entera["rango_rodilla"], herida["rango_rodilla"]))

# ===================================================================
# 3. DIENTES: con la geometria vieja esto tiene que fallar.
# ===================================================================
print("")
print("-" * 72)
print("Control: la geometria vieja")

# Los valores de antes, escritos a mano: el control tiene que reproducir la
# geometria vieja aunque las constantes de arriba cambien.
VIEJO_TRIGGER = 0.64
VIEJO_REACH = 0.85             # se medía desde el CUERPO, no desde la cadera
VIEJO_FWD = 0.18

viejas_pasadas = []
for i, (hip_angle, rest_angle) in enumerate(angles()):
    hip = add(body, rotate((0.0, HIP_RADIUS), hip_angle))
    foot = add(add(body, scale(rotate(facing, rest_angle), VIEJO_REACH)),
               scale(facing, VIEJO_FWD))
    if length(sub(foot, hip)) > VIEJO_TRIGGER:
        viejas_pasadas.append(i)

print("   patas sin fase plantada con los valores viejos: %d de %d  %s"
      % (len(viejas_pasadas), LEG_COUNT,
         "(como se esperaba)" if viejas_pasadas else "<-- el control no detecta nada"))

chequear(len(viejas_pasadas) >= 7,
         "el control no reproduce el bug viejo (%d patas pasadas): este "
         "simulador no estaria probando el arreglo" % len(viejas_pasadas))

print("")
print("=" * 72)
if fallos:
    print("PROBLEMAS DETECTADOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - las ocho patas se plantan y articulan igual de bien")
