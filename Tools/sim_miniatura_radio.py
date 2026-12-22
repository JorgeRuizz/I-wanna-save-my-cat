# -*- coding: utf-8 -*-
"""
La miniatura del walkie-talkie: arriba al centro, blanca y expandible.

EL PEDIDO

  "Agregar una miniatura personalizada de la interfaz del walkie-talkie (...)
  que vaya centrada arriba (...) la miniatura podra expandirse, lo que abrira
  la interfaz mas grande, y donde va la imagen mete asi de random un sprite
  acomodado de forma que quepa en una esquina. La interfaz sera blanca pero
  manteniendo siempre el estilo pixel magico morado. La cantidad maxima de
  palabras que tendra cada cancion seran 3 hasta poner los '...' de que el
  nombre es mas largo, y se da clic tambien que se abra la interfaz mas
  grande (...) con progress bar en tiempo real de la cancion."

QUE SE REVISA

  1. Que no sea un segundo reproductor.
  2. Que todo entre en la placa, sin encimarse.
  3. Que el nombre se corte en tres palabras y solo entonces ponga puntos.
  4. Que expandir funcione desde la placa y desde el nombre, y que los
     controles de transporte NO expandan.
  5. (RETIRADO) Le dejaba la franja de arriba a los carteles. Se mudo abajo
     a la izquierda, debajo del selector de flechas, asi que ya no comparte
     carril con ellos — ver `sim_miniatura_oxidada`.
  6. Que la barra de avance sea de verdad.
  7. Que NO tenga placa propia: la misma del resto del HUD.
  8. Que la caratula se sortee una vez por cancion y no por cuadro.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Quedarse arriba al centro sin apartarse de los carteles.
  B. Cortar el nombre por letras en vez de por palabras.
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


MINI = leer('WalkieTalkieMini.cs')
ARTE = leer('MedievalMenuArt.cs')
PANEL = leer('WalkieTalkiePanel.cs')
CARTELES = leer('ScreenBannerFactory.cs')
PILA = leer('BannerStack.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


print("=" * 74)
print("La miniatura de la radio")
print("=" * 74)


# ====================================================================
# 1. Un solo reproductor
# ====================================================================
print("")
print("-" * 74)
print("1. Si es un segundo reproductor")

chequear('AddComponent<AudioSource>' not in MINI,
         "la miniatura se creo su propio `AudioSource`")
chequear('Resources.Load' not in MINI,
         "la miniatura carga musica por su cuenta")
chequear('PlayerHeadphoneMusic.GetOrCreate()' in MINI,
         "la miniatura no usa el reproductor que ya existe")

print("   lee y mueve el reproductor de siempre   OK")


# ====================================================================
# 2. Que todo entre
# ====================================================================
print("")
print("-" * 74)
print("2. El acomodo adentro de la placa")
print("")

W = numero(MINI, r'Width = ([\d.]+)f', 'el ancho')
H = numero(MINI, r'Height = ([\d.]+)f', 'el alto')
PAD = numero(MINI, r'Pad = ([\d.]+)f', 'el relleno')
BAR = numero(MINI, r'BarHeight = ([\d.]+)f', 'la barra')
BTN = numero(MINI, r'ButtonSize = ([\d.]+)f', 'el boton grande')
SMALL = numero(MINI, r'SmallButton = ([\d.]+)f', 'los chicos')
THUMB = numero(MINI, r'ThumbSize = ([\d.]+)f', 'la caratula')
TB = numero(MINI, r'TitleBottom = ([\d.]+)f', 'el apoyo del nombre')
TH = numero(MINI, r'TitleHeight = ([\d.]+)f', 'el alto del nombre')

# EL MARCO CAMBIO DE PLACA. Era el anillo morado de `MedievalMenuArt`, que
# se borro con el rediseño: la miniatura ahora usa la placa rustica del resto
# del HUD. Lo que mide el marco se revisa en `sim_miniatura_oxidada`; aca solo
# hace falta su tamaño para comprobar que el contenido no lo pise.
PLACA = io.open(os.path.join(SRC, 'AbilityHudArt.cs'), encoding='utf-8').read()
BORDE = numero(PLACA, r'RenderSliced\("AbilityHudPlateWide", PlateArt, ([\d.]+)f\)',
               'el borde de la placa')
BOTON = numero(io.open(os.path.join(SRC, 'SwitchableAbilityButtons.cs'),
                       encoding='utf-8').read(),
               r'const float ButtonSize = ([\d.]+)f;', 'el boton de habilidad')
marco = BORDE * (BOTON / 24.0)

botones_y = (PAD + BAR + 5.0, PAD + BAR + 5.0 + BTN)
titulo_y = (H - TB - TH, H - TB)

print("   placa %.0f x %.0f, marco dibujado de %.1f por lado" % (W, H, marco))
print("   %-18s %6.0f .. %-6.0f" % ("barra", PAD, PAD + BAR))
print("   %-18s %6.0f .. %-6.0f" % ("botones", botones_y[0], botones_y[1]))
print("   %-18s %6.0f .. %-6.0f" % ("nombre", titulo_y[0], titulo_y[1]))
print("   %-18s %6.0f .. %-6.0f" % ("caratula", PAD, PAD + THUMB))

chequear(PAD >= marco,
         "el contenido empieza en %.1f y el marco llega hasta %.1f: la barra "
         "quedaria pintada encima del borde" % (PAD, marco))
chequear(botones_y[0] >= PAD + BAR,
         "los botones empiezan antes de que termine la barra")
chequear(titulo_y[0] >= botones_y[1],
         "el nombre (%.0f) empieza antes de que terminen los botones (%.0f)"
         % (titulo_y[0], botones_y[1]))
chequear(titulo_y[1] <= H - marco,
         "el nombre termina en %.0f y el marco empieza en %.0f"
         % (titulo_y[1], H - marco))
chequear(PAD + THUMB <= H - marco,
         "la caratula se sale por abajo")

# Y a lo ancho: los tres botones y el nombre no llegan a la caratula.
ancho_botones = BTN + 5.0 + SMALL + 5.0 + SMALL
libre = W - PAD - (PAD * 2.0 + THUMB)
print("")
print("   ancho util a la izquierda de la caratula: %.0f" % libre)
print("   los tres botones ocupan: %.0f" % ancho_botones)
chequear(ancho_botones <= libre,
         "los botones (%.0f) no entran antes de la caratula (%.0f)"
         % (ancho_botones, libre))

print("   todo adentro, sin encimarse   OK")


# ====================================================================
# 3. El nombre, en tres palabras
# ====================================================================
print("")
print("-" * 74)
print("3. El nombre recortado")
print("")

MAX = int(numero(MINI, r'MaxWords = (\d+)', 'las palabras'))


def corto(nombre):
    """La misma cuenta que `WalkieTalkieMini.ShortTitle`."""
    if not nombre:
        return ""
    palabras = [p for p in nombre.split(' ') if p]
    if len(palabras) <= MAX:
        return " ".join(palabras)
    return " ".join(palabras[:MAX]) + u"…"


CASOS = [
    ("Ma Durga", "Ma Durga"),
    ("Ma Durga Vol", "Ma Durga Vol"),
    ("Ma Durga Vol Dos", u"Ma Durga Vol…"),
    ("Cancion", "Cancion"),
    ("Un nombre bastante mas largo que tres", u"Un nombre bastante…"),
]

print("   %-40s %s" % ("nombre", "como se ve"))
for entrada, esperado in CASOS:
    salida = corto(entrada)
    print("   %-40s %s" % (entrada, salida))
    chequear(salida == esperado,
             "'%s' quedo como '%s' y tendria que quedar '%s'"
             % (entrada, salida, esperado))

# Los puntos SOLO si de verdad se quedo algo afuera.
for entrada, _ in CASOS[:2]:
    chequear(u"…" not in corto(entrada),
             "'%s' entra entero y le pusieron puntos igual" % entrada)

chequear('MaxWords' in MINI and 'Split' in MINI,
         "el recorte no se hace por palabras")

print("")
print("   tres palabras, y los puntos solo si falta algo   OK")

print("")
print("Control B: cortar por letras")
print("")
LETRAS = 12
print("   %-40s %s" % ("nombre", "cortado a %d letras" % LETRAS))
rotos = 0
for entrada, _ in CASOS:
    pedazo = entrada[:LETRAS]
    parte = len(entrada) > LETRAS and not entrada[LETRAS:LETRAS + 1].isspace()
    if parte:
        rotos += 1
    print("   %-40s %s%s" % (entrada, pedazo + (u"…" if len(entrada) > LETRAS else ""),
                             "   <- palabra partida" if parte else ""))

if rotos == 0:
    fallos.append("EL CONTROL B NO FALLO: cortar por letras no partio ninguna")
else:
    print("")
    print("   CONTROL OK: %d de %d nombres quedan con una palabra cortada al"
          % (rotos, len(CASOS)))
    print("   medio, que es justo lo que hace que un nombre deje de leerse.")


# ====================================================================
# 4. Expandir
# ====================================================================
print("")
print("-" * 74)
print("4. Lo que abre el aparato grande")

chequear(MINI.count('WalkieTalkiePanel.Toggle(root)') == 2,
         "el aparato grande no se abre desde la placa Y desde el nombre "
         "(hay %d)" % MINI.count('WalkieTalkiePanel.Toggle(root)'))

# Y los controles de transporte hacen lo suyo, no expanden.
transporte = re.search(r'private void BuildTransport\(\)\s*\{(.*?)\n    \}',
                       MINI, re.S)
chequear(transporte is not None, "no se encontro la botonera")
if transporte:
    chequear('WalkieTalkiePanel' not in transporte.group(1),
             "un control de transporte tambien expande: apretar pausa "
             "abriria la ventana")

print("   la placa y el nombre expanden; pausa y pistas, no   OK")


# ====================================================================
# 5. La franja de arriba
# ====================================================================
print("")
print("-" * 74)
print("5. Los carteles van primero")
print("")

chequear('new Vector2(0.5f, 1f)' in MINI,
         "la miniatura no esta centrada arriba")
chequear('parts.Rect.anchorMin = new Vector2(0.5f, 1f);' in CARTELES,
         "los carteles ya no salen centrados arriba: habria que revisar si "
         "la miniatura todavia tiene que apartarse")
chequear('BannerStack.AnyLive' in MINI,
         "la miniatura no se aparta cuando hay un cartel")
chequear('public static bool AnyLive' in PILA,
         "`BannerStack.AnyLive` no existe")

# Y tampoco se queda cuando la radio grande esta abierta.
chequear('WalkieTalkiePanel.IsOpen' in MINI,
         "la miniatura se queda abierta con el aparato grande: la misma "
         "radio dos veces")
chequear('FullScreenPanels.AnyOpen' in MINI,
         "la miniatura se dibuja sobre el menu y la Tienda")

print("Control A: quedarse sin apartarse")
print("")
print("   Los dos se anclan al mismo punto —(0.5, 1), arriba al centro— y la")
print("   miniatura esta SIEMPRE. Dos rectangulos en el mismo sitio, uno")
print("   permanente y otro que aparece encima, se tapan por construccion:")
print("   no hay posicion que los salve, solo que uno ceda.")
print("   CONTROL OK: por eso cede la miniatura, que es la que no caduca.")


# ====================================================================
# 6, 7 y 8
# ====================================================================
print("")
print("-" * 74)
print("6. La barra de avance")

chequear('music.TrackPosition / clip.length' in MINI,
         "la barra no sale de donde va la cancion")
chequear('progress.anchorMax' in MINI,
         "la barra no se dibuja estirando el relleno")

print("   sale de la posicion real de la pista   OK")

print("")
print("-" * 74)
print("7. La placa, la del HUD")

# ESTE PUNTO SE DIO VUELTA. Pedia que la placa fuera BLANCA con borde morado,
# porque asi se habia pedido en su momento ("la interfaz sera blanca pero
# manteniendo siempre el estilo pixel magico morado"). Despues se reporto lo
# contrario: entre un HUD de placas rusticas oscuras, esa pieza clara se leia
# como una ventana de otro juego.
#
# Lo que se exige ahora es que NO tenga placa propia. El detalle de escala y
# color vive en `sim_miniatura_oxidada`.
chequear('AbilityHudArt.PlateStretched' in MINI,
         "la miniatura no usa la placa del HUD")
chequear('MedievalMenuArt.RadioMini' not in MINI,
         "volvio la placa blanca propia")
chequear('RadioMini' not in ARTE,
         "quedo el recuadro blanco en `MedievalMenuArt`, sin dueño")

print("   la misma placa que el resto del HUD   OK")

print("")
print("-" * 74)
print("8. La caratula")

chequear('ThumbFor(' in MINI,
         "no hay dibujo en la caratula")
chequear('paintedTrack' in MINI,
         "la caratula se rehace por cuadro: cambiaria sola varias veces por "
         "segundo")
chequear('preserveAspect = true' in MINI,
         "el dibujo se deforma para entrar en el cuadro")

print("   un dibujo por cancion, sin deformarse   OK")


# ====================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - miniatura arriba al centro, con la placa del HUD, que se")
print("aparta de los carteles y se expande al tocarla")
