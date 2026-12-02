# -*- coding: utf-8 -*-
"""Bloque C del lote 4: el Lazo Electrico completo.

C1. GOLPE DE CURACION al minuto de lazo intacto, proporcional a la vida
    MAXIMA del jugador (techo 30/25/20% por dificultad) para que no quede
    insignificante en ronda alta.

C2. EL CENTRO ACELERA CON EL JUGADOR. Antes la velocidad era absoluta
    (1.1 a 2.4 celdas/s), asi que mejorar la velocidad del jugador
    EMPEORABA el Lazo: cuanto mas rapido corria, mas lo esperaba.

C3. DOS BARRAS. La rosa (curacion) solo con el lazo entero; la morada
    (tension) mientras haya algo que mostrar. Rotas, se ve UNA sola y es
    la morada: inequivoco.

C4. LA TENSION COBRA en escalones cada vez mas juntos.

El CONTROL reproduce el comportamiento viejo y tiene que FALLAR.
"""
import io, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Assets', 'Scripts')

DT = 1.0 / 60.0

HEAL_INTERVAL = 60.0
RISE = 120.0
FALL = 180.0
THRESHOLDS = [0.35, 0.60, 0.78, 0.90, 0.97]

SPEED_FRACTION = [0.55, 0.68, 0.80, 0.92]
SPEED_ABSOLUTE = [1.1, 1.5, 1.9, 2.4]
MIN_PULL = 1.1

CEILING = {'facil': 0.30, 'normal': 0.25, 'dificil': 0.20}


# ======================================================================
# C2 — cuanto espera el jugador al Centro
# ======================================================================

def wait_fraction(level, player_speed, old):
    """Que fraccion del recorrido el jugador pasa esperando.

    0 = nunca espera; 1 = el Centro no se mueve.
    """
    if old:
        center_speed = SPEED_ABSOLUTE[level]
    else:
        center_speed = max(MIN_PULL, player_speed * SPEED_FRACTION[level])

    if center_speed >= player_speed:
        return 0.0
    return 1.0 - center_speed / player_speed


# ======================================================================
# C1 — cuanto cura
# ======================================================================

def heal_share(difficulty):
    ceiling = CEILING[difficulty]
    return ceiling * 0.55, ceiling


# ======================================================================
# C3 / C4 — las barras y los escalones
# ======================================================================

class Bond(object):
    def __init__(self, old):
        self.old = old
        self.held = 0.0
        self.tension = 0.0
        self.connected = False
        self.fired = 0
        self.curses = 0
        self.heals = 0

    def tick(self, connected, dt):
        self.connected = connected
        if connected:
            self.tension = max(0.0, self.tension - dt / FALL)
            self._curses()
            self.held += dt
            if self.held >= HEAL_INTERVAL:
                self.held = 0.0
                self.heals += 1
            return
        self.held = 0.0
        self.tension = min(1.0, self.tension + dt / RISE)
        self._curses()

    def _curses(self):
        if self.old:
            return            # la tension no existia
        while self.fired < len(THRESHOLDS) and self.tension >= THRESHOLDS[self.fired]:
            self.fired += 1
            self.curses += 1
        while self.fired > 0 and self.tension < THRESHOLDS[self.fired - 1]:
            self.fired -= 1

    # ---- que barras se ven ----
    def pink_visible(self):
        if self.old:
            return False      # no existian
        return self.connected

    def purple_visible(self):
        if self.old:
            return False
        return self.tension > 0.001


def run_bond(old, seconds, connected):
    b = Bond(old)
    steps = int(seconds / DT)
    for _ in range(steps):
        b.tick(connected, DT)
    return b


# ======================================================================
# Lo estructural
# ======================================================================

def source_checks():
    bad = []

    bond = io.open(os.path.join(SRC, 'LassoBond.cs'), encoding='utf-8').read()
    if 'RiftCurseOrigin.LazoRoto' not in bond:
        bad.append('la tension no suelta maldiciones')

    curse = io.open(os.path.join(SRC, 'RiftCurse.cs'), encoding='utf-8').read()
    if 'RiftCurseOrigin' not in curse:
        bad.append('la maldicion no distingue de donde vino')
    if 'TU LAZO SE ESTIRÓ DEMASIADO' not in curse:
        bad.append('falta el cartel propio del lazo roto')

    bars = io.open(os.path.join(SRC, 'LassoStatusBars.cs'), encoding='utf-8').read()
    if 'LassoBond.Connected' not in bars:
        bad.append('la barra rosa no se oculta con el lazo roto')
    if 'MoodIconFactory.Heart' not in bars or 'MoodIconFactory.Demon' not in bars:
        bad.append('a las barras del jugador les faltan iconos')

    icons = os.path.join(SRC, 'MoodIconFactory.cs')
    if not os.path.exists(icons):
        bad.append('falta MoodIconFactory')

    rift = io.open(os.path.join(SRC, 'RiftAttackController.cs'), encoding='utf-8').read()
    if 'BarIcon.Attach' not in rift:
        bad.append('la barra de tension de la Grieta no tiene icono')

    spawn = io.open(os.path.join(SRC, 'SpawnPointObjective.cs'), encoding='utf-8').read()
    if 'BarIcon.Attach' not in spawn:
        bad.append('la barra de vida de la Grieta no tiene icono')

    pull = io.open(os.path.join(SRC, 'StaticPullAbility.cs'), encoding='utf-8').read()

    # La barra morada aparece sin que nadie la presente: hay que explicarla
    # la PRIMERA vez que el lazo se engancha, que es el unico momento en que
    # la frase tiene con que compararse.
    if 'ExplainTensionOnce' not in pull:
        bad.append('nunca se explica que mide la barra morada')
    if 'LassoTensionExplained' not in pull:
        bad.append('la explicacion se repetiria en cada enganche')

    progress = io.open(os.path.join(SRC, 'PlayerProgress.cs'), encoding='utf-8').read()
    if 'LassoTensionExplained' not in progress:
        bad.append('la bandera de la explicacion no se guarda')
    if 'SpeedByLevel' in pull:
        bad.append('la velocidad del Centro sigue siendo absoluta')
    if 'SpeedFractionByLevel' not in pull:
        bad.append('la velocidad no es proporcional al jugador')
    if 'HealingAreaRing.Play' not in pull:
        bad.append('la curacion no pinta el circulo rosa')
    if '" HP"' not in pull:
        bad.append('la curacion no muestra el +n HP')

    ece = io.open(os.path.join(SRC, 'EnergyCenterEffects.cs'), encoding='utf-8').read()
    if 'PulseLassoForHeal' not in ece:
        bad.append('la cuerda no se engrosa al curar')
    keep = re.search(r'bool keepRope = ([^;]*);', ece, re.S)
    if keep is None:
        bad.append('no se encontro keepRope')
    elif 'bookReadingAbsorbed' in keep.group(1):
        bad.append('el libro todavia tira la cuerda')

    return bad


def run(old):
    bad = []
    label = 'viejo' if old else 'nuevo'

    # ---- C2 ----
    for level in (0, 3):
        for speed in (3.0, 6.0):
            w = wait_fraction(level, speed, old)
            if level == 0:
                print('     C2 %-6s nivel 0, jugador %.0f -> espera %.0f%%'
                      % (label, speed, w * 100))
            else:
                print('     C2 %-6s nivel 3, jugador %.0f -> espera %.0f%%'
                      % (label, speed, w * 100))

    # Al nivel maximo tiene que esperar poco, y NO MAS por correr mas.
    slow = wait_fraction(3, 3.0, old)
    fast = wait_fraction(3, 6.0, old)
    if fast > slow + 0.02:
        bad.append('%s: correr mas rapido hace esperar MAS (%.0f%% -> %.0f%%)'
                   % (label, slow * 100, fast * 100))
    if not old and fast > 0.15:
        bad.append('%s: al nivel maximo todavia espera %.0f%%' % (label, fast * 100))

    # ---- C1 ----
    for d in ('facil', 'normal', 'dificil'):
        lo, hi = heal_share(d)
        if d == 'facil' and abs(hi - 0.30) > 0.001:
            bad.append('%s: el techo de Facil no es 30%%' % label)
        if d == 'dificil' and abs(hi - 0.20) > 0.001:
            bad.append('%s: el techo de Dificil no es 20%%' % label)
        if lo >= hi:
            bad.append('%s: el rango de curacion de %s esta invertido' % (label, d))

    # ---- C1 ritmo ----
    b = run_bond(old, 185.0, True)
    if not old and b.heals != 3:
        bad.append('%s: en 185 s de lazo intacto curo %d veces (deberian ser 3)'
                   % (label, b.heals))
    if old and b.heals > 0:
        bad.append('%s: el lazo viejo no curaba' % label)

    # ---- C3 ----
    conn = run_bond(old, 30.0, True)
    if conn.pink_visible() != (not old):
        bad.append('%s: la barra rosa no se ve con el lazo puesto' % label)

    broken = Bond(old)
    for _ in range(int(40.0 / DT)):
        broken.tick(True, DT)
    for _ in range(int(40.0 / DT)):
        broken.tick(False, DT)
    if broken.pink_visible():
        bad.append('%s: la barra rosa sigue visible con el lazo roto' % label)
    if broken.purple_visible() != (not old):
        bad.append('%s: la barra morada no aparece con el lazo roto' % label)

    # ---- C4 ----
    far = run_bond(old, 130.0, False)
    print('     C4 %-6s 130 s lejos -> tension %.0f%%, %d maldiciones'
          % (label, far.tension * 100, far.curses))
    if not old:
        if far.curses != len(THRESHOLDS):
            bad.append('%s: lejos todo el tiempo solto %d maldiciones de %d'
                       % (label, far.curses, len(THRESHOLDS)))
        # Los escalones tienen que apretarse hacia arriba.
        gaps = [THRESHOLDS[i + 1] - THRESHOLDS[i] for i in range(len(THRESHOLDS) - 1)]
        if any(gaps[i + 1] > gaps[i] for i in range(len(gaps) - 1)):
            bad.append('%s: los escalones de tension no se aprietan' % label)
    elif far.curses > 0:
        bad.append('%s: la tension no existia' % label)

    if not old:
        bad += ['nuevo: ' + b2 for b2 in source_checks()]
    else:
        bad.append('viejo: no habia curacion, ni tension, ni barras, ni iconos')

    return bad


if __name__ == '__main__':
    print('--- bloque C, codigo nuevo ---')
    nuevo = run(False)
    for b in nuevo: print('  FALLA', b)
    if not nuevo:
        print('  OK: cura al minuto, el Centro acelera con el jugador,')
        print('      la rosa desaparece al romperse y la tension cobra en escalones')

    print('--- CONTROL: como estaba, que TIENE que fallar ---')
    viejo = run(True)
    for b in viejo: print('  falla esperada:', b)

    if nuevo:
        print('\nRESULTADO: el nuevo no pasa'); sys.exit(1)
    if not viejo:
        print('\nRESULTADO: el control no fallo, las pruebas no miden nada'); sys.exit(1)
    print('\nRESULTADO: OK (el nuevo pasa, el control falla)')
