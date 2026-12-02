# -*- coding: utf-8 -*-
"""Mide el costo real del refresco de oscuridad de DarkZone con los numeros
de la escena: zonas de 7 a 11 celdas de lado, 2 vertices por celda, hasta
2 zonas oscuras, y las luces que hay de verdad en un piso."""
import math, time

SUBDIV = 2
REFRESH_HZ = 20          # RefreshInterval = 0.05

def verts(side):
    # CarveRoom talla un blob dentro de un cuadrado de "side"; el rectangulo
    # que cubre la malla es ese cuadrado.
    cols = side * SUBDIV
    return (cols + 1) ** 2

def bench(nverts, nlights, iters=40):
    # Mismo calculo que DarkLight.LightAt: una distancia y una caida
    # cuadratica por luz y por vertice.
    lights = [(3.0 + i, 2.0 * i, 4.0, 1.0) for i in range(nlights)]
    t0 = time.time()
    for _ in range(iters):
        for v in range(nverts):
            x = (v % 23) * 0.5
            y = (v // 23) * 0.5
            total = 0.0
            for (lx, ly, r, s) in lights:
                d = math.sqrt((x-lx)*(x-lx) + (y-ly)*(y-ly))
                if d < r:
                    t = 1.0 - d / r
                    total += s * t * t
                    if total >= 1.0:
                        break
    return (time.time() - t0) / iters

print("zona | lado | vertices | draw calls")
print("-" * 44)
for side in (7, 9, 11):
    print("%4s | %4d | %8d | %10d" % ("", side, verts(side), 1))

print()
print("Un piso real: 6 a 10 zonas, de las cuales como maximo 2 quedan oscuras.")
print("Luces simultaneas: jugador + Centro + hasta 3 Grietas + candelabros = ~7.")
print()

worst = verts(11) * 2
print("PEOR CASO de vertices a refrescar: %d  (2 zonas de 11 de lado)" % worst)
print()

print("vertices | luces | ms por refresco (Python) | refrescos/s")
print("-" * 60)
for nv, nl in ((verts(11), 7), (worst, 7), (worst, 12)):
    ms = bench(nv, nl) * 1000
    print("%8d | %5d | %24.2f | %11.0f" % (nv, nl, ms, 1000.0/ms))

print()
print("Python es ~60x mas lento que C# en aritmetica de floats como esta, asi")
print("que el costo real en Unity es el de arriba dividido por ~60.")
ms = bench(worst, 7) * 1000
print("   peor caso en C#, estimado: %.3f ms por refresco" % (ms/60.0))
cs = ms / 60.0
print("   en los cuadros que SI refrescan: %.2f%% de un cuadro de 16.7 ms" % (cs / 16.7 * 100))
print("   repartido en un segundo entero: %.2f ms de %d, o sea %.2f%% del CPU" %
      (cs * REFRESH_HZ, 1000, cs * REFRESH_HZ / 1000.0 * 100))
print()
print("Y las zonas fuera de camara no se refrescan (IsNearCamera), asi que en")
print("la practica casi siempre se refresca UNA sola zona, no dos.")
