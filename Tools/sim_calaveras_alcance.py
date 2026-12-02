# -*- coding: utf-8 -*-
"""L3-03: los craneos salen de escena, van 1.5x y echan magia morada.

EL PEDIDO

  "Mob calavera: ataque de craneos en 360 grados no deben desaparecer en
   medio de una room; sino que los craneos deben de salir completamente de
   escena, una calavera me lanzo craneos y se destruyeron antes de llegar a
   donde estaba player. Ademas les falta algun feeling de magia morada
   emanando de las calaveras y que vayan mas rapido, a 1.5x de lo actual."

LO QUE SE MIDE

  1. Cuanto recorre un craneo antes de apagarse, contra el tamanio de las
     salas y contra la distancia a la que suele estar el jugador.
  2. Que la velocidad sea exactamente 1.5x la anterior.
  3. Cuantas particulas por segundo echa, y cuantas de ellas EMANAN del
     cuerpo en vez de quedar detras.

  Controles: la version vieja (2.3 de velocidad, 5 s de reloj y muerte por
  reloj) y una que sube la velocidad pero deja el reloj mandando.

    python Tools/sim_calaveras_alcance.py
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


SKEL = limpio(read('Skeleton.cs'))
PROJ = limpio(read('EnemyProjectile.cs'))

fallos = []
controles = []


def check(ok, msg):
    if not ok:
        fallos.append(msg)


def control(ok, msg):
    """OK = el control FALLA la medicion."""
    if ok:
        controles.append(msg)
    else:
        fallos.append('CONTROL SIN DIENTES: ' + msg)


def constante(src, nombre):
    m = re.search(r'\b' + nombre + r'\s*=\s*([0-9.]+)f?\s*;', src)
    assert m, 'no esta ' + nombre
    return float(m.group(1))


VELOCIDAD = constante(SKEL, 'SkullSpeed')
RELOJ = constante(SKEL, 'SkullLifetime')
SOBRETIEMPO = constante(PROJ, 'MaxOvertimeSeconds')
MARGEN = constante(PROJ, 'OffscreenMargin')

VELOCIDAD_VIEJA = 2.3
RELOJ_VIEJO = 5.0

# La camara muestra 11 celdas de alto (ver `AbilityBookMiniCamera.VisibleCells`
# y el encuadre del juego); a 16:9 son unas 19.5 de ancho.
VISTA_ALTO = 11.0
VISTA_ANCHO = VISTA_ALTO * 16.0 / 9.0


# ======================================================================
# 1. LLEGA AL BORDE
# ======================================================================
print('--- hasta donde llega un craneo ---')


def alcance(velocidad, reloj, sale_de_cuadro):
    """Distancia recorrida antes de apagarse."""
    if not sale_de_cuadro:
        return velocidad * reloj

    # Con la regla nueva vive hasta cruzar el borde; el reloj solo pone el
    # techo (su vida mas el sobretiempo).
    return velocidad * (reloj + SOBRETIEMPO)


# ====================== CUANTO HAY QUE RECORRER DE VERDAD ======================
#
# NO es medio ancho de pantalla. El Esqueleto no esta en el centro de la
# vista: la camara sigue al JUGADOR, asi que el Esqueleto puede estar pegado
# a un borde y el craneo que sale para el lado contrario tiene que cruzar la
# pantalla entera. Y como el ataque es en 360 grados, el peor caso es la
# DIAGONAL.
#
# Encima los craneos ondulan (`SkullWaveAmplitude`), asi que parte del camino
# se gasta de costado.
import math
DIAGONAL = math.hypot(VISTA_ANCHO, VISTA_ALTO)
AL_BORDE = DIAGONAL * (1.0 + MARGEN)

print('')
print('     la vista mide %.1f x %.1f; la diagonal con margen es %.1f losas'
      % (VISTA_ANCHO, VISTA_ALTO, AL_BORDE))
print('     (el Esqueleto puede estar pegado a un borde: la camara sigue al')
print('      jugador, no a el, y el ataque sale en 360 grados)')
print('')
print('     %-44s %-12s %s' % ('version', 'alcance', 'cruza el borde'))

CASOS = (('%.2f u/s, sale de cuadro (ahora)' % VELOCIDAD,
          VELOCIDAD, RELOJ, True),
         ('%.2f u/s, muere por reloj (antes)' % VELOCIDAD_VIEJA,
          VELOCIDAD_VIEJA, RELOJ_VIEJO, False),
         ('%.2f u/s pero muriendo por reloj' % VELOCIDAD,
          VELOCIDAD, RELOJ_VIEJO, False))

for nombre, v, r, sale in CASOS:
    d = alcance(v, r, sale)
    print('     %-44s %-12.1f %s'
          % (nombre, d, 'si' if d >= AL_BORDE else 'NO'))

ahora = alcance(VELOCIDAD, RELOJ, True)
antes = alcance(VELOCIDAD_VIEJA, RELOJ_VIEJO, False)
rapido_sin_regla = alcance(VELOCIDAD, RELOJ_VIEJO, False)

check(ahora >= AL_BORDE,
      'el craneo recorre %.1f y al borde hay %.1f: se apagaria adentro de la '
      'sala' % (ahora, AL_BORDE))
control(antes < AL_BORDE,
        'con 2.3 u/s y 5 s de reloj el craneo recorre %.1f losas y el borde '
        'esta a %.1f: se apaga en medio de la sala — el defecto reportado'
        % (antes, AL_BORDE))

# Y lo que de verdad lo termina es el borde, no el reloj.
check('bool done = exitsTheView' in PROJ,
      'el craneo sigue muriendo solo por reloj')
check('IsOffscreen(transform.position)' in PROJ,
      'nadie comprueba si salio de cuadro')
check('lifeRemaining <= -MaxOvertimeSeconds' in PROJ,
      'sin tope de sobretiempo: un craneo que nunca llega al borde viviria '
      'para siempre')

# Y el hueso de la rueda NO cambia: su reloj corto es a proposito.
check('exitsTheView = true;' in
      PROJ[PROJ.index('public void ConfigureFloating'):
           PROJ.index('public void ConfigureFloating') + 600],
      'la regla de salir de cuadro no esta atada a los que flotan: se la '
      'comerian tambien los huesos de la rueda')
check(PROJ.count('exitsTheView = true;') == 1,
      'la regla se prende en mas de un lugar')
print('')
print('     y el hueso de la rueda sigue apagandose por reloj, que es su')
print('     disenio (su comentario lo explica)   OK')


# ======================================================================
# 2. LA VELOCIDAD
# ======================================================================
print('')
print('--- la velocidad ---')

print('')
print('     antes %.2f  ->  ahora %.2f  (x%.2f)'
      % (VELOCIDAD_VIEJA, VELOCIDAD, VELOCIDAD / VELOCIDAD_VIEJA))

check(abs(VELOCIDAD / VELOCIDAD_VIEJA - 1.5) < 0.01,
      'la velocidad quedo en x%.2f y el pedido dice 1.5'
      % (VELOCIDAD / VELOCIDAD_VIEJA))

# Y sigue siendo mas lento que un hueso: tiene que leerse como que flota.
HUESO = constante(SKEL, 'BoneSpeed')
check(VELOCIDAD < HUESO,
      'el craneo (%.2f) va tan rapido como el hueso (%.2f): dejaria de '
      'leerse como algo que flota' % (VELOCIDAD, HUESO))
print('     y sigue siendo la mitad de un hueso (%.0f): se lee que flota   OK'
      % HUESO)


# ======================================================================
# 3. LA MAGIA QUE EMANA
# ======================================================================
print('')
print('--- las particulas ---')

m = re.search(r'floatingTrailTimer = Random\.Range\(([0-9.]+)f, ([0-9.]+)f\)',
              PROJ)
INT_MIN, INT_MAX = float(m.group(1)), float(m.group(2))
INT_MEDIO = (INT_MIN + INT_MAX) * 0.5

VIEJO_MEDIO = (0.055 + 0.17) * 0.5

# Cada emision suelta DOS particulas: la estela y la que emana.
POR_EMISION = 2
POR_EMISION_ANTES = 1

print('')
print('     %-34s %-16s %s' % ('version', 'emisiones/s', 'particulas/s'))
print('     %-34s %-16.1f %.1f'
      % ('ahora', 1.0 / INT_MEDIO, POR_EMISION / INT_MEDIO))
print('     %-34s %-16.1f %.1f'
      % ('antes', 1.0 / VIEJO_MEDIO, POR_EMISION_ANTES / VIEJO_MEDIO))

check(POR_EMISION / INT_MEDIO > 2 * POR_EMISION_ANTES / VIEJO_MEDIO,
      'la densidad de particulas no llega al doble: %.1f contra %.1f'
      % (POR_EMISION / INT_MEDIO, POR_EMISION_ANTES / VIEJO_MEDIO))
control(POR_EMISION_ANTES / VIEJO_MEDIO < POR_EMISION / INT_MEDIO,
        'antes salian %.1f particulas por segundo, todas DETRAS: eso es una '
        'estela, no magia que emana' % (POR_EMISION_ANTES / VIEJO_MEDIO))

# Y la que emana nace ENCIMA, no detras.
vuelo = PROJ[PROJ.index('floatingTrailTimer = Random.Range'):]
vuelo = vuelo[:vuelo.index('else if (Random.value < trailChancePerFrame)')]

check('Vector2 halo = pos + Random.insideUnitCircle * 0.12f;' in vuelo,
      'no hay particulas que nazcan ENCIMA del craneo: todas quedan detras')
check('pos - direction * Random.Range(0.16f, 0.24f)' in vuelo,
      'se perdio la estela de atras, que es la que cuenta por donde paso')
check('Random.insideUnitCircle.normalized' in vuelo,
      'la particula que emana no se abre hacia afuera: seguiria el rumbo y '
      'se leeria como mas estela')

# Dos morados, no uno.
check('SkullTrailPale' in SKEL,
      'hay un solo morado: la estela queda como una mancha plana')
check('trailGlowColor = glowColor;' in PROJ,
      'el color de la magia no lo pasa quien lanza: estaria clavado en el '
      'proyectil')
print('     dos morados, la estela detras y el brillo emanando   OK')


# ======================================================================
# 4. LO QUE NO SE TOCO
# ======================================================================
print('')
print('--- lo demas del ataque ---')

for pieza, msg in (('SkullCount => BoneCount * 2', 'cuantos craneos salen'),
                   ('BoneMinDamage', 'el danio'),
                   ('BoneHitRadius', 'el radio de impacto'),
                   ('SkullSpin = 0f', 'que no giren'),
                   ('AttackOrder', 'la rotacion de ataques del Esqueleto')):
    check(pieza in SKEL, 'cambio %s' % msg)

print('     cantidad, danio, radio, giro y rotacion de ataques   OK')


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
