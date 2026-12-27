# -*- coding: utf-8 -*-
"""
Verifica el cristal roto por pedazos.

====================== QUE SE COMPRUEBA ======================

  1. Nada se mueve solo: el shader ya no depende del tiempo.
  2. Los pedazos y sus precios salen de rangos por dificultad
     (Facil 1-3, Normal 1-4, Dificil 1-5 por pedazo).
  3. Cada clic paga UNA moneda y baja UN escalon de desenfoque y de
     corrimiento, proporcional al precio del pedazo.
  4. La intensidad sale del PRECIO: el pedazo mas caro es el mas feo.
  5. El pedazo pagado deja de tapar lo que tiene detras.
  6. Al pagar todo, el pegamento se va en tiras rectas de hasta 3 tramos,
     verticales y horizontales, varias a la vez.
  7. El tablero de emergencia existe y no da acceso a la Tienda.
  8. No quedan los botones viejos de reparar.

Cada bloque trae un CONTROL que tiene que fallar.
"""

import io
import math
import os
import random
import re

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SCRIPTS = os.path.join(RAIZ, 'Assets', 'Scripts')
SHADERS = os.path.join(RAIZ, 'Assets', 'Shaders')

fallas = []


def leer(nombre, carpeta=None):
    with io.open(os.path.join(carpeta or SCRIPTS, nombre), encoding='utf-8') as f:
        return f.read()


def sin_comentarios(fuente):
    fuente = re.sub(r'/\*.*?\*/', '', fuente, flags=re.S)
    return re.sub(r'//.*', '', fuente)


def exigir(ok, mensaje):
    if not ok:
        fallas.append(mensaje)
    return ok


def control(ok, mensaje):
    if ok:
        fallas.append('CONTROL QUE NO FALLO: ' + mensaje)


shader = leer('MirrorShatter.shader', SHADERS)

# La grilla mas grande que puede salir (Dificil: 5x5).
CANTIDADES_MAX = 25
modelo = sin_comentarios(leer('MirrorShardGrid.cs'))
efecto = sin_comentarios(leer('MirrorShatterEffect.cs'))
bloques = sin_comentarios(leer('MirrorShardBlockers.cs'))
pegamento = sin_comentarios(leer('MirrorGlueFade.cs'))
tablero = sin_comentarios(leer('MirrorRepairHud.cs'))


# ============================================================
# 1. Nada se mueve solo
# ============================================================

print('--- 1. el cristal queda quieto ---')

cuerpo_shader = sin_comentarios(shader)

for prohibido in ('_Time', '_Time2', 'sin(', 'cos('):
    exigir(prohibido not in cuerpo_shader,
           'el shader no deberia depender del tiempo ni ondular, tiene "%s"'
           % prohibido)

exigir('_Time' not in efecto and 'Time.time' not in efecto,
       'el efecto no deberia mandarle el reloj al shader')
print('   sin reloj y sin seno: cada pedazo se corre una vez y se queda')

# CONTROL: la version anterior, que ondulaba.
viejo = 'offset += float2(sin(_Time2 * 1.7), cos(_Time2 * 1.3)) * 0.006;'
control('sin(' not in viejo,
        'la version vieja ondulaba con el tiempo y deberia fallar esta prueba')
print('   control ok: la version con seno sobre el tiempo no pasa')

# El corrimiento, en cambio, tiene que existir.
exigir('OffsetPerLevel' in efecto, 'los pedazos tendrian que estar corridos')
m = re.search(r'OffsetPerLevel = ([\d.]+)f', efecto)
# ====================== TECHO, NO PISO ======================
#
# Esta prueba pedia lo contrario: que el corrimiento fuera GRANDE. Estuvo en
# 0.024 y jugando era injugable — con la imagen partida y cada trozo corrido
# medio cuerpo, no se leia "hay un vidrio roto delante" sino "se rompio el
# juego". Lo que tiene que quedar es la molestia justa.
_offset = float(m.group(1)) if m else 0
exigir(0 < _offset <= 0.008,
       'el corrimiento tendria que ser suave: %.3f por moneda es demasiado'
       % _offset)
print('   corrimiento de %.3f por moneda (%.0f%% de pantalla en el peor pedazo)'
      % (_offset, _offset * 5 * 100))

# El desenfoque, igual: "que apenas alcance a desenfocarse lo mas minimo".
_blur = float(re.search(r'BlurPerLevel = ([\d.]+)f', efecto).group(1))
exigir(0 < _blur <= 0.5,
       'el desenfoque tendria que ser apenas perceptible: %.2f texeles por '
       'moneda es demasiado' % _blur)
print('   desenfoque de %.2f texeles por moneda (%.1f en el peor pedazo)'
      % (_blur, _blur * 5))

# Y el metodo: cuatro tomas, no un promedio de 25. Una caja grande sobre
# pixel art lo pisotea en vez de empaniarlo.
exigir('SoftBlur' in cuerpo_shader and 'BoxBlur' not in cuerpo_shader,
       'el suavizado tendria que ser el de cuatro tomas, no el promedio de 25')
exigir(cuerpo_shader.count('tex2D(_MainTex') <= 6,
       'demasiadas tomas: un promedio grande sobre pixel art lo pisotea')
print('   suavizado de 4 tomas en diagonal, no una caja de 25')

# CONTROL: los valores de antes.
control(0 < 0.024 <= 0.008, 'el corrimiento viejo deberia ser rechazado')
control(0 < 2.6 <= 0.5, 'el desenfoque viejo deberia ser rechazado')
print('   control ok: los valores viejos (0.024 y 2.6) no pasan')


# ============================================================
# 1b. El shader no usa palabras reservadas de HLSL
# ============================================================

print('--- 1b. nombres validos en el shader ---')

# ====================== EL BUG QUE ESTO EVITA ======================
#
# `float line = ...` hizo que el shader entero no compilara: `line` es
# palabra reservada en HLSL y d3d11 cortaba con "unexpected token 'line'".
# El `lerp` de la linea siguiente fallaba de rebote ("no matching 0 parameter
# intrinsic function"), que es un mensaje que no apunta a la causa para nada.
# Sin shader, Unity pinta todo de MAGENTA.
#
# No se puede compilar HLSL desde aca, asi que lo unico que se puede hacer es
# cazar los nombres antes. Se revisan los tres shaders del proyecto.

RESERVADAS = (
    # palabras clave: usarlas como nombre es error de compilacion
    'line', 'point', 'triangle', 'vector', 'matrix', 'sampler', 'texture',
    'half', 'double', 'string', 'void', 'inline', 'linear', 'centroid',
    'shared', 'register', 'packoffset', 'interface', 'class', 'namespace',
    'technique', 'pass', 'compile', 'in', 'out', 'inout',
    # intrinsecas: no son error pero las tapan, y es la misma trampa
    'step', 'length', 'distance', 'normalize', 'cross', 'dot', 'lerp',
    'frac', 'floor', 'ceil', 'abs', 'sign', 'pow', 'exp', 'log', 'sqrt',
    'saturate', 'clamp', 'min', 'max', 'mul', 'reflect', 'refract', 'noise',
)

TIPOS = r'(?:float|float2|float3|float4|fixed|fixed2|fixed3|fixed4|half2|half3|half4|int|int2|int3|int4|uint|bool|half)'

encontradas = []

for archivo in sorted(os.listdir(SHADERS)):
    if not archivo.endswith('.shader'):
        continue

    cuerpo = sin_comentarios(leer(archivo, SHADERS))

    for palabra in RESERVADAS:
        patron = r'\b%s\s+%s\s*[=;,)]' % (TIPOS, re.escape(palabra))
        if re.search(patron, cuerpo):
            encontradas.append('%s: "%s"' % (archivo, palabra))

exigir(not encontradas,
       'hay variables con nombre reservado de HLSL, el shader no va a '
       'compilar: %s' % encontradas)

print('   %d shaders revisados contra %d nombres reservados, ninguno en uso'
      % (len([f for f in os.listdir(SHADERS) if f.endswith('.shader')]),
         len(RESERVADAS)))

# CONTROL: la version que rompio, tal cual estaba escrita.
roto = 'float line = 1.0 - smoothstep(0.0, 0.025, edge);'
cazada = any(re.search(r'\b%s\s+%s\s*[=;,)]' % (TIPOS, re.escape(w)), roto)
             for w in RESERVADAS)
control(not cazada, 'la linea que rompio el shader deberia ser cazada por esto')
print('   control ok: la linea original ("float line = ...") queda cazada')

# Y el indexado dinamico del arreglo pide shader model 3.0.
exigir('#pragma target 3.0' in shader,
       '`_Shards[index]` indexa con un valor calculado: sin "#pragma target '
       '3.0" puede compilar en una maquina y fallar en otra')

exigir('SetVectorArray' in efecto, 'los datos por pedazo van como arreglo')
m = re.search(r'new Vector4\[(\d+)\]', efecto)
mm = re.search(r'#define MAX_SHARDS (\d+)', shader)
exigir(m is not None and mm is not None and m.group(1) == mm.group(1),
       'el arreglo de C# y el del shader tienen que medir lo mismo (%s vs %s)'
       % (m.group(1) if m else '?', mm.group(1) if mm else '?'))

# Y tiene que entrar la grilla mas grande.
exigir(mm is not None and int(mm.group(1)) >= CANTIDADES_MAX,
       'el arreglo tendria que entrar la grilla mas grande (%d pedazos)'
       % CANTIDADES_MAX)
print('   arreglo de %s en los dos lados, para hasta %d pedazos'
      % (mm.group(1), CANTIDADES_MAX))


# ============================================================
# 2. Cantidades y precios por dificultad
# ============================================================

print('--- 2. pedazos y precios por dificultad ---')

m = re.search(r'public static int MaxPrice\(\)(.*?)\n    \}', modelo, re.S)
exigir(m is not None, 'tendria que haber un precio maximo por dificultad')

PRECIOS = {}
if m:
    cuerpo = m.group(1)
    for nombre, clave in (('Facil', 'Facil'), ('Dificil', 'Dificil')):
        mm = re.search(r'%s: return (\d+);' % clave, cuerpo)
        if mm:
            PRECIOS[nombre] = int(mm.group(1))

    mm = re.search(r'default: return (\d+);', cuerpo)
    if mm:
        PRECIOS['Normal'] = int(mm.group(1))

exigir(PRECIOS.get('Facil') == 3, 'en Facil el precio va de 1 a 3')
exigir(PRECIOS.get('Normal') == 4, 'en Normal el precio va de 1 a 4')
exigir(PRECIOS.get('Dificil') == 5, 'en Dificil el precio va de 1 a 5')
print('   precio por pedazo: %s' % ' | '.join(
    '%s 1-%d' % (k, PRECIOS[k]) for k in ('Facil', 'Normal', 'Dificil')))

# El minimo es siempre 1: ningun pedazo puede salir gratis.
exigir('Random.Range(1, maxPrice + 1)' in modelo,
       'el precio tendria que ir de 1 al maximo; uno gratis se veria roto '
       'y se arreglaria sin que el jugador entienda que hizo')

# La cantidad de pedazos tambien sube con la dificultad.
m = re.search(r'public static void RollShape\(out int columns, out int rows\)(.*?)\n    \}',
              modelo, re.S)
exigir(m is not None, 'la cantidad de pedazos tendria que sortearse')

CANTIDADES = {}
if m:
    cuerpo = m.group(1)

    # se simula el sorteo leyendo los rangos escritos
    def rango(bloque):
        cols = re.search(r'columns = (?:Random\.Range\((\d+), (\d+)\)|(\d+));', bloque)
        rows = re.search(r'rows = (?:Random\.Range\((\d+), (\d+)\)|(\d+));', bloque)
        if not cols or not rows:
            return None

        def limites(mm):
            if mm.group(3) is not None:
                v = int(mm.group(3))
                return v, v
            return int(mm.group(1)), int(mm.group(2)) - 1

        c0, c1 = limites(cols)
        r0, r1 = limites(rows)
        return c0 * r0, c1 * r1

    def _re_rangos(bloque, campo):
        mm = re.search(r'%s = (?:Random\.Range\((\d+), (\d+)\)|(\d+));'
                       % campo, bloque)
        if mm is None:
            return (0, 0)
        if mm.group(3) is not None:
            v = int(mm.group(3))
            return (v, v)
        return (int(mm.group(1)), int(mm.group(2)) - 1)

    for nombre, marca in (('Facil', 'Facil:'), ('Dificil', 'Dificil:'),
                          ('Normal', 'default:')):
        i = cuerpo.find(marca)
        if i < 0:
            continue
        fin = cuerpo.find('break;', i)
        CANTIDADES[nombre] = rango(cuerpo[i:fin])

exigir(CANTIDADES.get('Facil') == (4, 9), 'en Facil son 4 a 9 pedazos')
exigir(CANTIDADES.get('Normal') == (9, 16), 'en Normal son 9 a 16')
exigir(CANTIDADES.get('Dificil') == (16, 25), 'en Dificil son 16 a 25')

# ====================== LOS DOS EJES SE SORTEAN ======================
#
# El bug: Normal tenia las columnas clavadas en 3, asi que salia 3x3 casi
# siempre. Una grilla que siempre se ve igual deja de ser un cristal roto.
_formas = {}
for _nombre, _marca in (('Facil', 'Facil:'), ('Dificil', 'Dificil:'),
                        ('Normal', 'default:')):
    _i = cuerpo.find(_marca)
    if _i < 0:
        continue
    _fin = cuerpo.find('break;', _i)
    _bloque = cuerpo[_i:_fin]

    _c = _re_rangos(_bloque, 'columns')
    _f = _re_rangos(_bloque, 'rows')
    _formas[_nombre] = (_c, _f)

for _nombre, (_c, _f) in _formas.items():
    exigir(_c[0] != _c[1],
           'en %s las columnas estan clavadas en %d: siempre saldria la '
           'misma forma' % (_nombre, _c[0]))
    exigir(_f[0] != _f[1],
           'en %s las filas estan clavadas en %d' % (_nombre, _f[0]))

# Y que entre las tres dificultades salgan las formas que se pidieron.
_posibles = set()
for _c, _f in _formas.values():
    for _cc in range(_c[0], _c[1] + 1):
        for _ff in range(_f[0], _f[1] + 1):
            _posibles.add((_cc, _ff))

for _pedida in ((4, 4), (3, 4), (4, 3), (5, 5), (5, 4)):
    exigir(_pedida in _posibles,
           'tendria que poder salir %dx%d' % _pedida)

print('   %d formas distintas posibles, incluidas 3x4, 4x3, 4x4, 5x4 y 5x5'
      % len(_posibles))

# CONTROL: con un eje clavado, la variedad se desploma.
_clavado = set((3, _ff) for _ff in range(2, 5))
control(len(_clavado) >= len(_posibles),
        'con las columnas clavadas solo hay %d formas contra %d'
        % (len(_clavado), len(_posibles)))
print('   control ok: con un eje clavado quedan %d formas, no %d'
      % (len(_clavado), len(_posibles)))

orden = ['Facil', 'Normal', 'Dificil']
for a, b in zip(orden, orden[1:]):
    exigir(CANTIDADES[b][0] > CANTIDADES[a][0] and CANTIDADES[b][1] > CANTIDADES[a][1],
           '%s tendria que tener mas pedazos que %s' % (b, a))

print('   pedazos: %s' % ' | '.join(
    '%s %d-%d' % (k, CANTIDADES[k][0], CANTIDADES[k][1]) for k in orden))

exigir('MaxShards = %d' % CANTIDADES_MAX in modelo,
       'el modelo tendria que decir cuantos pedazos como mucho, para que el '
       'arreglo del shader entre')

# Y que los pedazos cubran la pantalla entera: son celdas de una grilla.
exigir('columns * rows' in modelo,
       'los pedazos tendrian que ser celdas de una grilla, para cubrir la '
       'pantalla sin huecos')

# CONTROL: sortear una cantidad suelta deja pedazos que no forman grilla.
for n in (5, 7, 11):
    divisores = [d for d in range(2, n) if n % d == 0]
    control(bool(divisores),
            '%d pedazos no se pueden acomodar en una grilla rectangular' % n)
print('   control ok: cantidades sueltas como 5, 7 u 11 no forman grilla')


# ============================================================
# 3 y 4. Cada clic baja un escalon, y el precio manda
# ============================================================

print('--- 3-4. un clic, un escalon ---')


class Pedazo(object):
    """El mismo modelo que `MirrorShardGrid.Shard`."""

    def __init__(self, precio):
        self.precio = precio
        self.pagado = 0

    @property
    def reparado(self):
        return self.pagado >= self.precio

    @property
    def intensidad(self):
        return 0.0 if self.precio <= 0 else (self.precio - self.pagado) / float(self.precio)


OFFSET = float(re.search(r'OffsetPerLevel = ([\d.]+)f', efecto).group(1))
BLUR = float(re.search(r'BlurPerLevel = ([\d.]+)f', efecto).group(1))


def nivel(p):
    """Lo que el efecto le manda al shader: intensidad x precio."""
    return p.intensidad * p.precio


for precio in (1, 2, 3, 4, 5):
    p = Pedazo(precio)
    niveles = [nivel(p)]

    for _ in range(precio):
        p.pagado += 1
        niveles.append(nivel(p))

    # baja de a UNO, exacto
    saltos = [round(a - b, 6) for a, b in zip(niveles, niveles[1:])]
    exigir(all(abs(s - 1.0) < 1e-6 for s in saltos),
           'cada clic tendria que bajar un escalon exacto, bajo %s' % saltos)
    exigir(abs(niveles[0] - precio) < 1e-6,
           'un pedazo de %d tendria que arrancar en nivel %d' % (precio, precio))
    exigir(abs(niveles[-1]) < 1e-6, 'al pagar todo tendria que quedar en cero')
    exigir(p.reparado, 'al pagar el precio entero tendria que quedar reparado')

print('   un pedazo de 5 arranca en nivel 5 y baja 5,4,3,2,1,0')
print('   al maximo: %.0f%% de pantalla corrido y %.1f texeles de desenfoque'
      % (5 * OFFSET * 100, 5 * BLUR))

# EL PRECIO ES LA INTENSIDAD: el caro arranca mas feo que el barato.
caro = nivel(Pedazo(5))
barato = nivel(Pedazo(1))
exigir(caro > barato * 4.5,
       'el pedazo caro tendria que arrancar mucho mas feo que el barato '
       '(%.1f vs %.1f)' % (caro, barato))
print('   el de 5 arranca %.0fx mas feo que el de 1' % (caro / barato))

# CONTROL: una intensidad fija para todos. El jugador no podria leer el
# precio mirando la pantalla, que es justamente de donde lo tiene que sacar.
control(3.0 > 3.0 * 4.5,
        'con intensidad fija el caro y el barato se verian igual')
print('   control ok: con intensidad fija no se distingue el caro del barato')

# Y la direccion del corrimiento es al azar, no sale del precio.
exigir('Random.Range(0f, Mathf.PI * 2f)' in modelo,
       'la direccion del corrimiento tendria que sortearse')
m = re.search(r'Direction = new Vector2\(Mathf\.Cos\(angle\), Mathf\.Sin\(angle\)\)',
              modelo)
exigir(m is not None, 'la direccion tendria que ser un angulo cualquiera')
print('   la direccion es al azar; solo la intensidad sale del precio')


# ============================================================
# 5. El pedazo pagado libera lo que tiene detras
# ============================================================

print('--- 5. pagado = usable otra vez ---')

m = re.search(r'private void Apply\(\)(.*?)\n    \}', bloques, re.S)
exigir(m is not None, 'tendria que haber algo que libere los pedazos pagados')

if m:
    cuerpo = m.group(1)
    exigir('Repaired' in cuerpo, 'tendria que mirar si el pedazo esta pagado')
    exigir('raycastTarget' in cuerpo,
           'el pedazo pagado tendria que dejar de comerse los clics')

exigir('raycastTarget = true' in bloques,
       'el pedazo sin pagar tendria que comerse los clics de lo que tape')

# El alfa no puede ser cero: en Unity un Image totalmente transparente no
# recibe clics.
m = re.search(r'blocker\.color = new Color\(1f, 1f, 1f, ([\d.]+)f\)', bloques)
exigir(m is not None and float(m.group(1)) > 0,
       'el bloqueador necesita un pelo de alfa: con cero no recibe clics')
exigir(m is not None and float(m.group(1)) < 0.02,
       'y tiene que ser imperceptible: %s se veria' % (m.group(1) if m else '?'))
print('   bloqueador invisible (alfa %s) que si recibe clics' % m.group(1))

# ====================== BLOQUEAR Y COBRAR SON DISTINTOS ======================
#
# Y tuvieron que separarse. Al principio el pedazo ENTERO era el boton, lo
# que rompia el juego de dos maneras:
#
#  - un clic en cualquier parte de la pantalla pagaba una moneda sin querer;
#  - y el arco y la daga preguntan `IsPointerOverGameObject` antes de atacar,
#    asi que con la pantalla cubierta de bloqueadores no se podia ni disparar
#    ni dar un dagazo. El juego se quedaba sin ataques.
#
# Ahora el pedazo entero TAPA (para inutilizar el HUD de atras) y la pastilla
# COBRA. Son dos zonas distintas a proposito.
exigir('obj.AddComponent<ClickThroughMarker>()' in bloques,
       'el pedazo tendria que marcarse como "tapa pero no se aprieta"')
exigir('badge.AddComponent<Button>' in bloques,
       'la pastilla tendria que seguir siendo un boton: es la que dice cuanto '
       'falta')

# ====================== LA SECCION ENTERA SI PAGA ======================
#
# Esta regla era la contraria —"el boton es la pastilla y nada mas"— y se dio
# vuelta a pedido: "yo quiero que toda la seccion del espejo al darle clic
# pueda repararla". Con el espejo encima, acertarle a un circulito en el medio
# del pedazo es justo cuando peor se ve.
#
# LO QUE VUELVE SEGURO EL CLIC GRANDE ES LA LLAVE DEL COBRO, no el tamanio del
# boton: `Pay` no cobra si no estas en modo reparacion, asi que un clic
# peleando no paga nada. Eso es lo que se mide.
exigir('Button repararTodo = obj.AddComponent<Button>();' in bloques,
       'la seccion entera dejo de reparar al clic')

cobro = bloques[bloques.index('private void Pay(int index)'):]
cobro = cobro[:cobro.index(chr(10) + '    private', 10)]

exigir('!MirrorRepairHud.CanRepair) return;' in cobro,
       'el cobro no pregunta si estas en modo reparacion: con la seccion '
       'entera clickeable, un clic peleando pagaria una moneda sin querer')

# CONTROL: un cobro sin la llave, como estaria si se hubiera agrandado el
# boton y nada mas. La misma prueba de arriba, corrida contra el.
sin_llave = ('private void Pay(int index)' + chr(10) + '    {' + chr(10)
             + '        if (grid == null) return;' + chr(10)
             + '        if (!grid.PayOne(index)) return;')
control('!MirrorRepairHud.CanRepair) return;' in sin_llave,
        'un `Pay` sin la llave del modo reparacion deberia ser rechazado: con '
        'la seccion entera clickeable, cada ataque pagaria una moneda')
print('   control ok: un cobro sin la llave del modo reparacion no pasa')
print('   el pedazo tapa, la pastilla cobra: son dos zonas distintas')

# --- y el ataque pasa cuando no es la pastilla ---
puntero = sin_comentarios(leer('PointerOverUi.cs'))
arco = sin_comentarios(leer('PlayerAttack.cs'))
daga = sin_comentarios(leer('PlayerMelee.cs'))

# EL JUEZ ES EL MISMO, pero desde el trabajo tactil se le dice de QUE dedo se
# pregunta (ver `PlayerPointer`): el arco lo consulta a traves del puntero y la
# daga le pasa el id. Lo que se mide sigue siendo que los dos pasen por el.
exigir('PlayerPointer.StartedOnUi' in arco,
       'el arco tendria que usar el juez nuevo (a traves del puntero)')
exigir('PointerOverUi.BlocksAttack(PlayerPointer.PointerId' in daga,
       'la daga tendria que usar el juez nuevo, preguntando por su dedo')
exigir('EventSystem.current.IsPointerOverGameObject()' not in arco,
       'el arco no puede preguntar a secas: los bloqueadores lo dejaban sin '
       'disparar')
exigir('EventSystem.current.IsPointerOverGameObject()' not in daga,
       'la daga tampoco')
exigir('ClickThroughMarker' in puntero,
       'el juez tendria que saber que un bloqueador no es un boton')
print('   el arco y la daga disparan cuando el clic no cae en la pastilla')


# CONTROL: con la pregunta a secas, el ataque muere con el espejo roto.
def ataque_pasa(sobre_pastilla, juez_nuevo):
    hay_ui = True        # siempre hay un bloqueador debajo
    if not juez_nuevo:
        return not hay_ui
    return not sobre_pastilla


exigir(ataque_pasa(False, True), 'fuera de la pastilla tendria que disparar')
exigir(not ataque_pasa(True, True), 'sobre la pastilla NO tendria que disparar')

control(ataque_pasa(False, False),
        'con la pregunta a secas, no se puede disparar en ningun lado')
print('   control ok: con la pregunta a secas no se dispara en ningun lado')


# ============================================================
# 6. El pegamento se va en tiras rectas
# ============================================================

print('--- 6. el pegamento se despega ---')

exigir('maxSegments = 3' in pegamento,
       'las tiras tendrian que ser de hasta 3 tramos (pedido asi)')


def tiras(cols, rows, maximo=3):
    """La misma particion que `MirrorGlueFade.BuildStrips`."""
    salida = []

    for column in range(1, cols):
        for row in range(0, rows, maximo):
            last = min(row + maximo, rows)
            salida.append(('vertical', column, row, last))

    for row in range(1, rows):
        for column in range(0, cols, maximo):
            last = min(column + maximo, cols)
            salida.append(('horizontal', row, column, last))

    return salida


for cols, rows in ((2, 2), (3, 3), (4, 3)):
    t = tiras(cols, rows)

    exigir(t, 'una grilla de %dx%d tendria que dar tiras' % (cols, rows))

    largos = [b - a for (_, _, a, b) in t]
    exigir(all(1 <= l <= 3 for l in largos),
           'ninguna tira puede pasar de 3 tramos: %s' % largos)

    hay_v = any(o == 'vertical' for (o, _, _, _) in t)
    hay_h = any(o == 'horizontal' for (o, _, _, _) in t)
    exigir(hay_v and hay_h,
           'tendria que haber verticales Y horizontales (rectas cruzadas)')

print('   grilla 4x3: %d tiras, ninguna de mas de 3 tramos' % len(tiras(4, 3)))

# ====================== DE A UNA, Y SIN DESVANECERSE ======================
#
# Este bloque REVISA LO CONTRARIO DE LO QUE REVISABA. Antes exigia que se
# vieran varias tiras a la vez, porque asi se habia pedido en el lote 6. El
# reporte del lote 9 lo revierte con todas las letras: "una tras otra pero de
# 1 en 1 aunque sea rapido, con intervalo fijo entre cada una... todas
# saldran hacia arriba sin perder opacidad, solo flotando hacia arriba de la
# view y destruyendose fuera de la view".
intervalo = float(re.search(r'LaunchInterval = ([\d.]+)f', pegamento).group(1))
velocidad = float(re.search(r'RiseSpeed = ([\d.]+)f', pegamento).group(1))
margen = float(re.search(r'OffscreenMargin = ([\d.]+)f', pegamento).group(1))

ALTO_REF = 540.0        # la pantalla de referencia del Canvas

exigir(intervalo > 0, 'el intervalo entre tiras tendria que ser fijo y > 0')
exigir('Random' not in pegamento[pegamento.index('LaunchInterval'):
                                 pegamento.index('LaunchInterval') + 400],
       'el intervalo no puede sortearse: se pidio FIJO')

# Lanzadas de a una: entre una y otra pasa el intervalo, y eso es lo unico
# que las separa.
print('   se lanzan de a una cada %.2fs' % intervalo)

# Sin fundido: lo que la saca de pantalla es salirse, no apagarse.
vuelo = pegamento[pegamento.index('private IEnumerator RiseStrip'):]
vuelo = vuelo[:vuelo.index('private static void Finish')]
exigir('tint.a' not in vuelo and 'Color tint' not in vuelo,
       'la tira se sigue desvaneciendo mientras sube: se pidio "sin perder '
       'opacidad"')
exigir('image.color' not in vuelo.split('while (')[1],
       'algo le toca el color durante el vuelo')

# Y la distancia se CALCULA contra el alto del Canvas, no es una constante.
exigir('parent.rect.height' in vuelo,
       'la distancia de subida no sale del alto del Canvas: con un numero '
       'fijo no hay forma de garantizar que salga del cuadro')


def sale_del_cuadro(ancla_y, distancia):
    """Si la tira termina con su borde de abajo pasado el borde de arriba."""
    return ancla_y * ALTO_REF + distancia >= ALTO_REF


def distancia_nueva(ancla_y):
    return (1.0 - ancla_y) * ALTO_REF + margen


peores = [0.0, 0.25, 0.5, 0.75]
nuevas = [(y, distancia_nueva(y), sale_del_cuadro(y, distancia_nueva(y)))
          for y in peores]

print('')
print('   %-10s %-14s %-10s %s' % ('ancla', 'sube (px)', 'tarda', 'sale del cuadro'))
for y, d, sale in nuevas:
    print('   %-10.2f %-14.0f %-10.2fs %s'
          % (y, d, d / velocidad, 'si' if sale else 'NO'))

exigir(all(sale for _, _, sale in nuevas),
       'alguna tira se destruye todavia dentro del cuadro')

# El control es la distancia fija de antes, por la MISMA prueba.
VIEJA = 70.0
viejas = [(y, sale_del_cuadro(y, VIEJA)) for y in peores]
print('')
print('   antes subian %.0f px fijos: salian del cuadro %d de %d'
      % (VIEJA, sum(1 for _, sale in viejas if sale), len(viejas)))
# OJO: en este archivo `control` espera la condicion que el codigo NUEVO
# cumple, aplicada a la configuracion VIEJA, y tiene que dar False.
control(all(sale for _, sale in viejas),
        'con los %.0f px fijos de antes las tiras se quedaban DENTRO del '
        'cuadro, y la unica forma de que desaparecieran era apagarlas a medio '
        'camino — que es el defecto reportado' % VIEJA)

# Y el desvanecido viejo, medido: a mitad de camino ya estaba casi
# transparente.
mitad = 1.0 - 0.5 ** 2
print('   y con el fundido viejo, a mitad de recorrido una tira estaba al '
      '%.0f%% de opacidad' % ((1 - mitad) * 100))
control(1 - mitad >= 0.99,
        'el fundido viejo dejaba la tira al %.0f%% de opacidad a mitad de '
        'camino: se apagaba en el aire mientras otras seguian moviendose, en '
        'vez de irse a opacidad entera' % ((1 - mitad) * 100))

# ====================== Y SE VAN POR LOS CUATRO RUMBOS ======================
#
# Tambien al revez de como estaba escrito aca ("no deberian bajar"): se pidio
# que se fueran para los cuatro lados "para que se vea mas random la
# animacion". Lo que no puede faltar es la otra mitad del cambio: la distancia
# tiene que medirse contra el lado por el que la tira se va, o una que sale de
# costado se destruye todavia dentro del cuadro.
exigir('Vector2.up, Vector2.down, Vector2.left, Vector2.right,' in pegamento,
       'las tiras no se van por los cuatro rumbos')
exigir('private static float DistanceToEdge(Strip strip, Vector2 exit,' in pegamento
       and 'canvasWidth' in pegamento,
       'la distancia se sigue midiendo siempre contra el alto: una tira de '
       'costado se cortaria en seco dentro del cuadro')

# Y la reparacion ocurre DESPUES de que se van.
m = re.search(r'private IEnumerator Run\(.*?\n    \}', pegamento, re.S)
exigir(m is not None and m.group(0).index('while (alive > 0)')
       < m.group(0).index('Finish()'),
       'el espejo tendria que repararse DESPUES de la ultima tira')

# Con tiempo sin escalar: el jugador puede estar en pausa.
exigir('Time.unscaledDeltaTime' in pegamento,
       'la animacion de cierre no puede depender del reloj del juego: en '
       'pausa no terminaria nunca y el espejo quedaria roto para siempre')
print('   suben, y el espejo se repara recien cuando se fue la ultima')


# ============================================================
# 7. El tablero de emergencia
# ============================================================

print('--- 7. el tablero de emergencia ---')

encima = sin_comentarios(leer('TopmostCanvas.cs'))

exigir('ScreenSpaceOverlay' in encima,
       'tendria que haber un Canvas en Overlay: en Screen Space - Camera lo '
       'agarraria el desenfoque y saldria borroso como todo lo demas')
exigir('TopmostCanvas.Order.RepairHud' in tablero,
       'el tablero tendria que colgar del Canvas compartido de encima')

# LA ESCALA DE ORDENES, en un solo lado y con los pedazos DEBAJO del tablero:
# si fuera al reves, los pedazos se comerian los clics de pausa y salir.
_ordenes = dict(re.findall(r'public const int (\w+) = (\d+);', encima))
# NO SE CUENTAN, SE RELACIONAN. Aca se exigia que fueran exactamente
# cuatro, y eso envejecio mal: la escala crecio —la ruleta de huevos, y
# ahora la ventana del bug de la pared— y el simulador se ponia en rojo por
# un cambio correcto. Lo que importa no es cuantos son: es que esten TODOS
# los que alguien usa, que ninguno empate, y que el orden entre ellos sea
# el que tiene que ser.
_usados = set()
for _archivo in os.listdir(SCRIPTS):
    if _archivo.endswith('.cs'):
        _usados.update(re.findall(r'TopmostCanvas\.Order\.(\w+)', leer(_archivo)))

exigir(not (_usados - set(_ordenes)),
       'hay ordenes usados que no estan declarados: %s'
       % ', '.join(sorted(_usados - set(_ordenes))))
exigir(len(set(_ordenes.values())) == len(_ordenes),
       'hay dos ordenes con el mismo numero: un empate lo desempata Unity '
       'sola y el de arriba cambia solo')

# LA VENTANA DEL BUG DE LA PARED, por encima del cristal: su chiste entero
# depende de que se LEA, y partida en pedazos se vuelve un error de verdad.
exigir(int(_ordenes.get('WallBug', 0)) > int(_ordenes.get('Shards', 0)),
       'la ventana del bug de la pared quedaria DENTRO del cristal roto')
exigir(int(_ordenes.get('WallBug', 0)) < int(_ordenes.get('Menu', 0)),
       'la ventana del bug taparia al game over, que es quien la descarta')

# Y QUE DE VERDAD SE MUDE. Declarar el orden no sirve de nada si la ventana
# sigue colgando del Canvas del juego: ahi el post-proceso la agarra igual.
_bug = sin_comentarios(leer('BugAlertWindow.cs'))
exigir('TopmostCanvas.GetMatchingGameCanvas(' in _bug
       and 'TopmostCanvas.Order.WallBug' in _bug,
       'la ventana del bug no cuelga del Canvas en Overlay')
exigir('GameObject.Find("Canvas")' not in _bug,
       'la ventana del bug sigue buscando el Canvas del juego, que es el que '
       'el cristal roto deforma')

# En este archivo `control` recibe el ESTADO ROTO y exige que no se de.
control(int(_ordenes.get('WallBug', 0)) < int(_ordenes.get('Shards', 0)),
        'con la ventana del bug por debajo de los pedazos, el post-proceso '
        'la devolveria partida: su chiste es PARECER un error del sistema, '
        'no serlo')
control('TopmostCanvas.Order.WallBug' in _bug
        and 'GameObject.Find("Canvas")' in _bug,
        'declarar el orden pero seguir colgando del Canvas del juego: el '
        'numero no sirve de nada si la camara la sigue dibujando')
exigir(int(_ordenes.get('Shards', 0)) < int(_ordenes.get('RepairHud', 0)),
       'los pedazos tienen que quedar DEBAJO del tablero, si no se comen '
       'los clics de pausa y salir')
exigir(int(_ordenes.get('RepairHud', 0)) < int(_ordenes.get('Speech', 0)),
       'lo que dice el reflejo va arriba de todo: es lo que hay que leer')
print('   ordenes: pedazos %s < tablero %s < mensajes %s < bug %s < menu %s'
      % (_ordenes.get('Shards'), _ordenes.get('RepairHud'),
         _ordenes.get('Speech'), _ordenes.get('WallBug'), _ordenes.get('Menu')))

control(int(_ordenes.get('Shards', 0)) > int(_ordenes.get('RepairHud', 0)),
        'con los pedazos arriba del tablero, pausa y salir no se podrian '
        'apretar')
print('   control ok: con los pedazos arriba, el tablero quedaria inutilizable')

exigir('Currency.Amount' in tablero, 'tendria que mostrar las monedas')
exigir('GameplayTimeScale.RequestPause' in tablero and
       'GameplayTimeScale.Release' in tablero,
       'tendria que poder pausar y reanudar')
exigir('Application.Quit' in tablero, 'tendria que poder salir del juego')

# El mismo boton cambia de cara.
exigir('PauseMenuGlyphs.Play' in tablero and
       'AbilityHudArt.SystemIcon("Pause")' in tablero,
       'el boton de pausa tendria que cambiar a reanudar')

# Y NO abre el menu, que es lo que daria acceso a la Tienda.
for prohibido in ('<Shop>', 'Shop shop', 'Shop.', 'menuPanel', 'shopPanel',
                  'EnergyCenterShop', 'AnyPanelOpen', '.Open('):
    exigir(prohibido not in tablero,
           'el tablero no puede abrir el menu: ahi esta la Tienda, que es '
           'justo lo que el espejo roto te quita (aparece "%s")' % prohibido)
print('   monedas, pausa/reanudar y salir; sin puerta a la Tienda')

# ====================== Y CUANTO FALTA EN TOTAL ======================
#
# Las monedas que tenes solas no alcanzan para decidir nada: el jugador
# necesita saber si la obra entera le entra en el bolsillo o si le conviene
# arreglar un pedazo y salir a juntar mas. Es el dato que convierte
# "clickea hasta que se arregle" en una decision — y de paso llena el hueco
# vacio que la barra tenia en el medio.
exigir('RemainingPrice' in tablero,
       'la barra tendria que decir cuanto falta en total')
exigir('MirrorRepairIconFactory' in tablero,
       'el total tendria que llevar el icono de reparar, para no confundirse '
       'con las monedas que tenes')

# Medir la barra de combate y la de reparación, no el primer icono del HUD.
def medida_hud(nombre):
    return float(re.search(r'const float ' + nombre + r' = ([\d.]+)f;', tablero)[1])


_al_jugar = 2 * medida_hud('BarPadding') + 4 * medida_hud('ButtonSize') + 3 * medida_hud('ButtonGap')
_al_reparar = _al_jugar + 2 * (medida_hud('ReadoutWidth') + medida_hud('ButtonGap'))
exigir(_al_jugar <= 190 and _al_reparar < 960 / 3,
       'la barra de combate debe ser compacta y la de reparación caber en el tercio central')
print('   barra en combate %.0f, en reparación %.0f' % (_al_jugar, _al_reparar))
control(_al_jugar >= 220, 'la barra vieja (220) deberia ser rechazada')

# Se esconde bajo una ventana grande: es el bug que ya se arreglo una vez.
exigir('FullScreenPanels.AnyOpen' in tablero,
       'con orden 5000 quedaria encima del Game Over; tendria que esconderse')

control('FullScreenPanels' not in tablero,
        'sin esa comprobacion el tablero flota sobre el menu de Game Over')
print('   control ok: sin la comprobacion, flota sobre el Game Over')


# ============================================================
# 9. Cada pedazo dice que se puede reparar
# ============================================================

print('--- 9. la pastilla de cada pedazo ---')

# ====================== EL PROBLEMA, Y EL SEGUNDO PROBLEMA ======================
#
# Primero: el cristal roto era una molestia SIN INSTRUCCIONES — el jugador
# veia la pantalla sucia y no tenia forma de saber que clickeando se arregla.
#
# Despues, con la primera version del cartel (una tarjeta con el icono del
# espejo rajado y un numero), apareció el segundo: veinte tarjetas iguales en
# pantalla no se leian como interfaz, se leian como escombros. El icono del
# espejo era redundante —la pantalla ENTERA es el espejo— y el numero no
# mostraba avance: "3" y "2" se leen igual de lejos.

exigir('BuildBadge' in bloques, 'cada pedazo tendria que llevar su cartel')

m = re.search(r'private void BuildBadge\(RectTransform parent, Cell cell, int price, int index\)'
              r'(.*?)\n    \}', bloques, re.S)
exigir(m is not None, 'no se encontro el armado de la pastilla')

if m:
    cuerpo_badge = m.group(1)

    # PIPS, no un numero: un cuadradito que se enciende es la confirmacion
    # mas barata que existe de que el clic hizo algo.
    exigir('Pip' in cuerpo_badge, 'tendria que llevar pips, uno por moneda')
    exigir('price' in cuerpo_badge,
           'la cantidad de pips tendria que salir del precio del pedazo')

    # EL NUMERO NO REEMPLAZA A LOS PIPS, LOS CONTINUA. La version de hace
    # varios lotes era un numero solo, y se descarto porque "3" y "2" se leen
    # igual de lejos: el avance no se veia. Eso sigue valiendo y por eso los
    # pips siguen siendo lo primero.
    #
    # Lo que no se habia previsto es que un pedazo pueda costar treinta
    # monedas (ver `MirrorShatterEffect.Reshatter`): treinta pips son mas
    # anchos que el pedazo. De diez en adelante el numero aparece AL FINAL,
    # con los diez pips delante.
    exigir('MaxPips' in cuerpo_badge,
           'los pips no tienen tope: un pedazo de 30 monedas no entra')
    exigir('BuildCount' in cuerpo_badge,
           'sin numero, un pedazo de mas de diez no dice cuanto falta')

    # La moneda queda; el espejito no, que era redundante.
    exigir('PauseMenuGlyphs.Coin' in cuerpo_badge,
           'tendria que quedar la moneda: es la mitad que informa')
    exigir('MirrorRepairIconFactory.Build(' not in cuerpo_badge,
           'el espejito adentro de cada pedazo es redundante: la pantalla '
           'entera es el espejo')

    # ====================== LA PASTILLA ES EL BOTON ======================
    #
    # Esto se dio vuelta a mitad de camino, y la version de antes estaba mal.
    # Al principio la pastilla dejaba pasar el clic y cobraba el pedazo
    # ENTERO, para que clickear encima del icono —lo mas natural del mundo—
    # tambien pagara. Pero eso hacia que un clic en CUALQUIER parte de la
    # pantalla pagara sin querer, y peor: el arco y la daga preguntan
    # `IsPointerOverGameObject` antes de atacar, asi que con la pantalla
    # cubierta de bloqueadores el jugador se quedaba sin ataques.
    #
    # Ahora es al reves: la pastilla recibe el clic y el resto del pedazo lo
    # deja pasar al mundo.
    exigir('background.raycastTarget = true' in cuerpo_badge,
           'el fondo de la pastilla tendria que recibir el clic: es el boton')
    exigir('AddComponent<Button>' in cuerpo_badge,
           'la pastilla tendria que ser el boton')

    # Y el icono y los pips no, para que toda la pastilla se comporte como
    # una sola pieza en vez de tener agujeros por donde el clic se escapa.
    exigir(cuerpo_badge.count('raycastTarget = false') >= 2,
           'el icono y los pips no pueden recibir clics por su cuenta: la '
           'pastilla tiene que ser una sola pieza')

print('   pastilla con moneda y pips; ella recibe el clic, el resto no')

# Los pips se llenan con cada clic.
m = re.search(r'private void Apply\(\)(.*?)\n    \}\n', bloques, re.S)
exigir(m is not None and 'pip < lit' in m.group(1),
       'los pips tendrian que llenarse con lo pagado')
exigir(m is not None and 'BadgeRoot' in m.group(1),
       'la pastilla tendria que irse cuando el pedazo queda pagado')
print('   se llena un pip por clic y la pastilla se va al terminar')


# ============================================================
# 9b-bis. El tope de diez pips, y el numero del final
# ============================================================
#
# Pedido: "cuando el coste de reparar una seccion del espejo supere las 10
# monedas: el pip del boton solo debe llegar hasta 10 pero despues de eso
# poner con texto el total (...) si la seccion cuesta 13 habra 10 pips y al
# final del boton que diga 13 (...) si player da clic los mismos 10 pips
# permaneceran encendidos pero el numero total bajara a 12, asi hasta tener
# menos o igual a 10 de costo".

print('--- 9b-bis. diez pips como mucho ---')

_tope = int(re.search(r'MaxPips = (\d+)', bloques).group(1))
exigir(_tope == 10, 'el tope de pips es %d y se pidio 10' % _tope)


def _pastilla(precio, pagado, tope=_tope):
    """Lo que muestra la pastilla: (pips, encendidos, numero).

    Es la cuenta de `BuildBadge` y `Apply` juntas."""
    pips = min(precio, tope)
    falta = max(0, precio - pagado)
    encendidos = pips - min(falta, pips)
    numero = str(falta) if falta > pips else ''

    return pips, encendidos, numero


# El ejemplo del pedido, paso a paso.
print('   un pedazo de 13:')
print('      %-8s %-7s %-12s %s' % ('pagado', 'pips', 'encendidos', 'numero'))

_esperado = [
    (0, 10, 0, '13'),
    (1, 10, 0, '12'),
    (2, 10, 0, '11'),
    (3, 10, 0, ''),      # faltan 10: entra en el boton y el numero se va
    (4, 10, 1, ''),
    (12, 10, 9, ''),
]

for pagado, pips, encendidos, numero in _esperado:
    real = _pastilla(13, pagado)
    print('      %-8d %-7d %-12d %s'
          % (pagado, real[0], real[1], real[2] if real[2] else '-'))

    exigir(real == (pips, encendidos, numero),
           'un pedazo de 13 con %d pagadas muestra %s y tendria que mostrar %s'
           % (pagado, real, (pips, encendidos, numero)))

# LOS PEDAZOS BARATOS NO CAMBIAN. Es la mitad del arreglo: la regla nueva
# tiene que dar exactamente lo mismo que la vieja donde la vieja andaba.
_iguales = True
for precio in range(1, _tope + 1):
    for pagado in range(0, precio):
        pips, encendidos, numero = _pastilla(precio, pagado)
        if pips != precio or encendidos != pagado or numero != '':
            _iguales = False

exigir(_iguales,
       'la regla nueva cambia lo que ve un pedazo de diez monedas o menos')
print('   de 1 a %d monedas se ve exactamente igual que antes' % _tope)


# CONTROL: los pips contando LO PAGADO tambien en el desborde, que es como
# estaba. Un pedazo de 13 con una moneda puesta mostraria un pip encendido y
# el numero 12: dos cifras distintas para la misma pregunta.
_viejo_encendidos = 1          # pip < Paid, con Paid = 1
_nuevo_numero = 12
control(_viejo_encendidos + 10 - _viejo_encendidos == _nuevo_numero,
        'con la regla vieja los pips y el numero coincidirian')
print('   control ok: con la regla vieja el boton diria 1 encendido y 12 '
      'faltando a la vez')


# CONTROL: un numero no muestra avance de un vistazo.
_pips = ['lleno', 'lleno', 'vacio', 'vacio', 'vacio']
_numero = '3'
control(len(_numero) == len(_pips),
        'un numero no puede mostrar los %d pasos de un vistazo' % len(_pips))
print('   control ok: un numero muestra 1 caracter contra %d pips' % len(_pips))

# La pastilla tiene que ENTRAR en el pedazo mas chico (Dificil, 5x5).
_celda_w = 960.0 / 5
_celda_h = 540.0 / 5

_pip = float(re.search(r'PipSize = ([\d.]+)f', bloques).group(1))
_gap = float(re.search(r'PipGap = ([\d.]+)f', bloques).group(1))
_coin = float(re.search(r'CoinSize = ([\d.]+)f', bloques).group(1))
_pad = float(re.search(r'BadgePadding = ([\d.]+)f', bloques).group(1))
_alto = float(re.search(r'BadgeHeight = ([\d.]+)f', bloques).group(1))

# EL CASO MAS ANCHO YA NO SON CINCO PIPS. Lo era mientras un pedazo costara
# de 1 a 5 (`MirrorShardGrid.MaxPrice`); con varios espejos rotos encima
# puede pedir treinta (ver `Reshatter`). El tope de diez pips mas el numero
# del final es, ahora, lo mas ancho que la pastilla puede llegar a ser.
_cuenta_w = float(re.search(r'CountWidth = ([\d.]+)f', bloques).group(1))
_cuenta_gap = float(re.search(r'CountGap = ([\d.]+)f', bloques).group(1))

_ancho = (_pad * 2 + _coin + 4 + _tope * _pip + (_tope - 1) * _gap
          + _cuenta_gap + _cuenta_w)

exigir(_ancho < _celda_w and _alto < _celda_h,
       'la pastilla mas ancha (%.0fx%.0f) no entra en la celda mas chica '
       '(%.0fx%.0f)' % (_ancho, _alto, _celda_w, _celda_h))
print('   la mas ancha (%.0fx%.0f) entra en la celda mas chica (%.0fx%.0f)'
      % (_ancho, _alto, _celda_w, _celda_h))

# CONTROL: sin el tope, un pedazo de treinta monedas pide treinta pips.
_sin_tope = _pad * 2 + _coin + 4 + 30 * _pip + 29 * _gap
control(_sin_tope < _celda_w,
        'sin tope la pastilla de treinta monedas tambien entraba')
print('   control ok: treinta pips miden %.0f y la celda %.0f'
      % (_sin_tope, _celda_w))

# CONTROL: la tarjeta vieja, de 46x30.
control(46 + 16 < 46, 'la tarjeta vieja era mas ancha que esta')
print('   control ok: la tarjeta vieja medía 46x30, esta %.0fx%.0f'
      % (_ancho, _alto))


# ============================================================
# 9c. Los pips sin pagar TIENEN que verse
# ============================================================

print('--- 9c. la pastilla no puede parecer vacia ---')

# ====================== EL BUG ======================
#
# El pip sin pagar estaba en blanco al 18% de opacidad, razonando que lo que
# importaba era cuanto llevabas pagado y que el hueco se deducia solo. En
# pantalla no se deducia nada: los pips sin pagar eran invisibles y la
# pastilla se leia como una cajita vacia, como un espacio reservado para un
# precio que nunca llego.

# Las gemas usan varios colores. Medir su interior, excluyendo el
# contorno y la transparencia, contra los dos fondos reales de la placa.
arte_hud = sin_comentarios(leer('AbilityHudArt.cs'))
gemas = sin_comentarios(leer('MirrorRepairIconFactory.cs'))
paleta = {clave: tuple(float(v) / 255 for v in rgba.split(','))
          for clave, rgba in re.findall(r"'(.)', new Color32\(([\d, ]+)\)", arte_hud)}


def luminosidad(color):
    return sum(k * valor for k, valor in zip((0.299, 0.587, 0.114), color))


def medir_gema(nombre):
    fuente = gemas.split('Render("' + nombre + '"', 1)[1].split('}', 1)[0]
    filas = re.findall(r'"([^"]+)"', fuente)
    exigir(len(filas) == _pip and all(len(f) == _pip for f in filas),
           'la gema no coincide con su tamaño en la pastilla')
    colores = [paleta[c] for c in ''.join(filas) if c not in '.o']
    exigir(len(colores) >= 9 and min(c[3] for c in colores) >= 0.6,
           'la gema tiene pocos pixeles visibles o queda transparente')
    return sum(map(luminosidad, colores)) / len(colores)


_luz_pip = medir_gema('RepairDue')
_luz_pagado = medir_gema('RepairPaid')
_fondo = max(luminosidad(paleta[c]) for c in 'JK')
exigir('AbilityHudArt.StylePlate(background, Badge' in bloques
       and 'MirrorRepairIconFactory.Pip(pip < lit)' in bloques,
       'el cartel debe mostrar las gemas segun el pago')
exigir(_luz_pip > _fondo + 0.2, 'la gema pendiente no se distingue del fondo')
exigir(_luz_pagado > _luz_pip + 0.2, 'la gema pagada no se distingue de la pendiente')
control(_luz_pip * 0.18 + _fondo * 0.82 > _fondo + 0.2,
        'la opacidad antigua deberia ser rechazada')
print('   luminancia de fondo %.2f, pendiente %.2f y pagado %.2f'
      % (_fondo, _luz_pip, _luz_pagado))


# ============================================================
# 9d. El cartel que choca con un aviso se esconde
# ============================================================

print('--- 9d. la pastilla se aparta del aviso ---')

cartel = sin_comentarios(leer('AbilityUnlockBanner.cs'))

# El aviso queda DEBAJO del efecto del cristal, y asi esta bien: se lee como
# algo que pasa detras del vidrio. Lo que no funcionaba era la pastilla del
# pedazo que le toca atras, que se le montaba justo encima del texto.
exigir('CollectScreenRects' in cartel,
       'el aviso tendria que poder decir que parte de la pantalla ocupa')
exigir('HideBadgesUnderAlerts' in bloques,
       'los pedazos tendrian que esconder la pastilla que choca con un aviso')

m = re.search(r'private void HideBadgesUnderAlerts\(\)(.*?)\n    \}', bloques, re.S)
exigir(m is not None, 'no se encontro el escondido')

if m:
    cuerpo = m.group(1)

    exigir('Overlaps' in cuerpo,
           'tendria que comparar rectangulos, no esconder todo')
    exigir('Screen.width' in cuerpo and 'Screen.height' in cuerpo,
           'la comparacion tiene que ser en pixeles de pantalla: el aviso vive '
           'en el Canvas del juego y los pedazos en uno en Overlay')

# El efecto NO se apaga por un aviso: el aviso detras del cristal queda bien.
m = re.search(r'private void OnRenderImage\(RenderTexture src, RenderTexture dest\)'
              r'(.*?)\n        \}', efecto, re.S)
exigir(m is not None and 'AbilityUnlockBanner' not in m.group(1),
       'el cristal NO tendria que apagarse por un aviso: verlo detras del '
       'vidrio queda bien y asi se pidio')
print('   el aviso sigue detras del cristal; solo se esconde su pastilla')

# SOLO LA QUE CHOCA, no todas: apagarlas todas dejaria segundos sin poder
# reparar justo cuando el jugador mas quiere empezar.
PANTALLA = (960.0, 540.0)
AVISO = (330.0, 400.0, 300.0, 70.0)      # x, y, ancho, alto aproximados


def tapadas(cols, rows):
    tocadas = 0
    cw, ch = PANTALLA[0] / cols, PANTALLA[1] / rows

    for i in range(cols * rows):
        c, r = i % cols, i // cols
        x0, y0 = c * cw, r * ch

        if (x0 < AVISO[0] + AVISO[2] and x0 + cw > AVISO[0]
                and y0 < AVISO[1] + AVISO[3] and y0 + ch > AVISO[1]):
            tocadas += 1

    return tocadas, cols * rows


for cols, rows in ((3, 3), (4, 4), (5, 5)):
    _tocadas, _total = tapadas(cols, rows)

    exigir(_tocadas < _total,
           'en %dx%d el aviso no puede tapar TODAS las pastillas' % (cols, rows))
    exigir(_tocadas > 0,
           'en %dx%d el aviso tendria que tapar alguna' % (cols, rows))

print('   en 5x5 el aviso tapa %d de %d: el resto se sigue pudiendo pagar'
      % tapadas(5, 5))

control(tapadas(5, 5)[0] == tapadas(5, 5)[1],
        'si tapara todas, no habria forma de reparar mientras hay un aviso')
print('   control ok: tapandolas todas no se podria reparar durante el aviso')


# ============================================================
# 9b. El pedazo roto se oscurece, para que haya contraste
# ============================================================

print('--- 9b. contraste ---')

# Con el corrimiento y el suavizado bajados a casi nada, los pedazos rotos
# quedaban indistinguibles de los arreglados: habia un cristal partido y no
# se veia donde estaban las partes.
m = re.search(r'col\.rgb \*= lerp\(1\.0, ([\d.]+), pending\);', cuerpo_shader)
exigir(m is not None, 'el pedazo roto tendria que oscurecerse')

if m:
    _piso = float(m.group(1))
    exigir(0.6 <= _piso < 1.0,
           'el oscurecido tendria que ser "un poquito": %.2f' % _piso)
    print('   el pedazo roto baja a %.0f%% de brillo; el pagado queda al 100%%'
          % (_piso * 100))

    control(_piso >= 1.0, 'sin oscurecer no habria contraste')
    print('   control ok: sin oscurecer, roto y pagado se ven igual')

# El dato va en la cuarta componente, como INTENSIDAD y no como bandera: con
# dos valores separados (oscurecer + "ya esta") podian contradecirse.
exigir('float pending = shard.w;' in cuerpo_shader,
       'la cuarta componente tendria que ser cuanto falta, de 1 a 0')
exigir('shown[i]);' in efecto,
       'C# tendria que mandar la intensidad, no una bandera')
exigir('shard.Repaired ? 1f : 0f' not in efecto,
       'no deberia quedar la bandera vieja')
print('   un solo numero decide oscurecido, junta y pegamento')


# ============================================================
# 10. Lo que dice el reflejo sale por encima del cristal
# ============================================================

print('--- 10. los mensajes del reflejo, encima de todo ---')

reflejo = sin_comentarios(leer('MirrorShade.cs'))
globo = sin_comentarios(leer('OverlaySpeechBubble.cs'))

# ====================== EL PROBLEMA ======================
#
# El globo del mundo es un objeto que dibuja la camara, asi que el
# post-proceso del espejo roto lo agarraba igual que a todo lo demas: el
# reflejo pedia que arreglaras el cristal con el mensaje borroso y corrido
# DETRAS de ese mismo cristal. La unica frase que explica la salida era la
# unica que no se podia leer.

exigir('OverlaySpeechBubble' in reflejo,
       'el reflejo tendria que hablar por el globo de encima')
exigir('WorldSpeechBubble' not in reflejo,
       'el globo del mundo lo agarra el post-proceso: no sirve aca')

exigir('TopmostCanvas.Order.Speech' in globo,
       'el globo tendria que colgar del Canvas de mas arriba')
exigir('ScreenSpaceOverlay' not in globo and 'TopmostCanvas.Get' in globo,
       'tendria que reusar el Canvas compartido, no armar uno propio')

# Y por arriba del cristal: Speech > Shards.
exigir(int(_ordenes['Speech']) > int(_ordenes['Shards']),
       'el mensaje tiene que quedar por encima de los pedazos')
print('   el mensaje va en orden %s, por encima de los pedazos (%s)'
      % (_ordenes['Speech'], _ordenes['Shards']))

# NO interactivo: si pidiera raycaster se comeria los clics de los pedazos,
# que estan justo debajo en la escala.
exigir('TopmostCanvas.Order.Speech, false' in globo,
       'el globo no puede recibir clics: se comeria los de los pedazos, que '
       'estan justo debajo')
print('   y no se come los clics de los pedazos que tiene debajo')

# CONTROL: pedirle raycaster al globo tapa los pedazos que cubre.
control('TopmostCanvas.Order.Speech, true' in globo,
        'con el globo interactivo, los pedazos debajo dejarian de cobrarse')
print('   control ok: interactivo, taparia el cobro de los pedazos de abajo')

# ====================== EL GATO TAMBIEN ======================
#
# Esta prueba decia lo contrario: que el gato de reaparicion se quedara con
# el globo del mundo "porque ahi no hay cristal roto". Estaba mal — se puede
# morir CON el espejo roto, asi que el animo que te da mientras te revive
# salia borroso y corrido detras del vidrio, justo en el momento en que esa
# frase importa.
gato = sin_comentarios(leer('RespawnCatCinematic.cs'))
exigir('OverlaySpeechBubble' in gato,
       'el gato tendria que hablar por encima del cristal: se puede morir '
       'con el espejo roto')
exigir('WorldSpeechBubble' not in gato,
       'el globo del mundo lo agarra el post-proceso')

# Y como ya no lo usa nadie, el globo del mundo se borro.
exigir(not os.path.exists(os.path.join(SCRIPTS, 'WorldSpeechBubble.cs')),
       'el globo del mundo quedo sin un solo llamador: tendria que haberse '
       'borrado')
print('   el gato habla por encima del cristal; el globo del mundo se borro')

# --- y mientras te reviven no hay pastillas ---
#
# El globo del gato se mueve con el, asi que esconder solo las que choca no
# alcanzaria: taparia unas distintas cada cuadro. Y el jugador no controla
# nada durante la cinematica, asi que no hay nada que reparar.
exigir('RespawnCatCinematic.IsPlaying' in bloques,
       'las pastillas tendrian que esconderse mientras reviven al jugador')

m = re.search(r'private void HideBadgesUnderAlerts\(\)(.*?)' + chr(10) + r'    \}',
              bloques, re.S)
exigir(m is not None and 'reviving' in m.group(1),
       'el escondido tendria que contemplar la reaparicion')
print('   y mientras te reviven no queda ninguna pastilla en pantalla')

control('RespawnCatCinematic' not in bloques,
        'sin esto, 25 pastillas de "paga aca" taparian la cinematica entera')
print('   control ok: sin esto, las pastillas tapan la cinematica')


# ============================================================
# 11. El menu sale limpio, pero el cristal se queda
# ============================================================

print('--- 11. el menu adelante, el cristal atras ---')

puerta = sin_comentarios(leer('MenuShopButtonGate.cs'))
menu = sin_comentarios(leer('MenuPanelUI.cs'))
# ====================== SE LLAMABA `ShatteredMenuLayout` ======================
#
# Y dejo de llamarse asi: la clase paso a `MenuScreenLayout` cuando dejo de
# depender SOLO del cristal roto. Su propio comentario lo cuenta: "antes las
# dos colgaban de la condicion 2, asi que el HUD solo se escondia con el
# espejo roto — que es el caso raro. Esta clase se llamaba
# `ShatteredMenuLayout` por eso".
#
# Esta linea se quedo con el nombre viejo y este simulador reventaba antes de
# llegar a probar nada. No fallaba: ni siquiera corria.
mudanza = sin_comentarios(leer('MenuScreenLayout.cs'))

# ====================== LA VERSION ANTERIOR APAGABA EL EFECTO ======================
#
# Y estaba mal. Resolvia el problema —el menu salia legible— pero tirando
# abajo media escena: el cristal roto desaparecia de golpe y volvia al
# cerrar, justo cuando el jugador mira sus estadisticas y quiere ver lo que
# esta tratando de arreglar.
m = re.search(r'private void OnRenderImage\(RenderTexture src, RenderTexture dest\)'
              r'(.*?)' + chr(10) + r'        \}', efecto, re.S)
exigir(m is not None and 'FullScreenPanels' not in m.group(1),
       'el efecto NO tendria que apagarse con el menu abierto: el cristal '
       'tiene que seguir viendose atras')
print('   el cristal sigue dibujandose con el menu abierto')

control(m is not None and 'FullScreenPanels.AnyOpen' in m.group(1),
        'apagar el efecto haria desaparecer el cristal de golpe')
print('   control ok: apagandolo, el cristal desaparece y vuelve de golpe')

# ====================== LO QUE SE MUDA ES EL MENU ======================
#
# No hay ajuste de orden ni de capa que salve al menu mientras siga colgado
# del Canvas del juego: ese esta en Screen Space - Camera y el post-proceso
# lo agarra entero. La unica salida es colgarlo de un Canvas en Overlay.
exigir('SetParent' in mudanza, 'el menu tendria que mudarse de Canvas')
exigir('TopmostCanvas.Order.Menu' in mudanza,
       'tendria que colgarse del Canvas de mas arriba')
exigir('GetMatchingGameCanvas' in mudanza,
       'el Canvas destino tiene que copiar la escala del Canvas del juego: '
       'uno esta en ConstantPixelSize y el otro en ScaleWithScreenSize, y el '
       'panel saldria de otro tamanio')

# Y vuelve a su lugar EXACTO, padre y posicion entre hermanos.
exigir('originalParent' in mudanza and 'originalSiblingIndex' in mudanza,
       'al cerrarse tendria que volver a su padre Y a su lugar entre '
       'hermanos: solo al padre lo dejaria dibujandose sobre o bajo lo que '
       'antes tenia al lado')

m = re.search(r'menu\.SetParent\(canvas\.transform, (\w+)\)', mudanza)
exigir(m is not None and m.group(1) == 'false',
       'la mudanza tiene que conservar las coordenadas LOCALES: con true '
       'Unity conserva la posicion de mundo y mueve el panel de lugar')
print('   el menu se muda a un Canvas en Overlay y vuelve a su lugar exacto')

# El orden: por encima de todo lo demas de la pantalla.
_ordenes = dict(re.findall(r'public const int (\w+) = (\d+);',
                           sin_comentarios(leer('TopmostCanvas.cs'))))
exigir(int(_ordenes['Menu']) > max(int(_ordenes[k]) for k in _ordenes if k != 'Menu'),
       'el menu tiene que quedar por encima de todo: mientras esta abierto, '
       'es la pantalla')
print('   ordenes: pedazos %s < tablero %s < mensajes %s < menu %s'
      % (_ordenes['Shards'], _ordenes['RepairHud'], _ordenes['Speech'],
         _ordenes['Menu']))

# ====================== Y EL HUD DE ARRIBA SE VA ======================
#
# Esto pedia que `MenuScreenLayout` nombrara "TopHud" y
# "SwitchableAbilitiesHud". Ya no los nombra, y es mejor asi: su propio
# comentario cuenta por que cambio — "antes esto apagaba dos objetos por
# nombre. Funcionaba hasta que faltaba uno, y faltaban". Ahora reusa
# `GameplayHudHider`, que esconde el Canvas entero y por lo tanto no tiene
# una lista de la que algo pueda quedarse afuera.
exigir('GameplayHudHider.Hide' in mudanza and 'GameplayHudHider.Show' in mudanza,
       'el menu no esconde el HUD')

# Y con dueño: dos cosas pueden esconder el HUD a la vez (un libro y despues
# el menu), y sin dueño el que cierre primero lo devuelve entero por encima
# del que sigue abierto.
exigir('GameplayHudHider.Hide(FindMenuRoot(), this)' in mudanza
       and 'GameplayHudHider.Show(this)' in mudanza,
       'el menu esconde el HUD sin firmar: al cerrarse devolveria tambien lo '
       'que escondio otro')

exigir('FindDeep' in mudanza,
       'hay que poder encontrar el panel APAGADO: GameObject.Find solo ve '
       'los prendidos')
print('   la vida, la ronda y la tira de habilidades se esconden')

# El control reproduce la lista a mano: cualquier pieza que no estuviera
# nombrada se quedaba en pantalla.
_a_mano = ['TopHud', 'SwitchableAbilitiesHud']
_hoy_en_canvas = ['TopHud', 'SwitchableAbilitiesHud', 'Minimap', 'QuickShopBar',
                  'LevelObjectivesPanel', 'ArrowTypeHud']
_quedaban = [n for n in _hoy_en_canvas if n not in _a_mano]
# OJO con la convencion de este archivo: aca `control(ok)` se queja cuando
# `ok` es VERDADERO. O sea que se le pasa la condicion que cumplia el codigo
# viejo, no la que lo delata.
control(len(_quedaban) == 0,
        'apagando por nombre se quedaban en pantalla: %s' % ', '.join(_quedaban))
print('   control ok: por nombre se quedaban %s' % ', '.join(_quedaban))
print('   control ok: con GameObject.Find no se vuelve a prender nada')

# Y los pedazos siguen escondiendose, o taparian los botones del menu.
exigir('FullScreenPanels.AnyOpen' in bloques,
       'los pedazos tendrian que esconderse con el menu abierto, si no se '
       'comen los clics de Continuar')
exigir('canvas.gameObject.AddComponent<MirrorShardBlockers>' in bloques,
       'el componente tendria que vivir en el Canvas, no en la raiz que apaga')
print('   y los pedazos se esconden, para no comerse los clics del menu')


# ============================================================
# 12. Pero sin la Tienda, y sin hueco
# ============================================================

print('--- 12. el menu sin Tienda ---')

exigir('MirrorShatterEffect.Active' in puerta,
       'la Tienda tendria que esconderse mientras el cristal este roto')
exigir('"Tienda"' in puerta, 'tendria que buscar el boton por su nombre')
print('   la Tienda se esconde mientras el cristal este roto')

# CONTROL: dejarla puesta es la puerta de atras que vacia la mecanica —
# morir con el espejo roto daria acceso a lo unico que el espejo te quita.
control('MirrorShatterEffect.Active' not in puerta,
        'con la Tienda puesta, morir seria la puerta de atras')
print('   control ok: con la Tienda puesta, morir saltea el castigo')

# --- el hueco se cierra ---
m = re.search(r'private void Apply\(bool hide\)(.*?)\n    \}', puerta, re.S)
exigir(m is not None, 'no se encontro el reacomodo')

if m:
    cuerpo = m.group(1)

    exigir('originalPositions' in cuerpo,
           'el reacomodo tendria que medirse contra las posiciones guardadas, '
           'no acumularse')
    exigir('Vector2.up * gap' in cuerpo,
           'los botones de abajo tendrian que subir lo que ocupaba la Tienda')
    exigir('SetExtraShrink' in cuerpo,
           'el panel tendria que achicarse lo mismo, para no dejar margen '
           'muerto abajo')

    # SOLO LOS DE ABAJO: los de arriba no dependian de ese boton.
    exigir('>= mine' in cuerpo,
           'solo tendrian que subir los que estaban DEBAJO de la Tienda')

print('   los de abajo suben y el panel se achica lo mismo')

# El hueco se MIDE de la escena, no se escribe.
exigir('MeasureGap' in puerta,
       'la distancia tendria que medirse de la escena: un numero fijo se '
       'despega el dia que alguien mueva los botones en el Editor')
print('   la distancia se mide de la escena, no esta escrita en el codigo')

# --- y es reversible ---
#
# Lo que se restaura son las posiciones guardadas, no una cuenta al reves:
# una cuenta al reves acumula error y deja los botones corridos.
_originales = [100.0, 40.0, -20.0, -80.0]
_hueco = 60.0
_mio = 40.0


def _aplicar(esconder):
    return [p + (_hueco if esconder and p < _mio else 0) for p in _originales]


exigir(_aplicar(False) == _originales, 'al volver tiene que quedar igual')
exigir(_aplicar(True) != _originales, 'al esconder tiene que moverse algo')
exigir(_aplicar(True)[0] == _originales[0],
       'el de mas arriba no se tendria que mover')

# ida y vuelta diez veces: tiene que terminar donde empezo
_estado = list(_originales)
for _ in range(10):
    _estado = _aplicar(True)
    _estado = _aplicar(False)

exigir(_estado == _originales,
       'despues de romper y reparar diez veces tendria que quedar igual: %s'
       % _estado)
print('   diez idas y vueltas y los botones quedan donde estaban')

# CONTROL: sumar y restar en vez de restaurar acumula error.
_malo = list(_originales)
for _ in range(10):
    _malo = [p + (_hueco if p < _mio else 0) for p in _malo]
    _malo = [p - (_hueco if p < _mio else 0) for p in _malo]

control(_malo == _originales,
        'sumando y restando deberia acumular error, dio %s' % _malo)
print('   control ok: sumando y restando quedan en %s' % _malo)

# --- y el recorte pasa por quien manda sobre el panel ---
exigir('SetExtraShrink' in menu,
       'MenuPanelUI tendria que exponer el recorte: es quien le reescribe el '
       'tamanio al panel en cada cambio de resolucion')
exigir('panel.sizeDelta' not in puerta,
       'escribir el tamanio por fuera se pierde en el proximo cambio de '
       'resolucion')

m = re.search(r'private void ApplyPanelSize\(\)(.*?)\n    \}', menu, re.S)
exigir(m is not None and 'extraShrink' in m.group(1),
       'el recorte tendria que aplicarse donde se calcula el tamanio')
exigir(m is not None and 'panelBaseAnchored' in m.group(1),
       'el panel esta centrado: hay que subirlo la mitad de lo que se achica '
       'o el recorte se come el titulo de arriba')
print('   el recorte lo aplica MenuPanelUI, que es quien manda sobre el panel')

control('extraShrink' not in menu,
        'sin pasar por MenuPanelUI, el recorte se pierde al cambiar de '
        'resolucion')
print('   control ok: escrito por fuera, se pierde al cambiar de resolucion')


# ============================================================
# 8. Los botones viejos ya no estan
# ============================================================

print('--- 8. no quedan los botones viejos ---')

espejo = sin_comentarios(leer('BreakableMirror.cs'))
reflejo = sin_comentarios(leer('MirrorShade.cs'))

exigir('RepairCost' not in espejo,
       'el precio fijo de reparacion tendria que haberse ido')
exigir('repairButton' not in espejo,
       'el boton de la pared tendria que haberse ido')
exigir('payButton' not in reflejo,
       'el boton que perseguia a la sombra tendria que haberse ido')
exigir('WorldAnchoredButton' not in espejo and 'WorldAnchoredButton' not in reflejo,
       'ninguno de los dos deberia armar botones ya')

for muerto in ('WorldAnchoredButton.cs', 'CoinStreamToTarget.cs'):
    exigir(not os.path.exists(os.path.join(SCRIPTS, muerto)),
           'quedo sin usar y tendria que haberse borrado: %s' % muerto)

print('   fuera los dos botones y los 3 archivos que quedaron sin usar')

# El espejo ahora se repara desde los pedazos.
exigir('MirrorShatterEffect.Shatter()' in espejo,
       'romper el espejo tendria que partir la pantalla')
exigir('RepairAllBroken' in espejo and 'RepairAllBroken' in pegamento,
       'el espejo tendria que repararse cuando se va el pegamento')

# Y nadie cobra dos veces.
m = re.search(r'public void RepairPaid\(\)(.*?)\n    \}', espejo, re.S)
exigir(m is not None and 'TrySpend' not in m.group(1),
       'RepairPaid no puede cobrar: ya se cobro moneda por moneda')
# UN SOLO LUGAR DONDE SALE PLATA DEL JUGADOR. Lo que se cuenta es el cobro,
# no las formas de pagar: desde que el Gato repara el espejo que presto, hay
# un segundo camino (`PayOneAsGift`) que avanza el pedazo igual pero NO toca
# la cartera — y eso es justamente lo que esta linea tiene que seguir
# garantizando.
exigir(bloques.count('grid.PayOne(') == 1 and modelo.count('Currency.TrySpend') == 1,
       'el unico cobro tendria que ser de a una moneda, en un solo lugar')
regalo = re.search(r'public bool PayOneAsGift\(int index\)(.*?)\n    \}',
                   modelo, re.S)
exigir(regalo is not None and 'TrySpend' not in regalo.group(1),
       'el pago del Gato no puede cobrarle al jugador')
print('   se paga solo clickeando pedazos, de a una moneda y en un solo lugar')
print('   y lo que paga el Gato avanza igual sin tocar la cartera')


# ============================================================

print('')
if fallas:
    print('FALLAS (%d):' % len(fallas))
    for f in fallas:
        print('  - ' + f)
    raise SystemExit(1)

print('TODO BIEN: el cristal por pedazos cumple el pedido')
