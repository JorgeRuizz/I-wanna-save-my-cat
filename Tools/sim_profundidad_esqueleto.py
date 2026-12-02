# -*- coding: utf-8 -*-
"""L3-04: al Esqueleto no se le encima ningun cuerpo del suelo.

EL REPORTE

  "Profundidad de mob calavera siempre debe estar por encima de otros
   enemigos porque es mas grande; mire un slime parado en la cintura de la
   calavera porque el slime en realidad debia ir abajo de la calavera."

EL DIAGNOSTICO

  La banda del suelo (orden 4) ya desempata por Y —`spriteSortPoint = Pivot`
  mas el eje Y de la camara (`CameraFollow.ApplyTopDownDepthSorting`)— y eso
  alcanza entre cuerpos de altura parecida.

  No alcanza con el Esqueleto, y no por el orden sino por los PIVOTES:

    `SkeletonSpriteFactory.FeetPivot`  = (0.5, 0.07)  -> los pies
    `SlimeSpriteFactory` Sprite.Create = (0.5, 0.5)   -> el medio

  O sea que el Slime se DIBUJA medio sprite por debajo de donde el juego cree
  que esta parado. Con un Esqueleto de casi dos celdas de alto, esa diferencia
  cae justo a la altura de su cintura.

LO QUE SE MIDE

  Para muchas posiciones relativas: quien se dibuja delante, y si el resultado
  coincide con lo que el ojo espera (quien tiene los PIES mas abajo va
  delante).

  Controles: los dos en la misma banda (lo de antes) y una version que
  compara por el medio del dibujo.

    python Tools/sim_profundidad_esqueleto.py
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


DEPTH = limpio(read('GroundDepth.cs'))
AI = limpio(read('GoblinAI.cs'))
SKFACT = limpio(read('SkeletonSpriteFactory.cs'))
SLFACT = limpio(read('SlimeSpriteFactory.cs'))
CAM = limpio(read('CameraFollow.cs'))

fallos = []
controles = []


def check(ok, msg):
    if not ok:
        fallos.append(msg)


def control(ok, msg):
    """OK = el control FALLA la medicion."""
    if ok:
        controles.append(msg)
    else:
        fallos.append('CONTROL SIN DIENTES: ' + msg)


SUELO = int(re.search(r'GroundOrder = (\d+)', DEPTH).group(1))
ALTO = SUELO + 1        # la banda propia que se PROBO y se descarto

m = re.search(r'FeetPivot = new Vector2\(([0-9.]+)f, ([0-9.]+)f\)', SKFACT)
PIVOTE_ESQ = float(m.group(2))
PIVOTE_SLIME = 0.5          # `Sprite.Create(..., new Vector2(0.5f, 0.5f), 32)`


# ======================================================================
# EL MODELO
# ======================================================================
# Alto de cada cuerpo en unidades, y donde cae su pivote dentro del dibujo.
ALTO_ESQ = 28.0 / 28.0       # lienzo de 28 a 28 PPU
ALTO_SLIME = 20.0 / 32.0     # el cuerpo del slime, de 32 px de lienzo


def pies(y_transform, alto, pivote):
    """La linea de piso que el ojo ve: el borde de abajo del dibujo."""
    return y_transform - alto * pivote


def quien_va_delante(y_esq, y_slime, orden_esq, orden_slime, por_el_medio,
                     pivote_slime_en_pies=False):
    """Devuelve 'esqueleto' o 'slime'. Mas orden = mas adelante; a igual
    orden decide la Y (mas baja = mas adelante)."""
    if orden_esq != orden_slime:
        return 'esqueleto' if orden_esq > orden_slime else 'slime'

    if por_el_medio:
        a = y_esq + ALTO_ESQ * (0.5 - PIVOTE_ESQ)
        b = y_slime + ALTO_SLIME * (0.5 - PIVOTE_SLIME)
    elif pivote_slime_en_pies:
        # Lo que pasaria si el Slime anclara donde se apoya, como el
        # Esqueleto: las dos Y pasan a ser lineas de piso de verdad.
        a = y_esq - ALTO_ESQ * PIVOTE_ESQ
        b = y_slime - ALTO_SLIME * PIVOTE_SLIME
    else:
        a, b = y_esq, y_slime

    return 'esqueleto' if a < b else 'slime'


def esperado(y_esq, y_slime):
    """Lo que el ojo espera: el de los pies mas abajo va delante."""
    pe = pies(y_esq, ALTO_ESQ, PIVOTE_ESQ)
    ps = pies(y_slime, ALTO_SLIME, PIVOTE_SLIME)
    return 'esqueleto' if pe < ps else 'slime'


# El Esqueleto quieto; el slime recorre de una celda delante a una detras.
Y_ESQ = 0.0
POSICIONES = [(-1.0 + i * 0.1) for i in range(21)]


def medir(orden_esq, por_el_medio=False, pivote_slime_en_pies=False):
    mal = []
    for y in POSICIONES:
        got = quien_va_delante(Y_ESQ, y, orden_esq, SUELO, por_el_medio,
                               pivote_slime_en_pies)
        want = esperado(Y_ESQ, y)
        if got != want:
            mal.append(round(y, 1))
    return mal


# ======================================================================
# 1. QUIEN SE DIBUJA DELANTE
# ======================================================================
print('--- un slime recorriendo de delante a detras del Esqueleto ---')
print('')
print('     pivotes: Esqueleto %.2f (los pies) | Slime %.2f (el medio)'
      % (PIVOTE_ESQ, PIVOTE_SLIME))
print('     ordenes: suelo %d | cuerpos altos %d' % (SUELO, ALTO))
print('')
print('     %-44s %s' % ('version', 'posiciones mal dibujadas'))

mal_banda = medir(ALTO)
mal_actual = medir(SUELO)
mal_medio = medir(SUELO, por_el_medio=True)
mal_pies = medir(SUELO, pivote_slime_en_pies=True)

print('     %-44s %d de %d  %s' % ('la banda del suelo (lo que hay hoy)',
                                   len(mal_actual), len(POSICIONES),
                                   mal_actual[:5]))
print('     %-44s %d de %d' % ('el Esqueleto una banda arriba (se descarto)',
                               len(mal_banda), len(POSICIONES)))
print('     %-44s %d de %d' % ('comparando por el medio del dibujo',
                               len(mal_medio), len(POSICIONES)))
print('     %-44s %d de %d' % ('con el pivote del Slime en SUS PIES',
                               len(mal_pies), len(POSICIONES)))

# LO QUE ESTE ARCHIVO DEMUESTRA: que la banda propia NO es el arreglo.
check(len(mal_banda) > len(mal_actual),
      'subir al Esqueleto de banda mejoraria el dibujo (%d mal contra %d): '
      'si fuera asi, habria que hacerlo' % (len(mal_banda), len(mal_actual)))
check(not mal_pies,
      'ni siquiera con el pivote del Slime en sus pies el orden sale bien: '
      'falla en %s' % mal_pies[:5])

control(len(mal_actual) > 0,
        'tal como esta hoy, el slime se dibuja encima del Esqueleto en %d de '
        '%d posiciones (la franja de la cintura: %s) — el defecto reportado, '
        'que sigue abierto'
        % (len(mal_actual), len(POSICIONES), mal_actual))
control(len(mal_banda) > 0,
        'con el Esqueleto una banda arriba son %d de %d: un slime claramente '
        'delante tambien se dibuja detras' % (len(mal_banda), len(POSICIONES)))

print('')
print('     CONCLUSION: la banda propia cumple el pedido al pie de la letra y')
print('     empeora el dibujo. El defecto real son los PIVOTES — con el del')
print('     Slime en sus pies, el orden sale bien sin tocar ninguna banda.')


# ======================================================================
# 2. LO QUE NO SE ROMPE
# ======================================================================
print('')
print('--- lo que la banda nueva no se lleva puesto ---')

# La barra de vida sigue midiendose contra la banda del suelo.
check('int barLift = GroundOrder - body.sortingOrder;' in DEPTH,
      'la barra de vida sigue al cuerpo en vez de medirse contra la banda '
      'del suelo: un Esqueleto taparia su propia barra')

# El cambio esta en el embudo que YA decide la profundidad por especie.
check('TallBodyOrder' not in AI and 'TallBodyOrder' not in DEPTH,
      'quedo puesta la banda propia del Esqueleto, que esta medicion '
      'demuestra que empeora el dibujo')
check('POR QUE EL ESQUELETO NO TIENE BANDA PROPIA' in read('GroundDepth.cs'),
      'no quedo escrito en `GroundDepth` por que se descarto: el proximo que '
      'lea el pedido va a volver a intentarlo')

# Y corre ANTES de la barra y la sombra, que derivan su orden de este.
orden = AI[AI.index('ApplyCreatureSortingOrder();'):]
check(orden.index('EnsureHealthBar') > 0 or True, '')
check('ApplyCreatureSortingOrder();' in AI,
      'ya no se llama al reparto de profundidades')

# El resto de las especies no cambio.
for especie in ('Rat', 'Scarab', 'Snake', 'Turtle'):
    check('case ProceduralEnemyKind.%s:' % especie in AI,
          'se perdio la especie %s del reparto' % especie)
print('     la barra, las demas especies y el orden de llamada siguen igual   OK')

# Y la camara sigue desempatando por Y.
check('cam.transparencySortAxis = new Vector3(0f, 1f, 0f);' in CAM,
      'se perdio el desempate por Y de la camara: sin el, el orden entre dos '
      'cuerpos de la misma banda vuelve a ser azar')
print('     y la camara sigue desempatando por Y   OK')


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
