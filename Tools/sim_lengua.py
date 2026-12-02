# -*- coding: utf-8 -*-
"""
Simula la maldicion «Lengua desatada» (`LooseTongueCurse`): las frases que
genera y el danio que cobra.

QUE COMPRUEBA
  1. Que las frases tengan hasta CINCO palabras censuradas, nunca mas.
  2. Que el danio sea exactamente el 3% de la vida TOTAL por palabra, sumado a
     lo largo de la maldicion. El jugador tiene 10 de vida, asi que el 3% son
     0.3 y el redondeo entero se come todo: la cuenta tiene que cerrar igual.
  3. Que se intercalen palabras normales y que la frase no empiece ni termine
     con una.
  4. Que las palabras censuradas no se puedan descifrar: que no haya un
     diccionario detras y que ni el largo ni la forma se repitan de un modo
     que permita mapearlas a nada.
  5. Que el tope por maldicion aguante la duracion mas larga posible: 3x de
     `RiftCurse.RollDuration` no puede convertir esto en una sentencia.
"""
import random
import sys

FRACTION_PER_WORD = 0.03
WORDS_PER_PHRASE = (1, 5)
PHRASE_INTERVAL = (3.5, 6.0)
MAX_WORDS_PER_ACTIVATION = 12
CENSOR_GLYPHS = "#@$%&*"
FILLER_WORDS = ("y", "o", "tú", "de", "que", "se")
WORD_LENGTH = (3, 6)          # Random.Range(3, 7) en C#

PLAYER_MAX_HEALTH = 10
DT = 1.0 / 60.0

# Duracion: base 12 s, multiplicador 0.6x a 3x (RiftCurse.RollDuration).
BASE_DURATION = 12.0
MAX_MULTIPLIER = 3.0

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def censored_word(rng):
    n = rng.randint(*WORD_LENGTH)
    return "".join(rng.choice(CENSOR_GLYPHS) for _ in range(n))


def build_phrase(words, rng):
    partes = []
    for i in range(words):
        if i > 0 and rng.random() < 0.7:
            partes.append(rng.choice(FILLER_WORDS))
        partes.append(censored_word(rng))
    return " ".join(partes) + "!"


class Maldicion(object):
    """`LooseTongueCurse`."""

    def __init__(self, rng):
        self.rng = rng
        self.timer = rng.uniform(*PHRASE_INTERVAL)
        self.words_said = 0
        self.pending = 0.0
        self.damage_dealt = 0
        self.frases = []

    def tick(self, dt):
        if self.words_said >= MAX_WORDS_PER_ACTIVATION:
            return

        self.timer -= dt
        if self.timer > 0.0:
            return

        self.timer = self.rng.uniform(*PHRASE_INTERVAL)
        self.speak()

    def speak(self):
        words = self.rng.randint(*WORDS_PER_PHRASE)
        words = min(words, MAX_WORDS_PER_ACTIVATION - self.words_said)
        if words <= 0:
            return

        self.words_said += words
        self.frases.append((build_phrase(words, self.rng), words))

        self.pending += PLAYER_MAX_HEALTH * FRACTION_PER_WORD * words
        whole = int(self.pending)
        if whole > 0:
            self.pending -= whole
            self.damage_dealt += whole


def correr(duracion, rng):
    m = Maldicion(rng)
    t = 0.0
    while t < duracion:
        m.tick(DT)
        t += DT
    return m


print("=" * 74)
print("Maldicion «Lengua desatada»")
print("=" * 74)

rng = random.Random(23)

# ===================================================================
# 1 y 3. Las frases.
# ===================================================================
todas = []
for _ in range(20000):
    n = rng.randint(*WORDS_PER_PHRASE)
    todas.append((build_phrase(n, rng), n))

max_censuradas = max(n for _, n in todas)
empieza_con_relleno = sum(1 for f, _ in todas if f.split()[0] in FILLER_WORDS)
termina_con_relleno = sum(1 for f, _ in todas
                          if f[:-1].split()[-1] in FILLER_WORDS)
con_relleno = sum(1 for f, _ in todas
                  if any(p in FILLER_WORDS for p in f[:-1].split()))
multipalabra = sum(1 for _, n in todas if n > 1)

print("")
print("  frases generadas: %d" % len(todas))
print("  maximo de palabras censuradas: %d" % max_censuradas)
print("  frases que empiezan con relleno: %d" % empieza_con_relleno)
print("  frases que terminan con relleno: %d" % termina_con_relleno)
print("  de las de varias palabras, llevan relleno: %d de %d (%.0f%%)"
      % (con_relleno, multipalabra, 100.0 * con_relleno / multipalabra))

print("")
print("  ejemplos:")
for f, n in todas[:5]:
    print("    %-40s (%d censuradas = %.0f%% de la vida)"
          % (f, n, n * FRACTION_PER_WORD * 100))

chequear(max_censuradas <= 5, "una frase tuvo %d palabras censuradas" % max_censuradas)
chequear(empieza_con_relleno == 0, "hay frases que empiezan con relleno")
chequear(termina_con_relleno == 0, "hay frases que terminan con relleno")
chequear(con_relleno > multipalabra * 0.8,
         "solo el %.0f%% de las frases largas lleva relleno: se leen como "
         "un error de fuente y no como una frase"
         % (100.0 * con_relleno / multipalabra))

# ===================================================================
# 2. El danio: 3% de la vida total por palabra.
# ===================================================================
print("")
print("-" * 74)
print("El danio")

rng = random.Random(4)
total_palabras = 0
total_danio = 0
sobrante = 0.0

for _ in range(5000):
    m = correr(BASE_DURATION, rng)
    total_palabras += m.words_said
    total_danio += m.damage_dealt
    sobrante += m.pending

esperado = total_palabras * FRACTION_PER_WORD * PLAYER_MAX_HEALTH
error = abs(total_danio - (esperado - sobrante))

print("   palabras dichas: %d" % total_palabras)
print("   danio esperado (3%% x vida total): %.1f" % esperado)
print("   danio cobrado: %d   (+ %.1f de fraccion sin cobrar)" % (total_danio, sobrante))
print("   diferencia: %.4f" % error)

chequear(error < 0.001,
         "la cuenta no cierra: cobrado %d, esperado %.2f" % (total_danio, esperado))

# Y que el redondeo ingenuo SI la rompa — es la razon de las fracciones.
ingenuo = 0
rng2 = random.Random(4)
palabras_ingenuo = 0
for _ in range(5000):
    m = Maldicion(rng2)
    t = 0.0
    while t < BASE_DURATION:
        if m.words_said < MAX_WORDS_PER_ACTIVATION:
            m.timer -= DT
            if m.timer <= 0.0:
                m.timer = rng2.uniform(*PHRASE_INTERVAL)
                w = min(rng2.randint(*WORDS_PER_PHRASE),
                        MAX_WORDS_PER_ACTIVATION - m.words_said)
                if w > 0:
                    m.words_said += w
                    palabras_ingenuo += w
                    # El redondeo de toda la vida, frase por frase.
                    ingenuo += int(round(PLAYER_MAX_HEALTH * FRACTION_PER_WORD * w))
        t += DT

esperado_ing = palabras_ingenuo * FRACTION_PER_WORD * PLAYER_MAX_HEALTH
print("")
print("   control, redondeando frase por frase: %d de danio contra %.0f esperado "
      "(%.0f%% de error)" % (ingenuo, esperado_ing,
                             100.0 * abs(ingenuo - esperado_ing) / esperado_ing))

chequear(abs(ingenuo - esperado_ing) > esperado_ing * 0.05,
         "el redondeo ingenuo tambien da bien: las fracciones no harian falta")

# ===================================================================
# 4. Que no haya nada que descifrar.
# ===================================================================
print("")
print("-" * 74)
print("Que no se pueda descifrar")

rng = random.Random(90)
palabras = [censored_word(rng) for _ in range(50000)]

letras = set("".join(palabras))
sobran = letras - set(CENSOR_GLYPHS)

largos = {}
for w in palabras:
    largos[len(w)] = largos.get(len(w), 0) + 1

distintas = len(set(palabras))

# CUANTAS PALABRAS DISTINTAS EXISTEN. Con 6 simbolos y largos 3 a 6:
largos_posibles = list(range(WORD_LENGTH[0], WORD_LENGTH[1] + 1))
posibles = sum(len(CENSOR_GLYPHS) ** n for n in largos_posibles)

# Y CUANTAS DISTINTAS DARIA EL AZAR. Ojo con la cuenta facil: el sorteo NO es
# uniforme sobre las 55.944 palabras. Primero se sortea el LARGO parejo entre
# cuatro, y despues los simbolos — y hay 216 palabras de tres simbolos contra
# 46.656 de seis. O sea que un cuarto de los sorteos se reparte entre 216
# posibilidades y se repite muchisimo, y eso no es un defecto: es la forma del
# generador.
#
# Asi que la expectativa se calcula por largo y se suma. Calcularla como si
# fuera uniforme sobre el total da 33.056 y hace fallar una prueba que esta
# bien.
esperadas = 0.0
por_largo = len(palabras) / float(len(largos_posibles))

for n in largos_posibles:
    espacio = float(len(CENSOR_GLYPHS) ** n)
    esperadas += espacio * (1.0 - (1.0 - 1.0 / espacio) ** por_largo)

print("   simbolos usados: %s" % "".join(sorted(letras)))
print("   caracteres que no son de censura: %d" % len(sobran))
print("   largos distintos: %s" % sorted(largos))
print("   palabras posibles: %d  (largos %s)" % (posibles, largos_posibles))
print("   distintas en %d sorteos: %d   (el azar puro daria %.0f)"
      % (len(palabras), distintas, esperadas))

chequear(not sobran,
         "aparecieron caracteres fuera de la lista de censura: %s" % sobran)
chequear(len(largos) >= 4,
         "todas las palabras miden casi lo mismo: el largo delataria la "
         "palabra original")

# LA PRUEBA DE FONDO: no hay diccionario detras.
#
# Contar repeticiones a secas no sirve — sacando 50.000 de 56.000 posibles,
# el azar puro ya repite el 62%, asi que "se repite mucho" no prueba nada.
# Lo que si distingue un diccionario es que la variedad COLAPSA: una lista de
# veinte insultos daria veinte distintas, no cincuenta mil. Asi que se compara
# contra lo que daria el azar uniforme sobre todo el espacio.
chequear(abs(distintas - esperadas) < esperadas * 0.02,
         "salieron %d palabras distintas y el azar uniforme daria %.0f: la "
         "variedad colapso, hay una lista detras" % (distintas, esperadas))

print("   -> la variedad coincide con el azar uniforme: no hay lista detras")

# ===================================================================
# 5. El tope aguanta la maldicion mas larga.
# ===================================================================
print("")
print("-" * 74)
print("El tope contra la duracion mas larga")

larga = BASE_DURATION * MAX_MULTIPLIER

rng = random.Random(61)
peor_palabras = 0
peor_danio = 0

for _ in range(5000):
    m = correr(larga, rng)
    peor_palabras = max(peor_palabras, m.words_said)
    peor_danio = max(peor_danio, m.damage_dealt)

fraccion = peor_palabras * FRACTION_PER_WORD

print("   duracion maxima: %.0f s" % larga)
print("   peor caso: %d palabras = %.0f%% de la vida total (%d de danio)"
      % (peor_palabras, fraccion * 100, peor_danio))

chequear(peor_palabras <= MAX_WORDS_PER_ACTIVATION,
         "se dijeron %d palabras, mas que el tope de %d"
         % (peor_palabras, MAX_WORDS_PER_ACTIVATION))
chequear(fraccion < 0.5,
         "la peor maldicion se lleva el %.0f%% de la vida: es una sentencia, "
         "no un castigo" % (fraccion * 100))

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - frases legibles, danio exacto, y nada que descifrar")
