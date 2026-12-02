# -*- coding: utf-8 -*-
"""
Simula guardar y cargar con grietas, jefes, llaves, candados, puertas y cofres
a medio resolver — el punto 4.6.

QUE MODELA. Los cuatro registros persistentes del juego (`CrateProgress`,
`LockProgress`, `DoorProgress`, `ChestProgress`), como se construyen los ID, y
lo que corre al cargar la escena: el `Awake` de `BreakableLootObjectBase` (que
decide si una Grieta nace rota) y el `Start` de `SpawnPointObjective`
(`RestorePendingKey` + `RestorePendingDefender`).

LA INVARIANTE QUE PERSIGUE. Un candado cerrado SIEMPRE tiene que tener alguna
forma de abrirse: o la Grieta todavia esta entera, o su llave existe en algun
lado, o su jefe esta vivo para soltarla. Un candado cerrado sin ninguna de las
tres es una partida trabada, que es justo lo que se reporto.

TIENE DIENTES. Cada caso se corre DOS veces: con el modelo viejo (ID sin piso,
jefe no repuesto) y con el nuevo. Se exige que el viejo FALLE donde tiene que
fallar — si un caso pasa con los dos modelos, no esta probando el arreglo.
"""
import sys

RIFTS = ("SpawnPoint1", "SpawnPoint2", "SpawnPoint3")
fallos = []


class Partida(object):
    """`scoped` = los ID llevan el piso adentro (`LevelScopedId`).
    `repone_jefe` = `RestorePendingDefender` existe."""

    def __init__(self, scoped, repone_jefe):
        self.scoped = scoped
        self.repone_jefe = repone_jefe
        # --- lo que se guarda en el archivo
        self.crate_broken = set()
        self.unlocked = set()
        self.dropped = set()
        self.paid = set()
        self.purchases = {}
        self.piso = 0
        # --- lo que vive en la escena
        self.grietas = {}
        self.cargar_escena()

    # ------------------------------------------------------------- los ID
    def rid(self, nombre):
        if self.scoped:
            return "p%d_%s" % (self.piso, nombre)
        return nombre

    def door_id(self, celda):
        crudo = "ProceduralDoor_%d_%d" % celda
        if self.scoped:
            return "p%d_%s" % (self.piso, crudo)
        return crudo

    def chest_id(self, nombre):
        return self.rid(nombre)

    # --------------------------------------------- cargar / recargar escena
    def cargar_escena(self):
        """Awake + Start de las tres Grietas, igual que al cargar la partida,
        morir o apretar R."""
        self.grietas = {}

        for nombre in RIFTS:
            oid = self.rid(nombre)
            nace_rota = oid in self.crate_broken

            g = {"oid": oid, "rota": nace_rota, "jefe": False, "llave": False}

            # Start -> RestorePendingKey
            if oid in self.dropped:
                g["llave"] = True

            # Start -> RestorePendingDefender
            if nace_rota and self.repone_jefe:
                if oid not in self.unlocked and oid not in self.dropped:
                    g["jefe"] = True

            self.grietas[nombre] = g

    # --------------------------------------------------- guardar y cargar
    def guardar(self):
        return (set(self.crate_broken), set(self.unlocked), set(self.dropped),
                set(self.paid), dict(self.purchases), self.piso)

    def cargar(self, snap):
        self.crate_broken = set(snap[0])
        self.unlocked = set(snap[1])
        self.dropped = set(snap[2])
        self.paid = set(snap[3])
        self.purchases = dict(snap[4])
        self.piso = snap[5]
        self.cargar_escena()

    def bajar_de_piso(self):
        self.piso += 1
        self.cargar_escena()

    # ------------------------------------------------------- jugar el piso
    def romper(self, nombre):
        g = self.grietas[nombre]
        assert not g["rota"], "ya estaba rota"
        g["rota"] = True
        self.crate_broken.add(g["oid"])
        g["jefe"] = True                      # DropLoot -> SpawnLastStandDefender

    def matar_jefe(self, nombre):
        g = self.grietas[nombre]
        assert g["jefe"], "no hay jefe"
        g["jefe"] = False
        self.dropped.add(g["oid"])            # LockProgress.SetKeyDropped
        g["llave"] = True

    def recoger_llave(self, nombre):
        """La llave sale del piso y se pone a seguir al jugador. Sigue
        PENDIENTE hasta que llega al candado (`FlyingKeyEffect.Arrive`)."""
        g = self.grietas[nombre]
        assert g["llave"], "no hay llave"
        g["llave"] = "volando"

    def usar_llave(self, nombre):
        g = self.grietas[nombre]
        assert g["llave"], "no hay llave"
        g["llave"] = False
        self.unlocked.add(g["oid"])           # MarkUnlocked
        self.dropped.discard(g["oid"])

    def pagar_puerta(self, celda):
        self.paid.add(self.door_id(celda))

    def puerta_pagada(self, celda):
        return self.door_id(celda) in self.paid

    def comprar_en_cofre(self, nombre):
        cid = self.chest_id(nombre)
        self.purchases[cid] = self.purchases.get(cid, 0) + 1

    def compras(self, nombre):
        return self.purchases.get(self.chest_id(nombre), 0)

    # ---------------------------------------------------- la invariante
    def trabados(self):
        """Candados cerrados sin ninguna forma de abrirse."""
        malos = []
        for nombre in sorted(self.grietas):
            g = self.grietas[nombre]
            if g["oid"] in self.unlocked:
                continue
            if g["rota"] and not g["jefe"] and not g["llave"]:
                malos.append(nombre)
        return malos

    def puerta_abre(self):
        for g in self.grietas.values():
            if g["oid"] not in self.unlocked:
                return False
        return True


# =====================================================================
# Cada caso devuelve la lista de problemas que encontro.
# =====================================================================

def caso1_guardar_con_el_jefe_vivo(p):
    """Criterios 1, 2 y 3. Romper la Grieta, NO matar al jefe, guardar, cargar.
    Es la ventana donde la Grieta ya esta anotada como rota pero la llave
    todavia no existe."""
    p.romper("SpawnPoint1")
    p.matar_jefe("SpawnPoint1")
    p.recoger_llave("SpawnPoint1")
    p.usar_llave("SpawnPoint1")

    p.romper("SpawnPoint2")                   # jefe vivo, llave sin existir
    snap = p.guardar()
    p.cargar(snap)

    problemas = []
    if p.trabados():
        problemas.append("candado imposible tras guardar con el jefe vivo: %s"
                         % p.trabados())
    if p.grietas["SpawnPoint1"]["oid"] not in p.unlocked:
        problemas.append("el candado ya abierto volvio a cerrarse")
    if not p.grietas["SpawnPoint2"]["rota"]:
        problemas.append("la Grieta rota volvio entera (eso seria reiniciar el piso)")
    return problemas


def caso2_llave_en_el_piso(p):
    """Criterio 4: el jefe murio y la llave quedo tirada."""
    p.romper("SpawnPoint1")
    p.matar_jefe("SpawnPoint1")
    snap = p.guardar()
    p.cargar(snap)

    problemas = []
    if not p.grietas["SpawnPoint1"]["llave"]:
        problemas.append("la llave tirada desaparecio al cargar")
    if p.trabados():
        problemas.append("candado imposible: %s" % p.trabados())
    return problemas


def caso3_llave_en_la_mano(p):
    """Criterio 4: la llave ya se recogio y va siguiendo al jugador, pero
    todavia no llego al candado."""
    p.romper("SpawnPoint1")
    p.matar_jefe("SpawnPoint1")
    p.recoger_llave("SpawnPoint1")
    snap = p.guardar()
    p.cargar(snap)

    problemas = []
    if not p.grietas["SpawnPoint1"]["llave"]:
        problemas.append("la llave recogida se perdio: candado sin solucion")
    if p.grietas["SpawnPoint1"]["oid"] in p.unlocked:
        problemas.append("el candado se abrio solo sin que la llave llegara")
    if p.trabados():
        problemas.append("candado imposible: %s" % p.trabados())
    return problemas


def caso4_piso_nuevo(p):
    """Criterio 6: bajar a un piso nuevo lo tiene que encontrar entero, sin
    mezclar nada del anterior."""
    for nombre in RIFTS:
        p.romper(nombre)
        p.matar_jefe(nombre)
        p.recoger_llave(nombre)
        p.usar_llave(nombre)

    problemas = []
    if not p.puerta_abre():
        problemas.append("la puerta de salida no abre con los tres candados abiertos")

    p.pagar_puerta((31, 12))
    p.comprar_en_cofre("Chest1")
    p.comprar_en_cofre("Chest1")

    p.bajar_de_piso()

    for nombre in sorted(p.grietas):
        g = p.grietas[nombre]
        if g["rota"]:
            problemas.append("%s nace ROTA en el piso nuevo (progreso del piso anterior)" % nombre)
        if g["oid"] in p.unlocked:
            problemas.append("%s nace con el candado ya abierto en el piso nuevo" % nombre)
        if g["llave"]:
            problemas.append("%s nace con una llave residual del piso anterior" % nombre)

    if p.trabados():
        problemas.append("piso nuevo con candado imposible: %s" % p.trabados())
    if p.puerta_pagada((31, 12)):
        problemas.append("la puerta de pago del piso nuevo ya estaba pagada")
    if p.compras("Chest1") != 0:
        problemas.append("el cofre del piso nuevo arranca con %d compras encima"
                         % p.compras("Chest1"))
    return problemas


def caso5_guardar_y_cargar_muchas_veces(p):
    """Criterio 5: cinco vueltas no tienen que acumular nada."""
    p.romper("SpawnPoint1")
    p.matar_jefe("SpawnPoint1")
    p.recoger_llave("SpawnPoint1")
    p.usar_llave("SpawnPoint1")
    p.romper("SpawnPoint2")

    problemas = []
    anterior = None

    for vuelta in range(5):
        snap = p.guardar()
        p.cargar(snap)

        escena = []
        for nombre in sorted(p.grietas):
            g = p.grietas[nombre]
            escena.append((nombre, g["rota"], bool(g["jefe"]), bool(g["llave"])))

        ahora = (sorted(p.crate_broken), sorted(p.unlocked), sorted(p.dropped),
                 escena)

        if anterior is not None and ahora != anterior:
            problemas.append("la vuelta %d cambio el estado respecto de la anterior" % vuelta)
        anterior = ahora

        if p.trabados():
            problemas.append("vuelta %d: candado imposible %s" % (vuelta, p.trabados()))

    return problemas


def caso6_matar_al_jefe_repuesto(p):
    """El jefe repuesto tiene que servir para lo que vino: soltar la llave y
    dejar terminar el piso."""
    for nombre in RIFTS:
        p.romper(nombre)

    snap = p.guardar()
    p.cargar(snap)

    problemas = []
    for nombre in RIFTS:
        g = p.grietas[nombre]
        if not g["jefe"]:
            problemas.append("%s volvio sin jefe y sin llave" % nombre)
            continue
        p.matar_jefe(nombre)
        p.recoger_llave(nombre)
        p.usar_llave(nombre)

    if problemas:
        return problemas

    if not p.puerta_abre():
        problemas.append("no se pudo terminar el piso despues de cargar")
    if p.trabados():
        problemas.append("quedo un candado imposible: %s" % p.trabados())
    return problemas


CASOS = [
    ("1. guardar con el jefe vivo", caso1_guardar_con_el_jefe_vivo, True),
    ("2. llave tirada en el piso", caso2_llave_en_el_piso, False),
    ("3. llave recogida, sin usar", caso3_llave_en_la_mano, False),
    ("4. bajar a un piso nuevo", caso4_piso_nuevo, True),
    ("5. guardar y cargar 5 veces", caso5_guardar_y_cargar_muchas_veces, True),
    ("6. matar al jefe repuesto", caso6_matar_al_jefe_repuesto, True),
]


print("=" * 70)
print("4.6 - persistencia de grietas, jefes, llaves, candados y puertas")
print("=" * 70)

for titulo, fn, debe_fallar_el_viejo in CASOS:
    nuevos = fn(Partida(scoped=True, repone_jefe=True))
    viejos = fn(Partida(scoped=False, repone_jefe=False))

    estado = "OK" if not nuevos else "FALLA"
    print("")
    print("%-34s %s" % (titulo, estado))

    for m in nuevos:
        print("   ! %s" % m)
        fallos.append("%s: %s" % (titulo, m))

    if debe_fallar_el_viejo:
        if viejos:
            print("   (el modelo viejo falla aca, como se esperaba: %s)" % viejos[0])
        else:
            msg = "el caso no distingue el arreglo: el modelo viejo tambien pasa"
            print("   ! %s" % msg)
            fallos.append("%s: %s" % (titulo, msg))

print("")
print("=" * 70)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - ningun candado imposible en ninguno de los seis casos")
