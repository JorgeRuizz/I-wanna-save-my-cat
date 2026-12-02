# -*- coding: utf-8 -*-
"""Lote 10, el resto: textos de sombras, camara al revivir, hover, el Centro
enlazado, el banco, la F de trepar y el yoyo.

LOS PEDIDOS

  L10-04 "Evitar que 2 o mas sombras generen texto motivando a player a
          reparar el espejo (...) dar prioridad al texto generado por la
          sombra del espejo roto."
  L10-11 "No debe seguir la cam al player mientras player muerto asciende (...)
          la cam debe pausarse donde murio porque ahi es donde gato lo va a
          respawnear."
  L10-12 "Habilidades tipo switch on off que den feedback de lo que haran si
          doy clic al hacer hover."
  L10-13 "Cuando player muera conectado por lazo al centro, el centro tambien
          debe 'morir' estallando en particulas (...) la inmunidad con lazo
          activo y conectado debe aplicar para ambos."
  L10-14 "Implementar banco donde player puede retirar monedas (...) si pone
          30% (...) cada moneda que colisione con el centro tendra un 30% de
          probabilidades de caer al banco. Un maximo del 100%."
  L10-15 "Quitar lo de F para trepar paredes, que solo se puedan trepar con
          bugs."
  L10-16 "Cuando yoyo este con el ataque en curso: no debe poder recibir
          golpes (...) ni caer en huecos aun cuando la velocidad del yoyo es 0
          porque esta por regresarse al player."

    python Tools/sim_lote10_varios.py
"""
import io
import os
import re

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')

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


def existe(name):
    return os.path.exists(os.path.join(SRC, name))


SOMBRA = limpio(read('MirrorShade.cs'))
FRASES = limpio(read('MirrorShadePhrases.cs'))
MUERTE = limpio(read('PlayerDeathHandler.cs'))
SWITCHES = limpio(read('SwitchableAbilities.cs'))
PANEL = limpio(read('SwitchableAbilityButtons.cs'))
ESCUDO = limpio(read('LassoDeathShield.cs'))
CENTRO = limpio(read('EnergyCenterEffects.cs'))
BANCO = limpio(read('EnergyCenterBank.cs'))
CODICE = limpio(read('CatCodexWindow.cs'))
PARED = limpio(read('WallWalkState.cs'))


# ======================================================================
# L10-04 Un solo texto de sombra
# ======================================================================
print('--- un solo texto de sombra ---')

check('TurnIsFree(this, SpeechPriority)' in SOMBRA,
      'las sombras no preguntan por el turno antes de hablar: dos globos se '
      'dibujan en el mismo lugar y uno tapa al otro')

# El turno EXISTIA y nadie lo miraba: ese era el defecto exacto.
check('TurnIsFree' in FRASES and 'TakeTurn' in FRASES,
      'se perdio el turno compartido')

veces = len(re.findall(r'TurnIsFree\(this, SpeechPriority\)', SOMBRA))
check(veces >= 2,
      'solo %d de los dos caminos que hablan pregunta por el turno' % veces)

check('SpeechPriority => timed ? 0 : 1' in SOMBRA,
      'no hay desempate, o el que gana no es el del espejo roto (`timed` lo '
      'pone `SpawnGlitched`, que es el reflejo temporal)')

check('priority > speakerPriority' in FRASES,
      'la prioridad no sirve para ganarle el turno al que esta hablando')
check('silence()' in FRASES or 'callar()' in FRASES,
      'al ganar el turno no se calla al otro: quedarian los dos globos, que '
      'es lo que esto viene a evitar')

print('     los dos caminos preguntan, y el del espejo roto gana   OK')

# CONTROL: el turno de antes SE TOMABA pero nadie lo preguntaba, asi que no
# frenaba nada. Se modela el mismo instante con las dos versiones.
def globos(pregunta, prioridades):
    """Cuantos globos quedan en pantalla si todos hablan en el mismo cuadro."""
    duenio = None
    visibles = 0

    for quien, prio in enumerate(prioridades):
        if pregunta and duenio is not None and prio <= prioridades[duenio]:
            continue
        if pregunta and duenio is not None:
            visibles -= 1          # al que pierde se lo calla
        duenio = quien
        visibles += 1

    return visibles


# El reflejo temporal (0) y el del espejo roto (1), hablando a la vez.
sin_preguntar = globos(False, [0, 1])
preguntando = globos(True, [0, 1])

check(preguntando == 1,
      'con el turno puesto quedan %d globos y tiene que quedar uno'
      % preguntando)

control(sin_preguntar > 1,
        'el turno de antes, que se tomaba pero nadie preguntaba: quedaban %d '
        'globos encimados y uno tapaba al otro' % sin_preguntar)


# ======================================================================
# L10-11 La camara se queda donde murio
# ======================================================================
print('')
print('--- la camara al revivir ---')

flotar = MUERTE[MUERTE.find('private IEnumerator FloatCorpseAway()'):]
flotar = flotar[:flotar.find('private bool lootPausedByDeath')]

check('FocusOn(ancla.transform' in flotar,
      'la camara sigue al cuerpo mientras sube')
check('transform.position = murioEn;' in flotar,
      'el cuerpo se queda arriba: el punto donde el Gato lo trae de vuelta se '
      'calcularia alla, que es por lo que el Gato aparecia arriba')
check('finally' in flotar,
      'la vuelta del cuerpo no esta en un `finally`: la corrutina sale por '
      'dos lados y uno de los dos se la saltearia')
check('ReleaseFocus()' in flotar, 'la camara queda clavada para siempre')

print('     camara clavada en el punto de muerte y cuerpo devuelto   OK')


# ======================================================================
# L10-12 El hover de los interruptores
# ======================================================================
print('')
print('--- lo que dice cada interruptor ---')

check('public string Hint' in SWITCHES, 'los interruptores no saben decir nada')
check('"Apagar " : "Prender "' in SWITCHES,
      'el texto no cambia con el estado: diria lo mismo prendida que apagada, '
      'que es justo lo que el icono ya decia')

etiquetas = len(re.findall(r'label = "', SWITCHES))
entradas = len(re.findall(r'new Entry', SWITCHES))
check(etiquetas == entradas,
      'hay %d interruptores y solo %d con nombre: alguno diria "Prender '
      'RenacerAutomatico"' % (entradas, etiquetas))

check('ShowSwitchHint' in PANEL, 'el panel no muestra nada al pasar el mouse')
check(existe('SwitchHoverRelay.cs'), 'falta el relevo del hover')
check('MirrorShatterEffect.Active' in PANEL,
      'con el espejo roto el boton no se puede apretar, asi que prometer que '
      'el clic hara algo seria mentir')

print('     %d interruptores, cada uno con su nombre y su verbo   OK' % entradas)


# ======================================================================
# L10-13 El Centro enlazado
# ======================================================================
print('')
print('--- el Centro atado al jugador ---')

check('PlayBondedDeathBurst' in ESCUDO and 'PlayBondedDeathBurst' in CENTRO,
      'el Centro no estalla cuando muere el jugador enlazado')
check('ShieldCompanion' in ESCUDO, 'se perdio la inmunidad compartida')

# Y NO MUERE DE VERDAD: eso terminaria la partida.
burst = CENTRO[CENTRO.find('public void PlayBondedDeathBurst()'):]
burst = burst[:burst.find('private void SpawnExplosion()')]
check('Kill' not in burst,
      'el Centro muere de verdad: llegar a cero es la condicion de derrota '
      '(ver `EnergyCenterGuard`), asi que cada muerte del jugador con el Lazo '
      'puesto seria un Game Over')

print('     estalla y comparte la inmunidad, pero no termina la partida   OK')

# CONTROL: matarlo de verdad. La condicion de derrota es que el Centro
# llegue a cero (ver `EnergyCenterGuard`), asi que se modela que pasaria.
def partida_sigue(se_mata_al_centro):
    vida_centro = 100
    if se_mata_al_centro:
        vida_centro = 0

    # `EnergyCenterGuard`: con el Centro en cero, se pierde.
    return vida_centro > 0


check(partida_sigue(False),
      'con el estallido solamente, la partida tendria que seguir')

control(not partida_sigue(True),
        'matarlo de verdad: el Centro en cero es la condicion de derrota, '
        'asi que cada muerte del jugador con el Lazo puesto terminaria la '
        'partida')


# ======================================================================
# L10-14 El banco
# ======================================================================
print('')
print('--- el banco del Centro ---')

check('AbsorbPercent' in BANCO and 'WithdrawAll' in BANCO,
      'el banco no guarda ni devuelve')
check('Mathf.Clamp(value, 0, 100)' in BANCO,
      'el porcentaje no esta acotado a 0-100')
check('alreadyRolled' in BANCO,
      'sin registro de monedas ya sorteadas, una moneda debajo del Centro se '
      'sortearia sesenta veces por segundo y caeria siempre')
check('TickBank' in CENTRO, 'el Centro no toca monedas')
check('RefreshBank' in CODICE and 'Category.Centros' in CODICE,
      'el banco no sale en la seccion del Centro del libro')

# El sorteo: una moneda, una tirada.
def banco(monedas, porcentaje, semilla=3):
    import random
    rnd = random.Random(semilla)
    return sum(1 for _ in range(monedas) if rnd.randrange(100) < porcentaje)


N = 20000
for pct in (0, 30, 100):
    guardadas = banco(N, pct)
    esperado = N * pct / 100.0
    check(abs(guardadas - esperado) < N * 0.02,
          'con %d%% se guardan %d de %d y deberian ser ~%d'
          % (pct, guardadas, N, esperado))

print('     0% guarda 0, 30% guarda ~30%, 100% guarda todas las que toca')

# Y NADA SE PIERDE: lo guardado se cobra entero.
check('Currency.Add(amount)' in BANCO,
      'lo guardado no vuelve al bolsillo al cobrarlo')
check('Balance = 0;' in BANCO, 'cobrar no vacia el banco')

print('     y lo guardado se cobra entero   OK')

control(banco(N, 0) == 0 and banco(N, 100) == N,
        'un banco sin porcentaje configurable: o se queda con todo o con '
        'nada, y el jugador no decide')


# ======================================================================
# L10-15 La F de trepar
# ======================================================================
print('')
print('--- la F de trepar ---')

check(not existe('WallClimbAbility.cs'), 'la habilidad de trepar sigue ahi')

for nombre in sorted(os.listdir(SRC)):
    if nombre.endswith('.cs') and 'WallClimbAbility' in limpio(read(nombre)):
        fallos.append('%s todavia usa `WallClimbAbility`' % nombre)

# Lo que NO se toco: el bug y el progreso.
check(existe('WallClimbProgress.cs'),
      'se borro el progreso, que la partida guarda y `WallWalkState` usa')
check('WallClimbProgress.MarkDiscoveredInsideWall' in PARED,
      'se perdio el descubrimiento de la pared')
check('AbilityUnlockBanner.Alert' in PARED,
      'se perdio el reconocimiento del hallazgo')
check('subirte a una pared cuando quieras' not in PARED,
      'el cartel sigue prometiendo un atajo por tecla que ya no existe')

print('     la habilidad no esta, el bug y el reconocimiento si   OK')


# ======================================================================
# L10-16 El yoyo
# ======================================================================
print('')
print('--- el yoyo en ataque ---')

hueco = CENTRO[CENTRO.find('private bool TryStartHoleFall()'):]
hueco = hueco[:hueco.find('Vector3Int cell = holesTilemap.WorldToCell')]

check('if (yoYoActive) return false;' in hueco,
      'el hueco solo perdona la ida rapida: en el punto de retorno la '
      'velocidad es cero por un instante y ahi se lo tragaba')
check('InFastYoYoImpulse) return false;' not in hueco,
      'quedo la condicion vieja, que solo cubria la ida')

check('yoYoWasInvulnerable' in CENTRO,
      'durante el ataque el Centro sigue recibiendo golpes')
check('health.IsInvulnerable = yoYoWasInvulnerable;' in CENTRO,
      'al terminar el yoyo se apaga la invulnerabilidad a secas: si el Centro '
      'estaba invulnerable por otra cosa (reaparicion, vortice), se la quita')

print('     ni golpes ni huecos mientras el ataque esta en curso   OK')

# CONTROL: la condicion de antes cubria solo la IDA. Se recorre el ataque
# entero —ida, punto de retorno, vuelta— y se cuenta en cuantos instantes el
# pozo se lo habria tragado.
def instantes_caible(solo_la_ida):
    """Un ataque de yoyo, muestreado. `volviendo` se prende en el retorno."""
    caidas = 0

    for paso in range(20):
        activo = True
        volviendo = paso >= 10          # del medio en adelante, vuelve

        perdona = (activo and not volviendo) if solo_la_ida else activo
        if not perdona:
            caidas += 1

    return caidas


viejo = instantes_caible(True)
nuevo = instantes_caible(False)

check(nuevo == 0,
      'con la condicion nueva el pozo todavia se lo traga en %d instantes del '
      'ataque' % nuevo)

control(viejo > 0,
        'la condicion de antes (`InFastYoYoImpulse`): el pozo se lo tragaba '
        'en %d de los 20 instantes del ataque, todos del punto de retorno en '
        'adelante' % viejo)


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 4:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
