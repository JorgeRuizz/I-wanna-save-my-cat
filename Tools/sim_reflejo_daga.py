# -*- coding: utf-8 -*-
"""L3-09: el reflejo del espejo apuniala Y dispara, sin turnarse.

EL PEDIDO

  "Sombra enemiga generada por espejo tambien debe tener golpe por daga:
   cuando player esta dentro del rango activara un dagazo que no combinara
   cooldowns de flecha y daga; cada ataque es independiente y puede
   perfectamente la sombra lanzar flecha y seguido de eso un dagazo al mismo
   tiempo porque player esta cerca."

LO QUE YA ESTABA

  `MirrorShade` tiene las dos armas desde siempre, con dos relojes propios
  (`DaggerCooldown`, `BowCooldown`) y hasta un comentario que dice "te tira
  flechazos de lejos y dagazos de cerca, con cooldowns propios, como peleas
  vos". No habia que escribir ninguna daga.

  Lo que fallaba eran dos cosas chicas:

    1. un `return` despues del dagazo, que convertia dos armas con relojes
       propios en una sola que se turna;
    2. los rangos no se tocaban (daga hasta 1.15, arco desde 1.6), asi que
       entre esas dos distancias no pasaba NADA y de cerca el arco estaba
       apagado.

LO QUE SE MIDE

  Cuantos golpes de cada arma recibe el jugador en N segundos, a cuatro
  distancias. Controles: la version con el `return`, y la que conserva la
  cota inferior del arco.

    python Tools/sim_reflejo_daga.py
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


SHADE = limpio(read('MirrorShade.cs'))

fallos = []
controles = []


def check(ok, msg):
    if not ok:
        fallos.append(msg)


def control(ok, msg):
    """OK = el control FALLA la medicion."""
    if ok:
        controles.append(msg)
    else:
        fallos.append('CONTROL SIN DIENTES: ' + msg)


def constante(nombre):
    m = re.search(r'\b' + nombre + r'\s*=\s*([0-9.]+)f?\s*;', SHADE)
    assert m, 'no esta ' + nombre
    return float(m.group(1))


DT = 1.0 / 60.0

DAGA_RANGO = constante('DaggerRange')
DAGA_RELOJ = constante('DaggerCooldown')
DAGA_DANO = constante('DaggerDamage')
ARCO_MIN = 1.6          # la cota inferior que el arco TENIA, para el control
ARCO_MAX = constante('BowMaxRange')
ARCO_RELOJ = constante('BowCooldown')


# ======================================================================
# EL MODELO
# ======================================================================
class Reflejo(object):
    """`MirrorShade.Attack()`."""

    se_turna = False          # el `return` de antes
    arco_con_cota = False     # el arco exige `BowMinRange` siempre

    def __init__(self):
        self.daga_reloj = 0.0
        self.arco_reloj = 0.0
        self.dagazos = 0
        self.flechazos = 0

    def paso(self, dt, distancia):
        if self.daga_reloj > 0.0:
            self.daga_reloj -= dt
        if self.arco_reloj > 0.0:
            self.arco_reloj -= dt

        if distancia <= DAGA_RANGO and self.daga_reloj <= 0.0:
            self.daga_reloj = DAGA_RELOJ
            self.dagazos += 1

            if self.se_turna:
                return

        if self.arco_con_cota:
            alcanza = ARCO_MIN <= distancia <= ARCO_MAX
        else:
            alcanza = distancia <= ARCO_MAX

        if alcanza and self.arco_reloj <= 0.0:
            self.arco_reloj = ARCO_RELOJ
            self.flechazos += 1


class ConReturn(Reflejo):
    se_turna = True
    arco_con_cota = True


class SoloSinReturn(Reflejo):
    """Sacar el `return` pero dejar la cota del arco: sigue sin disparar de
    cerca, porque el hueco entre los rangos no se cerro."""

    arco_con_cota = True


SEGUNDOS = 12.0


def pelea(clase, distancia):
    r = clase()
    t = 0.0
    while t < SEGUNDOS:
        r.paso(DT, distancia)
        t += DT
    return r


# ======================================================================
# 1. LOS GOLPES POR DISTANCIA
# ======================================================================
print('--- %.0f s pegado al reflejo, y a tres distancias mas ---' % SEGUNDOS)
print('')
print('     daga hasta %.2f (cada %.1f s) | arco de 0 a %.1f (cada %.1f s)'
      % (DAGA_RANGO, DAGA_RELOJ, ARCO_MAX, ARCO_RELOJ))
print('     (el arco tenia una cota inferior de %.1f; se quito, ver abajo)'
      % ARCO_MIN)
print('')
print('     %-12s %-22s %-22s %s'
      % ('distancia', 'ahora', 'sin el return', 'con el return (antes)'))

DISTANCIAS = (0.6, 1.1, 1.4, 3.0)

for d in DISTANCIAS:
    a = pelea(Reflejo, d)
    b = pelea(SoloSinReturn, d)
    c = pelea(ConReturn, d)

    fmt = lambda r: '%d dagazos, %d flechas' % (r.dagazos, r.flechazos)
    print('     %-12.2f %-22s %-22s %s' % (d, fmt(a), fmt(b), fmt(c)))

cerca = pelea(Reflejo, 0.6)
check(cerca.dagazos > 0 and cerca.flechazos > 0,
      'pegado al reflejo no salen las dos armas: %d dagazos y %d flechas'
      % (cerca.dagazos, cerca.flechazos))

lejos = pelea(Reflejo, 3.0)
check(lejos.dagazos == 0 and lejos.flechazos > 0,
      'de lejos el reflejo apuniala: la daga tiene que seguir siendo de cerca')

# El hueco entre rangos: a 1.4 no llegaba ninguna de las dos.
hueco = pelea(Reflejo, 1.4)
print('')
print('     a %.1f (entre el alcance de la daga y el minimo del arco) ahora '
      'caen %d flechas' % (1.4, hueco.flechazos))
check(hueco.dagazos + hueco.flechazos > 0,
      'a 1.4 no pasa nada: sigue el hueco entre el alcance de la daga y el '
      'minimo del arco')

# Controles.
cerca_return = pelea(ConReturn, 0.6)
control(cerca_return.flechazos == 0,
        'con el `return` puesto, pegado al reflejo no sale NI UNA flecha en '
        '%.0f segundos' % SEGUNDOS)

cerca_cota = pelea(SoloSinReturn, 0.6)
control(cerca_cota.flechazos == 0,
        'sacando solo el `return` pero dejando la cota inferior del arco, '
        'pegado al reflejo tampoco sale ninguna flecha: el hueco entre rangos '
        'era la otra mitad del problema')


# ======================================================================
# 2. LOS RELOJES SIGUEN SIENDO INDEPENDIENTES
# ======================================================================
print('')
print('--- los dos relojes ---')

esperados_daga = int(SEGUNDOS / DAGA_RELOJ)
esperados_arco = int(SEGUNDOS / ARCO_RELOJ)

print('')
print('     %-20s %-14s %s' % ('arma', 'esperados', 'medidos pegado'))
print('     %-20s %-14d %d' % ('daga', esperados_daga, cerca.dagazos))
print('     %-20s %-14d %d' % ('arco', esperados_arco, cerca.flechazos))

check(abs(cerca.dagazos - esperados_daga) <= 1,
      'la daga pega %d veces y su reloj da para %d: algo la esta frenando'
      % (cerca.dagazos, esperados_daga))
check(abs(cerca.flechazos - esperados_arco) <= 1,
      'el arco dispara %d veces y su reloj da para %d: algo lo esta frenando'
      % (cerca.flechazos, esperados_arco))
print('')
print('     cada arma corre a su propio reloj, sin combinarse   OK')


# ======================================================================
# 3. EN EL CODIGO
# ======================================================================
print('')
print('--- las piezas ---')

ataque = SHADE[SHADE.index('private void Attack()'):]
ataque = ataque[:ataque.index('private class ShadeArrow')]

check('return;' not in ataque.split('ShadeArrow.Spawn')[0]
      .split('playerHealth.TakeDamage')[-1],
      'sigue habiendo un `return` entre el dagazo y el flechazo')
check('BowMinRange' not in ataque,
      'el arco sigue teniendo cota inferior: queda la banda muerta entre el '
      'alcance de la daga y el minimo del arco')
check('if (distance <= BowMaxRange && bowTimer <= 0f)' in ataque,
      'el arco no dispara desde cero')

# Y no se escribio una daga nueva: es la que ya estaba.
check(SHADE.count('private const float DaggerRange') == 1
      and SHADE.count('private const int DaggerDamage') == 1,
      'aparecio una segunda daga: la del reflejo ya existia')
check('"La daga de tu reflejo"' in SHADE,
      'cambio el nombre de la fuente de danio de la daga')
print('     es la daga que ya existia, con su mismo danio y su mismo texto   OK')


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
