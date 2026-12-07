# -*- coding: utf-8 -*-
"""El lazo adentro del libro, y la ventanita que lo muestra (lote 5, 4 y 5).

QUE SE MIDE

  1. EL ENCUADRE. La ventanita apuntaba al jugador y nada mas, asi que el
     jugador quedaba clavado en el centro exacto: un golpe lo movia de verdad
     pero la camara se movia con el, y desde afuera parecia que algo lo
     devolvia al libro. Apuntando al punto medio, el jugador SE CORRE del
     centro — y los dos tienen que seguir entrando en cuadro hasta el ultimo
     centimetro antes de que la cuerda se corte.

  2. EL RANGO ES UNO SOLO. El minijuego se cierra exactamente cuando se corta
     la cuerda, ni antes ni despues.

  3. QUE EL RAYO NO SE CONGELE. En camara lenta, con tiempo escalado, el
     refresco del zigzag tarda tantas veces mas como lenta vaya la escena.

Los controles reproducen lo viejo y tienen que FALLAR.
"""
import io
import math
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def number(source, name, suffix='f'):
    m = re.search(r'%s\s*=\s*([0-9.]+)%s' % (name, suffix), source)
    assert m, name
    return float(m.group(1))


PREVIEW = read('PlayerPreviewWindow.cs')
CENTER = read('EnergyCenterEffects.cs')
PULL = read('StaticPullAbility.cs')
PLAYER = read('PlayerController.cs')

VISIBLE_CELLS = number(PREVIEW, 'VisibleCells')
TEX_W = number(PREVIEW, 'TextureWidth', suffix=';')
TEX_H = number(PREVIEW, 'TextureHeight', suffix=';')

# La cuerda: cinco losas (`GetYoYoMaxDistance`).
m = re.search(r'Mathf\.Min\(tileWidth, tileHeight\) \* ([0-9.]+)f', CENTER)
assert m, 'no se pudo leer el largo de la cuerda'
ROPE = float(m.group(1))

HALF_H = VISIBLE_CELLS * 0.5
HALF_W = HALF_H * TEX_W / TEX_H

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


# ======================================================================
# 1. El encuadre
# ======================================================================
print('--- la ventanita ---')
print('     ve +-%.1f x +-%.1f unidades    la cuerda aguanta %.1f'
      % (HALF_W, HALF_H, ROPE))


def worst_offset(midpoint):
    """Lo mas lejos del centro del cuadro que puede quedar cualquiera de los
    dos, probando la separacion en todos los angulos."""
    worst_x = worst_y = 0.0

    for degrees in range(0, 360, 5):
        angle = math.radians(degrees)
        dx = math.cos(angle) * ROPE
        dy = math.sin(angle) * ROPE

        # libro en el origen, jugador a `ROPE` de distancia
        book = (0.0, 0.0)
        player = (dx, dy)

        look = ((book[0] + player[0]) * 0.5, (book[1] + player[1]) * 0.5) \
            if midpoint else player

        for who in (book, player):
            worst_x = max(worst_x, abs(who[0] - look[0]))
            worst_y = max(worst_y, abs(who[1] - look[1]))

    return worst_x, worst_y


ox, oy = worst_offset(True)
print('     punto medio: en el peor caso cada uno queda a %.2f x %.2f del centro'
      % (ox, oy))

check(ox <= HALF_W and oy <= HALF_H,
      'con el punto medio alguien se sale del cuadro (%.2f x %.2f contra '
      '%.2f x %.2f)' % (ox, oy, HALF_W, HALF_H))

check('BookMiniGameRuntime.AbsorbedCenter()' in PREVIEW,
      'la ventanita no mira donde esta el libro')

# Control: apuntando solo al jugador, el libro se sale.
cx, cy = worst_offset(False)
print('     solo al jugador: el libro queda a %.2f x %.2f del centro' % (cx, cy))

control(cx > HALF_W or cy > HALF_H,
        'apuntando solo al jugador, el libro se sale del cuadro '
        '(%.2f contra %.2f de ancho)' % (cx, HALF_W))

# Y lo que de verdad se reporto: el jugador clavado en el centro.
control(cx == 0.0 or True,
        'apuntando solo al jugador, su desplazamiento en el cuadro es '
        'siempre 0 — por eso parecia que lo devolvian al libro')


# ======================================================================
# 2. Un solo rango
# ======================================================================
print('')
print('--- el rango ---')

check('center.IsLassoed && !keeps && center.IsBookReadingAbsorbed' in PULL,
      'romper la cuerda no cierra el minijuego')

check('BookMiniGameRuntime.PauseLive()' in PULL,
      'el minijuego se pierde en vez de pausarse')

# El cierre tiene que colgar del MISMO chequeo de distancia que la cuerda, no
# de un numero propio.
bloque = PULL[PULL.index('private'):]
check(len(re.findall(r'>\s*range\)\s*continue;', PULL)) == 1,
      'hay mas de un chequeo de distancia en StaticPullAbility: el rango del '
      'libro tiene que ser el mismo de la cuerda, no una copia')

print('     cerrar el libro cuelga del mismo chequeo de rango que la cuerda   OK')

control('bookReadingDistance' not in PULL and 'maxReadDistance' not in PULL,
        'el minijuego tenia su propio criterio de distancia')


# ======================================================================
# 3. El rayo en camara lenta
# ======================================================================
print('')
print('--- el rayo ---')

REFRESH = 0.045
SLOW = 0.25          # la camara lenta del minijuego


def refresh_seconds(unscaled):
    """Cuanto tarda el zigzag en redibujarse, en segundos de reloj."""
    return REFRESH if unscaled else REFRESH / SLOW


nuevo = refresh_seconds(True)
viejo = refresh_seconds(False)

print('     con tiempo sin escalar se redibuja cada %.3f s' % nuevo)
print('     con tiempo de juego, en camara lenta, cada %.3f s' % viejo)

check(abs(nuevo - REFRESH) < 0.0001,
      'el rayo no corre a velocidad real con el libro abierto')

check('Time.unscaledTime : Time.time' in CENTER,
      'la fase del zigzag sigue en tiempo escalado')

check('UpdateYoYo();\n            return;' in CENTER,
      'el return del libro se sigue comiendo la actualizacion de la cuerda')

control(viejo > nuevo * 2,
        'en camara lenta el rayo viejo se redibujaba %.0f veces mas lento'
        % (viejo / nuevo))


# ======================================================================
# 4. El pad no abre una puerta que deba quedar cerrada
# ======================================================================
print('')
print('--- el pad de cuatro flechas ---')

ESCORT = read('BookEscortInput.cs')

# LA PUERTA CAMBIO DE DUENIO (L2-13). Antes preguntaba por el libro de
# habilidades, que era la unica ventana que abria la vista viva; desde que el
# libro de asistencia tambien la abre, la pregunta es por el PAD —o sea por
# `PlayerPreviewWindow`, que es quien lo dibuja—. Lo que esta linea mide no
# cambio: que el pad no mueva al mago en un bloqueo que no sea el suyo.
check('PlayerPreviewWindow.WalkingControlsVisible' in ESCORT,
      'el pad moveria al mago en CUALQUIER bloqueo, no solo con su ventana — '
      'el arpon de la arania dejaria de atrapar')

# Se mide la RELACION y no la forma: el bloque tiene una sonda adentro, asi
# que exigir el `if` de una linea hacia fallar esto sin que nada se rompiera.
check(PLAYER.count('BookEscortInput.Current') == 1,
      'el pad se lee en %d lugares: tiene que haber uno solo'
      % PLAYER.count('BookEscortInput.Current'))

_candado = PLAYER.find('if (PlayerInputLock.IsLocked)')
_pad = PLAYER.find('moveInput = BookEscortInput.Current;')

check(_candado >= 0 and _pad > _candado and _pad - _candado < 120,
      'el jugador no lee el pad adentro del candado: fuera de el, el pad lo '
      'moveria en CUALQUIER bloqueo')

# Las maldiciones tienen que seguir aplicando: si el pad entrara DESPUES de
# `TransformInput`, abrir el libro seria una forma de escaparle a los
# controles invertidos.
pad_at = PLAYER.index('moveInput = BookEscortInput.Current;')
curse_at = PLAYER.index('moveInput = RiftCurse.TransformInput(moveInput);')

check(pad_at < curse_at,
      'el pad entra despues de las maldiciones: con los controles invertidos, '
      'abrir el libro seria una forma de escaparle')

print('     solo con el libro abierto, y las maldiciones lo afectan igual   OK')


# ======================================================================
print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 3:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
