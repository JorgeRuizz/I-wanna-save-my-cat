# -*- coding: utf-8 -*-
"""
Simula a la Arania interceptando Flechas de Luz, igual que
`SpiderAI.GuardAgainstLightArrows` + `ShootInterceptor` + `InterceptPoint` y el
vuelo de `SpiderWebShot`.

QUE COMPRUEBA
  1. Que el adelanto sirva: apuntar a donde la flecha VA tiene que acertar
     bastante mas que apuntar a donde ESTA.
  2. Que no sea una garantia. Si la Arania acertara casi siempre, la habilidad
     volveria a ser la prohibicion que se vino a sacar.
  3. Que el fallo sorteado de verdad falle: el angulo que se le corre tiene que
     alcanzar para errarle a un ovillo de 0.28 de radio.
  4. Que una flecha a toda carga —que vuela al doble que la tela— se escape
     mucho mas seguido que una floja. Esa es la salida que el jugador tiene.

Los numeros salen de `SpiderAI` (WebShotSpeed 7, LightArrowGuardRadius 4.5,
InterceptMissChance 0.15), de `SpiderWebShot` (InterceptRadius 0.28) y de
`PlayerAttack` (velocidad de flecha 4 a 14 segun la carga).
"""
import math
import random
import sys

WEB_SPEED = 7.0
GUARD_RADIUS = 4.5
INTERCEPT_RADIUS = 0.28
ARROW_RADIUS = 0.08           # el collider de la flecha, chico
MISS_CHANCE = 0.15
MISS_ANGLE = (14.0, 32.0)
MUZZLE = 0.5                  # origin + direction * 0.5
DT = 1.0 / 60.0
WEB_LIFETIME = 2.2

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def rotate(v, degrees):
    r = math.radians(degrees)
    c, s = math.cos(r), math.sin(r)
    return (v[0] * c - v[1] * s, v[0] * s + v[1] * c)


def intercept_point(origin, target, tvel, speed):
    """`SpiderAI.InterceptPoint`, tal cual."""
    tx, ty = target[0] - origin[0], target[1] - origin[1]

    a = tvel[0] * tvel[0] + tvel[1] * tvel[1] - speed * speed
    b = 2.0 * (tx * tvel[0] + ty * tvel[1])
    c = tx * tx + ty * ty

    t = -1.0

    if abs(a) < 1e-4:
        if abs(b) > 1e-4:
            t = -c / b
    else:
        disc = b * b - 4.0 * a * c
        if disc >= 0.0:
            root = math.sqrt(disc)
            t1 = (-b + root) / (2.0 * a)
            t2 = (-b - root) / (2.0 * a)
            cands = [x for x in (t1, t2) if x > 0.0]
            t = min(cands) if cands else -1.0

    if t <= 0.0:
        return target, False

    return (target[0] + tvel[0] * t, target[1] + tvel[1] * t), True


def intento(spider, arrow_pos, arrow_dir, arrow_speed, adelantar, con_fallo, rng):
    """Un intento completo. Devuelve True si la tela toca la flecha."""
    avx = arrow_dir[0] * arrow_speed
    avy = arrow_dir[1] * arrow_speed

    if adelantar:
        aim, _ = intercept_point(spider, arrow_pos, (avx, avy), WEB_SPEED)
    else:
        aim = arrow_pos

    dx, dy = aim[0] - spider[0], aim[1] - spider[1]
    n = math.hypot(dx, dy)
    if n < 1e-4:
        return False
    d = (dx / n, dy / n)

    if con_fallo and rng.random() < MISS_CHANCE:
        off = rng.uniform(*MISS_ANGLE)
        if rng.random() < 0.5:
            off = -off
        d = rotate(d, off)

    wx, wy = spider[0] + d[0] * MUZZLE, spider[1] + d[1] * MUZZLE
    ax, ay = arrow_pos

    alcance = INTERCEPT_RADIUS + ARROW_RADIUS
    t = 0.0

    while t < WEB_LIFETIME:
        wx += d[0] * WEB_SPEED * DT
        wy += d[1] * WEB_SPEED * DT
        ax += avx * DT
        ay += avy * DT

        if math.hypot(wx - ax, wy - ay) <= alcance:
            return True

        t += DT

    return False


def tanda(arrow_speed, adelantar, con_fallo, n=4000, semilla=11):
    """Flechas que entran al radio de guardia desde angulos y distancias al
    azar, apuntando a pasar cerca de la Arania."""
    rng = random.Random(semilla)
    spider = (0.0, 0.0)
    aciertos = 0

    for _ in range(n):
        # La flecha aparece en el borde del radio de guardia...
        ang = rng.uniform(0, math.tau)
        d = rng.uniform(GUARD_RADIUS * 0.6, GUARD_RADIUS)
        pos = (math.cos(ang) * d, math.sin(ang) * d)

        # ...viajando hacia la zona de la Arania, con algo de desvio: el
        # jugador apunta a la Arania pero no siempre la tiene de frente.
        hacia = math.atan2(-pos[1], -pos[0]) + math.radians(rng.uniform(-25, 25))
        direccion = (math.cos(hacia), math.sin(hacia))

        if intento(spider, pos, direccion, arrow_speed, adelantar, con_fallo, rng):
            aciertos += 1

    return aciertos / float(n)


print("=" * 72)
print("Arania interceptando Flechas de Luz")
print("=" * 72)
print("")
print("  %-16s %-14s %-14s %s"
      % ("flecha", "sin adelanto", "con adelanto", "con adelanto+fallo"))

resultados = {}

for nombre, v in (("floja (4)", 4.0), ("media (9)", 9.0), ("a full (14)", 14.0)):
    sin_ad = tanda(v, adelantar=False, con_fallo=False)
    con_ad = tanda(v, adelantar=True, con_fallo=False)
    final = tanda(v, adelantar=True, con_fallo=True)

    resultados[nombre] = (sin_ad, con_ad, final)

    print("  %-16s %-14.1f%% %-14.1f%% %.1f%%"
          % (nombre, sin_ad * 100, con_ad * 100, final * 100))

# ----------------------------------------------------------------
# 1. El adelanto tiene que servir para algo.
# ----------------------------------------------------------------
for nombre, (sin_ad, con_ad, _) in resultados.items():
    chequear(con_ad > sin_ad + 0.05,
             "con flecha %s el adelanto no mejora nada (sin %.1f%%, con %.1f%%): "
             "la cuadratica no estaria sirviendo" % (nombre, sin_ad * 100, con_ad * 100))

# ----------------------------------------------------------------
# 2. No puede ser una garantia, ni un adorno.
# ----------------------------------------------------------------
print("")
print("-" * 72)

for nombre, (_, _, final) in resultados.items():
    # El techo es 0.90 y no 0.85 porque 0.85 es EXACTAMENTE lo que el pedido
    # especifica para el caso en que la cuenta no falla sola (fallo sorteado
    # del 10 al 20%): exigir menos seria exigir otra cosa que la pedida.
    chequear(final < 0.90,
             "con flecha %s la Arania intercepta el %.1f%% : eso es la "
             "prohibicion de antes con mas pasos" % (nombre, final * 100))
    chequear(final > 0.10,
             "con flecha %s solo intercepta el %.1f%% : la habilidad no se "
             "notaria" % (nombre, final * 100))

    print("  %-16s intercepta %.1f%%, se escapa %.1f%%"
          % (nombre, final * 100, (1 - final) * 100))

# ----------------------------------------------------------------
# 3. El fallo sorteado tiene que fallar de verdad.
# ----------------------------------------------------------------
print("")
print("-" * 72)
print("El fallo sorteado")

rng = random.Random(5)
spider = (0.0, 0.0)
# Un tiro facil, de frente y lento: sin desvio este no falla nunca.
pos, direccion, v = (3.0, 0.0), (-1.0, 0.0), 5.0

limpio = sum(1 for _ in range(500)
             if intento(spider, pos, direccion, v, True, False, rng))

desviados = 0
for _ in range(500):
    off = rng.uniform(*MISS_ANGLE)
    if rng.random() < 0.5:
        off = -off

    dx, dy = pos[0] - spider[0], pos[1] - spider[1]
    n = math.hypot(dx, dy)
    d = rotate((dx / n, dy / n), off)

    wx, wy = spider[0] + d[0] * MUZZLE, spider[1] + d[1] * MUZZLE
    ax, ay = pos
    avx, avy = direccion[0] * v, direccion[1] * v

    pego = False
    t = 0.0
    while t < WEB_LIFETIME:
        wx += d[0] * WEB_SPEED * DT
        wy += d[1] * WEB_SPEED * DT
        ax += avx * DT
        ay += avy * DT
        if math.hypot(wx - ax, wy - ay) <= INTERCEPT_RADIUS + ARROW_RADIUS:
            pego = True
            break
        t += DT

    if pego:
        desviados += 1

print("   tiro limpio y de frente: acierta %d de 500" % limpio)
print("   el mismo tiro, desviado: acierta %d de 500" % desviados)

chequear(limpio > 480,
         "el tiro facil solo acierta %d de 500: el adelanto esta mal" % limpio)
chequear(desviados < 25,
         "el desvio de %.0f a %.0f grados igual acierta %d de 500: el 'fallo' "
         "no falla" % (MISS_ANGLE[0], MISS_ANGLE[1], desviados))

# ----------------------------------------------------------------
# 4. La flecha cargada es la salida del jugador.
# ----------------------------------------------------------------
floja = resultados["floja (4)"][2]
full = resultados["a full (14)"][2]

chequear(full < floja - 0.05,
         "cargar la flecha no ayuda: a full la frenan el %.1f%% y floja el "
         "%.1f%%" % (full * 100, floja * 100))

# El fallo sorteado tiene que estar en la banda pedida.
chequear(0.10 <= MISS_CHANCE <= 0.20,
         "el fallo sorteado es del %.0f%%, fuera de la banda 10-20%% pedida"
         % (MISS_CHANCE * 100))

print("")
print("-" * 72)
print("   cargar el arco paga: a full se escapa %.1f%% contra %.1f%% de una floja"
      % ((1 - full) * 100, (1 - floja) * 100))

print("")
print("=" * 72)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - la Arania intercepta, pero se le escapan")
