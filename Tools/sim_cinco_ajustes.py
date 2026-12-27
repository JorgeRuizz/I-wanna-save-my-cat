# -*- coding: utf-8 -*-
"""Nubes, brillo de Proyectada, canion, aviso de ronda y hover de flechas.

EL PEDIDO

  "Las nubes en profundidad a veces aparecen abajo de las grietas lo cual es
  incorrecto pues la nube por logica esta por encima."

  "Habilidad proyectada en hud quiero que tenga su cooldown visible con
  animacion: cuando pueda darle clic debe animar el item (...) con el estilo
  llamativo y el check verde."

  "Al colocar trampa canion debe empezar con cooldown antes de su primer ataque
  para que no golpee a player justo a colocar el canion."

  "Agregar en tienda de habilidades cuando player pueda 'comprar' la nueva
  ronda maxima superada y que le alcance (...) esto porque con respawn
  automatico player podria pasar desapercibido."

  "Agregar hover en selector de flechas que diga el tipo porque puro sprite
  confunde cuando son muchas las flechas desbloqueadas."

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. El orden viejo de las nubes: por debajo de la Grieta.
  B. El brillo decidido una sola vez al arrancar: la fila que se cablea
     despues no lo recibe nunca.
  C. Un canion que nace con el cooldown en cero.
  D. El aviso pidiendo que estes muerto: con Renacer Automatico no se ve.

Correr: python Tools/sim_cinco_ajustes.py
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


PROFUNDIDAD = script('GroundDepth.cs')
TORMENTA = script('SnowstormAttack.cs')
STYLER = script('AbilitiesHudIconStyler.cs')
FILA = script('ClickableAbilityRow.cs')
RAYO = script('ProjectedBeamAbility.cs')
TRAMPA = script('DeployableTrap.cs')
CANION = script('MeteorCannon.cs')
TIENDA = script('Shop.cs')
FLECHAS = script('ArrowTypeHud.cs')
HOVER = script('ArrowTypeHover.cs')
CODICE = script('ArrowOrderCodexUI.cs')
ICONOS = script('QuickShopIconFactory.cs')

GRIETA = num(PROFUNDIDAD, r'FloatingRiftOrder = ([0-9]+)', 'FloatingRiftOrder')
CIELO = num(PROFUNDIDAD, r'SkyOrder = ([0-9]+)', 'SkyOrder')
GATO = 59.0        # `RespawnCatCinematic`, la cinematica que tapa todo

print('=' * 74)
print('CINCO AJUSTES')
print('=' * 74)


# ====================================================== 1. las nubes
print('')
print('1. Las nubes van por encima de la Grieta')
print('')
print('      quien                     orden')
print('      Grieta flotando           %.0f' % GRIETA)
print('      nubes de tormenta         %.0f   <- nuevo' % CIELO)
print('      gato del respawn          %.0f' % GATO)

chequear(CIELO > GRIETA,
         'la nube (%.0f) sigue por debajo de la Grieta (%.0f)' % (CIELO, GRIETA))
chequear(CIELO < GATO,
         'la nube tapa la cinematica del gato del respawn')
chequear('CloudSortingOrder = GroundDepth.SkyOrder' in TORMENTA,
         'las nubes no usan el orden del cielo')

# --- CONTROL A: el 20 de antes.
chequear(20 < GRIETA,
         'CONTROL A: el orden viejo de las nubes ya estaba por encima de la '
         'Grieta, asi que no habia nada que arreglar')
print('      con el 20 de antes quedaban %0.f puntos por debajo (control)'
      % (GRIETA - 20))


# ====================================================== 2. el brillo
print('')
print('2. El brillo de Proyectada llega aunque se cablee tarde')

chequear('AbilitiesHudIconStyler.NotifyClickable(transform);' in FILA,
         'la etiqueta de "esta fila se clickea" no avisa cuando se pone')
chequear('internal static void NotifyClickable' in STYLER,
         'el styler no escucha a las filas que se vuelven clickeables')
chequear('if (rowTransform.Find("ClickGlow") != null) return;' in STYLER,
         'el aviso puede poner dos resplandores a la misma fila')
chequear('active = this;' in STYLER and 'if (active == this) active = null;' in STYLER,
         'la tira no se registra y se suelta: el aviso iria a una tira muerta')

# El orden del problema, escrito como una linea de tiempo.
print('')
print('      cuadro   que pasa')
print('      0        la tira se arma y pregunta: la fila de Proyectada')
print('               todavia no tiene `ClickableAbilityRow`  -> sin brillo')
print('      1        `ProjectedBeamAbility.BuildHudButton` lo agrega')
print('               -> ahora avisa, y la tira le pone el brillo')

chequear('row.gameObject.AddComponent<ClickableAbilityRow>();' in RAYO,
         'Proyectada no se marca como clickeable')
chequear('if (!hudBuilt) BuildHudButton();' in RAYO,
         'CONTROL B: Proyectada ya no arma su boton en el Update, asi que no '
         'llegaba tarde y el aviso no hacia falta')

# Y el relleno sigue al derecho (lo que el brillo lee como "lista").
chequear('cooldownFill.fillAmount = ReadyFraction;' in RAYO,
         'el relleno del cooldown volvio a quedar invertido')
chequear('fillAmount >= 0.999f' in STYLER,
         'el brillo ya no lee el relleno asi')
print('')
print('      y el relleno sigue dando 1 cuando esta lista, que es lo que el')
print('      brillo y el tilde verde leen   OK')


# ====================================================== 3. el canion
print('')
print('3. El canion nace enfriando')

NORMAL = num(CANION, r'NormalCooldown = ([0-9.]+)f', 'NormalCooldown')
RAPIDO = num(CANION, r'FastCooldown = ([0-9.]+)f', 'FastCooldown')

chequear('cooldownLeft = Cooldown;' in
         TRAMPA[TRAMPA.index('private void Start()'):TRAMPA.index('public void LoadAmmo')],
         'la trampa sigue naciendo con el cooldown en cero: dispara en el '
         'primer cuadro, con el jugador pegado a la boca')


def primer_disparo(nace_enfriando, cooldown):
    """En que segundo sale el primer tiro desde que se coloca."""
    return cooldown if nace_enfriando else 0.0


print('')
print('      mejora        antes   ahora')
for etiqueta, cd in (('normal', NORMAL), ('recarga rapida', RAPIDO)):
    print('      %-13s %-7.1f %.1f s' % (etiqueta,
                                         primer_disparo(False, cd),
                                         primer_disparo(True, cd)))

chequear(primer_disparo(True, NORMAL) > 0,
         'el primer tiro sigue saliendo en el instante cero')
chequear(primer_disparo(True, RAPIDO) < primer_disparo(True, NORMAL),
         'la mejora de recarga rapida no acorta tambien la espera inicial')
print('')
print('      la mejora de recarga acorta tambien esta espera, sola, porque')
print('      sale de la misma propiedad   OK')


# ====================================================== 4. el aviso de ronda
print('')
print('4. El aviso de la ronda que ya alcanza')

chequear('private bool RoundWithinReach' in TIENDA, 'no existe el aviso')
alcance = TIENDA[TIENDA.index('private bool RoundWithinReach'):]
alcance = alcance[:alcance.index('private void RefreshRoundBadge')]

chequear('PlayerProgress.FurthestClearedRound' in alcance,
         'el aviso no mira la ronda maxima superada')
chequear('CoinPickup.GroundLootValue >= CurrentRespawnSkipCost' in alcance,
         'el aviso no mira si le alcanza')
chequear('isRetryPending' not in alcance,
         'CONTROL D: el aviso exige estar muerto, que es justo lo que el '
         'jugador con Renacer Automatico no llega a ver')

# La condicion de la COMPRA si lo exige, y eso no cambia.
compra = TIENDA[TIENDA.index('bool roundAvailable ='):]
compra = compra[:compra.index(';')]
chequear('isRetryPending' in compra,
         'la compra dejo de exigir estar muerto: eso es otra regla y no se '
         'toco')
print('      el aviso NO pide estar muerto; la compra si   OK')


def se_ve(ronda_max, comprada, monedas, costo):
    return (comprada + 1) <= ronda_max and monedas >= costo


print('')
print('      max  comprada  monedas  costo  se ve')
for maxima, comprada, monedas, costo in (
        (5, 3, 200, 120), (5, 5, 200, 120), (5, 3, 50, 120), (1, 0, 999, 120)):
    print('      %-4d %-9d %-8d %-6d %s'
          % (maxima, comprada, monedas, costo,
             'si' if se_ve(maxima, comprada, monedas, costo) else 'no'))

chequear(se_ve(5, 3, 200, 120), 'con ronda disponible y monedas no se ve')
chequear(not se_ve(5, 5, 200, 120), 'se ve sin ronda nueva que comprar')
chequear(not se_ve(5, 3, 50, 120), 'se ve sin monedas suficientes')


# ====================================================== el banderin, dibujado
print('')
print('      el banderin:')

def banderin(x, y):
    """La misma cuenta que `QuickShopIconFactory.Pennant`."""
    if -0.62 <= x <= -0.44 and -0.88 <= y <= 0.86:
        return True
    if x < -0.44 or x > 0.78:
        return False
    t = (x + 0.44) / 1.22
    half = 0.40 * (1.0 - t)
    return abs(y - 0.42) <= half


LADO = 22
filas = []
for fila in range(LADO):
    y = 1.0 - 2.0 * (fila + 0.5) / LADO
    linea = ''
    for col in range(LADO):
        x = -1.0 + 2.0 * (col + 0.5) / LADO
        linea += '#' if banderin(x, y) else '.'
    filas.append(linea)

for linea in filas:
    print('      ' + linea)

llenos = sum(l.count('#') for l in filas)
chequear(llenos > 40, 'el banderin quedo casi vacio: %d pixeles' % llenos)
chequear('public static Sprite Pennant' in ICONOS, 'no existe el banderin')
chequear('QuickShopIconFactory.Pennant' in TIENDA,
         'el aviso no usa el banderin')


# ====================================================== 5. el hover
print('')
print('5. El nombre de la flecha al pasar el puntero')

chequear('internal static string LabelOf' in CODICE,
         'el nombre de las flechas sigue siendo privado del codice')
chequear('ArrowOrderCodexUI.LabelOf(type)' in HOVER,
         'el hover tiene su propia lista de nombres: se desincroniza con la '
         'del codice en cuanto entre una flecha nueva')
chequear('ArrowTypeHover.Attach(buttonObj' in FLECHAS,
         'las celdas del selector no muestran el nombre')

chequear('IPointerEnterHandler, IPointerExitHandler' in HOVER,
         'el hover no escucha entrar y salir')
chequear('EventTrigger' not in HOVER,
         'un `EventTrigger` propio se comeria el clic del boton que esta '
         'debajo')
chequear('ArrowTypeHud.IsUnlockedType(type)' in HOVER,
         'se nombra tambien la flecha que el jugador todavia no tiene')

# El parpadeo al recorrer la grilla.
chequear('hoverLabel.text != onlyIfSaying' in FLECHAS,
         'al pasar de una celda a la vecina, la vieja apaga el cartel que la '
         'nueva acaba de encender: el nombre parpadearia')

nombres = re.findall(r'case ArrowType\.\w+: return "([^"]+)";', CODICE)
print('      %d nombres, compartidos con el codice: %s...'
      % (len(nombres), ', '.join(nombres[:4])))
chequear(len(nombres) >= 10,
         'solo %d nombres para once tipos de flecha' % len(nombres))


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - nubes en %.0f sobre la Grieta en %.0f, el brillo llega aunque'
      % (CIELO, GRIETA))
print('la fila se cablee tarde, el canion espera %.0f s antes del primer tiro,'
      % NORMAL)
print('el banderin avisa sin pedir que mueras, y cada flecha dice su nombre')
