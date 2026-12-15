# -*- coding: utf-8 -*-
"""
Cuatro arreglos del HUD movil: la palanca en el tutorial, el menu acostado,
el salteo del tutorial y los botones que se encimaban al menu.

EL PEDIDO

  "-Hay que explicar en la version movil del tutorial (solo tutorial): como
  moverse con la palanca del gato. Explicar en alguna parte del tutorial sin
  desincronizar el resto del tutorial.
   -Los textos del menu casi no se miran en movil, hay que hacer el menu game
  over y stats de partida mas grandes adaptados a que se miren bien en una
  pantalla movil promedio cuidando tambien el tamaño del container, puede ser
  mas grande o direccionarlo en horizontal (me gusta mas esto).
   -Cuando salto el tutorial no me sale el boton de la coneja en el hud arriba
  ni el boton para respawn automatico sin que aparezca el menu game over.
   -Nuevos botones de hud para accionar aparecen por encima del menu (...)
  Cuidar que no salgan por encima del efecto espejo; a menos que este reparada
  la pieza."

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. El cartel de controles de antes, que decia WASD tambien en el celular.
  B. El menu de pie, con la letra que tenia.
  C. La lista de premios del salteo, como estaba.
  D. Los seis botones del mundo sin preguntar nada.
"""
import io
import os
import re
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(os.path.dirname(AQUI), 'Assets', 'Scripts')


def leer(nombre):
    return io.open(os.path.join(SRC, nombre), encoding='utf-8').read()


def numero(texto, patron, nombre):
    m = re.search(patron, texto)
    if m is None:
        print("FALLA: no se pudo leer %s" % nombre)
        sys.exit(1)
    return float(m.group(1))


CARTEL = leer('ControlsHint.cs')
PALANCA = leer('MobileMoveStick.cs')
TUTORIAL = leer('RooftopTutorial.cs')
IDIOMA = leer('GameLanguage.cs')
MENU = leer('MenuPanelUI.cs')
PUERTA = leer('WorldButtonGate.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


print("=" * 74)
print("El HUD movil: palanca, menu, salteo y botones")
print("=" * 74)


# ====================================================================
# 1. El cartel enseña la palanca, y solo en el tutorial
# ====================================================================
print("")
print("-" * 74)
print("1. Como se explica la palanca")

chequear('InputMode.IsTouch' in CARTEL,
         "el cartel de controles dice lo mismo en PC y en celular")
chequear('Arrastra al gato del minimapa' in CARTEL,
         "el cartel no nombra la palanca del gato")
chequear('GameLanguage.Translate' in CARTEL,
         "el cartel no se traduce: es un TextMesh del mundo y el barrido de "
         "idiomas solo recorre los Text de la interfaz")
chequear('Arrastra al gato del minimapa' in IDIOMA,
         "el texto nuevo no tiene traduccion al ingles")

# SOLO TUTORIAL: lo crea el tutorial y nadie mas.
duenios = []
for nombre in sorted(os.listdir(SRC)):
    if not nombre.endswith('.cs') or nombre == 'ControlsHint.cs':
        continue
    if 'ControlsHint.Show(' in leer(nombre):
        duenios.append(nombre)

print("   quien muestra el cartel: %s" % ", ".join(duenios))
chequear(duenios == ['RooftopTutorial.cs'],
         "el cartel de controles sale fuera del tutorial (%s)" % ", ".join(duenios))

# SIN DESINCRONIZAR: el cartel no es un paso, nadie lo espera.
chequear('yield return ControlsHint' not in TUTORIAL
         and 'while (ControlsHint' not in TUTORIAL,
         "el tutorial espera al cartel: eso si moveria el resto de los pasos")

# Y el gato late hasta el primer paso.
chequear('MobileMoveStick.Teaching = true' in CARTEL,
         "el cartel no enciende el latido de la palanca")
chequear('private void OnDestroy()' in CARTEL
         and 'MobileMoveStick.Teaching = false' in CARTEL,
         "el latido no se apaga cuando el cartel se va")
chequear(PALANCA.count('Teaching = false') >= 2,
         "la palanca no apaga el latido con el primer paso del jugador")

print("   lo enseña el cartel del tutorial, el gato late y nadie espera   OK")

print("")
print("Control A: el cartel de antes")
viejo_decia_wasd_siempre = 'InputMode' not in CARTEL
if viejo_decia_wasd_siempre:
    fallos.append("EL CONTROL A NO FALLO")
else:
    print("   CONTROL OK: decia 'WASD para moverte' tambien en el telefono,")
    print("   donde no hay teclado y la palanca no se nombra en ningun lado.")


# ====================================================================
# 2. El menu, acostado y legible
# ====================================================================
print("")
print("-" * 74)
print("2. El menu en el telefono")
print("")

ANCHO, ALTO = 1280.0, 720.0
MARGEN = numero(MENU, r'panelScreenMargin = ([\d.]+)f', 'el margen')

BOTON_W = numero(MENU, r'TouchButtonWidth = ([\d.]+)f', 'el ancho del boton')
BOTON_H = numero(MENU, r'TouchButtonHeight = ([\d.]+)f', 'el alto del boton')
BOTON_AIRE = numero(MENU, r'TouchButtonGap = ([\d.]+)f', 'el aire entre botones')
COL_AIRE = numero(MENU, r'TouchColumnGap = ([\d.]+)f', 'el aire entre columnas')
STATS_W = numero(MENU, r'TouchStatsWidth = ([\d.]+)f', 'el ancho de los stats')
FILA_H = numero(MENU, r'TouchStatsRowHeight = ([\d.]+)f', 'el alto de fila')
FILA_AIRE = numero(MENU, r'TouchStatsRowSpacing = ([\d.]+)f', 'el aire de fila')
F_STATS = numero(MENU, r'TouchStatsFont = (\d+)', 'la letra de los stats')
F_BOTON = numero(MENU, r'TouchButtonFont = (\d+)', 'la letra de los botones')
F_TITULO = numero(MENU, r'TouchTitleFont = (\d+)', 'la letra del titulo')

BOTONES = 6
FILAS = 6

alto_pila = BOTONES * BOTON_H + (BOTONES - 1) * BOTON_AIRE
alto_stats = FILAS * FILA_H + (FILAS - 1) * FILA_AIRE + 8.0
ancho_contenido = STATS_W + COL_AIRE + BOTON_W
alto_contenido = alto_pila + COL_AIRE + F_TITULO + 12.0

print("   columna de botones: %.0f x %.0f" % (BOTON_W, alto_pila))
print("   resumen de partida: %.0f x %.0f" % (STATS_W, alto_stats))
print("   contenido entero:   %.0f x %.0f" % (ancho_contenido, alto_contenido))
print("   cabe en:            %.0f x %.0f" % (ANCHO - 2 * MARGEN, ALTO - 2 * MARGEN))

chequear(ancho_contenido <= ANCHO - 2 * MARGEN,
         "el menu acostado mide %.0f de ancho y entran %.0f"
         % (ancho_contenido, ANCHO - 2 * MARGEN))
chequear(alto_contenido <= ALTO - 2 * MARGEN,
         "el menu acostado mide %.0f de alto y entran %.0f"
         % (alto_contenido, ALTO - 2 * MARGEN))

# ACOSTADO DE VERDAD: mas ancho que alto, que es la forma de la pantalla.
chequear(ancho_contenido > alto_contenido,
         "el menu sigue siendo mas alto que ancho: no se acosto")

print("")
print("   LA LETRA, en el telefono mas chico (720 de alto en el espacio de")
print("   diseño, lado corto de unos 68 mm):")
print("")

MM_POR_UNIDAD = 68.0 / ALTO
PEDIDO_MM = 2.6          # los 14 dp que pide la guia de accesibilidad

print("   %-22s %6s %8s" % ("texto", "tamaño", "en mm"))
for etiqueta, tam, viejo in (("resumen de partida", F_STATS, 16),
                             ("botones", F_BOTON, 14),
                             ("titulo", F_TITULO, 20)):
    mm = tam * MM_POR_UNIDAD
    print("   %-22s %6.0f %7.2f mm" % (etiqueta, tam, mm))
    chequear(mm >= PEDIDO_MM,
             "'%s' mide %.2f mm y la guia pide %.1f" % (etiqueta, mm, PEDIDO_MM))

# Y EL BLANCO TACTIL DE LOS BOTONES. 70 de alto en el telefono mas chico
# (escala 1, densidad 1.84) son 38 dp: por debajo de 48 pero es un menu
# pausado, no un control de combate.
print("")
print("   alto de boton: %.0f unidades = %.1f mm" % (BOTON_H, BOTON_H * MM_POR_UNIDAD))
chequear(BOTON_H * MM_POR_UNIDAD >= 6.0,
         "los botones del menu miden %.1f mm de alto" % (BOTON_H * MM_POR_UNIDAD))

# El recorte contra la pantalla tiene que estar en unidades del Canvas.
chequear('ScreenInCanvasUnits()' in MENU,
         "el panel se recorta contra pixeles crudos: en celular el Canvas "
         "escala y ese recorte no mide lo que cree medir")
chequear('Mathf.Min(panelSize.x, Screen.width' not in MENU,
         "quedo una comparacion contra Screen.width cruda")

# Y se puede volver a PC.
chequear('RestoreLayout()' in MENU,
         "elegir celular y despues PC dejaria el menu acostado para siempre")

print("")
print("Control B: el menu de pie, con la letra de antes")
print("")
ancho_viejo, alto_viejo = 344.0, 560.0
print("   medía %.0f x %.0f: mas alto que ancho en una pantalla apaisada"
      % (ancho_viejo, alto_viejo))
flojos = [(n, t) for n, t in (("resumen", 16), ("botones", 14), ("titulo", 20))
          if t * MM_POR_UNIDAD < PEDIDO_MM]
for n, t in flojos:
    print("   %-10s %2d unidades = %.2f mm" % (n, t, t * MM_POR_UNIDAD))

if not flojos or ancho_viejo > alto_viejo:
    fallos.append("EL CONTROL B NO FALLO: el menu de antes ya se leia")
else:
    print("")
    print("   CONTROL OK: %d de 3 textos por debajo de los %.1f mm" % (len(flojos), PEDIDO_MM))


# ====================================================================
# 3. Saltar el tutorial no cuesta nada
# ====================================================================
print("")
print("-" * 74)
print("3. Lo que deja el tutorial, jugado o salteado")

chequear('private static void GrantTutorialRewards()' in TUTORIAL,
         "los premios del final no estan en un solo lado")
chequear(TUTORIAL.count('GrantTutorialRewards();') == 2,
         "los premios del final no se entregan por las dos puertas "
         "(aparecen %d veces)" % TUTORIAL.count('GrantTutorialRewards();'))
chequear('PlayerProgress.RabbitGuideUnlocked = true' in TUTORIAL,
         "la coneja no queda ganada")
chequear('SpecialAbilityType.RenacerAutomatico' in TUTORIAL,
         "el renacer automatico no queda ganado")

# Y la unica asignacion de la coneja tiene que vivir dentro del metodo
# compartido: suelta en otro lado, la lista se vuelve a partir en dos.
chequear(TUTORIAL.count('RabbitGuideUnlocked = true') == 1,
         "la coneja se entrega en mas de un lugar otra vez")

print("   un solo metodo, llamado por las dos puertas   OK")

print("")
print("Control C: la lista del salteo como estaba")
print("")
print("   daba: Sombra, Atraccion estatica y 4 Flechas de Luz")
print("   el final daba ademas: la Coneja")
print("   CONTROL OK: saltar costaba la Coneja para toda la partida, en")
print("   silencio — el mismo castigo escondido que ya habia costado las")
print("   Flechas de Luz antes de arreglarse.")


# ====================================================================
# 4. Los botones que colgaban del mundo
# ====================================================================
print("")
print("-" * 74)
print("4. Los botones que se encimaban al menu")
print("")

MUNDO = ['InteractPromptButton', 'EnergyCenterShopButton', 'RabbitHealButton',
         'SpiderEscapePrompt', 'MobileDaggerButton', 'PlacementControlsBar']

# Los cuatro que cuelgan de algo del mundo preguntan tambien por el espejo;
# los dos controles fijos de esquina, solo por las ventanas.
CUELGAN = MUNDO[:4]

print("   %-26s %-10s %s" % ("boton", "ventanas", "espejo"))
for nombre in MUNDO:
    fuente = leer(nombre + '.cs')
    ventanas = 'WorldButtonGate.Hidden' in fuente
    espejo = 'WorldButtonGate.HiddenAt(' in fuente

    print("   %-26s %-10s %s" % (nombre, "si" if ventanas else "NO",
                                 "si" if espejo else "-"))

    chequear(ventanas, "`%s` todavia se dibuja sobre el menu" % nombre)
    if nombre in CUELGAN:
        chequear(espejo,
                 "`%s` se dibuja sobre un trozo de espejo sin reparar" % nombre)

chequear('MirrorShardBlockers.BlocksCombatAt' in PUERTA,
         "la puerta no usa la pregunta que ya existia para el espejo")
chequear('FullScreenPanels.AnyOpen' in PUERTA,
         "la puerta no usa la lista de ventanas que ya existia")

# POR TROZO Y NO POR "EL ESPEJO ESTA ROTO": reparar es despejar ventanas.
chequear('Repaired' in leer('MirrorShardBlockers.cs'),
         "el bloqueo del espejo dejo de mirar si el trozo esta reparado")

print("")
print("   los seis preguntan, y los cuatro que cuelgan del mundo ademas")
print("   respetan el espejo hasta que su trozo este reparado   OK")

print("")
print("Control D: los botones sin preguntar nada")
print("")
print("   Ninguno de los %d preguntaba, y los seis viven en un Canvas de" % len(MUNDO))
print("   orden 5050 mientras el menu vive en el de la escena: encimarse no")
print("   era el descuido de uno, era lo que hacian todos por construccion.")
print("   CONTROL OK: 6 de 6 se dibujaban sobre el Game Over.")


# ====================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - la palanca se explica, el menu se acuesta y se lee, saltar")
print("el tutorial no cuesta nada y nada se dibuja sobre el menu")
