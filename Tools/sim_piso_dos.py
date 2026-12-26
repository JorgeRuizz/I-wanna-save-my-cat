# -*- coding: utf-8 -*-
"""El piso 2 existe, y cada piso pesa mas que el anterior.

EL PEDIDO

  "Implementa ya lo que puedas del nivel 2, que debe empezar al bajar las
  escaleras del nivel 1. El nivel 2 sera por mientras igual con mismos sprites
  a diferencia que ya no empezara con goblins normales sino con los de espada y
  de ahi para arriba los demas tipos de enemigos; por mientras hagamos eso, que
  cada nuevo piso el nivel base es ahora mas fuerte que el anterior para poder
  tener un bucle facil que podamos repetir del nivel 1."

QUE SE MIDE

  1. Que el piso 2 ARRANQUE con goblins de espada, leido de la tabla real.
  2. Que el piso 1 quede EXACTAMENTE igual que antes.
  3. Que cada piso reciba al jugador mas fuerte que el anterior.
  4. Que la vida y el dano escalen, y que la velocidad escale MENOS.
  5. Que la barra de la ronda cuente la misma vida que los enemigos tienen.
  6. Que limpiar el piso 2 registre el piso 2 (el bloqueo del nivel 3).
  7. Que la bajada por el hueco siga avanzando de nivel.
  8. Que el despertar de la Luna ya no termine el juego.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Sin corrimiento (lo de antes): el piso 2 arranca con 3 goblins de 15 de
     vida, igual que el piso 1.
  B. El `gameLevelNumber` serializado: limpiar el piso 2 registra "1" y el
     piso 3 nunca llega.
  C. El peso del piso aplicado tambien en el piso 1.

Correr: python Tools/sim_piso_dos.py
"""

import io
import math
import os
import re
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SCRIPTS = os.path.join(RAIZ, 'Assets', 'Scripts')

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


PISOS = script('FloorProgression.cs')
RONDAS = script('RoundManager.cs')
GOBLIN = script('GoblinAI.cs')
OLEADA = script('WaveManager.cs')
PUERTA = script('LevelExitDoor.cs')
HUECO = script('HoleFallHazard.cs')
DORMIDO = script('DormantEnergyCenter.cs')

PASO_RONDAS = int(num(PISOS, r'RoundsPerFloorStep = ([0-9]+)', 'RoundsPerFloorStep'))
EXTRA = num(PISOS, r'ExtraStrengthPerFloor = ([0-9.]+)f', 'ExtraStrengthPerFloor')
TORRE = int(num(PISOS, r'TowerFloors = ([0-9]+)', 'TowerFloors'))


# ====================================================== la tabla de rondas real
def tabla_de_rondas():
    """Lee las rondas del Prefab del GameManager: una lista por ronda, cada
    una con (tipo, cantidad, vida, danio) por grupo."""
    texto = leer(os.path.join('Assets', 'Prefabs', 'GameManager.prefab'))
    bloque = texto[texto.index('\n  rounds:'):]

    # El bloque termina donde vuelve a aparecer una clave de primer nivel.
    fin = re.search(r'\n  [a-zA-Z]+:', bloque[10:])
    if fin is not None:
        bloque = bloque[:10 + fin.start()]

    rondas = []
    actual = None

    for linea in bloque.split('\n'):
        if linea.startswith('  - enemyGroups:'):
            actual = []
            rondas.append(actual)
        elif '- enemyTypeId:' in linea and actual is not None:
            actual.append({'tipo': linea.split(':')[1].strip()})
        elif actual and actual[-1] is not None:
            for clave, nombre in (('count:', 'cantidad'),
                                  ('maxHealth:', 'vida'),
                                  ('maxDamage:', 'danio')):
                if linea.strip().startswith(clave):
                    actual[-1][nombre] = float(linea.split(':')[1].strip())

    return rondas


def con_overrides_de_escena(rondas):
    """La tabla DE VERDAD: el Prefab mas lo que la escena le pisa encima.

    HACE FALTA, Y NO ES UN DETALLE. La escena tiene 195 overrides sobre las
    rondas —tipos, cantidades, vida y danio— casi todos de la ronda 4 en
    adelante, que es justo el tramo que el piso 2 va a usar. Midiendo solo el
    Prefab, la ronda 5 parecia un muro de 15 goblins de espada con 150 de vida
    que en el juego no existe: la escena la deja en 3 con 120.
    """
    texto = leer(os.path.join('Assets', 'Scenes', 'SampleScene.unity'))
    patron = (r'propertyPath: rounds\.Array\.data\[(\d+)\]\.enemyGroups\.Array'
              r'\.(?:data\[(\d+)\]\.)?([A-Za-z.]+)\s+value: (.*)')
    pares = re.findall(patron, texto)

    campos = {'count': 'cantidad', 'stats.maxHealth': 'vida',
              'stats.maxDamage': 'danio', 'enemyTypeId': 'tipo'}

    for ronda_i, grupo_i, campo, valor in pares:
        ronda_i = int(ronda_i)
        if ronda_i >= len(rondas):
            continue

        grupos = rondas[ronda_i]

        if campo == 'size':
            # La escena puede agrandar o recortar la lista de grupos.
            objetivo = int(float(valor))
            while len(grupos) < objetivo:
                grupos.append({'tipo': 'goblin'})
            del grupos[objetivo:]
            continue

        if grupo_i == '' or campo not in campos:
            continue

        grupo_i = int(grupo_i)
        if grupo_i >= len(grupos):
            continue

        if campo == 'enemyTypeId':
            grupos[grupo_i]['tipo'] = valor.strip()
        else:
            grupos[grupo_i][campos[campo]] = float(valor)

    return rondas


RONDAS_TABLA = con_overrides_de_escena(tabla_de_rondas())


def indice(ronda, piso, total):
    """La misma cuenta que `FloorProgression.RoundConfigIndex`."""
    if total <= 0:
        return 0
    corrido = ronda + PASO_RONDAS * (piso - 1)
    return min(max(corrido, 1), total) - 1


def peso(piso):
    return 1.0 + EXTRA * (piso - 1)


print('=' * 74)
print('EL PISO 2')
print('=' * 74)
print('')
print('   la tabla del GameManager tiene %d rondas' % len(RONDAS_TABLA))
chequear(len(RONDAS_TABLA) >= 5,
         'no se pudo leer la tabla de rondas del Prefab: se leyeron %d'
         % len(RONDAS_TABLA))


# ====================================================== 1. con que te recibe
print('')
print('1. Con que te recibe cada piso')
print('')
print('      piso   ronda de la tabla   te recibe con')

recepciones = {}
for piso in range(1, TORRE + 1):
    i = indice(1, piso, len(RONDAS_TABLA))
    grupos = RONDAS_TABLA[i]
    tipos = [g['tipo'] for g in grupos]
    recepciones[piso] = (i + 1, grupos)

    print('      %-6d %-19d %s' % (piso, i + 1, ', '.join(tipos)))

primera = [g['tipo'] for g in recepciones[1][1]]
segunda = [g['tipo'] for g in recepciones[2][1]]

chequear(primera == ['goblin'],
         'el piso 1 ya no arranca con goblins normales solos: %s' % primera)
chequear('goblinSword' in segunda,
         'el piso 2 NO arranca con goblins de espada: %s' % segunda)
print('')
print('   el piso 2 arranca en la ronda %d, la primera con goblins de espada'
      % recepciones[2][0])


# ====================================================== 2. el piso 1, intacto
print('')
print('2. El piso 1 queda igual que antes')

for ronda in range(1, len(RONDAS_TABLA) + 1):
    chequear(indice(ronda, 1, len(RONDAS_TABLA)) == ronda - 1,
             'en el piso 1 la ronda %d ya no usa su propia entrada' % ronda)

chequear(abs(peso(1) - 1.0) < 1e-6,
         'el piso 1 escala los enemigos: factor %.2f' % peso(1))

# --- CONTROL C: si el peso se aplicara tambien en el piso 1.
chequear(not math.isclose(peso(1), peso(2)),
         'CONTROL C: el piso 1 y el 2 pesan lo mismo, asi que el escalado no '
         'hace nada')
print('   misma tabla, mismo peso (factor %.2f)   OK' % peso(1))


# ====================================================== 3. cada piso, mas duro
print('')
print('3. Cada piso recibe mas fuerte que el anterior')
print('')
print('      piso   vida de la ronda 1   danio   factor del piso')

vidas = []
for piso in range(1, TORRE + 1):
    grupos = recepciones[piso][1]
    vida = sum(g.get('cantidad', 0) * g.get('vida', 0) for g in grupos) * peso(piso)
    danio = max([g.get('danio', 0) for g in grupos] or [0]) * peso(piso)
    vidas.append(vida)

    print('      %-6d %-20.0f %-7.0f x%.2f' % (piso, vida, danio, peso(piso)))

for piso in range(1, TORRE):
    chequear(vidas[piso] > vidas[piso - 1],
             'el piso %d no recibe mas fuerte que el %d (%.0f contra %.0f de '
             'vida)' % (piso + 1, piso, vidas[piso], vidas[piso - 1]))

# --- CONTROL A: sin corrimiento, el piso 2 arranca como el 1.
sin_corrimiento = RONDAS_TABLA[0]
chequear([g['tipo'] for g in sin_corrimiento] != segunda,
         'CONTROL A: con y sin corrimiento el piso 2 arranca igual, asi que el '
         'corrimiento no hace nada')
print('')
print('      sin corrimiento el piso 2 arrancaria con %s (control)'
      % ', '.join(g['tipo'] for g in sin_corrimiento))


# ====================================================== 4. como escala
print('')
print('4. La velocidad escala menos que la vida')

chequear('Mathf.Sqrt(EnemyScale)' in PISOS,
         'la velocidad del piso escala igual que la vida: un enemigo mas '
         'rapido que el jugador no es dificil, es injusto')
chequear('Mathf.Max(1, Mathf.RoundToInt(value * EnemyScale))' in PISOS,
         'el escalado de enteros puede dar cero y volver inofensivo al enemigo')

ultimo = peso(TORRE)
print('      en el piso %d: vida y danio x%.2f, velocidad x%.2f'
      % (TORRE, ultimo, math.sqrt(ultimo)))
chequear(math.sqrt(ultimo) < ultimo,
         'la velocidad no escala mas suave que el resto')

# Y se aplica aparte de la dificultad, con su propia marca.
chequear('floorScaleApplied' in GOBLIN and 'floorScaleAppliedFor' in GOBLIN,
         'el peso del piso usa la marca de la dificultad: al reelegir '
         'dificultad se aplicaria dos veces')
chequear('floorScaleApplied = false;' in GOBLIN,
         'la marca del piso no se reinicia cuando la ronda pisa los stats '
         'crudos: el peso del piso se perderia en cada enemigo')
print('   dos escalados, dos marcas, cada uno una sola vez   OK')


# ====================================================== 5. la barra de la ronda
print('')
print('5. La barra de la ronda cuenta lo que hay')

chequear('FloorProgression.ScaleInt(perHealth)' in OLEADA,
         'la barra de la ronda no cuenta el peso del piso: en el piso 2 '
         'arrancaria contando menos vida de la que hay y se llenaria antes de '
         'tiempo')
print('   la barra usa el mismo factor que los enemigos   OK')


# ====================================================== 6. el bloqueo del 3
print('')
print('6. Limpiar el piso 2 registra el piso 2')

chequear('private int GameLevelNumber => FloorProgression.Floor;' in PUERTA,
         'el nivel que se registra no sale del piso')
chequear('ChakraProgress.NotifyLevelCleared(GameLevelNumber)' in PUERTA,
         'el aviso de nivel limpiado sigue usando el campo serializado')
chequear('NotifyLevelCleared(gameLevelNumber)' not in PUERTA,
         'quedo una llamada con el campo viejo')

# --- CONTROL B: el campo serializado vale 1 siempre, porque avanzar recarga
# LA MISMA escena.
campo = int(num(PUERTA, r'gameLevelNumber = ([0-9]+)', 'gameLevelNumber'))
chequear(campo == 1,
         'CONTROL B: el campo serializado ya no vale 1, asi que el bloqueo que '
         'se arreglo no existia')

maximo = 0
for piso in range(1, 4):
    # Con el campo: siempre avisa "1" y el maximo nunca sube de 1.
    maximo = max(maximo, campo)
chequear(maximo == 1,
         'CONTROL B: con el campo serializado el piso 3 si llegaba')
print('      con el campo serializado, limpiar tres pisos dejaba el maximo')
print('      en %d: el piso 3 era inalcanzable (control)' % maximo)
print('   ahora se registra el piso de verdad   OK')


# ====================================================== 7. y 8. la bajada
print('')
print('7. Bajar las escaleras pasa de nivel')

chequear('isExitDescent = ExitHole.IsExit(cell);' in HUECO,
         'el hueco de salida ya no se distingue de uno mortal')
bajada = HUECO[HUECO.index('if (isExitDescent)'):]
bajada = bajada[:bajada.index('diedFromFall = true;')]
chequear('exit.Advance();' in bajada,
         'caer por el hueco de salida ya no avanza de nivel')
print('   el hueco del fondo del pasillo llama a `Advance`   OK')

print('')
print('8. El despertar de la Luna ya no es el final')

chequear('FloorProgression.HasNextFloor' in DORMIDO,
         'el despertar sigue terminando el juego siempre')
chequear('DemoEndScreen.Show' in DORMIDO,
         'la pantalla de final se borro en vez de moverse al final de verdad')
print('   mientras quede torre se sigue bajando; en el piso %d aparece el'
      % TORRE)
print('   cartel   OK')


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - el piso 2 te recibe con goblins de espada, cada piso pesa mas')
print('que el anterior, el piso 1 no cambio, y bajar las escaleras lleva al')
print('piso siguiente de verdad')
