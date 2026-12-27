# -*- coding: utf-8 -*-
"""El minijuego 1: la vela que se callaba, la guia de billar y la cara del mago.

EL PEDIDO

  "Bug minijuego 1: cuando reanudo en una vela y reboto y vuelvo a chocar con
  la vela, me activa de nuevo el trigger que dice 'aqui vuelves si te caes'."

  "Minijuego 1 que tenga ayuda visual que indique posible trayectoria si player
  golpea al centro de ciertos angulos (...) como si fuera un billar que te dice
  donde va a rebotar la pelota con puntitos o pixeles que indican la
  trayectoria."

  "Minijuego 1 debe mostrar mensajes motivacionales con el sprite de la cara
  del player a la izquierda - como indicando que el player es quien esta
  diciendo esos textos."

QUE SE MIDE

  1. Que el aviso de la vela encendida salga UNA vez, y que el de la vela sin
     pagar siga saliendo siempre.
  2. Que la histeresis sola no alcanzaba: un rebote es una entrada legitima.
  3. Que la guia use LA MISMA fisica que la bola, no numeros propios.
  4. Que la trayectoria dibujada coincida con la que la bola recorreria.
  5. Que la nieve estire la guia, igual que estira el tiro.
  6. Que la guia no cree objetos por cuadro.
  7. Que se vea solo cuando el golpe es posible.
  8. Que las frases de animo existan y no prometan nada.
  9. Que la cara salga del jugador de verdad.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. La histeresis de la vela: deja pasar el rebote.
  B. Una guia con numeros propios: se desfasa al tocar el balance.

Correr: python Tools/sim_billar_minijuego.py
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


def script(nombre):
    with io.open(os.path.join(RAIZ, 'Assets', 'Scripts', nombre),
                 encoding='utf-8', errors='ignore') as f:
        texto = f.read()
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    texto = re.sub(r'///[^\r\n]*', '', texto)
    return re.sub(r'//[^\r\n]*', '', texto)


def num(texto, patron, nombre):
    m = re.search(patron, texto)
    if m is None:
        fallas.append('no se encontro `%s`' % nombre)
        return 0.0
    return float(m.group(1))


JUEGO = script('BalanceMiniGame.cs')
VELA = script('MiniGameCandle.cs')
GUIA = script('MiniGameAimGuide.cs')
BOLA = script('AbilityBookBall.cs')
DAGA = script('AbilityBookDagger.cs')
FRASES = script('MiniGamePhrases.cs')

LLEGADA = num(VELA, r'ReachDistance = ([0-9.]+)f', 'ReachDistance')
SALIDA = num(VELA, r'LeaveDistance = ([0-9.]+)f', 'LeaveDistance')
GOLPE = num(BOLA, r'HitSpeed = ([0-9.]+)f', 'HitSpeed')
PISO = num(BOLA, r'GroundDrag = ([0-9.]+)f', 'GroundDrag')
NIEVE = num(BOLA, r'SnowDrag = ([0-9.]+)f', 'SnowDrag')
REBOTE = num(JUEGO, r'BallBounciness = ([0-9.]+)f', 'BallBounciness')
RADIO = num(BOLA, r'FootprintRadius = ([0-9.]+)f', 'FootprintRadius')
PUNTOS = num(GUIA, r'MaxDots = ([0-9]+)', 'MaxDots')
SEPARACION = num(GUIA, r'DotSpacing = ([0-9.]+)f', 'DotSpacing')

print('=' * 74)
print('EL MINIJUEGO 1: LA VELA, EL BILLAR Y LA CARA')
print('=' * 74)
print('')
print('   el golpe sale a %.0f celdas/s y frena a %.0f (nieve: %.1f)'
      % (GOLPE, PISO, NIEVE))


# ====================================================== 1. y 2. la vela
print('')
print('1. El aviso de la vela encendida sale una sola vez')

chequear('if (!litNoticeShown.Add(index)) return;' in JUEGO,
         'el aviso de la vela encendida se puede repetir')
chequear('HashSet<int> litNoticeShown' in JUEGO,
         'no se lleva registro de que velas ya avisaron')

# Y la vela SIN pagar sigue preguntando cada vez: ahi si hay que decidir.
pago = JUEGO[JUEGO.index('MiniGameCheckpoints.Spot spot = plan[index];'):]
pago = pago[:pago.index('\n    }')]
chequear('litNoticeShown' not in pago,
         'la vela sin pagar tambien se callaria, y ahi SI hay una decision '
         'que puede cambiar')
print('      la encendida avisa una vez; la sin pagar pregunta siempre   OK')

print('')
print('2. La histeresis sola no alcanzaba')


def rebote_cruza(distancias):
    """`MiniGameCandle.Update`: entra a 0.75, sale a 1.15. Cuenta cuantas
    veces se dispara `Arrive` con esa secuencia de distancias."""
    cerca = False
    disparos = 0

    for d in distancias:
        if cerca:
            if d > SALIDA:
                cerca = False
            continue

        if d > LLEGADA:
            continue

        cerca = True
        disparos += 1

    return disparos


# Reaparece EN la vela, golpea, rebota contra la pared y vuelve.
rebote = [0.0, 0.2, 0.6, 1.0, 1.4, 1.8, 1.4, 1.0, 0.6, 0.2]
disparos = rebote_cruza(rebote)

print('      un rebote (0 -> 1.8 -> 0 celdas): %d disparos del cartel'
      % disparos)
chequear(disparos >= 2,
         'CONTROL A: la histeresis ya frenaba el rebote, asi que el registro '
         'de avisos no hacia falta')

# Y quieta al borde, la histeresis SI sirve y se queda.
temblor = [0.74, 0.76, 0.74, 0.76, 0.74, 0.76]
chequear(rebote_cruza(temblor) == 1,
         'la histeresis dejo de servir para la bola temblando en el borde')
print('      y sigue sirviendo para la bola temblando en el borde: 1 disparo')
print('      OK')


# ====================================================== 3. a 5. el billar
print('')
print('3. La guia corre la fisica de la bola, no una propia')

chequear('AbilityBookBall.HitSpeed' in GUIA,
         'CONTROL B: la guia tiene su propia velocidad de golpe')
chequear('AbilityBookBall.GroundDragValue' in GUIA
         and 'AbilityBookBall.SnowDragValue' in GUIA,
         'CONTROL B: la guia tiene su propio rozamiento')
chequear('AbilityBookBall.FootprintRadius' in GUIA,
         'la guia no usa el radio del cuerpo de la bola: rozaria donde la '
         'bola no roza')
chequear('BallBounciness' in GUIA or 'bounciness' in GUIA,
         'la guia no usa el rebote del material')
chequear('bounciness = BallBounciness' in JUEGO,
         'el material y la guia leen rebotes distintos')
print('      velocidad, rozamiento, radio y rebote: los cuatro salen de la')
print('      bola   OK')


# ====================================================== la trayectoria, medida
def recorrido(drag, velocidad):
    """Con rozamiento lineal, la distancia hasta frenar es v^2 / (2a)."""
    return velocidad * velocidad / (2.0 * drag)


def simular_bola(drag, velocidad, pasos=4000):
    """La bola de verdad: `MoveTowards(velocity, 0, drag * dt)` cuadro a
    cuadro. Es la cuenta que corre `AbilityBookBall.FixedUpdate`."""
    dt = 1.0 / 50.0           # el paso fijo de Unity
    v = velocidad
    distancia = 0.0

    for _ in range(pasos):
        if v <= 0.0:
            break
        distancia += v * dt
        v = max(0.0, v - drag * dt)

    return distancia


print('')
print('4. Lo que la guia dibuja es lo que la bola recorre')
print('')
print('      suelo     formula   bola cuadro a cuadro   diferencia')

for nombre, drag in (('firme', PISO), ('nieve', NIEVE)):
    formula = recorrido(drag, GOLPE)
    real = simular_bola(drag, GOLPE)
    error = abs(formula - real) / real * 100

    print('      %-9s %-9.2f %-22.2f %.1f%%' % (nombre, formula, real, error))

    chequear(error < 12,
             'en %s la guia promete %.2f celdas y la bola recorre %.2f: un '
             '%.0f%% de error' % (nombre, formula, real, error))

print('')
print('      la diferencia es el redondeo del ultimo cuadro, no un modelo')
print('      distinto   OK')

print('')
print('5. La nieve estira la guia igual que estira el tiro')

estira = recorrido(NIEVE, GOLPE) / recorrido(PISO, GOLPE)
print('      sobre nieve el tiro llega %.1f veces mas lejos, y la guia tambien'
      % estira)
chequear(estira > 3,
         'la nieve no estira el tiro: el factor es %.1f' % estira)
chequear('map.HasSnow(point)' in GUIA,
         'la guia no pregunta por la nieve, asi que sobre hielo mentiria por '
         'un factor de %.1f' % estira)


# ====================================================== 6. y 7.
print('')
print('6. La guia no crea objetos por cuadro')

chequear('new GameObject' in GUIA[GUIA.index('private void Build()'):
                                  GUIA.index('public void Hide()')],
         'los puntos no se crean en el armado')
mostrar = GUIA[GUIA.index('public void Show(Vector2 direction)'):]
chequear('new GameObject' not in mostrar,
         'la guia crea objetos cada cuadro mientras el jugador apunta')
chequear('Instantiate' not in GUIA, 'la guia instancia algo por cuadro')
print('      %d puntos creados una vez y reusados, siempre los mismos' % PUNTOS)

# Y LLEGAN HASTA EL FINAL, tambien sobre nieve: con separacion fija cubrian
# 8.8 celdas contra las 17.3 que el tiro recorre sobre hielo.
chequear('totalRunway / MaxDots' in GUIA,
         'la separacion es fija: sobre nieve la guia se corta a mitad de '
         'camino, que es justo donde mas falta hace')
fijo = PUNTOS * SEPARACION
print('      con separacion fija llegaban a %.1f celdas y el tiro sobre nieve'
      % fijo)
print('      recorre %.1f: ahora la separacion se estira   OK'
      % recorrido(NIEVE, GOLPE))
chequear(fijo < recorrido(NIEVE, GOLPE),
         'CONTROL: la separacion fija ya alcanzaba, asi que estirarla no '
         'hacia falta')

print('')
print('7. Se ve solo cuando el golpe es posible')

chequear('if (inReach && cooldown <= 0f) guide.Show(' in DAGA,
         'la guia se dibuja aunque el golpe no pueda salir')
chequear('else guide.Hide();' in DAGA,
         'la guia no se apaga cuando el golpe deja de ser posible')
chequear('if (guide != null) guide.Hide();' in DAGA,
         'la guia se queda dibujada con el juego pausado o el raton afuera')
print('      fuera de alcance o enfriando, no hay linea   OK')


# ====================================================== 8. y 9.
print('')
print('8. Las frases de animo')

chequear('Situation.Animo' in FRASES, 'no existe la situacion de animo')
chequear('Register(Game, Situation.Animo' in FRASES,
         'el minijuego 1 no tiene banco de frases de animo')

banco = FRASES[FRASES.index('Register(Game, Situation.Animo'):]
banco = banco[:banco.index('});')]
lineas = re.findall(r'"([^"]+)"', banco)

print('      %d frases, por ejemplo: %s' % (len(lineas), lineas[0]))
chequear(len(lineas) >= 6,
         'con %d frases se repiten enseguida' % len(lineas))

# Ninguna promete que falta poco.
for frase in lineas:
    bajo = frase.lower()
    chequear('ya casi' not in bajo and 'falta poco' not in bajo,
             'la frase "%s" promete que falta poco, y el desafio puede ser '
             'largo' % frase)

chequear('MinCheerSeconds' in JUEGO and 'MaxCheerSeconds' in JUEGO,
         'el animo no tiene reloj propio: saldria pegado a otra frase')
chequear('cheerIn = Random.Range(MinCheerSeconds, MaxCheerSeconds);' in
         JUEGO[JUEGO.index('private void Say(string phrase)'):],
         'cualquier otra frase no corre el animo, asi que puede salir dos '
         'segundos despues de una disculpa')
print('      con reloj propio, y cualquier otra frase lo corre   OK')

print('')
print('9. La cara es la del jugador de verdad')

chequear('BuildPhraseFace' in JUEGO, 'no hay cara al lado de la frase')
chequear('GameObject.FindWithTag("Player")' in
         JUEGO[JUEGO.index('private static Sprite PlayerFaceSprite'):],
         'la cara no sale del jugador de la escena: un retrato aparte se '
         'quedaria con la skin vieja')
chequear('TextAnchor.LowerLeft' in JUEGO,
         'la frase sigue centrada, lejos de la cara que la dice')
chequear('10f + FaceSize + FaceGap' in JUEGO,
         'el texto no deja hueco para la cara: se encimarian')
print('      el sprite vivo del mago, y la frase arranca a su lado   OK')


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - la vela avisa una vez, la guia dibuja la misma fisica que')
print('la bola (%.1f celdas en firme, %.1f en nieve) y el mago anima con su'
      % (recorrido(PISO, GOLPE), recorrido(NIEVE, GOLPE)))
print('cara al lado')
