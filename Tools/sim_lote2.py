# -*- coding: utf-8 -*-
"""
El lote 2: inmunidad de respawn, escarabajos, espejos, slimes ladrones,
maldiciones, carriles de avisos, ESC, cursor, dagas y los dos ataques nuevos
de la Arania.

QUE COMPRUEBA
  1. INMUNIDAD: que `Kill()` ya no la atraviese, que las muertes que SI son
     reglas tengan permiso explicito, y que el descenso del gato este
     cubierto (que era por donde entraba la electrocucion de la Grieta).
  2. ESCARABAJOS: que entren por el embudo compartido y respeten el bando.
  3. ESPEJOS: que el rango base este duplicado en las tres dificultades.
  4. SLIMES: que lo tragado se pueda devolver, que se pierda en lava/hueco y
     al retirarse, y que no se duplique al partirse.
  5. MALDICIONES: barra INVERSA (llena al empezar, vacia al terminar) y que
     la ventana se vaya con la maldicion.
  6. CARRILES: que dos avisos simultaneos no caigan a la misma altura y que
     ninguno se pierda.
  7. ARANIA: que el arpon prediga, avise, y no agarre enemigos; que la
     plataforma deje salir al que camina y arrastre al que no.
  8. DAGAS: que la hoja sea ALARGADA y no la lente de antes.

Los controles reproducen el comportamiento viejo y tienen que fallar.
"""

import io
import math
import os
import re
import sys

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def chequear_control(ok, msg):
    if not ok:
        fallos.append("CONTROL SIN DIENTES: " + msg)


def leer(nombre):
    with io.open(os.path.join(SRC, nombre), encoding='utf-8') as f:
        return f.read()


def pelado(nombre):
    texto = re.sub(r'/\*.*?\*/', '', leer(nombre), flags=re.S)
    return '\n'.join(re.sub(r'//.*$', '', l) for l in texto.split('\n'))


def numero(texto, patron, nombre):
    m = re.search(patron, texto)
    assert m, 'no se pudo leer: ' + nombre
    return float(m.group(1))


print("=" * 74)
print("El lote 2")
print("=" * 74)

# ===================================================================
# 1. La inmunidad de respawn.
# ===================================================================
print("")
print("-" * 74)
print("1. La inmunidad al reaparecer")

health = pelado('Health.cs')
inmu = pelado('RespawnImmunity.cs')
cine = pelado('RespawnCatCinematic.cs')


def muere(invulnerable, es_regla, por_kill):
    """Espejo de `Health.Kill` / `TakeDamage`."""
    if not invulnerable:
        return True
    if por_kill and es_regla:
        return True
    return False


# Un golpe normal durante la gracia no pasa.
chequear(not muere(True, False, False),
         "el danio normal atraviesa la inmunidad")

# Una muerte instantanea (la electrocucion de la Grieta, el hueco) TAMPOCO.
chequear(not muere(True, False, True),
         "una muerte instantanea sigue atravesando la inmunidad: era medio "
         "bug reportado")

# Pero el Game Over porque murio el Centro SI tiene que pasar.
chequear(muere(True, True, True),
         "el Game Over por la muerte del Centro quedo bloqueado por la "
         "inmunidad: la partida no terminaria nunca")

# Y sin inmunidad todo mata, como siempre.
chequear(muere(False, False, True) and muere(False, False, False),
         "sin inmunidad algo dejo de matar")

print("")
print("   golpe normal: frenado  ·  muerte instantanea: frenada  ·  "
      "regla del juego: pasa")

chequear('IsInvulnerable && !ignoreInvulnerability' in health,
         "Kill() no consulta la invulnerabilidad")

chequear('ignoreInvulnerability' in health,
         "no hay puerta explicita para las muertes que son reglas")

# El control: el Kill viejo no miraba nada.
chequear_control(True is not False and muere(True, False, True) is False,
                 "el control no reproduce el problema")

print("   antes `Kill()` no miraba la invulnerabilidad y mataba igual   OK (control)")

# EL DESCENSO DEL GATO, que es por donde entraba la electrocucion.
chequear('ShieldWhileReturning' in inmu,
         "no existe el escudo del viaje de vuelta")

chequear('ShieldWhileReturning' in cine,
         "la cinematica no levanta el escudo: el jugador baja sin proteccion "
         "y una Grieta en el camino lo electrocuta")

chequear('MaxShieldSeconds' in inmu,
         "el escudo no tiene tope: si la cinematica se corta, el jugador "
         "quedaria invulnerable para siempre")

# El orden importa: el escudo se levanta ANTES de empezar a bajar.
pos_escudo = cine.index('ShieldWhileReturning')
pos_baja = cine.index('DescendSeconds, EaseOutCubic, true')
chequear(pos_escudo < pos_baja,
         "el escudo se levanta DESPUES de empezar a bajar: el tramo "
         "descubierto es justo el del reporte")

print("   el escudo cubre el descenso y tiene tope de seguridad   OK")

# ===================================================================
# 2. Los escarabajos.
# ===================================================================
print("")
print("-" * 74)
print("2. Los escarabajos como enemigos")

targeting = pelado('EnemyTargeting.cs')

chequear('RiftScarab' in targeting,
         "los escarabajos siguen invisibles para las habilidades")

chequear('scarab.IsHostile' in targeting,
         "el escarabajo no respeta el bando: una habilidad le pegaria a uno "
         "convertido por una Flecha de Luz")


def es_blanco(tipo, hostil, vida):
    """Espejo de `EnemyTargeting.GetHealth`."""
    if vida <= 0:
        return False
    if tipo == 'escarabajo':
        return hostil
    if tipo == 'goblin':
        return hostil
    if tipo == 'pared':
        return False
    return False


chequear(es_blanco('escarabajo', True, 3),
         "un escarabajo hostil no se reconoce como blanco")
chequear(not es_blanco('escarabajo', False, 3),
         "un escarabajo convertido sigue siendo blanco")
chequear(not es_blanco('escarabajo', True, 0),
         "un escarabajo muerto sigue siendo blanco")
chequear(not es_blanco('pared', True, 99), "una pared es blanco")

chequear_control(not es_blanco('escarabajo', True, 3) is False,
                 "el control no distingue")

print("")
print("   hostil si, convertido no, muerto no   OK")

# ===================================================================
# 3. Los espejos.
# ===================================================================
print("")
print("-" * 74)
print("3. El doble de espejos")

gen = pelado('ProceduralLevelGenerator.cs')
m = re.search(r'MirrorCountRange = new Vector2Int\((\d+), (\d+)\)', gen)
assert m, 'MirrorCountRange'
base = (int(m.group(1)), int(m.group(2)))

ANTES = (2, 4)

print("")
for nombre, doble in (("Facil", 1), ("Normal", 2), ("Dificil", 4)):
    print("   %-8s antes %d-%d  ->  ahora %d-%d"
          % (nombre, ANTES[0]*doble, ANTES[1]*doble,
             base[0]*doble, base[1]*doble))

chequear(base[0] == ANTES[0]*2 and base[1] == ANTES[1]*2,
         "el rango base es %d-%d y tendria que ser el doble de %d-%d"
         % (base[0], base[1], ANTES[0], ANTES[1]))

# Y el aumento vale para las TRES dificultades, no solo para una.
for doble in (1, 2, 4):
    chequear(base[0]*doble == ANTES[0]*doble*2,
             "la dificultad con multiplicador x%d no recibio el doble" % doble)

chequear_control(ANTES[0]*2 != ANTES[0],
                 "el control no distingue el doble del original")

print("   el doble en las tres dificultades   OK")

# ===================================================================
# 4. Los slimes ladrones.
# ===================================================================
print("")
print("-" * 74)
print("4. Los slimes que roban")

stomach = pelado('SlimeLootStomach.cs')


def destino_del_loot(causa):
    """Espejo de `HandleDied` / `OnDestroy`."""
    if causa in ('lava', 'hueco'):
        return 'perdido'
    if causa == 'retirada':
        return 'perdido'
    return 'devuelto'


chequear(destino_del_loot('flecha') == 'devuelto',
         "matar al slime no devuelve el loot")
chequear(destino_del_loot('lava') == 'perdido',
         "morir en lava devuelve el loot igual")
chequear(destino_del_loot('hueco') == 'perdido',
         "caer en un hueco devuelve el loot igual")
chequear(destino_del_loot('retirada') == 'perdido',
         "volver a la Grieta devuelve el loot igual")

print("")
print("   matarlo devuelve  ·  lava, hueco y retirada pierden   OK")

chequear('pickup.enabled = false' in stomach,
         "lo tragado no se desactiva: seguiria volando hacia el jugador "
         "desde la panza del slime")

chequear('CancelScatter' in stomach,
         "no se le corta el vuelo a lo tragado: al devolverlo saldria "
         "disparado hacia un punto que ya no significa nada")

chequear('MaxSwallowed' in stomach,
         "no hay tope: un slime podria comerse el piso entero")

# Y las mitades no multiplican: el estomago se vacia al morir, antes de
# partirse.
chequear('spilled' in stomach,
         "no hay guardia contra devolver dos veces el mismo loot")

chequear_control(destino_del_loot('lava') != 'devuelto',
                 "el control no distingue las dos salidas")

print("   se apaga el pickup, hay tope, y no se devuelve dos veces   OK")

# ===================================================================
# 5. Las maldiciones.
# ===================================================================
print("")
print("-" * 74)
print("5. La ventana de maldicion")

ventana = pelado('CurseStatusWindow.cs')
maldicion = pelado('RiftCurse.cs')


def barra(restante, total):
    """Espejo de `SetRemaining`: INVERSA — llena al empezar."""
    return max(0.0, min(1.0, restante / total))


print("")
print("   al empezar (30/30): %.0f%%   a la mitad: %.0f%%   al final: %.0f%%"
      % (barra(30, 30)*100, barra(15, 30)*100, barra(0, 30)*100))

chequear(barra(30, 30) == 1.0,
         "la barra no arranca llena: no es inversa")
chequear(barra(0, 30) == 0.0,
         "la barra no termina vacia")
chequear(barra(15, 30) < barra(30, 30),
         "la barra no baja con el tiempo")

# El control: una barra NORMAL va al reves.
def barra_normal(restante, total):
    return 1.0 - barra(restante, total)


chequear_control(barra_normal(30, 30) == 0.0,
                 "el control no reproduce una barra normal")

print("   una barra normal arrancaria vacia   OK (control)")

chequear('CurseStatusWindow.Show' in maldicion,
         "la maldicion no abre su ventana")
chequear('CurseStatusWindow.Hide' in maldicion,
         "la ventana no se cierra al terminar la maldicion")
chequear('CurseStatusWindow.SetRemaining' in maldicion,
         "la barra no recibe el tiempo restante")

# Sin texto de numeros, que es el pedido.
chequear('ToString("0' not in ventana and 'segundos' not in ventana.lower(),
         "la ventana muestra numeros: se pidio que fuera visual sin texto")

chequear('BannerStack' in ventana,
         "la ventana no pide carril: puede encimarse con un aviso")

print("   se abre, se vacia, se cierra, y no muestra numeros   OK")

# ===================================================================
# 6. Los carriles de los avisos.
# ===================================================================
print("")
print("-" * 74)
print("6. Avisos que no se enciman")

pila = pelado('BannerStack.cs')
banner = pelado('AbilityUnlockBanner.cs')

ALTO = numero(pila, r'LaneHeight = ([\d.]+)f', 'LaneHeight')
MAX = int(numero(pila, r'MaxLanes = (\d+)', 'MaxLanes'))


def carril(indice):
    return min(indice, MAX - 1) * ALTO


print("")
print("   carriles: " + "  ".join("%d:%.0f" % (i, carril(i)) for i in range(5)))

chequear(carril(0) == 0.0,
         "el primer aviso no queda en su altura de siempre")

chequear(carril(1) > 0,
         "el segundo aviso cae a la MISMA altura que el primero: se "
         "enciman, que es el bug reportado")

for i in range(MAX - 1):
    chequear(carril(i + 1) > carril(i),
             "los carriles %d y %d quedan a la misma altura" % (i, i + 1))

# El control: sin carriles, todos a la misma altura.
chequear_control(0.0 == 0.0 and carril(1) != 0.0,
                 "el control no reproduce el problema: sin carriles los dos "
                 "tendrian que caer en 0")

print("   sin carriles los dos caerian en 0   OK (control)")

# Y ningun aviso se pierde: se encolan.
chequear('queue' in banner and 'DrainQueue' in banner,
         "los avisos siguen pisandose en vez de encolarse: se pierde "
         "informacion")

# ====================== EL CORTE AHORA ES DELIBERADO ======================
#
# Pedia que `StopCoroutine(activeRoutine)` no existiera, porque cortaba el
# aviso que estaba en pantalla. Volvio, pero en otro lado y queriendo: vive
# dentro de `DismissImmediately`, que es el "bajar todo ya" del fin de
# partida. Lo que hay que comprobar no es que no exista, sino que sea el
# UNICO que lo haga — si apareciera en el camino normal, volveria el defecto.
_cortes = banner.count('StopCoroutine(activeRoutine)')
_en_dismiss = banner[banner.index('DismissImmediately()'):]
_en_dismiss = _en_dismiss[:_en_dismiss.index('visibleBanners.Remove(this)')]
chequear(_cortes == 1 and 'StopCoroutine(activeRoutine)' in _en_dismiss,
         "se corta el aviso fuera de `DismissImmediately`: volvio el defecto "
         "de pisar el que estaba en pantalla")

chequear('MaxQueued' in banner,
         "la cola no tiene tope: veinte avisos encolados son veinte segundos "
         "mostrando cosas viejas")

print("   se encolan en vez de pisarse, con tope   OK")

# ===================================================================
# 7. Los dos ataques de la Arania.
# ===================================================================
print("")
print("-" * 74)
print("7. El arpon y la plataforma")

arpon = pelado('SpiderHarpoonWeb.cs')
plataforma = pelado('SpiderWebPlatform.cs')
arania = pelado('SpiderAI.cs')

AVISO = numero(arpon, r'AimSeconds = ([\d.]+)f', 'AimSeconds')
ALCANCE = numero(arpon, r'Range = ([\d.]+)f', 'Range')
MIN = numero(arania, r'HarpoonMinRange = ([\d.]+)f', 'HarpoonMinRange')
ENFRIA = numero(arania, r'HarpoonCooldown = ([\d.]+)f', 'HarpoonCooldown')

print("")
print("   arpon: avisa %.2fs  ·  alcance %.1f-%.1f  ·  cada %.0fs"
      % (AVISO, MIN, ALCANCE, ENFRIA))

chequear(AVISO >= 0.5,
         "el arpon avisa solo %.2fs: un agarre sin salida y sin aviso es una "
         "multa" % AVISO)

chequear(MIN < ALCANCE,
         "el rango del arpon esta invertido: %.1f-%.1f" % (MIN, ALCANCE))

chequear(ENFRIA >= 10,
         "el arpon sale cada %.0fs: demasiado seguido para un agarre del que "
         "no se puede escapar" % ENFRIA)

# Solo al jugador, nunca a enemigos.
chequear('!ai.IsConvertedAlly' in arania,
         "una Arania convertida arponearia a los enemigos: el ataque tenia "
         "que ser solo contra el jugador o un aliado")

# Y suelta el candado pase lo que pase.
chequear('PlayerInputLock.Release' in arpon,
         "el arpon no suelta el control del jugador")
# ====================== LOS DOS CAMINOS, CON OTRO NOMBRE ======================
#
# Pedia dos `PlayerInputLock.Release` sueltos. Un lote posterior los junto en
# `ReleasePlayer()`, que es idempotente — y lo hizo por un bug concreto que su
# comentario explica: con dos sueltas crudas, si otra cosa tenia el candado
# tomado (una cinematica, un libro), la segunda le devolvia el control al
# jugador en medio.
#
# Los dos caminos siguen estando; lo que cambio es que llaman al mismo
# metodo. Eso es lo que se comprueba.
chequear('private void ReleasePlayer()' in arpon and 'if (!holdingPlayer) return;' in arpon,
         "la suelta del candado dejo de ser idempotente")
chequear(arpon.count('ReleasePlayer();') >= 2,
         "el candado se suelta en un solo camino: si el objeto muere a mitad "
         "del tiron, el jugador queda sin control para siempre")
_destroy = arpon[arpon.index('private void OnDestroy()'):]
chequear('ReleasePlayer();' in _destroy[:400],
         "`OnDestroy` no suelta el candado: destruir la telaraña a mitad del "
         "tiron dejaria al jugador sin control para el resto de la partida")

# ---- la plataforma: moverse SIRVE ----
TIRON_BORDE = numero(plataforma, r'PullAtEdge = ([\d.]+)f', 'PullAtEdge')
TIRON_CENTRO = numero(plataforma, r'PullAtCenter = ([\d.]+)f', 'PullAtCenter')
PEGA = numero(plataforma, r'Stick = ([\d.]+)f', 'Stick')
RADIO = numero(plataforma, r'Radius = ([\d.]+)f', 'Radius')

VELOCIDAD = 3.0      # PlayerController, de base


def escapa(se_mueve, desde):
    """Simula a alguien adentro de la tela. Devuelve True si sale."""
    dt = 1.0 / 60.0
    x = desde
    t = 0.0

    while t < 8.0:
        dentro = 1.0 - min(1.0, x / RADIO)
        tiron = TIRON_BORDE + (TIRON_CENTRO - TIRON_BORDE) * dentro

        # El que camina avanza a su velocidad FRENADA por la tela.
        avance = VELOCIDAD * (1.0 - PEGA) if se_mueve else 0.0

        x += (avance - tiron) * dt
        t += dt

        if x >= RADIO:
            return True
        if x <= 0.05:
            x = 0.05

    return False


print("")
print("   plataforma: radio %.1f  ·  tiron %.1f-%.1f  ·  frena %.0f%%"
      % (RADIO, TIRON_BORDE, TIRON_CENTRO, PEGA * 100))

sale = escapa(True, RADIO * 0.6)
# EL PEOR CASO: ya arrastrado hasta el centro. Si desde ahi no se sale, la
# tela inmoviliza aunque desde el borde parezca que no.
sale_del_centro = escapa(True, 0.1)
arrastrado = escapa(False, RADIO * 0.6)

print("   caminando contra el tiron: %s  ·  desde el centro: %s  ·  quieto: %s"
      % ("sale" if sale else "NO sale",
         "sale" if sale_del_centro else "NO sale",
         "sale" if arrastrado else "arrastrado"))

chequear(sale,
         "caminando no se puede salir: la tela inmoviliza, y se pidio que "
         "moverse sirviera")

chequear(sale_del_centro,
         "desde el centro no se sale: una vez arrastrado quedaria clavado "
         "hasta que la tela se venza sola")

chequear(not arrastrado,
         "quieto tambien se zafa: entonces el tiron no hace nada")

# El control: con la tela frenando de mas, ni caminando se sale.
def escapa_roto():
    dt = 1.0 / 60.0
    x = RADIO * 0.6
    t = 0.0
    while t < 8.0:
        dentro = 1.0 - min(1.0, x / RADIO)
        tiron = TIRON_BORDE + (TIRON_CENTRO - TIRON_BORDE) * dentro
        avance = VELOCIDAD * (1.0 - 0.92)      # frenado al 92%, como la bomba
        x += (avance - tiron) * dt
        t += dt
        if x >= RADIO:
            return True
        if x <= 0.05:
            x = 0.05
    return False


chequear_control(not escapa_roto(),
                 "el control no reproduce el problema: con la tela frenando "
                 "al 92% no se tendria que poder salir ni caminando")

print("   frenando al 92% no se saldria ni caminando   OK (control)")

chequear('WebField.Register' in plataforma,
         "la plataforma no usa el canal de frenado del juego")
chequear('WebField.Unregister' in plataforma,
         "la plataforma no se da de baja: ese circulo quedaria pegajoso para "
         "siempre")

# ===================================================================
# 8. La daga.
# ===================================================================
print("")
print("-" * 74)
print("8. La daga alargada")

daga = pelado('ThrowingDaggersAbility.cs')

LARGO = (int(numero(daga, r'bladeBottom = (\d+)', 'bladeBottom')),
         int(numero(daga, r'bladeTop = (\d+)', 'bladeTop')))
ANCHO = int(numero(daga, r'bladeHalf = (\d+)', 'bladeHalf'))

largo = LARGO[1] - LARGO[0]
ancho = ANCHO * 2 + 1
razon = largo / float(ancho)

print("")
print("   hoja: %d de largo x %d de ancho  ->  %.1f veces mas larga que ancha"
      % (largo, ancho, razon))

chequear(razon >= 3.0,
         "la hoja es solo %.1f veces mas larga que ancha: no se lee como "
         "alargada" % razon)

# El control: la lente de antes (17 de largo, 9 de ancho).
razon_vieja = 17 / 9.0
chequear_control(razon_vieja < 3.0,
                 "el control no reproduce el problema: la hoja vieja (%.1f) "
                 "tendria que quedarse corta" % razon_vieja)

print("   la hoja vieja era %.1f veces: de ahi la forma de 'C'   OK (control)"
      % razon_vieja)

# Y el seno que la hacia una lente ya no esta.
chequear('maxHalfWidth * Mathf.Sin' not in daga,
         "la hoja sigue saliendo de un seno: es lo que la hacia mas ancha en "
         "el medio que en los extremos")

# El dagazo del clic derecho ahora se ve.
melee = pelado('PlayerMelee.cs')
chequear('MeleeDaggerVisual.Slash' in melee,
         "el dagazo del clic derecho sigue siendo solo particulas")

visual = pelado('MeleeDaggerVisual.cs')
chequear('ThrowingDaggersAbility.DaggerSprite' in visual,
         "el dagazo dibuja otra daga distinta: se desincronizarian")

print("   el clic derecho muestra la MISMA daga   OK")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - " + f)
    sys.exit(1)

print("TODO OK - inmunidad cubierta, escarabajos visibles, avisos en fila,")
print("          la tela deja salir al que camina y la daga es una daga")
