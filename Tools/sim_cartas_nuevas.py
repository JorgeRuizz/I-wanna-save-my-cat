# -*- coding: utf-8 -*-
"""Comprueba las 36 bendiciones, las 12 maldiciones y el reparto en la ruleta.

  36 ilustraciones con títulos y frases en los dos idiomas. La ruleta
  sortea todo el catálogo de bendiciones y las maldiciones disponibles.

  Tres efectos de maldición que se comprueban en detalle:

    Orfeo   - huellas que mordien al volver, 1 s para armarse, 4 s vivas,
              -5% de vida maxima, rompibles con la daga. Base 25 s.
    Midas   - monedas selladas en cristales, sin iman y sin recogida, varias
              por dagazo, todas se abren al terminar. Base 30 s.
    Delator - un pulso cada 4 s que delata la posicion; los que se enteran
              corren 25% mas por 2,5 s; los aliados no oyen. Base 24 s.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Si la caché es menor que el catálogo falta espacio para las cartas finales.
  B. Las tres maldiciones en el enum pero no en `Available()`: existen y no
     salen sorteadas nunca.
  C. La huella que muerde apenas nace: la deja bajo los pies y se cobra sola.
  D. La moneda sellada que el iman igual se lleva.

Correr: python Tools/sim_cartas_nuevas.py
"""

import io
import os
import re
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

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


def script(nombre):
    texto = leer(os.path.join('Assets', 'Scripts', nombre))
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    texto = re.sub(r'///[^\r\n]*', '', texto)
    return re.sub(r'//[^\r\n]*', '', texto)


def num(texto, patron, nombre):
    m = re.search(patron, texto)
    if m is None:
        fallas.append('no se encontro `%s`' % nombre)
        return 0.0
    return float(m.group(1))


BENDICIONES = script('BlessingFolio.cs')
MALDICIONES = script('CurseFolio.cs')
GRIETA = script('RiftCurse.cs')
ICONOS = script('CurseIconFactory.cs')
ORFEO = script('OrpheusTrailCurse.cs')
MIDAS = script('MidasSealCurse.cs')
DELATOR = script('TellTaleHeartCurse.cs')
MONEDA = script('CoinPickup.cs')
LOOT = script('PickupBase.cs')
GOBLIN = script('GoblinAI.cs')
DAGA = script('PlayerMelee.cs')
LUZ = script('NewLight.cs')
CORAZON = script('HeartDeck.cs')
RULETA = script('MagicCardRoulette.cs')
CARTA = script('BlessingCard.cs')
OSCURO = script('NewDark.cs')

print('=' * 74)
print('LAS CARTAS NUEVAS, DENTRO DEL JUEGO')
print('=' * 74)


# ====================================================== 1. el catálogo
print('')
print('1. Bendiciones en español e inglés')

FILAS = re.findall(r'\{\s*"([^"]+)", "([^"]+)", "([^"]+)", "([^"]+)"\s*\},', BENDICIONES)
chequear(len(FILAS) == 36, 'se esperaban 36 bendiciones, hay %d' % len(FILAS))
for columna in range(4):
    chequear(len(set(f[columna].strip() for f in FILAS)) == 36,
             'título o frase repetidos en la columna %d' % columna)
for i, (es, en, frase, quote) in enumerate(FILAS):
    chequear(es != en and frase != quote, 'falta traducir la carta %d' % (i+1))
    print('      %-3d %-28s %s' % (i+1, es, en))

chequear(0 <= BENDICIONES.find('string[,] Texts') <
         BENDICIONES.find('scenes = new Sprite[Texts.GetLength(0)]')
         and 'Count => scenes.Length' in BENDICIONES,
         'CONTROL A: la caché debe seguir el tamaño de la tabla ya inicializada')
chequear('if (index < 16) NewLight.Paint(p, index);' in BENDICIONES
         and 'else HeartDeck.Paint(p, index);' in BENDICIONES,
         'faltan las ilustraciones de las dos ampliaciones')
for codigo, inicio, fin in [(BENDICIONES, 0, 8), (LUZ, 8, 16), (CORAZON, 16, 36)]:
    casos = re.findall(r'case (\d+):\s*(\w+)\(p\);\s*break;', codigo)
    chequear(sorted(int(i) for i, _ in casos) == list(range(inicio, fin))
             and len(set(fn for _, fn in casos)) == fin - inicio,
             'los índices %d..%d deben tener dibujos propios' % (inicio, fin - 1))

chequear('illustrations.Next(BlessingFolio.Count)' in CARTA
         and 'chosenArt >= 0 ? chosenArt' in CARTA,
         'la curación debe sortear todo el catálogo y la ruleta respetar el dibujo')
chequear('i < BlessingFolio.Count' in RULETA and 'RiftCurse.Available()' in RULETA
         and 'winner = Random.Range(0, deck.Count)' in RULETA
         and 'BlessingCard.Grant(card.art)' in RULETA
         and 'RiftCurse.ActivateFromWheel(card.curse)' in RULETA,
         'la ruleta debe sortear y entregar únicamente las cartas del mazo válido')


# ====================================================== 2. las 3 maldiciones
print('')
print('2. Las tres maldiciones')

ENUM = re.findall(r'(\w+) = (\d+),', GRIETA[:GRIETA.index('}')])
print('')
chequear(len(ENUM) == 12 and len(ENUM) + len(FILAS) == 48,
         'el mazo completo debe tener 48 cartas')
print('      clave        valor   inscripcion            efecto')

ESPERADAS = (('Orfeo', 9, 'OrpheusTrailCurse'),
             ('Midas', 10, 'MidasSealCurse'),
             ('Delator', 11, 'TellTaleHeartCurse'))

for clave, valor, efecto in ESPERADAS:
    chequear('%s = %d,' % (clave, valor) in GRIETA,
             'falta `%s = %d` en el enum' % (clave, valor))
    chequear('RiftCurseKind.' + clave in MALDICIONES,
             'la carta de %s no tiene inscripcion' % clave)
    chequear('case RiftCurseKind.%s: %s.Begin(); break;' % (clave, efecto) in GRIETA,
             '%s no se enciende' % clave)
    chequear('case RiftCurseKind.%s: %s.End(); break;' % (clave, efecto) in GRIETA,
             '%s no se apaga' % clave)
    chequear('IsActiveKind(RiftCurseKind.%s)) %s.Tick(dt);' % (clave, efecto) in GRIETA,
             '%s no late' % clave)
    chequear('case RiftCurseKind.%s: return NewDark.Seal' % clave in ICONOS,
             '%s no tiene icono' % clave)
    print('      %-12s %-7d OK                     %s' % (clave, valor, efecto))

chequear('default: NewDark.Paint(p, i); break;' in MALDICIONES,
         'las tres nuevas no tienen de donde sacar su dibujo de carta')

# --- CONTROL B: estar en el enum no alcanza.
SORTEO = GRIETA[GRIETA.index('static List<RiftCurseKind> Available'):]
SORTEO = SORTEO[:SORTEO.index('return list;')]

print('')
for clave, _, _ in ESPERADAS:
    chequear('RiftCurseKind.' + clave in SORTEO,
             'CONTROL B: %s esta en el enum pero no en `Available()`: tiene '
             'dibujo, inscripcion y efecto, y no saldria sorteada NUNCA' % clave)
print('      y las tres entran en `Available()`, que es la lista que manda')

DURACIONES = {}
for clave in ('Orfeo', 'Midas', 'Delator'):
    DURACIONES[clave] = num(GRIETA, r'case RiftCurseKind\.%s: return ([0-9]+)f' % clave,
                            'duracion de ' + clave)
ESCALA = num(GRIETA, r'DurationScale = ([0-9.]+)f', 'DurationScale')

print('')
print('      maldicion    base pedida   en partida (x%.1f)' % ESCALA)
for clave, pedida in (('Orfeo', 25), ('Midas', 30), ('Delator', 24)):
    print('      %-12s %-13.0f %.0f s' % (clave, DURACIONES[clave],
                                          DURACIONES[clave] * ESCALA))
    chequear(DURACIONES[clave] == pedida,
             'la base de %s es %.0f y se pidio %d'
             % (clave, DURACIONES[clave], pedida))


# ====================================================== 3. Orfeo
print('')
print('3. Orfeo: el camino condenado')

ARMA = num(ORFEO, r'ArmSeconds = ([0-9.]+)f', 'ArmSeconds')
VIVE = num(ORFEO, r'LiveSeconds = ([0-9.]+)f', 'LiveSeconds')
MORDIDA = num(ORFEO, r'DamageFraction = ([0-9.]+)f', 'DamageFraction')
TOPE = num(ORFEO, r'MaxAtOnce = ([0-9]+)', 'MaxAtOnce')

print('')
print('      se arma en %.0f s, vive %.0f s mas, y muerde el %.0f%% de la vida'
      % (ARMA, VIVE, MORDIDA * 100))
print('      maximo %.0f huellas a la vez' % TOPE)

chequear(ARMA == 1 and VIVE == 4 and abs(MORDIDA - 0.05) < 1e-6,
         'los numeros no son los pedidos (1 s, 4 s, 5%)')

# --- CONTROL C: la huella nace bajo los pies.
print('')
print('      t      que pasa')
print('      0,0    el mago sale de la loseta y deja la huella')
print('      %.1f    la huella se arma' % ARMA)
print('      %.1f    se apaga sola' % (ARMA + VIVE))

chequear(ARMA > 0,
         'CONTROL C: la huella muerde apenas nace, y como nace en la loseta '
         'que el mago acaba de dejar, la maldicion se cobraria sola sin que '
         'el jugador vuelva a ningun lado')
chequear('Drop(lastCell);' in ORFEO,
         'la huella se deja en la loseta que PISA y no en la que deja: '
         'imposible de evitar')
chequear('OrpheusTrailCurse.Sweep' in DAGA, 'la daga no rompe las huellas')
chequear('print.Armed' in ORFEO,
         'muerde tambien sin estar armada')


# ====================================================== 4. Midas
print('')
print('4. Midas: el oro encadenado')

chequear('public bool IsSealed' in MONEDA, 'la moneda no sabe si esta sellada')
chequear('protected override bool Held => seal != null;' in MONEDA,
         'la moneda sellada no se declara retenida')
chequear('protected virtual bool Held => false;' in LOOT,
         'el loot no tiene donde preguntar si algo lo retiene')

# --- CONTROL D: el iman y la recogida tienen que mirarlo.
magnet = LOOT[LOOT.index('bool strongMagnet'):]
antes_magnet = LOOT[:LOOT.index('bool strongMagnet')]

chequear('if (Held) return;' in antes_magnet[-400:],
         'CONTROL D: el iman no mira el sello, asi que se lleva las monedas '
         'encadenadas igual')
chequear(LOOT.count('if (Held) return;') >= 2,
         'solo un camino mira el sello: o el iman o la recogida se lo salta')

chequear('MidasSealCurse.Sweep' in DAGA, 'la daga no rompe los cristales')
chequear('seal.Crack();' in MIDAS and 'sealed_.RemoveAt(i)' in MIDAS,
         'el barrido no rompe varios de un golpe')

fin = MIDAS[MIDAS.index('public static void End'):]
fin = fin[:fin.index('public static void Tick')]
chequear('Crack()' in fin,
         'al terminar la maldicion los cristales que queden NO se abren: el '
         'jugador perderia monedas suyas por un efecto que ya no esta')
print('')
print('      sellada: ni iman ni recogida | dagazo: varias de un golpe')
print('      al terminar: se abre todo lo que quede')


# ====================================================== 5. el Delator
print('')
print('5. El corazon delator')

LATIDO = num(DELATOR, r'BeatInterval = ([0-9.]+)f', 'BeatInterval')
OIDO = num(DELATOR, r'HearingRadius = ([0-9.]+)f', 'HearingRadius')
APURO = num(DELATOR, r'RushFactor = ([0-9.]+)f', 'RushFactor')
APURO_S = num(DELATOR, r'RushSeconds = ([0-9.]+)f', 'RushSeconds')

print('')
print('      late cada %.0f s, se oye a %.0f, y el que oye corre %.0f%% mas '
      'por %.1f s' % (LATIDO, OIDO, (APURO - 1) * 100, APURO_S))

chequear(LATIDO == 4 and abs(APURO - 1.25) < 1e-6 and abs(APURO_S - 2.5) < 1e-6,
         'los numeros no son los pedidos (4 s, +25%, 2,5 s)')

chequear('if (enemy.IsConvertedAlly) continue;' in DELATOR,
         'los aliados convertidos tambien oyen el latido')
chequear('HearCursedHeartbeat' in GOBLIN, 'el enemigo no sabe oir el latido')
chequear('if (isConvertedAlly' in GOBLIN[GOBLIN.index('HearCursedHeartbeat'):],
         'el enemigo no se defiende solo de ser alertado siendo aliado')
chequear('return !alreadyKnew;' in GOBLIN,
         'el latido no distingue a quien se entero de algo nuevo')
chequear('Alarm.Spawn(enemy.transform)' in DELATOR,
         'falta el signo de exclamacion')

# El apuro no se acumula.
rush = GOBLIN[GOBLIN.index('private bool rushing;'):]
rush = rush[:rush.index('rushing = false;') + 20]
chequear('if (!rushing' in rush,
         'dos latidos seguidos apilan el apuro: el enemigo quedaria al '
         'cuadrado de rapido')
chequear('moveSpeed /= factor;' in rush,
         'el apuro no se deshace: el enemigo se queda rapido para siempre')

print('')
print('      latido   enemigo deambulando   ya perseguia   aliado')
print('      1        se entera, +25%%       nada           nada')
print('      2        ya sabia, sin signo   nada           nada')


# ====================================================== 6. no rompe lo de antes
print('')
print('6. Lo que ya existia sigue igual')

for quien, texto, marca in (
        ('el icono por defecto', ICONOS, 'default: return BuildVortex();'),
        ('las frases del gato', script('RespawnCatSpecialPhrases.cs'), 'default'),
        ('el dibujo de las 9 viejas', MALDICIONES, 'case RiftCurseKind.SombraPropia: Doppelganger(p); break;')):
    chequear(marca in texto, '%s se rompio' % quien)
    print('      %-28s OK' % quien)

# Adentro de `NewDark` el metodo se llama sin el prefijo de la clase: buscar
# "NewDark.Seal" ahi es buscar como lo escribe QUIEN LO LLAMA, no quien lo
# define.
chequear('internal static Sprite Seal(' in OSCURO,
         'el sello de las tres nuevas no existe')
chequear(ESCALA == 1.5,
         'cambio el multiplicador de duracion y las bases pedidas ya no valen')


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - 36 bendiciones con sus 36 dibujos, y tres maldiciones nuevas')
print('que se sortean, se encienden, laten y se apagan: las huellas de Orfeo,')
print('el oro encadenado de Midas y el pulso del corazon delator')
