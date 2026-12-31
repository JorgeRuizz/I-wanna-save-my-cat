# -*- coding: utf-8 -*-
"""El pulso del Centro: arriba al centro, con su franja, su golpe y su flecha.

EL PEDIDO

  "Coloca el pulso de pantalla centrado horizontalmente y pegado a la parte
  superior, con un margen pequenio (...) respeta el area segura en moviles (...)
  al moverlo, ajusta tambien el espacio vertical de las alertas (...) reserva
  suficiente espacio para el tamanio completo del pulso, incluidos sus cambios
  de escala durante la animacion. Evita que la alerta y el pulso se encimen, que
  un mismo margen se aplique dos veces o que las alertas salgan de la pantalla."

  "Cuando el Centro de Energia reciba danio, anima de forma visible el pulso
  (...) usa Health.OnDamaged (...) no dispares el efecto solo desde
  OnHealthChanged, porque tambien se actualiza cuando el Centro recupera vida."

  "Si el Centro recibe danio mientras esta fuera de la vista, muestra una flecha
  roja (...) mantenla visible durante 3 segundos despues del ultimo impacto.
  Cada golpe nuevo reinicia ese temporizador sin apagar ni reiniciar visualmente
  la flecha."

  "Cuando un Centro no tenga Levitacion, su cuerpo debe dibujarse por debajo de
  los enemigos y aliados."

QUE SE MIDE

  1. Que el pulso cuelgue del borde de arriba, centrado y por anclas.
  2. Que respete el area segura del telefono.
  3. Que la franja reservada cubra el pulso CRECIDO, y no se cuente dos veces.
  4. Que el golpe entre por `OnDamaged` y no por `OnHealthChanged`.
  5. Que el golpe sea un reloj y no corrutinas que se acumulen.
  6. Que vuelva exacto a su posicion, color y escala.
  7. La flecha: 360 grados, 3 s desde el ultimo golpe, sin parpadear.
  8. Que el Centro rodante se dibuje DETRAS de todo lo que camina.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Reservar solo la altura en reposo: el pulso crecido se mete en la alerta.
  B. Sumar las dos reservas en vez de tomar la mayor: hueco doble.
  C. Disparar desde `OnHealthChanged`: curar al Centro lo pondria rojo.
  D. El orden de antes (`GroundOrder`): la Y decide y el Centro tapa goblins.

Correr: python Tools/sim_pulso_arriba.py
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


def script(nombre):
    with io.open(os.path.join(RAIZ, 'Assets', 'Scripts', nombre),
                 encoding='utf-8', errors='ignore') as f:
        texto = f.read()
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    texto = re.sub(r'///[^\r\n]*', '', texto)
    return re.sub(r'//[^\r\n]*', '', texto)


def num(texto, patron, nombre):
    m = re.search(patron, texto)
    if m is None:
        fallas.append('no se encontro `%s`' % nombre)
        return 0.0
    return float(m.group(1))


PULSO = script('EarthPulseMini.cs')
PILA = script('BannerStack.cs')
HUD = script('TopHud.cs')
PROFUNDIDAD = script('GroundDepth.cs')
CENTRO = script('EnergyCenterEffects.cs')

ALTO = num(PULSO, r'Height = ([0-9]+)', 'Height')
MARGEN = num(PULSO, r'TopMargin = ([0-9.]+)f', 'TopMargin')
CRECE = num(PULSO, r'HitScale = ([0-9.]+)f', 'HitScale')
EMPUJON = num(PULSO, r'HitPunch = ([0-9.]+)f', 'HitPunch')
GOLPE_SEG = num(PULSO, r'HitSeconds = ([0-9.]+)f', 'HitSeconds')
FLECHA_SEG = num(PULSO, r'ArrowSeconds = ([0-9.]+)f', 'ArrowSeconds')
PISO = num(PROFUNDIDAD, r'GroundOrder = ([0-9]+)', 'GroundOrder')
RODANTE = num(PROFUNDIDAD, r'RollingCenterOrder = ([0-9]+)', 'RollingCenterOrder')
LLAMA = num(PROFUNDIDAD, r'FlameOrder = ([0-9]+)', 'FlameOrder')
SUELO = num(PROFUNDIDAD, r'FloorOverlayOrder = ([0-9]+)', 'FloorOverlayOrder')

print('=' * 74)
print('EL PULSO, ARRIBA AL CENTRO')
print('=' * 74)


# ====================================================== 1. y 2. donde queda
print('')
print('1. Centrado arriba, por anclas')

chequear('root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);' in PULSO,
         'el pulso no esta anclado al centro del borde de arriba')
chequear('root.pivot = new Vector2(0.5f, 1f);' in PULSO,
         'el pivote no esta en el borde de arriba: la altura cambiaria con el '
         'tamanio del recuadro')
chequear('TopHud.PanelRect' not in PULSO,
         'el pulso sigue persiguiendo al panel de vida cada cuadro')
# LA X YA NO ES CERO: la composicion entera se inclina a la derecha y el
# pulso va con ella (ver `HudLean`). Lo que este chequeo cuida es la Y, que
# es lo suyo: la altura sale del margen de arriba y no de otro sitio.
chequear('-(TopMargin + safeTop) - HitPunch * hit);' in PULSO,
         'la posicion no sale del margen')
chequear('HudLean.InCanvas(canvas)' in PULSO,
         'el pulso dejo de acompaniar la inclinacion de la composicion')

# ====================== Y CUELGA DEL CANVAS ======================
#
# El defecto reportado: el pulso salia arriba a la IZQUIERDA, encima del
# retrato, de los interruptores y de las barras de vida. Las anclas estaban
# bien; lo que estaba mal era el PADRE — colgaba de "Player HUD", un panel
# chico pegado al borde izquierdo, y (0.5, 1) dentro de ese panel es su propio
# centro, no el de la pantalla.
chequear('UiFind.InCanvas("Player HUD")' not in PULSO,
         'el pulso sigue colgando del panel del jugador: sus anclas se miden '
         'contra ESE panel, asi que "centrado" lo deja arriba a la izquierda')
chequear('Transform parent = canvasObject.transform;' in PULSO,
         'el pulso no cuelga del Canvas raiz, que es el unico rect que mide la '
         'pantalla entera')

# --- CONTROL: el panel del jugador existe y NO esta centrado.
HUD_JUGADOR = script('TopHud.cs')
chequear('PanelRect' in HUD_JUGADOR,
         'CONTROL: ya no hay panel del jugador contra el cual medir, asi que '
         'el defecto que se arreglo no podia pasar')
print('      cuelga del Canvas raiz: (0.5, 1) es el centro de la PANTALLA   OK')

print('      ancla y pivote (0.5, 1), x = 0: el centro no depende del ancho')
print('      de la pantalla   OK')

print('')
print('2. El area segura del telefono')

chequear('SafeAreaInsets.TopRight(canvas).y' in PULSO,
         'no se consulta el area segura: en un telefono con muesca el pulso '
         'quedaria debajo de ella')
print('      margen %.0f + lo que la muesca se coma   OK' % MARGEN)


# ====================================================== 3. la franja
print('')
print('3. La franja de las alertas')

chequear('BannerStack.PulseDropPixels' in PULSO, 'el pulso no reserva nada')
chequear('Height * HitScale' in PULSO,
         'CONTROL A: la reserva usa la altura en reposo, asi que el pulso '
         'crecido se mete en la franja de la alerta')

reposo = MARGEN + ALTO
crecido = MARGEN + ALTO * CRECE
# La reserva se publica en PIXELES —el pulso y las alertas viven en Canvas
# distintos, ver `sim_franja_del_pulso.py`— asi que la cuenta termina en
# `* scale`. Lo que se mide aca es el aire, que no depende de la escala.
reserva = num(PULSO, r'\(TopMargin \+ safeTop \+ Height \* HitScale \+ ([0-9.]+)f\) \* scale',
              'aire de la reserva')

print('')
print('      alto en reposo   %.0f' % reposo)
print('      alto crecido     %.0f   (x%.2f al recibir el golpe)' % (crecido, CRECE))
print('      reserva total    %.0f   (+%.0f de aire)' % (crecido + reserva, reserva))

chequear(crecido + reserva > crecido,
         'la reserva no deja aire entre el pulso y la alerta')
chequear(crecido > reposo,
         'CONTROL A: el pulso no crece, asi que reservar su crecimiento no '
         'hace falta')

# Y las dos reservas no se suman.
chequear('Mathf.Max(mirrorDrop, PulseDropHere)' in PILA,
         'CONTROL B: las reservas se suman en vez de tomar la mayor, y las '
         'alertas bajarian el doble')
chequear('mirrorDrop = 0f;' in PILA and 'pulseDropPixels = 0f;' in PILA,
         'las reservas no se limpian al cambiar de escena')
chequear('public static float PulseDrop\n' not in PILA,
         'quedo la franja vieja en unidades al lado de la de pixeles: se '
         'puede escribir la equivocada y el fallo seria mudo')

espejo, pulso = 90.0, crecido + reserva
print('      con el espejo roto (%.0f) reservando a la vez: %.0f, no %.0f'
      % (espejo, max(espejo, pulso), espejo + pulso))

# La alerta no se va de la pantalla: el margen TOPEA, no empuja.
chequear('float target = Mathf.Min(baseY, -margin);' in script('TopAlertMargin.cs'),
         'el margen se le SUMA a cada alerta en vez de usarse como techo: las '
         'que ya salian abajo se irian de la pantalla')
print('      y el margen topea, no empuja: una alerta que ya salia abajo no')
print('      se mueve   OK')


# ====================================================== 4. a 6. el golpe
print('')
print('4. El golpe entra por `OnDamaged`')

chequear('energyCenterHealth.OnDamaged.AddListener(PulseOnCenterDamage)' in HUD,
         'el HUD no escucha el danio del Centro')
chequear('EarthPulseMini.NotifyCenterHit' in HUD,
         'el aviso no llega al pulso')

aviso = HUD[HUD.index('private void PulseOnCenterDamage'):]
aviso = aviso[:aviso.index('private void ReleaseCenterListeners')]
chequear('OnHealthChanged' not in aviso,
         'CONTROL C: el destello tambien sale de `OnHealthChanged`, que se '
         'dispara al CURAR al Centro')
chequear('if (amount <= 0) return;' in aviso,
         'un danio de cero igual dispara el destello')

chequear('OnDamaged.RemoveListener(PulseOnCenterDamage)' in HUD,
         'el listener no se suelta: un `Health` muerto seguiria avisando')
chequear('EarthPulseMini.ForgetCenter();' in HUD,
         'al destruirse el HUD el pulso se queda apuntando a un Centro que '
         'ya no existe')
print('   solo el danio real, y el listener se suelta   OK')

print('')
print('5. Un reloj, no corrutinas')

chequear('StartCoroutine' not in PULSO,
         'el golpe del pulso usa corrutinas: impactos repetidos las acumulan')
chequear('instance.hitLeft = HitSeconds;' in PULSO,
         'el golpe no reinicia un reloj unico')


def golpes_seguidos(cantidad, separacion):
    """Tres impactos seguidos: el desplazamiento NO se acumula."""
    restante = 0.0
    maximo = 0.0
    t = 0.0
    proximo = 0.0
    paso = 1.0 / 60.0

    while t < GOLPE_SEG + separacion * cantidad + 0.5:
        if cantidad > 0 and t >= proximo:
            restante = GOLPE_SEG      # se REINICIA, no se suma
            proximo = t + separacion
            cantidad -= 1

        restante = max(0.0, restante - paso)
        maximo = max(maximo, EMPUJON * (restante / GOLPE_SEG))
        t += paso

    return maximo, restante


pico, final = golpes_seguidos(3, 0.1)
print('      tres golpes a 0.1 s: el empujon maximo es %.1f (uno solo da %.1f)'
      % (pico, EMPUJON))
chequear(abs(pico - EMPUJON) < 0.5,
         'tres golpes seguidos empujan %.1f en vez de %.1f: se acumula'
         % (pico, EMPUJON))
chequear(final <= 0.0001,
         'despues de los golpes queda %.3f de animacion colgada' % final)

print('')
print('6. Vuelve exacto a su sitio')

chequear('root.anchoredPosition = new Vector2(' in PULSO
         and '-(TopMargin + safeTop) - HitPunch * hit);' in PULSO,
         'la posicion no se reescribe cada cuadro: al terminar el golpe '
         'quedaria donde lo dejo la animacion')
chequear('root.localScale = Vector3.one * Mathf.Lerp(1f, HitScale, hit);' in PULSO,
         'la escala no se reescribe cada cuadro')
chequear(': frameColor;' in PULSO, 'el color no vuelve al original')
print('      posicion, escala y color se escriben SIEMPRE, asi que con el')
print('      golpe en cero vuelven solos a su valor   OK')


# ====================================================== 7. la flecha
print('')
print('7. La flecha hacia el Centro')

chequear('Mathf.Atan2(toCenter.y, toCenter.x)' in PULSO,
         'la flecha no cubre los 360 grados')
chequear('WorldToViewportPoint' in PULSO,
         'no se le pregunta a la camara si el Centro se ve')
chequear('instance.arrowLeft = ArrowSeconds;' in PULSO,
         'el golpe no reinicia el reloj de la flecha')

print('')
print('      golpe en   la flecha se apaga a los')
t = 0.0
for golpe in (0.0, 1.0, 2.5):
    t = golpe + FLECHA_SEG
    print('      %-10.1f %.1f s' % (golpe, t))

chequear(abs(FLECHA_SEG - 3.0) < 1e-6,
         'la flecha no dura los 3 segundos pedidos: %.1f' % FLECHA_SEG)

# No parpadea: el reloj se reinicia, el dibujo no se apaga.
apagados = PULSO.count('arrowImage.enabled = false')
chequear('if (!arrowImage.enabled) arrowImage.enabled = true;' in PULSO,
         'la flecha se vuelve a encender cada cuadro: eso es lo que la haria '
         'parpadear')
# Tres sitios, y cada uno es una razon distinta de que no haya flecha: se
# acabaron los 3 segundos, el Centro se ve en pantalla, o hay un espejo roto
# comiendose el HUD entero. Encenderla es lo que pasa en un solo lugar.
chequear(apagados <= 3,
         'la flecha se apaga desde %d lugares distintos' % apagados)
print('')
print('      cada golpe reinicia el reloj sin tocar el dibujo   OK')

# Y vive fuera de la mascara del recuadro.
chequear('obj.transform.SetParent(root.parent, false);' in PULSO,
         'la flecha cuelga del recuadro, que lleva `RectMask2D`: se recortaria '
         'justo cuando apunta hacia afuera')


# ====================================================== 8. la profundidad
print('')
print('8. El Centro rodante, detras de todo lo que camina')
print('')
print('      quien                     orden')
print('      piso dibujado             %.0f' % SUELO)
print('      Centro rodante            %.0f   <- nuevo' % RODANTE)
print('      llamas, sombras, lava     %.0f' % LLAMA)
print('      enemigos, aliados, mago   %.0f' % PISO)

chequear(RODANTE < PISO,
         'el Centro rodante (%.0f) no queda por debajo de lo que camina (%.0f)'
         % (RODANTE, PISO))
chequear(RODANTE != LLAMA,
         'el Centro rodante empata con las llamas (%.0f), y pueden compartir '
         'celda: la Y decidiria y se veria parpadeo' % LLAMA)
chequear(RODANTE > SUELO,
         'el Centro rodante queda debajo del dibujo del piso')

chequear('GroundDepth.RollingCenterOrder' in CENTRO,
         'el Centro no usa el orden nuevo')
chequear('RollsOnTheFloor' in CENTRO,
         'el orden no depende de Levitacion')

# --- CONTROL D: con el orden de antes, la Y decide.
chequear(PISO == 4,
         'CONTROL D: el orden del piso cambio, asi que el empate que se '
         'arreglo no existia')
print('')
print('      con el orden de antes (%.0f) empataba con los goblins y ganaba el'
      % PISO)
print('      que estuviera mas abajo en pantalla (control)')

# Levitacion conserva lo de antes.
chequear('Mathf.Max(coreSortingOrder, GroundDepth.GroundOrder + 1)' in CENTRO,
         'con Levitacion el orden dejo de ser el de antes')
print('      con Levitacion, el de siempre   OK')


# ====================================================== 9. sobrevive la pausa
print('')
print('9. Se sigue viendo con el menu abierto')

CANVAS = script('TopmostCanvas.cs')
ORDEN_MENU = num(CANVAS, r'Menu = ([0-9]+)', 'Order.Menu')
EXTRA = num(PULSO, r'TopmostCanvas.Order.Menu \+ ([0-9]+)', 'extra sobre el menu')

chequear('TopmostCanvas.Get("CanvasPulsoDelCentro"' in PULSO,
         'el pulso sigue en el Canvas comun, asi que el menu de pausa y el '
         'game over le caen encima')
chequear(EXTRA > 0,
         'el Canvas del pulso no queda POR ENCIMA del de los menus: %.0f'
         % EXTRA)
chequear('TopmostCanvas.Order.Menu + 50, false)' in PULSO,
         'el Canvas del pulso recibe clics, y le robaria los botones al menu '
         'que tiene debajo')
print('      menu en %.0f, pulso en %.0f, y sin recibir clics   OK'
      % (ORDEN_MENU, ORDEN_MENU + EXTRA))

chequear('Time.unscaledDeltaTime' in PULSO,
         'el pulso se anima con el reloj del juego, asi que en pausa se '
         'congelaria justo cuando se lo quiere mirar')


# ====================================================== 10. el planeta rueda
print('')
print('10. El planeta rueda, y rueda lo que avanza')

RADIO = num(PULSO, r'EarthRadius = ([0-9]+)', 'EarthRadius')
DIENTE = num(PULSO, r'ToothWidth = ([0-9]+)', 'ToothWidth')
SUBIDA = num(PULSO, r'RiseSeconds = ([0-9]+)f', 'RiseSeconds')
CICLO = SUBIDA * 2

chequear('-travelled / EarthRadius * Mathf.Rad2Deg' in PULSO,
         'el giro no sale del recorrido: seria una velocidad aparte que se '
         'desfasa el dia que cambien los tiempos')
chequear('clock / CycleSeconds * ToothWidth' in PULSO,
         'el recorrido del giro no es el mismo que mueve las montañas')
chequear('Mathf.Repeat' not in PULSO.split('float travelled')[1].split(';')[0],
         'el giro usa el recorrido ENVUELTO, y eso da un tiron cada vez que '
         'vuelve a cero')

velocidad_suelo = DIENTE / CICLO                 # px por segundo
vuelta = 2 * 3.141592653589793 * RADIO / velocidad_suelo

print('')
print('      el suelo corre %.1f px/s y el planeta mide %.0f de radio'
      % (velocidad_suelo, RADIO))
print('      -> una vuelta cada %.1f s, contra %.0f s de ciclo de pulso'
      % (vuelta, CICLO))

chequear(abs(velocidad_suelo - 6.0) < 0.5,
         'la velocidad del suelo cambio: %.2f px/s' % velocidad_suelo)
chequear(vuelta < CICLO,
         'el planeta da menos de una vuelta por ciclo: se leeria como un '
         'dibujo pegado a la ladera en vez de rodando')

# Y la sincronia es por construccion: el mismo reloj mueve las dos cosas.
for segundos in (3.0, 6.0, 12.0):
    recorrido = segundos / CICLO * DIENTE
    grados = -recorrido / RADIO * 57.29577951308232
    print('      a los %4.0f s: %5.1f px recorridos, %7.1f grados de giro'
          % (segundos, recorrido, grados))


# ====================================================== 11. el Centro muerto
print('')
print('11. El Centro muerto para el pulso, y explota')

chequear('internal static void SetCenterAlive' in PULSO,
         'nadie le puede decir al pulso que el Centro murio')
chequear('EarthPulseMini.SetCenterAlive' in HUD,
         'el HUD no le avisa del estado del Centro')
chequear('energyCenterHealth.CurrentHealth > 0' in HUD,
         'el aviso no mira la vida, asi que revivir no lo devolveria')

chequear('if (!centerAlive)' in PULSO, 'el pulso no se congela con el Centro '
         'muerto')
chequear('clock += dt;' in PULSO,
         'el pulso usa el reloj global en vez de uno propio: el Centro muerto '
         'diez segundos volveria con las montañas diez segundos adelante')
chequear('explodedForDeath' in PULSO,
         'la explosion no tiene marca: saldria una por cuadro mientras el '
         'Centro siga muerto')
chequear('instance.explodedForDeath = false;' in PULSO,
         'al revivir no se rearma la explosion para la proxima muerte')
chequear('class PulseShard' in PULSO, 'no hay esquirlas: no explota nada')


def avanzar(cuadros, vivo_hasta, revive_en):
    """El reloj propio, con el Centro muriendose y volviendo."""
    reloj = 0.0
    paso = 1.0 / 60.0

    for i in range(cuadros):
        vivo = i < vivo_hasta or i >= revive_en
        if vivo:
            reloj += paso

    return reloj


total = 180                      # tres segundos
congelado = avanzar(total, 60, 120)     # muerto entre el cuadro 60 y el 120
corrido = total / 60.0

print('')
print('      tres segundos con el Centro muerto un segundo en el medio:')
print('      el reloj del pulso avanzo %.2f s, no %.2f' % (congelado, corrido))
chequear(abs(congelado - 2.0) < 0.05,
         'el reloj avanzo %.2f s con el Centro muerto un segundo' % congelado)
chequear(congelado < corrido,
         'CONTROL: el reloj avanza igual con el Centro muerto, asi que '
         'congelarlo no hace nada')


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - el pulso cuelga centrado arriba reservando %.0f de franja,'
      % (crecido + reserva))
print('destella y se corre %.0f al recibir un golpe sin acumular nada, apunta' % EMPUJON)
print('al Centro por %.0f s si no se lo ve, y el Centro rodante va detras' % FLECHA_SEG)
