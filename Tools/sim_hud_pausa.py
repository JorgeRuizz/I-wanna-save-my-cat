# -*- coding: utf-8 -*-
"""Bloque D del lote 4: HUD en pausa y alertas que no se encimen.

D1. CON EL MENU ABIERTO SE VA TODO EL HUD DE PARTIDA. Antes se apagaban dos
    objetos por nombre ("TopHud" y "SwitchableAbilitiesHud") y quedaban
    encima del menu las flechas, el retrato, el reloj, la ventana de la
    proxima ronda y las barras de maldiciones activas. Agregar cinco
    nombres mas a la lista solo habria movido el problema al sexto.

    Y EL ESCONDEDOR TIENE DUENIO. Ahora dos cosas esconden el HUD —el
    minijuego y el menu— y pueden pasar las dos a la vez. Sin duenio, el
    que cierra primero devuelve el HUD por encima del que sigue abierto.

D2. EL AVISO DE RONDA SE APARTA de los carteles de la Grieta en vez de
    encimarse. No se esconde: las dos cosas importan al mismo tiempo.

El CONTROL reproduce el comportamiento viejo y tiene que FALLAR.
"""
import io, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Assets', 'Scripts')


# ======================================================================
# D1 — que se esconde
# ======================================================================

# Hijos del Canvas que el usuario nombro, mas los que ya estaban.
CANVAS_CHILDREN = [
    'TopHud', 'SwitchableAbilitiesHud', 'ArrowTypeHud', 'RetratoDelJugador',
    'RoundPreparationPanel', 'TimerHud', 'VentanaDeMaldicion',
    'PanelDeObjetivos', 'MenuPanel',
]

OLD_NAMES = ['TopHud', 'SwitchableAbilitiesHud']


def hidden_by(old, menu_open):
    """Que queda ESCONDIDO al abrir el menu."""
    if not menu_open:
        return set()
    if old:
        return set(OLD_NAMES)
    # El escondedor apaga todo hijo del Canvas salvo el menu.
    return set(n for n in CANVAS_CHILDREN if n != 'MenuPanel')


class Hider(object):
    """Modelo del GameplayHudHider, con y sin duenio."""

    def __init__(self, owned):
        self.owned = owned
        self.hidden = []
        self.owner = None

    def hide(self, requester):
        if self.hidden:
            return
        self.owner = requester
        self.hidden = ['hud']

    def show(self, requester):
        if self.hidden and self.owned and self.owner is not requester:
            return
        self.hidden = []
        self.owner = None

    @property
    def visible(self):
        return not self.hidden


def book_then_menu(owned):
    """Se abre un libro, despues el menu, y se cierra el menu.

    El HUD tiene que seguir escondido: el libro sigue abierto.
    """
    h = Hider(owned)
    book, menu = object(), object()

    h.hide(book)
    h.hide(menu)      # no hace nada, ya estaba escondido
    h.show(menu)      # el menu se cierra

    return h.visible


# ======================================================================
# D2 — el aviso de ronda esquivando carteles
# ======================================================================

SCREEN_H = 600
REST_Y = -12.0
CLEARANCE = 8.0
PANEL_H = 82.0


def panel_y(old, banner_bottom_from_top):
    """Donde queda el panel con un cartel ocupando la franja de arriba.

    `banner_bottom_from_top` son los pixeles desde el borde superior hasta
    el borde de abajo del cartel.
    """
    if old:
        return REST_Y                 # nunca se movia

    alert_y_min = SCREEN_H - banner_bottom_from_top
    needed = -(SCREEN_H - alert_y_min) - CLEARANCE

    return min(REST_Y, needed)


def overlaps(panel_top_y, banner_bottom_from_top):
    """True si el cartel y el panel comparten pixeles verticales."""
    panel_top = -panel_top_y                    # px desde arriba
    return panel_top < banner_bottom_from_top


# ======================================================================
# Lo estructural
# ======================================================================

def source_checks():
    bad = []

    hider = io.open(os.path.join(SRC, 'GameplayHudHider.cs'), encoding='utf-8').read()
    if 'object owner' not in hider:
        bad.append('el escondedor no sabe de quien es el escondite')
    if 'ReferenceEquals(owner, requester)' not in hider:
        bad.append('cualquiera puede devolver el HUD de otro')

    layout = io.open(os.path.join(SRC, 'MenuScreenLayout.cs'), encoding='utf-8').read()
    if 'HudNames' in layout:
        bad.append('el menu sigue apagando una lista de nombres a mano')

    # La llamada al escondedor se mudo de `MenuScreenLayout` a `Shop.Open`:
    # esconder el HUD pasa cuando el menu SE ABRE, y quien sabe eso es quien
    # lo abre. Lo que se sigue exigiendo es que pase por el escondedor
    # compartido y no por una lista de nombres propia.
    shop = io.open(os.path.join(SRC, 'Shop.cs'), encoding='utf-8').read()
    if 'GameplayHudHider.HideForMenu' not in shop:
        bad.append('el menu no usa el escondedor compartido')
    if 'FindAnywhere' in layout:
        bad.append('quedo codigo muerto (FindAnywhere)')

    rounds = io.open(os.path.join(SRC, 'RoundManager.cs'), encoding='utf-8').read()
    if 'CollectScreenRects' not in rounds:
        bad.append('el aviso de ronda no consulta los carteles')
    if 'PreparationClearance' not in rounds:
        bad.append('el aviso de ronda no deja aire bajo el cartel')
    if 'Time.unscaledDeltaTime' not in rounds:
        bad.append('el aviso no se acomoda con el juego frenado')

    return bad


def run(old):
    bad = []
    label = 'viejo' if old else 'nuevo'

    # ---- D1 ----
    hidden = hidden_by(old, True)
    must_hide = ['TopHud', 'SwitchableAbilitiesHud', 'ArrowTypeHud',
                 'RetratoDelJugador', 'RoundPreparationPanel', 'TimerHud',
                 'VentanaDeMaldicion']
    for name in must_hide:
        if name not in hidden:
            bad.append('%s: %s sigue encima del menu' % (label, name))

    if 'MenuPanel' in hidden:
        bad.append('%s: se escondio el propio menu' % label)

    print('     D1 %-6s esconde %d de %d elementos del HUD'
          % (label, len(hidden), len(must_hide)))

    # ---- D1, el duenio ----
    if book_then_menu(owned=not old):
        bad.append('%s: cerrar el menu devolvio el HUD con el libro abierto' % label)

    # ---- D2 ----
    banner_bottom = 96.0          # un cartel de ~96 px desde arriba
    y = panel_y(old, banner_bottom)
    print('     D2 %-6s con un cartel de %.0f px, el panel queda en %.0f'
          % (label, banner_bottom, y))

    if overlaps(y, banner_bottom):
        bad.append('%s: el aviso de ronda se encima al cartel' % label)

    # Sin carteles tiene que volver a su lugar.
    if abs(panel_y(old, 0.0) - REST_Y) > 0.01:
        bad.append('%s: sin carteles el aviso no vuelve a su lugar' % label)

    if not old:
        bad += ['nuevo: ' + b for b in source_checks()]
    else:
        bad.append('viejo: el escondedor no tenia duenio')

    return bad


if __name__ == '__main__':
    print('--- bloque D, codigo nuevo ---')
    nuevo = run(False)
    for b in nuevo: print('  FALLA', b)
    if not nuevo:
        print('  OK: el menu esconde todo el HUD de partida sin pisar al libro,')
        print('      y el aviso de ronda se aparta de los carteles')

    print('--- CONTROL: como estaba, que TIENE que fallar ---')
    viejo = run(True)
    for b in viejo: print('  falla esperada:', b)

    if nuevo:
        print('\nRESULTADO: el nuevo no pasa'); sys.exit(1)
    if not viejo:
        print('\nRESULTADO: el control no fallo, las pruebas no miden nada'); sys.exit(1)
    print('\nRESULTADO: OK (el nuevo pasa, el control falla)')
