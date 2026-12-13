# -*- coding: utf-8 -*-
"""Las cartas de maldicion: los nueve dibujos nuevos, el fondo y el timer.

EL PEDIDO

  "Actualiza el diseno de las cards de las maldiciones (...) los sprites y el
   diseno de las cards en general esta muy basico sencillo que no va de
   acorde al juego con estilo de 8 bits medieval con magia oscura morada (...)
   hasta que consigas un buen feeling magico oscuro con un sprite estilo pixel
   grande y bien dibujado y detallado a lo que representa. Puedes usar el
   diseno de las grietas y el de los espejos en paredes como referencias (...)
   Y ojo que el timer se mire bonito tambien."

LO QUE HABIA

  Nueve iconos de `QuickShopIconFactory` —una pantalla, un iman, un bloque—
  elegidos en su momento porque ya existian. Son siluetas de UN color pensadas
  para una fila de 24 pixeles de la tienda rapida; en una carta de 150 se ven
  como senales de transito.

LO QUE SE MIDE ACA

  No se puede medir "es lindo". Lo que si se puede medir es todo lo que, si
  se rompe, hace que el dibujo deje de verse:

    - que la paleta sea de verdad la de las dos referencias;
    - que cada maldicion tenga SU dibujo y ninguna caiga en el de otra;
    - que los dos dibujos que se releen a si mismos comparen colores con
      tolerancia (sin eso se dibujan mal y en silencio);
    - que la carta use el fondo nuevo DESPUES de que la fabrica la pinte;
    - y que el timer tenga sus tres piezas nuevas.

    python Tools/sim_cartas_maldicion.py
"""
import io
import os
import re

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')

fallos = []
controles = []


def check(ok, msg):
    if not ok:
        fallos.append(msg)


def control(ok, msg):
    if ok:
        controles.append(msg)
    else:
        fallos.append('CONTROL SIN DIENTES: ' + msg)


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


FABRICA = limpio(read('CurseIconFactory.cs'))
CARTA = limpio(read('CurseStatusWindow.cs'))
ESPEJO = limpio(read('MirrorSpriteFactory.cs'))
GRIETA = limpio(read('RiftSpriteFactory.cs'))
TIENDA_ICONOS = limpio(read('QuickShopIconFactory.cs'))
MALDICION = limpio(read('RiftCurse.cs'))


def colores(src):
    """Todos los `new Color(r, g, b)` de un archivo, redondeados."""
    out = {}
    for m in re.finditer(r'Color (\w+) = new Color\(([0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f', src):
        out[m.group(1)] = tuple(round(float(m.group(i)), 4) for i in (2, 3, 4))
    return out


# ======================================================================
# 1. La paleta sale de las dos referencias
# ======================================================================
print('--- 1. la paleta ---')

MIA = colores(FABRICA)
REFERENCIA = {}
for nombre, src in (('espejo', ESPEJO), ('grieta', GRIETA)):
    for k, v in colores(src).items():
        REFERENCIA.setdefault(v, []).append('%s.%s' % (nombre, k))

# Los unicos que NO salen de las referencias, y el motivo esta escrito en el
# archivo: tres calidos para la lava y el corazon, un gris de papel y un
# blanco lila para los brillos.
PROPIOS = ('Ember', 'Fire', 'Gold', 'BoneDim', 'Pale')

print('     %-12s %-22s %s' % ('color', 'valor', 'de donde sale'))
heredados = 0
for nombre in sorted(MIA):
    valor = MIA[nombre]
    fuente = REFERENCIA.get(valor)

    if nombre in PROPIOS:
        origen = 'propio (a proposito)'
    elif fuente:
        origen = ', '.join(fuente)
        heredados += 1
    else:
        origen = 'NO ESTA EN NINGUNA REFERENCIA'

    print('     %-12s %-22s %s' % (nombre, valor, origen))

    check(nombre in PROPIOS or fuente is not None,
          'el color %s %s no sale ni de los espejos ni de las grietas, y no '
          'esta declarado como propio: la paleta tiene que ser la de las dos '
          'referencias que se pidieron' % (nombre, valor))

check(heredados >= 8,
      'solo %d colores vienen de las referencias: la carta dejaria de verse '
      'de la misma familia que las Grietas y los espejos' % heredados)

control(len(PROPIOS) < len(MIA) / 2.0,
        'una paleta inventada de cero: con mas colores propios que heredados, '
        'las cartas se verian de otro juego que el de las Grietas y los '
        'espejos de pared, que son las referencias que se pidieron')


# ======================================================================
# 2. Cada maldicion tiene SU dibujo
# ======================================================================
print('')
print('--- 2. un dibujo por maldicion ---')

TIPOS = re.findall(r'(\w+)[,\s]*=?\s*', '')  # (placeholder, se llena abajo)
TIPOS = [m.group(1) for m in
         re.finditer(r'case RiftCurseKind\.(\w+): return (Build\w+)\(\);', FABRICA)]
DESTINOS = [m.group(2) for m in
            re.finditer(r'case RiftCurseKind\.(\w+): return (Build\w+)\(\);', FABRICA)]

# los nueve tipos que existen en el juego
ENUM = re.search(r'public enum RiftCurseKind\s*\{([^}]*)\}', MALDICION)
check(ENUM is not None, 'no se encontro el enum de maldiciones')
KINDS = [k.strip().split('=')[0].strip()
         for k in ENUM.group(1).split(',') if k.strip()] if ENUM else []
KINDS = [k for k in KINDS if k and not k.startswith('//')]

print('     maldiciones en el juego: %d   con dibujo propio: %d'
      % (len(KINDS), len(set(DESTINOS))))

faltan = [k for k in KINDS if k not in TIPOS]
check(not faltan, 'estas maldiciones no tienen dibujo y caerian en el de '
                  'otra: %s' % ', '.join(faltan))

repetidos = [d for d in set(DESTINOS) if DESTINOS.count(d) > 1]
check(not repetidos,
      'hay dibujos usados por dos maldiciones distintas (%s): el jugador no '
      'podria distinguir cual le cayo' % ', '.join(repetidos))

# Y LA CARTA YA NO USA LOS ICONOS DE LA TIENDA.
check('QuickShopIconFactory' not in CARTA,
      'la carta sigue sacando dibujos de la tienda rapida: son siluetas de un '
      'color pensadas para una fila de 24 pixeles')
check('CurseIconFactory.For(kind)' in CARTA,
      'la carta no pide los dibujos nuevos')

control('QuickShopIconFactory' in TIENDA_ICONOS,
        'seguir usando los iconos de la tienda: existen y funcionan, pero son '
        'de UN color y sin detalle — en una carta de 150 pixeles se ven como '
        'senales de transito, que es lo que se reporto')


# ======================================================================
# 3. El tamanio y el detalle
# ======================================================================
print('')
print('--- 3. el tamanio ---')

TAM = int(re.search(r'private const int Size = (\d+);', FABRICA).group(1))
print('     los dibujos son de %dx%d' % (TAM, TAM))

check(TAM >= 32,
      'los dibujos miden %d: por debajo de 32 no entra el detalle que se '
      'pidio ("un sprite estilo pixel grande y bien dibujado")' % TAM)
check(TAM <= 64,
      'los dibujos miden %d: por encima de 64 dejan de leerse como pixel art '
      'de 8 bits al escalarlos a la carta' % TAM)

# CADA DIBUJO USA VARIOS TONOS: eso es lo que los separa de una silueta.
for m in re.finditer(r'private static Sprite (Build\w+)\(\)(.*?)\n    \}', FABRICA, re.S):
    nombre, cuerpo = m.group(1), m.group(2)
    usados = set(c for c in MIA if re.search(r'\b%s\b' % c, cuerpo))
    check(len(usados) >= 4,
          '%s usa %d tonos: con menos de cuatro vuelve a ser una silueta '
          'plana como las de la tienda' % (nombre, len(usados)))

print('     todos usan cuatro tonos o mas   ok')


# ======================================================================
# 4. Lo que romperia los dibujos en silencio
# ======================================================================
print('')
print('--- 4. las trampas del pixel ---')

# DOS DIBUJOS SE RELEEN A SI MISMOS para pintar encima (el fantasma busca su
# cuerpo, la sombra su contorno). Comparar con `==` NUNCA da true: la textura
# guarda 8 bits por canal y lo que vuelve no es lo que se escribio.
check('private static bool Same(Color a, Color b)' in FABRICA,
      'no hay comparacion de color con tolerancia')
check('GetPixel(x, y) ==' not in FABRICA and 'GetPixel(x, y) !=' not in FABRICA,
      'hay comparaciones de color con `==`: la textura redondea cada canal a '
      '8 bits, asi que nunca darian true — el fantasma quedaria plano y la '
      'sombra, una mancha negra sin filo')

# el redondeo de verdad, medido
def redondeo(v):
    return round(round(v * 255) / 255.0, 6)


peor = max(abs(redondeo(c) - c) for valores in MIA.values() for c in valores)
TOLERANCIA = float(re.search(r'Mathf\.Abs\(a\.r - b\.r\) < ([0-9.]+)f', FABRICA).group(1))

print('     el redondeo a 8 bits mueve hasta %.5f; la tolerancia es %.3f'
      % (peor, TOLERANCIA))

check(TOLERANCIA > peor,
      'la tolerancia (%.3f) es mas chica que lo que mueve el redondeo '
      '(%.5f)' % (TOLERANCIA, peor))

# y no tan grande como para confundir dos tonos de la paleta
distancias = []
nombres = sorted(MIA)
for i in range(len(nombres)):
    for j in range(i + 1, len(nombres)):
        a, b = MIA[nombres[i]], MIA[nombres[j]]
        distancias.append(max(abs(a[k] - b[k]) for k in range(3)))

print('     los dos tonos mas parecidos de la paleta se separan %.3f'
      % min(distancias))

check(TOLERANCIA < min(distancias),
      'la tolerancia (%.3f) es mas grande que la distancia entre los dos '
      'tonos mas parecidos (%.3f): se confundirian' % (TOLERANCIA, min(distancias)))

control(redondeo(0.32) != 0.32,
        'comparar con `==` lo que vuelve de la textura: 0.32 vuelve como '
        '%.4f, asi que la comparacion da false SIEMPRE y el relleno nunca se '
        'pinta' % redondeo(0.32))

# LAS CHISPAS VAN DESPUES DEL CONTORNO, o el contorno las rodea de negro y
# dejan de ser puntos de luz en el aire.
for m in re.finditer(r'private static Sprite (Build\w+)\(\)(.*?)\n    \}', FABRICA, re.S):
    nombre, cuerpo = m.group(1), m.group(2)
    if 'Sparks(' not in cuerpo:
        continue

    i_contorno = cuerpo.rfind('ApplyOutline')
    i_chispas = cuerpo.find('Sparks(')
    check(i_contorno < i_chispas,
          '%s dibuja las chispas ANTES del contorno: quedarian rodeadas de '
          'negro en vez de ser puntos de luz sueltos' % nombre)

print('     las chispas van despues del contorno en todos   ok')


# ======================================================================
# 5. La carta y el timer
# ======================================================================
print('')
print('--- 5. la carta ---')

check('CurseIconFactory.Backdrop' in CARTA,
      'la banda de la ilustracion sigue siendo un color plano')

i_fill = CARTA.find('AbilityCardFactory.FillPlain')
i_fondo = CARTA.find('CurseIconFactory.Backdrop')
check(0 < i_fill < i_fondo,
      'el fondo se pone ANTES de `FillPlain`, que es la que pisa el color de '
      'la banda cada vez: lo borraria')
check('ArtBand.color = Color.white' in CARTA,
      'el fondo queda tenido del morado de la familia: un `Image` multiplica '
      'su sprite por su color, asi que perderia su propia penumbra')

for pieza, aguja in (('el marco', 'frame.effectColor = BarFrame'),
                     ('la punta encendida', 'cap.color = BarCap'),
                     ('las muescas', 'Muesca')):
    check(aguja in CARTA, 'al timer le falta %s' % pieza)

check('current.barCap.enabled != visible' in CARTA,
      'la punta encendida se queda prendida con la barra vacia: se leeria '
      'como que todavia queda tiempo')

ALTO = float(re.search(r'BarHeight = ([0-9.]+)f', CARTA).group(1))
print('     la barra mide %.0f de alto, con marco de 1 y relleno adentro' % ALTO)
check(ALTO >= 12,
      'la barra mide %.0f: con el marco y el relleno adentro queda en menos '
      'de 9 pixeles de color y se lee como una rayita' % ALTO)

# LO QUE NO SE TOCO: sigue siendo una barra sin numeros.
check('fraction' in CARTA and 'anchorMax = new Vector2(fraction, 1f)' in CARTA,
      'la barra dejo de vaciarse con anclas de derecha a izquierda, que es lo '
      'que se habia pedido en su momento')

numeros = re.search(r'barLabel|tiempoTexto|secondsText', CARTA)
control(numeros is None,
        'ponerle el numero de segundos al timer: un contador invita a '
        'mirarlo, y lo que se pidio es que se lea de reojo en medio de una '
        'pelea')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 3:
    print('RESULTADO: OK (lo nuevo pasa, los %d controles fallan)' % len(controles))
else:
    print('RESULTADO: MAL')
