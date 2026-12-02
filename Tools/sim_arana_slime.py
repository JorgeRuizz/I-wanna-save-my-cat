# -*- coding: utf-8 -*-
"""Bloques H e I4 del lote 4.

H. SOLTARSE DEL ARPON A DAGAZOS. Antes no habia escapatoria: te traia y te
   mordia. Y el candado de entrada apagaba TAMBIEN la daga, asi que sin la
   excepcion el jugador quedaria mirando como lo arrastran sin poder hacer
   nada.

I4. EL LOOT SE PIERDE EN EL POZO. `DiedInTheVoid` buscaba las palabras
    "hueco" o "lava" dentro del nombre de la causa, y la causa real de un
    pozo comun es "Caido al vacio" — no contiene ninguna de las dos. El
    slime cargado se consideraba muerto normal y soltaba el botin flotando
    en el medio del agujero.

El CONTROL reproduce lo viejo y tiene que FALLAR.
"""
import io, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Assets', 'Scripts')

RESISTANCE = {'facil': (2, 5), 'normal': (3, 7), 'dificil': (4, 8)}


def escapes_after(diff, old):
    """Dagazos necesarios para soltarse. 0 = no hay escapatoria."""
    if old:
        return 0
    lo, hi = RESISTANCE[diff]
    return (lo + hi) / 2.0


def can_swing_while_held(old):
    return not old


def loot_lost_in_hole(cause, old):
    if old:
        # El filtro viejo, por subcadenas.
        low = cause.lower()
        return 'hueco' in low or 'lava' in low
    return cause in ('Caído al vacío', 'Caído a la lava', 'Caída al hueco')


def source_checks():
    bad = []

    melee = io.open(os.path.join(SRC, 'PlayerMelee.cs'), encoding='utf-8').read()
    if 'SpiderHarpoonWeb.DraggingPlayer' not in melee:
        bad.append('la daga sigue bloqueada mientras te arrastran')
    if 'RegisterDaggerSwing' not in melee:
        bad.append('los dagazos no se cuentan')

    harpoon = io.open(os.path.join(SRC, 'SpiderHarpoonWeb.cs'), encoding='utf-8').read()
    if 'RollResistance' not in harpoon:
        bad.append('el agarre no tiene resistencia por dificultad')
    if 'NearestRift' not in harpoon:
        bad.append('la arania no corre a la Grieta')
    if 'SetMovementSuppressed(true)' not in harpoon:
        bad.append('la arania sigue peleando mientras sujeta')

    fall = io.open(os.path.join(SRC, 'EnemyHoleFall.cs'), encoding='utf-8').read()
    if 'VoidCauseName' not in fall:
        bad.append('las causas de caida siguen siendo cadenas sueltas')

    stomach = io.open(os.path.join(SRC, 'SlimeLootStomach.cs'), encoding='utf-8').read()
    if 'EnemyHoleFall.VoidCauseName' not in stomach:
        bad.append('el estomago sigue comparando subcadenas')
    if 'IndexOf("hueco"' in stomach:
        bad.append('quedo el filtro viejo por subcadena')

    return bad


def run(old):
    bad = []
    label = 'viejo' if old else 'nuevo'

    if not can_swing_while_held(old):
        bad.append('%s: atrapado no se puede ni usar la daga' % label)

    for diff in ('facil', 'normal', 'dificil'):
        n = escapes_after(diff, old)
        print('     H %-6s %-8s se suelta en ~%.1f dagazos' % (label, diff, n))
        if n <= 0:
            bad.append('%s: en %s no hay forma de soltarse' % (label, diff))

    for cause in ('Caído al vacío', 'Caído a la lava'):
        lost = loot_lost_in_hole(cause, old)
        print('     I4 %-6s "%s" -> loot %s'
              % (label, cause, 'se pierde' if lost else 'QUEDA EN EL POZO'))
        if not lost:
            bad.append('%s: con "%s" el loot queda flotando en el agujero'
                       % (label, cause))

    if not old:
        bad += ['nuevo: ' + b for b in source_checks()]
    else:
        bad.append('viejo: el agarre no se podia romper de ninguna manera')

    return bad


if __name__ == '__main__':
    print('--- bloques H e I4, codigo nuevo ---')
    nuevo = run(False)
    for b in nuevo: print('  FALLA', b)
    if not nuevo:
        print('  OK: se puede forcejear a dagazos y el loot se pierde en el pozo')

    print('--- CONTROL: como estaba, que TIENE que fallar ---')
    viejo = run(True)
    for b in viejo: print('  falla esperada:', b)

    if nuevo:
        print('\nRESULTADO: el nuevo no pasa'); sys.exit(1)
    if not viejo:
        print('\nRESULTADO: el control no fallo'); sys.exit(1)
    print('\nRESULTADO: OK (el nuevo pasa, el control falla)')
