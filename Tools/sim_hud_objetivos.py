# -*- coding: utf-8 -*-
"""
Verifica donde queda el panel de objetivos en pantalla.

====================== EL BUG ======================

Estaba anclado arriba a la derecha, donde ya viven el reloj, la fila de
habilidades y la ventana de maldiciones. Quedaba DEBAJO de todos ellos —
tapado justo al desplegarse, que es el unico momento en que sirve.

Lo que se comprueba:

  1. Esta centrado en vertical.
  2. SIGUE centrado al desplegarse (el pivote va al medio del costado; con
     el pivote arriba, lo centrado dura hasta el primer clic).
  3. No se mete en las bandas de pantalla que ya estan ocupadas.

Con un CONTROL por cada cosa, que tiene que fallar.
"""

import io
import os
import re

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SCRIPTS = os.path.join(RAIZ, 'Assets', 'Scripts')

fallas = []


def leer(nombre):
    with io.open(os.path.join(SCRIPTS, nombre), encoding='utf-8') as f:
        return f.read()


def sin_comentarios(fuente):
    fuente = re.sub(r'/\*.*?\*/', '', fuente, flags=re.S)
    return re.sub(r'//.*', '', fuente)


def exigir(ok, mensaje):
    if not ok:
        fallas.append(mensaje)
    return ok


def control(ok, mensaje):
    if ok:
        fallas.append('CONTROL QUE NO FALLO: ' + mensaje)


panel = sin_comentarios(leer('LevelObjectivesPanel.cs'))


# ============================================================
# Lo que dice el codigo
# ============================================================

print('--- el anclaje ---')

m = re.search(
    r'rect\.anchorMin = new Vector2\(([\d.]+)f, ([\d.]+)f\);\s*'
    r'rect\.anchorMax = new Vector2\(([\d.]+)f, ([\d.]+)f\);\s*'
    r'rect\.pivot = new Vector2\(([\d.]+)f, ([\d.]+)f\);\s*'
    r'rect\.anchoredPosition = new Vector2\((-?[\d.]+)f, (-?[\d.]+)f\);',
    panel)

exigir(m is not None, 'no se encontro el anclaje del panel')

if not m:
    print('FALLAS: no se pudo leer el anclaje')
    raise SystemExit(1)

anchor = (float(m.group(1)), float(m.group(2)))
pivot = (float(m.group(5)), float(m.group(6)))
offset = (float(m.group(7)), float(m.group(8)))

print('   ancla %s | pivote %s | corrimiento %s' % (anchor, pivot, offset))

exigir(abs(anchor[1] - 0.5) < 1e-6,
       'tendria que estar anclado a media altura, esta en %.2f' % anchor[1])
exigir(abs(anchor[0] - 1.0) < 1e-6,
       'tendria que seguir pegado a la derecha, esta en %.2f' % anchor[0])
exigir(abs(offset[1]) < 1e-6,
       'centrado quiere decir sin corrimiento vertical, tiene %.1f' % offset[1])


# ============================================================
# Que SIGA centrado al desplegarse
# ============================================================

print('--- plegado y desplegado ---')

ALTO_PANTALLA = 720.0


def medidas():
    """Las dos alturas que toma el panel, leidas del propio codigo."""
    fila = float(re.search(r'RowHeight = ([\d.]+)f', panel).group(1))
    pad = float(re.search(r'Padding = ([\d.]+)f', panel).group(1))

    plegado = fila + 8.0
    desplegado = fila + 6.0 + fila * 5.0 + pad

    return plegado, desplegado


plegado, desplegado = medidas()
print('   alto plegado %.0f px, desplegado %.0f px' % (plegado, desplegado))


def centro_en_pantalla(alto, pivot_y, anchor_y, offset_y):
    """A que altura queda el CENTRO del panel, en pixeles desde el medio de
    la pantalla. Cero es perfectamente centrado."""
    # el borde superior del panel, relativo al punto de anclaje
    arriba = anchor_y * ALTO_PANTALLA - ALTO_PANTALLA / 2.0 + offset_y + pivot_y * alto

    return arriba - alto / 2.0


desvio_plegado = centro_en_pantalla(plegado, pivot[1], anchor[1], offset[1])
desvio_desplegado = centro_en_pantalla(desplegado, pivot[1], anchor[1], offset[1])

exigir(abs(desvio_plegado) < 1.0,
       'plegado tendria que quedar centrado, esta a %.0f px del medio'
       % desvio_plegado)
exigir(abs(desvio_desplegado) < 1.0,
       'desplegado TAMBIEN tendria que quedar centrado, esta a %.0f px del medio'
       % desvio_desplegado)

print('   centro plegado %.0f px | desplegado %.0f px (0 = centrado)'
      % (desvio_plegado, desvio_desplegado))

# CONTROL: el pivote arriba. Plegado parece centrado y al desplegarse se cae.
desvio_mal = centro_en_pantalla(desplegado, 1.0, 0.5, 0.0)
control(abs(desvio_mal) < 1.0,
        'con el pivote arriba deberia descentrarse al desplegarse, dio %.0f px'
        % desvio_mal)
print('   control ok: con el pivote arriba, desplegado se cae %.0f px' % desvio_mal)

# CONTROL: el anclaje viejo, arriba del todo.
desvio_viejo = centro_en_pantalla(plegado, 1.0, 1.0, -14.0)
control(abs(desvio_viejo) < 1.0,
        'el anclaje viejo deberia estar lejos del medio, dio %.0f px' % desvio_viejo)
print('   control ok: el anclaje viejo quedaba %.0f px arriba del medio'
      % desvio_viejo)


# ============================================================
# Que no choque con lo que ya ocupa la pantalla
# ============================================================

print('--- no se mete donde ya hay algo ---')

# Las bandas ocupadas, en fraccion de alto desde abajo.
OCUPADO = {
    'reloj y habilidades (arriba)': (0.82, 1.0),
    'minimapa y barras (abajo)': (0.0, 0.18),
}

arriba_panel = 0.5 + (desplegado / 2.0) / ALTO_PANTALLA
abajo_panel = 0.5 - (desplegado / 2.0) / ALTO_PANTALLA

for nombre, (lo, hi) in OCUPADO.items():
    choca = not (arriba_panel <= lo or abajo_panel >= hi)
    exigir(not choca,
           'desplegado se mete en la banda de %s (%.2f-%.2f vs %.2f-%.2f)'
           % (nombre, abajo_panel, arriba_panel, lo, hi))

print('   desplegado ocupa %.2f-%.2f del alto; las bandas tomadas son %s'
      % (abajo_panel, arriba_panel,
         ' y '.join('%.2f-%.2f' % v for v in OCUPADO.values())))

# CONTROL: el panel viejo, arrancando desde el borde de arriba.
arriba_viejo = 1.0 - 14.0 / ALTO_PANTALLA
abajo_viejo = arriba_viejo - desplegado / ALTO_PANTALLA
lo, hi = OCUPADO['reloj y habilidades (arriba)']
control(arriba_viejo <= lo or abajo_viejo >= hi,
        'el panel viejo deberia chocar con el reloj y las habilidades')
print('   control ok: el viejo ocupaba %.2f-%.2f, justo encima del reloj'
      % (abajo_viejo, arriba_viejo))


# ============================================================

print('')
if fallas:
    print('FALLAS (%d):' % len(fallas))
    for f in fallas:
        print('  - ' + f)
    raise SystemExit(1)

print('TODO BIEN: el panel de objetivos queda centrado y libre')
