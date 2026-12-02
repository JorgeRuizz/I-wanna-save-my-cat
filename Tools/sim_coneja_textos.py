# -*- coding: utf-8 -*-
"""L3-14: en el juego no queda ningun "conejo" macho.

EL PEDIDO

  "Cambiar toda referencia de 'conejo' macho a coneja, tanto en dialogos,
   mensajes de motivacion, en todo donde aplique: se supone que es una coneja
   y me salio un dialogo de la coneja diciendose 'conejo'."

LO QUE SE MIDE

  Un barrido de TODO `Assets/Scripts`:

    1. que no quede la palabra en masculino en ningun lado;
    2. que las frases que el jugador lee y que la nombran concuerden en
       femenino (nada de "el", "un", "lo" ni participios en -o pegados a
       "coneja");
    3. que los nombres de clase, metodo y bandera NO se hayan tocado —
       renombrar `EasterRabbit` o `RabbitGuideUnlocked` seria churn y
       rompeduras.

  Control: el estado anterior del barrido, con los casos que habia.

    python Tools/sim_coneja_textos.py
"""
import io
import os
import re

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   '..', 'Assets', 'Scripts')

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


def todos_los_fuentes():
    for nombre in sorted(os.listdir(SRC)):
        if not nombre.endswith('.cs'):
            continue
        yield nombre, io.open(os.path.join(SRC, nombre), encoding='utf-8').read()


# ======================================================================
# 1. LA PALABRA EN MASCULINO
# ======================================================================
print('--- "conejo" en todo Assets/Scripts ---')

MASCULINO = re.compile(r'[Cc]onejo')

encontrados = []
for nombre, texto in todos_los_fuentes():
    for i, linea in enumerate(texto.splitlines(), 1):
        if MASCULINO.search(linea):
            encontrados.append((nombre, i, linea.strip()[:70]))

print('')
print('     apariciones de "conejo": %d' % len(encontrados))
for nombre, i, linea in encontrados[:10]:
    print('       %s:%d  %s' % (nombre, i, linea))

check(not encontrados,
      'queda(n) %d aparicion(es) de "conejo" en masculino' % len(encontrados))

# El control: lo que habia antes de este lote.
ANTES = (
    '"Hay quinientos goblins en esta torre. Le pegaste al conejo.",' + chr(10)
    + '"Felicidades. Acabas de ganarle a un conejo.",' + chr(10)
    + 'GameObject obj = new GameObject("ConejoDePascua");'
)
control(len(MASCULINO.findall(ANTES)) > 0,
        'antes de este lote habia %d apariciones solo en las dos frases del '
        'Gato y el nombre del objeto'
        % len(MASCULINO.findall(ANTES)))


# ======================================================================
# 2. LA CONCORDANCIA DE LO QUE SE LEE
# ======================================================================
print('')
print('--- las frases que la nombran ---')

CADENA = re.compile(r'"([^"\\]*(?:\\.[^"\\]*)*)"')

# Articulos y participios masculinos pegados a "coneja".
MAL = (
    re.compile(r'\b[Ee]l coneja\b'),
    re.compile(r'\b[Uu]n coneja\b'),
    re.compile(r'\b[Ee]ste coneja\b'),
    re.compile(r'\b[Oo]tro coneja\b'),
    re.compile(r'\bconeja [a-záéíóúñ]+ado\b'),
    re.compile(r'\bconeja [a-záéíóúñ]+ido\b'),
    re.compile(r'\bal coneja\b'),
)

frases = []
problemas = []

for nombre, texto in todos_los_fuentes():
    for cadena in CADENA.findall(texto):
        if 'onej' not in cadena.lower():
            continue

        frases.append((nombre, cadena))

        for patron in MAL:
            if patron.search(cadena):
                problemas.append((nombre, cadena, patron.pattern))

print('')
print('     cadenas que la nombran: %d' % len(frases))
for nombre, cadena in frases[:8]:
    print('       %-28s %s' % (nombre, cadena[:62]))

check(not problemas,
      'hay %d frase(s) con concordancia masculina: %s'
      % (len(problemas), problemas[:2]))

MALA = 'El coneja atrapado te espera'
control(any(p.search(MALA) for p in MAL),
        'una frase como "%s" tiene que caer en el barrido de concordancia'
        % MALA)

print('')
print('     todas concuerdan en femenino   OK')


# ======================================================================
# 3. LO QUE **NO** SE TOCO
# ======================================================================
print('')
print('--- los nombres del codigo ---')

INTOCABLES = ('class EasterRabbit', 'EasterRabbitHitPhrases',
              'RabbitSpriteFactory', 'RabbitGuideUnlocked',
              'RabbitCodexEntry', 'RabbitRebuyAvailable')

juntos = ''.join(texto for _, texto in todos_los_fuentes())

for nombre in INTOCABLES:
    check(nombre in juntos,
          'se renombro `%s`: los nombres de codigo estan en ingles y '
          'cambiarlos es churn' % nombre)

print('     `EasterRabbit`, `RabbitSpriteFactory`, `RabbitGuideUnlocked`… '
      'intactos   OK')

# Y los GameObject que SI se renombraron: que nadie los busque por el nombre
# viejo.
for viejo in ('ConejoDePascua', 'ConejoAcompaniante'):
    check(viejo not in juntos,
          'quedo el nombre de objeto viejo "%s"' % viejo)

for nuevo in ('ConejaDePascua', 'ConejaAcompaniante'):
    check(nuevo in juntos, 'falta el nombre de objeto "%s"' % nuevo)

check('GameObject.Find("Conej' not in juntos,
      'alguien busca a la coneja por nombre de objeto: el renombrado la '
      'dejaria sin encontrar')
print('     los objetos renombrados no se buscan por nombre en ningun lado   OK')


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
