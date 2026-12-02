# -*- coding: utf-8 -*-
"""El estallido del huevo tiene que leerse como la lluvia de gatos.

POR QUE NO ALCANZO CON CAMBIAR LA TEXTURA. En el lote anterior ya se le
puso `CatSpriteFactory.HeadIcon` al material y se le quito la gravedad, y
aun asi seguia viendose confeti. Dos motivos, los dos de GEOMETRIA:

1. Cada particula media 0.075 unidades: unos cuatro pixeles de pantalla.
   Una cara de 16x16 dibujada en cuatro pixeles es un punto de color.

2. El cuadro NO ERA CUADRADO. Era una banderita de alto 2.1 veces el ancho,
   y el ancho se angostaba con el coseno del giro para simular un papel
   poniendose de canto. Perfecto para confeti; una cara estirada al
   cuadruple y achatandose sola no se reconoce ni quieta.

La referencia es `CatRainOverlay`: caritas de 11 a 24 pixeles, de tamanios
mezclados. El CONTROL es el confeti de antes y tiene que FALLAR.
"""
import io, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Assets', 'Scripts')

CONF = io.open(os.path.join(SRC, 'EggConfetti.cs'), encoding='utf-8').read()
RAIN = io.open(os.path.join(SRC, 'CatRainOverlay.cs'), encoding='utf-8').read()

TILE = 57.0          # px de pantalla por unidad de mundo


def rain_size_range():
    m = re.search(r'sizeRange = new Vector2\(([\d.]+)f, ([\d.]+)f\)', RAIN)
    return float(m.group(1)), float(m.group(2))


def egg(old):
    if old:
        return {'size': 0.075, 'count': 360, 'square': False,
                'scales': (1.0, 1.0), 'texture': 'blanco'}

    size = float(re.search(r'private const float Size = ([\d.]+)f', CONF).group(1))
    count = int(re.search(r'private const int Count = (\d+)', CONF).group(1))

    m = re.search(r'sizeScale\[i\] = Random\.Range\(([\d.]+)f, ([\d.]+)f\)', CONF)
    scales = (float(m.group(1)), float(m.group(2))) if m else (1.0, 1.0)

    square = 'half * 2.1f' not in CONF and 'Mathf.Abs(Mathf.Cos(spin[i]))' not in CONF
    texture = 'carita' if 'CatSpriteFactory.HeadIcon' in CONF else 'blanco'

    return {'size': size, 'count': count, 'square': square,
            'scales': scales, 'texture': texture}


def run(old):
    bad = []
    label = 'viejo' if old else 'nuevo'
    e = egg(old)

    lo_px = e['size'] * e['scales'][0] * TILE
    hi_px = e['size'] * e['scales'][1] * TILE
    rain_lo, rain_hi = rain_size_range()

    print('     %-6s %d particulas de %.0f a %.0f px, cuadradas %s, textura %s'
          % (label, e['count'], lo_px, hi_px,
             'si' if e['square'] else 'NO', e['texture']))
    print('            la lluvia de gatos usa de %.0f a %.0f px' % (rain_lo, rain_hi))

    if e['texture'] != 'carita':
        bad.append('%s: no usa la carita de gato' % label)
    if not e['square']:
        bad.append('%s: el cuadro es una banderita, la cara sale estirada' % label)

    # Tiene que caer dentro del rango de la lluvia, que es la referencia.
    if hi_px < rain_lo:
        bad.append('%s: la particula mas grande (%.0f px) no llega ni al minimo '
                   'de la lluvia (%.0f px)' % (label, hi_px, rain_lo))
    if lo_px > rain_hi:
        bad.append('%s: hasta la mas chica (%.0f px) pasa el maximo de la lluvia'
                   % (label, lo_px))

    if e['scales'][0] >= e['scales'][1]:
        bad.append('%s: todas del mismo tamanio, se ven como una cuadricula'
                   % label)

    if 'Gravity = 0f' not in CONF and not old:
        bad.append('nuevo: las caritas se caen como confeti')

    return bad


if __name__ == '__main__':
    print('--- el huevo, codigo nuevo ---')
    nuevo = run(False)
    for b in nuevo: print('  FALLA', b)
    if not nuevo:
        print('  OK: caritas cuadradas, del tamanio de la lluvia y mezcladas')

    print('--- CONTROL: el confeti de antes, que TIENE que fallar ---')
    viejo = run(True)
    for b in viejo: print('  falla esperada:', b)

    if nuevo:
        print('\nRESULTADO: el nuevo no pasa'); sys.exit(1)
    if not viejo:
        print('\nRESULTADO: el control no fallo'); sys.exit(1)
    print('\nRESULTADO: OK (el nuevo pasa, el control falla)')
