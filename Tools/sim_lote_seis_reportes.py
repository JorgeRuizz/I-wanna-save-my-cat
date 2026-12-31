# -*- coding: utf-8 -*-
"""Seis reportes: la operacion, el vuelo de la carta, los espejos, los huevos,
la cobra y las estrellas.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. El cartel viejo del circuito: imprime el recorrido con espacios, asi que
     un trazo en mal orden sale escrito como una igualdad CIERTA.
  B. El radio del espejo: parado al costado o detras, igual chupa.
  C. Tres animaciones sueltas para el vuelo de la carta: cualquiera que termine
     un cuadro antes deja la carta torcida o corrida.
  D. El destino del vuelo copiado al despegar: si el HUD se mueve durante el
     viaje, la carta aterriza donde el sitio estaba, no donde esta.

Correr: python Tools/sim_lote_seis_reportes.py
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


def numero(texto, patron, nombre):
    m = re.search(patron, texto)
    if not m:
        fallas.append('no se leyo %s' % nombre)
        print('   FALLA: no se leyo %s' % nombre)
        return 0.0
    return float(m.group(1))


CIRCUITO = script('CircuitCodeMiniGame.cs')
ESPEJO = script('MirrorReflectionShades.cs')
VENTANA = script('CurseStatusWindow.cs')
CARTA = script('BlessingCard.cs')
LAZO = script('StaticPullAbility.cs')
HUEVOS = script('EggRouletteReward.cs')
COBRA = script('CobraCompanion.cs')
ESTRELLA = script('SunNinjaArt.cs')

print('=' * 74)
print('SEIS REPORTES')
print('=' * 74)

# ====================================================== 1. la operacion
print('')
print('1. "11 - 8 = 3" y el minijuego decia que revisara')

# El caso del reporte, reconstruido: las piezas del tablero eran
# 11 (dorada, operando) - (azul) 3 (dorada, operando) = (morada) 8 (VERDE,
# resultado). O sea 11 - 3 = 8. El jugador piso el resultado donde iba el
# segundo operando.
VALORES = [11, -1, 3, -2, 8]
SIGNOS = {-1: '-', -2: '=', -3: 'x', -4: '/'}


def texto(indice):
    v = VALORES[indice]
    return SIGNOS.get(v, str(v))


CAMINO = [0, 1, 4, 3, 2]

viejo = ' '.join(texto(i) for i in CAMINO)
nuevo = '  ->  '.join(texto(i) for i in CAMINO)

print('      el tablero decia:  %s %s %s %s %s'
      % tuple(texto(i) for i in range(5)))
print('      el jugador piso:   %s' % nuevo)
print('')
print('      control A: el cartel viejo lo escribia asi ->  "%s"' % viejo)

izq, der = VALORES[0], VALORES[2]
piso_izq, piso_der, piso_res = (VALORES[CAMINO[0]], VALORES[CAMINO[2]],
                                VALORES[CAMINO[4]])
print('                 y eso es una igualdad CIERTA (%d - %d = %d), asi que el'
      % (piso_izq, piso_der, piso_res))
print('                 cartel acusaba al jugador mostrandole una cuenta buena')

chequear(piso_izq - piso_der == piso_res,
         'el control A no reproduce la igualdad enganiosa')
chequear(izq - der == VALORES[4],
         'la cuenta del tablero no cierra: el modelo esta mal armado')
chequear(viejo != nuevo, 'el recorrido se sigue escribiendo igual')

chequear('RouteFault.OutOfOrder' in CIRCUITO,
         'el minijuego no distingue "mal orden" de "mal la cuenta"')
chequear('Orden equivocado: conectaste' in CIRCUITO,
         'no hay cartel para el trazo en mal orden')
chequear('el resultado' in CIRCUITO and 'el segundo número' in CIRCUITO,
         'el cartel no nombra el papel de cada pieza')
chequear(u'inOrder ? " " : "  →  "' in CIRCUITO,
         'el recorrido torcido no se escribe con flechas')

print('')
print('      ahora dice:  "Orden equivocado: conectaste el resultado donde iba')
print('                    el segundo numero."   %s' % nuevo)

# ====================================================== 2. el vuelo de la carta
print('')
print('2. La carta sale del aro y aterriza en su sitio')

chequear('BlessingCard.Grant(center);' in LAZO,
         'la carta no sale del centro del aro de curacion')
chequear('HealingAreaRing.Play(center' in LAZO,
         'el aro ya no se dibuja en ese mismo centro')
chequear('ShowBlessing(Title, Quote, seconds, from);' in CARTA,
         'el origen no llega a la ventana')

vuelo = numero(VENTANA, r'FlightSeconds = ([0-9.]+)f', 'FlightSeconds')
giro_min = numero(VENTANA, r'MinFlightSpin = ([0-9.]+)f', 'MinFlightSpin')
giro_max = numero(VENTANA, r'MaxFlightSpin = ([0-9.]+)f', 'MaxFlightSpin')

print('      dura %.2f s y sale girada entre %.0f y %.0f grados'
      % (vuelo, giro_min, giro_max))
print('')
print('       t     avance  tamanio  giro   (un solo numero mueve los tres)')

PASOS = (0.0, 0.25, 0.5, 0.75, 1.0)
inicio = (-520.0, -300.0)   # el aro, en coordenadas de la carta
destino = (-150.0, -120.0)
giro = 300.0

ultimo = None
for t in PASOS:
    eased = 1.0 - (1.0 - t) ** 3
    x = inicio[0] + (destino[0] - inicio[0]) * eased
    y = inicio[1] + (destino[1] - inicio[1]) * eased
    escala = eased
    angulo = giro * (1.0 - eased)
    print('      %.2f   %6.0f,%-5.0f  %.2f    %5.1f' % (t, x, y, escala, angulo))
    ultimo = (x, y, escala, angulo)

chequear(abs(ultimo[0] - destino[0]) < 0.001 and abs(ultimo[1] - destino[1]) < 0.001,
         'la carta no aterriza en el sitio exacto')
chequear(abs(ultimo[2] - 1.0) < 0.001, 'la carta no termina a tamanio 1')
chequear(abs(ultimo[3]) < 0.001, 'la carta no termina derecha')

# CONTROL C: tres relojes distintos, que es lo que pasa cuando cada
# transformacion lleva su propia animacion con su propia duracion escrita a
# mano. Con un 10% de diferencia —nada raro entre tres numeros sueltos— la
# carta llega a destino sin haber terminado de girar ni de crecer.
print('')
t_corto = 1.0 / 1.1
print('      control C: con tres relojes sueltos (uno 10%% mas largo), cuando la')
print('                 posicion llega, el tamanio va en %.2f y al giro le'
      % (1.0 - (1.0 - t_corto) ** 3))
print('                 sobran %.1f grados'
      % (giro * (1.0 - (1.0 - (1.0 - t_corto) ** 3))))
chequear(giro * (1.0 - (1.0 - (1.0 - t_corto) ** 3)) > 0.2,
         'el control C no muestra el desfase')
chequear('Vector3.one * eased' in VENTANA
         and 'Mathf.Lerp(flightSpin, 0f, eased)' in VENTANA
         and 'Vector2.Lerp(flightFrom, home, eased)' in VENTANA,
         'las tres transformaciones no salen del mismo numero')

chequear('Vector2 home = BasePositionFor(rect);' in VENTANA,
         'el destino no se vuelve a preguntar cada cuadro (control D)')
chequear('private void LateUpdate()' in VENTANA,
         'el vuelo no corre despues de quien decide el sitio')

# El aterrizaje no pasa por el lerp.
aterrizaje = re.search(r'if \(flightLeft <= 0f\)\s*\{(.*?)\n        \}',
                       VENTANA, re.S)
chequear(aterrizaje is not None
         and 'rect.anchoredPosition = home;' in aterrizaje.group(1)
         and 'Vector3.one;' in aterrizaje.group(1),
         'el ultimo cuadro no escribe los valores exactos del destino')

# ====================================================== 3. los espejos
print('')
print('3. El espejo solo refleja lo que tiene enfrente')

celdas = numero(ESPEJO, r'TriggerCells = ([0-9.]+)f', 'TriggerCells')
CELDA = 1.0
carril = 0.5 * CELDA

print('      alcance %.0f celdas hacia adelante, %.1f de lado' % (celdas, carril))
print('')
print('      espejo mirando hacia ABAJO, en (0,0)')
print('      el jugador en        antes   ahora')

casos = [
    ('justo enfrente  (0,-1)',    0.0, -1.0),
    ('dos abajo       (0,-2)',    0.0, -2.0),
    ('tres abajo      (0,-3)',    0.0, -3.0),
    ('al costado      (2,0)',     2.0, 0.0),
    ('en diagonal     (2,-2)',    2.0, -2.0),
    ('detras          (0,2)',     0.0, 2.0),
    ('corrido una     (1,-2)',    1.0, -2.0),
]

for nombre, px, py in casos:
    radio = (px * px + py * py) ** 0.5
    antes = radio <= celdas * CELDA

    along = -py           # mira hacia abajo: adelante es -Y
    across = abs(px)
    ahora = along > 0 and along <= celdas * CELDA and across <= carril

    print('      %-22s %-7s %s'
          % (nombre, 'SI' if antes else 'no', 'SI' if ahora else 'no'))

    if nombre.startswith('al costado') or nombre.startswith('detras'):
        chequear(not ahora, 'el espejo sigue chupando desde %s' % nombre.strip())
    if nombre.startswith('en diagonal') or nombre.startswith('corrido'):
        chequear(not ahora, 'el espejo sigue chupando en %s' % nombre.strip())
    if nombre.startswith('justo') or nombre.startswith('dos'):
        chequear(ahora, 'el espejo dejo de chupar desde %s' % nombre.strip())

print('')
print('      control B: con el radio de antes, al costado y en diagonal tambien')
print('                 chupaba — que es exactamente el reporte')
chequear(((2.0 ** 2) ** 0.5) <= celdas, 'el control B no reproduce el radio')
chequear('along > 0f && along <= TriggerRange && across <= LaneHalfWidth' in ESPEJO,
         'el espejo no proyecta la posicion sobre su direccion')

# ====================================================== 4, 5 y 6
print('')
print('4. La ventana de los huevos, centrada')

chequear('TopAlertMargin guard = parts.Root.GetComponent<TopAlertMargin>();' in HUEVOS,
         'la ventana conserva el componente que le reescribe la Y')
chequear('Object.Destroy(guard);' in HUEVOS, 'el componente no se quita')
chequear('parts.Rect.localScale = Vector3.one * fit;' in HUEVOS,
         'la ventana no se achica cuando no entra')

alto = numero(HUEVOS, r'PanelHeight = ([0-9.]+)f', 'PanelHeight')
margen = numero(HUEVOS, r'CanvasMargin = ([0-9.]+)f', 'CanvasMargin')
print('      mide %.0f de alto; en un Canvas de 540 entra a escala %.2f'
      % (alto, min(1.0, (540 - margen * 2) / alto)))

print('')
print('5. La cobra convertida')

chequear('body.bodyType = RigidbodyType2D.Kinematic;' in COBRA,
         'la cobra sigue con cuerpo dinamico: la pared la traba')
chequear('body.velocity = Vector2.zero;' in COBRA,
         'la cobra conserva la velocidad del enemigo que era')
print('      el prefab trae Rigidbody2D dinamico y collider solido, y la Cobra')
print('      se mueve escribiendo el transform: con cuerpo dinamico, el solver')
print('      la empujaba contra la pared cada cuadro. Ahora es kinematico.')

print('')
print('6. Las estrellas ninja')

chequear('SunCoinArt.Icon(CoinCanvas, Color.white, CoinCanvas)' in ESTRELLA,
         'las estrellas no usan el arte de las monedas')
lienzo = numero(ESTRELLA, r'CoinCanvas = (\d+)', 'CoinCanvas')
print('      %d px a %d por unidad = 1 unidad de mundo, el mismo tamanio que la'
      % (lienzo, lienzo))
print('      receta vieja (16 a 16). Cambia el dibujo, no el tamanio.')

print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - el circuito dice cual fue el paso en falso en vez de acusar de')
print('una cuenta que estaba bien; la carta de bendicion sale del aro y aterriza')
print('exacta; el espejo solo chupa en su linea; la ventana de los huevos queda')
print('centrada; la cobra convertida ya no pelea con la fisica; y las estrellas')
print('son el mismo sol que las monedas.')
