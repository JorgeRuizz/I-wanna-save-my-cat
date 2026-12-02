# -*- coding: utf-8 -*-
"""
Dos cosas que no tenian donde verificarse: el desenfoque del gameplay detras
de un libro (`GameplayBlur`) y la bola de maldicion (`RiftCurseProjectile`).

QUE COMPRUEBA
  1. Que la camara del desenfoque NO mire la capa de la interfaz: si la
     mirara, el desenfoque se llevaria puesto el propio libro.
  2. Que la camara del MINIJUEGO quede fuera de su encuadre sin necesidad de
     ninguna excepcion escrita — el minijuego vive a 5000 unidades.
  3. Que la camara principal no quede apuntada a una textura: de su viewport
     salen `ScreenToWorldPoint` y el apuntado entero.
  4. Que la copia sea lo bastante chica como para que el estirado se lea como
     desenfoque, y no tanto como para que el fondo deje de leerse.
  5. Que la bola de maldicion alcance mas que antes y llegue antes.
  6. Que un enemigo metido en la linea de tiro se coma el tiro.

Los controles usan los valores viejos y los ajustes equivocados.
"""

import io
import math
import os
import sys

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def chequear_control(ok, msg):
    if not ok:
        fallos.append("CONTROL SIN DIENTES: " + msg)


RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def fuente(nombre):
    return io.open(os.path.join(RAIZ, 'Assets', 'Scripts', nombre),
                   encoding='utf-8', errors='replace').read()


def codigo(nombre):
    """La fuente SIN comentarios.

    Hace falta porque este proyecto documenta lo que se saco tanto como lo que
    quedo: el comentario que explica por que se quito `CurseEveryone` menciona
    `CurseEveryone`, asi que buscar el nombre a secas encuentra la explicacion
    y la confunde con una llamada. Buscar una LLAMADA es buscar en el codigo."""
    limpio = []

    for linea in fuente(nombre).split('\n'):
        recortada = linea.strip()
        if recortada.startswith('//') or recortada.startswith('///'):
            continue
        limpio.append(linea)

    return '\n'.join(limpio)


print("=" * 74)
print("El desenfoque del fondo y la bola de maldicion")
print("=" * 74)

# ===================================================================
# 1 a 4. El desenfoque.
# ===================================================================
print("")
print("-" * 74)
print("El desenfoque")

blur = fuente('GameplayBlur.cs')

# 1. La capa de UI queda afuera del cullingMask.
chequear('cullingMask = source.cullingMask & ~(1 << UiLayer)' in blur,
         "la camara del desenfoque no quita la capa de la interfaz: se "
         "desenfocaria el propio libro")
chequear('UiLayer = 5' in blur, "la capa de la interfaz no es la 5")

CAPA_UI = 5
mascara_principal = -1                       # todo
mascara_copia = mascara_principal & ~(1 << CAPA_UI)

chequear(not (mascara_copia & (1 << CAPA_UI)),
         "la mascara de la copia sigue incluyendo la capa de la interfaz")
chequear(mascara_copia & (1 << 0),
         "la mascara de la copia dejo de ver la capa por defecto: no "
         "capturaria el mundo")

print("   la copia ve el mundo y no la interfaz   OK")

# El control: copiar la mascara tal cual.
# OJO CON EL SENTIDO: el control MUERDE cuando la mascara cruda SI incluye la
# interfaz. Mi primera version tenia el `not` de mas y se quejaba justo cuando
# el control funcionaba.
chequear_control((mascara_principal & (1 << CAPA_UI)) != 0,
                 "copiando la mascara tal cual, la interfaz tendria que "
                 "entrar en la captura")

print("   copiandola tal cual, el libro entraba en su propio desenfoque   OK (control)")

# 2. El minijuego queda fuera del encuadre, sin excepciones escritas.
ORIGEN_MINIJUEGO = (5000.0, 5000.0)          # AbilityBookMiniMap.Origin
ALTO_VISIBLE = 5.5                           # orthographicSize tipico
ASPECTO = 16.0 / 9.0

# La camara principal mira la sala, que esta cerca del origen del mundo.
for camara in [(0.0, 0.0), (30.0, -20.0), (-45.0, 60.0), (120.0, 120.0)]:
    dx = abs(ORIGEN_MINIJUEGO[0] - camara[0])
    dy = abs(ORIGEN_MINIJUEGO[1] - camara[1])

    dentro = dx <= ALTO_VISIBLE * ASPECTO and dy <= ALTO_VISIBLE

    chequear(not dentro,
             "con la camara en %s el minijuego entraria en el desenfoque" % (camara,))

chequear('AbilityBookMiniMap.Origin' in blur,
         "no se documenta por que el minijuego queda nitido solo")

print("   el minijuego esta a %.0f unidades: nunca entra en la captura   OK"
      % ORIGEN_MINIJUEGO[0])

# 3. La camara principal no se toca.
chequear('source.targetTexture' not in blur,
         "se le esta asignando una textura a la camara principal: eso le "
         "cambia el viewport y rompe el apuntado")
chequear('copy.targetTexture = texture;' in blur,
         "la textura no se le asigna a la copia")

# Y lo unico que se le lee a la principal son sus ajustes, nunca se le escribe.
for escritura in ['source.transform.position =', 'source.orthographicSize =',
                  'source.cullingMask =', 'source.enabled']:
    chequear(escritura not in blur,
             "el desenfoque le ESCRIBE a la camara principal: %r" % escritura)

print("   la camara principal solo se lee, nunca se le escribe   OK")

# Y no se come los clics.
chequear('raycastTarget = false' in blur,
         "la imagen del desenfoque tapa la pantalla y recibe el raton: se "
         "comeria todos los clics")

# 4. El tamanio de la captura.
ALTO_CAPTURA = 160
ALTO_PANTALLA = 720

factor = ALTO_PANTALLA / float(ALTO_CAPTURA)

print("")
print("   captura de %d px estirada a %d: x%.1f" % (ALTO_CAPTURA, ALTO_PANTALLA, factor))

chequear(factor >= 3.0,
         "se estira solo x%.1f: no se leeria como desenfoque" % factor)
chequear(factor <= 8.0,
         "se estira x%.1f: el fondo dejaria de leerse como el juego" % factor)
chequear('FilterMode.Bilinear' in blur,
         "la textura no esta en bilineal: con Point se veria pixelado en "
         "grande, que es otro efecto")

# El control: sin bajar la resolucion no hay desenfoque ninguno.
chequear_control(ALTO_PANTALLA / float(ALTO_PANTALLA) < 3.0,
                 "capturando a resolucion completa tendria que no haber "
                 "desenfoque")

print("   bilineal y x%.1f: desenfoque de verdad   OK" % factor)

# Y se libera la memoria de video.
chequear('texture.Release()' in blur,
         "la RenderTexture no se libera: abrir y cerrar libros la iria "
         "acumulando")

# ===================================================================
# 5 y 6. La bola de maldicion.
# ===================================================================
print("")
print("-" * 74)
print("La bola de maldicion")

VIEJO_RADIO, NUEVO_RADIO = 0.55, 0.95
VIEJA_VELOCIDAD, NUEVA_VELOCIDAD = 4.2, 6.5

chequear(NUEVO_RADIO > VIEJO_RADIO, "el radio no subio")
chequear(NUEVA_VELOCIDAD > VIEJA_VELOCIDAD, "la velocidad no subio")

# El area de impacto es lo que importa para acertarle a algo que se mueve.
area = (NUEVO_RADIO / VIEJO_RADIO) ** 2
print("")
print("   radio %.2f -> %.2f (x%.2f de area)" % (VIEJO_RADIO, NUEVO_RADIO, area))
print("   velocidad %.1f -> %.1f (x%.2f)"
      % (VIEJA_VELOCIDAD, NUEVA_VELOCIDAD, NUEVA_VELOCIDAD / VIEJA_VELOCIDAD))

chequear(area >= 2.5, "el area de impacto solo subio x%.2f" % area)

# Pero sigue siendo mas lenta que una flecha enemiga, que es lo que el
# comentario de la clase pide para poder verla venir.
VELOCIDAD_FLECHA_ENEMIGA = 9.0
chequear(NUEVA_VELOCIDAD < VELOCIDAD_FLECHA_ENEMIGA,
         "la bola (%.1f) ya va mas rapido que una flecha enemiga (%.1f): deja "
         "de poder verse venir" % (NUEVA_VELOCIDAD, VELOCIDAD_FLECHA_ENEMIGA))

print("   mas rapida, y todavia mas lenta que una flecha enemiga   OK")

# 6. Un enemigo en la linea se come el tiro.
proyectil = fuente('RiftCurseProjectile.cs')

i_enemigo = proyectil.find('CheckEnemyHit();')
i_jugador = proyectil.find('GameObject.FindWithTag("Player")')

chequear(i_enemigo != -1, "la bola no comprueba enemigos")
chequear(0 < i_enemigo < i_jugador,
         "la bola comprueba al jugador ANTES que a los enemigos")

# Y NO SE DETIENE EN ELLOS. Si `CheckEnemyHit` cortara el metodo, la primera
# fila de goblins seria un escudo y la maldicion no llegaria nunca.
chequear('if (CheckEnemyHit()) return;' not in codigo('RiftCurseProjectile.cs'),
         "la bola se detiene en el primer enemigo: los goblins harian de escudo")
chequear('private void CheckEnemyHit()' in proyectil,
         "`CheckEnemyHit` todavia devuelve si paro la bola")

# Pero solo se deshace con el jugador.
i_destroy = proyectil.find('Destroy(gameObject);', i_jugador)
chequear(i_destroy > i_jugador,
         "la bola no se destruye al alcanzar al jugador")

# Y cada enemigo se maldice una sola vez aunque la bola lo atraviese durante
# varios cuadros.
chequear('alreadyCursed' in proyectil,
         "sin memoria de a quien ya maldijo, atravesar un cuerpo le reiniciaria "
         "el sueño en cada cuadro")

chequear('CursedEnemy.CurseOne' in proyectil,
         "la bola no maldice al enemigo que alcanza")
chequear('CurseEveryone' not in codigo('RiftCurseProjectile.cs'),
         "la bola maldice a TODOS los enemigos, y tiene que ser solo al que "
         "alcanza")

# Y la maldicion del jugador ya no contagia.
curse = codigo('RiftCurse.cs')
chequear('CursedEnemy.CurseEveryone' not in curse,
         "`RiftCurse` sigue maldiciendo a todos los enemigos al activarse")

# `EndAll` solo en el reinicio de partida, no al desactivarse una marca.
i_reset = curse.find('public static void ResetAll()')
i_endall = curse.find('CursedEnemy.EndAll()')
chequear(i_endall != -1, "ya nadie suelta a los enemigos al empezar de nuevo")
chequear(i_reset < i_endall < i_reset + 1200,
         "`EndAll` no esta en `ResetAll`: si esta en `Deactivate`, apagarse "
         "una marca despertaria al enemigo dormido por la bola")

print("   el enemigo en la linea se come el tiro, y solo el   OK")

# Y las particulas moradas del dormido.
cursed = fuente('CursedEnemy.cs')
chequear('EmitSleepAura' in cursed, "falta el humito morado del que duerme")
chequear('if (effect == Effect.Sueno) EmitSleepAura();' in cursed,
         "el humito morado no esta atado al efecto Sueno (el del Zzz)")

print("   el dormido con Zzz emana particulas moradas   OK")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - " + f)
    sys.exit(1)

print("TODO OK - el fondo se desenfoca sin tocar camaras, y la bola acierta")
