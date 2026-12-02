# -*- coding: utf-8 -*-
"""
Tarea 30 - el Libro de Asistencia del gato (`CatCodex` + `CatCodexProgress`).

LA DECISION QUE SE COMPRUEBA. El catalogo NO lleva un registro propio de
descubrimientos: cada entrada le pregunta al sistema que ya tiene la respuesta
(`PlayerProgress`, `AbilityBookProgress`, `CenterLoreProgress`...). Un segundo
registro en paralelo seria un segundo sitio donde marcar las cosas, y bastaria
con que alguien agregue una forma nueva de conseguir una habilidad y se olvide
de avisarle al libro para que el libro mienta.

QUE COMPRUEBA
  1. Que una entrada no descubierta NO se muestre por ningun camino.
  2. Que descubrir algo en el juego la haga aparecer sin tocar el libro.
  3. Que no haya entradas duplicadas, y que agregar una repetida se rechace.
  4. Que las novedades se marquen y que LEERLAS las desmarque.
  5. Que volver a abrir la misma entrada no duplique nada en el guardado.
  6. Que lo leido sobreviva a guardar y cargar, y que "Empezar de Nuevo" lo
     borre.
  7. Que solo exista el minijuego 1 y que sea el unico con boton de jugar.

El control lleva un registro propio en paralelo y exige que se desincronice.
"""
import sys

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


# ==================================================== el estado del juego

class Juego(object):
    """Los sistemas que ya existen y a los que el catalogo pregunta."""

    def __init__(self):
        self.lore = set()          # CenterLoreProgress
        self.habilidades = set()   # PlayerProgress, via AbilityPickup.IsUnlocked
        self.desafios = set()      # AbilityBookProgress
        self.luna = False          # DormantEnergyCenter
        self.murio = False


# ==================================================== el catalogo

class Entrada(object):
    def __init__(self, eid, categoria, titulo, conocida, jugable=-1):
        self.id = eid
        self.categoria = categoria
        self.titulo = titulo
        self._conocida = conocida
        self.jugable = jugable

    def conocida(self, juego):
        return self._conocida(juego)


class Codex(object):
    def __init__(self, juego, registro_propio=False):
        self.juego = juego
        self.entradas = []
        self.leidas = set()
        self.rechazadas = 0

        # El control: un registro propio de "descubierto", que hay que
        # acordarse de actualizar.
        self.registro_propio = registro_propio
        self.descubierto = set()

        self._build()

    def add(self, entrada):
        for e in self.entradas:
            if e.id == entrada.id:
                self.rechazadas += 1
                return
        self.entradas.append(entrada)

    def _build(self):
        j = self.juego

        self.add(Entrada("mec.piso", "mecanicas", "Apagar un piso",
                         lambda g: "piso" in g.lore))
        self.add(Entrada("mec.grietas", "mecanicas", "Las grietas",
                         lambda g: "grietas" in g.lore))
        self.add(Entrada("mec.muerte", "mecanicas", "Caer no cuesta nada",
                         lambda g: "progreso" in g.lore))

        for hab in ("daga", "boomerang", "varita", "cetro"):
            self.add(Entrada("hab." + hab, "habilidades", hab,
                             lambda g, h=hab: h in g.habilidades))

        self.add(Entrada("lib.que", "libreros", "Que es un librero",
                         lambda g: len(g.desafios) > 0))

        self.add(Entrada("mini.0", "minijuegos", "El peso del mundo",
                         lambda g: True, jugable=0))

        self.add(Entrada("centro.tierra", "centros", "La Tierra",
                         lambda g: True))
        self.add(Entrada("centro.luna", "centros", "La Luna",
                         lambda g: g.luna))

        self.add(Entrada("ene.que", "energia", "Que es la energia",
                         lambda g: "piso" in g.lore))
        self.add(Entrada("ene.muerte", "energia", "Lo que se te escapa",
                         lambda g: g.murio))

    def conocida(self, entrada):
        if self.registro_propio:
            # El control: se mira el registro propio, que alguien tiene que
            # acordarse de llenar.
            return entrada.id in self.descubierto
        return entrada.conocida(self.juego)

    def conocidas_en(self, categoria):
        return [e for e in self.entradas
                if e.categoria == categoria and self.conocida(e)]

    def es_nueva(self, entrada):
        return self.conocida(entrada) and entrada.id not in self.leidas

    def nuevas_total(self):
        return sum(1 for e in self.entradas if self.es_nueva(e))

    def leer(self, eid):
        """Devuelve el texto, o None si no se puede abrir."""
        for e in self.entradas:
            if e.id != eid:
                continue
            if not self.conocida(e):
                return None
            self.leidas.add(eid)
            return e.titulo
        return None

    # --- guardado
    def export(self):
        return ",".join(sorted(self.leidas))

    def importar(self, texto):
        self.leidas = set(x for x in texto.split(",") if x)


print("=" * 74)
print("Tarea 30 - el Libro de Asistencia")
print("=" * 74)

# ===================================================================
# 1 y 2. Solo se muestra lo descubierto.
# ===================================================================
j = Juego()
c = Codex(j)

print("")
print("  %-26s %-10s %s" % ("categoria", "al empezar", "tras descubrir todo"))

CATS = ["mecanicas", "habilidades", "libreros", "minijuegos", "centros", "energia"]

antes = {cat: len(c.conocidas_en(cat)) for cat in CATS}

# El jugador juega: el Centro le explica cosas, consigue habilidades, gana un
# desafio, despierta la Luna y se muere una vez.
j.lore.update(["piso", "grietas", "progreso"])
j.habilidades.update(["daga", "varita"])
j.desafios.add(0)
j.luna = True
j.murio = True

despues = {cat: len(c.conocidas_en(cat)) for cat in CATS}

for cat in CATS:
    print("  %-26s %-10d %d" % (cat, antes[cat], despues[cat]))
    chequear(despues[cat] >= antes[cat],
             "la categoria %s PERDIO entradas al descubrir cosas" % cat)

chequear(antes["mecanicas"] == 0,
         "el libro mostraba %d mecanicas antes de que el Centro explicara nada"
         % antes["mecanicas"])

chequear(antes["habilidades"] == 0,
         "el libro mostraba %d habilidades sin tener ninguna"
         % antes["habilidades"])

chequear(despues["mecanicas"] == 3,
         "tras explicarlas, solo aparecen %d mecanicas de 3"
         % despues["mecanicas"])

# Las habilidades que NO tiene siguen sin aparecer.
titulos = [e.titulo for e in c.conocidas_en("habilidades")]
print("")
print("   habilidades visibles: %s (de 4 posibles)" % titulos)

chequear("boomerang" not in titulos and "cetro" not in titulos,
         "aparecen habilidades que el jugador no consiguio: %s" % titulos)

# Y no se puede abrir una entrada no descubierta ni sabiendo su id.
chequear(c.leer("hab.cetro") is None,
         "se pudo abrir una entrada no descubierta pasando su id directo")

print("   y no se pueden abrir aunque se pida su id   OK")

# ===================================================================
# 3. Sin duplicados.
# ===================================================================
print("")
print("-" * 74)
print("Duplicados")

ids = [e.id for e in c.entradas]
print("   entradas: %d    ids distintos: %d" % (len(ids), len(set(ids))))

chequear(len(ids) == len(set(ids)),
         "hay ids repetidos en el catalogo: %d entradas y %d ids"
         % (len(ids), len(set(ids))))

antes_n = len(c.entradas)
c.add(Entrada("mini.0", "minijuegos", "Repetida", lambda g: True))

print("   al agregar una repetida: %d entradas (eran %d), rechazadas %d"
      % (len(c.entradas), antes_n, c.rechazadas))

chequear(len(c.entradas) == antes_n,
         "una entrada repetida entro igual en el catalogo")
chequear(c.rechazadas == 1, "la repetida no quedo registrada como rechazada")

# ===================================================================
# 4 y 5. Las novedades.
# ===================================================================
print("")
print("-" * 74)
print("Las novedades")

nuevas = c.nuevas_total()
print("   entradas nuevas sin leer: %d" % nuevas)

chequear(nuevas > 0, "no hay ninguna entrada marcada como nueva")

c.leer("mec.piso")
tras_leer = c.nuevas_total()

print("   tras leer una: %d" % tras_leer)

chequear(tras_leer == nuevas - 1,
         "leer una entrada no la desmarco: %d -> %d" % (nuevas, tras_leer))

# Releer la misma no duplica nada.
antes_texto = c.export()
for _ in range(10):
    c.leer("mec.piso")

print("   tras releerla 10 veces, el guardado es identico: %s"
      % ("si" if c.export() == antes_texto else "NO"))

chequear(c.export() == antes_texto,
         "releer la misma entrada cambio el guardado: se estaria duplicando")

# ===================================================================
# 6. El guardado.
# ===================================================================
print("")
print("-" * 74)
print("Guardar y cargar")

c.leer("centro.luna")
texto = c.export()

otro = Codex(j)
otro.importar(texto)

print("   guardado: %r" % texto)
print("   al cargar, nuevas: %d (antes %d)" % (otro.nuevas_total(), c.nuevas_total()))

chequear(otro.nuevas_total() == c.nuevas_total(),
         "lo leido no sobrevivio a guardar y cargar")

otro.importar("")
chequear(otro.nuevas_total() > c.nuevas_total(),
         "Empezar de Nuevo no devolvio las entradas a 'sin leer'")

print("   Empezar de Nuevo las devuelve a sin leer   OK")

# ===================================================================
# 7. Los minijuegos.
# ===================================================================
print("")
print("-" * 74)
print("Los minijuegos")

minis = c.conocidas_en("minijuegos")
jugables = [e for e in c.entradas if e.jugable >= 0]

print("   entradas de minijuego: %d    con boton de jugar: %d"
      % (len(minis), len(jugables)))

chequear(len(minis) == 1,
         "hay %d minijuegos en el libro y solo existe 1: se estaria "
         "prometiendo contenido que no se puede jugar" % len(minis))

chequear(len(jugables) == 1, "hay %d entradas jugables y deberia haber 1"
         % len(jugables))

chequear(jugables[0].jugable == 0,
         "el boton de jugar apunta al minijuego %d" % jugables[0].jugable)

# ===================================================================
# Dientes: un registro propio en paralelo.
# ===================================================================
print("")
print("-" * 74)
print("Control: un registro propio de descubrimientos")

j2 = Juego()
j2.habilidades.add("varita")        # el jugador SI tiene la varita

paralelo = Codex(j2, registro_propio=True)
derivado = Codex(j2)

p_vis = [e.titulo for e in paralelo.conocidas_en("habilidades")]
d_vis = [e.titulo for e in derivado.conocidas_en("habilidades")]

print("   el jugador tiene la varita.")
print("   con registro propio el libro muestra: %s" % p_vis)
print("   preguntandole al juego muestra:        %s" % d_vis)

chequear("varita" in d_vis,
         "preguntandole al juego tampoco aparece la varita")

chequear("varita" not in p_vis,
         "el control no reproduce el problema: el registro paralelo tambien la "
         "mostro, asi que la prueba no probaria nada")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - solo lo descubierto, sin duplicados, novedades marcadas y "
      "un solo minijuego jugable")
