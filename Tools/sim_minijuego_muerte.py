# -*- coding: utf-8 -*-
"""Morir con un minijuego abierto no deja el boton de reanudar colgado.

EL REPORTE

  "Inicie un minijuego y en ese instante mori en el gameplay. Respawnee y el
   centro de energia respawneo afuera del minijuego, pero con el boton para
   reanudar minijuego como si el centro siguiera dentro, y al dar clic empieza
   minijuego pero sin volver a meter el centro al libro: como que quedo bug
   pensando que el libro sigue dentro."

LA CAUSA, Y ES DOS COPIAS DEL MISMO HECHO

  "El Centro esta adentro del libro" estaba escrito en DOS lugares:

    - `EnergyCenterEffects.bookReadingAbsorbed`, el de verdad;
    - `KnowledgeBookPickup.centerAbsorbed`, la copia del libro.

  Al morir, `BookMiniGameRuntime.CloseForPlayerDeath` saca al Centro llamando
  a `center.EndBookReading()` — y no tiene forma de avisarle al libro. La copia
  se queda en true, el boton de reanudar la mira, y al clickearlo se saltea la
  absorcion porque tambien mira la copia.

LO QUE SE MIDE

  Se reproduce la maquina de estados de las dos piezas y se corre la secuencia
  del reporte: abrir el minijuego, morir en ese instante, reaparecer, y
  apretar el boton. Se mide si el Centro termina adentro o afuera.

  Controles: las dos copias de antes, y la version con una sola copia pero sin
  saber DE QUE libro (dos libros en el mismo piso).

    python Tools/sim_minijuego_muerte.py
"""
import io
import os

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


BOOK = read('KnowledgeBookPickup.cs')
CENTER = read('EnergyCenterEffects.cs')
RUNTIME = read('BookMiniGameRuntime.cs')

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
# Las dos piezas
# ======================================================================

class Centro(object):
    """`EnergyCenterEffects`, la parte de la absorcion."""

    def __init__(self):
        self.absorbido = False
        self.duenio = None

    def absorber(self, duenio):
        if self.absorbido:
            return
        self.absorbido = True
        self.duenio = duenio

    def soltar(self):
        self.absorbido = False
        self.duenio = None


class Libro(object):
    """`KnowledgeBookPickup`.

    `modo`: 'copia'    lleva su propia bandera (lo de antes)
            'sin-id'   pregunta al Centro, pero sin mirar de quien es
            'embudo'   pregunta al Centro y por el duenio (ahora)
    """

    def __init__(self, centro, modo, sesion_pausada=False):
        self.centro = centro
        self.modo = modo
        self.copia = False
        self.sesion_pausada = sesion_pausada
        self.ventana_abierta = False

    @property
    def adentro(self):
        if self.modo == 'copia':
            return self.copia
        if self.modo == 'sin-id':
            return self.centro.absorbido
        return self.centro.absorbido and self.centro.duenio is self

    def abrir(self):
        """El camino normal: traer el Centro, absorberlo y abrir."""
        self.centro.absorber(self)
        self.copia = True
        self.ventana_abierta = True

    @property
    def boton_reanudar(self):
        """`IsPausedInsideBook`."""
        return self.adentro and not self.ventana_abierta and self.sesion_pausada

    def apretar_boton(self):
        """El manejo del clic: si ya esta adentro, abre derecho."""
        if self.adentro:
            self.ventana_abierta = True
            return 'abre sin absorber'

        # Camino normal: hay que traer el Centro y absorberlo.
        self.abrir()
        return 'absorbe y abre'


def secuencia(modo):
    """Abrir, morir en ese instante, reaparecer, apretar el boton."""
    centro = Centro()
    libro = Libro(centro, modo)

    libro.abrir()

    # La muerte: se pausa la sesion y el Centro sale del libro.
    libro.sesion_pausada = True
    libro.ventana_abierta = False
    centro.soltar()            # `CloseForPlayerDeath`

    boton = libro.boton_reanudar

    # El jugador aprieta el boton del libro IGUAL, haya quedado el de
    # "reanudar" o el normal de interactuar: desde su lado es el mismo boton.
    # Lo que cambia es que hace.
    accion = libro.apretar_boton()

    return boton, accion, centro.absorbido


print('--- la secuencia del reporte ---')
print('     abrir el minijuego, morir en ese instante, reaparecer, apretar')
print('')
print('     %-26s %-12s %-22s %s'
      % ('version', 'hay boton', 'que hace el clic', 'queda adentro'))

for modo, nombre in (('copia', 'dos copias (antes)'),
                     ('sin-id', 'una copia, sin duenio'),
                     ('embudo', 'una copia con duenio')):
    boton, accion, adentro = secuencia(modo)
    print('     %-26s %-12s %-22s %s'
          % (nombre, 'SI' if boton else 'no', accion,
             'si' if adentro else 'NO'))

boton, accion, adentro = secuencia('embudo')
check(not boton,
      'despues de morir el boton de reanudar sigue ofreciendose, y el Centro '
      'ya no esta adentro')
check(adentro,
      'al volver a abrir el minijuego el Centro queda AFUERA: visible y '
      'atacable durante el desafio')
check(accion == 'absorbe y abre',
      'el clic abre el minijuego sin absorber el Centro: %s' % accion)
print('')
print('     y al traer el Centro otra vez, lo absorbe y abre   OK')

boton_viejo, accion_viejo, adentro_viejo = secuencia('copia')
control(boton_viejo and not adentro_viejo,
        'con las dos copias el boton se ofrece igual y el clic "%s": el '
        'minijuego arranca con el Centro afuera — el bug reportado'
        % accion_viejo)


# ======================================================================
# Dos libros en el mismo piso
# ======================================================================
print('')
print('--- dos libros, un solo Centro ---')


def dos_libros(modo):
    centro = Centro()
    uno = Libro(centro, modo)
    otro = Libro(centro, modo, sesion_pausada=True)

    uno.abrir()          # el Centro entra al PRIMER libro

    return uno.adentro, otro.adentro, otro.boton_reanudar


for modo, nombre in (('sin-id', 'sin duenio'), ('embudo', 'con duenio')):
    a, b, boton = dos_libros(modo)
    print('     %-14s libro A: %-4s  libro B: %-4s  boton en B: %s'
          % (nombre, 'si' if a else 'no', 'si' if b else 'no',
             'SI' if boton else 'no'))

a, b, boton = dos_libros('embudo')
check(a and not b,
      'el segundo libro tambien cree que tiene al Centro adentro')
check(not boton,
      'el segundo libro ofrece reanudar un minijuego cuyo Centro esta en otro '
      'libro')

a2, b2, boton2 = dos_libros('sin-id')
control(b2,
        'preguntando solo "el Centro esta en un libro" —sin mirar en CUAL— el '
        'segundo libro del piso tambien se cree dueno del Centro')


# ======================================================================
# En el codigo
# ======================================================================
print('')
print('--- una sola fuente, en el codigo ---')

cuerpo_b = chr(10).join(l for l in BOOK.splitlines()
                        if not l.strip().startswith(('///', '//')))
cuerpo_c = chr(10).join(l for l in CENTER.splitlines()
                        if not l.strip().startswith(('///', '//')))

# Ya no hay campo: es una propiedad derivada.
check('private bool centerAbsorbed;' not in cuerpo_b,
      'el libro volvio a llevar su propia copia de "el Centro esta adentro"')
check('private bool centerAbsorbed =>' in cuerpo_b,
      'la respuesta no se deriva del Centro')
check('centerAbsorbed = true' not in cuerpo_b
      and 'centerAbsorbed = false' not in cuerpo_b,
      'quedo alguna asignacion a la copia: si se puede escribir, se puede '
      'desincronizar')

# Y la pregunta incluye de quien.
check('ReferenceEquals(center.BookReadingOwner, this)' in cuerpo_b,
      'el libro no pregunta si el Centro esta adentro DE EL')
check('public Object BookReadingOwner' in cuerpo_c,
      'el Centro no recuerda que libro se lo trago')
check('BookReadingOwner = owner;' in cuerpo_c,
      'el duenio no se anota al absorber')
check('BookReadingOwner = null;' in cuerpo_c,
      'el duenio no se limpia al soltar: el libro seguiria creyendose dueno '
      'de un Centro que ya salio')
check('AbsorbIntoBook(this)' in cuerpo_b,
      'el libro no se identifica al pedir la absorcion')

print('     el campo se fue, la pregunta es al Centro, y con duenio   OK')

# La muerte sigue sacando al Centro: eso es lo que tiene que verse desde el
# libro en el mismo cuadro.
cuerpo_r = chr(10).join(l for l in RUNTIME.splitlines()
                        if not l.strip().startswith(('///', '//')))
muerte = cuerpo_r[cuerpo_r.index('public static void CloseForPlayerDeath'):]
muerte = muerte[:muerte.index('public static bool ConsumeExitRequest')]
check('EndBookReading();' in muerte,
      'la muerte ya no saca al Centro del libro')
check('PauseLive();' in muerte,
      'la muerte ya no guarda el avance del minijuego: el jugador perderia lo '
      'que llevaba hecho')
print('     la muerte sigue guardando el avance y sacando al Centro   OK')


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
