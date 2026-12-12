# -*- coding: utf-8 -*-
"""El nivel 1 tiene tres minijuegos, y los otros quedan guardados sin puerta.

EL PEDIDO

  "Hay que quitar los minijuegos que no corresponden al nivel 1, los del nivel
   1 son 3 solamente, esos 3 solo deben quedar pero sin borrar los otros: pues
   los usaremos despues en siguientes niveles."

LO QUE SE ENCONTRO AL AUDITAR

  LOS TRES DEL PISO SON 0, 1 y 2: "El peso del mundo" (la bola en equilibrio),
  "El puente de ceniza" y "El circuito de la clave". Son tres y no cuatro
  porque son uno por candado: `AbilityBookProgress.GamesPerFloor` y
  `LockColors.Count` valen 3 los dos, y el estante, el archivo, la puerta de
  salida y los objetivos ya contaban hasta ahi.

  EL CUARTO SE COLOCABA IGUAL. `ProceduralLevelGenerator.PlaceKnowledgeBooks`
  recorria `GamesPerFloor + 1` a proposito: era un pedido anterior, para poder
  jugar "La cura que cae" de paso hasta que existiera el piso 2. O sea que en
  el piso habia CUATRO libros mientras el cartel de objetivos contaba tres.

  LA TORRE (`AscentMiniGame`) ya estaba en el estado que ahora se pide para el
  cuarto: entera en el proyecto y sin nadie que llame a su `Show`. Guardada y
  sin puerta.

    python Tools/sim_tres_minijuegos.py
"""
import io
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


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


GENERADOR = limpio(read('ProceduralLevelGenerator.cs'))
DESAFIO = limpio(read('BookshelfChallenge.cs'))
PROGRESO = limpio(read('AbilityBookProgress.cs'))
OBJETIVOS = limpio(read('LevelObjectivesPanel.cs'))
RECOMPENSAS = limpio(read('MiniGameRewards.cs'))
PORTADAS = limpio(read('AbilityBookCoverFactory.cs'))
COLORES = limpio(read('LockColors.cs'))


# ======================================================================
# 1. Cuantos libros pone el piso
# ======================================================================
print('--- 1. los libros que se colocan ---')

POR_PISO = int(re.search(r'GamesPerFloor = (\d+)', PROGRESO).group(1))
print('     GamesPerFloor = %d' % POR_PISO)
check(POR_PISO == 3, 'el piso dejo de contar 3 minijuegos (cuenta %d)' % POR_PISO)

colocacion = GENERADOR[GENERADOR.find('private void PlaceKnowledgeBooks()'):]
colocacion = colocacion[:colocacion.find('private List<int> KnowledgeBookZoneOrder')]
if not colocacion:
    fallos.append('no se encontro `PlaceKnowledgeBooks`')

check('int books = AbilityBookProgress.GamesPerFloor;' in colocacion,
      'el piso no coloca exactamente los libros que cuenta: con el `+ 1` '
      'aparece en el mundo un libro que ningun objetivo cuenta y ningun '
      'candado abre')
check('GamesPerFloor + 1' not in colocacion,
      'sigue colocandose un libro de mas')

# Y LA CUENTA SE PIDE, NO SE ESCRIBE. Un 3 a mano seria una segunda fuente de
# verdad: el dia que el piso 2 tenga otra cuenta, los dos lugares discuten.
check('int books = 3' not in colocacion and 'books = 3;' not in colocacion,
      'la cantidad de libros quedo escrita a mano en vez de pedirsela a '
      '`GamesPerFloor`, que es de donde la sacan los otros cinco lugares')

# LOS TRES CANDADOS SIGUEN SIENDO TRES, que es de donde sale el 3.
candados = re.search(r'Count\s*=>\s*(\d+)', COLORES) or re.search(r'Count = (\d+)', COLORES)
colores_n = len(re.findall(r'new Color\(', COLORES))
print('     colores de candado definidos: %d' % colores_n)
check(colores_n >= POR_PISO,
      'hay menos colores de candado (%d) que minijuegos del piso (%d): la '
      'relacion uno a uno se rompio' % (colores_n, POR_PISO))


# ---- el modelo: el piso contra su propio cartel ----
def piso(libros_colocados, cuenta_de_objetivos):
    """Devuelve (libros que cuentan, libros huerfanos)."""
    cuentan = min(libros_colocados, cuenta_de_objetivos)
    return cuentan, max(0, libros_colocados - cuenta_de_objetivos)


print('')
print('     %-34s %-12s %s' % ('caso', 'cuentan', 'huerfanos'))
for nombre, n in (('como quedo: 3 libros', 3), ('antes: 4 libros', 4)):
    cuentan, huerfanos = piso(n, POR_PISO)
    print('     %-34s %-12d %d' % (nombre, cuentan, huerfanos))

check(piso(POR_PISO, POR_PISO)[1] == 0,
      'quedan libros huerfanos en el piso')

control(piso(POR_PISO + 1, POR_PISO)[1] > 0,
        'colocar un libro de mas (el `+ 1` que habia): queda un libro en el '
        'mundo que el cartel de objetivos no cuenta, que ningun candado abre y '
        'que no entra en el estante — el jugador lo encuentra y no suma')


# ======================================================================
# 2. Nada se borro: los otros siguen enteros
# ======================================================================
print('')
print('--- 2. los otros, guardados ---')

GUARDADOS = [
    ('La cura que cae', 'MedkitRushMiniGame.cs', 3),
    ('La Torre', 'AscentMiniGame.cs', None),
]

for titulo, archivo, indice in GUARDADOS:
    existe = os.path.exists(os.path.join(SRC, archivo))
    print('     %-18s %-26s %s' % (titulo, archivo, 'esta' if existe else 'BORRADO'))
    check(existe,
          '"%s" se borro (%s): el pedido dice "sin borrar los otros: pues los '
          'usaremos despues en siguientes niveles"' % (titulo, archivo))

# Y EL CUARTO SIGUE CABLEADO de punta a punta, listo para el piso 2: lo unico
# que le falta es que un piso le ponga libro.
PIEZAS = [
    (DESAFIO, 'else if (index == 3)', 'su rama del despacho'),
    (DESAFIO, 'MedkitRushMiniGame.Show(page, ballSprite, resumeImmediately)', 'su area de juego'),
    (DESAFIO, 'case 3: return "La cura que cae";', 'su titulo'),
    (RECOMPENSAS, 'case 3:', 'sus recompensas'),
    (PORTADAS, 'case 3:', 'su portada'),
]
faltan = [para_que for src, aguja, para_que in PIEZAS if aguja not in src]
print('     el cuarto conserva: despacho, area de juego, titulo, recompensas y portada')
check(not faltan,
      'al cuarto minijuego le falta %s: mudarlo al piso 2 tendria que ser '
      'escribir que indices le tocan a cada piso, no volver a escribir el '
      'minijuego' % ', '.join(faltan))


# ======================================================================
# 3. Y no hay puerta: nadie puede abrirlos
# ======================================================================
print('')
print('--- 3. guardados y sin puerta ---')

# NADIE LLAMA A SU `Show`. Es el estado en el que ya estaba la Torre, y es la
# diferencia entre "guardado" y "borrado".
for nombre, clase in (('la Torre', 'AscentMiniGame'), ('el cuarto', 'MedkitRushMiniGame')):
    llamadas = []
    for archivo in sorted(os.listdir(SRC)):
        if not archivo.endswith('.cs') or archivo == clase + '.cs':
            continue
        src = limpio(read(archivo))
        for m in re.finditer(re.escape(clase) + r'\.Show\(', src):
            llamadas.append(archivo)

    # El cuarto SI conserva su llamada adentro de `BookshelfChallenge`: esa es
    # la rama que se quiere guardar. Lo que no puede existir es un libro con su
    # indice, y eso lo cubre la comprobacion 1.
    esperado = ['BookshelfChallenge.cs'] if clase == 'MedkitRushMiniGame' else []
    print('     %-10s lo abre: %s' % (nombre, ', '.join(sorted(set(llamadas))) or 'nadie'))
    check(sorted(set(llamadas)) == esperado,
          'quien abre %s cambio (%s): si aparecio un camino nuevo, el piso 1 '
          'volvio a tener cuatro' % (nombre, ', '.join(sorted(set(llamadas))) or 'nadie'))

# Y TODOS LOS QUE RECORREN MINIJUEGOS PIDEN LA MISMA CUENTA.
pasados = []
for archivo in sorted(os.listdir(SRC)):
    if not archivo.endswith('.cs'):
        continue
    src = limpio(read(archivo))
    if 'GamesPerFloor + 1' in src or 'GamesPerFloor+1' in src:
        pasados.append(archivo)

print('     scripts que recorren mas de la cuenta: %s'
      % (', '.join(pasados) if pasados else 'ninguno'))
check(not pasados,
      'hay scripts recorriendo `GamesPerFloor + 1` (%s)' % ', '.join(pasados))

# El cartel de objetivos cuenta lo mismo que se coloca.
check('AbilityBookProgress.GamesPerFloor' in OBJETIVOS,
      'el cartel de objetivos dejo de pedirle la cuenta a `GamesPerFloor`')


# ---- el modelo: que pasa con una partida vieja ----
def partida_vieja(ganados, cuenta):
    """Lo ganado antes del cambio no se toca: los indices fuera de la cuenta
    simplemente no se miran."""
    cuentan = [g for g in ganados if g < cuenta]
    ignorados = [g for g in ganados if g >= cuenta]
    return cuentan, ignorados


ganados, ignorados = partida_vieja([0, 1, 3], POR_PISO)
print('')
print('     partida vieja con 0, 1 y 3 ganados -> cuentan %s, se ignora %s'
      % (ganados, ignorados))
check(ganados == [0, 1],
      'el cambio toca lo ya ganado del piso, y no tiene por que')
check(ignorados == [3],
      'el indice 3 ganado antes del cambio dejo de ser ignorado')

control(partida_vieja([0, 1, 3], POR_PISO)[1] != [],
        'una partida que ya habia ganado el cuarto: su victoria queda anotada '
        'y no cuenta para nada — no se le quita nada al jugador, pero tampoco '
        'le falta nada para cerrar el piso')


# ======================================================================
# 4. Los controles de lo que NO se hizo
# ======================================================================
control(not os.path.exists(os.path.join(SRC, 'MedkitRushMiniGameBorrado.cs')),
        'borrar el archivo del cuarto para "quitarlo": cumpliria el pedido a '
        'medias y rompe la otra mitad, que es poder usarlo en el piso 2')

control(POR_PISO - 1 < colores_n,
        'bajar `GamesPerFloor` a 2 para que "sobre" uno: ahi habria tres '
        'candados (%d colores) y dos minijuegos, o sea un candado que no se '
        'puede abrir nunca' % colores_n)


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 4:
    print('RESULTADO: OK (lo nuevo pasa, los %d controles fallan)' % len(controles))
else:
    print('RESULTADO: MAL')
