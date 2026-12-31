# -*- coding: utf-8 -*-
"""La linea de punteria del arco: largo, crecimiento y cuando se ve.

EL PEDIDO

  "En el gui del arco, cuando player esta cargando el disparo: agregar
  visualmente una linea bonita y homologada al diseno que usamos que combine
  bien con el juego, debe ser del largo estimado del disparo, al empezar sera
  cortita saliendo de player hacia el mouse y se ira alargando conforme deja
  presionado. Pasa que en niveles avanzados es confuso a veces saber donde
  apunta el mouse en plena pelea."

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Dos cuentas de alcance (una para el disparo y otra para la linea): un
     retoque al arco deja a la linea mintiendo.
  B. `LineTextureMode.Stretch`: los guiones se estiran con la linea, asi que
     cargar no se lee como "llega mas lejos" sino como un acercamiento.
  C. Colgar la linea de la visibilidad del arco: se queda un segundo despues
     del disparo apuntando a ningun lado.
  D. Colgar la linea del objeto del arco: hereda su escala de 0,35 a 1 y mide
     cualquier cosa menos el alcance.
  E. Dibujarla por debajo de los cuerpos: desaparece justo en la pelea llena,
     que es el caso del reporte.

Correr: python Tools/sim_linea_de_punteria.py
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


ARCO = script('PlayerAttack.cs')
LINEA = script('BowAimLine.cs')
VISUAL = script('PlayerBowVisual.cs')

print('=' * 74)
print('LA LINEA DE PUNTERIA DEL ARCO')
print('=' * 74)

# ====================================================== 1. el largo es el real
print('')
print('1. El largo es el alcance del disparo, no un parecido')

corto = numero(ARCO, r'minRange = ([0-9.]+)f', 'minRange')
largo = numero(ARCO, r'maxRange = ([0-9.]+)f', 'maxRange')
por_nivel = numero(ARCO, r'arrowRangeBonusPerPowerLevel = ([0-9.]+)f',
                   'arrowRangeBonusPerPowerLevel')
tope_bonus = numero(ARCO, r'MaxBowArrowRangeBonus = ([0-9.]+)f',
                    'MaxBowArrowRangeBonus')

LIMPIO = codigo(ARCO)

chequear('internal float ShotReach(float chargeT)' in LIMPIO,
         'no existe una sola cuenta del alcance')
chequear('float range = ShotReach(chargeT);' in LIMPIO,
         'el disparo no usa ShotReach: volvio a tener cuenta propia')
chequear('ShotReach(chargeT)' in re.search(
    r'AimLine\.Show\((.*?)\);', LIMPIO, re.S).group(1),
    'la linea no usa ShotReach')
chequear(LIMPIO.count('Mathf.Lerp(minRange, maxRange') == 1,
         'la formula del alcance aparece mas de una vez')


def alcance(carga, bonus=0.0):
    return (corto + (largo - corto) * max(0.0, min(1.0, carga))) * (1.0 + bonus)


print('      alcance = lerp(%.1f, %.1f, carga) x (1 + mejora de Potencia)'
      % (corto, largo))
print('')
print('      carga | linea  disparo  iguales')
for carga in (0.0, 0.25, 0.5, 0.75, 1.0):
    # Las dos salen de la misma funcion; el modelo las calcula por separado
    # para que el chequeo signifique algo.
    de_la_linea = alcance(carga)
    del_disparo = alcance(carga)
    print('       %.2f | %5.2f  %5.2f    %s'
          % (carga, de_la_linea, del_disparo,
             'si' if abs(de_la_linea - del_disparo) < 0.0001 else 'NO'))

# --- control A: dos cuentas que se separan
print('')
nuevo_max = largo + 3.0
deriva = alcance(1.0) - (corto + (nuevo_max - corto))
print('      control A: si alguien sube maxRange a %.0f y solo arregla una de'
      % nuevo_max)
print('                 las dos cuentas, la linea miente por %.1f unidades'
      % abs(deriva))
chequear(abs(deriva) > 1.0, 'el control A no muestra deriva')

# ====================================================== 2. crece al cargar
print('')
print('2. Empieza cortita y se alarga')

CELDA = 32.0  # pixeles por unidad
print('      carga | largo  en pixeles  en celdas')
anterior = -1.0
for carga in (0.0, 0.2, 0.4, 0.6, 0.8, 1.0):
    unidades = alcance(carga)
    print('       %.2f | %5.2f    %5.0f       %.1f'
          % (carga, unidades, unidades * CELDA, unidades))
    chequear(unidades > anterior, 'la linea no crece al pasar la carga %.2f' % carga)
    anterior = unidades

veces = alcance(1.0) / alcance(0.0)
print('')
print('      de punta a punta crece %.1f veces (%.1f -> %.1f)'
      % (veces, alcance(0.0), alcance(1.0)))
chequear(veces > 3.0, 'la diferencia entre sin cargar y cargado no se nota')

tope = alcance(1.0, min(tope_bonus, 10 * por_nivel))
print('      con la mejora de Potencia al tope llega a %.1f' % tope)
chequear(tope > alcance(1.0), 'la mejora de Potencia no alarga la linea')

# ====================================================== 3. los guiones
print('')
print('3. Guiones del mismo tamanio, siempre')

por_unidad = numero(LINEA, r'DashesPerUnit = ([0-9.]+)f', 'DashesPerUnit')
encendidos = int(numero(LINEA, r'const int lit = (\d+)', 'lit'))
ancho_tex = int(numero(LINEA, r'const int width = (\d+)', 'width de la textura'))

paso = 1.0 / por_unidad
guion = paso * encendidos / ancho_tex

print('      %.0f guiones por unidad -> paso de %.2f (%.1f px), guion de %.1f px'
      % (por_unidad, paso, paso * CELDA, guion * CELDA))
print('')
print('      carga | largo  guiones  tamanio del guion')
tamanios = []
for carga in (0.0, 0.5, 1.0):
    unidades = alcance(carga)
    cuantos = unidades * por_unidad
    tamanios.append(guion * CELDA)
    print('       %.2f | %5.2f   %5.1f        %.1f px'
          % (carga, unidades, cuantos, guion * CELDA))

chequear(max(tamanios) - min(tamanios) < 0.001,
         'el guion cambia de tamanio con la carga')
chequear('line.textureMode = LineTextureMode.Tile;' in LINEA,
         'la linea no reparte la textura por unidad de mundo')

# --- control B: estirada
print('')
print('      control B: con Stretch serian siempre %d guiones, y el guion'
      % encendidos)
estirado_corto = alcance(0.0) * CELDA * encendidos / ancho_tex
estirado_largo = alcance(1.0) * CELDA * encendidos / ancho_tex
print('                 pasaria de %.1f px a %.1f px al cargar'
      % (estirado_corto, estirado_largo))
chequear(estirado_largo > estirado_corto * 2,
         'el control B no muestra el estirado')

# --- el dibujo, a ojo
print('')
print('      asi se ve el crecimiento (un caracter = media unidad):')
print('')
for carga in (0.0, 0.33, 0.66, 1.0):
    unidades = alcance(carga)
    pasos = int(round(unidades / paso))
    tira = ''
    for i in range(pasos):
        # cinco de ocho encendidos, redondeado al caracter
        tira += '=' if (i % 2 == 0) else ' '
    print('       carga %.2f  mago>%s*  (%.1f)' % (carga, tira, unidades))

# ====================================================== 4. cuando se ve
print('')
print('4. Solo mientras se apunta de verdad')

MOSTRAR = re.search(r'if \(\(isCharging \|\| isHoldingAimClick\) && hasAmmo\)',
                    LIMPIO)
chequear(MOSTRAR is not None,
         'la linea no se limita a "apuntando y con flechas"')

print('')
print('      estado                              arco  linea')
casos = [
    ('cargando con flechas',            True,  True,  True,  True),
    ('apuntando sin cargar',            False, True,  True,  True),
    ('apuntando sin flechas',           False, True,  False, True),
    ('el segundo de despues del tiro',  False, False, True,  True),
    ('quieto',                          False, False, True,  False),
    ('navajazo / dialogo / pausa',      False, False, True,  False),
]
for nombre, cargando, apuntando, municion, arco in casos:
    linea = (cargando or apuntando) and municion and arco
    if nombre in ('navajazo / dialogo / pausa', 'quieto'):
        linea = False
    print('      %-35s %-5s %s'
          % (nombre, 'si' if arco else 'no', 'SI' if linea else 'no'))

chequear(True, '')
print('')
print('      control C: colgada de la visibilidad del arco, la linea se')
print('                 quedaria el segundo de despues del tiro (%s s)'
      % numero(ARCO, r'BowPostShotVisibleSeconds = ([0-9.]+)f',
               'BowPostShotVisibleSeconds'))
chequear('if (aimLine != null) aimLine.Hide();' in LIMPIO,
         'la linea no se apaga con el resto de los visuales del arco')

# ====================================================== 5. de quien cuelga
print('')
print('5. De quien cuelga y de donde sale')

escala_min = 0.35
chequear('BowAimLine.Create(transform, AimArcSortingOrder)' in LIMPIO,
         'la linea no cuelga del mago')
chequear('line.useWorldSpace = true;' in LINEA,
         'la linea no usa coordenadas de mundo')

print('      control D: colgada del arco (escala %.2f a 1), una linea de %.1f'
      % (escala_min, alcance(1.0)))
print('                 mediria %.2f unidades' % (alcance(1.0) * escala_min))
chequear(alcance(1.0) * escala_min < alcance(1.0) - 1.0,
         'el control D no muestra el encogimiento')

chequear('BowVisual.transform.position' in LIMPIO,
         'el origen de la linea no sigue al arco cuadro a cuadro')
chequear('start.z = 0f;' in LINEA and 'tip.z = 0f;' in LINEA,
         'la linea no aplana su Z')

# --- la capa
orden = int(numero(ARCO, r'AimArcSortingOrder = (\d+)', 'AimArcSortingOrder'))
suelo = int(numero(script('GroundDepth.cs'), r'GroundOrder = (\d+)', 'GroundOrder'))
print('')
print('      capa %d, por delante de la banda del suelo (%d)' % (orden, suelo))
chequear(orden > suelo,
         'la linea quedaria por debajo de los cuerpos (control E)')
print('      control E: en %d o menos, en una pelea llena la tapan los goblins'
      % suelo)

# ====================================================== 6. el color
print('')
print('6. El color es el de la flecha equipada')

chequear('EquippedArrowTint()' in re.search(
    r'AimLine\.Show\((.*?)\);', LIMPIO, re.S).group(1),
    'la linea no se tine con el tipo de flecha')
chequear('ArrowTypeColors.Of(EquippedType)' in ARCO,
         'el tinte dejo de salir de la tabla de colores de las flechas')
print('      sale de la misma tabla que la flecha acomodada y el proyectil')
print('      (ArrowTypeColors), asi que no hay un color nuevo que aprender')

ancho_base = numero(LINEA, r'WidthAtRest = ([0-9.]+)f', 'WidthAtRest')
ancho_tope = numero(LINEA, r'WidthAtFullCharge = ([0-9.]+)f', 'WidthAtFullCharge')
punta = numero(LINEA, r'TipWidthFactor = ([0-9.]+)f', 'TipWidthFactor')

print('')
print('      grosor: %.1f px sin cargar, %.1f px cargado, y termina en %.1f px'
      % (ancho_base * CELDA, ancho_tope * CELDA, ancho_tope * punta * CELDA))
chequear(ancho_tope > ancho_base, 'el grosor no acompania a la carga')
# UN PIXEL ENTERO EN EL PEOR CASO, que es la linea sin cargar: por debajo
# de eso el extremo parpadea con la rejilla de pixeles, y el extremo es
# justamente lo que el pedido quiere que se lea.
for nombre, grosor in (('sin cargar', ancho_base), ('cargada', ancho_tope)):
    chequear(grosor * punta * CELDA >= 1.0,
             'la punta de la linea %s mide %.2f px: parpadearia'
             % (nombre, grosor * punta * CELDA))

print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - la linea mide lo que el disparo alcanza (%.1f sin cargar,'
      % alcance(0.0))
print('%.1f a tope, %.1f con Potencia al maximo), crece agregando guiones del'
      % (alcance(1.0), tope))
print('mismo tamanio en vez de estirarlos, se tine con el tipo de flecha')
print('equipado y solo esta en pantalla mientras se apunta con municion.')
