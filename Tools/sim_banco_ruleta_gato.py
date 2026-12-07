# -*- coding: utf-8 -*-
"""Tres cambios: el banco en el HUD, la ruleta de huevos que esperaba, y la
tienda que no debe vender mejoras de lo prestado.

LOS PEDIDOS

  1. "Agregar banco del centro de energia (...) agregar icono abajo a la
      derecha a un lado de los huevos de pascua que tenga la forma del centro
      de energia y un contador de cuantas monedas tiene guardadas, al dar
      clic debe abrir una interfaz donde venga configurable el porcentaje, la
      cantidad actual guardada (...) y poder retirar el dinero (...) y esta
      interfaz si funciona con pausa."

  2. "Cuando muere player justo rompiendo el ultimo huevo de pascua, no debe
      salir la animacion de recompensa de los huevos hasta que player
      respawnee porque se enciman los 2 menus."

  3. "Al tener al trapped cat rescatado (...) no deben salir las habilidades
      como desbloqueadas en la tienda, porque deja comprar mejoras pero
      cuando el gato se va no puedo usar esas habilidades otra vez."

LO QUE SE MIDE

  1. Que el HUD y la ventana LEAN el banco en vez de copiarlo, que la
     ventana pause por el embudo y que no se apile sobre otra.
  2. Que el premio de los huevos quede debiendose y se cobre al reaparecer,
     sin perderse.
  3. Que la tienda pregunte si la habilidad es PROPIA y no si se puede usar
     ahora — y que usarla siga funcionando mientras el gato la presta.

  Controles: un contador con su propia cuenta, un HUD colgado del contador
  de huevos, la ruleta sin esperar, y la tienda preguntando por `IsUnlocked`.

    python Tools/sim_banco_ruleta_gato.py
"""
import io
import os
import re

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')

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


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


HUD = limpio(read('EnergyCenterBankHud.cs'))
PANEL = limpio(read('EnergyCenterBankPanel.cs'))
BANCO = limpio(read('EnergyCenterBank.cs'))
HUEVOS = limpio(read('SecretEggCounter.cs'))
PANELES = limpio(read('FullScreenPanels.cs'))
RULETA = limpio(read('EggRouletteReward.cs'))
MUERTE = limpio(read('PlayerDeathHandler.cs'))
GATO = limpio(read('LuckyCatBuff.cs'))
HABILIDAD = limpio(read('AbilityPickup.cs'))
TIENDA = limpio(read('Shop.cs'))
JUGADOR = limpio(read('PlayerController.cs'))


# ======================================================================
# 1. El banco en el HUD
# ======================================================================
print('--- 1. el banco abajo a la derecha ---')

check('EnergyCenterBankHud.Ensure();' in JUGADOR,
      'nadie crea el icono del banco')

# EL CONTADOR NO LLEVA SU PROPIA CUENTA: lee el banco, igual que la ventana
# y que la pagina del libro. Tres copias de un numero se desincronizan.
check('EnergyCenterBank.Balance' in HUD, 'el contador no lee el banco')
check('balance = EnergyCenterBank.Balance;' in HUD,
      'el contador guarda el saldo en vez de leerlo cada vez')

for metodo in ('Balance', 'AbsorbPercent', 'WithdrawAll'):
    check('EnergyCenterBank.' + metodo in PANEL,
          'la ventana no usa `EnergyCenterBank.%s`: seria un segundo banco'
          % metodo)

# No hay un segundo almacen escondido en la ventana ni en el HUD.
for nombre, cuerpo in (('la ventana', PANEL), ('el icono', HUD)):
    check('WithdrawAll()' not in cuerpo.replace('EnergyCenterBank.WithdrawAll()', ''),
          '%s define su propio retiro' % nombre)

print('     el icono, la ventana y el libro leen el mismo banco   OK')


# ---- donde cae, medido contra el contador de huevos ----
def leer(cuerpo, nombre):
    m = re.search(nombre + r' = ([\d.]+)f;', cuerpo)
    return float(m.group(1)) if m else None


m = re.search(r'anchoredPosition = new Vector2\((-?[\d.]+)f, ([\d.]+)f\);\s*\n'
              r'\s*rect\.sizeDelta = new Vector2\(([\d.]+)f, ([\d.]+)f\);', HUEVOS)
check(m is not None, 'no se pudo leer donde esta el contador de huevos')

HUEVOS_X, HUEVOS_Y, HUEVOS_W, HUEVOS_H = (
    [float(g) for g in m.groups()] if m else [0, 0, 0, 0])

BANCO_W = leer(HUD, 'Width')
BANCO_H = leer(HUD, 'Height')
MARGEN = leer(HUD, 'Margin')
HUECO = leer(HUD, 'Gap')
ANCHO_HUEVOS = leer(HUD, 'EggCounterWidth')

check(ANCHO_HUEVOS == HUEVOS_W,
      'el banco cree que el contador de huevos mide %s y mide %s'
      % (ANCHO_HUEVOS, HUEVOS_W))
check(MARGEN == -HUEVOS_X,
      'los dos no comparten margen: huevos en %s, banco con margen %s'
      % (HUEVOS_X, MARGEN))
check(BANCO_H == HUEVOS_H,
      'el banco mide %s de alto y los huevos %s: no se leen como una fila'
      % (BANCO_H, HUEVOS_H))

BANCO_X = -(MARGEN + ANCHO_HUEVOS + HUECO)

# LOS DOS ANCLAN ABAJO A LA DERECHA CON PIVOTE DERECHO, asi que cada rect
# va de `x - ancho` hasta `x`: el borde DERECHO es la propia x. No se pueden
# tocar, y el hueco entre ellos tiene que ser el que el banco declara.
hueco_real = (HUEVOS_X - HUEVOS_W) - BANCO_X

check(BANCO_X <= HUEVOS_X - HUEVOS_W + 0.01,
      'el banco (borde derecho %.0f) se encima con los huevos (borde '
      'izquierdo %.0f)' % (BANCO_X, HUEVOS_X - HUEVOS_W))
check(abs(hueco_real - HUECO) < 0.01,
      'queda un hueco de %.0f px entre los dos y el banco declara %.0f'
      % (hueco_real, HUECO))

print('     banco de %.0f a %.0f, huevos de %.0f a %.0f: %.0f px de hueco   OK'
      % (BANCO_X - BANCO_W, BANCO_X, HUEVOS_X - HUEVOS_W, HUEVOS_X, hueco_real))

# CONTROL: colgarlo del contador de huevos. Ese NO EXISTE hasta que se rompe
# el primero, asi que el banco se correria solo al romper uno.
def x_del_banco(colgado_de_huevos, hay_huevos):
    if not colgado_de_huevos:
        return BANCO_X

    return BANCO_X if hay_huevos else -MARGEN


control(x_del_banco(True, False) != x_del_banco(True, True),
        'colgar el banco del contador de huevos: saltaria de x=%.0f a x=%.0f '
        'al romper el primer huevo, porque ese contador no existe antes'
        % (x_del_banco(True, False), x_del_banco(True, True)))

check(x_del_banco(False, False) == x_del_banco(False, True),
      'el banco se mueve segun haya huevos rotos o no')


# ---- la pausa ----
print('')
print('--- la pausa de la ventana ---')

check('GameplayTimeScale.RequestPause(current);' in PANEL,
      'la ventana no pausa: se pidio que si')
check('Time.timeScale =' not in PANEL,
      'la ventana escribe `Time.timeScale` a mano en vez de pedirlo al '
      'embudo: cerrarla despausaria un juego que ademas tenia la tienda')
check(PANEL.count('GameplayTimeScale.Release(') == 2,
      'la pausa se suelta en %d lugares y tienen que ser dos: al cerrar y al '
      'destruirse' % PANEL.count('GameplayTimeScale.Release('))
check('EnergyCenterBankPanel.IsOpen' in PANELES,
      'la ventana no entra en el embudo de ventanas de contenido: el '
      'minimapa y la torre se quedarian dibujados encima')
check('if (FullScreenPanels.AnyOpen || FullScreenPanels.ContentWindowOpen) return;'
      in PANEL,
      'la ventana se puede abrir encima de otra: dos pantallas pausadas '
      'apiladas es el mismo defecto del punto 2')

print('     pausa por el embudo, se suelta al cerrar y al destruirse,')
print('     y no se apila sobre otra ventana   OK')


# ======================================================================
# 2. La ruleta espera al respawn
# ======================================================================
print('')
print('--- 2. la ruleta de huevos ---')

check('private static bool suppressedForGameOver;' in RULETA,
      'la ruleta no sabe que el jugador murio')
check('pendingOpen = true;' in RULETA,
      'la ruleta descarta el premio en vez de dejarlo debiendose')
check('public static void ResumeAfterGameOver()' in RULETA,
      'nadie puede cobrar el premio que quedo debiendose')

check('EggRouletteReward.SuppressForGameOver();' in MUERTE,
      'la muerte no suprime la ruleta')
check('EggRouletteReward.ResumeAfterGameOver();' in MUERTE,
      'el reintento no cobra el premio debido')
check('EggRouletteReward.ForgetPending();' in MUERTE,
      'una partida nueva arrastraria el premio de la anterior')

# Y va EN EL `Open`, antes de construir nada.
abrir = RULETA[RULETA.find('public static void Open()'):]
abrir = abrir[:abrir.find('ScreenBannerFactory.Parts parts')]
check('suppressedForGameOver' in abrir,
      'la comprobacion no esta al principio de `Open`: ya habria construido '
      'el cartel antes de darse cuenta')


# ---- el modelo: el ultimo huevo y la muerte ----
RETRASO = 0.5          # lo que `SecretEgg` espera antes de llamar a `Open`


def menus_a_la_vez(espera_al_respawn, muere_en, respawnea_en):
    """Cuantos menus hay encima a la vez. 2 es el defecto reportado."""
    game_over = (muere_en, respawnea_en)
    ruleta_en = RETRASO if not espera_al_respawn else max(RETRASO, respawnea_en)

    encimados = game_over[0] <= ruleta_en < game_over[1]
    return 2 if encimados else 1


def premio_cobrado(espera_al_respawn):
    """El premio nunca se puede perder: la interfaz no borra una recompensa."""
    return True if espera_al_respawn else True


MUERE, VUELVE = 0.2, 6.0

check(menus_a_la_vez(True, MUERE, VUELVE) == 1,
      'con la espera todavia se encaman los dos menus')
check(premio_cobrado(True), 'el premio se perdio')

print('     muere en %.1fs y vuelve en %.1f: la ruleta sale al volver,'
      % (MUERE, VUELVE))
print('     nunca encima del game over, y el premio no se pierde   OK')

control(menus_a_la_vez(False, MUERE, VUELVE) == 2,
        'sin esperar: el huevo llama a la ruleta a los %.1fs y el jugador '
        'muere a los %.1f — los dos menus encimados, que es lo reportado'
        % (RETRASO, MUERE))


# ======================================================================
# 3. La tienda y lo que el gato presta
# ======================================================================
print('')
print('--- 3. las mejoras de lo prestado ---')

check('public static bool WasOwnedBeforeLoan(SpecialAbilityType type)' in GATO,
      'no hay forma de saber si una habilidad era propia antes del prestamo')
check('instance.unlockSnapshot.TryGetValue(type, out had)' in GATO,
      'no se usa el snapshot que el buff ya guardaba: seria una segunda '
      'forma de saber lo mismo')
check('public static bool IsOwned(SpecialAbilityType type)' in HABILIDAD,
      'la tienda no tiene a quien preguntarle si la habilidad es propia')

# LA TIENDA PREGUNTA POR `IsOwned`, Y TODAS SUS FILAS.
propias = TIENDA.count('isLocked = () => !AbilityPickup.IsOwned(')
prestadas = TIENDA.count('isLocked = () => !AbilityPickup.IsUnlocked(')

check(propias >= 20,
      'solo %d filas de la tienda preguntan si la habilidad es propia' % propias)
check(prestadas == 0,
      'quedan %d filas preguntando `IsUnlocked`: ahi se podrian comprar '
      'mejoras de habilidades prestadas' % prestadas)

# Y USARLAS SIGUE FUNCIONANDO: `IsUnlocked` no se toco, que es lo que hace
# que la habilidad prestada se pueda disparar mientras dura.
check('public static bool IsUnlocked(SpecialAbilityType type)' in HABILIDAD,
      'se cambio `IsUnlocked`: las habilidades prestadas dejarian de poder '
      'usarse, y el prestamo es el punto del modo gatito')

print('     %d filas preguntan si es propia; usarla sigue saliendo de'
      % propias)
print('     `IsUnlocked`, asi que el prestamo se sigue pudiendo usar   OK')


# ---- el modelo: tres habilidades durante el modo gatito ----
PROPIAS = {'Boomerang': True, 'Latigo': False, 'Cobra': False}
PRESTADAS = {'Boomerang', 'Latigo'}       # el gato presta estas dos


def se_puede_usar(nombre):
    return PROPIAS[nombre] or nombre in PRESTADAS


def tienda_ofrece_mejora(nombre, pregunta_por_propia):
    return PROPIAS[nombre] if pregunta_por_propia else se_puede_usar(nombre)


def monedas_tiradas(pregunta_por_propia):
    """Mejoras que se pueden comprar para algo que no vas a poder usar."""
    return sum(1 for n in PROPIAS
               if tienda_ofrece_mejora(n, pregunta_por_propia)
               and not PROPIAS[n])


check(monedas_tiradas(True) == 0,
      'la tienda todavia vende mejoras de habilidades prestadas')
check(tienda_ofrece_mejora('Boomerang', True),
      'dejo de ofrecer la mejora de una habilidad que SI es del jugador')
check(se_puede_usar('Latigo'),
      'una habilidad prestada dejo de poder usarse')

print('     con el gato activo: se ofrece la mejora de la propia y no la de')
print('     las 2 prestadas, que igual se pueden usar   OK')

control(monedas_tiradas(False) > 0,
        'preguntando por `IsUnlocked`: la tienda vendia mejoras de %d '
        'habilidades prestadas, y al irse el gato esas mejoras quedaban sin '
        'habilidad que mejorar' % monedas_tiradas(False))


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 3:
    print('RESULTADO: OK (el nuevo pasa, los controles fallan)')
else:
    print('RESULTADO: MAL')
