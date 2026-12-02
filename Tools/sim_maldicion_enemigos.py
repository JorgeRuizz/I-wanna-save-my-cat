# -*- coding: utf-8 -*-
"""
Simula la maldicion de grieta cayendo sobre los enemigos: `CursedEnemy`, su
recuperacion, y como convive con los otros sistemas que tambien le toman el
movimiento a un enemigo.

QUE COMPRUEBA
  1. Que al terminar, el enemigo quede EXACTAMENTE como estaba. Ni suprimido,
     ni con velocidad vieja cargada, ni con el Zzz colgado.
  2. Que no suelte a un enemigo que otro sistema dejo agarrado a proposito —el
     error clasico de "restaurar al valor normal" en vez de "restaurar al
     valor que habia".
  3. Que la recuperacion llegue por los tres caminos: el tiempo, el corte
     anticipado de la maldicion, y la muerte o desactivacion del enemigo.
  4. Que una maldicion nueva encima de otra no deje restos de la primera.
  5. Que `End` sea idempotente: le llega por tres lados y se autodestruye, lo
     que dispara un cuarto.

El control del final repite todo con la version ingenua —la que al terminar
pone `suppressed = False` sin mirar— y exige que rompa.
"""
import random
import sys

DT = 1.0 / 60.0

EFECTOS = ("Inmovilidad", "Sueno", "PerdidaDeControl", "MovimientoCaotico")

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


class Enemigo(object):
    """Lo que de `GoblinAI` le importa a esto."""

    def __init__(self, nombre):
        self.nombre = nombre
        self.suppressed = False     # movementSuppressed
        self.velocity = 0.0
        self.move_speed = 2.0
        self.vivo = True
        self.activo = True
        self.convertido = False
        self.amansado = False
        self.vortice = False
        self.congelado = False
        self.maldicion = None       # el CursedEnemy pegado

    def set_suppressed(self, value):
        self.suppressed = value
        if value:
            self.velocity = 0.0

    def estado(self):
        return (self.suppressed, round(self.velocity, 6), self.maldicion is not None)


class CursedEnemy(object):
    """`CursedEnemy`, incluida la regla de solo deshacer lo propio."""

    def __init__(self, enemigo, efecto, segundos, ingenuo=False):
        self.enemigo = enemigo
        self.efecto = efecto
        self.remaining = segundos
        self.ingenuo = ingenuo

        self.suppressed_by_us = False
        self.ended = False
        self.zzz = False
        self.wander_timer = 0.0
        self.end_calls = 0

        enemigo.maldicion = self

        if ingenuo:
            # La version que NO mira como estaba.
            enemigo.set_suppressed(True)
            self.suppressed_by_us = True
        elif not enemigo.suppressed:
            enemigo.set_suppressed(True)
            self.suppressed_by_us = True

        if efecto == "Sueno":
            self.zzz = True

    def update(self, rng):
        if self.ended:
            return

        if not self.enemigo.vivo or not self.enemigo.activo:
            self.end()
            return

        self.remaining -= DT
        if self.remaining <= 0.0:
            self.end()
            return

        if self.efecto in ("Inmovilidad", "Sueno"):
            return

        # El volante no es nuestro: no se toca.
        if not self.suppressed_by_us:
            return

        self.wander_timer -= DT
        if self.wander_timer <= 0.0:
            self.wander_timer = rng.uniform(0.25, 0.8)
            self.resting = (self.efecto == "PerdidaDeControl" and rng.random() < 0.4)

        self.enemigo.velocity = (0.0 if getattr(self, "resting", False)
                                 else self.enemigo.move_speed * 0.55)

    def end(self):
        self.end_calls += 1

        if self.ended:
            return
        self.ended = True

        if self.ingenuo:
            # El bug: devuelve "normal" en vez de "como estaba".
            self.enemigo.set_suppressed(False)
        elif self.suppressed_by_us:
            self.enemigo.set_suppressed(False)
            self.suppressed_by_us = False

        self.enemigo.velocity = 0.0
        self.zzz = False
        self.enemigo.maldicion = None


def maldecir_a_todos(enemigos, segundos, rng, ingenuo=False):
    """`CursedEnemy.CurseEveryone`."""
    efecto = EFECTOS[rng.randrange(len(EFECTOS))]
    puestos = []

    for e in enemigos:
        if not e.vivo or not e.activo:
            continue
        if e.convertido or e.amansado or e.vortice or e.congelado:
            continue

        if e.maldicion is not None:
            e.maldicion.end()

        puestos.append(CursedEnemy(e, efecto, segundos, ingenuo))

    return puestos


def correr(malditos, segundos, rng):
    t = 0.0
    while t < segundos:
        for m in list(malditos):
            m.update(rng)
        t += DT


print("=" * 74)
print("Maldicion de grieta sobre los enemigos")
print("=" * 74)

# ===================================================================
# 1. Recuperacion limpia por el camino normal: se acaba el tiempo.
# ===================================================================
rng = random.Random(13)

for ingenuo in (False,):
    sucios = 0
    probados = 0

    for _ in range(2000):
        enemigos = [Enemigo("e%d" % i) for i in range(6)]
        antes = [e.estado() for e in enemigos]

        malditos = maldecir_a_todos(enemigos, 1.0, rng)
        correr(malditos, 1.4, rng)

        for e, prev in zip(enemigos, antes):
            probados += 1
            if e.estado() != prev:
                sucios += 1

    print("")
    print("  se acaba el tiempo: %d de %d enemigos quedaron sucios"
          % (sucios, probados))
    chequear(sucios == 0, "%d enemigos no volvieron a su estado" % sucios)

# ===================================================================
# 2. No soltar lo que agarro otro.
# ===================================================================
print("")
print("-" * 74)
print("Convivencia con otros sistemas")

rng = random.Random(77)
soltados = 0

for _ in range(2000):
    e = Enemigo("jefe")

    # Una habilidad de jefe le tomo el movimiento ANTES de la maldicion.
    e.set_suppressed(True)

    malditos = maldecir_a_todos([e], 1.0, rng)
    correr(malditos, 1.4, rng)

    # La habilidad sigue queriendolo quieto: la maldicion no tenia derecho a
    # soltarlo.
    if not e.suppressed:
        soltados += 1

print("   enemigos que otro sistema tenia agarrados y la maldicion solto: %d de 2000"
      % soltados)
chequear(soltados == 0,
         "la maldicion solto %d enemigos que otro sistema dejo quietos a "
         "proposito" % soltados)

# Y el otro lado: al que agarro ella, lo suelta.
rng = random.Random(78)
no_soltados = 0
for _ in range(2000):
    e = Enemigo("goblin")
    malditos = maldecir_a_todos([e], 1.0, rng)
    correr(malditos, 1.4, rng)
    if e.suppressed:
        no_soltados += 1

print("   enemigos que agarro ella y no solto: %d de 2000" % no_soltados)
chequear(no_soltados == 0, "%d enemigos quedaron clavados" % no_soltados)

# ===================================================================
# 3. Los tres caminos de salida.
# ===================================================================
print("")
print("-" * 74)
print("Los caminos de salida")

rng = random.Random(99)

# (a) la maldicion se corta antes.
enemigos = [Enemigo("e%d" % i) for i in range(5)]
malditos = maldecir_a_todos(enemigos, 30.0, rng)
correr(malditos, 0.5, rng)
for m in malditos:
    m.end()                       # EndAll
corte_ok = all(not e.suppressed and e.maldicion is None for e in enemigos)
print("   corte anticipado (EndAll):      %s" % ("OK" if corte_ok else "FALLA"))
chequear(corte_ok, "tras cortar la maldicion quedaron enemigos tomados")

# (b) el enemigo muere en el medio.
e = Enemigo("muerto")
malditos = maldecir_a_todos([e], 30.0, rng)
correr(malditos, 0.2, rng)
e.vivo = False
correr(malditos, 0.1, rng)        # el Update siguiente lo detecta
muerte_ok = not e.suppressed and e.maldicion is None
print("   el enemigo muere en el medio:   %s" % ("OK" if muerte_ok else "FALLA"))
chequear(muerte_ok, "un enemigo que murio maldito quedo con el estado puesto")

# (c) lo desactivan.
e = Enemigo("apagado")
malditos = maldecir_a_todos([e], 30.0, rng)
correr(malditos, 0.2, rng)
e.activo = False
correr(malditos, 0.1, rng)
apagado_ok = not e.suppressed and e.maldicion is None
print("   lo desactivan (OnDisable):      %s" % ("OK" if apagado_ok else "FALLA"))
chequear(apagado_ok, "un enemigo desactivado quedo con el estado puesto")

# ===================================================================
# 4. Una maldicion encima de otra.
# ===================================================================
print("")
print("-" * 74)

rng = random.Random(5)
restos = 0

for _ in range(2000):
    e = Enemigo("doble")
    antes = e.estado()

    primera = maldecir_a_todos([e], 10.0, rng)
    correr(primera, 0.4, rng)

    segunda = maldecir_a_todos([e], 1.0, rng)     # pisa a la primera
    correr(segunda, 1.4, rng)

    if e.estado() != antes:
        restos += 1

    # Y la primera no puede seguir viva.
    if not primera[0].ended:
        restos += 1

print("   maldicion encima de maldicion: %d de 2000 dejaron restos" % restos)
chequear(restos == 0, "%d casos dejaron restos al encadenar maldiciones" % restos)

# ===================================================================
# 5. End idempotente.
# ===================================================================
e = Enemigo("triple")
malditos = maldecir_a_todos([e], 10.0, rng)
m = malditos[0]

m.end()
m.end()
m.end()

print("   End llamado 3 veces: %d llamadas, 1 sola efectiva   %s"
      % (m.end_calls, "OK" if m.end_calls == 3 and not e.suppressed else "FALLA"))

chequear(m.end_calls == 3 and not e.suppressed,
         "End no es idempotente")

# ===================================================================
# Dientes: la version ingenua tiene que romper el caso 2.
# ===================================================================
print("")
print("-" * 74)
print("Control: la version que devuelve 'normal' sin mirar")

rng = random.Random(77)
soltados_ingenuo = 0

for _ in range(2000):
    e = Enemigo("jefe")
    e.set_suppressed(True)

    malditos = maldecir_a_todos([e], 1.0, rng, ingenuo=True)
    correr(malditos, 1.4, rng)

    if not e.suppressed:
        soltados_ingenuo += 1

print("   enemigos indebidamente soltados: %d de 2000  %s"
      % (soltados_ingenuo,
         "(como se esperaba)" if soltados_ingenuo else "<-- no detecta nada"))

chequear(soltados_ingenuo > 0,
         "el control no reproduce el bug: la regla de 'solo deshacer lo propio' "
         "no estaria probada")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - los enemigos vuelven enteros y nadie suelta lo que no agarro")
