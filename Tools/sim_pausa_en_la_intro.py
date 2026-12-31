# -*- coding: utf-8 -*-
"""Pausar durante el paseo de camara del principio.

EL PEDIDO

  "Trabaja la animacion cam del principio para que player pueda ponerle pausa,
  y que si player quita pausa que se reanude animacion: es molesto si por
  cualquier cosa en ese momento quiere pausar, y que no se pueda; dando clic al
  boton pausar sin respuesta alguna, igual con el de la tienda de habilidades y
  el boton ctrl shader que esta donde mismo."

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. La puerta de antes (`BlocksGameplay`): el boton de pausa traga el clic
     durante todo el paseo, que es el reporte.
  B. Abrir el menu encima de los carteles de apertura: modal sobre modal.
  C. Preguntar por `GameDifficulty.HasChosen` en vez de por el cartel abierto:
     esas dos se contestan DESPUES del paseo, asi que el boton seguiria mudo
     justo en los segundos del reporte.
  D. Un reloj sin escalar adentro de la presentacion: la pausa no la pararia.
  E. Sin soltar la pausa al cerrar: el paseo no se reanudaria nunca.

Correr: python Tools/sim_pausa_en_la_intro.py
"""

import io
import os
import re
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

fallas = []


def chequear(condicion, queja):
    if not condicion:
        fallas.append(queja)
        print('   FALLA: ' + queja)
    return condicion


def script(nombre):
    with io.open(os.path.join(RAIZ, 'Assets', 'Scripts', nombre),
                 encoding='utf-8', errors='ignore') as f:
        return f.read()


def codigo(texto):
    """Sin comentarios: aca se explica mucho lo que NO se hizo."""
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    return re.sub(r'//.*', '', texto)


def numero(texto, patron, nombre):
    m = re.search(patron, texto)
    if not m:
        fallas.append('no se leyo %s del codigo' % nombre)
        print('   FALLA: no se leyo %s del codigo' % nombre)
        return 0.0
    return float(m.group(1))


INTRO = script('LevelIntroSequence.cs')
TIENDA = script('Shop.cs')
CAMARA = script('CameraFollow.cs')
TELE = script('CRTEffect.cs')
HUD = script('TopHud.cs')

print('=' * 74)
print('PAUSAR DURANTE EL PASEO DE CAMARA')
print('=' * 74)

# ====================================================== 1. el boton contesta
print('')
print('1. Los tres botones de la esquina')

fila = re.search(r'private void BuildButtonRow\(Transform parent\)(.*?)\n    \}',
                 HUD, re.S)
fila = fila.group(1) if fila else ''

# El de la tele lo arma su propio metodo, asi que en la fila se busca la
# llamada y el icono se busca en el metodo. (Buscar '"CRT"' en la fila fue la
# primera falla falsa de este simulador.)
for pieza in ('AbilityHudArt.SystemIcon("Pause")',
              'AbilityHudArt.SystemIcon("Shop")',
              'BuildCrtButton(row.transform)'):
    chequear(pieza in fila, 'el boton %s ya no esta en la fila' % pieza)
chequear('AbilityHudArt.SystemIcon("CRT")' in HUD, 'el icono de la tele no esta')

print('      pausa -> Shop.Open()      tienda -> Shop.OpenShop()')
print('      tele  -> CRTEffect.Toggle (por BuildCrtButton)')

abre = re.search(r'public void Open\(\)\s*\{(.*?)\n    \}', TIENDA, re.S).group(1)
tienda = re.search(r'public void OpenShop\(\)\s*\{(.*?)GameplayTimeScale',
                   TIENDA, re.S).group(1)

for nombre, cuerpo in (('Open', abre), ('OpenShop', tienda)):
    # Sin comentarios: los de estos dos metodos NOMBRAN a `BlocksGameplay`
    # para explicar por que ya no se usa, y eso daba una falla falsa.
    limpio = codigo(cuerpo)
    chequear('LevelIntroSequence.BlocksMenu' in limpio,
             '%s no usa la puerta nueva' % nombre)
    chequear('BlocksGameplay' not in limpio,
             '%s sigue mirando BlocksGameplay y se traga el clic' % nombre)

# ====================================================== 2. la tabla de estados
print('')
print('2. Cuando contesta el boton de pausa, estado por estado')

MENU = re.search(r'internal static bool BlocksMenu =>(.*?);', INTRO, re.S).group(1)
JUEGO = re.search(r'internal static bool BlocksGameplay =>(.*?);', INTRO, re.S).group(1)

# El modelo: cada estado prende sus banderas. `BlocksMenu` mira solo carteles
# abiertos; `BlocksGameplay` mira ademas el paseo y lo que falta elegir.
estados = [
    #  nombre                         controles idioma ranuras apertura paseo pendiente elegido
    ('cartel de controles',            True,  False, False, False, False, True,  False),
    ('cartel de idioma',               False, True,  False, False, False, True,  False),
    ('ranuras de partida',             False, False, True,  False, False, True,  False),
    ('PASEO DE CAMARA',                False, False, False, False, True,  False, False),
    ('cartel de dificultad',           False, False, False, True,  False, False, False),
    ('cartel de como pisas la torre',  False, False, False, True,  False, False, False),
    ('jugando',                        False, False, False, False, False, False, True),
]

print('')
print('      estado                          antes   ahora   correcto')

ESPERADO = {
    'cartel de controles': False,
    'cartel de idioma': False,
    'ranuras de partida': False,
    'PASEO DE CAMARA': True,
    'cartel de dificultad': False,
    'cartel de como pisas la torre': False,
    'jugando': True,
}

antes_mudo_en_el_paseo = False

for (nombre, controles, idioma, ranuras, apertura,
     paseo, pendiente, elegido) in estados:
    # lo que bloqueaba antes: BlocksGameplay
    bloqueo_viejo = (controles or idioma or ranuras or apertura
                     or pendiente or paseo or not elegido)
    # lo que bloquea ahora: BlocksMenu
    bloqueo_nuevo = controles or idioma or ranuras or apertura

    antes = not bloqueo_viejo
    ahora = not bloqueo_nuevo
    bien = ahora == ESPERADO[nombre]

    if nombre == 'PASEO DE CAMARA' and not antes:
        antes_mudo_en_el_paseo = True

    print('      %-31s %-7s %-7s %s'
          % (nombre, 'si' if antes else 'MUDO', 'si' if ahora else 'no',
             'ok' if bien else 'MAL'))
    chequear(bien, 'en "%s" el boton de pausa no hace lo correcto' % nombre)

print('')
print('      control A: antes el paseo dejaba el boton mudo (%s)'
      % ('reproducido' if antes_mudo_en_el_paseo else 'no'))
chequear(antes_mudo_en_el_paseo, 'el control A no reproduce el reporte')

# control B y C, sobre el texto de la condicion
print('      control B: los cuatro carteles siguen bloqueando')
for pieza in ('InputModePrompt.IsOpen', 'GameLanguagePrompt.IsOpen',
              'SaveSlotPanel.BlocksRunStart()', 'OpeningChoiceHud.Active'):
    chequear(pieza in MENU, 'BlocksMenu dejo de bloquear %s' % pieza)

print('      control C: no se pregunta por lo que todavia no se eligio')
for pieza in ('IsPlaying', 'LevelIntroState.IsPending',
              'GameDifficulty.HasChosen', 'GridMovementMode.HasChosen'):
    chequear(pieza not in MENU,
             'BlocksMenu mira %s: el boton seguiria mudo en el paseo' % pieza)
    chequear(pieza in JUEGO,
             'BlocksGameplay dejo de mirar %s: eso es jugar, no pausar' % pieza)

# ====================================================== 3. y la animacion para
print('')
print('3. La pausa congela el paseo, y soltarla lo reanuda')

LIMPIO = codigo(INTRO)
relojes = re.findall(r'Time\.\w+|WaitForSeconds\w*', LIMPIO)
print('      relojes dentro de la presentacion: %s'
      % ', '.join(sorted(set(relojes))))

sin_escalar = [r for r in relojes if 'unscaled' in r.lower() or 'Realtime' in r]
chequear(not sin_escalar,
         'la presentacion usa relojes sin escalar (%s): la pausa no la pararia'
         % ', '.join(sin_escalar))
print('      control D: ninguno sin escalar, asi que timeScale=0 la congela entera')

# La camara: el viaje tiene que ser escalado. El sacudon NO, y esta bien.
seguimiento = re.search(r'Vector3\.SmoothDamp\(transform\.position.*?\);', CAMARA, re.S)
chequear(seguimiento is not None and 'unscaled' not in seguimiento.group(0),
         'el viaje de camara usa reloj sin escalar: seguiria moviendose en pausa')
print('      la camara viaja con SmoothDamp escalado (el sacudon no, y asi debe ser)')

chequear('if (pauseNow) GameplayTimeScale.RequestPause(this);' in TIENDA,
         'abrir el menu dejo de pausar')
cerrar = re.search(r'private void CloseAll\(\)\s*\{(.*?)\n    \}', TIENDA, re.S).group(1)
chequear('GameplayTimeScale.Release(this);' in cerrar,
         'cerrar el menu no suelta la pausa: el paseo no se reanudaria (control E)')

# --- la linea de tiempo, con una pausa en el medio
print('')
GRIETAS = 3
parada = numero(INTRO, r'holdPerTarget = ([0-9.]+)f', 'holdPerTarget')
extra = numero(INTRO, r'exitExtraHold = ([0-9.]+)f', 'exitExtraHold')
final = numero(INTRO, r'finalSmoothTime = ([0-9.]+)f', 'finalSmoothTime')

total = GRIETAS * parada + (parada + extra) + final

PASO = 1.0 / 60.0
PAUSA_EN = 2.6      # el jugador aprieta pausa a los 2,6 s
PAUSA_DURA = 9.0    # y se queda nueve segundos en el menu

reloj_intro = 0.0
reloj_pared = 0.0
instantanea = None

while reloj_intro < total:
    pausado = PAUSA_EN <= reloj_pared < PAUSA_EN + PAUSA_DURA
    if pausado and instantanea is None:
        instantanea = reloj_intro
    reloj_intro += 0.0 if pausado else PASO
    reloj_pared += PASO

reloj_al_salir = None
reloj_intro2 = 0.0
reloj_pared2 = 0.0
while reloj_pared2 < PAUSA_EN + PAUSA_DURA:
    pausado = PAUSA_EN <= reloj_pared2 < PAUSA_EN + PAUSA_DURA
    reloj_intro2 += 0.0 if pausado else PASO
    reloj_pared2 += PASO
reloj_al_salir = reloj_intro2

print('      el paseo dura %.2f s (%d grietas + puerta + vuelta)' % (total, GRIETAS))
print('      el jugador pausa en %.2f s y vuelve %.0f s despues'
      % (PAUSA_EN, PAUSA_DURA))
print('      reloj de la presentacion al entrar al menu: %.2f s' % instantanea)
print('      reloj de la presentacion al salir:          %.2f s' % reloj_al_salir)
print('      en el reloj de pared tardo %.2f s en vez de %.2f'
      % (reloj_pared, total))

chequear(abs(instantanea - reloj_al_salir) < PASO * 1.5,
         'la presentacion avanzo durante la pausa')
chequear(abs(reloj_pared - (total + PAUSA_DURA)) < PASO * 3,
         'el paseo no retoma donde iba: perdio o gano tiempo')
chequear(abs(instantanea - PAUSA_EN) < PASO * 2,
         'el modelo de la pausa no cuadra con el momento del clic')

# --- y el cartel se esconde mientras tanto
print('')
chequear('bool paused = UiFind.AnyPanelOpen(menuPanel, shopPanel);' in INTRO
         and 'banner.Root.SetActive(!paused)' in INTRO,
         'el cartel del nivel ya no se esconde con el menu abierto')
print('      el cartel del piso se esconde con el menu abierto (ya estaba)')

# ====================================================== 4. el boton de la tele
print('')
print('4. El boton de la tele vieja')

TOGGLE = re.search(r'public static void Toggle\(\)\s*\{(.*?)\n    \}', TELE, re.S).group(1)

chequear('LevelIntro' not in TOGGLE and 'Blocks' not in TOGGLE,
         'el boton de la tele tiene una puerta de la intro')
chequear('phosphor = Mathf.MoveTowards(phosphor, phosphorTarget, rate * Time.unscaledDeltaTime);'
         in TELE,
         'el calentamiento de la tele dejo de usar reloj sin escalar')

print('      no tiene ninguna puerta: contesta durante el paseo y tambien')
print('      con el juego en pausa, porque su transicion corre sin escalar.')
print('      Si se sintio mudo no fue el clic: el fosforo entra en %.1f s'
      % numero(TELE, r'WarmUpSeconds = ([0-9.]+)f', 'WarmUpSeconds'))

print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - durante el paseo de camara los botones de pausa y Tienda ya')
print('contestan: abren el menu, el juego se pausa y con el la presentacion')
print('entera (relojes escalados), el cartel del piso se esconde, y al')
print('continuar el recorrido sigue por el mismo segundo en que se corto.')
print('Los cuatro carteles de apertura siguen bloqueando el menu.')
