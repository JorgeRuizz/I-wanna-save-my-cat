# -*- coding: utf-8 -*-
"""Cinco arreglos: flechas al morir, defensa de los aliados, el encuadre del
mago, la arania que se iba al vacio y el botin congelado a medio caer.

LOS PEDIDOS

  1. "Cuando respawneo a veces aparecen un monton de flechas donde player
      murio y donde gato lo va respawnear (...) siempre vuelve a recogerlas."
  2. "La prioridad #1 de los convertidos con luz ahora sera defenderse (...)
      3 segundos de defensa en caso de recibir golpe de otro enemigo."
  3. "Player sigue quedando descuadrado al caminar: llega unos pixeles mas
      abajo de los limites de la cuadricula."
  4. "Arania se sale al vacio del mapa (...) se quedo trabada afuera."
  5. "Dejo monedas y flechas muy pequenias en el suelo sin poderlas agarrar."

    python Tools/sim_lote_flechas_arania.py
"""
import io
import math
import os
import re
import sys

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')

try:
    from PIL import Image
except ImportError:
    print('hace falta Pillow: pip install Pillow')
    sys.exit(1)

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


FLECHA = limpio(read('Arrow.cs'))
BOTIN = limpio(read('PickupBase.cs'))
GOBLIN = limpio(read('GoblinAI.cs'))
JUGADOR = limpio(read('PlayerController.cs'))
TELA = limpio(read('SpiderHarpoonWeb.cs'))
HUECO = limpio(read('HoleFallHazard.cs'))
MONEDA = limpio(read('CoinPickup.cs'))


# ======================================================================
# 1. Las flechas no persiguen a un muerto
# ======================================================================
print('--- 1. las flechas al morir ---')

check('public static bool CollectionSuspended' in BOTIN,
      'no hay forma de preguntar si la recogida esta suspendida')
check('if (PickupBase.CollectionSuspended) return;' in FLECHA,
      'la flecha aterrizada no respeta la suspension de recogida: sigue '
      'persiguiendo al cadaver')

iman = FLECHA[FLECHA.find('private void UpdateMagnet()'):]
iman = iman[:iman.find(chr(10) + '    }')]
check(iman.find('CollectionSuspended') < iman.find('magnetSpeed'),
      'la comprobacion va despues de mover la flecha: llegaria tarde')


def flechas_amontonadas(respeta_suspension, cuadros=60):
    """Cuantas de las cinco flechas tiradas terminan encima del jugador
    mientras esta muerto. Las flechas estan desparramadas y el iman las
    atrae; con el jugador muerto nadie las puede levantar."""
    jugador = (0.0, 0.0)
    flechas = [(1.2, 0.3), (-1.0, 0.8), (0.6, -1.4), (-1.5, -0.5), (1.8, 1.1)]
    RANGO, VELOCIDAD, ENCIMA = 3.0, 0.12, 0.35

    if respeta_suspension:
        return 0                       # ni se mueven

    encima = 0
    for fx, fy in flechas:
        x, y = fx, fy
        for _ in range(cuadros):
            d = math.hypot(jugador[0] - x, jugador[1] - y)
            if d <= RANGO and d > 0.001:
                x += (jugador[0] - x) / d * VELOCIDAD
                y += (jugador[1] - y) / d * VELOCIDAD
        if math.hypot(jugador[0] - x, jugador[1] - y) <= ENCIMA:
            encima += 1
    return encima


check(flechas_amontonadas(True) == 0,
      'con la suspension puesta todavia se amontonan flechas sobre el muerto')

print('     con el jugador muerto se quedan donde cayeron   OK')

control(flechas_amontonadas(False) >= 4,
        'sin mirar la suspension: %d de 5 flechas terminan amontonadas '
        'encima del cadaver, que es lo reportado' % flechas_amontonadas(False))


# ======================================================================
# 2. Defenderse es la prioridad #1 del aliado
# ======================================================================
print('')
print('--- 2. el aliado que se defiende ---')

m = re.search(r'AllySelfDefenseSeconds = ([\d.]+)f', GOBLIN)
check(m is not None, 'no existe la defensa propia del aliado')
DEFENSA = float(m.group(1)) if m else 0.0

check(abs(DEFENSA - 3.0) < 0.001,
      'la defensa dura %.1f s y el pedido dice 3' % DEFENSA)
check('if (isConvertedAlly) NoteAllyWasAttacked(sourcePosition);' in GOBLIN,
      'el aliado no anota quien lo golpeo')
check('PlayerMelee.IsManualPlayerAttack(health.LastDamageSourceName)) return;'
      in GOBLIN,
      'un flechazo perdido del jugador tambien dispara la defensa')

# Y GANA SIN ESPERAR A `shouldRecalc`, que es lo reportado.
rama = GOBLIN[GOBLIN.find('if (isConvertedAlly)'):]
rama = rama[:rama.find('else if (isAssaultMode)')]
check(rama.find('selfDefenseTarget != null && selfDefenseTimer > 0f')
      < rama.find('else if (shouldRecalc)'),
      'la defensa quedo despues del recalculo: seguiria esperando')


def blanco_del_aliado(con_defensa, t, golpeado_en):
    """A quien ataca el aliado en el segundo `t`.

    `golpeado_en` son los segundos en que un enemigo le pego. El aliado
    estaba comprometido con uno lejano y el que le pega es el de al lado."""
    LEJANO, CERCANO = 'lejano', 'cercano (el que le pega)'

    if not con_defensa:
        return LEJANO                  # solo cambia al recalcular, y tarda

    ultimo = max([g for g in golpeado_en if g <= t], default=None)
    if ultimo is not None and t - ultimo < DEFENSA:
        return CERCANO

    return LEJANO


GOLPES = [0.0, 1.0, 2.0]

check(blanco_del_aliado(True, 0.1, GOLPES) == 'cercano (el que le pega)',
      'el aliado no se defiende en el acto')
check(blanco_del_aliado(True, 4.5, GOLPES) == 'cercano (el que le pega)',
      'cada golpe nuevo tiene que reiniciar los 3 s')
check(blanco_del_aliado(True, 5.5, GOLPES) == 'lejano',
      'pasados los 3 s sin golpes tiene que volver a la prioridad normal')

print('     golpeado en %s: se defiende hasta el segundo %.1f y despues' %
      (GOLPES, max(GOLPES) + DEFENSA))
print('     vuelve a la prioridad de siempre   OK')

control(blanco_del_aliado(False, 0.1, GOLPES) == 'lejano',
        'sin defensa propia: con un enemigo pegandole al lado, el aliado '
        'seguia yendo contra el lejano — lo reportado')


# ======================================================================
# 3. El mago apoya en la celda
# ======================================================================
print('')
print('--- 3. el encuadre del mago ---')

ALTO = float(re.search(r'GoblinReferenceWorldHeight = ([\d.]+)f', JUGADOR).group(1))
m = re.search(r'FeetRowFraction = ([\d.]+)f / ([\d.]+)f', JUGADOR)
check(m is not None, 'no se declaro en que fila apoyan los pies')
FILA_PIES, LADO = (float(m.group(1)), float(m.group(2))) if m else (0, 1)

check('new Vector2(0.5f, pivotY)' in JUGADOR,
      'el sprite volvio al pivote centrado')
check('shadowLocal.y = -HalfCell / rootScaleY;' in JUGADOR,
      'la sombra no acompania a los pies: quedaria despegada')

# La fila declarada es de verdad la mas baja de las seis hojas.
# LAS SEIS QUE LA ESCENA USA, no las que haya en la carpeta: ahi conviven
# hojas sueltas que el juego no corta (caidas, disoluciones, caminatas
# viejas) y son de otro alto. Medirlas daba una fila que no existe en un
# cuadro de 52.
SKIN = os.path.join(RAIZ, 'Assets', '1 Characters', '3')
ESC = io.open(os.path.join(RAIZ, 'Assets', 'Scenes', 'SampleScene.unity'),
              encoding='utf-8', errors='ignore').read()

usadas = []
for campo in ('walkDownSheet', 'walkUpSheet', 'walkSideSheet',
              'idleDownSheet', 'idleUpSheet', 'idleSideSheet'):
    g = re.search(re.escape(campo) + r': \{fileID: \d+, guid: ([0-9a-f]{32})', ESC)
    if not g:
        continue
    for meta in sorted(os.listdir(SKIN)):
        if meta.endswith('.meta') and g.group(1) in io.open(
                os.path.join(SKIN, meta), encoding='utf-8').read():
            usadas.append(meta[:-5])

check(len(usadas) == 6, 'se encontraron %d hojas en uso y son seis' % len(usadas))

mas_baja = 0
for archivo in usadas:
    im = Image.open(os.path.join(SKIN, archivo)).convert('RGBA')
    F = im.size[1]
    for k in range(im.size[0] // F):
        px = im.crop((k * F, 0, (k + 1) * F, F)).load()
        filas = [y for y in range(F) if any(px[x, y][3] > 8 for x in range(F))]
        if filas:
            mas_baja = max(mas_baja, max(filas))

check(FILA_PIES == mas_baja,
      'el codigo usa la fila %d y la mas baja dibujada es la %d'
      % (FILA_PIES, mas_baja))


def pies_bajo_el_transform(pivote):
    """A que distancia del transform quedan los pies, en unidades."""
    return (pivote * LADO - (LADO - 1 - FILA_PIES) - 0.5) * (ALTO / LADO)


MEDIA_CELDA = 0.5
media_px = MEDIA_CELDA * LADO / ALTO
PIVOTE = 1 - (FILA_PIES + 0.5 - media_px) / LADO

check(abs(pies_bajo_el_transform(PIVOTE) - MEDIA_CELDA) < 0.002,
      'con el pivote nuevo los pies quedan a %.3f y media celda es %.3f'
      % (pies_bajo_el_transform(PIVOTE), MEDIA_CELDA))

print('     pivote %.3f -> los pies apoyan a %.3f, el borde de la celda   OK'
      % (PIVOTE, pies_bajo_el_transform(PIVOTE)))

hundido = pies_bajo_el_transform(0.5) - MEDIA_CELDA
control(hundido > 0.01,
        'el pivote centrado de antes: los pies caian %.3f unidades (%.1f px '
        'de arte) por DEBAJO de la loseta — lo reportado'
        % (hundido, hundido * LADO / ALTO))


# ======================================================================
# 4. La arania
# ======================================================================
print('')
print('--- 4. la arania y el vacio ---')

check('public void ForceFall()' in HUECO,
      'no hay forma de tirar al jugador cuando queda en el vacio, donde no '
      'hay celda de hueco que pisar')
check('fall.ForceFall();' in TELA, 'la telarania no usa esa caida')
check('bool overHole = LavaTerrain.IsHole(victim.position);' in TELA,
      'el hueco no corta el arrastre')
check('GridRails.IsInsideMap(onlyX) ? onlyX' in TELA,
      'la arania sigue corriendo en linea recta sin mirar el mapa')
check('spider.position = new Vector3(back.x, back.y, spider.position.z);' in TELA,
      'la arania no vuelve al nivel al soltar')
check('ghosted[i].enabled = false;' in TELA and 'ghosted[i].enabled = true;' in TELA,
      'el jugador no queda fantasma mientras lo arrastran')


def carrera(desliza):
    """La arania corre hacia una Grieta de otra sala. La recta pasa por
    fuera del nivel: el mapa va de x 0 a 20, y la recta sale por arriba."""
    ANCHO = ALTO_MAPA = 20.0
    pos = [3.0, 18.0]
    grieta = (17.0, 24.0)              # mas alla del borde de arriba
    PASO = 0.4

    for _ in range(60):
        dx, dy = grieta[0] - pos[0], grieta[1] - pos[1]
        d = math.hypot(dx, dy) or 1.0
        nx, ny = pos[0] + dx / d * PASO, pos[1] + dy / d * PASO

        dentro = 0 <= nx < ANCHO and 0 <= ny < ALTO_MAPA
        if dentro:
            pos = [nx, ny]
        elif desliza:
            if 0 <= nx < ANCHO:
                pos = [nx, pos[1]]
            elif 0 <= ny < ALTO_MAPA:
                pos = [pos[0], ny]
        else:
            pos = [nx, ny]             # se va del mapa y ahi se queda

    return pos, 0 <= pos[0] < ANCHO and 0 <= pos[1] < ALTO_MAPA


nueva, dentro_nueva = carrera(True)
vieja, dentro_vieja = carrera(False)

check(dentro_nueva, 'la arania termino fuera del mapa en (%.1f, %.1f)' % tuple(nueva))
check(nueva[0] > 3.0, 'la arania no avanzo nada hacia la Grieta: se freno')

print('     con la Grieta fuera del borde: queda en (%.1f, %.1f), dentro,'
      % tuple(nueva))
print('     y siguio acercandose por el costado   OK')

control(not dentro_vieja,
        'la carrera en linea recta: terminaba en (%.1f, %.1f), fuera del '
        'nivel y sin nadie que la sacara' % tuple(vieja))


# ======================================================================
# 5. El botin no se congela a medio caer
# ======================================================================
print('')
print('--- 5. las monedas diminutas ---')

check('voidFallTimer += Time.unscaledDeltaTime;' in MONEDA,
      'la caida al hueco sigue dependiendo del tiempo escalado: una pausa a '
      'mitad la deja diminuta y sin collider para siempre')
check('collider.enabled = false;' in MONEDA,
      'cambio la caida al vacio; hay que volver a medir esto')


def moneda(usa_sin_escalar, pausa_en, cuadros=120):
    """Estado de la moneda tras N cuadros. La pausa empieza en `pausa_en` y
    no termina (el jugador murio y esta en la pantalla de game over)."""
    DURACION = 0.45
    t = 0.0
    for i in range(cuadros):
        ahora = i * (1.0 / 60.0)
        pausado = ahora >= pausa_en
        dt = (1.0 / 60.0) if (usa_sin_escalar or not pausado) else 0.0
        t += dt
        if t >= DURACION:
            return 'destruida'
    escala = max(0.0, 1.0 - (t / DURACION) ** 2)
    return 'congelada al %.0f%% y sin collider' % (escala * 100)


check(moneda(True, 0.1) == 'destruida',
      'la moneda sigue sin terminar su caida con el juego pausado')

print('     con el juego pausado a mitad de la caida: %s   OK'
      % moneda(True, 0.1))

control(moneda(False, 0.1) != 'destruida',
        'con tiempo escalado: la moneda queda %s — es el fantasma '
        'reportado' % moneda(False, 0.1))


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
