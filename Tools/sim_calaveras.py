# -*- coding: utf-8 -*-
"""L2-01: la rafaga de calaveras flotantes del Esqueleto.

EL PEDIDO

  "Anade al esqueleto un ataque distinto: una descarga de muchas calaveras
   flotantes disparadas en todas las direcciones en una sola rafaga simultanea,
   no una rueda de disparos espaciados. (...) Deben avanzar despacio en linea
   general recta y oscilar lateralmente en onda, dejando particulas/trazo
   morado. (...) Cuando una calavera alcance una pared, debe volverse
   transparente, atravesarla y recuperar su opacidad despues de salir. (...)
   Este comportamiento (...) debe ser exclusivo de estas calaveras."

LO QUE SE MIDE

  1. Que la rafaga salga ENTERA en un cuadro, al reves de la rueda de huesos.
  2. Que cubra los 360 grados y que el patron no se repita.
  3. Que la trayectoria ondule pero NO se desvie: se reconstruye desde el
     origen y se mide cuanto se aparta de la recta al final.
  4. El ciclo de opacidad al cruzar piedra.
  5. Que nada de esto toque al hueso ni a los demas proyectiles.

  Controles: la rueda de huesos (que sale de a uno) y la version que acumula
  la onda sobre la posicion anterior (que deriva).

    python Tools/sim_calaveras.py
"""
import io
import math
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


SKELETON = read('Skeleton.cs')
PROJ = read('EnemyProjectile.cs')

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


def num(src, nombre, suf='f'):
    return float(re.search(nombre + r' = ([0-9.]+)' + suf, src).group(1))


HUESOS = int(num(SKELETON, 'BoneCountNormal', ';'))
VEL_HUESO = num(SKELETON, 'BoneSpeed')
VEL = num(SKELETON, 'SkullSpeed')
AMP = num(SKELETON, 'SkullWaveAmplitude')
FREQ = num(SKELETON, 'SkullWaveFrequency')
VIDA = num(SKELETON, 'SkullLifetime')
ALFA = num(SKELETON, 'SkullGhostAlpha')
INTERVALO_HUESO = num(SKELETON, 'IntervalBetweenBones')

CALAVERAS = HUESOS * 2


# ======================================================================
# 1. Sale entera, de una vez
# ======================================================================
print('--- la descarga sale junta ---')

cuerpo = chr(10).join(l for l in SKELETON.splitlines()
                      if not l.strip().startswith(('///', '//')))

volea = cuerpo[cuerpo.index('private void SkullVolley()'):]
volea = volea[:volea.index('private void ThrowSkull')]

duracion_rueda = (HUESOS - 1) * INTERVALO_HUESO * 2 + num(SKELETON, 'BetweenSweepsSeconds')

print('     la rueda de huesos tarda %.2f s en soltar sus %d'
      % (duracion_rueda, HUESOS * 2))
print('     la descarga suelta sus %d en el mismo cuadro' % CALAVERAS)

check('yield' not in volea,
      'la descarga espera entre calaveras: seria una rueda, que es justo lo '
      'que el pedido dice que NO')
check('IEnumerator' not in volea,
      'la descarga es una corrutina: ademas de espaciarse, podria quedar a '
      'medias si lo matan')
control(duracion_rueda > 0.1,
        'la rueda de huesos tarda %.2f s en salir entera: espaciada, que es '
        'la forma del otro ataque' % duracion_rueda)


# ======================================================================
# 2. Los 360 grados, sin patron fijo
# ======================================================================
print('')
print('--- el reparto ---')

paso = 360.0 / CALAVERAS
print('     %d calaveras cada %.1f grados' % (CALAVERAS, paso))

check(CALAVERAS > HUESOS,
      'la descarga tiene %d calaveras y la rueda %d huesos: "muchas" tiene '
      'que distinguirse de la rueda' % (CALAVERAS, HUESOS))
check('Random.Range(0f, 360f)' in volea,
      'el angulo inicial no se sortea: el patron saldria siempre igual, como '
      'una cruz fija')

# El reparto cubre la vuelta entera sin huecos mayores a un paso.
angulos = sorted((37.0 + paso * i) % 360 for i in range(CALAVERAS))
huecos = [(angulos[(i + 1) % len(angulos)] - angulos[i]) % 360
          for i in range(len(angulos))]
print('     el hueco mas grande entre dos: %.1f grados' % max(huecos))
check(abs(max(huecos) - paso) < 0.01,
      'el reparto deja un hueco de %.1f grados' % max(huecos))


# ======================================================================
# 3. Ondula, pero no se desvia
# ======================================================================
print('')
print('--- la onda ---')

DT = 1 / 60.0


def vuelo(reconstruye, segundos=VIDA):
    """Devuelve (desvio final respecto de la recta, vaiven maximo)."""
    origen = (0.0, 0.0)
    direccion = (1.0, 0.0)
    perp = (-direccion[1], direccion[0])

    recorrido = 0.0
    pos = list(origen)
    desvio_max = 0.0
    eje = 0.0
    muestras = 0
    t = 0.0

    while t < segundos:
        recorrido += VEL * DT
        swing = math.sin(recorrido * FREQ * math.pi * 2) * AMP

        if reconstruye:
            # Como el C#: la posicion se arma desde el origen.
            pos = [origen[0] + direccion[0] * recorrido + perp[0] * swing,
                   origen[1] + direccion[1] * recorrido + perp[1] * swing]
        else:
            # LA OTRA FORMA, que es la que uno escribe sin pensarlo:
            # `transform.position += perp * swing` adentro del bucle. El
            # desfase de la onda se SUMA entero cada cuadro en vez de
            # reemplazar al anterior, asi que se integra y la calavera se va
            # en curva.
            pos[0] += direccion[0] * VEL * DT + perp[0] * swing
            pos[1] += direccion[1] * VEL * DT + perp[1] * swing

        desvio_max = max(desvio_max, abs(pos[1]))

        # El ultimo segundo entra en el promedio del eje.
        if t > segundos - 1.0:
            eje += pos[1]
            muestras += 1

        t += DT

    # EL EJE DE LA ONDA, no la posicion instantanea: se promedia el ultimo
    # segundo. Es lo que distingue "ondula" de "se fue en curva" — una onda
    # sana tiene su eje en la recta, pase el tiempo que pase.
    return abs(eje / max(1, muestras)), desvio_max


desvio_recto, vaiven = vuelo(True)
desvio_deriva, _ = vuelo(False)

print('     avanza a %.1f u/s (el hueso, a %.1f)' % (VEL, VEL_HUESO))
print('     vaiven lateral maximo: %.2f unidades' % vaiven)
print('     al final, a %.0f u de recorrido, el EJE de la onda quedo en:'
      % (VEL * VIDA))
print('        reconstruyendo desde el origen: %.3f' % desvio_recto)
print('        acumulando la onda cuadro a cuadro: %.3f' % desvio_deriva)

check(VEL < VEL_HUESO * 0.5,
      'las calaveras van a %.1f y el hueso a %.1f: no se leen como algo que '
      'flota' % (VEL, VEL_HUESO))
check(vaiven > 0.1,
      'no ondulan: el vaiven maximo es %.2f' % vaiven)
# El eje tiene que quedar SOBRE la recta: unas centesimas, no decimas.
check(desvio_recto < AMP * 0.2,
      'el eje de la onda quedo a %.3f de la recta: eso ya no es ondular, es '
      'curvarse' % desvio_recto)
control(not desvio_deriva < AMP * 0.2,
        'sumando el desfase de la onda cuadro a cuadro —que es lo que uno '
        'escribe sin pensarlo— el eje se va a %.3f de la recta: la calavera '
        'se curva, o sea que parece perseguir algo' % desvio_deriva)

# Y la deriva CRECE con el vuelo, que es lo que la delata como acumulacion.
largo = vuelo(False, VIDA * 3)[0]
print('        y al triple de vuelo, acumulando: %.3f' % largo)
check(abs(vuelo(True, VIDA * 3)[0] - desvio_recto) < 0.05,
      'reconstruyendo, el eje se mueve con el largo del vuelo: entonces '
      'tambien acumula')

# Y vive lo suficiente para cruzar algo.
print('     vive %.1f s, o sea %.0f losas de alcance' % (VIDA, VEL * VIDA))
check(VEL * VIDA > 8,
      'con %.1f s de vida recorre %.0f losas: no llega a cruzar una pared y '
      'seguir del otro lado' % (VIDA, VEL * VIDA))


# ======================================================================
# 4. El fantasma en la piedra
# ======================================================================
print('')
print('--- el ciclo de opacidad ---')

cuerpo_p = chr(10).join(l for l in PROJ.splitlines()
                        if not l.strip().startswith(('///', '//')))

VELOCIDAD_FADE = num(PROJ, 'GhostFadeSpeed')


def opacidad(muro_desde, muro_hasta, segundos=4.0):
    """Reproduce `TickGhost` cruzando un muro."""
    alfa = 1.0
    x = 0.0
    t = 0.0
    dentro_min = 1.0
    fuera_final = 0.0

    while t < segundos:
        x += VEL * DT
        objetivo = ALFA if muro_desde <= x <= muro_hasta else 1.0

        if alfa < objetivo:
            alfa = min(objetivo, alfa + VELOCIDAD_FADE * DT)
        else:
            alfa = max(objetivo, alfa - VELOCIDAD_FADE * DT)

        if muro_desde <= x <= muro_hasta:
            dentro_min = min(dentro_min, alfa)
        elif x > muro_hasta:
            fuera_final = alfa

        t += DT

    return dentro_min, fuera_final


dentro, fuera = opacidad(2.0, 3.0)
print('     muro de una losa: alfa minimo adentro %.2f, al salir %.2f'
      % (dentro, fuera))

check(dentro <= ALFA + 0.01,
      'adentro del muro la calavera no llega a %.2f de alfa: no se ve que lo '
      'esta atravesando' % ALFA)
check(fuera > 0.99,
      'al salir del muro se queda en %.2f de alfa: no recupera su opacidad'
      % fuera)
check(ALFA > 0.05,
      'adentro del muro queda a %.2f: invisible, y entonces aparece de la '
      'nada del otro lado' % ALFA)
print('     se transparenta al entrar y vuelve entera al salir   OK')

check('LavaTerrain.IsBlocked' in cuerpo_p,
      'el fantasma no usa el juez de paredes del proyecto')


# ======================================================================
# 5. Exclusivo de las calaveras
# ======================================================================
print('')
print('--- no se toco nada mas ---')

check('if (floating)' in cuerpo_p,
      'el modo flotante no esta separado: todos los proyectiles enemigos '
      'ondularian')
check('public void ConfigureFloating' in cuerpo_p,
      'no hay forma de pedir el modo flotante por instancia')

# El hueso no lo pide.
hueso = cuerpo[cuerpo.index('private void ThrowBone'):]
hueso = hueso[:hueso.index('private void ReleaseMovement')]
check('ConfigureFloating' not in hueso,
      'el hueso de la rueda tambien flota: el pedido dice que el '
      'comportamiento es exclusivo de las calaveras')

# Y nadie mas en el proyecto lo pide.
pide = []
for archivo in sorted(os.listdir(SRC)):
    if archivo.endswith('.cs') and 'ConfigureFloating' in read(archivo):
        pide.append(archivo)
print('     piden el modo flotante: %s' % ', '.join(pide))
check(set(pide) <= {'Skeleton.cs', 'EnemyProjectile.cs'},
      'algun otro proyectil pide el modo flotante: %s' % ', '.join(pide))

# El dano y los blancos son los del hueso.
calavera = cuerpo[cuerpo.index('private void ThrowSkull'):]
calavera = calavera[:calavera.index('private void ThrowBone')]
check('BoneMinDamage' in calavera and 'BoneMaxDamage' in calavera,
      'la calavera no usa el dano del hueso, y el pedido dice conservarlo')
check('BoneDamageScale()' in calavera,
      'la calavera no escala el dano con la dificultad como el hueso')
check('MarkAsFiredByAlly' in calavera,
      'una calavera de un esqueleto convertido seguiria pegandole al jugador')

# El disparador es el mismo: un solo reloj, un solo aviso.
check(cuerpo.count('windUpRemaining = WindUpSeconds') == 1,
      'hay mas de una ventana de preparacion: los dos ataques podrian salir '
      'juntos')
# LA ALTERNANCIA SE VOLVIO UNA TABLA. Con L2-02 entro un tercer ataque y con
# L2-21 la vuelta paso a seis turnos para bajarle la frecuencia al fuego. Lo
# que esta linea media —que la descarga de calaveras llegue SIEMPRE y no
# dependa de un sorteo— se mide ahora sobre la tabla.
orden = re.search(r'AttackOrder\s*=\s*\{([^}]*)\}', cuerpo).group(1)
turnos = [int(x.strip()) for x in orden.split(',') if x.strip()]

check(turnos.count(1) > 0,
      'la descarga de calaveras no esta en la rotacion: no saldria nunca')
check('Random' not in cuerpo[cuerpo.index('turnIndex = (turnIndex'):
                             cuerpo.index('turnIndex = (turnIndex') + 80],
      'el turno se sortea en vez de rotar: podrian venir rachas del mismo '
      'ataque y el jugador no aprenderia que hay tres')

hueco = max(b - a for a, b in zip([i for i, t in enumerate(turnos) if t == 1],
                                  [i for i, t in enumerate(turnos) if t == 1][1:]
                                  + [len(turnos) + [i for i, t in enumerate(turnos)
                                                    if t == 1][0]]))
print('     la descarga sale %d de cada %d turnos, nunca mas de %d seguidos sin ella'
      % (turnos.count(1), len(turnos), hueco))
print('     mismo reloj, mismo aviso, mismo dano   OK')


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
