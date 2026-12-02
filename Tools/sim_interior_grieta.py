# -*- coding: utf-8 -*-
"""
Simula el interior animado de las Grietas (`RiftInterior` y `RiftEyes`).

QUE COMPRUEBA
  1. Que NINGUNA mota se salga del dibujo del portal, en ningun momento — ni
     en el pico de su respiracion, que es cuando se escapaban.
  2. Que ningun par de ojos, con su separacion y su tamanio, asome por fuera.
  3. Que las motas llenen el area y no se amontonen en un anillo.
  4. Que los ojos no sigan un patron: que sus tiempos de aparicion, duracion y
     parpadeo esten de verdad repartidos, y que puedan convivir varios pares.
  5. Que la sombra siga concordando con el sube y baja del portal.

El control del final quita el tope del radio y exige que se salgan, para que
la prueba del punto 1 no sea decorativa.
"""
import math
import random
import sys

# ---------------------------------------------- RiftInterior
MOTE_COUNT = (5, 9)
INNER_MARGIN = 0.78
MOTE_ANGULAR_SPEED = (0.4, 1.6)
MOTE_BREATH_SPEED = (0.3, 1.1)
MOTE_BREATH_AMOUNT = 0.3
MOTE_SCALE = (0.03, 0.07)
EYE_SPAWN_INTERVAL = (1.1, 3.4)
MAX_EYE_PAIRS = 3

# ---------------------------------------------- RiftEyes
FADE_IN = (0.25, 0.7)
STARE = (0.8, 2.6)
FADE_OUT = (0.3, 0.9)
SPACING_FACTOR = (1.25, 1.90)
SIZE = (0.10, 0.17)
EYE_DISTANCE_FACTOR = 0.62

# ---------------------------------------------- SpawnPointObjective
SPRITE_EXTENT = 0.5          # 32 px a 32 PPU => 1 unidad de ancho
FLOAT_AMPLITUDE = 0.07
SHADOW_FLOAT_RESPONSE = 0.0
SHADOW_Y_OFFSET = 1.0

DT = 1.0 / 60.0

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


RADIO = SPRITE_EXTENT * INNER_MARGIN


def nuevas_motas(rng):
    motas = []
    for _ in range(rng.randint(*MOTE_COUNT)):
        speed = rng.uniform(*MOTE_ANGULAR_SPEED)
        if rng.random() < 0.5:
            speed = -speed
        motas.append({
            "angle": rng.uniform(0, math.tau),
            "speed": speed,
            "base": RADIO * math.sqrt(rng.random()) * 0.9,
            "phase": rng.uniform(0, math.tau),
            "breath": rng.uniform(*MOTE_BREATH_SPEED),
            "scale": rng.uniform(*MOTE_SCALE),
        })
    return motas


def correr_motas(motas, segundos, con_tope=True):
    """Devuelve (distancia maxima alcanzada, distancias muestreadas)."""
    peor = 0.0
    muestras = []
    t = 0.0

    while t < segundos:
        for m in motas:
            m["angle"] += m["speed"] * DT
            m["phase"] += m["breath"] * DT

            respiro = 1.0 + math.sin(m["phase"]) * MOTE_BREATH_AMOUNT
            r = m["base"] * respiro

            if con_tope:
                r = min(r, RADIO)

            # El borde del dibujo de la mota, no su centro.
            borde = r + m["scale"] * 0.5
            peor = max(peor, borde)
            muestras.append(r)

        t += DT

    return peor, muestras


print("=" * 74)
print("Interior animado de las Grietas")
print("=" * 74)
print("")
print("  radio del dibujo: %.3f    radio util (margen %.0f%%): %.3f"
      % (SPRITE_EXTENT, INNER_MARGIN * 100, RADIO))

# ===================================================================
# 1. Las motas no se salen.
# ===================================================================
rng = random.Random(31)

peor_global = 0.0
todas_muestras = []

for _ in range(400):
    motas = nuevas_motas(rng)
    peor, muestras = correr_motas(motas, 8.0)
    peor_global = max(peor_global, peor)
    todas_muestras.extend(muestras)

print("")
print("  motas: el borde mas lejano llego a %.3f (el dibujo termina en %.3f)"
      % (peor_global, SPRITE_EXTENT))

chequear(peor_global <= SPRITE_EXTENT,
         "una mota asomo hasta %.3f y el dibujo termina en %.3f"
         % (peor_global, SPRITE_EXTENT))

# ===================================================================
# 3. Llenan el area, no hacen un anillo.
# ===================================================================
anillos = [0] * 4
for r in todas_muestras:
    idx = min(3, int((r / RADIO) * 4))
    anillos[idx] += 1

total = float(len(todas_muestras))
reparto = [n / total for n in anillos]

print("  reparto por anillo (centro -> borde): %s"
      % " ".join("%.0f%%" % (p * 100) for p in reparto))

chequear(min(reparto) > 0.05,
         "hay anillos casi vacios (%s): las motas forman una rueda en vez de "
         "llenar el area" % reparto)

# ===================================================================
# 2. Los ojos tampoco.
# ===================================================================
rng = random.Random(64)
peor_ojo = 0.0

for _ in range(50000):
    angulo = rng.uniform(0, math.tau)
    distancia = RADIO * math.sqrt(rng.random()) * EYE_DISTANCE_FACTOR

    size = rng.uniform(*SIZE)
    spacing = size * rng.uniform(*SPACING_FACTOR)

    # El ojo mas lejano del par, con su propio dibujo, y el par inclinado:
    # el peor caso es el ojo exterior apuntando hacia afuera.
    borde = distancia + spacing * 0.5 + size * 0.5
    peor_ojo = max(peor_ojo, borde)

print("")
print("  ojos: el borde mas lejano llego a %.3f (el dibujo termina en %.3f)"
      % (peor_ojo, SPRITE_EXTENT))

chequear(peor_ojo <= SPRITE_EXTENT,
         "un ojo asomo hasta %.3f y el dibujo termina en %.3f"
         % (peor_ojo, SPRITE_EXTENT))

chequear(SPACING_FACTOR[0] > 1.0,
         "con factor %.2f los dos ojos de un par se encimarian y se leerian "
         "como un solo bulto" % SPACING_FACTOR[0])

chequear(SIZE[0] > MOTE_SCALE[1],
         "el ojo mas chico (%.3f) no supera a la mota mas grande (%.3f): se "
         "confunden entre si" % (SIZE[0], MOTE_SCALE[1]))

print("  el ojo mas chico (%.3f) es mayor que la mota mas grande (%.3f)"
      % (SIZE[0], MOTE_SCALE[1]))

# ===================================================================
# 4. Los ojos no siguen un patron.
# ===================================================================
print("")
print("-" * 74)
print("Los ojos")


def correr_ojos(segundos, rng):
    """El reloj de `RiftInterior.UpdateEyes` mas la vida de cada par."""
    vivos = []
    nacidos = []
    timer = rng.uniform(*EYE_SPAWN_INTERVAL)
    max_simultaneos = 0
    t = 0.0

    while t < segundos:
        vivos = [v for v in vivos if v > t]

        if len(vivos) < MAX_EYE_PAIRS:
            timer -= DT
            if timer <= 0.0:
                timer = rng.uniform(*EYE_SPAWN_INTERVAL)
                vida = (rng.uniform(*FADE_IN) + rng.uniform(*STARE)
                        + rng.uniform(*FADE_OUT))
                vivos.append(t + vida)
                nacidos.append((t, vida))

        max_simultaneos = max(max_simultaneos, len(vivos))
        t += DT

    return nacidos, max_simultaneos


rng = random.Random(12)
total_nacidos = 0
peor_simultaneos = 0
vidas = []
huecos = []

for _ in range(500):
    nacidos, simultaneos = correr_ojos(60.0, rng)
    total_nacidos += len(nacidos)
    peor_simultaneos = max(peor_simultaneos, simultaneos)
    vidas.extend(v for _, v in nacidos)
    huecos.extend(nacidos[i + 1][0] - nacidos[i][0] for i in range(len(nacidos) - 1))

print("   pares en 500 minutos simulados: %d" % total_nacidos)
print("   maximo mirando a la vez: %d (tope %d)" % (peor_simultaneos, MAX_EYE_PAIRS))
print("   duracion de un par: de %.2f a %.2f s" % (min(vidas), max(vidas)))
print("   espera entre pares: de %.2f a %.2f s" % (min(huecos), max(huecos)))

chequear(peor_simultaneos >= 2,
         "nunca hubo dos pares a la vez: no se pueden ver varios mirando")
chequear(peor_simultaneos <= MAX_EYE_PAIRS,
         "hubo %d pares a la vez, mas que el tope de %d"
         % (peor_simultaneos, MAX_EYE_PAIRS))
chequear(max(vidas) > min(vidas) * 1.8,
         "todos los pares duran casi lo mismo: se nota el patron")
chequear(max(huecos) > min(huecos) * 1.8,
         "las esperas entre pares son casi iguales: se nota el patron")

# ===================================================================
# 5. La sombra sigue concordando con el flote.
# ===================================================================
print("")
print("-" * 74)
print("La sombra contra el flote")

fase = 0.0
peor_desvio = 0.0

for _ in range(2000):
    fase += 1.1 * DT
    bob = math.sin(fase) * FLOAT_AMPLITUDE

    # SpawnPointObjective: la sombra descuenta el bob salvo la fraccion que
    # se le permita copiar.
    seguido = bob * SHADOW_FLOAT_RESPONSE
    sombra_local_y = -SHADOW_Y_OFFSET - bob + seguido

    # En el mundo: el portal esta en baseY + bob, asi que la sombra queda en
    # baseY + bob + sombra_local_y. Con respuesta 0 eso es una constante.
    sombra_mundo = bob + sombra_local_y

    peor_desvio = max(peor_desvio, abs(sombra_mundo - (-SHADOW_Y_OFFSET)))

print("   el portal sube y baja %.3f; la sombra se mueve %.4f del piso"
      % (FLOAT_AMPLITUDE * 2, peor_desvio))

chequear(peor_desvio < 0.001,
         "la sombra se despega del piso %.3f: no acompania el flote"
         % peor_desvio)

print("   -> la sombra queda clavada en el piso mientras el portal flota")

# ===================================================================
# Dientes: sin el tope del radio, las motas se salen.
# ===================================================================
print("")
print("-" * 74)
print("Control: sin el tope del radio")

rng = random.Random(31)
peor_sin_tope = 0.0
peor_con_tope = 0.0

for _ in range(400):
    motas = nuevas_motas(rng)
    _, muestras_sin = correr_motas(list(motas), 8.0, con_tope=False)
    peor_sin_tope = max(peor_sin_tope, max(muestras_sin))

rng = random.Random(31)
for _ in range(400):
    motas = nuevas_motas(rng)
    _, muestras_con = correr_motas(motas, 8.0, con_tope=True)
    peor_con_tope = max(peor_con_tope, max(muestras_con))

print("   radio maximo de una orbita SIN tope: %.3f" % peor_sin_tope)
print("   radio maximo de una orbita CON tope: %.3f  (radio util %.3f)"
      % (peor_con_tope, RADIO))

# LO QUE EL TOPE GARANTIZA es el RADIO, no que el dibujo entre. Que hoy
# entren igual sin el tope es suerte del tamanio actual de las motas: si
# alguien sube `MoteScale`, el margen solo ya no alcanza y el tope es lo
# unico que las sigue conteniendo.
chequear(peor_sin_tope > RADIO,
         "sin el tope las orbitas tampoco pasan el radio util: el clamp no "
         "estaria haciendo nada")

chequear(peor_con_tope <= RADIO + 1e-6,
         "con el tope una orbita llego a %.3f y el radio util es %.3f"
         % (peor_con_tope, RADIO))

print("   -> el tope recorta %.3f de radio; el margen del %.0f%% es la segunda "
      "linea" % (peor_sin_tope - peor_con_tope, (1 - INNER_MARGIN) * 100))

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - nada se sale del portal y los ojos no siguen un patron")
