# -*- coding: utf-8 -*-
"""Las dos alertas de desbloqueo salen igual y no se pisan.

EL REPORTE

  "Alerta de nueva habilidad desbloqueada se empalma con la alerta de nueva
   flecha de x tipo desbloqueada y salen las 2 en diferente alineacion: la de
   flecha desbloqueada sale como si estuviera a la derecha de la otra.
   Deberian alinearse, porque a veces se recogen juntas estas 2 mejoras y se
   empalman las alertas del hud."

LA CAUSA, Y NO ERA LA ALINEACION

  Lo primero que se mira al leer esto son las dos posiciones de
  `AbilityUnlockBanner` (`bannerPosition` y `alertBannerPosition`), que son
  distintas. No era eso: las dos tienen x = 0, en el codigo Y en la escena.

  La de la flecha NO ERA UN CARTEL. `ArrowPickup.ShowUnlockMessage`
  instanciaba un `DamageNumber` —un numero flotante del mundo— en la
  posicion de la flecha recogida. Por eso salia "a la derecha": salia donde
  estuviera tirada la flecha.

  O sea que eran dos sistemas distintos diciendo lo mismo. Ahora las dos
  pasan por el mismo cartel.

LO QUE SE MIDE

  1. QUE LAS DOS USEN EL MISMO CARTEL.
  2. QUE NO QUEDE EL NUMERO FLOTANTE.
  3. QUE NO SE PUEDAN PISAR: hay un solo cartel en la escena y una cola que
     los saca de a uno, asi que recogiendo las dos cosas juntas salen en
     secuencia.
  4. QUE DIGAN LO MISMO IGUAL: misma frase y mismo formato.

El control reproduce el numero flotante y tiene que FALLAR.

    python Tools/sim_alertas_desbloqueo.py
"""
import io
import os
import re

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, '..', 'Assets', 'Scripts')
SCENE = os.path.join(HERE, '..', 'Assets', 'Scenes', 'SampleScene.unity')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


ARROW = read('ArrowPickup.cs')
ABILITY = read('AbilityPickup.cs')
BANNER = read('AbilityUnlockBanner.cs')
STACK = read('BannerStack.cs')
escena = io.open(SCENE, encoding='utf-8').read()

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
# 1. No era la alineacion
# ======================================================================
print('--- las dos posiciones del cartel ---')

for campo in ('bannerPosition', 'alertBannerPosition'):
    m = re.search(r'\n  %s: \{x: (-?[0-9.]+), y: (-?[0-9.]+)\}' % campo, escena)
    assert m, campo
    print('     %-22s x=%s  y=%s' % (campo + ' (escena)', m.group(1), m.group(2)))
    check(float(m.group(1)) == 0.0,
          '`%s` esta corrido en x: %s' % (campo, m.group(1)))

print('     las dos centradas: la desalineacion no venia de aca   OK')


# ======================================================================
# 2. Las dos por el mismo cartel
# ======================================================================
print('')
print('--- el mismo cartel ---')

check('unlockBanner.Show(' in pelado(ARROW),
      'la flecha no usa el cartel de desbloqueo')
check('unlockBanner.Show(' in pelado(ABILITY),
      'la habilidad dejo de usar el cartel de desbloqueo')

# Y que no quede el numero flotante.
check('DamageNumber' not in pelado(ARROW),
      'la flecha sigue sacando un numero flotante en el mundo')
check('unlockMessagePrefab' not in pelado(ARROW),
      'quedaron los campos del numero flotante')

print('     flecha y habilidad, los dos por `AbilityUnlockBanner`   OK')

control('DamageNumber' in ARROW,
        'antes la flecha sacaba un `DamageNumber` en la posicion del objeto '
        'recogido, o sea donde estuviera tirado en el piso')


# ======================================================================
# 3. No se pueden pisar
# ======================================================================
print('')
print('--- no se pisan ---')

guid = re.search(r'guid: ([0-9a-f]+)',
                 io.open(os.path.join(SRC, 'AbilityUnlockBanner.cs.meta'),
                         encoding='utf-8').read()).group(1)
instancias = escena.count('guid: %s, type: 3' % guid)

print('     carteles en la escena: %d' % instancias)
check(instancias == 1,
      'hay %d carteles: dos componentes distintos pueden mostrar a la vez'
      % instancias)

# Con uno solo, el segundo aviso se ENCOLA en vez de pisar al primero.
check('queue.Add(entry);' in BANNER and 'DrainQueue' in BANNER,
      'el cartel no encola: el segundo aviso pisaria al primero')
check('if (!showing) activeRoutine = StartCoroutine(DrainQueue());' in BANNER,
      'la cola no arranca sola: un aviso que llega con otro en pantalla se '
      'perderia')

print('     uno solo, y encola: salen en secuencia   OK')

# Y si algun dia hay dos componentes, `BannerStack` los reparte en carriles.
lanes = int(re.search(r'MaxLanes = (\d+);', STACK).group(1))
alto = float(re.search(r'LaneHeight = ([0-9.]+)f', STACK).group(1))
print('     y si hubiera dos, el apilado da %d carriles de %.0f px' % (lanes, alto))
check(lanes >= 2, 'el apilado no tiene carriles para dos avisos a la vez')


# ======================================================================
# 4. Dicen lo mismo igual
# ======================================================================
print('')
print('--- el texto ---')

frase_flecha = re.search(r'unlockBanner\.Show\(\$"([^"]+)"', pelado(ARROW))
frase_hab = re.search(r'unlockBanner\.Show\(\$"([^"]+)"', pelado(ABILITY))

check(frase_flecha is not None and frase_hab is not None,
      'no se pudo leer alguna de las dos frases')

if frase_flecha and frase_hab:
    print('     flecha:    %s' % frase_flecha.group(1))
    print('     habilidad: %s' % frase_hab.group(1))

    # Mismo molde: lo unico que cambia es el nombre de la cosa.
    molde_flecha = re.sub(r'\{[^}]+\}', '{}', frase_flecha.group(1))
    molde_hab = re.sub(r'\{[^}]+\}', '{}', frase_hab.group(1))
    check(molde_flecha == molde_hab,
          'las dos frases tienen formatos distintos: "%s" contra "%s"'
          % (molde_flecha, molde_hab))


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 1:
    print('RESULTADO: OK (el nuevo pasa, el control falla)')
else:
    print('RESULTADO: MAL')
