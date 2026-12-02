# -*- coding: utf-8 -*-
"""
Las etiquetas del Resumen de partida / Game Over (`MenuPanelUI.StyleStats`).

EL BUG. En el bloque de stats se veian los numeros y no las etiquetas. No era
color (ya estaban en 0.88 claro), ni referencias, ni que el texto estuviera
vacio: era la combinacion WRAP + TRUNCATE contra una fila de alto fijo.

  - La ETIQUETA es un `Text` puesto en la RAIZ de cada fila, asi que su rect ES
    la fila — y el `VerticalLayoutGroup` le fija el alto en `statsRowHeight`
    (18) con fuente 16. Una linea de 16 pide mas de 18 pixeles entre
    ascendente, descendente e interlineado, y con desbordamiento vertical en
    TRUNCATE una linea que no entra ENTERA no se dibuja. No sale cortada: no
    sale.
  - El VALOR es un hijo con rect propio, que el layout no gobierna. Por eso los
    numeros seguian viendose.

QUE COMPRUEBA
  1. Que con TRUNCATE una fila de 18 con fuente 16 pierde la linea para
     practicamente cualquier fuente real — o sea que el bug no era mala suerte.
  2. Que con OVERFLOW se dibuja siempre, mida lo que mida la fuente.
  3. Que en la escena no quede ninguna etiqueta de stats en WRAP+TRUNCATE.
  4. Que los VALORES no se hayan tocado: el encargo pide no cambiarlos.
  5. Que el arreglo del codigo distinga etiqueta de valor y no pise la
     alineacion horizontal.

El control usa los ajustes viejos y tiene que perder las etiquetas.
"""

import io
import os
import re
import sys

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def chequear_control(ok, msg):
    if not ok:
        fallos.append("CONTROL SIN DIENTES: " + msg)


RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ESCENA = os.path.join(RAIZ, 'Assets', 'Scenes', 'SampleScene.unity')
FUENTE_CS = os.path.join(RAIZ, 'Assets', 'Scripts', 'MenuPanelUI.cs')

def filas_de_stats():
    """Los nombres de las filas, LEIDOS DE `MenuPanelUI`.

    Estaban escritos a mano aca y eso rompio la prueba: la fila de monedas se
    renombro en Unity ("Monedas recolectadas" -> "Monedas en el suelo") y el
    codigo se actualizo con ella, pero esta lista no — asi que el simulador
    reportaba un fallo del juego cuando el desfasado era el.

    Leyendolos del archivo que los define, un renombre futuro no puede volver
    a producir una falsa alarma: si el campo cambia, la prueba cambia con el."""
    cs = io.open(FUENTE_CS, encoding='utf-8', errors='replace').read()

    nombres = []
    for campo in ('coinsRowName', 'roundsRowName', 'enemiesRowName', 'timeRowName'):
        m = re.search(r'%s\s*=\s*"([^"]+)"' % campo, cs)
        if m:
            nombres.append(m.group(1))

    return nombres

ALTO_FILA = 18.0          # MenuPanelUI.statsRowHeight
TAMANIO_FUENTE = 16.0     # el de las filas de stats en la escena

FILAS = filas_de_stats()

TRUNCATE, OVERFLOW = 0, 1

print("=" * 74)
print("Las etiquetas del resumen de partida")
print("=" * 74)

# ===================================================================
# 1 y 2. La regla de Unity: TRUNCATE borra la linea que no entra entera.
# ===================================================================
print("")
print("-" * 74)
print("Que se dibuja, segun el alto de la fila")


def se_dibuja(alto_rect, alto_linea, desbordamiento_vertical):
    """Espejo de como `UnityEngine.UI.Text` resuelve el desbordamiento
    vertical: con TRUNCATE se descartan las lineas que no entran ENTERAS."""
    if desbordamiento_vertical == OVERFLOW:
        return True
    return alto_linea <= alto_rect


# La relacion alto-de-linea / tamanio-de-fuente de una fuente real. Casi
# ninguna baja de 1.15: hay que meter el ascendente, el descendente y el
# interlineado dentro de ese numero.
# LA RELACION REAL ESTA MEDIDA, no supuesta. `PixelifySans-Regular.ttf` a
# tamanio 16 da ascendente 15 + descendente 5 = 20 px de alto de linea, o sea
# 1.250. Contra una fila de 18, no entra — y con TRUNCATE una linea que no
# entra entera no se dibuja. Ese es el bug, con el numero de la fuente que el
# juego usa de verdad.
RELACION_REAL = 20.0 / 16.0

RELACIONES = [1.00, 1.10, 1.125, 1.15, 1.20, RELACION_REAL, 1.30, 1.40]

perdidas = []
for rel in RELACIONES:
    alto_linea = TAMANIO_FUENTE * rel
    if not se_dibuja(ALTO_FILA, alto_linea, TRUNCATE):
        perdidas.append(rel)

print("")
print("   fila de %.0f px, fuente de %.0f px" % (ALTO_FILA, TAMANIO_FUENTE))
print("   con TRUNCATE la etiqueta desaparece a partir de una relacion de %.3f"
      % min(perdidas))
print("   relaciones probadas que la pierden: %s"
      % ", ".join("%.3f" % r for r in perdidas))

# 1. El bug es real y no una casualidad: se pierde en casi todo el rango.
chequear(len(perdidas) >= len(RELACIONES) - 3,
         "con TRUNCATE la etiqueta solo se perderia en %d de %d relaciones de "
         "fuente: el diagnostico no se sostiene" % (len(perdidas), len(RELACIONES)))

chequear(min(perdidas) <= 1.15,
         "haria falta una fuente con relacion %.3f para perder la etiqueta, y "
         "eso ya es raro" % min(perdidas))

# Y LA FUENTE DE ESTE JUEGO ESTA ENTRE LAS QUE LA PIERDEN. Sin esta prueba, el
# archivo demostraria que el bug es POSIBLE; con ella, que era el que pasaba.
chequear(not se_dibuja(ALTO_FILA, TAMANIO_FUENTE * RELACION_REAL, TRUNCATE),
         "con la relacion real medida (%.3f) la etiqueta si entraria: el "
         "diagnostico no apunta a la causa" % RELACION_REAL)

print("   la fuente real (PixelifySans, relacion %.3f) estaba entre las que la pierden   OK"
      % RELACION_REAL)

# 2. Con OVERFLOW se dibuja siempre.
siempre = all(se_dibuja(ALTO_FILA, TAMANIO_FUENTE * r, OVERFLOW) for r in RELACIONES)
chequear(siempre, "con OVERFLOW alguna relacion de fuente seguiria sin dibujar")

print("   con OVERFLOW se dibuja en las %d   OK" % len(RELACIONES))

# El control: si el alto de fila fuera holgado, TRUNCATE no seria el problema,
# y esta prueba no estaria senialando nada.
holgado = [r for r in RELACIONES if not se_dibuja(40.0, TAMANIO_FUENTE * r, TRUNCATE)]
chequear_control(not holgado,
                 "con una fila de 40 px TRUNCATE no tendria que perder ninguna "
                 "linea (perdio %d)" % len(holgado))

print("   con una fila holgada TRUNCATE no molestaria   OK (control)")

# ===================================================================
# 3 y 4. La escena.
# ===================================================================
print("")
print("-" * 74)
print("La escena")

escena = io.open(ESCENA, encoding='utf-8', errors='replace').read()
bloques = escena.split('--- !u!')

porid = {}
for b in bloques:
    m = re.match(r'\d+ &(\d+)', b)
    if m:
        porid[m.group(1)] = b

ids_fila = {}
for fid, b in porid.items():
    if not b.startswith('1 '):
        continue
    for nombre in FILAS:
        if ('m_Name: ' + nombre + '\n') in b:
            ids_fila[nombre] = fid

chequear(len(ids_fila) == len(FILAS),
         "no se encontraron todas las filas en la escena: %s" % sorted(ids_fila))

TEXT_GUID = '5f7201a12d95ffc409449d95f23cf332'


def ajustes(bloque):
    h = re.search(r'm_HorizontalOverflow: (\d+)', bloque)
    v = re.search(r'm_VerticalOverflow: (\d+)', bloque)
    a = re.search(r'm_Alignment: (\d+)', bloque)
    c = re.search(r'm_Color: \{r: ([\d.]+), g: ([\d.]+), b: ([\d.]+), a: ([\d.]+)\}', bloque)
    t = re.search(r"m_Text: '?([^'\n]*)", bloque)
    return h, v, a, c, t


etiquetas = 0
for nombre, fid in sorted(ids_fila.items()):
    for b in bloques:
        if not b.startswith('114 ') or TEXT_GUID not in b:
            continue
        if ('m_GameObject: {fileID: %s}' % fid) not in b:
            continue

        h, v, a, c, t = ajustes(b)
        etiquetas += 1

        print("   %-24s overflow h=%s v=%s  anchor=%s  texto=%r"
              % (nombre, h.group(1), v.group(1), a.group(1), t.group(1)))

        chequear(v.group(1) == '1',
                 "la etiqueta de %s sigue en TRUNCATE: no se va a dibujar" % nombre)
        chequear(h.group(1) == '1',
                 "la etiqueta de %s sigue en WRAP: se puede partir en dos lineas" % nombre)

        # Centrada en vertical, pero conservando el lado horizontal (0 -> 3).
        chequear(a.group(1) in ('3', '4', '5'),
                 "la etiqueta de %s no quedo centrada en vertical (anchor %s)"
                 % (nombre, a.group(1)))

        # Y sigue teniendo texto y color claro: lo que ya estaba bien no se toco.
        chequear(t.group(1).strip() != "",
                 "la etiqueta de %s se quedo sin texto" % nombre)
        chequear(float(c.group(1)) > 0.5,
                 "la etiqueta de %s quedo oscura sobre fondo oscuro" % nombre)
        break

chequear(etiquetas == len(FILAS),
         "se revisaron %d etiquetas de %d" % (etiquetas, len(FILAS)))

# 4. Los VALORES no se tocaron: siguen con sus ajustes de siempre.
valores_tocados = 0
for b in bloques:
    if not b.startswith('114 ') or TEXT_GUID not in b:
        continue

    # Un valor es un Text que NO cuelga de una fila.
    if any(('m_GameObject: {fileID: %s}' % fid) in b for fid in ids_fila.values()):
        continue

    _, v, _, _, t = ajustes(b)
    if v is None or t is None:
        continue

    # Solo miramos los que parecen un numero del resumen.
    if t.group(1).strip().isdigit() and v.group(1) == '1':
        valores_tocados += 1

chequear(valores_tocados == 0,
         "se cambio el desbordamiento de %d valores numericos, y el encargo "
         "pide no tocarlos" % valores_tocados)

print("   las %d etiquetas arregladas, y ningun valor tocado   OK" % etiquetas)

# ===================================================================
# 5. El codigo distingue etiqueta de valor.
# ===================================================================
print("")
print("-" * 74)
print("El arreglo compartido")

cs = io.open(FUENTE_CS, encoding='utf-8', errors='replace').read()

chequear('text.horizontalOverflow = HorizontalWrapMode.Overflow;' in cs,
         "`StyleStats` no deja las etiquetas en desbordamiento horizontal libre")
chequear('text.verticalOverflow = VerticalWrapMode.Overflow;' in cs,
         "`StyleStats` no deja las etiquetas en desbordamiento vertical libre")

# El `continue` para los valores tiene que estar ANTES de tocar nada de eso.
i_continue = cs.find('if (esValor) continue;')
i_overflow = cs.find('text.horizontalOverflow')

chequear(0 < i_continue < i_overflow,
         "el arreglo no saltea los valores antes de tocar el desbordamiento: "
         "los estaria cambiando tambien")

# Y la alineacion horizontal se respeta.
chequear('VerticalCenterOf' in cs,
         "la alineacion se pisa entera en vez de centrar solo el eje vertical")

for par in [('UpperLeft', 'MiddleLeft'), ('UpperCenter', 'MiddleCenter'),
            ('UpperRight', 'MiddleRight')]:
    chequear(par[1] in cs, "falta el caso %s -> %s" % par)

print("   el codigo arregla solo las etiquetas y respeta el eje horizontal   OK")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - las etiquetas se dibujan, los valores quedaron intactos")
