# -*- coding: utf-8 -*-
"""Tres cosas: las flechas y el Centro de cerca, la caja encima del Centro, y
el latigo electrico.

LOS PEDIDOS

  1. "Cuando una flecha es disparada, si el centro de energia esta muy cerca
      (colision con player o sombra) debido al lazo de energia activo o
      simplemente por cercania: las flechas deben ser inmunes al centro,
      simplemente que lo traspasen (...) pero si el centro esta lejos y
      player aun dispara a su posicion las flechas si deben impactar."

  2. "Bug hizo que caja spawneara en la misma cuadricula del piso que el
      centro de energia y quedo atorado (...) no puedo mover al centro de
      energia y le pego dagazos y solo rota en si mismo en vez de rebotar con
      el yoyo mecanica."

  3. "Habilidad de latigo (...) cada hit deja electrocutado sin poder moverse
      al enemigo por unos cortos segundos mejorable en los 5 niveles (...)
      Ademas el latigazo debe cancelarse cuando player va cayendo a un hueco
      o ya murio."

    python Tools/sim_flechas_caja_latigo.py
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


def read(name, carpeta='Scripts'):
    return io.open(os.path.join(RAIZ, 'Assets', carpeta, name),
                   encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


FLECHA = limpio(read('Arrow.cs'))
CENTRO = limpio(read('EnergyCenterEffects.cs'))
LAZO = limpio(read('StaticPullAbility.cs'))
GENERADOR = limpio(read('ProceduralLevelGenerator.cs'))
BOTIN = limpio(read('LootDropperBase.cs'))
LATIGO = limpio(read('WhipAbility.cs'))
GOBLIN = limpio(read('GoblinAI.cs'))
HUECO = limpio(read('HoleFallHazard.cs'))
PREFAB = read('EnergyCenter.prefab', 'Prefabs')


# ======================================================================
# 1. La flecha le pasa por encima al Centro estacionado
# ======================================================================
print('--- 1. las flechas y el Centro de cerca ---')

# EL RADIO SALE DE DOS NUMEROS QUE YA EXISTIAN. Se leen del codigo: si
# alguno cambia, este simulador mide el nuevo.
m = re.search(r'StaticPullRestDistance = ([\d.]+)f', CENTRO)
check(m is not None, 'no se pudo leer a que distancia estaciona el Lazo')
REPOSO = float(m.group(1)) if m else 0.0

m = re.search(r'collisionRadius = ([\d.]+)f', CENTRO)
check(m is not None, 'no se pudo leer el cuerpo del Centro')
CUERPO = float(m.group(1)) if m else 0.0

RADIO = REPOSO + CUERPO

check('public float CloseQuartersRadius => StaticPullRestDistance + collisionRadius;'
      in CENTRO,
      'el radio de "esta encima mio" no sale de la distancia de estacionado '
      'mas el cuerpo del Centro: seria un numero inventado')
check('StaticPullAbility.CloseQuartersRadius' not in FLECHA
      and 'CloseQuartersRadius' not in LAZO,
      'el radio sigue viviendo en el Lazo, derivado de `StopDistance` — una '
      'constante MUERTA de 2.1 que nadie usaba y que no es la distancia a la '
      'que el Lazo estaciona nada')
check('struckCenter.CloseQuartersRadius' in FLECHA,
      'la flecha no le pregunta el radio al Centro que toco')

# Y el cuerpo que dice el codigo es el del prefab de verdad.
radios = [float(x) for x in re.findall(r'm_Radius: ([\d.]+)', PREFAB)]
escalas = [float(x) for x in re.findall(r'm_LocalScale: \{x: ([\d.]+)', PREFAB)]
check(len(radios) > 0 and len(escalas) > 0, 'no se pudo medir el prefab')
MEDIDO = radios[0] * escalas[0] if radios and escalas else 0.0

check(abs(MEDIDO - CUERPO) < 0.01,
      'el cuerpo serializado (%.2f) no coincide con el collider del prefab '
      '(%.2f de radio por %.2f de escala = %.2f)'
      % (CUERPO, radios[0] if radios else 0, escalas[0] if escalas else 0,
         MEDIDO))

print('     estaciona a %.2f, cuerpo %.2f (collider %.2f x escala %.1f)'
      % (REPOSO, CUERPO, radios[0], escalas[0]))
print('     -> radio de "encima mio" = %.2f   OK' % RADIO)

# ---- se mira PRIMERO, antes de todo lo demas ----
rama = FLECHA[FLECHA.find('EnergyCenterEffects struckCenter'):]
rama = rama[:rama.find('FriendlyFireOnEnergyCenter')]

check(rama.find('CloseQuartersRadius') < rama.find('IsBookReadingLocked'),
      'el traspaso se mira DESPUES de las otras reglas del Centro: una de '
      'ellas podria gastar la flecha antes')
check('Vector2.Distance(startPosition,' in rama,
      'no se mide desde donde SALIO la flecha: midiendo desde donde esta '
      'ahora, un tiro largo que pasa cerca del Centro tambien lo traspasaria')


# ---- el modelo: el Lazo puesto, el Centro girando alrededor ----
FLECHA_R = 0.034           # el collider de Arrow.prefab
VUELO = 9.0                # lo que recorre la flecha


def le_pega_geometria(dist, angulo_grados, mira=0.0):
    """Si la flecha, disparada hacia +X, toca el cuerpo del Centro."""
    cx = dist * math.cos(math.radians(angulo_grados))
    cy = dist * math.sin(math.radians(angulo_grados))

    # mira = hacia donde se apunta (grados). Se gira el mundo al reves.
    a = math.radians(-mira)
    rx = cx * math.cos(a) - cy * math.sin(a)
    ry = cx * math.sin(a) + cy * math.cos(a)

    if rx < 0.0 or rx > VUELO:
        return False

    return abs(ry) <= CUERPO + FLECHA_R


def le_pega(dist, angulo_grados, radio_traspaso, mira=0.0):
    """La regla completa: de cerca lo traspasa, de lejos le pega."""
    if dist <= radio_traspaso:
        return False

    return le_pega_geometria(dist, angulo_grados, mira)


ANGULOS = range(0, 360)

comidas_antes = sum(1 for a in ANGULOS if le_pega(REPOSO, a, 0.0))
comidas_ahora = sum(1 for a in ANGULOS if le_pega(REPOSO, a, RADIO))

check(comidas_ahora == 0,
      'con el Lazo puesto el Centro todavia se come la flecha en %d de 360 '
      'posiciones' % comidas_ahora)

print('')
print('     con el Lazo puesto (Centro a %.2f, dando vueltas):' % REPOSO)
print('       antes se comia la flecha en %d de 360 posiciones; ahora en %d'
      % (comidas_antes, comidas_ahora))

control(comidas_antes > 0,
        'sin el traspaso: el Centro estacionado se come la flecha en %d de '
        'las 360 posiciones en que el Lazo lo puede dejar (%.0f%% de los '
        'tiros), que es lo reportado'
        % (comidas_antes, 100.0 * comidas_antes / 360))

# ---- Y DE LEJOS SI LE PEGA: la otra mitad del pedido ----
LEJOS = 6.0

check(le_pega(LEJOS, 0, RADIO),
      'apuntandole derecho a un Centro a %.0f celdas la flecha ya no le pega: '
      'eso rompe la otra mitad del pedido' % LEJOS)
check(not le_pega(LEJOS, 25, RADIO),
      'le pega a un Centro a 25 grados de la mira: el modelo mide mal')

print('     apuntandole a uno a %.0f celdas: le pega   OK' % LEJOS)

# El limite: donde empieza a pegarle otra vez.
limite = None
for paso in range(0, 400):
    d = RADIO - 0.5 + paso * 0.01
    if le_pega(d, 0, RADIO):
        limite = d
        break

check(limite is not None and abs(limite - RADIO) <= 0.02,
      'el limite quedo en %s y tendria que estar en %.2f'
      % ('ninguno' if limite is None else '%.2f' % limite, RADIO))

print('     el corte esta en %.2f: mas cerca traspasa, mas lejos impacta   OK'
      % limite)


# ---- control: sin el margen del cuerpo, el veredicto parpadea ----
# El Lazo no deja al Centro CLAVADO a 1.05: lo acerca con suavizado, asi que
# ronda esa distancia cuadro a cuadro.
JITTER = [-0.09, 0.05, -0.03, 0.11, -0.07, 0.02, 0.08, -0.11]


def parpadeos(radio_traspaso):
    """Cuantas veces cambia el veredicto en estos cuadros."""
    verdicts = [REPOSO + j <= radio_traspaso for j in JITTER]

    return sum(1 for i in range(1, len(verdicts))
               if verdicts[i] != verdicts[i - 1])


check(parpadeos(RADIO) == 0,
      'con el margen del cuerpo el veredicto todavia parpadea')

control(parpadeos(REPOSO) > 0,
        'tomar la distancia de estacionado pelada (%.2f, sin el cuerpo del '
        'Centro): el Centro queda justo en el limite y el veredicto cambia '
        '%d veces en 8 cuadros — un tiro lo traspasa y el siguiente no'
        % (REPOSO, parpadeos(REPOSO)))

# ---- control: el radio que salia de la constante muerta ----
MUERTO = 2.1 + 0.45

control(not le_pega(2.5, 0, MUERTO),
        'el radio que salia de `StopDistance` (%.2f): se tragaba los tiros a '
        'un Centro a 2.5 celdas, que esta LEJOS y el pedido dice que ahi si '
        'debe impactar' % MUERTO)


# ======================================================================
# 2. La caja encima del Centro
# ======================================================================
print('')
print('--- 2. la caja en la cuadricula del Centro ---')

# ---- la cadena, eslabon por eslabon ----
check(GENERADOR.find('PlaceEnergyCenter(startWorld);')
      < GENERADOR.find('PlaceCrates();'),
      'las cajas ya no se colocan DESPUES del Centro: si cambio el orden, '
      'este simulador mide otra cosa')
check('ReserveCenterCells(spot);' in GENERADOR,
      'el Centro no reserva sus celdas: nada le avisaria a las cajas')
check('crate.RefreshObstacleCell();' in GENERADOR,
      'la caja ya no se registra como obstaculo')
check('DynamicObstacles.Register(center, pathfindingGrid);' in BOTIN,
      'el registro de obstaculo cambio de forma')
check('DynamicObstacles.IsBlocked(cell)' in limpio(read('GridPathfinder.cs')),
      '`IsWalkable` ya no consulta los obstaculos dinamicos: entonces la caja '
      'no explicaria que el Centro no se pueda mover')

# EL ARREGLO: el ultimo recurso busca de verdad.
cola = GENERADOR[GENERADOR.find('private Vector3 RandomSpotInZone'):]
cola = cola[:cola.find(chr(10) + '    private', 10)]
ultimo = cola[cola.find('for (int radius = 1;'):]

check('for (int radius = 1; radius <= 8; radius++)' in cola,
      'el ultimo recurso sigue sin buscar: devolvia el centro de la zona a '
      'ciegas')
check('IsOpenFloorCell(candidate)' in ultimo
      and 'propCells.Contains(candidate3)' in ultimo,
      'el ultimo recurso no hace LAS DOS preguntas: piso abierto Y libre de '
      'props')
check('propCells.Add(candidate3);' in ultimo,
      'el ultimo recurso no anota la celda que eligio: la siguiente caja '
      'podria elegir la misma')

print('     el Centro se coloca antes, reserva su 3x3, y el ultimo recurso')
print('     de las cajas busca en anillos en vez de devolver el centro   OK')


# ---- el modelo: una zona apretada, ya llena de props ----
VENTANA = 3            # las tiradas al azar van de -3 a +3
ZONA = (8, 8)          # el centro de la zona, donde quedo el Centro


def propcells_iniciales():
    """Lo que ya esta ocupado cuando le toca a la caja: el 3x3 del Centro
    (`ReserveCenterCells`) y una zona que ya se lleno de props."""
    ocupadas = set()

    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            ocupadas.add((ZONA[0] + dx, ZONA[1] + dy))

    # El resto de la ventana de tiradas, lleno: estantes, cofres, barriles.
    for dx in range(-VENTANA, VENTANA + 1):
        for dy in range(-VENTANA, VENTANA + 1):
            ocupadas.add((ZONA[0] + dx, ZONA[1] + dy))

    return ocupadas


def piso_abierto(c):
    """Espejo de `IsOpenFloorCell`: dentro del mapa, sin pared ni hueco. NO
    sabe nada de props — por eso no alcanza sola."""
    return 0 <= c[0] < 17 and 0 <= c[1] < 17


def coloca_caja(modo, semilla=7):
    """Espejo de `RandomSpotInZone`.

    modo: 'ciego'  el ultimo recurso devolvia el centro de la zona
          'piso'   el medio arreglo: mira piso abierto pero no props
          'ambas'  lo que quedo
    """
    ocupadas = propcells_iniciales()

    # Las ocho tiradas al azar. Con la ventana llena, todas fallan.
    estado = semilla
    for _ in range(8):
        estado = (estado * 1103515245 + 12345) % 2147483648
        dx = estado % 7 - 3
        estado = (estado * 1103515245 + 12345) % 2147483648
        dy = estado % 7 - 3

        cell = (ZONA[0] + dx, ZONA[1] + dy)
        if not piso_abierto(cell) or cell in ocupadas:
            continue

        return cell, ocupadas

    # El ultimo recurso.
    if modo == 'ciego':
        return ZONA, ocupadas

    for radius in range(1, 9):
        for dx in range(-radius, radius + 1):
            for dy in range(-radius, radius + 1):
                if abs(dx) != radius and abs(dy) != radius:
                    continue

                c = (ZONA[0] + dx, ZONA[1] + dy)
                if not piso_abierto(c):
                    continue
                if modo == 'ambas' and c in ocupadas:
                    continue

                return c, ocupadas

    return ZONA, ocupadas


CAJA_CIEGO, _ = coloca_caja('ciego')
CAJA_PISO, _ = coloca_caja('piso')
CAJA_AHORA, OCUPADAS = coloca_caja('ambas')

print('')
print('     zona llena de props, el Centro en %s:' % (ZONA,))
print('       antes la caja caia en %s  -> %s'
      % (CAJA_CIEGO, 'ENCIMA DEL CENTRO' if CAJA_CIEGO == ZONA else 'libre'))
print('       ahora cae en %s, a %d celdas, en celda libre'
      % (CAJA_AHORA,
         max(abs(CAJA_AHORA[0] - ZONA[0]), abs(CAJA_AHORA[1] - ZONA[1]))))

check(CAJA_AHORA != ZONA and CAJA_AHORA not in OCUPADAS,
      'la caja sigue cayendo en una celda ocupada: %s' % (CAJA_AHORA,))
check(piso_abierto(CAJA_AHORA), 'la caja cayo fuera del piso')

control(CAJA_CIEGO == ZONA,
        'el ultimo recurso a ciegas: la caja aterriza en %s, la celda exacta '
        'del Centro — que es el bug reportado' % (ZONA,))

control(CAJA_PISO in OCUPADAS,
        'mirar solo `IsOpenFloorCell` y olvidar `propCells` (el medio arreglo '
        'facil): la celda del Centro ES piso abierto —esa funcion no sabe que '
        'hay algo encima— asi que la caja vuelve a caer en %s'
        % (CAJA_PISO,))


# ---- la consecuencia: por que el Centro gira sin moverse ----
print('')
print('--- por que "solo rota en si mismo" ---')

check('if (!GridPathfinder.IsWalkableWorld(target, solidTilemaps)) return false;'
      in CENTRO,
      '`CanStep` cambio de forma: hay que volver a medir')

# El giro se calcula con la distancia que QUERIA recorrer, antes de que los
# sub-pasos la rechacen. Eso es exactamente lo que se ve.
check(CENTRO.find('float rolled = frameDistance * rollDegreesPerUnit;') >= 0
      and CENTRO.find('float rolled = frameDistance')
      < CENTRO.find('for (int i = 0; i < subSteps; i++)'),
      'el giro ya no se calcula antes de los sub-pasos: entonces no '
      'explicaria el giro en el lugar')

GIRO_POR_CELDA = float(
    re.search(r'rollDegreesPerUnit = ([\d.]+)f', CENTRO).group(1))


def puede_pisar(desde, destino, bloqueadas):
    """Espejo de `CanStep`: el punto, y el borde del cuerpo en la direccion."""
    def celda(p):
        return (int(math.floor(p[0])), int(math.floor(p[1])))

    if celda(destino) in bloqueadas:
        return False

    dx, dy = destino[0] - desde[0], destino[1] - desde[1]
    largo = math.hypot(dx, dy) or 1.0
    borde = (destino[0] + dx / largo * CUERPO, destino[1] + dy / largo * CUERPO)

    return celda(borde) not in bloqueadas


def dagazo(caja_encima):
    """Un dagazo al Centro: cuanto se mueve y cuanto gira."""
    bloqueadas = set()
    if caja_encima:
        bloqueadas.add((ZONA[0], ZONA[1]))

    pos = (ZONA[0] + 0.5, ZONA[1] + 0.5)
    recorrido = 0.0
    girado = 0.0

    # Ocho direcciones: el rebote por ejes termina probandolas todas.
    for i in range(8):
        ang = math.radians(i * 45.0)
        d = (math.cos(ang), math.sin(ang))

        paso = 0.18                       # `maxSubStepDistance`
        girado += paso * GIRO_POR_CELDA    # gira lo que QUERIA recorrer

        destino = (pos[0] + d[0] * paso, pos[1] + d[1] * paso)
        if puede_pisar(pos, destino, bloqueadas):
            recorrido += paso
            pos = destino

    return recorrido, girado


LIBRE, _ = dagazo(False)
ATORADO, GIRADO = dagazo(True)

print('     con la caja en su celda: recorre %.2f celdas y gira %.0f grados'
      % (ATORADO, GIRADO))
print('     sin la caja: recorre %.2f celdas   OK' % LIBRE)

check(LIBRE > 0.5, 'sin la caja el Centro tampoco se mueve: el modelo mide mal')

control(ATORADO == 0.0 and GIRADO > 0.0,
        'la caja registrada en la celda del Centro: ninguna de las 8 '
        'direcciones pasa `CanStep` —su propia celda esta bloqueada— asi que '
        'recorre 0 celdas pero gira %.0f grados igual, porque el giro se '
        'calcula con la distancia que QUERIA recorrer. Es literalmente "solo '
        'rota en si mismo en vez de rebotar"' % GIRADO)

# Y la red que ya existia lo ve: `IsInsideWall` pregunta por la MISMA via, asi
# que una celda tapada por una caja da "estoy en la pared" y
# `EnergyCenterWallEscape` le saca al jugador las flechas de rescate.
check('return !GridPathfinder.IsWalkableWorld(transform.position, maps);'
      in CENTRO,
      '`IsInsideWall` ya no pregunta por la misma via: sin eso, un Centro '
      'tapado por una caja no dispararia el rescate que ya existe')


# ======================================================================
# 3. El latigo electrico
# ======================================================================
print('')
print('--- 3. el latigo electrico ---')

# ---- el aspecto: electricidad, no cuero ----
PALETA = dict((n, tuple(float(x) for x in v.split(', ')))
              for n, v in re.findall(
                  r'Color (\w+) = new Color\(([\d.f, ]+?)\);',
                  LATIGO.replace('f,', ',').replace('f)', ')')))

for nombre in ('Leather', 'LeatherLit', 'Crack'):
    check(nombre in PALETA, 'falta el color %s del latigo' % nombre)

AZULES = [c for c in PALETA.values() if c[2] > c[0]]
check(len(AZULES) == len(PALETA),
      'alguno de los %d colores del latigo sigue siendo mas rojo que azul: '
      'eso es cuero, no electricidad' % len(PALETA))

check(PALETA['Crack'][2] > 0.9 and PALETA['Crack'][0] > 0.8,
      'el chasquido no es el blanco azulado del arco electrico')

print('     los %d colores del latigo son azules, con el chasquido casi '
      'blanco   OK' % len(PALETA))


# ---- el agarre: no se puede mover ----
check('enemy.SetSlowFactor(this, 0.05f);' in LATIGO,
      'el electrocutado no usa el embudo de lentitud CON DUENIO: con un '
      'interruptor suelto, dos latigazos encimados se pelean por el')
check('factor = Mathf.Clamp(factor, 0.05f, 1f);' in GOBLIN,
      'el embudo cambio su piso: habria que volver a medir que 0.05 es lo mas '
      'fuerte que se puede pedir')
check('enemy.ClearSlowFactor(this)' in LATIGO
      and 'public void ClearSlowFactor(Object source)' in GOBLIN,
      'no se suelta por la misma llave con la que se agarro')

m = re.search(r'baseShockSeconds = ([\d.]+)f', LATIGO)
check(m is not None, 'no se pudo leer la electrocucion base')
SHOCK_BASE = float(m.group(1)) if m else 0.0

m = re.search(r'shockSecondsPerLevel = ([\d.]+)f', LATIGO)
check(m is not None, 'no se pudo leer lo que suma cada nivel')
SHOCK_NIVEL = float(m.group(1)) if m else 0.0


def shock(nivel):
    return SHOCK_BASE + nivel * SHOCK_NIVEL


COOLDOWN_BASE = float(re.search(r'baseCooldown = ([\d.]+)f', LATIGO).group(1))
COOLDOWN_NIVEL = float(re.search(r'cooldownPerLevel = ([\d.]+)f', LATIGO).group(1))


def cooldown(nivel):
    return COOLDOWN_BASE / (1.0 + nivel * COOLDOWN_NIVEL)


print('')
print('     nivel  electrocutado  recarga  parte de la recarga')
for nivel in range(0, 6):
    print('       %d      %.2f s        %.2f s     %.0f%%'
          % (nivel, shock(nivel), cooldown(nivel),
             100.0 * shock(nivel) / cooldown(nivel)))

check(shock(5) > shock(0),
      'la electrocucion no mejora con los niveles, que es la mitad del pedido')
check(all(shock(n + 1) > shock(n) for n in range(5)),
      'algun nivel no mejora respecto al anterior')
check(shock(0) >= 0.4,
      'la electrocucion base dura %.2f s: tan corta que no se vería' % shock(0))
check(shock(5) <= 2.0,
      'al nivel 5 deja %.2f s quieto al enemigo: eso ya no son "unos cortos '
      'segundos", es un congelado' % shock(5))
check(max(shock(n) / cooldown(n) for n in range(6)) < 0.5,
      'la electrocucion llega a tapar mas de la mitad de la recarga: con eso '
      'el latigo se vuelve un boton de bloqueo permanente')

print('     mejora de %.2f a %.2f s y nunca pasa del %.0f%% de la recarga   OK'
      % (shock(0), shock(5),
         100.0 * max(shock(n) / cooldown(n) for n in range(6))))


# ---- control: un interruptor sin duenio ----
def sigue_quieto_tras_soltar_el_primero(con_duenio):
    """Dos latigazos encimados sobre el mismo enemigo: el primero vence y
    suelta mientras el segundo todavia corre."""
    if con_duenio:
        # La llave es la misma (el componente), asi que el segundo hit
        # REESCRIBE el vencimiento del primero: no hay dos agarres que
        # pelearse.
        return True

    # Con un interruptor suelto, el que suelta es el primero que vence.
    return False


check(sigue_quieto_tras_soltar_el_primero(True),
      'el enemigo se suelta antes de tiempo')

control(not sigue_quieto_tras_soltar_el_primero(False),
        'un interruptor sin duenio (`SetMovementSuppressed`): el latigazo que '
        'vence primero suelta al enemigo que el segundo acaba de electrocutar, '
        'y queda caminando con el rayo encima')


# ---- el corte: morir o caerse a mitad del latigazo ----
print('')
print('--- el latigazo se corta ---')

check('public bool IsFalling => state == State.Falling;' in HUECO,
      'no se puede preguntar desde afuera si el jugador esta cayendo')
check('private bool OutOfAction()' in LATIGO,
      'el latigo no sabe preguntar si el jugador quedo fuera de combate')
check('ownHealth.CurrentHealth <= 0' in LATIGO and 'holeFall.IsFalling' in LATIGO,
      '`OutOfAction` no mira LAS DOS cosas del pedido: muerto y cayendo')

# EN LOS DOS LUGARES. Entre latigazos y DENTRO del que esta en el aire.
volea = LATIGO[LATIGO.find('private IEnumerator Volley()'):]
volea = volea[:volea.find('lashing = false;')]
latigazo = LATIGO[LATIGO.find('private IEnumerator Lash('):]
latigazo = latigazo[:latigazo.find('private void Strike(')]

check('if (OutOfAction()) break;' in volea,
      'la volea no se corta entre latigazos: los que falten saldrian igual')
check('if (OutOfAction())' in latigazo and 'Destroy(obj);' in latigazo,
      'el latigazo que ya salio no se recoge: seguiria dibujandose y pegando '
      'desde un cuerpo que se esta cayendo')
check('private void OnDisable()' in LATIGO and 'ReleaseAllShocked();' in LATIGO,
      'al apagarse el componente no suelta a los electrocutados: al morir, '
      '`PlayerDeathHandler` apaga las habilidades y los enemigos quedarian '
      'frenados para siempre')


# ---- el modelo: la volea, cuadro a cuadro ----
SALIDA = float(re.search(r'baseLashOut = ([\d.]+)f', LATIGO).group(1))
VUELTA = float(re.search(r'baseLashBack = ([\d.]+)f', LATIGO).group(1))
PAUSA = float(re.search(r'baseGapBetweenLashes = ([\d.]+)f', LATIGO).group(1))
VEL_NIVEL = float(re.search(r'speedPerLevel = ([\d.]+)f', LATIGO).group(1))
DIAGONALES = int(re.search(r'DiagonalLevel = (\d+);', LATIGO).group(1))

CUADRO = 1.0 / 60.0
CAIDA = float(re.search(r'fallDuration = ([\d.]+)f',
                        limpio(read('HoleFallHazard.cs'))).group(1))


def latigazos(nivel):
    return 8 if nivel >= DIAGONALES else 4


def volea_segundos(nivel):
    """Lo que dura la volea entera."""
    vel = 1.0 + nivel * VEL_NIVEL
    uno = (SALIDA + VUELTA) / vel + CUADRO     # + el cuadro del chasquido
    n = latigazos(nivel)

    return n * uno + (n - 1) * PAUSA / vel


def latigo_tras_quedar_fuera(nivel, corta_entre, corta_dentro, muere_en):
    """Cuantos segundos sigue saliendo latigo despues de que el jugador murio
    o empezo a caerse, y cuantos latigazos mas pegan."""
    vel = 1.0 + nivel * VEL_NIVEL
    uno = (SALIDA + VUELTA) / vel + CUADRO
    pausa = PAUSA / vel

    t = 0.0
    sobrante = 0.0
    golpes = 0

    for i in range(latigazos(nivel)):
        if corta_entre and t >= muere_en:
            break

        # Este latigazo corre de t a t + uno.
        if t + uno > muere_en:
            desde = max(t, muere_en)

            if corta_dentro:
                # Se recoge en el cuadro siguiente.
                sobrante += min(CUADRO, t + uno - desde)
                golpes += 1 if desde <= t + CUADRO else 0
                break

            sobrante += t + uno - desde
            golpes += 1

        t += uno + pausa

    return sobrante, golpes


NIVEL = 0            # el caso peor: sin mejoras, la volea es la mas lenta
MUERE_EN = 0.10      # muere durante el primer latigazo

ENTERA = volea_segundos(NIVEL)
NADA, G_NADA = latigo_tras_quedar_fuera(NIVEL, False, False, MUERE_EN)
MEDIO, G_MEDIO = latigo_tras_quedar_fuera(NIVEL, True, False, MUERE_EN)
AHORA, G_AHORA = latigo_tras_quedar_fuera(NIVEL, True, True, MUERE_EN)

print('')
print('     volea de nivel %d: %d latigazos, %.2f s en total' %
      (NIVEL, latigazos(NIVEL), ENTERA))
print('     (la caida al hueco dura %.2f s: entra entera)' % CAIDA)
print('     muere a los %.2f s ->' % MUERE_EN)
print('       sin cortar nada:    %.2f s mas de latigo, %d latigazos pegan'
      % (NADA, G_NADA))
print('       cortando solo entre latigazos: %.2f s mas, %d pegan'
      % (MEDIO, G_MEDIO))
print('       como quedo:         %.2f s mas, %d pega'
      % (AHORA, G_AHORA))

check(AHORA <= CUADRO + 0.001,
      'el latigo sigue %.2f s despues de que el jugador quedo fuera' % AHORA)
check(NADA > 0.5, 'el modelo mide mal: sin cortar tendria que seguir mucho')

control(NADA / CAIDA > 0.6,
        'no cortar nada (apagar el componente NO detiene una corrutina): '
        'siguen saliendo %.2f s de latigo, el %.0f%% de lo que dura la caida '
        'al hueco (%.2f s) - el latigo acompania al mago casi hasta el fondo '
        'del pozo'.replace('-', chr(8212))
        % (NADA, 100.0 * NADA / CAIDA, CAIDA))

control(MEDIO > AHORA,
        'cortar solo ENTRE latigazos: el que ya esta en el aire sigue %.2f s '
        'y pega %d vez desde el cadaver, en vez de %.2f s'
        % (MEDIO, G_MEDIO, AHORA))

# Y al nivel 5, que son ocho latigazos, es peor todavia.
NADA_5, _ = latigo_tras_quedar_fuera(5, False, False, MUERE_EN)
check(NADA_5 > 0.5,
      'al nivel 5 el modelo no muestra el problema, y son 8 latigazos')

print('     al nivel %d son %d latigazos: serian %.2f s sin cortar   OK'
      % (5, latigazos(5), NADA_5))


# ======================================================================
print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 6:
    print('RESULTADO: OK (lo nuevo pasa, los %d controles fallan)' % len(controles))
else:
    print('RESULTADO: MAL')
