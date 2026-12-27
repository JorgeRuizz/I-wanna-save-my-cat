# -*- coding: utf-8 -*-
"""El dorado de la compra y el aviso de la barra morada.

Los dos pedidos de este lote:

  1. "Al empezar nivel 1 empieza explicando la barra morada cuando eso no
     deberia aparecer hasta que aparezca por primera vez dicha barra morada
     (al estar desconectado la primera vez del lazo electrico con el centro)."

  2. "Son muchas monedas, mejor hay que empaquetarlas de 3 en 3 hasta 30 o de
     5 en 5 despues de 30 y deben transferirse mas lento (...) para poder ver
     bien el parpadeo dorado del player con un intervalo fijo pero que se note
     que esta parpadeando en dorado; porque cuando son muchas monedas parece
     dorado fijo casi, y ademas (...) la tonalidad del dorado sobre sprite de
     player morado casi no se nota."

Lo que se mide aca, en orden: en cuantos paquetes queda cada precio REAL del
juego (leidos del prefab, no inventados), como se ve el parpadeo que resulta,
si el dorado se distingue sobre el morado de verdad del mago (leido del PNG) y
si el aviso de la barra puede volver a salir con la barra invisible.

Correr: python Tools/sim_dorado_de_compra.py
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
    """El codigo sin sus comentarios.

    Los comentarios de este proyecto CITAN el codigo que explican, asi que una
    busqueda cruda encuentra la cita y no el codigo. Ya paso varias veces."""
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    return re.sub(r'//[^\r\n]*', '', texto)


BAR = leer('Assets/Scripts/QuickShopBar.cs')
STREAM = leer('Assets/Scripts/QuickShopCoinStream.cs')
OVERLAY = leer('Assets/Scripts/PurchaseGoldOverlay.cs')
FEEDBACK = leer('Assets/Scripts/HitFeedback.cs')
PULL = leer('Assets/Scripts/StaticPullAbility.cs')
BARRAS = leer('Assets/Scripts/LassoStatusBars.cs')
PREFAB = leer('Assets/Prefabs/GameManager.prefab')
SETTINGS = leer('ProjectSettings/GraphicsSettings.asset')


def constante(texto, nombre, archivo):
    m = re.search(nombre + r'\s*=\s*(-?[\d.]+)f?\s*;', sin_comentarios(texto))
    if m is None:
        print('   FALLA: no se encontro `%s` en %s' % (nombre, archivo))
        fallas.append('falta ' + nombre)
        return None
    return float(m.group(1))


print('=' * 74)
print('EL DORADO DE LA COMPRA Y EL AVISO DE LA BARRA MORADA')
print('=' * 74)

# ============================================================ los numeros
INTERVALO = constante(STREAM, 'PacketInterval', 'QuickShopCoinStream')
PULSO = constante(OVERLAY, 'PulseSeconds', 'PurchaseGoldOverlay')
TOPE = constante(BAR, 'MaxCoinPackets', 'QuickShopBar')
VUELO = constante(STREAM, 'FlightTime', 'QuickShopCoinStream')

if None in (INTERVALO, PULSO, TOPE, VUELO):
    print('sin los numeros no hay nada que medir')
    sys.exit(1)

TOPE = int(TOPE)


# ====================================================== los precios de verdad
def precios_reales():
    """Todos los precios que la tienda rapida puede llegar a cobrar.

    Se leen del prefab y no del .cs: los `[SerializeField]` del codigo son solo
    el valor por defecto, y el que manda es el serializado (`playerHpCostGrowth`
    es 1.2 en el prefab y 1.3 en el codigo). Cambiar el .cs no cambia el juego;
    eso ya mordio antes en este proyecto."""
    niveles = int(re.search(r'maxUpgradeLevel:\s*(\d+)', PREFAB).group(1))

    bases = dict(re.findall(r'(\w+)BaseCost:\s*(\d+)', PREFAB))
    saltos = dict(re.findall(r'(\w+)CostGrowth:\s*([\d.]+)', PREFAB))

    costos = set()
    for nombre, base in bases.items():
        salto = saltos.get(nombre)
        if salto is None:
            costos.add(int(base))          # precio plano, sin niveles
            continue
        for compras in range(niveles):
            costos.add(int(round(int(base) * float(salto) ** compras)))

    return niveles, sorted(c for c in costos if c > 0)


NIVELES, COSTOS = precios_reales()

print('')
print('1. Los precios que la tienda puede cobrar')
print('   %d mejoras distintas, de %d a %d monedas, con %d niveles cada una'
      % (len(COSTOS), COSTOS[0], COSTOS[-1], NIVELES))


# ========================================================== el reparto
def repartir(costo, tope=None):
    """Lo mismo que `QuickShopBar.SplitIntoPackets`."""
    tope = TOPE if tope is None else tope
    bulto = 3 if costo <= 30 else 5
    paquetes = min(max(int(math.ceil(costo / float(bulto))), 1), tope)
    return paquetes, int(math.ceil(costo / float(paquetes)))


def medir(llegadas, pulso):
    """Cuantos destellos distintos se ven, cuanto del tiempo esta dorado y
    cuanto dura todo."""
    fin = llegadas[-1] + pulso
    paso = 0.002
    t, encendido, destellos, antes = 0.0, 0.0, 0, False
    while t <= fin:
        on = any(a <= t < a + pulso for a in llegadas)
        if on and not antes:
            destellos += 1
        if on:
            encendido += paso
        antes = on
        t += paso
    return destellos, encendido / fin, fin


print('')
print('2. El reparto del precio, de a 3 hasta 30 y de a 5 despues')

muestra = [10, 15, 24, 30, 31, 50, 62, 106, 159, COSTOS[-1]]
for costo in muestra:
    paquetes, por_paquete = repartir(costo)
    cobrado = min(costo, paquetes * por_paquete)
    marca = '' if cobrado == costo else '   <-- NO CIERRA'
    print('   %5d monedas -> %2d paquetes de %-4d (cobra %d)%s'
          % (costo, paquetes, por_paquete, cobrado, marca))

for costo in COSTOS:
    paquetes, por_paquete = repartir(costo)

    chequear(min(costo, paquetes * por_paquete) == costo,
             'un precio de %d no termina de cobrarse: %d paquetes de %d'
             % (costo, paquetes, por_paquete))
    chequear(por_paquete >= 1,
             'un precio de %d reparte paquetes vacios' % costo)
    chequear(paquetes <= TOPE,
             'un precio de %d pasa el tope de paquetes' % costo)

    # LA REGLA PEDIDA, donde el tope todavia no la pisa.
    if costo <= 30:
        chequear(paquetes == int(math.ceil(costo / 3.0)),
                 'hasta 30 los paquetes tienen que ser de a 3, y %d dio %d'
                 % (costo, paquetes))
    elif int(math.ceil(costo / 5.0)) <= TOPE:
        chequear(paquetes == int(math.ceil(costo / 5.0)),
                 'pasados los 30 los paquetes tienen que ser de a 5, y %d dio '
                 '%d' % (costo, paquetes))

print('   30 cae en 10 paquetes de 3 y 50 en 10 de 5: la regla pedida da diez')
print('   viajes en sus dos mitades, y el tope de %d es ese mismo numero' % TOPE)


# ========================================================== el parpadeo
print('')
print('3. El parpadeo que se ve')

peor_duty, peor_dur = 0.0, 0.0
for costo in COSTOS:
    paquetes, _ = repartir(costo)
    llegadas = [i * INTERVALO + VUELO for i in range(paquetes)]
    destellos, duty, dur = medir(llegadas, PULSO)

    chequear(destellos == paquetes,
             'con un precio de %d se mandan %d paquetes pero se ven %d '
             'destellos: se estan fundiendo' % (costo, paquetes, destellos))
    chequear(duty <= 0.75,
             'con un precio de %d el personaje esta dorado el %d%% del '
             'tiempo: eso es dorado fijo, no parpadeo' % (costo, duty * 100))
    chequear(dur <= 2.6,
             'un precio de %d tarda %.1f s en transferirse' % (costo, dur))

    peor_duty = max(peor_duty, duty)
    peor_dur = max(peor_dur, dur)

hueco = INTERVALO - PULSO
chequear(hueco >= 0.10,
         'entre destello y destello quedan %d ms de oscuro: por debajo de eso '
         'no se lee el corte' % (hueco * 1000))
chequear(PULSO >= 0.10,
         'el destello dura %d ms: demasiado corto para verlo' % (PULSO * 1000))

print('   destello %d ms, hueco %d ms, dorado el %d%% del tiempo como maximo'
      % (PULSO * 1000, hueco * 1000, peor_duty * 100))
print('   la compra mas cara tarda %.1f s' % peor_dur)

# --- CONTROL A: como estaba, una moneda por punto del precio.
viejo_costo = 50
viejo_intervalo = min(0.07, 1.5 / max(1, viejo_costo - 1))
viejas = [i * viejo_intervalo + VUELO for i in range(viejo_costo)]
viejos_destellos, viejo_duty, _ = medir(viejas, 0.13)
chequear(viejos_destellos == 1,
         'CONTROL A: con el reparto viejo las %d monedas tendrian que fundirse '
         'en un solo destello y dieron %d: la prueba no esta midiendo nada'
         % (viejo_costo, viejos_destellos))
print('   CONTROL A: moneda por moneda, %d monedas cada %d ms -> UN destello de'
      % (viejo_costo, viejo_intervalo * 1000))
print('   punta a punta (dorado el %d%% del tiempo, y el resto es el vuelo de'
      % (viejo_duty * 100))
print('   la primera): eso es el dorado fijo que se reporto')

# --- CONTROL B: la regla pedida sin tope, en el precio mas caro.
sin_tope, _ = repartir(COSTOS[-1], tope=10 ** 9)
dur_sin_tope = (sin_tope - 1) * INTERVALO + VUELO + PULSO
chequear(dur_sin_tope > 10.0,
         'CONTROL B: sin tope, %d monedas tendrian que tardar una eternidad y '
         'tardan %.1f s' % (COSTOS[-1], dur_sin_tope))
print('   CONTROL B: sin tope, %d monedas serian %d paquetes y %.0f s'
      % (COSTOS[-1], sin_tope, dur_sin_tope))

# --- CONTROL C: un destello tan largo como el intervalo.
pegados, duty_pegado, _ = medir(
    [i * INTERVALO + VUELO for i in range(10)], INTERVALO)
chequear(pegados == 1,
         'CONTROL C: con el destello durando lo mismo que el intervalo los 10 '
         'tendrian que fundirse en uno y dieron %d' % pegados)
print('   CONTROL C: destello = intervalo -> los 10 se funden en UNO (dorado el')
print('   %d%%), que es lo que pasa con un hueco de 0 ms' % (duty_pegado * 100))


# ====================================================== el dorado sobre el morado
print('')
print('4. El dorado sobre el morado de verdad del mago')


def pixeles_del_mago():
    """Todos los pixeles opacos de la hoja de caminata, con su repeticion.

    SE MIRA EL DIBUJO ENTERO y no un color elegido a dedo. El mas repetido es
    el contorno oscuro y el pelo ya tiene brillos dorados antes de la
    compra. Lo que decide si el efecto "se nota" es como se lee el
    personaje completo, o sea el promedio pesado por cuantas veces aparece
    cada color."""
    try:
        from PIL import Image
    except ImportError:
        return None

    # Resolver la misma caminata que usa la escena evita probar una hoja archivada.
    escena = leer('Assets/Scenes/SampleScene.unity')
    ref = re.search(r'walkDownSheet: \{fileID: \d+, guid: ([0-9a-f]{32})', escena)
    if not chequear(ref, 'no se encontró walkDownSheet en la escena'):
        return None
    carpeta = os.path.join(RAIZ, 'Assets', '1 Characters', '3')
    ruta = next((os.path.join(carpeta, f[:-5]) for f in os.listdir(carpeta)
                 if f.endswith('.png.meta') and 'guid: ' + ref.group(1)
                 in leer(os.path.join(carpeta, f))), None)
    if not chequear(ruta and os.path.isfile(ruta), 'falta la caminata activa del mago'):
        return None

    hoja = Image.open(ruta).convert('RGBA')
    cuenta = {}
    for r, g, b, a in hoja.getdata():
        if a < 250:
            continue
        clave = (r, g, b)
        cuenta[clave] = cuenta.get(clave, 0) + 1

    return cuenta or None


def luz(color):
    r, g, b = color
    return (0.299 * r + 0.587 * g + 0.114 * b) / 255.0


def color_del_cs(texto, nombre):
    m = re.search(nombre + r'\s*=\s*new Color\(([\d.f]+),\s*([\d.f]+),\s*([\d.f]+)',
                  sin_comentarios(texto))
    if m is None:
        return None
    return tuple(float(g.replace('f', '')) * 255 for g in m.groups())


PIXELES = pixeles_del_mago()
DORADO = color_del_cs(OVERLAY, 'Gold')

if PIXELES is None:
    print('   (sin PIL o sin la hoja: no se puede medir el morado)')
elif DORADO is None:
    chequear(False, 'no se encontro el dorado en PurchaseGoldOverlay')
else:
    # TEÑIR MULTIPLICA: es lo que hace `SpriteRenderer.color`.
    def tenir(color):
        """Lo que hace `SpriteRenderer.color`: multiplicar."""
        return tuple(color[i] * DORADO[i] / 255.0 for i in range(3))

    total = sum(PIXELES.values())
    antes = sum(luz(c) * n for c, n in PIXELES.items()) / total
    tenido = sum(luz(tenir(c)) * n for c, n in PIXELES.items()) / total
    silueta = luz(DORADO)

    print('   %d pixeles opacos en la hoja de caminata' % total)
    print('   el mago se lee con luz %.2f; teñido de dorado, %.2f'
          % (antes, tenido))
    print('   la silueta lo deja en %.2f, rgb%s'
          % (silueta, tuple(int(c) for c in DORADO)))

    # --- CONTROL D: teñir NO PUEDE verse dorado. Si esta prueba pasa, el
    # arreglo entero sobra.
    # --- CONTROL D: teñir NO PUEDE aclarar NI UN PIXEL. Es la propiedad que
    # hace inutil cualquier eleccion de dorado, y por lo tanto la que obliga a
    # dibujar encima en vez de teñir. Si esta prueba pasara, el arreglo sobra.
    aclarado = [c for c in PIXELES if luz(tenir(c)) > luz(c) + 1e-9]
    chequear(not aclarado,
             'CONTROL D: teñir de dorado aclaro %d de los %d colores del mago, '
             'y multiplicar no puede aclarar ninguno: la medicion esta mal '
             'hecha' % (len(aclarado), len(PIXELES)))
    chequear(tenido <= antes,
             'CONTROL D: el mago teñido de dorado tendria que quedar igual o '
             'mas oscuro que sin teñir')
    chequear(silueta - tenido > 0.5,
             'la silueta no levanta lo suficiente sobre el teñido (%.2f contra '
             '%.2f): el cambio no se iba a notar' % (silueta, tenido))

    print('   CONTROL D: de los %d colores del dibujo, el teñido no aclara'
          % len(PIXELES))
    print('   NI UNO —multiplicar nunca aclara—: por eso el dorado tenia que')
    print('   dibujarse encima. La silueta levanta %.2f de luz, %.1f veces lo'
          % (silueta - tenido, silueta / max(0.001, tenido)))
    print('   que se leia teñido')


# ====================================================== el aviso de la barra
print('')
print('5. El aviso de la barra morada')


def partida_del_piso_1(regla):
    """Un minuto del piso 1, cuadro a cuadro.

    El jugador cae enganchado al Centro —tension en cero— y recien al rato se
    suelta y la tension empieza a subir. Devuelve en que segundo sale el aviso
    y si la barra estaba en pantalla en ese momento."""
    tension = 0.0
    salio = None
    t, paso = 0.0, 1.0 / 60.0
    while t < 60.0:
        conectado = t < 20.0          # se suelta a los 20 s
        tension = max(0.0, tension - paso * 0.08) if conectado \
            else min(1.0, tension + paso * 0.05)

        barra_visible = tension > 0.001

        if salio is None and regla(conectado, barra_visible):
            salio = (t, barra_visible)

        t += paso

    return salio


nueva = partida_del_piso_1(lambda conectado, visible: visible)
vieja = partida_del_piso_1(lambda conectado, visible: conectado)

chequear(nueva is not None and nueva[1],
         'el aviso no sale nunca o sale con la barra invisible')
print('   la regla nueva avisa a los %.1f s, con la barra en pantalla'
      % nueva[0])

# --- CONTROL E: la regla vieja —el enganche— avisaba con la barra invisible.
chequear(vieja is not None and not vieja[1],
         'CONTROL E: la regla vieja tendria que avisar con la barra todavia '
         'invisible, y no lo hizo: el modelo no reproduce el bug')
print('   CONTROL E: la regla vieja avisaba a los %.1f s, con la barra todavia'
      % vieja[0])
print('   invisible (tension en cero) — que es el bug reportado')


# ====================================================== la forma del codigo
print('')
print('6. La forma del codigo')

CODIGO_PULL = sin_comentarios(PULL)
CODIGO_BARRAS = sin_comentarios(BARRAS)
CODIGO_BAR = sin_comentarios(BAR)
CODIGO_FEEDBACK = sin_comentarios(FEEDBACK)

chequear('if (connected) ExplainTensionOnce();' not in CODIGO_PULL,
         'el aviso lo sigue disparando el enganche del lazo')
chequear('ExplainTensionOnce();' in CODIGO_BARRAS,
         'la barra no pide su propia explicacion')

# Y la pide COLGADO de la misma condicion que la dibuja: eso es lo que no
# pueden volver a desfasarse.
tramo = CODIGO_BARRAS[CODIGO_BARRAS.find('showTension'):]
chequear(re.search(r'if \(showTension\) StaticPullAbility\.ExplainTensionOnce',
                   tramo) is not None,
         'el aviso no cuelga de `showTension`: podria volver a salir con la '
         'barra apagada')

chequear('PacketsArrived < purchase.packets' in CODIGO_BAR,
         'la compra se sigue cerrando contando monedas y no paquetes')
chequear('CoinsFor(coinStream.PacketsSent' in CODIGO_BAR,
         'el saldo en pantalla no se convierte de paquetes a monedas')
chequear('for (int i = previousArrivals; i < coinStream.PacketsArrived; i++)'
         in CODIGO_BAR,
         'el destello no se dispara una vez por paquete')
chequear('CoinsSent' not in CODIGO_BAR and 'CoinsArrived' not in CODIGO_BAR,
         'quedo alguna cuenta en monedas hablandole al vuelo, que ahora '
         'cuenta paquetes')

chequear('PurchaseGoldOverlay.Pulse(gameObject)' in CODIGO_FEEDBACK,
         'el destello no pide la silueta dorada')
chequear('PurchaseGoldOverlay.Stop(gameObject)' in CODIGO_FEEDBACK,
         'la silueta no se apaga al cancelar la compra')
chequear('PaintPurchaseFlash' in CODIGO_FEEDBACK,
         'se fue el teñido de reserva: sin shader no quedaria ninguna señal')

chequear('Custom/SpriteSolidTint' in OVERLAY,
         'la silueta no usa el shader del color plano')
chequear(os.path.exists(os.path.join(RAIZ, 'Assets', 'Shaders',
                                     'SpriteSolidTint.shader')),
         'falta el shader SpriteSolidTint')

# EL SHADER TIENE QUE IR SIEMPRE EN EL BUILD. Se busca por nombre y ningun
# material lo referencia, asi que sin esto el build lo deja afuera y la
# silueta sale rosa.
meta = leer('Assets/Shaders/SpriteSolidTint.shader.meta')
guid = re.search(r'guid:\s*([0-9a-f]+)', meta).group(1)
chequear(guid in SETTINGS,
         'el shader no esta en m_AlwaysIncludedShaders: en el build saldria el '
         'rosa de shader perdido')
print('   el shader va siempre incluido (guid %s...)' % guid[:8])

orden = re.search(r'OrderAbove = (\d+)', sin_comentarios(OVERLAY))
chequear(orden is not None and int(orden.group(1)) > 2,
         'la silueta no se dibuja por encima del arco, que va a orden + 2')

print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - el precio vuela en paquetes de 3 y de 5, el personaje')
print('parpadea dorado %d ms de cada %d, el dorado tapa al morado en vez de'
      % (PULSO * 1000, INTERVALO * 1000))
print('multiplicarlo, y la barra morada se explica recien cuando se ve')
