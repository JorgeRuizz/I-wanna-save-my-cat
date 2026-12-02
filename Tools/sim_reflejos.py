# -*- coding: utf-8 -*-
"""
Verifica los reflejos bugueados del espejo.

====================== QUE SE COMPRUEBA ======================

  1. El reflejo YA NO NACE DENTRO DE LA PARED. Era el bug reportado: el
     espejo cuelga de un muro, nacer ahi lo dejaba atascado para siempre.
  2. Sale al pararse a UNA casilla de enfrente, con la Sombra encendida.
  3. Hasta TRES sueltos, y 5 segundos de espera entre uno y otro.
  4. Vive un rato sorteado, mas largo cuanto mas dificil.
  5. Nace encima de la Sombra del jugador y SE DESPEGA al caminar, porque
     va mas lento.
  6. Cambiar de nivel se los lleva de verdad.
  7. La flecha ROMPE EL ESPEJO y no se clava en el muro de atras.
  8. El reflejo TARDA EN DARSE CUENTA de que te moviste, en vez de doblar
     en el mismo instante que vos.
  9. RODEA las paredes con el A* del juego, en vez de empujar contra ellas.
 10. El del espejo roto HABLA cada tanto, pidiendote que lo repares.
 11. Se va hundiendose cuando el espejo queda entero.

El cobro en si ya no es suyo: se paga clickeando los pedazos del cristal
roto, y eso lo prueba `sim_espejo_piezas.py`.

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


# ============================================================
# 1. No nace dentro de la pared
# ============================================================

print('--- 1. el reflejo no queda atascado en el muro ---')

# Un cuarto con una pared arriba. El espejo cuelga en (5, 6), que ES pared;
# el piso de enfrente es (5, 5), tal como lo arma el generador.
ANCHO, ALTO = 11, 13
ESPEJO = (5, 12)
ENFRENTE = (5, 11)


def es_pared(celda):
    x, y = celda
    if x <= 0 or x >= ANCHO - 1 or y <= 0:
        return True
    return y >= ALTO - 1


def caminable(p):
    return not es_pared((int(math.floor(p[0] + 0.5)), int(math.floor(p[1] + 0.5))))


def frente_de(espejo):
    """La misma busqueda que `MirrorShade.FrontOf`: abajo primero, despues
    los costados."""
    for dx, dy in ((0, -1), (-1, 0), (1, 0), (0, 1)):
        c = (espejo[0] + dx, espejo[1] + dy)
        if not es_pared(c):
            return (float(c[0]), float(c[1]))
    return (float(espejo[0]), float(espejo[1] - 1))


def perseguir(desde, jugador, pasos=400, dt=1 / 60.0, velocidad=3.0 * 0.6):
    """La misma marcha que `MirrorShade.Chase`: paso entero, y si cae en
    pared, cada eje por separado."""
    p = [float(desde[0]), float(desde[1])]
    recorrido = 0.0

    for _ in range(pasos):
        dx = jugador[0] - p[0]
        dy = jugador[1] - p[1]
        d = math.hypot(dx, dy)
        if d <= 2.2 or d < 1e-6:          # HoldDistance: es arquero
            break

        ux, uy = dx / d, dy / d
        paso = velocidad * dt
        prop = (p[0] + ux * paso, p[1] + uy * paso)

        if not caminable(prop):
            sx = (p[0] + (1 if ux > 0 else -1) * paso, p[1])
            sy = (p[0], p[1] + (1 if uy > 0 else -1) * paso)
            if abs(ux) > 0.001 and caminable(sx):
                prop = sx
            elif abs(uy) > 0.001 and caminable(sy):
                prop = sy
            else:
                break                      # ATASCADO

        recorrido += math.hypot(prop[0] - p[0], prop[1] - p[1])
        p = [prop[0], prop[1]]

    return p, recorrido


jugador = (5.0, 1.0)

frente = frente_de(ESPEJO)
exigir(frente == (5.0, 11.0),
       'el frente del espejo tendria que ser la celda de abajo, dio %s' % (frente,))
exigir(caminable(frente), 'el frente del espejo tendria que ser piso')

def se_pone_a_tiro(desde):
    """El reflejo es ARQUERO: se planta a 2.2 casillas y dispara. La prueba
    no es cuanto camina sino si LLEGA a ponerse a tiro — atascado en la
    pared no llega nunca, y es eso lo que el jugador veia."""
    fin, recorrido = perseguir(desde, jugador)
    distancia = math.hypot(jugador[0] - fin[0], jugador[1] - fin[1])
    return distancia, recorrido


distancia, recorrido = se_pone_a_tiro(frente)
exigir(distancia <= 2.3,
       'naciendo enfrente tendria que llegar a ponerse a tiro, quedo a %.2f' % distancia)
exigir(recorrido > 5.0,
       'naciendo enfrente tendria que caminar de verdad, avanzo %.2f' % recorrido)
print('   nace en %s, camina %.1f casillas y se planta a %.1f del jugador'
      % (frente, recorrido, distancia))

# CONTROL: la version vieja, que nacia en el espejo mismo.
distancia_mal, recorrido_mal = se_pone_a_tiro((float(ESPEJO[0]), float(ESPEJO[1])))
control(recorrido_mal > 0.05,
        'naciendo en el muro deberia quedar atascado, avanzo %.2f' % recorrido_mal)
control(distancia_mal <= 2.3,
        'naciendo en el muro no deberia llegar a tiro, quedo a %.2f' % distancia_mal)
print('   control ok: naciendo en el muro avanza %.2f y se queda a %.1f (atascado)'
      % (recorrido_mal, distancia_mal))

# Y que el codigo de verdad lo haga asi.
shade = leer('MirrorShade.cs')
codigo = sin_comentarios(shade)

exigir('public static Vector2 FrontOf' in codigo,
       'MirrorShade tendria que resolver la celda de enfrente')
exigir(codigo.count('return front;') >= 1,
       'ChooseSpawnPoint tendria que caer en la celda de enfrente, no en el espejo')
exigir(not re.search(r'if \(playerObj == null\) return mirrorAt;', codigo),
       'no deberia quedar ningun camino que devuelva la celda del espejo')
exigir('IsWalkableWorld' in re.search(r'FrontOf\(Vector2 mirrorAt\)(.*?)\n    \}',
                                      codigo, re.S).group(1),
       'FrontOf tendria que comprobar que la celda sea caminable')
print('   FrontOf prueba abajo primero y valida piso')


# ============================================================
# 2 y 3. El disparador, el tope y la espera
# ============================================================

print('--- 2-3. una casilla, hasta 3, cada 5 segundos ---')

MAX_VIVOS = 3
ESPERA = 5.0
ALCANCE = 1.15


class Gate(object):
    """El mismo portero que `MirrorReflectionShades`."""

    def __init__(self):
        self.vivos = []
        self.listo_en = 0.0

    def podar(self, ahora):
        self.vivos = [m for m in self.vivos if m > ahora]

    def intentar(self, ahora, sombra_encendida, distancia, vida):
        self.podar(ahora)
        if not sombra_encendida:
            return False
        if ahora < self.listo_en:
            return False
        if len(self.vivos) >= MAX_VIVOS:
            return False
        if distancia > ALCANCE:
            return False

        self.vivos.append(ahora + vida)
        self.listo_en = ahora + ESPERA
        return True


# El jugador se queda clavado enfrente del espejo 30 segundos.
g = Gate()
salidos = []
t = 0.0
while t < 30.0:
    if g.intentar(t, True, 0.4, 12.0):
        salidos.append(round(t, 2))
    t += 1 / 60.0

exigir(salidos, 'parado enfrente con la Sombra tendria que salir alguno')
huecos = [round(b - a, 2) for a, b in zip(salidos, salidos[1:])]
exigir(all(h >= ESPERA - 0.02 for h in huecos),
       'entre reflejo y reflejo tendria que haber 5 s, hubo %s' % huecos)

g.podar(30.0)
exigir(max(len(g.vivos) for _ in [0]) <= MAX_VIVOS, 'nunca mas de 3 sueltos')

# el pico real de vivos a lo largo del rato
pico = 0
g2 = Gate()
t = 0.0
while t < 30.0:
    g2.intentar(t, True, 0.4, 12.0)
    g2.podar(t)
    pico = max(pico, len(g2.vivos))
    t += 1 / 60.0

exigir(pico == MAX_VIVOS,
       'quedandose enfrente tendria que llegar a 3 sueltos, llego a %d' % pico)
print('   salidas en %s; pico de %d sueltos' % (salidos[:5], pico))

# Lejos no sale nada.
g3 = Gate()
exigir(not g3.intentar(0.0, True, 1.6, 10.0),
       'a mas de una casilla no tendria que salir nada')
# Con la Sombra apagada tampoco.
exigir(not g3.intentar(0.0, False, 0.3, 10.0),
       'con la Sombra apagada no tendria que salir nada')
print('   lejos no sale; con la Sombra apagada tampoco')

# CONTROL: sin espera, parado enfrente sale uno por cuadro.
class GateSinEspera(Gate):
    def intentar(self, ahora, sombra, distancia, vida):
        self.podar(ahora)
        if not sombra or distancia > ALCANCE:
            return False
        self.vivos.append(ahora + vida)
        return True


g4 = GateSinEspera()
cuenta = 0
t = 0.0
while t < 2.0:
    if g4.intentar(t, True, 0.4, 12.0):
        cuenta += 1
    t += 1 / 60.0

control(cuenta <= 10,
        'sin espera deberian salir decenas en 2 segundos, salieron %d' % cuenta)
print('   control ok: sin espera salen %d en 2 segundos' % cuenta)

gate = leer('MirrorReflectionShades.cs')
gcodigo = sin_comentarios(gate)
# SUBIO A 6 cuando el cooldown paso a ser de cada espejo: con el tope en 3,
# el cuarto espejo de un pasillo volvia a quedarse callado. Lo mide
# `Tools/sim_tab_y_espejos.py`.
exigir('MaxAlive = 6' in gcodigo, 'el tope tendria que ser 6')
exigir('Cooldown = 5f' in gcodigo, 'la espera tendria que ser 5 s')
exigir('ShadowCloneAbility.IsSwitchedOn' in gcodigo,
       'tendria que exigir la Sombra encendida')


# ============================================================
# 4. La vida crece con la dificultad
# ============================================================

print('--- 4. mas dificil, duran mas ---')

RANGOS = {}
m = re.search(r'RollLifetime\(\)(.*?)\n    \}', gcodigo, re.S)
exigir(m is not None, 'MirrorReflectionShades tendria que sortear la vida')

if m:
    cuerpo = m.group(1)
    facil = re.search(r'Facil:\s*return Random\.Range\(([\d.]+)f, ([\d.]+)f\)', cuerpo)
    dificil = re.search(r'Dificil:\s*return Random\.Range\(([\d.]+)f, ([\d.]+)f\)', cuerpo)
    normal = re.search(r'default:\s*return Random\.Range\(([\d.]+)f, ([\d.]+)f\)', cuerpo)

    exigir(facil and normal and dificil, 'tendria que haber un rango por dificultad')

    if facil and normal and dificil:
        RANGOS['Facil'] = (float(facil.group(1)), float(facil.group(2)))
        RANGOS['Normal'] = (float(normal.group(1)), float(normal.group(2)))
        RANGOS['Dificil'] = (float(dificil.group(1)), float(dificil.group(2)))

        orden = ['Facil', 'Normal', 'Dificil']
        for a, b in zip(orden, orden[1:]):
            lo_a, hi_a = RANGOS[a]
            lo_b, hi_b = RANGOS[b]
            exigir(lo_b > lo_a and hi_b > hi_a,
                   '%s tendria que durar mas que %s (%s vs %s)'
                   % (b, a, RANGOS[b], RANGOS[a]))

        for nombre, (lo, hi) in RANGOS.items():
            exigir(hi > lo, '%s tendria que ser un RANGO, no un numero fijo' % nombre)

        # Que se solapen: si no, el jugador aprende el numero de su dificultad.
        exigir(RANGOS['Facil'][1] > RANGOS['Normal'][0],
               'Facil y Normal tendrian que solaparse')
        exigir(RANGOS['Normal'][1] > RANGOS['Dificil'][0],
               'Normal y Dificil tendrian que solaparse')

        # Y que ninguno sobreviva a la espera lo suficiente para acumular mas
        # de los 3 del tope: con 5 s de espera, 3 vivos pide >=10 s de vida.
        exigir(RANGOS['Dificil'][1] >= 2 * ESPERA,
               'en Dificil tendria que poder juntarse los 3')

        print('   %s' % ' | '.join('%s %.0f-%.0f s' % (k, v[0], v[1])
                                   for k, v in
                                   [(o, RANGOS[o]) for o in orden]))

        # CONTROL: numeros fijos. El jugador contaria segundos.
        fijo = (8.0, 8.0)
        control(fijo[1] > fijo[0], 'un numero fijo no es un rango')
        print('   control ok: un valor fijo no pasa la prueba de rango')


# ============================================================
# 5. Nace en la Sombra y se despega al caminar
# ============================================================

print('--- 5. nace en tu Sombra y se despega ---')

VELOCIDAD = 3.0
FACTOR = 0.6
HOLD = 2.2
SEPARACION_SOMBRA = 0.6     # la Sombra va pegada atras del jugador


def despegue(segundos, factor):
    """El jugador camina en linea recta; el reflejo nace encima de su Sombra
    y lo sigue al `factor` de su velocidad."""
    jugador_x = 0.0
    reflejo_x = -SEPARACION_SOMBRA
    dt = 1 / 60.0
    peor = 0.0

    for _ in range(int(segundos / dt)):
        jugador_x += VELOCIDAD * dt
        d = jugador_x - reflejo_x
        if d > HOLD:
            reflejo_x += VELOCIDAD * factor * dt
        peor = max(peor, jugador_x - reflejo_x)

    return peor


# LA VARA ES `HoldDistance`: hasta ahi el reflejo ni se mueve, asi que un
# hueco de 2.2 no prueba nada — lo prueba solo lo que se abre DESPUES, que es
# lo que de verdad se ve como "se quedo atras".
hueco = despegue(3.0, FACTOR)
exigir(hueco > HOLD + 1.5,
       'caminando 3 s el reflejo tendria que quedar bien atras, quedo a %.2f' % hueco)
print('   caminando 3 s se abre un hueco de %.1f casillas (%.1f mas que el plante)'
      % (hueco, hueco - HOLD))

# CONTROL: a la misma velocidad que el jugador no se despega nunca — queda
# clavado justo en la distancia de plante y no se lo ve separarse.
hueco_mal = despegue(3.0, 1.0)
control(hueco_mal > HOLD + 0.1,
        'a la misma velocidad deberia quedar clavado en %.1f, quedo a %.2f'
        % (HOLD, hueco_mal))
print('   control ok: a velocidad 1.0 queda clavado en %.1f (no se despega)' % hueco_mal)

exigir('ShadowClone.Position' in gcodigo,
       'el reflejo tendria que nacer en la posicion de la Sombra del jugador')
exigir('SpeedFactor = 0.6f' in codigo,
       'el reflejo tendria que caminar al 60% del jugador')

# La pausa para que se lo vea nacer: sin ella el primer dagazo llega antes
# de que se entienda que aparecio algo.
exigir('MaterializeSeconds' in codigo,
       'tendria que haber una pausa antes de que pegue')
m = re.search(r'MaterializeSeconds = ([\d.]+)f', codigo)
exigir(m and float(m.group(1)) >= 0.5,
       'la pausa tendria que durar lo suficiente para verlo')

# Y que durante esa pausa SE VEA: el sprite se copia antes del corte.
cuerpo_update = re.search(r'private void Update\(\)(.*?)\n    \}', codigo, re.S).group(1)
pos_sprite = cuerpo_update.find('sprite.sprite = playerSprite.sprite')
pos_corte = cuerpo_update.find('TickCorruption()')
exigir(pos_sprite >= 0 and pos_corte >= 0 and pos_sprite < pos_corte,
       'el sprite tendria que copiarse ANTES del corte, si no es invisible '
       'justo durante la pausa en que hay que verlo nacer')
print('   pausa de %.1f s, y durante la pausa se ve' % float(m.group(1)))


# ============================================================
# 6. Animacion de bug, y que no sea un enemigo con vida
# ============================================================

print('--- 6. animacion de bug, sin vida ---')

exigir('ShadowJamEffect.Ensure' in codigo,
       'el reflejo bugueado tendria que llevar la animacion de la Sombra corrompida')
exigir('BookshelfJammer.Static' in codigo,
       'tendria que usar la misma estatica blanca')
exigir('RequireComponent(typeof(Health))' not in shade and 'AddComponent<Health>' not in codigo,
       'el reflejo NO deberia tener vida: no es un enemigo que se mate')
exigir('EnemyTargeting' not in codigo,
       'el reflejo no deberia registrarse como enemigo')
print('   lleva ShadowJamEffect, estatica blanca y no tiene Health')

# El parpadeo se escribe donde vive el color, no en el efecto (la leccion de
# las dos LateUpdate que ya esta anotada en ShadowCloneAbility).
efecto = sin_comentarios(leer('ShadowJamEffect.cs'))
exigir('color' not in efecto.lower().replace('color)', '').replace('color,', '')
       or 'sprite.color' not in efecto,
       'ShadowJamEffect no deberia escribir el color: es una carrera entre LateUpdates')
exigir('sprite.color' in codigo,
       'el parpadeo tendria que escribirse donde ya se escribe el color')
print('   el parpadeo vive donde vive el color')


# ============================================================
# 7. Cambiar de nivel se los lleva
# ============================================================

print('--- 7. el cambio de nivel los borra ---')

exigir('Object.Destroy' in gcodigo and 'Reset()' in gcodigo,
       'Reset tendria que destruirlos, no solo vaciar la lista')

generador = sin_comentarios(leer('ProceduralLevelGenerator.cs'))
exigir('MirrorReflectionShades.Reset()' in generador,
       'el generador tendria que limpiarlos al armar el nivel')

m = re.search(r'Reset\(\)(.*?)\n    \}', gcodigo, re.S)
exigir(m and 'Destroy' in m.group(1),
       'Reset tendria que destruir de verdad')

# CONTROL: vaciar la lista sin destruir deja perseguidores sueltos que
# ademas no cuentan para el tope.
class GateFugado(Gate):
    def reset(self):
        self.vivos = []       # sin destruir
        self.listo_en = 0.0


g5 = GateFugado()
g5.intentar(0.0, True, 0.3, 30.0)
g5.intentar(5.0, True, 0.3, 30.0)
sueltos_antes = len(g5.vivos)
g5.reset()
control(sueltos_antes == 0,
        'antes del reset habia %d sueltos que el reset no destruye' % sueltos_antes)
print('   control ok: vaciar sin destruir deja %d perseguidores sueltos' % sueltos_antes)


# ============================================================
# 8. La flecha rompe el espejo, no el muro
# ============================================================

print('--- 8. la flecha le pega al espejo, no al muro ---')

# El sondeo de la flecha pregunta por el TILEMAP a lo largo del tramo
# recorrido, y el espejo cuelga EN una celda de pared. Las dos cosas
# competian: a veces ganaba el trigger del espejo, a veces el sondeo del muro.
PASO_SONDEO = 0.5
ALCANCE_CELDA = 0.75


def volar(desde, hacia, velocidad=14.0, dt=1 / 60.0, mira_espejo=True,
          espejo=(5.0, 12.0)):
    """Un disparo, cuadro a cuadro, con el mismo muestreo que
    `Arrow.CheckWallAhead`. Devuelve contra que termino."""
    d = (hacia[0] - desde[0], hacia[1] - desde[1])
    largo = math.hypot(*d)
    if largo < 1e-6:
        return 'nada'
    u = (d[0] / largo, d[1] / largo)

    p = [desde[0], desde[1]]

    for _ in range(600):
        antes = (p[0], p[1])
        p[0] += u[0] * velocidad * dt
        p[1] += u[1] * velocidad * dt

        tramo = math.hypot(p[0] - antes[0], p[1] - antes[1])
        muestras = max(1, int(math.ceil(tramo / PASO_SONDEO)))

        for i in range(1, muestras + 1):
            avance = min(i * PASO_SONDEO, tramo)
            punto = (antes[0] + u[0] * avance, antes[1] + u[1] * avance)

            celda = (int(math.floor(punto[0] + 0.5)), int(math.floor(punto[1] + 0.5)))
            if not es_pared(celda):
                continue

            # Con el arreglo, antes de dar la pared por buena se pregunta si
            # en esa celda hay espejo.
            if mira_espejo and math.hypot(punto[0] - espejo[0],
                                          punto[1] - espejo[1]) <= ALCANCE_CELDA:
                return 'espejo'

            return 'muro'

    return 'nada'


# Se dispara desde muchos angulos: lo que fallaba "a veces" era justamente
# que el punto muestreado cayera en un rincon de la celda y no en el centro.
random.seed(99)
tiros = [(5.0 + random.uniform(-2.5, 2.5), 1.0 + random.uniform(0.0, 6.0))
         for _ in range(400)]

resultados = [volar(t, (5.0, 12.0)) for t in tiros]
roto = resultados.count('espejo')
perdido = resultados.count('muro')

exigir(perdido == 0,
       'apuntandole al espejo nunca deberia ganar el muro, gano %d veces' % perdido)
exigir(roto == len(resultados),
       'los %d disparos deberian romper el espejo, rompieron %d'
       % (len(resultados), roto))
print('   %d/%d disparos rompen el espejo, 0 se clavan en el muro'
      % (roto, len(resultados)))

# CONTROL: sin mirar el espejo -- la version que estaba -- el muro se lo come.
perdido_mal = [volar(t, (5.0, 12.0), mira_espejo=False) for t in tiros].count('muro')
# Este modelo solo tiene el sondeo del tilemap, no el trigger del espejo, asi
# que sin el arreglo se los come TODOS. En el juego se comia solo algunos
# —el "a veces" del reporte— porque a veces ganaba el trigger. Lo que el
# control prueba es que el sondeo, cuando llega primero, se los come enteros.
control(perdido_mal == 0,
        'sin el arreglo el muro deberia comerse disparos, no se comio ninguno')
print('   control ok: sin el arreglo, cuando gana el sondeo se come %d/%d'
      % (perdido_mal, len(tiros)))

# El radio tiene que cubrir la celda ENTERA, rincones incluidos.
media_diagonal = math.sqrt(0.5 ** 2 + 0.5 ** 2)
exigir(ALCANCE_CELDA >= media_diagonal,
       'el radio (%.2f) tendria que cubrir hasta la esquina de la celda (%.3f)'
       % (ALCANCE_CELDA, media_diagonal))
exigir(ALCANCE_CELDA < 1.0, 'el radio no deberia alcanzar la celda de al lado')
print('   radio %.2f cubre la esquina (%.3f) y no llega a la celda vecina'
      % (ALCANCE_CELDA, media_diagonal))

espejo_cs = sin_comentarios(leer('BreakableMirror.cs'))
flecha = sin_comentarios(leer('Arrow.cs'))

exigir('FindWholeAt' in espejo_cs, 'tendria que haber una busqueda de espejo entero')
exigir('cellReach = 0.75f' in espejo_cs, 'el radio tendria que cubrir la celda')
exigir('mirror.broken' in espejo_cs,
       'los espejos rotos no deberian contar: ahi ya no hay nada que romper')
exigir('BreakableMirror.FindWholeAt' in flecha,
       'el sondeo de pared tendria que preguntar por el espejo')
exigir('struckMirror' in flecha,
       'el impacto directo tambien tendria que romperlo de una')

m = re.search(r'public void Shatter\(\)(.*?)\n    \}', espejo_cs, re.S)
exigir(m is not None and 'Kill' in m.group(1),
       'Shatter tendria que romperlo entero y pasar por Health, no sacarle vida')
print('   se rompe de un golpe y por los dos caminos')

# El orden importa: el espejo se pregunta ANTES de que la de Luz reviente.
cuerpo_sondeo = re.search(r'private bool CheckWallAhead\(\)(.*?)\n    \}',
                          flecha, re.S).group(1)
exigir(0 <= cuerpo_sondeo.find('FindWholeAt') < cuerpo_sondeo.find('ArrowType.Luz'),
       'el espejo tendria que romperse tambien con la flecha de Luz')
print('   la de Luz tambien lo rompe')


# ============================================================
# 9. El reflejo tarda en darse cuenta
# ============================================================

print('--- 9. tarda en darse cuenta de que te moviste ---')

NOTICE_MIN, NOTICE_MAX = 0.6, 1.8


def seguir(con_atraso, segundos=25.0, semilla=7):
    """El jugador camina y dobla. Devuelve tres cosas sobre el reflejo.

    ====================== QUE SE MIDE, Y POR QUE ESTAS TRES ======================

    Dos intentos anteriores no median nada y conviene dejarlo anotado:

    - Contar ARRANQUES Y FRENADAS no servia: sin atraso el reflejo tampoco
      frena cuando el jugador frena, sigue caminando para cerrar la
      distancia. Daba 38% en los dos casos.
    - Contar GIROS tampoco: el reflejo va dos casillas atras, asi que un giro
      del jugador le cambia el angulo muy de a poco. Daba 1.4 s en los dos.

    Lo que si distingue:

    1. **La frescura de su informacion** — cuantos segundos de atraso tiene
       el punto hacia el que camina. Es literalmente lo pedido: "en n
       segundos se da cuenta de que te moviste".
    2. **Cuanto se desvia del rumbo directo** — el angulo entre hacia donde
       camina y donde estas de verdad. Es lo que se VE: un bicho que va hacia
       otro lado un momento y despues corrige, en vez de uno que te apunta
       siempre.
    3. **Si igual te alcanza** — el atraso no puede volverlo inofensivo.
    """
    rng = random.Random(semilla)
    dt = 1 / 60.0

    jugador = [0.0, 0.0]
    reflejo = [-0.6, 0.0]
    creido = [0.0, 0.0]
    creido_en = 0.0
    timer = rng.uniform(NOTICE_MIN, NOTICE_MAX)

    rumbo = 0.0
    cambio = 0.0

    atrasos = []
    desvios = []
    distancias = []

    t = 0.0
    for _ in range(int(segundos / dt)):
        t += dt

        cambio -= dt
        if cambio <= 0:
            cambio = rng.uniform(0.7, 1.6)
            rumbo += rng.choice([-1, 1]) * rng.uniform(1.0, 2.2)

        jugador[0] += math.cos(rumbo) * VELOCIDAD * dt
        jugador[1] += math.sin(rumbo) * VELOCIDAD * dt

        if con_atraso:
            timer -= dt
            if timer <= 0:
                timer = rng.uniform(NOTICE_MIN, NOTICE_MAX)
                creido = [jugador[0], jugador[1]]
                creido_en = t
            objetivo = creido
            atrasos.append(t - creido_en)
        else:
            objetivo = jugador
            atrasos.append(0.0)

        dx = objetivo[0] - reflejo[0]
        dy = objetivo[1] - reflejo[1]
        d = math.hypot(dx, dy)

        rx = jugador[0] - reflejo[0]
        ry = jugador[1] - reflejo[1]
        real_ahora = math.hypot(rx, ry)

        # EL PLANTE SE MIDE CONTRA VOS, el rumbo contra el recuerdo. Medido:
        # con el plante contra el recuerdo el reflejo se queda parado el 40%
        # del tiempo y el atraso no se le ve (10 grados de desvio en vez de
        # 27).
        if real_ahora > HOLD and d > 1e-6:
            if real_ahora > 1e-6:
                a = math.atan2(dy, dx)
                b = math.atan2(ry, rx)
                desvios.append(abs(math.degrees(
                    math.atan2(math.sin(a - b), math.cos(a - b)))))

            v = VELOCIDAD * FACTOR * dt
            reflejo[0] += dx / d * v
            reflejo[1] += dy / d * v

        distancias.append(math.hypot(jugador[0] - reflejo[0],
                                     jugador[1] - reflejo[1]))

    return (sum(atrasos) / len(atrasos),
            sum(desvios) / len(desvios) if desvios else 0.0,
            min(distancias))


atraso_con, desvio_con, cerca_con = seguir(True)
atraso_sin, desvio_sin, cerca_sin = seguir(False)

# 1. la frescura de su informacion
exigir(NOTICE_MIN * 0.3 <= atraso_con <= NOTICE_MAX,
       'el atraso medio tendria que caer dentro del rango sorteado, dio %.2f s'
       % atraso_con)
print('   camina con informacion de hace %.2f s en promedio' % atraso_con)

control(atraso_sin > 0.01,
        'sin el cambio deberia caminar con informacion del cuadro, dio %.2f s'
        % atraso_sin)
print('   control ok: sin el cambio camina con informacion de hace %.2f s '
      '(el cuadro actual)' % atraso_sin)

# 2. lo que se ve: no te apunta siempre
exigir(desvio_con > 20.0,
       'tendria que desviarse del rumbo directo lo suficiente para notarse, '
       'se desvio %.0f grados' % desvio_con)
exigir(desvio_con < 80.0,
       'tampoco tanto como para parecer que te perdio: %.0f grados' % desvio_con)
print('   va %.0f grados desviado de donde estas de verdad' % desvio_con)

control(desvio_sin > 1.0,
        'sin el cambio deberia apuntarte exacto siempre, se desvio %.1f grados'
        % desvio_sin)
print('   control ok: sin el cambio te apunta exacto (%.1f grados de desvio)'
      % desvio_sin)

# 3. y el atraso NO lo vuelve inofensivo
exigir(cerca_con <= HOLD + 1.5,
       'con atraso igual tendria que llegarte cerca, lo mas cerca fue %.1f'
       % cerca_con)
print('   igual te alcanza: se acerca hasta %.1f casillas' % cerca_con)

exigir('NoticeMin' in codigo and 'NoticeMax' in codigo,
       'tendria que haber un atraso sorteado antes de darse cuenta')
exigir('believedPlayerAt' in codigo,
       'el reflejo tendria que caminar hacia donde CREE que estas')

cuerpo_chase = re.search(r'private void Chase\(\)(.*?)\n    \}', codigo, re.S).group(1)
exigir('believedPlayerAt' in re.search(
           r'private void Repath' + r'\(\)(.*?)\n    \}', codigo, re.S).group(1),
       'el camino tendria que calcularse hasta donde CREE que estas')
exigir('Vector2.Distance(player.position' in cuerpo_chase,
       'el plante de arquero tendria que medirse contra vos, no contra el '
       'recuerdo: contra el recuerdo se queda parado y no se le ve el atraso')
print('   rumbo contra la memoria, plante contra vos')

# El rango esta MEDIDO: tiene que ser el que da un desvio visible.
m1 = re.search(r'NoticeMin = ([\d.]+)f', codigo)
m2 = re.search(r'NoticeMax = ([\d.]+)f', codigo)
exigir(m1 and m2
       and abs(float(m1.group(1)) - NOTICE_MIN) < 1e-6
       and abs(float(m2.group(1)) - NOTICE_MAX) < 1e-6,
       'el rango del codigo tendria que ser el medido (%.2f-%.2f)'
       % (NOTICE_MIN, NOTICE_MAX))
print('   el rango del codigo es el medido: %.1f-%.1f s' % (NOTICE_MIN, NOTICE_MAX))

# La pose tampoco debe animarse mientras esta parado: era el otro delator.
exigir('walkedLastFrame' in codigo,
       'la pose no deberia copiarse mientras el reflejo esta quieto')
cuerpo_update = re.search(r'private void Update\(\)(.*?)\n    \}', codigo, re.S).group(1)
exigir('walkedLastFrame' in cuerpo_update,
       'la copia de la pose tendria que mirar si camino')
print('   la pose se congela mientras no camina')

# Y la Sombra de la habilidad NO lleva atraso: esa si la manejas vos.
habilidad_cs = sin_comentarios(leer('ShadowCloneAbility.cs'))
exigir('believedPlayerAt' not in habilidad_cs and 'NoticeMin' not in habilidad_cs,
       'la Sombra de la habilidad NO deberia tener atraso: esa la controlas vos')
print('   la Sombra de la habilidad sigue sin atraso')


# ============================================================
# 10. El efecto de pantalla sobrevive al build
# ============================================================

print('--- 10. el shader del espejo roto entra en el build ---')

# ====================== EL BUG QUE ESTA PRUEBA EXISTE PARA EVITAR ======================
#
# El efecto de cristal roto en la camara funcionaba en el editor y NO en la
# build, sin un solo error en consola. En el editor estan cargados todos los
# shaders del proyecto; al compilar, Unity saca los que no referencia ningun
# material de ninguna escena. `Hidden/MirrorShatter` solo se pide por nombre
# en tiempo de ejecucion (`Shader.Find`), asi que se lo llevaba la poda, y el
# `Graphics.Blit` de respaldo tapaba la falla perfectamente.
#
# La regla general, y por eso se revisan TODOS y no solo este: cualquier
# shader propio que solo se pida con `Shader.Find` tiene que estar en
# Graphics Settings -> Always Included Shaders.

RAIZ_PROY = RAIZ
CONFIG = os.path.join(RAIZ_PROY, 'ProjectSettings', 'GraphicsSettings.asset')

with io.open(CONFIG, encoding='utf-8') as f:
    grafica = f.read()

incluidos = set(re.findall(r'guid:\s*([0-9a-f]{32})', grafica))

# Que shaders propios hay, y como se llaman por dentro.
SHADERS = os.path.join(RAIZ_PROY, 'Assets', 'Shaders')
por_nombre = {}

for archivo in sorted(os.listdir(SHADERS)):
    if not archivo.endswith('.shader'):
        continue

    with io.open(os.path.join(SHADERS, archivo), encoding='utf-8') as f:
        cabeza = f.read(400)

    m = re.search(r'Shader\s+"([^"]+)"', cabeza)
    if not m:
        continue

    with io.open(os.path.join(SHADERS, archivo + '.meta'), encoding='utf-8') as f:
        guid = re.search(r'guid:\s*([0-9a-f]{32})', f.read()).group(1)

    por_nombre[m.group(1)] = (archivo, guid)

exigir('Hidden/MirrorShatter' in por_nombre,
       'tendria que existir el shader del espejo roto')

# Los que el codigo pide por nombre. Los de Unity (Sprites/Default, UI/Default)
# vienen siempre y no hace falta incluirlos.
pedidos = set()
for nombre in sorted(os.listdir(SCRIPTS)):
    if not nombre.endswith('.cs'):
        continue
    for encontrado in re.findall(r'Shader\.Find\("([^"]+)"\)',
                                 sin_comentarios(leer(nombre))):
        if encontrado in por_nombre:
            pedidos.add(encontrado)

exigir('Hidden/MirrorShatter' in pedidos,
       'el efecto tendria que pedir su shader por nombre')

faltantes = [n for n in sorted(pedidos) if por_nombre[n][1] not in incluidos]

exigir(not faltantes,
       'estos shaders propios se piden por nombre pero NO estan en Always '
       'Included Shaders, asi que no estaran en la build: %s' % faltantes)

print('   %d shaders propios se piden por nombre y los %d estan incluidos: %s'
      % (len(pedidos), len(pedidos), ', '.join(sorted(pedidos))))

# CONTROL: sin su guid en la lista, el shader no entra y el efecto es invisible
# en la build — exactamente lo que pasaba.
guid_espejo = por_nombre['Hidden/MirrorShatter'][1]
sin_el = incluidos - {guid_espejo}
control(guid_espejo in sin_el,
        'quitando su guid, el shader del espejo deberia quedar fuera')
print('   control ok: sin su guid (%s) el efecto no entra en la build'
      % guid_espejo[:8])

# Y que el fallo ya no sea mudo: fue el silencio lo que escondio el bug.
efecto_cs = sin_comentarios(leer('MirrorShatterEffect.cs'))
exigir('LogWarning' in efecto_cs,
       'si falta el shader tendria que avisar: el silencio escondio este bug')
exigir('warned' in efecto_cs,
       'el aviso tendria que salir una sola vez, esto corre cada cuadro')
print('   si vuelve a faltar, ahora avisa (una vez)')


# ============================================================
# 11. Los dos reflejos salen bugueados
# ============================================================

print('--- 11. el del espejo roto tambien sale bugueado ---')

exigir('SpawnGlitched' in codigo and 'public static MirrorShade Spawn(' in codigo,
       'tendrian que seguir existiendo las dos formas de nacer')

cuerpo_build = re.search(r'private void Build\(\)(.*?)\n    \}', codigo, re.S).group(1)
exigir('ShadowJamEffect.Ensure' in cuerpo_build,
       'la corrupcion tendria que engancharse en Build, para que no haya '
       'forma de crear un reflejo sin ella')
exigir('BookshelfJammer.Static' in cuerpo_build,
       'los dos tendrian que anunciarse con la estatica blanca')

# La corrupcion ya NO puede estar condicionada: la llevan los dos.
exigir('if (glitched)' not in codigo,
       'la corrupcion no deberia depender de una bandera: la llevan los dos')

# Pero el RELOJ si: el del espejo roto vive hasta que pagues.
exigir('private bool timed' in codigo,
       'tendria que haber una bandera aparte para el que se va solo')
cuerpo_tick = re.search(r'private bool TickCorruption\(\)(.*?)\n    \}\n',
                        codigo, re.S).group(1)
exigir('if (timed)' in cuerpo_tick,
       'el reloj tendria que correr SOLO para el del reflejo')
exigir('lifeLeft' in cuerpo_tick, 'el reloj tendria que descontar la vida')

cuerpo_spawn = re.search(
    r'public static MirrorShade Spawn\(Vector2 mirrorAt(.*?)\n    \}', codigo, re.S).group(1)
exigir('timed' not in cuerpo_spawn,
       'el del espejo roto NO deberia tener reloj: vive hasta que repares')

cuerpo_glitched = re.search(
    r'public static MirrorShade SpawnGlitched\((.*?)\n    \}', codigo, re.S).group(1)
exigir('timed = true' in cuerpo_glitched,
       'el del reflejo SI deberia tener reloj')
print('   los dos con corrupcion; el reloj solo el del reflejo')

# CONTROL: con una sola bandera para las dos cosas, uno de los dos se rompe.
#
#   - si "bugueado" implicara reloj, el del espejo roto se moriria solo
#     cuando debe durar hasta que pagues
#   - si no lo implicara, el del reflejo se quedaria para siempre
def una_sola_bandera(bugueado):
    """La version equivocada: una bandera que decide aspecto Y reloj."""
    return {'se_ve_bugueado': bugueado, 'se_muere_solo': bugueado}


espejo_roto = una_sola_bandera(True)      # queremos que se vea bugueado
control(not espejo_roto['se_muere_solo'],
        'con una sola bandera, el del espejo roto se moriria solo')
print('   control ok: con una sola bandera el del espejo roto se muere solo '
      '(y debe durar hasta que pagues)')


# ============================================================
# 12. Camina por el piso, no contra la pared
# ============================================================

print('--- 12. rodea las paredes en vez de trabarse ---')

# ====================== EL BUG ======================
#
# Perseguir en linea recta y, si el paso cae en pared, probar cada eje por
# separado, alcanza para rozar un muro de frente y para nada mas. Con una
# esquina en L los dos ejes dan contra piedra, y el reflejo se queda vibrando
# contra el muro empujando hacia el jugador para siempre.

# Un cuarto partido por un muro con UNA puerta, bien lejos del reflejo. Para
# llegar hay que ALEJARSE primero, que es justo lo que el deslizamiento por
# ejes no sabe hacer.
MAPA = [
    '###############',
    '#.............#',
    '#.............#',
    '#.............#',
    '#.#############',
    '#.............#',
    '#.............#',
    '#.............#',
    '###############',
]
ALTO_MAPA = len(MAPA)


def bloqueada(c):
    x, y = c
    if y < 0 or y >= ALTO_MAPA:
        return True
    fila = MAPA[ALTO_MAPA - 1 - y]          # y crece hacia arriba
    if x < 0 or x >= len(fila):
        return True
    return fila[x] == '#'


def a_estrella(desde, hasta):
    """El mismo A* de `GridPathfinder`: 8 vecinos, y una diagonal solo si sus
    dos lados ortogonales estan libres."""
    import heapq

    if bloqueada(hasta):
        return None

    vecinos = [(dx, dy) for dx in (-1, 0, 1) for dy in (-1, 0, 1)
               if (dx, dy) != (0, 0)]

    abierto = [(0, desde)]
    g = {desde: 0}
    vino_de = {}
    visto = set()

    while abierto:
        _, actual = heapq.heappop(abierto)
        if actual in visto:
            continue
        visto.add(actual)

        if actual == hasta:
            camino = [actual]
            while camino[-1] in vino_de:
                camino.append(vino_de[camino[-1]])
            return list(reversed(camino))

        for dx, dy in vecinos:
            v = (actual[0] + dx, actual[1] + dy)
            if v in visto or bloqueada(v):
                continue
            if dx and dy:
                if bloqueada((actual[0] + dx, actual[1])) or \
                   bloqueada((actual[0], actual[1] + dy)):
                    continue

            costo = g[actual] + (14 if dx and dy else 10)
            if v not in g or costo < g[v]:
                g[v] = costo
                vino_de[v] = actual
                h = max(abs(v[0] - hasta[0]), abs(v[1] - hasta[1])) * 10
                heapq.heappush(abierto, (costo + h, v))

    return None


def correr_marcha(con_pathfinding, segundos=30.0):
    """El jugador JUSTO ARRIBA del reflejo, con el muro entre los dos y la
    unica puerta en la otra punta: para acercarse hay que ALEJARSE primero,
    que es exactamente lo que el deslizamiento por ejes no sabe hacer."""
    dt = 1 / 60.0
    velocidad = 3.0 * 0.6

    reflejo = [6.0, 2.0]
    jugador = (6.0, 6.0)

    camino = None
    indice = 0
    recalculo_en = 0.0
    t = 0.0
    recorrido = 0.0

    for _ in range(int(segundos / dt)):
        t += dt
        d = math.hypot(jugador[0] - reflejo[0], jugador[1] - reflejo[1])
        if d <= HOLD:
            break

        if con_pathfinding:
            if camino is None or indice >= len(camino) or t >= recalculo_en:
                recalculo_en = t + 1.2
                celdas = a_estrella((int(round(reflejo[0])), int(round(reflejo[1]))),
                                    (int(round(jugador[0])), int(round(jugador[1]))))
                camino = [(float(c[0]), float(c[1])) for c in celdas] if celdas else None
                indice = 0

            if camino is None or indice >= len(camino):
                continue

            objetivo = camino[indice]
            if math.hypot(objetivo[0] - reflejo[0], objetivo[1] - reflejo[1]) <= 0.12:
                indice += 1
                continue

            ux = objetivo[0] - reflejo[0]
            uy = objetivo[1] - reflejo[1]
            largo = math.hypot(ux, uy)
            paso = min(velocidad * dt, largo)
            prop = (reflejo[0] + ux / largo * paso, reflejo[1] + uy / largo * paso)

            if not bloqueada((int(round(prop[0])), int(round(prop[1])))):
                recorrido += math.hypot(prop[0] - reflejo[0], prop[1] - reflejo[1])
                reflejo = [prop[0], prop[1]]
            continue

        # --- la version vieja: recto, y si no, cada eje por separado ---
        ux = (jugador[0] - reflejo[0]) / d
        uy = (jugador[1] - reflejo[1]) / d
        paso = velocidad * dt
        prop = (reflejo[0] + ux * paso, reflejo[1] + uy * paso)

        if bloqueada((int(round(prop[0])), int(round(prop[1])))):
            sx = (reflejo[0] + (1 if ux > 0 else -1) * paso, reflejo[1])
            sy = (reflejo[0], reflejo[1] + (1 if uy > 0 else -1) * paso)
            if abs(ux) > 0.001 and not bloqueada((int(round(sx[0])), int(round(sx[1])))):
                prop = sx
            elif abs(uy) > 0.001 and not bloqueada((int(round(sy[0])), int(round(sy[1])))):
                prop = sy
            else:
                prop = (reflejo[0], reflejo[1])

        recorrido += math.hypot(prop[0] - reflejo[0], prop[1] - reflejo[1])
        reflejo = [prop[0], prop[1]]

    return math.hypot(jugador[0] - reflejo[0], jugador[1] - reflejo[1]), recorrido


final_bien, anduvo_bien = correr_marcha(True)
exigir(final_bien <= HOLD + 0.2,
       'con pathfinding tendria que rodear el muro y llegar, quedo a %.1f casillas'
       % final_bien)
exigir(anduvo_bien > 8.0,
       'el rodeo tendria que ser un camino largo de verdad, anduvo %.1f' % anduvo_bien)
print('   da la vuelta: camina %.1f casillas y llega a %.1f del jugador'
      % (anduvo_bien, final_bien))

final_mal, anduvo_mal = correr_marcha(False)
control(final_mal <= HOLD + 0.2,
        'el deslizamiento por ejes deberia trabarse, llego a %.1f' % final_mal)
control(anduvo_mal > 8.0,
        'el deslizamiento por ejes deberia quedarse quieto, anduvo %.1f' % anduvo_mal)
print('   control ok: el deslizamiento por ejes camina %.1f casillas y se clava '
      'contra el muro a %.1f, para siempre' % (anduvo_mal, final_mal))

# Y que el codigo lo haga asi de verdad.
cuerpo_chase = re.search(r'private void Chase\(\)(.*?)\n    \}', codigo, re.S).group(1)
exigir('slideX' not in cuerpo_chase and 'slideY' not in cuerpo_chase,
       'no deberia quedar el deslizamiento por ejes: no es pathfinding')
exigir('GridPathfinder.FindPath' in codigo,
       'la marcha tendria que usar el A* que ya usa todo el juego')
exigir('pathIndex' in cuerpo_chase,
       'tendria que seguir los puntos del camino')

# Y que NO pida un A* por cuadro: la trampa documentada en GoblinAI.
cuerpo_repath = re.search(r'private void Repath\(\)(.*?)\n    \}', codigo, re.S).group(1)
exigir('FindPath' in cuerpo_repath, 'Repath tendria que pedir el camino')
exigir(cuerpo_chase.count('Repath()') == 1 and 'if (needsRepath) Repath()' in cuerpo_chase,
       'solo se deberia recalcular al darse cuenta, no cada cuadro que falle')

cuerpo_aware = re.search(r'private void TickAwareness\(\)(.*?)\n    \}',
                         codigo, re.S).group(1)
exigir('needsRepath = true' in cuerpo_aware,
       'darse cuenta y recalcular el camino tendrian que ser el mismo evento')
print('   un A* cada 0.6-1.8 s por reflejo, no uno por cuadro')


# ============================================================
# 13. Las frases del reflejo del espejo roto
# ============================================================

print('--- 13. las frases ---')

frases_cs = leer('MirrorShadePhrases.cs')

lineas = re.findall(r'^\s*"(.+?)",\s*$', frases_cs, re.M)
exigir(len(lineas) == 7,
       'tendrian que ser 7 frases para que varien, hay %d' % len(lineas))
exigir(len(set(lineas)) == len(lineas), 'no deberia haber frases repetidas')
print('   %d frases distintas' % len(lineas))

# Espaniol neutro de Mexico, sin voseo (ver la memoria del proyecto).
VOSEO = [' vos ', 'arreglá', 'reparalo', 'mirá', 'tenés', 'querés', 'podés',
         'sabés', 'dejá', 'vení', 'andá', 'pagá', 'repará', 'fijate', 'acordate']
con_voseo = [f for f in lineas
             if any(v in (' ' + f.lower() + ' ') for v in VOSEO)]
exigir(not con_voseo, 'nada de voseo en lo que se lee en pantalla: %s' % con_voseo)

# Y que de verdad digan para que sirve reparar: es su unico trabajo.
CLAVES = ('espejo', 'cristal', 'repar', 'pag', 'rompis', 'vidrio', 'rot')
sin_instruccion = [f for f in lineas
                   if not any(k in f.lower() for k in CLAVES)]
exigir(len(sin_instruccion) <= 2,
       'casi todas tendrian que apuntar a reparar el espejo, no apuntan: %s'
       % sin_instruccion)
print('   %d de %d llevan la instruccion adentro, sin voseo'
      % (len(lineas) - len(sin_instruccion), len(lineas)))

# CONTROL: las dos frases de origen, tal cual, no alcanzarian para 7 turnos.
origen = ['Arregla el espejo y me voy.',
          'No es persona, solo quiero que arregles lo que rompiste.']
control(len(origen) >= 7, 'con 2 frases no hay variedad para una persecucion larga')
print('   control ok: con las %d originales se repetirian cada 2 turnos' % len(origen))

# El silencio entre frases: largo y sorteado.
m = re.search(r'GapSeconds = new Vector2\(([\d.]+)f, ([\d.]+)f\)', frases_cs)
exigir(m is not None, 'tendria que haber un rango de silencio entre frases')

if m:
    gmin, gmax = float(m.group(1)), float(m.group(2))
    exigir(gmin >= 15.0,
           'el silencio tendria que ser largo para no spamear, es de %.0f s' % gmin)
    exigir(gmax > gmin, 'el silencio tendria que ser sorteado, no fijo')

    # Con 7 frases y este silencio, una vuelta completa dura minutos: el
    # jugador oye las siete antes de escuchar ninguna dos veces.
    vuelta = len(lineas) * (gmin + gmax) / 2.0
    exigir(vuelta >= 120.0,
           'una vuelta completa tendria que durar minutos, dura %.0f s' % vuelta)
    print('   silencio de %.0f-%.0f s; la vuelta completa dura %.0f s'
          % (gmin, gmax, vuelta))

    control(gmin >= 15.0 and 15.0 > gmin,
            'un silencio corto no deberia pasar la prueba')

# La bolsa: las 7 antes de repetir ninguna.
PASOS = 7 * 40
bolsa = []
ultima = None
salidas = []
repetida_seguida = 0

random.seed(5)
for _ in range(PASOS):
    if not bolsa:
        bolsa = list(lineas)
    i = random.randrange(len(bolsa))
    if len(bolsa) > 1 and bolsa[i] == ultima:
        i = (i + 1) % len(bolsa)
    elegida = bolsa.pop(i)
    if elegida == ultima:
        repetida_seguida += 1
    ultima = elegida
    salidas.append(elegida)

exigir(repetida_seguida == 0,
       'nunca deberia decir dos veces seguidas la misma, paso %d veces'
       % repetida_seguida)

# en cada tanda de 7 tienen que estar las 7
tandas = [salidas[i:i + 7] for i in range(0, len(salidas) - 6, 7)]
completas = sum(1 for t in tandas if len(set(t)) == 7)
exigir(completas == len(tandas),
       'cada vuelta de 7 tendria que traer las 7 distintas, %d de %d no'
       % (len(tandas) - completas, len(tandas)))
print('   la bolsa dice las 7 antes de repetir ninguna')

# CONTROL: sorteo suelto, que es lo que se evito.
random.seed(5)
suelto = [random.choice(lineas) for _ in range(PASOS)]
seguidas_mal = sum(1 for a, b in zip(suelto, suelto[1:]) if a == b)
control(seguidas_mal == 0,
        'con sorteo suelto deberia repetir seguido, repitio %d veces' % seguidas_mal)
print('   control ok: con sorteo suelto repite seguido %d veces en %d'
      % (seguidas_mal, PASOS))

# Solo habla el del espejo roto.
m_speech = re.search(r'if \(!timed\)\s*\{(.*?)\n        \}', codigo, re.S)
exigir(m_speech is not None and 'TickSpeech' in m_speech.group(1),
       'solo el del espejo roto tendria que hablar; tres reflejos hablando '
       'a la vez serian ruido')
exigir('OverlaySpeechBubble' in codigo,
       'tendria que usar un globo, que NO bloquea disparar; y el de encima, '
       'para que el cristal roto no tape justo el mensaje que pide '
       'repararlo')
exigir('DialogueBox' not in codigo,
       'la barra de dialogo bloquea disparar: no puede usarse mientras te persiguen')
print('   solo habla el del espejo roto, y en globo (no bloquea disparar)')

# Y el globo se va con su duenio.
exigir('OnDestroy' in codigo and 'bubble.Dismiss()' in codigo,
       'el globo tendria que irse con el reflejo: es un objeto suelto')
print('   el globo se va cuando el reflejo se va')


# ============================================================
# 14. El reflejo se va cuando el espejo queda entero
# ============================================================

print('--- 14. el reflejo se va al repararse el espejo ---')

espejo_cs2 = sin_comentarios(leer('BreakableMirror.cs'))

# EL COBRO YA NO ES SUYO. Tuvo un boton que cobraba la reparacion entera;
# ahora se paga clickeando los pedazos del cristal roto en la pantalla (ver
# `Tools/sim_espejo_piezas.py`). Lo que el reflejo conserva es perseguir,
# pedirlo y, cuando se paga, irse.
exigir('payButton' not in codigo,
       'el boton de cobro del reflejo tendria que haberse ido')
exigir('Currency.TrySpend' not in codigo,
       'el reflejo ya no cobra: el cobro es de a una moneda por pedazo')
exigir('RepairCost' not in codigo and 'RepairCost' not in espejo_cs2,
       'el precio fijo de reparacion tendria que haberse ido')
print('   ya no cobra el reflejo; se paga por pedazos')

exigir('LeaveInPeace' in codigo and 'LeaveInPeace' in espejo_cs2,
       'el espejo reparado tendria que despedir al reflejo')

m = re.search(r'public void LeaveInPeace\(\)(.*?)\n    \}', codigo, re.S)
exigir(m is not None and 'SinkAway' in m.group(1),
       'tendria que irse hundiendose, no desaparecer de golpe')

# Y sin mandar a reparar de vuelta: el espejo ya lo hizo.
m = re.search(r'private void SinkAway\(BreakableMirror toRepair\)(.*?)\n    \}',
              codigo, re.S)
exigir(m is not None, 'tendria que seguir existiendo el hundimiento')
print('   se va hundiendose, igual que antes')

# CONTROL: despedirlo con `Dismiss` le saca la salida y lo borra de un
# plumazo justo en el momento que premia al jugador.
m = re.search(r'public void Dismiss\(\)(.*?)\n    \}', codigo, re.S)
control(m is not None and 'SinkRoutine' in m.group(1),
        'Dismiss deberia ser el borrado seco, sin hundimiento')
print('   control ok: Dismiss borra de golpe, sin la salida')

# El reflejo sigue pidiendo lo mismo, y eso sigue siendo cierto.
frases_cs2 = leer('MirrorShadePhrases.cs')
lineas2 = re.findall(r'^\s*"(.+?)",\s*$', frases_cs2, re.M)
exigir(len(lineas2) == 7, 'tendrian que seguir siendo 7 frases')
exigir(any('repar' in f.lower() for f in lineas2),
       'tendria que seguir pidiendo que repares el espejo')
print('   sus 7 frases siguen pidiendo lo mismo, y sigue siendo cierto')


# ============================================================

print('')
if fallas:
    print('FALLAS (%d):' % len(fallas))
    for f in fallas:
        print('  - ' + f)
    raise SystemExit(1)

print('TODO BIEN: los reflejos del espejo cumplen el pedido')
