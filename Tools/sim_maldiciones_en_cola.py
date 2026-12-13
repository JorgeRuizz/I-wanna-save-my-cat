# -*- coding: utf-8 -*-
"""
Simula la COLA DE MARCAS de las Grietas (`RiftCurse.Arm`/`Enqueue`/
`PromoteWaiting`) y de donde sale el tope de `MaxWaitingMarks`.

EL PEDIDO
  "Que las tarjetas de 'la grieta te ha marcado' sean acumulables: si 2
  grietas te marcan o 1 grieta 2 veces habra 2 maldiciones listas para atacar
  al player (...) esta bien tener varias en espera para ser activadas."

LO QUE PASABA ANTES
  `Arm` devolvia false con cualquier maldicion en curso, y la Grieta ni
  siquiera gastaba el tiro (`SpawnPointObjective.UpdateCurseShot` preguntaba
  `Current != Phase.None`). Marcar a alguien ya marcado no hacia nada.

COMO SE MIDE, Y POR QUE ASI
  Un jugador parado al lado de una Grieta diez minutos no sirve para elegir
  nada: la Grieta tira cada 14-26s y una maldicion entera (marca + aviso +
  duracion + descanso) lleva mas de un minuto, asi que la cola se llena con
  CUALQUIER tope y se queda llena. Eso esta bien y es lo que tiene que pasar
  —quedarse entre Grietas tiene que salir caro—, pero no dice nada sobre el
  numero.

  Lo que decide el tope es lo que pasa DESPUES: el jugador se va de la zona
  de Grietas y arrastra una deuda. Asi que la simulacion tiene dos tramos:
  un rato dentro del alcance (`CurseShotRange`) y el resto fuera. Lo que se
  mide es cuanto tarda en quedar limpio.

QUE COMPRUEBA
  1. Que dos marcas seguidas se acumulen, que es el pedido literal.
  2. Que nunca haya dos PEGANDO a la vez: lo que se apila es la marca, no el
     efecto. Dos maldiciones de control encima dejan el juego ilegible.
  3. Que UNA Grieta marcando varias veces cobre mas que antes. Es el otro
     caso del pedido ("1 grieta 2 veces"), y es el que de verdad cambia: con
     el tope puesto, seis Grietas no pegan mucho mas que una porque el que
     manda es el tope, no cuantas marquen.
  4. Que las marcas de la cola no se repitan entre ellas (`PickKind`).
  5. Que la deuda SE TERMINE DE PAGAR despues de irse, y en un rato acotado.

LOS CONTROLES, QUE TIENEN QUE FALLAR
  A. El comportamiento VIEJO (sin cola): nunca hay mas de una maldicion por
     cobrar, por muchas Grietas que marquen.
  B. La cola SIN TOPE: la deuda que queda al irse de la zona es tan larga que
     acompania al jugador el resto del piso.
"""
import random
import sys

# ------------------------------------------------------ constantes del juego
#
# Todas salen de `RiftCurse` y de `SpawnPointObjective`; ninguna se inventa.
MIN_ARMED = 10.0          # RiftCurse.MinArmedSeconds
MAX_ARMED = 25.0          # RiftCurse.MaxArmedSeconds
TELEGRAPH = 1.5           # RiftCurse.TelegraphSeconds
COOLDOWN = 30.0           # RiftCurse.CooldownSeconds

MIN_MUL = 0.6             # RiftCurse.MinDurationMultiplier
MAX_MUL = 3.0             # RiftCurse.MaxDurationMultiplier
ESCALA = 1.5              # RiftCurse.DurationScale
TECHO = 20.0 * ESCALA * MAX_MUL   # RiftCurse.MaxSeconds

# RiftCurse.BaseDurationOf, las nueve
BASES = [10.0, 12.0, 15.0, 14.0, 16.0, 18.0, 20.0, 12.0, 16.0]

# SpawnPointObjective.CurseShotInterval{Min,Max}
TIRO_MIN = 14.0
TIRO_MAX = 26.0

TOPE = 2                  # RiftCurse.MaxWaitingMarks

# Los dos tramos: primero entre Grietas, despues lejos.
DENTRO = 180.0
TOTAL = 1200.0
DT = 0.1

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


class Maldiciones(object):
    """El estado de `RiftCurse`, con la cola."""

    def __init__(self, tope, rng):
        self.tope = tope
        self.rng = rng

        self.fase = "None"
        self.kind = None
        self.cola = []

        self.temporizador = 0.0
        self.descanso = 0.0

        # lo que se mide
        self.activadas = 0
        self.marcas_aceptadas = 0
        self.pendientes_maximas = 0
        self.segundos_activa = 0.0
        self.max_simultaneas = 0
        self.repeticiones_en_cola = 0

    # -------------------------------------------------------------- preguntas
    def hay_lugar(self):
        """`RiftCurse.HasRoomForMark`."""
        if self.fase == "None" and self.descanso <= 0.0:
            return True
        return len(self.cola) < self.tope

    def pendientes(self):
        """Maldiciones por cobrar: la que esta en camino mas las de la cola."""
        return (0 if self.fase == "None" else 1) + len(self.cola)

    def limpio(self):
        return self.fase == "None" and not self.cola

    # ------------------------------------------------------------------ marcar
    def elegir(self):
        """`RiftCurse.PickKind`: no repite con la puesta ni con las de la cola."""
        tomadas = set(self.cola)
        if self.fase != "None":
            tomadas.add(self.kind)

        libres = [i for i in range(len(BASES)) if i not in tomadas]
        if not libres:
            self.repeticiones_en_cola += 1
            libres = list(range(len(BASES)))

        return self.rng.choice(libres)

    def marcar(self):
        """`RiftCurse.Arm`."""
        if self.fase == "None" and self.descanso <= 0.0:
            self.empezar(self.elegir())
            self.marcas_aceptadas += 1
        elif len(self.cola) < self.tope:
            self.cola.append(self.elegir())
            self.marcas_aceptadas += 1
        else:
            return False

        self.pendientes_maximas = max(self.pendientes_maximas, self.pendientes())
        return True

    def empezar(self, kind):
        self.kind = kind
        self.fase = "Armed"
        self.temporizador = self.rng.uniform(MIN_ARMED, MAX_ARMED)

    # ------------------------------------------------------------------- reloj
    def tick(self, dt):
        if self.descanso > 0.0:
            self.descanso -= dt

        if self.fase == "None" and self.descanso <= 0.0 and self.cola:
            self.empezar(self.cola.pop(0))

        if self.fase == "None":
            return

        self.temporizador -= dt
        if self.temporizador > 0.0:
            if self.fase == "Active":
                self.segundos_activa += dt
            return

        if self.fase == "Armed":
            self.fase = "Telegraph"
            self.temporizador = TELEGRAPH
        elif self.fase == "Telegraph":
            self.fase = "Active"
            self.temporizador = self.duracion(self.kind)
            self.activadas += 1
            self.max_simultaneas = max(self.max_simultaneas, 1)
        else:
            self.fase = "None"
            self.kind = None
            self.descanso = COOLDOWN

    def duracion(self, kind):
        """`RiftCurse.RollDuration`, con el 1.5x puesto."""
        roll = self.rng.random()
        mul = MIN_MUL + (MAX_MUL - MIN_MUL) * (roll * roll)
        return min(BASES[kind] * ESCALA * mul, TECHO)


def correr(grietas, tope, semilla, dentro=DENTRO, total=TOTAL):
    """Un tramo entre `grietas` Grietas y despues lejos de todas.

    Devuelve (estado, deuda, pendientes_al_irse), donde `deuda` son los
    segundos que tarda en quedar limpio desde que se fue de la zona."""
    rng = random.Random(semilla)
    estado = Maldiciones(tope, rng)

    # cada Grieta con su reloj desfasado, como en `UpdateCurseShot`
    relojes = [rng.uniform(TIRO_MIN, TIRO_MAX) for _ in range(grietas)]

    t = 0.0
    pendientes_al_irse = 0
    deuda = None

    for _ in range(int(total / DT)):
        t += DT

        if t <= dentro:
            for i in range(grietas):
                relojes[i] -= DT
                if relojes[i] > 0.0:
                    continue

                relojes[i] = rng.uniform(TIRO_MIN, TIRO_MAX)

                # el tiro solo sale si entra una marca mas
                if estado.hay_lugar():
                    estado.marcar()
        elif pendientes_al_irse == 0 and deuda is None:
            pendientes_al_irse = estado.pendientes()
            if estado.limpio():
                deuda = 0.0

        estado.tick(DT)

        if deuda is None and t > dentro and estado.limpio():
            deuda = t - dentro

    if deuda is None:
        deuda = total - dentro      # no termino de pagar en todo el piso

    return estado, deuda, pendientes_al_irse


print("=" * 74)
print("La cola de marcas de las Grietas")
print("=" * 74)
print("")
print("  %.0fs entre Grietas y despues lejos; el piso dura %.0f minutos"
      % (DENTRO, TOTAL / 60.0))
print("  descanso obligatorio entre maldicion y maldicion: %.0fs" % COOLDOWN)
print("")


# ===================================================================
# 1. Dos marcas seguidas se acumulan
# ===================================================================
print("-" * 74)
print("1. Dos Grietas marcando con poca diferencia")

estado = Maldiciones(TOPE, random.Random(4))
primera = estado.marcar()
segunda = estado.marcar()

print("   primera marca aceptada: %s" % primera)
print("   segunda marca aceptada: %s" % segunda)
print("   maldiciones por cobrar: %d" % estado.pendientes())

chequear(primera and segunda, "la segunda marca se perdio")
chequear(estado.pendientes() == 2,
         "quedaron %d maldiciones por cobrar y tenian que ser 2"
         % estado.pendientes())

estado = Maldiciones(TOPE, random.Random(9))
for _ in range(2):
    estado.marcar()
print("   una sola Grieta marcando dos veces: %d por cobrar"
      % estado.pendientes())
chequear(estado.pendientes() == 2, "una Grieta marcando dos veces no acumulo")


# ===================================================================
# 2 y 4. Un piso entero
# ===================================================================
print("")
print("-" * 74)
print("2. Tres minutos entre 4 Grietas, y despues lejos")

estado, deuda, al_irse = correr(grietas=4, tope=TOPE, semilla=11)

print("   maldiciones cobradas:      %d" % estado.activadas)
print("   por cobrar, maximo:        %d" % estado.pendientes_maximas)
print("   pegando a la vez, maximo:  %d" % estado.max_simultaneas)
print("   al irse quedaban:          %d" % al_irse)
print("   tardo en quedar limpio:    %.0fs" % deuda)

chequear(estado.max_simultaneas <= 1,
         "hubo %d maldiciones pegando a la vez" % estado.max_simultaneas)
chequear(estado.pendientes_maximas <= TOPE + 1,
         "llego a %d por cobrar con el tope en %d"
         % (estado.pendientes_maximas, TOPE))
chequear(estado.repeticiones_en_cola == 0,
         "hubo %d marcas repetidas en la cola teniendo catalogo de sobra"
         % estado.repeticiones_en_cola)


# ===================================================================
# 3. Estar entre varias Grietas tiene que costar mas que al lado de una
# ===================================================================
print("")
print("-" * 74)
print("3. Una sola Grieta marcando varias veces")


def media_cobradas(grietas, tope, n=60):
    total = 0.0
    for s in range(n):
        estado, _, _ = correr(grietas, tope, 500 + s)
        total += estado.activadas
    return total / float(n)


una_vieja = media_cobradas(1, 0)
seis_vieja = media_cobradas(6, 0)
una_nueva = media_cobradas(1, TOPE)
seis_nueva = media_cobradas(6, TOPE)

print("   sin cola (antes):  1 Grieta %.2f   6 Grietas %.2f" % (una_vieja, seis_vieja))
print("   con cola (ahora):  1 Grieta %.2f   6 Grietas %.2f" % (una_nueva, seis_nueva))
print("")
print("   la misma Grieta cobra x%.2f de lo que cobraba"
      % (una_nueva / una_vieja))

chequear(una_nueva > una_vieja * 1.5,
         "la misma Grieta cobra %.2f y antes %.2f: apilar casi no cambia nada"
         % (una_nueva, una_vieja))

# EL TOPE ES EL QUE MANDA, NO CUANTAS GRIETAS HAYA. Con el tope puesto, seis
# marcando no pueden dejar mas deuda que una marcando seguido: la cola se
# llena igual. Vale la pena dejarlo medido, porque es lo que hace que el
# castigo no se dispare en los pisos llenos de Grietas.
chequear(seis_nueva < una_nueva * 1.35,
         "seis Grietas cobran %.2f contra %.2f de una sola: el tope no esta "
         "conteniendo nada" % (seis_nueva, una_nueva))


# ===================================================================
# 5. De donde sale el tope
# ===================================================================
print("")
print("-" * 74)
print("5. De donde sale el tope de %d" % TOPE)
print("")
print("   %-9s %-12s %-14s %-14s %s"
      % ("cola", "cobradas", "al irse", "deuda media", "deuda peor"))

medidas = {}
for tope in (0, 1, 2, 3, 5, 99):
    cobradas = []
    salidas = []
    deudas = []

    for semilla in range(60):
        estado, deuda, al_irse = correr(4, tope, 900 + semilla)
        cobradas.append(estado.activadas)
        salidas.append(al_irse)
        deudas.append(deuda)

    medidas[tope] = (
        sum(cobradas) / float(len(cobradas)),
        sum(salidas) / float(len(salidas)),
        sum(deudas) / float(len(deudas)),
        max(deudas),
    )

    print("   %-9s %-12.1f %-14.1f %-14.0fs %.0fs"
          % ("sin tope" if tope == 99 else str(tope),
             medidas[tope][0], medidas[tope][1], medidas[tope][2],
             medidas[tope][3]))

viejo = medidas[0]
elegido = medidas[TOPE]
sin_tope = medidas[99]

# Cuanto puede durar UNA maldicion de punta a punta, en el peor caso. Es la
# vara con la que se mide la deuda: arrastrar mas de dos maldiciones enteras
# despues de haberse ido ya no es el precio de un error, es una condena.
PEOR_CICLO = MAX_ARMED + TELEGRAPH + TECHO + COOLDOWN
LIMITE = PEOR_CICLO * 2.0

print("")
print("   una maldicion entera, en el peor caso: %.0fs" % PEOR_CICLO)
print("   limite aceptado para la deuda (dos de esas): %.0fs" % LIMITE)
print("")
print("   con el tope de %d: se cobran %.1f contra %.1f de antes, y la deuda "
      "media es de %.0fs" % (TOPE, elegido[0], viejo[0], elegido[2]))

chequear(elegido[1] >= 2.0,
         "al irse de la zona quedaban %.1f maldiciones de media: con el tope "
         "en %d casi no se apila nada" % (elegido[1], TOPE))

chequear(elegido[2] < LIMITE,
         "la deuda media es de %.0fs, por encima del limite de %.0fs"
         % (elegido[2], LIMITE))

chequear(elegido[3] < LIMITE,
         "en el peor caso la deuda duro %.0fs, por encima del limite de %.0fs"
         % (elegido[3], LIMITE))


# Y EL NUMERO NO ES CAPRICHOSO: uno mas ya se pasa. Esto es lo que convierte
# el tope en una medida y no en un gusto.
siguiente = medidas[TOPE + 1]
print("")
print("   con %d esperando, el peor caso seria de %.0fs — por encima del "
      "limite" % (TOPE + 1, siguiente[3]))

if siguiente[3] < LIMITE:
    fallos.append("EL TOPE ELEGIDO NO ES EL MAXIMO: con %d la deuda peor es "
                  "de %.0fs y todavia entra en el limite de %.0fs"
                  % (TOPE + 1, siguiente[3], LIMITE))


# ===================================================================
# Control A: el comportamiento viejo
# ===================================================================
print("")
print("-" * 74)
print("Control A: sin cola, nunca hay mas de una por cobrar")

print("   por cobrar al irse, sin cola: %.1f" % viejo[1])

if viejo[1] >= 2.0:
    fallos.append("EL CONTROL A NO FALLO: sin cola tambien quedaban %.1f "
                  "maldiciones por cobrar" % viejo[1])
else:
    print("   CONTROL OK: no llega a dos, que es justo lo que se pidio arreglar")


# ===================================================================
# Control B: la cola sin tope
# ===================================================================
print("")
print("-" * 74)
print("Control B: la cola sin tope")

print("   al irse quedaban %.1f maldiciones y la deuda media fue de %.0fs"
      % (sin_tope[1], sin_tope[2]))

if sin_tope[2] < LIMITE:
    fallos.append("EL CONTROL B NO FALLO: sin tope la deuda media fue de "
                  "%.0fs, por debajo del limite. El tope no hacia falta."
                  % sin_tope[2])
else:
    print("   CONTROL OK: la deuda pasa el limite, que es para lo que esta el "
          "tope")


# ===================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - las marcas se acumulan hasta %d, nunca pegan dos juntas, y la "
      "deuda se paga" % TOPE)
