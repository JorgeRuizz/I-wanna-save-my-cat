# -*- coding: utf-8 -*-
"""Pruebas de estado del HUD del espejo. Ejecutar con python Tools/sim_hud_espejo.py.

El martillo conserva su identidad al alternar entre combate y reparación.
Los contadores dependen del modo. El permiso para reparar además depende
de la pausa y de la reanimación. Los controles negativos simulan regresiones
sobre las mismas instrucciones del HUD que se comprueban en el caso válido.
"""
from pathlib import Path
import re
import sys

SRC = Path(__file__).resolve().parents[1] / 'Assets' / 'Scripts'


def fuente(nombre):
    texto = (SRC / nombre).read_text(encoding='utf-8')
    return ' '.join(re.sub(r'//[^\n]*', '', texto).split())


HUD = fuente('MirrorRepairHud.cs')
PIEZAS = fuente('MirrorShardBlockers.cs')
CURSOR = fuente('RepairCursorFactory.cs')


def comprobar_martillo():
    """Reproducir el muestreo del icono con el origen de Cursor.SetCursor."""
    fabrica = fuente('QuickShopIconFactory.cs')
    datos = re.search(r'HammerArt\s*=\s*\{([^}]+)\}', fabrica)
    lado = re.search(r'const int Size = (\d+);', CURSOR)
    punto = re.search(r'Hotspot = new Vector2\(([\d.]+)f, ([\d.]+)f\)', CURSOR)
    if not (datos and lado and punto):
        return ['No se pudo localizar el dibujo o el punto de impacto del martillo.']
    filas = re.findall(r'"([^"]+)"', datos[1])
    paleta = set(re.findall(r"'(.)', new Color32", fuente('AbilityHudArt.cs')))
    if not filas or any(len(f) != len(filas) for f in filas):
        return ['El dibujo del martillo debe ser cuadrado.']
    sin_color = set(''.join(filas)) - paleta - {'.'}
    if sin_color:
        return ['El martillo contiene píxeles sin color en la paleta del HUD.']
    x, y = (int(float(v) * len(filas) / int(lado[1])) for v in punto.groups())
    if not (len(filas) // 2 <= x < len(filas) and 0 <= y < len(filas) // 2
            and filas[y][x] != '.'):
        return ['El cursor debe golpear en la cabeza del martillo.']
    return []


def verificar(hud):
    fallos = []

    def exigir(condicion, detalle):
        if not condicion:
            fallos.append(detalle)

    exigir('QuickShopIconFactory.Repair(' in hud and
           'QuickShopIconFactory.Repair(' in CURSOR and
           'QuickShopIconFactory.Blade(' not in hud,
           'El botón debe compartir el martillo del cursor en ambos modos.')
    exigir('TickCallPulse();' in hud and 'Time.unscaledTime' in hud and
           re.search(r'void TickCallPulse\(\)[^}]*RepairModeActive \|\| RepairSuspended\) return;', hud),
           'El martillo debe llamar la atención en combate y dejar de pulsar al reparar.')
    exigir('SetRepairMode(!RepairModeActive)' in hud and
           'if (active && RepairSuspended) active = false;' in hud,
           'El interruptor debe alternar el modo y respetar la suspensión.')
    exigir('CanRepair => RepairModeActive && !RepairSuspended;' in hud and
           'RepairSuspended => GameplayPaused || RespawnCatCinematic.IsPlaying;' in hud,
           'No debe ser posible reparar en pausa o durante la reanimación.')
    exigir('buttonCount = RepairSuspended ? 3 : 4;' in hud and
           'repairModeButtonRoot.SetActive(buttonCount == 4)' in hud and
           'lastGameplayPaused = gameplayPaused; LayoutBar();' in hud,
           'El martillo también se oculta mientras se suspende la reparación.')
    exigir('!InputMode.IsTouch && MirrorShardBlockers.BlocksCombatAt(Input.mousePosition)' in hud
           and 'bool hidden = FullScreenPanels.AnyOpen;' in hud
           and 'bar.gameObject.SetActive(!hidden);' in hud
           and 'if (hidden) RestoreCursor(); else UpdateCursor();' in hud,
           'El cursor de reparación es de ratón y debe ocultarse con la barra al abrir un panel.')
    exigir('pending && MirrorRepairHud.CanRepair' in PIEZAS and
           'if (grid == null || !MirrorRepairHud.CanRepair) return;' in PIEZAS,
           'Las piezas y el cobro deben respetar el mismo permiso.')
    exigir('out GameObject group' in hud and 'Currency.Amount' in hud and
           'grid.RemainingPrice' in hud,
           'Cada contador debe conservar su grupo y su valor real.')
    for grupo in ('coinsReadout', 'remainingReadout'):
        exigir('out ' + grupo in hud and grupo + '.SetActive(RepairModeActive)' in hud,
               'El contador %s debe mostrarse solo al reparar.' % grupo)
    exigir('PlayerHeadphoneMusic.ToggleRadioMute()' in hud and
           'PlayerHeadphoneMusic.RadioMuted' in hud and 'RefreshMuteIcon();' in hud,
           'El control de sonido debe reflejar el estado de la radio.')
    exigir('GameplayTimeScale.RequestPause(this)' in hud and
           'GameplayTimeScale.Release(this)' in hud,
           'La pausa de la barra debe poder soltarse.')
    exigir('MirrorShardBlockers.Refresh();' in hud and
           'SetRepairMode(false);' in hud and 'RestoreCursor();' in hud,
           'Al salir deben restaurarse el puntero y la interacción con el cristal.')
    return fallos


if __name__ == '__main__':
    errores = verificar(HUD) + comprobar_martillo()
    cambios = [
        ('QuickShopIconFactory.Repair(', 'QuickShopIconFactory.Blade(', 'cambiar el martillo por una daga'),
        ('coinsReadout.SetActive(RepairModeActive)', 'coinsReadout.SetActive(true)', 'monedas siempre visibles'),
        ('TickCallPulse();', '', 'quitar el pulso'),
        ('if (hidden) RestoreCursor();', 'if (hidden) return;', 'dejar el martillo sobre el menú'),
        ('RepairModeActive && !RepairSuspended', 'RepairModeActive', 'cobrar durante la pausa'),
    ]
    for antes, despues, caso in cambios:
        if antes not in HUD or not verificar(HUD.replace(antes, despues)):
            errores.append('No se detectó el control negativo de ' + caso)
    for fallo in errores:
        print('  FALLA:', fallo)
    if errores:
        sys.exit(1)
    print('RESULTADO: OK (combate, reparación, pausa, reanimación, audio y %d controles)' % len(cambios))
