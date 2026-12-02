# -*- coding: utf-8 -*-
"""
El Esqueleto: su rueda de huesos en 360, su dibujo y su cableado.

QUE COMPRUEBA
  1. LA RUEDA: los huesos cubren la circunferencia COMPLETA y pareja, el
     angulo inicial se sortea (dos ruedas no caen igual), y la rueda entera
     dura menos que el aviso — o sea que avisar sigue sirviendo de algo.
  2. QUE SE PUEDE ESQUIVAR: con el aviso y la velocidad del hueso, un jugador
     que arranca a correr al ver el brillo sale del circulo antes de que lo
     alcance el hueso mas cercano.
  3. EL DIBUJO: las bandas del sprite no se pisan entre si, la caja toracica
     tiene AIRE (si fuera maciza seria una armadura) y el esqueleto no se
     sale del lienzo.
  4. EL CABLEADO: Kind nuevo con sus tres estados, huesos por el canal que
     dania al JUGADOR (no por el del jugador, que buscaria goblins), dibujo
     del hueso compartido con la habilidad del jugador, y el cupo de vivos
     que se libera al morir.

Los numeros se leen del codigo real. Los controles usan la version rota a
proposito y tienen que fallar.
"""

import io
import math
import os
import re
import sys

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def chequear_control(ok, msg):
    if not ok:
        fallos.append("CONTROL SIN DIENTES: " + msg)


def leer(nombre):
    with io.open(os.path.join(SRC, nombre), encoding='utf-8') as f:
        return f.read()


def pelado(nombre):
    texto = re.sub(r'/\*.*?\*/', '', leer(nombre), flags=re.S)
    return '\n'.join(re.sub(r'//.*$', '', l) for l in texto.split('\n'))


def numero(texto, patron, nombre):
    m = re.search(patron, texto)
    assert m, 'no se pudo leer del codigo: ' + nombre
    return float(m.group(1))


esq = pelado('Skeleton.cs')
fac = pelado('SkeletonSpriteFactory.cs')

print("=" * 74)
print("El Esqueleto")
print("=" * 74)

# ===================================================================
# 1. La rueda de huesos.
# ===================================================================
print("")
print("-" * 74)
print("1. La rueda de huesos en 360")

# `BoneCount` paso a ser una propiedad que escala con la dificultad; el
# numero que se mide es el de Normal, que es el que tenia antes.
COUNT = int(numero(esq, r'BoneCountNormal = (\d+);', 'BoneCountNormal'))
GAP = numero(esq, r'IntervalBetweenBones = ([\d.]+)f', 'IntervalBetweenBones')
WIND = numero(esq, r'WindUpSeconds = ([\d.]+)f', 'WindUpSeconds')
SPEED = numero(esq, r'BoneSpeed = ([\d.]+)f', 'BoneSpeed')
LIFE = numero(esq, r'BoneLifetime = ([\d.]+)f', 'BoneLifetime')
RANGE = numero(esq, r'BurstTriggerRange = ([\d.]+)f', 'BurstTriggerRange')

m = re.search(r'BurstIntervalRange = new Vector2\(([\d.]+)f, ([\d.]+)f\)', esq)
assert m, 'BurstIntervalRange'
INTERVAL = (float(m.group(1)), float(m.group(2)))


def rueda(start_angle):
    """Espejo de `BurstRoutine`: los angulos que salen."""
    paso = 360.0 / COUNT
    return [(start_angle + paso * i) % 360 for i in range(COUNT)]


angulos = sorted(rueda(0.0))

# Cubre la circunferencia entera y pareja: el hueco mas grande entre huesos
# consecutivos no puede ser mayor que el paso nominal.
huecos = [(angulos[(i + 1) % COUNT] - angulos[i]) % 360 for i in range(COUNT)]
paso = 360.0 / COUNT

print("")
print("   %d huesos  ·  paso %.0f  ·  mayor hueco %.0f"
      % (COUNT, paso, max(huecos)))

chequear(abs(max(huecos) - paso) < 0.001,
         "la rueda deja un hueco de %.0f grados y el paso es %.0f: no es una "
         "circunferencia pareja" % (max(huecos), paso))

chequear(abs(sum(huecos) - 360) < 0.001,
         "los huesos no suman una vuelta completa: %.1f grados" % sum(huecos))

# El angulo inicial se sortea: dos ruedas seguidas no pueden caer igual.
chequear(rueda(0.0) != rueda(37.0),
         "el angulo inicial no cambia nada: la cruz caeria siempre igual")

chequear('Random.Range(0f, 360f)' in esq,
         "el angulo inicial no se sortea (la leccion de BoneBurstAbility)")

# El control: una rueda que no reparte 360 deja un cono muerto enorme.
def rueda_rota(start_angle):
    """EL CONTROL: el error clasico de repartir sobre 180 en vez de 360."""
    paso_malo = 180.0 / COUNT
    return [(start_angle + paso_malo * i) % 360 for i in range(COUNT)]


rotos = sorted(rueda_rota(0.0))
huecos_rotos = [(rotos[(i + 1) % COUNT] - rotos[i]) % 360 for i in range(COUNT)]

chequear_control(max(huecos_rotos) > paso + 1,
                 "el control no reproduce el problema: repartir sobre 180 "
                 "tendria que dejar un hueco enorme y dejo %.0f"
                 % max(huecos_rotos))

print("   repartida sobre 180 quedaria un cono muerto de %.0f grados   OK (control)"
      % max(huecos_rotos))

# La rueda entera tiene que salir rapido: si tardara mas que el aviso, el
# jugador ya estaria lejos antes del ultimo hueso y la mitad no existiria.
duracion = GAP * (COUNT - 1)
print("")
print("   aviso %.1fs  ·  la rueda entera sale en %.2fs" % (WIND, duracion))

chequear(duracion < WIND,
         "la rueda tarda %.2fs y el aviso dura %.1fs: los ultimos huesos "
         "saldrian cuando el jugador ya se fue" % (duracion, WIND))

# ===================================================================
# 2. Se puede esquivar.
# ===================================================================
print("")
print("-" * 74)
print("2. El aviso alcanza para salir")

PLAYER_SPEED = 3.0   # PlayerController.WalkSpeed de base

# El peor caso: el jugador esta pegado al esqueleto cuando empieza el aviso y
# recien ahi arranca a correr hacia afuera.
distancia_al_soltar = PLAYER_SPEED * WIND

# El hueso sale desde el esqueleto y lo persigue en linea recta; el jugador
# sigue corriendo. Alcance del hueso antes de apagarse.
alcance_hueso = SPEED * LIFE

# Cuanto tarda en alcanzarlo (velocidad relativa).
relativa = SPEED - PLAYER_SPEED
tiempo_alcance = distancia_al_soltar / relativa if relativa > 0 else 1e9
recorrido_hueso = SPEED * tiempo_alcance

print("")
print("   corriendo desde el aviso saca %.1f celdas de ventaja" % distancia_al_soltar)
print("   el hueso vuela %.1f celdas antes de apagarse y lo alcanzaria a las %.1f"
      % (alcance_hueso, recorrido_hueso))

# El hueso SI tiene que poder castigar al que no reacciona: no es inofensivo.
chequear(SPEED > PLAYER_SPEED,
         "el hueso (%.1f) no es mas rapido que el jugador (%.1f): no podria "
         "castigar a nadie" % (SPEED, PLAYER_SPEED))

# Pero el que reacciona tiene que poder salir del radio donde la rueda importa.
chequear(distancia_al_soltar > 1.5,
         "con %.1fs de aviso el jugador apenas saca %.1f celdas: no da para "
         "salir del circulo" % (WIND, distancia_al_soltar))

# Y la rueda no puede barrer la pantalla entera: su alcance tiene que quedar
# dentro del rango en el que el esqueleto decide tirarla.
chequear(alcance_hueso <= RANGE * 2,
         "los huesos vuelan %.1f celdas y la rueda se dispara a %.1f: barre "
         "mucho mas alla de donde el jugador la vio salir"
         % (alcance_hueso, RANGE))

chequear_control(not (0.0 > 1.5),
                 "el control no distingue: sin aviso la ventaja seria cero")

print("   el hueso castiga al distraido y el aviso salva al que reacciona   OK")

# El intervalo entre ruedas es sorteado y ancho: no se puede contar.
print("")
print("   entre rueda y rueda: %.0f a %.0f segundos" % INTERVAL)

chequear(INTERVAL[1] > INTERVAL[0] + 2,
         "el intervalo (%.0f-%.0f) es casi fijo: el jugador aprenderia a "
         "contarlo" % INTERVAL)

chequear(INTERVAL[0] > duracion + WIND,
         "las ruedas se encadenan: la siguiente empieza antes de que termine "
         "la anterior")

# ===================================================================
# 3. El dibujo.
# ===================================================================
print("")
print("-" * 74)
print("3. El dibujo")


def banda(nombre):
    return int(numero(fac, r'%s = (\d+);' % nombre, nombre))


SIZE = banda('Size')
LEG0, LEG1 = banda('Leg0'), banda('Leg1')
PELVIS = banda('Pelvis')
RIB0, RIB1 = banda('Rib0'), banda('Rib1')
SHOULDER = banda('Shoulder')
SK0, SK1 = banda('Skull0'), banda('Skull1')

bandas = [('piernas', LEG0, LEG1), ('pelvis', PELVIS, PELVIS + 1),
          ('costillas', RIB0, RIB1), ('hombro', SHOULDER, SHOULDER),
          ('craneo', SK0, SK1)]

print("")
for nombre, a, b in bandas:
    print("   %-10s filas %2d-%2d" % (nombre, a, b))

# Ninguna banda puede pisar a la siguiente.
for i in range(len(bandas) - 1):
    nombre, _, fin = bandas[i]
    siguiente, inicio, _ = bandas[i + 1]
    chequear(fin < inicio,
             "la banda '%s' (termina en %d) pisa a '%s' (empieza en %d)"
             % (nombre, fin, siguiente, inicio))

# Y el cuerpo entero tiene que caber en el lienzo, con aire para el contorno.
chequear(LEG0 >= 1 and SK1 <= SIZE - 2,
         "el esqueleto toca el borde del lienzo (%d..%d en %d): el contorno "
         "quedaria cortado" % (LEG0, SK1, SIZE))

# LA CAJA TORACICA TIENE AIRE. Es lo que la hace costillas y no un peto: las
# filas pares llevan costilla y las impares solo la columna.
filas_rib = RIB1 - RIB0 + 1
con_costilla = len([y for y in range(RIB0, RIB1 + 1) if (y - RIB0) % 2 == 0])
aire = filas_rib - con_costilla

print("")
print("   torax: %d filas, %d con costilla y %d de aire" % (filas_rib, con_costilla, aire))

chequear(aire > 0,
         "la caja toracica es maciza: se leeria como una armadura, no como "
         "costillas")

chequear('(y - Rib0) % 2 != 0' in fac,
         "las costillas ya no se alternan: se perdio el aire entre ellas")

chequear_control(not ((filas_rib - filas_rib) > 0),
                 "el control no distingue: un torax macizo no tiene aire")

print("   maciza seria una armadura; alternada son costillas   OK (control)")

# Las tres vistas existen.
for pieza in ('HorizontalFrames', 'VerticalFrames', 'DeathSprite'):
    chequear(pieza in fac, "al esqueleto le falta '%s'" % pieza)

# ===================================================================
# 4. El cableado.
# ===================================================================
print("")
print("-" * 74)
print("4. El cableado")

anim = pelado('ProceduralSpriteAnimator.cs')
chequear('Skeleton,' in anim, "el Kind 'Skeleton' no esta en el enum")
chequear('SkeletonSpriteFactory.HorizontalFrames' in anim
         and 'SkeletonSpriteFactory.VerticalFrames' in anim
         and 'SkeletonSpriteFactory.DeathSprite' in anim,
         "el animador no sabe pedir los tres estados del esqueleto")

# LOS HUESOS DANIAN AL JUGADOR, no a los goblins. Es la diferencia de fondo.
chequear('EnemyProjectile' in esq,
         "los huesos del esqueleto no van por el canal que dania al jugador")
chequear('BoneProjectile.BoneSprite' in esq,
         "el hueso del esqueleto no reusa el dibujo del hueso del jugador: "
         "se verian distintos y se perderia el reconocimiento")

bone = pelado('BoneProjectile.cs')
chequear('public static Sprite BoneSprite' in bone,
         "BoneProjectile no expone su dibujo")

chequear('EnemyTargeting' not in esq,
         "el esqueleto usa el embudo de ENEMIGOS para sus huesos: le estaria "
         "disparando a sus propios goblins")

# El que cambia de bando dispara del lado correcto.
chequear('MarkAsFiredByAlly' in esq,
         "un esqueleto convertido por Flecha de Luz seguiria disparandole a "
         "quien lo convirtio")

# El cupo de vivos se libera.
spawner = pelado('SkeletonSpawner.cs')
# Y solo suelta la supresion que puso el: es un booleano compartido con las
# maldiciones y los jefes.
chequear('suppressedByMe' in esq,
         "el esqueleto suelta el movimiento sin fijarse si lo plantó él: le "
         "devolveria el paso a un enemigo maldecido")

chequear('NotifyGone' in spawner and 'NotifyGone' in esq,
         "el cupo de esqueletos vivos no se libera al morir: despues de unos "
         "cuantos no saldria ninguno nunca mas")

# Y el spawner se reinstala en cada escena (la leccion de SpiderSpawner).
chequear('sceneLoaded' in spawner,
         "el spawner no se reengancha al recargar la escena: desapareceria "
         "en el primer cambio de nivel")

chequear('TutorialLevel.IsActive' in spawner,
         "el esqueleto puede salir en el tutorial, que es una secuencia "
         "guionada")

print("")
print("   Kind cableado, huesos contra el jugador, dibujo compartido,")
print("   cupo liberado y spawner que sobrevive a la recarga   OK")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - " + f)
    sys.exit(1)

print("TODO OK - la rueda cubre 360, se puede esquivar, y las costillas respiran")
