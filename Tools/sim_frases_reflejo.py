# -*- coding: utf-8 -*-
"""Las frases del reflejo temporal: cuantas, cada cuanto y de que hablan.

LO PEDIDO

  "Agregar mensajes de motivacion y esfuerzo por parte de las sombras
   generadas al reflejar la sombra del player en los espejos: no la sombra
   que se genera al romper el espejo, sino las temporales que duran poco. La
   probabilidad debe ser poca, un 3% para cada sombra generada. Estas frases
   motivan al player a no reflejar su sombra y oscuridad al mundo: de forma
   poetica y aconsejando caminar bien cuidando de no pasar cerca de estos
   espejos cuando tiene su sombra activa. Y tambien frases que den a entender
   que esa sombra reflejada solo fue su culpa y que debera aguantar, o de
   tono tipo burleso y pesado diciendole al player que el espejo solo
   refleja. 13 variadas."

LO QUE SE MIDE

  1. QUE SEAN TRECE, distintas, y que esten los tres tonos.
  2. QUE SEA EL 3% DE VERDAD, tirado una vez por reflejo y no por cuadro —
     que es la forma facil de equivocarse: un reflejo que vive seis segundos
     sorteando por cuadro habla casi siempre.
  3. QUE NO SE REPITAN de a poco: a 3% una repetida seguida es casi la unica
     forma de notar que son una lista.
  4. QUE SEA EL REFLEJO TEMPORAL y no el del espejo roto, que ya tenia las
     suyas y cuentan otra cosa.
  5. ESPANIOL NEUTRO DE MEXICO, sin voseo.

Los controles reproducen las formas equivocadas y tienen que FALLAR.

    python Tools/sim_frases_reflejo.py
"""
import io
import os
import random
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


POOL = read('MirrorReflectionPhrases.cs')
SHADE = read('MirrorShade.cs')
SHADES = read('MirrorReflectionShades.cs')
BROKEN = read('MirrorShadePhrases.cs')

fallos = []
controles = []


def check(ok, msg):
    if not ok:
        fallos.append(msg)


def control(ok, msg):
    if ok:
        controles.append(msg)
    else:
        fallos.append('CONTROL SIN DIENTES: ' + msg)


# ======================================================================
# 1. Trece, distintas, y los tres tonos
# ======================================================================
print('--- las frases ---')

bloque = POOL[POOL.index('private static readonly string[] Lines'):]
bloque = bloque[:bloque.index('};')]
LINES = re.findall(r'"([^"]+)"', bloque)

# Los tres tonos estan marcados con comentarios en el propio arreglo, asi que
# se pueden contar sin adivinar.
tonos = {}
actual = None
for linea in bloque.splitlines():
    marca = re.search(r'// ---- (.+?) ----', linea)
    if marca:
        actual = marca.group(1)
        tonos[actual] = 0
        continue
    if actual and re.search(r'"[^"]+"', linea):
        tonos[actual] += 1

print('     %d frases' % len(LINES))
for nombre, cuantas in tonos.items():
    print('        %-20s %d' % (nombre, cuantas))

check(len(LINES) == 13, 'son %d y se pidieron 13' % len(LINES))
check(len(set(LINES)) == len(LINES), 'hay frases repetidas en la lista')
check(len(tonos) == 3,
      'no estan los tres tonos marcados: %s' % list(tonos.keys()))
check(all(c >= 3 for c in tonos.values()),
      'algun tono tiene menos de tres frases: %s' % tonos)
check(all(len(l) <= 75 for l in LINES),
      'hay una frase de %d caracteres: no entra en el globo'
      % max(len(l) for l in LINES))

# Y que no sean las del espejo roto. Son dos pozos que cuentan cosas
# distintas; si se solaparan, el reflejo temporal pediria que repares un
# espejo que no esta roto.
rotas = re.findall(r'"([^"]+)"', BROKEN)
compartidas = set(LINES) & set(rotas)
check(not compartidas,
      'estas frases estan en los dos pozos: %s' % list(compartidas)[:2])


# ======================================================================
# 2. Espaniol neutro de Mexico
# ======================================================================
print('')
print('--- el idioma ---')

# Voseo: las formas que se cuelan. Se mira palabra por palabra para no
# marcar un "vosotros" dentro de otra palabra.
VOSEO = {'vos', 'sos', 'tenes', 'tenés', 'queres', 'querés', 'podes', 'podés',
         'sabes_vos', 'mira', 'mirá', 'camina_vos', 'caminá', 'dejame',
         'dejá', 'anda', 'andá', 'vení', 'veni', 'acordate', 'fijate',
         'tuyo_vos', 'hacete', 'ponete', 'sacate'}

encontrados = []
for frase in LINES:
    for palabra in re.findall(r"[A-Za-zÁÉÍÓÚáéíóúÑñ]+", frase):
        if palabra.lower() in VOSEO:
            encontrados.append((frase, palabra))

print('     voseo encontrado: %s' % (encontrados if encontrados else 'ninguno'))
check(not encontrados,
      'voseo en las frases: %s' % encontrados[:2])

# Y que usen el "tu" mexicano donde hablan de frente.
con_tu = sum(1 for l in LINES
             if re.search(r'\b(tú|tu|tuya|tuyo|te|ti|contigo)\b', l.lower()))
print('     %d de %d le hablan de tu al jugador' % (con_tu, len(LINES)))
check(con_tu >= 7,
      'solo %d frases le hablan al jugador: se pierde que es SU copia'
      % con_tu)


# ======================================================================
# 3. El tres por ciento
# ======================================================================
print('')
print('--- cada cuanto habla ---')

CHANCE = float(re.search(r'Chance = ([0-9.]+)f', POOL).group(1))
COOLDOWN = float(re.search(r'Cooldown = ([0-9.]+)f', SHADES).group(1))

print('     probabilidad por reflejo: %.0f%%' % (CHANCE * 100))
check(abs(CHANCE - 0.03) < 1e-6, 'la probabilidad es %.3f y se pidio 0.03' % CHANCE)

# Se tira UNA VEZ por reflejo, al nacer. Es la diferencia entre "3% de los
# reflejos hablan" y "casi todos hablan".
check('shade.reflectionLine = MirrorReflectionPhrases.TryClaim();' in SHADE,
      'la tirada no se hace al nacer el reflejo')
check('TryClaim' in POOL and 'Random.value >= Chance' in POOL,
      'no hay una sola tirada por reflejo')

# Cuanto tardaria en oirse una, con el reflejo saliendo lo mas seguido que
# puede (un cooldown de por medio).
esperado = COOLDOWN / CHANCE
print('     con un reflejo cada %.0f s como maximo, una frase cada %.0f s '
      '(%.0f min) en el peor caso de insistencia'
      % (COOLDOWN, esperado, esperado / 60.0))

# El control: sortear por cuadro mientras vive.
VIDA = 6.0
por_cuadro = 1.0 - (1.0 - CHANCE) ** (VIDA * 60)
print('     si se sorteara por cuadro, un reflejo de %.0f s hablaria el '
      '%.1f%% de las veces' % (VIDA, por_cuadro * 100))
control(por_cuadro > 0.9,
        'sorteando por cuadro hablarian el %.0f%% de los reflejos en vez del '
        '%.0f%%' % (por_cuadro * 100, CHANCE * 100))

# Y que la tirada observada sea la pedida.
rng = random.Random(20261124)
TIRADAS = 200000
hablaron = sum(1 for _ in range(TIRADAS) if rng.random() < CHANCE)
observada = hablaron / float(TIRADAS)
print('     %d reflejos simulados: hablaron %d (%.2f%%)'
      % (TIRADAS, hablaron, observada * 100))
check(abs(observada - CHANCE) < 0.002,
      'la tirada observada es %.3f y no %.3f' % (observada, CHANCE))


# ======================================================================
# 4. La bolsa, sin repetidas
# ======================================================================
print('')
print('--- sin repetidas ---')


def bag_draw(lines, veces, seed, arreglar_costura=True):
    rng = random.Random(seed)
    bag = []
    last = None
    salidas = []
    for _ in range(veces):
        if not bag:
            bag = list(lines)
        i = rng.randrange(len(bag))
        if arreglar_costura and len(bag) > 1 and bag[i] == last:
            i = (i + 1) % len(bag)
        phrase = bag.pop(i)
        last = phrase
        salidas.append(phrase)
    return salidas


salidas = bag_draw(LINES, 2000, 7)
seguidas = sum(1 for i in range(1, len(salidas)) if salidas[i] == salidas[i - 1])
print('     2000 frases: %d repetidas seguidas' % seguidas)
check(seguidas == 0, 'se repite seguida %d veces' % seguidas)

# Y que dentro de una vuelta salgan las trece.
primera_vuelta = salidas[:len(LINES)]
check(len(set(primera_vuelta)) == len(LINES),
      'la primera vuelta no cubre las trece')

sin_arreglo = bag_draw(LINES, 2000, 7, arreglar_costura=False)
seguidas_malas = sum(1 for i in range(1, len(sin_arreglo))
                     if sin_arreglo[i] == sin_arreglo[i - 1])
control(seguidas_malas > 0,
        'sin cuidar la costura entre vueltas se repite seguida %d veces en '
        '2000' % seguidas_malas)

check('bag[index] == lastSpoken' in POOL,
      'no se cuida la costura entre vueltas de la bolsa')


# ======================================================================
# 5. Es el reflejo temporal, y dice una sola
# ======================================================================
print('')
print('--- quien las dice ---')

check('shade.timed = true;' in SHADE and 'reflectionLine' in SHADE,
      'las frases no estan atadas al reflejo temporal')
check('if (!timed || reflectionLine != null)' in SHADE,
      'el reflejo temporal sigue mudo, o hablan todos')
check('reflectionLine = null;' in SHADE,
      'el reflejo no se calla despues de decir la suya: diria la misma en '
      'bucle hasta disolverse')

# Y que el del espejo roto no haya cambiado de pozo.
check('MirrorShadePhrases.Next()' in SHADE,
      'el reflejo del espejo roto perdio sus frases')

print('     el temporal dice una y se calla; el del espejo roto sigue igual   OK')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 2:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
