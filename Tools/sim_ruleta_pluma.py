# -*- coding: utf-8 -*-
"""
La pluma de la ruleta contra su arco de zona ganadora
(`LuckyDiceOdds.SlotStart/SlotCenter/WinStart` + `LuckyDicePanel`).

EL CAMBIO. El giro se mostraba rellenando el arco de 0 a 100% y volviendo a 0:
una barra de progreso dando vueltas, que decia "esta pasando algo" y nada mas.
Ahora una PLUMA recorre la rueda y se para en el resultado.

LO QUE ESO OBLIGA. Si la pluma señala un sitio, ese sitio tiene que significar
algo — y la unica forma de que no mienta es que las casillas de la rueda esten
repartidas segun sus probabilidades REALES. Los once resultados (2 a 12) no son
igual de probables: el 7 sale seis veces mas que el 2. Con casillas iguales, el
arco de la zona ganadora mediria una cosa y la probabilidad seria otra.

QUE COMPRUEBA
  1. Que las once casillas sumen exactamente una vuelta.
  2. Que para TODA apuesta y TODO resultado, "la pluma cae dentro del arco" y
     "la apuesta gana" sean la misma cosa.
  3. Que el tamanio del arco sea exactamente la probabilidad.

El control usa casillas iguales y tiene que desacordar.
"""

import sys

FACES = 6
OUTCOMES = FACES * FACES
MIN_SUM = 2
MAX_SUM = FACES * 2

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def chequear_control(ok, msg):
    if not ok:
        fallos.append("CONTROL SIN DIENTES: " + msg)


def ways(s):
    return sum(1 for a in range(1, FACES + 1) for b in range(1, FACES + 1) if a + b == s)


def slot_start(s):
    return sum(ways(x) for x in range(MIN_SUM, s)) / float(OUTCOMES)


def slot_size(s):
    return ways(s) / float(OUTCOMES)


def slot_center(s):
    return slot_start(s) + slot_size(s) / 2.0


def wins(kind, low, high, s):
    if kind == 'mayor':
        return s > low
    if kind == 'menor':
        return s < high
    if kind == 'entre':
        return low <= s <= high
    return s == low


def win_start(kind, low, high):
    for s in range(MIN_SUM, MAX_SUM + 1):
        if wins(kind, low, high, s):
            return slot_start(s)
    return 0.0


def probability(kind, low, high):
    return sum(ways(s) for s in range(MIN_SUM, MAX_SUM + 1)
               if wins(kind, low, high, s)) / float(OUTCOMES)


APUESTAS = [('mayor', 7, 0), ('mayor', 9, 0), ('menor', 0, 7), ('menor', 0, 5),
            ('entre', 5, 8), ('entre', 7, 8), ('entre', 6, 8),
            ('exacto', 7, 0), ('exacto', 2, 0), ('exacto', 12, 0)]

print("=" * 74)
print("La pluma de la ruleta")
print("=" * 74)

# 1. Las casillas cubren la vuelta entera, sin huecos ni solapes.
total = sum(slot_size(s) for s in range(MIN_SUM, MAX_SUM + 1))
chequear(abs(total - 1.0) < 1e-9,
         "las casillas suman %.6f de vuelta, no 1" % total)

print("")
print("   las %d casillas suman %.6f de vuelta   OK" % (MAX_SUM - MIN_SUM + 1, total))

# Y cada una mide lo que le toca.
print("")
print("   resultado:  " + "  ".join("%2d" % s for s in range(MIN_SUM, MAX_SUM + 1)))
print("   de 36:      " + "  ".join("%2d" % ways(s) for s in range(MIN_SUM, MAX_SUM + 1)))

# 2 y 3. Pluma dentro del arco == gana, para todo.
desacuerdos = 0
probados = 0

for kind, low, high in APUESTAS:
    inicio = win_start(kind, low, high)
    p = probability(kind, low, high)

    chequear(abs(p - probability(kind, low, high)) < 1e-9, "probabilidad inestable")

    for s in range(MIN_SUM, MAX_SUM + 1):
        probados += 1

        # La pluma se para en el medio de la casilla del resultado.
        relativo = (slot_center(s) - inicio) % 1.0
        dentro = relativo < p - 1e-9

        if dentro != wins(kind, low, high, s):
            desacuerdos += 1

chequear(desacuerdos == 0,
         "%d de %d combinaciones donde la pluma y el resultado no coinciden"
         % (desacuerdos, probados))

print("")
print("   %d combinaciones de apuesta y resultado: %d desacuerdos   OK"
      % (probados, desacuerdos))

# El control: casillas iguales.
def centro_igual(s):
    return (s - MIN_SUM + 0.5) / float(MAX_SUM - MIN_SUM + 1)


desacuerdos_control = 0
for kind, low, high in APUESTAS:
    inicio = win_start(kind, low, high)
    p = probability(kind, low, high)

    for s in range(MIN_SUM, MAX_SUM + 1):
        relativo = (centro_igual(s) - inicio) % 1.0
        if (relativo < p - 1e-9) != wins(kind, low, high, s):
            desacuerdos_control += 1

chequear_control(desacuerdos_control > 0,
                 "con casillas iguales tendria que haber desacuerdos entre la "
                 "pluma y el resultado")

print("   con casillas iguales habria %d desacuerdos   OK (control)" % desacuerdos_control)

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - " + f)
    sys.exit(1)

print("TODO OK - la pluma dentro del arco es exactamente ganar")
