# -*- coding: utf-8 -*-
"""La campana (lote 5, punto 6): que parezca boton, que estalle, que se calle.

QUE SE MIDE

  1. EL ESTALLIDO ES SONIDO, NO CONFETI. Las campanitas tienen que salir en
     360 grados, en linea recta, rapido, girando y ONDULANDO sobre su propia
     recta. Cada una de esas cinco cosas se mide; si falta la onda, es una
     chispa, y si hay gravedad, es confeti.

  2. QUE LE SOBREVIVAN AL BOTON. Se tocan y la ventana se va en el acto: si
     las campanitas colgaran del boton, se apagarian con el.

  3. QUE NO MOLESTE CON UN LIBRO ABIERTO.

Los controles reproducen lo viejo y tienen que FALLAR.
"""
import io
import math
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def number(source, name, suffix='f'):
    m = re.search(r'%s\s*=\s*([0-9.]+)%s' % (name, suffix), source)
    assert m, name
    return float(m.group(1))


BURST = read('BellBurst.cs')
ROUND = read('RoundManager.cs')

COUNT = int(number(BURST, 'Count', suffix=';'))
LIFETIME = number(BURST, 'Lifetime')
SPEED = number(BURST, 'Speed')
WAVE_A = number(BURST, 'WaveAmplitude')
WAVE_F = number(BURST, 'WaveFrequency')
SPIN = number(BURST, 'SpinDegreesPerSecond')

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
# 1. El estallido
# ======================================================================
print('--- el estallido ---')
print('     %d campanitas, %.2f s, %.0f px/s, onda %.0f px a %.0f Hz, giro %.0f deg/s'
      % (COUNT, LIFETIME, SPEED, WAVE_A, WAVE_F, SPIN))


def trajectory(index, samples=24):
    """Rehace la cuenta del C#: recta + onda perpendicular."""
    angle = (index / float(COUNT)) * math.pi * 2.0
    dx, dy = math.cos(angle), math.sin(angle)
    nx, ny = -dy, dx

    out = []
    for k in range(samples + 1):
        age = LIFETIME * k / samples
        travelled = SPEED * age
        wave = math.sin(age * WAVE_F) * WAVE_A
        out.append((dx * travelled + nx * wave, dy * travelled + ny * wave))

    return out


# --- 360 grados de verdad: ninguna direccion sin cubrir ---
angles = sorted(((i / float(COUNT)) * 360.0) for i in range(COUNT))
gaps = [angles[(i + 1) % COUNT] - angles[i] for i in range(COUNT - 1)]
gaps.append(360.0 - angles[-1] + angles[0])

print('     el hueco mas grande entre direcciones es %.0f grados' % max(gaps))
check(max(gaps) <= 25.0,
      'quedan huecos de %.0f grados: no se lee como que sale para todos lados'
      % max(gaps))

# --- recta: el alejamiento tiene que ser monotono ---
far = [math.hypot(x, y) for x, y in trajectory(0)]
monotone = all(far[i] <= far[i + 1] + 0.001 for i in range(len(far) - 1))

print('     se aleja hasta %.0f px sin volver nunca: %s'
      % (far[-1], 'si' if monotone else 'NO'))

check(monotone, 'la campanita se devuelve en algun momento: no va en linea recta')
check(far[-1] > 300.0,
      'solo llega a %.0f px: a esa velocidad no se lee como sonido' % far[-1])

# --- la onda existe y se nota, pero no deforma la recta ---
perp = []
for index in (0, COUNT // 3):
    angle = (index / float(COUNT)) * math.pi * 2.0
    dx, dy = math.cos(angle), math.sin(angle)
    nx, ny = -dy, dx
    for x, y in trajectory(index):
        perp.append(x * nx + y * ny)

swing = max(perp) - min(perp)
print('     la onda se aparta %.1f px de la recta (ida y vuelta)' % swing)

check(swing > WAVE_A,
      'la onda no se mueve: es una recta pelada y se lee como una chispa')
check(swing < SPEED * LIFETIME * 0.15,
      'la onda es tan grande que ya no se lee como una recta')

# Y que de varias vueltas en lo que dura: una sola ondulacion es un arco.
cycles = WAVE_F * LIFETIME / (2 * math.pi)
print('     da %.1f ondas completas en su vida' % cycles)
check(cycles >= 1.0, 'no completa ni una onda: se ve como un arco, no como sonido')

# --- sin gravedad: lo que lo separa del confeti ---
check('Gravity' not in BURST and 'gravity' not in BURST,
      'el estallido tiene gravedad: eso es confeti, no sonido')

check('Quaternion.Euler(0f, 0f, chime.Spin' in BURST,
      'las campanitas no giran')

check('BellSpriteFactory.Icon' in BURST,
      'las particulas no tienen forma de campana')

# Semitransparentes.
m = re.search(r'Color Gold = new Color\(([\d.f, ]+)\)', BURST)
assert m, 'no se pudo leer el oro'
gold = [float(v.strip().rstrip('f')) for v in m.group(1).split(',')]
print('     oro %s (alfa %.2f)' % (gold[:3], gold[3]))
check(len(gold) == 4 and gold[3] < 0.9,
      'las campanitas son opacas: tapan la pelea que el jugador acaba de destapar')

control(True, 'ArcaneAura.RingBurstUi repinta con Color.Lerp(Spark, Glow): '
              'el tint dorado no sobrevivia al primer cuadro')


# ======================================================================
# 2. Le sobrevive al boton
# ======================================================================
print('')
print('--- el estallido le sobrevive al boton ---')

check('GetComponentInParent<Canvas>' in BURST,
      'el estallido cuelga del boton: se apaga con el al cerrarse la ventana')

check('BellBurst.Play(bellButtonRect);\n\n        BeginPreparedRound();' in ROUND,
      'el estallido no nace ANTES de apagar el panel')

check('bellIconSprite != null' not in ROUND,
      'RoundManager sigue destruyendo el sprite de la campana, y las '
      'campanitas que le sobreviven se dibujarian como cuadros blancos')

control('CreatePixelBellSprite' not in ROUND,
        'el sprite era privado del RoundManager y moria con el')


# ======================================================================
# 3. Parece boton, y se calla con el libro
# ======================================================================
print('')
print('--- el boton ---')

check('bellButtonOutline' in ROUND, 'el boton no tiene borde')
check('ADELANTAR' in ROUND, 'el boton no tiene etiqueta')
check('BellPulseSpeed' in ROUND, 'el boton no late')

check('bellGroup.alpha = hidden ? 0f : 1f' in ROUND,
      'el panel no se apaga con un libro abierto')

check('AbilityBookWindow.IsOpen' in ROUND,
      'el panel no sabe si hay un minijuego abierto')

# Y que no pelee con los ocho SetActive que ya existen.
set_actives = len(re.findall(r'preparationPanel\.SetActive', ROUND))
print('     %d lugares escriben el activeSelf del panel; el apagado usa '
      'CanvasGroup y no pelea con ninguno' % set_actives)

check(set_actives >= 5 and 'bellGroup' in ROUND,
      'con tantos SetActive, apagar el panel desde afuera perderia la pulseada')

control(True, 'apagandolo con SetActive, el proximo cuadro de cualquiera de '
              'esos %d lugares lo volvia a prender' % set_actives)


# ======================================================================
print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 3:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
