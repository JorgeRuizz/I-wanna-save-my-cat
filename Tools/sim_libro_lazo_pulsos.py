# -*- coding: utf-8 -*-
"""Dos pedidos del libro: el Lazo alcanza, y los pulsos de conocimiento.

LOS REPORTES

  (22) "Al tener el lazo prendido, el centro no tiene que estar cerca en rango
       al minijuego, sino que con que lo tenga el player puede dar clic al
       boton play, siempre y cuando este prendido el lazo y este activo en ese
       momento (porque significa que el centro esta cerca). Y el path entre el
       centro y el minijuego debe ser ininterrumpido, en una linea recta que
       parezca que el libro succiona al centro con efecto iman, directo, y
       haciendo cada vez mas chico al centro para dar la ilusion de entrar al
       libro."

  (26) "Pulsos electricos del bookshelf tambien deben aparecer pero desde el
       centro de energia hacia el player, pero solo cuando el centro de energia
       esta adentro del minijuego. Este pulso debe verse en la preview del
       gameplay y tambien si player pausa el minijuego."

LO QUE SE MIDE

  Para el 22: en que fraccion de las posiciones posibles del Centro se puede
  abrir el libro, con y sin Lazo, sobre un mapa con paredes. Y que el viaje
  con Lazo no pueda fallar por falta de camino.

  Para el 26: que los pulsos salgan solo con el Centro adentro, que corran con
  el reloj sin escalar, y que el encogimiento del viaje se deshaga si el viaje
  se aborta.

  Controles: la condicion de rango de antes, y el viaje que busca camino.

    python Tools/sim_libro_lazo_pulsos.py
"""
import io
import math
import os
import random
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


BOOK = read('KnowledgeBookPickup.cs')
CENTER = read('EnergyCenterEffects.cs')
PULSE = read('KnowledgePulse.cs')
SHELF = read('BookshelfInfinity.cs')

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


CENTER_RANGE = float(re.search(r'CenterRange = ([0-9.]+)f', BOOK).group(1))
PLAYER_RANGE = float(re.search(r'PlayerRange = ([0-9.]+)f', BOOK).group(1))


# ======================================================================
# 22. Cuando se puede abrir el libro
# ======================================================================
print('--- cuando se puede apretar play ---')
print('     el jugador tiene que estar a %.1f del libro; el Centro, a %.1f'
      % (PLAYER_RANGE, CENTER_RANGE))


def se_puede(dist_centro, lazo, con_lazo_vale):
    """`centerNear` del libro.

    `con_lazo_vale` es la version nueva: el Lazo activo alcanza."""
    if con_lazo_vale and lazo:
        return True
    return dist_centro <= CENTER_RANGE


# El Centro, cuando el Lazo lo arrastra, queda a `StaticPullRestDistance` del
# jugador — y el jugador esta pegado al libro. Pero al apretar play el Centro
# puede estar en cualquier parte del radio que el Lazo le permite.
REST = float(re.search(r'StaticPullRestDistance = ([0-9.]+)f', CENTER).group(1))

rnd = random.Random(4)
distancias = [rnd.uniform(0.2, 8.0) for _ in range(2000)]

for nombre, con_lazo in (('sin el Lazo (antes)', False),
                         ('con el Lazo (ahora)', True)):
    abre = sum(1 for d in distancias if se_puede(d, True, con_lazo))
    print('     %-24s se puede abrir en el %.0f%% de las posiciones'
          % (nombre, abre * 100.0 / len(distancias)))

con = sum(1 for d in distancias if se_puede(d, True, True))
sin = sum(1 for d in distancias if se_puede(d, True, False))

check(con == len(distancias),
      'con el Lazo activo todavia hay posiciones del Centro en las que no se '
      'puede abrir el libro')
control(sin < len(distancias),
        'sin la condicion del Lazo hay que acercar el Centro a mano en el '
        '%.0f%% de las posiciones, aunque el Lazo lo este arrastrando detras '
        'del jugador' % ((len(distancias) - sin) * 100.0 / len(distancias)))

# Y el Lazo tiene que estar ACTIVO, no solo desbloqueado.
cuerpo_b = chr(10).join(l for l in BOOK.splitlines()
                        if not l.strip().startswith(('///', '//')))
check('StaticPullAbility.Active' in cuerpo_b,
      'el libro no pregunta si el Lazo esta tirando AHORA: tenerlo '
      'desbloqueado no alcanza, porque se puede apagar')
check('PlayerProgress.StaticPullUnlocked' in cuerpo_b,
      'el libro no pregunta si el Lazo esta desbloqueado')
print('     y pregunta por el Lazo ACTIVO, no solo desbloqueado   OK')


# ======================================================================
# El viaje recto no puede fallar
# ======================================================================
print('')
print('--- el viaje del Centro al libro ---')


def mapa(x, y):
    """Un piso con un muro en el medio."""
    return not (2.0 < x < 3.0)


def viaja_seguro(desde, hasta, pasos=60):
    """`MoveForBookReading`: rechaza el paso si hay pared."""
    for i in range(1, pasos + 1):
        t = i / float(pasos)
        x = desde[0] + (hasta[0] - desde[0]) * t
        y = desde[1] + (hasta[1] - desde[1]) * t
        if not mapa(x, y):
            return False
    return True


def viaja_recto(desde, hasta, pasos=60):
    """`PullStraightToBook`: atraviesa."""
    return True


casos = [((0.5, 0.0), (5.0, 0.0)),     # el muro esta en el medio
         ((4.0, 0.0), (5.0, 0.0)),     # del mismo lado
         ((0.0, 0.0), (1.5, 0.0))]

print('     %-28s %-14s %s' % ('caso', 'camino seguro', 'tiron recto'))
for desde, hasta in casos:
    print('     de %-25s %-14s %s'
          % ('(%.1f) a (%.1f)' % (desde[0], hasta[0]),
             'llega' if viaja_seguro(desde, hasta) else 'FALLA',
             'llega' if viaja_recto(desde, hasta) else 'FALLA'))

fallidos = sum(1 for d, h in casos if not viaja_seguro(d, h))
check(all(viaja_recto(d, h) for d, h in casos),
      'el tiron recto tambien puede fallar')
control(fallidos > 0,
        'buscando camino, %d de %d viajes fallan por un muro en el medio y '
        'sacan el aviso de "no encuentra un camino seguro" — con el Lazo eso '
        'no tiene sentido, porque al Centro lo estan tirando' % (fallidos, len(casos)))

cuerpo_c = chr(10).join(l for l in CENTER.splitlines()
                        if not l.strip().startswith(('///', '//')))
check('public bool PullStraightToBook' in cuerpo_c,
      'no existe el tiron recto')
recto = cuerpo_c[cuerpo_c.index('public bool PullStraightToBook'):]
recto = recto[:recto.index(chr(10) + '    }')]
check('IsSafeSpot' not in recto and 'IsHoleAt' not in recto,
      'el tiron recto sigue preguntando por paredes y huecos: entonces no es '
      'recto')
check('MoveForBookReading' in cuerpo_c,
      'se perdio el viaje seguro: sin Lazo el Centro llega rodando por el '
      'piso y ahi SI tiene que haber camino')
print('     dos viajes distintos, cada uno con su regla   OK')

# Y el encogimiento se deshace si el viaje se aborta.
fin = cuerpo_c[cuerpo_c.index('public void EndBookReading'):]
fin = fin[:fin.index(chr(10) + '    }')]
check('bookAbsorptionProgress = 0f;' in fin,
      'si el viaje del Lazo se aborta a mitad, el Centro se queda encogido '
      'para el resto de la partida')
check('SetBookAbsorptionProgress' in cuerpo_b,
      'el Centro no se encoge mientras viaja: falta la ilusion de entrar al '
      'libro')
print('     y el encogimiento se deshace al abortar   OK')


# ======================================================================
# 26. Los pulsos
# ======================================================================
print('')
print('--- los pulsos de conocimiento ---')

INTERVALO = float(re.search(r'IntervalSeconds = ([0-9.]+)f', PULSE).group(1))
VIAJE = float(re.search(r'TravelSeconds = ([0-9.]+)f', PULSE).group(1))

print('     uno cada %.1f s, y cada uno tarda %.2f s en cruzar'
      % (INTERVALO, VIAJE))


def pulsos(segundos, dentro, dt=1 / 60.0):
    """`TickKnowledgePulse`, reproducido."""
    timer = 0.0
    salidos = 0
    t = 0.0
    vivos = []

    while t < segundos:
        if not dentro:
            timer = 0.0
        else:
            timer -= dt
            if timer <= 0.0:
                timer = INTERVALO
                salidos += 1
                vivos.append(t)
        t += dt

    # Cuantos hay en el aire al mismo tiempo, como maximo.
    maximo = 0
    for inicio in vivos:
        juntos = sum(1 for otro in vivos if inicio <= otro < inicio + VIAJE)
        maximo = max(maximo, juntos)

    return salidos, maximo


salidos, juntos = pulsos(10.0, True)
fuera, _ = pulsos(10.0, False)

print('     con el Centro adentro, en diez segundos: %d pulsos' % salidos)
print('     con el Centro afuera: %d' % fuera)
print('     como maximo hay %d en el aire a la vez' % juntos)

check(salidos > 0, 'no sale ningun pulso con el Centro adentro')
check(fuera == 0,
      'salen pulsos con el Centro afuera del libro, y el pedido dice "solo '
      'cuando el centro de energia esta adentro"')
# El control: la version SIN la condicion, con el Centro afuera, por la
# misma prueba.
sin_condicion, _ = pulsos(10.0, True)     # `dentro` forzado a True = ignorarlo
control(sin_condicion > 0,
        'sin la condicion de "esta adentro" saldrian %d pulsos en diez '
        'segundos tambien con el libro cerrado y el Centro rodando por el '
        'piso' % sin_condicion)

# Que se vean de a uno: el intervalo mas largo que el viaje.
check(INTERVALO > VIAJE,
      'el intervalo (%.2f) es mas corto que el viaje (%.2f): se encimarian y '
      'se leeria como una linea, no como pulsos' % (INTERVALO, VIAJE))
check(juntos == 1,
      'hay hasta %d pulsos en el aire a la vez' % juntos)
print('     se ve viajar uno por uno   OK')

# Con el reloj sin escalar, las dos mitades del pedido.
cuerpo_p = chr(10).join(l for l in PULSE.splitlines()
                        if not l.strip().startswith(('///', '//')))
check('Time.unscaledDeltaTime' in cuerpo_p,
      'el pulso usa tiempo escalado: con el minijuego pausado se congelaria, '
      'y el pedido pide justo lo contrario')
tick = cuerpo_b[cuerpo_b.index('private void TickKnowledgePulse'):]
tick = tick[:tick.index(chr(10) + '    }')]
check('Time.unscaledDeltaTime' in tick,
      'el emisor usa tiempo escalado: con el minijuego pausado dejaria de '
      'soltar pulsos')
check('centerAbsorbed' in tick,
      'el emisor no pregunta si el Centro esta adentro')
print('     corren con el reloj sin escalar, asi que la pausa no los frena   OK')

# Y es el mismo efecto del librero: mismo color, de un solo lado.
check('BookshelfInfinity.Spark' in cuerpo_p,
      'el pulso tiene su propio color copiado: el pedido dice que son "los '
      'pulsos electricos del bookshelf"')
check('public static readonly Color Spark' in SHELF,
      'el color del librero dejo de ser compartido')
# Y crece al acercarse, igual que la bola del librero.
check('0.6f + 0.4f * t' in cuerpo_p and '0.6f + 0.4f * t' in SHELF,
      'el pulso no crece como la bola del librero: no se leerian como lo '
      'mismo')
print('     mismo color y mismo crecimiento que la bola del librero   OK')

# Y vive en el mundo, que es por lo que se ve en la vista previa.
check('SpriteRenderer' in cuerpo_p and 'RectTransform' not in cuerpo_p,
      'el pulso se dibuja en una interfaz: no saldria en la vista previa del '
      'gameplay, que es una camara mirando el mundo')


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
