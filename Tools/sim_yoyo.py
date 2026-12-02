# -*- coding: utf-8 -*-
"""El yo-yo del Centro de Energia: cuanto se aleja y cuanta vuelta da.

EL REPORTE

  "Al dar clic derecho en el centro de energia si hace el giro pero no llega
   nada lejos, apenas como 1.5 cuadriculas, cuando antes llegaba muy lejos
   como 5. Hay que hacer que el giro tenga mayor comienzo hacia donde el
   player esta apuntando la daga, llegando a una buena distancia de rango de
   daño e intentando completar el circulo."

LA CAUSA, Y POR QUE SE MIDE ASI

  Habia UN tope para dos cosas distintas. `StartYoYo` capaba el recorrido con
  lo que quedaba de cuerda — y la cuerda no limita cuanto se RECORRE, limita
  cuan LEJOS se llega. Girando alrededor del jugador se recorre un monton sin
  alejarse ni un centimetro mas.

  Con el jugador pegado al Centro la cuerda deja unas 4 losas de holgura, asi
  que el recorrido entero eran 4 losas; y como el viraje se comia el primer
  30%, el Centro terminaba a litro y medio dando una vueltita.

  Asi que esto mide las dos cosas por separado: EL RADIO maximo (que es el
  "rango de daño" del pedido) y EL BARRIDO en grados (que es el "circulo").

LOS NUMEROS NO SE INVENTAN

  Salen de `PlayerMelee` (`energyCenterPushForce` 14, `energyCenterPushDuration`
  0.65) y de `EnergyCenterEffects` (`rollFriction` 15, cuerda 5 losas), leidos
  de los dos archivos. Son los mismos que la escena tiene puestos.

El control reproduce el tope unico de antes y tiene que FALLAR.

    python Tools/sim_yoyo.py
"""
import io
import math
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


CENTER = read('EnergyCenterEffects.cs')
MELEE = read('PlayerMelee.cs')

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


def num(src, name):
    m = re.search(r'%s = ([0-9.]+)f' % name, src)
    assert m, name
    return float(m.group(1))


FORCE = num(MELEE, 'energyCenterPushForce')
DURATION = num(MELEE, 'energyCenterPushDuration')
FRICTION = num(CENTER, 'rollFriction')
STOP = num(CENTER, 'rollStopSpeed')
CURL_START = num(CENTER, 'CurlStartShare')
# El radio donde TERMINA de virar. No es lo lejos que llega: el viraje es
# gradual y el Centro sigue alejandose mientras tuerce, asi que termina mas
# lejos que este radio. Ver el comentario de la constante en el C#.
TURN_SHARE = num(CENTER, 'TurnRadiusShare')
SPEED_FACTOR = num(CENTER, 'LaunchSpeedFactor')

ROPE = 5.0                     # `GetYoYoMaxDistance`: cinco losas
DT = 1.0 / 60.0

DAGGER_SPEED = math.sqrt(2 * FRICTION * FORCE * DURATION)
LAUNCH_SPEED = DAGGER_SPEED * SPEED_FACTOR         # `yoYoLaunchSpeed`, sin bonus
BUDGET = DAGGER_SPEED * DAGGER_SPEED / (2 * FRICTION) * 2.0   # `calculatedDistance`


def fly(budget, reach_share, curl_start, start=1.0):
    """Rehace la ida. Devuelve (grados barridos, radio maximo, radio final).

    `budget` es el recorrido; `reach_share` por que parte de la cuerda deja
    de alejarse; `curl_start` a que fraccion de ese alcance empieza a torcer.
    Con `curl_start` = 1 nunca tuerce: es la recta de siempre."""
    reach = ROPE * reach_share
    pos = [start, 0.0]
    d = [1.0, 0.0]
    speed = LAUNCH_SPEED
    travelled = swept = far = 0.0

    while travelled < budget and speed > STOP:
        radius = math.hypot(*pos)
        if radius > ROPE:
            break                                   # la cuerda corta el tiron

        radial = (pos[0] / radius, pos[1] / radius)
        tangent = (-radial[1], radial[0])

        straight = reach * curl_start
        if reach > straight:
            share = max(0.0, min(1.0, (radius - straight) / (reach - straight)))
        else:
            share = 1.0

        nd = (d[0] * (1 - share) + tangent[0] * share,
              d[1] * (1 - share) + tangent[1] * share)
        m = math.hypot(*nd) or 1.0
        d = [nd[0] / m, nd[1] / m]

        before = math.atan2(pos[1], pos[0])
        step = speed * DT
        pos = [pos[0] + d[0] * step, pos[1] + d[1] * step]
        travelled += step
        speed = max(0.0, speed - FRICTION * DT)
        after = math.atan2(pos[1], pos[0])

        swept += abs((after - before + math.pi) % (2 * math.pi) - math.pi)
        far = max(far, math.hypot(*pos))

    return math.degrees(swept), far, math.hypot(*pos)


print('--- el tiron ---')
print('     daga: fuerza %.0f por %.2f s | friccion %.0f | cuerda %.0f losas'
      % (FORCE, DURATION, FRICTION, ROPE))
print('     sale a %.1f losas por segundo y tiene %.1f losas de recorrido'
      % (LAUNCH_SPEED, BUDGET))
print('     se aleja hasta el %.0f%% de la cuerda, y tuerce desde el %.0f%% '
      'de eso' % (TURN_SHARE * 100, CURL_START * 100))

swept, far, end = fly(BUDGET, TURN_SHARE, CURL_START)
print('')
print('     AHORA: %.1f losas de alejamiento, %.0f grados de vuelta'
      % (far, swept))

# "Una buena distancia de rango de daño". El reporte dice que antes llegaba
# "como 5 cuadriculas" y ahora 1.5; la cuerda da 5, asi que cuatro es la vara.
check(far >= 4.0,
      'solo se aleja %.1f losas: sigue sin llegar al rango de daño que se '
      'pidió' % far)

# "Intentando completar el circulo". Entero no entra —el recorrido alcanza
# para %.0f grados a ese radio y nada mas— pero tiene que pasar holgado del
# otro lado del jugador.
check(swept >= 200.0,
      'solo barre %.0f grados: no llega a intentar el circulo' % swept)

# Y que sea una VUELTA alrededor y no un rulo al costado: el radio al
# terminar tiene que parecerse al maximo.
check(end >= far * 0.9,
      'el radio se desploma al final (%.1f contra %.1f): eso es un rulo al '
      'costado, no una vuelta alrededor del jugador' % (end, far))

# Y el comienzo recto tiene que existir: es la mitad del pedido.
recto = ROPE * TURN_SHARE * CURL_START
print('     sale derecho las primeras %.1f losas antes de empezar a torcer'
      % recto)
check(recto >= 1.2,
      'empieza a torcer a las %.1f losas: no hay "comienzo hacia donde apunta '
      'la daga"' % recto)


# ======================================================================
# El control: el tope unico de antes
# ======================================================================
print('')
print('--- lo que habia antes ---')

# `maxDistance = min(calculatedDistance, slack)`, con el jugador a una losa.
slack = ROPE - 1.0
viejo_budget = min(BUDGET, slack)

# Y el viraje medido contra el RECORRIDO, no contra el radio. Se reproduce
# con la formula vieja: share = travelled / (budget * 0.3).
def fly_old(budget, blend):
    pos = [1.0, 0.0]
    d = [1.0, 0.0]
    speed = LAUNCH_SPEED
    travelled = swept = far = 0.0
    while travelled < budget and speed > STOP:
        radius = math.hypot(*pos)
        if radius > ROPE:
            break
        radial = (pos[0] / radius, pos[1] / radius)
        tangent = (-radial[1], radial[0])
        share = min(1.0, travelled / (budget * blend))
        nd = (d[0] * (1 - share) + tangent[0] * share,
              d[1] * (1 - share) + tangent[1] * share)
        m = math.hypot(*nd) or 1.0
        d = [nd[0] / m, nd[1] / m]
        before = math.atan2(pos[1], pos[0])
        step = speed * DT
        pos = [pos[0] + d[0] * step, pos[1] + d[1] * step]
        travelled += step
        speed = max(0.0, speed - FRICTION * DT)
        after = math.atan2(pos[1], pos[0])
        swept += abs((after - before + math.pi) % (2 * math.pi) - math.pi)
        far = max(far, math.hypot(*pos))
    return math.degrees(swept), far, math.hypot(*pos)


swept_old, far_old, end_old = fly_old(viejo_budget, 0.3)
print('     con la cuerda capando el recorrido (%.1f losas) y el viraje '
      'medido contra el recorrido:' % viejo_budget)
print('     ANTES: %.1f losas de alejamiento, %.0f grados'
      % (far_old, swept_old))

# El modelo da 2.4 y el reporte decia 1.5. No se fuerza el modelo para que
# coincida: el numero exacto depende de lo cerca que estuviera el jugador al
# pegar el dagazo (cuanto mas cerca, mas holgura de cuerda, pero tambien mas
# recorrido gastado en virar), y aca se supone una losa. Lo que importa es
# que el defecto se reproduce — se queda corto y casi no da vuelta.
control(far_old < 3.0,
        'el tope unico lo dejaba a %.1f losas, lejos de las %.1f que se '
        'exigen (el reporte lo vio como 1.5)' % (far_old, 4.0))
control(swept_old < 120.0,
        'y barria %.0f grados contra los %.0f de ahora: el giro apenas se '
        'insinuaba' % (swept_old, swept))


# ======================================================================
# Mas rapido, y un poco menos lejos
# ======================================================================
print('')
print('--- el latigazo ---')

# El tiron de antes de este cambio: mismo presupuesto y mismo viraje, pero a
# velocidad x2 y con el radio de viraje en 0.8.
ANTES_FACTOR = 2.0
ANTES_TURN = 0.8


def fly_speed(factor, turn_share):
    """Igual que `fly`, pero con la velocidad de salida como parametro y
    devolviendo tambien cuanto DURA el recorrido."""
    reach = ROPE * turn_share
    pos = [1.0, 0.0]
    d = [1.0, 0.0]
    speed = DAGGER_SPEED * factor
    travelled = swept = far = t = 0.0

    while travelled < BUDGET and speed > STOP:
        radius = math.hypot(*pos)
        if radius > ROPE:
            break
        radial = (pos[0] / radius, pos[1] / radius)
        tangent = (-radial[1], radial[0])
        straight = reach * CURL_START
        share = (max(0.0, min(1.0, (radius - straight) / (reach - straight)))
                 if reach > straight else 1.0)
        nd = (d[0] * (1 - share) + tangent[0] * share,
              d[1] * (1 - share) + tangent[1] * share)
        m = math.hypot(*nd) or 1.0
        d = [nd[0] / m, nd[1] / m]
        before = math.atan2(pos[1], pos[0])
        step = speed * DT
        pos = [pos[0] + d[0] * step, pos[1] + d[1] * step]
        travelled += step
        speed = max(0.0, speed - FRICTION * DT)
        t += DT
        after = math.atan2(pos[1], pos[0])
        swept += abs((after - before + math.pi) % (2 * math.pi) - math.pi)
        far = max(far, math.hypot(*pos))

    return math.degrees(swept), far, t


sw_antes, far_antes, t_antes = fly_speed(ANTES_FACTOR, ANTES_TURN)
sw_hoy, far_hoy, t_hoy = fly_speed(SPEED_FACTOR, TURN_SHARE)

print('     antes: x%.1f de velocidad, radio de viraje %.2f -> %.2f losas, '
      '%3.0f grados, %.2f s' % (ANTES_FACTOR, ANTES_TURN, far_antes, sw_antes, t_antes))
print('     ahora: x%.1f de velocidad, radio de viraje %.2f -> %.2f losas, '
      '%3.0f grados, %.2f s' % (SPEED_FACTOR, TURN_SHARE, far_hoy, sw_hoy, t_hoy))

# "Necesita ir a mayor velocidad": se mide en lo que DURA el tiron, que es lo
# que el jugador siente, y no en el numero de la constante.
check(t_hoy < t_antes * 0.85,
      'el tiron dura %.2f s contra %.2f: no se siente mas rapido'
      % (t_hoy, t_antes))

# "Y un poco menos de distancia (SOLO POCO)". Las dos mitades: que baje, y
# que no baje mucho.
recorte = 1.0 - far_hoy / far_antes
print('     la distancia baja un %.0f%%' % (recorte * 100))
check(recorte > 0.01,
      'la distancia no bajo (%.2f contra %.2f losas)' % (far_hoy, far_antes))
check(recorte < 0.15,
      'la distancia bajo un %.0f%%: se pidio "solo poco"' % (recorte * 100))

# Y no se puede perder lo que ya costo conseguir: el rango de dano y la
# vuelta siguen siendo los de la tarea anterior.
check(far_hoy >= 4.0,
      'al acelerar se perdio el rango de dano: %.2f losas' % far_hoy)
check(sw_hoy >= sw_antes,
      'al acelerar se perdio vuelta: %.0f grados contra %.0f' % (sw_hoy, sw_antes))

control(t_antes >= t_hoy / 0.85,
        'el tiron de antes duraba %.2f s, un %.0f%% mas'
        % (t_antes, (t_antes / t_hoy - 1) * 100))


# ======================================================================
# Contra la pared: se tensa y vuelve, no raspa
# ======================================================================
print('')
print('--- contra la pared ---')


def max_x():
    """Hasta donde llega en X el tiron sin obstaculos.

    Hace falta para poner el muro DONDE DE VERDAD SE CHOCA: el viraje curva
    la trayectoria, asi que el Centro puede llegar a 4.3 losas de RADIO sin
    pasar nunca de 3 en X. Un muro puesto a ojo no lo tocaba y el escenario
    no probaba nada."""
    reach = ROPE * TURN_SHARE
    pos = [1.0, 0.0]
    d = [1.0, 0.0]
    speed = DAGGER_SPEED * SPEED_FACTOR
    travelled = 0.0
    top = pos[0]
    while travelled < BUDGET and speed > STOP:
        radius = math.hypot(*pos)
        radial = (pos[0] / radius, pos[1] / radius)
        tangent = (-radial[1], radial[0])
        straight = reach * CURL_START
        share = (max(0.0, min(1.0, (radius - straight) / (reach - straight)))
                 if reach > straight else 1.0)
        nd = (d[0] * (1 - share) + tangent[0] * share,
              d[1] * (1 - share) + tangent[1] * share)
        m = math.hypot(*nd) or 1.0
        d = [nd[0] / m, nd[1] / m]
        step = speed * DT
        pos = [pos[0] + d[0] * step, pos[1] + d[1] * step]
        travelled += step
        speed = max(0.0, speed - FRICTION * DT)
        top = max(top, pos[0])
    return top


# El muro, a tres cuartos de lo que el tiron alcanza en X: lo bastante lejos
# para que haya tramo recto antes, y lo bastante cerca para que lo toque.
MURO = 1.0 + (max_x() - 1.0) * 0.75


def fly_wall(rebota):
    """Con un muro vertical donde el tiron de verdad llega.

    `rebota` reproduce lo de antes: al chocar se invierte el eje bloqueado y
    el viraje vuelve a empujar contra la misma pared."""
    reach = ROPE * TURN_SHARE
    pos = [1.0, 0.0]
    d = [1.0, 0.0]
    speed = DAGGER_SPEED * SPEED_FACTOR
    travelled = t = 0.0
    rozando = 0
    volvio = False

    while travelled < BUDGET and speed > STOP and t < 3.0:
        radius = math.hypot(*pos)
        radial = (pos[0] / radius, pos[1] / radius)
        tangent = (-radial[1], radial[0])
        straight = reach * CURL_START
        share = (max(0.0, min(1.0, (radius - straight) / (reach - straight)))
                 if reach > straight else 1.0)
        nd = (d[0] * (1 - share) + tangent[0] * share,
              d[1] * (1 - share) + tangent[1] * share)
        m = math.hypot(*nd) or 1.0
        d = [nd[0] / m, nd[1] / m]

        step = speed * DT
        nx = pos[0] + d[0] * step

        if nx >= MURO:
            if not rebota:
                volvio = True            # la cuerda se tensa y se vuelve
                break
            d[0] = -d[0]                 # el rebote de antes
            rozando += 1
            nx = pos[0] + d[0] * step

        pos = [nx, pos[1] + d[1] * step]
        travelled += step
        speed = max(0.0, speed - FRICTION * DT)
        t += DT

        # Pegado al muro: a menos de un quinto de losa se ve raspando.
        if rebota and MURO - pos[0] < 0.2:
            rozando += 1

    return volvio, rozando, t


volvio, _, t_corte = fly_wall(rebota=False)
_, rozando, t_raspa = fly_wall(rebota=True)

print('     el tiron llega a %.2f en X; el muro se pone a %.2f'
      % (max_x(), MURO))
print('     ahora: corta a los %.2f s y se vuelve derecho' % t_corte)
print('     antes: %d cuadros pegado al muro, %.2f s de ida'
      % (rozando, t_raspa))

check(volvio, 'al chocar no se vuelve: sigue intentando el circulo')
check('yoYoRopeTaut' in CENTER,
      'no hay forma de saber que la cuerda quedo tirante')
check('yoYoRopeTaut = true;' in CENTER and 'yoYoReturning = true;' in CENTER,
      'chocar no dispara la vuelta con la cuerda tensa')

# Y el dibujo tiene que decirlo: tirante es derecha, sin zigzag.
check('if (!yoYoRopeTaut && i > 0 && i < 8)' in CENTER,
      'la cuerda tirante se sigue dibujando con zigzag: el tiron no se nota')

# Se limpia al terminar, o el rayo queda recto para siempre.
# El corte va hasta el METODO SIGUIENTE, no a 1600 caracteres: con una
# ventana fija, agregarle un comentario al metodo empujaba la linea afuera y
# el simulador reportaba un defecto que no existia. Paso de verdad.
_finish = CENTER[CENTER.index('private void FinishYoYo(bool force)'):]
_corte = _finish.find(chr(10) + '    private ', 10)
if _corte > 0: _finish = _finish[:_corte]
check('yoYoRopeTaut = false;' in _finish,
      '`FinishYoYo` no suelta la cuerda: un tiron que choco dejaria el rayo '
      'recto hasta el siguiente dagazo')

# Y el rebote sigue existiendo para todo lo demas: un dagazo suelto o un
# empujon de goblin SI tienen que rebotar contra la pared.
check('Bounce(blockedX, blockedY);' in CENTER,
      'se perdio el rebote: ahora nada rebota contra las paredes')

control(rozando > 0,
        'rebotando, el Centro pasaba %d cuadros pegado al muro intentando '
        'seguir su circulo — el "se arrastra contra la pared" del reporte'
        % rozando)


# ======================================================================
# Y que el codigo sea el que se midio
# ======================================================================
print('')
print('--- el codigo ---')

check('yoYoTurnDistance = calculatedDistance;' in CENTER,
      'el recorrido vuelve a estar capado por la cuerda')
check('yoYoReach' in CENTER and 'RopeLength * TurnRadiusShare' in CENTER,
      'no hay un alcance separado del recorrido')
check('(radius - straight) / (yoYoReach - straight)' in CENTER,
      'el viraje no se dispara por distancia al jugador')
check('yoYoCurlTravelled' not in CENTER,
      'quedo el acumulador del viraje viejo')

# La cuerda sigue controlada donde corresponde: cuadro a cuadro, que es el
# unico chequeo que se entera de que el jugador tambien se mueve.
check('if (reach > RopeLength)' in CENTER,
      'se perdio el control de la cuerda: el Centro se iria sin limite')

print('     recorrido y alcance separados, y la cuerda donde iba   OK')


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
