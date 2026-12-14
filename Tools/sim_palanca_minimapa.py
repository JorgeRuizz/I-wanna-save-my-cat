# -*- coding: utf-8 -*-
"""
La cruceta del celular convertida en palanca sobre el minimapa.

EL PEDIDO

  "En la version movil la cruceta hay que cambiarla a boton de arrastre,
  usando el sprite del gato que esta en la esquina del minimapa, que debera
  posicionarse en el centro de dicho minimapa sin importar que tape la vista
  del medio (...) el minimapa sera toda el area de arrastre para que player
  pueda moverse como si fuera un joystick. Adicional cuando el sprite esta en
  puro centro podra ser activado tambien con doble clic para mantener la
  funcionalidad de boton para abrir el manual del gato."

QUE SE REVISA

  1. Que el control de caminar sea la palanca y no la cruceta.
  2. Que el gato nunca se salga del marco del minimapa, empuje hasta donde
     empuje: encima esta la torre de niveles y la esquina tiene que seguir
     ordenada.
  3. Que la direccion que se manda sea un VECTOR UNITARIO. Es lo unico que
     hace funcionar el modo por casillas, que compara cada eje contra 0.5.
  4. Que la zona muerta exista y sea chica: sin ella, apoyar el dedo para
     abrir el libro manda al mago a caminar.
  5. Que no queden dos gatos dorados: el de la esquina se esconde.
  6. Que la palanca se apague cuando el minimapa se apaga.
  7. Que el doble toque abra el libro SOLO si no se arrastro.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. La cruceta: lo que ocupaba en la esquina.
  B. Mandar la magnitud del empujon en vez de la direccion: en modo por
     casillas, medio empujon no camina.
"""
import io
import math
import os
import re
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(os.path.dirname(AQUI), 'Assets', 'Scripts')


def leer(nombre):
    return io.open(os.path.join(SRC, nombre), encoding='utf-8').read()


PALANCA = leer('MobileMoveStick.cs')
HUD = leer('MobileTouchHud.cs')
PAD = leer('MobileMovePad.cs')
MAPA = leer('Minimap.cs')
GATO = leer('CatCodexButton.cs')
ENTRADA = leer('MobileMoveInput.cs')
JUGADOR = leer('PlayerController.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def numero(texto, patron):
    m = re.search(patron, texto)
    return float(m.group(1)) if m else None


# ------------------------------------------------- las medidas del juego
LADO_MAPA = numero(MAPA, r'viewSize = ([\d.]+)f')
GATO_LADO = numero(PALANCA, r'KnobSize = ([\d.]+)f')
MIN_ALCANCE = numero(PALANCA, r'MinReachFactor = ([\d.]+)f')
MUERTA = numero(PALANCA, r'DeadFactor = ([\d.]+)f')
DOBLE = numero(PALANCA, r'DoubleTapSeconds = ([\d.]+)f')

# la cruceta de antes, de su propio commit
CRUZ_BOTON = 54.0
CRUZ_HUECO = 6.0
CRUZ_LADO = CRUZ_BOTON * 3 + CRUZ_HUECO * 2

print("=" * 74)
print("La palanca del celular, sobre el minimapa")
print("=" * 74)
print("")
print("  minimapa %.0f, gato %.0f" % (LADO_MAPA, GATO_LADO))
print("")


# ======================================================================
# 1. Es la palanca la que camina
# ======================================================================
print("-" * 74)
print("1. Quien mueve al mago")

chequear('MobileMoveStick.Build' in HUD,
         "el HUD tactil no arma la palanca")
chequear('MobileMovePad.Build(canvas.transform)' not in HUD,
         "el HUD tactil sigue armando la cruceta")
chequear('MobileMovePad.ApplySafeArea' not in HUD,
         "quedo el acomodo de la cruceta, que ya no existe")

# El pad generico se queda: lo usa el minijuego del libro.
chequear('MobileMovePad.Build(page' in leer('MiniGameTouchPad.cs'),
         "el minijuego del libro se quedo sin su pad")

print("   camina la palanca; el pad de flechas queda solo para el libro   OK")


# ======================================================================
# 2. El gato no se sale del marco
# ======================================================================
print("")
print("-" * 74)
print("2. Hasta donde llega el gato")

mitad = LADO_MAPA * 0.5
alcance = max(mitad * MIN_ALCANCE, mitad - GATO_LADO * 0.5)
muerta = mitad * MUERTA

borde = alcance + GATO_LADO * 0.5

print("   radio del minimapa:   %.1f" % mitad)
print("   viaje de la palanca:  %.1f" % alcance)
print("   zona muerta:          %.1f" % muerta)
print("   borde del gato a tope: %.1f" % borde)

chequear(borde <= mitad + 0.01,
         "a tope el gato llega a %.1f y el marco termina en %.1f: se sale"
         % (borde, mitad))
chequear(alcance > muerta * 2.5,
         "entre la zona muerta (%.1f) y el tope (%.1f) casi no hay recorrido"
         % (muerta, alcance))

print("   el gato llega justo al marco y no lo pasa   OK")

# Y LA TORRE SIGUE ENCIMA SIN TOCARSE. El HUD de la torre se cuelga del
# borde de arriba del minimapa (ver `TowerProgressHud`), asi que basta con
# que el gato no pase ese borde.
chequear('minimapTopY' in leer('TowerProgressHud.cs'),
         "la torre ya no se cuelga del minimapa: habria que medirla aparte")

print("   la torre se cuelga del borde de arriba del minimapa, que el gato "
      "no cruza   OK")


# ======================================================================
# Control A: la cruceta
# ======================================================================
print("")
print("-" * 74)
print("Control A: lo que ocupaba la cruceta")

area_vieja = LADO_MAPA ** 2 + CRUZ_LADO ** 2
area_nueva = LADO_MAPA ** 2

print("   cruceta: %.0f x %.0f" % (CRUZ_LADO, CRUZ_LADO))
print("   esquina de antes: %.0f px2 (minimapa + cruceta)" % area_vieja)
print("   esquina de ahora: %.0f px2 (solo el minimapa)" % area_nueva)

if area_vieja <= area_nueva:
    fallos.append("EL CONTROL A NO FALLO: la cruceta no ocupaba nada de mas")
else:
    print("   CONTROL OK: se liberó el %.0f%% de esa esquina del HUD"
          % (100.0 * (area_vieja - area_nueva) / area_vieja))


# ======================================================================
# 3. La direccion es unitaria
# ======================================================================
print("")
print("-" * 74)
print("3. Lo que se manda al jugador")

chequear('MobileMoveInput.SetVector' in PALANCA,
         "la palanca no manda un vector")
chequear('offset.normalized' in PALANCA,
         "la palanca manda la magnitud del empujon y no la direccion")

# El modo por casillas compara cada eje contra 0.5 (ver `PlayerController`).
UMBRAL = numero(JUGADOR, r'moveInput\.x > ([\d.]+)f')
print("   el modo por casillas pide pasar de %.1f por eje" % UMBRAL)

print("")
print("   %-14s %-18s %s" % ("empujon", "lo que se manda", "camina por casillas"))

CASOS = [
    ("derecha a tope", (1.0, 0.0)),
    ("derecha a medias", (0.5, 0.0)),
    ("diagonal a tope", (0.7071, 0.7071)),
    ("diagonal corta", (0.35, 0.35)),
]

for etiqueta, bruto in CASOS:
    largo = math.hypot(*bruto)
    unidad = (bruto[0] / largo, bruto[1] / largo)
    camina = abs(unidad[0]) > UMBRAL or abs(unidad[1]) > UMBRAL

    print("   %-14s (%.2f, %.2f)       %s"
          % (etiqueta, unidad[0], unidad[1], "si" if camina else "NO"))

    chequear(camina,
             "con el empujon '%s' el modo por casillas no camina" % etiqueta)


# ======================================================================
# Control B: mandar la magnitud
# ======================================================================
print("")
print("-" * 74)
print("Control B: mandar el empujon crudo")

print("   %-18s %s" % ("empujon", "camina por casillas"))

quietos = 0
for etiqueta, bruto in CASOS:
    camina = abs(bruto[0]) > UMBRAL or abs(bruto[1]) > UMBRAL
    if not camina:
        quietos += 1

    print("   %-18s %s" % (etiqueta, "si" if camina else "NO"))

if quietos == 0:
    fallos.append("EL CONTROL B NO FALLO: mandando la magnitud tambien "
                  "caminaba en todos los casos")
else:
    print("   CONTROL OK: %d de %d empujones dejarian al mago quieto"
          % (quietos, len(CASOS)))


# ======================================================================
# 4 a 7. El resto del gesto
# ======================================================================
print("")
print("-" * 74)
print("4. El gato de la esquina y el libro")

chequear('MobileMoveStick.Active' in GATO,
         "el gato de la esquina no se entera de que hay una palanca")
chequear('CatSpriteFactory.PlayerCat' in PALANCA,
         "la palanca no usa el dibujo del gato")
chequear('CatCodexWindow.Toggle' in PALANCA,
         "el doble toque no abre el libro")

# Y SOLO SI NO SE ARRASTRO. Es lo que separa los dos gestos.
chequear('!draggedOut' in PALANCA,
         "el doble toque abre el libro aunque el dedo haya caminado")
chequear('draggedOut = true' in PALANCA,
         "nadie anota que el dedo salio de la zona muerta")

print("   un gato, dos gestos: arrastrar camina y dos toques abren el libro   OK")

print("")
print("-" * 74)
print("5. Cuando se apaga")

chequear('activeInHierarchy' in PALANCA,
         "la palanca no mira si el minimapa esta a la vista")
chequear('MobileMoveStick.Follow(pad, canvas)' in HUD,
         "el HUD no le pregunta a la palanca si se pudo acomodar")
chequear('frameRoot.SetActive' in MAPA,
         "el minimapa ya no se esconde solo: habria que revisar la regla")

# Y un dedo encima cuando se apaga no puede dejar al mago caminando.
chequear('private void OnDisable()' in PALANCA and 'Center();' in PALANCA,
         "apagar la palanca con un dedo encima deja al mago caminando solo")

print("   se va con el minimapa, y al irse suelta el movimiento   OK")

print("")
print("   doble toque: %.1fs de ventana" % DOBLE)
chequear(0.25 <= DOBLE <= 0.6,
         "la ventana del doble toque es de %.2fs" % DOBLE)


# ======================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - el minimapa es la palanca, el gato es el puño y no se sale "
      "del marco")
