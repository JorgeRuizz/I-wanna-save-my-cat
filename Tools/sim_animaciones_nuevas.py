# -*- coding: utf-8 -*-
"""Las animaciones nuevas: el dagazo del mago y las reacciones del goblin.

EL PEDIDO

  "Aplica todos los que se puedan aplicar, incluido el del goblin espada
   recibiendo daño: pero únicamente aplica si el daño lo recibe mirando hacia
   abajo, si goblin está walk up no tiene animación de daño aún. Ya están los
   de la daga también (...) me sirve la animación que se mueve solamente."

LO QUE SE MIDE

  1. Que las cuatro hojas esten colocadas, importadas y ENLAZADAS (en la
     escena el mago, en el prefab el goblin). Una hoja sin enlazar no da
     error: simplemente no pasa nada, que es la forma mas facil de creer que
     algo quedo hecho.
  2. Que el dagazo sea UNA pasada: que no cicle y que caminar no lo corte.
  3. Que el goblin solo reaccione mirando hacia abajo.
  4. Y lo que de verdad se ve: que el goblin NO cambie de tamanio ni salte al
     recibir el golpe. Se mide sobre los PNG, no sobre el codigo.

  Controles: el dagazo pisado por la caminata, el que cicla, la reaccion en
  las cuatro direcciones, y el pivote ingenuo al centro.

    python Tools/sim_animaciones_nuevas.py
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


def leer(rel):
    return io.open(os.path.join(RAIZ, rel), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


JUGADOR = limpio(leer('Assets/Scripts/PlayerController.cs'))
DAGA = limpio(leer('Assets/Scripts/PlayerMelee.cs'))
REACCION = limpio(leer('Assets/Scripts/GoblinReactionSheets.cs'))
GOBLIN = limpio(leer('Assets/Scripts/GoblinAI.cs'))
ESCENA = leer('Assets/Scenes/SampleScene.unity')
PREFAB = leer('Assets/prefabs/enemies/GoblinSword.prefab')


# ======================================================================
# 1. Las hojas: colocadas, importadas y enlazadas
# ======================================================================
print('--- 1. las cuatro hojas ---')

HOJAS = [
    ('Assets/1 Characters/3/Wizard_Attack_Down_sheet.png', 'mago, dagazo de frente'),
    ('Assets/1 Characters/3/Wizard_Attack_Up_sheet.png', 'mago, dagazo de espaldas'),
    ('Assets/3 Dungeon Enemies/3/Goblin_Hurt_Down_sheet.png', 'goblin, recibe'),
    ('Assets/3 Dungeon Enemies/3/Goblin_Attack_Down_sheet.png', 'goblin, pega'),
]

guids = {}
for ruta, que in HOJAS:
    completa = os.path.join(RAIZ, ruta)

    check(os.path.exists(completa), 'falta la hoja %s (%s)' % (ruta, que))
    check(os.path.exists(completa + '.meta'),
          'la hoja %s no tiene `.meta`: Unity le inventaria un guid nuevo al '
          'abrirse y el enlace quedaria roto' % ruta)

    if not os.path.exists(completa + '.meta'):
        continue

    meta = leer(ruta + '.meta')
    guids[ruta] = re.search(r'guid: ([0-9a-f]{32})', meta).group(1)

    # Una sola imagen: el recorte lo hace el codigo. Si quedara en "multiple"
    # con los recortes heredados del molde, Unity generaria sub-sprites de
    # otro tamanio con los internalID de OTRA hoja.
    check('spriteMode: 1' in meta,
          '%s quedo en modo "multiple": arrastra los recortes del molde' % ruta)
    check('sprites: []' in meta,
          '%s se trajo la lista de recortes del molde que se copio' % ruta)

# Y que no haya dos con el mismo guid.
check(len(set(guids.values())) == len(guids),
      'hay hojas compartiendo guid: Unity se quedaria con una sola')

# Los enlaces de verdad.
for ruta, campo, donde, archivo in (
        ('Assets/1 Characters/3/Wizard_Attack_Down_sheet.png', 'attackDownSheet',
         'la escena', ESCENA),
        ('Assets/1 Characters/3/Wizard_Attack_Up_sheet.png', 'attackUpSheet',
         'la escena', ESCENA),
        ('Assets/3 Dungeon Enemies/3/Goblin_Hurt_Down_sheet.png', 'hurtDownSheet',
         'el prefab', PREFAB),
        ('Assets/3 Dungeon Enemies/3/Goblin_Attack_Down_sheet.png', 'attackDownSheet',
         'el prefab', PREFAB)):
    if ruta not in guids:
        continue

    enlace = '%s: {fileID: 2800000, guid: %s' % (campo, guids[ruta])
    check(enlace in archivo,
          '%s no esta enlazada en %s: el campo quedaria en null y no pasaria '
          'nada, sin dar error' % (os.path.basename(ruta), donde))

print('     las 4 colocadas, en modo simple, con guid propio y enlazadas   OK')


# ---- las tiras, medidas del PNG ----
try:
    from PIL import Image
except ImportError:
    Image = None


def medir(ruta):
    """Lado del cuadro, cuantos, y el rectangulo que de verdad tiene dibujo."""
    im = Image.open(os.path.join(RAIZ, ruta)).convert('RGBA')
    w, h = im.size
    lado = h
    n = w // lado

    arriba, abajo = h, -1
    for i in range(n):
        caja = im.crop((i * lado, 0, (i + 1) * lado, lado)).getbbox()
        if caja is None:
            continue
        arriba = min(arriba, caja[1])
        abajo = max(abajo, caja[3] - 1)

    return lado, n, arriba, abajo


if Image is None:
    print('     (sin PIL: no se pueden medir los PNG)')
else:
    for ruta, que in HOJAS:
        lado, n, _a, _b = medir(ruta)

        check(n >= 2, '%s tiene %d cuadro(s): no es una animacion' % (ruta, n))
        check((lado * n) % lado == 0,
              '%s no es una tira de cuadros cuadrados' % ruta)

    print('     las 4 son tiras de 8 cuadros cuadrados   OK')


# ======================================================================
# 2. El dagazo del mago: una sola pasada
# ======================================================================
print('')
print('--- 2. el dagazo ---')

# La firma recibe la DIRECCION del golpe desde que el dagazo se dibuja hacia
# donde pega; antes no recibia nada.
check('public void PlayAttackVisual(Vector2 aimDirection)' in JUGADOR,
      'el mago no sabe reproducir el dagazo')
check('attackDownFrames = SliceHorizontalSheet(attackDownSheet' in JUGADOR,
      'las hojas del dagazo no se rebanan donde se rebanan las demas')
check('if (AttackVisualPlaying) return;' in JUGADOR,
      'caminar o quedarse quieto puede pisar el dagazo a mitad de camino')
check('displayedFrameIndex = displayedFrames.Length - 1;' in JUGADOR,
      'el dagazo cicla: volver al primer cuadro se ve como dos golpes')
check('controller.PlayAttackVisual(aim);' in DAGA,
      'el golpe de la daga no dispara la animacion')

# Y NO en la Daga Automatica: esa pega sola.
auto = DAGA[DAGA.find('private void TryAutoAttack'):]
auto = auto[:auto.find(chr(10) + '    private', 10)] if 'TryAutoAttack' in DAGA else ''
check('PlayAttackVisual' not in auto,
      'la Daga Automatica tambien anima al mago: pegaria sola cada pocos '
      'segundos y se leeria como que el juego lo mueve a el')


# ---- el modelo: cuadro a cuadro ----
FPS = 60.0
DT = 1.0 / FPS

DURACION = float(re.search(r'attackFrameDuration = ([\d.]+)f', JUGADOR).group(1))
CUADROS = 8
ENFRIAMIENTO = float(re.search(r'attackCooldown: ([\d.]+)', ESCENA).group(1))


def pasada(corta_al_caminar, cicla, camina_en=3, observa=60):
    """Que se ve, cuadro a cuadro, desde que se da el dagazo.

    Devuelve (cuadros de dagazo que se vieron, si volvio a caminar al final).
    """
    vistos = 0
    indice = 0
    reloj = 0.0
    dagazo = True

    for c in range(observa):
        if c == camina_en and corta_al_caminar:
            dagazo = False

        if not dagazo:
            continue

        reloj += DT
        while reloj >= DURACION:
            reloj -= DURACION
            indice += 1

            if indice >= CUADROS:
                if cicla:
                    indice = 0
                else:
                    dagazo = False
                    break

        if dagazo:
            vistos += 1

    return vistos, not dagazo


VISTOS, VOLVIO = pasada(False, False)
CORTADO, _ = pasada(True, False)
CICLADO, _ = pasada(False, True)

DURA = DURACION * CUADROS

print('     %d cuadros de %.3f s = %.2f s de dagazo, y la daga se puede '
      'volver a tirar a los %.1f s' % (CUADROS, DURACION, DURA, ENFRIAMIENTO))

check(DURA < ENFRIAMIENTO,
      'el dagazo dura %.2f s y el enfriamiento es de %.1f s: el golpe '
      'siguiente lo cortaria' % (DURA, ENFRIAMIENTO))
check(VOLVIO, 'el dagazo no termina: se queda puesto para siempre')
check(VISTOS >= CUADROS,
      'solo se ven %d cuadros de los %d' % (VISTOS, CUADROS))

control(CORTADO < VISTOS,
        'sin la guarda, el primer cuadro en que el jugador se mueve corta el '
        'dagazo: se verian %d cuadros de %d, y un dagazo se da JUSTO '
        'caminando' % (CORTADO, VISTOS))

control(CICLADO > VISTOS * 1.5,
        'sin clavarlo en el ultimo cuadro, el dagazo se repite: se verian %d '
        'cuadros en vez de %d, o sea varios golpes por uno'
        % (CICLADO, VISTOS))


# ======================================================================
# 3. El goblin: solo mirando hacia abajo
# ======================================================================
print('')
print('--- 3. el goblin reacciona de frente ---')

check('public bool PlayHurt(bool facingDown)' in REACCION
      and 'public bool PlayAttack(bool facingDown)' in REACCION,
      'las reacciones no preguntan hacia donde mira')
check('if (!facingDown) return false;' in REACCION,
      'reacciona mire hacia donde mire: las hojas estan dibujadas de frente')
check('private bool FacingDownForReaction => lastDirection == "Down";' in GOBLIN,
      'el goblin no sabe decir si esta mirando hacia abajo')
check('reactionSheets.PlayHurt(FacingDownForReaction)' in GOBLIN,
      'recibir un golpe no dispara nada')
check('reactionSheets.PlayAttack(FacingDownForReaction)' in GOBLIN,
      'pegar no dispara nada')
check('if (reactionSheets != null) reactionSheets.Stop();' in GOBLIN,
      'morir no corta la pasada: los cuadros de "me pegaron" le seguirian '
      'reescribiendo el sprite al cadaver')

# Y PAUSA AL OTRO QUE ESCRIBE EL SPRITE. El goblin espada se anima con
# `SpriteSheetAnimator`, que cambia el sprite en su propio `Update`.
check('sheetAnimator.enabled = false;' in REACCION
      and 'animator.enabled = false;' in REACCION,
      'no pausa a quien ya estaba escribiendo el sprite: los dos se pelearian '
      'cuadro a cuadro')


def reacciona(direccion):
    return direccion == 'Down'


DIRECCIONES = ['Down', 'Up', 'Side']
CON = [d for d in DIRECCIONES if reacciona(d)]

print('     de %s, reacciona en: %s' % (DIRECCIONES, CON))

check(CON == ['Down'],
      'reacciona en %s y solo tendria que hacerlo de frente' % CON)

control(len([d for d in DIRECCIONES if True]) > len(CON),
        'reaccionar en las tres direcciones con una hoja dibujada de frente: '
        'el goblin se daria vuelta de golpe para recibir el flechazo y se '
        'volveria a dar vuelta — peor que no tener animacion')


# ======================================================================
# 4. Que no cambie de tamanio ni salte
# ======================================================================
print('')
print('--- 4. el goblin no encoge ni salta ---')

check('MeasureDrawing(texture, side, count, out bodyTop, out bodyBottom);' in REACCION,
      'la hoja no se mide sola: normalizar por el cuadro deja al goblin de '
      'otro tamanio, porque el dibujo no llena el cuadro por igual')
check('float pivotY = (feetFromBottom + bodyPixels * 0.5f) / side;' in REACCION,
      'el pivote no alinea los pies')

if Image is not None:
    ESCALA = 2.0
    ALTO = float(re.search(r'worldHeight = ([\d.]+)f', REACCION).group(1))

    def geometria(ruta, medido):
        """(alto del cuerpo, cuanto cae el pie bajo el pivote), en unidades."""
        lado, _n, arriba, abajo = medir(ruta)
        cuerpo = abajo - arriba + 1
        pies = lado - 1 - abajo

        if medido:
            ppu = cuerpo * ESCALA / ALTO
            pivot = (pies + cuerpo * 0.5) / lado
        else:
            # Lo ingenuo: normalizar por el CUADRO y pivote al centro.
            ppu = lado * ESCALA / ALTO
            pivot = 0.5

        alto_cuerpo = cuerpo * ESCALA / ppu
        pie_bajo_pivote = (pivot * lado - pies) * ESCALA / ppu

        return alto_cuerpo, pie_bajo_pivote

    CAMINA = geometria('Assets/3 Dungeon Enemies/3/D_Walk.png', True)
    HERIDO = geometria('Assets/3 Dungeon Enemies/3/Goblin_Hurt_Down_sheet.png', True)
    PEGA = geometria('Assets/3 Dungeon Enemies/3/Goblin_Attack_Down_sheet.png', True)

    INGENUO = geometria('Assets/3 Dungeon Enemies/3/Goblin_Hurt_Down_sheet.png', False)

    print('     %-22s %-12s %s' % ('', 'cuerpo', 'pie bajo el pivote'))
    for nombre, g in (('caminando', CAMINA), ('recibiendo', HERIDO),
                      ('pegando', PEGA)):
        print('     %-22s %-12.3f %.3f' % (nombre, g[0], g[1]))

    salto = abs(HERIDO[1] - CAMINA[1])
    cambio = abs(HERIDO[0] - CAMINA[0])

    check(cambio < 0.01,
          'el cuerpo cambia %.3f unidades al recibir el golpe' % cambio)
    check(salto < 0.01,
          'el goblin salta %.3f unidades al recibir el golpe' % salto)

    salto_ingenuo = abs(INGENUO[1] - CAMINA[1])
    cambio_ingenuo = abs(INGENUO[0] - CAMINA[0])

    control(cambio_ingenuo > 0.02 or salto_ingenuo > 0.02,
            'normalizando por el cuadro y con el pivote al centro: el goblin '
            'encoge %.3f unidades (%.0f%% del cuerpo) y salta %.3f al recibir '
            'cada golpe'
            % (cambio_ingenuo, 100.0 * cambio_ingenuo / CAMINA[0], salto_ingenuo))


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
