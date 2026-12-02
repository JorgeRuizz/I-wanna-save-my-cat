# -*- coding: utf-8 -*-
"""
Tarea 7 — simula las recompensas con semilla persistente (`MiniGameRewards`).

QUE COMPRUEBA
  1. Que el total de unidades salga de la dificultad: 1 en Facil, 2 en Normal,
     3 en Dificil, y nunca mas de tres.
  2. Que con tres unidades aparezcan los TRES repartos pedidos: 3 habilidades
     distintas, 2+1, y 3 de la misma.
  3. Que el resultado se sortee UNA sola vez: reiniciar, cambiar de
     dificultad, salir y recargar devuelven exactamente lo mismo.
  4. Que cada minijuego conserve el suyo y no pise el de otro, ni entre
     numeros ni entre pisos.
  5. Que el texto guardado se lea de vuelta identico (ida y vuelta).
  6. Que lo que muestra el libro sea lo mismo que se entrega: las dos cosas
     salen de la misma llamada.

El control cambia la dificultad SIN guardar el resultado y exige que las
recompensas se regeneren — que es justo lo que el encargo prohibe.
"""
import random
import sys

FACIL, NORMAL, DIFICIL = 0, 1, 2
NOMBRE = {FACIL: "Facil", NORMAL: "Normal", DIFICIL: "Dificil"}

REPEAT_CHANCE = 0.4
POOL = list(range(14))          # 14 habilidades, como el pool del juego

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def units_for(level):
    if level == DIFICIL:
        return 3
    if level == FACIL:
        return 1
    return 2


def roll(level, seed):
    """`MiniGameRewards.Roll`, con generador propio sembrado."""
    rng = random.Random(seed)
    unidades = []

    for _ in range(units_for(level)):
        if unidades and rng.random() < REPEAT_CHANCE:
            pick = unidades[rng.randrange(len(unidades))]
        else:
            pick = POOL[rng.randrange(len(POOL))]
        unidades.append(pick)

    return unidades


def group(unidades):
    entries = []
    for u in unidades:
        for e in entries:
            if e[0] == u:
                e[1] += 1
                break
        else:
            entries.append([u, 1])
    return [tuple(e) for e in entries]


class Registro(object):
    """`MiniGameRewards` con su cache y su texto guardado."""

    def __init__(self, guardar=True):
        self.cache = {}
        self.texto = ""
        self.guardar = guardar
        self.sorteos = 0

    def for_game(self, floor, game, level, rng):
        key = (floor, game)
        if key not in self.cache or not self.guardar:
            seed = rng.randrange(1, 2 ** 31 - 1)
            self.cache[key] = (seed, roll(level, seed))
            self.sorteos += 1
            self.save()
        return group(self.cache[key][1])

    def save(self):
        self.texto = ";".join(
            "%d:%d:%d:%s" % (f, g, seed, ",".join(str(u) for u in units))
            for (f, g), (seed, units) in sorted(self.cache.items()))

    def load(self, texto):
        self.cache = {}
        self.texto = texto
        for chunk in texto.split(";"):
            if not chunk:
                continue
            parts = chunk.split(":")
            if len(parts) < 4:
                continue
            f, g, seed = int(parts[0]), int(parts[1]), int(parts[2])
            units = [int(x) for x in parts[3].split(",") if x]
            self.cache[(f, g)] = (seed, units)


print("=" * 74)
print("Tarea 7 — recompensas con semilla persistente")
print("=" * 74)

# ===================================================================
# 1 y 2. Cantidad y repartos.
# ===================================================================
print("")
print("  %-10s %-10s %s" % ("dificultad", "unidades", "repartos vistos"))

for level in (FACIL, NORMAL, DIFICIL):
    rng = random.Random(100 + level)
    formas = {}
    peor = 0

    for _ in range(20000):
        unidades = roll(level, rng.randrange(1, 2 ** 31 - 1))
        peor = max(peor, len(unidades))

        firma = tuple(sorted((n for _, n in group(unidades)), reverse=True))
        formas[firma] = formas.get(firma, 0) + 1

    detalle = "  ".join("%s:%.0f%%" % ("+".join(str(x) for x in f),
                                       100.0 * c / 20000)
                        for f, c in sorted(formas.items()))

    print("  %-10s %-10d %s" % (NOMBRE[level], peor, detalle))

    chequear(peor == units_for(level),
             "%s reparte %d unidades y deberia repartir %d"
             % (NOMBRE[level], peor, units_for(level)))
    chequear(peor <= 3, "%s reparte %d unidades, mas del tope de 3"
             % (NOMBRE[level], peor))

# Los tres repartos del encargo, con tres unidades.
rng = random.Random(7)
formas = set()
for _ in range(20000):
    formas.add(tuple(sorted((n for _, n in group(roll(DIFICIL, rng.randrange(1, 2**31 - 1)))),
                            reverse=True)))

print("")
print("   con 3 unidades salen los repartos: %s"
      % sorted("+".join(str(x) for x in f) for f in formas))

for esperado in ((1, 1, 1), (2, 1), (3,)):
    chequear(esperado in formas,
             "nunca salio el reparto %s, que el encargo pide expresamente"
             % "+".join(str(x) for x in esperado))

# ===================================================================
# 3. Se sortea una sola vez.
# ===================================================================
print("")
print("-" * 74)
print("Persistencia")

rng = random.Random(42)
reg = Registro()

primero = reg.for_game(1, 0, NORMAL, rng)

# Reintentar.
chequear(reg.for_game(1, 0, NORMAL, rng) == primero, "reintentar cambio el premio")

# Cambiar de dificultad, las dos direcciones.
chequear(reg.for_game(1, 0, DIFICIL, rng) == primero,
         "subir la dificultad regenero las recompensas")
chequear(reg.for_game(1, 0, FACIL, rng) == primero,
         "bajar la dificultad regenero las recompensas")

# Salir y volver (el cache sigue).
chequear(reg.for_game(1, 0, NORMAL, rng) == primero, "salir y volver lo cambio")

# Cerrar la partida y cargarla: se reconstruye del texto.
otro = Registro()
otro.load(reg.texto)
chequear(group(otro.cache[(1, 0)][1]) == primero,
         "al recargar la partida el premio cambio")

chequear(reg.sorteos == 1,
         "se sorteo %d veces y deberia ser una sola" % reg.sorteos)

print("   reintentar, cambiar dificultad (arriba y abajo), salir y recargar:")
print("   siempre el mismo premio, y un solo sorteo   OK")

# ===================================================================
# 4. Cada minijuego el suyo.
# ===================================================================
print("")
print("-" * 74)

rng = random.Random(11)
reg = Registro()

a = reg.for_game(1, 0, NORMAL, rng)
b = reg.for_game(1, 1, NORMAL, rng)
c = reg.for_game(2, 0, NORMAL, rng)

chequear(reg.for_game(1, 0, NORMAL, rng) == a,
         "abrir el minijuego 1 piso 1 cambio el del minijuego 0")
chequear(reg.for_game(1, 1, NORMAL, rng) == b, "el minijuego 1 se piso")
chequear(reg.for_game(2, 0, NORMAL, rng) == c, "el del piso 2 se piso")

chequear(len(reg.cache) == 3, "se guardaron %d planes y deberian ser 3"
         % len(reg.cache))

print("   tres minijuegos, tres resultados, ninguno pisa al otro   OK")

# ===================================================================
# 5. Ida y vuelta del texto.
# ===================================================================
rng = random.Random(3)
reg = Registro()
for f in range(1, 4):
    for g in range(3):
        reg.for_game(f, g, (f + g) % 3, rng)

copia = Registro()
copia.load(reg.texto)
copia.save()

chequear(copia.texto == reg.texto,
         "el texto guardado no sobrevive la ida y vuelta:\n   %s\n   %s"
         % (reg.texto[:70], copia.texto[:70]))

print("   9 minijuegos guardados y releidos: texto identico   OK")

# ===================================================================
# 6. El libro y la entrega.
# ===================================================================
print("")
print("-" * 74)

rng = random.Random(8)
reg = Registro()

mostrado = reg.for_game(1, 0, DIFICIL, rng)      # lo que ve el libro
entregado = reg.for_game(1, 0, FACIL, rng)       # lo que se entrega al ganar

chequear(mostrado == entregado,
         "el libro muestra %s y se entrega %s" % (mostrado, entregado))

unidades = sum(n for _, n in entregado)
print("   el libro muestra %s y se entrega lo mismo (%d unidades)   OK"
      % (["x%d" % n for _, n in mostrado], unidades))

# ===================================================================
# Dientes: sin guardar el resultado.
# ===================================================================
print("")
print("-" * 74)
print("Control: sin guardar el resultado")

rng = random.Random(42)
malo = Registro(guardar=False)

uno = malo.for_game(1, 0, NORMAL, rng)
dos = malo.for_game(1, 0, DIFICIL, rng)

print("   antes de cambiar dificultad: %s" % ["x%d" % n for _, n in uno])
print("   despues:                     %s" % ["x%d" % n for _, n in dos])

chequear(uno != dos,
         "el control no reproduce el problema: sin guardar tambien salio lo "
         "mismo, asi que la prueba de persistencia no probaria nada")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - hasta 3 unidades, sorteadas una vez y guardadas por minijuego")
