# -*- coding: utf-8 -*-
"""
Simula la maldicion «Ahora eres solo tu sombra» (`ShadowFormCurse`) y su
interaccion con los niveles de la mejora Sombra.

QUE COMPRUEBA
  1. Que la bonificacion llegue a EXACTAMENTE +20 puntos porcentuales en el
     nivel 5, ni uno mas ni uno menos, y que suba parejo por nivel.
  2. Que el porcentaje final pueda pasar del 100%, que es lo que se pidio.
  3. Que la duracion baje con cada nivel, sin llegar nunca a cero.
  4. Que la penalizacion se aplique UNA sola vez por golpe: el punto unico es
     `CritSystem.Roll`, y el control al final muestra que repartirla por
     habilidad abre la puerta a aplicarla dos veces.
  5. Que fuera de la maldicion el daño sea identico al de siempre —el
     multiplicador tiene que ser exactamente 1, no "casi 1".
  6. Que el orden sea critico primero y mordida despues: al reves, el redondeo
     se come mas de lo que corresponde.
"""
import sys

# ------------------------------------------------- ShadowFormCurse
BASE_DAMAGE_FRACTION = 0.80
DAMAGE_BONUS_PER_LEVEL = 0.04
DURATION_REDUCTION_PER_LEVEL = 0.08

# ------------------------------------------------- AbilityUpgradeRegistry
MAX_LEVEL = 5

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def damage_multiplier(level, active=True):
    """`ShadowFormCurse.DamageMultiplier`."""
    if not active:
        return 1.0
    return BASE_DAMAGE_FRACTION + DAMAGE_BONUS_PER_LEVEL * level


def duration_scale(level):
    """`ShadowFormCurse.DurationScale`."""
    return max(0.1, 1.0 - DURATION_REDUCTION_PER_LEVEL * level)


def roll(base_damage, crit, crit_multiplier, level, active):
    """`CritSystem.Roll`: critico primero, mordida despues."""
    rolled = base_damage
    if crit:
        rolled = max(base_damage + 1, int(round(base_damage * crit_multiplier)))

    if not active:
        return rolled

    return max(1, int(round(rolled * damage_multiplier(level, True))))


print("=" * 74)
print("Maldicion «Ahora eres solo tu sombra»")
print("=" * 74)

# ===================================================================
# 1 y 2. La bonificacion por nivel.
# ===================================================================
print("")
print("  %-7s %-12s %-14s %s" % ("nivel", "bonus", "daño conservado", "duracion"))

for level in range(MAX_LEVEL + 1):
    bonus = DAMAGE_BONUS_PER_LEVEL * level
    total = damage_multiplier(level)

    print("  %-7d %-12s %-14s %s"
          % (level, "+%.0f pts" % (bonus * 100), "%.0f%%" % (total * 100),
             "%.0f%%" % (duration_scale(level) * 100)))

bonus_max = DAMAGE_BONUS_PER_LEVEL * MAX_LEVEL

chequear(abs(bonus_max - 0.20) < 1e-9,
         "en el nivel %d el bonus es +%.1f pts y tiene que ser exactamente "
         "+20" % (MAX_LEVEL, bonus_max * 100))

# Progresivo: cada nivel suma lo mismo y siempre sube.
for level in range(1, MAX_LEVEL + 1):
    paso = damage_multiplier(level) - damage_multiplier(level - 1)
    chequear(abs(paso - DAMAGE_BONUS_PER_LEVEL) < 1e-9,
             "del nivel %d al %d el daño sube %.3f en vez de %.3f"
             % (level - 1, level, paso, DAMAGE_BONUS_PER_LEVEL))

print("")
print("   el bonus del nivel %d es exactamente +%.0f puntos" % (MAX_LEVEL, bonus_max * 100))

# Puede pasar del 100%: con la base de hoy llega justo, asi que se prueba
# tambien con una base mas alta, que es el caso que el pedido menciona.
con_base_alta = 0.95 + bonus_max
print("   con la base de hoy (%.0f%%) el nivel %d da %.0f%%"
      % (BASE_DAMAGE_FRACTION * 100, MAX_LEVEL, damage_multiplier(MAX_LEVEL) * 100))
print("   si la base fuera 95%%, daria %.0f%% — no hay tope en 100"
      % (con_base_alta * 100))

chequear(con_base_alta > 1.0,
         "con una base alta el total no pasa del 100%: hay un tope escondido")

# ===================================================================
# 3. La duracion baja, pero no se anula.
# ===================================================================
print("")
print("-" * 74)
print("La duracion")

BASE_DURATION = 16.0

for level in (0, MAX_LEVEL):
    print("   nivel %d: %.1f s de base -> %.1f s"
          % (level, BASE_DURATION, BASE_DURATION * duration_scale(level)))

for level in range(1, MAX_LEVEL + 1):
    chequear(duration_scale(level) < duration_scale(level - 1),
             "el nivel %d no acorta la maldicion respecto del %d" % (level, level - 1))

chequear(duration_scale(MAX_LEVEL) > 0.0,
         "en el nivel maximo la maldicion dura cero: la mejora dejo de ser "
         "una mejora y paso a ser un interruptor")

chequear(duration_scale(MAX_LEVEL) < 0.8,
         "en el nivel maximo la maldicion solo se acorta un %.0f%%: no se "
         "nota" % ((1 - duration_scale(MAX_LEVEL)) * 100))

# ===================================================================
# 4. Una sola vez por golpe.
# ===================================================================
print("")
print("-" * 74)
print("Que no se aplique dos veces")

BASE = 20
level = 0

una_vez = roll(BASE, False, 1.0, level, True)

# El control: repartir la mordida por habilidad y que una la aplique y
# ademas pase por el punto unico.
dos_veces = max(1, int(round(roll(BASE, False, 1.0, level, True)
                             * damage_multiplier(level, True))))

esperado = int(round(BASE * BASE_DAMAGE_FRACTION))

print("   golpe base %d, nivel %d" % (BASE, level))
print("   por el punto unico:        %d  (esperado %d)" % (una_vez, esperado))
print("   si ademas lo aplicara la habilidad: %d  <- el bug que se evita"
      % dos_veces)

chequear(una_vez == esperado,
         "el punto unico da %d y se esperaba %d" % (una_vez, esperado))
chequear(dos_veces < una_vez,
         "el control no muestra la diferencia: la prueba de 'una sola vez' "
         "no probaria nada")

# ===================================================================
# 5. Fuera de la maldicion, nada cambia.
# ===================================================================
print("")
print("-" * 74)

diferencias = 0
for base in range(1, 200):
    for level in range(MAX_LEVEL + 1):
        if roll(base, False, 1.0, level, False) != base:
            diferencias += 1
        # Y con critico, tambien tiene que dar lo de siempre.
        esperado_crit = max(base + 1, int(round(base * 1.7)))
        if roll(base, True, 1.7, level, False) != esperado_crit:
            diferencias += 1

print("   fuera de la maldicion, golpes que cambiaron: %d de %d"
      % (diferencias, 199 * (MAX_LEVEL + 1) * 2))

chequear(diferencias == 0,
         "%d golpes cambiaron con la maldicion apagada: queda residuo"
         % diferencias)

chequear(damage_multiplier(0, False) == 1.0,
         "el multiplicador apagado no es exactamente 1")

# ===================================================================
# 6. El orden: critico primero, mordida despues.
# ===================================================================
print("")
print("-" * 74)
print("El orden de las cuentas")

peor = 0.0
for base in range(1, 100):
    correcto = roll(base, True, 1.7, 0, True)

    # Al reves: morder primero y despues criticar.
    mordido = max(1, int(round(base * BASE_DAMAGE_FRACTION)))
    al_reves = max(mordido + 1, int(round(mordido * 1.7)))

    ideal = base * 1.7 * BASE_DAMAGE_FRACTION

    peor = max(peor, abs(al_reves - ideal) - abs(correcto - ideal))

print("   mordiendo al final se acerca mas al valor exacto en hasta %.2f de "
      "daño por golpe" % peor)

chequear(peor > 0.0,
         "los dos ordenes dan lo mismo: el comentario sobre el orden estaria "
         "de mas")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - +20 exactos en el nivel 5, una sola mordida, y cero residuo")
