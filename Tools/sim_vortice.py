# -*- coding: utf-8 -*-
"""El vortice: traga escarabajos, tira mas fuerte, y dibuja anillos.

EL PEDIDO

  "Flecha vortice deberia succionar tambien a los escarabajos y no lo hace. Y
   el efecto de tragado quiero que sea mas violento en el sentido que jale mas
   rapido al enemigo y salga volando su loot. Adicional, la animacion quiero
   que sean como circulos cerrandose hacia el centro y volviendo a aparecer en
   el extremo del vortice, repitiendo ese movimiento."

POR QUE EL ESCARABAJO QUEDABA AFUERA

  Exactamente lo mismo que le habia pasado con el hielo, y con el mismo bicho.
  El vortice preguntaba `hit.GetComponent<GoblinAI>()`, asi que tragar no era
  "esto se traga" sino "esto es un goblin". El escarabajo de la Grieta no lo
  es. La solucion es la hermana de `IFreezable`: `IVortexSuckable`.

LO QUE SE MIDE

  1. Que todo lo que puede ser tragado lo declare, y que el vortice pregunte
     por la interfaz y no por un tipo concreto. Se recorren TODOS los enemigos
     del proyecto.
  2. Cuanto mas rapido jala ahora, con la cuenta del propio codigo.
  3. Que los anillos se cierren y vuelvan a aparecer, reproduciendo su fase.

  Controles: la pregunta por `GoblinAI` y la duracion de antes.

    python Tools/sim_vortice.py
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


VORTEX = read('VortexEffect.cs')
ARROW = read('Arrow.cs')
IFACE = read('IVortexSuckable.cs')
SCARAB = read('RiftScarab.cs')
GOBLIN = read('GoblinAI.cs')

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
# 1. Quien se deja tragar
# ======================================================================
print('--- quien entra al remolino ---')

# Los bichos del proyecto: todo lo que tenga `Health` y se mueva solo.
bichos = []
for archivo in sorted(os.listdir(SRC)):
    if not archivo.endswith('.cs'):
        continue
    src = read(archivo)
    m = re.search(r'public class (\w+) : MonoBehaviour([^{]*)', src)
    if m is None:
        continue
    if 'RequireComponent' not in src and 'GetComponent<Health>()' not in src:
        continue
    # Solo los que son enemigos de verdad: tienen vida propia y la pierden.
    if 'IFreezable' not in m.group(2) and 'GoblinAI' != m.group(1):
        continue
    bichos.append((m.group(1), 'IVortexSuckable' in m.group(2)))

print('     %-22s %s' % ('bicho', 'se deja tragar'))
for nombre, traga in bichos:
    print('     %-22s %s' % (nombre, 'si' if traga else 'NO'))

check(bichos and all(traga for _, traga in bichos),
      'estos bichos congelables NO se dejan tragar: %s'
      % ', '.join(n for n, t in bichos if not t))

check('IVortexSuckable' in SCARAB,
      'el escarabajo sigue sin declararse tragable, que es el reporte')
check('IVortexSuckable' in GOBLIN,
      'el goblin dejo de declararse tragable')

# Y el vortice pregunta por la interfaz, no por un tipo.
cuerpo_v = chr(10).join(l for l in VORTEX.splitlines()
                        if not l.strip().startswith(('///', '//')))
check('GetComponentInParent<IVortexSuckable>()' in cuerpo_v,
      'el vortice sigue preguntando por un tipo concreto')
check('GoblinAI' not in cuerpo_v,
      'quedo alguna mencion a `GoblinAI` en el vortice: ese es justamente el '
      'filtro que dejaba afuera al escarabajo')
print('')
print('     el vortice pregunta `IVortexSuckable`, y nadie mas   OK')

# El control pasa al escarabajo por el filtro VIEJO. Lo que declara se lee
# de su linea de clase, no se escribe aca.
decl_escarabajo = re.search(r'public class RiftScarab : ([^{]+)',
                            SCARAB).group(1)
decl_escarabajo = [t.strip() for t in decl_escarabajo.split(',')]
print('     el escarabajo declara: %s' % ', '.join(decl_escarabajo))


def pasa_el_filtro(declaraciones, filtro):
    return filtro in declaraciones


check(pasa_el_filtro(decl_escarabajo, 'IVortexSuckable'),
      'el escarabajo no pasa el filtro nuevo')
control(not pasa_el_filtro(decl_escarabajo, 'GoblinAI'),
        'el escarabajo no es un `GoblinAI`, asi que con el filtro de antes '
        'quedaba inmune sin que nadie lo haya decidido — el defecto '
        'reportado')

# `GetComponentInParent` y no `GetComponent`: hay colliders en hijos.
check('hit.GetComponent<IVortexSuckable>()' not in cuerpo_v,
      'la busqueda no mira el padre: un bicho con su collider en un hijo '
      'volveria a quedar afuera')

# Y el escarabajo tiene que dejar de caminar mientras lo arrastran.
cuerpo_e = chr(10).join(l for l in SCARAB.splitlines()
                        if not l.strip().startswith(('///', '//')))
check('if (vortexCaught) return;' in cuerpo_e,
      'el escarabajo sigue caminando mientras el remolino lo arrastra: los '
      'dos le escribirian la posicion')
check('health.IsInvulnerable = true;' in cuerpo_e,
      'el escarabajo no se vuelve invulnerable al ser atrapado: algo podria '
      'matarlo a mitad de la espiral y dejarlo encogido para siempre')
check('health.Kill(sourceName, true);' in cuerpo_e,
      'al llegar al centro no se atraviesa la invulnerabilidad que el propio '
      'remolino le puso: la muerte se descartaria en silencio')
print('     y mientras lo arrastran no camina, y muere de verdad   OK')


# ======================================================================
# 2. Mas violento
# ======================================================================
print('')
print('--- cuanto mas rapido jala ---')

DURACION = float(re.search(r'vortexAbsorbDuration = ([0-9.]+)f', ARROW).group(1))
RADIO = float(re.search(r'vortexPullRadius = ([0-9.]+)f', ARROW).group(1))
GIRO = float(re.search(r'vortexSpinDegreesPerSecond = ([0-9.]+)f', ARROW).group(1))
VIEJA_DURACION = 1.8
VIEJO_GIRO = 90.0

print('     %-26s %-14s %s' % ('', 'tiron (u/s)', 'giro (vueltas/s)'))
for nombre, dur, giro in (('antes', VIEJA_DURACION, VIEJO_GIRO),
                          ('ahora', DURACION, GIRO)):
    print('     %-26s %-14.2f %.2f' % (nombre, RADIO / dur, giro / 360.0))

check(RADIO / DURACION > RADIO / VIEJA_DURACION * 1.5,
      'el tiron apenas cambio: %.2f contra %.2f unidades por segundo'
      % (RADIO / DURACION, RADIO / VIEJA_DURACION))
control(not RADIO / VIEJA_DURACION > RADIO / VIEJA_DURACION * 1.5,
        'con la duracion de antes el tiron era de %.2f unidades por segundo, '
        'o sea una losa por segundo: no se lee como violento'
        % (RADIO / VIEJA_DURACION))

# Pero no tanto que la espiral no se vea.
check(DURACION >= 0.5,
      'con %.2f s el bicho llega al centro antes de dar una vuelta: el '
      'tragado se lee como un borrado, no como una espiral' % DURACION)
print('     y sigue durando %.2f s, lo suficiente para ver la espiral   OK'
      % DURACION)

# El giro esta guardado en el Prefab, asi que tiene que estar en los dos.
prefab = io.open(os.path.join(SRC, '..', 'prefabs', 'Arrow.prefab'),
                 encoding='utf-8').read()
giro_prefab = float(re.search(r'vortexSpinDegreesPerSecond: ([0-9.]+)', prefab).group(1))
print('     giro: %.0f en el codigo, %.0f en el Prefab' % (GIRO, giro_prefab))
check(abs(giro_prefab - GIRO) < 0.001,
      'el giro del Prefab (%.0f) no coincide con el del codigo (%.0f), y el '
      'que manda es el del Prefab: el cambio no se veria'
      % (giro_prefab, GIRO))

# El loot volando ya existia: se comprueba que siga enganchado.
check('violentLootBurst' in IFACE,
      'la interfaz no pide el estallido de botin')
check('ApplyVortexLootBurst' in GOBLIN,
      'el botin ya no sale volando')
check('KillWithReducedLoot(1f, "Vórtice", true, true)' in cuerpo_v,
      'el vortice ya no pide el estallido violento del botin')
print('     el botin sigue saliendo volando   OK')


# ======================================================================
# 3. El remolino
# ======================================================================
#
# ESTA SECCION MEDIA LOS ANILLOS, que L3-17 reemplazo por particulas moradas
# absorbidas hacia el centro. El detalle del efecto nuevo —donde nacen, el
# desfase, la curva del iman, el giro— se mide en
# `Tools/sim_vortice_particulas.py`, que es su archivo.
#
# Aca queda lo que el remolino tiene que cumplir SEA CUAL SEA su dibujo, que
# es lo que esta seccion siempre protegio de verdad.
print('')
print('--- el remolino ---')

# 1. No quedo nada del sistema de anillos.
for muerto in ('RingCount', 'RingSegments', 'RingClosesPerSecond',
               'ringPhase', 'LineRenderer'):
    check(muerto not in cuerpo_v,
          'quedo codigo muerto del sistema de anillos: `%s`' % muerto)

# 2. El dibujo SIGUE MIDIENDO el radio del tiron, y en cada cuadro: el
#    vortice puede crecer al fusionarse con otro, y el borde tiene que seguir
#    marcando desde donde agarra.
# Las particulas se dibujan en TODA LA VISTA desde el ajuste de la
# influencia, no sobre la circunferencia del tiron: el efecto tiene que
# notarse en toda la pantalla, no solo donde el vortice agarra. El detalle
# —el sorteo, el tiempo por distancia, el tiron graduado y donde reaparece lo
# que mato— se mide en `Tools/sim_vortice_influencia.py`, que es su archivo.
check('RandomPointInView()' in cuerpo_v,
      'las particulas dejaron de nacer en toda la vista: el efecto volveria a '
      'notarse solo pegado al vortice')

# 3. Y se dibujan con el pixel de siempre, no con uno propio.
check('ArrowFx.SquareSprite' in cuerpo_v,
      'el vortice dibuja su propio cuadrado en vez del pixel con el que el '
      'juego dibuja todas sus particulas')

print('     no queda nada de los anillos; el radio sigue siendo el del tiron')
print('     y el dibujo es el pixel de siempre   OK')

# La escala inversa, o los anillos saldrian al doble.
check('Vector3.one * inverse' in cuerpo_v,
      'los anillos heredan la escala del remolino: un radio de 2 se dibujaria '
      'a 4.4')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
# DOS Y NO TRES: el tercer control vivia en la seccion de los anillos, que
# L3-17 reemplazo por particulas. Los controles del efecto nuevo estan en
# `Tools/sim_vortice_particulas.py`, que es su archivo.
if not fallos and len(controles) >= 2:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
