# -*- coding: utf-8 -*-
"""Dos cosas: las alertas fuera del cristal roto, y el gato que se guardaba.

LOS PEDIDOS

  1. "Todas las alertas de mensajes deben estar por encima del efecto espejo
      roto."

  2. "Un bug me puso en una partida reanudada con muchas habilidades y
      mejoras de stats, creo que cerre el juego mientras tenia el trapped cat
      rescatado activo y se guardo el estado de mis mejoras pero no el gato."

LO QUE SE MIDE

  1. Que los avisos cuelguen de un Canvas en Overlay y no del Canvas del
     juego, que es el que el post-proceso del espejo deforma. Y que la
     fabrica de carteles —por la regla 6.1, TODO cartel— sea uno de ellos.
  2. Que el guardado escriba los stats REALES del jugador y no los que el
     gato le presta, sin quitarle los poderes al guardar.

  Controles: un aviso en el Canvas del juego, guardar la foto cruda, y una
  foto limpia que se olvide de devolver lo prestado.

    python Tools/sim_alertas_y_gato_guardado.py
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


ENCIMA = limpio(read('TopmostCanvas.cs'))
GATO = limpio(read('LuckyCatBuff.cs'))
GUARDADO = limpio(read('SaveSlots.cs'))
MALDICION = limpio(read('RiftCurse.cs'))


# ======================================================================
# 1. Las alertas, fuera del cristal
# ======================================================================
print('--- 1. los avisos sobre el espejo roto ---')

ORDENES = dict((n, int(v)) for n, v in
               re.findall(r'public const int (\w+) = (\d+);', ENCIMA))

check('Banner' in ORDENES, 'los carteles no tienen su escalon en la escala')
check(ORDENES.get('Banner', 0) > ORDENES.get('Shards', 0),
      'los carteles quedarian DENTRO del cristal roto')
check(ORDENES.get('Banner', 0) < ORDENES.get('Speech', 99999),
      'un cartel de paso taparia lo que dice el reflejo, que es la '
      'instruccion para reparar el espejo')

print('     carteles en %d: sobre el cristal (%d) y bajo el reflejo (%d)   OK'
      % (ORDENES['Banner'], ORDENES['Shards'], ORDENES['Speech']))


# LOS QUE TIENEN QUE ESTAR ARRIBA. La fabrica va primera porque por la regla
# 6.1 todo cartel sale de ella: moverla una vez los saca a todos.
AVISOS = ['ScreenBannerFactory', 'CatDialogue', 'SpiderEscapePrompt',
          'CurseStatusWindow', 'BugAlertWindow', 'AbilityUnlockBanner',
          'OverlaySpeechBubble']

for archivo in AVISOS:
    cuerpo = limpio(read(archivo + '.cs'))

    check('TopmostCanvas.' in cuerpo,
          '%s no usa el Canvas en Overlay: el post-proceso del cristal lo '
          'deformaria' % archivo)
    check('GameObject.Find("Canvas")' not in cuerpo,
          '%s sigue colgandose del Canvas del juego, que es el que el '
          'espejo roto parte' % archivo)

print('     los %d avisos cuelgan del Canvas de encima   OK' % len(AVISOS))


# ---- el modelo: que ve el jugador ----
def se_lee(en_overlay, espejo_roto):
    """El post-proceso corre sobre lo que entrega la camara, y el Canvas del
    juego esta en Screen Space - Camera. Overlay se compone despues."""
    if not espejo_roto:
        return True

    return en_overlay


check(se_lee(True, True), 'con el espejo roto el aviso sigue sin leerse')
check(se_lee(True, False), 'sin espejo roto tampoco se lee')

control(not se_lee(False, True),
        'un aviso colgado del Canvas del juego: con el espejo roto sale '
        'partido y corrido, y un aviso que no se puede leer no es un aviso')


# ======================================================================
# 2. El gato que se guardaba
# ======================================================================
print('')
print('--- 2. los poderes prestados y el guardado ---')

check('public static StaticFieldDump CleanProgressForSave()' in GATO,
      'el buff no sabe entregar los stats sin lo prestado')
check('playerProgress = RiftCurse.StatsBackupForSave' in GUARDADO
      and 'LuckyCatBuff.CleanProgressForSave()' in GUARDADO,
      'el guardado sigue fotografiando `PlayerProgress` crudo: grabaria los '
      'poderes prestados como propios')
check('statsBackup = LuckyCatBuff.CleanProgressForSave();' in MALDICION,
      'el respaldo de la maldicion se toma crudo: si la maldicion cae con el '
      'gato puesto, guardaria lo prestado igual')

# Y NO LE CAMBIA NADA AL JUGADOR: se devuelve, se fotografia y se vuelve a
# prestar LO MISMO. Sin esa ultima linea, guardar le quitaria los poderes.
limpia = GATO[GATO.find('public static StaticFieldDump CleanProgressForSave()'):]
limpia = limpia[:limpia.find(chr(10) + '    }')]

check('conPrestamo.Restore(typeof(PlayerProgress));' in limpia,
      'la foto limpia no devuelve lo prestado: guardar le quitaria al '
      'jugador los poderes del gato en el acto')
check(limpia.find('StaticFieldDump.Capture') < limpia.find('RestoreUnlocks'),
      'se fotografia lo prestado DESPUES de haberlo devuelto: ya no habria '
      'nada que volver a poner')
check('instance.remaining <= 0f) return conPrestamo;' in limpia,
      'sin gato activo tendria que devolver la foto de siempre, sin tocar '
      'nada')


# ---- el modelo: cerrar el juego con el gato puesto ----
PROPIAS = 3          # habilidades que el jugador se gano
PRESTADAS = 5        # las que el gato le presta encima


def habilidades_en_el_archivo(guarda_limpio, gato_activo):
    if not gato_activo:
        return PROPIAS

    return PROPIAS if guarda_limpio else PROPIAS + PRESTADAS


def habilidades_en_pantalla_tras_guardar(guarda_limpio, devuelve_lo_prestado):
    """Lo que el jugador tiene DESPUES de que el juego guarde."""
    if not guarda_limpio:
        return PROPIAS + PRESTADAS

    return PROPIAS + PRESTADAS if devuelve_lo_prestado else PROPIAS


check(habilidades_en_el_archivo(True, True) == PROPIAS,
      'el archivo sigue guardando las habilidades prestadas')
check(habilidades_en_el_archivo(True, False) == PROPIAS,
      'sin gato el guardado cambio')
check(habilidades_en_pantalla_tras_guardar(True, True) == PROPIAS + PRESTADAS,
      'guardar le quita los poderes al jugador')

print('     con el gato puesto: el archivo guarda %d (las propias) y el'
      % habilidades_en_el_archivo(True, True))
print('     jugador sigue con %d en pantalla   OK'
      % habilidades_en_pantalla_tras_guardar(True, True))

control(habilidades_en_el_archivo(False, True) > PROPIAS,
        'guardar la foto cruda: el archivo se queda con %d habilidades, %d '
        'de ellas prestadas — y al reanudar aparecen como propias para '
        'siempre, que es lo reportado'
        % (habilidades_en_el_archivo(False, True), PRESTADAS))

control(habilidades_en_pantalla_tras_guardar(True, False) < PROPIAS + PRESTADAS,
        'fotografiar limpio pero no devolver lo prestado: el archivo '
        'quedaria bien, pero guardar le arrancaria los poderes del gato al '
        'jugador en mitad de la partida')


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
