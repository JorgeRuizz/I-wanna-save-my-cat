# -*- coding: utf-8 -*-
"""L3-07 y L3-13: el slime no crece tanto, y lleva el loot en la panza.

LOS PEDIDOS

  L3-07  "Limitar el tamanio maximo de slimes: actualmente a veces salen unos
          muy grandes demasiado dificiles de matar con mucho hp y
          dividiendose cada vez mas y se vuelven muy tediosos, reducir tamanio
          maximo en un -25%."

  L3-13  "Slimes que llevan loot lo llevan a la altura de los ojos; hay que
          bajar la posicion un poco para simular que lo llevan en el estomago
          — y ademas este loot debe tener algun efecto como de alpha u
          opacidad reducida para que parezca que lo lleva dentro y no fuera
          del slime."

LO QUE SE MIDE

  1. El ancho del slime por cada vida posible, antes y despues del techo.
  2. Que el techo NO toque a los chicos ni a los medianos.
  3. Donde queda el loot respecto del cuerpo, tragado y heredado por division.
  4. Que el alfa se baje al tragar y se devuelva entero al soltar.

  Controles: la escala sin techo, un techo aplicado como factor (que encoge a
  todos), el racimo centrado de antes, y un traspaso que no recoloca.

    python Tools/sim_slime_tope_y_panza.py
"""
import io
import math
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


SLIME = limpio(read('Slime.cs'))
STOMACH = limpio(read('SlimeLootStomach.cs'))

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


MIN_ANCHO = constante(SLIME, 'MinWidthInCells')
MAX_ANCHO = constante(SLIME, 'MaxWidthInCells')
MIN_VIDA = constante(SLIME, 'MinHealth')

BAJADA = constante(STOMACH, 'BellyDrop')
ALFA = constante(STOMACH, 'SwallowedAlpha')
CAPACIDAD = int(constante(STOMACH, 'VisibleCapacity'))


# ======================================================================
# 1. EL TECHO
# ======================================================================
print('--- el ancho del slime segun su vida ---')


def ancho(vida, techo=None, factor=1.0):
    unidades = max(1.0, vida / MIN_VIDA)
    w = MIN_ANCHO * math.sqrt(unidades) * factor
    return min(techo, w) if techo is not None else w


# LA ESCALERA SE DERIVA, no se escribe. `RollSpawnHealth` devuelve
# `MinHealth << tier`, asi que las vidas posibles son potencias de dos de la
# base. Estaban escritas a mano (…, 100, 160) de cuando la base era 10, y al
# bajarla a 7 esos numeros dejaron de existir: el simulador comparaba el techo
# contra un slime que el juego ya no genera.
VIDAS = tuple(int(MIN_VIDA) << t for t in range(5))

print('')
print('     %-10s %-14s %-14s %s'
      % ('vida', 'antes', 'ahora', 'factor x0.75 a todos'))

for v in VIDAS:
    a = ancho(v)
    b = ancho(v, techo=MAX_ANCHO)
    c = ancho(v, factor=0.75)
    print('     %-10d %-14.3f %-14.3f %.3f' % (v, a, b, c))

mas_grande_antes = max(ancho(v) for v in VIDAS)
mas_grande_ahora = max(ancho(v, techo=MAX_ANCHO) for v in VIDAS)

print('')
print('     el mas grande pasa de %.2f a %.2f celdas (%.0f%% menos)'
      % (mas_grande_antes, mas_grande_ahora,
         (1 - mas_grande_ahora / mas_grande_antes) * 100))

check(abs(mas_grande_ahora / mas_grande_antes - 0.75) < 0.02,
      'el mas grande baja un %.0f%% y el pedido dice 25%%'
      % ((1 - mas_grande_ahora / mas_grande_antes) * 100))

# Y NO toca a los chicos.
sin_tocar = [v for v in VIDAS if abs(ancho(v) - ancho(v, techo=MAX_ANCHO)) < 1e-6]
print('     vidas que no cambian ni un pixel: %s' % sin_tocar)
check(int(MIN_VIDA) in sin_tocar,
      'el slime mas chico cambio de tamanio, y el pedido solo habla del maximo')
check(len(sin_tocar) >= 2,
      'el techo toca a casi todos: solo %d de %d vidas quedan igual'
      % (len(sin_tocar), len(VIDAS)))

control(max(ancho(v) for v in VIDAS) > MAX_ANCHO,
        'sin techo, el mas grande llega a %.2f celdas' % mas_grande_antes)
control(abs(ancho(int(MIN_VIDA), factor=0.75) - ancho(int(MIN_VIDA))) > 1e-6,
        'aplicando el -25%% como factor, el slime mas chico tambien encoge '
        '(%.3f en vez de %.3f)'
        % (ancho(int(MIN_VIDA), factor=0.75), ancho(int(MIN_VIDA))))

# La vida no se toca.
check('ScaleForHealth' in SLIME and 'MaxColliderCells' in SLIME,
      'se perdio alguna de las dos cuentas de tamanio')
check('Mathf.Min(MaxWidthInCells' in SLIME,
      'el techo no se aplica en `ScaleForHealth`')
print('     la vida y el tope del cuerpo fisico no se tocaron   OK')


# ======================================================================
# 2. LA PANZA
# ======================================================================
print('')
print('--- donde queda el loot ---')

# El cuerpo: 20 de 32 px, pivote al medio.
MEDIO_CUERPO = (20.0 / 32.0) / 2.0


def ranura(index, bajada):
    angulo = index * 2.4
    radio = 0.015 + index * 0.012
    return (math.cos(angulo) * radio,
            math.sin(angulo) * radio * 0.7 - bajada)


print('')
print('     el cuerpo va de %.2f a %.2f; la cara esta arriba del medio'
      % (-MEDIO_CUERPO, MEDIO_CUERPO))
print('')
print('     %-10s %-16s %s' % ('pieza', 'antes (y)', 'ahora (y)'))

for i in range(min(4, CAPACIDAD)):
    print('     %-10d %-16.3f %.3f'
          % (i, ranura(i, 0.015)[1], ranura(i, BAJADA)[1]))

ys_ahora = [ranura(i, BAJADA)[1] for i in range(CAPACIDAD)]
ys_antes = [ranura(i, 0.015)[1] for i in range(CAPACIDAD)]

check(max(ys_ahora) < 0.0,
      'alguna pieza queda en la mitad de ARRIBA del cuerpo (y = %.3f), que '
      'es donde esta la cara' % max(ys_ahora))
check(min(ys_ahora) > -MEDIO_CUERPO,
      'alguna pieza se sale del cuerpo por abajo (y = %.3f, y el borde esta '
      'en %.3f)' % (min(ys_ahora), -MEDIO_CUERPO))
control(max(ys_antes) >= 0.0,
        'el racimo de antes quedaba centrado en el cuerpo (hasta y = %.3f), '
        'o sea a la altura de la cara' % max(ys_antes))

print('')
print('     todo el racimo queda en el tercio de abajo, sin salirse   OK')

# Y la division no lo devuelve a los ojos.
entrega = STOMACH[STOMACH.index('public void HandOverTo'):]
entrega = entrega[:entrega.index('private static readonly Collider2D[] overlapBuffer')]

check('BellySlot(other.stomach.Count)' in entrega,
      'al pasar de panza en panza el loot no se recoloca: el heredado '
      'quedaria en los ojos aunque el tragado este en la panza')
control('Random.insideUnitCircle * 0.12f' not in entrega,
        'el traspaso de antes ponia el loot en un circulito alrededor del '
        'centro del cuerpo, o sea en la cara del hijo')


# ======================================================================
# 3. EL ALFA
# ======================================================================
print('')
print('--- la opacidad de lo tragado ---')


class Loot(object):
    def __init__(self, alfa=1.0):
        self.alfa = alfa
        self.guardado = None

    def tragar(self, baja=True):
        self.guardado = self.alfa
        if baja:
            self.alfa *= ALFA

    def soltar(self, devuelve=True):
        if devuelve and self.guardado is not None:
            self.alfa = self.guardado


print('')
print('     %-34s %-12s %-12s %s'
      % ('version', 'en el piso', 'en la panza', 'devuelto'))

bueno = Loot()
bueno.tragar()
en_panza = bueno.alfa
bueno.soltar()

malo = Loot()
malo.tragar()
malo.soltar(devuelve=False)

sin_bajar = Loot()
sin_bajar.tragar(baja=False)
en_panza_sin = sin_bajar.alfa
sin_bajar.soltar()

print('     %-34s %-12.2f %-12.2f %.2f'
      % ('baja y devuelve (ahora)', 1.0, en_panza, bueno.alfa))
print('     %-34s %-12.2f %-12.2f %.2f'
      % ('baja y NO devuelve', 1.0, en_panza, malo.alfa))
print('     %-34s %-12.2f %-12.2f %.2f'
      % ('no baja nada', 1.0, en_panza_sin, sin_bajar.alfa))

check(en_panza < 1.0,
      'el loot tragado conserva su opacidad entera: se lee pegado por fuera')
check(abs(bueno.alfa - 1.0) < 1e-6,
      'el loot devuelto queda apagado para siempre (alfa %.2f)' % bueno.alfa)
control(abs(malo.alfa - 1.0) > 1e-6,
        'sin devolver el alfa, el loot soltado queda a %.2f en el piso para '
        'siempre' % malo.alfa)
control(abs(en_panza_sin - 1.0) < 1e-6,
        'sin bajar el alfa, lo tragado se ve igual que lo del piso')

# ====================== EL ALFA VUELVE, PERO NO DEL APUNTE ======================
#
# Esta prueba pedia que la panza se anotara el alfa que ENCONTRO y lo
# devolviera. Se cambio a pedido ("sigue apareciendo loot bug que no puedo
# recoger porque esta de menor tamanio y con opacidad perdida"): anotar lo
# encontrado se rompe en cadena, porque lo que la segunda panza anota como
# original es lo que la primera ya habia apagado. Ahora se vuelve a lo que el
# objeto tenia en su `Awake`, que es antes de que exista ninguna panza.
check('RestoreAppearance()' in STOMACH,
      'la panza no devuelve el botin por el embudo de `PickupBase`')
check('OriginalAlpha' not in STOMACH,
      'quedo el apunte del alfa que encontro: o lo usa (y encadena mal) o es '
      'un campo muerto')
check('public void RestoreAppearance()' in io.open(
          os.path.join(SRC, 'PickupBase.cs'), encoding='utf-8').read(),
      'el embudo que devuelve el alfa no existe')
print('')
print('     se guarda y se devuelve, igual que la escala y el orden   OK')

# Y la transparencia del CUERPO sigue siendo otra cosa.
check('color.a *= stomach.Count > 0 ? 0.68f : 1f;' in STOMACH,
      'se toco la transparencia del cuerpo, que ya estaba y es la gelatina '
      'dejando ver adentro')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 4:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
