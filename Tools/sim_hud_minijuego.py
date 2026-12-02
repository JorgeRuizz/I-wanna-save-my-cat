# -*- coding: utf-8 -*-
"""
Tarea 1 — simula esconder y devolver el HUD al abrir y cerrar un minijuego
(`GameplayHudHider` + el orden de `AbilityBookWindow.Build`/`Close`).

QUE COMPRUEBA
  1. Que despues de abrir y cerrar, CADA elemento quede exactamente como
     estaba — incluidos los que ya estaban apagados.
  2. Que la ventana del minijuego nunca se apague a si misma.
  3. Que la vista previa del jugador, que nace DESPUES de esconder, no se
     esconda nunca. Es lo unico que garantiza que el jugador siga viendo lo
     que le pasa al mago mientras lee.
  4. Que las filas de la tira de habilidades no las toque el ocultador: de
     esas se encarga `AbilitiesHudIconStyler` corriendolas fuera de pantalla.
  5. Que esconder dos veces no pierda el estado original.
  6. Que devolver sin haber escondido no prenda nada.

El control del final usa la version ingenua —prender todo al volver— y exige
que encienda la tienda que estaba cerrada.
"""
import sys

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


ABILITY_ROW_SUFFIX = "Hud Row"


class Canvas(object):
    """Los hijos directos del Canvas, con su activeSelf."""

    def __init__(self):
        self.hijos = []     # lista de [nombre, activo]

    def add(self, nombre, activo=True):
        self.hijos.append([nombre, activo])

    def estado(self):
        return {n: a for n, a in self.hijos}

    def get(self, nombre):
        for h in self.hijos:
            if h[0] == nombre:
                return h
        return None


class Hider(object):
    """`GameplayHudHider`."""

    def __init__(self, ingenuo=False):
        self.hidden = []
        self.ingenuo = ingenuo

    def hide(self, canvas, keep):
        if self.hidden:
            return                      # ya escondido: no se pisa la lista

        for h in canvas.hijos:
            nombre, activo = h

            if nombre == keep:
                continue
            if not activo:
                continue
            if nombre.endswith(ABILITY_ROW_SUFFIX):
                continue

            h[1] = False
            self.hidden.append(nombre)

    def show(self, canvas):
        if self.ingenuo:
            # El bug: prender TODO en vez de solo lo que uno apago.
            for h in canvas.hijos:
                h[1] = True
            self.hidden = []
            return

        for nombre in self.hidden:
            h = canvas.get(nombre)
            if h is not None:
                h[1] = True

        self.hidden = []


def canvas_tipico():
    c = Canvas()
    c.add("MenuPanel", True)
    c.add("Player HUD", True)
    c.add("Text", True)
    c.add("ShopPanel", False)          # la tienda arranca cerrada
    c.add("TopHud", True)
    c.add("ArrowTypeHud", True)
    c.add("Minimapa", True)
    c.add("BarraRapidaDeTienda", True)
    c.add("TowerProgressHud", True)
    c.add("BotonDePruebaLibro", True)
    for n in ("Auto Dagger Hud Row", "Dash Hud Row", "Sombra Hud Row"):
        c.add(n, True)
    c.add("Fila Libro De Prueba", True)
    return c


print("=" * 74)
print("Tarea 1 — HUD del juego al abrir un minijuego")
print("=" * 74)

# ===================================================================
# 1, 2, 3 y 4. El ciclo completo de abrir y cerrar.
# ===================================================================
canvas = canvas_tipico()
antes = canvas.estado()

hider = Hider()

# `AbilityBookWindow.Open` crea la ventana ANTES de `Build`.
canvas.add("LibroDeHabilidades", True)

# `Build`: primero esconder, despues abrir la vista previa.
hider.hide(canvas, keep="LibroDeHabilidades")
canvas.add("VistaDelJugador", True)

durante = canvas.estado()

print("")
print("  con el minijuego abierto:")
for n, a in durante.items():
    marca = "VISIBLE" if a else "oculto "
    print("    %-26s %s" % (n, marca))

chequear(durante["LibroDeHabilidades"],
         "la ventana del minijuego se escondio a si misma")
chequear(durante["VistaDelJugador"],
         "la vista previa se escondio: el jugador no puede ver que le pasa "
         "al mago")

for n in ("MenuPanel", "Player HUD", "Text", "TopHud", "ArrowTypeHud",
          "TowerProgressHud", "Minimapa", "BarraRapidaDeTienda"):
    chequear(not durante[n], "'%s' siguio visible con el minijuego abierto" % n)

for n in ("Auto Dagger Hud Row", "Dash Hud Row", "Sombra Hud Row"):
    chequear(durante[n],
             "el ocultador apago la fila '%s': de esas se encarga el styler "
             "corriendolas fuera de pantalla" % n)

# ---- cerrar
canvas.get("VistaDelJugador")[1] = False     # PlayerPreviewWindow.Close
hider.show(canvas)
canvas.get("LibroDeHabilidades")[1] = False  # Destroy(root)

despues = canvas.estado()

print("")
print("  al cerrar, lo que no volvio a su estado:")
diferencias = [n for n in antes if antes[n] != despues[n]]
for n in diferencias:
    print("    %-26s antes=%s despues=%s" % (n, antes[n], despues[n]))
if not diferencias:
    print("    (ninguno)")

chequear(not diferencias,
         "%d elementos no volvieron a su estado: %s"
         % (len(diferencias), diferencias))

chequear(not despues["ShopPanel"],
         "la tienda, que estaba cerrada, quedo abierta al cerrar el "
         "minijuego")

# ===================================================================
# 5. Esconder dos veces.
# ===================================================================
print("")
print("-" * 74)

canvas = canvas_tipico()
antes = canvas.estado()

hider = Hider()
hider.hide(canvas, keep=None)
primera = list(hider.hidden)
hider.hide(canvas, keep=None)      # segunda vez: no debe pisar la lista

chequear(hider.hidden == primera,
         "la segunda llamada a Hide piso la lista original")

hider.show(canvas)
chequear(canvas.estado() == antes,
         "tras esconder dos veces y devolver, el HUD no volvio a su estado")

print("   esconder dos veces y devolver: el HUD vuelve igual   OK")

# ===================================================================
# 6. Devolver sin haber escondido.
# ===================================================================
canvas = canvas_tipico()
antes = canvas.estado()

Hider().show(canvas)

chequear(canvas.estado() == antes,
         "devolver sin haber escondido cambio el estado del HUD")

print("   devolver sin esconder: no cambia nada                OK")

# ===================================================================
# Dientes: la version ingenua.
# ===================================================================
print("")
print("-" * 74)
print("Control: prender todo al volver")

canvas = canvas_tipico()
antes = canvas.estado()

ingenuo = Hider(ingenuo=True)
canvas.add("LibroDeHabilidades", True)
ingenuo.hide(canvas, keep="LibroDeHabilidades")
ingenuo.show(canvas)

tienda_abierta = canvas.get("ShopPanel")[1]

print("   la tienda quedo %s  %s"
      % ("ABIERTA" if tienda_abierta else "cerrada",
         "(el bug, como se esperaba)" if tienda_abierta else "<-- no detecta nada"))

chequear(tienda_abierta,
         "el control no reproduce el bug: la regla de 'solo devolver lo "
         "propio' no estaria probada")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - el HUD se va entero y vuelve exactamente como estaba")
