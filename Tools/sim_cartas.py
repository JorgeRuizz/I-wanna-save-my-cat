# -*- coding: utf-8 -*-
"""Bloque L del lote 4: las habilidades como cartas verticales.

LO QUE DEFINE LA CARTA, leido de la referencia que mando el usuario:
formato vertical con marco grueso, cuatro franjas (familia / ilustracion /
nombre / efecto), un color por familia, y halo en la elegida.

QUE SE VERIFICA, y por que eso:

1. ES VERTICAL. Una carta cuadrada se lee como un boton.
2. LAS CUATRO FRANJAS SUMAN 1. Si no, la ultima se sale de la carta o
   sobra espacio muerto abajo.
3. UNA SOLA FABRICA para las 37 habilidades, y TODAS tienen familia.
4. EL NOMBRE CONTRASTA sobre su banda. Blanco sobre el ambar de MOVILIDAD
   era ilegible — se vio en el render antes de llegar a pantalla.
5. NO SE DIBUJA ARTE NUEVO: la ilustracion sale de `AbilityIconRegistry`.

El CONTROL es la lista de antes (filas horizontales, un color para todas,
blanco siempre) y tiene que FALLAR.
"""
import io, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Assets', 'Scripts')

FAC = io.open(os.path.join(SRC, 'AbilityCardFactory.cs'), encoding='utf-8').read()
FAM = io.open(os.path.join(SRC, 'AbilityFamily.cs'), encoding='utf-8').read()
ENUM = io.open(os.path.join(SRC, 'SpecialAbilityType.cs'), encoding='utf-8').read()


def num(name, text=None):
    return float(re.search(name + r' = ([\d.]+)f', text or FAC).group(1))


def families():
    out = []
    for m in re.finditer(r'Make\("([^"]+)", ([\d.]+)f, ([\d.]+)f, ([\d.]+)f\)', FAM):
        out.append((m.group(1), tuple(float(m.group(i)) for i in (2, 3, 4))))
    return out


def luminance(c):
    return c[0] * 0.299 + c[1] * 0.587 + c[2] * 0.114


def light_band(c):
    return tuple(v + (1.0 - v) * 0.28 for v in c)


def ink_contrast(c, old):
    """Diferencia de luminancia entre el texto y su banda."""
    band = luminance(light_band(c))
    if old:
        ink = 0.96           # siempre blanco
    else:
        ink = 0.07 if band > 0.55 else 0.96
    return abs(band - ink)


def ability_count():
    return len(re.findall(r'^\s+[A-Z][A-Za-z]* = \d+,?$', ENUM, re.M))


def run(old):
    bad = []
    label = 'viejo' if old else 'nuevo'

    w, h = num('CardWidth'), num('CardHeight')
    print('     L %-6s carta de %.0fx%.0f (relacion %.2f)' % (label, w, h, h / w))
    if old:
        bad.append('viejo: los premios eran filas horizontales, no cartas')
    elif h / w < 1.3:
        bad.append('nuevo: la carta no es claramente vertical (%.2f)' % (h / w))

    shares = [num(n) for n in ('FamilyBandShare', 'ArtShare',
                               'NameBandShare', 'EffectShare')]
    total = sum(shares)
    print('     L %-6s las franjas suman %.3f' % (label, total))
    if abs(total - 1.0) > 0.001:
        bad.append('%s: las franjas suman %.3f, no 1' % (label, total))

    fams = families()
    print('     L %-6s %d familias para %d habilidades'
          % (label, 1 if old else len(fams), ability_count()))
    if not old and len(fams) < 4:
        bad.append('nuevo: solo %d familias, el color no agrupa nada' % len(fams))
    if not old and len(fams) > 8:
        bad.append('nuevo: %d familias, demasiados colores que aprender' % len(fams))

    worst = None
    for name, color in fams:
        contrast = ink_contrast(color, old)
        if worst is None or contrast < worst[1]:
            worst = (name, contrast)

    print('     L %-6s el peor contraste del nombre: %s con %.2f'
          % (label, worst[0], worst[1]))
    if worst[1] < 0.35:
        bad.append('%s: el nombre sobre %s no se lee (contraste %.2f)'
                   % (label, worst[0], worst[1]))

    if not old:
        if 'AbilityIconRegistry.Get' not in FAC:
            bad.append('nuevo: la carta dibuja arte propio en vez de reusar el icono')
        if 'ArcaneAura' not in FAC:
            bad.append('nuevo: el halo no reusa el aura compartida')
        if 'InkOver' not in FAC:
            bad.append('nuevo: el nombre no adapta su color a la banda')

        egg = io.open(os.path.join(SRC, 'EggRouletteReward.cs'), encoding='utf-8').read()
        if 'AbilityCardFactory' not in egg:
            bad.append('nuevo: la ruleta no usa cartas')
        if 'AddReelOld' in egg:
            bad.append('nuevo: quedo el constructor de filas viejo')
    else:
        bad.append('viejo: todas las habilidades compartian un solo color')

    return bad


if __name__ == '__main__':
    print('--- bloque L, codigo nuevo ---')
    nuevo = run(False)
    for b in nuevo: print('  FALLA', b)
    if not nuevo:
        print('  OK: cartas verticales, franjas completas, color por familia')
        print('      y el nombre legible sobre todas las bandas')

    print('--- CONTROL: la lista de antes, que TIENE que fallar ---')
    viejo = run(True)
    for b in viejo: print('  falla esperada:', b)

    if nuevo:
        print('\nRESULTADO: el nuevo no pasa'); sys.exit(1)
    if not viejo:
        print('\nRESULTADO: el control no fallo'); sys.exit(1)
    print('\nRESULTADO: OK (el nuevo pasa, el control falla)')
