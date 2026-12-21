# -*- coding: utf-8 -*-
"""
El dagazo rojo y la muerte dibujada.

EL PEDIDO

  "A la daga hay que darle un efecto mas del feeling de lo rapida que es:
  pensaba en particulas rojas cuadradas saliendo en direccion del dagazo y
  desapareciendo rapido (...) que actualmente pone solo particulas blancas muy
  sin chiste."

  "Player tiene animacion de muerte por sprite que no se aplica (...) Hay que
  aplicar estas animaciones cuando la muerte del player sea normal por un hit
  de un enemigo o por condiciones normales donde no hay otra animacion de por
  medio (por ejemplo muerte por hueco, por electricidad de grieta, etc). Que
  cuando player muera en vez de animar con codigo girando el sprite, que esa
  parte de la animacion se remplace por la animacion en sprite nueva (...) lo
  unico que vamos a reemplazar sera el principio de animacion de muerte."

QUE SE MIDE, Y POR QUE ESO

  1. EL COLOR, EN LOS DOS LADOS. `slashColor` es `[SerializeField]` y la
     escena lo trae serializado: cambiar solo el default del C# no cambia
     NADA en el juego. Se exige rojo en los dos y que coincidan.

  2. QUE SALGAN DISPARADAS. Se simula el abanico: todas dentro del cono
     alrededor de la direccion del golpe, y recorriendo una distancia que se
     vea en la vida que tienen.

  3. QUE NO DEPENDAN DE QUIEN LAS TIRO. La copia que vivia en `PlayerMelee`
     se apagaba con una corrutina SUYA, y al morir el jugador ese componente
     se desactiva: las chispas quedaban congeladas en pantalla.

  4. QUE LA MUERTE NORMAL USE LA HOJA, y solo la normal: el hueco y la
     electricidad de la Grieta conservan la suya.

  5. QUE SE REEMPLACE EL PRINCIPIO Y NADA MAS: sin giro y sin desvanecido en
     el camino nuevo, y con la misma cola (el Gato levantando el cuerpo).

  6. QUE DURE LO MISMO que duraba el giro, medido contra los cuadros REALES
     de la hoja asignada.

  7. QUE ESTEN ASIGNADAS EN LA ESCENA, y cada una en la ranura de SU
     direccion. Sin asignar no se aplica nada —que es el bug reportado— y
     cruzadas, morir de frente muestra la espalda. Los nombres no lo dicen
     (`Wizard_Light_Dissolve` y `Purple_Character_Fall`), asi que la direccion
     se MIDE comparando pixeles contra las hojas de caminar que la escena ya
     tiene asignadas como de frente y de espaldas.

     Medido tambien, y por eso esta rutina puede quedarse en el ultimo cuadro:
     las dos hojas terminan con el cuerpo desplomado en el tercio de abajo
     (de 52 px de alto a 30 o 33) y conservando el 87-89% de sus pixeles. El
     cuerpo NO desaparece, asi que sigue habiendo cadaver para que el Gato
     levante.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Rojo solo en el C#, con la escena todavia en blanco.
  B. Chispas sin velocidad (las de antes).
  C. Un cono de 360 grados: deja de ser "en direccion del dagazo".
  D. Usar la hoja tambien en la muerte por hueco o por Grieta.
  E. Dejar el giro encima de la hoja.
  F. Las dos hojas cruzadas de ranura.
"""
import io
import math
import os
import re
import struct
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.dirname(AQUI)
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')


def leer(nombre):
    return io.open(os.path.join(SRC, nombre), encoding='utf-8').read()


DAGA = leer('PlayerMelee.cs')
FX = leer('ArrowFx.cs')
MUERTE = leer('PlayerDeathHandler.cs')
JUGADOR = leer('PlayerController.cs')
ESCENA = io.open(os.path.join(RAIZ, 'Assets', 'Scenes', 'SampleScene.unity'),
                 encoding='utf-8', errors='replace').read()

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def sin_comentarios(texto):
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    return re.sub(r'//[^\n]*', '', texto)


def numero(fuente, patron, nombre):
    m = re.search(patron, fuente)
    if m is None:
        fallos.append('no se pudo leer ' + nombre)
        return 0.0
    return float(m.group(1))


print("=" * 74)
print("El dagazo rojo y la muerte dibujada")
print("=" * 74)


# ====================================================================
# 1. El color, en los dos lados
# ====================================================================
print("")
print("-" * 74)
print("1. El color")

m = re.search(r'slashColor = new Color\(([\d.]+)f, ([\d.]+)f, ([\d.]+)f\)', DAGA)
chequear(m is not None, "`slashColor` ya no tiene un color por defecto propio")
codigo = tuple(round(float(v), 3) for v in m.groups()) if m else (1.0, 1.0, 1.0)

m = re.search(r'slashColor: \{r: ([\d.]+), g: ([\d.]+), b: ([\d.]+)', ESCENA)
chequear(m is not None, "la escena no serializa `slashColor`")
escena = tuple(round(float(v), 3) for v in m.groups()) if m else (1.0, 1.0, 1.0)

print("   en el C#:     %s" % (codigo,))
print("   en la escena: %s" % (escena,))


def es_rojo(c):
    return c[0] > 0.6 and c[1] < 0.35 and c[2] < 0.35


chequear(es_rojo(escena),
         "CONTROL A: la escena sigue sin rojo (%s). El valor serializado MANDA "
         "sobre el default del C#: cambiar solo el codigo no cambia nada en "
         "el juego" % (escena,))
chequear(es_rojo(codigo),
         "el default del C# no es rojo: la escena y el codigo dirian cosas "
         "distintas")
chequear(all(abs(a - b) < 0.02 for a, b in zip(codigo, escena)),
         "el rojo del C# %s y el de la escena %s no coinciden" % (codigo, escena))

# El blanco de antes tenia que quedar rechazado por la misma prueba.
chequear(not es_rojo((1.0, 1.0, 1.0)),
         "CONTROL A NO FALLO: el blanco de antes tendria que no pasar como rojo")

print("   rojo en los dos y coinciden   OK")


# ====================================================================
# 2. Que salgan disparadas
# ====================================================================
print("")
print("-" * 74)
print("2. El abanico")

VELOCIDAD = numero(DAGA, r'slashParticleSpeed = ([\d.]+)f;', 'slashParticleSpeed')
CONO = numero(DAGA, r'slashParticleConeDegrees = ([\d.]+)f;', 'slashParticleConeDegrees')
TAMANO = numero(ESCENA, r'slashParticleSize: ([\d.]+)', 'slashParticleSize')
BARRIDO = numero(ESCENA, r'slashSweepDuration: ([\d.]+)', 'slashSweepDuration')
MULT = numero(ESCENA, r'slashParticleLifetimeMultiplier: ([\d.]+)', 'multiplicador')
CANTIDAD = numero(ESCENA, r'slashParticleCount: ([\d.]+)', 'slashParticleCount')

VIDA = BARRIDO * MULT

print("   velocidad %.1f u/s, cono %.0f grados, vida %.2f s, %d chispas"
      % (VELOCIDAD, CONO, VIDA, CANTIDAD))


def abanico(aim_deg, cantidad, cono, velocidad, semilla=0):
    """Copia de `SpawnSlashParticle`: angulo al azar dentro del cono y
    velocidad con una variacion del 70 al 115 por ciento."""
    import random
    random.seed(semilla)
    salida = []

    for _ in range(int(cantidad)):
        ang = math.radians(aim_deg) + math.radians(random.uniform(-cono / 2.0, cono / 2.0))
        rapidez = velocidad * random.uniform(0.7, 1.15)
        salida.append((math.degrees(ang), rapidez))

    return salida


for aim in (0.0, 90.0, 180.0, -135.0):
    chispas = abanico(aim, CANTIDAD, CONO, VELOCIDAD)
    desvios = [abs(((a - aim + 180.0) % 360.0) - 180.0) for a, _ in chispas]
    recorridos = [v * VIDA for _, v in chispas]

    print("   apuntando a %7.1f  desvio max %.1f grados  recorre %.2f-%.2f u"
          % (aim, max(desvios), min(recorridos), max(recorridos)))

    chequear(max(desvios) <= CONO / 2.0 + 0.01,
             "hay una chispa fuera del cono: %.1f grados" % max(desvios))
    chequear(min(recorridos) > TAMANO * 2,
             "la chispa mas lenta recorre %.2f u, menos del doble de su "
             "propio tamano (%.2f): no se leeria como que sale disparada"
             % (min(recorridos), TAMANO))
    chequear(max(recorridos) < 1.2,
             "la chispa mas rapida recorre %.2f u, mas de una loseta: a esa "
             "distancia deja de leerse como una chispa del golpe"
             % max(recorridos))

# CONTROL B: las de antes, quietas.
quietas = [0.0 * VIDA for _ in range(int(CANTIDAD))]
print("   CONTROL B (sin velocidad): recorren %.2f u -> tiene que fallar"
      % max(quietas))
chequear(not (max(quietas) > TAMANO * 2),
         "CONTROL B NO FALLO: una chispa quieta tendria que quedar rechazada "
         "por la misma medida")

# CONTROL C: un cono de 360 deja de ser una direccion.
chequear(CONO < 180.0,
         "CONTROL C: el cono es de %.0f grados, o sea un estallido en todas "
         "direcciones — eso ya lo tienen las explosiones, y el pedido dice "
         "\"en direccion del dagazo\"" % CONO)
chequear(CONO > 5.0,
         "el cono es tan cerrado que las chispas salen en fila: se leeria "
         "como un rayo, no como un abanico")

print("   todas dentro del cono y recorriendo lo suyo   OK")


# ====================================================================
# 3. Que no dependan de quien las tiro
# ====================================================================
print("")
print("-" * 74)
print("3. De quien dependen")

CODIGO_DAGA = sin_comentarios(DAGA)

chequear('ArrowFx.Trail(' in CODIGO_DAGA,
         "el dagazo no usa las particulas compartidas")
chequear('FadeAndDestroy' not in CODIGO_DAGA,
         "sigue apagando sus chispas con una corrutina propia: al morir el "
         "jugador este componente se desactiva (ver "
         "`PlayerDeathHandler.HandleDied`) y las chispas quedan congeladas")
chequear('GetSquareSprite' not in CODIGO_DAGA,
         "sigue teniendo su propio sprite cuadrado, copiado del de `ArrowFx`")
chequear('squareSprite' not in CODIGO_DAGA,
         "quedo el campo del sprite copiado sin usar")

# Y la particula compartida se anima sola.
chequear('class ArrowFxParticle' in FX and 'private void Update()' in FX,
         "`ArrowFxParticle` ya no se anima sola: volveria a depender de su "
         "dueno")
chequear('Vector2 drift' in FX,
         "las particulas compartidas no aceptan deriva: no podrian salir "
         "disparadas")

# La Sombra sigue teniendo su version oscura.
chequear('ShadowClone.Darken(slashColor)' in CODIGO_DAGA,
         "la Sombra dejo de oscurecer sus chispas")

print("   las dibuja `ArrowFx` y se animan solas   OK")


# ====================================================================
# 4. Solo la muerte normal usa la hoja
# ====================================================================
print("")
print("-" * 74)
print("4. Que muerte usa la hoja")

CODIGO_MUERTE = sin_comentarios(MUERTE)

# El despacho de `HandleDied`, tal cual.
hueco = CODIGO_MUERTE.find('HoleFallHazard.SourceName')
grieta = CODIGO_MUERTE.find('RiftShock.SourceName')
normal = CODIGO_MUERTE.find('StartCoroutine(DeathEffectRoutine())')

chequear(hueco != -1 and grieta != -1 and normal != -1,
         "el despacho de causas de muerte cambio de forma")
chequear(hueco < normal and grieta < normal,
         "la muerte normal dejo de ser la ULTIMA rama: el hueco o la Grieta "
         "estarian cayendo en ella")

# CONTROL D: la hoja no se toca en las otras dos.
hoyo = re.search(r'if \(health\.LastDamageSourceName == HoleFallHazard\.SourceName\)\s*\{(.*?)\n        \}',
                 CODIGO_MUERTE, re.S)
chequear(hoyo is not None and 'DeathFramesForFacing' not in hoyo.group(1),
         "CONTROL D: la muerte por hueco tambien dibuja la hoja, y el hueco "
         "ya hizo su propia animacion completa")

shock = re.search(r'private IEnumerator ShockDeathRoutine\(.*?\n    \}',
                  CODIGO_MUERTE, re.S)
chequear(shock is not None and 'DeathFramesForFacing' not in shock.group(0),
         "CONTROL D: la muerte por electricidad de Grieta tambien dibuja la "
         "hoja, y esa tiene su propio vuelo y su propio cuerpo tirado")

chequear('DeathFramesForFacing' in CODIGO_MUERTE,
         "la muerte normal no pide los cuadros de la hoja")

print("   solo la normal; el hueco y la Grieta siguen con la suya   OK")


# ====================================================================
# 5. Se reemplaza el principio y nada mas
# ====================================================================
print("")
print("-" * 74)
print("5. Que se reemplaza")

rutina = re.search(r'private IEnumerator DeathEffectRoutine\(\)\s*\{(.*?)\n    \}',
                   CODIGO_MUERTE, re.S)
chequear(rutina is not None, "`DeathEffectRoutine` no existe")

if rutina:
    cuerpo = rutina.group(1)
    camino_hoja = cuerpo.split('float t = 0f;')[0]

    chequear('PlayDeathFrames' in camino_hoja,
             "el camino de la hoja no reproduce los cuadros")
    chequear('transform.rotation' not in camino_hoja,
             "CONTROL E: el camino de la hoja sigue girando el sprite — "
             "girar una animacion de muerte ya dibujada la arruina")
    chequear('deathFadeAlpha' not in camino_hoja,
             "el camino de la hoja sigue despintando el cuerpo")

    # Y la cola, intacta en los dos caminos.
    chequear(cuerpo.count('OpenRetryAfterCenterDeathPresentation') == 2,
             "los dos caminos tendrian que terminar en la misma cola: el "
             "Gato levantando el cuerpo (%d de 2)"
             % cuerpo.count('OpenRetryAfterCenterDeathPresentation'))

    # El respaldo sigue existiendo: hoy las hojas del pack no estan importadas.
    chequear('deathRotationDegrees' in cuerpo,
             "se quito el giro de respaldo: sin hoja asignada no se veria "
             "ninguna muerte")

# El ultimo cuadro se queda puesto.
play = re.search(r'private IEnumerator PlayDeathFrames\(Sprite\[\] frames\)\s*\{(.*?)\n    \}',
                 CODIGO_MUERTE, re.S)
chequear(play is not None, "`PlayDeathFrames` no existe")
if play:
    cuerpo = play.group(1)
    chequear('for (int i = 0' in cuerpo and 'frames.Length' in cuerpo,
             "no pasa la hoja entera")
    chequear('while' not in cuerpo,
             "la hoja se repite en bucle: un cadaver que vuelve al primer "
             "cuadro se lee como que revivio")
    chequear('flipX' in cuerpo,
             "no espeja el perfil: muriendo hacia la izquierda se veria "
             "mirando a la derecha")

print("   la hoja reemplaza el giro y el desvanecido, y la cola sigue   OK")


# ====================================================================
# 6. Que dure lo mismo
# ====================================================================
print("")
print("-" * 74)
print("6. La duracion")

VIEJA = numero(MUERTE, r'deathEffectDuration = ([\d.]+)f;', 'deathEffectDuration')
CUADRO = numero(MUERTE, r'deathFrameDuration = ([\d.]+)f;', 'deathFrameDuration')

# Los cuadros REALES de la hoja asignada, leidos del PNG.
def cuadros_de(ruta):
    with io.open(ruta, 'rb') as f:
        cab = f.read(32)
    ancho, alto = struct.unpack('>II', cab[16:24])
    return (ancho // alto) if alto and ancho % alto == 0 else 0


ARTE = os.path.join(RAIZ, 'Assets', '1 Characters', '3')

# Las DOS que tiene este mago. No hay una de perfil.
HOJAS = {
    'de frente':  'Wizard_Light_Dissolve_sheet.png',
    'de espalda': 'Purple_Character_Fall_sheet.png',
}

for lado, nombre in sorted(HOJAS.items()):
    ruta = os.path.join(ARTE, nombre)
    chequear(os.path.exists(ruta), "falta la hoja %s (%s)" % (lado, nombre))
    if not os.path.exists(ruta):
        continue

    cuadros = cuadros_de(ruta)
    dura = cuadros * CUADRO
    print("   %-10s %-32s %d cuadros x %.2f = %.2f s  (el giro: %.2f)"
          % (lado, nombre, cuadros, CUADRO, dura, VIEJA))

    chequear(cuadros > 0, "la hoja %s no corta en cuadros cuadrados" % lado)
    chequear(abs(dura - VIEJA) <= 0.25,
             "la hoja %s dura %.2f s y el giro duraba %.2f: lo que viene "
             "despues (el Gato levantando el cuerpo) entraria a destiempo"
             % (lado, dura, VIEJA))

print("   las dos entran cuando entraba el giro   OK")


# ====================================================================
# 7. Que este asignada, y el reparto por direccion
# ====================================================================
print("")
print("-" * 74)
print("7. Asignacion y direcciones")

for campo in ('deathDownSheet', 'deathUpSheet', 'deathSideSheet'):
    chequear('private Texture2D %s;' % campo in JUGADOR,
             "falta el campo `%s`" % campo)
    chequear(campo + ':' in ESCENA,
             "`%s` no existe en la escena: sin eso no hay nada que aplicar, "
             "que es el bug reportado" % campo)

asignada = re.search(r'deathDownSheet: \{fileID: (\d+)', ESCENA)
chequear(asignada is not None and asignada.group(1) != '0',
         "`deathDownSheet` quedo sin asignar: la muerte seguiria siendo el "
         "giro por codigo")

# ------------------------------------------------------------------
# Y CADA HOJA EN LA RANURA DE SU DIRECCION, mirando los pixeles.
#
# No alcanza con que esten asignadas: puestas al reves, morir de frente
# muestra la espalda. Como de los nombres no se deduce
# (`Wizard_Light_Dissolve` y `Purple_Character_Fall` no dicen a donde miran),
# se compara el primer cuadro de cada una contra las hojas de CAMINAR que la
# escena ya tiene asignadas como walkDown y walkUp — esas si sabemos a donde
# miran, porque el juego las usa para eso.
# ------------------------------------------------------------------
try:
    from PIL import Image
except ImportError:
    Image = None
    print("   (sin PIL: no se pudo comparar la direccion de las hojas)")

if Image is not None:
    def primer_cuadro(ruta):
        im = Image.open(ruta).convert('RGBA')
        alto = im.size[1]
        return im.crop((0, 0, alto, alto))

    def firma(cuadro):
        d = {}
        for px in cuadro.getdata():
            if px[3] <= 10:
                continue
            k = (px[0] // 32, px[1] // 32, px[2] // 32)
            d[k] = d.get(k, 0) + 1
        return d

    def parecido(a, b):
        comun = sum(min(a.get(k, 0), b.get(k, 0)) for k in set(a) | set(b))
        return comun / float(max(sum(a.values()), sum(b.values()), 1))

    def guid_de(nombre):
        meta = io.open(os.path.join(ARTE, nombre + '.meta'),
                       encoding='utf-8').read()
        return re.search(r'guid: ([0-9a-f]+)', meta).group(1)

    ref_frente = firma(primer_cuadro(os.path.join(ARTE, 'Cloaked_Down_Walk_sheet.png')))
    ref_espalda = firma(primer_cuadro(os.path.join(ARTE, 'Cloaked_Upward_Walk_sheet.png')))

    # Las referencias tienen que distinguirse ENTRE SI, o la medida no mide.
    base = parecido(ref_frente, ref_espalda)
    print("   las dos referencias (caminar de frente / de espalda) se parecen "
          "%.2f entre si" % base)
    chequear(base < 0.75,
             "las dos referencias se parecen demasiado (%.2f): con estas "
             "hojas la comparacion no distingue frente de espalda" % base)

    for ranura, esperado in (('deathDownSheet', 'frente'),
                             ('deathUpSheet', 'espalda')):
        m = re.search(ranura + r': \{fileID: \d+, guid: ([0-9a-f]+)', ESCENA)
        chequear(m is not None, "`%s` no tiene hoja asignada" % ranura)
        if m is None:
            continue

        nombre = None
        for candidata in HOJAS.values():
            if guid_de(candidata) == m.group(1):
                nombre = candidata
                break

        chequear(nombre is not None,
                 "la hoja de `%s` no es ninguna de las dos de muerte" % ranura)
        if nombre is None:
            continue

        f = firma(primer_cuadro(os.path.join(ARTE, nombre)))
        pf, pe = parecido(f, ref_frente), parecido(f, ref_espalda)
        mide = 'frente' if pf > pe else 'espalda'

        print("   %-15s %-32s frente %.2f / espalda %.2f -> %s"
              % (ranura, nombre, pf, pe, mide))

        chequear(mide == esperado,
                 "`%s` tiene la hoja %s, que por sus pixeles mira hacia la %s "
                 "y no hacia el %s: puestas al reves, morir de frente muestra "
                 "la espalda" % (ranura, nombre, mide, esperado))

# De perfil no hay, y queda vacia a proposito.
m = re.search(r'deathSideSheet: \{fileID: (\d+)', ESCENA)
chequear(m is not None and m.group(1) == '0',
         "`deathSideSheet` tiene algo asignado: este personaje no trae hoja "
         "de perfil, asi que si hay una es una de las otras dos repetida")

# El reparto, con el mismo criterio que el resto del arte del jugador.
def hoja_para(dx, dy, tiene_side, tiene_up):
    if abs(dy) < abs(dx):
        elegida = 'side' if tiene_side else None
    else:
        elegida = ('up' if tiene_up else None) if dy > 0 else 'down'
    return elegida or 'down'


print("   con las tres puestas:")
for dx, dy, esperada in [(1, 0, 'side'), (-1, 0, 'side'),
                         (0, 1, 'up'), (0, -1, 'down'),
                         (0.9, 0.2, 'side'), (0.2, 0.9, 'up')]:
    sale = hoja_para(dx, dy, True, True)
    print("      (%+.1f, %+.1f) -> %s" % (dx, dy, sale))
    chequear(sale == esperada,
             "mirando a (%.1f, %.1f) usa la hoja %s y tendria que usar %s"
             % (dx, dy, sale, esperada))

print("   con las dos que hay hoy (no existe la de perfil):")
for dx, dy, esperada in [(1, 0, 'down'), (-1, 0, 'down'),
                         (0, 1, 'up'), (0, -1, 'down')]:
    sale = hoja_para(dx, dy, False, True)
    print("      (%+.1f, %+.1f) -> %s" % (dx, dy, sale))
    chequear(sale == esperada,
             "mirando a (%.1f, %.1f) tendria que usar %s y usa %s"
             % (dx, dy, esperada, sale))

# CONTROL F: las dos cruzadas de ranura. La comprobacion de arriba tiene que
# rechazarlo — y no es hipotetico: asi quedaron asignadas la primera vez.
if Image is not None:
    cruzado_ok = True
    for nombre, esperado in ((HOJAS['de espalda'], 'frente'),
                             (HOJAS['de frente'], 'espalda')):
        f = firma(primer_cuadro(os.path.join(ARTE, nombre)))
        mide = 'frente' if parecido(f, ref_frente) > parecido(f, ref_espalda) else 'espalda'
        if mide != esperado:
            cruzado_ok = False

    print("   CONTROL F (cruzadas): pasaria la prueba = %s -> tiene que ser No"
          % ('Si' if cruzado_ok else 'No'))
    chequear(not cruzado_ok,
             "CONTROL F NO FALLO: con las hojas cruzadas la medida de "
             "direccion tendria que rechazarlas")

# Y el criterio tiene que ser EL MISMO que el del resto del arte.
reparto = re.search(r'public Sprite\[\] DeathFramesForFacing\(Vector2 direction\)\s*\{(.*?)\n    \}',
                    JUGADOR, re.S)
chequear(reparto is not None, "`DeathFramesForFacing` no existe")
if reparto:
    chequear('Mathf.Abs(direction.y) < Mathf.Abs(direction.x)' in reparto.group(1),
             "el reparto por direccion no usa el mismo criterio que el resto "
             "del arte del jugador (ver `DirectionalVisualFrames`)")

# La direccion es la del jugador, no la del golpe.
chequear('playerController.FacingDirection' in CODIGO_MUERTE,
         "la muerte no mira hacia donde estaba mirando el jugador")

print("   asignada, y cada direccion a su hoja   OK")


# ====================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - el dagazo escupe rojo hacia donde va, y la muerte normal la")
print("dibuja la hoja sin tocar lo que viene despues")
