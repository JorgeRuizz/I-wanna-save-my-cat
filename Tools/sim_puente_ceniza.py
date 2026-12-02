# -*- coding: utf-8 -*-
"""
El Puente de Ceniza (minijuego 2) despues de quitarle el reloj y los
checkpoints: `AshBridgeMiniGame` + `AshBridgeTileFactory`.

QUE CAMBIO Y POR QUE
  - SIN CHECKPOINTS. No habia ninguno implementado; solo quedaba un sprite
    muerto en la fabrica. Un punto de retorno intermedio le quitaria al
    minijuego lo unico que lo define.
  - SIN RELOJ. El puente ya es el reloj: cada losa pisada se hunde sola, asi
    que demorarse se castiga con el suelo. Un cronometro encima seria una
    segunda cuenta atras compitiendo con la que el jugador mira.
  - CAER BORRA LAS CIFRAS. Antes se conservaban, y eso vaciaba el juego:
    bastaba tirarse al vacio tres veces para juntarlas de a una sin memorizar
    nada. Ahora hacen falta las tres en una sola pasada.
  - LOSAS VARIADAS. Habia UN dibujo de grieta cacheado y puesto en todas: un
    sello estampado veinte veces.

QUE COMPRUEBA
  1. Que las cifras se reinicien al caer, y que juntar las tres exija una
     pasada limpia.
  2. Que sin reloj no exista forma de perder por tiempo, y que los INTENTOS
     si avancen (antes, al quitar el reloj, el contador quedaba muerto).
  3. Que la oferta de bajar dificultad siga saliendo cada diez caidas.
  4. Que el dibujo de rotura de una celda sea SIEMPRE el mismo, y que celdas
     vecinas casi nunca compartan dibujo.

Los controles usan el comportamiento viejo y tienen que fallar.
"""

import sys

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def chequear_control(ok, msg):
    if not ok:
        fallos.append("CONTROL SIN DIENTES: " + msg)


HELP_EVERY = 10
VARIANTS = 6

print("=" * 74)
print("El Puente de Ceniza")
print("=" * 74)

# ===================================================================
# 1 y 2. Las cifras, las caidas y los intentos.
# ===================================================================


class Puente(object):
    """`conserva` es el comportamiento VIEJO: las cifras sobrevivian a la
    caida."""

    def __init__(self, conserva=False, con_reloj=False):
        self.conserva = conserva
        self.con_reloj = con_reloj
        self.digitos = 0          # mascara de 3 bits
        self.caidas = 0
        self.intentos_fallidos = 0
        self.ofrecio_ayuda = 0
        self.perdio_por_tiempo = False

    def recoger(self, i):
        self.digitos |= (1 << i)

    @property
    def cuantas(self):
        return bin(self.digitos).count('1')

    def caer(self):
        self.caidas += 1

        if not self.conserva:
            self.digitos = 0

        # `MiniGameAttempts.RegisterFailure`
        self.intentos_fallidos += 1
        if self.intentos_fallidos % HELP_EVERY == 0:
            self.ofrecio_ayuda += 1

    def correr_reloj(self, segundos, limite):
        if self.con_reloj and segundos >= limite:
            self.perdio_por_tiempo = True


# 1. Caer borra lo juntado.
p = Puente()
p.recoger(0)
p.recoger(1)
chequear(p.cuantas == 2, "no se registraron las dos cifras")

p.caer()
chequear(p.cuantas == 0,
         "tras caer quedaron %d cifras: la lava tiene que borrarlas" % p.cuantas)

print("")
print("   dos cifras juntadas, una caida, quedan %d   OK" % p.cuantas)

# Y la unica forma de tener las tres es una pasada sin caerse.
p = Puente()
for i in (0, 1):
    p.recoger(i)
p.caer()
for i in (0, 1, 2):
    p.recoger(i)

chequear(p.cuantas == 3, "una pasada limpia no junto las tres")
print("   solo una pasada limpia junta las tres   OK")

# El control: conservandolas, se juntan de a una tirandose al vacio.
c = Puente(conserva=True)
c.recoger(0)
c.caer()
c.recoger(1)
c.caer()
c.recoger(2)

chequear_control(c.cuantas == 3,
                 "conservandolas, tendria que poder juntar las tres en tres "
                 "caidas separadas sin memorizar nada")

print("   conservandolas se juntaban de a una en %d caidas   OK (control)" % c.caidas)

# 2. Sin reloj no se pierde por tiempo, pero los intentos avanzan.
p = Puente()
for _ in range(100):
    p.correr_reloj(9999, 180)

chequear(not p.perdio_por_tiempo, "todavia se pierde por tiempo")

p.caer()
p.caer()
chequear(p.intentos_fallidos == 2,
         "las caidas no cuentan como intentos: el contador quedo muerto (%d)"
         % p.intentos_fallidos)

print("   sin reloj no se pierde por tiempo, y las caidas si cuentan   OK")

# El control: el contador sin disparador, que es como quedaba al quitar el
# reloj sin reconectar nada.
class PuenteSinDisparador(Puente):
    def caer(self):
        self.caidas += 1
        self.digitos = 0
        # ...y nadie llama a RegisterFailure.


c = PuenteSinDisparador()
for _ in range(25):
    c.caer()

chequear_control(c.intentos_fallidos == 0,
                 "sin reconectar el disparador, el contador de intentos "
                 "tendria que quedarse en cero para siempre")

print("   sin reconectarlo, 25 caidas dejaban el contador en %d   OK (control)"
      % c.intentos_fallidos)

# 3. La ayuda, cada diez.
p = Puente()
for _ in range(35):
    p.caer()

chequear(p.ofrecio_ayuda == 3,
         "en 35 caidas se ofrecio ayuda %d veces, deberian ser 3" % p.ofrecio_ayuda)

print("   en 35 caidas se ofrecio bajar la dificultad 3 veces   OK")

# ===================================================================
# 4. Los dibujos de rotura.
# ===================================================================
print("")
print("-" * 74)
print("Las losas que se rompen")


def variante(x, y):
    """`AshBridgeTileFactory.VariantFor`."""
    h = (x * 73856093) ^ (y * 19349663)

    # Mathf.Abs sobre un int de 32 bits con signo.
    h = h & 0xFFFFFFFF
    if h >= 0x80000000:
        h -= 0x100000000

    return abs(h) % VARIANTS


# Estable: la misma celda siempre da el mismo dibujo.
for (x, y) in [(0, 0), (3, 7), (-4, 12), (19, -2)]:
    a = variante(x, y)
    for _ in range(50):
        chequear(variante(x, y) == a,
                 "la celda (%d,%d) cambio de dibujo entre consultas" % (x, y))

print("")
print("   el dibujo de una celda no cambia entre consultas   OK")

# Y los seis se usan de verdad.
usados = set()
for x in range(-20, 20):
    for y in range(-20, 20):
        usados.add(variante(x, y))

chequear(len(usados) == VARIANTS,
         "de %d dibujos solo se usan %d" % (VARIANTS, len(usados)))

print("   los %d dibujos aparecen en el tablero   OK" % len(usados))

# Vecinas distintas: es donde mas se nota la repeticion.
iguales = 0
total = 0
for x in range(-20, 20):
    for y in range(-20, 20):
        v = variante(x, y)
        for dx, dy in ((1, 0), (0, 1), (1, 1), (1, -1)):
            total += 1
            if variante(x + dx, y + dy) == v:
                iguales += 1

razon = iguales / float(total)
print("   vecinas con el mismo dibujo: %.1f%%  (al azar seria %.1f%%)"
      % (razon * 100, 100.0 / VARIANTS))

chequear(razon < 0.25,
         "el %.1f%% de las losas vecinas comparten dibujo: se va a ver el patron"
         % (razon * 100))

# EL CONTROL, DE VERDAD. El `chequear_control(True, "")` que puse primero no
# era un control: una condicion fija no puede fallar, asi que no probaba nada.
# Esto mide el comportamiento viejo —un unico dibujo para todas— y exige que
# salga peor.
def variante_unica(x, y):
    return 0


iguales_control = 0
for x in range(-20, 20):
    for y in range(-20, 20):
        v = variante_unica(x, y)
        for dx, dy in ((1, 0), (0, 1), (1, 1), (1, -1)):
            if variante_unica(x + dx, y + dy) == v:
                iguales_control += 1

razon_control = iguales_control / float(total)

chequear_control(razon_control > razon * 2,
                 "con un solo dibujo las vecinas tendrian que coincidir mucho "
                 "mas que ahora (%.1f%% contra %.1f%%)"
                 % (razon_control * 100, razon * 100))

print("   con un solo dibujo coincidian el %.0f%% de las vecinas   OK (control)"
      % (razon_control * 100))

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - " + f)
    sys.exit(1)

print("TODO OK - una pasada para las tres cifras, sin reloj, y losas variadas")
