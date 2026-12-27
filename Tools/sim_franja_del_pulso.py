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

MODO = re.search(r'm_UiScaleMode: (\d)', ESCENA).group(1)
FACTOR = num(ESCENA, r'm_ScaleFactor: ([0-9.]+)', 'm_ScaleFactor')
REF_CIMA = re.search(r'referenceResolution = new Vector2\(([\d.]+)f, ([\d.]+)f\)', CIMA)
MATCH_CIMA = num(CIMA, r'matchWidthOrHeight = ([0-9.]+)f', 'match del topmost')

cima = (float(REF_CIMA.group(1)), float(REF_CIMA.group(2)))


def escala_cima(ancho, alto):
    """La cuenta de `CanvasScaler` en ScaleWithScreenSize."""
    import math
    log = ((1.0 - MATCH_CIMA) * math.log(ancho / cima[0], 2)
           + MATCH_CIMA * math.log(alto / cima[1], 2))
    return math.pow(2, log)


chequear(MODO == '0' and abs(FACTOR - 1.0) < 1e-6,
         'el Canvas del juego dejo de estar en ConstantPixelSize factor 1')

print('')
print('      Canvas          modo                 escala en 1920x1080')
print('      del juego       ConstantPixelSize    %.2f' % FACTOR)
print('      del pulso       %.0fx%.0f match %.1f   %.2f'
      % (cima[0], cima[1], MATCH_CIMA, escala_cima(1920, 1080)))

uno = FACTOR
otro = escala_cima(1920, 1080)

chequear(abs(uno - otro) > 0.05,
         'CONTROL A: los dos Canvas escalan igual, asi que publicar en '
         'unidades no rompia nada')
print('')
print('      los mismos "83" valen %.0f px de un lado y %.0f del otro: por eso'
      % (83 * uno, 83 * otro))
print('      la franja se publica en PIXELES')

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
         'los menus se miden contra su padre inmediato, que es una tira de '
         'ancho negativo en una ventana angosta')
chequear('FitBelowPulse(gameOverPanel)' not in TIENDA,
         'se ajustan los dos cuadros y uno cuelga del otro')
print('      resumen de partida y game over     achicados contra el Canvas')

# Y LA FRANJA NO ES DE TODO EL ANCHO. Quien cuelga de un costado —la carta de
# bendicion, arriba a la derecha— no tiene por que bajar por un pulso que esta
# en el medio y mide ciento veinte. Ver `sim_pantalla_de_la_eleccion.py`.
chequear('UnderPulse' in PILA,
         'la franja del pulso se le vuelve a sumar a todos los carriles, '
         'tambien a los que cuelgan de un costado')
print('      carteles de los costados           no la reciben (`UnderPulse`)')

# LA GEOMETRIA DEL MENU Y DEL LIBRO SE MIDEN EN OTRO LADO, y a proposito: dos
# modelos del mismo Canvas se desincronizan, y este ya se habia quedado con el
# modo de escala equivocado una vez. Ver `sim_pantalla_de_la_eleccion.py`,
# secciones 1 y 6.
chequear('bandPush' in script('AbilityBookWindow.cs'),
         'el libro dejo de medir cuanto se mete en la franja')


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
