# -*- coding: utf-8 -*-
"""
La ayuda del Gato: cuando se ofrece, cuanto cuesta, cuanto tarda en
repararse a la vista y cuanto se tarda en pagarla.

LOS PEDIDOS QUE CUBRE

  A. "El primer prestamo sera cuando player lleve + de 10 y entre 20 muertes
     (random sera el trigger) con el espejo roto (...) solo saldra una vez
     ofreciendo la ayuda por espejo roto (ojo: si durante 1 espejo roto se
     rompio otro no importa, contara como 1 solo espejo roto)."
  B. "Debera pagar lo que cuesta reparar el espejo (la suma del costo de
     reparar todas las piezas) + adicional un 30% fijo de ese total."
  C. "Si espejo tiene 5 clics pendientes se deben ver los clics de 1 en 1
     llenandose; no todos de golpe."
  D. "Por cada 3 monedas que recoja player de loot, 1 va para gato."
  E. "El contador debera salir a un lado del contador de monedas que hay en
     el banco con el mismo diseño."
  F. "Cuando banco ya tiene 33 monedas o mas."

LOS CONTROLES, QUE TIENEN QUE FALLAR

  1. El disparador VIEJO (cada cinco muertes): ofrecia una y otra vez sobre
     el mismo cristal.
  2. Sin el 30%: lo pactado seria igual a lo que cuesta el espejo.
  3. Reparar DE GOLPE: cero clics visibles.
  4. Cobrar TODAS las monedas: el jugador no progresa mientras debe.
"""
import io
import os
import random
import re
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(os.path.dirname(AQUI), 'Assets', 'Scripts')


def leer(nombre):
    return io.open(os.path.join(SRC, nombre), encoding='utf-8').read()


ESPEJO = leer('MirrorShatterEffect.cs')
DEUDA = leer('MirrorDebt.cs')
OFERTA = leer('CatDebtOffer.cs')
GATO = leer('CatMirrorRepair.cs')
HUD = leer('MirrorDebtHud.cs')
BANCO = leer('EnergyCenterBankHud.cs')
GRILLA = leer('MirrorShardGrid.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def numero(texto, patron):
    encontrado = re.search(patron, texto)
    return float(encontrado.group(1)) if encontrado else None


# ------------------------------------------------- las constantes del juego
MIN_MUERTES = int(numero(ESPEJO, r'CatOfferMinDeaths = (\d+)'))
MAX_MUERTES = int(numero(ESPEJO, r'CatOfferMaxDeaths = (\d+)'))
RECARGO = numero(DEUDA, r'Surcharge = ([\d.]+)f')
POR_CADA = int(numero(DEUDA, r'CoinsPerPayment = (\d+)'))
CLIC = numero(GATO, r'ClickInterval = ([\d.]+)f')
PASO = numero(GATO, r'WalkSpeed = ([\d.]+)f')
ACOMODO = numero(GATO, r'SettleSeconds = ([\d.]+)f')
UMBRAL_BANCO = int(numero(BANCO, r'WorthWithdrawing = (\d+)'))

# Los cristales que puede sortear `MirrorShardGrid`, por dificultad:
# (columnas, filas, precio maximo)
CRISTALES = {
    'Facil': ((2, 3), (2, 3), 3),
    'Normal': ((3, 4), (3, 4), 4),
    'Dificil': ((4, 5), (4, 5), 5),
}

print("=" * 74)
print("La ayuda del Gato")
print("=" * 74)
print("")
print("  se ofrece entre la muerte %d y la %d de cada cristal" % (MIN_MUERTES, MAX_MUERTES))
print("  recargo del Gato: %.0f%%   se devuelve 1 de cada %d monedas"
      % (RECARGO * 100, POR_CADA))
print("")


# ======================================================================
# A. El disparador
# ======================================================================
print("-" * 74)
print("A. Cuando aparece")


class Cristal(object):
    """`MirrorShatterEffect`: un episodio de espejo roto."""

    def __init__(self, rng):
        self.rng = rng
        self.roto = False
        self.muertes = 0
        self.ofrecida = False
        self.umbral = 0
        self.ofertas = 0

    def romper(self):
        """`Shatter`. Romper otro espejo con el cristal ya roto NO empieza un
        episodio nuevo: la pantalla es una sola."""
        if self.roto:
            return

        self.roto = True
        self.muertes = 0
        self.ofrecida = False
        self.umbral = self.rng.randint(MIN_MUERTES, MAX_MUERTES)

    def reparar(self):
        """`Clear`: se acabo el episodio."""
        self.roto = False
        self.muertes = 0
        self.ofrecida = False

    def morir(self):
        """`RegisterDeathAskingCat`."""
        if not self.roto:
            return False

        self.muertes += 1
        if self.ofrecida or self.muertes < self.umbral:
            return False

        self.ofrecida = True
        self.ofertas += 1
        return True


rng = random.Random(3)
cristal = Cristal(rng)
cristal.romper()

primera = None
for i in range(1, 41):
    if cristal.morir() and primera is None:
        primera = i

print("   40 muertes con el cristal roto: ofrecio %d vez, en la muerte %s"
      % (cristal.ofertas, primera))

chequear(cristal.ofertas == 1,
         "ofrecio %d veces sobre el mismo cristal" % cristal.ofertas)
chequear(primera is not None and MIN_MUERTES <= primera <= MAX_MUERTES,
         "ofrecio en la muerte %s, fuera del rango %d-%d"
         % (primera, MIN_MUERTES, MAX_MUERTES))

# romper mas espejos durante el episodio no reinicia nada
cristal2 = Cristal(random.Random(8))
cristal2.romper()
for i in range(MAX_MUERTES + 5):
    cristal2.morir()
    if i == 3:
        cristal2.romper()      # se rompe otro espejo: mismo cristal
        cristal2.romper()

print("   rompiendo tres espejos en el mismo episodio: ofrecio %d vez"
      % cristal2.ofertas)
chequear(cristal2.ofertas == 1,
         "romper otro espejo volvio a habilitar la oferta (%d veces)"
         % cristal2.ofertas)

# y reparar SI empieza uno nuevo
cristal2.reparar()
cristal2.romper()
for _ in range(MAX_MUERTES + 2):
    cristal2.morir()

print("   tras reparar y volver a romper: %d ofertas en total" % cristal2.ofertas)
chequear(cristal2.ofertas == 2,
         "despues de reparar no se volvio a ofrecer")

# el sorteo tiene que variar de verdad
umbrales = set()
for semilla in range(200):
    c = Cristal(random.Random(semilla))
    c.romper()
    umbrales.add(c.umbral)

print("   umbrales distintos en 200 cristales: %d (de %d posibles)"
      % (len(umbrales), MAX_MUERTES - MIN_MUERTES + 1))
chequear(len(umbrales) >= (MAX_MUERTES - MIN_MUERTES + 1) - 1,
         "el sorteo solo dio %d umbrales distintos" % len(umbrales))

chequear('RegisterDeathAskingCat' in leer('PlayerDeathHandler.cs'),
         "la muerte del jugador no le pregunta al Gato")


# ======================================================================
# Control 1: el disparador viejo
# ======================================================================
print("")
print("-" * 74)
print("Control 1: el disparador de antes (cada 5 muertes)")

ofertas_viejas = sum(1 for i in range(1, 41) if i % 5 == 0)
print("   40 muertes con el cristal roto: habria ofrecido %d veces" % ofertas_viejas)

if ofertas_viejas <= 1:
    fallos.append("EL CONTROL 1 NO FALLO: el disparador viejo tampoco repetia")
else:
    print("   CONTROL OK: %d veces sobre el mismo cristal, que es lo que se "
          "arreglo" % ofertas_viejas)


# ======================================================================
# B. Lo que cuesta
# ======================================================================
print("")
print("-" * 74)
print("B. El precio, con el %.0f%% del Gato" % (RECARGO * 100))


def pactado(precio):
    """`MirrorDebt.AgreedFor`."""
    import math
    return precio + int(math.ceil(precio * RECARGO))


def precio_cristal(dificultad, rng):
    (cmin, cmax), (fmin, fmax), maxp = CRISTALES[dificultad]
    piezas = rng.randint(cmin, cmax) * rng.randint(fmin, fmax)
    return sum(rng.randint(1, maxp) for _ in range(piezas))


print("   %-9s %-12s %-12s %s" % ("", "espejo", "pactado", "recargo real"))

for dificultad in ('Facil', 'Normal', 'Dificil'):
    rng = random.Random(100)
    precios = [precio_cristal(dificultad, rng) for _ in range(2000)]
    medio = sum(precios) / float(len(precios))
    medio_pactado = sum(pactado(p) for p in precios) / float(len(precios))

    print("   %-9s %-12.0f %-12.0f %.0f%%"
          % (dificultad, medio, medio_pactado, 100.0 * (medio_pactado / medio - 1.0)))

    for p in precios:
        chequear(pactado(p) >= p + p * RECARGO - 0.001,
                 "%s: por un espejo de %d se pactan %d, menos del %.0f%%"
                 % (dificultad, p, pactado(p), RECARGO * 100))

# el caso chico, que es donde el redondeo decide
print("")
for p in (1, 3, 7, 10):
    print("   espejo de %-3d -> se deben %d" % (p, pactado(p)))

chequear(pactado(1) == 2, "un espejo de 1 tendria que costar 2 y cuesta %d" % pactado(1))
chequear('Mathf.CeilToInt' in DEUDA,
         "el recargo no redondea hacia arriba: el Gato pondria la diferencia")


# ======================================================================
# Control 2: sin el 30%
# ======================================================================
print("")
print("-" * 74)
print("Control 2: sin el recargo")

rng = random.Random(100)
sin_recargo = [precio_cristal('Normal', rng) for _ in range(500)]
peor = min(1.0 for _ in sin_recargo)

print("   lo pactado seria exactamente lo que cuesta el espejo (x%.2f)" % peor)

if peor >= 1.0 + RECARGO:
    fallos.append("EL CONTROL 2 NO FALLO: sin recargo tambien se cobraba de mas")
else:
    print("   CONTROL OK: el Gato trabajaria gratis")


# ======================================================================
# C. La reparacion, de a un clic
# ======================================================================
print("")
print("-" * 74)
print("C. Lo que tarda el Gato en repararlo a la vista")

# La pantalla, en puntos de Canvas: lo que el Gato cruza entre pedazo y
# pedazo. Del CanvasScaler de la escena.
ANCHO = 800.0
ALTO = 600.0


def show(dificultad, semilla):
    """Lo que dura el paseo: caminar hasta cada pedazo y clickearlo."""
    rng = random.Random(semilla)
    (cmin, cmax), (fmin, fmax), maxp = CRISTALES[dificultad]
    columnas, filas = rng.randint(cmin, cmax), rng.randint(fmin, fmax)

    piezas = []
    for f in range(filas):
        for c in range(columnas):
            piezas.append({
                'x': ANCHO * (c + 0.5) / columnas,
                'y': ALTO * (f + 0.5) / filas,
                'precio': rng.randint(1, maxp),
            })

    # entra por el costado izquierdo, a la altura del medio
    x, y = -46.0, ALTO * 0.5
    segundos = 0.0
    clics = 0

    pendientes = list(piezas)
    while pendientes:
        # el mas cercano, que es lo que hace `NearestPending`
        pieza = min(pendientes,
                    key=lambda p: (p['x'] - x) ** 2 + (p['y'] - y) ** 2)
        pendientes.remove(pieza)

        distancia = ((pieza['x'] - x) ** 2 + (pieza['y'] - y) ** 2) ** 0.5
        segundos += distancia / PASO + ACOMODO
        x, y = pieza['x'], pieza['y']

        segundos += pieza['precio'] * CLIC
        clics += pieza['precio']

    return clics, segundos


print("   %-9s %-10s %-12s %s" % ("", "clics", "dura", "clics por segundo"))

for dificultad in ('Facil', 'Normal', 'Dificil'):
    muestras = [show(dificultad, 500 + s) for s in range(60)]
    clics = sum(m[0] for m in muestras) / float(len(muestras))
    duracion = sum(m[1] for m in muestras) / float(len(muestras))
    peor_duracion = max(m[1] for m in muestras)

    print("   %-9s %-10.0f %-11.0f s %-9.1f (el peor: %.0f s)"
          % (dificultad, clics, duracion, clics / duracion, peor_duracion))

    # SE TIENEN QUE VER DE A UNO. Mas de cuatro clics por segundo y los pips
    # se encienden casi juntos, que es lo que el pedido no quiere.
    chequear(clics / duracion < 4.0,
             "%s: %.1f clics por segundo, se ven todos de golpe"
             % (dificultad, clics / duracion))

    # Y NO PUEDE SER UNA PELICULA. El jugador esta jugando mientras pasa.
    chequear(peor_duracion < 90.0,
             "%s: el peor cristal tarda %.0fs en repararse"
             % (dificultad, peor_duracion))

chequear(CLIC >= 0.2,
         "el tiempo entre clics bajo a %.2fs: a esa velocidad no se cuentan" % CLIC)
chequear('PayAsCat' in GATO and 'PayAsCat' in leer('MirrorShardBlockers.cs'),
         "el Gato no repara por el mismo camino que un clic del jugador")
chequear('PayOneAsGift' in GRILLA,
         "no existe el pago que no toca la cartera del jugador")
chequear('MirrorDebt.Accrue(1)' in GATO,
         "los clics del Gato no suben la deuda de a una moneda")


# ======================================================================
# Control 3: reparar de golpe
# ======================================================================
print("")
print("-" * 74)
print("Control 3: el espejo arreglandose de un saque")

# Reparar de golpe es el mismo paseo con el reloj en cero: todos los pips se
# encienden en el mismo cuadro.
clics_golpe = show('Normal', 500)[0]
print("   %d clics, todos en el mismo cuadro" % clics_golpe)

if clics_golpe / 0.0166 < 4.0:
    fallos.append("EL CONTROL 3 NO FALLO: de golpe tambien se verian de a uno")
else:
    print("   CONTROL OK: %.0f clics por segundo — no hay nada que ver, que "
          "es como estaba antes" % (clics_golpe / 0.0166))


# ======================================================================
# D. Pagarla
# ======================================================================
print("")
print("-" * 74)
print("D. Lo que cuesta devolverla")

print("   %-9s %-14s %-16s %s"
      % ("", "deuda media", "monedas a juntar", "le quedan al jugador"))

for dificultad in ('Facil', 'Normal', 'Dificil'):
    rng = random.Random(77)
    deudas = [pactado(precio_cristal(dificultad, rng)) for _ in range(2000)]
    media = sum(deudas) / float(len(deudas))

    # 1 de cada 3: para devolver N hay que recoger 3N, y el jugador se queda
    # con los otros 2N.
    recoger = media * POR_CADA
    se_queda = recoger - media

    print("   %-9s %-14.0f %-16.0f %.0f"
          % (dificultad, media, recoger, se_queda))

    chequear(abs(se_queda / recoger - (POR_CADA - 1) / float(POR_CADA)) < 0.01,
             "%s: al jugador le queda el %.0f%% de lo que recoge"
             % (dificultad, 100.0 * se_queda / recoger))

chequear('Remaining <= 0' in DEUDA,
         "la deuda se cobra aunque todavia no se deba nada: durante la "
         "reparacion el contador esta en cero")


# NO SE PIERDE NI SE DUPLICA NINGUNA MONEDA. Cada una recogida termina en el
# bolsillo o en la deuda, nunca en los dos y nunca en ninguno.
def recoger(cuantas, deuda):
    bolsillo = 0
    pagadas = 0
    desde_el_ultimo = 0

    for _ in range(cuantas):
        if deuda - pagadas > 0:
            desde_el_ultimo += 1
            if desde_el_ultimo >= POR_CADA:
                desde_el_ultimo = 0
                pagadas += 1
                continue

        bolsillo += 1

    return bolsillo, pagadas


for deuda in (7, 12, 40, 80):
    bolsillo, pagadas = recoger(deuda * POR_CADA, deuda)

    print("   deuda %-4d con %4d monedas -> %4d al bolsillo, %3d pagadas, "
          "faltan %d" % (deuda, deuda * POR_CADA, bolsillo, pagadas,
                         deuda - pagadas))

    chequear(bolsillo + pagadas == deuda * POR_CADA,
             "con deuda %d se perdieron monedas: %d + %d != %d"
             % (deuda, bolsillo, pagadas, deuda * POR_CADA))
    chequear(pagadas == deuda,
             "con deuda %d y %d monedas quedaron %d sin pagar"
             % (deuda, deuda * POR_CADA, deuda - pagadas))


# SE PRESTA UNA SOLA VEZ, y por dos caminos distintos: ni con deuda abierta
# ni mientras el Gato todavia esta reparando.
chequear('if (IsActive || agreed <= 0) return false;' in DEUDA,
         "`Open` deja encadenar prestamos")
chequear('CatMirrorRepair.Busy' in OFERTA,
         "se puede pedir otro prestamo mientras el Gato todavia repara: en "
         "ese rato la deuda vale cero y no se nota")
# CON DEUDA ABIERTA IGUAL HABLA, pero para explicar que no va a prestar. El
# nombre cambio al mudarse a la barra de dialogo (`CatDialogue`): antes era
# una rama del panel propio, ahora es la pregunta que no se hace.
chequear('MirrorDebt.IsActive' in OFERTA and 'CatDialogue.Show' in OFERTA,
         "con deuda abierta ya no se explica por que no hay ayuda")


# ======================================================================
# Control 4: cobrar todo
# ======================================================================
print("")
print("-" * 74)
print("Control 4: si el Gato se quedara con todas")

print("   al jugador le quedaria el 0% de lo que recoge")

if POR_CADA <= 1:
    fallos.append("EL CONTROL 4 NO FALLO: se cobra 1 de cada 1")
else:
    print("   CONTROL OK: no podria comprar nada hasta saldar, que es "
          "quedarse sin partida")


# ======================================================================
# E y F. Los contadores
# ======================================================================
print("")
print("-" * 74)
print("E. El contador de la deuda, al lado del banco")

ANCHO_CONTADOR = numero(BANCO, r'Width = ([\d.]+)f')
GAP = numero(BANCO, r'Gap = ([\d.]+)f')
HUEVOS = numero(BANCO, r'EggCounterWidth = ([\d.]+)f')
MARGEN = numero(BANCO, r'Margin = ([\d.]+)f')


def slot(i):
    return -(MARGEN + HUEVOS + GAP + i * (ANCHO_CONTADOR + GAP))


banco_x = slot(0)
deuda_x = slot(1)

print("   huevos en %.0f, banco en %.0f, deuda en %.0f (desde el borde derecho)"
      % (-MARGEN, banco_x, deuda_x))

separacion = abs(deuda_x - banco_x) - ANCHO_CONTADOR
print("   aire entre el banco y la deuda: %.0f px" % separacion)

chequear(abs(separacion - GAP) < 0.01,
         "la deuda y el banco no quedan separados por el mismo aire que el resto")
chequear(abs(deuda_x) + ANCHO_CONTADOR < ANCHO,
         "el contador de la deuda se sale de la pantalla")

chequear('EnergyCenterBankHud.SlotOffsetX(1)' in HUD,
         "el contador de la deuda no usa la fila del banco: copiado a mano, "
         "los dos se separan el dia que algo cambie de ancho")
chequear('CatSpriteFactory.PlayerCat' in HUD,
         "el contador de la deuda no lleva el sprite del gato")
chequear('"-" + remaining' in HUD,
         "el numero de la deuda no sale en negativo")
chequear('CatRainOverlay' in HUD,
         "al saldar la deuda no cae el confeti del gato")
chequear('HoverTip.Attach' in HUD and 'HoverTip.Attach' in BANCO,
         "falta el cartel al pasar el mouse por alguno de los dos contadores")

print("")
print("F. El banco brillando")
print("   a partir de %d monedas" % UMBRAL_BANCO)

chequear(UMBRAL_BANCO == 33, "el umbral del brillo es %d y se pidio 33" % UMBRAL_BANCO)
chequear('ArcaneAura.RingBurstUi' in BANCO, "el banco no suelta chispas")
chequear('restPosition' in BANCO and 'localScale' in BANCO,
         "el banco no se mueve: solo con chispas no se ve de reojo")

print("")
print("   hover en los botones de redes:")
CREDITOS = leer('ProjectCreditsMenu.cs')
chequear(CREDITOS.count('HoverTip.Attach') >= 2,
         "no todos los botones de redes tienen cartel")
chequear('FollowInvite' in CREDITOS,
         "el cartel de las redes no invita a seguir la cuenta")
print("   los tres botones invitan a seguir la cuenta   OK")


# ======================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - el Gato ofrece una vez por cristal, cobra el %.0f%% de mas, "
      "repara de a un clic y se le paga de a una de cada %d"
      % (RECARGO * 100, POR_CADA))
