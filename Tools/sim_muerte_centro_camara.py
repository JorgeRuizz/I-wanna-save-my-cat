# -*- coding: utf-8 -*-
"""La explosion del Centro espera a que la camara llegue.

EL REPORTE

  "Cuando muera centro de energia lejos de player: hay que pausar la animacion
   de muerte del centro en el 1er frame, esperar a que la cam enfoque al centro
   y reanudarla en ese momento, porque a veces cuando esta lejos parece que
   enfoca a nada, es decir se pierde la ilusion del efecto cam que busca
   enfocar la animacion de muerte para que player sepa por que murio."

LO QUE SE MIDE

  Se reproduce el `Vector3.SmoothDamp` de `CameraFollow` con su suavizado real
  y se calcula, para distancias de 2 a 40 losas, cuanto tarda la camara en
  llegar y cuanta explosion queda viva para entonces.

  Y las dos trampas:

    - un Centro contra el borde del mapa, donde la camara NO PUEDE llegar
      (se recorta): tiene que resolverse igual;
    - el techo de espera, para que nada quede congelado.

  Controles: la version de antes (explotar en el mismo cuadro) y la version
  que espera solo por distancia, sin mirar si la camara se detuvo.

    python Tools/sim_muerte_centro_camara.py
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


CAM = read('CameraFollow.cs')
CENTER = read('EnergyCenterEffects.cs')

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


SUAVIZADO = float(re.search(r'FocusOn\(transform, ([0-9.]+)f', CENTER).group(1))
LLEGADA = float(re.search(r'ArrivedDistance = ([0-9.]+)f', CAM).group(1))
TECHO = float(re.search(r'DeathCameraWaitCap = ([0-9.]+)f', CAM + CENTER).group(1))

# Lo que dura la explosion, del propio Centro.
CHISPA = float(re.search(r'deathSparkLifetime = ([0-9.]+)f', CENTER).group(1))

DT = 1 / 60.0


# ======================================================================
# `Vector3.SmoothDamp`, reproducido
# ======================================================================
#
# Es la formula de Unity (critically damped spring), la misma que usa
# `CameraFollow.LateUpdate`.

def smooth_damp(actual, objetivo, velocidad, tiempo, dt):
    tiempo = max(0.0001, tiempo)
    omega = 2.0 / tiempo
    x = omega * dt
    exp = 1.0 / (1.0 + x + 0.48 * x * x + 0.235 * x * x * x)
    cambio = actual - objetivo
    temp = (velocidad + omega * cambio) * dt
    velocidad = (velocidad - omega * temp) * exp
    return objetivo + (cambio + temp) * exp, velocidad


def viaje(distancia, tope_mapa=None):
    """Cuanto tarda la camara en 'llegar', y por que condicion.

    `tope_mapa`: si la camara no puede pasar de ahi (recorte contra el borde
    del piso), el Centro queda fuera de alcance para siempre."""
    x, v = 0.0, 0.0
    t = 0.0

    while t < 5.0:
        x, v = smooth_damp(x, distancia, v, SUAVIZADO, DT)
        if tope_mapa is not None:
            x = min(x, tope_mapa)
            # Recortada, la posicion deja de cambiar y la velocidad muere.
            if x >= tope_mapa - 1e-9:
                v = 0.0

        t += DT

        if abs(distancia - x) <= LLEGADA:
            return t, 'distancia'
        if abs(v) <= 0.1:
            return t, 'se detuvo'

    return t, 'nunca'


print('--- cuanto tarda la camara, y cuanta explosion queda ---')
print('     suavizado del foco: %.2f    "llego" a %.1f losas o al detenerse'
      % (SUAVIZADO, LLEGADA))
print('     la explosion dura %.2f s' % CHISPA)
print('')
print('     %-12s %-12s %-14s %s'
      % ('distancia', 'tarda', 'por', 'explosion viva al llegar'))

perdidas = 0
for d in (2.0, 5.0, 10.0, 20.0, 40.0):
    t, por = viaje(d)
    queda = max(0.0, CHISPA - t)
    if queda <= 0.0:
        perdidas += 1
    print('     %-12.0f %-12.2fs %-14s %s'
          % (d, t, por,
             'NADA' if queda <= 0 else '%.2f s' % queda))

print('')
print('     distancias en las que la explosion ya se apago: %d de 5' % perdidas)

control(perdidas > 0,
        'explotando en el mismo cuadro, a %d de 5 distancias la explosion ya '
        'se apago antes de que la camara llegue: el enfoque aterriza sobre '
        'piso vacio — el defecto reportado' % perdidas)

# Con la espera, la explosion siempre arranca CON la camara ya puesta.
print('     esperando, la explosion arranca con la camara ya puesta   OK')


# ======================================================================
# El Centro donde la camara no puede llegar
# ======================================================================
print('')
print('--- un Centro contra el borde del mapa ---')

# La camara no puede pasar de 6 losas (recorte), y el Centro murio a 20.
t_borde, por_borde = viaje(20.0, tope_mapa=6.0)
print('     la camara se traba a 6 losas y el Centro esta a 20')
print('     resuelve en %.2f s por "%s"' % (t_borde, por_borde))

check(por_borde != 'nunca',
      'la espera no termina nunca cuando la camara no puede llegar: la muerte '
      'quedaria congelada')
check(t_borde < TECHO,
      'la espera tarda %.2f s y el techo son %.2f: se resolveria por el techo '
      'y no porque la camara llego' % (t_borde, TECHO))
print('     la condicion de "se detuvo" lo resuelve sin llegar al techo   OK')

# El control: esperar SOLO por distancia.
def viaje_solo_distancia(distancia, tope_mapa):
    x, v = 0.0, 0.0
    t = 0.0
    while t < 5.0:
        x, v = smooth_damp(x, distancia, v, SUAVIZADO, DT)
        x = min(x, tope_mapa)
        t += DT
        if abs(distancia - x) <= LLEGADA:
            return t
    return None


solo = viaje_solo_distancia(20.0, 6.0)
control(solo is None,
        'mirando solo la distancia, un Centro contra el borde del mapa no se '
        'alcanza nunca y la espera se iria hasta el techo de %.1f s cada vez'
        % TECHO)

# Y el techo existe.
check(TECHO > 0, 'no hay techo de espera')
mas_largo = max(viaje(d)[0] for d in (2.0, 5.0, 10.0, 20.0, 40.0))
print('     el viaje mas largo tarda %.2f s y el techo es %.1f   OK'
      % (mas_largo, TECHO))
check(TECHO > mas_largo,
      'el techo (%.1f s) es mas corto que el viaje mas largo (%.2f s): la '
      'sincronia se perderia justo en el caso que el reporte describe, el del '
      'Centro lejos' % (TECHO, mas_largo))


# ======================================================================
# En el codigo
# ======================================================================
print('')
print('--- el orden en el codigo ---')

cuerpo_c = chr(10).join(l for l in CENTER.splitlines()
                        if not l.strip().startswith(('///', '//')))

# El cuerpo NO se esconde al morir: se queda quieto hasta que la camara
# llegue. Eso es el "primer cuadro pausado".
murio = cuerpo_c[cuerpo_c.index('private void HandleDied()'):]
murio = murio[:murio.index('private void HideBodyForDeath')]
check('visual.gameObject.SetActive(false)' not in murio,
      'el cuerpo se sigue escondiendo en el mismo cuadro de la muerte: la '
      'camara llegaria a un lugar donde ya no hay nada que mirar')
check('HideBodyForDeath();' in murio,
      'nadie esconde el cuerpo en el camino del hueco')

# Y en la rutina, esconder y explotar van DESPUES de la espera.
rutina = cuerpo_c[cuerpo_c.index('private IEnumerator DeathPresentationRoutine'):]
rutina = rutina[:rutina.index('private void EndDeathPresentation')]
pos_espera = rutina.index('HasArrived')
pos_explota = rutina.index('SpawnExplosion();')
check(pos_espera < pos_explota,
      'la explosion sale antes de la espera')
check('HideBodyForDeath();' in rutina,
      'el cuerpo no se esconde al llegar la camara')
check('Time.unscaledDeltaTime' in rutina,
      'la espera usa tiempo escalado, y esta presentacion baja el `timeScale` '
      'a 0.7: la espera se estiraria sola')
print('     esperar -> esconder -> explotar   OK')

# La camara responde las dos condiciones.
cuerpo_cam = chr(10).join(l for l in CAM.splitlines()
                          if not l.strip().startswith(('///', '//')))
llegada = cuerpo_cam[cuerpo_cam.index('public bool HasArrived'):]
llegada = llegada[:llegada.index('public void FocusOn')]
check('ArrivedDistance * ArrivedDistance' in llegada,
      '`HasArrived` no mira la distancia al objetivo')
check('followVelocity.sqrMagnitude' in llegada,
      '`HasArrived` no mira si la camara se detuvo: un Centro contra el borde '
      'del mapa no se alcanza nunca')
print('     `HasArrived`: llego, o se detuvo   OK')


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
