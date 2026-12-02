# -*- coding: utf-8 -*-
w = [30,30,22,13,5]
t = sum(w)
print("pesos de carretes:", w, " suma =", t)
print()
print("carretes | probabilidad | una vez cada")
for i,x in enumerate(w):
    p = x/float(t)
    print("%8d | %11.1f%% | %.1f caceras terminadas" % (i+1, p*100, 1/p))
ev = sum((i+1)*x for i,x in enumerate(w))/float(t)
print()
print("promedio de carretes por caceria: %.2f" % ev)
print("premios esperados por PARTIDA de 7 pisos, con 33%% de partidas con huevos:")
print("   %.2f  (si se completan las 7 caceras)" % (0.33*7*ev))
