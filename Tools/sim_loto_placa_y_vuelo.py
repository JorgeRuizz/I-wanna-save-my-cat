# -*- coding: utf-8 -*-
"""El infinito que se va volando, el loto, el paracaidas y la placa del menu.

Los cuatro pedidos de este lote:

  1. "Cuando se complete el infinito del nivel en el bookshelf (...) que al
     infinito le salgan las mismas alas que las del gato y que se vaya volando
     una vez ya prendido en electricidad azul continua, con efecto como de
     movimiento."
  2. "En tutorial no poder disparar flechas mientras player viene cayendo al
     piso, solo dagazos."
  3. "Cuando player libera una habilidad y explota en confetti de gatos de
     colores: cambiar mejor esos gatitos a flores de loto de colores."
  4. "Homologar estilo del menu resumen de partida y game over (...) al mismo
     color y estilo rustico como oxidado que se tiene en los botones pausa y
     tienda de habilidades, ademas del timer y contador de muertes."

Correr: python Tools/sim_loto_placa_y_vuelo.py
"""

import io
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
    """El codigo sin sus comentarios: en este proyecto los comentarios CITAN
    el codigo que explican, y una busqueda cruda encuentra la cita."""
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    return re.sub(r'//[^\r\n]*', '', texto)


def numero(texto, nombre, por_defecto=None):
    m = re.search(nombre + r'\s*=\s*(-?[\d.]+)f?\s*;', sin_comentarios(texto))
    if m is None:
        return por_defecto
    return float(m.group(1))


INFINITO = leer('Assets/Scripts/BookshelfInfinity.cs')
ALAS = leer('Assets/Scripts/CatElectricWings.cs')
PARACAIDAS = leer('Assets/Scripts/RooftopArrival.cs')
ATAQUE = leer('Assets/Scripts/PlayerAttack.cs')
LOTO = leer('Assets/Scripts/LotusSpriteFactory.cs')
CONFETI = leer('Assets/Scripts/EggConfetti.cs')
TIENDA = leer('Assets/Scripts/QuickShopBar.cs')
MENU = leer('Assets/Scripts/MenuPanelUI.cs')
PLACA = leer('Assets/Scripts/AbilityHudArt.cs')
CREDITOS = leer('Assets/Scripts/ProjectCreditsMenu.cs')
RESENIAS = leer('Assets/Scripts/ProjectReviewsMenu.cs')
COMPILA = leer('Tools/compile.sh')

print('=' * 74)
print('EL VUELO DEL INFINITO, EL LOTO, EL PARACAIDAS Y LA PLACA')
print('=' * 74)


# ====================================================== 1. el vuelo
print('')
print('1. El infinito se va volando')

SUBE = numero(INFINITO, 'FlightRise')
DURA = numero(INFINITO, 'FlightSeconds')
QUIETO = numero(INFINITO, 'LitBeatSeconds')

# El ancho del simbolo sale del juego: media fila de candados, que son tres
# iconos de 0.4 separados 0.4 (ver `LevelExitDoor.LockRowWidth`).
PUERTA = leer('Assets/Scripts/LevelExitDoor.cs')
ESCALA = numero(PUERTA, 'lockIconScale', 0.4)
SEPARA = numero(PUERTA, 'lockIconSpacing', 0.4)
FILA = 2 * SEPARA + ESCALA
LOBULO = FILA * 0.5

if None in (SUBE, DURA, QUIETO):
    chequear(False, 'faltan los numeros del vuelo en BookshelfInfinity')
else:
    alto = SUBE * LOBULO * 2.0

    # Las alas miden su propia velocidad y aletean mas rapido cuanto mas
    # rapido van: `InverseLerp(0.3, 5, velocidad)` entre 2.25 y 4.2 aleteos
    # por segundo. O sea que "efecto de movimiento" no se pide: se consigue
    # acelerando.
    piso = numero(ALAS, 'motion = Mathf.MoveTowards', None)  # no aplica
    lento, rapido = 0.3, 5.0
    m = re.search(r'InverseLerp\(([\d.]+)f,\s*([\d.]+)f,\s*speed\)', ALAS)
    if m:
        lento, rapido = float(m.group(1)), float(m.group(2))

    cadencias = re.search(r'Mathf\.Lerp\(([\d.]+)f,\s*([\d.]+)f, motion\)', ALAS)
    cad_min = float(cadencias.group(1)) if cadencias else 2.25
    cad_max = float(cadencias.group(2)) if cadencias else 4.2

    def velocidad(t, cuadratico):
        """Unidades por segundo en el instante t del vuelo."""
        dt = 1.0 / 60.0
        a, b = min(1.0, t / DURA), min(1.0, (t + dt) / DURA)
        f = (lambda x: x * x) if cuadratico else (lambda x: x)
        return alto * (f(b) - f(a)) / dt

    def aleteo(v):
        t = min(1.0, max(0.0, (v - lento) / (rapido - lento)))
        return cad_min + (cad_max - cad_min) * t

    v0, vfin = velocidad(0.0, True), velocidad(DURA - 0.02, True)

    print('   sube %.1f unidades en %.1f s, despues de %.1f s quieto y prendido'
          % (alto, DURA, QUIETO))
    print('   arranca a %.2f u/s y termina a %.1f u/s' % (v0, vfin))
    print('   el aleteo va de %.2f a %.2f por segundo' % (aleteo(v0), aleteo(vfin)))

    chequear(v0 < lento,
             'el despegue arranca a %.2f u/s, por encima del umbral de %.2f: '
             'las alas ya empezarian aleteando rapido y no se notaria que '
             'acelera' % (v0, lento))
    chequear(vfin > rapido,
             'el vuelo termina a %.1f u/s y las alas saturan recien en %.1f: '
             'nunca llegarian al aleteo maximo' % (vfin, rapido))
    chequear(aleteo(vfin) - aleteo(v0) > 1.5,
             'el aleteo apenas cambia durante el vuelo: no hay efecto de '
             'movimiento')

    # --- CONTROL A: subiendo a velocidad pareja no hay aceleracion que mostrar.
    lv0, lvfin = velocidad(0.0, False), velocidad(DURA - 0.02, False)
    chequear(abs(aleteo(lvfin) - aleteo(lv0)) < 0.1,
             'CONTROL A: con una subida pareja el aleteo tendria que quedarse '
             'quieto y cambio %.2f' % abs(aleteo(lvfin) - aleteo(lv0)))
    print('   CONTROL A: subiendo parejo el aleteo queda clavado en %.2f —sin'
          % aleteo(lv0))
    print('   aceleracion no hay efecto de movimiento que ver')

CODIGO_INF = sin_comentarios(INFINITO)

chequear('CatElectricWings.Attach(ring' in CODIGO_INF,
         'el infinito no usa las alas del gato')
chequear('StartCoroutine(FlyAway())' in CODIGO_INF,
         'nadie arranca el vuelo')
chequear('if (!sentOff)' in CODIGO_INF,
         'el vuelo no esta protegido contra repetirse: el circuito puede '
         'volver a cerrarse si sacan y reponen un libro')

# --- CONTROL B: sin el guardia, el anillo vuelve a aparecer.
chequear('if (flewAway) return;' in CODIGO_INF,
         'CONTROL B: falta el guardia en Update; `EnsureRing` reconstruiria '
         'el simbolo apenas se apague el que se fue volando')
orden_guardia = CODIGO_INF.find('if (flewAway) return;')
orden_ensure = CODIGO_INF.find('if (!EnsureRing()) return;')
chequear(orden_guardia != -1 and orden_ensure != -1
         and orden_guardia < orden_ensure,
         'el guardia esta DESPUES de `EnsureRing`, que es justo el que '
         'reconstruye el anillo')

# El cable fijo a los candados es "la electricidad azul continua" del pedido:
# tiene que estar prendido ANTES de despegar y apagarse al final.
cierre = CODIGO_INF[CODIGO_INF.find('private void Close()'):]
cierre = cierre[:cierre.find('private IEnumerator FlyAway')]
chequear('lockBolt.enabled = true;' in cierre,
         'el infinito despega sin haberse prendido la corriente fija')
print('   prende la corriente a los candados, espera, y recien ahi despega')


# ====================================================== 2. el paracaidas
print('')
print('2. Colgado del paracaidas no se dispara')

CODIGO_PARA = sin_comentarios(PARACAIDAS)
CODIGO_ATAQUE = sin_comentarios(ATAQUE)

chequear('public static bool IsFalling => falling && TutorialLevel.IsActive;'
         in CODIGO_PARA,
         'la bandera de la caida no cuelga del tutorial: si la corrutina se '
         'cortara, el jugador quedaria sin poder disparar para siempre')
chequear('falling = true;' in CODIGO_PARA and 'falling = false;' in CODIGO_PARA,
         'la bandera no se prende o no se apaga')

# Se apaga cuando aterriza el JUGADOR, no cuando termina de bajar el gato.
tramo = CODIGO_PARA[CODIGO_PARA.find('falling = true;'):]
apaga = tramo.find('falling = false;')
gato = tramo.find('CatLandingDuration')
chequear(apaga != -1 and gato != -1 and apaga < gato,
         'el arco se desbloquea recien despues de que aterriza el gato: el '
         'jugador se queda plantado mirando bajar a otro')

chequear('RooftopArrival.IsFalling' in CODIGO_ATAQUE,
         'PlayerAttack no mira la caida')

# Y va en la lista que YA existe, no en un candado nuevo al lado.
linea = [l for l in CODIGO_ATAQUE.splitlines()
         if 'RooftopArrival.IsFalling' in l]
chequear(linea and 'PlayerInputLock.IsLocked' in linea[0],
         'la caida se pregunta en un candado aparte en vez de sumarse a la '
         'lista de "no se apunta" que ya existia')

# --- CONTROL C: la daga NO se bloquea. Si tambien se apagara, el pedido
# ("solo dagazos") quedaria al reves.
MELEE = sin_comentarios(leer('Assets/Scripts/PlayerMelee.cs'))
chequear('RooftopArrival' not in MELEE,
         'CONTROL C: la caida tambien bloquea la daga, y el pedido es que '
         'durante la caida se pueda dar dagazos')
print('   las flechas se bloquean, la daga no   OK')


# ====================================================== 3. el loto
print('')
print('3. La flor de loto del confeti')

arte = re.findall(r'"([.#]{16})"', LOTO)
chequear(len(arte) == 16, 'el dibujo del loto no es de 16 x 16')

if len(arte) == 16:
    for i, fila in enumerate(arte):
        chequear(fila == fila[::-1],
                 'la fila %d del loto no es simetrica: una flor torcida se '
                 'lee como un error de dibujo' % i)

    pintados = sum(f.count('#') for f in arte)
    chequear(90 < pintados < 190,
             'el loto pinta %d de los 256 pixeles: o es una mancha o no se '
             've' % pintados)

    # TRES PETALOS ARRIBA. Es lo que separa una flor de una mancha: en la
    # banda alta tiene que haber tres grupos de pixeles con hueco entre
    # ellos, no uno solo.
    def grupos(fila):
        return len([g for g in re.split(r'\.+', fila) if g])

    banda = [grupos(f) for f in arte[4:8]]
    chequear(max(banda) >= 3,
             'en la parte alta del loto nunca hay tres petalos separados: se '
             'lee como una mancha (grupos por fila: %s)' % banda)

    # Y abajo se cierran en uno solo: eso es lo que los hace una flor y no
    # tres cosas sueltas.
    chequear(grupos(arte[10]) == 1 and grupos(arte[12]) == 1,
             'los petalos no se cierran en una base: quedan tres manchas '
             'sueltas')

    print('   %d pixeles, simetrico, %d petalos arriba y base cerrada abajo'
          % (pintados, max(banda)))

    # --- CONTROL D: la carita de gato que reemplaza NO pasa la prueba de los
    # tres petalos, que es lo que distingue una flor de una cabeza.
    gato_arte = [
        '..............',
        '.....##...##..',
    ]
    chequear(max(grupos(f) for f in gato_arte) < 3,
             'CONTROL D: la prueba de los tres petalos tambien la pasaria una '
             'cabeza de gato: no esta midiendo que sea una flor')
    print('   CONTROL D: dos orejas dan 2 grupos, no 3: la prueba distingue')

chequear('Color.white' in LOTO,
         'el loto no se dibuja en blanco: no se podria teñir de colores')

CODIGO_CONFETI = sin_comentarios(CONFETI)
# EL MATERIAL POR FORMA SE FUE, y esta bien: desde que una misma explosion
# mezcla tres dibujos (ver `Tools/sim_confeti_de_tres.py`), las cuatro piezas
# viven en un atlas y lo que elige la forma de cada particula son sus UV. Un
# material por forma habria sido tres mallas para una sola celebracion.
chequear('AtlasDeConfeti' in CODIGO_CONFETI,
         'las formas del confeti no comparten un atlas')
chequear('uv[qv] = origin;' in CODIGO_CONFETI,
         'la forma de cada particula no sale de sus UV')
chequear('obj.SetActive(false);' in CODIGO_CONFETI,
         'el objeto se crea encendido, asi que `Awake` pide el material antes '
         'de que le digan si es flor: saldrian gatos siempre')
chequear('EggConfetti.BurstLotus' in sin_comentarios(TIENDA),
         'la compra de habilidad no estalla en lotos')

# Los gatos se quedan donde son del gato.
for archivo, nombre in ((leer('Assets/Scripts/SecretEgg.cs'), 'el huevo'),
                        (leer('Assets/Scripts/RooftopTutorial.cs'),
                         'la despedida del Gato')):
    chequear('EggConfetti.Burst(' in sin_comentarios(archivo),
             '%s dejo de estallar en gatos, y ahi los gatos son el chiste'
             % nombre)
print('   el huevo y la despedida del Gato siguen con gatos   OK')


# ====================================================== 4. la placa
print('')
print('4. El menu con la placa del HUD')

CODIGO_MENU = sin_comentarios(MENU)

chequear('internal static void StylePlate' in PLACA,
         'la forma de poner la placa no vive al lado de la placa')

for marco in ('MedievalMenuArt.Panel', 'MedievalMenuArt.Header',
              'MedievalMenuArt.Slot', 'MedievalMenuArt.Button'):
    chequear(marco not in CODIGO_MENU,
             'el menu sigue usando `%s`, que es el marco del lenguaje viejo'
             % marco)

chequear(CODIGO_MENU.count('AbilityHudArt.StylePlate(') >= 4,
         'no todos los containers del menu usan la placa: hay %d'
         % CODIGO_MENU.count('AbilityHudArt.StylePlate('))

chequear('AbilityHudArt.StylePlate' in sin_comentarios(CREDITOS),
         'el boton de creditos, que vive adentro del panel, quedo con el '
         'estilo viejo')
chequear('AbilityHudArt.StylePlate' in sin_comentarios(RESENIAS),
         'el boton de reseñas, que vive adentro del panel, quedo con el '
         'estilo viejo')

# EL ACENTO SE MUDA AL ICONO. Teñir la placa de cada boton es justo lo
# contrario de "todos al mismo color".
chequear('AddButtonIcon(rect, icon, tint)' in CODIGO_MENU,
         'el color de cada boton no viaja al icono')
chequear('icon.color = tint;' in CODIGO_MENU,
         'el icono no recibe el acento: se perderia el rojo del salir')

# --- CONTROL E: la placa de los botones NO puede ir teñida.
chequear('StylePlate(image, AbilityHudArt.PlateOn)' in CODIGO_MENU,
         'CONTROL E: las placas de los botones salen teñidas de su color, que '
         'es lo contrario del pedido')
print('   placas iguales, acento en el icono   OK')


# ====================================================== 5. el verificador
print('')
print('5. El verificador mira el proyecto donde vive')

chequear('C:/Users/EdsonPc/Desktop' not in COMPILA,
         'compile.sh tiene la ruta del proyecto escrita a mano: puede volver '
         'a compilar una copia vieja y decir OK sin haber leido lo que se '
         'acaba de tocar')
chequear('BASH_SOURCE' in COMPILA,
         'compile.sh no deriva el proyecto de su propia ubicacion')
chequear('Unity.TextMeshPro.dll' in COMPILA,
         'compile.sh no referencia TextMeshPro: los scripts que lo usan '
         'tiran CS0246 y el lote se lee como roto sin estarlo')
print('   la ruta sale de BASH_SOURCE y TextMeshPro esta referenciado   OK')


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - el infinito se va volando con las alas del gato acelerando,')
print('colgado del paracaidas solo hay daga, la habilidad estalla en lotos y')
print('el menu entero usa la chapa oxidada del HUD')
