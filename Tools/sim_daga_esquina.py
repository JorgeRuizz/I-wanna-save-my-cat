# -*- coding: utf-8 -*-
"""
El boton de daga del celular, mudado a la esquina del pulgar derecho.

EL PEDIDO

  "siguiendo con el hud del movil hay que reacomodar y reajustar los elementos
  necesarios para poner el boton de daga en otra posicion mas comoda para el
  pulgar derecho - determina tu cual es esa posicion, ubica el boton daga en
  esa nueva posicion y reajusta en cadena todo hud que necesite moverse: por
  ejemplo si necesitas mover objetivos hacia arriba cuida que no choque con
  las card de maldiciones. O tal vez arriba de los objetivos y cuidando un max
  height de los objetivos poniendole scroll si hace falta."

  "Homologa el diseño de la daga usando el mismo que usa de daga en la tienda
  (...) mejor el sprite homologado que sea el de la velocidad de la daga."

QUE SE REVISA

  1. Que el boton este clavado en la esquina de abajo a la derecha y que haya
     dejado de perseguir al mago.
  2. Que el pulgar derecho lo alcance sin mover la mano.
  3. Que el blanco tactil llegue a los 48 dp que pide el principio 6 del
     PLAN_VERSION_MOVIL, en las pantallas que existen de verdad.
  4. Que nada del HUD quede debajo del boton, y que el aire entre las piezas
     de esa columna sea exactamente el que ya habia.
  5. Que el panel de objetivos, subido, no choque con la carta de maldicion.
  6. Que la barra de compra rapida siga entera.
  7. Que la esquina se preste cuando hay que colocar una trampa.
  8. Que el dibujo sea el de VELOCIDAD DE DAGA de la Tienda.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Correr la fila de contadores a la izquierda en vez de subirla, que era lo
     primero que se probo.
  B. No mover nada y dejar los contadores donde estaban.
  C. El boton persiguiendo al mago, como estaba hasta ahora.
  D. Los 62 pixeles que media ese boton, contra los 48 dp.
"""
import io
import math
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
        print("FALLA: no se pudo leer %s del codigo" % nombre)
        sys.exit(1)
    return float(m.group(1))


HUECO = leer('MobileHudSpace.cs')
DAGA = leer('MobileDaggerButton.cs')
BANCO = leer('EnergyCenterBankHud.cs')
HUEVOS = leer('SecretEggCounter.cs')
DEUDA = leer('MirrorDebtHud.cs')
OBJETIVOS = leer('LevelObjectivesPanel.cs')
TIENDA_RAPIDA = leer('QuickShopBar.cs')
CARTA = leer('CurseStatusWindow.cs')
TIRA = leer('AbilitiesHudIconStyler.cs')
NAIPE = leer('AbilityCardFactory.cs')
GRIETA = leer('RiftCurse.cs')
TIENDA = leer('Shop.cs')
HUD_TACTIL = leer('MobileTouchHud.cs')
COLOCACION = leer('PlacementControlsBar.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


# ====================================================================
# Las medidas, leidas del juego
# ====================================================================
LADO = numero(HUECO, r'DaggerSize = ([\d.]+)f', 'el lado del boton')
MARGEN_DAGA = numero(HUECO, r'DaggerMargin = ([\d.]+)f', 'su margen')
AIRE = numero(HUECO, r'Gap = ([\d.]+)f', 'el aire del boton')
SUBE = MARGEN_DAGA + LADO + AIRE

ANCHO, ALTO = 1280.0, 720.0
m = re.search(r'DesignResolution = new Vector2\(([\d.]+)f, ([\d.]+)f\)', HUD_TACTIL)
if m:
    ANCHO, ALTO = float(m.group(1)), float(m.group(2))

MARGEN_FILA = numero(BANCO, r'BottomMargin = ([\d.]+)f', 'el margen de la fila')
ANCHO_HUEVOS = numero(BANCO, r'EggCounterWidth = ([\d.]+)f', 'el ancho de huevos')
AIRE_FILA = numero(BANCO, r'    private const float Gap = ([\d.]+)f', 'el aire de la fila')
ANCHO_RANURA = numero(BANCO, r'Width = ([\d.]+)f', 'el ancho de una ranura')
ALTO_RANURA = numero(BANCO, r'Height = ([\d.]+)f', 'el alto de una ranura')

MARGEN_DER = numero(OBJETIVOS, r'RightMargin = ([\d.]+)f', 'el margen derecho')
APOYO = numero(OBJETIVOS, r'BottomOffset = ([\d.]+)f', 'el apoyo de objetivos')
ANCHO_PANEL = numero(OBJETIVOS, r'PanelWidth = ([\d.]+)f', 'el ancho del panel')
ALTO_RENGLON = numero(OBJETIVOS, r'RowHeight = ([\d.]+)f', 'el alto del renglon')
RELLENO = numero(OBJETIVOS, r'    private const float Padding = ([\d.]+)f', 'el relleno')

CELDAS = numero(TIENDA_RAPIDA, r'EntryCount = (\d+)', 'las celdas de la tienda')
ANCHO_CELDA = numero(TIENDA_RAPIDA, r'buttonWidth = (\d+)', 'el ancho de celda')
AIRE_CELDA = numero(TIENDA_RAPIDA, r'buttonSpacing = ([\d.]+)f', 'el aire de celda')
BORDE_TIENDA = numero(TIENDA_RAPIDA, r'layout.padding = new RectOffset\((\d+)', 'su borde')

CARTA_Y = numero(CARTA, r'DefaultY = -([\d.]+)f', 'la altura de la carta')
CARTA_AIRE = numero(CARTA, r'GapUnderStrip = ([\d.]+)f', 'el aire bajo la tira')
CARTA_BARRA = numero(CARTA, r'BarHeight = ([\d.]+)f', 'la barra de la carta')
CARTA_PIPS = numero(CARTA, r'PipRowHeight = ([\d.]+)f', 'los pips de la carta')
CARTA_ANCHO = numero(NAIPE, r'CardWidth = ([\d.]+)f', 'el ancho del naipe')
CARTA_ALTO = numero(NAIPE, r'CardHeight = ([\d.]+)f', 'el alto del naipe')

TIRA_Y = numero(TIRA, r'topMarginY = -([\d.]+)f', 'el margen de la tira')
TIRA_ESCALA = numero(TIRA, r'rowScale = ([\d.]+)f', 'la escala de la tira')
TIRA_BRILLO = numero(TIRA, r'glowSizeFactor = ([\d.]+)f', 'el resplandor')
TIRA_LATIDO = numero(TIRA, r'readyPulseScale = ([\d.]+)f', 'el latido')

MARGEN_COLOCA = numero(COLOCACION, r'    private const float Margin = ([\d.]+)f',
                       'el margen de la barra de colocacion')
LADO_COLOCA = numero(COLOCACION, r'ButtonSize = ([\d.]+)f', 'sus botones')
AIRE_COLOCA = numero(COLOCACION, r'    private const float Gap = ([\d.]+)f', 'su aire')


# ====================================================================
# Las filas de habilidades, medidas de la escena
# ====================================================================
# La carta de maldicion se cuelga del final de la tira, y el final de la tira
# depende de cuanto mide una fila. Las filas son objetos de la escena, asi que
# el numero no esta en ningun .cs: hay que ir a buscarlo.
def medir_fila_de_la_escena():
    ruta = os.path.join(RAIZ, 'Assets', 'Scenes', 'SampleScene.unity')
    texto = io.open(ruta, encoding='utf-8').read()

    objetos = {}
    for bloque in texto.split('\n--- '):
        cab = re.match(r'!u!(\d+) &(\d+)', bloque)
        if cab:
            objetos[cab.group(2)] = (cab.group(1), bloque)

    for ident, (tipo, cuerpo) in objetos.items():
        if tipo != '1':
            continue
        nombre = re.search(r'm_Name: (.+)', cuerpo)
        if nombre is None or nombre.group(1).strip() != 'Dash Hud Row':
            continue

        for comp in re.findall(r'component: \{fileID: (\d+)\}', cuerpo):
            if objetos.get(comp, ('', ''))[0] != '224':
                continue

            rect = objetos[comp][1]
            alto = re.search(r'm_SizeDelta: \{x: [-\d.]+, y: ([-\d.]+)\}', rect)
            hijos = re.findall(r'- \{fileID: (\d+)\}',
                               rect.split('m_Children:')[1].split('m_Father:')[0])
            if alto is None or len(hijos) < 2:
                continue

            # El icono es el hijo 1: lo dice `AbilitiesHudIconStyler`
            # ("rowTransform.GetChild(1)").
            icono = objetos.get(hijos[1])
            if icono is None:
                continue
            lado = re.search(r'm_SizeDelta: \{x: ([-\d.]+)', icono[1])
            if lado is None:
                continue

            return float(alto.group(1)), float(lado.group(1))

    return None, None


ALTO_FILA, LADO_ICONO = medir_fila_de_la_escena()
if ALTO_FILA is None:
    print("FALLA: no se pudo medir 'Dash Hud Row' en SampleScene.unity")
    sys.exit(1)


print("=" * 74)
print("El boton de daga, en la esquina del pulgar derecho")
print("=" * 74)
print("")
print("  espacio de diseño tactil: %.0f x %.0f" % (ANCHO, ALTO))
print("  boton: %.0f de lado, a %.0f del borde" % (LADO, MARGEN_DAGA))
print("  la columna de la derecha sube: %.0f" % SUBE)
print("")


# ====================================================================
# 1. Clavado en la esquina
# ====================================================================
print("-" * 74)
print("1. Donde vive el boton")

chequear('rect.anchorMin = new Vector2(1f, 0f)' in DAGA,
         "el boton no esta anclado a la esquina de abajo a la derecha")
chequear('rect.pivot = new Vector2(1f, 0f)' in DAGA,
         "el pivote no es la esquina: el boton creceria hacia afuera")
chequear('WorldToScreenPoint' not in DAGA,
         "el boton sigue traduciendo la posicion del mago: todavia lo persigue")
chequear('ScreenPointToLocalPointInRectangle' not in DAGA,
         "quedo la cuenta de seguir al mago")
chequear('ScreenOffset' not in DAGA,
         "quedo el corrimiento con el que se pegaba al mago")

# Y la Safe Area se sigue aplicando por cuadro: la esquina de abajo a la
# derecha es justo donde el telefono pone su barra de gestos.
chequear('SafeAreaInsets' in DAGA,
         "el boton ya no cuenta el area segura, y esa esquina es la del gesto")
chequear('MobileHudSpace.DaggerMargin' in DAGA,
         "el boton no usa el margen compartido")

print("   anclado a la esquina, sin rastro del seguimiento al mago   OK")


# ====================================================================
# 2. El pulgar derecho
# ====================================================================
print("")
print("-" * 74)
print("2. Si el pulgar llega sin mover la mano")
print("")
print("   EL MODELO. Con el telefono agarrado con las dos manos en paisaje,")
print("   la base del pulgar derecho queda en la esquina de abajo a la")
print("   derecha y barre un arco de unos 45 mm sin que la mano se mueva.")
print("   Para pasar de mm a pixeles de diseño: el lado corto de un telefono")
print("   de 6.1 pulgadas mide ~68 mm y es el que ocupan los %.0f pixeles de"
      % ALTO)
print("   alto del espacio de diseño.")
print("")

MM_LADO_CORTO = 68.0
MM_POR_PX = MM_LADO_CORTO / ALTO
ARCO_MM = 45.0
ARCO_PX = ARCO_MM / MM_POR_PX

print("   1 pixel de diseño = %.4f mm" % MM_POR_PX)
print("   arco comodo = %.0f mm = %.0f pixeles" % (ARCO_MM, ARCO_PX))
print("")

# El boton, con pivote en la esquina: su centro queda a media medida.
centro_daga = (ANCHO - MARGEN_DAGA - LADO * 0.5, MARGEN_DAGA + LADO * 0.5)
base_pulgar = (ANCHO, 0.0)


def distancia(a, b):
    return math.hypot(a[0] - b[0], a[1] - b[1])


d_daga = distancia(centro_daga, base_pulgar)

print("   centro del boton: (%.0f, %.0f)" % centro_daga)
print("   distancia a la base del pulgar: %.0f px = %.0f mm"
      % (d_daga, d_daga * MM_POR_PX))

chequear(d_daga <= ARCO_PX,
         "el boton queda a %.0f mm de la base del pulgar y el arco comodo es "
         "de %.0f mm" % (d_daga * MM_POR_PX, ARCO_MM))

# Y del lado correcto de la pantalla. El plan ya lo tenia escrito.
chequear(centro_daga[0] > ANCHO * 0.5,
         "el boton cayo en la mitad izquierda, que es la del otro pulgar")

print("   dentro del arco y en la mitad derecha, que es la que el")
print("   PLAN_VERSION_MOVIL le asigna a las acciones   OK")


# ====================================================================
# Control C: el boton persiguiendo al mago
# ====================================================================
print("")
print("-" * 74)
print("Control C: el boton pegado al mago")
print("")

LADO_VIEJO = 62.0
mitad = LADO_VIEJO * 0.5

# El mago puede estar en cualquier parte de lo que la camara muestra, y el
# boton se apoyaba en el borde cuando el mago caminaba contra una pared.
PASOS = 60
muestras = []
for i in range(PASOS):
    for j in range(PASOS):
        x = mitad + (ANCHO - LADO_VIEJO) * i / (PASOS - 1.0)
        y = mitad + (ALTO - LADO_VIEJO) * j / (PASOS - 1.0)
        muestras.append((x, y))

fuera = [p for p in muestras if distancia(p, base_pulgar) > ARCO_PX]
otra_mano = [p for p in muestras if p[0] < ANCHO * 0.5]
persecucion = distancia((mitad, ALTO - mitad), (ANCHO - mitad, mitad))

print("   %d posiciones posibles del boton" % len(muestras))
print("   fuera del arco del pulgar:      %5.1f%%"
      % (100.0 * len(fuera) / len(muestras)))
print("   en la mitad del otro pulgar:    %5.1f%%"
      % (100.0 * len(otra_mano) / len(muestras)))
print("   lo mas lejos que puede irse:    %.0f px = %.0f mm"
      % (persecucion, persecucion * MM_POR_PX))

if not fuera or not otra_mano:
    fallos.append("EL CONTROL C NO FALLO: el boton pegado al mago caia "
                  "siempre al alcance del pulgar derecho")
else:
    print("")
    print("   CONTROL OK: %.0f%% de las veces hay que mover la mano y %.0f%% de"
          % (100.0 * len(fuera) / len(muestras),
             100.0 * len(otra_mano) / len(muestras)))
    print("   las veces el boton de ataque esta del lado del pulgar que")
    print("   camina. Clavado en la esquina: 0% y 0%.")


# ====================================================================
# 3. Los 48 dp
# ====================================================================
print("")
print("-" * 74)
print("3. El blanco tactil, en las pantallas que existen")
print("")
print("   48 dp es lo que pide el principio 6 del PLAN_VERSION_MOVIL. No son")
print("   48 pixeles de este Canvas: hay que pasar por la escala del")
print("   CanvasScaler tactil (Expand sobre %.0f x %.0f, o sea"
      % (ANCHO, ALTO))
print("   min(ancho/%.0f, alto/%.0f)) y dividir por la densidad." % (ANCHO, ALTO))
print("")

chequear('ScreenMatchMode.Expand' in HUD_TACTIL,
         "el Canvas tactil ya no usa Expand: la cuenta de dp cambia")

PEDIDO_DP = 48.0

# (nombre, ancho px, alto px, puntos por pulgada)
APARATOS = [
    ("720 x 1280   5.0\"", 1280, 720, 294),
    ("1080 x 1920  5.5\"", 1920, 1080, 403),
    ("1080 x 2400  6.5\"", 2400, 1080, 405),
    ("1440 x 3200  6.8\"", 3200, 1440, 525),
]

print("   %-20s %6s %8s %9s %9s" % ("pantalla (paisaje)", "escala", "densidad",
                                    "%.0f px" % LADO, "%.0f px" % LADO_VIEJO))

flojos_nuevo = 0
flojos_viejo = 0
for nombre, w, h, ppp in APARATOS:
    escala = min(w / ANCHO, h / ALTO)
    densidad = ppp / 160.0
    dp_nuevo = LADO * escala / densidad
    dp_viejo = LADO_VIEJO * escala / densidad

    if dp_nuevo < PEDIDO_DP - 0.5:
        flojos_nuevo += 1
    if dp_viejo < PEDIDO_DP - 0.5:
        flojos_viejo += 1

    print("   %-20s %6.2f %8.2f %7.1f dp %6.1f dp"
          % (nombre, escala, densidad, dp_nuevo, dp_viejo))

chequear(flojos_nuevo == 0,
         "el boton de %.0f no llega a los %.0f dp en %d de las %d pantallas"
         % (LADO, PEDIDO_DP, flojos_nuevo, len(APARATOS)))

print("")
print("   el boton de %.0f llega a los %.0f dp en las %d   OK"
      % (LADO, PEDIDO_DP, len(APARATOS)))


# ====================================================================
# Control D: los 62 de antes
# ====================================================================
print("")
print("-" * 74)
print("Control D: el boton de %.0f que tenia cuando perseguia al mago"
      % LADO_VIEJO)

if flojos_viejo == 0:
    fallos.append("EL CONTROL D NO FALLO: con %.0f pixeles ya se llegaba a los "
                  "%.0f dp" % (LADO_VIEJO, PEDIDO_DP))
else:
    print("   CONTROL OK: se quedaba corto en %d de las %d pantallas"
          % (flojos_viejo, len(APARATOS)))


# ====================================================================
# 4. La cascada: que nada quede debajo del boton
# ====================================================================
print("")
print("-" * 74)
print("4. La columna de abajo a la derecha")
print("")

# El codigo tiene que leer el numero de un solo lado.
chequear('MobileHudSpace.ColumnLift' in BANCO,
         "el contador del banco no sube con el boton")
chequear('MobileHudSpace.ColumnLift' in HUEVOS,
         "el contador de huevos no sube con el boton")
chequear('EnergyCenterBankHud.RowY' in DEUDA,
         "el contador de la deuda no comparte la altura de la fila")
chequear('MobileHudSpace.ColumnLift' in OBJETIVOS,
         "el panel de objetivos no sube con el boton")


def caja(x0, y0, w, h):
    return (x0, y0, x0 + w, y0 + h)


def se_pisan(a, b):
    return (a[0] < b[2] and b[0] < a[2] and a[1] < b[3] and b[1] < a[3])


def hueco_vertical(abajo, arriba):
    return arriba[1] - abajo[3]


def derecha(ancho_pieza, margen):
    return ANCHO - margen - ancho_pieza


# El panel de objetivos desplegado: titulo, aire, renglones y relleno.
RENGLONES = 5.0
ALTO_PANEL = ALTO_RENGLON + 6.0 + ALTO_RENGLON * RENGLONES + RELLENO

ANCHO_TIENDA = BORDE_TIENDA * 2 + CELDAS * ANCHO_CELDA + (CELDAS - 1) * AIRE_CELDA

PIEZAS = [
    ("daga", caja(derecha(LADO, MARGEN_DAGA), MARGEN_DAGA, LADO, LADO)),
    ("huevos", caja(derecha(ANCHO_HUEVOS, MARGEN_FILA), MARGEN_FILA + SUBE,
                    ANCHO_HUEVOS, ALTO_RANURA)),
    ("banco", caja(derecha(ANCHO_RANURA,
                           MARGEN_FILA + ANCHO_HUEVOS + AIRE_FILA),
                   MARGEN_FILA + SUBE, ANCHO_RANURA, ALTO_RANURA)),
    ("deuda", caja(derecha(ANCHO_RANURA,
                           MARGEN_FILA + ANCHO_HUEVOS + AIRE_FILA
                           + ANCHO_RANURA + AIRE_FILA),
                   MARGEN_FILA + SUBE, ANCHO_RANURA, ALTO_RANURA)),
    ("objetivos", caja(derecha(ANCHO_PANEL, MARGEN_DER), APOYO + SUBE,
                       ANCHO_PANEL, ALTO_PANEL)),
    ("compra rapida", caja((ANCHO - ANCHO_TIENDA) * 0.5, 14.0,
                           ANCHO_TIENDA, 121.0)),
]

print("   %-16s %18s %18s" % ("pieza", "x", "y"))
for nombre, c in PIEZAS:
    print("   %-16s %8.0f .. %-7.0f %8.0f .. %-7.0f"
          % (nombre, c[0], c[2], c[1], c[3]))

print("")
for i in range(len(PIEZAS)):
    for j in range(i + 1, len(PIEZAS)):
        na, ca = PIEZAS[i]
        nb, cb = PIEZAS[j]
        chequear(not se_pisan(ca, cb), "'%s' y '%s' se pisan" % (na, nb))

print("   ninguna de las %d piezas se pisa con otra   OK" % len(PIEZAS))

caja_daga = dict(PIEZAS)['daga']
caja_fila = dict(PIEZAS)['huevos']
caja_panel = dict(PIEZAS)['objetivos']

aire_daga_fila = hueco_vertical(caja_daga, caja_fila)
aire_fila_panel = hueco_vertical(caja_fila, caja_panel)

print("")
print("   aire entre el boton y la fila de contadores: %.0f" % aire_daga_fila)
print("   aire entre la fila y el panel de objetivos:  %.0f" % aire_fila_panel)

chequear(aire_daga_fila >= AIRE,
         "entre el boton y los contadores quedan %.0f pixeles y el minimo de "
         "esta esquina es %.0f" % (aire_daga_fila, AIRE))

# EL AIRE DE ANTES SE MANTIENE SOLO. Es la razon de subirlos a todos lo mismo:
# el hueco entre la fila y el panel es el que ya habia, sin recalcularlo.
aire_original = APOYO - (MARGEN_FILA + ALTO_RANURA)
chequear(abs(aire_fila_panel - aire_original) < 0.01,
         "el aire entre la fila y el panel cambio de %.0f a %.0f al subirlos"
         % (aire_original, aire_fila_panel))

print("   y es el mismo %.0f que habia antes de mover nada   OK" % aire_original)


# ====================================================================
# Control A: correr la fila a la izquierda
# ====================================================================
print("")
print("-" * 74)
print("Control A: correr la fila de contadores en vez de subirla")
print("")

corrido = MARGEN_FILA + SUBE + ANCHO_HUEVOS + AIRE_FILA + ANCHO_RANURA + AIRE_FILA
caja_deuda_corrida = caja(derecha(ANCHO_RANURA, corrido), MARGEN_FILA,
                          ANCHO_RANURA, ALTO_RANURA)
caja_tienda = dict(PIEZAS)['compra rapida']

hueco = caja_deuda_corrida[0] - caja_tienda[2]

print("   la barra de compra rapida son %.0f celdas de %.0f: %.0f de ancho"
      % (CELDAS, ANCHO_CELDA, ANCHO_TIENDA))
print("   centrada, su borde derecho queda en %.0f" % caja_tienda[2])
print("   la deuda corrida empezaria en     %.0f" % caja_deuda_corrida[0])
print("   aire entre las dos:               %.0f" % hueco)

if hueco >= AIRE_FILA:
    fallos.append("EL CONTROL A NO FALLO: corrida a la izquierda, la fila "
                  "dejaba %.0f pixeles de aire" % hueco)
else:
    print("")
    print("   CONTROL OK: %.0f pixeles entre dos placas del HUD, cuando esta"
          % hueco)
    print("   misma fila se separa %.0f de sus propios vecinos. Por eso sube."
          % AIRE_FILA)


# ====================================================================
# Control B: no mover nada
# ====================================================================
print("")
print("-" * 74)
print("Control B: dejar los contadores donde estaban")
print("")

quietas = [
    ("huevos", caja(derecha(ANCHO_HUEVOS, MARGEN_FILA), MARGEN_FILA,
                    ANCHO_HUEVOS, ALTO_RANURA)),
    ("banco", caja(derecha(ANCHO_RANURA,
                           MARGEN_FILA + ANCHO_HUEVOS + AIRE_FILA),
                   MARGEN_FILA, ANCHO_RANURA, ALTO_RANURA)),
    ("objetivos", caja(derecha(ANCHO_PANEL, MARGEN_DER), APOYO,
                       ANCHO_PANEL, ALTO_PANEL)),
]

pisadas = [n for n, c in quietas if se_pisan(c, caja_daga)]
print("   quedarian debajo del boton: %s"
      % (", ".join(pisadas) if pisadas else "ninguna"))

if not pisadas:
    fallos.append("EL CONTROL B NO FALLO: el boton no tapaba nada de lo que "
                  "ya vivia en esa esquina")
else:
    print("   CONTROL OK: %d de %d piezas de esa esquina quedan debajo del dedo"
          % (len(pisadas), len(quietas)))


# ====================================================================
# 5. La carta de maldicion
# ====================================================================
print("")
print("-" * 74)
print("5. El panel de objetivos contra la carta de maldicion")
print("")
print("   La carta se cuelga del final de la tira de habilidades, y el final")
print("   de la tira es el peor caso calculado: la fila con el resplandor")
print("   encendido y el latido en su punto mas alto (ver")
print("   AbilitiesHudIconStyler.MeasureStripBottom).")
print("")

brillo = LADO_ICONO * TIRA_BRILLO
alcance = max(ALTO_FILA, ALTO_FILA * 0.5 + brillo * 0.5)
pico = 1.0 + TIRA_LATIDO
fin_tira = -TIRA_Y - TIRA_ESCALA * pico * alcance

carta_y = min(-CARTA_Y, fin_tira - CARTA_AIRE)
carta_alta = CARTA_ALTO + CARTA_BARRA + CARTA_PIPS
carta_piso = ALTO - (-carta_y + carta_alta)

print("   fila de habilidad: %.0f de alto, icono de %.0f, resplandor de %.0f"
      % (ALTO_FILA, LADO_ICONO, brillo))
print("   la tira termina en        %8.1f" % fin_tira)
print("   la carta se cuelga en     %8.1f (tope %.0f)" % (carta_y, -CARTA_Y))
print("   la carta mide            %8.0f" % carta_alta)
print("   su borde de abajo queda a %8.1f del piso" % carta_piso)
print("")
print("   el panel de objetivos, subido, llega a %.0f" % caja_panel[3])
print("   entre los dos quedan %.1f pixeles" % (carta_piso - caja_panel[3]))

chequear(carta_piso > caja_panel[3],
         "el panel de objetivos llega a %.0f y la carta de maldicion baja "
         "hasta %.0f: se pisan" % (caja_panel[3], carta_piso))

# Y SE PISAN EN LA MISMA COLUMNA, no es una comparacion al aire: las dos
# piezas se anclan al mismo borde derecho.
chequear('window.rect.anchorMin = new Vector2(1f, 1f)' in CARTA,
         "la carta de maldicion ya no vive en la columna de la derecha")

print("")
print("   LA LISTA DEL TUTORIAL ES MAS LARGA, y por eso no se compara aca:")
RENGLONES_TUTORIAL = 8.0
alto_tutorial = (ALTO_RENGLON + 6.0 + ALTO_RENGLON * RENGLONES_TUTORIAL
                 + RELLENO)
tope_tutorial = APOYO + SUBE + alto_tutorial
print("   con %.0f objetivos el panel llegaria a %.0f, por encima de la carta."
      % (RENGLONES_TUTORIAL, tope_tutorial))
print("   Pero en el tutorial no hay Grietas que maldigan a nadie, asi que")
print("   las dos cosas no coinciden nunca:")

chequear('if (TutorialLevel.IsActive) return false;' in GRIETA,
         "las Grietas ya no se callan en el tutorial: el panel largo y la "
         "carta podrian salir juntos")

# Y que sea la Grieta la UNICA que saca la carta: si la sacara alguien mas,
# el permiso del tutorial no alcanzaria.
duenios = []
for nombre in sorted(os.listdir(SRC)):
    if not nombre.endswith('.cs'):
        continue
    if 'CurseStatusWindow.Show(' in leer(nombre) and nombre != 'CurseStatusWindow.cs':
        duenios.append(nombre)

print("   quien saca la carta: %s" % ", ".join(duenios))
chequear(duenios == ['RiftCurse.cs'],
         "la carta de maldicion la saca alguien mas que RiftCurse.cs (%s): "
         "habria que revisar si ese tambien se calla en el tutorial"
         % ", ".join(duenios))

print("")
print("   NO HACE FALTA SCROLL. El panel no tiene desbordes: son %.0f"
      % RENGLONES)
print("   renglones fijos fuera del tutorial, asi que su alto es siempre el")
print("   mismo %.0f y no hay nada que recortar ni que desplazar." % ALTO_PANEL)
chequear(': 5;' in OBJETIVOS or '? tutorialObjectives.Count' in OBJETIVOS,
         "el panel ya no tiene una cantidad fija de renglones: con una lista "
         "que crece habria que ponerle tope y scroll")


# ====================================================================
# 6. La barra de compra rapida
# ====================================================================
print("")
print("-" * 74)
print("6. La barra de compra rapida, entera")

chequear(not se_pisan(caja_tienda, caja_daga),
         "el boton de daga se come la esquina de la barra de compra rapida")
for nombre in ('huevos', 'banco', 'deuda'):
    chequear(not se_pisan(dict(PIEZAS)[nombre], caja_tienda),
             "el contador '%s' se pisa con la barra de compra rapida" % nombre)

print("   las %.0f celdas siguen cabiendo, y la fila de contadores pasa por"
      % CELDAS)
print("   encima sin tocarlas   OK")


# ====================================================================
# 7. La esquina prestada
# ====================================================================
print("")
print("-" * 74)
print("7. Cuando hay que colocar una trampa")
print("")

ancho_coloca = LADO_COLOCA * 3 + AIRE_COLOCA * 2
caja_coloca = caja(derecha(ancho_coloca, MARGEN_COLOCA), MARGEN_COLOCA,
                   ancho_coloca, LADO_COLOCA)

print("   la barra de colocacion: x %.0f .. %.0f, y %.0f .. %.0f"
      % (caja_coloca[0], caja_coloca[2], caja_coloca[1], caja_coloca[3]))
print("   el boton de daga:      x %.0f .. %.0f, y %.0f .. %.0f"
      % (caja_daga[0], caja_daga[2], caja_daga[1], caja_daga[3]))

# Las dos piezas se anclan al mismo rincon, asi que se pisan por definicion.
# Lo que se revisa es que no esten las dos al mismo tiempo.
chequear(se_pisan(caja_coloca, caja_daga),
         "la barra de colocacion dejo de caer en esta esquina: el permiso de "
         "abajo ya no hace falta y conviene sacarlo")
chequear('PlacementControls.TryTake' in DAGA,
         "con una trampa en la mano, el boton de daga queda encima del boton "
         "de confirmar y se come su toque")

print("")
print("   se pisan, y por eso la daga se aparta mientras haya una trampa en")
print("   la mano   OK")


# ====================================================================
# 8. El mismo dibujo que la Tienda
# ====================================================================
print("")
print("-" * 74)
print("8. El dibujo")

chequear('ShopStatIconFactory.DaggerSpeed' in DAGA,
         "el boton no usa el icono de velocidad de daga")
chequear('iconImage.sprite = QuickShopIconFactory.Blade' not in DAGA,
         "quedo la silueta vieja, de la familia de iconos que la Tienda dejo "
         "de usar")

# Y que sea EL MISMO que la fila de la Tienda, no uno parecido.
fila_tienda = re.search(
    r'label = "Velocidad de Daga", icon = (ShopStatIconFactory\.\w+)', TIENDA)
chequear(fila_tienda is not None,
         "no se encontro la fila 'Velocidad de Daga' en la Tienda")
if fila_tienda:
    print("   la Tienda usa: %s" % fila_tienda.group(1))
    chequear(fila_tienda.group(1) in DAGA,
             "la Tienda usa %s y el boton usa otro" % fila_tienda.group(1))

print("   el boton y la fila 'Velocidad de Daga' comparten el dibujo   OK")


# ====================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - la daga cae bajo el pulgar derecho, la columna de la derecha")
print("subio lo mismo y arriba sigue sobrando sitio para la maldicion")
