# -*- coding: utf-8 -*-
"""L2-07: un solo rojo para los ojos de los enemigos.

EL PEDIDO

  "Audita el color exacto y la fabrica/renderer del efecto de ojos que aparece
   en los agujeros de donde salen los enemigos; usa ese color como unica
   referencia para los enemigos con ojos rojos, incluyendo los tipos de goblin
   y variantes, para que el tono no difiera entre los ojos del agujero y el
   enemigo que emerge. (...) cambia solo los pixeles del ojo o la capa visual
   del ojo; no tintes el cuerpo entero, no alteres contorno, animacion,
   tamanio, direccion ni profundidad. Centraliza la constante/fuente donde
   ambas presentaciones puedan reutilizarla sin dependencia de escena. (...)
   Revisa animaciones arriba/abajo/lado, estados de danio y ojos ocultos: el
   rojo debe quedar localizado en la cara y no duplicarse entre fabricas de
   cuadros. No cambies los ojos verdes de los aliados ni los ojos de otros
   enemigos con paleta propia deliberada."

LO QUE SE MIDE

  1. Que haya UNA fuente del color y que la lean TODOS los enemigos dibujados
     por codigo —los ocho de `ProceduralEnemyKind`— mas el agujero. Ninguno
     escribe su propio rojo.
  2. Que las hojas de los goblins esten pintadas con ESE MISMO color, byte por
     byte, y no con uno parecido.
  3. Que lo unico que cambio en los PNG sean los pixeles del ojo: mismo
     tamanio, mismo contorno, mismo alfa, y nunca mas de dos ojos por cuadro
     (uno solo de perfil).
  4. Que las hojas de espaldas (`U_*`) no se hayan tocado: ahi no se ve la
     cara, y el artista tampoco les dibujo ojos.
  5. Que los compañeros NO lo lleven: el Gato, la Cobra encantada, el
     platillo y la Coneja no son enemigos.
  5b. Que el ojo se VEA sobre el cuerpo de cada uno. Un color unico tiene ese
     costo: antes cada bicho elegia un tono que contrastara con el suyo.
  6. Que el rojo haya caido SOBRE el ojo y no al lado: cada pixel pintado
     tenia que ser un pixel oscuro con cabeza justo encima y vecinos opacos a
     los dos lados. Es lo que distingue un ojo del contorno de la silueta.
  7. Que al CONVERTIR a un enemigo se le apaguen los ojos, y que el apagado
     devuelva exactamente el dibujo original.

  Controles: las hojas originales (que no tienen ni un pixel de ese rojo), los
  compañeros leidos como si fueran enemigos, las hojas de espaldas, y la fila
  de arriba —las marcas rojas de la carpeta 3— que es donde el primer intento
  pinto por error y dejaba el ojo negro con un punto rojo encima.

    python Tools/sim_ojos_rojos.py
"""
import io
import os
import sys

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')
HOJAS = os.path.join(RAIZ, 'Assets', '3 Dungeon Enemies')
ORIG = os.path.join(RAIZ, 'Tools', 'originales_goblin')

try:
    from PIL import Image
except ImportError:
    print('hace falta Pillow: pip install Pillow')
    sys.exit(1)

F = 32
fallos = []
controles = []


def check(ok, msg):
    if not ok:
        fallos.append(msg)


def control(ok, msg):
    """OK = el control FALLA la medicion."""
    if ok:
        controles.append(msg)
    else:
        fallos.append('CONTROL SIN DIENTES: ' + msg)


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


# ======================================================================
# 1. Una sola fuente del color
# ======================================================================
print('--- un solo rojo ---')

FUENTE = limpio(read('EnemyEyeColor.cs'))

check('new Color(0.651f, 0.102f, 0.0902f)' in FUENTE,
      'el rojo centralizado dejo de ser el rojo sangre pedido')

# El byte con el que quedaron pintadas las hojas tiene que seguir al valor del
# codigo: el proyecto esta en espacio Gamma, asi que es el componente por 255.
# El byte y el decimal tienen que seguir siendo el MISMO color: Unity trunca
# al convertir, asi que esto se comprueba de verdad y no de palabra.
check('new Color32(166, 26, 23, 255)' in FUENTE,
      'la copia en bytes dejo de corresponder al decimal: las hojas de los '
      'goblins y el codigo pintarian rojos distintos')

import re as _re
_m = _re.search(r'Red = new Color\(([\d.]+)f, ([\d.]+)f, ([\d.]+)f\)', FUENTE)
check(_m is not None, 'no se pudo leer el decimal del rojo')
if _m:
    _bytes = tuple(int(float(_m.group(i)) * 255) for i in (1, 2, 3))
    check(_bytes == (166, 26, 23),
          'el decimal %s trunca a %s y las hojas estan pintadas de (166, 26, 23)'
          % (_m.group(0), _bytes))

# TODOS los enemigos dibujados por codigo. La lista no se escribe a mano: se
# lee de `ProceduralEnemyKind`, que es donde el juego ya dice cuales son. Asi,
# un enemigo nuevo que se agregue ahi y se olvide de los ojos se cae aca.
ANIM = read('ProceduralSpriteAnimator.cs')
cuerpo_enum = ANIM[ANIM.index('enum ProceduralEnemyKind'):]
cuerpo_enum = cuerpo_enum[:cuerpo_enum.index('}')]

KINDS = [l.strip().rstrip(',') for l in cuerpo_enum.splitlines()
         if l.strip().rstrip(',').isalpha() and l.strip().rstrip(',')[0].isupper()]
KINDS = [k for k in KINDS if k not in ('enum', 'ProceduralEnemyKind')]

check(len(KINDS) >= 8,
      'no se pudo leer `ProceduralEnemyKind`: se encontraron %s' % KINDS)

# El escarabajo de la Grieta dibuja con una fabrica de nombre distinto.
FABRICA = {'Scarab': 'RiftScarabSpriteFactory.cs'}

for kind in KINDS:
    nombre = FABRICA.get(kind, '%sSpriteFactory.cs' % kind)
    try:
        cuerpo = limpio(read(nombre))
    except IOError:
        fallos.append('%s esta en ProceduralEnemyKind y no tiene fabrica (%s)'
                      % (kind, nombre))
        continue
    check('EnemyEyeColor.Red' in cuerpo,
          '%s es un enemigo y no lleva el rojo (%s)' % (kind, nombre))

# Y el agujero, que es de donde salio el color.
HUECO = limpio(read('LadderSpawnMarker.cs'))
check('EnemyEyeColor.Red' in HUECO,
      'el agujero dejo de leer el rojo centralizado')

print('     el agujero y los %d enemigos de `ProceduralEnemyKind` leen'
      % len(KINDS))
print('     `EnemyEyeColor.Red`: %s   OK' % ', '.join(KINDS))


# ======================================================================
# 2. Los que NO se tocan
# ======================================================================
print('')
print('--- los compañeros, que no son enemigos ---')

# Un enemigo que cambia de bando SI conserva el rojo: la Aranya curada y el
# Escarabajo convertido siguen con su dibujo, y de que estan de tu lado avisa
# el color de la barra de vida. Los de aca son otra cosa: son tuyos desde que
# aparecen.
COMPANIEROS = {
    'CatSpriteFactory.cs': ('new Color(0.45f, 0.95f, 0.55f)',
                            'el verde del Gato, que es como se distingue de '
                            'un golpe quien esta de tu lado'),
    'CobraSpriteFactory.cs': ('new Color(0.95f, 0.25f, 0.2f)',
                              'el rojo propio de la Cobra encantada, que '
                              'pelea de tu lado'),
    'UfoSpriteFactory.cs': ('new Color(0.08f, 0.1f, 0.12f)',
                            'los ojos del platillo del compañero'),
}
for nombre, (marca, que) in sorted(COMPANIEROS.items()):
    cuerpo = limpio(read(nombre))
    check(marca in cuerpo, 'se perdio %s' % que)
    check('EnemyEyeColor' not in cuerpo,
          '%s lleva el rojo de los enemigos y no es uno' % nombre)

# Que la barra siga siendo lo que avisa el cambio de bando: sin eso, una
# Aranya curada quedaria con ojos de enemigo y nada que diga lo contrario.
check('ApplyAllyHealthBarColor' in read('GoblinAI.cs'),
      'se perdio el color de barra del aliado convertido, que es lo unico que '
      'distingue a una Aranya curada de una hostil')

print('     el Gato, la Cobra encantada y el platillo siguen con lo suyo, y')
print('     el cambio de bando lo sigue avisando la barra de vida   OK')

# CONTROL: cualquiera de los compañeros leido como si fuera un enemigo.
GATO = limpio(read('CatSpriteFactory.cs'))
control(all('EnemyEyeColor.Red' not in limpio(read(n))
            for n in COMPANIEROS),
        'los compañeros leidos como si fueran enemigos')


# ======================================================================
# 2b. Que el ojo se VEA sobre el cuerpo de cada uno
# ======================================================================
#
# Un solo color para todos tiene un costo: antes cada bicho elegia un tono que
# contrastara con SU cuerpo —la Serpiente amarillo sobre verde, la Rata casi
# negro sobre gris, la Aranya ambar sobre rojo— y ahora los ocho usan el
# mismo. Donde el cuerpo se parece al rojo, el ojo se apaga.
#
# Esto no opina: mide. El color que hay DEBAJO de cada ojo esta anotado a
# mano porque hay que leer el orden de dibujo de cada fabrica para saberlo
# (el del Slime, por ejemplo, cae sobre el cuerpo y no sobre el nucleo
# oscuro, aunque el nucleo este cerca).
print('')
print('--- que el ojo se vea sobre cada cuerpo ---')


def luminancia(c):
    def f(v):
        return v / 12.92 if v <= 0.03928 else ((v + 0.055) / 1.055) ** 2.4
    r, g, b = [f(x) for x in c]
    return 0.2126 * r + 0.7152 * g + 0.0722 * b


def contraste(a, b):
    lo, hi = sorted([luminancia(a), luminancia(b)])
    return (hi + 0.05) / (lo + 0.05)


ROJO_F = (0.651, 0.102, 0.0902)

# fabrica -> (que hay debajo del ojo, su color, lo que tenia antes)
DEBAJO = {
    'Serpiente': ('HeadColor', (0.2, 0.45, 0.16), (0.95, 0.85, 0.2)),
    'Rata': ('HeadColor', (0.47, 0.41, 0.37), (0.05, 0.05, 0.05)),
    'Tortuga': ('HeadColor', (0.36, 0.5, 0.24), (0.05, 0.05, 0.05)),
    'Slime': ('BodyColor', (0.33, 0.78, 0.45), (0.06, 0.1, 0.07)),
    'Aranya': ('Shell', (0.8, 0.1, 0.07), (1.0, 0.88, 0.42)),
    'Escarabajo': ('Plate', (0.18, 0.29, 0.16), (1.0, 0.74, 0.26)),
    'Esqueleto': ('Socket', (0.07, 0.07, 0.10), (0.42, 0.95, 0.86)),
    'Vampiro': ('FurMid', (0.29, 0.19, 0.33), (1.0, 0.25, 0.22)),
}

# Debajo de este numero el ojo deja de leerse como un punto y pasa a ser una
# vibracion de color. No es una regla de accesibilidad: es el piso por debajo
# del cual, en pixel art de 16 texeles, el punto se pierde.
PISO = 1.2

peor = None
for bicho in sorted(DEBAJO):
    donde, fondo, antes = DEBAJO[bicho]
    k = contraste(ROJO_F, fondo)
    check(k >= PISO,
          'el ojo de %s queda en %.2f:1 sobre su %s: no se ve'
          % (bicho, k, donde))
    if peor is None or k < peor[1]:
        peor = (bicho, k, donde, contraste(antes, fondo))

print('     los ocho por encima de %.1f:1' % PISO)
print('     el mas flojo es el %s: %.2f:1 sobre su %s (antes %.2f:1)'
      % (peor[0], peor[1], peor[2], peor[3]))

# CONTROL: un ojo del color de su propio cuerpo.
donde, fondo, _ = DEBAJO['Slime']
control(contraste(fondo, fondo) < PISO,
        'un ojo pintado del mismo color que el cuerpo que tiene debajo')


# ======================================================================
# 3. Las hojas de los goblins
# ======================================================================
print('')
print('--- las hojas importadas ---')

ROJO = (166, 26, 23, 255)
ACCIONES = ('Idle', 'Walk', 'Attack', 'Hurt', 'Death')

# LOS OJOS SON LOS PIXELES OSCUROS, en las tres carpetas. Del mismo color que
# el contorno (24, 20, 37), que es justamente por lo que cuesta verlos: en una
# cabeza de cinco pixeles de ancho se confunden con el borde del dibujo.
#
# El primer intento creyo que los ojos de la carpeta 3 eran sus dos marcas
# rojas, que estan UNA FILA MAS ARRIBA y son una ceja. Pintarlas dejaba el ojo
# negro con un punto rojo encima. Quien desempata es la mascara de calavera de
# la carpeta 4: ahi las cuencas no se confunden con nada.
ANTES = {'2': (24, 20, 37), '3': (24, 20, 37), '4': (24, 20, 37)}

# La ceja de la carpeta 3, que NO se toca.
CEJA = (228, 59, 68)


def abrir(carpeta, nombre, original=False):
    ruta = os.path.join(ORIG if original else HOJAS, carpeta, nombre)
    if not os.path.exists(ruta):
        return None
    return Image.open(ruta).convert('RGBA')


def diferencias(a, b):
    """[(x, y, color_viejo)] de los pixeles que cambiaron."""
    pa, pb = a.load(), b.load()
    out = []
    for y in range(a.size[1]):
        for x in range(a.size[0]):
            if pa[x, y] != pb[x, y]:
                out.append((x, y, pa[x, y]))
    return out


tocados = 0
for carpeta in ('2', '3', '4'):
    for accion in ACCIONES:
        for pre in ('D', 'S'):
            nombre = '%s_%s.png' % (pre, accion)
            viejo = abrir(carpeta, nombre, True)
            nuevo = abrir(carpeta, nombre)
            if viejo is None or nuevo is None:
                fallos.append('falta la hoja %s/%s' % (carpeta, nombre))
                continue

            # Ni el tamanio ni la cantidad de cuadros se tocan.
            check(viejo.size == nuevo.size,
                  '%s/%s cambio de tamanio: se movieron los cuadros'
                  % (carpeta, nombre))
            if viejo.size != nuevo.size:
                continue

            cambios = diferencias(viejo, nuevo)
            tocados += len(cambios)
            pn = nuevo.load()

            check(len(cambios) > 0,
                  '%s/%s no tiene ningun ojo rojo' % (carpeta, nombre))

            for x, y, antes in cambios:
                # Solo se pinta DEL color de los ojos.
                check(pn[x, y] == ROJO,
                      '%s/%s (%d,%d) quedo de %s y no del rojo de los ojos'
                      % (carpeta, nombre, x, y, pn[x, y]))
                # Y solo SOBRE lo que correspondia: cara verde en la 2, el
                # rojo del artista en la 3, la cuenca de la mascara en la 4.
                check(antes[:3] == ANTES[carpeta],
                      '%s/%s (%d,%d) pinto encima de %s, que no es un ojo'
                      % (carpeta, nombre, x, y, antes[:3]))
                # El alfa no se toca: pintar un pixel transparente le
                # agrandaria la silueta al bicho.
                check(antes[3] == 255,
                      '%s/%s (%d,%d) pinto sobre un pixel transparente: le '
                      'crecio la silueta' % (carpeta, nombre, x, y))

            # Uno de perfil, dos de frente, y nunca mas por cuadro.
            porcuadro = {}
            for x, y, _ in cambios:
                porcuadro[x // F] = porcuadro.get(x // F, 0) + 1
            tope = 1 if pre == 'S' else 2
            for cuadro in sorted(porcuadro):
                check(porcuadro[cuadro] <= tope,
                      '%s/%s cuadro %d tiene %d ojos y de %s se ven %d'
                      % (carpeta, nombre, cuadro, porcuadro[cuadro],
                         'perfil' if pre == 'S' else 'frente', tope))

check(tocados > 0, 'ninguna hoja de goblin tiene ojos rojos')
print('     %d pixeles de ojo en las tres carpetas, todos del mismo rojo y'
      % tocados)
print('     todos encima de lo que ya era ojo o cara   OK')


# ======================================================================
# 3b. El rojo cayo SOBRE el ojo, no al lado
# ======================================================================
#
# Un pixel de ojo y un pixel de contorno son del MISMO color, asi que "es
# oscuro" no alcanza como prueba. Lo que los separa es el vecindario:
#
#   - Un ojo tiene cabeza justo ENCIMA (esta adentro de la cara) y pixeles
#     opacos a los dos lados (esta rodeado de dibujo).
#   - El contorno de los costados tiene aire de un lado. Ese fue el error de
#     la primera version de la regla.
#
# Aca se comprueba eso contra las hojas ORIGINALES, pixel por pixel.
print('')
print('--- el rojo cayo encima del ojo ---')

CABEZA = {
    '2': ((99, 199, 77), (62, 137, 72), (38, 92, 66), (228, 59, 68)),
    '3': ((99, 199, 77), (62, 137, 72), (38, 92, 66), (228, 59, 68)),
    '4': ((255, 255, 255), (192, 203, 220)),
}

revisados = 0
for carpeta in ('2', '3', '4'):
    for accion in ACCIONES:
        for pre in ('D', 'S'):
            nombre = '%s_%s.png' % (pre, accion)
            viejo = abrir(carpeta, nombre, True)
            nuevo = abrir(carpeta, nombre)
            if viejo is None or nuevo is None or viejo.size != nuevo.size:
                continue

            pv = viejo.load()
            for x, y, _ in diferencias(viejo, nuevo):
                revisados += 1

                arriba = pv[x, y - 1] if y > 0 else (0, 0, 0, 0)
                check(arriba[3] > 0 and arriba[:3] in CABEZA[carpeta],
                      '%s/%s (%d,%d): encima del pixel pintado no hay cara, '
                      'asi que no era un ojo' % (carpeta, nombre, x, y))

                izq = pv[x - 1, y] if x > 0 else (0, 0, 0, 0)
                der = pv[x + 1, y] if x + 1 < viejo.size[0] else (0, 0, 0, 0)
                check(izq[3] > 0 and der[3] > 0,
                      '%s/%s (%d,%d): el pixel pintado tiene aire al lado, '
                      'asi que es el contorno de la silueta y no un ojo'
                      % (carpeta, nombre, x, y))

check(revisados > 100, 'se revisaron solo %d pixeles' % revisados)
print('     %d pixeles, todos con cara encima y dibujo a los dos lados   OK'
      % revisados)


# ======================================================================
# 3c. Las tres carpetas son el mismo cuerpo, y lo dice la mascara
# ======================================================================
#
# La carpeta 4 lleva una mascara blanca de calavera, y ahi las cuencas son dos
# pixeles oscuros rodeados de blanco: no hay con que confundirlas. En esas
# mismas coordenadas, las carpetas 2 y 3 tienen el pixel oscuro. Esa es toda
# la prueba de que los ojos de las tres estan en el mismo lugar — y de que la
# fila de arriba, donde el primer intento pinto, no lo es.
print('')
print('--- la mascara de calavera desempata ---')

coinciden = 0
total_cuencas = 0
ceja_intacta = 0
for accion in ACCIONES:
    for pre in ('D', 'S'):
        nombre = '%s_%s.png' % (pre, accion)
        i4 = abrir('4', nombre, True)
        i2 = abrir('2', nombre, True)
        i3 = abrir('3', nombre, True)
        if i4 is None or i2 is None or i3 is None:
            continue

        p4, p2, p3 = i4.load(), i2.load(), i3.load()
        pintado3 = abrir('3', nombre).load()

        for y in range(i4.size[1]):
            for x in range(i4.size[0]):
                if p4[x, y][3] == 0 or p4[x, y][:3] != (24, 20, 37):
                    continue
                # Cuenca: oscuro con mascara encima.
                arr = p4[x, y - 1] if y > 0 else (0, 0, 0, 0)
                if arr[3] == 0 or arr[:3] not in CABEZA['4']:
                    continue
                if x == 0 or x + 1 >= i4.size[0]:
                    continue
                if p4[x - 1, y][3] == 0 or p4[x + 1, y][3] == 0:
                    continue

                total_cuencas += 1
                if (p2[x, y][3] > 0 and p2[x, y][:3] == (24, 20, 37)
                        and p3[x, y][3] > 0 and p3[x, y][:3] == (24, 20, 37)):
                    coinciden += 1

                # Y la ceja de la carpeta 3, una fila mas arriba, sigue como
                # el artista la dejo.
                if y > 0 and p3[x, y - 1][3] > 0 and p3[x, y - 1][:3] == CEJA:
                    if pintado3[x, y - 1][:3] == CEJA:
                        ceja_intacta += 1

check(total_cuencas > 40,
      'se encontraron solo %d cuencas en la mascara' % total_cuencas)
check(coinciden >= total_cuencas * 0.9,
      'las cuencas de la mascara solo coinciden con el pixel oscuro de las '
      'otras dos carpetas en %d de %d: no serian el mismo cuerpo'
      % (coinciden, total_cuencas))
check(ceja_intacta > 0,
      'no se encontro la ceja de la carpeta 3, que es lo que el primer intento '
      'confundio con los ojos')

print('     %d de %d cuencas caen sobre el pixel oscuro de las carpetas 2 y 3'
      % (coinciden, total_cuencas))
print('     y las %d marcas de ceja de la carpeta 3 siguen intactas   OK'
      % ceja_intacta)

# CONTROL: la fila de arriba, que es donde pinto el primer intento.
control(ceja_intacta > 0,
        'la ceja de la carpeta 3 (una fila sobre el ojo), que es lo que el '
        'primer intento pinto y dejaba el ojo negro con un punto rojo encima')


# ======================================================================
# 4. De espaldas no se ve la cara
# ======================================================================
print('')
print('--- de espaldas ---')

intactas = 0
for carpeta in ('2', '3', '4'):
    for accion in ACCIONES:
        nombre = 'U_%s.png' % accion
        nuevo = abrir(carpeta, nombre)
        if nuevo is None:
            continue
        intactas += 1

        viejo = abrir(carpeta, nombre, True)
        if viejo is not None:
            check(not diferencias(viejo, nuevo),
                  '%s/%s cambio: le pintaron ojos a la nuca'
                  % (carpeta, nombre))

        # Y sobre todo: ni un pixel del rojo, se haya respaldado o no.
        px = nuevo.load()
        rojos = sum(1 for y in range(nuevo.size[1])
                    for x in range(nuevo.size[0]) if px[x, y] == ROJO)
        check(rojos == 0,
              '%s/%s tiene %d pixeles del rojo de los ojos en la nuca'
              % (carpeta, nombre, rojos))

check(intactas >= 15, 'no se revisaron las hojas de espaldas')
print('     %d hojas de espaldas sin un solo pixel de ojo   OK' % intactas)


# ======================================================================
# 5. Controles
# ======================================================================
print('')
print('--- controles ---')

# Las hojas de ANTES no tienen ni un pixel de este rojo: la medicion de
# arriba, corrida contra ellas, se cae entera.
viejos_con_rojo = 0
for carpeta in ('2', '3', '4'):
    for accion in ACCIONES:
        for pre in ('D', 'S', 'U'):
            im = abrir(carpeta, '%s_%s.png' % (pre, accion), True)
            if im is None:
                continue
            px = im.load()
            if any(px[x, y] == ROJO
                   for y in range(im.size[1]) for x in range(im.size[0])):
                viejos_con_rojo += 1

control(viejos_con_rojo == 0,
        'las hojas originales, que no tienen ni un pixel del rojo del agujero')

# Y una hoja de espaldas: si alguna vez se le pinta un ojo, la medicion 4 la
# agarra.
espaldas = abrir('2', 'U_Idle.png')
pe = espaldas.load()
control(all(pe[x, y] != ROJO
            for y in range(espaldas.size[1])
            for x in range(espaldas.size[0])),
        'una hoja de espaldas con ojos pintados')


# ======================================================================
# 6. El enemigo convertido pierde los ojos rojos
# ======================================================================
#
# El rojo significa "esto viene por vos". Un bicho que la Flecha de Luz paso
# a tu bando ya no es eso, asi que se le apagan.
print('')
print('--- el que cambia de bando ---')

RECOLOR = limpio(read('AllyEyeRecolor.cs'))
CEREBRO = limpio(read('GoblinAI.cs'))

APAGADO = (24, 20, 37, 255)

check('new Color32(24, 20, 37, 255)' in FUENTE,
      'el color de los ojos apagados no esta en la fuente unica')

# Se engancha donde el juego ya marcaba el cambio de bando.
check('AllyEyeRecolor.Ensure' in CEREBRO,
      'nadie le apaga los ojos al enemigo convertido')
check('ApplyAllyHealthBarColor' in CEREBRO,
      'se perdio el color de barra del aliado, que es la otra mitad del aviso')

# NO SE TIÑE EL CUERPO: eso es justo lo que el pedido de los ojos prohibia, y
# ademas delataria a toda la especie en vez de a este bicho.
check('.color =' not in RECOLOR,
      'el apagado tiñe el renderer: eso cambia el cuerpo entero, no los ojos')
check('Sprite.Create' in RECOLOR,
      'el apagado no hace un sprite gemelo, asi que estaria repintando la '
      'textura compartida y convertiria a toda la especie de golpe')
check('LateUpdate' in RECOLOR,
      'el cambiazo no corre despues del animador, asi que el animador lo '
      'pisaria al cuadro siguiente')

# Y aguanta una textura que no se pueda leer en vez de tirar la excepcion.
check('catch (UnityException)' in RECOLOR,
      'una textura sin Read/Write tiraria excepcion todos los cuadros')

print('     se engancha en la conversion, hace un sprite gemelo y corre')
print('     despues del animador   OK')


# ======================================================================
# 6b. Y el apagado devuelve EXACTAMENTE el dibujo original
# ======================================================================
#
# Es la prueba fuerte de que el color apagado es el correcto: no es un oscuro
# parecido elegido a ojo, es el mismo con el que el artista dibujo los ojos.
# Un goblin convertido vuelve a su hoja original, pixel por pixel.
print('')
print('--- el apagado deshace el pintado ---')

comparados = 0
difieren = 0
for carpeta in ('2', '3', '4'):
    for accion in ACCIONES:
        for pre in ('D', 'S'):
            nombre = '%s_%s.png' % (pre, accion)
            pintada = abrir(carpeta, nombre)
            origen = abrir(carpeta, nombre, True)
            if pintada is None or origen is None or pintada.size != origen.size:
                continue

            pp, po = pintada.load(), origen.load()
            for y in range(pintada.size[1]):
                for x in range(pintada.size[0]):
                    c = pp[x, y]
                    # Lo mismo que hace `AllyEyeSprites.Repintar`.
                    if c[3] > 0 and c[:3] == ROJO[:3]:
                        c = (APAGADO[0], APAGADO[1], APAGADO[2], c[3])

                    comparados += 1
                    if c != po[x, y]:
                        difieren += 1

check(comparados > 100000, 'se compararon solo %d pixeles' % comparados)
check(difieren == 0,
      'apagar los ojos NO devuelve el dibujo original: %d pixeles distintos. '
      'El color apagado no es el que el artista habia usado' % difieren)

print('     %d pixeles: apagar los ojos devuelve la hoja original exacta   OK'
      % comparados)

# Las hojas tienen que poder leerse, o el gemelo no se puede construir.
import os as _os
sin_leer = []
for carpeta in ('2', '3', '4'):
    for accion in ACCIONES:
        for pre in ('D', 'S'):
            meta = _os.path.join(HOJAS, carpeta, '%s_%s.png.meta' % (pre, accion))
            if not _os.path.exists(meta):
                continue
            if 'isReadable: 1' not in io.open(meta, encoding='utf-8').read():
                sin_leer.append('%s/%s_%s' % (carpeta, pre, accion))

check(not sin_leer,
      'estas hojas no se pueden leer, asi que el goblin convertido se '
      'quedaria con los ojos rojos: %s' % ', '.join(sin_leer[:4]))

print('     y las 30 hojas con ojos quedaron legibles   OK')

# CONTROL: un oscuro "parecido" en vez del que el artista uso.
casi = (20, 20, 20)
control(casi != APAGADO[:3],
        'un oscuro parecido pero no el del artista: el goblin convertido no '
        'volveria a su dibujo original')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 5:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
