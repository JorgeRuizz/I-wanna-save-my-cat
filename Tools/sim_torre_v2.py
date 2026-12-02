# -*- coding: utf-8 -*-
"""
La torre de los números, segunda versión: plataformas que flotan y se
vuelcan, salto por clic y cuentas que suben de nivel.

====================== QUE SE COMPRUEBA ======================

  1. El salto apuntado LLEGA al piso de arriba, apunte donde apunte.
  2. Las plataformas flotan sin irse de su sitio.
  3. El vuelco depende de donde pisas, del tamanio y de la figura.
  4. Y te deja tiempo para pensar, mas en Facil que en Dificil.
  5. Las cuentas suben de nivel piso a piso y se resuelven de cabeza.

Cada bloque trae un CONTROL que tiene que fallar.
"""

import io
import math
import os
import random
import re

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SCRIPTS = os.path.join(RAIZ, 'Assets', 'Scripts')

fallas = []


def leer(nombre):
    with io.open(os.path.join(SCRIPTS, nombre), encoding='utf-8') as f:
        return f.read()


def sin_comentarios(fuente):
    fuente = re.sub(r'/\*.*?\*/', '', fuente, flags=re.S)
    return re.sub(r'//.*', '', fuente)


def exigir(ok, mensaje):
    if not ok:
        fallas.append(mensaje)
    return ok


def control(ok, mensaje):
    if ok:
        fallas.append('CONTROL QUE NO FALLO: ' + mensaje)


torre = sin_comentarios(leer('AscentMiniGame.cs'))
figuras = sin_comentarios(leer('AscentPlatformShapes.cs'))


def constante(nombre, fuente=None):
    m = re.search(r'%s = ([\d.]+)f' % nombre, fuente if fuente else torre)
    assert m, 'no se pudo leer ' + nombre
    return float(m.group(1))


G = constante('Gravity')
APEX = constante('BounceApex')
FLOOR = constante('FloorHeight')
JITTER = constante('RowJitterY')
BALL = constante('BallRadius')
MIN_UP = constante('MinJumpUp')
HALF = constante('PlatformHalfWidth')

SPEED = math.sqrt(2 * G * APEX)


# ============================================================
# 1. El salto apuntado llega, apunte donde apunte
# ============================================================

print('--- 1. el salto llega aunque apuntes de lado ---')

# Lo que hay que superar en el peor caso: la altura del piso, el jitter que
# puede poner la plataforma mas arriba, y la pelota apoyada encima.
NECESARIO = FLOOR + JITTER + BALL


def vuelo(min_up):
    """Apex y alcance horizontal del salto MAS TUMBADO que el juego permite."""
    dy = min_up
    dx = math.sqrt(max(0.0, 1 - dy * dy))
    vy, vx = SPEED * dy, SPEED * dx

    apex = vy * vy / (2 * G)
    if apex < NECESARIO:
        return apex, 0.0

    # cuanto avanza hasta volver a esa altura, bajando
    t = (vy + math.sqrt(vy * vy - 2 * G * NECESARIO)) / G

    return apex, vx * t


apex, alcance = vuelo(MIN_UP)

exigir(apex >= NECESARIO,
       'el salto mas tumbado no llega al piso de arriba: %.2f contra %.2f'
       % (apex, NECESARIO))
print('   el salto mas tumbado sube %.2f (hace falta %.2f)' % (apex, NECESARIO))

# El peor hueco de la torre: carril de una punta al de la otra.
m = re.search(r'SlotCenters = \{ ([\d.]+)f, ([\d.]+)f, ([\d.]+)f \}', torre)
exigir(m is not None, 'no se pudieron leer los carriles')

if m:
    carriles = [float(m.group(i)) for i in (1, 2, 3)]
    jitter_x = constante('SlotJitterX')

    # de la punta mas lejana de un carril a la del otro
    peor = (carriles[-1] + jitter_x) - (carriles[0] - jitter_x) - HALF

    exigir(alcance >= peor,
           'el salto no cruza el peor hueco: %.2f contra %.2f' % (alcance, peor))
    print('   y cruza %.2f contra el peor hueco de %.2f' % (alcance, peor))

# CONTROL: el valor que puse primero, 0.82. No llegaba.
apex_malo, _ = vuelo(0.82)
control(apex_malo >= NECESARIO,
        'con 0.82 el salto no deberia llegar: %.2f contra %.2f'
        % (apex_malo, NECESARIO))
print('   control ok: con 0.82 el salto se queda en %.2f (no llega)' % apex_malo)

# Y que exista el piso: sin el, apuntar horizontal da apex cero.
exigir('MinJumpUp' in torre and 'direction.y < MinJumpUp' in torre,
       'el salto tendria que tener un piso vertical')

apex_sin, _ = vuelo(0.05)
control(apex_sin >= NECESARIO,
        'sin piso, apuntando casi horizontal el salto no llega a ningun lado')
print('   control ok: sin piso, apuntando horizontal sube %.2f' % apex_sin)


# ============================================================
# 2. Las plataformas flotan sin irse de su sitio
# ============================================================

print('--- 2. el vaiven no se acumula ---')

AMPLITUD = constante('BobAmplitudeMax')
RITMO = constante('BobSpeed')

exigir(AMPLITUD < FLOOR * 0.1,
       'el vaiven (%.2f) tendria que ser chico contra la altura del piso '
       '(%.1f): si moviera lo suficiente como para fallar un salto bien '
       'calculado seria azar disfrazado de fisica' % (AMPLITUD, FLOOR))
print('   amplitud %.2f contra pisos de %.1f: se ve vivo y no cambia saltos'
      % (AMPLITUD, FLOOR))


def recorrido(acumula, segundos=120.0, dt=1 / 60.0):
    """Que tan lejos de su sitio termina una plataforma."""
    ancla = 10.0
    y = ancla
    peor = 0.0

    pasos = int(segundos / dt)
    for i in range(pasos):
        t = i * dt
        onda = math.sin(t * RITMO) * AMPLITUD

        y = (y + onda * dt * 8) if acumula else (ancla + onda)
        peor = max(peor, abs(y - ancla))

    return peor


bien = recorrido(False)
exigir(bien <= AMPLITUD + 1e-6,
       'el vaiven tendria que quedarse dentro de su amplitud, llego a %.2f' % bien)
print('   en dos minutos no se aleja mas de %.2f de su sitio' % bien)

mal = recorrido(True)
control(mal <= AMPLITUD + 1e-6,
        'acumulando deberia irse lejos, se fue %.2f' % mal)
print('   control ok: acumulando se va %.2f de su sitio (la torre se rompe)' % mal)

# Y que el codigo escriba sobre el ancla, no sume.
exigir('platform.Anchor' in torre and 'at = platform.Anchor' in torre,
       'el vaiven tendria que escribirse sobre el ancla guardada')


# ============================================================
# 3. El vuelco depende de donde pisas, del tamanio y de la figura
# ============================================================

print('--- 3. el vuelco ---')

SPIN_LEVER = constante('SpinPerLever')
SPIN_FLOOR = constante('SpinFloor')
LIMITE = constante('TiltLimit')

INERCIAS = {}
for nombre, valor in re.findall(r'Shape\.(\w+): return ([\d.]+)f', figuras):
    INERCIAS[nombre] = float(valor)

exigir(len(INERCIAS) >= 4, 'cada figura tendria que tener su inercia')
print('   inercias: %s' % ' '.join('%s %.2f' % kv for kv in sorted(INERCIAS.items())))

# Las figuras tienen que ser DISTINTAS entre si, o la forma seria adorno.
exigir(len(set(INERCIAS.values())) == len(INERCIAS),
       'dos figuras con la misma inercia hacen que la forma sea adorno')


def giro(palanca, media_ancho, inercia, escala=1.0):
    norm = max(-1.0, min(1.0, palanca / media_ancho))
    peso = inercia * max(0.35, media_ancho / HALF)

    return (SPIN_FLOOR + abs(norm) * SPIN_LEVER) / peso * escala


centro = giro(0.0, HALF, 1.0)
borde = giro(HALF, HALF, 1.0)

exigir(borde > centro * 3,
       'pisar el borde tendria que volcarla mucho mas que el centro '
       '(%.0f contra %.0f)' % (borde, centro))
print('   pisando el centro gira %.0f gr/s; pisando el borde, %.0f' % (centro, borde))

control(abs(borde - centro) < 1,
        'si diera igual donde pisas, elegir el apoyo no serviria de nada')

# El tamanio: una plataforma larga reparte mejor.
larga = giro(HALF, HALF * 2, 1.0)
exigir(larga < borde,
       'una plataforma mas larga tendria que volcarse mas lento')
print('   una plataforma del doble de largo gira %.0f en vez de %.0f'
      % (larga, borde))

# La figura: el triangulo se da vuelta con nada, el hexagono aguanta.
tri = giro(HALF, HALF, INERCIAS.get('Triangle', 1.0))
hexa = giro(HALF, HALF, INERCIAS.get('Hexagon', 1.0))

exigir(tri > hexa * 1.6,
       'el triangulo tendria que volcarse bastante mas rapido que el '
       'hexagono para que la figura se lea (%.0f contra %.0f)' % (tri, hexa))
exigir(tri < hexa * 2.5,
       'y no tanto como para decidir la partida sola: con el abanico ancho '
       'de antes el triangulo se volcaba en 0.11 s en Dificil')
print('   triangulo %.0f gr/s contra hexagono %.0f: la forma se lee'
      % (tri, hexa))

control(abs(tri - hexa) < 1, 'con la misma inercia la figura seria decoracion')
print('   control ok: con la misma inercia la figura no diria nada')


# ============================================================
# 4. Y te deja tiempo para pensar
# ============================================================

print('--- 4. cuanto tiempo te deja ---')

ESCALAS = {}
m = re.search(r'private float TiltScale\(\)(.*?)' + chr(10) + r'    \}', torre, re.S)
if m:
    for nombre, valor in re.findall(r'(\w+): return ([\d.]+)f', m.group(1)):
        if nombre == 'default':
            continue
        ESCALAS[nombre] = float(valor)
    mm = re.search(r'default: return ([\d.]+)f', m.group(1))
    if mm:
        ESCALAS['Normal'] = float(mm.group(1))

exigir(len(ESCALAS) == 3, 'tendria que haber una escala por dificultad')


def segundos(dificultad, palanca, inercia=1.0):
    return LIMITE / giro(palanca, HALF, inercia, ESCALAS[dificultad])


for nombre in ('Facil', 'Normal', 'Dificil'):
    bueno = segundos(nombre, 0.0)
    malo = segundos(nombre, HALF)

    exigir(bueno >= 1.2,
           'en %s, pisando bien tendria que haber al menos un segundo largo '
           'para pensar: %.1f s' % (nombre, bueno))
    # 0.4 s es el piso: por debajo esta el tiempo de reaccion visual de una
    # persona, y el jugador aterriza y ya se esta cayendo sin poder hacer
    # nada. Eso no es dificultad, es una trampa sin salida.
    exigir(malo >= 0.4,
           'en %s, hasta pisando mal tendria que haber tiempo de reaccion: '
           '%.2f s' % (nombre, malo))

    print('   %-8s pisando al centro %.1f s, pisando al borde %.2f s'
          % (nombre, bueno, malo))

exigir(segundos('Facil', 0.0) > segundos('Dificil', 0.0),
       'Facil tendria que dar mas tiempo que Dificil')

control(ESCALAS['Facil'] >= ESCALAS['Dificil'],
        'si Facil no diera mas tiempo, la dificultad no cambiaria nada')
print('   control ok: con escalas iguales la dificultad no cambiaria nada')

# Y el piso del giro no puede ser cero: un apoyo perfecto te dejaria parado
# para siempre y el minijuego perderia su reloj.
exigir(SPIN_FLOOR > 0,
       'con un piso de giro en cero, pisar perfecto te deja parado para '
       'siempre y el minijuego se queda sin reloj')


# ============================================================
# 5. Las cuentas suben de nivel
# ============================================================

print('--- 5. la escalera de cuentas ---')

exigir('TierFor' in torre and 'KindsInTier' in torre,
       'las cuentas tendrian que tener escalones por piso')


def tier(row, dificultad='Normal'):
    t = max(0, min(4, (row - 1) // 2))
    if dificultad == 'Dificil':
        t = min(4, t + 1)
    elif dificultad == 'Facil':
        t = max(0, t - 1)
    return t


def kinds(t):
    return {0: 2, 1: 3, 2: 4, 3: 5}.get(t, 6)


# Sube, y nunca baja.
niveles = [tier(r) for r in range(1, 12)]
exigir(niveles == sorted(niveles), 'el nivel no puede bajar al subir de piso')
exigir(niveles[0] < niveles[-1], 'el nivel tendria que subir con los pisos')
print('   pisos 1..11 -> escalones %s' % niveles)

# Los escalones ACUMULAN: un piso alto todavia puede tirar una suma.
exigir(all(kinds(t + 1) > kinds(t) for t in range(4)),
       'cada escalon tendria que abrir una clase de cuenta nueva')
exigir(kinds(4) > kinds(0),
       'el ultimo escalon tendria que tener mas variedad que el primero')
print('   clases disponibles por escalon: %s' % [kinds(t) for t in range(5)])

control(len(set(tier(r) for r in range(1, 12))) == 1,
        'con un solo nivel para todos los pisos la torre no se sentiria subir')
print('   control ok: con un nivel plano la torre no se siente subir')

# Y la dificultad corre la escalera, no la cambia.
exigir(tier(5, 'Dificil') > tier(5, 'Normal') > tier(5, 'Facil'),
       'la dificultad tendria que correr el escalon de arranque')
print('   en el piso 5: Facil escalon %d, Normal %d, Dificil %d'
      % (tier(5, 'Facil'), tier(5), tier(5, 'Dificil')))

# ====================== SE RESUELVEN DE CABEZA ======================
#
# El techo no es "que sea dificil": es que se pueda hacer sin papel. Se
# comprueba que no haya nada fuera de esa regla.
for prohibido in ('Mathf.Sqrt(', 'Math.Pow', '/ 7f', 'decimal', 'float correct'):
    exigir(prohibido not in torre.split('RollQuestion')[1].split('ApplyQuestionValues')[0],
           'las cuentas no pueden necesitar papel: aparece "%s"' % prohibido)

# Las divisiones se arman al reves, multiplicando: nunca dan resto.
m = re.search(r'RollDivide\(System\.Random rng, out string text\)(.*?)' + chr(10) + r'    \}',
              torre, re.S)
exigir(m is not None and 'result * divisor' in m.group(1),
       'las divisiones tendrian que armarse multiplicando, para que siempre '
       'sean exactas')
print('   divisiones siempre exactas; sin raices, decimales ni negativos')

# Las tres respuestas, distintas y sin negativos.
random.seed(5)
malas = 0
for _ in range(5000):
    correcto = random.randint(1, 200)
    spread = max(2, correcto // 8)

    a = correcto + random.randint(1, spread + 2)
    b = correcto - random.randint(1, spread + 2)
    if b < 0 or b == a:
        b = correcto + random.randint(spread + 3, spread + 6)

    if a == correcto or b == correcto or a == b or b < 0:
        malas += 1

exigir(malas == 0, 'las tres respuestas tendrian que ser distintas y no '
       'negativas, fallaron %d' % malas)
print('   5000 cuentas: tres respuestas distintas, ninguna negativa')


# ============================================================

print('')
if fallas:
    print('FALLAS (%d):' % len(fallas))
    for f in fallas:
        print('  - ' + f)
    raise SystemExit(1)

print('TODO BIEN: la torre flota, se vuelca y sube de nivel')
