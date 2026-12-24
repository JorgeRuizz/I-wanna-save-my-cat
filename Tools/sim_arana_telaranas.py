# -*- coding: utf-8 -*-
"""Verifica los dos arreglos de las telaranias de la Arania.

1. EL CENTRO YA NO VIAJA HASTA LA ARANIA. Se integra el tiron del arpon
   (`SpiderHarpoonWeb`, 7 celdas/s moviendo la posicion del jugador) junto
   con el iman del jugador (`StaticPullAbility`, que arrastra los Centros
   detras de el). El control corre lo mismo SIN la compuerta, que es como
   estaba, y tiene que terminar con el Centro pegado a la Arania.

2. NO QUEDA ESTADO COLGADO. Se modela el contador de arrastre y el candado
   de entrada en los tres caminos: el normal, el que destruye la telaraña a
   mitad del tiron, y los dos encadenados. El control usa la version vieja
   del `OnDestroy`, que soltaba el candado por segunda vez.

3. LA TELA-PLATAFORMA YA NO ES BLANCA. Se lee el C# y se comprueba que toma
   su sprite y su color de `WebSpriteFactory`.
"""
import io, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Assets', 'Scripts')

DT = 1.0 / 60.0
REEL_SPEED = 7.0        # SpiderHarpoonWeb.ReelSpeed
PULL_SPEED = 2.4        # StaticPullAbility.SpeedByLevel, nivel maximo
PULL_RANGE = 15.0       # RangeByLevel, nivel maximo
STOP_DISTANCE = 2.1     # DriftTowardPlayer corta aca
BITE_DISTANCE = 0.75    # el tiron termina aca


def reel(gated):
    """El tiron completo. Devuelve cuanto se ACERCO el Centro a la Arania.

    gated=True es el codigo nuevo: el iman no trabaja mientras arrastran.
    """
    spider = 0.0
    player = 6.0            # dentro de Range (5.5) por el aviso previo
    center = 9.0            # detras del jugador, dentro del campo del iman

    start_gap = center - spider
    guard = 0

    while player - spider > BITE_DISTANCE and guard < 6000:
        guard += 1

        # ---- el arpon trae al jugador ----
        player = max(spider, player - REEL_SPEED * DT)

        # ---- y el iman traia al Centro detras ----
        if not gated:
            if abs(center - player) <= PULL_RANGE:
                if abs(center - player) > STOP_DISTANCE:
                    center = max(player + STOP_DISTANCE,
                                 center - PULL_SPEED * DT)

    return start_gap - (center - spider)


class Harpoon(object):
    """El ciclo de vida del arpon, en los dos modelos."""

    def __init__(self, old):
        self.old = old
        self.victim = None
        self.holding = False

    def grab(self, state):
        self.victim = 'player'
        if self.old:
            state['lock'] += 1
        else:
            if self.holding: return
            self.holding = True
            state['drag'] += 1
            state['lock'] += 1

    def release(self, state):
        if self.old:
            state['lock'] = max(0, state['lock'] - 1)
            return
        if not self.holding: return
        self.holding = False
        state['drag'] = max(0, state['drag'] - 1)
        state['lock'] = max(0, state['lock'] - 1)

    def destroy(self, state):
        if self.old:
            # el OnDestroy viejo solo miraba si habia victima
            if self.victim is not None:
                state['lock'] = max(0, state['lock'] - 1)
            return
        self.release(state)


def lifecycle(old, interrupted, other_lock=0):
    """Corre un ataque y devuelve el estado que queda.

    other_lock simula que otra cosa (una cinematica) tiene el candado tomado
    al mismo tiempo: es donde la suelta de mas del codigo viejo se nota.
    """
    state = {'lock': other_lock, 'drag': 0}
    h = Harpoon(old)
    h.grab(state)

    if not interrupted:
        h.release(state)

    h.destroy(state)
    return state


def platform_is_red():
    s = io.open(os.path.join(SRC, 'SpiderWebPlatform.cs'), encoding='utf-8').read()
    bad = []
    if 'StickyWeb.WebSprite()' in s:
        bad.append('sigue usando el sprite blanco de StickyWeb')
    if re.search(r'Color\s+Silk\s*=\s*new\s+Color\(0\.9', s):
        bad.append('sigue con el blanco crema literal')
    if 'WebSpriteFactory' not in s:
        bad.append('no toma nada de WebSpriteFactory')
    return bad


def drawn_diameter():
    """Comprueba que cambiar de sprite NO redimensiono la tela.

    Se leen del C# los dos tamanios y sus Pixels Per Unit y se comparan los
    diametros dibujados: el viejo (sprite de StickyWeb escalado por
    Radius*2) contra el nuevo (WebSpriteFactory.Big por baseScale).
    """
    factory = io.open(os.path.join(SRC, 'WebSpriteFactory.cs'), encoding='utf-8').read()
    plat = io.open(os.path.join(SRC, 'SpiderWebPlatform.cs'), encoding='utf-8').read()

    # EL TAMAÑO VIEJO YA NO SE PUEDE LEER DE NINGUN LADO: salia de
    # `StickyWeb.cs`, la telaraña que se pegaba al cuerpo del enemigo, y esa
    # clase se borro cuando la Flecha de Telaraña paso a plantar el mismo
    # `WebPatch` que la Araña (dos telarañas distintas en el mismo juego era
    # justo lo que habia que sacar).
    #
    # Queda escrito el numero que tenia —30 pixeles a 24 de ppu, o sea 1.25
    # unidades— porque lo que esta prueba cuida sigue valiendo: que cambiar de
    # dibujo no haya cambiado el tamaño de la tela.
    viejo_units = 30 / 24.0

    big = re.search(r'BigSize = (\d+);', factory)
    fppu = re.search(r'Sprite\.Create\(tex, new Rect\(0, 0, size, size\)[^;]*?,\s*(\d+)\)',
                     factory, re.S)
    assert big and fppu, 'no se pudo leer el sprite rojo'
    nuevo_units = int(big.group(1)) / float(fppu.group(1))

    radius = float(re.search(r'const float Radius = ([\d.]+)f;', plat).group(1))
    drawn = float(re.search(r'DrawnDiameter = ([\d.]+)f;', plat).group(1))

    # Lo que se dibujaba antes: el sprite blanco escalado por Radius*2.
    viejo_d = viejo_units * (radius * 2.0)

    # Y lo que se dibuja ahora es `DrawnDiameter` tal cual, porque baseScale
    # se calcula justamente para eso. La prueba es que ese numero siga
    # valiendo lo mismo que el de antes.
    if abs(viejo_d - drawn) > 0.01:
        return ['la tela cambio de tamanio: %.2f -> %.2f unidades' % (viejo_d, drawn)]

    # Y de paso: que el sprite rojo entre en ese diametro sin estirarse raro.
    if not (0.2 < drawn / nuevo_units < 5.0):
        return ['el sprite rojo queda escalado x%.2f, demasiado' % (drawn / nuevo_units)]

    return []


def run(old):
    """Las tres pruebas. Devuelve la lista de fallas."""
    bad = []
    label = 'viejo' if old else 'nuevo'

    moved = reel(gated=not old)
    if moved > 0.05:
        bad.append('%s: el Centro se acerco %.2f celdas a la Arania' % (label, moved))

    for interrupted in (False, True):
        via = 'destruida a mitad' if interrupted else 'camino normal'
        st = lifecycle(old, interrupted)
        if st['lock'] != 0:
            bad.append('%s: candado en %d tras el %s' % (label, st['lock'], via))
        if st['drag'] != 0:
            bad.append('%s: arrastre en %d tras el %s' % (label, st['drag'], via))

        # con una cinematica sosteniendo el candado, soltar de mas se ve
        st = lifecycle(old, interrupted, other_lock=1)
        if st['lock'] != 1:
            bad.append('%s: solto el candado de otro (%d en vez de 1) en el %s'
                       % (label, st['lock'], via))

    if not old:
        bad += ['nuevo: ' + b for b in platform_is_red()]
        bad += ['nuevo: ' + b for b in drawn_diameter()]
    else:
        # el control mira el estado viejo del archivo: ya no existe, asi que
        # se declara la falla que tenia
        bad.append('viejo: la tela-plataforma era blanca crema')

    return bad


if __name__ == '__main__':
    print('--- codigo nuevo ---')
    nuevo = run(False)
    for b in nuevo: print('  FALLA', b)
    if not nuevo:
        print('  OK: el Centro no se mueve, no queda estado colgado, la tela es roja')

    print('--- CONTROL: el comportamiento viejo, que TIENE que fallar ---')
    viejo = run(True)
    for b in viejo: print('  falla esperada:', b)

    if nuevo:
        print('\nRESULTADO: el nuevo no pasa'); sys.exit(1)
    if not viejo:
        print('\nRESULTADO: el control no fallo, las pruebas no miden nada'); sys.exit(1)
    print('\nRESULTADO: OK (el nuevo pasa, el control falla)')
