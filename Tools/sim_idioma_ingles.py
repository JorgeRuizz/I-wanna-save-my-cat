# -*- coding: utf-8 -*-
"""El ingles: el parpadeo, lo que quedaba en espaniol, y los objetivos.

LOS PEDIDOS

  1. "Intercala los idiomas parpadeando entre espaniol e ingles, por ejemplo
      la de los slots de partidas borrando slots me cambiaba a espaniol y
      volvia a ingles."

  2. "Sigue habiendo mucho espaniol sin traducir o ventanas a medio traducir
      como la de resumen de la partida que pone todo los stats en espaniol,
      los botones respawn y comprar ronda tambien y los demas en ingles."

  3. "Objetivos del tutorial algunos siguen en espaniol."

LO QUE SE ENCONTRO AL AUDITAR

  Los tres salen de la misma forma de traducir, no de tres descuidos:

  1. EL PARPADEO ES EL INTERVALO. `LocalizedTextRuntime` barria la escena cada
     0.4 s. Todo texto que el juego escriba se ve en espaniol hasta el barrido
     siguiente —y una ventana que se vuelve a armar, como la lista de ranuras
     al borrar una, nace entera en espaniol. Un contador que se reescribe
     todos los cuadros le gana directamente al barrido.

  2. DOS CAMINOS QUE NO SE HABLABAN. `Translate` probaba el diccionario, y si
     no, un prefijo, y si no, un salvavidas de palabras. El camino del prefijo
     RETORNABA, asi que el salvavidas no corria nunca sobre lo que el prefijo
     dejaba a medias. Y ese mismo camino no pasaba por
     `PreserveCapitalization`, asi que un rotulo en mayusculas salia mezclado:
     "RESPAWNEAR round 5".

  3. LOS OBJETIVOS SE TRADUCIAN DE A BLOQUE. `LevelObjectivesPanel` armaba la
     lista entera —cinco renglones con marcas, contadores y etiquetas de
     color— y traducia el resultado de una sola vez. Ese bloque no es clave de
     nada: termina en el salvavidas, que arregla las palabras que estan en su
     lista y deja el resto. De ahi "algunos siguen en espaniol".

LO QUE SE MIDE

  1. Cuantos cuadros de espaniol ve el jugador, cuadro a cuadro.
  2. La cobertura de verdad, sobre los 176 textos que el juego puede mostrar
     (ver `Tools/idioma_cobertura.py`).
  3. Que cada objetivo se traduzca por su cuenta.

  Controles: el barrido a intervalos, marcar caso por caso, hacerlo en
  `Update`, la cadena cortada del traductor y la traduccion de a bloque.

    python Tools/sim_idioma_ingles.py
"""
import io
import os
import re
import subprocess
import sys

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import idioma_cobertura as cob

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


RUNTIME = limpio(read('LocalizedTextRuntime.cs'))
IDIOMA = limpio(read('GameLanguage.cs'))
OBJETIVOS = limpio(read('LevelObjectivesPanel.cs'))
MARCA = limpio(read('SelfLocalizedText.cs'))


# ======================================================================
# 1. El parpadeo, cuadro a cuadro
# ======================================================================
print('--- 1. cuantos cuadros de espaniol se ven ---')

check('[DefaultExecutionOrder(10000)]' in RUNTIME,
      'el barrido no se declara ultimo: sin eso, un dueno que escriba su '
      'texto despues gana y el espaniol llega a la pantalla')
check('private void LateUpdate()' in RUNTIME
      and 'private void Update()' not in RUNTIME,
      'el trabajo no esta en `LateUpdate`: en `Update` hay dueños que '
      'escriben despues')
check('if (!GameLanguage.IsEnglish) return;' in RUNTIME,
      'en espaniol tambien hace el trabajo: el idioma por omision no tendria '
      'que pagar nada')
check('GraphicRegistry.GetGraphicsForCanvas(canvas)' in RUNTIME,
      'los textos nuevos no se descubren por el registro de graficos: barrer '
      'todos los `Text` del juego cada cuadro cuesta de mas')

# Y lo que de verdad hace barato el cuadro: no se vuelve a traducir lo que no
# cambio.
sync = RUNTIME[RUNTIME.find('private static void Sync(Binding binding)'):]
sync = sync[:sync.find(chr(10) + '    private', 10)]

check('current == binding.output) return;' in sync,
      'no hay salida corta para el texto que ya esta traducido: se pagaria el '
      'diccionario entero por texto y por cuadro')
check('current != binding.source)' in sync,
      'no distingue "el dueno reescribio lo mismo" de "hay texto nuevo": un '
      'contador que se rearma igual cada cuadro volveria a traducirse siempre')

FPS = 60.0
INTERVALO_VIEJO = 0.4


def cuadros_en_espaniol(cada_cuanto, escribe_cada_cuadro, nace_en=1,
                        cuadros=120):
    """Cuantos cuadros de los `cuadros` observados se ven en espaniol.

    `cada_cuanto` en segundos; 0 significa "todos los cuadros y de ultimas"
    (lo de ahora: `LateUpdate` con el orden mas alto, asi que el espaniol no
    alcanza a dibujarse nunca).

    `nace_en` es el cuadro en que el dueno escribe por primera vez. IMPORTA:
    una ventana no se abre justo en el cuadro del barrido — se abre cuando el
    jugador hace clic, que cae en cualquier parte del intervalo. Con 1 se mide
    el caso peor, que es abrirla justo despues de un barrido.
    """
    paso = max(1, int(round(cada_cuanto * FPS))) if cada_cuanto > 0 else 1
    vistos = 0
    traducido = True

    for cuadro in range(cuadros):
        if cuadro < nace_en:
            continue

        # El dueno escribe espaniol.
        if cuadro == nace_en or escribe_cada_cuadro:
            traducido = False

        # El barrido: a intervalos cae cada `paso` cuadros; de ultimas, en
        # este mismo cuadro y despues de que escribio el dueno.
        if cada_cuanto <= 0.0 or cuadro % paso == 0:
            traducido = True

        if not traducido:
            vistos += 1

    return vistos


VENTANA = cuadros_en_espaniol(INTERVALO_VIEJO, False)
CONTADOR = cuadros_en_espaniol(INTERVALO_VIEJO, True)
AHORA_V = cuadros_en_espaniol(0.0, False)
AHORA_C = cuadros_en_espaniol(0.0, True)

print('     en 120 cuadros (2 s):')
print('       ventana que se arma una vez:  antes %d cuadros en espaniol, '
      'ahora %d' % (VENTANA, AHORA_V))
print('       contador que se reescribe:    antes %d cuadros en espaniol, '
      'ahora %d' % (CONTADOR, AHORA_C))

check(AHORA_V == 0 and AHORA_C == 0,
      'todavia se ven cuadros en espaniol')

control(VENTANA > 0,
        'el barrido cada %.1f s: una ventana recien armada se ve %d cuadros '
        'en espaniol (%.0f ms) antes de que la alcance — eso es el parpadeo '
        'de la lista de ranuras al borrar una'
        % (INTERVALO_VIEJO, VENTANA, 1000.0 * VENTANA / FPS))

control(CONTADOR > 100,
        'y un texto que su dueno reescribe todos los cuadros le gana al '
        'barrido: %d de 120 cuadros en espaniol, o sea que se lee como "se '
        'quedo en espaniol" y no como un parpadeo' % CONTADOR)


# ---- control: marcar caso por caso ----
ESCRIBEN = 0
MARCADOS = 0
for nombre in sorted(os.listdir(SRC)):
    if not nombre.endswith('.cs'):
        continue
    cuerpo = read(nombre)
    if '.text = ' in cuerpo:
        ESCRIBEN += 1
    if 'SelfLocalizedText.Mark' in cuerpo:
        MARCADOS += 1

print('     archivos que escriben texto: %d; marcados a mano: %d'
      % (ESCRIBEN, MARCADOS))

check('SelfLocalizedText' in RUNTIME,
      'el barrido dejo de respetar la marca: los dos dueños que se traducen '
      'solos volverian a pelearse con el')

control(MARCADOS < ESCRIBEN / 10.0,
        'arreglarlo marcando caso por caso (`SelfLocalizedText`): hay %d '
        'archivos que escriben texto y %d marcados — el %.0f%% seguiria '
        'parpadeando, y cada ventana nueva nace con el defecto puesto'
        % (ESCRIBEN, MARCADOS, 100.0 * (ESCRIBEN - MARCADOS) / ESCRIBEN))


# ---- control: hacerlo en Update ----
def gana_el_dueno(en_lateupdate, orden_ultimo):
    """Si el espaniol del dueno llega a dibujarse.

    `Update` corre antes que el `Update` de la mitad de los scripts (el orden
    entre scripts no esta definido) y antes de TODOS los `LateUpdate`.
    """
    if not en_lateupdate:
        return True

    return not orden_ultimo


check(not gana_el_dueno(True, True), 'el dueno sigue ganando')

control(gana_el_dueno(False, True),
        'hacerlo en `Update` aunque sea de ultimas: cualquier dueno que '
        'escriba en su `LateUpdate` —o en un `Update` que corra despues— '
        'vuelve a poner espaniol y se dibuja asi')

control(gana_el_dueno(True, False),
        'hacerlo en `LateUpdate` pero sin `[DefaultExecutionOrder]`: el orden '
        'entre scripts no esta definido, asi que a veces se gana y a veces no')


# ======================================================================
# 2. La cobertura: los 176 textos que el juego puede mostrar
# ======================================================================
print('')
print('--- 2. lo que quedaba en espaniol ---')

check('translated = Salvage(TranslateDynamic(key));' in IDIOMA,
      'el prefijo y el salvavidas siguen sin encadenarse: lo que el prefijo '
      'deja a medias no lo arregla nadie')
check('private static string Salvage(string translated)' in IDIOMA,
      'el salvavidas no es una pieza aparte')

cola = IDIOMA[IDIOMA.find('public static string Translate(string source)'):]
cola = cola[:cola.find('private static string Salvage')]
check(cola.rstrip().endswith('return PreserveCapitalization(source, translated);' + chr(10) + '    }'),
      '`Translate` no termina conservando las mayusculas: un rotulo en '
      'mayusculas sale mezclado, con unas palabras en minuscula')

# LA FRASE LARGA, PRIMERO. Contiene "Centro de Energía", asi que si el
# reemplazo corto corre antes, ya no calza con nada.
salva = IDIOMA[IDIOMA.find('private static string Salvage(string translated)'):]
check(salva.find('Otro Centro de Energía espera') < salva.find('"Centro de Energía", "Energy Core"'),
      'la frase larga del Centro dormido quedo DESPUES del reemplazo corto: '
      'se queda a medias ("Otro Energy Core espera en el umbral...")')

# ---- la medida, sobre las fuentes de verdad ----
fuentes = cob.textos_de_la_escena() + cob.textos_del_codigo()

vistos = {}
for origen, texto in fuentes:
    if cob.interesante(texto):
        vistos.setdefault(texto, set()).add(origen)


# ====================== EL "ANTES" SALE DEL GIT ======================
#
# No alcanza con apagar el encadenado: tambien se agregaron entradas al
# diccionario, y un control que las deje puestas no tiene dientes. Asi que el
# traductor de "antes" se construye con el `GameLanguage.cs` del ultimo
# commit, tal cual estaba.
def _antes_del_arreglo():
    """El `GameLanguage.cs` de ANTES de que este arreglo existiera.

    No sirve anclarlo a `HEAD`: en cuanto el arreglo se commitea, `HEAD` ya lo
    trae y el control se queda sin dientes. Se busca en la historia el commit
    que partio el salvavidas en `Salvage` —el que hizo el cambio— y se toma su
    padre.
    """
    commit = subprocess.check_output(
        ['git', 'log', '-S', 'private static string Salvage', '--format=%h',
         '--', 'Assets/Scripts/GameLanguage.cs'],
        cwd=RAIZ).decode('utf-8').split()[-1]

    return subprocess.check_output(
        ['git', 'show', commit + '~1:Assets/Scripts/GameLanguage.cs'],
        cwd=RAIZ).decode('utf-8')


ANTES = cob.Traductor(_antes_del_arreglo())


def se_queda_en_espaniol(texto, traductor=None, sin_arreglo=False):
    quien = traductor or cob.TRADUCTOR

    formas = [texto]
    if texto != texto.rstrip() or texto.rstrip().endswith((':', '·')):
        formas.append(texto + '7')
    if texto != texto.lstrip():
        formas.append('7' + texto)

    for forma in formas:
        if not cob.suena_espaniol(quien.traducir(forma, sin_arreglo=sin_arreglo)):
            return False

    return True


FALTAN = [t for t in vistos if se_queda_en_espaniol(t)]
FALTABAN = [t for t in vistos if se_queda_en_espaniol(t, traductor=ANTES,
                                                      sin_arreglo=True)]

print('     %d textos unicos entre la escena y el codigo' % len(vistos))
print('     sin traducir: %d   (antes de encadenar los caminos: %d)'
      % (len(FALTAN), len(FALTABAN)))

check(len(FALTAN) == 0,
      'quedan %d textos en espaniol: %s'
      % (len(FALTAN), '; '.join(sorted(FALTAN)[:4])))
check(len(vistos) > 150,
      'solo se juntaron %d textos: el extractor dejo de encontrar la mayoria '
      'y la medida no vale' % len(vistos))

control(len(FALTABAN) > 0,
        'con los dos caminos del traductor sin encadenar: %d de los %d textos '
        'se quedan en espaniol o a medias' % (len(FALTABAN), len(vistos)))


# ---- los que el reporte nombra, uno por uno ----
print('')
print('     los que nombra el reporte:')

NOMBRADOS = [
    (u'Tiempo sobrevivido:', 'resumen de la partida'),
    (u'Goblins eliminados:', 'resumen de la partida'),
    (u'Monedas en el suelo:', 'resumen de la partida'),
    (u'Como perdiste:', 'resumen de la partida'),
    (u'RESPAWNEAR RONDA 7', 'boton de respawn'),
    (u'COMPRAR RONDA 7', 'boton de comprar ronda'),
    (u'Daño daga (+)', 'tienda'),
    (u'Suerte (+)', 'tienda'),
]

for texto, donde in NOMBRADOS:
    ahora = cob.traducir(texto)
    antes = ANTES.traducir(texto, sin_arreglo=True)

    check(not cob.suena_espaniol(ahora),
          '"%s" (%s) sigue en espaniol: "%s"' % (texto, donde, ahora))

    marca = '' if antes == ahora else '   (antes: "%s")' % antes
    print('       %-26s -> %-28s%s' % (texto[:26], ahora[:28], marca))

MEZCLADOS = [t for t, _ in NOMBRADOS
             if ANTES.traducir(t, sin_arreglo=True) != cob.traducir(t)]

control(len(MEZCLADOS) > 0,
        'sin el arreglo, %d de los %d textos que el reporte nombra salen '
        'distintos —en espaniol o con mayusculas mezcladas— que es '
        'exactamente "ventanas a medio traducir"'
        % (len(MEZCLADOS), len(NOMBRADOS)))


# ======================================================================
# 3. Los objetivos, renglon por renglon
# ======================================================================
print('')
print('--- 3. los objetivos del tutorial ---')

linea = OBJETIVOS[OBJETIVOS.find('private void LineRaw('):]
linea = linea[:linea.find(chr(10) + '    private', 10)]

check('.Append(GameLanguage.Translate(label));' in linea,
      'el renglon no traduce su etiqueta: se traducia el bloque armado, que '
      'no es clave de nada')
check('body.text = GameLanguage.Translate(builder.ToString());' not in OBJETIVOS,
      'todavia se traduce el bloque entero: con las etiquetas ya traducidas '
      'es al menos redundante, y es lo que dejaba algunos en espaniol')
check('title.text = GameLanguage.Translate(' in OBJETIVOS,
      'el titulo dejo de traducirse')

# ---- el modelo: la lista del tutorial, como la ve el traductor ----
TUTORIAL = re.findall(r'"([^"]{12,60})"',
                      limpio(read('RooftopTutorial.cs'))
                      [limpio(read('RooftopTutorial.cs'))
                       .find('BeginTutorialObjectives('):][:600])

TUTORIAL = [t for t in TUTORIAL if ' ' in t][:7]

check(len(TUTORIAL) >= 6,
      'no se pudieron leer los objetivos del tutorial (%d)' % len(TUTORIAL))


def bloque(etiquetas):
    """Como se armaba la lista: un solo texto con marcas y colores."""
    renglones = []
    for i, etiqueta in enumerate(etiquetas):
        color = '#73EB8C' if i == 0 else '#DBE0F0'
        marca = '✔' if i == 0 else '·'
        renglones.append('<color=%s>%s %s</color>' % (color, marca, etiqueta))

    return chr(10).join(renglones)


de_bloque = cob.traducir(bloque(TUTORIAL))
por_renglon = bloque([cob.traducir(e) for e in TUTORIAL])

def con_espaniol(lista):
    """Cuantos renglones de la lista todavia tienen palabras en espaniol."""
    return sum(1 for renglon in lista.split(chr(10))
               if cob.suena_espaniol(renglon))


sin_traducir_bloque = con_espaniol(de_bloque)
sin_traducir_renglon = con_espaniol(por_renglon)

print('     %d objetivos en la lista' % len(TUTORIAL))
print('     traduciendo el bloque armado: %d renglones con espaniol encima'
      % sin_traducir_bloque)
print('     traduciendo renglon por renglon: %d' % sin_traducir_renglon)

check(sin_traducir_renglon == 0,
      '%d objetivos siguen en espaniol traduciendo renglon por renglon'
      % sin_traducir_renglon)

control(sin_traducir_bloque > 0,
        'traducir el bloque armado: %d de los %d objetivos quedan con '
        'espaniol encima porque el bloque no es clave de nada y cae en el '
        'salvavidas de palabras, que arregla unas y deja otras — que es '
        'exactamente "algunos siguen en espaniol"'
        % (sin_traducir_bloque, len(TUTORIAL)))



# ======================================================================
# 4. Y QUE NO SE BORRE NINGUNO
# ======================================================================
#
# Reporte, del lote siguiente: "ahora no puedo ver muchos textos al estar en
# ingles: no salen textos de slots, tampoco los de stats en menu resumen de
# partida o game over y botones del menu, textos de dialogos".
#
# Era este barrido. El apunte nacia con su traduccion SIN CALCULAR y `Sync`
# solo traducia cuando el texto habia cambiado respecto de la fuente; para un
# texto que ya tenia contenido al descubrirlo, las dos eran iguales, no se
# traducia, y la ultima linea escribia la traduccion vacia encima. Se borraba.
print('')
print('--- 4. ningun texto se borra ---')

check('public bool translated;' in RUNTIME,
      'el apunte no dice si su traduccion ya esta calculada: sin eso, `Sync` '
      'puede escribir una traduccion que nadie calculo')
check('output = GameLanguage.Translate(text.text),' in RUNTIME,
      'el apunte nace sin traducir: el texto que ya tiene contenido al '
      'descubrirlo se borra')
check('if (!binding.translated || current != binding.source)' in RUNTIME,
      'la bandera no manda en la decision de traducir')
check('if (binding.translated && current == binding.output) return;' in RUNTIME,
      'la salida corta no mira la bandera: un apunte sin traducir podria '
      'salirse sin hacer nada')


# ---- el modelo: `Bind` + `Sync`, cuadro a cuadro ----
class Apunte(object):
    def __init__(self, texto, inicializa):
        self.texto = texto
        self.source = texto

        if inicializa:
            self.output = traducir_falso(texto)
            self.translated = True
        else:
            self.output = None
            self.translated = False


def traducir_falso(texto):
    """Un traductor de juguete: alcanza para ver quien se borra."""
    if not texto:
        return texto

    return {'RANURA 1': 'SLOT 1', 'Tiempo sobrevivido:': 'Time survived:',
            'PAUSAR': 'PAUSE'}.get(texto, texto)


def sync(apunte, con_bandera):
    """Espejo de `Sync`. `con_bandera=False` es como estaba."""
    current = apunte.texto

    if con_bandera:
        if apunte.translated and current == apunte.output:
            return
        if not apunte.translated or current != apunte.source:
            apunte.source = current
            apunte.output = traducir_falso(current)
            apunte.translated = True
    else:
        if current == apunte.output:
            return
        if current != apunte.source:
            apunte.source = current
            apunte.output = traducir_falso(current)

    # Unity convierte un `null` en cadena vacia al escribirlo.
    apunte.texto = apunte.output if apunte.output is not None else ''


def en_pantalla(arreglado, escribe_al_nacer, reescribe=False, cuadros=4):
    """Que dice el texto despues de `cuadros` cuadros del barrido.

    `escribe_al_nacer`: el dueno puso su contenido en el mismo cuadro en que
    se creo el objeto, que es lo que hace cualquier ventana armada por codigo.
    """
    contenido = 'RANURA 1'

    apunte = Apunte(contenido if escribe_al_nacer else '', arreglado)

    for cuadro in range(cuadros):
        if cuadro == 0 and not escribe_al_nacer:
            apunte.texto = contenido          # el dueno escribe al cuadro 1
        if reescribe:
            apunte.texto = contenido          # un contador, todos los cuadros

        sync(apunte, arreglado)

    return apunte.texto


CASOS = [
    ('ya tenia su texto al nacer (ranuras, stats, botones)', True, False),
    ('nace vacio y su dueno lo escribe despues', False, False),
    ('su dueno lo reescribe todos los cuadros (un contador)', True, True),
]

print('     %-54s %-12s %s' % ('caso', 'antes', 'ahora'))

borrados_antes = 0
for nombre, al_nacer, reescribe in CASOS:
    antes = en_pantalla(False, al_nacer, reescribe)
    ahora = en_pantalla(True, al_nacer, reescribe)

    if not antes:
        borrados_antes += 1

    print('     %-54s %-12s %s'
          % (nombre, repr(antes) if antes else 'VACIO', repr(ahora)))

    check(bool(ahora), 'el caso "%s" sigue quedando vacio' % nombre)
    check(ahora == traducir_falso('RANURA 1'),
          'el caso "%s" no termina traducido: dice %r' % (nombre, ahora))

control(borrados_antes > 0,
        'sin la bandera: %d de los %d casos terminan VACIOS —los que ya '
        'tenian su texto cuando el barrido los descubrio, o sea las ranuras, '
        'los stats, los botones del menu y los dialogos— y no se recuperan, '
        'porque el "" se toma como fuente nueva y la original se pierde'
        % (borrados_antes, len(CASOS)))

print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 9:
    print('RESULTADO: OK (lo nuevo pasa, los %d controles fallan)' % len(controles))
else:
    print('RESULTADO: MAL')
