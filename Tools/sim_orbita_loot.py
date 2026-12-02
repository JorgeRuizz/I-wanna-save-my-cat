# -*- coding: utf-8 -*-
"""
DIAGNOSTICO (no implementa nada): por que el loot orbita al jugador bajo carga.

`PickupBase.Update` mueve cada objeto hacia el jugador a `magnetSpeed` y lo
recoge cuando la distancia baja de `pickupDistance`. Los dos numeros estan en
el prefab y no se tocaron: 22 unidades por segundo y 0.15 de radio.

LA CUENTA QUE EXPLICA TODO. El paso de un cuadro mide `22 * dt`. El radio de
recogida mide 0.15. Si el paso es MAS GRANDE que el radio, el objeto puede
saltar de un lado al otro del jugador sin que ningun cuadro lo encuentre
adentro — y como el iman apunta siempre a la posicion ACTUAL del jugador, al
cuadro siguiente se da vuelta y vuelve a pasarse. Eso es la orbita.

No hace falta lag para que pase: a 60 cuadros por segundo el paso YA mide el
doble que el radio. El lag solo lo agranda y lo vuelve visible.

QUE MIDE ESTE ARCHIVO
  1. A partir de que tasa de cuadros el paso supera el radio de recogida.
  2. Cuantos objetos quedan orbitando en una simulacion directa, por tasa.
  3. Cuanto arreglaria cada alternativa propuesta, sin cambiar el feeling.

NO MODIFICA NADA DEL JUEGO.
"""

import math
import sys

MAGNET_SPEED = 22.0       # PickupBase.magnetSpeed
PICKUP_DISTANCE = 0.15    # PickupBase.pickupDistance

print("=" * 74)
print("DIAGNOSTICO: loot orbitando al jugador")
print("=" * 74)

# ===================================================================
# 1. El umbral.
# ===================================================================
print("")
print("-" * 74)
print("1. El paso de un cuadro contra el radio de recogida")
print("")
print("   %-8s %-12s %-12s %s" % ("fps", "dt", "paso", "paso / radio"))

umbral = None
for fps in (120, 60, 45, 30, 20, 15, 10):
    dt = 1.0 / fps
    paso = MAGNET_SPEED * dt
    razon = paso / PICKUP_DISTANCE

    print("   %-8d %-12.4f %-12.3f x%.1f %s"
          % (fps, dt, paso, razon, "<-- ya se pasa" if razon > 1 and umbral is None else ""))

    if razon > 1 and umbral is None:
        umbral = fps

fps_critico = MAGNET_SPEED / PICKUP_DISTANCE
print("")
print("   El paso iguala al radio a %.0f cuadros por segundo." % fps_critico)
print("   Por encima de eso nunca se pasa; por debajo, siempre puede.")
print("   O sea que a 60 fps el paso ya mide x%.1f el radio." % (MAGNET_SPEED / 60.0 / PICKUP_DISTANCE))

# ===================================================================
# 2. La simulacion directa.
# ===================================================================
print("")
print("-" * 74)
print("2. Objetos que quedan orbitando (100 por tasa, 6 segundos cada uno)")
print("")


def simular(fps, n=100, segundos=6.0, jugador_se_mueve=True, arreglo=None):
    """Devuelve cuantos NO se recogieron en el tiempo dado."""
    dt = 1.0 / fps
    pasos = int(segundos / dt)
    sin_recoger = 0

    for i in range(n):
        ang = 2.0 * math.pi * i / n
        # Arrancan a distancias variadas, dentro del alcance del iman fuerte.
        r = 1.0 + 4.0 * (i % 7) / 6.0
        px, py = r * math.cos(ang), r * math.sin(ang)

        jx, jy = 0.0, 0.0
        recogido = False

        for k in range(pasos):
            if jugador_se_mueve:
                # El jugador camina, que es el caso real.
                jx = 1.6 * math.sin(k * dt * 1.3)
                jy = 1.6 * math.cos(k * dt * 0.9)

            dx, dy = jx - px, jy - py
            d = math.hypot(dx, dy)

            if d <= PICKUP_DISTANCE:
                recogido = True
                break

            paso = MAGNET_SPEED * dt

            if arreglo == 'barrido':
                # ALTERNATIVA A: se mira si el SEGMENTO recorrido paso cerca.
                if d - paso <= PICKUP_DISTANCE:
                    recogido = True
                    break
            elif arreglo == 'tope':
                # ALTERNATIVA B: el paso nunca se pasa de largo.
                paso = min(paso, d)

            px += dx / d * paso
            py += dy / d * paso

            if arreglo == 'tope':
                d2 = math.hypot(jx - px, jy - py)
                if d2 <= PICKUP_DISTANCE:
                    recogido = True
                    break

        if not recogido:
            sin_recoger += 1

    return sin_recoger


print("   %-8s %-14s %-16s %s" % ("fps", "como esta", "con barrido (A)", "con tope (B)"))

peor_actual = 0
for fps in (60, 30, 20, 15, 10):
    actual = simular(fps)
    con_a = simular(fps, arreglo='barrido')
    con_b = simular(fps, arreglo='tope')

    peor_actual = max(peor_actual, actual)

    print("   %-8d %-14s %-16s %s"
          % (fps, "%d / 100" % actual, "%d / 100" % con_a, "%d / 100" % con_b))

print("")
if peor_actual > 0:
    print("   CONFIRMADO: con los numeros actuales hay objetos que no se recogen")
    print("   nunca, y la cantidad crece al bajar la tasa de cuadros.")
else:
    print("   La simulacion NO reproduce el problema: el diagnostico no se sostiene")
    sys.exit(1)

# ===================================================================
# 3. El costo por cuadro.
# ===================================================================
print("")
print("-" * 74)
print("3. Cuanto trabajo hace el loot por cuadro")
print("")

for objetos in (50, 150, 400, 900):
    # Cada objeto: 1 llamada a Update del motor, 1 raiz cuadrada de distancia,
    # 1 normalizacion, 1 escritura de transform. Mas, en CoinPickup, dos
    # escrituras extra por el flote y una por la sombra.
    llamadas = objetos
    escrituras = objetos * 4

    print("   %4d objetos ->  %4d llamadas a Update,  %4d escrituras de transform"
          % (objetos, llamadas, escrituras))

print("")
print("   Las escrituras de transform son lo caro: cada una invalida la")
print("   jerarquia y vuelve a calcular matrices. Con el flote de la moneda")
print("   son CUATRO por objeto por cuadro (quitar flote, mover, poner flote,")
print("   mover sombra) incluso cuando el objeto esta quieto en el piso.")

print("")
print("=" * 74)
print("DIAGNOSTICO COMPLETO - no se modifico codigo, parametros ni comportamiento")
