# -*- coding: utf-8 -*-
"""L2-22: el fuego magico atrapa al mago, y lo suelta.

EL PEDIDO

  - "Cuando la energia purpura explote cerca y atrape al jugador, debe quedar
     inmovilizado durante el efecto (...) La inmovilizacion debe usar el
     propietario actual de control/estados para bloquear el movimiento sin
     deshabilitar el objeto del jugador, su collider, salud, animacion de
     dano, recepcion de ataques enemigos ni la UI. Si el diseno existente
     permite apuntar/atacar mientras esta inmovilizado, conservarlo; no
     bloquear mas controles que los necesarios para no moverse."
  - "Mientras dure el atrapamiento, el dano del propio campo purpura contra
     Player se aplica una vez cada 3 segundos, no en cada frame ni con la
     cadencia del fuego rojo normal."
  - "Evitar coroutines duplicadas si varias celdas 3x3 le aplican a la vez:
     una exposicion del mismo campo debe ser un solo estado continuo."
  - "El efecto debe terminar cuando finalice el tiempo/instancia de fuego que
     lo origino, Player salga legitimamente por una fuerza externa o cambie de
     escena/muera."

LO QUE SE MIDE

  1. Cuantas veces le pega el campo mientras lo tiene agarrado.
  2. Como queda el contador del bloqueo despues de que las nueve celdas del
     3x3 se apagan.
  3. Cuando recupera las piernas en cuatro finales distintos: el campo se
     apaga, un empujon lo saca, se muere, cambia de escena.

  Controles: el tic generico del fuego rojo (0.6 s) y la version que apila un
  bloqueo por celda, los dos pasados por LA MISMA medicion.

    python Tools/sim_fuego_atrapa.py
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


TRAP = limpio(read('PurpleFireTrap.cs'))
FIRE = limpio(read('FirePatch.cs'))
LOCK = limpio(read('PlayerInputLock.cs'))
PLAYER = limpio(read('PlayerController.cs'))
PURPLE = limpio(read('SkeletonPurpleFire.cs'))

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


def constante(src, nombre, tipo=float):
    m = re.search(r'\b' + nombre + r'\s*=\s*(-?[0-9.]+)f?', src)
    assert m, 'no esta ' + nombre
    return tipo(m.group(1))


DT = 1.0 / 60.0

INTERVALO = constante(TRAP, 'DamageInterval')
TOPE = constante(TRAP, 'MaxSeconds')
TIC_ROJO = constante(PURPLE, 'TickInterval')
m = re.search(r'FlameLifeRange\s*=\s*new Vector2\(([^)]*)\)', PURPLE)
VIDA_MIN, VIDA_MAX = [float(x.strip().rstrip('f')) for x in m.group(1).split(',')]


# ======================================================================
# EL MODELO
# ======================================================================
class Bloqueo(object):
    """`PlayerInputLock`: dos contadores, uno de todo y otro de las piernas."""

    def __init__(self):
        self.todo = 0
        self.piernas = 0

    @property
    def camina(self):
        return self.todo <= 0 and self.piernas <= 0

    @property
    def apunta(self):
        return self.todo <= 0


class Atrapamiento(object):
    """`PurpleFireTrap`: se estira, no se apila."""

    apila = False

    def __init__(self, bloqueo):
        self.bloqueo = bloqueo
        self.restante = 0.0
        self.agarrado = 0.0
        self.reloj = 0.0
        self.tomado = False
        self.terminado = False
        self.mordidas = 0

    def aplicar(self, segundos):
        if self.terminado:
            return

        self.restante = max(self.restante, segundos)

        if self.tomado and not self.apila:
            return

        self.bloqueo.piernas += 1
        if self.tomado:
            return

        self.tomado = True
        self.morder()

    def morder(self):
        self.reloj = INTERVALO
        self.mordidas += 1

    def paso(self, dt, sigue_en_fuego):
        if self.terminado or not self.tomado:
            return

        self.restante -= dt
        self.agarrado += dt

        if self.restante <= 0.0 or self.agarrado >= TOPE or not sigue_en_fuego:
            self.terminado = True
            self.bloqueo.piernas = max(0, self.bloqueo.piernas - 1)
            return

        self.reloj -= dt
        if self.reloj <= 0.0:
            self.morder()


class Apilador(Atrapamiento):
    """El control: un bloqueo por celda, como si cada llama tomara el suyo."""

    apila = True


def escena(clase, celdas=9, vida=4.0, empujon_en=None, segundos=12.0,
           tic_generico=False):
    """El 3x3 cae encima del mago y las nueve celdas le aplican cada cuadro."""
    bloqueo = Bloqueo()
    trampa = clase(bloqueo)

    llamas = [vida] * celdas
    afuera = False
    t = 0.0
    golpes_genericos = 0
    reloj_generico = 0.0
    libre_en = None

    while t < segundos:
        if empujon_en is not None and abs(t - empujon_en) < DT / 2:
            afuera = True

        vivas = [v for v in llamas if v > 0.0]
        tocando = bool(vivas) and not afuera

        if tocando:
            for v in vivas:
                trampa.aplicar(v)

            if tic_generico:
                reloj_generico -= DT
                if reloj_generico <= 0.0:
                    reloj_generico = TIC_ROJO
                    golpes_genericos += 1

        trampa.paso(DT, tocando)

        if libre_en is None and t > 0.0 and bloqueo.camina and trampa.tomado:
            libre_en = t

        llamas = [v - DT for v in llamas]
        t += DT

    return bloqueo, trampa, libre_en, golpes_genericos


# ======================================================================
# 1. CADA CUANTO LE PEGA
# ======================================================================
print('--- el mago parado adentro del 3x3 ---')
print('     el campo vive %.1f-%.1f s; la medicion usa 4.0' % (VIDA_MIN, VIDA_MAX))
print('')

_, atrapado, _, genericos = escena(Atrapamiento, tic_generico=True)

print('     %-34s %s' % ('version', 'golpes en 4 s'))
print('     %-34s %d' % ('tic del fuego rojo (%.1f s)' % TIC_ROJO, genericos))
print('     %-34s %d' % ('atrapamiento (%.0f s)' % INTERVALO, atrapado.mordidas))

esperado = 1 + int(4.0 / INTERVALO)
check(atrapado.mordidas <= esperado,
      'le pega %d veces en cuatro segundos y el pedido dice una cada %.0f'
      % (atrapado.mordidas, INTERVALO))
check(atrapado.mordidas >= 2,
      'le pega %d vez sola: el campo tiene que morder al agarrarlo y otra vez '
      'a los %.0f s' % (atrapado.mordidas, INTERVALO))
control(genericos > atrapado.mordidas,
        'con el tic del fuego rojo le pegaria %d veces en vez de %d: %.1fx mas '
        'por estar clavado y sin poder salir'
        % (genericos, atrapado.mordidas, genericos / float(atrapado.mordidas)))

# Y el campo no le cobra ADEMAS su tic normal.
check('if (PurpleFireTrap.Holds(player.gameObject)) continue;' in FIRE,
      'el tic generico del campo sigue corriendo sobre el mago atrapado: '
      'cobraria dos veces')
check('PurpleFireTrap.Apply(player.gameObject, lifeRemaining, minDamage, maxDamage);'
      in FIRE,
      'el campo magico no arranca el atrapamiento')
print('     y el tic de 0.6 s del campo no se le suma   OK')


# ======================================================================
# 2. NUEVE CELDAS, UN SOLO ESTADO
# ======================================================================
print('')
print('--- las nueve celdas del 3x3 aplicandole a la vez ---')
print('')
print('     %-34s %-16s %s' % ('version', 'bloqueos', 'camina al final'))

for nombre, clase in (('un estado estirado (ahora)', Atrapamiento),
                      ('un bloqueo por celda', Apilador)):
    bloqueo, trampa, _, _ = escena(clase)
    print('     %-34s %-16d %s' % (nombre, bloqueo.piernas,
                                   'si' if bloqueo.camina else 'NO'))

bloqueo, trampa, libre, _ = escena(Atrapamiento)
check(bloqueo.piernas == 0 and bloqueo.camina,
      'quedaron %d bloqueos tomados despues de apagarse el campo: el mago no '
      'vuelve a caminar nunca' % bloqueo.piernas)

bloqueo_malo, _, _, _ = escena(Apilador)
control(not bloqueo_malo.camina,
        'tomando un bloqueo por celda quedan %d sin devolver y el mago se '
        'queda clavado para siempre' % bloqueo_malo.piernas)

check('if (trap != null && trap.finished) return;' in TRAP,
      'una llama que corre su Update despues de soltarse el atrapamiento lo '
      'vuelve a estirar: pediria un bloqueo que nadie devuelve')
print('')
print('     y el que ya se solto no se vuelve a tomar en el mismo cuadro   OK')


# ======================================================================
# 3. LOS CUATRO FINALES
# ======================================================================
print('')
print('--- cuando recupera las piernas ---')
print('')
print('     %-40s %s' % ('final', 'queda libre'))

_, _, por_campo, _ = escena(Atrapamiento, vida=4.0)
print('     %-40s a los %.1f s' % ('el campo se apaga (vive 4.0 s)', por_campo))
check(abs(por_campo - 4.0) < 0.2,
      'el campo se apaga a los 4.0 s y el mago queda libre a los %.1f'
      % por_campo)

_, _, por_empujon, _ = escena(Atrapamiento, vida=4.0, empujon_en=1.5)
print('     %-40s a los %.1f s' % ('un empujon lo saca a los 1.5 s', por_empujon))
check(abs(por_empujon - 1.5) < 0.1,
      'lo sacaron del campo a los 1.5 s y recupero las piernas a los %.1f: '
      'quedaria clavado sobre piso limpio' % por_empujon)

# El reloj es un TOPE, no la condicion. Un campo mas largo que el tope se
# suelta igual.
_, _, por_tope, _ = escena(Atrapamiento, vida=1800.0, segundos=40.0)
print('     %-40s a los %.1f s' % ('un campo de media hora (tope %.0f s)' % TOPE,
                                   por_tope))
check(por_tope <= TOPE + 0.2,
      'con un campo de media hora el mago queda atrapado %.1f s: el tope de '
      '%.0f no esta actuando' % (por_tope, TOPE))

# Y EL TOPE NO PUEDE SER EL RELOJ QUE EL CAMPO REFRESCA. Es el bug que
# tenia esto: `remaining` se recortaba al tope en cada llamada, pero la
# llamada era cada cuadro, asi que el recorte no media nada.
class Topeado(Atrapamiento):
    """El control: el tope aplicado sobre el reloj que el campo refresca."""

    def aplicar(self, segundos):
        if self.terminado:
            return

        self.restante = min(max(self.restante, segundos), TOPE)

        if self.tomado:
            return

        self.bloqueo.piernas += 1
        self.tomado = True
        self.morder()

    def paso(self, dt, sigue_en_fuego):
        if self.terminado or not self.tomado:
            return

        self.restante -= dt

        if self.restante <= 0.0 or not sigue_en_fuego:
            self.terminado = True
            self.bloqueo.piernas = max(0, self.bloqueo.piernas - 1)
            return

        self.reloj -= dt
        if self.reloj <= 0.0:
            self.morder()


_, _, por_tope_malo, _ = escena(Topeado, vida=1800.0, segundos=40.0)
control(por_tope_malo is None or por_tope_malo > TOPE + 0.2,
        'recortando al tope el mismo reloj que el campo refresca cada cuadro, '
        'el tope no mide nada: el mago sigue atrapado a los 40 s')

# Morir y cambiar de escena: `OnDisable`, la misma red que `ShockStun`.
check('private void OnDisable()' in TRAP and TRAP.count('Release();') >= 2,
      'no hay red de seguridad en `OnDisable`: morir o recargar dejaria al '
      'mago sin piernas')
check('movementHolds = 0;' in LOCK,
      '`ReleaseAll` no limpia el bloqueo de piernas: sobreviviria a un cambio '
      'de escena')
print('     morir o cambiar de escena: lo suelta `OnDisable`   OK')


# ======================================================================
# 4. LO QUE **NO** SE BLOQUEA
# ======================================================================
print('')
print('--- que puede hacer mientras esta atrapado ---')

b = Bloqueo()
t = Atrapamiento(b)
t.aplicar(4.0)

print('')
print('     %-28s %-12s %s' % ('', 'camina', 'apunta y dispara'))
print('     %-28s %-12s %s' % ('atrapado (ahora)',
                               'si' if b.camina else 'no',
                               'si' if b.apunta else 'NO'))

b2 = Bloqueo()
b2.todo += 1                       # lo que hace `ShockStun`
print('     %-28s %-12s %s' % ('con el bloqueo entero',
                               'si' if b2.camina else 'no',
                               'si' if b2.apunta else 'NO'))

check(not b.camina, 'atrapado y caminando: no esta inmovilizado')
check(b.apunta,
      'atrapado y sin poder disparar: el pedido dice "no bloquear mas '
      'controles que los necesarios para no moverse"')
control(not b2.apunta,
        'tomando `PlayerInputLock` entero (lo que hace la electrocucion) el '
        'mago tampoco podria apuntar ni disparar')

check('public static bool AllowsMovement => Allows && movementHolds <= 0;' in LOCK,
      'el permiso de caminar no sale del mismo lugar que el de actuar')
# SE MIDE LA RELACION Y NO LA LINEA. El anulado dejo de ser de una sola linea
# cuando se le agrego la excepcion del pad de la ventanita (que mueve al mago
# con el libro abierto, ver `PlayerInputLock.AllowsEscortMovement`); lo que
# importa sigue siendo lo mismo: que consulte el permiso de piernas y que
# ponga el input en cero.
check('!PlayerInputLock.AllowsMovement' in PLAYER,
      'el jugador no consulta el bloqueo de piernas')
check('moveInput = Vector2.zero;' in PLAYER,
      'el bloqueo de piernas ya no pone el input en cero')

# Y se anula el INPUT, que es de donde nace tambien el paso de cuadricula.
pos_anula = PLAYER.index('!PlayerInputLock.AllowsMovement')
pos_curse = PLAYER.index('moveInput = RiftCurse.TransformInput(moveInput);')
check(pos_curse < pos_anula,
      'se anula el input ANTES de la maldicion: el paso borracho podria '
      'devolverle movimiento a partir de un cero')
print('     se le cae tambien el paso de cuadricula, que nace del mismo input   OK')

# NO TOCA EL COLOR DEL CUERPO: ese campo tiene dueno.
check('body.color' not in TRAP and 'SpriteRenderer' not in TRAP,
      'el atrapamiento escribe el color del mago: ese campo ya tiene dueno '
      '(`ShadowForm` el RGB, `RespawnImmunity` el alfa)')
check('IsInvulnerable' not in TRAP,
      'el atrapamiento toca la invulnerabilidad en vez de dejarsela a '
      '`TakeDamage`')
print('     no toca el color del cuerpo ni la invulnerabilidad   OK')


# ======================================================================
# 5. SOLO EL MAGO
# ======================================================================
print('')
print('--- los enemigos ---')

check('if (player.GetComponent<PlayerController>() == null) return;' in TRAP,
      'el atrapamiento se le puede aplicar a un enemigo: el pedido dice que '
      'es exclusivo de Player')

# Y la regla de L2-03 sigue tal cual para ellos.
check('if (hit.GetComponentInParent<FireImmune>() != null) continue;' in FIRE,
      'se perdio la inmunidad al fuego del enemigo prendido (L2-03)')
check('if (enemy != null) enemy.IgniteAsFireWalker();' in FIRE,
      'se perdio la transformacion del enemigo que cruza el fuego (L2-03)')

# El fuego normal: el empujon y su tic siguen donde estaban.
check('RepelPlayerOnce(player);' in FIRE,
      'se perdio el empujon del fuego normal')
bifurca = FIRE[FIRE.index('private void RepelPlayerWhoWalksIntoFire'):]
bifurca = bifurca[:bifurca.index('private static void RepelPlayerOnce')]
pos_trap = bifurca.index('PurpleFireTrap.Apply')
pos_repel = bifurca.index('RepelPlayerOnce(player);')
check(pos_trap < pos_repel and 'continue;' in bifurca[pos_trap:pos_repel],
      'el campo magico atrapa Y ADEMAS empuja: el mago reboteria adentro de '
      'un campo del que no puede salir')
print('     el fuego rojo empuja como siempre; solo el magico atrapa   OK')

# La medida de agarrar y la de soltar son LA MISMA.
check('public static bool MagicFireHolds(PlayerController player)' in FIRE,
      'no hay una consulta de "¿lo tiene agarrado el fuego magico?"')
check('if (patch == null || !patch.DevoursLightArrows) continue;' in FIRE,
      'la consulta del atrapamiento no filtra por fuego magico: el fuego rojo '
      'tambien lo dejaria clavado')
check('!FirePatch.MagicFireHolds(GetComponent<PlayerController>())' in TRAP,
      'el atrapamiento no se sostiene con la misma medida con la que empieza')
print('     empieza y se sostiene con la misma medida (el hull visible)   OK')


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
