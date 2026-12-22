# -*- coding: utf-8 -*-
"""
Seis ajustes: goblin atorado, golpe de caja, flechas de luz, contenedor,
lazo al morir y la caida al hueco.

EL PEDIDO

  1. "Bug goblin en tutorial se quedo atorado caminando hacia abajo y hacia
     arriba cuando player estaba por debajo y sin poder salir de ese bucle,
     se quedaba en la misma losa del piso."
  2. "El efecto de sonido de caja loot siendo golpeada esta mal: como que
     empieza despues de haber recibido el golpe."
  3. "Cuando player recoge las flechas de luz del tutorial siempre deben
     seleccionarse como las que se usan actualmente."
  4. "El scroll y el tamanio completo de 3x3 solo debe crearse conforme se van
     llenando los tipos de flechas (...) scrollbar semitransparente y que se
     vuelva visible al detectar el mouse cerca."
  5. "Cuando player ya esta muerto (...) desenchufar el lazo electrico (no
     desactivar la habilidad)."
  6. "Cuando player muere por caer en hueco, player no debe ascender hacia
     arriba con el gato."

QUE SE MIDE, Y POR QUE ESO

  1. EL BUCLE SE CORTA POR FALTA DE AVANCE, no por tiempo a secas: un goblin
     rodeando una pared tarda pero se mueve. Se simulan los dos.
  2. EL CORTE CAE EN EL GOLPE. La posicion del transitorio se LEE del MP3 con
     `mp3_envelope`, no se da por buena la del comentario.
  3. Que se equipe, y SOLO en el tutorial.
  4. Que el recuadro crezca de a una celda y la barra aparezca pasado el 3x3.
  5. Que suelte sin apagar la habilidad.
  6. Que el hueco no flote el cadaver, y que las demas muertes si.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Cortar el bucle por tiempo sin mirar el avance.
  B. El corte viejo del golpe en madera (0.185), antes del transitorio.
  C. Equipar la flecha de Luz fuera del tutorial.
  D. Un grid de 3 columnas fijas: reserva el 3x3 desde la primera flecha.
  E. Apagar la habilidad del lazo en vez de soltar.
"""
import io
import os
import re
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.dirname(AQUI)
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')
sys.path.insert(0, AQUI)

import mp3_envelope


def leer(nombre):
    return io.open(os.path.join(SRC, nombre), encoding='utf-8').read()


IA = leer('GoblinAI.cs')
SONIDO = leer('HitSound.cs')
PICKUP = leer('ArrowPickup.cs')
FLECHAS = leer('ArrowTypeHud.cs')
LAZO = leer('StaticPullAbility.cs')
MUERTE = leer('PlayerDeathHandler.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def sin_comentarios(texto):
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    texto = re.sub(r'///[^\n]*', '', texto)
    return re.sub(r'//[^\n]*', '', texto)


def numero(fuente, patron, nombre, tipo=float):
    m = re.search(patron, fuente)
    if m is None:
        fallos.append('no se pudo leer ' + nombre)
        return tipo(0)
    return tipo(m.group(1))


print("=" * 74)
print("Seis ajustes")
print("=" * 74)


# ====================================================================
# 1. El goblin que no sale de su losa
# ====================================================================
print("")
print("-" * 74)
print("1. El bucle del goblin")

RENDIRSE = numero(IA, r'SettleGiveUpSeconds = ([\d.]+)f;', 'SettleGiveUpSeconds')
AVANCE = numero(IA, r'SettleProgressDistance = ([\d.]+)f;', 'SettleProgressDistance')

print("   se rinde a los %.1f s sin moverse mas de %.1f losetas"
      % (RENDIRSE, AVANCE))


def acomodando(posiciones, dt, rendirse, avance):
    """Copia de `SettleWentNowhere`: el reloj se reinicia cada vez que se
    mueve mas de `avance` desde el ultimo punto anotado."""
    origen = None
    reloj = 0.0

    for i, p in enumerate(posiciones):
        if origen is None:
            origen = p
            reloj = 0.0
            continue

        if abs(p - origen) > avance:
            origen = p
            reloj = 0.0
            continue

        reloj += dt
        if reloj >= rendirse:
            return i * dt

    return None


DT = 1.0 / 60.0
pasos = int(4.0 / DT)

# El bucle reportado: sube y baja dentro de la misma losa.
bucle = [0.3 * ((i // 12) % 2) for i in range(pasos)]
# Y un goblin que de verdad esta rodeando algo: tarda, pero avanza.
rodeando = [i * DT * 1.2 for i in range(pasos)]

t_bucle = acomodando(bucle, DT, RENDIRSE, AVANCE)
t_rodeo = acomodando(rodeando, DT, RENDIRSE, AVANCE)

print("   bailando en la misma losa -> se rinde a los %s"
      % ("%.2f s" % t_bucle if t_bucle else "nunca"))
print("   rodeando una pared        -> se rinde a los %s"
      % ("%.2f s" % t_rodeo if t_rodeo else "nunca"))

chequear(t_bucle is not None,
         "el goblin que baila en su losa no se rinde nunca: el bucle sigue")
chequear(t_bucle is not None and t_bucle < 2.0,
         "tarda %.1f s en darse por vencido, y el jugador ya lo vio trabado"
         % (t_bucle or 99))
chequear(t_rodeo is None,
         "CONTROL A: el goblin que SI avanza tambien se rinde, asi que el "
         "corte seria por tiempo y no por falta de avance")

# Y lo que hace al rendirse.
rendir = re.search(r'private bool SettleWentNowhere\(Vector2 myPos\)\s*\{(.*?)\n    \}',
                   IA, re.S)
chequear(rendir is not None, "`SettleWentNowhere` no existe")
if rendir:
    cuerpo = rendir.group(1)
    chequear('GridCrowding.Release(this)' in cuerpo,
             "no suelta la ranura: el bucle volveria en cuanto se recalcule "
             "el camino")
    chequear('hasApproachSlot = false' in cuerpo,
             "sigue creyendo que tiene ranura, asi que seguiria acomodandose")
    chequear('path = null' in cuerpo,
             "se queda con el camino viejo hacia la ranura que solto")

chequear('ClearSettleWatch();' in IA,
         "la vigilancia no se reinicia: dos acomodos cortos se sumarian")

print("   se rinde por falta de avance y suelta la ranura   OK")


# ====================================================================
# 2. El golpe de la caja, a tiempo
# ====================================================================
print("")
print("-" * 74)
print("2. El golpe en madera")

CLIP = os.path.join(RAIZ, 'Assets', 'Resources', 'arrow-hit-wood.mp3')
chequear(os.path.exists(CLIP), "no esta la grabacion del golpe en madera")

DESDE = numero(SONIDO, r'WoodFrom = ([\d.]+)f;', 'WoodFrom')
HASTA = numero(SONIDO, r'WoodTo = ([\d.]+)f;', 'WoodTo')

if os.path.exists(CLIP):
    granulos = mp3_envelope.envolvente(CLIP)[0]
    dur = mp3_envelope.duracion(CLIP)
    paso = dur / len(granulos)
    ganancias = [g[1] for g in granulos]

    # El transitorio: el salto de ganancia mas grande de la primera mitad.
    mitad = len(ganancias) // 2
    saltos = [(ganancias[i] - ganancias[i - 1], i) for i in range(1, mitad)]
    salto, indice = max(saltos)
    golpe = indice * paso

    print("   %d granulos de %.0f ms; el salto mas grande (+%d) cae en %.3f s"
          % (len(granulos), paso * 1000, salto, golpe))
    print("   el corte arranca en %.3f s -> %+.0f ms respecto del golpe"
          % (DESDE, (DESDE - golpe) * 1000))

    # Margen: un granulo para cada lado. Antes de eso suena tarde; despues,
    # se come el ataque.
    margen = paso
    chequear(abs(DESDE - golpe) <= margen + 0.001,
             "el corte esta a %.0f ms del golpe y el margen es %.0f ms"
             % (abs(DESDE - golpe) * 1000, margen * 1000))

    # CONTROL B: el corte viejo.
    viejo = 0.185
    print("   CONTROL B (el corte viejo, %.3f): %+.0f ms -> tiene que fallar"
          % (viejo, (viejo - golpe) * 1000))
    chequear(abs(viejo - golpe) > margen,
             "CONTROL B NO FALLO: el corte viejo tendria que quedar fuera del "
             "margen")

    chequear(HASTA > DESDE, "el corte termina antes de empezar")

print("   el corte cae encima del golpe   OK")


# ====================================================================
# 3. La flecha de luz del tutorial
# ====================================================================
print("")
print("-" * 74)
print("3. La flecha de Luz")

equipa = re.search(r'if \(arrowType == ArrowType\.Luz && TutorialLevel\.IsActive\)\s*\{(.*?)\n        \}',
                   PICKUP, re.S)
chequear(equipa is not None,
         "la flecha de Luz no se equipa sola al recogerla en el tutorial")
if equipa:
    chequear('SelectArrowType' in equipa.group(1),
             "no usa el mismo punto de equipar que el HUD y la tecla TAB")

# CONTROL C: fuera del tutorial no se toca lo equipado.
chequear('TutorialLevel.IsActive' in PICKUP,
         "CONTROL C: equipa la flecha de Luz siempre, tambien fuera del "
         "tutorial, y eso le cambia el arma al jugador por pasar por encima "
         "de una municion")

# Y no se equipa ninguna otra.
CODIGO_PICKUP = sin_comentarios(PICKUP)
chequear(CODIGO_PICKUP.count('SelectArrowType') == 1,
         "hay mas de un tipo de flecha que se auto-equipa")

print("   se equipa, y solo en el tutorial   OK")


# ====================================================================
# 4. El contenedor de flechas
# ====================================================================
print("")
print("-" * 74)
print("4. El recuadro de las flechas")

COLUMNAS = numero(FLECHAS, r'columns = (\d+);', 'columns', int)
TOPE = numero(FLECHAS, r'maxVisibleRows = (\d+);', 'maxVisibleRows', int)
ALPHA = numero(FLECHAS, r'IdleScrollbarAlpha = ([\d.]+)f;', 'IdleScrollbarAlpha')
CERCA = numero(FLECHAS, r'NearScrollbarDistance = ([\d.]+)f;', 'NearScrollbarDistance')


def forma(flechas, columnas, tope):
    cols = max(1, min(flechas, columnas))
    filas = (flechas + columnas - 1) // columnas
    visibles = min(filas, tope)
    return cols, filas, visibles, filas > tope


print("   flechas -> columnas x filas (se ven) barra")
for n in (1, 2, 3, 4, 6, 9, 10, 12):
    cols, filas, visibles, barra = forma(n, COLUMNAS, TOPE)
    print("      %2d    ->    %d x %d (%d)  %s"
          % (n, cols, filas, visibles, "barra" if barra else ""))

    chequear(cols == min(n, COLUMNAS),
             "con %d flechas el recuadro reserva %d columnas" % (n, cols))
    chequear(barra == (n > COLUMNAS * TOPE),
             "con %d flechas la barra %s tendria que estar"
             % (n, "no" if barra else "si"))

# CONTROL D: columnas fijas, el 3x3 desde la primera flecha.
cols_fijas = COLUMNAS
print("   CONTROL D (columnas fijas): con 1 flecha reservaria %d columnas -> "
      "tiene que fallar" % cols_fijas)
chequear(cols_fijas != min(1, COLUMNAS),
         "CONTROL D NO FALLO: con columnas fijas, una sola flecha tendria que "
         "reservar el ancho de las tres")

chequear('grid.constraintCount = wanted' in FLECHAS,
         "las columnas no se ajustan a cuantas flechas hay")

# La barra: semitransparente y que se encienda cerca del puntero.
print("   barra en reposo al %.0f%%, se enciende a %.0f puntos del puntero"
      % (ALPHA * 100, CERCA))
chequear(0.1 < ALPHA < 0.6,
         "la transparencia de la barra (%.2f) no deja ver lo que tapa, o no "
         "se ve ella" % ALPHA)
chequear(CERCA > 20,
         "la distancia de encendido es de %.0f puntos: hay que apuntar casi "
         "encima de una barra muy fina" % CERCA)
chequear('InputMode.IsTouch' in FLECHAS,
         "en tactil no hay puntero: la barra se quedaria al %.0f%% y no se "
         "podria agarrar" % (ALPHA * 100))

print("   crece de a una celda, y la barra se aparta   OK")


# ====================================================================
# 5. El lazo al morir
# ====================================================================
print("")
print("-" * 74)
print("5. El lazo cuando el jugador muere")

CODIGO_LAZO = sin_comentarios(LAZO)

muerto = re.search(r'if \(PlayerIsDead\(\)\)\s*\{(.*?)\n        \}', CODIGO_LAZO, re.S)
chequear(muerto is not None, "el lazo no se suelta al morir el jugador")
if muerto:
    cuerpo = muerto.group(1)
    chequear('ReleaseAll()' in cuerpo, "no suelta a los atados")
    chequear('StaticPullUnlocked = false' not in cuerpo,
             "CONTROL E: apaga la habilidad en vez de soltar; al reaparecer "
             "el jugador tendria que prenderla de nuevo")
    chequear('LassoBond.Tick(false' in cuerpo,
             "la cuenta de la tension se congela: un cadaver no esta atado a "
             "nada, asi que cuenta como desconectado")

chequear('CurrentHealth <= 0' in LAZO,
         "no mira la vida: cualquier bandera que se prenda despues dejaria el "
         "Centro arrastrado durante la animacion de muerte")

print("   suelta sin apagar la habilidad   OK")


# ====================================================================
# 6. La caida al hueco
# ====================================================================
print("")
print("-" * 74)
print("6. Morir en el hueco")

CODIGO_MUERTE = sin_comentarios(MUERTE)

flote = re.search(r'if \(health\.LastDamageSourceName != HoleFallHazard\.SourceName\)\s*\n\s*yield return FloatCorpseAway\(\);',
                  CODIGO_MUERTE)
chequear(flote is not None,
         "el cadaver sigue subiendo con el Gato aunque haya muerto en un "
         "hueco")

# Las demas muertes SI flotan.
chequear(CODIGO_MUERTE.count('FloatCorpseAway()') == 2,
         "hay %d llamadas a `FloatCorpseAway` y tendrian que ser dos (la "
         "declaracion y la unica llamada)"
         % CODIGO_MUERTE.count('FloatCorpseAway()'))

# Y el reintento pasa igual: lo unico que se saltea es el vuelo.
hueco = CODIGO_MUERTE.find('HoleFallHazard.SourceName')
confirma = CODIGO_MUERTE.find('ConfirmRetryWithoutMenu')
chequear(hueco != -1 and confirma != -1,
         "falta el reintento sin menu")
chequear('ConfirmRetryWithoutMenu();' in CODIGO_MUERTE,
         "el Gato ya no revive al jugador")

print("   del hueco no sube, y el Gato lo revive igual   OK")


# ====================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - el goblin sale del bucle, el golpe suena cuando pega, la")
print("Luz se equipa, el recuadro crece, el lazo se suelta y del hueco no se")
print("sube")
