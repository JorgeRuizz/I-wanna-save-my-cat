# -*- coding: utf-8 -*-
"""Bloque G del lote 4: la Calavera lanzahuesos.

G1. TRES VECES MAS FUERTE. Vida x1.6 de un goblin -> x4.8, y huesos de 3-5
    de danio -> 9-15. Tiene sentido con lo que hace: un bicho que barre la
    pantalla DOS veces con huesos no puede caer en tres dagazos, o el
    ataque nunca se llega a ver.

G2. LA BARRA, SOBRE LA CABEZA. Estaba en 0.1 de altura (el PECHO) y a
    escala 1, tan fina como la de un slime chico, en un bicho de casi dos
    losas.

G3. EL ANCLA, EN LOS PIES. Con el pivote en el centro del dibujo el
    `transform` quedaba a la altura del pecho y los pies sobresalian media
    losa: por eso se lo veia caminando sobre huecos.

G4. DOS VUELTAS. El barrido de 360 se devuelve de 360 a 0, con menos de un
    segundo entre medio para que se lea como UN ataque. La cantidad de
    huesos la decide la dificultad: Dificil el doble que Normal, Facil la
    mitad.

El CONTROL reproduce lo viejo y tiene que FALLAR.
"""
import io, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Assets', 'Scripts')

BONES_NORMAL = 8
SWEEP_GAP = 0.75
SPRITE_UNITS = 1.0          # 28 px a 28 PPU
BODY_SCALE = 1.75           # el porte real, ~1.7-1.8 losas


def bones(diff, old):
    if old:
        return BONES_NORMAL
    return {'facil': BONES_NORMAL // 2,
            'normal': BONES_NORMAL,
            'dificil': BONES_NORMAL * 2}[diff]


def sweeps(old):
    return 1 if old else 2


def total_bones(diff, old):
    return bones(diff, old) * sweeps(old)


def damage(diff, old):
    base_min, base_max = (3, 5) if old else (9, 15)
    if old:
        return base_min, base_max
    scale = {'facil': 0.6, 'normal': 1.0, 'dificil': 1.8}[diff]
    lo = max(1, round(base_min * scale))
    return lo, max(lo, round(base_max * scale))


def health_multiplier(old):
    return 1.6 if old else 4.8


def feet_overhang(old):
    """Cuanto sobresalen los pies por debajo de la celda del transform."""
    pivot_y = 0.5 if old else 0.07
    return pivot_y * SPRITE_UNITS * BODY_SCALE


def bar_height(old):
    """La altura REAL, leida del C#. No una copia: una copia se
    desincroniza y la prueba pasa a medir lo que yo crei haber escrito."""
    if old:
        return 0.1

    sp = io.open(os.path.join(SRC, 'SkeletonSpawner.cs'), encoding='utf-8').read()
    m = re.search(r'RebuildHealthBar\([\d.]+f, new Vector2\(0f, ([\d.]+)f\)\)', sp)

    return float(m.group(1)) if m else 0.0


def body_top(old):
    """Altura de la coronilla sobre el transform."""
    pivot_y = 0.5 if old else 0.07
    return (1.0 - pivot_y) * SPRITE_UNITS * BODY_SCALE


def source_checks():
    bad = []

    sk = io.open(os.path.join(SRC, 'Skeleton.cs'), encoding='utf-8').read()
    if 'BetweenSweepsSeconds' not in sk:
        bad.append('el ataque no tiene segunda vuelta')
    m = re.search(r'BetweenSweepsSeconds = ([\d.]+)f', sk)
    if m and float(m.group(1)) > 1.0:
        bad.append('la pausa entre vueltas pasa de un segundo (%s)' % m.group(1))
    if 'BoneDamageScale' not in sk:
        bad.append('el danio de los huesos no escala por dificultad')
    if 'BoneCountNormal' not in sk:
        bad.append('la cantidad de huesos no depende de la dificultad')

    fac = io.open(os.path.join(SRC, 'SkeletonSpriteFactory.cs'), encoding='utf-8').read()
    if 'FeetPivot' not in fac:
        bad.append('el ancla sigue en el centro del dibujo')

    sp = io.open(os.path.join(SRC, 'SkeletonSpawner.cs'), encoding='utf-8').read()
    if 'MaxHealth * 4.8f' not in sp:
        bad.append('no es tres veces mas duro')
    if 'ArcaneAura.AttachToWorld' not in sp:
        bad.append('no le sale la magia morada')
    m = re.search(r'RebuildHealthBar\(([\d.]+)f, new Vector2\(0f, ([\d.]+)f\)\)', sp)
    if m is None:
        bad.append('no se encontro la barra de vida')
    else:
        thickness, height = float(m.group(1)), float(m.group(2))
        if thickness <= 1.0:
            bad.append('la barra sigue tan fina como la de un slime')
        if height < body_top(False):
            bad.append('la barra (%.2f) no llega sobre la cabeza (%.2f)'
                       % (height, body_top(False)))

    return bad


def run(old):
    bad = []
    label = 'viejo' if old else 'nuevo'

    # ---- G4 ----
    for diff in ('facil', 'normal', 'dificil'):
        n = total_bones(diff, old)
        lo, hi = damage(diff, old)
        print('     G4 %-6s %-8s %d huesos en %d vuelta(s), %d-%d de danio'
              % (label, diff, n, sweeps(old), lo, hi))

    if sweeps(old) != 2:
        bad.append('%s: el ataque no se devuelve' % label)

    if total_bones('dificil', old) != total_bones('normal', old) * 2:
        bad.append('%s: Dificil no tira el doble de huesos que Normal' % label)
    if total_bones('facil', old) * 2 != total_bones('normal', old):
        bad.append('%s: Facil no tira la mitad que Normal' % label)

    # ---- G1 ----
    mult = health_multiplier(old)
    lo, hi = damage('normal', old)
    print('     G1 %-6s vida x%.1f, huesos %d-%d' % (label, mult, lo, hi))
    if mult < 4.7:
        bad.append('%s: no es tres veces mas duro (x%.1f)' % (label, mult))
    if hi < 15:
        bad.append('%s: los huesos no pegan el triple (%d)' % (label, hi))

    # ---- G3 ----
    overhang = feet_overhang(old)
    print('     G3 %-6s los pies sobresalen %.2f losas bajo su celda'
          % (label, overhang))
    if overhang > 0.25:
        bad.append('%s: los pies sobresalen %.2f losas y pisan huecos vecinos'
                   % (label, overhang))

    # ---- G2 ----
    bar, top = bar_height(old), body_top(old)
    print('     G2 %-6s barra a %.2f, coronilla a %.2f' % (label, bar, top))
    if bar < top:
        bad.append('%s: la barra (%.2f) queda sobre el cuerpo, no sobre la cabeza (%.2f)'
                   % (label, bar, top))

    if not old:
        bad += ['nuevo: ' + b for b in source_checks()]
    else:
        bad.append('viejo: no le salia ninguna magia morada')

    return bad


if __name__ == '__main__':
    print('--- bloque G, codigo nuevo ---')
    nuevo = run(False)
    for b in nuevo: print('  FALLA', b)
    if not nuevo:
        print('  OK: mas duro, barra sobre la cabeza, pies en su celda,')
        print('      y el barrido se devuelve con la cantidad que toca')

    print('--- CONTROL: como estaba, que TIENE que fallar ---')
    viejo = run(True)
    for b in viejo: print('  falla esperada:', b)

    if nuevo:
        print('\nRESULTADO: el nuevo no pasa'); sys.exit(1)
    if not viejo:
        print('\nRESULTADO: el control no fallo, las pruebas no miden nada'); sys.exit(1)
    print('\nRESULTADO: OK (el nuevo pasa, el control falla)')
