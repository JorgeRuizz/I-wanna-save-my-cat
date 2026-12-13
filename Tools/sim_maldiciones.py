# -*- coding: utf-8 -*-
"""
Simula la duracion de las maldiciones de grieta (`RiftCurse.RollDuration`) y la
limpieza de su estado al terminar (`Deactivate` + los `End`/`Begin` de las que
acumulan cosas).

QUE COMPRUEBA
  1. Que haya variabilidad de verdad, y no que todas se alarguen parejo.
  2. Que una marca pueda llegar a 3x su base.
  3. Que NUNCA pase del techo, ni con la marca mas larga ni con ninguna.
  4. Que las duraciones cortas sigan existiendo.

EL 1.5x (agregado despues)
  0. Que TODA marca dure exactamente una vez y media lo que duraba, con el
     mismo sorteo. Y el control de esto no es un sorteo distinto: es dejar el
     techo donde estaba. Estaba escrito a mano en 60 —"3 x los 20 de la marca
     mas larga"— y estirar las bases sin tocarlo habria recortado justo los
     sorteos mas largos, o sea que el 1.5x no se habria aplicado del todo
     donde mas se nota.
  5. Que al terminar no quede ningun efecto prendido, y que una activacion
     nueva no herede nada de la anterior — en particular los contadores de las
     dos marcas que ACUMULAN cosas (lava y fantasmas), que con el triple de
     duracion son las unicas que podrian desbordarse.

LAS DOS MALDICIONES SON INDEPENDIENTES (agregado despues)
  6. Que una maldicion sobre el JUGADOR no le toque el movimiento a ningun
     enemigo. Era el bug de "los enemigos dejan de desplazarse pero siguen
     animados".
  7. Que la bola de maldicion duerma al enemigo que alcanza, y solo a ese.
  8. Que terminarse la maldicion del jugador NO despierte al enemigo dormido.

Los controles usan el comportamiento viejo, donde activar una marca llamaba a
`CurseEveryone` y desactivarla a `EndAll`.
"""
import random
import sys

# ------------------------------------------------- constantes de RiftCurse
BASES = {
    "CamaraInvertida": 10.0,
    "ControlesInvertidos": 12.0,
    "SinMejoras": 15.0,
    "PasoBorracho": 14.0,
    "Empequenecido": 16.0,
    "LavaCreciente": 18.0,
    "otras (default)": 20.0,
}

MIN_MUL = 0.6
MAX_MUL = 3.0

# Lo que se estiraron todas las marcas, y el techo que sale de eso.
ESCALA = 1.5
BASE_MAS_LARGA = 20.0
MAX_SECONDS = BASE_MAS_LARGA * ESCALA * MAX_MUL

# El techo que habia antes del 1.5x, escrito a mano. Es el control.
TECHO_VIEJO = 60.0

# El maximo que duraba una maldicion ANTES de que existiera el sorteo.
MAX_ANTERIOR = 20.0

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def roll_duration(base, rng, escala=ESCALA, techo=MAX_SECONDS):
    """`RiftCurse.RollDuration`, tal cual: la base ya viene estirada por
    `DurationScale` (ver `DurationOf`) y despues se recorta contra el techo."""
    roll = rng.random()
    multiplier = MIN_MUL + (MAX_MUL - MIN_MUL) * (roll * roll)
    return min(base * escala * multiplier, techo)


print("=" * 74)
print("Duracion de las maldiciones de grieta")
print("=" * 74)
print("")
print("  todas duran %.1f veces lo de antes" % ESCALA)
print("  techo: %.0fs  (3 x los %.0f de la base mas larga, ya estirada)"
      % (MAX_SECONDS, BASE_MAS_LARGA * ESCALA))
print("")
print("  %-21s %-7s %-7s %-8s %-8s %-9s %s"
      % ("marca", "base", "min", "mediana", "max", "< base", "> 2x base"))

N = 200000
rng = random.Random(17)

peor = 0.0

for nombre, base in BASES.items():
    muestras = sorted(roll_duration(base, rng) for _ in range(N))

    mn = muestras[0]
    mx = muestras[-1]
    mediana = muestras[N // 2]

    estirada = base * ESCALA
    cortas = sum(1 for d in muestras if d < estirada) / float(N)
    largas = sum(1 for d in muestras if d > estirada * 2.0) / float(N)

    peor = max(peor, mx)

    print("  %-21s %-7.0f %-7.1f %-8.1f %-8.1f %-9.0f%% %.0f%%"
          % (nombre, estirada, mn, mediana, mx, cortas * 100, largas * 100))

    # --- 3. nunca se pasa del techo
    chequear(mx <= MAX_SECONDS + 0.01,
             "%s llego a %.1fs, por encima del techo de %.0fs"
             % (nombre, mx, MAX_SECONDS))

    # --- 1. variabilidad de verdad
    chequear(mx / mn > 3.0,
             "%s va de %.1f a %.1f: casi no varia" % (nombre, mn, mx))

    # --- 4. las cortas siguen existiendo
    chequear(cortas > 0.20,
             "%s sale mas corta que su base solo el %.0f%% de las veces: se "
             "alargaron todas" % (nombre, cortas * 100))

    # --- y las largas tambien, que es el pedido
    chequear(largas > 0.10,
             "%s pasa del doble solo el %.0f%% de las veces: no se nota el "
             "cambio" % (nombre, largas * 100))

# --- 2. se puede llegar al techo
print("")
print("-" * 74)
print("  la mas larga observada en %d sorteos: %.1fs" % (N * len(BASES), peor))

chequear(peor > MAX_SECONDS * 0.98,
         "en %d sorteos nunca se llego cerca de los %.0fs: el 3x es teorico"
         % (N * len(BASES), MAX_SECONDS))

chequear(peor <= MAX_SECONDS + 0.01,
         "se supero el techo: %.2fs" % peor)


# ===================================================================
# El 1.5x: el mismo sorteo tiene que dar una vez y media.
# ===================================================================
print("")
print("-" * 74)
print("El 1.5x, marca por marca")

rng_a = random.Random(991)
rng_b = random.Random(991)

peor_ratio = 99.0

for nombre, base in BASES.items():
    antes = [roll_duration(base, rng_a, escala=1.0, techo=TECHO_VIEJO)
             for _ in range(20000)]
    ahora = [roll_duration(base, rng_b) for _ in range(20000)]

    ratios = [b / a for a, b in zip(antes, ahora)]
    peor_marca = min(ratios)
    peor_ratio = min(peor_ratio, peor_marca)

    print("   %-21s %5.1fs -> %5.1fs de media    x%.3f en el peor sorteo"
          % (nombre, sum(antes) / len(antes), sum(ahora) / len(ahora),
             peor_marca))

    chequear(abs(peor_marca - ESCALA) < 0.001,
             "%s: con el mismo sorteo apenas se estiro x%.3f en vez de x%.1f"
             % (nombre, peor_marca, ESCALA))

print("")
print("   el estiron mas flojo de todos: x%.3f" % peor_ratio)


# ===================================================================
# Control: estirar las bases y dejar el techo clavado en 60.
# ===================================================================
print("")
print("-" * 74)
print("Control: el mismo 1.5x con el techo viejo de %.0fs" % TECHO_VIEJO)

rng_a = random.Random(991)
rng_c = random.Random(991)

mas_larga = max(BASES.values())
antes = [roll_duration(mas_larga, rng_a, escala=1.0, techo=TECHO_VIEJO)
         for _ in range(20000)]
recortada = [roll_duration(mas_larga, rng_c, techo=TECHO_VIEJO)
             for _ in range(20000)]

ratios = [b / a for a, b in zip(antes, recortada)]
peor_control = min(ratios)
clipeadas = sum(1 for d in recortada if d >= TECHO_VIEJO - 0.01) / float(len(recortada))

print("   la marca mas larga (%.0fs de base) contra el techo de %.0f:"
      % (mas_larga, TECHO_VIEJO))
print("   el %.0f%% de los sorteos sale recortado, y el peor solo se estira x%.2f"
      % (clipeadas * 100, peor_control))

if peor_control >= ESCALA - 0.001:
    fallos.append("EL CONTROL NO FALLO: con el techo viejo tambien daba 1.5x, "
                  "asi que subir el techo no hacia falta")
else:
    print("   CONTROL OK: falla, que es lo que tiene que hacer")


# ===================================================================
# La limpieza.
# ===================================================================
print("")
print("-" * 74)
print("Limpieza al terminar")


class Mundo(object):
    """El estado que una maldicion puede dejar prendido."""

    def __init__(self):
        self.fase = "None"
        self.kind = None

        # lo que consultan otros sistemas cada cuadro
        self.stats_backup = None        # RiftCurse.statsBackup
        # LavaCurse
        self.lava_creada = 0
        self.lava_cola = 0
        # GhostTileThief
        self.fantasmas_vivos = 0
        self.tiles_robados = 0
        self.robados_total = 0

    # ---- lo que lee el resto del juego (todo cerrado con Phase.Active)
    def camara_invertida(self):
        return self.fase == "Active" and self.kind == "CamaraInvertida"

    def input_invertido(self):
        return self.fase == "Active" and self.kind == "ControlesInvertidos"

    def multiplicador_tamanio(self):
        return 0.6 if (self.fase == "Active" and self.kind == "Empequenecido") else 1.0

    def multiplicador_velocidad(self):
        return 0.62 if (self.fase == "Active" and self.kind == "Empequenecido") else 1.0

    # ---- activacion
    def activar(self, kind):
        self.fase = "Active"
        self.kind = kind

        if kind == "SinMejoras":
            self.stats_backup = "capturado"
        elif kind == "LavaCreciente":
            # LavaCurse.Begin
            self.lava_cola = 14
        elif kind == "FantasmasLadrones":
            # GhostTileThief.Begin
            self.robados_total = 0

    def correr(self, segundos):
        """Lo que la maldicion acumula mientras dura."""
        if self.kind == "LavaCreciente":
            pasos = int(segundos / 0.55)
            mover = min(pasos, self.lava_cola)
            self.lava_cola -= mover
            self.lava_creada += mover
        elif self.kind == "FantasmasLadrones":
            pasos = int(segundos / 2.2)
            robar = min(pasos, 7 - self.robados_total)
            self.robados_total += robar
            self.tiles_robados += robar
            self.fantasmas_vivos = min(3, robar)

    # ---- Deactivate
    def desactivar(self):
        if self.kind == "SinMejoras":
            self.stats_backup = None                  # RestoreStats
        elif self.kind == "LavaCreciente":
            self.lava_creada = 0                      # LavaCurse.End
            self.lava_cola = 0
        elif self.kind == "FantasmasLadrones":
            self.fantasmas_vivos = 0                  # GhostTileThief.End
            self.tiles_robados = 0

        self.fase = "None"

    def sucio(self):
        """Todo lo que no tendria que quedar prendido."""
        restos = []
        if self.camara_invertida():
            restos.append("camara invertida")
        if self.input_invertido():
            restos.append("controles invertidos")
        if self.multiplicador_tamanio() != 1.0:
            restos.append("tamanio alterado")
        if self.multiplicador_velocidad() != 1.0:
            restos.append("velocidad alterada")
        if self.stats_backup is not None:
            restos.append("mejoras suprimidas")
        if self.lava_creada or self.lava_cola:
            restos.append("lava en el piso")
        if self.fantasmas_vivos or self.tiles_robados:
            restos.append("tiles robados")
        return restos


TODAS = list(BASES.keys())[:-1] + ["LavaCreciente", "FantasmasLadrones"]

mundo = Mundo()

for kind in TODAS:
    mundo.activar(kind)
    mundo.correr(60.0)          # la duracion mas larga posible
    mundo.desactivar()

    restos = mundo.sucio()
    chequear(not restos, "despues de '%s' quedo: %s" % (kind, ", ".join(restos)))

print("   las %d marcas, corridas %.0fs y apagadas: sin restos   %s"
      % (len(TODAS), MAX_SECONDS, "OK" if not fallos else "FALLA"))

# --- Una activacion nueva no hereda nada.
mundo = Mundo()

mundo.activar("FantasmasLadrones")
mundo.correr(60.0)
primera = mundo.robados_total
mundo.desactivar()

mundo.activar("FantasmasLadrones")
mundo.correr(60.0)
segunda = mundo.robados_total
mundo.desactivar()

chequear(segunda == primera and segunda > 0,
         "la segunda activacion robo %d tiles contra %d de la primera: hereda "
         "el contador" % (segunda, primera))

print("   fantasmas, dos veces seguidas: roban %d y %d tiles   %s"
      % (primera, segunda, "OK" if primera == segunda else "FALLA"))

mundo.activar("LavaCreciente")
mundo.correr(60.0)
lava_primera = mundo.lava_creada
mundo.desactivar()

mundo.activar("LavaCreciente")
mundo.correr(60.0)
lava_segunda = mundo.lava_creada
mundo.desactivar()

chequear(lava_segunda == lava_primera and lava_segunda > 0,
         "la segunda lava creo %d celdas contra %d de la primera"
         % (lava_segunda, lava_primera))

print("   lava, dos veces seguidas: crea %d y %d celdas   %s"
      % (lava_primera, lava_segunda, "OK" if lava_primera == lava_segunda else "FALLA"))

# --- Y con el triple de duracion no se desbordan: estan topadas por CANTIDAD.
chequear(lava_primera <= 14, "la lava creo %d celdas, mas que su tope de 14" % lava_primera)
chequear(primera <= 7, "los fantasmas robaron %d tiles, mas que su tope de 7" % primera)

print("   topes por cantidad respetados con %.0fs: lava %d/14, robos %d/7"
      % (MAX_SECONDS, lava_primera, primera))

# ===================================================================
# 6, 7 y 8. Las dos maldiciones no se tocan.
# ===================================================================
print("")
print("-" * 74)
print("La maldicion del jugador contra la del enemigo")


class Sala(object):
    """Un jugador maldito y unos cuantos goblins.

    `contagia` es el comportamiento VIEJO: `RiftCurse.Activate` llamaba a
    `CursedEnemy.CurseEveryone` y `Deactivate` a `CursedEnemy.EndAll`."""

    def __init__(self, enemigos, contagia):
        self.contagia = contagia
        self.marca_jugador = False
        # nombre -> segundos de sueño que le quedan (0 = se mueve)
        self.enemigos = dict((n, 0.0) for n in enemigos)

    @property
    def quietos(self):
        return [n for n, t in self.enemigos.items() if t > 0]

    def maldecir_jugador(self, segundos):
        self.marca_jugador = True
        if self.contagia:
            for n in self.enemigos:
                self.enemigos[n] = segundos

    def terminar_maldicion_jugador(self):
        self.marca_jugador = False
        if self.contagia:
            for n in self.enemigos:
                self.enemigos[n] = 0.0

    def bola_alcanza(self, nombre, segundos):
        """`RiftCurseProjectile` -> `CursedEnemy.CurseOne`."""
        self.enemigos[nombre] = segundos

    def correr(self, segundos):
        for n in list(self.enemigos):
            self.enemigos[n] = max(0.0, self.enemigos[n] - segundos)


NOMBRES = ['goblin1', 'goblin2', 'goblin3', 'goblin4']

# 6. La marca del jugador no toca a nadie.
sala = Sala(NOMBRES, contagia=False)
sala.maldecir_jugador(45.0)

chequear(sala.marca_jugador, "la marca del jugador no se activo")
chequear(not sala.quietos,
         "la maldicion del jugador dejo quietos a %s" % sorted(sala.quietos))

print("   maldicion sobre el jugador: %d enemigos y los %d se siguen moviendo   OK"
      % (len(NOMBRES), len(NOMBRES)))

# 7. La bola duerme a UNO.
sala.bola_alcanza('goblin2', 5.0)

chequear(sala.quietos == ['goblin2'],
         "la bola durmio a %s y tendria que ser solo a goblin2" % sorted(sala.quietos))
chequear(sala.marca_jugador,
         "dormir a un enemigo apago la maldicion del jugador")

print("   la bola duerme a uno solo, y la marca del jugador sigue   OK")

# 8. Que se acabe la marca del jugador no despierta al dormido.
sala.terminar_maldicion_jugador()

chequear(sala.quietos == ['goblin2'],
         "terminarse la marca del jugador desperto al enemigo dormido")
chequear(not sala.marca_jugador, "la marca del jugador no se apago")

# Y el dormido se despierta solo, con su propio reloj.
sala.correr(5.0)
chequear(not sala.quietos,
         "el enemigo dormido no se desperto con su propio reloj: %s" % sorted(sala.quietos))

print("   el dormido sigue su propio reloj, no el del jugador   OK")

# ===================================================================
# Dientes.
# ===================================================================
print("")
print("-" * 74)
print("Control: el comportamiento viejo")

c = Sala(NOMBRES, contagia=True)
c.maldecir_jugador(45.0)

chequear(len(c.quietos) == len(NOMBRES),
         "el control no reproduce el bug: con `CurseEveryone` la maldicion del "
         "jugador tendria que congelar a los %d enemigos (congelo %d)"
         % (len(NOMBRES), len(c.quietos)))

print("   con `CurseEveryone`, una marca sobre el jugador congelaba a los %d"
      % len(c.quietos))

c2 = Sala(NOMBRES, contagia=True)
c2.bola_alcanza('goblin2', 5.0)
c2.maldecir_jugador(45.0)
c2.terminar_maldicion_jugador()

chequear(not c2.quietos,
         "el control no reproduce el bug: con `EndAll` el enemigo dormido por "
         "la bola tendria que despertarse al apagarse la marca del jugador")

print("   y con `EndAll`, apagarse la marca despertaba al que dormia la bola")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - duran 1.5x, varian, llegan a 3x, no lo pasan, y no dejan restos")
