# -*- coding: utf-8 -*-
"""Las canciones del gameplay corren al mismo reloj que el mundo.

EL PEDIDO

  "La cancion del chorro debe seguir el mismo tiempo que la habilidad. Cuando se
  pause el juego, pausa tambien la cancion. Al continuar, reanudala exactamente
  desde donde quedo (...) cuando haya un minijuego abierto y el mundo vaya a
  camara lenta, ralentiza las canciones del gameplay en la misma proporcion. Si
  el mundo corre al 33 % de su velocidad, la cancion debe reproducirse al 33 %
  (...) usa la escala efectiva del mundo en GameplayTimeScale.EffectiveMultiplier
  (...) conserva el pitch base de cada pista (...) evita multiplicar el pitch
  acumulado cada frame (...) usa AudioSource.Pause y despues UnPause solo para
  las fuentes que este sistema haya pausado. Evita reiniciar la pista con Play."

QUE SE MIDE

  1. Que el pitch se ESCRIBA desde el pitch base, no se acumule.
  2. Que la escala salga del multiplicador efectivo y no de un 33% fijo.
  3. Que en pausa se use Pause, y que al reanudar NO se use Play.
  4. Que solo se despause lo que este sistema pauso.
  5. Que el pitch correcto se aplique desde el primer instante.
  6. Que las dos canciones del gameplay esten enganchadas, y la radio no.
  7. Que una fuente destruida (el fade del gato) se suelte sola.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Multiplicar el pitch acumulado: dos segundos de camara lenta lo dejan en
     cero para siempre.
  B. Un 33% fijo en vez del multiplicador efectivo: no se combina con nada.

Correr: python Tools/sim_reloj_de_canciones.py
"""

import io
import os
import re
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

fallas = []


def chequear(condicion, queja):
    if not condicion:
        fallas.append(queja)
        print('   FALLA: ' + queja)
    return condicion


def script(nombre):
    with io.open(os.path.join(RAIZ, 'Assets', 'Scripts', nombre),
                 encoding='utf-8', errors='ignore') as f:
        texto = f.read()
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    texto = re.sub(r'///[^\r\n]*', '', texto)
    return re.sub(r'//[^\r\n]*', '', texto)


RELOJ = script('GameplaySongClock.cs')
WALKIE = script('PlayerHeadphoneMusic.cs')
GATO = script('LuckyCatBuff.cs')
SOMBRA = script('ShadowCloneAbility.cs')
RAYO = script('ProjectedBeamAbility.cs')

UMBRAL = float(re.search(r'PauseThreshold = ([0-9.]+)f', RELOJ).group(1))
LENTO = float(re.search(r'DefensiveTimeScale = 1f / ([0-9]+)f', SOMBRA).group(1))
LENTO = 1.0 / LENTO

print('=' * 74)
print('EL RELOJ DE LAS CANCIONES')
print('=' * 74)
print('')
print('   el minijuego pone el mundo al %.0f%%; por debajo del %.0f%% se pausa'
      % (LENTO * 100, UMBRAL * 100))


# ====================================================== el modelo
class Fuente(object):
    """Un AudioSource de mentira, con lo justo."""

    def __init__(self, pitch=1.0):
        self.pitch = pitch
        self.playing = True
        self.paused = False
        self.plays = 0
        self.unpauses = 0

    def Pause(self):
        if self.playing:
            self.playing = False
            self.paused = True

    def UnPause(self):
        self.unpauses += 1
        if self.paused:
            self.playing = True
            self.paused = False

    def Play(self):
        self.plays += 1
        self.playing = True
        self.paused = False


class Reloj(object):
    """`GameplaySongClock`, con la misma cuenta."""

    def __init__(self):
        self.entradas = []

    def registrar(self, fuente, escala):
        base = fuente.pitch if fuente.pitch != 0 else 1.0
        entrada = {'fuente': fuente, 'base': base, 'pausada': False}
        self.entradas.append(entrada)
        self._aplicar(entrada, escala)

    def cuadro(self, escala):
        for entrada in list(self.entradas):
            if entrada['fuente'] is None:
                self.entradas.remove(entrada)
                continue
            self._aplicar(entrada, escala)

    def _aplicar(self, entrada, escala):
        fuente = entrada['fuente']

        if escala <= UMBRAL:
            if fuente.playing:
                fuente.Pause()
                entrada['pausada'] = True
            return

        if entrada['pausada']:
            fuente.UnPause()
            entrada['pausada'] = False

        fuente.pitch = entrada['base'] * escala


# ====================================================== 1. el pitch
print('')
print('1. El pitch se escribe desde el base')
print('')
print('      cuadro   escala   pitch (bien)   pitch (acumulando)')

reloj = Reloj()
fuente = Fuente(1.0)
reloj.registrar(fuente, 1.0)

acumulado = 1.0
for cuadro in range(1, 6):
    reloj.cuadro(LENTO)
    acumulado *= LENTO
    print('      %-8d %-8.2f %-14.3f %.6f'
          % (cuadro, LENTO, fuente.pitch, acumulado))

chequear(abs(fuente.pitch - LENTO) < 1e-6,
         'el pitch no quedo en la escala del mundo: %.3f' % fuente.pitch)

# --- CONTROL A: acumulando, a los cinco cuadros ya es inaudible.
chequear(acumulado < 0.01,
         'CONTROL A: acumulando el pitch tampoco se rompia, asi que escribirlo '
         'desde el base no arregla nada')
print('')
print('      acumulando, a los 5 cuadros el pitch es %.6f: la cancion se apaga'
      % acumulado)
print('      sola (control)')

chequear('entry.basePitch * scale' in RELOJ,
         'el pitch no se calcula desde el base y la escala')
chequear('source.pitch *' not in RELOJ, 'el pitch se multiplica sobre si mismo')

# Vuelve al pitch original al soltarla.
reloj.cuadro(1.0)
chequear(abs(fuente.pitch - 1.0) < 1e-6,
         'al volver a velocidad normal el pitch no vuelve a su valor')
chequear('entry.source.pitch = entry.basePitch;' in RELOJ,
         'al desregistrar no se devuelve el pitch original')
print('      al volver a 1.0 el pitch vuelve a %.2f   OK' % fuente.pitch)


# ====================================================== 2. la escala
print('')
print('2. La escala sale del multiplicador efectivo')

chequear('GameplayTimeScale.EffectiveMultiplier' in RELOJ,
         'el reloj no lee la escala efectiva del mundo')
chequear('0.33' not in RELOJ and '1f / 3f' not in RELOJ,
         'hay un porcentaje fijo escrito: el pedido pide el multiplicador '
         'efectivo, que se combina con otros efectos')
chequear('DefensiveTimeScale = 1f / 3f' in SOMBRA,
         'CONTROL B: la Sombra ya no pide un tercio, asi que el valor contra '
         'el que se compara no existe')
print('   nada de 33% fijo: se lee lo que el mundo esta aplicando   OK')


# ====================================================== 3. y 4. la pausa
print('')
print('3. En pausa se pausa, y al volver no se reinicia')

reloj = Reloj()
fuente = Fuente(1.0)
reloj.registrar(fuente, 1.0)

reloj.cuadro(0.0)
chequear(not fuente.playing and fuente.paused,
         'con el mundo detenido la cancion sigue sonando')

reloj.cuadro(1.0)
chequear(fuente.playing, 'al reanudar la cancion no vuelve')
chequear(fuente.plays == 0,
         'se llamo a `Play` %d veces: la pista volveria a empezar desde cero '
         'en vez de seguir donde quedo' % fuente.plays)
chequear('source.Play()' not in RELOJ and '.Play();' not in RELOJ,
         'el reloj llama a `Play` en alguna parte')
print('   Pause y UnPause, nunca Play   OK')

print('')
print('4. Solo se despausa lo que este sistema pauso')

reloj = Reloj()
ajena = Fuente(1.0)
ajena.Pause()          # la pauso otro: el boton del walkie, el dueno del efecto
reloj.registrar(ajena, 0.0)
reloj.cuadro(1.0)

chequear(not ajena.playing,
         'el reloj despausó una cancion que habia pausado otro')
chequear(ajena.unpauses == 0,
         'el reloj llamo a UnPause sobre una fuente que no pauso')
chequear('if (entry.pausedByUs)' in RELOJ,
         'no hay marca de quien pauso')
print('   la pausa ajena se respeta   OK')


# ====================================================== 5. desde el primer instante
print('')
print('5. La velocidad correcta desde la primera nota')

reloj = Reloj()
tarde = Fuente(1.0)
reloj.registrar(tarde, LENTO)   # nace con el minijuego ya abierto
chequear(abs(tarde.pitch - LENTO) < 1e-6,
         'una cancion que empieza con el minijuego abierto arranca a velocidad '
         'normal y despues frena: pitch %.3f' % tarde.pitch)

registrar = RELOJ[RELOJ.index('public static void Register'):]
registrar = registrar[:registrar.index('public static void Unregister')]
chequear('Apply(entries[entries.Count - 1], GameplayTimeScale.EffectiveMultiplier)'
         in registrar,
         '`Register` no aplica la velocidad en el acto')

# Y la del gato se registra ANTES del Play.
inicio = GATO[GATO.index('GameplaySongClock.Register(freeCatSongSource)'):]
chequear('freeCatSongSource.Play()' in inicio,
         'la cancion del gato se registra despues de empezar a sonar: el primer '
         'instante saldria a velocidad normal')
print('   registrada antes de sonar, y con la escala puesta   OK')


# ====================================================== 6. y 7.
print('')
print('6. Las dos canciones del gameplay, y la radio no')

chequear('GameplaySongClock.Register(cat);' in WALKIE,
         'la cancion del canal del gato/chorro no esta enganchada')
chequear('GameplaySongClock.Register(radio)' not in WALKIE,
         'la radio tambien se engancho: es musica de fondo, no mide nada, y el '
         'jugador la maneja con los botones del walkie')
chequear('GameplaySongClock.Register(freeCatSongSource)' in GATO,
         'la cancion del gato liberado no esta enganchada')
chequear('PlayerHeadphoneMusic.TryBeginTrappedCatSong(song)' in RAYO,
         'el chorro ya no toca su cancion por ese canal, asi que engancharlo '
         'no la cubre')
print('   el canal del chorro y el del gato; la radio queda afuera   OK')

print('')
print('7. Una fuente destruida se suelta sola')

reloj = Reloj()
fuente = Fuente(1.0)
reloj.registrar(fuente, 1.0)
reloj.entradas[0]['fuente'] = None    # el fade se llevo el objeto
reloj.cuadro(1.0)
chequear(len(reloj.entradas) == 0,
         'la entrada muerta se queda en la lista para siempre')
chequear('if (entry.source == null)' in RELOJ,
         'el reloj no limpia las fuentes destruidas')
print('   el fade del gato puede llevarse su objeto sin avisar   OK')


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - con el mundo al %.0f%% las canciones del gameplay suenan al'
      % (LENTO * 100))
print('%.0f%%, en pausa se detienen donde estan, y nadie reinicia nada'
      % (LENTO * 100))
