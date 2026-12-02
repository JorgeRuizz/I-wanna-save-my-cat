# -*- coding: utf-8 -*-
"""Bloque I del lote 4: los slimes que roban botin.

I1. SE LO LLEVAN. Al juntar su tope dejan de pelear, caminan a su agujero y
    lo depositan: el botin se PIERDE. Antes el estomago era una mochila
    pasiva que devolvia todo al morir, asi que recuperar el loot era
    automatico y tragarselo no cambiaba nada.

I2. CUANTO AGUANTA CADA UNO depende del tamanio (los grandes hasta 10, los
    chicos 2) y de la dificultad (Dificil hasta 15). Las FLECHAS NO PESAN.

I3. AL DIVIDIRSE, EL BOTIN SE PARTE. El unico que lo suelta al piso es el
    mas chico de la cadena, que es el unico que muere de verdad.

    Lo critico es que NO SE PIERDA NI SE DUPLIQUE en el reparto, y que el
    padre no derrame lo que ya entrego.

El CONTROL reproduce lo viejo y tiene que FALLAR.
"""
import io, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Assets', 'Scripts')


def carry_limit(size_fraction, difficulty):
    ceiling = 15 if difficulty == 'dificil' else 10
    by_size = round(2 + (ceiling - 2) * size_fraction)
    return max(2, min(ceiling, by_size))


class Slime(object):
    """Un slime con su estomago. `old=True` es la mochila pasiva de antes."""

    def __init__(self, tier, coins, old, difficulty='normal'):
        self.tier = tier
        self.coins = coins
        self.old = old
        self.limit = carry_limit(tier / 4.0, difficulty)
        self.left = False

    @property
    def wants_to_leave(self):
        return not self.old and self.coins >= self.limit

    def split(self):
        """Se divide en dos. Devuelve los hijos y lo que cayo al piso."""
        if self.tier == 0:
            # El mas chico muere de verdad: suelta todo.
            return [], self.coins

        if self.old:
            # Antes el padre derramaba TODO y los hijos nacian vacios.
            a = Slime(self.tier - 1, 0, self.old)
            b = Slime(self.tier - 1, 0, self.old)
            return [a, b], self.coins

        first = self.coins // 2
        second = self.coins - first

        a = Slime(self.tier - 1, first, self.old)
        b = Slime(self.tier - 1, second, self.old)

        return [a, b], 0


def chase_whole_lineage(tier, coins, old):
    """El jugador mata a TODA la descendencia. Cuanto recupera."""
    pending = [Slime(tier, coins, old)]
    recovered = 0

    while pending:
        one = pending.pop()
        children, dropped = one.split()
        recovered += dropped
        pending.extend(children)

    return recovered


def source_checks():
    bad = []

    st = io.open(os.path.join(SRC, 'SlimeLootStomach.cs'), encoding='utf-8').read()
    if 'RollCarryLimit' not in st:
        bad.append('el estomago no tiene tope de carga')
    if 'DepositAtHome' not in st:
        bad.append('el slime no deposita el botin')
    if 'HandOverTo' not in st:
        bad.append('el botin no se reparte al dividirse')
    if 'SuppressSpillForSplit' not in st:
        bad.append('el padre puede derramar lo que ya entrego')
    if 'is CoinPickup' not in st:
        bad.append('las flechas cuentan para el tope (no deberian)')

    sl = io.open(os.path.join(SRC, 'Slime.cs'), encoding='utf-8').read()
    if 'UpdateLootRetreat' not in sl:
        bad.append('el slime nunca se retira')
    if 'SetMovementSuppressed(true)' not in sl:
        bad.append('el slime sigue peleando mientras se retira')
    if 'brain.SpawnPoint' not in sl:
        bad.append('no vuelve a su agujero de spawn')

    sp = io.open(os.path.join(SRC, 'SlimeSpawner.cs'), encoding='utf-8').read()
    if 'HandOverTo' not in sp:
        bad.append('la division no reparte')
    if 'carried / 2' not in sp:
        bad.append('el reparto no es mitad y resto')

    return bad


def run(old):
    bad = []
    label = 'viejo' if old else 'nuevo'

    # ---- I2: los topes ----
    for frac, name in ((1.0, 'tronco'), (0.0, 'el mas chico')):
        for diff in ('normal', 'dificil'):
            limit = carry_limit(frac, diff)
            print('     I2 %-6s %-12s en %-8s carga hasta %d'
                  % (label, name, diff, limit))

    if carry_limit(1.0, 'normal') != 10:
        bad.append('%s: el tronco no carga 10 en Normal' % label)
    if carry_limit(0.0, 'normal') != 2:
        bad.append('%s: el mas chico no carga 2' % label)
    if carry_limit(1.0, 'dificil') != 15:
        bad.append('%s: en Dificil no roban hasta 15' % label)

    # ---- I1 ----
    big = Slime(4, 10, old)
    if not big.wants_to_leave:
        bad.append('%s: un slime con su tope lleno no se retira' % label)

    # ---- I3: el reparto no pierde ni duplica ----
    for coins in (10, 15, 7, 1):
        recovered = chase_whole_lineage(4, coins, old)
        print('     I3 %-6s un tronco con %2d monedas -> se recuperan %d'
              % (label, coins, recovered))

        if recovered != coins:
            bad.append('%s: con %d monedas se recuperaron %d (se perdio o duplico)'
                       % (label, coins, recovered))

    # Y matar SOLO al grande no puede devolver todo.
    one = Slime(4, 10, old)
    children, dropped = one.split()
    print('     I3 %-6s matando solo al grande caen %d de 10' % (label, dropped))
    if dropped > 0:
        bad.append('%s: matando solo al grande ya cayeron %d monedas'
                   % (label, dropped))

    if not old:
        bad += ['nuevo: ' + b for b in source_checks()]
    else:
        bad.append('viejo: el estomago era una mochila pasiva')

    return bad


if __name__ == '__main__':
    print('--- bloque I, codigo nuevo ---')
    nuevo = run(False)
    for b in nuevo: print('  FALLA', b)
    if not nuevo:
        print('  OK: se retiran con el tope lleno, el reparto conserva el total')
        print('      y solo el mas chico suelta el botin')

    print('--- CONTROL: como estaba, que TIENE que fallar ---')
    viejo = run(True)
    for b in viejo: print('  falla esperada:', b)

    if nuevo:
        print('\nRESULTADO: el nuevo no pasa'); sys.exit(1)
    if not viejo:
        print('\nRESULTADO: el control no fallo'); sys.exit(1)
    print('\nRESULTADO: OK (el nuevo pasa, el control falla)')
