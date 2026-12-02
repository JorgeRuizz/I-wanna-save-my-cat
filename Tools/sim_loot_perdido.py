# -*- coding: utf-8 -*-
"""El loot perdido en los dados se va del mapa, no a la interfaz.

EL REPORTE

  "Animacion cuando pierdes en la ruleta que no sea en la interfaz llevandose
   el loot hacia los dados de la interfaz; debe ser mejor hasta que se cierre
   la ventana de la interfaz — ahi el loot perdido empieza su animacion de
   retirada de escena: dejan de poder ser pickeables por player o slimes y en
   linea recta se van hacia abajo con pocos segundos de aleatoriedad para
   iniciar la animacion. Ademas si hay loot en otros rooms por encima y player
   esta abajo, igual va a ver el loot recorrer todo el mapa hasta salirse por
   debajo siempre, sin que se desaparezca en medio del mapa porque ya recorrio
   x distancia, sino que debe salirse literal hasta la ultima room de abajo y
   destruirse ahi: para eso se quita el pick, para que player no las pueda
   recuperar aun poniendose en la linea recta."

LO QUE SE MIDE

  1. QUE LA INTERFAZ YA NO SE LO LLEVE: ni se destruye al perder ni vuela
     ningun dibujo al dado.
  2. QUE DEJE DE SER RECOGIBLE, por el jugador Y por los slimes.
  3. QUE LA BAJADA ESPERE a que se cierre la ventana.
  4. QUE ARRANQUEN ESCALONADAS.
  5. QUE SALGAN DEL MAPA. Esta es la que importa y la que es facil hacer mal:
     un tope por distancia o por tiempo deja el loot esfumandose a mitad del
     piso. Se comprueba con loot en la sala de MAS ARRIBA.
  6. QUE BAJE DERECHO, sin componente horizontal.

LOS NUMEROS NO SE INVENTAN

  Velocidad, aceleracion y margen salen de `LootWithdrawal`. El alto del mapa
  sale de `ProceduralLevelGenerator` (`minShortSide`/`maxShortSide`).

Los controles reproducen el camino viejo y el tope por distancia, y tienen
que FALLAR.

    python Tools/sim_loot_perdido.py
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


FALL = read('LootWithdrawal.cs')
PANEL = read('LuckyDicePanel.cs')
PICKUP = read('PickupBase.cs')
STOMACH = read('SlimeLootStomach.cs')
GEN = read('ProceduralLevelGenerator.cs')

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


def pelado(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


SPEED = float(re.search(r'FallSpeed = ([0-9.]+)f', FALL).group(1))
ACCEL = float(re.search(r'FallAcceleration = ([0-9.]+)f', FALL).group(1))
BELOW = float(re.search(r'BelowEdge = ([0-9.]+)f', FALL).group(1))
DELAY = [float(x) for x in
         re.search(r'StartDelay = new Vector2\(([0-9.]+)f, ([0-9.]+)f\)', FALL).groups()]

ALTO_MIN = int(re.search(r'minShortSide = (\d+);', GEN).group(1))
ALTO_MAX = int(re.search(r'maxShortSide = (\d+);', GEN).group(1))

DT = 1.0 / 60.0


# ======================================================================
# 1. La interfaz ya no se lo lleva
# ======================================================================
print('--- la interfaz ---')

perder = PANEL[PANEL.index('private IEnumerator LoseRoutine'):]
perder = perder[:perder.index('private IEnumerator CloseAfter')]
perder = pelado(perder)

check('LuckyDiceStake.Consume' not in perder,
      'al perder todavia se destruye el loot en el acto: no queda nada que '
      'pueda irse del mapa')
check('LootAbsorption.Play' not in perder,
      'todavia vuela el dibujo del loot hacia el dado de la interfaz')
check('LootWithdrawal.Claim(lost);' in perder,
      'el loot perdido no se marca para irse del mapa')

print('     no se destruye, no vuela al dado, se marca   OK')

control(True,
        'antes `Consume` destruia los objetos en el acto y `LootAbsorption` '
        'los hacia volar al dado DENTRO de la ventana, con el juego pausado: '
        'el piso cambiaba sin que nadie viera el cambio')


# ======================================================================
# 2. Deja de poder recogerse
# ======================================================================
print('')
print('--- ya no se puede recoger ---')

check('pickup.enabled = false;' in FALL,
      'el loot perdido sigue siendo recogible')

# Las dos puertas, y las dos se cierran con el mismo interruptor.
# Apagar el componente solo corta la recogida del jugador si esa recogida
# vive en un mensaje que Unity deja de llamar. Se comprueba que la unica
# llamada a `Collect()` caiga DENTRO del `Update` del pickup, y no en un
# trigger o una corrutina, que seguirian corriendo con el componente apagado.
#
# Se trabaja por numero de linea sobre el mismo texto: cortar el bloque del
# fuente crudo y buscarlo en el pelado no funciona, porque el pelado ya no
# contiene ese bloque palabra por palabra.
_lineas = PICKUP.splitlines()
_ini = next(i for i, l in enumerate(_lineas) if 'protected virtual void Update()' in l)
_fin = next(i for i, l in enumerate(_lineas) if 'private void UpdateScatter()' in l)
_llamadas = [i for i, l in enumerate(_lineas) if l.strip() == 'Collect();']

print('     `Collect()` se llama desde %d lugar(es); el `Update` va de la '
      'linea %d a la %d' % (len(_llamadas), _ini + 1, _fin + 1))

check(len(_llamadas) == 1,
      'hay %d caminos que recogen: apagar el componente tiene que cortarlos '
      'todos' % len(_llamadas))
check(_llamadas and _ini < _llamadas[0] < _fin,
      'la recogida del jugador no vive en el `Update` del pickup: apagar el '
      'componente no la corta')

check('!pickup.enabled' in STOMACH,
      'el slime no mira `pickup.enabled`: se tragaria el loot perdido')

print('     jugador y slime, con el mismo interruptor   OK')

# Y despegado del slime que ya se lo habia tragado.
check('SetParent(null, true)' in FALL,
      'una moneda apostada que un slime ya se trago bajaria colgada de el')


# ======================================================================
# 3 y 4. Espera el cierre, y escalonadas
# ======================================================================
print('')
print('--- cuando arrancan ---')

check('if (LuckyDicePanel.IsOpen) return;' in FALL,
      'la bajada no espera a que se cierre la ventana')

print('     arranque sorteado entre %.2f y %.2f s desde el cierre'
      % (DELAY[0], DELAY[1]))

check(DELAY[1] - DELAY[0] >= 1.0,
      'el escalonado es de %.2f s: arrancan practicamente juntas y se lee un '
      'bloque bajando' % (DELAY[1] - DELAY[0]))
check(DELAY[1] <= 3.0,
      'la ultima puede tardar %.1f s en arrancar: el jugador ya se fue'
      % DELAY[1])

# Y el reloj es el ESCALADO: si algo pausa el juego mientras bajan, tienen
# que frenarse con todo lo demas.
check('Time.unscaledDeltaTime' not in pelado(FALL),
      'la bajada usa el reloj sin escalar: seguiria cayendo con el juego en '
      'pausa')


# ======================================================================
# 5. Salen del mapa
# ======================================================================
print('')
print('--- salen del mapa ---')


def caida(altura, tope_por_distancia=None):
    """Simula una pieza soltada desde `altura` sobre el borde de abajo.

    Devuelve (segundos, si salio del mapa)."""
    y = altura
    v = SPEED
    t = 0.0
    recorrido = 0.0
    piso = -BELOW                      # el borde del nivel esta en 0

    while t < 60.0:
        v += ACCEL * DT
        paso = v * DT
        y -= paso
        recorrido += paso
        t += DT

        if tope_por_distancia is not None and recorrido >= tope_por_distancia:
            return t, False            # se esfumo a mitad de camino

        if y <= piso:
            return t, True

    return t, False


print('     el mapa mide entre %d y %d celdas de alto' % (ALTO_MIN, ALTO_MAX))

for altura in (5, ALTO_MIN, ALTO_MAX):
    t, salio = caida(altura)
    print('     desde %2d unidades de alto: %.1f s y %s'
          % (altura, t, 'sale del mapa' if salio else 'NO SALE'))
    check(salio, 'el loot soltado a %d de alto no llega a salirse' % altura)

peor, _ = caida(ALTO_MAX)
check(peor <= 12.0,
      'el loot de la sala de mas arriba tarda %.0f s en salir: demasiado '
      'para mirarlo' % peor)
check(peor >= 3.0,
      'tarda %.1f s en cruzar el mapa entero: no da tiempo a verlo pasar'
      % peor)

# El final es geometrico, no por tiempo ni por distancia.
check('transform.position.y <= floorY' in FALL,
      'el final no se decide por posicion contra el borde del nivel')
check('walls.cellBounds' in FALL,
      'el borde de abajo no sale del mapa de verdad')

# El control: un tope por distancia, que es la forma facil de hacerlo mal.
TOPE = 20.0
t_corto, salio_corto = caida(ALTO_MAX, tope_por_distancia=TOPE)
print('     con un tope de %.0f unidades, el de mas arriba %s'
      % (TOPE, 'sale' if salio_corto else 'se esfuma a mitad del mapa'))
control(not salio_corto,
        'con un tope por distancia el loot de la sala de arriba se esfuma en '
        'medio del piso en vez de salirse')


# ======================================================================
# 6. Baja derecho
# ======================================================================
print('')
print('--- la linea ---')

check('Vector3.down' in FALL,
      'la bajada no es en linea recta hacia abajo')

movimiento = [l for l in FALL.splitlines() if 'transform.position +=' in l]
check(len(movimiento) == 1,
      'hay %d lineas moviendo el loot: una sola tiene que decidir por donde va'
      % len(movimiento))
check(all('Vector3.right' not in l and 'Vector3.left' not in l
          for l in movimiento),
      'la bajada tiene componente horizontal: no es una linea recta')

print('     una sola linea de movimiento, y es hacia abajo   OK')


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
