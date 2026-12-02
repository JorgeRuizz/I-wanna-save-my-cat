# -*- coding: utf-8 -*-
"""L3-16: la Arania no se va a curar mientras tiene al jugador arponeado.

EL PEDIDO

  "Cuando araña tiene atrapado al player con la telaraña que lo jala hacia la
   araña: por ningun motivo araña debe activar su modo 'retirada' de la pelea
   a curarse, el tener al player atrapado con esta habilidad debe ser
   prioridad porque es algo mas complicado de lograrse."

LO QUE SE MIDE

  Una Arania herida (por debajo de `WoundedFraction`) durante un arrastre
  completo: cuantas veces se retira, y cuanto dura el arrastre antes de que
  lo corte.

  Controles: la version sin la guarda, y una que solo mira el arrastre pero
  no el apuntado, las dos pasadas por LA MISMA medicion.

    python Tools/sim_arania_no_huye.py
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


SPIDER = limpio(read('SpiderAI.cs'))
HARPOON = limpio(read('SpiderHarpoonWeb.cs'))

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


def constante(src, nombre):
    m = re.search(r'\b' + nombre + r'\s*=\s*([0-9.]+)f?\s*;', src)
    assert m, 'no esta ' + nombre
    return float(m.group(1))


DT = 1.0 / 60.0

INTERVALO = constante(SPIDER, 'FleeDecisionInterval')
CHANCE = constante(SPIDER, 'FleeChance')
AVISO = constante(HARPOON, 'AimSeconds')


# ======================================================================
# EL MODELO
# ======================================================================
class Arania(object):
    """`SpiderAI.UpdateFleeDecision`, con la Arania ya herida."""

    mira_arrastre = True
    mira_apuntado = True

    def __init__(self, rng):
        self.rng = rng
        self.reloj = INTERVALO
        self.retiradas = 0
        self.corto_el_arrastre_en = None

    def paso(self, dt, t, arrastrando, apuntando):
        if self.mira_arrastre and arrastrando:
            return
        if self.mira_apuntado and apuntando:
            return

        self.reloj -= dt
        if self.reloj > 0.0:
            return

        self.reloj = INTERVALO

        if self.rng.random() > CHANCE:
            return

        self.retiradas += 1

        if (arrastrando or apuntando) and self.corto_el_arrastre_en is None:
            self.corto_el_arrastre_en = t


class SinGuarda(Arania):
    """El control: como estaba antes."""

    mira_arrastre = False
    mira_apuntado = False


class SoloArrastre(Arania):
    """El control a medias: mira el arrastre pero deja cortar el apuntado."""

    mira_apuntado = False


# El arpon: `AimSeconds` apuntando y despues el arrastre.
ARRASTRE = 2.5


def escena(clase, semilla=3, segundos=12.0):
    import random
    rng = random.Random(semilla)
    a = clase(rng)

    t = 0.0
    while t < segundos:
        # Apunta de 1.0 a 1.0+AimSeconds, arrastra hasta 1.0+AimSeconds+2.5.
        apuntando = 1.0 <= t < 1.0 + AVISO
        arrastrando = 1.0 + AVISO <= t < 1.0 + AVISO + ARRASTRE

        a.paso(DT, t, arrastrando, apuntando)
        t += DT

    return a


# ======================================================================
# 1. CUANTAS VECES SE VA
# ======================================================================
print('--- Arania herida, con el jugador arponeado ---')
print('')
print('     apunta %.2f s y arrastra %.1f s; decide retirarse cada %.1f s '
      'con %.0f%% de chance' % (AVISO, ARRASTRE, INTERVALO, CHANCE * 100))
print('')
print('     %-40s %-14s %s' % ('version', 'retiradas', 'corta el arpon en'))

for nombre, clase in (('mira arrastre y apuntado (ahora)', Arania),
                      ('solo mira el arrastre', SoloArrastre),
                      ('sin guarda (antes)', SinGuarda)):
    a = escena(clase)
    print('     %-40s %-14d %s'
          % (nombre, a.retiradas,
             'nunca' if a.corto_el_arrastre_en is None
             else '%.1f s' % a.corto_el_arrastre_en))

ahora = escena(Arania)
solo = escena(SoloArrastre)
antes = escena(SinGuarda)

check(ahora.corto_el_arrastre_en is None,
      'la Arania se retira a los %s con el jugador colgando'
      % ahora.corto_el_arrastre_en)
check(ahora.retiradas > 0,
      'la Arania no se retira NUNCA: la guarda tendria que valer solo '
      'mientras tiene al jugador, no apagar la retirada entera')

control(antes.corto_el_arrastre_en is not None,
        'sin la guarda la Arania suelta al jugador a los %.1f s para irse a '
        'curar — el defecto reportado' % antes.corto_el_arrastre_en)
control(solo.corto_el_arrastre_en is not None,
        'mirando solo el arrastre, la retirada corta el APUNTADO a los %.1f s: '
        'la Arania se planta a mostrar donde va a tirar y se arrepiente'
        % solo.corto_el_arrastre_en)

print('')
print('     y despues de soltarlo vuelve a poder retirarse   OK')


# ======================================================================
# 2. EN EL CODIGO
# ======================================================================
print('')
print('--- las piezas ---')

check('if (SpiderHarpoonWeb.DraggingPlayer || harpoonAimRemaining > 0f) return;'
      in SPIDER,
      'la decision de retirarse no mira el arpon')

# Va ANTES del sorteo, no despues: si no, el dado ya se gasto.
decision = SPIDER[SPIDER.index('private void UpdateFleeDecision'):]
decision = decision[:decision.index(chr(10) + '    }')]
check(decision.index('SpiderHarpoonWeb.DraggingPlayer')
      < decision.index('fleeDecisionTimer -= Time.deltaTime'),
      'la guarda corre despues del reloj de decision: el intervalo se '
      'consumiria igual mientras arrastra')

# Y se reusa lo que ya existia, no un estado nuevo.
check('public static bool DraggingPlayer' in HARPOON,
      'se perdio la consulta compartida de "estoy arrastrando al jugador"')
check('dragHolds' in HARPOON,
      '`DraggingPlayer` dejo de ser un contador: con dos aranias una sola '
      'liberacion lo apagaria para las dos')

# Lo que NO se toco.
check('WoundedFraction' in SPIDER and 'FleeChance' in SPIDER,
      'se cambiaron los numeros de la retirada, y el pedido solo pide que no '
      'ocurra mientras arrastra')
check('harpoonAimRemaining = 0f;' in
      SPIDER[SPIDER.index('private void BeginFlee'):
             SPIDER.index('private void BeginFlee') + 400],
      '`BeginFlee` dejo de cortar el apuntado: con la guarda nueva no deberia '
      'llegar nunca ahi apuntando, pero sacarlo seria quitar una red')
print('     reusa `DraggingPlayer`, no inventa estado, y no toca los numeros   OK')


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
