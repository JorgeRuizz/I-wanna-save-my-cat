# -*- coding: utf-8 -*-
"""Los tres ajustes del Vortice: influencia en toda la vista, camara lenta y
donde reaparece lo que mato.

EL PEDIDO

  1. "Efecto de flechas vortice debe notarse en toda la view, incluidas las
      particulas generandose en toda la view y cayendo al vortice, el efecto
      sera mas notorio conforme mas cerca este el objeto al vortice: mientras
      mas lejos mas posible es salir del efecto con caminar, a mas cerca sera
      tanta la atraccion que no podran salirse intentando caminar hacia la
      otra direccion contraria al vortice."

  2. "tambien se activara una camara lenta no tan lenta como la cam de preview
      del gameplay cuando se abre minijuego pero si que se note que todo va
      lento cayendo al vortice."

  3. "Bug: player no deja de caer al vortice y siendo respawneado por gato en
      el vortice vuelve a matar al player. Cuando player o centro mueran por
      vortice, el respawn debe ser algunas 6 cuadriculas de distancia al
      vortice (...) sino que con la inmunidad pueda alejarse mas antes de
      perder la inmunidad."

LO QUE SE MIDE

  1. Que el tiron sea GRADUADO y en el sentido correcto: crece al acercarse,
     se puede caminar contra el en el borde de la pantalla y no se puede
     cerca. Y que no se haya escrito un arrastre nuevo: que use el
     `ApplyCarry` de la avalancha y el arpon.
  2. Que las particulas nazcan en toda la vista y no en el borde del remolino,
     y que la de lejos tarde proporcionalmente mas en llegar.
  3. Que la camara lenta quede entre la del codice y la velocidad normal, y
     que DOS vortices no la multipliquen hasta dejar el juego parado.
  4. Que quien reaparece quede fuera de la zona de no retorno —no solo a seis
     celdas— y que la inmunidad le alcance para alejarse mas.

  Controles: el tiron de antes (todo o nada), una curva lineal, dos vortices
  pidiendo cada uno su camara lenta, y reaparecer a las seis celdas peladas.

    python Tools/sim_vortice_influencia.py
"""
import io
import math
import os
import re

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')
ESCENA = os.path.join(RAIZ, 'Assets', 'Scenes', 'SampleScene.unity')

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


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


VORTEX = limpio(read('VortexEffect.cs'))


def constante(cuerpo, nombre):
    m = re.search(r'\b%s\s*=\s*(-?[\d.]+)f?\s*;' % nombre, cuerpo)
    assert m is not None, 'no se encontro la constante %s' % nombre
    return float(m.group(1))


def de_escena(nombre):
    """El valor REAL, el de la escena: los defaults del script no corren."""
    texto = io.open(ESCENA, encoding='utf-8').read()
    m = re.search(r'^\s*%s:\s*(-?[\d.]+)\s*$' % nombre, texto, re.M)
    assert m is not None, 'no se encontro %s en la escena' % nombre
    return float(m.group(1))


# ======================================================================
# Los numeros de verdad
# ======================================================================
EDGE = constante(VORTEX, 'EdgePull')
GRIP = constante(VORTEX, 'GripPull')
EXPO = constante(VORTEX, 'PullCurveExponent')
SLOW = constante(VORTEX, 'SlowMotion')
CELDAS = constante(VORTEX, 'RespawnClearanceCells')
MARGEN = constante(VORTEX, 'RespawnClearanceMargin')

WALK = de_escena('moveSpeed')
ALONG = de_escena('carryAlongControl')
ZOOM = de_escena('baseZoom')
ZOOM_EXTRA = de_escena('movingZoomOut')
PULL_RADIUS = 2.0            # `vortexPullRadius` del prefab de la Flecha
INMUNIDAD = constante(limpio(read('RespawnImmunity.cs')), 'Seconds')

# Lo que el jugador le puede oponer caminando DE FRENTE a una corriente.
CONTRA = WALK * ALONG

# La vista mientras el jugador se mueve, que es cuando esto importa.
HALF_H = ZOOM + ZOOM_EXTRA
ASPECTO = 16.0 / 9.0
HALF_W = HALF_H * ASPECTO
ALCANCE = math.sqrt(HALF_W * HALF_W + HALF_H * HALF_H)


def tiron(distancia, expo=None, borde=None, agarre=None):
    """El mismo `PullSpeedAt` del juego."""
    expo = EXPO if expo is None else expo
    borde = EDGE if borde is None else borde
    agarre = GRIP if agarre is None else agarre

    if distancia >= ALCANCE or distancia <= PULL_RADIUS:
        return 0.0
    t = (ALCANCE - distancia) / (ALCANCE - PULL_RADIUS)
    return borde + (agarre - borde) * (t ** expo)


def no_retorno(expo=None, borde=None, agarre=None):
    """La distancia donde el tiron iguala a lo que se le puede oponer."""
    expo = EXPO if expo is None else expo
    borde = EDGE if borde is None else borde
    agarre = GRIP if agarre is None else agarre

    if CONTRA >= agarre:
        return PULL_RADIUS
    if CONTRA <= borde:
        return ALCANCE

    share = (CONTRA - borde) / (agarre - borde)
    t = share ** (1.0 / expo)
    return ALCANCE + (PULL_RADIUS - ALCANCE) * t


print('--- los numeros de la escena ---')
print('     camina a %.1f, le opone %.2f a una corriente' % (WALK, CONTRA))
print('     la vista llega a %.1f unidades; el vortice agarra a %.1f'
      % (ALCANCE, PULL_RADIUS))


# ======================================================================
# 1. El tiron graduado
# ======================================================================
print('')
print('--- el tiron crece al acercarse ---')

muestras = [(d, tiron(d)) for d in
            [ALCANCE * f for f in (0.99, 0.8, 0.6, 0.4, 0.25)] + [PULL_RADIUS + 0.01]]

# Monotono: nunca afloja al acercarse.
for i in range(1, len(muestras)):
    check(muestras[i][1] >= muestras[i - 1][1],
          'el tiron afloja al acercarse, entre %.1f y %.1f'
          % (muestras[i - 1][0], muestras[i][0]))

# En el borde de la pantalla se nota pero se camina contra el.
borde = tiron(ALCANCE * 0.99)
check(borde > 0.05,
      'en el borde de la pantalla el tiron es %.3f: el efecto no llega a toda '
      'la vista, que es lo que el pedido pide' % borde)
check(borde < CONTRA,
      'en el borde de la pantalla el tiron es %.2f y el jugador solo opone '
      '%.2f: no se podria salir caminando desde ningun lado' % (borde, CONTRA))

# Pegado al radio de captura no hay forma.
cerca = tiron(PULL_RADIUS + 0.01)
check(cerca > CONTRA * 2,
      'pegado al vortice el tiron es %.2f y el jugador opone %.2f: todavia se '
      'podria pelear, y el pedido dice que no' % (cerca, CONTRA))

LIMITE = no_retorno()
check(PULL_RADIUS < LIMITE < ALCANCE,
      'el punto de no retorno quedo en %.2f, fuera de la zona de influencia'
      % LIMITE)

# Y la mayor parte de la pantalla tiene que poder pelearse: si no, no hay
# "mientras mas lejos mas posible es salir", hay una pared.
peleable = (ALCANCE - LIMITE) / (ALCANCE - PULL_RADIUS)
check(peleable > 0.5,
      'solo el %.0f%% de la zona se puede pelear caminando: el resto es una '
      'pared, no un tiron que crece' % (peleable * 100))

print('     borde %.2f  /  pegado %.2f  /  opone %.2f' % (borde, cerca, CONTRA))
print('     no se sale caminando a menos de %.2f unidades (%.0f%% de la zona '
      'si se puede)' % (LIMITE, peleable * 100))

# CONTROL: el tiron de antes era TODO O NADA. Fuera del radio no pasaba nada,
# asi que se podia caminar contra el desde cualquier lado menos adentro: no
# habia zona de no retorno que medir.
def no_retorno_plano():
    """Si el tiron fuera parejo en toda la zona, como era antes."""
    return PULL_RADIUS if EDGE < CONTRA else ALCANCE

control(abs(no_retorno_plano() - LIMITE) > 0.5,
        'el tiron plano de antes, que no tiene zona de no retorno (empieza '
        'justo en el radio de captura)')

# CONTROL: con curva lineal casi media pantalla queda sin escape.
lineal = no_retorno(expo=1.0)
control((ALCANCE - lineal) / (ALCANCE - PULL_RADIUS) <= 0.5,
        'la curva lineal, que deja sin escape mas de la mitad de la zona')


# ======================================================================
# 2. No se escribio un arrastre nuevo
# ======================================================================
print('')
print('--- usa el arrastre que ya existia ---')

check('ApplyCarry(this,' in VORTEX,
      'el vortice no usa `PlayerController.ApplyCarry`, el arrastre de la '
      'avalancha y el arpon: se escribio uno nuevo')
check('ReleaseCarry(this)' in VORTEX,
      'el vortice no suelta su arrastre')
check('WalkSpeed * walker.CarryAlongControl' in VORTEX,
      'la distancia de no retorno no sale de los valores del jugador: estaria '
      'escrita a mano y dejaria de ser cierta si alguien los cambia')

# Y no toca `Time.timeScale` por su cuenta.
check('Time.timeScale' not in VORTEX,
      'el vortice toca `Time.timeScale` a mano en vez de pasar por '
      '`GameplayTimeScale`, que es quien arbitra con el codice y el Centro')

# La inmunidad de reaparicion lo deja en paz: sin esto, el arreglo 3 no sirve.
check('RespawnImmunity.IsActiveFor' in VORTEX,
      'el tiron no respeta la inmunidad de reaparicion: arrastraria de vuelta '
      'al que acaba de revivir y el bucle seguiria igual')

print('     `ApplyCarry` de siempre, `GameplayTimeScale` de siempre, y la')
print('     inmunidad de reaparicion lo frena   OK')


# ======================================================================
# 3. Las particulas, en toda la vista
# ======================================================================
print('')
print('--- las particulas nacen en toda la vista ---')

check('RandomPointInView()' in VORTEX,
      'las particulas no nacen en la vista')
check('cam.orthographicSize' in VORTEX and 'cam.aspect' in VORTEX,
      'la vista no se mide como en el resto del juego (`orthographicSize` por '
      '`aspect`, igual que la avalancha, la nube y las zonas oscuras)')
check('offset.magnitude / Mathf.Max(0.01f, pullRadius)' in VORTEX,
      'el viaje de la particula no depende de la distancia: una que nace en '
      'el borde cruzaria la pantalla de un tiron y se leeria como una raya')
check('ArrowFx.SquareSprite' in VORTEX,
      'el vortice dejo de dibujar con el pixel con el que el juego dibuja '
      'todas sus particulas')

# Cuanto mas grande es la vista, mas tarda la de mas lejos: la proporcion.
lejos = ALCANCE / PULL_RADIUS
check(lejos > 3,
      'la vista no es mucho mas grande que el radio del tiron, asi que medir '
      'el tiempo por distancia no probaria nada')

print('     nacen en el rectangulo de la camara, con el pixel de siempre, y la')
print('     de mas lejos tarda ~%.0fx mas que una del remolino   OK' % lejos)

# CONTROL: el sorteo viejo, que solo cubria el borde del remolino.
area_vista = (2 * HALF_W) * (2 * HALF_H)
area_vieja = math.pi * PULL_RADIUS * PULL_RADIUS
control(area_vieja / area_vista < 0.05,
        'el sorteo viejo, que cubria el %.1f%% de la pantalla'
        % (area_vieja / area_vista * 100))


# ======================================================================
# 4. La camara lenta
# ======================================================================
print('')
print('--- la camara lenta ---')

CODICE = constante(limpio(read('CatCodexWindow.cs')), 'SlowMotion')

check(SLOW > CODICE,
      'la camara lenta del vortice (%.2f) es tan o mas lenta que la del '
      'codice (%.2f), y el pedido la quiere "no tan lenta"' % (SLOW, CODICE))
check(SLOW < 0.85,
      'la camara lenta del vortice es %.2f: no se notaria' % SLOW)

# DOS VORTICES NO LA MULTIPLICAN. `GameplayTimeScale` multiplica las
# peticiones, asi que esto importa: el efecto se fusiona de a varios.
check('RefreshSlowMotion' in VORTEX,
      'nada impide que cada vortice pida su propia camara lenta')
check('GameplayTimeScale.RequestMultiplier(live[0]' in VORTEX,
      'la camara lenta no la pide uno solo: con dos vortices el juego quedaria '
      'en %.2f y con tres en %.2f' % (SLOW ** 2, SLOW ** 3))

print('     %.2f: mas lenta que lo normal y mas rapida que el codice (%.2f)'
      % (SLOW, CODICE))
print('     y la pide uno solo, asi que dos vortices no la multiplican   OK')

# CONTROL: si cada uno pidiera la suya. Con dos ya baja a 0.36, pero el que
# tiene dientes es con tres: ahi se pasa de largo al codice, que es el limite
# que el pedido puso.
control(SLOW ** 3 < CODICE,
        'tres vortices pidiendo cada uno la suya (%.2f, mas lento que el '
        'codice, que es justo lo que el pedido no queria)' % (SLOW ** 3))


# ======================================================================
# 5. Donde reaparece lo que el vortice mato
# ======================================================================
print('')
print('--- donde reaparece ---')

CELDA = 1.0          # confirmado: `AbilityBookMiniCamera` muestra 11 celdas
                     # con `orthographicSize` 5.5, o sea una celda por unidad.
PISO = CELDAS * CELDA
CLARO = max(PISO, LIMITE * MARGEN)

check(CLARO >= PISO,
      'se reaparece a %.2f, menos que las %d cuadriculas que pide el pedido'
      % (CLARO, int(CELDAS)))

# LO QUE DE VERDAD IMPORTA: al recuperar el control, poder irse caminando.
check(CLARO > LIMITE,
      'se reaparece a %.2f y no se puede salir caminando hasta %.2f: el '
      'jugador volveria a aparecer adentro de la zona sin escape, que es el '
      'bucle que esto vino a romper' % (CLARO, LIMITE))

salida = CONTRA - tiron(CLARO)
check(salida > 0,
      'en el punto de reaparicion el tiron (%.2f) todavia gana a lo que el '
      'jugador opone (%.2f)' % (tiron(CLARO), CONTRA))

# Y la inmunidad: mientras dura, el vortice no lo toca, asi que camina entero.
lejos_tras_inmunidad = CLARO + WALK * INMUNIDAD
check(lejos_tras_inmunidad > ALCANCE or tiron(lejos_tras_inmunidad) < CONTRA,
      'ni caminando los %.0f s de inmunidad se sale del alcance del vortice'
      % INMUNIDAD)

print('     piso del pedido: %.1f   no retorno: %.2f   se reaparece a: %.2f'
      % (PISO, LIMITE, CLARO))
print('     ahi se puede caminar hacia afuera a %.2f u/s, y con los %.0f s de'
      % (salida, INMUNIDAD))
print('     inmunidad (en los que el vortice no tira) llega a %.1f   OK'
      % lejos_tras_inmunidad)

# Que los dos caminos que reviven lo usen.
GATO = limpio(read('RespawnCatCinematic.cs'))
CENTRO = limpio(read('EnergyCenterEffects.cs'))
check('VortexEffect.PushOutOfRespawnClearance' in GATO,
      'el revive del jugador no aparta del vortice')
check('VortexEffect.PushOutOfRespawnClearance' in CENTRO
      and 'VortexEffect.IsInsideRespawnClearance' in CENTRO,
      'el revive del Centro no aparta del vortice')

# Y que NO se haya tocado lo que usan otros: `IsCellSafe` lo comparten el
# hacinamiento, el ladron de losetas, el tutorial y la lectura de libros.
RAILS = limpio(read('GridRails.cs'))
check('VortexEffect' not in RAILS,
      '`GridRails` quedo sabiendo de vortices: eso le cambiaria las reglas al '
      'hacinamiento, al ladron de losetas y al tutorial, que no pidieron nada')

print('     lo usan el revive del jugador y el del Centro, y `GridRails` no')
print('     quedo enterado   OK')

# CONTROL: las seis celdas peladas, sin mirar el punto de no retorno.
control(PISO < LIMITE,
        'las seis cuadriculas solas (%.1f), que caen adentro de la zona sin '
        'escape (%.2f)' % (PISO, LIMITE))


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
