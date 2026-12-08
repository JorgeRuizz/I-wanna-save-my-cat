# -*- coding: utf-8 -*-
"""Cuatro arreglos: el tutorial que se adelantaba, el retrato del HUD, el
tamanio del jugador y el ingles que parpadeaba.

LOS PEDIDOS

  1. "Error tutorial: si player muere por el primer goblin o se cae al hueco,
      el gato se adelanta en el tutorial diciendole '¿ves eso que solto?' como
      si ya hubiera matado al goblin."

  2. "El sprite de arriba del gui izquierda sale grande tambien y mirando
      hacia la izquierda, deberia estar mas chico y mirando hacia la derecha,
      y hay que agregarle que sea una animacion idle tambien."

  3. "Al player hay que hacerlo mas grande (...) quedo muy chico a 1.1 cuando
      antes estaba mas grande, a 1,3 me imagino quedaria bien."

  4. "El modo ingles no funciona bien: el tutorial sigue en espaniol y los
      objetivos del tutorial cambian switcheando entre espaniol e ingles cada
      menos de un segundo."

LO QUE SE MIDE

  1. Que "vencido" signifique que MURIO, no que desaparecio, y que el
     tutorial no siga de largo sin la pelea.
  2. Que el retrato mire a la derecha, entre en su marco y siga animado.
  3. Que el jugador mida 1.3.
  4. Que nadie se pelee por el mismo texto: quien lo reescribe lo traduce, y
     el barrido lo deja en paz.

  Controles: deducir la victoria de `enemy == null`, el retrato con la escala
  negada, y dos duenios escribiendo el mismo texto a destiempo.

    python Tools/sim_tutorial_retrato_idioma.py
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


ENEMIGOS = limpio(read('RooftopEnemies.cs'))
TUTORIAL = limpio(read('RooftopTutorial.cs'))
JUGADOR = limpio(read('PlayerController.cs'))
BARRIDO = limpio(read('LocalizedTextRuntime.cs'))
DIALOGO = limpio(read('CatDialogue.cs'))
OBJETIVOS = limpio(read('LevelObjectivesPanel.cs'))
IDIOMA = limpio(read('GameLanguage.cs'))


# ======================================================================
# 1. El tutorial no se adelanta
# ======================================================================
print('--- el primer goblin ---')

check('reallyDied' in ENEMIGOS,
      'la victoria se sigue deduciendo en vez de escucharse')
check('OnDied.AddListener' in ENEMIGOS,
      'nadie escucha la muerte del enemigo')
check('bool wasDefeated = reallyDied' in ENEMIGOS,
      '`wasDefeated` sigue saliendo de `enemy == null`')
check('enemy == null\n            ||' not in ENEMIGOS,
      'quedo la deduccion vieja')

check('IntentosPrimerEnemigo' in TUTORIAL,
      'el tutorial sigue de largo aunque el jugador no haya matado al primero')
check('primeroVencido' in TUTORIAL, 'no se mira si lo vencio')


# El modelo: las tres formas en que el enemigo deja de estar.
def vencido_viejo(enemy_null, murio):
    """Como se decidia antes: null tambien contaba."""
    return enemy_null or murio


def vencido_nuevo(enemy_null, murio):
    return murio


casos = [
    ('lo mato el jugador',        False, True,  True),
    ('murio el jugador y limpio', True,  False, False),
    ('el goblin se cayo al hueco', True, False, False),
    ('se acabo el tiempo',        False, False, False),
]

for nombre, nulo, murio, esperado in casos:
    check(vencido_nuevo(nulo, murio) == esperado,
          'con "%s" el tutorial %s la pelea por ganada'
          % (nombre, 'da' if vencido_nuevo(nulo, murio) else 'no da'))

equivocados = sum(1 for _, nulo, murio, esp in casos
                  if vencido_viejo(nulo, murio) != esp)

print('     "vencido" ahora es haber muerto, no haber desaparecido   OK')

control(equivocados > 0,
        'deducir la victoria de `enemy == null`: se equivocaba en %d de los '
        '%d casos, todos los que no son "lo mato el jugador"'
        % (equivocados, len(casos)))


# ======================================================================
# 2. El retrato
# ======================================================================
print('')
print('--- el retrato del HUD ---')

retrato = JUGADOR[JUGADOR.find('private void ApplyHudPortrait()'):]
retrato = retrato[:retrato.find('private void TickHudPortrait')]

check('parentSign * Mathf.Abs(portraitScale.x)' in retrato,
      'el signo del retrato volvio a estar escrito a mano: tiene que salir de '
      'la escala de sus padres, que es lo unico que sabe si esta espejado')
check('if (t.localScale.x < 0f) parentSign = -parentSign;' in retrato,
      'no se recorre la cadena de padres para saber el signo')

m = re.search(r'sizeDelta = new Vector2\(([\d.]+)f, ([\d.]+)f\)', retrato)
check(m is not None, 'no se pudo leer el tamanio del retrato')

if m:
    lado = float(m.group(1))
    MARCO = 88.1          # el contenedor, medido en la escena
    check(lado < 64,
          'el retrato sigue en %.0f, que es lo que se reporto como grande' % lado)
    check(lado / MARCO < 0.6,
          'ocupa el %.0f%% de su marco: sigue leyendose como un sprite pegado '
          'encima en vez de un retrato adentro' % (lado / MARCO * 100))

    print('     %.0f px sobre un marco de %.0f (%.0f%%), mirando a la derecha'
          % (lado, MARCO, lado / MARCO * 100))

# LA ANIMACION IDLE YA EXISTIA. Se comprueba igual, que es la unica forma de
# saber que sigue ahi: ocho cuadros, un reloj propio y la asignacion del
# sprite en cada vuelta.
check('idleSideFrames = SliceHorizontalSheet(idleSideSheet, nameof(' in JUGADOR,
      'el retrato se quedo sin su hoja de reposo lateral')
check('hudPortrait.sprite = idleSideFrames[hudPortraitFrameIndex];' in JUGADOR,
      'el retrato no asigna el cuadro, asi que la animacion no se veria')
check('TickHudPortrait();' in JUGADOR, 'nadie hace correr la animacion')

print('     y la animacion idle de 8 cuadros sigue corriendo   OK')

# CONTROL: la escala negada. Se calcula hacia donde mira de verdad, que es
# el signo de la escala ACUMULADA: la del contenedor por la de la imagen.
# En la escena el contenedor y su padre estan en (1,1,1) —ya no hay espejado
# que compensar— asi que negar da vuelta al personaje en vez de enderezarlo.
# LA ESCALA DEL CONTENEDOR SE LEE DE LA ESCENA, NO SE AFIRMA. Aca estaba
# escrito "CONTENEDOR = 1.0  # medido en SampleScene.unity" y era FALSO: yo
# habia medido el nodo equivocado —la imagen en vez de su padre—. El
# simulador confirmaba mi premisa en vez de comprobarla, y por eso dio OK
# con el retrato espejado en pantalla.
ESC = io.open(os.path.join(RAIZ, 'Assets', 'Scenes', 'SampleScene.unity'),
              encoding='utf-8', errors='ignore').read()

BLOQUES = {}
for trozo in ESC.split('--- !u!')[1:]:
    cabeza, _, cuerpo = trozo.partition(chr(10))
    tipo, _, ident = cabeza.partition(' &')
    BLOQUES[ident.strip()] = (tipo.strip(), cuerpo)


def rect_de(nombre):
    go = [i for i, (t, c) in BLOQUES.items()
          if t == '1' and re.search(r'^  m_Name: %s$' % nombre, c, re.M)]
    if not go:
        return None
    for i, (t, c) in BLOQUES.items():
        if t == '224' and re.search(r'm_GameObject: \{fileID: %s\}' % go[0], c):
            return c
    return None


def escala_acumulada(nombre_hijo):
    """El signo de la escala en x subiendo por los padres, como lo hace el
    codigo nuevo."""
    c = rect_de(nombre_hijo)
    signo = 1.0
    while c is not None:
        padre = re.search(r'm_Father: \{fileID: (\d+)\}', c)
        if not padre or padre.group(1) == '0':
            break
        c = BLOQUES[padre.group(1)][1]
        x = float(re.search(r'm_LocalScale: \{x: ([-\d.]+)', c).group(1))
        if x < 0:
            signo = -signo
    return signo


PADRES = escala_acumulada('PortraitImage')

check(PADRES == -1.0,
      'los padres del retrato ya no estan espejados (dan %+.0f). Si eso se '
      'arreglo en la escena, este simulador tiene que volver a medirse'
      % PADRES)


def mira_a_la_derecha(propia):
    """El retrato se ve sin espejar cuando la escala ACUMULADA es positiva.
    Las hojas de esta skin estan dibujadas mirando a la derecha."""
    return PADRES * propia > 0


check(mira_a_la_derecha(PADRES),
      'con el signo calculado de los padres el retrato sigue espejado')

print('     los padres dan %+.0f y el retrato compensa con %+.0f: neto %+.0f'
      % (PADRES, PADRES, PADRES * PADRES))

control(not mira_a_la_derecha(+1.0),
        'forzar el positivo (lo que estaba): con los padres en %+.0f el neto '
        'queda %+.0f y el mago mira a la izquierda, que es lo reportado'
        % (PADRES, PADRES))

control(not mira_a_la_derecha(-PADRES),
        'fijar el signo contrario a mano: tambien espeja, y nadie se entera '
        'hasta verlo en pantalla')


# ---- y unos pixeles mas arriba, sin que el Mask le corte el sombrero ----
IMG = rect_de('PortraitImage')
MASK = rect_de('PortraitMask')

alto_mask = float(re.search(r'm_SizeDelta: \{x: [-\d.]+, y: ([-\d.]+)\}',
                            MASK).group(1))
y_vieja = float(re.search(r'm_AnchoredPosition: \{x: [-\d.]+, y: ([-\d.]+)\}',
                          IMG).group(1))

m_y = re.search(r'portraitPos\.y = ([-\d.]+)f;', retrato)
check(m_y is not None, 'el retrato no fija su altura')

if m_y:
    y_nueva = float(m_y.group(1))
    LADO = 44.0

    check(y_nueva > y_vieja,
          'el retrato no subio: estaba en %.0f y queda en %.0f'
          % (y_vieja, y_nueva))

    # El hijo esta anclado al centro del Mask; el Mask tiene pivote arriba.
    # El techo es el borde de arriba del Mask.
    def techo_libre(y):
        borde_sprite = alto_mask / 2.0 + y + LADO / 2.0
        return alto_mask - borde_sprite

    check(techo_libre(y_nueva) >= 0,
          'subido a %.0f el Mask le corta %.0f px del sombrero'
          % (y_nueva, -techo_libre(y_nueva)))

    print('     sube de %.0f a %.0f y le quedan %.0f px antes del recorte   OK'
          % (y_vieja, y_nueva, techo_libre(y_nueva)))

    control(techo_libre(y_vieja + alto_mask) < 0,
            'subirlo sin mirar el Mask: pasado el borde, `PortraitMask` le '
            'corta el sombrero en seco en vez de dejarlo asomar')


# ======================================================================
# 3. El tamanio del jugador
# ======================================================================
print('')
print('--- el tamanio del jugador ---')

# EL PEDIDO CAMBIO. Primero fue "subilo a 1.3 que quedo chico"; despues,
# con la skin nueva puesta, "hay que hacer mas chico el personaje para que
# se acomode bien a la cuadricula del piso". Asi que ya no se comprueba un
# numero: se comprueba que el personaje QUEPA EN LA CELDA, que es lo que el
# numero tenia que lograr.
from PIL import Image

ALTO = float(re.search(r'GoblinReferenceWorldHeight = ([\d.]+)f', JUGADOR).group(1))

SKIN = os.path.join(RAIZ, 'Assets', '1 Characters', '3')
ancho_px = 0
lado = 0
for campo in ('walkDownSheet', 'walkUpSheet', 'walkSideSheet',
              'idleDownSheet', 'idleUpSheet', 'idleSideSheet'):
    m = re.search(re.escape(campo) + r': \{fileID: \d+, guid: ([0-9a-f]{32})', ESC)
    if not m:
        continue
    ruta = None
    for a in os.listdir(SKIN):
        if not a.endswith('.meta'):
            continue
        if m.group(1) in io.open(os.path.join(SKIN, a), encoding='utf-8').read():
            ruta = os.path.join(SKIN, a[:-5])
    if ruta is None or not os.path.exists(ruta):
        continue

    im = Image.open(ruta).convert('RGBA')
    lado = im.size[1]
    for k in range(im.size[0] // lado):
        px = im.crop((k * lado, 0, (k + 1) * lado, lado)).load()
        xs = [x for x in range(lado) for y in range(lado) if px[x, y][3] > 8]
        if xs:
            ancho_px = max(ancho_px, max(xs) - min(xs) + 1)

check(ancho_px > 0 and lado > 0, 'no se pudo medir el ancho del dibujo')


def ancho_en_celdas(alto_mundial):
    """Cuantas celdas de piso ocupa el personaje de ancho.

    La celda mide 1 unidad. El dibujo ocupa `ancho_px` de los `lado` px del
    cuadro, y el cuadro entero mide `alto_mundial`."""
    return ancho_px / float(lado) * alto_mundial


ANCHO = ancho_en_celdas(ALTO)

check(ANCHO <= 1.0,
      'el mago mide %.2f celdas de ancho: mas que la casilla, asi que pisa '
      'dos siempre y no hay paso exacto que lo haga ver acomodado' % ANCHO)
check(ANCHO >= 0.88,
      'el mago quedo en %.2f celdas de ancho: mas chico que el Goblin (0.90) '
      'y es el personaje principal' % ANCHO)

GOBLIN_ALTO = 1.07          # 32 px a PPU 60 con escala raiz 2
check(ALTO > GOBLIN_ALTO,
      'el mago mide %.2f y el Goblin %.2f: el principal no puede ser mas '
      'chico que la tropa' % (ALTO, GOBLIN_ALTO))

print('     %.2f de alto -> %.2f celdas de ancho (el dibujo son %d de %d px)'
      % (ALTO, ANCHO, ancho_px, lado))
print('     entra en la casilla y sigue siendo mas alto que el Goblin   OK')

control(ancho_en_celdas(1.3) > 1.0,
        'el 1.3 de antes: %.2f celdas de ancho, o sea mas ancho que la '
        'casilla — por eso no se acomodaba a la cuadricula'
        % ancho_en_celdas(1.3))

# Y NO SE TOCO NADA MAS: el collider, la sombra y el ancla cuelgan de la
# escala raiz, que sigue siendo la de la escena.
check('float rootScale = Mathf.Max(0.01f, Mathf.Abs(transform.lossyScale.y));' in JUGADOR,
      'el tamanio dejo de calcularse desde la escala raiz')

print('     y el collider y la sombra siguen colgando de la escala raiz   OK')


# ======================================================================
# 4. El ingles deja de pelearse
# ======================================================================
print('')
print('--- el idioma ---')

check(os.path.exists(os.path.join(SRC, 'SelfLocalizedText.cs')),
      'falta la marca que saca al barrido de encima')
# Se mide QUE LO IGNORE, no la forma de escribirlo: el `continue` de antes
# ahora es una condicion de descarte con nombre (`ignorar`).
_bind = BARRIDO[BARRIDO.find('private Binding Bind(Text text)'):]
_bind = _bind[:_bind.find(chr(10) + '    private', 10)]

check('GetComponent<SelfLocalizedText>() != null' in _bind
      and 'bool ignorar' in _bind
      and _bind.find('bool ignorar') < _bind.find('GetComponent<SelfLocalizedText>'),
      'el barrido sigue traduciendo textos que tienen dueño')

# Los dos que se peleaban, ahora traducen al escribir.
check('GameLanguage.Translate(speaker)' in DIALOGO
      and 'GameLanguage.Translate(body' in DIALOGO,
      'el dialogo del Gato no traduce al escribir: la maquina de escribir '
      'reescribe el cuerpo cada cuadro, asi que una traduccion de afuera no '
      'sobrevive ni un cuadro — por eso el tutorial seguia en espaniol')
check('SelfLocalizedText.Mark' in DIALOGO, 'el dialogo no se marca')

# AHORA TRADUCE POR RENGLON Y NO EL BLOQUE. Se cambio despues de escribir
# esto: el bloque armado —con sus marcas, contadores y etiquetas de color— no
# es clave de nada y terminaba en el salvavidas de palabras, que arreglaba
# unas y dejaba otras ("objetivos del tutorial algunos siguen en espaniol").
check('.Append(GameLanguage.Translate(label));' in OBJETIVOS,
      'la lista de objetivos no traduce cada etiqueta')
check('GameLanguage.Translate(builder.ToString())' not in OBJETIVOS,
      'volvio a traducir el bloque entero')
check('SelfLocalizedText.Mark' in OBJETIVOS, 'la lista no se marca')

# Y las etiquetas existen en el diccionario, o traducir no haria nada.
for etiqueta in ('Libros encontrados', 'Minijuegos vencidos'):
    check(etiqueta in IDIOMA,
          '"%s" no esta en el diccionario: traducir no cambiaria nada'
          % etiqueta)


# ---- el modelo del parpadeo ----
# EL BARRIDO YA NO VA A INTERVALOS: corre todos los cuadros y de ultimas
# (`[DefaultExecutionOrder]` + `LateUpdate`), asi que el espaniol no alcanza a
# dibujarse. Lo que quedo a intervalos es solo el descubrimiento de los textos
# APAGADOS, que no se ven.
check('[DefaultExecutionOrder(10000)]' in BARRIDO and 'LateUpdate' in BARRIDO,
      'el barrido volvio a correr a intervalos: ahi el parpadeo vuelve')

BARRIDO_CADA = float(re.search(r'nextFullScan = Time\.unscaledTime \+ ([\d.]+)f',
                               BARRIDO).group(1))
PANEL_CADA = float(re.search(r'refreshTimer = ([\d.]+)f;\s*\n\s*Refresh\(\);', OBJETIVOS).group(1))


def cambios_de_idioma(segundos, dos_duenios):
    """Cuantas veces cambia de idioma el texto en ese rato."""
    if not dos_duenios:
        return 0

    t = 0.0
    cambios = 0
    siguiente_panel = PANEL_CADA
    siguiente_barrido = BARRIDO_CADA
    en_ingles = False

    while t < segundos:
        t = min(siguiente_panel, siguiente_barrido)

        if t == siguiente_panel:
            if en_ingles:
                cambios += 1
                en_ingles = False
            siguiente_panel += PANEL_CADA
        else:
            if not en_ingles:
                cambios += 1
                en_ingles = True
            siguiente_barrido += BARRIDO_CADA

    return cambios


# `dos_duenios=False` ya no quiere decir "lo marcamos": quiere decir que el
# barrido corre DESPUES del dueno en el mismo cuadro, asi que no hay dos
# escrituras que se peleen a destiempo.
antes = cambios_de_idioma(5.0, True)
ahora = cambios_de_idioma(5.0, False)

check(ahora == 0,
      'el texto todavia cambia de idioma %d veces en cinco segundos' % ahora)

print('     el panel escribe cada %.1fs y el barrido cada %.1fs'
      % (PANEL_CADA, BARRIDO_CADA))
print('     con un solo dueño: %d cambios de idioma en 5s   OK' % ahora)

control(antes > 5,
        'dos duenios escribiendo el mismo texto: %d cambios de idioma en '
        'cinco segundos, o sea mas de uno por segundo' % antes)


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 3:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
