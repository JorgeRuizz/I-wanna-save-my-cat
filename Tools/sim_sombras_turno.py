# -*- coding: utf-8 -*-
"""Con varios espejos rotos, los reflejos hablan de a uno.

EL REPORTE

  "Cuando se tengan mas de 1 espejo roto, cuidar que las frases de las sombras
   que persiguen al player las digan 1 a la vez, no varias sombras al mismo
   tiempo."

POR QUE PASABA

  Cada reflejo lleva su propio reloj y lo sortea entre 22 y 40 segundos
  (`MirrorShadePhrases.GapSeconds`). Con dos reflejos, nada impedia que los
  dos vencieran juntos.

LO QUE SE MIDE

  Se reproducen dos y tres reflejos durante diez minutos de partida, con los
  relojes alineados a proposito en el peor caso, y se cuenta en cuantos
  cuadros hay mas de un globo abierto.

  Y se mide la otra mitad: que la secuencia de introduccion de tres frases no
  se parta al medio, y que un reflejo que desaparece a mitad de frase no deje
  callado al otro para siempre.

  Controles: los relojes sueltos de hoy, y la version que suelta el turno
  solo por cortesia.

    python Tools/sim_sombras_turno.py
"""
import io
import os
import random
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


SHADE = read('MirrorShade.cs')
PHRASES = read('MirrorShadePhrases.cs')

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


# Los `\b` NO son adorno: en este archivo viven tres constantes cuyo nombre
# termina igual (`GapSeconds`, `FirstGapSeconds`, `IntroductionGapSeconds`), y
# sin el borde de palabra `GapSeconds` matchea dentro de
# `IntroductionFirstGapSeconds` — que es la primera del archivo. La primera
# version de este simulador leia 1.2-2.5 en vez de 22-40 y daba un reflejo
# hablando cada dos segundos.
GAP = [float(x) for x in re.search(
    r'\bGapSeconds = new Vector2\(([0-9.]+)f, ([0-9.]+)f\)', PHRASES).groups()]
INTRO_GAP = [float(x) for x in re.search(
    r'\bIntroductionGapSeconds = new Vector2\(([0-9.]+)f, ([0-9.]+)f\)',
    PHRASES).groups()]

# Y la cuenta de frases de la introduccion sale de SU arreglo, no de todas
# las comillas del archivo.
intro_arr = PHRASES[PHRASES.index('IntroductionLines ='):]
intro_arr = intro_arr[:intro_arr.index('};')]
INTRO_COUNT = intro_arr.count('",')
LECTURA = 4.0        # lo que dura un globo, aproximado de `ReadSecondsFor`
REINTENTO = 1.5      # el mismo que ya usaba "estoy lejos"
DT = 1 / 60.0


class Turno(object):
    """`MirrorShadePhrases`: el turno compartido."""

    def __init__(self, modo):
        self.modo = modo          # 'sin' | 'cortesia' | 'reloj'
        self.duenio = None
        self.hasta = 0.0

    def libre(self, quien, t):
        if self.modo == 'sin':
            return True
        if self.duenio is None or self.duenio is quien:
            return True

        # 'cortesia' es la OTRA implementacion posible: el turno se suelta
        # cuando el que habla avisa que termino, y nada mas. A proposito no
        # mira si el duenio sigue existiendo ni tiene plazo — eso es
        # justamente lo que le falta.
        if self.modo == 'cortesia':
            return False

        # Un MonoBehaviour destruido compara `== null` en Unity.
        if self.duenio.ido:
            return True

        return t >= self.hasta

    def tomar(self, quien, segundos, t):
        self.duenio = quien
        self.hasta = t + segundos


class Reflejo(object):
    def __init__(self, turno, reloj_inicial, intro, rnd):
        self.turno = turno
        self.timer = reloj_inicial
        self.globo = 0.0
        self.intro = intro
        self.intro_i = 0
        self.ido = False
        self.rnd = rnd
        self.dichas = 0

    def paso(self, t):
        if self.ido:
            return

        if self.globo > 0.0:
            self.globo -= DT

        self.timer -= DT
        if self.timer > 0.0:
            return

        if not self.turno.libre(self, t):
            self.timer = REINTENTO
            return

        guardar = 0.0

        if self.intro and self.intro_i < INTRO_COUNT:
            self.intro_i += 1
            if self.intro_i < INTRO_COUNT:
                self.timer = self.rnd.uniform(*INTRO_GAP)
                guardar = self.timer
            else:
                self.intro = False
                self.timer = self.rnd.uniform(*GAP)
        else:
            self.timer = self.rnd.uniform(*GAP)

        self.globo = LECTURA
        self.dichas += 1
        self.turno.tomar(self, LECTURA + guardar, t)

    @property
    def hablando(self):
        return self.globo > 0.0


def partida(modo, cuantos, minutos=10.0, semilla=7, intro_en=None,
            se_va_en=None):
    rnd = random.Random(semilla)
    turno = Turno(modo)

    # EL PEOR CASO A PROPOSITO: todos los relojes vencen en el mismo cuadro.
    reflejos = [Reflejo(turno, 5.0, intro_en == i, rnd)
                for i in range(cuantos)]

    t = 0.0
    choques = 0
    cuadros = 0
    max_juntos = 0

    while t < minutos * 60.0:
        if se_va_en is not None and t >= se_va_en and not reflejos[0].ido:
            reflejos[0].ido = True
            reflejos[0].globo = 0.0

        for r_ in reflejos:
            r_.paso(t)

        juntos = sum(1 for r_ in reflejos if r_.hablando)
        max_juntos = max(max_juntos, juntos)
        if juntos > 1:
            choques += 1

        cuadros += 1
        t += DT

    return choques, max_juntos, [r_.dichas for r_ in reflejos]


print('--- dos y tres reflejos, diez minutos, relojes alineados ---')
print('')
print('     %-26s %-10s %-14s %s'
      % ('version', 'reflejos', 'max a la vez', 'frases dichas'))

for modo, nombre in (('sin', 'relojes sueltos (antes)'),
                     ('reloj', 'con turno (ahora)')):
    for cuantos in (2, 3):
        ch, mx, dichas = partida(modo, cuantos)
        print('     %-26s %-10d %-14d %s'
              % (nombre, cuantos, mx, ', '.join(str(d) for d in dichas)))

ch2, mx2, dichas2 = partida('reloj', 2)
ch3, mx3, dichas3 = partida('reloj', 3)

check(mx2 == 1 and mx3 == 1,
      'siguen saliendo hasta %d globos a la vez' % max(mx2, mx3))
check(min(dichas3) > 0,
      'con tres reflejos alguno se queda sin hablar nunca')

ch_v, mx_v, _ = partida('sin', 2)
control(mx_v > 1,
        'con los relojes sueltos salen %d globos a la vez en %d cuadros de '
        'una partida de diez minutos - el defecto reportado' % (mx_v, ch_v))


# ======================================================================
# La introduccion no se parte
# ======================================================================
print('')
print('--- la secuencia de introduccion ---')
print('     son %d frases seguidas con %s-%s s de silencio entre ellas'
      % (INTRO_COUNT, INTRO_GAP[0], INTRO_GAP[1]))

# El reflejo 0 arranca su introduccion; el 1 tiene el reloj vencido y quiere
# hablar. Se mide que no se meta en los huecos de la secuencia.
rnd = random.Random(3)
turno = Turno('reloj')
uno = Reflejo(turno, 5.0, True, rnd)
dos = Reflejo(turno, 5.0, False, rnd)

t = 0.0
interrupciones = 0
while t < 90.0:
    antes = uno.intro_i
    uno.paso(t)
    dos.paso(t)

    # Si el dos habla mientras el uno esta a mitad de su secuencia, la partio.
    if 0 < uno.intro_i < INTRO_COUNT and dos.hablando:
        interrupciones += 1

    t += DT

print('     cuadros en que el otro reflejo se metio en el medio: %d'
      % interrupciones)
check(interrupciones == 0,
      'el otro reflejo se mete en medio de la introduccion en %d cuadros'
      % interrupciones)
check(uno.intro_i == INTRO_COUNT,
      'la introduccion no llego a terminar: dijo %d de %d frases'
      % (uno.intro_i, INTRO_COUNT))
print('     la secuencia sale entera y despues habla el otro   OK')


# ======================================================================
# Un reflejo que se va no deja callado al otro
# ======================================================================
print('')
print('--- un reflejo desaparece a mitad de frase ---')

# El jugador repara ese espejo justo mientras ese reflejo tenia el turno.
ch_r, mx_r, dichas_r = partida('reloj', 2, minutos=10.0, se_va_en=6.0)
ch_c, mx_c, dichas_c = partida('cortesia', 2, minutos=10.0, se_va_en=6.0)

print('     %-30s %s' % ('version', 'frases del que queda'))
print('     %-30s %d' % ('suelta por cortesia', dichas_c[1]))
print('     %-30s %d' % ('suelta por reloj (ahora)', dichas_r[1]))

check(dichas_r[1] > 0,
      'el reflejo que queda no vuelve a hablar nunca')
control(dichas_c[1] == 0,
        'si el turno se soltara solo por cortesia, el reflejo que desaparece '
        'con el turno tomado deja callado al otro para el resto de la '
        'partida')


# ======================================================================
# En el codigo
# ======================================================================
print('')
print('--- en el codigo ---')

cuerpo_s = chr(10).join(l for l in SHADE.splitlines()
                        if not l.strip().startswith(('///', '//')))
cuerpo_p = chr(10).join(l for l in PHRASES.splitlines()
                        if not l.strip().startswith(('///', '//')))

check('MirrorShadePhrases.TurnIsFree(this)' in cuerpo_s,
      'el reflejo no pregunta por el turno')
check('MirrorShadePhrases.TakeTurn(this' in cuerpo_s,
      'el reflejo no toma el turno al hablar')
check(cuerpo_s.count('MirrorShadePhrases.TakeTurn(this') == 2,
      'alguno de los dos caminos que abren globo no toma el turno: estan el '
      'de las frases propias y el del reflejo bugueado')

# El turno se pregunta ANTES de gastar la frase, para que no se pierda.
pos_turno = cuerpo_s.index('MirrorShadePhrases.TurnIsFree(this)')
pos_speak = cuerpo_s.index('Speak();', pos_turno)
check(pos_turno < pos_speak,
      'el turno se pregunta despues de hablar')
check('speakTimer = 1.5f;' in cuerpo_s[pos_turno:pos_speak],
      'esperar turno no reintenta pronto: la frase se perderia y la '
      'siguiente llegaria medio minuto despues')

# Y el turno vive en el lugar comun de los dos reflejos.
check('private static Object speaker;' in cuerpo_p,
      'el turno no vive en `MirrorShadePhrases`, que es donde los dos '
      'reflejos ya se cruzan')
check('if (speaker == null) return true;' in cuerpo_p,
      'el turno no se libera cuando su duenio deja de existir')
print('     el turno vive en `MirrorShadePhrases` y se pregunta antes   OK')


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
