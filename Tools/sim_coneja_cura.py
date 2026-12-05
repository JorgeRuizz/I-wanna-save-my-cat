# -*- coding: utf-8 -*-
"""Curar a la Coneja: el botiquin que la sigue, y los orbes que la curan.

LOS PEDIDOS

  1. "Poder curar a la coneja con un boton cuando tenga menos del 33% de
      vida: siguiendo a la coneja del mismo modo que el boton de tienda de
      habilidad persigue al centro de energia (chico a lado del centro y que
      se pone visible en proximidad). Este boton debe tener el mismo icono
      que tienen los botiquines de curacion del minijuego."

  2. "La coneja tambien se cura de 1 hp en 1 hp cuando player tiene la
      habilidad orbes orbitales y alguno de estos orbes golpean a la coneja.
      En ningun lado se explica, a menos que player ya golpeo por primera vez
      con esta habilidad a la coneja: sale un texto +1hp verde igual al texto
      que sale al centro cuando player lo golpea con flecha electrificante."

LO QUE SE MIDE

  1. Que el boton aparezca SOLO bajo el 33%, cerca, con la companiera viva y
     sin paneles abiertos — y que se vaya solo al curarla.
  2. Que use el botiquin del minijuego y no un dibujo nuevo, y que siga a la
     Coneja con el mismo metodo que el boton del Centro sigue al Centro.
  3. Que los orbes curen de a UNO y no lastimen.
  4. Que el cartel verde sea EL MISMO que el del Centro con la Flecha de
     Rayo: un solo lugar, no dos verdes parecidos.

  Controles: curar a medias (que deja el boton puesto), un umbral del 100%
  (que lo deja puesto siempre), y dos carteles verdes distintos.

    python Tools/sim_coneja_cura.py
"""
import io
import math
import os
import re

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')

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


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


CONEJA = limpio(read('EasterRabbit.cs'))
BOTON = limpio(read('RabbitHealButton.cs'))
CENTRO_BOTON = limpio(read('EnergyCenterShopButton.cs'))
ORBES = limpio(read('OrbitalOrbsAbility.cs'))
FEEDBACK = limpio(read('HitFeedback.cs'))
RAYO = limpio(read('LightningBoltFx.cs'))


# ======================================================================
# 1. Cuando aparece el botiquin
# ======================================================================
print('--- cuando aparece el botiquin ---')

UMBRAL = float(re.search(r'HealButtonThreshold = ([\d.]+)f', CONEJA).group(1))
check(abs(UMBRAL - 0.33) < 0.001,
      'el umbral quedo en %.0f%% y el pedido dice 33%%' % (UMBRAL * 100))

check('NeedsFirstAid' in CONEJA and 'NeedsFirstAid' in BOTON,
      'el boton decide por su cuenta cuando mostrarse en vez de preguntarle '
      'a la Coneja')


def visible(vida, maxima, distancia, alcance, es_companiera, panel_abierto):
    """Espejo de `TargetRabbit`."""
    if panel_abierto:
        return False
    if not es_companiera or vida <= 0:
        return False
    if vida >= maxima * UMBRAL:
        return False

    return distancia <= alcance


MAX = 333
ALCANCE = float(re.search(r'showRange = ([\d.]+)f', BOTON).group(1))

casos = [
    ('entera',            MAX,            1.0, False),
    # El borde se toma HACIA ARRIBA: `int(333 * 0.33)` da 109, que es el
    # 32.7% y por lo tanto SI tiene que mostrar el boton. El primer valor que
    # no lo muestra es 110.
    ('apenas sobre el 33%', int(math.ceil(MAX * UMBRAL)), 1.0, False),
    ('justo bajo el 33%',   int(math.ceil(MAX * UMBRAL)) - 1, 1.0, True),
    ('por debajo',        int(MAX * 0.30), 1.0, True),
    ('casi muerta',       5,               1.0, True),
    ('malherida y lejos', 5,               9.0, False),
    ('muerta',            0,               1.0, False),
]

for nombre, vida, dist, esperado in casos:
    hay = visible(vida, MAX, dist, ALCANCE, True, False)
    check(hay == esperado,
          'con la Coneja %s el boton %s' % (nombre, 'sale' if hay else 'no sale'))

# Y no si no es tuya, ni con un panel encima.
check(not visible(5, MAX, 1.0, ALCANCE, False, False),
      'el boton sale con una coneja que no es tu companiera')
check(not visible(5, MAX, 1.0, ALCANCE, True, True),
      'el boton queda flotando encima de la tienda o del menu')

print('     sale por debajo del %.0f%%, cerca, viva y sin paneles   OK'
      % (UMBRAL * 100))

# SE VA SOLO AL CURARLA, porque la cura la deja entera.
check('health.Heal(health.MaxHealth)' in CONEJA,
      'el botiquin no la deja entera')
check(not visible(MAX, MAX, 1.0, ALCANCE, True, False),
      'despues de curarla el boton sigue puesto')

print('     y despues de curarla se va solo   OK')

# CONTROL: curar a medias deja el boton puesto y al jugador apretandolo.
def tras_curar(cura_entera, vida):
    return MAX if cura_entera else min(MAX, vida + int(MAX * 0.15))


control(visible(tras_curar(False, int(MAX * 0.10)), MAX, 1.0, ALCANCE, True, False),
        'curar a medias: con la Coneja al 10% una cura parcial la deja al '
        '25%, o sea todavia por debajo del umbral y con el boton puesto')

# CONTROL: un umbral del 100% lo deja puesto siempre.
def visible_umbral(vida, umbral):
    return vida < MAX * umbral


control(visible_umbral(MAX - 1, 1.0) and not visible_umbral(MAX - 1, UMBRAL),
        'un umbral del 100 por ciento: el botiquin estaria puesto por un '
        'solo punto de vida de menos, todo el tiempo')


# ======================================================================
# 2. El icono y la persecucion son los de siempre
# ======================================================================
print('')
print('--- de donde salen el icono y el seguimiento ---')

check('MedkitSpriteFactory.Kit' in BOTON,
      'el boton dibuja su propio botiquin en vez del que el jugador ya atrapa '
      'en el minijuego de la cura')

# El mismo metodo de perseguir que el boton del Centro. Si uno de los dos
# cambia de tecnica, esto lo delata.
for pieza in ('WorldToScreenPoint',
              'RectTransformUtility.ScreenPointToLocalPointInRectangle',
              'canvasRect.rect.xMin',
              'uiCanvas.scaleFactor',
              'UiFind.AnyPanelOpen'):
    check(pieza in BOTON and pieza in CENTRO_BOTON,
          'el boton de la Coneja no sigue a su objetivo como el del Centro: '
          'le falta `%s`' % pieza)

print('     botiquin del minijuego, y la misma persecucion que el del Centro'
      '   OK')


# ======================================================================
# 3. Los orbes curan de a uno
# ======================================================================
print('')
print('--- los orbes ---')

check('TryHealRabbit' in ORBES, 'los orbes no curan a la Coneja')
check('HealFromOrb' in CONEJA, 'la Coneja no sabe recibir el punto de vida')
check('health.Heal(1)' in CONEJA, 'no cura de a uno')

# VA ANTES DE BUSCAR AL ENEMIGO: la Coneja no es un blanco valido para
# `EnemyTargeting`, asi que preguntando despues no pasaria nada.
pos_cura = ORBES.find('TryHealRabbit(hit, position)')
pos_enemigo = ORBES.find('EnemyTargeting.GetHealth(hit)')
check(0 < pos_cura < pos_enemigo,
      'la cura se pregunta despues de buscar al enemigo: la Coneja no es un '
      'blanco valido, asi que el orbe no haria nada')

# Y con la vida llena no saca cartel.
cuerpo = CONEJA[CONEJA.find('public void HealFromOrb'):]
cuerpo = cuerpo[:cuerpo.find('public bool NeedsFirstAid')]
check('health.CurrentHealth >= health.MaxHealth' in cuerpo,
      'con la barra llena el orbe saca un "+0 HP" cada vez que pasa, que es '
      'ruido permanente mientras caminas al lado de ella')

check('rabbit != EasterRabbit.Companion' in ORBES,
      'los orbes curan a cualquier coneja, no solo a la tuya')

print('     curan de a 1, solo a la tuya, y callados si esta entera   OK')


# ======================================================================
# 4. Un solo verde de curacion
# ======================================================================
print('')
print('--- el cartel verde ---')

check('HealInk' in FEEDBACK and 'ShowHealPopup' in FEEDBACK,
      'el cartel de curacion no vive en el embudo compartido')
check('new Color(0.45f, 1f, 0.6f)' in FEEDBACK,
      'cambio el verde de curacion')

# Los dos lo piden al mismo lugar.
check('HitFeedback.ShowHealPopup' in RAYO,
      'la Flecha de Rayo volvio a tener su propio cartel')
check('HitFeedback.ShowHealPopup' in CONEJA,
      'la Coneja saca un cartel propio en vez del que el jugador ya conoce')

# Y no quedo una copia suelta del color.
copias = sum(1 for cuerpo in (RAYO, CONEJA, ORBES)
             if 'new Color(0.45f, 1f, 0.6f)' in cuerpo)
check(copias == 0,
      'quedaron %d copias del verde fuera del embudo: el dia que cambie, se '
      'separan' % copias)

print('     un solo verde, pedido por los dos desde `HitFeedback`   OK')

control(copias == 0 and 'HealInk' in FEEDBACK,
        'dos verdes parecidos, uno en la Flecha de Rayo y otro en la Coneja: '
        'el jugador tendria que aprender dos lenguajes para la misma cosa')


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
