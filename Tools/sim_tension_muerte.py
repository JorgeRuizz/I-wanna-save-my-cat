# -*- coding: utf-8 -*-
"""L3-15: la tension sobrevive a la muerte, y la muerte la sube.

EL PEDIDO

  "El morir no debe reiniciar la tension del player: incluso deberia subirla
   de forma un poquito considerable al nivel donde se quedo cuando murio.
   (...) Repito que lo unico que tiene el poder de reducir tension es el lazo
   electrico activo y en cercania al centro y un 'empezar de nuevo', del otro
   modo aunque muera por x o y razon la tension mantiene y sube por la nueva
   muerte."

LOS DOS BUGS QUE HABIA, los dos en `StaticPullAbility.ReleaseAll`, que
llamaba a `LassoBond.Reset()`:

  1. MORIR LA BORRABA. Morir recarga la escena -> la escena destruye el
     componente -> `OnDestroy` -> `ReleaseAll` -> tension a cero. Y el
     comentario de `LassoBond.Reset` decia explicitamente lo contrario
     ("morir no la borra"): dos archivos en desacuerdo, y mandaba el malo.

  2. APAGAR EL LAZO LA DEJABA EN CERO. Con el Lazo apagado, el `Update`
     llamaba a `ReleaseAll` TODOS LOS CUADROS y despues a
     `LassoBond.Tick(false, dt)`: la borraba y la subia un cuadro, o sea que
     se quedaba clavada en casi cero. Apagar el Lazo era la forma mas barata
     de limpiarla.

LO QUE SE MIDE

  Una partida: alejarse del Centro, morir, volver, apagar el Lazo un rato,
  reconectar. Se mira la tension en cada momento.

  Controles: la version que reseteaba al soltar las cuerdas, pasada por la
  MISMA medicion.

    python Tools/sim_tension_muerte.py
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


BOND = limpio(read('LassoBond.cs'))
PULL = limpio(read('StaticPullAbility.cs'))
DEATH = limpio(read('PlayerDeathHandler.cs'))
SHOP = limpio(read('Shop.cs'))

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


DT = 1.0 / 60.0

SUBE = constante(BOND, 'TensionRiseSeconds')
BAJA = constante(BOND, 'TensionFallSeconds')
MUERTE = constante(BOND, 'DeathTensionSeconds')


# ======================================================================
# EL MODELO
# ======================================================================
class Lazo(object):
    """`LassoBond` + el `Update` de `StaticPullAbility`."""

    borra_al_soltar = False     # el bug: `ReleaseAll` llamaba a `Reset`
    sube_al_morir = True

    def __init__(self):
        self.tension = 0.0

    def tick(self, dt, conectado):
        if conectado:
            self.tension = max(0.0, self.tension - dt / BAJA)
        else:
            self.tension = min(1.0, self.tension + dt / SUBE)

    def soltar_cuerdas(self):
        if self.borra_al_soltar:
            self.tension = 0.0

    def apagado(self, dt):
        # Lo que hace el `Update` con el Lazo apagado: soltar y seguir
        # contando como desconectado.
        self.soltar_cuerdas()
        self.tick(dt, False)

    def morir(self):
        # Morir recarga la escena: el componente se destruye y suelta.
        self.soltar_cuerdas()

        if self.sube_al_morir:
            self.tension = min(1.0, self.tension + MUERTE / SUBE)

    def empezar_de_nuevo(self):
        self.tension = 0.0


class ConReset(Lazo):
    """El control: `ReleaseAll` borraba la tension."""

    borra_al_soltar = True
    sube_al_morir = False


def correr(clase):
    l = clase()
    hitos = {}

    def avanzar(segundos, conectado):
        t = 0.0
        while t < segundos:
            l.tick(DT, conectado)
            t += DT

    def avanzar_apagado(segundos):
        t = 0.0
        while t < segundos:
            l.apagado(DT)
            t += DT

    avanzar(60.0, False)                 # un minuto lejos del Centro
    hitos['lejos 60 s'] = l.tension

    l.morir()
    hitos['al morir'] = l.tension

    avanzar(5.0, False)                  # la cinematica del gato
    hitos['tras reaparecer'] = l.tension

    avanzar_apagado(20.0)                # apaga el Lazo veinte segundos
    hitos['Lazo apagado 20 s'] = l.tension

    avanzar(30.0, True)                  # reconecta cerca del Centro
    hitos['reconectado 30 s'] = l.tension

    l.empezar_de_nuevo()
    hitos['Empezar de Nuevo'] = l.tension

    return hitos


# ======================================================================
# 1. LA PARTIDA
# ======================================================================
print('--- una partida, paso a paso ---')
print('')
print('     la barra entera se llena en %.0f s lejos del Centro y se vacia '
      'en %.0f s pegado' % (SUBE, BAJA))
print('     morir vale %.0f s de alejamiento' % MUERTE)
print('')

ahora = correr(Lazo)
antes = correr(ConReset)

print('     %-24s %-12s %s' % ('momento', 'ahora', 'antes'))
for clave in ('lejos 60 s', 'al morir', 'tras reaparecer',
              'Lazo apagado 20 s', 'reconectado 30 s', 'Empezar de Nuevo'):
    print('     %-24s %-12.3f %.3f' % (clave, ahora[clave], antes[clave]))

# 1. morir NO la baja
check(ahora['al morir'] > ahora['lejos 60 s'],
      'morir baja la tension de %.3f a %.3f' % (ahora['lejos 60 s'],
                                                ahora['al morir']))
control(antes['al morir'] < antes['lejos 60 s'],
        'antes, morir la borraba: de %.3f a %.3f — el defecto reportado'
        % (antes['lejos 60 s'], antes['al morir']))

# 2. y la sube "un poquito considerable"
subida = ahora['al morir'] - ahora['lejos 60 s']
print('')
print('     la muerte suma %.3f (%.0f%% de la barra)' % (subida, subida * 100))
check(subida > 0.03,
      'la muerte suma %.3f, que no se ve en la barra' % subida)
check(subida < 0.25,
      'la muerte suma %.3f: eso no es "un poquito considerable", es un salto'
      % subida)

# 3. apagar el Lazo no la limpia
check(ahora['Lazo apagado 20 s'] > ahora['tras reaparecer'],
      'con el Lazo apagado la tension bajo de %.3f a %.3f: apagarlo seria la '
      'forma mas barata de limpiarla'
      % (ahora['tras reaparecer'], ahora['Lazo apagado 20 s']))
control(antes['Lazo apagado 20 s'] < 0.01,
        'antes, apagar el Lazo la dejaba clavada en %.3f: se borraba y subia '
        'un cuadro, todos los cuadros' % antes['Lazo apagado 20 s'])

# 4. el Lazo conectado SI la baja
check(ahora['reconectado 30 s'] < ahora['Lazo apagado 20 s'],
      'reconectar el Lazo no baja la tension')

# 5. y Empezar de Nuevo la borra
check(ahora['Empezar de Nuevo'] == 0.0,
      '"Empezar de Nuevo" no borra la tension')
print('')
print('     sube lejos, sube al morir, NO baja al apagar, baja conectado,')
print('     y solo "Empezar de Nuevo" la borra   OK')


# ======================================================================
# 2. EN EL CODIGO
# ======================================================================
print('')
print('--- las piezas ---')

soltar = PULL[PULL.index('private static void ReleaseAll'):]
soltar = soltar[:soltar.index(chr(10) + '    }')]
check('LassoBond.Reset()' not in soltar,
      'soltar las cuerdas sigue borrando la tension')
check('pulled.Clear();' in soltar,
      'soltar las cuerdas dejo de soltarlas')

check('public static void AddDeathTension()' in BOND,
      'no hay forma de sumar tension por morir')
check('LassoBond.AddDeathTension();' in DEATH,
      'la muerte del jugador no suma tension')
check(DEATH.count('LassoBond.AddDeathTension();') == 1,
      'la muerte suma tension mas de una vez')
check('DeathTensionSeconds / TensionRiseSeconds' in BOND,
      'la subida por muerte es un numero suelto en vez de estar atada al '
      'ritmo de subida')

check('LassoBond.Reset();' in SHOP,
      '"Empezar de Nuevo" no borra la tension: ahora que nadie mas la borra, '
      'sobreviviria a una partida nueva')
print('     y "Empezar de Nuevo" quedo como la unica puerta que la borra   OK')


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
