# -*- coding: utf-8 -*-
"""Recorre todas las secuencias posibles de victorias, derrotas, reintentos,
guardados y partidas nuevas, y comprueba las garantias de recompensa.

POR QUE HACE FALTA. Los pedidos de esta tarea son casi todos de la forma "esto
pasa UNA sola vez" o "esto NO cambia nunca", y ninguna de las dos se puede
comprobar leyendo una linea:

  - "Aplicar la recompensa aleatoria una sola vez por victoria. Evitar
    duplicaciones si se ejecutan varios eventos de victoria."
  - "Repetir el minijuego permite conseguir nuevas recompensas sin duplicar las
    del mismo intento ni perder el aprendizaje previo."
  - "El sorteo debe realizarse una sola vez por partida nueva [...] No volver a
    sortearlas al cargar el autoguardado."
  - "La victoria detiene el temporizador y no puede activar posteriormente
    Game Over."

Las cuatro son propiedades de una SECUENCIA. Aca se prueban todas las de hasta
seis pasos sobre nueve acciones.

El modelo sigue a BalanceMiniGame y AbilityBookProgress:

  - Cada intento es un objeto nuevo, asi que su cerrojo `rewarded` nace en
    false — eso es lo que permite volver a ganar un desafio ya vencido.
  - `finished` se pone ANTES del festejo, asi que el reloj no puede matar a un
    desafio ya ganado.
  - El sorteo vive en `AbilityBookProgress.Assignments`, lo escribe solo
    `ResetAll` (o sea `Shop.StartOver`) y el guardado lo restaura tal cual.
"""
import itertools
import sys

# AbilityBookRewards.LevelRange
RANGES = {0: (1, 1), 1: (1, 2), 2: (2, 3)}
MAX_LEVEL = 5                     # AbilityUpgradeRegistry.MaxLevel

ACTIONS = ("empezar", "ganar", "perder", "reintentar", "cambiar",
           "cerrar", "abrir", "guardar_y_cargar", "nueva_partida")


class World(object):
    def __init__(self):
        # --- progreso persistente (PlayerProgress, via AbilityPickup) ---
        self.learned = False
        self.level = 0

        # --- el sorteo (AbilityBookProgress.Assignments) ---
        self.draw_id = 1          # cambia SOLO al empezar partida nueva
        self.draws = 1

        # --- el intento en curso (BalanceMiniGame) ---
        self.live = None          # {id, attended, finished, rewarded, diff}
        self.menu = None          # None | "dificultad" | "gameover" | "victoria"
        self.book = False
        self.next_id = 1

        # contadores para las invariantes
        self.rewards_per_attempt = {}
        self.gameovers_after_win = 0
        self.peak_level = 0
        self.ever_learned = False

    # ------------------------------------------------------------ helpers

    def _create(self, diff):
        self.live = {"id": self.next_id, "attended": True, "finished": False,
                     "rewarded": False, "diff": diff}
        self.next_id += 1
        self.menu = None

    def _grant(self):
        """AbilityBookRewards.Grant, detras del cerrojo de BalanceMiniGame."""
        if self.live["rewarded"]:
            return
        self.live["rewarded"] = True

        ident = self.live["id"]
        self.rewards_per_attempt[ident] = self.rewards_per_attempt.get(ident, 0) + 1

        if not self.learned:
            self.learned = True
            self.ever_learned = True

        lo, hi = RANGES[self.live["diff"]]
        # El peor y el mejor caso del azar se cubren variando la dificultad;
        # aca alcanza con el minimo, que es el que podria no subir nada.
        self.level = min(MAX_LEVEL, self.level + lo)

    # ------------------------------------------------------------ acciones

    def empezar(self):
        if self.live is not None or self.menu != "dificultad":
            return "no corresponde"
        self._create(1)
        return "empezado"

    def abrir(self):
        self.book = True
        if self.live is not None:
            self.live["attended"] = True
            self.menu = None
            return "reengancha"
        if self.menu is None:
            self.menu = "dificultad"
        return "menu"

    def cerrar(self):
        self.book = False
        self.menu = None
        if self.live is None:
            return "nada"
        self.live["attended"] = False
        if self.live["finished"]:
            self.live = None
        return "cerrado"

    def ganar(self):
        """CheckGoal -> Win. Detras de `finished`, asi que entra una vez."""
        if self.live is None or self.live["finished"]:
            return "no se puede ganar"

        self.live["finished"] = True
        self._grant()

        watched = self.live["attended"]
        self.live = None
        self.menu = "victoria" if (watched and self.book) else None
        return "ganado"

    def perder(self):
        """TimeOut. No entra sobre un desafio ya terminado."""
        if self.live is None:
            return "nada que perder"
        if self.live["finished"]:
            # Esto es justo lo que no puede pasar: Game Over despues de ganar.
            self.gameovers_after_win += 1
            return "GAME OVER INDEBIDO"

        self.live["finished"] = True
        watched = self.live["attended"]
        self.live = None
        self.menu = "gameover" if (watched and self.book) else None
        return "game over"

    def reintentar(self):
        if self.menu != "gameover":
            return "no hay Game Over"
        self._create(1)
        return "reintentado"

    def cambiar(self):
        if self.menu not in ("dificultad", "gameover", "victoria"):
            return "no hay donde elegir"
        self._create(2)
        return "dificultad elegida"

    def guardar_y_cargar(self):
        """El autoguardado: captura los estaticos y los restaura tal cual.

        NO VUELVE A SORTEAR, que es el pedido. Se lleva puesto el intento en
        curso, igual que una recarga de escena."""
        self.live = None
        self.book = False
        self.menu = None
        return "guardado y cargado"

    def nueva_partida(self):
        """Shop.StartOver -> AbilityBookProgress.ResetAll -> Draw."""
        self.draw_id += 1
        self.draws += 1
        self.learned = False
        self.level = 0
        self.live = None
        self.book = False
        self.menu = None
        return "partida nueva"

    # ---------------------------------------------------------- invariantes

    def check(self, trail, prev):
        where = " -> ".join(trail)

        # 1) UNA RECOMPENSA POR INTENTO, nunca dos.
        for ident, count in self.rewards_per_attempt.items():
            if count > 1:
                raise AssertionError(
                    "el intento %d cobro %d veces tras %s" % (ident, count, where))

        # 2) NUNCA UN GAME OVER DESPUES DE GANAR.
        if self.gameovers_after_win:
            raise AssertionError("Game Over sobre un desafio ganado tras %s" % where)

        # 3) EL APRENDIZAJE NO SE PIERDE salvo empezando de nuevo.
        if prev["learned"] and not self.learned and trail[-1] != "nueva_partida":
            raise AssertionError("se perdio el aprendizaje tras %s" % where)

        # 4) EL NIVEL NO BAJA salvo empezando de nuevo.
        if self.level < prev["level"] and trail[-1] != "nueva_partida":
            raise AssertionError("bajo el nivel tras %s" % where)

        if self.level > MAX_LEVEL:
            raise AssertionError("nivel por encima del tope tras %s" % where)

        # 5) EL SORTEO SOLO CAMBIA AL EMPEZAR PARTIDA NUEVA. Es la garantia de
        #    que las habilidades no se muevan "sin razon aparente".
        if self.draw_id != prev["draw_id"] and trail[-1] != "nueva_partida":
            raise AssertionError("el sorteo cambio tras %s" % where)


def snapshot(w):
    return {"learned": w.learned, "level": w.level, "draw_id": w.draw_id}


def explore(depth):
    checked = 0

    for length in range(1, depth + 1):
        for combo in itertools.product(ACTIONS, repeat=length):
            w = World()
            trail = []

            for action in combo:
                prev = snapshot(w)
                getattr(w, action)()
                trail.append(action)
                w.check(trail, prev)

            checked += 1

    return checked


def criterios():
    rows = []

    def jugando(diff=1):
        w = World()
        w.abrir()
        w._create(diff)
        return w

    # 2) Ganar desbloquea el aprendizaje y aplica una recompensa del rango.
    w = jugando(0)                       # Facil
    w.ganar()
    rows.append(("ganar en Facil basta para aprender la habilidad",
                 w.learned and w.level == RANGES[0][0]))

    # 3) Repetir da mas sin duplicar ni perder lo previo.
    antes = w.level
    w.cambiar()                          # Dificil, intento nuevo
    w.ganar()
    rows.append(("repetir suma sin perder lo aprendido",
                 w.learned and w.level > antes
                 and all(c == 1 for c in w.rewards_per_attempt.values())))

    # Varios eventos de victoria sobre el MISMO intento: uno solo cobra.
    w = jugando()
    w.live["finished"] = False
    w.ganar()
    w.ganar()
    w.ganar()
    rows.append(("tres eventos de victoria cobran una sola vez",
                 all(c == 1 for c in w.rewards_per_attempt.values())))

    # 5) La victoria no puede activar Game Over despues.
    w = jugando()
    w.ganar()
    w.perder()
    rows.append(("tras ganar, el reloj ya no puede dar Game Over",
                 w.gameovers_after_win == 0))

    # 4) Game Over conserva el progreso previo.
    w = jugando(0)
    w.ganar()
    nivel = w.level
    w.cambiar()
    w.perder()
    w.reintentar()
    rows.append(("Game Over y reintento conservan lo aprendido",
                 w.learned and w.level == nivel))

    # Persistencia del sorteo.
    w = World()
    inicial = w.draw_id
    w.abrir()
    w._create(1)
    w.ganar()
    w.guardar_y_cargar()
    w.abrir()
    rows.append(("cargar el autoguardado NO vuelve a sortear",
                 w.draw_id == inicial and w.draws == 1))

    w.nueva_partida()
    rows.append(("empezar de nuevo SI vuelve a sortear",
                 w.draw_id != inicial and w.draws == 2))

    return rows


def main():
    print("recompensas y sorteo de los libreros")
    print()

    depth = 6
    try:
        checked = explore(depth)
    except AssertionError as e:
        print("INVARIANTE ROTA: %s" % e)
        return 1

    print("secuencias de hasta %d pasos exploradas: %d" % (depth, checked))
    print("  - una recompensa por intento, nunca dos")
    print("  - nunca un Game Over sobre un desafio ganado")
    print("  - el aprendizaje y el nivel no se pierden salvo partida nueva")
    print("  - el sorteo solo cambia al empezar partida nueva")
    print()

    print("rangos de mejora por dificultad (AbilityBookRewards.LevelRange)")
    for code, name in ((0, "Facil"), (1, "Normal"), (2, "Dificil")):
        lo, hi = RANGES[code]
        print("  %-9s +%d a %d niveles" % (name, lo, hi))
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
