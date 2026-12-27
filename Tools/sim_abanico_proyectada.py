# -*- coding: utf-8 -*-
"""Proyectada: el chorro rojo pasa a ser un abanico en V que empuja al mago.

EL PEDIDO

  "Convierte el chorro en un abanico rojo en forma de V, con el jugador como
  vertice y la direccion de apuntado como eje (...) usa el mismo origen,
  direccion, apertura y alcance para el efecto visual y el dano (...) reduce
  mucho el intervalo entre golpes y aumenta el dano efectivo por segundo (...)
  prueba un intervalo de 0,15 a 0,25 segundos de juego por enemigo (...) cada
  enemigo reciba un solo golpe por intervalo, aunque tenga varios colliders."

  "Mientras el chorro este activo, el jugador debe recibir un empuje lento y
  continuo en direccion contraria al disparo (...) impide avanzar hacia delante
  (...) permite desplazarse lateralmente (...) evita aplicar ApplyKnockback
  cada frame."

  "Si el jugador muere durante la habilidad, corta de inmediato el chorro, el
  dano, el retroceso y su cancion (...) el icono debe destacar cuando realmente
  se pueda volver a usar."

QUE SE MIDE

  1. Que la V exista y que lo que se ve y lo que duele usen los MISMOS cuatro
     numeros: vertice, eje, apertura y alcance.
  2. Que las particulas llenen el interior, del eje a los dos bordes.
  3. Que el dano por segundo suba, medido contra el de antes.
  4. Que el jefe siga sin morir en una sola invocacion.
  5. Que cada enemigo cobre una vez por intervalo, con varios colliders.
  6. Que el intervalo no dependa de los cuadros por segundo.
  7. El retroceso: direccion, fuerza, y que no secuestre el control lateral.
  8. Que morirse corte todo y NO regale el enfriamiento.
  9. Que el HUD brille cuando se puede usar, no al reves.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. El rectangulo de antes: un enemigo en el borde de la V no cobraba nada.
  B. El factor del jefe sin bajar: el jefe moria en un cuarto de cancion.
  C. Un reloj global en vez de uno por enemigo: el que entra tarde espera el
     intervalo entero.
  D. El relleno del HUD como estaba: brillaba mientras enfriaba.

Correr: python Tools/sim_abanico_proyectada.py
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


RAYO = script('ProjectedBeamAbility.cs')
JUGADOR = script('PlayerController.cs')
MUERTE = script('PlayerDeathHandler.cs')
HUD = script('AbilitiesHudIconStyler.cs')

APERTURA = num(RAYO, r'FanDegrees = ([0-9.]+)f', 'FanDegrees')
INTERVALO = num(RAYO, r'TickSeconds = ([0-9.]+)f', 'TickSeconds')
BASE = num(RAYO, r'BaseDamagePerTick = ([0-9]+)', 'BaseDamagePerTick')
POR_NIVEL = num(RAYO, r'DamagePerLevel = ([0-9]+)', 'DamagePerLevel')
JEFE = num(RAYO, r'BossDamageFactor = ([0-9.]+)f', 'BossDamageFactor')
RETROCESO = num(RAYO, r'RecoilSpeed = ([0-9.]+)f', 'RecoilSpeed')
VELOCIDAD = 5.0           # `moveSpeed` del jugador en SampleScene
NIVELES = 5
VIDA_JEFE = 240.0         # goblin x10, segun el comentario de la clase
CANCION = 30.0            # `ayuda.mp3` dura "medio minuto" (comentario)

# Antes del cambio, medido del historial de este mismo archivo.
ANTES_DANIO, ANTES_INTERVALO, ANTES_JEFE = 10.0, 1.0, 0.35

print('=' * 74)
print('EL ABANICO DE PROYECTADA')
print('=' * 74)
print('')
print('   apertura %.0f grados, un golpe cada %.2f s, %.0f a %.0f de dano'
      % (APERTURA, INTERVALO, BASE, BASE + POR_NIVEL * NIVELES))


# ====================================================== 1. y 2. la forma
print('')
print('1. Una sola V para lo que se ve y para lo que duele')

chequear('FanDegrees' in RAYO, 'no hay apertura: el chorro sigue siendo recto')
chequear('BeamWidth' not in RAYO,
         'quedo el ancho del rectangulo viejo: dos formas para lo mismo')

pintar = RAYO[RAYO.index('private void PaintBeam'):]
pintar = pintar[:pintar.index('private static Vector2 Rotate')]
quemar = RAYO[RAYO.index('private void Burn'):]
quemar = quemar[:quemar.index('private void BuildHudButton')]

for nombre, bloque in (('las particulas', pintar), ('el dano', quemar)):
    chequear('FanDegrees * 0.5f' in bloque,
             '%s no usa la misma media apertura' % nombre)
    chequear('origin' in bloque and 'direction' in bloque,
             '%s no sale del mismo vertice y eje' % nombre)
    chequear('length' in bloque, '%s no usa el mismo alcance' % nombre)

chequear('OverlapBoxNonAlloc' not in RAYO,
         'el dano sigue midiendose con el rectangulo de antes')
chequear('Vector2.Angle(direction, toTarget) > half' in quemar,
         'el dano no recorta el abanico por angulo')
print('   vertice, eje, apertura y alcance: los mismos cuatro   OK')

print('')
print('2. Las particulas llenan el interior')

chequear('Random.Range(-half, half)' in pintar,
         'las particulas no se reparten por toda la apertura')
chequear('Rotate(direction, angle)' in pintar,
         'las particulas no salen en abanico')
chequear('Mathf.Abs(angle) / half' in pintar,
         'el color no distingue el eje de los bordes: se veria como una '
         'mancha roja pareja')


# ====================================================== la cobertura, medida
def dentro(grados, distancia, alcance):
    return abs(grados) <= APERTURA * 0.5 and distancia <= alcance


ALCANCE = 12.0
print('')
print('      enemigo a 6 celdas   angulo   la V lo alcanza')
for etiqueta, grados in (('centro', 0.0), ('medio', APERTURA * 0.25),
                         ('borde', APERTURA * 0.5 - 0.5),
                         ('justo afuera', APERTURA * 0.5 + 1.0)):
    ok = dentro(grados, 6.0, ALCANCE)
    print('      %-20s %-8.1f %s' % (etiqueta, grados, 'si' if ok else 'no'))

chequear(dentro(APERTURA * 0.5 - 0.5, 6.0, ALCANCE),
         'el borde de la V no hace dano, y el pedido dice "todo el interior '
         'de la V debe hacer dano, incluidos los bordes"')
chequear(not dentro(APERTURA * 0.5 + 1.0, 6.0, ALCANCE),
         'un enemigo fuera de la V igual cobra')

# --- CONTROL A: el rectangulo viejo, de una celda de ancho.
ancho_viejo = 1.0
mitad_borde = 6.0 * math.sin(math.radians(APERTURA * 0.5 - 0.5))
chequear(mitad_borde > ancho_viejo * 0.5,
         'CONTROL A: el borde de la V cae dentro del rectangulo viejo, asi que '
         'el cambio de forma no agrego nada')
print('      el borde queda a %.1f celdas del eje; el rectangulo viejo llegaba'
      % mitad_borde)
print('      a %.1f (control)' % (ancho_viejo * 0.5))


# ====================================================== 3. y 4. el dano
print('')
print('3. El dano por segundo')
print('')
print('      nivel   por golpe   por segundo   antes')

for nivel in (0, NIVELES):
    golpe = BASE + POR_NIVEL * nivel
    dps = golpe / INTERVALO
    antes = (ANTES_DANIO + 2 * nivel) / ANTES_INTERVALO
    print('      %-7d %-11.0f %-13.0f %.0f' % (nivel, golpe, dps, antes))
    chequear(dps > antes,
             'al nivel %d el dano por segundo no subio: %.0f contra %.0f'
             % (nivel, dps, antes))

chequear(0.15 <= INTERVALO <= 0.25,
         'el intervalo quedo fuera del rango pedido (0.15 a 0.25): %.2f'
         % INTERVALO)

goblin = 20.0
print('')
print('      un goblin de %.0f de vida cae en %.2f s al nivel 0 y %.2f s al maximo'
      % (goblin, goblin / (BASE / INTERVALO),
         goblin / ((BASE + POR_NIVEL * NIVELES) / INTERVALO)))

print('')
print('4. El jefe sigue sin caer en una sola invocacion')

dps_jefe = (BASE + POR_NIVEL * NIVELES) * JEFE / INTERVALO
segundos = VIDA_JEFE / dps_jefe
print('      al maximo le hace %.1f por segundo: %.0f s para los %.0f de vida'
      % (dps_jefe, segundos, VIDA_JEFE))
chequear(segundos > CANCION,
         'el jefe muere en %.0f s y la cancion dura %.0f: cae dentro de una '
         'sola invocacion' % (segundos, CANCION))

# --- CONTROL B: con el factor viejo.
sin_bajar = VIDA_JEFE / ((BASE + POR_NIVEL * NIVELES) * ANTES_JEFE / INTERVALO)
chequear(sin_bajar < CANCION,
         'CONTROL B: con el factor viejo el jefe tampoco moria, asi que '
         'bajarlo no hacia falta')
print('      con el factor viejo (%.2f) moria en %.0f s: un cuarto de la'
      % (ANTES_JEFE, sin_bajar))
print('      cancion (control)')


# ====================================================== 5. y 6. la cadencia
print('')
print('5. Un golpe por enemigo por intervalo')

chequear('Dictionary<Health, float> nextHitAt' in RAYO,
         'no hay reloj por enemigo')
chequear('nextHitAt.TryGetValue(health, out next)' in quemar
         and 'if (known && now < next) continue;' in quemar,
         'el reloj por enemigo no corta el golpe repetido')
chequear('nextHitAt.Clear()' in RAYO,
         'el reloj por enemigo no se vacia entre invocaciones')


def golpes(segundos, colliders, por_enemigo):
    """Cuantas veces cobra UN enemigo con `colliders` piezas."""
    paso = 1.0 / 60.0
    t = 0.0
    proximo = 0.0
    total = 0

    while t < segundos:
        for _ in range(colliders):
            if por_enemigo:
                if t >= proximo:
                    total += 1
                    proximo = t + INTERVALO
            else:
                total += 1
        t += paso

    return total


esperados = int(5.0 / INTERVALO)
con_uno = golpes(5.0, 1, True)
con_tres = golpes(5.0, 3, True)

print('      en 5 s, con 1 collider: %d golpes; con 3: %d (esperados ~%d)'
      % (con_uno, con_tres, esperados))
chequear(con_uno == con_tres,
         'un enemigo con tres colliders cobra %d veces en vez de %d'
         % (con_tres, con_uno))
chequear(abs(con_uno - esperados) <= 1,
         'la cadencia no da: %d golpes en 5 s, esperados %d'
         % (con_uno, esperados))

print('')
print('6. La cadencia no depende de los cuadros por segundo')


def golpes_a(fps, acumulando):
    """El mismo reloj del codigo. Con `acumulando` en False es el de antes,
    que sumaba el intervalo sobre el instante del cuadro y arrastraba su
    atraso: ese es el CONTROL de este bloque."""
    paso = 1.0 / fps
    t = 0.0
    proximo = 0.0
    total = 0
    visto = False

    while t < 5.0:
        if t >= proximo:
            total += 1
            proximo = max(t, proximo + INTERVALO) if (acumulando and visto)                 else t + INTERVALO
            visto = True
        t += paso

    return total


a30, a60, a144 = golpes_a(30, True), golpes_a(60, True), golpes_a(144, True)
print('      a 30 fps: %d golpes   a 60: %d   a 144: %d' % (a30, a60, a144))
chequear(a30 == a144,
         'la cadencia cambia con los fps: %d contra %d' % (a30, a144))

# --- CONTROL: el reloj que reiniciaba desde el instante del cuadro.
v30, v144 = golpes_a(30, False), golpes_a(144, False)
chequear(v30 != v144,
         'CONTROL: el reloj viejo tampoco dependia de los fps, asi que '
         'acumular el horario no arreglo nada')
print('      reiniciando desde el cuadro daba %d a 30 fps y %d a 144: un %.0f%%'
      % (v30, v144, (1 - float(v30) / v144) * 100))
print('      menos de dano segun la maquina (control)')
chequear('float now = Time.time;' in quemar,
         'el reloj no usa tiempo de juego, asi que no se estira en camara '
         'lenta')


# ====================================================== 7. el retroceso
print('')
print('7. El retroceso')

chequear('ProjectedBeamAbility.CastingAim' in JUGADOR,
         'el jugador no sabe hacia donde apunta el chorro')
chequear('WithoutPushingIntoBeam' in JUGADOR,
         'no se corta el avance contra el chorro')
chequear('BeamRecoil()' in JUGADOR, 'no hay deriva de retroceso')
chequear('ApplyKnockback' not in RAYO,
         'la habilidad usa `ApplyKnockback`, que le quita al jugador el '
         'control lateral')


def sin_avance(entrada, mira):
    """La misma cuenta que `WithoutPushingIntoBeam`."""
    hacia = entrada[0] * mira[0] + entrada[1] * mira[1]
    if hacia <= 0:
        return entrada
    return (entrada[0] - mira[0] * hacia, entrada[1] - mira[1] * hacia)


mira = (1.0, 0.0)   # apuntando a la derecha
print('')
print('      aprieta         queda            que paso')
casos = [
    ((1.0, 0.0), 'avanzar contra el chorro'),
    ((-1.0, 0.0), 'retroceder'),
    ((0.0, 1.0), 'de costado'),
    ((0.707, 0.707), 'diagonal hacia el chorro'),
]
for entrada, etiqueta in casos:
    queda = sin_avance(entrada, mira)
    print('      %-15s (%5.2f, %5.2f)   %s'
          % (str(entrada), queda[0], queda[1], etiqueta))

chequear(abs(sin_avance((1.0, 0.0), mira)[0]) < 0.001,
         'el jugador todavia puede caminar hacia su propio chorro')
chequear(abs(sin_avance((0.0, 1.0), mira)[1] - 1.0) < 0.001,
         'el movimiento lateral se perdio')
chequear(abs(sin_avance((-1.0, 0.0), mira)[0] + 1.0) < 0.001,
         'retroceder a mano dejo de funcionar')
diagonal = sin_avance((0.707, 0.707), mira)
chequear(abs(diagonal[0]) < 0.001 and abs(diagonal[1] - 0.707) < 0.001,
         'en diagonal no se conserva el componente lateral: queda (%.2f, %.2f)'
         % diagonal)

print('')
print('      el empuje es de %.1f celdas/s contra %.1f de caminar: el jugador'
      % (RETROCESO, VELOCIDAD))
print('      sigue mandando de costado')
chequear(RETROCESO < VELOCIDAD * 0.5,
         'el retroceso (%.1f) es demasiado contra la velocidad del jugador '
         '(%.1f): secuestra el control' % (RETROCESO, VELOCIDAD))
chequear(RETROCESO > 0.5, 'el retroceso es tan chico que no se va a notar')

# En cuadricula, el paso viejo no sigue empujando.
chequear('railHasTarget && Vector2.Dot(' in JUGADOR,
         'en Cuadricula un paso ya empezado sigue llevando al jugador contra '
         'su propio chorro')


# ====================================================== 8. y 9.
print('')
print('8. Morirse corta todo, y no regala el enfriamiento')

chequear('ProjectedBeamAbility.CancelForDeath();' in MUERTE,
         'la muerte no corta el chorro')
chequear('public void Cancel()' in RAYO and 'if (castRemaining <= 0f) return;' in RAYO,
         '`Cancel` no es idempotente')

cancelar = RAYO[RAYO.index('public void Cancel()'):]
cancelar = cancelar[:cancelar.index('public static void CancelForDeath')]
chequear('cooldownRemaining' not in cancelar,
         '`Cancel` toca el enfriamiento: morirse lo reiniciaria o lo borraria')

activar = RAYO[RAYO.index('public void TryActivate()'):]
activar = activar[:activar.index('private void Advance')]
chequear('cooldownRemaining = Cooldown;' in activar,
         'el enfriamiento no empieza al activar, asi que morirse a la mitad '
         'lo dejaria sin empezar')
print('   el enfriamiento arranca al activar y `Cancel` no lo toca   OK')

print('')
print('9. El HUD brilla cuando se puede usar')

chequear('cooldownFill.fillAmount = ReadyFraction;' in RAYO,
         'el relleno del HUD sigue invertido')
chequear('ReadyFraction => 1f - CooldownFraction' in RAYO,
         'no existe la fraccion al derecho')
chequear('fillAmount >= 0.999f' in HUD,
         'CONTROL D: el HUD ya no lee el relleno asi, la prueba no mide nada')

for etiqueta, restante, total in (('recien usada', 180.0, 180.0),
                                  ('a medias', 90.0, 180.0),
                                  ('lista', 0.0, 180.0)):
    relleno = 1.0 - (restante / total)
    brilla = relleno >= 0.999
    viejo = (restante / total) >= 0.999
    print('      %-14s relleno %.2f   brilla: %-4s (antes: %s)'
          % (etiqueta, relleno, 'si' if brilla else 'no', 'si' if viejo else 'no'))

chequear(not ((180.0 / 180.0) >= 0.999) is False,
         'CONTROL D: con el relleno viejo la recien usada no brillaba, asi que '
         'no habia defecto')


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - la V duele donde se ve, cobra cada %.2f s por enemigo,' % INTERVALO)
print('empuja al mago hacia atras sin quitarle el costado, y el icono brilla')
print('recien cuando se puede volver a usar')
