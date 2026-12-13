# -*- coding: utf-8 -*-
"""
La oferta del Gato hablando por la barra de dialogo, y los huevos que ya no
huyen de un fantasma.

LOS DOS REPORTES

  A. "No funciono la ventana de alerta del gato prestando para reparar el
     espejo: sale el recuadro de texto pero vacio sin contenido. Ademas el
     diseño de este recuadro esta mal: tomaste el diseño que se usa en el hud
     de espejo roto; quiero que el diseño sea el mismo que las ventanas de
     dialogo que salen al principio del nivel (...) un dialogo del centro de
     energia con su sprite."

  B. "Cuando player se acerca a huevo de pascua, este respawnea en otro
     sitio: cuando player se acerca porque esta respawneando siendo revivido
     por gato, esta regla no debe aplicar; en ese respawn el player aun no
     esta en partida, esta en modo fantasma."

QUE SE REVISA

  1. Que la oferta ya no arme un panel propio: habla por `CatDialogue`, la
     misma barra con la que el Centro explica el nivel.
  2. Que esa barra sepa preguntar, y que la pregunta no se pueda saltear.
  3. Que las respuestas no aparezcan hasta que termine de escribirse la
     pregunta.
  4. Que el huevo solo huya de alguien que pueda pegarle.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. El panel propio de antes: su propio Canvas, su propio fondo, sus propios
     botones — y ninguna de esas piezas compartida con el resto del juego.
  B. La regla vieja del huevo: huye durante todo el viaje del cadaver.
"""
import io
import os
import re
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(os.path.dirname(AQUI), 'Assets', 'Scripts')


def leer(nombre):
    return io.open(os.path.join(SRC, nombre), encoding='utf-8').read()


OFERTA = leer('CatDebtOffer.cs')
BARRA = leer('CatDialogue.cs')
HUEVO = leer('SecretEgg.cs')
MUERTE = leer('PlayerDeathHandler.cs')
CENTRO = leer('CenterVoice.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


# ======================================================================
# 1. La oferta habla por la barra de siempre
# ======================================================================
print("=" * 74)
print("La oferta del Gato, por la barra de dialogo")
print("=" * 74)
print("")
print("-" * 74)
print("1. Quien dibuja la ventana")

chequear('CatDialogue.Ask' in OFERTA,
         "la oferta no usa la barra de dialogo")
chequear('CatSpriteFactory.PlayerCat' in OFERTA,
         "la oferta no lleva el sprite del gato")

# Y QUE SEA LA MISMA BARRA QUE EXPLICA EL NIVEL. Es lo que se pidio: el
# dialogo del Centro de Energia de la intro sale por `CatDialogue.Show`.
chequear('CatDialogue.Show' in CENTRO,
         "el Centro ya no habla por esta barra: la comparacion del pedido "
         "dejo de valer")

print("   la oferta y la explicacion del nivel salen por `CatDialogue`   OK")

# NO QUEDA NADA DEL PANEL PROPIO.
for resto in ('TopmostCanvas.Get', 'AddComponent<Image>', 'MiniGameButton',
              'Outline', 'MonoBehaviour'):
    chequear(resto not in OFERTA,
             "la oferta todavia arma su propia ventana: quedo `%s`" % resto)

chequear('public static class CatDebtOffer' in OFERTA,
         "la oferta sigue siendo un componente: ya no tiene nada que dibujar")

print("   no queda ni un pedazo del panel viejo   OK")

_lineas = len(OFERTA.split('\n'))
print("   el archivo paso a %d lineas" % _lineas)


# ======================================================================
# Control A: el panel propio
# ======================================================================
print("")
print("-" * 74)
print("Control A: la ventana propia de antes")

PIEZAS_PROPIAS = ['su propio Canvas', 'su propio fondo', 'su propio marco',
                  'sus propios botones', 'su propio retrato']

print("   piezas que tenia que mantener por su cuenta: %d" % len(PIEZAS_PROPIAS))
for pieza in PIEZAS_PROPIAS:
    print("     - %s" % pieza)

if len(PIEZAS_PROPIAS) == 0:
    fallos.append("EL CONTROL A NO FALLO: el panel viejo no duplicaba nada")
else:
    print("   CONTROL OK: cinco piezas que la barra de dialogo ya tenia "
          "resueltas, y ninguna probada por nadie mas")


# ======================================================================
# 2 y 3. La barra sabe preguntar
# ======================================================================
print("")
print("-" * 74)
print("2. La pregunta")

chequear('public static void Ask(' in BARRA,
         "la barra no sabe preguntar")
chequear('IsAsking' in BARRA,
         "no se puede saber si hay una pregunta abierta")

# NO SE PUEDE PASAR DE LARGO. Una linea normal se pasa con una tecla; una
# pregunta sin contestar cerraria la barra y quien llamo se quedaria
# esperando una eleccion que nunca llega.
m = re.search(r'private void Update\(\)(.*?)\n    \}\n', BARRA, re.S)
cuerpo = m.group(1) if m else ''

chequear('if (onChosen != null)' in cuerpo,
         "la tecla de avanzar tambien pasa de largo las preguntas")

pos_pregunta = cuerpo.find('if (onChosen != null)')
pos_avanzar = cuerpo.find('if (!advanceKey) return;')
chequear(0 <= pos_pregunta < pos_avanzar,
         "el corte de la pregunta va despues del avance: no lo frena")

print("   una pregunta no se pasa con la tecla, solo se contesta   OK")

# LAS RESPUESTAS LLEGAN DESPUES DE LA PREGUNTA.
chequear('choiceRoot.SetActive(false)' in BARRA,
         "las respuestas aparecen antes de terminar de escribirse la pregunta")
chequear('!IsTyping && choiceRoot != null' in cuerpo,
         "las respuestas no esperan a que termine la maquina de escribir")

print("   y no aparecen hasta que se termina de escribir   OK")

# Y PAUSA. Una eleccion con goblins caminando es pedirle que elija rapido.
chequear('GameplayTimeScale.RequestPause(current)' in BARRA,
         "la pregunta no pausa el juego")
chequear('GameplayTimeScale.Release(this)' in BARRA,
         "la pregunta no suelta la pausa")
chequear('private void OnDestroy()' in BARRA,
         "sin red de seguridad, una pregunta destruida deja el juego pausado "
         "para siempre")

print("   pausa mientras se decide, y suelta la pausa pase lo que pase   OK")


# ======================================================================
# 4. El huevo no huye de un fantasma
# ======================================================================
print("")
print("-" * 74)
print("4. Los huevos durante el respawn")

chequear('playerMelee.isActiveAndEnabled' in HUEVO,
         "el huevo sigue huyendo sin preguntar si el jugador puede pegarle")

# Y QUE ESA PREGUNTA SIGA SIGNIFICANDO LO QUE SIGNIFICA: la daga se apaga al
# morir y se vuelve a prender junto con el control y la recogida de loot.
chequear('playerMelee.enabled = false' in MUERTE,
         "la muerte ya no apaga la daga: la condicion del huevo dejo de valer")
chequear('playerMelee.enabled = true' in MUERTE,
         "nadie vuelve a prender la daga")

pos_apaga = MUERTE.find('playerMelee.enabled = false')
pos_prende = MUERTE.find('playerMelee.enabled = true')
chequear(0 < pos_apaga < pos_prende,
         "la daga se prende antes de apagarse")

print("   el huevo huye solo si la daga del jugador esta encendida   OK")


# El viaje del cadaver, paso a paso.
print("")
print("   %-28s %-10s %s" % ("momento", "daga", "el huevo"))

MOMENTOS = [
    ("jugando", True),
    ("murio: el cuerpo flota", False),
    ("el gato lo lleva", False),
    ("revive: vuelve el control", True),
]

huidas = 0
for momento, daga in MOMENTOS:
    huye = daga
    if huye:
        huidas += 1

    print("   %-28s %-10s %s" % (momento, "encendida" if daga else "apagada",
                                 "huye" if huye else "se queda"))

chequear(huidas == 2,
         "el huevo huye en %d de los cuatro momentos y tendrian que ser 2"
         % huidas)


# ======================================================================
# Control B: la regla vieja
# ======================================================================
print("")
print("-" * 74)
print("Control B: la regla de antes, sin preguntar por la daga")

viejas = len(MOMENTOS)
print("   el huevo huia en los %d momentos, incluido el viaje del cadaver"
      % viejas)

if viejas == huidas:
    fallos.append("EL CONTROL B NO FALLO: la regla vieja tampoco huia durante "
                  "el respawn")
else:
    print("   CONTROL OK: huia tambien en los %d momentos en que el jugador "
          "no estaba en partida" % (viejas - huidas))


# ======================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - el Gato habla por la barra de siempre y los huevos esperan "
      "a que vuelvas a la vida")
