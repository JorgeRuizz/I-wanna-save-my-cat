# -*- coding: utf-8 -*-
"""El feeling de pegarle a una Grieta: el tinte rojo y el respingo.

EL PEDIDO

  "A las grietas hay que darles mas feeling al hacerles danio: que se pongan
   con un color rojizo por milisigundos y que se muevan un poco temblando al
   rededor de su posicion en contraria a donde recibio el golpe pero siempre
   volviendo al centro para no moverse nunca de su posicion original pero si
   moviendose poco para que no se note tan estatica sin movimiento."

LO QUE SE ENCONTRO AL AUDITAR

  EL TINTE YA ESTABA, flojo. Las tres Grietas de la escena traen `HitFeedback`
  —el mismo que tinie a todo lo que recibe danio— con `flashBlend` en 0.6
  hacia un rosa claro. O sea que el golpe se pintaba, pero a mitad de camino
  de lo que el propio juego usa cuando quiere decir "esto esta rojo AHORA"
  (ver `GoblinChargeAttack.chargeColor`, el rojo de la embestida).

  EL MOVIMIENTO NO EXISTIA, y no por un numero flojo: las tres Grietas traen
  `knockbackForce` en 0 y `SpawnPointObjective` NO implementa `IKnockbackable`,
  asi que el retroceso de `HitFeedback` no tenia por donde entrar. Y esta bien
  que no lo tenga: un empujon la deja CORRIDA, y de la posicion del portal
  cuelgan los enemigos que salen de ahi y la cerca electrica. Lo pedido es un
  respingo que vuelve, que es otra cosa.

    python Tools/sim_grieta_feeling.py
"""
import io
import math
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


GRIETA_CRUDA = read('SpawnPointObjective.cs')
GRIETA = limpio(GRIETA_CRUDA)
FEEDBACK = limpio(read('HitFeedback.cs'))
EMBESTIDA = limpio(read('GoblinChargeAttack.cs'))
DAGA = limpio(read('EnergyCenterAutoDagger.cs'))
FABRICA = limpio(read('RiftSpriteFactory.cs'))


def num(src, campo, archivo='?'):
    """El valor con el que nace un campo en el codigo."""
    m = re.search(campo + r'\s*=\s*(-?[0-9.]+)f?\s*;', src)
    if m is None:
        fallos.append('no se encontro %s en %s' % (campo, archivo))
        return 0.0
    return float(m.group(1))


# ======================================================================
# 0. Las medidas que salen del juego y no de mi cabeza
# ======================================================================
print('--- 0. de donde salen las medidas ---')

# El cuerpo del portal: un sprite cuadrado de N pixeles a N PPU, o sea una
# unidad de mundo. Las dos cosas salen de la misma constante, asi que si la
# fabrica cambia de tamanio esto se entera.
PX = num(FABRICA, 'private const int Size', 'RiftSpriteFactory.cs')
check(PX > 0, 'no se pudo leer el tamanio del sprite de la Grieta')
check('Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size)' in FABRICA,
      'la Grieta dejo de medir una unidad de mundo (el PPU ya no es `Size`): '
      'toda la banda de abajo esta en pixeles y hay que volver a medirla')
PPU = PX

FLOTE = num(GRIETA, 'private float floatAmplitude', 'SpawnPointObjective.cs')

# El golpe repetido mas rapido que puede recibir una Grieta: la daga
# automatica con "Carga Daga" al maximo.
DAGA_BASE = num(DAGA, 'private float baseCooldown', 'EnergyCenterAutoDagger.cs')
DAGA_MIN = num(DAGA, 'private float minCooldownFraction', 'EnergyCenterAutoDagger.cs')
CADENCIA = DAGA_BASE * DAGA_MIN

# El rojo que el juego ya usa cuando quiere decir "esto esta rojo AHORA".
m = re.search(r'chargeColor = new Color\(([0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f\)', EMBESTIDA)
check(m is not None, 'no se pudo leer el rojo de la embestida')
ROJO_ACEPTADO = tuple(float(x) for x in m.groups()) if m else (0.85, 0.12, 0.1)
RAZON_ACEPTADA = ROJO_ACEPTADO[1] / ROJO_ACEPTADO[0]

print('     el portal mide %d px a %d PPU = %.2f unidades' % (PX, PPU, PX / float(PPU)))
print('     flotacion de reposo: %.3f u = %.2f px' % (FLOTE, FLOTE * PPU))
print('     golpe repetido mas rapido (daga): cada %.2f s' % CADENCIA)
print('     rojo aceptado del juego: G/R = %.3f (embestida del goblin)' % RAZON_ACEPTADA)


# ======================================================================
# 1. El tinte: tiene que acercarse al rojo que el juego ya acepta
# ======================================================================
print('')
print('--- 1. el tinte rojo ---')

ESCENA = io.open(os.path.join(RAIZ, 'Assets', 'Scenes', 'SampleScene.unity'),
                 encoding='utf-8', errors='replace').read()

GUID_GRIETA = 'acd364288660eaf671bf055860b2f3f3'
GUID_FEEDBACK = '0a9da001585c53d48bc24fda917ba19d'

bloques = re.split(r'(?m)^--- ', ESCENA)
por_objeto = {}
for b in bloques:
    g = re.search(r'm_Script: \{fileID: \d+, guid: ([0-9a-f]{32})', b)
    go = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', b)
    if g and go:
        por_objeto.setdefault(go.group(1), {})[g.group(1)] = b

grietas = [go for go, comps in por_objeto.items() if GUID_GRIETA in comps]
check(len(grietas) == 3, 'la escena ya no tiene 3 Grietas (tiene %d): hay que '
                         'volver a mirar si todas traen el tinte' % len(grietas))


def valor(bloque, campo):
    m = re.search(r'(?m)^\s*' + campo + r': (.*)$', bloque)
    return m.group(1).strip() if m else None


# La banda. El piso sale del juego: el tinte tiene que cubrir al menos la
# mitad del camino entre "no se tinie" (razon 1) y el rojo que el juego ya
# acepta como rojo. El techo tambien: pasarse del rojo aceptado seria tapar el
# dibujo del portal en vez de tenirlo — es un multiply sobre un sprite que ya
# tiene color propio.
PISO_RAZON = RAZON_ACEPTADA + (1.0 - RAZON_ACEPTADA) * 0.5
TECHO_RAZON = RAZON_ACEPTADA

# Y el tiempo. Piso: cuatro cuadros a 30 fps, o no se alcanza a ver. Techo: la
# cadencia de la daga, o la Grieta queda roja de corrido y se pierde el pulso
# de "un golpe, un destello".
PISO_SEG = 4 / 30.0
TECHO_SEG = CADENCIA


def razon_del_tinte(blend, flash_rgb, base_rgb=(1.0, 1.0, 1.0)):
    """G/R del color con el que queda pintado el sprite.

    `HitFeedback` hace `Color.Lerp(originalColor, flashColor, flashBlend)`, y
    el `originalColor` de las tres Grietas es blanco (el color lo trae el
    sprite que fabrica `RiftSpriteFactory`, no el renderer).
    """
    mezcla = [base_rgb[i] + (flash_rgb[i] - base_rgb[i]) * blend for i in range(3)]
    return mezcla[1] / mezcla[0] if mezcla[0] > 0 else 1.0


print('     banda: G/R entre %.3f y %.3f, y entre %.3f s y %.2f s'
      % (TECHO_RAZON, PISO_RAZON, PISO_SEG, TECHO_SEG))
print('')
print('     %-26s %-10s %-9s %s' % ('caso', 'G/R', 'duracion', 'veredicto'))

ANTES = None
for go in sorted(grietas):
    b = por_objeto[go].get(GUID_FEEDBACK)
    if b is None:
        fallos.append('la Grieta %s perdio su HitFeedback: sin el no hay tinte' % go)
        continue

    blend = float(valor(b, 'flashBlend'))
    dur = float(valor(b, 'flashDuration'))
    c = re.search(r'flashColor: \{r: ([0-9.]+), g: ([0-9.]+), b: ([0-9.]+)', b)
    rgb = tuple(float(x) for x in c.groups())

    razon = razon_del_tinte(blend, rgb)
    ok = TECHO_RAZON <= razon <= PISO_RAZON and PISO_SEG <= dur <= TECHO_SEG

    print('     %-26s %-10.3f %-9.2f %s'
          % ('grieta ' + go, razon, dur, 'ok' if ok else 'FUERA DE BANDA'))

    check(ok, 'el tinte de la Grieta %s queda fuera de la banda '
              '(G/R %.3f, %.2f s)' % (go, razon, dur))

# EL CONTROL: lo que habia antes de este cambio.
ANTES = razon_del_tinte(0.6, (1.0, 0.35, 0.35))
control(ANTES > PISO_RAZON,
        'el tinte que tenian las Grietas (blend 0.6, G/R %.3f): no llega ni a '
        'la mitad del camino hacia el rojo que el juego ya usa para decir '
        '"esto esta rojo" — se lee como un rosa y es justo lo reportado' % ANTES)

control(razon_del_tinte(1.0, (1.0, 0.0, 0.0)) < TECHO_RAZON,
        'pintar la Grieta de rojo pleno: es un multiply sobre un sprite que ya '
        'tiene color propio, asi que a pleno le tapa el dibujo en vez de '
        'tenirlo — y se pasa del rojo que el juego mismo usa (G/R %.3f)'
        % RAZON_ACEPTADA)

control(not (PISO_SEG <= 0.05 <= TECHO_SEG),
        'un destello de 50 ms: a 30 fps es un cuadro y medio, o sea que en una '
        'maquina lenta el golpe puede no pintar NADA')

control(not (PISO_SEG <= CADENCIA * 1.5 <= TECHO_SEG),
        'un destello mas largo que la cadencia de la daga automatica: la '
        'Grieta queda roja de corrido y se pierde el "un golpe, un destello"')


# ======================================================================
# 2. El respingo: se mueve, cruza, y vuelve exactamente
# ======================================================================
print('')
print('--- 2. el respingo ---')

check('private void HandleDamagedForShake' in GRIETA,
      'el respingo no tiene su propio oyente: colgado del de la ronda, '
      'cualquiera de los dos arrastra al otro')
check('health.OnDamaged.AddListener(HandleDamagedForShake)' in GRIETA,
      'el respingo no esta enganchado al danio')
check('IKnockbackable' not in GRIETA,
      'la Grieta empezo a aceptar empujones: un empujon la deja CORRIDA, y de '
      'su posicion cuelgan los enemigos que salen y la cerca electrica')

# UN SOLO DUENIO DE LA POSICION.
escrituras = len(re.findall(r'(?m)^\s*transform\.position = ', GRIETA))
check(escrituras == 1,
      'hay %d lugares escribiendo la posicion de la Grieta: dos duenios de una '
      'posicion es una posicion que parpadea entre dos valores' % escrituras)

flote = GRIETA[GRIETA.find('private void UpdateFloat()'):]
flote = flote[:flote.find(chr(10) + '    private', 10)]
check('UpdateHitShake()' in flote,
      'el respingo no pasa por `UpdateFloat`, que es la unica dueria de la '
      'posicion: por afuera, el sube y baja lo pisa todos los cuadros')
check('baseX + shake.x' in flote and 'baseY + bob + shake.y' in flote,
      'el desvio no se suma a la posicion de REPOSO: leer la posicion actual '
      'para moverla desde ahi es lo que deja a la Grieta corrida de su lugar')
check('floatAmplitude <= 0f && !shaking' in flote,
      'con la flotacion apagada ya no se respinga, o peor: se le clava la '
      'posicion a una Grieta que no pidio que se la toquen')

sombra = flote[flote.find('groundShadowObj == null'):]
check('shake' not in sombra,
      'la sombra copia el respingo: ahi se leen dos cosas moviendose, y la que '
      'se movio es el portal')


# ---- el modelo ----
DIST = num(GRIETA, 'private float hitShakeDistance', 'SpawnPointObjective.cs')
DUR = num(GRIETA, 'private float hitShakeDuration', 'SpawnPointObjective.cs')
OSC = num(GRIETA, 'private float hitShakeOscillations', 'SpawnPointObjective.cs')


class Portal(object):
    """Lo justo de `SpawnPointObjective` para seguir donde queda dibujado."""

    def __init__(self, dist, dur, osc, onda=None, vuelve=True):
        self.dist = dist
        self.dur = dur
        self.osc = osc
        self.onda = onda or (lambda t, osc: math.cos(t * osc * 2 * math.pi))
        self.vuelve = vuelve

        self.base = (0.0, 0.0)
        self.pos = (0.0, 0.0)
        self.timer = 0.0
        self.dir = (0.0, 0.0)
        self.rest_pending = False

    def golpe(self, desde):
        """`HandleDamagedForShake`: el desvio apunta en contra del golpe."""
        dx = self.base[0] - desde[0]
        dy = self.base[1] - desde[1]
        largo = math.hypot(dx, dy)
        if largo < 0.01:
            dx, dy, largo = 1.0, 0.0, 1.0

        self.dir = (dx / largo, dy / largo)
        self.timer = self.dur
        self.rest_pending = True

    def desvio(self, dt):
        """`UpdateHitShake`, con el orden que importa: la cuenta va ANTES de
        descontar el tiempo, asi el primer cuadro muestra el tiron entero."""
        if self.timer <= 0:
            self.rest_pending = False
            return (0.0, 0.0)

        t = 1 - self.timer / self.dur

        self.timer -= dt
        if self.timer < 0:
            self.timer = 0.0

        fade = 1 - t
        w = self.onda(t, self.osc)
        k = self.dist * fade * w

        return (self.dir[0] * k, self.dir[1] * k)

    def cuadro(self, dt):
        """Un cuadro de `UpdateFloat`, sin el sube y baja — el peor caso, que
        es una Grieta con la flotacion apagada: si esto no escribe, nadie mas
        le vuelve a tocar la posicion."""
        escribe = self.timer > 0 or self.rest_pending
        d = self.desvio(dt)

        if not escribe:
            return None

        if not self.vuelve:
            # Lo que haria un empujon de verdad: mover desde donde ESTA.
            self.pos = (self.pos[0] + d[0], self.pos[1] + d[1])
        else:
            self.pos = (self.base[0] + d[0], self.base[1] + d[1])

        return d


def correr(portal, desde=(-1.0, 0.0), fps=60.0, golpes=(0.0,), segundos=1.0):
    """Devuelve (pico, cruzo el centro, desvio final, muestras por medio vaiven)."""
    dt = 1.0 / fps
    pico = 0.0
    minimo = 0.0
    n = int(segundos * fps)
    proyecciones = []

    for i in range(n):
        ahora = i * dt
        for g in golpes:
            if abs(ahora - g) < dt / 2:
                portal.golpe(desde)

        d = portal.cuadro(dt)
        if d is None:
            continue

        proy = d[0] * portal.dir[0] + d[1] * portal.dir[1] if portal.dir != (0, 0) else 0
        proyecciones.append(proy)
        pico = max(pico, abs(proy))
        minimo = min(minimo, proy)

    final = math.hypot(portal.pos[0] - portal.base[0], portal.pos[1] - portal.base[1])
    muestras = (portal.dur / (2.0 * portal.osc)) * fps if portal.osc > 0 else 999

    return pico, minimo < -1e-6, final, muestras


# La banda del pico, en pixeles del dibujo.
PISO_PX = 1.5          # menos que esto no se distingue del sube y baja
TECHO_PX = 4.0         # mas que esto se lee como que la Grieta se movio
MUESTRAS_MIN = 2.0     # por medio vaiven, a 30 fps


def medir(nombre, portal, fps=60.0, golpes=(0.0,), segundos=1.0, mostrar=True):
    pico, cruza, final, muestras = correr(portal, fps=fps, golpes=golpes, segundos=segundos)
    pico_px = pico * PPU
    lento = (portal.dur / (2.0 * portal.osc)) * 30.0 if portal.osc > 0 else 999

    ok = (PISO_PX <= pico_px <= TECHO_PX and cruza and final < 1e-6
          and lento >= MUESTRAS_MIN and portal.dur <= CADENCIA)

    if mostrar:
        print('     %-30s pico %4.2f px  cruza %-3s  queda a %.0e u  %.1f muestras/vaiven  %s'
              % (nombre, pico_px, 'si' if cruza else 'NO', final, lento,
                 'ok' if ok else 'MAL'))

    return ok, pico_px, cruza, final, lento


print('')
print('     (muestras/vaiven medidas a 30 fps, que es el peor caso)')
ok_ahora = medir('lo puesto: %.2f u / %.2f s / %.1f' % (DIST, DUR, OSC),
                 Portal(DIST, DUR, OSC))[0]
check(ok_ahora, 'los valores del respingo no cumplen la banda')

# A 30 fps tiene que seguir cumpliendo: es la misma cuenta, pero corrida de
# verdad cuadro por cuadro.
ok30 = medir('lo puesto, a 30 fps', Portal(DIST, DUR, OSC), fps=30.0)[0]
check(ok30, 'el respingo se rompe a 30 fps')

# DOS GOLPES PEGADOS no lo corren de lugar.
_, _, _, final_doble, _ = medir('dos golpes seguidos',
                                Portal(DIST, DUR, OSC),
                                golpes=(0.0, 0.1), segundos=1.5)
check(final_doble < 1e-6,
      'con dos golpes pegados la Grieta queda corrida %.4f u de su lugar' % final_doble)

# VEINTE GOLPES de todos lados, lo peor que puede pasar en una pelea.
p = Portal(DIST, DUR, OSC)
dt = 1 / 60.0
for i in range(1200):
    if i % 7 == 0:
        ang = (i * 0.7) % (2 * math.pi)
        p.golpe((math.cos(ang) * 3, math.sin(ang) * 3))
    p.cuadro(dt)
for i in range(60):
    p.cuadro(dt)

deriva = math.hypot(p.pos[0], p.pos[1])
print('     %-30s queda a %.0e u del centro' % ('20 s de golpes de todos lados', deriva))
check(deriva < 1e-6, 'la Grieta se va de su lugar tras muchos golpes (%.4f u)' % deriva)

# ---- controles ----
control(not medir('CONTROL medio pixel', Portal(0.015, DUR, OSC), mostrar=False)[0],
        'un respingo de medio pixel: mas chico que el propio sube y baja de '
        'reposo (%.2f px), o sea invisible' % (FLOTE * PPU))

control(not medir('CONTROL 8 px', Portal(0.25, DUR, OSC), mostrar=False)[0],
        'un respingo de 8 px sobre un cuerpo de %d: ahi la Grieta ya no '
        'tiembla, se muda' % PX)

control(not medir('CONTROL 2.5 vaivenes', Portal(DIST, DUR, 2.5), mostrar=False)[0],
        'apretar 2.5 vaivenes en %.2f s: a 30 fps toca cada medio vaiven '
        'menos de dos veces, y un temblor muestreado asi se ve como un '
        'corrimiento fijo o un parpadeo' % DUR)

control(not medir('CONTROL medio segundo', Portal(DIST, 0.5, OSC), mostrar=False)[0],
        'un respingo de medio segundo: mas largo que los %.2f s de la daga '
        'automatica, asi que los respingos se empalman y la Grieta queda '
        'temblando de corrido' % CADENCIA)

control(not medir('CONTROL sin cruzar el centro',
                  Portal(DIST, DUR, OSC, onda=lambda t, o: 1.0), mostrar=False)[1 - 1],
        'un desvio que se apaga sin cruzar nunca el centro: eso es un '
        'retroceso que se desinfla, no un temblor alrededor de su posicion')

_, _, _, final_empujon, _ = medir('CONTROL como empujon de verdad',
                                  Portal(DIST, DUR, OSC, vuelve=False), mostrar=False)
control(final_empujon > 1e-6,
        'moverla desde donde ESTA en vez de desde su reposo (que es lo que '
        'hace un empujon): queda a %.3f u de su lugar despues de un solo '
        'golpe, y de la posicion del portal cuelgan los enemigos que salen de '
        'ahi y la cerca electrica' % final_empujon)

# Y EL CONTROL DE QUE EL PRIMER TIRON VA EN CONTRA DEL GOLPE.
p = Portal(DIST, DUR, OSC)
p.golpe((-1.0, 0.0))            # le pegan desde la izquierda
primero = p.cuadro(1 / 60.0)
print('')
print('     golpe desde la izquierda -> primer tiron en x = %+.4f' % primero[0])
check(primero[0] > 0, 'el primer tiron no va en contra del golpe')

control(not (-primero[0] > 0),
        'el primer tiron hacia el golpe en vez de en contra: se leeria como '
        'que la Grieta se abalanza sobre la flecha')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 8:
    print('RESULTADO: OK (lo nuevo pasa, los %d controles fallan)' % len(controles))
else:
    print('RESULTADO: MAL')
