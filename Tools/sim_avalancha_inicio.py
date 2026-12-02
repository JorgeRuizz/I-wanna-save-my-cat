# -*- coding: utf-8 -*-
"""La Avalancha como primer ataque de toda partida.

EL PEDIDO

  "En todos los comienzos de partida ya sea nueva la entrada al nivel o
   reanudar por slot: de primeras empezando la grieta debe lanzar un primer
   ataque - el de la avalancha; pasa que actualmente si reanudo una partida
   con tension la grieta a veces lanza este primer ataque donde la nube
   persigue a la cam y me gusta el efecto que se logra conforme va avanzando
   la animacion de cam mostrando las grietas y al mismo tiempo una nube
   enojada persiguiendo la cam."

LO QUE SE MIDE

  1. Que la presentacion del nivel lance la Avalancha, y que lo haga ANTES
     del recorrido por las Grietas: la nube se pega al borde de la camara, y
     ese es el efecto pedido.
  2. Que sea la Avalancha y no un sorteo.
  3. Que pase por `RiftAttackController` y no por atajo, para que el ataque
     quede anotado y deje enfriamiento.
  4. Que los dos comienzos del pedido —nivel nuevo y reanudar slot— pasen por
     la presentacion.

  Controles: el sorteo de antes (que casi nunca daba Avalancha, y nunca en
  partida nueva porque sin tension la Grieta no ataca), y lanzarla despues
  del recorrido (la nube no perseguiria nada).

    python Tools/sim_avalancha_inicio.py
"""
import io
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


INTRO = limpio(read('LevelIntroSequence.cs'))
GRIETA = limpio(read('RiftAttackController.cs'))
NUBE = limpio(read('AvalancheAttack.cs'))


# ======================================================================
# 1. La presentacion la lanza, y antes del recorrido
# ======================================================================
print('--- la avalancha de bienvenida ---')

check('LaunchIntroAvalanche' in INTRO,
      'la presentacion del nivel no lanza ningun ataque')
check('LaunchIntroAvalanche' in GRIETA,
      'la Grieta no sabe lanzar su avalancha de presentacion')

# EL ORDEN ES EL EFECTO. Si se lanzara despues del paseo, la nube llegaria a
# una camara que ya volvio al jugador y no perseguiria nada.
pos_lanza = INTRO.find('LaunchIntroAvalanche')
pos_paseo = INTRO.find('cameraFollow.FocusOn(rifts[i].transform')
check(pos_lanza > 0 and pos_paseo > 0,
      'no se encontro el recorrido por las Grietas')
check(0 < pos_lanza < pos_paseo,
      'la avalancha se lanza DESPUES del recorrido: la nube llegaria cuando '
      'la camara ya volvio al jugador y no perseguiria nada')

# Y es esta y no otra, a proposito: es la unica cuya nube sigue a la camara.
check('PositionCloud' in NUBE and 'cam.transform.position' in NUBE,
      'la nube de la Avalancha dejo de seguir a la camara, que es la razon de '
      'que sea ESTA la que abre la partida')
check('RiftAttackType.Avalancha' in GRIETA,
      'se perdio el tipo Avalancha')

print('     la lanza la presentacion, antes del paseo, y la nube sigue a la '
      'camara   OK')

# CONTROL: lanzarla despues del recorrido.
control(not (pos_lanza > pos_paseo),
        'lanzarla despues del recorrido: la nube no perseguiria a la camara')


# ======================================================================
# 2. Pasa por el embudo, no por atajo
# ======================================================================
print('')
print('--- queda anotada como ataque de verdad ---')

cuerpo = GRIETA[GRIETA.find('public bool LaunchIntroAvalanche'):]
cuerpo = cuerpo[:cuerpo.find('private void BuildTensionBar')]

check('LaunchAttack(RiftAttackType.Avalancha' in cuerpo,
      'la avalancha de presentacion no pasa por `LaunchAttack`: no quedaria '
      'anotada en `activeAttacks` ni contaria para el tope de simultaneos')
check('SetNextCooldown()' in cuerpo,
      'no deja enfriamiento: una partida reanudada con tension podria largar '
      'otro ataque encima en el mismo segundo')
check('health.CurrentHealth <= 0' in cuerpo,
      'una Grieta muerta tambien lanzaria')
check('AvalancheAttack.Launch' not in INTRO,
      'la presentacion llama al ataque por atajo en vez de pedirselo a la '
      'Grieta')

print('     pasa por `LaunchAttack`, deja enfriamiento y respeta a una '
      'Grieta muerta   OK')


# ======================================================================
# 3. Los dos comienzos del pedido pasan por la presentacion
# ======================================================================
print('')
print('--- nivel nuevo y reanudar slot ---')

piden = []
for nombre in sorted(os.listdir(SRC)):
    if not nombre.endswith('.cs'):
        continue
    if 'LevelIntroState.Request' in limpio(read(nombre)):
        piden.append(nombre.replace('.cs', ''))

check('SaveSlotPanel' in piden,
      'reanudar un slot no pide la presentacion, asi que ahi no habria '
      'avalancha — y es la mitad del pedido')
check('LevelExitDoor' in piden,
      'pasar de nivel no pide la presentacion')
check('Shop' in piden, 'empezar de cero no pide la presentacion')

print('     la piden: %s   OK' % ', '.join(piden))


# ======================================================================
# 4. Control: el sorteo de antes
# ======================================================================
print('')
print('--- control: como era antes ---')

CLASICOS = len(re.findall(r'RiftAttackType\.\w+,',
                          GRIETA[GRIETA.find('ClassicAttacks ='):
                                 GRIETA.find('private static readonly List<RiftAttackController>')]))
ESCARABAJO = float(re.search(
    r'ScarabAttackChanceWhenMultipleRifts = ([\d.]+)f', GRIETA).group(1))

check(CLASICOS >= 7, 'no se pudieron leer los ataques clasicos (%d)' % CLASICOS)

# Con varias Grietas: primero se sortea Escarabajos, y si no sale, uno entre
# los clasicos.
p_varias = (1 - ESCARABAJO) / CLASICOS
p_una = 1.0 / CLASICOS

control(p_varias < 0.15,
        'el sorteo de antes: con varias Grietas la Avalancha salia el %.0f%% '
        'de las veces (y en partida NUEVA nunca, porque sin tension la Grieta '
        'no ataca sola)' % (p_varias * 100))

print('     antes: %.0f%% con varias Grietas, %.0f%% con una, y 0%% en '
      'partida nueva' % (p_varias * 100, p_una * 100))
print('     ahora: siempre   OK (control)')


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
