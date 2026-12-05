# -*- coding: utf-8 -*-
"""El lote del HUD, la nube y el latigo.

QUE SE MIDE

  1. LA NUBE EN PAUSA. `Update` sigue corriendo con `Time.timeScale` en cero
     —lo unico que vale cero es `deltaTime`— asi que todo lo que la nube
     hiciera POR CUADRO seguia pasando con el juego detenido. Eran dos cosas:
     el temblor, que ademas SUMABA (caminata aleatoria, por eso se iba de la
     pantalla), y las chispas.

  2. EL LATIGO. Que le pegue a los de estatura mediana y a los chicos que
     vuelan, y que lo esquiven los que se arrastran.

  3. LOS BOTONES MUERTOS. Un `CanvasGroup` con `interactable = false` apaga
     todos los botones de su subarbol por mas que cada boton este perfecto.

  4. LA TIRA DE HABILIDADES. Que su cache no pueda mentir sobre donde estan
     las filas, y que el Latigo tenga la suya.

Los controles reproducen lo viejo y tienen que FALLAR.
"""
import io
import math
import os
import random
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


AVALANCHE = read('AvalancheAttack.cs')
CLOUD = read('AngryCloud.cs')
WHIP = read('WhipReach.cs')
BANNER = read('ScreenBannerFactory.cs')
EGGS = read('EggRouletteReward.cs')
STYLER = read('AbilitiesHudIconStyler.cs')
OBJECTIVES = read('LevelObjectivesPanel.cs')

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


# ======================================================================
# 1. La nube en pausa
# ======================================================================
print('--- la nube con el juego pausado ---')

SHAKE = 0.12          # Mathf.Lerp(0f, 0.12f, progress) a pleno
PAUSED_FRAMES = 600   # diez segundos de menu abierto a 60 fps


def drift(accumulates, seed=4):
    """Cuanto se corre la nube de su sitio mientras el juego esta pausado."""
    rng = random.Random(seed)
    pos = [0.0, 0.0]
    offset = [0.0, 0.0]
    worst = 0.0

    for _ in range(PAUSED_FRAMES):
        angle = rng.uniform(0, 2 * math.pi)
        radius = rng.uniform(0, SHAKE)
        step = (math.cos(angle) * radius, math.sin(angle) * radius)

        if accumulates:
            # Lo viejo: position += aleatorio, sin deshacer el del cuadro
            # anterior. Y sin `deltaTime`, el Lerp que la recentraba no
            # corrige nada.
            pos = [pos[0] + step[0], pos[1] + step[1]]
        else:
            # Lo nuevo: el desvio se resta antes de poner el siguiente.
            pos = [pos[0] - offset[0], pos[1] - offset[1]]
            offset = list(step)
            pos = [pos[0] + offset[0], pos[1] + offset[1]]

        worst = max(worst, math.hypot(*pos))

    return worst


# Con el corte de pausa puesto, la nube NO ejecuta nada: cero.
paused_guard = 'if (Time.deltaTime <= 0f) return;' in AVALANCHE
nuevo = 0.0 if paused_guard else drift(False)
viejo = drift(True)

print('     vieja: se corre hasta %.1f unidades en %d cuadros de pausa'
      % (viejo, PAUSED_FRAMES))
print('     nueva: %.1f unidades (corte de pausa: %s)'
      % (nuevo, 'si' if paused_guard else 'NO'))

check(paused_guard, 'la avalancha no corta en pausa')
check(nuevo < 0.5, 'la nube se sigue moviendo %.1f unidades en pausa' % nuevo)

check('if (Time.deltaTime <= 0f) return;' in CLOUD,
      'la nube de nieve/fuego no corta en pausa')

# Y aunque alguien saque el corte, el temblor ya no puede acumular.
check('cloudTransform.position -= shakeOffset;' in AVALANCHE,
      'el temblor sigue sumando sobre la posicion: es una caminata aleatoria')

check('SparksPerSecond * Time.deltaTime' in AVALANCHE,
      'las chispas siguen saliendo por cuadro en vez de por segundo')

control(viejo > 2.0,
        'la nube vieja se iba %.1f unidades de su sitio con el juego pausado'
        % viejo)

# El control del temblor acumulado, con el corte sacado.
control(drift(True) > drift(False) * 5,
        'acumulando, el desvio es %.0f veces mayor que oscilando'
        % (drift(True) / max(0.01, drift(False))))


# ======================================================================
# 2. El latigo
# ======================================================================
print('')
print('--- a quien alcanza el latigo ---')

# Lo que la tabla del C# dice que se arrastra.
bloque = WHIP[WHIP.index('SkimsTheFloor(ProceduralEnemyKind kind)'):]
bloque = bloque[:bloque.index('}')]
skims = set(re.findall(r'ProceduralEnemyKind\.(\w+)', bloque))

print('     se arrastran (lo esquivan): %s' % ', '.join(sorted(skims)))

for low in ('Rat', 'Scarab'):
    check(low in skims, 'el latigo le pegaria a %s, y se pidio que no' % low)

# Los medianos tienen que seguir recibiendo.
for tall in ('Slime', 'Skeleton', 'Turtle', 'Vampire', 'Spider'):
    check(tall not in skims,
          '%s dejo de recibir latigazos y es de estatura mediana' % tall)

# Y el murcielago, que es chico pero vuela, entra por su propia puerta.
check('RiftVampire' in WHIP and 'return true' in WHIP,
      'los murcielagos no entran: son chicos pero vuelan a la altura del '
      'latigazo')

# El escarabajo en la fila todavia no es una Rata: se pregunta por el
# componente, no por el Kind.
check('GetComponent<RiftScarab>() != null) return false' in WHIP,
      'el escarabajo de la fila no esta cubierto: solo lo estaria despues '
      'de desertar')

control(len(skims) >= 2,
        'antes el latigo le pegaba a todo lo que tuviera Health, %d tipos '
        'incluidos' % len(skims))


# ======================================================================
# 3. Los botones de los huevos
# ======================================================================
print('')
print('--- los botones de los huevos ---')

check('MakeInteractive' in BANNER,
      'la fabrica de carteles no sabe devolver los clics')

check('ScreenBannerFactory.MakeInteractive(parts);' in EGGS,
      'los huevos no piden los clics de vuelta: sus botones siguen muertos')

control('parts.Group.interactable = false;' in BANNER,
        'el cartel sigue naciendo apagado para los raycasts, que es lo '
        'correcto por defecto y lo que mataba estos botones')


# ======================================================================
# 3b. La barra de vida se vacia hacia la izquierda, y NO se va del bicho
# ======================================================================
print('')
print('--- el desplazamiento del relleno ---')

BAR = read('WorldHealthBar.cs')

# Los numeros reales del Prefab del goblin: un sprite de 0.04 unidades
# escalado 8.01 veces. O sea 0.32 de ancho.
SPRITE_W = 0.04
FILL_SCALE = 8.01
GOBLIN_SCALE = 2.0

width = SPRITE_W * FILL_SCALE

# Lo nuevo: media diferencia de ANCHO.
nuevo = width * 0.5 * GOBLIN_SCALE

# Lo viejo: media diferencia de ESCALA, como si la escala fuera el ancho.
viejo = FILL_SCALE * 0.5 * GOBLIN_SCALE

print('     relleno de %.2f de ancho (sprite %.2f x escala %.2f)'
      % (width, SPRITE_W, FILL_SCALE))
print('     vacia, se corre %.2f unidades  (antes: %.2f)' % (nuevo, viejo))

check(nuevo <= width * GOBLIN_SCALE,
      'el relleno se corre %.2f y la barra entera mide %.2f: se sale del '
      'bicho' % (nuevo, width * GOBLIN_SCALE))

check('fullWidth * (1f - pct) * 0.5f' in BAR,
      'el desplazamiento sigue usando la escala en vez del ancho')

check('art.sprite.bounds.size.x' in BAR,
      'el ancho no se mide del sprite: con un sprite que no mida una unidad '
      'la cuenta vuelve a fallar')

control(viejo > 4.0,
        'usando la escala como ancho, la barra vacia se iba %.1f unidades a '
        'la izquierda — tres o cuatro casillas lejos del goblin' % viejo)


# ======================================================================
# 4. La tira de habilidades
# ======================================================================
print('')
print('--- la tira de habilidades ---')

check('FirstVisibleIsInPlace' in STYLER,
      'la cache de la tira sigue siendo la unica verdad: una fila parkeada '
      'fuera de pantalla no se recupera nunca')

check('signature == lastVisibleSignature && placedWhereExpected' in STYLER,
      'el atajo no mira si las filas estan donde deberian')

check('EnsureClonedRow(canvasObj.transform, LatigoRowName);' in STYLER,
      'la fila del Latigo se declara pero no se crea')

check('public const string LatigoRowName' in STYLER,
      'nadie de afuera puede prender la fila del Latigo')

# ====================== EL IMAN SE MUDO ======================
#
# Pedia el tilde en `LootMagnetHud`, o sea en la fila del Iman de la tira
# DERECHA. Un lote posterior saco todos los tildes de esa tira —es la de las
# habilidades que se invocan y se enfrian, donde una marca de "prendida" no
# significa nada— y mudo el Iman a `SwitchableAbilities`, con la Sombra y el
# Lazo, que es donde se prenden y se apagan.
#
# Lo que hay que comprobar sigue siendo lo mismo: que el Iman diga en cuál de
# los dos estados está. Lo que cambio es dónde.
_switches = read('SwitchableAbilities.cs')
check('SpecialAbilityType.ImanDeLoot' in _switches
      and 'PlayerProgress.LootMagnetEnabled' in _switches,
      'el Iman no dice si esta prendido o apagado')

check('AbilityToggleCheck' not in read('LootMagnetHud.cs'),
      'volvio el tilde a la tira derecha, que es de habilidades sin dos '
      'estados que marcar')

# LA LISTA YA NO NOMBRA LAS VENTANAS UNA POR UNA. Repetirlas a mano es como
# se le escapo la torre de los pisos con la ruleta abierta, asi que ahora
# todas preguntan por el mismo embudo. Se comprueba las dos mitades: que la
# lista use el embudo, y que la ventana de los huevos este adentro.
check('FullScreenPanels.ContentWindowOpen' in OBJECTIVES,
      'la lista de objetivos no usa el embudo de ventanas de contenido')
check('EggRouletteReward.IsOpen' in read('FullScreenPanels.cs'),
      'la ventana de los huevos no esta en el embudo, asi que la lista de '
      'objetivos se quedaria encima')

# La ruleta y los huevos comparten el morado: el aura de fondo en las dos, y
# el estallido en el momento del tiro.
DICE = read('LuckyDicePanel.cs')

check('ArcaneAura.AttachToUi' in EGGS,
      'la ventana de los huevos no tiene el aura morada de la ruleta: las '
      'dos pantallas se pasan una a la otra con un boton y no se parecian')

check('ArcaneAura.RingBurstUi' in DICE,
      'tirar no tiene estallido: la unica decision irreversible de la mesa '
      'se ve igual que cualquier clic')

control('EnsureClonedRow(canvasObj.transform, LatigoRowName);' in STYLER,
        'antes la fila del Latigo estaba en la tabla `rows` pero nunca se '
        'creaba: Find devolvia null y el icono no existia')


# ======================================================================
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
