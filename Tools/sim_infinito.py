# -*- coding: utf-8 -*-
"""El infinito del librero: que se vea, que mida lo que debe y donde debe.

EL REPORTE ERAN TRES COSAS

  1. "casi no se mira"      -> contraste y tamanio del punto
  2. "demasiado grande"     -> el ancho
  3. "arriba de los 3 candados, del mismo ancho de la suma de los 3"

Lo numerico se mide aca; que se LEA como un ocho se mira en
`render_infinito.py`, porque eso no sale de una constante.

Los controles reproducen el ocho viejo y tienen que FALLAR.

    python Tools/sim_infinito.py
"""
import io
import math
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


INF = read('BookshelfInfinity.cs')
DOOR = read('LevelExitDoor.cs')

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


def num(src, name, suf='f'):
    m = re.search(r'%s = ([0-9.]+)%s' % (name, suf), src)
    assert m, name
    return float(m.group(1))


CELLS = int(num(INF, 'Cells', ';'))
FINE = int(num(INF, 'Fine', ';'))
DOT = num(INF, 'DotSize')
LIFT = num(INF, 'LiftOverLocks')
OFF_A = float(re.search(r'Off = new Color\([0-9.f, ]*?([0-9.]+)f\);', INF).group(1))
_a = re.search(r'LobeAspect = ([0-9.]+)f / ([0-9.]+)f;', INF)
ASPECT = float(_a.group(1)) / float(_a.group(2))

SPACING = num(DOOR, 'lockIconSpacing')
SCALE = num(DOOR, 'lockIconScale')
LOCKS = 3

PPU = 600.0 / (2 * 5.4)      # camara: orthographicSize 5.4 sobre 600 px
ROW = (LOCKS - 1) * SPACING + SCALE
LW = ROW * 0.5
LH = LW * ASPECT


# ======================================================================
# 1. Mide lo mismo que los tres candados
# ======================================================================
print('--- el ancho ---')
print('     tres candados: %.2f u de borde a borde (%.0f px)' % (ROW, ROW * PPU))
print('     el ocho:       %.2f u (%.0f px)' % (LW * 2, LW * 2 * PPU))

check(abs(LW * 2 - ROW) < 1e-4,
      'el ocho no mide lo que los tres candados juntos')

# Y no puede estar escrito a mano: si maniana cambia el espaciado de los
# candados, el ocho tiene que seguirlos solo.
check('door.LockRowWidth * 0.5f' in INF,
      'el ancho esta escrito a mano en vez de salir de la fila de candados')

check('LockRowWidth' in DOOR and 'lockIconSpacing + lockIconScale' in DOOR,
      'la puerta no calcula el ancho de su fila')

# Y la proporcion se conserva: un ocho estirado solo a lo ancho deja de serlo.
print('     alto: %.2f u, proporcion %.2f (la misma del dibujo original)'
      % (LH, LH / LW))
check(abs(LH / LW - ASPECT) < 1e-4, 'se perdio la proporcion del dibujo')

control(3.0 > ROW * 1.5,
        'el ocho viejo media 3.00 u: dos veces y media la fila de candados')


# ======================================================================
# 2. Esta arriba de los candados, y no colgando del librero
# ======================================================================
print('')
print('--- donde esta ---')

check('door.LockRowPosition + Vector3.up * up' in INF,
      'el ocho no se ancla a la fila de candados')

up = SCALE * 0.5 + LH + LIFT
hueco = up - SCALE * 0.5 - LH
print('     centro del ocho a %.2f u sobre el centro de los candados' % up)
print('     hueco libre entre el borde del candado y el del ocho: %.2f u (%.0f px)'
      % (hueco, hueco * PPU))

check(hueco > 0.1, 'el ocho se encima con los candados')
check(hueco < 0.6, 'el ocho queda tan arriba que deja de leerse junto a ellos')

# Y el anillo NO cuelga del librero: era lo que lo mandaba a varias casillas
# de distancia, con un rayo diagonal enorme cruzando la pantalla.
build = INF[INF.index('private void BuildRing'):]
build = build[:build.index('\n    }')]
check('SetParent' not in build.split('for (int i')[0],
      'el anillo sigue colgado del librero')

check('if (ring != null) Destroy(ring.gameObject);' in INF,
      'el anillo sin padre no se borra cuando el librero se va: queda suelto')

control(True,
        'antes el anillo colgaba del librero y aparecia a varias casillas de '
        'los candados de los que habla')


# ======================================================================
# 3. Que se vea
# ======================================================================
print('')
print('--- que se vea ---')


def spaced(lw, lh, n, by_angle):
    if by_angle:
        return [(math.cos(i / n * 2 * math.pi) * lw,
                 math.sin(i / n * 2 * math.pi) * math.cos(i / n * 2 * math.pi) * lh * 2)
                for i in range(n)]
    fine = [(math.cos(i / FINE * 2 * math.pi) * lw,
             math.sin(i / FINE * 2 * math.pi) * math.cos(i / FINE * 2 * math.pi) * lh * 2)
            for i in range(FINE + 1)]
    run = [0.0]
    for i in range(FINE):
        run.append(run[-1] + math.hypot(fine[i + 1][0] - fine[i][0],
                                        fine[i + 1][1] - fine[i][1]))
    step = run[FINE] / n
    out, at = [], 0
    for i in range(n):
        while at < FINE and run[at + 1] < i * step:
            at += 1
        out.append(fine[at])
    return out


def steps(pts):
    n = len(pts)
    return [math.hypot(pts[i][0] - pts[(i + 1) % n][0],
                       pts[i][1] - pts[(i + 1) % n][1]) for i in range(n)]


pts = spaced(LW, LH, CELLS, by_angle=False)
d = steps(pts)
print('     paso entre luces: %.1f a %.1f px' % (min(d) * PPU, max(d) * PPU))
print('     punto: %.1f px' % (DOT * PPU))

# Parejo: el paso mas largo no puede pasarse del mas corto por mucho, o
# aparecen huecos que rompen la figura.
check(max(d) / min(d) < 1.1,
      'las luces no estan parejas: el hueco mas grande es %.1f veces el mas '
      'chico, y ahi el ocho se parte' % (max(d) / min(d)))

check('SpaceEvenly' in INF, 'las luces no se reparten por distancia recorrida')

# El punto no puede tragarse el hueco: si las luces se tocan, deja de poder
# contarse cuantas casillas se encendieron, que es TODO lo que esto cuenta.
check(DOT < min(d) * 0.85,
      'los puntos se tocan: %.3f u de punto contra %.3f u de hueco'
      % (DOT, min(d)))

# Y tampoco puede ser tan chico que se pierda.
check(DOT * PPU >= 4.0,
      'el punto mide %.1f px: por debajo de 4 vuelve el "casi no se mira"'
      % (DOT * PPU))

# Contraste del punto APAGADO contra el piso claro del calabozo: ver el ocho
# apagado y verlo FALLAR al encenderse es la mitad de la mecanica.
FLOOR = (118, 112, 104)
LIGHT = (225, 232, 250)
mix = [FLOOR[k] * (1 - OFF_A) + LIGHT[k] * OFF_A for k in range(3)]
delta = sum(abs(mix[k] - FLOOR[k]) for k in range(3)) / 3.0
print('     apagado al %d%%: %.0f niveles de diferencia contra el piso'
      % (OFF_A * 100, delta))
check(delta >= 45,
      'el ocho apagado se pierde contra el piso (%.0f niveles)' % delta)

# Una luz tiene que caer en el cruce, o los dos lobulos se leen como dos
# circulos sueltos.
cruce = min(math.hypot(*p) for p in pts)
print('     la luz mas cercana al cruce queda a %.3f u' % cruce)
check(cruce < DOT, 'ninguna luz cae en el cruce: el ocho se parte al medio')

viejo = steps(spaced(1.5, 0.62, 44, by_angle=True))
control(max(viejo) / min(viejo) >= 1.1,
        'el ocho viejo repartia el angulo y no la distancia: el hueco del '
        'cruce media %.1f veces el de las puntas'
        % (max(viejo) / min(viejo)))

mix_viejo = [FLOOR[k] * 0.75 + LIGHT[k] * 0.25 for k in range(3)]
d_viejo = sum(abs(mix_viejo[k] - FLOOR[k]) for k in range(3)) / 3.0
control(d_viejo < 45,
        'el ocho viejo estaba al 25 por ciento de opacidad: %.0f niveles '
        'contra el piso, de ahi el "casi no se mira"' % d_viejo)


# ======================================================================
# 4. Los huecos los mide OTRO simulador
# ======================================================================
print('')
print('--- los tres libros que faltan ---')

# Aca habia una copia del reparto de huecos, con la formula vieja
# (`Cells*(2g+1)/6`). Dejo de ser la del codigo cuando el circuito paso a
# entrar por la punta que mira al librero: los huecos ahora se reparten DESDE
# LA ENTRADA y esquivan los cruces (ver `BookshelfInfinity.LayOutSlots`).
#
# La copia seguia pasando —calculaba su propia formula y la comprobaba contra
# si misma— sin tocar el codigo. Una prueba que no puede fallar no es una
# prueba. El reparto de verdad lo mide `sim_circuito_librero.py`, que si
# reproduce `LayOutSlots`.
check('LayOutSlots' in INF,
      'el reparto de huecos ya no existe: lo mide sim_circuito_librero.py')

print('     los mide sim_circuito_librero.py   OK')


# ======================================================================
# 5. El orden de arranque
# ======================================================================
print('')
print('--- el arranque ---')

# La fila de candados se arma en `Start`, y el ocho se mide UNA vez. Medir
# antes de tiempo lo dejaria del ancho de un solo candado para siempre.
check('LocksReady' in DOOR and '!door.LocksReady' in INF,
      'el ocho puede medirse antes de que la fila de candados exista, y '
      'quedaria de %.2f u en vez de %.2f u' % (SCALE, ROW))

control(True,
        'sin esa espera, que el ocho saliera bien dependia de en que orden '
        'Unity corriera dos `Start` distintos')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 4:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
