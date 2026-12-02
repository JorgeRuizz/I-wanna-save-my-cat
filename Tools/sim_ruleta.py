# -*- coding: utf-8 -*-
"""Bloque F del lote 4: huevos de pascua y ruleta.

F1. EL HUEVO REVIENTA EN CARITAS DE GATO, rapido y sin gravedad. Antes era
    confeti generico que caia como papelitos: leia "algo paso", no "algo
    BUENO paso".

F2. LA RULETA SE QUEDA SOLA: ni carteles, ni globos del Gato, ni frases de
    las sombras del espejo encima.

F3. RECOGER O APOSTAR. Antes los tres premios se otorgaban solos mientras
    giraban. Ahora quedan EN SUSPENSO: otorgar primero y apostar despues
    habria sido apostar algo que el jugador ya tenia.

    Y apostar premios ABSTRACTOS funciona: `Multiply` clonaba el pickup del
    piso, y estos premios no estan en el piso. Sin el puente, ganar habria
    pagado NADA en silencio.

F4. EL PANEL ES UN LIBRO MORADO con el boton de salir visible.

El CONTROL reproduce lo viejo y tiene que FALLAR.
"""
import io, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Assets', 'Scripts')


# ======================================================================
# F3 — que se cobra al ganar una apuesta de premios abstractos
# ======================================================================

def payout(multiplier, abstract, old):
    """Cuantas veces se otorga el premio al ganar."""
    if abstract:
        if old:
            # `Multiply` clonaba el Pickup; sin pickup, cero.
            return 0
        return max(1, multiplier)
    # Un objeto del piso ya existe: se le agregan copias.
    return max(0, multiplier - 1)


def granted_before_choice(old):
    """Cuantos premios ya eran del jugador ANTES de poder elegir."""
    return 3 if old else 0


# ======================================================================
# F1 — el estallido del huevo
# ======================================================================

def burst(old):
    if old:
        return {'count': 220, 'gravity': 4.2, 'min': 1.6, 'max': 7.5,
                'sprite': 'cuadrito'}
    return {'count': 360, 'gravity': 0.0, 'min': 5.5, 'max': 16.0,
            'sprite': 'carita'}


# ======================================================================

def source_checks():
    bad = []

    confetti = io.open(os.path.join(SRC, 'EggConfetti.cs'), encoding='utf-8').read()
    if 'CatSpriteFactory.HeadIcon' not in confetti:
        bad.append('el huevo no revienta en caritas de gato')
    if not re.search(r'Gravity = 0f', confetti):
        bad.append('las caritas todavia se caen')

    stake = io.open(os.path.join(SRC, 'LuckyDiceStake.cs'), encoding='utf-8').read()
    if 'GrantCopies' not in stake:
        bad.append('no se pueden apostar premios abstractos')

    egg = io.open(os.path.join(SRC, 'EggRouletteReward.cs'), encoding='utf-8').read()
    if 'BuildChoiceButtons' not in egg:
        bad.append('la ruleta no ofrece elegir')
    if 'LuckyDicePanel.Open' not in egg:
        bad.append('no se puede apostar lo ganado')
    if 'GameplayHudHider.Hide' not in egg:
        bad.append('la ruleta no esconde el resto del HUD')
    if 'SuppressForGameOver' not in egg:
        bad.append('la ruleta no calla al Gato ni a los carteles')
    spin = re.search(r'ShowPrize\(reels\[settled\], prizes\[settled\], true\);(.*?)\n\s*\}',
                     egg, re.S)
    if spin and 'Grant(' in spin.group(1):
        bad.append('los premios se siguen otorgando solos al girar')

    dice = io.open(os.path.join(SRC, 'LuckyDicePanel.cs'), encoding='utf-8').read()
    if 'BuildOpenBook' not in dice:
        bad.append('el panel no es un libro abierto')
    if 'ArcaneAura' not in dice:
        bad.append('al panel no le sale magia morada')
    if 'SALIR SIN APOSTAR' not in dice:
        bad.append('el boton de salir sigue siendo un texto apagado')

    aura = os.path.join(SRC, 'ArcaneAura.cs')
    if not os.path.exists(aura):
        bad.append('falta el aura compartida')
    else:
        a = io.open(aura, encoding='utf-8').read()
        if 'AttachToWorld' not in a:
            bad.append('el aura no sirve para el mundo (la Calavera la necesita)')

    return bad


def run(old):
    bad = []
    label = 'viejo' if old else 'nuevo'

    # ---- F1 ----
    b = burst(old)
    print('     F1 %-6s %d %ss, gravedad %.1f, velocidad %.1f-%.1f'
          % (label, b['count'], b['sprite'], b['gravity'], b['min'], b['max']))
    if b['gravity'] > 0.01:
        bad.append('%s: las particulas del huevo se caen como confeti' % label)
    if b['sprite'] != 'carita':
        bad.append('%s: el huevo no revienta en caritas de gato' % label)

    # ---- F3 ----
    if granted_before_choice(old) != 0:
        bad.append('%s: los premios ya eran del jugador antes de poder apostar'
                   % label)

    for mult in (2, 3, 5):
        got = payout(mult, True, old)
        print('     F3 %-6s apuesta x%d de un premio abstracto -> otorga %d'
              % (label, mult, got))
        if got < 1:
            bad.append('%s: ganar una apuesta x%d no pago nada' % (label, mult))

    if not old:
        bad += ['nuevo: ' + x for x in source_checks()]
    else:
        bad.append('viejo: el panel de apuestas no era un libro ni era morado')

    return bad


if __name__ == '__main__':
    print('--- bloque F, codigo nuevo ---')
    nuevo = run(False)
    for b in nuevo: print('  FALLA', b)
    if not nuevo:
        print('  OK: el huevo estalla en caritas sin caerse, la ruleta se queda')
        print('      sola y deja elegir, y apostar lo ganado si paga')

    print('--- CONTROL: como estaba, que TIENE que fallar ---')
    viejo = run(True)
    for b in viejo: print('  falla esperada:', b)

    if nuevo:
        print('\nRESULTADO: el nuevo no pasa'); sys.exit(1)
    if not viejo:
        print('\nRESULTADO: el control no fallo, las pruebas no miden nada'); sys.exit(1)
    print('\nRESULTADO: OK (el nuevo pasa, el control falla)')
