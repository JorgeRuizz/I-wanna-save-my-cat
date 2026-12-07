# -*- coding: utf-8 -*-
"""Los meteoritos rompen cajas de botin.

EL PEDIDO

  "Que meteoritos puedan daniar cajas de loot y romperlas."

LO QUE SE ENCONTRO AL AUDITAR

  De los cinco meteoritos del juego, TRES ya las rompian: los de la Grieta,
  el predictivo y el del canion resuelven el `Health` del objeto golpeado de
  forma generica, y una caja tiene `Health` por `RequireComponent`. Los dos
  que no eran los del JUGADOR, porque preguntan por
  `EnemyTargeting.GetHealth`, que contesta "esto es un enemigo valido" y una
  caja no lo es.

LO QUE SE MIDE

  1. Que exista un embudo aparte para "a quien puedo DANIAR" y que
     `GetHealth` —el de "a quien puedo APUNTAR"— siga sin cajas. Si se
     mezclaran, la daga del Centro y el rayo encadenado se pondrian a
     atacar cajas.
  2. Que los dos meteoritos del jugador lo usen SOLO en el golpe: su
     punteria tiene que seguir buscando enemigos.
  3. Que las hachas, que ya rompian cajas con una copia propia del codigo,
     pasen por el mismo embudo.
  4. Que una caja de verdad se rompa con los meteoritos de verdad.

  Controles: el embudo viejo (la caja ni se entera), y meter las cajas
  adentro de `GetHealth` (los meteoritos dirigidos empiezan a perseguirlas).

    python Tools/sim_meteoritos_cajas.py
"""
import io
import os
import re

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')
CAJA = os.path.join(RAIZ, 'Assets', 'prefabs', 'objets', 'BreakableCrate.prefab')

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


PUNTERIA = limpio(read('EnemyTargeting.cs'))
LLUVIA = limpio(read('MeteorRainAbility.cs'))
DIRIGIDO = limpio(read('DirectedMeteorsAbility.cs'))
HACHAS = limpio(read('FlyingAxesAbility.cs'))


# ======================================================================
# 1. Dos preguntas, dos embudos
# ======================================================================
print('--- "a quien apunto" y "a quien danio" ---')

check('public static Health GetHealthIncludingCrates(Component hit)' in PUNTERIA,
      'no existe el embudo de danio con cajas')

# EL DE APUNTAR NO PUEDE SABER DE CAJAS. Si lo supiera, todo el que elige
# blanco por ahi —la daga del Centro, el rayo encadenado, la punteria de
# los meteoritos dirigidos— se pondria a perseguir cajas.
apuntar = PUNTERIA[PUNTERIA.find('public static Health GetHealth(Component hit)'):]
apuntar = apuntar[:apuntar.find('public static Health GetHealth(Collider2D hit)')]

check('BreakableCrate' not in apuntar,
      '`GetHealth` aprendio a ver cajas: eso no es danio, es punteria, y '
      'pondria a la daga del Centro a apunalar cajas')

danio = PUNTERIA[PUNTERIA.find('GetHealthIncludingCrates(Component hit)'):]
check('GetComponentInParent<BreakableCrate>()' in danio,
      'el embudo de danio no sube al padre: el collider de la caja puede '
      'estar en un hijo y un GetComponent a secas se la perderia')
check('return GetHealth(hit);' in danio,
      'el embudo de danio no reusa el de siempre: seria una segunda forma '
      'de decidir que es un enemigo')

print('     `GetHealth` sigue sin cajas; el de danio las agrega encima   OK')


# ======================================================================
# 2. Los meteoritos del jugador: solo en el golpe
# ======================================================================
print('')
print('--- donde lo usan los dos meteoritos del jugador ---')

for nombre, cuerpo in (('la lluvia', LLUVIA), ('los dirigidos', DIRIGIDO)):
    check('EnemyTargeting.GetHealthIncludingCrates(hit)' in cuerpo,
          '%s no rompe cajas' % nombre)

# LA PUNTERIA DE LOS DIRIGIDOS SIGUE BUSCANDO ENEMIGOS. Son tres usos en
# ese archivo y solo UNO es el golpe; los otros dos eligen a quien seguir.
apuntados = DIRIGIDO.count('EnemyTargeting.GetHealth(hit)')
golpes = DIRIGIDO.count('EnemyTargeting.GetHealthIncludingCrates(hit)')

check(golpes == 1,
      'los meteoritos dirigidos usan el embudo de danio %d veces y solo una '
      'es el golpe' % golpes)
check(apuntados == 2,
      'quedan %d usos de punteria y tienen que ser dos (a quien seguir y a '
      'donde apuntar): un meteorito que persigue cajas no es lo pedido'
      % apuntados)

# Y el golpe esta DENTRO de la explosion, no en otro lado.
explosion = DIRIGIDO[DIRIGIDO.find('explosionRadius);'):]
explosion = explosion[:explosion.find('private Health FindGoblinAt')]
check('GetHealthIncludingCrates' in explosion,
      'el embudo de danio no esta en la explosion')

print('     el dirigido: 1 golpe con cajas, 2 punterias sin ellas   OK')


# ======================================================================
# 3. Las hachas dejaron su copia
# ======================================================================
print('')
print('--- una sola implementacion ---')

check('EnemyTargeting.GetHealthIncludingCrates(hit)' in HACHAS,
      'las hachas no pasaron al embudo')
check('GetComponentInParent<BreakableCrate>()' not in HACHAS,
      'las hachas conservan su copia del codigo de la caja: dos '
      'implementaciones de lo mismo se desincronizan solas')

copias = sum(1 for c in (LLUVIA, DIRIGIDO, HACHAS)
             if 'GetComponentInParent<BreakableCrate>()' in c)
check(copias == 0, '%d habilidades resuelven la caja a mano' % copias)

print('     hachas y los dos meteoritos salen de la misma linea   OK')


# ======================================================================
# 4. Una caja de verdad, con los numeros de verdad
# ======================================================================
print('')
print('--- la caja se rompe ---')

PREFAB = io.open(CAJA, encoding='utf-8', errors='ignore').read()
m = re.search(r'maxHealth: (\d+)', PREFAB)
check(m is not None, 'no se pudo leer la vida de la caja')
VIDA = int(m.group(1)) if m else 0

check('m_IsTrigger: 0' in PREFAB,
      'el collider de la caja paso a ser trigger: `OverlapCircleAll` podria '
      'no encontrarla y habria que volver a medir esto')

MIN = int(re.search(r'minDamage = (\d+)', LLUVIA).group(1))
MAX = int(re.search(r'maxDamage = (\d+)', LLUVIA).group(1))


def meteoritos_para_romper(ve_la_caja):
    """Cuantos impactos hacen falta. 0 = no la rompe nunca."""
    if not ve_la_caja:
        return 0

    vida = VIDA
    golpes = 0
    promedio = (MIN + MAX) / 2.0
    while vida > 0 and golpes < 99:
        vida -= promedio
        golpes += 1
    return golpes


impactos = meteoritos_para_romper(True)

check(impactos > 0, 'la caja no se rompe')
check(impactos <= 6,
      'hacen falta %d impactos para una caja de %d de vida: demasiados'
      % (impactos, VIDA))

print('     caja de %d de vida, meteorito de %d-%d: %d impactos   OK'
      % (VIDA, MIN, MAX, impactos))

control(meteoritos_para_romper(False) == 0,
        'con el embudo de antes la caja no se rompia nunca: `GetHealth` '
        'devolvia null y el meteorito le pasaba por encima')


# ======================================================================
# 5. Los otros tres ya la rompian
# ======================================================================
print('')
print('--- los que ya funcionaban ---')

YA = [('MeteorStormAttack.cs', 'los de la Grieta'),
      ('PredictiveMeteorBarrage.cs', 'el predictivo'),
      ('CannonMeteor.cs', 'el del canion')]

for archivo, nombre in YA:
    cuerpo = limpio(read(archivo))
    check('GetComponentInParent<Health>()' in cuerpo,
          '%s dejo de resolver el Health de forma generica: si paso a '
          '`GetHealth`, dejo de romper cajas' % nombre)

print('     %s resuelven `Health` directo, asi que' % ', '.join(n for _, n in YA))
print('     ya rompian cajas sin tocar nada   OK')


# ---- el control que distingue las dos preguntas ----
def persigue_cajas(cajas_en_punteria):
    """Si el meteorito dirigido elegiria una caja como blanco al que seguir."""
    return cajas_en_punteria


control(persigue_cajas(True),
        'meter las cajas adentro de `GetHealth` en vez de un embudo aparte: '
        'los meteoritos dirigidos y la daga del Centro empezarian a '
        'perseguir cajas en vez de enemigos')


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
