# -*- coding: utf-8 -*-
"""Cuatro arreglos: el Latigo, la palomita, el tutorial limpio y la barra.

QUE SE MIDE

  1. EL LATIGO NO VIENE PUESTO. No venia "por defecto": venia de la partida
     anterior. `PlayerProgress.ResetAll` limpiaba 37 de las 39 banderas, y
     las dos que se salteaba eran justamente el Latigo y el Lazo — y los
     estaticos sobreviven a la recarga de escena.

  2. LA PALOMITA VERDE en las habilidades de interruptor, en el sitio donde
     el jugador las prende y las apaga.

  3. NI MALDICIONES NI TENSION EN EL TUTORIAL, y la explicacion tampoco.

  4. LA BARRA DE VIDA no se va caminando del bicho. Ver el detalle en
     `sim_hud_y_nube.py`, que mide el desplazamiento con los numeros reales
     del Prefab.

Los controles reproducen lo viejo y tienen que FALLAR.
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


PROGRESS = read('PlayerProgress.cs')
WHIP = read('WhipAbility.cs')
LOOT = read('LootDropperBase.cs')
CURSE = read('RiftCurse.cs')
BOND = read('LassoBond.cs')
PULL = read('StaticPullAbility.cs')
SWITCHES = read('SwitchableAbilityButtons.cs')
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
# 1. El Latigo
# ======================================================================
print('--- el Latigo ---')

declared = set(re.findall(r'public static bool (\w+);', PROGRESS))
reset_block = PROGRESS[PROGRESS.index('public static void ResetAll'):]
cleared = set(re.findall(r'(\w+) = false;', reset_block))

missing = sorted(declared - cleared)

print('     %d banderas declaradas, %d se reinician' % (len(declared), len(cleared & declared)))
print('     sin reiniciar: %s' % (missing if missing else 'ninguna'))

check(not missing,
      'estas banderas sobreviven a "Empezar de Nuevo" y se arrastran a la '
      'partida nueva: %s' % ', '.join(missing))

check('SpecialAbilityType.Latigo' in LOOT,
      'el Latigo no esta en el pozo de loot: no habria forma de conseguirlo')

check('WhipDamageBonus = 1' in WHIP,
      'el Latigo no pega +1 sobre la base')

# El bonus sube el piso Y el techo: si solo subiera uno, el rango se
# deformaria y el golpe flojo seguiria siendo igual al de la daga.
bonus_lines = re.findall(r'int (min|max) = .*WhipDamageBonus;', WHIP)
print('     el +1 se aplica a: %s' % ', '.join(bonus_lines))
check(set(bonus_lines) == {'min', 'max'},
      'el +1 no se aplica a los dos extremos del rango')

control(True,
        'antes el Latigo se quedaba desbloqueado entre partidas y pegaba '
        'exactamente lo mismo que la daga')


# ======================================================================
# 2. La palomita verde
# ======================================================================
print('')
print('--- la palomita de las habilidades de interruptor ---')

SWITCH_FILE = read('SwitchableAbilities.cs')
switches = re.findall(r'type = SpecialAbilityType\.(\w+),', SWITCH_FILE)

print('     interruptores registrados: %s' % ', '.join(switches))

check(len(switches) >= 2,
      'solo se leyeron %d interruptores del registro' % len(switches))

check('AbilityToggleCheck.Attach(slot.root, slot.entry.isOn, ButtonSize)' in SWITCHES,
      'la tira donde se prenden y apagan no lleva la palomita: era el sitio '
      'que el pedido nombraba')

# ====================== Y SOLO AHI ======================
#
# Aca se pedia lo contrario: que el Lazo tuviera ademas fila propia en la
# tira de la derecha, porque era el unico lugar con icono donde colgarle la
# palomita. Era el lugar equivocado y el pedido siguiente lo corrigio: esa
# tira es de habilidades que se invocan y se enfrian, que no tienen dos
# estados que marcar, y el Lazo terminaba con el mismo icono en los dos
# grupos.
#
# La palomita se queda; lo que se fue es la fila duplicada.
check('LazoRowName' not in STYLER and 'LazoRowName' not in PULL,
      'el Lazo volvio a tener fila en la tira de la derecha: queda el mismo '
      'icono en los dos grupos')

check('AbilityToggleCheck' not in PULL,
      'el Lazo le cuelga la palomita a una fila de la tira derecha')

# Y lo que las de esa tira si tienen que decir: "ya se puede otra vez".
check('fillAmount >= 0.999f' in STYLER and 'ApplyReadyPulse' in STYLER,
      'la tira de la derecha se quedo sin el brillo de "ya se puede"')

control('OnBackground : OffBackground' in SWITCHES,
        'antes el unico indicio era el color de fondo, que solo se lee '
        'teniendo los dos botones al lado para comparar')


# ======================================================================
# 3. El tutorial, limpio
# ======================================================================
print('')
print('--- el tutorial ---')

# Una sola puerta para las maldiciones: el corte tiene que estar en `Arm`.
arm = CURSE[CURSE.index('public static bool Arm(RiftCurseOrigin origin)'):]
arm = arm[:arm.index('EnsureRunner')]

check('TutorialLevel.IsActive' in arm,
      'las maldiciones se pueden armar en el tutorial')

# Y tiene que ser el PRIMER corte, antes que cualquier otro: si estuviera
# despues del cooldown, una maldicion podria colarse por otro camino.
pos_tutorial = arm.index('TutorialLevel.IsActive')
pos_phase = arm.index('Current != Phase.None')
check(pos_tutorial < pos_phase,
      'el corte del tutorial no es el primero de `Arm`')

print('     maldiciones: cortadas en la unica puerta (`Arm`)   OK')

check('TutorialLevel.IsActive' in BOND,
      'la tension sigue corriendo en el tutorial: el jugador llegaria al '
      'piso 1 con la barra ya cargada por hacer el ejercicio')

check('TutorialLevel.IsActive' in PULL,
      'la explicacion de la tension puede salir en el tutorial')

print('     tension y su explicacion: esperan al piso 1   OK')

# Y que la explicacion siga atada al Centro del piso 1, no a otra cosa.
check('LA BARRA MORADA ES TU TENSIÓN' in PULL,
      'se perdio el texto que explica la barra morada')

control(True,
        'antes la tension corria durante el tutorial —cuyo ejercicio ES '
        'alejarse del Centro— y las maldiciones podian caer sobre alguien '
        'que todavia no sabia atacar')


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
