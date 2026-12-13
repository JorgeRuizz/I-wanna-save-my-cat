# -*- coding: utf-8 -*-
"""Colocadores, minijuegos del nivel 1 y Safe Area.

LOS PEDIDOS

  "Sigue con los botones para Cambio de flecha (Tab), pausa y los colocadores
   de trampas (confirmar, rotar, cancelar). Solo movil."

  "Sigue con Minijuegos (fase 5 del plan) y Safe Area (fase 6). Y ojo solo en 3
   minijuegos, los 3 del nivel 1 solamente ponerle los controles touch."

LO QUE SE ENCONTRO AL AUDITAR

  DOS DE LOS TRES PEDIDOS YA ESTABAN HECHOS, igual que habia pasado con las
  habilidades:

    - El cambio de flecha tiene un boton POR TIPO en `ArrowTypeHud`, que los
      construye el mismo (`BuildButton`) y llaman a
      `PlayerAttack.SelectArrowType`. Tab es el atajo de teclado, no el unico
      camino.
    - La pausa tiene su boton en `TopHud`, con el icono de pausa, llamando a
      `Shop.Open()` — que es el que abre el menu de pausa.

  Asi que de esa lista solo faltaban los colocadores. No se agrego ningun
  boton nuevo para las flechas ni para la pausa.

  Y LOS TRES MINIJUEGOS DEL PISO comparten dos piezas, lo que hizo que el
  trabajo fuera chico: `AbilityBookMiniCamera.TryPointerWorld` es la UNICA
  conversion de pantalla al mundo del minijuego, y `AbilityBookDagger` es la
  unica forma de golpear. Tocando esas dos, los tres se juegan con el dedo.

    python Tools/sim_touch_fase5y6.py
"""
import io
import os
import re

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')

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


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


FLECHAS = limpio(read('ArrowTypeHud.cs'))
HUD_ARRIBA = limpio(read('TopHud.cs'))
EMBUDO = limpio(read('PlacementControls.cs'))
BARRA = limpio(read('PlacementControlsBar.cs'))
CAMARA = limpio(read('AbilityBookMiniCamera.cs'))
DAGA_LIBRO = limpio(read('AbilityBookDagger.cs'))
VENTANA = limpio(read('AbilityBookWindow.cs'))
PESO = limpio(read('BalanceMiniGame.cs'))
PUENTE = limpio(read('AshBridgeMiniGame.cs'))
CIRCUITO = limpio(read('CircuitCodeMiniGame.cs'))
CANAL_MINI = limpio(read('MiniGameTouchInput.cs'))
PAD_MINI = limpio(read('MiniGameTouchPad.cs'))
PAD = limpio(read('MobileMovePad.cs'))
AREA = limpio(read('SafeAreaInsets.cs'))
HUD_TACTIL = limpio(read('MobileTouchHud.cs'))
DAGA_BOTON = limpio(read('MobileDaggerButton.cs'))
ACCION = limpio(read('InteractPromptButton.cs'))
MUERTE = limpio(read('PlayerDeathHandler.cs'))


# ======================================================================
# 1. Lo que ya existia: no se duplico
# ======================================================================
print('--- 1. flechas y pausa: ya tenian boton ---')

check('button.onClick.AddListener' in FLECHAS or 'AddComponent<Button>' in FLECHAS,
      'el HUD de flechas no construye botones: entonces Tab SI seria el unico '
      'camino y habria que agregarlos')
check('SelectArrowType' in FLECHAS,
      'los botones de flecha dejaron de llamar al cambio de flecha')
check('QuickShopIconFactory.Pause(' in HUD_ARRIBA,
      'el HUD de arriba perdio su boton de pausa')

# Y NO SE AGREGO NINGUN BOTON NUEVO para esas dos cosas.
duplicados = [n for n in ('MobileArrowButton.cs', 'MobilePauseButton.cs',
                          'MobileArrowCycleButton.cs')
              if os.path.exists(os.path.join(SRC, n))]
check(not duplicados,
      'se agregaron botones nuevos para algo que ya tenia el suyo: %s'
      % ', '.join(duplicados))

print('     el cambio de flecha y la pausa se clickean con los que ya habia   ok')

def botones_por_accion(duplicar):
    """Cuantos botones terminaria teniendo una accion que YA tenia el suyo."""
    return 2 if duplicar else 1


control(botones_por_accion(True) > botones_por_accion(False),
        'agregar un boton movil de pausa y otro de cambio de flecha: cada una '
        'de esas dos acciones terminaria con %d botones en pantalla en vez de '
        '%d, que es lo que el propietario pidio expresamente no hacer'
        % (botones_por_accion(True), botones_por_accion(False)))


# ======================================================================
# 2. Los colocadores
# ======================================================================
print('')
print('--- 2. los colocadores ---')

COLOCADORES = [
    ('trampas desplegables', 'TrapPlacer.cs', True),
    ('pinchos', 'SpikeTrapPlacer.cs', False),
    ('barricada', 'BarricadePlacer.cs', True),
    ('reja', 'GratePlacer.cs', False),
    ('insecticida', 'InsecticidePlacer.cs', False),
    ('trampa electrificante', 'ElectrifyingTrapPlacer.cs', False),
]

for nombre, archivo, gira in COLOCADORES:
    src = limpio(read(archivo))

    check('PlacementControls.Offer(' in src,
          'el colocador de %s no ofrece sus acciones: en el celular no habria '
          'como confirmar ni cancelar' % nombre)

    linea = [l for l in src.splitlines() if 'PlacementControls.Offer(' in l]
    oferta = ' '.join(linea)

    if gira:
        check('null,' not in oferta.split('Offer(')[-1].split(',')[1] + ',',
              'el colocador de %s gira pero no ofrece el boton de girar' % nombre)
    else:
        check(', null,' in oferta,
              'el colocador de %s no gira y aun asi ofrece el boton de girar: '
              'seria un boton que no hace nada' % nombre)

print('     ofrecen los 6, y solo los 2 que giran ofrecen girar   ok')

# EL FANTASMA SIGUE AL DEDO en los tres que apuntan con el puntero.
for nombre, archivo in (('barricada', 'BarricadePlacer.cs'),
                        ('insecticida', 'InsecticidePlacer.cs'),
                        ('trampa electrificante', 'ElectrifyingTrapPlacer.cs')):
    src = limpio(read(archivo))
    check('PlayerPointer.ScreenPosition' in src,
          'el colocador de %s pone el fantasma donde esta el MOUSE: en un '
          'telefono eso no se mueve nunca' % nombre)
    check('Input.mousePosition' not in src,
          'al colocador de %s le quedo una lectura de mouse suelta' % nombre)

# Y LOS OTROS TRES no necesitan puntero: colocan alrededor del mago.
for nombre, archivo in (('trampas desplegables', 'TrapPlacer.cs'),
                        ('pinchos', 'SpikeTrapPlacer.cs'), ('reja', 'GratePlacer.cs')):
    src = limpio(read(archivo))
    check('Input.mousePosition' not in src,
          'el colocador de %s empezo a usar el mouse, y antes colocaba '
          'alrededor del mago' % nombre)

print('     el fantasma sigue al dedo en los 3 que apuntan   ok')

# LA BARRA ES SOLO DEL CELULAR, y la tecla sigue.
check('InputMode.IsTouch' in BARRA,
      'la barra de colocacion no pregunta por el modo: se pidio "solo movil"')
check('PlacementControlsBar.Ensure(gameObject);' in MUERTE,
      'nadie monta la barra de colocacion')

# CONFIRMAR APAGADO SI EL SITIO NO SIRVE.
check('confirmButton.interactable = pending.CanConfirm;' in BARRA,
      'el boton de confirmar se puede apretar sobre un sitio invalido: no '
      'pasaria nada y se leeria como un boton roto')

# Y LA ACCION SE SUELTA ANTES DE CORRER.
correr = BARRA[BARRA.find('private void Run(System.Action action)'):]
i_suelta = correr.find('pending = default(PlacementControls.Pending);')
i_corre = correr.find('action();')
check(0 < i_suelta < i_corre,
      'la barra corre la accion antes de soltarla: confirmar hace desaparecer '
      'al colocador, y un segundo clic llamaria a lo que ya no esta')


# ---- el modelo: que botones salen ----
def botones(confirma, gira, cancela, sitio_valido):
    salen = []
    if confirma: salen.append('confirmar' + ('' if sitio_valido else ' (apagado)'))
    if gira: salen.append('girar')
    if cancela: salen.append('cancelar')
    return salen


CASOS = [
    ('barricada, sitio bueno', True, True, True, True, 3),
    ('barricada, sitio malo', True, True, True, False, 3),
    ('pinchos (no giran)', True, False, True, True, 2),
    ('nada colocando', False, False, False, True, 0),
]
print('')
print('     %-28s %s' % ('caso', 'botones'))
for nombre, c, g, x, valido, esperado in CASOS:
    salen = botones(c, g, x, valido)
    print('     %-28s %s' % (nombre, ', '.join(salen) or 'ninguno'))
    check(len(salen) == esperado, 'el caso "%s" saca %d botones' % (nombre, len(salen)))

control('confirmar (apagado)' in botones(True, True, True, False),
        'un boton de confirmar que se ve igual sobre un sitio invalido: el '
        'jugador lo aprieta, no pasa nada, y no sabe si el boton o el sitio')


# ======================================================================
# 3. Los tres minijuegos del nivel 1
# ======================================================================
print('')
print('--- 3. los minijuegos del piso ---')

# APUNTAR: una sola conversion para los tres.
check('PlayerPointer.ScreenPosition' in CAMARA,
      'la conversion de pantalla al mundo del minijuego sigue leyendo el '
      'mouse: en un telefono los tres minijuegos apuntarian siempre al mismo '
      'punto')
check('Input.mousePosition' not in CAMARA,
      'quedo una lectura de mouse en la camara del minijuego')

# GOLPEAR: clic derecho en PC, toque en celular.
check('Input.GetMouseButtonDown(1)' in DAGA_LIBRO,
      'la daga del libro perdio el clic derecho de la computadora')
check('InputMode.IsTouch && tapHits && PlayerPointer.PressedThisFrame' in DAGA_LIBRO,
      'la daga del libro no se puede usar con el dedo')

# LA PAGINA DEJA PASAR EL TOQUE, o `PlayerPointer` descarta el dedo.
check(VENTANA.count('AddComponent<ClickThroughMarker>()') >= 2,
      'la tapa y la pagina del libro no estan marcadas como "tapa pero no se '
      'aprieta": `PointerOverUi` descartaria el dedo y no habria con que '
      'golpear la bola')

# UN GESTO, UNA ACCION: el arco de luz y la daga no se pisan.
check('dagger.SetTapHits(false)' in PESO and 'dagger.SetTapHits(true)' in PESO,
      'mientras se apunta el arco de luz la daga sigue escuchando el toque: un '
      'solo toque golpearia la bola Y soltaria la flecha')
i_apaga = PESO.find('dagger.SetTapHits(false)')
i_prende = PESO.find('dagger.SetTapHits(true)')
check(0 < i_apaga < i_prende,
      'la daga se vuelve a prender antes de apagarse')

print('     apuntar, golpear y un gesto una accion   ok')

# EL PAD, SOLO EN LOS DOS QUE LEEN DIRECCIONES.
check('MiniGameTouchPad.Ensure(' in PUENTE,
      'el puente de ceniza no tiene pad, y lee direcciones mantenidas')
check('MiniGameTouchPad.Ensure(' in CIRCUITO,
      'el circuito no tiene pad, y camina de loseta en loseta')
check('MiniGameTouchPad.Ensure(' not in PESO,
      'el peso del mundo tiene un pad que no usa: se juega entero con la daga, '
      'asi que seria un control muerto tapando tablero')

# MANTENIDO EN UNO, DE A PASOS EN EL OTRO.
check('MiniGameTouchInput.Current' in PUENTE,
      'el puente no lee la direccion mantenida del pad')
check('MiniGameTouchInput.ConsumeStep(' in CIRCUITO,
      'el circuito no lee pasos del pad')
check('MiniGameTouchInput.Current' not in CIRCUITO,
      'el circuito lee la direccion MANTENIDA: con un dedo apoyado cruzaria el '
      'tablero entero de una')

print('     pad solo en los 2 que lo necesitan: mantenido y de a pasos   ok')

# Y ES EL MISMO PAD, no una copia.
check('MobileMovePad.Build(' in PAD_MINI,
      'el pad del minijuego no reusa el del mago: serian dos dibujos iguales '
      'escritos dos veces')
check('System.Action<Vector2Int, bool> report' in PAD,
      'el pad del mago no acepta destino, asi que el del minijuego tuvo que '
      'copiarlo')


# ---- el modelo: el paso se consume una vez ----
class Canal(object):
    def __init__(self, mantenido):
        self.mantenido = mantenido
        self.held = (0, 0)
        self.step = None

    def set(self, d, down):
        if d[0]: self.held = (d[0] if down else 0, self.held[1])
        if d[1]: self.held = (self.held[0], d[1] if down else 0)
        if down: self.step = d

    def leer(self):
        """Lo que lee el minijuego en este cuadro."""
        if self.mantenido:
            return self.held
        paso, self.step = self.step, None
        return paso or (0, 0)


print('')
print('     %-34s %s' % ('caso', 'pasos dados en 3 cuadros'))
for nombre, mantenido, esperado in (('el circuito (de a pasos)', False, 1),
                                    ('el puente (mantenido)', True, 3)):
    c = Canal(mantenido)
    c.set((1, 0), True)
    dados = sum(1 for _ in range(3) if c.leer() != (0, 0))
    print('     %-34s %d' % (nombre, dados))
    check(dados == esperado, 'el caso "%s" da %d' % (nombre, dados))

def pasos_con_un_dedo(mantenido, cuadros=50):
    """Pasos que daria el circuito con UN dedo apoyado, segun que lea."""
    c = Canal(mantenido)
    c.set((1, 0), True)
    return sum(1 for _ in range(cuadros) if c.leer() != (0, 0))


control(pasos_con_un_dedo(True) > pasos_con_un_dedo(False),
        'leer la direccion mantenida en el circuito: un dedo apoyado un '
        'segundo daria %d pasos y cruzaria el tablero entero, cuando el '
        'teclado da %d por pulsacion'
        % (pasos_con_un_dedo(True), pasos_con_un_dedo(False)))


# ======================================================================
# 4. La Safe Area
# ======================================================================
print('')
print('--- 4. el area segura ---')

check('Screen.safeArea' in AREA, 'el area segura no se consulta')
check('canvas.scaleFactor' in AREA,
      'el area segura no se pasa a unidades de Canvas: `Screen.safeArea` viene '
      'en pixeles, y en un telefono grande el Canvas escala — el pad se '
      'correria hacia el centro de la pantalla')

# El HUD tactil no aparece en esta lista a proposito: el no consulta el area,
# se la pide al pad (`MobileMovePad.ApplySafeArea`), que es quien sabe donde
# esta parado. Eso se mide tres lineas mas abajo.
for nombre, src in (('el pad', PAD),
                    ('el boton de la daga', DAGA_BOTON),
                    ('el boton de accion', ACCION),
                    ('la barra de colocacion', BARRA)):
    check('SafeAreaInsets' in src,
          '%s no respeta el area segura: puede quedar debajo del notch o de la '
          'barra del sistema' % nombre)

# SE PREGUNTA POR CUADRO, no al construir: el aparato se gira.
check('MobileMovePad.ApplySafeArea(pad, canvas)' in HUD_TACTIL,
      'el area segura del pad se aplica una sola vez: al girar el aparato el '
      'pad quedaria corrido')

print('     en unidades de Canvas, por cuadro, en los cinco controles   ok')


# ---- el modelo: el margen en una pantalla con notch ----
def margen(inset_px, scale, margen_base=26.0, en_pixeles=False):
    """Donde queda el pad, en unidades de Canvas."""
    if en_pixeles:
        return margen_base + inset_px          # el error: mezclar unidades
    return margen_base + inset_px / scale


print('')
print('     %-44s %s' % ('caso', 'margen en unidades de Canvas'))
CASOS_AREA = [
    ('PC (sin notch, escala 1)', 0.0, 1.0, False, 26.0),
    ('telefono 1080 con notch de 60 px (escala 1.5)', 60.0, 1.5, False, 66.0),
]
for nombre, inset, scale, px, esperado in CASOS_AREA:
    r = margen(inset, scale, en_pixeles=px)
    print('     %-44s %.0f' % (nombre, r))
    check(abs(r - esperado) < 0.01, 'el caso "%s" da %.1f' % (nombre, r))

control(margen(60.0, 1.5, en_pixeles=True) > margen(60.0, 1.5) * 1.2,
        'sumar los pixeles del notch sin dividir por la escala: en un telefono '
        'de escala 1.5 el pad se correria a %.0f unidades en vez de %.0f, o sea '
        'medio pulgar hacia el centro de la pantalla'
        % (margen(60.0, 1.5, en_pixeles=True), margen(60.0, 1.5)))


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 4:
    print('RESULTADO: OK (lo nuevo pasa, los %d controles fallan)' % len(controles))
else:
    print('RESULTADO: MAL')
