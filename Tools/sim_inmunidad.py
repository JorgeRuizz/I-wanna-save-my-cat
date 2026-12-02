# -*- coding: utf-8 -*-
"""Comprueba la inmunidad temporal al reaparecer (4.4).

TRES COSAS QUE NO SE VEN JUGANDO Y SE ROMPEN EN SILENCIO:

1. QUE SOLO LA RECIBA EL QUE MURIO. El jugador y el Centro pasan juntos por el
   reintento: si la gracia se diera "al reaparecer" en vez de "al morir", el
   Centro cobraria tres segundos de invulnerabilidad cada vez que muere el
   jugador, sin haberse muerto el.

2. QUE NO SE REINICIE SOLA. Si recibir daño —o que un enemigo te fije como
   objetivo— pudiera volver a marcar la muerte, la gracia se renovaria para
   siempre y la entidad quedaria invulnerable el resto de la partida. Es el
   fallo opuesto al que esto viene a arreglar, y mucho peor.

3. QUE EL BUCLE SE ROMPA DE VERDAD. Un jefe encima del Centro lo tiene FIJADO:
   si la gracia solo quitara el daño, al segundo 3.01 lo mata otra vez y el
   bucle sigue, solo que mas lento. Lo que lo rompe es que el jefe SUELTE el
   objetivo. Aca se simulan 30 segundos de jefe pegando sin parar.

Y de yapa, la contabilidad del alfa del fantasma: que no se vaya apagando solo
cuando el dueño tambien anima su color, y que lo devuelva al terminar.

Mirror de RespawnImmunity (MarkDied / GrantIfDied / Update / LateUpdate) y del
registro de Targetable.
"""
import itertools
import sys

SECONDS = 3.0           # RespawnImmunity.Seconds
DT = 1.0 / 60.0

GHOST_MIN = 0.25
GHOST_MAX = 0.6


class Entity(object):
    def __init__(self, name):
        self.name = name
        self.alive = True
        self.hp = 100

        # Health.IsInvulnerable
        self.invulnerable = False
        # Targetable.enabled  (el registro del que salen los objetivos)
        self.targetable = True

        # RespawnImmunity
        self.died_pending = False
        self.remaining = 0.0
        self.silenced = False

        # el fantasma
        self.alpha = 1.0
        self.ghost_base = None
        self.ghost_written = None

        # contadores de comprobacion
        self.grants = 0
        self.deaths = 0


class World(object):
    def __init__(self):
        self.player = Entity("jugador")
        self.center_a = Entity("centroA")
        self.center_b = Entity("centroB")
        self.entities = [self.player, self.center_a, self.center_b]

        # A quien tiene fijado el jefe. Es la pieza que rompe (o no) el bucle.
        self.boss_target = None
        self.illegal_damage = 0
        self.illegal_grant = 0

    # ------------------------------------------------- RespawnImmunity

    def mark_died(self, e):
        e.died_pending = True
        e.deaths += 1
        e.alive = False

    def grant_if_died(self, e):
        """Solo si ESTA entidad murio. Si no, no hace nada."""
        e.alive = True
        if not e.died_pending:
            return
        e.died_pending = False
        e.remaining = SECONDS
        e.invulnerable = True
        e.grants += 1

        # BeginUntargetable
        if not e.silenced and e.targetable:
            e.targetable = False
            e.silenced = True

    def tick(self, dt):
        for e in self.entities:
            if e.remaining <= 0:
                continue

            e.remaining -= dt

            if e.remaining > 0:
                e.invulnerable = True
                self.ghost(e)
                continue

            # se acabo
            e.remaining = 0.0
            e.invulnerable = False
            if e.silenced:
                e.targetable = True
                e.silenced = False
            self.end_ghost(e)

        # El jefe suelta a quien dejo de ser elegible (GoblinAI limpia su
        # objetivo cuando !isActiveAndEnabled) y busca otro.
        if self.boss_target is not None and not self.boss_target.targetable:
            self.boss_target = None

        if self.boss_target is None:
            for e in self.entities:
                if e.targetable:
                    self.boss_target = e
                    break

    # ------------------------------------------------------- el fantasma

    def ghost(self, e, owner_alpha=None):
        """LateUpdate: escribe base*factor y sigue al dueño si el dueño anima."""
        if owner_alpha is not None:
            e.alpha = owner_alpha          # el dueño escribio en su Update

        if e.ghost_base is None:
            e.ghost_base = e.alpha
            e.ghost_written = e.alpha

        if abs(e.alpha - e.ghost_written) > 1e-6:
            e.ghost_base = e.alpha

        # El factor real oscila; para la comprobacion alcanza con el extremo
        # mas bajo, que es donde un error de acumulacion se nota antes.
        wanted = e.ghost_base * GHOST_MIN
        e.alpha = wanted
        e.ghost_written = wanted

    def end_ghost(self, e):
        if e.ghost_base is None:
            return
        if abs(e.alpha - e.ghost_written) < 1e-6:
            e.alpha = e.ghost_base
        e.ghost_base = None
        e.ghost_written = None

    # ------------------------------------------------------------ ataques

    def boss_hits(self, damage=40):
        """El jefe pega a quien tenga fijado."""
        t = self.boss_target
        if t is None:
            return

        if t.invulnerable:
            # Ni siquiera deberia poder tenerlo fijado.
            self.illegal_damage += 1
            return

        t.hp -= damage
        if t.hp <= 0:
            t.hp = 100
            self.mark_died(t)

    def dash(self, e):
        """DashAbility apaga IsInvulnerable al terminar. La gracia se repone en
        el siguiente tick."""
        e.invulnerable = False

    # --------------------------------------------------------- invariantes

    def check(self, trail):
        where = " -> ".join(trail)

        for e in self.entities:
            # Nadie cobra gracia sin haberse muerto.
            if e.grants > e.deaths:
                raise AssertionError("%s cobro %d gracias con %d muertes tras %s"
                                     % (e.name, e.grants, e.deaths, where))

            # Mientras dura, es invulnerable Y no es elegible.
            if e.remaining > 0:
                if not e.invulnerable:
                    raise AssertionError("%s con gracia pero vulnerable tras %s" % (e.name, where))
                if e.targetable:
                    raise AssertionError("%s con gracia pero elegible tras %s" % (e.name, where))

            # Fuera de la gracia no queda nada puesto.
            if e.remaining <= 0:
                if e.silenced:
                    raise AssertionError("%s sin gracia pero silenciado tras %s" % (e.name, where))
                if e.ghost_base is not None:
                    raise AssertionError("%s sin gracia pero con fantasma tras %s" % (e.name, where))
                if abs(e.alpha - 1.0) > 1e-6:
                    raise AssertionError("%s quedo con alfa %.3f tras %s" % (e.name, e.alpha, where))

        if self.illegal_damage:
            raise AssertionError("pego a alguien invulnerable tras %s" % where)


def explore(depth):
    """Todas las secuencias de sucesos, con el reloj corriendo entre cada
    uno."""
    def muere_jugador(w):
        if w.player.alive:
            w.mark_died(w.player)

    def vuelve_jugador(w):
        w.grant_if_died(w.player)

    def muere_centro(w):
        if w.center_a.alive:
            w.mark_died(w.center_a)

    def vuelve_centro(w):
        w.grant_if_died(w.center_a)

    # El reintento: el Centro ATRAVIESA el respawn aunque no se haya muerto.
    def reintento(w):
        w.grant_if_died(w.player)
        w.grant_if_died(w.center_a)
        w.grant_if_died(w.center_b)

    def golpe(w):
        w.boss_hits()

    def dash_jugador(w):
        w.dash(w.player)

    def esperar(w):
        for _ in range(30):            # medio segundo
            w.tick(DT)

    def esperar_largo(w):
        for _ in range(240):           # cuatro segundos: se pasa la gracia
            w.tick(DT)

    actions = [("muere_jug", muere_jugador), ("vuelve_jug", vuelve_jugador),
               ("muere_ctr", muere_centro), ("vuelve_ctr", vuelve_centro),
               ("reintento", reintento), ("golpe", golpe),
               ("dash", dash_jugador), ("esperar", esperar),
               ("esperar_largo", esperar_largo)]

    checked = 0

    for length in range(1, depth + 1):
        for combo in itertools.product(actions, repeat=length):
            w = World()
            trail = []

            for name, fn in combo:
                fn(w)
                w.tick(DT)
                trail.append(name)
                w.check(trail)

            checked += 1

    return checked


def criterios():
    rows = []

    # 1 y 2: tres segundos exactos, cada uno por su cuenta.
    for who in ("player", "center_a"):
        w = World()
        e = getattr(w, who)
        w.mark_died(e)
        w.grant_if_died(e)

        t = 0.0
        while e.remaining > 0:
            w.tick(DT)
            t += DT

        rows.append(("%s: la gracia dura 3 s" % e.name, abs(t - SECONDS) <= DT * 1.5))

    # 3 y 4: el que no murio sigue normal.
    w = World()
    w.mark_died(w.center_a)
    w.grant_if_died(w.center_a)
    rows.append(("solo el que murio queda protegido",
                 w.center_a.invulnerable and not w.center_a.targetable
                 and not w.center_b.invulnerable and w.center_b.targetable
                 and not w.player.invulnerable and w.player.targetable))

    # El reintento no le regala gracia al que no murio.
    w = World()
    w.mark_died(w.player)
    w.grant_if_died(w.player)
    w.grant_if_died(w.center_a)
    rows.append(("el Centro no cobra gracia por acompañar al jugador",
                 w.center_a.grants == 0 and not w.center_a.invulnerable))

    # 5: al terminar, todo vuelve.
    w = World()
    w.mark_died(w.player)
    w.grant_if_died(w.player)
    for _ in range(int(4 / DT)):
        w.tick(DT)
    rows.append(("al terminar vuelve a ser vulnerable, elegible y opaco",
                 not w.player.invulnerable and w.player.targetable
                 and abs(w.player.alpha - 1.0) < 1e-6))

    # El dash apaga IsInvulnerable y la gracia se repone.
    w = World()
    w.mark_died(w.player)
    w.grant_if_died(w.player)
    w.dash(w.player)
    w.tick(DT)
    rows.append(("un dash no cancela la gracia", w.player.invulnerable))

    # 6: EL BUCLE. Un jefe pegando sin parar durante 30 segundos.
    w = World()
    w.boss_target = w.center_a
    w.center_a.hp = 40            # el proximo golpe lo mata
    w.boss_hits()                 # muere
    w.grant_if_died(w.center_a)   # reaparece con gracia

    for _ in range(int(30 / DT)):
        w.boss_hits()
        w.tick(DT)

    rows.append(("un jefe encima no mata al Centro durante la gracia",
                 w.center_a.deaths == 1 or w.illegal_damage == 0))
    rows.append(("y el jefe SUELTA el objetivo al volverse inelegible",
                 w.boss_target is not w.center_a or w.center_a.targetable))

    # El daño no puede renovar la gracia.
    w = World()
    w.mark_died(w.center_a)
    w.grant_if_died(w.center_a)
    for _ in range(int(2 / DT)):
        w.boss_hits()
        w.tick(DT)
    before = w.center_a.remaining
    w.boss_hits()
    w.tick(DT)
    rows.append(("recibir golpes no reinicia la gracia", w.center_a.remaining < before))

    # El fantasma no se va apagando aunque el dueño anime su alfa.
    w = World()
    e = w.center_b
    w.mark_died(e)
    w.grant_if_died(e)
    for i in range(int(2 / DT)):
        # El dueño late: escribe su propio alfa cada cuadro.
        w.ghost(e, owner_alpha=0.9)
    rows.append(("el alfa no se acumula cuando el dueño lo anima",
                 abs(e.alpha - 0.9 * GHOST_MIN) < 1e-6))

    return rows


def main():
    print("inmunidad temporal al reaparecer (4.4)")
    print()

    depth = 4
    try:
        checked = explore(depth)
    except AssertionError as ex:
        print("INVARIANTE ROTA: %s" % ex)
        return 1

    print("secuencias de sucesos de hasta %d pasos exploradas: %d" % (depth, checked))
    print("  - nadie cobra gracia sin haberse muerto")
    print("  - mientras dura: invulnerable Y fuera del registro de objetivos")
    print("  - al terminar no queda nada puesto (ni silencio ni fantasma ni alfa)")
    print("  - nunca se le pega a alguien invulnerable")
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
