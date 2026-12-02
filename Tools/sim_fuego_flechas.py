# -*- coding: utf-8 -*-
"""L2-03: el enemigo que cruza el fuego, y las flechas que se quedan en el.

EL PEDIDO

  - "Cuando un enemigo hostil normal entre en un campo de fuego de piso, recibe
     solo el primer impacto de fuego de ese encuentro y se transforma en una
     variante hostil de asalto con fuego. La variante transformada queda inmune
     al fuego de piso para que no reciba hits repetidos ni muera por quedarse
     encima."
  - "Para cualquier flecha recogible en el piso que se solape con una instancia
     de fuego de piso, conserva el pickup mientras ese fuego siga vivo. (...)
     Si el jugador recoge la flecha antes de que ese fuego termine, la recogida
     normal gana. Si el fuego termina y la flecha sigue sin recogerse en su
     area, la flecha queda carbonizada."

LO QUE SE MIDE

  1. Cuantos tics cobra un enemigo que se queda parado en la llama.
  2. La flecha, en las cuatro situaciones: recogida a tiempo, dejada, bajo dos
     campos solapados, y movida fuera del radio.

  Controles: el enemigo sin inmunidad (que muere parado) y la version que
  marca la flecha en vez de registrarla por llama (que la quema aunque otro
  campo siga vivo).

    python Tools/sim_fuego_flechas.py
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


FIRE = read('FirePatch.cs')
PICKUP = read('ArrowPickup.cs')
GOBLIN = read('GoblinAI.cs')

fallos = []
controles = []


def check(ok, msg):
    if not ok:
        fallos.append(msg)


def control(ok, msg):
    if ok:
        controles.append(msg)
    else:
        fallos.append('CONTROL SIN DIENTES: ' + msg)


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


CFIRE = limpio(FIRE)
CPICKUP = limpio(PICKUP)
CGOBLIN = limpio(GOBLIN)


# ======================================================================
# 1. Un solo impacto
# ======================================================================
print('--- el enemigo que se queda parado en la llama ---')

TIC = 0.6          # `tickInterval` del campo purpura
DANO = 3           # promedio de 2-4

def tics(con_inmunidad, segundos=6.0):
    """Cuantas veces le pega la llama a un enemigo parado encima."""
    golpes = 0
    prendido = False
    t = 0.0

    while t < segundos:
        if not (con_inmunidad and prendido):
            golpes += 1
            # El mismo tic lo prende: el dano va antes, el prendido despues.
            prendido = True

        t += TIC

    return golpes


print('     %-28s %s' % ('version', 'impactos en 6 s'))
print('     %-28s %d' % ('sin inmunidad', tics(False)))
print('     %-28s %d' % ('con inmunidad (ahora)', tics(True)))

check(tics(True) == 1,
      'el enemigo cobra %d impactos: el pedido dice "solo el primer impacto"'
      % tics(True))
control(tics(False) > 1,
        'sin la inmunidad, un enemigo parado en la llama cobra %d impactos en '
        'seis segundos y termina muriendose encima' % tics(False))

# Y en el codigo: la llama respeta `FireImmune` y el prendido lo pone.
check('hit.GetComponentInParent<FireImmune>() != null) continue;' in CFIRE,
      'la llama del piso no respeta `FireImmune`: el enemigo prendido seguiria '
      'cobrando tics')
check('FireImmune' in CGOBLIN,
      'prender al enemigo no lo vuelve inmune al fuego del piso')

# EL ORDEN: primero el dano, despues el prendido. Al reves no cobraria
# ninguno.
quema = CFIRE[CFIRE.index('private void Burn()'):]
quema = quema[:quema.index('private const float StrongImpactPassThroughThreshold')]
pos_dano = quema.index('TakeDamage')
pos_prende = quema.index('IgniteAsFireWalker')
check(pos_dano < pos_prende,
      'el enemigo se prende ANTES de cobrar el impacto: no cobraria ninguno, '
      'y el pedido dice que cobra el primero')
print('     cobra el primero y despues es inmune   OK')

# Y la inmunidad es al FUEGO, no a todo.
check('IsInvulnerable' not in CGOBLIN[CGOBLIN.index('public void IgniteAsFireWalker'):
                                      CGOBLIN.index('public void IgniteAsFireWalker') + 700],
      'prenderlo lo vuelve invulnerable a todo: el pedido dice que solo al '
      'fuego de piso')


# ======================================================================
# 2. Las flechas
# ======================================================================
print('')
print('--- la flecha tirada en el fuego ---')

RADIO = 0.55


class Llama(object):
    def __init__(self, x, vida):
        self.x = x
        self.vida = vida
        self.anotadas = []
        self.viva = True

    def paso(self, dt, flechas, todas):
        if not self.viva:
            return

        # Anota lo que esta debajo.
        for f in flechas:
            if f.viva and abs(f.x - self.x) <= RADIO and f not in self.anotadas:
                self.anotadas.append(f)

        self.vida -= dt
        if self.vida > 0:
            return

        self.viva = False
        self.quemar(todas)

    def quemar(self, todas):
        for f in self.anotadas:
            if not f.viva:
                continue                      # recogida o destruida
            if abs(f.x - self.x) > RADIO:
                continue                      # ya no esta debajo
            if any(o.viva and o is not self and abs(f.x - o.x) <= RADIO
                   for o in todas):
                continue                      # otra llama la sigue cubriendo
            f.carbonizada = True
            f.viva = False


class Marca(Llama):
    """La otra forma: marcar la flecha, y que la primera llama que se apague
    la queme."""

    def quemar(self, todas):
        for f in self.anotadas:
            if not f.viva:
                continue
            f.carbonizada = True
            f.viva = False


class Flecha(object):
    def __init__(self, x):
        self.x = x
        self.viva = True
        self.carbonizada = False

    def recoger(self):
        if not self.viva:
            return False
        self.viva = False
        return True


def escena(clase, recoge_en=None, mueve_en=None, segundos=8.0, dt=0.1):
    """Dos llamas solapadas sobre una flecha, con vidas distintas."""
    flecha = Flecha(0.3)
    llamas = [clase(0.0, 2.0), clase(0.6, 5.0)]

    t = 0.0
    while t < segundos:
        if recoge_en is not None and abs(t - recoge_en) < dt / 2:
            flecha.recoger()
        if mueve_en is not None and abs(t - mueve_en) < dt / 2:
            flecha.x = 4.0

        for l in llamas:
            l.paso(dt, [flecha], llamas)

        t += dt

    return flecha


print('     dos llamas solapadas: una se apaga a los 2 s, la otra a los 5')
print('')
print('     %-38s %s' % ('situacion', 'resultado'))

casos = (('se deja ahi', dict()),
         ('se recoge a los 3 s', dict(recoge_en=3.0)),
         ('el desparramo la saca a los 1 s', dict(mueve_en=1.0)))

for nombre, kw in casos:
    f = escena(Llama, **kw)
    estado = ('carbonizada' if f.carbonizada
              else ('recogida' if not f.viva else 'intacta en el piso'))
    print('     %-38s %s' % (nombre, estado))

dejada = escena(Llama)
recogida = escena(Llama, recoge_en=3.0)
movida = escena(Llama, mueve_en=1.0)

check(dejada.carbonizada,
      'la flecha que se queda en el fuego no se carboniza')
check(not recogida.carbonizada,
      'la flecha recogida a tiempo se carboniza igual: la recogida normal '
      'tiene que ganar')
check(not movida.carbonizada,
      'la flecha que el desparramo saco del radio se quema igual: se la '
      'quemaria por donde estuvo')

# El momento importa: con dos campos solapados, la quema es la del ULTIMO.
def momento(clase):
    flecha = Flecha(0.3)
    llamas = [clase(0.0, 2.0), clase(0.6, 5.0)]
    t = 0.0
    while t < 8.0:
        for l in llamas:
            l.paso(0.1, [flecha], llamas)
        if flecha.carbonizada:
            return t
        t += 0.1
    return None


print('')
print('     se carboniza a los %.1f s (la ultima llama se apaga a los 5.0)'
      % momento(Llama))
check(momento(Llama) >= 4.9,
      'se carboniza a los %.1f s: la quemo la primera llama en apagarse, '
      'cuando la otra todavia la cubria' % momento(Llama))
control(momento(Marca) < 4.9,
        'marcando la flecha en vez de registrarla por llama, la quema la '
        'PRIMERA que se apaga (a los %.1f s) aunque la otra siga encendida'
        % momento(Marca))

# En el codigo.
check('private readonly List<ArrowPickup> exposedArrows' in CFIRE,
      'la llama no lleva su propio registro de flechas')
check('if (BurnsWithin(at, 0f)) continue;' in CFIRE,
      'al apagarse no comprueba si otra llama sigue cubriendo la flecha')
check('live.Remove(this);' in CFIRE[CFIRE.index('private void BurnLeftoverArrows'):],
      'la llama se pregunta a si misma si sigue cubriendo la flecha: no '
      'quemaria ninguna')
check('BurnLeftoverArrows();' in CFIRE[CFIRE.index('private void Update()'):
                                       CFIRE.index('private void Update()') + 500],
      'la quema no cuelga del final de la vida de la llama')

# Y carbonizar deja de ser recogible YA.
carboniza = CPICKUP[CPICKUP.index('public void Char()'):]
carboniza = carboniza[:carboniza.index(chr(10) + '    }')]
check('col.enabled = false' in carboniza,
      'la flecha carbonizada conserva su collider: se podria recoger mientras '
      'se consume')
check('if (charred) return false;' in CPICKUP,
      '`CanCollect` no niega la flecha carbonizada')
check('Destroy(gameObject, CharSeconds)' in carboniza,
      'la flecha carbonizada no desaparece')
pos_col = carboniza.index('col.enabled = false')
pos_destroy = carboniza.index('Destroy(gameObject')
check(pos_col < pos_destroy,
      'se destruye antes de dejar de ser recogible')
print('     deja de ser recogible YA, y se consume despues   OK')

# Y vale para el fuego de cualquier color, porque es el mismo `FirePatch`.
check('TrackExposedArrows();' in CFIRE,
      'el registro no corre: ninguna flecha quedaria anotada')
print('     y vale para el fuego normal y para el purpura: es el mismo   OK')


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
