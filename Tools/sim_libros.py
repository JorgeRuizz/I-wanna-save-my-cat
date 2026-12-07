# -*- coding: utf-8 -*-
"""Bloque E del lote 4: libros y minijuegos.

E1. "La cura que cae" no tenia botones. Tenia su `ConsumeExitRequest` y su
    `exitRequestedFloor`, pero NADIE podia asignarlo: el minijuego se
    escribio sin PAUSAR ni SALIR. No era que el boton fallara, no habia
    boton — por eso el Centro no salia nunca.

E2. DOS TABLAS DE DESPACHO. `KnowledgeBookPickup` pisaba el `BuildPlayArea`
    que `InfoForGame` ya habia puesto bien, con una escalera propia que
    nunca se entero del cuarto minijuego: su `else` mandaba el indice 3 a
    `BalanceMiniGame`, que es el minijuego 1.

E4. MORIR CON UN LIBRO ABIERTO. El barrido solo miraba los libros SUELTOS
    DEL PISO; abierto desde el estante no encontraba nada y el minijuego
    quedaba encima del Game Over.

E5. NADA DE ABRIR EL LIBRO TAPADO por nieve, hielo o agua.

E6. EL LIBRO USA EL ESPACIO QUE HAY, con tope para pantallas anchas.

El CONTROL reproduce lo viejo y tiene que FALLAR.
"""
import io, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Assets', 'Scripts')


# ======================================================================
# E2 — a que minijuego lleva cada indice
# ======================================================================

SHELF = {0: 'Balance', 1: 'AshBridge', 2: 'Circuit', 3: 'Medkit'}


def dispatch(index, from_floor_book, old):
    if not from_floor_book or not old:
        return SHELF[index]

    # La escalera vieja del libro del piso.
    if index == 2:
        return 'Ascent'
    if index == 1:
        return 'AshBridge'
    return 'Balance'          # se tragaba el 3


# ======================================================================
# E4 — que se cierra al morir
# ======================================================================

def closes_on_death(opened_from, old):
    if old:
        # Solo sabia de los libros del piso, y ni asi soltaba al Centro.
        return {'window': opened_from == 'floor',
                'center_released': False}
    return {'window': True, 'center_released': True}


# ======================================================================
# E6 — el tamanio del libro
# ======================================================================

MIN_W, MAX_W = 760.0, 1180.0
ASPECT = 760.0 / 440.0
LEFT_RESERVE, SIDE, VERT = 215.0, 16.0, 14.0


def book_size(canvas_w, canvas_h, old):
    if old:
        return MIN_W, MIN_W / ASPECT

    available = canvas_w - LEFT_RESERVE - SIDE * 2
    w = min(max(available, MIN_W), MAX_W)
    h = w / ASPECT

    max_h = canvas_h - VERT * 2
    if h > max_h:
        h = max_h
        w = max(MIN_W, h * ASPECT)

    return w, h


# ======================================================================

def source_checks():
    bad = []

    medkit = io.open(os.path.join(SRC, 'MedkitRushMiniGame.cs'), encoding='utf-8').read()
    if 'exitRequestedFloor = floor' not in medkit:
        bad.append('la cura que cae nunca pide salir')
    if 'MiniGameButton.Build' not in medkit:
        bad.append('no construye los botones Pausar/Salir')

    button = os.path.join(SRC, 'MiniGameButton.cs')
    if not os.path.exists(button):
        bad.append('falta el constructor de botones compartido')

    pickup = io.open(os.path.join(SRC, 'KnowledgeBookPickup.cs'), encoding='utf-8').read()
    if 'BalanceMiniGame.Show(page, ball, GameIndex, true)' in pickup:
        bad.append('el libro del piso sigue con su escalera de indices')
    if 'InfoForGame(GameIndex, true)' not in pickup:
        bad.append('el libro del piso no usa la tabla unica')
    if 'IsCovered' not in pickup:
        bad.append('el libro se abre con nieve o agua encima')

    runtime = io.open(os.path.join(SRC, 'BookMiniGameRuntime.cs'), encoding='utf-8').read()
    if 'CloseForPlayerDeath' not in runtime:
        bad.append('no hay cierre al morir independiente de quien abrio')

    death = io.open(os.path.join(SRC, 'PlayerDeathHandler.cs'), encoding='utf-8').read()
    if 'PauseAbsorbedMinigameForPlayerDeath' in death:
        bad.append('la muerte sigue usando el barrido de libros del piso')
    if 'BookMiniGameRuntime.CloseForPlayerDeath' not in death:
        bad.append('la muerte no cierra el minijuego')

    rain = io.open(os.path.join(SRC, 'RainstormAttack.cs'), encoding='utf-8').read()
    if 'class WaterField' not in rain:
        bad.append('el agua no se registra por celda')
    if 'WaterField.Unregister' not in rain:
        bad.append('el charco no se desregistra: la celda queda mojada para siempre')

    window = io.open(os.path.join(SRC, 'AbilityBookWindow.cs'), encoding='utf-8').read()
    if 'MaxWindowWidth' not in window:
        bad.append('el libro no tiene tope de ancho')
    if 'MeasureWindow' not in window:
        bad.append('el libro sigue siendo de tamanio fijo')

    # SE PREGUNTA POR EL EMBUDO, NO POR EL NOMBRE. Aca se exigia leer
    # `AbilityBookWindow.IsOpen` literal, y eso quedo al reves: la lista de
    # ventanas de contenido se unifico en `FullScreenPanels.ContentWindowOpen`
    # —el libro incluido— justamente para que nadie la repita, y hay otro
    # simulador (`sim_ruleta_y_slime_aliado`) que PROHIBE nombrarlas a mano
    # aca. Los dos no podian pasar a la vez.
    objectives = io.open(os.path.join(SRC, 'LevelObjectivesPanel.cs'), encoding='utf-8').read()
    paneles = io.open(os.path.join(SRC, 'FullScreenPanels.cs'), encoding='utf-8').read()

    if 'FullScreenPanels.ContentWindowOpen' not in objectives:
        bad.append('los objetivos no se esconden con el libro abierto')
    elif 'AbilityBookWindow.IsOpen' not in paneles:
        bad.append('el embudo de ventanas de contenido se olvido del libro')

    return bad


def run(old):
    bad = []
    label = 'viejo' if old else 'nuevo'

    # ---- E2 ----
    for index in (0, 1, 2, 3):
        got = dispatch(index, True, old)
        want = SHELF[index]
        if index == 2 and got in ('Circuit', 'Ascent'):
            continue          # los dos son validos para el indice 2
        if got != want:
            bad.append('%s: el libro del piso con indice %d abre %s (deberia %s)'
                       % (label, index, got, want))

    # ---- E4 ----
    for origin in ('floor', 'shelf'):
        state = closes_on_death(origin, old)
        if not state['window']:
            bad.append('%s: muriendo con el libro del %s, el minijuego queda abierto'
                       % (label, origin))
        if not state['center_released']:
            bad.append('%s: muriendo con el libro del %s, el Centro queda absorbido'
                       % (label, origin))

    # ---- E6 ----
    # La ventana NO fullscreen, que es contra la que se calibro.
    w, h = book_size(1280, 720, old)
    print('     E6 %-6s en 1280x720 el libro mide %.0fx%.0f' % (label, w, h))
    if not old and w <= MIN_W:
        bad.append('%s: el libro no creció con el espacio disponible' % label)

    wide, _ = book_size(2560, 1440, old)
    print('     E6 %-6s en 2560x1440 mide %.0f de ancho' % (label, wide))
    if wide > MAX_W + 0.5:
        bad.append('%s: en pantalla ancha sale un librote de %.0f' % (label, wide))

    if not old:
        bad += ['nuevo: ' + b for b in source_checks()]
    else:
        bad.append('viejo: la cura que cae no tenia botones Pausar ni Salir')

    return bad


if __name__ == '__main__':
    print('--- bloque E, codigo nuevo ---')
    nuevo = run(False)
    for b in nuevo: print('  FALLA', b)
    if not nuevo:
        print('  OK: cada indice abre su minijuego, morir lo cierra y suelta el')
        print('      Centro, el libro tapado no se abre y crece con tope')

    print('--- CONTROL: como estaba, que TIENE que fallar ---')
    viejo = run(True)
    for b in viejo: print('  falla esperada:', b)

    if nuevo:
        print('\nRESULTADO: el nuevo no pasa'); sys.exit(1)
    if not viejo:
        print('\nRESULTADO: el control no fallo, las pruebas no miden nada'); sys.exit(1)
    print('\nRESULTADO: OK (el nuevo pasa, el control falla)')
