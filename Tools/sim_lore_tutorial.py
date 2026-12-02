# -*- coding: utf-8 -*-
"""
Tarea 41 apartado 3 - comprueba el lore del tutorial contra los criterios de
aceptacion.

NO ES UNA SIMULACION, ES UNA LECTURA. El apartado 3 no tiene logica que
simular: son textos. Lo que si se puede comprobar a maquina es que digan lo
que el encargo pide y que no digan lo que pide quitar — que es exactamente la
clase de cosa que se rompe sin que nadie se entere, porque un texto que vuelve
a mencionar a la princesa compila igual de bien.

QUE COMPRUEBA
  1. Que no quede NINGUNA referencia a la princesa en todo el proyecto.
  2. Que el tutorial diga que el gato del JUGADOR es el rehen.
  3. Que diga donde esta (el fondo de la torre).
  4. Que explique el recorrido y la eliminacion de la base enemiga.
  5. Que invite a rescatar a los OTROS gatos del camino.
  6. Que el lore que habia que conservar siga ahi: el bucle de las muertes.
  7. Que el guia ya no se presente como el gato del jugador.
"""
import io
import os
import sys

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SCRIPTS = os.path.join(RAIZ, 'Assets', 'Scripts')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def leer(nombre):
    with io.open(os.path.join(SCRIPTS, nombre), encoding='utf-8') as f:
        return f.read()


def todos_los_scripts():
    for nombre in sorted(os.listdir(SCRIPTS)):
        if nombre.endswith('.cs'):
            yield nombre, leer(nombre)


print("=" * 74)
print("Tarea 41.3 - el lore del tutorial")
print("=" * 74)

# ===================================================================
# 1. Ni una princesa.
# ===================================================================
print("")

con_princesa = [n for n, s in todos_los_scripts() if 'rincesa' in s]

print("  archivos que todavia nombran a la princesa: %d" % len(con_princesa))
for n in con_princesa:
    print("    - %s" % n)

chequear(not con_princesa,
         "quedan %d archivos con referencias a la princesa: %s"
         % (len(con_princesa), ", ".join(con_princesa)))

# ===================================================================
# 2 a 7. Lo que el tutorial tiene que decir.
# ===================================================================
tutorial = leer('RooftopTutorial.cs')

# La linea de la mision y la del cierre, que son las dos que cambiaron.
mision = [l for l in tutorial.splitlines() if 'Llegamos.' in l]
cierre = [l for l in tutorial.splitlines() if 'tu entrada' in l]

chequear(len(mision) == 1, "no se encontro la linea de la mision")
chequear(len(cierre) == 1, "no se encontro la linea del cierre")

if not fallos:
    mision, cierre = mision[0], cierre[0]

    print("")
    print("-" * 74)
    print("La linea de la mision")
    print("")
    for parte in mision.split('\\n'):
        print("   " + parte.strip().strip('";'))

    print("")
    print("-" * 74)
    print("La linea del cierre")
    print("")
    for parte in cierre.split('\\n'):
        print("   " + parte.strip().strip('";'))

    texto = mision + cierre

    print("")
    print("-" * 74)
    print("%-52s %s" % ("criterio", "cumple"))

    CRITERIOS = [
        ("el gato del jugador es el rehen",
         'tu gato' in texto.lower()),

        ("se dice donde esta (el fondo de la torre)",
         'fondo' in texto.lower()),

        ("se explica el recorrido piso por piso",
         'piso por piso' in texto.lower()),

        ("se explica eliminar la base enemiga",
         'base' in texto.lower()),

        ("se invita a rescatar a los otros gatos",
         'preso' in texto.lower() and 'suéltalo' in texto.lower()),

        ("se conserva el bucle de las muertes",
         'vuelves' in texto.lower() and 'morir solo cuesta tiempo' in texto.lower()),
    ]

    for nombre, ok in CRITERIOS:
        print("  %-52s %s" % (nombre, "si" if ok else "NO"))
        chequear(ok, "el tutorial no cumple: %s" % nombre)

# ===================================================================
# 7. El guia ya no es el gato del jugador.
# ===================================================================
print("")
print("-" * 74)
print("Quien es el gato guia")

nombre_guia = [l for l in tutorial.splitlines() if 'const string CatName' in l]
chequear(len(nombre_guia) == 1, "no se encontro CatName")

if nombre_guia:
    print("   el guia se presenta como: %s"
          % nombre_guia[0].split('=')[1].strip().strip(';').strip())

    chequear('"Tu gato"' not in nombre_guia[0],
             "el guia sigue presentandose como el gato del jugador, que ahora "
             "es el rehen: el rescate quedaria resuelto antes de empezar")

# Y los comentarios de las otras dos clases que lo describian.
for archivo in ('RooftopArrival.cs', 'TutorialCat.cs'):
    s = leer(archivo)
    chequear('gato del jugador' not in s.lower()
             or 'NO ES EL GATO DEL JUGADOR' in s,
             "%s sigue describiendo al guia como el gato del jugador sin "
             "aclarar lo contrario" % archivo)

print("   los comentarios de RooftopArrival y TutorialCat lo aclaran   OK")

# ===================================================================
# El lore que NO habia que tocar.
# ===================================================================
print("")
print("-" * 74)
print("Lo que habia que conservar")

CONSERVAR = [
    ("la energia y lo que sueltan los enemigos",
     'RooftopTutorial.cs', 'no son monedas: es energía'),
    ("los dados", 'RooftopTutorial.cs', 'los dados'),
    ("la Sombra y las flechas doradas", 'RooftopTutorial.cs', 'La Sombra'),
    ("el Centro abriendo sellos", 'RooftopTutorial.cs', 'sellos que no ceden'),
    ("empujar el Centro con la daga", 'RooftopTutorial.cs', 'clic derecho'),
]

for nombre, archivo, aguja in CONSERVAR:
    presente = aguja.lower() in leer(archivo).lower()
    print("  %-52s %s" % (nombre, "si" if presente else "NO"))
    chequear(presente, "se perdio lore que habia que conservar: %s" % nombre)

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - sin princesa, el gato del jugador es el objetivo, y el resto "
      "del lore sigue en pie")
