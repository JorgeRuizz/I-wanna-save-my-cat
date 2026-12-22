# -*- coding: utf-8 -*-
"""
Revisa el segundo renglon de la barra de compra rapida (`QuickShopBar`) y los
iconos nuevos de la tienda (`ShopStatIconFactory`).

LOS TRES PEDIDOS QUE CUBRE

  A. "Limitar la cantidad de items nuevos que aparecen abajo en el 2do
     renglon para que no se desborden del container tapando los objetivos a
     la derecha: que sean 10 como maximo y si llega un 11 aparecera en la
     posicion del 11 un boton para abrir la tienda."

  B. "No deben salir habilidades en esta tienda si aun no las tengo
     desbloqueadas: actualmente salen mejoras de habilidades que ni siquiera
     tengo, solo debo poder comprar mejoras de habilidades que ya tengo."

  C. "Mejora diseno de todos los iconos de stats y de las trampas de la
     tienda de habilidades, con estilo pixel grande."

COMO SE REVISA
  Lo de A y B es geometria y reglas: se simula el renglon con el mismo
  criterio del codigo y se mide cuanto ocupa CONTRA EL RENGLON DE ARRIBA, que
  es la medida que el juego ya acepta sin taparle nada al panel de objetivos
  (ver el comentario de `ANCHO_STATS`).

  Lo de C no se puede revisar "a ojo" desde un script, y tampoco hace falta:
  lo que SI se puede comprobar es que los dibujos existan, que midan lo que
  dicen medir, que ninguno sea una silueta de un solo color y —sobre todo—
  QUE NO SE REPITAN, que era el defecto mas visible de los viejos (el mismo
  rayo en cinco botones distintos).

LOS CONTROLES, QUE TIENEN QUE FALLAR
  1. El renglon SIN TOPE: se pasa del ancho del renglon de stats y del
     Canvas entero.
  2. Las filas del Centro metidas en la barra, que es como estaba.
  3. Los iconos VIEJOS: cinco botones compartian dibujo.
"""
import io
import os
import re
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(os.path.dirname(AQUI), 'Assets', 'Scripts')

BARRA = io.open(os.path.join(SRC, 'QuickShopBar.cs'), encoding='utf-8').read()
TIENDA = io.open(os.path.join(SRC, 'Shop.cs'), encoding='utf-8').read()
ICONOS = io.open(os.path.join(SRC, 'ShopStatIconFactory.cs'),
                 encoding='utf-8').read()

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


# ======================================================================
# A. El renglon no se desborda
# ======================================================================
#
# Las medidas salen de los `[SerializeField]` de `QuickShopBar`; el ancho de
# referencia, del `CanvasScaler` de la escena.
ANCHO_BOTON = 46.0        # QuickShopBar.buttonWidth
SEPARACION = 4.0          # QuickShopBar.buttonSpacing
ANCHO_MONEDAS = 50.0      # el contador de monedas, al principio del renglon de stats
BOTONES_STATS = 11        # QuickShopBar.EntryCount
TOPE = 10                 # QuickShopBar.MaxSpecialButtons

# El ancho del Canvas, del CanvasScaler de la escena.
ANCHO_CANVAS = 800.0


def ancho_renglon(casillas):
    return casillas * ANCHO_BOTON + max(0, casillas - 1) * SEPARACION


# ====================== CONTRA QUE SE MIDE ======================
#
# No contra un numero inventado, sino contra EL RENGLON DE ARRIBA. El de los
# stats tiene once botones mas el contador de monedas, esta en el mismo panel
# centrado, y nadie se quejo de el: es la medida que el juego ya acepta sin
# taparle nada al panel de objetivos. Si el segundo renglon no se pasa de ese
# ancho, no puede tapar nada que el primero no tape.
ANCHO_STATS = (ANCHO_MONEDAS + BOTONES_STATS * ANCHO_BOTON
               + BOTONES_STATS * SEPARACION)


def se_pasa(casillas):
    return ancho_renglon(casillas) > ANCHO_STATS


def casillas_mostradas(comprables, tope):
    """Lo que hace `RefreshSpecialUpgrades`: hasta `tope` compras y, si
    sobraron, una casilla mas para el boton de la Tienda."""
    visibles = min(comprables, tope) if tope else comprables
    hay_mas = comprables > visibles
    return visibles + (1 if hay_mas else 0)


print("=" * 74)
print("El segundo renglon de la barra de compra rapida")
print("=" * 74)
print("")
print("  boton %dpx + %dpx de aire; el renglon de stats mide %.0f y el Canvas %.0f"
      % (ANCHO_BOTON, SEPARACION, ANCHO_STATS, ANCHO_CANVAS))
print("")
print("  %-12s %-10s %-10s %s"
      % ("comprables", "casillas", "ancho", "se pasa del de stats"))

for comprables in (3, 8, 10, 11, 14, 20, 28):
    casillas = casillas_mostradas(comprables, TOPE)
    ancho = ancho_renglon(casillas)
    print("  %-12d %-10d %-10.0f %s"
          % (comprables, casillas, ancho, "SI" if se_pasa(casillas) else "no"))

    chequear(not se_pasa(casillas),
             "con %d comprables el renglon mide %.0f, mas que los %.0f del "
             "renglon de stats" % (comprables, ancho, ANCHO_STATS))
    chequear(ancho <= ANCHO_CANVAS,
             "con %d comprables el renglon mide %.0f y el Canvas %.0f"
             % (comprables, ancho, ANCHO_CANVAS))
    chequear(casillas <= TOPE + 1,
             "con %d comprables salen %d casillas" % (comprables, casillas))

# la casilla 11 es el boton, y solo aparece cuando sobra algo
chequear(casillas_mostradas(10, TOPE) == 10,
         "con 10 comprables ya sale el boton de la Tienda, y no tiene que salir")
chequear(casillas_mostradas(11, TOPE) == 11,
         "con 11 comprables no aparecio el boton en la casilla 11")

print("")
print("   con 10 comprables: %d casillas (sin boton)" % casillas_mostradas(10, TOPE))
print("   con 11 comprables: %d casillas (10 compras + el boton)"
      % casillas_mostradas(11, TOPE))

# y lo que dice el codigo
chequear('MaxSpecialButtons = 10' in BARRA,
         "`MaxSpecialButtons` ya no vale 10 en QuickShopBar")
chequear('shop.OpenShop()' in BARRA,
         "el boton de la casilla 11 no abre la Tienda de Habilidades")


# ======================================================================
# Control 1: el renglon sin tope
# ======================================================================
print("")
print("-" * 74)
print("Control 1: el renglon sin tope, que es como estaba")

peor = casillas_mostradas(28, 0)
print("   con 28 comprables: %d casillas, %.0f px de ancho"
      % (peor, ancho_renglon(peor)))

if not se_pasa(peor) and ancho_renglon(peor) <= ANCHO_CANVAS:
    fallos.append("EL CONTROL 1 NO FALLO: sin tope el renglon tampoco se "
                  "pasaba, asi que el tope no hacia falta")
else:
    print("   CONTROL OK: %.0f px de ancho contra los %.0f del renglon de "
          "stats, y el Canvas mide %.0f"
          % (ancho_renglon(peor), ANCHO_STATS, ANCHO_CANVAS))


# ======================================================================
# B. Nada que el jugador no tenga
# ======================================================================
print("")
print("-" * 74)
print("B. Lo que puede salir en el renglon")

filas = re.search(r'private List<ShopRowData> BuildSpecialRows\(\)(.*?)\n    \}',
                  BARRA, re.S)
chequear(filas is not None, "no se encontro `BuildSpecialRows`")
cuerpo = filas.group(1) if filas else ''

usa_habilidades = 'GetAbilityShopRows' in cuerpo
usa_trampas = 'GetQuickTrapShopRows' in cuerpo
usa_centro = 'GetRows' in cuerpo or 'Centro · ' in cuerpo

print("   mejoras de habilidad (con su candado): %s" % usa_habilidades)
print("   trampas y colocables:                  %s" % usa_trampas)
print("   desbloqueos del Centro:                %s" % usa_centro)

chequear(usa_habilidades and usa_trampas,
         "la barra dejo de ofrecer las mejoras o las trampas")
chequear(not usa_centro,
         "la barra sigue metiendo las filas del Centro, que son desbloqueos "
         "de habilidades que el jugador NO tiene")

# y el candado de cada mejora de habilidad sigue en pie
habilidades = re.search(r'public List<ShopRowData> GetAbilityShopRows\(\)(.*?)\n    \}',
                        TIENDA, re.S)
chequear(habilidades is not None, "no se encontro `GetAbilityShopRows`")
cuerpo_hab = habilidades.group(1) if habilidades else ''
lineas = [l for l in cuerpo_hab.split('\n') if 'new ShopRowData' in l]
sin_candado = [l for l in lineas if 'isLocked' not in l]

print("   filas de mejora de habilidad: %d, sin candado: %d"
      % (len(lineas), len(sin_candado)))

chequear(len(lineas) > 0, "no hay filas de mejora de habilidad")
chequear(not sin_candado,
         "%d mejoras de habilidad no preguntan si el jugador la tiene"
         % len(sin_candado))

# La fila se llamaba `data` y ahora se llama `row`: lo que importa es que el
# candado se consulte, no con que nombre.
chequear('.IsLocked' in BARRA,
         "la barra dejo de mirar el candado de cada fila")


# ======================================================================
# Control 2: las filas del Centro adentro
# ======================================================================
print("")
print("-" * 74)
print("Control 2: con las filas del Centro, que es como estaba")

CENTRO = io.open(os.path.join(SRC, 'EnergyCenterShop.cs'), encoding='utf-8').read()
filas_centro = re.search(r'public List<ShopRowData> GetRows\(\)(.*?)\n    \}',
                         CENTRO, re.S)
lineas_centro = [l for l in filas_centro.group(1).split('\n')
                 if 'new ShopRowData' in l] if filas_centro else []
candadas = [l for l in lineas_centro if 'isLocked' in l]

print("   el Centro aporta %d filas, y %d tienen candado"
      % (len(lineas_centro), len(candadas)))

if candadas:
    fallos.append("EL CONTROL 2 NO FALLO: las filas del Centro tienen "
                  "candado, asi que sacarlas de la barra no hacia falta")
else:
    print("   CONTROL OK: ninguna pregunta si la tenes — por eso salian "
          "habilidades sin desbloquear")

# y ademas eran las que desbordaban el renglon
con_centro = casillas_mostradas(len(lineas_centro) + 12, 0)
print("   y con ellas adentro el renglon llegaba a %d casillas (%.0f px)"
      % (con_centro, ancho_renglon(con_centro)))


# ======================================================================
# C. Los dibujos nuevos
# ======================================================================
print("")
print("-" * 74)
print("C. Los iconos")

LADO = 24

bloques = re.findall(r'private static readonly string\[\] (\w+)Art =\s*\{(.*?)\};',
                     ICONOS, re.S)
arte = {}
for nombre, cuerpo_art in bloques:
    arte[nombre] = re.findall(r'"([^"]*)"', cuerpo_art)

print("   dibujos encontrados: %d" % len(arte))
chequear(len(arte) >= 18, "solo hay %d dibujos y tenian que ser 18" % len(arte))

# las letras que la fabrica sabe pintar
paleta = set(re.findall(r"case '(.)': return", ICONOS))
paleta.add('.')
print("   colores en la paleta: %d" % (len(paleta) - 1))

huellas = {}
for nombre, filas_art in sorted(arte.items()):
    chequear(len(filas_art) == LADO,
             "%s tiene %d filas y tenian que ser %d"
             % (nombre, len(filas_art), LADO))

    anchos = set(len(f) for f in filas_art)
    chequear(anchos == {LADO},
             "%s tiene filas de %s caracteres" % (nombre, sorted(anchos)))

    usadas = set(''.join(filas_art))
    desconocidas = usadas - paleta
    chequear(not desconocidas,
             "%s usa letras que la paleta no conoce: %s"
             % (nombre, sorted(desconocidas)))

    pintados = sum(1 for f in filas_art for c in f if c != '.')
    chequear(pintados > LADO * LADO * 0.1,
             "%s solo pinta %d pixeles: esta casi vacio" % (nombre, pintados))

    # NO ES UNA SILUETA. Lo que distingue un dibujo de una silueta es que
    # tenga volumen: contorno, cuerpo y al menos una luz y una sombra.
    tonos = len(usadas - set('.'))
    chequear(tonos >= 4,
             "%s usa %d colores: es una silueta, no un dibujo" % (nombre, tonos))

    huellas.setdefault('\n'.join(filas_art), []).append(nombre)

repetidos = [v for v in huellas.values() if len(v) > 1]
print("   dibujos repetidos: %d" % len(repetidos))
for grupo in repetidos:
    fallos.append("estos botones comparten dibujo: %s" % ', '.join(grupo))

# y que de verdad los use la tienda
for nombre in ('Heart', 'CenterHeart', 'Quiver', 'WingedBoot', 'Broadhead',
               'Hourglass', 'Dagger', 'DaggerReach', 'DaggerSpeed', 'Clover',
               'CritStar'):
    chequear('ShopStatIconFactory.%s' % nombre in BARRA,
             "la barra no usa el icono %s" % nombre)

for nombre in ('Barricade', 'SpikeTrap', 'ElectricTrap', 'IronGrate',
               'Insecticide', 'Arrow'):
    chequear('ShopStatIconFactory.%s' % nombre in TIENDA,
             "la Tienda no usa el icono %s" % nombre)

chequear('FilterMode.Point' in ICONOS,
         "los iconos se siguen filtrando suave: a 24 pixeles estirados a 40 "
         "eso es una mancha")


# ======================================================================
# Control 3: los iconos viejos
# ======================================================================
print("")
print("-" * 74)
print("Control 3: los iconos de antes")

# Como estaban escritos en `Shop.cs` antes de este lote: metodo + color.
VIEJOS = {
    'Vida': 'Heart(rojo)',
    'Vida de los Centros': 'Heart(celeste)',
    'Flechas': 'ArrowUp(marron)',
    'Capacidad de Flechas': 'ArrowUp(dorado)',
    'Velocidad de Movimiento': 'Bolt',
    'Danio de Disparo': 'Spearhead',
    'Velocidad de Carga': 'Hourglass',
    'Danio de Daga': 'Blade',
    'Alcance de Daga': 'Expand',
    'Velocidad de Daga': 'Bolt',
    'Suerte': 'Clover',
    'Probabilidad Critica': 'Star',
    'Trampa electrificante': 'Bolt',
    'Insecticida azul': 'Bolt',
}

formas = {}
for boton, forma in VIEJOS.items():
    base = forma.split('(')[0]
    formas.setdefault(base, []).append(boton)

compartidos = {k: v for k, v in formas.items() if len(v) > 1}
print("   formas distintas para %d botones: %d" % (len(VIEJOS), len(formas)))
for forma, botones in sorted(compartidos.items()):
    print("     %-10s lo usaban %d: %s" % (forma, len(botones),
                                           ', '.join(botones)))

if not compartidos:
    fallos.append("EL CONTROL 3 NO FALLO: los iconos viejos ya eran todos "
                  "distintos")
else:
    print("   CONTROL OK: el mismo dibujo en varios botones, que es lo que se "
          "arreglo")


# ======================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - el renglon no pasa de 11 casillas, no ofrece lo que no tenes, "
      "y los %d dibujos son distintos" % len(arte))
