# -*- coding: utf-8 -*-
"""
Lee un MP3 sin decodificarlo: cuanto dura, y donde suena algo.

====================== PARA QUE ======================

Los efectos de sonido del juego salen de grabaciones recortadas a mano (ver
`Tools/sim_sonidos_de_flecha.py`). Para revisar un recorte hay que poder
contestar dos preguntas sin abrir Unity y sin oir nada:

  - cuanto dura el archivo, y
  - en que momento empieza y termina lo que suena.

====================== COMO, SI NO SE DECODIFICA ======================

Un MP3 es una fila de marcos, y cada marco arranca con una cabecera que dice
version, muestreo y bitrate: de ahi sale la duracion exacta contando marcos,
sin tocar los datos comprimidos.

Y para saber si un tramo suena o es silencio esta la informacion lateral, que
va justo despues de la cabecera y tampoco esta comprimida. Trae, por granulo
y por canal:

  - `global_gain`: el exponente con el que el decodificador reconstruye las
    muestras —  xr = is^(4/3) * 2^((global_gain - 210) / 4)  — asi que sube
    con el nivel de la señal.
  - `part2_3_length`: cuantos bits de Huffman se gastaron. En un granulo
    mudo no hay nada que codificar y vale cero.

Las dos juntas alcanzan para dibujar una envolvente aproximada. No es una
medida en decibelios y no pretende serlo: sirve para distinguir un golpe del
ruido de la sala, que es justo lo que hace falta para revisar un recorte.
"""
import io
import os

TASAS_V1_L3 = [0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256,
               320, 0]
TASAS_V2_L3 = [0, 8, 16, 24, 32, 40, 48, 56, 64, 80, 96, 112, 128, 144, 160, 0]
MUESTREOS = {3: [44100, 48000, 32000],
             2: [22050, 24000, 16000],
             0: [11025, 12000, 8000]}

#: El `global_gain` que los codificadores dejan en los granulos sin datos. No
#: es un nivel: es el valor neutro, y tomarlo por volumen pondria el silencio
#: al tope de la envolvente.
GANANCIA_NEUTRA = 210


def _saltar_id3(d):
    if d[:3] == b'ID3':
        tam = 0
        for b in bytearray(d[6:10]):
            tam = (tam << 7) | b
        return 10 + tam
    return 0


def marcos(ruta):
    """La lista de marcos: (posicion, largo, muestreo, kbps, muestras, canales)."""
    d = bytearray(io.open(ruta, 'rb').read())
    i = _saltar_id3(d)
    salida = []

    while i + 4 <= len(d):
        if d[i] != 0xFF or (d[i + 1] & 0xE0) != 0xE0:
            i += 1
            continue

        ver = (d[i + 1] >> 3) & 0x03
        capa = (d[i + 1] >> 1) & 0x03
        tasa_i = (d[i + 2] >> 4) & 0x0F
        muestreo_i = (d[i + 2] >> 2) & 0x03
        relleno = (d[i + 2] >> 1) & 0x01
        canal = (d[i + 3] >> 6) & 0x03

        # Solo capa III, que es lo que significa "MP3".
        if capa != 1 or ver == 1 or muestreo_i == 3 or tasa_i in (0, 15):
            i += 1
            continue

        tasa = (TASAS_V1_L3 if ver == 3 else TASAS_V2_L3)[tasa_i]
        muestreo = MUESTREOS[ver][muestreo_i]
        por_marco = 1152 if ver == 3 else 576
        largo = int((por_marco / 8) * tasa * 1000 / muestreo) + relleno

        if largo < 24 or i + largo > len(d):
            break

        salida.append((i, largo, muestreo, tasa, por_marco,
                       1 if canal == 3 else 2))
        i += largo

    return d, salida


def duracion(ruta):
    """Cuanto dura, en segundos, contando marcos."""
    _, ms = marcos(ruta)
    if not ms:
        return 0.0
    return sum(m[4] for m in ms) / float(ms[0][2])


def ficha(ruta):
    """Muestreo, kbps, canales y duracion, en un diccionario."""
    _, ms = marcos(ruta)
    if not ms:
        return None
    return {
        'muestreo': ms[0][2],
        'kbps': ms[0][3],
        'canales': ms[0][5],
        'marcos': len(ms),
        'duracion': sum(m[4] for m in ms) / float(ms[0][2]),
    }


class _Bits(object):
    def __init__(self, datos):
        self.d = bytearray(datos)
        self.i = 0

    def leer(self, n):
        v = 0
        for _ in range(n):
            v = (v << 1) | ((self.d[self.i >> 3] >> (7 - (self.i & 7))) & 1)
            self.i += 1
        return v


def envolvente(ruta):
    """(lista de (bits, ganancia) por granulo, muestreo, muestras por granulo).

    Los campos se leen en el orden del estandar. El tamaño de la informacion
    lateral esta fijado por version y canales, asi que al terminar de leerla
    el contador de bits tiene que caer justo: si no cae, el lector se
    desalineo y los numeros no valen nada — por eso el assert.
    """
    d, ms = marcos(ruta)
    if not ms:
        return [], 0, 0

    salida = []
    granulos = 1

    for pos, largo, muestreo, tasa, por_marco, canales in ms:
        ver = (d[pos + 1] >> 3) & 0x03
        protegido = (d[pos + 1] & 0x01) == 0
        inicio = pos + 4 + (2 if protegido else 0)

        mpeg1 = (ver == 3)
        granulos = 2 if mpeg1 else 1
        tam = (17 if canales == 1 else 32) if mpeg1 else (9 if canales == 1 else 17)

        b = _Bits(d[inicio:inicio + tam])
        b.leer(9 if mpeg1 else 8)                 # main_data_begin
        b.leer(((5 if canales == 1 else 3) if mpeg1
                else (1 if canales == 1 else 2)))  # private_bits
        if mpeg1:
            for _ in range(canales):
                b.leer(4)                          # scfsi

        for _ in range(granulos):
            bits = 0
            ganancia = 0
            for _ in range(canales):
                bits += b.leer(12)                 # part2_3_length
                b.leer(9)                          # big_values
                ganancia = max(ganancia, b.leer(8))  # global_gain
                b.leer(4 if mpeg1 else 9)          # scalefac_compress
                b.leer(1)                          # window_switching_flag
                b.leer(22)                         # los dos caminos miden 22
                b.leer(3 if mpeg1 else 2)          # preflag / scale / count1
            salida.append((bits, ganancia))

        assert b.i == tam * 8, \
            '%s: el lector quedo en %d bits y la informacion lateral mide %d' \
            % (os.path.basename(ruta), b.i, tam * 8)

    return salida, ms[0][2], ms[0][4] / float(granulos)


def golpes(ruta, umbral=0.45):
    """Los tramos que SUENAN FUERTE, como (inicio, fin) en segundos.

    Mira la ganancia, que es la pista de volumen. El piso de ruido se toma
    del cuartil de abajo: en una grabacion de campo el silencio no es
    silencio, es la sala. Un tramo empieza cuando la ganancia pasa `umbral`
    del camino entre ese piso y el pico, y termina cuando vuelve al piso.

    DEVUELVE VACIO SI LA GANANCIA NO DICE NADA — hay codificadores que la
    dejan plana en el valor neutro y ponen todo el nivel en los datos
    comprimidos. Para esos casos esta `tramos`, que pregunta otra cosa.
    """
    env, muestreo, por_granulo = envolvente(ruta)
    if not env:
        return []

    # Un granulo sin bits es silencio digital, diga lo que diga su ganancia.
    gan = [g for bits, g in env if bits > 0]
    if not gan or max(gan) == min(gan):
        return []

    piso = sorted(gan)[len(gan) // 4]
    pico = max(gan)
    if pico <= piso:
        return []

    arriba = piso + (pico - piso) * umbral
    abajo = piso + (pico - piso) * 0.12

    salida = []
    dentro = False
    arranque = 0

    for i, (bits, g) in enumerate(env):
        nivel = piso if bits == 0 else g

        if not dentro and nivel >= arriba:
            dentro = True
            arranque = i
        elif dentro and nivel < abajo:
            dentro = False
            salida.append((arranque * por_granulo / muestreo,
                           i * por_granulo / muestreo))

    if dentro:
        salida.append((arranque * por_granulo / muestreo,
                       len(env) * por_granulo / muestreo))

    return salida


def tramos(ruta, hueco_minimo=0.08):
    """Los tramos con ALGO GRABADO, como (inicio, fin) en segundos.

    Pregunta lo contrario que `golpes`: no cuan fuerte suena, sino donde el
    archivo trae silencio de verdad — granulos sin un solo bit de datos. Es
    lo que separa dos sonidos pegados en la misma grabacion.

    `hueco_minimo` evita partir un sonido en dos por un granulo mudo suelto:
    por debajo de eso el hueco se ignora.
    """
    env, muestreo, por_granulo = envolvente(ruta)
    if not env:
        return []

    paso = por_granulo / float(muestreo)
    minimo = max(1, int(round(hueco_minimo / paso)))

    salida = []
    arranque = None
    mudos = 0

    for i, (bits, g) in enumerate(env):
        if bits > 0:
            if arranque is None:
                arranque = i
            mudos = 0
        elif arranque is not None:
            mudos += 1
            if mudos >= minimo:
                salida.append((arranque * paso, (i - mudos + 1) * paso))
                arranque = None

    if arranque is not None:
        salida.append((arranque * paso, len(env) * paso))

    return salida
