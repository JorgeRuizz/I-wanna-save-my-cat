# -*- coding: utf-8 -*-
"""
Verificación del estallido de energía al morir — espejo en Python de
`Currency`, `DeathEnergyBurst` y la pausa de recolección de `PickupBase`.

El bug que originó estas pruebas: `Currency.Add` arrancaba con
`if (amount <= 0) return;`, así que `Currency.Add(-total)` compilaba, se leía
perfecto y no hacía nada. El estallido no descontaba, el jugador conservaba el
saldo Y las monedas, y morir multiplicaba la energía.

Cada prueba trae su CONTROL, que es la versión equivocada y TIENE QUE FALLAR.

Sale con código 1 si algo no cuadra.
"""

import sys

fallas = []


def exigir(condicion, mensaje):
    if not condicion:
        fallas.append(mensaje)


def exigir_control_falla(condicion, mensaje):
    if condicion:
        fallas.append("CONTROL SIN DIENTES: " + mensaje)


# ===================== EL MONEDERO =====================

class Monedero(object):
    """Espejo de `Currency`."""

    def __init__(self, inicial=0):
        self.cantidad = inicial

    def add(self, monto):
        if monto == 0:
            return
        self.cantidad = max(0, self.cantidad + monto)

    def try_spend(self, monto):
        if monto <= 0 or self.cantidad < monto:
            return False
        self.cantidad -= monto
        return True


class MonederoViejo(Monedero):
    """EL CONTROL: el `Currency.Add` de antes, que descartaba los negativos en
    silencio. Es la causa raíz de todo lo que reportó el usuario."""

    def add(self, monto):
        if monto <= 0:
            return
        self.cantidad += monto


# ===================== 1. RESTAR DE VERDAD =====================

m = Monedero(500)
m.add(-200)
exigir(m.cantidad == 300, "restar 200 de 500 dejo %d" % m.cantidad)

m = Monedero(500)
m.add(-500)
exigir(m.cantidad == 0, "restar todo dejo %d, no cero" % m.cantidad)

# Nunca negativo: perder 900 teniendo 300 deja cero, no -600.
m = Monedero(300)
m.add(-900)
exigir(m.cantidad == 0, "restar de mas dejo %d: el saldo no puede ser negativo" % m.cantidad)

# Y sumar sigue sumando igual que siempre.
m = Monedero(100)
m.add(50)
exigir(m.cantidad == 150, "sumar se rompio: %d" % m.cantidad)

m = Monedero(100)
m.add(0)
exigir(m.cantidad == 100, "sumar cero movio el saldo: %d" % m.cantidad)

# La diferencia con try_spend sigue siendo real y no se borro: una COMPRA se
# niega entera si no alcanza, una PERDIDA se lleva lo que haya.
m = Monedero(300)
exigir(not m.try_spend(900), "try_spend dejo comprar sin que alcance")
exigir(m.cantidad == 300, "try_spend fallido igual toco el saldo: %d" % m.cantidad)

c = MonederoViejo(500)
c.add(-200)
exigir_control_falla(c.cantidad == 300,
                     "el Add viejo tendria que ignorar el negativo y dejar 500 (dejo %d)" % c.cantidad)


# ===================== 2. EL ESTALLIDO NO DUPLICA =====================

CONTEO_MIN, CONTEO_MAX = 6, 16


def estallar(monedero, ya_estallo, conteo_crudo=10, intensidad=1.0):
    """Espejo de `DeathEnergyBurst.Spill`. Devuelve (monedas, ya_estallo)."""
    if ya_estallo:
        return [], ya_estallo

    total = monedero.cantidad
    if total <= 0:
        return [], ya_estallo

    ya_estallo = True

    cantidad = max(1, min(int(round(conteo_crudo * intensidad)), CONTEO_MAX * 2, total))

    monedero.add(-total)

    cada = total // cantidad
    resto = total - cada * cantidad

    monedas = []
    for i in range(cantidad):
        valor = cada + (resto if i == 0 else 0)
        if valor > 0:
            monedas.append(valor)

    return monedas, ya_estallo


def recoger_todas(monedero, monedas):
    for valor in monedas:
        monedero.add(valor)


# El caso exacto que reporto el usuario: muere con energia, y las monedas del
# piso tienen que sumar EXACTAMENTE lo que perdio.
for total in (80, 362, 1000, 5792, 1, 7, 13):
    m = Monedero(total)
    monedas, _ = estallar(m, False)

    exigir(m.cantidad == 0,
           "con %d de energia el jugador quedo con %d al morir, deberia quedar en 0" % (total, m.cantidad))
    exigir(sum(monedas) == total,
           "con %d de energia las monedas suman %d: no cierra" % (total, sum(monedas)))

    # Y si las junta TODAS, vuelve a tener lo que tenia. Ni mas.
    recoger_todas(m, monedas)
    exigir(m.cantidad == total,
           "juntando todas las monedas de %d quedo con %d: se duplico" % (total, m.cantidad))

# El control: con el Add viejo, morir con 80 deja al jugador con 80 Y con 80 en
# monedas. Juntarlas da 160 — que es literalmente lo que el usuario describio.
c = MonederoViejo(80)
monedas_c, _ = estallar(c, False)
exigir_control_falla(c.cantidad == 0,
                     "con el Add viejo el saldo tendria que quedar intacto en 80 (quedo %d)" % c.cantidad)
recoger_todas(c, monedas_c)
exigir_control_falla(c.cantidad == 80,
                     "con el Add viejo juntar las monedas tendria que dar 160 (dio %d)" % c.cantidad)


# ===================== 3. UN SOLO ESTALLIDO POR MUERTE =====================

m = Monedero(500)
monedas1, ya = estallar(m, False)
monedas2, ya = estallar(m, ya)

exigir(len(monedas2) == 0, "el segundo estallido solto %d monedas" % len(monedas2))
exigir(sum(monedas1) == 500, "el primer estallido solto %d" % sum(monedas1))
exigir(m.cantidad == 0, "despues de dos estallidos el saldo quedo en %d" % m.cantidad)

# Morir sin energia NO gasta el estallido de la proxima muerte.
m = Monedero(0)
_, ya = estallar(m, False)
exigir(not ya, "morir sin energia consumio el estallido de la proxima muerte")

m.add(300)
monedas, ya = estallar(m, ya)
exigir(sum(monedas) == 300, "la muerte siguiente solto %d en vez de 300" % sum(monedas))


def estallar_sin_guarda(monedero, conteo_crudo=10):
    """El control: sin la bandera de "ya estallo"."""
    total = monedero.cantidad
    if total <= 0:
        return []
    cantidad = max(1, min(conteo_crudo, total))
    monedero.add(-total)
    cada = total // cantidad
    resto = total - cada * cantidad
    return [cada + (resto if i == 0 else 0) for i in range(cantidad)]

c = Monedero(500)
sueltas_a = estallar_sin_guarda(c)
# Con el saldo ya en cero el segundo no suelta nada, asi que para que el
# control muerda hay que mirar el caso real: el jugador junta algo del piso
# entre las dos pasadas del mismo evento de muerte.
c.add(120)
sueltas_b = estallar_sin_guarda(c)
exigir_control_falla(len(sueltas_b) == 0,
                     "sin la guarda, el mismo evento de muerte tendria que poder estallar dos veces")


# ===================== 4. LA PAUSA DEL LOOT ES IDEMPOTENTE =====================

class Loot(object):
    """Espejo de la cuenta de pausas de `PickupBase` mas la guarda de
    `PlayerDeathHandler`."""

    def __init__(self):
        self.pausas = 0
        self.pausado_por_muerte = False

    @property
    def se_puede_recoger(self):
        return self.pausas <= 0

    def pausar_por_muerte(self):
        if self.pausado_por_muerte:
            return
        self.pausado_por_muerte = True
        self.pausas += 1

    def reanudar_tras_muerte(self):
        if not self.pausado_por_muerte:
            return
        self.pausado_por_muerte = False
        self.pausas = max(0, self.pausas - 1)


l = Loot()
exigir(l.se_puede_recoger, "el loot arranco pausado")

l.pausar_por_muerte()
exigir(not l.se_puede_recoger, "la muerte no pauso la recoleccion")

# Dos veces la misma muerte no deja la cuenta trabada.
l.pausar_por_muerte()
l.pausar_por_muerte()
l.reanudar_tras_muerte()
exigir(l.se_puede_recoger,
       "tras pausar 3 veces y reanudar 1 el loot quedo trabado (cuenta %d)" % l.pausas)

# Y reanudar de mas no le roba la pausa a otro sistema.
l = Loot()
l.pausas = 1              # otro sistema (el iman, un dialogo) pidio la suya
l.reanudar_tras_muerte()
exigir(not l.se_puede_recoger,
       "reanudar sin haber pausado le quito la pausa a otro sistema")


class LootSinGuarda(Loot):
    """El control: el par sin bandera, llamando directo a la cuenta."""

    def pausar_por_muerte(self):
        self.pausas += 1

    def reanudar_tras_muerte(self):
        self.pausas = max(0, self.pausas - 1)

c = LootSinGuarda()
c.pausar_por_muerte()
c.pausar_por_muerte()
c.reanudar_tras_muerte()
exigir_control_falla(c.se_puede_recoger,
                     "sin la bandera, pausar dos veces y reanudar una tendria que dejar el loot trabado")

c = LootSinGuarda()
c.pausas = 1
c.reanudar_tras_muerte()
exigir_control_falla(not c.se_puede_recoger,
                     "sin la bandera, reanudar de mas tendria que robarle la pausa a otro sistema")


# ===================== 5. NADA SE RECOGE DURANTE TODO EL PROCESO =====================
#
# El encargo lo pide entero: muerte, explosion y respawn.

def vida_de_una_muerte(saldo_inicial):
    """Corre el flujo completo y devuelve (saldo_final, recogidas_indebidas)."""
    m = Monedero(saldo_inicial)
    loot = Loot()
    indebidas = 0

    # 1. Muere: se pausa ANTES de escupir.
    loot.pausar_por_muerte()
    monedas, _ = estallar(m, False)

    # 2. La explosion: las monedas vuelan por el piso varios cuadros, y el
    #    jugador esta tirado justo encima de ellas.
    for _ in range(180):
        if loot.se_puede_recoger:
            indebidas += len(monedas)
            break

    # 3. LA VENTANA NUEVA: el menu de Game Over ya esta en pantalla y el
    #    mundo sigue andando 2.5 segundos para que el estallido termine (ver
    #    `Shop.OpenForRetry`). El loot sigue trabado: la pausa la tomo la
    #    muerte y no la suelta hasta el reintento confirmado.
    for _ in range(150):
        if loot.se_puede_recoger:
            indebidas += len(monedas)
            break

    # 4. El respawn, todavia en pausa.
    for _ in range(120):
        if loot.se_puede_recoger:
            indebidas += len(monedas)
            break

    # 5. Recien al volver a ser jugable se destraba.
    loot.reanudar_tras_muerte()

    return m.cantidad, indebidas, monedas, loot

saldo, indebidas, monedas, loot = vida_de_una_muerte(1000)

exigir(indebidas == 0,
       "se recogieron monedas durante la muerte, el estallido, la ventana del "
       "menu de Game Over o el respawn")
exigir(saldo == 0, "al terminar el respawn el jugador tenia %d, deberia tener 0" % saldo)
exigir(sum(monedas) == 1000, "las monedas del piso suman %d, no 1000" % sum(monedas))
exigir(loot.se_puede_recoger, "al volver a ser jugable el loot siguio trabado")

# Y la recoleccion normal, despues, funciona igual que siempre.
recoger_todas(Monedero(0), [])
m = Monedero(0)
recoger_todas(m, monedas)
exigir(m.cantidad == 1000, "juntando las monedas despues del respawn quedo %d" % m.cantidad)


# ===================== RESULTADO =====================

if fallas:
    print("FALLA (%d):" % len(fallas))
    for f in fallas:
        print("  - " + f)
    sys.exit(1)

print("OK: el estallido pasa las 5 pruebas, y los 6 controles fallan como deben")
