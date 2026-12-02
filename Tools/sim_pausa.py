# -*- coding: utf-8 -*-
"""Recorre TODAS las secuencias de acciones posibles sobre un desafio de
librero y comprueba que ni los estados ni el reloj se dupliquen.

POR QUE ESTO Y NO UNA LECTURA ATENTA. Los dos pedidos dificiles de este
minijuego son del mismo tipo:

  - "evita duplicar estados o permitir que el minijuego quede activo y pausado
    simultaneamente"
  - "evita que el temporizador se reinicie o duplique accidentalmente al
    cerrar y volver a abrir el libro"

Ninguno de los dos se ve leyendo, porque no estan en ninguna linea: aparecen en
una SECUENCIA — abrir, correr, cerrar, abrir, pausar, reanudar, correr — y hay
diez acciones que se pueden encadenar en cualquier orden. A mano se prueban
cinco caminos; aca se prueban todos los de hasta seis pasos, mas de dos
millones, con y sin refugio.

El modelo sigue a BalanceMiniGame paso por paso:

  - CORRIENDO es "existe el objeto".  PAUSADO es "existe la anotacion".
  - `Pause` es el unico que escribe la anotacion; `Create` y `Discard` los
    unicos que la borran.  `OnDestroy` no guarda nada.
  - Cerrar el libro solo suelta la vista: el desafio y su reloj siguen.
  - El reloj vive en el objeto del desafio, asi que abrir y cerrar no lo tocan;
    pausar lo guarda y reanudar lo devuelve donde estaba.
  - Con el libro cerrado, un peligro no cuesta un intento, cuesta el desafio —
    salvo bajo techo.

Lo que NO modela: el ciclo de vida de Unity. De ahi salieron dos arreglos que
hubo que encontrar leyendo — el filtro `DetachFrom` (los `Destroy` diferidos
dejan dos enlaces vivos por un cuadro) y la guarda de `Detach` durante
`TimeOutRoutine` (cerrar el libro en medio del medio segundo de explosion
mataba la corrutina que tenia que avisar). Aca las acciones son instantaneas:
esto cubre la maquina de estados y el reloj, no los cuadros intermedios.
"""
import itertools
import sys

# BalanceMiniGame.TimeLimit
LIMITS = {0: 360.0, 1: 300.0, 2: 240.0}
NAMES = {0: "Facil", 1: "Normal", 2: "Dificil"}

# Lo que avanza el reloj una accion de "correr".
STEP = 150.0

ACTIONS = ("abrir", "cerrar", "pausar", "reanudar", "peligro", "ganar",
           "recargar", "correr", "reintentar", "cambiar")


class World(object):
    """El estado completo: lo que corre, lo que esta anotado y el reloj."""

    def __init__(self):
        self.live = None          # {id, attended, finished, sheltered, elapsed, diff, seed}
        self.session = None       # {id, elapsed, diff, seed}
        self.menu = None          # None | "dificultad" | "pausa" | "gameover"
        self.book = False
        self.lost = 0             # desafios perdidos con el libro cerrado
        self.timeouts = 0         # cuantas veces se agoto el tiempo
        self.next_id = 1

        # id -> el mayor `elapsed` que se le vio nunca. Es la red que atrapa un
        # reloj que se reinicia: si el de un intento baja, salta.
        self.clocks = {}
        self.sheltered = False

        # Para comprobar que reintentar repite el mapa y cambiar dificultad no.
        self.last_seed = None
        self.last_diff = None
        self.retry_kept_map = None
        self.change_made_new_map = None

    # ------------------------------------------------------------- helpers

    def create(self, diff, seed, saved):
        """BalanceMiniGame.Create — el unico que borra la anotacion."""
        if saved is not None:
            ident, elapsed = saved["id"], saved["elapsed"]
        else:
            ident, elapsed = self.next_id, 0.0
            self.next_id += 1

        self.session = None
        self.live = {
            "id": ident, "attended": True, "finished": False,
            "sheltered": self.sheltered, "elapsed": elapsed,
            "diff": diff, "seed": seed,
        }
        self.menu = None
        self.clocks.setdefault(ident, elapsed)

    def release_view(self):
        """BalanceMiniGame.ReleaseView — sin ninguna decision adentro."""
        if self.live is not None:
            self.live["attended"] = False

    def discard(self):
        """BalanceMiniGame.Discard — ganado, perdido o descartado."""
        self.session = None
        self.live = None

    def pause(self):
        """BalanceMiniGame.Pause — el unico que escribe la anotacion."""
        if self.live is None:
            return
        if self.live["finished"]:
            self.discard()
            return

        self.session = {
            "id": self.live["id"], "elapsed": self.live["elapsed"],
            "diff": self.live["diff"], "seed": self.live["seed"],
        }
        self.release_view()
        self.live = None

    # ------------------------------------------------------------- acciones

    def abrir(self):
        """El libro se abre. BalanceMiniGame.Show."""
        self.book = True

        # 1) sigue corriendo -> se reengancha, sin menu y sin respiro
        if self.live is not None:
            self.live["attended"] = True
            self.menu = None
            return "reengancha"

        # 2) pausado -> cartel de pausa, y NO se crea nada todavia
        if self.session is not None:
            self.menu = "pausa"
            return "menu de pausa"

        # 3) nada -> se pregunta la dificultad antes de armar nada
        self.menu = "dificultad"
        return "menu de dificultad"

    def cerrar(self):
        """El libro se cierra. El desafio NO se toca."""
        self.book = False
        self.menu = None

        if self.live is None:
            return "nada"
        if not self.live["attended"]:
            return "ya suelto"

        self.release_view()

        if self.live["finished"]:
            self.discard()
            return "ganado, descartado"

        return "sigue corriendo"

    def pausar(self):
        """El boton PAUSA."""
        if self.live is None or not self.live["attended"]:
            return "no hay nada que pausar"

        # Un desafio ganado no se pausa: `Win` esconde el boton. Lo encontro
        # este mismo simulador — la secuencia abrir -> ganar -> PAUSA tiraba
        # el desafio y dejaba la pagina en blanco.
        if self.live["finished"]:
            return "no se pausa un desafio ganado"

        self.pause()
        self.menu = "pausa" if self.book else None
        return "pausado"

    def reanudar(self):
        """El boton REANUDAR del cartel de pausa."""
        if self.menu != "pausa" or self.session is None:
            return "no hay cartel de pausa"

        s = self.session
        self.create(s["diff"], s["seed"], s)
        return "reanudado"

    def cambiar(self):
        """Elegir dificultad: desde el cartel de dificultad o desde el Game
        Over. Siempre sortea mapa nuevo."""
        if self.menu not in ("dificultad", "gameover"):
            return "no hay donde elegir"

        diff = 1
        seed = self.next_id * 1000 + 7          # uno distinto cada vez

        if self.menu == "gameover":
            self.change_made_new_map = (seed != self.last_seed)

        self.create(diff, seed, None)
        return "dificultad elegida"

    def reintentar(self):
        """VOLVER A INTENTARLO: mismo mapa, misma dificultad, reloj de cero."""
        if self.menu != "gameover":
            return "no hay Game Over"

        self.retry_kept_map = (self.last_seed is not None)
        self.create(self.last_diff, self.last_seed, None)
        return "reintentado"

    def correr(self):
        """Pasa el tiempo. El reloj solo avanza si el desafio existe y no
        termino — este con el libro abierto o cerrado."""
        if self.live is None or self.live["finished"]:
            return "el reloj no corre"

        self.live["elapsed"] += STEP

        if self.live["elapsed"] >= LIMITS[self.live["diff"]]:
            return self.agotar()

        return "corriendo"

    def agotar(self):
        """BalanceMiniGame.TimeOut — con sus dos cerrojos."""
        if self.live["finished"]:
            return "ya estaba terminado"

        self.timeouts += 1
        self.live["finished"] = True

        watched = self.live["attended"]
        self.last_seed = self.live["seed"]
        self.last_diff = self.live["diff"]

        self.release_view()
        self.discard()

        if not watched or not self.book:
            self.lost += 1
            return "SE ACABO EL TIEMPO (cartel)"

        self.menu = "gameover"
        return "SE ACABO EL TIEMPO (Game Over)"

    def peligro(self):
        """Un hueco, la lava o un meteorito."""
        if self.live is None or self.live["finished"]:
            return "nada"

        if self.live["attended"]:
            return "caida, otro intento"

        if self.live["sheltered"]:
            return "bajo techo, no pasa nada"

        self.lost += 1
        self.live["finished"] = True
        self.discard()
        return "DESAFIO PERDIDO"

    def ganar(self):
        if self.live is None or not self.live["attended"]:
            return "nada"

        self.live["finished"] = True
        return "ganado"

    def recargar(self):
        """Una recarga de escena se lleva lo que corre; la anotacion queda."""
        self.live = None
        self.book = False
        self.menu = None
        return "escena recargada"

    # ------------------------------------------------------------ invariantes

    def check(self, trail):
        where = " -> ".join(trail)

        # 1) LA INVARIANTE DEL PEDIDO: nunca corriendo y pausado a la vez.
        if self.live is not None and self.session is not None:
            raise AssertionError("corriendo Y pausado a la vez tras %s" % where)

        # 2) Un cartel de pausa sin anotacion no puede reanudar nada.
        if self.menu == "pausa" and self.session is None:
            raise AssertionError("cartel de pausa sin anotacion tras %s" % where)

        # 3) Un desafio enganchado con el libro cerrado haria que cerrar fuera
        #    gratis.
        if self.live is not None and self.live["attended"] and not self.book:
            raise AssertionError("enganchado con el libro cerrado tras %s" % where)

        # 4) EL RELOJ NO SE REINICIA NI RETROCEDE. Se mira por intento: el de
        #    uno nuevo empieza en cero, pero el de ESTE intento no puede bajar
        #    nunca, pase lo que pase con el libro.
        if self.live is not None:
            ident, now = self.live["id"], self.live["elapsed"]
            if now < self.clocks.get(ident, 0.0):
                raise AssertionError(
                    "el reloj del intento %d retrocedio tras %s" % (ident, where))
            self.clocks[ident] = now

        if self.session is not None:
            ident, now = self.session["id"], self.session["elapsed"]
            if now < self.clocks.get(ident, 0.0):
                raise AssertionError(
                    "el reloj pausado del intento %d retrocedio tras %s" % (ident, where))
            self.clocks[ident] = now

        # 5) Durante el Game Over no puede quedar nada corriendo.
        if self.menu == "gameover" and self.live is not None:
            raise AssertionError("Game Over con el desafio todavia vivo tras %s" % where)


def explore(depth):
    checked = 0

    for sheltered in (False, True):
        for length in range(1, depth + 1):
            for combo in itertools.product(ACTIONS, repeat=length):
                w = World()
                w.sheltered = sheltered
                trail = []

                for action in combo:
                    getattr(w, action)()
                    trail.append(action)
                    w.check(trail)

                checked += 1

    return checked


def criterios():
    rows = []

    def empezar():
        w = World()
        w.abrir()                 # cartel de dificultad
        w.cambiar()               # se elige y arranca
        return w

    # ---- los de la tarea anterior, que siguen valiendo ----
    w = empezar()
    w.cerrar()
    corriendo = w.live is not None
    perdido = w.peligro() == "DESAFIO PERDIDO"
    rows.append(("cerrar sin pausar mantiene el riesgo",
                 corriendo and perdido and w.session is None))

    w = empezar()
    w.pausar()
    w.cerrar()
    protegido = w.live is None and w.session is not None
    w.peligro()
    rows.append(("pausar antes de cerrar protege el progreso",
                 protegido and w.session is not None))

    w = World()
    w.sheltered = True
    w.abrir()
    w.cambiar()
    w.cerrar()
    w.peligro()
    w.peligro()
    rows.append(("la zona segura permite cerrar sin consecuencias",
                 w.live is not None and w.lost == 0))

    w = empezar()
    w.cerrar()
    rows.append(("reabrir un desafio activo entra directo, sin menu",
                 w.abrir() == "reengancha" and w.menu is None))

    w = empezar()
    w.pausar()
    w.cerrar()
    rows.append(("reabrir un desafio pausado muestra el cartel de pausa",
                 w.abrir() == "menu de pausa" and w.live is None))

    # ---- los del reloj ----
    w = empezar()
    w.correr()
    antes = w.live["elapsed"]
    w.cerrar()
    w.abrir()
    rows.append(("cerrar y reabrir NO reinicia el reloj",
                 w.live["elapsed"] == antes))

    # En Facil (6:00) entran dos pasos de 150s sin agotarse, que es lo que hace
    # falta para ver avanzar el reloj con el libro cerrado SIN que el intento
    # se termine en el camino.
    w = empezar()
    w.live["diff"] = 0
    w.correr()
    antes = w.live["elapsed"]
    w.cerrar()
    w.correr()                    # el libro cerrado: sigue corriendo
    rows.append(("con el libro cerrado el reloj sigue corriendo",
                 w.live is not None and w.live["elapsed"] > antes))

    w = empezar()
    w.correr()
    w.pausar()
    antes = w.session["elapsed"]
    w.correr()                    # pausado: no corre
    w.cerrar()
    w.abrir()
    w.reanudar()
    rows.append(("pausado el reloj se detiene y reanuda donde estaba",
                 w.live["elapsed"] == antes))

    # ---- el Game Over ----
    w = empezar()
    w.correr()
    w.correr()                    # 300 >= 300 en Normal
    rows.append(("agotar el tiempo con el libro abierto da Game Over",
                 w.menu == "gameover" and w.live is None and w.timeouts == 1))

    w = empezar()
    w.correr()
    w.correr()
    rows.append(("durante el Game Over no queda nada corriendo",
                 w.live is None and w.session is None))

    w = empezar()
    w.correr()
    w.correr()
    semilla = w.last_seed
    w.reintentar()
    rows.append(("volver a intentarlo repite el mapa y pone el reloj a cero",
                 w.retry_kept_map and w.live is not None
                 and w.live["elapsed"] == 0.0 and w.live["seed"] == semilla))

    w = empezar()
    w.correr()
    w.correr()
    w.cambiar()
    rows.append(("cambiar la dificultad sortea un mapa nuevo",
                 w.change_made_new_map and w.live is not None))

    w = empezar()
    w.cerrar()
    w.correr()
    w.correr()
    rows.append(("agotar el tiempo con el libro cerrado pierde el desafio",
                 w.live is None and w.session is None and w.lost == 1))

    return rows


def ventana_de_riesgo():
    """Cuanto tarda en morir un Centro dejado a la intemperie.

    ES EL NUMERO QUE DECIDE SI "CERRAR SIN PAUSAR" ES UNA DECISION O UNA
    TRAMPA. Con el libro cerrado nadie puede golpear al Centro, asi que frena
    solo y se queda quieto; el meteorito apunta a donde ESTA y el radio del
    golpe es de 1.1 casillas, o sea que a una bola quieta no la falla.

    El reloj del meteorito ya venia corriendo al cerrarse el libro, asi que lo
    que falta para el proximo esta repartido entre 0 y el intervalo: en
    promedio, la mitad. Despues hay 1.6 segundos de aviso (que el jugador no
    ve, porque el libro esta cerrado) y cae.
    """
    TELEGRAPH = 1.6

    print("ventana de riesgo con el libro cerrado (fuera de un refugio)")
    print()
    print("%-9s %10s %9s %9s %9s %10s" %
          ("dificultad", "intervalo", "peor", "promedio", "mejor", "reloj"))
    print("-" * 62)

    for code, interval in ((0, 9.0), (1, 6.5), (2, 4.0)):
        limit = int(LIMITS[code])
        print("%-9s %9.1fs %8.1fs %8.1fs %8.1fs %9s" %
              (NAMES[code], interval, TELEGRAPH, interval / 2 + TELEGRAPH,
               interval + TELEGRAPH, "%d:%02d" % (limit // 60, limit % 60)))

    print()
    print("al arrancar o reanudar hay 3.0s de gracia (ResumeFreeze + 0.5),")
    print("asi que cerrar en el primer respiro no cuesta nada.")
    print()


def main():
    print("maquina de estados y reloj del desafio de librero")
    print()

    depth = 6
    try:
        checked = explore(depth)
    except AssertionError as e:
        print("INVARIANTE ROTA: %s" % e)
        return 1

    print("secuencias de hasta %d pasos exploradas: %d" % (depth, checked))
    print("  - nunca corriendo y pausado a la vez")
    print("  - nunca un cartel de pausa sin anotacion que reanudar")
    print("  - nunca un desafio enganchado con el libro cerrado")
    print("  - el reloj de un intento nunca retrocede ni se reinicia")
    print("  - nunca queda algo corriendo detras del Game Over")
    print()

    ventana_de_riesgo()

    ok = True
    for label, passed in criterios():
        print("  [%s] %s" % ("OK" if passed else "FALLA", label))
        ok = ok and passed

    print()
    print("RESULTADO: " + ("OK" if ok else "FALLA"))
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
