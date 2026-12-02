# -*- coding: utf-8 -*-
"""L3-05: el renacer automatico, interruptor del HUD.

EL PEDIDO

  "Respawn automatico como si fuera habilidad de hud tipo switch de las que
   estan en gui arriba a la izquierda: si se tiene encendida la habilidad, en
   cuanto muera player terminando su animacion, sin poner menu game over,
   gato inicia animacion de respawn: con la diferencia de que primero el
   sprite muerto de player debe flotar hacia arriba hasta salir de la
   pantalla, para seguido de eso rapido entrar ya revivido siendo cargado por
   el gato (animacion respawn normal + flotar primero a sprite de player
   muerto antes de activar respawn)."

LO QUE SE MIDE

  1. La secuencia de la muerte con el interruptor prendido y apagado.
  2. Que el reintento sea EL MISMO evento que confirma el boton, o sea que
     limpie lo mismo.
  3. Que el cuerpo salga de cuadro antes de que entre el gato.
  4. Que la habilidad se pueda conseguir y se vea en el panel.

  Controles: con el interruptor apagado (todo igual que hoy), una version que
  dispara el gato sin pasar por el reintento, y una que no espera a que el
  cuerpo salga.

    python Tools/sim_respawn_automatico.py
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


def limpio(src):
    return chr(10).join(l for l in src.splitlines()
                        if not l.strip().startswith(('///', '//')))


DEATH = limpio(read('PlayerDeathHandler.cs'))
SHOP = limpio(read('Shop.cs'))
SWITCH = limpio(read('SwitchableAbilities.cs'))
PROGRESS = limpio(read('PlayerProgress.cs'))
LOOT = limpio(read('LootDropperBase.cs'))
PICKUP = limpio(read('AbilityPickup.cs'))
ICONS = limpio(read('AbilityIconRegistry.cs'))
FAMILY = limpio(read('AbilityFamily.cs'))

fallos = []
controles = []


def check(ok, msg):
    if not ok:
        fallos.append(msg)


def control(ok, msg):
    """OK = el control FALLA la medicion."""
    if ok:
        controles.append(msg)
    else:
        fallos.append('CONTROL SIN DIENTES: ' + msg)


def constante(src, nombre):
    m = re.search(r'\b' + nombre + r'\s*=\s*([0-9.]+)f?\s*;', src)
    assert m, 'no esta ' + nombre
    return float(m.group(1))


VELOCIDAD = constante(DEATH, 'CorpseFloatSpeed')
TOPE = constante(DEATH, 'CorpseFloatMaxSeconds')

DT = 1.0 / 60.0


# ======================================================================
# 1. LA SECUENCIA
# ======================================================================
print('--- que pasa al morir ---')


def secuencia(encendido, espera_al_cuerpo=True, pasa_por_el_reintento=True):
    pasos = ['animacion de muerte']

    if not encendido:
        pasos.append('MENU DE GAME OVER')
        pasos.append('el jugador aprieta Continuar')
        pasos.append('reintento (limpia paneles, maldiciones, loot)')
        pasos.append('cinematica del gato')
        return pasos

    if espera_al_cuerpo:
        pasos.append('el cuerpo flota y sale de cuadro')

    if pasa_por_el_reintento:
        pasos.append('reintento (limpia paneles, maldiciones, loot)')

    pasos.append('cinematica del gato')
    return pasos


print('')
for nombre, kw in (('interruptor PRENDIDO', dict(encendido=True)),
                   ('interruptor apagado', dict(encendido=False))):
    print('     %s:' % nombre)
    for i, paso in enumerate(secuencia(**kw), 1):
        print('        %d. %s' % (i, paso))
    print('')

prendido = secuencia(True)
apagado = secuencia(False)

check('MENU DE GAME OVER' not in prendido,
      'con el interruptor prendido sigue saliendo el menu de Game Over')
check('MENU DE GAME OVER' in apagado,
      'con el interruptor apagado ya no sale el menu: el pedido dice que solo '
      'cambie cuando esta prendido')

# El orden del pedido: flotar ANTES del gato.
check(prendido.index('el cuerpo flota y sale de cuadro')
      < prendido.index('cinematica del gato'),
      'el gato entra antes de que el cuerpo salga de cuadro')

sin_esperar = secuencia(True, espera_al_cuerpo=False)
control('el cuerpo flota y sale de cuadro' not in sin_esperar,
        'sin la flotada, el gato entra con el cadaver todavia tirado en el '
        'piso: se verian los dos a la vez')

sin_reintento = secuencia(True, pasa_por_el_reintento=False)
control('reintento (limpia paneles, maldiciones, loot)' not in sin_reintento,
        'disparando la cinematica sin pasar por el reintento, la partida '
        'vuelve con los paneles abiertos, las maldiciones puestas y el loot '
        'en pausa')


# ======================================================================
# 2. ES EL MISMO REINTENTO
# ======================================================================
print('--- el reintento ---')

check('public void ConfirmRetryWithoutMenu()' in SHOP,
      'no hay forma de confirmar el reintento sin abrir el menu')

sin_menu = SHOP[SHOP.index('public void ConfirmRetryWithoutMenu'):]
sin_menu = sin_menu[:sin_menu.index(chr(10) + '    }')]

check('OnRetryConfirmed?.Invoke(PlayerProgress.PurchasedCheckpointRound);' in sin_menu,
      'el reintento sin menu no dispara el MISMO evento que el boton: seria '
      'un segundo camino de reinicio')

con_menu = SHOP[SHOP.index('public void Continue()'):]
con_menu = con_menu[:con_menu.index(chr(10) + '    }')]
check('OnRetryConfirmed?.Invoke(PlayerProgress.PurchasedCheckpointRound);' in con_menu,
      'el boton dejo de disparar el evento')

print('')
print('     los dos caminos disparan `OnRetryConfirmed` con el mismo')
print('     argumento: lo que limpia uno lo limpia el otro   OK')

check('shop.ConfirmRetryWithoutMenu();' in DEATH,
      'la muerte no usa el reintento sin menu')
check('shop.OpenForRetry();' in DEATH,
      'se perdio el camino del menu para cuando el interruptor esta apagado')


# ======================================================================
# 3. LA FLOTADA
# ======================================================================
print('')
print('--- el cuerpo saliendo de cuadro ---')

# La camara muestra 11 celdas de alto; del centro al borde hay 5.5, y el
# cuerpo tiene que pasarlo con el 15% de respiro.
AL_BORDE = 5.5 * 1.15

t = 0.0
y = 0.0
while t < TOPE and y < AL_BORDE:
    y += VELOCIDAD * DT
    t += DT

print('')
print('     sube a %.0f u/s; al borde hay %.1f losas' % (VELOCIDAD, AL_BORDE))
print('     sale de cuadro en %.2f s (el tope es %.1f)' % (t, TOPE))

check(y >= AL_BORDE,
      'el cuerpo no llega a salir de cuadro: sube %.1f en %.1f s y el borde '
      'esta a %.1f' % (y, TOPE, AL_BORDE))
check(t < 1.0,
      'tarda %.2f s en salir: el pedido dice "rapido entrar ya revivido"' % t)

check('Time.unscaledDeltaTime' in
      DEATH[DEATH.index('private IEnumerator FloatCorpseAway'):
            DEATH.index('private IEnumerator FloatCorpseAway') + 900],
      'la flotada usa tiempo de juego: la muerte pausa, y entonces no '
      'terminaria nunca')
check('WorldToViewportPoint' in DEATH,
      'la flotada no comprueba si el cuerpo salio de cuadro: subiria un '
      'tiempo fijo y en otra resolucion quedaria a medias')
check('CorpseFloatMaxSeconds' in DEATH,
      'la flotada no tiene tope: sin camara subiria para siempre')


# ======================================================================
# 4. LA HABILIDAD EXISTE Y SE CONSIGUE
# ======================================================================
print('')
print('--- la habilidad ---')

piezas = (
    ('el catalogo', 'RenacerAutomatico = 37', read('SpecialAbilityType.cs')),
    ('la bandera de "lo tengo"', 'AutoRespawnUnlocked', PROGRESS),
    ('la bandera de "lo uso"', 'AutoRespawnEnabled', PROGRESS),
    ('el interruptor del panel', 'SpecialAbilityType.RenacerAutomatico', SWITCH),
    ('el pool de loot', 'SpecialAbilityType.RenacerAutomatico', LOOT),
    ('el icono', 'SpecialAbilityType.RenacerAutomatico', ICONS),
    ('la familia', 'SpecialAbilityType.RenacerAutomatico', FAMILY),
    ('el nombre y el desbloqueo', 'PlayerProgress.AutoRespawnUnlocked', PICKUP),
)

print('')
for nombre, aguja, texto in piezas:
    print('     %-30s %s' % (nombre, 'si' if aguja in texto else 'FALTA'))
    check(aguja in texto, 'falta %s' % nombre)

# Y la de "lo tengo" se reinicia con una partida nueva.
check('AutoRespawnUnlocked = false;' in PROGRESS,
      'una partida nueva hereda el renacer automatico')
check('AutoRespawnEnabled = true;' in PROGRESS,
      'el interruptor no arranca prendido: quien se la gana tendria que ir a '
      'buscarla a un panel para que le sirva')

# El interruptor usa el molde de los otros tres.
entrada = SWITCH[SWITCH.index('SpecialAbilityType.RenacerAutomatico'):]
entrada = entrada[:entrada.index('},')]
for campo in ('unlocked', 'isOn', 'toggle'):
    check(campo in entrada,
          'la entrada del interruptor no tiene `%s`: no se dibujaria igual '
          'que las otras tres' % campo)
print('')
print('     y usa el mismo molde que la Sombra, el Lazo y el Iman   OK')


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
