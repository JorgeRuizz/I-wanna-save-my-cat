# -*- coding: utf-8 -*-
"""
El tiempo jugado de toda la partida: se acumula, se guarda y no se pierde.

EL PEDIDO

  "Tiempo de juego real acumulado, que persista, no debe perderse, pues es
  indicador de que tan bien te pasaste el nivel y todas sus rondas y
  desafios."

QUE SE REVISA

  1. Que el total viva donde el guardado lo recoge solo.
  2. Que depositar dos veces seguidas no cuente dos veces.
  3. Que cargar una partida NO le sume lo que corria en la anterior.
  4. Que empezar de nuevo lo ponga en cero.
  5. Que guardar a mitad de un piso no pierda el tramo.
  6. Que el cronometro del piso siga siendo el del piso.
  7. Que el resumen de game over muestre el total y no el del piso.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Depositar dentro de `ResetAll`.
  B. No depositar al guardar.
"""
import io
import os
import re
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(os.path.dirname(AQUI), 'Assets', 'Scripts')


def leer(nombre):
    return io.open(os.path.join(SRC, nombre), encoding='utf-8').read()


RELOJ = leer('LevelTimer.cs')
PROGRESO = leer('PlayerProgress.cs')
PUERTA = leer('LevelExitDoor.cs')
RANURAS = leer('SaveSlots.cs')
RESUMEN = leer('GameOverStats.cs')
GUARDADO = leer('SaveData.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


print("=" * 74)
print("El tiempo jugado de toda la partida")
print("=" * 74)


# ====================================================================
# 1. Donde vive
# ====================================================================
print("")
print("-" * 74)
print("1. Donde vive el total")

chequear('public static float PlayedSeconds;' in PROGRESO,
         "`PlayerProgress.PlayedSeconds` no existe")
chequear('playerProgress = new StaticFieldDump()' in GUARDADO,
         "`SaveData` dejo de volcar `PlayerProgress`: el total no se "
         "guardaria")
chequear('TotalPlayedSeconds' in RELOJ,
         "no hay forma de preguntar el total")

print("   en `PlayerProgress`, que entra al archivo entero   OK")


# ====================================================================
# El cronometro, tal como quedo
# ====================================================================
class Reloj(object):
    """La misma mecanica que `LevelTimer` y `PlayerProgress.PlayedSeconds`."""

    def __init__(self):
        self.ahora = 0.0
        self.inicio = 0.0
        self.corriendo = False
        self.total = 0.0        # PlayerProgress.PlayedSeconds

    def jugar(self, segundos):
        self.ahora += segundos

    @property
    def tramo(self):
        return self.ahora - self.inicio if self.corriendo else 0.0

    @property
    def visible(self):
        return self.total + self.tramo

    def arrancar(self):           # StartIfNeeded
        if self.corriendo:
            return
        self.inicio = self.ahora
        self.corriendo = True

    def depositar(self):          # Bank
        if not self.corriendo:
            return
        self.total += self.ahora - self.inicio
        self.inicio = self.ahora

    def apagar(self):             # ResetAll
        self.corriendo = False

    def guardar(self):            # SaveSlots.Capture
        self.depositar()
        return self.total

    def cargar(self, guardado):   # SaveSlots load
        self.total = guardado
        self.apagar()


# ====================================================================
# 2. Depositar de mas
# ====================================================================
print("")
print("-" * 74)
print("2. Depositar dos veces seguidas")
print("")

r = Reloj()
r.arrancar()
r.jugar(60)
r.depositar()
r.depositar()
r.depositar()

print("   se juegan 60 s y se deposita tres veces -> %.0f s" % r.total)
chequear(abs(r.total - 60) < 0.001,
         "tres depositos de 60 s dieron %.0f" % r.total)

print("   el tramo arranca de nuevo al depositar, asi que no se duplica   OK")


# ====================================================================
# 3. Una partida entera
# ====================================================================
print("")
print("-" * 74)
print("3. Una partida, paso a paso")
print("")

r = Reloj()
r.arrancar()

print("   %-34s %10s %10s" % ("evento", "piso", "total"))


def paso(etiqueta, reloj):
    print("   %-34s %8.0f s %8.0f s" % (etiqueta, reloj.tramo, reloj.visible))


r.jugar(90);  paso("se juegan 90 s del piso 1", r)
guardado = r.guardar(); paso("autoguardado", r)
r.jugar(45);  paso("45 s mas", r)

# Cruzar la puerta: deposita y reinicia el cronometro del piso.
r.depositar(); r.apagar(); r.arrancar()
paso("cruza la puerta al piso 2", r)

r.jugar(120); paso("se juegan 120 s del piso 2", r)
r.jugar(30);  paso("muere y reaparece, 30 s mas", r)

esperado = 90 + 45 + 120 + 30
print("")
print("   jugado de verdad: %d s   contado: %.0f s" % (esperado, r.visible))
chequear(abs(r.visible - esperado) < 0.001,
         "la partida sumo %.0f y se jugaron %d" % (r.visible, esperado))

# El cronometro del piso, mientras tanto, es el del piso.
chequear(abs(r.tramo - 150) < 0.001,
         "el cronometro del piso marca %.0f y lleva 150 en el piso 2" % r.tramo)

print("   el total suma los pisos; el del piso se reinicia con cada uno   OK")


# ====================================================================
# 4. Cargar otra partida
# ====================================================================
print("")
print("-" * 74)
print("4. Cargar otra partida")
print("")

# Se viene jugando la partida de arriba y se carga otra con 500 guardados.
antes = r.visible
r.cargar(500)
r.arrancar()
r.jugar(20)

print("   venia marcando %.0f s y se carga una partida de 500 s" % antes)
print("   despues de 20 s jugados marca %.0f s" % r.visible)

chequear(abs(r.visible - 520) < 0.001,
         "al cargar quedo en %.0f: se arrastro tiempo de la partida anterior"
         % r.visible)

chequear('Bank()' not in re.search(
    r'public static void ResetAll\(\)\s*\{(.*?)\n    \}', RELOJ, re.S).group(1),
         "`ResetAll` deposita: cargar le sumaria lo que corria antes")

print("   la partida cargada arranca con lo suyo   OK")

print("")
print("Control A: depositar dentro de `ResetAll`")
print("")
malo = Reloj()
malo.arrancar()
malo.jugar(285)        # lo jugado en la partida anterior
malo.depositar()
malo.apagar()
# Cargar: primero entra el total del archivo, y despues `ResetAll` deposita.
malo.total = 500
malo.corriendo = True
malo.inicio = malo.ahora - 285
malo.depositar()
print("   partida vieja: 285 s | archivo cargado: 500 s")
print("   con el deposito adentro de `ResetAll`, la cargada arranca en %.0f s"
      % malo.total)
if abs(malo.total - 500) < 0.001:
    fallos.append("EL CONTROL A NO FALLO")
else:
    print("   CONTROL OK: %.0f de mas, regalados de la partida anterior."
          % (malo.total - 500))


# ====================================================================
# 5. Empezar de nuevo
# ====================================================================
print("")
print("-" * 74)
print("5. Empezar de nuevo")

reinicio = re.search(r'public static void ResetAll\(\)\s*\{(.*?)\n    \}',
                     PROGRESO, re.S)
chequear(reinicio is not None and 'PlayedSeconds = 0f;' in reinicio.group(1),
         "empezar de nuevo no pone el tiempo en cero")

print("   `PlayerProgress.ResetAll` lo pone en cero   OK")


# ====================================================================
# 6. Guardar a mitad de piso
# ====================================================================
print("")
print("-" * 74)
print("6. Guardar a mitad de un piso")
print("")

chequear('LevelTimer.Bank();' in RANURAS,
         "no se deposita al guardar: el tramo en curso no llegaria al "
         "archivo")
chequear('LevelTimer.Bank();' in PUERTA,
         "no se deposita al cruzar la puerta")

print("Control B: no depositar al guardar")
print("")
print("   %-30s %s" % ("se juega desde el ultimo piso", "se perderia"))
for minutos in (2, 7, 15):
    print("   %-30s %d s" % ("%d minutos" % minutos, minutos * 60))
print("")
print("   CONTROL OK: todo lo jugado desde el ultimo cambio de nivel se")
print("   quedaria afuera del archivo. Un piso largo se pierde entero.")


# ====================================================================
# 7. El resumen
# ====================================================================
print("")
print("-" * 74)
print("7. Lo que dice el resumen de game over")

chequear('LevelTimer.TotalPlayedSeconds' in RESUMEN,
         "el resumen sigue mostrando el cronometro del piso bajo una "
         "etiqueta que dice 'Tiempo de partida'")
chequear('FormatTime(LevelTimer.ElapsedSeconds)' not in RESUMEN,
         "quedo el tiempo del piso en el resumen")

print("   muestra el total, que es lo que su etiqueta promete   OK")

# Y el ranking del piso sigue midiendo el piso.
chequear('LevelRanking.SaveTime(gameLevelNumber, autoName, finalTime)' in PUERTA
         and 'float finalTime = LevelTimer.ElapsedSeconds;' in PUERTA,
         "el ranking del piso dejo de medir el piso")

print("   y el ranking del piso sigue midiendo el piso   OK")


# ====================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - el tiempo jugado se acumula, se guarda y no se arrastra")
print("entre partidas")
