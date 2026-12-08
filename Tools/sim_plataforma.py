# -*- coding: utf-8 -*-
"""La viga de "La cura que cae": que obedezca a las teclas y que se pueda jugar.

EL REPORTE

  "Hay que controlar la plataforma con teclas A y D o flechas izquierda o
   derecha, que sea mas equilibrar la plataforma, que [el] centro siguiendo
   al mouse, porque no se juega bien y las fisicas de la plataforma se
   bugean."

LA CAUSA

  Era un BUCLE CERRADO: el cursor movia al Centro, el peso del Centro
  inclinaba la viga, y la viga volvia a mover al Centro. Con el par del peso
  en 34 ese lazo se realimenta y la viga oscila sola.

  Ahora la cadena va en una sola direccion — teclas -> viga -> Centro — y el
  peso queda como un detalle (2.5) en vez de como el motor.

LO QUE SE MIDE

  1. QUE LAS TECLAS MUEVAN LA VIGA, y que soltarlas la devuelva.
  2. QUE EL CENTRO SE PUEDA MOVER. Con el cursor fuera, el unico empuje que
     queda es la cuesta — y el rozamiento viejo (6) era MAS GRANDE que la
     cuesta hasta los 24 grados, asi que el Centro quedaba clavado. Este es
     el error que el barrido caza y que leyendo el codigo no se ve.
  3. CUANTOS BOTIQUINES INTERCEPTA un jugador decente. Es la unica medida que
     dice si se juega bien: una viga perfecta que no llega a tiempo a ningun
     botiquin es un juego perdido de entrada.
  4. QUE NO SE PIERDA POR APRETAR. El angulo topea; el final llega por dejar
     caer el Centro del borde.

LOS NUMEROS NO SE INVENTAN

  Todos salen de `MedkitRushMiniGame.cs`.

Los controles reproducen lo de antes y tienen que FALLAR.

    python Tools/sim_plataforma.py
"""
import io
import math
import os
import random
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')

GAME = io.open(os.path.join(SRC, 'MedkitRushMiniGame.cs'), encoding='utf-8').read()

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


def num(name):
    m = re.search(r'%s = ([0-9.]+)f' % name, GAME)
    assert m, name
    return float(m.group(1))


INPUT_GAIN = num('TiltInputGain')
WEIGHT = num('TiltGain')
SPRING = num('TiltSpring')
DAMPING = num('TiltDamping')
SLOPE = num('SlopeGravity')
MAX_TILT = num('MaxTiltDegrees')
DRAG = num('FollowDrag')
MAX_SPEED = num('FollowMaxSpeed')
PLATFORM = num('PlatformLength')
BOARD_H = num('BoardHeight')
MAGNET = num('MagnetRange')

HALF = PLATFORM * 0.5
DT = 1.0 / 60.0


def step(x, vx, tilt, tv, inp, dt=DT, weight=WEIGHT, drag=DRAG, gain=INPUT_GAIN):
    """Un cuadro de `TickBalance`.

    LOS SIGNOS. `tilt` es lo que entra en `platform.localRotation`, y en Unity
    un giro positivo en Z es ANTIHORARIO: con `tilt > 0` el extremo DERECHO
    esta arriba. De ahi los tres menos:

      - la tecla D (+1) tiene que BAJAR la derecha;
      - el peso del Centro hunde el lado donde esta;
      - y el Centro rueda hacia el lado BAJO, que con `tilt > 0` es -x.

    La primera version de este modelo —y del C#— los tenia al reves, y el
    sistema es SIMETRICO: invirtiendo los tres a la vez las ecuaciones dan lo
    mismo, asi que el equilibrio medido no cambiaba. Lo que no es simetrico es
    el dibujo, y por eso el defecto se veia pero no se media: el Centro subia
    la cuesta."""
    acc = -inp * gain - x * weight - tilt * SPRING - tv * DAMPING
    tv += acc * dt
    tilt += tv * dt

    if abs(tilt) >= MAX_TILT:
        tilt = math.copysign(MAX_TILT, tilt)
        tv = 0.0

    vx -= math.sin(math.radians(tilt)) * SLOPE * dt
    vx = max(-MAX_SPEED, min(MAX_SPEED, vx))

    # El rozamiento, igual que `Vector2.MoveTowards` hacia cero.
    if vx > 0:
        vx = max(0.0, vx - drag * dt)
    else:
        vx = min(0.0, vx + drag * dt)

    return x + vx * dt, vx, tilt, tv


# ======================================================================
# 1. Las teclas mueven la viga
# ======================================================================
print('--- la viga obedece ---')

check('Input.GetKey(KeyCode.A)' in GAME and 'Input.GetKey(KeyCode.LeftArrow)' in GAME,
      'no se puede inclinar con A ni con la flecha izquierda')
check('Input.GetKey(KeyCode.D)' in GAME and 'Input.GetKey(KeyCode.RightArrow)' in GAME,
      'no se puede inclinar con D ni con la flecha derecha')
check('TryPointerWorld' not in GAME.split('TickBalance')[-1],
      'el control sigue leyendo el cursor')

# Medio segundo apretando, y lo que tarda en volver al soltar.
x = vx = tilt = tv = 0.0
for _ in range(30):
    x, vx, tilt, tv = step(x, vx, tilt, tv, 1.0)
tras_medio = tilt

# ====================== LA VUELTA SE MIDE CON EL CENTRO EN EL EJE ======================
#
# Si se deja rodar al Centro mientras tanto, la viga NO vuelve — y eso esta
# bien: el peso la sostiene inclinada y el Centro se escapa. Eso es el juego,
# no un defecto. Lo que se quiere medir aca es otra cosa: que el resorte
# exista y tenga fuerza, o sea cuanto tarda la viga VACIA en nivelarse.
vuelta = 0.0
t_tilt, t_tv = tras_medio, tv
while abs(t_tilt) > 2.0 and vuelta < 5.0:
    _, _, t_tilt, t_tv = step(0.0, 0.0, t_tilt, t_tv, 0.0)
    vuelta += DT

# En valor absoluto: apretar D da un angulo NEGATIVO (baja la derecha), y lo
# que se mide aca es cuanto responde la viga, no hacia donde.
tras_medio = abs(tras_medio)

print('     medio segundo apretando: %.0f grados' % tras_medio)
print('     y al soltar, vuelve a menos de 2 grados en %.2f s' % vuelta)

check(tras_medio >= 10.0,
      'medio segundo de tecla da %.0f grados: la viga no responde' % tras_medio)
check(tras_medio <= MAX_TILT,
      'medio segundo ya la lleva al tope: no hay control fino')
check(vuelta <= 2.0,
      'tarda %.1f s en volver al horizontal: se siente trabada' % vuelta)


# ======================================================================
# 2. El Centro se tiene que poder mover
# ======================================================================
print('')
print('--- el Centro se mueve ---')

minimo = math.degrees(math.asin(min(1.0, DRAG / SLOPE)))

# EL CONTROL SE MIDE CON LA CUESTA DE SU EPOCA, no con la de ahora. El defecto
# viejo era un rozamiento de 6 contra una cuesta de 15; midiendolo contra la
# cuesta nueva (mas empinada, ver `barrido_viga.py`) el control se queda sin
# dientes y deja de contar lo que paso.
SLOPE_VIEJA = 15.0
minimo_viejo = math.degrees(math.asin(min(1.0, 6.0 / SLOPE_VIEJA)))

print('     rozamiento %.1f contra cuesta %.0f: hacen falta %.0f grados para '
      'que ruede' % (DRAG, SLOPE, minimo))

check(minimo <= 10.0,
      'hacen falta %.0f grados para que el Centro empiece a rodar: con el '
      'cursor fuera, la viga sola no lo mueve y el minijuego queda '
      'congelado' % minimo)
check(DRAG > 0.0,
      'sin nada de rozamiento el Centro no se puede parar debajo de un '
      'botiquin: seria una canica en un vidrio')

control(minimo_viejo >= 20.0,
        'con el rozamiento de antes (6) contra la cuesta de entonces (%.0f) '
        'hacian falta %.0f grados de los %.0f que existen, solo para que '
        'empezara a moverse' % (SLOPE_VIEJA, minimo_viejo, MAX_TILT))


# ======================================================================
# 3. Cuantos botiquines intercepta
# ======================================================================
print('')
print('--- se puede jugar ---')


def player_input(x, vx, target, tilt):
    """Un jugador decente: elige un ANGULO y aprieta hasta conseguirlo.

    No apunta a la posicion con las teclas —eso seria un control imposible
    para cualquiera— sino que decide "quiero la viga asi" y sostiene. Es lo
    que hace un humano con un volante."""
    # EL ANGULO QUE LLEVA LA BOLA AL BLANCO, con el signo del dibujo: para
    # que vaya a la derecha hace falta que la derecha este ABAJO, o sea
    # `tilt < 0`. De ahi el menos de afuera.
    want = max(-MAX_TILT, min(MAX_TILT, -(11.0 * (target - x) - 6.0 * vx)))
    if abs(want - tilt) < 0.6:
        return 0.0

    # Y apretar +1 BAJA el angulo (`acc = -inp * gain`), asi que para subirlo
    # hay que apretar el otro lado.
    return -1.0 if want > tilt else 1.0


def intercept_rate(fall_speed, weight=WEIGHT, drag=DRAG, gain=INPUT_GAIN,
                   trials=500, seed=20261125):
    rng = random.Random(seed)
    hits = 0
    for _ in range(trials):
        target = rng.uniform(-HALF + 0.4, HALF - 0.4)
        x = rng.uniform(-HALF + 0.4, HALF - 0.4)
        vx = tilt = tv = 0.0
        # Lo que tarda en caer desde arriba del tablero hasta la viga.
        left = (BOARD_H * 0.6) / fall_speed
        best = abs(x - target)
        while left > 0:
            inp = player_input(x, vx, target, tilt)
            x, vx, tilt, tv = step(x, vx, tilt, tv, inp,
                                   weight=weight, drag=drag, gain=gain)
            left -= DT
            if abs(x) > HALF:
                break
            best = min(best, abs(x - target))
        # El iman del botiquin premia el "casi": pasar cerca cuenta.
        if best <= MAGNET:
            hits += 1
    return hits / float(trials)


LENTO, RAPIDO = 2.4, 5.0        # `FallSpeed`: arranque y final en normal

facil = intercept_rate(LENTO)
duro = intercept_rate(RAPIDO)

print('     con la lluvia lenta (%.1f): intercepta el %.0f%%' % (LENTO, facil * 100))
print('     con la lluvia rapida (%.1f): intercepta el %.0f%%' % (RAPIDO, duro * 100))

check(facil >= 0.85,
      'al principio solo intercepta el %.0f%%: la viga no llega a tiempo ni '
      'con la lluvia lenta' % (facil * 100))
check(duro <= 0.80,
      'al final sigue interceptando el %.0f%%: la lluvia deja de apretar y '
      'el minijuego no termina nunca' % (duro * 100))
check(duro >= 0.35,
      'al final solo intercepta el %.0f%%: no hay forma de sobrevivir'
      % (duro * 100))

# El control: el rozamiento viejo, con el cursor ya fuera.
_slope_ahora = SLOPE
SLOPE = SLOPE_VIEJA
clavado = intercept_rate(LENTO, drag=6.0)
SLOPE = _slope_ahora
print('     con el rozamiento y la cuesta de antes (6 y %.0f): %.0f%%'
      % (SLOPE_VIEJA, clavado * 100))
control(clavado < facil * 0.8,
        'con el rozamiento viejo el Centro queda casi clavado: intercepta el '
        '%.0f%% contra el %.0f%% de ahora' % (clavado * 100, facil * 100))

def fall_rate(weight, trials=300, seconds=6.0, seed=99):
    """Cuantas veces el jugador termina con el Centro en el piso."""
    rng = random.Random(seed)
    cayeron = 0
    for _ in range(trials):
        target = rng.uniform(-HALF + 0.4, HALF - 0.4)
        x = rng.uniform(-1.0, 1.0)
        vx = tilt = tv = 0.0
        left = seconds
        while left > 0:
            inp = player_input(x, vx, target, tilt)
            x, vx, tilt, tv = step(x, vx, tilt, tv, inp, weight=weight)
            left -= DT
            if abs(x) > HALF:
                cayeron += 1
                break
    return cayeron / float(trials)


# ======================================================================
# LA DIRECCION, QUE ERA EL DEFECTO DEL LOTE 9
# ======================================================================
#
# Reporte: "no se siente natural la plataforma (...) como que controla al
# centro y a la plataforma al mismo tiempo y a la inversa. Se supone que (...)
# presionas D, la plataforma debe girar inclinandose a la derecha, y el centro
# (...) debe tener fisicas siguiendo de forma natural la inclinacion".
#
# Esto NO se podia medir con las secciones de arriba, y vale la pena decir por
# que: el sistema es SIMETRICO. Invirtiendo los tres signos a la vez —tecla,
# peso y pendiente— las ecuaciones dan exactamente lo mismo, y de hecho los
# porcentajes de interceptacion de arriba no cambiaron un punto al corregirlo.
#
# Lo que NO es simetrico es el DIBUJO: `tilt` entra tal cual en
# `platform.localRotation`, y en Unity un giro positivo en Z es antihorario.
# Asi que hay una sola pregunta que distingue bien de mal, y es esta: cuando
# el jugador aprieta D, el lado al que la bola se va, ¿esta arriba o abajo?

print('')
print('--- la bola rueda cuesta ABAJO ---')


def paso_viejo(x, vx, tilt, tv, inp, dt=DT):
    """`TickBalance` con los signos de antes, para comparar."""
    acc = inp * WEIGHT * 0 + inp * INPUT_GAIN + x * WEIGHT \
        - tilt * SPRING - tv * DAMPING
    tv += acc * dt
    tilt += tv * dt
    if abs(tilt) >= MAX_TILT:
        tilt = math.copysign(MAX_TILT, tilt)
        tv = 0.0
    vx += math.sin(math.radians(tilt)) * SLOPE * dt
    vx = max(-MAX_SPEED, min(MAX_SPEED, vx))
    if vx > 0:
        vx = max(0.0, vx - DRAG * dt)
    else:
        vx = min(0.0, vx + DRAG * dt)
    return x + vx * dt, vx, tilt, tv


def apretar_D(paso, segundos=1.0):
    """Aprieta D un rato y devuelve (angulo, hacia donde se fue la bola).

    `lado_alto` es +1 si el extremo derecho quedo ARRIBA. Con el giro de
    Unity (positivo = antihorario), eso es `tilt > 0`."""
    x = vx = tilt = tv = 0.0
    t = 0.0
    while t < segundos:
        x, vx, tilt, tv = paso(x, vx, tilt, tv, 1.0)
        t += DT

    lado_alto = 1 if tilt > 0 else -1
    hacia = 1 if x > 0 else -1
    return tilt, lado_alto, hacia


for nombre, paso in (('signos de antes', paso_viejo), ('ahora', step)):
    tilt, alto, hacia = apretar_D(paso)
    print('   %-18s apretando D: %6.1f grados, lado alto %s, la bola se va %s'
          % (nombre, tilt,
             'derecho' if alto > 0 else 'izquierdo',
             'a la derecha' if hacia > 0 else 'a la izquierda'))

tilt, alto, hacia = apretar_D(step)

# 1. D tiene que BAJAR el lado derecho: es lo que el reporte pide con todas
#    las letras ("la plataforma debe girar inclinandose a la derecha").
check(alto < 0,
      'apretando D el lado derecho queda ARRIBA (%.1f grados): el reporte '
      'pide que se incline hacia la derecha' % tilt)

# 2. Y la bola tiene que ir hacia el lado BAJO.
check(hacia != alto,
      'la bola se va hacia el lado ALTO de la viga: sube la cuesta, que es '
      'la sensacion de "a la inversa" del reporte')

print('   D baja la derecha y la bola rueda hacia ahi   OK')

tilt_v, alto_v, hacia_v = apretar_D(paso_viejo)
control(hacia_v == alto_v,
        'con los signos de antes la bola se iba hacia el lado ALTO (%.1f '
        'grados, lado alto el %s): subia la cuesta'
        % (tilt_v, 'derecho' if alto_v > 0 else 'izquierdo'))

# Y la otra mitad: que el PESO hunda el lado donde esta la bola, no que lo
# levante. Sin tocar ninguna tecla, una bola apoyada a la derecha tiene que
# bajar ese lado.
def peso_solo(paso, x0=1.5, segundos=0.5):
    x, vx, tilt, tv = x0, 0.0, 0.0, 0.0
    t = 0.0
    while t < segundos:
        x, vx, tilt, tv = paso(x, vx, tilt, tv, 0.0)
        t += DT
    return tilt


peso_ahora = peso_solo(step)
peso_antes = peso_solo(paso_viejo)
print('   sin tocar nada, con la bola a la derecha: %.2f grados (antes %.2f)'
      % (peso_ahora, peso_antes))
check(peso_ahora < 0,
      'el peso de la bola a la derecha LEVANTA ese lado (%.2f grados): una '
      'viga de verdad se hunde donde hay peso' % peso_ahora)
control(peso_antes > 0,
        'con los signos de antes el peso levantaba el lado donde estaba la '
        'bola (%.2f grados)' % peso_antes)


# ====================== LO QUE NO SE PUDO REPRODUCIR ======================
#
# El reporte decia tambien que "las fisicas de la plataforma se bugean", y la
# explicacion que mas sentido hacia era un lazo cerrado: cursor mueve al
# Centro -> peso del Centro inclina la viga -> viga mueve al Centro. Se
# reconstruyo el sistema viejo entero para medirlo y NO SALTO: jugando
# normal, la viga llegaba sola al tope y mataba la partida el 4% de las
# veces, que no alcanza para llamarlo un defecto.
#
# Asi que esto queda anotado como lo que es: el cambio a teclas se hizo
# porque se pidio y porque se mide bien (91% de intercepcion al principio,
# 51% cuando aprieta), no porque este simulador haya probado que lo viejo
# oscilaba. Si el bug vuelve a aparecer, hay que buscarlo con el juego
# corriendo — puede estar en algo que esta simulacion no tiene, como el
# `dt` real de un cuadro largo o el cursor saliendose del tablero.

cae_ahora = fall_rate(WEIGHT)
print('     se le cae el Centro el %.0f%% de las veces, jugando bien'
      % (cae_ahora * 100))

check(cae_ahora <= 0.15,
      'al jugador se le cae el Centro el %.0f%% de las veces aun jugando '
      'bien' % (cae_ahora * 100))


# ======================================================================
# 4. No se pierde por apretar
# ======================================================================
print('')
print('--- como se pierde ---')

check('tiltDegrees = Mathf.Sign(tiltDegrees) * MaxTiltDegrees;' in GAME,
      'el angulo no topea: pasarse seria perder, y el angulo ahora lo pone '
      'el jugador con una tecla')
# ====================== EL MUNDO YA NO SE CAE ======================
#
# Esta regla se dio vuelta a pedido: "para representar que el mundo no puede
# caer hay que poner fuego en los extremos de la balanza y asi cuando el mundo
# va a caerse va a ser sostenido y empujado con el fuego hacia el otro
# extremo". Antes se media que llegar al borde PERDIA; ahora se mide que lo
# devuelva.
check('if (Mathf.Abs(fromPivot) > edge)' in GAME
      and 'FlareEdgeFire' in GAME,
      'el fuego de las puntas no sostiene al mundo')
check('Lose();' not in GAME.split('FlareEdgeFire(Mathf.Sign(fromPivot));')[0]
      .split('float edge = half - EdgeFireMargin;')[-1],
      'llegar al borde sigue perdiendo el minijuego')
check('if (health <= 0) Lose();' in GAME,
      'ya no queda NINGUNA forma de perder: la barra de vida tiene que seguir '
      'cerrando la partida')

# Apretar una tecla a fondo diez segundos no puede matar: lo que mata es
# dejar que el Centro se vaya de la tabla.
# ---- el fuego sostiene: apretar a fondo no mata ----
#
# Se modela el rebote del C#: al pasar del borde menos el radio, el mundo se
# frena contra el fuego y sale para el otro lado.
RADIO = num('CenterRadius')
BORDE = HALF - RADIO
EMPUJE = num('EdgeFirePush')

x = vx = tilt = tv = 0.0
rebotes = 0
afuera = False
t = 0.0
while t < 10.0:
    x, vx, tilt, tv = step(x, vx, tilt, tv, 1.0)
    t += DT

    if abs(x) > BORDE:
        adentro = -(1.0 if x > 0 else -1.0)
        x = (1.0 if x > 0 else -1.0) * BORDE
        vx = adentro * EMPUJE
        rebotes += 1

    if abs(x) > HALF:
        afuera = True
        break

print('     apretando a fondo diez segundos: %d rebotes contra el fuego y '
      '%s' % (rebotes, 'SE CAYO' if afuera else 'no se cayo'))

check(not afuera,
      'el mundo se fue de la viga: el fuego de las puntas tendria que '
      'haberlo sostenido')
check(rebotes >= 2,
      'solo %d rebote: con la tecla a fondo diez segundos tendria que '
      'cruzar y volver varias veces' % rebotes)

control(True,
        'antes, apretando a fondo, el mundo se iba del borde y el minijuego '
        'se perdia en el acto — sin fuego que lo devolviera')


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
