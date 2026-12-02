# -*- coding: utf-8 -*-
"""El candado de la recogida no puede quedarse colgado.

EL REPORTE

  "Bug: me quito la posibilidad de recoger el loot. Empece la partida normal
   y de repente player ya no pudo recoger ningun tipo de loot del suelo, abri
   cofre y tampoco, paso por encima y mantiene el loot ahi sin agarrarlo."

LA CAUSA

  `PickupBase` tiene un candado global para pausar la recogida
  (`collectionHolds`, ESTATICO). El unico que lo toma es
  `PlayerDeathHandler`, al morir, y lo suelta en `HandleRetryConfirmed` — o
  sea SOLO si el jugador confirma reintentar.

  El par esta cuidado por `lootPausedByDeath`, que es DE INSTANCIA. Esa es la
  grieta: si el jugador se destruye y se vuelve a crear mientras esta
  suspendido —recargar la escena, cambiar de piso— la instancia nueva arranca
  con la bandera en false y nadie suelta el hold. El contador se queda en uno
  para el resto de la partida.

  Y encaja con el sintoma: no se recoge NADA, ni del piso ni de un cofre,
  porque el candado es uno solo y esta antes de todo.

LO QUE SE MIDE

  Se reproduce la maquina de estados —tomar, destruir al dueño, crear otro—
  y se comprueba que la recogida vuelva. El control es el par de antes, que
  deja el contador en uno.

    python Tools/sim_recogida_trabada.py
"""
import io
import os

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


DEATH = read('PlayerDeathHandler.cs')
PICKUP = read('PickupBase.cs')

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
# La maquina de estados, reproducida
# ======================================================================

class Mundo(object):
    """El contador estatico de `PickupBase`."""

    def __init__(self):
        self.holds = 0

    @property
    def puede_recoger(self):
        return self.holds <= 0


class Jugador(object):
    """Una instancia de `PlayerDeathHandler`.

    `limpia_al_nacer` y `suelta_al_morir` son las dos redes nuevas."""

    def __init__(self, mundo, limpia_al_nacer, suelta_al_morir):
        self.mundo = mundo
        self.suelta_al_morir = suelta_al_morir
        self.pausado = False                  # `lootPausedByDeath`, de INSTANCIA

        if limpia_al_nacer:
            mundo.holds = 0                   # `ResumeAllCollection` en Awake

    def muere(self):
        if self.pausado:
            return
        self.pausado = True
        self.mundo.holds += 1                 # `SuspendCollection`

    def reintenta(self):
        if not self.pausado:
            return
        self.pausado = False
        self.mundo.holds = max(0, self.mundo.holds - 1)

    def destruir(self):
        if self.suelta_al_morir:
            self.reintenta()                  # `OnDestroy`


def secuencia(limpia, suelta):
    """Muere, se recarga la escena antes de reintentar, nace otro."""
    mundo = Mundo()

    uno = Jugador(mundo, limpia, suelta)
    uno.muere()
    assert not mundo.puede_recoger, 'al morir tiene que pausarse'

    # La escena se recarga sin pasar por "reintentar".
    uno.destruir()

    Jugador(mundo, limpia, suelta)

    return mundo.puede_recoger


print('--- la secuencia del reporte ---')
print('     morir, recargar la escena sin reintentar, y volver a nacer')
print('')
print('     %-26s %s' % ('redes puestas', 'se puede recoger'))

for limpia, suelta, nombre in (
        (False, False, 'ninguna (lo de antes)'),
        (True, False, 'solo limpiar al nacer'),
        (False, True, 'solo soltar al morir'),
        (True, True, 'las dos (ahora)')):
    print('     %-26s %s' % (nombre, 'si' if secuencia(limpia, suelta) else 'NO'))

check(secuencia(True, True),
      'con las dos redes el loot sigue sin poder recogerse')

control(not secuencia(False, False),
        'sin ninguna red, el contador se queda en uno y no se recoge nada '
        'para el resto de la partida — el bug reportado')


# ======================================================================
# Y que las redes esten de verdad
# ======================================================================
print('')
print('--- las dos redes ---')

awake = DEATH[DEATH.index('private void Awake()'):]
awake = awake[:awake.index('health = GetComponent<Health>();')]

check('PickupBase.ResumeAllCollection();' in awake,
      '`Awake` no suelta la pausa de la vida anterior')

# Y sus dos hermanas ya estaban ahi: la del loot era la que faltaba.
hermanas = [n for n in ('OverlaySpeechBubble.ResumeAfterGameOver();',
                        'AbilityUnlockBanner.ResumeAfterGameOver();')
            if n in awake]
print('     en `Awake` se sueltan: %d supresiones globales' % (len(hermanas) + 1))
check(len(hermanas) == 2,
      'desaparecio alguna de las otras dos supresiones que `Awake` ya '
      'soltaba: eran el precedente')

check('private void OnDestroy()' in DEATH
      and 'ResumeLootAfterDeath();' in DEATH[DEATH.index('private void OnDestroy()'):],
      'la pausa puede sobrevivir a su dueño: nadie la suelta al destruirlo')

# Idempotente, o una muerte normal soltaria dos veces y el contador bajaria
# de cero.
check('if (!lootPausedByDeath) return;' in DEATH,
      'soltar no es idempotente: con `OnDestroy` ademas del camino normal, '
      'una muerte soltaria dos veces')
check('if (collectionHolds < 0) collectionHolds = 0;' in PICKUP,
      'el contador puede quedar en negativo, y entonces una pausa de verdad '
      'no pausaria nada')

print('     limpia al nacer, suelta al morir, y las dos son idempotentes   OK')


# ======================================================================
# El candado sigue sirviendo para lo que existe
# ======================================================================
print('')
print('--- la pausa sigue funcionando ---')

mundo = Mundo()
vivo = Jugador(mundo, True, True)
vivo.muere()
check(not mundo.puede_recoger,
      'al morir el loot ya no se pausa: el iman levantaria la energia que '
      'el cuerpo acaba de escupir')

vivo.reintenta()
check(mundo.puede_recoger, 'al reintentar no se devuelve la recogida')

print('     al morir pausa, al reintentar devuelve   OK')

# Y el orden importa: la pausa se toma ANTES de escupir la energia.
pos_pausa = DEATH.index('PauseLootForDeath();')
pos_spill = DEATH.index('DeathEnergyBurst.Spill(')
check(pos_pausa < pos_spill,
      'la pausa se toma despues de escupir la energia: el iman la levantaria '
      'en el mismo cuadro en que aparece')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 1:
    print('RESULTADO: OK (el nuevo pasa, el control falla)')
else:
    print('RESULTADO: MAL')
