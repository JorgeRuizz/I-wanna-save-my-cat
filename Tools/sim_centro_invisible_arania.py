# -*- coding: utf-8 -*-
"""El Centro invisible al morir en un minijuego, y la arania que engancha.

LOS PEDIDOS

  1. "Un bug al morir con el centro de energia dentro de un minijuego dejo al
      centro invisible: respawneo player al morir y el centro quedo invisible,
      todo igual pero invisible."

  2. "Cuando centro de energia esta en el minijuego: si player termina atado a
      un ataque de arania que lo jala, el minijuego debe pausarse y volver a
      la pelea para dar clic al boton para soltarse de la arania."

LO QUE SE ENCONTRO AL AUDITAR

  EL LIBRO SE TRAGA AL CENTRO apagando sus `SpriteRenderer` UNO POR UNO y
  anotando cual estaba prendido (`AbsorbIntoBook`). Al soltarlo los devuelve
  —pero solo `if (!isDead)`, y con razon: un Centro muerto no tiene que
  reaparecer de golpe.

  El problema estaba tres lineas mas abajo: lo anotado se BORRABA igual,
  muerto o no. Asi que al revivir no quedaba nada que restaurar. Y revivir no
  lo arregla por su cuenta: `HandleHealthChanged` vuelve a activar los
  OBJETOS, que es otra cosa — un renderer apagado adentro de un objeto activo
  sigue sin dibujarse. De ahi "todo igual pero invisible".

    python Tools/sim_centro_invisible_arania.py
"""
import io
import os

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


CENTRO = limpio(read('EnergyCenterEffects.cs'))
RUNTIME = limpio(read('BookMiniGameRuntime.cs'))
VENTANITA = limpio(read('PlayerPreviewWindow.cs'))
PROMPT = limpio(read('SpiderEscapePrompt.cs'))
ARANIA = limpio(read('SpiderHarpoonWeb.cs'))


# ======================================================================
# 1. El Centro que quedaba invisible
# ======================================================================
print('--- 1. el Centro invisible ---')

check('private void RestoreAbsorbedVisuals()' in CENTRO,
      'devolver los dibujos no es una pieza aparte: no se puede aplicar '
      'desde dos lados')

soltar = CENTRO[CENTRO.find('public void ReleaseFromBookAbsorption()'):]
# El corte va contra una linea de CODIGO: `limpio()` borra los comentarios,
# asi que un marcador `///` no existe en lo que se esta mirando.
soltar = soltar[:soltar.find('private void RestoreAbsorbedVisuals()')]

check('if (isDead) return;' in soltar,
      'se devuelven los dibujos aunque este muerto: un Centro muerto '
      'reapareceria de golpe encima de su propia animacion')
check('absorbedRenderers = null;' not in soltar,
      'lo anotado se sigue borrando al soltar estando muerto, que es '
      'exactamente lo que dejaba al Centro invisible para siempre')

revivir = CENTRO[CENTRO.find('private void HandleHealthChanged'):]
revivir = revivir[:revivir.find(chr(10) + '    private', 10)]

check('RestoreAbsorbedVisuals();' in revivir,
      'revivir no aplica lo que quedo pendiente: reactiva los OBJETOS, pero '
      'los renderers siguen apagados uno por uno')
check('visual.gameObject.SetActive(true)' in revivir,
      'revivir dejo de reactivar los objetos: si cambio, hay que volver a '
      'medir esto')


# ---- el modelo: absorber, morir, soltar, revivir ----
class Centro(object):
    """Lo justo de `EnergyCenterEffects` para seguir la visibilidad."""

    def __init__(self):
        self.renderer_on = True
        self.object_on = True
        self.dead = False
        self.absorbed = False
        self.saved = None          # lo que el libro anoto

    # ---- lo que hace el libro ----
    def absorber(self):
        if self.dead or self.absorbed:
            return

        self.absorbed = True
        self.saved = self.renderer_on
        self.renderer_on = False

    def soltar(self, tira_lo_guardado):
        if not self.absorbed:
            return

        self.absorbed = False

        if self.dead:
            # Como estaba: se borraba lo anotado igual.
            if tira_lo_guardado:
                self.saved = None
            return

        self.restaurar()

    def restaurar(self):
        if self.saved is None:
            return

        self.renderer_on = self.saved
        self.saved = None

    # ---- lo que hace la partida ----
    def morir(self):
        self.dead = True
        self.object_on = False

    def revivir(self, aplica_pendiente):
        self.dead = False
        self.object_on = True

        if aplica_pendiente:
            self.restaurar()

    @property
    def se_ve(self):
        return self.object_on and self.renderer_on


def partida(tira_lo_guardado, aplica_pendiente):
    """El mago lee un libro con el Centro adentro, muere, y revive."""
    centro = Centro()

    centro.absorber()               # el libro se lo traga
    centro.morir()                  # muere con el libro abierto
    centro.soltar(tira_lo_guardado)  # la muerte cierra el minijuego
    centro.revivir(aplica_pendiente)  # el gato revive todo

    return centro.se_ve


AHORA = partida(False, True)
ANTES = partida(True, False)

print('     tras morir con el libro abierto y revivir:')
print('       antes: el Centro %s' % ('se ve' if ANTES else 'QUEDA INVISIBLE'))
print('       ahora: el Centro %s' % ('se ve' if AHORA else 'QUEDA INVISIBLE'))

check(AHORA, 'el Centro sigue quedando invisible')

control(not ANTES,
        'borrando lo anotado al soltar estando muerto: no queda nada que '
        'restaurar, y revivir solo reactiva los objetos — el Centro vuelve '
        'con todo igual pero invisible, que es lo reportado')

# Y EL OTRO EXCESO: devolverlos sin mirar si esta muerto.
centro = Centro()
centro.absorber()
centro.morir()
centro.absorbed = True        # se lo suelta todavia muerto
centro.soltar(False)
centro.restaurar()            # lo que haria ignorar `isDead`

control(centro.renderer_on,
        'devolver los dibujos sin mirar si esta muerto: el Centro se '
        'prenderia en mitad de su propia animacion de morir')


# ======================================================================
# 2. La arania y el minijuego
# ======================================================================
print('')
print('--- 2. enganchado por la arania ---')

check('public static void PauseAndReturnToFight()' in RUNTIME,
      'los dos pasos —pausar y cerrar— siguen sueltos: repetidos de a pares '
      'un dia se escribe uno solo')

embudo = RUNTIME[RUNTIME.find('public static void PauseAndReturnToFight()'):]
embudo = embudo[:embudo.find(chr(10) + '    public', 10)]

check('PauseLive();' in embudo and 'AbilityBookWindow.CloseCurrent();' in embudo,
      'el embudo no hace las dos cosas')

check('BookMiniGameRuntime.PauseAndReturnToFight();' in PROMPT,
      'el boton de soltarse no pausa el minijuego: con el libro encima el '
      'jugador no lo ve ni lo alcanza')
check('BookMiniGameRuntime.PauseAndReturnToFight();' in VENTANITA,
      'la ventanita dejo de usar el embudo')

# EL MOMENTO: en `Show`, que es cuando "hay que apretar un boton" se vuelve
# cierto — no en la arania, para que lo herede lo que venga despues.
mostrar = PROMPT[PROMPT.find('public static void Show(Transform player, int remaining)'):]
mostrar = mostrar[:mostrar.find(chr(10) + '    public', 10)]

check('BookMiniGameRuntime.PauseAndReturnToFight();' in mostrar,
      'se pausa fuera de `Show`: cualquier otro que muestre el boton no '
      'heredaria el comportamiento')
check('SpiderEscapePrompt.Show(' in ARANIA,
      'la arania ya no muestra el boton: si cambio, hay que volver a medir')


# ---- el modelo: ¿llega el jugador al boton? ----
def alcanza_el_boton(libro_abierto, pausa, cierra):
    """Si el jugador puede ver Y apretar el boton de soltarse."""
    if not libro_abierto:
        return True

    # Pausar sin cerrar deja la ventana encima: el boton vive en el mundo.
    if pausa and not cierra:
        return False

    return cierra


CASOS = [
    ('sin minijuego abierto', False, False, False, True),
    ('con minijuego, sin hacer nada', True, False, False, False),
    ('con minijuego, pausando sin cerrar', True, True, False, False),
    ('con minijuego, pausando y cerrando', True, True, True, True),
]

print('     %-38s %s' % ('caso', 'alcanza el boton'))
for nombre, libro, pausa, cierra, esperado in CASOS:
    ok = alcanza_el_boton(libro, pausa, cierra)
    print('     %-38s %s' % (nombre, 'si' if ok else 'NO'))

    check(ok == esperado, 'el caso "%s" da %s' % (nombre, ok))

control(not alcanza_el_boton(True, False, False),
        'sin pausar nada: la arania se lleva al mago a la Grieta mientras el '
        'mira el libro, y el unico boton para soltarse esta tapado')

control(not alcanza_el_boton(True, True, False),
        'pausando el minijuego pero sin cerrar la ventana: el boton sigue '
        'tapado y encima el minijuego queda congelado en pantalla')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 4:
    print('RESULTADO: OK (lo nuevo pasa, los %d controles fallan)' % len(controles))
else:
    print('RESULTADO: MAL')
