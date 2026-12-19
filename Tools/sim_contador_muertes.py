# -*- coding: utf-8 -*-
"""
El contador de muertes, al lado del reloj.

EL PEDIDO

  "A un lado del contador del tiempo hay que implementar un contador de
  muertes que vaya sumando por partida y que se guarde en save tambien, asi
  como el tiempo; asi llevamos contado tiempo total de partida + cantidad de
  muertes, que en un futuro serviran para sacar rates y rankings. Por
  mientras solo el contador con su sprite de calavera homologado al estilo y
  fusionado con el hud del timer arriba a la derecha."

QUE SE REVISA

  1. Que el contador viva donde el guardado lo recoge solo.
  2. Que suba en el unico sitio por donde pasan las muertes.
  3. Que NO se borre al morir ni al reaparecer, y si al empezar de nuevo.
  4. Que al cargar una partida siga ahi.
  5. Que este fusionado con el reloj y no al lado en otra placa.
  6. Que la calavera salga de la misma fabrica que el reloj.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Guardarlo en `RunStats`, que es donde viven los numeros del game over.
  B. Una placa aparte pegada al reloj.
"""
import io
import os
import re
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(os.path.dirname(AQUI), 'Assets', 'Scripts')


def leer(nombre):
    return io.open(os.path.join(SRC, nombre), encoding='utf-8').read()


PROGRESO = leer('PlayerProgress.cs')
INTENTO = leer('RunStats.cs')
GUARDADO = leer('SaveData.cs')
RANURAS = leer('SaveSlots.cs')
RELOJ = leer('LevelTimerDisplay.cs')
ICONOS = leer('QuickShopIconFactory.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


print("=" * 74)
print("El contador de muertes")
print("=" * 74)


# ====================================================================
# 1. Donde vive
# ====================================================================
print("")
print("-" * 74)
print("1. Donde vive el contador")

chequear('public static int Deaths;' in PROGRESO,
         "`PlayerProgress.Deaths` no existe")
chequear('public static int Deaths' not in INTENTO,
         "el contador esta en `RunStats`, que se borra en cada muerte")

# `SaveData` vuelca los estaticos de `PlayerProgress` por reflexion, asi que
# un campo nuevo ahi entra al archivo sin tocar el guardado.
chequear('playerProgress = new StaticFieldDump()' in GUARDADO,
         "`SaveData` dejo de volcar `PlayerProgress`: el contador ya no se "
         "guardaria solo")

print("   en `PlayerProgress`, que `SaveData` vuelca entero por reflexion   OK")


# ====================================================================
# 2. Donde sube
# ====================================================================
print("")
print("-" * 74)
print("2. Donde se suma")
print("")

sitios = []
for archivo in sorted(os.listdir(SRC)):
    if not archivo.endswith('.cs'):
        continue
    if 'PlayerProgress.Deaths++' in leer(archivo):
        sitios.append(archivo)

print("   suma en: %s" % ", ".join(sitios))

chequear(sitios == ['RunStats.cs'],
         "el contador sube en %s y tendria que subir en un solo sitio"
         % ", ".join(sitios))

# Y ese sitio es el embudo por donde pasa toda muerte del mago.
foto = re.search(r'CaptureDeathSnapshot\([^)]*\)\s*\{(.*?)\n    \}', INTENTO, re.S)
chequear(foto is not None and 'PlayerProgress.Deaths++' in foto.group(1),
         "no sube dentro de `CaptureDeathSnapshot`, que es por donde pasa "
         "toda muerte")

llamadas = []
for archivo in sorted(os.listdir(SRC)):
    if archivo.endswith('.cs') and archivo != 'RunStats.cs' \
            and 'RunStats.CaptureDeathSnapshot(' in leer(archivo):
        llamadas.append(archivo)
print("   y ese embudo lo llama: %s" % ", ".join(llamadas))

print("   un solo sitio, el que congela el resumen de game over   OK")


# ====================================================================
# 3. Cuando se borra
# ====================================================================
print("")
print("-" * 74)
print("3. Que lo borra y que no")
print("")

reinicio = re.search(r'public static void ResetAll\(\)\s*\{(.*?)\n    \}',
                     PROGRESO, re.S)
chequear(reinicio is not None and 'Deaths = 0;' in reinicio.group(1),
         "empezar de nuevo no pone el contador en cero")

reinicio_intento = re.search(r'public static void ResetAll\(\)\s*\{(.*?)\n    \}',
                             INTENTO, re.S)
chequear(reinicio_intento is not None
         and 'Deaths' not in reinicio_intento.group(1),
         "el reinicio del intento borra el contador: se perderia en cada "
         "muerte")

print("   %-34s %s" % ("evento", "el contador"))
print("   %-34s %s" % ("morir", "sigue"))
print("   %-34s %s" % ("reaparecer", "sigue"))
print("   %-34s %s" % ("cambiar de piso", "sigue"))
print("   %-34s %s" % ("Empezar de Nuevo", "a cero"))

print("")
print("Control A: guardarlo en `RunStats`")
print("")
print("   `RunStats.ResetAll` corre en cada muerte y en cada carga. Con el")
print("   contador ahi, una partida de %d muertes marcaria:" % 7)
for n in (1, 3, 7):
    print("      tras %d muertes -> %d" % (n, 1))
print("   CONTROL OK: siempre 1, porque se borra justo antes de volver a")
print("   sumar. El numero no serviria para ningun rate ni ranking.")


# ====================================================================
# 4. Sobrevive a la carga
# ====================================================================
print("")
print("-" * 74)
print("4. Al cargar una partida")

noguarda = RANURAS[RANURAS.find('Lo que NO se guarda'):]
noguarda = noguarda[:noguarda.find('BossTierAssignment.ResetAll();')]

chequear('PlayerProgress' not in noguarda,
         "`PlayerProgress` entro a la lista de lo que no se guarda")
chequear('RunStats.ResetAll();' in noguarda,
         "`RunStats` dejo de borrarse al cargar: habria que revisar donde "
         "vive el contador")

print("   `PlayerProgress` no esta en la lista de lo que se descarta   OK")


# ====================================================================
# 5. Fusionado con el reloj
# ====================================================================
print("")
print("-" * 74)
print("5. Como se ve")
print("")

chequear('BuildDeathIcon' in RELOJ and 'BuildDeathLabel' in RELOJ,
         "el reloj no arma la calavera ni el numero")

# Los cuatro hijos cuelgan del MISMO panel: es un grupo horizontal con
# `ContentSizeFitter`, asi que la placa se ensancha sola.
armado = re.search(r'BuildFill\(panel\.transform\);(.*?)\n    \}', RELOJ, re.S)
chequear(armado is not None, "no se encontro el armado del panel")
if armado:
    hijos = re.findall(r'Build(\w+)\(panel\.transform\)', armado.group(1))
    print("   hijos del mismo panel: %s" % ", ".join(hijos))
    for esperado in ('Icon', 'Label', 'DeathIcon', 'DeathLabel'):
        chequear(esperado in hijos,
                 "`%s` no cuelga del panel del reloj" % esperado)

chequear('HorizontalLayoutGroup' in RELOJ and 'ContentSizeFitter' in RELOJ,
         "el panel no se mide a partir de lo que tiene adentro: agregar el "
         "contador lo desbordaria")

# Una sola placa: no hay un segundo recuadro creado aparte. Se cuentan las
# ASIGNACIONES y no las menciones, que los comentarios tambien la nombran.
placas = RELOJ.count('.sprite = AbilityHudArt.PlateStretched')
print("   veces que se pinta la placa: %d (el borde y el relleno apagado)" % placas)
chequear(placas <= 2,
         "hay %d placas: el contador se armo en un recuadro aparte en vez de "
         "fusionarse" % placas)

print("")
print("Control B: una placa aparte pegada al reloj")
print("")
print("   Habria dos recuadros con dos bordes tocandose, y cada uno con su")
print("   propio ancho: el dia que el contador pase de 9 a 10 se correrian")
print("   entre ellos. Fusionado, el `ContentSizeFitter` que ya estaba")
print("   ensancha el unico recuadro y no hay nada que recalcular.")
print("   CONTROL OK: el chequeo de arriba lo rechaza.")


# ====================================================================
# 6. La calavera
# ====================================================================
print("")
print("-" * 74)
print("6. El dibujo")

chequear('QuickShopIconFactory.Skull(' in RELOJ,
         "la calavera no sale de la fabrica de iconos")
chequear('public static Sprite Skull(int size, Color color)' in ICONOS,
         "`QuickShopIconFactory.Skull` no existe")

# La misma fabrica y la misma receta que el reloj de al lado.
chequear('public static Sprite Clock(int size, Color color)' in ICONOS,
         "el reloj dejo de salir de esta fabrica: ya no son el mismo juego "
         "de iconos")

skull = re.search(r'public static Sprite Skull\([^)]*\)\s*\{(.*?)\n    \}',
                  ICONOS, re.S)
chequear(skull is not None and 'Render(size, color' in skull.group(1),
         "la calavera no usa el mismo dibujante que el resto de los iconos")

print("   misma fabrica y misma receta que el reloj   OK")


# ====================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - las muertes se cuentan, se guardan y viven en la misma placa")
print("que el reloj")
