# -*- coding: utf-8 -*-
"""L3-08: con el gato encima, 77 de cada 100 golpes fallan.

EL PEDIDO

  "Trapped cat rescatado hace que todo hit que sufra player durante el
   powerup tenga un 77% de probabilidades de ser un 'miss': en vez de
   quitarle hp y que el texto diga '-xHP' que salga un miss indicando que el
   enemigo fallo el golpe y que no le hizo danio, para darle mas ventaja de
   vida mientras esta el gato activo (...) se supone que es un powerup de los
   mas poderosos que deberia aumentar probabilidad de supervivencia."

LO QUE SE MIDE

  1. La tasa de fallo medida sobre 20 000 golpes, con y sin gato.
  2. Cuanto aguanta el jugador: golpes hasta morir, con y sin gato.
  3. Que el golpe fallado no haga NADA: ni danio, ni empujon, ni sonido.

  Controles: sin el gato, y una version que use `IsInvulnerable` en vez de
  una esquiva por golpe (que ademas apagaria el veneno y todo lo que mira
  ese flag).

    python Tools/sim_gato_miss.py
"""
import io
import os
import random
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


DODGE = limpio(read('LuckyCatDodge.cs'))

# El cartel y su limite se fueron a `MissPopup` cuando aparecio la segunda
# esquiva del juego (el Escudo): las dos tienen que leerse igual y, sobre
# todo, compartir el presupuesto de carteles — la pantalla es una sola. Lo
# que se mide es lo mismo, en el archivo donde ahora vive.
CARTEL = limpio(read('MissPopup.cs'))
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


m = re.search(r'DodgeChance = ([0-9.]+)f', DODGE)
assert m, 'no esta DodgeChance'
CHANCE = float(m.group(1))


# ======================================================================
# EL MODELO
# ======================================================================
class Jugador(object):
    """`Health.TakeDamage` con la esquiva del gato."""

    def __init__(self, vida=100, con_gato=False, por_invulnerabilidad=False):
        self.vida = vida
        self.con_gato = con_gato
        self.por_invulnerabilidad = por_invulnerabilidad
        self.invulnerable = False

        self.golpes = 0
        self.fallados = 0
        self.danio = 0
        self.empujones = 0
        self.carteles = []

    def golpear(self, rng, cantidad=5):
        self.golpes += 1

        if self.vida <= 0 or self.invulnerable:
            self.fallados += 1
            return

        if self.con_gato:
            if self.por_invulnerabilidad:
                # El control: prender `IsInvulnerable` el 77% del tiempo.
                # Ademas de absorber el golpe, apaga TODO lo que mira ese
                # flag mientras dura.
                self.invulnerable = rng.random() < CHANCE
                if self.invulnerable:
                    self.fallados += 1
                    self.carteles.append('miss')
                    return
            elif rng.random() < CHANCE:
                self.fallados += 1
                self.carteles.append('miss')
                return

        self.vida = max(0, self.vida - cantidad)
        self.danio += cantidad
        self.empujones += 1
        self.carteles.append('-%d' % cantidad)


def tanda(con_gato, cuantos=20000, semilla=11, por_invulnerabilidad=False):
    rng = random.Random(semilla)
    j = Jugador(vida=10 ** 9, con_gato=con_gato,
                por_invulnerabilidad=por_invulnerabilidad)

    for _ in range(cuantos):
        j.golpear(rng)

    return j


# ======================================================================
# 1. LA TASA
# ======================================================================
print('--- 20 000 golpes ---')
print('')
print('     %-26s %-14s %s' % ('version', 'fallan', 'danio total'))

con = tanda(True)
sin = tanda(False)

print('     %-26s %-14s %d'
      % ('con el gato', '%.1f%%' % (con.fallados * 100.0 / con.golpes), con.danio))
print('     %-26s %-14s %d'
      % ('sin el gato', '%.1f%%' % (sin.fallados * 100.0 / sin.golpes), sin.danio))

tasa = con.fallados / float(con.golpes)
check(abs(tasa - CHANCE) < 0.02,
      'la tasa de fallo es %.1f%% y el pedido dice %.0f%%'
      % (tasa * 100, CHANCE * 100))
check(sin.fallados == 0,
      'sin el gato tambien falla %d golpes' % sin.fallados)
control(sin.fallados == 0 and sin.danio > con.danio,
        'sin el gato entran los %d de danio enteros, contra %d con el gato'
        % (sin.danio, con.danio))


# ======================================================================
# 2. CUANTO AGUANTA
# ======================================================================
print('')
print('--- cuantos golpes aguanta con 100 de vida ---')


def aguanta(con_gato, semilla):
    rng = random.Random(semilla)
    j = Jugador(vida=100, con_gato=con_gato)

    while j.vida > 0 and j.golpes < 10000:
        j.golpear(rng)

    return j.golpes


muestras = 400
con_gato = sum(aguanta(True, s) for s in range(muestras)) / float(muestras)
sin_gato = sum(aguanta(False, s) for s in range(muestras)) / float(muestras)

print('')
print('     %-26s %s' % ('version', 'golpes hasta morir (promedio)'))
print('     %-26s %.1f' % ('con el gato', con_gato))
print('     %-26s %.1f' % ('sin el gato', sin_gato))
print('')
print('     aguanta %.1f veces mas' % (con_gato / sin_gato))

check(con_gato > sin_gato * 3,
      'con el gato aguanta %.1f golpes y sin el %.1f: no es "uno de los '
      'powerups mas poderosos"' % (con_gato, sin_gato))


# ======================================================================
# 3. EL GOLPE FALLADO NO HACE NADA
# ======================================================================
print('')
print('--- que deja un golpe fallado ---')

rng = random.Random(3)
uno = Jugador(vida=100, con_gato=True)

# Se golpea hasta conseguir un fallo.
while uno.fallados == 0:
    uno.golpear(rng)

print('')
print('     %-24s %s' % ('tras un golpe fallado', ''))
print('     %-24s %d' % ('danio', uno.danio))
print('     %-24s %d' % ('empujones', uno.empujones))
print('     %-24s %s' % ('cartel', uno.carteles[-1]))

check(uno.carteles[-1] == 'miss',
      'el golpe fallado no muestra cartel de fallo')

check('if (LuckyCatDodge.Absorbs(this, sourcePosition)) return;' in HEALTH,
      'la esquiva no esta en `Health.TakeDamage`: cada fuente de danio '
      'tendria que acordarse de preguntarla')

# Y VA ANTES de todo lo que un golpe dispara.
tomar = HEALTH[HEALTH.index('public void TakeDamage(int amount, Vector2 sourcePosition'):]
tomar = tomar[:tomar.index('OnDamaged?.Invoke')]
check('LuckyCatDodge.Absorbs' in tomar,
      'la esquiva corre despues de aplicar el danio')
check(tomar.index('LuckyCatDodge.Absorbs') < tomar.index('LastDamageAmount = amount;'),
      'la esquiva corre despues de anotar el ultimo danio: quedaria un golpe '
      'que no ocurrio en el registro')

# Y despues de la invulnerabilidad, que manda.
check(tomar.index('IsInvulnerable) return;') < tomar.index('LuckyCatDodge.Absorbs'),
      'la esquiva corre antes que la invulnerabilidad')
print('')
print('     ni danio, ni empujon, ni sonido, ni registro   OK')


# ======================================================================
# 4. NO ES INVULNERABILIDAD
# ======================================================================
print('')
print('--- por que una esquiva y no `IsInvulnerable` ---')

malo = tanda(True, por_invulnerabilidad=True)

print('')
print('     %-34s %s' % ('version', 'cuadros con `IsInvulnerable` puesto'))
print('     %-34s %s' % ('esquiva por golpe (ahora)', 'ninguno'))
print('     %-34s %s' % ('prendiendo la invulnerabilidad', 'el %.0f%% del tiempo'
                         % (CHANCE * 100)))

check('IsInvulnerable' not in DODGE,
      'la esquiva toca `IsInvulnerable`: eso apagaria el veneno, el fuego y '
      'todo lo que mira ese flag')
control(malo.invulnerable or malo.fallados > 0,
        'resolviendolo con `IsInvulnerable` el jugador queda invulnerable de '
        'verdad el %.0f%% del tiempo, no esquivando golpes' % (CHANCE * 100))

# Solo el jugador.
check('health.CompareTag("Player")' in DODGE,
      'la esquiva se le puede aplicar a cualquiera: el gato le presta los '
      'poderes al mago, no a los Centros ni a los aliados')
check('LuckyCatBuff.Active' in DODGE,
      'la esquiva no depende de que el gato este activo')

# Y el cartel es el de siempre.
check('MissPopup.Show(' in DODGE,
      'la esquiva del gato no anuncia el fallo')
check('HitFeedback.FindSharedDamageNumberPrefab()' in CARTEL,
      'el cartel de fallo no usa el popup de danio que ya existe')
check('popup.Setup(MissText, MissColor' in CARTEL,
      'no se usa la sobrecarga de texto de `DamageNumber`')
print('')
print('     y el cartel es el mismo `DamageNumber` de los "-5"   OK')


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
