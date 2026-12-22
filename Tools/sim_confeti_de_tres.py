# -*- coding: utf-8 -*-
"""El confeti de celebracion: un tercio flores, un tercio gatos, un tercio
corazones con ala.

EL PEDIDO

  "En la animacion de explosion de flores de loto, vamos a poner que el 33% de
  los confettis sean flores de loto, otro 33% los gatos confettis que ya
  tenemos y un 3er tipo de icono que sea este que te comparto, adaptado al
  estilo confetti de colores (el corazon seria el que cambia de color, el ala
  blanca no), y este ultimo confetti que sea el puro corazon y el ala, no la
  bola morada de fondo."

QUE SE MIDE

  1. Que el reparto sea EXACTO y no un promedio.
  2. Que el ala salga blanca y el corazon teñido, sobre la misma particula.
  3. Que el ala no pueda despegarse del corazon.
  4. Que las cuatro formas vivan en un atlas sin mezclarse entre casillas.
  5. Que los dibujos que el atlas copia se puedan leer.
  6. Que el ala cruce el corazon: ni al lado, ni tapandolo.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. El reparto sorteado en vez de por turnos: una explosion concreta se va
     lejos del tercio.
  B. El ala teñida como el corazon: deja de ser blanca.
  C. Un ala dibujada al costado: no cruza nada.

Correr: python Tools/sim_confeti_de_tres.py
"""

import io
import os
import random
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


def sin_comentarios(texto):
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    return re.sub(r'//[^\r\n]*', '', texto)


CONFETI = leer('Assets/Scripts/EggConfetti.cs')
ALA = leer('Assets/Scripts/HeartWingSpriteFactory.cs')
LOTO = leer('Assets/Scripts/LotusSpriteFactory.cs')
GATO = leer('Assets/Scripts/CatSpriteFactory.cs')
CODIGO = sin_comentarios(CONFETI)

print('=' * 74)
print('EL CONFETI DE TRES FORMAS')
print('=' * 74)


# ====================================================== 1. el reparto
print('')
print('1. Un tercio de cada forma')

m = re.search(r'Count = (\d+)', CODIGO)
CANTIDAD = int(m.group(1)) if m else 0
chequear(CANTIDAD > 0, 'no se encontro cuantas particulas tiene la explosion')

por_turnos = [0, 0, 0]
for i in range(CANTIDAD):
    por_turnos[i % 3] += 1

print('   la explosion tiene %d particulas' % CANTIDAD)
print('   por turnos: %d gatos, %d flores, %d corazones'
      % (por_turnos[0], por_turnos[1], por_turnos[2]))

chequear(max(por_turnos) - min(por_turnos) <= 1,
         'el reparto por turnos no es parejo: %s' % por_turnos)
chequear('kind[i] = mixed ? i % 3 : KindCat;' in CODIGO,
         'la forma de cada particula no se reparte por turnos')

# --- CONTROL A: sorteando, el tercio es solo el promedio.
random.seed(7)
peor = 0
for _ in range(400):
    cuenta = [0, 0, 0]
    for i in range(CANTIDAD):
        cuenta[random.randrange(3)] += 1
    peor = max(peor, max(cuenta) - min(cuenta))

chequear(peor >= 10,
         'CONTROL A: sorteando la forma, alguna explosion tendria que salir '
         'claramente despareja y la peor difirio en %d' % peor)
print('   CONTROL A: sorteandola, la peor de 400 explosiones queda %d'
      % peor)
print('   particulas desbalanceada —uno de cada tres es solo el promedio—')


# ====================================================== 2. los dos colores
print('')
print('2. El ala blanca sobre el corazon de color')

chequear('Color white = Color.white;' in CODIGO
         and 'colors[v + 4] = colors[v + 5] = colors[v + 6] = colors[v + 7] = white;'
         in CODIGO,
         'el ala no se pinta de blanco')
chequear('Color c = tint[i];' in CODIGO,
         'el corazon no se pinta con el color de la particula')

# --- CONTROL B: si el ala tomara el tinte, no habria dos colores.
alas_tenidas = re.search(
    r'colors\[v \+ 4\][^;]*=\s*c;', CODIGO)
chequear(alas_tenidas is None,
         'CONTROL B: el ala esta tomando el tinte de la particula')

# Y el alfa es el mismo en los dos, para que se apaguen juntos.
chequear('white.a = alpha;' in CODIGO,
         'el ala no se apaga con el mismo alfa que el corazon: quedaria '
         'flotando sola mientras el corazon se desvanece')
print('   corazon con el color de la particula, ala blanca, mismo alfa   OK')


# ====================================================== 3. no se despega
print('')
print('3. El ala no puede despegarse')

for i in range(4):
    chequear('vertices[v + %d] = vertices[v%s];'
             % (4 + i, '' if i == 0 else ' + %d' % i) in CODIGO,
             'el vertice %d del ala no copia al del corazon: podrian '
             'separarse' % i)
print('   los cuatro vertices del ala son los del corazon   OK')


# ====================================================== 4. el atlas
print('')
print('4. Las cuatro formas en una textura')

chequear('FilterMode.Point' in CODIGO,
         'el atlas usa filtrado suave: cada particula saldria con un fantasma '
         'de la forma vecina')

esquinas = re.findall(r'new Vector2\((0f|0\.5f), (0f|0\.5f)\)', CODIGO)
chequear(len(set(esquinas)) >= 3,
         'las formas no estan en casillas distintas del atlas: %s' % esquinas)

# Cada casilla ocupa la mitad del atlas en cada eje.
chequear('new Vector2(0.5f, 0.5f)' in CODIGO and 'Cell * 2' in CODIGO,
         'el atlas no es de dos por dos casillas')
print('   dos por dos casillas, en punto, una esquina por forma   OK')


# ====================================================== 5. se pueden leer
print('')
print('5. Los dibujos que el atlas copia se pueden leer')

for nombre, fuente in (('HeartWingSpriteFactory', ALA),
                       ('LotusSpriteFactory', LOTO),
                       ('CatSpriteFactory', GATO)):
    chequear('Apply(false, true)' not in sin_comentarios(fuente),
             '%s marca su textura como no legible: `GetPixels` tiraria '
             'excepcion al armar el atlas y esa forma no saldria nunca'
             % nombre)
print('   las tres fabricas dejan su textura legible   OK')


# ====================================================== 6. el ala cruza
print('')
print('6. El ala cruza el corazon')


def arte(fuente, nombre):
    bloque = re.search(nombre + r'Art =\s*\{(.*?)\};', fuente, re.S)
    if bloque is None:
        chequear(False, 'no se encontro el dibujo %s' % nombre)
        return []
    return re.findall(r'"([.#]+)"', bloque.group(1))


corazon = arte(ALA, 'Heart')
ala = arte(ALA, 'Wing')

chequear(len(corazon) == 16 and len(ala) == 16,
         'los dos dibujos tienen que ser de 16 filas')

if len(corazon) == 16 and len(ala) == 16:
    pix_corazon = {(x, y) for y, f in enumerate(corazon)
                   for x, c in enumerate(f) if c == '#'}
    pix_ala = {(x, y) for y, f in enumerate(ala)
               for x, c in enumerate(f) if c == '#'}

    encima = pix_ala & pix_corazon
    tapado = len(encima) / float(len(pix_corazon))
    apoyada = len(encima) / float(len(pix_ala))

    print('   el corazon son %d pixeles y el ala %d'
          % (len(pix_corazon), len(pix_ala)))
    print('   el ala tapa el %d%% del corazon y el %d%% de ella cae encima'
          % (tapado * 100, apoyada * 100))

    chequear(apoyada > 0.6,
             'solo el %d%% del ala cae sobre el corazon: se lee como dos '
             'cosas sueltas' % (apoyada * 100))
    chequear(tapado < 0.5,
             'el ala tapa el %d%% del corazon: deja de verse que hay un '
             'corazon' % (tapado * 100))
    chequear(tapado > 0.1,
             'el ala apenas roza el corazon: no lo cruza')

    # Y el corazon asoma de los dos lados del trazo, que es lo que hace que se
    # lea "un ala cruzando" y no "un corazon mordido".
    libres_arriba = sum(1 for (x, y) in pix_corazon - pix_ala if y <= 7)
    libres_abajo = sum(1 for (x, y) in pix_corazon - pix_ala if y > 7)
    chequear(libres_arriba > 10 and libres_abajo > 10,
             'el corazon no asoma de los dos lados del ala (%d arriba, %d '
             'abajo)' % (libres_arriba, libres_abajo))
    print('   y el corazon asoma de los dos lados: %d pixeles arriba, %d abajo'
          % (libres_arriba, libres_abajo))

    # --- CONTROL C: un ala en un rincon no cruzaria nada.
    rincon = {(x, y) for x in range(0, 4) for y in range(0, 4)}
    chequear(len(rincon & pix_corazon) / float(len(rincon)) < 0.6,
             'CONTROL C: un ala metida en el rincon tendria que no cruzar el '
             'corazon, y lo cruza: la prueba no mide nada')
    print('   CONTROL C: la misma cuenta sobre un ala en el rincon da %d%%'
          % (100.0 * len(rincon & pix_corazon) / len(rincon)))

# Y no hay bola morada: solo dos piezas.
chequear('Ball' not in ALA and 'Disc' not in ALA,
         'quedo la bola de fondo, que el pedido descarta')


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - %d de cada forma, exacto; el ala va blanca sobre el corazon'
      % por_turnos[0])
print('teñido, pegada a sus mismos cuatro vertices, y las cuatro formas')
print('comparten una textura de dos por dos sin mezclarse')
