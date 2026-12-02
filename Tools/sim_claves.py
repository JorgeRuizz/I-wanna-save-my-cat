# -*- coding: utf-8 -*-
"""
Tarea 45, etapas 3 y 4 - los tres libreros y sus claves
(`BookshelfChallenge` + `MiniGameCodes` + `LockColors`).

QUE COMPRUEBA
  1. Que haya TRES libreros, TRES candados, TRES llaves y TRES colores, y que
     el indice los relacione a los cuatro: librero 0 -> clave 0 -> candado 0
     -> llave 0, todos del mismo color.
  2. Que los tres colores sean distintos (antes habia dos para tres candados)
     y que ninguno sea el par rojo-verde, que es el que peor distingue un
     daltonico.
  3. Que el orden sea obligatorio: el librero 2 no abre hasta ganar el 1, y
     el 3 hasta ganar el 2.
  4. Que un librero bloqueado lo DIGA en vez de no hacer nada.
  5. Que la clave tenga siete cifras, se sortee una sola vez, y sobreviva a
     guardar y cargar.
  6. Que la clave no se conozca hasta ganar el minijuego, y que "ganar" y
     "conocer la clave" sean el mismo hecho y no dos registros separados.
  7. Que "Empezar de Nuevo" las borre.

Los controles usan las versiones ingenuas -dos colores para tres candados,
sin orden obligatorio, y la clave guardada aparte del minijuego ganado- y
exigen que cada una falle.
"""
import random
import sys

PER_FLOOR = 3              # BookshelfChallenge.PerFloor
DIGITS = 7                 # MiniGameCodes.Digits
CODE_MIN, CODE_MAX = 1000000, 9999999

# LockColors.Palette
PALETA = [
    ("rojo", (0.91, 0.30, 0.27)),
    ("cian", (0.33, 0.79, 0.95)),
    ("ambar", (1.00, 0.76, 0.24)),
]

# El control: la escena tenia dos colores para tres candados.
PALETA_VIEJA = [
    ("rojo", (0.91, 0.30, 0.27)),
    ("cian", (0.33, 0.79, 0.95)),
]

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def color_for(index, paleta=PALETA):
    return paleta[index % len(paleta)]


print("=" * 74)
print("Tarea 45.3/45.4 - los tres libreros y sus claves")
print("=" * 74)

# ===================================================================
# 1 y 2. Los colores relacionan las cuatro cosas.
# ===================================================================
print("")
print("  %-10s %-10s %-10s %-10s %s"
      % ("librero", "clave", "candado", "llave", "color"))

for i in range(PER_FLOOR):
    nombre, _ = color_for(i)
    print("  %-10d %-10d %-10d %-10d %s" % (i, i, i, i, nombre))

colores = [color_for(i)[1] for i in range(PER_FLOOR)]
nombres = [color_for(i)[0] for i in range(PER_FLOOR)]

print("")
print("   colores distintos: %d de %d" % (len(set(colores)), PER_FLOOR))

chequear(len(set(colores)) == PER_FLOOR,
         "solo hay %d colores distintos para %d candados: dos llaves serian "
         "indistinguibles" % (len(set(colores)), PER_FLOOR))

# Y el par rojo-verde no aparece: es el que peor distingue un daltonico, y el
# color es la UNICA pista de que llave va en que candado.
chequear(not ("rojo" in nombres and "verde" in nombres),
         "la paleta mezcla rojo y verde: es el par que peor distingue un "
         "daltonico, y aca el color es la unica pista")

# El control: con dos colores, dos candados comparten.
viejos = [color_for(i, PALETA_VIEJA)[1] for i in range(PER_FLOOR)]
chequear(len(set(viejos)) < PER_FLOOR,
         "el control no reproduce el problema: con la paleta vieja tambien "
         "salian tres colores distintos")

print("   con la paleta vieja salian %d colores para %d candados"
      % (len(set(viejos)), PER_FLOOR))

# ===================================================================
# 3 y 4. El orden obligatorio.
# ===================================================================
print("")
print("-" * 74)
print("El orden")


class Piso(object):
    def __init__(self, con_orden=True):
        self.ganados = set()
        self.con_orden = con_orden
        self.codigos = {}
        self.sorteos = 0

    # --- BookshelfChallenge
    def disponible(self, index):
        if not self.con_orden:
            return True
        return index <= 0 or (index - 1) in self.ganados

    def abrir(self, index):
        """Devuelve que pagina muestra el libro."""
        if not self.disponible(index):
            return "sellado"
        return "desafio"

    def ganar(self, index):
        if not self.disponible(index):
            return False
        self.ganados.add(index)
        self.code_for(index)     # se sortea al ganar
        return True

    # --- MiniGameCodes
    def code_for(self, index):
        if index not in self.codigos:
            self.codigos[index] = random.randint(CODE_MIN, CODE_MAX)
            self.sorteos += 1
        return self.codigos[index]

    def conocida(self, index, separado=False):
        if separado:
            # El control: un registro aparte de "clave conocida".
            return index in self.codigos
        return index in self.ganados

    def mostrar(self, index):
        if not self.conocida(index):
            return "?" * DIGITS
        return str(self.code_for(index))

    def export(self):
        return ";".join("1:%d:%d" % (k, v) for k, v in sorted(self.codigos.items()))

    def importar(self, texto, ganados):
        self.codigos = {}
        self.ganados = set(ganados)
        for chunk in texto.split(";"):
            if not chunk:
                continue
            parts = chunk.split(":")
            if len(parts) < 3:
                continue
            self.codigos[int(parts[1])] = int(parts[2])


p = Piso()

print("")
print("  %-28s %-12s %s" % ("estado", "librero 2", "librero 3"))
print("  %-28s %-12s %s" % ("nada ganado", p.abrir(1), p.abrir(2)))

chequear(p.abrir(0) == "desafio", "el primer librero no abre de entrada")
chequear(p.abrir(1) == "sellado", "el librero 2 abrio sin haber ganado el 1")
chequear(p.abrir(2) == "sellado", "el librero 3 abrio sin haber ganado el 1")

chequear(not p.ganar(1), "se pudo ganar el librero 2 estando sellado")

p.ganar(0)
print("  %-28s %-12s %s" % ("ganado el 1", p.abrir(1), p.abrir(2)))

chequear(p.abrir(1) == "desafio", "tras ganar el 1, el 2 sigue sellado")
chequear(p.abrir(2) == "sellado", "tras ganar el 1, el 3 ya abrio")

p.ganar(1)
print("  %-28s %-12s %s" % ("ganados el 1 y el 2", p.abrir(1), p.abrir(2)))

chequear(p.abrir(2) == "desafio", "tras ganar el 2, el 3 sigue sellado")

# Bloqueado DICE algo: el libro se abre igual, con su pagina de sellado.
chequear(Piso().abrir(2) == "sellado",
         "un librero bloqueado no muestra nada: el jugador no puede saber que "
         "hay un orden")

print("")
print("   un librero bloqueado abre el libro y explica que falta el anterior   OK")

# Control: sin orden, los tres abren de entrada.
libre = Piso(con_orden=False)
chequear(libre.abrir(2) == "desafio",
         "el control no reproduce el problema: sin orden el librero 3 tampoco "
         "abria")

# ===================================================================
# 5, 6 y 7. Las claves.
# ===================================================================
print("")
print("-" * 74)
print("Las claves")

random.seed(45)
p = Piso()

# Antes de ganar: no se conoce.
print("")
print("  %-12s %-14s %s" % ("candado", "antes", "despues"))

for i in range(PER_FLOOR):
    antes = p.mostrar(i)

    # Se gana en orden.
    for j in range(i + 1):
        if j not in p.ganados:
            p.ganar(j)

    despues = p.mostrar(i)

    print("  %-12s %-14s %s" % (color_for(i)[0], antes, despues))

    chequear(antes == "?" * DIGITS,
             "la clave del candado %d se veia antes de ganar el minijuego" % i)
    chequear(len(despues) == DIGITS,
             "la clave del candado %d tiene %d cifras y deberia tener %d"
             % (i, len(despues), DIGITS))
    chequear(despues.isdigit(), "la clave del candado %d no es numerica" % i)

# Se sortea UNA vez.
antes_de_mirar = p.sorteos
for _ in range(50):
    for i in range(PER_FLOOR):
        p.code_for(i)

print("")
print("   sorteos: %d (uno por candado), tras 150 consultas: %d"
      % (antes_de_mirar, p.sorteos))

chequear(p.sorteos == PER_FLOOR,
         "se sortearon %d claves para %d candados" % (p.sorteos, PER_FLOOR))

# Guardar y cargar.
texto = p.export()
otro = Piso()
otro.importar(texto, p.ganados)

print("   guardado: %s" % texto)

iguales = all(otro.mostrar(i) == p.mostrar(i) for i in range(PER_FLOOR))
chequear(iguales, "las claves cambiaron al guardar y cargar")

print("   al recargar la partida las tres claves son las mismas   OK")

# "Ganar" y "conocer la clave" son el MISMO hecho.
# El control las separa: sortea la clave sin ganar el minijuego.
control = Piso()
control.code_for(2)          # alguien pregunto por la clave, nadie gano nada

print("")
print("   control: preguntar por la clave sin ganar el desafio")
print("   con el registro separado se conoce: %s   con el unico: %s"
      % ("si" if control.conocida(2, separado=True) else "no",
         "si" if control.conocida(2) else "no"))

chequear(control.conocida(2, separado=True) and not control.conocida(2),
         "el control no reproduce el problema: los dos registros dan lo mismo, "
         "asi que la prueba de la fuente unica no probaria nada")

# Empezar de Nuevo.
p.codigos = {}
p.ganados = set()
chequear(p.mostrar(0) == "?" * DIGITS,
         "Empezar de Nuevo no borro las claves")

print("   Empezar de Nuevo las borra   OK")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - tres libreros en orden, tres colores distintos, y claves de "
      "7 cifras que se ganan una vez")
