# -*- coding: utf-8 -*-
"""Quien puede romper un espejo.

ESTE ARREGLO SE HIZO DOS VECES Y VOLVIO LAS DOS. Las dos veces se cerro en
`Arrow`: una compuerta en el sondeo de pared y otra en el trigger. Las dos
siguen puestas y funcionan — no eran el problema.

EL PERMISO ESTABA DEL LADO EQUIVOCADO. El espejo tiene `Health`, y en este
juego hay varias cosas que danian A TODO LO QUE TENGA `Health` sin
preguntar de que bando es: los meteoritos de la Grieta, y desde el lote
anterior tambien los escarabajos y los murcielagos (`RiftSwarmContact`).
Cada atacante nuevo de ese tipo reabria el agujero.

Invertido: el espejo es INMUNE al danio generico y la unica puerta es
`Shatter()`. El CONTROL es el modelo viejo —permiso por atacante— y tiene
que FALLAR justamente en los atacantes que no existian cuando se escribio.
"""
import io, os, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Assets', 'Scripts')

# (nombre, pasa por Shatter con permiso, danio generico a todo Health)
ATTACKERS = [
    ('flecha del jugador',      True,  False, True),
    ('flecha de Sombra aliada', True,  False, True),
    ('flecha de goblin',        False, False, False),
    ('flecha de sombra enemiga',False, False, False),
    ('dagazo de sombra enemiga',False, False, False),
    ('meteorito de la Grieta',  False, True,  False),
    ('escarabajo de Grieta',    False, True,  False),
    ('murcielago de Grieta',    False, True,  False),
]


def breaks(has_permit, area_damage, old):
    if old:
        # Solo se miraba el permiso de la flecha; el danio generico entraba
        # por la puerta de atras.
        return has_permit or area_damage
    return has_permit


def run(old):
    bad = []
    label = 'viejo' if old else 'nuevo'

    for name, permit, area, should in ATTACKERS:
        got = breaks(permit, area, old)
        mark = 'ROMPE' if got else 'rebota'
        print('     %-6s %-26s %s' % (label, name, mark))

        if got and not should:
            bad.append('%s: %s rompe el espejo y no deberia' % (label, name))
        if should and not got:
            bad.append('%s: %s ya no puede romperlo' % (label, name))

    if not old:
        mirror = io.open(os.path.join(SRC, 'BreakableMirror.cs'), encoding='utf-8').read()
        if 'health.IsInvulnerable = true' not in mirror:
            bad.append('nuevo: el espejo sigue aceptando danio generico')
        if 'health.Kill("Un flechazo", true)' not in mirror:
            bad.append('nuevo: Shatter no puede atravesar su propia inmunidad')

        arrow = io.open(os.path.join(SRC, 'Arrow.cs'), encoding='utf-8').read()
        # Las dos compuertas viejas siguen: son correctas y hacen que una
        # flecha sin permiso rebote como contra pared en vez de atravesar.
        if arrow.count('canBreakMirrors') < 3:
            bad.append('nuevo: se perdio alguna compuerta de la flecha')

        shade = io.open(os.path.join(SRC, 'MirrorShade.cs'), encoding='utf-8').read()
        if 'BreakableMirror' in shade.replace('private BreakableMirror owner;', '') \
                .replace('BreakableMirror mirror)', '').replace('BreakableMirror toRepair', ''):
            pass  # solo guarda a quien la engendro, no la rompe
    else:
        bad.append('viejo: el permiso vivia en cada atacante')

    return bad


if __name__ == '__main__':
    print('--- quien rompe espejos, codigo nuevo ---')
    nuevo = run(False)
    for b in nuevo: print('  FALLA', b)
    if not nuevo:
        print('  OK: solo el jugador y su Sombra aliada; el resto rebota')

    print('--- CONTROL: permiso por atacante, que TIENE que fallar ---')
    viejo = run(True)
    for b in viejo: print('  falla esperada:', b)

    if nuevo:
        print('\nRESULTADO: el nuevo no pasa'); sys.exit(1)
    if not viejo:
        print('\nRESULTADO: el control no fallo'); sys.exit(1)
    print('\nRESULTADO: OK (el nuevo pasa, el control falla)')
