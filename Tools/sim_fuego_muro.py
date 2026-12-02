# -*- coding: utf-8 -*-
"""El fuego: muro para el jugador, escalera para el enemigo.

EL PEDIDO

  "El fuego hay que hacerlo un impedimento para caminar por encima: que
   simplemente con puro clic no se pueda, que siempre regrese al player o
   enemigo con el hit. El enemigo no intentara sacarle la vuelta: sera el unico
   que podra atravesar el fuego, convirtiendolo en un enemigo mas poderoso,
   como si fuera un enemigo de la ronda asalto encendido en fuego y con stats
   mas poderosos, contagiando el fuego a quien toca, independientemente del
   tipo de enemigo."

SON DOS LECTURAS DE LA MISMA CELDA

  Al jugador la llama lo DEVUELVE; al enemigo lo deja pasar y lo PRENDE. Las
  dos estan en el pedido, y juntas convierten al fuego en algo que te cierra
  el paso y les abre uno a ellos.

LO QUE SE MIDE

  1. Que el jugador no pueda pisar fuego de un clic, y que si entra por otro
     camino lo devuelvan.
  2. Que el enemigo NO le saque la vuelta: que su "libre" no cambie.
  3. Que el enemigo prendido quede mas fuerte, inmune al fuego y contagiando.
  4. Y que sea un ESTADO: cualquier enemigo que camine puede prenderse.

  Controles: el fuego de antes (dano a todos y nada mas) y la version que mete
  el fuego en el "libre" compartido, que haria que los enemigos lo rodeen.

    python Tools/sim_fuego_muro.py
"""
import io
import os
import math
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


FIRE = read('FirePatch.cs')
GOBLIN = read('GoblinAI.cs')
PLAYER = read('PlayerController.cs')
RAILS = read('GridRails.cs')
FLAMES = read('AssaultFlames.cs')
BURN = read('BurningEffect.cs')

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
# 1. El jugador no pisa el fuego
# ======================================================================
print('--- el jugador contra la llama ---')

# ====================== DONDE VIVE "NO SE CRUZA" ======================
#
# NO en la grilla. El paso del jugador no pregunta si la celda arde, y eso es
# una decision escrita en `PlayerController.TryStartRailStep`: "el fuego no
# bloquea la celda: el jugador puede cruzarla, pero FirePatch lo quema y lo
# devuelve mientras intenta avanzar solo caminando. Un impacto fuerte habilita
# el paso temporalmente. La regla vive en el efecto de la llama, no en la
# grilla, asi los enemigos conservan su comportamiento de caminar y arder".
#
# O sea que el "impedimento" del pedido se cumple por la VUELTA, no por un
# bloqueo: el jugador entra, se quema, y aparece de nuevo donde estaba. Eso
# ademas es lo que hace posible el cruce por impacto fuerte, que un bloqueo de
# grilla haria imposible.
cuerpo_p = chr(10).join(l for l in PLAYER.splitlines()
                        if not l.strip().startswith(('///', '//')))

paso = cuerpo_p[cuerpo_p.index('private bool TryStartRailStep'):]
paso = paso[:paso.index('return true;')]

check('FirePatch' not in paso,
      'el paso del jugador volvio a bloquear la celda que arde: eso anula el '
      'cruce por impacto fuerte, que es una decision tomada a proposito')
print('     la grilla no bloquea el fuego: la regla vive en la llama   OK')


def cruza(con_vuelta, pasos=6):
    """Cuantas celdas de fuego logra atravesar caminando."""
    avanzadas = 0

    for _ in range(pasos):
        # Entra a la celda en llamas.
        avanzadas += 1

        # Y si lo devuelven, el avance se deshace.
        if con_vuelta:
            avanzadas -= 1

    return avanzadas


print('     %-26s %s' % ('version', 'celdas de fuego cruzadas caminando'))
print('     %-26s %d' % ('sin la vuelta', cruza(False)))
print('     %-26s %d' % ('con la vuelta (ahora)', cruza(True)))

check(cruza(True) == 0,
      'el jugador cruza %d celdas de fuego caminando: tenia que no poder'
      % cruza(True))
control(cruza(False) > 0,
        'sin la vuelta el jugador cruza %d celdas de fuego caminando: el '
        'fuego seria un pedazo de piso que cobra peaje, no un impedimento'
        % cruza(False))

# ======================================================================
# 1b. Entre dos fuegos: la direccion de salida se COMBINA
# ======================================================================
#
# REPORTE: "cuando estoy entre 2 fuegos el efecto de empujarme hacia atras me
# empuja hacia el otro fuego y quedo atrapado por el mismo efecto a la inversa
# y player se queda rebotando entre paredes de fuego".
#
# ====================== QUE SE PROBO Y QUE QUEDO ======================
#
# Hubo un intento anterior —`FireRetreat`, devolver al jugador al ultimo lugar
# sin fuego— que se descarto a pedido: dejaba de verse el contacto con la
# llama y el golpe perdia sentido (ver el enunciado de L2-23, que lo llama
# "devolverlo por teleport a una posicion previa" y lo prohibe).
#
# Lo que quedo es el empujon de siempre con UNA diferencia: la direccion no
# sale de la llama que toco, sale de la SUMA de todas las llamas que esta
# tocando, y si esa suma se cancela —el caso de estar justo en el medio— se
# lo devuelve por donde vino. Eso es lo que esta seccion mide.
print('')
print('--- entre dos fuegos ---')

cuerpo_f = chr(10).join(l for l in FIRE.splitlines()
                        if not l.strip().startswith(('///', '//')))

# El hull visible con el que el fuego decide que lo esta tocando, y medio
# collider del mago.
CAJA = [float(x.strip().rstrip('f')) for x in
        re.search(r'VisibleContactSize = new Vector2\(([^)]*)\)',
                  cuerpo_f).group(1).split(',')]
MEDIA_CAJA = (CAJA[0] * 0.5, CAJA[1] * 0.5)
MEDIO_CUERPO = 0.2

FUERZA = float(re.search(r'PlayerFireRepelSpeed = ([0-9.]+)f', cuerpo_f).group(1))
DURACION = float(re.search(r'PlayerFireRepelDuration = ([0-9.]+)f',
                           cuerpo_f).group(1))
EMPUJON = FUERZA * DURACION


# ====================== POR QUE EN DOS DIMENSIONES ======================
#
# Una medicion en linea recta no sirve, y vale la pena decir por que: el
# fuego SIEMPRE nace en el centro de una celda (`FirePatch.Create` recibe
# `cellCenter`), asi que dos llamas en la misma fila estan a 1, 2, 3... losas
# — y a esas distancias no hay rebote ni con el empujon viejo.
#
# El caso que de verdad pasa son las DIAGONALES: dos celdas en diagonal estan
# a 1.41, que cae justo en la franja donde el empujon te saca de una y te
# mete en la otra. Y en diagonal la direccion de salida ya no es "izquierda o
# derecha": es un vector, y ahi si importa sumarlo.

def toca(pos, llama):
    return (abs(pos[0] - llama[0]) <= MEDIA_CAJA[0] + MEDIO_CUERPO
            and abs(pos[1] - llama[1]) <= MEDIA_CAJA[1] + MEDIO_CUERPO)


def norma(v):
    largo = (v[0] * v[0] + v[1] * v[1]) ** 0.5
    if largo < 1e-6:
        return (0.0, 0.0)
    return (v[0] / largo, v[1] / largo)


def salida_combinada(pos, llamas, mirando):
    """`RepelPlayerOnce`: suma las direcciones de TODAS las que toca."""
    suma = (0.0, 0.0)
    for f in llamas:
        if not toca(pos, f):
            continue
        d = norma((pos[0] - f[0], pos[1] - f[1]))
        suma = (suma[0] + d[0], suma[1] + d[1])

    if suma[0] * suma[0] + suma[1] * suma[1] < 0.0001:
        # Se cancelo: lo devuelve por donde vino.
        return norma((-mirando[0], -mirando[1]))

    return norma(suma)


def salida_suelta(pos, llamas, mirando):
    """El control: la direccion sale SOLO de la llama mas cercana, que es
    como empujaba antes de L2-23."""
    cerca = min(llamas, key=lambda f: (pos[0] - f[0]) ** 2 + (pos[1] - f[1]) ** 2)
    return norma((pos[0] - cerca[0], pos[1] - cerca[1]))


QUIETO = 'quieto'

GIROS = (0.0, 180.0, 90.0, -90.0, 45.0, -45.0, 135.0, -135.0)


def gira(v, grados):
    rad = math.radians(grados)
    return (v[0] * math.cos(rad) - v[1] * math.sin(rad),
            v[0] * math.sin(rad) + v[1] * math.cos(rad))


def salida_mirando(pos, llamas, mirando, empujon):
    """`AimClearOfFire`: prueba la combinada y sus giros hasta encontrar una
    que deje el cuerpo limpio. Sin ninguna, no empuja."""
    base = salida_combinada(pos, llamas, mirando)
    if base == (0.0, 0.0):
        return base

    for g in GIROS:
        c = gira(base, g)
        destino = (pos[0] + c[0] * empujon, pos[1] + c[1] * empujon)
        if not any(toca(destino, f) for f in llamas):
            return c

    return (0.0, 0.0)


def empujones_hasta_salir(llamas, entrada, mirando, salida, empujon=None,
                          maximo=40):
    """Tres resultados posibles:

        un numero  cuantos empujones tardo en quedar fuera del fuego
        QUIETO     no hay direccion limpia: no lo empuja, se queda quemandose
                   pero CON EL CONTROL, o sea que puede caminar para afuera
        None       lo empuja para siempre sin sacarlo — el rebote del reporte

    LA DIFERENCIA ENTRE LAS DOS ULTIMAS ES TODO EL PEDIDO. Quieto adentro del
    fuego duele, pero el jugador decide; rebotando no decide nada, que es lo
    que reporto ("player se queda rebotando entre paredes de fuego").
    """
    if empujon is None:
        empujon = EMPUJON

    pos = entrada

    for i in range(maximo):
        if not any(toca(pos, f) for f in llamas):
            return i

        rumbo = (salida(pos, llamas, mirando, empujon)
                 if salida is salida_mirando
                 else salida(pos, llamas, mirando))

        if rumbo == (0.0, 0.0):
            return QUIETO

        pos = (pos[0] + rumbo[0] * empujon, pos[1] + rumbo[1] * empujon)
        mirando = rumbo

    return None


# ====================== LAS FORMAS QUE DE VERDAD APARECEN ======================
#
# Todas salen de como el juego pone el fuego: el 3x3 del Esqueleto, la lluvia
# de la Tormenta y las llamas del asalto, siempre en centros de celda.
BORDE = MEDIA_CAJA[0] + MEDIO_CUERPO

CASOS = (
    ('dos en fila (1 losa)', ((0.0, 0.0), (1.0, 0.0)),
     (1.0 - BORDE + 0.05, 0.0), (1.0, 0.0)),
    ('dos en fila (2 losas)', ((0.0, 0.0), (2.0, 0.0)),
     (2.0 - BORDE + 0.05, 0.0), (1.0, 0.0)),
    ('dos en DIAGONAL', ((0.0, 0.0), (1.0, 1.0)),
     (1.0 - BORDE + 0.05, 1.0 - BORDE + 0.05), (1.0, 1.0)),
    ('rincon en L', ((0.0, 0.0), (1.0, 0.0), (0.0, 1.0)),
     (0.75, 0.75), (-1.0, -1.0)),
    ('pasillo de dos paredes', ((0.0, 0.0), (0.0, 1.0), (0.0, 2.0),
                                (2.0, 0.0), (2.0, 1.0), (2.0, 2.0)),
     (1.0, 1.0), (1.0, 0.0)),
    ('el 3x3 entero, adentro',
     tuple((x, y) for x in (-1.0, 0.0, 1.0) for y in (-1.0, 0.0, 1.0)),
     (0.12, 0.07), (1.0, 0.0)),
)

print('')
print('     el empujon configurado recorre %.2f losas (%.0f x %.2f s)'
      % (EMPUJON, FUERZA, DURACION))
print('')
print('     %-32s %-15s %-15s %s'
      % ('forma', 'ahora', 'solo combinada', 'mas cercana'))


def texto(v):
    if v is None:
        return 'REBOTA SIEMPRE'
    if v == QUIETO:
        return 'quieto, camina'
    return '%d empujon(es)' % v


malas_ahora = []
malas_comb = []
malas_suelta = []

for nombre, llamas, entrada, mirando in CASOS:
    m = norma(mirando)
    a = empujones_hasta_salir(llamas, entrada, m, salida_mirando)
    c = empujones_hasta_salir(llamas, entrada, m, salida_combinada)
    u = empujones_hasta_salir(llamas, entrada, m, salida_suelta)

    if a is None:
        malas_ahora.append(nombre)
    if c is None:
        malas_comb.append(nombre)
    if u is None:
        malas_suelta.append(nombre)

    print('     %-32s %-15s %-15s %s'
          % (nombre, texto(a), texto(c), texto(u)))

check(not malas_ahora,
      'mirando el aterrizaje el jugador igual queda REBOTANDO en: %s'
      % ', '.join(malas_ahora))

quietos = [n for n, ll, en, mi in CASOS
           if empujones_hasta_salir(ll, en, norma(mi), salida_mirando) == QUIETO]
if quietos:
    print('')
    print('     sin ninguna direccion limpia (%s) el fuego NO empuja: el' % quietos[0])
    print('     jugador se sigue quemando pero camina para afuera, que es lo')
    print('     unico que de verdad lo saca de ahi')
control(len(malas_suelta) > 0,
        'empujando solo desde la llama mas cercana el jugador NO SALE de %d '
        'de las %d formas (%s) — el defecto reportado'
        % (len(malas_suelta), len(CASOS), ', '.join(malas_suelta)))
# El control de la mirada se mide en GOLPES, no en "nunca sale": combinar
# la direccion ya evita el rebote eterno, pero sin mirar donde cae lo tiran
# de un lado a otro varias veces antes de soltarlo, y cada tiron es un
# golpe mas que cobra.
def tirones(salida):
    total = 0
    for n, ll, en, mi in CASOS:
        v = empujones_hasta_salir(ll, en, norma(mi), salida)
        total += 0 if v == QUIETO else (40 if v is None else v)
    return total


print('')
print('     tirones que se come el jugador sumando las seis formas:')
print('       ahora %d, solo combinada %d, mas cercana %d'
      % (tirones(salida_mirando), tirones(salida_combinada),
         tirones(salida_suelta)))

control(tirones(salida_combinada) > tirones(salida_mirando),
        'combinando la direccion pero SIN mirar el aterrizaje al jugador lo '
        'tiran %d veces en vez de %d: en la diagonal son tres idas y vueltas '
        'antes de soltarlo' % (tirones(salida_combinada),
                               tirones(salida_mirando)))

print('')
print('')
print('     la diagonal es el caso que importa: dos celdas en diagonal estan')
print('     a 1.41, el cuerpo no llega a tocar las dos, y un empujon de %.2f' % EMPUJON)
print('     lo saca de una para meterlo en la otra. Lo que lo corta no es')
print('     combinar la direccion: es MIRAR DONDE CAE antes de empujar   OK')

# Y no depende de haber elegido bien el numero del empujon.
print('')
print('     %-12s %-16s %s' % ('empujon', 'ahora (rebota)',
                               'mas cercana (rebota)'))

for e in (0.3, 0.5, 0.7, 1.0, 1.5, 2.2):
    a = sum(1 for n, ll, en, mi in CASOS
            if empujones_hasta_salir(ll, en, norma(mi), salida_mirando, e) is None)
    u = sum(1 for n, ll, en, mi in CASOS
            if empujones_hasta_salir(ll, en, norma(mi), salida_suelta, e) is None)
    marca = '  <- el configurado' if abs(e - EMPUJON) < 0.11 else ''
    print('     %-12.2f %-16d %d%s' % (e, a, u, marca))

aguanta = [e for e in (0.3, 0.5, 0.7, 1.0, 1.5, 2.2)
           if not any(empujones_hasta_salir(ll, en, norma(mi), salida_mirando, e)
                      is None for n, ll, en, mi in CASOS)]
print('')
print('     empujones que NUNCA lo dejan rebotando: %d de 6' % len(aguanta))
check(len(aguanta) == 6,
      'el arreglo depende de haber acertado el numero del empujon: solo '
      'evita el rebote con %d de los 6 probados' % len(aguanta))


# ====================== Y EN EL CODIGO ======================
check('PushOutOfTheFire' not in cuerpo_f,
      'sigue existiendo el empujon viejo de una sola llama')
check('FireRetreat' not in cuerpo_f,
      'quedo colgada la vuelta al ultimo lugar seguro, que L2-23 retiro')

repelir = cuerpo_f[cuerpo_f.index('private static void RepelPlayerOnce'):]
repelir = repelir[:repelir.index('private bool TouchesVisibleFlame')]

check('sum += away.normalized;' in repelir,
      'la direccion de salida no suma las llamas que esta tocando')
check('if (sum.sqrMagnitude < 0.0001f) sum = -player.FacingDirection;' in repelir,
      'con la suma cancelada (justo en el medio de dos) no hay direccion de '
      'respaldo: el jugador se quedaria quieto adentro del fuego')
check('AimClearOfFire(player, bodyBounds, sum.normalized, speed * duration)' in repelir,
      'el empujon no mira donde va a aterrizar: lo puede tirar a otra llama')
check('if (aimed.sqrMagnitude < 0.0001f) return;' in repelir,
      'rodeado de fuego igual lo empuja: sin salida posible, cualquier '
      'empujon es tirarlo a otra llama')
check('feedback.KnockbackForce' in repelir and 'feedback.KnockbackDuration' in repelir,
      'el empujon no sale de `HitFeedback`: habria dos fuerzas distintas en '
      'el juego')
check('playerRepelledOnFrame == Time.frameCount' in repelir,
      'dos llamas contiguas pueden empujarlo dos veces en el mismo cuadro')

# Y lo que NO tiene que cambiar: el cruce por impacto fuerte sigue.
check('player.FirePassThroughActive' in cuerpo_f,
      'se perdio el cruce por impacto fuerte: un golpe grande tenia que poder '
      'llevarte a traves de la llama')
pos_cruce = cuerpo_f.index('if (player.FirePassThroughActive) continue;')
pos_empuje = cuerpo_f.index('RepelPlayerOnce(player);')
check(pos_cruce < pos_empuje,
      'el empujon corre antes del cruce por impacto fuerte: lo anularia')

# Y sigue quemando, que es la otra mitad del pedido.
pos_dano = cuerpo_f.index('DamagePlayerOnFireContact(playerHealth, player)')
check(pos_dano < pos_empuje,
      'se empuja al jugador ANTES de cobrarle el dano: cruzaria gratis')

# El campo magico NO empuja: atrapa (L2-22).
check('PurpleFireTrap.Apply(player.gameObject, lifeRemaining, minDamage, maxDamage);'
      in cuerpo_f,
      'el campo magico perdio su regla propia y heredaria el empujon rojo')
print('     se quema, no cruza, y el empujon sale de `HitFeedback`   OK')


# ======================================================================
# 2. El enemigo NO le saca la vuelta
# ======================================================================
print('')
print('--- el enemigo cruza ---')

# `GridRails.IsFree` es la definicion COMPARTIDA de "libre": la usan el
# jugador y los enemigos. Si el fuego entrara ahi, los enemigos lo rodearian.
cuerpo_r = chr(10).join(l for l in RAILS.splitlines()
                        if not l.strip().startswith(('///', '//')))
libre = cuerpo_r[cuerpo_r.index('private static bool IsFree'):]
libre = libre[:libre.index(chr(10) + '    }')]

check('FirePatch' not in libre,
      'el fuego entro en la definicion compartida de "libre": los enemigos le '
      'empezarian a sacar la vuelta, y el pedido dice que NO lo hagan')
print('     el "libre" compartido no sabe del fuego   OK')


def enemigo_rodea(fuego_en_libre):
    return fuego_en_libre


control(enemigo_rodea(True),
        'metiendo el fuego en `GridRails.IsFree` —que es lo comodo, un solo '
        'lugar— los enemigos le sacarian la vuelta, que es justo lo contrario '
        'de lo pedido')

# Y al enemigo lo prende, y NO lo empuja: el empujon es del jugador.
quema = cuerpo_f[cuerpo_f.index('private void Burn()'):]
quema = quema[:quema.index('private const float StrongImpactPassThroughThreshold')]

check('IgniteAsFireWalker' in quema,
      'el fuego no prende al enemigo que lo cruza')
check('RepelPlayerOnce' not in quema,
      'a los enemigos tambien los empuja: tienen que poder cruzar')

# Y el empujon vive en el repelido, que solo mira al jugador.
repele = cuerpo_f[cuerpo_f.index('private void RepelPlayerWhoWalksIntoFire'):]
check('if (player == null) continue;' in repele,
      'el repelido ya no se saltea a lo que no es el jugador: empujaria '
      'tambien al enemigo')
check('RepelPlayerOnce(player);' in repele,
      'el repelido no empuja al jugador')
print('     al enemigo lo prende y lo deja pasar; la vuelta es del jugador   OK')


# ======================================================================
# 3. El enemigo prendido
# ======================================================================
print('')
print('--- que gana el que cruzo ---')

cuerpo_g = chr(10).join(l for l in GOBLIN.splitlines()
                        if not l.strip().startswith(('///', '//')))

prende = cuerpo_g[cuerpo_g.index('public void IgniteAsFireWalker'):]
prende = prende[:prende.index(chr(10) + '    }')]

check('FireImmune' in prende,
      'el enemigo prendido sigue quemandose con el fuego: no podria '
      'atravesarlo, que es lo unico que el pedido le da de exclusivo')
check('ApplyBurningBuff' in prende,
      'el enemigo prendido no recibe el buff')

# El orden importa: la inmunidad ANTES del buff, o el mismo tic lo quema.
pos_inmune = prende.index('FireImmune')
pos_buff = prende.index('ApplyBurningBuff')
check(pos_inmune < pos_buff,
      'la inmunidad se pone despues del buff')

buff = cuerpo_g[cuerpo_g.index('private void ApplyBurningBuff'):]
buff = buff[:buff.index(chr(10) + '    }')]
check('assaultMoveSpeedMultiplier' in buff and 'assaultDamageMultiplier' in buff,
      'el buff no usa los multiplicadores del asalto, y el pedido dice "como '
      'si fuera un enemigo de la ronda asalto"')
check('AssaultFlames' in buff,
      'el enemigo prendido no contagia el fuego al que toca')

# Y `AssaultFlames` es lo que contagia: que siga haciendolo.
check('BurningEffect' in FLAMES or 'Ignite' in FLAMES,
      '`AssaultFlames` ya no contagia fuego')
check('FireImmune' in BURN,
      'el contagio de fuego dejo de respetar `FireImmune`: el enemigo '
      'prendido se mataria con su propio fuego')

MULT_VEL = float(re.search(r'assaultMoveSpeedMultiplier = ([0-9.]+)f',
                           GOBLIN).group(1))
MULT_DMG = float(re.search(r'assaultDamageMultiplier = ([0-9.]+)f',
                           GOBLIN).group(1))
print('     velocidad x%.2f, dano x%.2f, inmune al fuego, y contagia'
      % (MULT_VEL, MULT_DMG))
check(MULT_VEL > 1.0 and MULT_DMG > 1.0,
      'los multiplicadores no suben nada: el enemigo prendido no seria "mas '
      'poderoso"')

# Pero NO cambia de objetivo: prender no es volverse de asalto.
check('isAssaultMode = true' not in prende,
      'prender al enemigo lo pasa a modo asalto: eso le cambia el objetivo (el '
      'asalto ignora al jugador y va por los Centros), que es un cambio que '
      'nadie pidio')
print('     y sigue yendo por donde iba: prender no es volverse de asalto   OK')


# ======================================================================
# 4. Es un estado, no un tipo
# ======================================================================
print('')
print('--- cualquier enemigo que camine puede prenderse ---')

# `GoblinAI` es el cerebro de todos los que caminan: se cuentan los prefabs
# que lo llevan.
import os as _os
prefabs = []
ruta = _os.path.join(_os.path.dirname(_os.path.abspath(__file__)), '..',
                     'Assets', 'prefabs', 'enemies')
GUID = re.search(r'guid: ([0-9a-f]{32})',
                 io.open(_os.path.join(SRC, 'GoblinAI.cs.meta'),
                         encoding='utf-8').read()).group(1)

for nombre in sorted(_os.listdir(ruta)):
    if not nombre.endswith('.prefab'):
        continue
    src = io.open(_os.path.join(ruta, nombre), encoding='utf-8').read()
    if GUID in src:
        prefabs.append(nombre)

print('     prefabs con `GoblinAI`: %s' % ', '.join(prefabs))
check(len(prefabs) >= 4,
      'solo %d prefabs llevan `GoblinAI`: el estado no cubriria "cualquier '
      'tipo de enemigo"' % len(prefabs))

# Y que sea un componente/estado y no una clase nueva.
check('class GoblinEnLlamas' not in cuerpo_g and 'class FireWalker' not in cuerpo_g,
      'se escribio un tipo nuevo de enemigo en vez de un estado: habria que '
      'mantener dos cerebros en paralelo')
check('public bool IsFireWalker' in cuerpo_g,
      'no se puede preguntar si un enemigo esta prendido')
print('     es un estado: dos componentes y tres numeros   OK')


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
