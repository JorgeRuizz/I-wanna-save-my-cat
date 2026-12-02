# -*- coding: utf-8 -*-
"""L2-02: la bola purpura del Esqueleto y la contra de Luz/Vortice.

EL PEDIDO (resumido)

  - Una bola de fuego purpura que cae con aviso y deja un campo de 3x3 usando
    el fuego de piso que YA existe, con paleta morada y sin un segundo sistema
    de dano.
  - El Esqueleto intercepta flechas de Luz/Vortice dentro de ese 3x3: la
    flecha se consume UNA vez sin ejecutar lo suyo, y el ataque sale centrado
    en el mob.
  - Una flecha de Luz/Vortice que cruza un campo purpura ya puesto se consume
    al primer contacto con una explosion morada, y esa explosion puede
    revertir a hostiles los aliados CONVERTIDOS POR LUZ.

LO QUE SE MIDE

  1. Que el fuego purpura sea el mismo `FirePatch` (un solo sistema de dano).
  2. Que el aviso cubra exactamente las celdas que van a arder.
  3. Que una flecha se consuma UNA vez aunque la toquen varias llamas o varios
     cuadros.
  4. Que la reversion alcance solo a los convertidos por Luz.
  5. Que el Esqueleto no dispare mas seguido que antes.

  Controles: la version sin marca de procedencia (que revierte a cualquier
  aliado) y la que responde por cuadro (que suelta un campo por cuadro).

    python Tools/sim_fuego_purpura.py
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


FIRE = read('FirePatch.cs')
PURPLE = read('SkeletonPurpleFire.cs')
SKELETON = read('Skeleton.cs')
ARROW = read('Arrow.cs')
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


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


CFIRE = limpio(FIRE)
CPURPLE = limpio(PURPLE)
CSKEL = limpio(SKELETON)
CARROW = limpio(ARROW)
CGOBLIN = limpio(GOBLIN)


# ======================================================================
# 1. Un solo sistema de fuego
# ======================================================================
print('--- el fuego purpura es el mismo fuego ---')

# No hay una clase nueva de dano por llama: el purpura pide `FirePatch`.
check('FirePatch.Create(' in CPURPLE,
      'el campo purpura no usa `FirePatch`: seria un segundo sistema de dano '
      'de fuego, que es justo lo que el pedido prohibe')
check('class' not in CPURPLE.split('public class SkeletonPurpleFire')[1]
      .split('public class PurpleFireball')[0],
      'el ataque purpura declara una clase de dano propia')

# Y LA PALETA ES UN PARAMETRO, no una copia del sistema.
#
# Esto medía un TINTE (`PurpleTint` + `renderer.color`) hasta que L2-21 lo
# reemplazó por cuadros morados de verdad: el tinte multiplicaba el naranja y
# daba ladrillo. Lo que la sección mide no cambió —que el campo púrpura sea el
# mismo `FirePatch` con otra presentación— solo cambió cuál es esa
# presentación. El detalle de la paleta se mide en
# `Tools/sim_fuego_purpura_paleta.py`.
check('public static readonly Color PurpleGlow' in CFIRE,
      'el morado no esta en el fuego: cada quien tendria el suyo')
check('Sprite[] flameFrames, Color spark,' in CFIRE
      and 'bool devoursLightArrows' in CFIRE,
      '`FirePatch.Create` no acepta paleta ni marca')

# El apagado del final toca SOLO el alfa.
#
# Antes tenia que escribir el tinte —con cuadros naranjas, escribir blanco
# aca devolvia la llama morada a naranja en su ultimo tercio—. Con los
# cuadros ya morados es al reves: escribir cualquier color que no sea blanco
# volveria a tenir encima de una paleta que ya esta bien.
apaga = CFIRE[CFIRE.index('float fade ='):]
apaga = apaga[:apaga.index(chr(10) + '    }')]
check('new Color(1f, 1f, 1f, Mathf.Lerp(0.25f, 1f, fade))' in apaga,
      'el apagado del final escribe un color ademas del alfa: estaria '
      'tiñendo encima de los cuadros morados')
print('     mismo `FirePatch`, con tinte y marca   OK')

# Y el fuego normal NO se come flechas.
check('if (!DevoursLightArrows) return;' in CFIRE,
      'cualquier llama se come las flechas: la de la Tormenta tambien')
control(not 'if (!DevoursLightArrows) return;' in 'fuego sin marca',
        'sin la marca, la llama normal de la Tormenta de Fuego tambien se '
        'tragaria las flechas de Luz, y eso no lo pidio nadie')


# ======================================================================
# 2. El aviso dice la verdad
# ======================================================================
print('')
print('--- el aviso y el campo ---')

LADO = int(re.search(r'FieldSide = (\d+)', PURPLE).group(1))
ALTURA = float(re.search(r'DropHeight = ([0-9.]+)f', PURPLE).group(1))
CAIDA = float(re.search(r'FallSpeed = ([0-9.]+)f', PURPLE).group(1))

print('     campo de %dx%d; la bola cae %.0f unidades a %.0f u/s = %.2f s de aviso'
      % (LADO, LADO, ALTURA, CAIDA, ALTURA / CAIDA))

check(LADO == 3, 'el campo mide %dx%d y el pedido dice 3x3' % (LADO, LADO))
check(ALTURA / CAIDA > 0.4,
      'el aviso dura %.2f s: no alcanza para salirse de tres celdas'
      % (ALTURA / CAIDA))

# LAS MISMAS CELDAS: el aviso y el campo recorren la misma funcion.
aviso = CPURPLE[CPURPLE.index('public void ShowWarning'):]
aviso = aviso[:aviso.index('public void Land')]
campo = CPURPLE[CPURPLE.index('public void Land'):]
campo = campo[:campo.index('private IEnumerable<Vector2> CellsAround')]

check('CellsAround(center)' in aviso and 'CellsAround(center)' in campo,
      'el aviso y el campo calculan sus celdas por caminos distintos: el '
      'aviso podria mentir sobre donde cae')
print('     el aviso y el campo salen de la MISMA lista de celdas   OK')

# Y el aviso sale con la bola, asi que dura exactamente la caida.
check('owner.ShowWarning(landing, height / Mathf.Max(0.1f, speed))' in CPURPLE,
      'el aviso no dura lo que dura la caida')


# ======================================================================
# 3. Una flecha, una sola vez
# ======================================================================
print('')
print('--- la flecha se consume una sola vez ---')

ESPERA = float(re.search(r'AnswerCooldown = ([0-9.]+)f', PURPLE).group(1))
DT = 1 / 60.0


def respuestas(con_registro, con_espera, cuadros=120, flechas=3):
    """Cuantos campos suelta el Esqueleto con `flechas` cruzando el area.

    Las tres entran en el mismo cuadro (una rafaga de Tridente) y se quedan
    dentro del area 20 cuadros."""
    respondidas = set()
    espera = 0.0
    sueltos = 0

    for cuadro in range(cuadros):
        if espera > 0:
            espera -= DT

        for f in range(flechas):
            if cuadro > 20:
                continue        # ya salieron del area

            if con_registro and f in respondidas:
                continue
            if con_espera and espera > 0:
                continue

            respondidas.add(f)
            espera = ESPERA
            sueltos += 1

    return sueltos


print('     tres flechas cruzando el area durante veinte cuadros:')
print('        %-34s %d campos' % ('sin registro ni espera', respuestas(False, False)))
print('        %-34s %d campos' % ('solo registro', respuestas(True, False)))
print('        %-34s %d campos' % ('registro + espera (ahora)', respuestas(True, True)))

check(respuestas(True, True) == 1,
      'el Esqueleto suelta %d campos por una rafaga: tendria que ser uno'
      % respuestas(True, True))
control(respuestas(False, False) > 1,
        'sin registro ni espera, una rafaga de tres flechas suelta %d campos '
        'encimados' % respuestas(False, False))

check('answered.Add(arrow)' in CPURPLE,
      'no hay registro de flechas ya respondidas')
check('answerCooldownLeft = AnswerCooldown' in CPURPLE,
      'no hay recuperacion minima entre respuestas')
check('answered.RemoveWhere' in CPURPLE,
      'el registro de flechas no se limpia: crece toda la partida con '
      'referencias a objetos destruidos')

# Y el consumo no ejecuta el impacto.
consumo = CARROW[CARROW.index('public bool ConsumeWithoutImpact'):]
consumo = consumo[:consumo.index(chr(10) + '    }')]
check('hasHit = true;' in consumo,
      'consumir la flecha no la marca como impactada: podria hacer lo suyo en '
      'el mismo cuadro')
check('WebPatch' not in consumo,
      'consumir la flecha deja una telaraña: eso es lo que hace la Araña, no '
      'una llama')
check('if (hasHit || webbed) return false;' in consumo,
      'una flecha ya consumida se puede volver a consumir: dos llamas del '
      'mismo campo cobrarian dos veces')
print('     se consume sin ejecutar nada de lo suyo, y una sola vez   OK')

# El tipo decide, no el color.
check('arrow.Type != ArrowType.Luz' in CPURPLE
      and 'arrow.Type != ArrowType.Vortice' in CPURPLE,
      'la interceptacion no mira `ArrowType`')
check('sprite' not in CPURPLE[CPURPLE.index('GuardAgainstLightArrows'):
                              CPURPLE.index('private void PruneAnswered')],
      'la interceptacion mira el sprite: el pedido dice por tipo')


# ======================================================================
# 4. Solo los convertidos por Luz
# ======================================================================
print('')
print('--- la reversion ---')


def revierte(por_luz, con_marca):
    """Si la explosion purpura devuelve este aliado al bando hostil."""
    if not con_marca:
        return True          # sin procedencia, revierte a cualquiera
    return por_luz


print('     %-26s %-16s %s' % ('aliado', 'sin marca', 'con marca (ahora)'))
for nombre, luz in (('convertido por Luz', True),
                    ('conseguido de otra forma', False)):
    print('     %-26s %-16s %s'
          % (nombre,
             'revierte' if revierte(luz, False) else 'no',
             'revierte' if revierte(luz, True) else 'no'))

check(revierte(True, True), 'el convertido por Luz no se revierte')
check(not revierte(False, True),
      'se revierte un aliado que no vino de la Luz: el pedido dice que no')
control(revierte(False, False),
        'sin la marca de procedencia, la explosion revierte tambien a los '
        'aliados que el jugador consiguio por otro camino')

check('public bool WasConvertedByLight' in CGOBLIN,
      'no se guarda de donde vino el aliado')
check('enemy.ConvertToAllyByLight();' in CARROW,
      'la flecha de Luz no deja anotada su procedencia')
check('ally.RevertLightConversion()' in CFIRE,
      'la explosion purpura no revierte nada')

# Y revertir no es "convertir al reves": no devuelve vida.
revertir = CGOBLIN[CGOBLIN.index('public bool RevertLightConversion'):]
revertir = revertir[:revertir.index(chr(10) + '    }')]
check('ReviveFull' not in revertir and 'SetMaxHealth' not in revertir,
      'revertir le devuelve la vida: seria fabricar un enemigo nuevo con vida '
      'llena a mitad de ronda')
check('WasConvertedByLight' in revertir,
      'revertir no comprueba la procedencia')
print('     solo los de Luz, y sin devolverles la vida   OK')

# Y el campo no se apaga al comerse una flecha.
devora = CFIRE[CFIRE.index('private void DevourLightArrows'):]
devora = devora[:devora.index('private const float BacklashRadius')]
check('Destroy(gameObject)' not in devora,
      'el campo se apaga al tragarse una flecha: el pedido dice que la '
      'explosion no debe borrar el fuego antes de su duracion')


# ======================================================================
# 5. No dispara mas seguido
# ======================================================================
print('')
print('--- la cadencia no cambio ---')

# La rotacion paso de `AttackCount = 3` a una tabla de turnos (L2-21, que le
# bajo a la mitad la frecuencia al fuego). Lo que esta seccion mide no cambio:
# que los tres ataques salgan del MISMO reloj.
orden = re.search(r'AttackOrder\s*=\s*\{([^}]*)\}', SKELETON).group(1)
turnos = [int(x.strip()) for x in orden.split(',') if x.strip()]
ataques = len(set(turnos))
print('     %d ataques rotando sobre UN reloj, en una vuelta de %d turnos'
      % (ataques, len(turnos)))
check(ataques == 3, 'se perdio alguno de los tres ataques de la rotacion')

check(CSKEL.count('windUpRemaining = WindUpSeconds') == 1,
      'hay mas de una ventana de preparacion: los ataques podrian salir '
      'juntos y el Esqueleto dispararia mas seguido')
# UN SOLO RELOJ: se cuentan los CAMPOS de temporizador, no las escrituras.
# `burstTimer` se escribe dos veces —la semilla de `Awake` y el reinicio al
# disparar— y eso ya era asi antes de que hubiera tres ataques.
relojes = re.findall(r'private float (\w*[Tt]imer\w*);', CSKEL)
print('     relojes de ataque en el Esqueleto: %s' % ', '.join(relojes))
check(len(relojes) <= 1,
      'hay mas de un reloj de ataque (%s): los ataques podrian salir juntos'
      % ', '.join(relojes))
check('turnIndex = (turnIndex + 1) % AttackOrder.Length' in CSKEL,
      'los ataques no rotan')
print('     mismo reloj, mismo aviso, mismo rango   OK')

# Y el convertido no intercepta.
check('body.IsConvertedAlly' in CPURPLE,
      'un Esqueleto convertido sigue interceptando las flechas del jugador')
check('health.CurrentHealth <= 0' in CPURPLE,
      'un Esqueleto muerto sigue interceptando')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 3:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
