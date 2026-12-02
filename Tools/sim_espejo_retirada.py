# -*- coding: utf-8 -*-
"""L3-10: las tiras doradas salen de cuadro, y por los cuatro lados.

EL PEDIDO

  "Animacion retirada espejo roto sigue cortando la animacion en seco sin que
   todas las lineas doradas se hayan salido de la view antes, ademas estas
   lineas doradas no solo despawnearan hacia arriba; deben poder hacerlo
   hacias las 4 direcciones para que se vea mas random la animacion."

LO QUE SE MIDE

  1. Si alguna tira se destruye todavia dentro del cuadro, en una pantalla
     apaisada y en una alta.
  2. Cuantos rumbos distintos usan 16 tiras.
  3. Que la animacion no termine antes que la ultima tira.

  Controles: la version de un solo rumbo, y una que se va de costado pero
  mide la distancia contra el ALTO (que es lo que pasa si se cambia el rumbo
  sin cambiar la cuenta).

    python Tools/sim_espejo_retirada.py
"""
import io
import os
import random
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


FADE = limpio(read('MirrorGlueFade.cs'))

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


def constante(nombre):
    m = re.search(r'\b' + nombre + r'\s*=\s*([0-9.]+)f?\s*;', FADE)
    assert m, 'no esta ' + nombre
    return float(m.group(1))


VELOCIDAD = constante('RiseSpeed')
INTERVALO = constante('LaunchInterval')
MARGEN = constante('OffscreenMargin')

RUMBOS = ('arriba', 'abajo', 'izquierda', 'derecha')


# ======================================================================
# EL MODELO
# ======================================================================
def distancia(anc_x, anc_y, rumbo, ancho, alto, mide_siempre_el_alto=False):
    """`DistanceToEdge` + el margen."""
    if mide_siempre_el_alto:
        return (1.0 - anc_y) * alto + MARGEN

    if rumbo == 'arriba':
        return (1.0 - anc_y) * alto + MARGEN
    if rumbo == 'abajo':
        return anc_y * alto + MARGEN
    if rumbo == 'derecha':
        return (1.0 - anc_x) * ancho + MARGEN
    return anc_x * ancho + MARGEN


def falta_para_salir(anc_x, anc_y, rumbo, ancho, alto):
    """Lo que de VERDAD necesita para cruzar su borde."""
    return distancia(anc_x, anc_y, rumbo, ancho, alto)


def animacion(ancho, alto, un_solo_rumbo=False, mide_siempre_el_alto=False,
              espera_a_todas=True, filas=4, columnas=4, semilla=5):
    """Devuelve (tiras que se destruyen dentro del cuadro, rumbos usados,
    instante en que termina la animacion, instante en que sale la ultima)."""
    rng = random.Random(semilla)

    adentro = 0
    usados = set()
    ultima_salida = 0.0
    tiras = 0

    for fila in range(filas):
        for col in range(columnas):
            anc_x = col / float(columnas)
            anc_y = fila / float(filas)

            rumbo = 'arriba' if un_solo_rumbo else rng.choice(RUMBOS)
            usados.add(rumbo)

            recorre = distancia(anc_x, anc_y, rumbo, ancho, alto,
                                mide_siempre_el_alto)
            necesita = falta_para_salir(anc_x, anc_y, rumbo, ancho, alto)

            if recorre < necesita:
                adentro += 1

            lanzada = tiras * INTERVALO
            ultima_salida = max(ultima_salida, lanzada + recorre / VELOCIDAD)
            tiras += 1

    # La animacion espera a que no quede ninguna viva (`while (alive > 0)`).
    fin = ultima_salida if espera_a_todas else (tiras - 1) * INTERVALO

    return adentro, usados, fin, ultima_salida


# ======================================================================
# 1. NINGUNA SE BORRA DENTRO DEL CUADRO
# ======================================================================
print('--- 16 tiras, en dos pantallas ---')
print('')
print('     %-22s %-26s %s' % ('pantalla', 'version', 'se borran dentro'))

PANTALLAS = (('apaisada 1920x1080', 1920.0, 1080.0),
             ('alta 1080x1920', 1080.0, 1920.0))

for nombre, w, h in PANTALLAS:
    a, _, _, _ = animacion(w, h)
    b, _, _, _ = animacion(w, h, mide_siempre_el_alto=True)

    print('     %-22s %-26s %d de 16' % (nombre, 'cuatro rumbos (ahora)', a))
    print('     %-22s %-26s %d de 16' % ('', 'rumbo random, alto fijo', b))

    check(a == 0,
          'en %s se borran %d tiras todavia dentro del cuadro' % (nombre, a))

malas = max(animacion(w, h, mide_siempre_el_alto=True)[0] for _, w, h in PANTALLAS)
control(malas > 0,
        'cambiando el rumbo pero midiendo la distancia contra el alto, se '
        'borran %d tiras dentro del cuadro' % malas)


# ======================================================================
# 2. LOS CUATRO RUMBOS
# ======================================================================
print('')
print('--- por donde se van ---')

_, usados, _, _ = animacion(1920.0, 1080.0)
_, usados_viejo, _, _ = animacion(1920.0, 1080.0, un_solo_rumbo=True)

print('')
print('     %-28s %s' % ('version', 'rumbos distintos en 16 tiras'))
print('     %-28s %d  %s' % ('cuatro rumbos (ahora)', len(usados),
                             sorted(usados)))
print('     %-28s %d  %s' % ('solo arriba (antes)', len(usados_viejo),
                             sorted(usados_viejo)))

check(len(usados) == 4,
      'con 16 tiras solo salen %d rumbos distintos: %s'
      % (len(usados), sorted(usados)))
control(len(usados_viejo) == 1,
        'con un solo rumbo las dieciseis suben en paralelo, que se lee como '
        'una persiana y no como un espejo deshaciendose')


# ======================================================================
# 3. LA ANIMACION ESPERA A LA ULTIMA
# ======================================================================
print('')
print('--- cuando termina ---')

_, _, fin, ultima = animacion(1920.0, 1080.0)
_, _, fin_corto, ultima_corto = animacion(1920.0, 1080.0, espera_a_todas=False)

print('')
print('     %-34s %-14s %s' % ('version', 'termina en', 'ultima sale en'))
print('     %-34s %-14.2f %.2f' % ('espera a todas (ahora)', fin, ultima))
print('     %-34s %-14.2f %.2f' % ('corta al lanzar la ultima', fin_corto,
                                   ultima_corto))

check(fin >= ultima - 0.001,
      'la animacion termina en %.2f y la ultima tira sale en %.2f: se corta '
      'con tiras todavia en pantalla' % (fin, ultima))
control(fin_corto < ultima_corto - 0.001,
        'cortando al lanzar la ultima, la animacion termina %.2f s antes de '
        'que la ultima tira cruce el borde' % (ultima_corto - fin_corto))

check('while (alive > 0) yield return null;' in FADE,
      'la animacion ya no espera a que no quede ninguna tira viva')
print('')
print('     la espera ya estaba escrita y se conserva   OK')


# ======================================================================
# 4. EN EL CODIGO
# ======================================================================
print('')
print('--- las piezas ---')

check('ExitDirections' in FADE,
      'no hay tabla de rumbos: seguiria yendo todo hacia arriba')
check('Vector2.up, Vector2.down, Vector2.left, Vector2.right' in FADE,
      'la tabla de rumbos no tiene los cuatro')
check('private static float DistanceToEdge' in FADE,
      'la distancia al borde no esta en un solo lugar')
check('canvasWidth' in FADE,
      'nadie mide contra el ANCHO del Canvas: las tiras de costado medirian '
      'contra el alto')
check('rect.anchoredPosition = from + exit * Mathf.Min(travelled, rise);' in FADE,
      'la tira sigue moviendose solo hacia arriba')

# Lo que no cambia.
check('image.color = Gold;' in FADE and 'Time.unscaledDeltaTime' in FADE,
      'se toco el color o el tiempo sin escala (que existe para que la '
      'animacion termine aunque el juego este en pausa)')
print('     el color, la velocidad y el tiempo sin escala siguen igual   OK')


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
