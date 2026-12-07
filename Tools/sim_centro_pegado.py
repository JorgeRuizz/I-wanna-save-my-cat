# -*- coding: utf-8 -*-
"""A que distancia descansa el Centro cuando el Lazo termina de traerlo.

EL REPORTE

  "Lazo magnetico debe dejar al centro de energia mas pegado al player cuando
   ya se recorrio todo el lazo: actualmente queda mucha separacion, mas de una
   cuadricula, y es incomodo cuando se usa el yoyo porque el player tiene que
   moverse para volverlo a usar. Centro debe quedar casi como la sombra pegado
   en la siguiente cuadricula cercana al player."

EL NUMERO NO SE ELIGE A OJO

  Hay tres cosas que lo acotan, y las tres salen de la escena y de los
  prefabs, no de mi gusto:

    - EL DAGAZO. `PlayerMelee` busca con `Physics2D.OverlapCircleAll(jugador,
      attackRange)` y en la escena `attackRange` vale 1.1. Como es un
      SOLAPAMIENTO, el radio del collider del Centro suma: su
      `CircleCollider2D` mide 0.3 de radio y el prefab lo escala 1.5, o sea
      0.45 de mundo. El dagazo alcanza entonces hasta 1.55 entre centros.
      MAS LEJOS QUE ESO Y HAY QUE CAMINAR, que es el reporte.

    - LOS DIBUJOS. El del jugador ocupa 13 pixeles de ancho de su cuadro de
      32 —se MIDE del PNG, porque estimarlo por el cuadro da mas del doble— o
      sea 0.81 de mundo con escala 2, y el del Centro 0.48. Si la separacion
      baja de la suma de sus medios anchos, los dos sprites se montan y el
      Centro deja de leerse como un objeto aparte.

    - LAS PAREDES. El Centro necesita su radio libre de muro para apoyarse
      (`CanDriftStep`, y despues la repulsion de `wallRepelCheckDistance`).
      Eso se mide abajo sobre tres mapas: cuarto abierto, pasillo de una
      celda y esquina.

LO QUE SE BARRE

  Distancias de 0.6 a 2.1. Para cada una: si el dagazo lo alcanza sin
  caminar, cuantos dagazos seguidos se pueden dar quieto, si los dibujos se
  montan, y en que fraccion de las direcciones encuentra donde apoyarse.

  Control: 2.1, el valor de hoy.

    python Tools/sim_centro_pegado.py
"""
import io
import math
import os
import re

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')


def read(rel):
    return io.open(os.path.join(ROOT, rel), encoding='utf-8').read()


EFFECTS = read(os.path.join('Assets', 'Scripts', 'EnergyCenterEffects.cs'))
SCENE = read(os.path.join('Assets', 'Scenes', 'SampleScene.unity'))
PREFAB = read(os.path.join('Assets', 'Prefabs', 'EnergyCenter.prefab'))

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
# Los numeros, leidos de donde viven
# ======================================================================

ALCANCE = float(re.search(r'attackRange: ([0-9.]+)', SCENE).group(1))
RADIO_CENTRO = (float(re.search(r'm_Radius: ([0-9.]+)', PREFAB).group(1))
                * float(re.search(r'm_LocalScale: \{x: ([0-9.]+)', PREFAB).group(1)))
ANCHO_CENTRO = (float(re.search(r'm_Size: \{x: ([0-9.]+)', PREFAB).group(1))
                * float(re.search(r'm_LocalScale: \{x: ([0-9.]+)', PREFAB).group(1)))



def hoja_del_jugador():
    """La hoja de idle que la ESCENA tiene puesta, buscada por su guid.

    Se resuelve por guid y no por ruta: el mago ya cambio de skin una vez y la
    ruta vieja (`1 Characters/1/D_Idle.png`) dejo de existir, lo que reventaba
    este simulador antes de medir nada."""
    guid = re.search(r'idleDownSheet: \{fileID: \d+, guid: ([0-9a-f]+)',
                     SCENE).group(1)

    for base, _dirs, files in os.walk(os.path.join(ROOT, 'Assets')):
        for name in files:
            if not name.endswith('.png.meta'):
                continue

            meta = os.path.join(base, name)
            if guid in io.open(meta, encoding='utf-8').read():
                return meta[:-5]

    raise AssertionError('no se encontro la hoja de idle con guid ' + guid)


def ancho_dibujado(ruta):
    """El ancho que el sprite OCUPA en el mundo, no el del archivo.

    Se mide del PNG y no se estima: el cuadro es cuadrado pero el dibujo del
    mago ocupa una fraccion de su ancho, asi que estimarlo por el cuadro da
    mas del doble y la cuenta de "se montan los dibujos" saldria mal.

    La conversion sale de `SliceHorizontalSheet`: los cuadros son cuadrados
    (`frameWidth = frameHeight = texture.height`) y la PPU se calcula para que
    el cuadro mida `GoblinReferenceWorldHeight`, asi que la escala de la raiz
    se cancela y un pixel vale `ALTO_REFERENCIA / lado_del_cuadro`."""
    from PIL import Image
    im = Image.open(ruta).convert('RGBA')
    lado = im.size[1]
    caja = im.crop((0, 0, lado, lado)).getbbox()

    return (caja[2] - caja[0]) * ALTO_REFERENCIA / float(lado)


ALTO_REFERENCIA = float(re.search(r'GoblinReferenceWorldHeight = ([0-9.]+)f',
                                  read(os.path.join('Assets', 'Scripts',
                                                    'PlayerController.cs'))).group(1))

ANCHO_JUGADOR = ancho_dibujado(hoja_del_jugador())

TOPE_DAGAZO = ALCANCE + RADIO_CENTRO
MONTAN = (ANCHO_JUGADOR + ANCHO_CENTRO) / 2.0

print('--- lo que acota el numero ---')
print('     alcance del dagazo (escena):        %.2f' % ALCANCE)
print('     radio del Centro (prefab):          %.2f' % RADIO_CENTRO)
print('     ancho dibujado del jugador (png):   %.2f' % ANCHO_JUGADOR)
print('     => el dagazo llega hasta:           %.2f entre centros' % TOPE_DAGAZO)
print('     los dibujos se montan por debajo de %.2f' % MONTAN)


# ======================================================================
# Los tres mapas
# ======================================================================

def cuarto(cx, cy):
    return True


def pasillo(cx, cy):
    """Pasillo horizontal de una celda: piso solo en la fila del jugador."""
    return -0.5 <= cy <= 0.5


def esquina(cx, cy):
    """Muro a la izquierda y abajo del jugador."""
    return cx >= -0.5 and cy >= -0.5


MAPAS = (('cuarto abierto', cuarto), ('pasillo de 1', pasillo),
         ('esquina', esquina))


def apoyos(d, mapa):
    """Fraccion de direcciones donde el Centro entra entero.

    OJO AL LEER LA TABLA: en estos tres mapas la fraccion NO depende de la
    distancia, y sale igual en toda la columna. Es correcto y es a proposito:
    los tres son medios planos o franjas que pasan por la celda del jugador,
    asi que la geometria es la misma a cualquier escala. O sea que esta
    columna NO acota la eleccion — lo que prueba es que acercar el Centro no
    le quita lugares donde apoyarse, que era la duda.

    El Centro se apoya en un punto a distancia `d` del jugador, en la
    direccion de donde venia. Entra si su radio queda libre de muro: se
    prueban su centro y cuatro puntos de su borde."""
    buenos = 0
    pasos = 24

    for i in range(pasos):
        ang = 2 * math.pi * i / pasos
        x = math.cos(ang) * d
        y = math.sin(ang) * d

        entero = True
        for bx, by in ((0, 0), (RADIO_CENTRO, 0), (-RADIO_CENTRO, 0),
                       (0, RADIO_CENTRO), (0, -RADIO_CENTRO)):
            if not mapa(x + bx, y + by):
                entero = False
                break

        if entero:
            buenos += 1

    return buenos / float(pasos)


def dagazos_quieto(d, margen=0.2):
    """Cuantos dagazos seguidos entran sin que el jugador camine.

    El Lazo lo devuelve siempre a la misma distancia, asi que o entran todos
    o no entra ninguno. El margen cubre que el Centro llega temblando: si
    queda al filo del alcance, medio pixel de mas lo saca."""
    return 99 if d + margen <= TOPE_DAGAZO else 0


# ======================================================================
# El barrido
# ======================================================================
print('')
print('--- el barrido ---')
print('')
print('     %-7s %-10s %-9s %-9s %s'
      % ('dist', 'dagazo', 'dibujos', 'celdas', 'donde se apoya'))

NUEVO = float(re.search(r'StaticPullRestDistance = ([0-9.]+)f', EFFECTS).group(1))
VIEJO = 2.1

filas = []
d = 0.6
while d <= 2.11:
    ap = tuple(apoyos(d, m) for _, m in MAPAS)
    filas.append((d, dagazos_quieto(d) > 0, d >= MONTAN, ap))
    print('     %-7.2f %-10s %-9s %-9.1f %s'
          % (d,
             'si' if dagazos_quieto(d) > 0 else 'HAY QUE CAMINAR',
             'ok' if d >= MONTAN else 'SE MONTAN',
             d,
             '  '.join('%s %.0f%%' % (n[:7], f * 100)
                       for (n, _), f in zip(MAPAS, ap))))
    d += 0.15

print('')
print('     elegido: %.2f    (antes %.2f)' % (NUEVO, VIEJO))


# ======================================================================
# Lo que el elegido tiene que cumplir
# ======================================================================
print('')
print('--- el elegido ---')

check(dagazos_quieto(NUEVO) > 0,
      'a %.2f el dagazo no alcanza al Centro: el jugador sigue teniendo que '
      'caminar para volver a usar el yoyo, que es el reporte' % NUEVO)
print('     el dagazo lo alcanza quieto (sobran %.2f de margen)'
      % (TOPE_DAGAZO - NUEVO))

check(NUEVO >= MONTAN,
      'a %.2f los dibujos del jugador y del Centro se montan' % NUEVO)
print('     los dibujos no se montan (sobran %.2f)' % (NUEVO - MONTAN))

# "La siguiente cuadricula cercana al player": una losa mide una unidad.
check(0.9 <= NUEVO <= 1.4,
      'a %.2f la separacion no es "la siguiente cuadricula": son %.1f losas'
      % (NUEVO, NUEVO))
print('     %.1f losas de separacion   OK' % NUEVO)

# Y que siga teniendo donde apoyarse en un pasillo de una celda, que es el
# mapa mas apretado del juego.
for nombre, mapa in MAPAS:
    f = apoyos(NUEVO, mapa)
    check(f > 0.0,
          'en %s no queda ninguna direccion donde el Centro entre a %.2f: '
          'se quedaria temblando' % (nombre, NUEVO))
print('     tiene donde apoyarse en los tres mapas   OK')

# El control: el valor de hoy pasa por la MISMA prueba del dagazo.
control(dagazos_quieto(VIEJO) == 0,
        'a %.2f —el valor de hoy— el dagazo llega hasta %.2f y el Centro '
        'esta a %.2f: no lo alcanza, hay que caminar' % (VIEJO, TOPE_DAGAZO, VIEJO))

# Y el control por el otro lado: pegarlo del todo tampoco sirve.
control(not (0.3 >= MONTAN),
        'a 0.30 el dagazo lo alcanza de sobra pero los dibujos se montan: el '
        'Centro deja de leerse como un objeto aparte')


# ======================================================================
# Y que el numero viva en UN solo lugar
# ======================================================================
print('')
print('--- en el codigo ---')

cuerpo = chr(10).join(l for l in EFFECTS.splitlines()
                      if not l.strip().startswith(('///', '//')))

check('2.1f' not in cuerpo,
      'quedo el 2.1 suelto en el codigo: habia dos copias del mismo numero '
      '(el corte y el punto de apoyo) y separarlas haria que el Centro se '
      'frene a una distancia y apunte a otra')
check(cuerpo.count('StaticPullRestDistance') >= 2,
      'el punto de apoyo y el corte no usan la misma constante')

deriva = cuerpo[cuerpo.index('public void DriftTowardPlayer'):]
deriva = deriva[:deriva.index('StaticPullRestDistance') + 400]
check('toPlayer.magnitude <= StaticPullRestDistance' in deriva,
      'el corte de "ya llegue" no usa la constante')
print('     un solo numero para el corte y para el apoyo   OK')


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
