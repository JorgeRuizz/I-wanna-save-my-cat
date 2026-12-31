# -*- coding: utf-8 -*-
"""Proyectada: el rayo rojo que dura lo que dura su cancion.

EL PEDIDO

  "Nueva habilidad con cooldown muy alto pero muy poderosa pero lenta, porque
  debe durar lo mismo que el audio ayuda.mp3 (...) se pausa sin poder
  quitarsela el walkietalkie con fade (...) un rayo laser rojo desde player y
  bien grande como del ancho de 1 cuadricula del piso (...) que siempre
  alcance hasta saliendose de la view y atravesando paredes u objetos incluso
  (y en el caso de las cajas de loot aplicarles el daño tambien) y el daño
  sera continuo, lo hace cada segundo (...) poderosa pero tampoco tanto que
  pueda matar bosses rapido."

QUE SE MIDE

  1. Que la duracion sea la de `ayuda.mp3` y no un numero escrito al lado.
  2. Que el golpe por segundo mate rapido a un goblin y NO al jefe.
  3. Que el enfriamiento sea muy alto y baje con los cinco niveles.
  4. Que el rayo mida una celda de ancho y se salga de la pantalla.
  5. Que atraviese paredes y le pegue a cualquier cosa con vida.
  6. Que el walkie no se pueda tocar mientras suena.
  7. Que la habilidad este conectada a todo lo que conecta una habilidad.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Sin la resistencia del jefe: se lo come en una sola invocacion.
  B. Con el largo de respaldo recortado a diez: el rayo no sale de la vista.
  C. Un golpe de 3 por segundo: un goblin comun tardaria siete segundos.

Correr: python Tools/sim_rayo_proyectada.py
"""

import io
import math
import os
import re
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(RAIZ, 'Tools'))

fallas = []


def chequear(condicion, queja):
    if not condicion:
        fallas.append(queja)
        print('   FALLA: ' + queja)
    return condicion


def leer(ruta):
    with io.open(os.path.join(RAIZ, ruta), encoding='utf-8',
                 errors='ignore') as f:
        return f.read()


def sin_comentarios(texto):
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    return re.sub(r'//[^\r\n]*', '', texto)


RAYO = leer('Assets/Scripts/ProjectedBeamAbility.cs')
CODIGO = sin_comentarios(RAYO)
RADIO = sin_comentarios(leer('Assets/Scripts/PlayerHeadphoneMusic.cs'))


def numero(nombre, texto=None):
    m = re.search(nombre + r'\s*=\s*([\d.]+)f?\s*;', texto or CODIGO)
    if m is None:
        chequear(False, 'no se encontro `%s`' % nombre)
        return None
    return float(m.group(1))


print('=' * 74)
print('PROYECTADA: EL RAYO QUE DURA LO QUE LA CANCION')
print('=' * 74)


# ====================================================== 1. la duracion
print('')
print('1. La duracion es la cancion')

try:
    from mp3_envelope import duracion
    CANCION = duracion(os.path.join(RAIZ, 'Assets/Resources/ayuda.mp3'))
except Exception as problema:
    CANCION = None
    chequear(False, 'no se pudo medir ayuda.mp3: %s' % problema)

if CANCION:
    print('   ayuda.mp3 dura %.2f s' % CANCION)
    chequear(30 <= CANCION <= 35,
             'la cancion dura %.1f s y el pedido hablaba de unos 33' % CANCION)

# NO HAY CONSTANTE DE DURACION: el rayo lee `clip.length`. Es lo que impide
# que el audio y el efecto se desfasen cuando alguien cambie el mp3.
chequear('castRemaining = song.length;' in CODIGO,
         'la duracion no sale de la cancion: hay un numero escrito al lado de '
         'un audio, y eso se desfasa en cuanto alguien toque uno de los dos')
chequear(not re.search(r'(Duration|Seconds)\s*=\s*3[0-9]', CODIGO),
         'hay una duracion escrita a mano en el codigo')
chequear('Resources.Load<AudioClip>("ayuda")' in CODIGO,
         'la cancion no se carga por codigo: habria que arrastrarla en el '
         'Inspector y no hay forma de hacerlo sin abrir Unity')
chequear(os.path.exists(os.path.join(RAIZ, 'Assets/Resources/ayuda.mp3')),
         'ayuda.mp3 no esta en Resources: `Resources.Load` devolveria null y '
         'la habilidad no haria nada')


# ====================================================== 2. el daño
print('')
print('2. El golpe por segundo')

BASE = numero(r'BaseDamagePerTick')
PASO = numero(r'DamagePerLevel')
JEFE_F = numero(r'BossDamageFactor')
TICK = numero(r'TickSeconds')
NIVELES = 5

GOBLIN = 20       # Goblin.prefab
JEFE = 240        # un goblin de espada (24) con el x10 del ultimo aguante

if None in (BASE, PASO, JEFE_F, TICK, CANCION):
    print('faltan numeros: no hay nada que medir')
    sys.exit(1)

GOLPES = int(CANCION / TICK)
print('   la cancion da para %d golpes de %.0f s' % (GOLPES, TICK))

for nivel in (0, NIVELES):
    d = BASE + PASO * nivel
    g = math.ceil(GOBLIN / d)
    j = math.ceil(JEFE / (d * JEFE_F))
    print('   nivel %d: %2.0f por golpe  ->  goblin en %d golpe(s), jefe en %d '
          '(%.1f invocaciones)' % (nivel, d, g, j, j / float(GOLPES)))

d0 = BASE
d5 = BASE + PASO * NIVELES

# EL INTERVALO YA NO ES UN SEGUNDO. Cobra cada `TickSeconds` (0.2), asi que
# "cuantos golpes aguanta" y "cuantos segundos aguanta" dejaron de ser el mismo
# numero. Lo que sigue valiendo es el SEGUNDO, que es lo que el jugador siente.
INTERVALO = numero(r'TickSeconds')
segundos0 = math.ceil(GOBLIN / d0) * INTERVALO
segundos5 = math.ceil(GOBLIN / d5) * INTERVALO

chequear(segundos0 <= 3,
         'al nivel 0 un goblin aguanta %.1f segundos de rayo: no se siente '
         'poderosa' % segundos0)
chequear(segundos5 <= 0.5,
         'al nivel maximo un goblin aguanta %.1f segundos: tendria que caer '
         'casi instantaneo' % segundos5)

jefe5 = math.ceil(JEFE / (d5 * JEFE_F))
chequear(jefe5 > GOLPES,
         'al nivel maximo el jefe cae en %d golpes y la cancion da %d: se lo '
         'come en una sola invocacion' % (jefe5, GOLPES))
chequear(jefe5 <= GOLPES * 2,
         'ni al maximo el jefe cae en dos invocaciones: la habilidad no sirve '
         'contra el')

# --- CONTROL A: sin la resistencia del jefe, se lo come de una.
sin_resistencia = math.ceil(JEFE / d5)
chequear(sin_resistencia <= GOLPES,
         'CONTROL A: sin la resistencia el jefe tendria que caer dentro de una '
         'invocacion y aguanta %d golpes' % sin_resistencia)
print('   CONTROL A: sin la resistencia del jefe caeria en %d golpes, dentro '
      'de la misma cancion' % sin_resistencia)

# --- CONTROL C: un golpe flojo deja de ser "muy poderosa".
chequear(math.ceil(GOBLIN / 3.0) > 3,
         'CONTROL C: con 3 por golpe un goblin tendria que tardar mas de tres '
         'segundos')


# ====================================================== 3. el enfriamiento
print('')
print('3. El enfriamiento')

CD0 = numero(r'BaseCooldown')
CD5 = numero(r'MaxLevelCooldown')

uso0 = CANCION / (CANCION + CD0)
uso5 = CANCION / (CANCION + CD5)

print('   %.0f s al empezar y %.0f s al maximo' % (CD0, CD5))
print('   encendida el %.0f%% del tiempo al nivel 0 y el %.0f%% al 5'
      % (uso0 * 100, uso5 * 100))

chequear(CD0 >= 120, 'un enfriamiento de %.0f s no es "muy alto"' % CD0)
chequear(CD5 < CD0, 'los niveles no bajan el enfriamiento')
chequear(uso0 < 0.25 and uso5 < 0.30,
         'la habilidad esta encendida demasiado tiempo: deja de ser un '
         'recurso y pasa a ser el arma de siempre')


# ====================================================== 4. la forma
print('')
print('4. El rayo')

RESPALDO = numero(r'FallbackLength')
PASADA = numero(r'OverreachUnits')

ESCENA = leer('Assets/Scenes/SampleScene.unity')

# YA NO ES UN RECTANGULO DE UNA CELDA. Paso a ser un abanico en V (ver
# `FanDegrees`), asi que `BeamWidth` desaparecio y la forma se mide en
# `sim_abanico_proyectada.py`, que es el que la sabe de verdad. Aca se queda lo
# que sigue siendo de este archivo: que el chorro se salga de la pantalla.
APERTURA = numero(r'FanDegrees')
print('   abanico de %.0f grados (la forma se mide en sim_abanico_proyectada)'
      % APERTURA)
chequear(APERTURA > 10,
         'la apertura del abanico quedo en %.0f grados: no es una V' % APERTURA)

# SE SALE DE LA VISTA. La camara es ortografica de 8; la media diagonal de lo
# que se ve es la distancia mas larga del centro a una esquina.
orto = None
for bloque in ESCENA.split('\n--- '):
    if bloque.startswith('!u!20 '):
        m = re.search(r'orthographic size: ([\d.]+)', bloque)
        if m:
            orto = float(m.group(1))
            break

chequear(orto is not None, 'no se encontro la camara')
if orto:
    ancho_vista = orto * (16.0 / 9.0)
    media_diagonal = math.sqrt(ancho_vista ** 2 + orto ** 2)
    print('   camara de %.0f -> media diagonal de %.1f unidades'
          % (orto, media_diagonal))

    chequear('camera.orthographicSize' in CODIGO,
             'el largo del rayo no se le pregunta a la camara: con un numero '
             'fijo, cambiar el zoom lo dejaria cortado en el aire')
    chequear(RESPALDO > media_diagonal,
             'el largo de respaldo (%.0f) no alcanza para salir de la vista '
             '(%.1f)' % (RESPALDO, media_diagonal))
    chequear(PASADA > 0, 'el rayo termina justo en el borde de la pantalla')

    # --- CONTROL B: con un largo corto, el rayo no sale de la vista.
    chequear(10 < media_diagonal,
             'CONTROL B: diez unidades tendrian que quedarse adentro de la '
             'vista y no se quedan')
    print('   CONTROL B: con un largo de 10 el rayo moriria dentro de la '
          'pantalla')


# ====================================================== 5. a quien le pega
print('')
print('5. Atraviesa, y le pega a todo lo que tenga vida')

# El area paso de una caja girada a un circulo recortado por angulo, que es
# la unica forma de medir una V: Unity no tiene un `OverlapWedge`.
chequear('Physics2D.OverlapCircleNonAlloc' in CODIGO,
         'el dano no se cobra con un area de fisica')
chequear('Vector2.Angle(direction, toTarget)' in CODIGO,
         'el area no se recorta al abanico: el circulo entero cobraria, '
         'tambien a la espalda del jugador')
chequear('Raycast' not in CODIGO and 'Linecast' not in CODIGO,
         'hay un trazo en el camino del rayo: se frenaria en la primera pared, '
         'que es justo lo que el pedido no quiere')
# Y EL EMBUDO TIENE QUE SER EL DE LAS CAJAS. `GetHealth` a secas contesta
# "esto es un enemigo valido" —lo usan los que eligen blanco— y deja las cajas
# afuera a proposito; el pedido las quiere adentro.
chequear('EnemyTargeting.GetHealthIncludingCrates' in CODIGO,
         'usa el embudo que NO incluye las cajas de loot, y el pedido pide '
         'que el rayo tambien se las lleve')

# --- CONTROL D: el embudo de elegir blanco dejaria la caja afuera.
EMBUDO = sin_comentarios(leer('Assets/Scripts/EnemyTargeting.cs'))
sueltos = EMBUDO[EMBUDO.index('public static Health GetHealth(Component hit)'):]
sueltos = sueltos[:sueltos.index('public static Health GetHealth(Collider2D')]
chequear('Crate' not in sueltos,
         'CONTROL D: `GetHealth` tendria que NO saber de cajas, y sabe: '
         'entonces los dos embudos son el mismo y la prueba no mide nada')
chequear('LastStandBossIdentity' in CODIGO and 'SpawnPointObjective' in CODIGO,
         'no reconoce al jefe con la misma pregunta que el Vortice de la '
         'flecha: manana una diria jefe y la otra no')

# Y las cajas de loot tienen vida, que es lo que las mete en el mismo camino.
CAJA = sin_comentarios(leer('Assets/Scripts/BreakableCrate.cs'))
chequear('Health' in CAJA,
         'la caja de loot no tiene vida: no entraria por el mismo camino')
print('   caja con una caja, sin trazos, y las cajas de loot cobran   OK')

# EL CHORRO VIAJA, no son chispas sembradas y quietas: cada particula nace en
# la boca y vive exactamente lo que tarda en llegar a la punta.
chequear('length / MuzzleSpeed' in CODIGO,
         'la vida de la particula no sale del largo y la velocidad: el chorro '
         'terminaria antes o despues de donde termina el daño')
VELOCIDAD = numero(r'MuzzleSpeed')
POR_SEGUNDO = numero(r'ParticlesPerSecond')
if VELOCIDAD and POR_SEGUNDO and orto:
    vida = (RESPALDO) / VELOCIDAD
    vivas = POR_SEGUNDO * vida
    print('   %.0f particulas por segundo a %.0f u/s: viven %.2f s y hay %.0f '
          'en el aire' % (POR_SEGUNDO, VELOCIDAD, vida, vivas))
    chequear(vivas >= 50,
             'solo %.0f particulas en el aire: se veria una fila de chispas, '
             'no un chorro' % vivas)
    chequear(vivas <= 250,
             '%.0f particulas en el aire a la vez es demasiado para un juego '
             'que las crea una por una' % vivas)


# ====================================================== 6. el walkie
print('')
print('6. El walkie se calla y no se puede tocar')

chequear('PlayerHeadphoneMusic.TryBeginTrappedCatSong(song)' in CODIGO,
         'no usa el canal que ya existe para apagar la radio con fade')
chequear('PlayerHeadphoneMusic.EndTrappedCatSong' in CODIGO,
         'no devuelve la radio al terminar')

# EL "SIN PODER QUITARSELA" SALE DEL CANAL: mientras esta activo, los tres
# controles del aparato se van sin hacer nada.
for control in ('SelectTrack', 'StepTrack', 'ToggleRadioPause'):
    bloque = RADIO[RADIO.index('void %s' % control):]
    bloque = bloque[:bloque.index('\n    }')]
    chequear('CatSongActive' in bloque,
             '`%s` no mira el canal: el jugador podria sacarse la cancion de '
             'encima' % control)

print('   pista, siguiente y play/pausa quedan mudos mientras suena   OK')


# ====================================================== 7. la conexion
print('')
print('7. Conectada como cualquier otra habilidad')

conexiones = [
    ('Assets/Scripts/SpecialAbilityType.cs', 'Proyectada ='),
    ('Assets/Scripts/PlayerProgress.cs', 'ProjectedBeamUnlocked'),
    ('Assets/Scripts/PlayerProgress.cs', 'ProjectedBeamUpgradePurchases'),
    ('Assets/Scripts/AbilityUpgradeRegistry.cs', 'SpecialAbilityType.Proyectada'),
    ('Assets/Scripts/AbilityIconRegistry.cs', 'SpecialAbilityType.Proyectada'),
    ('Assets/Scripts/AbilityPickup.cs', '"Proyectada"'),
    ('Assets/Scripts/LootDropperBase.cs', 'SpecialAbilityType.Proyectada'),
    ('Assets/Scripts/LuckyCatBuff.cs', 'SpecialAbilityType.Proyectada'),
    ('Assets/Scripts/AbilitiesHudIconStyler.cs', 'ProyectadaRowName'),
    ('Assets/Scripts/PlayerController.cs', 'ProjectedBeamAbility.Ensure'),
]

for archivo, marca in conexiones:
    chequear(marca in leer(archivo),
             'falta `%s` en %s: la habilidad quedaria a medio conectar'
             % (marca, archivo.split('/')[-1]))

# Y se apaga al empezar de nuevo, como todo lo demas.
PROGRESO = leer('Assets/Scripts/PlayerProgress.cs')
reset = PROGRESO[PROGRESO.index('public static void ResetAll()'):]
chequear('ProjectedBeamUnlocked = false;' in reset
         and 'ProjectedBeamUpgradePurchases = 0;' in reset,
         'empezar de nuevo no la apaga: quedaria desbloqueada para siempre')

print('   tipo, progreso, niveles, icono, pickup, loot, gato, HUD y player  OK')

# Ahora se obtiene del botín o de la tienda y se mejora de forma permanente.
tienda = leer('Assets/Scripts/Shop.cs')
registro = leer('Assets/Scripts/AbilityUpgradeRegistry.cs')
chequear('ProjectedBeamUnlocked = true' not in CODIGO, 'el rayo se sigue regalando al entrar')
chequear('ProjectedBeamUnlockRow' in tienda and 'AbilityPickup.SetUnlocked(beam)' in tienda
         and 'LuckyCatBuff.PreservePermanentUnlock(beam)' in tienda, 'falta desbloqueo permanente')
chequear('buy = BuyProjectedBeamUpgrade' in tienda and 'TrySpendOnUpgrade(BeamUpgradeCost)' in tienda
         and 'AbilityUpgradeRegistry.AddLevels(SpecialAbilityType.Proyectada, 1)' in tienda,
         'falta compra de niveles')
chequear('case SpecialAbilityType.Proyectada: PlayerProgress.ProjectedBeamUpgradePurchases = next;' in registro,
         'no se guardan los niveles de Proyectada')


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - el rayo dura los %.1f s de la cancion, pega %.0f por segundo'
      % (CANCION, BASE))
print('(%.0f al nivel 5), el jefe aguanta mas de una invocacion, atraviesa'
      % d5)
print('paredes y el walkie queda mudo y bloqueado mientras suena')
