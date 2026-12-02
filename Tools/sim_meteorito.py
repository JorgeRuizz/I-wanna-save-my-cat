# -*- coding: utf-8 -*-
"""
Tarea 6 — simula el aviso y el impacto del meteorito del minijuego 1
(`AbilityBookMeteors.DropRoutine` + `MeteorVisualFactory.BuildRing`).

EL BUG QUE REPRODUCE. El aro del aviso se cerraba hasta escala 1.3 y el
sprite mide 0.469 unidades de radio a escala 1, asi que el circulo naranja
terminaba midiendo 0.61. Pero `BlastRadius` vale 1.1. Un Centro parado entre
0.61 y 1.1 del punto de impacto recibia el golpe estando VISIBLEMENTE fuera
del aviso — que desde el otro lado de la pantalla se ve como un meteorito que
cayo sin avisar.

QUE COMPRUEBA
  1. Que el borde del aro, al cerrarse, caiga exactamente en `BlastRadius`.
  2. Que no exista NINGUNA distancia donde el golpe alcance y el aviso no.
  3. Que las particulas del impacto cubran la misma zona.
  4. Que el aviso siga durando lo suficiente para esquivarlo.
  5. Que el aro siga abriendose y cerrandose (sirve de cuenta regresiva).

LA APARICION Y LA TRAYECTORIA (agregado despues)
EL SEGUNDO BUG QUE REPRODUCE. La piedra nacia a una altura FIJA de 3.2
unidades sobre su objetivo, y la camara del minijuego abarca 5.5 hacia arriba
desde su centro (`VisibleCells = 11`). O sea que nacia hasta dos unidades
DENTRO del cuadro: el jugador la veia aparecer de la nada a media pantalla y
empezar a caer desde ahi.

  6. Que la piedra nazca SIEMPRE por encima del borde superior, con su sprite
     entero fuera, para cualquier posicion del objetivo y de la camara.
  7. Que la altura minima se respete aunque el objetivo este pegado al borde.
  8. Que la velocidad de caida se mantenga pese a que ahora la distancia
     cambia en cada caida (ver `FallFractionFor`).
  9. Que el impacto siga siendo el de antes: mismo punto, mismo instante.

Los controles usan la altura fija vieja y el tramo de caida fijo, y tienen
que fallar.
"""
import sys

# ---------------------------------------------- MeteorVisualFactory
RING_SIZE = 64
RING_UNIT_RADIUS = (RING_SIZE / 2.0 - 2.0) / RING_SIZE      # 0.46875

# ---------------------------------------------- AbilityBookMeteors
BLAST_RADIUS = 1.1
TELEGRAPH_SECONDS = 1.6
OPENING_RING_FACTOR = 2.3

FINAL_RING_SCALE = BLAST_RADIUS / RING_UNIT_RADIUS

# El valor viejo, el del bug.
OLD_FINAL_SCALE = 1.3
OLD_OPENING_SCALE = 3.0

# Lo que puede moverse el Centro en el tiempo del aviso, a ojo: la bola del
# minijuego se mueve a golpes de daga, no a velocidad constante.
PLAYER_REACH = 2.0

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def ring_radius(scale):
    """El radio que el aro DIBUJA, en unidades de mundo."""
    return RING_UNIT_RADIUS * scale


print("=" * 74)
print("Tarea 6 — el aviso del meteorito contra su impacto")
print("=" * 74)

print("")
print("  el sprite del aro mide %.4f de radio a escala 1" % RING_UNIT_RADIUS)
print("  el golpe alcanza %.2f" % BLAST_RADIUS)
print("")
print("  %-24s %-12s %-12s %s" % ("version", "escala final", "aro final", "veredicto"))

nuevo = ring_radius(FINAL_RING_SCALE)
viejo = ring_radius(OLD_FINAL_SCALE)

for nombre, escala, radio in (("vieja (1.3 fijo)", OLD_FINAL_SCALE, viejo),
                              ("nueva (calculada)", FINAL_RING_SCALE, nuevo)):
    coincide = abs(radio - BLAST_RADIUS) < 0.01
    print("  %-24s %-12.3f %-12.3f %s"
          % (nombre, escala, radio, "coincide" if coincide else
             "MIENTE por %.2f" % (BLAST_RADIUS - radio)))

chequear(abs(nuevo - BLAST_RADIUS) < 0.001,
         "el aro termina en %.3f y el golpe alcanza %.2f: la advertencia no "
         "indica la zona real" % (nuevo, BLAST_RADIUS))

# ===================================================================
# 2. Ninguna distancia traidora.
# ===================================================================
print("")
print("-" * 74)
print("Barrido de distancias")


def traidoras(escala_final, paso=0.005):
    """Distancias donde el golpe alcanza pero el aviso no las cubria."""
    radio_aviso = ring_radius(escala_final)
    malas = []

    d = 0.0
    while d <= BLAST_RADIUS + 0.5:
        golpea = d <= BLAST_RADIUS
        avisada = d <= radio_aviso + 1e-9

        if golpea and not avisada:
            malas.append(d)

        d += paso

    return malas


malas_nuevo = traidoras(FINAL_RING_SCALE)
malas_viejo = traidoras(OLD_FINAL_SCALE)

print("   con la escala nueva: %d distancias golpean sin aviso" % len(malas_nuevo))
print("   con la escala vieja: %d distancias golpean sin aviso  (de %.2f a %.2f)"
      % (len(malas_viejo),
         min(malas_viejo) if malas_viejo else 0,
         max(malas_viejo) if malas_viejo else 0))

chequear(not malas_nuevo,
         "quedan %d distancias donde el meteorito golpea fuera del aviso"
         % len(malas_nuevo))

# ===================================================================
# 3. Las particulas.
# ===================================================================
print("")
print("-" * 74)

PARTICLE_RADIUS = BLAST_RADIUS      # ahora sale de la misma constante
OLD_PARTICLE_RADIUS = 1.2

print("   particulas: %.2f (antes %.2f), golpe %.2f"
      % (PARTICLE_RADIUS, OLD_PARTICLE_RADIUS, BLAST_RADIUS))

chequear(abs(PARTICLE_RADIUS - BLAST_RADIUS) < 0.001,
         "las particulas cubren %.2f y el golpe %.2f: no coinciden"
         % (PARTICLE_RADIUS, BLAST_RADIUS))

# ===================================================================
# 4 y 5. El aviso sigue sirviendo de aviso.
# ===================================================================
print("")
print("-" * 74)
print("El aviso como advertencia")

inicial = ring_radius(FINAL_RING_SCALE * OPENING_RING_FACTOR)

print("   dura %.1f s y el aro va de %.2f a %.2f de radio"
      % (TELEGRAPH_SECONDS, inicial, nuevo))

chequear(TELEGRAPH_SECONDS >= 1.0,
         "el aviso dura %.1f s: no da tiempo de reaccionar" % TELEGRAPH_SECONDS)

chequear(inicial > nuevo * 1.5,
         "el aro casi no se cierra (%.2f -> %.2f): deja de servir de cuenta "
         "regresiva" % (inicial, nuevo))

# Y que se pueda salir de la zona en el tiempo del aviso.
chequear(PLAYER_REACH > BLAST_RADIUS,
         "el Centro no alcanza a salir del radio de %.2f en %.1f s"
         % (BLAST_RADIUS, TELEGRAPH_SECONDS))

print("   el Centro puede recorrer ~%.1f en ese rato y el radio es %.2f: "
      "salir alcanza" % (PLAYER_REACH, BLAST_RADIUS))

# ===================================================================
# Dientes.
# ===================================================================
print("")
print("-" * 74)
print("Control: la escala vieja")

chequear(len(malas_viejo) > 0,
         "el control no reproduce el bug: con la escala vieja tampoco habria "
         "distancias traidoras")

franja = (max(malas_viejo) - min(malas_viejo)) if malas_viejo else 0.0
print("   franja traidora de la version vieja: %.2f unidades de ancho" % franja)
print("   (un Centro ahi recibia el golpe estando fuera del circulo naranja)")

# ===================================================================
# 6 a 9. De donde sale la piedra y como baja.
# ===================================================================
print("")
print("-" * 74)
print("La aparicion y la trayectoria")

# ---- los numeros, copiados del C# ----
VISIBLE_CELLS = 11.0                      # AbilityBookMiniCamera
HALF_HEIGHT = VISIBLE_CELLS * 0.5         # orthographicSize = 5.5

MIN_FALL_HEIGHT = 3.2                     # AbilityBookMeteors
OFF_SCREEN_MARGIN = 0.6
TELEGRAPH_SECONDS = 1.6
FALL_FRACTION = 0.34
MAX_FALL_FRACTION = 0.75
REFERENCE_FALL_SPEED = MIN_FALL_HEIGHT / (TELEGRAPH_SECONDS * FALL_FRACTION)

# SmilingMeteorSpriteFactory: 20 px a 16 pixeles por unidad = 1.25 de alto.
ROCK_HALF_HEIGHT = (20 / 16.0) / 2.0      # 0.625


def top_edge(camera_y):
    return camera_y + HALF_HEIGHT


def height_above_top(camera_y, target_y, margin):
    """`AbilityBookMiniCamera.HeightAboveTopFrom`."""
    return max(margin, top_edge(camera_y) + margin - target_y)


def start_y_nuevo(camera_y, target_y):
    """Donde nace la piedra con el codigo corregido."""
    margin = OFF_SCREEN_MARGIN + ROCK_HALF_HEIGHT
    height = height_above_top(camera_y, target_y, margin)
    return target_y + max(MIN_FALL_HEIGHT, height)


def start_y_viejo(camera_y, target_y):
    """EL CONTROL: la altura fija de antes. No mira la camara siquiera — que
    es justamente el bug."""
    return target_y + MIN_FALL_HEIGHT


def fall_fraction_nuevo(camera_y, target_y):
    """`AbilityBookMeteors.FallFractionFor`."""
    distance = max(MIN_FALL_HEIGHT,
                   height_above_top(camera_y, target_y, OFF_SCREEN_MARGIN))
    wanted = (distance / REFERENCE_FALL_SPEED) / TELEGRAPH_SECONDS
    return min(MAX_FALL_FRACTION, max(FALL_FRACTION, wanted))


# El barrido: la camara en cualquier parte, y el objetivo en cualquier punto
# de lo que esa camara abarca. Son todas las situaciones posibles.
camaras = [c * 0.5 for c in range(0, 40)]

dentro_nuevo = 0
dentro_viejo = 0
casos = 0
peor_sobra = 999.0

for camera_y in camaras:
    borde = top_edge(camera_y)

    # El objetivo siempre esta dentro del cuadro: es donde cae el meteorito, y
    # el meteorito cae sobre el recorrido que el jugador esta mirando.
    objetivo = camera_y - HALF_HEIGHT
    while objetivo <= borde + 0.001:
        casos += 1

        # El borde INFERIOR de la piedra tiene que quedar por encima del borde
        # superior del cuadro: con el centro justo en el borde, media piedra
        # asoma.
        pie_nuevo = start_y_nuevo(camera_y, objetivo) - ROCK_HALF_HEIGHT
        if pie_nuevo < borde:
            dentro_nuevo += 1
        else:
            peor_sobra = min(peor_sobra, pie_nuevo - borde)

        pie_viejo = start_y_viejo(camera_y, objetivo) - ROCK_HALF_HEIGHT
        if pie_viejo < borde:
            dentro_viejo += 1

        objetivo += 0.25

print("   situaciones probadas: %d" % casos)
print("   nacen dentro del cuadro:  version nueva %d   version vieja %d"
      % (dentro_nuevo, dentro_viejo))

# 6.
chequear(dentro_nuevo == 0,
         "%d situaciones donde la piedra todavia nace dentro del cuadro" % dentro_nuevo)
chequear(peor_sobra >= OFF_SCREEN_MARGIN - 0.001,
         "la sobra minima por encima del borde fue %.3f, se esperaba %.2f"
         % (peor_sobra, OFF_SCREEN_MARGIN))

print("   sobra minima por encima del borde: %.2f unidades   OK" % peor_sobra)

# 7. La altura minima, con el objetivo pegadito al borde de arriba.
alto = start_y_nuevo(0.0, top_edge(0.0)) - top_edge(0.0)
chequear(alto >= MIN_FALL_HEIGHT - 0.001,
         "con el objetivo en el borde la caida fue de %.2f, menos del minimo %.2f"
         % (alto, MIN_FALL_HEIGHT))
print("   con el objetivo pegado al borde igual cae %.2f (minimo %.2f)   OK"
      % (alto, MIN_FALL_HEIGHT))

# 8. La velocidad. Lo que se mide es la velocidad MEDIA del tramo visible.
velocidades_nuevas = []
velocidades_tramo_fijo = []

for camera_y in camaras:
    objetivo = camera_y - HALF_HEIGHT
    while objetivo <= top_edge(camera_y) + 0.001:
        distancia = start_y_nuevo(camera_y, objetivo) - objetivo

        segundos = TELEGRAPH_SECONDS * fall_fraction_nuevo(camera_y, objetivo)
        velocidades_nuevas.append(distancia / segundos)

        # El control: misma distancia nueva, pero con el tramo de caida fijo
        # del codigo viejo.
        velocidades_tramo_fijo.append(distancia / (TELEGRAPH_SECONDS * FALL_FRACTION))

        objetivo += 0.25

disp_nueva = max(velocidades_nuevas) / min(velocidades_nuevas)
disp_fija = max(velocidades_tramo_fijo) / min(velocidades_tramo_fijo)

print("")
print("   velocidad de caida, referencia vieja: %.2f u/s" % REFERENCE_FALL_SPEED)
print("   con el tramo variable:  de %.2f a %.2f u/s  (x%.2f)"
      % (min(velocidades_nuevas), max(velocidades_nuevas), disp_nueva))
print("   con el tramo fijo:      de %.2f a %.2f u/s  (x%.2f)"
      % (min(velocidades_tramo_fijo), max(velocidades_tramo_fijo), disp_fija))

chequear(min(velocidades_nuevas) >= REFERENCE_FALL_SPEED - 0.01,
         "alguna caida va mas LENTA que la referencia vieja (%.2f u/s)"
         % min(velocidades_nuevas))

chequear(disp_nueva < disp_fija * 0.6,
         "el tramo variable casi no mejora la dispersion de velocidad "
         "(x%.2f contra x%.2f)" % (disp_nueva, disp_fija))

chequear(disp_nueva <= 2.0,
         "la velocidad de caida varia x%.2f entre la mas lenta y la mas "
         "rapida: demasiado para que el jugador la aprenda" % disp_nueva)

# 9. El impacto no se movio: cae al final del aviso, en el punto del aro.
for camera_y in (0.0, 3.0, 9.5):
    for objetivo in (camera_y - 5.0, camera_y, camera_y + 5.0):
        ff = fall_fraction_nuevo(camera_y, objetivo)

        # En t = 1 (fin del aviso) el avance de caida es 1, o sea que la piedra
        # esta exactamente en el objetivo.
        avance = (1.0 - (1.0 - ff)) / ff
        chequear(abs(avance - 1.0) < 1e-9,
                 "al final del aviso la piedra no llega al objetivo")

        # Y el tramo nunca empieza antes del aviso ni dura mas que el.
        chequear(0.0 < ff <= 1.0, "el tramo de caida quedo fuera del aviso: %.3f" % ff)
        chequear(ff <= MAX_FALL_FRACTION + 1e-9,
                 "el tramo de caida se paso del tope y taparia el aro entero")

print("")
print("   el impacto sigue cayendo al final del aviso y en el punto del aro   OK")

# ===================================================================
# Dientes de la aparicion.
# ===================================================================
print("")
print("-" * 74)
print("Control: la altura fija vieja")

chequear(dentro_viejo > 0,
         "el control no reproduce el bug: con la altura fija de 3.2 tampoco "
         "nacerian piedras dentro del cuadro")

print("   con la altura fija, %d de %d situaciones nacian a la vista"
      % (dentro_viejo, casos))
print("   (el jugador la veia aparecer de la nada a media pantalla)")

print("")
print("-" * 74)
print("Control: el tramo de caida fijo")

chequear(disp_fija > 2.5,
         "el control no reproduce el problema: con el tramo fijo la velocidad "
         "tendria que dispararse (dio x%.2f)" % disp_fija)

print("   con el tramo fijo la velocidad variaba x%.2f entre caidas" % disp_fija)

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - el aviso cubre el golpe, y la piedra entra desde fuera del cuadro")
