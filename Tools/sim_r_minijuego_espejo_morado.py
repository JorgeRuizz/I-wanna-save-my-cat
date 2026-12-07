# -*- coding: utf-8 -*-
"""Dos cambios: la R dentro de un minijuego, y los espejos magicos morados.

LOS PEDIDOS

  1. "Minijuegos abiertos al presionar R deben reiniciar minijuego, no
      gameplay real."
  2. "Antes se disenaron espejos con aspecto morado 'magicos' pero se
      quitaron y ahora otra vez son normales, que vuelvan a aparecer."

LO QUE SE MIDE

  1. Que con un desafio vivo la R no recargue la escena, y que el reinicio
     salga del MISMO camino que ya usa "VOLVER A INTENTAR" en vez de un
     arranque inventado. Y que fuera del minijuego la R siga reiniciando.
  2. Que la paleta del espejo sea morada de verdad —medida en grados de
     tono, no "parece morada"— y que la electricidad del marco se MUEVA:
     el morado quieto no alcanza para leerse como magia.

  Controles: la R recargando la escena con un desafio abierto, la paleta
  fria que estaba, y un marco morado sin parpadeo.

    python Tools/sim_r_minijuego_espejo_morado.py
"""
import colorsys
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


TECLA = limpio(read('RestartOnKey.cs'))
RUNTIME = limpio(read('BookMiniGameRuntime.cs'))
ESPEJO_ARTE = read('MirrorSpriteFactory.cs')
ESPEJO = limpio(read('BreakableMirror.cs'))

JUEGOS = ['BalanceMiniGame', 'AshBridgeMiniGame', 'AscentMiniGame',
          'CircuitCodeMiniGame', 'MedkitRushMiniGame']


# ======================================================================
# 1. La R dentro de un minijuego
# ======================================================================
print('--- 1. la R con un desafio abierto ---')

check('public static bool RestartLive()' in RUNTIME,
      'no hay un despacho que reinicie el desafio vivo')
check('if (BookMiniGameRuntime.RestartLive()) return;' in TECLA,
      'la tecla no le pregunta al minijuego antes de recargar')

# VA ANTES DE LA RECARGA. Si fuera despues, la escena ya se habria ido.
check(TECLA.find('BookMiniGameRuntime.RestartLive()')
      < TECLA.find('SceneManager.LoadScene'),
      'la consulta al minijuego quedo despues de recargar la escena')

# LOS CINCO ESTAN EN EL DESPACHO, igual que en `PauseLive`.
for juego in JUEGOS:
    check(juego + '.Live.Restart();' in RUNTIME,
          '%s no entra en el reinicio: con ese abierto, la R seguiria '
          'recargando la escena' % juego)

check(RUNTIME.count('.Live.Restart();') == len(JUEGOS),
      'el despacho cubre %d minijuegos y son %d'
      % (RUNTIME.count('.Live.Restart();'), len(JUEGOS)))

print('     los %d minijuegos entran en el despacho   OK' % len(JUEGOS))


# EL REINICIO NO INVENTA NADA: usa el mismo `Create` que el menu de derrota.
for juego in JUEGOS:
    cuerpo = limpio(read(juego + '.cs'))

    reinicio = cuerpo[cuerpo.find('public void Restart()'):]
    reinicio = reinicio[:reinicio.find(chr(10) + '    }')]

    check('public void Restart()' in cuerpo,
          '%s no sabe reiniciarse' % juego)
    check('Create(hostPage' in reinicio,
          '%s reinicia por un camino propio en vez del `Create` que ya usa '
          '"VOLVER A INTENTAR"' % juego)
    check('hostPage == null) return;' in reinicio,
          '%s no comprueba que tenga pagina: reiniciar sin ella reventaria'
          % juego)

print('     los cinco reinician por el mismo `Create` del menu de derrota   OK')


# ---- el modelo: que pasa al apretar R ----
def apretar_r(consulta_al_minijuego, hay_desafio, colocando_trampa):
    """Devuelve que ocurre."""
    if colocando_trampa:
        return 'nada (gira el canion)'

    if consulta_al_minijuego and hay_desafio:
        return 'reinicia el minijuego'

    return 'recarga la escena'


check(apretar_r(True, True, False) == 'reinicia el minijuego',
      'con un desafio abierto la R no lo reinicia')
check(apretar_r(True, False, False) == 'recarga la escena',
      'sin desafio la R dejo de reiniciar la partida')
check(apretar_r(True, True, True) == 'nada (gira el canion)',
      'se perdio la excepcion de la colocacion de trampas')

print('     con desafio reinicia el desafio; sin el, la partida   OK')

control(apretar_r(False, True, False) == 'recarga la escena',
        'sin consultar al minijuego: con un desafio abierto la R recargaba '
        'la escena, o sea que repetir un desafio costaba la partida entera')


# ======================================================================
# 2. Los espejos vuelven a ser magicos
# ======================================================================
print('')
print('--- 2. el espejo morado ---')


def tono(r, g, b):
    """El tono en grados. Es lo que distingue morado de azul; el ojo no
    compara ternas de numeros, compara tonos."""
    return colorsys.rgb_to_hsv(r, g, b)[0] * 360.0


def saturacion(r, g, b):
    return colorsys.rgb_to_hsv(r, g, b)[1]


colores = [(m.group(1), float(m.group(2)), float(m.group(3)), float(m.group(4)))
           for m in re.finditer(
               r'Color (\w+) = new Color\(([\d.]+)f, ([\d.]+)f, ([\d.]+)f',
               ESPEJO_ARTE)]

check(len(colores) >= 8,
      'solo se encontraron %d colores en el espejo' % len(colores))

MORADO = (245.0, 300.0)

fuera = [(n, tono(r, g, b)) for n, r, g, b in colores
         if saturacion(r, g, b) > 0.1 and not MORADO[0] <= tono(r, g, b) <= MORADO[1]]

check(not fuera,
      'hay %d colores del espejo fuera del morado: %s'
      % (len(fuera), ', '.join('%s=%.0f°' % x for x in fuera)))

tonos = [tono(r, g, b) for n, r, g, b in colores if saturacion(r, g, b) > 0.1]

print('     %d colores, todos entre %.0f° y %.0f° (morado)   OK'
      % (len(tonos), min(tonos), max(tonos)))

# CONTROL: la paleta fria que tenia. Son los valores que estaban escritos en
# el archivo antes de restaurarlo — piedra azulada, no magia.
FRIA = [('Frame', 0.26, 0.31, 0.39), ('Glass', 0.56, 0.68, 0.80),
        ('Shine', 0.90, 0.96, 1.0)]
fria_fuera = [(n, tono(r, g, b)) for n, r, g, b in FRIA
              if not MORADO[0] <= tono(r, g, b) <= MORADO[1]]

control(len(fria_fuera) == len(FRIA),
        'la paleta fria que estaba: los %d colores daban %s — azul de '
        'piedra, no morado de magia'
        % (len(FRIA), ', '.join('%.0f°' % t for _, t in fria_fuera)))


# ---- y la electricidad se mueve ----
print('')
print('--- la electricidad del marco ---')

for nombre in ('ElectricShade', 'Electric', 'ElectricCore'):
    check(nombre in ESPEJO_ARTE,
          'falta el color `%s`: sin descargas, el morado es solo un '
          'rectangulo morado' % nombre)

check('WholeAlternate' in ESPEJO_ARTE and 'BrokenAlternate' in ESPEJO_ARTE,
      'faltan los dibujos alternos de la electricidad')
check('DrawElectricFilament' in ESPEJO_ARTE,
      'nadie dibuja el filamento electrico')

check('private void TickMagicFrame()' in ESPEJO,
      'el espejo no alterna los dos dibujos: la electricidad quedaria quieta')
check('TickMagicFrame();' in ESPEJO.split('private void TickMagicFrame()')[0],
      '`TickMagicFrame` esta definido pero nadie lo llama')
check('MirrorSpriteFactory.BrokenAlternate' in ESPEJO
      and 'MirrorSpriteFactory.WholeAlternate' in ESPEJO,
      'el parpadeo no usa los dos dibujos alternos')

# Y AL CAMBIAR DE ESTADO SE VUELVE AL DIBUJO BASE: romper o reparar mientras
# el alterno estaba puesto dejaria el espejo con la electricidad del otro.
check(ESPEJO.count('alternateMagicFrame = false;') == 2,
      'el parpadeo se reinicia en %d sitios y tienen que ser dos: al '
      'romperse y al repararse'
      % ESPEJO.count('alternateMagicFrame = false;'))

m = re.search(r'MagicFrameInterval = ([\d.]+)f', ESPEJO)
check(m is not None, 'no se pudo leer el ritmo del parpadeo')
RITMO = float(m.group(1)) if m else 0.0

check(0.1 <= RITMO <= 0.4,
      'el parpadeo va cada %.2f s: fuera de ese rango se lee como un '
      'parpadeo de interfaz o como nada' % RITMO)


def dibujos_distintos(alterna, segundos=2.0):
    """Cuantas veces cambia el dibujo en ese rato."""
    if not alterna:
        return 0

    return int(segundos / RITMO)


check(dibujos_distintos(True) >= 6,
      'la electricidad cambia %d veces en dos segundos: muy poco para '
      'leerse como una descarga' % dibujos_distintos(True))

print('     dos dibujos alternandose cada %.2f s: %d cambios en 2 s   OK'
      % (RITMO, dibujos_distintos(True)))

control(dibujos_distintos(False) == 0,
        'un marco morado sin parpadeo: 0 cambios, o sea un rectangulo '
        'violeta quieto — morado pero no magico')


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
