# -*- coding: utf-8 -*-
"""
Lo que le cuesta a un goblin aliado caerse en un hueco.

EL PEDIDO

  "En el tutorial, corrige la caida en huecos de los goblins convertidos en
  aliados con flechas de luz. Aplica exactamente 3 HP de dano por cada caida
  normal, una sola vez, usando el sistema de dano existente para mostrar el
  -3 HP. Si sobrevive y hay escalera, debe volver a subir con la vida
  restante y seguir siendo aliado. Conserva el traslado especial de
  LeaveForNextFloor y las reglas de los huecos fuera del tutorial. Verifica
  que un goblin aliado que cae por una escalera vuelva con exactamente 3 HP
  menos."

COMO SE REVISA

  La parte de la vida se SIMULA: se corre el despachador de `Update` como
  maquina de estados, con un goblin de vida conocida, y se mira con cuanta
  vida vuelve. La parte de "una sola vez" y de "por el sistema de dano" se
  lee del codigo, porque son propiedades de la forma, no del numero.

  1. Un aliado del tutorial que cae al lado de una escalera vuelve con
     exactamente 3 de menos, y sigue siendo aliado.
  2. El dano se cobra UNA vez por caida, no una por cuadro.
  3. Se cobra con `Health.TakeDamage`, que es lo que hace salir el -3.
  4. Si los 3 lo matan, no sube: se hunde.
  5. Las reglas de afuera del tutorial no cambian: ni el jefe, ni un enemigo
     cualquiera, ni la lava, ni el traslado de la daga pagan nada.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Cobrar el dano adentro de `FallAndClimbBack`, que es la rutina que
     comparten el jefe y los demas: cobraria de mas.
  B. Cobrarlo en `Update` sin la barrera de `busy`: cobraria cada cuadro.
  C. Restar la vida a mano en vez de pasar por `TakeDamage`: el numero
     bajaria igual pero no saldria el -3 que se pidio ver.
"""
import io
import os
import re
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(os.path.dirname(AQUI), 'Assets', 'Scripts')


def leer(nombre):
    return io.open(os.path.join(SRC, nombre), encoding='utf-8').read()


HUECO = leer('EnemyHoleFall.cs')
VIDA = leer('Health.cs')
GOLPE = leer('HitFeedback.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


print("=" * 74)
print("La caida al hueco del goblin aliado")
print("=" * 74)


# ====================================================================
# El despachador, como maquina de estados
# ====================================================================
#
# Copia del orden de `Update`/`FallIntoHole`. No es una traduccion linea por
# linea: es el ORDEN de las preguntas, que es lo unico que decide quien paga.

DANO = 3


class Goblin(object):
    def __init__(self, vida, aliado=False, tutorial=False, jefe=False,
                 escalera=True, lava=False, dagazo=False):
        self.vida = vida
        self.aliado = aliado
        self.tutorial = tutorial
        self.jefe = jefe
        self.escalera = escalera
        self.lava = lava
        self.dagazo = dagazo

        self.busy = False
        self.muerto = False
        self.golpes = []        # cada `TakeDamage` que recibio
        self.subio = False
        self.traslado = False


def take_damage(g, cantidad, fuente):
    """El `Health.TakeDamage` del juego, en lo que importa aca."""
    g.golpes.append((cantidad, fuente))
    g.vida -= cantidad
    if g.vida <= 0:
        g.vida = 0
        g.muerto = True


def update(g):
    """Un cuadro del `Update` de `EnemyHoleFall`, parado sobre un hueco."""
    if g.busy:
        return
    if g.muerto:
        return

    # --- despacho, en el orden del codigo ---
    if g.jefe:
        g.busy = True
        g.subio = True
        return

    if g.tutorial and g.aliado and g.dagazo:
        g.busy = True
        g.traslado = True
        return

    if g.lava:
        g.busy = True
        g.muerto = True
        return

    if g.escalera and g.tutorial and g.aliado:
        take_damage(g, DANO, 'hueco')
        if g.muerto:
            g.busy = True
            return

    g.busy = True
    if g.escalera:
        g.subio = True
    else:
        g.muerto = True


def correr(g, cuadros=120):
    for _ in range(cuadros):
        update(g)
    return g


# ====================================================================
# 1. Vuelve con exactamente 3 de menos
# ====================================================================
print("")
print("-" * 74)
print("1. Con cuanta vida vuelve")

g = correr(Goblin(vida=12, aliado=True, tutorial=True, escalera=True))

print("   aliado del tutorial, 12 de vida, cae al lado de una escalera")
print("   vuelve con %d   (esperado 9)" % g.vida)

chequear(g.vida == 9, "vuelve con %d de vida y no con 9: la caida le cobro "
                      "%d en vez de 3" % (g.vida, 12 - g.vida))
chequear(g.subio, "no volvio a subir")
chequear(g.aliado and not g.muerto, "volvio pero dejo de ser aliado")

# El mismo goblin, pero a 3 de vida: los 3 lo matan y no sube.
g = correr(Goblin(vida=3, aliado=True, tutorial=True, escalera=True))
print("   el mismo con 3 de vida: muere=%s, sube=%s" % (g.muerto, g.subio))
chequear(g.muerto and not g.subio,
         "con 3 de vida los 3 de la caida tendrian que matarlo, no subirlo")


# ====================================================================
# 2. Una sola vez
# ====================================================================
print("")
print("-" * 74)
print("2. Una sola vez por caida")

g = correr(Goblin(vida=40, aliado=True, tutorial=True, escalera=True),
           cuadros=600)

print("   600 cuadros parado sobre el hueco: %d golpe(s)" % len(g.golpes))
chequear(len(g.golpes) == 1,
         "cobro %d veces en vez de una: la barrera de `busy` no esta "
         "frenando al `Update`" % len(g.golpes))
chequear(g.golpes and g.golpes[0][0] == DANO,
         "el golpe no fue de %d" % DANO)

# Control B: sin la barrera de `busy`, cobra cada cuadro.
class SinBarrera(Goblin):
    pass


gb = SinBarrera(vida=40, aliado=True, tutorial=True, escalera=True)
for _ in range(600):
    gb.busy = False          # como si `FallAndClimbBack` no lo prendiera
    update(gb)

print("   control B (sin `busy`): %d golpe(s) -> tiene que fallar"
      % len(gb.golpes))
chequear(len(gb.golpes) > 1,
         "CONTROL B NO FALLO: sin la barrera de `busy` el dano tendria que "
         "repetirse, y la simulacion dice que no. El modelo esta mal.")


# ====================================================================
# 3. Por el sistema de dano de siempre
# ====================================================================
print("")
print("-" * 74)
print("3. Por donde se cobra")

chequear('private const int FallDamage = 3;' in HUECO,
         "`FallDamage` no esta en 3")

bruise = re.search(r'private void ApplyFallBruise\(\)\s*\{(.*?)\n    \}',
                   HUECO, re.S)
chequear(bruise is not None, "`ApplyFallBruise` no existe")

if bruise:
    cuerpo = bruise.group(1)
    chequear('health.TakeDamage(FallDamage' in cuerpo,
             "no cobra por `Health.TakeDamage`: sin eso no sale el -3 "
             "flotante que se pidio ver")
    # Control C: restar la vida a mano.
    chequear('CurrentHealth -=' not in cuerpo and 'currentHealth' not in cuerpo,
             "CONTROL C: le esta restando la vida a mano en vez de pasar por "
             "el sistema de dano")
    chequear('playHitSound: false' in cuerpo,
             "deja sonar el golpe encima del sonido del hueco: suenan a "
             "doble impacto")

# Y la cadena que hace salir el -3 tiene que seguir entera, porque de nada
# sirve cobrar bien si el numero no aparece:
#   TakeDamage -> OnDamaged -> HitFeedback -> DamageNumber
chequear('OnDamaged?.Invoke' in VIDA or 'OnDamaged.Invoke' in VIDA,
         "`TakeDamage` ya no avisa por `OnDamaged`: el -3 no saldria")
chequear('health.OnDamaged.AddListener(HandleDamaged)' in GOLPE,
         "`HitFeedback` ya no escucha el dano")
chequear('Instantiate(damageNumberPrefab' in GOLPE,
         "`HitFeedback` ya no instancia el numero flotante")

print("   TakeDamage -> OnDamaged -> HitFeedback -> DamageNumber   OK")


# ====================================================================
# 4. Control A: adentro de la rutina compartida cobraria de mas
# ====================================================================
print("")
print("-" * 74)
print("4. Quien NO paga")

for nombre, g in [
    ("el jefe", Goblin(vida=20, jefe=True, escalera=True)),
    ("un enemigo cualquiera", Goblin(vida=20, escalera=True)),
    ("un aliado fuera del tutorial", Goblin(vida=20, aliado=True,
                                            tutorial=False, escalera=True)),
    ("el traslado de la daga", Goblin(vida=20, aliado=True, tutorial=True,
                                      dagazo=True, escalera=True)),
    ("a la lava", Goblin(vida=20, aliado=True, tutorial=True, lava=True)),
]:
    correr(g)
    print("   %-28s golpes=%d" % (nombre, len(g.golpes)))
    chequear(len(g.golpes) == 0,
             "%s esta pagando la caida y no deberia" % nombre)

chequear(correr(Goblin(vida=20, aliado=True, tutorial=True,
                       dagazo=True, escalera=True)).traslado,
         "el traslado especial de `LeaveForNextFloor` se perdio")

# Y la prueba de forma: el cobro NO esta adentro de la rutina compartida.
climb = re.search(r'private IEnumerator FallAndClimbBack\(.*?\n    \}',
                  HUECO, re.S)
chequear(climb is not None, "`FallAndClimbBack` no existe")
chequear(climb is None or 'ApplyFallBruise' not in climb.group(0),
         "CONTROL A: el cobro quedo adentro de `FallAndClimbBack`, que "
         "comparten el jefe y cualquier enemigo con escalera al lado")

# El jefe sigue entrando por ahi.
chequear('LastStandBossIdentity' in HUECO and 'FallAndClimbBack' in HUECO,
         "el jefe ya no usa la vuelta por la escalera")

print("   nadie mas paga, y el cobro esta fuera de la rutina compartida   OK")


# ====================================================================
# 5. La puerta: tutorial Y convertido
# ====================================================================
print("")
print("-" * 74)
print("5. La puerta")

puerta = re.search(r'private bool IsTutorialAlly\(\)\s*\{(.*?)\n    \}',
                   HUECO, re.S)
chequear(puerta is not None, "`IsTutorialAlly` no existe")

if puerta:
    cuerpo = puerta.group(1)
    chequear('TutorialLevel.IsActive' in cuerpo,
             "no pregunta si esta el tutorial: estaria cambiando las reglas "
             "de los huecos en todo el juego")
    chequear('IsConvertedAlly' in cuerpo,
             "no pregunta si se convirtio con la flecha de luz")

# Y se consulta antes de elegir la vuelta, no despues.
orden = HUECO.find('IsTutorialAlly()')
eleccion = HUECO.find('StartCoroutine(ladder')
chequear(orden != -1 and eleccion != -1 and orden < eleccion,
         "la puerta se consulta despues de haber arrancado la vuelta: el "
         "dano llegaria tarde")

print("   tutorial + convertido, y antes de elegir la vuelta   OK")


# ====================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - el aliado del tutorial paga 3 por caida, una vez, y vuelve")
print("con el resto de su vida; nadie mas paga nada")
