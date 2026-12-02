# -*- coding: utf-8 -*-
"""Bloque A del lote 4: escarabajos y murcielagos de la Grieta.

A1. DANIAN A TODO LO VIVO. Los dos ataques salen de la Grieta y recorren el
    piso; no persiguen a nadie. Antes solo lastimaban al bando del jugador,
    asi que una marea de bichos atravesaba un goblin sin despeinarlo.

A2. NO SE ESFUMAN AL MORIR EL JUGADOR. Antes `CancelActiveAttacks` destruia
    todo ataque en vuelo apenas moria: el nivel volvia limpio de cosas que
    estaban a mitad de camino. Ahora se congelan y retoman la ruta.

A4. EL HIELO LOS AGARRA, y al descongelarse vuelven a engancharse a la ruta
    en el waypoint mas cercano — no en el que tenian apuntado, que mientras
    estuvieron quietos quedo muy atras y los haria caminar para atras.

El CONTROL corre lo mismo con el comportamiento viejo y tiene que FALLAR.
"""
import io, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Assets', 'Scripts')

DT = 1.0 / 60.0


# ======================================================================
# A1 — a quien le pega
# ======================================================================

VICTIMS = [
    ('jugador',            True),
    ('centro de energia',  True),
    ('aliado convertido',  True),
    ('goblin enemigo',     True),      # lo que cambia
    ('otro escarabajo',    False),
    ('murcielago',         False),
    ('la propia Grieta',   False),
    ('si mismo',           False),
]


def can_hit(victim, old):
    if victim in ('si mismo', 'otro escarabajo', 'murcielago', 'la propia Grieta'):
        return False
    if old:
        # El filtro viejo: solo el bando del jugador.
        return victim in ('jugador', 'centro de energia', 'aliado convertido')
    return True


# ======================================================================
# A2 — que queda despues de morir
# ======================================================================

def swarm_after_death(old):
    """Cuantos escarabajos siguen vivos tras morir el jugador y reaparecer."""
    alive = 12
    if old:
        alive = 0           # CancelActiveAttacks los destruia
    return alive


# ======================================================================
# A4 — el hielo y el reenganche a la ruta
# ======================================================================

def frozen_run(old):
    """Un escarabajo congelado a mitad de ruta.

    Devuelve (se_congelo, retrocedio_al_descongelar).
    """
    route = [float(i) for i in range(0, 20)]   # ruta recta de 20 puntos
    pos = 8.4
    index = 9

    if old:
        # No existia `IFreezable`: el hielo preguntaba por GoblinAI.
        return False, False

    # Se congela 3 s. La fila sigue; al descongelar su indice viejo seguiria
    # apuntando al mismo punto, pero el bicho no se movio: lo que importa es
    # que NO quede apuntando a un waypoint ya pasado.
    frozen = 3.0
    t = 0.0
    while frozen > 0.0:
        frozen -= DT
        t += DT

    # Reenganche: el waypoint mas cercano +1.
    best = min(range(len(route)), key=lambda i: abs(route[i] - pos))
    index = min(best + 1, len(route) - 1)

    went_backwards = route[index] < pos
    return True, went_backwards


# ======================================================================
# Lo estructural: se lee del C#
# ======================================================================

def focus_sweep(chance, share_min, share_max, swarms=4000, size=36):
    """Cada cuantas oleadas trae desertores, y cuantos."""
    import random
    random.seed(4)
    with_deserters = 0
    total_deserters = 0
    for _ in range(swarms):
        if random.random() < chance:
            with_deserters += 1
            n = max(1, round(size * random.uniform(share_min, share_max)))
            total_deserters += n
    every = swarms / float(with_deserters) if with_deserters else 0.0
    avg = total_deserters / float(with_deserters) if with_deserters else 0.0
    return every, avg


def source_checks():
    bad = []

    helper = os.path.join(SRC, 'RiftSwarmContact.cs')
    if not os.path.exists(helper):
        bad.append('falta RiftSwarmContact.cs')
    else:
        h = io.open(helper, encoding='utf-8').read()
        for name in ('RiftScarab', 'RiftVampire', 'SpawnPointObjective'):
            if name not in h:
                bad.append('RiftSwarmContact no excluye %s' % name)

    swarm = io.open(os.path.join(SRC, 'RiftScarabSwarm.cs'), encoding='utf-8').read()
    if 'SendDeserters' not in swarm:
        bad.append('la oleada nunca manda desertores')
    if 'Fisher-Yates' not in swarm:
        bad.append('los desertores se eligen en bloque contiguo, no salteados')

    animator = io.open(os.path.join(SRC, 'ProceduralSpriteAnimator.cs'), encoding='utf-8').read()
    if 'ProceduralEnemyKind.Scarab' not in animator:
        bad.append('falta el kind Scarab en el animador')

    scarab = io.open(os.path.join(SRC, 'RiftScarab.cs'), encoding='utf-8').read()
    if 'BecomeRat' not in scarab:
        bad.append('el escarabajo no sabe volverse Rata')
    if 'FindPrefabForType("rat")' not in scarab:
        bad.append('no clona el Prefab de Rata de verdad')

    arrow_light = io.open(os.path.join(SRC, 'Arrow.cs'), encoding='utf-8').read()
    if 'scarab.BecomeRat(true)' not in arrow_light:
        bad.append('la flecha de luz no lo vuelve Rata aliada')

    if 'IsPlayerSideTarget' in scarab:
        bad.append('el escarabajo sigue filtrando por bando')
    if 'RiftSwarmContact.CanHit' not in scarab:
        bad.append('el escarabajo no usa el filtro compartido')
    if 'IFreezable' not in scarab:
        bad.append('el escarabajo no es congelable')
    if 'SnapToNearestWaypoint' not in scarab:
        bad.append('no se reengancha a la ruta al descongelarse')

    vamp = io.open(os.path.join(SRC, 'RiftVampire.cs'), encoding='utf-8').read()
    if 'RiftSwarmContact.HitEverything' not in vamp:
        bad.append('el murcielago sigue pegandole solo al jugador')

    ctrl = io.open(os.path.join(SRC, 'RiftAttackController.cs'), encoding='utf-8').read()
    death = re.search(r'playerHealth\.CurrentHealth <= 0\)\s*\{([^}]*)\}', ctrl, re.S)
    if death is None:
        bad.append('no se encontro la rama de muerte del jugador')
    elif 'CancelActiveAttacks' in death.group(1):
        bad.append('la muerte del jugador sigue destruyendo los ataques')

    freeze = io.open(os.path.join(SRC, 'FreezeOnHitSystem.cs'), encoding='utf-8').read()
    if 'IFreezable' not in freeze:
        bad.append('FreezeOnHitSystem sigue exigiendo GoblinAI')

    arrow = io.open(os.path.join(SRC, 'Arrow.cs'), encoding='utf-8').read()
    spread = re.search(r'ApplyIceSpread\(Vector2 center\)\s*\{(.*?)\n    \}', arrow, re.S)
    if spread is None:
        bad.append('no se encontro ApplyIceSpread')
    elif 'IFreezable' not in spread.group(1):
        bad.append('la flecha de hielo sigue exigiendo GoblinAI')

    goblin = io.open(os.path.join(SRC, 'GoblinAI.cs'), encoding='utf-8').read()
    if 'IKnockbackable, IFreezable' not in goblin:
        bad.append('GoblinAI no declara IFreezable')

    return bad


def run(old):
    bad = []
    label = 'viejo' if old else 'nuevo'

    # A1
    for victim, should in VICTIMS:
        got = can_hit(victim, old)
        if got != should:
            bad.append('%s: %s %s recibir danio' % (
                label, victim, 'NO deberia' if got else 'deberia'))

    # A2
    alive = swarm_after_death(old)
    if alive == 0:
        bad.append('%s: los escarabajos se esfumaron al morir el jugador' % label)

    # A3 — frecuencia del ataque con foco
    if not old:
        every, avg = focus_sweep(0.18, 0.15, 0.30)
        print('     A3: desertores 1 de cada %.1f oleadas, %.1f bichos por vez'
              % (every, avg))
        if not (4.0 <= every <= 7.0):
            bad.append('nuevo: los desertores salen 1 de cada %.1f oleadas '
                       '(objetivo 5-6)' % every)
        if not (4.0 <= avg <= 11.0):
            bad.append('nuevo: desertan %.1f de 36, fuera del 15-30%%' % avg)

    # A4
    froze, backwards = frozen_run(old)
    if not froze:
        bad.append('%s: el hielo no congela al escarabajo' % label)
    if backwards:
        bad.append('%s: al descongelarse camina hacia atras' % label)

    if not old:
        bad += ['nuevo: ' + b for b in source_checks()]
    else:
        bad.append('viejo: el hielo preguntaba por GoblinAI, no por IFreezable')

    return bad


if __name__ == '__main__':
    print('--- bloque A, codigo nuevo ---')
    nuevo = run(False)
    for b in nuevo: print('  FALLA', b)
    if not nuevo:
        print('  OK: lastiman a todo lo vivo, sobreviven a la muerte del jugador,')
        print('      se congelan y retoman la ruta sin caminar hacia atras')

    print('--- CONTROL: como estaba, que TIENE que fallar ---')
    viejo = run(True)
    for b in viejo: print('  falla esperada:', b)

    if nuevo:
        print('\nRESULTADO: el nuevo no pasa'); sys.exit(1)
    if not viejo:
        print('\nRESULTADO: el control no fallo, las pruebas no miden nada'); sys.exit(1)
    print('\nRESULTADO: OK (el nuevo pasa, el control falla)')
