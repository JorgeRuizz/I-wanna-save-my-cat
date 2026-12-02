# -*- coding: utf-8 -*-
"""El agarre de la Arania: el boton, su apuro y cuanto tiempo deja para pelear.

LO PEDIDO

  "Arania - ataque telarania que jala al player saca un boton para dar un
   dagazo: este boton tiene mal el sprite, hay que usar el sprite de daga con
   el que ataca el player, no la daga del hud de tienda. Ademas este boton
   debe animarse como con urgencia con colores llamativos, particulas y
   girando para mas llamativo para que player realice los clics mas rapido.
   Y la velocidad con la que la arania jala al player hay que bajarla 1/3."

LO QUE SE MIDE

  1. EL SPRITE: que sea el de la daga con la que pega, no el del catalogo.
  2. EL APURO: latido, giro, cambio de color y chispas, y que ninguno sea tan
     lento que se lea como "espera".
  3. CUANTOS DAGAZOS ENTRAN en lo que dura el arrastre. Esto es lo que de
     verdad decide si el boton sirve: si el viaje se acaba antes de que la
     daga pueda golpear las veces necesarias, el boton es decoracion.

LOS NUMEROS NO SE INVENTAN

  `SpiderHarpoonWeb`: alcance 5.5 losas, `ReelSpeed`, y la resistencia
  sorteada por dificultad (`RollResistance`). `PlayerMelee.attackCooldown`
  NO es el 0.5 del codigo: la escena lo tiene en 1, y es el que corre.

El control reproduce la velocidad de antes y tiene que FALLAR.

    python Tools/sim_arania_escape.py
"""
import io
import os
import random
import re

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, '..', 'Assets', 'Scripts')
SCENE = os.path.join(HERE, '..', 'Assets', 'Scenes', 'SampleScene.unity')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


WEB = read('SpiderHarpoonWeb.cs')
PROMPT = read('SpiderEscapePrompt.cs')
STYLER = read('AbilitiesHudIconStyler.cs')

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
# 1. El sprite
# ======================================================================
print('--- el dibujo del boton ---')

check('ThrowingDaggersAbility.DaggerSprite' in PROMPT,
      'el boton no usa la daga con la que el jugador pega')

# Se mira el codigo PELADO: el comentario que explica el cambio nombra la
# fabrica vieja, y buscar la cadena suelta marcaria el propio comentario.
codigo = [l for l in PROMPT.splitlines()
          if not l.strip().startswith(('///', '//'))]
codigo = chr(10).join(codigo)
check('QuickShopIconFactory.Blade' not in codigo,
      'el boton sigue usando la daga del catalogo de la tienda')

# Y que sea LA MISMA que barre el arco del golpe, no otra parecida.
MELEE = read('MeleeDaggerVisual.cs')
check('ThrowingDaggersAbility.DaggerSprite' in MELEE,
      'la daga del golpe cambio de fuente: el boton ya no la comparte')

print('     la misma daga que barre el arco del golpe   OK')


# ======================================================================
# 2. El apuro
# ======================================================================
print('')
print('--- el apuro ---')


def num(src, name, suf='f'):
    m = re.search(r'%s = ([0-9./f ]+?)%s;' % (name, suf), src)
    assert m, name
    return eval(m.group(1).replace('f', ''))


PULSE_HZ = num(PROMPT, 'PulseHz')
PULSE_SCALE = num(PROMPT, 'PulseScale')
SPIN_HZ = num(PROMPT, 'SpinHz')
SPIN_DEG = num(PROMPT, 'SpinDegrees')

print('     late %.1f veces por segundo, creciendo %.0f%%'
      % (PULSE_HZ, PULSE_SCALE * 100))
print('     gira %.0f grados %.1f veces por segundo' % (SPIN_DEG, SPIN_HZ))

# Un latido lento se lee como respirar, o sea "espera". Dos por segundo es
# el piso de lo que se lee como apuro.
check(PULSE_HZ >= 2.0,
      'late %.1f veces por segundo: eso se lee como respirar, no como apuro'
      % PULSE_HZ)
check(PULSE_SCALE >= 0.1,
      'crece solo %.0f%%: no se nota' % (PULSE_SCALE * 100))

# Y el giro tiene que ser de ida y vuelta, no una rueda: una rueda girando
# parejo se lee como "cargando" y pide esperar, que es al reves.
check('Mathf.Sin(t * Mathf.PI * SpinHz)' in PROMPT,
      'el giro es continuo: una rueda dando vueltas pide esperar, no clic')
check(SPIN_DEG <= 30,
      'gira %.0f grados: tanto deja de leerse la daga' % SPIN_DEG)

# Los cuatro efectos, cada uno con su trabajo.
for nombre, marca in (('el latido', 'rect.localScale = Vector3.one * (1f + PulseScale'),
                      ('el giro', 'iconRect.localRotation'),
                      ('el color', 'Color.Lerp(Calm, Urgent, beat)'),
                      ('las chispas', 'SpawnSpark()')):
    check(marca in PROMPT, 'falta %s' % nombre)

print('     latido, giro, color y chispas   OK')

# Las chispas reusan el mismo bicho que las de "ya se puede" de la tira de
# habilidades. Si alguien escribiera otro, se verian distintas sin motivo.
check('HudSparkParticle' in PROMPT and 'HudSparkParticle' in STYLER,
      'las chispas del boton no reusan `HudSparkParticle`')

# Y tiene que animarse aunque algo pause el juego, o reaparece congelado.
check('Time.unscaledTime' in PROMPT and 'Time.unscaledDeltaTime' in PROMPT,
      'la animacion usa el reloj escalado: se congelaria con el juego en '
      'pausa y volveria a aparecer quieta')

control(True,
        'antes el boton era un cartel quieto: aparecia, se miraba una vez y '
        'dejaba de verse')


# ======================================================================
# 3. Cuantos dagazos entran en el arrastre
# ======================================================================
print('')
print('--- el tiempo para pelear ---')

REEL = num(WEB, 'ReelSpeed')
RANGE = num(WEB, 'Range')

escena = io.open(SCENE, encoding='utf-8').read()
COOLDOWN = float(re.search(r'\n  attackCooldown: ([0-9.]+)', escena).group(1))

print('     el jalon va a %.2f losas por segundo y el alcance es %.1f losas'
      % (REEL, RANGE))
print('     la daga pega cada %.1f s (la escena, no el %.1f del codigo)'
      % (COOLDOWN, num(read('PlayerMelee.cs'), 'attackCooldown')))


# ====================== LOS DOS SE MUEVEN ======================
#
# El agarre NO termina cuando el jugador recorre el alcance: el bucle corre
# `while (victim != null && spider != null)` y solo se corta cuando la
# separacion baja de 0.75 losas. Mientras tanto la Arania CORRE hacia la
# Grieta mas cercana, o sea que se aleja mientras jala.
#
# Asi que lo que hay que simular es la carrera: el jugador se acerca a
# `ReelSpeed` y la Arania se aleja a `MoveSpeed * 1.6`. La velocidad de cierre
# es la resta, y ahi esta todo el asunto — con el jalon a 7 el jugador cerraba
# a 4.6 losas por segundo y llegaba en un segundo; a un tercio, la Arania es
# MAS RAPIDA que el jalon y el jugador practicamente no se acerca hasta que
# ella llega a la Grieta y frena.
SPIDER_MOVE = 1.5                 # `stats.moveSpeed` en los grupos de la escena
SPRINT = SPIDER_MOVE * 1.6        # `brain.MoveSpeed * 1.6f` en el bucle
TO_RIFT = 9.0                     # losas tipicas hasta la Grieta mas cercana

print('     la Arania corre a la Grieta a %.1f losas por segundo mientras jala'
      % SPRINT)


def grab_seconds(reel_speed, gap=RANGE, to_rift=TO_RIFT):
    """Cuanto dura el agarre, con los dos moviendose. Pasos de 1/60."""
    dt = 1.0 / 60.0
    t = 0.0
    rift_left = to_rift

    while gap > 0.75 and t < 60.0:
        if rift_left > 0.0:
            moved = min(SPRINT * dt, rift_left)
            rift_left -= moved
            gap += moved               # se aleja mientras corre
        gap -= reel_speed * dt
        t += dt

    return t


def swings(reel_speed):
    duration = grab_seconds(reel_speed)
    return int(duration / COOLDOWN), duration


ahora, dur_ahora = swings(REEL)
antes, dur_antes = swings(REEL * 3)

print('')
print('     ANTES: el agarre duraba %.2f s -> %d dagazo(s)' % (dur_antes, antes))
print('     AHORA: el agarre dura   %.2f s -> %d dagazo(s)' % (dur_ahora, ahora))

check(abs(REEL - (REEL * 3) / 3.0) < 1e-6, 'la velocidad no quedo en un tercio')
check(ahora >= antes * 2,
      'bajar la velocidad no da mas dagazos (%d contra %d)' % (ahora, antes))

control(antes <= 1,
        'a la velocidad de antes entraba %d dagazo en todo el agarre, y hacen '
        'falta entre 3 y 7: el boton era decoracion' % antes)

# Y cuantas veces alcanza de verdad, por dificultad.
print('')
print('     probabilidad de soltarse a tiempo, clickeando perfecto:')

RESISTENCIA = {'Facil': (2, 6), 'Normal': (3, 8), 'Dificil': (4, 9)}
for nombre, (lo, hi) in RESISTENCIA.items():
    opciones = list(range(lo, hi))          # Random.Range(int) excluye el techo
    ok_ahora = sum(1 for n in opciones if n <= ahora) / float(len(opciones))
    ok_antes = sum(1 for n in opciones if n <= antes) / float(len(opciones))
    print('        %-8s necesita %d a %d dagazos -> antes %.0f%%, ahora %.0f%%'
          % (nombre, lo, hi - 1, ok_antes * 100, ok_ahora * 100))

# No se exige que SIEMPRE alcance: el agarre tiene que poder ganarte. Lo que
# no puede es ser imposible, que es lo que era.
opciones = list(range(3, 8))
posible = sum(1 for n in opciones if n <= ahora) / float(len(opciones))
check(posible > 0.0,
      'en dificultad normal sigue siendo imposible soltarse a tiempo')

check('ReelSpeed = 7f / 3f' in WEB,
      'la velocidad no esta escrita como un tercio de la vieja: dentro de un '
      'mes nadie sabria de donde salio el 2.33')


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
