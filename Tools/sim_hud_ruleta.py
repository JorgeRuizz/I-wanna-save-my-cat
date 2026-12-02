# -*- coding: utf-8 -*-
"""Con la ruleta o los dados abiertos no puede quedar nada del HUD.

EL REPORTE

  "Al tener abierta la ruleta / los dados hay que ocultar todo hud que
   corresponde al gameplay; actualmente sigue saliendo el hud de la tienda de
   habilidades de abajo y el minimapa con la torre dibujada, todo hay que
   quitarlo, agrandar un poco el container hacia los lados y centrarlo por lo
   que se quito."

LA CAUSA

  `GameplayHudHider` apaga los hijos del Canvas, pero TRES piezas no pasan
  por el y se esconden solas, cada una con su propia lista escrita a mano:

    - LA TIRA DE HABILIDADES (`AbilitiesHudIconStyler`): no se puede apagar
      desde afuera porque el `activeSelf` de cada fila lo maneja el script de
      su habilidad todos los cuadros. Se aparta sola.
    - EL MINIMAPA (`Minimap`) y LA BARRA DE TIENDA (`QuickShopBar`): por lo
      mismo, deciden cuadro a cuadro si se ven.

  Y las tres listas se habian separado: la tira ya conocia los dados, el
  minimapa y la barra no, y NINGUNA conocia la ruleta de huevos. De ahi que
  con la ruleta abierta quedaran justo esas dos en pantalla.

LO QUE SE MIDE

  1. LA TABLA ENTERA: las tres piezas contra las cuatro ventanas. Ninguna
     casilla puede quedar visible.
  2. QUE LA LISTA SEA UNA SOLA, o se vuelven a separar.
  3. QUE EL CONTAINER quede mas ancho, centrado y dentro de la pantalla.

Los controles reproducen las tres listas de antes y tienen que FALLAR.

    python Tools/sim_hud_ruleta.py
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


PANELS = read('FullScreenPanels.cs')
STYLER = read('AbilitiesHudIconStyler.cs')
MINIMAP = read('Minimap.cs')
QUICKBAR = read('QuickShopBar.cs')
ROULETTE = read('EggRouletteReward.cs')
BANNER = read('ScreenBannerFactory.cs')
DICE = read('LuckyDicePanel.cs')

fallos = []
controles = []


def check(ok, msg):
    if not ok:
        fallos.append(msg)


def control(ok, msg):
    if ok:
        controles.append(msg)
    else:
        fallos.append('CONTROL SIN DIENTES: ' + msg)


VENTANAS = ['AbilityBookWindow', 'BookshelfArchiveWindow',
            'LuckyDicePanel', 'EggRouletteReward']

NOMBRES = {
    'AbilityBookWindow': 'libro',
    'BookshelfArchiveWindow': 'archivo',
    'LuckyDicePanel': 'dados',
    'EggRouletteReward': 'ruleta',
}

PIEZAS = {
    'tira de habilidades': STYLER,
    'minimapa': MINIMAP,
    'barra de tienda': QUICKBAR,
}


def conoce(fuente, ventana):
    """Si esa pieza se esconde con esa ventana, directo o por el embudo."""
    if 'FullScreenPanels.ContentWindowOpen' in fuente:
        return '%s.IsOpen' % ventana in PANELS

    return '%s.IsOpen' % ventana in fuente


# ======================================================================
# 1. La tabla
# ======================================================================
print('--- se esconde con cada ventana ---')
print('     %-22s %s' % ('', '  '.join('%-8s' % NOMBRES[v] for v in VENTANAS)))

faltan = []
for pieza, fuente in PIEZAS.items():
    fila = []
    for v in VENTANAS:
        ok = conoce(fuente, v)
        fila.append('%-8s' % ('si' if ok else 'NO'))
        if not ok:
            faltan.append((pieza, NOMBRES[v]))
    print('     %-22s %s' % (pieza, '  '.join(fila)))

check(not faltan,
      'estas piezas se quedan en pantalla: %s'
      % ', '.join('%s con %s' % (p, v) for p, v in faltan))


# ======================================================================
# 2. Una sola lista
# ======================================================================
print('')
print('--- una sola lista ---')

for pieza, fuente in PIEZAS.items():
    check('FullScreenPanels.ContentWindowOpen' in fuente,
          'la %s sigue con su lista escrita a mano' % pieza)

# Y que ninguna conserve la vieja al lado: dos reglas se separan.
def pelado(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


for pieza, fuente in PIEZAS.items():
    sueltas = [v for v in VENTANAS if '%s.IsOpen' % v in pelado(fuente)]
    check(not sueltas,
          'la %s todavia pregunta a mano por %s' % (pieza, ', '.join(sueltas)))

print('     las tres preguntan `FullScreenPanels.ContentWindowOpen`   OK')

# El embudo conoce las cuatro.
for v in VENTANAS:
    check('%s.IsOpen' % v in PANELS,
          'el embudo no conoce %s' % NOMBRES[v])

print('     y el embudo conoce las cuatro ventanas   OK')


# ====================== los controles ======================
#
# Las tres listas de antes, tal como estaban escritas.
ANTES = {
    'tira de habilidades': ['AbilityBookWindow', 'BookshelfArchiveWindow',
                            'LuckyDicePanel'],
    'minimapa': ['AbilityBookWindow', 'BookshelfArchiveWindow'],
    'barra de tienda': ['AbilityBookWindow', 'BookshelfArchiveWindow'],
}

visibles_antes = []
for pieza, lista in ANTES.items():
    for v in VENTANAS:
        if v not in lista:
            visibles_antes.append((pieza, NOMBRES[v]))

con_ruleta = [p for p, v in visibles_antes if v == 'ruleta']
print('')
print('     antes, con la ruleta abierta quedaban en pantalla: %s'
      % ', '.join(con_ruleta))

control(len(con_ruleta) == 3,
        'con las listas de antes, la ruleta dejaba las tres piezas en '
        'pantalla: %s' % ', '.join(con_ruleta))

con_dados = [p for p, v in visibles_antes if v == 'dados']
control(len(con_dados) == 2,
        'y con los dados quedaban dos: %s' % ', '.join(con_dados))


# ======================================================================
# 3. El container
# ======================================================================
print('')
print('--- el container de la ruleta ---')

CANVAS_W, CANVAS_H = 800.0, 600.0

ANCHO = float(re.search(r'PanelWidth = ([0-9.]+)f', ROULETTE).group(1))
COMPARTIDO = float(re.search(r'PanelWidth = ([0-9.]+)f', BANNER).group(1))

print('     ruleta: %.0f de ancho (el compartido de los carteles sigue en %.0f)'
      % (ANCHO, COMPARTIDO))

check(ANCHO > COMPARTIDO,
      'la ruleta no quedo mas ancha (%.0f contra %.0f)' % (ANCHO, COMPARTIDO))
check(ANCHO <= CANVAS_W - 60,
      'la ruleta mide %.0f sobre un lienzo de %.0f: se come los bordes'
      % (ANCHO, CANVAS_W))

margen = (CANVAS_W - ANCHO) / 2
print('     le quedan %.0f px de margen a cada lado' % margen)
check(margen >= 30, 'solo quedan %.0f px de margen' % margen)

# Y el compartido no se toco: lo usan el cartel de dificultad y los avisos.
check(COMPARTIDO == 614,
      'cambio `ScreenBannerFactory.PanelWidth`, que es de TODOS los carteles')

# Centrada, y con pivote al medio: el alto lo decide un ContentSizeFitter, asi
# que una posicion calculada a mano se rompe al saltar una linea de texto.
check('parts.Rect.anchorMin = new Vector2(0.5f, 0.5f);' in ROULETTE
      and 'parts.Rect.pivot = new Vector2(0.5f, 0.5f);' in ROULETTE
      and 'parts.Rect.anchoredPosition = Vector2.zero;' in ROULETTE,
      'la ruleta no quedo centrada')

check('new Vector2(0f, -36f)' not in ROULETTE,
      'quedo la posicion vieja pegada al borde de arriba')

print('     centrada con pivote al medio, sin numeros escritos a mano   OK')

# Los dados ya estaban centrados y casi a pantalla completa: no habia nada
# que mover ahi, y se comprueba para que nadie los "arregle" de mas.
ancho_dados = float(re.search(r'WindowWidth = ([0-9.]+)f', DICE).group(1))
print('     los dados ya median %.0f y ya estaban centrados' % ancho_dados)
check(ancho_dados >= ANCHO,
      'los dados quedaron mas angostos que la ruleta (%.0f contra %.0f)'
      % (ancho_dados, ANCHO))


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 2:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
