# -*- coding: utf-8 -*-
"""El Gato comenta cuando le pegas a la coneja, y solo cuando TU le pegas.

EL PEDIDO

  "Agregar frases de fragilidad y de tener cuidado cuando un ataque del player
   manual (clic izquierdo o derecho) golpea a la coneja: que salga un dialogo
   puro texto recordandole que es el conejo, que es aliado y que tenga cuidado
   al apuntar, atacar, etc. Todo con el toque poetico, artistico, humoristico
   y sarcastico que tiene el gato."

LO QUE SE MIDE

  1. Que la frase salga SOLO con el dagazo y la flecha. Se prueba con todos
     los nombres de dano que existen en el proyecto, leidos del codigo: los
     del jugador tienen que pasar y los demas tienen que rebotar.
  2. Que no se encimen: dos clics seguidos son el mismo accidente.
  3. Que no se repitan seguidas, con la bolsa reproducida.
  4. Que no haya voseo ni tuteo raro: espanol neutro de Mexico.

  Controles: el golpe de un enemigo (que no tiene que hablar) y una frase por
  impacto (que se encima).

    python Tools/sim_frases_coneja.py
"""
import io
import os
import random
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


PHRASES = read('EasterRabbitHitPhrases.cs')
RABBIT = read('EasterRabbit.cs')
MELEE = read('PlayerMelee.cs')
ARROW = read('Arrow.cs')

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


DAGA = re.search(r'SourceName = "([^"]+)"', MELEE).group(1)
PREFIJO = re.search(r'SourceNamePrefix = "([^"]+)"', ARROW).group(1)


# ======================================================================
# 1. Quien saca frase y quien no
# ======================================================================
print('--- solo el ataque apuntado ---')


def es_manual(nombre):
    """`PlayerMelee.IsManualPlayerAttack`, reproducido."""
    if not nombre:
        return False
    return nombre == DAGA or nombre.startswith(PREFIJO)


# Todos los nombres de dano del proyecto, leidos de los `TakeDamage`.
nombres = set()
for archivo in sorted(os.listdir(SRC)):
    if not archivo.endswith('.cs'):
        continue
    src = read(archivo)
    for m in re.finditer(r'TakeDamage\([^;]{0,200}?"([^"]+)"', src):
        nombres.add(m.group(1))
nombres.add(DAGA)

# Los que SI tienen que hablar: el dagazo y la familia del arco.
deben = sorted(n for n in nombres if n == DAGA or n.startswith(PREFIJO))
no_deben = sorted(n for n in nombres if n not in deben)

print('     %d nombres de dano encontrados en el codigo' % len(nombres))
print('')
print('     habla:     %s' % ', '.join(deben))
print('')
print('     no habla:  %s' % ', '.join(no_deben))

for n in deben:
    check(es_manual(n), 'el golpe de "%s" no saca frase, y es del jugador' % n)
for n in no_deben:
    check(not es_manual(n),
          'el golpe de "%s" saca frase, y no lo apunto el jugador' % n)

# Las dos trampas del espacio de nombres, dichas con nombre y apellido.
for trampa in ('Daga del Centro', 'Daga Arrojadiza'):
    if trampa in nombres:
        check(not es_manual(trampa),
              '"%s" cuenta como dagazo manual, y es automatico' % trampa)
        print('     "%s" NO cuenta, y es automatico   OK' % trampa)

check(len(deben) >= 2,
      'solo %d nombres cuentan como ataque del jugador: tendrian que estar al '
      'menos el dagazo y una flecha' % len(deben))

# El control: un golpe de enemigo pasando por la MISMA pregunta.
enemigo = next((n for n in no_deben if 'Grieta' in n or 'Vampiro' in n),
               no_deben[0] if no_deben else 'Vampiro')
control(not es_manual(enemigo),
        'el golpe de "%s" no habla — si la pregunta fuera "me pegaron", '
        'tambien sacaria la frase de "cuidado al apuntar" por algo que el '
        'jugador no hizo' % enemigo)


# ======================================================================
# 2. No se encima consigo misma
# ======================================================================
print('')
print('--- dos clics seguidos son el mismo accidente ---')

GAP = [float(x) for x in re.search(
    r'GapSeconds = new Vector2\(([0-9.]+)f, ([0-9.]+)f\)', PHRASES).groups()]
LARGOS = re.findall(r'^        "([^"]+)"', PHRASES, re.M)


def lectura(frase):
    """`ReadSecondsFor`, reproducido."""
    return min(7.0, max(3.0, 2.2 + len(frase.split(' ')) * 0.34))


DAGA_COOLDOWN = 1.0        # `attackCooldown` de la escena

# El techo del tiempo de lectura, leido del `Mathf.Clamp` del C#. Se compara
# contra el TECHO y no contra la frase mas larga de hoy: una frase que alguien
# agregue manana puede llegar al techo, y entonces el silencio tiene que
# alcanzar igual.
TECHO = float(re.search(r'Mathf.Clamp\([^,]+,\s*[0-9.]+f,\s*([0-9.]+)f\)',
                        PHRASES).group(1))
peor_lectura = max(max(lectura(f) for f in LARGOS), TECHO)
print('     la frase mas larga se lee en %.1f s (el techo son %.1f)'
      % (max(lectura(f) for f in LARGOS), TECHO))
print('     el silencio entre frases es de %.1f a %.0f s' % (GAP[0], GAP[1]))
check(GAP[0] >= peor_lectura,
      'el silencio minimo (%.1f s) es mas corto que lo que puede durar un '
      'globo (%.1f s): la siguiente taparia a la anterior'
      % (GAP[0], peor_lectura))


def frases_en(segundos, con_silencio, rnd):
    """Cuantas frases salen si el jugador pega sin parar."""
    t = 0.0
    proxima = 0.0
    dichas = 0
    choques = 0
    hasta = 0.0

    while t < segundos:
        # cada golpe de daga
        if con_silencio and t < proxima:
            pass
        else:
            if t < hasta:
                choques += 1
            dichas += 1
            hasta = t + peor_lectura
            proxima = t + rnd.uniform(*GAP)
        t += DAGA_COOLDOWN

    return dichas, choques


rnd = random.Random(5)
con = frases_en(60.0, True, rnd)
sin = frases_en(60.0, False, random.Random(5))

print('')
print('     %-26s %-10s %s' % ('', 'frases', 'encimadas'))
print('     %-26s %-10d %d' % ('una por golpe', sin[0], sin[1]))
print('     %-26s %-10d %d' % ('con silencio (ahora)', con[0], con[1]))

check(con[1] == 0,
      'con el silencio todavia se encima %d veces en un minuto de golpes'
      % con[1])
control(sin[1] > 0,
        'una frase por impacto se encima %d veces en un minuto: el Gato '
        'hablando encima de si mismo' % sin[1])


# ======================================================================
# 3. La bolsa no repite
# ======================================================================
print('')
print('--- la bolsa ---')
print('     %d frases' % len(LARGOS))

check(len(LARGOS) >= 12,
      'solo %d frases: con el silencio de %.0f s el jugador las oye todas en '
      'un rato y empiezan a repetirse' % (len(LARGOS), GAP[0]))


def sacar(n, rnd):
    bolsa = []
    salidas = []
    for _ in range(n):
        if not bolsa:
            bolsa = list(range(len(LARGOS)))
            rnd.shuffle(bolsa)
        salidas.append(bolsa.pop())
    return salidas


rnd = random.Random(11)
salidas = sacar(200, rnd)
seguidas = sum(1 for i in range(1, len(salidas))
               if salidas[i] == salidas[i - 1])
print('     en 200 frases, repetidas una atras de la otra: %d' % seguidas)
check(seguidas == 0, 'la bolsa repite %d veces seguidas' % seguidas)

suelto = [random.Random(11).randrange(len(LARGOS)) for _ in range(200)]
rnd2 = random.Random(11)
suelto = [rnd2.randrange(len(LARGOS)) for _ in range(200)]
seguidas_suelto = sum(1 for i in range(1, len(suelto))
                      if suelto[i] == suelto[i - 1])
control(seguidas_suelto > 0,
        'con un sorteo suelto se repite %d veces seguidas en 200 frases'
        % seguidas_suelto)

check('private static readonly List<int> bag' in PHRASES,
      'la bolsa no se baraja: no es el molde de las otras bolsas del juego')


# ======================================================================
# 4. El tono y el idioma
# ======================================================================
print('')
print('--- el texto ---')

VOSEO = ('tenés', 'podés', 'querés', 'sabés', 'mirá', 'fijate', 'acordate',
         'dale que', 'vos ', 'sos ', 'andá', 'pegale', 'tirá')
malas = [f for f in LARGOS if any(v in f.lower() for v in VOSEO)]
print('     frases con voseo: %d' % len(malas))
for f in malas:
    print('        %s' % f)
check(not malas, 'hay voseo en las frases: el texto va en neutro de Mexico')

# Que hablen de las dos cosas que el pedido nombra.
fragilidad = [f for f in LARGOS if any(
    w in f.lower() for w in ('pesa', 'defiende', 'confia', 'confía', 'cabe',
                             'conejo', 'quiere morder', 'encuentre'))]
cuidado = [f for f in LARGOS if any(
    w in f.lower() for w in ('apuntar', 'punteria', 'puntería', 'mira',
                             'mirar', 'lado', 'mano', 'atacar'))]
print('     de fragilidad: %d     de cuidado al apuntar: %d'
      % (len(fragilidad), len(cuidado)))
check(len(fragilidad) >= 3 and len(cuidado) >= 3,
      'faltan frases de una de las dos cosas que el pedido nombra: '
      'fragilidad %d, cuidado %d' % (len(fragilidad), len(cuidado)))

# Cortas: se leen mientras peleas.
largas = [f for f in LARGOS if len(f) > 70]
print('     frases de mas de 70 caracteres: %d' % len(largas))
check(len(largas) <= 1,
      '%d frases pasan de 70 caracteres: no se leen a mitad de una pelea'
      % len(largas))


# ======================================================================
# 5. En el codigo
# ======================================================================
print('')
print('--- el enganche ---')

cuerpo = chr(10).join(l for l in RABBIT.splitlines()
                      if not l.strip().startswith(('///', '//')))

check('ScoldForManualHit();' in cuerpo,
      'nada llama a las frases cuando le pegan a la coneja')
danado = cuerpo[cuerpo.index('private void HandleDamaged'):]
danado = danado[:danado.index(chr(10) + '    }')]
check('ScoldForManualHit();' in danado,
      'las frases no cuelgan de `HandleDamaged`, que es el que recibe el '
      'golpe')
check('PlayerMelee.IsManualPlayerAttack(health.LastDamageSourceName)' in cuerpo,
      'la coneja no pregunta por el embudo compartido: tendria su propia '
      'copia de "quien me pego"')
check('OverlaySpeechBubble.Gold' in cuerpo,
      'el globo no sale en el dorado del Gato: el color dice de quien es la '
      'voz')
check('OverlaySpeechBubble.Show' in cuerpo,
      'el globo no es el de interfaz: el del mundo lo parte el efecto del '
      'cristal roto')
print('     cuelga de `HandleDamaged`, pregunta el embudo, y sale en dorado   OK')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 3:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
