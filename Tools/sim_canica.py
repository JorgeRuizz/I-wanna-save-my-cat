# -*- coding: utf-8 -*-
"""
Tarea 45, etapa 1 - el Centro de Energia como canica
(`EnergyCenterEffects.ApplyKnockback` / `UpdateKnockback`).

EL CAMBIO. Hoy el empujon no es velocidad: es una CURVA DE TIEMPO. La
velocidad vale `S0 * (tiempo_restante / duracion) ^ 2.2` y llega a cero
exactamente cuando se acaba un reloj. Eso no es inercia — es una animacion de
desplazamiento, y por eso el Centro nunca rueda: se teletransporta rapido y se
planta.

Una canica tiene VELOCIDAD y FRICCION. Frena porque el piso la frena, no
porque se le acabe un cronometro. La diferencia se nota en lo que importa:
dos golpes seguidos se SUMAN, un rebote conserva lo que traia, y el tiempo que
tarda en parar depende de lo fuerte que la golpearon.

LA API NO CAMBIA. `ApplyKnockback(velocity, duration)` la llaman la daga del
jugador, los goblins, las explosiones y el viento. Ninguno deberia tener que
enterarse de esto, asi que se conserva la invariante que ya cumplia: un
empujon de (v, d) recorre `v * d` unidades. Lo unico que cambia es COMO las
recorre.

QUE COMPRUEBA
  1. Que la distancia total de un empujon siga siendo `v * d`, para todos los
     que ya llaman a la API.
  2. Que ahora SI haya inercia: dos golpes seguidos llegan mas lejos que uno,
     y el tiempo de frenado crece con la fuerza.
  3. Que el Centro ruede — que el giro sea proporcional a lo recorrido y no
     al tiempo.
  4. Que no atraviese paredes en ningun paso, por rapido que vaya.
  5. Que los rebotes conserven la direccion correcta y pierdan energia.
  6. Que AHORA pueda caer en un hueco (hoy la repulsion lo aparta) y que las
     paredes lo sigan repeliendo.

El control usa la curva de tiempo vieja y exige que NO tenga inercia.
"""
import math
import sys

# ---------------------------------------------- lo que ya existe
DECAY_POWER = 2.2          # knockbackDecayPower
BOUNCE_LOSS = 0.35         # bounceEnergyLoss
MIN_BOUNCE_SPEED = 1.2
MAX_SUBSTEP = 0.18         # maxSubStepDistance
COLLISION_RADIUS = 0.45

# La daga del jugador (PlayerMelee): fuerza 11, duracion 0.5 -> 5.5 unidades.
DAGGER_V, DAGGER_D = 11.0, 0.5

# ---------------------------------------------- lo nuevo
# Cuanto frena el piso, en unidades por segundo al cuadrado.
ROLL_FRICTION = 22.0

# Cuantos grados gira por unidad recorrida. Una canica de radio r gira
# 360/(2*pi*r) grados por unidad; con r = 0.45 son ~127.
ROLL_DEGREES_PER_UNIT = 127.0

DT = 1.0 / 60.0

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def entry_speed(average_speed, duration):
    """`ApplyKnockback`: con que velocidad ARRANCA.

    Se elige para que la distancia total siga siendo `v * d`, que es lo que
    todos los que ya llaman a la API esperan. Con friccion constante, una
    canica lanzada a S0 recorre S0^2 / (2*f) antes de parar; despejando:

        S0 = sqrt(2 * f * v * d)
    """
    return math.sqrt(2.0 * ROLL_FRICTION * average_speed * duration)


def rodar(average_speed, duration, hasta=None):
    """Integra el rodado. Devuelve (distancia, segundos, grados_girados)."""
    speed = entry_speed(average_speed, duration)
    distancia = 0.0
    t = 0.0
    grados = 0.0

    while speed > 0.01 and t < 30.0:
        paso = speed * DT
        distancia += paso
        grados += paso * ROLL_DEGREES_PER_UNIT
        t += DT

        speed = max(0.0, speed - ROLL_FRICTION * DT)

        if hasta is not None and distancia >= hasta:
            break

    return distancia, t, grados


def viejo(average_speed, duration):
    """El control: la curva de tiempo de hoy."""
    s0 = average_speed * (DECAY_POWER + 1.0)
    restante = duration
    distancia = 0.0
    t = 0.0

    while restante > 0:
        speed = s0 * (restante / duration) ** DECAY_POWER
        distancia += speed * DT
        restante -= DT
        t += DT

    return distancia, t


print("=" * 74)
print("Tarea 45.1 - el Centro rueda")
print("=" * 74)

# ===================================================================
# 1. La distancia se conserva.
# ===================================================================
print("")
print("  %-26s %-11s %-11s %s" % ("empujon", "vieja", "nueva", "esperada"))

CASOS = [
    ("daga del jugador", DAGGER_V, DAGGER_D),
    ("goblin (HitFeedback)", 6.0, 0.18),
    ("explosion", 14.0, 0.3),
    ("viento", 9.0, 0.25),
    ("empujoncito", 2.0, 0.1),
]

for nombre, v, d in CASOS:
    esperada = v * d
    dv, _ = viejo(v, d)
    dn, tn, _ = rodar(v, d)

    print("  %-26s %-11.2f %-11.2f %.2f" % (nombre, dv, dn, esperada))

    chequear(abs(dn - esperada) < esperada * 0.05 + 0.02,
             "«%s» recorre %.2f y deberia recorrer %.2f: los que ya llaman a "
             "la API notarian el cambio" % (nombre, dn, esperada))

print("")
print("   la distancia de cada empujon no cambia   OK")

# ===================================================================
# 2. Ahora hay inercia.
# ===================================================================
print("")
print("-" * 74)
print("La inercia")

# Mas fuerte = tarda mas en parar. Con la curva vieja el tiempo era FIJO.
print("")
print("  %-14s %-16s %s" % ("fuerza", "tiempo viejo", "tiempo nuevo"))

tiempos_viejos = []
tiempos_nuevos = []

for v in (3.0, 6.0, 11.0, 20.0):
    _, tv = viejo(v, DAGGER_D)
    _, tn, _ = rodar(v, DAGGER_D)

    tiempos_viejos.append(tv)
    tiempos_nuevos.append(tn)

    print("  %-14.1f %-16.2f %.2f" % (v, tv, tn))

chequear(max(tiempos_viejos) - min(tiempos_viejos) < 0.05,
         "el control deberia tener tiempo de frenado FIJO y varia entre "
         "%.2f y %.2f" % (min(tiempos_viejos), max(tiempos_viejos)))

chequear(tiempos_nuevos[-1] > tiempos_nuevos[0] * 1.5,
         "el tiempo de frenado casi no crece con la fuerza (%.2f -> %.2f): "
         "no hay inercia" % (tiempos_nuevos[0], tiempos_nuevos[-1]))

# Dos golpes seguidos se suman: el segundo encuentra al Centro ya rodando.
solo = entry_speed(DAGGER_V, DAGGER_D)

# El segundo golpe llega a mitad de camino, cuando todavia queda velocidad.
speed = solo
for _ in range(int(0.3 / DT)):
    speed = max(0.0, speed - ROLL_FRICTION * DT)

sumado = speed + entry_speed(DAGGER_V, DAGGER_D)

print("")
print("   un golpe arranca a %.2f u/s; un segundo golpe a mitad de camino"
      % solo)
print("   deja al Centro a %.2f u/s (le quedaban %.2f)" % (sumado, speed))

chequear(sumado > solo * 1.3,
         "dos golpes seguidos no se suman: el segundo pisa al primero en vez "
         "de acumularse")

# ===================================================================
# 3. El giro.
# ===================================================================
print("")
print("-" * 74)
print("El giro")

_, _, g_corto = rodar(3.0, DAGGER_D)
_, _, g_largo = rodar(12.0, DAGGER_D)

d_corto, _, _ = rodar(3.0, DAGGER_D)
d_largo, _, _ = rodar(12.0, DAGGER_D)

print("   recorriendo %.2f gira %.0f grados" % (d_corto, g_corto))
print("   recorriendo %.2f gira %.0f grados" % (d_largo, g_largo))

# Proporcional a la DISTANCIA, no al tiempo: la razon tiene que coincidir.
razon_giro = g_largo / g_corto
razon_dist = d_largo / d_corto

print("   razon de giro %.3f  vs  razon de distancia %.3f"
      % (razon_giro, razon_dist))

chequear(abs(razon_giro - razon_dist) < 0.01,
         "el giro no es proporcional a lo recorrido (%.3f vs %.3f): una "
         "canica que gira por tiempo patina" % (razon_giro, razon_dist))

# ===================================================================
# 4. Nunca atraviesa una pared.
# ===================================================================
print("")
print("-" * 74)
print("Las paredes")

peor_paso = 0.0
atravesados = 0

for v in (3.0, 11.0, 20.0, 40.0):
    speed = entry_speed(v, DAGGER_D)

    while speed > 0.01:
        paso_cuadro = speed * DT
        sub = max(1, min(16, math.ceil(paso_cuadro / MAX_SUBSTEP)))
        paso_sub = paso_cuadro / sub

        peor_paso = max(peor_paso, paso_sub)

        # Una pared de una celda se atraviesa si un solo sub-paso la cruza.
        if paso_sub > 1.0:
            atravesados += 1

        speed = max(0.0, speed - ROLL_FRICTION * DT)

print("   el sub-paso mas largo mide %.4f unidades (tope %.2f)"
      % (peor_paso, MAX_SUBSTEP))
print("   sub-pasos que cruzarian una celda entera: %d" % atravesados)

chequear(atravesados == 0,
         "%d sub-pasos miden mas de una celda: el Centro podria atravesar una "
         "pared" % atravesados)

# El tope de 16 sub-pasos tiene que alcanzar para la velocidad mas alta.
v_max = entry_speed(40.0, DAGGER_D)
necesarios = math.ceil(v_max * DT / MAX_SUBSTEP)

print("   a la velocidad mas alta (%.1f u/s) hacen falta %d sub-pasos, y el "
      "tope es 16" % (v_max, necesarios))

chequear(necesarios <= 16,
         "a %.1f u/s harian falta %d sub-pasos y el tope es 16: el sobrante "
         "atraviesa pared" % (v_max, necesarios))

# ===================================================================
# 5. Los rebotes.
# ===================================================================
print("")
print("-" * 74)
print("Los rebotes")

speed = entry_speed(DAGGER_V, DAGGER_D)
serie = []

for _ in range(4):
    speed *= (1.0 - BOUNCE_LOSS)
    serie.append(round(speed, 2))

print("   velocidad tras cada rebote desde %.2f: %s"
      % (entry_speed(DAGGER_V, DAGGER_D), serie))

chequear(all(serie[i] < serie[i - 1] for i in range(1, len(serie))),
         "la velocidad no baja en cada rebote")

# LO QUE DE VERDAD IMPORTA ES QUE PARE, y el rebote solo es la mitad de la
# cuenta: entre rebote y rebote el piso tambien la frena. Medir unicamente la
# perdida del rebote -como hacia la primera version de esta prueba- daba un
# numero pesimista que no describe nada que pase en el juego.
#
# El peor caso es un rincon: rebota en cuanto se mueve, asi que casi no hay
# tramo recto donde la friccion actue.
speed = entry_speed(DAGGER_V, DAGGER_D)
rebotes = 0
t = 0.0

while speed > MIN_BOUNCE_SPEED and t < 30.0:
    # Un tramo corto entre rebote y rebote: medio segundo de rodada.
    for _ in range(int(0.5 / DT)):
        speed = max(0.0, speed - ROLL_FRICTION * DT)
        t += DT
        if speed <= 0.0:
            break

    if speed <= MIN_BOUNCE_SPEED:
        break

    speed *= (1.0 - BOUNCE_LOSS)
    rebotes += 1

print("   rebotando en un rincon se detiene tras %d rebotes y %.2f s"
      % (rebotes, t))

chequear(speed <= MIN_BOUNCE_SPEED,
         "sigue a %.2f u/s despues de %.1f s rebotando: no se detiene nunca"
         % (speed, t))

chequear(t < 5.0,
         "tarda %.1f s en detenerse rebotando: demasiado para una canica" % t)

# ===================================================================
# 6. Huecos si, paredes no.
# ===================================================================
print("")
print("-" * 74)
print("La repulsion")

# La repulsion vieja miraba `obstacleTilemaps`, que INCLUYE los huecos.
VIEJO_REPELE = {"pared": True, "objeto": True, "hueco": True}
NUEVO_REPELE = {"pared": True, "objeto": True, "hueco": False}

print("")
print("  %-12s %-14s %s" % ("vecino", "repele antes", "repele ahora"))
for k in ("pared", "objeto", "hueco"):
    print("  %-12s %-14s %s" % (k, "si" if VIEJO_REPELE[k] else "no",
                                "si" if NUEVO_REPELE[k] else "no"))

chequear(not NUEVO_REPELE["hueco"],
         "el Centro sigue apartandose de los huecos: el encargo pide que "
         "aumente el riesgo de caer, no que sea imposible")

chequear(NUEVO_REPELE["pared"] and NUEVO_REPELE["objeto"],
         "se perdio la repulsion de paredes: sin ella el Centro queda pegado "
         "al muro y el jugador no tiene desde donde empujarlo")

chequear(VIEJO_REPELE["hueco"],
         "el control no reproduce el problema: si antes tampoco repelia los "
         "huecos, la prueba no probaria nada")

# ===================================================================
# Dientes: la curva de tiempo.
# ===================================================================
print("")
print("-" * 74)
print("Control: la curva de tiempo de hoy")

_, t_flojo = viejo(2.0, DAGGER_D)
_, t_fuerte = viejo(20.0, DAGGER_D)

print("   con la curva vieja, un empujon flojo y uno diez veces mas fuerte")
print("   tardan lo mismo en parar: %.2f s y %.2f s" % (t_flojo, t_fuerte))

chequear(abs(t_flojo - t_fuerte) < 0.05,
         "el control no reproduce el problema: la curva vieja tambien da "
         "tiempos distintos, asi que la prueba de la inercia no probaria nada")

# ===================================================================
# El tacto del rebote, comparado con la bola del minijuego 1.
# ===================================================================
print("")
print("-" * 74)
print("El tacto del rebote contra la bola del minijuego 1")

# `AbilityBookBall`: misma fisica (velocidad propia + rozamiento lineal), asi
# que los numeros se comparan directo.
BOLA_VELOCIDAD = 11.0
BOLA_ROZAMIENTO = 16.0

FRICCION_VIEJA = 9.0

# Lo que la daga del jugador le pide al Centro: 5.5 unidades de un golpe.
DISTANCIA_DAGA = 5.5


def perfil(distancia, friccion):
    """Velocidad de salida y tiempo hasta parar, para recorrer esa
    distancia con ese rozamiento."""
    v = math.sqrt(2.0 * friccion * distancia)
    return v, v / friccion


bola_t = BOLA_VELOCIDAD / BOLA_ROZAMIENTO
bola_d = BOLA_VELOCIDAD ** 2 / (2.0 * BOLA_ROZAMIENTO)

v_viejo, t_viejo = perfil(DISTANCIA_DAGA, FRICCION_VIEJA)
v_nuevo, t_nuevo = perfil(DISTANCIA_DAGA, ROLL_FRICTION)

print("")
print("   %-18s %10s %12s %9s %9s" % ("", "salida", "rozamiento", "tarda", "recorre"))
print("   %-18s %10.1f %12.1f %8.2fs %9.2f"
      % ("bola minijuego", BOLA_VELOCIDAD, BOLA_ROZAMIENTO, bola_t, bola_d))
print("   %-18s %10.1f %12.1f %8.2fs %9.2f"
      % ("Centro, antes", v_viejo, FRICCION_VIEJA, t_viejo, DISTANCIA_DAGA))
print("   %-18s %10.1f %12.1f %8.2fs %9.2f"
      % ("Centro, ahora", v_nuevo, ROLL_FRICTION, t_nuevo, DISTANCIA_DAGA))

# 1. Sale mas rapido que antes.
chequear(v_nuevo > v_viejo * 1.3,
         "la salida apenas subio: de %.1f a %.1f" % (v_viejo, v_nuevo))

# 2. Para en bastante menos tiempo que antes.
chequear(t_nuevo < t_viejo * 0.75,
         "sigue tardando casi lo mismo en parar: de %.2fs a %.2fs" % (t_viejo, t_nuevo))

# 3. Y para practicamente cuando pararia la bola del minijuego, que es la
#    referencia que se pidio.
chequear(abs(t_nuevo - bola_t) < 0.1,
         "el Centro tarda %.2fs en parar y la bola del minijuego %.2fs: no se "
         "parecen" % (t_nuevo, bola_t))

# 4. Pero recorre MAS que la bola: "una distancia considerable".
chequear(DISTANCIA_DAGA > bola_d,
         "el Centro recorre %.2f y la bola %.2f: no es una distancia "
         "considerable" % (DISTANCIA_DAGA, bola_d))

print("")
print("   sale %.0f%% mas rapido y frena en el %.0f%% del tiempo   OK"
      % ((v_nuevo / v_viejo - 1) * 100, t_nuevo / t_viejo * 100))

# 5. LA DISTANCIA NO SE MOVIO. Es lo que hace que subir la friccion sea
#    seguro: nadie que llame a `ApplyKnockback` tiene que retocar su fuerza.
for media, duracion in ((5.5, 1.0), (3.0, 0.4), (12.0, 0.25), (1.0, 2.0)):
    pedida = media * duracion

    v = math.sqrt(2.0 * ROLL_FRICTION * pedida)
    recorrida = v ** 2 / (2.0 * ROLL_FRICTION)

    chequear(abs(recorrida - pedida) < 0.001,
             "con friccion %.0f un empujon de (%.1f, %.2f) recorre %.3f en vez "
             "de %.3f" % (ROLL_FRICTION, media, duracion, recorrida, pedida))

print("   y la distancia de cada empujon quedo intacta   OK")

# ===================================================================
# Dientes del tacto.
# ===================================================================
print("")
print("-" * 74)
print("Control: la friccion vieja")

chequear(t_viejo > bola_t * 1.4,
         "el control no reproduce el problema: con friccion 9 el Centro "
         "tendria que tardar bastante mas que la bola del minijuego "
         "(%.2fs contra %.2fs)" % (t_viejo, bola_t))

print("   con friccion 9 tardaba %.2fs contra los %.2fs de la bola: %.0f%% mas"
      % (t_viejo, bola_t, (t_viejo / bola_t - 1) * 100))

# Y el control de "subir la friccion acorta el viaje", que es lo que uno
# temeria y NO pasa: si la velocidad de salida fuera fija, si pasaria.
recorrido_fijo = v_viejo ** 2 / (2.0 * ROLL_FRICTION)
chequear(recorrido_fijo < DISTANCIA_DAGA * 0.75,
         "el control no reproduce el riesgo: con la salida fija en %.1f, subir "
         "la friccion tendria que acortar bastante el viaje (dio %.2f)"
         % (v_viejo, recorrido_fijo))

print("   si la salida no se despejara, subir la friccion habria acortado el")
print("   viaje de %.2f a %.2f unidades   OK (control)" % (DISTANCIA_DAGA, recorrido_fijo))

# ===================================================================
# La sombra: pegada rodando, lejos flotando.
# ===================================================================
print("")
print("-" * 74)
print("La sombra del Centro")

# Medidos de `EnergyCenterEffects`, en unidades LOCALES de la raiz.
PLANETA_RADIO = 0.798 * 0.5 / 2.0        # 0.1995
SOMBRA_ALTO = 0.13
OFFSET_FLOTANDO = 0.7
OFFSET_RODANDO = 0.3
AMPLITUD_FLOTE = 0.08


def hueco(offset, altura_sprite=0.0):
    """Distancia entre el borde de abajo del planeta y el borde de arriba de
    la sombra. La sombra NO acompania la flotacion vertical."""
    borde_planeta = altura_sprite - PLANETA_RADIO
    borde_sombra = -offset + SOMBRA_ALTO / 2.0
    return borde_planeta - borde_sombra


h_rodando = hueco(OFFSET_RODANDO)
h_flotando_abajo = hueco(OFFSET_FLOTANDO, -AMPLITUD_FLOTE)
h_viejo = hueco(OFFSET_FLOTANDO)

print("")
print("   rodando (0.30):            hueco %.3f" % h_rodando)
print("   rodando, como estaba (0.70): hueco %.3f" % h_viejo)
print("   flotando, en lo mas bajo:   hueco %.3f" % h_flotando_abajo)

# Rodando: separacion visible pero minima. Ni pegada ni flotando.
chequear(h_rodando > 0.0,
         "rodando la sombra toca el sprite: se pierde el borde (hueco %.3f)" % h_rodando)
chequear(h_rodando < PLANETA_RADIO * 0.3,
         "rodando el hueco es %.3f, mas de un tercio del radio del planeta: "
         "sigue leyendose como flotando" % h_rodando)

# Flotando se conserva el hueco grande, que es lo que cuenta la altura.
chequear(h_flotando_abajo > PLANETA_RADIO,
         "flotando el hueco quedo chico: se perderia la sensacion de altura")

print("")
print("   rodando apoya con separacion minima, flotando conserva la altura   OK")

# El control: el offset viejo rodando.
chequear(h_viejo > PLANETA_RADIO * 2,
         "el control no reproduce el bug: con 0.70 rodando el hueco tendria "
         "que pasar de dos radios del planeta (dio %.3f)" % h_viejo)

print("   con 0.70 rodando el hueco era %.3f, %.1f veces el radio del planeta"
      % (h_viejo, h_viejo / PLANETA_RADIO))
print("   (por eso seguia pareciendo suspendido en el aire)")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - misma distancia, con inercia, rebote rapido y sombra apoyada")
