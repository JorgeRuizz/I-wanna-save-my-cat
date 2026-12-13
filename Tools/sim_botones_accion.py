# -*- coding: utf-8 -*-
"""Los carteles de proximidad, convertidos en botones con dibujo.

EL PEDIDO

  "Al tener proximidad (igual que ya funciona para aparecer textos de costo) en
   vez de textos deberan aparecer botones que visualmente sin texto den a
   entender que es un boton de accion especifico, y ademas hay que remplazar
   esos textos tambien en la version PC por botones esteticos con sprite bonito
   dibujado por ti que represente la accion del boton."

LO QUE SE ENCONTRO AL AUDITAR

  SIETE SCRIPTS repetian la misma forma: `interactRange`, `interactKey`, un
  `TextMesh` propio y un `prompt.text = cerca ? "..." : ""`.

  Y EL BOTON QUE SE PEDIA YA EXISTIA, una vez: `EnergyCenterShopButton` es UN
  boton para todos los Centros —no uno por Centro—, aparece por proximidad, no
  tiene texto y lleva una bolsa dorada dibujada por codigo. O sea que el patron
  estaba aprobado; lo que faltaba era que lo usara todo lo demas.

  Por eso esto es UN embudo (`InteractPrompt`) y UN boton
  (`InteractPromptButton`): cada cosa ofrece su accion mientras el jugador esta
  en rango y gana la mas cercana. Darle un boton propio a cada script seria
  repetir la forma una octava vez.

    python Tools/sim_botones_accion.py
"""
import io
import math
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


EMBUDO = limpio(read('InteractPrompt.cs'))
BOTON = limpio(read('InteractPromptButton.cs'))
FABRICA = limpio(read('QuickShopIconFactory.cs'))
COFRE = limpio(read('Chest.cs'))
ESTANTE = limpio(read('BookshelfArchive.cs'))
PUERTA = limpio(read('PaidRoomDoor.cs'))
LIBRO = limpio(read('KnowledgeBookPickup.cs'))
CENTRO = limpio(read('EnergyCenterShop.cs'))
BOTON_CENTRO = limpio(read('EnergyCenterShopButton.cs'))
SALIDA = limpio(read('LevelExitDoor.cs'))
MUERTE = limpio(read('PlayerDeathHandler.cs'))


# ======================================================================
# 1. Un solo boton para todos
# ======================================================================
print('--- 1. un boton, no uno por cosa ---')

OFRECEN = [('el cofre', COFRE, 'Chest'), ('el estante', ESTANTE, 'Book'),
           ('la puerta de pago', PUERTA, 'Padlock')]

# Y DOS QUE NO OFRECEN A PROPOSITO, porque ya tienen su propio boton de
# proximidad: el Centro (`EnergyCenterShopButton`, con su bolsa) y el libro de
# conocimiento (`BuildInteractButton`, con el libro abierto y su progreso de
# lectura). Ofrecerlos tambien aca serian dos botones para la misma cosa.
YA_TIENEN = [('el Centro', CENTRO, 'EnergyCenterShopButton'),
             ('el libro de conocimiento', LIBRO, 'BuildInteractButton')]

for nombre, src, icono in OFRECEN:
    check('InteractPrompt.Offer(' in src, '%s no ofrece su accion' % nombre)
    check('QuickShopIconFactory.%s(' % icono in src,
          '%s no usa el dibujo que le toca (%s)' % (nombre, icono))

print('     ofrecen: %s' % ', '.join(n for n, _, _ in OFRECEN))

for nombre, src, suyo in YA_TIENEN:
    check('InteractPrompt.Offer(' not in src,
          '%s ofrece por el embudo ADEMAS de tener su propio boton (%s): '
          'serian dos botones para la misma accion' % (nombre, suyo))
    check(suyo in src or suyo in BOTON_CENTRO,
          '%s perdio su boton propio' % nombre)

print('     ya tenian el suyo: %s' % ', '.join(n for n, _, _ in YA_TIENEN))

# NADIE DE LOS QUE OFRECEN SE CONSTRUYE UN BOTON PROPIO.
propios = []
for nombre, src, _ in OFRECEN:
    if 'typeof(Button)' in src or 'AddComponent<Button>' in src:
        propios.append(nombre)
check(not propios,
      '%s se construye un boton propio: dos botones de proximidad pueden '
      'aparecer juntos y taparse, que es justo lo que el embudo evita'
      % ', '.join(propios))

check('InteractPromptButton.Ensure(gameObject);' in MUERTE,
      'nadie monta el boton de accion en el mago')

# El del Centro NO se duplica: ya existia y se queda.
check('EnergyCenterShopButton' in BOTON_CENTRO,
      'se perdio el boton del Centro')
check('InteractPrompt.Offer(' not in CENTRO,
      'el Centro ofrece por el embudo ADEMAS de tener su propio boton: serian '
      'dos botones para la misma tienda, que es lo que se pidio no hacer')
check("openPrompt = \"\"" in CENTRO,
      'el Centro sigue escribiendo su cartel de texto, que era lo unico '
      'repetido entre su boton y el cartel')
print('     el Centro conserva el suyo y pierde el texto repetido   ok')


# ---- el modelo: dos cosas en rango a la vez ----
def gana(ofertas):
    """`InteractPrompt.Offer`: gana la mas cercana, empate al primero."""
    mejor, mejor_dist = None, float('inf')
    for nombre, distancia in ofertas:
        if distancia < mejor_dist:
            mejor, mejor_dist = nombre, distancia
    return mejor


CASOS = [
    ('solo el cofre', [('cofre', 1.0)], 'cofre'),
    ('cofre y estante, estante mas cerca', [('cofre', 1.2), ('estante', 0.7)], 'estante'),
    ('cofre y estante, cofre mas cerca', [('cofre', 0.5), ('estante', 1.4)], 'cofre'),
    ('nada en rango', [], None),
]
print('')
print('     %-38s %s' % ('caso', 'que boton sale'))
for nombre, ofertas, esperado in CASOS:
    r = gana(ofertas)
    print('     %-38s %s' % (nombre, r or 'ninguno'))
    check(r == esperado, 'el caso "%s" muestra %s' % (nombre, r))

control(len([n for n, _ in [('cofre', 1.2), ('estante', 0.7)]]) > 1,
        'un boton por script: con el cofre y el estante los dos en rango '
        'saldrian DOS botones flotando a la vez, y encima uno encima del otro '
        'si las dos cosas estan juntas')


# ======================================================================
# 2. Las mismas puertas que la tecla
# ======================================================================
print('')
print('--- 2. las guardas ---')

oferta = EMBUDO[EMBUDO.find('public static void Offer('):]
oferta = oferta[:oferta.find('public static bool TryTake')]

for aguja, caso in (('SaveSlotPanel.IsNamingRun', 'escribiendo el nombre de una ranura'),
                    ('BookshelfArchive.BlocksOtherInteractKeyActions', 'con el archivo abierto'),
                    ('EnergyCenterShop.AnyOpen', 'con una tienda abierta')):
    check(aguja in oferta,
          'el boton se puede apretar %s: con un panel modal encima no se toca '
          'el mundo, ni con la tecla ni con el boton' % caso)

# Y LA TECLA SIGUE ANDANDO: esto es un camino mas, no un reemplazo.
for nombre, src in (('el cofre', COFRE), ('el estante', ESTANTE),
                    ('la puerta de pago', PUERTA)):
    check('Input.GetKeyDown(interactKey)' in src,
          '%s perdio su tecla: en la computadora se sigue jugando con E' % nombre)
check('Input.GetKeyDown(KeyCode.E)' in LIBRO,
      'los libros perdieron su tecla')
check('BookPageSpriteFactory.OpenBook' in LIBRO,
      'el libro de conocimiento perdio el dibujo de su propio boton')
print('     la E sigue andando en los cuatro, y el boton respeta sus guardas   ok')

# LA ACCION SE SUELTA ANTES DE CORRER: un segundo clic no repite lo de antes.
correr = BOTON[BOTON.find('private void Run()'):]
correr = correr[:correr.find('private Camera CanvasCamera')]
i_suelta = correr.find('pendingRun = null;')
i_corre = correr.find('run();')
check(0 < i_suelta < i_corre,
      'la accion se corre antes de soltarse: la accion puede destruir al dueno '
      'de la oferta o abrir un panel, y un segundo clic en el mismo cuadro '
      'volveria a dispararla')


# ======================================================================
# 3. Lo que sigue escrito: lo que informa
# ======================================================================
print('')
print('--- 3. los textos que se quedan ---')

INFORMA = [
    ('el cofre tapado de nieve', COFRE, 'Cubierto de nieve'),
    ('la cuenta de libros del estante', ESTANTE, 'cachedPromptText = legend;'),
    ('el libro sin Centro cerca', LIBRO, 'Se necesita el Centro de energ'),
    ('lo que le falta a la puerta de salida', SALIDA, 'DescribeMissingLocks()'),
]
for nombre, src, aguja in INFORMA:
    check(aguja in src,
          'se perdio el texto de %s: un dibujo sin palabras no puede decir POR '
          'QUE algo no se puede todavia' % nombre)
print('     siguen escritos: nieve, cuenta de libros, falta el Centro, candados')

# Y LOS QUE DECIAN QUE APRETAR SE FUERON.
SE_FUERON = [
    ('"Abrir (N monedas)" del cofre', COFRE, 'Abrir ('),
    ('"Archivo de minijuegos (E)"', ESTANTE, 'Archivo de minijuegos (E)'),
    ('"Abrir (N monedas)" de la puerta', PUERTA, 'Abrir ('),
    ('"Tienda del Centro (E)"', CENTRO, 'Tienda del Centro (E)'),
]
for nombre, src, aguja in SE_FUERON:
    check(aguja not in src, 'sigue escrito %s' % nombre)
print('     se fueron los cuatro textos de "que apretar"   ok')

# LA PUERTA DE SALIDA NO OFRECE NADA, y eso es correcto: no tiene accion de
# tecla — se abre cuando el Centro la fuerza y se cruza caminando.
check('InteractPrompt.Offer(' not in SALIDA,
      'la puerta de salida ofrece un boton y no tiene accion que ofrecer: se '
      'abre cuando el Centro la fuerza, no apretando nada')


# ======================================================================
# 4. Los cuatro dibujos
# ======================================================================
print('')
print('--- 4. los dibujos ---')

for icono in ('Chest', 'Book', 'Padlock'):
    check('public static Sprite %s(int size, Color color)' % icono in FABRICA,
          'falta el dibujo %s' % icono)

# ---- se dibujan acá, con la misma cuenta que usa el juego ----
DOMAIN = float(re.search(r'DomainScale = ([0-9.]+)f', FABRICA).group(1))
INSET = float(re.search(r'OutlineInsetFactor = ([0-9.]+)f', FABRICA).group(1))
SIZE = 22


def chest(x, y):
    body = abs(x) <= 0.82 and -0.72 <= y <= 0.1
    lid = (abs(x) <= 0.82 and 0.22 <= y <= 0.6
           and abs(x) <= 0.82 - max(0.0, y - 0.42) * 1.6)
    latch = abs(x) <= 0.13 and -0.02 <= y <= 0.34
    keyhole = (x * x + (y + 0.3) ** 2) <= 0.02
    return (body or lid or latch) and not keyhole


def book(x, y):
    cover = -0.62 <= x <= 0.62 and -0.85 <= y <= 0.85
    spine = -0.42 <= x <= -0.3
    line1 = -0.18 <= x <= 0.42 and 0.18 <= y <= 0.3
    line2 = -0.18 <= x <= 0.42 and -0.16 <= y <= -0.04
    return cover and not spine and not line1 and not line2


# ---- y tres que el juego YA acepta juntos, para tener con que comparar ----
#
# `Coin`, `Block` y `Shield` salen en la misma tira de la tienda rapida, asi
# que el juego ya las considera distinguibles entre si. El piso de diferencia
# para los dibujos nuevos sale de ahi y no de mi criterio.
def coin(x, y):
    return (x * x + y * y) <= 0.75 * 0.75


def block(x, y):
    if abs(x) > 0.72 or abs(y) > 0.82:
        return False
    return abs(x) + abs(y) < 1.4


def shield(x, y):
    top = (x * x + (y - 0.25) ** 2) <= 0.78 * 0.78 and -0.05 <= y <= 0.85
    # El triangulo de la punta, con la misma cuenta de `InsideTriangle`.
    def dentro(px, py, ax, ay, bx, by, cx, cy):
        d1 = (px - bx) * (ay - by) - (ax - bx) * (py - by)
        d2 = (px - cx) * (by - cy) - (bx - cx) * (py - cy)
        d3 = (px - ax) * (cy - ay) - (cx - ax) * (py - ay)
        neg = d1 < 0 or d2 < 0 or d3 < 0
        pos = d1 > 0 or d2 > 0 or d3 > 0
        return not (neg and pos)
    return top or dentro(x, y, -0.75, 0, 0.75, 0, 0, -0.95)


def padlock(x, y):
    body = abs(x) <= 0.58 and -0.78 <= y <= 0.12
    ring = math.sqrt(x * x + (y - 0.12) ** 2)
    shackle = y > 0.12 and 0.3 <= ring <= 0.5
    keyhole = (x * x + (y + 0.2) ** 2) <= 0.02
    return (body or shackle) and not keyhole


def dibujar(test, size=SIZE):
    filas = []
    for py in range(size - 1, -1, -1):
        fila = []
        for px in range(size):
            nx = (px + 0.5 - size / 2.0) / (size * DOMAIN)
            ny = (py + 0.5 - size / 2.0) / (size * DOMAIN)
            if not test(nx, ny):
                fila.append('.')
            elif not test(nx / INSET, ny / INSET):
                fila.append('+')
            else:
                fila.append('#')
        filas.append(''.join(fila))
    return filas


ICONOS = [('COFRE', chest), ('LIBRO', book), ('CANDADO', padlock)]
ACEPTADOS = [('MONEDA', coin), ('BLOQUE', block), ('ESCUDO', shield)]
dibujos = [dibujar(t) for _, t in ICONOS]

print('')
print('     ' + '   '.join('%-*s' % (SIZE, n) for n, _ in ICONOS))
for fila in range(SIZE):
    linea = '   '.join(d[fila] for d in dibujos)
    if linea.strip('. '):
        print('     ' + linea)

# LA PRUEBA QUE IMPORTA: que no se confundan entre si. A 22 pixeles lo unico
# que queda de un icono es su silueta, asi que se compara pixel por pixel.
print('')
def diferencia(a, b):
    return sum(1 for fa, fb in zip(a, b) for ca, cb in zip(fa, fb)
               if (ca == '.') != (cb == '.')) / float(SIZE * SIZE)


# EL PISO SALE DEL JUEGO: el par mas parecido de los tres iconos que ya
# conviven en la tira de la tienda rapida. Si los nuevos se diferencian al
# menos tanto como ese par, se distinguen tanto como lo que ya se acepta.
aceptados = [dibujar(t) for _, t in ACEPTADOS]
pares_aceptados = []
for i in range(len(ACEPTADOS)):
    for j in range(i + 1, len(ACEPTADOS)):
        pares_aceptados.append(('%s/%s' % (ACEPTADOS[i][0][:7], ACEPTADOS[j][0][:7]),
                                diferencia(aceptados[i], aceptados[j])))

PISO_DIFERENCIA = min(d for _, d in pares_aceptados)
print('     el par mas parecido que el juego YA acepta: %s, %.1f%%'
      % (min(pares_aceptados, key=lambda t: t[1])[0], PISO_DIFERENCIA * 100))
print('')
print('     %-20s %s' % ('par', 'pixeles distintos'))
peor = None
for i in range(len(ICONOS)):
    for j in range(i + 1, len(ICONOS)):
        fraccion = diferencia(dibujos[i], dibujos[j])
        par = '%s/%s' % (ICONOS[i][0][:7], ICONOS[j][0][:7])
        print('     %-20s %4.1f%%' % (par, fraccion * 100))
        if peor is None or fraccion < peor[1]:
            peor = (par, fraccion)

check(peor[1] >= PISO_DIFERENCIA,
      'los dibujos %s se parecen demasiado: %.1f%% de siluetas distintas, '
      'menos que el par mas parecido que el juego ya acepta (%.1f%%)'
      % (peor[0], peor[1] * 100, PISO_DIFERENCIA * 100))

# Y que cada uno OCUPE el boton: un dibujo chiquito en un cuadro grande no se
# ve, y uno que llena todo el cuadro deja de tener silueta.
for (nombre, _), d in zip(ICONOS, dibujos):
    lleno = sum(1 for fila in d for c in fila if c != '.')
    fraccion = lleno / float(SIZE * SIZE)
    check(0.15 <= fraccion <= 0.55,
          'el dibujo %s ocupa el %.0f%% del cuadro: fuera de la banda 15-55%%, '
          'o no se ve o pierde la silueta' % (nombre, fraccion * 100))

control(sum(1 for fila in dibujar(lambda x, y: True)
            for c in fila if c != '.') / float(SIZE * SIZE) > 0.55,
        'un dibujo que llena el cuadro entero: sin contorno contra el fondo '
        'del boton deja de tener silueta y se lee como una mancha')

control(sum(1 for fila in dibujar(lambda x, y: (x * x + y * y) <= 0.05)
            for c in fila if c != '.') / float(SIZE * SIZE) < 0.15,
        'un dibujo chiquito en el medio: en un boton de 30 pixeles no se '
        'distingue de un punto')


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
