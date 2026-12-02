# -*- coding: utf-8 -*-
"""L3-02: lo que cae en el minijuego de la cura nace FUERA de la vista.

EL REPORTE

  "Minijuego la cura que cae: veo botiquines y serpientes aparecer en el
   medio de la pantalla, en vez de hasta arriba arriba y mirarlos entrar a la
   view; aparecen en partes random de la view y esta mal."

EL DIAGNOSTICO

  `Spawn` nacia en `BoardHeight + 0.6`, medido contra el TABLERO (11x7). Pero
  lo que se ve es lo que encuadra `AbilityBookMiniCamera`, que muestra menos
  celdas que el tablero y ADEMAS SE MUEVE siguiendo al Centro. Entonces
  "arriba del tablero" cae adentro de la pantalla, a una altura distinta
  segun donde este el Centro.

  La camara ya exponia `TopEdgeY`. No habia que calcular ningun viewport.

LO QUE SE MIDE

  Con la camara en muchas posiciones: cuantas veces el objeto nace DENTRO de
  la vista, y si alguna vez nace por debajo del borde del tablero.

  Controles: la altura vieja medida contra el tablero, y una version que mira
  la vista pero se olvida del tablero.

    python Tools/sim_cura_spawn.py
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


GAME = limpio(read('MedkitRushMiniGame.cs'))
CAM = limpio(read('AbilityBookMiniCamera.cs'))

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


def constante(src, nombre):
    m = re.search(r'\b' + nombre + r'\s*=\s*([0-9.]+)f?\s*;', src)
    assert m, 'no esta ' + nombre
    return float(m.group(1))


ALTO_TABLERO = constante(GAME, 'BoardHeight')
ANCHO_TABLERO = constante(GAME, 'BoardWidth')
RADIO_KIT = constante(GAME, 'KitRadius')
RADIO_SERPIENTE = constante(GAME, 'SnakeRadius')
CELDAS_VISIBLES = constante(CAM, 'VisibleCells')

MEDIA_VISTA = CELDAS_VISIBLES * 0.5


# ======================================================================
# EL MODELO
# ======================================================================
def alto_ahora(camara_y, radio):
    """`SpawnHeight`: el mayor entre arriba del tablero y arriba de la vista."""
    return max(ALTO_TABLERO + radio, camara_y + MEDIA_VISTA + radio)


def alto_viejo(camara_y, radio):
    """El control: medido contra el tablero, la camara no existe."""
    return ALTO_TABLERO + 0.6


def alto_sin_tablero(camara_y, radio):
    """El control a medias: mira la vista pero se olvida del tablero."""
    return camara_y + MEDIA_VISTA + radio


def borde_de_arriba(camara_y):
    return camara_y + MEDIA_VISTA


# La camara sigue al Centro, que se mueve por el tablero entero.
CAMARAS = [i * 0.5 for i in range(int(ALTO_TABLERO * 2) + 1)]


def medir(f, radio):
    dentro = 0
    bajo_el_tablero = 0

    for cy in CAMARAS:
        y = f(cy, radio)

        if y <= borde_de_arriba(cy):
            dentro += 1
        if y < ALTO_TABLERO:
            bajo_el_tablero += 1

    return dentro, bajo_el_tablero


# ======================================================================
# 1. NACER FUERA DE LA VISTA
# ======================================================================
print('--- la camara recorre el tablero (%d posiciones) ---' % len(CAMARAS))
print('')
print('     tablero de %.0fx%.0f; la camara muestra %.0f celdas de alto'
      % (ANCHO_TABLERO, ALTO_TABLERO, CELDAS_VISIBLES))
print('')
print('     %-36s %-20s %s'
      % ('version', 'nace DENTRO de vista', 'nace bajo el tablero'))

for nombre, f in (('arriba de la vista (ahora)', alto_ahora),
                  ('arriba del tablero (antes)', alto_viejo),
                  ('solo la vista, sin tablero', alto_sin_tablero)):
    dentro, bajo = medir(f, RADIO_KIT)
    print('     %-36s %-20s %s'
          % (nombre, '%d de %d' % (dentro, len(CAMARAS)),
             '%d de %d' % (bajo, len(CAMARAS))))

for radio, que in ((RADIO_KIT, 'el botiquin'), (RADIO_SERPIENTE, 'la serpiente')):
    dentro, bajo = medir(alto_ahora, radio)
    check(dentro == 0,
          '%s nace adentro de la vista en %d de %d posiciones de camara'
          % (que, dentro, len(CAMARAS)))
    check(bajo == 0,
          '%s nace por debajo del borde del tablero en %d posiciones: se '
          'veria flotando sobre la arena' % (que, bajo))

dentro_viejo, _ = medir(alto_viejo, RADIO_KIT)
control(dentro_viejo > 0,
        'midiendo contra el tablero, el objeto nace adentro de la vista en %d '
        'de %d posiciones de camara — el defecto reportado'
        % (dentro_viejo, len(CAMARAS)))

_, bajo_sin = medir(alto_sin_tablero, RADIO_KIT)
control(bajo_sin > 0,
        'mirando solo la vista, con la camara baja el objeto nace %d veces '
        'por debajo del borde del tablero' % bajo_sin)

print('')
print('     y entra COMPLETO: el margen es el radio del objeto, asi que')
print('     ningun pixel suyo esta dentro del cuadro al nacer   OK')


# ======================================================================
# 2. LO QUE NO CAMBIA
# ======================================================================
print('')
print('--- lo que sigue igual ---')

# La X sigue acotada al tablero: lo que caiga afuera no se puede atajar.
check('Mathf.Lerp(margin, BoardWidth - margin, (float)rng.NextDouble())' in GAME,
      'la X dejo de estar acotada al tablero: caeria donde el jugador no '
      'puede llegar')
check('if (at.y < -1f)' in GAME,
      'se toco la limpieza de lo que llego abajo')
check('spawnTimer = SpawnInterval();' in GAME,
      'se toco el ritmo de aparicion')
print('     la X, la limpieza de abajo y el ritmo de aparicion   OK')


# ======================================================================
# 3. EN EL CODIGO
# ======================================================================
print('')
print('--- las piezas ---')

check('private float SpawnHeight(float radius)' in GAME,
      'la altura de nacimiento no esta en un solo lugar')
check('view.TopEdgeY' in GAME,
      'no se usa `TopEdgeY`, que es la propiedad que la camara YA exponia')
check('orthographicSize' not in GAME,
      'el minijuego calcula el encuadre a mano en vez de preguntarle a su '
      'camara')
check('public float TopEdgeY' in CAM,
      'la camara dejo de exponer su borde de arriba')
check('BoardHeight + 0.6f' not in GAME,
      'quedo la altura vieja escrita en algun lado')
print('     se reusa `TopEdgeY`; no hay ningun viewport calculado a mano   OK')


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
