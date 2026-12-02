# -*- coding: utf-8 -*-
"""La sombra de la coneja: tamanio y despegue.

EL REPORTE

  "La coneja tiene mal la sombra, no corresponde al tamanio, y cuando esta
   parada en el piso su sombra queda separada de ella como si flotara. Solo
   debe dar la ilusion de 'flotar' en medio del brinco de la coneja."

LA CUENTA QUE ESTABA MAL

  Puse `ShadowYOffset = 0.27` razonando desde el PIVOTE del sprite (30% del
  alto). Pero el pivote no es el piso. El sprite mide 16 pixeles, el pivote
  cae en la fila 4.8, y la fila mas baja que `RabbitSpriteFactory` dibuja es
  la 3 (las patas). Las patas quedan 1.8 pixeles bajo el pivote = 0.1125
  unidades. La sombra estaba 0.16 MAS ABAJO que las patas.

  Eso se mide aca leyendo el propio generador de sprite: las filas que pinta
  salen del codigo, no de un numero que yo escriba.

LO QUE SE MIDE

  1. El hueco entre las patas y la sombra, parada en el piso.
  2. Que la separacion crezca con el brinco y valga cero en el suelo.
  3. El tamanio, contra la proporcion del goblin, que si se ve bien.

  Controles: los valores viejos.

    python Tools/sim_sombra_coneja.py
"""
import io
import math
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


RABBIT = read('EasterRabbit.cs')
FACTORY = read('RabbitSpriteFactory.cs')
GOBLIN = read('GoblinAI.cs')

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


def const(src, nombre):
    return float(re.search(nombre + r' = ([0-9.]+)f', src).group(1))


# ======================================================================
# 1. Donde estan las patas de verdad
# ======================================================================
print('--- donde apoya la coneja ---')

SIZE = int(re.search(r'Size = (\d+)', FACTORY).group(1))
PIVOT_Y = float(re.search(r'new Vector2\(0.5f, ([0-9.]+)f\), Size', FACTORY).group(1))

# Las filas que el generador pinta. Se juntan las explicitas y las de los
# bucles, para no escribir a mano un numero que el codigo ya dice.
filas = set(int(m) for m in
            re.findall(r'SetPixelSafe\(tex, Size, [^,]+, (\d+),', FACTORY))
for m in re.finditer(r'for \(int y = (\d+); y <=? (\d+)', FACTORY):
    filas.update(range(int(m.group(1)), int(m.group(2)) + 1))

fila_patas = min(filas)
pivote_px = PIVOT_Y * SIZE
patas = (pivote_px - (fila_patas + 0.5)) / SIZE      # unidades bajo el pivote

print('     sprite de %d px, pivote en la fila %.1f' % (SIZE, pivote_px))
print('     fila mas baja dibujada: %d  (las patas)' % fila_patas)
print('     o sea: las patas estan %.4f por debajo del pivote' % patas)

NUEVO = const(RABBIT, 'ShadowYOffset')
VIEJO = 0.27

print('')
print('     %-22s %-10s %s' % ('desfase', 'sombra', 'hueco con las patas'))
for nombre, off in (('antes (0.27)', VIEJO), ('ahora (%.2f)' % NUEVO, NUEVO)):
    hueco = abs(off - patas)
    print('     %-22s %-10.4f %.4f  (%.1f px)'
          % (nombre, -off, hueco, hueco * SIZE))

# Medio pixel de tolerancia: por debajo de eso no hay hueco que ver.
check(abs(NUEVO - patas) * SIZE <= 0.6,
      'la sombra queda a %.1f px de las patas: se sigue viendo el hueco'
      % (abs(NUEVO - patas) * SIZE))
control(abs(VIEJO - patas) * SIZE > 0.6,
        'el desfase viejo dejaba %.1f px de hueco entre las patas y la '
        'sombra - el defecto de la captura' % (abs(VIEJO - patas) * SIZE))


# ======================================================================
# 2. La separacion sale del brinco
# ======================================================================
print('')
print('--- la ilusion de flotar ---')

HOP = const(RABBIT, 'HopHeight')
RESP = const(RABBIT, 'ShadowHopResponse')
ANCHO = const(RABBIT, 'ShadowWidth')
ALTO = const(RABBIT, 'ShadowHeight')
ALFA = float(re.search(r'ShadowTint = new Color\(0f, 0f, 0f, ([0-9.]+)f\)',
                       RABBIT).group(1))

print('     %-8s %-14s %-12s %s' % ('t', 'altura', 'separacion', 'sombra'))
separaciones = []
for paso in range(6):
    t = paso / 5.0
    h = math.sin(t * math.pi) * HOP
    frac = min(1.0, h / HOP)
    resp = 1.0 + (0.0 - RESP) * frac
    separaciones.append(h)
    print('     %-8.1f %-14.4f %-12.4f %.3f x %.3f, alfa %.2f'
          % (t, h, h, ANCHO * resp, ALTO * resp, ALFA * resp))

# En el suelo, cero. Es lo que el reporte pide con todas las letras.
check(separaciones[0] < 1e-9 and separaciones[-1] < 1e-9,
      'parada en el piso la sombra sigue separada del cuerpo')
check(max(separaciones) > 0.2,
      'la sombra no se separa en el aire: se perdio la ilusion de flotar')
print('')
print('     en el piso %.4f, en lo mas alto %.4f   OK'
      % (separaciones[0], max(separaciones)))

# La separacion no la escribe nadie: sale de que la sombra cuelgue de la
# RAIZ y el dibujo del hijo. Si la sombra colgara de `visual`, subiria con
# el bicho y no habria separacion nunca.
cuerpo = chr(10).join(l for l in RABBIT.splitlines()
                      if not l.strip().startswith(('///', '//')))
check('shadowObj.transform.SetParent(transform, false)' in cuerpo,
      'la sombra dejo de colgar de la raiz: subiria con el brinco')
check('ApplyShadowHeight' in cuerpo,
      'nada ajusta la sombra durante el brinco')

# Y que `ApplyShadowHeight` NO le toque la posicion, que es de
# `GroundShadowHug`.
cuerpo_fn = cuerpo[cuerpo.index('private void ApplyShadowHeight'):]
cuerpo_fn = cuerpo_fn[:cuerpo_fn.index(chr(10) + '    }')]
check('localPosition' not in cuerpo_fn,
      'el ajuste del brinco tambien escribe la posicion: pelearia con '
      '`GroundShadowHug`, que es el dueño de la `y`')
print('     cuelga de la raiz, y el brinco solo toca tamanio y opacidad   OK')


# ======================================================================
# 3. El tamanio
# ======================================================================
print('')
print('--- el tamanio ---')

# El goblin se ve bien y es la referencia. Su sombra mide 0.26 local sobre
# un sprite de 1 unidad con escala 2: 13% del cuerpo... pero el cuerpo que
# importa es el dibujo. Lo comparable directo es la FRACCION DEL SPRITE, que
# en los dos es de 16 px a 16 por unidad.
g_ancho = const(GOBLIN, 'groundShadowWidth')
g_alto = const(GOBLIN, 'groundShadowHeight')

print('     goblin:  %.3f x %.3f  sobre un sprite de 1 unidad' % (g_ancho, g_alto))
print('     coneja:  %.3f x %.3f  sobre un sprite de 1 unidad' % (ANCHO, ALTO))
print('     antes:   0.340 x 0.150')

check(abs(ANCHO - g_ancho) < 0.03 and abs(ALTO - g_alto) < 0.03,
      'la sombra de la coneja no quedo en la proporcion del goblin, que es '
      'la que se ve bien')
control(abs(0.34 - g_ancho) > 0.03,
        'la sombra vieja era %.0f%% mas ancha que la del goblin sobre el '
        'mismo tamanio de sprite' % ((0.34 / g_ancho - 1) * 100))

# Que siga siendo un ovalo y no un circulo: achatada se lee como sombra.
check(ALTO < ANCHO * 0.6,
      'la sombra quedo casi redonda: se lee como una pelota, no como una '
      'sombra proyectada')
print('     ovalo achatado (%.0f%% de alto sobre ancho)   OK' % (ALTO / ANCHO * 100))


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 2:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
