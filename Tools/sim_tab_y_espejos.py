# -*- coding: utf-8 -*-
"""Tab cambia de flecha, y cada espejo saca su propia sombra.

EL PEDIDO

  1. "En gameplay a cliquear tab que cambie de flechas si tiene mas
      disponibles para seleccionar con al menos 1 flecha en inventario."

  2. "Cooldown de espejos que spawnean sombras, debe ser un cooldown
      individual: si en un pasillo hay 3 espejos por ejemplo, los 3 deben
      spawnear sombra si en los 3 entra el player en el rango, actualmente
      solo spawnea 1 sola sombra."

LO QUE SE MIDE

  1. Que Tab rote SOLO entre tipos desbloqueados y con al menos una flecha,
     que no se quede en el que ya esta equipado, y que de la vuelta.
  2. Que Tab no choque con otra tecla.
  3. Que el descanso de los espejos sea de cada espejo y no uno compartido, y
     que un pasillo de tres saque tres sombras.
  4. Que el tope de la sala no vuelva a ser el que silencia al tercer espejo.

  Controles: el cooldown compartido de antes (que da UNA sombra en el pasillo
  de tres), una rotacion que no mira la municion (que equipa un tipo vacio), y
  el tope viejo de 3 con cuatro espejos.

    python Tools/sim_tab_y_espejos.py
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
    """OK = el control FALLA la medicion."""
    if ok:
        controles.append(msg)
    else:
        fallos.append('CONTROL SIN DIENTES: ' + msg)


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


ATAQUE = limpio(read('PlayerAttack.cs'))
ESPEJOS = limpio(read('MirrorReflectionShades.cs'))
CRISTAL = limpio(read('BreakableMirror.cs'))


# ======================================================================
# 1. Tab rota entre lo que sirve
# ======================================================================
print('--- Tab cambia de flecha ---')

check('Input.GetKeyDown(KeyCode.Tab)' in ATAQUE, 'Tab no hace nada')
check('CycleEquippedArrow' in ATAQUE, 'no existe la rotacion')

# Sale por el mismo camino que los botones del HUD, no por uno propio.
check('SelectArrowType((int)candidato)' in ATAQUE,
      'la rotacion equipa por su cuenta en vez de pasar por '
      '`SelectArrowType`: se saltearia el resaltado y la barra compartida')

# Las dos condiciones del pedido.
check('if (!IsUnlocked(candidato)) continue;' in ATAQUE,
      'Tab rota hacia tipos sin desbloquear')
check('if (AmmoOf(candidato) <= 0) continue;' in ATAQUE,
      'Tab rota hacia tipos sin flechas: le cambiaria el arma al jugador por '
      'una que no puede disparar')


# --- el modelo: que la rotacion haga lo que dice.
TIPOS = ['Normal', 'Fuego', 'Veneno', 'Explosiva', 'Rayo', 'Hielo',
         'Perforante', 'Viento', 'Vortice']


def rotar(equipado, desbloqueados, municion):
    """Espejo de `CycleEquippedArrow`."""
    actual = TIPOS.index(equipado)
    for paso in range(1, len(TIPOS) + 1):
        cand = TIPOS[(actual + paso) % len(TIPOS)]
        if cand == equipado:
            continue
        if cand not in desbloqueados:
            continue
        if municion.get(cand, 0) <= 0:
            continue
        return cand
    return equipado


TODOS = set(TIPOS)

# Con municion en varios, va al siguiente del orden del HUD.
check(rotar('Normal', TODOS, {'Normal': 5, 'Fuego': 3, 'Hielo': 2}) == 'Fuego',
      'no va al siguiente del orden del HUD')

# Se saltea los vacios.
check(rotar('Normal', TODOS, {'Normal': 5, 'Fuego': 0, 'Veneno': 0, 'Hielo': 2})
      == 'Hielo', 'no se saltea los tipos vacios')

# Se saltea los bloqueados aunque tengan municion guardada.
check(rotar('Normal', {'Normal', 'Hielo'}, {'Fuego': 9, 'Hielo': 1}) == 'Hielo',
      'no se saltea los tipos sin desbloquear')

# Da la vuelta.
check(rotar('Vortice', TODOS, {'Normal': 4, 'Vortice': 1}) == 'Normal',
      'no da la vuelta al llegar al final')

# Con un solo tipo util, no se mueve y no rompe nada.
check(rotar('Normal', TODOS, {'Normal': 7}) == 'Normal',
      'con un solo tipo util Tab cambia a algo que no deberia')

# Y con el equipado VACIO pero otros llenos, igual se va al que sirve: el
# jugador se quedo sin flechas de fuego en medio de la pelea y Tab tiene que
# sacarlo de ahi.
check(rotar('Fuego', TODOS, {'Fuego': 0, 'Hielo': 3}) == 'Hielo',
      'con el tipo equipado vacio, Tab no lleva al que si tiene flechas')

print('     rota en el orden del HUD, saltea vacios y bloqueados, y da la '
      'vuelta   OK')

# CONTROL: una rotacion que no mira la municion equipa un tipo vacio.
def rotar_sin_mirar(equipado, desbloqueados):
    actual = TIPOS.index(equipado)
    for paso in range(1, len(TIPOS) + 1):
        cand = TIPOS[(actual + paso) % len(TIPOS)]
        if cand != equipado and cand in desbloqueados:
            return cand
    return equipado

control(rotar_sin_mirar('Normal', TODOS) == 'Fuego'
        and rotar('Normal', TODOS, {'Normal': 5, 'Fuego': 0, 'Hielo': 2}) != 'Fuego',
        'una rotacion que no mira la municion: equipa Fuego con cero flechas')


# ======================================================================
# 2. Tab no choca con nada
# ======================================================================
print('')
print('--- la tecla esta libre ---')

otros = []
for nombre in sorted(os.listdir(SRC)):
    if not nombre.endswith('.cs') or nombre == 'PlayerAttack.cs':
        continue
    if 'KeyCode.Tab' in limpio(read(nombre)):
        otros.append(nombre)

check(not otros,
      'Tab tambien lo usa %s: las dos cosas pasarian con una sola tecla'
      % ', '.join(otros))

# El panel de objetivos, que la tenia, se mudo y sigue teniendo tecla.
PANEL = limpio(read('LevelObjectivesPanel.cs'))
m = re.search(r'ToggleKey = KeyCode\.(\w+)', PANEL)
check(m is not None, 'el panel de objetivos se quedo sin tecla')
check(m is not None and m.group(1) != 'Tab',
      'el panel de objetivos sigue en Tab')

print('     Tab es solo del cambio de flecha; el panel de objetivos quedo en '
      '%s   OK' % (m.group(1) if m else '?'))


# ======================================================================
# 3. Cada espejo con su propio descanso
# ======================================================================
print('')
print('--- el pasillo de tres espejos ---')

check('readyAtPerMirror' in ESPEJOS,
      'el descanso de los espejos sigue siendo uno solo para todos')
check('private static float readyAt;' not in ESPEJOS,
      'quedo el descanso compartido de antes')
check('ReadyFor(mirror)' in ESPEJOS,
      'el disparo no pregunta por el descanso de ESE espejo')
check('playerHealth, this)' in CRISTAL,
      'el espejo no se identifica al disparar, asi que su descanso no se '
      'puede separar del de los demas')


def pasillo(espejos, compartido, tope, cooldown=5.0):
    """Cuantas sombras saca un jugador que pasa enfrente de N espejos.

    Pasa rapido: entra en el rango de los tres en el mismo instante, que es
    el caso del pedido."""
    listo_global = 0.0
    listo = dict((i, 0.0) for i in range(espejos))
    vivas = 0
    ahora = 0.0

    for i in range(espejos):
        if vivas >= tope:
            continue
        if compartido:
            if ahora < listo_global:
                continue
            listo_global = ahora + cooldown
        else:
            if ahora < listo[i]:
                continue
            listo[i] = ahora + cooldown
        vivas += 1

    return vivas


TOPE = int(re.search(r'MaxAlive = (\d+)', ESPEJOS).group(1))

ahora3 = pasillo(3, compartido=False, tope=TOPE)
check(ahora3 == 3,
      'un pasillo de tres espejos saca %d sombra(s) y tienen que ser 3'
      % ahora3)

# Y uno de cuatro tampoco se queda corto, que es lo que pasaria si el tope
# hubiera quedado en 3.
ahora4 = pasillo(4, compartido=False, tope=TOPE)
check(ahora4 == 4,
      'un pasillo de cuatro espejos saca %d: el tope de la sala (%d) volvio a '
      'ser lo que silencia a los ultimos' % (ahora4, TOPE))

print('     tres espejos -> %d sombras; cuatro -> %d (tope de sala: %d)'
      % (ahora3, ahora4, TOPE))

# CONTROL: el cooldown compartido de antes da UNA sola sombra. Es el bug.
antes = pasillo(3, compartido=True, tope=TOPE)
control(antes == 1,
        'el cooldown compartido de antes: tres espejos daban %d sombra, que '
        'es el defecto reportado' % antes)

# CONTROL: con el tope viejo de 3, el cuarto espejo se queda callado.
control(pasillo(4, compartido=False, tope=3) == 3,
        'el tope viejo de 3: el cuarto espejo de un pasillo no sacaria nada')

# El tope sigue existiendo: sin limite, un cuarto de espejos seria una pared.
check(TOPE < 12,
      'el tope de reflejos sueltos quedo en %d: el generador pone entre 4 y 8 '
      'espejos por nivel y los duplica en los altos' % TOPE)

print('     y sigue habiendo tope, que para eso esta   OK')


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
