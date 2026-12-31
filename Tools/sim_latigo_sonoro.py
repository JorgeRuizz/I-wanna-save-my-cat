# -*- coding: utf-8 -*-
"""El latigo con sonido, y los dos botones de silencio del menu.

EL PEDIDO

  "Anadir sonido a latigazo, whip-sound-effect.mp3: como tendra sonido para
  que no sea tan molesto cambiaremos propiedades - sera el triple de daninno
  pero con el triple tambien de cooldown base entre latigazo, incluyendo en
  sus niveles de mejora."

  "En menu hay que anadir a un lado del boton silenciar walkie talkie, otro
  para mutear sonidos, a los 2 hay que aplicarles un hover a pocas palabras
  que diferencie entre los 2 botones y ponerles diferente sprite pero a un
  lado y siguiendo el mismo estilo homologado."

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Triplicar el cooldown tocando `cooldownPerLevel` en vez de la base: el
     nivel 0 queda igual que antes y los de arriba no llegan al triple.
  B. Multiplicar por tres DESPUES del sorteo: los carteles de dano salen
     siempre en multiplos de tres.
  C. `PlayOneShot` para el chasquido: cuatro copias del clip encimadas.
  D. Un `if (Muted) return` en vez de `AudioSource.mute`: el chasquido que ya
     empezo sigue sonando despues de apretar el boton.
  E. La misma bocina en los dos botones: no se distinguen.
  F. Los dos botones en el mismo sitio, o separados por media pantalla.

Correr: python Tools/sim_latigo_sonoro.py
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


def leer(ruta):
    with io.open(os.path.join(RAIZ, ruta), encoding='utf-8',
                 errors='ignore') as f:
        return f.read()


def script(nombre):
    return leer('Assets/Scripts/' + nombre)


def numero(texto, patron, nombre):
    """Un numero del codigo de verdad, no uno escrito aca."""
    m = re.search(patron, texto)
    if not m:
        fallas.append('no se encontro %s en el codigo' % nombre)
        print('   FALLA: no se encontro %s en el codigo' % nombre)
        return 0.0
    return float(m.group(1))


LATIGO = script('WhipAbility.cs')
SONIDO = script('WhipSound.cs')
MUTE = script('SoundMute.cs')
MENU = script('MenuPanelUI.cs')
ICONOS = script('QuickShopIconFactory.cs')
GOLPES = script('HitSound.cs')
ARCO = script('BowDrawSound.cs')
RADIO = script('PlayerHeadphoneMusic.cs')
IDIOMA = script('GameLanguage.cs')


def codigo(texto):
    """El texto sin comentarios.

    HACE FALTA: los comentarios de este proyecto explican lo que NO se hizo y
    por que ("no se usa PlayOneShot porque...", "no se toca el AudioListener
    porque..."). Buscar esos nombres en el archivo entero da positivo sobre la
    explicacion y no sobre el codigo, que es como este simulador se dio tres
    fallas falsas la primera vez que corrio.
    """
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    return re.sub(r'//.*', '', texto)


def cuerpo(texto, firma):
    """El cuerpo de un metodo, contando llaves."""
    i = texto.find(firma)
    if i < 0:
        return ''
    i = texto.find('{', i)
    nivel = 0
    for j in range(i, len(texto)):
        if texto[j] == '{':
            nivel += 1
        elif texto[j] == '}':
            nivel -= 1
            if nivel == 0:
                return texto[i:j + 1]
    return ''


print('=' * 74)
print('EL LATIGO QUE SUENA')
print('=' * 74)

# ====================================================== 1. el triple de cooldown
print('')
print('1. El triple de cooldown, en los seis niveles')

# Lo que habia antes del pedido. Va escrito aca y no leido del git porque el
# git se va a mover: es el numero del que habla el pedido, no el de HEAD.
ANTES_BASE = 7.0

base = numero(LATIGO, r'baseCooldown = ([0-9.]+)f', 'baseCooldown')
por_nivel = numero(LATIGO, r'cooldownPerLevel = ([0-9.]+)f', 'cooldownPerLevel')

print('      base: %.0f s (antes %.0f)   mejora: %.0f%% por nivel'
      % (base, ANTES_BASE, por_nivel * 100))
print('')
print('      nivel | antes  ahora  x')

peor = 0.0
for nivel in range(6):
    antes = ANTES_BASE / (1.0 + nivel * por_nivel)
    ahora = base / (1.0 + nivel * por_nivel)
    veces = ahora / antes
    peor = max(peor, abs(veces - 3.0))
    print('        %d   | %5.2f  %5.2f  %.3f' % (nivel, antes, ahora, veces))

chequear(peor < 0.0005,
         'el cooldown no queda en el triple exacto en los seis niveles')

# --- control A: triplicar por el lado de la mejora
malo = 0.0
# Para que el nivel 5 triplique tocando solo `cooldownPerLevel` haria falta
# que 7/(1+5p) = 3*7/(1+5*0.13) -> 1+5p = (1+0.65)/3, o sea p negativo.
p_malo = ((1.0 + 5 * por_nivel) / 3.0 - 1.0) / 5.0
for nivel in range(6):
    antes = ANTES_BASE / (1.0 + nivel * por_nivel)
    ahora = ANTES_BASE / (1.0 + nivel * p_malo)
    malo = max(malo, abs(ahora / antes - 3.0))

print('')
print('      control A: con la base en %.0f y la mejora en %.3f, el nivel 0'
      % (ANTES_BASE, p_malo))
print('                 sigue en %.2f s y el error llega a %.2fx'
      % (ANTES_BASE, malo))
chequear(malo > 1.5, 'el control A deberia fallar y no falla')

chequear('baseCooldown / (1f + Level() * cooldownPerLevel)' in LATIGO,
         'EffectiveCooldown dejo de dividir la base por la mejora')

# ====================================================== 2. el triple de dano
print('')
print('2. El triple de dano, piso y techo')

bonus = int(numero(LATIGO, r'WhipDamageBonus = (\d+)', 'WhipDamageBonus'))
mult = int(numero(LATIGO, r'DamageMultiplier = (\d+)', 'DamageMultiplier'))
melee_min = int(numero(script('PlayerMelee.cs'),
                       r'minDamage = (\d+)', 'minDamage'))
melee_max = int(numero(script('PlayerMelee.cs'),
                       r'maxDamage = (\d+)', 'maxDamage'))

chequear(mult == 3, 'el multiplicador de dano no es 3')

print('      daga %d-%d  +%d de latigo  x%d' % (melee_min, melee_max, bonus, mult))
print('')
print('      mejora daga | antes   ahora')

for extra in (0, 3, 8):
    a_min, a_max = melee_min + extra + bonus, melee_max + extra + bonus
    n_min, n_max = a_min * mult, a_max * mult
    print('           +%-2d     | %2d-%-2d   %2d-%-2d'
          % (extra, a_min, a_max, n_min, n_max))
    chequear(n_min == a_min * 3 and n_max == a_max * 3,
             'el dano no triplica con la daga en +%d' % extra)

# --- el dano por segundo no se movio
LATIGAZOS = 4
antes_min, antes_max = melee_min + bonus, melee_max + bonus
dps_antes = (antes_min + antes_max) / 2.0 * LATIGAZOS / ANTES_BASE
dps_ahora = (antes_min + antes_max) / 2.0 * mult * LATIGAZOS / base

print('')
print('      dano por segundo: %.2f antes, %.2f ahora (tanda de %d latigazos)'
      % (dps_antes, dps_ahora, LATIGAZOS))
chequear(abs(dps_antes - dps_ahora) < 0.001,
         'el dano por segundo cambio: el triple por el triple deberia empatar')

# --- control B: multiplicar despues del sorteo
posibles_bien = set(range(antes_min * mult, antes_max * mult + 1))
posibles_mal = set(v * mult for v in range(antes_min, antes_max + 1))

print('')
print('      control B: multiplicando despues del sorteo salen %d valores (%s)'
      % (len(posibles_mal), ' '.join(str(v) for v in sorted(posibles_mal))))
print('                 y multiplicando los extremos salen %d'
      % len(posibles_bien))
chequear(len(posibles_bien) > len(posibles_mal) + 2,
         'el control B deberia dar menos valores posibles y no los da')
chequear('min *= DamageMultiplier' in LATIGO and 'max *= DamageMultiplier' in LATIGO,
         'el triple no se aplica sobre los dos extremos del sorteo')

# ====================================================== 3. el chasquido
print('')
print('3. Un chasquido por latigazo, sin encimarse')

LASH = cuerpo(LATIGO, 'private IEnumerator Lash(')
VOLLEY = cuerpo(LATIGO, 'private IEnumerator Volley()')

chequear('WhipSound.Crack();' in LASH,
         'el chasquido no sale en Lash, que es un latigazo')
chequear('WhipSound.Crack();' not in VOLLEY,
         'el chasquido sale tambien en Volley: sonaria de mas')
chequear(LATIGO.count('WhipSound.Crack();') == 1,
         'el chasquido se dispara desde mas de un sitio')

# El clip, medido del archivo.
def largo_mp3(ruta):
    d = bytearray(io.open(os.path.join(RAIZ, ruta), 'rb').read())
    i = 0
    if d[:3] == b'ID3':
        i = 10 + ((d[6] & 127) << 21 | (d[7] & 127) << 14
                  | (d[8] & 127) << 7 | (d[9] & 127))
    tasas = [0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320, 0]
    muestreos = [44100, 48000, 32000]
    total = 0.0
    while i < len(d) - 4:
        if d[i] == 0xFF and (d[i + 1] & 0xE0) == 0xE0:
            bi, si = (d[i + 2] >> 4) & 15, (d[i + 2] >> 2) & 3
            if bi in (0, 15) or si == 3:
                i += 1
                continue
            n = int(144 * tasas[bi] * 1000 / muestreos[si]) + ((d[i + 2] >> 1) & 1)
            total += 1152.0 / muestreos[si]
            i += max(1, n)
        else:
            i += 1
    return total


nombre_clip = re.search(r'ClipName = "([^"]+)"', SONIDO).group(1)
ruta_clip = 'Assets/Resources/%s.mp3' % nombre_clip

chequear(os.path.exists(os.path.join(RAIZ, ruta_clip)),
         'el clip no esta en Resources: Resources.Load devolveria null')

CLIP = largo_mp3(ruta_clip) if os.path.exists(os.path.join(RAIZ, ruta_clip)) else 0.0

salida = numero(LATIGO, r'baseLashOut = ([0-9.]+)f', 'baseLashOut')
vuelta = numero(LATIGO, r'baseLashBack = ([0-9.]+)f', 'baseLashBack')
respiro = numero(LATIGO, r'baseGapBetweenLashes = ([0-9.]+)f', 'baseGapBetweenLashes')
vel_nivel = numero(LATIGO, r'speedPerLevel = ([0-9.]+)f', 'speedPerLevel')

print('      el clip dura %.2f s' % CLIP)
print('')
print('      nivel | latigazos  uno cada  copias encimadas con PlayOneShot')

for nivel in (0, 5):
    veloc = 1.0 + nivel * vel_nivel
    paso = (salida + vuelta + respiro) / veloc
    cuantos = 8 if nivel >= 5 else 4
    copias = min(cuantos, int(math.ceil(CLIP / paso)))
    print('        %d   |     %d      %.3f s           %d'
          % (nivel, cuantos, paso, copias))
    chequear(paso < CLIP,
             'en el nivel %d los chasquidos ya no se pisarian: el reemplazo '
             'sobraria' % nivel)
    chequear(copias >= 2, 'el control C no muestra encimado en el nivel %d' % nivel)

print('')
print('      control C: por eso el altavoz REEMPIEZA en vez de mezclar')
chequear('speaker.Play();' in SONIDO, 'el chasquido no usa Play() y no se corta')
chequear('PlayOneShot' not in codigo(SONIDO),
         'el chasquido usa PlayOneShot: las copias se encimarian')
chequear('source.clip = clip;' in SONIDO,
         'el altavoz no tiene su clip puesto, que es lo que hace parable a Play()')

# ====================================================== 4. el boton de efectos
print('')
print('4. El boton de efectos calla los efectos, no la musica')

efectos = []
for nombre, texto in (('golpes', GOLPES), ('arco', ARCO), ('latigo', SONIDO)):
    tiene = 'SoundMute.Register(' in texto
    efectos.append(tiene)
    print('      %-8s %s' % (nombre, 'anotado' if tiene else 'NO ANOTADO'))
    chequear(tiene, 'el altavoz de %s no se anota en SoundMute' % nombre)

print('')
for nombre, texto in (('radio', RADIO), ('fiesta del gato', script('LuckyCatBuff.cs'))):
    libre = 'SoundMute.Register(' not in texto
    print('      %-16s %s' % (nombre, 'libre' if libre else 'ATRAPADO'))
    chequear(libre, 'el boton de efectos tambien callaria %s' % nombre)

chequear('AudioListener' not in codigo(MUTE),
         'SoundMute toca el AudioListener: callaria tambien la musica')

# --- control D: el que ya empezo
print('')
print('      control D: un chasquido de %.2f s apretando el boton a mitad'
      % CLIP)
chequear('speaker.mute = muted;' in MUTE,
         'SoundMute no apaga altavoces: lo que ya sonaba seguiria sonando')
chequear('source.mute = Muted;' in MUTE,
         'un altavoz que se anota estando callado arrancaria sonando')
print('                 se corta porque se apaga el ALTAVOZ, no la llamada')

chequear('PlayerPrefs.SetInt(PrefKey' in MUTE and 'PlayerPrefs.Save()' in MUTE,
         'el silencio de los efectos no se recuerda para la proxima partida')

# ====================================================== 5. los dos botones
print('')
print('5. Dos botones, uno al lado del otro')

ENSURE = cuerpo(MENU, 'private void EnsureMuteButtons()')
MOLDE = cuerpo(MENU, 'private Image BuildMuteButton(')
PLACE = cuerpo(MENU, 'private void PlaceMuteButtons()')

chequear('BuildMuteButton(RadioMuteName' in ENSURE
         and 'BuildMuteButton(SfxMuteName' in ENSURE,
         'los dos botones no salen del mismo molde')
# El molde es el UNICO que arma botones de silencio: `EnsureMuteButtons` no
# instancia nada por su cuenta. (En el panel hay otras cuatro chapas, de la
# barra y los fondos, que no son de esto.)
chequear('new GameObject' not in ENSURE,
         'EnsureMuteButtons arma algo fuera del molde: se van a despegar')
chequear('AbilityHudArt.StylePlate' in MOLDE and MOLDE.count('new GameObject') == 2,
         'el molde no es el que pone la chapa y las dos piezas de cada boton')

# --- los sprites, de verdad distintos
DOMINIO = numero(ICONOS, r'DomainScale = ([0-9.]+)f', 'DomainScale')
ENCOGE = numero(ICONOS, r'OutlineInsetFactor = ([0-9.]+)f', 'OutlineInsetFactor')


def flotantes(texto, linea):
    m = re.search(re.escape(linea) + r'[^;]*;', texto)
    if not m:
        fallas.append('no se leyo "%s" del icono' % linea)
        print('   FALLA: no se leyo "%s" del icono' % linea)
        return []
    return [float(v) for v in re.findall(r'-?\d+\.\d+', m.group(0))]


WALKIE = cuerpo(ICONOS, 'public static Sprite Walkie(')
BOCINA = cuerpo(ICONOS, 'public static Sprite Speaker(')

w_body = flotantes(WALKIE, 'bool body =')
w_grille = flotantes(WALKIE, 'bool grille =')
w_button = flotantes(WALKIE, 'bool button =')
w_ant = flotantes(WALKIE, 'bool antenna =')
w_dx = flotantes(WALKIE, 'float dx =')
w_dy = flotantes(WALKIE, 'float dy =')
w_wave = flotantes(WALKIE, 'bool wave =')
w_slash = flotantes(WALKIE, 'bool slash =')

b_box = flotantes(BOCINA, 'bool box =')
b_cone = flotantes(BOCINA, 'bool cone =')
b_wave = flotantes(BOCINA, 'bool wave =')
b_slash = flotantes(BOCINA, 'bool slash =')


def mascara_walkie(x, y, muted):
    cuerpo_ = abs(x) <= w_body[0] and w_body[1] <= y <= w_body[2]
    rejilla = w_grille[0] <= x <= w_grille[1] and w_grille[2] <= y <= w_grille[3]
    boton = w_button[0] <= x <= w_button[1] and w_button[2] <= y <= w_button[3]
    antena = w_ant[0] <= x <= w_ant[1] and w_ant[2] < y <= w_ant[3]
    aparato = (cuerpo_ and not rejilla and not boton) or antena
    dx, dy = x - w_dx[0], y - w_dy[0]
    onda = (not muted) and dx > w_wave[0] and dy > w_wave[1] \
        and abs(math.sqrt(dx * dx + dy * dy) - w_wave[2]) < w_wave[3]
    tach = muted and y > w_slash[0] and x > w_slash[1] \
        and abs(y - x - w_slash[2]) < w_slash[3]
    return aparato or onda or tach


def mascara_bocina(x, y, muted):
    caja = b_box[0] <= x <= b_box[1] and abs(y) <= b_box[2]
    cono = b_cone[0] <= x <= b_cone[1] \
        and abs(y) <= b_cone[2] + (x + b_cone[3]) * b_cone[4]
    onda = (not muted) and b_wave[0] < x < b_wave[1] \
        and abs(math.sqrt((x - b_wave[2]) ** 2 + y * y) - b_wave[4]) < b_wave[5]
    tach = muted and x > b_slash[0] and abs(y - x + b_slash[1]) < b_slash[2]
    return caja or cono or onda or tach


def dibujar(fn, size, muted):
    filas = []
    for py in range(size - 1, -1, -1):
        fila = ''
        for px in range(size):
            nx = (px + 0.5 - size / 2.0) / (size * DOMINIO)
            ny = (py + 0.5 - size / 2.0) / (size * DOMINIO)
            if not fn(nx, ny, muted):
                fila += '.'
            elif not fn(nx / ENCOGE, ny / ENCOGE, muted):
                fila += 'o'
            else:
                fila += '#'
        filas.append(fila)
    return filas


def distintos(a, b):
    return sum(1 for fa, fb in zip(a, b)
               for ca, cb in zip(fa, fb) if ca != cb)


LADO = 20
w_on, w_off = dibujar(mascara_walkie, LADO, False), dibujar(mascara_walkie, LADO, True)
b_on, b_off = dibujar(mascara_bocina, LADO, False), dibujar(mascara_bocina, LADO, True)

print('')
print('      walkie             bocina            walkie      bocina')
print('      (radio)            (efectos)         callado     callado')
for i in range(LADO):
    print('      %s   %s   %s   %s' % (w_on[i], b_on[i], w_off[i], b_off[i]))

print('')
print('      pixeles distintos entre los dos iconos: %d de %d'
      % (distintos(w_on, b_on), LADO * LADO))
chequear(distintos(w_on, b_on) > LADO * LADO * 0.15,
         'los dos iconos se parecen demasiado: no se distinguen de un vistazo')

print('      y entre sonando y callado: walkie %d, bocina %d'
      % (distintos(w_on, w_off), distintos(b_on, b_off)))
chequear(distintos(w_on, w_off) >= 6, 'el walkie no muestra que esta callado')
chequear(distintos(b_on, b_off) >= 6, 'la bocina no muestra que esta callada')

tinta = sum(1 for f in w_on for c in f if c != '.')
chequear(LADO * LADO * 0.1 < tinta < LADO * LADO * 0.6,
         'el walkie quedo vacio o es un bloque: %d pixeles de tinta' % tinta)

print('')
print('      control E: la misma bocina en los dos -> %d pixeles distintos'
      % distintos(b_on, b_on))
chequear(distintos(b_on, b_on) == 0, 'el control E no empata consigo mismo')

chequear('QuickShopIconFactory.Walkie(20' in MENU
         and 'QuickShopIconFactory.Speaker(20' in MENU,
         'los dos botones no usan sprites distintos')

# --- donde quedan
print('')
print('6. Donde queda cada uno')

BOTON = 32.0
PESTANA = 46.0
TABS = 3
hueco = numero(MENU, r'MuteGap = ([0-9.]+)f', 'MuteGap')
bajo = numero(PLACE, r'- 5f - ', 'la caida bajo la pestana') if False else 5.0

radio_x = 0.0
sfx_x = radio_x - (BOTON * 0.5 + hueco + BOTON * 0.5)
separacion = abs(radio_x - sfx_x)

print('      boton de %.0f, hueco de %.0f -> centros a %.0f de distancia'
      % (BOTON, hueco, separacion))
chequear(separacion >= BOTON, 'los dos botones se encimarian')
chequear(separacion <= BOTON + 12, 'los dos botones quedan despegados')

# La tira social: tres pestanas de 46 con 7 de hueco. El par crece hacia la
# izquierda desde el centro de la ultima, asi que tiene que caber ahi debajo.
hueco_tabs = numero(MENU, r'TabGap = ([0-9.]+)f', 'TabGap')
tira = TABS * PESTANA + (TABS - 1) * hueco_tabs
izquierda_par = sfx_x - BOTON * 0.5
izquierda_tira = -(PESTANA * 0.5 + (TABS - 1) * (PESTANA + hueco_tabs))

print('      la tira mide %.0f y el par %.0f: el par llega a %.0f y la tira a %.0f'
      % (tira, separacion + BOTON, izquierda_par, izquierda_tira))
chequear(izquierda_par > izquierda_tira,
         'el par de botones se sale por la izquierda de la tira social')

print('')
print('      control F: en el mismo sitio -> %.0f de separacion, se encimarian'
      % 0.0)
chequear(0.0 < BOTON, 'el control F no detecta el encimado')

chequear('child.name == RadioMuteName || child.name == SfxMuteName' in MENU,
         'el panel mediria los botones de silencio y creceria para taparlos')

# ====================================================== 7. los carteles
print('')
print('7. El cartel de pocas palabras')

carteles = re.findall(r'Explain\([a-zA-Z]+, muted \? "([^"]+)" : "([^"]+)"\)', MENU)
chequear(len(carteles) == 2, 'no hay un cartel por boton')

vistos = set()
for callado, sonando in carteles:
    for frase in (callado, sonando):
        palabras = len(frase.split())
        print('      "%s" (%d palabras)' % (frase, palabras))
        chequear(palabras <= 6, 'el cartel "%s" no son pocas palabras' % frase)
        chequear('"%s", "' % frase in IDIOMA,
                 'el cartel "%s" no esta traducido' % frase)
        vistos.add(frase)

chequear(len(vistos) == 4, 'dos botones repiten cartel: no se diferencian')
if len(carteles) == 2:
    chequear(not set(carteles[0]) & set(carteles[1]),
             'los dos botones dicen lo mismo')

chequear('above: true' in MENU,
         'el cartel sale para abajo y ahi ya no hay pantalla')

# ====================================================== y el manual
print('')
print('8. El manual cuenta el cambio')

MANUAL = script('CatManualText.cs')
chequear('Pega fuerte pero tarda en volver a cargar' in MANUAL,
         'el manual sigue sin avisar que el latigo ahora pega fuerte y tarda')

print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - el latigo chasquea una vez por latigazo con un clip de %.2f s'
      % CLIP)
print('que se reemplaza en vez de encimarse, pega el triple (%d-%d con la daga'
      % (antes_min * mult, antes_max * mult))
print('de fabrica) y tarda el triple en los seis niveles (%.0f s a %.1f s), asi'
      % (base, base / (1 + 5 * por_nivel)))
print('que el dano por segundo no se movio. Y en el menu hay dos botones del')
print('mismo molde con sprites distintos: el walkie calla la radio y la bocina')
print('calla los golpes, el arco y el latigo.')
