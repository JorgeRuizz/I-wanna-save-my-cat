# -*- coding: utf-8 -*-
"""La Daga Doble: el mago pega, y su sombra pega un parpadeo despues.

EL PEDIDO

  "Hay que agregar una habilidad especial tipo switch on y off que se
  desbloquea aleatoriamente al igual que otras habilidades: esta habilidad si
  debe poder desbloquearse como las demas normales en cajas, etc. Y es la
  'daga doble' donde player y su sombra pegan un dagazo en las 2 direcciones
  uno tras de otro rapido asi sin esperarse uno tras de otro literal, osea que
  cada dagazo golpeara hasta 2 veces a un solo enemigo, esto podra combinarse
  con la habilidad de daga automatica y convivir dando dagazos dobles
  automaticos. Agregala y dibujale un sprite homologado al estilo pixel que ya
  venimos manejando de los hud."

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. El segundo golpe como un cono opuesto: cubre la espalda pero no pega dos
     veces a nadie, que es la mitad del pedido.
  B. El segundo golpe entrando por `shadow`: cobraria el daño fraccionado de
     la Sombra (la mitad) aunque la Sombra ni este desbloqueada.
  C. Sin espera entre los dos: los dos golpes caen en el mismo cuadro y se ven
     como uno solo.
  D. Las dos hojas del icono cruzadas en X: a 24 pixeles se funden en una
     mancha.

Correr: python Tools/sim_daga_doble.py
"""

import io
import math
import os
import random
import re
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

fallas = []


def chequear(condicion, queja):
    if not condicion:
        fallas.append(queja)
        print('   FALLA: ' + queja)
    return condicion


def leer(ruta):
    with io.open(os.path.join(RAIZ, ruta), encoding='utf-8',
                 errors='ignore') as f:
        return f.read()


def script(nombre):
    texto = leer(os.path.join('Assets', 'Scripts', nombre))
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    texto = re.sub(r'///[^\r\n]*', '', texto)
    return re.sub(r'//[^\r\n]*', '', texto)


def num(texto, patron, nombre):
    m = re.search(patron, texto)
    if m is None:
        fallas.append('no se encontro `%s`' % nombre)
        return 0.0
    return float(m.group(1))


DAGA = script('PlayerMelee.cs')
TIPOS = script('SpecialAbilityType.cs')
PROGRESO = script('PlayerProgress.cs')
PICKUP = script('AbilityPickup.cs')
LOOT = script('LootDropperBase.cs')
INTERRUPTORES = script('SwitchableAbilities.cs')
REGISTRO = script('AbilityIconRegistry.cs')
ICONOS = script('QuickShopIconFactory.cs')
HUD = leer(os.path.join('Assets', 'Scripts', 'AbilityHudArt.cs'))
MANUAL = script('CatManualText.cs')
SOMBRA = script('ShadowClone.cs')

print('=' * 74)
print('LA DAGA DOBLE')
print('=' * 74)


# ====================================================== 1. esta registrada
print('')
print('1. Se consigue como cualquier otra')

print('')
print('      donde                              que hace falta')
for donde, texto, marca, queja in (
        ('el tipo', TIPOS, 'DagaDoble = 42', 'no existe en el enum'),
        ('el pozo del loot (cajas, cofres)', LOOT, 'SpecialAbilityType.DagaDoble,',
         'no entra en el sorteo de cajas y cofres'),
        ('el nombre del pickup', PICKUP, 'return "Daga Doble"', 'no tiene nombre'),
        ('"la tengo"', PICKUP, 'return PlayerProgress.DoubleDaggerUnlocked',
         'nadie puede preguntar si esta desbloqueada'),
        ('"acabo de agarrarla"', PICKUP, 'PlayerProgress.DoubleDaggerUnlocked = value',
         'agarrarla no desbloquea nada'),
        ('el icono del pickup', PICKUP, 'case SpecialAbilityType.DagaDoble: sprite',
         'el pickup sale sin dibujo'),
        ('el interruptor del HUD', INTERRUPTORES, 'type = SpecialAbilityType.DagaDoble',
         'no se puede prender ni apagar'),
        ('el manual del gato', MANUAL, 'case SpecialAbilityType.DagaDoble',
         'no se explica en el manual')):
    chequear(marca in texto, queja)
    print('      %-34s OK' % donde)

chequear('DoubleDaggerUnlocked' in PROGRESO and 'DoubleDaggerEnabled' in PROGRESO,
         'faltan las dos banderas: tenerla y tenerla prendida')
chequear('DoubleDaggerUnlocked = false;' in PROGRESO
         and 'DoubleDaggerEnabled = true;' in PROGRESO,
         'las banderas no se reinician en partida nueva')
chequear('DoubleDaggerEnabled = true;' in PROGRESO,
         'arranca apagada: quien la encontro tendria que ir a un panel para '
         'que le sirva')

# El pozo del loot es el mismo que usan los libreros (ver `CopyAbilityPool`).
chequear('CopyAbilityPool' in LOOT,
         'el pozo dejo de compartirse con los libreros')
print('')
print('      y el pozo es UNO solo: lo comparten las cajas, los cofres y los')
print('      libreros (`CopyAbilityPool`), asi que entra en los tres de una')


# ====================================================== 2. el segundo golpe
print('')
print('2. Que alcanza cada golpe')

RANGO = num(DAGA, r'attackRange = ([0-9.]+)f', 'attackRange')
CONO = num(DAGA, r'attackAngle = ([0-9.]+)f', 'attackAngle')
BARRIDO = num(DAGA, r'TwinSweepAngle = ([0-9.]+)f', 'TwinSweepAngle')
ESPERA = num(DAGA, r'TwinDaggerDelay = ([0-9.]+)f', 'TwinDaggerDelay')


def dentro(aim, p, cono, rango=RANGO):
    """`PlayerMelee.IsInsideSwing`, igual que en el juego."""
    d = math.hypot(p[0], p[1])
    if d > rango:
        return False
    if d < 0.01:          # pegado encima cuenta siempre
        return True
    coseno = (aim[0] * p[0] + aim[1] * p[1]) / d
    return math.degrees(math.acos(max(-1.0, min(1.0, coseno)))) <= cono * 0.5


random.seed(7)
ENEMIGOS = []
while len(ENEMIGOS) < 4000:
    x = random.uniform(-RANGO, RANGO)
    y = random.uniform(-RANGO, RANGO)
    if math.hypot(x, y) <= RANGO:
        ENEMIGOS.append((x, y))

ADELANTE = (1.0, 0.0)
ATRAS = (-1.0, 0.0)


def reparto(cono2):
    uno = dos = 0
    for p in ENEMIGOS:
        golpes = (1 if dentro(ADELANTE, p, CONO) else 0)
        golpes += (1 if dentro(ATRAS, p, cono2) else 0)
        if golpes >= 1:
            uno += 1
        if golpes == 2:
            dos += 1
    return uno, dos


print('')
print('      segundo golpe         tocados   con los dos   %%')
for etiqueta, cono2 in (('cono opuesto (%.0f)' % CONO, CONO),
                        ('medio giro (180)', 180.0),
                        ('vuelta entera (%.0f)' % BARRIDO, BARRIDO)):
    uno, dos = reparto(cono2)
    print('      %-21s %-9d %-13d %.0f%%'
          % (etiqueta, uno, dos, 100.0 * dos / max(1, uno)))

tocados, dobles = reparto(BARRIDO)
solo_adelante = sum(1 for p in ENEMIGOS if dentro(ADELANTE, p, CONO))

chequear(dobles > 0,
         'ningun enemigo recibe los dos golpes: "hasta 2 veces a un solo '
         'enemigo" no pasa nunca')
chequear(dobles == solo_adelante,
         'los que recibieron dos no son exactamente los del cono del mago: '
         '%d contra %d' % (dobles, solo_adelante))
chequear(tocados > dobles,
         'TODOS reciben dos: entonces no es "hasta 2", es siempre 2')

# --- CONTROL A: el cono opuesto no pega dos veces nunca.
_, dobles_cono = reparto(CONO)
chequear(dobles_cono == 0,
         'CONTROL A: con el cono opuesto tambien hay dobles, asi que la '
         'vuelta entera no hacia falta')
print('')
print('      con el cono opuesto la espalda queda cubierta pero NADIE recibe')
print('      los dos: por eso el segundo golpe da la vuelta (control)')


# ====================================================== 3. es del jugador
print('')
print('3. El segundo golpe es del jugador, no de la Sombra')

FRACCION = num(SOMBRA, r'BaseDamageFraction = ([0-9.]+)f', 'BaseDamageFraction')

chequear('twin: true' in DAGA, 'el segundo golpe no se marca como el de la daga doble')

# EL CUERPO DE LA RUTINA Y NADA MAS: cortar hasta el final del archivo se
# llevaba puesto el `shadow: true` de `PerformShadowAttack`, que es de la
# Sombra y tiene que seguir estando.
RUTINA = DAGA[DAGA.index('private IEnumerator TwinAttackRoutine'):]
RUTINA = RUTINA[:RUTINA.index('twin: true') + len('twin: true')]

chequear('shadow: true' not in RUTINA,
         'CONTROL B: el segundo golpe entra por `shadow`, y entonces cobra el '
         'daño fraccionado de la Sombra (%.0f%%) aunque la Sombra ni este '
         'desbloqueada' % (FRACCION * 100))
chequear('bool quiet = shadow || twin;' in DAGA,
         'el segundo golpe repite el destello del arco: el indicador '
         'parpadearia al doble')
chequear('bool dark = shadow || twin;' in DAGA,
         'el segundo golpe no se dibuja oscuro: no se lee como el de la sombra')

print('')
print('      que cambia `twin`     el dibujo (oscuro) y el destello (no se repite)')
print('      que NO cambia         el daño, el empujon del Centro y la autoria')
print('      daño del golpe        entero; con `shadow` seria el %.0f%% de la Sombra'
      % (FRACCION * 100))


# ====================================================== 4. el ritmo
print('')
print('4. Uno tras otro, sin esperarse')

chequear(ESPERA > 0.0,
         'CONTROL C: sin espera los dos golpes caen en el mismo cuadro y se '
         'ven como uno solo')
chequear(ESPERA <= 0.2,
         'la espera es de %.2f s: pasadas las dos decimas dejan de leerse '
         'como un movimiento' % ESPERA)

print('')
print('      a 60 fps son %.1f cuadros de diferencia' % (ESPERA * 60))
print('      cuadros   0         %d' % round(ESPERA * 60))
print('      golpe     el mago   la sombra')

chequear('Time.deltaTime' in RUTINA,
         'la espera usa el reloj de afuera: en camara lenta el segundo golpe '
         'se adelantaria al primero')

cola = DAGA[DAGA.index('private IEnumerator TwinAttackRoutine'):]
cola = cola[:cola.index('PerformAttack(transform.position, aim, range, angle, twin: true')]
chequear('isActiveAndEnabled' in cola,
         'si el mago muere o se cae en el medio, el segundo golpe sale igual')
chequear('DoubleDaggerEnabled' in cola,
         'apagar la habilidad en el medio no cancela el golpe que venia')


# ====================================================== 5. con la automatica
print('')
print('5. Convive con la Daga Automatica')

manual = DAGA[DAGA.index('PerformAttack(transform.position, aim, EffectiveRange, EffectiveAngle,'):]
manual = manual[:manual.index('private int GetAutoCooldownRangeSteps')]
automatico = DAGA[DAGA.index('private void TryAutoAttack'):]
automatico = automatico[:automatico.index('private void PerformTwinAttack')]

chequear('PerformTwinAttack' in manual, 'el dagazo manual no la dispara')
chequear('PerformTwinAttack' in automatico, 'la Daga Automatica no la dispara')
chequear('PerformShadowAttack' in manual and 'PerformShadowAttack' in automatico,
         'se perdio el golpe de la Sombra por el camino')

print('')
print('      con la Sombra tambien prendida, un dagazo son TRES golpes:')
print('        1. el del mago, al cono de adelante')
print('        2. el del clon, al cono de atras (es otra habilidad)')
print('        3. el de la daga doble, la vuelta entera')
print('      ninguna se dobla a si misma, asi que no se multiplican entre si')


# ====================================================== 6. el dibujo
print('')
print('6. El sprite, en los dos estilos del HUD')

chequear('TwinBlades' in ICONOS, 'falta el icono dibujado por formula')
chequear('QuickShopIconFactory.TwinBlades' in REGISTRO,
         'el registro de iconos no lo usa')
chequear('SpecialAbilityType.DagaDoble, new[]' in HUD,
         'falta el glifo pixelado de la tira del HUD, que es el estilo que se pidio')

# --- el glifo, medido.
bloque = HUD[HUD.index('SpecialAbilityType.DagaDoble, new[]'):]
bloque = bloque[:bloque.index('},')]
filas = re.findall(r'"([^"]*)"', bloque)

chequear(len(filas) == 22, 'el glifo tiene %d filas y no 22' % len(filas))
chequear(all(len(f) == 22 for f in filas),
         'alguna fila del glifo no mide 22')

paleta = set(re.findall(r"\{ '(.)',", HUD))
usados = set(''.join(filas)) - set('.')
chequear(usados <= paleta,
         'el glifo usa colores que no estan en la paleta: %s'
         % ''.join(sorted(usados - paleta)))

print('')
for f in filas:
    print('      ' + f.replace('.', ' '))

# Dos piezas separadas, no una mancha: ninguna columna las une.
# EL CONTORNO NO CUENTA PARA SABER DE QUIEN ES LA COLUMNA: la 'o' la usan
# las dos dagas, asi que mirandola las dos parecen ocupar todo el ancho.
# Lo que separa una de la otra es el RELLENO.
acero = set('34689a')
morado = set('NOpq')
col_acero = [x for x in range(22) if any(f[x] in acero for f in filas)]
col_morado = [x for x in range(22) if any(f[x] in morado for f in filas)]

print('')
print('      el relleno de acero ocupa las columnas %d-%d; el morado, %d-%d'
      % (min(col_acero), max(col_acero), min(col_morado), max(col_morado)))

chequear(max(col_acero) < min(col_morado),
         'CONTROL D: las dos hojas se pisan en alguna columna — a este tamanio '
         'se leerian como una mancha y no como dos dagas')
print('      no comparten ni una columna de relleno: se leen como dos   OK')

chequear(morado & usados,
         'la segunda daga no esta en morado: sobre la placa del HUD, que es '
         'casi negra, una sombra negra desaparece')


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - la Daga Doble sale de cajas y cofres como cualquier otra, se')
print('prende y se apaga en el panel del retrato, y cada dagazo —manual o')
print('automatico— sale dos veces a %.0f cuadros de distancia: %d de cada %d'
      % (ESPERA * 60, dobles, tocados))
print('enemigos tocados se comen los dos')
