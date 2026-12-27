# -*- coding: utf-8 -*-
"""Comprueba el reparto de clics entre la barra del espejo y los fragmentos.

Ejecutar con python Tools/sim_hud_tapa_el_espejo.py. La barra está encima
del cristal. Solo los fondos de sus botones pueden capturar el puntero.
Se miden las intersecciones exactas con cada fragmento de la primera fila
en las rejillas de RollShape, tanto en PC como en formato táctil.
"""
from pathlib import Path
import re
import sys

SRC = Path(__file__).resolve().parents[1] / 'Assets' / 'Scripts'
fallos = []


def check(ok, mensaje):
    if not ok:
        fallos.append(mensaje)


def leer(nombre):
    return re.sub(r'//[^\n]*', '', (SRC / nombre).read_text(encoding='utf-8'))


def metodo(firma):
    inicio = HUD.index(firma)
    return ' '.join(HUD[inicio:HUD.index('\n    }', inicio)].split())


HUD = leer('MirrorRepairHud.cs')
CRISTAL = leer('MirrorShardBlockers.cs')
REJILLA = leer('MirrorShardGrid.cs')
CANVAS = leer('TopmostCanvas.cs')
PUNTERO = leer('PointerOverUi.cs')

# Comprobar cada tipo de gráfico por separado. Apagar los iconos no basta
# si el rectángulo del fondo sigue interceptando la primera fila del cristal.
panel = metodo('private void Build(')
boton = metodo('private Image BuildButton(')
lectura = metodo('private Text BuildReadout(')
check('background.raycastTarget = false;' in panel and
      'AbilityHudArt.StylePlate(background' in panel,
      'El fondo de la barra debe dejar pasar los clics.')
check('typeof(Button)' in boton and 'button.targetGraphic = background;' in boton and
      'button.onClick.AddListener(' in boton and 'background.raycastTarget = false' not in boton,
      'El área activa del botón debe ser su fondo completo.')
check('image.raycastTarget = false;' in boton and 'image.raycastTarget = false;' in lectura
      and 'label.raycastTarget = false;' in lectura and 'inset.raycastTarget = false;' in lectura,
      'Ni los iconos ni los contadores pueden capturar clics.')
check('TopmostCanvas.Order.RepairHud' in HUD,
      'La barra debe pertenecer al canvas de reparación.')
orden = dict((clave, int(valor)) for clave, valor in
             re.findall(r'public const int (\w+) = (\d+);', CANVAS))
check(orden['RepairHud'] > orden['Shards'], 'Los fragmentos tapan los botones.')
check('Button repararTodo = obj.AddComponent<Button>();' in CRISTAL and
      'repararTodo.onClick.AddListener(() => Pay(paraElClic));' in CRISTAL and
      'cell.Blocker.raycastTarget = pending;' in CRISTAL,
      'El fragmento pendiente debe poder repararse en toda su superficie.')
check('if (MirrorShardBlockers.BlocksCombatAt(screenPosition)) return true;' in PUNTERO and
      'return hit.GetComponent<ClickThroughMarker>() == null;' in PUNTERO and
      'obj.AddComponent<ClickThroughMarker>();' in CRISTAL,
      'Solo las piezas que aceptan reparación deben bloquear el disparo.')


def numero(nombre, codigo=HUD):
    return float(re.search(r'\b' + nombre + r'\s*=\s*([\d.]+)f?;', codigo).group(1))


ANCHO, ALTO = map(float, re.search(
    r'referenceResolution = new Vector2\(([\d.]+)f, ([\d.]+)f\)', CANVAS).groups())
LADO = numero('ButtonSize')
GAP = numero('ButtonGap')
MARGEN = numero('BarPadding')
TOPE = numero('BarTop')
ALTURA = numero('BarHeight')
LECTURA = numero('ReadoutWidth')
TACTIL = numero('TouchScale')
ACCIONES = {3: 'ToggleRepairMode', 2: 'TogglePause', 1: 'Quit', 0: 'ToggleRadioMute'}
slots = re.findall(r'BuildButton\(rect,\s*(\d+),([^;]+)\);', panel)
check(len(slots) == 4 and {int(i) for i, _ in slots} == set(ACCIONES),
      'Deben existir cuatro posiciones distintas para los cuatro botones.')
for i, args in slots:
    check(ACCIONES.get(int(i), '?') in args, 'Acción incorrecta en la posición ' + i)
layout = metodo('private void LayoutBar(')
check('-BarPadding - ButtonSize * 0.5f - slot * (ButtonSize + ButtonGap)' in boton and
      'new Vector2(ButtonSize, ButtonSize)' in boton,
      'La posición o el tamaño de los botones difiere del modelo.')
check('RepairSuspended ? 3 : 4' in layout and 'InputMode.IsTouch ? TouchScale : 1f' in layout and
      'BarPadding * 2f + buttonCount * ButtonSize + (buttonCount - 1) * ButtonGap' in layout and
      'if (RepairModeActive) width += 2f * (ReadoutWidth + ButtonGap);' in layout,
      'No coincide el ancho según el modo, la pausa o el dispositivo.')
check('buttonCount == 3 ? (ButtonSize + ButtonGap) * 0.5f * scale : 0f' in layout and
      'bar.anchoredPosition = new Vector2(center, -BarTop)' in layout,
      'Al pausar debe conservarse la posición del botón de reanudar.')


def geometria(ancho, escala, reparando, suspendido):
    """Coordenadas del canvas desde la esquina superior izquierda."""
    n = 3 if suspendido else 4
    datos = 2 * (LECTURA + GAP) if reparando else 0
    w = (2 * MARGEN + n * LADO + (n - 1) * GAP + datos) * escala
    centro = (LADO + GAP) * escala / 2 if suspendido else 0
    barra = ((ancho - w) / 2 + centro, TOPE, w, ALTURA * escala)
    lado = LADO * escala
    y = TOPE + (ALTURA * escala - lado) / 2
    botones = {}
    for i in range(n):
        x = barra[0] + w - (MARGEN + LADO + i * (LADO + GAP)) * escala
        botones[ACCIONES[i]] = (x, y, lado, lado)
    return barra, botones


def interseccion(a, b):
    dx = min(a[0] + a[2], b[0] + b[2]) - max(a[0], b[0])
    dy = min(a[1] + a[3], b[1] + b[3]) - max(a[1], b[1])
    return max(0, dx) * max(0, dy)


def contiene(r, x, y):
    return r[0] <= x < r[0] + r[2] and r[1] <= y < r[1] + r[3]


def recibe(barra, botones, x, y, modo, panel_bloquea=False, sin_botones=False, invertir=False):
    """Un clic en una zona libre repara o dispara según el modo."""
    if not invertir and not sin_botones:
        for nombre, rect in botones.items():
            if contiene(rect, x, y):
                return nombre
    if panel_bloquea and contiene(barra, x, y):
        return 'perdido'
    return 'reparar' if modo else 'disparar'


# Las tiradas de filas y columnas pertenecen a la misma dificultad.
rejillas = set()
for a, b, c, d in re.findall(
        r'columns = Random\.Range\((\d+), (\d+)\);\s*rows = Random\.Range\((\d+), (\d+)\);',
        REJILLA):
    rejillas.update((i, j) for i in range(int(a), int(b)) for j in range(int(c), int(d)))
check(len(rejillas) >= 2, 'No se leyeron las formas de RollShape.')

# El coste más alto añade un contador tras los diez pips. Ambos extremos
# de anchura deben seguir dentro de su propia celda al apartarse de la barra.
check('if (row == grid.Rows - 1)' in CRISTAL and
      'MirrorRepairHud.BadgeDrop(centerX, badge.sizeDelta.x,' in CRISTAL and
      'badge.anchoredPosition = new Vector2(badge.anchoredPosition.x, -drop)' in CRISTAL,
      'La fila superior debe mover el precio, sin desplazar el área de clic.')
alto_precio = numero('BadgeHeight', CRISTAL)
max_pips = numero('MaxPips', CRISTAL)
base = 2 * numero('BadgePadding', CRISTAL) + numero('CoinSize', CRISTAL) + 4
pip, hueco = numero('PipSize', CRISTAL), numero('PipGap', CRISTAL)
extra = numero('CountWidth', CRISTAL) + numero('CountGap', CRISTAL)
anchos_precio = (base + pip, base + max_pips * pip + (max_pips - 1) * hueco + extra)
separacion = float(re.search(r'belowBar = [^;]+ \+ ([\d.]+)f;', HUD)[1])


def comprobar_precio(barra, celda, ancho):
    x = celda[0] + (celda[2] - ancho) / 2
    y = (celda[3] - alto_precio) / 2
    solapa = x + ancho > barra[0] and x < barra[0] + barra[2]
    bajar = min(max(0, barra[1] + barra[3] + separacion - y), max(0, y - 1)) if solapa else 0
    antes = (x, y, ancho, alto_precio)
    despues = (x, y + bajar, ancho, alto_precio)
    check(interseccion(despues, barra) == 0 and
          abs(interseccion(despues, celda) - ancho * alto_precio) < 1e-6,
          'El precio queda oculto por la barra o fuera de su celda.')
    return interseccion(antes, barra) > 0


for dispositivo, aspecto, escala in [('PC', ANCHO / ALTO, 1), ('táctil', 844 / 390, TACTIL)]:
    # CanvasScaler usa la media geométrica con matchWidthOrHeight a 0.5.
    ancho = (ANCHO * ALTO * aspecto) ** 0.5
    alto = ancho / aspecto
    for modo in (False, True):
        for pausa in (False, True):
            barra, botones = geometria(ancho, escala, modo, pausa)
            check(barra[0] >= 0 and barra[1] >= 0 and barra[1] + barra[3] <= alto,
                  'La barra sale de pantalla en ' + dispositivo)
            for accion, rect in botones.items():
                x, y = rect[0] + rect[2] / 2, rect[1] + rect[3] / 2
                check(abs(interseccion(rect, barra) - rect[2] * rect[3]) < 1e-6 and
                      all(interseccion(rect, otro) == 0 for otro in botones.values() if otro is not rect),
                      accion + ' solapa otro botón o se sale de la barra.')
                check(recibe(barra, botones, x, y, modo) == accion, 'Clic perdido en ' + accion)
                # Controles negativos de la interacción de los botones.
                for fallo in ({'sin_botones': True}, {'invertir': True}):
                    check(recibe(barra, botones, x, y, modo, **fallo) != accion,
                          'No se detectó un botón desactivado o tapado por el cristal.')
            if pausa:
                # El dedo que hizo pausa debe poder reanudar en el mismo punto.
                for accion, rect in botones.items():
                    check(all(abs(a - b) < 1e-6 for a, b in zip(rect, sin_pausa[accion])),
                          accion + ' se desplaza al entrar en pausa.')
                continue
            sin_pausa = botones
            # En combate el panel se contrae. El margen izquierdo sigue
            # dejando disparar. En reparación se prueba encima del contador.
            x = barra[0] + (MARGEN + LECTURA / 2 if modo else MARGEN / 2) * escala
            y = barra[1] + barra[3] / 2
            check(recibe(barra, botones, x, y, modo) == ('reparar' if modo else 'disparar'),
                  'El margen del panel o los contadores impiden interactuar con el fondo.')
            check(recibe(barra, botones, x, y, modo, panel_bloquea=True) == 'perdido',
                  'No se detectó el control negativo de fondo opaco al clic.')

    barra, botones = geometria(ancho, escala, True, False)
    peor_ocupacion = perdida_antes = 0
    tapados_antes = 0
    for columnas, filas in rejillas:
        for col in range(columnas):
            celda = (col * ancho / columnas, 0, ancho / columnas, alto / filas)
            for medida in anchos_precio:
                tapados_antes += comprobar_precio(barra, celda, medida)
            area = celda[2] * celda[3]
            menu = sum(interseccion(celda, b) for b in botones.values())
            peor_ocupacion = max(peor_ocupacion, menu / area)
            perdida_antes = max(perdida_antes, (interseccion(celda, barra) - menu) / area)
    check(tapados_antes > 0, 'No se detectó el control de precio sin desplazar.')
    check(perdida_antes > 0, 'No se detectó la zona bloqueada por el panel anterior.')
    check(peor_ocupacion <= 0.25, 'Los botones cubren más de un cuarto de una pieza.')
    print('%s, %d rejillas, máximo ocupado por botones %.1f%%, zona muerta anterior %.1f%%'
          % (dispositivo, len(rejillas), 100 * peor_ocupacion, 100 * perdida_antes))

for fallo in fallos:
    print('  FALLA:', fallo)
if fallos:
    sys.exit(1)
print('RESULTADO: OK (clics, lecturas, controles de pausa y cristal)')
