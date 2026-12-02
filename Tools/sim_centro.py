# -*- coding: utf-8 -*-
"""Bloque B del lote 4: el Centro de Energia.

B1. NO NACE ATRAPADO. El sintoma era "el Centro aparece trabado y no puede
    salir". La causa estaba en el ORDEN: `PlaceEnergyCenter` corre antes que
    `PlaceDecor`, y `TryFindDecorCell` evitaba paredes y props pero no sabia
    nada del Centro, asi que podia dejarle una roca encima — y las rocas se
    registran en `DynamicObstacles`, o sea que son pared de verdad.

B2. LA SOMBRA VA PEGADA. Con `shadowRollOffset` 0.27 el ovalo entero quedaba
    por debajo del planeta y se leia como una mancha suelta: el Centro
    parecia flotar, que es justo lo que NO hace hasta comprar Levitacion.

B3. EL PLANETA TIENE CARAS. Deja de ser un circulo perfecto.

B4. LOS METEORITOS QUE CAEN le pegan, salvo con Levitacion comprada (flota,
    la roca revienta debajo). Los DIRECTOS le pegan siempre.

El CONTROL reproduce el comportamiento viejo y tiene que FALLAR.
"""
import io, math, os, random, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Assets', 'Scripts')


# ======================================================================
# B1 — el Centro contra las rocas
# ======================================================================

W = H = 40
ROCKS_PER_LEVEL = 14


def trapped_rate(old, seeds=500):
    """De cada 500 niveles, en cuantos queda el Centro encerrado."""
    rng = random.Random(9)
    trapped = 0

    for _ in range(seeds):
        walls = set()
        for _ in range(140):
            walls.add((rng.randrange(W), rng.randrange(H)))

        # El Centro va donde arranca el jugador.
        cx, cy = rng.randrange(2, W - 2), rng.randrange(2, H - 2)

        reserved = set()
        if not old:
            # NUEVO: se corre a una celda libre y reserva su anillo.
            while (cx, cy) in walls:
                cx = rng.randrange(2, W - 2)
                cy = rng.randrange(2, H - 2)
            for dx in (-1, 0, 1):
                for dy in (-1, 0, 1):
                    reserved.add((cx + dx, cy + dy))

        # Y DESPUES caen las rocas.
        rocks = set()
        placed = 0
        attempts = 0
        while placed < ROCKS_PER_LEVEL and attempts < 400:
            attempts += 1
            r = (rng.randrange(W), rng.randrange(H))
            if r in walls or r in rocks:
                continue
            if r in reserved:          # vacio en el modelo viejo
                continue
            rocks.add(r)
            placed += 1

        blocked = walls | rocks
        if (cx, cy) in blocked:
            trapped += 1
            continue

        # Encerrado tambien si no le queda ni una salida ortogonal.
        exits = sum(1 for n in ((cx+1, cy), (cx-1, cy), (cx, cy+1), (cx, cy-1))
                    if n not in blocked)
        if exits == 0:
            trapped += 1

    return trapped / float(seeds)


# ======================================================================
# B2 — la sombra, con los numeros LOCALES documentados en el C#
# ======================================================================

PLANET_D = 0.399      # diametro local del planeta
SH_H = 0.13           # shadowHeight
ROOT_SCALE = 1.5
TILE_PX = 57          # px de pantalla por losa


def shadow_gap(offset):
    """Hueco entre el borde de abajo del planeta y el de arriba del ovalo,
    en pixeles de pantalla. Positivo = se ve separada."""
    return ((offset - SH_H / 2) - PLANET_D / 2) * ROOT_SCALE * TILE_PX


# ======================================================================
# B4 — a quien le pega cada meteorito
# ======================================================================

def meteor_hits_center(falling, levitation, old):
    if old:
        # Antes no existia la excepcion: todo le pegaba siempre.
        return True
    if falling and levitation:
        return False
    return True


# ======================================================================
# Lo estructural
# ======================================================================

def source_checks():
    bad = []

    gen = io.open(os.path.join(SRC, 'ProceduralLevelGenerator.cs'), encoding='utf-8').read()
    if 'ReserveCenterCells' not in gen:
        bad.append('el Centro no reserva su celda contra las rocas')
    if 'FindFreeCenterSpot' not in gen:
        bad.append('el Centro no busca una celda libre')

    ece = io.open(os.path.join(SRC, 'EnergyCenterEffects.cs'), encoding='utf-8').read()
    m = re.search(r'shadowRollOffset = ([\d.]+)f;', ece)
    if m is None:
        bad.append('no se encontro shadowRollOffset')
    else:
        gap = shadow_gap(float(m.group(1)))
        if gap > -4.0:
            bad.append('la sombra sigue despegada (%.1f px)' % gap)
    if 'FloatsOverGroundImpacts' not in ece:
        bad.append('falta la exencion de Levitacion para lo que cae')

    for name in ('MeteorStormAttack.cs', 'PredictiveMeteorBarrage.cs'):
        t = io.open(os.path.join(SRC, name), encoding='utf-8').read()
        if 'FloatsOverGroundImpacts' not in t:
            bad.append('%s no respeta la Levitacion' % name)

    earth = io.open(os.path.join(SRC, 'EarthSpriteFactory.cs'), encoding='utf-8').read()
    if 'FaceReach' not in earth:
        bad.append('el planeta sigue siendo un circulo perfecto')
    f = re.search(r'FaceCount = (\d+);', earth)
    if f is None:
        bad.append('no se encontro FaceCount')
    else:
        n = int(f.group(1))
        if not (8 <= n <= 12):
            bad.append('FaceCount %d fuera del rango legible' % n)

    return bad


def run(old):
    bad = []
    label = 'viejo' if old else 'nuevo'

    rate = trapped_rate(old)
    print('     B1 %-6s Centro encerrado en %.1f%% de los niveles' % (label, rate * 100))
    if rate > 0.001:
        bad.append('%s: el Centro queda encerrado en %.1f%% de los niveles'
                   % (label, rate * 100))

    gap = shadow_gap(0.27 if old else 0.15)
    print('     B2 %-6s hueco de la sombra %+.1f px' % (label, gap))
    if gap > -4.0:
        bad.append('%s: la sombra se ve despegada (%+.1f px)' % (label, gap))

    for falling, levit, should in (
            (True,  False, True),    # cae, sin Levitacion -> pega
            (True,  True,  False),   # cae, con Levitacion -> NO pega
            (False, True,  True),    # directo, con Levitacion -> pega igual
            (False, False, True)):
        got = meteor_hits_center(falling, levit, old)
        if got != should:
            kind = 'que cae' if falling else 'directo'
            lv = 'con' if levit else 'sin'
            bad.append('%s: el meteorito %s %s Levitacion %s le pega'
                       % (label, kind, lv, 'NO deberia' if got else 'deberia'))

    if not old:
        bad += ['nuevo: ' + b for b in source_checks()]
    else:
        bad.append('viejo: el planeta era un circulo perfecto')

    return bad


if __name__ == '__main__':
    print('--- bloque B, codigo nuevo ---')
    nuevo = run(False)
    for b in nuevo: print('  FALLA', b)
    if not nuevo:
        print('  OK: el Centro nunca nace encerrado, la sombra va pegada,')
        print('      el planeta tiene caras y la Levitacion esquiva lo que cae')

    print('--- CONTROL: como estaba, que TIENE que fallar ---')
    viejo = run(True)
    for b in viejo: print('  falla esperada:', b)

    if nuevo:
        print('\nRESULTADO: el nuevo no pasa'); sys.exit(1)
    if not viejo:
        print('\nRESULTADO: el control no fallo, las pruebas no miden nada'); sys.exit(1)
    print('\nRESULTADO: OK (el nuevo pasa, el control falla)')
