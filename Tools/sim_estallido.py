# -*- coding: utf-8 -*-
"""
Tarea 5 — simula el estallido de energia al morir (`DeathEnergyBurst` y
`EnergyBurstCoin`).

QUE COMPRUEBA
  1. Que la suma de las monedas expulsadas sea EXACTAMENTE la energia que el
     jugador tenia, ni una unidad de mas ni de menos. Es lo que evita duplicar
     energia y lo que evita regalarle una perdida de mas.
  2. Que `Currency` quede en cero: lo que antes era un numero ahora son
     objetos.
  3. Que la intensidad responda a la dificultad, al azar Y al golpe mortal
     medido contra la vida maxima.
  4. Que las monedas reboten contra las paredes y vayan perdiendo impulso
     hasta frenar — y que frenen siempre, sin quedarse rebotando.
  5. Que las que terminan sobre un hueco o lejos del mapa se pierdan, y que
     las que terminan sobre piso se queden.
  6. Que sin energia guardada no pase nada.

El control del final rebota con el vector entero en vez de por eje, y exige
que una moneda que roza una esquina salga despedida hacia atras.
"""
import math
import random
import sys

# ---------------------------------------------- DeathEnergyBurst
COIN_COUNT = (6, 16)
SPEED_RANGE = (5.0, 11.0)
BOUNCE_DAMPING = 0.45
FRICTION = 9.0
STOP_SPEED = 0.25
LOST_DISTANCE = 40.0
MAX_FLIGHT = 6.0

DT = 1.0 / 60.0

FACIL, NORMAL, DIFICIL = 0, 1, 2
NOMBRE = {FACIL: "Facil", NORMAL: "Normal", DIFICIL: "Dificil"}

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def difficulty_scale(level):
    if level == DIFICIL:
        return 1.35
    if level == FACIL:
        return 0.75
    return 1.0


def lethal_scale(lethal, max_health):
    if max_health <= 0:
        return 1.0
    f = max(0.0, min(1.0, lethal / float(max_health)))
    return 0.8 + (2.0 - 0.8) * f


def spill(total, level, lethal, max_health, rng):
    """`DeathEnergyBurst.Spill`. Devuelve (valores, intensidad)."""
    if total <= 0:
        return [], 0.0

    intensity = (difficulty_scale(level) * lethal_scale(lethal, max_health)
                 * rng.uniform(0.8, 1.25))

    count = int(round(rng.randint(*COIN_COUNT) * intensity))
    count = max(1, min(min(COIN_COUNT[1] * 2, total), count))

    each = total // count
    remainder = total - each * count

    valores = []
    for i in range(count):
        v = each + (remainder if i == 0 else 0)
        if v > 0:
            valores.append(v)

    return valores, intensity


class Mapa(object):
    def __init__(self, paredes, huecos):
        self.paredes = set(paredes)
        self.huecos = set(huecos)

    def celda(self, x, y):
        return (int(math.floor(x)), int(math.floor(y)))

    def blocked(self, x, y):
        return self.celda(x, y) in self.paredes

    def landable(self, x, y):
        c = self.celda(x, y)
        return c not in self.paredes and c not in self.huecos


def volar(mapa, x, y, vx, vy, por_eje=True):
    """`EnergyBurstCoin`. Devuelve (x, y, rebotes, segundos, perdida)."""
    ox, oy = x, y
    rebotes = 0
    t = 0.0

    while True:
        t += DT

        sx, sy = vx * DT, vy * DT

        if por_eje:
            if mapa.blocked(x + sx, y):
                vx = -vx * BOUNCE_DAMPING
                sx = 0.0
                rebotes += 1
            if mapa.blocked(x + sx, y + sy):
                vy = -vy * BOUNCE_DAMPING
                sy = 0.0
                rebotes += 1
        else:
            # El control: rebote con el vector entero.
            if mapa.blocked(x + sx, y + sy):
                vx, vy = -vx * BOUNCE_DAMPING, -vy * BOUNCE_DAMPING
                sx = sy = 0.0
                rebotes += 1

        x += sx
        y += sy

        # Rozamiento (MoveTowards sobre el vector).
        speed = math.hypot(vx, vy)
        nueva = max(0.0, speed - FRICTION * DT)
        if speed > 1e-9:
            vx, vy = vx / speed * nueva, vy / speed * nueva
        else:
            vx = vy = 0.0

        if math.hypot(x - ox, y - oy) > LOST_DISTANCE:
            return x, y, rebotes, t, True

        if math.hypot(vx, vy) <= STOP_SPEED or t >= MAX_FLIGHT:
            return x, y, rebotes, t, not mapa.landable(x, y)


print("=" * 74)
print("Tarea 5 — estallido de energia al morir")
print("=" * 74)

# ===================================================================
# 1, 2 y 6. La cuenta de energia.
# ===================================================================
rng = random.Random(77)
descuadres = 0
pruebas = 0

for total in (1, 7, 50, 333, 1200, 9999):
    for level in (FACIL, NORMAL, DIFICIL):
        for lethal in (1, 5, 40):
            valores, _ = spill(total, level, lethal, 10, rng)
            pruebas += 1
            if sum(valores) != total:
                descuadres += 1

print("")
print("  repartos probados: %d   que no suman la energia original: %d"
      % (pruebas, descuadres))

chequear(descuadres == 0,
         "%d repartos no suman la energia que tenia el jugador: se estaria "
         "duplicando o perdiendo de mas" % descuadres)

vacio, _ = spill(0, NORMAL, 5, 10, rng)
chequear(not vacio, "sin energia guardada igual salieron monedas")
print("  sin energia guardada no sale ninguna moneda   OK")

# ===================================================================
# 3. La intensidad.
# ===================================================================
print("")
print("-" * 74)
print("La intensidad")

fijo = random.Random(1)


def intensidad_media(level, lethal, max_health, n=4000):
    r = random.Random(5)
    return sum(difficulty_scale(level) * lethal_scale(lethal, max_health)
               * r.uniform(0.8, 1.25) for _ in range(n)) / n


print("  %-10s %-14s %-14s" % ("dificultad", "rasguno (1/10)", "mazazo (10/10)"))
for level in (FACIL, NORMAL, DIFICIL):
    suave = intensidad_media(level, 1, 10)
    duro = intensidad_media(level, 10, 10)
    print("  %-10s %-14.2f %-14.2f" % (NOMBRE[level], suave, duro))

    chequear(duro > suave * 1.5,
             "en %s el mazazo (%.2f) casi no supera al rasguno (%.2f): el "
             "danio mortal no influye" % (NOMBRE[level], duro, suave))

chequear(intensidad_media(DIFICIL, 5, 10) > intensidad_media(FACIL, 5, 10),
         "Dificil no estalla mas que Facil")

# El azar tiene que notarse.
r = random.Random(3)
muestras = [difficulty_scale(NORMAL) * lethal_scale(5, 10) * r.uniform(0.8, 1.25)
            for _ in range(5000)]
chequear(max(muestras) > min(muestras) * 1.4,
         "la variacion aleatoria casi no cambia nada")

print("")
print("   dificultad, azar y golpe mortal: los tres mueven la intensidad   OK")

# ===================================================================
# 4 y 5. El vuelo.
# ===================================================================
print("")
print("-" * 74)
print("El vuelo de las monedas")

# Una sala: paredes en el borde, un hueco en el medio.
paredes = [(x, -1) for x in range(-12, 13)] + [(x, 9) for x in range(-12, 13)] \
    + [(-12, y) for y in range(-1, 10)] + [(12, y) for y in range(-1, 10)]
huecos = [(x, y) for x in range(2, 6) for y in range(2, 5)]

mapa = Mapa(paredes, huecos)

rng = random.Random(31)
sin_frenar = 0
dentro_de_pared = 0
rebotaron = 0
perdidas = 0
total_monedas = 0

for _ in range(3000):
    ang = rng.uniform(0, math.tau)
    sp = rng.uniform(*SPEED_RANGE) * rng.uniform(0.8, 1.7)

    x, y, rebotes, t, perdida = volar(mapa, 0.5, 4.5,
                                      math.cos(ang) * sp, math.sin(ang) * sp)

    total_monedas += 1
    if t >= MAX_FLIGHT:
        sin_frenar += 1
    if rebotes:
        rebotaron += 1
    if perdida:
        perdidas += 1
    elif mapa.blocked(x, y):
        dentro_de_pared += 1

print("   monedas: %d   rebotaron: %d (%.0f%%)   perdidas: %d (%.0f%%)"
      % (total_monedas, rebotaron, 100.0 * rebotaron / total_monedas,
         perdidas, 100.0 * perdidas / total_monedas))
print("   que no frenaron a tiempo: %d   que quedaron dentro de una pared: %d"
      % (sin_frenar, dentro_de_pared))

chequear(rebotaron > 0, "ninguna moneda reboto contra una pared")
chequear(perdidas > 0,
         "ninguna moneda se perdio: el hueco no se esta tragando nada")
chequear(perdidas < total_monedas * 0.6,
         "se perdio el %.0f%% de las monedas: el estallido seria un castigo "
         "total" % (100.0 * perdidas / total_monedas))
chequear(sin_frenar == 0,
         "%d monedas seguian volando al tope de %.0f s: no pierden impulso"
         % (sin_frenar, MAX_FLIGHT))
chequear(dentro_de_pared == 0,
         "%d monedas quedaron DENTRO de una pared" % dentro_de_pared)

# El impulso baja en cada rebote.
v = 10.0
serie = []
for _ in range(4):
    v = v * BOUNCE_DAMPING
    serie.append(round(v, 2))

print("   impulso tras cada rebote desde 10: %s" % serie)
chequear(all(serie[i] < serie[i - 1] for i in range(1, len(serie))),
         "el impulso no baja en cada rebote")

# ===================================================================
# Dientes: rebotar con el vector entero.
# ===================================================================
print("")
print("-" * 74)
print("Control: rebote con el vector entero")

# Una moneda rasando una pared vertical: deberia deslizarse, no volver.
pared = Mapa([(3, y) for y in range(0, 9)], [])

x1, y1, _, _, _ = volar(pared, 2.5, 4.5, 6.0, 3.0, por_eje=True)
x2, y2, _, _, _ = volar(pared, 2.5, 4.5, 6.0, 3.0, por_eje=False)

print("   por eje:        avanzo %.2f en Y (se deslizo por la pared)" % (y1 - 4.5))
print("   vector entero:  avanzo %.2f en Y" % (y2 - 4.5))

chequear(y1 - 4.5 > (y2 - 4.5) + 0.05,
         "rebotar por eje no desliza mas que rebotar con el vector entero: "
         "la separacion por ejes no estaria probada")

# ===================================================================
# El estallido tiene que TERMINAR antes de que el juego se pause.
# ===================================================================
print("")
print("-" * 74)
print("El estallido contra la ventana del Game Over")

# `Shop.GameOverPauseDelay`: el menu sale ya y el mundo sigue andando esto.
RETRASO_PAUSA = 2.5

# `DeathEnergyBurst.MinLaunchSpeed` / `MaxLaunchSpeed`.
TOPE_MIN = 5.0
TOPE_MAX = 12.5

# LA INTENSIDAD MULTIPLICA, y esta prueba la ignoraba. La velocidad sorteada
# NO es la velocidad final: se multiplica por `intensity`, que es dificultad x
# lo mortal del golpe x azar. Mis primeros numeros daban por bueno un tope que
# en la practica se pasaba siete veces.
INTENSIDAD_MIN = 0.75 * 0.8 * 0.8          # Facil, rasguño, el azar mas bajo
INTENSIDAD_MAX = 1.35 * 2.0 * 1.25         # Dificil, mazazo, el azar mas alto


def velocidad_real(sorteada, intensidad):
    """Espejo de `DeathEnergyBurst.SpawnCoin`."""
    return max(TOPE_MIN, min(TOPE_MAX, sorteada * intensidad))


print("")
print("   la intensidad va de %.2f a %.2f (multiplica por %.1f)"
      % (INTENSIDAD_MIN, INTENSIDAD_MAX, INTENSIDAD_MAX / INTENSIDAD_MIN))

# El peor caso de verdad: lo mas rapido que se puede sortear, en la muerte mas
# violenta posible.
peor_velocidad = velocidad_real(SPEED_RANGE[1], INTENSIDAD_MAX)
menor_velocidad = velocidad_real(SPEED_RANGE[0], INTENSIDAD_MIN)

peor_tiempo = peor_velocidad / FRICTION
peor_distancia = peor_velocidad ** 2 / (2.0 * FRICTION)

menor_tiempo = menor_velocidad / FRICTION
menor_distancia = menor_velocidad ** 2 / (2.0 * FRICTION)

print("")
print("   la mas lenta: %.2f u/s  ->  %.2f celdas en %.2fs"
      % (menor_velocidad, menor_distancia, menor_tiempo))
print("   la mas rapida: %.2f u/s  ->  %.2f celdas en %.2fs"
      % (peor_velocidad, peor_distancia, peor_tiempo))
print("   el juego se pausa a los %.2fs" % RETRASO_PAUSA)

chequear(peor_tiempo < RETRASO_PAUSA,
         "la moneda mas rapida tarda %.2fs en frenar y el juego se pausa a los "
         "%.2fs: quedaria congelada en el aire" % (peor_tiempo, RETRASO_PAUSA))

# Con margen de sobra, no al filo.
chequear(peor_tiempo < RETRASO_PAUSA * 0.6,
         "la moneda mas rapida frena a los %.2fs, demasiado cerca de la pausa "
         "en %.2fs" % (peor_tiempo, RETRASO_PAUSA))

# Ninguna puede gotear: el encargo pide que TODAS salgan disparadas.
chequear(menor_distancia > 1.0,
         "la moneda mas lenta recorre %.2f celdas: se lee como soltada, no "
         "como expulsada" % menor_distancia)

# Pero tiene que haber abanico: si todas llegaran igual de lejos, el monton no
# se abre.
chequear(peor_distancia > menor_distancia * 3.0,
         "entre la mas lenta (%.2f) y la mas rapida (%.2f) casi no hay "
         "diferencia: el estallido no se abriria"
         % (menor_distancia, peor_distancia))

print("")
print("   todas frenan antes de la pausa, ninguna gotea, y hay abanico   OK")

# CONTROL A: sin topes, que es lo que habia. La intensidad llevaba la
# velocidad a 37 y la moneda seguia rodando mucho despues de la pausa.
sin_tope = SPEED_RANGE[1] * INTENSIDAD_MAX
tiempo_sin_tope = sin_tope / FRICTION

chequear(tiempo_sin_tope > RETRASO_PAUSA,
         "el control no reproduce el problema: sin topes la moneda mas rapida "
         "tendria que seguir rodando al pausarse (sale a %.1f y tarda %.2fs)"
         % (sin_tope, tiempo_sin_tope))

print("   sin topes salia a %.1f u/s y tardaba %.2fs: se congelaba en el aire   OK (control)"
      % (sin_tope, tiempo_sin_tope))

# CONTROL B: el rozamiento viejo, con la velocidad ya topada.
FRICCION_VIEJA = 4.5
tiempo_viejo = peor_velocidad / FRICCION_VIEJA

chequear(tiempo_viejo > RETRASO_PAUSA,
         "el control no reproduce el problema: con rozamiento 4.5 la moneda "
         "mas rapida tendria que seguir rodando al pausarse (tarda %.2fs)"
         % tiempo_viejo)

print("   con el rozamiento viejo tardaba %.2fs: seguia rodando al pausarse   OK (control)"
      % tiempo_viejo)

# CONTROL C: el minimo viejo goteaba.
VELOCIDAD_VIEJA_MIN = 2.5
goteo = (VELOCIDAD_VIEJA_MIN * INTENSIDAD_MIN) ** 2 / (2.0 * FRICTION)

chequear(goteo < 0.3,
         "el control no reproduce el problema: con 2.5 de minimo y la "
         "intensidad mas baja, la moneda tendria que apenas moverse (recorre "
         "%.2f)" % goteo)

print("   con 2.5 de minimo, en Facil y de un rasguño, recorria %.2f celdas   OK (control)"
      % goteo)

# ===================================================================
# El esparcido cancelado no puede volver a encenderse.
# ===================================================================
print("")
print("-" * 74)
print("El esparcido cancelado")


class Moneda(object):
    """El ciclo de vida de una moneda del estallido, en orden real:
    Instantiate corre Awake, el estallido cancela, y Start llega al final del
    cuadro."""

    def __init__(self, cancel_pegajoso):
        self.cancel_pegajoso = cancel_pegajoso
        self.esparciendo = False
        self.cancelado = False
        self.busco_destino = False

    def cancelar(self):
        self.esparciendo = False
        self.cancelado = True

    def start(self):
        if self.cancel_pegajoso and self.cancelado:
            return
        self.busco_destino = True        # ResolveScatterTarget
        self.esparciendo = True


buena = Moneda(cancel_pegajoso=True)
buena.cancelar()
buena.start()

chequear(not buena.esparciendo,
         "el esparcido volvio a encenderse en Start pese a estar cancelado")
chequear(not buena.busco_destino,
         "se calculo el destino del esparcido de una moneda que no lo usa")

print("   cancelado antes de Start, sigue cancelado   OK")

mala = Moneda(cancel_pegajoso=False)
mala.cancelar()
mala.start()

chequear_control = chequear
chequear(mala.esparciendo and mala.busco_destino,
         "el control no reproduce el bug: sin cancelacion pegajosa, Start "
         "tendria que volver a encender el esparcido")

print("   sin cancelacion pegajosa, Start lo reencendia   OK (control)")
print("   (por eso las monedas 'buscaban posicion': dos sistemas moviendolas)")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - la cuenta cierra, rebotan, frenan y algunas se pierden")
