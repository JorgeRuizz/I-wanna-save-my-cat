# -*- coding: utf-8 -*-
"""Comprueba las reglas de romper huevos secretos y de su contador.

LO QUE SE PIDIO Y NO SE VE LEYENDO:

  - "una sola flecha los destruye instantaneamente"
  - "los golpes de daga y cualquier otro ataque deben ignorarlos"
  - "evitar impactos multiples o eventos duplicados que provoquen varias
    destrucciones del mismo huevo"
  - "antes de destruir el primer huevo, no mostrar ningun contador"

Las cuatro son propiedades de una SECUENCIA de golpes, no de una linea. El caso
que de verdad importa es el de dos flechas que llegan en el MISMO cuadro —una
rafaga triple, un rebote— porque `Destroy` de Unity no se cumple hasta el final
del cuadro y el huevo sigue ahi para recibir la segunda. Aca se prueban todas
las combinaciones.

Mirror de SecretEgg.OnTriggerEnter2D / Break y de
EggHuntProgress.NotifyBrokenAndAskForReward.
"""
import itertools
import sys

PLACED = 5                 # EggHuntProgress.EggsPerFloor


class Egg(object):
    def __init__(self):
        self.broken = False
        self.collider = True


class Floor(object):
    def __init__(self, placed=PLACED):
        self.eggs = [Egg() for _ in range(placed)]

        # EggHuntProgress
        self.placed = placed
        self.broken_count = 0
        self.reward_given = False
        self.counter_revealed = False

        # contadores de la comprobacion
        self.rewards = 0
        self.confetti = 0
        self.counter_shown_before_first = False

    # ------------------------------------------------------------ reglas

    @property
    def remaining(self):
        return max(0, self.placed - self.broken_count)

    def notify(self):
        """EggHuntProgress.NotifyBrokenAndAskForReward: cuenta y marca juntos."""
        self.broken_count += 1

        if self.reward_given:
            return False
        if self.placed <= 0 or self.broken_count < self.placed:
            return False

        self.reward_given = True
        return True

    # ------------------------------------------------------------ golpes

    def hit(self, index, weapon):
        """Un impacto sobre un huevo. Solo `arrow` hace algo."""
        egg = self.eggs[index]

        # El collider apagado no vuelve a disparar OnTriggerEnter2D.
        if not egg.collider:
            return "nada"

        # SOLO FLECHAS: `other.GetComponent<Arrow>() == null` -> return.
        if weapon != "arrow":
            return "ignorado"

        # El cerrojo: ya se rompio, la segunda flecha se va.
        if egg.broken:
            return "nada"

        egg.broken = True
        egg.collider = False

        self.confetti += 1
        self.counter_revealed = True

        if self.notify():
            self.rewards += 1

        return "roto"

    # ------------------------------------------------------- invariantes

    def check(self, trail):
        where = " -> ".join(trail)

        really_broken = sum(1 for e in self.eggs if e.broken)

        # 1) UN HUEVO, UNA CUENTA. La cuenta no puede adelantarse a los huevos
        #    rotos de verdad: si lo hiciera, dos flechas sobre el mismo huevo
        #    estarian contando dos.
        if self.broken_count != really_broken:
            raise AssertionError(
                "la cuenta dice %d y hay %d rotos tras %s"
                % (self.broken_count, really_broken, where))

        # 2) UN CONFETI POR HUEVO, ni dos ni ninguno.
        if self.confetti != really_broken:
            raise AssertionError(
                "%d confetis para %d huevos tras %s" % (self.confetti, really_broken, where))

        # 3) EL PREMIO, UNA SOLA VEZ.
        if self.rewards > 1:
            raise AssertionError("el premio salio %d veces tras %s" % (self.rewards, where))

        # 4) EL CONTADOR NO EXISTE HASTA EL PRIMER HUEVO.
        if self.counter_revealed and really_broken == 0:
            self.counter_shown_before_first = True
            raise AssertionError("contador visible sin romper nada tras %s" % where)

        # 5) LO QUE FALTA ES COHERENTE.
        if not (0 <= self.remaining <= self.placed):
            raise AssertionError("faltan %d de %d tras %s"
                                 % (self.remaining, self.placed, where))


def explore(depth):
    """Todas las secuencias de golpes de hasta `depth` pasos sobre un piso de
    tres huevos (suficiente para que haya 'ultimo' y sobren combinaciones)."""
    eggs = 3
    weapons = ("arrow", "daga", "otro")
    moves = [(i, w) for i in range(eggs) for w in weapons]

    checked = 0

    for length in range(1, depth + 1):
        for combo in itertools.product(moves, repeat=length):
            f = Floor(eggs)
            trail = []

            for (index, weapon) in combo:
                f.hit(index, weapon)
                trail.append("%s#%d" % (weapon, index))
                f.check(trail)

            checked += 1

    return checked


def criterios():
    rows = []

    # Una flecha rompe al instante.
    f = Floor()
    rows.append(("una flecha rompe el huevo", f.hit(0, "arrow") == "roto"))

    # La daga y lo demas, nada.
    f = Floor()
    f.hit(0, "daga")
    f.hit(0, "otro")
    rows.append(("la daga y el resto lo ignoran",
                 not f.eggs[0].broken and f.broken_count == 0))

    # Dos flechas en el mismo cuadro: un solo huevo.
    f = Floor()
    f.hit(1, "arrow")
    f.hit(1, "arrow")
    f.hit(1, "arrow")
    rows.append(("tres flechas al mismo huevo cuentan una",
                 f.broken_count == 1 and f.confetti == 1))

    # El contador aparece recien con el primero.
    f = Floor()
    f.hit(0, "daga")
    hidden = not f.counter_revealed
    f.hit(0, "arrow")
    rows.append(("el contador aparece con el primer huevo",
                 hidden and f.counter_revealed))

    # Y lo que muestra es lo que falta.
    rows.append(("muestra los que faltan", f.remaining == PLACED - 1))

    # El premio, en el ultimo y una sola vez.
    f = Floor()
    for i in range(PLACED):
        f.hit(i, "arrow")
    extra = f.notify()      # un sexto aviso, por las dudas
    rows.append(("el premio sale una vez, en el ultimo",
                 f.rewards == 1 and not extra and f.remaining == 0))

    return rows


def main():
    print("huevos secretos: un flechazo, un huevo, un confeti")
    print()

    depth = 5
    try:
        checked = explore(depth)
    except AssertionError as e:
        print("INVARIANTE ROTA: %s" % e)
        return 1

    print("secuencias de golpes de hasta %d pasos exploradas: %d" % (depth, checked))
    print("  - la cuenta nunca se adelanta a los huevos rotos de verdad")
    print("  - un confeti por huevo, ni dos ni ninguno")
    print("  - el premio nunca sale dos veces")
    print("  - el contador nunca aparece sin haber roto uno")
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
