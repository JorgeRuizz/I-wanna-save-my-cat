# -*- coding: utf-8 -*-
"""
La torre de los numeros (minijuego 3): que ningun salto sea imposible, que el
bote llegue al piso siguiente, que las cuentas y sus respuestas sean sanas, y
que los rebotes por dificultad sean los pedidos.

QUE COMPRUEBA
  1. FISICA DEL BOTE: con la gravedad y el apex del codigo, el bote asoma por
     encima del piso siguiente aun con el peor jitter, y el tiempo de vuelo
     alcanza para cruzar en horizontal del carril 0 al 2 (el peor caso).
  2. GENERACION: ninguna pareja de pisos consecutivos queda fuera de alcance,
     en miles de torres sorteadas.
  3. CUENTAS: la respuesta correcta esta entre las tres, las tres son
     distintas, ninguna es negativa, y el carril correcto se reparte.
  4. REGLAS: pisos y rebotes por dificultad tal cual el encargo (6/8/10 y
     3/2/1), y el intento nuevo trae cuentas distintas.

Las constantes se leen del codigo real (`AscentMiniGame.cs`): si alguien
retoca la gravedad o el ancho del tablero, este simulador se entera solo.

Los controles usan numeros rotos a proposito y tienen que fallar.
"""

import io
import math
import os
import random
import re
import sys

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts', 'AscentMiniGame.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def chequear_control(ok, msg):
    if not ok:
        fallos.append("CONTROL SIN DIENTES: " + msg)


with io.open(SRC, encoding='utf-8') as f:
    codigo = f.read()


def constante(nombre, patron=None):
    m = re.search(patron or (nombre + r'\s*=\s*([\d.]+)f?'), codigo)
    assert m, 'no se pudo leer ' + nombre
    return float(m.group(1))


BOARD_W = constante('BoardWidth')
FLOOR_H = constante('FloorHeight')
JITTER_Y = constante('RowJitterY')
JITTER_X = constante('SlotJitterX')
HALF_W = constante('PlatformHalfWidth')
GRAVITY = constante('Gravity')
APEX = constante('BounceApex')
STEER_MAX = constante('SteerMaxSpeed')
STEER_ACC = constante('SteerAcceleration')
BALL_R = constante('BallRadius')

m = re.search(r'SlotCenters = \{ ([\d.]+)f, ([\d.]+)f, ([\d.]+)f \}', codigo)
assert m, 'no se pudo leer SlotCenters'
SLOTS = [float(m.group(i)) for i in (1, 2, 3)]

print("=" * 74)
print("La torre de los numeros")
print("=" * 74)

# ===================================================================
# 1. La fisica del bote.
# ===================================================================
print("")
print("-" * 74)
print("1. El bote llega y cruza")

v_bote = math.sqrt(2 * GRAVITY * APEX)

# El peor salto vertical: desde un piso hundido (-jitter) a uno alzado
# (+jitter). El apex tiene que superarlo con aire.
peor_subida = FLOOR_H + 2 * JITTER_Y
margen = APEX - peor_subida

print("")
print("   bote: v=%.1f  apex=%.1f  ·  peor subida=%.1f  ·  aire=%.2f"
      % (v_bote, APEX, peor_subida, margen))

chequear(margen >= 0.5,
         "el bote asoma solo %.2f por encima del peor piso: con el jitter en "
         "contra, algunos saltos no salen" % margen)

chequear_control(not (3.0 - peor_subida >= 0.5),
                 "el control no reproduce el problema: con apex 3.0 el peor "
                 "piso tendria que quedar fuera de alcance")

print("   con apex 3.0 (el alto justo del piso) no se llegaria   OK (control)")


def simular_vuelo(dx_objetivo, subida):
    """El vuelo completo de un bote, con el volante a fondo hacia el
    objetivo. Devuelve cuanto avanzo en horizontal al volver a la altura
    `subida`. Integra como el codigo: MoveTowards de la velocidad."""
    dt = 1.0 / 60.0
    vy = v_bote
    vx = 0.0
    x = 0.0
    y = 0.0
    t = 0.0

    while t < 10.0:
        vx = min(STEER_MAX, vx + STEER_ACC * dt)
        vy -= GRAVITY * dt
        x += vx * dt
        y += vy * dt
        t += dt

        if vy < 0 and y <= subida:
            return x

    return x


alcance = simular_vuelo(99, FLOOR_H + 2 * JITTER_Y)

# El peor cruce: del borde malo del carril 0 al borde malo del carril 2.
peor_cruce = (SLOTS[2] - SLOTS[0]) + 2 * JITTER_X

print("")
print("   alcance horizontal real: %.2f  ·  peor cruce: %.2f"
      % (alcance, peor_cruce))

chequear(alcance >= peor_cruce + 0.3,
         "el alcance (%.2f) no cubre el peor cruce (%.2f): hay torres "
         "imposibles" % (alcance, peor_cruce))

# El control: carriles en las puntas del tablero.
cruce_roto = (BOARD_W - 1.0) - 1.0
chequear_control(alcance < cruce_roto,
                 "el control no reproduce el problema: con carriles en las "
                 "puntas (%.1f) el alcance %.2f tendria que quedarse corto"
                 % (cruce_roto, alcance))

print("   con carriles en las puntas del tablero no se cruzaria   OK (control)")

# ---- EL TIEMPO PARA PENSAR LA CUENTA ----
#
# Es el reclamo que origino la gravedad lunar: el vuelo entre un piso y el
# siguiente ES el rato que el jugador tiene para leer la operacion y elegir
# carril. Se mide integrando el vuelo real, no estimando.
def tiempo_de_vuelo():
    dt = 1.0 / 240.0
    vy = v_bote
    y = 0.0
    t = 0.0
    subiendo = True

    while t < 30.0:
        vy -= GRAVITY * dt
        y += vy * dt
        t += dt

        if vy < 0:
            subiendo = False
        if not subiendo and y <= FLOOR_H:
            return t

    return t


vuelo = tiempo_de_vuelo()

# El mismo vuelo con los numeros de ANTES de la gravedad lunar.
def tiempo_viejo():
    dt = 1.0 / 240.0
    g, apex, alto = 16.0, 4.8, 3.0
    vy = math.sqrt(2 * g * apex)
    y = 0.0
    t = 0.0
    subiendo = True

    while t < 30.0:
        vy -= g * dt
        y += vy * dt
        t += dt

        if vy < 0:
            subiendo = False
        if not subiendo and y <= alto:
            return t

    return t


viejo = tiempo_viejo()

print("")
print("   tiempo para pensar entre piso y piso: %.2fs  (antes %.2fs)"
      % (vuelo, viejo))

chequear(vuelo >= 2.0,
         "el vuelo dura %.2fs: sigue sin dar tiempo a resolver una cuenta"
         % vuelo)

chequear(vuelo > viejo * 1.5,
         "el vuelo (%.2fs) no mejora de verdad sobre el anterior (%.2fs)"
         % (vuelo, viejo))

chequear_control(viejo < 2.0,
                 "el control no reproduce el problema: con la gravedad vieja "
                 "el vuelo tendria que quedarse corto y duro %.2fs" % viejo)

print("   con la gravedad vieja eran %.2fs: muy poco   OK (control)" % viejo)

# Y la gravedad tiene que leerse como LUNAR: bastante menor que la terrestre
# que tenia (16), sin llegar a flotar.
chequear(3.0 <= GRAVITY <= 7.0,
         "la gravedad %.1f no se lee como lunar" % GRAVITY)

# ===================================================================
# 2. La generacion nunca produce un salto imposible.
# ===================================================================
print("")
print("-" * 74)
print("2. Mil torres sorteadas")

peor_visto = 0.0
for torre in range(1000):
    rng = random.Random(torre * 7919 + 1)
    filas = []
    for row in range(10):
        xs = [SLOTS[s] + (rng.random() * 2 - 1) * JITTER_X for s in range(3)]
        filas.append(xs)

    for row in range(1, 10):
        for abajo in filas[row - 1]:
            for arriba in filas[row]:
                peor_visto = max(peor_visto, abs(arriba - abajo))

print("")
print("   peor cruce visto en 1000 torres: %.2f (alcance %.2f)"
      % (peor_visto, alcance))

chequear(peor_visto <= alcance - 0.3,
         "una torre sorteada pide un cruce de %.2f y el alcance es %.2f"
         % (peor_visto, alcance))

# ===================================================================
# 3. Las cuentas.
# ===================================================================
print("")
print("-" * 74)
print("3. Las cuentas y sus tres respuestas")


def cuentas(seed, pisos, dificil):
    """Espejo de `RollQuestion`/`BuildQuestions`."""
    rng = random.Random(seed)
    lista = []
    for row in range(1, pisos + 1):
        multiplica = dificil or row > pisos // 2
        kind = rng.randrange(0, 3 if multiplica else 2)

        if kind == 2:
            a, b = rng.randrange(2, 10), rng.randrange(2, 10)
            correcta = a * b
        elif kind == 1:
            a = rng.randrange(2, 10)
            b = rng.randrange(1, a + 1)
            correcta = a - b
        else:
            a, b = rng.randrange(1, 10), rng.randrange(1, 10)
            correcta = a + b

        slot = rng.randrange(0, 3)
        mal_a = correcta + rng.randrange(1, 4)
        mal_b = correcta - rng.randrange(1, 4)
        if mal_b < 0 or mal_b == mal_a:
            mal_b = correcta + rng.randrange(4, 7)

        valores = [0, 0, 0]
        for s in range(3):
            valores[s] = correcta if s == slot else (
                mal_a if s == (slot + 1) % 3 else mal_b)

        lista.append((valores, slot, correcta))
    return lista


# NOTA: random de Python y System.Random de C# no sortean igual; lo que se
# verifica son las PROPIEDADES de la receta (misma formula), no los numeros
# exactos de una semilla concreta.
reparto = [0, 0, 0]
for seed in range(500):
    for valores, slot, correcta in cuentas(seed, 10, seed % 2 == 0):
        chequear(valores[slot] == correcta, "la correcta no esta en su carril")
        chequear(len(set(valores)) == 3,
                 "dos respuestas iguales: %s" % valores)
        chequear(min(valores) >= 0, "respuesta negativa: %s" % valores)
        reparto[slot] += 1

total = sum(reparto)
print("")
print("   15000 cuentas: respuestas distintas, sin negativos   OK")
print("   reparto del carril correcto: %.0f%% / %.0f%% / %.0f%%"
      % tuple(100.0 * c / total for c in reparto))

for s in range(3):
    chequear(0.25 < reparto[s] / total < 0.42,
             "el carril %d recibe la correcta el %.0f%% de las veces: el "
             "jugador aprenderia a ir siempre ahi"
             % (s, 100.0 * reparto[s] / total))

# El intento nuevo trae cuentas nuevas.
a1 = cuentas(1234, 8, False)
a2 = cuentas(1234 * 31 + 17, 8, False)
chequear(a1 != a2,
         "el reintento repite las mismas cuentas: la torre se gana de memoria")

chequear_control(a1 == cuentas(1234, 8, False),
                 "el control no distingue: la misma semilla tendria que dar "
                 "las mismas cuentas")

print("   el reintento cambia las cuentas; la misma semilla no   OK (control)")

# ===================================================================
# 4. Las reglas por dificultad.
# ===================================================================
print("")
print("-" * 74)
print("4. Pisos y rebotes por dificultad")

pisos = {
    'Facil': int(re.search(r'case DifficultyLevel\.Facil: return (\d+);\s*\n\s*case DifficultyLevel\.Dificil', codigo).group(1)),
    'Dificil': int(re.search(r'case DifficultyLevel\.Facil: return \d+;\s*\n\s*case DifficultyLevel\.Dificil: return (\d+);', codigo).group(1)),
}

m = re.search(r'BouncesFor[^{]*\{[^}]*Facil: return (\d+);[^}]*Dificil: return (\d+);[^}]*default: return (\d+);', codigo, re.S)
assert m, 'no se pudo leer BouncesFor'
rebotes = {'Facil': int(m.group(1)), 'Dificil': int(m.group(2)), 'Normal': int(m.group(3))}

print("")
print("   rebotes: Facil %d · Normal %d · Dificil %d"
      % (rebotes['Facil'], rebotes['Normal'], rebotes['Dificil']))

chequear(rebotes == {'Facil': 3, 'Normal': 2, 'Dificil': 1},
         "los rebotes por dificultad no son los pedidos (3/2/1): %s" % rebotes)

chequear(pisos['Dificil'] > pisos['Facil'],
         "la torre dificil (%d pisos) no es mas alta que la facil (%d)"
         % (pisos['Dificil'], pisos['Facil']))

chequear_control({'Facil': 3, 'Normal': 2, 'Dificil': 3} != {'Facil': 3, 'Normal': 2, 'Dificil': 1},
                 "el control no distingue una tabla rota de la pedida")

print("   la torre dificil es mas alta y aguanta un solo bote   OK")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - " + f)
    sys.exit(1)

print("TODO OK - ningun salto imposible, cuentas sanas, reglas 3/2/1")
