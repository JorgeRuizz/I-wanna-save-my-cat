# -*- coding: utf-8 -*-
"""
El apoyo del Centro de Energia sobre los huecos (`HoleSupport`), y el mismo
juez para la bola del minijuego 1.

EL BUG QUE REPRODUCE. La caida se decidia con UN SOLO PUNTO: el centro exacto
del cuerpo. `EnergyCenterEffects.TryStartHoleFall` preguntaba
`holes.GetTile(WorldToCell(restPosition))`, y la bola del minijuego preguntaba
`map.IsDeadly(body.position)`. Con tolerancia cero, basta un cuadro en que el
punto central roce la esquina de una celda de hueco —con el 70% del cuerpo
todavia sobre piso firme— para que se caiga. Se siente como chocar contra algo
invisible y desaparecer.

LA IDEA. Un cuerpo redondo no se cae porque su centro cruce una linea: se cae
cuando pierde el APOYO. Asi que se mide que fraccion de su huella tiene piso
debajo, y se cae cuando esa fraccion baja de un minimo.

Eso resuelve las tres situaciones de una, con un solo numero:
  - Rozar una ESQUINA deja tres cuartos de la huella sobre piso: no se cae.
  - Cruzar un BORDE recto deja media huella: se cae al pasarlo, como siempre.
  - Un hueco ANCHO no deja nada debajo: se cae, y no se puede atravesar.

QUE COMPRUEBA
  1. Que el muestreo mida bien el apoyo (contra la formula exacta del area).
  2. Que rozar una esquina ya no tire al Centro.
  3. Que un borde recto siga tirandolo, apenas mas tarde que antes.
  4. Que los huecos de una celda o mas se lo sigan tragando: nada de
     atravesarlos de forma irreal.
  5. Que valga igual para la bola del minijuego, que es mas chica.

El control usa el test de un punto y tiene que caerse en las esquinas.
"""

import math
import sys

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def chequear_control(ok, msg):
    if not ok:
        fallos.append("CONTROL SIN DIENTES: " + msg)


# ===================== LOS NUMEROS =====================

# `EnergyCenterEffects.collisionRadius`: collider 0.3 x escala de raiz 1.5.
RADIO_CENTRO = 0.45

# La bola del minijuego: collider 0.5 x localScale 0.62 (`BallDiameter`).
RADIO_BOLA = 0.31

# (fraccion del radio, cuantos puntos, giro inicial en vueltas)
#
# LOS ANILLOS VAN GIRADOS, y no es un detalle: sin girarlos, los puntos de los
# angulos 0, 90, 180 y 270 caen EXACTAMENTE sobre los ejes — que es justo donde
# estan los bordes de las celdas de un tilemap. Un punto sobre la frontera se
# resuelve para un lado o para el otro segun como este escrito el `<`, y con
# cinco muestras en esa situacion el apoyo se iba para arriba: medido, con el
# centro justo en el borde daba 0.62 en vez de 0.5.
#
# Girando medio paso angular, ninguna muestra toca un eje y la frontera deja de
# tener voto doble.
ANILLOS = ((0.55, 8, 0.5 / 8), (1.0, 12, 0.5 / 12))
MINIMO_APOYO = 0.35


def apoyo(cx, cy, radio, es_hueco):
    """Espejo de `HoleSupport.SupportAt`: que fraccion de la huella tiene piso.

    Se muestrea el centro mas dos anillos. Un solo anillo en el borde medias
    mal: con el cuerpo entrando de a poco en el hueco, los puntos del borde
    pasan todos casi a la vez y el apoyo salta por escalones grandes."""
    muestras = [(cx, cy)]

    for fraccion, cuantos, giro in ANILLOS:
        r = radio * fraccion
        for i in range(cuantos):
            ang = 2.0 * math.pi * (i / float(cuantos) + giro)
            muestras.append((cx + r * math.cos(ang), cy + r * math.sin(ang)))

    con_piso = sum(1 for (x, y) in muestras if not es_hueco(x, y))
    return con_piso / float(len(muestras))


def perdio_apoyo(cx, cy, radio, es_hueco):
    """Espejo de `HoleSupport.LostSupport`."""
    return apoyo(cx, cy, radio, es_hueco) < MINIMO_APOYO


def punto(cx, cy, radio, es_hueco):
    """EL CONTROL: el test viejo, un solo punto."""
    return es_hueco(cx, cy)


# ===================== LOS ESCENARIOS =====================

def borde_recto(x, y):
    """Piso arriba, hueco abajo. La frontera en y = 0."""
    return y < 0.0


def esquina(x, y):
    """Un cuadrante de hueco: abajo y a la derecha del origen."""
    return x > 0.0 and y < 0.0


def celda_de_hueco(x, y):
    """Una sola celda de hueco, de -0.5 a 0.5 en los dos ejes."""
    return abs(x) <= 0.5 and abs(y) <= 0.5


def hueco_ancho(x, y):
    """Un pozo de 4 celdas de ancho."""
    return abs(x) <= 2.0 and abs(y) <= 2.0


print("=" * 74)
print("El apoyo del Centro sobre los huecos")
print("=" * 74)

# ===================================================================
# 1. El muestreo mide bien.
# ===================================================================
print("")
print("-" * 74)
print("El muestreo contra la formula exacta")


def area_exacta_sobre_piso(d, radio):
    """Fraccion del area de un circulo que queda del lado del piso, con el
    centro a distancia `d` del borde recto (positivo = sobre piso)."""
    if d >= radio:
        return 1.0
    if d <= -radio:
        return 0.0

    t = d / radio
    # Area del segmento circular, normalizada.
    return 0.5 + (t * math.sqrt(1.0 - t * t) + math.asin(t)) / math.pi


peor = 0.0
for paso in range(-20, 21):
    d = paso * (RADIO_CENTRO / 20.0)

    medido = apoyo(0.0, d, RADIO_CENTRO, borde_recto)
    exacto = area_exacta_sobre_piso(d, RADIO_CENTRO)

    peor = max(peor, abs(medido - exacto))

print("   mayor diferencia entre lo muestreado y el area real: %.3f" % peor)
chequear(peor < 0.12,
         "el muestreo se aparta %.3f del area real: hacen falta mas puntos" % peor)

# Y en el borde justo tiene que dar la mitad.
medio = apoyo(0.0, 0.0, RADIO_CENTRO, borde_recto)
chequear(abs(medio - 0.5) < 0.08,
         "con el centro justo en el borde el apoyo dio %.2f y deberia ser 0.5" % medio)

# ===================================================================
# 2. Rozar una esquina.
# ===================================================================
print("")
print("-" * 74)
print("Rozar la esquina de un hueco")

# El centro recorre la diagonal, acercandose a la esquina y pasandola.
cayo_nuevo = []
cayo_viejo = []

for paso in range(0, 25):
    # Se mete en el cuadrante del hueco de a poco.
    d = paso * 0.02
    cx, cy = d, -d

    if perdio_apoyo(cx, cy, RADIO_CENTRO, esquina):
        cayo_nuevo.append(d)
    if punto(cx, cy, RADIO_CENTRO, esquina):
        cayo_viejo.append(d)

a_nuevo = min(cayo_nuevo) if cayo_nuevo else None
a_viejo = min(cayo_viejo) if cayo_viejo else None

print("   apoyo con el centro justo en la esquina: %.2f"
      % apoyo(0.0, 0.0, RADIO_CENTRO, esquina))
print("   se cae al meterse:   con apoyo %s   con el test de un punto %s"
      % ("%.2f" % a_nuevo if a_nuevo else "nunca",
         "%.2f" % a_viejo if a_viejo else "nunca"))

# Con el centro justo en la esquina quedan tres cuartos de huella sobre piso.
chequear(apoyo(0.0, 0.0, RADIO_CENTRO, esquina) > 0.6,
         "con el centro en la esquina el apoyo dio %.2f: deberia rondar 0.75"
         % apoyo(0.0, 0.0, RADIO_CENTRO, esquina))

chequear(not perdio_apoyo(0.0, 0.0, RADIO_CENTRO, esquina),
         "rozar la esquina justa sigue tirando al Centro")

# Y puede meterse un buen trecho en el cuadrante antes de caer.
chequear(a_nuevo is None or a_nuevo > 0.2,
         "se cae al meterse solo %.2f en la esquina: sigue siendo estricto" % (a_nuevo or 0))

chequear_control(a_viejo is not None and a_viejo <= 0.02,
                 "el test de un punto tendria que tirarlo apenas toca la esquina")

print("   la esquina ya no lo tira, y el test de un punto si   OK")

# ===================================================================
# 3. El borde recto.
# ===================================================================
print("")
print("-" * 74)
print("Cruzar un borde recto")

cruce = None
for paso in range(0, 60):
    d = -paso * 0.01            # el centro va entrando al hueco
    if perdio_apoyo(0.0, d, RADIO_CENTRO, borde_recto):
        cruce = d
        break

print("   el centro cruza el borde en 0.00 y se cae en %.2f" % cruce)

chequear(cruce is not None, "nunca se cae cruzando un borde recto")
chequear(cruce < 0.0, "se cae ANTES de cruzar el borde: %.2f" % cruce)
chequear(cruce > -RADIO_CENTRO * 0.75,
         "tarda %.2f en caerse tras cruzar el borde: demasiado permisivo" % cruce)

print("   se cae apenas despues de cruzar, no antes   OK")

# ===================================================================
# 4. Los huecos se lo siguen tragando.
# ===================================================================
print("")
print("-" * 74)
print("Los huecos de verdad")

# Encima de una celda de hueco suelta.
chequear(perdio_apoyo(0.0, 0.0, RADIO_CENTRO, celda_de_hueco),
         "parado sobre una celda de hueco entera no se cae: se podria "
         "atravesar un pozo")

# Y cruzandola de lado a lado, en algun momento tiene que caer.
cruzo_sin_caer = True
for paso in range(0, 41):
    cx = -1.0 + paso * 0.05
    if perdio_apoyo(cx, 0.0, RADIO_CENTRO, celda_de_hueco):
        cruzo_sin_caer = False
        break

chequear(not cruzo_sin_caer,
         "el Centro cruzo una celda de hueco de lado a lado sin caerse")

# Un pozo ancho, obviamente.
chequear(perdio_apoyo(0.0, 0.0, RADIO_CENTRO, hueco_ancho),
         "sobre un pozo de 4 celdas no se cae")

print("   una celda de hueco y un pozo ancho lo siguen tragando   OK")

# ===================================================================
# 5. La bola del minijuego, con su propio radio.
# ===================================================================
print("")
print("-" * 74)
print("La bola del minijuego (radio %.2f)" % RADIO_BOLA)

chequear(not perdio_apoyo(0.0, 0.0, RADIO_BOLA, esquina),
         "la bola del minijuego se cae rozando la esquina")

chequear(perdio_apoyo(0.0, 0.0, RADIO_BOLA, celda_de_hueco),
         "la bola del minijuego no se cae sobre una celda de hueco entera")

cruzo = True
for paso in range(0, 41):
    cx = -1.0 + paso * 0.05
    if perdio_apoyo(cx, 0.0, RADIO_BOLA, celda_de_hueco):
        cruzo = False
        break

chequear(not cruzo, "la bola del minijuego cruzo una celda de hueco sin caerse")

print("   mismo juez, mismo comportamiento, con su propio radio   OK")

# ===================================================================
# Dientes.
# ===================================================================
print("")
print("-" * 74)
print("Control: el test de un punto")

esquinas_malas = 0
for paso in range(1, 25):
    d = paso * 0.02
    if punto(d, -d, RADIO_CENTRO, esquina) and not perdio_apoyo(d, -d, RADIO_CENTRO, esquina):
        esquinas_malas += 1

chequear_control(esquinas_malas > 10,
                 "el control no reproduce el bug: tendria que haber muchas "
                 "posiciones donde el punto tira y el apoyo no (hubo %d)"
                 % esquinas_malas)

print("   %d posiciones de esquina donde el test viejo tiraba y el nuevo no"
      % esquinas_malas)

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - las esquinas perdonan, los bordes y los pozos no")
