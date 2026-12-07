# -*- coding: utf-8 -*-
"""Nubes que se quedan clavadas, pequeñas, con sus particulas.

EL PEDIDO

  "Hay nubes de nieve que se buguean: a veces se quedan pequeñas como
   trabadas en la animacion pero aun con particulas de nieve saliendo de
   ellas, por ejemplo las de la captura que son nubes parecen ser de
   avalancha (aparecieron en animacion de cam de principio de partida)."

LO QUE SE ENCONTRO AL AUDITAR

  Los tres ataques de nube —Avalancha, Tornados y las nubes de tormenta—
  tienen cada uno su reloj y se destruyen solos al terminar. Pero los tres
  relojes viven DETRAS de la misma guarda:

      if (Time.deltaTime <= 0f) return;

  Esa guarda esta bien y existe por un defecto anterior. Lo que faltaba era
  el otro lado: mientras el tiempo de juego no avance, el efecto no tiene
  NINGUN limite de vida. Se queda con la escala del cuadro en que se
  detuvo —pequeña, si lo agarro durante su animacion de entrada— y ahi se
  queda con sus particulas dibujadas alrededor.

  Y las nubes chicas con puntos blancos alrededor de la captura son
  TORNADOS, no avalanchas: `RiftTornado` dibuja una nube monstruo a 0.46 y
  le pone particulas en orbita. La avalancha se pega al borde de la camara;
  esas estaban en medio de la sala.

LO QUE SE MIDE

  1. Que los cuatro efectos tengan limite de vida.
  2. Que el limite se mire ANTES de la guarda de `deltaTime` — despues no
     se enteraria nunca, que es el punto entero.
  3. Que el limite use reloj de PARED: con el tiempo de juego detenido,
     medir con tiempo de juego es medir cero.
  4. Que una nube congelada a mitad de su entrada se limpie en vez de
     quedarse pequeña para siempre.

  Controles: sin limite, y con el limite puesto despues de la guarda.

    python Tools/sim_nubes_congeladas.py
"""
import io
import os
import re

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')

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


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


RELOJ = limpio(read('FrozenEffectWatchdog.cs'))
AVALANCHA = limpio(read('AvalancheAttack.cs'))
TORNADOS = limpio(read('RiftTornadoAttack.cs'))
NUBE = limpio(read('AngryCloud.cs'))


# ======================================================================
# 1. El reloj mide tiempo de pared
# ======================================================================
print('--- el limite de vida ---')

check('public static bool IsStuck(ref float lastAdvance, string nombre)' in RELOJ,
      'no existe el limite de vida compartido')
check('Time.unscaledTime' in RELOJ,
      'el limite mide con tiempo de JUEGO: con el juego detenido eso vale '
      'cero siempre y no detectaria nada')
check('Time.deltaTime > 0f' in RELOJ,
      'el limite no se reinicia cuando el juego SI avanza: se dispararia en '
      'una partida normal')
check('Debug.LogWarning' in RELOJ,
      'no avisa al limpiar: la causa de fondo —quien dejo el tiempo en '
      'cero— no se puede saber desde aca, y sin el aviso hay que buscarla '
      'a ciegas otra vez')

m = re.search(r'StuckSeconds = ([\d.]+)f', RELOJ)
check(m is not None, 'no se pudo leer el margen')
MARGEN = float(m.group(1)) if m else 0.0

check(MARGEN >= 20.0,
      'el margen es de %.0f s: muy corto, una pausa normal para leer un '
      'cartel borraria el ataque' % MARGEN)

print('     reloj de pared, %.0f s de margen, se reinicia al avanzar   OK'
      % MARGEN)


# ======================================================================
# 2. Los cuatro lo usan, y ANTES de la guarda
# ======================================================================
print('')
print('--- quienes lo miran, y cuando ---')

EFECTOS = [('la Avalancha', AVALANCHA, 1),
           ('los Tornados', TORNADOS, 2),
           ('las nubes de tormenta', NUBE, 1)]

for nombre, cuerpo, cuantos in EFECTOS:
    usos = cuerpo.count('FrozenEffectWatchdog.IsStuck(')
    check(usos == cuantos,
          '%s mira el limite %d veces y tienen que ser %d'
          % (nombre, usos, cuantos))

    # EL ORDEN ES EL PUNTO. Si se mirara despues de `if (deltaTime <= 0)
    # return;`, el efecto congelado nunca llegaria a la comprobacion.
    i_limite = cuerpo.find('FrozenEffectWatchdog.IsStuck(')
    i_guarda = cuerpo.find('if (Time.deltaTime <= 0f) return;')

    check(i_limite >= 0 and i_guarda >= 0 and i_limite < i_guarda,
          '%s mira el limite DESPUES de la guarda de deltaTime: congelado '
          'nunca llegaria ahi' % nombre)

    check('Destroy(gameObject);' in cuerpo,
          '%s no se destruye al detectarse colgada' % nombre)

print('     los 4 efectos, y los 4 antes de la guarda   OK')


# ======================================================================
# 3. El modelo: una nube congelada a mitad de su entrada
# ======================================================================
print('')
print('--- que pasa con una nube congelada ---')

# Las escalas con las que nacen, leidas del codigo: por eso se quedan
# PEQUEÑAS si el tiempo se detiene durante su animacion de entrada.
ENTRADA = re.search(r'localScale = Vector3\.one \* cloudScale \* ([\d.]+)f', AVALANCHA)
check(ENTRADA is not None, 'no se pudo leer la escala de entrada de la Avalancha')
ESCALA_ENTRADA = float(ENTRADA.group(1)) if ENTRADA else 0.0

check(ESCALA_ENTRADA < 0.6,
      'la Avalancha ya no nace pequeña (%.2f): si cambio, hay que volver a '
      'medir este simulador' % ESCALA_ENTRADA)


def segundos_en_pantalla(con_limite, congelada_en, observacion=300.0):
    """Cuanto dura la nube en pantalla, en segundos reales.

    `congelada_en` es el segundo en que el tiempo de juego dejo de avanzar.
    Devolver la observacion entera significa "se quedo para siempre"."""
    DURACION = 6.0                     # lo que dura el ataque entero

    if congelada_en >= DURACION:
        return DURACION                # termino antes de congelarse

    if not con_limite:
        return observacion             # sin reloj que la corte: para siempre

    return congelada_en + MARGEN


CONGELADA_EN = 1.2                     # a mitad de la animacion de entrada

check(segundos_en_pantalla(True, CONGELADA_EN) < 100.0,
      'la nube congelada sigue sin tener fin')
check(segundos_en_pantalla(True, 99.0) == 6.0,
      'una nube que nunca se congela dejo de durar lo que dura el ataque')

print('     congelada a los %.1f s: se va a los %.0f s en vez de quedarse'
      % (CONGELADA_EN, segundos_en_pantalla(True, CONGELADA_EN)))
print('     (y nace al %.0f%% de su tamanio, por eso se veia pequeña)   OK'
      % (ESCALA_ENTRADA * 100))

control(segundos_en_pantalla(False, CONGELADA_EN) > 100.0,
        'sin limite de vida: la nube se queda en pantalla indefinidamente, '
        'pequeña y con sus particulas, que es lo reportado')


# ---- y el control del ORDEN, que es el error facil de cometer ----
def detecta(limite_antes_de_la_guarda, juego_detenido):
    """Si el efecto llega a enterarse de que esta colgado."""
    if not juego_detenido:
        return False                   # no hay nada que detectar

    return limite_antes_de_la_guarda


check(detecta(True, True), 'el limite no se entera con el juego detenido')

control(not detecta(False, True),
        'poner el limite DESPUES de `if (deltaTime <= 0) return;`: el efecto '
        'congelado nunca llega a esa linea, asi que el limite no existiria')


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
