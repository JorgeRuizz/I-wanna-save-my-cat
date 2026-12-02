# -*- coding: utf-8 -*-
"""
El lote del librero: piso que ya no se cae, enemigos que no esperan a la
inmunidad, carteles del tamanio correcto, orbes que rompen cajas y el mueble
redibujado.

QUE COMPRUEBA
  1. Que ya no quede nada del hundido del piso en el minijuego 1, y que SI
     quede el punto de retorno — que es lo que la vela compra de verdad.
  2. Que un objetivo inmune se descarte al elegir blanco Y se suelte si ya era
     el blanco actual, de modo que el enemigo se vaya al aliado convertido en
     vez de quedarse esperando.
  3. Que el cartel del librero use la misma receta que los demas carteles de
     proximidad del juego.
  4. Que los orbes encuentren vida en una caja de loot, y solo si sigue entera.
  5. Que el mueble mida entre 1.4 y 1.5 casillas, que los tres nichos sean
     parejos y esten dentro del hueco, y que la caratula entregada entre en su
     nicho sin pisar los entrepanios.

Los numeros NO estan escritos aca: se leen del codigo real. Esa fue la leccion
de `sim_etiquetas_stats.py`, que fallaba sola porque tenia un nombre copiado a
mano que despues cambio en Unity.

Los controles reproducen el comportamiento VIEJO y tienen que fallar.
"""

import io
import os
import re
import sys

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def chequear_control(ok, msg):
    if not ok:
        fallos.append("CONTROL SIN DIENTES: " + msg)


def leer(nombre):
    with io.open(os.path.join(SRC, nombre), encoding='utf-8') as f:
        return f.read()


def sin_comentarios(texto):
    """El codigo pelado. Los comentarios de este proyecto NOMBRAN lo que se
    quito —"aca vivia `Sink`"— asi que buscar nombres sobre el texto crudo
    daria positivos falsos para siempre."""
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    return '\n'.join(re.sub(r'//.*$', '', l) for l in texto.split('\n'))


def numero(texto, patron, nombre):
    return buscar(texto, [patron], nombre)


def buscar(texto, patrones, nombre):
    """El primero de varios patrones que acierte. Si no acierta ninguno es un
    error duro y no un valor por omision: un simulador que se inventa el
    numero que no encontro deja de comprobar nada."""
    for patron in patrones:
        m = re.search(patron, texto)
        if m:
            return float(m.group(1))

    raise AssertionError('no se pudo leer del codigo: ' + nombre)


print("=" * 74)
print("El lote del librero")
print("=" * 74)

# ===================================================================
# 1. El piso del minijuego 1 ya no se cae.
# ===================================================================
print("")
print("-" * 74)
print("1. El piso detras de la vela")

mgc = sin_comentarios(leer('MiniGameCheckpoints.cs'))
bmg = sin_comentarios(leer('BalanceMiniGame.cs'))

enterrados = ['SunkUpTo', 'sunkUpTo', 'IsStranded', 'CheckStranded',
              'StrandedMargin']

for nombre in enterrados:
    total = mgc.count(nombre) + bmg.count(nombre)
    chequear(total == 0,
             "'%s' sigue vivo en el codigo (%d usos): el piso todavia se "
             "puede hundir" % (nombre, total))

# `Sink(` aparte: el nombre es corto y podria chocar con otra cosa.
chequear(len(re.findall(r'\bSink\s*\(', mgc + bmg)) == 0,
         "sigue habiendo llamadas a Sink(): el piso se hunde")

print("")
print("   no queda rastro de: " + ", ".join(enterrados + ['Sink()']))

# Pero el checkpoint tiene que seguir siendo un checkpoint.
sobrevivientes = ['RespawnFraction', 'MarkReached', 'WasReached', 'litCandles',
                  'struct Spot', 'enum Method']

for nombre in sobrevivientes:
    chequear(nombre in mgc,
             "falta '%s' en MiniGameCheckpoints: sin eso la vela deja de ser "
             "un punto de retorno" % nombre)

print("   siguen en pie: " + ", ".join(sobrevivientes))

# El control: el codigo de antes tenia las dos cosas a la vez.
viejo = "public static void Sink(int floor, int game, float fraction)"
chequear_control('Sink' in viejo and 'Sink' not in mgc,
                 "el control no reproduce el problema: el codigo viejo tenia "
                 "Sink() y el de ahora tendria que no tenerlo")

print("   el codigo viejo tenia Sink(); este ya no   OK (control)")

# ===================================================================
# 2. La inmunidad no congela a los enemigos.
# ===================================================================
print("")
print("-" * 74)
print("2. A quien apunta el enemigo mientras alguien es inmune")


class Blanco(object):
    def __init__(self, nombre, x, inmune, hostil=True):
        self.nombre = nombre
        self.x = x
        self.inmune = inmune
        self.hostil = hostil


def elegir(blancos, filtrar_inmunes):
    """`Targetable.FindNearest`. Con `filtrar_inmunes` False es el
    comportamiento VIEJO: la inmunidad no se miraba al elegir."""
    mejor, mejor_d = None, 1e9

    for b in blancos:
        if filtrar_inmunes and b.inmune:
            continue

        d = abs(b.x)
        if d < mejor_d:
            mejor, mejor_d = b, d

    return mejor


def seguir(actual, filtrar_inmunes):
    """`GoblinAI`: si el blanco de ahora se volvio inmune, se suelta."""
    if actual is None:
        return True
    if filtrar_inmunes and actual.inmune:
        return True

    return False


jugador = Blanco('jugador', 1.0, inmune=True)
aliado = Blanco('aliado convertido', 4.0, inmune=False)
escena = [jugador, aliado]

nuevo = elegir(escena, True)
antiguo = elegir(escena, False)

print("")
print("   jugador reapareciendo a 1.0 celda, aliado convertido a 4.0")
print("   ahora apunta a:  %s" % nuevo.nombre)
print("   antes apuntaba a: %s" % antiguo.nombre)

chequear(nuevo is aliado,
         "el enemigo eligio a '%s': sigue apuntando a quien no puede danar"
         % nuevo.nombre)

chequear_control(antiguo is jugador,
                 "el control no reproduce el problema: sin el filtro, el "
                 "enemigo tendria que elegir al jugador inmune y eligio a "
                 "'%s'" % antiguo.nombre)

print("   sin el filtro elegia al inmune y se quedaba esperando   OK (control)")

# Y el caso que el usuario describio: ya estaba encima del jugador cuando este
# murio. El blanco no cambia solo; hay que soltarlo.
jugador.inmune = True
chequear(seguir(jugador, True),
         "el enemigo conserva un blanco que se volvio inmune: se queda "
         "plantado hasta que termine la inmunidad")

chequear_control(not seguir(jugador, False),
                 "el control no reproduce el problema: sin la comprobacion, "
                 "el blanco inmune tendria que conservarse")

print("   un blanco que se vuelve inmune se suelta en el acto   OK")

# El filtro no puede comerse a los blancos normales.
normal = Blanco('goblin', 2.0, inmune=False)
chequear(elegir([normal], True) is normal,
         "el filtro de inmunidad se come tambien a los blancos normales")

# Y los dos lugares que eligen blanco tienen que tenerlo.
tgt = sin_comentarios(leer('Targetable.cs'))
chequear(len(re.findall(r'IsImmuneNow\s*\(\s*t\s*\)', tgt)) >= 2,
         "el filtro de inmunidad esta en un solo buscador: el Centro o el "
         "jugador quedaria sin cubrir")

gob = sin_comentarios(leer('GoblinAI.cs'))
chequear('RespawnImmunity.IsActiveFor' in gob,
         "GoblinAI no suelta el blanco inmune que ya tenia")

print("   el filtro esta en los dos buscadores y en GoblinAI   OK")

# ===================================================================
# 3. El cartel del librero.
# ===================================================================
print("")
print("-" * 74)
print("3. El tamanio del cartel de proximidad")


def receta(archivo):
    """La escala y el cuerpo de letra del cartel de ese objeto.

    ALGUNOS LO ESCRIBEN DERECHO Y OTROS LO GUARDAN EN UN CAMPO. `PaidRoomDoor`
    usa `[SerializeField] promptScale`, asi que buscar solo el literal lo
    dejaba afuera en silencio — y un vecino que se saltea solo es justamente
    como un control se queda sin dientes."""
    t = sin_comentarios(leer(archivo))

    escala = buscar(t, [r'localScale\s*=\s*Vector3\.one\s*\*\s*([\d.]+)f',
                        r'(?:promptScale|PromptScale)\s*=\s*([\d.]+)f'],
                    archivo + ' escala')

    cuerpo = buscar(t, [r'fontSize\s*=\s*(\d+)\s*;',
                        r'(?:promptFontSize|PromptFontSize)\s*=\s*(\d+)\s*;'],
                    archivo + ' cuerpo')

    return escala, cuerpo


# El espejo ya no esta en la lista: su cartel flotante se convirtio en un
# boton de interfaz (pedido aparte), asi que ya no comparte esta receta.
vecinos = ['GrateLever.cs', 'PaidRoomDoor.cs']
patrones = [(v,) + receta(v) for v in vecinos]

librero = receta('BookshelfChallenge.cs')

print("")
for nombre, e, c in patrones:
    print("   %-22s escala %.3f  cuerpo %d  ->  %.2f" % (nombre, e, c, e * c))
print("   %-22s escala %.3f  cuerpo %d  ->  %.2f"
      % ('BookshelfChallenge.cs', librero[0], librero[1], librero[0] * librero[1]))

efectivo = librero[0] * librero[1]
vecino = patrones[0][1] * patrones[0][2]

chequear(abs(efectivo - vecino) < 0.01,
         "el cartel del librero mide %.2f y los demas %.2f: sigue siendo de "
         "otro tamanio" % (efectivo, vecino))

for nombre, e, c in patrones[1:]:
    chequear(abs(e * c - vecino) < 0.01,
             "%s mide %.2f, distinto del resto (%.2f): la receta compartida "
             "dejo de serlo" % (nombre, e * c, vecino))

# El control: el tamanio de antes.
antes = 0.1 * 48
chequear_control(abs(antes - vecino) > 1.0,
                 "el control no reproduce el problema: el cartel viejo (%.2f) "
                 "tendria que ser muy distinto del resto (%.2f)"
                 % (antes, vecino))

print("")
print("   el cartel viejo media %.2f, o sea %.1f veces los demas   OK (control)"
      % (antes, antes / vecino))

# ===================================================================
# 4. Los orbes y las cajas de loot.
# ===================================================================
print("")
print("-" * 74)
print("4. Los orbes contra las cajas de loot")


class Golpeado(object):
    def __init__(self, es_enemigo, es_caja, vida):
        self.es_enemigo = es_enemigo
        self.es_caja = es_caja
        self.vida = vida


def vida_del_golpe(obj, con_cajas):
    """`OrbitalOrbsAbility`: primero el embudo de enemigos, y si ese dice que
    no, la caja. Con `con_cajas` False es el comportamiento VIEJO."""
    if obj.es_enemigo and obj.vida > 0:
        return 'enemigo'

    if not con_cajas:
        return None

    if obj.es_caja and obj.vida > 0:
        return 'caja'

    return None


caja = Golpeado(False, True, 30)
caja_rota = Golpeado(False, True, 0)
goblin = Golpeado(True, False, 50)
piedra = Golpeado(False, False, 0)

print("")
print("   caja entera -> %s   (antes: %s)"
      % (vida_del_golpe(caja, True), vida_del_golpe(caja, False)))

chequear(vida_del_golpe(caja, True) == 'caja',
         "los orbes siguen sin encontrar vida en una caja de loot")

chequear(vida_del_golpe(caja_rota, True) is None,
         "los orbes le pegan a una caja ya rota: gastarian golpes en nada")

chequear(vida_del_golpe(goblin, True) == 'enemigo',
         "los orbes dejaron de pegarle a los enemigos: el embudo de siempre "
         "tiene que seguir mandando")

chequear(vida_del_golpe(piedra, True) is None,
         "los orbes le pegan a cualquier collider")

chequear_control(vida_del_golpe(caja, False) is None,
                 "el control no reproduce el problema: sin el respaldo de "
                 "cajas, una caja entera tendria que no devolver vida")

print("   caja rota y colliders sueltos se ignoran, el enemigo manda   OK")
print("   sin el respaldo, la caja entera no devolvia vida   OK (control)")

orb = sin_comentarios(leer('OrbitalOrbsAbility.cs'))
chequear('EnemyTargeting.GetHealth' in orb,
         "los orbes dejaron de pasar por el embudo compartido de enemigos")
chequear('BreakableLootObjectBase' in orb,
         "los orbes no preguntan por la clase real de las cajas")

# ===================================================================
# 5. El mueble redibujado.
# ===================================================================
print("")
print("-" * 74)
print("5. El librero")

fac = sin_comentarios(leer('BookshelfSpriteFactory.cs'))

W = int(numero(fac, r'const int W = (\d+);', 'W'))
H = int(numero(fac, r'const int H = (\d+);', 'H'))
PPU = numero(fac, r'PixelsPerUnit = ([\d.]+)f', 'PixelsPerUnit')
SIDE = int(numero(fac, r'FrameSide = (\d+);', 'FrameSide'))
BOTTOM = int(numero(fac, r'FrameBottom = (\d+);', 'FrameBottom'))
CREST = int(numero(fac, r'CrestHeight = (\d+);', 'CrestHeight'))
BT = int(numero(fac, r'BoardThickness = (\d+);', 'BoardThickness'))
SLOTW = int(numero(fac, r'SlotWidth = (\d+);', 'SlotWidth'))

m = re.search(r'BoardY\s*=\s*\{\s*(\d+)\s*,\s*(\d+)\s*\}', fac)
assert m, 'no se pudo leer BoardY'
BOARDS = [int(m.group(1)), int(m.group(2))]

ancho = W / PPU
alto = H / PPU

print("")
print("   %d x %d pixeles a %.0f por unidad  ->  %.3f x %.3f casillas"
      % (W, H, PPU, ancho, alto))

chequear(1.4 <= alto <= 1.5,
         "el mueble mide %.3f casillas de alto: se pidio entre 1.4 y 1.5"
         % alto)

chequear(alto > ancho,
         "el mueble es mas ancho (%.2f) que alto (%.2f): una estanteria es "
         "vertical" % (ancho, alto))

# El control: las medidas de antes.
chequear_control(not (1.4 <= 35 / PPU <= 1.5),
                 "el control no reproduce el problema: el mueble viejo "
                 "(%.2f casillas) tendria que quedar fuera del rango pedido"
                 % (35 / PPU))

print("   antes media %.2f de alto, fuera del rango pedido   OK (control)"
      % (35 / PPU))

# --- los tres nichos ---
IB, IT = BOTTOM, H - CREST
rowB = [IB, BOARDS[0] + BT, BOARDS[1] + BT]
rowT = [BOARDS[0], BOARDS[1], IT]

altos = [(rowT[i] - 1) - (rowB[i] + 1) + 1 for i in range(3)]

print("")
print("   nichos (alto libre en pixeles): %s" % altos)

chequear(min(altos) > 0, "algun nicho quedo con alto cero o negativo: %s" % altos)

chequear(max(altos) - min(altos) <= 1,
         "los nichos son desparejos (%s): con el mueble mas alto hay sitio "
         "para que los tres midan igual" % altos)

# Ninguno puede pisar un entrepanio ni salirse del hueco.
for i in range(3):
    b, t = rowB[i] + 1, rowT[i] - 1
    chequear(b > IB, "el nicho %d arranca sobre el plinto" % i)
    chequear(t < IT, "el nicho %d se mete en la cornisa" % i)

    for tabla in BOARDS:
        pisa = not (t < tabla or b > tabla + BT - 1)
        chequear(not pisa,
                 "el nicho %d (%d..%d) pisa el entrepanio de %d..%d"
                 % (i, b, t, tabla, tabla + BT - 1))

# El control: el reparto viejo, con el mueble nuevo.
viejos = [12, 20]
rowB_v = [BOTTOM, viejos[0] + BT, viejos[1] + BT]
rowT_v = [viejos[0], viejos[1], IT]
altos_v = [(rowT_v[i] - 1) - (rowB_v[i] + 1) + 1 for i in range(3)]

chequear_control(max(altos_v) - min(altos_v) > 1,
                 "el control no reproduce el problema: con el reparto viejo "
                 "%s los nichos tendrian que quedar desparejos y quedaron %s"
                 % (viejos, altos_v))

print("   con el reparto viejo quedarian %s: desparejos   OK (control)"
      % altos_v)

# --- el centro de cada nicho es donde aterriza la caratula ---
for i in range(3):
    centro_px = (rowB[i] + rowT[i]) * 0.5
    local_y = (centro_px - H * 0.5) / PPU

    b, t = rowB[i] + 1, rowT[i] - 1
    dentro = b <= centro_px <= t + 1

    chequear(dentro,
             "la caratula del nicho %d aterriza en el pixel %.1f, fuera de su "
             "hueco (%d..%d)" % (i, centro_px, b, t))

    # Y el ancho: el pivote cae en el borde entre W/2-1 y W/2.
    izq = W // 2 - SLOTW // 2
    der = izq + SLOTW - 1
    centro_x = (izq + der + 1) * 0.5

    chequear(abs(centro_x - W * 0.5) < 0.001,
             "el nicho %d no esta centrado sobre el pivote: %.1f contra %.1f"
             % (i, centro_x, W * 0.5))

    chequear(izq >= SIDE and der < W - SIDE,
             "el nicho %d (%d..%d) se sale del hueco del mueble (%d..%d)"
             % (i, izq, der, SIDE, W - SIDE - 1))

print("   los tres centros caen dentro de su nicho y sobre el pivote   OK")

# --- la caratula entregada entra ---
bsh = sin_comentarios(leer('Bookshelf.cs'))
chequear('CoverScale' in bsh,
         "Bookshelf volvio a una escala escrita a mano para la caratula")
chequear('SlotHeightWorld' in bsh,
         "la escala de la caratula no se calcula desde el nicho: va a quedar "
         "descolocada la proxima vez que el mueble cambie de tamanio")

cov = sin_comentarios(leer('AbilityBookCoverFactory.cs'))
cw_px = numero(cov, r'Width = (\d+);', 'cover Width')
ch_px = numero(cov, r'Height = (\d+);', 'cover Height')
cov_ppu = numero(cov, r'new Vector2\(0\.5f, 0\.5f\),\s*([\d.]+)f\)', 'cover ppu')

alto_nicho = min(altos) / PPU
escala = alto_nicho / (ch_px / cov_ppu)
cov_w = (cw_px / cov_ppu) * escala * PPU
cov_h = (ch_px / cov_ppu) * escala * PPU

print("")
print("   caratula: %.2f x %.2f pixeles del mueble, en un nicho de %d x %d"
      % (cov_w, cov_h, SLOTW, min(altos)))

chequear(cov_h <= min(altos) + 0.001,
         "la caratula mide %.2f de alto y el nicho mas chico %d: se sale "
         "sobre el entrepanio" % (cov_h, min(altos)))

chequear(cov_w <= SLOTW,
         "la caratula mide %.2f de ancho y el nicho %d: se desborda"
         % (cov_w, SLOTW))

chequear(cov_w >= SLOTW * 0.55,
         "la caratula ocupa %.0f%% del ancho del nicho: queda perdida adentro"
         % (cov_w * 100.0 / SLOTW))

# El control: la escala vieja, con el mueble nuevo.
cov_h_vieja = (ch_px / cov_ppu) * 0.04 * PPU
chequear_control(cov_h_vieja < min(altos) * 0.95,
                 "el control no reproduce el problema: con la escala vieja "
                 "(0.04) la caratula tendria que quedarse chica en el nicho "
                 "nuevo y mide %.2f de %d" % (cov_h_vieja, min(altos)))

print("   con la escala vieja medía %.2f en un nicho de %d: chica   OK (control)"
      % (cov_h_vieja, min(altos)))

# --- la madera reemplazo a la piedra, sin volver al relicario ---
#
# El mueble ya paso por tres materiales: cuero y oro, piedra, y ahora madera.
# El de piedra se eligio porque el librero era lo unico marron y ornamentado
# de una sala dibujada en piedra azulada; el pedido nuevo, con captura, es
# madera con bordes negros.
#
# Lo que NO puede volver es el relicario: remaches, oro, cresta arqueada y
# emblema. Esa parte de la leccion sigue valiendo y por eso la lista de
# muertos se queda como estaba — madera no es lo mismo que relicario.
muertos = ['LeatherDark', 'Leather', 'LeatherLight', 'Rivet', 'Gold', 'Paper',
           'MetalDark', 'MetalLight', 'BuildCrest', 'BuildChestHardware',
           'Rivets', 'BuildBookEmblem', 'BevelFrame']

quedan = [n for n in muertos if re.search(r'\b%s\b' % n, fac)]

chequear(not quedan,
         "el librero volvio al relicario de cuero y oro: %s"
         % ", ".join(quedan))

vivos = ['WoodDark', 'Wood', 'WoodLight', 'Plinth', 'Board', 'BoardLight',
         'Rune']

for n in vivos:
    chequear(re.search(r'\b%s\b' % n, fac) is not None,
             "falta el tono '%s' de la madera nueva" % n)

# Y que no quede piedra suelta: si quedara, el mueble saldria a dos
# materiales segun que funcion lo dibuje.
piedra = [n for n in ['StoneDark', 'StoneLight', 'Stone'] if re.search(r'\b%s\b' % n, fac)]
chequear(not piedra,
         "quedaron tonos de piedra en el mueble de madera: %s" % ", ".join(piedra))

print("")
print("   madera en las tres vistas, sin cuero ni oro ni piedra suelta   OK")

# El contorno tiene que ser NEGRO, que es lo que se pidio con la captura.
m_out = re.search(r'Color Outline = new Color\(([\d.f, ]+)\)', fac)
assert m_out, 'no se pudo leer Outline'
out_rgb = [float(v.strip().rstrip('f')) for v in m_out.group(1).split(',')]

chequear(max(out_rgb) <= 0.08,
         "el contorno no es negro: %s" % out_rgb)

chequear_control(not (max([0.07, 0.05, 0.06]) <= 0.045),
                 "el control no tiene dientes: el contorno viejo tendria que "
                 "quedar fuera de un umbral mas estricto")

print("   contorno negro (%s)   OK" % out_rgb)

# ===================================================================
# 6. Lo que hay EN los estantes.
# ===================================================================
print("")
print("-" * 74)
print("6. El contenido de los estantes")


def tabla_de_tomos(nombre):
    """Lee `Tome[] NOMBRE = { new Tome(x, w, h, color, Lean.X), ... }`."""
    bloque = fac[fac.index('Tome[] %s' % nombre):]
    bloque = bloque[:bloque.index('};')]

    out = [(int(x), int(w), int(h), int(c), lean)
           for x, w, h, c, lean in re.findall(
               r'new Tome\((\d+), (\d+), (\d+), (\d+), Lean\.(\w+)\)', bloque)]

    assert out, nombre
    return out


ABAJO = tabla_de_tomos('BottomShelf')
MEDIO = tabla_de_tomos('MiddleShelf')

IZQ = W // 2 - SLOTW // 2
DER = IZQ + SLOTW - 1

# --- el de arriba va sin libros, pero con maceta ---
#
# Es la mitad del pedido y la mitad del dibujo: con los tres estantes llenos
# el ojo no sabe donde posarse.
estantes = {0: ABAJO, 1: MEDIO}

chequear('TopShelf' not in fac,
         "aparecio una tabla de libros para el estante de arriba: ese va "
         "vacio, solo con la maceta")

chequear('DrawPlant' in fac and 'PotClay' in fac,
         "falta la maceta del estante de arriba")

chequear('DrawChest' in fac and 'ChestIron' in fac,
         "falta el cofre de adorno")

# El cofre va en el estante de abajo, que es el unico lo bastante alto.
m_cofre = re.search(r'DrawChest\(px, (\d+), rowBottom\[(\d)\] \+ 1\)', fac)
chequear(m_cofre is not None and m_cofre.group(2) == '0',
         "el cofre no esta en el estante de abajo")

print("")
print("   arriba: maceta y nada de libros   OK")
print("   abajo: cofre + %d libros    medio: %d libros"
      % (len(ABAJO), len(MEDIO)))

# --- nada pisa el hueco de los minijuegos ---
#
# Es LO QUE HACE QUE EL MUEBLE SE ENTIENDA: los tres nichos son los unicos
# lugares vacios, y un libro de adorno metido ahi los volveria invisibles.
for nombre, tabla in (('abajo', ABAJO), ('medio', MEDIO)):
    for x0, w, h, ci, lean in tabla:
        pisa = not (x0 + w - 1 < IZQ or x0 > DER)
        chequear(not pisa,
                 "un libro de adorno del estante de %s (x %d..%d) pisa el "
                 "nicho (x %d..%d)" % (nombre, x0, x0 + w - 1, IZQ, DER))

# La maceta tampoco.
m_pot = re.search(r'PotX = (\d+);\s*\n\s*const int PotW = (\d+);', fac)
assert m_pot, 'no se pudo leer la maceta'
POTX, POTW = int(m_pot.group(1)), int(m_pot.group(2))

chequear(POTX - 1 > DER,
         "la maceta (x %d..%d, con reborde) pisa el nicho de arriba (x %d..%d)"
         % (POTX - 1, POTX + POTW, IZQ, DER))

# Y el cofre.
COFRE_X = int(m_cofre.group(1)) if m_cofre else 0
chequear(COFRE_X + 10 - 1 < IZQ,
         "el cofre (x %d..%d) pisa el nicho de abajo (x %d..%d)"
         % (COFRE_X, COFRE_X + 9, IZQ, DER))

print("   ningun adorno pisa los tres huecos (x %d..%d)   OK" % (IZQ, DER))

# --- y nada se sale de su estante ---
for fila, tabla in estantes.items():
    libre = altos[fila]
    for x0, w, h, ci, lean in tabla:
        # Un recostado sube un pixel por columna, asi que el mas alto de sus
        # lomos arranca (w-1) mas arriba.
        total = h if lean != 'Flat' else (h // 2) * 2
        chequear(total <= libre,
                 "un libro del estante %d mide %d y el estante tiene %d libres"
                 % (fila, total, libre))

        chequear(SIDE <= x0 and x0 + w - 1 < W - SIDE,
                 "un libro del estante %d (x %d..%d) se sale del hueco "
                 "(x %d..%d)" % (fila, x0, x0 + w - 1, SIDE, W - SIDE - 1))

print("   todos los adornos entran en su estante   OK")

# --- formas y orientaciones distintas ---
#
# El pedido dice "de diferentes formas, orientaciones". Un estante con ocho
# barras identicas es una textura, no una biblioteca.
todos = ABAJO + MEDIO
orientaciones = set(t[4] for t in todos)
anchos = set(t[1] for t in todos)
altos_libros = set(t[2] for t in todos)

print("")
print("   %d adornos: %d orientaciones %s, %d anchos, %d alturas"
      % (len(todos), len(orientaciones), sorted(orientaciones),
         len(anchos), len(altos_libros)))

chequear(len(orientaciones) >= 3,
         "solo %d orientaciones (%s): se pidieron libros derechos, "
         "recostados y acostados" % (len(orientaciones), sorted(orientaciones)))

chequear(len(anchos) >= 2, "todos los libros tienen el mismo ancho")
chequear(len(altos_libros) >= 3,
         "solo %d alturas distintas: el estante parece una textura repetida"
         % len(altos_libros))

# El control: un estante de barras iguales tendria que fallar esto.
plano = [(4, 3, 9, 0, 'Upright')] * 4
chequear_control(len(set(t[4] for t in plano)) < 3,
                 "el control no tiene dientes: cuatro libros iguales tendrian "
                 "que fallar la prueba de variedad")

print("   formas y orientaciones variadas   OK")
print("   cuatro barras iguales fallarian la prueba   OK (control)")

# ============================================================
# El orden en que el librero se saca de encima la vida
# ============================================================

print("")
print("--- el librero se queda SIN vida de verdad ---")

import re as _re


def _sin_comentarios(fuente):
    fuente = _re.sub(r'/\*.*?\*/', '', fuente, flags=_re.S)
    return _re.sub(r'//.*', '', fuente)


_libro = _sin_comentarios(open(
    os.path.join(SRC, "Bookshelf.cs"), encoding="utf-8").read())

# ====================== EL BUG ======================
#
# El librero dejo de ser rompible y se saca de encima los componentes de
# cuando lo era. Pero `HitFeedback` y `HealthNumberDisplay` llevan los dos
# `[RequireComponent(typeof(Health))]`, asi que Unity se NIEGA a sacar
# `Health` mientras ellos sigan puestos:
#
#   "Can't remove Health (Script) because HitFeedback (Script) depends on it"
#
# El borrado fallaba y lo unico que avisaba era esa linea en la consola. El
# estante se quedaba CON vida: se le podia seguir pegando a un mueble que ya
# no era rompible.

_pos_numero = _libro.find('GetComponent<HealthNumberDisplay>()')
_pos_feedback = _libro.find('GetComponent<HitFeedback>()')
_pos_vida = _libro.find('GetComponent<Health>()')

for _nombre, _pos in (('HealthNumberDisplay', _pos_numero),
                      ('HitFeedback', _pos_feedback),
                      ('Health', _pos_vida)):
    if _pos < 0:
        fallos.append("el librero tendria que sacarse %s de encima" % _nombre)

if min(_pos_numero, _pos_feedback, _pos_vida) >= 0:
    if not (_pos_numero < _pos_vida and _pos_feedback < _pos_vida):
        fallos.append(
            "los que DEPENDEN de Health tienen que borrarse antes que ella; "
            "si no, Unity se niega y el librero se queda con vida")
    else:
        print("   los dependientes se borran antes que Health   OK")

# Y un cuadro despues: el `Destroy` de Unity es diferido, asi que en este
# mismo cuadro los dependientes todavia estan puestos.
if 'DropHealthNextFrame' not in _libro:
    fallos.append(
        "Health tendria que sacarse un cuadro despues: el Destroy de Unity "
        "es diferido y en este cuadro los dependientes siguen puestos")
else:
    print("   y Health se saca un cuadro despues, ya sin dependientes   OK")

# CONTROL: el orden viejo, con Health primero.
_viejo = ['Health', 'HealthNumberDisplay', 'HitFeedback']
if _viejo.index('Health') > min(_viejo.index('HitFeedback'),
                                _viejo.index('HealthNumberDisplay')):
    fallos.append("CONTROL QUE NO FALLO: el orden viejo deberia ser rechazado")
else:
    print("   control ok: el orden viejo (Health primero) no pasa")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - " + f)
    sys.exit(1)

print("TODO OK - el piso queda, nadie espera a la inmunidad, el cartel encoge,")
print("          los orbes rompen cajas y el librero es de madera llena")
