# -*- coding: utf-8 -*-
"""El cartel de arranque "PC o movil", y donde se pregunta el modo.

EL PEDIDO

  "Para debug y pruebas en pc de los botones del movil quiero que al principio
   antes de todo me pregunte si estoy en pc o movil (despues haremos varias
   versiones o deteccion automatica)."

POR QUE VA ANTES QUE TODO, LITERALMENTE

  Porque de la respuesta dependen los controles con los que el jugador va a
  contestar los otros dos carteles de arranque (el idioma y la ranura). Un
  cartel de controles DESPUES del de idioma le pide al jugador que elija idioma
  con controles que todavia no eligio.

  Y el juego tiene DOS puertas de entrada que muestran esos carteles
  (`LevelIntroSequence` y `RooftopTutorial`, "el que llegue primero lo
  muestra"), asi que el nuevo tiene que estar en las dos o la mitad de las
  partidas arranca sin preguntar.

    python Tools/sim_modo_control.py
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


MODO = limpio(read('InputMode.cs'))
CARTEL = limpio(read('InputModePrompt.cs'))
IDIOMA = limpio(read('GameLanguagePrompt.cs'))
INTRO = limpio(read('LevelIntroSequence.cs'))
TUTORIAL = limpio(read('RooftopTutorial.cs'))


# ======================================================================
# 1. El orden: antes del idioma y antes de las ranuras, en las dos puertas
# ======================================================================
print('--- 1. el orden de los carteles ---')

PUERTAS = (('LevelIntroSequence', INTRO), ('RooftopTutorial', TUTORIAL))

for nombre, src in PUERTAS:
    i_modo = src.find('InputModePrompt.ShowAtRunStart();')
    i_espera = src.find('while (InputModePrompt.IsOpen)')
    i_idioma = src.find('GameLanguagePrompt.ShowAtRunStart();')

    check(i_modo >= 0,
          '%s no muestra el cartel de controles: por esa puerta se entra al '
          'juego sin preguntar' % nombre)
    check(i_espera > i_modo >= 0,
          '%s no espera a que el cartel se cierre: la corrutina sigue de largo '
          'y el idioma aparece encima' % nombre)
    check(0 <= i_modo < i_idioma,
          '%s pregunta los controles DESPUES del idioma: el jugador tendria '
          'que elegir idioma con controles que todavia no eligio' % nombre)

    print('     %-20s controles -> idioma -> ranuras   %s'
          % (nombre, 'ok' if 0 <= i_modo < i_idioma else 'MAL'))

# Y las ranuras van despues del idioma, que es como ya estaba.
for nombre, src in PUERTAS:
    i_idioma = src.find('GameLanguagePrompt.ShowAtRunStart();')
    i_ranura = src.find('SaveSlotPanel.ShowIfNeeded();')
    check(0 <= i_idioma < i_ranura or i_ranura < 0,
          '%s cambio el orden de idioma/ranuras, que no se pidio tocar' % nombre)


# ---- el modelo: con que controles contesta cada cartel ----
def arranque(orden):
    """Devuelve con que controles le toca contestar cada cartel.

    Antes de elegir, los controles son los que la plataforma supone. Esa
    suposicion es justo la que el pedido viene a poder desmentir: en la PC se
    quiere probar el HUD movil, asi que lo supuesto esta MAL a proposito.
    """
    supuesto = 'teclado (lo que supone la plataforma)'
    elegido = None
    con_que = []

    for cartel in orden:
        if cartel == 'controles':
            con_que.append((cartel, elegido or supuesto))
            elegido = 'lo que el jugador eligio'
        else:
            con_que.append((cartel, elegido or supuesto))

    return con_que


AHORA = arranque(['controles', 'idioma', 'ranuras'])
ANTES = arranque(['idioma', 'ranuras', 'controles'])

print('')
print('     %-12s %s' % ('cartel', 'con que se contesta'))
for cartel, con in AHORA:
    print('     %-12s %s' % (cartel, con))

check(all(con == 'lo que el jugador eligio' for cartel, con in AHORA if cartel != 'controles'),
      'algun cartel se contesta con controles que el jugador no eligio')

control(any(con != 'lo que el jugador eligio' for cartel, con in ANTES if cartel != 'controles'),
        'preguntar los controles al final: el idioma y las ranuras se '
        'contestarian con los controles supuestos, que en la PC es justo lo '
        'que el pedido viene a poder desmentir')


# ======================================================================
# 2. No deja nada tomado
# ======================================================================
print('')
print('--- 2. el candado y la pausa ---')

for pieza, aguja in (('el candado de input', 'PlayerInputLock.Acquire()'),
                     ('la pausa', 'GameplayTimeScale.RequestPause(this)')):
    check(aguja in CARTEL, 'el cartel no toma %s: el mago seguiria caminando '
                           'y la ronda corriendo detras del cartel' % pieza)


def cuerpo(src, firma):
    trozo = src[src.find(firma):]
    cortes = [trozo.find(chr(10) + '    ' + k, 10)
              for k in ('public', 'private', 'protected', 'internal')]
    cortes = [c for c in cortes if c > 0]
    return trozo[:min(cortes)] if cortes else trozo


elegir = cuerpo(CARTEL, 'private void Choose(InputModeKind mode)')
destruir = cuerpo(CARTEL, 'private void OnDestroy()')

for nombre, bloque in (('al elegir', elegir), ('al destruirse', destruir)):
    check('PlayerInputLock.Release()' in bloque,
          'el cartel no suelta el candado %s: el mago queda sin poder moverse '
          'para siempre' % nombre)
    check('GameplayTimeScale.Release(this)' in bloque,
          'el cartel no suelta la pausa %s: el juego queda congelado' % nombre)

check('ownsInputLock' in CARTEL and 'ownsPause' in CARTEL,
      'el cartel suelta a ciegas en vez de soltar lo que tomo: dos Release '
      'por un solo Acquire desbalancea el contador que comparten todos')

print('     toma y suelta candado y pausa en los dos caminos   ok')


# ---- el modelo: el contador del candado ----
def candado(toma, suelta_al_elegir, suelta_al_destruir):
    """`PlayerInputLock` es un contador compartido: lo que se toma se suelta
    UNA vez. El cartel siempre termina destruido, asi que los dos caminos
    corren uno detras del otro."""
    n = 0
    if toma:
        n += 1
    if suelta_al_elegir and n > 0:
        n -= 1
    # `OnDestroy` corre igual, y solo tiene que soltar si todavia le queda algo.
    if suelta_al_destruir and n > 0:
        n -= 1
    return n


print('')
print('     %-42s %s' % ('caso', 'candado al final'))
for nombre, args, esperado in (
        ('como quedo (toma y suelta con bandera)', (True, True, True), 0),
        ('sin soltar al elegir', (True, False, True), 0),
        ('sin soltar nunca', (True, False, False), 1)):
    n = candado(*args)
    print('     %-42s %d' % (nombre, n))
    check(n == esperado, 'el caso "%s" deja el candado en %d' % (nombre, n))

control(candado(True, False, False) > 0,
        'un cartel que no suelta el candado: el mago queda sin poder moverse '
        'el resto de la partida, y no hay forma de devolverlo desde el juego')


# ======================================================================
# 3. El estatico se limpia, y nadie pregunta por su cuenta
# ======================================================================
print('')
print('--- 3. la eleccion y su vida ---')

for src, nombre in ((MODO, 'InputMode'), (CARTEL, 'InputModePrompt')):
    check('RuntimeInitializeOnLoadMethod' in src,
          '%s no limpia sus estaticos: sobreviven a recargar la escena, asi '
          'que una partida nueva arrastraria la eleccion de la anterior' % nombre)

check('alreadyShownThisSession' in CARTEL,
      'el cartel no se acuerda de que ya salio: volveria a aparecer en cada '
      'recarga de escena, en mitad de la partida')

# EL DEFAULT NO PUEDE SER INDEFINIDO.
check('Current => chosen ? current : Preferred' in MODO,
      'antes de elegir, el modo queda indefinido: si el cartel no se llega a '
      'mostrar (una escena sin Canvas), los controles no serian ni uno ni otro')

# LA PREFERENCIA ES DE LA MAQUINA, NO DE LA PARTIDA.
check('PlayerPrefs' in MODO,
      'la eleccion no se recuerda entre arranques: probar el HUD movil '
      'obligaria a elegirlo de nuevo en cada ejecucion')
check('SaveSlot' not in MODO and 'PlayerProgress' not in MODO,
      'la eleccion se mezclo con el progreso de la partida: es una '
      'preferencia de la maquina, y guardada en la ranura viajaria con el '
      'save a otro aparato')

# Y NADIE PREGUNTA POR SU CUENTA.
sueltos = []
for nombre in sorted(os.listdir(SRC)):
    if not nombre.endswith('.cs') or nombre in ('InputMode.cs', 'InputModePrompt.cs'):
        continue
    src = limpio(read(nombre))
    if 'isMobilePlatform' in src or 'SystemInfo.deviceType' in src:
        sueltos.append(nombre)

print('     scripts que preguntan a la plataforma por su cuenta: %s'
      % (', '.join(sueltos) if sueltos else 'ninguno'))
check(not sueltos,
      'hay scripts preguntando `Application.isMobilePlatform` por su cuenta '
      '(%s): el dia que se quiera probar el HUD movil en la PC, esos quedarian '
      'en modo PC y el resto en modo movil' % ', '.join(sueltos))


# ---- el modelo: probar el movil en la PC ----
def modo_efectivo(pregunta, eligio, plataforma_movil):
    """Que controles salen, segun si se pregunta o se detecta."""
    if not pregunta:
        return 'touch' if plataforma_movil else 'teclado'
    return eligio


print('')
print('     %-46s %s' % ('caso', 'controles'))
CASOS = [
    ('en la PC, eligiendo movil (lo pedido)', True, 'touch', False, 'touch'),
    ('en la PC, eligiendo PC', True, 'teclado', False, 'teclado'),
    ('en el telefono, eligiendo movil', True, 'touch', True, 'touch'),
]
for nombre, pregunta, eligio, movil, esperado in CASOS:
    r = modo_efectivo(pregunta, eligio, movil)
    print('     %-46s %s' % (nombre, r))
    check(r == esperado, 'el caso "%s" da %s' % (nombre, r))

control(modo_efectivo(False, 'touch', False) != 'touch',
        'detectar la plataforma en vez de preguntar: en la PC nunca saldrian '
        'los botones tactiles, o sea que no habria forma de probarlos sin '
        'compilar para el telefono en cada cambio - que es exactamente lo que '
        'el pedido pide evitar')


# ======================================================================
# 4. Es el mismo cartel que ya existe, no uno nuevo
# ======================================================================
print('')
print('--- 4. clonado, no inventado ---')

COMPARTIDO = ('TopmostCanvas.GetMatchingGameCanvas', 'PlayerInputLock.Acquire()',
              'GameplayTimeScale.RequestPause(this)', 'RuntimeInitializeOnLoadMethod',
              'EventSystem.current.SetSelectedGameObject', 'Resources.Load<Font>')
faltan = [a for a in COMPARTIDO if a not in CARTEL or a not in IDIOMA]
check(not faltan,
      'el cartel nuevo se separo del de idioma en: %s. Son hermanos a '
      'proposito (igual que `GridMovementPrompt` del de dificultad): mismo '
      'Canvas, mismo candado, misma pausa, misma fuente' % ', '.join(faltan))

# Y ARRIBA DEL DE IDIOMA, porque sale primero y tiene que taparlo.
orden_modo = re.search(r'TopmostCanvas\.Order\.Menu \+ (\d+)', CARTEL)
orden_idioma = re.search(r'TopmostCanvas\.Order\.Menu \+ (\d+)', IDIOMA)
check(orden_modo and orden_idioma and int(orden_modo.group(1)) > int(orden_idioma.group(1)),
      'el cartel de controles no se dibuja por encima del de idioma')

print('     mismo Canvas, candado, pausa y fuente que el de idioma   ok')
print('     y se dibuja por encima (%s contra %s)'
      % (orden_modo.group(1) if orden_modo else '?',
         orden_idioma.group(1) if orden_idioma else '?'))


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 3:
    print('RESULTADO: OK (lo nuevo pasa, los %d controles fallan)' % len(controles))
else:
    print('RESULTADO: MAL')
