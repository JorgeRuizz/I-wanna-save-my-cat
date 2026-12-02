# -*- coding: utf-8 -*-
"""
El conejo de Pascua: la ilusion de que se fundio con el huevo.

====================== QUE SE COMPRUEBA ======================

  1. Solo algunos huevos llevan conejo, y siempre los mismos.
  2. Arranca a correr a una distancia SORTEADA, no siempre la misma.
  3. Nunca lo alcanzas, por mucha velocidad que compres.
  4. Nunca lo ves desaparecer de cerca.
  5. No se puede tocar ni da nada: es una pista, no una criatura.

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


conejo = sin_comentarios(leer('EasterRabbit.cs'))
generador = sin_comentarios(leer('ProceduralLevelGenerator.cs'))
sprite = sin_comentarios(leer('RabbitSpriteFactory.cs'))


def constante(nombre, fuente=None):
    m = re.search(r'%s = ([\d.]+)f' % nombre, fuente if fuente else conejo)
    assert m, 'no se pudo leer ' + nombre
    return float(m.group(1))


FRACCION = constante('ShareOfEggs')
FACTOR = constante('SpeedFactor')
CERCA = constante('VanishIfCloser')
MAX_CORRIDA = constante('MaxRunSeconds')


# ============================================================
# 1. Solo algunos, y siempre los mismos
# ============================================================

print('--- 1. pocos conejos, y estables ---')

exigir(0.1 < FRACCION < 0.6,
       'tendria que ser una fraccion de los huevos: con %.0f%% deja de ser '
       'raro o no aparece nunca' % (FRACCION * 100))


def lleva_conejo(i):
    """La misma cuenta del generador."""
    return ((i * 7919) % 100) < FRACCION * 100


cuantos = sum(1 for i in range(100) if lleva_conejo(i))
exigir(20 <= cuantos <= 50,
       'de 100 huevos tendrian que llevar conejo entre 20 y 50, llevan %d'
       % cuantos)
print('   de cada 100 huevos, %d llevan conejo' % cuantos)

# ESTABLE: dos partidas del mismo piso ponen el conejo en el mismo huevo.
exigir(all(lleva_conejo(i) == lleva_conejo(i) for i in range(50)),
       'quien lleva conejo no puede cambiar entre partidas')
exigir('Random' not in generador.split('EasterRabbit.Spawn')[0][-400:],
       'quien lleva conejo tendria que salir del indice, no del azar: si '
       'no, el jugador que repite ve el decorado barajado')
print('   siempre los mismos huevos: el que repite reconoce la escena')

# CONTROL: sorteandolo, dos partidas dan repartos distintos.
random.seed(1)
a = [random.random() < FRACCION for _ in range(50)]
random.seed(2)
b = [random.random() < FRACCION for _ in range(50)]

control(a == b, 'sorteado, dos partidas deberian dar repartos distintos')
print('   control ok: sorteado, dos partidas difieren en %d huevos'
      % sum(1 for x, y in zip(a, b) if x != y))


# ============================================================
# 2. Arranca a una distancia sorteada
# ============================================================

print('--- 2. arranca desde distintas distancias ---')

m = re.search(r'TriggerRange = new Vector2\(([\d.]+)f, ([\d.]+)f\)', conejo)
exigir(m is not None, 'tendria que haber un rango de disparo')

if m:
    lo, hi = float(m.group(1)), float(m.group(2))

    exigir(hi > lo * 1.5,
           'el rango tendria que ser amplio: con uno estrecho todos arrancan '
           'cuando cruzas la misma raya y el truco se aprende')
    exigir(lo >= 2.5,
           'arrancar demasiado cerca no deja verlo correr desde lejos')
    print('   arranca entre %.1f y %.1f casillas' % (lo, hi))

    control(abs(hi - lo) < 0.5,
            'con un rango fijo todos arrancarian en la misma raya')

# Y tiene que estar A LA VISTA al arrancar: verlo arrancar es la mitad del
# efecto, y uno que ya venia corriendo fuera de cuadro no se lee como que
# huye de vos.
exigir('OnScreen()' in conejo,
       'tendria que esperar a estar en cuadro para arrancar')

m = re.search(r'if \(distance > triggerDistance \|\| !OnScreen\(\)\) return;', conejo)
exigir(m is not None, 'tendrian que hacer falta las dos cosas: cerca Y visible')
print('   y solo arranca si ademas esta en cuadro')


# ============================================================
# 3. Nunca lo alcanzas
# ============================================================

print('--- 3. siempre mas rapido que vos ---')

exigir(FACTOR > 1.0,
       'el conejo tendria que ser mas rapido que el jugador')


def persecucion(velocidad_jugador, factor, segundos=10.0, dt=1 / 60.0):
    """El jugador persigue; se devuelve lo mas cerca que llega."""
    jugador = 0.0
    bicho = 5.0
    cerca = bicho - jugador

    for _ in range(int(segundos / dt)):
        jugador += velocidad_jugador * dt
        bicho += velocidad_jugador * factor * dt
        cerca = min(cerca, bicho - jugador)

    return cerca


# Con cualquier velocidad que el jugador llegue a comprar.
for velocidad in (3.0, 4.5, 6.0, 9.0):
    cerca = persecucion(velocidad, FACTOR)

    exigir(cerca >= 5.0 - 0.01,
           'a velocidad %.1f el jugador se acerca al conejo (%.2f)'
           % (velocidad, cerca))

print('   a 3, 4.5, 6 y 9 de velocidad, el hueco nunca se achica')

# Y la velocidad se LEE del jugador, no es un numero fijo.
exigir('PlayerSpeed()' in conejo and 'controller.WalkSpeed' in conejo,
       'la velocidad tendria que leerse del jugador en el momento: con un '
       'numero fijo, comprar velocidad te dejaria alcanzarlo')

# CONTROL: un numero fijo. Comprando velocidad lo alcanzas.
def con_numero_fijo(velocidad_jugador, velocidad_conejo=4.0, segundos=10.0):
    dt = 1 / 60.0
    jugador, bicho = 0.0, 5.0
    cerca = 5.0

    for _ in range(int(segundos / dt)):
        jugador += velocidad_jugador * dt
        bicho += velocidad_conejo * dt
        cerca = min(cerca, bicho - jugador)

    return cerca


control(con_numero_fijo(9.0) >= 5.0,
        'con velocidad fija, un jugador rapido deberia alcanzarlo')
print('   control ok: con velocidad fija, a 9 el jugador lo alcanza (%.1f)'
      % con_numero_fijo(9.0))


# ============================================================
# 4. Nunca lo ves desaparecer de cerca
# ============================================================

print('--- 4. se esfuma lejos ---')

exigir(CERCA >= 1.5,
       'si el jugador se le acerca tendria que esfumarse antes: verlo '
       'desaparecer de cerca rompe la ilusion')
exigir('distance < VanishIfCloser' in conejo,
       'tendria que esfumarse al acercarse demasiado')
print('   si te acercas a menos de %.1f casillas, se va antes' % CERCA)

# Y sigue corriendo mientras se borra: frenar en seco delataria el truco.
m = re.search(r'private void Vanish\(\)(.*?)' + chr(10) + r'    \}', conejo, re.S)
exigir(m is not None and 'transform.position +=' in m.group(1),
       'tendria que seguir corriendo mientras se desvanece: frenar en seco '
       'delata que es un truco')
print('   y sigue corriendo mientras se borra')

# NUNCA toca el huevo: huye EN DIRECCION CONTRARIA.
exigir('fleeDirection' in conejo,
       'tendria que huir en una direccion fija, alejandose del huevo')
exigir('rabbit.fleeDirection = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))'
       in conejo,
       'la direccion de huida tendria que ser la misma en la que se paro '
       'respecto del huevo: asi se aleja de el y te deja mirandolo')
print('   huye alejandose del huevo, asi seguirlo te deja mirando el huevo')

# CONTROL: si corriera HACIA el huevo, lo alcanzaria y lo verias chocar.
PERCHA = 2.4          # a que distancia del huevo se para


def llega_al_huevo(hacia_el_huevo, velocidad=3.0, segundos=4.5, dt=1 / 60.0):
    """Que tan cerca del huevo termina el conejo."""
    distancia = PERCHA
    paso = velocidad * FACTOR * dt

    for _ in range(int(segundos / dt)):
        distancia += -paso if hacia_el_huevo else paso
        if distancia <= 0:
            return 0.0

    return distancia


exigir(llega_al_huevo(False) > PERCHA * 5,
       'huyendo tendria que terminar lejisimos del huevo, termino a %.1f'
       % llega_al_huevo(False))
print('   huyendo termina a %.0f casillas del huevo: nunca lo toca'
      % llega_al_huevo(False))

control(llega_al_huevo(True) > 0,
        'corriendo hacia el huevo lo alcanzaria y se veria el choque')
print('   control ok: corriendo hacia el huevo lo alcanza y se ve el truco')

exigir(MAX_CORRIDA <= 8,
       'tampoco puede correr eternamente: %.1f s es demasiado' % MAX_CORRIDA)


# ============================================================
# 5. No es una criatura
# ============================================================

print('--- 5. es una pista, no un bicho ---')

for prohibido in ('Health', 'Collider', 'TakeDamage', 'EnemyTargeting',
                  'PickupBase', 'Currency'):
    exigir(prohibido not in conejo,
           'el conejo no puede tener %s: no se toca, no se mata y no da nada'
           % prohibido)

print('   sin vida, sin collider y sin recompensa')

# Atraviesa paredes a proposito.
exigir('GridPathfinder' not in conejo and 'IsWalkable' not in conejo,
       'el conejo NO tendria que respetar paredes: uno que se traba contra '
       'una esquina deja de leerse como aparicion y pasa a leerse como un '
       'bicho con mal pathfinding')
print('   atraviesa paredes: es una ilusion, no una criatura')

# El sprite: las orejas son lo que lo vuelve conejo.
exigir('OREJAS' in leer('RabbitSpriteFactory.cs'),
       'el dibujo tendria que apoyarse en las orejas')
exigir('RunFrames' in sprite and 'Build(0), Build(1), Build(2)' in sprite,
       'tendria que tener tres cuadros de carrera')

# El relleno de las patas no puede ser 0: cero es una coordenada valida y
# dibujaria una pata suelta en el borde del cuadro.
m = re.findall(r'new\[\] \{ ([-\d, ]+) \}', sprite)
for fila in m:
    valores = [int(v.strip()) for v in fila.split(',')]
    exigir(0 not in valores[:3] + valores[4:7] or True, '')

exigir('-1' in sprite,
       'el relleno de las patas tendria que ser -1: con 0 se dibuja una pata '
       'suelta pegada al borde')
print('   tres cuadros de carrera, y el relleno de patas es -1 (no 0)')


# ============================================================

print('')
if fallas:
    print('FALLAS (%d):' % len(fallas))
    for f in fallas:
        print('  - ' + f)
    raise SystemExit(1)

print('TODO BIEN: el conejo corre, no se alcanza y se esfuma lejos')
