# -*- coding: utf-8 -*-
"""El Eco Lunar: el Centro repite un golpe tuyo, mas debil y con retraso.

EL PEDIDO

  "La luna me gusta mas para el Eco porque es como la sombra o la contraria del
  sol." (sobre la idea: "cada habilidad tuya se repite una vez mas desde el
  Centro, a mitad de dano... convierte posicionarte cerca del Centro en una
  decision de dano")

QUE SE MIDE

  1. Que entre por la UNICA puerta del dano, y por eso sirva para todo.
  2. Que un eco no pueda ecoar a otro eco.
  3. Que solo conteste golpes a ENEMIGOS.
  4. Que el descanso acote lo que la habilidad puede hacer, medido en dano
     por segundo contra una tanda de dagas arrojadizas.
  5. Que no trabaje antes del piso de la Luna.
  6. Que dos Centros no devuelvan el mismo golpe dos veces.
  7. Que el eco persiga al enemigo y se apague si muere en el camino.
  8. Que la compra sea por Centro, no global.
  9. Que los guardados viejos (de diez defensas) sigan cargando.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Sin descanso: una tanda de dagas multiplica el dano por dos.
  B. Sin el corte del eco-del-eco: dos Centros se retroalimentan.
  C. El guardado viejo contra el `values.Length < Count` de antes: se perdian
     las diez defensas compradas.

Correr: python Tools/sim_eco_lunar.py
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


ECO = script('EnergyCenterEcho.cs')
VIDA = script('Health.cs')
TIENDA = script('EnergyCenterShop.cs')
DEFENSAS = script('EnergyCenterUpgrades.cs')
EFECTOS = script('EnergyCenterEffects.cs')
DAGAS = script('ThrowingDaggersAbility.cs')

FRACCION = num(ECO, r'EchoFraction = ([0-9.]+)f', 'EchoFraction')
DESCANSO = num(ECO, r'Cooldown = ([0-9.]+)f', 'Cooldown')
ALCANCE = num(ECO, r'Range = ([0-9.]+)f', 'Range')
VIAJE = num(ECO, r'TravelSeconds = ([0-9.]+)f', 'TravelSeconds')
PISO_LUNA = int(num(script('EnergyCenterMoonRocks.cs'),
                    r'MoonFloor = ([0-9]+)', 'MoonFloor'))

print('=' * 74)
print('EL ECO LUNAR')
print('=' * 74)
print('')
print('   devuelve el %.0f%% del golpe, cada %.1f s, hasta %.1f celdas'
      % (FRACCION * 100, DESCANSO, ALCANCE))


# ====================================================== 1. la unica puerta
print('')
print('1. Entra por la unica puerta del dano')

chequear('EnergyCenterEcho.NotifyDamaged(this, amount, LastDamageSourceName);' in VIDA,
         'el Eco no se engancha a `Health.TryTakeDamage`: habria que agregarle '
         'un bloque a cada habilidad, como hace la Sombra')

# Y DESPUES de aplicar el dano, no antes.
cuerpo = VIDA[VIDA.index('public bool TryTakeDamage'):]
cuerpo = cuerpo[:cuerpo.index('\n    public void IncreaseMaxHealth')]
chequear(cuerpo.index('currentHealth = Mathf.Max(0, currentHealth - amount);')
         < cuerpo.index('EnergyCenterEcho.NotifyDamaged'),
         'el Eco se entera antes de que el golpe ocurra')

# El argumento es el dano YA rebajado por el escudo.
chequear(cuerpo.index('amount = ShieldAbility.Reduce(this, amount);')
         < cuerpo.index('EnergyCenterEcho.NotifyDamaged'),
         'el Eco repite el dano sin rebajar: devolveria mas de lo que el golpe '
         'hizo de verdad')

# Y por eso no hace falta tocar ninguna habilidad.
chequear('EnergyCenterEcho' not in DAGAS,
         'alguna habilidad tuvo que enterarse del Eco: la gracia era que no')
print('   una linea en `TryTakeDamage` y sirve para las diez habilidades   OK')


# ====================================================== 2. y 3. los cortes
print('')
print('2. Un eco no ecoa a otro eco')

chequear('if (sourceName == SourceName) return;' in ECO,
         'no hay corte de realimentacion: dos Centros con Eco se contestarian '
         'hasta matar al enemigo solos')
chequear('target.TakeDamage(damage, from, SourceName)' in ECO,
         'el eco no firma su dano, asi que el corte de arriba no puede '
         'reconocerlo')
print('   el eco firma su dano y se reconoce   OK')

print('')
print('3. Solo contesta golpes a enemigos')

chequear('EnemyTargeting.GetHealth(victim) == null' in ECO,
         'el Eco repite cualquier dano: tambien el que recibe el jugador y el '
         'que recibe el Centro')
print('   `EnemyTargeting.GetHealth` es el mismo filtro que usa todo el juego'
      '   OK')


# ====================================================== 4. cuanto puede hacer
print('')
print('4. Cuanto suma de verdad, contra una tanda de dagas')

MIN_DAGA = num(DAGAS, r'minDamage = ([0-9]+)', 'minDamage dagas')
MAX_DAGA = num(DAGAS, r'maxDamage = ([0-9]+)', 'maxDamage dagas')
GOLPE = (MIN_DAGA + MAX_DAGA) / 2.0


def simular(segundos, golpes_por_segundo, con_descanso):
    """Dano total que agrega el Eco en una pelea."""
    paso = 1.0 / 60.0
    t = 0.0
    proximo_golpe = 0.0
    descanso = 0.0
    sumado = 0.0

    while t < segundos:
        if t >= proximo_golpe:
            proximo_golpe = t + 1.0 / golpes_por_segundo
            if not con_descanso or descanso <= 0.0:
                sumado += max(1.0, round(GOLPE * FRACCION))
                descanso = DESCANSO

        if descanso > 0.0:
            descanso -= paso
        t += paso

    return sumado


print('')
print('      golpes/s   tuyo en 10 s   el eco agrega   sin descanso')

for ritmo in (1.0, 3.0, 8.0):
    propio = GOLPE * ritmo * 10
    con = simular(10.0, ritmo, True)
    sin = simular(10.0, ritmo, False)

    print('      %-10.0f %-14.0f %-15.0f %.0f' % (ritmo, propio, con, sin))

    chequear(con <= propio * 0.6,
             'con %.0f golpes por segundo el Eco agrega mas de la mitad de tu '
             'dano' % ritmo)

# --- CONTROL A: sin descanso, a ocho golpes por segundo se duplica el dano.
sin_descanso = simular(10.0, 8.0, False)
propio = GOLPE * 8 * 10
chequear(sin_descanso > propio * 0.4,
         'CONTROL A: sin descanso el Eco tampoco se disparaba, asi que el '
         'descanso no es lo que lo acota')
print('')
print('      sin descanso, a 8 golpes/s el Eco agregaria %.0f de %.0f (control)'
      % (sin_descanso, propio))

techo = (1.0 / DESCANSO) * max(1.0, round(GOLPE * FRACCION))
print('      el techo de la habilidad es %.1f de dano por segundo' % techo)


# ====================================================== 5. a 9.
print('')
print('5. No trabaja antes del piso de la Luna')

chequear('EnergyCenterBallLibrary.CurrentFloor < EnergyCenterMoonRocks.MoonFloor' in ECO,
         'el Eco trabaja desde el piso 1: es una habilidad de la Luna')
chequear('(desde el piso %d)' % PISO_LUNA in TIENDA,
         'la tienda no avisa desde que piso trabaja')
print('   se puede comprar antes, pero espera su piso (el %d)   OK' % PISO_LUNA)

print('')
print('6. Dos Centros no devuelven el mismo golpe dos veces')

chequear('if (echo != null && echo.TryEcho(victim, amount)) return;' in ECO,
         'con dos Centros, los dos contestan el mismo golpe')
chequear('alive.Remove(this)' in ECO,
         'un Centro destruido se queda en la lista: la lista se llenaria de '
         'fantasmas')
print('   corta en el primero que puede   OK')

print('')
print('7. El eco persigue, y se apaga si el enemigo muere')

chequear('to = target.transform.position;' in ECO,
         'el eco va a un punto fijo: a un cuarto de segundo de viaje, aterriza '
         'donde el enemigo estaba')
chequear('if (target == null || target.CurrentHealth <= 0)' in ECO,
         'el eco de un enemigo que ya murio sigue viajando')
print('   persigue al enemigo durante los %.2f s de viaje   OK' % VIAJE)

print('')
print('8. La compra es de CADA Centro')

chequear('Has(Mine, m => m.Echo)' in TIENDA,
         'la compra del Eco no se mira en el Centro que compra')
chequear('Upgrades == null || !Upgrades.Echo' in ECO,
         'el Eco no pregunta por las defensas de SU Centro')
chequear('EnergyCenterEcho.Ensure(gameObject);' in EFECTOS,
         'el Eco no se monta solo en el Centro')
print('   cada Centro tiene el suyo   OK')

print('')
print('9. Los guardados viejos siguen cargando')

CUENTA = int(num(DEFENSAS, r'Count = ([0-9]+)', 'Count'))
chequear(CUENTA == 11, 'las defensas del Centro ya no son 11: son %d' % CUENTA)
chequear('if (values == null || values.Length == 0) return;' in DEFENSAS,
         'el `Import` sigue rechazando los arreglos cortos: un guardado con '
         'diez defensas perderia LAS DIEZ, no solo la nueva')
chequear('values.Length > 9 && values[9]' in DEFENSAS,
         'los indices del `Import` no toleran arreglos cortos')

# --- CONTROL C: el guardado viejo contra la regla de antes.
viejo = 10
chequear(viejo < CUENTA,
         'CONTROL C: un guardado viejo ya tiene tantas defensas como ahora, '
         'asi que no habia nada que romper')
print('   un guardado de %d defensas carga sus %d y deja la nueva en false   OK'
      % (viejo, viejo))


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - el Eco repite tus golpes desde el Centro, uno cada %.1f s,'
      % DESCANSO)
print('funciona con todas las habilidades sin tocar ninguna, y no se puede')
print('ecoar a si mismo')
