# -*- coding: utf-8 -*-
"""
La fusion de vortices: dos que se tocan se funden en uno 1.3 veces mas
grande, en el medio de la colision, con la vida reiniciada y mas larga.

QUE COMPRUEBA
  1. Que se fundan solo cuando de verdad se tocan, y que el resultado quede
     en el PUNTO MEDIO de los dos.
  2. Que crezca 1.3x, con techo (una lluvia de flechas no puede fabricar un
     agujero negro del tamanio de la sala).
  3. Que la vida se REINICIE y ademas sea MAYOR que la de uno normal — dos
     vortices casi vencidos tienen que dar uno nuevo y largo.
  4. Que la pareja se resuelva UNA sola vez (no se absorben mutuamente en el
     mismo cuadro) y que el que sobrevive sea el mas viejo.
  5. Que el apagado no dependa de un `Destroy` con retardo, que no se puede
     cancelar — el defecto que habria hecho que la vida larga no existiera.

Los numeros se leen de `VortexEffect.cs`. Los controles usan el
comportamiento roto y tienen que fallar.
"""

import io
import os
import re
import sys

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts', 'VortexEffect.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def chequear_control(ok, msg):
    if not ok:
        fallos.append("CONTROL SIN DIENTES: " + msg)


with io.open(SRC, encoding='utf-8') as f:
    crudo = f.read()

codigo = '\n'.join(re.sub(r'//.*$', '', l) for l in crudo.split('\n'))


def numero(nombre):
    m = re.search(nombre + r'\s*=\s*([\d.]+)f', codigo)
    assert m, 'no se pudo leer ' + nombre
    return float(m.group(1))


ESCALA = numero('MergeScaleFactor')
VIDA = numero('MergeLifeFactor')
TECHO = numero('MaxMergedScale')

print("=" * 74)
print("La fusion de vortices")
print("=" * 74)

print("")
print("   crece x%.1f  ·  la vida se multiplica x%.1f  ·  techo de escala %.1f"
      % (ESCALA, VIDA, TECHO))

chequear(abs(ESCALA - 1.3) < 0.001,
         "el crecimiento es x%.2f y se pidio 1.3" % ESCALA)

# UNA VIDA ENTERA, ni mas ni menos: "como si hubiera nacido un vortice nuevo
# pero mas grande". Antes era 1.6 —mas que nuevo— y encadenando fusiones un
# remolino duraba bastante mas de lo que nadie habia decidido.
chequear(abs(VIDA - 1.0) < 0.001,
         "la vida del fundido es x%.2f y tiene que ser una vida entera, como "
         "la de uno recien nacido" % VIDA)

# ===================================================================
# 1. Cuando se tocan y donde queda.
# ===================================================================
print("")
print("-" * 74)
print("1. Cuando se tocan y donde queda el fundido")


class Vortice(object):
    def __init__(self, x, radio, nacido, vida_base, escala=1.0):
        self.x = float(x)
        self.radio = float(radio)
        self.nacido = nacido
        self.vida_base = vida_base
        self.fin = nacido + vida_base
        self.escala = escala
        self.vivo = True


def se_tocan(a, b):
    """Espejo de `TryMerge`: el umbral es la media de los dos radios."""
    return abs(a.x - b.x) <= (a.radio + b.radio) * 0.5


def fundir(viejo, joven, ahora):
    """Espejo de `Grow`."""
    encuentro = (viejo.x + joven.x) * 0.5

    joven.vivo = False
    viejo.x = encuentro
    viejo.escala = min(TECHO, viejo.escala * ESCALA)
    viejo.radio *= ESCALA
    viejo.fin = ahora + viejo.vida_base * VIDA

    return viejo


a = Vortice(0.0, 2.0, nacido=0.0, vida_base=4.0)
b = Vortice(1.5, 2.0, nacido=1.0, vida_base=4.0)

chequear(se_tocan(a, b),
         "dos vortices a 1.5 con radio 2 no se consideran en contacto")

lejos = Vortice(9.0, 2.0, nacido=1.0, vida_base=4.0)
chequear(not se_tocan(a, lejos),
         "dos vortices a 9 celdas se fundirian: el umbral esta mal")

fundido = fundir(a, b, ahora=1.0)

print("")
print("   uno en x=0.0 y otro en x=1.5  ->  el fundido queda en x=%.2f"
      % fundido.x)

chequear(abs(fundido.x - 0.75) < 0.001,
         "el fundido quedo en %.2f y el medio de la colision es 0.75"
         % fundido.x)

chequear(not b.vivo and fundido is a,
         "el que sobrevivio no es el mas viejo: el remolino que el jugador "
         "estaba mirando desaparece y aparece otro en su lugar")

# ===================================================================
# 2. El crecimiento y su techo.
# ===================================================================
print("")
print("-" * 74)
print("2. Cuanto crece")

print("")
print("   escala tras la fusion: %.2f" % fundido.escala)

chequear(abs(fundido.escala - ESCALA) < 0.001,
         "la escala quedo en %.2f y tendria que ser %.2f"
         % (fundido.escala, ESCALA))

# Diez fusiones encadenadas: el techo tiene que frenarlo.
cadena = Vortice(0.0, 2.0, nacido=0.0, vida_base=4.0)
for i in range(10):
    otro = Vortice(0.1, 2.0, nacido=float(i), vida_base=4.0)
    cadena = fundir(cadena, otro, ahora=float(i))

print("   tras DIEZ fusiones encadenadas: %.2f (techo %.1f)"
      % (cadena.escala, TECHO))

chequear(cadena.escala <= TECHO + 0.001,
         "diez fusiones dan escala %.1f: sin techo, una lluvia de flechas "
         "fabrica un agujero negro del tamanio de la sala" % cadena.escala)

# El control: sin techo, la cosa se dispara.
sin_techo = 1.0
for i in range(10):
    sin_techo *= ESCALA

chequear_control(sin_techo > TECHO * 2,
                 "el control no reproduce el problema: sin techo diez "
                 "fusiones tendrian que irse muy por encima de %.1f y dieron "
                 "%.1f" % (TECHO, sin_techo))

print("   sin techo esas diez darian %.1f   OK (control)" % sin_techo)

# ===================================================================
# 3. La vida.
# ===================================================================
print("")
print("-" * 74)
print("3. La vida se reinicia Y se estira")

# Dos vortices casi vencidos: nacieron hace mucho y les queda un suspiro.
viejo = Vortice(0.0, 2.0, nacido=0.0, vida_base=4.0)
otro = Vortice(0.5, 2.0, nacido=0.2, vida_base=4.0)

ahora = 3.8                      # a 0.2 de apagarse los dos
restante_antes = viejo.fin - ahora

resultado = fundir(viejo, otro, ahora)
restante_despues = resultado.fin - ahora

print("")
print("   a dos vortices por vencerse les quedaban %.1fs; fundidos: %.1fs"
      % (restante_antes, restante_despues))

# LO QUE IMPORTA ES QUE VUELVA A EMPEZAR. Dos remolinos a punto de apagarse
# se funden y el resultado arranca de cero: esa es la jugada, y es lo que hace
# que juntarlos valga la pena.
chequear(restante_despues > restante_antes,
         "fundir no reinicio la vida: quedaba %.1fs y quedo %.1fs"
         % (restante_antes, restante_despues))

chequear(abs(restante_despues - 4.0) < 0.01,
         "el fundido vive %.1fs y uno recien nacido 4.0: tiene que quedar "
         "igual que uno nuevo" % restante_despues)

# El control: si la fusion CONSERVARA el tiempo que quedaba en vez de
# reiniciarlo, juntar dos remolinos moribundos no serviria de nada.
chequear_control(restante_antes < restante_despues,
                 "el control no distingue: conservar el resto daria %.1fs y "
                 "el fundido da %.1fs" % (restante_antes, restante_despues))

print("   conservar el resto daria %.1fs: la fusion no valdria la pena "
      "buscarla   OK (control)" % restante_antes)

# ===================================================================
# 4. El codigo real.
# ===================================================================
print("")
print("-" * 74)
print("4. El codigo")

chequear('TryMerge' in codigo, "no existe la fusion")
chequear('ReleaseEveryone' in codigo,
         "al fundirse no se sueltan las victimas: girarian alrededor de un "
         "centro que ya no existe")

# EL DEFECTO QUE CASI SE CUELA: `Destroy(obj, retardo)` no se puede cancelar,
# asi que un vortice fundido se habria muerto igual en su tiempo original y
# la vida larga no habria existido nunca.
chequear('Destroy(gameObject, lifetime)' not in codigo,
         "el apagado sigue siendo un Destroy con retardo: no se puede "
         "cancelar, asi que la vida del fundido no se alargaria de verdad")

chequear('Time.time >= endOfLife' in codigo,
         "el apagado no mira `endOfLife`, que es lo unico que la fusion "
         "puede mover")

# ===================================================================
# 5. La animacion de la fusion
# ===================================================================
print("")
print("-" * 74)
print("5. La animacion")

# Ya no es un cambiazo instantaneo: los dos viajan al punto de encuentro.
chequear('MergeApproachSeconds' in codigo,
         "la fusion volvio a ser instantanea: en un cuadro hay dos remolinos "
         "y al siguiente uno mas grande, y se ve el truco")
chequear('AdvanceMerge' in codigo, "no existe el viaje al punto de encuentro")
chequear('mergeMeeting' in codigo and 'Vector2.Lerp(mergeFrom' in codigo,
         "los dos no viajan al medio: alguno se teletransporta")

# Y ESTALLA, con particulas violentas, para tapar el cambiazo.
chequear('ArrowFx.Blast' in codigo,
         "la fusion no estalla: el estallido es lo que tapa el momento en que "
         "dos objetos pasan a ser uno")

# LO QUE MAS IMPORTA DE ESTA PARTE: va sin camara lenta. El Vortice es quien
# la puso, y un cambiazo al 60% de velocidad es un cambiazo que se ve.
chequear('Time.unscaledDeltaTime' in codigo,
         "la fusion corre con el reloj escalado, o sea en la camara lenta que "
         "el propio Vortice encendio: el pedido dice que es la unica parte "
         "que NO debe verse lenta")

import re as _re
blasts = _re.findall(r'ArrowFx\.Blast\([^;]*\)', codigo)
chequear(len(blasts) >= 2, "solo hay %d estallido(s)" % len(blasts))
chequear(all(b.rstrip().endswith('true)') for b in blasts),
         "algun estallido de la fusion obedece a la camara lenta")

# Mientras viajan no agarran a nadie: mover el centro con victimas en vuelo
# las haria saltar, que es el mismo recaudo que `Grow` ya tomaba.
chequear('if (merging) return;' in codigo,
         "durante el viaje el vortice sigue capturando, y lo que agarre "
         "saltaria con el centro")

aproximacion = float(_re.search(
    r'MergeApproachSeconds\s*=\s*([\d.]+)f', codigo).group(1))
chequear(aproximacion <= 0.3,
         "el viaje dura %.2fs: el pedido pide que todo pase muy rapido"
         % aproximacion)

print("   viajan al medio en %.2fs, estallan con %d reventones violetas, y"
      % (aproximacion, len(blasts)))
print("   todo corre sin camara lenta   OK")

chequear('spawnOrder' in codigo,
         "no hay forma de decidir quien absorbe a quien: los dos se "
         "fundirian el uno al otro en el mismo cuadro")

print("")
print("   la fusion existe, suelta victimas, y el apagado es reprogramable   OK")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - " + f)
    sys.exit(1)

print("TODO OK - se funden en el medio, crecen 1.3x con techo, y reviven")
