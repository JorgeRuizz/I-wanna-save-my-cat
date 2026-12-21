# -*- coding: utf-8 -*-
"""
Los huevos repartidos por el mapa, y las calaveras que no nacen en la pared.

EL PEDIDO

  "Bug huevos de pascua: NUNCA deben salir todos en la misma habitacion, esta
  bien que salgan 2 o 3 a lo mucho pero mas NO, actualmente a veces tocan
  todos los huevos repartidos en una misma habitacion y el chiste de los
  huevos es buscarlos por todo el mapa hasta encontrarlos de 1 en 1, no todos
  a la vez."

  Y de `PLAN_ESPEJO_SERPIENTES_HUD.md`, P07: "Separar altura visual de
  coordenadas fisicas para que el proyectil no nazca en una celda de pared",
  "escalonar las salidas una por una", "cancelar emisiones pendientes si muere
  el emisor".

QUE SE MIDE, Y POR QUE ESO

  1. EL REPARTO VIEJO AMONTONA, y se mide cuanto. `PickLootZone` prefiere las
     salas vacias, pero cuando se le acaban —y se le acaban siempre, porque
     cofres y cajas se colocan ANTES— se cae a un sorteo uniforme SIN memoria.
     Se simulan las dos repartos sobre los mismos mapas.

  2. EL NUEVO NO PUEDE PASARSE DEL TOPE, y reparte de a una vuelta: la segunda
     sala no recibe su segundo huevo hasta que todas tengan el primero.

  3. NO SE PIERDE NINGUN HUEVO aunque no alcancen las salas.

  4. UN LAYOUT VIEJO AMONTONADO SE REHACE: el layout se guarda por piso, asi
     que sin esto la partida en curso nunca veria el arreglo.

  5. LA CALAVERA NO NACE EN LA PIEDRA: la altura de la cabeza se baja hasta
     encontrar hueco.

  6. Y SIGUE SALIENDO DE A UNA, cancelando si matan al esqueleto.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. El reparto viejo, una sala al azar por huevo.
  B. Usar la cabeza como origen fisico sin comprobar que haya hueco.
  C. Repartir todas las vueltas sobre la misma sala antes de pasar a la otra.
"""
import io
import math
import os
import random
import re
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.dirname(AQUI)
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')


def leer(nombre):
    return io.open(os.path.join(SRC, nombre), encoding='utf-8').read()


GENERADOR = leer('ProceduralLevelGenerator.cs')
HUEVOS = leer('EggHuntProgress.cs')
ESQUELETO = leer('Skeleton.cs')
PROYECTIL = leer('EnemyProjectile.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def numero(fuente, patron, nombre):
    m = re.search(patron, fuente)
    if m is None:
        fallos.append('no se pudo leer ' + nombre)
        return 0
    return int(m.group(1))


print("=" * 74)
print("Huevos repartidos y calaveras que salen de la cabeza")
print("=" * 74)


# ====================================================================
# 1 y 2. El reparto
# ====================================================================
print("")
print("-" * 74)
print("1. El reparto de los huevos")

TOPE = numero(GENERADOR, r'const int MaxEggsPerZone = (\d+);', 'MaxEggsPerZone')
MIN_HUEVOS = numero(HUEVOS, r'MinEggsPerFloor = (\d+);', 'MinEggsPerFloor')
MAX_HUEVOS = numero(HUEVOS, r'MaxEggsPerFloor = (\d+);', 'MaxEggsPerFloor')

print("   tope por sala %d; el piso trae entre %d y %d huevos"
      % (TOPE, MIN_HUEVOS, MAX_HUEVOS))

chequear(TOPE == 3, "el tope por sala no es 3 y el pedido dice 2 o 3")
chequear(MAX_HUEVOS > TOPE,
         "con %d huevos como mucho y tope %d, el reparto no tendria nada que "
         "resolver" % (MAX_HUEVOS, TOPE))


def reparto_viejo(salas, usables, ya_usadas, huevos, rnd):
    """`RandomZoneSpot` una vez por huevo: `PickLootZone` prefiere las salas
    libres y, agotadas, sortea uniforme entre todas SIN memoria."""
    usadas = set(ya_usadas)
    salida = []

    for _ in range(huevos):
        libres = [z for z in usables if z not in usadas]
        elegida = rnd.choice(libres) if libres else rnd.choice(usables)
        usadas.add(elegida)
        salida.append(elegida)

    return salida


def reparto_nuevo(salas, usables, ya_usadas, huevos, rnd):
    """`SpreadEggs`: baraja las salas y reparte de a vueltas."""
    orden = list(usables)
    rnd.shuffle(orden)

    tope = max(TOPE, int(math.ceil(huevos / float(len(orden)))))
    salida = []

    for _ in range(tope):
        for z in orden:
            if len(salida) >= huevos:
                break
            salida.append(z)
        if len(salida) >= huevos:
            break

    return salida


def peor_sala(reparto):
    cuenta = {}
    for z in reparto:
        cuenta[z] = cuenta.get(z, 0) + 1
    return max(cuenta.values()) if cuenta else 0


SALAS = 8
USABLES = list(range(2, SALAS))      # la de inicio y la de la Grieta quedan fuera
YA_USADAS = {2, 3, 4, 5}             # lo que cofres y cajas ya ocuparon

peor_viejo = 0
peor_nuevo = 0
todos_juntos = 0
pruebas = 400

for semilla in range(pruebas):
    rnd = random.Random(semilla)
    huevos = rnd.randint(MIN_HUEVOS, MAX_HUEVOS)

    v = reparto_viejo(SALAS, USABLES, YA_USADAS, huevos, random.Random(semilla))
    n = reparto_nuevo(SALAS, USABLES, YA_USADAS, huevos, random.Random(semilla))

    peor_viejo = max(peor_viejo, peor_sala(v))
    peor_nuevo = max(peor_nuevo, peor_sala(n))

    if peor_sala(v) == len(v):
        todos_juntos += 1

    chequear(len(n) == huevos,
             "el reparto nuevo entrego %d huevos y el piso pedia %d"
             % (len(n), huevos))
    chequear(peor_sala(n) <= max(TOPE, int(math.ceil(huevos / float(len(USABLES))))),
             "el reparto nuevo amontono %d en una sala" % peor_sala(n))

print("   en %d mapas:" % pruebas)
print("      CONTROL A (reparto viejo): hasta %d huevos en la misma sala"
      % peor_viejo)
print("      reparto nuevo:             hasta %d huevos en la misma sala"
      % peor_nuevo)
print("      veces que el viejo los puso TODOS juntos: %d" % todos_juntos)

chequear(peor_viejo > TOPE,
         "CONTROL A NO FALLO: el reparto viejo tendria que pasarse del tope "
         "de %d en alguno de los %d mapas" % (TOPE, pruebas))
chequear(peor_nuevo <= TOPE,
         "el reparto nuevo llego a %d en una sala, y el tope es %d"
         % (peor_nuevo, TOPE))

# CONTROL C: llenar una sala antes de pasar a la siguiente.
def reparto_por_sala(usables, huevos):
    salida = []
    for z in usables:
        for _ in range(TOPE):
            if len(salida) >= huevos:
                return salida
            salida.append(z)
    return salida


c = reparto_por_sala(USABLES, 9)
print("      CONTROL C (llenar sala por sala): %d en la misma -> tiene que "
      "fallar" % peor_sala(c))
chequear(peor_sala(c) >= TOPE and len(set(c)) < len(USABLES),
         "CONTROL C NO FALLO: llenar una sala antes de pasar a la siguiente "
         "tendria que dejar salas vacias con huevos de sobra en otras")

print("   el nuevo reparte y el viejo amontonaba   OK")


# ====================================================================
# 3. Ni un huevo perdido aunque falten salas
# ====================================================================
print("")
print("-" * 74)
print("2. Sin salas suficientes")

for salas, huevos in [(2, 13), (1, 13), (3, 13), (6, 13)]:
    usables = list(range(salas))
    n = reparto_nuevo(salas, usables, set(), huevos, random.Random(1))
    tope_real = max(TOPE, int(math.ceil(huevos / float(salas))))

    print("   %d salas y %d huevos -> entregados %d, peor sala %d (tope %d)"
          % (salas, huevos, len(n), peor_sala(n), tope_real))

    chequear(len(n) == huevos,
             "con %d salas se perdieron huevos: %d de %d"
             % (salas, len(n), huevos))
    chequear(peor_sala(n) <= tope_real,
             "con %d salas se paso del tope que le corresponde" % salas)

print("   el tope sube solo cuando no alcanzan las salas   OK")


# ====================================================================
# 4. El layout guardado que amontonaba
# ====================================================================
print("")
print("-" * 74)
print("3. El layout ya guardado")

chequear('EggsAreTooClustered' in GENERADOR,
         "nadie revisa los layouts ya guardados: la partida en curso se "
         "quedaria con los huevos amontonados para siempre")
chequear('SpreadEggs(wanted, positions);' in GENERADOR,
         "el reparto nuevo no se usa")

rehace = re.search(r'if \(EggsAreTooClustered\(positions\)\)\s*\{(.*?)\n            \}',
                   GENERADOR, re.S)
chequear(rehace is not None, "el rehacer del layout no existe")
if rehace:
    cuerpo = rehace.group(1)
    chequear('positions.Clear()' in cuerpo and 'SpreadEggs' in cuerpo,
             "no vuelve a sortear el layout entero")
    chequear('StoreLayout' in cuerpo,
             "sortea de nuevo pero no lo guarda: volveria a sortear en cada "
             "entrada al piso y los huevos se moverian solos")

# Y cuenta por la sala que CONTIENE el punto, no por la mas cercana.
contar = re.search(r'private bool EggsAreTooClustered\(List<Vector2> positions\)\s*\{(.*?)\n    \}',
                   GENERADOR, re.S)
chequear(contar is not None, "`EggsAreTooClustered` no existe")
if contar:
    chequear('zoneBounds' in contar.group(1),
             "cuenta por cercania en vez de por la sala que contiene el punto")

print("   un layout viejo amontonado se rehace una vez y se guarda   OK")


# ====================================================================
# 5. La calavera y la pared
# ====================================================================
print("")
print("-" * 74)
print("4. De donde sale la calavera")

HOLGURA = re.search(r'const float SkullSpawnClearance = ([\d.]+)f;', ESQUELETO)
chequear(HOLGURA is not None, "falta `SkullSpawnClearance`")
HOLGURA = float(HOLGURA.group(1)) if HOLGURA else 0.0


def origen(body_y, head_y, pared_desde, holgura, sonda=True):
    """Copia de `SkullLaunchOrigin`: baja de la cabeza al cuerpo hasta
    encontrar un punto sin piedra. `pared_desde` es la altura a partir de la
    cual empieza la pared de arriba."""
    if not sonda:
        return head_y                       # CONTROL B: la cabeza y listo

    t = 1.0
    while t > 0.01:
        y = body_y + (head_y - body_y) * t
        if y + holgura < pared_desde:
            return y
        t -= 0.25

    return body_y


# Un esqueleto pegado a una pared por arriba: cuerpo en 0, cabeza en 0.33,
# y la piedra empieza en 0.5 (media loseta mas arriba).
casos = [
    ('en campo abierto', 0.0, 0.33, 99.0),
    ('pegado a la pared', 0.0, 0.33, 0.40),
    ('muy pegado',        0.0, 0.33, 0.20),
]

for nombre, cuerpo, cabeza, pared in casos:
    con = origen(cuerpo, cabeza, pared, HOLGURA)
    sin = origen(cuerpo, cabeza, pared, HOLGURA, sonda=False)

    print("   %-18s con sonda y=%.2f   CONTROL B (la cabeza) y=%.2f  pared "
          "desde %.2f" % (nombre, con, sin, pared))

    chequear(con + HOLGURA < pared or con == cuerpo,
             "con sonda la calavera nace dentro de la piedra en el caso '%s'"
             % nombre)

chequear(origen(0.0, 0.33, 99.0, HOLGURA) > 0.3,
         "en campo abierto tendria que salir de la cabeza igual que antes")

sin_sonda = origen(0.0, 0.33, 0.20, HOLGURA, sonda=False)
print("   CONTROL B pegado a la pared: y=%.2f con la piedra desde 0.20 -> "
      "tiene que fallar" % sin_sonda)
chequear(sin_sonda + HOLGURA >= 0.20,
         "CONTROL B NO FALLO: usar la cabeza a secas tendria que nacer "
         "dentro de la piedra")

# Y la forma.
chequear('SkullLaunchOrigin()' in ESQUELETO, "falta `SkullLaunchOrigin`")
chequear('SunNinjaTargets.ObstacleMask' in ESQUELETO,
         "no mide contra la capa de obstaculos compartida: estaria "
         "inventando un segundo criterio de 'esto es pared'")

print("   sale de la cabeza, y baja si ahi hay piedra   OK")


# ====================================================================
# 6. Sigue saliendo de a una
# ====================================================================
print("")
print("-" * 74)
print("5. La tanda")

tanda = re.search(r'private IEnumerator SkullVolleyRoutine\(\)\s*\{(.*?)\n    \}',
                  ESQUELETO, re.S)
chequear(tanda is not None, "`SkullVolleyRoutine` no existe")

if tanda:
    cuerpo = tanda.group(1)
    chequear('WaitForSeconds' in cuerpo,
             "las calaveras volvieron a salir todas en el mismo cuadro")
    chequear('CurrentHealth <= 0) yield break' in cuerpo,
             "la tanda no se corta si matan al esqueleto en el medio")
    chequear('360f / skulls' in cuerpo,
             "se perdio el reparto en 360 grados")

# Nace erguida y se orienta sola: eso vive en el proyectil.
chequear('transform.rotation = Quaternion.identity;' in PROYECTIL,
         "la calavera ya no nace erguida")
chequear('Quaternion.Slerp' in PROYECTIL,
         "la calavera ya no se orienta suavemente hacia su rumbo")

print("   de a una, en 360 grados, y se corta si lo matan   OK")


# ====================================================================
# 6. El hacha que cruza el mapa (P08)
# ====================================================================
print("")
print("-" * 74)
print("6. El hacha voladora durante la camara de muerte")

HACHA = leer('FlyingAxesAbility.cs')
ESCENA = io.open(os.path.join(RAIZ, 'Assets', 'Scenes', 'SampleScene.unity'),
                 encoding='utf-8', errors='replace').read()

chequear('origin.y - lowLeft.y + margin' in HACHA,
         "el hacha no estira su caida hasta el borde inferior del mapa: "
         "desapareceria en el aire durante la cinematica de muerte")
chequear('cam.orthographicSize * 3f' in HACHA,
         "el margen no sale del tamanio de la camara")
chequear('LavaTerrain.Walls' in HACHA,
         "los limites no salen del Tilemap")

# ------------------------------------------------------------------
# LO QUE EL PLAN PEDIA COMPROBAR: "evitar proyectiles eternos si salen
# lateralmente". No se da por hecho ni que haga falta ni que no: se mide
# cuanto recorre el hacha de costado con los numeros REALES de la escena, y
# eso decide si el limite lateral sirve para algo.
# ------------------------------------------------------------------


def leer_float(fuente, campo):
    m = re.search(campo + r': ([\d.]+)', fuente)
    if m is None:
        fallos.append('no se pudo leer ' + campo)
        return 0.0
    return float(m.group(1))


G = leer_float(ESCENA, 'gravity')
VX = leer_float(ESCENA, 'maxLaunchHorizontalSpeed')
VY = leer_float(ESCENA, 'maxLaunchVerticalSpeed')

print("   gravedad %.1f, velocidad horizontal hasta %.1f, vertical hasta %.1f"
      % (G, VX, VY))

chequear(G > 0.1,
         "sin gravedad el hacha no baja nunca: AHI si haria falta un "
         "limite lateral, porque el vuelo dejaria de estar acotado")

# El margen de camara mas chico que el codigo puede usar (orthoSize 8 x 3).
MARGEN_MINIMO = 24.0

for caida in (9.0, 40.0, 100.0):
    t = (VY + math.sqrt(VY * VY + 2 * G * caida)) / G
    lado = VX * t

    print("      caida de %5.0f u -> %.2f s de vuelo, %.1f u de costado"
          % (caida, t, lado))

    chequear(t < 10.0,
             "una caida de %.0f u deja al hacha %.1f s en el aire" % (caida, t))

# POR QUE EL LIMITE LATERAL HACE FALTA, y es lo que decide que no sea codigo
# muerto: en el piso mas alto el hacha recorre de costado MAS que el margen de
# camara, asi que lanzada desde el borde del mapa hacia afuera se sale de la
# zona jugable y sigue viva. Si algun dia estos numeros cambian y deja de
# llegar, esta comprobacion avisa que el limite paso a ser codigo que no corre.
alcance_maximo = VX * (VY + math.sqrt(VY * VY + 2 * G * 100.0)) / G
print("   de costado llega a %.1f u y el margen de camara es %.0f"
      % (alcance_maximo, MARGEN_MINIMO))

chequear(alcance_maximo > MARGEN_MINIMO,
         "el hacha ya no llega al margen de camara (%.1f de %.0f): el limite "
         "lateral paso a ser codigo que no puede dispararse"
         % (alcance_maximo, MARGEN_MINIMO))

chequear('leftLimit' in HACHA and 'rightLimit' in HACHA,
         "no hay limite lateral, y la medida de arriba dice que el hacha "
         "llega a salirse de la zona jugable")
chequear('pos.x < leftLimit || pos.x > rightLimit' in HACHA,
         "el limite lateral existe pero no corta el vuelo")

# Y sigue golpeando durante todo el recorrido, sin repetir victima.
chequear('CheckHits(pos, alreadyHit' in HACHA,
         "dejo de revisar impactos durante el vuelo")

print("   llega hasta abajo del mapa, y la parabola acota el vuelo   OK")

print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - los huevos se reparten por todo el mapa y las calaveras")
print("salen de la cabeza sin nacer dentro de la piedra")
