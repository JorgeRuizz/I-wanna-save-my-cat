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
RADIO_TIERRA = numero('EarthRadius')
EQUIS = numero('EarthX')
ANCHO = numero('Width')
ALTO = numero('Height')
DIENTE = numero('ToothWidth')
MARCO = numero('Inset')

if None in (SUBIDA, RADIO_TIERRA, EQUIS, ANCHO, ALTO, DIENTE, MARCO):
    print('faltan numeros: no hay nada que medir')
    sys.exit(1)

# ====================== LA VENTANA AHORA TIENE MARCO ======================
#
# La escena se reescribio: el pulso pasó a dibujarse sobre un atlas con sus
# planos —cielo, fondo, cumbre, primer plano— y la ventana se metio adentro de
# la placa del HUD, que le come `Inset` puntos por lado.
#
# Esa reescritura mueve dos de los numeros que este simulador fijaba: el valle
# ya no arranca a un punto del borde sino pasado el marco, y el diente no mide
# dos amplitudes. Lo que NO cambia —y es lo que se pidio— es el ritmo, el
# contacto y donde se cuelga: eso es lo que se sigue midiendo.
VALLE = RADIO_TIERRA + MARCO
AMPLITUD = (ALTO - VALLE) - VALLE

chequear('ValleyY = EarthRadius + PulseScene.Inset;' in CODIGO,
         'el valle dejo de salir del radio del planeta mas el marco')
chequear('Amplitude = PeakY - ValleyY;' in CODIGO,
         'la amplitud dejo de ser lo que hay entre el valle y la cima')
chequear('PeakY = Height - ValleyY;' in CODIGO,
         'la cima dejo de ser simetrica del valle')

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
    """El CENTRO del planeta, que va sobre la linea misma."""
    x = ANCHO * EQUIS
    if modo == 'apoyado':
        return superficie(x, corrimiento_en(t, velocidad))

    # CONTROL A: animado por su cuenta, que es lo que se hace normalmente.
    centro = VALLE + AMPLITUD * 0.5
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
    hueco = altura_del_planeta(t) - superficie(x, corrimiento_en(t))
    peor = max(peor, abs(hueco))

chequear(peor < 1e-6,
         'el planeta se despega de la montaña hasta %.3f puntos' % peor)
print('   separacion maxima en todo el ciclo: %.6f puntos' % peor)

# --- CONTROL A: animandolo por su cuenta se despega.
peor_suelto = 0.0
for i in range(int(CICLO / PASO) + 1):
    t = i * PASO
    x = ANCHO * EQUIS
    hueco = (altura_del_planeta(t, 'suelto')
             - superficie(x, corrimiento_en(t)))
    peor_suelto = max(peor_suelto, abs(hueco))

chequear(peor_suelto > 2.0,
         'CONTROL A: con el planeta animado aparte tendria que despegarse y '
         'se despego solo %.2f puntos: la prueba no mide nada' % peor_suelto)
print('   CONTROL A: animado por su cuenta con un seno se despega %.1f puntos'
      % peor_suelto)

chequear('Vector2 position = new Vector2(x, SurfaceAt(x, scroll));' in CODIGO,
         'el planeta no esta centrado en la linea: o se anima aparte, o volvio '
         'a apoyarse encima')
chequear('scene.SetPulse(clock, scroll, position)' in CODIGO,
         'la escena ya no recibe el mismo corrimiento que el planeta: se '
         'podrian desfasar')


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
chequear('clock / CycleSeconds' in CODIGO and '* ToothWidth' in CODIGO,
         'el corrimiento no sale del ciclo y del ancho del diente')

# EL RELOJ ES PROPIO Y SIGUE SIENDO EL DE AFUERA. Antes se leia `unscaledTime`
# directo; ahora se acumula `unscaledDeltaTime` en un contador del pulso, que
# es lo que permite CONGELARLO cuando el Centro muere (pedido: "cuando muera
# el centro tambien debe detenerse el pulso de animarse"). Lo que importa no
# cambio: con el menu abierto el reloj del juego esta en cero y este no.
chequear('Time.unscaledDeltaTime' in CODIGO and 'clock += dt;' in CODIGO,
         'el pulso usa el reloj del juego: se congelaria con el menu abierto')
chequear(not re.search(r'ScrollSpeed\s*=\s*[\d.]+f', CODIGO),
         'hay una velocidad de montaña escrita a mano: puede contradecir a '
         'los seis segundos')

def subida_seguida(velocidad=None):
    """Cuanto dura UNA subida de punta a punta.

    No alcanza con sumar los cuadros en que sube: un diente simetrico sube la
    mitad del tiempo SIEMPRE, corra rapido o lento, asi que esa cuenta da seis
    segundos en una ventana de doce aunque el ciclo este roto. Lo que cambia
    con la velocidad es el largo de cada subida seguida."""
    alturas_v = [altura_del_planeta(i * PASO, velocidad=velocidad)
                 for i in range(int(CICLO * 3 / PASO) + 1)]

    mejor, actual = 0, 0
    for i in range(1, len(alturas_v)):
        if alturas_v[i] > alturas_v[i - 1]:
            actual += 1
            mejor = max(mejor, actual)
        else:
            actual = 0

    return mejor * PASO


# --- CONTROL B: con la velocidad escrita a mano, la subida cambia de largo.
A_MANO = 10.0
sube_b = subida_seguida(A_MANO)

chequear(abs(subida_seguida() - SUBIDA) < 0.05,
         'una subida seguida dura %.2f s en vez de %.0f'
         % (subida_seguida(), SUBIDA))
chequear(abs(sube_b - SUBIDA) > 0.5,
         'CONTROL B: con la velocidad a mano la subida tendria que dejar de '
         'durar %.0f s y duro %.2f' % (SUBIDA, sube_b))
print('   CONTROL B: con %.0f puntos por segundo a mano, cada subida pasa a '
      'durar %.1f s' % (A_MANO, sube_b))


print('')
print('4. La montaña llena la ventana')

arriba = VALLE + AMPLITUD + RADIO_TIERRA
abajo = VALLE - RADIO_TIERRA

print('   la ventana mide %.0f de alto' % ALTO)
print('   la linea va de %.0f a %.0f; con el planeta, de %.0f a %.0f'
      % (VALLE, VALLE + AMPLITUD, abajo, arriba))

chequear(arriba <= ALTO,
         'en la cima el planeta llega a %.0f y la ventana mide %.0f: se sale '
         'por arriba' % (arriba, ALTO))
chequear(abajo >= 0.0,
         'en el valle el planeta baja hasta %.0f: se sale por abajo' % abajo)

# NO SOBRA ESPACIO MAS ALLA DEL MARCO. El dibujo tiene que llegar hasta donde
# la placa se lo permite —`Inset` por lado— y el que llega es el planeta.
chequear(ALTO - arriba <= MARCO,
         'sobran %.0f puntos por arriba y el marco mide %.0f'
         % (ALTO - arriba, MARCO))
chequear(abajo <= MARCO,
         'sobran %.0f puntos por abajo y el marco mide %.0f' % (abajo, MARCO))
print('   sobran %.0f arriba y %.0f abajo, que es el marco de la placa'
      % (ALTO - arriba, abajo))

# LA LADERA, LO MAS EMPINADA QUE DEJA LA VENTANA. Con el marco adentro ya no
# da para 45 grados sin achicar el planeta; lo que se vigila es que siga
# picuda —por encima de 35— y no que vuelva a la rampa suave de antes, que
# andaba por 29.
pendiente = (AMPLITUD * 2.0) / DIENTE
grados = math.degrees(math.atan(pendiente))
print('   la ladera sube %.2f por cada punto que corre: %.0f grados'
      % (pendiente, grados))
chequear(grados > 35.0,
         'la ladera va a %.0f grados: volvio a ser una rampa' % grados)

# --- CONTROL C: con mas amplitud el planeta se sale.
chequear(VALLE + (AMPLITUD + 12.0) + RADIO_TIERRA > ALTO + MARCO,
         'CONTROL C: con doce puntos mas de amplitud tendria que no entrar, '
         'y entra: la ventana esta de sobra y la prueba no mide nada')
print('   CONTROL C: con doce puntos mas de amplitud el planeta se saldria')

# La nieve es la PUNTA, no media montaña.
# La nieve ya no es un numero: se pinta en el atlas al armarlo. Lo que se
# puede comprobar es que siga habiendo nieve.
chequear('nieve' in PULSO.lower() or 'Snow' in PULSO,
         'se fue la nieve de las cumbres')
print('   las cumbres siguen nevadas   OK')


print('')
print('5. Donde cuelga')

# ====================== YA NO VA AL LADO DE LOS CORAZONES ======================
#
# Esta seccion pedia que el pulso se pegara al panel de las barras de vida
# —`TopHud.PanelRect`, alineado por abajo— porque asi se habia pedido primero.
# Despues llego la correccion: "el pulso quedo mal posicionado en horizontal:
# aparece a la izquierda tapando hud de habilidades (...) deberia ir en el puro
# medio de la pantalla a nivel horizontal".
#
# Asi que el pulso dejo de preguntarle nada al HUD: cuelga de su propio Canvas,
# centrado arriba, y la franja que ocupa la reservan las alertas. Donde queda y
# cuanto reserva se prueban en `sim_pulso_arriba.py` y en
# `sim_franja_del_pulso.py`; lo que se sigue probando ACA es la escena de
# adentro —la montaña, el planeta, el cielo— que no cambio.
#
# Lo que se conserva de la seccion vieja es lo que sigue valiendo: que el pulso
# no dependa de la radio para existir ni para verse.
chequear('TopHud.PanelRect' not in CODIGO,
         'el pulso volvio a colgarse del panel de los corazones, que es '
         'justamente de donde se lo saco')
print('      centrado arriba y en su propio Canvas (ver `sim_pulso_arriba`)')

chequear('WalkieTalkieMini' not in CODIGO,
         'el pulso sigue colgado del walkie talkie')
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
chequear('UiFind.InCanvas("Player HUD")' not in CODIGO,
         'el pulso volvio a colgar del "Player HUD": ahi fue donde aparecio '
         'pegado a la izquierda tapando las habilidades')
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
# LAS ESTRELLAS VAN DETRAS DE LA MONTAÑA. Antes se las empujaba hacia arriba
# para que no quedaran bajo tierra; la escena nueva las dibuja ANTES que la
# cumbre, asi que la montaña las tapa sola — que es como funciona un cielo.
estrellas = CODIGO.find('twinkle')
cumbre = CODIGO.find(', Ridge);')
chequear(estrellas != -1 and cumbre != -1 and estrellas < cumbre,
         'CONTROL D: las estrellas se dibujan DESPUES de la cumbre: se verian '
         'encima de la montaña en vez de detras')

# Y EL CIELO ES SIEMPRE EL MISMO: las posiciones salen de una cuenta sobre el
# indice, no de un sorteo. Con `Random` cambiarian en cada nivel y la ventana
# se leeria como si parpadeara entera.
#
# SE MIRA LA ESCENA Y NO EL ARCHIVO ENTERO: los pedazos que salen volando
# cuando el Centro muere SI se sortean, y tienen que sortearse — doce esquirlas
# saliendo siempre con el mismo angulo y el mismo tamanio se leen como un
# mecanismo, no como algo que reventó.
ESCENA_DEL_PULSO = CODIGO[CODIGO.index('\ninternal sealed class PulseScene'):]

chequear('Random' not in ESCENA_DEL_PULSO,
         'el cielo se sortea: cambiaria en cada nivel')
chequear('% 106 + 3' in CODIGO and '% 17 + 28' in CODIGO,
         'las estrellas dejaron de salir de una cuenta fija sobre su indice')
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
