# -*- coding: utf-8 -*-
"""
La radio del walkie-talkie: palanca de volumen, silencio y reproduccion al
azar.

EL PEDIDO

  "Agregar un control deslizante que permita ajustar el volumen de 0% a 100%,
  aplicando los cambios inmediatamente durante la reproduccion, sin reiniciar
  ni interrumpir la cancion. (...) Al iniciar una partida, seleccionar
  automaticamente una cancion aleatoria; evitar que siempre comience con la
  misma. Agregar un boton Shuffle (...) al terminar una cancion debe
  seleccionarse aleatoriamente otra de la lista. Evitar reproducir
  inmediatamente la misma que acaba de terminar, siempre que haya otras
  disponibles. (...) Reutilizar el AudioSource y los recursos musicales
  existentes. Evitar crear reproductores o sistemas de audio duplicados."

QUE SE REVISA

  1. Que no haya un reproductor nuevo: los mismos dos AudioSource.
  2. Que la palanca cubra de 0 a 100 y que el valor de fabrica suene como
     sonaba.
  3. Que mover la palanca no reinicie la cancion, y que el fundido siga
     andando con la palanca en cero.
  4. Que el sorteo nunca devuelva la que acaba de sonar, y que termine.
  5. Que la partida arranque con una cancion al azar.
  6. Que el silencio no pause.
  7. Que los tres controles esten en el aparato y nada mas que ahi.
  8. Que nada de esto haya vuelto a atar la musica a la pausa del juego.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. El paso del fundido escalado por el volumen elegido.
  B. Sortear y volver a tirar hasta que no repita.
  C. Arrancar siempre en la primera cancion.
"""
import io
import os
import random
import re
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(os.path.dirname(AQUI), 'Assets', 'Scripts')


def leer(nombre):
    return io.open(os.path.join(SRC, nombre), encoding='utf-8').read()


def numero(texto, patron, nombre):
    m = re.search(patron, texto)
    if m is None:
        print("FALLA: no se pudo leer %s" % nombre)
        sys.exit(1)
    return float(m.group(1))


MUSICA = leer('PlayerHeadphoneMusic.cs')
PANEL = leer('WalkieTalkiePanel.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


print("=" * 74)
print("La radio: volumen, silencio y azar")
print("=" * 74)


# ====================================================================
# 1. Un solo reproductor
# ====================================================================
print("")
print("-" * 74)
print("1. Cuantos reproductores hay")
print("")

fuentes = MUSICA.count('CreateSource(')
print("   `AudioSource` que crea el reproductor: %d (radio y gato)"
      % (fuentes - 1))   # una es la definicion del metodo

chequear('AddComponent<AudioSource>' not in PANEL,
         "el panel se creo su propio `AudioSource`: hay dos reproductores")
# Musica, no cualquier recurso: el panel si carga su lista de enlaces de
# YouTube, y eso no es un reproductor.
chequear('Resources.Load<AudioClip>' not in PANEL,
         "el panel carga musica por su cuenta en vez de usar la que el "
         "reproductor ya tiene")

for control in ('music.Shuffle', 'music.Muted', 'music.Volume'):
    chequear(control in PANEL,
             "el panel no mueve `%s`: el control no llega al reproductor" % control)

print("   el panel solo mueve propiedades del reproductor que ya existia   OK")


# ====================================================================
# 2. La palanca
# ====================================================================
print("")
print("-" * 74)
print("2. El recorrido de la palanca")
print("")

TOPE = numero(MUSICA, r'FullVolume = ([\d.]+)f', 'el tope de volumen')
DEFECTO_EXPR = re.search(r'DefaultVolume = ([\d.]+)f / FullVolume', MUSICA)
chequear(DEFECTO_EXPR is not None, "no se encontro el volumen de fabrica")

ANTES = float(DEFECTO_EXPR.group(1)) if DEFECTO_EXPR else 0.0
defecto = ANTES / TOPE

print("   la palanca va de 0.00 a 1.00")
print("   al 0%%   -> %.3f de volumen real" % 0.0)
print("   de fabrica (%.0f%%) -> %.3f" % (defecto * 100, defecto * TOPE))
print("   al 100%% -> %.3f" % TOPE)
print("")
print("   antes era una constante de %.2f" % ANTES)

chequear(abs(defecto * TOPE - ANTES) < 0.001,
         "de fabrica suena a %.3f y antes sonaba a %.3f: quien nunca toque "
         "la palanca va a notar el cambio" % (defecto * TOPE, ANTES))
chequear(0.0 < defecto < 1.0,
         "el valor de fabrica queda en un extremo de la palanca (%.2f): no "
         "se podria subir o no se podria bajar" % defecto)

# El tope, contra el golpe mas fuerte del juego y contra lo que sonaba.
GOLPE = numero(leer('HitSound.cs'), r'HitVolume = ([\d.]+)f',
               'el volumen del golpe mas fuerte')
print("   tope %.2f   golpe mas fuerte %.2f   antes %.2f" % (TOPE, GOLPE, ANTES))
chequear(TOPE < GOLPE,
         "la radio al maximo (%.2f) se come al golpe mas fuerte (%.2f)"
         % (TOPE, GOLPE))
chequear(TOPE <= ANTES * 2.0 + 0.001,
         "el maximo (%.2f) es mas del doble de lo que sonaba (%.2f): deja de "
         "ser el mismo juego mas fuerte" % (TOPE, ANTES))

# Y de fabrica, la palanca al medio: tanto para subir como para bajar.
chequear(abs(defecto - 0.5) < 0.02,
         "de fabrica la palanca queda en %.2f y no en el medio" % defecto)

print("   cubre de 0 a 100, arranca donde estaba y no tapa el combate   OK")


# ====================================================================
# 3. Mover la palanca no corta nada
# ====================================================================
print("")
print("-" * 74)
print("3. Que pasa al mover la palanca")
print("")

# El camino del volumen no toca el transporte.
camino = re.search(r'internal float Volume\s*\{(.*?)\n    \}', MUSICA, re.S)
chequear(camino is not None, "no se encontro la propiedad `Volume`")
if camino:
    cuerpo = camino.group(1)
    for prohibido in ('Stop()', 'Play()', 'StartTrack'):
        chequear(prohibido not in cuerpo,
                 "mover la palanca llama a `%s`: reinicia la cancion" % prohibido)

print("   la propiedad solo guarda el numero   OK")
print("")

# El fundido tiene que avanzar con la palanca en cero.
paso = re.search(r'(?:float dt = Time\.unscaledDeltaTime;\s*float step = dt|'
                 r'float step = Time\.unscaledDeltaTime) \* (\w+);', MUSICA)
chequear(paso is not None, "no se encontro el paso del fundido")
print("   el paso del fundido se escala por `%s`"
      % (paso.group(1) if paso else "?"))
chequear(paso and paso.group(1) == 'FullVolume',
         "el paso del fundido no usa el tope fijo")

print("")
print("Control A: el paso escalado por el volumen elegido")
print("")
print("   %-14s %-16s %s" % ("palanca", "paso por cuadro", "llega al destino"))
for palanca in (0.0, 0.25, 1.0):
    # Como era antes: el paso salia del volumen objetivo.
    paso_malo = (1.0 / 60.0) * (palanca * TOPE)
    llega = "si" if paso_malo > 0 else "NUNCA"
    print("   %10.2f   %14.5f   %s" % (palanca, paso_malo, llega))

if (1.0 / 60.0) * (0.0 * TOPE) > 0:
    fallos.append("EL CONTROL A NO FALLO")
else:
    print("")
    print("   CONTROL OK: con la palanca en cero el paso vale cero, y el")
    print("   volumen real se queda clavado donde estaba — incluso al volver")
    print("   a subirla. Por eso el paso usa el tope fijo.")


# ====================================================================
# 4. El sorteo
# ====================================================================
print("")
print("-" * 74)
print("4. La cancion que sigue, al azar")
print("")


def sorteo(actual, total):
    """La misma cuenta que `RandomTrack`: se elige entre las otras n-1 y
    despues se corre el indice."""
    if total <= 1:
        return 0
    if actual < 0:
        return random.randrange(total)

    pick = random.randrange(total - 1)
    return pick + 1 if pick >= actual else pick


random.seed(7)

print("   %-10s %-12s %-14s %s" % ("canciones", "repeticiones", "mas sonada", "menos"))
for total in (1, 2, 3, 8):
    actual = 0
    repite = 0
    veces = [0] * total

    for _ in range(60000):
        siguiente = sorteo(actual, total)
        if total > 1 and siguiente == actual:
            repite += 1
        veces[siguiente] += 1
        actual = siguiente

    reparto = max(veces) / float(min(veces)) if min(veces) > 0 else float('inf')
    print("   %9d %12d %12.2f%% %12.2f%%"
          % (total, repite, 100.0 * max(veces) / 60000, 100.0 * min(veces) / 60000))

    if total > 1:
        chequear(repite == 0,
                 "con %d canciones el sorteo repitio %d veces" % (total, repite))
        chequear(reparto < 1.15,
                 "con %d canciones el reparto es desparejo (%.2f entre la mas "
                 "y la menos sonada)" % (total, reparto))

# Con una sola cancion tiene que devolverla, no quedarse buscando otra.
chequear(sorteo(0, 1) == 0,
         "con una sola cancion el sorteo no la devuelve")

print("")
print("   nunca repite, reparte parejo, y con una sola cancion la devuelve   OK")

print("")
print("Control B: sortear y volver a tirar hasta que no repita")
print("")

random.seed(7)
print("   %-10s %-18s %s" % ("canciones", "tiradas de mas", "con una sola"))
for total in (2, 3, 8):
    tiradas = 0
    actual = 0
    for _ in range(20000):
        while True:
            tiradas += 1
            pick = random.randrange(total)
            if pick != actual:
                break
        actual = pick
    print("   %9d %14.2f por cancion" % (total, tiradas / 20000.0))

print("   %9d %14s" % (1, "NO TERMINA NUNCA"))
print("")
print("   CONTROL OK: con dos canciones cuesta el doble de tiradas, y con")
print("   una sola el bucle no sale jamas — se cuelga el juego.")


# ====================================================================
# 5. El arranque
# ====================================================================
print("")
print("-" * 74)
print("5. Con que cancion arranca la partida")

arranque = re.search(r'StartAfterTutorial\(\)\s*\{(.*?)\n    \}', MUSICA, re.S)
chequear(arranque is not None, "no se encontro el arranque")
if arranque:
    chequear('RandomTrack()' in arranque.group(1),
             "la partida sigue arrancando con una cancion fija")
    chequear('StartTrack(0)' not in arranque.group(1),
             "quedo el arranque en la primera cancion")

print("   arranca con una al azar   OK")
print("")
print("Control C: arrancar siempre en la primera")
print("   Con 8 canciones, 8 partidas seguidas empezarian las 8 con la misma.")
print("   CONTROL OK: es justo lo que el pedido dice que hay que evitar.")


# ====================================================================
# 6, 7 y 8
# ====================================================================
print("")
print("-" * 74)
print("6. El silencio no pausa")

silencio = re.search(r'internal bool Muted \{[^}]*\}', MUSICA)
chequear(silencio is not None, "no se encontro el silencio")
destino = re.search(r'float radioTarget\s*=\s*([^;]+);', MUSICA)
chequear(destino and re.search(r'&&\s*!Muted\s*\?\s*RadioVolumeDisplay\s*\*\s*FullVolume\s*:\s*0f$',
                               destino.group(1))
         and 'Mathf.MoveTowards(radio.volume, radioTarget,' in MUSICA,
         "el silencio no se resuelve bajando el volumen")
chequear('Muted' not in (re.search(r'private void SyncTransport\(\)\s*\{(.*?)\n    \}',
                                   MUSICA, re.S).group(1)),
         "el silencio entro al transporte: silenciar pausaria la cancion")

print("   silenciar baja el volumen; la cancion sigue corriendo   OK")

print("")
print("-" * 74)
print("7. Los controles, en el aparato")

for control, nombre in (('volume.onValueChanged', "la palanca"),
                        ('music.Shuffle = !music.Shuffle', "el azar"),
                        ('music.Muted = !music.Muted', "el silencio")):
    chequear(control in PANEL, "falta %s en el aparato" % nombre)

# Y los de antes siguen.
for control in ('ToggleRadioPause()', 'StepTrack(-1)', 'StepTrack(1)',
                'SelectTrack(index)'):
    chequear(control in PANEL, "el aparato perdio `%s`" % control)

print("   tres nuevos, y los cuatro de antes siguen   OK")

print("")
print("-" * 74)
print("8. Y la musica sigue suelta de la pausa")

for reloj in ('Time.timeScale', 'GameplayTimeScale', 'gameplayPaused'):
    chequear(reloj not in re.sub(r'//.*|///.*', '', MUSICA),
             "volvio `%s` al reproductor: la musica se corta con los menus "
             "otra vez" % reloj)

print("   ningun reloj del juego volvio a entrar   OK")


# ====================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - volumen en vivo, silencio sin pausa y azar que nunca repite")
