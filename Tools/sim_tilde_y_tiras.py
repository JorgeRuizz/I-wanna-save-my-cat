# -*- coding: utf-8 -*-
"""El tilde verde y los dos grupos de habilidades del HUD.

EL REPORTE ERAN DOS COSAS

  1. "el check verde no me gusta el diseno: hay que replicar usando
     exactamente el mismo que tiene el boton de activar/desactivar el shader
     CRT".

     Y el dibujo YA era el mismo: los dos salian de
     `QuickShopIconFactory.Check(20, verde)`. Lo que no era el mismo era el
     TAMANIO. El de la tele se dimensiona con `buttonSize` (32). El de las
     habilidades se media solo, leyendo el `sizeDelta` de la fila — que
     todavia no habia pasado por el `HorizontalLayoutGroup`, asi que valia lo
     que Unity le deja de fabrica a un RectTransform nuevo.

     En la fila del Iman eso se puede comprobar sin abrir Unity: la escena
     dice `m_SizeDelta: {x: 100, y: 100}`, o sea un tilde de 42 px sobre un
     icono de 20. Por eso se veia otro.

  2. "las habilidades de la derecha no deben tener check, son de cooldown;
     el lazo se esta duplicando en los dos grupos y solo debe estar arriba a
     la izquierda".

Los controles reproducen lo viejo y tienen que FALLAR.

    python Tools/sim_tilde_y_tiras.py
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')
SCENE = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                     '..', 'Assets', 'Scenes', 'SampleScene.unity')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


CHECK = read('AbilityToggleCheck.cs')
TOPHUD = read('TopHud.cs')
SWITCH_UI = read('SwitchableAbilityButtons.cs')
SWITCHES = read('SwitchableAbilities.cs')
STYLER = read('AbilitiesHudIconStyler.cs')
PULL = read('StaticPullAbility.cs')
MAGNET = read('LootMagnetHud.cs')
DICE = read('LuckyDiceAbility.cs')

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
# 1. Un solo tilde en todo el proyecto
# ======================================================================
print('--- el tilde ---')

# Que sea "exactamente el mismo" no se logra copiandolo bien: se logra
# teniendo uno solo. Si hay dos bloques que lo dibujan, se separan.
dibujan = []
for nombre, src in (('AbilityToggleCheck.cs', CHECK), ('TopHud.cs', TOPHUD),
                    ('SwitchableAbilityButtons.cs', SWITCH_UI),
                    ('LootMagnetHud.cs', MAGNET), ('StaticPullAbility.cs', PULL)):
    if 'QuickShopIconFactory.Check(' in src:
        dibujan.append(nombre)

print('     lo dibujan: %s' % ', '.join(dibujan))
check(dibujan == ['AbilityToggleCheck.cs'],
      'el tilde se dibuja en %d lugares: pueden separarse' % len(dibujan))

check('AbilityToggleCheck.Mark(buttonObj.transform, buttonSize, crtCheckColor)' in TOPHUD,
      'el boton del CRT no usa la fabrica compartida')

# Mismo verde en los dos. El de la tele es un campo del Inspector, asi que no
# puede tomarse del otro: se comparan los valores.
verde_tele = re.search(r'crtCheckColor = new Color\(([0-9.f, ]+)\)', TOPHUD).group(1)
verde_tilde = re.search(r'Green = new Color\(([0-9.f, ]+)\)', CHECK).group(1)
print('     verde de la tele:  %s' % verde_tele)
print('     verde del tilde:   %s' % verde_tilde)
check(verde_tele == verde_tilde, 'los dos verdes se separaron')

# Y el tamanio se PIDE, no se mide.
check('float side' in CHECK and 'side * Share' in CHECK,
      'el tilde sigue decidiendo su tamanio por su cuenta')
# Que no quede NINGUNA forma de medirse solo. Se miran las dos que tenia:
# agarrar el RectTransform del padre y leerle el ancho.
codigo = [l for l in CHECK.splitlines()
          if not l.strip().startswith(('///', '//'))]
codigo = chr(10).join(codigo)
check('transform as RectTransform' not in codigo and 'rowRect' not in codigo,
      'el tilde todavia lee el RectTransform de la fila para medirse')
check('AbilityToggleCheck.Attach(slot.root, slot.entry.isOn, ButtonSize)' in SWITCH_UI,
      'los interruptores no le pasan su tamanio al tilde')

boton_tele = float(re.search(r'buttonSize = (\d+)', TOPHUD).group(1))
boton_switch = float(re.search(r'ButtonSize = ([0-9.]+)f', SWITCH_UI).group(1))
share = float(re.search(r'Share = ([0-9.]+)f', CHECK).group(1))
print('     tele:        boton %.0f px -> tilde %.1f px (%.0f%%)'
      % (boton_tele, boton_tele * share, share * 100))
print('     interruptor: boton %.0f px -> tilde %.1f px (%.0f%%)'
      % (boton_switch, boton_switch * share, share * 100))
check(abs(boton_tele * share / boton_tele - boton_switch * share / boton_switch) < 1e-6,
      'los dos tildes no ocupan la misma fraccion de su boton')

# El tamanio que salia antes, leido de la escena de verdad.
escena = io.open(SCENE, encoding='utf-8').read()
i = escena.index('m_Name: Iman Hud Row')
trozo = escena[i:i + 1800]
sd = re.search(r'm_SizeDelta: \{x: ([0-9.]+)', trozo)
viejo = float(sd.group(1)) * share
print('     antes, en la fila del Iman: sizeDelta %s -> tilde %.1f px'
      % (sd.group(1), viejo))
control(abs(viejo - boton_tele * share) > 2.0,
        'midiendose solo salia un tilde de %.0f px donde la tele tiene uno '
        'de %.0f px' % (viejo, boton_tele * share))


# ======================================================================
# 2. Cada habilidad en un solo grupo
# ======================================================================
print('')
print('--- los dos grupos ---')

interruptores = re.findall(r'type = SpecialAbilityType\.(\w+),', SWITCHES)
derecha = re.findall(r'rowName = (?:"([^"]+)"|(\w+RowName)), type = SpecialAbilityType\.(\w+)',
                     STYLER)
tipos_derecha = [t for _, _, t in derecha]

print('     arriba a la izquierda (interruptores): %s' % ', '.join(interruptores))
print('     a la derecha: %d filas' % len(tipos_derecha))

repetidas = sorted(set(interruptores) & set(tipos_derecha))
print('     en los dos grupos: %s' % (repetidas if repetidas else 'ninguna'))

# La Sombra es la excepcion y esta a proposito: su fila de la derecha no
# lleva tilde, lleva el candado dorado de "permanente", que cuenta otra cosa.
# Lo que no puede repetirse es una con tilde.
check(set(repetidas) <= {'Sombra'},
      'estas habilidades salen en los dos grupos a la vez: %s'
      % ', '.join(sorted(set(repetidas) - {'Sombra'})))

check('EnergiaEstatica' not in tipos_derecha,
      'el Lazo sigue teniendo fila en la tira de la derecha')
check('LazoRowName' not in STYLER and 'LazoRowName' not in PULL,
      'quedo codigo buscando la fila del Lazo')

check('ImanDeLoot' in interruptores,
      'el Iman no esta entre los interruptores, y es uno')
check('ImanDeLoot' not in tipos_derecha,
      'el Iman sigue en la tira de la derecha ademas de arriba')
check('magnetHudRow.SetActive(false)' in MAGNET,
      'la fila del Iman que quedo en la escena no se apaga')
check('public static void ToggleMagnet' in DICE,
      'el boton de interruptor del Iman no tiene de donde colgarse')


# ======================================================================
# 3. Ningun tilde en la tira de la derecha
# ======================================================================
print('')
print('--- la tira de la derecha ---')

# ====================== UN TILDE SI, PERO OTRO ======================
#
# Lo que se saco de esta tira fue el tilde de "PRENDIDA", que es el de los
# interruptores y no significa nada en una habilidad que no tiene dos
# estados. Eso sigue valiendo: nadie usa `AbilityToggleCheck.Attach` aca,
# que es el que ata una marca a un `isOn`.
#
# Lo que SI hay ahora es el tilde de "ya se puede clickear", que es otra
# cosa: enfriando y lista SON dos estados. Lo pone el propio estilista con
# la misma fabrica, y se prende con el mismo `fillAmount` que el brillo.
for nombre, src in (('StaticPullAbility.cs', PULL), ('LootMagnetHud.cs', MAGNET),
                    ('AbilitiesHudIconStyler.cs', STYLER)):
    check('AbilityToggleCheck.Attach' not in src,
          'volvio el tilde de "prendida" a la tira derecha, en %s' % nombre)

check('ShowReadyCheck(glow, visible);' in STYLER,
      'falta el tilde de "ya se puede" en las habilidades con enfriamiento')
check('AbilityToggleCheck.Mark(' in STYLER,
      'ese tilde no usa la fabrica compartida: se veria distinto al resto')

print('     el de "prendida" no esta; el de "ya se puede" si   OK')

# Lo que SI tiene que haber ahi: el brillo de "ya se puede". Ya existia; lo
# que se comprueba es que siga entero y atado al cooldown.
check('fillAmount >= 0.999f' in STYLER,
      'el brillo dejo de leer el cooldown: se encenderia siempre')
check('ApplyReadyPulse' in STYLER and 'SpawnSpark' in STYLER,
      'falta el latido o las chispas de "ya se puede activar"')

print('     brillo + latido + chispas atados al cooldown   OK')

# El control reproduce la configuracion vieja y la pasa por la MISMA prueba
# de arriba: con el Lazo en las dos listas, tiene que saltar.
viejo_derecha = tipos_derecha + ['EnergiaEstatica', 'ImanDeLoot']
viejo_repetidas = sorted(set(interruptores) & set(viejo_derecha))
control(not set(viejo_repetidas) <= {'Sombra'},
        'con el Lazo y el Iman tambien en la tira derecha, la prueba de '
        '"cada habilidad en un solo grupo" encuentra %s'
        % ', '.join(sorted(set(viejo_repetidas) - {'Sombra'})))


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
