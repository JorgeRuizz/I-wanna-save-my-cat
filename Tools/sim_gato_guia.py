# -*- coding: utf-8 -*-
"""
El gato guia del tutorial: cuando arranca, cuando lo alcanza y donde se para.

EL PEDIDO

  "Ajusta UpdateMovement para que el gato guia deje de seguir instantaneamente
  al jugador desde una posicion fija a la izquierda. Cuando el jugador empiece
  a moverse, el gato debe esperar un retraso aleatorio breve y luego alcanzarlo
  suavemente. Sortea ese retraso una sola vez por inicio de movimiento. Haz que
  el gato tambien elija distintas posiciones cercanas alrededor del jugador,
  como izquierda, derecha y diagonales. Manten cada posicion durante un
  intervalo antes de cambiarla y haz que vuele suavemente entre ellas. Conserva
  el aleteo, la flotacion y la sombra. Verifica que, al arrancar, frenar o
  cambiar de direccion, el gato acompane al jugador con movimiento propio y sin
  saltos bruscos."

COMO SE REVISA

  `UpdateMovement` se porta a Python tal cual, con las constantes LEIDAS del
  propio .cs, y se le pasa un jugador que arranca, camina, frena, vuelve a
  arrancar y cambia de direccion. Sobre esa corrida se mide:

  1. El retraso se sortea una sola vez por arranque: tantos sorteos como
     flancos de "se puso en movimiento", ni uno mas.
  2. Durante el retraso el gato NO sigue: el jugador se le va.
  3. Despues lo alcanza: el rezago vuelve a cerrarse y se queda cerrado.
  4. Sin saltos bruscos: ningun cuadro lo mueve de golpe.
  5. Ronda varios lugares, nunca repite el que tenia y aguanta en cada uno el
     intervalo entero.
  6. Ninguno de esos lugares queda mas lejos que el puesto fijo de antes.
  7. El aleteo, la flotacion y la sombra siguen ahi.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Sortear el retraso cada cuadro en vez de en el flanco.
  B. Asignar la posicion en vez de interpolarla (el salto brusco).
  C. Un solo lugar fijo, como estaba antes.
  D. Sin retraso: el seguimiento instantaneo que se pidio sacar.
  E. Cambiar de lugar de golpe, sin planear hacia el nuevo.
"""
import io
import math
import os
import random
import re
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(os.path.dirname(AQUI), 'Assets', 'Scripts')

GATO = io.open(os.path.join(SRC, 'TutorialCat.cs'), encoding='utf-8').read()

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def constante(nombre):
    """Lee una constante del .cs para que la simulacion no invente numeros."""
    m = re.search(r'const float %s = (-?[\d.]+)f;' % nombre, GATO)
    if m is None:
        fallos.append("falta la constante `%s`" % nombre)
        return 0.0
    return float(m.group(1))


def serializado(nombre):
    m = re.search(r'private float %s = (-?[\d.]+)f;' % nombre, GATO)
    if m is None:
        fallos.append("falta el campo `%s`" % nombre)
        return 0.0
    return float(m.group(1))


START_MIN = constante('StartDelayMin')
START_MAX = constante('StartDelayMax')
MOVING_SPEED = constante('MovingSpeed')
HOLD_MIN = constante('SpotHoldMin')
HOLD_MAX = constante('SpotHoldMax')
BOOST = constante('CatchUpBoost')
GAP = constante('CatchUpGap')

LERP = serializado('followLerpSpeed')
SWAY = serializado('idleSway')
SWAY_SPEED = serializado('idleSwaySpeed')
HOVER = serializado('hoverHeight')
HOVER_SPEED = serializado('hoverSpeed')

m = re.search(r'followOffset = new Vector2\((-?[\d.]+)f, (-?[\d.]+)f\)', GATO)
chequear(m is not None, "`followOffset` no existe")
OFF = (float(m.group(1)), float(m.group(2))) if m else (0.0, 0.0)

GLIDE = constante('SpotGlideSpeed')
TOPE = constante('MaxFlightSpeed')

# La caminata del jugador, leida de su propio archivo: es de donde sale el
# tope de vuelo y el limite de lo que puede considerarse un salto.
JUGADOR = io.open(os.path.join(SRC, 'PlayerController.cs'),
                  encoding='utf-8').read()
mv = re.search(r'private float moveSpeed = ([\d.]+)f;', JUGADOR)
chequear(mv is not None, "no se pudo leer `moveSpeed` del jugador")
VELOCIDAD = float(mv.group(1)) if mv else 3.0

# Solo los de la tabla `Spots`: el archivo tiene otros `Vector2` sueltos (el
# pivote del sprite de la sombra, sin ir mas lejos) y recogerlos los contaria
# como lugares.
tabla = re.search(r'Vector2\[\] Spots =\s*\{(.*?)\};', GATO, re.S)
chequear(tabla is not None, "la tabla `Spots` no existe")
SPOTS = [(float(a), float(b)) for a, b in
         re.findall(r'new Vector2\((-?[\d.]+)f, (-?[\d.]+)f\)',
                    tabla.group(1) if tabla else '')]

print("=" * 74)
print("El gato guia del tutorial")
print("=" * 74)
print("")
print("   leidos del .cs: retraso %.2f-%.2fs, lugar %.1f-%.1fs, %d lugares"
      % (START_MIN, START_MAX, HOLD_MIN, HOLD_MAX, len(SPOTS)))

chequear(len(SPOTS) >= 4,
         "solo hay %d lugares: se pidieron izquierda, derecha y diagonales"
         % len(SPOTS))


# ====================================================================
# El gato, portado de `UpdateMovement`
# ====================================================================

DT = 1.0 / 60.0


def dist(a, b):
    return math.hypot(a[0] - b[0], a[1] - b[1])


class Gato(object):
    """Puerto de `UpdateMovement` + `TickStartDelay` + `TickSpot`.

    Las variantes son los controles: cada una rompe UNA cosa."""

    def __init__(self, pos, sortea_cada_cuadro=False, teleporta=False,
                 un_solo_lugar=False, sin_retraso=False, sin_planeo=False):
        self.pos = pos
        self.hover_phase = 0.0
        self.spot = 0
        self.spot_remaining = 0.0
        self.player_was = None
        self.player_was_moving = False
        self.start_delay = 0.0
        self.held_point = pos
        self.glide = (OFF[0], OFF[1])

        self.sortea_cada_cuadro = sortea_cada_cuadro
        self.teleporta = teleporta
        self.un_solo_lugar = un_solo_lugar
        self.sin_retraso = sin_retraso
        self.sin_planeo = sin_planeo

        # lo que se mide
        self.sorteos = 0
        self.flancos = 0
        self.cambios_de_lugar = []      # (tiempo, indice)
        self.pasos = []                 # cuanto se movio cada cuadro
        self.pasos_del_blanco = []      # cuanto se movio el BLANCO
        self.blanco_previo = None
        self.esperaba = False
        self.historia = []              # (t, rezago, esperando)

    def spot_offset(self, index):
        s = SPOTS[index]
        return (s[0] * abs(OFF[0]), s[1] * OFF[1] * 0.5)

    def tick_start_delay(self, player, dt, sway):
        if self.player_was is None:
            self.player_was = player

        moving = dist(player, self.player_was) / dt > MOVING_SPEED
        self.player_was = player

        flanco = moving and not self.player_was_moving
        if flanco:
            self.flancos += 1

        if self.sortea_cada_cuadro:
            # CONTROL A: cada cuadro mientras se mueve.
            if moving:
                self.start_delay = random.uniform(START_MIN, START_MAX)
                self.sorteos += 1
                self.held_point = (self.pos[0] - sway[0], self.pos[1] - sway[1])
        elif flanco and not self.sin_retraso:
            self.start_delay = random.uniform(START_MIN, START_MAX)
            self.sorteos += 1
            self.held_point = (self.pos[0] - sway[0], self.pos[1] - sway[1])

        self.player_was_moving = moving

        if self.start_delay > 0.0:
            self.start_delay -= dt

    def tick_spot(self, dt, t):
        if self.un_solo_lugar:
            return                      # CONTROL C

        self.spot_remaining -= dt
        if self.spot_remaining > 0.0:
            return

        self.spot_remaining = random.uniform(HOLD_MIN, HOLD_MAX)

        pick = random.randrange(0, len(SPOTS) - 1)
        self.spot = pick + 1 if pick >= self.spot else pick
        self.cambios_de_lugar.append((t, self.spot))

    def step(self, player, dt, t):
        self.hover_phase += dt * HOVER_SPEED

        sway = (math.sin(self.hover_phase * SWAY_SPEED) * SWAY,
                math.sin(self.hover_phase) * (HOVER + SWAY))

        self.tick_start_delay(player, dt, sway)
        self.tick_spot(dt, t)

        destino = self.spot_offset(self.spot)
        if self.sin_planeo:
            self.glide = destino          # CONTROL E
        else:
            k = min(GLIDE * dt, 1.0)
            self.glide = (self.glide[0] + (destino[0] - self.glide[0]) * k,
                          self.glide[1] + (destino[1] - self.glide[1]) * k)

        esperando = self.start_delay > 0.0
        if esperando:
            base = self.held_point
        else:
            base = (player[0] + self.glide[0], player[1] + self.glide[1])

        target = (base[0] + sway[0], base[1] + sway[1])

        # El paso del blanco se anota SOLO fuera de la espera y de su salida.
        #
        # Al terminar la espera el blanco si cambia de golpe —deja de ser el
        # punto donde el gato estaba parado y vuelve a ser el jugador— y eso es
        # a proposito: el gato esta QUIETO y arranca. Como el tope de vuelo le
        # pone velocidad maxima, eso no se ve como un salto sino como un
        # arranque, que es justamente lo que se pidio. Lo que si seria un salto
        # es que el blanco se mueva de golpe mientras el gato ya esta volando
        # detras, y eso es lo que mide esta lista.
        if self.blanco_previo is not None and not esperando and not self.esperaba:
            self.pasos_del_blanco.append(dist(self.blanco_previo, target))
        self.blanco_previo = target
        self.esperaba = esperando

        antes = self.pos
        if self.teleporta:
            self.pos = target           # CONTROL B
        else:
            k = min(LERP * (1.0 + BOOST * min(dist(self.pos, target) / GAP, 1.0))
                    * dt, 1.0)
            nxt = (self.pos[0] + (target[0] - self.pos[0]) * k,
                   self.pos[1] + (target[1] - self.pos[1]) * k)

            # El tope de vuelo, que es lo unico que le pone velocidad maxima
            # a un lerp (`Vector2.MoveTowards` en el juego).
            d = dist(self.pos, nxt)
            if d > TOPE * dt and d > 0.0:
                f = TOPE * dt / d
                nxt = (self.pos[0] + (nxt[0] - self.pos[0]) * f,
                       self.pos[1] + (nxt[1] - self.pos[1]) * f)

            self.pos = nxt

        self.pasos.append(dist(antes, self.pos))

        # El rezago se mide contra donde TENDRIA que estar en este cuadro:
        # el lugar donde anda el planeo, con el balanceo incluido. Medirlo
        # contra el destino pelado contaria la mudanza como rezago, y medirlo
        # sin el balanceo dejaria un rezago de fondo que es el balanceo mismo.
        anchor = (player[0] + self.glide[0] + sway[0],
                  player[1] + self.glide[1] + sway[1])
        self.historia.append((t, dist(self.pos, anchor), esperando))


# ====================================================================
# El jugador: arranca, camina, frena, arranca al reves
# ====================================================================
#
# La caminata sale de `PlayerController.moveSpeed`; lo que importa aca es que
# este bien por encima de `MovingSpeed`, que es lo que separa "quieto" de
# "arranco".


def ruta(t):
    """Donde esta el jugador en el segundo `t`, y si deberia contar como
    moviendose. Tramos de 3s: quieto, derecha, quieto, izquierda, quieto..."""
    tramos = [(0.0, 0.0), (3.0, 1.0), (6.0, 0.0), (9.0, -1.0), (12.0, 0.0),
              (15.0, 1.0), (18.0, 0.0), (21.0, -1.0), (24.0, 0.0),
              (27.0, 1.0), (30.0, 0.0)]
    x = 0.0
    prev_t, prev_dir = tramos[0]
    for borde, direccion in tramos[1:]:
        if t <= borde:
            return x + prev_dir * VELOCIDAD * (t - prev_t)
        x += prev_dir * VELOCIDAD * (borde - prev_t)
        prev_t, prev_dir = borde, direccion
    return x


DURACION = 30.0
ARRANQUES = 5       # los tramos de la ruta que empiezan a moverse


def correr(**kwargs):
    random.seed(7)
    gato = Gato((-abs(OFF[0]), OFF[1]), **kwargs)
    t = 0.0
    while t < DURACION:
        gato.step((ruta(t), 0.0), DT, t)
        t += DT
    return gato


# ====================================================================
# 1. El retraso se sortea una sola vez por arranque
# ====================================================================
print("")
print("-" * 74)
print("1. Cuantas veces se sortea el retraso")

g = correr()
print("   arranques detectados: %d   sorteos: %d" % (g.flancos, g.sorteos))

chequear(g.flancos >= ARRANQUES,
         "la ruta tiene %d arranques y se detectaron %d: `MovingSpeed` esta "
         "demasiado alto" % (ARRANQUES, g.flancos))
chequear(g.sorteos == g.flancos,
         "se sorteo %d veces para %d arranques" % (g.sorteos, g.flancos))

ctrl = correr(sortea_cada_cuadro=True)
print("   control A (sorteando cada cuadro): %d sorteos -> tiene que fallar"
      % ctrl.sorteos)
chequear(ctrl.sorteos > ctrl.flancos * 2,
         "CONTROL A NO FALLO: sortear cada cuadro tendria que dar muchisimos "
         "mas sorteos que arranques")


# ====================================================================
# 2. Durante el retraso el jugador se le va
# ====================================================================
print("")
print("-" * 74)
print("2. El arranque: el gato tarda en reaccionar")

esperando = [rez for _, rez, esp in g.historia if esp]
chequear(len(esperando) > 0, "nunca llego a esperar: el retraso no se aplica")

# El rezago maximo de la corrida normal contra el de un gato sin retraso.
pico = max(rez for _, rez, _ in g.historia)
d = correr(sin_retraso=True)
pico_d = max(rez for _, rez, _ in d.historia)

print("   rezago maximo con retraso:  %.2f u" % pico)
print("   control D (sin retraso):    %.2f u -> tiene que ser menor" % pico_d)

chequear(pico > pico_d * 1.08,
         "CONTROL D NO FALLO: el gato con retraso se rezaga %.2f y el que "
         "sigue al instante %.2f; el retraso no esta cambiando nada"
         % (pico, pico_d))


# ====================================================================
# 3. Y despues lo alcanza
# ====================================================================
print("")
print("-" * 74)
print("3. El alcance: el rezago se vuelve a cerrar")

# Al final de cada tramo de caminata el gato ya tendria que haber recuperado
# la mayor parte de la espera. Lo que la espera le cuesta, como mucho, es lo
# que el jugador camina mientras el gato esta parado: VELOCIDAD * StartDelayMax.
# Se exige haber recuperado mas de la mitad de eso.
cuesta = VELOCIDAD * START_MAX
techo = cuesta * 0.5
print("   la espera le cuesta hasta %.2f u; se le exige volver a menos de %.2f"
      % (cuesta, techo))

for fin in (5.8, 11.8, 17.8):
    rez = [rezago for t, rezago, _ in g.historia if abs(t - fin) < 0.05][0]
    print("   a los %.1fs de caminata seguida: rezago %.2f u (techo %.2f)"
          % (fin, rez, techo))
    chequear(rez <= techo,
             "a los %.1fs sigue rezagado %.2f u, mas del techo %.2f: no "
             "recupero ni la mitad de lo que le costo la espera"
             % (fin, rez, techo))

# Y quieto, termina pegado a su lugar. "Pegado" no es cero: el lugar se sigue
# mudando aunque el jugador no camine, y el gato va detras de esa mudanza. Lo
# que se exige es que ese resto sea mucho menor que el rezago de caminar: un
# cuarto, que a 45 px por unidad son unos 2 px contra 19.
caminando = [rezago for t, rezago, _ in g.historia if abs(t - 5.8) < 0.05][0]
quieto = [rezago for t, rezago, _ in g.historia if abs(t - 8.9) < 0.05][0]
print("   parado hace 2.9s: rezago %.3f u (caminando era %.3f)"
      % (quieto, caminando))
chequear(quieto <= caminando * 0.25,
         "con el jugador quieto hace rato sigue a %.3f u de su lugar, y "
         "caminando estaba a %.3f: no se asento" % (quieto, caminando))


# ====================================================================
# 4. Sin saltos bruscos
# ====================================================================
print("")
print("-" * 74)
print("4. Sin saltos bruscos")

# El limite es el tope de vuelo por cuadro, mas un pelo de margen de redondeo.
# Cualquier cosa por encima de eso ya no es volar, es aparecer en otro lado.
limite = TOPE * DT * 1.001
paso = max(g.pasos)

# Y el tope tiene que estar DONDE SIRVE: por encima de la caminata, o nunca lo
# alcanzaria, y no tan por encima que el vuelo deje de leerse.
print("   caminata del jugador %.1f u/s, tope de vuelo %.1f u/s"
      % (VELOCIDAD, TOPE))
chequear(TOPE >= VELOCIDAD * 1.4,
         "el tope de vuelo (%.1f) esta demasiado cerca de la caminata (%.1f): "
         "no podria recuperar el rezago de la espera" % (TOPE, VELOCIDAD))
chequear(TOPE <= VELOCIDAD * 2.2,
         "el tope de vuelo (%.1f) es %.1f veces la caminata: a esa velocidad "
         "el vuelo ya no se lee" % (TOPE, TOPE / VELOCIDAD))

print("   paso maximo en un cuadro: %.4f u (limite %.4f)" % (paso, limite))
chequear(paso <= limite,
         "hay un cuadro que lo movio %.3f u, mas del doble de lo que camina "
         "el jugador: eso es un salto" % paso)

b = correr(teleporta=True)
print("   control B (asignando la posicion): %.4f u -> tiene que fallar"
      % max(b.pasos))
chequear(max(b.pasos) > limite,
         "CONTROL B NO FALLO: asignar la posicion tendria que producir un "
         "salto y no lo produjo")

# Y el BLANCO tampoco puede moverse mas rapido de lo que el gato vuela: un
# lugar que se muda mas rapido que el tope es un lugar inalcanzable, y el gato
# se pasa la mudanza pegado al tope en vez de volando.
blanco = max(g.pasos_del_blanco)
print("   paso maximo del blanco:   %.4f u (limite %.4f)" % (blanco, limite))
chequear(blanco <= limite,
         "con el gato ya volando detras, el blanco se movio %.3f u en un "
         "cuadro, mas de lo que el gato puede volar: eso es un tiron" % blanco)

# Y eso tambien se puede comprobar en los numeros, sin simular: de un costado
# al otro hay `2 * |followOffset.x|` unidades, el planeo se las come a
# `2*|x| * SpotGlideSpeed` como mucho, y encima camina el jugador.
mudanza = 2.0 * abs(OFF[0]) * GLIDE
print("   mudanza mas rapida %.2f + caminata %.1f = %.2f u/s  (tope %.1f)"
      % (mudanza, VELOCIDAD, mudanza + VELOCIDAD, TOPE))
chequear(mudanza + VELOCIDAD <= TOPE,
         "el lugar se muda a %.2f u/s y con el jugador encima son %.2f, mas "
         "que el tope de vuelo %.1f" % (mudanza, mudanza + VELOCIDAD, TOPE))

# CONTROL E: sin el planeo, el blanco se teletransporta de un costado al otro.
# (El paso del GATO ya no lo delata, justamente porque el tope lo frena; lo
# que delata al cambio de golpe es el blanco.)
e = correr(sin_planeo=True)
print("   control E (sin planeo): el blanco salta %.4f u -> tiene que fallar"
      % max(e.pasos_del_blanco))
chequear(max(e.pasos_del_blanco) > limite,
         "CONTROL E NO FALLO: cambiar de lugar sin planeo tendria que "
         "teletransportar el blanco")

# Y los cambios de lugar tampoco saltan: el paso mas grande justo despues de
# cambiarse tiene que seguir bajo el mismo limite.
for t, _ in g.cambios_de_lugar:
    i = int(t / DT)
    tramo = g.pasos[i:i + 30]
    if tramo:
        chequear(max(tramo) <= limite,
                 "el cambio de lugar a los %.1fs lo movio %.3f u de golpe"
                 % (t, max(tramo)))

print("   los cambios de lugar tampoco saltan   OK")


# ====================================================================
# 5. Ronda varios lugares y aguanta en cada uno
# ====================================================================
print("")
print("-" * 74)
print("5. Los lugares")

usados = set(i for _, i in g.cambios_de_lugar)
print("   en %.0fs uso %d lugares distintos de %d"
      % (DURACION, len(usados), len(SPOTS)))

chequear(len(usados) >= 4,
         "en %.0f segundos solo uso %d lugares" % (DURACION, len(usados)))

repetido = any(g.cambios_de_lugar[i][1] == g.cambios_de_lugar[i - 1][1]
               for i in range(1, len(g.cambios_de_lugar)))
chequear(not repetido,
         "se cambio al mismo lugar que ya tenia: el truco de 'elegir entre "
         "los otros' no esta funcionando")

intervalos = [g.cambios_de_lugar[i][0] - g.cambios_de_lugar[i - 1][0]
              for i in range(1, len(g.cambios_de_lugar))]
if intervalos:
    print("   aguanta entre %.2f y %.2f s (pedido: %.1f-%.1f)"
          % (min(intervalos), max(intervalos), HOLD_MIN, HOLD_MAX))
    chequear(min(intervalos) >= HOLD_MIN - 0.02,
             "cambio de lugar a los %.2f s, menos que el intervalo minimo"
             % min(intervalos))
    chequear(max(intervalos) <= HOLD_MAX + 0.02,
             "se quedo %.2f s en un lugar, mas que el intervalo maximo"
             % max(intervalos))

c = correr(un_solo_lugar=True)
print("   control C (un solo lugar): %d cambios -> tiene que fallar"
      % len(c.cambios_de_lugar))
chequear(len(set(i for _, i in c.cambios_de_lugar)) < 4,
         "CONTROL C NO FALLO: con un solo lugar no tendria que haber variedad")


# ====================================================================
# 6. Ninguno queda mas lejos que el puesto de antes
# ====================================================================
print("")
print("-" * 74)
print("6. Que tan cerca quedan")

antes = math.hypot(OFF[0], OFF[1])
g0 = Gato((0.0, 0.0))

for i in range(len(SPOTS)):
    o = g0.spot_offset(i)
    d = math.hypot(o[0], o[1])
    print("   lugar %d: (%+.2f, %+.2f)  a %.2f u   (el de antes: %.2f)"
          % (i, o[0], o[1], d, antes))
    chequear(d <= antes + 0.01,
             "el lugar %d queda a %.2f u y el puesto fijo de antes estaba a "
             "%.2f: se va mas lejos de lo que ya estaba" % (i, d, antes))

# Y tiene que haber de los dos lados y de los dos altos.
xs = [g0.spot_offset(i)[0] for i in range(len(SPOTS))]
ys = [g0.spot_offset(i)[1] for i in range(len(SPOTS))]
chequear(min(xs) < 0 < max(xs),
         "todos los lugares quedan del mismo lado: se pidieron izquierda Y "
         "derecha")
chequear(len(set(round(y, 3) for y in ys)) >= 2,
         "todos los lugares quedan a la misma altura: no hay diagonales")


# ====================================================================
# 7. El aleteo, la flotacion y la sombra
# ====================================================================
print("")
print("-" * 74)
print("7. Lo que no se tenia que romper")

chequear('CatElectricWings.Attach' in GATO, "se perdio el aleteo")
chequear('UpdateShadow();' in GATO and 'BuildShadow' in GATO,
         "se perdio la sombra")
chequear('hoverPhase += dt * hoverSpeed' in GATO, "se perdio la flotacion")

mov = re.search(r'private void UpdateMovement\(\)\s*\{(.*?)\n    \}', GATO, re.S)
chequear(mov is not None, "`UpdateMovement` no existe")
if mov:
    chequear('Mathf.Sin(hoverPhase' in mov.group(1),
             "el balanceo ya no se suma en `UpdateMovement`")
    chequear('Vector2.Lerp(transform.position' in mov.group(1),
             "la posicion ya no se interpola desde donde esta: ahi vuelven "
             "los saltos")

print("   aleteo, flotacion y sombra   OK")


# ====================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - el gato tarda en arrancar, alcanza al jugador, ronda sus")
print("lugares y no da un solo salto")
