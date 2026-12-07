# -*- coding: utf-8 -*-
"""El ataque electrico del yo-yo: que exista, que contagie, y que sea DEBIL.

LO PEDIDO

  "Este yoyo tendra la peculiaridad de agregar un ataque extra dependiendo de
   cual sea el centro de energia conectado: en el caso del centro de energia
   de la tierra que emana electricidad, su ataque especial despues de recibir
   el daño del golpe: el enemigo se queda electrificado como si fuera un
   taser que los tensa electrocutandolos por rango aleatorio dependiendo de
   la mejora que se tiene de la habilidad, y ademas ese choque electrico se
   contagiara a enemigos cercanos como si fuera un golpe con la habilidad de
   rayos electricos que caen del cielo. Estos efectos deben ser DEBILES
   porque no tiene cooldown y si lo dejamos muy fuerte podran pasarse el
   juego con el puro yoyo y ese no es el objetivo: poco daño + poco efecto de
   daño y paralisis por golpe."

LA VARA, Y ES DEL PEDIDO

  Con el yo-yo SOLO —sin flechas, sin habilidades, sin daga a los enemigos—
  una ronda NO se puede limpiar. Si se puede, esta demasiado fuerte. Eso es
  lo que mide la seccion 3, y es la unica parte de este simulador que decide
  numeros.

Y EL LOTE 9 PIDIO LO CONTRARIO EN UNA COSA

  "Mejoras de la habilidad lazo magnetico tambien deben influir en la
   intensidad del golpe especial: debe aumentar intensidad del choque
   electrico tanto en dano como en tiempo paralizado, con limite de cuanto se
   puede contagiar tambien mejorable, que empiece en 3 y termine hasta 8
   enemigos afectados, que deben estar muy cerquita uno del otro para
   contagiar, a diferencia de la electricidad del rayo que es mayor: esta se
   contagia casi cuando la colision esta por darse."

  O sea: el dano SI escala ahora. Y cabe dentro de la misma vara por las dos
  contras que el pedido trae: el contagio solo salta entre cuerpos casi
  tocandose, y la cadena se apaga al propagarse. Las dos se miden abajo, y la
  seccion 4 es nueva: la geometria del contagio, simulada con la separacion
  de verdad de `GoblinAI`.

LOS NUMEROS NO SE INVENTAN

  Daño y enfriamiento de la daga salen de la ESCENA (1-3 cada 1 s). La vida
  de los goblins tambien: las rondas de la escena van de 30 a 150. El resto
  sale de `EnergyCenterShock` y `EnergyCenterEffects`.

Los controles reproducen una version fuerte del efecto y la ausencia de
contagio, y tienen que FALLAR.

    python Tools/sim_yoyo_electrico.py
"""
import io
import math
import os
import random
import re

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, '..', 'Assets', 'Scripts')
SCENE = os.path.join(HERE, '..', 'Assets', 'Scenes', 'SampleScene.unity')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


SHOCK = read('EnergyCenterShock.cs')
CENTER = read('EnergyCenterEffects.cs')
REGISTRY = read('AbilityUpgradeRegistry.cs')
PROGRESS = read('PlayerProgress.cs')
escena = io.open(SCENE, encoding='utf-8').read()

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


def num(src, name, suf='f'):
    m = re.search(r'%s = ([0-9.]+)%s' % (name, suf), src)
    assert m, name
    return float(m.group(1))


BASE_DMG = int(num(SHOCK, 'BaseDamage', ';'))
DMG_PER_LEVEL = num(SHOCK, 'DamagePerLevel')
FALLOFF = int(num(SHOCK, 'HopFalloff', ';'))
BASE_AFFECTED = int(num(SHOCK, 'BaseAffected', ';'))
AFFECTED_PER_LEVEL = int(num(SHOCK, 'AffectedPerLevel', ';'))
STUN_PER_LEVEL = num(SHOCK, 'StunPerLevel')
STUN_MAX = num(SHOCK, 'StunMaxSeconds')
CHAIN_RANGE = num(SHOCK, 'ChainRange')
BASE_STUN = [float(x) for x in
             re.search(r'BaseStun = new Vector2\(([0-9.]+)f, ([0-9.]+)f\)', SHOCK).groups()]

MAX_LEVEL = int(num(REGISTRY, 'MaxLevel', ';'))

# El cuerpo del goblin, del prefab: su `CircleCollider2D` por la escala de su
# raiz. De aca sale todo lo del contagio, porque "muy cerquita uno del otro"
# es una medida de CUERPOS, no un numero suelto.
GOBLIN = io.open(os.path.join(HERE, '..', 'Assets', 'prefabs', 'enemies',
                              'Goblin.prefab'), encoding='utf-8').read()
# EL CUERPO ES EL COLLIDER, no el dibujo: el contagio lo detecta un
# `OverlapCircle`, que ve colliders. Y es un `BoxCollider2D` —el prefab no
# tiene ningun `m_Radius`, por eso este simulador reventaba antes de medir—,
# asi que el radio equivalente es la mitad del lado por la escala de la raiz.
#
# Se busca DENTRO del bloque del collider a proposito: el primer `m_Size` del
# archivo es el del SpriteRenderer (el dibujo, 0.53), y tomar ese da un cuerpo
# del doble del real.
_box = GOBLIN[GOBLIN.index('BoxCollider2D:'):]
RADIO_GOBLIN = (float(re.search(r'm_Size: \{x: ([0-9.]+)', _box).group(1)) / 2.0
                * float(re.search(r'm_LocalScale: \{x: ([0-9.]+)', GOBLIN).group(1)))
SEP_RADIO = num(read('GoblinAI.cs'), 'separationRadius')
SEP_PESO = num(read('GoblinAI.cs'), 'separationWeight')
ROLL_COOLDOWN = num(CENTER, 'RollDamageCooldown')

# La daga, de la escena.
bloque = escena[escena.index('  attackRange: 1.1'):]
bloque = bloque[:bloque.index('  rangeArc:')]
MIN_DMG = int(re.search(r'minDamage: (\d+)', bloque).group(1))
MAX_DMG = int(re.search(r'maxDamage: (\d+)', bloque).group(1))
SWING_COOLDOWN = float(re.search(r'attackCooldown: ([0-9.]+)', escena).group(1))

VIDAS = sorted(set(int(m) for m in re.findall(
    r'propertyPath: rounds\.Array\.data\[\d+\]\.enemyGroups\.Array\.data\[\d+\]\.stats\.maxHealth'
    r'\n      value: (\d+)', escena)))


# ======================================================================
# 1. Existe, y es una familia
# ======================================================================
print('--- la familia ---')

check('enum EnergyCenterKind' in SHOCK, 'no hay tipo de Centro')
check('Tierra' in SHOCK, 'falta el Centro de tierra')
check('switch (kind)' in SHOCK,
      'el efecto no se bifurca por tipo de Centro: el segundo Centro '
      'obligaria a desarmar esto')
check('public EnergyCenterKind Kind' in CENTER,
      'el Centro no dice de que esta hecho')

# Y solo con el yo-yo: rodando suelto el Centro no es un ataque del jugador.
check('if (yoYoActive)' in CENTER
      and 'EnergyCenterShock.OnYoYoHit' in CENTER,
      'el extra no esta atado al tiron del yo-yo')

# Despues del daño, que es el orden del pedido.
pos_damage = CENTER.index('enemyHealth.TakeDamage(damage, transform.position')
pos_shock = CENTER.index('EnergyCenterShock.OnYoYoHit')
check(pos_shock > pos_damage,
      'el chispazo va ANTES del daño del golpe; se pidio despues')

print('     un tipo por Centro, atado al tiron y despues del golpe   OK')


# ======================================================================
# 2. La mejora, el rango y el contagio
# ======================================================================
print('')
print('--- como escala ---')
print('     %-6s %-8s %-10s %-13s %s'
      % ('nivel', 'daño', 'afectados', 'daño total', 'tension (s)'))


def danio(level):
    """El dano del PRIMER chispazo, el del que recibio el golpe."""
    return max(1, int(round(BASE_DMG + DMG_PER_LEVEL * level)))


def afectados(level):
    """A cuantos llega como tope, contando al golpeado."""
    return BASE_AFFECTED + AFFECTED_PER_LEVEL * level


def danio_cadena(level, cuantos):
    """El dano TOTAL de una cadena que alcanza a `cuantos`.

    No es dano x cuantos: se apaga salto a salto, igual que la Flecha de
    Rayo (ver `HopFalloff`). Es la cuenta que permite que el dano escale sin
    que la cadena se vuelva el ataque principal."""
    base = danio(level)
    total = 0.0

    # `cuantos` puede venir fraccionario (es un promedio medido): el ultimo
    # salto cuenta su parte.
    entero = int(cuantos)
    for i in range(entero):
        total += max(1, base - FALLOFF * i)
    resto = cuantos - entero
    if resto > 0:
        total += max(1, base - FALLOFF * entero) * resto

    return total


def tension(level):
    return (min(STUN_MAX, BASE_STUN[0] + STUN_PER_LEVEL * level),
            min(STUN_MAX, BASE_STUN[1] + STUN_PER_LEVEL * level))


print('     (el "total" es con la cadena llena, apagandose salto a salto)')
for lvl in range(MAX_LEVEL + 1):
    lo, hi = tension(lvl)
    print('     %-6d %-8d %-10d %-13.2f %.2f a %.2f'
          % (lvl, danio(lvl), afectados(lvl),
             danio_cadena(lvl, afectados(lvl)), lo, hi))

# "Por rango aleatorio": tiene que ser un rango, no un numero.
check(BASE_STUN[1] > BASE_STUN[0],
      'la tension es un numero fijo, no un rango sorteado')
check('Random.Range(low, high)' in SHOCK,
      'el rango no se sortea')

# "Dependiendo de la mejora": las TRES cosas suben con el nivel. El dano
# tambien, que es lo que cambio en el lote 9.
check(danio(MAX_LEVEL) > danio(0),
      'el daño del chispazo no escala con la mejora, y el pedido lo nombra '
      'primero')
check(afectados(MAX_LEVEL) > afectados(0),
      'el tope de contagio no sube con la mejora')
check(tension(MAX_LEVEL)[1] > tension(0)[1], 'la tension no sube con la mejora')

# Y los dos extremos que el pedido dice con numero.
check(afectados(0) == 3,
      'empieza en %d afectados y el pedido dice 3' % afectados(0))
check(afectados(MAX_LEVEL) == 8,
      'termina en %d afectados y el pedido dice 8' % afectados(MAX_LEVEL))

# La cadena se apaga: ocho afectados no son ocho veces el daño.
lleno = danio_cadena(MAX_LEVEL, afectados(MAX_LEVEL))
plano = danio(MAX_LEVEL) * afectados(MAX_LEVEL)
print('     al tope: %d de daño a 8 afectados suma %.0f, no %d'
      % (danio(MAX_LEVEL), lleno, plano))
check(lleno < plano * 0.65,
      'la cadena no se apaga al propagarse: ocho afectados valen %.0f, casi '
      'lo mismo que %d veces el daño' % (lleno, afectados(MAX_LEVEL)))
check(FALLOFF >= 1, 'el chispazo no pierde daño en cada salto')

# Y la mejora tiene que poder subir de verdad: el Lazo pasaba `HasUpgrade`
# pero `GetLevel` caia al default y devolvia 0 siempre.
check('case SpecialAbilityType.EnergiaEstatica: return PlayerProgress.StaticPullUpgradePurchases;'
      in REGISTRY,
      'el nivel del Lazo sigue devolviendo 0 siempre: el escalado no haria '
      'nada')
check('StaticPullUpgradePurchases = 0;' in PROGRESS,
      'la mejora del Lazo no se reinicia al empezar de nuevo')

# "Paralisis", no congelamiento: decimas, no los segundos del hielo.
HIELO = 8.8      # `Arrow.iceFreezeHoldDuration`
print('     al tope, la tension dura %.2f s contra los %.1f s del hielo'
      % (tension(MAX_LEVEL)[1], HIELO))
check(tension(MAX_LEVEL)[1] < 1.0,
      'al tope tensa %.2f s: pasado el segundo deja de ser un trastabilleo y '
      'es un congelamiento' % tension(MAX_LEVEL)[1])

# El contagio reusa el rayo, no uno nuevo.
check('LightningBoltFx.PlayChain' in SHOCK,
      'el contagio no reusa el rayo de la Flecha de Rayo')
check('ApplyFreeze' in SHOCK,
      'la paralisis no reusa el congelamiento que ya existia')

# Y el alcance del salto es CASI CERO: "se contagia casi cuando la colision
# esta por darse". Los cuerpos se tocan a 0.64 entre centros y el
# OverlapCircle detecta por solapamiento, asi que el alcance efectivo es
# CHAIN_RANGE + el radio del goblin.
RAYO_RANGO = num(read('Arrow.cs'), 'lightningChainRadius')
print('     el chispazo salta %.2f (efectivo %.2f entre centros, y se tocan '
      'a %.2f)' % (CHAIN_RANGE, CHAIN_RANGE + RADIO_GOBLIN, RADIO_GOBLIN * 2))
print('     la Flecha de Rayo salta %.1f: %.0f veces mas'
      % (RAYO_RANGO, RAYO_RANGO / CHAIN_RANGE))
check(CHAIN_RANGE + RADIO_GOBLIN < RADIO_GOBLIN * 2 + 0.2,
      'el alcance efectivo es %.2f y los cuerpos se tocan a %.2f: no es '
      '"casi cuando la colision esta por darse"'
      % (CHAIN_RANGE + RADIO_GOBLIN, RADIO_GOBLIN * 2))
check(CHAIN_RANGE < RAYO_RANGO / 3.0,
      'el chispazo salta %.2f y el rayo %.1f: el pedido dice que el del rayo '
      'es "mayor", bastante mas' % (CHAIN_RANGE, RAYO_RANGO))


# ======================================================================
# 3. LA GEOMETRIA DEL CONTAGIO
# ======================================================================
#
# Cuantos toca la cadena de verdad no lo decide el tope: lo decide si los
# cuerpos estan lo bastante cerca. Y eso se puede simular, porque la
# separacion de los goblins esta escrita en `GoblinAI.ApplySeparation` y sus
# dos numeros salen de la escena.
print('')
print('--- a cuantos llega de verdad ---')


def horda(n, segundos=6.0, semilla=1, pasillo=None, vel=2.0, dt=1 / 50.0):
    """`n` goblins convergiendo sobre el jugador, con su separacion real.

    Reproduce `ApplySeparation` tal cual —incluido que Unity detecta por
    SOLAPAMIENTO de collider, no por distancia entre centros— y resuelve el
    encimado como lo hace la fisica. Devuelve donde quedaron."""
    rnd = random.Random(semilla)
    pos = []
    for _ in range(n):
        ang = rnd.uniform(0, math.pi * 2)
        d = rnd.uniform(4.0, 7.0)
        pos.append([math.cos(ang) * d, math.sin(ang) * d])

    t = 0.0
    while t < segundos:
        for i, pi in enumerate(pos):
            dx, dy = -pi[0], -pi[1]
            m = math.hypot(dx, dy)
            if m < 0.9:
                continue
            dx, dy = dx / m, dy / m

            px = py = 0.0
            cuenta = 0
            for j, pj in enumerate(pos):
                if i == j:
                    continue
                ax, ay = pi[0] - pj[0], pi[1] - pj[1]
                dist = math.hypot(ax, ay)
                if dist > SEP_RADIO + RADIO_GOBLIN:
                    continue
                if dist < 0.01:
                    ax, ay, dist = rnd.uniform(-1, 1), rnd.uniform(-1, 1), 0.01
                px += ax / dist / dist
                py += ay / dist / dist
                cuenta += 1

            if cuenta:
                pm = math.hypot(px, py)
                if pm > 1e-6:
                    dx += px / pm * SEP_PESO
                    dy += py / pm * SEP_PESO
                m2 = math.hypot(dx, dy)
                if m2 > 1e-6:
                    dx, dy = dx / m2, dy / m2

            pi[0] += dx * vel * dt
            pi[1] += dy * vel * dt
            if pasillo is not None:
                pi[1] = max(-pasillo, min(pasillo, pi[1]))

        for _ in range(3):
            for i in range(n):
                for j in range(i + 1, n):
                    ax = pos[i][0] - pos[j][0]
                    ay = pos[i][1] - pos[j][1]
                    d = math.hypot(ax, ay)
                    minimo = RADIO_GOBLIN * 2
                    if 1e-6 < d < minimo:
                        corr = (minimo - d) / 2
                        ax, ay = ax / d, ay / d
                        pos[i][0] += ax * corr
                        pos[i][1] += ay * corr
                        pos[j][0] -= ax * corr
                        pos[j][1] -= ay * corr
        t += dt
    return pos


def cadena(pos, alcance, tope, desde):
    """`NearestUnhit` en bucle, igual que `Electrify`."""
    efectivo = alcance + RADIO_GOBLIN
    tocados = [desde]
    actual = desde

    while len(tocados) < tope:
        mejor, mejor_d = None, 1e9
        for k, q in enumerate(pos):
            if k in tocados:
                continue
            d = math.hypot(q[0] - pos[actual][0], q[1] - pos[actual][1])
            if d <= efectivo and d < mejor_d:
                mejor, mejor_d = k, d
        if mejor is None:
            break
        tocados.append(mejor)
        actual = mejor

    return len(tocados)


def promedio_cadena(alcance, tope, n=8, semillas=12):
    largos = []
    for semilla in range(semillas):
        pos = horda(n, semilla=semilla)
        for desde in range(n):
            largos.append(cadena(pos, alcance, tope, desde))
    return sum(largos) / float(len(largos))


print('     cuerpos de %.2f de radio: se tocan a %.2f entre centros'
      % (RADIO_GOBLIN, RADIO_GOBLIN * 2))
print('')
print('     %-10s %-11s %s' % ('alcance', 'efectivo', 'a cuantos llega (de 8)'))

BARRIDO = (0.2, 0.3, CHAIN_RANGE, 0.7, 1.0, 1.6)
medidos = {}
for alcance in sorted(set(BARRIDO)):
    medidos[alcance] = promedio_cadena(alcance, 8)
    print('     %-10.2f %-11.2f %.1f'
          % (alcance, alcance + RADIO_GOBLIN, medidos[alcance]))

LLEGA = medidos[CHAIN_RANGE]
print('')
print('     con el alcance elegido (%.2f) llega a %.1f de 8'
      % (CHAIN_RANGE, LLEGA))

# El escalon: por debajo de que los cuerpos puedan tocarse, no contagia nunca.
check(medidos[0.3] <= 1.01,
      'a 0.30 de alcance el contagio ya funciona, y no deberia: el alcance '
      'efectivo (%.2f) queda por debajo de lo que dos cuerpos pueden '
      'acercarse (%.2f)' % (0.3 + RADIO_GOBLIN, RADIO_GOBLIN * 2))
check(LLEGA > 1.5,
      'con el alcance elegido el contagio no llega a nadie (%.1f): el efecto '
      'no existiria' % LLEGA)
control(medidos[1.6] > 7.0,
        'con el alcance viejo (1.6) la cadena llega a %.1f de 8 sin que los '
        'enemigos tengan que estar juntos: el pedido dice que tienen que '
        'estar "muy cerquita uno del otro"' % medidos[1.6])


# ======================================================================
# 4. LA VARA: con el puro yo-yo no se limpia una ronda
# ======================================================================
print('')
print('--- no alcanza para pasarse el juego ---')


def dps_yoyo(level, con_shock, enemigos_cerca=3):
    # OJO con `enemigos_cerca=3`: es el supuesto del lote 7 para la parte
    # FISICA del tiron y se mantiene para que la vara siga siendo comparable.
    # El chispazo, en cambio, ya no usa un supuesto: usa la medida de la
    # seccion 3.
    """Daño por segundo del yo-yo contra un grupo.

    El jugador pega al Centro cada `attackCooldown`; cada tiron roza a los
    enemigos que tenga encima, con `RollDamageCooldown` entre golpes al mismo
    bicho. Se toma UN golpe por enemigo por tiron, que es lo que entra: el
    recorrido dura medio segundo y el enfriamiento por enemigo es 0.55."""
    medio_daga = (MIN_DMG + MAX_DMG) / 2.0

    # El golpe del yo-yo vale el doble del dagazo (`damage * 2`).
    por_tiron = medio_daga * 2.0 * enemigos_cerca

    if con_shock:
        # A CUANTOS LLEGA SE MIDE, NO SE SUPONE. Antes se usaba el tope, y
        # eso infla el aporte: el tope son 8 y la geometria da %.1f.
        # Y el total no es daño x tocados — la cadena se apaga (`HopFalloff`).
        tocados = min(float(afectados(level)), LLEGA)
        por_tiron += danio_cadena(level, tocados)

    return por_tiron / SWING_COOLDOWN


def limpia_ronda(level, con_shock, vida, cantidad, segundos=90.0):
    """Si el yo-yo solo alcanza para bajar la ronda entera."""
    total = vida * cantidad
    return dps_yoyo(level, con_shock) * segundos >= total


print('     vidas de goblin en las rondas de la escena: %s' % VIDAS)
print('     la daga pega %d-%d cada %.0f s; el yo-yo vale el doble'
      % (MIN_DMG, MAX_DMG, SWING_COOLDOWN))
print('')
print('     %-8s %-14s %-14s %s' % ('nivel', 'dps sin shock', 'dps con shock', 'sube'))

for lvl in (0, MAX_LEVEL):
    sin = dps_yoyo(lvl, False)
    con = dps_yoyo(lvl, True)
    print('     %-8d %-14.1f %-14.1f %+.0f%%' % (lvl, sin, con, (con / sin - 1) * 100))

sin_tope = dps_yoyo(MAX_LEVEL, False)
con_tope = dps_yoyo(MAX_LEVEL, True)

# Tiene que MEJORAR: si no, el efecto no sirve para nada.
check(con_tope > sin_tope,
      'el chispazo no agrega nada: el yo-yo pega igual con y sin el')

# Pero no puede ser el que define la pelea.
aporte = (con_tope / sin_tope) - 1
print('     al tope, el chispazo aporta el %.0f%% del daño del yo-yo' % (aporte * 100))
# ====================== EL TECHO SUBIO, Y A PEDIDO ======================
#
# En el lote 7 este techo era 0.35, con el daño plano. El pedido del lote 9
# dice textualmente que el daño tiene que escalar, asi que el aporte sube —
# lo que NO puede pasar es que el chispazo pegue mas que el propio tiron del
# yo-yo, porque ahi deja de ser el extra y pasa a ser el ataque. O sea: por
# debajo de la mitad.
#
# Y la vara de verdad sigue siendo la de abajo, que es la del pedido: con el
# yo-yo solo, la ronda mas dura no se limpia.
check(aporte < 0.5,
      'el chispazo aporta el %.0f%% del daño: pega mas que el propio tiron '
      'del yo-yo, asi que dejo de ser un extra' % (aporte * 100))

# ====================== LA VARA DEL PEDIDO, Y QUE MIDE DE VERDAD ======================
#
# "Con el puro yoyo no se pasa el juego". Pero OJO con atribuirle eso a este
# cambio: el golpe del yo-yo ya pegaba el doble de un dagazo ANTES de que el
# chispazo existiera (`damage * 2` en `UpdateRollImpactDamage`). Si el yo-yo
# solo alcanza para una ronda, eso ya era asi.
#
# Asi que se miden las dos cosas por separado:
#   - El APORTE del chispazo, que es lo unico que este cambio controla.
#   - Y que el chispazo no sea LA DIFERENCIA entre no poder y poder limpiar
#     una ronda, que es la forma concreta en que rompería el juego.
RONDA = 8          # goblins de un grupo tipico
dura = max(VIDAS)
print('')
print('     una ronda de %d goblins de %d de vida, noventa segundos de yo-yo '
      'y nada mas:' % (RONDA, dura))

for lvl in (0, MAX_LEVEL):
    sin = limpia_ronda(lvl, False, dura, RONDA)
    con = limpia_ronda(lvl, True, dura, RONDA)
    print('        nivel %d: sin chispazo %s, con chispazo %s'
          % (lvl, 'la limpia' if sin else 'no alcanza',
             'LA LIMPIA' if con else 'no alcanza'))
    check(sin == con,
          'al nivel %d el chispazo es LA DIFERENCIA entre no poder y poder '
          'limpiar una ronda con el yo-yo solo' % lvl)
    check(not con,
          'con el yo-yo solo al nivel %d se limpia una ronda entera' % lvl)

# El control: una version fuerte del efecto, de las que se escriben solas si
# nadie mide. Cinco de daño base y cinco contagios.
def dps_fuerte(enemigos_cerca=3):
    medio_daga = (MIN_DMG + MAX_DMG) / 2.0
    por_tiron = medio_daga * 2.0 * enemigos_cerca + 5 * min(enemigos_cerca, 6)
    return por_tiron / SWING_COOLDOWN


fuerte = dps_fuerte()
limpia_fuerte = fuerte * 90.0 >= dura * RONDA
print('        con un efecto fuerte (5 de daño, 5 contagios): %s'
      % ('LA LIMPIA' if limpia_fuerte else 'no alcanza'))

control(limpia_fuerte,
        'con el efecto fuerte el yo-yo solo limpia la ronda — que es '
        'exactamente lo que el pedido dice que no puede pasar')

# Y el otro control: sin contagio, el chispazo solo toca al golpeado. Se
# reproduce poniendo los contagios en cero y midiendo a cuantos llega.
def tocados(level, con_contagio):
    if not con_contagio:
        return 1.0
    return min(float(afectados(level)), LLEGA)


sin_contagio = tocados(MAX_LEVEL, False)
con_contagio = tocados(MAX_LEVEL, True)
print('     al tope el chispazo toca a %.1f enemigos; sin contagio tocaria a %.0f'
      % (con_contagio, sin_contagio))
check(con_contagio > sin_contagio,
      'el chispazo no se propaga: toca a los mismos %.1f con y sin contagio'
      % con_contagio)
control(sin_contagio == 1,
        'sin contagio el chispazo tocaria a uno solo, y la mitad del pedido '
        'era que se propague a los de al lado')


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
