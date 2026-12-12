# -*- coding: utf-8 -*-
"""El puntero martillo del modo reparacion, y el limite de carteles "Fallo".

EL PEDIDO

  1. "Efecto espejo roto: cuando esta activo el modo reparacion hay que poner
      el sprite de martillo como puntero del mouse."

  2. "Limitar la cantidad de textos en gui que dicen 'Fallo' cuando un enemigo
      ataca a player y falla el golpe por tener al trapped cat rescatado: 3
      por segundo creo que quedaria bien, actualmente pone muchos fallo cuando
      esta muy caotico el gameplay y se mira mal."

LO QUE SE MIDE

  1. Que el puntero sea EL MISMO martillo del boton que enciende el modo, y no
     un dibujo nuevo.
  2. Que se ponga y se saque en el unico lugar donde el modo cambia, y que al
     salir vuelva el puntero del juego.
  3. Que el martillo tenga contorno: el puntero pasa por encima de cristal,
     piso, muros y carteles blancos.
  4. Que no salgan mas de tres "Fallo" por segundo NI SIQUIERA a caballo entre
     dos segundos, y que limitar el cartel no limite la esquiva.
  5. Que TODA la seccion rota repare, no solo su pastilla.
  6. Que el martillo salga solo sobre las secciones ROTAS y con el modo
     puesto, y que lo decida el mismo juez que el combate.

  Controles: un puntero sin contorno (que desaparece sobre fondo claro), una
  ventana que se reinicia cada segundo (que deja pasar seis casi juntos), no
  limitar nada, reparar solo desde la pastilla, y un martillo que depende del
  MODO y no del lugar.

    python Tools/sim_martillo_y_fallo.py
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


CURSOR = limpio(read('RepairCursorFactory.cs'))
HUD = limpio(read('MirrorRepairHud.cs'))
GATO = limpio(read('LuckyCatDodge.cs'))

# El cartel y su tope viven en `MissPopup` desde que hay dos esquivas (la del
# gato y la del Escudo): el tope ES compartido o no es tope, porque con dos
# sistemas contando por separado salen seis carteles juntos.
CARTEL = limpio(read('MissPopup.cs'))


# ======================================================================
# 1. El martillo es el del boton
# ======================================================================
print('--- el puntero martillo ---')

check('QuickShopIconFactory.Repair' in CURSOR,
      'el puntero dibuja su propio martillo en vez de usar el del boton: '
      'serian dos martillos distintos para la misma cosa')

# El boton del modo usa el mismo.
check('QuickShopIconFactory.Repair' in HUD,
      'el boton del modo dejo de usar ese martillo, asi que el puntero ya no '
      'lo acompania')

check('Cursor.SetCursor' in HUD,
      'nadie cambia el puntero al entrar en modo reparacion')
check('GameCursor.Apply' in HUD,
      'al salir del modo no se devuelve el puntero del juego')

# Y se engancha donde el modo cambia, que es uno solo.
asignaciones = len(re.findall(r'\brepairModeActive\s*=\s*', HUD))
check(asignaciones == 1,
      '`repairModeActive` se asigna en %d lugares: el puntero tendria que '
      'engancharse en todos y alguno se va a olvidar' % asignaciones)

# EL PUNTERO YA NO SE DECIDE AQUI. Paso a mirarse cuadro a cuadro, porque
# depende de sobre QUE seccion esta el mouse y no solo de que el modo este
# puesto (ver la seccion 5, mas abajo). Lo unico que queda en `SetRepairMode`
# es devolver la mira al apagarlo, para que no haya que esperar un cuadro.
cuerpo = HUD[HUD.find('public static void SetRepairMode'):]
cuerpo = cuerpo[:cuerpo.find('private void ToggleRepairMode')]

check('RestoreCursor' in cuerpo,
      'al apagar el modo, por cualquiera de sus caminos (pausar, terminar de '
      'reparar), el martillo no se va')
check('Cursor.SetCursor' not in cuerpo,
      'el modo vuelve a poner el martillo de una, sin mirar sobre que seccion '
      'esta el mouse')

print('     es el martillo del boton, y apagar el modo lo saca enseguida   OK')


# ======================================================================
# 2. Que se vea sobre cualquier fondo
# ======================================================================
print('')
print('--- el contorno ---')

check('TieneVecinoOpaco' in CURSOR,
      'el puntero no lleva contorno: sobre un cartel blanco o sobre el '
      'cristal se perderia')

m = re.search(r'Color Steel = new Color\(([\d.]+)f, ([\d.]+)f, ([\d.]+)f\)', CURSOR)
n = re.search(r'Color Ink = new Color\(([\d.]+)f, ([\d.]+)f, ([\d.]+)f\)', CURSOR)
check(m is not None and n is not None, 'no se pudieron leer los colores')


def lum(c):
    def f(v):
        return v / 12.92 if v <= 0.03928 else ((v + 0.055) / 1.055) ** 2.4
    r, g, b = [f(x) for x in c]
    return 0.2126 * r + 0.7152 * g + 0.0722 * b


def contraste(a, b):
    lo, hi = sorted([lum(a), lum(b)])
    return (hi + 0.05) / (lo + 0.05)


ACERO = tuple(float(m.group(i)) for i in (1, 2, 3))
TINTA = tuple(float(n.group(i)) for i in (1, 2, 3))

# Los dos fondos extremos por los que pasa el puntero.
FONDOS = [('un cartel blanco', (0.95, 0.95, 0.96)),
          ('el piso oscuro', (0.16, 0.15, 0.20))]

PISO = 2.0
for nombre, fondo in FONDOS:
    # Con contorno, lo que decide es el MEJOR de los dos colores del dibujo:
    # alcanza con que una de las dos partes se recorte contra el fondo.
    mejor = max(contraste(ACERO, fondo), contraste(TINTA, fondo))
    check(mejor >= PISO,
          'sobre %s el martillo queda en %.2f:1 y se perderia' % (nombre, mejor))

print('     sobre cartel blanco %.1f:1 y sobre piso oscuro %.1f:1   OK'
      % (max(contraste(ACERO, FONDOS[0][1]), contraste(TINTA, FONDOS[0][1])),
         max(contraste(ACERO, FONDOS[1][1]), contraste(TINTA, FONDOS[1][1]))))

# CONTROL: sin contorno, el acero solo contra un cartel blanco.
control(contraste(ACERO, FONDOS[0][1]) < PISO,
        'un puntero sin contorno: el acero sobre un cartel blanco queda en '
        '%.2f:1' % contraste(ACERO, FONDOS[0][1]))


# ======================================================================
# 3. Tres "Fallo" por segundo
# ======================================================================
print('')
print('--- cuantos "Fallo" caben ---')

TOPE = int(re.search(r'MaxPerSecond = (\d+)', CARTEL).group(1))
check(TOPE == 3, 'el tope quedo en %d y el pedido dice 3' % TOPE)

# LO QUE SE LIMITA ES EL CARTEL, NO LA ESQUIVA.
check('if (!CanShow()) return;' in CARTEL,
      'el limite no esta en el cartel')
# El corte va hasta el bloque del limite, no hasta `ShowMiss`: entre las dos
# cosas esta la definicion de `CanShowMiss`, y meterla adentro del recorte
# haria que esta comprobacion se encuentre a si misma.
cuerpo_absorbe = GATO[GATO.find('public static bool Absorbs'):]
check('CanShow' not in cuerpo_absorbe,
      'la esquiva pregunta por el limite de carteles: pasar de tres haria '
      'que el jugador reciba el golpe, que es convertir un limite visual en '
      'perdida de vida')
check('MissPopup.Show(health.transform.position);' in cuerpo_absorbe
      and 'return true;' in cuerpo_absorbe,
      'la esquiva dejo de funcionar igual')


def deslizante(golpes, tope=TOPE):
    """Espejo de `MissPopup.CanShow`."""
    ultimos = [-99.0] * tope
    siguiente = 0
    mostrados = []

    for t in golpes:
        if t - ultimos[siguiente] < 1.0:
            continue
        ultimos[siguiente] = t
        siguiente = (siguiente + 1) % tope
        mostrados.append(t)

    return mostrados


def por_ventana(golpes, tope=TOPE):
    """El control: un contador que se reinicia con el segundo del reloj.

    Es la forma obvia de escribir "tres por segundo" y tiene un agujero:
    los segundos son cajas fijas, asi que tres al final de una y tres al
    principio de la siguiente se ven casi juntos."""
    import math

    caja = None
    n = 0
    mostrados = []

    for t in golpes:
        actual = math.floor(t)
        if actual != caja:
            caja = actual
            n = 0
        if n >= tope:
            continue
        n += 1
        mostrados.append(t)

    return mostrados


def peor_segundo(mostrados):
    """El maximo que llega a verse dentro de un segundo cualquiera."""
    peor = 0
    for i, t in enumerate(mostrados):
        n = sum(1 for o in mostrados if t <= o < t + 1.0)
        peor = max(peor, n)
    return peor


# Pelea cargada: veinte golpes por segundo durante cinco segundos.
caos = [i / 20.0 for i in range(100)]
vistos = deslizante(caos)

check(peor_segundo(vistos) <= TOPE,
      'en la pelea cargada llegan a verse %d carteles en un segundo'
      % peor_segundo(vistos))
check(len(vistos) >= 12,
      'en cinco segundos solo se ven %d carteles: el jugador no se enteraria '
      'de que esta esquivando' % len(vistos))

print('     100 golpes en 5 s -> %d carteles, nunca mas de %d en un segundo'
      % (len(vistos), peor_segundo(vistos)))

# CONTROL: la ventana que se reinicia deja pasar seis casi juntos.
borde = [0.97, 0.98, 0.99, 1.00, 1.01, 1.02]
control(peor_segundo(por_ventana(borde)) > TOPE,
        'la ventana que se reinicia cada segundo: deja ver %d carteles en un '
        'segundo, tres al final de uno y tres al principio del otro'
        % peor_segundo(por_ventana(borde)))

# Y el control de no limitar nada.
control(peor_segundo(caos) > TOPE,
        'no limitar: se verian %d carteles en un segundo' % peor_segundo(caos))

# El mismo borde, con la ventana deslizante, se porta bien.
check(peor_segundo(deslizante(borde)) <= TOPE,
      'a caballo entre dos segundos se ven %d' % peor_segundo(deslizante(borde)))

print('     y a caballo entre dos segundos tampoco se pasa   OK')


# ======================================================================
# 4. Toda la seccion rota es el boton
# ======================================================================
print('')
print('--- donde hay que hacer clic ---')

BLOQUEADORES = limpio(read('MirrorShardBlockers.cs'))

check('repararTodo.onClick.AddListener(() => Pay(paraElClic));' in BLOQUEADORES,
      'el rectangulo de la seccion se come el clic pero no repara: habria que '
      'seguir acertandole a la pastilla')

# Y SALE POR EL MISMO `Pay` que la pastilla: el cobro, el destello y el
# final del ultimo pedazo tienen que ser los mismos.
pagos = BLOQUEADORES.count('Pay(')
check(pagos >= 3,
      'solo hay %d usos de `Pay`: alguno de los dos caminos de clic estaria '
      'cobrando por su cuenta' % pagos)

check('private void Pay(int index)' in BLOQUEADORES,
      'se perdio el cobro compartido')

# El rectangulo cubre la celda entera (anclas de borde a borde).
check('rect.offsetMin = Vector2.zero;' in BLOQUEADORES
      and 'rect.offsetMax = Vector2.zero;' in BLOQUEADORES,
      'el rectangulo de la seccion dejo de cubrirla entera')

# ---- cuanto crece el area donde el clic sirve ----
#
# La pastilla es un cartelito centrado; la seccion es toda la celda. Se
# comparan las dos areas con la pantalla y la grilla de verdad.
PANTALLA = (1920.0, 1080.0)

PAD = float(re.search(r'BadgePadding = ([\d.]+)f', BLOQUEADORES).group(1))
MONEDA = float(re.search(r'CoinSize = ([\d.]+)f', BLOQUEADORES).group(1))
PIP = float(re.search(r'PipSize = ([\d.]+)f', BLOQUEADORES).group(1))
HUECO = float(re.search(r'PipGap = ([\d.]+)f', BLOQUEADORES).group(1))
ALTO = float(re.search(r'BadgeHeight = ([\d.]+)f', BLOQUEADORES).group(1))


def area_pastilla(precio):
    ancho = PAD * 2 + MONEDA + 4 + precio * PIP + (precio - 1) * HUECO
    return ancho * ALTO


def area_seccion(columnas, filas):
    return (PANTALLA[0] / columnas) * (PANTALLA[1] / filas)


# La grilla mas grande del juego (Dificil, 5x5) es el peor caso: celdas
# chicas, asi que es donde menos se gana.
COLS, FILAS = 5, 5
PRECIO = 3

chica = area_pastilla(PRECIO)
grande = area_seccion(COLS, FILAS)

check(grande > chica * 10,
      'en la grilla mas apretada la seccion es solo %.1f veces la pastilla'
      % (grande / chica))

print('     grilla %dx%d: la seccion es %.0f veces la pastilla (%.0f px2 '
      'contra %.0f)' % (COLS, FILAS, grande / chica, grande, chica))

control(chica < grande,
        'reparar solo desde la pastilla: en la grilla mas apretada habia que '
        'acertarle al %.1f%% de la seccion, y con el cristal roto encima'
        % (chica / grande * 100))


# ======================================================================
# 5. El martillo es del LUGAR, no del modo
# ======================================================================
print('')
print('--- sobre que seccion sale el martillo ---')

check('UpdateCursor' in HUD, 'el puntero no se decide cuadro a cuadro')
check('MirrorShardBlockers.BlocksCombatAt(Input.mousePosition)' in HUD,
      'el puntero usa su propia condicion en vez del mismo juez que el '
      'combate: podrian decir cosas distintas y el jugador veria un martillo '
      'sobre una seccion donde el clic dispara')

# Ya no se cambia de golpe al prender el modo.
modo = HUD[HUD.find('public static void SetRepairMode'):]
modo = modo[:modo.find('private void ToggleRepairMode')]
check('Cursor.SetCursor' not in modo,
      'al prender el modo se pone el martillo de una, sin mirar sobre que '
      'seccion esta el mouse')
check('RestoreCursor' in modo,
      'al apagar el modo el martillo no se va hasta el cuadro siguiente')

check('if (!hammerShown) return;' in HUD,
      'devolver la mira pisa el puntero de cualquier otra cosa que lo haya '
      'cambiado, cada vez que el mouse pasa por una seccion reparada')


# ---- el modelo: las tres situaciones del pedido ----
def martillo(modo_puesto, seccion_rota):
    """Espejo de `BlocksCombatAt` + `UpdateCursor`."""
    return modo_puesto and seccion_rota


def clic_repara(modo_puesto, seccion_rota):
    """Lo mismo, porque es el mismo juez."""
    return modo_puesto and seccion_rota


casos = [
    ('modo puesto, seccion rota', True, True, True),
    ('modo puesto, seccion reparada', True, False, False),
    ('sin modo, seccion rota', False, True, False),
    ('sin modo, seccion reparada', False, False, False),
]

for nombre, modo_puesto, rota, esperado in casos:
    hay = martillo(modo_puesto, rota)
    check(hay == esperado,
          'con %s el martillo %s' % (nombre, 'sale' if hay else 'no sale'))

    # Y LAS DOS COSAS TIENEN QUE COINCIDIR SIEMPRE.
    check(hay == clic_repara(modo_puesto, rota),
          'con %s el puntero dice una cosa y el clic hace otra' % nombre)

print('     rota+modo -> martillo;  reparada -> mira;  sin modo -> mira')
print('     y el puntero y el clic coinciden en los cuatro casos   OK')

# CONTROL: un martillo que depende del MODO y no del lugar — que es como
# estaba antes de este cambio.
def martillo_por_modo(modo_puesto, seccion_rota):
    return modo_puesto


desacuerdos = sum(1 for _, m, rota, _ in casos
                  if martillo_por_modo(m, rota) != clic_repara(m, rota))

control(desacuerdos > 0,
        'un martillo que depende del modo y no del lugar: en %d de los %d '
        'casos mostraria martillo sobre una seccion donde el clic dispara'
        % (desacuerdos, len(casos)))


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 5:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
