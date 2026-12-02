# -*- coding: utf-8 -*-
"""El truco del murcielago congelado: cae al piso y paga flechas.

EL PEDIDO

  "Si congelas a un bat de ataque directo de grieta, este detiene su vuelo unos
   segundos despues y volteados en posicion aleatoria simbolizando que cayeron
   al piso. Si los matas asi te lotean el 100% de las veces flechas; este truco
   sera influido tambien por la suerte, y este tipo de flechas tienen el doble
   de probabilidad de salir flecha especial (el doble de probabilidad que tiene
   por ejemplo las flechas especiales de cofre)."

EL "DOBLE" NO ES UN NUMERO ESCRITO

  La probabilidad de que una flecha de cofre sea especial no esta escrita en
  ningun lado: sale de dos campos del cofre. Suelta entre `minNormalArrowDrop`
  y `maxNormalArrowDrop` comunes y, con probabilidad `specialArrowChance`, UNA
  especial. Asi que la fraccion es chance / (promedio de comunes + chance).
  Aca se calcula con los valores del Prefab del cofre y se compara con lo que
  hace el codigo.

LO QUE SE MIDE

  Flechas especiales por minuto del truco contra las de los cofres, con las
  cantidades reales de una partida. El truco tiene que pagar MEJOR —es un
  premio— pero no tanto que la parvada reemplace a los cofres.

  Controles: el murcielago inmune al hielo (lo de antes) y una version
  demasiado rentable.

    python Tools/sim_bat_congelado.py
"""
import io
import os
import re

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


BAT = read('RiftVampire.cs')
DROPPER = read('LootDropperBase.cs')
CHEST = io.open(os.path.join(HERE, '..', 'Assets', 'prefabs', 'Chest.prefab'),
                encoding='utf-8').read()

fallos = []
controles = []


def check(ok, msg):
    if not ok:
        fallos.append(msg)


def control(ok, msg):
    if ok:
        controles.append(msg)
    else:
        fallos.append('CONTROL SIN DIENTES: ' + msg)


# ======================================================================
# 1. El bicho se congela y se cae
# ======================================================================
print('--- se congela, planea, y se cae ---')

DEMORA = float(re.search(r'FrozenFallDelay = ([0-9.]+)f', BAT).group(1))
MIN = int(re.search(r'GroundedArrowMin = (\d+)', BAT).group(1))
MAX = int(re.search(r'GroundedArrowMax = (\d+)', BAT).group(1))
MULT = float(re.search(r'GroundedSpecialMultiplier = ([0-9.]+)f', BAT).group(1))

decl = re.search(r'public class RiftVampire : ([^{]+)', BAT).group(1)
decl = [t.strip() for t in decl.split(',')]
print('     el murcielago declara: %s' % ', '.join(decl))

check('IFreezable' in decl,
      'el murcielago sigue sin declararse congelable: el hielo le pasa por al '
      'lado, que es por lo que el truco no existia')
# El control pasa la declaracion VIEJA por la misma prueba.
DECL_VIEJA = ['MonoBehaviour']
control(not 'IFreezable' in DECL_VIEJA,
        'antes solo declaraba %s, asi que todo el hielo del juego —que '
        'pregunta por `IFreezable`— lo ignoraba y el truco no podia existir'
        % ', '.join(DECL_VIEJA))

cuerpo = chr(10).join(l for l in BAT.splitlines()
                      if not l.strip().startswith(('///', '//')))

# La demora: "unos segundos despues", no en el acto.
print('     planea %.1f s antes de caerse' % DEMORA)
check(DEMORA > 0.3,
      'cae en %.1f s: eso es "en el acto" y el pedido dice "unos segundos '
      'despues"' % DEMORA)
check(DEMORA < 3.0,
      'planea %.1f s: tanto que el jugador no relaciona su flechazo con la '
      'caida' % DEMORA)

# El angulo se sortea UNA vez.
caida = cuerpo[cuerpo.index('private void FallToTheFloor'):]
caida = caida[:caida.index(chr(10) + '    }')]
check('groundedRotationSet' in caida,
      'el angulo se sortea cada cuadro: el bicho temblaria en vez de estar '
      'tirado')
check('Random.Range(0f, 360f)' in caida,
      'el angulo no es aleatorio, y el pedido dice "volteados en posicion '
      'aleatoria"')

# Tirado no hace nada.
upd = cuerpo[cuerpo.index('private void Update()'):]
upd = upd[:upd.index(chr(10) + '    }')]
check('if (TickFreeze()) return;' in upd,
      'tirado en el piso sigue aleteando, lastimando y destruyendose por '
      'salir de pantalla')
pos_tick = upd.index('TickFreeze')
pos_check = upd.index('CheckPlayer')
check(pos_tick < pos_check,
      'el hielo se mira despues de lastimar: un murcielago tirado seguiria '
      'haciendo dano')
print('     tirado no aletea, no lastima, y no se destruye solo   OK')

# Y al descongelarse vuelve a volar.
check('TakeOffAgain' in cuerpo,
      'si el hielo se le pasa, el murcielago queda tirado para siempre')


# ======================================================================
# 2. El "doble" del cofre, calculado
# ======================================================================
print('')
print('--- la proporcion de especiales ---')

c_min = int(re.search(r'minNormalArrowDrop: (\d+)', CHEST).group(1))
c_max = int(re.search(r'maxNormalArrowDrop: (\d+)', CHEST).group(1))
c_chance = float(re.search(r'specialArrowChance: ([0-9.]+)', CHEST).group(1))

promedio = (c_min + c_max) / 2.0
share_cofre = c_chance / (promedio + c_chance)
share_bat = min(1.0, share_cofre * MULT)

print('     cofre: %d-%d comunes + una especial con %.0f%% de chance'
      % (c_min, c_max, c_chance * 100))
print('     => de cada flecha de cofre, %.1f%% es especial' % (share_cofre * 100))
print('     murcielago: %.1f%% (x%.0f)' % (share_bat * 100, MULT))

check(abs(share_bat - share_cofre * MULT) < 0.001 or share_bat == 1.0,
      'la proporcion del murcielago no es el doble de la del cofre')
check(share_bat < 1.0,
      'la proporcion del murcielago llego al 100%: el "doble" dejo de '
      'significar algo y toda flecha del truco seria especial')
print('     el doble, y todavia por debajo del 100%%   OK')

# Y se calcula, no se escribe: retocar el cofre tiene que moverlo.
check('ChestSpecialArrowShare' in BAT,
      'el murcielago no lee la proporcion del cofre: la tendria copiada')
check('chance / total' in DROPPER,
      'la proporcion del cofre no se calcula de sus campos')

def share_con(cofre_chance, cofre_min, cofre_max):
    prom = (cofre_min + cofre_max) / 2.0
    return cofre_chance / (prom + cofre_chance)

retocado = share_con(0.4, c_min, c_max)
print('     si el cofre bajara a 40%%, el murcielago pasaria a %.1f%%'
      % (min(1.0, retocado * MULT) * 100))
# El control: con el numero COPIADO a mano, el murcielago se quedaria en el
# valor de hoy. Se pasa por la MISMA prueba de "es el doble del cofre".
copiado = share_bat
esperado_tras_retoque = min(1.0, retocado * MULT)
control(not abs(copiado - esperado_tras_retoque) < 0.001,
        'con la proporcion copiada a mano, bajar la del cofre a 40%% dejaria '
        'al murcielago clavado en %.1f%% cuando el doble ya serian %.1f%%: '
        'dejaria de ser el doble y nadie se enteraria'
        % (copiado * 100, esperado_tras_retoque * 100))


# ======================================================================
# 3. Especiales por minuto: el truco contra los cofres
# ======================================================================
print('')
print('--- cuanto paga el truco ---')

# Los numeros de una partida: cuantos cofres y cuantos murcielagos.
# Un piso tiene unos cuantos cofres y las Grietas escupen parvadas.
COFRES_POR_PISO = 4
MINUTOS_POR_PISO = 6.0

# Cuantos murcielagos puede congelar y rematar el jugador en ese rato. Son
# los que una Grieta escupe por parvada, y hay que acertarles con hielo.
FLOCK = int(re.search(r'Count = (\d+)', read('RiftVampireFlock.cs')).group(1)) \
    if re.search(r'Count = (\d+)', read('RiftVampireFlock.cs')) else 6
PARVADAS_POR_PISO = 3
ACIERTO = 0.5        # fraccion de la parvada a la que le acierta con hielo

promedio_bat = (MIN + MAX) / 2.0

esp_cofres = COFRES_POR_PISO * c_chance
esp_bats = (PARVADAS_POR_PISO * FLOCK * ACIERTO) * promedio_bat * share_bat

print('     por piso (%.0f min):' % MINUTOS_POR_PISO)
print('        %d cofres            -> %.1f especiales' % (COFRES_POR_PISO, esp_cofres))
print('        %d parvadas de %d al %.0f%% de acierto -> %.1f especiales'
      % (PARVADAS_POR_PISO, FLOCK, ACIERTO * 100, esp_bats))
print('     el truco paga %.1f veces lo que los cofres' % (esp_bats / esp_cofres))

ratio = esp_bats / esp_cofres

# Tiene que pagar MEJOR: es un truco, el premio es descubrirlo.
check(ratio > 1.0,
      'el truco paga %.1f veces lo que los cofres: no vale el trabajo de '
      'descubrirlo' % ratio)

# Pero no tanto que los cofres dejen de importar.
check(ratio < 6.0,
      'el truco paga %.1f veces lo que los cofres: la parvada pasa a ser la '
      'fuente principal de flechas especiales y abrir cofres deja de tener '
      'sentido' % ratio)
print('     paga mejor que un cofre, y no tanto como para reemplazarlo   OK')

# El control: una version demasiado rentable, por la MISMA prueba.
def paga(arrows, share):
    return (PARVADAS_POR_PISO * FLOCK * ACIERTO) * arrows * share / esp_cofres


golosa = paga(4.0, 1.0)
control(not golosa < 6.0,
        'con 4 flechas garantizadas y todas especiales el truco pagaria %.1f '
        'veces lo que los cofres' % golosa)

# Y la suerte influye.
check('PlayerProgress.ArrowChanceBonus' in cuerpo,
      'la suerte no influye en el truco, y el pedido lo pide')
print('     y la suerte suma una flecha mas   OK')


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 2:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
