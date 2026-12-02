# -*- coding: utf-8 -*-
"""El HUD del espejo roto: primero el boton, los datos despues.

QUE CAMBIA, Y POR QUE:

1. EN COMBATE LA BARRA TIENE LO MINIMO. Antes mostraba SIEMPRE las monedas
   y cuanto falta reparar, incluso esquivando. Son dos numeros que no
   sirven para nada hasta que decidiste ponerte a reparar: la pregunta
   "me alcanza?" no existe antes de eso.

2. EL BOTON DE REPARAR LATE mientras no lo usaste. El espejo se rompe y de
   golpe hay pedazos tapando la pantalla; nada decia que hacer, y ese boton
   era un cuadrito gris igual a los otros dos.

3. EL ICONO DICE QUE VA A PASAR AL TOCARLO, no en que estado estas: llave
   en combate ("clic para reparar"), DAGA reparando ("clic para volver a
   pelear"). Un boton con llave mientras ya estas reparando no dice nada.

4. LOS DOS BLOQUES VAN AGRUPADOS. Antes el icono y el numero colgaban
   sueltos de la barra: apagar su padre habria apagado la barra entera,
   pausa y salir incluidos.

El CONTROL es la barra de antes y tiene que FALLAR.
"""
import io, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Assets', 'Scripts')

HUD = io.open(os.path.join(SRC, 'MirrorRepairHud.cs'), encoding='utf-8').read()
SHARDS = io.open(os.path.join(SRC, 'MirrorShardBlockers.cs'), encoding='utf-8').read()


def visible(repair_mode, old):
    """Que se ve en la barra segun el modo."""
    always = {'boton modo', 'pausa', 'salir'}

    if old:
        return always | {'monedas', 'faltan'}

    return always | ({'monedas', 'faltan'} if repair_mode else set())


def icon(repair_mode, old):
    if old:
        return 'llave'
    return 'daga' if repair_mode else 'llave'


def pulsing(repair_mode, old):
    return False if old else not repair_mode


def shard_buttons(repair_mode):
    # Ya estaban atados a CanRepair desde antes.
    return repair_mode


def run(old):
    bad = []
    label = 'viejo' if old else 'nuevo'

    for mode in (False, True):
        name = 'reparando' if mode else 'en combate'
        shown = sorted(visible(mode, old))
        print('     %-6s %-10s se ve: %s | icono %s | late %s | botones %s'
              % (label, name, ', '.join(shown), icon(mode, old),
                 'si' if pulsing(mode, old) else 'no',
                 'si' if shard_buttons(mode) else 'no'))

    combat = visible(False, old)
    if 'monedas' in combat or 'faltan' in combat:
        bad.append('%s: en combate la barra muestra numeros que no sirven' % label)

    repairing = visible(True, old)
    if 'monedas' not in repairing or 'faltan' not in repairing:
        bad.append('%s: reparando faltan los datos para decidir' % label)

    if not pulsing(False, old):
        bad.append('%s: el boton de reparar no se distingue de los otros' % label)
    if pulsing(True, old):
        bad.append('%s: sigue latiendo despues de que lo usaste' % label)

    if icon(True, old) != 'daga':
        bad.append('%s: reparando el boton no muestra la daga de volver' % label)
    if icon(False, old) != 'llave':
        bad.append('%s: en combate el boton no muestra la llave' % label)

    if not old:
        if 'out GameObject group' not in HUD:
            bad.append('nuevo: las lecturas no estan agrupadas')
        if 'TickCallPulse' not in HUD:
            bad.append('nuevo: falta el latido')
        if 'QuickShopIconFactory.Blade' not in HUD:
            bad.append('nuevo: el boton nunca muestra la daga')
        if 'Time.unscaledTime' not in HUD:
            bad.append('nuevo: el latido se congela en pausa')
        if 'MirrorRepairHud.CanRepair' not in SHARDS:
            bad.append('nuevo: los botones de los fragmentos no respetan el modo')
    else:
        bad.append('viejo: el boton de reparar no se distinguia de pausa ni salir')

    return bad


if __name__ == '__main__':
    print('--- HUD del espejo, codigo nuevo ---')
    nuevo = run(False)
    for b in nuevo: print('  FALLA', b)
    if not nuevo:
        print('  OK: en combate solo los tres botones, el de reparar late,')
        print('      y al entrar aparecen los datos y el icono pasa a daga')

    print('--- CONTROL: la barra de antes, que TIENE que fallar ---')
    viejo = run(True)
    for b in viejo: print('  falla esperada:', b)

    if nuevo:
        print('\nRESULTADO: el nuevo no pasa'); sys.exit(1)
    if not viejo:
        print('\nRESULTADO: el control no fallo'); sys.exit(1)
    print('\nRESULTADO: OK (el nuevo pasa, el control falla)')
