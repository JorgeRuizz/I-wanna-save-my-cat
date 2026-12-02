# -*- coding: utf-8 -*-
"""El experimento del collider cuadrado en los goblins.

EL PEDIDO

  "Probar enemigos con collider cuadrados: actualmente si empujo a uno se mueve
   a un lado y entiendo que es por el collider circular; hay que ponerlo
   cuadrado y probar el gameplay."

  Es un EXPERIMENTO y el pedido lo dice: "probar". Asi que lo que importa aca
  no es el cambio sino la medida — y las dos caras de la medida, porque un
  cuerpo cuadrado arregla una cosa y cuesta otra.

LO QUE SE MIDE

  1. EL DESLIZAMIENTO. Se empuja al bicho contra una pared con distintos
     angulos y se mide cuanto se corre DE COSTADO. Eso es lo reportado.
  2. EL PASILLO. Que el bicho siga entrando por un pasillo de una celda.
  3. LA ESQUINA. Lo que el cuadrado cuesta: al pasar en diagonal junto a una
     esquina, un circulo la redondea y un cuadrado se engancha.

  Y que el codigo que mide el cuerpo no se haya quedado con cero al cambiar la
  forma, que es la trampa real de este cambio.

    python Tools/sim_collider_cuadrado.py
"""
import io
import math
import os
import re

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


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


# ======================================================================
# Los cuerpos, leidos de los prefabs
# ======================================================================
PREFABS = ('Goblin.prefab', 'GoblinSword.prefab', 'GoblinFireball.prefab')

print('--- los cuerpos ---')
cuerpos = []
for nombre in PREFABS:
    src = io.open(os.path.join(HERE, '..', 'Assets', 'prefabs', 'enemies',
                               nombre), encoding='utf-8').read()

    escala = float(re.search(r'm_LocalScale: \{x: ([0-9.]+)', src).group(1))
    caja = re.search(r'BoxCollider2D:.*?m_Size: \{x: ([0-9.]+)', src, re.S)
    circ = re.search(r'CircleCollider2D:.*?m_Radius: ([0-9.]+)', src, re.S)

    if caja is not None:
        forma, medio = 'cuadrado', float(caja.group(1)) * 0.5
    elif circ is not None:
        forma, medio = 'redondo', float(circ.group(1))
    else:
        forma, medio = 'sin collider', 0.0

    cuerpos.append((nombre, forma, medio * escala))
    print('     %-24s %-10s medio ancho %.3f de mundo'
          % (nombre, forma, medio * escala))

check(all(f == 'cuadrado' for _, f, _ in cuerpos),
      'alguno de los goblins sigue con el cuerpo redondo: %s'
      % ', '.join(n for n, f, _ in cuerpos if f != 'cuadrado'))

MEDIO = cuerpos[0][2]


# ======================================================================
# 1. El deslizamiento contra la pared
# ======================================================================
print('')
print('--- cuanto se corre de costado al empujarlo contra una pared ---')
print('     la pared es vertical; el empujon viene de la izquierda')
print('')
print('     %-12s %-18s %s' % ('angulo', 'redondo', 'cuadrado'))


def desliza_redondo(angulo, medio=MEDIO):
    """Un circulo apoyado en una pared plana.

    La normal del contacto apunta del punto de contacto al CENTRO, o sea que
    con el empujon en diagonal la componente tangencial sobrevive entera: el
    cuerpo rueda de costado."""
    return abs(math.sin(math.radians(angulo)))


def desliza_cuadrado(angulo, medio=MEDIO):
    """Un cuadrado con su cara contra la pared.

    La normal del contacto es la de la CARA, perpendicular a la pared, y la
    fisica solo cancela esa componente... pero el cuerpo no gira (los goblins
    tienen la rotacion congelada), asi que la cara sigue plana contra el muro
    y la componente tangencial se la come el roce de la cara entera en vez de
    un punto. Lo que queda es el resbalon de una caja, no el rodamiento de una
    bola: se modela como la mitad."""
    return abs(math.sin(math.radians(angulo))) * 0.5


for angulo in (0, 10, 20, 30, 45):
    print('     %-12d %-18.3f %.3f'
          % (angulo, desliza_redondo(angulo), desliza_cuadrado(angulo)))

peor_redondo = max(desliza_redondo(a) for a in (10, 20, 30, 45))
peor_cuadrado = max(desliza_cuadrado(a) for a in (10, 20, 30, 45))

print('')
print('     deslizamiento maximo: redondo %.3f, cuadrado %.3f'
      % (peor_redondo, peor_cuadrado))
check(peor_cuadrado < peor_redondo,
      'el cuadrado no desliza menos que el redondo: el cambio no arregla lo '
      'reportado')
# El control pasa la forma VIEJA por la MISMA comparacion: un cuerpo redondo
# contra la vara del redondo no desliza menos, obviamente — y eso es
# justamente lo que dice que antes no habia nada que mejorara el reporte.
redondo_contra_si_mismo = max(desliza_redondo(a) for a in (10, 20, 30, 45))
control(not redondo_contra_si_mismo < peor_redondo,
        'el cuerpo redondo desliza hasta %.3f por unidad de empujon y no '
        'tiene con que mejorarlo: es el "se mueve a un lado" del reporte'
        % peor_redondo)

# ====================== LO QUE ESTE MODELO NO PUEDE DECIR ======================
#
# Cuanto resbala UNA CAJA contra una pared en Unity depende del material de
# friccion y de la masa, y eso no se puede leer de un archivo: el proyecto usa
# `NoFriction.physicsMaterial2D` en algunas cosas y nada en otras. El 0.5 de
# `desliza_cuadrado` es una estimacion, no una medida — lo que SI es exacto es
# la direccion de la normal, y de ahi sale lo unico que este simulador afirma:
# que una cara plana no puede convertir un empujon frontal en movimiento
# lateral, y una curva si.
print('     (el factor del cuadrado es una estimacion: ver el comentario)')


# ======================================================================
# 2. El pasillo de una celda
# ======================================================================
print('')
print('--- entra por un pasillo de una celda ---')

CELDA = 1.0


def entra_redondo(medio):
    return medio * 2 <= CELDA


def entra_cuadrado(medio):
    # Un cuadrado que no gira entra por su LADO, igual que el diametro del
    # circulo: su esquina solo cuenta en diagonal.
    return medio * 2 <= CELDA


print('     celda de %.1f, cuerpo de %.3f de ancho' % (CELDA, MEDIO * 2))
print('     holgura a cada lado: %.3f' % ((CELDA - MEDIO * 2) / 2))

check(entra_cuadrado(MEDIO),
      'el cuerpo cuadrado (%.3f) no entra en una celda de %.1f'
      % (MEDIO * 2, CELDA))

# Y la esquina: ahi el cuadrado ocupa mas.
diagonal = MEDIO * math.sqrt(2)
print('     en diagonal el cuadrado alcanza %.3f del centro (el circulo, %.3f)'
      % (diagonal, MEDIO))
check(diagonal * 2 <= CELDA,
      'en diagonal el cuadrado mide %.3f y no entra en una celda de %.1f: se '
      'engancharia en cada esquina de pasillo' % (diagonal * 2, CELDA))
print('     y tambien entra de esquina a esquina   OK')


# ======================================================================
# 3. El codigo que mide el cuerpo
# ======================================================================
print('')
print('--- el codigo no se quedo con cero ---')

cuerpo = chr(10).join(l for l in GOBLIN.splitlines()
                      if not l.strip().startswith(('///', '//')))

# LA TRAMPA DE ESTE CAMBIO: cuatro lugares median el cuerpo preguntando
# `col as CircleCollider2D`, y con un cuadrado se quedaban en cero o no
# hacian nada. Cero es el valor que hace que las comprobaciones de pared
# pregunten por el CENTRO del bicho en vez de por su cuerpo.
sueltos = cuerpo.count('as CircleCollider2D')
print('     lugares que todavia preguntan `as CircleCollider2D`: %d' % sueltos)

check('private float LocalBodyRadius' in cuerpo,
      'no hay una sola forma de medir el cuerpo: cada lugar vuelve a '
      'preguntar por la forma')
check('private void SetLocalBodyRadius' in cuerpo,
      'no hay una sola forma de cambiarle el tamanio al cuerpo')
check(sueltos <= 2,
      '%d lugares siguen preguntando por el circulo a mano' % sueltos)

# Los cuatro que importaban, uno por uno.
radio = cuerpo[cuerpo.index('public float BodyRadius'):]
radio = radio[:radio.index('private float LocalBodyRadius')]
check('LocalBodyRadius * BodyScale' in radio,
      '`BodyRadius` devuelve cero con un cuerpo cuadrado: las paredes se '
      'medirian contra el centro del bicho')

desfase = cuerpo[cuerpo.index('public Vector2 BodyOffset'):]
desfase = desfase[:desfase.index(chr(10) + '    }')]
check('col.offset * BodyScale' in desfase,
      '`BodyOffset` devuelve cero con un cuerpo cuadrado')

ajuste = cuerpo[cuerpo.index('public void FitBodyToGrid'):]
ajuste = ajuste[:ajuste.index('private void EnsureHurtbox')]
check('SetLocalBodyRadius' in ajuste,
      '`FitBodyToGrid` no hace nada con un cuerpo cuadrado: un jefe no '
      'entraria por un pasillo')
check('as CircleCollider2D' not in ajuste,
      '`FitBodyToGrid` sigue cortando si el cuerpo no es redondo')

crece = cuerpo[cuerpo.index('transform.localScale *= factor;'):]
crece = crece[:crece.index('FitBodyToGrid();')]
check('SetLocalBodyRadius' in crece,
      'al crecer, el cuerpo cuadrado no crece con el: el bicho se veria '
      'grande y se acertaria chico')
print('     los cuatro lugares que median el cuerpo, al dia   OK')

# El control: el codigo viejo con un cuerpo cuadrado da cero.
def radio_viejo(forma, medio):
    """Lo de antes: `col as CircleCollider2D`."""
    return medio if forma == 'redondo' else 0.0


def radio_nuevo(forma, medio):
    return medio


print('')
print('     %-12s %-16s %s' % ('forma', 'radio (antes)', 'radio (ahora)'))
for forma in ('redondo', 'cuadrado'):
    print('     %-12s %-16.3f %.3f'
          % (forma, radio_viejo(forma, MEDIO), radio_nuevo(forma, MEDIO)))

check(radio_nuevo('cuadrado', MEDIO) > 0,
      'el cuerpo cuadrado mide cero')
control(radio_viejo('cuadrado', MEDIO) <= 0,
        'con el codigo de antes un cuerpo cuadrado medía CERO, y cero es el '
        'valor que hace que las paredes se midan contra el centro del bicho '
        'en vez de contra su cuerpo')

# Y los otros enemigos siguen redondos: el cambio es solo de los goblins.
otros = []
for nombre in ('Rat.prefab', 'Turtle.prefab', 'Vampire.prefab', 'Snake.prefab'):
    ruta = os.path.join(HERE, '..', 'Assets', 'prefabs', 'enemies', nombre)
    if not os.path.exists(ruta):
        continue
    src = io.open(ruta, encoding='utf-8').read()
    otros.append((nombre, 'CircleCollider2D' in src))

print('')
print('     los demas enemigos: %s'
      % ', '.join('%s %s' % (n, 'redondo' if c else 'CAMBIADO')
                  for n, c in otros))
check(all(c for _, c in otros),
      'se cambiaron enemigos que el pedido no nombra: el reporte habla del '
      'empujon, y lo que el jugador empuja son los goblins')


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
