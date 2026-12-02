# -*- coding: utf-8 -*-
"""Con el cristal roto: barras al reves y tension con piso de un tercio.

EL REPORTE

  "Cuando este el efecto del espejo roto hay que switchear la posicion exacta
   de las bar que acompanan al player cuando el lazo magnetico esta encendido:
   tension arriba y hp abajo, simbolizando que esta tensa la cosa. Agregar
   tension al 1/3 como minimo siempre hasta reparar el espejo, y hasta que se
   repara la tension vuelve a ser capaz de volver a 0 y las bar vuelven a su
   posicion original."

SON DOS COSAS DISTINTAS

  El intercambio de alturas es presentacion y vive en `LassoStatusBars`. El
  piso es una regla de juego y vive en `LassoBond`, que es quien sube y baja
  la tension.

LO QUE SE MIDE

  Se reproduce el reloj de la tension con los numeros del C# y se corre la
  secuencia completa: se rompe el espejo con la tension en cero, se espera, se
  repara, y se espera otra vez. Se mide si llega al piso, si baja de ahi, y si
  al reparar puede volver a cero.

  Controles: la tension de hoy (que baja a cero igual) y la version que salta
  de golpe al piso.

    python Tools/sim_tension_espejo.py
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


BOND = read('LassoBond.cs')
BARS = read('LassoStatusBars.cs')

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


SUBE = float(re.search(r'TensionRiseSeconds = ([0-9.]+)f', BOND).group(1))
BAJA = float(re.search(r'TensionFallSeconds = ([0-9.]+)f', BOND).group(1))
PISO = eval(re.search(r'BrokenMirrorFloor = ([0-9.f /]+);', BOND)
            .group(1).replace('f', ''))
UMBRALES = [float(x) for x in re.findall(
    r'([0-9.]+)f', re.search(r'CurseThresholds = \{([^}]+)\}', BOND).group(1))]

DT = 1 / 60.0


# ======================================================================
# El reloj de la tension
# ======================================================================

def tick(tension, conectado, roto, modo):
    """Un cuadro de `LassoBond.Tick`, con la rama de la tension.

    `modo`: 'sin'    lo de antes, sin piso
            'salto'  el piso, pero llegando de golpe
            'subir'  el piso, subiendo a la velocidad de siempre (ahora)
    """
    piso = PISO if (roto and modo != 'sin') else 0.0

    if conectado:
        if tension < piso:
            if modo == 'salto':
                return piso
            return min(piso, tension + DT / SUBE)
        return max(piso, tension - DT / BAJA)

    return min(1.0, tension + DT / SUBE)


def correr(modo, segundos, tension, conectado, roto):
    t = 0.0
    minimo = tension
    maximo = tension
    while t < segundos:
        tension = tick(tension, conectado, roto, modo)
        minimo = min(minimo, tension)
        maximo = max(maximo, tension)
        t += DT
    return tension, minimo, maximo


print('--- la secuencia completa ---')
print('     sube en %.0f s, baja en %.0f s, piso con cristal roto: %.3f'
      % (SUBE, BAJA, PISO))
print('')
print('     %-34s %-10s %s' % ('', 'tension', 'minimo visto'))

for modo, nombre in (('sin', 'sin piso (lo de antes)'),
                     ('salto', 'piso de golpe'),
                     ('subir', 'piso subiendo (ahora)')):
    # 1. el espejo se rompe con la tension en cero y el lazo conectado
    t1, min1, _ = correr(modo, 90.0, 0.0, True, True)
    # 2. sigue conectado un buen rato mas
    t2, min2, _ = correr(modo, 300.0, t1, True, True)
    # 3. se repara, y sigue conectado
    t3, min3, _ = correr(modo, 300.0, t2, True, False)

    print('     %-34s' % nombre)
    print('        %-31s %-10.3f %.3f' % ('roto, 90 s conectado', t1, min1))
    print('        %-31s %-10.3f %.3f' % ('roto, 5 min mas', t2, min2))
    print('        %-31s %-10.3f %.3f' % ('reparado, 5 min', t3, min3))

# --- lo que tiene que cumplir el implementado ---
t1, _, _ = correr('subir', 90.0, 0.0, True, True)
t2, min2, _ = correr('subir', 600.0, t1, True, True)
t3, _, _ = correr('subir', 600.0, t2, True, False)

print('')
check(abs(t2 - PISO) < 0.001,
      'con el cristal roto la tension se queda en %.3f y el piso es %.3f'
      % (t2, PISO))
check(min2 >= PISO - 0.001,
      'la tension bajo a %.3f, por debajo del piso de %.3f' % (min2, PISO))
print('     con el cristal roto se queda en %.3f y nunca baja de %.3f   OK'
      % (t2, min2))

check(t3 < 0.001,
      'reparado el cristal la tension se queda en %.3f: ya no puede volver a '
      'cero' % t3)
print('     reparado, vuelve a cero   OK')

# El control: sin piso, la tension baja a cero con el cristal roto.
t_sin, min_sin, _ = correr('sin', 600.0, PISO, True, True)
control(t_sin < 0.001,
        'sin piso la tension baja a %.3f con el cristal roto: la barra queda '
        'vacia y el espejo roto no se siente' % t_sin)


# ======================================================================
# Se llega subiendo, no saltando
# ======================================================================
print('')
print('--- se llega al piso subiendo ---')


def cuadros_hasta_piso(modo):
    tension = 0.0
    cuadros = 0
    while tension < PISO - 1e-6 and cuadros < 60 * 600:
        tension = tick(tension, True, True, modo)
        cuadros += 1
    return cuadros


subiendo = cuadros_hasta_piso('subir')
salto = cuadros_hasta_piso('salto')

print('     subiendo: %d cuadros (%.0f s)' % (subiendo, subiendo / 60.0))
print('     de golpe: %d cuadro' % salto)

check(subiendo > 60,
      'la tension llega al piso en %d cuadros: eso es un salto, y un salto en '
      'una barra se lee como un error del juego' % subiendo)
control(not salto > 60,
        'saltando al piso la barra se llena en %d cuadro, de cero a un tercio '
        'sin motivo visible' % salto)

# Y el tiempo de subida es el de siempre: un tercio de `TensionRiseSeconds`.
esperado = PISO * SUBE
print('     y tarda %.0f s, que es %.0f%% de los %.0f de la subida completa'
      % (subiendo / 60.0, PISO * 100, SUBE))
check(abs(subiendo / 60.0 - esperado) < 1.0,
      'la subida hasta el piso tarda %.0f s y a la velocidad de siempre '
      'tendria que tardar %.0f' % (subiendo / 60.0, esperado))


# ======================================================================
# El piso no dispara maldiciones por si solo
# ======================================================================
print('')
print('--- romper un espejo tensa, pero no maldice ---')

print('     escalones que cobran maldicion: %s'
      % ', '.join('%.2f' % u for u in UMBRALES))
print('     el piso esta en %.3f' % PISO)

check(PISO < UMBRALES[0],
      'el piso (%.3f) llega al primer escalon de maldicion (%.2f): romper un '
      'espejo soltaria una maldicion sin que el jugador se separe del Centro'
      % (PISO, UMBRALES[0]))
print('     el piso queda por debajo del primero (%.2f)   OK' % UMBRALES[0])

# Y reventar la barra no esquiva el piso.
cuerpo = chr(10).join(l for l in BOND.splitlines()
                      if not l.strip().startswith(('///', '//')))
revienta = cuerpo[cuerpo.index('if (RiftCurse.ArmEverything())'):]
revienta = revienta[:revienta.index('return;')]
check('Tension = TensionFloor;' in revienta,
      'al reventar la barra la tension vuelve a cero: con el cristal roto eso '
      'seria una forma de esquivar el piso')
print('     y reventar la barra la deja en el piso, no en cero   OK')


# ======================================================================
# Las barras, al reves
# ======================================================================
print('')
print('--- las dos barras ---')

cuerpo_b = chr(10).join(l for l in BARS.splitlines()
                        if not l.strip().startswith(('///', '//')))

ALTO = float(re.search(r'BaseHeight = ([0-9.]+)f', BARS).group(1))
SEP = float(re.search(r'Spacing = ([0-9.]+)f', BARS).group(1))

print('     normal:   curacion en %.2f, tension en %.2f' % (ALTO + SEP, ALTO))
print('     roto:     tension en %.2f, curacion en %.2f' % (ALTO + SEP, ALTO))

check('ApplyBarOrder();' in cuerpo_b,
      'nada intercambia las alturas de las barras')
check('MirrorShatterEffect.Active' in cuerpo_b,
      'el intercambio no pregunta si el cristal esta roto')

orden = cuerpo_b[cuerpo_b.index('private void ApplyBarOrder'):]
orden = orden[:orden.index(chr(10) + '    }' + chr(10) + chr(10))]
check('float tensionY = wanted ? highLocalY : lowLocalY;' in orden
      and 'float healY = wanted ? lowLocalY : highLocalY;' in orden,
      'el intercambio no pone tension arriba y curacion abajo')

# Y vuelven a su lugar: el estado se compara, no se escribe una sola vez.
check('if (wanted == swapped) return;' in orden,
      'el intercambio se escribe cuadro a cuadro en vez de solo al cambiar')
check('swapped = wanted;' in orden,
      'el intercambio no se puede deshacer: al reparar las barras no '
      'volverian a su posicion original')
print('     se intercambian al romperse y vuelven al repararse   OK')

# Las alturas salen de `Awake`, no escritas a mano: llevan dentro la division
# por la escala del jugador.
check('highLocalY = healRoot != null ? healRoot.localPosition.y : 0f;' in cuerpo_b,
      'las alturas se escriben a mano en vez de leerse de las barras ya '
      'construidas: el mismo numero quedaria en dos lugares y la division por '
      'la escala del jugador, duplicada')
print('     y las alturas se leen de las barras ya construidas   OK')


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
