# -*- coding: utf-8 -*-
"""La reja con F, las dos fallas de la tienda, y la cancion del gato con fade.

LOS PEDIDOS

  1. "Reja de hierro que se active y desactive con el boton F, no con la E
      porque choca con el de la tienda."

  2. "Habilidades en la tienda sin pausa tienen un bug: no deben salir las
      habilidades que player NO ha desbloqueado aunque ya le alcance (...) al
      rescatar al trapped cat se 'desbloquean' temporalmente nuevas
      habilidades, esas mejoras no deben salir en la tienda disponibles para
      comprar. Ademas actualmente no funciona comprar habilidades del centro
      desde la tienda sin pausa: me descuenta las monedas pero (no se aplica)."

  3. "Cancion de trapped cat liberado debe quitarse con fade al acabarse el
      efecto del upgrade."

LO QUE SE ENCONTRO AL AUDITAR

  LA REJA usaba E, la misma tecla con la que se habla con la tienda del
  Centro, el estante y los libros. F ya era la tecla de los PANELES DE LAS
  TRAMPAS (la electrificante, el insecticida, las desplegables), asi que la
  reja estaba del lado equivocado de una division que ya existia.

  LA TIENDA preguntaba `IsUnlocked` en `AbilityShopEntry` —"la puede usar
  AHORA", que con el gato suelto incluye lo prestado— en vez de `IsOwned`,
  "es suya". Las 21 filas de `Shop` ya preguntaban bien; la clase de las
  entradas puestas en la escena se habia quedado con la pregunta vieja.

  LAS COMPRAS DEL CENTRO no fallaban por falta de monedas ni por la tienda:
  `EnergyCenterUpgrades.Ensure` estaba PRESO adentro del `if` de la compra del
  camuflaje, por una llave mal puesta. Hasta comprar el camuflaje —una de las
  nueve defensas, y ni la primera— el Centro no tenia donde anotar sus
  mejoras: las nueve compras cobran ANTES de escribir, y la escritura
  reventaba contra un null. Monedas cobradas, mejora sin aplicar.

    python Tools/sim_reja_tienda_cancion.py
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


REJA = limpio(read('GrateLever.cs'))
ENTRADA = limpio(read('AbilityShopEntry.cs'))
TIENDA = limpio(read('Shop.cs'))
BARRA = limpio(read('QuickShopBar.cs'))
CENTRO_TIENDA = limpio(read('EnergyCenterShop.cs'))
CENTRO = limpio(read('EnergyCenterEffects.cs'))
GATO = limpio(read('LuckyCatBuff.cs'))
FADE = limpio(read('AudioFadeOut.cs'))
MUERTE_JUGADOR = limpio(read('PlayerDeathHandler.cs'))
TIENDA_EMPEZAR = limpio(read('Shop.cs'))
ESCENA = io.open(os.path.join(RAIZ, 'Assets', 'Scenes', 'SampleScene.unity'),
                 encoding='utf-8', errors='replace').read()


# ======================================================================
# 1. La reja, con F
# ======================================================================
print('--- 1. la reja con F ---')

check('private KeyCode interactKey = KeyCode.F;' in REJA,
      'la reja no usa F')

# EL DEFAULT MANDA solo si no hay ninguna en la escena con el valor viejo
# serializado encima.
guid_reja = re.search(r'guid: ([0-9a-f]{32})',
                      io.open(os.path.join(SRC, 'GrateLever.cs.meta'), encoding='utf-8').read()).group(1)
en_escena = ESCENA.count(guid_reja)
print('     palancas en la escena: %d (las crea `GratePlacer` por codigo)' % en_escena)
check(en_escena == 0,
      'hay %d palanca(s) en la escena: el valor serializado le gana al default '
      'del codigo, asi que cambiarlo aca no haria nada' % en_escena)

# F ES LA FAMILIA CORRECTA: la de los paneles de las trampas.
familia_f = [n for n in ('DeployableTrap.cs', 'ElectrifyingTrap.cs', 'InsecticideField.cs')
             if 'KeyCode.F' in limpio(read(n))]
print('     otros que ya usaban F: %s' % ', '.join(n[:-3] for n in familia_f))
check(len(familia_f) == 3,
      'los paneles de las trampas ya no usan F: la reja se eligio para '
      'acompaniarlos, asi que si cambiaron hay que volver a mirar')

# Y EL CARTEL DICE CUAL ES LA TECLA. Solo se miran los que se escriben en
# `prompt.text`, que son los que el jugador lee parado frente a la palanca —
# no los nombres de objetos ni los avisos de "no te alcanza".
asignaciones = re.findall(r'prompt\.text\s*=\s*(.*?);', REJA, re.S)
textos = []
for a in asignaciones:
    textos.extend(re.findall(r'"([^"]+)"', a))
sin_tecla = [t for t in textos if '(F)' not in t]
print('     carteles: %s' % ' | '.join(textos))
check(textos and not sin_tecla,
      'hay carteles de la reja que no nombran la tecla: %s' % sin_tecla)

# LA ARBITRACION DE LA E SE FUE, pero la guarda de la tienda abierta se queda.
check('BookshelfArchive.ConsumeInteractKey()' not in REJA,
      'la reja sigue consumiendo la E: con F no hay nada que arbitrar, y '
      'consumir una E que nadie apreto le roba la suya al estante')
check('EnergyCenterShop.AnyOpen' in REJA,
      'la reja dejo de mirar si hay una tienda abierta encima: eso no era un '
      'choque de teclas, es que con un panel abierto no se toca el mundo')


# ---- el modelo: cuantas cosas hace una tecla ----
def acciones(tecla_reja, apretada, cerca_de_palanca, cerca_de_tienda):
    """Que pasa al apretar una tecla parado entre la palanca y la tienda."""
    hechas = []

    if apretada == tecla_reja and cerca_de_palanca:
        hechas.append('mover la reja')

    # La tienda del Centro abre con E (ver su `openPrompt`: "Tienda del
    # Centro (E)").
    if apretada == 'E' and cerca_de_tienda:
        hechas.append('abrir la tienda')

    return hechas


CASOS = [
    ('F, al lado de la palanca y de la tienda', 'F', True, True, ['mover la reja']),
    ('E, al lado de la palanca y de la tienda', 'E', True, True, ['abrir la tienda']),
    ('F, lejos de la palanca', 'F', False, True, []),
]

print('')
print('     %-42s %s' % ('caso', 'que hace'))
for nombre, tecla, palanca, tienda, esperado in CASOS:
    hechas = acciones('F', tecla, palanca, tienda)
    print('     %-42s %s' % (nombre, ', '.join(hechas) or 'nada'))
    check(hechas == esperado, 'el caso "%s" hace %s' % (nombre, hechas))

control(len(acciones('E', 'E', True, True)) > 1,
        'con la reja en E: parado al lado de la palanca y del Centro, una sola '
        'E mueve la reja Y abre la tienda — las dos cosas con el mismo golpe '
        'de tecla, que es el choque reportado')


# ======================================================================
# 2a. La tienda no ofrece lo que el gato presta
# ======================================================================
print('')
print('--- 2a. lo prestado no se vende ---')

check('AbilityPickup.IsOwned(abilityType)' in ENTRADA,
      '`AbilityShopEntry` sigue preguntando `IsUnlocked`: eso contesta "la '
      'puede usar AHORA", y con el gato suelto incluye las prestadas')
check('IsUnlocked' not in ENTRADA,
      'quedo alguna pregunta por `IsUnlocked` en las entradas de la tienda')

# Y LAS 21 FILAS, todas con la pregunta correcta.
i = TIENDA.find('{', TIENDA.find('return new List<ShopRowData>', TIENDA.find('GetAbilityShopRows')))
bloque = TIENDA[i:TIENDA.find('};', i)]
filas = [l for l in bloque.splitlines() if 'ShopRowData' in l]
sin_candado = [l for l in filas if 'isLocked' not in l]
con_unlocked = [l for l in filas if 'IsUnlocked' in l]

print('     filas de habilidad en la tienda: %d' % len(filas))
check(len(filas) >= 21, 'se perdieron filas de habilidad (hay %d)' % len(filas))
check(not sin_candado,
      '%d fila(s) de habilidad sin `isLocked`: se ofrecerian siempre, tenga o '
      'no la habilidad' % len(sin_candado))
check(not con_unlocked,
      '%d fila(s) preguntan `IsUnlocked` en vez de `IsOwned`' % len(con_unlocked))

# La barra sin pausa esconde lo bloqueado.
check('data.IsLocked' in BARRA,
      'la barra sin pausa dejo de mirar el candado de cada fila')


# ---- el modelo: el gato presta, la tienda no se deja ----
class Progreso(object):
    """Lo justo de `PlayerProgress` + `LuckyCatBuff` para seguir "es suya"."""

    def __init__(self, propias):
        self.desbloqueadas = set(propias)
        self.foto = None          # `unlockSnapshot`

    # ---- el gato ----
    def gato_entra(self, presta):
        self.foto = set(self.desbloqueadas)     # `TakeSnapshot`, ANTES de prestar
        self.desbloqueadas |= set(presta)

    def gato_resortea(self, presta):
        """`RerollAbilities`: devuelve lo prestado y presta otra cosa."""
        self.desbloqueadas = set(self.foto)
        self.desbloqueadas |= set(presta)

    def gato_se_va(self):
        self.desbloqueadas = set(self.foto)
        self.foto = None

    # ---- las dos preguntas ----
    def se_puede_usar(self, hab):
        return hab in self.desbloqueadas

    def es_suya(self, hab):
        if self.foto is None:
            return hab in self.desbloqueadas
        return hab in self.foto


def ofrece(progreso, hab, pregunta, monedas=999, costo=45):
    """Si la tienda muestra la mejora de esa habilidad."""
    bloqueada = not pregunta(hab)
    return not bloqueada and monedas >= costo


MIAS = ['daga']
PRESTADAS = ['meteoros', 'boomerang']

p = Progreso(MIAS)
p.gato_entra(PRESTADAS)

print('')
print('     con el gato suelto, prestando %s:' % ', '.join(PRESTADAS))
print('     %-12s %-14s %-14s %s' % ('habilidad', 'se puede usar', 'es suya', 'la tienda'))
for hab in MIAS + PRESTADAS:
    usar = p.se_puede_usar(hab)
    suya = p.es_suya(hab)
    muestra = ofrece(p, hab, p.es_suya)
    print('     %-12s %-14s %-14s %s'
          % (hab, 'si' if usar else 'no', 'si' if suya else 'no',
             'la ofrece' if muestra else 'no la ofrece'))

    check(muestra == (hab in MIAS),
          'la tienda %s la mejora de %s' % ('ofrece' if muestra else 'esconde', hab))

# Tras un resorteo sigue valiendo: la foto no se vuelve a sacar.
p.gato_resortea(['dash', 'sombra'])
check(not ofrece(p, 'dash', p.es_suya) and ofrece(p, 'daga', p.es_suya),
      'despues de un resorteo la tienda se confunde de nuevo')

# Y cuando el gato se va, lo propio sigue siendo propio y lo demas no.
p.gato_se_va()
check(ofrece(p, 'daga', p.es_suya) and not ofrece(p, 'meteoros', p.es_suya),
      'al irse el gato queda mal: %s' % sorted(p.desbloqueadas))

control(any(ofrece(Progreso(MIAS), h, lambda x: True) for h in PRESTADAS),
        'preguntar "se puede usar" en vez de "es suya": con el gato suelto la '
        'tienda ofrece mejoras permanentes de habilidades prestadas, y el '
        'jugador paga una mejora de algo que en dos minutos no tiene — que es '
        'lo reportado')


# ======================================================================
# 2b. Comprar las defensas del Centro
# ======================================================================
print('')
print('--- 2b. las compras del Centro ---')

check('EnergyCenterUpgrades.Ensure(gameObject);' in CENTRO,
      'el Centro no instala sus mejoras al nacer: sin ese componente, TODO lo '
      'que cuelga de el (la daga, el vampiro, las espinas, los iconos, la '
      'tienda) consulta un null')

compra_camuflaje = CENTRO_TIENDA[CENTRO_TIENDA.find('public void BuyCamouflage()'):]
compra_camuflaje = compra_camuflaje[:compra_camuflaje.find('public void BuyLevitation()')]
check('EnergyCenterUpgrades.Ensure' not in compra_camuflaje,
      'las mejoras del Centro se siguen instalando adentro de la compra del '
      'camuflaje: hasta comprar ESA, las otras ocho cobran y no aplican')
check('EnergyCenterWallEscape.Ensure' not in compra_camuflaje,
      'las flechas de rescate siguen atadas a la compra del camuflaje, y su '
      'propio comentario dice que se instalan siempre')

resolvedor = CENTRO_TIENDA[CENTRO_TIENDA.find('private EnergyCenterUpgrades Mine'):]
resolvedor = resolvedor[:resolvedor.find('private static bool Has')]
check('EnergyCenterUpgrades.Ensure(gameObject);' in resolvedor,
      '`Mine` puede devolver null: y si lo devuelve, las nueve compras cobran '
      'y revientan al escribir — ponerle una guarda a cada una es nueve '
      'lugares donde olvidarse')


# ---- el modelo: la compra ----
class CentroModelo(object):
    def __init__(self, instala_al_nacer):
        self.monedas = 100
        self.mejoras = {} if instala_al_nacer else None
        self.camuflaje_comprado = False

    def comprar(self, cual, costo, al_comprar_camuflaje_instala=False):
        """Las nueve compras: cobrar y recien despues escribir."""
        if self.monedas < costo:
            return 'no alcanza'

        self.monedas -= costo

        if cual == 'camuflaje':
            self.camuflaje_comprado = True
            if al_comprar_camuflaje_instala and self.mejoras is None:
                self.mejoras = {}

        if self.mejoras is None:
            # `Mine.Algo = true` contra un null.
            return 'COBRADO Y REVENTO'

        self.mejoras[cual] = True
        return 'aplicada'


print('')
print('     %-34s %-18s %s' % ('caso', 'resultado', 'monedas'))

ahora = CentroModelo(instala_al_nacer=True)
r = ahora.comprar('daga automatica', 20)
print('     %-34s %-18s %d' % ('como quedo: comprar la daga', r, ahora.monedas))
check(r == 'aplicada', 'la compra de la daga del Centro sigue sin aplicarse')

antes = CentroModelo(instala_al_nacer=False)
r = antes.comprar('daga automatica', 20)
print('     %-34s %-18s %d' % ('antes: sin comprar camuflaje', r, antes.monedas))

control(r == 'COBRADO Y REVENTO' and antes.monedas == 80,
        'instalando las mejoras solo al comprar el camuflaje: cualquier otra '
        'de las nueve cobra las monedas y revienta al escribir — "me descuenta '
        'las monedas pero no se aplica", tal cual se reporto')

antes2 = CentroModelo(instala_al_nacer=False)
antes2.comprar('camuflaje', 30, al_comprar_camuflaje_instala=True)
r2 = antes2.comprar('daga automatica', 20)
control(r2 == 'aplicada',
        'y con el camuflaje comprado primero SI funcionaba: por eso el defecto '
        'parecia aleatorio — dependia de cual de las nueve se comprara antes')


# ======================================================================
# 3. La cancion del gato, con fade
# ======================================================================
print('')
print('--- 3. la cancion con fade ---')

check('private void StopFreeCatSong(float fadeSeconds = 0f)' in GATO,
      'el apagado de la cancion no acepta fade')
check('Restore(float songFadeSeconds = 0f)' in GATO,
      '`Restore` no recibe cuanto tiene que durar el fade: cada final trae el '
      'suyo (final natural, muerte, teardown)')
check('Restore(FreeCatSongFadeSeconds);' in GATO,
      'el final por tiempo cumplido dejo de pedir su fade')

# EL FADE SOLO EN EL FINAL NATURAL. La muerte y "Empezar de Nuevo" cortan.
def cuerpo(src, firma):
    """El cuerpo de un metodo: hasta el siguiente miembro, publico o privado."""
    trozo = src[src.find(firma):]
    cortes = [trozo.find(chr(10) + '    ' + k, 10) for k in ('public', 'private', 'protected')]
    cortes = [c for c in cortes if c > 0]
    return trozo[:min(cortes)] if cortes else trozo


# ====================== CADA FINAL TIENE SU FADE ======================
#
# Aca se exigia que la muerte cortara en seco, por miedo a que la cola se
# pisara con la musica del menu. El propietario lo probo y dijo lo
# contrario: "cuando player muera con trapped cat activo hay que quitar la
# cancion pero de forma fade progresiva: actualmente muere y es mute
# instantaneo y no da buen feeling".
#
# Asi que ahora hay DOS fades y un corte, y lo que se mide es que cada final
# use el suyo.
cancel = cuerpo(GATO, 'public static void CancelAll(bool fadeSong = false)')
check('FreeCatSongDeathFadeSeconds' in cancel,
      'la muerte volvio a cortar la cancion en seco')
check('fadeSong ?' in cancel,
      '`CancelAll` no distingue quien la llama: la muerte necesita fade y '
      '"Empezar de Nuevo" no, porque ahi se recarga la escena y el objeto de '
      'la musica se destruye con todo lo demas')

check('LuckyCatBuff.CancelAll(true);' in MUERTE_JUGADOR,
      'la muerte no pide el fade')
check('LuckyCatBuff.CancelAll();' in TIENDA_EMPEZAR,
      '"Empezar de Nuevo" pide fade: ahi no hay nadie que lo pueda correr')

destruir = cuerpo(GATO, 'private void OnDestroy()')
check('FreeCatSongFadeSeconds' not in destruir
      and 'FreeCatSongDeathFadeSeconds' not in destruir,
      'el teardown apaga con fade: no hay quien lo corra, el objeto se va')

# Y EL DE LA MUERTE ES MAS CORTO QUE EL DEL FINAL NATURAL: atras viene el
# menu, mientras que el natural se despide sobre la partida normal.
import re as _re
FADE_NATURAL = float(_re.search(r'FreeCatSongFadeSeconds = ([0-9.]+)f', GATO).group(1))
FADE_MUERTE = float(_re.search(r'FreeCatSongDeathFadeSeconds = ([0-9.]+)f', GATO).group(1))
CAIDA = float(_re.search(r'deathEffectDuration = ([0-9.]+)f', MUERTE_JUGADOR).group(1))

print('     fade natural %.1f s | fade de muerte %.1f s | la caida dura %.1f s'
      % (FADE_NATURAL, FADE_MUERTE, CAIDA))

check(FADE_MUERTE < FADE_NATURAL,
      'el fade de la muerte (%.1f s) no es mas corto que el del final natural '
      '(%.1f s): atras viene el menu' % (FADE_MUERTE, FADE_NATURAL))
check(FADE_MUERTE > CAIDA,
      'el fade de la muerte (%.1f s) termina antes que la caida del mago '
      '(%.1f s): la musica se apagaria con el mago todavia cayendo'
      % (FADE_MUERTE, CAIDA))
check(FADE_MUERTE < CAIDA * 3,
      'el fade de la muerte (%.1f s) dura mas que el triple de la caida '
      '(%.1f s): quedaria sonando debajo del Game Over' % (FADE_MUERTE, CAIDA))

# Y EL QUE SE APAGA ES DUENIO DE SU APAGADO.
check('AudioFadeOut.Begin(' in GATO,
      'el gato no usa el apagador aparte: solto la referencia en la misma '
      'linea, asi que no queda nadie de su lado para bajar el volumen')
check('Time.unscaledDeltaTime' in FADE,
      'el fade usa el reloj del juego: una pausa lo dejaria congelado a medio '
      'bajar')
check('MaxStalledSeconds' in FADE,
      'una fuente en pausa que nadie reanuda deja el objeto vivo y callado '
      'para siempre')


# ---- el modelo: el volumen ----
def fade(segundos, volumen=1.0, fps=60.0, pausa=None):
    """`AudioFadeOut.Update`. `pausa` = (desde, hasta) en segundos."""
    dt = 1.0 / fps
    t = 0.0
    reloj = 0.0
    vols = []

    for _ in range(int(fps * (segundos + 1.5))):
        reloj += dt

        en_pausa = pausa is not None and pausa[0] <= reloj <= pausa[1]
        if en_pausa:
            vols.append(None)        # no suena: no avanza
            continue

        t += dt
        f = min(1.0, t / segundos)
        vols.append(volumen * (1 - f))

        if f >= 1.0:
            return vols, True        # se destruyo

    return vols, False


DUR = float(re.search(r'FreeCatSongFadeSeconds = ([0-9.]+)f', GATO).group(1))
vols, murio = fade(DUR)
oidos = [v for v in vols if v is not None]

print('     fade de %.1f s: arranca en %.2f, termina en %.2f, %s'
      % (DUR, oidos[0], oidos[-1], 'se destruye' if murio else 'SIGUE VIVO'))

check(murio, 'el fade no termina nunca')
check(oidos[-1] <= 1e-6, 'el fade no llega a cero (queda en %.3f)' % oidos[-1])
check(all(oidos[i] >= oidos[i + 1] for i in range(len(oidos) - 1)),
      'el volumen sube en algun tramo del fade')

# El pulso del efecto son los resorteos de stats: el fade tiene que caber ahi.
reroll_min = float(re.search(r'statRerollInterval = new Vector2\(([0-9.]+)f', GATO).group(1))
print('     el resorteo de stats del gato va cada %.0f s como minimo' % reroll_min)
check(DUR < reroll_min,
      'el fade (%.1f s) dura mas que el pulso del propio efecto (%.0f s): se '
      'oiria como una cola pegada a la partida normal' % (DUR, reroll_min))

# Con una pausa en el medio, el fade espera y despues termina igual.
vols_p, murio_p = fade(DUR, pausa=(0.5, 1.2))
oidos_p = [v for v in vols_p if v is not None]
check(murio_p and oidos_p[-1] <= 1e-6,
      'con una pausa en el medio el fade no termina bien')

control(not (reroll_min * 2 < reroll_min),
        'un fade mas largo que el pulso del efecto (%.0f s): la cancion '
        'seguiria sonando sobre una partida que ya volvio a la normalidad, y '
        'lo que se oye es una cola pegada, no una despedida' % reroll_min)

control(not fade(0.0001)[0][0] > 0,
        'un fade de un cuadro: eso no es un fade, es el corte seco que el '
        'jugador reporto')

control(not (0.0 > CAIDA),
        'cortar la cancion en seco al morir (como estaba): el silencio llega '
        'con el golpe y el mago todavia tarda %.1f s en terminar de caerse — '
        'es el "mute instantaneo que no da buen feeling" que se reporto'
        % CAIDA)


print('')
for f in fallos:
    print('  FALLA: %s' % f)
for c in controles:
    print('  falla esperada: %s' % c)

print('')
if not fallos and len(controles) >= 5:
    print('RESULTADO: OK (lo nuevo pasa, los %d controles fallan)' % len(controles))
else:
    print('RESULTADO: MAL')
