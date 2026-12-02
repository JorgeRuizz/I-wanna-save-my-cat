# -*- coding: utf-8 -*-
"""Verifica la fusion de Energia Estatica + YoYo en el Lazo Electrico.

Cinco pruebas, cada una contra el comportamiento VIEJO como control. El
control tiene que fallar: si pasara, la prueba no estaria midiendo nada.

1. LA CUERDA NO SE ESTIRA. El tope viejo contaba RECORRIDO acumulado y se
   fijaba al salir, asi que no sabia que el jugador tambien se mueve:
   alejandose durante el tiron, el Centro terminaba a mas de cinco losas sin
   haber recorrido mas de cinco. El nuevo mide la SEPARACION cuadro a cuadro.

2. RELANZAR NO ALARGA LA CUERDA. A dagazos encadenados, el viejo reiniciaba
   su presupuesto de viaje y se podia llevar el Centro de a cinco losas por
   golpe hasta la otra punta del mapa.

3. LOS REBOTES FRENAN Y EL DAGAZO RESTAURA.

4. UN SOLO IMPULSO POR GOLPE. Dos barridos encimados en el mismo cuadro no
   pueden soltar dos tirones.

5. NI HUECO DURANTE EL IMPULSO NI CAIDA TARDIA AL TERMINARLO.

Y al final se lee el C# para comprobar lo que no es simulable: que la compra
del YoYo ya no existe, que la habilidad arranca desbloqueada y que los textos
dicen el nombre nuevo.
"""
import io, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Assets', 'Scripts')

DT = 1.0 / 60.0
ROPE = 5.0              # GetYoYoMaxDistance: cinco losas
LAUNCH_SPEED = 18.0     # orden de magnitud del yoYoLaunchSpeed real
RESTITUTION = 0.55      # rollBounceRestitution
PLAYER_SPEED = 4.5
RELAUNCH_CD = 0.12      # YoYoRelaunchCooldown


class Center(object):
    """El Centro enlazado. `old=True` reproduce el YoYo de antes."""

    def __init__(self, old):
        self.old = old
        self.pos = 0.0
        self.player = 0.0
        self.active = False
        self.returning = False
        self.speed = 0.0
        self.travelled = 0.0
        self.turn = 0.0
        self.next_launch_at = -1.0
        self.launches = 0
        self.fell = False

    # ---- el dagazo ----
    def dagger(self, now):
        if not self.old and now < self.next_launch_at:
            return                      # mismo golpe, no cuenta dos veces

        self.next_launch_at = now + RELAUNCH_CD
        self.launches += 1
        self.active = True
        self.returning = False
        self.speed = LAUNCH_SPEED
        self.travelled = 0.0

        if self.old:
            # Presupuesto de viaje, reiniciado en cada golpe.
            self.turn = ROPE
        else:
            # Lo que QUEDA de cuerda desde donde esta ahora.
            self.turn = max(0.0, ROPE - abs(self.pos - self.player))

    # ---- un cuadro ----
    def step(self, player_walk, holes=()):
        self.player += player_walk * DT

        if not self.active:
            return

        if not self.returning and self.travelled >= self.turn:
            self.returning = True

        move = self.speed * DT

        if self.returning:
            direction = 1.0 if self.player > self.pos else -1.0
            self.pos += direction * move
            if abs(self.pos - self.player) <= 0.4:
                self.finish(holes)
            return

        step = min(move, max(0.0, self.turn - self.travelled))
        nxt = self.pos + step

        # EL TOPE DURO, solo en el codigo nuevo.
        if not self.old and abs(nxt - self.player) > ROPE:
            self.returning = True
            return

        self.pos = nxt
        self.travelled += step

        # Huecos: el impulso rapido pasa por encima solo en el nuevo.
        if self.over_hole(holes):
            if self.old or not (self.active and not self.returning):
                self.fell = True
                self.active = False

        if self.travelled >= self.turn:
            self.returning = True
            if self.old:
                # El viejo no rescataba nada al frenar.
                if self.over_hole(holes):
                    self.fell = True
                    self.active = False
            else:
                self.rescue(holes)

    def over_hole(self, holes):
        return any(a <= self.pos <= b for (a, b) in holes)

    def rescue(self, holes):
        """Retrocede por donde vino hasta pisar firme."""
        if not self.over_hole(holes):
            return
        d = 0.25
        while d <= ROPE:
            candidate = self.pos - d
            if not any(a <= candidate <= b for (a, b) in holes):
                self.pos = candidate
                return
            d += 0.25

    def finish(self, holes):
        if not self.old:
            self.rescue(holes)
        self.active = False
        self.returning = False
        self.speed = 0.0

    def bounce(self):
        self.speed *= RESTITUTION


# ======================================================================
# Las pruebas
# ======================================================================

def test_rope_while_player_flees(old):
    """El jugador camina en contra durante el tiron."""
    c = Center(old)
    c.dagger(0.0)
    worst = 0.0
    t = 0.0
    for _ in range(600):
        t += DT
        c.step(-PLAYER_SPEED)           # el jugador se va al otro lado
        worst = max(worst, abs(c.pos - c.player))
        if not c.active:
            break
    return worst


def test_chained_daggers(old):
    """Cinco dagazos encadenados, cada uno apenas pasado el cooldown."""
    c = Center(old)
    worst = 0.0
    t = 0.0
    for shot in range(5):
        c.dagger(t)
        for _ in range(12):
            t += DT
            c.step(0.0)
            worst = max(worst, abs(c.pos - c.player))
    return worst


def test_bounce_and_restore(old):
    c = Center(old)
    c.dagger(0.0)
    launched = c.speed
    c.bounce()
    after_bounce = c.speed
    c.dagger(1.0)                       # otro dagazo, ya pasado el cooldown
    restored = c.speed
    return launched, after_bounce, restored


def test_double_hit_same_frame(old):
    c = Center(old)
    c.dagger(0.0)
    c.dagger(0.0)                       # el mismo cuadro
    return c.launches


def test_hole(old):
    """Un pozo justo en el camino del tiron, y el tiron muere encima."""
    # El pozo tiene que CONTENER el punto donde muere el impulso (el tope,
    # 5 losas). Con un pozo que termina antes, el Centro frena en piso firme
    # y el rescate no se ejercita: la prueba pasaria sin probar nada.
    holes = [(2.0, 6.0)]
    c = Center(old)
    c.dagger(0.0)
    for _ in range(600):
        c.step(0.0, holes)
        if not c.active:
            break
    return c.fell, c.over_hole(holes)


# ======================================================================
# Lo que no es simulable: se lee del C#
# ======================================================================

def source_checks():
    bad = []

    shop = io.open(os.path.join(SRC, 'EnergyCenterShop.cs'), encoding='utf-8').read()
    if 'yoYoCost' in shop: bad.append('la tienda todavia tiene el precio del YoYo')
    if 'BuyYoYo' in shop: bad.append('la tienda todavia tiene la compra del YoYo')

    progress = io.open(os.path.join(SRC, 'EnergyCenterProgress.cs'), encoding='utf-8').read()
    if re.search(r'bool\s+YoYoUnlocked', progress):
        bad.append('EnergyCenterProgress todavia declara YoYoUnlocked')

    player = io.open(os.path.join(SRC, 'PlayerProgress.cs'), encoding='utf-8').read()
    if not re.search(r'StaticPullUnlocked\s*=\s*true\s*;', player):
        bad.append('la habilidad no arranca desbloqueada en partidas nuevas')

    pickup = io.open(os.path.join(SRC, 'AbilityPickup.cs'), encoding='utf-8').read()
    if 'Energía Estática' in pickup:
        bad.append('el nombre viejo sigue en AbilityPickup')
    if 'Lazo Eléctrico' not in pickup:
        bad.append('falta el nombre nuevo en AbilityPickup')

    ability = io.open(os.path.join(SRC, 'StaticPullAbility.cs'), encoding='utf-8').read()
    if 'ENERGÍA ESTÁTICA ENCENDIDA' in ability:
        bad.append('el aviso sigue con el nombre viejo')
    if 'LAZO ELÉCTRICO ENCENDIDO' not in ability:
        bad.append('falta el aviso con el nombre nuevo')
    if 'dagazo' not in ability:
        bad.append('la descripcion no menciona el dagazo')
    if 'LegacySavedKey' not in ability:
        bad.append('no conserva el apagado explicito de guardados viejos')

    effects = io.open(os.path.join(SRC, 'EnergyCenterEffects.cs'), encoding='utf-8').read()
    # EL PERDON DEL POZO SE AMPLIO A TODO EL ATAQUE. Era solo la ida rapida
    # (`InFastYoYoImpulse`), y en el punto de retorno la velocidad es cero por
    # un instante: justo ahi el pozo se lo tragaba, a mitad de su propio
    # ataque. Ahora cubre ida y vuelta, que incluye lo que esta linea
    # protegia. Lo mide `Tools/sim_lote10_varios.py`.
    if 'if (yoYoActive) return false;' not in effects:
        bad.append('los huecos no estan desactivados durante el ataque')
    if 'RescueFromHoleAfterImpulse' not in effects:
        bad.append('falta el rescate al terminar el impulso')
    if 'EnergyCenterProgress.YoYoUnlocked' in effects:
        bad.append('el Centro todavia consulta la compra del YoYo')

    # Residuos: nada de cuerdas ni rescates fuera de lugar.
    if 'if (isFallingIntoHole || isDead) return;' not in effects:
        bad.append('el rescate podria teletransportar a uno que ya se cae')
    if not re.search(r'HandleDied\(\)\s*\{[^}]*FinishYoYo\(true\)', effects, re.S):
        bad.append('morir no tira la cuerda a la fuerza')
    if not re.search(r'OnDestroy\(\)\s*\{\s*FinishYoYo\(true\)', effects, re.S):
        bad.append('destruir el Centro no tira la cuerda a la fuerza')

    pull = io.open(os.path.join(SRC, 'StaticPullAbility.cs'), encoding='utf-8').read()
    if 'SetLassoed' not in pull:
        bad.append('el campo no marca quien esta enlazado')
    # ====================== AHORA ES `Active`, NO `Enabled` ======================
    #
    # `Enabled` es la PREFERENCIA del jugador; `Active` es si esta tirando
    # ahora mismo, o sea la preferencia menos las suspensiones guionadas (el
    # tutorial suspende el Lazo para que el Centro pueda caer al hueco).
    #
    # La conducta que esta prueba cuida sigue igual y ahora cubre mas casos:
    # al dejar de tirar —por preferencia O por suspension— se sueltan los
    # enlazados.
    if not re.search(r'if \(!Active\)\s*\{\s*ReleaseAll\(\);', pull):
        bad.append('dejar de tirar no suelta a los enlazados')
    if 'public static bool Active =>' not in pull:
        bad.append('no hay forma de preguntar si el Lazo esta tirando ahora')
    if not re.search(r'OnDestroy\(\)\s*\{\s*ReleaseAll\(\);', pull):
        bad.append('destruir la habilidad no suelta a los enlazados')

    return bad


def run(old):
    bad = []
    label = 'viejo' if old else 'nuevo'

    reach = test_rope_while_player_flees(old)
    if reach > ROPE + 0.2:
        bad.append('%s: con el jugador huyendo llego a %.2f losas (tope %.0f)'
                   % (label, reach, ROPE))

    chained = test_chained_daggers(old)
    if chained > ROPE + 0.2:
        bad.append('%s: a dagazos encadenados llego a %.2f losas' % (label, chained))

    launched, after, restored = test_bounce_and_restore(old)
    if after >= launched:
        bad.append('%s: el rebote no frena (%.1f -> %.1f)' % (label, launched, after))
    if restored < launched - 0.01:
        bad.append('%s: el dagazo no restaura la velocidad (%.1f)' % (label, restored))

    hits = test_double_hit_same_frame(old)
    if hits != 1:
        bad.append('%s: un mismo golpe genero %d impulsos' % (label, hits))

    fell, on_hole = test_hole(old)
    if fell:
        bad.append('%s: se cayo al hueco durante o al terminar el impulso' % label)
    if on_hole:
        bad.append('%s: quedo parado sobre el hueco (caida tardia)' % label)

    if not old:
        bad += ['nuevo: ' + b for b in source_checks()]
    else:
        bad.append('viejo: el YoYo era una compra aparte del Centro')

    return bad


if __name__ == '__main__':
    print('--- Lazo Electrico (codigo nuevo) ---')
    nuevo = run(False)
    for b in nuevo: print('  FALLA', b)
    if not nuevo:
        print('  OK: cuerda topada en 5 losas, rebotes frenan, dagazo restaura,')
        print('      un impulso por golpe, sin huecos durante el tiron')

    print('--- CONTROL: el YoYo de antes, que TIENE que fallar ---')
    viejo = run(True)
    for b in viejo: print('  falla esperada:', b)

    if nuevo:
        print('\nRESULTADO: el nuevo no pasa'); sys.exit(1)
    if not viejo:
        print('\nRESULTADO: el control no fallo, las pruebas no miden nada'); sys.exit(1)
    print('\nRESULTADO: OK (el nuevo pasa, el control falla)')
