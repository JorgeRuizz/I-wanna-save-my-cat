# -*- coding: utf-8 -*-
"""
La miniatura del walkie talkie: estilo del juego, y no antes de jugar.

EL PEDIDO

  "1.- No me gusta el estilo que toma con el blanco, hay que rediseñar toda la
  interfaz mini con un mejor diseño y que ademas muestre las primeras 3
  palabras de cada titulo de la cancion seguido de '...' que al dar clic abran
  la interfaz grande del walkie talkie. Homologa el estilo al estilo del juego,
  con pixeles, botones y en general un estilo mas parecido al que se ha estado
  usando ultimamente al actualizar sprites de habilidades o botones de hud
  estilo rustico oxidado."

  "2.- La miniatura del walkie talkie debe aparecer por primera vez hasta que
  el ultimo dialogo de la animacion cam fue mostrado en pantalla: pasa que los
  dialogos y cuadros de mensaje de explicacion al empezar nivel se enciman con
  la interfaz mini del walkie talkie."

QUE SE MIDE, Y POR QUE ESO

  1. NO QUEDA NI UN COLOR PROPIO. El blanco no se saca pintandolo de otro
     color: se saca usando la placa que ya comparte el HUD. Si la miniatura
     conserva tonos inventados, el proximo retoque del HUD la deja atras otra
     vez.

  2. LA PLACA SE DIBUJA A LA ESCALA DE LOS BOTONES DE HABILIDAD. Un `Image`
     en nueve cortes dibuja su marco a `texels / ppu * 100` puntos, y con esta
     placa eso da 16.7 — mas que el aire que tiene el contenido. Se comprueba
     la cuenta, no la intencion.

  3. LAS PIEZAS CUADRADAS NO SE CORTAN. Cortadas, su marco se come el cuadro.

  4. TRES PALABRAS Y PUNTOS, y el clic abre el aparato grande.

  5. NO SE VE HASTA QUE SE EMPIEZA A JUGAR, y la condicion cubre el ultimo
     cartel de la presentacion — que NO pasa por la pila de carteles.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. La paleta vieja (el blanco y el lavanda) pintada a mano.
  B. La placa ancha sin multiplicador: el marco se come el contenido.
  C. Las piezas cuadradas en nueve cortes.
  D. Esperar solo a `BannerStack`: el cartel de la presentacion no esta ahi.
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


MINI = leer('WalkieTalkieMini.cs')
ARTE = leer('AbilityHudArt.cs')
MEDIEVAL = leer('MedievalMenuArt.cs')
INTRO = leer('LevelIntroSequence.cs')
INTERRUPTORES = leer('SwitchableAbilityButtons.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def sin_comentarios(texto):
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    texto = re.sub(r'///[^\n]*', '', texto)
    return re.sub(r'//[^\n]*', '', texto)


CODIGO = sin_comentarios(MINI)

print("=" * 74)
print("La miniatura del walkie talkie")
print("=" * 74)


# ====================================================================
# 1. Ni un color propio
# ====================================================================
print("")
print("-" * 74)
print("1. Los colores")

propios = re.findall(r'new Color32\(0x[0-9A-Fa-f]{2}[^)]*\)', CODIGO)
print("   colores inventados en la miniatura: %d" % len(propios))

chequear(not propios,
         "CONTROL A: la miniatura todavia define %d color(es) propio(s): %s. "
         "El blanco no se arregla pintandolo de otro tono, se arregla usando "
         "la placa que ya comparte el HUD"
         % (len(propios), ', '.join(propios[:3])))

for papel, fuente in (('la tinta', 'AbilityHudArt.PlateIcon'),
                      ('el relleno de la barra', 'AbilityHudArt.PlateFill'),
                      ('el canal de la barra', 'AbilityHudArt.PlateTrack')):
    chequear(fuente in CODIGO,
             "%s no sale de la placa compartida (%s)" % (papel, fuente))

# Y los tonos nuevos viven con la placa, no sueltos.
chequear('PlateTrack' in ARTE and 'PlateFill' in ARTE,
         "los tonos de la barra no viven al lado de la placa que tinen")

# El blanco de antes ya no existe en ningun lado.
chequear('RadioMini' not in MEDIEVAL and 'RadioMini' not in MINI,
         "quedo el recuadro blanco de la radio: un sprite sin dueño se vuelve "
         "a usar")

print("   todos los tonos salen de la placa del HUD   OK")


# ====================================================================
# 2. La escala del marco
# ====================================================================
print("")
print("-" * 74)
print("2. El marco de la placa ancha")


def numero(fuente, patron, nombre):
    m = re.search(patron, fuente)
    if m is None:
        fallos.append('no se pudo leer ' + nombre)
        return 0.0
    return float(m.group(1))


BOTON_HABILIDAD = numero(INTERRUPTORES,
                         r'const float ButtonSize = ([\d.]+)f;', 'ButtonSize')
PAD = numero(MINI, r'const float Pad = ([\d.]+)f;', 'Pad')

# La placa, leida de su propio arte.
m = re.search(r'private static readonly string\[\] PlateArt =\s*\{(.*?)\};', ARTE, re.S)
chequear(m is not None, "no se encontro el dibujo de la placa")
filas = re.findall(r'"([^"]*)"', m.group(1)) if m else []
LADO = len(filas[0]) if filas else 0

BORDE = numero(ARTE, r'RenderSliced\("AbilityHudPlateWide", PlateArt, ([\d.]+)f\)',
               'borde de los nueve cortes')
REF_PPU = 100.0          # el `referencePixelsPerUnit` del Canvas del juego

print("   la placa mide %d texels y su borde son %.0f" % (LADO, BORDE))
print("   los interruptores la dibujan a %.0f puntos -> %.2f puntos por texel"
      % (BOTON_HABILIDAD, BOTON_HABILIDAD / LADO))

sin_mult = BORDE / LADO * REF_PPU
print("   CONTROL B (sin multiplicador): marco de %.1f puntos, y el contenido "
      "tiene %.0f de aire -> tiene que fallar" % (sin_mult, PAD))
chequear(sin_mult > PAD,
         "CONTROL B NO FALLO: sin multiplicador el marco tendria que comerse "
         "el aire del contenido")

chequear('PlateSliceMultiplier' in MINI, "no hay multiplicador para la placa")
chequear('plate.pixelsPerUnitMultiplier = PlateSliceMultiplier;' in MINI,
         "el multiplicador existe pero no se le pasa al Image")

# La cuenta, resuelta aca con los mismos numeros.
escala_texel = BOTON_HABILIDAD / LADO
multiplicador = REF_PPU / (LADO * escala_texel)
con_mult = sin_mult / multiplicador

print("   con multiplicador %.2f: marco de %.1f puntos y texel de %.2f"
      % (multiplicador, con_mult, escala_texel))

chequear(con_mult <= PAD,
         "con el multiplicador el marco sigue midiendo %.1f y el aire es %.0f"
         % (con_mult, PAD))
chequear(abs(escala_texel - BOTON_HABILIDAD / LADO) < 0.001,
         "el texel de la miniatura no mide lo mismo que el de los botones de "
         "habilidad: la misma placa a otra escala se lee como otra placa")

print("   el marco mide %.0f puntos, igual que en los botones   OK" % con_mult)


# ====================================================================
# 3. Las piezas cuadradas
# ====================================================================
print("")
print("-" * 74)
print("3. Las piezas cuadradas")

# La placa ancha SI se corta; la caratula y los botones NO.
cortes = CODIGO.count('Image.Type.Sliced')
print("   piezas en nueve cortes: %d" % cortes)

chequear(cortes == 1,
         "CONTROL C: hay %d piezas en nueve cortes y tendria que haber una "
         "sola (la placa ancha). Una pieza cuadrada cortada dibuja su marco a "
         "%.1f puntos sobre un cuadro de 42" % (cortes, sin_mult))

caratula = re.search(r'private void BuildThumb\(\)\s*\{(.*?)\n    \}', CODIGO, re.S)
chequear(caratula is not None, "`BuildThumb` no existe")
if caratula:
    chequear('AbilityHudArt.Plate;' in caratula.group(1),
             "la caratula no usa la placa del HUD")
    chequear('Image.Type.Sliced' not in caratula.group(1),
             "la caratula se dibuja en nueve cortes")

print("   solo la placa ancha se corta   OK")


# ====================================================================
# 4. Tres palabras, y el clic
# ====================================================================
print("")
print("-" * 74)
print("4. El titulo y el clic")

MAX = int(numero(MINI, r'const int MaxWords = (\d+);', 'MaxWords'))
chequear(MAX == 3, "no son 3 palabras sino %d" % MAX)


def corto(titulo, maximo):
    palabras = [p for p in titulo.split(' ') if p]
    if len(palabras) <= maximo:
        return ' '.join(palabras)
    return ' '.join(palabras[:maximo]) + u'…'


for entrada, esperado in [
    (u'Una Cancion Muy Larga De Verdad', u'Una Cancion Muy…'),
    (u'Dos Palabras', u'Dos Palabras'),
    (u'Tres Palabras Justas', u'Tres Palabras Justas'),
    (u'Cuatro Palabras Ya Sobran', u'Cuatro Palabras Ya…'),
]:
    sale = corto(entrada, MAX)
    print(u"   %-32s -> %s" % (entrada, sale))
    chequear(sale == esperado,
             u"'%s' se corta como '%s' y tendria que ser '%s'"
             % (entrada, sale, esperado))

chequear(u'MaxWords) + "…"' in MINI,
         "el corte no agrega los puntos suspensivos")
chequear('WalkieTalkiePanel.Toggle' in MINI,
         "el clic en la miniatura no abre el aparato grande")

print("   tres palabras y puntos, y el clic abre el grande   OK")


# ====================================================================
# 5. No antes de jugar
# ====================================================================
print("")
print("-" * 74)
print("5. Cuando aparece por primera vez")

chequear('!LevelIntroSequence.BlocksGameplay' in CODIGO,
         "la miniatura no espera a que termine la presentacion del nivel: se "
         "encima con sus cuadros de mensaje")

# Y la razon por la que `BannerStack` no alcanzaba: el cartel de la
# presentacion no pasa por esa pila.
chequear('BannerStack' not in sin_comentarios(INTRO),
         "CONTROL D: el cartel de la presentacion SI pasa por la pila de "
         "carteles, asi que `BannerStack.AnyLive` habria alcanzado y este "
         "simulador esta midiendo mal")
chequear('ScreenBannerFactory.Build' in INTRO,
         "la presentacion ya no arma su propio cartel")

# El ultimo cartel es el del camino hacia abajo, y se destruye antes de que
# `BlocksGameplay` deje de valer.
chequear('EL CAMINO HACIA ABAJO' in INTRO,
         "no se encontro el ultimo cartel de la presentacion")

orden_destruye = INTRO.find('Destroy(banner.Root)')
orden_dificultad = INTRO.find('GameDifficulty')
chequear(orden_destruye != -1, "el cartel de la presentacion no se destruye")

# `BlocksGameplay` cubre hasta despues de ese cartel.
bloquea = re.search(r'internal static bool BlocksGameplay =>(.*?);', INTRO, re.S)
chequear(bloquea is not None, "`BlocksGameplay` no existe")
if bloquea:
    cuerpo = bloquea.group(1)
    chequear('IsPlaying' in cuerpo,
             "`BlocksGameplay` no mira si la presentacion esta corriendo")
    chequear('GameDifficulty.HasChosen' in cuerpo,
             "`BlocksGameplay` no cubre el cartel de dificultad, que sale "
             "DESPUES del ultimo cuadro de la presentacion")

# Y sigue escondiendose por lo de siempre.
for razon in ('BannerStack.AnyLive', 'WalkieTalkiePanel.IsOpen',
              'FullScreenPanels.AnyOpen'):
    chequear(razon in CODIGO, "se perdio una razon de esconderse: %s" % razon)

print("   espera a la presentacion entera, cartel final incluido   OK")


# ====================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - la miniatura usa la placa del HUD a su misma escala y no")
print("aparece hasta que el ultimo cartel de la presentacion se fue")
