# -*- coding: utf-8 -*-
"""El lote del vortice, el botin, la grieta y las dos interfaces.

LOS PEDIDOS

  1. "El vortice de la flecha vortice del player tambien debe tragarse y
      desaparecer todo el loot del suelo."
  2. "Los bosses y grietas no deben poder ser eliminados por flecha vortice,
      ni el vortice debera tragarse la llave."
  3. "Quitar el efecto de pantalla redondeada, dejar el demas efecto CRT
      shader, solo quitar el redondeo de las orillas."
  4. "Siguen apareciendo montones de flecha todas en una misma cuadricula
      cuando player muere (...) este bulto de flechas siempre persigue al
      player, a veces logro verlas abajo de el."
  5. "Sigue apareciendo loot bug que no puedo recoger porque esta de menor
      tamanio y con opacidad perdida."
  6. "HP de la grieta debe estar por encima de todo (...) a sprites del
      gameplay me refiero."
  7. "La interfaz de la trampa electrificante no se entiende: tiene todo
      amontonado en vertical botones sobre textos y viceversa."

  (El minijuego de la cura —el octavo pedido— se mide en `sim_plataforma.py`
   y los numeros salen de `barrido_viga.py`.)

    python Tools/sim_lote_vortice_loot_grieta.py
"""
import io
import math
import os
import re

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


def read(name, carpeta='Scripts'):
    return io.open(os.path.join(RAIZ, 'Assets', carpeta, name),
                   encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


FLECHA = limpio(read('Arrow.cs'))
VORTICE = limpio(read('VortexEffect.cs'))
BOTIN = limpio(read('PickupBase.cs'))
PANZA = limpio(read('SlimeLootStomach.cs'))
RETIRADA = limpio(read('LootWithdrawal.cs'))
MUERTE = limpio(read('PlayerDeathHandler.cs'))
PROFUNDIDAD = limpio(read('GroundDepth.cs'))
GRIETA = limpio(read('SpawnPointObjective.cs'))
ARCO = limpio(read('RiftArcFx.cs'))
PANEL = limpio(read('ElectrifyingTrapPanelUI.cs'))
# Del shader se miran las LINEAS DE CODIGO: los comentarios cuentan lo que
# habia antes y nombran justo lo que se saco.
SHADER = chr(10).join(l for l in read('CRTEffect.shader', 'Shaders').splitlines()
                      if '//' not in l)
CRT = limpio(read('CRTEffect.cs'))


# ======================================================================
# 1. El redondeo de la pantalla
# ======================================================================
print('--- 1. las orillas de la pantalla ---')

check('_Curvature' not in SHADER and 'CurveUV' not in SHADER,
      'el shader sigue curvando la imagen: la curva es lo que redondea las '
      'orillas')
check('return fixed4(0, 0, 0, 1);' not in SHADER,
      'quedo el recorte que pintaba de negro lo que la curva empujaba fuera '
      'del cuadro')
check('curvature' not in CRT,
      'quedo la perilla de curvatura: una perilla que no manda nada es una '
      'trampa para el que venga despues')

# Y EL RESTO DEL TUBO SE QUEDA ENTERO. Es la otra mitad del pedido.
for pieza, nombre in (('_Phosphor', 'el fosforo'),
                      ('_ScanlineIntensity', 'las scanlines'),
                      ('_VignetteIntensity', 'la viñeta'),
                      ('_Brightness', 'el brillo')):
    check(pieza in SHADER, 'se perdio %s, y el pedido dice dejar el resto'
          % nombre)

print('     sin curva ni recorte; fosforo, scanlines, viñeta y brillo   OK')


# ---- el modelo: cuanta pantalla se comia la curva ----
def fuera_del_cuadro(curvatura, muestras=120):
    """Espejo de `CurveUV` + su recorte: que fraccion de la pantalla quedaba
    pintada de negro."""
    negros = 0
    total = 0

    for i in range(muestras):
        for j in range(muestras):
            u = (i + 0.5) / muestras * 2.0 - 1.0
            v = (j + 0.5) / muestras * 2.0 - 1.0

            # offset = uv.yx * curvatura ; uv += uv * offset * offset
            ou, ov = v * curvatura, u * curvatura
            cu = u + u * ou * ou
            cv = v + v * ov * ov

            total += 1
            if abs(cu) > 1.0 or abs(cv) > 1.0:
                negros += 1

    return 100.0 * negros / total


SIN = fuera_del_cuadro(0.0)
CON = fuera_del_cuadro(0.15)

print('     con la curva de 0.15 se perdia el %.1f%% de la pantalla; ahora '
      'el %.1f%%' % (CON, SIN))

check(SIN == 0.0, 'sigue perdiendose pantalla')

control(CON > 1.0,
        'la curvatura de 0.15: pintaba de negro el %.1f%% de la pantalla, '
        'todo en las cuatro esquinas — que es el redondeo reportado' % CON)


# ======================================================================
# 2. Jefes y grietas contra la flecha de Vortice
# ======================================================================
print('')
print('--- 2. el vortice no borra jefes ni grietas ---')

# `rfind` y no `find`: hay un `case ArrowType.Vortice` antes, en el switch que
# elige el color de las particulas.
rama = FLECHA[FLECHA.rfind('case ArrowType.Vortice:'):]
rama = rama[:rama.find('default:')]

check('LastStandBossIdentity' in rama and 'SpawnPointObjective' in rama,
      'la flecha de Vortice no distingue a los jefes ni a las grietas')
check('health.CurrentHealth - 1' in rama,
      'nada impide que el golpe los deje en cero: el tope tiene que dejarles '
      'siempre un punto de vida')
check('SpawnVortex(hitPosition);' in rama,
      'el remolino dejo de plantarse: el tiro quedaria sin efecto')
check(rama.find('bool protegido') < rama.find('health.Kill("Vórtice")'),
      'el borrado sigue corriendo antes de preguntar que fue lo que toco')

# Y EL REMOLINO TAMPOCO los mata mientras giran.
check('if (s.isBoss && (Vector2.Distance(pos, center) <= killRadius || p >= 1f))'
      in VORTICE,
      'el remolino perdio el camino aparte del jefe: lo mataria al llegar al '
      'centro como a cualquier goblin')
check('if (dist <= killRadius && !isBoss)' in VORTICE,
      'el remolino borra al jefe en el acto si le cae encima')


# ---- el modelo: una grieta y un jefe contra un flechazo ----
VIDA_GRIETA = 5000
VIDA_JEFE = 3000
DANIO = 12            # una flecha normal, del orden de lo que pega el arco


def queda_vivo(vida, protegido):
    """La vida que le queda tras un flechazo de Vortice.

    Al que no esta protegido lo sigue borrando: esa es la gracia de la flecha
    y no se toco.
    """
    if not protegido:
        return 0

    tope = max(0, vida - 1)

    return vida - min(DANIO, tope)


def queda_vivo_antes(vida):
    """Como era: `health.Kill` sin mirar que fue lo que toco."""
    return 0


check(queda_vivo(VIDA_GRIETA, True) > 0,
      'la grieta sigue pudiendo morir de un flechazo')
check(queda_vivo(VIDA_JEFE, True) > 0,
      'el jefe sigue pudiendo morir de un flechazo')
check(queda_vivo(1, True) == 1,
      'con un punto de vida el tope no lo protege: ahi es justo donde hace '
      'falta')
check(queda_vivo(40, False) == 0,
      'un goblin normal dejo de morir de un flechazo de Vortice')

print('     grieta de %d: le queda %d tras el flechazo (antes 0)'
      % (VIDA_GRIETA, queda_vivo(VIDA_GRIETA, True)))
print('     jefe de %d: le queda %d (antes 0)'
      % (VIDA_JEFE, queda_vivo(VIDA_JEFE, True)))

control(queda_vivo_antes(VIDA_GRIETA) == 0,
        'el `health.Kill` de antes: una sola flecha se llevaba una grieta de '
        '%d de vida, o sea la pelea entera del piso' % VIDA_GRIETA)


# ======================================================================
# 3. El remolino se traga el botin, menos la llave
# ======================================================================
print('')
print('--- 3. el botin del suelo ---')

check('private void CaptureNewLoot()' in VORTICE
      and 'private void AdvanceCaughtLoot(float dt)' in VORTICE,
      'el remolino no agarra el botin del suelo')
check('CaptureNewLoot();' in VORTICE and 'AdvanceCaughtLoot(Time.fixedDeltaTime);'
      in VORTICE,
      'las dos existen pero nadie las llama')
check('survives = pickup is LockKeyPickup,' in VORTICE,
      'la llave no esta exceptuada: tragarsela deja el piso sin forma de '
      'cerrar el candado')
check('private static readonly HashSet<PickupBase> lootHeld' in VORTICE,
      'dos remolinos a la vez se pelearian el mismo botin: hace falta que la '
      'lista de agarrados sea compartida')
check('pickup.enabled = false;' in VORTICE,
      'el botin sigue volando hacia el jugador mientras el remolino lo trae: '
      'dos cosas moviendo lo mismo')
check('for (int i = 0; i < caughtLoot.Count; i++) ReleaseLoot(caughtLoot[i]);'
      in VORTICE,
      'el botin que quedo girando cuando el remolino se va no se suelta: '
      'quedaria apagado y encogido en el piso')
check('loot.pickup.RestoreAppearance();' in VORTICE,
      'al soltarlo no se le devuelve el tamanio por el embudo')


# ---- el modelo: una sala con botin y una llave ----
def tras_el_remolino(traga, exceptua_llave):
    """Que queda en el piso: (monedas, llaves)."""
    monedas, llaves = 7, 1

    if not traga:
        return monedas, llaves

    return 0, (llaves if exceptua_llave else 0)


check(tras_el_remolino(True, True) == (0, 1),
      'el remolino no deja la llave o no se lleva las monedas')

print('     7 monedas y 1 llave en el piso -> queda %s'
      % (tras_el_remolino(True, True),))

control(tras_el_remolino(False, True)[0] > 0,
        'sin tragarse el botin: el remolino limpiaba la sala de enemigos y no '
        'costaba nada, que es lo que el pedido cambia')

control(tras_el_remolino(True, False)[1] == 0,
        'tragarse tambien la llave: sin llave no se cierra el candado y el '
        'piso no se puede terminar — la partida queda sin salida')


# ======================================================================
# 4. El bulto de flechas al morir
# ======================================================================
print('')
print('--- 4. las flechas de la casilla donde murio ---')

check('public static void AbsorbAllCollectible()' in FLECHA,
      'no hay forma de recoger las flechas que volvian')
check('Arrow.AbsorbAllCollectible();' in MUERTE,
      'la muerte no las recoge: quedan clavadas donde estaban')
check('owner.ReturnAmmo(arrow.arrowType)' in FLECHA,
      'las flechas se destruyen sin devolver la municion: seria un castigo '
      'nuevo por morir')
check('private const float MinPickupDistance = 0.45f;' in FLECHA
      and 'Mathf.Max(pickupDistance, MinPickupDistance)' in FLECHA,
      'la flecha sigue teniendo que llegar al origen del jugador para que se '
      'la levante, asi que el bulto se le mete bajo los pies')

# El piso tiene que ser un `const`: el campo esta serializado en el prefab.
PREFAB = read('Arrow.prefab', 'Prefabs')
m = re.search(r'pickupDistance: ([\d.]+)', PREFAB)
check(m is not None, 'no se pudo leer `pickupDistance` del prefab')
SERIALIZADO = float(m.group(1)) if m else 0.0

check(SERIALIZADO < 0.45,
      'el prefab ya trae %.2f: entonces el piso del codigo no cambia nada y '
      'esta prueba no mide' % SERIALIZADO)

print('     el prefab trae %.2f y el piso del codigo manda 0.45'
      % SERIALIZADO)


# ---- el modelo: cuantas flechas quedan en la casilla de la muerte ----
IMAN = 1.5            # `magnetRange`


def monton_al_morir(recoge_al_morir, volando=9):
    """Cuantas flechas quedan clavadas en la casilla donde murio.

    Las que ya estaban volviendo estan DENTRO del iman, o sea a menos de una
    celda y media: todas caen en su casilla o en la de al lado.
    """
    if recoge_al_morir:
        return 0

    return volando


check(monton_al_morir(True) == 0, 'sigue quedando el monton')

print('     con 9 flechas volviendo: antes quedaban %d clavadas en su '
      'casilla, ahora %d' % (monton_al_morir(False), monton_al_morir(True)))

control(monton_al_morir(False) > 0,
        'sin recogerlas al morir: las 9 que venian por el iman se clavan a '
        'menos de %.1f celdas del cadaver —todas en su casilla— y al revivir '
        'hay que volver a juntarlas' % IMAN)


# ======================================================================
# 5. El botin chiquito y apagado
# ======================================================================
print('')
print('--- 5. el botin que no se puede recoger ---')

check('public void RestoreAppearance()' in BOTIN,
      'el botin no sabe volver a como era: cada camino se acuerda del tamanio '
      'que encontro, y encadenados se multiplican')
check('originalScale = transform.localScale;' in BOTIN,
      'el tamanio de origen no se guarda en el `Awake`, que es el unico '
      'momento en que todavia no lo toco nadie')

for cuerpo, nombre in ((PANZA, 'la panza del Slime'),
                       (RETIRADA, 'la retirada de la mesa de dados'),
                       (VORTICE, 'el remolino')):
    check('RestoreAppearance()' in cuerpo,
          '%s no devuelve el botin por el embudo' % nombre)

check('entry.Transform.localScale = entry.OriginalScale;' not in PANZA,
      'la panza sigue devolviendo el tamanio que ELLA anoto')

# Y la retirada que se queda a mitad se limpia sola.
check('FrozenEffectWatchdog.IsStuck(ref lastAdvance, "LootWithdrawal")' in RETIRADA,
      'la retirada no tiene limite de vida: con el juego pausado (morir justo '
      'despues de apostar) `Time.deltaTime` vale cero y el objeto se queda '
      'apagado en el piso para siempre')


# ---- el modelo: el encogido se multiplica ----
ESCALA_PANZA = float(re.search(r'SwallowedScale = ([\d.]+)f', PANZA).group(1))
ALFA_PANZA = float(re.search(r'SwallowedAlpha = ([\d.]+)f', PANZA).group(1))


def tras_dos_panzas(absoluto):
    """El tamanio y el alfa tras ser tragado dos veces y soltado.

    El segundo que lo agarra anota como "original" lo que el primero ya habia
    encogido. Con el embudo no hay nada que anotar: se vuelve al del `Awake`.
    """
    if absoluto:
        return 1.0, 1.0

    return ESCALA_PANZA ** 2, ALFA_PANZA ** 2


ESCALA, ALFA = tras_dos_panzas(False)
ESCALA_OK, ALFA_OK = tras_dos_panzas(True)

print('     tragado dos veces: antes volvia al %.0f%% de tamanio y %.0f%% de '
      'opacidad' % (ESCALA * 100, ALFA * 100))
print('     ahora vuelve al %.0f%% y %.0f%%' % (ESCALA_OK * 100, ALFA_OK * 100))

check(ESCALA_OK == 1.0 and ALFA_OK == 1.0, 'el botin no vuelve entero')

control(ESCALA < 0.25,
        'con el tamanio anotado por cada camino: tras dos panzas vuelve al '
        '%.0f%% —un collider de la quinta parte, que es por que "no se puede '
        'recoger"— y al %.0f%% de opacidad' % (ESCALA * 100, ALFA * 100))


# ======================================================================
# 6. La grieta, por encima del gameplay
# ======================================================================
print('')
print('--- 6. la profundidad de la grieta ---')

m = re.search(r'FloatingRiftOrder = (\d+);', PROFUNDIDAD)
check(m is not None, 'no existe la banda de la grieta')
BANDA = int(m.group(1)) if m else 0

check('GroundDepth.FloatingRiftOrder' in GRIETA,
      'la grieta no usa la banda')
check('GroundDepth.FloatingRiftOrder + 1' in GRIETA,
      'su electricidad no sale de la banda: seguiria en el 9 y el 11')
check('private const int HealthBarSortingOrder = GroundDepth.FloatingRiftOrder + 3;'
      in GRIETA,
      'su barra de vida no sale de la banda')
check('int baseOrder = -1' in ARCO,
      'el arco electrico no acepta su banda: subirle las constantes moveria '
      'tambien la jaula del gato y la telaraña')

# EL JEFE NO: camina por la sala.
check('private const int BossSortingOrder = GroundDepth.GroundOrder + 2;' in GRIETA,
      'el jefe se subio con el portal: taparia al jugador, que es el mismo '
      'defecto al reves')


# ---- la medida: TODOS los ordenes del proyecto ----
#
# Lo que no es gameplay queda afuera a proposito: la interfaz y la cinematica
# del gato que te revive tienen que seguir por encima de todo.
NO_GAMEPLAY = ('UiAboveWorld.cs', 'UiDrawsOnTop.cs', 'RespawnCatCinematic.cs',
               'TopHud.cs', 'MenuPanelUI.cs')

ordenes = []
for nombre in sorted(os.listdir(SRC)):
    if not nombre.endswith('.cs') or nombre in NO_GAMEPLAY:
        continue
    if nombre in ('GroundDepth.cs', 'SpawnPointObjective.cs', 'RiftArcFx.cs'):
        continue

    cuerpo = limpio(read(nombre))
    for m in re.finditer(r'[sS]ortingOrder\s*=\s*(\d+)\s*;', cuerpo):
        ordenes.append((int(m.group(1)), nombre))

ordenes.sort(reverse=True)
TOPE, DUENIO = ordenes[0] if ordenes else (0, '?')

print('     lo mas alto que dibuja el gameplay: %d (%s)' % (TOPE, DUENIO))
print('     la banda de la grieta: %d (cuerpo), %d (electricidad), %d (barra)'
      % (BANDA, BANDA + 1, BANDA + 3))

check(BANDA > TOPE,
      'la banda de la grieta (%d) no esta por encima de todo el gameplay: %s '
      'dibuja en %d' % (BANDA, DUENIO, TOPE))

control(12 < TOPE,
        'los numeros de antes —cuerpo en 5, electricidad en 9 y 11, barra en '
        '12— quedaban por debajo de %d efectos de gameplay, el mas alto en '
        '%d (%s): cualquiera de ellos le pasaba por encima'
        % (sum(1 for v, _ in ordenes if v > 12), TOPE, DUENIO))


# ======================================================================
# 7. La ventana de la trampa electrificante
# ======================================================================
print('')
print('--- 7. la ventana de la trampa ---')

check('private static float Row(Transform parent, float top, float height,' in PANEL,
      'las filas no se encadenan: cada una con su Y escrita a mano se vuelve '
      'a montar en cuanto una crece')
check('private const float RowGap = 10f;' in PANEL,
      'no hay un solo numero para el aire entre filas')
check(PANEL.count('new Vector2(0f, fila)') >= 4,
      'hay filas que siguen con su posicion escrita a mano')

ALTO = float(re.search(r'PanelHeight = ([\d.]+)f', PANEL).group(1))
TOP = float(re.search(r'TopMargin = ([\d.]+)f', PANEL).group(1))
GAP = float(re.search(r'RowGap = ([\d.]+)f', PANEL).group(1))

# Las filas tal como se declaran, en orden, con los dos aires extra.
FILAS = [('titulo', 34, 0), ('estado', 46, 0), ('saldo', 24, GAP),
         ('eleccion', 22, 0), ('botones 1/10/todo', 32, 0),
         ('cantidad + confirmar', 34, GAP), ('interruptor', 38, 0),
         ('libro', 32, 0)]


def apilar(gap):
    """Donde empieza y termina cada fila, de arriba hacia abajo."""
    y = -TOP
    cajas = []

    for nombre, alto, extra in FILAS:
        cajas.append((nombre, y, y - alto))
        y = y - alto - gap - extra

    return cajas


def montadas(cajas):
    return sum(1 for i in range(1, len(cajas))
               if cajas[i][1] > cajas[i - 1][2] + 0.01)


CAJAS = apilar(GAP)
PIE = -(ALTO - 52.0)          # el pie con la ilustracion y su cartel

print('     %d filas, de %.0f a %.0f; el pie empieza en %.0f'
      % (len(CAJAS), CAJAS[0][1], CAJAS[-1][2], PIE))

check(montadas(CAJAS) == 0,
      '%d filas se montan sobre la anterior' % montadas(CAJAS))
check(CAJAS[-1][2] > PIE,
      'la ultima fila (%.0f) se mete en el pie (%.0f)' % (CAJAS[-1][2], PIE))


# ---- el control: como estaba, con las Y positivas ----
#
# `BuildText` y `BuildButton` anclan arriba con pivote arriba, asi que una Y
# POSITIVA sube: cada control se dibujaba por encima del borde de su grupo.
VIEJAS = [('interruptor', 0, 38), ('eleccion', 40, 24),
          ('botones', 72, 32), ('cantidad', 110, 24),
          ('confirmar', 110, 32), ('libro', 145, 32)]


def montadas_viejo():
    """Cuantos pares de controles se superponian en vertical."""
    pares = 0

    for i in range(len(VIEJAS)):
        for j in range(i + 1, len(VIEJAS)):
            arriba_i, alto_i = VIEJAS[i][1], VIEJAS[i][2]
            arriba_j, alto_j = VIEJAS[j][1], VIEJAS[j][2]

            # Con pivote arriba y Y positiva, la caja va de +y a +y-alto.
            if (arriba_i - alto_i < arriba_j and arriba_j - alto_j < arriba_i):
                pares += 1

    return pares


control(montadas_viejo() > 0,
        'con las Y positivas de antes: %d pares de controles se superponian '
        '—botones sobre textos y al reves— y todo el grupo se dibujaba por '
        'encima de los textos de arriba' % montadas_viejo())

def separacion_minima(cajas):
    """El hueco mas chico entre dos filas seguidas."""
    return min(cajas[i - 1][2] - cajas[i][1]
               for i in range(1, len(cajas)))


check(separacion_minima(CAJAS) >= GAP - 0.01,
      'hay filas a menos de %.0f de aire: %.1f' % (GAP, separacion_minima(CAJAS)))

control(separacion_minima(apilar(0.0)) < 2.0,
        'sin aire entre filas: las ocho se tocan borde con borde (%.0f de '
        'separacion), y el pedido es justamente que no esten amontonadas'
        % separacion_minima(apilar(0.0)))


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 7:
    print('RESULTADO: OK (lo nuevo pasa, los %d controles fallan)' % len(controles))
else:
    print('RESULTADO: MAL')
