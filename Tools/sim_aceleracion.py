# -*- coding: utf-8 -*-
"""La aceleracion del jugador: cuanto tarda en alcanzar su velocidad maxima.

EL PEDIDO

  "Hay que implementar aceleracion y velocidad maxima en el player: velocidad
   maxima ya lo tiene y es mejorable en tienda, lo nuevo es la aceleracion,
   cuanto tarda player en alcanzar la velocidad maxima para que se sienta mas
   natural el movimiento. Esta aceleracion sera mejorable tambien pero con la
   misma habilidad mejorada de velocidad, cada nivel de velocidad aumenta un
   poquito tambien en proporcion la aceleracion, asi en un nivel 5 player
   alcanza muy rapido la velocidad maxima - Pero que se note siempre la
   aceleracion, que no sea muy rapida instantanea, sino que aun en nivel 5 se
   alcance a percibir el player acelerando hasta el tope."

LO QUE SE ENCONTRO AL AUDITAR

  NO HABIA RAMPA: `rb.velocity = desired` fijaba la velocidad de un cuadro al
  otro, y el comentario lo decia explicito ("la velocidad se fija de una: el
  control responde al instante, que es como se jugo siempre").

  PERO EL MECANISMO SI EXISTIA, tres lineas mas abajo: el campo de nieve ya
  acercaba la velocidad a la deseada con `Vector2.MoveTowards` y un empuje en
  unidades por segundo al cuadrado. La rampa del piso normal es ese mismo
  mecanismo con el empuje calculado a partir de un TIEMPO.

  Y GUARDAR EL TIEMPO EN VEZ DEL EMPUJE es lo que hace que la mejora de
  velocidad mejore tambien la aceleracion: con un empuje fijo, mas velocidad
  maxima seria mas camino que cubrir con el mismo empuje, o sea una rampa MAS
  LARGA — justo lo contrario de lo pedido.

    python Tools/sim_aceleracion.py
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


JUGADOR = limpio(read('PlayerController.cs'))
TIENDA = limpio(read('Shop.cs'))
FEEDBACK = limpio(read('HitFeedback.cs'))
ESCENA = io.open(os.path.join(RAIZ, 'Assets', 'Scenes', 'SampleScene.unity'),
                 encoding='utf-8', errors='replace').read()


def num(src, campo, archivo='?'):
    m = re.search(campo + r'\s*=\s*(-?[0-9.]+)f?\s*;', src)
    if m is None:
        fallos.append('no se encontro %s en %s' % (campo, archivo))
        return 0.0
    return float(m.group(1))


def de_la_escena(campo):
    """El valor serializado, que es el que manda sobre el default del codigo."""
    vals = re.findall(r'(?m)^\s*' + re.escape(campo) + r': ([0-9.-]+)$', ESCENA)
    if not vals:
        return None
    return float(vals[0])


# ======================================================================
# 0. Las medidas, de donde salen
# ======================================================================
print('--- 0. las medidas del juego ---')

# EL PASO DE FISICA. La rampa corre en `FixedUpdate`, asi que el tiempo real
# avanza de a saltos de este tamanio.
tm = io.open(os.path.join(RAIZ, 'ProjectSettings', 'TimeManager.asset'),
             encoding='utf-8', errors='replace').read()
PASO = float(re.search(r'Fixed Timestep: ([0-9.]+)', tm).group(1))

# LA VELOCIDAD BASE sale de la ESCENA y no del codigo: el jugador esta puesto
# en SampleScene, asi que su valor serializado le gana al default.
BASE = de_la_escena('moveSpeed')
check(BASE is not None, 'no se pudo leer la velocidad del jugador de la escena')
BASE = BASE if BASE else 5.0

POR_NIVEL = num(TIENDA, 'private float moveSpeedIncrease', 'Shop.cs')
NIVELES = int(num(TIENDA, 'private int maxUpgradeLevel', 'Shop.cs'))

NIEVE_MAX = de_la_escena('iceAccelerationMax') or num(JUGADOR, 'private float iceAccelerationMax')
DESTELLO = num(FEEDBACK, 'private float flashDuration', 'HitFeedback.cs')

RAMPA0 = num(JUGADOR, 'private float rampSecondsAtLevelZero', 'PlayerController.cs')
FACTOR = num(JUGADOR, 'private float rampSecondsFactorPerSpeedLevel', 'PlayerController.cs')
PISO = num(JUGADOR, 'private float rampSecondsFloor', 'PlayerController.cs')

print('     paso de fisica: %.3f s   (%d pasos por segundo)' % (PASO, round(1 / PASO)))
print('     velocidad base (de la escena): %.1f u/s' % BASE)
print('     la tienda suma %.2f por nivel, hasta %d niveles -> tope %.1f u/s'
      % (POR_NIVEL, NIVELES, BASE + POR_NIVEL * NIVELES))
print('     empuje maximo de la nieve: %.0f u/s2' % NIEVE_MAX)
print('     duracion que el juego ya trata como "breve pero se ve": %.2f s '
      '(el destello de golpe)' % DESTELLO)


# ======================================================================
# 1. El modelo: la rampa, paso de fisica por paso de fisica
# ======================================================================
def velocidad_maxima(nivel):
    return BASE + POR_NIVEL * nivel


def segundos_de_rampa(nivel, rampa0=None, factor=None, piso=None):
    """`PlayerController.CurrentRampSeconds`."""
    rampa0 = RAMPA0 if rampa0 is None else rampa0
    factor = FACTOR if factor is None else factor
    piso = PISO if piso is None else piso

    return max(piso, rampa0 * (factor ** nivel))


def correr(nivel, empuje_fijo=None, desde=0.0, **kw):
    """Integra `Mathf.MoveTowards` como lo hace el juego.

    Devuelve (segundos hasta el 99% del tope, pasos, distancia recorrida,
    empuje en u/s2).
    """
    tope = velocidad_maxima(nivel)

    if empuje_fijo is not None:
        empuje = empuje_fijo
    else:
        empuje = tope / segundos_de_rampa(nivel, **kw)

    v = desde
    t = 0.0
    dist = 0.0
    pasos = 0

    # Tope de seguridad: 5 segundos de fisica.
    while v < tope * 0.99 and pasos < int(5 / PASO):
        v = min(tope, v + empuje * PASO)
        dist += v * PASO
        t += PASO
        pasos += 1

    return t, pasos, dist, empuje


print('')
print('--- 1. la rampa nivel por nivel ---')
print('     %-6s %-9s %-9s %-7s %-11s %s'
      % ('nivel', 'tope u/s', 'rampa s', 'pasos', 'empuje u/s2', 'se pierde'))

filas = []
for nivel in range(NIVELES + 1):
    t, pasos, dist, empuje = correr(nivel)
    tope = velocidad_maxima(nivel)

    # LO QUE SE PIERDE contra la velocidad instantanea de antes: en el mismo
    # tiempo, antes se recorria `tope * t`. La diferencia es el costo de la
    # rampa, en celdas (una celda es una unidad de mundo).
    perdido = tope * t - dist

    filas.append((nivel, tope, segundos_de_rampa(nivel), pasos, empuje, perdido))
    if nivel <= 6 or nivel == NIVELES:
        print('     %-6d %-9.1f %-9.3f %-7d %-11.1f %.2f celdas'
              % (nivel, tope, segundos_de_rampa(nivel), pasos, empuje, perdido))

SEG = [f[2] for f in filas]
EMPUJES = [f[4] for f in filas]
PERDIDO = [f[5] for f in filas]
PASOS = [f[3] for f in filas]


# ======================================================================
# 2. Lo que el pedido exige
# ======================================================================
print('')
print('--- 2. lo que el pedido exige ---')

# (a) LA RAMPA SE ACORTA CON CADA NIVEL, y nunca al reves.
check(all(SEG[i] >= SEG[i + 1] - 1e-9 for i in range(len(SEG) - 1)),
      'la rampa se alarga en algun nivel: comprar velocidad tiene que '
      'acortarla, no estirarla')

# (b) Y LA ACELERACION SUBE EN TODOS, incluso cuando el tiempo ya toco su piso:
# la velocidad maxima sigue creciendo y hay que cubrirla en el mismo rato. Eso
# es "cada nivel aumenta un poquito tambien en proporcion la aceleracion".
check(all(EMPUJES[i] < EMPUJES[i + 1] - 1e-9 for i in range(len(EMPUJES) - 1)),
      'hay niveles donde la aceleracion no sube: el pedido dice que cada nivel '
      'de velocidad la aumenta')

print('     la rampa se acorta y la aceleracion sube en los %d niveles   ok'
      % NIVELES)

# (c) EN EL NIVEL 0 SE TIENE QUE SENTIR. Banda: por encima de la duracion que
# el juego ya considera "breve pero se ve", y por debajo de lo que costaria
# mas de una celda de camino.
check(SEG[0] >= DESTELLO,
      'la rampa del nivel 0 (%.3f s) es mas corta que lo que el juego ya trata '
      'como apenas visible (%.2f s): no se sentiria el arranque' % (SEG[0], DESTELLO))
check(PERDIDO[0] <= 1.0,
      'la rampa del nivel 0 cuesta %.2f celdas de camino: mas de una celda ya '
      'cambia si un golpe te alcanza o no' % PERDIDO[0])
print('     nivel 0: %.3f s y %.2f celdas de costo   ok' % (SEG[0], PERDIDO[0]))

# (d) EN EL NIVEL 5 TIENE QUE SER "MUY RAPIDO": al menos un 40% mas corta.
check(SEG[5] <= SEG[0] * 0.6,
      'en el nivel 5 la rampa (%.3f s) no es mucho mas corta que la del nivel 0 '
      '(%.3f s)' % (SEG[5], SEG[0]))
print('     nivel 5: %.3f s, un %.0f%% mas corta que el nivel 0   ok'
      % (SEG[5], (1 - SEG[5] / SEG[0]) * 100))

# (e) PERO SIEMPRE PERCEPTIBLE. Dos medidas distintas de lo mismo:
#     - pasos de fisica, que es lo que de verdad dibuja la rampa;
#     - cuadros a 30 fps, la peor maquina que se mide en este proyecto.
PASOS_MIN = 6
CUADROS_MIN = 4
peor = min(SEG)
cuadros30 = peor * 30

check(min(PASOS) >= PASOS_MIN,
      'en el nivel mas alto la rampa dura %d pasos de fisica: con menos de %d '
      'el arranque es un salto y el pedido dice que "aun en nivel 5 se alcance '
      'a percibir"' % (min(PASOS), PASOS_MIN))
check(cuadros30 >= CUADROS_MIN,
      'en el nivel mas alto la rampa dura %.1f cuadros a 30 fps: con menos de '
      '%d no se dibuja' % (cuadros30, CUADROS_MIN))
check(PERDIDO[-1] >= 0.25,
      'en el nivel mas alto la rampa solo cuesta %.2f celdas: por debajo de un '
      'cuarto de celda el jugador no puede verla' % PERDIDO[-1])

print('     nivel %d (el tope): %.3f s = %d pasos de fisica, %.1f cuadros a 30 '
      'fps, %.2f celdas   ok' % (NIVELES, peor, min(PASOS), cuadros30, PERDIDO[-1]))

# (f) LA NIEVE SIGUE SIENDO LA TORPE. Si el empuje del piso normal cayera por
# debajo del de la nieve, la nieve pasaria a ser el piso agil.
check(min(EMPUJES) > NIEVE_MAX,
      'el empuje del piso normal (%.1f en el nivel 0) no supera al maximo de la '
      'nieve (%.0f): la nieve dejaria de sentirse mas torpe que el piso seco'
      % (min(EMPUJES), NIEVE_MAX))
print('     el piso normal empuja %.1f y la nieve como mucho %.0f: la nieve '
      'sigue siendo la torpe   ok' % (min(EMPUJES), NIEVE_MAX))


# ======================================================================
# 3. El cableado
# ======================================================================
print('')
print('--- 3. donde entra ---')

check('rb.velocity = WalkVelocityWithRamp(desired);' in JUGADOR,
      'el piso normal no pasa por la rampa')
check('rb.velocity = desired;' not in JUGADOR,
      'quedo algun camino que fija la velocidad de una, sin rampa')

rampa = JUGADOR[JUGADOR.find('private Vector2 WalkVelocityWithRamp'):]
rampa = rampa[:rampa.find('public float CurrentRampSeconds')]

check('Mathf.MoveTowards(rb.velocity.magnitude, target' in rampa,
      'la rampa no mide sobre la velocidad que el cuerpo ya lleva: con un '
      'campo propio habria que sincronizarlo despues de cada empujon, dash, '
      'arrastre y paso de cuadricula')
check('if (target < 0.0001f) return Vector2.zero;' in rampa,
      'soltar la tecla ya no frena en seco: la frenada con inercia no se pidio '
      'y cambia donde queda parado el mago en el borde de un hueco')

segundos = JUGADOR[JUGADOR.find('public float CurrentRampSeconds'):]
segundos = segundos[:segundos.find('private void UpdateBookReadingReturn')]

check('PlayerProgress.MoveSpeedPurchases' in segundos,
      'la rampa no sale de los niveles COMPRADOS')
check('moveSpeed' not in segundos,
      'la rampa se mide sobre la velocidad actual: el gato la sube por un rato '
      '(`LuckyCatBuff`) y la donacion la baja, asi que un buff temporal '
      'mejoraria una aceleracion que el jugador no compro')

# LA NIEVE NO SE TOCO.
check('Mathf.Lerp(iceAccelerationMax, iceAccelerationMin, slip)' in JUGADOR,
      'se toco el empuje de la nieve, que no se pidio')

# Y LA CUADRICULA TAMPOCO: ahi el paso tiene su propio tiempo.
i_rejas = JUGADOR.find('if (GridMovementMode.OnRails && GridRails.Ready)')
i_rampa = JUGADOR.find('rb.velocity = WalkVelocityWithRamp(desired);')
check(0 < i_rejas < i_rampa,
      'la rampa se metio antes del modo cuadricula: ahi cada paso va de centro '
      'a centro con su propio tiempo, y una rampa encima descuadraria los '
      'limites de cada paso')
print('     la rampa solo toca el piso normal: ni la nieve ni la cuadricula   ok')


# ---- el modelo: el gato no toca la rampa ----
print('')
GATO = 2.0   # lo que suma el gato, de ejemplo

t_sin, _, _, empuje_sin = correr(0)
tope_con = velocidad_maxima(0) + GATO
empuje_con = tope_con / segundos_de_rampa(0)

print('     con el gato encima (+%.0f u/s): la rampa sigue durando %.3f s y el '
      'empuje sube de %.1f a %.1f' % (GATO, segundos_de_rampa(0), empuje_sin, empuje_con))

# La duracion no puede depender de la velocidad: lo que la fija es el nivel, y
# el gato no compra niveles. Lo que SI tiene que cambiar es el empuje.
check(segundos_de_rampa(0) == max(PISO, RAMPA0),
      'la duracion de la rampa del nivel 0 dejo de ser la que dice el campo')
check(empuje_con > empuje_sin,
      'con el gato encima el mago no acelera mas fuerte, y tendria que: '
      'alcanza una velocidad mas alta en el mismo rato')


# ======================================================================
# 4. Los controles
# ======================================================================
t_inst, pasos_inst, _, _ = correr(0, empuje_fijo=1e9)
control(pasos_inst < PASOS_MIN,
        'la velocidad fijada de una, como estaba: %d paso de fisica, o sea '
        'ninguna rampa que percibir' % pasos_inst)

sin_piso = RAMPA0 * (FACTOR ** NIVELES)
pasos_sin_piso = correr(NIVELES, piso=0.0001)[1]
control(pasos_sin_piso < PASOS_MIN or sin_piso * 30 < CUADROS_MIN,
        'dejar la rampa sin piso: en el nivel %d quedaria en %.3f s (%d pasos '
        'de fisica, %.1f cuadros a 30 fps), o sea instantanea — justo lo que el '
        'pedido prohibe' % (NIVELES, sin_piso, pasos_sin_piso, sin_piso * 30))

# UN EMPUJE FIJO en vez de un tiempo: la rampa se ALARGA con cada mejora.
fijo = velocidad_maxima(0) / RAMPA0
seg_fijo = [velocidad_maxima(n) / fijo for n in range(NIVELES + 1)]
control(any(seg_fijo[i] < seg_fijo[i + 1] for i in range(len(seg_fijo) - 1)),
        'guardar la aceleracion en u/s2 en vez del tiempo: la rampa pasa de '
        '%.3f s en el nivel 0 a %.3f s en el %d — comprar velocidad maxima '
        'volveria al mago mas pesado, que es lo contrario de lo pedido'
        % (seg_fijo[0], seg_fijo[-1], NIVELES))

perdido_lento = correr(0, rampa0=0.6)[0] * velocidad_maxima(0) - correr(0, rampa0=0.6)[2]
control(perdido_lento > 1.0,
        'una rampa de 0.6 s en el nivel 0: cuesta %.2f celdas de camino, asi '
        'que esquivar un golpe que hoy se esquiva dejaria de funcionar'
        % perdido_lento)

# Y la rampa medida sobre la velocidad ACTUAL: el gato la cambiaria.
seg_por_velocidad = lambda vel: RAMPA0 * (FACTOR ** ((vel - BASE) / POR_NIVEL))
control(abs(seg_por_velocidad(BASE + GATO) - seg_por_velocidad(BASE)) > 1e-6,
        'medir la rampa sobre la velocidad actual en vez de los niveles '
        'comprados: el gato la bajaria de %.3f s a %.3f s y al vencerse se la '
        'devolveria, o sea una mejora que el jugador no compro'
        % (seg_por_velocidad(BASE), seg_por_velocidad(BASE + GATO)))


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 5:
    print('RESULTADO: OK (lo nuevo pasa, los %d controles fallan)' % len(controles))
else:
    print('RESULTADO: MAL')
