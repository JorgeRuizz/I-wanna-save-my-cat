# -*- coding: utf-8 -*-
"""La cancion de la fiesta en las dos ruletas, y el gato que aletea.

EL PEDIDO

  "En ruleta, los 2 tipos de apuesta: de loot y cartas magicas, cuando player
  decide tirar (...) solo durante la animacion de la ruleta deberas reproducir
  la misma cancion que se reproduce cuando se rescata a gato (...) la misma
  cancion pero de forma random elegir un punto de comienzo (...) antes de girar
  la ruleta, el primer segundo que se mutee la cancion que ya se tiene (...) y
  con fade para no sentir de golpe el cambio."

  "Cuando se gire la ruleta el gato debe animar sus alas tambien: actualmente
  solo se mueve hacia arriba y hacia abajo lo que no da buen feeling pues
  parece que no esta usando sus alas para flotar."

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Entrar siempre por el principio: las tiradas suenan todas iguales.
  B. Entrar en cualquier punto, final incluido: la cancion se acaba a mitad
     del giro y la ruleta termina en silencio.
  C. Un bool en vez de un contador: con las dos ruletas abiertas, la primera
     que termina le corta la musica a la otra.
  D. Esperar menos que el crossfade: el relevo se oye por encima.
  E. El gato sin aletear: solo sube y baja, que es el reporte.

Correr: python Tools/sim_cancion_de_la_ruleta.py
"""

import io
import math
import os
import re
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

fallas = []


def chequear(condicion, queja):
    if not condicion:
        fallas.append(queja)
        print('   FALLA: ' + queja)
    return condicion


def leer(ruta):
    with io.open(os.path.join(RAIZ, ruta), encoding='utf-8',
                 errors='ignore') as f:
        return f.read()


def script(nombre):
    texto = leer(os.path.join('Assets', 'Scripts', nombre))
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    texto = re.sub(r'///[^\r\n]*', '', texto)
    return re.sub(r'//[^\r\n]*', '', texto)


def num(texto, patron, nombre):
    m = re.search(patron, texto)
    if m is None:
        fallas.append('no se encontro `%s`' % nombre)
        return 0.0
    return float(m.group(1))


CANCION = script('RouletteSong.cs')
MUSICA = script('PlayerHeadphoneMusic.cs')
GATO_BUFF = script('LuckyCatBuff.cs')
CARTAS = script('MagicCardRoulette.cs')
LOOT = script('LuckyDicePanel.cs')
ARTE = script('CatManualArt.cs')
ALAS = script('CatElectricWings.cs')

print('=' * 74)
print('LA CANCION DE LA RULETA')
print('=' * 74)


# ====================================================== 1. es la misma cancion
print('')
print('1. Es la MISMA cancion del rescate del gato')

RESCATE = re.search(r'Resources\.Load<AudioClip>\("([^"]+)"\)', GATO_BUFF)
RULETA = re.search(r'Resources\.Load<AudioClip>\("([^"]+)"\)', CANCION)

chequear(RESCATE is not None and RULETA is not None,
         'alguna de las dos no carga un clip por nombre')
chequear(RESCATE.group(1) == RULETA.group(1),
         'la ruleta suena otra cancion: "%s" contra "%s" del rescate'
         % (RULETA.group(1), RESCATE.group(1)))

print('')
print('      el rescate carga   Resources/%s' % RESCATE.group(1))
print('      la ruleta carga    Resources/%s   <- la misma' % RULETA.group(1))

chequear('PlayerHeadphoneMusic.TryBeginTrappedCatSong' in CANCION,
         'la ruleta no entra por el mismo relevo que el rescate: se armaria '
         'un segundo sistema de musica')
chequear('PlayerHeadphoneMusic.EndTrappedCatSong' in CANCION,
         'la ruleta no devuelve la musica de antes')


# ====================================================== 2. el punto de entrada
print('')
print('2. Cada tirada entra por otro lado')

COLA = num(CANCION, r'TailReserve = ([0-9]+)f', 'TailReserve')

chequear('Random.Range(0f, usable)' in CANCION,
         'el punto de entrada no se sortea')
chequear('TryBeginTrappedCatSong(AudioClip clip, float startSeconds)' in MUSICA,
         'el gestor de musica no acepta un punto de entrada')
chequear('cat.timeSamples =' in MUSICA,
         'el punto de entrada no se aplica a la fuente')

# El orden importa: con la fuente parada, `timeSamples` se descarta.
cuerpo = MUSICA[MUSICA.index('cat.clip = clip;'):]
cuerpo = cuerpo[:cuerpo.index('SyncTransport();')]
chequear(cuerpo.index('cat.Play();') < cuerpo.index('cat.timeSamples ='),
         'se busca el punto ANTES de arrancar la fuente, y Unity lo descarta '
         'en silencio: la cancion empezaria siempre en cero')

print('')
print('      se busca DESPUES del Play, que es cuando Unity lo acepta   OK')


def entrada(largo, sorteo):
    """La cuenta de `RouletteSong.Begin`."""
    usable = max(0.0, largo - COLA)
    return sorteo * usable if usable > 1.0 else 0.0


# Un giro largo de la ruleta de cartas, para medir si la cancion aguanta.
AUTO = num(CARTAS, r'AutoStop = ([0-9.]+)f', 'AutoStop')
GIRO = AUTO + 4.0

print('')
print('      cancion   entrada peor caso   quedan   alcanza para un giro de %.0f s' % GIRO)
for largo in (60.0, 120.0, 180.0):
    peor = entrada(largo, 1.0)
    quedan = largo - peor
    print('      %-9.0f %-19.0f %-8.0f %s'
          % (largo, peor, quedan, 'si' if quedan >= GIRO else 'NO'))
    chequear(quedan >= GIRO,
             'con una cancion de %.0f s la ruleta puede quedarse en silencio '
             'a mitad del giro' % largo)

# --- CONTROL A: entrar siempre en cero.
chequear(entrada(120.0, 0.5) > 1.0,
         'CONTROL A: el sorteo devuelve cero igual, asi que todas las tiradas '
         'suenan iguales')

# --- CONTROL B: sin reservar la cola.
sin_cola = 120.0 * 1.0
chequear(120.0 - sin_cola < GIRO,
         'CONTROL B: sin reservar cola tambien alcanzaba, asi que la reserva '
         'no hacia falta')
print('')
print('      sin reservar cola, el peor sorteo deja 0 s: la ruleta terminaria')
print('      en silencio (control)')


# ====================================================== 3. el relevo
print('')
print('3. El relevo con la cancion de antes')

ESPERA = num(CANCION, r'LeadInSeconds = ([0-9.]+)f', 'LeadInSeconds')
CROSS = num(MUSICA, r'CrossfadeSeconds = ([0-9.]+)f', 'CrossfadeSeconds')
VUELTA = num(CANCION, r'ReturnFadeSeconds = ([0-9.]+)f', 'ReturnFadeSeconds')

print('')
print('      crossfade del gestor      %.2f s' % CROSS)
print('      espera antes de girar     %.2f s' % ESPERA)
print('      sobra                     %.2f s' % (ESPERA - CROSS))
print('      vuelta al terminar        %.2f s' % VUELTA)

chequear(ESPERA >= CROSS,
         'CONTROL D: se espera %.2f s y el crossfade dura %.2f: la rueda '
         'arranca con el relevo a medias' % (ESPERA, CROSS))
chequear(ESPERA <= 2.0,
         'la espera es de %.2f s: el jugador apreta y no pasa nada durante '
         'demasiado tiempo' % ESPERA)

# La radio vuelve al compas en el que iba, no al principio.
chequear('bookmarkSamples' in MUSICA,
         'la radio no se guarda por donde iba: volveria desde el principio')
print('')
print('      y la radio vuelve por el compas en el que estaba   OK')


# ====================================================== 4. las dos ruletas
print('')
print('4. Las dos ruletas, y las dos a la vez')

for nombre, texto in (('cartas magicas', CARTAS), ('apuesta de loot', LOOT)):
    chequear('RouletteSong.Begin()' in texto, '%s no pone la cancion' % nombre)
    chequear('RouletteSong.End()' in texto, '%s no la devuelve' % nombre)
    print('      %-18s Begin y End   OK' % nombre)

# --- CONTROL C: con un bool, la primera que cierra apaga la otra.
chequear('holders++' in CANCION and 'holders--' in CANCION,
         'CONTROL C: la cancion se maneja con un bool, asi que con las dos '
         'ruletas abiertas la primera que termina le corta la musica a la otra')

print('')
print('      quien pide       contador   suena')
cuenta = 0
for paso in ('cartas Begin', 'loot Begin', 'cartas End', 'loot End'):
    cuenta += 1 if paso.endswith('Begin') else -1
    print('      %-16s %-10d %s' % (paso, cuenta, 'si' if cuenta > 0 else 'no'))

chequear(cuenta == 0, 'el contador no vuelve a cero')
chequear('Forget' in CANCION,
         'al cerrar el libro con una ruleta a medio girar, la cancion se '
         'quedaria puesta para siempre')


# ====================================================== 5. el aleteo
print('')
print('5. El gato usa las alas')

CUADROS = int(num(ARTE, r'FlapFrames = ([0-9]+)', 'FlapFrames'))
POR_SEG = num(CARTAS, r'FlapsPerSecond = ([0-9.]+)f', 'FlapsPerSecond')

chequear('CatManualArt.FamiliarFlap(frame)' in CARTAS,
         'CONTROL E: la ruleta sigue poniendo el mismo dibujo siempre, o sea '
         'que el gato solo sube y baja')
chequear('cat.anchoredPosition = new Vector2(108, -95 + 4f' in CARTAS,
         'se perdio el bamboleo: el gato tiene que seguir flotando ademas de '
         'aletear')

# El recorrido del ala sale del mismo coseno que las alas de verdad.
TOPE = num(ALAS, r'span = Mathf\.Lerp\(1f, ([0-9.]+)f, folded\)', 'span de las alas reales')
TOPE_ARTE = num(ARTE, r'Mathf\.Lerp\(1f, ([0-9.]+)f, folded\)', 'span del aleteo')

chequear(abs(TOPE - TOPE_ARTE) < 1e-6,
         'el aleteo del dibujo pliega hasta %.2f y las alas de verdad hasta '
         '%.2f: dos gestos distintos para el mismo bicho' % (TOPE_ARTE, TOPE))

print('')
print('      cuadro   plegado   envergadura')
anchos = []
for i in range(CUADROS):
    folded = 0.5 - 0.5 * math.cos(i / float(CUADROS) * 2 * math.pi)
    span = 1.0 + (TOPE_ARTE - 1.0) * folded
    anchos.append(span)
    print('      %-8d %-9.2f %.0f%%' % (i, folded, span * 100))

chequear(len(set('%.3f' % a for a in anchos)) > 2,
         'los cuadros del aleteo son casi todos iguales: no se veria batir')
chequear(abs(max(anchos) - 1.0) < 1e-6 and abs(min(anchos) - TOPE_ARTE) < 0.02,
         'el recorrido no llega a los extremos')

print('')
print('      %.1f cuadros por segundo sobre %d posturas = %.1f aleteos/s'
      % (POR_SEG, CUADROS, POR_SEG / CUADROS))
chequear(1.0 <= POR_SEG / CUADROS <= 3.0,
         'el aleteo va a %.1f por segundo: fuera del ritmo de un pajaro chico'
         % (POR_SEG / CUADROS))

# Y el plegado solo toca el ala.
chequear('WingInk = "ncbBj"' in ARTE,
         'el plegado no se limita a los colores del ala: deformaria la cabeza')
chequear('anchor = last + 1' in ARTE,
         'el ala se pliega desde el centro y se despegaria del lomo')

# El gato ya aletea durante la espera, no solo girando.
espera = CARTAS[CARTAS.index('if (leadIn > 0f)'):]
espera = espera[:espera.index('elapsed += dt;')]
chequear('flap += dt' in espera and 'Arrange()' in espera,
         'durante la espera de la musica el gato se queda clavado, y una rueda '
         'quieta con un gato quieto se lee como que el juego se colgo')


# ====================================================== 6. la ruleta de loot
print('')
print('6. En la de loot el gato no aletea, y es correcto')

chequear('guide.gameObject.SetActive(false);' in LOOT,
         'la ruleta de loot dejo de esconder al gato')

print('')
print('      esa tirada esconde al gato para que se vean los dados (ya estaba)')
print('      asi que lo que gana es la musica, no el aleteo')


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print("TODO OK - las dos ruletas ponen la cancion del rescate entrando por un")
print('punto al azar, esperan %.2f s para que el relevo no se oiga, la' % ESPERA)
print("devuelven al compas en que iba, y el gato de la ruleta de cartas bate")
print('las alas %.1f veces por segundo ademas de flotar' % (POR_SEG / CUADROS))
