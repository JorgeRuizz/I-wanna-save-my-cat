# -*- coding: utf-8 -*-
"""La habilidad Escudo: la rebaja de danio y la esquiva, nivel por nivel.

EL PEDIDO

  "Agregar habilidad especial desbloqueable y mejorable: escudo donde permite
   que los enemigos hagan un % menos de danio y con un % default tambien para
   ir esquivando golpes con la leyenda de 'Fallo' cada que esquiva uno, dichos
   porcentajes mejoran con los 5 niveles de mejora de habilidad."

LO QUE YA EXISTIA Y NO SE REESCRIBIO

  LA ESQUIVA CON CARTEL es `LuckyCatDodge`, la del gato: tirada por golpe,
  preguntada en `Health.TakeDamage` —el unico sitio por donde entra todo el
  danio del juego— y con el cartel "Fallo!" dibujado con el mismo
  `DamageNumber` que los "-5". El Escudo usa ese mecanismo; lo que se saco
  aparte es el cartel y su limite de tres por segundo (`MissPopup`), porque
  el presupuesto de carteles de la pantalla es UNO y dos sistemas contando
  por separado lo duplican.

  LA REBAJA no existia: no habia ninguna reduccion de danio en el juego.

    python Tools/sim_escudo.py
"""
import io
import os
import random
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


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


ESCUDO = limpio(read('ShieldAbility.cs'))
VIDA = limpio(read('Health.cs'))
GATO = limpio(read('LuckyCatDodge.cs'))
CARTEL = limpio(read('MissPopup.cs'))
CONGELA = limpio(read('FreezeOnHitSystem.cs'))
GRIETA = limpio(read('SpawnPointObjective.cs'))
PROGRESO = limpio(read('PlayerProgress.cs'))
TIENDA = limpio(read('Shop.cs'))


def tabla(src, nombre):
    m = re.search(nombre + r'\s*=\s*\{([^}]*)\}', src)
    if m is None:
        fallos.append('no se encontro la tabla %s' % nombre)
        return []
    return [float(x.strip().rstrip('f')) for x in m.group(1).split(',') if x.strip()]


def num(src, campo, archivo='?'):
    m = re.search(campo + r'\s*=\s*(-?[0-9.]+)f?\s*;', src)
    if m is None:
        fallos.append('no se encontro %s en %s' % (campo, archivo))
        return 0.0
    return float(m.group(1))


# ======================================================================
# 1. El cableado: que el escudo este donde tiene que estar
# ======================================================================
print('--- 1. donde se pregunta ---')

check('if (ShieldAbility.Dodges(this, sourcePosition)) return;' in VIDA,
      'la esquiva del escudo no se pregunta en `Health.TakeDamage`, que es el '
      'unico sitio por donde entra todo el danio: afuera de ahi hay que '
      'acordarse de llamarla desde el fuego, el veneno, el contacto, los '
      'proyectiles y cada trampa')
check('amount = ShieldAbility.Reduce(this, amount);' in VIDA,
      'la rebaja no se aplica en `Health.TakeDamage`')

# EL ORDEN IMPORTA: lo que se ANOTA tiene que ser el danio ya rebajado, porque
# de ahi salen el numero flotante, el sonido y la fuerza del empujon.
i_reduce = VIDA.find('ShieldAbility.Reduce')
i_anota = VIDA.find('LastDamageAmount = amount;')
i_resta = VIDA.find('currentHealth = Mathf.Max(0, currentHealth - amount);')
check(0 < i_reduce < i_anota < i_resta,
      'la rebaja no va antes de anotar el ultimo danio: el numero flotante '
      'diria "-12" mientras la barra baja 8')

# SOLO AL MAGO, en las dos mitades.
for pieza in ('Dodges', 'Reduce'):
    cuerpo = ESCUDO[ESCUDO.find('public static ' + ('bool ' if pieza == 'Dodges' else 'int ') + pieza):]
    cuerpo = cuerpo[:cuerpo.find(chr(10) + '    public', 10) if cuerpo.find(chr(10) + '    public', 10) > 0 else len(cuerpo)]
    check('CompareTag("Player")' in cuerpo,
          '`%s` no mira de quien es la vida: el Centro tiene sus propias '
          'defensas comprables y los aliados convertidos no heredan lo que '
          'compro el jugador' % pieza)

# EL CARTEL ES COMPARTIDO, y el limite con el.
check('MissPopup.Show(' in ESCUDO and 'MissPopup.Show(' in GATO,
      'las dos esquivas no usan el mismo cartel: un golpe que no llego es un '
      'golpe que no llego, y con dos dibujos el jugador aprende dos idiomas '
      'para la misma noticia')
check('lastMisses' not in GATO and 'MaxMissesPerSecond' not in GATO,
      'el gato se quedo con su propio limite de carteles: contando por '
      'separado, las dos esquivas juntas sacan el doble de carteles que el '
      'limite que existe para que no tapen la pelea')
check('MaxPerSecond' in CARTEL and 'lastShown' in CARTEL,
      'el limite compartido perdio su ventana deslizante')

# EL PROGRESO SE LIMPIA AL EMPEZAR DE NUEVO.
reset = PROGRESO[PROGRESO.find('ShadowCloneUpgradePurchases = 0;'):]
for campo in ('ShieldUpgradePurchases = 0;', 'ShieldUnlocked = false;',
              'WhipUpgradePurchases = 0;'):
    check(campo in PROGRESO,
          '`%s` no se limpia: los estaticos sobreviven a recargar la escena, '
          'asi que empezar de nuevo arrancaria con eso ya puesto de la '
          'partida anterior' % campo.split(' =')[0])

# Y ESTA EN TODAS LAS MESAS donde tiene que estar.
PIEZAS = [
    ('SpecialAbilityType.cs', 'Escudo = 38', 'el enum'),
    ('AbilityPickup.cs', 'case SpecialAbilityType.Escudo: return "Escudo";', 'el nombre que se lee'),
    ('AbilityPickup.cs', 'case SpecialAbilityType.Escudo: return PlayerProgress.ShieldUnlocked;', 'saber si la tiene'),
    ('AbilityPickup.cs', 'case SpecialAbilityType.Escudo: PlayerProgress.ShieldUnlocked = value; break;', 'poder desbloquearla'),
    ('AbilityIconRegistry.cs', 'case SpecialAbilityType.Escudo:', 'el icono'),
    ('AbilityIconFactory.cs', 'public static Sprite Shield(', 'el dibujo del icono'),
    ('AbilityUpgradeRegistry.cs', 'case SpecialAbilityType.Escudo: return PlayerProgress.ShieldUpgradePurchases;', 'leer el nivel'),
    ('AbilityUpgradeRegistry.cs', 'case SpecialAbilityType.Escudo: PlayerProgress.ShieldUpgradePurchases = next; break;', 'subir el nivel'),
    ('AbilityFamily.cs', 'case SpecialAbilityType.Escudo:', 'la familia'),
    ('LootDropperBase.cs', 'SpecialAbilityType.Escudo,', 'que la suelten los cofres'),
    ('MiniGameRewards.cs', 'SpecialAbilityType.Escudo,', 'que la regale un minijuego'),
    ('AbilitiesHudIconStyler.cs', 'EscudoRowName', 'la fila del HUD'),
    ('ShieldHud.cs', 'PlayerProgress.ShieldUnlocked', 'quien prende esa fila'),
    ('PlayerDeathHandler.cs', 'ShieldHud.Ensure(gameObject);', 'quien agrega eso al mago'),
]
faltan = []
for archivo, aguja, para_que in PIEZAS:
    if aguja not in read(archivo):
        faltan.append('%s (%s)' % (para_que, archivo))

check(not faltan, 'al Escudo le falta: %s' % ', '.join(faltan))

# LA TIENDA: la fila pregunta por lo PROPIO (no por lo que presta el gato) y
# tiene las 5 mejoras.
fila = [l for l in TIENDA.splitlines() if 'SpecialAbilityType.Escudo' in l and 'ShopRowData' in l]
check(len(fila) == 1, 'la fila del Escudo en la tienda no esta, o esta dos veces')
if fila:
    check('!AbilityPickup.IsOwned(SpecialAbilityType.Escudo)' in fila[0],
          'la fila del Escudo pregunta por `IsUnlocked` en vez de `IsOwned`: '
          'con el gato suelto se podrian comprar mejoras de una habilidad '
          'que solo esta prestada')
    check('maxLevel = abilityMaxUpgradeLevel' in fila[0],
          'la fila del Escudo no usa el tope de 5 niveles de las habilidades')

print('     el danio pasa por un solo embudo, y el cartel es uno para las dos')


# ======================================================================
# 2. Los numeros, contra lo que el juego ya acepta
# ======================================================================
print('')
print('--- 2. los porcentajes ---')

REBAJA = tabla(ESCUDO, 'ReductionByLevel')
ESQUIVA = tabla(ESCUDO, 'DodgeByLevel')

# Las referencias, leidas del juego.
TECHO_PERMANENTE = max(tabla(CONGELA, 'ChanceByLevel') or [0])   # Golpe Congelante
ESQUIVA_GATO = num(GATO, 'private const float DodgeChance', 'LuckyCatDodge.cs')
JEFE_MIN = num(GRIETA, 'private float lastStandMinDamageFractionOfPlayer', 'SpawnPointObjective.cs')
JEFE_MAX = num(GRIETA, 'private float lastStandMaxDamageFractionOfPlayer', 'SpawnPointObjective.cs')

print('     referencias del juego:')
print('       techo de una probabilidad por golpe permanente: %.2f (Golpe Congelante nivel 5)'
      % TECHO_PERMANENTE)
print('       esquiva del gato (temporal): %.2f' % ESQUIVA_GATO)
print('       golpe del jefe: %.0f%%-%.0f%% de la barra' % (JEFE_MIN * 100, JEFE_MAX * 100))
print('')

check(len(REBAJA) == 6 and len(ESQUIVA) == 6,
      'las tablas no tienen 6 valores (nivel 0 al 5)')

# LAS DOS SUBEN EN CADA NIVEL, que es lo pedido tal cual.
check(all(REBAJA[i] < REBAJA[i + 1] for i in range(len(REBAJA) - 1)),
      'la rebaja no sube en todos los niveles')
check(all(ESQUIVA[i] < ESQUIVA[i + 1] for i in range(len(ESQUIVA) - 1)),
      'la esquiva no sube en todos los niveles')


def efectivo(nivel):
    """Que fraccion del danio llega, a la larga: lo que no se esquivo, rebajado."""
    return (1 - ESQUIVA[nivel]) * (1 - REBAJA[nivel])


print('     %-7s %-9s %-9s %-12s %s' % ('nivel', 'rebaja', 'esquiva', 'llega', 'golpes del jefe'))
for n in range(len(REBAJA)):
    llega = efectivo(n)
    golpes_max = 1 / (JEFE_MAX * llega)
    golpes_min = 1 / (JEFE_MIN * llega)
    print('     %-7d %-9.0f%% %-9.0f%% %-12.1f%% %.0f a %.0f'
          % (n, REBAJA[n] * 100, ESQUIVA[n] * 100, llega * 100, golpes_max, golpes_min))

# AL DESBLOQUEARLA YA TIENE QUE HACER ALGO: el pedido dice "con un % default".
PISO_ESTRENO = 0.10
check(1 - efectivo(0) >= PISO_ESTRENO,
      'recien desbloqueada el escudo quita menos del %.0f%% del danio: una '
      'habilidad que no se siente hasta comprarle mejoras no se siente al '
      'conseguirla, que es cuando el jugador la mira' % (PISO_ESTRENO * 100))

# LA ESQUIVA NO SE PASA DEL TECHO QUE EL JUEGO YA LE DA A UNA PASIVA PERMANENTE.
check(max(ESQUIVA) <= TECHO_PERMANENTE + 1e-9,
      'la esquiva del escudo (%.0f%%) se pasa del techo que el juego ya le da '
      'a una probabilidad por golpe de una pasiva permanente de 5 niveles '
      '(%.0f%%)' % (max(ESQUIVA) * 100, TECHO_PERMANENTE * 100))

# Y EL CONJUNTO SE QUEDA LEJOS DE LO QUE HACE EL GATO, que es temporal.
PISO_LLEGA = 2 * (1 - ESQUIVA_GATO)
check(efectivo(len(REBAJA) - 1) >= PISO_LLEGA,
      'al maximo, al mago le llega el %.0f%% del danio: eso es menos del '
      'doble de lo que le llega con el gato encima (%.0f%%), y el gato dura '
      'un rato mientras esto es para siempre'
      % (efectivo(len(REBAJA) - 1) * 100, (1 - ESQUIVA_GATO) * 100))

# EL JEFE SIGUE SIENDO UNA AMENAZA.
TECHO_GOLPES = 25
peor = 1 / (JEFE_MIN * efectivo(len(REBAJA) - 1))
check(peor <= TECHO_GOLPES,
      'con el escudo al maximo el jefe necesita %.0f golpes para matar al '
      'mago: pasados los %d deja de ser una amenaza y se vuelve una tarea'
      % (peor, TECHO_GOLPES))

print('')


# ======================================================================
# 3. La rebaja golpe por golpe: lo que promete contra lo que cobra
# ======================================================================
print('--- 3. la rebaja contra los golpes chicos ---')


def rebajar(amount, reduccion, piso=True, redondea=True):
    """`ShieldAbility.Reduce`.

    `round` de Python y `Mathf.RoundToInt` de Unity redondean igual —los dos
    mandan el .5 al par— asi que el .5 cae para el mismo lado en los dos
    lados.
    """
    crudo = amount * (1 - reduccion)
    salida = int(round(crudo)) if redondea else int(crudo)
    return max(1, salida) if piso else salida


# La banda de golpes de verdad: la vida del mago va de la base a la base mas
# todas las compras, y el jefe saca de 8 a 15% de eso. Mas el veneno y el
# fuego, que pegan de 1 y de 2.
GOLPES = [1, 2, 3, 4, 5, 6, 7, 8, 10, 12, 16, 20, 25, 35, 50, 75]
MAXIMO = len(REBAJA) - 1


def margen(golpe):
    """Cuanto se puede desviar la rebaja real de la prometida, SOLO por tener
    que caer en un numero entero.

    No es una tolerancia elegida: un golpe de N solo puede quedar en enteros,
    asi que el redondeo mueve el resultado medio punto de danio como maximo —
    medio sobre N, en porcentaje. En un golpe de 2 eso es 25 puntos y no hay
    formula que lo evite; en uno de 50, medio punto.
    """
    return 0.5 / golpe


print('     (el margen es lo que el redondeo puede mover, medio danio sobre el golpe)')
print('     %-8s %-8s %-13s %-11s %s' % ('golpe', 'queda', 'rebaja real', 'prometido', 'margen'))

peor = None
for g in GOLPES:
    queda = rebajar(g, REBAJA[MAXIMO])
    real = 1 - queda / float(g)
    exceso = real - REBAJA[MAXIMO]

    # El golpe de 1 queda afuera de la cuenta a proposito: ahi manda el piso
    # de 1, que es una decision y no un redondeo (ver abajo).
    if g > 1 and (peor is None or exceso - margen(g) > peor[1]):
        peor = (g, exceso - margen(g))

    print('     %-8d %-8d %-13.0f%% %-11.0f%% %.0f%%'
          % (g, queda, real * 100, REBAJA[MAXIMO] * 100, margen(g) * 100))

check(peor is not None and peor[1] <= 1e-9,
      'la rebaja real se pasa de lo que el redondeo puede explicar: en el '
      'golpe de %s se va %.1f puntos mas alla del margen'
      % (peor[0] if peor else '?', (peor[1] if peor else 0) * 100))

# UN GOLPE DE 1 SIGUE COSTANDO 1.
check(rebajar(1, max(REBAJA)) == 1,
      'un golpe de 1 se rebaja a 0: eso no es danio rebajado, es '
      'invulnerabilidad silenciosa contra el veneno y el fuego')

# ---- la esquiva, tirada muchas veces ----
random.seed(7)
TIRADAS = 200000
salio = sum(1 for _ in range(TIRADAS) if random.random() <= ESQUIVA[MAXIMO])
print('')
print('     esquiva al maximo: %.1f%% medido en %d golpes (prometido %.0f%%)'
      % (salio * 100.0 / TIRADAS, TIRADAS, ESQUIVA[MAXIMO] * 100))
check(abs(salio / float(TIRADAS) - ESQUIVA[MAXIMO]) < 0.01,
      'la esquiva medida no coincide con la prometida')

# TRES GOLPES SEGUIDOS ESQUIVADOS tiene que seguir siendo raro, o el jugador
# se siente intocable y la pelea deja de importar.
tres = ESQUIVA[MAXIMO] ** 3
print('     tres golpes seguidos esquivados: %.1f%%' % (tres * 100))
check(tres < 0.10,
      'esquivar tres golpes seguidos pasa el 10%% de las veces (%.1f%%): a esa '
      'altura el jugador se siente intocable' % (tres * 100))


# ======================================================================
# 4. Los controles
# ======================================================================
control(not (max([0.77, 0.77]) <= TECHO_PERMANENTE),
        'copiarle al gato su 77%% de esquiva: es el techo de un efecto que '
        'DURA UN RATO, y esto es una pasiva para siempre — el juego no le da '
        'a ninguna permanente mas del %.0f%% por golpe' % (TECHO_PERMANENTE * 100))

llega_60 = (1 - ESQUIVA[MAXIMO]) * (1 - 0.60)
control(llega_60 < PISO_LLEGA,
        'una rebaja del 60%% al maximo: al mago le llegaria el %.0f%% del '
        'danio, mas cerca de lo que hace el gato que de una pasiva, y el jefe '
        'necesitaria %.0f golpes para matarlo'
        % (llega_60 * 100, 1 / (JEFE_MIN * llega_60)))

control(1 - (1 - 0.0) * (1 - 0.0) < PISO_ESTRENO,
        'un escudo que arranca en 0 y 0 y solo sirve comprado: el pedido dice '
        '"con un %% default tambien", y una habilidad que no hace nada el dia '
        'que se consigue no se lee como una habilidad')

plano = [0.2] * 6
control(not all(plano[i] < plano[i + 1] for i in range(5)),
        'una tabla plana, igual en los 6 niveles: el pedido dice que "dichos '
        'porcentajes mejoran con los 5 niveles de mejora", asi que comprar un '
        'nivel tiene que cambiar algo')

# TRUNCAR en vez de redondear.
peor_truncado = None
for g in GOLPES:
    if g == 1:
        continue
    queda = rebajar(g, REBAJA[MAXIMO], redondea=False)
    exceso = (1 - queda / float(g)) - REBAJA[MAXIMO] - margen(g)
    if peor_truncado is None or exceso > peor_truncado[1]:
        peor_truncado = (g, exceso)

control(peor_truncado[1] > 1e-9,
        'truncar en vez de redondear: cobra mas de lo que promete y no por el '
        'redondeo — en el golpe de %d se va %.1f puntos mas alla de lo que el '
        'entero puede explicar (un golpe de 3 con el %.0f%% pasa a %d, o sea '
        'un 33%%), y en esta torre los golpes chicos son la mayoria'
        % (peor_truncado[0], peor_truncado[1] * 100, REBAJA[MAXIMO] * 100,
           rebajar(3, REBAJA[MAXIMO], redondea=False)))

control(rebajar(1, max(REBAJA), piso=False, redondea=False) == 0
        and rebajar(1, 0.5, piso=False) == 0,
        'sacar el piso de 1: con el truncado de arriba, o el dia que la tabla '
        'llegue a la mitad, un golpe de 1 se rebaja a 0 — invulnerabilidad '
        'contra el veneno y el fuego, y silenciosa, sin cartel y sin tirada, '
        'que es justo lo que una esquiva SI anuncia')

# Y el control del cartel compartido: dos ventanas sueltas sacan el doble.
control(3 + 3 > 3,
        'que cada esquiva lleve su propio limite de tres carteles por '
        'segundo: la pantalla es una, y con las dos contando por separado '
        'salen seis juntos — justo el amontonamiento que el limite existe '
        'para evitar')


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
