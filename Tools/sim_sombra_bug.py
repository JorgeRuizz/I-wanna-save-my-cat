# -*- coding: utf-8 -*-
"""
Verifica el bug simulado de la Sombra cerca de los libreros.

====================== QUE SE COMPRUEBA ======================

El pedido tiene seis partes y cada una es una prueba, mas dos trampas que
salieron al escribirlo (7 y 8):

  1. A 5 casillas la Sombra DEJA DE ATACAR y de copiar habilidades.
  2. La interferencia CRECE con la cercania (no es un interruptor).
  3. El librero y la Sombra emanan estatica BLANCA, distinta del resto.
  4. Las particulas de la Sombra son CUADRADAS.
  5. A 3 casillas la Sombra DESAPARECE y el icono del HUD se buguea.
  6. Al salir del radio TODO vuelve: ataca otra vez y el icono queda
     EXACTAMENTE en su posicion original.
  7. El borde del radio no parpadea cuadro a cuadro.
  8. Chispea el librero que estorba, no todos los del piso.

Cada bloque trae un CONTROL que tiene que fallar: una version con el error
que se estaba evitando. Si el control pasa, la prueba no estaba midiendo nada.
"""

import io
import os
import random
import re

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SCRIPTS = os.path.join(RAIZ, 'Assets', 'Scripts')

fallas = []


def leer(nombre):
    with io.open(os.path.join(SCRIPTS, nombre), encoding='utf-8') as f:
        return f.read()


def sin_comentarios(fuente):
    """Quita los comentarios antes de buscar codigo.

    Hace falta de verdad: este mismo archivo fallo dos veces por buscar
    `FindObjectsOfType` en un comentario que justamente EXPLICA por que no se
    usa. Una prueba que lee comentarios mide prosa, no comportamiento.
    """
    fuente = re.sub(r'/\*.*?\*/', '', fuente, flags=re.S)
    return re.sub(r'//.*', '', fuente)


def exigir(ok, mensaje):
    if not ok:
        fallas.append(mensaje)
    return ok


def control(ok, mensaje):
    """Al reves: el control TIENE que fallar."""
    if ok:
        fallas.append('CONTROL QUE NO FALLO: ' + mensaje)


# ============================================================
# El modelo: la misma curva que BookshelfJammer
# ============================================================

JAM_RADIO = 5.0
KILL_RADIO = 3.0


def interferencia(distancia):
    if distancia >= JAM_RADIO:
        return 0.0
    if distancia <= KILL_RADIO:
        return 1.0
    return (JAM_RADIO - distancia) / (JAM_RADIO - KILL_RADIO)


class Sombra(object):
    """La Sombra tal como la deja `ShadowCloneAbility`."""

    def __init__(self, distancia):
        self.jam = interferencia(distancia)

    @property
    def visible(self):
        # shouldShow = ... && jamAmount < 1f
        return self.jam < 1.0

    @property
    def ataca(self):
        # IsActive = ... && shadow.activeSelf && jamAmount <= 0f
        return self.visible and self.jam <= 0.0

    @property
    def icono_bugueado(self):
        # glitching = jam >= 1f
        return self.jam >= 1.0


# ============================================================
# 1. A 5 casillas deja de atacar
# ============================================================

print('--- 1. deja de atacar al entrar al radio ---')

exigir(Sombra(5.2).ataca, 'fuera del radio la Sombra tendria que atacar')
exigir(Sombra(6.0).ataca, 'bien lejos la Sombra tendria que atacar')

for d in (4.99, 4.5, 4.0, 3.5, 3.0, 1.0, 0.0):
    exigir(not Sombra(d).ataca,
           'a %.2f casillas la Sombra NO deberia atacar' % d)

print('   fuera: ataca | dentro de 5: no ataca')

# CONTROL: la version que solo apagaba la Sombra al desaparecer. Entre 5 y 3
# habria seguido pegando, que es justo lo que el pedido no quiere.
def ataca_mal(d):
    return interferencia(d) < 1.0


control(not ataca_mal(4.0),
        'con la regla vieja (solo apagar al desaparecer) a 4 casillas ataca')
print('   control ok: la regla vieja deja atacando a 4 casillas')


# ============================================================
# 2. La interferencia crece con la cercania
# ============================================================

print('--- 2. la intensidad crece al acercarse ---')

muestras = [(d, interferencia(d)) for d in
            (5.0, 4.75, 4.5, 4.25, 4.0, 3.75, 3.5, 3.25, 3.0)]

for (d_lejos, a_lejos), (d_cerca, a_cerca) in zip(muestras, muestras[1:]):
    exigir(a_cerca > a_lejos,
           'de %.2f a %.2f la interferencia tendria que subir (%.2f -> %.2f)'
           % (d_lejos, d_cerca, a_lejos, a_cerca))

exigir(abs(interferencia(5.0) - 0.0) < 1e-6, 'en el borde tendria que ser 0')
exigir(abs(interferencia(4.0) - 0.5) < 1e-6, 'a mitad de camino tendria que ser 0.5')
exigir(abs(interferencia(3.0) - 1.0) < 1e-6, 'en el radio muerto tendria que ser 1')
exigir(interferencia(0.5) == 1.0, 'pegado al mueble tendria que quedarse en 1')

print('   %s' % ' '.join('%.0f:%.2f' % m for m in muestras))

# CONTROL: un interruptor. Mismo "deja de atacar", pero sin el aviso que
# permite reaccionar: el jugador no puede ver que se esta acercando al limite.
def interruptor(d):
    return 1.0 if d < JAM_RADIO else 0.0


control(interruptor(4.5) > interruptor(4.75),
        'un interruptor no tendria gradacion entre 4.75 y 4.5')
print('   control ok: el interruptor no avisa, salta de 0 a 1')


# ============================================================
# 3 y 4. Blanca y cuadrada
# ============================================================

print('--- 3-4. estatica blanca y particulas cuadradas ---')

jammer = leer('BookshelfJammer.cs')

m = re.search(r'Static\s*=\s*new Color\(([^)]*)\)', jammer)
exigir(m is not None, 'BookshelfJammer tendria que definir el color Static')

if m:
    canales = [float(v.strip().rstrip('f')) for v in m.group(1).split(',')]
    r, g, b = canales[0], canales[1], canales[2]
    exigir(r == g == b, 'la estatica tiene que ser BLANCA (sin tinte): %s' % canales)
    exigir(r >= 0.95, 'la estatica tiene que ser blanca brillante, no gris')
    print('   color %s: blanco puro' % canales)

    # CONTROL: cualquiera de los colores que ya usa el juego para dania o
    # energia se confundiria con "me estan pegando".
    azul = (0.48, 0.88, 1.0)
    control(azul[0] == azul[1] == azul[2],
            'el azul de la Energia Estatica no es acromatico')
    print('   control ok: el azul de EnergiaEstatica no pasa la prueba de blanco')

# El cuadradito: pintado entero, sin redondear ni degradar.
m = re.search(r'GlitchPixel\(\)\s*\{(.*?)\n    \}', jammer, re.S)
exigir(m is not None, 'BookshelfJammer tendria que dibujar GlitchPixel')

if m:
    cuerpo = m.group(1)
    exigir('FilterMode.Point' in cuerpo,
           'el cuadradito tiene que ser Point: filtrado suave le redondea los bordes')
    exigir('SetPixel' in cuerpo and 'Color.white' in cuerpo,
           'el cuadradito tiene que pintarse entero de blanco')
    exigir('ApplyOutline' not in cuerpo and 'Circle' not in cuerpo,
           'el cuadradito no lleva contorno ni forma redonda')
    print('   sprite: 4x4 lleno, FilterMode.Point')

# Y que de verdad lo usen los dos lados, cuerpo y HUD.
efecto = leer('ShadowJamEffect.cs')
hud = leer('SwitchableAbilityButtons.cs')

exigir('BookshelfJammer.GlitchPixel()' in efecto,
       'el cuerpo de la Sombra tendria que soltar cuadraditos')
exigir('BookshelfJammer.GlitchPixel()' in hud,
       'el icono del HUD tendria que soltar cuadraditos')
exigir('BookshelfJammer.Static' in efecto and 'BookshelfJammer.Static' in hud,
       'cuerpo e icono tendrian que usar el MISMO blanco')
print('   cuerpo e icono comparten sprite y color')

# CONTROL: que el HUD se hubiera quedado con el azul de la Energia Estatica.
m = re.search(r'glitching \? (\w+(?:\.\w+)*) : (\w+)', hud)
exigir(m is not None, 'el HUD tendria que elegir color segun si esta bugueado')
if m:
    control(m.group(1) == m.group(2),
            'el HUD usa el mismo color bugueado y normal')
    print('   control ok: bugueado=%s normal=%s son distintos' % (m.group(1), m.group(2)))


# ============================================================
# 5. A 3 casillas desaparece y el icono se buguea
# ============================================================

print('--- 5. a 3 casillas desaparece y el icono se buguea ---')

for d in (3.0, 2.5, 1.0, 0.0):
    s = Sombra(d)
    exigir(not s.visible, 'a %.2f la Sombra tendria que desaparecer' % d)
    exigir(s.icono_bugueado, 'a %.2f el icono tendria que buguearse' % d)

for d in (3.01, 3.5, 4.0, 4.99):
    s = Sombra(d)
    exigir(s.visible,
           'a %.2f la Sombra tendria que seguir VIENDOSE (temblando, sin pegar)' % d)
    exigir(not s.icono_bugueado,
           'a %.2f el icono NO tendria que buguearse todavia' % d)

print('   <=3: invisible + icono roto | 3..5: visible, quieta, icono sano')

# CONTROL: bugear el icono en todo el radio. Mentiria: el icono roto a 4.5
# casillas diria "no tenes la habilidad" cuando la Sombra todavia se ve.
control(interferencia(4.5) > 0 and interferencia(4.5) >= 1.0,
        'a 4.5 casillas la interferencia no es total, el icono no debe romperse')
print('   control ok: romper el icono en todo el radio contaria otra cosa')


# ============================================================
# 6. Al salir, todo vuelve a su lugar EXACTO
# ============================================================

print('--- 6. al salir se desbuguea y el icono vuelve a su sitio ---')

random.seed(1234)

JITTER = 5.0


class IconoReal(object):
    """El icono tal como lo mueve `UpdateIconGlitch`: el desplazamiento se
    ESCRIBE sobre `iconHome`, nunca se suma al anterior."""

    def __init__(self):
        self.home = (0.0, 0.0)
        self.pos = (0.0, 0.0)

    def cuadro(self, glitching):
        if not glitching:
            self.pos = self.home
            return
        self.pos = (self.home[0] + random.uniform(-1, 1) * JITTER,
                    self.home[1] + random.uniform(-1, 1) * JITTER)


class IconoAcumulador(object):
    """El CONTROL: la version que suma el temblor a la posicion actual."""

    def __init__(self):
        self.home = (0.0, 0.0)
        self.pos = (0.0, 0.0)

    def cuadro(self, glitching):
        if not glitching:
            return
        self.pos = (self.pos[0] + random.uniform(-1, 1) * JITTER,
                    self.pos[1] + random.uniform(-1, 1) * JITTER)


def recorrido():
    """El jugador entra al radio, se queda un rato pegado al librero y se va."""
    pasos = []
    for _ in range(60):
        pasos.append(6.0)          # lejos
    for d in (4.5, 4.0, 3.5, 3.0, 2.0, 1.0):
        pasos.extend([d] * 40)     # acercandose y quedandose
    for d in (3.5, 4.5, 5.5, 7.0):
        pasos.extend([d] * 40)     # saliendo
    return pasos


pasos = recorrido()

bueno = IconoReal()
malo = IconoAcumulador()
desvio_max = 0.0

for d in pasos:
    g = Sombra(d).icono_bugueado
    bueno.cuadro(g)
    malo.cuadro(g)
    if g:
        desvio_max = max(desvio_max,
                         abs(bueno.pos[0]), abs(bueno.pos[1]))

exigir(bueno.pos == (0.0, 0.0),
       'al salir del radio el icono tendria que quedar EXACTO en su sitio, quedo en %s'
       % (bueno.pos,))
exigir(desvio_max <= JITTER + 1e-9,
       'el baile nunca deberia pasar de %.1f px, llego a %.2f' % (JITTER, desvio_max))
exigir(desvio_max > JITTER * 0.8,
       'el baile tendria que usar todo su rango, solo llego a %.2f' % desvio_max)

print('   baile maximo %.2f px, vuelve a %s' % (desvio_max, bueno.pos))

deriva = max(abs(malo.pos[0]), abs(malo.pos[1]))
control(deriva <= JITTER,
        'el acumulador deberia haberse ido lejos, se fue solo %.2f px' % deriva)
print('   control ok: acumulando, el icono termina a %.0f px (fuera de la tira)' % deriva)

# Y que la Sombra vuelva a atacar, no solo el icono.
exigir(Sombra(pasos[-1]).ataca, 'al salir del radio la Sombra tendria que atacar otra vez')
exigir(Sombra(pasos[-1]).visible, 'al salir del radio la Sombra tendria que volver a verse')
print('   la habilidad vuelve a funcionar sola, sin costo')

# El mismo cuidado en el cuerpo: `ShadowJamEffect` resta el salto antes de
# volver a aplicarlo, y lo quita si el cuerpo se apaga a mitad del temblor.
exigir('transform.position -= appliedJitter' in efecto,
       'ShadowJamEffect tendria que deshacer el salto antes de rehacerlo')
exigir(efecto.count('appliedJitter = Vector3.zero') >= 2,
       'ShadowJamEffect tendria que limpiar el salto tambien en OnDisable')
exigir('OnDisable' in efecto,
       'ShadowJamEffect tendria que limpiar el salto si el cuerpo se apaga')
print('   el cuerpo tampoco acumula el temblor')


# ============================================================
# 7. El borde no parpadea
# ============================================================

print('--- 7. el borde no oscila ---')

# La Sombra camina media casilla POR DELANTE del jugador, del lado del mueble.
OFFSET = 0.55


def recorrer(ancla_en_la_sombra):
    """Camina despacio cruzando el radio muerto y cuenta los cambios de
    visibilidad. Con el ancla en la Sombra hay realimentacion: su transform se
    congela al apagarse, asi que la medicion salta al jugador, la cuenta da
    "afuera" y vuelve a encenderse."""
    visible = True
    congelada = None
    cambios = 0

    # se acerca de 4.2 a 2.6 y vuelve, en pasos de 2 cm
    camino = ([4.2 - i * 0.02 for i in range(80)]
              + [2.6 + i * 0.02 for i in range(80)])

    for d_jugador in camino:
        if not ancla_en_la_sombra:
            d = d_jugador
        elif visible:
            d = d_jugador - OFFSET          # la Sombra, medio paso adentro
            congelada = d
        else:
            # apagada: su transform no se actualiza, asi que el codigo cae al
            # jugador como unico punto disponible
            d = d_jugador

        ahora = interferencia(d) < 1.0
        if ahora != visible:
            cambios += 1
        visible = ahora

    return cambios


cambios_bien = recorrer(ancla_en_la_sombra=False)
exigir(cambios_bien == 2,
       'cruzando el radio y volviendo deberia apagarse y encenderse UNA vez '
       'cada una (2 cambios), hubo %d' % cambios_bien)
print('   anclado al jugador: %d cambios (apaga y enciende, nada mas)' % cambios_bien)

cambios_mal = recorrer(ancla_en_la_sombra=True)
control(cambios_mal <= 4,
        'anclado a la Sombra deberia parpadear mucho, hubo solo %d cambios' % cambios_mal)
print('   control ok: anclado a la Sombra parpadea %d veces en el borde' % cambios_mal)

habilidad_txt = leer('ShadowCloneAbility.cs')
exigir('BookshelfJammer.AmountAt(transform.position)' in habilidad_txt,
       'la interferencia tendria que medirse desde el jugador, no desde el clon')
exigir('activeSelf' not in
       re.search(r'jamAmount = .*?;', habilidad_txt, re.S).group(0),
       'el sondeo no deberia depender de si el clon esta encendido')


# ============================================================
# 8. Chispea el mueble que estorba, no todos
# ============================================================

print('--- 8. chispea el librero correcto ---')

# Dos libreros: uno al lado del jugador, otro al otro lado del piso.
cerca, lejos = 3.5, 22.0

exigir(interferencia(cerca) > 0, 'el librero de al lado tendria que chispear')
exigir(interferencia(lejos) == 0, 'el librero lejano NO tendria que chispear')
print('   a %.1f chispea (%.2f), a %.1f no (%.2f)'
      % (cerca, interferencia(cerca), lejos, interferencia(lejos)))

# CONTROL: la version en que cada mueble usaba la interferencia GLOBAL (la del
# mas cercano). El de la otra punta del piso se habria puesto a zumbar solo.
global_ = interferencia(min(cerca, lejos))
control(global_ == 0,
        'con la interferencia global el librero lejano tambien zumba (%.2f)' % global_)
print('   control ok: con la cuenta global el lejano zumba a %.2f' % global_)

librero_txt = leer('Bookshelf.cs')
exigir('AmountForDistance' in sin_comentarios(librero_txt),
       'el librero tendria que usar SU distancia, no la global')
exigir('BookshelfJammer.AmountAt(' not in sin_comentarios(librero_txt),
       'el librero no deberia usar la interferencia del mueble mas cercano')
exigir('ShadowClone.JamProbe' in sin_comentarios(librero_txt),
       'el librero tendria que medir desde el mismo punto que la habilidad')
print('   mismo ancla que la habilidad, distancia propia')


# ============================================================
# Cableado: que la interferencia entre por el embudo, no por cada habilidad
# ============================================================

print('--- cableado ---')

habilidad = leer('ShadowCloneAbility.cs')
clone = leer('ShadowClone.cs')

exigir('jamAmount <= 0f' in habilidad,
       'IsActive tendria que exigir que no haya interferencia')
exigir(re.search(r'IsActive\s*=>.*jamAmount <= 0f', habilidad, re.S) is not None,
       'la interferencia tendria que entrar por IsActive, el embudo')
exigir('jamAmount < 1f' in habilidad,
       'shouldShow tendria que apagar la Sombra con interferencia total')
exigir('public static float JamAmount' in clone,
       'ShadowClone tendria que exponer JamAmount para el HUD')
exigir('ShadowClone.JamAmount' in hud,
       'el HUD tendria que leer la interferencia del embudo')

# Nadie mas tendria que MEDIR la interferencia: si cada habilidad sacara su
# propia cuenta, la que se agregue maniana se olvidaria, y el dia que alguien
# mueva un radio unas dirian una cosa y otras otra.
#
# Lo que se protege es la MEDICION, no la paleta: `Static` y `GlitchPixel` son
# el color y el sprite de la corrupcion, y cualquiera que quiera verse
# bugueado deberia usar esos mismos (los reflejos del espejo, por ejemplo, ver
# `MirrorShade`). Compartirlos es justamente lo que hace que todo lo roto se
# lea como la misma falla.
MEDICIONES = ('BookshelfJammer.AmountAt', 'BookshelfJammer.AmountForDistance',
              'BookshelfJammer.IsFullyJammed', 'BookshelfJammer.DistanceToNearest')

consultores = []
for nombre in sorted(os.listdir(SCRIPTS)):
    if not nombre.endswith('.cs'):
        continue
    if nombre in ('BookshelfJammer.cs', 'ShadowCloneAbility.cs', 'Bookshelf.cs'):
        continue

    cuerpo = sin_comentarios(leer(nombre))
    if any(m in cuerpo for m in MEDICIONES):
        consultores.append(nombre)

exigir(not consultores,
       'solo el embudo y el librero deberian MEDIR la interferencia, '
       'tambien lo hacen: %s' % consultores)

# Y el control: la paleta SI se comparte, y tiene que notarse que se comparte.
usan_paleta = [n for n in sorted(os.listdir(SCRIPTS))
               if n.endswith('.cs')
               and ('BookshelfJammer.Static' in leer(n)
                    or 'BookshelfJammer.GlitchPixel' in leer(n))]
exigir(len(usan_paleta) >= 4,
       'el blanco y el cuadradito deberian compartirse, solo los usan: %s' % usan_paleta)
print('   miden la interferencia 2 archivos; comparten la paleta %d' % len(usan_paleta))
print('   la interferencia entra por ShadowClone.Active: %d habilidades se apagan solas'
      % len(re.findall(r'ShadowClone\.Active', '\n'.join(
          leer(n) for n in os.listdir(SCRIPTS) if n.endswith('.cs')))))

# El librero tiene que emanar la estatica el tambien, no solo la Sombra.
librero = leer('Bookshelf.cs')
exigir('BookshelfJammer.AmountForDistance' in librero,
       'el librero tendria que emanar estatica segun la cercania')
exigir('BookshelfJammer.Static' in librero,
       'la estatica del librero tendria que ser el mismo blanco')
exigir(re.search(r'static\s+[\w.]*IReadOnlyList<Bookshelf>\s+Active',
                 sin_comentarios(librero)) is not None,
       'el librero tendria que exponer su lista para no barrer la escena por cuadro')
exigir('FindObjectsOfType' not in sin_comentarios(jammer),
       'BookshelfJammer no deberia barrer la escena: lo preguntan Sombra y HUD cada cuadro')
exigir('Bookshelf.Active' in sin_comentarios(jammer),
       'BookshelfJammer tendria que usar la lista que el librero ya mantiene')
print('   el librero emana el mismo blanco y presta su lista')


# ============================================================

print('')
if fallas:
    print('FALLAS (%d):' % len(fallas))
    for f in fallas:
        print('  - ' + f)
    raise SystemExit(1)

print('TODO BIEN: el bug simulado de la Sombra cumple las 6 partes del pedido')
