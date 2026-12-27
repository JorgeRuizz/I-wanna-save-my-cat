# -*- coding: utf-8 -*-
"""Mientras se elige la pantalla es de la eleccion, y el menu se queda quieto.

EL PEDIDO

  "Al elegir dificultad al empezar el nivel y el '¿como pisas la torre?' hay
  que ocultar todo resto del hud a excepcion del pulso del centro de energia y
  el boton para poner pantalla completa (...) Solo debe quedar visible la
  eleccion para que player no se confunda con el ruido del hud."

  "Hay que hacer mas chicos en width los dialogos del tutorial, pues quedan
  encimados a la hoja de objetivos."

  "Las cards de bendiciones quedan encimadas a la hoja de objetivos, hay que
  moverlo hacia arriba cuidando que no se encime con el hud de habilidades,
  debe quedar entre medio de los 2."

  "Mob calavera se quedo atorado en bucle despues de caer en un hueco donde
  alrededor habia nieve, el mob aparecia instantaneamente volviendo a caer."

  "El menu pausa ahora no se mira, se recorrio hasta abajo casi saliendose de
  la pantalla."

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. La cuenta vieja del menu, que mezclaba la altura de SIEMPRE con el pivote
     de AHORA: rebota entre dos alturas, un cuadro cada una.
  B. Medir el rect propio de `MenuPanel` en vez de sus hijos.
  C. Un bool en vez de un contador para el apagon: el HUD vuelve entre las dos
     preguntas.
  D. La franja del pulso sumada a TODOS los carriles, que es lo que tiro la
     carta sobre la hoja.
  E. El buscador de borde viejo, que devolvia la misma celda del hueco.

Correr: python Tools/sim_pantalla_de_la_eleccion.py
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


def leer(ruta):
    with io.open(os.path.join(RAIZ, ruta), encoding='utf-8',
                 errors='ignore') as f:
        return f.read()


def script(nombre):
    texto = leer(os.path.join('Assets', 'Scripts', nombre))
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    texto = re.sub(r'///[^\r\n]*', '', texto)
    return re.sub(r'//[^\r\n]*', '', texto)


def num(texto, patron, nombre):
    m = re.search(patron, texto)
    if m is None:
        fallas.append('no se encontro `%s`' % nombre)
        return 0.0
    return float(m.group(1))


MARGEN = script('TopAlertMargin.cs')
PILA = script('BannerStack.cs')
PULSO = script('EarthPulseMini.cs')
TIENDA = script('Shop.cs')
LIBRO = script('AbilityBookWindow.cs')
APAGON = script('OpeningChoiceHud.cs')
PANELES = script('FullScreenPanels.cs')
DIFICULTAD = script('DifficultyPrompt.cs')
MOVIMIENTO = script('GridMovementPrompt.cs')
PANTALLA = script('FullscreenToggle.cs')
ESCONDITE = script('GameplayHudHider.cs')
GLOBO = script('OverlaySpeechBubble.cs')
CARTA = script('CurseStatusWindow.cs')
OBJETIVOS = script('LevelObjectivesPanel.cs')
TIRA = script('AbilitiesHudIconStyler.cs')
NAIPE = script('AbilityCardFactory.cs')
CAIDA = script('EnemyHoleFall.cs')
BUSCADOR = script('GridPathfinder.cs')
ESCENA = leer(os.path.join('Assets', 'Scenes', 'SampleScene.unity'))

print('=' * 74)
print('LA PANTALLA ES DE LA ELECCION')
print('=' * 74)


# ====================================================== 0. el Canvas del juego
print('')
print('0. En que unidades esta todo esto')

MODO = re.search(r'm_UiScaleMode: (\d)', ESCENA).group(1)
FACTOR = num(ESCENA, r'm_ScaleFactor: ([0-9.]+)', 'm_ScaleFactor')

chequear(MODO == '0' and abs(FACTOR - 1.0) < 1e-6,
         'el Canvas del juego dejo de estar en ConstantPixelSize factor 1: '
         'todas las cuentas de abajo estan en pixeles de pantalla')
print('      el Canvas del juego es ConstantPixelSize con factor %.0f: sus'
      % FACTOR)
print('      unidades SON pixeles, y su rect mide lo que mide la ventana')

REF_CIMA = re.search(r'referenceResolution = new Vector2\(([\d.]+)f, ([\d.]+)f\)',
                     script('TopmostCanvas.cs'))
MATCH_CIMA = num(script('TopmostCanvas.cs'), r'matchWidthOrHeight = ([0-9.]+)f',
                 'match del topmost')
CIMA = (float(REF_CIMA.group(1)), float(REF_CIMA.group(2)))


def escala_cima(ancho, alto):
    import math
    log = ((1.0 - MATCH_CIMA) * math.log(ancho / CIMA[0], 2)
           + MATCH_CIMA * math.log(alto / CIMA[1], 2))
    return math.pow(2, log)


ALTO_PULSO = num(PULSO, r'const int Height = ([0-9]+)', 'alto del pulso')
ANCHO_PULSO = num(PULSO, r'const int Width = ([0-9]+)', 'ancho del pulso')
ARRIBA_PULSO = num(PULSO, r'const float TopMargin = ([0-9.]+)f', 'TopMargin')
CRECE = num(PULSO, r'const float HitScale = ([0-9.]+)f', 'HitScale')
AIRE = num(PULSO, r'Height \* HitScale \+ ([0-9.]+)f', 'aire de la franja')


def franja(ancho, alto):
    """La franja del pulso, en pixeles, que es como viaja."""
    return (ARRIBA_PULSO + ALTO_PULSO * CRECE + AIRE) * escala_cima(ancho, alto)


# La ventana del reporte, medida de la captura que mando el usuario.
VENTANA = (536.0, 723.0)

print('')
print('      ventana        escala del pulso   franja')
for ancho, alto in ((1920.0, 1080.0), VENTANA):
    print('      %-14s %-18.2f %.0f px'
          % ('%.0fx%.0f' % (ancho, alto), escala_cima(ancho, alto),
             franja(ancho, alto)))


# ====================================================== 1. el menu se queda quieto
print('')
print('1. El menu de pausa se queda quieto')

chequear('float anchor = pivotY - rect.anchoredPosition.y * unit;' in MARGEN,
         'la cuenta no despeja el ancla: vuelve a mezclar la altura de '
         'siempre con el pivote de ahora')
chequear('baseY + ((view.yMax' not in MARGEN,
         'quedo la cuenta vieja, que es la que hacia rebotar el menu')


# `MenuPanel` esta estirado 0,0 -> 1,1 con sizeDelta.y = -45.7, asi que su
# propio rect mide casi la ventana entera. Eso es lo que medimos ANTES, y de
# ahi salian las dos mitades del defecto.
PROPIO_ALTO = -45.7


def menu(hijos, lienzo, franja_px, vueltas=12, viejo=False):
    """La cuenta de `FitBelowInCanvas`, cuadro por cuadro.

    `viejo` es el par completo que se publico y hubo que arreglar: medir el
    rect propio en vez de los hijos, Y la cuenta que mezclaba la altura de
    siempre con el pivote de ahora."""
    hueco = 12.0
    arriba = lienzo * 0.5
    top = max(hueco, franja_px)
    alto_util = lienzo - top - hueco

    if viejo:
        # El rect propio, centrado en su pivote.
        medio = (lienzo + PROPIO_ALTO) * 0.5
        cima, piso = medio, -medio
    else:
        cima = max(y + h for _, y, h in hijos)
        piso = min(y - h for _, y, h in hijos)

    base = 22.8          # el `anchoredPosition.y` de MenuPanel en la escena
    y = base
    historia = []
    escala = 1.0

    for _ in range(vueltas):
        escala = min(1.0, alto_util / (cima - piso))
        pivote = y                      # unit = 1: cuelga del Canvas

        if viejo:
            # `baseY + (limite - pivoteDeAhora)`: en el primer cuadro las dos
            # coinciden y da bien; despues la cuenta es `y = C - y`.
            alta = base + ((arriba - top - cima * escala) - pivote)
            baja = base + ((-arriba + hueco - piso * escala) - pivote)
        else:
            # El ancla despejada: no depende de `y`, asi que la cuenta da lo
            # mismo aplicada sobre su propio resultado.
            ancla = pivote - y
            alta = (arriba - top - cima * escala) - ancla
            baja = (-arriba + hueco - piso * escala) - ancla

        y = alta if alta <= baja else min(max(base, baja), alta)
        historia.append(y)

    return historia, escala


def hijos_del_menu():
    bloques = re.split(r'\n--- !u!', ESCENA)
    porid = {}
    for b in bloques:
        m = re.match(r'(\d+) &(\d+)', b)
        if m:
            porid[m.group(2)] = (m.group(1), b)

    for fid, (tipo, b) in porid.items():
        if tipo != '1' or not re.search(r'm_Name: MenuPanel\s*$', b, re.M):
            continue

        rid = None
        for c in re.findall(r'component: \{fileID: (\d+)\}', b):
            if porid.get(c, ('', ''))[0] == '224':
                rid = c

        cb = porid[rid][1]
        salida = []
        trozo = cb.split('m_Children:')[1].split('m_Father:')[0]

        for ch in re.findall(r'- \{fileID: (\d+)\}', trozo):
            chb = porid[ch][1]
            go = re.search(r'm_GameObject: \{fileID: (\d+)\}', chb).group(1)
            nombre = re.search(r'm_Name: (.+)', porid[go][1]).group(1).strip()
            p = re.search(r'm_AnchoredPosition: \{x: ([-\d.e]+), y: ([-\d.e]+)\}', chb)
            sd = re.search(r'm_SizeDelta: \{x: ([-\d.e]+), y: ([-\d.e]+)\}', chb)
            salida.append((nombre, float(p.group(2)), float(sd.group(2)) * 0.5))

        return salida

    return []


HIJOS = hijos_del_menu()
chequear(len(HIJOS) >= 6, 'no se pudieron leer los hijos del menu de la escena')

nueva, escala_nueva = menu(HIJOS, VENTANA[1], franja(*VENTANA))
vieja, _ = menu(HIJOS, VENTANA[1], franja(*VENTANA), viejo=True)

print('')
print('      cuadro     1       2       3       4       5')
print('      vieja   ' + ' '.join('%7.1f' % v for v in vieja[:5]))
print('      nueva   ' + ' '.join('%7.1f' % v for v in nueva[:5]))

chequear(max(nueva) - min(nueva) < 0.01,
         'el menu no se queda quieto: rebota %.0f puntos'
         % (max(nueva) - min(nueva)))
chequear(max(vieja) - min(vieja) > 10.0,
         'CONTROL A: la cuenta vieja tampoco rebotaba, asi que el menu se '
         'corrio por otra cosa')
print('')
print('      la vieja rebota %.0f puntos por cuadro; la nueva se para en %.1f'
      % (max(vieja) - min(vieja), nueva[-1]))

# --- CONTROL B: medir el rect propio en vez de los hijos.
ALTO_PROPIO = VENTANA[1] + PROPIO_ALTO
alto_hijos = (max(y + h for _, y, h in HIJOS) - min(y - h for _, y, h in HIJOS))

chequear('rect.GetChild(i) as RectTransform' in MARGEN,
         'se volvio a medir el rect entero en vez de los hijos')

_, escala_vieja = menu(HIJOS, VENTANA[1], franja(*VENTANA), viejo=True)

print('      su rect propio mide %.0f y lo que se ve adentro %.0f'
      % (ALTO_PROPIO, alto_hijos))
print('      midiendo el rect el menu se achica a x%.3f; midiendo los hijos,'
      % escala_vieja)
print('      a x%.3f: la primera lo encogia por un marco invisible' % escala_nueva)

chequear(escala_vieja < 0.999,
         'CONTROL B: midiendo el rect propio tampoco se achicaba, asi que '
         'medirlo no cambiaba nada')
chequear(escala_nueva > 0.999,
         'el menu se sigue achicando aunque lo que se ve entra de sobra')

chequear('child.gameObject.activeSelf' in MARGEN,
         'se miden tambien los hijos apagados: pausa y game over tienen que '
         'medirse distinto')


# ====================================================== 2. el apagon
print('')
print('2. Mientras se elige, no hay HUD')

chequear('OpeningChoiceHud.Active' in PANELES,
         'las preguntas no entran en `ContentWindowOpen`: el minimapa, la '
         'torre, la barra rapida y la hoja se vuelven a prender solos al '
         'cuadro siguiente')
chequear('GameplayHudHider.HideForModal' in APAGON,
         'no se esconde el HUD que no decide solo (barras de vida, pausa, '
         'dagazo)')
chequear('FullscreenToggle.ButtonObject' in APAGON,
         'el boton de pantalla completa no se deja a la vista')
chequear('public static GameObject ButtonObject' in PANTALLA,
         'el boton no se puede nombrar desde afuera')

print('')
print('      quien                              como se esconde')
for quien, archivo, marca in (
        ('minimapa y sprite de torre', script('Minimap.cs'), 'ContentWindowOpen'),
        ('hoja de objetivos', OBJETIVOS, 'ContentWindowOpen'),
        ('tira de habilidades', TIRA, 'ContentWindowOpen'),
        ('barra rapida de tienda', script('QuickShopBar.cs'), 'ContentWindowOpen'),
        ('habilidades switch', script('SwitchableAbilityButtons.cs'), 'ContentWindowOpen'),
        ('globos de dialogo', GLOBO, 'ContentWindowOpen')):
    chequear(marca in archivo, '%s ya no pregunta por `%s`' % (quien, marca))
    print('      %-34s decide solo, por el embudo' % quien)

chequear('canvas.GetChild(i)' in ESCONDITE,
         'el escondite dejo de recorrer los hijos del Canvas')
print('      %-34s apagado uno por uno' % 'barras, pausa, dagazo, filas')
print('      %-34s en otro Canvas, no se toca' % 'pulso del Centro')
print('      %-34s pasado como `keep`' % 'boton de pantalla completa')

chequear('CanvasPulsoDelCentro' not in ESCONDITE and 'CanvasPulsoDelCentro' not in APAGON,
         'hizo falta una excepcion escrita para el pulso: si se la necesita, '
         'es que el escondite se metio en Canvas que no son suyos')

# --- CONTROL C: un bool en vez de un contador.
chequear('open++' in APAGON and 'open--' in APAGON,
         'CONTROL C: el apagon es un bool, y el `OnDestroy` del cartel de '
         'dificultad devolveria el HUD por debajo del de movimiento')

print('')
print('      las dos preguntas, encadenadas:')
abiertos = 0
for paso in ('dificultad Enter', 'movimiento Enter', 'dificultad Leave',
             'movimiento Leave'):
    abiertos += 1 if paso.endswith('Enter') else -1
    print('        %-20s contador %d  -> HUD %s'
          % (paso, abiertos, 'escondido' if abiertos > 0 else 'de vuelta'))

chequear(abiertos == 0, 'el contador no vuelve a cero')
chequear('OpeningChoiceHud.Leave' in DIFICULTAD and 'OpeningChoiceHud.Leave' in MOVIMIENTO,
         'alguno de los dos carteles no devuelve el HUD')
chequear('OpeningChoiceHud.Forget' in PANELES,
         'el contador no se limpia al cargar un nivel: un cartel destruido '
         'por la recarga no alcanza a restar lo suyo')


# ====================================================== 3. la carta
print('')
print('3. La carta de bendicion, entre la tira y la hoja')

CARTA_ALTO = num(NAIPE, r'CardHeight = ([0-9.]+)f', 'CardHeight')
BARRA = num(CARTA, r'BarHeight = ([0-9.]+)f', 'BarHeight')
POR_DEFECTO = num(CARTA, r'DefaultY = -([0-9.]+)f', 'DefaultY')
HUECO_TIRA = num(CARTA, r'GapUnderStrip = ([0-9.]+)f', 'GapUnderStrip')
HUECO_HOJA = num(CARTA, r'GapOverSheet = ([0-9.]+)f', 'GapOverSheet')
CARRIL = num(PILA, r'LaneHeight = ([0-9.]+)f', 'LaneHeight')

TOTAL = CARTA_ALTO + BARRA


def carta(tira_abajo, hoja_cima_desde_arriba, franja_px, suma_franja):
    """Donde termina el borde de arriba de la carta."""
    y = min(-POR_DEFECTO, tira_abajo - HUECO_TIRA)

    if hoja_cima_desde_arriba < 0.0:
        necesita = hoja_cima_desde_arriba + HUECO_HOJA + TOTAL
        y = min(tira_abajo - HUECO_TIRA, max(y, necesita))

    # Y el carril, que es donde se sumaba la franja del pulso.
    return y - (franja_px if suma_franja else 0.0)


# Los numeros de la captura del reporte.
TIRA_ABAJO = -115.0
HOJA_CIMA = -415.0
FRANJA = franja(*VENTANA)

print('')
print('      caso                         cima      pie       pisa la hoja')
for etiqueta, suma in (('con la franja (como estaba)', True),
                       ('sin la franja (ahora)', False)):
    cima = carta(TIRA_ABAJO, HOJA_CIMA, FRANJA, suma)
    print('      %-28s %-9.1f %-9.1f %s'
          % (etiqueta, cima, cima - TOTAL,
             'SI' if cima - TOTAL < HOJA_CIMA else 'no'))

ahora = carta(TIRA_ABAJO, HOJA_CIMA, FRANJA, False)
antes = carta(TIRA_ABAJO, HOJA_CIMA, FRANJA, True)

chequear(ahora - TOTAL >= HOJA_CIMA,
         'la carta sigue cayendo sobre la hoja: su pie queda en %.1f y la '
         'hoja empieza en %.1f' % (ahora - TOTAL, HOJA_CIMA))
chequear(ahora <= TIRA_ABAJO - HUECO_TIRA,
         'la carta se metio en la tira de habilidades')
chequear(antes - TOTAL < HOJA_CIMA,
         'CONTROL D: con la franja sumada tampoco pisaba la hoja, asi que no '
         'era eso lo que la tiro abajo')
print('      la franja de %.0f era lo que la empujaba encima (control)' % FRANJA)

chequear('PulseWidthPixels' in PILA and 'UnderPulse' in PILA,
         'la franja del pulso se le sigue sumando a todos los carriles')
chequear('BannerStack.PulseWidthPixels = Width * HitScale * scale;' in PULSO,
         'el pulso no publica su ancho, asi que no se puede saber a quien le '
         'cae debajo')

# Y la carta no esta debajo del pulso: el pulso es angosto y va al centro.
medio_pulso = ANCHO_PULSO * CRECE * escala_cima(*VENTANA) * 0.5
carta_der = VENTANA[0] * 0.5 - 14.0
carta_izq = carta_der - num(NAIPE, r'CardWidth = ([0-9.]+)f', 'CardWidth')

print('')
print('      el pulso ocupa de %+.0f a %+.0f en horizontal' % (-medio_pulso, medio_pulso))
print('      la carta, de %+.0f a %+.0f: no se tocan' % (carta_izq, carta_der))

chequear(carta_izq > medio_pulso,
         'la carta SI cae debajo del pulso, asi que la franja le corresponde '
         'y el arreglo esta mal apuntado')


# ====================================================== 4. el globo
print('')
print('4. El globo del tutorial, mas angosto')

LIMITE = num(GLOBO, r'LineCharacterLimit = ([0-9]+)', 'LineCharacterLimit')
TOPE = num(GLOBO, r'MaxWindowWidth = ([0-9.]+)f', 'MaxWindowWidth')
RELLENO = num(GLOBO, r'HorizontalPadding = ([0-9.]+)f', 'HorizontalPadding')
HOJA_ANCHO = num(OBJETIVOS, r'TutorialWidth = ([0-9.]+)f', 'TutorialWidth')
HOJA_MARGEN = num(OBJETIVOS, r'RightMargin = ([0-9.]+)f', 'RightMargin')

print('')
print('      la hoja del tutorial ocupa los %.0f de la derecha'
      % (HOJA_ANCHO + HOJA_MARGEN))
print('      el globo pasa de 300 de tope a %.0f, y corta a los %.0f'
      % (TOPE, LIMITE))

chequear(TOPE < 300.0, 'el globo no se angosto')
chequear(LIMITE < 30, 'bajo el tope pero no el corte de linea: el texto sigue '
                      'pidiendo los 300 y el tope solo lo trunca')
chequear(TOPE > HOJA_MARGEN * 2 + RELLENO * 2 + 60,
         'el globo quedo tan angosto que no entra una frase: %.0f' % TOPE)

antes_libre = VENTANA[0] - (HOJA_ANCHO + HOJA_MARGEN) - 300.0
ahora_libre = VENTANA[0] - (HOJA_ANCHO + HOJA_MARGEN) - TOPE
print('      en la ventana del reporte sobraban %.0f puntos y ahora sobran %.0f'
      % (antes_libre, ahora_libre))
chequear(ahora_libre > antes_libre, 'no sobra mas lugar que antes')


# ====================================================== 5. la calavera
print('')
print('5. La calavera no vuelve a caer en el mismo hueco')

chequear('holesTilemap.HasTile(cell)' in CAIDA,
         'la caida dejo de mirar el tilemap de huecos')
chequear('tile.colliderType != Tile.ColliderType.None' in BUSCADOR,
         'el buscador de camino dejo de mirar el collider del tile')
print('')
print('      la caida pregunta   : hay un tile pintado en "Tilemap - Holes"?')
print('      el camino pregunta  : ese tile es un `Tile` con collider?')
print('      un hueco con borde de nieve usa otro asset: para el primero es')
print('      hueco y para el segundo es piso. Ahi estaba el bucle.')


def hueco_de_nieve(radio=2):
    """Un hueco que la caida ve y el buscador de camino no."""
    celdas = set()
    for x in range(-radio, radio + 1):
        for y in range(-radio, radio + 1):
            celdas.add((x, y))
    return celdas


HUECO = hueco_de_nieve()


def borde_viejo(desde):
    """`FindNearestWalkable`: la celda de hueco le parece caminable."""
    return desde          # devuelve la misma, por eso el bucle


def borde_nuevo(desde, radio=6):
    for r in range(1, radio + 1):
        mejor, mejor_d = None, 1e9
        for dx in range(-r, r + 1):
            for dy in range(-r, r + 1):
                if max(abs(dx), abs(dy)) != r:
                    continue
                celda = (desde[0] + dx, desde[1] + dy)
                if celda in HUECO:
                    continue
                d = dx * dx + dy * dy
                if d < mejor_d:
                    mejor, mejor_d = celda, d
        if mejor is not None:
            return mejor
    return desde


print('')
print('      regla     caidas antes de quedarse afuera')
for etiqueta, regla in (('vieja', borde_viejo), ('nueva', borde_nuevo)):
    donde = (0, 0)
    caidas = 0
    while donde in HUECO and caidas < 50:
        caidas += 1
        donde = regla(donde)
    print('      %-9s %s' % (etiqueta, 'nunca sale (bucle)' if caidas >= 50
                             else '%d' % caidas))

donde, caidas = (0, 0), 0
while donde in HUECO and caidas < 50:
    caidas += 1
    donde = borde_nuevo(donde)

chequear(caidas < 50, 'la calavera sigue en bucle')
chequear(caidas == 1, 'sale, pero despues de %d caidas' % caidas)

donde, viejas = (0, 0), 0
while donde in HUECO and viejas < 50:
    viejas += 1
    donde = borde_viejo(donde)

chequear(viejas >= 50,
         'CONTROL E: el buscador viejo tambien sacaba a la calavera, asi que '
         'el bucle venia de otro lado')

chequear('TryRing' in CAIDA and 'holesTilemap.HasTile(holesTilemap.WorldToCell(center))' in CAIDA,
         'el buscador de borde no descarta las celdas de hueco')
chequear('TryRing(from, obstacles, true, out firm)' in CAIDA
         and 'TryRing(from, obstacles, false, out firm)' in CAIDA,
         'falta la segunda pasada: en un hueco grande sin borde caminable '
         'cerca no encontraria nada y volveria a caer')
chequear('grid.cellBounds.Contains(cell)' in CAIDA,
         'el borde puede caer fuera del mapa, que es el mismo agujero que '
         '`FindNearestWalkable` ya tapa adentro')


# ====================================================== 6. el libro
print('')
print('6. El libro baja solo lo que se mete')

chequear('bandPush' in LIBRO, 'el libro no mide cuanto se mete en la franja')
chequear('-BannerStack.ExtraDrop * 0.5f' not in LIBRO,
         'el libro sigue bajando media franja siempre, tambien cuando no '
         'choca con nada')

ALTO_MIN = num(LIBRO, r'MinWindowWidth = ([0-9.]+)f', 'MinWindowWidth')
PROPORCION = (num(LIBRO, r'WindowAspect = ([0-9.]+)f / ', 'aspecto arriba')
              / num(LIBRO, r'WindowAspect = [0-9.]+f / ([0-9.]+)f', 'aspecto abajo'))
RESERVA = num(LIBRO, r'LeftReserve = ([0-9.]+)f', 'LeftReserve')
LADO = num(LIBRO, r'SideMargin = ([0-9.]+)f', 'SideMargin')
VERTICAL = num(LIBRO, r'VerticalMargin = ([0-9.]+)f', 'VerticalMargin')
ALTO_MAX = num(LIBRO, r'MaxWindowWidth = ([0-9.]+)f', 'MaxWindowWidth')


def libro(ancho_lienzo, alto_lienzo, franja_px):
    ancho = min(ALTO_MAX, max(ALTO_MIN, ancho_lienzo - RESERVA - LADO * 2.0))
    alto = ancho / PROPORCION
    techo = alto_lienzo - VERTICAL * 2.0 - franja_px

    if alto > techo:
        alto = techo
        ancho = max(ALTO_MIN, alto * PROPORCION)

    empuje = max(0.0, alto * 0.5 - (alto_lienzo * 0.5 - franja_px))

    return alto, -empuje, -empuje + alto * 0.5


print('')
print('      ventana        libro   baja    cima    techo util')

# La tercera es una ventana BAJA y ancha, que es donde el libro choca de
# verdad: con pantalla alta le sobra sitio y no se mueve nada, que es
# justamente lo que tiene que pasar.
for ancho, alto_v in ((1920.0, 1080.0), VENTANA, (1920.0, 600.0)):
    f = franja(ancho, alto_v)
    h, y, cima = libro(ancho, alto_v, f)
    techo = alto_v * 0.5 - f
    print('      %-14s %-7.0f %-7.1f %-7.1f %.1f'
          % ('%.0fx%.0f' % (ancho, alto_v), h, y, cima, techo))
    chequear(cima <= techo + 0.5,
             'el libro choca arriba en %.0fx%.0f' % (ancho, alto_v))

    # Y en las pantallas donde no choca, no se mueve ni un punto.
    if alto_v - 2.0 * f > 683.0:
        chequear(abs(y) < 0.01,
                 'el libro se corrio %.1f en %.0fx%.0f, donde no chocaba con '
                 'nada' % (y, ancho, alto_v))


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - el menu se para en %.1f en vez de rebotar, las dos preguntas'
      % nueva[-1])
print('dejan solo el pulso y el boton de pantalla completa, la carta vuelve')
print('a %.0f sin la franja que no le tocaba, el globo baja a %.0f de ancho y'
      % (ahora, TOPE))
print('la calavera sale del hueco en una sola caida')
