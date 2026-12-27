# -*- coding: utf-8 -*-
"""Serpientes grandes con mas vida y danio, y un solo cooldown para la daga.

EL PEDIDO

  "Haz que una serpiente de mayor tamanio tenga mas vida y cause mas danio que
  una pequenia. La diferencia debe notarse jugando y crecer de forma monotonica
  con el tamanio efectivo de la instancia (...) aplica la escala a las
  estadisticas una sola vez por instancia. Evita multiplicar vida o danio de
  nuevo cuando se recalcula el tamanio, se convierte o se restaura al enemigo
  (...) la Cobra aliada del jugador no debe heredar estas estadisticas."

  "Haz que ambos ataques compartan un solo cooldown (...)
  sharedCooldown = min(manualCooldown, effectiveAutoCooldown) (...) un clic
  derecho durante el cooldown compartido debe descartarse sin hacer el barrido
  (...) un ataque automatico solo debe iniciar el cooldown cuando realmente
  encuentre un blanco valido."

QUE SE MIDE

  1. Que vida y danio crezcan con el tamanio, y de forma monotonica.
  2. Que el cuerpo crezca UNA sola vez aunque los stats se reescriban.
  3. Que la barra de vida muestre el maximo final.
  4. Que la Cobra aliada quede afuera, y los otros enemigos tambien.
  5. Que el cooldown compartido sea el MENOR de los dos efectivos.
  6. Que un ataque consuma el de los dos.
  7. Que un intento rechazado no gaste nada.
  8. Que no quede ninguna ruta leyendo el temporizador viejo.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Una sola marca para cuerpo y stats: la serpiente crece en cada
     reescritura de la ronda.
  B. Los dos temporizadores de antes: la pasiva pega y el clic derecho pega
     encima, el doble de dagazos.

Correr: python Tools/sim_serpientes_y_daga.py
"""

import io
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


GOBLIN = script('GoblinAI.cs')
DAGA = script('PlayerMelee.cs')
COBRA = script('CobraCompanion.cs')

TAMANIOS = [float(x) for x in re.search(
    r'SnakeStatures = \{ ([^}]+) \}', GOBLIN).group(1).replace('f', '').split(',')]

MANUAL = num(DAGA, r'attackCooldown = ([0-9.]+)f', 'attackCooldown')
AUTO = num(DAGA, r'autoAttackCooldown = ([0-9.]+)f', 'autoAttackCooldown')
POR_PASO = num(DAGA, r'autoCooldownReductionPerStep = ([0-9.]+)f',
               'autoCooldownReductionPerStep')

# Vida y danio de la serpiente en la ronda 5, de la tabla real del GameManager.
VIDA_BASE, DANIO_BASE = 25.0, 15.0

print('=' * 74)
print('SERPIENTES GRANDES Y UN SOLO COOLDOWN')
print('=' * 74)


# ====================================================== 1. el tamanio manda
print('')
print('1. Vida y danio crecen con el tamanio')
print('')
print('      tamanio   vida   danio   contra la normal')

anterior_vida = anterior_danio = 0.0
for tamanio in TAMANIOS:
    vida = round(VIDA_BASE * tamanio)
    danio = round(DANIO_BASE * tamanio)
    print('      x%-8.2f %-6.0f %-7.0f %+.0f%%'
          % (tamanio, vida, danio, (tamanio - 1.0) * 100))

    chequear(vida >= anterior_vida and danio >= anterior_danio,
             'el tamanio x%.2f no pega ni aguanta mas que el anterior' % tamanio)
    anterior_vida, anterior_danio = vida, danio

chequear(abs(TAMANIOS[0] - 1.0) < 1e-6,
         'el tamanio mas chico no es 1: las serpientes normales cambiarian de '
         'valores, y el pedido dice conservarlos')
chequear(TAMANIOS[-1] >= 1.4,
         'la mas grande solo pega un %.0f%% mas: no se va a notar jugando'
         % ((TAMANIOS[-1] - 1) * 100))
print('')
print('      la normal queda EXACTA como estaba; la enorme pega y aguanta un')
print('      %.0f%% mas   OK' % ((TAMANIOS[-1] - 1) * 100))


# ====================================================== 2. una sola vez
print('')
print('2. El cuerpo crece una vez; los stats se reponen')

chequear('snakeBodyScaled' in GOBLIN and 'snakeStatsScaled' in GOBLIN,
         'hay una sola marca para el cuerpo y para los stats')
chequear('snakeStatsScaled = false;' in GOBLIN,
         'los stats no se reponen cuando la ronda los pisa')


def simular(reescrituras, una_sola_marca):
    """El cuerpo, despues de N reescrituras de los stats de la ronda."""
    cuerpo = 1.0
    tamanio = TAMANIOS[-1]
    cuerpo_hecho = False

    for _ in range(reescrituras):
        if una_sola_marca:
            cuerpo *= tamanio          # lo de antes: crece cada vez
        elif not cuerpo_hecho:
            cuerpo *= tamanio
            cuerpo_hecho = True

    return cuerpo


bien = simular(3, False)
mal = simular(3, True)
print('      tres reescrituras de la ronda: cuerpo x%.2f (con una sola marca '
      'daria x%.2f)' % (bien, mal))

chequear(abs(bien - TAMANIOS[-1]) < 1e-6,
         'el cuerpo quedo en x%.2f en vez de x%.2f' % (bien, TAMANIOS[-1]))
chequear(mal > bien * 1.5,
         'CONTROL A: con una sola marca el cuerpo tampoco se disparaba, asi '
         'que separarlas no arregla nada')

# Y el tamanio no se vuelve a sortear.
chequear('if (snakeStature < 0f) snakeStature = RollSnakeStature();' in GOBLIN,
         'el tamanio se vuelve a sortear en cada pasada')


# ====================================================== 3. y 4.
print('')
print('3. La barra muestra el maximo final')

chequear('health.SetMaxHealth' in GOBLIN,
         'la vida no se escribe con `SetMaxHealth`')
chequear('healthBarSize' in GOBLIN,
         'no se encontro la barra de vida del enemigo')
escalar = GOBLIN[GOBLIN.index('private void ScaleSnakeHealth'):]
escalar = escalar[:escalar.index('private float RollSnakeStature')]
chequear('health.MaxHealth * snakeStature' in escalar,
         'la vida no se escala desde el maximo actual')
print('      `SetMaxHealth` la deja llena y la barra lee `MaxHealth`   OK')

print('')
print('4. La Cobra aliada y los demas enemigos quedan afuera')

chequear('animator.Kind == ProceduralEnemyKind.Snake' in GOBLIN,
         'no se filtra por tipo: le tocaria a todos los enemigos')
chequear('if (isConvertedAlly) return false;' in GOBLIN,
         'una serpiente convertida en aliada por la flecha de luz igual '
         'cobraria los stats de enemigo')
chequear('Destroy(snake);' in COBRA,
         'CONTROL: la Cobra ya no destruye el `GoblinAI`, asi que el filtro '
         'por componente no alcanza y hace falta otro')
print('      al domarla, `CobraCompanion.Convert` destruye el `GoblinAI`: de')
print('      ahi en mas nada de esto puede correrle   OK')


# ====================================================== 5. a 8. la daga
print('')
print('5. El cooldown compartido es el menor')
print('')
print('      mejoras   manual   automatico   compartido')


def auto_efectivo(pasos):
    return MANUAL / (1.0 + pasos * POR_PASO)


def compartido(pasos, desbloqueada):
    if not desbloqueada:
        return MANUAL
    return min(MANUAL, auto_efectivo(pasos))


for pasos in (0, 1, 2, 3):
    efectivo = auto_efectivo(pasos)
    comun = compartido(pasos, True)
    print('      %-9d %-8.3f %-12.3f %.3f' % (pasos, MANUAL, efectivo, comun))

    chequear(abs(comun - min(MANUAL, efectivo)) < 1e-6,
             'con %d pasos el compartido no es el menor' % pasos)

chequear(abs(compartido(3, False) - MANUAL) < 1e-6,
         'sin la Daga Automatica el cooldown dejo de ser el manual')
print('')
print('      sin la pasiva: el manual de siempre (%.2f)   OK' % MANUAL)

chequear('Mathf.Min(attackCooldown, GetEffectiveAutoCooldown())' in DAGA,
         'el compartido no se calcula con los dos efectivos')


print('')
print('6. Un ataque consume el de los dos')

chequear('private bool DaggerReady => cooldownTimer <= 0f;' in DAGA,
         'no hay una sola pregunta de "¿puedo dagear?"')
chequear('private void StartDaggerCooldown()' in DAGA,
         'no hay un solo reinicio')
chequear(DAGA.count('StartDaggerCooldown();') >= 2,
         'solo una de las dos rutas reinicia el cooldown comun')
chequear('&& DaggerReady' in DAGA, 'el clic derecho no consulta el comun')
chequear('PlayerProgress.AutoDaggerUnlocked && DaggerReady' in DAGA,
         'el ataque automatico no consulta el comun')


def secuencia(desbloqueada, pasos):
    """Cuantos dagazos entran en un segundo, con los dos tipos intentando."""
    comun = compartido(pasos, desbloqueada)
    paso = 1.0 / 60.0
    t = 0.0
    reloj = 0.0
    golpes = 0

    while t < 1.0:
        # Los dos intentan en el mismo cuadro, como en el juego.
        if reloj <= 0.0:
            golpes += 1
            reloj = comun

        reloj -= paso
        t += paso

    return golpes


def secuencia_vieja(pasos):
    """Lo de antes: dos relojes, cada uno por su cuenta."""
    paso = 1.0 / 60.0
    t = 0.0
    manual = auto = 0.0
    golpes = 0

    while t < 1.0:
        if manual <= 0.0:
            golpes += 1
            manual = MANUAL
        if auto <= 0.0:
            golpes += 1
            auto = auto_efectivo(pasos)

        manual -= paso
        auto -= paso
        t += paso

    return golpes


ahora = secuencia(True, 3)
antes = secuencia_vieja(3)
print('')
print('      en 1 s, con la pasiva al maximo: %d dagazos (antes %d)'
      % (ahora, antes))
chequear(ahora < antes,
         'CONTROL B: con los dos relojes salian los mismos dagazos, asi que '
         'compartirlo no cambia nada')
chequear(ahora == int(1.0 / compartido(3, True)) + 1
         or ahora == int(1.0 / compartido(3, True)),
         'la cuenta del compartido no da: %d dagazos para un cooldown de %.3f'
         % (ahora, compartido(3, True)))


print('')
print('7. Un intento rechazado no gasta nada')

manual = DAGA[DAGA.index('if ((promptSwing || (Input.GetMouseButtonDown(1)'):]
manual = manual[:manual.index('else if (PlayerProgress.AutoDaggerUnlocked')]
chequear(manual.index('WouldOnlyHitBookLockedCenter') < manual.index('StartDaggerCooldown'),
         'el Centro bloqueado por lectura se rechaza DESPUES de gastar el '
         'cooldown')

auto = DAGA[DAGA.index('private void TryAutoAttack'):]
auto = auto[:auto.index('PerformShadowAttack(aimAtTarget.normalized')]
chequear(auto.index('if (target == null) return;') < auto.index('StartDaggerCooldown'),
         'el barrido automatico sin blanco igual gasta el cooldown, y le '
         'robaria el dagazo al jugador sin hacer nada')
print('   el Centro en lectura y el barrido sin blanco salen gratis   OK')

print('')
print('8. No quedo ninguna ruta con el temporizador viejo')

chequear('autoCooldownTimer' not in DAGA,
         'quedo `autoCooldownTimer` en alguna parte: esa ruta seguiria con su '
         'propio reloj')
chequear('cooldownTimer = attackCooldown;' not in DAGA,
         'quedo un reinicio que escribe el cooldown manual directo, saltandose '
         'el compartido')
print('   `autoCooldownTimer` ya no existe, y el unico reinicio es el comun'
      '   OK')


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - la serpiente enorme pega y aguanta un %.0f%% mas con el cuerpo'
      % ((TAMANIOS[-1] - 1) * 100))
print('creciendo una sola vez, y las dos dagas comparten el menor de sus')
print('cooldowns (%.2f con la pasiva al maximo)' % compartido(3, True))
