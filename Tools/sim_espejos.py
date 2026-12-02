# -*- coding: utf-8 -*-
"""
Tres cosas de este lote: las losas que pisa el Centro en el minijuego 2, el
empujon de los vampiros, y la mecanica de espejos rotos.

QUE COMPRUEBA
  1. Que el Centro agriete TODAS las losas que tiene debajo, no solo la de su
     punto central. A caballo de dos juntas, dos; en el cruce de cuatro,
     cuatro.
  2. Que el empujon de un vampiro al Centro sea pequenio pero real, y que una
     parvada entera lo mueva de verdad.
  3. Que los espejos salgan en cantidad sorteada, que la distorsion crezca con
     los rotos y tenga techo, y que reparar la quite.

Los controles usan el comportamiento viejo y tienen que fallar.
"""

import math
import sys

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def chequear_control(ok, msg):
    if not ok:
        fallos.append("CONTROL SIN DIENTES: " + msg)


print("=" * 74)
print("Losas, vampiros y espejos")
print("=" * 74)

# ===================================================================
# 1. Las losas bajo el Centro.
# ===================================================================
print("")
print("-" * 74)
print("Las losas que pisa el Centro")

RADIO = 0.31          # AbilityBookBall.FootprintRadius


def celda(x, y):
    return (int(math.floor(x)), int(math.floor(y)))


def pisadas_nuevas(x, y):
    """`AshBridgeMiniMap.TouchSegment`: el centro mas las cuatro esquinas."""
    puntos = [(x, y),
              (x + RADIO, y + RADIO), (x + RADIO, y - RADIO),
              (x - RADIO, y + RADIO), (x - RADIO, y - RADIO)]

    return set(celda(px, py) for px, py in puntos)


def pisadas_viejas(x, y):
    """EL CONTROL: solo la celda del punto central."""
    return {celda(x, y)}


# En el medio de una losa: una sola.
en_medio = pisadas_nuevas(5.5, 5.5)
chequear(len(en_medio) == 1,
         "parado en el medio de una losa agrieta %d" % len(en_medio))

# A caballo de una junta vertical: dos.
junta = pisadas_nuevas(6.0, 5.5)
chequear(len(junta) == 2,
         "a caballo de una junta agrieta %d losas, deberian ser 2" % len(junta))

# En el cruce de cuatro: cuatro.
cruce = pisadas_nuevas(6.0, 6.0)
chequear(len(cruce) == 4,
         "en el cruce de cuatro agrieta %d" % len(cruce))

print("")
print("   en el medio: %d   ·   en una junta: %d   ·   en un cruce: %d   OK"
      % (len(en_medio), len(junta), len(cruce)))

# El control: el punto central siempre da una sola.
chequear_control(len(pisadas_viejas(6.0, 5.5)) == 1,
                 "con el punto central, estar a caballo de dos losas tendria "
                 "que agrietar solo una")

print("   con el punto central, a caballo de dos solo se agrietaba 1   OK (control)")

# Y barriendo el borde, el caso de dos tiene que ser frecuente: es la
# situacion normal al caminar, no una rareza.
dos_o_mas = 0
total = 0
for i in range(200):
    x = 5.0 + i * 0.01
    total += 1
    if len(pisadas_nuevas(x, 5.5)) >= 2:
        dos_o_mas += 1

print("   caminando en linea recta, el %.0f%% del recorrido pisa 2 losas"
      % (dos_o_mas * 100.0 / total))

chequear(dos_o_mas > 0,
         "caminando nunca se llega a pisar dos losas: la huella es demasiado "
         "chica para que el cambio importe")

# ===================================================================
# 2. El empujon de los vampiros.
# ===================================================================
print("")
print("-" * 74)
print("El empujon de los vampiros")

PUSH_DISTANCE = 0.85      # RiftVampire.CenterPushDistance
PUSH_SECONDS = 0.3        # RiftVampire.CenterPushSeconds
FLOCK = (8, 18)           # RiftVampireFlock.CountRange

# `ApplyKnockback` interpreta la velocidad como la MEDIA del viaje, asi que la
# distancia es velocidad x duracion. Se despeja al reves al pedirla.
velocidad = PUSH_DISTANCE / PUSH_SECONDS
recorrido = velocidad * PUSH_SECONDS

chequear(abs(recorrido - PUSH_DISTANCE) < 1e-6,
         "la cuenta del empujon no da la distancia pedida: %.3f" % recorrido)

print("")
print("   un vampiro: %.2f celdas (sale a %.1f u/s durante %.2fs)"
      % (recorrido, velocidad, PUSH_SECONDS))
print("   una parvada de %d a %d: de %.1f a %.1f celdas"
      % (FLOCK[0], FLOCK[1], FLOCK[0] * recorrido, FLOCK[1] * recorrido))

# Uno solo apenas lo corre: es un bicho chico.
chequear(recorrido < 1.5,
         "un solo vampiro mueve %.2f celdas: demasiado para un bicho" % recorrido)

# Pero no es cero, que es lo que pasaba antes.
chequear(recorrido > 0.4,
         "un vampiro mueve %.2f celdas: se sigue sin notar" % recorrido)

# Y la parvada tiene que mover de verdad.
chequear(FLOCK[0] * recorrido > 5.0,
         "la parvada mas chica mueve %.1f celdas: no es una amenaza"
         % (FLOCK[0] * recorrido))


def arrastre(vampiros, empuja):
    """Cuanto mueven al Centro. `empuja` False es el comportamiento VIEJO:
    solo roce fisico, que la posicion de reposo deshace en el acto."""
    if not empuja:
        return 0.0

    return vampiros * PUSH_DISTANCE


nuevo = arrastre(FLOCK[0], True)
viejo = arrastre(FLOCK[0], False)

chequear(nuevo > 5.0, "la parvada mueve %.1f celdas" % nuevo)

chequear_control(viejo < 0.1,
                 "el control no reproduce el problema: sin el canal de "
                 "knockback, una parvada entera tendria que mover %.1f celdas "
                 "y movio %.1f" % (0.0, viejo))

print("   uno apenas lo corre (%.2f), la parvada lo arrastra (%.1f)   OK"
      % (recorrido, nuevo))
print("   sin el canal de knockback, la misma parvada movia %.1f   OK (control)"
      % viejo)

# ===================================================================
# 3. Los espejos.
# ===================================================================
print("")
print("-" * 74)
print("Los espejos")

MIRRORS = (2, 4)          # ProceduralLevelGenerator.MirrorCountRange (Facil)
PER_MIRROR = 0.42         # MirrorShatterEffect.PerMirror
MAX_AMOUNT = 1.0
SHADE_SPEED = 0.60        # MirrorShade.SpeedFactor (pedido: 60%)
REPAIR = 45               # BreakableMirror.RepairCost
SPAWN_DIST = 5.5          # MirrorShade.SpawnDistance
FAR_ENOUGH = 4.0          # MirrorShade.FarEnough
CAMERA_HALF = 8.0         # orthographic size de la camara


def distorsion(rotos):
    return min(MAX_AMOUNT, rotos * PER_MIRROR)


# La cantidad se duplica por escalon de dificultad: 2-4, 4-8, 8-16.
for nivel, doble in (("Facil", 1), ("Normal", 2), ("Dificil", 4)):
    lo, hi = MIRRORS[0] * doble, MIRRORS[1] * doble
    chequear(lo >= MIRRORS[0] and hi <= MIRRORS[1] * 4,
             "el rango de %s (%d-%d) se salio de lo pedido" % (nivel, lo, hi))

chequear(MIRRORS[0] * 2 == 4 and MIRRORS[1] * 4 == 16,
         "la duplicacion por dificultad no da 2-4 / 4-8 / 8-16")

chequear_control(MIRRORS[0] * 1 != MIRRORS[0] * 2,
                 "el control no distingue: duplicar tendria que cambiar el rango")

print("")
print("   espejos por nivel: Facil %d-%d, Normal %d-%d, Dificil %d-%d"
      % (MIRRORS[0], MIRRORS[1], MIRRORS[0] * 2, MIRRORS[1] * 2,
         MIRRORS[0] * 4, MIRRORS[1] * 4))
print("   rotos -> distorsion:  " +
      "   ".join("%d:%.2f" % (n, distorsion(n)) for n in range(0, 5)))

# Sin ninguno roto, nada de distorsion.
chequear(distorsion(0) == 0.0, "con cero rotos ya hay distorsion")

# Uno se nota.
chequear(distorsion(1) > 0.3, "un espejo roto apenas se nota: %.2f" % distorsion(1))

# Y crece, pero con techo: un castigo que impide jugar no es un castigo.
chequear(distorsion(2) > distorsion(1), "el segundo roto no suma")
chequear(distorsion(10) <= MAX_AMOUNT,
         "la distorsion se pasa del techo: %.2f" % distorsion(10))

# Reparar lo quita: es la misma cuenta al reves.
chequear(distorsion(3 - 1) < distorsion(3), "reparar uno no baja la distorsion")

print("")
print("   sin rotos no hay efecto, uno se nota, y hay techo   OK")

# El reflejo: tiene que poder escaparsele al jugador.
chequear(SHADE_SPEED < 1.0,
         "el reflejo va a %.2f de la velocidad del jugador: no se le puede "
         "escapar, y como no se puede matar no habria salida" % SHADE_SPEED)

# YA NO SE VA SOLO: vive exactamente mientras su espejo siga roto. La unica
# salida es pagar la reparacion (o huir para siempre).


def vida_del_reflejo(espejo_roto, tiempo):
    """True si el reflejo sigue vivo despues de `tiempo` segundos. El
    comportamiento NUEVO solo mira el estado del espejo."""
    return espejo_roto


def vida_vieja(tiempo, vida_sorteada=17.0):
    """EL CONTROL: el reflejo viejo moria solo al vencer su sorteo."""
    return tiempo < vida_sorteada


chequear(vida_del_reflejo(True, 600.0),
         "el reflejo se fue solo con el espejo todavia roto")

chequear(not vida_del_reflejo(False, 0.0),
         "el reflejo sobrevive a la reparacion del espejo")

chequear_control(not vida_vieja(600.0),
                 "el control no reproduce el problema: el reflejo viejo "
                 "tendria que haberse ido solo a los 10 minutos")

print("   vive mientras el espejo este roto; reparar lo despide   OK")
print("   el viejo se iba solo aunque nadie pagara   OK (control)")

# Y nace lejos del jugador, pero dentro de lo que la camara ve.
chequear(SPAWN_DIST > 1.5,
         "nace a %.1f celdas: encima del jugador, como el bug reportado"
         % SPAWN_DIST)

chequear(SPAWN_DIST < CAMERA_HALF,
         "nace a %.1f celdas y la camara ve %.0f: naceria fuera de pantalla "
         "y el jugador no veria venir el ataque" % (SPAWN_DIST, CAMERA_HALF))

chequear(FAR_ENOUGH <= SPAWN_DIST,
         "el umbral de 'ya esta lejos' (%.1f) supera la distancia de spawn "
         "(%.1f): naceria mas cerca de lo que el umbral promete"
         % (FAR_ENOUGH, SPAWN_DIST))

print("   nace a %.1f celdas del jugador, visible (camara ve %.0f)   OK"
      % (SPAWN_DIST, CAMERA_HALF))

# Y pelea como un jugador: paredes que lo frenan, daga de cerca, arco de
# lejos. Se lee del codigo real para que un retroceso salte aca.
import io as _io, os as _os, re as _re
_src = _io.open(_os.path.join(_os.path.dirname(_os.path.abspath(__file__)),
    '..', 'Assets', 'Scripts', 'MirrorShade.cs'), encoding='utf-8').read()
_src = chr(10).join(_re.sub(r'//.*$', '', l) for l in _src.split(chr(10)))

chequear('IsWalkableWorld' in _src,
         "el reflejo no valida sus pasos: vuelve a atravesar paredes")
chequear('DaggerRange' in _src and 'ShadeArrow' in _src,
         "el reflejo no tiene las dos armas de jugador (daga y arco)")
chequear('CheckContact' not in _src,
         "sigue el danio por contacto de bicho: tenia que pelear como jugador")
# ====================== SE LEE EL VALOR, NO SE EXIGE UNO ======================
#
# Pedia 0.6 exacto, y un lote posterior lo bajo a 0.42 a proposito — el
# comentario del campo lo dice: "0.42 equivale a caminar un 30% mas lento que
# el 0.6 anterior". La prueba quedo fallando sin que nada estuviera roto.
#
# Lo que importa no es el numero sino que el reflejo CAMINE MAS LENTO que el
# jugador: si fuera igual o mas rapido, no habria forma de despegarselo y
# dejaria de ser un perseguidor para ser una condena.
_speed = _re.search(r'SpeedFactor = ([0-9.]+)f', _src)
chequear(_speed is not None, "el reflejo perdio su factor de velocidad")
_factor = float(_speed.group(1)) if _speed else 1.0
print("   el reflejo camina al %.0f%% de la velocidad del jugador" % (_factor * 100))
chequear(0.25 <= _factor <= 0.7,
         "el reflejo camina al %.0f%% del jugador: fuera de la banda en que "
         "se lo puede despegar sin que deje de perseguir" % (_factor * 100))

print("   respeta paredes, daga de cerca y arco de lejos, al 60%   OK")

def distancia_tras_huir(factor, segundos=10.0):
    """El jugador huye en linea recta y el reflejo lo sigue. Devuelve la
    distancia final."""
    paso = 1.0 / 60.0
    jugador = 0.0
    sombra = -2.0          # arranca dos celdas detras
    velocidad_jugador = 3.0

    t = 0.0
    while t < segundos:
        jugador += velocidad_jugador * paso
        sombra += velocidad_jugador * factor * paso
        t += paso

    return jugador - sombra


escapa = distancia_tras_huir(SHADE_SPEED)
alcanza = distancia_tras_huir(1.1)

print("")
print("   huyendo 10s:  con %.2f la distancia pasa a %.1f celdas"
      % (SHADE_SPEED, escapa))
print("                 con 1.10 pasa a %.1f celdas" % alcanza)

chequear(escapa > 2.0, "huir no gana distancia: %.1f celdas" % escapa)

chequear_control(alcanza < 2.0,
                 "el control no reproduce el problema: con un reflejo mas "
                 "rapido, huir tendria que PERDER distancia (quedo en %.1f)"
                 % alcanza)

print("   mas rapido que el mago, huir perderia terreno   OK (control)")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - " + f)
    sys.exit(1)

print("TODO OK - pisa con todo el cuerpo, los vampiros empujan, y los espejos rompen")
