# -*- coding: utf-8 -*-
"""Los controles tactiles: el pad, el arco con toque global y la daga.

EL PEDIDO

  "Que botones se ocuparan aniadir al gui para que player pueda moverse y
   disparar arco: esto se hara con touch global en el mapa, sino choca con otro
   hud item y player mantiene el dedo empieza la carga del arco, cuando player
   suelte el dedo se dispara a la direccion apuntada.

   Y la daga sera un boton siempre persiguiendo al player con icono de daga que
   al presionarlo lanza dagazo apuntando hacia el enemigo mas cercano al
   player."

LO QUE SE REUSO EN VEZ DE ESCRIBIR

  EL ARCO no necesito nada nuevo: sus cuatro seniales (donde apunta, cuando
  baja, cuando sube, y si eso empezo sobre un boton) ya existian leyendo el
  mouse. Lo unico que se escribio es `PlayerPointer`, que decide de QUE dedo
  salen.

  EL PAD es `BookEscortPad` mas grande: mismos eventos, mismo dibujo, y un
  canal por eje igual que `BookEscortInput`.

  EL BOTON DE LA DAGA es el patron de `EnergyCenterShopButton` /
  `RabbitHealButton` (seguir algo del mundo con `WorldToScreenPoint`), y su
  punteria es `FindNearestGoblinInRange`, la misma de la Daga Automatica.

EL BLOQUEADOR QUE SE ARREGLO

  `PointerOverUi` preguntaba con `Input.mousePosition` y con
  `IsPointerOverGameObject()` sin argumento: las dos contestan por un puntero
  que no es el que pregunta. Con el pulgar apoyado en el pad, el dedo que
  queria disparar se quedaba sin disparar.

    python Tools/sim_touch_controles.py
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


PUNTERO = limpio(read('PlayerPointer.cs'))
SOBRE_UI = limpio(read('PointerOverUi.cs'))
ARCO = limpio(read('PlayerAttack.cs'))
DAGA = limpio(read('PlayerMelee.cs'))
PAD = limpio(read('MobileMovePad.cs'))
CANAL = limpio(read('MobileMoveInput.cs'))
HUD = limpio(read('MobileTouchHud.cs'))
BOTON = limpio(read('MobileDaggerButton.cs'))
JUGADOR = limpio(read('PlayerController.cs'))
MODO = limpio(read('InputMode.cs'))


# ======================================================================
# 1. El arco: toque global, sin boton
# ======================================================================
print('--- 1. el arco ---')

# NINGUNA LECTURA DE MOUSE QUEDO SUELTA en el arco: todas pasan por el puntero.
for aguja, para_que in (('Input.GetMouseButton', 'los flancos de apretar y soltar'),
                        ('Input.mousePosition', 'la posicion a la que apunta')):
    check(aguja not in ARCO,
          'el arco sigue leyendo el mouse directo para %s: en el celular eso '
          'es el PRIMER toque, que con el pad apoyado es el pulgar izquierdo'
          % para_que)

for aguja in ('PlayerPointer.PressedThisFrame', 'PlayerPointer.ReleasedThisFrame',
              'PlayerPointer.ScreenPosition', 'PlayerPointer.StartedOnUi'):
    check(aguja in ARCO, 'el arco no usa %s' % aguja)

print('     las cuatro seniales del arco salen del puntero   ok')

# Y LA MECANICA NO CAMBIO: sigue cargando mientras esta apoyado y disparando al
# soltar. Si esas dos lineas se fueran, el arco seria otro.
check('isHoldingAimClick = !clickStartedOnUI;' in ARCO,
      'el arco dejo de cargar mientras el dedo esta apoyado')
check('if (PlayerPointer.ReleasedThisFrame) isHoldingAimClick = false;' in ARCO,
      'el arco dejo de soltar la carga al levantar el dedo')


# ---- el modelo: dos dedos a la vez ----
class Pantalla(object):
    """Lo justo de `PlayerPointer` para seguir que dedo apunta."""

    def __init__(self, por_dedo=True):
        self.por_dedo = por_dedo
        self.dedo = None
        self.empezo_en_ui = False
        self.apunta_a = None
        self.disparos = 0

    def baja(self, dedo, pos, sobre_ui):
        if self.dedo is not None:
            return                     # ya hay un dedo elegido: no se lo roban

        if self.por_dedo:
            # Se pregunta por ESE dedo. Un dedo sobre un boton no se adopta.
            if sobre_ui:
                return
        else:
            # Como estaba: la pregunta la contesta el toque PRIMARIO, que es el
            # primero que haya bajado — no necesariamente este.
            if self.primario_sobre_ui:
                return

        self.dedo = dedo
        self.apunta_a = pos
        self.empezo_en_ui = False

    def mueve(self, dedo, pos):
        if dedo == self.dedo:
            self.apunta_a = pos

    def sube(self, dedo):
        if dedo != self.dedo:
            return

        if not self.empezo_en_ui:
            self.disparos += 1

        self.dedo = None
        self.apunta_a = None


def pelea(por_dedo):
    """El pulgar izquierdo camina en el pad; el derecho carga y dispara."""
    p = Pantalla(por_dedo)

    # Como estaba, el primario es el primer dedo que bajo: el del pad.
    p.primario_sobre_ui = True

    p.baja(0, (120, 90), sobre_ui=True)      # pulgar izquierdo en el pad
    p.baja(1, (900, 400), sobre_ui=False)    # pulgar derecho en el mapa
    p.mueve(1, (950, 430))                   # arrastra, apuntando
    p.sube(1)                                # suelta: tiene que disparar

    return p.disparos


print('')
print('     %-44s %s' % ('caso', 'flechas disparadas'))
for nombre, por_dedo, esperado in (
        ('preguntando por cada dedo (como quedo)', True, 1),
        ('preguntando por el toque primario (antes)', False, 0)):
    n = pelea(por_dedo)
    print('     %-44s %d' % (nombre, n))
    check(not por_dedo or n == esperado,
          'con dos dedos se disparan %d flechas y tendria que ser %d' % (n, esperado))

control(pelea(False) == 0,
        'preguntar por el toque primario en vez de por el dedo que pregunta: '
        'con el pulgar izquierdo apoyado en el pad, el derecho no dispara '
        'nunca — caminar y apuntar a la vez es justo lo que un juego de dos '
        'pulgares tiene que permitir')


# ======================================================================
# 2. `PointerOverUi` sabe de dedos
# ======================================================================
print('')
print('--- 2. la pregunta por un dedo ---')

check('public static bool BlocksAttack(int pointerId, Vector2 screenPosition)' in SOBRE_UI,
      '`PointerOverUi` no acepta un dedo')
check('IsPointerOverGameObject(pointerId)' in SOBRE_UI,
      'se sigue preguntando por el ultimo puntero que proceso el EventSystem')
check('pointerId = pointerId,' in SOBRE_UI,
      'el raycast se arma sin el id del dedo')
check('MirrorShardBlockers.BlocksCombatAt(screenPosition)' in SOBRE_UI,
      'el cristal roto se sigue consultando con la posicion del mouse')

# Y la sobrecarga vieja sigue existiendo: medio juego la llama.
check('public static bool BlocksAttack()' in SOBRE_UI,
      'se rompio la sobrecarga sin argumentos, que llaman los sitios de PC')
print('     acepta un dedo y conserva la pregunta vieja   ok')


# ======================================================================
# 3. El pad
# ======================================================================
print('')
print('--- 3. el pad de movimiento ---')

check('MobileMoveInput.Current' in JUGADOR,
      'el pad no entra al movimiento del jugador')

# ENTRA DONDE SE LEEN LOS EJES Y ANTES DE LAS MALDICIONES.
i_ejes = JUGADOR.find('moveInput.x = Input.GetAxisRaw')
i_pad = JUGADOR.find('Vector2 touchPad = MobileMoveInput.Current;')
i_maldicion = JUGADOR.find('RiftCurse.TransformInput')
i_candado = JUGADOR.find('if (PlayerInputLock.IsLocked)')

check(0 < i_ejes < i_pad,
      'el pad entra antes de leer los ejes del teclado')
check(i_maldicion < 0 or i_pad < i_maldicion,
      'el pad entra DESPUES de las maldiciones: con los controles invertidos, '
      'el pad seria una forma de escaparle a la maldicion')
check(i_candado < 0 or i_pad < i_candado,
      'el pad entra despues del candado: el pad del libro tiene que seguir '
      'teniendo la ultima palabra cuando el teclado no es del mago')
print('     entra con los ejes, antes de las maldiciones y del candado   ok')

# POR EJE, como el del libro: arriba y derecha a la vez salen en diagonal.
check('if (direction.x != 0) held.x = down ? direction.x : 0f;' in CANAL,
      'el canal del pad no guarda por eje: soltar un boton borraria el eje que '
      'mantiene el otro dedo, y no habria diagonales')

# SE APAGA SOLO si no hay pad en pantalla.
check('PadVisible && InputMode.IsTouch' in CANAL,
      'el canal no se apaga solo: un dedo que se levanta mientras el pad se '
      'destruye nunca manda su "arriba", y el mago se queda caminando solo')

# SUELTA EN LOS TRES CAMINOS, como el del libro.
for aguja, caso in (('OnPointerUp', 'al levantar el dedo'),
                    ('OnPointerExit', 'al arrastrar el dedo fuera del boton'),
                    ('OnDisable', 'al apagarse el boton')):
    check(aguja in PAD, 'el pad no suelta la direccion %s' % caso)
print('     por eje, con diagonales, y suelta en los tres caminos   ok')


# ---- el modelo: las diagonales y el dedo que se va ----
def pad(eventos):
    held = [0, 0]
    for direccion, abajo in eventos:
        if direccion[0] != 0: held[0] = direccion[0] if abajo else 0
        if direccion[1] != 0: held[1] = direccion[1] if abajo else 0
    return tuple(held)


CASOS = [
    ('arriba', [((0, 1), True)], (0, 1)),
    ('arriba + derecha (diagonal)', [((0, 1), True), ((1, 0), True)], (1, 1)),
    ('suelta derecha, sigue arriba', [((0, 1), True), ((1, 0), True), ((1, 0), False)], (0, 1)),
    ('el dedo se va del boton', [((0, 1), True), ((0, 1), False)], (0, 0)),
]
print('')
print('     %-34s %s' % ('caso', 'direccion'))
for nombre, eventos, esperado in CASOS:
    r = pad(eventos)
    print('     %-34s %s' % (nombre, r))
    check(r == esperado, 'el caso "%s" da %s' % (nombre, r))

control(pad([((0, 1), True), ((1, 0), True), ((1, 0), False)]) != (0, 0),
        'guardar una lista de botones en vez de ejes: soltar el de la derecha '
        'borraria tambien el arriba que el otro dedo sigue apretando')


# ======================================================================
# 4. La daga
# ======================================================================
print('')
print('--- 4. el boton de la daga ---')

check('public void RequestSwingAtNearestEnemy()' in DAGA,
      'no hay forma de pedir un dagazo con punteria del mundo')

cuerpo = DAGA[DAGA.find('public void RequestSwingAtNearestEnemy()'):]
cuerpo = cuerpo[:cuerpo.find('private Vector2 swingDirectionOverride;')]

check('FindNearestGoblinInRange' in cuerpo,
      'la punteria del boton no reusa `FindNearestGoblinInRange`, que es la '
      'misma que ya usa la Daga Automatica')
check('swingRequested = true;' in cuerpo,
      'el boton no pide el barrido por el embudo que ya existia')

# SIN ENEMIGO CERCA IGUAL PEGA: un boton que a veces no hace nada se lee roto.
check('if (target == null) return;' in cuerpo,
      'sin enemigo cerca el boton no cae al dagazo normal')

# Y LA DIRECCION SE CONSUME EN EL MISMO CUADRO.
check('swingDirectionOverride = Vector2.zero;' in DAGA,
      'la direccion del boton no se limpia: un apretón dejaria la daga '
      'apuntada ahi para siempre')

# EL BOTON SIGUE AL MAGO con el patron que ya existe.
check('WorldToScreenPoint' in BOTON and 'ScreenPointToLocalPointInRectangle' in BOTON,
      'el boton no sigue al mago con el patron de `EnergyCenterShopButton`')
check('RequestSwingAtNearestEnemy()' in BOTON,
      'el boton no pide el dagazo con punteria del mundo')
check('GameObject.FindGameObjectWithTag("Player")' in BOTON,
      'el boton busca al mago una sola vez: el mago muere y vuelve con otro '
      'objeto, y el boton quedaria siguiendo a un fantasma')
print('     reusa la punteria de la Daga Automatica y el patron de seguir al mago   ok')


# ======================================================================
# 5. Nada de esto existe en modo computadora
# ======================================================================
print('')
print('--- 5. la PC sigue igual ---')

check('InputMode.IsTouch' in HUD,
      'el HUD tactil no pregunta por el modo elegido')
check('isMobilePlatform' not in HUD and 'isMobilePlatform' not in PAD
      and 'isMobilePlatform' not in BOTON,
      'algun control tactil pregunta a la plataforma por su cuenta: el cartel '
      'de arranque existe justamente para poder probar el HUD movil en la PC')

# El escalado del Canvas se devuelve al volver a modo computadora.
check('RestoreScaling' in HUD and 'savedMode' in HUD,
      'el HUD tactil cambia el escalado del Canvas del juego y no lo devuelve: '
      'el principio 1 del plan es que la version de escritorio no cambie')

# Y EN MODO CELULAR SOBRE UNA PC TAMBIEN manda el mouse: sin esto, elegir
# "celular" en la computadora dejaba al arco sin apuntar (no hay toques que
# leer), que es justo lo que el cartel de arranque viene a permitir probar.
check('InputMode.IsTouch && Input.touchSupported' in PUNTERO,
      'en modo celular sobre una computadora el puntero se queda esperando '
      'toques que no existen: el arco no podria apuntar ni disparar, y el '
      'cartel de arranque dejaria de servir para probar el HUD movil en la PC')

modo_pc = PUNTERO[PUNTERO.find('private static void RefreshMouse'):]
modo_pc = modo_pc[:modo_pc.find('private static void RefreshTouch')]
check('Input.GetMouseButtonDown(0)' in modo_pc and 'Input.mousePosition' in modo_pc,
      'en modo computadora el puntero dejo de ser el mouse de siempre')
print('     en modo computadora el puntero es el mouse, y el HUD tactil no se '
      'construye   ok')

control('isMobilePlatform' in MODO,
        'la deteccion de plataforma solo vive en `InputMode` (ahi SI, para '
        'decidir cual opcion viene marcada en el cartel): si apareciera '
        'repartida por los controles, probar el HUD movil en la PC dejaria la '
        'mitad del juego en modo PC')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 3:
    print('RESULTADO: OK (lo nuevo pasa, los %d controles fallan)' % len(controles))
else:
    print('RESULTADO: MAL')
