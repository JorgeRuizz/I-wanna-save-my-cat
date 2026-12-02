# -*- coding: utf-8 -*-
"""El arco es de madera, y vuelve a ser de madera al perder la maldicion.

EL PEDIDO

  "Quiero devolver el arco al color original, se cambio a color negro pero ya
   no me gusto, hay que dejarlo de tipo madera como estaba antes y cuidar de
   que no se mantenga el color negro cuando esta maldito, que al recuperar los
   niveles de tension o perder la maldicion que vuelva a ser color madera, que
   antes un bug dejaba al arco siempre oscuro."

SON DOS COSAS, Y LA SEGUNDA ES UN BUG DE VERDAD

  1. El tinte permanente que se habia puesto a pedido en el lote 9 se saca: el
     arco se dibuja con su sprite de madera y nadie le escribe el color.

  2. El "bug que dejaba al arco siempre oscuro" existia, y no estaba en el
     arco: estaba en `ShadowForm` — la maldicion que vuelve silueta al mago y
     que, de paso, oscurece el arco porque cuelga de el.

     DOS DUEÑOS DEL MISMO CAMPO. `RespawnImmunity` hace parpadear al jugador
     escribiendo SOLO EL ALFA (compara alfa, escribe alfa: bien hecho).
     `ShadowForm` comparaba el COLOR ENTERO, asi que leia el parpadeo como
     "me lo cambio el duenio", tomaba como base nueva un color YA OSCURECIDO,
     y lo volvia a multiplicar. Cuadro a cuadro el cuerpo se hundia a negro —
     y la base guardada tambien, asi que `Restore` "devolvia" el negro.

     Morir con la maldicion puesta es lo normal, asi que las dos corrian
     juntas seguido.

LO QUE SE MIDE

  El brillo del arco cuadro a cuadro durante la secuencia completa: maldicion,
  muerte (parpadeo de reaparicion), y fin de la maldicion. Dos veces: con el
  duenio del alfa separado (ahora) y con el color entero (antes).

  Controles: el tinte permanente del lote 9, y la version que compara el color
  completo.

    python Tools/sim_arco_madera.py
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


BOW = read('PlayerBowVisual.cs')
SHADOW = read('ShadowFormCurse.cs')
IMMUNITY = read('RespawnImmunity.cs')
FACTORY = read('BowSpriteFactory.cs')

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


FACTOR = float(re.search(r'DarkenFactor = ([0-9.]+)f', SHADOW).group(1))

# La madera del arco, leida de su generador de sprite.
MADERA = [float(x) for x in re.search(
    r'Wood = new Color\(([0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f\)',
    FACTORY).groups()]


def brillo(rgb):
    return rgb[0] * 0.299 + rgb[1] * 0.587 + rgb[2] * 0.114


# ======================================================================
# 1. El arco, sin tinte
# ======================================================================
print('--- el color del arco ---')

cuerpo_b = chr(10).join(l for l in BOW.splitlines()
                        if not l.strip().startswith(('///', '//')))

print('     la madera del sprite: brillo %.3f' % brillo(MADERA))

check('bow.color' not in cuerpo_b,
      'alguien le sigue escribiendo el color al arco: el sprite ya es de '
      'madera y escribirlo afirma que ese color lo maneja alguien')
check('CursedWood' not in cuerpo_b and 'CursedString' not in cuerpo_b,
      'quedo el tinte oscuro del lote 9')
check('bowString.startColor = StringColor;' in cuerpo_b,
      'la cuerda no volvio a su color')

# El control: el tinte del lote 9, por la MISMA vara de "se ve de madera".
TINTE_VIEJO = FACTOR
con_tinte = [c * TINTE_VIEJO for c in MADERA]
print('     con el tinte del lote 9:  brillo %.3f' % brillo(con_tinte))
print('     sin tinte (ahora):        brillo %.3f' % brillo(MADERA))

check(brillo(MADERA) > 0.2,
      'el arco se ve oscuro: brillo %.3f' % brillo(MADERA))
control(not brillo(con_tinte) > 0.2,
        'con el tinte del lote 9 el arco quedaba en %.3f de brillo, o sea '
        'negro: es el "se cambio a color negro" del reporte'
        % brillo(con_tinte))
print('     se ve de madera   OK')


# ======================================================================
# 2. La pelea por el color
# ======================================================================
print('')
print('--- la secuencia: maldicion, muerte, y fin de la maldicion ---')

DT = 1 / 60.0


class Renderer(object):
    def __init__(self):
        self.rgb = list(MADERA)
        self.a = 1.0


class Sombra(object):
    """`ShadowForm`.

    `solo_rgb`: True = duenia del rgb y nada mas (ahora).
                False = compara el color entero (antes)."""

    def __init__(self, solo_rgb):
        self.solo_rgb = solo_rgb
        self.base = None
        self.escrito = None

    def paso(self, r):
        if self.base is None:
            self.base = list(r.rgb)
            self.escrito = list(r.rgb)
            self.escrito_a = r.a

        cambio = (any(abs(r.rgb[i] - self.escrito[i]) > 0.002 for i in range(3))
                  or (not self.solo_rgb and abs(r.a - self.escrito_a) > 0.002))

        if cambio:
            self.base = list(r.rgb)

        r.rgb = [c * FACTOR for c in self.base]

        # El alfa: de AHORA (ahora) o el de la base (antes).
        if not self.solo_rgb:
            r.a = 1.0        # `entry.Base.a`, que era siempre el original

        self.escrito = list(r.rgb)
        self.escrito_a = r.a

    def restaurar(self, r):
        if self.base is None:
            return

        mismo = all(abs(r.rgb[i] - self.escrito[i]) < 0.002 for i in range(3))
        if not self.solo_rgb:
            mismo = mismo and abs(r.a - self.escrito_a) < 0.002

        if not mismo:
            return

        r.rgb = list(self.base)


class Parpadeo(object):
    """`RespawnImmunity`: duenia del alfa, y nada mas. Esta bien hecha."""

    def __init__(self):
        self.base = None
        self.escrito = None

    def paso(self, r, t):
        import math
        factor = 0.35 + 0.65 * (math.sin(t * 9.0) * 0.5 + 0.5)

        if self.base is None:
            self.base = r.a
            self.escrito = r.a

        if abs(r.a - self.escrito) > 0.002:
            self.base = r.a

        r.a = self.base * factor
        self.escrito = r.a


def secuencia(solo_rgb, segundos_maldito=2.0, segundos_parpadeo=1.5):
    r = Renderer()
    sombra = Sombra(solo_rgb)
    parpadeo = None

    t = 0.0
    historia = []

    # ---- maldito, sin morir ----
    while t < segundos_maldito:
        sombra.paso(r)
        historia.append(brillo(r.rgb))
        t += DT

    maldito_solo = brillo(r.rgb)

    # ---- muere: empieza el parpadeo de reaparicion, con la maldicion puesta ----
    parpadeo = Parpadeo()
    fin = t + segundos_parpadeo
    while t < fin:
        sombra.paso(r)
        parpadeo.paso(r, t)
        historia.append(brillo(r.rgb))
        t += DT

    con_parpadeo = brillo(r.rgb)

    # ---- se le pasa la maldicion ----
    sombra.restaurar(r)

    return maldito_solo, con_parpadeo, brillo(r.rgb)


print('')
print('     %-26s %-16s %-18s %s'
      % ('version', 'maldito', 'maldito+parpadeo', 'al terminar'))

for nombre, solo in (('color entero (antes)', False),
                     ('solo el rgb (ahora)', True)):
    a, b, c = secuencia(solo)
    print('     %-26s %-16.4f %-18.4f %.4f' % (nombre, a, b, c))

maldito, parpadeando, final = secuencia(True)
m_viejo, p_viejo, f_viejo = secuencia(False)

print('')
print('     (la madera son %.3f de brillo)' % brillo(MADERA))

# 1. Maldito se oscurece, y eso tiene que seguir pasando.
check(maldito < brillo(MADERA) * 0.5,
      'con la maldicion puesta el arco no se oscurece: se perdio la senial')
print('     con la maldicion se oscurece (%.4f)   OK' % maldito)

# 2. El parpadeo NO lo hunde mas.
check(abs(parpadeando - maldito) < 0.001,
      'el parpadeo de reaparicion sigue hundiendo el color: maldito %.4f, '
      'maldito+parpadeo %.4f' % (maldito, parpadeando))
print('     y el parpadeo de la reaparicion no lo hunde mas   OK')

# 3. Al terminar vuelve a la madera.
check(abs(final - brillo(MADERA)) < 0.001,
      'al perder la maldicion el arco queda en %.4f y la madera son %.4f: '
      'sigue oscuro' % (final, brillo(MADERA)))
print('     y al perder la maldicion vuelve a la madera (%.4f)   OK' % final)

# El control: el color entero, por las MISMAS tres pruebas.
control(not abs(p_viejo - m_viejo) < 0.001,
        'comparando el color entero, el parpadeo hundia el brillo de %.4f a '
        '%.4f en un segundo y medio: cada cuadro tomaba como base un color ya '
        'oscurecido y lo volvia a multiplicar' % (m_viejo, p_viejo))
control(not abs(f_viejo - brillo(MADERA)) < 0.001,
        'y al perder la maldicion devolvia %.4f en vez de los %.4f de la '
        'madera: la base guardada tambien habia quedado negra. Eso es el '
        '"bug que dejaba al arco siempre oscuro"'
        % (f_viejo, brillo(MADERA)))


# ======================================================================
# 3. Quien es duenio de que, en el codigo
# ======================================================================
print('')
print('--- de quien es cada campo ---')

cuerpo_s = chr(10).join(l for l in SHADOW.splitlines()
                        if not l.strip().startswith(('///', '//')))
cuerpo_i = chr(10).join(l for l in IMMUNITY.splitlines()
                        if not l.strip().startswith(('///', '//')))

check('SameRgb(current, entry.Written)' in cuerpo_s,
      'la sombra sigue comparando el color entero: leeria el parpadeo como un '
      'cambio del duenio')
check('private static bool SameRgb' in cuerpo_s,
      'no hay una comparacion que ignore el alfa')

aplica = cuerpo_s[cuerpo_s.index('private void Apply(SpriteRenderer renderer)'):]
aplica = aplica[:aplica.index('private static bool SameRgb')]
check('current.a' in aplica and 'entry.Base.a' not in aplica,
      'la sombra sigue escribiendo el alfa de la BASE: le pisaria el parpadeo '
      'al duenio del alfa')

vuelve = cuerpo_s[cuerpo_s.index('public void Restore()'):]
vuelve = vuelve[:vuelve.index('shaded.Clear();')]
check('SameRgb(entry.Renderer.color, entry.Written)' in vuelve,
      'al devolver el color sigue comparando el alfa: un cuerpo que esta '
      'parpadeando nunca pasaria la comparacion y se quedaria oscuro')
check('entry.Renderer.color.a' in vuelve,
      'al devolver el color le pisa el alfa')

# Y la de enfrente ya estaba bien: escribe solo alfa. Que siga asi.
check('new Color(color.r, color.g, color.b, wanted)' in cuerpo_i,
      'el parpadeo empezo a escribir el rgb: volveria la pelea por el otro '
      'lado')
print('     la sombra manda en el rgb, el parpadeo en el alfa   OK')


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
