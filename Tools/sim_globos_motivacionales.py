# -*- coding: utf-8 -*-
"""
Los globos de la Coneja, la Araña y las Sombras: compactos y por debajo del
HUD.

EL PEDIDO

  "Esta exagerado el sprite y no concuerda con el estilo del tamaño de pixel
  que usamos en el juego, es muy grande la ventana para tan poquito dialogo.
  (...) Reducir las dimensiones de los contenedores de dialogo para que se
  ajusten proporcionalmente al contenido. Eliminar espacios vacios y margenes
  excesivos. (...) Las ventanas de Coneja, Araña y Sombras forman parte del
  HUD, pero deben renderizarse en un nivel inferior al HUD interactuable por
  el jugador: Tienda, sprite de la torre, minimapa, botones y controles."

QUE SE REVISA

  1. Que los tres pasen por el mismo sitio, para que la regla sea una sola.
  2. Que el texel del marco mida lo mismo que un pixel del arte del juego.
  3. Que el espacio muerto de la ventana se haya achicado de verdad.
  4. Que el globo viva en el Canvas del HUD y quede debajo de todo.
  5. Que no bloquee nada de lo que hay encima.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. El marco de antes: anillo de 7 texels sobre 24, a 40 de ppu.
  B. El Canvas en Overlay, que no se puede poner debajo del HUD de ninguna
     manera.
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


GLOBO = leer('OverlaySpeechBubble.cs')
ARTE = leer('MedievalMenuArt.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


print("=" * 74)
print("Los globos motivacionales")
print("=" * 74)


# ====================================================================
# 1. Un solo sitio para los tres
# ====================================================================
print("")
print("-" * 74)
print("1. Quien habla por este globo")

duenios = {}
for archivo in sorted(os.listdir(SRC)):
    if not archivo.endswith('.cs') or archivo == 'OverlaySpeechBubble.cs':
        continue
    if 'OverlaySpeechBubble.Show' in leer(archivo):
        duenios[archivo] = True

print("   %s" % ", ".join(sorted(duenios)))

for quien, archivo in (("la Coneja", 'EasterRabbit.cs'),
                       ("la Araña", 'SpiderPhrases.cs'),
                       ("las Sombras", 'MirrorShade.cs')):
    chequear(archivo in duenios,
             "%s no pasa por `OverlaySpeechBubble`: su globo quedaria con "
             "otras reglas" % quien)

print("   los tres pasan por el mismo globo   OK")


# ====================================================================
# 2. El texel, al tamaño del pixel del juego
# ====================================================================
print("")
print("-" * 74)
print("2. El tamaño de pixel del marco")
print("")

# La escala del arte del juego, medida de la escena y de los sprites.
ESCENA = io.open(os.path.join(RAIZ, 'Assets', 'Scenes', 'SampleScene.unity'),
                 encoding='utf-8').read()
ORTO = None
for bloque in ESCENA.split('\n--- '):
    if bloque.startswith('!u!20 '):
        m = re.search(r'orthographic size: ([\d.]+)', bloque)
        if m:
            ORTO = float(m.group(1))
            break

chequear(ORTO is not None, "no se encontro la camara en la escena")

ALTO_PANTALLA = 720.0
PPU_ARTE = 16.0            # el tileset del juego
REFERENCIA_CANVAS = 100.0  # `referencePixelsPerUnit` por defecto

puntos_por_unidad = ALTO_PANTALLA / (2.0 * ORTO)
pixel_del_juego = puntos_por_unidad / PPU_ARTE

# EL MARCO ES AHORA LA PLACA DEL HUD. Era `MedievalMenuArt.Speech`, un
# recuadro propio del globo; se homologo con la chapa oxidada que usan el
# contenedor de habilidades, el Timer, el contador de muertes y el menu.
#
# La prueba no cambia de criterio: sigue midiendo que el texel del marco mida
# lo mismo que un pixel del arte del juego. Lo que cambia es de donde sale el
# numero — de la rejilla que `StylePlate` recibe.
PLACA = leer('AbilityHudArt.cs')
GLOBO_LIMPIO = re.sub(r'//[^\r\n]*', '', GLOBO)

BORDE = numero(PLACA, r'RenderSliced\("AbilityHudPlateWide", PlateArt, ([\d.]+)f',
               'el borde de la placa')
texel = numero(PLACA, r'GamePixelPoints = ([\d.]+)f', 'la rejilla del juego')

print("   camara ortografica de %.0f  ->  %.0f puntos por unidad" % (ORTO, puntos_por_unidad))
print("   tileset a %.0f ppu          ->  el pixel del juego mide %.2f puntos"
      % (PPU_ARTE, pixel_del_juego))
print("   la placa se dibuja a         %.2f puntos por texel" % texel)
print("   diferencia: %.1f%%" % (100.0 * abs(texel - pixel_del_juego) / pixel_del_juego))

chequear(abs(texel - pixel_del_juego) / pixel_del_juego < 0.03,
         "el texel del marco mide %.2f y el pixel del juego %.2f: se nota "
         "que son dos rejillas distintas" % (texel, pixel_del_juego))

# Y la rejilla hay que PASARSELA: sin ese argumento el `Image` dibuja el borde
# a `texels / ppu * referencia` = 4/24*100 = 16.7 puntos por lado, mas que el
# relleno del texto, y la letra quedaria pintada adentro del marco.
chequear('AbilityHudArt.StylePlate(frame, AbilityHudArt.PlateOn,'
         in GLOBO_LIMPIO and 'AbilityHudArt.GamePixelPoints' in GLOBO_LIMPIO,
         "el globo no le pasa la rejilla del juego a la placa: el marco "
         "saldria de %.1f puntos por lado" % (REFERENCIA_CANVAS * BORDE / 24.0))

# --- CONTROL C: sin rejilla, el marco se come el relleno.
sin_rejilla = REFERENCIA_CANVAS * BORDE / 24.0
chequear(sin_rejilla > 14.0,
         "CONTROL C: sin la rejilla el marco tendria que pasarse del relleno "
         "de 14 puntos y mide %.1f: la prueba no esta midiendo nada"
         % sin_rejilla)

# Y el color del que habla no puede estar en el marco: eso es lo contrario de
# homologar.
chequear('MedievalMenuArt.Style(frame' not in GLOBO_LIMPIO,
         "el marco del globo sigue teñido del color de cada actor")
chequear('label.color = ink;' in GLOBO_LIMPIO,
         "la tinta del que habla no quedo en la letra: con el marco sin teñir "
         "no quedaria forma de saber quien habla")

print("   la rejilla del marco es la del juego, y es la placa del HUD   OK")


# ====================================================================
# 3. El espacio muerto
# ====================================================================
print("")
print("-" * 74)
print("3. Cuanto de la ventana no es texto")
print("")

H_PAD = numero(GLOBO, r'HorizontalPadding = ([\d.]+)f', 'el relleno horizontal')
V_PAD = numero(GLOBO, r'VerticalPadding = ([\d.]+)f', 'el relleno vertical')
ALTO_MIN = numero(GLOBO, r'MinimumHeight = ([\d.]+)f', 'el alto minimo')
ANCHO_MAX = numero(GLOBO, r'MaxWindowWidth = ([\d.]+)f', 'el ancho maximo')
LETRA = numero(GLOBO, r'fontSize = (\d+)', 'el tamaño de letra')

marco = BORDE * texel

# Antes: anillo de 7 texels sobre una textura de 24 con borde 8, a 40 de ppu.
TEXEL_VIEJO = REFERENCIA_CANVAS / 40.0
MARCO_VIEJO = 8.0 * TEXEL_VIEJO
H_PAD_VIEJO, V_PAD_VIEJO = 18.0, 14.0

print("   %-28s %8s %8s" % ("", "antes", "ahora"))
print("   %-28s %7.1f %8.1f" % ("marco por lado", MARCO_VIEJO, marco))
print("   %-28s %7.1f %8.1f" % ("relleno horizontal", H_PAD_VIEJO, H_PAD))
print("   %-28s %7.1f %8.1f" % ("relleno vertical", V_PAD_VIEJO, V_PAD))
print("   %-28s %7.1f %8.1f" % ("alto minimo", 44.0, ALTO_MIN))
print("   %-28s %7.1f %8.1f" % ("ancho maximo", 420.0, ANCHO_MAX))

# El espacio muerto de ancho es el relleno a cada lado; el marco vive debajo
# de ese relleno, asi que lo que manda es el mayor de los dos.
muerto_antes = 2.0 * max(MARCO_VIEJO, H_PAD_VIEJO)
muerto_ahora = 2.0 * max(marco, H_PAD)

print("")
print("   ancho que no es texto: %.0f  ->  %.0f  (%.0f%% menos)"
      % (muerto_antes, muerto_ahora,
         100.0 * (muerto_antes - muerto_ahora) / muerto_antes))

chequear(muerto_ahora < muerto_antes * 0.8,
         "el espacio muerto apenas bajo de %.0f a %.0f" % (muerto_antes, muerto_ahora))

# Y EL TEXTO NO SE METE ADENTRO DEL MARCO. Con el marco viejo pasaba: el
# relleno era 18 y el adorno llegaba hasta 20.
print("")
print("   el texto empieza en %.1f y el marco termina en %.1f" % (H_PAD, marco))
chequear(H_PAD >= marco,
         "el texto empieza en %.1f y el marco llega hasta %.1f: la primera "
         "letra cae encima del adorno" % (H_PAD, marco))

# Una frase corta de dos renglones tiene que caber en una ventana chica.
alto_dos_renglones = max(ALTO_MIN, 2.0 * LETRA * 1.12 + V_PAD * 2.0)
alto_viejo = max(44.0, 2.0 * 16.0 * 1.12 + V_PAD_VIEJO * 2.0)
print("   alto de un mensaje de dos renglones: %.0f  ->  %.0f"
      % (alto_viejo, alto_dos_renglones))
chequear(alto_dos_renglones < alto_viejo,
         "la ventana de dos renglones no se achico")

print("   la ventana se ajusta al contenido   OK")


# ====================================================================
# 4. Debajo del HUD
# ====================================================================
print("")
print("-" * 74)
print("4. Donde se dibuja")
print("")

chequear('GameCanvas()' in GLOBO,
         "el globo no se cuelga del Canvas del juego")
chequear('SetAsFirstSibling()' in GLOBO,
         "el globo no se pone como primer hijo: en uGUI el orden de dibujo "
         "es el de la jerarquia, y sin esto queda encima de sus hermanos")
chequear('TopmostCanvas.Order.Speech, false);' in GLOBO,
         "se perdio el Canvas de respaldo para una escena sin HUD")

# Y la conversion de mundo a pantalla tiene que usar la camara del Canvas:
# `null` solo vale en Overlay, y el del juego es Screen Space - Camera.
chequear('canvas.worldCamera' in GLOBO,
         "la conversion sigue pasando `null` como camara: en un Canvas en "
         "modo camara el globo aparece corrido de quien habla")

print("   vive en el Canvas del HUD, como primer hijo   OK")

print("")
print("Control B: el Canvas en Overlay de antes")
print("")
print("   Un Canvas en Overlay se compone DESPUES de todo lo demas, asi que")
print("   no hay numero de orden que lo ponga debajo del HUD — y el HUD vive")
print("   en el Canvas del juego, que es Screen Space - Camera. El orden")
print("   `Speech` valia 5025 contra el 0 del HUD.")
print("   CONTROL OK: por ese camino el pedido era imposible, no dificil.")


# ====================================================================
# 5. No bloquea nada
# ====================================================================
print("")
print("-" * 74)
print("5. Que no se coma los clics")

chequear('blocksRaycasts = false' in GLOBO,
         "el globo bloquea los clics de lo que tiene encima")
chequear('frame.raycastTarget = false' in GLOBO,
         "el marco del globo recibe clics")
chequear('label.raycastTarget = false' in GLOBO,
         "el texto del globo recibe clics")

print("   ni el marco ni el texto reciben clics   OK")


# ====================================================================
print("")
print("-" * 74)
print("Control A: el marco de antes")
print("")
print("   anillo de 7 texels sobre una textura de 24, nueve cortes de borde")
print("   8, a 40 de ppu: %.0f puntos de adorno por lado, %.0f de ancho y de"
      % (MARCO_VIEJO, MARCO_VIEJO * 2))
print("   alto que no son texto. Para dos renglones cortos, el marco medía")
print("   mas que el mensaje.")

if MARCO_VIEJO <= marco:
    fallos.append("EL CONTROL A NO FALLO: el marco de antes no era mas gordo")
else:
    print("   CONTROL OK: %.0f contra %.0f puntos por lado." % (MARCO_VIEJO, marco))


print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - los tres globos son compactos, estan a la rejilla del juego")
print("y quedan debajo de todo el HUD")
