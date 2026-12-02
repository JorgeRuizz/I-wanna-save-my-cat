# -*- coding: utf-8 -*-
"""Recorre todas las secuencias posibles sobre la pantalla de partidas y
comprueba que nada arranque el juego mientras hay un nombre sin confirmar.

EL BUG QUE ESTO VIGILA. Al apretar "PARTIDA NUEVA" aparece un campo para
escribirle el nombre a la partida, y el tutorial arrancaba antes de que el
jugador lo confirmara, llevandose la ventana puesta.

La causa de fondo no era una linea mal escrita: era que el tutorial esperaba a
`SaveSlotPanel.IsOpen` —"existe un panel ahora mismo"— cuando la pregunta
correcta es "el jugador ya eligio con que partida juega". Las dos se parecen y
se separan justo en el momento del bug: mientras se escribe un nombre, el
jugador NO eligio todavia, y el panel puede dejar de existir por varios
caminos.

Por eso esto se comprueba como secuencia y no leyendo: el error vive en el
ORDEN de las cosas (abrir, partida nueva, clic en otra ranura, confirmar), no
en ninguna linea suelta.

El modelo sigue a SaveSlotPanel:

  - `IsNamingRun` es `editingSlot >= 0` y sobrevive a `Rebuild`.
  - `Close` se niega a cerrar mientras haya un nombre pendiente.
  - Mientras se nombra, el resto de los botones del panel se van por un
    `return`.
  - Confirmar un nombre NUEVO arranca la partida; confirmar un RENOMBRE vuelve
    a la lista.
  - `BlocksRunStart` es la compuerta que miran el tutorial del techo y la
    presentacion del nivel.
"""
import itertools
import sys

ACTIONS = ("abrir", "partida_nueva", "lapiz", "confirmar",
           "clic_vacia", "clic_cargable", "borrar", "tick")


class Panel(object):
    def __init__(self):
        self.is_open = False
        self.editing_slot = -1
        self.naming_new_run = False
        self.active_slot = -1

        # Lo que de verdad importa: si el juego ya arranco.
        self.run_started = False
        # Cuantas veces arranco una partida con un nombre a medio escribir.
        self.started_while_naming = 0
        # La ranura activa en el instante en que se empezo a escribir el
        # nombre: mientras se escribe, nadie mas puede moverla.
        self.active_at_naming = -1

    # --------------------------------------------------------------- estado

    @property
    def naming(self):
        return self.editing_slot >= 0

    def blocks_run_start(self):
        """SaveSlotPanel.BlocksRunStart."""
        return self.is_open or self.naming

    def close(self):
        """SaveSlotPanel.Close — se niega con un nombre pendiente."""
        if self.naming:
            return False

        self.editing_slot = -1
        self.naming_new_run = False
        self.is_open = False
        return True

    # -------------------------------------------------------------- acciones

    def abrir(self):
        if self.is_open:
            return "ya estaba"
        self.is_open = True
        return "panel abierto"

    def partida_nueva(self):
        if not self.is_open or self.naming:
            return "no corresponde"
        self.editing_slot = 1
        self.naming_new_run = True
        self.active_at_naming = self.active_slot
        return "nombrando"

    def lapiz(self):
        if not self.is_open or self.naming:
            return "no corresponde"
        self.editing_slot = 0
        self.naming_new_run = False
        self.active_at_naming = self.active_slot
        return "renombrando"

    def confirmar(self):
        if not self.is_open or not self.naming:
            return "no hay nada que confirmar"

        slot = self.editing_slot
        was_new = self.naming_new_run

        self.editing_slot = -1
        self.naming_new_run = False

        if not was_new:
            return "renombrado"

        self.active_slot = slot
        self.close()
        return "partida nueva confirmada"

    def clic_vacia(self):
        if not self.is_open:
            return "no hay panel"
        if self.naming:
            return "inerte mientras se nombra"
        self.active_slot = 2
        self.close()
        return "ranura vacia elegida"

    def clic_cargable(self):
        if not self.is_open:
            return "no hay panel"
        if self.naming:
            return "inerte mientras se nombra"
        self.active_slot = 0
        self.close()
        return "partida cargada"

    def borrar(self):
        if not self.is_open:
            return "no hay panel"
        if self.naming:
            return "inerte mientras se nombra"
        return "borrada"

    def tick(self):
        """Un cuadro de la espera del tutorial / de la presentacion del nivel.

        La espera corre UNA sola vez, antes de empezar. Reabrir el panel desde
        el menu con la partida ya en curso es otra cosa y no vuelve a pasar por
        aca.
        """
        if self.run_started:
            return "la partida ya estaba en curso"

        if self.blocks_run_start():
            return "esperando"

        if self.naming:
            self.started_while_naming += 1

        self.run_started = True
        return "la partida arranco"

    # ----------------------------------------------------------- invariantes

    def check(self, trail):
        where = " -> ".join(trail)

        # LA INVARIANTE DEL BUG: la partida no arranca con un nombre pendiente.
        if self.started_while_naming:
            raise AssertionError("arranco con un nombre a medio escribir tras %s" % where)

        # Un nombre pendiente obliga a que la ventana siga abierta.
        if self.naming and not self.is_open:
            raise AssertionError("nombre pendiente sin ventana tras %s" % where)

        # Una ranura no se puede elegir sola mientras se escribe un nombre: el
        # resto del panel esta inerte.
        if self.naming and self.active_slot != self.active_at_naming:
            raise AssertionError("cambio la ranura activa mientras se nombraba tras %s" % where)


def explore(depth):
    checked = 0

    for length in range(1, depth + 1):
        for combo in itertools.product(ACTIONS, repeat=length):
            p = Panel()
            trail = []

            for action in combo:
                getattr(p, action)()
                trail.append(action)
                p.check(trail)

            checked += 1

    return checked


def criterios():
    rows = []

    # El criterio de aceptacion, tal cual: escribir y confirmar sin que nada
    # arranque antes.
    p = Panel()
    p.abrir()
    p.partida_nueva()
    antes = []
    for _ in range(20):               # el jugador escribe, cuadro a cuadro
        p.tick()
        antes.append(p.run_started)
    rows.append(("mientras se escribe el nombre, nada arranca",
                 not any(antes) and p.naming and p.is_open))

    p.confirmar()
    p.tick()
    rows.append(("al confirmar con el check, la partida arranca",
                 p.run_started and not p.naming and not p.is_open))

    rows.append(("confirmar deja activa la ranura recien bautizada",
                 p.active_slot == 1))

    # Nada del panel puede cerrar la ventana mientras se nombra.
    p = Panel()
    p.abrir()
    p.partida_nueva()
    p.clic_vacia()
    p.clic_cargable()
    p.borrar()
    p.lapiz()
    p.partida_nueva()
    rows.append(("ningun boton del panel interrumpe el nombre",
                 p.is_open and p.naming and p.editing_slot == 1
                 and p.active_slot == -1 and not p.run_started))

    # Renombrar es otra cosa: vuelve a la lista, no arranca nada.
    p = Panel()
    p.abrir()
    p.lapiz()
    p.confirmar()
    p.tick()
    rows.append(("renombrar vuelve a la lista sin arrancar la partida",
                 p.is_open and not p.naming and not p.run_started))

    # Y el camino de siempre sigue funcionando.
    p = Panel()
    p.abrir()
    p.clic_cargable()
    p.tick()
    rows.append(("cargar una partida existente sigue arrancando",
                 p.run_started and p.active_slot == 0))

    p = Panel()
    p.abrir()
    p.clic_vacia()
    p.tick()
    rows.append(("elegir una ranura vacia sigue arrancando",
                 p.run_started and p.active_slot == 2))

    # Sin panel, nada bloquea: el que nunca guardo juega directo.
    p = Panel()
    p.tick()
    rows.append(("sin pantalla de partidas, el tutorial arranca igual",
                 p.run_started))

    return rows


def main():
    print("pantalla de partidas: nombrar antes de empezar")
    print()

    depth = 7
    try:
        checked = explore(depth)
    except AssertionError as e:
        print("INVARIANTE ROTA: %s" % e)
        return 1

    print("secuencias de hasta %d pasos exploradas: %d" % (depth, checked))
    print("  - la partida nunca arranca con un nombre a medio escribir")
    print("  - un nombre pendiente nunca se queda sin ventana")
    print("  - nadie cambia la ranura activa mientras se escribe un nombre")
    print()

    ok = True
    for label, passed in criterios():
        print("  [%s] %s" % ("OK" if passed else "FALLA", label))
        ok = ok and passed

    print()
    print("RESULTADO: " + ("OK" if ok else "FALLA"))
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
