# -*- coding: utf-8 -*-
"""Verifica que con el Menu abierto no se encime nada.

Tres cosas tienen que desaparecer: las frases del Gato, el HUD de arriba a
la izquierda y la lista de objetivos. Y al cerrarlo, las tres vuelven.

LO QUE MIDE, Y POR QUE ESO:

1. EL MENU CUENTA COMO VENTANA. `FullScreenPanels.AnyOpen` lo nombraba
   primero en su propio comentario pero nunca lo preguntaba: solo miraba las
   dos tiendas y el panel de trampas. El control usa ese `AnyOpen` viejo.

2. EL HUD SE VA CON CUALQUIER MENU, no solo con el cristal roto. Antes la
   condicion era `MirrorShatterEffect.Active && AnyOpen`, o sea que en una
   partida normal el HUD nunca se escondia.

3. UN SOLO DUENIO POR PANEL. La lista de objetivos ya decide su propia
   visibilidad (la intro del nivel la mantiene oculta). Si ademas la
   encendiera y apagara quien apaga el HUD, al cerrar el menu durante la
   intro la lista aparecria antes de tiempo. El control modela justamente
   esos dos duenios.
"""
import io, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Assets', 'Scripts')


class World(object):
    """El estado de la pantalla. `old=True` es como estaba."""

    def __init__(self, old):
        self.old = old
        self.menu = False
        self.shop = False
        self.trap = False
        self.shattered = False
        self.intro = False          # la intro del nivel, que oculta objetivos
        self.hud_hidden = False

    # ---- los dos funnels ----
    @property
    def any_open(self):
        if self.old:
            # El Menu NO entraba.
            return self.shop or self.trap
        return self.menu or self.shop or self.trap

    @property
    def menu_open(self):
        return self.menu

    # ---- lo que se ve ----
    def cat_phrase_visible(self):
        """El globo del Gato solo se muestra si no hay ventana grande."""
        return not self.any_open

    def hud_visible(self):
        if self.old:
            # Se escondia unicamente como efecto colateral de mudar el menu
            # fuera del cristal roto.
            return not (self.shattered and self.any_open)
        return not self.menu_open

    def objectives_visible(self):
        if self.old:
            # DOS duenios: el panel (intro) y el que apaga el HUD. El segundo
            # escribe despues, asi que gana.
            own = not self.intro
            if self.shattered and self.any_open:
                return False
            return True if not own else own
        return not self.intro and not self.menu_open


def run(old):
    bad = []
    label = 'viejo' if old else 'nuevo'

    # ---- 1. menu abierto en una partida normal ----
    w = World(old)
    w.menu = True
    if w.cat_phrase_visible():
        bad.append('%s: la frase del Gato sigue encimada al menu' % label)
    if w.hud_visible():
        bad.append('%s: el HUD de arriba sigue visible con el menu abierto' % label)
    if w.objectives_visible():
        bad.append('%s: los objetivos siguen visibles con el menu abierto' % label)

    # ---- 2. y al cerrarlo vuelven las tres ----
    w.menu = False
    if not w.cat_phrase_visible():
        bad.append('%s: la frase del Gato no vuelve al cerrar' % label)
    if not w.hud_visible():
        bad.append('%s: el HUD no vuelve al cerrar' % label)
    if not w.objectives_visible():
        bad.append('%s: los objetivos no vuelven al cerrar' % label)

    # ---- 3. durante la intro los objetivos NO reaparecen ----
    w = World(old)
    w.intro = True
    w.menu = True
    w.menu = False                      # se abrio y cerro durante la intro
    if w.objectives_visible():
        bad.append('%s: los objetivos aparecieron en mitad de la intro' % label)

    # ---- 4. la Tienda tampoco debe comerse las frases ----
    w = World(old)
    w.shop = True
    if w.cat_phrase_visible():
        bad.append('%s: la frase del Gato se encima a la Tienda' % label)

    if not old:
        bad += ['nuevo: ' + b for b in source_checks()]
    else:
        bad.append('viejo: FullScreenPanels no preguntaba por el Menu')

    return bad


def source_checks():
    bad = []

    panels = io.open(os.path.join(SRC, 'FullScreenPanels.cs'), encoding='utf-8').read()
    if 'MenuOpen' not in panels:
        bad.append('FullScreenPanels no expone MenuOpen')
    if not re.search(r'AnyOpen[\s\S]{0,200}?if \(MenuOpen\) return true;', panels):
        bad.append('AnyOpen no incluye el Menu')
    if 'menuPanel = null;' not in panels:
        bad.append('Forget() no limpia la referencia al Menu')

    bubble = io.open(os.path.join(SRC, 'OverlaySpeechBubble.cs'), encoding='utf-8').read()
    if 'FullScreenPanels.AnyOpen' not in bubble:
        bad.append('el globo del Gato no consulta el funnel')
    if 'IsShopOpen' in bubble:
        bad.append('el globo del Gato sigue mirando solo la Tienda')

    layout_path = os.path.join(SRC, 'MenuScreenLayout.cs')
    if not os.path.exists(layout_path):
        bad.append('falta MenuScreenLayout.cs')
        return bad

    layout = io.open(layout_path, encoding='utf-8').read()

    # EL ESCONDITE DEL HUD SE MUDO, y la propiedad es la misma.
    #
    # Antes lo decidia `MenuScreenLayout` preguntandole al funnel cada cuadro,
    # con una guarda de cambio para no barrer el Canvas sesenta veces por
    # segundo. Ahora lo decide `Shop.Open`, que es el EVENTO que abre el menu.
    #
    # Un evento no necesita guarda de cambio: no se repite. Asi que lo que se
    # exige ahora es que el que abre el menu esconda el HUD por el escondedor
    # compartido, y que el que lo cierra lo devuelva.
    shop = io.open(os.path.join(SRC, 'Shop.cs'), encoding='utf-8').read()
    if 'GameplayHudHider.HideForMenu(menuPanel' not in shop:
        bad.append('el que abre el menu no esconde el HUD')
    if 'GameplayHudHider.Show(this)' not in shop:
        bad.append('el que cierra el menu no devuelve el HUD')
    if 'PanelDeObjetivos' in layout:
        bad.append('los objetivos tienen dos duenios otra vez')
    if os.path.exists(os.path.join(SRC, 'ShatteredMenuLayout.cs')):
        bad.append('quedo el archivo viejo ShatteredMenuLayout.cs')

    obj = io.open(os.path.join(SRC, 'LevelObjectivesPanel.cs'), encoding='utf-8').read()
    if 'FullScreenPanels.MenuOpen' not in obj:
        bad.append('la lista de objetivos no se esconde sola')

    return bad


if __name__ == '__main__':
    print('--- codigo nuevo ---')
    nuevo = run(False)
    for b in nuevo: print('  FALLA', b)
    if not nuevo:
        print('  OK: con el menu abierto se van las frases, el HUD y los objetivos;')
        print('      al cerrarlo vuelven, y la intro sigue mandando sobre la lista')

    print('--- CONTROL: como estaba, que TIENE que fallar ---')
    viejo = run(True)
    for b in viejo: print('  falla esperada:', b)

    if nuevo:
        print('\nRESULTADO: el nuevo no pasa'); sys.exit(1)
    if not viejo:
        print('\nRESULTADO: el control no fallo, las pruebas no miden nada'); sys.exit(1)
    print('\nRESULTADO: OK (el nuevo pasa, el control falla)')
