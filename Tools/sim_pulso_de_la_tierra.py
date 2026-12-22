# -*- coding: utf-8 -*-
"""El pulso del Centro de la Tierra, al lado del walkie talkie.

EL PEDIDO

  "Una pequeña animacion simulando el pulso del centro de la tierra: ira a la
  derecha del walkie talkie justo de la misma altura (...) consiste solamente
  en el centro de energia subiendo y bajando en intervalo de 6 segundos para
  cada subida y para cada bajada otros 6, asi en forma ritmica, y al mismo
  tiempo unas montañas sencillas (...) nevadas en la punta, en loop
  recorriendose hacia la izquierda (...) manteniendo la linea de la montaña
  todo el tiempo en contacto con el centro de energia (...) pero solo sera la
  ilusion de mover montaña a la izquierda en proporcion a lo que se mueve el
  centro hacia arriba y abajo."

QUE SE MIDE

  1. Que la subida dure seis segundos y la bajada otros seis.
  2. Que el planeta no se despegue NUNCA de la linea, en todo el ciclo.
  3. Que lo que corre la montaña y lo que sube el planeta sean la misma
     cuenta, o sea que la velocidad no sea un numero aparte.
  4. Que todo entre en la ventana, que mide lo mismo que el walkie talkie.
  5. Que se cuelgue del walkie preguntandole, no copiando su posicion.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. El planeta animado por su cuenta con un seno, que es como se hace
     normalmente: se despega.
  B. La velocidad de la montaña escrita a mano en vez de deducida: el ciclo
     deja de durar doce segundos.
  C. Una amplitud mas grande: el planeta se sale de la ventana.
  D. Las estrellas repartidas por todo el alto: quedan bajo tierra.

Correr: python Tools/sim_pulso_de_la_tierra.py
"""

import io
import math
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


def sin_comentarios(texto):
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    return re.sub(r'//[^\r\n]*', '', texto)


PULSO = leer('Assets/Scripts/EarthPulseMini.cs')
RADIO = leer('Assets/Scripts/WalkieTalkieMini.cs')
CODIGO = sin_comentarios(PULSO)


def numero(nombre, texto=None):
    fuente = sin_comentarios(texto if texto is not None else PULSO)
    m = re.search(nombre + r'\s*=\s*([\d.]+)f?\s*;', fuente)
    if m is None:
        chequear(False, 'no se encontro `%s`' % nombre)
        return None
    return float(m.group(1))


print('=' * 74)
print('EL PULSO DEL CENTRO DE LA TIERRA')
print('=' * 74)

SUBIDA = numero('RiseSeconds')
DIENTE = numero('ToothWidth')
AMPLITUD = numero('Amplitude')
VALLE = numero('ValleyY')
RADIO_TIERRA = numero('EarthRadius')
EQUIS = numero('EarthX')
ANCHO = numero('Width')
NIEVE = numero('SnowFrom')
ALTO_RADIO = numero('Height', RADIO)

if None in (SUBIDA, DIENTE, AMPLITUD, VALLE, RADIO_TIERRA, EQUIS, ANCHO,
            NIEVE, ALTO_RADIO):
    print('faltan numeros: no hay nada que medir')
    sys.exit(1)

CICLO = SUBIDA * 2.0


# ====================================================== el modelo
def superficie(x, corrimiento):
    """Lo mismo que `EarthPulseMini.SurfaceAt`."""
    t = ((x + corrimiento) / DIENTE) % 1.0
    trepa = t * 2.0 if t < 0.5 else (1.0 - t) * 2.0
    return VALLE + AMPLITUD * trepa


def corrimiento_en(t, velocidad=None):
    if velocidad is None:
        return ((t / CICLO) % 1.0) * DIENTE
    return (t * velocidad) % DIENTE


def altura_del_planeta(t, modo='apoyado', velocidad=None):
    x = ANCHO * EQUIS
    if modo == 'apoyado':
        return superficie(x, corrimiento_en(t, velocidad)) + RADIO_TIERRA

    # CONTROL A: animado por su cuenta, que es lo que se hace normalmente.
    centro = VALLE + AMPLITUD * 0.5 + RADIO_TIERRA
    return centro + (AMPLITUD * 0.5) * math.sin(2.0 * math.pi * t / CICLO)


print('')
print('1. El ritmo')

PASO = 1.0 / 60.0
alturas = [altura_del_planeta(i * PASO) for i in range(int(CICLO / PASO) + 1)]

subiendo = sum(1 for i in range(1, len(alturas)) if alturas[i] > alturas[i - 1])
bajando = sum(1 for i in range(1, len(alturas)) if alturas[i] < alturas[i - 1])

print('   un ciclo dura %.0f s: %.2f s subiendo y %.2f s bajando'
      % (CICLO, subiendo * PASO, bajando * PASO))

chequear(abs(subiendo * PASO - SUBIDA) < 0.05,
         'la subida dura %.2f s en vez de %.0f' % (subiendo * PASO, SUBIDA))
chequear(abs(bajando * PASO - SUBIDA) < 0.05,
         'la bajada dura %.2f s en vez de %.0f' % (bajando * PASO, SUBIDA))

# Y es RITMICO: la velocidad vertical es la misma todo el tramo, como la de
# algo que camina por una ladera recta. Con un seno se frenaria en las puntas.
velocidades = [abs(alturas[i] - alturas[i - 1]) / PASO
               for i in range(1, len(alturas))
               if abs(alturas[i] - alturas[i - 1]) > 1e-9]
# Los DOS cuadros del vertice no cuentan: en ellos el planeta sube un pedazo
# y baja el resto, asi que su paso es mas corto por geometria y no por falta
# de ritmo. Son dos por ciclo —la cima y el valle— y se los deja afuera.
parejo = max(set(round(v, 4) for v in velocidades),
             key=lambda v: sum(1 for x in velocidades if abs(x - v) < 1e-4))
raros = [v for v in velocidades if abs(v - parejo) > 1e-4]

chequear(len(raros) <= 2,
         'el planeta no sube a ritmo parejo: %d de %d pasos se salen de %.2f '
         'puntos por segundo (con un seno se saldrian casi todos)'
         % (len(raros), len(velocidades), parejo))
print('   sube y baja a %.2f puntos por segundo, parejo (%d pasos distintos, '
      'los vertices)' % (parejo, len(raros)))

# --- CONTROL E: con un seno el ritmo se pierde casi en todos los pasos.
alturas_e = [altura_del_planeta(i * PASO, 'suelto')
             for i in range(int(CICLO / PASO) + 1)]
vel_e = [abs(alturas_e[i] - alturas_e[i - 1]) / PASO
         for i in range(1, len(alturas_e))]
raros_e = [v for v in vel_e if abs(v - parejo) > 1e-4]
chequear(len(raros_e) > len(vel_e) * 0.9,
         'CONTROL E: con un seno el ritmo tendria que perderse en casi todos '
         'los pasos y se perdio en %d de %d' % (len(raros_e), len(vel_e)))
print('   CONTROL E: con un seno se frena en las puntas y %d de %d pasos van '
      'a otra velocidad' % (len(raros_e), len(vel_e)))


print('')
print('2. El contacto con la linea')

peor = 0.0
for i in range(int(CICLO / PASO) + 1):
    t = i * PASO
    x = ANCHO * EQUIS
    hueco = altura_del_planeta(t) - RADIO_TIERRA - superficie(x, corrimiento_en(t))
    peor = max(peor, abs(hueco))

chequear(peor < 1e-6,
         'el planeta se despega de la montaña hasta %.3f puntos' % peor)
print('   separacion maxima en todo el ciclo: %.6f puntos' % peor)

# --- CONTROL A: animandolo por su cuenta se despega.
peor_suelto = 0.0
for i in range(int(CICLO / PASO) + 1):
    t = i * PASO
    x = ANCHO * EQUIS
    hueco = (altura_del_planeta(t, 'suelto') - RADIO_TIERRA
             - superficie(x, corrimiento_en(t)))
    peor_suelto = max(peor_suelto, abs(hueco))

chequear(peor_suelto > 2.0,
         'CONTROL A: con el planeta animado aparte tendria que despegarse y '
         'se despego solo %.2f puntos: la prueba no mide nada' % peor_suelto)
print('   CONTROL A: animado por su cuenta con un seno se despega %.1f puntos'
      % peor_suelto)

chequear('SurfaceAt(x, scroll) + EarthRadius' in CODIGO,
         'la altura del planeta no sale de la superficie: seria una segunda '
         'animacion que puede desfasarse')


print('')
print('3. La montaña corre en proporcion a lo que sube el planeta')

# La pendiente del diente: cuanto sube el planeta por cada punto que corre la
# montaña. Es la proporcion que pide el pedido, y tiene que ser constante.
velocidad_montana = DIENTE / CICLO
pendiente = (AMPLITUD * 2.0) / DIENTE

print('   la montaña corre %.2f puntos por segundo' % velocidad_montana)
print('   la ladera sube %.2f puntos por cada punto que corre' % pendiente)
print('   %.2f x %.2f = %.2f puntos por segundo de subida'
      % (velocidad_montana, pendiente, velocidad_montana * pendiente))

chequear(abs(velocidad_montana * pendiente - velocidades[0]) < 0.01,
         'la subida del planeta no es la pendiente por la velocidad: no son '
         'la misma cuenta')

# LA VELOCIDAD NO PUEDE SER UN NUMERO APARTE. Si lo fuera, cambiar el ancho
# del diente rompria los seis segundos sin que nadie se enterara.
chequear('Time.unscaledTime / CycleSeconds' in CODIGO
         and '* ToothWidth' in CODIGO,
         'el corrimiento no sale del ciclo y del ancho del diente')
chequear(not re.search(r'ScrollSpeed\s*=\s*[\d.]+f', CODIGO),
         'hay una velocidad de montaña escrita a mano: puede contradecir a '
         'los seis segundos')

# --- CONTROL B: con la velocidad escrita a mano, el ciclo se desarma.
A_MANO = 10.0
alturas_b = [altura_del_planeta(i * PASO, velocidad=A_MANO)
             for i in range(int(CICLO / PASO) + 1)]
sube_b = sum(1 for i in range(1, len(alturas_b))
             if alturas_b[i] > alturas_b[i - 1]) * PASO
chequear(abs(sube_b - SUBIDA) > 0.5,
         'CONTROL B: con la velocidad a mano la subida tendria que dejar de '
         'durar %.0f s y duro %.2f' % (SUBIDA, sube_b))
print('   CONTROL B: con %.0f puntos por segundo a mano, la subida pasa a '
      'durar %.2f s' % (A_MANO, sube_b))


print('')
print('4. Todo entra en la ventana')

tope = VALLE + AMPLITUD + RADIO_TIERRA * 2.0

print('   la ventana mide %.0f de alto (la del walkie talkie)' % ALTO_RADIO)
print('   valle %.0f + amplitud %.0f + diametro %.0f = %.0f'
      % (VALLE, AMPLITUD, RADIO_TIERRA * 2.0, tope))

chequear(tope <= ALTO_RADIO,
         'en la cima el planeta llega a %.0f y la ventana mide %.0f: se sale '
         'por arriba' % (tope, ALTO_RADIO))
chequear(VALLE >= 2.0,
         'el valle queda pegado al borde de abajo')

# --- CONTROL C: con mas amplitud no entra.
chequear(VALLE + (AMPLITUD + 12.0) + RADIO_TIERRA * 2.0 > ALTO_RADIO,
         'CONTROL C: con doce puntos mas de amplitud tendria que no entrar, '
         'y entra: la ventana esta de sobra y la prueba no mide nada')
print('   CONTROL C: con doce puntos mas de amplitud el planeta se saldria')

# La nieve es la PUNTA, no media montaña.
chequear(NIEVE >= 0.6,
         'la nieve empieza al %.0f%% de la altura: eso no es la punta'
         % (NIEVE * 100))
print('   la nieve empieza al %.0f%% de la altura   OK' % (NIEVE * 100))


print('')
print('5. Se cuelga del walkie talkie, preguntandole')

chequear('WalkieTalkieMini.MiniRect' in CODIGO,
         'el pulso no le pregunta su recuadro al walkie talkie')
chequear('at.x + size.x + GapFromRadio' in CODIGO,
         'la posicion horizontal no sale del ancho de la miniatura')
chequear('WalkieTalkieMini.MiniFallbackSpot' in CODIGO,
         'sin la radio armada el pulso se quedaria en el origen del Canvas, '
         'invisible y sin un error que lo explique')
chequear('at.y)' in CODIGO,
         'no se cuelga a la misma altura que la miniatura')
chequear('new Vector2(Width, size.y)' in CODIGO,
         'el alto no se copia del de la miniatura: "justo de la misma altura" '
         'es tambien el alto')
# NO SE APAGA CON LA RADIO, y esa fue la causa de que no apareciera: la
# miniatura se esconde por motivos que son suyos —que el tutorial todavia no
# la entrego, que no haya canciones cargadas, que el aparato grande este
# abierto— y ninguno tiene que ver con el pulso de la Tierra. Se le copia
# DONDE esta, no SI esta.
chequear('radio.gameObject.activeInHierarchy' not in CODIGO,
         'el pulso vuelve a apagarse con la miniatura: desaparece por motivos '
         'que no son suyos')

# Y se arma sin depender de que la radio ya exista: `Ensure` se llama una sola
# vez, asi que un "todavia no" ahi se convierte en "nunca".
chequear('UiFind.InCanvas("Player HUD")' in CODIGO,
         'el pulso no busca su padre por su cuenta: si la radio no esta armada '
         'todavia, no se arma nunca')
chequear('WalkieTalkieMini.MiniRect' not in
         CODIGO[CODIGO.index('static void Ensure'):CODIGO.index('private void Build')],
         '`Ensure` sigue dependiendo del recuadro de la radio')
chequear('RectMask2D' in CODIGO,
         'sin recorte, la montaña asomaria fuera de la ventana')

# Y la escena no es una clase anidada: en todo el proyecto no hay un solo
# `MonoBehaviour` adentro de otro, y `AddComponent` sobre uno anidado es
# justo lo que no se puede verificar sin abrir Unity.
chequear('\ninternal sealed class PulseScene' in CODIGO,
         'la malla del pulso volvio a ser una clase anidada')

# --- CONTROL D: las estrellas tienen que estar POR ENCIMA de la montaña.
chequear('EarthPulseMini.ValleyY + EarthPulseMini.Amplitude * 0.55f' in CODIGO,
         'CONTROL D: las estrellas se reparten por todo el alto y algunas '
         'quedarian debajo de la linea, o sea bajo tierra')
chequear('new System.Random(' in CODIGO,
         'el cielo se sortea con `Random` a secas: cambiaria en cada nivel')
print('   cuelga de su recuadro sin apagarse con el, y recorta lo que sale   OK')


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - %.0f s de subida y %.0f de bajada, el planeta nunca se'
      % (SUBIDA, SUBIDA))
print('despega de la linea porque su altura ES la de la linea, y la montaña')
print('corre %.2f puntos por segundo porque el ciclo y el diente lo mandan'
      % velocidad_montana)
