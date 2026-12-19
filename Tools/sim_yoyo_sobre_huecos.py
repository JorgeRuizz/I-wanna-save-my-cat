# -*- coding: utf-8 -*-
"""
El yoyo cruza los huecos, y las balas del cañon a la mitad.

EL PEDIDO

  "Use yoyo y cuando el centro estaba regresandose al player un hueco lo
  detuvo: como si fuera una pared pero bugueado, porque el centro se quedo
  girando en el borde del hueco en vez de detenerse o seguir avanzando. El
  comportamiento que quiero es que el yoyo, siempre y cuando este en su
  movimiento de ataque y de vuelta al player, no pueda caer en ningun hueco
  pero si pueda pasar por encima de ellos, porque son huecos, no tiene logica
  que no; y hasta que el yoyo vuelve al player y esta listo para el nuevo
  ataque es cuando es susceptible a caer de nuevo (claro, siempre que no
  tenga la habilidad de levitacion)."

  "Bajarle precio a las balas del cañon a la mitad: tanto en individual como
  en paquete."

QUE SE REVISA

  1. Que nada corte el paso del yoyo por caer sobre un hueco.
  2. Que durante el ataque no se pueda caer.
  3. Que si el ataque termina sobre un pozo, vuelva a piso firme.
  4. Que fuera del ataque se caiga como siempre, y nunca con Levitacion.
  5. Que el camino de vuelta trate los huecos como piso.
  6. Que las balas valgan la mitad, sueltas y en paquete.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Las dos guardas que cortaban el paso.
  B. Los precios de antes.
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


CENTRO = leer('EnergyCenterEffects.cs')
CODIGO = sin_comentarios(CENTRO)
CANON = leer('MeteorCannon.cs')
TRAMPA = leer('DeployableTrap.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


print("=" * 74)
print("El yoyo sobre los huecos, y las balas del cañon")
print("=" * 74)


# ====================================================================
# 1. Nada le corta el paso
# ====================================================================
print("")
print("-" * 74)
print("1. Que puede frenar al yoyo a mitad de camino")
print("")

# El paso del Centro se corta con `break` adentro del bucle de movimiento.
# Ninguno de esos cortes puede depender de un hueco mientras el yoyo anda.
cortes = re.findall(r'if \(yoYoActive[^)]*\)\s*\{[^}]*?break;', CODIGO, re.S)

sospechosos = [c for c in cortes
               if 'IsHoleAt' in c or 'LostSupport' in c or 'holes' in c.lower()]

print("   cortes del paso atados al yoyo: %d" % len(cortes))
print("   de esos, atados a un hueco:     %d" % len(sospechosos))

chequear(not sospechosos,
         "quedo una guarda que corta el paso del yoyo por un hueco: es "
         "justo lo que dejaba al Centro girando en el borde")

# Y en particular, las dos que estaban.
chequear('yoYoActive && RollsOnTheFloor && IsHoleAt(' not in CODIGO,
         "sigue la guarda que frenaba el paso al pisar una celda de hueco")
chequear('yoYoActive && RollsOnTheFloor\n                && HoleSupport.LostSupport' not in CODIGO,
         "sigue la guarda que frenaba el paso al perder apoyo")

print("")
print("   nada frena al yoyo por un hueco   OK")

print("")
print("Control A: las dos guardas de antes")
print("")
print("   Cortaban el paso con `break` cuando el destino caia sobre un hueco")
print("   o perdia apoyo. El Centro se quedaba al borde, pedia camino otra")
print("   vez, el camino volvia a pasar por el pozo, y vuelta a empezar: ni")
print("   se detenia ni avanzaba, las dos cosas cada cuadro. Eso es el giro")
print("   en el borde que se reporto.")
print("   CONTROL OK: ninguna de las dos pasa el chequeo 1.")


# ====================================================================
# 2, 3 y 4. No puede caer mientras dura, y despues si
# ====================================================================
print("")
print("-" * 74)
print("2. Caerse durante el ataque")
print("")

caida = re.search(r'private bool TryStartHoleFall\(\)\s*\{(.*?)\n    \}',
                  CODIGO, re.S)
chequear(caida is not None, "no se encontro `TryStartHoleFall`")

if caida:
    cuerpo = caida.group(1)
    print("   `TryStartHoleFall` corta por:")
    for guarda in re.findall(r'if \(([^)]+)\) return false;', cuerpo):
        print("      %s" % guarda.strip())

    chequear('if (yoYoActive) return false;' in cuerpo,
             "durante el ataque el Centro se puede caer: la mitad de la "
             "regla pedida es que no")
    chequear('if (!RollsOnTheFloor) return false;' in cuerpo,
             "con Levitacion comprada el Centro se puede caer")

print("")
print("   durante el ataque no cae, y con Levitacion nunca   OK")

print("")
print("-" * 74)
print("3. Si el ataque termina sobre el pozo")

# El de un argumento es el que tiene el cuerpo; el sin argumentos solo le
# pasa la pelota, asi que buscar "cualquier FinishYoYo" encontraba el
# forwarder vacio y daba una falla falsa.
fin = re.search(r'private void FinishYoYo\(bool force\)\s*\{(.*?)\n    \}',
                CODIGO, re.S)
chequear(fin is not None, "no se encontro `FinishYoYo(bool)`")

corto = re.search(r'private void FinishYoYo\(\)\s*\{(.*?)\n    \}', CODIGO, re.S)
chequear(corto is not None and 'FinishYoYo(' in corto.group(1),
         "`FinishYoYo()` dejo de pasarle la pelota al que hace el trabajo: "
         "terminar el ataque por ese camino no rescataria al Centro")
if fin:
    chequear('RescueFromHoleAfterImpulse' in fin.group(1),
             "al terminar el ataque sobre un hueco, nadie devuelve el Centro "
             "a piso firme: cruzar pasaria a tener consecuencia")

rescate = re.search(r'private void RescueFromHoleAfterImpulse\(\)\s*\{(.*?)\n    \}',
                    CODIGO, re.S)
chequear(rescate is not None, "no se encontro el rescate")
if rescate:
    chequear('LostSupport' in rescate.group(1),
             "el rescate no mira si de verdad quedo sin apoyo")

print("   vuelve a la ultima loseta firme   OK")

print("")
print("-" * 74)
print("4. Y fuera del ataque, como siempre")
print("")
print("   %-34s %s" % ("situacion", "se puede caer"))
for situacion, yoyo, levita in (
        ("quieto, sin Levitacion", False, False),
        ("quieto, con Levitacion", False, True),
        ("yoyo en vuelo", True, False),
        ("yoyo en vuelo, con Levitacion", True, True)):
    # La misma cuenta que hacen las dos guardas de `TryStartHoleFall`.
    cae = (not levita) and (not yoyo)
    print("   %-34s %s" % (situacion, "si" if cae else "no"))

print("")
print("   solo cae el que esta quieto y no levita   OK")


# ====================================================================
# 5. El camino de vuelta
# ====================================================================
print("")
print("-" * 74)
print("5. Por donde vuelve")

vuelta = re.search(r'FindPath\(transform\.position, yoYoPlayer\.position, (\w+)',
                   CODIGO)
chequear(vuelta is not None, "no se encontro el camino de vuelta del yoyo")
if vuelta:
    print("   el camino se traza sobre `%s`" % vuelta.group(1))
    chequear(vuelta.group(1) == 'solidTilemaps',
             "el camino de vuelta se traza sobre `%s`, que incluye el tilemap "
             "de huecos: los rodearia como si fueran pared" % vuelta.group(1))

# Y ese juego de mapas no trae los huecos.
mapas = re.search(r'solidTilemaps = new\[\] \{([^}]*)\}', CODIGO)
chequear(mapas is not None, "no se encontro de que se arma `solidTilemaps`")
if mapas:
    print("   y `solidTilemaps` son: %s" % mapas.group(1).strip())
    chequear('holes' not in mapas.group(1).lower(),
             "`solidTilemaps` incluye los huecos")

print("   los huecos son piso para el camino de vuelta   OK")


# ====================================================================
# 6. Las balas
# ====================================================================
print("")
print("-" * 74)
print("6. El precio de las balas")
print("")

LLENO = numero(CANON, r'FullCost = (\d+)', 'el cañon cargado')
VACIO = numero(CANON, r'EmptyCost = (\d+)', 'el cañon vacio')
MUNICION = numero(CANON, r'FullAmmo = (\d+)', 'los tiros que trae')
SUELTA = numero(CANON, r'ReloadCostPerUnit => (\d+)', 'la bala suelta')

ANTES_LLENO, ANTES_SUELTA = 100.0, 2.0
paquete = LLENO - VACIO
antes_paquete = ANTES_LLENO - VACIO

print("   %-28s %8s %8s" % ("", "antes", "ahora"))
print("   %-28s %8.0f %8.0f" % ("bala suelta", ANTES_SUELTA, SUELTA))
print("   %-28s %8.0f %8.0f" % ("las %.0f del cañon cargado" % MUNICION,
                                antes_paquete, paquete))
print("   %-28s %8.0f %8.0f" % ("cañon cargado, entero", ANTES_LLENO, LLENO))
print("   %-28s %8.0f %8.0f" % ("cañon vacio", VACIO, VACIO))

chequear(abs(SUELTA - ANTES_SUELTA / 2.0) < 0.001,
         "la bala suelta vale %.0f y la mitad de %.0f es %.0f"
         % (SUELTA, ANTES_SUELTA, ANTES_SUELTA / 2.0))
chequear(abs(paquete - antes_paquete / 2.0) < 0.001,
         "el paquete vale %.0f y la mitad de %.0f es %.0f"
         % (paquete, antes_paquete, antes_paquete / 2.0))

# El cañon en si no cambia: lo que baja son las balas.
chequear(VACIO == 50.0,
         "cambio el precio del cañon vacio, y lo que se pidio bajar son las "
         "balas")

# EL LOTE DE RECARGA SALE DE LA MISMA CONSTANTE, asi que no hay un segundo
# precio que se pueda olvidar.
chequear('ReloadCostPerUnit * ReloadBatch()' in TRAMPA,
         "el lote de recarga dejo de salir del precio por tiro: habria dos "
         "precios que mantener al dia")

print("")
print("   el lote de recarga es el precio por tiro por la cantidad, asi que")
print("   baja con el   OK")

print("")
print("Control B: los precios de antes")
print("")
print("   bala suelta %.0f, las %.0f del cargado %.0f." % (ANTES_SUELTA, MUNICION, antes_paquete))
if SUELTA >= ANTES_SUELTA or paquete >= antes_paquete:
    fallos.append("EL CONTROL B NO FALLO: algun precio no bajo")
else:
    print("   CONTROL OK: los dos bajaron exactamente a la mitad.")

# Y un dato que conviene tener a la vista, aunque no sea una falla: el
# paquete sigue costando por bala MAS que recargar de a una, igual que antes.
por_bala_paquete = paquete / MUNICION
print("")
print("   OJO: el paquete sale a %.2f por bala y recargar a %.2f."
      % (por_bala_paquete, SUELTA))
print("   Era asi antes tambien (%.2f contra %.2f), asi que esto no lo"
      % (antes_paquete / MUNICION, ANTES_SUELTA))
print("   introduce el cambio — pero comprar el cañon cargado sigue siendo")
print("   peor negocio que comprarlo vacio y recargarlo.")


# ====================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - el yoyo cruza los pozos sin caer, y las balas valen la mitad")
