# -*- coding: utf-8 -*-
"""El loot bajo la niebla no se recoge ni se apuesta.

EL PEDIDO

  "El loot que esta en las zonas oscuras deberia tener cierta opacidad
   reducida o algun efecto oscuro para dar la ilusion de que no se pueden
   recoger porque estan en zona bloqueada, y anadirles esa funcionalidad: que
   no se puedan recoger ni apostar en la ruleta (ni los debe detectar)."

  No habia nada implementado: `PickupBase` no mencionaba `DarkZone`. Son
  CUATRO puertas, y la segunda es la que de verdad sostiene la regla:

    1. no se recoge
    2. no lo persigue el iman      <-- si lo arrastrara afuera, seria
    3. no se apuesta ni se detecta     recogible, y la regla no valdria nada
    4. se ve apagado

LO QUE SE MIDE

  Se reproduce un objeto en el piso, una zona oscura encima, y el jugador
  caminando hasta el. Se mide si termina recogido, si el iman lo movio, si la
  mesa de apuestas lo lista, y como queda su color. Y despues se limpia la
  zona a mitad de partida, que es el caso que una bandera escrita al caer no
  cubriria.

  Controles: el comportamiento de antes (ninguna puerta), y la version con
  las tres primeras puertas pero sin la del iman.

    python Tools/sim_loot_niebla.py
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


PICKUP = read('PickupBase.cs')
STAKE = read('LuckyDiceStake.cs')
ZONE = read('DarkZone.cs')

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


# ======================================================================
# El mundo
# ======================================================================

DIM = float(re.search(r'DarkFogDim = ([0-9.]+)f', PICKUP).group(1))
ALPHA = float(re.search(r'DarkFogAlpha = ([0-9.]+)f', PICKUP).group(1))
PERIODO = float(re.search(r'DarkFogCheckSeconds = ([0-9.]+)f', PICKUP).group(1))
DT = 1 / 60.0


class Objeto(object):
    """Un pickup en el piso, con las puertas que se le pongan."""

    def __init__(self, x, zona, puertas):
        self.x = x
        self.zona = zona                  # (desde, hasta) o None
        self.puertas = puertas
        self.recogido = False
        self.oscuro = False
        self.color = (1.0, 1.0, 1.0, 1.0)
        self.reloj = 0.0

    # --- la pregunta, que es `DarkZone.ZoneAt` ---
    def bajo_niebla(self):
        if self.zona is None:
            return False
        return self.zona[0] <= self.x <= self.zona[1]

    def refrescar(self):
        """`RefreshDarkFog`: solo escribe el color CUANDO CAMBIA."""
        dark = self.bajo_niebla()
        if dark == self.oscuro:
            return
        self.oscuro = dark
        if 'color' in self.puertas:
            self.color = ((DIM, DIM, DIM, ALPHA) if dark
                          else (1.0, 1.0, 1.0, 1.0))

    def paso(self, jugador_x, iman_alcance=99.0, iman_vel=22.0):
        self.reloj -= DT
        if self.reloj <= 0.0:
            self.reloj = PERIODO
            self.refrescar()

        dist = abs(jugador_x - self.x)

        # La puerta de la recogida tapa SOLO la recogida. Modelarla pegada a
        # la del iman seria modelar el arreglo, no la alternativa: lo que se
        # quiere poder comparar es cerrar una y no la otra.
        if dist <= 0.15:
            if 'recoger' not in self.puertas or not self.oscuro:
                self.recogido = True
            return

        if dist > iman_alcance:
            return
        if 'iman' in self.puertas and self.oscuro:
            return

        paso = iman_vel * DT
        self.x += paso if jugador_x > self.x else -paso


def partida(puertas, zona=(2.0, 6.0), limpiar_en=None, segundos=4.0):
    """El jugador camina de 0 a 8; el objeto empieza en 4, dentro de la zona."""
    obj = Objeto(4.0, zona, puertas)
    jugador = 0.0
    t = 0.0

    while t < segundos:
        if limpiar_en is not None and t >= limpiar_en:
            obj.zona = None               # `DarkZone.cleared`
        jugador = min(8.0, jugador + 2.5 * DT)
        obj.paso(jugador)
        t += DT

    return obj


TODAS = ('recoger', 'iman', 'apuesta', 'color')

print('--- el jugador camina por encima del loot bajo la niebla ---')
print('')
print('     %-34s %-10s %-12s %s'
      % ('puertas', 'recogido', 'lo movio', 'color'))

for nombre, puertas in (
        ('ninguna (lo de antes)', ()),
        ('sin la del iman', ('recoger', 'apuesta', 'color')),
        ('las cuatro (ahora)', TODAS)):
    o = partida(puertas)
    movido = abs(o.x - 4.0) > 0.01
    print('     %-34s %-10s %-12s %s'
          % (nombre,
             'SI' if o.recogido else 'no',
             ('SI (%.2f)' % (o.x - 4.0)) if movido else 'no',
             'apagado' if o.color[0] < 1.0 else 'normal'))

final = partida(TODAS)
check(not final.recogido,
      'el loot bajo la niebla se sigue recogiendo')
check(abs(final.x - 4.0) < 0.01,
      'el iman sigue arrastrando el loot bajo la niebla: lo sacaria de la '
      'zona y afuera ya seria recogible')
check(final.color[0] < 1.0 and final.color[3] < 1.0,
      'el loot bajo la niebla no se ve apagado: nada avisa que no se puede '
      'agarrar')

viejo = partida(())
control(viejo.recogido,
        'sin ninguna puerta el loot se recoge igual bajo la niebla - lo de '
        'antes')

sin_iman = partida(('recoger', 'apuesta', 'color'))
control(abs(sin_iman.x - 4.0) > 0.5,
        'cerrando la recogida pero no el iman, el loot se corre %.2f hacia '
        'el jugador: termina fuera de la zona y la regla se anula sola'
        % (sin_iman.x - 4.0))


# ======================================================================
# La zona se limpia a mitad de partida
# ======================================================================
print('')
print('--- la zona se limpia a mitad de partida ---')

# El jugador se queda lejos hasta que la zona se limpia, y despues pasa.
o = Objeto(4.0, (2.0, 6.0), TODAS)
o.paso(0.0)
antes = o.oscuro
o.zona = None
for _ in range(int(PERIODO / DT) + 2):
    o.paso(0.0)
despues = o.oscuro

print('     mientras la zona esta: oscuro %s' % ('si' if antes else 'NO'))
print('     %.1f s despues de limpiarla: oscuro %s'
      % (PERIODO, 'SI' if despues else 'no'))

check(antes, 'el loot no se marca como oscuro estando dentro de la zona')
check(not despues,
      'al limpiar la zona el loot sigue bloqueado: una bandera escrita al '
      'caer no alcanza, hay que volver a preguntar')

# Y se recoge de nuevo.
o2 = partida(TODAS, limpiar_en=0.2)
check(o2.recogido,
      'con la zona limpiada el loot sigue sin poder recogerse')
check(o2.color[0] == 1.0,
      'al limpiar la zona el loot no recupera su color original')
print('     y vuelve a recogerse y a su color   OK')

# El color se escribe SOLO en el cambio. Si se repintara cuadro a cuadro,
# le pisaria la animacion a los pickups que se desvanecen solos.
cuerpo = chr(10).join(l for l in PICKUP.splitlines()
                      if not l.strip().startswith(('///', '//')))
fn = cuerpo[cuerpo.index('private void RefreshDarkFog'):]
fn = fn[:fn.index(chr(10) + '    }')]
check('if (dark == underDarkFog) return;' in fn,
      'el color se repinta todos los cuadros: le pisaria el desvanecido a la '
      'moneda que se cae al vacio')
print('     el color se escribe solo al cambiar   OK')


# ======================================================================
# Las cuatro puertas, en el codigo
# ======================================================================
print('')
print('--- las cuatro puertas estan donde tienen que estar ---')

# 1 y 2: el mismo `return`, pegado al de la pausa del loot.
# La guarda paso de leer el campo a leer la propiedad (`UnderDarkFog`, que
# refresca al preguntar). Se mide la propiedad, que es la que manda.
check('if (UnderDarkFog) return;' in cuerpo,
      'falta la puerta de la recogida y del iman en `PickupBase.Update`')
pos_pausa = cuerpo.index('if (CollectionSuspended) return;')
pos_niebla = cuerpo.index('if (UnderDarkFog) return;')
pos_dist = cuerpo.index('if (dist <= pickupDistance)')
pos_iman = cuerpo.index('bool strongMagnet =')
check(pos_pausa < pos_niebla < pos_dist < pos_iman,
      'la puerta de la niebla no esta antes de la recogida Y del iman: una '
      'de las dos se cuela')
print('     1 y 2: antes de recoger y antes del iman   OK')

# 3: la ruleta.
cuerpo_stake = chr(10).join(l for l in STAKE.splitlines()
                            if not l.strip().startswith(('///', '//')))
check('if (pickup.UnderDarkFog) return null;' in cuerpo_stake,
      'la mesa de apuestas sigue listando el loot bajo la niebla')
# Y en `Describe`, que es por donde pasa TODO: la mesa, el valor apostado y
# la previsualizacion. Si estuviera en `Gather` nomas, no cubriria lo mismo.
desc = cuerpo_stake[cuerpo_stake.index('private static Item Describe'):]
desc = desc[:desc.index('SelectedOnly')]
check('UnderDarkFog' in desc,
      'el filtro de la ruleta no esta en `Describe`: los otros caminos que '
      'pasan por ahi no quedarian cubiertos')
print('     3: `Describe` devuelve null, asi que ni se lista ni se detecta   OK')

# 4: el color, y que se lea del original guardado en `Awake`.
check('originalColors[i] = renderer.color;' in cuerpo,
      'no se guarda el color de origen: al salir de la zona no habria a que '
      'volver')
check('ApplyDarkFogTint' in cuerpo, 'falta el apagado del dibujo')
print('     4: apagado a %.0f%% de brillo y %.0f%% de alfa   OK'
      % (DIM * 100, ALPHA * 100))

# Y que la pregunta sea la compartida, no una copia.
check('DarkZone.ZoneAt(transform.position)' in cuerpo,
      'la pregunta de la zona oscura se reimplemento en vez de usar '
      '`DarkZone.ZoneAt`, que es la que ya usan la Capa de Niebla, el huevo '
      'secreto y el minimapa')
check('cleared' in ZONE and 'ZoneAt' in ZONE,
      '`DarkZone.ZoneAt` dejo de descartar las zonas limpiadas')
print('     la pregunta es `DarkZone.ZoneAt`, la de siempre   OK')

# El apagado no se ve tan fuerte como para esconderlo: si no se viera, el
# jugador no sabria que hay loot esperando a que limpie la zona.
check(DIM >= 0.3 and ALPHA >= 0.4,
      'el apagado es tan fuerte que el loot desaparece: se perderia el '
      'anzuelo de "hay algo ahi, limpia la zona"')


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
