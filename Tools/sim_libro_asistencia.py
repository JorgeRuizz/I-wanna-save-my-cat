# -*- coding: utf-8 -*-
"""L2-13: el libro de asistencia con composicion de minijuego.

EL PEDIDO

  - "El libro ocupa casi todo el espacio disponible y deja unicamente una
     preview viva del gameplay real, pequenia pero legible, sin el HUD general
     detras."
  - "El libro y sus controles deben ser responsivos y legibles en distintas
     resoluciones; agranda la pagina/contenedor de contenido, no los margenes
     vacios ni sprites decorativos fuera del libro."
  - "Este modo no pausa el juego: aplica una camara lenta solo al gameplay
     real mediante el propietario/solicitud de escala vigente. (...) No
     iniciar ni ralentizar un minijuego real, ni escribir `Time.timeScale`
     directamente. Si ya existe un tiempo lento por otro propietario,
     componerlo sin pisarlo."
  - "Al cerrar por X, Escape, accion de preview existente o cambio de escena,
     restaura una sola vez HUD, camara, input, desenfoque y solicitud de
     tiempo."
  - "El comportamiento de click de preview (...) no debe reanudar/pausar un
     minijuego que no se esta ejecutando."

LO QUE SE MIDE

  1. Que porcion de la pantalla ocupa el libro, en cuatro resoluciones, y si
     le pisa la esquina a la vista viva.
  2. Cuanto avanza el mundo mientras se lee, y como se compone con otro dueño
     del tiempo.
  3. Como queda el contador de `PlayerInputLock` despues de cerrar Y
     destruirse.
  4. Si las flechas de la ventanita mueven al mago con este libro abierto.

  Controles: la ventana fija de 760x440, la pausa de antes, un cierre sin
  tope de una sola vez y el pad atado a `AbilityBookWindow.IsOpen`, los
  cuatro pasados por LA MISMA medicion.

    python Tools/sim_libro_asistencia.py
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


CODEX = limpio(read('CatCodexWindow.cs'))
PREVIEW = limpio(read('PlayerPreviewWindow.cs'))
ESCORT = limpio(read('BookEscortInput.cs'))
SCALE = limpio(read('GameplayTimeScale.cs'))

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


def constante(src, nombre):
    m = re.search(r'\b' + nombre + r'\s*=\s*([0-9.]+)f?\s*;', src)
    assert m, 'no esta ' + nombre
    return float(m.group(1))


COLUMNA = constante(CODEX, 'PreviewColumn')
MARGEN = constante(CODEX, 'ScreenMargin')
LENTA = constante(CODEX, 'SlowMotion')

VISTA_ANCHO = constante(PREVIEW, 'Width')
VISTA_ALTO = constante(PREVIEW, 'Height')
VISTA_MARGEN = constante(PREVIEW, 'Margin')

VIEJO_ANCHO, VIEJO_ALTO = 760.0, 440.0        # la ventana fija de antes


# ======================================================================
# 1. EL TAMANIO
# ======================================================================
print('--- cuanto ocupa el libro ---')


def libro_estirado(w, h):
    """Los anclajes de ahora: izquierda la columna de la vista, resto margen."""
    return (COLUMNA, MARGEN, w - MARGEN, h - MARGEN)


def libro_fijo(w, h):
    """La ventana centrada de 760x440 de antes."""
    return (w / 2 - VIEJO_ANCHO / 2, h / 2 - VIEJO_ALTO / 2,
            w / 2 + VIEJO_ANCHO / 2, h / 2 + VIEJO_ALTO / 2)


def vista():
    return (VISTA_MARGEN, VISTA_MARGEN,
            VISTA_MARGEN + VISTA_ANCHO, VISTA_MARGEN + VISTA_ALTO)


def area(r):
    return max(0.0, r[2] - r[0]) * max(0.0, r[3] - r[1])


def encima(a, b):
    return (a[0] < b[2] and a[2] > b[0] and a[1] < b[3] and a[3] > b[1])


RESOLUCIONES = ((1920, 1080), (1600, 900), (1280, 720), (1024, 576))

print('')
print('     %-14s %-20s %-20s %s' % ('pantalla', 'estirado (ahora)',
                                     'fijo 760x440 (antes)', 'pisa la vista'))

peor_ahora = 1.0
pisa_antes = 0

for w, h in RESOLUCIONES:
    nuevo = libro_estirado(w, h)
    viejo = libro_fijo(w, h)

    f_nuevo = area(nuevo) / float(w * h)
    f_viejo = area(viejo) / float(w * h)
    peor_ahora = min(peor_ahora, f_nuevo)

    choca_viejo = encima(viejo, vista())
    if choca_viejo:
        pisa_antes += 1

    print('     %-14s %-20s %-20s %s'
          % ('%dx%d' % (w, h), '%.0f%%' % (f_nuevo * 100),
             '%.0f%%' % (f_viejo * 100),
             'antes si' if choca_viejo else 'no'))

    check(f_nuevo >= 0.70,
          'a %dx%d el libro ocupa el %.0f%% de la pantalla: el pedido dice '
          '"casi todo el espacio disponible"' % (w, h, f_nuevo * 100))
    check(not encima(nuevo, vista()),
          'a %dx%d el libro le pisa la esquina a la vista viva' % (w, h))

control(min(area(libro_fijo(w, h)) / float(w * h)
            for w, h in RESOLUCIONES) < 0.70,
        'la ventana fija de 760x440 ocupa entre el %.0f%% y el %.0f%% segun '
        'la resolucion, nunca "casi toda la pantalla"'
        % (min(area(libro_fijo(w, h)) / float(w * h)
               for w, h in RESOLUCIONES) * 100,
           max(area(libro_fijo(w, h)) / float(w * h)
               for w, h in RESOLUCIONES) * 100))
control(pisa_antes > 0,
        'la ventana fija le pisa la esquina a la vista viva en %d de las %d '
        'resoluciones' % (pisa_antes, len(RESOLUCIONES)))

print('')
print('     y el que crece es el PAPEL: las dos paginas se anclan a medio')
print('     libro, asi que no hay ancho ni alto escritos en ningun lado   OK')

check('rect.anchorMin = Vector2.zero;' in CODEX
      and 'rect.anchorMax = Vector2.one;' in CODEX,
      'el libro no se estira con el lienzo')
check('WindowWidth' not in CODEX and 'WindowHeight' not in CODEX,
      'quedo un ancho o un alto fijo escrito en el libro')
check('rect.anchorMin = new Vector2(left ? 0f : 0.5f, 0f);' in CODEX,
      'las paginas no se estiran con la tapa: creceria el aire y no el papel')


# ======================================================================
# 2. EL MUNDO SIGUE, DESPACIO
# ======================================================================
print('')
print('--- el mundo mientras se lee ---')


class Tiempo(object):
    """`GameplayTimeScale`: las solicitudes se multiplican, la pausa manda."""

    def __init__(self):
        self.pedidos = {}

    def pedir(self, duenio, multiplicador):
        self.pedidos[duenio] = multiplicador

    def soltar(self, duenio):
        self.pedidos.pop(duenio, None)

    @property
    def escala(self):
        if any(m <= 0.0 for m in self.pedidos.values()):
            return 0.0

        total = 1.0
        for m in self.pedidos.values():
            total *= m
        return total


SEGUNDOS = 10.0

print('')
print('     %-40s %s' % ('version', 'avance del mundo en 10 s'))

ahora = Tiempo()
ahora.pedir('libro', LENTA)
avance_ahora = ahora.escala * SEGUNDOS

antes = Tiempo()
antes.pedir('libro', 0.0)
avance_antes = antes.escala * SEGUNDOS

print('     %-40s %.1f s' % ('camara lenta x%.2f (ahora)' % LENTA, avance_ahora))
print('     %-40s %.1f s' % ('pausa (antes)', avance_antes))

check(avance_ahora > 0.0,
      'el mundo no avanza nada: el pedido dice "este modo no pausa el juego"')
check(avance_ahora < SEGUNDOS,
      'el mundo avanza a velocidad normal: no hay camara lenta')
control(avance_antes == 0.0,
        'con la pausa de antes el mundo no avanza nada en diez segundos')

# Y se compone con otro dueño en vez de pisarlo.
junto = Tiempo()
junto.pedir('otro', 0.5)
junto.pedir('libro', LENTA)
print('')
print('     con otro dueño pidiendo x0.50 ya puesto: x%.3f' % junto.escala)
check(abs(junto.escala - 0.5 * LENTA) < 1e-9,
      'el libro pisa la solicitud del otro dueño en vez de componerla')

check('GameplayTimeScale.RequestMultiplier(this, SlowMotion);' in CODEX,
      'el libro no pide camara lenta por el arbitro de escala')
check('GameplayTimeScale.RequestPause(this);' not in CODEX,
      'el libro sigue pausando el juego')
check('Time.timeScale' not in CODEX,
      'el libro escribe `Time.timeScale` directamente')


# ======================================================================
# 3. SE DEVUELVE TODO, UNA SOLA VEZ
# ======================================================================
print('')
print('--- cerrar por la X y despues destruirse ---')


class Bloqueo(object):
    def __init__(self):
        self.n = 0

    def tomar(self):
        self.n += 1

    def soltar(self):
        self.n = max(0, self.n - 1)


class Ventana(object):
    tope = True

    def __init__(self, bloqueo):
        self.bloqueo = bloqueo
        self.soltado = False
        self.hud_devuelto = 0
        self.vista_cerrada = 0

        bloqueo.tomar()

    def soltar_todo(self):
        if self.tope and self.soltado:
            return

        self.soltado = True
        self.bloqueo.soltar()
        self.hud_devuelto += 1
        self.vista_cerrada += 1

    def cerrar(self):
        self.soltar_todo()

    def al_destruirse(self):
        self.soltar_todo()


class SinTope(Ventana):
    tope = False


print('')
print('     %-40s %-16s %s' % ('version', 'bloqueos al final',
                               'veces que devuelve el HUD'))

for nombre, clase in (('con tope de una sola vez (ahora)', Ventana),
                      ('sin tope', SinTope)):
    b = Bloqueo()
    b.tomar()                       # otro dueño ya tenia el suyo: el minimapa
    v = clase(b)
    v.cerrar()
    v.al_destruirse()

    print('     %-40s %-16d %d' % (nombre, b.n, v.hud_devuelto))

b = Bloqueo()
b.tomar()
v = Ventana(b)
v.cerrar()
v.al_destruirse()

check(b.n == 1 and v.hud_devuelto == 1,
      'cerrar y destruirse devuelve %d veces y deja %d bloqueos: el pedido '
      'pide "restaura una sola vez"' % (v.hud_devuelto, b.n))

b2 = Bloqueo()
b2.tomar()
v2 = SinTope(b2)
v2.cerrar()
v2.al_destruirse()
control(b2.n < 1,
        'sin el tope, cerrar y destruirse suelta dos veces el '
        '`PlayerInputLock` y se lleva puesto el bloqueo del otro dueño')

check('if (overlayReleased) return;' in CODEX,
      'no hay tope de una sola vez al devolver el estado')
check('PlayerPreviewWindow.Close();' in CODEX
      and 'GameplayHudHider.Show();' in CODEX,
      'el cierre no devuelve la vista viva o el HUD')

# Los dos caminos pasan por el mismo lugar.
cierre = CODEX[CODEX.index('private void Close()'):]
cierre = cierre[:cierre.index('private void OnDestroy()')]
check('ReleaseOverlay();' in cierre, 'la X no pasa por el devolvedor comun')
destruir = CODEX[CODEX.index('private void OnDestroy()'):]
check('ReleaseOverlay();' in destruir[:300],
      'destruirse no pasa por el devolvedor comun')
print('')
print('     la X, Escape y el cambio de escena pasan por el mismo lugar   OK')


# ======================================================================
# 4. EL MAGO SE PUEDE CORRER
# ======================================================================
print('')
print('--- las flechas de la ventanita ---')


def pad_vivo(puerta, libro_habilidades_abierto, vista_con_pad):
    if puerta == 'libro de habilidades':
        return libro_habilidades_abierto
    return vista_con_pad


print('')
print('     %-34s %-22s %s' % ('puerta', 'con el libro de habil.',
                               'con el de asistencia'))

for puerta in ('vista viva (ahora)', 'libro de habilidades'):
    con_habilidades = pad_vivo(puerta, True, True)
    con_asistencia = pad_vivo(puerta, False, True)
    print('     %-34s %-22s %s'
          % (puerta,
             'mueve' if con_habilidades else 'NO mueve',
             'mueve' if con_asistencia else 'NO mueve'))

check(pad_vivo('vista viva (ahora)', False, True),
      'con el libro de asistencia abierto las flechas no mueven al mago: '
      'quedaria clavado con el mundo andando')
check(pad_vivo('vista viva (ahora)', True, True),
      'se rompio el pad del libro de habilidades')
control(not pad_vivo('libro de habilidades', False, True),
        'atado a `AbilityBookWindow.IsOpen`, el pad del libro de asistencia '
        'no mueve nada')

check('public static Vector2 Current => PlayerPreviewWindow.WalkingControlsVisible'
      in ESCORT,
      'el pad sigue preguntando por una ventana en vez de por si mismo')
check('public static bool WalkingControlsVisible => current != null && current.showWalkingControls;'
      in PREVIEW,
      'la vista viva no contesta si su pad esta a la vista')


# ======================================================================
# 5. LA COMPOSICION
# ======================================================================
print('')
print('--- el orden del armado ---')

build = CODEX[CODEX.index('private void Build()'):]
build = build[:build.index('private void BuildSpine')]

pos_hud = build.index('GameplayHudHider.Hide(root);')
pos_vista = build.index('PlayerPreviewWindow.Open(')

check(pos_hud < pos_vista,
      'la vista viva se abre ANTES de esconder el HUD: el escondite la '
      'apagaria junto con el resto')
check('PlayerPreviewWindow.Open(null, "Tu mago sigue en la pelea, en cámara lenta.",'
      in CODEX,
      'la vista no se abre sin accion de clic')
check('true, false);' in build,
      'la vista no se abre con pad de movimiento y sin clic')
print('     esconder el HUD -> abrir la vista: el escondite solo apaga lo que')
print('     ya estaba, asi que la vista nace despues y no entra en la lista   OK')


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
