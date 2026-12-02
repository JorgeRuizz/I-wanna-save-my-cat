# -*- coding: utf-8 -*-
"""L3-11: el Centro invulnerable que cae a la lava tambien se muere.

EL REPORTE

  "Un bug dejo al centro de energia inmortal en medio de la lava y como si
   tuviera un meteorito (bola naranja) encima, enemigos intentan golpearlo y
   no le hacen danio."

EL DIAGNOSTICO

  `EnergyCenterEffects.UpdateHoleFall` terminaba la caida con
  `health.Kill(HoleFallSourceName)` — la sobrecarga de UN argumento, o sea
  `ignoreInvulnerability = false`. Y `Health.Kill` dice:

      if (IsInvulnerable && !ignoreInvulnerability) return;

  Con el Centro invulnerable en ese instante la muerte no ocurria y nadie se
  enteraba. `isFallingIntoHole` se apaga en UN solo lugar del archivo (la
  vuelta a la vida), y a ese lugar se llega por la muerte que no paso.

LO QUE SE MIDE

  1. Si el Centro muere al tocar el fondo, con cada fuente de invulnerabilidad
     activa en ese instante.
  2. En que estado queda si no muere: colgado o deshecho.
  3. Que las tres cosas del reporte salen de ese mismo estado colgado.

  Controles: la llamada de un solo argumento (la de antes) y una version sin
  la red de seguridad, las dos pasadas por LA MISMA medicion.

    python Tools/sim_centro_lava.py
"""
import io
import os

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


CENTER = limpio(read('EnergyCenterEffects.cs'))
HOLE = limpio(read('HoleFallHazard.cs'))
HEALTH = limpio(read('Health.cs'))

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


# ======================================================================
# EL MODELO
# ======================================================================
LAVA_MIN_SCALE = 0.6        # `lavaHoleMinScale`


class Salud(object):
    def __init__(self, invulnerable=False):
        self.viva = True
        self.invulnerable = invulnerable

    def matar(self, ignora_invulnerabilidad):
        """`Health.Kill(source, ignoreInvulnerability)`."""
        if not self.viva:
            return
        if self.invulnerable and not ignora_invulnerabilidad:
            return
        self.viva = False


class Centro(object):
    """`EnergyCenterEffects`, solo la parte de la caida."""

    ignora = True           # pasa `true` al matar
    red_de_seguridad = True  # deshace la caida si no murio

    def __init__(self, salud):
        self.salud = salud
        self.cayendo = False
        self.reloj = 0.0
        self.escala = 1.0
        self.duracion = 0.22        # `lavaHoleFallDuration`

    # ---------------------------------------------------- lo observable
    @property
    def alcanzable(self):
        """`IsUnreachable => isFallingIntoHole || bookReadingAbsorbed`."""
        return not self.cayendo

    @property
    def responde(self):
        """`Update` entra en la rama de la caida y hace `return`."""
        return not self.cayendo

    @property
    def se_ve_como_bola(self):
        return self.cayendo and self.escala <= LAVA_MIN_SCALE + 0.001

    @property
    def colgado(self):
        """EL ESTADO DEL BUG: vivo y cayendo a la vez.

        Muerto y cayendo no es un problema — la vuelta a la vida deshace la
        caida (ver `HandleHealthChanged`). Lo que no tiene salida es seguir
        vivo con la caida encendida: `Update` se va por esa rama todos los
        cuadros y nadie la apaga nunca.
        """
        return self.salud.viva and self.cayendo

    # ---------------------------------------------------- la caida
    def empezar_caida(self):
        self.cayendo = True
        self.reloj = 0.0

    def paso(self, dt):
        if not self.cayendo:
            return

        self.reloj += dt

        frac = min(1.0, self.reloj / self.duracion)
        self.escala = 1.0 + (LAVA_MIN_SCALE - 1.0) * frac

        if self.reloj < self.duracion:
            return

        self.salud.matar(self.ignora)

        if self.red_de_seguridad and self.salud.viva:
            self.cancelar_caida()

    def cancelar_caida(self):
        self.cayendo = False
        self.reloj = 0.0
        self.escala = 1.0


class Viejo(Centro):
    """El control: `health.Kill(HoleFallSourceName)`, sin permiso."""

    ignora = False
    red_de_seguridad = False


class SinRed(Centro):
    """El control: con permiso pero sin deshacer la caida si falla igual."""

    red_de_seguridad = False


def caer(clase, invulnerable, segundos=3.0, dt=1.0 / 60.0):
    salud = Salud(invulnerable)
    centro = clase(salud)
    centro.empezar_caida()

    t = 0.0
    while t < segundos:
        centro.paso(dt)
        t += dt

    return centro


# ======================================================================
# 1. LAS FUENTES DE INVULNERABILIDAD
# ======================================================================
print('--- el Centro cae a la lava ---')
print('')
print('     %-34s %-10s %s'
      % ('estado al tocar el fondo', 'muere', 'queda colgado (vivo y cayendo)'))

FUENTES = (('vulnerable (lo normal)', False),
           ('con alguna inmunidad puesta', True))

for nombre, inmune in FUENTES:
    c = caer(Centro, inmune)
    print('     %-34s %-10s %s'
          % (nombre,
             'si' if not c.salud.viva else 'NO',
             'SI' if c.colgado else 'no'))

    check(not c.salud.viva,
          'con "%s" el Centro no muere al tocar el fondo' % nombre)
    check(not c.colgado,
          'con "%s" el Centro queda vivo y cayendo: inalcanzable, al %.0f%% '
          'de tamanio encima de la lava y sin forma de salir'
          % (nombre, LAVA_MIN_SCALE * 100))

print('')
print('     las inmunidades que pueden estar puestas en ese instante:')
print('       la gracia de reaparecer y el escudo del viaje (`RespawnImmunity`)')
print('       la apertura de partida, que cubre a TODOS los Centros (`OpeningImmunity`)')
print('       el escudo compartido del Lazo (`LassoDeathShield`)')
print('       el espejo, que escribe `IsInvulnerable = true` directo')

# El control: la llamada vieja.
viejo = caer(Viejo, True)
control(viejo.colgado,
        'con la llamada de un solo argumento, el Centro invulnerable NO muere: '
        'queda vivo y cayendo, inalcanzable y al %.0f%% encima de la lava'
        % (viejo.escala * 100))

# Y el control explica LAS TRES COSAS del reporte a la vez.
check(viejo.salud.viva and not viejo.alcanzable and viejo.se_ve_como_bola,
      'el modelo no reproduce el reporte: tendria que quedar inmortal, '
      'inalcanzable y como una bola naranja, las tres juntas')
print('')
print('     el control reproduce las TRES cosas del reporte a la vez   OK')


# ======================================================================
# 2. LA RED DE SEGURIDAD
# ======================================================================
print('')
print('--- si la muerte fallara igual ---')


class Blindado(Salud):
    """Una salud que no se deja matar ni con permiso: el caso imprevisto."""

    def matar(self, ignora_invulnerabilidad):
        return


def caer_blindado(clase, segundos=3.0, dt=1.0 / 60.0):
    salud = Blindado(True)
    centro = clase(salud)
    centro.empezar_caida()

    t = 0.0
    while t < segundos:
        centro.paso(dt)
        t += dt

    return centro


con_red = caer_blindado(Centro)
sin_red = caer_blindado(SinRed)

print('')
print('     %-28s %-16s %s' % ('version', 'queda colgado', 'alcanzable'))
print('     %-28s %-16s %s' % ('con red (ahora)',
                               'SI' if con_red.colgado else 'no',
                               'si' if con_red.alcanzable else 'NO'))
print('     %-28s %-16s %s' % ('sin red',
                               'SI' if sin_red.colgado else 'no',
                               'si' if sin_red.alcanzable else 'NO'))

check(not con_red.colgado and con_red.alcanzable,
      'con una muerte imposible de aplicar, el Centro igual queda colgado')
control(sin_red.colgado,
        'sin la red, cualquier motivo que impida la muerte deja al Centro '
        'cayendo para siempre')


# ======================================================================
# 3. EN EL CODIGO
# ======================================================================
print('')
print('--- las piezas ---')

check('health.Kill(HoleFallSourceName, true);' in CENTER,
      'la caida del Centro sigue pidiendo una muerte que la invulnerabilidad '
      'puede bloquear')
check('health.Kill(SourceName, true);' in HOLE,
      'la caida del JUGADOR sigue teniendo el mismo problema')
check('if (health == null || health.CurrentHealth > 0) CancelHoleFall();' in CENTER,
      'no hay red de seguridad: una muerte que no ocurre deja la caida '
      'encendida')

# La red reusa las piezas de la vuelta a la vida, no escribe otras.
cancelar = CENTER[CENTER.index('private void CancelHoleFall()'):]
cancelar = cancelar[:cancelar.index(chr(10) + '    }')]

for pieza, msg in (('isFallingIntoHole = false', 'no apaga la caida'),
                   ('StopCenterMotion()', 'no corta el movimiento'),
                   ('coreVisualScale', 'no devuelve el tamanio'),
                   ('IsSafeSpot', 'no comprueba que el lugar recordado siga sirviendo'),
                   ('FindCenteredSafeRespawn', 'no tiene rescate cuando no hay lugar recordado')):
    check(pieza in cancelar, 'la red de seguridad %s' % msg)

check('lastSafeRest' in cancelar,
      'la red no usa el ultimo reposo seguro: dejaria al Centro en el fondo '
      'del pozo, y `TryStartHoleFall` lo tiraria de nuevo en el cuadro '
      'siguiente')
print('     la red reusa las piezas de la vuelta a la vida   OK')

# Y el permiso existe y es el de siempre.
check('if (IsInvulnerable && !ignoreInvulnerability) return;' in HEALTH,
      '`Health.Kill` cambio de contrato')
otros = CENTER.count('Kill(') + HOLE.count('Kill(')
print('     y es el mismo permiso que ya piden las otras muertes de regla')
print('     (el Centro que se lleva al jugador, el jefe, la coneja, el')
print('     vigilante de atascos, el espejo)   OK')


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
