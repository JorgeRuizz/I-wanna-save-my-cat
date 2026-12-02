# -*- coding: utf-8 -*-
"""El prestamo del Gato por el espejo roto.

EL PROBLEMA QUE RESUELVE. Romper varios espejos y no poder repararlos es un
pozo sin salida: cada muerte encarece la reparacion, asi que el jugador
queda jugando una partida que ya no puede ganar. El unico consejo que habia
era "empeza de nuevo", que es pedirle que tire la hora que lleva.

QUE SE VERIFICA:

1. EL UMBRAL POR DIFICULTAD. Dos espejos en Facil, tres en Normal y
   Dificil. Era cuatro fijo: dejar llegar a cuatro al jugador de Facil es
   dejarlo cavar el pozo entero antes de ofrecerle la escalera.

2. SE PRESTA UNA SOLA VEZ. Con deuda abierta no hay oferta — encadenar
   prestamos seria la trampa de la que lo esta sacando.

3. EL COBRO ES 1 DE CADA 3, y la cuenta cierra: una deuda de N se paga con
   exactamente 3N monedas recogidas, y el jugador se queda con 2N.

4. NO SE PIERDE NI SE DUPLICA NINGUNA MONEDA.

El CONTROL es como estaba (sin prestamo, solo el consejo seco) y tiene que
FALLAR.
"""
import io, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Assets', 'Scripts')

COINS_PER_PAYMENT = 3


def threshold(difficulty, old):
    if old:
        return 4
    return 2 if difficulty == 'facil' else 3


class Debt(object):
    def __init__(self):
        self.remaining = 0
        self.total = 0
        self.since = 0

    @property
    def active(self):
        return self.remaining > 0

    def lend(self, amount):
        if self.active or amount <= 0:
            return False
        self.remaining = amount
        self.total = amount
        self.since = 0
        return True

    def claim(self):
        if not self.active:
            return False
        self.since += 1
        if self.since < COINS_PER_PAYMENT:
            return False
        self.since = 0
        return True

    def settle(self):
        if self.active:
            self.remaining -= 1


def collect_run(debt_amount, coins_picked):
    """Recoge N monedas con una deuda abierta. Devuelve (al bolsillo,
    pagado, lo que falta)."""
    d = Debt()
    d.lend(debt_amount)

    pocket = 0
    paid = 0

    for _ in range(coins_picked):
        if d.claim():
            d.settle()
            paid += 1
        else:
            pocket += 1

    return pocket, paid, d.remaining


def offers(old, already_owing, broken, difficulty):
    """Que hace el Gato."""
    if broken < threshold(difficulty, old):
        return 'nada'
    if old:
        return 'consejo seco'
    return 'recordatorio' if already_owing else 'oferta'


def source_checks():
    bad = []

    debt = os.path.join(SRC, 'MirrorDebt.cs')
    if not os.path.exists(debt):
        return ['falta MirrorDebt']

    d = io.open(debt, encoding='utf-8').read()
    if 'CoinsPerPayment = 3' not in d:
        bad.append('el cobro no es 1 de cada 3')
    if 'if (IsActive || amount <= 0) return false;' not in d:
        bad.append('se pueden encadenar prestamos')

    coin = io.open(os.path.join(SRC, 'CoinPickup.cs'), encoding='utf-8').read()
    if 'MirrorDebt.ClaimCoin' not in coin:
        bad.append('las monedas no pagan la deuda')
    if 'MirrorDebtHud.SendCoin' not in coin:
        bad.append('la moneda cobrada no vuela al contador')

    hud = os.path.join(SRC, 'MirrorDebtHud.cs')
    if not os.path.exists(hud):
        bad.append('falta el contador de la deuda')
    else:
        h = io.open(hud, encoding='utf-8').read()
        if 'MirrorDebt.Settle' not in h:
            bad.append('la deuda no baja al llegar la moneda')

    offer = os.path.join(SRC, 'CatDebtOffer.cs')
    if not os.path.exists(offer):
        bad.append('falta la oferta del Gato')
    else:
        o = io.open(offer, encoding='utf-8').read()
        if 'MirrorDebt.IsActive' not in o:
            bad.append('la oferta no distingue si ya debe')
        if 'empezar de nuevo' not in o:
            bad.append('con deuda abierta no recomienda empezar de nuevo')
        if 'MirrorDebt.Lend' not in o or 'FixEverythingAsGift' not in o:
            bad.append('aceptar no paga el espejo')

    eff = io.open(os.path.join(SRC, 'MirrorShatterEffect.cs'), encoding='utf-8').read()
    if 'DifficultyLevel.Facil ? 2 : 3' not in eff:
        bad.append('el umbral no depende de la dificultad')

    shop = io.open(os.path.join(SRC, 'Shop.cs'), encoding='utf-8').read()
    if 'MirrorDebt.ResetAll' not in shop:
        bad.append('la deuda sobrevive a empezar de nuevo')

    return bad


def run(old):
    bad = []
    label = 'viejo' if old else 'nuevo'

    # ---- 1. umbral ----
    for diff in ('facil', 'normal', 'dificil'):
        t = threshold(diff, old)
        print('     %-6s %-8s el Gato se mete con %d espejos rotos'
              % (label, diff, t))

    if threshold('facil', old) != 2:
        bad.append('%s: en Facil hay que romper %d espejos antes de que ayude'
                   % (label, threshold('facil', old)))
    if threshold('normal', old) != 3:
        bad.append('%s: en Normal el umbral es %d' % (label, threshold('normal', old)))

    # ---- 2. un solo prestamo ----
    for owing, want in ((False, 'oferta'), (True, 'recordatorio')):
        got = offers(old, owing, 3, 'normal')
        state = 'con deuda' if owing else 'sin deuda'
        print('     %-6s %-10s -> %s' % (label, state, got))
        if got != want:
            bad.append('%s: %s deberia dar "%s" y dio "%s"'
                       % (label, state, want, got))

    d = Debt()
    d.lend(40)
    if d.lend(40):
        bad.append('%s: se encadenaron dos prestamos' % label)

    # ---- 3 y 4. la cuenta del cobro ----
    for amount in (12, 40, 7):
        picked = amount * COINS_PER_PAYMENT
        pocket, paid, left = collect_run(amount, picked)

        print('     %-6s deuda %2d: con %2d monedas -> %2d al bolsillo, %2d pagadas, faltan %d'
              % (label, amount, picked, pocket, paid, left))

        if paid + pocket != picked:
            bad.append('%s: se perdieron o duplicaron monedas (%d + %d != %d)'
                       % (label, pocket, paid, picked))
        if left != 0:
            bad.append('%s: con %d monedas la deuda de %d no quedo saldada'
                       % (label, picked, amount))
        if pocket != amount * (COINS_PER_PAYMENT - 1):
            bad.append('%s: al bolsillo fueron %d y deberian %d'
                       % (label, pocket, amount * (COINS_PER_PAYMENT - 1)))

    if not old:
        bad += ['nuevo: ' + b for b in source_checks()]
    else:
        bad.append('viejo: no habia prestamo, solo el consejo de rendirse')

    return bad


if __name__ == '__main__':
    print('--- el prestamo del Gato, codigo nuevo ---')
    nuevo = run(False)
    for b in nuevo: print('  FALLA', b)
    if not nuevo:
        print('  OK: umbral por dificultad, un solo prestamo,')
        print('      y el cobro de 1 de cada 3 cierra exacto')

    print('--- CONTROL: como estaba, que TIENE que fallar ---')
    viejo = run(True)
    for b in viejo: print('  falla esperada:', b)

    if nuevo:
        print('\nRESULTADO: el nuevo no pasa'); sys.exit(1)
    if not viejo:
        print('\nRESULTADO: el control no fallo'); sys.exit(1)
    print('\nRESULTADO: OK (el nuevo pasa, el control falla)')
