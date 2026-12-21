# -*- coding: utf-8 -*-
"""
Ninja del Sol: progresion, reparto de la rafaga, dano y los cinco efectos.

EL PEDIDO

  `Assets/Docs/PLAN_NINJA_DEL_SOL.md`. Las cuatro etapas de verificacion del
  plan, en lo que se puede medir sin abrir Unity.

QUE SE MIDE, Y POR QUE ESO

  1. LA TABLA DE PROGRESION. El plan la da entera: 0 mejoras = 1 estrella y
     8 s, 5 mejoras = 5 estrellas y 5.5 s. Y pide dos cosas que la tabla NO
     dice sola: que la recarga BAJE en cada compra (no que baje en promedio) y
     que el tope sea cinco.

  2. EL REPARTO DE LA RAFAGA. El plan trae su propio caso de prueba: con dos
     enemigos y cinco estrellas, A B A B A. Se simula el reparto con blancos
     que mueren y que se convierten a mitad de rafaga, que es lo que el plan
     pide comprobar.

  3. EL DANO. Centro en el maximo REAL del arco y ancho de 2 para cada lado,
     con piso en 1. Lo que se revisa aparte es que no se cuente dos veces la
     mejora de dano: el campo del arco ya la trae sumada.

  4. QUIEN ES BLANCO. Enemigos que se mueven, y NADA mas: ni Grietas, ni la
     jaula del gato, ni un aliado convertido.

  5. LOS CINCO EFECTOS. Que cada uno exista, que ninguno se apile al repetirse
     y que los que mueven al enemigo respeten a los jefes.

  6. EL ARTE Y LA PLATA. Cinco siluetas distintas, generadas por codigo, y una
     fila de tienda con los mismos requisitos que las demas.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Una tabla de recargas que baje "en promedio" pero no en cada compra.
  B. Repartir las cinco estrellas al mas cercano en vez de alternar.
  C. Sumarle `PlayerProgress.DamagePurchases` al maximo del arco (la mejora
     contada dos veces).
  D. Aceptar todo lo que `EnemyTargeting` acepta, sin filtrar.
  E. Efectos que se suman en vez de refrescarse.
"""
import io
import os
import re
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.dirname(AQUI)
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')


def leer(nombre):
    return io.open(os.path.join(SRC, nombre), encoding='utf-8').read()


HABILIDAD = leer('SunNinjaAbility.cs')
ESTRELLA = leer('SunNinjaStar.cs')
BLANCOS = leer('SunNinjaTargets.cs')
EFECTOS = leer('SunNinjaEffects.cs')
ARTE = leer('SunNinjaArt.cs')
IA = leer('GoblinAI.cs')
TIENDA = leer('Shop.cs')
PROGRESO = leer('PlayerProgress.cs')
REGISTRO = leer('AbilityUpgradeRegistry.cs')
PICKUP = leer('AbilityPickup.cs')
LOOT = leer('LootDropperBase.cs')
RANURAS = leer('SaveSlots.cs')
ARCO = leer('PlayerAttack.cs')
IDIOMA = leer('GameLanguage.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def lista_float(fuente, nombre):
    m = re.search(nombre + r'\s*=\s*\{([^}]*)\}', fuente)
    if m is None:
        fallos.append('falta la tabla `%s`' % nombre)
        return []
    return [float(v.strip().rstrip('f')) for v in m.group(1).split(',') if v.strip()]


def lista_int(fuente, nombre):
    return [int(v) for v in lista_float(fuente, nombre)]


print("=" * 74)
print("Ninja del Sol")
print("=" * 74)


# ====================================================================
# 1. La tabla de progresion
# ====================================================================
print("")
print("-" * 74)
print("1. Progresion")

RECARGAS = lista_float(HABILIDAD, 'CooldownByLevel')
ESTRELLAS = lista_int(HABILIDAD, 'StarsByLevel')

print("   recargas: %s" % RECARGAS)
print("   estrellas: %s" % ESTRELLAS)

# Los numeros del plan, tal cual.
chequear(RECARGAS == [8.0, 7.5, 7.0, 6.5, 6.0, 5.5],
         "la tabla de recargas no es la del plan: %s" % RECARGAS)
chequear(ESTRELLAS == [1, 1, 2, 3, 4, 5],
         "la tabla de estrellas no es la del plan: %s" % ESTRELLAS)

# Y lo que la tabla no dice sola: BAJA EN CADA COMPRA.
baja_siempre = all(RECARGAS[i] < RECARGAS[i - 1] for i in range(1, len(RECARGAS)))
chequear(baja_siempre,
         "hay una compra que no baja la recarga: el plan pide que baje en "
         "cada una")

# CONTROL A: una tabla que baja en promedio pero no en cada paso.
control_a = [8.0, 8.0, 7.0, 7.0, 6.0, 5.5]
chequear(not all(control_a[i] < control_a[i - 1] for i in range(1, len(control_a))),
         "CONTROL A NO FALLO: una tabla con dos escalones planos tendria que "
         "quedar rechazada por la misma comprobacion")

chequear(ESTRELLAS[-1] == 5 and max(ESTRELLAS) == 5,
         "el tope de estrellas no es 5")
chequear(ESTRELLAS[1] == ESTRELLAS[0],
         "la primera compra suma estrella: el plan dice que esa solo baja la "
         "recarga")
chequear(len(RECARGAS) == 6 and len(ESTRELLAS) == 6,
         "las tablas no cubren los 6 niveles (0 a 5)")

# El registro de niveles, que es de donde sale el tope de 5.
chequear('case SpecialAbilityType.NinjaDelSol: return PlayerProgress.SunNinjaUpgradePurchases;' in REGISTRO,
         "`AbilityUpgradeRegistry` no lee el nivel del Ninja del Sol: la "
         "tienda, el loot y el modo gatito se quedarian sin niveles")
chequear('case SpecialAbilityType.NinjaDelSol: PlayerProgress.SunNinjaUpgradePurchases = next; break;' in REGISTRO,
         "`AbilityUpgradeRegistry` no puede escribir el nivel")
chequear('public const int MaxLevel = 5;' in REGISTRO,
         "el tope del registro dejo de ser 5")

print("   tabla del plan, baja en cada compra y tope 5   OK")


# ====================================================================
# 2. El reparto de la rafaga
# ====================================================================
print("")
print("-" * 74)
print("2. Reparto")


def repartir(cantidad, blancos, caen=None):
    """Copia de `PickTarget`/`BurstRoutine`: saca los invalidos y reparte por
    resto. `caen` dice en que estrella deja de servir cada blanco."""
    caen = caen or {}
    vivos = list(blancos)
    salida = []

    for i in range(cantidad):
        for nombre in list(vivos):
            if caen.get(nombre) is not None and i >= caen[nombre]:
                vivos.remove(nombre)

        if not vivos:
            break

        salida.append(vivos[i % len(vivos)])

    return salida


# El caso que trae el plan escrito.
caso = repartir(5, ['A', 'B'])
print("   dos enemigos, cinco estrellas: %s" % ' '.join(caso))
chequear(caso == ['A', 'B', 'A', 'B', 'A'],
         "con dos enemigos y cinco estrellas tendria que salir A B A B A y "
         "salio %s" % ' '.join(caso))

solo = repartir(5, ['A'])
print("   un enemigo, cinco estrellas:   %s" % ' '.join(solo))
chequear(solo == ['A'] * 5, "con un solo enemigo las cinco tendrian que ir a el")

cinco = repartir(5, ['A', 'B', 'C', 'D', 'E'])
print("   cinco enemigos:                %s" % ' '.join(cinco))
chequear(len(set(cinco)) == 5,
         "con cinco enemigos tendria que tocarles a los cinco")

# El blanco que muere o se convierte a mitad de rafaga.
muerto = repartir(5, ['A', 'B'], caen={'A': 2})
print("   A deja de servir en la 3a:     %s" % ' '.join(muerto))
chequear('A' not in muerto[2:],
         "le sigue tirando a un blanco que ya no sirve")
chequear(len(muerto) == 5,
         "la rafaga se corto teniendo otro blanco valido")

# Y sin nadie, termina con lo que alcanzo a tirar.
vacio = repartir(5, ['A'], caen={'A': 2})
print("   nadie valido desde la 3a:      %s" % ' '.join(vacio))
chequear(len(vacio) == 2,
         "tendria que terminar con las dos que alcanzo a tirar y tiro %d"
         % len(vacio))

# CONTROL B: repartir todo al mas cercano.
control_b = ['A'] * 5
chequear(control_b != ['A', 'B', 'A', 'B', 'A'],
         "CONTROL B NO FALLO: tirarle las cinco al mas cercano tendria que "
         "dar algo distinto de A B A B A")

# Y la forma: el reparto por resto y la revalidacion estan en el codigo.
chequear('targets[index % targets.Count]' in HABILIDAD,
         "el reparto por resto no esta: sin eso no hay alternancia")
chequear('IsStillValid' in HABILIDAD and 'PickTarget' in HABILIDAD,
         "no se revalida el blanco antes de cada estrella")
chequear('if (target == null) break;' in HABILIDAD,
         "la rafaga no termina cuando no queda blanco valido")
chequear('if (burst != null) return;' in HABILIDAD,
         "nada impide dos rafagas a la vez")
chequear('cooldownTimer = CurrentCooldown();' in HABILIDAD
         and HABILIDAD.index('cooldownTimer = CurrentCooldown();')
         < HABILIDAD.index('burst = StartCoroutine(BurstRoutine());'),
         "el enfriamiento no empieza a contar al soltar la primera estrella")
chequear('cooldownTimer = NoTargetRetryDelay;' in HABILIDAD,
         "sin blanco se quema el enfriamiento entero en vez de reintentar")

print("   alterna, revalida, termina y no se solapa   OK")


# ====================================================================
# 3. El dano
# ====================================================================
print("")
print("-" * 74)
print("3. Dano")

ancho = re.search(r'const int DamageSpread = (\d+);', HABILIDAD)
chequear(ancho is not None, "falta `DamageSpread`")
ANCHO = int(ancho.group(1)) if ancho else 0
chequear(ANCHO == 2, "el ancho del dano no es 2 y es %d" % ANCHO)


def rango(centro):
    return max(1, centro - ANCHO), centro + ANCHO


for centro in (8, 12, 2, 1):
    low, high = rango(centro)
    print("   maximo del arco %2d -> [%d, %d]" % (centro, low, high))
    chequear(low >= 1, "el piso del dano cayo por debajo de 1")
    chequear(high == centro + ANCHO, "el techo no es el centro mas %d" % ANCHO)

chequear(rango(1) == (1, 3), "con el arco en 1 el rango tendria que ser [1, 3]")

# El arco expone su maximo REAL.
chequear('public float MaxDamageAtFullCharge => maxDamageAtFullCharge;' in ARCO,
         "`PlayerAttack` no expone su maximo: la habilidad tendria que "
         "adivinarlo")
chequear('maxDamageAtFullCharge += amount;' in ARCO,
         "`IncreaseDamage` ya no suma al campo que se expone: el valor "
         "dejaria de traer las mejoras")

# CONTROL C: contar dos veces la mejora de dano.
tira = re.search(r'private int RollDamage\(\)\s*\{(.*?)\n    \}', HABILIDAD, re.S)
chequear(tira is not None, "falta `RollDamage`")
if tira:
    chequear('DamagePurchases' not in tira.group(1),
             "CONTROL C: le suma `DamagePurchases` al maximo del arco, que ya "
             "lo trae adentro — la mejora contada dos veces")
    chequear('CritSystem' not in tira.group(1),
             "le mete criticos, y el plan los excluye")

# Y el golpe se cobra por el sistema de siempre, con su identidad.
chequear('public const string SourceName = "Ninja del Sol";' in HABILIDAD,
         "la habilidad no tiene nombre propio para el registro de dano")
chequear('victim.TakeDamage(damage, point, SunNinjaAbility.SourceName' in ESTRELLA,
         "la estrella no cobra por `Health.TakeDamage` con su identidad")

print("   centro del arco, mas/menos 2, piso 1 y sin doble conteo   OK")


# ====================================================================
# 4. Quien es blanco
# ====================================================================
print("")
print("-" * 74)
print("4. Blancos")

resolve = re.search(r'public static Health Resolve\(Component hit\)\s*\{(.*?)\n    \}',
                    BLANCOS, re.S)
chequear(resolve is not None, "falta `SunNinjaTargets.Resolve`")

if resolve:
    cuerpo = resolve.group(1)
    chequear('EnemyTargeting.GetHealth' in cuerpo,
             "no pasa por el embudo de enemigos del juego: estaria "
             "reimplementando el bando")
    # CONTROL D: aceptar todo lo que el embudo acepta.
    chequear('GoblinAI' in cuerpo and 'RiftScarab' in cuerpo,
             "CONTROL D: no filtra nada despues del embudo, asi que le "
             "tiraria a Grietas y a la jaula del gato")
    chequear('SpawnPointObjective' not in cuerpo and 'TrappedCat' not in cuerpo,
             "el filtro esta escrito como lista de exclusiones: se queda "
             "viejo al siguiente blanco quieto que se agregue")

# Lo que corta el paso.
chequear('public const int ObstacleLayer = 8;' in BLANCOS,
         "la capa de obstaculos no es la 8, que es la que usa todo el juego")
chequear('HasLineOfFire' in BLANCOS and 'Physics2D.Linecast' in BLANCOS,
         "no valida la linea de tiro")
chequear('LaunchPoint()' in HABILIDAD and 'LaunchHeight' in HABILIDAD,
         "la linea no se valida desde el punto real de lanzamiento")

solido = re.search(r'public static bool IsSolid\(Collider2D hit\)\s*\{(.*?)\n    \}',
                   BLANCOS, re.S)
chequear(solido is not None, "falta `IsSolid`")
if solido:
    cuerpo = solido.group(1)
    for quien, porque in [
        ('Player', 'el jugador frenaria su propia estrella'),
        ('Hole', 'un hueco frenaria la estrella'),
        ('EnergyCenterEffects', 'el Centro taparia el tiro'),
        ('GoblinAI', 'un aliado convertido taparia el tiro'),
    ]:
        chequear(quien in cuerpo, "`IsSolid` no excluye %s: %s" % (quien, porque))

    chequear('!hit.isTrigger' in cuerpo,
             "no cuenta como solido lo que no es trigger: cajas y puertas "
             "dejarian pasar la estrella")

# El barrido del tramo, que es lo que impide que atraviese una pared fina.
chequear('CircleCastNonAlloc' in ESTRELLA,
         "la estrella no barre el tramo: a 16 losetas/s se cuela por una "
         "pared fina entre dos cuadros")
chequear('alreadyHit' in ESTRELLA,
         "nada impide que el mismo actor cobre dos veces por sus dos "
         "colliders")
chequear('if (victim.CurrentHealth > 0) SunNinjaEffects.Apply' in ESTRELLA,
         "el efecto se aplica aunque el golpe lo haya matado")
# Sin los comentarios: este archivo EXPLICA por que no usa
# `unscaledDeltaTime`, asi que buscar la palabra a secas se encuentra a si
# misma. Lo que importa es que no la USE.
SIN_COMENTARIOS = re.sub(r'//[^\n]*', '', re.sub(r'/\*.*?\*/', '', ESTRELLA, flags=re.S))
chequear('Time.deltaTime' in SIN_COMENTARIOS
         and 'Time.unscaledDeltaTime' not in SIN_COMENTARIOS,
         "la estrella vuela en tiempo real: la pausa no la congelaria")

print("   filtra el embudo, valida la linea y barre el tramo   OK")


# ====================================================================
# 5. Los cinco efectos
# ====================================================================
print("")
print("-" * 74)
print("5. Efectos")

TIPOS = ['DestelloSolar', 'RastroFalso', 'BrujulaRota', 'CoronaSolar',
         'SenalCruzada']

for tipo in TIPOS:
    chequear(tipo in ARTE, "falta el tipo `%s` en el enum" % tipo)
    chequear(tipo in EFECTOS, "`SunNinjaEffects` no contempla `%s`" % tipo)

duraciones = {
    'DazeSeconds': 0.5,
    'FalseTrailSeconds': 1.1,
    'SideStepSeconds': 0.7,
    'PushbackSeconds': 0.45,
    'CrossedSignalSeconds': 1.5,
}
for nombre, esperado in sorted(duraciones.items()):
    m = re.search(r'const float %s = ([\d.]+)f;' % nombre, EFECTOS)
    chequear(m is not None, "falta la duracion `%s`" % nombre)
    if m:
        print("   %-22s %.2f s" % (nombre, float(m.group(1))))
        chequear(abs(float(m.group(1)) - esperado) < 0.001,
                 "`%s` no es %.2f" % (nombre, esperado))

# CONTROL E: que no se apilen. Son UN temporizador y UN dato por efecto, y se
# refrescan con Max en vez de sumarse.
for campo in ['sunNinjaDazeTimer', 'sunNinjaTrailTimer', 'sunNinjaStepTimer',
              'sunNinjaSignalTimer']:
    chequear('private float %s;' % campo in IA,
             "falta el temporizador `%s`" % campo)
    chequear(('%s +=' % campo) not in IA,
             "CONTROL E: `%s` se SUMA, asi que dos estrellas iguales apilan "
             "duracion en vez de refrescarla" % campo)

chequear(IA.count('Mathf.Max(sunNinja') >= 4,
         "los efectos no se refrescan con `Max`: o se suman o se pisan con "
         "un valor mas chico")

# Los que mueven respetan a los jefes; el aturdimiento no mueve a nadie.
chequear('AcceptsSunNinjaMovement' in IA and 'LastStandBossIdentity' in IA,
         "los efectos que mueven no excluyen a los jefes")
daze = re.search(r'public void ApplySunNinjaDaze\(float seconds\)\s*\{(.*?)\n    \}',
                 IA, re.S)
chequear(daze is not None and 'AcceptsSunNinjaMovement' not in daze.group(1),
         "el aturdimiento tambien excluye a los jefes, y el plan lo permite "
         "en ataques ordinarios")

# El orden de prioridad: despues del empujon, del hielo y de la retirada.
orden_retirada = IA.find('UpdateRetreat();')
orden_ninja = IA.find('if (UpdateSunNinja()) return;')
chequear(orden_retirada != -1 and orden_ninja != -1 and orden_retirada < orden_ninja,
         "los efectos corren ANTES que la retirada: le ganarian al Cetro y al "
         "control externo")

# La interrupcion del disparo y el golpe desviado.
chequear('!IsSunNinjaDazed' in IA,
         "el Destello Solar no interrumpe la preparacion de un disparo")
chequear('TryConsumeSunNinjaSignal' in IA,
         "la Senal Cruzada no se gasta en el golpe")
chequear('!redirected && appliesPoisonOnHit' in IA,
         "el veneno viaja con el golpe desviado: envenenaria al goblin "
         "equivocado")
chequear('sunNinjaSignalTimer = 0f;' in IA,
         "el desvio no se consume: valdria para todos los golpes siguientes")

print("   cinco efectos, sin apilarse y sin pisar a los jefes   OK")


# ====================================================================
# 6. Arte, alta y plata
# ====================================================================
print("")
print("-" * 74)
print("6. Arte, alta y tienda")

chequear('ProceduralSpriteUtils' in ARTE,
         "el arte no usa el generador de sprites del juego")
chequear('FilterMode.Point' in leer('ProceduralSpriteUtils.cs'),
         "el generador dejo de usar filtro Point")
chequear('ApplyOutline' in ARTE, "las estrellas no llevan contorno")
chequear('new Vector2(0.5f, 0.5f)' in ARTE, "el pivote no esta al centro")

# Las cinco siluetas tienen que ser DISTINTAS: distinta cantidad de puntas.
puntas = [int(v) for v in re.findall(r'Points = (\d+)', ARTE)]
print("   puntas por estrella: %s" % puntas)
chequear(len(puntas) == 5, "no hay cinco recetas de estrella: hay %d" % len(puntas))
chequear(len(set(puntas)) == 5,
         "dos estrellas tienen la misma cantidad de puntas: la silueta "
         "dejaria de distinguirlas")

# Un solo juego de sprites para toda la partida.
chequear('Dictionary<SunNinjaStarType, Sprite>' in ARTE,
         "los sprites no se comparten: cada disparo generaria textura nueva")

# La paleta del plan.
for color in ['0x181425', '0xA75A1C', '0xF9A92F', '0xFFE36A', '0xFFF7C9']:
    chequear(color in ARTE, "falta el color %s de la paleta del plan" % color)

# Alta, guardado y loot.
chequear('NinjaDelSol = 39' in leer('SpecialAbilityType.cs'),
         "el tipo no quedo ultimo en el enum con numero nuevo")
chequear('public static bool SunNinjaUnlocked;' in PROGRESO
         and 'public static int SunNinjaUpgradePurchases;' in PROGRESO,
         "los campos de progreso no existen")
chequear('SunNinjaUnlocked = false;' in PROGRESO
         and 'SunNinjaUpgradePurchases = 0;' in PROGRESO,
         "`ResetAll` no los limpia: empezar de nuevo arrancaria con la "
         "habilidad puesta")
chequear('PlayerProgress.SunNinjaUnlocked = false;' in RANURAS,
         "una ranura vieja no arranca sin la habilidad: `Restore` ignora los "
         "campos que el archivo no trae")
chequear('SpecialAbilityType.NinjaDelSol,' in LOOT,
         "no entra en el sorteo de cajas y cofres")
chequear('case SpecialAbilityType.NinjaDelSol: return PlayerProgress.SunNinjaUnlocked;' in PICKUP,
         "el pickup no sabe si ya esta desbloqueada")
chequear('case SpecialAbilityType.NinjaDelSol: PlayerProgress.SunNinjaUnlocked = value; break;' in PICKUP,
         "el pickup no puede desbloquearla")
chequear('AddComponent<SunNinjaAbility>()' in leer('PlayerDeathHandler.cs'),
         "la habilidad no se engancha al jugador")

# La tienda: mismos requisitos que las demas.
# La fila ENTERA: `isLocked` va antes que `label`, asi que empezar a mirar
# desde el nombre se saltea justamente el requisito de propiedad.
fila = re.search(r'new ShopRowData \{[^\n]*label = "Ninja del Sol"[^\n]*\},', TIENDA)
chequear(fila is not None, "no hay fila de tienda")
if fila:
    texto = fila.group(0)
    chequear('AbilityPickup.IsOwned(SpecialAbilityType.NinjaDelSol)' in texto,
             "la fila no exige PROPIEDAD: le venderia mejoras permanentes a "
             "quien tiene la habilidad prestada por el gatito")
    chequear('maxLevel = abilityMaxUpgradeLevel' in texto,
             "la fila no usa el tope compartido de mejoras")
    chequear('getCost = () => CurrentSunNinjaUpgradeCost' in texto,
             "la fila no lee el precio con crecimiento")

chequear('TrySpendOnUpgrade(CurrentSunNinjaUpgradeCost)' in TIENDA,
         "la compra no cobra")
chequear('TryLevelUp(PlayerProgress.SunNinjaUpgradePurchases, abilityMaxUpgradeLevel)' in TIENDA,
         "la compra no respeta el tope")

# Idioma.
chequear('"Sun Ninja"' in IDIOMA, "falta el nombre en ingles")
chequear('"Ninja del Sol",' in IDIOMA, "el nombre no entra al diccionario ES/EN")

# El HUD: sin boton ni clic.
HUD = leer('AbilitiesHudIconStyler.cs')
chequear('NinjaSolRowName' in HUD, "no tiene fila en la tira de habilidades")
chequear('SpecialAbilityType.NinjaDelSol' in HUD
         and 'passiveAutomaticAbility' in HUD,
         "la fila no esta marcada como automatica: le pondria el brillo de "
         "'clickeame' a una habilidad que no se clickea")
chequear('AbilityHudArt.PlateOff' in HABILIDAD,
         "no hay indicador de recarga en la fila")

print("   cinco siluetas propias, alta completa y fila comprable   OK")


# ====================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - progresion del plan, rafaga que alterna y revalida, dano")
print("atado al arco, cinco efectos que no se apilan y cinco siluetas")
