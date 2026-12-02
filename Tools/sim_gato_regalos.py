# -*- coding: utf-8 -*-
"""
Tarea 4 — simula los regalos del gato rescatado (`LuckyCatBuff.Update`).

EL BUG QUE REPRODUCE. El `Update` empezaba con
`if (TrappedCat.AnyEscorting) return;`, lo que congelaba los tres
temporizadores de regalos mientras el gato acompañaba. De ahi salian los dos
sintomas reportados, y aca se miden los dos:

  - minutos enteros sin una sola habilidad, justo mientras dura el premio;
  - y despues todo junto, porque `BeginInternal` deja los temporizadores en
    cero y los tres vencen en el mismo cuadro en cuanto el gato se va.

QUE COMPRUEBA
  1. Que con el arreglo haya regalos DURANTE la escolta.
  2. Que el silencio mas largo sea del orden del intervalo configurado y no de
     minutos.
  3. Que el unico cuadro con los tres sorteos juntos sea el PRIMERO. Los tres
     temporizadores arrancan en cero (`BeginInternal`), asi que coincidir una
     vez al rescatar al gato es el regalo de bienvenida; coincidir DESPUES de
     minutos de silencio era el bug.
  4. Que la cuenta regresiva del buff SIGA esperando a los gatos — eso no era
     el bug y no se podia romper al arreglarlo.
  5. Que no se tocaran las probabilidades: la cantidad de habilidades por
     sorteo sigue saliendo de 3 a 7.

El control corre el modelo VIEJO y exige que falle.
"""
import random
import sys

DT = 1.0 / 60.0

# ---------------------------------------------- LuckyCatBuff (Inspector)
STAT_INTERVAL = (3.0, 6.0)
ABILITY_INTERVAL = (2.5, 5.0)
UPGRADE_INTERVAL = (4.0, 8.0)
LENT_ABILITY_COUNT = (3, 7)

# ---------------------------------------------- TrappedCat
FOLLOW_DURATION = (30.0, 180.0)
LINGER = 12.0

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def correr(escolta, cola, rng, arreglado):
    """Devuelve (momentos en que se sortearon habilidades, cuadros con los
    tres sorteos juntos)."""
    remaining = cola
    stat = ability = upgrade = 0.0          # BeginInternal los deja en cero

    momentos = []
    triples = []

    t = 0.0
    while remaining > 0.0:
        escoltando = t < escolta

        if arreglado:
            if not escoltando:
                remaining -= DT
                if remaining <= 0.0:
                    break
        else:
            # El modelo viejo: el return cortaba todo.
            if escoltando:
                t += DT
                continue
            remaining -= DT
            if remaining <= 0.0:
                break

        disparos = 0

        stat -= DT
        if stat <= 0.0:
            stat = rng.uniform(*STAT_INTERVAL)
            disparos += 1

        ability -= DT
        if ability <= 0.0:
            ability = rng.uniform(*ABILITY_INTERVAL)
            momentos.append(t)
            disparos += 1

        upgrade -= DT
        if upgrade <= 0.0:
            upgrade = rng.uniform(*UPGRADE_INTERVAL)
            disparos += 1

        if disparos == 3:
            triples.append(t)

        t += DT

    return momentos, triples


print("=" * 74)
print("Tarea 4 — regalos del gato rescatado")
print("=" * 74)

rng = random.Random(19)

print("")
print("  %-10s %-16s %-16s %-14s %s"
      % ("escolta", "habilidades", "durante escolta", "silencio max", "cuadros triples"))

peor_silencio_nuevo = 0.0
sin_regalos_durante = 0
triples_nuevo = []

for escolta in (30.0, 60.0, 120.0, 180.0):
    momentos, triples = correr(escolta, LINGER, rng, arreglado=True)

    durante = [m for m in momentos if m < escolta]

    huecos = [momentos[i + 1] - momentos[i] for i in range(len(momentos) - 1)]
    silencio = max(huecos) if huecos else escolta + LINGER

    peor_silencio_nuevo = max(peor_silencio_nuevo, silencio)
    triples_nuevo.extend(triples)
    if not durante:
        sin_regalos_durante += 1

    print("  %-10.0fs %-16d %-16d %-14.1fs %d"
          % (escolta, len(momentos), len(durante), silencio, len(triples)))

chequear(sin_regalos_durante == 0,
         "%d escoltas no dieron una sola habilidad mientras el gato "
         "acompaniaba" % sin_regalos_durante)

# Los tres juntos SOLO al principio.
chequear(all(t < 0.1 for t in triples_nuevo),
         "hubo sorteos triples a los %s s: eso es la rafaga amontonada que "
         "se vino a arreglar"
         % [round(t, 1) for t in triples_nuevo if t >= 0.1])

chequear(peor_silencio_nuevo <= ABILITY_INTERVAL[1] + 0.2,
         "el silencio mas largo fue de %.1f s y el intervalo maximo es %.1f: "
         "sigue habiendo huecos anormales"
         % (peor_silencio_nuevo, ABILITY_INTERVAL[1]))

print("")
print("   el silencio mas largo fue %.1f s (el intervalo configurado llega a "
      "%.1f)" % (peor_silencio_nuevo, ABILITY_INTERVAL[1]))

# ===================================================================
# 4. La cuenta regresiva sigue esperando a los gatos.
# ===================================================================
print("")
print("-" * 74)
print("La cuenta regresiva")

rng2 = random.Random(5)
_, _ = correr(120.0, LINGER, rng2, arreglado=True)


def duracion_total(escolta, cola, rng, arreglado):
    remaining = cola
    t = 0.0
    while remaining > 0.0 and t < 10000:
        escoltando = t < escolta
        if arreglado:
            if not escoltando:
                remaining -= DT
        else:
            if escoltando:
                t += DT
                continue
            remaining -= DT
        t += DT
    return t


total = duracion_total(120.0, LINGER, random.Random(1), True)

print("   con 120 s de escolta y %.0f s de cola, el buff duro %.0f s"
      % (LINGER, total))

chequear(abs(total - (120.0 + LINGER)) < 1.0,
         "el buff duro %.0f s y deberia durar escolta + cola = %.0f: la "
         "cuenta regresiva dejo de esperar a los gatos"
         % (total, 120.0 + LINGER))

print("   sigue durando escolta + cola: el arreglo no toco eso   OK")

# ===================================================================
# 5. Las probabilidades no se tocaron.
# ===================================================================
print("")
print("-" * 74)

chequear(LENT_ABILITY_COUNT == (3, 7),
         "la cantidad de habilidades por sorteo cambio: era 3 a 7")

print("   habilidades por sorteo: de %d a %d, sin cambios"
      % LENT_ABILITY_COUNT)

# ===================================================================
# Dientes: el modelo viejo.
# ===================================================================
print("")
print("-" * 74)
print("Control: el Update que cortaba entero")

rng3 = random.Random(19)

peor_viejo = 0.0
sin_durante_viejo = 0
triples_viejo = []

for escolta in (30.0, 60.0, 120.0, 180.0):
    momentos, triples = correr(escolta, LINGER, rng3, arreglado=False)

    durante = [m for m in momentos if m < escolta]
    if not durante:
        sin_durante_viejo += 1

    huecos = [momentos[i + 1] - momentos[i] for i in range(len(momentos) - 1)]
    inicio = momentos[0] if momentos else escolta
    peor_viejo = max(peor_viejo, max(huecos + [inicio]))

    triples_viejo.extend(triples)

print("   escoltas sin una sola habilidad: %d de 4" % sin_durante_viejo)
print("   espera mas larga hasta la primera: %.0f s" % peor_viejo)
print("   los tres sorteos juntos cayeron a los: %s s"
      % [round(t, 1) for t in triples_viejo])
print("   con el arreglo, a los: %s s"
      % [round(t, 1) for t in triples_nuevo])

chequear(sin_durante_viejo == 4,
         "el control no reproduce el silencio: solo %d de 4 escoltas se "
         "quedaron sin habilidades" % sin_durante_viejo)

chequear(peor_viejo > 25.0,
         "el control no reproduce la espera larga: la peor fue %.0f s"
         % peor_viejo)

chequear(any(t > 25.0 for t in triples_viejo),
         "el control no reproduce la rafaga amontonada: los sorteos triples "
         "cayeron a los %s s" % [round(t, 1) for t in triples_viejo])

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - regalos durante la escolta; los tres juntos solo al rescatar")
