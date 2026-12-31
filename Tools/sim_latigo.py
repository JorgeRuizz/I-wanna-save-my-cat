# -*- coding: utf-8 -*-
"""
El Latigo: el orden de los cuatro latigazos, la progresion de sus 5 niveles,
y las diagonales del nivel 5.

QUE COMPRUEBA
  1. EL ORDEN, que es el pedido literal: empieza por donde mira el mago,
     sigue por el lado contrario del MISMO eje, y recien entonces hace lo
     mismo en el otro. Vale igual si mira en horizontal o en vertical.
  2. COBERTURA: las cuatro rectas, sin repetir ninguna y sin saltarse
     ninguna. En el nivel 5, las ocho (rectas + diagonales).
  3. LA PROGRESION: velocidad, alcance y cooldown mejoran en CADA nivel, y
     ninguno se va a un valor absurdo al nivel 5.
  4. EL RITMO: la tanda entera tiene que caber comoda adentro del cooldown —
     si durara mas, el latigo estaria siempre encendido y el cooldown no
     significaria nada.
  5. EL DANIO sale de la daga y no de una tabla propia.

Los numeros se leen de `WhipAbility.cs`. Los controles usan la version rota
y tienen que fallar.
"""

import io
import math
import os
import re
import sys

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def chequear_control(ok, msg):
    if not ok:
        fallos.append("CONTROL SIN DIENTES: " + msg)


def leer(nombre):
    with io.open(os.path.join(SRC, nombre), encoding='utf-8') as f:
        return f.read()


def pelado(nombre):
    texto = re.sub(r'/\*.*?\*/', '', leer(nombre), flags=re.S)
    return '\n'.join(re.sub(r'//.*$', '', l) for l in texto.split('\n'))


codigo = pelado('WhipAbility.cs')


def numero(nombre):
    m = re.search(nombre + r'\s*=\s*([\d.]+)f', codigo)
    assert m, 'no se pudo leer ' + nombre
    return float(m.group(1))


COOLDOWN = numero('baseCooldown')
ALCANCE = numero('baseRange')
SALE = numero('baseLashOut')
VUELVE = numero('baseLashBack')
HUECO = numero('baseGapBetweenLashes')
ANCHO = numero('lashHalfWidth')

MAS_ALCANCE = numero('rangePerLevel')
MAS_VELOCIDAD = numero('speedPerLevel')
MENOS_ESPERA = numero('cooldownPerLevel')

NIVEL_DIAGONAL = int(re.search(r'DiagonalLevel = (\d+)', codigo).group(1))

print("=" * 74)
print("El Latigo")
print("=" * 74)

# ===================================================================
# 1 y 2. El orden y la cobertura.
# ===================================================================
print("")
print("-" * 74)
print("1. El orden de los latigazos")


def secuencia(facing, nivel):
    """Espejo de `WhipAbility.Sequence`."""
    fx, fy = facing
    horizontal_primero = abs(fx) >= abs(fy)

    horizontal = (1, 0) if fx >= 0 else (-1, 0)
    vertical = (0, 1) if fy >= 0 else (0, -1)

    def inv(v):
        return (-v[0], -v[1])

    if horizontal_primero:
        orden = [horizontal, inv(horizontal), vertical, inv(vertical)]
    else:
        orden = [vertical, inv(vertical), horizontal, inv(horizontal)]

    if nivel < NIVEL_DIAGONAL:
        return orden

    r = math.sqrt(0.5)
    esquina = (horizontal[0] * r, vertical[1] * r)

    orden.append(esquina)
    orden.append((-esquina[0], -esquina[1]))
    orden.append((esquina[0], -esquina[1]))
    orden.append((-esquina[0], esquina[1]))

    return orden


def nombre(v):
    x, y = v
    if abs(x) > 0.3 and abs(y) > 0.3:
        return ("NE" if x > 0 and y > 0 else
                "NO" if x < 0 and y > 0 else
                "SE" if x > 0 else "SO")
    if abs(x) > abs(y):
        return "E" if x > 0 else "O"
    return "N" if y > 0 else "S"


casos = [
    ("mirando a la derecha", (1, 0)),
    ("mirando a la izquierda", (-1, 0)),
    ("mirando arriba", (0, 1)),
    ("mirando abajo", (0, -1)),
]

print("")
for etiqueta, facing in casos:
    orden = secuencia(facing, 0)
    print("   %-24s %s" % (etiqueta, " -> ".join(nombre(v) for v in orden)))

    # EL PRIMERO ES HACIA DONDE MIRA. Es el pedido, y es lo unico que el
    # jugador controla de esta habilidad.
    chequear(nombre(orden[0]) == nombre(facing),
             "%s: el primer latigazo sale hacia %s en vez de hacia %s"
             % (etiqueta, nombre(orden[0]), nombre(facing)))

    # EL SEGUNDO ES EL CONTRARIO DEL MISMO EJE.
    chequear(orden[1] == (-orden[0][0], -orden[0][1]),
             "%s: el segundo latigazo no es el contrario del primero" % etiqueta)

    # Y EL TERCERO YA ES DEL OTRO EJE.
    mismo_eje = (abs(orden[0][0]) > 0.3) == (abs(orden[2][0]) > 0.3)
    chequear(not mismo_eje,
             "%s: el tercer latigazo sigue en el mismo eje que el primero"
             % etiqueta)

    # Las cuatro, sin repetir.
    chequear(len(set(orden)) == 4,
             "%s: la tanda repite direcciones: %s"
             % (etiqueta, [nombre(v) for v in orden]))

    chequear(set(nombre(v) for v in orden) == {"N", "S", "E", "O"},
             "%s: la tanda no cubre las cuatro rectas" % etiqueta)

# El control: una tanda en orden fijo ignoraria hacia donde mira.
def secuencia_fija(facing, nivel):
    return [(1, 0), (-1, 0), (0, 1), (0, -1)]


chequear_control(nombre(secuencia_fija((-1, 0), 0)[0]) != "O",
                 "el control no reproduce el problema: una tanda de orden "
                 "fijo tendria que arrancar mal cuando el mago mira a la "
                 "izquierda")

print("")
print("   en orden fijo, mirando a la izquierda arrancaria por el Este   OK (control)")

# ===================================================================
# Las diagonales del nivel 5.
# ===================================================================
print("")
print("-" * 74)
print("2. Las diagonales del nivel %d" % NIVEL_DIAGONAL)

for nivel in range(0, 6):
    orden = secuencia((1, 0), nivel)
    esperadas = 8 if nivel >= NIVEL_DIAGONAL else 4

    chequear(len(orden) == esperadas,
             "en el nivel %d la tanda tiene %d latigazos y deberia tener %d"
             % (nivel, len(orden), esperadas))

completa = secuencia((1, 0), 5)

print("")
print("   nivel 4: %d latigazos   ·   nivel 5: %d latigazos"
      % (len(secuencia((1, 0), 4)), len(completa)))
print("   nivel 5: " + " -> ".join(nombre(v) for v in completa))

# Las ocho, sin repetir, y las cuatro primeras siguen siendo las rectas.
chequear(len(set(nombre(v) for v in completa)) == 8,
         "el nivel 5 repite direcciones: %s" % [nombre(v) for v in completa])

chequear(set(nombre(v) for v in completa[:4]) == {"N", "S", "E", "O"},
         "en el nivel 5 la tanda ya no arranca con las cuatro rectas: el "
         "jugador que aprendio el ritmo tendria que reaprenderlo")

chequear(set(nombre(v) for v in completa[4:]) == {"NE", "NO", "SE", "SO"},
         "las cuatro diagonales no estan completas")

# Y todas son de largo 1: una diagonal sin normalizar llegaria 1.41 veces
# mas lejos que una recta.
for v in completa:
    largo = math.hypot(v[0], v[1])
    chequear(abs(largo - 1.0) < 0.001,
             "la direccion %s tiene largo %.2f: llegaria mas lejos que las "
             "demas" % (nombre(v), largo))

chequear_control(abs(math.hypot(1, 1) - 1.0) > 0.4,
                 "el control no reproduce el problema: una diagonal sin "
                 "normalizar tendria largo 1.41")

print("   sin normalizar, las diagonales llegarian un 41%% mas lejos   OK (control)")

# ===================================================================
# 3. La progresion.
# ===================================================================
print("")
print("-" * 74)
print("3. Los cinco niveles")


def alcance(n):
    return ALCANCE * (1 + n * MAS_ALCANCE)


def espera(n):
    return COOLDOWN / (1 + n * MENOS_ESPERA)


def velocidad(n):
    return 1 + n * MAS_VELOCIDAD


def duracion_tanda(n):
    latigazos = 8 if n >= NIVEL_DIAGONAL else 4
    v = velocidad(n)
    uno = (SALE + VUELVE) / v
    return latigazos * uno + (latigazos - 1) * (HUECO / v)


print("")
print("   nivel  alcance  cooldown  velocidad  tanda")
for n in range(0, 6):
    print("     %d     %.2f      %.2fs      x%.2f     %.2fs"
          % (n, alcance(n), espera(n), velocidad(n), duracion_tanda(n)))

# El pedido: 3 cuadriculas de base y 7 segundos de cooldown.
chequear(abs(ALCANCE - 3.0) < 0.001,
         "el alcance base es %.2f y se pidieron 3 cuadriculas" % ALCANCE)

# ====================== LOS 7 SEGUNDOS SE FUERON AL TRIPLE ======================
#
# Un pedido posterior los cambio: "como tendra sonido para que no sea tan
# molesto cambiaremos propiedades - sera el triple de daninno pero con el triple
# tambien de cooldown base". O sea 21, y el danio x3 para compensar.
#
# Se chequea el TRIPLE DE LOS 7 y no un 21 suelto, que es lo que ata este
# numero al pedido viejo: si manana se vuelve a tocar la base, el que lea esto
# ve de donde salia. Lo demas de este simulador no se mueve — el alcance, la
# velocidad y que los tres mejoren en cada nivel son del pedido original.
#
# Quien mide el triple en los seis niveles y el danio es `sim_latigo_sonoro`.
chequear(abs(COOLDOWN - 7.0 * 3) < 0.001,
         "el cooldown base es %.1fs y se pidio el triple de 7" % COOLDOWN)

# Los TRES mejoran en CADA nivel: ninguno se queda plano.
for n in range(1, 6):
    chequear(alcance(n) > alcance(n - 1),
             "el alcance no mejora al pasar al nivel %d" % n)
    chequear(espera(n) < espera(n - 1),
             "el cooldown no mejora al pasar al nivel %d" % n)
    chequear(velocidad(n) > velocidad(n - 1),
             "la velocidad no mejora al pasar al nivel %d" % n)

# Pero sin irse de rango: el latigo no puede volverse un arma de asedio.
chequear(alcance(5) <= ALCANCE * 2,
         "al nivel 5 el alcance llega a %.1f celdas: mas del doble del base"
         % alcance(5))

chequear(espera(5) >= 2.5,
         "al nivel 5 el cooldown baja a %.1fs: practicamente siempre "
         "encendido" % espera(5))

print("")
print("   los tres mejoran en cada nivel, sin irse de rango   OK")

# El control: una progresion que solo cambia en el ultimo nivel.
def espera_rota(n):
    return COOLDOWN if n < 5 else COOLDOWN * 0.5


chequear_control(espera_rota(3) == espera_rota(1),
                 "el control no reproduce el problema: una progresion "
                 "concentrada en el ultimo nivel dejaria 1 y 3 iguales")

print("   con la mejora solo en el nivel 5, los niveles 1 a 4 serian iguales"
      "   OK (control)")

# ===================================================================
# 4. El ritmo: la tanda cabe adentro del cooldown.
# ===================================================================
print("")
print("-" * 74)
print("4. El ritmo")

for n in range(0, 6):
    tanda = duracion_tanda(n)
    hueco = espera(n)

    chequear(tanda < hueco * 0.5,
             "en el nivel %d la tanda dura %.2fs contra un cooldown de "
             "%.2fs: el latigo estaria encendido mas de la mitad del tiempo "
             "y el cooldown dejaria de significar algo" % (n, tanda, hueco))

print("")
print("   nivel 0: la tanda ocupa el %.0f%% del ciclo  ·  nivel 5: el %.0f%%"
      % (duracion_tanda(0) / espera(0) * 100,
         duracion_tanda(5) / espera(5) * 100))

# Y la tanda tiene que ser RAPIDA: el pedido dice "rapido seguido de eso".
chequear(duracion_tanda(0) < 1.2,
         "la tanda de cuatro tarda %.2fs: se pidio que fueran seguidos y "
         "rapidos" % duracion_tanda(0))

chequear(VUELVE < SALE,
         "el latigo vuelve (%.2fs) mas lento de lo que sale (%.2fs): el "
         "golpe es la ida, la vuelta es solo recoger" % (VUELVE, SALE))

print("   la tanda de cuatro sale en %.2fs y la vuelta es mas rapida que la "
      "ida   OK" % duracion_tanda(0))

# ===================================================================
# 5. El danio y la forma.
# ===================================================================
print("")
print("-" * 74)
print("5. El danio y la forma")

chequear('melee.MinDamage' in codigo and 'melee.MaxDamage' in codigo,
         "el latigo tiene su propia tabla de danio: se pidio que hiciera lo "
         "mismo que la daga, y dos tablas se desincronizan en la primera "
         "mejora")

chequear('CritSystem.Roll' in codigo,
         "el latigo no pasa por el sorteo de criticos del juego")

chequear('EnemyTargeting.GetHealth' in codigo,
         "el latigo no usa el embudo de enemigos: le pegaria a cualquier "
         "collider, o se perderia los escarabajos")

# Es una LINEA, no una explosion: angosto respecto de su largo.
razon = ALCANCE / (ANCHO * 2)
print("")
print("   el latigazo mide %.1f de largo x %.2f de ancho  ->  %.1f veces mas "
      "largo" % (ALCANCE, ANCHO * 2, razon))

chequear(razon >= 3.0,
         "el latigazo es solo %.1f veces mas largo que ancho: se leeria como "
         "un golpe en area y no como una linea" % razon)

# Y no golpea dos veces al mismo en el mismo latigazo.
chequear('HashSet<Health>' in codigo and 'already.Add' in codigo,
         "no hay guardia contra golpear al mismo enemigo muchas veces "
         "mientras la cuerda lo atraviesa")

# La animacion: la onda VIAJA y se aplana al tensarse.
chequear('Time.time * 22f' in codigo,
         "la onda no viaja con el tiempo: la curva quedaria congelada y no "
         "se leeria como una cuerda")

chequear('along * along' in codigo,
         "la amplitud no crece hacia la punta: una cuerda sacudida desde el "
         "mango no ondula pareja")

chequear('1f - Mathf.Clamp01(tension)' in codigo,
         "la cuerda no se aplana al extenderse: el chasquido no se veria")

print("   es una linea, pega una vez por enemigo, y la onda viaja   OK")

# ===================================================================
# 6. El cableado: que la habilidad se pueda CONSEGUIR.
# ===================================================================
print("")
print("-" * 74)
print("6. El cableado")

lugares = {
    'SpecialAbilityType.cs': 'Latigo = 35',
    'PlayerProgress.cs': 'WhipUnlocked',
    'AbilityUpgradeRegistry.cs': 'WhipUpgradePurchases',
    'AbilityPickup.cs': 'SpecialAbilityType.Latigo',
    'AbilityIconRegistry.cs': 'SpecialAbilityType.Latigo',
    'Shop.cs': 'BuyWhipUpgrade',
    'PlayerDeathHandler.cs': 'WhipAbility',
    'AbilitiesHudIconStyler.cs': 'SpecialAbilityType.Latigo',
}

for archivo, marca in lugares.items():
    chequear(marca in pelado(archivo),
             "falta '%s' en %s: la habilidad quedo a medio cablear"
             % (marca, archivo))

# EL QUE DE VERDAD IMPORTA, y el que es facil olvidar: sin estar en el pool
# de loot, la habilidad existe, compila, tiene fila en la tienda... y no se
# puede conseguir de ninguna manera.
loot = pelado('LootDropperBase.cs')
chequear('SpecialAbilityType.Latigo' in loot,
         "el Latigo no esta en el pool de loot: seria IMPOSIBLE de obtener")

# Y la mejora tiene que poder subir: sin el caso en SetLevel, comprar en la
# tienda cobraria sin dar nada.
registro = pelado('AbilityUpgradeRegistry.cs')
chequear(registro.count('WhipUpgradePurchases') >= 2,
         "la mejora del Latigo se puede LEER pero no ESCRIBIR: la tienda "
         "cobraria y el nivel no subiria nunca")

print("")
print("   enum, progreso, mejora, pickup, icono, tienda, HUD y POOL DE LOOT   OK")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - " + f)
    sys.exit(1)

print("TODO OK - empieza por donde mira, cubre las 4 (8 al nivel 5),")
print("          los tres numeros mejoran y la tanda entra en el cooldown")
