# -*- coding: utf-8 -*-
"""Caer a un hueco se ve caer, no desaparecer.

EL REPORTE

  "Ahora player desaparece instantaneamente cuando cae a hueco, cuando solo su
  sombra deberia tener dicho comportamiento. Player deberia animarse poco a
  poco siendo mas chico mientras va girando hasta tener tamanio de 0px
  simulando que ya cayo hasta el fondo del hueco y triggereando entonces si la
  muerte y el respawn. O en el caso de enemigos o enemigos aliados convertidos
  que caigan triggereando de forma sincronizada el momento de impacto con el
  -3hp que les hace de danio por caer."

LA CAUSA

  La ESCENA tiene `fallDuration` en 0.28 — el valor del script es 1.1. Y como
  el achique y el desvanecido corren sobre `frac` al cuadrado, con 0.28 s el
  cuerpo se queda casi entero los primeros dos tercios y se va en el ultimo
  suspiro: parpadea.

QUE SE MIDE

  1. Cuanto se ve del achique con 0.28 contra el piso nuevo, cuadro a cuadro.
  2. Que el cuerpo termine en 0, no en un 5% colgado en el aire.
  3. Que la muerte se dispare AL FINAL de la animacion y no antes.
  4. Que el piso viva en el codigo y no en la escena.
  5. Que al enemigo el -3 le llegue sincronizado con el impacto del fondo.

EL CONTROL, QUE TIENE QUE FALLAR

  La duracion de la escena. Si con 0.28 el cuerpo tambien se viera bajar, el
  piso no haria falta.

Correr: python Tools/sim_caida_al_hueco.py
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


HUECO = script('HoleFallHazard.cs')
ENEMIGO = script('EnemyHoleFall.cs')
ESCENA = leer(os.path.join('Assets', 'Scenes', 'SampleScene.unity'))

PISO = num(HUECO, r'MinimumFallSeconds = ([0-9.]+)f', 'MinimumFallSeconds')
DEL_SCRIPT = num(HUECO, r'fallDuration = ([0-9.]+)f', 'fallDuration')
MIN_ESCALA = num(HUECO, r'minScaleFraction = ([0-9.]+)f', 'minScaleFraction')
DE_LA_ESCENA = num(ESCENA, r'fallDuration: ([0-9.]+)', 'fallDuration en la escena')

ENEMIGO_CAIDA = num(ENEMIGO, r'FallDuration = ([0-9.]+)f', 'FallDuration enemigo')
ENEMIGO_DANIO = num(ENEMIGO, r'FallDamage = ([0-9]+)', 'FallDamage')

PASO = 1.0 / 60.0

print('=' * 74)
print('LA CAIDA AL HUECO')
print('=' * 74)
print('')
print('   la escena pide %.2f s, el script %.2f, y el piso nuevo es %.2f'
      % (DE_LA_ESCENA, DEL_SCRIPT, PISO))


# ====================================================== 1. cuanto se ve
def efectiva(de_la_escena, con_piso):
    return max(PISO, de_la_escena) if con_piso else de_la_escena


def cuadros_visibles(duracion, desde, hasta):
    """Cuantos cuadros pasa el cuerpo con su escala entre dos fracciones.

    Es lo que el ojo puede leer: un achique que pasa del 100% al 10% en dos
    cuadros no es una animacion, es un corte."""
    cuadros = 0
    t = 0.0

    while t < duracion:
        frac = min(1.0, t / duracion)
        escala = 1.0 - (1.0 - MIN_ESCALA) * (frac * frac)   # Lerp con frac^2
        if hasta <= escala <= desde:
            cuadros += 1
        t += PASO

    return cuadros


print('')
print('1. Cuanto se ve del achique')
print('')
print('      duracion   cuadros entre el 90% y el 10% del tamanio')

antes = cuadros_visibles(DE_LA_ESCENA, 0.9, 0.1)
ahora = cuadros_visibles(efectiva(DE_LA_ESCENA, True), 0.9, 0.1)

print('      %.2f s     %d   <- la de la escena (control)' % (DE_LA_ESCENA, antes))
print('      %.2f s     %d' % (efectiva(DE_LA_ESCENA, True), ahora))

chequear(ahora > antes * 2,
         'con el piso no se ve mas que antes: %d cuadros contra %d'
         % (ahora, antes))
chequear(antes < 15,
         'CONTROL: con los %.2f s de la escena el achique ya se veia (%d '
         'cuadros), asi que el piso no hacia falta' % (DE_LA_ESCENA, antes))
chequear(ahora >= 30,
         'medio segundo de achique es lo minimo para que se lea, y hay %d '
         'cuadros' % ahora)
print('')
print('      %d cuadros son %.2f s de cuerpo encogiendose a la vista   OK'
      % (ahora, ahora * PASO))


# ====================================================== 2. a 4.
print('')
print('2. Termina en cero, no colgado')

chequear(MIN_ESCALA == 0.0,
         'el cuerpo termina en el %.0f%% del tamanio en vez de en cero'
         % (MIN_ESCALA * 100))
print('      `minScaleFraction` = %.0f: el ultimo cuadro es tamanio 0   OK'
      % MIN_ESCALA)

print('')
print('3. La muerte se dispara AL FINAL')

final = HUECO[HUECO.index('if (fallTimer >= activeFallDuration)'):]
final = final[:final.index('\n        }') + 10]
chequear('HoleFall.SpawnImpact' in final,
         'el impacto del fondo no sale al terminar la caida')
chequear('health.Kill' in HUECO,
         'la muerte no pasa por `Health.Kill`')
chequear(HUECO.index('if (fallTimer >= activeFallDuration)')
         < HUECO.index('health.Kill(SourceName, true)'),
         'la muerte se dispara antes de que la animacion termine')
print('      el impacto y la muerte salen cuando el cuerpo ya llego al fondo'
      '   OK')

print('')
print('4. El piso vive en el codigo')

chequear('Mathf.Max(MinimumFallSeconds, fallDuration)' in HUECO,
         'la duracion sigue saliendo cruda del Inspector, asi que un 0.28 en '
         'la escena vuelve a romperlo')
chequear(DEL_SCRIPT > PISO,
         'el valor del script quedo por debajo del piso: el Inspector ya no '
         'puede hacerla mas larga, que es lo unico que deberia poder hacer')
print('      el Inspector puede alargarla (%.2f), no acortarla por debajo de '
      '%.2f   OK' % (DEL_SCRIPT, PISO))


# ====================================================== 5. el enemigo
print('')
print('5. Al enemigo el -%d le llega con el impacto' % ENEMIGO_DANIO)

caida = ENEMIGO[ENEMIGO.index('private IEnumerator FallAndClimbBack'):]
caida = caida[:caida.index('private IEnumerator Sink')]

chequear(caida.index('yield return Sink(impact') < caida.index('HoleFall.SpawnImpact'),
         'el impacto del fondo sale antes de que termine el hundimiento')
chequear(caida.index('HoleFall.SpawnImpact') < caida.index('health.TakeDamage'),
         'el -%d llega antes que el impacto: el numero saldria flotando '
         'mientras el cuerpo todavia baja' % ENEMIGO_DANIO)
print('      hunde %.2f s, revienta en el fondo, y ahi cobra   OK' % ENEMIGO_CAIDA)

# Y el aliado convertido cae por el mismo camino.
chequear('IsConvertedAlly' in ENEMIGO or 'isConvertedAlly' in ENEMIGO
         or 'ai != null' in caida,
         'el aliado convertido no pasa por este mismo camino')
print('      y el aliado convertido usa el mismo hundimiento   OK')


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - el cuerpo se achica girando durante %.2f s hasta tamanio 0 y'
      % efectiva(DE_LA_ESCENA, True))
print('recien ahi se muere; al enemigo el -%d le llega junto con el impacto'
      % ENEMIGO_DANIO)
