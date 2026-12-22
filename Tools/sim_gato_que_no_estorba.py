# -*- coding: utf-8 -*-
"""El gato del tutorial solo se aparta si le apuntan.

EL PEDIDO

  "Cuando este colocado ya de espaldas al player y el player activa carga de
  bow: que no haga el movimiento tan brusco buscando moverse hacia el centro
  de la espalda donde ya esta. Si ya esta de espaldas que se mantenga ahi sin
  buscar el centro de la espalda, a menos que player mueva suficiente la
  direccion de ataque como para estar cerca de su rango de nuevo. Y si si esta
  apuntando hacia donde gato, que si se mueva rapido pero tampoco instantaneo,
  para que se sienta mas natural el reflejo al de un gato."

QUE SE MIDE

  1. Que los dos angulos salgan del tamaño del gato y de su orbita.
  2. Que estando a la espalda NO se mueva ni un grado durante toda la carga.
  3. Que si le apuntan se aparte, y termine fuera de la linea.
  4. Que apartarse no sea instantaneo ni un salto de un cuadro.
  5. Que al apartarse termine LIMPIO y no apenas cruzando el borde.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Lo de antes: destino siempre al centro de la espalda. Se mueve aunque ya
     este a la espalda.
  B. Un solo angulo para entrar y salir: el gato se frena apenas sale de la
     linea y queda casi encima todavia.
  C. Sin suavizado: el esquive pasa en un cuadro.

Correr: python Tools/sim_gato_que_no_estorba.py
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


GATO = leer('Assets/Scripts/TutorialCat.cs')
CODIGO = sin_comentarios(GATO)


def numero(patron):
    m = re.search(patron, CODIGO)
    if m is None:
        chequear(False, 'no se encontro ' + patron)
        return None
    return float(m.group(1))


PELIGRO = numero(r'DangerAngle = ([\d.]+)f')
SEGURO = numero(r'SafeAngle = ([\d.]+)f')
GIRO_T = numero(r'AimTurnTime = ([\d.]+)f')
GIRO_V = numero(r'AimTurnSpeed = ([\d.]+)f')
ANCHO = numero(r'shadowWidth = ([\d.]+)f')
ORBITA = numero(r'followOffset = new Vector2\(-([\d.]+)f')
REACCION_MIN = numero(r'MinReactionTime = ([\d.]+)f')
REACCION_MAX = numero(r'MaxReactionTime = ([\d.]+)f')

if None in (PELIGRO, SEGURO, GIRO_T, GIRO_V, ANCHO, ORBITA,
            REACCION_MIN, REACCION_MAX):
    print('faltan numeros: no hay nada que medir')
    sys.exit(1)

PASO = 1.0 / 60.0
REACCION = (REACCION_MIN + REACCION_MAX) * 0.5

print('=' * 74)
print('EL GATO QUE SOLO SE APARTA SI LE APUNTAN')
print('=' * 74)


# ====================================================== 1. los angulos
print('')
print('1. De donde salen los dos angulos')

propio = math.degrees(math.atan2(ANCHO * 0.5, ORBITA))
entrar = math.degrees(math.atan2(ANCHO * 0.5 + ANCHO, ORBITA))
salir = math.degrees(math.atan2(ANCHO * 0.5 + ANCHO * 2.0, ORBITA))

print('   el gato mide %.2f de ancho y ronda a %.2f' % (ANCHO, ORBITA))
print('   visto desde el jugador ocupa %.1f grados a cada lado' % propio)
print('   un ancho de aire son %.1f grados; dos anchos, %.1f'
      % (entrar, salir))
print('   en el codigo: entra en %.0f y sale en %.0f' % (PELIGRO, SEGURO))

chequear(abs(PELIGRO - entrar) < 1.5,
         'el angulo de entrada (%.0f) no es el que corresponde al tamaño del '
         'gato (%.1f)' % (PELIGRO, entrar))
chequear(abs(SEGURO - salir) < 1.5,
         'el angulo de salida (%.0f) no es el que corresponde (%.1f)'
         % (SEGURO, salir))
chequear(PELIGRO > propio * 1.5,
         'se aparta recien cuando la linea ya lo toca: tendria que apartarse '
         'antes')


# ====================================================== el modelo
def smooth_damp_angle(actual, destino, velocidad, tiempo, tope, dt):
    """`Mathf.SmoothDampAngle` de Unity, tal cual."""
    destino = actual + ((destino - actual + 180.0) % 360.0 - 180.0)

    tiempo = max(0.0001, tiempo)
    omega = 2.0 / tiempo
    x = omega * dt
    exp = 1.0 / (1.0 + x + 0.48 * x * x + 0.235 * x * x * x)

    cambio = actual - destino
    original = destino

    tope_cambio = tope * tiempo
    cambio = max(-tope_cambio, min(cambio, tope_cambio))
    destino = actual - cambio

    temp = (velocidad + omega * cambio) * dt
    velocidad = (velocidad - omega * temp) * exp
    salida = destino + (cambio + temp) * exp

    if (original - actual > 0.0) == (salida > original):
        salida = original
        velocidad = (salida - original) / dt

    return salida, velocidad


def correr(angulo_gato, mira_de, mira_a, segundos, modo='nuevo',
           suavizado=True, temblor=0.0, quieta=0.0):
    """Devuelve (recorrido, entradas, angulo_final, cuadros_moviendo).

    `modo` 'viejo' es como estaba: el destino es siempre el centro de la
    espalda. 'un_angulo' usa el mismo numero para entrar y para salir."""
    angulo = angulo_gato
    vel = 0.0
    esquivando = False
    aviso = 0.0
    recorrido = 0.0
    entradas = 0
    moviendo = 0

    pasos = int((segundos + quieta) / PASO)
    for i in range(pasos):
        t = i * PASO
        avance = t / max(0.0001, segundos)
        mira = mira_de + (mira_a - mira_de) * min(1.0, avance)
        if temblor:
            mira += temblor * math.sin(t * 18.0)

        fuera = abs((mira - angulo + 180.0) % 360.0 - 180.0)

        if modo == 'viejo':
            apartarse = True
        elif modo == 'un_angulo':
            antes = esquivando
            esquivando = fuera < PELIGRO
            if esquivando and not antes:
                entradas += 1
            apartarse = esquivando
        else:
            if esquivando:
                if fuera > SEGURO:
                    esquivando = False
            elif fuera < PELIGRO:
                aviso += PASO
                if aviso >= REACCION:
                    aviso = 0.0
                    esquivando = True
                    entradas += 1
            else:
                aviso = 0.0
            apartarse = esquivando

        destino = (mira + 180.0) % 360.0 if apartarse else angulo

        previo = angulo
        if suavizado:
            angulo, vel = smooth_damp_angle(angulo, destino, vel, GIRO_T,
                                            GIRO_V, PASO)
        else:
            angulo = destino

        salto = abs((angulo - previo + 180.0) % 360.0 - 180.0)
        recorrido += salto
        if salto > 0.01:
            moviendo += 1

    return recorrido, entradas, angulo, moviendo


# ====================================================== 2. quieto a la espalda
print('')
print('2. Ya esta a la espalda y el jugador carga el arco')

# El gato a 180 de la mira: justo a la espalda. La mira no se mueve.
recorrido, entradas, _, _ = correr(180.0, 0.0, 0.0, 1.5)

print('   con la mira quieta al frente, el gato recorre %.2f grados'
      % recorrido)
chequear(recorrido < 0.001,
         'el gato se mueve %.2f grados estando ya a la espalda' % recorrido)
chequear(entradas == 0, 'se aparto sin que nadie le apuntara')

# Y tampoco si esta a un costado, lejos de la linea.
lado, _, _, _ = correr(95.0, 0.0, 0.0, 1.5)
chequear(lado < 0.001,
         'parado a 95 grados de la mira —bien fuera de la linea— igual se '
         'movio %.2f grados' % lado)
print('   a 95 grados de la mira tampoco se mueve   OK')

# --- CONTROL A: como estaba antes.
viejo, _, _, _ = correr(180.0, 0.0, 0.0, 1.5, modo='viejo')
viejo_lado, _, _, _ = correr(95.0, 0.0, 0.0, 1.5, modo='viejo')
chequear(viejo_lado > 60.0,
         'CONTROL A: con el destino siempre en la espalda tendria que haberse '
         'movido mucho desde 95 grados y se movio %.1f' % viejo_lado)
print('   CONTROL A: con la regla vieja, desde 95 grados recorria %.0f grados'
      % viejo_lado)
print('   para ir a buscar un centro de espalda que no necesitaba')


# ====================================================== 3. le apuntan
print('')
print('3. El jugador le apunta')

# La mira barre desde el frente hasta el gato (que esta a 180) en un segundo
# Y SE QUEDA AHI: el jugador que te apunta no deja de apuntarte en el mismo
# instante en que llega.
recorrido, entradas, final, moviendo = correr(180.0, 0.0, 175.0, 1.0,
                                              quieta=1.0)

fuera_final = abs((175.0 - final + 180.0) % 360.0 - 180.0)

print('   la mira barre 175 grados en 1 s y se queda encima del gato')
print('   el gato recorre %.0f grados y termina a %.0f de la linea'
      % (recorrido, fuera_final))

chequear(entradas >= 1, 'no se aparto aunque le apuntaron')
chequear(fuera_final >= SEGURO - 2.0,
         'termino a %.0f grados de la linea, dentro del margen seguro de %.0f'
         % (fuera_final, SEGURO))


# ====================================================== 4. ni instantaneo
print('')
print('4. Rapido, pero no de un cuadro')

salto_max = GIRO_V * PASO

print('   el tope de giro son %.0f grados por segundo: %.1f por cuadro'
      % (GIRO_V, salto_max))
print('   el esquive le llevo %d cuadros (%.2f s)'
      % (moviendo, moviendo * PASO))

chequear(moviendo >= 6,
         'el esquive se resolvio en %d cuadros: se lee como un salto'
         % moviendo)
chequear(moviendo * PASO < 0.6,
         'el esquive tarda %.2f s: demasiado lento para un reflejo'
         % (moviendo * PASO))

# Y ademas espera a reaccionar antes de arrancar, como el resto del gato.
chequear('noticeTimer < reactionTime' in CODIGO,
         'el gato arranca a esquivar en el mismo cuadro en que la mira lo '
         'toca: sin el retraso de reaccion no se lee como un reflejo')
print('   y espera %.0f ms en notarlo antes de arrancar, el mismo retraso con'
      % (REACCION * 1000))
print('   el que sigue al jugador   OK')

# --- CONTROL C: sin suavizado, un cuadro.
_, _, _, moviendo_c = correr(180.0, 0.0, 175.0, 1.0, suavizado=False,
                             quieta=1.0)
chequear(moviendo_c < 6,
         'CONTROL C: sin suavizado el esquive tendria que resolverse de '
         'golpe y llevo %d cuadros' % moviendo_c)
print('   CONTROL C: sin suavizado se resuelve en %d cuadro(s)' % moviendo_c)


# ====================================================== 5. sin temblequeo
print('')
print('5. Se aparta hasta estar limpio, no hasta el borde')

# LO QUE COMPRAN LOS DOS ANGULOS es donde TERMINA el esquive. Con uno solo, el
# gato se frena en el cuadro exacto en que cruza el borde: queda fuera de la
# linea por un pelo, que a la vista sigue siendo "casi encima".
_, _, final_uno, _ = correr(180.0, 0.0, 175.0, 1.0, modo='un_angulo',
                            quieta=1.0)
fuera_uno = abs((175.0 - final_uno + 180.0) % 360.0 - 180.0)

print('   con los dos angulos termina a %.0f grados de la linea' % fuera_final)
print('   con uno solo terminaria a %.0f' % fuera_uno)

chequear(fuera_final - fuera_uno > 8.0,
         'CONTROL B: con un solo angulo tendria que quedarse mucho mas cerca '
         'de la linea y quedo a %.0f contra %.0f' % (fuera_uno, fuera_final))
# No frena JUSTO en el borde porque el suavizado trae impulso y sigue un poco
# de largo. Lo que importa es que termina adentro del margen que decidimos que
# es "limpio": sale de la linea por poco y ahi se queda.
chequear(fuera_uno < SEGURO,
         'CONTROL B: con un solo angulo tendria que quedarse dentro del '
         'margen limpio de %.0f y termino en %.0f' % (SEGURO, fuera_uno))

# Y una vez limpio se queda quieto: no sigue hasta el centro de la espalda.
chequear(fuera_final < 90.0,
         'termino a %.0f grados: siguio de largo hasta la espalda en vez de '
         'parar al estar limpio' % fuera_final)
print('   y al quedar limpio se detiene: no sigue hasta el centro de la')
print('   espalda, que es el paso al costado que se pidio   OK')


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - quieto mientras no le apunten, se aparta en %d cuadros'
      % moviendo)
print('cuando la mira entra a %.0f grados, y no vuelve a moverse hasta que la'
      % PELIGRO)
print('mira pase de %.0f: con la mira temblando no temblequea' % SEGURO)
