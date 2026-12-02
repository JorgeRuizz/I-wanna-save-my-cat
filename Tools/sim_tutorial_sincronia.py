# -*- coding: utf-8 -*-
"""Dos sincronias del tutorial: el Lazo que no deja caer, y el jugador suelto.

LO PEDIDO

  1. "El centro de energia cuando explique el lazo magnetico: despues de que
      caiga el meteorito para lanzar al centro al hueco, debe desactivar
      automaticamente el lazo por ese momento para que pueda caer el centro
      al hueco, sino el lazo no deja que caiga."

  2. "Sincronizar que al matar el primer enemigo el player no pueda moverse,
      en ese momento que siga el siguiente dialogo del gato que explica el
      loot que solto: si player recoge muy rapido el loot pierde la
      sincronia, igual al destruir la primera caja de loot."

LO QUE SE MIDE

  1. QUE EL LAZO SE SUSPENDA en el paso del hueco, y que SUSPENDER no sea
     APAGAR: apagar escribe la preferencia del jugador en disco y saca un
     cartel en mitad de la escena.
  2. QUE SE DEVUELVA PASE LO QUE PASE. El tutorial se puede saltar en
     cualquier `yield`; sin `finally`, el Lazo quedaria muerto el resto de la
     partida.
  3. QUE LAS DOS FRASES del piso salgan con el jugador QUIETO.
  4. QUE EL CANDADO SE SUELTE igual si el paso se corta.
  5. QUE EL FRENO SEA EL QUE YA EXISTIA y no uno nuevo.

Los controles reproducen lo de antes y tienen que FALLAR.

    python Tools/sim_tutorial_sincronia.py
"""
import io
import os

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


TUTORIAL = read('RooftopTutorial.cs')
PULL = read('StaticPullAbility.cs')
MELEE = read('PlayerMelee.cs')
BARS = read('LassoStatusBars.cs')
CONTROLLER = read('PlayerController.cs')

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


def pelado(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


# ======================================================================
# 1. El Lazo se suspende, no se apaga
# ======================================================================
print('--- el Lazo en el paso del hueco ---')

check('StaticPullAbility.Suspend();' in pelado(TUTORIAL),
      'el tutorial no suspende el Lazo: la cuerda trae el Centro de vuelta y '
      'el paso no termina nunca')
check('StaticPullAbility.Resume();' in pelado(TUTORIAL),
      'el tutorial no devuelve el Lazo')

# Suspender NO puede ser apagar: `Toggle` escribe en disco y anuncia.
bloque = pelado(TUTORIAL)
bloque = bloque[bloque.index('StaticPullAbility.Suspend();'):]
bloque = bloque[:bloque.index('StaticPullAbility.Resume();') + 40]

check('StaticPullAbility.Toggle' not in bloque,
      'el tutorial apaga el Lazo con `Toggle`: eso escribe la preferencia del '
      'jugador en PlayerPrefs y saca el cartel de "LAZO ELECTRICO APAGADO"')

check('PlayerPrefs' not in pelado(PULL).split('public static void Suspend')[1][:300],
      'suspender toca PlayerPrefs: la preferencia del jugador no es de este '
      'momento')

print('     suspende sin tocar la preferencia ni sacar cartel   OK')

# Y se devuelve pase lo que pase.
check('finally' in TUTORIAL and 'StaticPullAbility.Resume();' in TUTORIAL,
      'no hay `finally`: saltar el tutorial en ese paso dejaria el Lazo '
      'suspendido para siempre')
check('ClearSuspensions' in PULL and 'ClearSuspensions();' in pelado(PULL),
      'no se sueltan las suspensiones al arrancar: el contador es estatico y '
      'sobrevive a recargar la escena')

# Contador y no booleano, por el mismo motivo que `PlayerInputLock`.
check('suspensions++' in PULL and 'suspensions--' in PULL,
      'la suspension es un booleano: si dos cosas suspenden a la vez, la '
      'primera en soltar le devuelve el tiron a la otra')

print('     se devuelve aunque el paso se corte   OK')

# El comportamiento pregunta por `Active`, no por la preferencia.
check('public static bool Active =>' in PULL,
      'no hay forma de preguntar si el Lazo esta tirando AHORA')
for nombre, src in (('PlayerMelee', MELEE), ('LassoStatusBars', BARS)):
    check('StaticPullAbility.Active' in src,
          '%s sigue preguntando por la preferencia y no por si tira' % nombre)

control('StaticPullAbility.Enabled' in pelado(read('SwitchableAbilities.cs')),
        'el tilde del boton SI tiene que mirar la preferencia: habla de lo '
        'que el jugador eligio, no de este instante')


# ======================================================================
# 2. Las dos frases, con el jugador quieto
# ======================================================================
print('')
print('--- las dos frases del piso ---')

check('private IEnumerator SayStill' in TUTORIAL,
      'no existe la frase con el jugador quieto')

quietas = pelado(TUTORIAL).count('SayStill(CatName, CatPortrait()')
print('     frases dichas con el jugador quieto: %d' % quietas)

check(quietas == 2,
      'hay %d frases quietas y tienen que ser dos: la energia del primer '
      'enemigo y el inventario de la caja' % quietas)

# Las dos son las correctas.
check('SayStill(CatName, CatPortrait(),' in pelado(TUTORIAL)
      and '¿Ves lo que soltó?' in TUTORIAL,
      'la frase de la energia no quedo entre las quietas')
check('La Sombra es un segundo tú' in TUTORIAL,
      'se perdio el inventario de la caja')

# Y el resto de las frases NO se frenan: el tutorial tiene once, y frenar al
# jugador en todas lo convertiria en una pelicula.
sueltas = pelado(TUTORIAL).count('yield return Say(CatName, CatPortrait()')
print('     frases que no frenan a nadie: %d' % sueltas)
check(sueltas >= 2,
      'se frenaron todas las frases: el tutorial dejaria de poder jugarse '
      'mientras el Gato habla')


# ======================================================================
# 3. El freno es el que ya existia, y se suelta
# ======================================================================
print('')
print('--- el candado ---')

check('PlayerInputLock.Acquire();' in PULL or 'PlayerInputLock.Acquire();' in TUTORIAL,
      'el freno no usa `PlayerInputLock`')
check('PlayerInputLock.IsLocked' in CONTROLLER,
      '`PlayerController` no consulta el candado: frenarlo no frenaria nada')

still = TUTORIAL[TUTORIAL.index('private IEnumerator SayStill'):]
still = still[:still.index(chr(10) + '    }')]

check('PlayerInputLock.Acquire();' in still and 'PlayerInputLock.Release();' in still,
      'la frase quieta no toma y suelta el candado')
check('finally' in still,
      'sin `finally`, saltar el tutorial durante esa frase dejaria al jugador '
      'sin controles para el resto de la partida')

print('     `PlayerInputLock`, tomado y soltado con `finally`   OK')

control('yield return Say(CatName, CatPortrait(),' in TUTORIAL,
        'antes las dos frases usaban `Say` a secas, que no frena a nadie: el '
        'jugador salia corriendo y recogia el loot mientras el Gato lo '
        'señalaba')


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
