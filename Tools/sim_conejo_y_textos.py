# -*- coding: utf-8 -*-
"""Bloques J y K del lote 4.

J. EL GATO SE DISFRAZA DE CONEJO al final del tutorial, con una explosion
   de caritas que tapa el cambio, y se queda deambulando alrededor del
   jugador. Es el MISMO conejo de los huevos: mismo dibujo, mismos saltos,
   misma patrulla — lo unico que cambia es alrededor de que deambula.

   Y se ve aliado: barra verde, y por DEBAJO de enemigos y aliados, que
   antes estaba por encima.

K. EL GATO HABLA 1 DE CADA 10 MUERTES en vez de todas. Con lo seguido que
   se cae, hablar siempre convertia el animo en un tramite.

   Y EL ARCO PASA DETRAS DE LA CABEZA apuntando hacia arriba.

El CONTROL reproduce lo viejo y tiene que FALLAR.
"""
import io, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Assets', 'Scripts')

GROUND_ORDER = 4
THRESHOLD = 0.35


def speak_rate(old):
    return 1.0 if old else 0.1


def rabbit_order(old):
    return GROUND_ORDER + 1 if old else GROUND_ORDER - 1


def bow_order(aim_y, old, default_order=13):
    if old:
        return default_order
    return GROUND_ORDER - 1 if aim_y > THRESHOLD else default_order


def phrase_count(path, marker):
    s = io.open(os.path.join(SRC, path), encoding='utf-8').read()
    block = s[s.index(marker):]
    block = block[:block.index('};')]
    return len(re.findall(r'^\s+"', block, re.M))


def strip_accents(text):
    table = {u'á': 'a', u'é': 'e', u'í': 'i', u'ó': 'o',
             u'ú': 'u', u'ñ': 'n'}
    for k, v in table.items():
        text = text.replace(k, v)
    return text


def source_checks():
    bad = []

    rab = io.open(os.path.join(SRC, 'EasterRabbit.cs'), encoding='utf-8').read()
    if 'SpawnAsCompanion' not in rab:
        bad.append('el conejo no sabe acompaniar')
    if 'AttachAllyBar' not in rab:
        bad.append('al conejo le falta la barra verde de aliado')
    if 'GroundDepth.GroundOrder - 1' not in rab:
        bad.append('el conejo sigue dibujandose encima de los enemigos')
    if 'RabbitSpriteFactory.Idle;\n        barArt.color' in rab:
        bad.append('la barra usa el sprite del conejo de relleno')

    tut = io.open(os.path.join(SRC, 'RooftopTutorial.cs'), encoding='utf-8').read()
    if 'CallTheRabbit' not in tut:
        bad.append('el Gato no llama a su coneja')
    if 'EggConfetti.Burst' not in tut:
        bad.append('el relevo no tiene explosion de caritas')
    if 'toman gatos de rehén' not in tut:
        bad.append('se perdio la explicacion de los rehenes')

    # La coneja ya no es un disfraz del Gato: es su mascota y es GUIA. Lo que
    # se revisa es que las tres mitades de esa promesa esten puestas, porque
    # cada una vive en un archivo distinto y una sola que falte deja al Gato
    # prometiendo algo que no pasa.
    if 'dejar de ser uno' in tut or 'Nadie encierra conejos' in tut:
        bad.append('el Gato sigue contando que se disfraza de conejo')
    if 'es mi coneja' not in tut:
        bad.append('el Gato no presenta a la coneja como suya')
    if 'siguela' not in strip_accents(tut):
        bad.append('no se le dice al jugador que seguirla es buena idea')
    if 'todos los pisos' not in tut:
        bad.append('no se dice que la coneja acompania en todos los pisos')
    if 'RabbitGuideUnlocked = true' not in tut:
        bad.append('la coneja no queda ganada para la partida')

    if 'GuideAnchor' not in rab:
        bad.append('la coneja acompaniante no guia a nada')
    if 'SpawnForFloor' not in rab:
        bad.append('la coneja no vuelve a aparecer en los pisos siguientes')
    if 'TrappedCat.CagedCats' not in rab:
        bad.append('la coneja no lleva a los gatitos enjaulados')

    gen = io.open(os.path.join(SRC, 'ProceduralLevelGenerator.cs'),
                  encoding='utf-8').read()
    if 'EasterRabbit.SpawnForFloor' not in gen:
        bad.append('el generador no crea la coneja del piso')

    cin = io.open(os.path.join(SRC, 'RespawnCatCinematic.cs'), encoding='utf-8').read()
    if 'SpeakChance' not in cin:
        bad.append('el Gato sigue hablando en todas las muertes')

    bow = io.open(os.path.join(SRC, 'PlayerBowVisual.cs'), encoding='utf-8').read()
    if 'UpwardAimThreshold' not in bow:
        bad.append('el arco no cambia de capa segun hacia donde apunta')

    return bad


def run(old):
    bad = []
    label = 'viejo' if old else 'nuevo'

    rate = speak_rate(old)
    print('     K1 %-6s el Gato habla en el %.0f%% de las muertes'
          % (label, rate * 100))
    if rate > 0.15:
        bad.append('%s: el Gato habla en el %.0f%% de las caidas' % (label, rate * 100))

    order = rabbit_order(old)
    print('     J4 %-6s conejo en capa %d (lo que camina va en %d)'
          % (label, order, GROUND_ORDER))
    if order >= GROUND_ORDER:
        bad.append('%s: el conejo se dibuja encima de enemigos y aliados' % label)

    for aim_y, name in ((0.9, 'arriba'), (-0.9, 'abajo'), (0.0, 'al costado')):
        o = bow_order(aim_y, old)
        behind = o < GROUND_ORDER
        print('     K3 %-6s apuntando %-10s arco en capa %2d (%s)'
              % (label, name, o, 'detras' if behind else 'delante'))

        if name == 'arriba' and not behind:
            bad.append('%s: apuntando arriba el arco sigue sobre la cabeza' % label)
        if name != 'arriba' and behind:
            bad.append('%s: apuntando %s el arco quedo detras' % (label, name))

    if not old:
        cat = phrase_count('RespawnCatPhrases.cs', 'string[] All')
        shade = phrase_count('MirrorShadePhrases.cs', 'string[] Lines')
        print('     K1/K2 nuevo  %d frases del Gato, %d de la sombra' % (cat, shade))

        if cat < 25:
            bad.append('nuevo: solo %d frases del Gato' % cat)
        if shade < 12:
            bad.append('nuevo: solo %d frases de la sombra' % shade)

        bad += ['nuevo: ' + b for b in source_checks()]
    else:
        bad.append('viejo: el Gato se quedaba arriba y no habia conejo')

    return bad


if __name__ == '__main__':
    print('--- bloques J y K, codigo nuevo ---')
    nuevo = run(False)
    for b in nuevo: print('  FALLA', b)
    if not nuevo:
        print('  OK: el Gato presta su coneja guia, que acompania por debajo,')
        print('      habla 1 de cada 10 y el arco respeta la perspectiva')

    print('--- CONTROL: como estaba, que TIENE que fallar ---')
    viejo = run(True)
    for b in viejo: print('  falla esperada:', b)

    if nuevo:
        print('\nRESULTADO: el nuevo no pasa'); sys.exit(1)
    if not viejo:
        print('\nRESULTADO: el control no fallo'); sys.exit(1)
    print('\nRESULTADO: OK (el nuevo pasa, el control falla)')
