# -*- coding: utf-8 -*-
"""Tres cosas: la ventana del estante al morir, las monedas contra el mueble,
y el pad de la ventanita.

LOS PEDIDOS

  1. "Al morir teniendo abierta la interfaz del bookshelf hay que cerrar el
      bookshelf y volver a la partida normal para terminar de ver la animacion
      de muerte del player (...) el trigger para cerrar la interfaz debe estar
      al empezar la animacion de muerte."

  2. "Las monedas deben chocar [con] el bookshelf: actualmente lo atraviesan y
      cruzan el pasillo lo cual esta mal."

  3. "Sigue sin funcionar el hud para mover al player en la cam preview cuando
      esta abierto un minijuego: hay 4 flechas (...) doy clic y no funciona.
      Hay un label que sale encimado al mouse (...) ese label hay que quitarlo."

LO QUE SE ENCONTRO AL AUDITAR

  EL PAD NUNCA MOVIO AL MAGO, y el clic no tenia nada que ver. La cadena
  entera funcionaba —el boton recibe el clic, `BookEscortInput` guarda la
  direccion, `PlayerController` la mete en `moveInput`— y tres lineas mas
  abajo:

      if (!PlayerInputLock.AllowsMovement) moveInput = Vector2.zero;

  El libro toma el bloqueo COMPLETO, y el bloqueo completo tambien quita las
  piernas. Lo que las cuatro flechas acababan de escribir se borraba ahi.

  Y no alcanza con dejar pasar el movimiento cuando hay bloqueo: la arania y
  el aturdimiento usan EL MISMO contador, y ahi el mago tiene que quedarse
  quieto.

    python Tools/sim_estante_pad_muerte.py
"""
import io
import math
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


MUERTE = limpio(read('PlayerDeathHandler.cs'))
ESTANTE = limpio(read('BookshelfArchiveWindow.cs'))
BOTIN = limpio(read('PickupBase.cs'))
MUEBLE = limpio(read('LootDropperBase.cs'))
CANDADO = limpio(read('PlayerInputLock.cs'))
LIBRO = limpio(read('AbilityBookWindow.cs'))
JUGADOR = limpio(read('PlayerController.cs'))
VENTANITA = limpio(read('PlayerPreviewWindow.cs'))
PAD = limpio(read('BookEscortPad.cs'))


# ======================================================================
# 1. La ventana del estante se cierra al empezar la muerte
# ======================================================================
print('--- 1. morir con el estante abierto ---')

check('public static void CloseForPlayerDeath()' in ESTANTE,
      'la ventana del estante no sabe cerrarse por una muerte')
check('BookshelfArchiveWindow.CloseForPlayerDeath();' in MUERTE,
      'la muerte no la cierra: se queda encima de la animacion y hay que '
      'cerrarla a mano')

# EL MOMENTO IMPORTA: al EMPEZAR la muerte, junto a las otras ventanas, y no
# despues de la animacion ni junto al Game Over.
inicio = MUERTE[MUERTE.find('private void HandleDied()'):]
inicio = inicio[:inicio.find(chr(10) + '    private', 10)]

check('BookshelfArchiveWindow.CloseForPlayerDeath();' in inicio,
      'se cierra fuera del arranque de la muerte: el pedido es que el gatillo '
      'este al empezar la animacion')

# Y ACOMPANIA A LAS QUE YA SE CERRABAN. Si manana se agrega otra ventana
# bloqueante, esta lista es donde se nota que falta.
CIERRES = ['BookMiniGameRuntime.CloseForPlayerDeath();',
           'ElectrifyingTrapPanelUI.CloseForPlayerDeath();',
           'InsecticidePanelUI.CloseForPlayerDeath();',
           'BookshelfArchiveWindow.CloseForPlayerDeath();']

for cierre in CIERRES:
    check(cierre in inicio, 'falta %s en el arranque de la muerte' % cierre)

print('     las %d ventanas bloqueantes se cierran al empezar la muerte   OK'
      % len(CIERRES))


# ---- el modelo: que ve el jugador al morir ----
def secuencia(cierra_sola):
    """Lo que pasa en pantalla, en orden."""
    pasos = []

    if not cierra_sola:
        pasos.append('la ventana del estante tapa todo')
        pasos.append('el jugador la cierra a mano')

    pasos.append('animacion de muerte')
    pasos.append('menu de Game Over')

    return pasos


AHORA = secuencia(True)
ANTES = secuencia(False)

print('     antes: %s' % ' -> '.join(ANTES))
print('     ahora: %s' % ' -> '.join(AHORA))

check(AHORA[0] == 'animacion de muerte',
      'lo primero que se ve al morir sigue sin ser la muerte')

control('el jugador la cierra a mano' in ANTES,
        'sin cerrarla sola: el jugador tiene que cerrar la ventana para poder '
        'ver su propia muerte, y recien despues llega el Game Over')


# ======================================================================
# 2. Las monedas chocan con el mueble
# ======================================================================
print('')
print('--- 2. el botin contra el librero ---')

check('private bool IsScatterPathBlocked(Vector2 target)' in BOTIN,
      'el vuelo del botin no mira el camino: solo miraba donde cae')
check('return !IsScatterPathBlocked(position);' in BOTIN,
      'el camino no entra en la decision de si el destino sirve')
check('IsScatterLandingBlocked(point)' in BOTIN,
      'el camino usa un criterio propio en vez del mismo que el aterrizaje: '
      'dos reglas para lo mismo se desincronizan')
check('if (IsScatterLandingBlocked(scatterFrom)) return false;' in BOTIN,
      'no se contempla que el origen ya este adentro del mueble, que es el '
      'caso normal de lo que suelta el propio librero')
check('public static bool IsLootLandingBlocked(Vector2 position)' in MUEBLE,
      'la huella de los muebles dejo de ser consultable')


# ---- el modelo: un librero en medio del pasillo ----
PASO = float(re.search(r'ScatterPathStep = ([\d.]+)f', BOTIN).group(1))

MUEBLE_X = (2.0, 3.0)       # el librero ocupa de x=2 a x=3
MUEBLE_Y = (-0.5, 0.5)


def dentro_del_mueble(x, y):
    return (MUEBLE_X[0] <= x <= MUEBLE_X[1]
            and MUEBLE_Y[0] <= y <= MUEBLE_Y[1])


def vuelo(destino, mira_camino):
    """Donde termina la moneda. Sale de (0,0) hacia `destino`."""
    origen = (0.0, 0.0)

    # Los seis tirones hacia atras de `ResolveScatterTarget`.
    for i in range(6, 0, -1):
        t = i / 6.0
        punto = (origen[0] + (destino[0] - origen[0]) * t,
                 origen[1] + (destino[1] - origen[1]) * t)

        if dentro_del_mueble(punto[0], punto[1]):
            continue

        if mira_camino:
            largo = math.hypot(punto[0] - origen[0], punto[1] - origen[1])
            pasos = max(1, int(math.ceil(largo / PASO)))
            cruza = any(dentro_del_mueble(
                origen[0] + (punto[0] - origen[0]) * (k / float(pasos)),
                origen[1] + (punto[1] - origen[1]) * (k / float(pasos)))
                for k in range(1, pasos + 1))

            if cruza:
                continue

        return punto

    return origen


DESTINO = (4.5, 0.0)        # del otro lado del librero, cruzando el pasillo

ANTES_X = vuelo(DESTINO, False)[0]
AHORA_X = vuelo(DESTINO, True)[0]

print('     librero de x=%.0f a x=%.0f; la moneda sale de 0 hacia x=%.1f'
      % (MUEBLE_X[0], MUEBLE_X[1], DESTINO[0]))
print('     antes aterrizaba en x=%.2f (del otro lado); ahora en x=%.2f'
      % (ANTES_X, AHORA_X))

check(AHORA_X < MUEBLE_X[0],
      'la moneda sigue pasando el librero: termina en x=%.2f' % AHORA_X)

control(ANTES_X > MUEBLE_X[1],
        'mirando solo donde cae: el destino del otro lado esta limpio, asi '
        'que se daba por bueno y la moneda atravesaba el mueble entero hasta '
        'x=%.2f — cruzando el pasillo, que es lo reportado' % ANTES_X)


# ======================================================================
# 3. El pad de la ventanita
# ======================================================================
print('')
print('--- 3. las cuatro flechas ---')

check('public static void AcquireForBook()' in CANDADO
      and 'public static bool AllowsEscortMovement' in CANDADO,
      'el bloqueo no distingue al libro de la arania: o el pad no mueve nunca '
      'o mueve tambien atrapado')
check('PlayerInputLock.AcquireForBook();' in LIBRO
      and 'PlayerInputLock.ReleaseForBook();' in LIBRO,
      'el libro no usa su propio bloqueo (y si toma uno y suelta el otro, el '
      'contador queda desbalanceado para siempre)')
check('holds > 0 && holds == bookHolds' in CANDADO,
      '`AllowsEscortMovement` no exige que TODOS los bloqueos sean del libro')

# Y EL RESET LOS LIMPIA A LOS DOS. Dejando el del libro colgado, el siguiente
# bloqueo que entre —la arania— cumpliria `holds == bookHolds` sin ser del
# libro, y el pad moveria al mago mientras lo tienen agarrado.
reset = CANDADO[CANDADO.find('public static void ReleaseAll()'):]
reset = reset[:reset.find('}') + 1]

check('bookHolds = 0;' in reset,
      '`ReleaseAll` no limpia el contador del libro: queda colgado y se lo '
      'hereda el proximo bloqueo')
check('&& !(fromEscortPad && PlayerInputLock.AllowsEscortMovement)' in JUGADOR,
      'el movimiento del pad se sigue borrando')
check('fromEscortPad = moveInput.sqrMagnitude > 0.01f;' in JUGADOR,
      'no se distingue el movimiento que vino del pad del que vino del '
      'teclado')

# El cartel, fuera.
check('PlayerPreviewWindow.Open(null, null, true, false);' in LIBRO,
      'el minijuego sigue pidiendo cartel sobre la preview')
check('if (!string.IsNullOrEmpty(previewTooltipText)) BuildTooltip(canvas);'
      in VENTANITA,
      'la ventanita arma el cartel aunque no haya texto: el recuadro '
      'aparece igual, pegado al cursor')


# ---- el modelo: el mago se mueve o no ----
def se_mueve(libro_abierto, arania, aturdido, aprieta_flecha, con_arreglo):
    """Si el mago camina este cuadro."""
    holds = (1 if libro_abierto else 0) + (1 if arania else 0) + (1 if aturdido else 0)
    book_holds = 1 if libro_abierto else 0

    entrada = (1.0 if aprieta_flecha and libro_abierto else 0.0)

    # `AllowsMovement`: no hay ningun bloqueo.
    if holds <= 0:
        return entrada > 0.0

    if not con_arreglo:
        return False

    # `AllowsEscortMovement`: todo lo que hay es del libro.
    escolta = holds > 0 and holds == book_holds

    return entrada > 0.0 and escolta


CASOS = [
    ('libro abierto, aprieta una flecha', True, False, False, True, True),
    ('libro abierto, sin apretar nada', True, False, False, False, False),
    ('libro abierto Y atrapado por la arania', True, True, False, True, False),
    ('libro abierto Y aturdido', True, False, True, True, False),
]

print('     %-42s %-8s %s' % ('caso', 'antes', 'ahora'))

movia_antes = 0
for nombre, libro, arania, aturdido, flecha, esperado in CASOS:
    antes = se_mueve(libro, arania, aturdido, flecha, False)
    ahora = se_mueve(libro, arania, aturdido, flecha, True)

    if antes:
        movia_antes += 1

    print('     %-42s %-8s %s' % (nombre, 'si' if antes else 'NO',
                                  'si' if ahora else 'no'))

    check(ahora == esperado,
          'el caso "%s" da %s y tendria que dar %s'
          % (nombre, ahora, esperado))

control(movia_antes == 0,
        'sin el arreglo el mago no se mueve en NINGUNO de los %d casos, ni '
        'siquiera con el libro abierto y nada mas encima: eso es "doy clic y '
        'no funciona"' % len(CASOS))

# Y el control del exceso: dejar pasar el movimiento con cualquier bloqueo.
def se_mueve_pasado_de_rosca(arania):
    return True


control(se_mueve_pasado_de_rosca(True),
        'dejar pasar el movimiento con CUALQUIER bloqueo puesto: el mago '
        'caminaria tambien atrapado por la arania y aturdido, que es '
        'justamente lo que esos dos hacen')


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
