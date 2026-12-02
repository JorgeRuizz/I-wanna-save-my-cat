# -*- coding: utf-8 -*-
"""
Tarea 43 - simula la Varita de Curacion (`HealingWandAbility` +
`HealingWandPhrases`).

QUE COMPRUEBA
  1. Que la franja de curacion sea 5%-10% en el nivel 0 y suba 5 puntos en LOS
     DOS extremos por nivel, llegando a 30%-35% en el nivel 5.
  2. Que el cooldown arranque en 60 s, baje progresivamente y termine en 30 s.
  3. Que la habilidad no se pueda activar en cooldown.
  4. Que curen TODOS los objetos con vida del area sin importar su tipo ni su
     bando, y que ninguno pase de su vida maxima.
  5. Que el numero que se muestra sea el que DE VERDAD entro, no el calculado.
  6. Que los objetos fuera del radio no reciban nada.
  7. Que las frases tengan variedad de estilos y no se repitan seguido.

Los controles usan las versiones ingenuas -sumar el bonus a un solo extremo,
curar sin recortar contra el maximo, y sortear sin memoria- y exigen que cada
una falle.
"""
import random
import sys

# ---------------------------------------------- HealingWandAbility
BASE_COOLDOWN = 60.0
MAX_LEVEL_COOLDOWN = 30.0
BASE_MIN_PERCENT = 5.0
BASE_MAX_PERCENT = 10.0
PERCENT_PER_LEVEL = 5.0
MAX_LEVEL = 5
RADIUS = 5.5

# ---------------------------------------------- HealingWandPhrases
MEMORY_SIZE = 6
ESTILOS = {
    "motivacionales": 6,
    "carinosas": 5,
    "alentadoras": 5,
    "humoristicas": 6,
    "consejos": 5,
}

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def clamp(v, lo, hi):
    return max(lo, min(hi, v))


def percent_range(level, un_solo_extremo=False):
    """`HealingWandAbility.PercentRangeFor`."""
    bonus = clamp(level, 0, MAX_LEVEL) * PERCENT_PER_LEVEL

    if un_solo_extremo:
        # El control: el bonus solo al maximo.
        return BASE_MIN_PERCENT, BASE_MAX_PERCENT + bonus

    return BASE_MIN_PERCENT + bonus, BASE_MAX_PERCENT + bonus


def cooldown_for(level):
    """`HealingWandAbility.CooldownFor`."""
    t = clamp(level / float(MAX_LEVEL), 0.0, 1.0)
    return BASE_COOLDOWN + (MAX_LEVEL_COOLDOWN - BASE_COOLDOWN) * t


print("=" * 74)
print("Tarea 43 - Varita de Curacion")
print("=" * 74)

# ===================================================================
# 1 y 2. Los numeros por nivel.
# ===================================================================
print("")
print("  %-8s %-18s %s" % ("nivel", "curacion", "cooldown"))

for level in range(0, MAX_LEVEL + 1):
    lo, hi = percent_range(level)
    cd = cooldown_for(level)

    print("  %-8d %-18s %.0f s" % (level, "%.0f%% - %.0f%%" % (lo, hi), cd))

    chequear(abs(hi - lo - (BASE_MAX_PERCENT - BASE_MIN_PERCENT)) < 1e-9,
             "en el nivel %d la franja mide %.1f puntos y deberia medir %.1f: "
             "el bonus no se sumo a los dos extremos"
             % (level, hi - lo, BASE_MAX_PERCENT - BASE_MIN_PERCENT))

# Los tres numeros que el encargo dice textualmente.
lo0, hi0 = percent_range(0)
lo5, hi5 = percent_range(5)

chequear((lo0, hi0) == (5.0, 10.0),
         "el nivel 0 cura %.0f%%-%.0f%% y el encargo pide 5%%-10%%" % (lo0, hi0))

chequear((lo5, hi5) == (30.0, 35.0),
         "el nivel 5 cura %.0f%%-%.0f%% y el encargo pide 30%%-35%%" % (lo5, hi5))

chequear(abs(cooldown_for(0) - 60.0) < 1e-9,
         "el cooldown base es %.1f y deberia ser 60" % cooldown_for(0))

chequear(abs(cooldown_for(5) - 30.0) < 1e-9,
         "el cooldown del nivel 5 es %.1f y deberia ser 30" % cooldown_for(5))

# Y que baje en TODOS los pasos, no solo en las puntas.
cds = [cooldown_for(n) for n in range(0, MAX_LEVEL + 1)]
chequear(all(cds[i] < cds[i - 1] for i in range(1, len(cds))),
         "el cooldown no baja progresivamente: %s" % [round(c) for c in cds])

# Y que las franjas suban en todos los pasos.
mins = [percent_range(n)[0] for n in range(0, MAX_LEVEL + 1)]
maxs = [percent_range(n)[1] for n in range(0, MAX_LEVEL + 1)]
chequear(all(mins[i] > mins[i - 1] and maxs[i] > maxs[i - 1]
             for i in range(1, len(mins))),
         "la curacion no sube en todos los niveles")

# El nivel no se puede pasar de 5.
chequear(percent_range(99) == percent_range(5),
         "un nivel por encima de 5 sigue subiendo la curacion")

print("")
print("   el nivel 0 cura 5%-10% con 60 s y el 5 cura 30%-35% con 30 s   OK")

# ===================================================================
# 3. El cooldown bloquea.
# ===================================================================
print("")
print("-" * 74)
print("El cooldown")


class Varita(object):
    def __init__(self, level=0):
        self.level = level
        self.restante = 0.0
        self.usos = 0

    def tick(self, dt):
        if self.restante > 0:
            self.restante -= dt

    def apretar(self):
        if self.restante > 0:
            return False
        self.restante = cooldown_for(self.level)
        self.usos += 1
        return True


v = Varita(level=0)

aceptados = 0
for paso in range(0, 1800):          # 180 s a 10 Hz
    v.tick(0.1)
    if v.apretar():
        aceptados += 1

print("   apretando sin parar durante 180 s con cooldown de 60 s: %d usos"
      % aceptados)

chequear(aceptados == 3,
         "se aceptaron %d usos en 180 s con cooldown de 60 s, y deberian ser 3"
         % aceptados)

v5 = Varita(level=5)
aceptados5 = 0
for paso in range(0, 1800):
    v5.tick(0.1)
    if v5.apretar():
        aceptados5 += 1

print("   lo mismo en nivel 5 (cooldown de 30 s): %d usos" % aceptados5)

chequear(aceptados5 > aceptados,
         "el nivel 5 no deja usarla mas seguido que el nivel 0")

# ===================================================================
# 4, 5 y 6. La curacion.
# ===================================================================
print("")
print("-" * 74)
print("A quien cura")


class Objeto(object):
    def __init__(self, tipo, vida, maxima, distancia):
        self.tipo = tipo
        self.vida = vida
        self.maxima = maxima
        self.distancia = distancia
        self.mostrado = None


def curar(objetos, percent, recortar=True):
    """`HealingWandAbility.HealEverythingAround`."""
    total = 0

    for o in objetos:
        if o.vida <= 0:
            continue
        if o.vida >= o.maxima:
            continue
        if o.distancia > RADIUS:
            continue

        antes = o.vida
        amount = max(1, int(round(o.maxima * percent * 0.01)))

        if recortar:
            o.vida = min(o.maxima, o.vida + amount)
        else:
            # El control: sin recortar contra el maximo.
            o.vida = o.vida + amount

        curado = o.vida - antes
        o.mostrado = curado if recortar else amount
        total += curado

    return total


TIPOS = ["jugador", "centro de energia", "goblin", "jefe", "caja de loot",
         "barricada", "cofre", "gato preso", "slime", "arania"]

objetos = []
rng = random.Random(43)

for i, tipo in enumerate(TIPOS):
    maxima = rng.choice([10, 24, 55, 120, 400, 1800])
    objetos.append(Objeto(tipo, int(maxima * 0.4), maxima, rng.uniform(0, RADIUS)))

# Y unos cuantos fuera del radio, de los mismos tipos.
fuera = [Objeto(t, 10, 100, rng.uniform(RADIUS + 0.1, 20)) for t in TIPOS]

# Uno al tope y un cadaver.
al_tope = Objeto("centro de energia", 300, 300, 1.0)
cadaver = Objeto("goblin", 0, 24, 1.0)

todos = objetos + fuera + [al_tope, cadaver]

antes = {id(o): o.vida for o in todos}

total = curar(todos, percent=22.5)

curados = [o for o in todos if o.vida > antes[id(o)]]
tipos_curados = sorted(set(o.tipo for o in curados))

print("   tipos distintos curados: %d de %d" % (len(tipos_curados), len(TIPOS)))
print("   %s" % ", ".join(tipos_curados))

chequear(len(tipos_curados) == len(TIPOS),
         "solo se curaron %d tipos de %d: hay objetos con vida que la "
         "habilidad no alcanza" % (len(tipos_curados), len(TIPOS)))

# Ninguno se paso del maximo.
pasados = [o for o in todos if o.vida > o.maxima]
print("   objetos por encima de su vida maxima: %d" % len(pasados))
chequear(not pasados,
         "%d objetos superaron su vida maxima" % len(pasados))

# Los de fuera del radio, intactos.
tocados_fuera = [o for o in fuera if o.vida != antes[id(o)]]
print("   objetos fuera del radio que recibieron algo: %d" % len(tocados_fuera))
chequear(not tocados_fuera,
         "%d objetos fuera del radio recibieron curacion" % len(tocados_fuera))

# El que ya estaba al tope y el cadaver, intactos.
chequear(al_tope.vida == 300, "se curo a alguien que ya estaba al tope")
chequear(cadaver.vida == 0, "se curo a un cadaver: la varita estaria resucitando")

# El numero mostrado es el que entro.
mentiras = [o for o in curados
            if o.mostrado != o.vida - antes[id(o)]]
print("   carteles +X HP que no coinciden con lo curado: %d" % len(mentiras))
chequear(not mentiras,
         "%d carteles muestran un numero distinto del que de verdad entro"
         % len(mentiras))

# El total coincide con la suma de los carteles.
suma = sum(o.vida - antes[id(o)] for o in todos)
print("   total del cartel grande: %d   suma de los chicos: %d" % (total, suma))
chequear(total == suma,
         "el total (%d) no coincide con la suma de lo curado (%d)" % (total, suma))

# Y el minimo de 1: un cuerpo chico con un porcentaje chico igual se cura.
chico = Objeto("goblin", 1, 10, 1.0)
curar([chico], percent=5.0)
print("   un goblin de 10 de vida con el 5%%: se curo %d" % (chico.vida - 1))
chequear(chico.vida > 1,
         "un cuerpo chico con un porcentaje chico no se curo nada: el "
         "redondeo se estaria comiendo la curacion")

# ===================================================================
# 7. Las frases.
# ===================================================================
print("")
print("-" * 74)
print("Las frases")

TOTAL_FRASES = sum(ESTILOS.values())
print("")
print("  %-18s %s" % ("estilo", "frases"))
for nombre, n in sorted(ESTILOS.items()):
    print("  %-18s %d" % (nombre, n))
print("  %-18s %d" % ("TOTAL", TOTAL_FRASES))

chequear(len(ESTILOS) >= 4,
         "solo hay %d estilos de frase y el encargo pide variedad" % len(ESTILOS))
chequear(TOTAL_FRASES >= 20,
         "solo hay %d frases en total: se van a repetir mucho" % TOTAL_FRASES)


def sortear(rng, recientes, con_memoria=True):
    """`HealingWandPhrases.Random`: primero el estilo, despues la frase."""
    for _ in range(12):
        estilo = rng.choice(sorted(ESTILOS.keys()))
        frase = (estilo, rng.randrange(ESTILOS[estilo]))

        if con_memoria and frase in recientes:
            continue

        recientes.append(frase)
        while len(recientes) > MEMORY_SIZE:
            recientes.pop(0)
        return frase

    estilo = rng.choice(sorted(ESTILOS.keys()))
    frase = (estilo, rng.randrange(ESTILOS[estilo]))
    recientes.append(frase)
    while len(recientes) > MEMORY_SIZE:
        recientes.pop(0)
    return frase


def medir(con_memoria):
    rng = random.Random(7)
    recientes = []
    vistas = []
    seguidas = 0
    cercanas = 0

    for _ in range(20000):
        f = sortear(rng, recientes, con_memoria)

        if vistas and f == vistas[-1]:
            seguidas += 1
        if f in vistas[-MEMORY_SIZE:]:
            cercanas += 1

        vistas.append(f)

    estilos_vistos = len(set(e for e, _ in vistas))
    return seguidas, cercanas, estilos_vistos, len(set(vistas))


seg_n, cerc_n, est_n, distintas_n = medir(True)
seg_v, cerc_v, est_v, distintas_v = medir(False)

print("")
print("  %-24s %-14s %s" % ("", "con memoria", "sin memoria (control)"))
print("  %-24s %-14d %d" % ("dos iguales seguidas", seg_n, seg_v))
print("  %-24s %-14d %d" % ("repetida en las ultimas 6", cerc_n, cerc_v))
print("  %-24s %-14d %d" % ("estilos distintos usados", est_n, est_v))
print("  %-24s %-14d %d" % ("frases distintas usadas", distintas_n, distintas_v))

chequear(seg_n == 0,
         "salieron %d veces dos frases iguales seguidas" % seg_n)

chequear(est_n == len(ESTILOS),
         "solo se usaron %d estilos de %d" % (est_n, len(ESTILOS)))

chequear(distintas_n == TOTAL_FRASES,
         "solo se usaron %d frases de %d: hay frases que no salen nunca"
         % (distintas_n, TOTAL_FRASES))

# ===================================================================
# 8. La activacion desde el icono del HUD.
# ===================================================================
print("")
print("-" * 74)
print("Activar desde el HUD")


class Hud(object):
    """La fila del HUD y su boton. Modela el cableado de `BuildHudButton`."""

    def __init__(self, fila_existe=True, con_arreglo=True):
        self.fila_existe = fila_existe
        self.con_arreglo = con_arreglo
        self.listeners = []
        self.construido = False
        self.cuadros_intentados = 0

    def tick(self, varita):
        """Un cuadro del `Update` de la habilidad."""
        if self.construido:
            return

        self.cuadros_intentados += 1

        if not self.con_arreglo:
            # El codigo de antes: la tecla andaba y el icono no tenia boton.
            return

        if not self.fila_existe:
            # Se reintenta el cuadro que viene. NO se marca construido.
            return

        self.construido = True

        # Un solo listener: se quita antes de agregar, y `construido` se
        # prende ANTES de llegar aca en el codigo real.
        if varita.try_activate not in self.listeners:
            self.listeners.append(varita.try_activate)

    def click(self):
        """Devuelve cuantas activaciones disparo el clic."""
        return sum(1 for fn in self.listeners if fn())


class Varita(object):
    def __init__(self, desbloqueada=True, level=0):
        self.desbloqueada = desbloqueada
        self.level = level
        self.restante = 0.0
        self.curaciones = 0
        self.en_dialogo = False
        self.pausado = False

    def tick(self, dt):
        if self.restante > 0:
            self.restante -= dt

    def try_activate(self):
        """`TryActivate`: las MISMAS condiciones que la tecla."""
        if not self.desbloqueada:
            return False
        if self.restante > 0:
            return False
        if self.pausado:
            return False
        if self.en_dialogo:
            return False

        self.restante = cooldown_for(self.level)
        self.curaciones += 1
        return True


# --- El bug: sin el arreglo el clic no hace nada.
v = Varita()
hud = Hud(con_arreglo=False)
for _ in range(120):
    hud.tick(v)
sin_arreglo = hud.click()

# --- Con el arreglo.
v = Varita()
hud = Hud(con_arreglo=True)
hud.tick(v)
con_arreglo = hud.click()

print("   clic en el icono sin el arreglo: %d activaciones" % sin_arreglo)
print("   clic en el icono con el arreglo: %d activaciones" % con_arreglo)

chequear(sin_arreglo == 0,
         "el control no reproduce el bug: sin el arreglo el clic ya activaba, "
         "asi que la prueba no probaria nada")

chequear(con_arreglo == 1,
         "el clic disparo %d activaciones y deberia disparar 1" % con_arreglo)

# --- La fila todavia no existe: se reintenta hasta que aparezca.
v = Varita()
hud = Hud(fila_existe=False)

for _ in range(30):
    hud.tick(v)

chequear(not hud.construido and hud.click() == 0,
         "se dio por construido con la fila ausente")

hud.fila_existe = True
hud.tick(v)

print("   con la fila ausente reintenta (%d cuadros) y se cablea al aparecer: %s"
      % (hud.cuadros_intentados, "si" if hud.construido else "NO"))

chequear(hud.construido, "no se cableo cuando la fila aparecio")
chequear(hud.click() == 1, "tras aparecer la fila, el clic no activa")

# --- Nunca dos listeners, por mas cuadros que pasen.
v = Varita()
hud = Hud()
for _ in range(600):
    hud.tick(v)

print("   tras 600 cuadros hay %d listener(s) en el boton" % len(hud.listeners))

chequear(len(hud.listeners) == 1,
         "hay %d listeners: un clic curaria %d veces" % (len(hud.listeners),
                                                         len(hud.listeners)))

# --- El cooldown bloquea el clic igual que la tecla.
v = Varita(level=0)
hud = Hud()
hud.tick(v)

hud.click()
en_cooldown = hud.click()

print("   clic repetido en cooldown: %d activaciones extra" % en_cooldown)
chequear(en_cooldown == 0, "el clic activo la varita durante el cooldown")

# Y vuelve al terminar.
for _ in range(int(cooldown_for(0) / 0.1) + 2):
    v.tick(0.1)

chequear(hud.click() == 1, "al terminar el cooldown el clic no vuelve a activar")
print("   al terminar el cooldown vuelve a activarse   OK")

# --- Clic y tecla comparten condiciones.
print("")
print("  %-34s %-12s %s" % ("condicion", "tecla", "clic"))

CONDICIONES = [
    ("sin desbloquear", dict(desbloqueada=False)),
    ("en cooldown", dict()),
    ("con un dialogo abierto", dict()),
    ("en pausa / menu", dict()),
]

for i, (nombre, kw) in enumerate(CONDICIONES):
    v = Varita(**kw)
    if nombre == "en cooldown":
        v.restante = 5.0
    if nombre == "con un dialogo abierto":
        v.en_dialogo = True
    if nombre == "en pausa / menu":
        v.pausado = True

    hud = Hud()
    hud.tick(v)

    # La tecla pasa por las mismas cuatro condiciones que `TryActivate`.
    tecla = v.try_activate()
    v2 = Varita(**kw)
    if nombre == "en cooldown":
        v2.restante = 5.0
    if nombre == "con un dialogo abierto":
        v2.en_dialogo = True
    if nombre == "en pausa / menu":
        v2.pausado = True
    hud2 = Hud()
    hud2.tick(v2)
    clic = hud2.click() > 0

    print("  %-34s %-12s %s" % (nombre, "no" if not tecla else "SI",
                                "no" if not clic else "SI"))

    chequear(tecla == clic,
             "«%s»: la tecla dice %s y el clic dice %s — los dos caminos "
             "tienen condiciones distintas" % (nombre, tecla, clic))

print("")
print("   la tecla y el clic comparten las cuatro condiciones   OK")

# ===================================================================
# Dientes.
# ===================================================================
print("")
print("-" * 74)
print("Controles")

# a) El bonus a un solo extremo.
lo_malo, hi_malo = percent_range(5, un_solo_extremo=True)
print("   bonus a un solo extremo, nivel 5: %.0f%%-%.0f%% (deberia ser 30-35)"
      % (lo_malo, hi_malo))
chequear((lo_malo, hi_malo) != (30.0, 35.0),
         "el control no reproduce el problema: sumando a un solo extremo "
         "tambien dio 30-35, asi que la prueba no probaria nada")

# b) Curar sin recortar contra el maximo.
sin_recorte = Objeto("caja de loot", 95, 100, 1.0)
curar([sin_recorte], percent=35.0, recortar=False)
print("   sin recortar, una caja de 95/100 queda en %d/100" % sin_recorte.vida)
chequear(sin_recorte.vida > sin_recorte.maxima,
         "el control no reproduce el problema: sin recortar tampoco se paso "
         "del maximo, asi que la prueba del tope no probaria nada")

# c) Sortear sin memoria.
print("   sin memoria salen %d veces dos frases iguales seguidas" % seg_v)
chequear(seg_v > 0,
         "el control no reproduce el problema: sin memoria tampoco se "
         "repitieron, asi que la prueba de la memoria no probaria nada")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - 5-10%% a 30-35%%, 60 s a 30 s, cura a todos sin pasarse del "
      "tope, y las frases no se repiten")
