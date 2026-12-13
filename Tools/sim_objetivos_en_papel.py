# -*- coding: utf-8 -*-
"""
La tabla de objetivos convertida en hoja de cuaderno viejo.

EL PEDIDO

  "Actualizar diseño de tabla de objetivos: que sea una tipo hoja con rayas
  como si fuera hoja de cuaderno viejo antiguo color caqui dando la
  apariencia de hoja antigua (asi como las hojas de los libros de minijuegos
  o libro del gato). Asi logrando un diseño mas homologado al estilo
  artistico del juego con pixeles grandes y lore medieval / antiguo magico."

QUE SE REVISA

  1. QUE SEA PAPEL. El fondo es el sprite de hoja suelta, en nueve cortes y
     sin teñir — teñido, el caqui se multiplicaria por otro color y saldria
     otro papel.
  2. QUE SEA CAQUI, y de la misma familia que el pergamino de los libros: no
     un papel cualquiera, el de este juego un poco mas viejo.
  3. QUE SE LEA. Es lo unico que puede romperse al cambiar un fondo oscuro
     por uno claro, y es lo que paso con los colores viejos: estaban
     elegidos contra azul noche.
  4. QUE LAS RAYAS CAIGAN DONDE CAEN LOS RENGLONES. Se le preguntan al
     compositor del texto en vez de repartirlas cada `RowHeight`, que es lo
     que reserva el panel por objetivo y NO lo que mide un renglon.
  5. QUE LA TINTA SALGA DE UN SOLO LADO: la del libro, que es publica
     justamente para esto.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Los colores VIEJOS sobre el papel nuevo.
  B. Las rayas repartidas cada `RowHeight`.
"""
import io
import os
import re
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(os.path.dirname(AQUI), 'Assets', 'Scripts')


def leer(nombre):
    return io.open(os.path.join(SRC, nombre), encoding='utf-8').read()


PANEL = leer('LevelObjectivesPanel.cs')
FABRICA = leer('BookPageSpriteFactory.cs')
LIBRO = leer('AbilityBookWindow.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def color(texto, nombre):
    m = re.search(nombre + r' = new Color\(([\d.]+)f, ([\d.]+)f, ([\d.]+)f',
                  texto)
    return tuple(float(v) for v in m.groups()) if m else None


# ======================================================================
# 1. Es papel
# ======================================================================
print("=" * 74)
print("La tabla de objetivos, en hoja de cuaderno viejo")
print("=" * 74)
print("")
print("-" * 74)
print("1. El fondo")

chequear('BookPageSpriteFactory.LooseSheet' in PANEL,
         "el panel no usa la hoja de papel")
chequear('Image.Type.Sliced' in PANEL,
         "la hoja no va en nueve cortes: estirada a 250 de ancho, sus cantos "
         "se estirarian con ella")
chequear('background.color = Color.white' in PANEL,
         "la hoja va teñida: un `Image` multiplica su sprite por su color y "
         "el caqui saldria de otro color")

viejo_panel = re.search(r'Color Panel = new Color', PANEL)
chequear(viejo_panel is None,
         "sigue estando el rectangulo azul de antes")

print("   hoja suelta, en nueve cortes y sin teñir   OK")


# ======================================================================
# 2. Es caqui, y de la familia del libro
# ======================================================================
print("")
print("-" * 74)
print("2. El papel")

bloque = re.search(r'private static Sprite BuildLooseSheet\(\)(.*?)\n    \}\n',
                   FABRICA, re.S)
chequear(bloque is not None, "no existe la hoja suelta en la fabrica")
hoja = bloque.group(1) if bloque else ''

pagina = re.search(r'private static Sprite BuildPage\(\)(.*?)\n    \}\n',
                   FABRICA, re.S).group(1)

khaki = color(hoja, 'Color khaki')
khaki_dark = color(hoja, 'Color khakiDark')
borde = color(hoja, 'Color edge')
parchment = color(pagina, 'Color parchment')

papel = tuple((khaki[i] + khaki_dark[i]) * 0.5 for i in range(3))

print("   pergamino del libro: %.2f %.2f %.2f" % parchment)
print("   hoja de objetivos:   %.2f %.2f %.2f" % papel)

# MAS OSCURA Y MENOS CREMA. Caqui es pergamino envejecido: baja el brillo y
# el azul se va mas abajo que el rojo, que es lo que lo corre al verde.
chequear(sum(papel) < sum(parchment),
         "la hoja no es mas oscura que el pergamino del libro")
chequear(papel[0] > papel[1] > papel[2],
         "la hoja no va de rojo a azul: no es un tono de papel")

tono_libro = parchment[0] - parchment[2]
tono_hoja = papel[0] - papel[2]
print("   caida del rojo al azul: libro %.2f, hoja %.2f" % (tono_libro, tono_hoja))

chequear(abs(tono_hoja - tono_libro) < 0.12,
         "la hoja y el pergamino no son del mismo material: su caida de tono "
         "difiere en %.2f" % abs(tono_hoja - tono_libro))

chequear(sum(borde) < sum(papel),
         "el canto de la hoja no es mas oscuro que la hoja")

print("   el mismo papel, mas viejo   OK")


# ======================================================================
# 3. Se lee
# ======================================================================
print("")
print("-" * 74)
print("3. El contraste de la tinta sobre el papel")


def luminancia(c):
    def canal(v):
        return v / 12.92 if v <= 0.03928 else ((v + 0.055) / 1.055) ** 2.4

    r, g, b = (canal(v) for v in c)
    return 0.2126 * r + 0.7152 * g + 0.0722 * b


def contraste(a, b):
    la, lb = luminancia(a), luminancia(b)
    claro, oscuro = max(la, lb), min(la, lb)
    return (claro + 0.05) / (oscuro + 0.05)


tinta = color(LIBRO, 'Color Ink')
titulo = color(LIBRO, 'Color Heading')
hecho = color(PANEL, 'Color Done')

# La vara es la de accesibilidad de siempre: 4.5 para texto corriente y 3
# para el grande o en negrita. El titulo va en negrita y a 12; las filas a
# 11 normal.
MINIMO_CUERPO = 4.5
MINIMO_TITULO = 3.0

print("   %-18s %-8s %s" % ("", "contraste", "minimo"))
for nombre, c, minimo in (("tinta de fila", tinta, MINIMO_CUERPO),
                          ("hecho (verde)", hecho, MINIMO_CUERPO),
                          ("titulo (rubrica)", titulo, MINIMO_TITULO)):
    valor = contraste(c, papel)
    print("   %-18s %-8.1f %.1f" % (nombre, valor, minimo))

    chequear(valor >= minimo,
             "%s sobre el papel da %.1f de contraste, por debajo de %.1f"
             % (nombre, valor, minimo))

print("   todo se lee sobre el caqui   OK")


# ======================================================================
# Control A: los colores viejos
# ======================================================================
print("")
print("-" * 74)
print("Control A: los colores de antes, sobre el papel nuevo")

VIEJOS = {
    'pendiente (#DBE0F0)': (0.86, 0.88, 0.94),
    'hecho (#73EB8C)': (0.45, 0.92, 0.55),
    'titulo dorado': (1.0, 0.86, 0.35),
}

peor = 99.0
for nombre, c in VIEJOS.items():
    valor = contraste(c, papel)
    peor = min(peor, valor)
    print("   %-22s %.1f" % (nombre, valor))

if peor >= MINIMO_TITULO:
    fallos.append("EL CONTROL A NO FALLO: los colores viejos tambien se leian "
                  "sobre el papel (el peor da %.1f)" % peor)
else:
    print("   CONTROL OK: el mejor de los tres da %.1f — estaban elegidos "
          "contra azul noche" % max(contraste(c, papel) for c in VIEJOS.values()))


# ======================================================================
# 4. Las rayas caen sobre los renglones
# ======================================================================
print("")
print("-" * 74)
print("4. Las rayas")

chequear('cachedTextGenerator' in PANEL and 'generator.lines' in PANEL,
         "las rayas no se piden al compositor del texto")
chequear('generator.Populate' in PANEL,
         "no se fuerza la composicion: las rayas irian un refresco atrasadas")
chequear('rulesRoot' in PANEL and 'RuleAt' in PANEL,
         "no hay contenedor de rayas")

# Y que esten DEBAJO del texto: en una interfaz de Unity eso es el orden de
# la jerarquia, asi que el contenedor tiene que crearse antes.
pos_rayas = PANEL.find('rulesRoot = new GameObject')
pos_texto = PANEL.find('body = BuildText')
chequear(0 < pos_rayas < pos_texto,
         "las rayas se crean despues del texto: lo tacharian")

RENGLON = 11 * 1.15          # fontSize 11 con lineSpacing 1.15
FILA = float(re.search(r'RowHeight = ([\d.]+)f', PANEL).group(1))

print("   el panel reserva %.0f px por objetivo" % FILA)
print("   el renglon de la fuente mide %.1f px" % RENGLON)
print("   las rayas salen del compositor, no de los %.0f   OK" % FILA)


# ======================================================================
# Control B: rayas cada RowHeight
# ======================================================================
print("")
print("-" * 74)
print("Control B: repartir las rayas cada %.0f px" % FILA)

print("   %-8s %-12s %-12s %s" % ("fila", "renglon en", "raya en", "error"))

peor_error = 0.0
for i in range(1, 6):
    renglon = i * RENGLON
    raya = i * FILA
    error = abs(raya - renglon)
    peor_error = max(peor_error, error)
    print("   %-8d %-12.1f %-12.1f %.1f px" % (i, renglon, raya, error))

# Media altura de renglon ya es el texto cruzado por la raya.
if peor_error < RENGLON * 0.5:
    fallos.append("EL CONTROL B NO FALLO: repartirlas cada %.0f px tambien "
                  "caia sobre los renglones" % FILA)
else:
    print("   CONTROL OK: a la quinta fila la raya pasa %.0f px de largo, "
          "mas de medio renglon" % peor_error)


# ======================================================================
# 5. Una sola tinta
# ======================================================================
print("")
print("-" * 74)
print("5. De donde salen los colores")

chequear('AbilityBookWindow.Heading' in PANEL,
         "el titulo no usa la rubrica del libro")
chequear('AbilityBookWindow.Ink' in PANEL,
         "las filas no usan la tinta del libro")
chequear('AbilityBookWindow.InkSoft' in PANEL,
         "las rayas no usan la tinta suave del libro")

# CON LAS COMILLAS: los dos hexadecimales siguen nombrados en el comentario
# que explica por que se fueron, y un comentario no pinta nada. Lo que no
# puede volver es la CADENA.
chequear('"#DBE0F0"' not in PANEL and '"#73EB8C"' not in PANEL,
         "siguen los hexadecimales escritos a mano de los colores viejos")
chequear('ColorUtility.ToHtmlStringRGB' in PANEL,
         "los colores de fila no se calculan desde los `Color`: habria dos "
         "definiciones del mismo tono")

print("   la tinta sale del libro, y los hexadecimales se calculan   OK")


# ======================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - la lista es una hoja de cuaderno viejo, se lee, y las rayas "
      "caen donde caen los renglones")
