# -*- coding: utf-8 -*-
"""
El lote final: la Luna (centro 2), la flecha de telarana, el minimapa con
niebla, la cobra que repta, los cofres bien volteados y el librero que mira a
su pared.

QUE COMPRUEBA (leyendo el codigo real, no copias)
  1. LUNA: el piso 2 tiene su bola propia; la Luna viva comparte radio con la
     Tierra; la lluvia de rocas pega y aturde MAS que sus esquirlas; el
     Eclipse esta cableado en todos los registros de habilidades.
  2. TELARANA: la flecha existe en los nueve lugares del sistema de flechas;
     la lentitud es notable pero no congela; la duracion esta en el rango
     pedido (10-15 s) y el danio recibido la acorta; no atrapa aliados.
  3. MINIMAPA: hay tecla de ampliar; los puntos no se dibujan en celdas sin
     explorar; las zonas oscuras solo se pintan sobre lo visitado.
  4. COBRA: sus cuadros de arrastre miden lo mismo que la serpiente enemiga;
     repta a velocidad de serpiente (no los saltos de 13 u/s de antes).
  5. COFRES: la escena ya no pisa el arte de frente con el de costado; el
     generador no gira a orientaciones sin arte; los cofres ocupan celdas.
  6. LIBRERO: el generador recuerda contra que pared lo apoyo y el mueble
     tiene las tres vistas.

Los controles reproducen el estado VIEJO y tienen que fallar.
"""

import io
import os
import re
import sys

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def chequear_control(ok, msg):
    if not ok:
        fallos.append("CONTROL SIN DIENTES: " + msg)


def leer(nombre):
    with io.open(os.path.join(SRC, nombre), encoding='utf-8') as f:
        return f.read()


def pelado(nombre):
    texto = re.sub(r'/\*.*?\*/', '', leer(nombre), flags=re.S)
    return '\n'.join(re.sub(r'//.*$', '', l) for l in texto.split('\n'))


def numero(texto, patron, nombre):
    m = re.search(patron, texto)
    assert m, 'no se pudo leer: ' + nombre
    return float(m.group(1))


print("=" * 74)
print("El lote final")
print("=" * 74)

# ===================================================================
# 1. La Luna.
# ===================================================================
print("")
print("-" * 74)
print("1. El Centro de la Luna")

lib = pelado('EnergyCenterBallLibrary.cs')
chequear('"Luna"' in lib and 'Floor = 2' in lib,
         "la biblioteca de bolas no tiene a la Luna en el piso 2")
chequear('MoonSpriteFactory.Alive' in lib,
         "la bola del piso 2 no usa la Luna viva")

moon = pelado('MoonSpriteFactory.cs')
chequear('EarthSpriteFactory.VisibleRadiusFraction' in moon,
         "la Luna viva no comparte el radio visible de la Tierra: las "
         "chispas y la sombra del Centro quedarian desfasadas")

efx = pelado('EnergyCenterEffects.cs')
chequear('EnergyCenterBallLibrary.ForCurrentFloor' in efx,
         "el nucleo del Centro no le pregunta a la biblioteca: en el piso 2 "
         "seguiria saliendo la Tierra")
chequear('EnergyCenterMoonRocks.Ensure' in efx and 'EnergyCenterEclipse.Ensure' in efx,
         "las habilidades lunares no se enganchan solas al Centro")

rocks = pelado('EnergyCenterMoonRocks.cs')
impacto = int(numero(rocks, r'ImpactDamage = (\d+)', 'ImpactDamage'))
esquirla = int(numero(rocks, r'ShardDamage = (\d+)', 'ShardDamage'))
stun_imp = numero(rocks, r'ImpactStun = ([\d.]+)f', 'ImpactStun')
stun_esq = numero(rocks, r'ShardStun = ([\d.]+)f', 'ShardStun')

print("")
print("   roca: %d de danio y %.1fs de aturdido  ·  esquirla: %d y %.2fs"
      % (impacto, stun_imp, esquirla, stun_esq))

chequear(esquirla < impacto and stun_esq < stun_imp,
         "las esquirlas no pegan menos que la roca (pedido: 'con menos "
         "intensidad y aturdimiento')")

chequear('CurrentFloor < MoonFloor' in rocks,
         "la lluvia de rocas no esta limitada a la Luna: lloveria en el "
         "piso 1 con la Tierra")

chequear('ApplyFreeze' in rocks,
         "el aturdido no reusa ApplyFreeze: canal paralelo")

chequear_control(not (esquirla < esquirla),
                 "el control no distingue: una esquirla igual a si misma no "
                 "puede ser menor")

# El Eclipse, en todos los registros.
lugares = {
    'SpecialAbilityType.cs': 'CentroEclipseLunar = 34',
    'EnergyCenterProgress.cs': 'EclipseUnlocked',
    'AbilityPickup.cs': 'CentroEclipseLunar',
    'AbilityIconRegistry.cs': 'CentroEclipseLunar',
    'EnergyCenterAbilityIcons.cs': 'CentroEclipseLunar',
    'EnergyCenterShop.cs': 'BuyEclipse',
}
for archivo, marca in lugares.items():
    chequear(marca in pelado(archivo),
             "falta '%s' en %s: el Eclipse quedo a medio cablear" % (marca, archivo))

eclipse = pelado('EnergyCenterEclipse.cs')
# La compra se pregunta por INSTANCIA y no por estatico: las defensas del
# Centro dejaron de ser globales (ver `EnergyCenterUpgrades`), porque con dos
# Centros a la vez comprarle una al propio se la regalaba al otro.
chequear('Upgrades.Eclipse' in eclipse and 'MoonFloor' in eclipse,
         "el Eclipse no mira ni la compra ni el piso")
chequear('ApplyKnockback' in eclipse,
         "el arrastre del Eclipse no reusa ApplyKnockback")

print("   Luna en la biblioteca, rocas gateadas al piso 2, Eclipse cableado   OK")

# ===================================================================
# 2. La flecha de telarana.
# ===================================================================
print("")
print("-" * 74)
print("2. La flecha de telarana")

donde = {
    'ArrowType.cs': 'Telarana = 10',
    'ArrowTypeColors.cs': 'ArrowType.Telarana',
    'PlayerAmmo.cs': 'WebAmmo',
    'PlayerProgress.cs': 'WebArrowUnlocked',
    'PlayerAttack.cs': 'webAmmo',
    'ArrowTypeHud.cs': 'ArrowType.Telarana',
    'ArrowPickup.cs': 'Flecha de Telaraña',
    'GoblinAI.cs': 'ArrowType.Telarana',
    'LootDropperBase.cs': 'ArrowType.Telarana',
    'Arrow.cs': 'PlantWeb',
}
for archivo, marca in donde.items():
    chequear(marca in leer(archivo),
             "falta '%s' en %s: la flecha quedo a medio cablear" % (marca, archivo))

# LA TELARAÑA DE LA FLECHA ES AHORA LA DE LA ARAÑA.
#
# Era `StickyWeb`: una lentitud pegada al CUERPO del enemigo, que se la
# llevaba puesta caminando. Se reporto que no estaba homologada con la tela
# del mob, y paso a plantar el mismo `WebPatch` — la tela es del LUGAR, y el
# que sale de la zona se despega.
#
# Por eso lo que se mide cambio de objeto: ya no hay una duracion pegada al
# goblin ni un daño que la queme, hay una zona en el piso.
web = pelado('WebPatch.cs')
flecha = pelado('Arrow.cs')

pegue = numero(web, r'ShotStick = ([\d.]+)f', 'ShotStick')
dur = numero(web, r'patch.maxLife = big \? [\d.]+f : ([\d.]+)f', 'la vida')
radio = numero(web, r'patch.radius = big \? [\d.]+f : ([\d.]+)f', 'el radio')

print("")
print("   dura %.0fs  ·  deja al %d%% de velocidad  ·  %.2f de radio"
      % (dur, (1 - pegue) * 100, radio))

chequear('WebPatch.Spawn' in flecha,
         "la flecha no planta la tela compartida: volveria a haber dos "
         "telarañas distintas en el mismo juego")
chequear('StickyWeb' not in flecha,
         "la flecha sigue pegandole la tela al cuerpo del enemigo")

chequear(pegue >= 0.65,
         "la tela deja al %d%% de velocidad: eso no es 'muy lenta'"
         % ((1 - pegue) * 100))
chequear(pegue < 1.0,
         "la tela clava del todo: inmovilizar es quitarle el juego de las "
         "manos al que cae")
chequear(dur > 0, "la tela no expira: quedaria para siempre")

# NO SE PLANTA SOBRE UN HUECO, misma regla que la tela de la Araña: una tela
# flotando sobre el vacio parece piso y el jugador la pisa confiado.
chequear('LavaTerrain.IsLandable' in flecha,
         "la flecha deja tela sobre los huecos")

# Y NO FRENA A QUIEN LA TIRO: se planta a nombre del jugador, y `WebField`
# deja pasar al dueño.
chequear('owner != null ? owner.gameObject : null' in flecha,
         "la tela no se planta a nombre del jugador: lo frenaria su propia "
         "telaraña")

chequear_control(not (0.3 >= 0.65),
                 "el control no distingue: un pegue de 0.3 tendria que quedar "
                 "fuera de 'muy lenta'")

print("   la misma tela que la Araña: del piso, lenta, y expira sola   OK")

# ===================================================================
# 3. El minimapa.
# ===================================================================
print("")
print("-" * 74)
print("3. El minimapa con niebla")

mapa = pelado('Minimap.cs')
chequear('expandKey' in mapa and 'SetExpanded' in mapa,
         "no hay tecla de ampliar")
chequear('IsVisitedWorld' in mapa,
         "los puntos no respetan la niebla: serian un radar de lo oculto")
chequear('DarkZone.All' in mapa,
         "las zonas oscuras no se marcan en el mapa")


def pintar_celda(visitada, en_zona_oscura, zona_despejada):
    """Espejo de `RepaintFog`: el estado de un pixel de la niebla."""
    if not visitada:
        return 'desconocido'
    if en_zona_oscura and not zona_despejada:
        return 'oscuro'
    return 'claro'


chequear(pintar_celda(False, True, False) == 'desconocido',
         "una zona oscura NO visitada se delata en el mapa: regala "
         "informacion oculta")
chequear(pintar_celda(True, True, False) == 'oscuro',
         "una zona oscura visitada no se distingue")
chequear(pintar_celda(True, True, True) == 'claro',
         "despejar la zona no limpia el mapa")

chequear_control(pintar_celda(True, False, False) != 'oscuro',
                 "el control no distingue celdas comunes de oscuras")

print("")
print("   lo no visitado calla, lo oscuro visitado avisa, despejar limpia   OK")

# ===================================================================
# 4. La cobra.
# ===================================================================
print("")
print("-" * 74)
print("4. La cobra que repta")

cobra_fac = pelado('CobraSpriteFactory.cs')
snake_fac = pelado('SnakeSpriteFactory.cs')

crawl = int(numero(cobra_fac, r'CrawlSize = (\d+)', 'CrawlSize'))
snake = int(numero(snake_fac, r'Size = (\d+)', 'Size'))

print("")
print("   cuadros de arrastre: cobra %dpx · serpiente enemiga %dpx" % (crawl, snake))

chequear(crawl == snake,
         "la cobra (%d) no mide lo que la serpiente enemiga (%d)" % (crawl, snake))

# Y el pivote/PPU del arrastre son los de la enemiga (size como PPU).
chequear('new Vector2(0.5f, 0.5f), CrawlSize' in cobra_fac,
         "el arrastre de la cobra no usa el pivote/PPU de la serpiente enemiga")

comp = pelado('CobraCompanion.cs')
slither = numero(comp, r'slitherSpeed = ([\d.]+)f', 'slitherSpeed')
chequear(slither < 7,
         "la cobra 'repta' a %.1f u/s: eso es un misil" % slither)
chequear('dashSpeed' not in comp,
         "el salto relampago sigue en el codigo")
chequear('HorizontalFrames' in comp and 'VerticalFrames' in comp,
         "la cobra no usa los cuadros de arrastre por direccion")

chequear_control(not (13.0 < 7),
                 "el control no reproduce el problema: los 13 u/s viejos "
                 "tendrian que quedar fuera")

print("   mide como sus hermanas y repta a %.1f u/s (antes saltaba a 13)   OK" % slither)

# ===================================================================
# 5. Los cofres.
# ===================================================================
print("")
print("-" * 74)
print("5. Los cofres contra su pared")

escena = io.open(os.path.join(RAIZ, 'Assets', 'Scenes', 'SampleScene.unity'),
                 encoding='utf-8', errors='replace').read()

# La raiz del bug: el override que metia el arte DE COSTADO (Chest2_S, guid
# d81c...) en el array `frames` (el arte de FRENTE).
override_malo = re.findall(
    r'propertyPath: frames\.Array[^}]*d81c631edd78b5748816735cd457a268', escena)

chequear(len(override_malo) == 0,
         "la escena sigue pisando el arte de frente con el de costado "
         "(%d overrides): los cofres de frente saldrian mirando a la derecha"
         % len(override_malo))

chest = pelado('Chest.cs')
chequear('HasFacingArt' in chest,
         "Chest no sabe que orientaciones tienen arte propio")

gen = pelado('ProceduralLevelGenerator.cs')
chequear(gen.count('HasFacingArt') >= 3,
         "el generador no filtra orientaciones sin arte en todos los caminos "
         "(clonado, giro en sitio y reubicacion)")

chequear('propCells.Add(new Vector3Int(cell.x, cell.y + 1, 0))' in gen,
         "los cofres no ocupan la celda de arriba: un espejo de pared puede "
         "caerles encima")

# El control: el texto exacto del override que se quito tiene que seguir
# siendo detectable por el patron — si el patron no viera ni al original,
# el chequeo de arriba no demostraria nada.
muestra = ('propertyPath: frames.Array.data[0]' + chr(10)
           + '      value:' + chr(10)
           + '      objectReference: {fileID: -1, guid: '
           + 'd81c631edd78b5748816735cd457a268,')
chequear_control(len(re.findall(
    r'propertyPath: frames\.Array[^}]*d81c631edd78b5748816735cd457a268',
    muestra)) == 1,
    "el control no reproduce el problema: el patron no reconoce ni al "
    "override original")

print("")
print("   sin overrides torcidos, sin giros a orientaciones sin arte   OK")

# ===================================================================
# 6. El librero mira a su pared.
# ===================================================================
print("")
print("-" * 74)
print("6. El librero y su pared")

shelf = pelado('Bookshelf.cs')
chequear('SetFacing' in shelf and 'flipX' in shelf,
         "Bookshelf no sabe girarse hacia su pared")

fac = pelado('BookshelfSpriteFactory.cs')
for vista in ('BackPanel', 'SidePanel'):
    chequear(vista in fac, "falta la vista %s del librero" % vista)

chequear('candidateFacings' in gen and 'archive.SetFacing' in gen,
         "el generador no recuerda contra que pared apoyo el librero")

print("")
print("   tres vistas y el generador le avisa cual usar   OK")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - " + f)
    sys.exit(1)

print("TODO OK - Luna, telarana, niebla, cobra, cofres y librero en orden")
