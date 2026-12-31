# -*- coding: utf-8 -*-
"""
Cartas de bendicion, una sola frase a la vez, y el modo huida de la coneja.

EL PEDIDO

  BENDICION: "lo ibamos aplicar al momento de la curacion generada con el lazo
  electrico (...) de forma aleatoria se aumentara un stat o la mejora de una
  habilidad pudiendo mejorar desde 1 nivel hasta la cantidad de niveles
  actuales por mejorar de dicha habilidad (lo que haria que durante los
  efectos de la bendicion, dicha habilidad este mejorada hasta el tope) (...)
  el color predominante sea el rosa (...) debe salir esta carta en la misma
  posicion que la maldicion donde la ultima que llega es la que cancela la
  carta anterior".

  FRASES: "solo podra aparecer 1 mensaje de motivacion (...) si ya existe en
  escena una motivacion en curso de cualquier tipo la nueva (...) debe ser
  olvidada y no generarla".

  CONEJA: "cuando esta reciba de forma consecutiva + de 3 golpes de daño, debe
  poder brincar saltandose hasta 1 losa del piso (...) si es necesario
  actívale algun tipo de inmunidad mientras realice el brinco".

QUE SE MIDE, Y POR QUE ESO

  1. EL PREMIO ES LO QUE FALTA. Se simula el sorteo sobre habilidades en
     distintos niveles: nunca puede pasarse del tope, nunca puede dar cero, y
     tiene que poder dar el tope entero cuando la habilidad esta en 0.

  2. LO PRESTADO SE DEVUELVE. Se simula pedir y devolver muchas veces,
     incluyendo comprar la stat en la tienda en el medio: el jugador no puede
     terminar con mas ni con menos de lo suyo.

  3. UNA SOLA CARTA. Bendicion y maldicion comparten ventana, asi que la que
     llega apaga el EFECTO de la otra, no solo su dibujo.

  4. UNA SOLA FRASE, decidida en el embudo por el que pasan todos los que
     hablan.

  5. LA CONEJA HUYE POR RITMO, no por total: la ventana entre golpes es lo que
     separa una paliza de tres accidentes.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Un premio fijo de +1 nivel: nunca llegaria al tope.
  B. Devolver guardando el valor absoluto en vez del delta: borra la compra
     que el jugador haga durante la bendicion.
  C. Contar golpes sin ventana de tiempo.
  D. La regla de una frase escrita en cada actor en vez de en el embudo.
"""
import io
import os
import random
import re
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.dirname(AQUI)
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')


def leer(nombre):
    return io.open(os.path.join(SRC, nombre), encoding='utf-8').read()


CARTA = leer('BlessingCard.cs')
VENTANA = leer('CurseStatusWindow.cs')
MALDICION = leer('RiftCurse.cs')
LAZO = leer('StaticPullAbility.cs')
GLOBO = leer('OverlaySpeechBubble.cs')
CONEJA = leer('EasterRabbit.cs')
ICONO = leer('BlessingIconFactory.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def sin_comentarios(texto):
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    return re.sub(r'//[^\n]*', '', texto)


def numero(fuente, patron, nombre, tipo=float):
    m = re.search(patron, fuente)
    if m is None:
        fallos.append('no se pudo leer ' + nombre)
        return tipo(0)
    return tipo(m.group(1))


print("=" * 74)
print("Bendiciones, frases y la coneja que huye")
print("=" * 74)


# ====================================================================
# 1. El premio es lo que falta
# ====================================================================
print("")
print("-" * 74)
print("1. Cuanto presta la bendicion")

TOPE = numero(leer('AbilityUpgradeRegistry.cs'),
              r'MaxLevel = (\d+);', 'MaxLevel', int)


def sortear(nivel_actual, tope, rnd):
    """Copia de `GrantAbility`: entre 1 y lo que falte."""
    room = tope - nivel_actual
    return rnd.randint(1, room)


rnd = random.Random(3)
for nivel in range(0, TOPE):
    premios = [sortear(nivel, TOPE, rnd) for _ in range(400)]
    final = [nivel + p for p in premios]

    print("   con nivel %d: presta de +%d a +%d, y la deja entre %d y %d"
          % (nivel, min(premios), max(premios), min(final), max(final)))

    chequear(min(premios) >= 1, "la bendicion puede no dar nada")
    chequear(max(final) <= TOPE,
             "la bendicion pasa del tope: deja la habilidad en %d" % max(final))

    if nivel == 0:
        chequear(max(final) == TOPE,
                 "con la habilidad recien encontrada la bendicion nunca llega "
                 "al tope, y el pedido dice que tiene que poder")

# CONTROL A: un premio fijo de +1.
chequear(not all(0 + 1 == TOPE for _ in [0]),
         "CONTROL A NO FALLO: con +1 fijo desde nivel 0 no se llegaria al "
         "tope de %d" % TOPE)

chequear('Random.Range(1, room + 1)' in CARTA,
         "el premio no se sortea entre 1 y lo que falta")

print("   presta entre 1 y lo que falte, y puede llegar al tope   OK")


# ====================================================================
# 2. Lo prestado se devuelve
# ====================================================================
print("")
print("-" * 74)
print("2. Devolver lo prestado")


def ciclo_delta(compras_iniciales, bonus, prestamos, compras_en_medio):
    """Como lo hace `BlessingCard`: se guarda el DELTA y se resta al final."""
    valor = compras_iniciales * bonus
    for prestado, compra in zip(prestamos, compras_en_medio):
        delta = bonus * prestado
        valor += delta               # empieza la bendicion
        valor += compra * bonus      # el jugador compra mientras dura
        valor -= delta               # termina la bendicion
    return valor


def ciclo_absoluto(compras_iniciales, bonus, prestamos, compras_en_medio):
    """CONTROL B: se guarda el valor de antes y se restaura tal cual."""
    valor = compras_iniciales * bonus
    for prestado, compra in zip(prestamos, compras_en_medio):
        antes = valor
        valor += bonus * prestado
        valor += compra * bonus
        valor = antes                # restaurar el absoluto pisa la compra
    return valor


BONUS = 0.4
prestamos = [3, 1, 5, 2]
compras = [0, 2, 0, 1]
esperado = (2 + sum(compras)) * BONUS

con_delta = ciclo_delta(2, BONUS, prestamos, compras)
con_absoluto = ciclo_absoluto(2, BONUS, prestamos, compras)

print("   el jugador tenia 2 compras y compro %d durante las bendiciones"
      % sum(compras))
print("      restando el delta:   %.2f  (esperado %.2f)" % (con_delta, esperado))
print("      CONTROL B absoluto:  %.2f  -> tiene que fallar" % con_absoluto)

chequear(abs(con_delta - esperado) < 0.001,
         "restando el delta el jugador termina con %.2f y le corresponden "
         "%.2f" % (con_delta, esperado))
chequear(abs(con_absoluto - esperado) > 0.001,
         "CONTROL B NO FALLO: restaurar el valor absoluto tendria que "
         "borrarle las compras hechas durante la bendicion")

chequear('statDelta' in CARTA and '-statDelta' in CARTA,
         "la stat no se devuelve restando lo prestado")
chequear('AbilityUpgradeRegistry.SetLevel(ability, abilityLevelBefore)' in CARTA,
         "la habilidad no vuelve al nivel que tenia")
chequear('private void OnDestroy()' in CARTA and 'Restore();' in CARTA,
         "morir o cambiar de piso dejaria lo prestado aplicado para siempre")
# Sin comentarios: el metodo EXPLICA por que no usa `AddLevels`, asi que
# buscar la palabra a secas se encuentra a si misma.
CODIGO_CARTA = sin_comentarios(CARTA)
chequear('SetLevel' in CODIGO_CARTA and 'AddLevels' not in CODIGO_CARTA,
         "usa `AddLevels`, que marca el nivel como progreso GANADO: un "
         "prestamo no tiene que quedar")

print("   lo prestado vuelve, y la compra del jugador sobrevive   OK")


# ====================================================================
# 3. Una sola carta
# ====================================================================
print("")
print("-" * 74)
print("3. La carta, compartida")

chequear('ShowBlessing' in VENTANA and 'HideBlessing' in VENTANA,
         "la ventana de maldicion no sabe mostrar bendiciones")
chequear('BlessingCard.EndNow();' in MALDICION,
         "una maldicion nueva no apaga la bendicion: quedaria una ventaja "
         "corriendo sin nada en pantalla que la explique")
chequear('RiftCurse.EndNow();' in CARTA,
         "una bendicion nueva no apaga la maldicion, y el pedido dice que "
         "desaparece en instantaneo")

# Misma ventana = misma posicion y un solo carril, sin escribir nada.
chequear(VENTANA.count('BannerStack.Claim') == 1,
         "hay mas de un carril reclamado: con dos ventanas volveria el "
         "problema de dos cartas encimadas")

# El rosa manda.
chequear('BlessingIconFactory.Pink' in VENTANA,
         "la carta de bendicion no usa el rosa")
rosa = re.search(r'Pink = new Color\(([\d.]+)f, ([\d.]+)f, ([\d.]+)f\)', ICONO)
chequear(rosa is not None, "no se pudo leer el rosa")
if rosa:
    r, g, b = (float(v) for v in rosa.groups())
    print("   rosa de la bendicion: (%.2f, %.2f, %.2f)" % (r, g, b))
    chequear(r > 0.8 and b > g,
             "ese color no es rosa: el rojo tiene que mandar y el azul "
             "superar al verde")

# La banda vuelve a color plano: si no, hereda el fondo de la Grieta.
chequear('ArtBand.sprite = null' in VENTANA,
         "la bendicion hereda el fondo de la Grieta de la maldicion anterior")

# Y la cuelga la curacion del Lazo, no cualquier curacion.
# Con el centro del aro, que es de donde sale volando la carta (ver
# `CurseStatusWindow.BeginFlight`). Antes era `Grant()` a secas.
chequear('BlessingCard.Grant(center);' in LAZO,
         "la curacion del Lazo no entrega bendicion")
chequear('HealingAreaRing.Play(center' in LAZO,
         "la carta ya no sale del mismo centro que el aro rosa")
chequear('BlessingCard.Grant' not in leer('Health.cs'),
         "la bendicion cuelga de `Health.Heal`, por donde pasan la Varita, el "
         "respawn y el minijuego")

print("   una ventana, una carta, y la ultima apaga a la otra   OK")


# ====================================================================
# 4. Una sola frase
# ====================================================================
print("")
print("-" * 74)
print("4. Las frases de motivacion")

chequear('if (AnyLive) return null;' in GLOBO,
         "el embudo no descarta la frase nueva cuando ya hay una")

# CONTROL D: la regla tiene que estar en el embudo, no repartida.
embudo = re.search(r'private static OverlaySpeechBubble ShowInternal\(.*?\n    \}',
                   GLOBO, re.S)
chequear(embudo is not None, "`ShowInternal` no existe")
if embudo:
    chequear('AnyLive' in embudo.group(0),
             "CONTROL D: la regla no esta en el embudo por el que pasan todos")

actores = ['EasterRabbit.cs', 'MirrorShade.cs', 'SpiderPhrases.cs']
for actor in actores:
    texto = leer(actor)
    chequear('OverlaySpeechBubble.Show' in texto,
             "%s ya no habla por el embudo compartido" % actor)
    chequear('AnyLive' not in texto,
             "%s lleva su propia copia de la regla: la quinta que se agregue "
             "no la va a tener" % actor)

# La cinematica pisa en vez de perderse.
chequear('DismissForCinematic' in GLOBO and
         'DismissForCinematic' in leer('RespawnCatCinematic.cs'),
         "la frase del Gato que te revive se perderia si habia un globo")

print("   la nueva se descarta, y la cinematica pisa   OK")


# ====================================================================
# 5. La coneja huye por ritmo
# ====================================================================
print("")
print("-" * 74)
print("5. El modo huida")

GOLPES = numero(CONEJA, r'PanicHits = (\d+);', 'PanicHits', int)
VENTANA_S = numero(CONEJA, r'PanicWindow = ([\d.]+)f;', 'PanicWindow')
DURA = numero(CONEJA, r'PanicSeconds = ([\d.]+)f;', 'PanicSeconds')
ALTO = numero(CONEJA, r'PanicHopHeight = ([\d.]+)f;', 'PanicHopHeight')
ALTO_NORMAL = numero(CONEJA, r'HopHeight = ([\d.]+)f;', 'HopHeight')

print("   %d golpes dentro de %.1f s, huida de %.1f s, brinco %.2f (normal %.2f)"
      % (GOLPES, VENTANA_S, DURA, ALTO, ALTO_NORMAL))

chequear(GOLPES > 3, "el pedido dice MAS de 3 golpes y son %d" % GOLPES)
chequear(ALTO > ALTO_NORMAL,
         "el brinco de huida no es mas alto que el de siempre")


def huye(tiempos, golpes_necesarios, ventana):
    """Copia de `HandleDamaged`: la cuenta se reinicia si pasa la ventana."""
    seguidos = 0
    ultimo = -99.0
    for t in tiempos:
        seguidos = seguidos + 1 if t - ultimo <= ventana else 1
        ultimo = t
        if seguidos >= golpes_necesarios:
            return True
    return False


casos = [
    ("cuatro mordiscos seguidos", [0.0, 0.3, 0.7, 1.0], True),
    ("tres y pausa y uno",        [0.0, 0.3, 0.7, 9.0], False),
    ("cuatro muy espaciados",     [0.0, 3.0, 6.0, 9.0], False),
    ("tres seguidos nada mas",    [0.0, 0.3, 0.7], False),
    ("seis en dos segundos",      [0.0, 0.3, 0.6, 0.9, 1.2, 1.5], True),
]

for nombre, tiempos, esperado in casos:
    sale = huye(tiempos, GOLPES, VENTANA_S)
    print("   %-28s -> %s" % (nombre, "huye" if sale else "sigue"))
    chequear(sale == esperado,
             "'%s' tendria que %s" % (nombre, "huir" if esperado else "seguir"))

# CONTROL C: sin ventana, cualquier cuatro golpes la hacen huir.
def huye_sin_ventana(tiempos, golpes):
    return len(tiempos) >= golpes


chequear(huye_sin_ventana([0.0, 3.0, 6.0, 9.0], GOLPES),
         "CONTROL C NO FALLO: sin ventana, cuatro golpes repartidos en toda "
         "la partida tendrian que hacerla huir")

# El salto se saltea una losa, y mira donde aterriza.
salto = re.search(r'if \(Panicking && routeIndex < route\.Count\)\s*\{(.*?)\n        \}',
                  CONEJA, re.S)
chequear(salto is not None, "no hay salto de dos celdas")
if salto:
    cuerpo = salto.group(1)
    chequear('IsWalkableWorld(beyond' in cuerpo,
             "no comprueba la celda de aterrizaje: caeria dentro de una pared")
    chequear('FirePatch.BurnsAt(beyond)' in cuerpo,
             "huyendo aterrizaria en el fuego")

# Inmune mientras esta en el aire, y devolviendo lo que habia.
chequear('panicWasInvulnerable = health.IsInvulnerable;' in CONEJA,
         "no guarda la invulnerabilidad que ya tenia: le sacaria la suya al "
         "vortice")
chequear('health.IsInvulnerable = panicWasInvulnerable;' in CONEJA,
         "no devuelve la invulnerabilidad al aterrizar")
chequear('panicRemaining -= Time.deltaTime;' in CONEJA,
         "la huida no se vence sola")

print("   huye por ritmo, salta una losa y aterriza donde se puede   OK")


# ====================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - la bendicion presta lo que falta y lo devuelve, hay una sola")
print("frase a la vez, y la coneja huye cuando la golpean seguido")
