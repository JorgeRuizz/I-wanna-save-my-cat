# -*- coding: utf-8 -*-
"""
La tabla de objetivos con iconos, y el Timer homologado con el HUD nuevo.

EL PEDIDO

  "En lugar de mostrar unicamente un contador (ej. 0/3), mostrar desde el
  inicio 3 iconos miniatura (...) los que todavia no se hayan conseguido en
  escala de grises oscuros, desaturados y apagados; cada vez que consiga uno,
  su icono cambia a su apariencia normal."

  "Rediseñar el Timer y el boton de pantalla completa para que visualmente
  parezcan parte del mismo conjunto: container de habilidades con
  interruptores ON/OFF, HUD del dado, HUD de la coneja."

QUE SE REVISA

  1. Que las cuatro filas con progreso tengan icono, y ninguna escriba 0/3.
  2. Que los iconos quepan en el renglon sin pisar la etiqueta.
  3. Que el apagado sea gris de verdad, y se distinga del encendido.
  4. Que la posicion salga del compositor de texto, como las rayas.
  5. Que el Timer y el boton usen la placa del HUD nuevo.
  6. Que los tonos de esa placa esten definidos una sola vez.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. El contador de texto que habia.
  B. Teñir la Image en vez de pasar el icono a gris.
  C. El rectangulo redondeado viejo del Timer.
"""
import io
import os
import re
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.dirname(AQUI)
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')


def leer(nombre):
    return io.open(os.path.join(SRC, nombre), encoding='utf-8').read()


def numero(texto, patron, nombre):
    m = re.search(patron, texto)
    if m is None:
        print("FALLA: no se pudo leer %s" % nombre)
        sys.exit(1)
    return float(m.group(1))


PANEL = leer('LevelObjectivesPanel.cs')
ICONOS = leer('ObjectiveIconFactory.cs')
ARTE = leer('AbilityHudArt.cs')
TIRA = leer('SwitchableAbilityButtons.cs')
TIMER = leer('LevelTimerDisplay.cs')
PANTALLA = leer('FullscreenToggle.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


print("=" * 74)
print("Objetivos con iconos, y el Timer homologado")
print("=" * 74)


# ====================================================================
# 1. Las filas con progreso
# ====================================================================
print("")
print("-" * 74)
print("1. Las filas de la lista")
print("")

filas = re.findall(r'Line\("([^"]+)",[^;]*?ObjectiveIcon\.(\w+)\)', PANEL, re.S)
for etiqueta, icono in filas:
    print("   %-24s %s" % (etiqueta, icono))

chequear(len(filas) == 4,
         "hay %d filas con icono y tendrian que ser cuatro" % len(filas))

# Y ninguna escribe el contador.
chequear('have + "/" + total' not in PANEL,
         "la lista sigue escribiendo el contador de texto")

# Cada objetivo con su dibujo, y ninguno repetido.
usados = [i for _, i in filas]
chequear(len(set(usados)) == len(usados),
         "dos objetivos comparten el mismo icono: %s" % usados)

declarados = re.findall(r'^    (\w+),$', ICONOS, re.M)
for _, icono in filas:
    chequear(icono in declarados,
             "`ObjectiveIcon.%s` no existe en la fabrica" % icono)

print("")
print("   cuatro filas, cuatro dibujos distintos, cero contadores   OK")


# ====================================================================
# 2. Que quepan
# ====================================================================
print("")
print("-" * 74)
print("2. Si entran en el renglon")
print("")

LADO = numero(PANEL, r'PipSize = ([\d.]+)f', 'el lado del icono')
AIRE = numero(PANEL, r'PipGap = ([\d.]+)f', 'el aire entre iconos')
BORDE = numero(PANEL, r'PipInset = ([\d.]+)f', 'su margen')
ALTO_FILA = numero(PANEL, r'RowHeight = ([\d.]+)f', 'el alto de fila')
ANCHO = numero(PANEL, r'PanelWidth = ([\d.]+)f', 'el ancho del panel')
RELLENO = numero(PANEL, r'    private const float Padding = ([\d.]+)f', 'el relleno')
LETRA = numero(PANEL, r'BuildText\("Lista", (\d+)', 'la letra de la lista')

POR_FILA = 3.0     # los 3 que pide el pedido
ancho_iconos = BORDE + POR_FILA * LADO + (POR_FILA - 1) * AIRE
ancho_util = ANCHO - RELLENO * 2

# La etiqueta mas larga de las cuatro, a ojo de ancho medio de letra. Una
# fuente de pixel ocupa algo mas de medio alto por caracter.
mas_larga = max(len(e) for e, _ in filas) + 2   # la marca y su espacio
ancho_etiqueta = mas_larga * LETRA * 0.55

print("   panel %.0f, utiles %.0f" % (ANCHO, ancho_util))
print("   %d iconos de %.0f ocupan %.0f" % (POR_FILA, LADO, ancho_iconos))
print("   la etiqueta mas larga (%s) ocupa unos %.0f"
      % (max((e for e, _ in filas), key=len), ancho_etiqueta))
print("   sobran %.0f" % (ancho_util - ancho_iconos - ancho_etiqueta))

chequear(ancho_etiqueta + ancho_iconos <= ancho_util,
         "los iconos y la etiqueta no entran juntos en el renglon")
chequear(LADO <= ALTO_FILA,
         "el icono mide %.0f y el renglon %.0f: se sale de su fila"
         % (LADO, ALTO_FILA))

print("   entran, y el icono no se sale de su renglon   OK")


# ====================================================================
# 3. El apagado
# ====================================================================
print("")
print("-" * 74)
print("3. Encendido contra apagado")
print("")

LUZ = numero(ICONOS, r'DimmedLight = ([\d.]+)f', 'cuanta luz le queda')

# La fabrica pasa a gris por luminancia y despues oscurece. Con los tonos
# que usa cada icono, esto es lo que queda.
TONOS = {
    'Book': (0x9A, 0x43, 0x2C),
    'MiniGame': (0xE0, 0xB0, 0x3A),
    'Rift': (0x85, 0x47, 0xC6),
    'Key': (0xB9, 0xC3, 0xD0),
}

print("   %-10s %12s %10s" % ("icono", "encendido", "apagado"))
for nombre, (r, g, b) in TONOS.items():
    lum = 0.2126 * r + 0.7152 * g + 0.0722 * b
    apagado = lum * LUZ

    print("   %-10s %9.0f lum %7.0f lum" % (nombre, lum, apagado))

    # Tiene que verse claramente mas apagado que el encendido.
    chequear(apagado < lum * 0.5,
             "el `%s` apagado queda en %.0f contra %.0f: no se nota la "
             "diferencia" % (nombre, apagado, lum))

    # Y seguir distinguiendose del papel caqui, que ronda los 180 de
    # luminancia: un icono apagado tiene que leerse como silueta.
    chequear(apagado < 120,
             "el `%s` apagado queda en %.0f, demasiado claro contra el "
             "papel" % (nombre, apagado))

# Y gris de VERDAD: los tres canales iguales.
chequear('new Color32(gray, gray, gray, p.a)' in ICONOS,
         "el apagado no deja los tres canales iguales: no es escala de grises")

print("")
print("   todos bajan a la misma escala de grises, y oscuros   OK")

print("")
print("Control B: teñir la `Image` en vez de pasar a gris")
print("")
print("   El tinte de una `Image` MULTIPLICA. Con el mismo gris encima, cada")
print("   icono conservaria su color:")
GRIS = 0.34
for nombre, (r, g, b) in TONOS.items():
    tr, tg, tb = r * GRIS, g * GRIS, b * GRIS
    sat = (max(tr, tg, tb) - min(tr, tg, tb))
    print("   %-10s queda en (%3.0f,%3.0f,%3.0f), %.0f de diferencia entre canales"
          % (nombre, tr, tg, tb, sat))

peor = max((max(r, g, b) - min(r, g, b)) * GRIS for r, g, b in TONOS.values())
if peor < 10:
    fallos.append("EL CONTROL B NO FALLO: teñir ya daba gris")
else:
    print("")
    print("   CONTROL OK: hasta %.0f puntos de diferencia entre canales — el" % peor)
    print("   morado seguiria morado y el dorado seguiria dorado, y lo pedido")
    print("   es escala de grises.")


# ====================================================================
# 4. De donde sale la posicion
# ====================================================================
print("")
print("-" * 74)
print("4. Donde se para cada icono")

chequear('cachedTextGenerator' in PANEL and 'LayPips' in PANEL,
         "los iconos no le preguntan al compositor donde quedo su renglon")
chequear('startCharIdx' in PANEL,
         "no se busca el renglon de cada fila: una etiqueta que se parta en "
         "dos dejaria sus iconos en el renglon equivocado")
chequear('visibleChars' in PANEL,
         "se cuentan los caracteres del `StringBuilder` y no los VISIBLES: "
         "las etiquetas de color del texto enriquecido no se dibujan y "
         "correrian la cuenta")
# Una llamada por cada sitio donde se rearma la lista, que son los mismos
# donde se recolocan las rayas: si manana aparece un tercero, esto lo caza.
chequear(PANEL.count('LayPips();') == PANEL.count('LayRules();'),
         "los iconos se recolocan %d veces y las rayas %d: hay un sitio "
         "donde se rearma la lista y los iconos se quedan donde estaban"
         % (PANEL.count('LayPips();'), PANEL.count('LayRules();')))

print("   misma receta que las rayas del cuaderno   OK")


# ====================================================================
# 5 y 6. El Timer y la placa
# ====================================================================
print("")
print("-" * 74)
print("5. El Timer y el boton de pantalla completa")
print("")

for nombre, fuente in (("Timer", TIMER), ("pantalla completa", PANTALLA)):
    usa_placa = 'AbilityHudArt.Plate' in fuente
    usa_viejo = 'UIPanelFactory.RoundedWhite()' in fuente

    print("   %-20s placa nueva: %-4s rectangulo viejo: %s"
          % (nombre, "si" if usa_placa else "NO", "si" if usa_viejo else "no"))

    chequear(usa_placa, "el %s no usa la placa del HUD nuevo" % nombre)
    chequear(not usa_viejo,
             "el %s sigue armado con el rectangulo redondeado viejo" % nombre)

# La misma placa que los tres de referencia.
chequear('AbilityHudArt.Plate' in TIRA,
         "la tira de habilidades dejo de usar la placa: ya no son la misma "
         "familia")

print("")
print("   los dos comparten placa con la tira, el dado y la coneja   OK")

print("")
print("-" * 74)
print("6. Los tonos, en un solo lado")

for tono in ('PlateOn', 'PlateOff', 'StripBackground', 'PlateIcon'):
    chequear(tono in ARTE, "`AbilityHudArt` no define `%s`" % tono)
    chequear('AbilityHudArt.' + tono in TIRA,
             "la tira define su propio `%s` en vez de leer el compartido" % tono)

chequear('new Color(0.68f, 0.71f, 0.82f)' not in TIRA,
         "quedo una copia del tono apagado escrita a mano en la tira")

print("   los cuatro viven en `AbilityHudArt` y la tira los lee de ahi   OK")


# ====================================================================
print("")
print("-" * 74)
print("Control A: el contador de texto")
print("")
print("   La lista escribia `have + \"/\" + total`, o sea \"0/3\". Para saber")
print("   cuanto falta habia que LEER y restar; con tres dibujos apagados que")
print("   se van encendiendo, se ve de un vistazo.")
if 'have + "/" + total' in PANEL:
    fallos.append("EL CONTROL A NO FALLO: el contador sigue ahi")
else:
    print("   CONTROL OK: ya no se escribe.")

print("")
print("Control C: el rectangulo redondeado del Timer")
print("")
print("   Eran dos `UIPanelFactory.RoundedWhite()` encimados, uno de borde y")
print("   otro de relleno: el lenguaje de la interfaz anterior, al lado de")
print("   una tira de habilidades que ya usaba placa dibujada.")
if 'UIPanelFactory.RoundedWhite()' in TIMER:
    fallos.append("EL CONTROL C NO FALLO: el Timer sigue con el rectangulo")
else:
    print("   CONTROL OK: ya no queda ninguno.")


print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - el progreso se ve, y el Timer entro a la familia del HUD")
