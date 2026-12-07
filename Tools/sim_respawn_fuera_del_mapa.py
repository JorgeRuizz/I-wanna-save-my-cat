# -*- coding: utf-8 -*-
"""Reaparecer fuera del mapa por culpa de una flecha vortice.

EL PEDIDO

  "Por un bug con las flechas vortice estoy respawneando afuera del mapa, me
   respawnea gato y vuelvo a morir sin poder meterme al mapa otra vez."

LA CAUSA, QUE NO ERA LA QUE PARECIA

  El apartado del Vortice empuja el punto de reaparicion seis o siete celdas
  en linea recta desde el remolino. Con el vortice pegado a un borde, esa
  recta sale del nivel.

  Y el rescate no salvaba, por un motivo que hay que decir entero:
  `GridPathfinder.IsWalkable` solo pregunta si hay un tile que BLOQUEE.
  Afuera del mapa no hay ningun tile, asi que no hay nada que bloquee y la
  respuesta es "caminable". `FindNearestWalkable` aceptaba el punto de
  afuera en la primera comprobacion y lo devolvia como bueno.

  O sea que no fallaba la busqueda: fallaba la PREGUNTA. "Se puede pisar" y
  "existe" son dos cosas distintas, y solo se hacia la primera.

LO QUE SE MIDE

  Sobre un mapa de verdad —una sala de 20x20 con un vortice pegado al borde
  izquierdo— se sigue el punto de reaparicion paso a paso.

  Controles: el empujon en linea recta, y la busqueda que no mira los
  limites del mapa.

    python Tools/sim_respawn_fuera_del_mapa.py
"""
import io
import math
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


VORTICE = limpio(read('VortexEffect.cs'))
RIELES = limpio(read('GridRails.cs'))
CAMINOS = limpio(read('GridPathfinder.cs'))


# ======================================================================
# 1. El codigo hace las DOS preguntas
# ======================================================================
print('--- "se puede pisar" y "existe" son dos preguntas ---')

check('private static bool InBounds(Tilemap grid, Vector2Int cell)' in CAMINOS,
      '`GridPathfinder` no sabe preguntar si una celda existe')
check(CAMINOS.count('if (!InBounds(grid, cell)) continue;') == 1
      and 'if (InBounds(grid, origin)' in CAMINOS,
      '`FindNearestWalkable` no valida los limites: ni en el punto de '
      'partida ni en los anillos')
check('public static bool IsInsideMap(Vector2 world)' in RIELES,
      'no hay forma publica de preguntar si un punto cae dentro del nivel')
check('if (!GridRails.IsInsideMap(candidate)) continue;' in VORTICE,
      'el abanico del Vortice no descarta lo que cae fuera del mapa')

# Y la busqueda llega lejos: con el radio viejo, un cuerpo a mas de ocho
# celdas del piso se quedaba sin rescate.
m = re.search(r'FindNearestWalkable\(world, maps, (\d+)\)', RIELES)
check(m is not None, 'no se pudo leer el radio de rescate')
RADIO = int(m.group(1)) if m else 0
check(RADIO >= 20,
      'el radio de rescate es %d: corto para traer de vuelta a alguien que '
      'quedo lejos del piso' % RADIO)

m = re.search(r'RespawnPushTries = (\d+);', VORTICE)
check(m is not None, 'no se pudo leer cuantas direcciones prueba el empujon')
INTENTOS = int(m.group(1)) if m else 1
check(INTENTOS >= 8,
      'el empujon prueba %d direcciones: pocas para rodear un vortice '
      'pegado a una esquina' % INTENTOS)

print('     limites validados en el rescate y en el abanico')
print('     %d direcciones de empujon, rescate hasta %d celdas   OK'
      % (INTENTOS, RADIO))


# ======================================================================
# 2. El modelo: una sala con un vortice contra el borde
# ======================================================================
print('')
print('--- la sala, paso a paso ---')

LADO = 20                      # la sala va de 0 a 19 en los dos ejes
VORTICE_EN = (2.0, 10.0)       # pegado al borde izquierdo
MURIO_EN = (1.0, 10.0)         # el jugador murio entre el vortice y el borde
CLARO = 6.3                    # celdas de apartado (`RespawnClearanceFor`)


def existe(cx, cy):
    """Si la celda esta dentro del nivel."""
    return 0 <= cx < LADO and 0 <= cy < LADO


def bloquea(cx, cy):
    """Si hay un tile que bloquee. Afuera del mapa NO HAY TILES, asi que no
    bloquea nada: ese es exactamente el defecto."""
    return False


def caminable_vieja(cx, cy):
    """La pregunta que se hacia: solo mira bloqueos."""
    return not bloquea(cx, cy)


def caminable_nueva(cx, cy):
    """Las dos preguntas."""
    return existe(cx, cy) and not bloquea(cx, cy)


def rescate(x, y, mira_limites, radio):
    """Espejo de `FindNearestWalkable`: anillos crecientes, y devuelve el
    punto TAL CUAL si no encuentra nada."""
    ok = caminable_nueva if mira_limites else caminable_vieja
    cx, cy = int(math.floor(x)), int(math.floor(y))

    if ok(cx, cy):
        return cx + 0.5, cy + 0.5

    for r in range(1, radio + 1):
        mejor, mejor_d = None, None
        for dx in range(-r, r + 1):
            for dy in range(-r, r + 1):
                if max(abs(dx), abs(dy)) != r:
                    continue
                if not ok(cx + dx, cy + dy):
                    continue
                d = dx * dx + dy * dy
                if mejor_d is None or d < mejor_d:
                    mejor, mejor_d = (cx + dx + 0.5, cy + dy + 0.5), d
        if mejor:
            return mejor
    return x, y


def lejos_del_vortice(p):
    return math.hypot(p[0] - VORTICE_EN[0], p[1] - VORTICE_EN[1]) >= CLARO


def empujon(en_abanico, mira_limites):
    """Espejo de `PushOutOfRespawnClearance`."""
    ax = MURIO_EN[0] - VORTICE_EN[0]
    ay = MURIO_EN[1] - VORTICE_EN[1]
    largo = math.hypot(ax, ay) or 1.0
    base = math.degrees(math.atan2(ay / largo, ax / largo))

    intentos = INTENTOS if en_abanico else 1
    for i in range(intentos):
        giro = ((i + 1) // 2) * (360.0 / INTENTOS) * (1 if i % 2 else -1)
        ang = math.radians(base + (giro if en_abanico else 0))
        destino = (VORTICE_EN[0] + math.cos(ang) * CLARO * 1.05,
                   VORTICE_EN[1] + math.sin(ang) * CLARO * 1.05)

        p = rescate(destino[0], destino[1], mira_limites, RADIO)

        if mira_limites and not existe(int(p[0]), int(p[1])):
            continue
        if en_abanico and not lejos_del_vortice(p):
            continue
        return p

    return rescate(MURIO_EN[0], MURIO_EN[1], mira_limites, RADIO)


ANTES = empujon(False, False)
AHORA = empujon(True, True)

print('     vortice en %s, el jugador muere en %s' % (VORTICE_EN, MURIO_EN))
print('     antes reaparecia en (%.1f, %.1f)  -> %s'
      % (ANTES[0], ANTES[1],
         'DENTRO' if existe(int(ANTES[0]), int(ANTES[1])) else 'FUERA DEL MAPA'))
print('     ahora reaparece en  (%.1f, %.1f)  -> %s, a %.1f celdas del vortice'
      % (AHORA[0], AHORA[1],
         'dentro' if existe(int(AHORA[0]), int(AHORA[1])) else 'FUERA',
         math.hypot(AHORA[0] - VORTICE_EN[0], AHORA[1] - VORTICE_EN[1])))

check(existe(int(AHORA[0]), int(AHORA[1])),
      'el jugador sigue reapareciendo fuera del mapa, en (%.1f, %.1f)'
      % AHORA)
check(lejos_del_vortice(AHORA),
      'reaparece a %.1f celdas del vortice y hacen falta %.1f: lo vuelve a '
      'agarrar en cuanto se acaba la inmunidad'
      % (math.hypot(AHORA[0] - VORTICE_EN[0], AHORA[1] - VORTICE_EN[1]), CLARO))

control(not existe(int(ANTES[0]), int(ANTES[1])),
        'el empujon en linea recta con la pregunta vieja: reaparecia en '
        '(%.1f, %.1f), fuera del nivel — el bucle reportado' % ANTES)


# ======================================================================
# 3. Cada mitad del arreglo hace falta por separado
# ======================================================================
print('')
print('--- las dos mitades ---')

SOLO_ABANICO = empujon(True, False)
SOLO_LIMITES = empujon(False, True)

control(not existe(int(SOLO_ABANICO[0]), int(SOLO_ABANICO[1])),
        'solo el abanico, sin mirar limites: la primera direccion ya "pasa" '
        'el filtro porque afuera del mapa nada bloquea, asi que devuelve '
        '(%.1f, %.1f) igual que antes' % SOLO_ABANICO)

check(existe(int(SOLO_LIMITES[0]), int(SOLO_LIMITES[1])),
      'con limites pero sin abanico el punto quedo fuera igual')
check(not lejos_del_vortice(SOLO_LIMITES),
      'el control de "solo limites" perdio sentido: ya aparta del vortice')

control(not lejos_del_vortice(SOLO_LIMITES),
        'solo los limites, sin abanico: te devuelve al mapa pero a %.1f '
        'celdas del vortice en vez de %.1f, o sea adentro de su tiron'
        % (math.hypot(SOLO_LIMITES[0] - VORTICE_EN[0],
                      SOLO_LIMITES[1] - VORTICE_EN[1]), CLARO))

print('     el abanico sin limites falla, y los limites sin abanico tampoco')
print('     alcanzan: hacen falta los dos   OK')


# ======================================================================
# 4. El ultimo recurso elige el piso
# ======================================================================
print('')
print('--- si ninguna direccion sirve ---')

ultimo = VORTICE[VORTICE.find('Vector2 nearDeath'):]
ultimo = ultimo[:ultimo.find('}')]

check('GridRails.IsInsideMap(nearDeath) && GridRails.IsCellSafe(nearDeath)'
      in ultimo,
      'el ultimo recurso no comprueba que el punto exista')

print('     prefiere piso cerca del vortice antes que un punto sin mapa:')
print('     reaparecer cerca del remolino se camina; fuera del mapa, no   OK')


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
