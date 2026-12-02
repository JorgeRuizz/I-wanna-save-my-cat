# -*- coding: utf-8 -*-
"""
Tarea 33 - frases contextuales del minijuego 1 (`MiniGamePhrases` +
`AbilityBookBall.FallCause`).

EL PROBLEMA DE FONDO. Caerse a un hueco y reventar por un meteorito terminan
igual —la bola desaparece y vuelve al principio— y los dos llamaban al MISMO
`onFell` sin decir cual habia sido. Sin distinguirlos, cualquier comentario
sobre lo que acababa de pasar seria el mismo para las dos cosas.

QUE COMPRUEBA
  1. Que las cuatro situaciones se distingan y cada una diga lo suyo.
  2. Que "otra vez el mismo hueco" se detecte de verdad: dos caidas en el
     MISMO agujero, y no dos caidas cualesquiera.
  3. Que caer en un hueco distinto NO dispare esa frase.
  4. Que las frases se sorteen y no se repitan seguido.
  5. Que la memoria sea POR SITUACION: una racha de caidas no puede gastar el
     recuerdo de las frases de meteorito.
  6. Que un minijuego sin frases registradas no diga nada, en vez de decir las
     de otro.

Los controles usan las versiones ingenuas -una sola causa para todo, comparar
posiciones en vez de centros de hueco, y una memoria global- y exigen que
cada una falle.
"""
import random
import sys

MEMORY_SIZE = 3

HOLE, SAME_HOLE, METEOR, TIMEOUT = "hueco", "mismo_hueco", "meteorito", "tiempo"

# Los dos grupos de las velas de checkpoint, agregados despues.
CANDLE_REACHED, CANDLE_LIT = "vela_llegue", "vela_encendida"

BANCOS = {
    (0, HOLE): 5,
    (0, SAME_HOLE): 5,
    (0, METEOR): 4,
    (0, TIMEOUT): 4,
    (0, CANDLE_REACHED): 5,
    (0, CANDLE_LIT): 5,
}

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


class Frases(object):
    """`MiniGamePhrases`."""

    def __init__(self, memoria_global=False, por_rechazo=False):
        self.recent = {}
        self.memoria_global = memoria_global
        self.por_rechazo = por_rechazo

    def _bolsa(self, key):
        return "global" if self.memoria_global else key

    def pick(self, game, situation, rng):
        key = (game, situation)
        n = BANCOS.get(key)
        if not n:
            return ""

        bolsa = self.recent.setdefault(self._bolsa(key), [])

        todas = ["%s/%d" % (situation, i) for i in range(n)]

        if self.por_rechazo:
            # El control: sortear al azar y repetir si salia una reciente.
            # Y con el recuerdo FIJO en 3, que es como estaba: con cuatro
            # frases queda UNA sola elegible, y diez tiros al azar la fallan
            # el 6% de las veces.
            for _ in range(10):
                cand = todas[rng.randrange(n)]
                if cand in bolsa:
                    continue
                self._recordar_fijo(bolsa, cand)
                return cand

            cand = todas[rng.randrange(n)]
            self._recordar_fijo(bolsa, cand)
            return cand

        # Se elige ENTRE LAS QUE QUEDAN: la repeticion es imposible por
        # construccion y no solo improbable.
        elegibles = [c for c in todas if c not in bolsa]

        if not elegibles:
            elegibles = [bolsa[0]] if bolsa else [todas[0]]

        cand = elegibles[rng.randrange(len(elegibles))]
        self._recordar(bolsa, cand, n)
        return cand

    def _recordar_fijo(self, bolsa, frase):
        """El recuerdo de la primera version: siempre 3, sin mirar el grupo."""
        bolsa.append(frase)

        while len(bolsa) > MEMORY_SIZE:
            bolsa.pop(0)

    def _recordar(self, bolsa, frase, n):
        bolsa.append(frase)

        # El recuerdo nunca puede tapar el grupo entero: siempre quedan al
        # menos dos candidatas.
        limite = max(1, min(MEMORY_SIZE, n - 2))

        while len(bolsa) > limite:
            bolsa.pop(0)


class Juego(object):
    """`BalanceMiniGame.SayAboutFall`."""

    def __init__(self, con_causa=True, por_centro=True):
        self.last_hole = None
        self.con_causa = con_causa
        self.por_centro = por_centro
        self.dichas = []

    def caer(self, causa, hole_center=None, pos=None):
        if not self.con_causa:
            # El control: una sola causa para todo.
            return HOLE

        if causa == "meteorito":
            return METEOR
        if causa == "tiempo":
            return TIMEOUT

        marca = hole_center if self.por_centro else pos

        same = self.last_hole is not None and marca == self.last_hole
        self.last_hole = marca

        return SAME_HOLE if same else HOLE


print("=" * 74)
print("Tarea 33 - frases contextuales del minijuego 1")
print("=" * 74)

# ===================================================================
# 1. Las cuatro situaciones se distinguen.
# ===================================================================
print("")
print("  %-34s %s" % ("lo que paso", "situacion"))

j = Juego()
EVENTOS = [
    ("cae en el hueco A", "hueco", (3, 4), (3.1, 4.2)),
    ("cae otra vez en el hueco A", "hueco", (3, 4), (2.9, 3.8)),
    ("cae en el hueco B", "hueco", (9, 2), (9.0, 2.1)),
    ("le cae un meteorito", "meteorito", None, None),
    ("se acaba el tiempo", "tiempo", None, None),
]

vistas = []
for desc, causa, centro, pos in EVENTOS:
    sit = j.caer(causa, centro, pos)
    vistas.append(sit)
    print("  %-34s %s" % (desc, sit))

chequear(vistas[0] == HOLE, "la primera caida no fue 'hueco'")
chequear(vistas[1] == SAME_HOLE,
         "caer dos veces en el MISMO hueco no se detecto: dio '%s'" % vistas[1])
chequear(vistas[2] == HOLE,
         "caer en OTRO hueco disparo la frase del mismo hueco")
chequear(vistas[3] == METEOR, "el meteorito no se distinguio de una caida")
chequear(vistas[4] == TIMEOUT, "el fin de tiempo no se distinguio")

chequear(len(set(vistas)) == 4,
         "las cinco cosas dieron solo %d situaciones distintas" % len(set(vistas)))

# ===================================================================
# 2. Comparar centros y no posiciones.
# ===================================================================
print("")
print("-" * 74)
print("El mismo hueco")

# Dos caidas en el mismo hueco, entrando por bordes distintos.
por_centro = Juego(por_centro=True)
por_centro.caer("hueco", (3, 4), (2.6, 3.7))
r_centro = por_centro.caer("hueco", (3, 4), (3.4, 4.3))

por_pos = Juego(por_centro=False)
por_pos.caer("hueco", (3, 4), (2.6, 3.7))
r_pos = por_pos.caer("hueco", (3, 4), (3.4, 4.3))

print("   entrando por dos bordes del MISMO hueco:")
print("   comparando centros: %s    comparando posiciones: %s" % (r_centro, r_pos))

chequear(r_centro == SAME_HOLE,
         "comparando centros no se reconocio el mismo hueco")
chequear(r_pos != SAME_HOLE,
         "el control no reproduce el problema: comparando posiciones tambien "
         "lo reconocio, asi que la prueba no probaria nada")

# ===================================================================
# 3 y 4. El sorteo y la memoria.
# ===================================================================
print("")
print("-" * 74)
print("El sorteo")

rng = random.Random(33)
f = Frases()

seguidas = 0
usadas = set()
anterior = None

for _ in range(4000):
    frase = f.pick(0, HOLE, rng)
    usadas.add(frase)
    if frase == anterior:
        seguidas += 1
    anterior = frase

print("   frases distintas usadas en 'hueco': %d de %d"
      % (len(usadas), BANCOS[(0, HOLE)]))
print("   dos iguales seguidas: %d" % seguidas)

chequear(len(usadas) == BANCOS[(0, HOLE)],
         "solo se usaron %d frases de %d" % (len(usadas), BANCOS[(0, HOLE)]))
chequear(seguidas == 0, "salieron %d veces dos frases iguales seguidas" % seguidas)

# Control: el muestreo por rechazo, que fue el primer intento.
rng2 = random.Random(33)
rechazo = Frases(por_rechazo=True)
seguidas_rechazo = 0
anterior = None

for _ in range(4000):
    f2 = rechazo.pick(0, METEOR, rng2)
    if f2 == anterior:
        seguidas_rechazo += 1
    anterior = f2

print("   con muestreo por rechazo (el primer intento): %d repeticiones"
      % seguidas_rechazo)

chequear(seguidas_rechazo > 0,
         "el control no reproduce el problema: el muestreo por rechazo "
         "tampoco repitio, asi que la prueba no probaria nada")

# La memoria es POR SITUACION.
rng = random.Random(7)
propia = Frases(memoria_global=False)
global_ = Frases(memoria_global=True)


def racha(fr, rng):
    """Muchas caidas y despues un meteorito: la frase del meteorito no
    deberia verse afectada por la racha."""
    seguidas_meteor = 0
    anterior = None

    for _ in range(2000):
        for _ in range(5):
            fr.pick(0, HOLE, rng)

        m = fr.pick(0, METEOR, rng)
        if m == anterior:
            seguidas_meteor += 1
        anterior = m

    return seguidas_meteor


m_propia = racha(propia, random.Random(7))
m_global = racha(global_, random.Random(7))

print("")
print("   tras rachas de caidas, meteoritos repetidos seguidos:")
print("   memoria por situacion: %d    memoria global: %d" % (m_propia, m_global))

chequear(m_propia == 0,
         "con memoria por situacion igual se repitieron %d meteoritos seguidos"
         % m_propia)

chequear(m_global > 0,
         "el control no reproduce el problema: con memoria global tampoco se "
         "repitieron, asi que la prueba no probaria nada")

# ===================================================================
# 5. Un minijuego sin frases no dice nada.
# ===================================================================
print("")
print("-" * 74)

vacio = f.pick(1, HOLE, rng)
print("   el minijuego 2 (sin frases escritas) dice: %r" % vacio)

chequear(vacio == "",
         "un minijuego sin frases registradas dijo %r: estaria usando las de "
         "otro" % vacio)

# Y el control: una bolsa unica mezclaria los minijuegos.
chequear((1, HOLE) not in BANCOS,
         "el minijuego 2 tiene frases registradas y no deberia: no se inventan "
         "situaciones para minijuegos que no existen")

print("   y no toma prestadas las del minijuego 1   OK")

# ===================================================================
# Las velas: dos grupos, y no se mezclan.
# ===================================================================
print("")
print("-" * 74)
print("Las frases de las velas")

# Los dos grupos tienen cinco, asi que la memoria de tres deja siempre al menos
# dos elegibles: ni se repite una seguida ni el sorteo se queda sin opciones.
for grupo in (CANDLE_REACHED, CANDLE_LIT):
    elegibles = BANCOS[(0, grupo)] - min(MEMORY_SIZE, BANCOS[(0, grupo)] - 2)
    chequear(elegibles >= 2,
             "el grupo %s deja solo %d frases elegibles tras la memoria" % (grupo, elegibles))

# Y NO SE MEZCLAN. Decir "estas asegurado" delante de una vela que todavia no
# se pago seria la frase equivocada en el peor momento, asi que los dos grupos
# tienen que ser bolsas separadas.
chequear((0, CANDLE_REACHED) in BANCOS and (0, CANDLE_LIT) in BANCOS,
         "las velas no tienen dos grupos separados")

chequear(len(set([HOLE, SAME_HOLE, METEOR, TIMEOUT, CANDLE_REACHED, CANDLE_LIT])) == 6,
         "las seis situaciones no son distinguibles entre si")

# Sin repeticiones seguidas, igual que el resto.
rng = random.Random(909)
for grupo in (CANDLE_REACHED, CANDLE_LIT):
    frases = Frases()
    anterior = None
    repetidas = 0

    for _ in range(400):
        salida = frases.pick(0, grupo, rng)
        if salida == anterior:
            repetidas += 1
        anterior = salida

    chequear(repetidas == 0,
             "el grupo %s repitio %d veces la frase anterior" % (grupo, repetidas))

print("   dos grupos separados, cinco frases cada uno, sin repetir seguido   OK")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f_ in fallos:
        print("  - %s" % f_)
    sys.exit(1)

print("TODO OK - seis situaciones distinguidas, el mismo hueco detectado, y "
      "sin repeticiones")
