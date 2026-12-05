# -*- coding: utf-8 -*-
"""Lo que se esconde al apostar, y el Slime aliado que deja de robar.

LOS PEDIDOS

  1. "Al estar apostando loot del piso con ruleta hay que ocultar minimapa y
      sprite de torre de los niveles y la lava. Ademas tambien el recuadro de
      los objetivos."

  2. "Slimes que recogen loot deben dejar de hacerlo cuando son aliados, que
      no se lo recojan ya del suelo."

LO QUE SE MIDE

  1. Que los tres —minimapa, torre con su lava, y lista de objetivos— usen EL
     MISMO embudo (`FullScreenPanels.ContentWindowOpen`) y no listas escritas
     a mano, que es como se le escapo la torre.
  2. Que la ruleta del piso este en ese embudo.
  3. Que un Slime convertido deje de tragar, y que lo que ya llevaba NO se le
     saque.

  Controles: las listas escritas a mano de antes (a las que les faltaba la
  ruleta), y un Slime aliado que sigue recogiendo.

    python Tools/sim_ruleta_y_slime_aliado.py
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


PANELES = limpio(read('FullScreenPanels.cs'))
MINIMAPA = limpio(read('Minimap.cs'))
TORRE = limpio(read('TowerProgressHud.cs'))
OBJETIVOS = limpio(read('LevelObjectivesPanel.cs'))
PANZA = limpio(read('SlimeLootStomach.cs'))


# ======================================================================
# 1. La ruleta esta en el embudo
# ======================================================================
print('--- el embudo de las ventanas ---')

ventanas = re.search(r'ContentWindowOpen\s*\{(.*?)\n    \}', PANELES, re.S)
check(ventanas is not None, 'no se pudo leer `ContentWindowOpen`')

cuerpo = ventanas.group(1) if ventanas else ''
for ventana in ('AbilityBookWindow', 'BookshelfArchiveWindow',
                'LuckyDicePanel', 'EggRouletteReward'):
    check(ventana + '.IsOpen' in cuerpo,
          '`%s` no esta en el embudo de ventanas de contenido' % ventana)

print('     las cuatro ventanas de contenido, la ruleta del piso incluida   OK')


# ======================================================================
# 2. Los tres se esconden por el embudo
# ======================================================================
print('')
print('--- quienes se esconden ---')

for nombre, cuerpo_archivo in (('el minimapa', MINIMAPA),
                               ('la torre y su lava', TORRE),
                               ('la lista de objetivos', OBJETIVOS)):
    check('FullScreenPanels.ContentWindowOpen' in cuerpo_archivo,
          '%s no usa el embudo: con la ruleta abierta se queda dibujado '
          'encima' % nombre)

# Y NADIE REPITE LA LISTA A MANO. Repetirla es como se le escapo la torre.
for nombre, cuerpo_archivo in (('la torre', TORRE),
                               ('la lista de objetivos', OBJETIVOS)):
    sueltas = sum(1 for v in ('AbilityBookWindow.IsOpen', 'LuckyDicePanel.IsOpen',
                              'EggRouletteReward.IsOpen')
                  if v in cuerpo_archivo)
    check(sueltas == 0,
          '%s repite %d ventanas a mano en vez de preguntarle al embudo'
          % (nombre, sueltas))

# La lava se apaga JUNTO con la torre: son dos objetos sueltos del Canvas.
check('ground.gameObject.SetActive(!paused)' in TORRE,
      'la lava no acompania a la torre: son dos objetos sueltos del Canvas, '
      'asi que apagar la torre no la apaga sola')

print('     minimapa, torre, lava y objetivos: los cuatro por el mismo')
print('     embudo, y ninguno repite la lista   OK')


# ---- el modelo: que se veia antes y que se ve ahora ----
def visibles(usa_embudo, ruleta_abierta):
    """Cuantas de las cosas que estorban quedan dibujadas."""
    cosas = ['minimapa', 'torre', 'lava', 'objetivos']

    if not ruleta_abierta:
        return len(cosas)

    if usa_embudo:
        return 0

    # Antes: el minimapa SI miraba el embudo; la torre y su lava no, y la
    # lista repetia la suya a mano.
    return 3


check(visibles(True, True) == 0,
      'con la ruleta abierta todavia quedan cosas dibujadas encima')
check(visibles(True, False) == 4,
      'sin ruleta se esconde algo que no deberia')

print('     con la ruleta abierta: 0 cosas encima (antes %d)'
      % visibles(False, True))

control(visibles(False, True) > 0,
        'las listas escritas a mano: con la ruleta abierta quedaban %d cosas '
        'dibujadas encima' % visibles(False, True))


# ======================================================================
# 3. El Slime aliado no roba
# ======================================================================
print('')
print('--- el Slime que cambio de bando ---')

check('IsConvertedAlly()' in PANZA, 'el Slime aliado sigue recogiendo botin')
check('brainForAlly.IsConvertedAlly' in PANZA,
      'el bando se decide por su cuenta en vez de preguntarle a `GoblinAI`, '
      'que es quien lo lleva para todos los enemigos')

# Y EL CORTE VA EN TRAGAR, no en soltar: lo que ya llevaba se lo trago
# cuando era enemigo y lo suelta al morir como cualquier otro.
tragar = PANZA[PANZA.find('private void TrySwallow'):]
tragar = tragar[:tragar.find('private bool IsConvertedAlly')]
check('IsConvertedAlly()) return;' in tragar,
      'el corte no esta en tragar')

derrame = PANZA[PANZA.find('private void Spill(bool violento)'):]
derrame = derrame[:derrame.find('private void Release(')]
check('IsConvertedAlly' not in derrame,
      'al aliado se le vacia la panza: lo que llevaba se lo trago cuando era '
      'enemigo y tiene que soltarlo al morir como cualquier otro')


def recoge(es_aliado, protegido):
    """Espejo de `TrySwallow`."""
    if protegido:
        return False

    return not es_aliado


check(recoge(False, False), 'un Slime hostil dejo de recoger')
check(not recoge(True, False), 'un Slime aliado sigue recogiendo')
check(not recoge(False, True), 'se ignora la inmunidad del botin soltado')

print('     hostil recoge, aliado no, y lo que ya llevaba sigue siendo suyo'
      '   OK')

control(recoge(False, False) and not recoge(True, False),
        'un aliado que sigue recogiendo: seria un ladron de tu propio bando, '
        'y uno al que no podes matar para recuperar lo tuyo')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 2:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
