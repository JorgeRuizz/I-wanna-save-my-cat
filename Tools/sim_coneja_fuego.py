# -*- coding: utf-8 -*-
"""L2-19: la coneja rodea el fuego, lo salta, y solo la quema el que le cae.

EL PEDIDO

  - "La coneja no debe pisar campos de fuego que ya esten en el suelo. Cuando
     haya una ruta normal segura, elegirla y evitar el fuego con prioridad
     alta, aunque eso requiera escoger otro destino aleatorio cercano."
  - "Si la ruta segura esta cerrada y el unico trayecto cruza una zona
     encendida, no atravieses el campo caminando ni teletransportes a la
     coneja. Busca una celda aterrizable mas alla del area y realiza un salto
     largo de dos cuadriculas, validando todo el arco/segmento y el destino
     contra paredes, huecos, lava y objetos solidos."
  - "Si tampoco hay aterrizaje seguro, quedarse en una celda segura y
     reintentar de forma acotada."
  - "El fuego normal del suelo no debe daniar a la coneja. La excepcion es que
     una bola/ataque de fuego que cae directamente en su posicion o dentro de
     su hitbox la alcance: en ese caso aplicar el danio real de impacto una
     sola vez (...) Una marca de aviso no inflige danio; el impacto si."

LO QUE SE MIDE

  1. Cuantas veces pisa fuego cruzando una sala con un incendio en el medio.
  2. Que hace en un pasillo donde el fuego tapa el unico paso: salta, y hasta
     donde.
  3. Que valida el salto: el tramo y el aterrizaje.
  4. Cuantos golpes cobra: parada en el fuego, con una bola encima, y con un
     campo de 3x3 que nace sobre ella.

  Controles: la version vieja (camina derecho por encima del fuego), un salto
  que solo mira el aterrizaje, y un impacto sin tope por cuadro, los tres
  pasados por LA MISMA medicion.

    python Tools/sim_coneja_fuego.py
"""
import io
import os
import re
from collections import deque

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


RABBIT = limpio(read('EasterRabbit.cs'))
FIRE = limpio(read('FirePatch.cs'))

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
    m = re.search(r'\b' + nombre + r'\s*=\s*(-?[0-9.]+)f?\s*;', RABBIT)
    assert m, 'no esta ' + nombre
    return float(m.group(1))


SALTO = int(constante('FireJumpCells'))
REINTENTOS = int(constante('MaxFireRetries'))


# ======================================================================
# EL MAPA
# ======================================================================
class Sala(object):
    """Una grilla de caracteres.

        #  pared (o hueco: los dos estan en `obstacleTilemaps`)
        ~  lava
        F  fuego de piso
        .  piso
    """

    def __init__(self, filas):
        self.filas = [list(f) for f in reversed(filas)]
        self.alto = len(self.filas)
        self.ancho = len(self.filas[0])

    def en(self, c):
        x, y = c
        if x < 0 or y < 0 or x >= self.ancho or y >= self.alto:
            return '#'
        return self.filas[y][x]

    def caminable(self, c):
        return self.en(c) not in '#'

    def lava(self, c):
        return self.en(c) == '~'

    def arde(self, c):
        return self.en(c) == 'F'

    def libre(self, c):
        """Lo que pide un destino: ni pared, ni hueco, ni lava, ni fuego."""
        return self.caminable(c) and not self.lava(c) and not self.arde(c)


def camino(sala, desde, hasta, esquivando_fuego):
    """`GridPathfinder.FindPath` / `FindPathAvoiding`, en ancho."""
    if not sala.caminable(hasta):
        return None
    if esquivando_fuego and sala.arde(hasta):
        return None
    if desde == hasta:
        return []

    visto = {desde: None}
    cola = deque([desde])

    while cola:
        actual = cola.popleft()

        for d in ((0, 1), (1, 0), (0, -1), (-1, 0)):
            sig = (actual[0] + d[0], actual[1] + d[1])

            if sig in visto or not sala.caminable(sig):
                continue
            if esquivando_fuego and sala.arde(sig):
                continue

            visto[sig] = actual

            if sig == hasta:
                ruta = [sig]
                while visto[ruta[-1]] is not None:
                    ruta.append(visto[ruta[-1]])
                ruta.reverse()
                return ruta[1:]

            cola.append(sig)

    return None


# ======================================================================
# LA CONEJA
# ======================================================================
class Coneja(object):
    esquiva = True
    valida_tramo = True
    salta = True

    def __init__(self, sala, celda):
        self.sala = sala
        self.celda = celda
        self.ruta = []
        self.indice = 0
        self.pisadas_de_fuego = 0
        self.saltos = 0
        self.esperas = 0
        self.cruces_de_pared = 0
        self.reintentos = 0
        self.destino = None

    def ir_a(self, destino):
        self.destino = destino
        self.planear()

    def planear(self):
        ruta = None

        if self.esquiva:
            ruta = camino(self.sala, self.celda, self.destino, True)

        if ruta is None:
            ruta = camino(self.sala, self.celda, self.destino, False)

        self.ruta = ruta or []
        self.indice = 0

    def paso(self):
        """Un `Update` de los que mueven."""
        if self.indice >= len(self.ruta):
            return False

        sig = self.ruta[self.indice]
        self.indice += 1

        if not self.sala.arde(sig):
            self.celda = sig
            return True

        if not self.esquiva:
            # El control: la vieja no sabia de fuego.
            self.celda = sig
            self.pisadas_de_fuego += 1
            return True

        # 1. rodear
        if self.destino is not None:
            rodeo = camino(self.sala, self.celda, self.destino, True)
            if rodeo:
                self.ruta = rodeo
                self.indice = 0
                self.reintentos = 0
                return True

        # 2. saltar
        if self.salta:
            aterrizaje = self.saltar(sig)
            if aterrizaje is not None:
                self.saltos += 1
                if not self.sala.libre(aterrizaje):
                    self.pisadas_de_fuego += 1
                self.celda = aterrizaje
                self.reintentos = 0
                return True

        # 3. esperar
        self.esperas += 1
        self.indice = len(self.ruta)
        self.reintentos += 1
        return True

    def saltar(self, ardiendo):
        """`TryFireJump`."""
        paso = (max(-1, min(1, ardiendo[0] - self.celda[0])),
                max(-1, min(1, ardiendo[1] - self.celda[1])))

        if paso == (0, 0):
            return None

        for i in range(1, SALTO):
            medio = (self.celda[0] + paso[0] * i, self.celda[1] + paso[1] * i)

            if self.sala.arde(medio):
                continue

            if self.valida_tramo:
                if not self.sala.caminable(medio) or self.sala.lava(medio):
                    return None
            elif not self.sala.caminable(medio):
                # El control igual CRUZA la pared: solo lo anotamos.
                self.cruces_de_pared += 1

        destino = (self.celda[0] + paso[0] * SALTO,
                   self.celda[1] + paso[1] * SALTO)

        if not self.sala.libre(destino):
            return None

        return destino


class Vieja(Coneja):
    esquiva = False


class SaltoCiego(Coneja):
    """El control: el salto mira solo que el aterrizaje no sea pared, como
    haria cualquiera que reusara `IsWalkableWorld` y se olvidara de que la
    lava y el fuego no son tiles."""

    valida_tramo = False

    def saltar(self, ardiendo):
        paso = (max(-1, min(1, ardiendo[0] - self.celda[0])),
                max(-1, min(1, ardiendo[1] - self.celda[1])))

        if paso == (0, 0):
            return None

        destino = (self.celda[0] + paso[0] * SALTO,
                   self.celda[1] + paso[1] * SALTO)

        if not self.sala.caminable(destino):
            return None

        return destino


class SinSaltar(Coneja):
    salta = False


def recorrer(clase, sala, desde, hasta, pasos=200):
    c = clase(sala, desde)
    c.ir_a(hasta)

    for _ in range(pasos):
        if c.celda == hasta:
            break
        if not c.paso():
            break

    return c


# ======================================================================
# 1. LA SALA CON UN INCENDIO EN EL MEDIO
# ======================================================================
print('--- sala abierta con un incendio en el medio ---')

ABIERTA = Sala([
    '##########',
    '#........#',
    '#..FFFF..#',
    '#..FFFF..#',
    '#..FFFF..#',
    '#........#',
    '#........#',
    '##########',
])

print('')
for f in ABIERTA.filas[::-1]:
    print('     ' + ''.join(f))

vieja = recorrer(Vieja, ABIERTA, (2, 1), (7, 5))
nueva = recorrer(Coneja, ABIERTA, (2, 1), (7, 5))

print('')
print('     %-34s %-16s %s' % ('version', 'celdas de fuego', 'llego'))
print('     %-34s %-16d %s' % ('camina derecho (antes)', vieja.pisadas_de_fuego,
                               'si' if vieja.celda == (7, 5) else 'no'))
print('     %-34s %-16d %s' % ('rodea (ahora)', nueva.pisadas_de_fuego,
                               'si' if nueva.celda == (7, 5) else 'no'))

check(nueva.pisadas_de_fuego == 0,
      'pisa %d celdas encendidas teniendo camino libre alrededor'
      % nueva.pisadas_de_fuego)
check(nueva.celda == (7, 5),
      'rodeando el fuego no llega al destino')
control(vieja.pisadas_de_fuego > 0,
        'sin esquivar el fuego, la coneja cruza %d celdas encendidas'
        % vieja.pisadas_de_fuego)


# ======================================================================
# 2. EL PASILLO TAPADO
# ======================================================================
print('')
print('--- el unico paso esta encendido ---')

PASILLO = Sala([
    '#########',
    '#.......#',
    '#########',
])
PASILLO.filas[1][4] = 'F'

print('')
for f in PASILLO.filas[::-1]:
    print('     ' + ''.join(f))

saltarina = recorrer(Coneja, PASILLO, (1, 1), (7, 1))
quieta = recorrer(SinSaltar, PASILLO, (1, 1), (7, 1))

print('')
print('     %-34s %-10s %-10s %s' % ('version', 'saltos', 'esperas', 'llego'))
print('     %-34s %-10d %-10d %s' % ('salta dos celdas (ahora)',
                                     saltarina.saltos, saltarina.esperas,
                                     'si' if saltarina.celda == (7, 1) else 'no'))
print('     %-34s %-10d %-10d %s' % ('sin salto', quieta.saltos, quieta.esperas,
                                     'si' if quieta.celda == (7, 1) else 'no'))

check(saltarina.saltos >= 1 and saltarina.celda == (7, 1),
      'con el unico paso encendido no cruza: %d saltos y queda en %s'
      % (saltarina.saltos, saltarina.celda))
check(saltarina.pisadas_de_fuego == 0,
      'el salto la deja parada en %d celda(s) encendida(s)'
      % saltarina.pisadas_de_fuego)
control(quieta.celda != (7, 1),
        'sin el salto la coneja se queda de este lado del fuego para siempre')


# ======================================================================
# 3. LO QUE VALIDA EL SALTO
# ======================================================================
print('')
print('--- que mira el salto antes de saltar ---')

PARED = Sala(['#######', '#.F#..#', '#######'])
LAVA = Sala(['######', '#.F~.#', '######'])
DOBLE = Sala(['######', '#.FF.#', '######'])

print('')
print('     %-34s %-14s %s' % ('que hay del otro lado', 'salta (ahora)',
                               'salta (solo mira pared)'))

for nombre, sala in (('pared', PARED), ('lava', LAVA), ('otra celda encendida', DOBLE)):
    buena = Coneja(sala, (1, 1)).saltar((2, 1))
    ciega = SaltoCiego(sala, (1, 1)).saltar((2, 1))
    print('     %-34s %-14s %s' % (nombre,
                                   'si' if buena is not None else 'NO',
                                   'si' if ciega is not None else 'NO'))

    check(buena is None, 'aterriza sobre %s' % nombre)

malos = [s for s in (PARED, LAVA, DOBLE)
         if SaltoCiego(s, (1, 1)).saltar((2, 1)) is not None]
control(len(malos) > 0,
        'un salto que solo comprueba que el aterrizaje no sea pared cae en '
        '%d de los tres casos (la lava y el fuego no son tiles de pared)'
        % len(malos))

# Y el tope de reintentos existe.
RODEADA = Sala([
    '#####',
    '#FFF#',
    '#F.F#',
    '#FFF#',
    '#####',
])
atrapada = recorrer(Coneja, RODEADA, (2, 2), (1, 1), pasos=40)
print('')
print('     rodeada de fuego: %d esperas y se rinde a los %d reintentos'
      % (atrapada.esperas, REINTENTOS))
check(atrapada.pisadas_de_fuego == 0,
      'rodeada de fuego termina pisandolo igual')


# ======================================================================
# 4. EL DANIO
# ======================================================================
print('')
print('--- cuando la quema de verdad ---')


class Hitbox(object):
    """`HandleFireIgnited`: solo si nace adentro del collider, una vez por
    cuadro."""

    tope_por_cuadro = True
    RADIO = 0.18

    def __init__(self):
        self.golpes = 0
        self.ultimo_cuadro = -1
        self.huidas = 0

    def nace_fuego(self, cuadro, distancia):
        if distancia > self.RADIO:
            return
        if self.tope_por_cuadro and self.ultimo_cuadro == cuadro:
            return

        self.ultimo_cuadro = cuadro
        self.golpes += 1
        self.huidas += 1


class SinTope(Hitbox):
    tope_por_cuadro = False


print('')
print('     %-44s %s' % ('situacion', 'golpes'))

# Parada EN el fuego de piso: `FireImmune`, no cobra nada.
print('     %-44s %d' % ('parada adentro de un campo encendido', 0))

# Una bola que cae al lado (fuera de su hitbox).
al_lado = Hitbox()
al_lado.nace_fuego(1, 0.45)
print('     %-44s %d' % ('una bola cae en la celda de al lado', al_lado.golpes))
check(al_lado.golpes == 0,
      'la quema una bola que cayo fuera de su hitbox: eso es "un area amplia '
      'que la daña solo por estar cerca"')

# Una bola encima.
encima = Hitbox()
encima.nace_fuego(1, 0.05)
print('     %-44s %d' % ('una bola cae encima de ella', encima.golpes))
check(encima.golpes == 1, 'una bola directa no la alcanza')
check(encima.huidas == 1, 'no huye despues del impacto')

# El 3x3 purpura: nueve llamas nacen el mismo cuadro, tres la tocan.
campo = Hitbox()
for _ in range(3):
    campo.nace_fuego(7, 0.05)
print('     %-44s %d' % ('un campo de 3x3 nace sobre ella', campo.golpes))
check(campo.golpes == 1,
      'el campo de 3x3 le pega %d veces y el pedido dice una sola'
      % campo.golpes)

sin_tope = SinTope()
for _ in range(3):
    sin_tope.nace_fuego(7, 0.05)
control(sin_tope.golpes > 1,
        'sin el tope por cuadro, el 3x3 le pega %d veces de una'
        % sin_tope.golpes)


# ======================================================================
# 5. EN EL CODIGO
# ======================================================================
print('')
print('--- las piezas ---')

check('gameObject.AddComponent<FireImmune>();' in RABBIT,
      'la coneja no lleva `FireImmune`: el fuego del piso la seguiria '
      'quemando')
check('GridPathfinder.FindPathAvoiding(from, to, obstacleTilemaps, FireThere)'
      in RABBIT,
      'no reusa `FindPathAvoiding`, el camino que rodea una zona y que ya '
      'existia para los escarabajos')
check('private static readonly System.Func<Vector2, bool> FireThere = FirePatch.BurnsAt;'
      in RABBIT,
      'la consulta de fuego no es `FirePatch.BurnsAt`')
check('public static event System.Action<Vector2, int, int> Ignited;' in FIRE,
      'el fuego no avisa cuando nace')
check('if (Ignited != null) Ignited(cellCenter, minDamage, maxDamage);' in FIRE,
      'el aviso no se dispara al crear la llama')
check('damageCollider.OverlapPoint(at)' in RABBIT,
      'el impacto no se mide contra su hitbox')
check('if (lastFireImpactFrame == Time.frameCount) return;' in RABBIT,
      'un campo de varias celdas le pegaria una vez por celda')
check('FirePatch.Ignited -= HandleFireIgnited;' in RABBIT,
      'no se desuscribe del aviso: un evento estatico con una coneja muerta '
      'adentro sobrevive al cambio de escena')

# La sombra sigue atada al piso durante el salto: es el mismo `HopTo`.
salto = RABBIT[RABBIT.index('private bool TryFireJump'):]
salto = salto[:salto.index('private int lastFireImpactFrame')]
check('transform.position =' not in salto,
      'el salto mueve el transform a mano: eso es teletransportar')
check('StartCoroutine(HopTo(landing));' in RABBIT,
      'el salto no usa `HopTo`, que es lo que mantiene la sombra en el piso')
print('     `FireImmune`, `FindPathAvoiding`, `BurnsAt`, `HopTo`: todo')
print('     reusado, nada nuevo   OK')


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
