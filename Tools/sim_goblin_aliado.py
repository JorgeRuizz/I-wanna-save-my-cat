# -*- coding: utf-8 -*-
"""
Tarea 41 apartado 2 - simula el easter egg del goblin aliado
(`EnemyHoleFall.IsAllyPushedByDagger` + `TutorialProgress.AllyGoblinRescued`
+ `AllyGoblinArrival`).

QUE COMPRUEBA
  1. Que se active SOLO con las tres condiciones juntas: estar en el techo,
     ser un aliado convertido, y que la caida la haya causado un dagazo.
  2. Que NO se active con un goblin nunca convertido, ni con una caida por
     cualquier otra causa (explosion, viento, el empujon de otro enemigo, o
     caerse solo mucho despues del ultimo dagazo).
  3. Que al activarse el aliado NO muera: nada de botin, mensaje de muerte ni
     evento `OnDied`.
  4. Que al empezar el piso 1 aparezca EXACTAMENTE UN aliado, nunca dos.
  5. Que no aparezca en el techo, ni en el piso 2 o posteriores, ni sin el
     easter egg conseguido.
  6. Que morir en el piso 1 y recargar no duplique ni pierda el aliado.
  7. Que la marca sobreviva a guardar y cargar la partida, y que "Empezar de
     Nuevo" la borre.

Los controles usan las versiones ingenuas -sin ventana de tiempo para el
dagazo, y transportando el cuerpo en vez de reconstruirlo- y exigen que cada
una falle.
"""
import sys

DAGGER_PUSH_WINDOW = 0.5          # EnemyHoleFall.DaggerPushWindow
DAGGER = "Daga"                   # PlayerMelee.SourceName

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


# ==================================================== el estado persistente

class TutorialProgress(object):
    """`TutorialProgress`: estatico, sobrevive a recargar la escena."""

    def __init__(self):
        self.done = False
        self.ally_goblin_rescued = False

    def mark_done(self):
        self.done = True

    def mark_ally(self):
        self.ally_goblin_rescued = True

    @property
    def tutorial_active(self):
        return not self.done

    def export(self):
        return {"tutorialDone": self.done,
                "allyGoblinRescued": self.ally_goblin_rescued}

    def importar(self, data):
        self.done = data["tutorialDone"]
        self.ally_goblin_rescued = data["allyGoblinRescued"]

    def reset_all(self):
        self.done = False
        self.ally_goblin_rescued = False


# ==================================================== EnemyHoleFall

class Goblin(object):
    def __init__(self, ally=False):
        self.is_converted_ally = ally
        self.last_damage_source = "Desconocido"
        self.last_damage_time = -999.0
        self.alive = True
        self.dropped_loot = False
        self.died_event = False
        self.left_for_next_floor = False

    def hit(self, source, now):
        self.last_damage_source = source
        self.last_damage_time = now


def is_ally_pushed_by_dagger(goblin, progress, now, con_ventana=True):
    """`EnemyHoleFall.IsAllyPushedByDagger`."""
    if not progress.tutorial_active:
        return False
    if not goblin.is_converted_ally:
        return False
    if goblin.last_damage_source != DAGGER:
        return False

    if not con_ventana:
        # El control: sin ventana, el nombre del ultimo golpe se queda pegado
        # para siempre.
        return True

    return now - goblin.last_damage_time <= DAGGER_PUSH_WINDOW


def cae_en_hueco(goblin, progress, now, con_escalera=False, lava=False,
                 con_ventana=True):
    """`EnemyHoleFall.Update` -> que le pasa al cuerpo."""
    if is_ally_pushed_by_dagger(goblin, progress, now, con_ventana):
        # `LeaveForNextFloor`: se va, no se muere.
        goblin.alive = False
        goblin.left_for_next_floor = True
        progress.mark_ally()
        return "se va al piso de abajo"

    if lava or not con_escalera:
        # `SinkAndDie`: muere sin soltar nada.
        goblin.alive = False
        goblin.died_event = True
        return "muere"

    return "vuelve a subir"


# ==================================================== AllyGoblinArrival

def should_arrive(progress, furthest_level_cleared):
    """`AllyGoblinArrival.ShouldArrive`."""
    if not progress.ally_goblin_rescued:
        return False
    if progress.tutorial_active:
        return False
    return furthest_level_cleared == 0


def cargar_escena(progress, furthest_level_cleared, transportado=None):
    """Una carga de escena. Devuelve cuantos aliados hay al terminar.

    `transportado` es el control: un cuerpo que se arrastra con
    DontDestroyOnLoad y ADEMAS se reconstruye."""
    aliados = 0

    # Una recarga destruye todo lo de la escena... salvo lo transportado.
    if transportado:
        aliados += transportado

    if should_arrive(progress, furthest_level_cleared):
        aliados += 1

    return aliados


print("=" * 74)
print("Tarea 41.2 - el goblin aliado secreto")
print("=" * 74)

# ===================================================================
# 1 y 2. Las condiciones.
# ===================================================================
print("")
print("  %-46s %-12s %s" % ("caso", "se activa", "esperado"))

CASOS = [
    # (descripcion, aliado, fuente, hace_cuanto, en_el_techo, esperado)
    ("aliado + dagazo recien, en el techo",      True,  DAGGER,       0.1,  True,  True),
    ("aliado + dagazo justo en el limite",       True,  DAGGER,       0.49, True,  True),
    ("aliado + dagazo viejo (2 s)",              True,  DAGGER,       2.0,  True,  False),
    ("aliado + dagazo de hace 10 minutos",       True,  DAGGER,       600., True,  False),
    ("aliado + explosion",                       True,  "Explosion",  0.1,  True,  False),
    ("aliado + viento",                          True,  "Viento",     0.1,  True,  False),
    ("aliado + flecha",                          True,  "Flecha",     0.1,  True,  False),
    ("aliado empujado por otro enemigo",         True,  "Desconocido", 0.1, True,  False),
    ("goblin NO convertido + dagazo recien",     False, DAGGER,       0.1,  True,  False),
    ("goblin NO convertido + explosion",         False, "Explosion",  0.1,  True,  False),
    ("aliado + dagazo recien, FUERA del techo",  True,  DAGGER,       0.1,  False, False),
]

for desc, ally, fuente, hace, en_techo, esperado in CASOS:
    progress = TutorialProgress()
    if not en_techo:
        progress.mark_done()

    g = Goblin(ally=ally)
    now = 100.0
    g.hit(fuente, now - hace)

    activa = is_ally_pushed_by_dagger(g, progress, now)

    print("  %-46s %-12s %s" % (desc, "si" if activa else "no",
                                "si" if esperado else "no"))

    chequear(activa == esperado,
             "«%s» dio %s y se esperaba %s"
             % (desc, "si" if activa else "no", "si" if esperado else "no"))

# ===================================================================
# 3. Al activarse NO muere.
# ===================================================================
print("")
print("-" * 74)
print("Al bajar por el agujero el aliado no muere")

progress = TutorialProgress()
g = Goblin(ally=True)
g.hit(DAGGER, 100.0)

resultado = cae_en_hueco(g, progress, 100.1)

print("   resultado: %s" % resultado)
print("   solto botin: %s   disparo OnDied: %s"
      % ("si" if g.dropped_loot else "no", "si" if g.died_event else "no"))

chequear(g.left_for_next_floor, "el aliado no se fue al piso de abajo")
chequear(not g.died_event,
         "el aliado disparo el evento de muerte: se estaria contando como "
         "una muerte y no como una bajada")
chequear(not g.dropped_loot, "el aliado solto botin al bajar")
chequear(progress.ally_goblin_rescued, "no se marco el easter egg")

# Y un goblin normal sigue muriendo igual que siempre.
progress2 = TutorialProgress()
normal = Goblin(ally=False)
normal.hit(DAGGER, 100.0)
res = cae_en_hueco(normal, progress2, 100.1)

print("   un goblin NO convertido, mismo empujon: %s" % res)
chequear(res == "muere", "un goblin no convertido dejo de morirse en el hueco")
chequear(not progress2.ally_goblin_rescued,
         "un goblin no convertido activo el easter egg")

# ===================================================================
# 4, 5 y 6. La llegada al piso 1.
# ===================================================================
print("")
print("-" * 74)
print("La llegada al piso 1")

print("")
print("  %-40s %-14s %s" % ("situacion", "aliados", "esperado"))

SITUACIONES = [
    # (descripcion, easter_egg, tutorial_hecho, pisos_limpiados, esperado)
    ("sin easter egg, piso 1",              False, True,  0, 0),
    ("con easter egg, todavia en el techo", True,  False, 0, 0),
    ("con easter egg, piso 1",              True,  True,  0, 1),
    ("con easter egg, piso 2",              True,  True,  1, 0),
    ("con easter egg, piso 5",              True,  True,  4, 0),
]

for desc, egg, hecho, pisos, esperado in SITUACIONES:
    p = TutorialProgress()
    if egg:
        p.mark_ally()
    if hecho:
        p.mark_done()

    n = cargar_escena(p, pisos)

    print("  %-40s %-14d %d" % (desc, n, esperado))
    chequear(n == esperado, "«%s» puso %d aliados y se esperaba %d"
             % (desc, n, esperado))

# Morir en el piso 1 y recargar: ni se duplica ni se pierde.
p = TutorialProgress()
p.mark_ally()
p.mark_done()

cargas = [cargar_escena(p, 0) for _ in range(6)]

print("")
print("   seis recargas del piso 1 (morir, reintentar): %s aliados" % cargas)

chequear(all(n == 1 for n in cargas),
         "alguna recarga del piso 1 no dejo exactamente un aliado: %s" % cargas)

# ===================================================================
# 7. El guardado.
# ===================================================================
print("")
print("-" * 74)
print("Guardar, cargar y empezar de nuevo")

p = TutorialProgress()
p.mark_ally()
p.mark_done()

guardado = p.export()

otra = TutorialProgress()
otra.importar(guardado)

print("   guardado: %s" % guardado)
print("   al cargar, aliados en el piso 1: %d" % cargar_escena(otra, 0))

chequear(otra.ally_goblin_rescued,
         "la marca del easter egg no sobrevivio a guardar y cargar")
chequear(cargar_escena(otra, 0) == 1,
         "la partida cargada no pone el aliado")

otra.reset_all()
print("   despues de Empezar de Nuevo, aliados: %d" % cargar_escena(otra, 0))

chequear(not otra.ally_goblin_rescued,
         "Empezar de Nuevo no borro la marca del easter egg")

# ===================================================================
# Dientes.
# ===================================================================
print("")
print("-" * 74)
print("Controles")

# a) Sin ventana de tiempo para el dagazo.
progress = TutorialProgress()
g = Goblin(ally=True)
g.hit(DAGGER, 0.0)             # un dagazo al principio del tutorial

tarde = is_ally_pushed_by_dagger(g, progress, 600.0, con_ventana=False)
con = is_ally_pushed_by_dagger(g, progress, 600.0, con_ventana=True)

print("   aliado que recibio un dagazo hace 10 minutos y se cae solo:")
print("   sin ventana de tiempo se activa: %s   con ventana: %s"
      % ("si" if tarde else "no", "si" if con else "no"))

chequear(tarde and not con,
         "el control no reproduce el problema: sin ventana tampoco se activa "
         "de mas, asi que la prueba de la ventana no probaria nada")

# b) Transportar el cuerpo ADEMAS de reconstruirlo.
p = TutorialProgress()
p.mark_ally()
p.mark_done()

duplicado = cargar_escena(p, 0, transportado=1)
correcto = cargar_escena(p, 0)

print("   transportando el cuerpo Y reconstruyendolo: %d aliados" % duplicado)
print("   solo reconstruyendolo:                      %d aliados" % correcto)

chequear(duplicado > correcto,
         "el control no reproduce el problema: transportar el cuerpo tampoco "
         "duplico, asi que la prueba de la duplicacion no probaria nada")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - solo con aliado + dagazo + techo, no muere, y llega uno solo "
      "al piso 1")
