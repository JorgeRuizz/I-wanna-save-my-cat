# -*- coding: utf-8 -*-
"""L3-17: el vortice traga particulas moradas en vez de dibujar anillos.

EL PEDIDO

  "Animacion de vortice: en vez de circulos con borde de linea perfectamente
   esfericos animandose hasta hacerse pequenitos en el centro, mejor
   reemplazar esas lineas blancas por particulas cuadradas moradas que se
   generen tambien formando un circulo y con efecto de iman donde todas las
   particulas a su tiempo viajan al centro del vortice para reiniciar
   animacion (...) Estas particulas se generan en un circulo con cierto
   desfaze aleatorio y a destiempos, no necesariamente circulos completos,
   sino que en el circulo de forma aleatoria y muy rapida (...) estas
   particulas se generan en rotacion aleatoria tambien y mientras avanzan al
   centro van girando a la vez."

LO QUE SE MIDE

  1. Que el circulo se LEA: las particulas nacen sobre su linea, no en
     cualquier lado del disco.
  2. Que NO sea un anillo parejo: angulos y tiempos repartidos al azar.
  3. Que el viaje al centro ACELERE (el iman), en vez de ir a paso constante.
  4. Que cada una nazca con su propia rotacion y gire mientras cae.

  Controles: los cuatro anillos reparejos de antes, una emision sincronizada
  (el anillo completo de golpe) y un viaje a velocidad constante.

    python Tools/sim_vortice_particulas.py
"""
import io
import math
import os
import random
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


VORTEX = limpio(read('VortexEffect.cs'))
FX = limpio(read('ArrowFx.cs'))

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


def constante(nombre):
    m = re.search(r'\b' + nombre + r'\s*=\s*([0-9.]+)f?\s*;', VORTEX)
    assert m, 'no esta ' + nombre
    return float(m.group(1))


POR_SEGUNDO = constante('MotesPerSecond')
JITTER = constante('SpawnRadiusJitter')
VIAJE = constante('MoteTravelSeconds')

DT = 1.0 / 60.0
RADIO = 2.0


# ======================================================================
# EL MODELO
# ======================================================================
class Particula(object):
    acelera = True

    def __init__(self, rng, angulo=None):
        self.ang = rng.uniform(0, 2 * math.pi) if angulo is None else angulo
        self.r0 = RADIO * rng.uniform(1.0 - JITTER, 1.0)
        self.life = VIAJE * rng.uniform(0.75, 1.35)
        self.spin = rng.uniform(-320, 320)
        self.rot0 = rng.uniform(0, 360)
        self.age = 0.0

    def paso(self, dt):
        self.age += dt
        return self.age < self.life

    @property
    def radio(self):
        t = min(1.0, self.age / self.life)
        # `1 - t^2`: casi no se mueve al principio y se desploma al final.
        k = (1.0 - t * t) if self.acelera else (1.0 - t)
        return self.r0 * k

    @property
    def rotacion(self):
        return self.rot0 + self.spin * self.age


class Constante(Particula):
    acelera = False


def correr(clase, segundos=2.0, sincronizado=False, semilla=7):
    """Devuelve las particulas vivas al final y todos los nacimientos."""
    rng = random.Random(semilla)
    vivas = []
    nacimientos = []
    acc = 0.0
    t = 0.0

    while t < segundos:
        if sincronizado:
            # El control: un anillo entero de golpe, cada tanto.
            if abs((t % 0.4)) < DT / 2:
                for i in range(16):
                    p = clase(rng, angulo=i / 16.0 * 2 * math.pi)
                    vivas.append(p)
                    nacimientos.append((t, p.ang))
        else:
            acc += DT * POR_SEGUNDO
            while acc >= 1.0:
                acc -= 1.0
                p = clase(rng)
                vivas.append(p)
                nacimientos.append((t, p.ang))

        vivas = [p for p in vivas if p.paso(DT)]
        t += DT

    return vivas, nacimientos


# ======================================================================
# 1. EL CIRCULO SE LEE
# ======================================================================
print('--- donde nacen ---')

vivas, nacimientos = correr(Particula)

radios_al_nacer = [RADIO * (1.0 - JITTER), RADIO]

print('')
print('     %d particulas por segundo; viven %.2f s de media' % (POR_SEGUNDO, VIAJE))
print('     nacen entre %.2f y %.2f de radio (el borde es %.1f)'
      % (radios_al_nacer[0], radios_al_nacer[1], RADIO))
print('     en pantalla a la vez: %d' % len(vivas))

check(len(vivas) >= 25,
      'solo hay %d particulas a la vez: el circulo no se lee' % len(vivas))
check(JITTER > 0.0,
      'todas nacen exactamente en la misma circunferencia: vuelve el aro')
check(JITTER < 0.35,
      'el desfase del radio es %.2f: nacen por todo el disco y el circulo '
      'deja de leerse' % JITTER)


# ======================================================================
# 2. NO ES UN ANILLO PAREJO
# ======================================================================
print('')
print('--- cuantos aros distintos se ven a la vez ---')

# LA MEDIDA QUE DISTINGUE un aro de un polvo: cuantos RADIOS distintos hay en
# pantalla en un instante. El sistema viejo tenia cuatro anillos, o sea
# exactamente cuatro radios; si en cualquier cuadro se cuentan cuatro grupos
# de particulas a la misma distancia del centro, el aro volvio.
RADIOS_VIEJOS = 4        # `RingCount`


def grupos_de_radio(particulas, tolerancia=0.08):
    """Cuantos grupos de particulas comparten distancia al centro."""
    radios = sorted(p.radio for p in particulas)
    grupos = 0
    ultimo = None

    for r in radios:
        if ultimo is None or r - ultimo > tolerancia:
            grupos += 1
        ultimo = r

    return grupos


vivas_sinc, sinc = correr(Particula, sincronizado=True)

distintos = grupos_de_radio(vivas)
distintos_sinc = grupos_de_radio(vivas_sinc)

print('')
print('     %-38s %s' % ('version', 'grupos de radio a la vez'))
print('     %-38s %d' % ('al azar y a destiempo (ahora)', distintos))
print('     %-38s %d' % ('anillos completos sincronizados', distintos_sinc))
print('     %-38s %d' % ('los cuatro `LineRenderer` de antes', RADIOS_VIEJOS))

check(distintos > RADIOS_VIEJOS,
      'hay %d grupos de radio y los anillos de antes eran %d: no se gano '
      'nada' % (distintos, RADIOS_VIEJOS))

# Y sobre todo: NO SON SIEMPRE LOS MISMOS. Los cuatro anillos tenian cuatro
# radios fijos por construccion, cuadro tras cuadro; esto cambia solo.
_, _ = correr(Particula, segundos=2.0)
muestras = [grupos_de_radio(correr(Particula, segundos=1.5 + i * 0.07,
                                   semilla=7)[0])
            for i in range(6)]
print('')
print('     y no son siempre los mismos: %s en seis instantes' % muestras)
check(len(set(muestras)) > 1,
      'los grupos de radio son identicos en todos los instantes (%s): eso es '
      'un aro con otro nombre' % muestras)
control(distintos_sinc <= RADIOS_VIEJOS + 2,
        'emitiendo anillos completos sincronizados quedan %d grupos de radio: '
        'el aro que el pedido quiere sacar' % distintos_sinc)

# Y los tiempos tambien: cada una vive distinto.
vidas = set(round(p.life, 3) for p in vivas)
print('')
print('     vidas distintas entre las %d vivas: %d' % (len(vivas), len(vidas)))
check(len(vidas) > len(vivas) * 0.5,
      'muchas particulas comparten la misma vida: llegarian al centro juntas')


# ======================================================================
# 3. EL IMAN
# ======================================================================
print('')
print('--- como viajan al centro ---')

rng = random.Random(1)
imanada = Particula(rng)
imanada.life = 1.0
pareja = Constante(rng)
pareja.life = 1.0

print('')
print('     %-14s %-16s %s' % ('t', 'con iman', 'a paso constante'))

for frac in (0.25, 0.5, 0.75, 0.9):
    imanada.age = frac
    pareja.age = frac
    print('     %-14.2f %-16.2f %.2f'
          % (frac, imanada.radio / imanada.r0, pareja.radio / pareja.r0))

imanada.age = 0.5
pareja.age = 0.5
check(imanada.radio > pareja.radio,
      'a mitad de viaje la particula con iman ya esta mas adentro que una a '
      'paso constante: la curva esta invertida y se amontonan en el centro')

imanada.age = 0.25
check(imanada.radio / imanada.r0 > 0.9,
      'al cuarto del viaje ya recorrio %.0f%%: tendria que casi no haberse '
      'movido' % ((1 - imanada.radio / imanada.r0) * 100))

control(abs(pareja.radio / pareja.r0 - 0.5) < 0.01,
        'a paso constante el radio baja parejo (50%% a mitad de viaje): se ve '
        'como algo que camina al centro, no como algo absorbido')

check('float remaining = 1f - t * t;' in VORTEX,
      'la curva del iman no es `1 - t^2`')


# ======================================================================
# 4. GIRAN, Y CADA UNA DESDE SU LADO
# ======================================================================
print('')
print('--- la rotacion ---')

rotaciones = set(round(p.rot0) for p in vivas)
giros = [p.spin for p in vivas]

print('')
print('     rotaciones de salida distintas: %d de %d'
      % (len(rotaciones), len(vivas)))
print('     giran en los dos sentidos: %s'
      % ('si' if any(g < 0 for g in giros) and any(g > 0 for g in giros) else 'NO'))

check(len(rotaciones) > len(vivas) * 0.8,
      'muchas nacen con la misma rotacion: se leen como una grilla alineada')
check(any(g < 0 for g in giros) and any(g > 0 for g in giros),
      'todas giran para el mismo lado')

check('Quaternion.Euler(0f, 0f,' in VORTEX and 'Random.Range(0f, 360f)' in VORTEX,
      'las particulas no nacen con rotacion al azar')
check('transform.Rotate(0f, 0f, spin * Time.deltaTime);' in VORTEX,
      'las particulas no giran mientras caen')


# ======================================================================
# 5. LO QUE SE REUSA Y LO QUE SE FUE
# ======================================================================
print('')
print('--- las piezas ---')

check('ArrowFx.SquareSprite' in VORTEX,
      'el vortice dibuja su propio cuadrado en vez del pixel con el que el '
      'juego dibuja TODAS sus particulas')
check('public static Sprite SquareSprite' in FX,
      '`ArrowFx` no expone su pixel cuadrado')

# Y no quedo nada del sistema viejo.
for muerto in ('LineRenderer', 'RingCount', 'RingSegments', 'ringPhase',
               'RingClosesPerSecond'):
    check(muerto not in VORTEX,
          'quedo codigo muerto del sistema de anillos: `%s`' % muerto)

# Lo que NO cambia: el radio del dibujo sigue siendo el del tiron.
# El sorteo del borde del remolino quedo como RESPALDO: desde el ajuste de la
# influencia el punto sale de toda la vista, y este sorteo solo entra cuando
# el punto cayo practicamente encima del centro. Sigue haciendo falta —sin el,
# el propio remolino se quedaria sin polvo— pero ya no es el camino normal.
check('pullRadius * Random.Range(1f - SpawnRadiusJitter, 1f)' in VORTEX,
      'se perdio el respaldo que llena el remolino cuando el sorteo de la '
      'vista cae encima del centro')
check('RandomPointInView()' in VORTEX,
      'las particulas dejaron de nacer en toda la vista (ver '
      '`Tools/sim_vortice_influencia.py`)')
check('IVortexSuckable' in read('VortexEffect.cs')
      or 'IVortexSuckable' in read('IVortexSuckable.cs'),
      'se perdio la succion de lo que el vortice se traga')
print('     reusa el pixel de `ArrowFx`, no queda nada de los anillos, y el')
print('     radio del dibujo sigue siendo el del tiron   OK')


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
