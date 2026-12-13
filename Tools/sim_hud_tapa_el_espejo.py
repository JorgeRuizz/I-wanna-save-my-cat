# -*- coding: utf-8 -*-
"""El HUD del espejo roto se comia los clics de la seccion de arriba al medio.

EL PEDIDO

  "Bug no me deja reparar el espejo en la seccion que coincide justo arriba en
   el medio con el hud del espejo roto: donde viene la cantidad a reparar,
   pausa, etc. Al final pude dar clic porque di en un pixel muy justo al boton
   pero yo quiero que toda la seccion del espejo al darle clic pueda
   repararla, creo que una parte invisible del hud de pausa esta tapando al
   boton: revisa y corrige para que no bloquee y que al mismo tiempo funcione
   el menu de reparacion."

LO QUE SE ENCONTRO AL AUDITAR

  El Canvas del HUD de reparacion (orden 5000) esta a proposito POR ENCIMA del
  de los pedazos (4900): si no, sus botones no se podrian apretar. De los
  cuatro graficos que tiene, los iconos y las lecturas ya estaban marcados
  para no recibir clics... pero el PANEL de fondo no.

  Un `Image` de Unity recibe clics por omision. Asi que ese panel de 210x30
  pegado arriba al centro se comia todo lo que cayera adentro suyo, incluido
  el tramo vacio de la izquierda —que en combate no tiene nada dibujado,
  porque las dos lecturas solo existen en modo reparacion— y el clic nunca
  llegaba al pedazo de abajo.

  Es el unico grafico de toda la pila de Canvas en Overlay que se superpone a
  los pedazos: los avisos, los globos y el HUD de deuda del gato ya tienen sus
  graficos apagados para el raycast.

LO QUE SE MIDE

  1. Que el panel ya no reciba clics y que los TRES controles si.
  2. Sobre la geometria de verdad —la referencia de 960x540, la barra leida
     del codigo y las formas de rejilla que `RollShape` puede sacar— cuanta
     parte de la seccion de arriba al medio se puede reparar.
  3. Que se pueda volver a disparar hacia arriba al centro, que era la otra
     mitad del mismo defecto.

  Controles: el panel comiendose los clics, apagar el raycast de los botones
  tambien, y la tentacion de subir los pedazos por encima del HUD.

    python Tools/sim_hud_tapa_el_espejo.py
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


HUD = limpio(read('MirrorRepairHud.cs'))
PEDAZOS = limpio(read('MirrorShardBlockers.cs'))
REJILLA = limpio(read('MirrorShardGrid.cs'))
ENCIMA = limpio(read('TopmostCanvas.cs'))
PUNTERO = limpio(read('PointerOverUi.cs'))


# ======================================================================
# 1. Quien recibe los clics
# ======================================================================
print('--- quien recibe los clics en el HUD ---')

check('background.raycastTarget = false;' in HUD,
      'el panel de fondo de la barra sigue recibiendo clics: se come los del '
      'pedazo que tenga debajo')

# Y JUSTO EL DEL PANEL. Se mide que la linea este pegada al panel y no en
# cualquier otro grafico.
i_color = HUD.find('background.color = Panel;')
i_off = HUD.find('background.raycastTarget = false;')
check(i_color >= 0 and i_off > i_color and i_off - i_color < 80,
      'el apagado no es el del panel de la barra')

# LOS TRES CONTROLES SIGUEN RECIBIENDO. Sus fondos se crean con `Image` +
# `Button` y no se apagan; lo que se apaga es el ICONO de adentro, para que
# todo el cuadradito se comporte como una sola pieza.
CONTROLES = (('el interruptor de reparar', 'private void BuildRepairModeButton',
              'repairModeIcon', 'repairModeBackground'),
             ('los botones de pausa y salir', 'private Image BuildButton',
              'image', 'background'))

for nombre, firma, icono, fondo in CONTROLES:
    i = HUD.find(firma)
    check(i >= 0, 'no se encontro %s' % nombre)

    cuerpo = HUD[i:]
    cuerpo = cuerpo[:cuerpo.find(chr(10) + '    private', 10)]

    check('typeof(Image), typeof(Button));' in cuerpo,
          '%s dejo de tener su propio grafico: sin el, el `Button` no recibe '
          'nada' % nombre)
    check(icono + '.raycastTarget = false;' in cuerpo,
          'el icono de %s recibe clics por su cuenta: el cuadradito se '
          'partiria en dos zonas' % nombre)

    # Y EL FONDO NO SE APAGA. Es el que recibe el clic del boton: apagarlo
    # seria el error de pasarse de largo con el mismo arreglo.
    check(fondo + '.raycastTarget = false' not in cuerpo,
          '%s apago el raycast de su FONDO: el boton dejaria de andar'
          % nombre)

print('     el panel no recibe; los tres controles si   OK')

# El orden tiene que seguir siendo este: el HUD por encima de los pedazos es
# lo que mantiene apretables sus botones.
ORDENES = dict((n, int(v)) for n, v in
               re.findall(r'public const int (\w+) = (\d+);', ENCIMA))
check(ORDENES.get('RepairHud', 0) > ORDENES.get('Shards', 0),
      'el HUD de reparacion quedo por DEBAJO de los pedazos: sus botones no '
      'se podrian apretar')

# Y la seccion entera sigue siendo el boton grande de reparar.
check('Button repararTodo = obj.AddComponent<Button>();' in PEDAZOS
      and 'repararTodo.onClick.AddListener(() => Pay(paraElClic));' in PEDAZOS,
      'la seccion entera dejo de reparar al clic: entonces no hay nada que '
      'destapar')
check('cell.Blocker.raycastTarget = pending;' in PEDAZOS,
      'la seccion ya no recibe clics mientras esta pendiente')


# ======================================================================
# 2. La geometria: cuanto de la seccion se puede reparar
# ======================================================================
print('')
print('--- la seccion de arriba al medio ---')


def num(src, nombre):
    return float(re.search(nombre + r' = ([\d.]+)f', src).group(1))


ANCHO_REF, ALTO_REF = (float(x) for x in re.search(
    r'referenceResolution = new Vector2\(([\d.]+)f, ([\d.]+)f\)',
    ENCIMA).groups())

BARRA_ANCHO = num(HUD, 'BarWidth')
BARRA_ALTO = num(HUD, 'BarHeight')
BARRA_TOP = num(HUD, 'BarTop')

# Los tres controles: su desplazamiento desde el borde DERECHO de la barra y
# su lado, leidos del codigo.
OFFSETS = [float(x) for x in re.findall(
    r'Build(?:RepairMode)?Button\((?:rect|parent), new Vector2\((-[\d.]+)f',
    HUD)]
check(len(OFFSETS) == 3,
      'se encontraron %d controles en la barra y tienen que ser 3'
      % len(OFFSETS))

LADO_BOTON = float(re.search(r'sizeDelta = new Vector2\((26)f, 26f\)',
                             HUD).group(1))

# Rectangulos en coordenadas de referencia, con el (0,0) abajo a la izquierda.
BARRA = (ANCHO_REF / 2 - BARRA_ANCHO / 2, ALTO_REF - BARRA_TOP - BARRA_ALTO,
         BARRA_ANCHO, BARRA_ALTO)

BOTONES = []
for off in OFFSETS:
    cx = BARRA[0] + BARRA_ANCHO + off
    cy = BARRA[1] + BARRA_ALTO / 2
    BOTONES.append((cx - LADO_BOTON / 2, cy - LADO_BOTON / 2,
                    LADO_BOTON, LADO_BOTON))

print('     referencia %.0fx%.0f; barra de %.0fx%.0f pegada arriba al centro'
      % (ANCHO_REF, ALTO_REF, BARRA_ANCHO, BARRA_ALTO))
print('     tres controles de %.0fx%.0f en su punta derecha'
      % (LADO_BOTON, LADO_BOTON))


def dentro(rect, x, y):
    return (rect[0] <= x < rect[0] + rect[2]
            and rect[1] <= y < rect[1] + rect[3])


def quien_recibe(x, y, panel_bloquea, botones_reciben, pedazos_encima):
    """Espejo del raycast de Unity: gana el Canvas de mayor orden y, adentro
    de uno, el hijo que se dibuja despues.

    Devuelve 'boton' (anda el menu), 'nada' (el clic se pierde) o 'pedazo'
    (repara)."""
    orden_hud = ORDENES['RepairHud']
    orden_pedazos = (ORDENES['Shards'] if not pedazos_encima
                     else orden_hud + 1)

    candidatos = []

    if botones_reciben:
        for b in BOTONES:
            if dentro(b, x, y):
                candidatos.append((orden_hud, 1, 'boton'))

    if panel_bloquea and dentro(BARRA, x, y):
        candidatos.append((orden_hud, 0, 'nada'))

    # El pedazo cubre la pantalla entera mientras el espejo este roto.
    candidatos.append((orden_pedazos, 0, 'pedazo'))

    candidatos.sort(key=lambda c: (c[0], c[1]), reverse=True)

    return candidatos[0][2]


def formas_posibles():
    """Las rejillas que `RollShape` puede sacar, leidas del codigo."""
    cols = set()
    rows = set()

    for var, a, b in re.findall(r'(columns|rows) = Random\.Range\((\d+), (\d+)\)',
                                REJILLA):
        for v in range(int(a), int(b)):
            (cols if var == 'columns' else rows).add(v)

    return sorted(cols), sorted(rows)


COLS, ROWS = formas_posibles()
check(len(COLS) >= 2 and len(ROWS) >= 2,
      'no se pudieron leer las formas de rejilla')


def celda_de_arriba_al_medio(columnas, filas):
    """La seccion que el reporte nombra: fila de arriba, la que pisa el centro
    de la pantalla. Con columnas pares el centro cae en el borde; se toma la
    de la izquierda, que es la que la barra pisa mas."""
    columna = (columnas - 1) // 2
    fila = filas - 1

    ancho = ANCHO_REF / columnas
    alto = ALTO_REF / filas

    return (columna * ancho, fila * alto, ancho, alto)


def medir(columnas, filas, panel_bloquea, botones_reciben=True,
          pedazos_encima=False, paso=2.0):
    """Que parte de la seccion repara al clic, y que parte se pierde."""
    celda = celda_de_arriba_al_medio(columnas, filas)

    total = repara = perdida = boton = 0

    y = celda[1]
    while y < celda[1] + celda[3]:
        x = celda[0]
        while x < celda[0] + celda[2]:
            total += 1
            quien = quien_recibe(x, y, panel_bloquea, botones_reciben,
                                 pedazos_encima)

            if quien == 'pedazo':
                repara += 1
            elif quien == 'nada':
                perdida += 1
            else:
                boton += 1

            x += paso
        y += paso

    return (100.0 * repara / total, 100.0 * perdida / total,
            100.0 * boton / total)


print('')
print('     %-10s %-22s %s' % ('rejilla', 'antes', 'ahora'))

peor_antes = 100.0
peor_perdida = 0.0
mas_botones = 0.0
for columnas in COLS:
    for filas in ROWS:
        antes, perdida, _ = medir(columnas, filas, True)
        ahora, perdida_ahora, boton = medir(columnas, filas, False)

        peor_antes = min(peor_antes, antes)
        peor_perdida = max(peor_perdida, perdida)
        mas_botones = max(mas_botones, boton)

        print('     %-10s %-22s %s'
              % ('%dx%d' % (columnas, filas),
                 'repara %.0f%%, muerto %.0f%%' % (antes, perdida),
                 'repara %.0f%%, menu %.0f%%' % (ahora, boton)))

        # LA MEDIDA ES "NO SE PIERDE NINGUN CLIC". El tramo que los tres
        # controles ocupan NO es area perdida: ahi el clic hace algo, y el
        # pedido pide justamente que el menu siga andando.
        check(perdida_ahora == 0.0,
              'con rejilla %dx%d todavia se pierde el %.0f%% de la seccion '
              'en una zona muerta' % (columnas, filas, perdida_ahora))
        check(ahora + boton >= 99.9,
              'con rejilla %dx%d la seccion no esta cubierta entera: %.0f%% '
              'repara y %.0f%% es menu' % (columnas, filas, ahora, boton))

print('')
print('     ya no hay zona muerta en ninguna de las %d formas de rejilla;'
      % (len(COLS) * len(ROWS)))
print('     lo unico que no repara es el menu, y como maximo ocupa el %.0f%%'
      % mas_botones)
print('     de la seccion   OK')

check(mas_botones <= 12.0,
      'los tres controles se comen el %.0f%% de la seccion: demasiado para '
      'un menu de tres cuadraditos' % mas_botones)

control(peor_antes < 85.0,
        'con el panel comiendose los clics: en la peor rejilla solo reparaba '
        'el %.0f%% de la seccion de arriba al medio, y lo que faltaba era '
        'justo la franja de arriba - donde el jugador apunta primero, que es '
        'el "pixel muy justo" del reporte. Hasta el %.0f%% de la seccion era '
        'zona muerta: clic que no reparaba ni hacia nada'
        .replace('-', chr(8212)) % (peor_antes, peor_perdida))


# ======================================================================
# 3. Y el menu sigue andando
# ======================================================================
print('')
print('--- el menu de reparacion ---')


def controles_alcanzables(botones_reciben, pedazos_encima=False):
    """Cuantos de los tres controles reciben el clic en su centro."""
    alcanzables = 0

    for b in BOTONES:
        cx = b[0] + b[2] / 2
        cy = b[1] + b[3] / 2

        if quien_recibe(cx, cy, False, botones_reciben, pedazos_encima) == 'boton':
            alcanzables += 1

    return alcanzables


check(controles_alcanzables(True) == 3,
      'solo %d de los 3 controles reciben el clic: el menu de reparacion '
      'quedo roto' % controles_alcanzables(True))

print('     los 3 controles (reparar, pausa, salir) reciben su clic   OK')

control(controles_alcanzables(False) == 0,
        'apagar el raycast de los BOTONES tambien, no solo del panel: la '
        'seccion repararia completa pero los 3 controles dejarian de '
        'responder — y el pedido pide las dos cosas a la vez')

control(controles_alcanzables(True, pedazos_encima=True) == 0,
        'subir los pedazos por encima del HUD en vez de apagar el panel: '
        'tapa los 3 controles, que es el mismo bug al reves y el motivo por '
        'el que el HUD esta arriba (ver `TopmostCanvas.Order`)')


# ======================================================================
# 4. La otra mitad: volver a disparar hacia arriba al centro
# ======================================================================
print('')
print('--- disparar hacia arriba al centro ---')

# La posicion dejo de salir del mouse y sale del dedo que pregunta (ver
# `PlayerPointer`), pero la reserva del combate sobre una seccion pendiente es
# exactamente la misma.
check('if (MirrorShardBlockers.BlocksCombatAt(screenPosition)) return true;'
      in PUNTERO,
      'el combate ya no se reserva sobre una seccion pendiente: sin eso, '
      'destapar el panel haria que reparar tambien dispare')
check('return hit.GetComponent<ClickThroughMarker>() == null;' in PUNTERO,
      'el ataque ya no mira la marca de "esto no es interfaz"')
check('obj.AddComponent<ClickThroughMarker>();' in PEDAZOS,
      'los pedazos perdieron la marca: con la pantalla cubierta no se podria '
      'ni disparar ni dar un dagazo')


def puede_disparar(x, y, panel_bloquea):
    """`PointerOverUi.BlocksAttack` mira SOLO el objetivo mas alto: si tiene
    la marca de los pedazos, el ataque sale."""
    quien = quien_recibe(x, y, panel_bloquea, True, False)

    return quien == 'pedazo'


CENTRO_BARRA = (BARRA[0] + 30, BARRA[1] + BARRA_ALTO / 2)

check(puede_disparar(CENTRO_BARRA[0], CENTRO_BARRA[1], False),
      'sobre el tramo vacio de la barra sigue sin poder disparar')
check(not puede_disparar(BOTONES[1][0] + 13, BOTONES[1][1] + 13, False),
      'se dispara con el puntero sobre el boton de pausa: eso tiraria una '
      'flecha cada vez que se pausa')

print('     sobre el tramo vacio de la barra se dispara; sobre un boton no   OK')

control(not puede_disparar(CENTRO_BARRA[0], CENTRO_BARRA[1], True),
        'con el panel comiendose los clics tampoco se podia disparar hacia '
        'arriba al centro mientras el espejo estuviera roto: el arco '
        'pregunta `PointerOverUi.BlocksAttack()` y el panel contaba como '
        'interfaz (la mitad del defecto que no se habia reportado)')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 4:
    print('RESULTADO: OK (lo nuevo pasa, los %d controles fallan)' % len(controles))
else:
    print('RESULTADO: MAL')
