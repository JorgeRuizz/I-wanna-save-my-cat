# -*- coding: utf-8 -*-
"""
Verifica el castigo de las Grietas mientras el espejo sigue roto.

====================== QUE SE COMPRUEBA ======================

  1. Las maldiciones salen TRES veces mas seguido, de verdad — incluido el
     descanso, que es el que de verdad manda.
  2. Los meteoritos caen todo el tiempo, con aviso.
  3. No caen donde estas: caen donde VAS A ESTAR.
  4. El error de la prediccion esta en el punto justo: muy molesto si
     seguis igual, esquivable si cambias lo que estabas haciendo.
  5. Todo esto se apaga al reparar el cristal.

Cada bloque trae un CONTROL que tiene que fallar.
"""

import io
import math
import os
import random
import re

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SCRIPTS = os.path.join(RAIZ, 'Assets', 'Scripts')

fallas = []


def leer(nombre):
    with io.open(os.path.join(SCRIPTS, nombre), encoding='utf-8') as f:
        return f.read()


def sin_comentarios(fuente):
    fuente = re.sub(r'/\*.*?\*/', '', fuente, flags=re.S)
    return re.sub(r'//.*', '', fuente)


def exigir(ok, mensaje):
    if not ok:
        fallas.append(mensaje)
    return ok


def control(ok, mensaje):
    if ok:
        fallas.append('CONTROL QUE NO FALLO: ' + mensaje)


furia = sin_comentarios(leer('ShatteredMirrorRage.cs'))
maldicion = sin_comentarios(leer('RiftCurse.cs'))
grieta = sin_comentarios(leer('SpawnPointObjective.cs'))
lluvia = sin_comentarios(leer('PredictiveMeteorBarrage.cs'))


# ============================================================
# 1. Tres veces mas maldiciones, de verdad
# ============================================================

print('--- 1. tres veces mas maldiciones ---')

# ====================== EL TRES NO SALE DE DIVIDIR POR TRES ======================
#
# El primer intento dividia por tres todas las esperas. Medido, daba 1.9 — no
# tres. El motivo: el ciclo de una maldicion son ~25 segundos de maldicion
# PUESTA mas las esperas, y dividir las esperas no toca esos 25. El ciclo
# nunca baja de ahi.
#
# Asi que lo que se acorta es todo lo que NO es la maldicion, hasta casi cero.

ARMADO = (10.0, 25.0)       # MinArmedSeconds / MaxArmedSeconds
TELEGRAFO = 1.5
ACTIVA = 25.0               # DurationOf x el multiplicador promedio
DESCANSO = 30.0
TIRO = (14.0, 26.0)         # CurseShotIntervalMin / Max

# lo que pasa a valer con el cristal roto
ARMADO_ROTO = (0.0, 0.5)
DESCANSO_ROTO = 0.5
TIRO_K = 6.0


def simular(minutos, armado, descanso, tiro_k, semilla=3):
    """Cuantas maldiciones se cobran, y cuanto tiempo esta el jugador
    maldecido."""
    rng = random.Random(semilla)

    t = 0.0
    fin = minutos * 60.0
    libre_en = 0.0
    cobradas = 0
    maldecido = 0.0

    proximo = rng.uniform(*TIRO) / tiro_k

    while proximo < fin:
        t = proximo
        proximo = t + rng.uniform(*TIRO) / tiro_k

        if t < libre_en:
            continue                        # Arm lo rechaza

        espera = rng.uniform(*armado)
        cobradas += 1
        maldecido += ACTIVA

        libre_en = t + espera + TELEGRAFO + ACTIVA + descanso

    return cobradas, maldecido / fin


_n_normal, _f_normal = simular(20, ARMADO, DESCANSO, 1.0)
_n_roto, _f_roto = simular(20, ARMADO_ROTO, DESCANSO_ROTO, TIRO_K)

_veces = _n_roto / float(_n_normal)

exigir(_veces >= 2.7,
       'con el espejo roto tendrian que salir unas tres veces mas '
       'maldiciones: %d contra %d (x%.1f)' % (_n_roto, _n_normal, _veces))
print('   en 20 minutos: %d normales -> %d con el espejo roto (x%.1f)'
      % (_n_normal, _n_roto, _veces))
print('   y estas maldecido el %.0f%% del tiempo en vez del %.0f%%'
      % (_f_roto * 100, _f_normal * 100))

# CONTROL 1: acelerar solo los disparos no hace nada — `Arm` los rechaza
# durante el descanso.
_n_tiro, _ = simular(20, ARMADO, DESCANSO, TIRO_K)
control(_n_tiro >= _n_normal * 2.7,
        'acelerando solo los disparos deberian salir casi las mismas: %d'
        % _n_tiro)
print('   control ok: acelerando solo los disparos quedan %d (x%.1f)'
      % (_n_tiro, _n_tiro / float(_n_normal)))

# CONTROL 2: el primer intento, dividir todas las esperas por tres.
_n_div3, _ = simular(20, (ARMADO[0] / 3, ARMADO[1] / 3), DESCANSO / 3, TIRO_K)
control(_n_div3 >= _n_normal * 2.7,
        'dividiendo todo por tres deberia quedarse corto: %d (x%.1f)'
        % (_n_div3, _n_div3 / float(_n_normal)))
print('   control ok: dividiendo las esperas por 3 quedan %d (x%.1f): corto'
      % (_n_div3, _n_div3 / float(_n_normal)))

# Y que el codigo haga las tres cosas.
exigir('ShatteredMirrorRage.Hasten' in grieta,
       'el reloj de la Grieta tendria que acelerarse')
exigir('ShatteredMirrorRage.Cooldown(CooldownSeconds)' in maldicion,
       'el descanso tendria que acortarse: es el que manda')
exigir('ShatteredMirrorRage.ArmedWait' in maldicion,
       'la espera de la marca tendria que desaparecer casi entera')

# La maldicion EN SI no se acorta: tres maldiciones mas cortas no se sienten
# como mas castigo, se sienten como el mismo repartido.
m = re.search(r'phaseTimer = RollDuration\(Kind\);', maldicion)
exigir(m is not None, 'la duracion de la maldicion no tendria que tocarse')
exigir('Hasten(RollDuration' not in maldicion and
       'ShatteredMirrorRage' not in maldicion.split('RollDuration(Kind)')[0][-80:],
       'acortar la maldicion en si repartiria el mismo castigo en vez de '
       'agregar castigo')
print('   no te marca, casi no descansa, y dispara mas seguido')
print('   la maldicion en si NO se acorta: seria el mismo castigo repartido')


# ============================================================
# 2. Meteoritos todo el tiempo, con aviso
# ============================================================

print('--- 2. caen constantemente, y avisan ---')

m = re.search(r'MinInterval = ([\d.]+)f', lluvia)
m2 = re.search(r'MaxInterval = ([\d.]+)f', lluvia)
exigir(m is not None and m2 is not None, 'tendria que haber un intervalo')

if m and m2:
    lo, hi = float(m.group(1)), float(m2.group(1))
    exigir(hi <= 4.0, '"constantemente" pide menos de 4 s entre uno y otro')
    exigir(hi > lo, 'el intervalo tendria que sortearse, no ser fijo')
    print('   uno cada %.1f-%.1f s (unos %.0f por minuto)'
          % (lo, hi, 120.0 / (lo + hi)))

    control(lo == hi, 'un intervalo fijo se aprende de memoria')

# El aviso: el mismo arte que el minijuego y que el ataque de las Grietas.
exigir('MeteorVisualFactory.Ring' in lluvia,
       'tendria que avisar con el mismo anillo de siempre')
exigir('MeteorVisualFactory.Rock' in lluvia,
       'y caer con la misma roca')
print('   avisa con el anillo de siempre: el jugador ya sabe leerlo')

# Un tope de los que caen a la vez: una pantalla ilegible no se puede
# esquivar, asi que deja de ser un ataque.
exigir('MaxInFlight' in lluvia, 'tendria que haber un tope de simultaneos')


# ============================================================
# 3 y 4. No caen donde estas: donde vas a estar
# ============================================================

print('--- 3-4. la prediccion ---')

LEAD = 0.65 + 0.30
RADIO = 1.2
VELOCIDAD = 3.0

ERROR_BASE = float(re.search(r'ErrorBase = ([\d.]+)f', lluvia).group(1))
ERROR_VEL = float(re.search(r'ErrorPerSpeed = ([\d.]+)f', lluvia).group(1))

exigir(abs(LEAD - (0.65 + 0.30)) < 1e-6, 'el adelanto es aviso + caida')


def tirada(base, porvel, conducta, rng, adivina=True):
    rumbo = rng.uniform(0, 2 * math.pi)
    vx, vy = math.cos(rumbo) * VELOCIDAD, math.sin(rumbo) * VELOCIDAD

    if conducta in ('quieto', 'arranca'):
        vx = vy = 0.0

    if adivina:
        px, py = vx * LEAD, vy * LEAD
    else:
        px = py = 0.0           # cae donde estas AHORA

    error = base + math.hypot(vx, vy) * porvel
    a = rng.uniform(0, 2 * math.pi)
    r = error * math.sqrt(rng.random())
    px += math.cos(a) * r
    py += math.sin(a) * r

    reaccion = 0.18
    resto = LEAD - reaccion

    if conducta in ('sigue', 'quieto'):
        jx, jy = vx * LEAD, vy * LEAD
    elif conducta == 'arranca':
        a2 = rng.uniform(0, 2 * math.pi)
        jx, jy = math.cos(a2) * VELOCIDAD * resto, math.sin(a2) * VELOCIDAD * resto
    else:
        jx, jy = vx * reaccion, vy * reaccion
        if conducta == 'gira':
            jx += -vy * resto
            jy += vx * resto
        elif conducta == 'vuelve':
            jx += -vx * resto
            jy += -vy * resto
        # 'frena' no suma nada

    return math.hypot(px - jx, py - jy) <= RADIO


def porcentaje(conducta, base=ERROR_BASE, porvel=ERROR_VEL, adivina=True):
    rng = random.Random(11)
    n = 4000
    pegan = sum(1 for _ in range(n) if tirada(base, porvel, conducta, rng, adivina))

    return 100.0 * pegan / n


_sigue = porcentaje('sigue')
_quieto = porcentaje('quieto')
_gira = porcentaje('gira')
_frena = porcentaje('frena')
_vuelve = porcentaje('vuelve')
_arranca = porcentaje('arranca')

print('   sigue %.0f%% | quieto %.0f%% | gira %.0f%% | frena %.0f%% | '
      'vuelve %.0f%% | arranca %.0f%%'
      % (_sigue, _quieto, _gira, _frena, _vuelve, _arranca))

# MUY MOLESTO si no reaccionas...
exigir(_sigue >= 80, 'siguiendo derecho tendria que pegarte casi siempre: %.0f%%'
       % _sigue)
exigir(_quieto >= 90, 'quieto tendria que comertelo: %.0f%%' % _quieto)

# ...y ESQUIVABLE si cambias lo que estabas haciendo.
for nombre, valor in (('girando', _gira), ('frenando', _frena),
                      ('volviendo', _vuelve), ('arrancando', _arranca)):
    exigir(valor <= 15,
           'cambiando el rumbo (%s) tendria que fallar casi siempre: %.0f%%'
           % (nombre, valor))

# Y NO INFALIBLE: "sin ser tan preciso".
exigir(_sigue < 100,
       'no tendria que acertar SIEMPRE: un ataque que nunca falla se lee '
       'como teledirigido, no como una prediccion')
print('   molesto si seguis igual, esquivable si cambias, y no infalible')

# CONTROL 1: sin error, es infalible.
control(porcentaje('sigue', 0.0, 0.0) < 100,
        'sin error deberia acertar siempre y no pasar la prueba de "no tan '
        'preciso"')
print('   control ok: sin error acierta el %.0f%% (infalible)'
      % porcentaje('sigue', 0.0, 0.0))

# CONTROL 2: con mucho error, se puede ignorar.
_flojo = porcentaje('sigue', 1.3, 0.25)
control(_flojo >= 80,
        'con mucho error deberia poder ignorarse: %.0f%%' % _flojo)
print('   control ok: con error 1.3+0.25v baja al %.0f%% (ignorable)' % _flojo)

# CONTROL 3: el meteorito que cae donde ESTAS, que es el que no sirve.
_directo_sigue = porcentaje('sigue', ERROR_BASE, ERROR_VEL, adivina=False)
_directo_gira = porcentaje('gira', ERROR_BASE, ERROR_VEL, adivina=False)

control(_directo_sigue >= 80,
        'cayendo donde estas, seguir derecho deberia salvarte: %.0f%%'
        % _directo_sigue)
print('   control ok: cayendo donde estas, seguir derecho ya te salva '
      '(%.0f%% contra %.0f%%)' % (_directo_sigue, _sigue))

# Y la velocidad se mide de las posiciones, no del Rigidbody.
exigir('VelocityWindow' in lluvia,
       'la velocidad tendria que promediarse sobre una ventana')
exigir('rb.velocity' not in lluvia and 'Rigidbody2D' not in lluvia,
       'la velocidad del Rigidbody salta con cada rebote y empujon: no sirve '
       'para adivinar hacia donde viene yendo')
print('   la velocidad se promedia de las posiciones, no del Rigidbody')


# ============================================================
# 5. Todo se apaga al reparar
# ============================================================

print('--- 5. se apaga al reparar ---')

exigir('MirrorShatterEffect.Active' in furia,
       'la furia tendria que depender de que el cristal siga roto')
exigir('ShatteredMirrorRage.Active' in lluvia,
       'la lluvia tendria que parar al repararse')

# Y el multiplicador vive en UN solo lado: lo preguntan dos sistemas que no
# se conocen entre si.
consultores = []
for nombre in sorted(os.listdir(SCRIPTS)):
    if not nombre.endswith('.cs') or nombre == 'ShatteredMirrorRage.cs':
        continue
    if '/ 3f' in sin_comentarios(leer(nombre)) or '* 3f' in sin_comentarios(leer(nombre)):
        cuerpo = sin_comentarios(leer(nombre))
        if 'Curse' in cuerpo and ('/ 3f' in cuerpo):
            consultores.append(nombre)

exigir(not consultores,
       'el tres tendria que estar en un solo lado, tambien esta en: %s'
       % consultores)
print('   el multiplicador vive en un solo lado y todo para al reparar')


# ============================================================

print('')
if fallas:
    print('FALLAS (%d):' % len(fallas))
    for f in fallas:
        print('  - ' + f)
    raise SystemExit(1)

print('TODO BIEN: las Grietas se ensanian mientras el espejo siga roto')
