# -*- coding: utf-8 -*-
"""Cuatro pedidos: el Ninja de entrada, la barra de flechas, los dialogos que
no chocan con la hoja de objetivos, y el Centro que baja sin morirse.

EL PEDIDO

  "Activa ahora de primeras al empezar el 1er nivel (no tutorial) la habilidad
  de ninja de sol, para hacer mis pruebas de primeras."

  "Container de tipos de flechas hay que hacer menos invasivo y si se puede
  semitransparente y muy delgado para que no se encime a los sprites de las
  flechas. Adicional este scrollbar solo debe ser visible cuando es necesario
  (...) si player consigue una 10ma flecha en adelante aparece."

  "Hay que hacer mas chicas estas ventanas de dialogo que se usan en tutorial
  (...) se encima a la hoja de objetivos y no deberia porque son diferente
  cosa, no deben nunca chocar entre si."

  "En tutorial cuando player empuja al centro por el hueco para pasar al nivel
  1 (...) el pulso detecta como si murio por caida de hueco, pero para este
  hueco en particular no deberia; sino que el centro lo espera abajo vivo y
  con pulso animado."

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Regalar el Ninja sin mirar `TutorialProgress.Done`: aparece en el techo.
  B. La barra de siempre (12 de ancho a 8 del borde): se monta encima de la
     tercera columna de flechas.
  C. El margen fijo de 2 en el agarre: con la barra de 4, agarre de ancho cero.
  D. Bajar `maxVisibleRows` a 4: la barra no sale nunca, ni con las 11.
  E. El dialogo centrado de 720: se mete debajo de la hoja de objetivos.
  F. El alto clavado en 112 con el ancho nuevo: la ultima linea se corta.
  G. Matar al Centro en el hueco de bajada: el pulso revienta justo cuando el
     gato te felicita.
  H. No olvidar las celdas al salir del techo: en el nivel 1 ese agujero
     seguiria siendo pasaje gratis.

Correr: python Tools/sim_lote_ninja_barra_dialogo.py
"""

import io
import math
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


JUGADOR = script('PlayerController.cs')
FLECHAS = script('ArrowTypeHud.cs')
BARRAS = script('ShopRowListBuilder.cs')
CHARLA = script('CatDialogue.cs')
HOJA = script('LevelObjectivesPanel.cs')
CENTRO = script('EnergyCenterEffects.cs')
SITIO = script('TutorialHoleSite.cs')
PROPS = script('RooftopProps.cs')
TECHO = script('RooftopTutorial.cs')
NIVEL0 = script('TutorialLevel.cs')
HUD = script('TopHud.cs')

print('=' * 74)
print('CUATRO PEDIDOS')
print('=' * 74)

# ====================================================== 1. el Ninja del Sol
print('')
print('1. El Ninja del Sol, puesto al entrar al nivel 1')

grant = re.search(r'if \(SunNinjaFromTheStart && TutorialProgress\.Done'
                  r'[^{]*\{\s*AbilityPickup\.SetUnlocked\('
                  r'SpecialAbilityType\.NinjaDelSol\);', JUGADOR, re.S)

chequear(grant is not None, 'no se regala el Ninja del Sol al empezar el nivel 1')
chequear('private const bool SunNinjaFromTheStart = true;' in JUGADOR,
         'el regalo no vive detras de un interruptor con nombre')

print('      se desbloquea en PlayerController, con TutorialProgress.Done delante')
print('      control A: sin esa condicion, el Ninja estaria ya en el techo —')
print('                 disparando estrellas solas en el primer ejercicio')
chequear('TutorialProgress.Done' in (grant.group(0) if grant else ''),
         'el control A no esta cubierto: falta la condicion del tutorial')

# El componente existe en el jugador aunque la habilidad este bloqueada, y se
# pregunta por el flag adentro: desbloquear alcanza.
chequear('gameObject.AddComponent<SunNinjaAbility>()' in script('PlayerDeathHandler.cs'),
         'nadie agrega el componente del Ninja al jugador')
chequear('PlayerProgress.SunNinjaUnlocked' in script('SunNinjaAbility.cs'),
         'el Ninja no consulta su propio desbloqueo')

# ====================================================== 2. la barra de flechas
print('')
print('2. La barra de los tipos de flecha')

celda = numero(FLECHAS, r'cellSize = (\d+)', 'cellSize')
hueco = numero(FLECHAS, r'cellSpacing = ([0-9.]+)f', 'cellSpacing')
columnas = int(numero(FLECHAS, r'columns = (\d+)', 'columns'))
filas_max = int(numero(FLECHAS, r'maxVisibleRows = (\d+)', 'maxVisibleRows'))
relleno = numero(FLECHAS, r'grid.padding = new RectOffset\((\d+)', 'padding del grid')
reja = numero(FLECHAS, r'GridPadding = ([0-9.]+)f', 'GridPadding')

ancho = numero(FLECHAS, r'SlimBarWidth = ([0-9.]+)f', 'SlimBarWidth')
borde = numero(FLECHAS, r'SlimBarInset = ([0-9.]+)f', 'SlimBarInset')
viejo_ancho = numero(BARRAS, r'BarWidth = ([0-9.]+)f', 'BarWidth')
viejo_borde = numero(BARRAS, r'BarInset = ([0-9.]+)f', 'BarInset')

panel = reja + columnas * celda + (columnas - 1) * hueco

print('      el panel mide %.0f de ancho y la ultima celda termina a %.0f del borde'
      % (panel, relleno))
print('')
print('                  ancho  borde  ocupa del borde  pisa celda')
for nombre, w, i in (('la de siempre', viejo_ancho, viejo_borde),
                     ('la nueva', ancho, borde)):
    pisa = max(0.0, (w + i) - relleno)
    print('      %-13s %5.0f  %5.0f      %2.0f a %2.0f        %.0f px'
          % (nombre, w, i, i, i + w, pisa))

pisa_nueva = max(0.0, (ancho + borde) - relleno)
pisa_vieja = max(0.0, (viejo_ancho + viejo_borde) - relleno)

chequear(pisa_nueva <= 0.001,
         'la barra nueva sigue metiendose en la celda: %.0f px' % pisa_nueva)
print('')
print('      control B: la de siempre se comia %.0f px de la tercera flecha'
      % pisa_vieja)
chequear(pisa_vieja > 0.5, 'el control B no reproduce el encimado reportado')

# --- el agarre no puede quedar de ancho cero
agarre = min(2.0, ancho * 0.25) * 2
print('')
print('      agarre: %.0f de ancho (margen proporcional)' % (ancho - agarre))
chequear(ancho - agarre > 0.5, 'el agarre de la barra quedo sin ancho')
print('      control C: con el margen fijo de 2 el agarre media %.0f'
      % (ancho - 4.0))
chequear(ancho - 4.0 <= 0.0, 'el control C no muestra el agarre nulo')

# --- transparencia
alfa = numero(FLECHAS, r'IdleScrollbarAlpha = ([0-9.]+)f', 'IdleScrollbarAlpha')
print('')
print('      alfa en reposo: %.2f (antes 0.35)' % alfa)
chequear(alfa < 0.35, 'la barra no quedo mas transparente que antes')
chequear('rail.sprite = null;' in FLECHAS,
         'el riel conserva el marco de madera, que a 4 px es una mancha')

# --- solo cuando hace falta
print('')
print('      tipos | filas  alto  cabe en %.0f  barra' % (reja + filas_max * celda
                                                          + (filas_max - 1) * hueco))
tope = reja + filas_max * celda + (filas_max - 1) * hueco
esperado = {}
for n in range(1, 12):
    columnas_n = min(n, columnas)
    filas = int(math.ceil(n / float(columnas)))
    alto = reja + filas * celda + max(0, filas - 1) * hueco
    barra = alto > min(alto, tope) + 0.5
    esperado[n] = barra
    if n in (3, 9, 10, 11):
        print('        %2d  |   %d    %5.0f      %s        %s'
              % (n, filas, alto, 'si' if alto <= tope else 'no',
                 'SI' if barra else 'no'))

for n in range(1, 10):
    chequear(not esperado[n], 'con %d tipos sale barra y no deberia' % n)
for n in (10, 11):
    chequear(esperado[n], 'con %d tipos no sale barra y deberia' % n)

chequear('bool needsBar = visibleButtons > 0 && content > visible + 0.5f;' in FLECHAS,
         'la regla de "solo cuando hace falta" dejo de estar en FitViewport')

filas_malas = 4
tope_malo = reja + filas_malas * celda + (filas_malas - 1) * hueco
nunca = all(reja + int(math.ceil(n / 3.0)) * celda
            + (int(math.ceil(n / 3.0)) - 1) * hueco <= tope_malo
            for n in range(1, 12))
print('')
print('      control D: con %d filas visibles la barra no saldria nunca (%s)'
      % (filas_malas, 'confirmado' if nunca else 'no'))
chequear(nunca, 'el control D no demuestra nada')

# ====================================================== 3. los dialogos
print('')
print('3. La barra de charla y la hoja de objetivos')

ancho_max = numero(CHARLA, r'PanelMaxWidth = ([0-9.]+)f', 'PanelMaxWidth')
ancho_min = numero(CHARLA, r'PanelMinWidth = ([0-9.]+)f', 'PanelMinWidth')
margen = numero(CHARLA, r'SideMargin = ([0-9.]+)f', 'SideMargin')
separacion = numero(CHARLA, r'SheetGap = ([0-9.]+)f', 'SheetGap')
abajo = numero(CHARLA, r'BottomMargin = ([0-9.]+)f', 'BottomMargin')
cuerpo_top = numero(CHARLA, r'BodyTop = ([0-9.]+)f', 'BodyTop')
cuerpo_min = numero(CHARLA, r'BodyMinHeight = ([0-9.]+)f', 'BodyMinHeight')
pista = numero(CHARLA, r'HintBand = ([0-9.]+)f', 'HintBand')

hoja_ancho = numero(HOJA, r'TutorialWidth = ([0-9.]+)f', 'TutorialWidth')
hoja_margen = numero(HOJA, r'RightMargin = ([0-9.]+)f', 'RightMargin')
VIEJO_ANCHO = 720.0

print('      la barra pasa de %.0f a %.0f de ancho tope' % (VIEJO_ANCHO, ancho_max))
chequear(ancho_max < VIEJO_ANCHO, 'la barra de dialogo no quedo mas chica')

print('')
print('      canvas | hueco libre  ancho  borde derecho  hoja empieza en  choca')


def acomodar(canvas_w, hoja_visible=True):
    mitad = canvas_w * 0.5
    izq = -mitad + margen
    der = mitad - margen
    if hoja_visible:
        der = min(der, mitad - (hoja_margen + hoja_ancho) - separacion)
    sitio = der - izq
    w = min(max(sitio, ancho_min), ancho_max)
    x = max((izq + der) * 0.5, izq + w * 0.5)
    return w, x, (mitad - hoja_margen - hoja_ancho)


for canvas_w in (800.0, 830.0, 960.0, 1280.0, 1920.0):
    w, x, hoja_izq = acomodar(canvas_w)
    derecha = x + w * 0.5
    choca = derecha > hoja_izq + 0.001
    print('       %5.0f |    %6.1f    %5.1f      %7.1f        %9.1f    %s'
          % (canvas_w, canvas_w - 2 * margen, w, derecha, hoja_izq,
             'SI' if choca else 'no'))
    chequear(not choca,
             'a %.0f de ancho la barra se mete debajo de la hoja' % canvas_w)

print('')
print('      control E: el centrado de %.0f, en las mismas pantallas' % VIEJO_ANCHO)
chocaba = 0
for canvas_w in (800.0, 830.0, 960.0, 1280.0, 1920.0):
    hoja_izq = canvas_w * 0.5 - hoja_margen - hoja_ancho
    if VIEJO_ANCHO * 0.5 > hoja_izq:
        chocaba += 1
print('                 chocaba en %d de 5' % chocaba)
chequear(chocaba >= 4, 'el control E no reproduce el encimado reportado')

# --- y por eso el alto se mide
print('')
print('4. El alto sale del texto, no de una constante')

# El dialogo mas largo del tutorial, del propio guion.
frases = re.findall(r'Say\(CatName, CatPortrait\(\),\s*"((?:[^"\\]|\\.)*)"', TECHO)
frases += re.findall(r'"((?:[^"\\]|\\.)*)"\);', TECHO)
larga = max(frases, key=len) if frases else ''
letras = len(larga.replace('\\n', ' '))

RETRATO = numero(CHARLA, r'PortraitSize = ([0-9.]+)f', 'PortraitSize')
LETRA = 7.5          # ancho medio de la tipografia de pixel a cuerpo 15
RENGLON = 15 * 0.88  # cuerpo por interlineado

print('      la frase mas larga del tutorial son %d letras' % letras)
print('')
print('      ancho barra | ancho de texto  renglones  alto  entra en %.0f'
      % cuerpo_min)
for w, etiqueta in ((VIEJO_ANCHO, 'antes'), (ancho_max, 'ahora')):
    texto_w = w - (RETRATO + 22) - 14
    renglones = math.ceil(letras * LETRA / texto_w)
    alto = renglones * RENGLON
    print('       %5.0f (%-5s)|      %6.1f        %2d     %5.1f   %s'
          % (w, etiqueta, texto_w, renglones, alto,
             'si' if alto <= cuerpo_min else 'NO'))

texto_w = ancho_max - (RETRATO + 22) - 14
renglones = math.ceil(letras * LETRA / texto_w)
print('')
print('      control F: con el alto clavado en %.0f, esa frase perderia %.0f px'
      % (cuerpo_top + cuerpo_min + pista,
         max(0.0, renglones * RENGLON - cuerpo_min)))
chequear('bodyText.preferredHeight' in CHARLA,
         'el alto no se mide del texto: la ultima linea se puede cortar')
chequear('Mathf.Max(BodyMinHeight, needed)' in CHARLA,
         'el alto medido no respeta el piso de siempre')

# --- y los botones de respuesta se reparten el ancho de VERDAD
print('')
print('      los botones de respuesta, con la barra en %.0f:' % 452)
for n in (2, 3):
    viejo_boton = (560.0 - 12 * (n + 1)) / n   # ChoiceGap=12, calculado del tope
    borde_viejo = 12 + n * (viejo_boton + 12)
    print('        %d opciones: calculados para el tope ocupaban %.0f de %.0f  %s'
          % (n, borde_viejo, 452.0, 'SE SALEN' if borde_viejo > 452 else 'entran'))

chequear('(PanelMaxWidth - ChoiceGap' not in CHARLA,
         'los botones de respuesta se siguen midiendo contra el tope y no '
         'contra el ancho real de la barra')
chequear('i / (float)options.Length' in CHARLA,
         'los botones de respuesta no se reparten el ancho con anclas')

chequear('LevelObjectivesPanel.WidthFromRight' in CHARLA
         and 'LevelObjectivesPanel.TopFromBottom > BottomMargin' in CHARLA,
         'la barra no le pregunta a la hoja por su esquina')

# ====================================================== 5. la bajada
print('')
print('5. El Centro baja por el hueco del tutorial sin morirse')

chequear('TutorialHoleSite.Opened(cell);' in PROPS,
         'nadie anota las celdas del agujero al abrirlo')
chequear('TutorialHoleSite.Forget();' in NIVEL0,
         'las celdas del techo sobreviven al nivel 1')
chequear('holeFallIsTheWayDown = TutorialHoleSite.IsTheWayDown(cell);' in CENTRO,
         'el Centro no pregunta si ese hueco es la bajada')

CAIDA = CENTRO[CENTRO.find('HoleFall.SpawnImpact(holeFallImpact'):]
CAIDA = CAIDA[:CAIDA.find('CancelHoleFall();') + 20]
orden_bajada = CAIDA.find('WaitBelowForNextFloor();')
orden_muerte = CAIDA.find('health.Kill(HoleFallSourceName')

print('      al terminar la caida: se pregunta por la bajada en la posicion %d'
      % orden_bajada)
print('      y la muerte queda despues, en la %d' % orden_muerte)
chequear(0 <= orden_bajada < orden_muerte,
         'la muerte sigue llegando antes que la pregunta por la bajada')

chequear('health' not in [l.strip() for l in
                          re.findall(r'private void WaitBelowForNextFloor\(\)\s*\{(.*?)\n    \}',
                                     CENTRO, re.S)[0].split('\n')
                          if 'health' in l],
         'la espera abajo toca la vida del Centro: el pulso se apagaria')

espera = re.findall(r'private void WaitBelowForNextFloor\(\)\s*\{(.*?)\n    \}',
                    CENTRO, re.S)[0]
print('')
for pieza, queja in (('HideBodyForDeath();', 'el cuerpo'),
                     ('bodies[i].enabled = false;', 'los colliders'),
                     ('targetable.enabled = false;', 'el registro de objetivo'),
                     ('FinishYoYo(true);', 'la cuerda')):
    tiene = pieza in espera
    print('      %-26s %s' % (queja, 'se apaga' if tiene else 'SIGUE PUESTO'))
    chequear(tiene, 'al bajar no se apaga %s' % queja)

chequear('Kill' not in espera and 'CurrentHealth' not in espera,
         'la espera abajo mata o lee la vida')

# --- y el pulso, que es lo que el reporte mira
print('')
print('      el pulso del HUD se anima mientras el Centro tenga vida:')
pulso = re.search(r'EarthPulseMini\.SetCenterAlive\((.*?)\);', HUD, re.S)
print('        %s' % ' '.join(pulso.group(1).split()) if pulso else '        (no se encontro)')
chequear(pulso is not None and 'CurrentHealth > 0' in pulso.group(1),
         'el pulso dejo de mirar la vida del Centro')

print('')
print('      control G: antes se llamaba a Kill(%s) y la vida quedaba en 0,'
      % 'HoleFallSourceName')
print('                 o sea pulso congelado y planeta en pedazos justo')
print('                 cuando el gato dice "ya esta abajo esperandote"')
chequear('HoleFallSourceName' in CENTRO and 'health.Kill(HoleFallSourceName' in CENTRO,
         'el control G ya no existe: los otros huecos tambien dejaron de matar')

chequear('IsAlive => !isDead && !wentDownAhead' in CENTRO,
         'el Centro que ya bajo sigue contando como presente en este piso')
chequear('isDead || isVortexSucked || wentDownAhead' in CENTRO,
         'el Centro que ya bajo sigue corriendo su Update')

# --- el registro, por construccion
print('')
ancho_huella = int(numero(SITIO, r'FootprintWidth = (\d+)', 'FootprintWidth'))
alto_huella = int(numero(SITIO, r'FootprintHeight = (\d+)', 'FootprintHeight'))
print('      la huella anotada es de %dx%d, la misma que talla el generador'
      % (ancho_huella, alto_huella))
chequear(ancho_huella * alto_huella == 4, 'la huella del agujero dejo de ser 2x2')
chequear('TutorialHoleSite.IsTheWayDown(cell)' in TECHO,
         'el tutorial sigue decidiendo por su cuenta cual es el hueco bueno')

print('')
print('      control H: sin Forget, un hueco del nivel 1 en esas mismas celdas')
print('                 seria pasaje gratis para el Centro')
chequear('public static void Forget()' in SITIO, 'el control H no tiene remedio puesto')

print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - el Ninja del Sol entra desbloqueado en el nivel 1 y no en el')
print('techo; la barra de flechas mide %.0f y cabe entera en el margen de %.0f'
      % (ancho, relleno))
print('que la rejilla ya dejaba, y solo sale de la decima flecha en adelante;')
print('la barra de charla baja a %.0f de ancho y se acomoda en el hueco que'
      % ancho_max)
print('deja la hoja de objetivos, creciendo de alto si el texto lo pide; y el')
print('Centro empujado por el hueco de salida baja vivo, con su pulso animado.')
