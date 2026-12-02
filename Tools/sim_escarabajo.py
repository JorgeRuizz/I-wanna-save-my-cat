# -*- coding: utf-8 -*-
"""Verifica el rediseño del escarabajo de Grieta.

Lee `RiftScarabSpriteFactory.cs` y reconstruye los dos cuadros desde sus
propias tablas, para que la prueba mida el dibujo que se compila y no una
copia que se puede desincronizar.

QUE MIDE, Y POR QUE ESO:

1. CONEXION ORTOGONAL. El defecto del dibujo viejo no era "tener pocos
   pixeles" sino que patas y antenas eran cadenas de texeles que solo se
   tocaban EN DIAGONAL. Dos pixeles que comparten unicamente una esquina se
   leen como dos puntos, no como una parte; por eso el bicho parecia rodeado
   de motas de tierra. Se mide despues de aplicar el contorno, porque el
   contorno rellena esos huecos diagonales y es justamente lo que funde las
   patas con el cuerpo — y el dibujo viejo no tenia contorno.

2. LA COSTURA CENTRAL. Es el rasgo que dice "escarabajo".

3. BRILLOS SUELTOS. Un texel claro que no forma parte de un bloque de 2x2 es
   ruido: es lo que hacia el `(x + y) % 5` del dibujo viejo.

EL CONTROL corre las tres pruebas sobre el dibujo VIEJO y tiene que FALLAR.
Si pasara, las pruebas no estarian midiendo nada.
"""
import io, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CS = os.path.join(ROOT, 'Assets', 'Scripts', 'RiftScarabSpriteFactory.cs')
S = 16


def tables():
    """Las tablas de elitros y patas, leidas del C#."""
    src = io.open(CS, encoding='utf-8-sig').read()
    out = []
    for name in ('ElytraRows', 'LegRows'):
        # Anclado en la DECLARACION (`private static readonly int[,] X =`),
        # no en cualquier aparicion del nombre.
        body = re.search(
            r'readonly\s+int\[,\]\s+' + name + r'\s*=\s*\{(.*?)\n    \};',
            src, re.S)
        assert body, 'no se encontro la declaracion de ' + name
        out.append([[int(v) for v in row.split(',')]
                    for row in re.findall(r'\{([^{}]+)\}', body.group(1))])
    return out


def build(alternate, old=False):
    px = {}

    def st(x, y, tag):
        if 0 <= x < S and 0 <= y < S:
            px[(x, y)] = tag

    if old:
        # ---- el dibujo viejo, tal cual estaba ----
        st(6, 14, 'limb'); st(5, 15, 'limb')
        st(9, 14, 'limb'); st(10, 15, 'limb')
        st(7, 13, 'body'); st(8, 13, 'body')
        st(6, 12, 'eye'); st(9, 12, 'eye')
        for y in range(4, 12):
            half = y - 3 if y < 6 else (12 - y if y > 9 else 3)
            for x in range(8 - half, 8 + half + 1):
                st(x, y, 'body')
                if (x + y) % 5 == 0 and x != 8:
                    st(x, y, 'light')
        for (x, y) in ((6, 10), (9, 9), (7, 7), (10, 6)):
            st(x, y, 'light')
        for (x, y, sd, pose) in ((5,10,-1,0), (11,10,1,0), (4,7,-1,1),
                                 (12,7,1,1), (5,4,-1,0), (11,4,1,0)):
            step = 1 if (pose == 0) != alternate else -1
            st(x, y, 'limb')
            st(x + sd, y + step, 'limb')
            st(x + sd * 2, y + step * 2, 'limb')
        return px, False          # el viejo no lleva contorno

    elytra, legs = tables()

    for (y, a, b) in elytra:
        for x in range(a, b + 1):
            st(x, y, 'body')
        st(7, y, 'seam'); st(8, y, 'seam')
    for y in (10, 11):
        for x in range(5, 11): st(x, y, 'body')
    for y in (12, 13):
        for x in range(6, 10): st(x, y, 'body')
    for y in (6, 7, 8):
        st(5, y, 'light'); st(6, y, 'light')
    st(4, 6, 'light'); st(4, 7, 'light')
    for y in (5, 6, 7): st(11, y, 'shade')
    st(10, 4, 'shade')
    st(6, 12, 'eye'); st(9, 12, 'eye')
    for (x, y) in ((5, 14), (4, 15), (10, 14), (11, 15)): st(x, y, 'limb')
    for (y, left, right, swing) in legs:
        step = swing if alternate else -swing
        st(left - 1, y, 'limb');  st(left - 2, y + step, 'limb')
        st(right + 1, y, 'limb'); st(right + 2, y + step, 'limb')
    return px, True


def outlined(px):
    """Mismo algoritmo que ProceduralSpriteUtils.ApplyOutline."""
    out = dict(px)
    for y in range(S):
        for x in range(S):
            if (x, y) in px: continue
            for dy in (-1, 0, 1):
                for dx in (-1, 0, 1):
                    if dx == dy == 0: continue
                    if (x + dx, y + dy) in px:
                        out[(x, y)] = 'outline'
    return out


def loose(px):
    """Texeles que no llegan al cuerpo por caminos ORTOGONALES."""
    core = [p for p, t in px.items() if t in ('body', 'seam', 'light', 'shade')]
    seen = {max(core)}
    stack = [max(core)]
    while stack:
        x, y = stack.pop()
        for n in ((x+1, y), (x-1, y), (x, y+1), (x, y-1)):
            if n in px and n not in seen:
                seen.add(n); stack.append(n)
    return len(px) - len(seen)


def seam(px):
    return sum(1 for t in px.values() if t == 'seam')


def speckles(px):
    light = {p for p, t in px.items() if t == 'light'}
    lone = 0
    for (x, y) in light:
        if not any(all((x + dx, y + dy) in light
                       for dx in (ox, ox + 1) for dy in (oy, oy + 1))
                   for ox in (-1, 0) for oy in (-1, 0)):
            lone += 1
    return lone


def check(label, old):
    bad = []
    for alt in (False, True):
        px, has_outline = build(alt, old)
        shape = outlined(px) if has_outline else px
        pose = 'B' if alt else 'A'

        n = loose(shape)
        if n: bad.append('%s paso %s: %d texeles sueltos (solo diagonal)' % (label, pose, n))
        if seam(px) < 10:
            bad.append('%s paso %s: costura de %d texeles, muy corta' % (label, pose, seam(px)))
        if speckles(px):
            bad.append('%s paso %s: %d brillos sueltos (ruido)' % (label, pose, speckles(px)))
    return bad


if __name__ == '__main__':
    print('--- escarabajo nuevo (reconstruido del C#) ---')
    nuevo = check('nuevo', False)
    for b in nuevo: print('  FALLA', b)
    if not nuevo:
        print('  OK: todo pegado ortogonalmente, costura completa, sin brillos sueltos')

    print('--- CONTROL: el dibujo viejo, que TIENE que fallar ---')
    viejo = check('viejo', True)
    for b in viejo: print('  falla esperada:', b)

    if nuevo:
        print('\nRESULTADO: el nuevo no pasa'); sys.exit(1)
    if not viejo:
        print('\nRESULTADO: el control no fallo, las pruebas no miden nada'); sys.exit(1)
    print('\nRESULTADO: OK (el nuevo pasa, el control falla)')
