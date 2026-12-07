# -*- coding: utf-8 -*-
"""Arma las hojas de reposo del jugador a partir de las de caminata.

====================== POR QUE EXISTE ======================

La skin nueva (`Assets/1 Characters/3/`) trae las tres caminatas —de frente,
de espaldas y de lado— pero NINGUNA hoja de reposo, y el jugador necesita las
seis: `PlayerController` las corta con `SliceHorizontalSheet(hoja, N)` y sin
ellas no hay sprite para cuando el mago esta quieto.

Esto saca el cuadro MAS NEUTRO de cada caminata —el de los pies mas juntos,
que en un ciclo de ocho es el de paso— y lo repite las veces que el juego
espera. El resultado es un reposo quieto: el mago se para y se queda parado.

====================== ES UN PUENTE, NO EL ARTE FINAL ======================

Un reposo de verdad respira: las hojas viejas suben y bajan el dibujo UN
pixel a lo largo del ciclo. Eso no se puede sacar de aca, porque en estas
hojas el dibujo ocupa 51 de los 52 pixeles del lienzo y no queda ni una fila
libre para moverlo sin cortarle los pies.

Asi que esto deja el juego consistente —todo el mago de un solo color— hasta
que lleguen las hojas de respiracion de verdad. Cuando lleguen, se borran
estos archivos y se apunta la escena a las nuevas.

    python Tools/armar_idle_jugador.py
"""
import io
import os
import re
import sys
import uuid

from PIL import Image

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SKIN = os.path.join(RAIZ, 'Assets', '1 Characters', '3')

# hoja de caminata -> (cuadro neutro, cuantos cuadros espera el juego, salida)
#
# Los cuadros neutros no se eligieron a ojo: son los de pies mas juntos,
# medidos sobre cada ciclo. El de frente es el 3, el de espaldas el 7 y el
# lateral el 0.
#
# Y las cantidades tampoco: son las que `PlayerController.Awake` pide, y una
# cantidad distinta haria que `SliceHorizontalSheet` cortara los cuadros por
# la mitad.
TRABAJOS = [
    ('Cloaked_Down_Walk_sheet.png',    3, 7, 'PLACEHOLDER_Idle_Down_sheet.png'),
    ('Cloaked_Upward_Walk_sheet.png',  7, 8, 'PLACEHOLDER_Idle_Up_sheet.png'),
    ('Cloaked_Diagonal_Walk_sheet.png', 0, 8, 'PLACEHOLDER_Idle_Side_sheet.png'),
]


def meta_de(origen, destino):
    """Copia el .meta del original con un guid nuevo.

    Se copia en vez de escribirlo a mano para que la configuracion de import
    sea EXACTAMENTE la de las hojas que ya funcionan. Las de esta skin ya
    traen la misma que las viejas, asi que no hay nada que corregir — solo
    que no se puede repetir el guid."""
    texto = io.open(origen + '.meta', encoding='utf-8').read()
    nuevo = re.sub(r'^guid: [0-9a-f]{32}$', 'guid: ' + uuid.uuid4().hex,
                   texto, count=1, flags=re.M)

    io.open(destino + '.meta', 'w', encoding='utf-8', newline='\n').write(nuevo)


def main():
    for hoja, neutro, cuadros, salida in TRABAJOS:
        origen = os.path.join(SKIN, hoja)
        if not os.path.exists(origen):
            print('falta %s' % hoja)
            return 1

        im = Image.open(origen).convert('RGBA')
        lado = im.size[1]

        cuadro = im.crop((neutro * lado, 0, (neutro + 1) * lado, lado))

        tira = Image.new('RGBA', (lado * cuadros, lado), (0, 0, 0, 0))
        for i in range(cuadros):
            tira.paste(cuadro, (i * lado, 0))

        destino = os.path.join(SKIN, salida)
        tira.save(destino)
        meta_de(origen, destino)

        print('  %-34s cuadro %d de %s  ->  %dx%d (%d cuadros)'
              % (salida, neutro, hoja, tira.size[0], tira.size[1], cuadros))

    print('')
    print('Listo. Son un puente: reemplazalos cuando tengas las hojas de')
    print('respiracion de verdad.')
    return 0


if __name__ == '__main__':
    sys.exit(main())
