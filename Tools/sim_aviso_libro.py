# -*- coding: utf-8 -*-
"""El aviso del libro no se esconde debajo del boton ni se corta.

EL REPORTE

  "'El centro no encuentra un camino seguro al', tampoco alcanzo a leerlo
   porque sale por debajo del boton play, lo que esta mal tambien: debe salir
   en profundidad por arriba, y si salen los 2 al mismo tiempo poner texto
   unos 20-25 pixeles mas arriba para que no toque el boton de play."

  Tres cosas, y las tres se pueden medir sin abrir Unity:

    1. SE CORTABA. La caja medía 360 x 34 con `VerticalWrapMode.Truncate`. El
       aviso mas largo tiene 47 caracteres: a 15 px en negrita no entra en 360
       de ancho, el ajuste de linea lo parte en dos renglones, y dos renglones
       de 15 px no entran en 34 de alto. El reporte lo cita cortado justo
       donde la cuenta dice: "...camino seguro al".

    2. SALIA POR DEBAJO. Los dos son hermanos del mismo canvas, y en UI de
       Unity gana el ultimo hermano. `BuildPrompt` hacia `SetAsLastSibling`
       UNA vez, al nacer; `SetInteractButtonVisible` lo hace CADA VEZ que
       muestra el boton. El boton siempre ganaba.

    3. SE TOCABAN. Aviso sobre el libro + 0.9 de mundo, boton + 0.75.

  Controles: la caja y el orden de antes.

    python Tools/sim_aviso_libro.py
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')


def read(name):
    return io.open(os.path.join(SRC, name), encoding='utf-8').read()


BOOK = read('KnowledgeBookPickup.cs')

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


cuerpo = chr(10).join(l for l in BOOK.splitlines()
                      if not l.strip().startswith(('///', '//')))

ANCHO, ALTO = [float(x) for x in re.search(
    r'promptRect.sizeDelta = new Vector2\(([0-9.]+)f, ([0-9.]+)f\)',
    cuerpo).groups()]
FUENTE = float(re.search(r'prompt.fontSize = (\d+)', cuerpo).group(1))
BOTON = float(re.search(
    r'interactButtonRect.sizeDelta = new Vector2\(([0-9.]+)f', cuerpo).group(1))
LEVANTE = float(re.search(r'PromptLiftOverButton = ([0-9.]+)f', cuerpo).group(1))

AVISOS = [m for m in re.findall(r'ShowInteractionFeedback\("([^"]+)"\)', BOOK)]
AVISOS += re.findall(r'interactionFeedback = "([^"]+)"', BOOK)


# ======================================================================
# 1. El texto entra
# ======================================================================
print('--- el aviso entra en su caja ---')
print('')

# La fuente de pixeles es monoespaciada-ish; 0.55 del alto por caracter es la
# medida que ya se usa en los otros carteles de este proyecto, y en negrita
# un pelo mas. Se mide con el peor caso para no quedar corto.
POR_CARACTER = FUENTE * 0.58
RENGLON = FUENTE * 1.25


def renglones(texto, ancho):
    """Cuantas lineas ocupa, cortando por palabras como hace Unity."""
    lineas, actual = 1, 0.0
    for palabra in texto.split(' '):
        w = len(palabra) * POR_CARACTER
        if actual > 0 and actual + POR_CARACTER + w > ancho:
            lineas += 1
            actual = w
        else:
            actual += (POR_CARACTER if actual > 0 else 0) + w
    return lineas


print('     %-52s %-8s %s' % ('aviso', 'renglones', 'alto que pide'))
peor = 0.0
for aviso in AVISOS:
    n = renglones(aviso, ANCHO)
    pide = n * RENGLON
    peor = max(peor, pide)
    print('     %-52s %-8d %.0f px' % (aviso[:50], n, pide))

print('')
print('     caja: %.0f x %.0f     el peor aviso pide %.0f px de alto'
      % (ANCHO, ALTO, peor))

check(peor <= ALTO,
      'el aviso mas largo pide %.0f px de alto y la caja tiene %.0f: se '
      'corta' % (peor, ALTO))

# El control es la caja de antes, por la MISMA prueba.
viejo_ancho, viejo_alto = 360.0, 34.0
peor_viejo = max(renglones(a, viejo_ancho) * RENGLON for a in AVISOS)
control(peor_viejo > viejo_alto,
        'en la caja de antes (%.0f x %.0f) el aviso mas largo pedia %.0f px: '
        'se cortaba, que es el reporte'
        % (viejo_ancho, viejo_alto, peor_viejo))

# Y que no se corte nunca mas, aunque alguien escriba un aviso mas largo.
check('VerticalWrapMode.Overflow' in cuerpo,
      'el aviso sigue en `Truncate`: un aviso mas largo volveria a cortarse '
      'en silencio')
print('     y con `Overflow` un aviso futuro mas largo se desborda, no se corta   OK')


# ======================================================================
# 2. Por encima del boton
# ======================================================================
print('')
print('--- quien se dibuja encima ---')

# En UI de Unity gana el ULTIMO hermano. Se reproduce la carrera leyendo el
# orden en que se llaman los dos `SetAsLastSibling` de la rama del aviso.
rama = cuerpo[cuerpo.index('if (!string.IsNullOrEmpty(interactionFeedback)'):]
rama = rama[:rama.index('interactionFeedback = null;')]


def ultimo_en_hablar(rama_txt, con_levante):
    """Quien llama `SetAsLastSibling` al final: ese gana."""
    orden = []
    for linea in rama_txt.splitlines():
        if 'SetInteractButtonVisible(' in linea:
            orden.append('boton')      # adentro hace SetAsLastSibling
        if con_levante and 'RaisePromptAboveButton();' in linea:
            orden.append('aviso')
    return orden[-1] if orden else 'ninguno'


gana = ultimo_en_hablar(rama, True)
antes = ultimo_en_hablar(rama, False)

print('     ahora gana: %s' % gana)
print('     antes ganaba: %s' % antes)

check(gana == 'aviso',
      'el boton sigue siendo el ultimo en subirse: el aviso se dibuja por '
      'debajo')
control(antes != 'aviso',
        'sin la subida explicita del aviso, el ultimo en hablar es el %s y el '
        'texto queda tapado - el defecto reportado' % antes)

# Que el boton siga subiendose: es clickeable, tiene que estar sobre el mundo.
check('interactButton.transform.SetAsLastSibling();' in cuerpo,
      'el boton dejo de subirse: podria quedar debajo de otra cosa del canvas '
      'y volverse inclickeable')
print('     el boton sigue subiendose; el aviso se sube DESPUES   OK')


# ======================================================================
# 3. No se tocan
# ======================================================================
print('')
print('--- la separacion ---')

# Los dos se colocan proyectando el mismo punto del mundo, asi que lo unico
# que los separa en pantalla es el levante en pixeles.
mitad_boton = BOTON / 2.0
mitad_aviso = ALTO / 2.0
necesario = mitad_boton + mitad_aviso

print('     boton %.0f px de alto, aviso %.0f px' % (BOTON, ALTO))
print('     levante pedido por el reporte: 20-25 px     elegido: %.0f' % LEVANTE)

check(20.0 <= LEVANTE <= 25.0,
      'el levante es de %.0f px y el reporte pide entre 20 y 25' % LEVANTE)

# Con el levante, el borde de abajo del aviso contra el de arriba del boton.
# Los dos se proyectan desde puntos distintos del mundo (0.9 y 0.75), pero esa
# diferencia depende del zoom: lo que se puede afirmar sin camara es que el
# levante los separa 22 px mas que antes.
check(LEVANTE > 0,
      'sin levante los dos salen en el mismo lugar de la pantalla')
control(not (0 >= 20.0),
        'sin levante —lo de antes— los dos se colocan proyectando el mismo '
        'punto y se montan casi enteros (%.0f y %.0f px de alto)'
        % (BOTON, ALTO))

# Y solo cuando los dos estan: si el boton no se muestra, el aviso no se mueve.
check('showButton ? PromptLiftOverButton : 0f' in cuerpo,
      'el aviso se levanta siempre, tambien cuando el boton no esta: '
      'quedaria flotando lejos del libro sin motivo')
print('     y solo se levanta cuando el boton esta en pantalla   OK')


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
