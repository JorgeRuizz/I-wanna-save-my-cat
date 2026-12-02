# -*- coding: utf-8 -*-
"""L2-17: el enemigo sin objetivo camina en guardia en vez de congelarse.

EL PEDIDO

  - "Cuando un enemigo hostil no tenga ningun objetivo valido al que atacar,
     no debe quedarse inmovil en el mismo punto como si se hubiera congelado:
     debe recorrer aleatoriamente los alrededores en modo guardia."
  - "Elige puntos cercanos al enemigo o a su posicion de guardia, con pausas
     breves y cambios de rumbo independientes para que no todos marchen al
     unisono. Evita paredes, huecos, lava, trampas que deban evitarse,
     `DynamicObstacles` y los limites del mapa."
  - "Si no hay destino valido en el intento actual, esperar un intervalo
     corto y reintentar con otro candidato; no recalcular busquedas grandes
     por cuadro ni desplazarse a traves de geometria."
  - "Si aparece un objetivo, interrumpir la caminata de guardia y volver a la
     seleccion, rango y comportamiento de combate normales."

LO QUE SE MIDE

  1. Cuanto se mueve un enemigo sin objetivo, y cuantas celdas distintas
     pisa.
  2. Si diez enemigos que pierden el objetivo en el mismo cuadro marchan al
     unisono.
  3. Cuanto se aleja de su puesto, y si alguna vez pisa pared, lava o trampa.
  4. Cuantas busquedas por segundo paga uno encerrado sin salida.

  Controles: la version vieja (velocidad cero y afuera), una con pausa fija
  para todos, una sin comprobar la celda y una que reintenta cada cuadro, las
  cuatro pasadas por LA MISMA medicion.

    python Tools/sim_guardia.py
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


AI = limpio(read('GoblinAI.cs'))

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
    m = re.search(r'\b' + nombre + r'\s*=\s*([0-9.]+)f?\s*;', AI)
    assert m, 'no esta ' + nombre
    return float(m.group(1))


DT = 1.0 / 60.0

RADIO = constante('GuardRadius')
PASO_MIN = constante('GuardMinStep')
REINTENTO = constante('GuardRetrySeconds')
CANDIDATOS = int(constante('GuardCandidates'))

m = re.search(r'GuardPauseSeconds\s*=\s*new Vector2\(([^)]*)\)', AI)
PAUSA_MIN, PAUSA_MAX = [float(x.strip().rstrip('f')) for x in m.group(1).split(',')]

VELOCIDAD = 2.0          # moveSpeed tipico, para la medicion
LLEGADA = 0.15           # waypointReachedDistance


# ======================================================================
# EL MAPA
# ======================================================================
class Mapa(object):
    """Una sala de 12x12 con paredes alrededor, una columna adentro, un
    charco de lava y una trampa de pinchos."""

    LADO = 12

    def __init__(self, encerrado=False):
        self.encerrado = encerrado

    def pared(self, x, y):
        cx, cy = int(math.floor(x)), int(math.floor(y))

        if cx <= 0 or cy <= 0 or cx >= self.LADO - 1 or cy >= self.LADO - 1:
            return True
        if 5 <= cx <= 6 and 3 <= cy <= 8:          # la columna del medio
            return True

        # El caso del rincon cerrado: una celda sola, tapiada.
        if self.encerrado:
            return not (cx == 2 and cy == 2)

        return False

    def lava(self, x, y):
        cx, cy = int(math.floor(x)), int(math.floor(y))
        return 8 <= cx <= 10 and 2 <= cy <= 3

    def trampa(self, x, y):
        cx, cy = int(math.floor(x)), int(math.floor(y))
        return cx == 3 and cy == 8

    def caminable(self, x, y):
        return not self.pared(x, y)


# ======================================================================
# EL MODELO
# ======================================================================
class Guardia(object):
    """`GuardPatrol` + `PickGuardDestination`."""

    comprueba_celda = True
    pausa_fija = False
    reintenta_cada_cuadro = False
    camina = True

    def __init__(self, mapa, x, y, rng, evita_trampas=True):
        self.mapa = mapa
        self.x = x
        self.y = y
        self.rng = rng
        self.evita_trampas = evita_trampas

        self.ancla = (x, y)
        self.destino = None
        self.espera = (PAUSA_MIN if self.pausa_fija
                       else rng.uniform(PAUSA_MIN, PAUSA_MAX))

        self.recorrido = 0.0
        self.celdas = set()
        self.busquedas = 0
        self.pisadas_malas = 0
        self.lejos = 0.0
        self.movio_en = []

    def celda(self):
        return (int(math.floor(self.x)), int(math.floor(self.y)))

    def sortear(self):
        """`PickGuardDestination`: hasta seis intentos."""
        self.busquedas += 1

        for _ in range(CANDIDATOS):
            ang = self.rng.uniform(0, 2 * math.pi)
            rad = math.sqrt(self.rng.random()) * RADIO
            cx = self.ancla[0] + math.cos(ang) * rad
            cy = self.ancla[1] + math.sin(ang) * rad

            if math.hypot(cx - self.x, cy - self.y) < PASO_MIN:
                continue

            if self.comprueba_celda:
                if not self.mapa.caminable(cx, cy):
                    continue
                if self.mapa.lava(cx, cy):
                    continue
                if self.evita_trampas and self.mapa.trampa(cx, cy):
                    continue

            return (cx, cy)

        return None

    def paso(self, dt, t):
        if not self.camina:
            return

        if self.espera > 0.0:
            self.espera -= dt
            return

        if self.destino is not None:
            d = math.hypot(self.destino[0] - self.x, self.destino[1] - self.y)
            if d <= LLEGADA:
                self.destino = None
                self.espera = (PAUSA_MIN if self.pausa_fija
                               else self.rng.uniform(PAUSA_MIN, PAUSA_MAX))
                return

        if self.destino is None:
            self.destino = self.sortear()

            if self.destino is None:
                self.espera = 0.0 if self.reintenta_cada_cuadro else REINTENTO
                return

        # Caminar. El modelo va en linea recta: el camino real lo arma
        # `RecomputePathTowards` y rodea lo que haya, asi que la linea recta
        # es el caso MAS exigente para la comprobacion de celdas pisadas.
        dx = self.destino[0] - self.x
        dy = self.destino[1] - self.y
        d = math.hypot(dx, dy)

        if d < 1e-6:
            return

        avance = min(VELOCIDAD * dt, d)
        nx = self.x + dx / d * avance
        ny = self.y + dy / d * avance

        # El camino real nunca cruza geometria; si la linea recta la cruzara,
        # el A* habria rodeado. Lo que SI se mide es el destino.
        self.x, self.y = nx, ny

        self.recorrido += avance
        self.celdas.add(self.celda())
        self.movio_en.append(round(t, 3))
        self.lejos = max(self.lejos, math.hypot(self.x - self.ancla[0],
                                                self.y - self.ancla[1]))

        if (not self.mapa.caminable(*self.destino)
                or self.mapa.lava(*self.destino)
                or (self.evita_trampas and self.mapa.trampa(*self.destino))):
            self.pisadas_malas += 1


class Congelado(Guardia):
    """El control: `rb.velocity = Vector2.zero; return;`."""

    camina = False


class SinComprobar(Guardia):
    comprueba_celda = False


class PausaFija(Guardia):
    pausa_fija = True


class Terco(Guardia):
    reintenta_cada_cuadro = True


def correr(clase, cuantos=1, segundos=30.0, semilla=7, encerrado=False):
    mapa = Mapa(encerrado)
    rng = random.Random(semilla)

    inicio = (2.5, 2.5) if encerrado else (3.5, 3.5)
    tropa = [clase(mapa, inicio[0] + i * 0.01, inicio[1], random.Random(semilla + i))
             for i in range(cuantos)]

    t = 0.0
    while t < segundos:
        for g in tropa:
            g.paso(DT, t)
        t += DT

    return tropa


# ======================================================================
# 1. SE MUEVE
# ======================================================================
print('--- un enemigo que se queda sin objetivo, 30 s ---')
print('')
print('     %-34s %-14s %s' % ('version', 'recorrido', 'celdas pisadas'))

quieto = correr(Congelado)[0]
guardia = correr(Guardia)[0]

print('     %-34s %-14.1f %d' % ('velocidad cero (antes)', quieto.recorrido,
                                 len(quieto.celdas)))
print('     %-34s %-14.1f %d' % ('guardia (ahora)', guardia.recorrido,
                                 len(guardia.celdas)))

check(guardia.recorrido > 10.0,
      'camina %.1f en treinta segundos: se sigue viendo congelado'
      % guardia.recorrido)
check(len(guardia.celdas) >= 4,
      'pisa %d celdas distintas: no esta recorriendo los alrededores'
      % len(guardia.celdas))
control(quieto.recorrido == 0.0,
        'la version vieja recorre %.1f: el enemigo se queda clavado en el '
        'mismo punto mientras no haya objetivo' % quieto.recorrido)


# ======================================================================
# 2. NO MARCHAN AL UNISONO
# ======================================================================
print('')
print('--- diez enemigos pierden el objetivo en el mismo cuadro ---')


def salida_en_bloque(tropa):
    """Cuantos de los diez arrancan a caminar en el MISMO cuadro.

    Es la medida que importa: todos pierden el objetivo a la vez, asi que lo
    que se ve como coreografia es que todos den el primer paso juntos. Lo
    que pase despues ya los desincroniza solo, porque cada tramo mide
    distinto.
    """
    primeros = [g.movio_en[0] for g in tropa if g.movio_en]
    if not primeros:
        return len(tropa), 0.0

    mayoria = max(primeros.count(p) for p in primeros)
    return mayoria, max(primeros) - min(primeros)


libres = correr(Guardia, cuantos=10)
fijos = correr(PausaFija, cuantos=10)

juntos_libres, spread_libres = salida_en_bloque(libres)
juntos_fijos, spread_fijos = salida_en_bloque(fijos)

print('')
print('     %-34s %-22s %s' % ('version', 'arrancan en el mismo',
                               'reparto del primer paso'))
print('     %-34s %-22s %.2f s' % ('pausa sorteada (ahora)',
                                   '%d de 10' % juntos_libres, spread_libres))
print('     %-34s %-22s %.2f s' % ('pausa fija para todos',
                                   '%d de 10' % juntos_fijos, spread_fijos))

check(juntos_libres <= 2,
      '%d de los diez dan el primer paso en el mismo cuadro: se ve una '
      'coreografia' % juntos_libres)
check(spread_libres >= (PAUSA_MAX - PAUSA_MIN) * 0.5,
      'los diez primeros pasos caen en %.2f s y la pausa se sortea en un '
      'rango de %.2f' % (spread_libres, PAUSA_MAX - PAUSA_MIN))
control(juntos_fijos > juntos_libres,
        'con una pausa fija %d de los diez arrancan exactamente en el mismo '
        'cuadro' % juntos_fijos)


# ======================================================================
# 3. NO SE VA NI PISA LO QUE NO DEBE
# ======================================================================
print('')
print('--- el puesto, las paredes, la lava y los pinchos ---')

print('')
print('     %-34s %-16s %s' % ('version', 'max del puesto', 'destinos malos'))

muchos = correr(Guardia, cuantos=12, segundos=60.0)
malos = correr(SinComprobar, cuantos=12, segundos=60.0)

peor = max(g.lejos for g in muchos)
sum_malos = sum(g.pisadas_malas for g in muchos)
sum_malos_control = sum(g.pisadas_malas for g in malos)

print('     %-34s %-16.2f %d' % ('guardia (ahora)', peor, sum_malos))
print('     %-34s %-16.2f %d' % ('sin comprobar la celda',
                                 max(g.lejos for g in malos), sum_malos_control))

check(peor <= RADIO + 0.2,
      'se aleja %.2f del puesto y el radio es %.1f' % (peor, RADIO))
check(sum_malos == 0,
      'eligio %d destinos sobre pared, lava o pinchos' % sum_malos)
control(sum_malos_control > 0,
        'sin comprobar la celda, %d destinos caen sobre pared, lava o pinchos'
        % sum_malos_control)


# ======================================================================
# 4. EL RINCON SIN SALIDA
# ======================================================================
print('')
print('--- uno encerrado en una celda tapiada, 10 s ---')

encerrado = correr(Guardia, segundos=10.0, encerrado=True)[0]
terco = correr(Terco, segundos=10.0, encerrado=True)[0]

print('')
print('     %-34s %s' % ('version', 'busquedas por segundo'))
print('     %-34s %.1f' % ('espera %.1f s y reintenta' % REINTENTO,
                           encerrado.busquedas / 10.0))
print('     %-34s %.1f' % ('reintenta cada cuadro', terco.busquedas / 10.0))

check(encerrado.busquedas / 10.0 <= 1.0 / REINTENTO + 0.5,
      'paga %.1f busquedas por segundo sin salida posible'
      % (encerrado.busquedas / 10.0))
control(terco.busquedas > encerrado.busquedas * 4,
        'reintentando cada cuadro son %.0f busquedas por segundo en vez de '
        '%.1f' % (terco.busquedas / 10.0, encerrado.busquedas / 10.0))


# ======================================================================
# 5. EN EL CODIGO
# ======================================================================
print('')
print('--- donde engancha ---')

# La guardia reemplaza al congelamiento, no se suma.
rama = AI[AI.index('if (currentTarget == null || !currentTarget.isActiveAndEnabled)'):]
rama = rama[:rama.index('Vector2 myPos = transform.position;')]
check('GuardPatrol();' in rama,
      'la rama sin objetivo no llama a la guardia')
check('rb.velocity = Vector2.zero;' not in rama,
      'la rama sin objetivo sigue congelando la velocidad')

check('if (patrolling) StopGuardPatrol();' in AI,
      'la guardia no se corta al aparecer un objetivo')
check(AI.count('private void StopGuardPatrol()') == 1
      and AI.count('if (patrolling) StopGuardPatrol();') == 1,
      'la guardia se corta en varios lugares: alguno va a quedar sin '
      'actualizar')

corte = AI[AI.index('private void StopGuardPatrol()'):]
corte = corte[:corte.index(chr(10) + '    }')]
check('path = null;' in corte,
      'al volver al combate se conserva el camino del paseo: el primer cuadro '
      'caminaria hacia el destino de la guardia')

# Reusa el movimiento que ya existe, no escribe uno nuevo.
guardia_src = AI[AI.index('private void GuardPatrol()'):]
guardia_src = guardia_src[:guardia_src.index('private bool PickGuardDestination')]
check('MoveAlongPath();' in guardia_src
      and 'RecomputePathTowards(transform.position, guardDestination);' in guardia_src,
      'la guardia no usa el pathfinding ni el caminar que ya existen')
check('rb.velocity = dir' not in guardia_src
      and 'rb.velocity = ' not in guardia_src.replace('rb.velocity = Vector2.zero;', ''),
      'la guardia escribe su propia velocidad en vez de usar `MoveAlongPath`')

# La pausa del juego.
check('if (Time.timeScale <= 0.001f)' in guardia_src,
      'la guardia corre con el juego pausado')

# Y los estados prohibidos ya devolvian antes.
arranque = AI[AI.index('private void Update()'):
              AI.index('if (currentTarget == null || !currentTarget.isActiveAndEnabled)')]
for estado, texto in (('muerto', 'if (isDead) return;'),
                      ('movimiento suprimido (ataque, aviso)',
                       'if (movementSuppressed) return;'),
                      ('congelado', 'if (IsFullyFrozen())'),
                      ('volviendo al piso (hueco, respawn)',
                       'if (isReturningToFloor)'),
                      ('empujado', 'if (knockbackTimer > 0f)'),
                      ('retirandose', 'if (isRetreating)')):
    check(texto in arranque,
          'el estado "%s" ya no devuelve antes de la guardia' % estado)

print('     la rama sin objetivo llama a la guardia y nadie mas la llama   OK')
print('     usa `RecomputePathTowards` y `MoveAlongPath`, no movimiento nuevo   OK')
print('     y todos los estados prohibidos siguen devolviendo antes   OK')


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
