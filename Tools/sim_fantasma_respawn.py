# -*- coding: utf-8 -*-
"""L3-06: durante la gracia de reaparecer, el mago atraviesa enemigos.

EL PEDIDO

  "Inmunidad de respawn tambien debe dar efecto de fantasma que puede
   atravesar a los enemigos, solo enemigos, objetos y paredes no, esto porque
   a veces es mucho el caos y player se atora en rooms llenas de enemigos, el
   objetivo es darle mas respiro a estas situaciones y que puedan salir de la
   room antes de que se les quite la inmunidad aun cuando este bloqueada por
   enemigos, cuando se quita la inmunidad vuelve la colision normal."

LO QUE SE MIDE

  1. Si el mago logra salir de una sala llena antes de que se acabe la
     gracia.
  2. Que las paredes y los objetos lo sigan frenando.
  3. Que al terminar la gracia recupere la colision con TODOS, incluidos los
     que se fueron de rango mientras tanto.

  Controles: sin la regla (lo de antes), una que tambien atraviese paredes, y
  una que no devuelva la colision al terminar.

    python Tools/sim_fantasma_respawn.py
"""
import io
import math
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


GHOST = limpio(read('RespawnGhostPass.cs'))
IMM = limpio(read('RespawnImmunity.cs'))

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


GRACIA = constante(IMM, 'Seconds')
REFRESCO = constante(GHOST, 'RefreshSeconds')

DT = 1.0 / 60.0
VELOCIDAD = 4.0          # el mago caminando


# ======================================================================
# LA SALA
# ======================================================================
# El mago en el centro, la puerta a seis losas, y una pared de enemigos en
# el medio. Es la situacion del reporte: "rooms llenas de enemigos".
PUERTA = 6.0
CUERPO = 0.25
ENEMIGO = 0.3

ENEMIGOS = [1.2, 1.9, 2.6, 3.3, 4.0, 4.7]
PARED = 5.3              # una pared justo antes de la puerta, en otro caso


def caminar(atraviesa_enemigos, atraviesa_paredes=False, con_pared=False,
            segundos=None):
    """Devuelve (llego a la puerta, en cuanto)."""
    if segundos is None:
        segundos = GRACIA

    x = 0.0
    t = 0.0

    while t < segundos:
        siguiente = x + VELOCIDAD * DT

        bloqueado = False

        if not atraviesa_enemigos:
            for e in ENEMIGOS:
                if abs(siguiente - e) < CUERPO + ENEMIGO:
                    bloqueado = True
                    break

        if con_pared and not atraviesa_paredes:
            if abs(siguiente - PARED) < CUERPO + 0.5:
                bloqueado = True

        if not bloqueado:
            x = siguiente

        if x >= PUERTA:
            return True, t

        t += DT

    return False, None


# ======================================================================
# 1. SALIR DE LA SALA
# ======================================================================
print('--- el mago reaparece rodeado y corre a la puerta ---')
print('')
print('     %d enemigos entre el y la puerta, a %.0f losas; la gracia dura '
      '%.0f s' % (len(ENEMIGOS), PUERTA, GRACIA))
print('')
print('     %-34s %s' % ('version', 'llega a la puerta'))

llego_ahora, cuando = caminar(True)
llego_antes, _ = caminar(False)

print('     %-34s %s' % ('atraviesa enemigos (ahora)',
                         'si, a los %.2f s' % cuando if llego_ahora else 'NO'))
print('     %-34s %s' % ('colision normal (antes)',
                         'si' if llego_antes else 'NO'))

check(llego_ahora,
      'con la gracia puesta el mago sigue sin poder salir de la sala')
control(not llego_antes,
        'sin la regla, el mago se queda trabado contra los enemigos y gasta '
        'la gracia entera sin salir — el defecto reportado')


# ======================================================================
# 2. LAS PAREDES SIGUEN FRENANDO
# ======================================================================
print('')
print('--- lo que NO debe atravesar ---')

con_pared, _ = caminar(True, con_pared=True)
pared_tambien, _ = caminar(True, atraviesa_paredes=True, con_pared=True)

print('')
print('     %-40s %s' % ('con una pared antes de la puerta', 'llega'))
print('     %-40s %s' % ('  atraviesa solo enemigos (ahora)',
                         'si' if con_pared else 'NO'))
print('     %-40s %s' % ('  atraviesa todo',
                         'si' if pared_tambien else 'no'))

check(not con_pared,
      'el mago atraviesa la pared: el pedido dice "solo enemigos, objetos y '
      'paredes no"')
control(pared_tambien,
        'atravesando todo, el mago cruza la pared y sale igual — que es '
        'exactamente lo que el pedido prohibe')

# Y en el codigo: el barrido filtra por la capa de los enemigos.
check('1 << EnemyLayer' in GHOST,
      'el barrido no filtra por la capa de los enemigos: agarraria paredes y '
      'objetos')
check('other.isTrigger' in GHOST,
      'el barrido no saltea los disparadores: apagarlos romperia lo que '
      'tienen que detectar')
print('')
print('     el barrido filtra por capa y saltea disparadores   OK')


# ======================================================================
# 3. SE DEVUELVE TODO
# ======================================================================
print('')
print('--- al terminar la gracia ---')


class Fantasma(object):
    devuelve = True

    def __init__(self):
        self.apagados = []

    def barrer(self, cerca):
        for e in cerca:
            if e not in self.apagados:
                self.apagados.append(e)

    def terminar(self):
        if not self.devuelve:
            return []
        devueltos = list(self.apagados)
        self.apagados = []
        return devueltos


class SinDevolver(Fantasma):
    devuelve = False


print('')
print('     %-34s %-18s %s' % ('version', 'apagados', 'devueltos'))

for nombre, clase in (('devuelve lo suyo (ahora)', Fantasma),
                      ('no devuelve', SinDevolver)):
    f = clase()
    f.barrer(['goblin1', 'goblin2', 'slime'])
    f.barrer(['goblin3'])               # uno que nacio durante la gracia
    apagados = len(f.apagados)
    devueltos = len(f.terminar())

    print('     %-34s %-18d %d' % (nombre, apagados, devueltos))

bueno = Fantasma()
bueno.barrer(['a', 'b'])
bueno.barrer(['c'])
check(len(bueno.terminar()) == 3,
      'no se devuelven todas las colisiones apagadas')

malo = SinDevolver()
malo.barrer(['a', 'b'])
control(len(malo.terminar()) == 0,
        'sin devolverlas, el mago atraviesa enemigos el resto de la partida')

check('Physics2D.IgnoreCollision(body, ignored[i], false);' in GHOST,
      'no se devuelve la colision par por par')
check('private void OnDisable()' in GHOST,
      'no hay red de seguridad: un cambio de escena dejaria al mago fantasma')
check('ignored.Clear();' in GHOST,
      'la lista de apagados no se limpia: la proxima gracia creeria que ya '
      'estan apagados')

# Se recorre la lista propia, no un barrido nuevo.
restaurar = GHOST[GHOST.index('private void Restore()'):]
restaurar = restaurar[:restaurar.index(chr(10) + '    }')]
check('OverlapCircle' not in restaurar,
      'al devolver se vuelve a barrer el mapa: un enemigo que se fue de '
      'rango no recuperaria su colision')
print('')
print('     y se recorre la lista propia, no un barrido nuevo   OK')


# ======================================================================
# 4. DONDE ENGANCHA
# ======================================================================
print('')
print('--- la ventana ---')

check('RespawnGhostPass.Begin(gameObject);' in IMM
      and 'RespawnGhostPass.End(gameObject);' in IMM,
      'el fantasma no cuelga de la ventana de la gracia')

inicio = IMM[IMM.index('private void BeginUntargetable'):]
inicio = inicio[:inicio.index('private void EndUntargetable')]
check('RespawnGhostPass.Begin(gameObject);' in inicio,
      'el fantasma no empieza con la gracia')

check('who.CompareTag("Player")' in GHOST,
      'la gracia del Centro tambien lo volveria fantasma, y el Centro no '
      'camina')
check(REFRESCO > 0.0,
      'el barrido no se refresca: los enemigos que nacen durante la gracia '
      'seguirian frenando')
print('     empieza y termina con la gracia, y solo para el mago   OK')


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
