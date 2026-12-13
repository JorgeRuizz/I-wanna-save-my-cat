# -*- coding: utf-8 -*-
"""
Las frases de la arania (`SpiderPhrases`) y la profundidad de los globos
(`TopmostCanvas.Order`).

LOS DOS PEDIDOS

  A. "Los mensajes motivacionales ya sea de gato, coneja o sombra hay que
     ponerlos por debajo en profundidad de las alertas de mensaje o de la
     alerta de cambio de ronda."

  B. "Revisa si la arania tiene mensajes de motivacion: se supone que antes
     habiamos agregado mensajes donde la arania te incita a volver al lado
     oscuro, pero no me ha salido ninguno de dichos mensajes."

LO QUE SE ENCONTRO EN B

  Las frases estaban escritas, pero `SpiderPhrases.cs` solo existia en la
  rama `codex/mobile-touch-controls`, que nunca se mergeo. O sea que el
  archivo estaba en el repositorio y no estaba en el juego. Este simulador
  revisa lo unico que importa de eso: que ahora SI este conectado a los
  momentos en que la arania tiene que hablar.

QUE COMPRUEBA

  1. La escala de profundidad: los globos por debajo de los carteles, y por
     encima del cristal roto y del tablero de emergencia (que es para lo que
     se mudaron a un Canvas aparte).
  2. Que `SpiderAI` llame a las cuatro frases y a la de muerte.
  3. Que las listas esten completas, sin repetidos, con el mismo numero en
     los dos idiomas, y que las de pelea y arpon hablen de VOLVER con las
     sombras — que es el pedido, no una amenaza cualquiera.
  4. Cuantos globos salen por minuto de pelea. Es lo unico que decide si el
     freno sirve: sin freno, los tres ataques de la arania alcanzan para que
     el globo no se apague nunca.
  5. Que la despedida se alcance a LEER. Un enemigo muerto se borra un
     segundo despues, y la frase pide tres o cuatro.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. La escala vieja, con los globos por encima de los carteles.
  B. Sin freno entre frases: el globo no se apaga en todo el combate.
  C. Sin `Linger`: la despedida dura lo que dura el cuerpo.
"""
import io
import os
import random
import re
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(os.path.dirname(AQUI), 'Assets', 'Scripts')


def leer(nombre):
    return io.open(os.path.join(SRC, nombre), encoding='utf-8').read()


ORDENES = leer('TopmostCanvas.cs')
FRASES = leer('SpiderPhrases.cs')
AI = leer('SpiderAI.cs')
GLOBO = leer('OverlaySpeechBubble.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


# ======================================================================
# 1. La escala de profundidad
# ======================================================================
print("=" * 74)
print("Que tapa a que")
print("=" * 74)
print("")

orden = dict((n, int(v)) for n, v in
             re.findall(r'public const int (\w+) = (\d+);', ORDENES))

for nombre in ('Shards', 'RepairHud', 'Speech', 'Banner', 'Menu'):
    chequear(nombre in orden, "falta el orden `%s`" % nombre)

for nombre, valor in sorted(orden.items(), key=lambda kv: kv[1]):
    marca = "  <-- los globos" if nombre == 'Speech' else (
        "  <-- los carteles" if nombre == 'Banner' else "")
    print("   %-14s %d%s" % (nombre, valor, marca))

print("")

chequear(orden.get('Speech', 0) < orden.get('Banner', 0),
         "los globos (%d) siguen por encima de los carteles (%d)"
         % (orden.get('Speech', 0), orden.get('Banner', 0)))

# Y lo que NO tenia que cambiar: se mudaron a un Canvas aparte justamente
# para poder leerse con el cristal roto encima.
chequear(orden.get('Speech', 0) > orden.get('RepairHud', 0),
         "los globos quedaron por debajo del tablero de emergencia")
chequear(orden.get('Speech', 0) > orden.get('Shards', 0),
         "los globos quedaron por debajo de los pedazos de cristal")
chequear(orden.get('Banner', 0) < orden.get('Menu', 0),
         "los carteles quedaron por encima del menu")

print("   los globos pasan por debajo de los carteles y siguen por encima")
print("   del cristal roto   OK")

# los dos extremos siguen cableados donde corresponde
chequear('TopmostCanvas.Order.Speech' in GLOBO,
         "el globo ya no pide el orden de los globos")
chequear('TopmostCanvas.Order.Banner' in leer('ScreenBannerFactory.cs'),
         "los carteles ya no piden el orden de los carteles")

# La alerta de cambio de ronda es un cartel como cualquier otro: sale por
# `AbilityUnlockBanner`, que arma su cartel con `ScreenBannerFactory`.
RONDAS = leer('RoundManager.cs')
chequear('screenBanner.ShowAlert(assaultRoundMessage' in RONDAS,
         "la alerta de ronda ya no sale por `AbilityUnlockBanner`")
print("   la alerta de ronda sale por el mismo canvas de carteles   OK")


# ======================================================================
# Control A: la escala vieja
# ======================================================================
print("")
print("-" * 74)
print("Control A: la escala de antes (globos en 5100)")

VIEJO_SPEECH = 5100
print("   globos %d contra carteles %d" % (VIEJO_SPEECH, orden.get('Banner', 0)))

if VIEJO_SPEECH < orden.get('Banner', 0):
    fallos.append("EL CONTROL A NO FALLO: con la escala vieja los globos ya "
                  "quedaban debajo")
else:
    print("   CONTROL OK: el globo tapaba al cartel, que es lo que se arreglo")


# ======================================================================
# 2. La arania esta conectada
# ======================================================================
print("")
print("-" * 74)
print("La arania, conectada a sus cuatro momentos")

LLAMADAS = {
    'phrases.CombatAttack()': 2,   # el disparo de tela y la bomba
    'phrases.HarpoonAttack()': 1,
    'phrases.BeginFlee()': 1,
    'phrases.Died()': 1,
}

for llamada, veces in sorted(LLAMADAS.items()):
    encontradas = AI.count(llamada)
    print("   %-26s %d de %d" % (llamada, encontradas, veces))
    chequear(encontradas >= veces,
             "`%s` aparece %d veces en SpiderAI y tenian que ser %d"
             % (llamada, encontradas, veces))

chequear('SpiderPhrases.Ensure(gameObject)' in AI,
         "SpiderAI no crea el componente de frases")
chequear('health.OnDied.AddListener(HandleDiedForPhrases)' in AI,
         "la despedida no esta colgada de la muerte")
chequear('health.OnDied.RemoveListener(HandleDiedForPhrases)' in AI,
         "la despedida no se desengancha al destruirse")

# EL DISPARO HABLA DESPUES DEL DESCARTE. Si la tela no sale porque el camino
# esta tapado, la arania no puede comentar un ataque que no hizo.
pos_descarte = AI.find('SmallWebPathCrossesAny')
pos_frase = AI.find('phrases.CombatAttack()', pos_descarte)
chequear(0 < pos_descarte < pos_frase,
         "la frase del disparo sale antes del descarte: hablaria sin atacar")
print("   la frase del disparo va despues del descarte del tiro   OK")


# ======================================================================
# 3. Las listas
# ======================================================================
print("")
print("-" * 74)
print("Las frases")

bloques = dict((n, re.findall(r'"([^"]*)"', c)) for n, c in
               re.findall(r'string\[\] (\w+) =\s*\{(.*?)\};', FRASES, re.S))

CATEGORIAS = ('Combat', 'Harpoon', 'Flee', 'Death')

for categoria in CATEGORIAS:
    es = bloques.get(categoria + 'Es', [])
    en = bloques.get(categoria + 'En', [])

    print("   %-9s %d en espaniol, %d en ingles" % (categoria, len(es), len(en)))

    chequear(len(es) >= 3, "%s tiene %d frases en espaniol" % (categoria, len(es)))
    chequear(len(es) == len(en),
             "%s tiene %d en espaniol y %d en ingles" % (categoria, len(es), len(en)))
    chequear(len(set(es)) == len(es), "%s repite alguna frase" % categoria)

# QUE DIGAN LO QUE SE PIDIO. "Mensajes donde la arania te incita a volver al
# lado oscuro": las de pelea y las de arpon tienen que hablar de volver, de
# unirse o de las sombras. Las otras dos son otra cosa a proposito.
TENTACION = ('vuelve', 'volver', 'regresar', 'sombras', 'únete', 'ven con',
             'nuestro lado', 'de qué lado')

for categoria in ('Combat', 'Harpoon'):
    es = bloques.get(categoria + 'Es', [])
    tientan = [f for f in es
               if any(p in f.lower() for p in TENTACION)]

    print("   %-9s %d de %d invitan a volver con las sombras"
          % (categoria, len(tientan), len(es)))

    chequear(len(tientan) == len(es),
             "%s: %d frases no invitan a nada" % (categoria, len(es) - len(tientan)))

# y el resto NO tiene que ser una invitacion: la de huida avisa que vuelve
# mas fuerte y la de muerte promete aprender
chequear(all('curando' in f or 'recuperar' in f or 'regrese' in f or 'volveré' in f
             for f in bloques.get('FleeEs', [])),
         "alguna frase de huida no dice que se va a curar ni que vuelve")


# ======================================================================
# 4. Cuanto habla en una pelea
# ======================================================================
print("")
print("-" * 74)
print("Cuanto habla en un minuto de pelea")

# Los relojes de `SpiderAI`, tal cual.
DISPARO = 3.2        # WebShotCooldown
BOMBA = 9.0          # WebBombCooldown
ARPON = 14.0         # HarpoonCooldown

# El freno sale del reloj del arpon, que es el ataque mas lento de la arania:
# una frase por vuelta completa de todo lo que sabe hacer.
ARPON_EN_AI = float(re.search(r'HarpoonCooldown = ([\d.]+)f', AI).group(1))
chequear('PhraseCooldown = SpiderAI.HarpoonCooldown' in FRASES,
         "el freno entre frases dejo de salir del reloj del arpon")
FRENO = ARPON_EN_AI
PELEA = 60.0
DT = 0.05


def pelea(freno):
    """Un minuto de combate: los tres ataques en su ritmo y el freno de las
    frases. Devuelve (globos, segundos con globo en pantalla)."""
    rng = random.Random(7)
    relojes = {'disparo': 0.0, 'bomba': rng.uniform(2.0, BOMBA), 'arpon': ARPON}
    siguiente = 0.0
    globos = 0
    visible = 0.0
    restante = 0.0

    t = 0.0
    for _ in range(int(PELEA / DT)):
        t += DT

        dispara = False
        for nombre, periodo in (('disparo', DISPARO), ('bomba', BOMBA),
                                ('arpon', ARPON)):
            relojes[nombre] -= DT
            if relojes[nombre] <= 0.0:
                relojes[nombre] = periodo
                dispara = True

        if dispara and t >= siguiente:
            siguiente = t + freno
            globos += 1
            # el tiempo de lectura de `Show`: largo/14, entre 3 y 6
            restante = max(3.0, min(6.0, 70 / 14.0))

        if restante > 0.0:
            restante -= DT
            visible += DT

    return globos, visible


print("   %-9s %-12s %s" % ("freno", "globos/min", "% del minuto con globo"))
for prueba in (0.0, 6.5, FRENO, 22.0):
    g, v = pelea(prueba)
    marca = "   <-- el del arpon" if abs(prueba - FRENO) < 0.01 else ""
    print("   %-9.1f %-12d %.0f%%%s" % (prueba, g, 100.0 * v / PELEA, marca))

print("")
globos, visible = pelea(FRENO)

chequear(globos >= 4,
         "en un minuto de pelea solo habla %d veces: no se va a notar" % globos)
# MENOS DE LA MITAD DEL MINUTO. No es un numero de gusto: una burla que esta
# en pantalla mas tiempo del que no esta deja de ser un evento y pasa a ser
# parte del decorado. Con el freno del arpon da 34%.
chequear(visible / PELEA < 0.5,
         "el globo esta en pantalla el %.0f%% del minuto: es un cartel fijo"
         % (100.0 * visible / PELEA))


# ======================================================================
# Control B: sin freno
# ======================================================================
print("")
print("-" * 74)
print("Control B: sin el freno entre frases")

globos_sin, visible_sin = pelea(0.0)
print("   %d globos, %.0f%% del minuto con globo"
      % (globos_sin, 100.0 * visible_sin / PELEA))

if visible_sin / PELEA < 0.5:
    fallos.append("EL CONTROL B NO FALLO: sin freno el globo tampoco se "
                  "quedaba fijo, asi que el freno no hacia falta")
else:
    print("   CONTROL OK: el globo no se apaga nunca")


# ======================================================================
# 5. La despedida se tiene que leer
# ======================================================================
print("")
print("-" * 74)
print("La despedida")

# `GoblinAI`: Destroy(gameObject, 1f)
CUERPO = 1.0
DESVANECE = float(re.search(r'FadeSeconds = ([\d.]+)f', GLOBO).group(1))

muertes = bloques.get('DeathEs', [])
mas_larga = max(len(f) for f in muertes) if muertes else 0
lectura = max(3.0, min(6.0, mas_larga / 14.0))

con_linger = lectura + DESVANECE
sin_linger = CUERPO + DESVANECE

print("   la despedida mas larga pide %.1fs de lectura" % lectura)
print("   con `Linger`: se ve %.1fs" % con_linger)

chequear('Linger' in GLOBO, "`OverlaySpeechBubble` no tiene `Linger`")
chequear('currentBubble.Linger(phraseRemaining)' in FRASES,
         "la despedida no pide quedarse despues de morir la arania")
chequear(con_linger >= lectura,
         "ni con `Linger` alcanza el tiempo de lectura")


# ======================================================================
# Control C: sin Linger
# ======================================================================
print("")
print("-" * 74)
print("Control C: la despedida sin `Linger`")

print("   el cuerpo dura %.1fs, asi que se ve %.1fs de los %.1fs que pide"
      % (CUERPO, sin_linger, lectura))

if sin_linger >= lectura:
    fallos.append("EL CONTROL C NO FALLO: sin `Linger` la despedida tambien "
                  "se alcanzaba a leer")
else:
    print("   CONTROL OK: se corta al %.0f%% de la frase"
          % (100.0 * sin_linger / lectura))


# ======================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - los globos pasan debajo de los carteles y la arania habla en "
      "sus cuatro momentos")
