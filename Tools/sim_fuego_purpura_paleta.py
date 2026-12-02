# -*- coding: utf-8 -*-
"""L2-21: el fuego purpura sale la mitad de seguido y es morado DE VERDAD.

EL PEDIDO

  - "Reduce a la mitad la probabilidad actual de que el esqueleto elija el
     ataque de fuego purpura. Ajusta solo el peso/chance de ese ataque (...)
     No reducir la probabilidad de las demas acciones ni cambiar el cooldown
     global, el alcance, el tamano 3x3, el dano, la duracion o la respuesta a
     flechas."
  - "Corrige la apariencia del campo purpura. El resultado actual se ve como
     el fuego rojo/naranja existente tenido o cubierto por una capa morada;
     eso no es lo solicitado. (...) los colores calientes rojos, naranjas y
     amarillos deben convertirse en una gama coherente de morados oscuros,
     violeta electrico y lavanda luminoso. No dibujar morado translucido
     encima de la llama roja, no dejar pixeles naranjas de la animacion base y
     no alterar la apariencia del fuego normal."

LO QUE SE MIDE

  1. Cada cuanto sale el fuego, y cada cuanto salen los otros dos ataques.
  2. Los cuatro cuadros de la llama, pixel por pixel: cuantos quedan calidos,
     en que matiz cae cada uno, y si la silueta sigue siendo la misma.
  3. Que el fuego normal no se haya movido ni un pixel.

  Controles: la rotacion vieja de tres turnos (el fuego salia 1 de cada 3) y
  el tinte viejo (la llama naranja multiplicada por el morado), los dos
  pasados por LA MISMA medicion.

    python Tools/sim_fuego_purpura_paleta.py
"""
import colorsys
import io
import math
import os
import re

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


FACTORY = limpio(read('StormSpriteFactory.cs'))
FIRE = limpio(read('FirePatch.cs'))
SKEL = limpio(read('Skeleton.cs'))
PURPLE = limpio(read('SkeletonPurpleFire.cs'))

fallos = []
controles = []


def check(ok, msg):
    if not ok:
        fallos.append(msg)


def control(ok, msg):
    """OK = el control FALLA la medicion, que es su trabajo."""
    if ok:
        controles.append(msg)
    else:
        fallos.append('CONTROL SIN DIENTES: ' + msg)


def constante(src, nombre, tipo=float):
    m = re.search(r'\b' + nombre + r'\s*=\s*(-?[0-9.]+)f?', src)
    assert m, 'no esta ' + nombre
    return tipo(m.group(1))


# ======================================================================
# 1. CADA CUANTO SALE
# ======================================================================
print('--- la rotacion de ataques del Esqueleto ---')

m = re.search(r'AttackOrder\s*=\s*\{([^}]*)\}', SKEL)
assert m, 'no esta la tabla de turnos'
ORDEN = [int(x.strip()) for x in m.group(1).split(',') if x.strip()]

NOMBRES = {0: 'rueda de huesos', 1: 'descarga de calaveras', 2: 'fuego purpura'}
VIEJO = [0, 1, 2]              # la rotacion que habia: uno de cada tres


def reparto(orden):
    """Que fraccion de los disparos se lleva cada ataque."""
    return dict((k, orden.count(k) / float(len(orden))) for k in NOMBRES)


def separacion(orden, ataque):
    """Cuantos disparos pasan entre dos usos del mismo ataque."""
    donde = [i for i, a in enumerate(orden) if a == ataque]
    if len(donde) < 2:
        return len(orden)
    return min(b - a for a, b in zip(donde, donde[1:]))


ahora = reparto(ORDEN)
antes = reparto(VIEJO)

print('     vuelta de %d turnos: %s' % (len(ORDEN), ORDEN))
print('')
print('     %-24s %-12s %-12s' % ('ataque', 'antes', 'ahora'))
for k in sorted(NOMBRES):
    print('     %-24s 1 de %-8.1f 1 de %-8.1f' % (
        NOMBRES[k], 1 / antes[k], 1 / ahora[k] if ahora[k] else 0))

check(abs(ahora[2] - antes[2] / 2) < 1e-9,
      'el fuego sale 1 de cada %.2f y antes salia 1 de cada %.2f: el pedido '
      'dice "la mitad", o sea 1 de cada %.2f'
      % (1 / ahora[2], 1 / antes[2], 2 / antes[2]))
control(abs(antes[2] - antes[2] / 2) > 1e-9,
        'la rotacion vieja de tres turnos dejaba el fuego en 1 de cada 3, que '
        'es el doble de lo pedido')

for k in (0, 1):
    check(ahora[k] >= antes[k] - 1e-9,
          '%s bajo de 1 de cada %.1f a 1 de cada %.1f: el pedido dice que no '
          'se reduzca ninguna otra accion' % (NOMBRES[k], 1 / antes[k], 1 / ahora[k]))

print('')
print('     el sexto que suelta el fuego se lo queda la rueda (el ataque mas')
print('     barato) y las calaveras no se mueven de su 1 de cada 3   OK')

# Y el fuego no puede salir dos veces seguidas.
check(separacion(ORDEN, 2) >= 2,
      'dos campos de fuego pueden salir con %d disparo(s) de diferencia'
      % separacion(ORDEN, 2))
print('     entre dos campos de fuego pasan %d disparos' % separacion(ORDEN, 2))

# El reloj es UNO para los tres: nada de un intervalo propio para el fuego.
check('burstTimer = Random.Range(BurstIntervalRange.x, BurstIntervalRange.y);' in SKEL,
      'el intervalo entre ataques dejo de ser el mismo sorteo para los tres')
check(SKEL.count('turnIndex = (turnIndex + 1) % AttackOrder.Length;') == 1,
      'el turno avanza en mas de un lugar (o en ninguno): la vuelta no seria '
      'la tabla')
print('     un solo reloj y un solo avance de turno   OK')


# ======================================================================
# 2. LA PALETA, PIXEL POR PIXEL
# ======================================================================
print('')
print('--- los cuadros de la llama ---')

PATCH = 16


def color_de(src, nombre):
    m = re.search(r'\b' + nombre + r'\s*=\s*new Color\(([^)]*)\)', src)
    assert m, 'no esta el color ' + nombre
    return tuple(float(x.strip().rstrip('f')) for x in m.group(1).split(','))


EMBER = (color_de(FACTORY, 'EmberCore'), color_de(FACTORY, 'EmberMid'),
         color_de(FACTORY, 'EmberEdge'))
ARCANE = (color_de(FACTORY, 'ArcaneCore'), color_de(FACTORY, 'ArcaneMid'),
          color_de(FACTORY, 'ArcaneEdge'))
GLOW = color_de(FIRE, 'PurpleGlow')

print('     %-22s %-22s %s' % ('', 'fuego normal', 'fuego purpura'))
for i, nombre in enumerate(('punta', 'cuerpo', 'borde')):
    print('     %-22s %-22s %s' % (
        nombre,
        '(%.2f %.2f %.2f)' % EMBER[i],
        '(%.2f %.2f %.2f)' % ARCANE[i]))


def construir_llama(frame, core, mid, edge):
    """`StormSpriteFactory.BuildFlame`, mismo dibujo.

    Devuelve {(x, y): (r, g, b)} — lo que no esta en el dict es transparente.
    """
    tex = {}

    for y in range(1, 5):
        inset = y - 1
        for x in range(2 + inset, PATCH - 2 - inset):
            tex[(x, y)] = core if y <= 2 else mid

    base_heights = (7, 10, 8)
    columns = (4, 8, 11)

    for i in range(len(columns)):
        wobble = int(math.floor(math.sin((frame + i) * math.pi * 0.5) * 2.0 + 0.5))
        height = max(5, min(base_heights[i] + wobble, PATCH - 2))

        for y in range(3, height + 1):
            t = (y - 3.0) / max(1.0, height - 3.0)
            color = mid if t < 0.4 else edge

            for dx in (0, 1):
                if 0 <= columns[i] + dx < PATCH:
                    tex[(columns[i] + dx, y)] = color

        tex[(columns[i], height)] = core

    return tex


def multiplicar(tex, tinte):
    """Lo que hacia el renderer antes: el cuadro naranja por el morado."""
    return dict((p, (c[0] * tinte[0], c[1] * tinte[1], c[2] * tinte[2]))
                for p, c in tex.items())


def matiz(c):
    """Matiz en grados, o None si es un gris."""
    h, l, s = colorsys.rgb_to_hls(c[0], c[1], c[2])
    if s < 0.08:
        return None
    return h * 360.0


def calidos(tex):
    """Los pixeles que todavia se leen calientes.

    QUE CUENTA COMO CALIDO: el matiz en la franja roja-naranja-amarilla
    (0-70 grados), que es justo lo que el pedido manda convertir. Es una
    pregunta sobre el COLOR y no sobre el nombre de la constante, asi que la
    contesta igual un cuadro dibujado morado que uno naranja tenido.
    """
    return [p for p, c in tex.items()
            if matiz(c) is not None and (matiz(c) <= 70.0 or matiz(c) >= 330.0)]


FRAMES = range(4)
normales = [construir_llama(f, *EMBER) for f in FRAMES]
moradas = [construir_llama(f, *ARCANE) for f in FRAMES]
tenidas = [multiplicar(t, GLOW) for t in normales]      # el control

print('')
print('     %-30s %-14s %s' % ('version', 'px calidos', 'matices'))


def resumen(lote):
    cal = sum(len(calidos(t)) for t in lote)
    hs = sorted(set(round(matiz(c)) for t in lote for c in t.values()
                    if matiz(c) is not None))
    if not hs:
        return cal, 'sin matiz'
    return cal, '%d-%d' % (min(hs), max(hs))


for nombre, lote in (('fuego normal', normales),
                     ('purpura por tinte (antes)', tenidas),
                     ('purpura con su paleta (ahora)', moradas)):
    cal, hs = resumen(lote)
    print('     %-30s %-14d %s' % (nombre, cal, hs))

cal_ahora = sum(len(calidos(t)) for t in moradas)
cal_antes = sum(len(calidos(t)) for t in tenidas)

check(cal_ahora == 0,
      'quedan %d pixeles calidos en los cuatro cuadros morados: el pedido dice '
      '"no dejar pixeles naranjas de la animacion base"' % cal_ahora)
control(cal_antes > 0,
        'el tinte viejo dejaba %d pixeles calidos de %d: multiplicar no vuelve '
        'morado un pixel cuyo azul es 0.15'
        % (cal_antes, sum(len(t) for t in tenidas)))

# Y no alcanza con que no sean calidos: tienen que ser una GAMA, no tres
# colores sueltos. Mismo matiz, distinto brillo.
matices = [matiz(c) for c in ARCANE]
check(all(h is not None for h in matices)
      and max(matices) - min(matices) <= 20.0,
      'los tres morados no comparten matiz (%s): se leerian como tres colores '
      'sueltos y no como una gama' % matices)
check(all(240.0 <= h <= 300.0 for h in matices),
      'alguno de los tres no cae en la franja morada-violeta: %s' % matices)

brillos = [colorsys.rgb_to_hls(c[0], c[1], c[2])[1] for c in ARCANE]
check(brillos[0] > brillos[1] > brillos[2],
      'los tres morados no se escalonan en brillo (%s): la punta tiene que ser '
      'la mas luminosa y el borde el mas oscuro'
      % ['%.2f' % b for b in brillos])
print('')
print('     matiz %.0f-%.0f grados, brillo %.2f > %.2f > %.2f (punta, cuerpo, borde)   OK'
      % (min(matices), max(matices), brillos[0], brillos[1], brillos[2]))

# LA SILUETA ES LA MISMA. Es lo que garantiza que se use "la silueta,
# temporizacion y animacion de fuego ya existente como referencia".
distintas = [f for f in FRAMES
             if set(normales[f].keys()) != set(moradas[f].keys())]
check(not distintas,
      'los cuadros %s tienen otra silueta que los del fuego normal' % distintas)
print('     los cuatro cuadros dibujan la misma silueta que el fuego normal   OK')

# Y el escalonado interno tambien: donde el normal pone punta, el morado pone
# punta. Si no, la animacion se leeria distinta aunque los colores estuvieran
# bien.
def capa(tex, paleta):
    return dict((p, min(range(3), key=lambda i: sum(
        (c - paleta[i][j]) ** 2 for j, c in enumerate(col))))
        for p, col in tex.items())


mal = [f for f in FRAMES if capa(normales[f], EMBER) != capa(moradas[f], ARCANE)]
check(not mal,
      'en los cuadros %s el morado no reparte punta/cuerpo/borde como el '
      'fuego normal' % mal)
print('     y reparte punta, cuerpo y borde en los mismos pixeles   OK')


# ======================================================================
# 3. EL TINTE SE FUE, Y EL FUEGO NORMAL NO SE MOVIO
# ======================================================================
print('')
print('--- el renderer y el fuego de siempre ---')

check('renderer.color = Color.white;' in FIRE,
      'la llama sigue naciendo con un color encima en vez de en blanco')
check('spriteRenderer.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.25f, 1f, fade));' in FIRE,
      'el apagado del final sigue escribiendo un color y no solo el alfa')
check('private Sprite[] frames;' in FIRE,
      'la llama no guarda su propio juego de cuadros')
check('spriteRenderer.sprite = frames[frameIndex];' in FIRE,
      'la animacion sigue leyendo los cuadros naranjas fijos')
print('     la llama se dibuja en blanco y los colores viven en el cuadro   OK')

# Quien prende el fuego morado pasa SU paleta.
check('StormSpriteFactory.PurpleFlameFrames, FirePatch.PurpleGlow, true' in PURPLE,
      'el Esqueleto no le pasa los cuadros morados al campo')
check('art.sprite = StormSpriteFactory.PurpleFireball;' in PURPLE
      and 'art.color = Color.white;' in PURPLE,
      'la bola sigue siendo la naranja tenida')

# EL FUEGO NORMAL: su llamada corta pasa los cuadros de siempre, y los dos
# juegos salen del mismo constructor con distinta paleta.
check('maxDamage, sortingOrder, StormSpriteFactory.FlameFrames, EmberSpark, false' in FIRE,
      'la fabrica corta (la que usan la Tormenta y el asalto) dejo de pedir '
      'los cuadros del fuego normal')
check(FACTORY.count('BuildFlame(0, EmberCore, EmberMid, EmberEdge)') == 1
      and FACTORY.count('BuildFlame(0, ArcaneCore, ArcaneMid, ArcaneEdge)') == 1,
      'los dos juegos de cuadros no salen del mismo `BuildFlame`: manana uno '
      'cambiaria sin el otro')
check('BuildFlame(int frameIndex, Color core, Color mid, Color edge)' in FACTORY,
      '`BuildFlame` no recibe la paleta')

# Y la brasa que salta: naranja en el fuego normal, violeta en el morado.
check('EmberSpark = new Color(1f, 0.6f, 0.15f)' in FIRE,
      'la brasa del fuego normal cambio de color')
check('new Color(1f, 0.6f, 0.15f)' not in FIRE.replace(
      'EmberSpark = new Color(1f, 0.6f, 0.15f)', ''),
      'quedo una brasa naranja clavada: el fuego morado soltaria chispas '
      'naranjas')
print('     el fuego normal conserva sus cuadros y su brasa naranja   OK')

# Y lo de L2-02 sigue en pie.
for pieza, msg in (('DevoursLightArrows', 'la marca de comerse las flechas'),
                   ('PurpleBacklash', 'la explosion morada'),
                   ('RevertLightConversion', 'la reversion de aliados')):
    check(pieza in FIRE, '%s se perdio en el camino' % msg)
print('     y la mecanica de L2-02 sigue intacta   OK')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 2:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
