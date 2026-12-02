# -*- coding: utf-8 -*-
"""
Simula la tira de habilidades del HUD con el boton del libro adentro.

QUE COMPRUEBA. Que el libro caiga pegado a la Sombra, que ningun icono se
superponga con otro pase lo que pase con las habilidades desbloqueadas, y que
el cartelito del tooltip entre entero en pantalla.

LOS NUMEROS SALEN DE `AbilitiesHudIconStyler` y del Canvas de la escena
(referenceResolution 800x600). Si alguno cambia ahi y no aca, este simulador
deja de decir la verdad.
"""
import sys

# --- AbilitiesHudIconStyler
RIGHT_MARGIN = 14.0
ICON_SPACING = 26.0
TOP_MARGIN_Y = -66.0
ROW_SCALE = 0.62
ROW_SIZE = 100.0
ICON_SIZE = 35.0

# --- Canvas
CANVAS_W = 800.0
CANVAS_H = 600.0

# --- tooltip
TIP_W = 260.0
TIP_H = 20.0
TIP_MARGIN = 10.0

SOMBRA = "Sombra Hud Row"
LIBRO = "Fila Libro De Prueba"

# El orden de `rows` en el styler, recortado a lo que importa: la Sombra esta
# entre las ultimas, con tres filas detras.
ROWS = [
    "Auto Dagger Hud Row", "Boomerang Hud Row", "Meteor Hud Row",
    "Meteor2 Hud Row", "Axe Hud Row", "Dagers Hud Row", "Triple Shot Hud Row",
    "Crosbow Hud Row", "Ventisca Hud Row", "Dash Hud Row",
    "Bone throw Hud Row", "Bone burst Hud Row", "Rayo Hud Row",
    "Espinas Hud Row", "Orbe Hud Row ", "Vampire Hud Row", "Iman Hud Row",
    "Traps Hud Row", "Ice Hit Hud Row", SOMBRA, "Cobra Hud Row",
    "Desvio Hud Row", "Cetro Hud Row",
]

fallos = []


def insert_next_to_sombra(placed, row):
    """`AbilitiesHudIconStyler.InsertNextToSombra`."""
    if row in placed:
        return
    index = placed.index(SOMBRA) if SOMBRA in placed else -1
    if index >= 0:
        placed.insert(index + 1, row)
    else:
        placed.append(row)


def pack(placed, visibles):
    """`AbilitiesHudIconStyler.Update`: de derecha a izquierda, solo las
    prendidas. Devuelve {fila: x del pivote}."""
    x = -RIGHT_MARGIN
    out = {}
    for row in placed:
        if row not in visibles:
            continue
        out[row] = x
        x -= ICON_SPACING
    return out


def icon_span(pivot_x):
    """Los bordes del DIBUJO, no los de la fila. La fila tiene pivote arriba a
    la derecha y mide 100, pero el icono son 35 centrados, y todo va a escala
    0.62."""
    row_right = pivot_x
    row_center = row_right - (ROW_SIZE * ROW_SCALE) / 2.0
    half = (ICON_SIZE * ROW_SCALE) / 2.0
    return (row_center - half, row_center + half)


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


print("=" * 68)
print("Boton de prueba del minijuego 1 en la tira de habilidades")
print("=" * 68)

# ===================================================================
# 1. El libro queda pegado a la Sombra, con cualquier cantidad de
#    habilidades desbloqueadas.
# ===================================================================
escenarios = [
    ("solo la Sombra", [SOMBRA]),
    ("Sombra + 3 habilidades", ["Dash Hud Row", "Rayo Hud Row", "Axe Hud Row", SOMBRA]),
    ("Sombra + Cobra detras", [SOMBRA, "Cobra Hud Row"]),
    ("todas prendidas", list(ROWS)),
]

for titulo, visibles in escenarios:
    placed = list(ROWS)
    insert_next_to_sombra(placed, LIBRO)

    vis = set(visibles) | {LIBRO}
    pos = pack(placed, vis)

    if LIBRO not in pos:
        chequear(False, "%s: el libro no quedo colocado" % titulo)
        continue
    if SOMBRA not in pos:
        chequear(False, "%s: la Sombra no quedo colocada" % titulo)
        continue

    separacion = pos[SOMBRA] - pos[LIBRO]
    ok = abs(separacion - ICON_SPACING) < 0.01
    chequear(ok, "%s: el libro quedo a %.1f de la Sombra, no a %.1f"
             % (titulo, separacion, ICON_SPACING))

    print("")
    print("%-26s libro x=%.0f   Sombra x=%.0f   separacion %.0f  %s"
          % (titulo, pos[LIBRO], pos[SOMBRA], separacion, "OK" if ok else "FALLA"))

    # ---------------------------------------------- nadie se superpone
    tramos = sorted((icon_span(x), r) for r, x in pos.items())
    for i in range(len(tramos) - 1):
        (izq_a, der_a), ra = tramos[i]
        (izq_b, der_b), rb = tramos[i + 1]
        if der_a > izq_b + 0.001:
            chequear(False, "%s: '%s' y '%s' se superponen %.1f px"
                     % (titulo, ra, rb, der_a - izq_b))

    hueco = tramos[1][0][0] - tramos[0][0][1] if len(tramos) > 1 else None
    if hueco is not None:
        print("   separacion entre dibujos: %.1f px (icono = %.1f px)"
              % (hueco, ICON_SIZE * ROW_SCALE))

# ===================================================================
# 2. El libro NO se cuela entre dos habilidades reales: tiene que
#    quedar del lado de afuera de la Sombra, no partir la tira.
# ===================================================================
placed = list(ROWS)
insert_next_to_sombra(placed, LIBRO)
chequear(placed.index(LIBRO) == placed.index(SOMBRA) + 1,
         "el libro no quedo inmediatamente despues de la Sombra en la lista")

# ===================================================================
# 3. El cartelito entra entero en pantalla, incluso pegado al borde.
# ===================================================================
print("")
print("-" * 68)
print("Tooltip")

x_min, x_max = -CANVAS_W / 2.0, CANVAS_W / 2.0
y_min, y_max = -CANVAS_H / 2.0, CANVAS_H / 2.0

# El icono mas a la derecha posible: la primera fila de la tira.
for caso, pivot in (("pegado al borde derecho", -RIGHT_MARGIN),
                    ("en el medio de la tira", -RIGHT_MARGIN - 5 * ICON_SPACING)):
    izq, der = icon_span(pivot)
    centro_x = (izq + der) / 2.0 + x_max          # el anclaje de la tira es el borde derecho
    centro_y = y_max + TOP_MARGIN_Y - (ROW_SIZE * ROW_SCALE) / 2.0
    abajo_y = centro_y - (ICON_SIZE * ROW_SCALE) / 2.0

    half = TIP_W / 2.0
    x = max(x_min + half, min(centro_x, x_max - half))
    y = max(abajo_y - TIP_MARGIN, y_min + TIP_H)

    entra = (x - half >= x_min - 0.01 and x + half <= x_max + 0.01
             and y <= y_max + 0.01 and y - TIP_H >= y_min - 0.01)

    chequear(entra, "tooltip %s: se sale de la pantalla" % caso)
    print("   %-26s centro x=%.0f -> cartel x=%.0f  [%.0f .. %.0f]  %s"
          % (caso, centro_x, x, x - half, x + half, "OK" if entra else "FALLA"))

    tapado = y > (y_max + TOP_MARGIN_Y)
    if tapado:
        chequear(False, "tooltip %s: queda encima de la tira" % caso)

# ===================================================================
# 4. EL ORDEN DE ARRANQUE. Esto es lo que hizo desaparecer el boton.
#
#    `AbilitiesHudIconStyler` NO esta en la escena: lo agrega `Shop.Start()`
#    con AddComponent, y recien ahi su Awake crea la fila de la Sombra. O sea
#    que la fila no nace en la tanda de Awake sino en la de Start — la misma
#    en la que corre el boton, que lo crea `PlayerDeathHandler.Awake`.
#
#    Entre dos Start, Unity no garantiza ningun orden. Si el boton sale
#    primero, no hay fila de la que clonar.
# ===================================================================
print("")
print("-" * 68)
print("Orden de arranque")


class Mundo(object):
    """El Canvas y quien crea que cosa."""

    def __init__(self):
        self.sombra_existe = False
        self.styler_existe = False
        # El alfa con el que quedo la fila de la Sombra: `ShadowCloneAbility`
        # se lo baja mientras la habilidad esta apagada (`hudAlphaWhenOff`).
        self.sombra_alpha = 0.45

    def shop_start(self):
        """AddComponent<AbilitiesHudIconStyler>() -> su Awake -> EnsureClonedRow."""
        self.styler_existe = True
        self.sombra_existe = True


class Boton(object):
    """`reintenta` = TryBuild se vuelve a llamar desde Update.
    `limpia_canvasgroup` = al clonar se le saca el CanvasGroup heredado."""

    def __init__(self, mundo, reintenta, limpia_canvasgroup):
        self.mundo = mundo
        self.reintenta = reintenta
        self.limpia_canvasgroup = limpia_canvasgroup
        self.armado = False
        self.alpha = None
        self.en_la_tira = False

    def try_build(self):
        if self.armado:
            return True
        if not self.mundo.styler_existe:
            return False
        if not self.mundo.sombra_existe:
            return False

        # Clonar hereda el alfa de la fila de la Sombra.
        self.alpha = 1.0 if self.limpia_canvasgroup else self.mundo.sombra_alpha
        self.en_la_tira = True
        self.armado = True
        return True

    def start(self):
        self.try_build()

    def update(self):
        if not self.armado and self.reintenta:
            self.try_build()


def correr(orden, reintenta, limpia_canvasgroup, cuadros=3):
    mundo = Mundo()
    boton = Boton(mundo, reintenta, limpia_canvasgroup)

    # --- tanda de Start, en el orden que toque
    for quien in orden:
        if quien == "shop":
            mundo.shop_start()
        else:
            boton.start()

    # --- unos cuadros de Update
    for _ in range(cuadros):
        boton.update()

    return boton


ordenes = [
    ("Shop primero", ["shop", "boton"]),
    ("el boton primero", ["boton", "shop"]),
]

for titulo, orden in ordenes:
    nuevo_b = correr(orden, reintenta=True, limpia_canvasgroup=True)
    viejo_b = correr(orden, reintenta=False, limpia_canvasgroup=False)

    ok = nuevo_b.armado and nuevo_b.en_la_tira
    chequear(ok, "orden '%s': el boton no se armo" % titulo)

    visible = nuevo_b.alpha is not None and nuevo_b.alpha >= 0.99
    chequear(visible, "orden '%s': el boton quedo con alfa %s (heredado de la Sombra apagada)"
             % (titulo, nuevo_b.alpha))

    print("   %-18s armado=%-5s alfa=%-4s   (modelo viejo: armado=%s alfa=%s)"
          % (titulo, nuevo_b.armado, nuevo_b.alpha, viejo_b.armado, viejo_b.alpha))

# El caso que de verdad rompia: el boton primero, sin reintento -> no existe.
roto = correr(["boton", "shop"], reintenta=False, limpia_canvasgroup=False)
chequear(not roto.armado,
         "el caso no distingue el arreglo: sin reintento el boton tambien se armaba")

# Y aunque el orden fuera el bueno, el alfa heredado lo dejaba casi invisible.
tenue = correr(["shop", "boton"], reintenta=False, limpia_canvasgroup=False)
chequear(tenue.alpha is not None and tenue.alpha < 0.99,
         "el caso no distingue el arreglo: el alfa heredado no bajaba")

print("   (sin reintento y saliendo primero el boton: armado=%s — era el bug)" % roto.armado)
print("   (sin limpiar el CanvasGroup: alfa=%s — era el otro bug)" % tenue.alpha)

print("")
print("=" * 68)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - pegado a la Sombra, sin superposiciones, cartel entero")
