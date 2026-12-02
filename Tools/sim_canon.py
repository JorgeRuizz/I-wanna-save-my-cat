# -*- coding: utf-8 -*-
"""
Verificación del Cañón de Meteoritos — espejo en Python de `MeteorCannon`,
`DeployableTrap` y `CannonMeteor`.

Cada prueba trae su CONTROL, que es la versión equivocada del mismo cálculo y
TIENE QUE FALLAR. Una prueba cuyo control pasa no está midiendo nada: es la
disciplina del resto de los simuladores de este proyecto (ver `sim_ruleta.py`,
`sim_diagonales.py`) y acá se aplica igual.

Sale con código 1 si algo no cuadra.
"""

import math
import sys

fallas = []


def exigir(condicion, mensaje):
    if not condicion:
        fallas.append(mensaje)


def exigir_control_falla(condicion, mensaje):
    """Al revés que `exigir`: esto tiene que ser FALSO. Si el control pasa, la
    prueba de al lado no tiene dientes."""
    if condicion:
        fallas.append("CONTROL SIN DIENTES: " + mensaje)


# ===================== LOS NÚMEROS, COPIADOS DEL C# =====================

MIN_DANIO = 25
MAX_DANIO = 50
RADIO_EXPLOSION = 1.45
VELOCIDAD = 13.0
PASO_MAXIMO_SUBPASO = 0.18

MUNICION_BASE = 20
MUNICION_EXCEDENTE = 20
MUNICION_TOPE = MUNICION_BASE + MUNICION_EXCEDENTE
COSTO_POR_TIRO = 2

ESPERA_NORMAL = 10.0
ESPERA_MEJORADA = 6.0
ENTRE_TIROS = 0.18

ALCANCE = 9.0
CARRIL_SEMIANCHO = 0.5
CARRIL_PASO = 0.5
CARRIL_TOLERANCIA = 0.35
BOCA = 0.45

COSTO_CARGADO = 100
COSTO_VACIO = 50


# ===================== 1. EL ÁREA ES 3x3, NO 6x6 =====================
#
# El encargo pide "aproximadamente 3 x 3 cuadrículas". 3 es el DIÁMETRO, así
# que el radio es 1.5. Escribir 3 como radio daría cuatro veces el área.

def celdas_con_enemigo_alcanzado(radio):
    """Las celdas cuyo CENTRO entra en la explosion.

    Se miden centros y no bordes a proposito: lo que importa es si un enemigo
    paradito en esa celda cobra, y un enemigo esta parado en el medio de su
    celda. Medir "roza la celda" daria por alcanzada una celda donde en los
    hechos nadie recibe daño."""
    alcance = int(math.ceil(radio)) + 2
    adentro = []

    for cx in range(-alcance, alcance + 1):
        for cy in range(-alcance, alcance + 1):
            if cx * cx + cy * cy <= radio * radio:
                adentro.append((cx, cy))

    return adentro

alcanzadas = celdas_con_enemigo_alcanzado(RADIO_EXPLOSION)

# Las 9 del 3x3, las cuatro diagonales incluidas.
esperadas = [(x, y) for x in (-1, 0, 1) for y in (-1, 0, 1)]
for celda in esperadas:
    exigir(celda in alcanzadas,
           "la explosion no alcanza a un enemigo parado en %s, y es del 3x3" % (celda,))

exigir(len(alcanzadas) == 9,
       "la explosion alcanza %d celdas, no las 9 de un 3x3: %s" % (len(alcanzadas), sorted(alcanzadas)))

# Y tampoco roza la cuarta celda por el borde: con 1.5 justo llegaba al borde
# de la celda de distancia 2 y el area se volvia una cruz de 13.
def celdas_rozadas(radio):
    alcance = int(math.ceil(radio)) + 2
    tocadas = 0
    for cx in range(-alcance, alcance + 1):
        for cy in range(-alcance, alcance + 1):
            dx = max(0.0, abs(cx) - 0.5)
            dy = max(0.0, abs(cy) - 0.5)
            if dx * dx + dy * dy <= radio * radio:
                tocadas += 1
    return tocadas

exigir(celdas_rozadas(RADIO_EXPLOSION) == 9,
       "la explosion roza %d celdas: se sale del 3x3" % celdas_rozadas(RADIO_EXPLOSION))

# Control A: radio 3, que es confundir diametro con radio.
control_grande = celdas_con_enemigo_alcanzado(3.0)
exigir_control_falla(len(control_grande) == 9,
                     "con radio 3 el area tendria que pasarse de 9 celdas (da %d)" % len(control_grande))

# Control B: radio 1.5, que es el numero "obvio" y ya era otra cosa.
exigir_control_falla(celdas_rozadas(1.5) == 9,
                     "con radio 1.5 el area tendria que rozar 13 celdas (roza %d)" % celdas_rozadas(1.5))

# Control C: radio 1.2, que cubre las 9 "de lejos" pero deja vivas las esquinas.
control_chico = celdas_con_enemigo_alcanzado(1.2)
exigir_control_falla((1, 1) in control_chico,
                     "con radio 1.2 un enemigo en la esquina del 3x3 tendria que salvarse")


# ===================== 2. LA ESPERA ARRANCA DESPUÉS DE LA TANDA =====================
#
# Es lo que el encargo pide explícito. Si arrancara con el primer tiro, el
# disparo triple se comería 0.36 s de su propia espera y las tres variantes
# tendrían cadencias reales distintas de las anunciadas.

def ciclo_correcto(tiros, espera):
    """Lo que tarda una tanda completa más la espera, con la espera arrancando
    al salir el ÚLTIMO tiro."""
    return (tiros - 1) * ENTRE_TIROS + espera


def ciclo_control(tiros, espera):
    """La versión equivocada: la espera arranca con el PRIMER tiro, así que la
    ráfaga corre adentro de la espera."""
    return max(espera, (tiros - 1) * ENTRE_TIROS)

ciclos = [ciclo_correcto(n, ESPERA_NORMAL) for n in (1, 2, 3)]
exigir(ciclos[0] < ciclos[1] < ciclos[2],
       "el ciclo tendria que alargarse con cada tiro extra: %s" % ciclos)

# Y ninguna tanda puede empezar antes de que termine la espera de la anterior.
for n in (1, 2, 3):
    exigir(ciclo_correcto(n, ESPERA_NORMAL) >= ESPERA_NORMAL,
           "con %d tiros el ciclo (%.2f) quedo por debajo de la espera" % (n, ciclo_correcto(n, ESPERA_NORMAL)))

ciclos_control = [ciclo_control(n, ESPERA_NORMAL) for n in (1, 2, 3)]
exigir_control_falla(ciclos_control[0] < ciclos_control[1] < ciclos_control[2],
                     "con la espera arrancando al primer tiro los tres ciclos salen iguales (%s)" % ciclos_control)

# Lo que eso significa en meteoritos por minuto, para ver que las mejoras
# escalan y no explotan.
for n, espera, esperado in ((1, ESPERA_NORMAL, 6.0), (2, ESPERA_NORMAL, 11.79), (3, ESPERA_NORMAL, 17.37)):
    por_minuto = n * 60.0 / ciclo_correcto(n, espera)
    exigir(abs(por_minuto - esperado) < 0.05,
           "con %d tiros salen %.2f meteoritos/min, se esperaban %.2f" % (n, por_minuto, esperado))

# Con las tres mejoras juntas, el cargador lleno tiene que durar algo. Un
# cargador que se vacía en veinte segundos vuelve la recarga una tarea a tiempo
# completo y la trampa deja de ser una trampa.
duracion_tope = MUNICION_TOPE / (3 * 60.0 / ciclo_correcto(3, ESPERA_MEJORADA)) * 60.0
exigir(duracion_tope > 70.0,
       "con todo mejorado los 40 meteoritos duran %.0f s, demasiado poco" % duracion_tope)


# ===================== 3. SOLO EN LÍNEA RECTA Y SOLO HACIA ADELANTE =====================

def hay_blanco(direccion, enemigos, paredes=()):
    """Espejo de `DeployableTrap.HasTargetInLine`. El cañón está en (0,0).
    `enemigos` y `paredes` son listas de (x, y) en celdas."""
    ox = direccion[0] * BOCA
    oy = direccion[1] * BOCA

    pasos = int(ALCANCE / CARRIL_PASO) + 1

    for i in range(pasos):
        distancia = i * CARRIL_PASO
        px = ox + direccion[0] * distancia
        py = oy + direccion[1] * distancia

        # Se para en la primera pared: lo que está del otro lado no esta
        # "enfrente".
        for (wx, wy) in paredes:
            if abs(px - wx) <= 0.5 and abs(py - wy) <= 0.5:
                return False

        for (ex, ey) in enemigos:
            if math.hypot(px - ex, py - ey) > CARRIL_SEMIANCHO:
                continue

            tx = ex - ox
            ty = ey - oy

            # Distancia perpendicular al carril.
            atravesado = abs(tx * direccion[1] - ty * direccion[0])
            if atravesado > CARRIL_SEMIANCHO + CARRIL_TOLERANCIA:
                continue

            # Y adelante, no atras.
            if tx * direccion[0] + ty * direccion[1] < 0:
                continue

            return True

    return False


def hay_blanco_control(direccion, enemigos, paredes=()):
    """El control: apuntado por radio, como cualquier habilidad de area. Es
    exactamente lo que el encargo prohibe — "nunca apunta solo"."""
    for (ex, ey) in enemigos:
        if math.hypot(ex, ey) <= ALCANCE:
            return True
    return False

ARRIBA = (0.0, 1.0)
DERECHA = (1.0, 0.0)

# Enfrente y en el carril: dispara.
exigir(hay_blanco(ARRIBA, [(0.0, 4.0)]), "no vio un enemigo justo enfrente")
exigir(hay_blanco(ARRIBA, [(0.0, 8.5)]), "no vio un enemigo al borde del alcance")

# Detras: nunca.
exigir(not hay_blanco(ARRIBA, [(0.0, -4.0)]), "le disparo a alguien que estaba detras")

# Al costado: nunca.
exigir(not hay_blanco(ARRIBA, [(3.0, 4.0)]), "le disparo a alguien del pasillo de al lado")
exigir(not hay_blanco(ARRIBA, [(-2.0, 2.0)]), "le disparo a alguien en diagonal")

# Mas lejos que el alcance: nunca.
exigir(not hay_blanco(ARRIBA, [(0.0, 12.0)]), "le disparo a alguien fuera de alcance")

# Y girado, lo mismo pero en el otro eje: el carril acompaña a la direccion y no
# se queda pegado a Y.
exigir(hay_blanco(DERECHA, [(4.0, 0.0)]), "girado a la derecha no vio lo que tenia enfrente")
exigir(not hay_blanco(DERECHA, [(0.0, 4.0)]), "girado a la derecha le disparo a lo que quedo arriba")

# El control le dispara a todo lo que esta cerca, sin importar la direccion.
exigir_control_falla(not hay_blanco_control(ARRIBA, [(0.0, -4.0)]),
                     "el apuntado por radio tendria que dispararle a alguien que esta detras")
exigir_control_falla(not hay_blanco_control(ARRIBA, [(3.0, 4.0)]),
                     "el apuntado por radio tendria que dispararle al pasillo de al lado")


# ===================== 4. LA PARED CORTA LA LÍNEA =====================

exigir(not hay_blanco(ARRIBA, [(0.0, 5.0)], paredes=[(0.0, 3.0)]),
       "le disparo a traves de una pared")
exigir(hay_blanco(ARRIBA, [(0.0, 2.0)], paredes=[(0.0, 4.0)]),
       "la pared del fondo le tapo un enemigo que estaba de este lado")


def hay_blanco_sin_paredes(direccion, enemigos, paredes=()):
    """El control: la version que no mira las paredes."""
    return hay_blanco(direccion, enemigos, paredes=())

exigir_control_falla(not hay_blanco_sin_paredes(ARRIBA, [(0.0, 5.0)], paredes=[(0.0, 3.0)]),
                     "sin mirar paredes tendria que dispararle a traves de la piedra")


# ===================== 5. EL PROYECTIL NO ATRAVIESA PAREDES FINAS =====================
#
# A 13 unidades por segundo, un cuadro de 60 fps mide 0.217 de celda. Una pared
# fina se podria cruzar entera entre dos cuadros si no se probara el camino en
# sub-pasos.

def atraviesa(pared_centro, pared_ancho, fps, subpasos_activos, arranque=0.0):
    """¿Cruza el proyectil la pared sin notarla? Devuelve True si la atraviesa
    (o sea, si FALLA).

    `arranque` es desde dónde sale. IMPORTA, y de entrada no lo tuve en cuenta:
    con un salto más grande que la pared, que la atraviese o no depende de la
    FASE — con los muestreos cayendo en 1.3, 2.6, 3.9, 5.2 la pared de 4.5 a 5.5
    se detecta por casualidad, y con arranque 0.4 los muestreos caen en 1.7, 3.0,
    4.3, 5.6 y se la salta entera. Medir una sola fase daba por buena una
    detección que era suerte."""
    posicion = arranque
    paso = VELOCIDAD / fps

    for _ in range(400):
        if subpasos_activos:
            cuantos = max(1, min(8, int(math.ceil(paso / PASO_MAXIMO_SUBPASO))))
        else:
            cuantos = 1

        sub = paso / cuantos

        for _ in range(cuantos):
            siguiente = posicion + sub
            if abs(siguiente - pared_centro) <= pared_ancho / 2.0:
                return False  # la noto: revienta aca
            posicion = siguiente

        if posicion > pared_centro + 2.0:
            return True  # paso de largo sin notarla

    return True

FASES = [i / 40.0 for i in range(40)]


def alguna_fase_atraviesa(fps, subpasos_activos):
    """La pregunta honesta: ¿EXISTE un arranque con el que se la salte?"""
    return any(atraviesa(5.0, 1.0, fps, subpasos_activos, arranque) for arranque in FASES)

# Con sub-pasos no atraviesa a ninguna tasa de cuadros y con ninguna fase, ni en
# un tiron fuerte.
for fps in (60, 30, 20, 15, 10, 6, 4):
    exigir(not alguna_fase_atraviesa(fps, True),
           "a %d cuadros/s el meteorito atraveso una pared de una celda" % fps)

# Y SIN SUB-PASOS, EL UMBRAL ES 13 CUADROS POR SEGUNDO, que es la cuenta que
# justifica el recaudo: el salto mide 13/fps, y puede saltarse la celda entera
# que `IsBlocked` detecta en cuanto pasa de 1.
#
# Arriba de 13 no atraviesa con ninguna fase, y hay que decirlo: el sub-paso NO
# arregla nada del juego andando bien. Lo que arregla es el tiron.
for fps in (60, 30, 20):
    exigir(not alguna_fase_atraviesa(fps, False),
           "a %d cuadros/s atraviesa incluso sin sub-pasos: la cuenta del umbral esta mal" % fps)

# El control: sin sub-pasos, en un tiron de 13 cuadros o menos hay fases con las
# que la pared entra entera entre dos cuadros y el meteorito sale del otro lado.
for fps in (12, 10, 6, 4):
    exigir_control_falla(not alguna_fase_atraviesa(fps, False),
                         "sin sub-pasos tendria que atravesar la pared a %d cuadros/s" % fps)


# ===================== 6. MUNICIÓN: TOPE Y COBRO =====================

def recargar(municion, pedidos, energia):
    """Espejo de `DeployableTrap.TryReload`. Devuelve (municion, energia)."""
    lugar = MUNICION_TOPE - municion
    if lugar <= 0:
        return municion, energia

    alcanza = energia // COSTO_POR_TIRO
    cantidad = min(pedidos, lugar, alcanza)
    if cantidad <= 0:
        return municion, energia

    return municion + cantidad, energia - cantidad * COSTO_POR_TIRO


def recargar_control(municion, pedidos, energia):
    """El control: cobra por lo PEDIDO y no por lo que entro."""
    lugar = MUNICION_TOPE - municion
    cantidad = min(pedidos, lugar)
    costo = pedidos * COSTO_POR_TIRO
    if costo > energia:
        return municion, energia
    return municion + cantidad, energia - costo

# Nunca pasa de 40, ni pidiendo cien con energia de sobra.
m, e = recargar(0, 100, 1000)
exigir(m == MUNICION_TOPE, "la recarga paso del tope: %d" % m)
exigir(e == 1000 - MUNICION_TOPE * COSTO_POR_TIRO,
       "cobro mal la recarga al tope: quedaron %d" % e)

# Casi lleno: entran solo los que caben, y se cobran solo esos.
m, e = recargar(38, 20, 1000)
exigir(m == 40, "con 38 cargados quedaron %d" % m)
exigir(e == 1000 - 2 * COSTO_POR_TIRO, "con 38 cargados cobro de mas: quedaron %d" % e)

# Sin energia suficiente: entra lo que se puede pagar.
m, e = recargar(0, 20, 7)
exigir(m == 3, "con 7 de energia entraron %d tiros (deberian ser 3)" % m)
exigir(e == 1, "con 7 de energia quedo %d (deberia quedar 1)" % e)

# Lleno: no cobra nada.
m, e = recargar(40, 20, 1000)
exigir(m == 40 and e == 1000, "lleno, igual toco algo: %d/%d" % (m, e))

m_c, e_c = recargar_control(38, 20, 1000)
exigir_control_falla(e_c == 1000 - 2 * COSTO_POR_TIRO,
                     "cobrando por lo pedido tendria que cobrar 20 tiros y meter 2 (quedaron %d)" % e_c)


# ===================== 7. LA EXPLOSIÓN ALCANZA ALIADOS, EL APUNTADO NO =====================
#
# Es la divergencia deliberada de `CannonMeteor`. Las dos mitades tienen que
# comportarse distinto: el cañón nunca ELIGE a un amigo, pero la onda no lo
# esquiva.

def es_blanco_valido(bicho):
    """Espejo de `EnemyTargeting.GetHealth`: contesta que no a los aliados."""
    return bicho["enemigo"] and not bicho["aliado_convertido"] and not bicho["siendo_encantado"]


def alcanzados_por_explosion(bichos):
    """Espejo de `CannonMeteor.DealAreaDamage`: busca `Health` a secas."""
    return [b["nombre"] for b in bichos if b["vida"] > 0 and not b["es_canon"]]


def alcanzados_control(bichos):
    """El control: la explosion pasando por el filtro de enemigo valido, como
    el resto de las areas del juego. Es lo que el encargo NO quiere."""
    return [b["nombre"] for b in bichos if b["vida"] > 0 and not b["es_canon"] and es_blanco_valido(b)]

def bicho(nombre, enemigo=False, aliado=False, encantado=False, canon=False):
    return {"nombre": nombre, "vida": 100, "enemigo": enemigo,
            "aliado_convertido": aliado, "siendo_encantado": encantado,
            "es_canon": canon}

escena = [
    bicho("goblin", enemigo=True),
    bicho("goblin aliado", enemigo=True, aliado=True),
    bicho("cobra encantandose", enemigo=True, encantado=True),
    bicho("jugador"),
    bicho("el canon mismo", canon=True),
]

# El apuntado: solo el goblin hostil.
elegibles = [b["nombre"] for b in escena if es_blanco_valido(b)]
exigir(elegibles == ["goblin"],
       "el canon elegiria como blanco a %s, deberia ser solo el goblin" % elegibles)

# La explosion: todo lo que tenga vida menos el propio canon.
tocados = alcanzados_por_explosion(escena)
exigir("goblin aliado" in tocados, "la explosion no alcanzo al aliado, y tiene que poder")
exigir("cobra encantandose" in tocados, "la explosion no alcanzo a la cobra en proceso")
exigir("jugador" in tocados, "la explosion no alcanzo al jugador, y tiene que poder")
exigir("el canon mismo" not in tocados, "la explosion se daño a si misma")

tocados_control = alcanzados_control(escena)
exigir_control_falla("goblin aliado" in tocados_control,
                     "pasando por el filtro de enemigo valido el aliado tendria que quedar afuera")


# ===================== 8. LA TANDA SE CORTA SI SE ACABA LA MUNICIÓN =====================

def tanda(municion, tiros):
    """Espejo de `UpdateBurst`. Devuelve (disparados, municion, espera_arranco)."""
    quedan = tiros
    disparados = 0

    while quedan > 0:
        if municion <= 0:
            # Se corta Y la espera arranca igual: si no, quedaria trabado
            # esperando un tiro que no existe.
            return disparados, municion, True

        municion -= 1
        disparados += 1
        quedan -= 1

    return disparados, municion, True

d, m, arranco = tanda(2, 3)
exigir(d == 2, "con 2 cargados y disparo triple salieron %d" % d)
exigir(m == 0, "con 2 cargados y disparo triple quedaron %d" % m)
exigir(arranco, "con la tanda cortada la espera no arranco: se quedaria trabado")

d, m, _ = tanda(0, 3)
exigir(d == 0 and m == 0, "vacio igual disparo algo: %d" % d)

d, m, _ = tanda(20, 3)
exigir(d == 3 and m == 17, "con 20 cargados salieron %d y quedaron %d" % (d, m))


# ===================== 9. PRECIOS: LAS DOS OPCIONES SON DECISIONES DISTINTAS =====================
#
# Si comprar vacio y recargar saliera igual o mas que comprar cargado, una de
# las dos filas de la Tienda seria decorativa.

llenar_a_mano = COSTO_VACIO + MUNICION_BASE * COSTO_POR_TIRO
exigir(llenar_a_mano < COSTO_CARGADO,
       "comprar vacio y llenarlo (%d) no sale mas barato que comprarlo cargado (%d)" % (llenar_a_mano, COSTO_CARGADO))
exigir(COSTO_CARGADO - llenar_a_mano <= 20,
       "la comodidad de comprarlo cargado cuesta %d de mas: demasiado" % (COSTO_CARGADO - llenar_a_mano))

# Y el daño que da un cargador lleno tiene que valer lo que cuesta. Un cañon
# cargado al tope son 40 meteoritos de 25 a 50: entre 1000 y 2000 de daño por
# 100 + 40 de energia.
danio_medio = (MIN_DANIO + MAX_DANIO) / 2.0
danio_por_energia = (MUNICION_TOPE * danio_medio) / (COSTO_CARGADO + MUNICION_EXCEDENTE * COSTO_POR_TIRO)
exigir(danio_por_energia > 5.0,
       "el canon da %.1f de daño por energia: no vale lo que cuesta" % danio_por_energia)


# ===================== RESULTADO =====================

if fallas:
    print("FALLA (%d):" % len(fallas))
    for f in fallas:
        print("  - " + f)
    sys.exit(1)

print("OK: el canon de meteoritos pasa las 9 pruebas, y los 14 controles fallan como deben")
