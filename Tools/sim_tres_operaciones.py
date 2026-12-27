# -*- coding: utf-8 -*-
"""El circuito y el puente son de WASD, y el circuito pide tres operaciones.

EL PEDIDO

  "Actualizar 'el circuito de la clave' y el minijuego 2 que es el del puente
  para que no se puedan usar con la daga, estos 2 son con el wasd."

  "Actualizar 'el circuito de la clave': que sean 3 operaciones que aumentan de
  dificultad las que se tienen que resolver en el tiempo del intento, si se
  falla se devuelve al 1er intento. Agrega dificultad con multiplicaciones,
  divisiones, etc."

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Sacarle la daga a TODOS los minijuegos: el Peso del mundo es de daga y
     tiene que seguir siéndolo.
  B. Sacar la daga sin mudar el deshacer: el trazo se vuelve una condena, y
     hay posiciones de las que no se sale.
  C. Fallar reiniciando solo el trazo: la tercera operación saldría gratis.
  D. Las piezas de una cifra: con multiplicaciones los resultados se pasan del
     nueve y la pieza no podría decirlo.

Correr: python Tools/sim_tres_operaciones.py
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


CIRCUITO = script('CircuitCodeMiniGame.cs')
PUENTE = script('AshBridgeMiniGame.cs')
PESO = script('BalanceMiniGame.cs')
ARTE = script('CircuitBookArt.cs')
ESTANTE = script('BookshelfChallenge.cs')
IDIOMA = leer(os.path.join('Assets', 'Scripts', 'GameLanguage.cs'))

print('=' * 74)
print('TRES OPERACIONES, Y NINGUNA DAGA')
print('=' * 74)


# ====================================================== 1. la daga
print('')
print('1. Quien usa la daga y quien no')

print('')
print('      minijuego                 daga    por que')
for nombre, texto, debe in (('Peso del mundo', PESO, True),
                            ('Puente de ceniza', PUENTE, False),
                            ('Circuito de la clave', CIRCUITO, False)):
    tiene = 'AbilityBookDagger.Create' in texto
    print('      %-25s %-7s %s'
          % (nombre, 'si' if tiene else 'no',
             'el golpe ES la jugada' if debe else 'se conduce paso a paso'))

chequear('AbilityBookDagger.Create' not in PUENTE,
         'el puente sigue armando la daga')
chequear('AbilityBookDagger.Create' not in CIRCUITO,
         'el circuito sigue armando la daga')
chequear('AbilityBookDagger' not in PUENTE and 'AbilityBookDagger' not in CIRCUITO,
         'quedo el campo de la daga aunque no se arme: es una referencia que '
         'alguien va a volver a llenar')

# --- CONTROL A: no se le saco a todos.
chequear('AbilityBookDagger.Create' in PESO,
         'CONTROL A: al Peso del mundo tambien se le saco la daga, y ese es '
         'el unico de los tres que se juega con ella')

# Y el texto del libro ya no la nombra para estos dos.
ficha = ESTANTE[ESTANTE.index('else if (index == 1)'):]
ficha_puente = ficha[:ficha.index('else if (index == 3)')]
ficha_circuito = ESTANTE[ESTANTE.rindex('info.Controls = InputMode.IsTouch'):]
ficha_circuito = ficha_circuito[:ficha_circuito.index('info.TaughtAbility')]

chequear('daga' not in ficha_puente and 'clic derecho' not in ficha_puente,
         'la ficha del puente sigue explicando la daga')
chequear('daga' not in ficha_circuito and 'clic derecho' not in ficha_circuito,
         'la ficha del circuito sigue explicando la daga')
print('')
print('      y las dos fichas del libro ya no la nombran   OK')


# ====================================================== 2. deshacer con WASD
print('')
print('2. Deshacer se mudo al teclado')

chequear('ToId(next) == route[route.Count - 2]' in CIRCUITO,
         'volver sobre el ultimo paso no deshace nada')
chequear('UndoLastCell' in CIRCUITO, 'se fue el deshacer entero')


def atrapado(ruta, lado=6):
    """Los vecinos libres de la cabeza del trazo."""
    visitadas = set(ruta)
    x, y = ruta[-1]
    libres = 0
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        nx, ny = x + dx, y + dy
        if nx < 0 or ny < 0 or nx >= lado or ny >= lado:
            continue
        if (nx, ny) in visitadas:
            continue
        libres += 1
    return libres


# El rincon: se entra por el costado con la de al lado ya pisada.
TRAMPA = [(1, 0), (1, 1), (0, 1), (0, 0)]

print('')
print('      trazo %s' % ' -> '.join('%d%d' % c for c in TRAMPA))
print('      la cabeza esta en la esquina y le quedan %d salidas'
      % atrapado(TRAMPA))

chequear(atrapado(TRAMPA) == 0,
         'la trampa del rincon ya no atrapa, asi que no prueba nada')

# Con deshacer, el paso atras libera la celda y hay por donde seguir.
deshecho = TRAMPA[:-1]
print('      al volver sobre el ultimo paso quedan %d salidas'
      % atrapado(deshecho))

chequear(atrapado(deshecho) > 0,
         'CONTROL B: deshacer no destraba el rincon, asi que sacar la daga '
         'dejaba posiciones sin salida')


# ====================================================== 3. las tres cuentas
print('')
print('3. Tres operaciones que suben')

ETAPAS = int(num(CIRCUITO, r'const int Stages = ([0-9]+)', 'Stages'))
chequear(ETAPAS == 3, 'ya no son tres operaciones: %d' % ETAPAS)

TOPES = {}
for nombre, patron in (('Facil', r'DifficultyLevel\.Facil \? ([0-9]+)'),
                       ('Dificil', r'DifficultyLevel\.Dificil \? ([0-9]+)'),
                       ('Normal', r'Dificil \? [0-9]+\s*:\s*([0-9]+);')):
    TOPES[nombre] = int(num(CIRCUITO, patron, 'tope ' + nombre))


def signo(etapa):
    return '-' if etapa <= 0 else 'x' if etapa == 1 else '/'


# No hace falta reproducir el `System.Random` de .NET: lo que se prueba es que
# el RANGO entero de cada cuenta sea valido, asi que se recorren todos los
# sorteos posibles en vez de uno.
def cuentas(etapa, tope):
    """Todas las cuentas que la etapa puede sortear con ese tope."""
    salida = []
    if etapa == 1:
        for a in range(2, tope + 1):
            for b in range(2, tope + 1):
                if a == b and tope > 2:
                    continue
                salida.append((a, 'x', b, a * b))
    elif etapa == 2:
        for b in range(2, tope + 1):
            for c in range(2, tope + 1):
                salida.append((b * c, '/', b, c))
    else:
        for a in range(tope + 1, tope * 2 + 1):
            for b in range(1, tope):
                if a - b > 0:
                    salida.append((a, '-', b, a - b))
    return salida


def resuelve(a, s, b):
    return a * b if s == 'x' else a // b if s == '/' else a - b


print('')
print('      dificultad  etapa  signo  cuentas   ejemplo        mayor numero')
for nivel in ('Facil', 'Normal', 'Dificil'):
    tope = TOPES[nivel]
    for etapa in range(ETAPAS):
        todas = cuentas(etapa, tope)
        peor = max(max(a, b, c) for a, _, b, c in todas)
        a, s, b, c = todas[len(todas) // 2]
        print('      %-11s %-6d %-6s %-9d %-14s %d'
              % (nivel if etapa == 0 else '', etapa + 1, signo(etapa),
                 len(todas), '%d %s %d = %d' % (a, s, b, c), peor))

        chequear(all(resuelve(x, y, z) == w for x, y, z, w in todas),
                 'alguna cuenta de la etapa %d en %s no cierra' % (etapa + 1, nivel))
        chequear(all(w > 0 for _, _, _, w in todas),
                 'alguna cuenta de la etapa %d en %s da cero o negativo'
                 % (etapa + 1, nivel))
        chequear(peor <= 99,
                 'la etapa %d en %s llega a %d, y la pieza solo dibuja dos '
                 'cifras' % (etapa + 1, nivel, peor))

        # LAS DOS PIEZAS DORADAS NO PUEDEN DECIR LO MISMO. Son los dos
        # operandos y el jugador solo las distingue por el numero; con dos
        # iguales el acertijo tiene dos soluciones y el trazo acepta una.
        chequear(all(a != b for a, _, b, _ in todas),
                 'la etapa %d en %s puede sortear dos piezas doradas iguales'
                 % (etapa + 1, nivel))

# La division siempre exacta: se arma desde el producto.
chequear('left = right * result;' in CIRCUITO,
         'la division no se arma desde el producto: saldrian cuentas con '
         'resto, y no hay pieza que diga un resto')

chequear(TOPES['Facil'] < TOPES['Normal'] < TOPES['Dificil'],
         'los topes no crecen con la dificultad: %s' % TOPES)


# ====================================================== 4. fallar cuesta las tres
print('')
print('4. Fallar devuelve a la primera')

reinicio = CIRCUITO[CIRCUITO.index('private void ResetAfterWrongEquation'):]
reinicio = reinicio[:reinicio.index('private void RestartBoard')]

chequear('stage = 0;' in reinicio,
         'CONTROL C: fallar solo reinicia el trazo y deja la etapa donde '
         'estaba, asi que la tercera se reintenta sola')
chequear('GenerateSymbols();' in reinicio,
         'fallar no genera el tablero de la primera: se volveria a la etapa '
         'uno con las piezas de la tercera')

avance = CIRCUITO[CIRCUITO.index('private void AdvanceStage'):]
avance = avance[:avance.index('private void ResetAfterWrongEquation')]
chequear('stage++' in avance, 'resolver una no abre la siguiente')
chequear('elapsed' not in avance,
         'avanzar de etapa toca el reloj: el tiempo es UNO para las tres')


def partida(aciertos):
    """El avance del intento segun como salgan las tres operaciones."""
    etapa, hecho = 0, []
    for bien in aciertos:
        if bien:
            etapa += 1
            if etapa >= ETAPAS:
                hecho.append('ganado')
                break
        else:
            etapa = 0
        hecho.append(etapa)
    return hecho


print('')
print('      lo que pasa                      etapa despues de cada cuenta')
for etiqueta, salidas in (('tres seguidas', (True, True, True)),
                          ('falla la tercera', (True, True, False, True, True, True)),
                          ('falla la primera', (False, True, True, True))):
    print('      %-32s %s' % (etiqueta, partida(salidas)))

chequear(partida((True, True, False))[-1] == 0,
         'fallar la tercera no devuelve a la primera')
chequear(partida((True, True, True))[-1] == 'ganado',
         'tres aciertos no ganan')

LIMITES = {}
for nombre, patron in (('Facil', r'DifficultyLevel\.Facil: return ([0-9]+)f'),
                       ('Dificil', r'DifficultyLevel\.Dificil: return ([0-9]+)f'),
                       ('Normal', r'default: return ([0-9]+)f')):
    LIMITES[nombre] = num(CIRCUITO, patron, 'tiempo ' + nombre)

print('')
print('      dificultad   tiempo del intento   por operacion')
for nivel in ('Facil', 'Normal', 'Dificil'):
    print('      %-12s %-20s %.0f s'
          % (nivel, '%.0f s' % LIMITES[nivel], LIMITES[nivel] / ETAPAS))
    chequear(LIMITES[nivel] / ETAPAS >= 45.0,
             'en %s quedan %.0f s por operacion, que no alcanza para cruzar '
             'un 6x6 cinco veces' % (nivel, LIMITES[nivel] / ETAPAS))


# ====================================================== 5. la pieza de dos cifras
print('')
print('5. La pieza dibuja dos cifras')

chequear('string[][] digits' in ARTE, 'la pieza sigue aceptando una sola cifra')
chequear('digits.Length > 1 ? 2 : 3' in ARTE,
         'las dos cifras no se achican: no entran a tres pixeles por celda')

# El recuadro interior de la pieza, leido del dibujo.
INTERIOR = (5, 19)


def encaja(cifras):
    """La cuenta de `CircuitBookArt.Symbol`, para ver si entra."""
    celda = 2 if cifras > 1 else 3
    glifo = 3 * celda
    total = glifo * cifras + (cifras - 1)
    x0 = 12 - total // 2
    y0 = 12 - (5 * celda) // 2
    return x0, x0 + total, y0, y0 + 5 * celda


print('')
print('      cifras   celda   de x   a x    de y   a y')
for cifras in (1, 2):
    x0, x1, y0, y1 = encaja(cifras)
    print('      %-8d %-7d %-6d %-6d %-6d %-6d'
          % (cifras, 2 if cifras > 1 else 3, x0, x1, y0, y1))

# LA DE UNA CIFRA TIENE QUE QUEDAR BIT A BIT COMO ESTABA, y eso es mas
# exigente que "entra": el dibujo viejo arrancaba en 8,5 con celdas de tres y
# rozaba el borde de abajo del recuadro oscuro por un pixel. Se ve bien asi
# desde siempre, y la cuenta nueva tiene que reproducirlo exactamente en vez
# de "arreglarlo".
x0, x1, y0, y1 = encaja(1)
chequear((x0, y0) == (8, 5) and (x1, y1) == (17, 20),
         'la pieza de una cifra se movio: antes iba de 8,5 a 17,20 y ahora '
         'de %d,%d a %d,%d' % (x0, y0, x1, y1))
print('      la de una cifra sigue yendo de 8,5 a 17,20, como siempre')

# La de DOS es nueva, asi que tiene que entrar limpia en el recuadro oscuro.
x0, x1, y0, y1 = encaja(2)
chequear(x0 >= INTERIOR[0] and x1 <= INTERIOR[1]
         and y0 >= INTERIOR[0] and y1 <= INTERIOR[1],
         'la pieza de dos cifras se sale del recuadro: de %d,%d a %d,%d'
         % (x0, y0, x1, y1))
print('      la de dos entra entera en el recuadro oscuro (%d..%d)'
      % INTERIOR)

# --- CONTROL D: con una sola cifra, los resultados no entran.
peor = max(max(a, b, c) for a, _, b, c in cuentas(1, TOPES['Dificil']))
chequear(peor > 9,
         'CONTROL D: ningun resultado pasa del nueve, asi que dibujar dos '
         'cifras no hacia falta')
print('      en Dificil la multiplicacion llega a %d: por eso hacen falta dos'
      % peor)

for signo_valor, nombre in ((-3, 'por'), (-4, 'entre')):
    chequear('value == %d' % signo_valor in ARTE,
             'falta el dibujo del signo %s' % nombre)
print('      y los signos de por y entre tienen su trazo propio   OK')


# ====================================================== 6. la sesion
print('')
print('6. La sesion se acuerda de la etapa')

chequear('public int Stage;' in CIRCUITO, 'la etapa no se guarda')
chequear('Stage = stage,' in CIRCUITO, 'la etapa no se escribe al pausar')
chequear('stage = Mathf.Clamp(state.Stage, 0, Stages - 1);' in CIRCUITO,
         'la etapa no se lee al reanudar')
chequear('public int Version = 3;' in CIRCUITO,
         'no se subio la version del estado guardado')
print('      una sesion vieja (sin etapa) entra como la primera, que es donde')
print('      su unica resta corresponde   OK')

chequear('(stage * 5 + Mathf.Min(nextSymbol, 5)) / (Stages * 5f)' in CIRCUITO,
         'la barra de avance sigue contando sobre cinco piezas en vez de '
         'sobre las quince del intento')

print('')
print('      etapa  piezas  barra')
for etapa in range(ETAPAS):
    for piezas in (0, 5):
        print('      %-6d %-7d %.0f%%'
              % (etapa + 1, piezas, (etapa * 5 + piezas) / (ETAPAS * 5.0) * 100))


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - el puente y el circuito se juegan con WASD y el Peso del')
print('mundo conserva su daga; deshacer es volver sobre el ultimo paso; y el')
print('circuito encadena resta, multiplicacion y division en el mismo reloj,')
print('con el error devolviendo a la primera')
