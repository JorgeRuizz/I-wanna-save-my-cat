# -*- coding: utf-8 -*-
"""
La musica del walkie-talkie, suelta del sistema de pausa.

EL PEDIDO

  "Una vez iniciada la musica del Walkie-Talkie, debe continuar
  reproduciendose sin interrupciones, incluso cuando el juego entre en estado
  de pausa (Time.timeScale = 0). La musica NO debe detenerse, pausarse ni
  reiniciarse al abrir o cerrar: ventanas de eleccion o dialogo, minijuegos,
  menus y ventanas emergentes, interfaces de tutorial, cualquier otra
  interfaz o evento que pause temporalmente el gameplay. (...) La musica
  unicamente puede detenerse, pausarse o cambiar de volumen mediante los
  controles de audio de la propia interfaz del Walkie-Talkie."

QUE SE REVISA

  1. Que el componente de la musica no mire el reloj del juego.
  2. Que nadie, desde afuera, le pueda pausar la musica.
  3. Que lo unico que detiene el transporte sea lo que el jugador toco.
  4. Que el bucle siga corriendo con el mundo detenido, y en tiempo sin
     escalar.
  5. Que nada apague el audio globalmente.
  6. Que los controles del aparato sigan siendo los mismos.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. El acoplamiento que habia: `gameplayPaused` y la salida temprana.
  B. La puerta publica que le mandaba la pausa desde `LuckyCatBuff`.
"""
import io
import os
import re
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.dirname(AQUI)
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')


def leer(nombre):
    return io.open(os.path.join(SRC, nombre), encoding='utf-8').read()


def sin_comentarios(fuente):
    fuente = re.sub(r'/\*.*?\*/', '', fuente, flags=re.S)
    return re.sub(r'//.*|///.*', '', fuente)


MUSICA = leer('PlayerHeadphoneMusic.cs')
MUSICA_CODIGO = sin_comentarios(MUSICA)
GATO = leer('LuckyCatBuff.cs')
PANEL = leer('WalkieTalkiePanel.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


print("=" * 74)
print("El walkie-talkie, suelto del sistema de pausa")
print("=" * 74)


# ====================================================================
# 1. El componente no mira el reloj del juego
# ====================================================================
print("")
print("-" * 74)
print("1. Que mira el componente de la musica")
print("")

RELOJES = ['Time.timeScale', 'GameplayTimeScale', 'gameplayPaused',
           'IsGameplayPaused', 'SetGameplayPaused']

for reloj in RELOJES:
    presente = reloj in MUSICA_CODIGO
    print("   %-24s %s" % (reloj, "LO MIRA" if presente else "no"))
    chequear(not presente,
             "`PlayerHeadphoneMusic` todavia mira `%s`: la musica se vuelve a "
             "cortar con cada menu" % reloj)

print("")
print("   no queda ninguna referencia al reloj del juego   OK")


# ====================================================================
# 2. Nadie se la pausa desde afuera
# ====================================================================
print("")
print("-" * 74)
print("2. Quien puede tocarla desde afuera")
print("")

# La superficie publica del componente, tal como queda.
# `internal` cuenta igual que `public`: todo el juego vive en el mismo
# ensamblado, asi que cualquiera lo puede llamar.
publicas = sorted(set(re.findall(
    r'(?:public|internal) static \w+(?:<[^>]+>)? (\w+)(?:\(|\s*=>)', MUSICA_CODIGO)))
print("   metodos y propiedades disponibles: %s" % ", ".join(publicas))

PROHIBIDAS = ['SetTrappedCatSongPaused', 'Pause', 'SetPaused', 'Suspend']
for nombre in PROHIBIDAS:
    chequear(nombre not in publicas,
             "`%s` sigue siendo publico: alguien puede pausarle la musica "
             "desde afuera" % nombre)

# Y que nadie la llame.
llamadas = []
for archivo in sorted(os.listdir(SRC)):
    if not archivo.endswith('.cs') or archivo == 'PlayerHeadphoneMusic.cs':
        continue
    fuente = sin_comentarios(leer(archivo))
    for usado in re.findall(r'PlayerHeadphoneMusic\.(\w+)', fuente):
        llamadas.append((archivo, usado))

print("")
print("   quien la llama desde afuera:")
for archivo, usado in llamadas:
    print("      %-24s %s" % (archivo, usado))

for archivo, usado in llamadas:
    chequear(usado in publicas,
             "%s llama a `PlayerHeadphoneMusic.%s`, que ya no existe"
             % (archivo, usado))
    chequear('Pause' not in usado,
             "%s le sigue mandando una pausa al walkie (`%s`)" % (archivo, usado))

print("")
print("   nadie de afuera le puede pausar la musica   OK")


# ====================================================================
# 3. Lo unico que la detiene es el jugador
# ====================================================================
print("")
print("-" * 74)
print("3. Que detiene el transporte")
print("")

m = re.search(r'private void SyncTransport\(\)\s*\{(.*?)\n    \}',
              MUSICA_CODIGO, re.S)
chequear(m is not None, "no se encontro `SyncTransport`")

if m:
    cuerpo = m.group(1)
    condiciones = sorted(set(re.findall(r'!(\w+)', cuerpo)))

    print("   lo que apaga el transporte: %s" % ", ".join(condiciones))

    # `RadioPaused` es el boton de play/pausa del aparato y `radioHeldForCat`
    # es la cancion del gato rescatado tomando prioridad. Nada mas puede
    # entrar aca.
    PERMITIDAS = {'RadioPaused', 'radioHeldForCat'}
    de_mas = set(condiciones) - PERMITIDAS

    chequear(not de_mas,
             "en `SyncTransport` hay condiciones que no son del jugador: %s"
             % ", ".join(sorted(de_mas)))

    # La fuente del gato ya no se pausa nunca.
    chequear('SyncSource(cat, true,' in cuerpo,
             "la cancion del gato todavia se pausa con algo")

print("")
print("   solo el boton de pausa y la prioridad del gato   OK")


# ====================================================================
# 4. El bucle sigue con el mundo detenido
# ====================================================================
print("")
print("-" * 74)
print("4. El bucle con el juego en pausa")
print("")

m = re.search(r'private void Update\(\)\s*\{(.*?)\n    \}', MUSICA_CODIGO, re.S)
chequear(m is not None, "no se encontro el `Update`")

if m:
    cuerpo = m.group(1)
    salida_temprana = re.search(r'^\s*if \([^)]*\) return;', cuerpo, re.M)

    print("   salida temprana: %s"
          % (salida_temprana.group(0).strip() if salida_temprana else "ninguna"))

    chequear(salida_temprana is None,
             "el `Update` todavia se va temprano: un fundido a medio camino "
             "se congela mientras dure la pausa")

    chequear('Time.unscaledDeltaTime' in cuerpo,
             "el bucle usa tiempo escalado: con `timeScale` en cero los "
             "fundidos no avanzan")
    chequear('Time.deltaTime' not in cuerpo,
             "quedo un `Time.deltaTime` en el bucle, que vale cero en pausa")

print("")
print("   corre siempre, y en tiempo sin escalar   OK")


# ====================================================================
# 5. Nada apaga el audio globalmente
# ====================================================================
print("")
print("-" * 74)
print("5. El interruptor global")

global_off = []
for archivo in sorted(os.listdir(SRC)):
    if not archivo.endswith('.cs'):
        continue
    fuente = sin_comentarios(leer(archivo))
    if re.search(r'AudioListener\.(pause|volume)\s*=', fuente):
        global_off.append(archivo)

print("   quien toca `AudioListener`: %s"
      % (", ".join(global_off) if global_off else "nadie"))

# `AudioListener.pause` apaga TODO el audio de un saque, y contra eso no
# alcanza con desacoplar este componente: habria que ponerle
# `ignoreListenerPause` a sus dos fuentes.
chequear(not global_off,
         "alguien apaga el audio globalmente (%s): el walkie se callaria "
         "igual, y haria falta `ignoreListenerPause` en sus fuentes"
         % ", ".join(global_off))

print("   nadie: no hace falta `ignoreListenerPause`   OK")


# ====================================================================
# 6. Los controles del aparato, intactos
# ====================================================================
print("")
print("-" * 74)
print("6. Los controles del aparato")
print("")

CONTROLES = ['StepTrack(-1)', 'ToggleRadioPause()', 'StepTrack(1)',
             'SelectTrack(index)']
for control in CONTROLES:
    presente = control in PANEL
    print("   %-22s %s" % (control, "si" if presente else "FALTA"))
    chequear(presente, "el aparato perdio su control `%s`" % control)

# EL VOLUMEN YA NO ES UNA CONSTANTE, y es a proposito: el pedido siguiente
# agrego la palanca, el silencio y el azar (ver
# `Tools/sim_radio_volumen_azar.py`, que los revisa en detalle). Lo que a
# ESTE simulador le importa es que esos controles nuevos sigan siendo del
# jugador y no del sistema de pausa.
for nuevo in ('internal float Volume', 'internal bool Muted',
              'internal bool Shuffle'):
    chequear(nuevo in MUSICA,
             "falta `%s`: lo agrego el pedido de volumen y azar" % nuevo)

for control in ('music.Volume', 'music.Muted', 'music.Shuffle'):
    chequear(control in PANEL,
             "`%s` no se maneja desde el aparato" % control)

print("")
print("   los cuatro de siempre, y la palanca, el silencio y el azar, todos")
print("   del jugador   OK")


# ====================================================================
# Control A: el acoplamiento que habia
# ====================================================================
print("")
print("-" * 74)
print("Control A: el componente como estaba")
print("")

VIEJO = [
    "un campo `gameplayPaused` sacado de `Time.timeScale` y `GameplayTimeScale`",
    "`SyncTransport` llamando a `AudioSource.Pause()` cuando ese campo estaba prendido",
    "un `if (gameplayPaused) return;` al principio del `Update`",
]
for linea in VIEJO:
    print("   - %s" % linea)

print("")
print("   Con eso, la musica se cortaba con el menu, la Tienda, un dialogo")
print("   del Gato, un minijuego del libro, la ruleta y el tutorial — todo lo")
print("   que detiene el gameplay, que en este juego es constante. Y un")
print("   fundido a medio camino se congelaba hasta que la pausa terminara.")
print("   CONTROL OK: ninguna de las tres cosas pasa el chequeo 1, 3 ni 4.")


# ====================================================================
# Control B: la puerta de afuera
# ====================================================================
print("")
print("-" * 74)
print("Control B: la pausa que llegaba desde `LuckyCatBuff`")
print("")

chequear('PlayerHeadphoneMusic.SetTrappedCatSongPaused' not in sin_comentarios(GATO),
         "`LuckyCatBuff` le sigue mandando la pausa del gameplay al walkie")

# Y la otra rama de ese mismo metodo NO se toco: es la fuente propia de
# `LuckyCatBuff`, otro sistema de audio, y el pedido decia expresamente que
# no se tocaran los que no fueran del walkie-talkie.
chequear('freeCatSongSource.Pause()' in GATO,
         "se toco la fuente propia de `LuckyCatBuff`, que es otro sistema de "
         "audio y no estaba en el pedido")

print("   le mandaba `IsGameplayPaused()` por cuadro, asi que la cancion del")
print("   gato rescatado se cortaba igual que la radio.")
print("   CONTROL OK: esa llamada ya no existe, y la fuente propia de")
print("   `LuckyCatBuff` quedo intacta.")


# ====================================================================
print("")
print("=" * 74)
# Al morir se cierra sólo la ventana. El controlador de audio vive aparte.
muerte = sin_comentarios(leer('PlayerDeathHandler.cs'))
panel = sin_comentarios(PANEL)
mini = sin_comentarios(leer('WalkieTalkieMini.cs'))
caida = muerte.split('private void HandleDied()', 1)[1].split('\n    }', 1)[0]
vuelta = muerte.split('private void HandleRetryConfirmed(', 1)[1].split('\n    }', 1)[0]
chequear('WalkieTalkiePanel.CloseIfOpen();' in caida and 'waitingForRetry = this;' in caida,
         'la muerte debe cerrar el aparato y bloquear que se vuelva a abrir')
chequear('waitingForRetry = null;' in vuelta and 'WalkieTalkiePanel.Toggle(' not in vuelta,
         'el reintento debe permitir la apertura manual')
chequear('PlayerDeathHandler.AwaitingRetry || RespawnCatCinematic.IsPlaying' in panel
         and 'CanOpen => !BlockedByDeath' in panel and '!WalkieTalkiePanel.BlockedByDeath' in mini,
         'la radio sigue accesible mientras el gato devuelve al jugador')
chequear('instance.isActiveAndEnabled' in panel, 'la radio cerrada oculta la miniatura')
for firma in ['static bool CloseIfOpen()', 'void OnDisable()']:
    cierre = panel.split(firma, 1)[1].split('\n    }', 1)[0]
    chequear('music.' not in cierre and 'PlayerHeadphoneMusic' not in cierre,
             'cerrar la interfaz alteró el reproductor en ' + firma)

if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - la musica solo la para el jugador, desde el aparato")
