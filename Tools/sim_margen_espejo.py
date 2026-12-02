# -*- coding: utf-8 -*-
"""Con el cristal roto, ninguna alerta a la altura del tablero de reparacion.

LOS DOS REPORTES

  (6) "Al estar el espejo roto, cuidar que ninguna alerta de mensaje se
      muestre a la altura del gui para reparar; aunque sean alertas de fondo
      se miran feas encimadas. Siempre en espejo roto reservar un margen
      arriba a todas las alertas. Aunque esas partes del espejo ya esten
      reparadas, este margen debe permanecer porque siempre esta el gui de
      reparacion que tapa."

  (4) "Alerta de mensaje de que rompiste un espejo: quiero que salga arriba
      del efecto del espejo roto para entender bien el mensaje. Cuidar de no
      encimar con el gui de botones para reparar espejo, y que salgan estas 2
      cosas al mismo tiempo: el gui arriba y el mensaje abajo del gui de
      reparacion."

QUE HABIA Y QUE FALTABA

  El margen ya existia (`BannerStack.ExtraDrop`), pero solo lo respetaban los
  dos avisos que piden carril en `BannerStack`. Todos los demas se colocan
  con el `anchoredPosition` que cada archivo le pasa a
  `ScreenBannerFactory.Build` — decenas de numeros escritos a mano.

LO QUE SE MIDE

  Se reproduce la geometria de la pantalla: el tablero pegado arriba, y cada
  cartel del juego con su posicion real, leida de cada archivo. Se cuenta
  cuantos caen dentro de la banda del tablero.

  Controles: la version de hoy, y la version que SUMA el margen a todos en
  vez de usarlo de techo.

    python Tools/sim_margen_espejo.py
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


HUD = read('MirrorRepairHud.cs')
STACK = read('BannerStack.cs')
MARGIN = read('TopAlertMargin.cs')
FACTORY = read('ScreenBannerFactory.cs')
UNLOCK = read('AbilityUnlockBanner.cs')
SHATTER = read('MirrorShatterEffect.cs')
TOPMOST = read('TopmostCanvas.cs')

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


def num(src, nombre):
    return float(re.search(nombre + r' = ([0-9.]+)f', src).group(1))


# ======================================================================
# La banda que ocupa el tablero
# ======================================================================
BAR_TOP = num(HUD, 'BarTop')
BAR_ALTO = num(HUD, 'BarHeight')
RESPIRO = num(HUD, 'AlertBreathingRoom')
MARGEN = BAR_TOP + BAR_ALTO + RESPIRO

print('--- la banda reservada arriba ---')
print('     tablero: empieza en -%.0f y mide %.0f de alto' % (BAR_TOP, BAR_ALTO))
print('     + %.0f de respiro  =>  ningun cartel por encima de -%.0f'
      % (RESPIRO, MARGEN))


# ======================================================================
# Donde sale cada cartel, leido de cada archivo
# ======================================================================
#
# Todos los carteles de la fabrica reciben su `anchoredPosition` del llamador.
# Se juntan los que estan pegados arriba, que son los que pueden chocar.

CARTELES = []
for nombre in sorted(os.listdir(SRC)):
    if not nombre.endswith('.cs'):
        continue
    src = read(nombre)
    if 'ScreenBannerFactory.Build' not in src:
        continue
    # El llamado puede venir partido en varias lineas, asi que se busca el
    # `new Vector2` que sigue a cada `Build` dentro de los 300 caracteres
    # siguientes en vez de exigir un formato.
    for m in re.finditer(r'ScreenBannerFactory\.Build[A-Za-z]*\(', src):
        trozo = src[m.end():m.end() + 300]
        v = re.search(r'new Vector2\(\s*([-0-9.]+)f?\s*,\s*([-0-9.]+)f?\s*\)',
                      trozo)
        if v is None:
            continue
        CARTELES.append((nombre, float(v.group(2))))

# Y los dos que piden carril, cuya posicion esta en un campo del Inspector.
for campo in ('alertBannerPosition', 'bannerPosition'):
    m = re.search(campo + r' = new Vector2\(([-0-9.]+)f, ([-0-9.]+)f\)', UNLOCK)
    if m:
        CARTELES.append(('AbilityUnlockBanner.cs (%s)' % campo,
                         float(m.group(2))))

print('')
print('--- los carteles del juego ---')
print('     %d carteles encontrados leyendo sus llamadores' % len(CARTELES))

EN_FILA = ('AbilityUnlockBanner.cs', 'CurseStatusWindow.cs')


def choca(y):
    """Si un cartel colocado en `y` entra en la banda del tablero."""
    return y > -MARGEN


def con_techo(y):
    """`TopAlertMargin`: el margen es un TECHO, no una suma."""
    return min(y, -MARGEN)


def sumando(y):
    """La otra implementacion posible: sumarselo a todos."""
    return y - MARGEN


print('')
print('     %-38s %-9s %-9s %s'
      % ('cartel', 'antes', 'ahora', ''))

malos_antes = 0
malos_ahora = 0
movidos_de_mas = 0

for nombre, y in CARTELES:
    en_fila = any(nombre.startswith(f) for f in EN_FILA)
    # Los de la fila ya recibian el margen por su carril.
    antes = y - MARGEN if en_fila else y
    ahora = antes if en_fila else con_techo(y)

    if choca(antes):
        malos_antes += 1
    if choca(ahora):
        malos_ahora += 1
    if not en_fila and sumando(y) < con_techo(y) - 0.5:
        movidos_de_mas += 1

    print('     %-38s %-9.0f %-9.0f %s'
          % (nombre[:36], antes, ahora,
             'ENCIMADO' if choca(ahora) else ('(fila)' if en_fila else '')))

print('')
print('     encimados con el tablero:  antes %d, ahora %d'
      % (malos_antes, malos_ahora))

check(malos_ahora == 0,
      '%d carteles siguen saliendo a la altura del tablero' % malos_ahora)
control(malos_antes > 0,
        '%d carteles salian dentro de la banda del tablero - el defecto '
        'reportado' % malos_antes)

# El techo no mueve lo que no molestaba.
print('')
print('     carteles que una SUMA habria movido sin necesidad: %d' % movidos_de_mas)
control(movidos_de_mas > 0,
        'sumandole el margen a todos, %d carteles que no estaban encimados se '
        'irian %.0f px mas abajo sin motivo' % (movidos_de_mas, MARGEN))


# ======================================================================
# El margen no se levanta al reparar a medias
# ======================================================================
print('')
print('--- el margen aguanta las reparaciones parciales ---')

# `ExtraDrop` vuelve a cero solo en `Hide`, y `Hide` se llama solo desde
# `Clear`, que es "se arreglaron todos".
cuerpo_hud = chr(10).join(l for l in HUD.splitlines()
                          if not l.strip().startswith(('///', '//')))
check('BannerStack.ExtraDrop = 0f;' in cuerpo_hud,
      'el margen no se devuelve nunca: quedaria corrido para siempre')

hide = cuerpo_hud[cuerpo_hud.index('public static void Hide()'):]
hide = hide[:hide.index('private void Build(')]
check('BannerStack.ExtraDrop = 0f;' in hide,
      'el margen se devuelve en otro lugar que no es `Hide`')

cuerpo_sh = chr(10).join(l for l in SHATTER.splitlines()
                         if not l.strip().startswith(('///', '//')))
clear = cuerpo_sh[cuerpo_sh.index('public static void Clear()'):]
clear = clear[:clear.index(chr(10) + '    }')]
check('MirrorRepairHud.Hide();' in clear,
      '`Hide` ya no se llama desde `Clear`')
check(cuerpo_sh.count('MirrorRepairHud.Hide()') == 1,
      'hay mas de un camino que esconde el tablero: alguno podria quitarle el '
      'margen a los avisos con pedazos todavia rotos')
print('     el tablero solo se va cuando se arreglaron TODOS   OK')


# ======================================================================
# Item 4: por encima del efecto
# ======================================================================
print('')
print('--- por encima del efecto del cristal ---')

cuerpo_un = chr(10).join(l for l in UNLOCK.splitlines()
                         if not l.strip().startswith(('///', '//')))

check('TopmostCanvas.GetMatchingGameCanvas(' in cuerpo_un,
      'el cartel sigue colgado del Canvas del juego: el post-proceso del '
      'cristal roto lo parte y el aviso que explica como repararlo sale '
      'ilegible detras del vidrio')
check('MirrorShatterEffect.Active' in cuerpo_un,
      'la mudanza no pregunta si el cristal esta roto')
check('banner.Rect.SetParent(wanted, false)' in cuerpo_un,
      'la mudanza no conserva la posicion y el tamanio')
check('homeParent' in cuerpo_un,
      'no se guarda el Canvas de origen: al repararse el cartel no volveria')

ORDEN = float(re.search(r'MirrorAlertOrder = (\d+)', UNLOCK).group(1))
SHARDS = float(re.search(r'Shards = (\d+)', TOPMOST).group(1))
REPAIR = float(re.search(r'RepairHud = (\d+)', TOPMOST).group(1))

print('     pedazos %d  <  aviso %d  <  tablero %d' % (SHARDS, ORDEN, REPAIR))
check(SHARDS < ORDEN < REPAIR,
      'el aviso no quedo entre los pedazos y el tablero: por debajo de los '
      'pedazos lo taparian sus cartelitos de pagar, y por encima del tablero '
      'le comeria los clics')

# Y el orden vertical que pide el reporte: tablero arriba, mensaje abajo.
# El de ROTURA es una alerta, asi que sale en `alertBannerPosition`.
y_aviso = [y for n, y in CARTELES if 'alertBannerPosition' in n][0] - MARGEN
fondo_tablero = -(BAR_TOP + BAR_ALTO)
print('     tablero termina en %.0f, el aviso arranca en %.0f'
      % (fondo_tablero, y_aviso))
check(y_aviso < fondo_tablero,
      'el aviso no queda por debajo del tablero: se tocan')
print('     el tablero arriba y el mensaje abajo, sin tocarse   OK')


# ======================================================================
# Y que las dos cosas no peleen por la misma posicion
# ======================================================================
print('')
print('--- una sola cosa escribe cada posicion ---')

cuerpo_m = chr(10).join(l for l in MARGIN.splitlines()
                        if not l.strip().startswith(('///', '//')))
check('BannerStack.Manages(rect)' in cuerpo_m,
      '`TopAlertMargin` le escribe la posicion tambien a los carteles de la '
      'fila: bajarian el doble y temblarian')
check('managedRects.Add(rect)' in STACK,
      '`BannerStack.Slide` no deja la marca de "este lo manejo yo"')
# Y la marca existe desde el primer cuadro en que el cartel se muestra.
play = cuerpo_un[cuerpo_un.index('float lane = BannerStack.Claim(this);'):]
play = play[:play.index('banner.Headline.text')]
check('BannerStack.Slide(this, banner.Rect, basePosition);' in play,
      'la marca recien aparece cuando arranca la corrutina: habria un cuadro '
      'con los dos escribiendo, y el cartel pegaria un saltito al aparecer')
check('TopAlertMargin.Attach(parts.Rect)' in FACTORY,
      'la fabrica no le pega el margen a los carteles que arma: habria que '
      'acordarse en cada uno de los llamadores')
print('     la fila maneja los suyos; el techo, todos los demas   OK')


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
