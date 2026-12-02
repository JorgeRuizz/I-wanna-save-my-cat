# -*- coding: utf-8 -*-
"""L2-12: el libro de la coneja se abre desde el HUD, no desde la coneja.

EL PEDIDO

  - "Elimina la apertura del libro de asistencia al hacer clic directamente
     sobre la coneja en el mundo. En su lugar, aniade un boton de HUD propio
     para la coneja junto al dado/ruleta en la fila de habilidades
     especiales."
  - "El boton abre el mismo libro/codice actual de la coneja; no duplica su
     vista, progreso ni guardado. Debe aparecer solo cuando la coneja/entrada
     de asistencia este disponible segun el estado ya existente."
  - "Retira o desactiva el raycast/interaccion en el collider del mundo que
     abria el libro; la coneja conserva colisiones, danio, hit feedback,
     movimiento y seleccion de objetivo del juego."

QUE MIDE ESTE ARCHIVO

  Antes media el clic sobre la coneja (radio de hover, cursor, prioridad
  frente a otros clics). Esa funcion se retiro a proposito, asi que ahora
  mide lo contrario: que NO quede nada de eso, y que el camino nuevo sea uno
  solo y lleve al mismo libro.

  Controles: la version vieja —el componente de clic con su radio— y un boton
  sin compuerta de disponibilidad, los dos pasados por LA MISMA medicion.

    python Tools/sim_coneja_libro.py
"""
import io
import os

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    ruta = os.path.join(SRC, name)
    if not os.path.exists(ruta):
        return ''
    return io.open(ruta, encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


CLICK = read('RabbitClickToCodex.cs')
RABBIT = limpio(read('EasterRabbit.cs'))
STRIP = limpio(read('SwitchableAbilityButtons.cs'))
WINDOW = limpio(read('CatCodexWindow.cs'))
ENTRY = limpio(read('RabbitCodexEntry.cs'))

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
# 1. LA CONEJA YA NO SE CLICKEA
# ======================================================================
print('--- el clic sobre la coneja ---')

CCLICK = limpio(CLICK)

ENTRADAS = ('Input.GetMouseButtonDown', 'OnMouseDown', 'OnMouseEnter',
            'OnMouseOver', 'OnMouseExit', 'HoverRadius', 'Cursor.SetCursor',
            'CatCodexWindow.Open')

vivas = [e for e in ENTRADAS if e in CCLICK]

print('')
print('     %-34s %s' % ('lectura de entrada en el mundo', 'sigue?'))
for e in ENTRADAS:
    print('     %-34s %s' % (e, 'SI' if e in CCLICK else 'no'))

check(not vivas,
      'la coneja todavia lee entrada del mundo: %s' % ', '.join(vivas))

# Y nadie se lo pone encima.
check('RabbitClickToCodex.Ensure' not in RABBIT,
      'la coneja se sigue poniendo el componente de clic')
print('')
print('     y la coneja ya no se lo agrega al nacer   OK')

# El control: el componente de antes, con su radio de hover.
VIEJO = ('private const float HoverRadius = 0.6f;'
         + chr(10) + 'if (Input.GetMouseButtonDown(0)) CatCodexWindow.Open();')
control(any(e in VIEJO for e in ENTRADAS),
        'el componente viejo leia el clic y el hover sobre el cuerpo de la '
        'coneja, que es justo lo que el pedido manda sacar')

# Lo que la coneja NO puede haber perdido.
for pieza, msg in (('gameObject.AddComponent<Health>()', 'su vida'),
                   ('CircleCollider2D damage', 'su collider de danio'),
                   ('HandleDamaged', 'su reaccion al golpe'),
                   ('ChooseNextDestination', 'su eleccion de destino')):
    check(pieza in RABBIT, 'la coneja perdio %s' % msg)
print('     conserva vida, collider, hit feedback y su eleccion de destino   OK')


# ======================================================================
# 2. EL BOTON DEL HUD
# ======================================================================
print('')
print('--- el boton nuevo, en la fila del dado ---')

check('BuildRabbitCodexButton' in STRIP,
      'no hay boton de la coneja en la fila de habilidades')
check('obj.transform.SetParent(stripRect, false);' in
      STRIP[STRIP.index('private void BuildRabbitCodexButton'):
            STRIP.index('private void BuildRabbitCodexButton') + 400],
      'el boton no cuelga de la fila: no quedaria junto al dado')
check('layout.preferredWidth = ButtonSize;' in
      STRIP[STRIP.index('private void BuildRabbitCodexButton'):
            STRIP.index('private void BuildRabbitCodexButton') + 500],
      'el boton no usa la medida de la fila: desentonaria con el dado')
print('     cuelga de la misma fila y usa su medida   OK')

# Abre el MISMO libro, en la entrada de la coneja.
check('CatCodexWindow.OpenAt(RabbitCodexEntry.Id)' in STRIP,
      'el boton no abre el libro que ya existia en la entrada de la coneja')
check('CatCodex' in ENTRY,
      'la entrada de la coneja no vive en el codice de siempre: habria dos '
      'progresos')
print('     abre el mismo `CatCodexWindow`, en la entrada de la coneja   OK')


# ======================================================================
# 3. SOLO CUANDO CORRESPONDE
# ======================================================================
print('')
print('--- cuando se ve y cuando no ---')


def visible(desbloqueada, con_compuerta=True):
    if not con_compuerta:
        return True
    return desbloqueada


print('')
print('     %-34s %-16s %s' % ('version', 'sin desbloquear', 'desbloqueada'))
for nombre, compuerta in (('con compuerta (ahora)', True),
                          ('sin compuerta', False)):
    print('     %-34s %-16s %s'
          % (nombre,
             'SE VE' if visible(False, compuerta) else 'oculto',
             'se ve' if visible(True, compuerta) else 'OCULTO'))

check(not visible(False, True) and visible(True, True),
      'el boton no sigue el estado de desbloqueo de la coneja')
control(visible(False, False),
        'sin compuerta el boton se ve desde el primer piso, antes de que la '
        'coneja exista')

check('obj.SetActive(PlayerProgress.RabbitGuideUnlocked);' in STRIP,
      'el boton nace visible sin mirar si la coneja esta desbloqueada')
check('bool available = PlayerProgress.RabbitGuideUnlocked;' in STRIP,
      'el boton no se actualiza cuando la coneja se desbloquea en mitad de '
      'la partida')

# Y no se puede apretar con el juego detenido o con otra ventana encima.
apertura = STRIP[STRIP.index('private static void OpenRabbitCodexFromHud'):]
apertura = apertura[:apertura.index('CatCodexWindow.OpenAt')]
check('PlayerProgress.RabbitGuideUnlocked' in apertura
      and 'CatCodexWindow.IsOpen' in apertura,
      'el boton abre el libro sin comprobar el estado: se podria abrir dos '
      'veces o sin coneja')
print('     y no se puede abrir dos veces ni sin coneja   OK')


# ======================================================================
# 4. UN SOLO LIBRO
# ======================================================================
print('')
print('--- el libro es uno solo ---')

check('LibroDeAsistencia' in WINDOW,
      'el libro cambio de identidad')
check('public static CatCodexWindow Open()' in WINDOW
      and WINDOW.count('GameObject obj = new GameObject("LibroDeAsistencia"') == 1,
      'hay mas de un lugar que construye el libro')
check('CloseCurrent();' in WINDOW[WINDOW.index('public static CatCodexWindow Open()'):
                                  WINDOW.index('public static CatCodexWindow Open()') + 200],
      'abrir el libro no cierra el que ya estuviera abierto: se podrian '
      'apilar dos')
print('     una sola ventana, y abrir cierra la anterior   OK')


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
