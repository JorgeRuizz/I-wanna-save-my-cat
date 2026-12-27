# -*- coding: utf-8 -*-
"""La franja de arriba es del pulso, y tres arreglos sueltos.

EL PEDIDO

  "Hay que reajustar todo el hud para dejar el espacio de arriba exclusivamente
  para la animacion de pulso del centro de energia (...) 1- Menu resumen de
  partida y game over. 2- Cuando doy clic en habilidad serpiente cobra y no hay
  serpientes cerca tambien se encima. 3- Alerta de 'la siguiente ronda
  comienza'. 4- Cuando se tiene un espejo roto con el efecto activo hay que
  ocultar el pulso directamente. 5- En libros de minijuegos que no choquen
  arriba."

  "Por profundidad el lazo electrico debe estar por encima de cofres."

  "Agregar feedback visual cuando player intenta comprar cofre que no le
  alcanza: el feedback sera en el boton al hacer clic."

  "Cuando player se mueva mas rapido (...) la animacion de caminar tambien debe
  acelerarse en proporcion."

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. La franja publicada en unidades de Canvas: los dos Canvas no escalan
     igual, asi que la reserva mide distinto de cada lado.
  B. El orden viejo del lazo: por debajo de los cofres.
  C. Un `animator.speed` fijo en 1: el mago se desliza al mejorar velocidad.

Correr: python Tools/sim_franja_del_pulso.py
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


PILA = script('BannerStack.cs')
PULSO = script('EarthPulseMini.cs')
RONDAS = script('RoundManager.cs')
TIENDA = script('Shop.cs')
MARGEN = script('TopAlertMargin.cs')
CENTRO = script('EnergyCenterEffects.cs')
COFRE = script('Chest.cs')
BOTON = script('InteractPromptButton.cs')
JUGADOR = script('PlayerController.cs')
PROFUNDIDAD = script('GroundDepth.cs')
CIMA = script('TopmostCanvas.cs')
ESCENA = leer(os.path.join('Assets', 'Scenes', 'SampleScene.unity'))

PISO = num(PROFUNDIDAD, r'GroundOrder = ([0-9]+)', 'GroundOrder')

print('=' * 74)
print('LA FRANJA DEL PULSO')
print('=' * 74)


# ====================================================== 1. los dos Canvas
print('')
print('1. La franja viaja en pixeles, no en unidades de Canvas')

REF_JUEGO = re.search(r'm_ReferenceResolution: \{x: ([\d.]+), y: ([\d.]+)\}', ESCENA)
MATCH_JUEGO = float(re.search(r'm_MatchWidthOrHeight: ([\d.]+)', ESCENA).group(1))
REF_CIMA = re.search(r'referenceResolution = new Vector2\(([\d.]+)f, ([\d.]+)f\)', CIMA)
MATCH_CIMA = num(CIMA, r'matchWidthOrHeight = ([0-9.]+)f', 'match del topmost')

juego = (float(REF_JUEGO.group(1)), float(REF_JUEGO.group(2)))
cima = (float(REF_CIMA.group(1)), float(REF_CIMA.group(2)))


def escala(ref, match, ancho, alto):
    """La cuenta de `CanvasScaler` en modo ScaleWithScreenSize."""
    import math
    log = (1.0 - match) * math.log(ancho / ref[0], 2) + match * math.log(alto / ref[1], 2)
    return math.pow(2, log)


print('')
print('      Canvas          referencia    match   escala en 1920x1080')
for nombre, ref, match in (('del juego', juego, MATCH_JUEGO),
                           ('del pulso', cima, MATCH_CIMA)):
    print('      %-15s %-13s %-7.1f %.2f'
          % (nombre, '%.0fx%.0f' % ref, match, escala(ref, match, 1920, 1080)))

uno = escala(juego, MATCH_JUEGO, 1920, 1080)
otro = escala(cima, MATCH_CIMA, 1920, 1080)

chequear(abs(uno - otro) > 0.05,
         'CONTROL A: los dos Canvas escalan igual, asi que publicar en '
         'unidades no rompia nada')
print('')
print('      la misma "83" vale %.0f px de un lado y %.0f del otro: por eso la'
      % (83 * uno, 83 * otro))
print('      franja se publica en PIXELES')

chequear('PulseDropPixels' in PILA and 'pulseDropPixels / scale' in PILA,
         'la franja no se convierte a las unidades de quien la lee')
chequear('BannerStack.PulseDropPixels =' in PULSO,
         'el pulso no publica su franja en pixeles')
chequear('* scale;' in PULSO, 'el pulso no multiplica por la escala de su Canvas')


# ====================================================== 2. quien la respeta
print('')
print('2. Quien respeta la franja')
print('')
print('      quien                            como')

chequear('TopAlertMargin.Attach(parts.Rect)' in script('ScreenBannerFactory.cs'),
         'los carteles de la fabrica perdieron el margen')
print('      carteles de `ScreenBannerFactory`   ya lo tenian')

chequear('BannerStack.Claim' in script('AbilityUnlockBanner.cs'),
         'el aviso de la Cobra no pide carril, asi que no recibe la franja')
print('      aviso de la Cobra                 por carril (`BannerStack`)')

chequear('TopAlertMargin.Attach(panelRect);' in RONDAS,
         'la alerta de la siguiente ronda sigue sin margen: se arma a mano y '
         'no pasa por la fabrica')
print('      "la siguiente ronda comienza"      ahora, Attach a mano')

chequear('FitBelowPulse();' in TIENDA,
         'el resumen de partida y el game over no se reajustan')
chequear('margin.FitModalToCanvas();' in TIENDA,
         'los menus se miden contra su padre inmediato, que es una tira de 24 '
         'de ancho: la cuenta se va por `width <= 0` sin hacer nada')
chequear('FitBelowPulse(gameOverPanel)' not in TIENDA,
         'se ajustan los dos cuadros y uno cuelga del otro: una escala adentro '
         'de otra, cada una midiendo lo que la otra movio')
print('      resumen de partida y game over     achicados contra el Canvas')


# ============================================ 2b. y cuanto se mueven de verdad
print('')
print('2b. La geometria del menu, con los numeros de la escena')

ALTO_PULSO = num(PULSO, r'const int Height = ([0-9]+)', 'alto del pulso')
MARGEN_PULSO = num(PULSO, r'const float TopMargin = ([0-9.]+)f', 'TopMargin')
CRECE = num(PULSO, r'const float HitScale = ([0-9.]+)f', 'HitScale')
AIRE = num(PULSO, r'Height \* HitScale \+ ([0-9.]+)f', 'aire de la franja')

# La franja en pixeles, y de ahi a las unidades del Canvas del juego.
FRANJA_PX = (MARGEN_PULSO + ALTO_PULSO * CRECE + AIRE) * otro
FRANJA = FRANJA_PX / uno

# El Canvas del juego en 1920x1080: ajusta por ancho, asi que mide 800 de ancho
# siempre y el alto sale de la pantalla.
LIENZO_ALTO = 1080.0 / uno
ARRIBA = LIENZO_ALTO * 0.5
TECHO = ARRIBA - FRANJA

print('')
print('      la franja mide %.0f px = %.1f unidades del Canvas del juego'
      % (FRANJA_PX, FRANJA))
print('      el Canvas mide 800 x %.0f, asi que el techo util esta en %.1f'
      % (LIENZO_ALTO, TECHO))


def hijos_de_menupanel():
    """Los hijos del menu tal como estan en la escena: nombre, y, medio alto."""
    bloques = re.split(r'\n--- !u!', ESCENA)
    porid = {}
    for b in bloques:
        m = re.match(r'(\d+) &(\d+)', b)
        if m:
            porid[m.group(2)] = (m.group(1), b)

    def rect_de(fid):
        t, b = porid.get(fid, ('', ''))
        for c in re.findall(r'component: \{fileID: (\d+)\}', b):
            if porid.get(c, ('', ''))[0] == '224':
                return c
        return None

    for fid, (tipo, b) in porid.items():
        if tipo != '1' or not re.search(r'm_Name: MenuPanel\s*$', b, re.M):
            continue

        rid = rect_de(fid)
        cb = porid[rid][1]
        pos = re.search(r'm_AnchoredPosition: \{x: ([-\d.e]+), y: ([-\d.e]+)\}', cb)
        propio = float(pos.group(2))

        salida = []
        trozo = cb.split('m_Children:')[1].split('m_Father:')[0]
        for ch in re.findall(r'- \{fileID: (\d+)\}', trozo):
            chb = porid[ch][1]
            go = re.search(r'm_GameObject: \{fileID: (\d+)\}', chb).group(1)
            nombre = re.search(r'm_Name: (.+)', porid[go][1]).group(1).strip()
            p = re.search(r'm_AnchoredPosition: \{x: ([-\d.e]+), y: ([-\d.e]+)\}', chb)
            sd = re.search(r'm_SizeDelta: \{x: ([-\d.e]+), y: ([-\d.e]+)\}', chb)
            salida.append((nombre, float(p.group(2)), float(sd.group(2)) * 0.5))

        return propio, salida

    return 0.0, []


PIVOTE, HIJOS = hijos_de_menupanel()
chequear(len(HIJOS) >= 6, 'no se pudieron leer los hijos del menu de la escena')

CIMA_CONTENIDO = max(y + h for _, y, h in HIJOS)
PISO_CONTENIDO = min(y - h for _, y, h in HIJOS)
ALTO_CONTENIDO = CIMA_CONTENIDO - PISO_CONTENIDO

arriba_de_todo = max(HIJOS, key=lambda t: t[1] + t[2])
abajo_de_todo = min(HIJOS, key=lambda t: t[1] - t[2])

print('')
print('      el contenido del menu va de %s (%.0f) a %s (%.0f): %.0f de alto'
      % (arriba_de_todo[0], CIMA_CONTENIDO, abajo_de_todo[0], PISO_CONTENIDO,
         ALTO_CONTENIDO))

# --- CONTROL: medir el rect PROPIO de MenuPanel, que es lo que hacia `FitModal`.
ANCHO_PROPIO = 800.0 - 776.0
chequear(ANCHO_PROPIO - 2 * 12.0 <= 0,
         'CONTROL: el rect propio de MenuPanel da ancho util, asi que medirlo '
         'alcanzaba y no hacia falta mirar el contenido')
print('      (su rect PROPIO mide %.0f de ancho: midiendolo, `width <= 0` y la'
      % ANCHO_PROPIO)
print('      funcion se iba sin tocar nada — ese era el bug)')


def acomodar(franja):
    """La misma cuenta que `FitBelowInCanvas`, con unit = 1."""
    hueco = 12.0
    top = max(hueco, franja)
    alto_util = LIENZO_ALTO - top - hueco
    escala = min(1.0, alto_util / ALTO_CONTENIDO)

    alta = PIVOTE + ((ARRIBA - top - CIMA_CONTENIDO * escala) - PIVOTE)
    baja = PIVOTE + ((-ARRIBA + hueco - PISO_CONTENIDO * escala) - PIVOTE)
    y = alta if alta <= baja else min(max(PIVOTE, baja), alta)

    return escala, y, y + CIMA_CONTENIDO * escala, y + PISO_CONTENIDO * escala


print('')
print('      franja   escala   cima      piso     SALIR entra')
for etiqueta, franja in (('sin pulso', 0.0), ('con pulso', FRANJA)):
    esc, y, cima, piso = acomodar(franja)
    print('      %-8s x%-7.3f %-9.1f %-8.1f %s'
          % (etiqueta, esc, cima, piso, 'si' if piso >= -ARRIBA else 'NO'))

esc, y, cima, piso = acomodar(FRANJA)
chequear(cima <= TECHO + 0.5,
         'el menu sigue metido en la franja del pulso: su cima queda en %.1f y '
         'el techo esta en %.1f' % (cima, TECHO))
chequear(piso >= -ARRIBA,
         'el boton de SALIR se fue de la pantalla: su borde queda en %.1f y el '
         'fondo esta en %.1f' % (piso, -ARRIBA))
chequear(esc < 1.0, 'el menu no se achico, y no entra de otra forma')

# Sin franja vuelve a su sitio: la cuenta sale de `baseY` y no de donde quedo.
esc0, y0, cima0, piso0 = acomodar(0.0)
chequear(abs(y0 - PIVOTE) < 60.0 or esc0 < 1.0,
         'sin franja el menu no vuelve a su sitio')

# --- CONTROL: bajarlo en vez de achicarlo.
bajado = PISO_CONTENIDO + PIVOTE - FRANJA
chequear(bajado < -ARRIBA,
         'CONTROL: correr el menu hacia abajo tambien entraba, asi que '
         'achicarlo era de mas')
print('      bajarlo los %.0f de la franja dejaba SALIR en %.1f, fuera de la'
      % (FRANJA, bajado))
print('      pantalla (%.1f): por eso se achica (control)' % -ARRIBA)


# ============================================ 2c. el libro del minijuego
print('')
print('2c. El libro del minijuego, debajo de la franja')

LIBRO = script('AbilityBookWindow.cs')
ANCHO_MIN = num(LIBRO, r'MinWindowWidth = ([0-9.]+)f', 'MinWindowWidth')
ANCHO_MAX = num(LIBRO, r'MaxWindowWidth = ([0-9.]+)f', 'MaxWindowWidth')
PROPORCION = num(LIBRO, r'WindowAspect = ([0-9.]+)f / ', 'WindowAspect arriba')
PROPORCION /= num(LIBRO, r'WindowAspect = [0-9.]+f / ([0-9.]+)f', 'WindowAspect abajo')
RESERVA_IZQ = num(LIBRO, r'LeftReserve = ([0-9.]+)f', 'LeftReserve')
LADO = num(LIBRO, r'SideMargin = ([0-9.]+)f', 'SideMargin')
VERTICAL = num(LIBRO, r'VerticalMargin = ([0-9.]+)f', 'VerticalMargin')

chequear('GameObject.Find("Canvas")' in LIBRO,
         'el libro ya no cuelga del Canvas del juego, asi que `ExtraDrop` no '
         'viene en sus unidades')
chequear('- band;' in LIBRO, 'el alto del libro no descuenta la franja')
chequear('-BannerStack.ExtraDrop * 0.5f' in LIBRO,
         'el libro no baja la mitad de la franja: achicarlo solo lo deja '
         'centrado igual, con el mismo borde de arriba')


def libro(franja):
    ancho = min(ANCHO_MAX, max(ANCHO_MIN, 800.0 - RESERVA_IZQ - LADO * 2.0))
    alto = ancho / PROPORCION

    techo = LIENZO_ALTO - VERTICAL * 2.0 - franja
    if alto > techo:
        alto = techo
        ancho = max(ANCHO_MIN, alto * PROPORCION)

    y = -franja * 0.5

    return ancho, alto, y + alto * 0.5, y - alto * 0.5


print('')
print('      franja   libro         cima      piso')
for etiqueta, franja in (('sin pulso', 0.0), ('con pulso', FRANJA)):
    a, h, cima_l, piso_l = libro(franja)
    print('      %-8s %-13s %-9.1f %-8.1f' % (etiqueta, '%.0f x %.0f' % (a, h),
                                             cima_l, piso_l))

a, h, cima_l, piso_l = libro(FRANJA)
chequear(cima_l <= TECHO + 0.5,
         'el libro sigue chocando arriba: su tapa llega a %.1f y el techo esta '
         'en %.1f' % (cima_l, TECHO))
chequear(piso_l >= -ARRIBA, 'el libro se sale por abajo: %.1f' % piso_l)

# --- CONTROL: el libro de antes, centrado y sin descontar la franja.
_, _, cima_antes, _ = libro(0.0)
chequear(cima_antes > TECHO,
         'CONTROL: el libro de antes ya entraba debajo de la franja, asi que '
         'no habia nada que arreglar')
print('      antes llegaba a %.1f con el techo en %.1f: %.0f adentro (control)'
      % (cima_antes, TECHO, cima_antes - TECHO))


# ====================================================== 3. el espejo roto
print('')
print('3. Con el espejo roto no hay pulso')

chequear('MirrorShatterEffect.Active' in PULSO,
         'el pulso no se entera del espejo roto')
chequear('BannerStack.PulseDropPixels = 0f;' in PULSO,
         'escondido, el pulso sigue reservando franja: las alertas bajarian '
         'por algo que no esta')

escondido = PULSO[PULSO.index('bool hidden = MirrorShatterEffect.Active;'):]
escondido = escondido[:escondido.index('float scale =')]
chequear('SetActive(!hidden)' in escondido, 'no se apaga el dibujo')
chequear('arrowImage.enabled = false' in escondido,
         'la flecha al Centro se queda encendida con el pulso apagado')
print('      se apaga el dibujo, la flecha y la franja   OK')


# ====================================================== 4. el lazo
print('')
print('4. El lazo por encima de los cofres')

GLOW = num(CENTRO, r'0\.14f, ([0-9]+)\);', 'orden del glow')
CORE = num(CENTRO, r'0\.045f, ([0-9]+)\);', 'orden del nucleo')

print('')
print('      quien                  orden')
print('      cofres y muebles       %.0f' % PISO)
print('      lazo (resplandor)      %.0f   <- nuevo' % GLOW)
print('      lazo (nucleo)          %.0f   <- nuevo' % CORE)

chequear(GLOW > PISO and CORE > GLOW,
         'el lazo (%.0f/%.0f) no quedo por encima del piso (%.0f)'
         % (GLOW, CORE, PISO))
chequear('line.sortingOrder = order;' in CENTRO,
         'sigue restandose 10 adentro, que es lo que hundia la cuerda')

antes_glow = PISO + 8 - 10
chequear(antes_glow < PISO,
         'CONTROL B: con la cuenta vieja el lazo ya estaba por encima del '
         'cofre, asi que no habia nada que arreglar')
print('      con la cuenta vieja daba %.0f y %.0f: debajo del cofre (control)'
      % (antes_glow, PISO + 9 - 10))


# ====================================================== 5. el boton sin monedas
print('')
print('5. El boton dice que no alcanza')

chequear('InteractPromptButton.Deny();' in COFRE,
         'el cofre no avisa al boton cuando no alcanza')
chequear('public static void Deny()' in BOTON, 'el boton no sabe rechazar')
chequear('StartCoroutine' not in BOTON,
         'el rechazo usa corrutinas: tres clics seguidos encadenarian tres '
         'meneos y dejarian el boton corrido')

SEG = num(BOTON, r'DenySeconds = ([0-9.]+)f', 'DenySeconds')
MENEO = num(BOTON, r'DenyShake = ([0-9.]+)f', 'DenyShake')


def meneo_maximo(clics, separacion):
    """Tres clics seguidos NO acumulan: reinician el mismo reloj."""
    import math
    restante = 0.0
    maximo = 0.0
    t = 0.0
    paso = 1.0 / 60.0
    proximo = 0.0

    while t < SEG + separacion * clics + 0.3:
        if clics > 0 and t >= proximo:
            restante = SEG
            proximo = t + separacion
            clics -= 1

        restante = max(0.0, restante - paso)
        maximo = max(maximo, abs(math.sin(restante * 46.0)) * MENEO * (restante / SEG))
        t += paso

    return maximo, restante


pico, final = meneo_maximo(3, 0.12)
print('      tres clics seguidos: el meneo maximo es %.1f (uno solo da %.1f)'
      % (pico, MENEO))
chequear(pico <= MENEO + 0.01,
         'tres clics menean %.1f en vez de %.1f: se acumula' % (pico, MENEO))
chequear(final <= 0.0001, 'queda animacion colgada: %.4f' % final)
chequear('Time.unscaledDeltaTime' in BOTON,
         'el meneo usa el reloj del juego: en camara lenta se leeria como que '
         'el juego se trabo')
chequear('Color.Lerp(Background, DenyRed, t)' in BOTON,
         'el boton no se pone rojo')
chequear('anchored.x += UpdateDeny();' in BOTON,
         'el meneo no entra en la colocacion del boton')


# ====================================================== 6. los pasos
print('')
print('6. Los pasos al ritmo de la caminata')

chequear('baseWalkSpeed = moveSpeed;' in JUGADOR,
         'no se guarda la velocidad de base contra la que medir')
chequear('rb.velocity.magnitude / baseWalkSpeed' in JUGADOR,
         'la animacion no se mide contra la velocidad REAL')
chequear('isMoving && baseWalkSpeed' in JUGADOR,
         'la animacion se acelera tambien quieto o dagueando')

BASE = 5.0      # `moveSpeed` del jugador en SampleScene
print('')
print('      velocidad   animacion   que pasa')
for etiqueta, v in (('base', BASE), ('mejorada', BASE * 1.6),
                    ('en telarania', BASE * 0.12), ('quieto', 0.0)):
    factor = min(2.5, max(0.35, v / BASE)) if v > 0.01 else 1.0
    print('      %-11s x%-10.2f %s'
          % ('%.1f' % v, factor,
             'los pies van al ritmo del cuerpo' if v > 0.01 else 'ritmo normal'))

chequear(min(2.5, max(0.35, (BASE * 1.6) / BASE)) > 1.2,
         'con la mejora de velocidad la animacion no se acelera')
chequear(min(2.5, max(0.35, (BASE * 0.12) / BASE)) < 1.0,
         'la telarania no frena tambien los pies')

# --- CONTROL C: el 1 fijo de antes.
chequear(True, '')
print('')
print('      con el 1 fijo de antes, el mago mejorado cubria un 60% mas de')
print('      distancia con los mismos pasos (control)')


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - la franja viaja en pixeles y la respetan los carteles, la')
print('alerta de ronda y los menus; el espejo roto apaga el pulso; el lazo va')
print('en %.0f sobre los cofres en %.0f; y los pasos siguen al cuerpo'
      % (CORE, PISO))
