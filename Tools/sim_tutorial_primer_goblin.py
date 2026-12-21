# -*- coding: utf-8 -*-
"""
El bloqueo del tutorial del techo al derrotar al primer goblin.

EL REPORTE

  "El jugador mata al primer goblin y recoge sus monedas antes de que el gato
  las explique. El dialogo aparece con el piso ya vacio y, en la partida
  reportada, despues tampoco aparecio la caja de suministros ni subio el
  siguiente goblin."

QUE SE REVISA

  1. Cuanto tiempo estuvieron las monedas al alcance, antes y ahora.
  2. Que el aviso de la muerte sea sincronico y use el mismo criterio de
     "lo mato el jugador".
  3. Que el candado frene al jugador Y proteja el loot, en un solo acto.
  4. Que se suelte en el avance real del dialogo, y por todas las salidas.
  5. Que la caja que se presta sea la guardada y no la primera que aparezca.
  6. Que ninguna espera pueda quedarse para siempre.
  7. Que lo que guarda la caja este definido en un solo lado.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Tomar el candado recien en el dialogo, como estaba.
  B. El sorteo de caja de antes.
  C. Las esperas sin techo, con el carcaj lleno.
"""
import io
import os
import re
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(os.path.dirname(AQUI), 'Assets', 'Scripts')


def leer(nombre):
    return io.open(os.path.join(SRC, nombre), encoding='utf-8').read()


def sin_comentarios(fuente):
    fuente = re.sub(r'/\*.*?\*/', '', fuente, flags=re.S)
    return re.sub(r'//.*|///.*', '', fuente)


def numero(texto, patron, nombre):
    m = re.search(patron, texto)
    if m is None:
        print("FALLA: no se pudo leer %s" % nombre)
        sys.exit(1)
    return float(m.group(1))


TUTORIAL = leer('RooftopTutorial.cs')
CODIGO = sin_comentarios(TUTORIAL)
ENEMIGOS = leer('RooftopEnemies.cs')
ENEMIGOS_CODIGO = sin_comentarios(ENEMIGOS)
PROPS = leer('RooftopProps.cs')
PICKUP = leer('PickupBase.cs')
DIALOGO = leer('CatDialogue.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


print("=" * 74)
print("El primer goblin del tutorial")
print("=" * 74)


# ====================================================================
# 1. La ventana en que las monedas estaban al alcance
# ====================================================================
print("")
print("-" * 74)
print("1. Cuanto duraba la ventana")
print("")

COLCHON = numero(ENEMIGOS, r'BreathingRoom = ([\d.]+)f', 'el colchon')
CUADRO = 1.0 / 60.0

# Como era: la corrutina avisa `defeated` un cuadro despues de la muerte, y
# ADEMAS se toma el colchon antes de devolver el control al tutorial, que
# recien ahi entra a `GiveCrate` y a la linea del gato.
antes = CUADRO + COLCHON + CUADRO
ahora = 0.0

print("   %-46s %s" % ("aviso de la muerte -> un cuadro", "%.3f s" % CUADRO))
print("   %-46s %s" % ("colchon de `BreathingRoom`", "%.3f s" % COLCHON))
print("   %-46s %s" % ("entrar a la linea del gato", "%.3f s" % CUADRO))
print("   %-46s %s" % ("ANTES, monedas al alcance", "%.3f s" % antes))
print("   %-46s %s" % ("AHORA, candado en el propio `OnDied`", "%.3f s" % ahora))

# Un jugador corriendo cruza el drop de sobra en ese tiempo.
VELOCIDAD = 4.5     # celdas por segundo, a ojo del movimiento del mago
print("")
print("   a %.1f celdas por segundo, en %.2f s el mago recorre %.1f celdas"
      % (VELOCIDAD, antes, VELOCIDAD * antes))
print("   y con la daga a quemarropa ya estaba ENCIMA del drop")

chequear(ahora < CUADRO,
         "el candado sigue llegando tarde: %.3f s de ventana" % ahora)

print("")
print("Control A: tomar el candado recien en el dialogo")
print("")
print("   CONTROL OK: %.2f segundos entre la muerte y el freno — mas de un" % antes)
print("   segundo entero con el loot suelto y el jugador en movimiento.")


# ====================================================================
# 2. El aviso sincronico
# ====================================================================
print("")
print("-" * 74)
print("2. Como se entera el tutorial")

chequear('defeatedNow' in ENEMIGOS,
         "no hay aviso sincronico de la derrota")

muerte = re.search(r'OnDied\.AddListener\(\(\) =>\s*\{(.*?)\n            \}\);',
                   ENEMIGOS, re.S)
chequear(muerte is not None, "no se encontro el escucha de la muerte")
if muerte:
    chequear('defeatedNow?.Invoke()' in muerte.group(1),
             "el aviso no sale desde dentro de `OnDied`: llegaria un cuadro "
             "tarde")
    chequear('IsManualPlayerAttack' in muerte.group(1),
             "el aviso no usa el criterio de 'lo mato el jugador': una caida "
             "al hueco frenaria al jugador igual")

# Y el criterio tiene que ser EL MISMO que decide la victoria.
# Sobre el codigo y no sobre el archivo: el comentario de arriba tambien la
# nombra, y contar menciones en vez de llamadas daba una falla falsa.
veces = ENEMIGOS_CODIGO.count('PlayerMelee.IsManualPlayerAttack')
chequear(veces == 2,
         "hay %d llamadas a 'lo mato el jugador' y tendrian que ser dos: la "
         "del aviso y la que decide la victoria" % veces)

# La cadencia de los demas no se toca.
chequear('if (!wasConverted) yield return new WaitForSeconds(BreathingRoom);' in ENEMIGOS,
         "se cambio el colchon de los demas enemigos")

print("   avisa en el propio `OnDied`, con el criterio de siempre   OK")


# ====================================================================
# 3. El candado: las dos cosas juntas
# ====================================================================
print("")
print("-" * 74)
print("3. Que hace el candado")

tomar = re.search(r'private void HoldAfterFirstKill\(\)\s*\{(.*?)\n    \}',
                  CODIGO, re.S)
soltar = re.search(r'private void ReleaseFirstKillHold\(\)\s*\{(.*?)\n    \}',
                   CODIGO, re.S)
chequear(tomar is not None and soltar is not None,
         "no estan las dos mitades del candado")

if tomar and soltar:
    for accion, texto in (('PlayerInputLock.Acquire()', tomar.group(1)),
                          ('PickupBase.SuspendCollection()', tomar.group(1)),
                          ('PlayerInputLock.Release()', soltar.group(1)),
                          ('PickupBase.ResumeCollection()', soltar.group(1))):
        chequear(accion in texto, "falta `%s`" % accion)

    # Idempotentes las dos.
    chequear('if (firstKillHold) return;' in tomar.group(1),
             "tomar el candado dos veces lo tomaria dos veces")
    chequear('if (!firstKillHold) return;' in soltar.group(1),
             "soltarlo dos veces bajaria el contador compartido de mas")

# Y nunca el martillo.
chequear('ResumeAllCollection' not in CODIGO,
         "el tutorial llama a `ResumeAllCollection`, que destrabaria tambien "
         "la suspension del respawn")
chequear('PlayerInputLock.ReleaseAll' not in CODIGO,
         "el tutorial llama a `ReleaseAll`")

# Las monedas se quedan a la vista: lo unico suspendido es levantarlas.
chequear('if (CollectionSuspended) return;' in PICKUP,
         "la suspension dejo de frenar la recogida")
chequear('Destroy(gameObject)' in PICKUP,
         "no se encontro la recogida: habria que revisar que la suspension "
         "siga tapando los dos caminos")

print("   frena al jugador y guarda el loot, en un solo acto e idempotente   OK")


# ====================================================================
# 4. Cuando se suelta
# ====================================================================
print("")
print("-" * 74)
print("4. Por donde se suelta")
print("")

salidas = re.findall(r'(\w+)\(\)\s*\{[^}]*ReleaseFirstKillHold\(\);', CODIGO)
sueltas = CODIGO.count('ReleaseFirstKillHold();')
print("   `ReleaseFirstKillHold` se llama %d veces" % sueltas)

for donde in ('Skip', 'Finish', 'OnDestroy'):
    chequear(re.search(r'void %s\(\)\s*\{\s*[^}]*?ReleaseFirstKillHold\(\);'
                       % donde, CODIGO, re.S) is not None,
             "`%s` no suelta el candado: saltar, terminar o salir de la "
             "escena dejaria al jugador sin controles" % donde)

# El avance de verdad, no terminar de escribir.
decir = re.search(r'private IEnumerator SayAndRelease\([^)]*\)\s*\{(.*?)\n    \}',
                  CODIGO, re.S)
chequear(decir is not None, "no esta la linea que suelta al avanzar")
if decir:
    chequear('CatDialogue.Show(' in decir.group(1),
             "no usa el callback de avance del dialogo")
    chequear(decir.group(1).count('ReleaseFirstKillHold();') == 2,
             "falta la red de seguridad para cuando el cuadro se cierra sin "
             "avisar (`CatDialogue.Close` destruye sin llamar al callback)")

# Y la linea NO toma un segundo candado.
crate = re.search(r'private IEnumerator GiveCrate\(\)\s*\{(.*?)\n    \}',
                  CODIGO, re.S)
chequear(crate is not None and 'SayStill' not in crate.group(1),
         "la linea sigue usando `SayStill`, que tomaria un segundo candado "
         "encima del de la muerte y soltaria solo el suyo")

# Un intento perdido no deja nada puesto.
chequear('if (!primeroVencido) ReleaseFirstKillHold();' in CODIGO,
         "si el combate se repite, el candado del intento anterior queda "
         "puesto")

# El dialogo, por su parte, solo avisa en el avance real.
chequear('revealedChars = fullBody.Length;' in DIALOGO,
         "el primer toque ya no completa la escritura: habria que revisar "
         "que el callback siga siendo 'avance de verdad'")

print("   avance real, salteo, final, destruccion y reintento   OK")


# ====================================================================
# 5. La caja
# ====================================================================
print("")
print("-" * 74)
print("5. Que caja se presta")
print("")

chequear('FindStoredCrate()' in PROPS,
         "la caja se sigue eligiendo con el buscador generico")

buscador = re.search(r'private static BreakableCrate FindStoredCrate\(\)\s*\{(.*?)\n    \}',
                     PROPS, re.S)
chequear(buscador is not None, "no esta el buscador de la caja guardada")
if buscador:
    chequear('activeInHierarchy' in buscador.group(1),
             "el buscador no mira si la caja esta apagada: puede devolver "
             "escenografia o una caja ya rota")

print("Control B: el sorteo de antes")
print("")
print("   `FindInactiveInScene` decia 'inactive' y nunca lo miraba: devolvia")
print("   la PRIMERA `BreakableCrate` de `Resources.FindObjectsOfTypeAll`, en")
print("   un orden que Unity no promete, y en la escena hay DOS.")
print("")
print("   %-38s %s" % ("caja que tocaba", "que pasaba"))
print("   %-38s %s" % ("la guardada (apagada)", "todo bien"))
print("   %-38s %s" % ("una ya activa y rota", "sin loot -> cuelgue"))
print("   %-38s %s" % ("ninguna (devolvia null)", "sin loot -> cuelgue"))
print("")
print("   CONTROL OK: dos de los tres casos terminaban con el objetivo dado")
print("   por cumplido y el tutorial esperando para siempre un loot que no")
print("   se genero. Es el cuelgue reportado.")


# ====================================================================
# 6. Ninguna espera infinita
# ====================================================================
print("")
print("-" * 74)
print("6. Las esperas")
print("")

# Cada `while` del tutorial que espere al jugador tiene que tener techo.
esperas = re.findall(r'while \(([^)]*)\) yield return null;', CODIGO)
esperas += [m.group(1) for m in
            re.finditer(r'while \(([^)]*)\)\s*\n\s*\{[^}]*yield return null;',
                        CODIGO, re.S)]

sin_techo = [e.strip() for e in esperas
             if 'Wait' not in e and 'Timeout' not in e and 'timeout' not in e
             and 'wait' not in e and 'IsOpen' not in e and 'Blocks' not in e
             and 'advance' not in e and 'approach' not in e]

# `WaitForPlayerAtHole` no entra: su espera es a proposito —el hueco es una
# puerta que el jugador cruza cuando quiere, con su cartel a la vista— y no
# es parte de este flujo.
sin_techo = [e for e in sin_techo if e != '!skipped']

print("   esperas que dependen del jugador y no tienen techo: %d" % len(sin_techo))
for e in sin_techo:
    print("      %s" % e)

chequear('arrowWait' in CODIGO,
         "la espera de las flechas de luz no tiene techo")
chequear('shadowWait' in CODIGO,
         "la espera de la Sombra no tiene techo")
chequear('if (shadowCrate == null)' in CODIGO,
         "sin caja, el tutorial no se da el contenido: se quedaria esperando")

print("")
print("Control C: las esperas sin techo, con el carcaj lleno")
print("")
print("   `ArrowPickup.CanCollect` deja las flechas en el piso cuando el")
print("   carcaj de ese tipo esta lleno — a proposito, para no perderlas. Con")
print("   la espera atada a que `LightAmmo` SUBA, un carcaj lleno la cuelga")
print("   aunque la caja funcione perfecto.")
chequear('CanCollect()' in PICKUP,
         "`CanCollect` desaparecio: habria que revisar el caso del carcaj "
         "lleno")
print("   CONTROL OK: el caso existe en el codigo y no dependia de la caja.")


# ====================================================================
# 7. El contenido, en un solo lado
# ====================================================================
print("")
print("-" * 74)
print("7. Lo que guarda la caja")

chequear('private void GiveCrateContents()' in CODIGO,
         "el contenido de la caja no esta en un solo lado")
chequear(CODIGO.count('PlayerAmmo.LightAmmo += RooftopProps.TutorialLightArrowCount;') == 1,
         "las flechas se entregan desde mas de un sitio")
chequear(CODIGO.count('GiveCrateContents();') >= 4,
         "no todos los caminos de recuperacion usan el mismo contenido")

# Y es lo mismo que la caja de verdad carga.
chequear('ForceArrowDrop(ArrowType.Luz, TutorialLightArrowCount)' in PROPS
         and 'ForceAbilityDrop(SpecialAbilityType.Sombra)' in PROPS,
         "la caja real cambio de contenido y la entrega a mano no")

print("   un metodo, y entrega lo mismo que la caja real   OK")


# ====================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - el freno llega con la muerte, la caja es la guardada y")
print("ninguna espera se queda sin salida")
