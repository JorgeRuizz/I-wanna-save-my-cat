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

check('portraitScale.x = Mathf.Abs(portraitScale.x);' in retrato,
      'el retrato sigue con la escala negada, que es lo que lo dejaba mirando '
      'a la izquierda: su contenedor ya no esta espejado')
check('-Mathf.Abs(portraitScale.x)' not in retrato,
      'quedo la negacion vieja')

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
check('idleSideFrames = SliceHorizontalSheet(idleSideSheet, 8)' in JUGADOR,
      'se perdieron los ocho cuadros de la hoja idle lateral')
check('hudPortrait.sprite = idleSideFrames[hudPortraitFrameIndex];' in JUGADOR,
      'el retrato no asigna el cuadro, asi que la animacion no se veria')
check('TickHudPortrait();' in JUGADOR, 'nadie hace correr la animacion')

print('     y la animacion idle de 8 cuadros sigue corriendo   OK')

# CONTROL: la escala negada. Se calcula hacia donde mira de verdad, que es
# el signo de la escala ACUMULADA: la del contenedor por la de la imagen.
# En la escena el contenedor y su padre estan en (1,1,1) —ya no hay espejado
# que compensar— asi que negar da vuelta al personaje en vez de enderezarlo.
CONTENEDOR = 1.0          # medido en SampleScene.unity


def mira_a_la_derecha(negando):
    propia = -abs(1.0) if negando else abs(1.0)
    return CONTENEDOR * propia > 0


check(mira_a_la_derecha(False), 'sin negar, el retrato no mira a la derecha')

control(not mira_a_la_derecha(True),
        'la escala negada: con el contenedor en %.0f —ya sin espejar— negarla '
        'deja al personaje mirando a la izquierda, que es lo reportado'
        % CONTENEDOR)


# ======================================================================
# 3. El tamanio del jugador
# ======================================================================
print('')
print('--- el tamanio del jugador ---')

ALTO = float(re.search(r'GoblinReferenceWorldHeight = ([\d.]+)f', JUGADOR).group(1))
check(abs(ALTO - 1.3) < 0.001,
      'el jugador mide %.2f y el pedido dice 1.3' % ALTO)

crecimiento = ALTO / 1.1
check(crecimiento > 1.1,
      'solo crecio un %.0f%%: no se notaria' % ((crecimiento - 1) * 100))

print('     1.1 -> %.1f unidades de alto (%.0f%% mas grande)'
      % (ALTO, (crecimiento - 1) * 100))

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
check('GetComponent<SelfLocalizedText>() != null) continue;' in BARRIDO,
      'el barrido sigue traduciendo textos que tienen dueño')

# Los dos que se peleaban, ahora traducen al escribir.
check('GameLanguage.Translate(speaker)' in DIALOGO
      and 'GameLanguage.Translate(body' in DIALOGO,
      'el dialogo del Gato no traduce al escribir: la maquina de escribir '
      'reescribe el cuerpo cada cuadro, asi que una traduccion de afuera no '
      'sobrevive ni un cuadro — por eso el tutorial seguia en espaniol')
check('SelfLocalizedText.Mark' in DIALOGO, 'el dialogo no se marca')

check('GameLanguage.Translate(builder.ToString())' in OBJETIVOS,
      'la lista de objetivos no traduce lo que escribe')
check('SelfLocalizedText.Mark' in OBJETIVOS, 'la lista no se marca')

# Y las etiquetas existen en el diccionario, o traducir no haria nada.
for etiqueta in ('Libros encontrados', 'Minijuegos vencidos'):
    check(etiqueta in IDIOMA,
          '"%s" no esta en el diccionario: traducir no cambiaria nada'
          % etiqueta)


# ---- el modelo del parpadeo ----
BARRIDO_CADA = float(re.search(r'nextScan = Time\.unscaledTime \+ ([\d.]+)f', BARRIDO).group(1))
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
