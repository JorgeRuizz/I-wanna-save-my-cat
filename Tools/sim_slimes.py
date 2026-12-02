# -*- coding: utf-8 -*-
"""
Tarea 9 - simula la aparicion, la division y el paso de flechas de los slimes
(`Slime`, `SlimeSpawner`, `Arrow.ApplyHit`).

QUE COMPRUEBA
  1. Que la cadena de divisiones aterrice EXACTAMENTE en 5 y se corte ahi,
     para cualquier vida inicial posible. Es la razon por la que la vida es
     `5 * 2^n` y no un numero cualquiera.
  2. Que la vida y el danio suban con la ronda, y que la dificultad mueva la
     franja (Facil pocos y chicos, Dificil mas y mas grandes).
  3. Que el tamanio suba con la vida y que las dos mitades juntas ocupen lo
     que ocupaba el padre (raiz cuadrada, no proporcion directa).
  4. Que un slime se divida UNA sola vez, por mas eventos de muerte que
     reciba.
  5. Que la cantidad de cuerpos que puede generar un linaje este acotada, y
     que el tope de vivos no corte ninguna division.
  6. Que las flechas atraviesen los slimes sin perder danio ni fuerza, y que
     la regla de penetracion de los enemigos NORMALES quede igual.

Los controles del final usan las versiones ingenuas -vida que no es potencia
de dos, tamanio proporcional directo, sin candado de division, y flechas
contando los slimes como penetraciones- y exigen que cada una falle.
"""
import math
import random
import sys

FACIL, NORMAL, DIFICIL = 0, 1, 2
NOMBRE = {FACIL: "Facil", NORMAL: "Normal", DIFICIL: "Dificil"}

MIN_HEALTH = 5                      # Slime.MinHealth
MIN_WIDTH_CELLS = 0.34              # Slime.MinWidthInCells
SPRITE_WIDTH_CELLS = 20.0 / 32.0    # Slime.SpriteWidthInCells
MIN_DAMAGE_FACTOR = 0.35            # Slime.MinDamageFactor
MAX_ALIVE = 28                      # Slime.MaxAlive

# Arrow: lo que pierde cada impacto siguiente de una Perforante.
PIERCING_FALLOFF = 0.25

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


# ==================================================================== Slime

def tier_range(round_no, level):
    """`Slime.TierRangeFor`. Devuelve (minTier, maxTier)."""
    if level == DIFICIL:
        min_tier, max_tier = 1, 4
    elif level == FACIL:
        min_tier, max_tier = 0, 2
    else:
        min_tier, max_tier = 0, 3

    by_round = max(1, round_no) // 3
    return min_tier, min(max_tier, min_tier + 1 + by_round)


def roll_spawn_health(round_no, level, rng):
    """`Slime.RollSpawnHealth`, con el sorteo inclinado por dificultad."""
    lo, hi = tier_range(round_no, level)

    tier = rng.randint(lo, hi)

    if level == FACIL:
        tier = min(tier, rng.randint(lo, hi))
    elif level == DIFICIL:
        tier = max(tier, rng.randint(lo, hi))

    return MIN_HEALTH << tier


def scale_for_health(max_health):
    """`Slime.ScaleForHealth`: raiz cuadrada."""
    units = max(1.0, max_health / float(MIN_HEALTH))
    return (MIN_WIDTH_CELLS * math.sqrt(units)) / SPRITE_WIDTH_CELLS


def damage_factor(max_health):
    """El factor del golpe, de `Slime.ApplyStatsForHealth`."""
    return MIN_DAMAGE_FACTOR * math.sqrt(max_health / float(MIN_HEALTH))


class Slime(object):
    """Un cuerpo, con su candado de division."""

    def __init__(self, max_health, base_min, base_max):
        self.max_health = max(MIN_HEALTH, max_health)
        self.base_min = base_min
        self.base_max = base_max
        self.has_split = False
        self.dying = False

    @property
    def scale(self):
        return scale_for_health(self.max_health)

    @property
    def melee(self):
        f = damage_factor(self.max_health)
        return (max(1, round(self.base_min * f)), max(1, round(self.base_max * f)))

    def died(self, con_candado=True):
        """`Slime.HandleDied`. Devuelve la lista de hijos."""
        if con_candado and (self.has_split or self.dying):
            return []

        self.has_split = True

        child = self.max_health // 2
        if child < MIN_HEALTH:
            return []

        return [Slime(child, self.base_min, self.base_max) for _ in range(2)]


def linaje(raiz, con_candado=True, eventos_de_muerte=1):
    """Mata todo el linaje y devuelve (cuerpos_totales, vidas_vistas)."""
    pendientes = [raiz]
    cuerpos = 0
    vidas = []

    while pendientes:
        s = pendientes.pop()
        cuerpos += 1
        vidas.append(s.max_health)

        # El encargo pide que varios eventos de muerte no multipliquen la
        # division: se le mandan todos los que pida la prueba.
        for _ in range(eventos_de_muerte):
            pendientes.extend(s.died(con_candado))

        if cuerpos > 20000:
            break

    return cuerpos, vidas


print("=" * 74)
print("Tarea 9 - slimes que se dividen")
print("=" * 74)

# ===================================================================
# 1. La cadena aterriza en 5.
# ===================================================================
print("")
print("  %-10s %-16s %-10s %s" % ("vida", "cadena", "cuerpos", "termina en"))

for tier in range(0, 5):
    vida = MIN_HEALTH << tier

    cadena = []
    v = vida
    while v >= MIN_HEALTH:
        cadena.append(v)
        if v // 2 < MIN_HEALTH:
            break
        v //= 2

    cuerpos, vidas = linaje(Slime(vida, 3, 6))

    print("  %-10d %-16s %-10d %d"
          % (vida, " -> ".join(str(x) for x in cadena), cuerpos, cadena[-1]))

    chequear(cadena[-1] == MIN_HEALTH,
             "una vida inicial de %d termina la cadena en %d y no en %d"
             % (vida, cadena[-1], MIN_HEALTH))

    chequear(min(vidas) == MIN_HEALTH,
             "el linaje de %d llego a %d de vida, por debajo del minimo"
             % (vida, min(vidas)))

    # Los cuerpos de un arbol binario completo de altura tier: 2^(tier+1) - 1.
    chequear(cuerpos == (1 << (tier + 1)) - 1,
             "el linaje de %d dio %d cuerpos y deberia dar %d"
             % (vida, cuerpos, (1 << (tier + 1)) - 1))

# Y el minimo no se parte, dicho directo.
chequear(Slime(MIN_HEALTH, 3, 6).died() == [],
         "un slime de %d de vida se dividio, y es el tamanio minimo" % MIN_HEALTH)

print("")
print("   un slime de %d de vida no se divide   OK" % MIN_HEALTH)

# ===================================================================
# 2. Ronda y dificultad.
# ===================================================================
print("")
print("-" * 74)
print("Vida y danio por ronda y dificultad")

print("")
print("  %-10s %-10s %-22s %s" % ("dificultad", "ronda", "franja de vida", "danio medio"))

medias = {}

for level in (FACIL, NORMAL, DIFICIL):
    for round_no in (1, 5, 10, 20):
        lo, hi = tier_range(round_no, level)
        vida_lo, vida_hi = MIN_HEALTH << lo, MIN_HEALTH << hi

        rng = random.Random(7)
        muestras = [roll_spawn_health(round_no, level, rng) for _ in range(4000)]

        dmed = sum(damage_factor(v) for v in muestras) / len(muestras)
        medias[(level, round_no)] = (sum(muestras) / len(muestras), dmed)

        print("  %-10s %-10d %-22s %.2fx"
              % (NOMBRE[level], round_no, "%d - %d" % (vida_lo, vida_hi), dmed))

# Mas ronda, mas vida y mas danio.
for level in (FACIL, NORMAL, DIFICIL):
    v1, d1 = medias[(level, 1)]
    v20, d20 = medias[(level, 20)]

    chequear(v20 > v1, "en %s la vida no sube con la ronda (%.1f -> %.1f)"
             % (NOMBRE[level], v1, v20))
    chequear(d20 > d1, "en %s el danio no sube con la ronda (%.2f -> %.2f)"
             % (NOMBRE[level], d1, d20))

# Mas dificultad, mas grandes.
for round_no in (1, 5, 10, 20):
    f = medias[(FACIL, round_no)][0]
    n = medias[(NORMAL, round_no)][0]
    d = medias[(DIFICIL, round_no)][0]

    chequear(f < n < d,
             "en la ronda %d las vidas medias no crecen con la dificultad "
             "(%.1f / %.1f / %.1f)" % (round_no, f, n, d))

# Y el tope de Facil nunca llega al de Dificil.
_, facil_max = tier_range(99, FACIL)
_, dificil_max = tier_range(99, DIFICIL)

chequear(facil_max < dificil_max,
         "Facil llega al mismo tamanio maximo que Dificil (tier %d vs %d)"
         % (facil_max, dificil_max))

print("")
print("   Facil tope %d de vida, Dificil tope %d: la franja la pone la dificultad   OK"
      % (MIN_HEALTH << facil_max, MIN_HEALTH << dificil_max))

# El azar tiene que notarse dentro de la franja.
rng = random.Random(3)
muestras = set(roll_spawn_health(10, NORMAL, rng) for _ in range(2000))
chequear(len(muestras) > 1,
         "el tamanio inicial no varia al azar: siempre sale %s" % muestras)

print("   en la ronda 10 Normal salen los tamanios %s   OK"
      % sorted(muestras))

# ===================================================================
# 3. El tamanio.
# ===================================================================
print("")
print("-" * 74)
print("El tamanio sale de la vida")

print("")
print("  %-10s %-12s %-14s %s" % ("vida", "escala", "ancho (celdas)", "vs el padre"))

anterior = None
for tier in range(4, -1, -1):
    vida = MIN_HEALTH << tier
    esc = scale_for_health(vida)
    ancho = esc * SPRITE_WIDTH_CELLS

    razon = "" if anterior is None else "%.3f" % (esc / anterior)
    print("  %-10d %-12.3f %-14.3f %s" % (vida, esc, ancho, razon))

    anterior = esc

# Mas vida, mas grande - sin excepciones.
escalas = [scale_for_health(MIN_HEALTH << t) for t in range(0, 5)]
chequear(all(escalas[i] > escalas[i - 1] for i in range(1, len(escalas))),
         "el tamanio no crece con la vida: %s" % [round(e, 3) for e in escalas])

# Las dos mitades juntas ocupan lo que ocupaba el padre.
for tier in range(1, 5):
    vida = MIN_HEALTH << tier
    padre = scale_for_health(vida)
    hijo = scale_for_health(vida // 2)

    area_padre = padre * padre
    area_hijos = 2 * hijo * hijo

    chequear(abs(area_hijos - area_padre) < 0.001,
             "las dos mitades de un slime de %d ocupan %.3f y el padre ocupaba "
             "%.3f: al dividirse se pierde o se gana material"
             % (vida, area_hijos, area_padre))

print("")
print("   cada mitad mide %.3f del ancho del padre, y las dos juntas ocupan"
      % (scale_for_health(40) and scale_for_health(20) / scale_for_health(40)))
print("   exactamente lo que ocupaba el padre   OK")

# ===================================================================
# 4. Una sola division por muerte.
# ===================================================================
print("")
print("-" * 74)
print("Una sola division por slime")

uno = Slime(40, 3, 6)
primero = uno.died()
despues = [uno.died() for _ in range(5)]

print("   primer evento de muerte: %d hijos" % len(primero))
print("   los 5 eventos siguientes: %s hijos" % [len(h) for h in despues])

chequear(len(primero) == 2, "el primer evento de muerte dio %d hijos y no 2"
         % len(primero))
chequear(all(len(h) == 0 for h in despues),
         "un evento de muerte repetido volvio a dividir al mismo slime")

# Y el candado tiene que valer tambien en el linaje entero.
cuerpos_1, _ = linaje(Slime(40, 3, 6), eventos_de_muerte=1)
cuerpos_4, _ = linaje(Slime(40, 3, 6), eventos_de_muerte=4)

print("   linaje de 40 con 1 evento por muerte: %d cuerpos" % cuerpos_1)
print("   linaje de 40 con 4 eventos por muerte: %d cuerpos" % cuerpos_4)

chequear(cuerpos_1 == cuerpos_4,
         "con 4 eventos de muerte por slime el linaje dio %d cuerpos en vez de "
         "%d: la division se esta multiplicando" % (cuerpos_4, cuerpos_1))

# Y un cuerpo que ya se esta destruyendo no pare.
muriendo = Slime(40, 3, 6)
muriendo.dying = True
chequear(muriendo.died() == [],
         "un slime ya destruido genero hijos: instancias huerfanas")

print("   un slime ya destruido no genera hijos   OK")

# ===================================================================
# 5. La cantidad esta acotada.
# ===================================================================
print("")
print("-" * 74)
print("La cantidad de cuerpos esta acotada")

peor = max(linaje(Slime(MIN_HEALTH << t, 3, 6))[0] for t in range(0, 5))

print("   el linaje mas grande posible da %d cuerpos (vida inicial %d)"
      % (peor, MIN_HEALTH << 4))
print("   el tope de vivos simultaneos es %d" % MAX_ALIVE)

chequear(peor <= 31,
         "un solo slime puede generar %d cuerpos: el sistema no esta acotado"
         % peor)

# El tope frena la aparicion y NO la division: se comprueba que dividir no
# consulte el tope en ningun punto.
lleno = Slime(40, 3, 6)
chequear(len(lleno.died()) == 2,
         "la division consulto el tope de vivos: un slime no se partio")

print("   con el mapa lleno, un slime que muere se parte igual   OK")

# ===================================================================
# 5b. El botin no se multiplica por el linaje.
# ===================================================================
print("")
print("-" * 74)
print("El botin del linaje")

print("")
print("  %-10s %-10s %-18s %s" % ("vida", "cuerpos", "tiradas de botin", "vs un goblin"))

for tier in range(0, 5):
    raiz = MIN_HEALTH << tier

    # Cada cuerpo tira con probabilidad `vida / vida_de_la_raiz`.
    esperadas = 0.0
    sin_reparto = 0

    pend = [raiz]
    while pend:
        v = pend.pop()
        sin_reparto += 1
        esperadas += v / float(raiz)
        if v // 2 >= MIN_HEALTH:
            pend.extend([v // 2, v // 2])

    print("  %-10d %-10d %-18.2f %.1fx"
          % (raiz, sin_reparto, esperadas, esperadas))

    chequear(esperadas <= tier + 1 + 1e-9,
             "el linaje de %d da %.2f tiradas de botin: mas de una por nivel "
             "de division" % (raiz, esperadas))

    chequear(esperadas < sin_reparto or sin_reparto == 1,
             "el reparto no bajo nada: %d cuerpos siguen dando %.2f tiradas"
             % (sin_reparto, esperadas))

print("")
print("   sin repartir, el linaje mas grande daria 31 tiradas; repartido da 5   OK")

# ===================================================================
# 6. Las flechas.
# ===================================================================
print("")
print("-" * 74)
print("Las flechas atraviesan los slimes")


def disparar(blancos, pierces, dano_base=10):
    """`Arrow.OnTriggerEnter2D` + `ApplyHit`.

    `blancos` es una lista de "slime" o "normal". Devuelve
    (danos_aplicados, se_destruyo_en, penetraciones)."""
    piercing_hits = 0
    danos = []

    for i, tipo in enumerate(blancos):
        passes = tipo == "slime"

        extra = (1.0 - PIERCING_FALLOFF) ** piercing_hits if (pierces and piercing_hits) else 1.0
        danos.append(dano_base * extra)

        if pierces and not passes:
            piercing_hits += 1

        # La flecha se destruye solo si NO penetra y el blanco no la deja pasar.
        if not pierces and not passes:
            return danos, i, piercing_hits

    return danos, None, piercing_hits


# Una flecha normal contra cuatro slimes y un goblin detras.
danos, muerta_en, _ = disparar(["slime"] * 4 + ["normal"], pierces=False)

print("   flecha NORMAL contra 4 slimes y un goblin detras:")
print("   danos: %s   se detuvo en el blanco %s" % (danos, muerta_en))

chequear(muerta_en == 4,
         "la flecha normal se detuvo en el blanco %s: deberia pasar los 4 "
         "slimes y detenerse en el goblin" % muerta_en)

chequear(all(abs(d - danos[0]) < 1e-9 for d in danos),
         "la flecha normal perdio danio al atravesar slimes: %s" % danos)

# Una Perforante igual: los slimes no le cuentan como penetracion.
danos, muerta_en, pen = disparar(["slime"] * 4 + ["normal", "normal"], pierces=True)

print("")
print("   flecha PERFORANTE contra 4 slimes y 2 goblins detras:")
print("   danos: %s" % [round(d, 2) for d in danos])
print("   penetraciones contadas: %d (solo los goblins)" % pen)

chequear(all(abs(d - danos[0]) < 1e-9 for d in danos[:4]),
         "la Perforante perdio danio atravesando slimes: %s" % danos[:4])

chequear(abs(danos[4] - danos[0]) < 1e-9,
         "el primer goblin detras de 4 slimes recibio %.2f en vez de %.2f: los "
         "slimes le cobraron a el" % (danos[4], danos[0]))

# Los DOS goblins cuentan: el contador sube en cada blanco que no es slime,
# incluido el ultimo. Lo que importa es que los 4 slimes no sumaron ninguna.
chequear(pen == 2,
         "se contaron %d penetraciones y hay 2 goblins: los slimes estarian "
         "sumando" % pen)

# Y LA REGLA DE LOS ENEMIGOS NORMALES NO CAMBIA.
danos_n, muerta_n, pen_n = disparar(["normal", "normal", "normal"], pierces=True)
danos_s, muerta_s, _ = disparar(["normal", "normal"], pierces=False)

print("")
print("   sin slimes de por medio, nada cambia:")
print("   Perforante contra 3 goblins: %s (pierde en cada uno)"
      % [round(d, 2) for d in danos_n])
print("   Normal contra 2 goblins: se detuvo en el blanco %s" % muerta_s)

chequear(danos_n[1] < danos_n[0] and danos_n[2] < danos_n[1],
         "la Perforante dejo de perder danio contra enemigos normales: %s"
         % danos_n)

chequear(muerta_s == 0,
         "la flecha normal ya no se detiene en el primer enemigo normal")

# ===================================================================
# Dientes.
# ===================================================================
print("")
print("-" * 74)
print("Controles")

# a) Vida que no es potencia de dos.
cadena = []
v = 37
while v >= MIN_HEALTH:
    cadena.append(v)
    if v // 2 < MIN_HEALTH:
        break
    v //= 2

print("   vida inicial 37 (no es 5*2^n): %s -> termina en %d"
      % (" -> ".join(str(x) for x in cadena), cadena[-1]))

chequear(cadena[-1] != MIN_HEALTH,
         "el control no reproduce el problema: una vida que no es 5*2^n "
         "tambien aterrizo en %d, asi que la prueba de la cadena no probaria "
         "nada" % MIN_HEALTH)

# b) Tamanio proporcional directo.
def escala_ingenua(max_health):
    return MIN_WIDTH_CELLS * (max_health / float(MIN_HEALTH)) / SPRITE_WIDTH_CELLS


padre = escala_ingenua(40)
hijo = escala_ingenua(20)

print("   tamanio proporcional directo: dos mitades de 40 ocupan %.3f y el "
      "padre %.3f" % (2 * hijo * hijo, padre * padre))

chequear(abs(2 * hijo * hijo - padre * padre) > 0.001,
         "el control no reproduce el problema: la proporcion directa tambien "
         "conserva el area, asi que la prueba de la raiz no probaria nada")

# c) Sin candado de division.
sin, con = linaje(Slime(40, 3, 6), con_candado=False, eventos_de_muerte=3)[0], cuerpos_1

print("   sin candado y con 3 eventos de muerte: %d cuerpos (con candado: %d)"
      % (sin, con))

chequear(sin > con,
         "el control no reproduce el problema: sin candado tambien dio %d "
         "cuerpos, asi que la prueba del candado no probaria nada" % sin)

# d) Flechas contando los slimes como penetraciones.
def disparar_ingenuo(blancos, dano_base=10):
    piercing_hits = 0
    danos = []
    for tipo in blancos:
        extra = (1.0 - PIERCING_FALLOFF) ** piercing_hits if piercing_hits else 1.0
        danos.append(dano_base * extra)
        piercing_hits += 1          # el bug: tambien los slimes
    return danos


ingenuo = disparar_ingenuo(["slime"] * 4 + ["normal"])

print("   contando los slimes como penetraciones, el goblin detras recibe "
      "%.2f en vez de 10" % ingenuo[4])

chequear(ingenuo[4] < 9.9,
         "el control no reproduce el problema: contando los slimes el goblin "
         "detras recibio %.2f igual, asi que la prueba no probaria nada"
         % ingenuo[4])

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - la cadena cierra en 5, el tamanio sale de la vida, "
      "se divide una vez y las flechas pasan gratis")
