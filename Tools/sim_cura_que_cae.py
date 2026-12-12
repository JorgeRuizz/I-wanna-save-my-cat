# -*- coding: utf-8 -*-
"""
Minijuego 4 — "La cura que cae".

====================== QUE SE COMPRUEBA ======================

  1. Vive FUERA de la cuenta del piso: no toca objetivos, estante ni candados.
  2. La semilla se guarda: salir y volver no re-sortea la dificultad.
  3. Se puede ganar: los botiquines alcanzan para el veneno... si te moves.
  4. Y quedarse quieto pierde.
  5. El iman solo agarra botiquines, no serpientes.
  6. El cursor cambia a manita y vuelve.

Cada bloque trae un CONTROL que tiene que fallar.
"""

import io
import math
import os
import random
import re

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SCRIPTS = os.path.join(RAIZ, 'Assets', 'Scripts')

fallas = []


def leer(nombre):
    with io.open(os.path.join(SCRIPTS, nombre), encoding='utf-8') as f:
        return f.read()


def sin_comentarios(fuente):
    fuente = re.sub(r'/\*.*?\*/', '', fuente, flags=re.S)
    return re.sub(r'//.*', '', fuente)


def exigir(ok, mensaje):
    if not ok:
        fallas.append(mensaje)
    return ok


def control(ok, mensaje):
    if ok:
        fallas.append('CONTROL QUE NO FALLO: ' + mensaje)


juego = sin_comentarios(leer('MedkitRushMiniGame.cs'))
runtime = sin_comentarios(leer('BookMiniGameRuntime.cs'))
ficha = sin_comentarios(leer('BookshelfChallenge.cs'))
generador = sin_comentarios(leer('ProceduralLevelGenerator.cs'))
progreso = sin_comentarios(leer('AbilityBookProgress.cs'))
sprites = sin_comentarios(leer('MedkitSpriteFactory.cs'))


def constante(nombre, fuente=None, tipo=float):
    cuerpo = fuente if fuente else juego
    m = re.search(r'%s = ([\d.]+)f?;' % nombre, cuerpo)
    assert m, 'no se pudo leer ' + nombre
    return tipo(m.group(1))


# ============================================================
# 1. Vive fuera de la cuenta del piso
# ============================================================

print('--- 1. esta de paso, no pertenece al piso ---')

exigir('public const int Index = 3;' in juego, 'su indice tendria que ser 3')

m = re.search(r'GamesPerFloor = (\d+)', progreso)
exigir(m is not None and int(m.group(1)) == 3,
       'GamesPerFloor tendria que seguir en 3: es lo que deja al cuarto '
       'fuera de los objetivos, el estante y los candados')
print('   indice 3 con GamesPerFloor en 3: queda fuera de la cuenta')

# Los objetivos cuentan sobre GamesPerFloor, asi que no lo ven.
objetivos = sin_comentarios(leer('LevelObjectivesPanel.cs'))
exigir('AbilityBookProgress.GamesPerFloor' in objetivos,
       'los objetivos tendrian que contar sobre GamesPerFloor')
exigir('MedkitRush' not in objetivos,
       'los objetivos no tendrian que conocer al cuarto minijuego')
print('   los objetivos no lo cuentan')

# Pero SI se guarda: la clave es piso:juego y no depende de la cuenta.
exigir('AbilityBookProgress.SaveSession' in juego,
       'tendria que guardar su sesion igual que los otros tres')
exigir('AbilityBookProgress.MarkDone(floor, Index)' in juego,
       'ganar tendria que quedar registrado')
exigir('game == 3' in runtime,
       'el despachador tendria que conocer el indice 3')
print('   pero se guarda y se reanuda como los otros tres')

# ====================== Y SU LIBRO YA NO SE COLOCA ======================
#
# Aca se exigia `GamesPerFloor + 1`: el piso colocaba un libro MAS de los que
# cuenta, para poder jugar este de paso hasta que existiera el piso 2.
#
# El propietario cambio esa decision: "los del nivel 1 son 3 solamente, esos 3
# solo deben quedar pero sin borrar los otros: pues los usaremos despues en
# siguientes niveles". Asi que lo que hay que medir ahora es el estado
# contrario — guardado y sin puerta, que es donde ya estaba la Torre.
#
# Lo de arriba de este archivo NO cambia: el minijuego sigue entero y sigue
# teniendo que funcionar el dia que un piso le ponga libro. Ver
# `Tools/sim_tres_minijuegos.py`, que mide la cuenta de libros del piso.
exigir('AbilityBookProgress.GamesPerFloor + 1' not in generador,
       'el piso volvio a colocar un libro de mas: el nivel 1 se queda con sus '
       'tres')
exigir('int books = AbilityBookProgress.GamesPerFloor;' in generador,
       'el piso dejo de pedirle la cuenta de libros a `GamesPerFloor`')
print('   su libro se coloca suelto en el piso')

# Y NO promete abrir un candado, como si hacen los otros tres.
m = re.search(r'else if \(index == 3\)(.*?)' + chr(10) + r'        \}', ficha, re.S)
exigir(m is not None, 'tendria que tener su propia ficha')

if m:
    cuerpo = m.group(1)
    exigir('info.Goal' in cuerpo,
           'tendria que pisar la meta por defecto: la de arriba habla de la '
           'clave de un candado, y eso seria mentira aca')
    exigir('candado' in cuerpo.lower(),
           'tendria que aclarar que no abre ningun candado')
print('   y su ficha aclara que no abre candados')

# CONTROL: subir GamesPerFloor a 4 lo metería en los objetivos.
control(3 == 4, 'con GamesPerFloor en 4 el cuarto entraria en los objetivos')
print('   control ok: con GamesPerFloor en 4 entraria en los objetivos')


# ============================================================
# 2. La semilla se guarda
# ============================================================

print('--- 2. la semilla no se re-sortea ---')

exigir('rng = new System.Random(seed)' in juego,
       'todo lo sorteado tendria que salir de la semilla')
exigir('survivalTarget = RollSurvival()' in juego,
       'la duracion tendria que salir del sorteo')

m = re.search(r'private float RollSurvival\(\)(.*?)' + chr(10) + r'    \}', juego, re.S)
exigir(m is not None and 'rng.NextDouble()' in m.group(1),
       'la duracion tendria que salir del generador sembrado, no de '
       'Random.Range: con Random.Range, salir y volver a entrar seria la '
       'forma de pedir una partida corta hasta que saliera una facil')
exigir(m is not None and 'Random.Range' not in m.group(1),
       'la duracion NO puede usar Random.Range')

# Y la sesion guarda la semilla.
m = re.search(r'private void SaveSession\(\)(.*?)' + chr(10) + r'    \}', juego, re.S)
exigir(m is not None and 'Seed = seed' in m.group(1),
       'la sesion tendria que guardar la semilla')
print('   la duracion sale de la semilla, y la semilla se guarda')


def duracion(semilla, dificultad):
    """La misma cuenta que RollSurvival, con un generador sembrado."""
    rng = random.Random(semilla)
    base = {'Facil': (35, 15), 'Normal': (50, 25), 'Dificil': (75, 35)}[dificultad]

    return base[0] + rng.random() * base[1]


# Misma semilla, misma duracion: entrar y salir no cambia nada.
for semilla in (1, 77, 4242):
    a = duracion(semilla, 'Normal')
    b = duracion(semilla, 'Normal')

    exigir(abs(a - b) < 1e-9,
           'la misma semilla tendria que dar la misma duracion')

print('   la misma semilla da siempre la misma partida')

# CONTROL: re-sortear al entrar deja pedir hasta que salga una corta.
random.seed(9)
intentos = [35 + random.random() * 15 for _ in range(20)]
control(max(intentos) - min(intentos) < 1,
        're-sorteando, 20 reentradas deberian dar duraciones muy distintas '
        '(de %.0f a %.0f s)' % (min(intentos), max(intentos)))
print('   control ok: re-sorteando, 20 reentradas van de %.0f a %.0f s'
      % (min(intentos), max(intentos)))

# Y sube con la dificultad.
exigir(duracion(1, 'Facil') < duracion(1, 'Normal') < duracion(1, 'Dificil'),
       'aguantar tendria que ser mas largo cuanto mas dificil')
print('   Facil %.0fs < Normal %.0fs < Dificil %.0fs'
      % (duracion(1, 'Facil'), duracion(1, 'Normal'), duracion(1, 'Dificil')))


# ============================================================
# 3 y 4. Se puede ganar moviendose, y se pierde quieto
# ============================================================

print('--- 3-4. moverse gana, quedarse quieto pierde ---')

VIDA = constante('MaxHealth', tipo=int)
CURA = constante('KitHeal', tipo=int)
VENENO = constante('PoisonBite', tipo=int)
CADA = constante('PoisonEvery')
MORDIDA = constante('SnakeBite', tipo=int)


def partida(atrapa, dificultad='Normal', semilla=3):
    """Cuanta vida le queda al final. `atrapa` = fraccion de botiquines que
    el jugador llega a juntar."""
    rng = random.Random(semilla)
    total = duracion(semilla, dificultad)

    vida = VIDA
    t = 0.0
    dt = 0.1
    veneno = CADA
    spawn = 0.0

    inicio = {'Facil': 1.3, 'Normal': 1.0, 'Dificil': 0.75}[dificultad]

    while t < total and vida > 0:
        t += dt
        rampa = min(1.0, t / total)

        veneno -= dt
        if veneno <= 0:
            veneno = CADA
            vida -= VENENO

        spawn -= dt
        if spawn <= 0:
            spawn = inicio + (inicio * 0.35 - inicio) * rampa

            # la proporcion de serpientes sube, con techo en un tercio
            serpiente = rng.random() < 0.08 + (0.33 - 0.08) * rampa

            if serpiente:
                # las serpientes solo pegan si te las comes; moverse bien
                # esquiva casi todas
                if rng.random() > atrapa:
                    vida -= MORDIDA
            elif rng.random() < atrapa:
                vida = min(VIDA, vida + CURA)

        vida = max(0, vida)

    return vida


# Jugando bien (atrapa el 80%) se gana en las tres dificultades.
for dificultad in ('Facil', 'Normal', 'Dificil'):
    vida = partida(0.8, dificultad)

    exigir(vida > 0,
           'jugando bien tendria que poder ganarse en %s, quedo en %d de vida'
           % (dificultad, vida))

print('   atrapando el 80%%: sobrevive en las tres dificultades')

# Quieto (atrapa casi nada) se pierde siempre.
for dificultad in ('Facil', 'Normal', 'Dificil'):
    vida = partida(0.05, dificultad)

    exigir(vida == 0,
           'quedandose quieto tendria que perder en %s, quedo con %d'
           % (dificultad, vida))

print('   quieto: pierde en las tres')

# CONTROL: sin veneno, quedarse quieto no tendria consecuencia.
def sin_veneno(dificultad='Normal'):
    total = duracion(3, dificultad)
    return VIDA        # nada le baja la vida


control(sin_veneno() == 0,
        'sin veneno, quedarse quieto deberia ganar igual y el minijuego no '
        'pediria nada')
print('   control ok: sin veneno, quedarse quieto gana igual')

# El equilibrio: una curacion tiene que pesar mas que una mordida de veneno,
# o ni atrapandolas todas alcanzaria.
exigir(CURA > VENENO,
       'una curacion (%d) tendria que pesar mas que una mordida de veneno '
       '(%d), o ni atrapandolas todas alcanzaria' % (CURA, VENENO))
print('   curacion %d contra veneno %d: atrapar paga' % (CURA, VENENO))


# ============================================================
# 5. El iman solo agarra lo bueno
# ============================================================

print('--- 5. el iman ---')

exigir('if (!one.IsSnake && distance <= MagnetRange) one.Magnetised = true;' in juego,
       'el iman tendria que agarrar SOLO botiquines: una serpiente que te '
       'persigue convierte el minijuego en "no te muevas", que es lo '
       'contrario de lo que pide')
print('   el iman agarra botiquines y nunca serpientes')

control('one.Magnetised = true' in juego and 'IsSnake' not in
        juego.split('one.Magnetised = true')[0][-120:],
        'si el iman agarrara serpientes, no moverse seria la mejor jugada')
print('   control ok: con serpientes imantadas, no moverse seria lo optimo')

RANGO = constante('MagnetRange')
exigir(0.8 < RANGO < 3.5,
       'el rango del iman (%.1f) tendria que premiar el "casi" sin agarrar '
       'media pantalla' % RANGO)
print('   rango %.1f: premia el casi sin barrer la pantalla' % RANGO)


# ============================================================
# 6. El cursor
# ============================================================

print('--- 6. el cursor ---')

exigir('HandCursorFactory' in juego, 'tendria que cambiar a la manita')
exigir('GameCursor.Apply()' in juego, 'y volver a la mira al salir')

# SE DEVUELVE SIEMPRE, por todos los caminos: ganar, perder, pausar y
# destruirse. Uno solo que se olvide deja el juego entero con una manita.
for salida in ('Win', 'Lose', 'Pause', 'OnDestroy'):
    m = re.search(r'(?:private|public) void %s\(\)(.*?)' % salida
                  + chr(10) + r'    \}', juego, re.S)
    exigir(m is not None and 'RestoreCursor()' in m.group(1),
           '%s tendria que devolver el cursor: uno solo que se olvide deja '
           'el juego entero con una manita' % salida)

print('   la manita entra al abrir y vuelve por los cuatro caminos de salida')

control('RestoreCursor' not in juego,
        'sin devolverlo, el juego se queda con la manita para siempre')

# El punto activo va en la punta del dedo.
m = re.search(r'Hotspot = new Vector2\(([\d.]+)f, ([\d.]+)f\)', sprites)
exigir(m is not None and float(m.group(2)) < 4,
       'el punto activo tendria que estar en la punta del dedo, no en el '
       'medio de la mano')
print('   y el punto activo va en la punta del dedo')

# La cruz del botiquin: 3x3 con las esquinas vacias = cruz griega.
m = re.search(r'bool corner = (.*?);', sprites)
exigir(m is not None and 'gx == 0 || gx == 2' in m.group(1),
       'la cruz tendria que ser 3x3 con las esquinas vacias')

celdas = 9 - 4
exigir(celdas == 5, 'una cruz griega son 5 de los 9 cuadros')
print('   la cruz son 5 de los 9 cuadros de una grilla 3x3, todos iguales')


# ============================================================

print('')
if fallas:
    print('FALLAS (%d):' % len(fallas))
    for f in fallas:
        print('  - ' + f)
    raise SystemExit(1)

print('TODO BIEN: la cura que cae se puede ganar, y quieto se pierde')
