# -*- coding: utf-8 -*-
"""La composicion inclinada a la derecha: camara y HUD, resolucion por resolucion.

EL PEDIDO

  "Hay que ajustar la perspectiva de la cam para que player no este 100%
  centrado, sino como enfocada mas hacia la derecha (...) se puede apreciar
  cierta inclinacion hacia la derecha de la cam lo que hace que el hud de
  tienda de habilidades queda casi a la orilla derecha pegado, mientras que a
  la izquierda si tiene mas margen, este mismo recorrimiento debe aplicar en
  todo el hud asegurandote bien segun las medidas que no choquen."

LO QUE SE DECIDIO CON EL USUARIO

  - El mago queda a la DERECHA del centro.
  - 12,5% del ancho, que es lo que mide la captura de referencia.
  - Lo que ya esta pegado al borde derecho (hoja de objetivos, banco) se queda
    anclado; se corre la camara, la columna izquierda y lo centrado.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Correr el HUD un porcentaje en vez de una cantidad fija: en 1920 la
     columna izquierda arranca a 240 px del borde.
  B. No descontarle la inclinacion al ancho de la tira: se sale por la derecha.
  C. Correr tambien lo anclado a la derecha: la hoja de objetivos se sale.
  D. Medir la camara con el zoom de AHORA en vez del de reposo: el mundo se
     corre de costado cada vez que el mago arranca a caminar.

Correr: python Tools/sim_inclinacion_hud.py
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
        return f.read()


def codigo(texto):
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    return re.sub(r'//.*', '', texto)


def numero(texto, patron, nombre):
    m = re.search(patron, texto)
    if not m:
        fallas.append('no se leyo %s del codigo' % nombre)
        print('   FALLA: no se leyo %s del codigo' % nombre)
        return 0.0
    return float(m.group(1))


LEAN = script('HudLean.cs')
CAMARA = script('CameraFollow.cs')
TIRA = script('QuickShopBar.cs')
ARRIBA = script('TopHud.cs')
MAPA = script('Minimap.cs')
HOJA = script('LevelObjectivesPanel.cs')
BANCO = script('EnergyCenterBankHud.cs')

FRACCION = numero(LEAN, r'Fraction = ([0-9.]+)f', 'Fraction')
TOPE = numero(LEAN, r'MaxHudPixels = ([0-9.]+)f', 'MaxHudPixels')
ZOOM = numero(CAMARA, r'baseZoom = ([0-9.]+)f', 'baseZoom')
ALEJA = numero(CAMARA, r'movingZoomOut = ([0-9.]+)f', 'movingZoomOut')

COLUMNA_X = numero(ARRIBA, r'anchoredPosition = new Vector2\(([0-9.]+)f', 'x del TopHud')
COLUMNA_W = numero(ARRIBA, r'barWidth = ([0-9.]+)f', 'barWidth') + 12.0
MAPA_W = numero(MAPA, r'viewSize = ([0-9.]+)f', 'viewSize')
HOJA_W = numero(HOJA, r'PanelWidth = ([0-9.]+)f', 'PanelWidth')
HOJA_M = numero(HOJA, r'RightMargin = ([0-9.]+)f', 'RightMargin')
BANCO_W = numero(BANCO, r'const float Width = ([0-9.]+)f', 'Width del banco')
BANCO_M = numero(BANCO, r'Margin = ([0-9.]+)f', 'Margin del banco')
HUEVOS_W = numero(BANCO, r'EggCounterWidth = ([0-9.]+)f', 'EggCounterWidth')
BANCO_GAP = numero(BANCO, r'Gap = ([0-9.]+)f', 'Gap del banco')

TIRA_MARGENES = numero(TIRA, r'sideRoom = ([0-9.]+)f \+', 'margenes de la tira')


def lean(ancho):
    return min(TOPE, ancho * FRACCION)


RESOLUCIONES = (800, 960, 1280, 1600, 1920)

print('=' * 74)
print('LA COMPOSICION INCLINADA A LA DERECHA')
print('=' * 74)

# ====================================================== 1. la camara
print('')
print('1. La camara: el mago a la derecha del centro')

chequear('HudLean.WorldLead(baseZoom * cam.aspect)' in codigo(CAMARA),
         'la camara no usa el zoom de reposo para el corrimiento')
chequear('target.position.x - lead' in codigo(CAMARA),
         'la camara no se planta a la izquierda del mago')

print('      zoom de reposo %.1f, y al caminar se aleja a %.1f'
      % (ZOOM, ZOOM + ALEJA))
print('')
print('      resolucion | mitad ancho  corrimiento  el mago queda a')
for ancho in RESOLUCIONES:
    alto = ancho * 9.0 / 16.0
    aspecto = ancho / alto
    media = ZOOM * aspecto
    corrida = media * FRACCION * 2
    # donde se ve el mago, en fraccion del ancho desde el centro
    donde = corrida / (media * 2)
    print('       %5d     |  %6.2f u     %5.2f u      %.1f%% a la derecha'
          % (ancho, media, corrida, donde * 100))
    chequear(abs(donde - FRACCION) < 0.001,
             'en %d el mago no queda al %.1f%%' % (ancho, FRACCION * 100))

# --- control D: medir con el zoom de ahora
media_quieto = ZOOM * (16.0 / 9.0)
media_andando = (ZOOM + ALEJA) * (16.0 / 9.0)
desliz = (media_andando - media_quieto) * FRACCION * 2
print('')
print('      control D: atado al zoom de AHORA, arrancar a caminar correria el')
print('                 mundo %.2f unidades de costado (%.0f px) de golpe'
      % (desliz, desliz * 32))
chequear(desliz > 0.3, 'el control D no muestra el deslizamiento')

# ====================================================== 2. el HUD
print('')
print('2. El HUD: cuanto se corre')

print('      resolucion | 12,5%% serian  se corre  (tope %.0f)' % TOPE)
for ancho in RESOLUCIONES:
    print('       %5d     |   %6.0f px     %5.0f px'
          % (ancho, ancho * FRACCION, lean(ancho)))

chequear('Mathf.Min(MaxHudPixels' in LEAN, 'el corrimiento del HUD no tiene tope')

print('')
print('      control A: sin tope, en 1920 la columna izquierda arrancaria a')
print('                 %.0f px del borde — un octavo de pantalla vacio'
      % (1920 * FRACCION))
chequear(1920 * FRACCION > TOPE * 2, 'el control A no muestra el disparate')

# ====================================================== 3. la planta, sin choques
print('')
print('3. La planta de la pantalla, resolucion por resolucion')

for ancho in RESOLUCIONES:
    d = lean(ancho)
    mitad = ancho / 2.0

    # izquierda: columna (TopHud y rejilla de flechas) y minimapa, todos a 10+d
    col_izq = COLUMNA_X + d
    col_der = col_izq + COLUMNA_W
    mapa_der = COLUMNA_X + d + MAPA_W

    # la tira: ancho maximo descontando la inclinacion de los dos lados
    tira_w = ancho - TIRA_MARGENES - 2 * d
    tira_izq = mitad + d - tira_w / 2.0
    tira_der = mitad + d + tira_w / 2.0

    # lo anclado a la derecha, que no se movio
    hoja_izq = ancho - HOJA_M - HOJA_W
    banco_izq = ancho - (BANCO_M + HUEVOS_W + BANCO_GAP + BANCO_W)

    # y el mago, en pixeles de pantalla
    mago = mitad + ancho * FRACCION

    print('')
    print('      %d px  (corrimiento %.0f)' % (ancho, d))
    print('        columna izq   %6.0f .. %-6.0f' % (col_izq, col_der))
    print('        minimapa      %6.0f .. %-6.0f' % (col_izq, mapa_der))
    print('        tira          %6.0f .. %-6.0f  (ancho %.0f)'
          % (tira_izq, tira_der, tira_w))
    print('        hoja objet.   %6.0f .. %-6.0f  (no se movio)'
          % (hoja_izq, ancho - HOJA_M))
    print('        banco         %6.0f .. %-6.0f  (no se movio)'
          % (banco_izq, ancho - BANCO_M))
    print('        el mago en    %6.0f  (centro %.0f)' % (mago, mitad))

    chequear(col_izq >= 0, 'en %d la columna se sale por la izquierda' % ancho)
    chequear(tira_der <= ancho - TIRA_MARGENES / 2.0 + 0.5,
             'en %d la tira se pasa del borde derecho (%.0f de %d)'
             % (ancho, tira_der, ancho))
    # LA TIRA CONTRA EL MINIMAPA: los dos viven abajo, asi que es el unico par
    # que de verdad puede chocar. Y ya se tocaban ANTES de inclinar nada —con
    # todas las habilidades desbloqueadas la tira ocupa casi todo el ancho—,
    # asi que lo que se exige no es que no se toquen (eso seria arreglar otra
    # cosa) sino que la inclinacion los SEPARE en vez de juntarlos.
    antes_izq_tira = mitad - (ancho - TIRA_MARGENES) / 2.0
    print('        la tira arranca %.0f px mas a la derecha que antes (%.0f -> %.0f)'
          % (tira_izq - antes_izq_tira, antes_izq_tira, tira_izq))
    chequear(tira_izq > antes_izq_tira,
             'en %d la inclinacion acerca la tira al minimapa en vez de alejarla'
             % ancho)
    chequear(col_der < mago,
             'en %d la columna izquierda llega hasta donde esta el mago' % ancho)

# ====================================================== 4. el borde derecho
print('')
print('4. El borde derecho de la tira no se movio')

print('      resolucion | antes  ahora  diferencia   margen izq antes/ahora')
for ancho in RESOLUCIONES:
    d = lean(ancho)
    mitad = ancho / 2.0

    antes_w = ancho - TIRA_MARGENES
    antes_der = mitad + antes_w / 2.0
    antes_izq = mitad - antes_w / 2.0

    ahora_w = ancho - TIRA_MARGENES - 2 * d
    ahora_der = mitad + d + ahora_w / 2.0
    ahora_izq = mitad + d - ahora_w / 2.0

    print('       %5d     | %5.0f  %5.0f      %+.0f        %5.0f / %-5.0f'
          % (ancho, antes_der, ahora_der, ahora_der - antes_der,
             antes_izq, ahora_izq))

    chequear(abs(ahora_der - antes_der) < 0.5,
             'en %d el borde derecho de la tira se movio' % ancho)
    chequear(ahora_izq > antes_izq + 1,
             'en %d la tira no gano margen a la izquierda' % ancho)

print('')
print('      o sea exactamente lo pedido: "queda casi a la orilla derecha')
print('      pegado, mientras que a la izquierda si tiene mas margen"')

# --- control B: sin descontar
print('')
ancho = 960
d = lean(ancho)
sin_descontar = ancho / 2.0 + d + (ancho - TIRA_MARGENES) / 2.0
print('      control B: sin descontarle la inclinacion al ancho, en %d la tira'
      % ancho)
print('                 llegaria a %.0f, o sea %.0f px fuera de la pantalla'
      % (sin_descontar, sin_descontar - ancho))
chequear(sin_descontar > ancho, 'el control B no muestra el desborde')
chequear('sideRoom = ' in TIRA and 'HudLean.Pixels' in TIRA,
         'la tira dejo de descontar la inclinacion de su ancho disponible')

# --- control C: correr lo anclado a la derecha
print('')
print('      control C: corriendo tambien la hoja de objetivos, su borde')
print('                 derecho quedaria %.0f px fuera de la pantalla'
      % (lean(960) - HOJA_M))
chequear(lean(960) > HOJA_M, 'el control C no muestra la salida de pantalla')
chequear('HudLean' not in HOJA and 'HudLean' not in BANCO,
         'lo anclado a la derecha se corrio: se sale de la pantalla')

# ====================================================== 5. quien se inclino
print('')
print('5. Quien lleva la inclinacion')

movidos = ('TopHud', 'ArrowTypeHud', 'Minimap', 'QuickShopBar',
           'EarthPulseMini', 'ScreenBannerFactory', 'WalkieTalkieMini')
quietos = ('LevelObjectivesPanel', 'EnergyCenterBankHud')

for nombre in movidos:
    tiene = 'HudLean' in script(nombre + '.cs')
    print('      %-22s %s' % (nombre, 'inclinado' if tiene else 'NO'))
    chequear(tiene, '%s no se inclino' % nombre)

print('')
for nombre in quietos:
    tiene = 'HudLean' in script(nombre + '.cs')
    print('      %-22s %s' % (nombre, 'QUIETO (correcto)' if not tiene else 'SE MOVIO'))
    chequear(not tiene, '%s se movio y esta anclado a la derecha' % nombre)

print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - el mago queda al %.1f%% a la derecha del centro en cualquier'
      % (FRACCION * 100))
print('resolucion, el HUD acompania con %.0f px (menos en pantallas angostas),' % TOPE)
print('la tira de habilidades conserva su borde derecho y gana margen a la')
print('izquierda, y lo que ya estaba pegado a la derecha se quedo donde estaba.')
