# -*- coding: utf-8 -*-
"""Elegir idioma avisa que esta cargando antes de congelarse.

EL PEDIDO

  "Al pulsar el idioma, el juego parece congelarse antes de mostrar la siguiente
  pantalla. Quiero que el jugador vea enseguida que su eleccion se registro y
  que el juego esta cargando (...) bloquea las pulsaciones repetidas y muestra
  'Cargando...' o 'Loading...' segun la eleccion (...) haz que el indicador
  llegue a dibujarse al menos un frame antes de iniciar el trabajo pesado.
  Animalo con tiempo no escalado, porque el selector mantiene el juego en pausa
  (...) manten el indicador visible hasta que este lista la siguiente pantalla
  (...) guarda la eleccion una sola vez (...) evita abrir dos veces el panel de
  partidas."

QUE SE MIDE

  1. Que el indicador se dibuje ANTES del trabajo pesado.
  2. Que se anime con el reloj sin escalar (el selector pausa el juego).
  3. Que la eleccion se guarde una sola vez, aunque se toque repetido.
  4. Que el cartel este en el idioma recien elegido.
  5. Que `IsOpen` siga en true hasta que termine, asi el panel de partidas no
     se abre dos veces.
  6. Que el bloqueo de entrada y la pausa se suelten igual si lo destruyen.
  7. Donde esta el trabajo pesado de verdad.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Hacer el trabajo en el mismo cuadro del clic: el indicador existe pero
     nunca llega a dibujarse.
  B. Animarlo con `Time.deltaTime`: con el juego en pausa vale cero y el
     indicador se queda clavado.

Correr: python Tools/sim_cargando_idioma.py
"""

import io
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


def script(nombre):
    with io.open(os.path.join(RAIZ, 'Assets', 'Scripts', nombre),
                 encoding='utf-8', errors='ignore') as f:
        texto = f.read()
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    texto = re.sub(r'///[^\r\n]*', '', texto)
    return re.sub(r'//[^\r\n]*', '', texto)


SELECTOR = script('GameLanguagePrompt.cs')
IDIOMA = script('GameLanguage.cs')
TEXTOS = script('LocalizedTextRuntime.cs')
INTRO = script('LevelIntroSequence.cs')

CUADROS = int(re.search(r'FramesBeforeWork = ([0-9]+)', SELECTOR).group(1))

print('=' * 74)
print('EL CARTEL DE CARGANDO')
print('=' * 74)


# ====================================================== 7. el trabajo pesado
print('')
print('7. Donde esta el tiron')

chequear('PlayerPrefs.Save();' in IDIOMA,
         'ya no se escribe a disco al elegir')
chequear('Resources.FindObjectsOfTypeAll<Text>()' in TEXTOS,
         'el barrido completo ya no existe')
chequear('nextFullScan = 0f;' in TEXTOS,
         '`RefreshAll` ya no fuerza el barrido completo del cuadro siguiente')
chequear('while (GameLanguagePrompt.IsOpen) yield return null;' in INTRO,
         'el flujo de atras ya no espera al selector')

print('      el clic dispara, en el mismo cuadro:')
print('        1. PlayerPrefs.Save()            escritura a disco')
print('        2. LocalizedTextRuntime.RefreshAll   retraduce lo registrado')
print('        3. y deja nextFullScan en 0      obliga al barrido COMPLETO')
print('        4. Resources.FindObjectsOfTypeAll<Text>()  en el LateUpdate')
print('        5. y detras, SaveSlotPanel se construye')
print('')
print('      nada de eso sale del hilo principal: son APIs de Unity. Lo que se')
print('      arregla es que el jugador VEA que su clic llego antes de empezar.')


# ====================================================== 1. antes del trabajo
print('')
print('1. El indicador se dibuja antes del trabajo pesado')

chequear(CUADROS >= 2,
         'con %d cuadro(s) de espera el indicador se crea pero no llega a '
         'dibujarse' % CUADROS)

elegir = SELECTOR[SELECTOR.index('private void Choose('):]
elegir = elegir[:elegir.index('private IEnumerator ApplyChoice')]
aplicar = SELECTOR[SELECTOR.index('private IEnumerator ApplyChoice'):]
aplicar = aplicar[:aplicar.index('private void ShowLoading')]

chequear('ShowLoading(language);' in elegir,
         'el cartel no se muestra al elegir')
chequear('GameLanguage.Select' not in elegir,
         'la eleccion se aplica en el mismo cuadro del clic: el cartel nunca '
         'se dibuja')
chequear(aplicar.index('yield return null') < aplicar.index('GameLanguage.Select'),
         'el trabajo pesado corre antes de ceder el cuadro')

# --- CONTROL A: el orden de antes.
print('')
print('      cuadro   antes                  ahora')
print('      0        clic + Save + barrido  clic + cartel')
print('      1        (congelado)            el cartel se DIBUJA')
print('      2        aparece el panel       Save + barrido')
print('      3                               aparece el panel')
chequear('Destroy(root);' not in elegir,
         'CONTROL A: el selector se sigue destruyendo en el clic, asi que no '
         'hay donde mostrar ningun cartel')


# ====================================================== 2. el reloj
print('')
print('2. Se anima con el reloj sin escalar')

animar = SELECTOR[SELECTOR.index('private void Update()'):]
animar = animar[:animar.index('\n    private void RememberButton')]

chequear('Time.unscaledTime' in animar,
         'el indicador se anima con el reloj del juego')
chequear('Time.deltaTime' not in animar and 'Time.time' not in animar,
         'CONTROL B: quedo un reloj escalado en la animacion, y el selector '
         'pausa el juego')
chequear('GameplayTimeScale.RequestPause(this);' in SELECTOR,
         'CONTROL B: el selector ya no pausa el juego, asi que usar el reloj '
         'sin escalar no hace falta')
print('   el selector pausa el juego, asi que `Time.deltaTime` vale cero   OK')


# ====================================================== 3. a 6.
print('')
print('3. Una sola vez, aunque se toque repetido')

chequear('if (choosing) return;' in elegir, 'el clic repetido vuelve a entrar')
chequear('choosing = true;' in elegir, 'no se marca que ya se eligio')
chequear('interactable = false' in elegir,
         'los botones siguen aceptando clics')
print('   guardado una vez, y los dos botones se apagan   OK')

print('')
print('4. El cartel habla el idioma recien elegido')

cartel = SELECTOR[SELECTOR.index('private void ShowLoading'):]
cartel = cartel[:cartel.index('private void Update()')]
chequear('"LOADING"' in cartel and '"CARGANDO"' in cartel,
         'el cartel no tiene las dos palabras')
chequear('language == GameLanguageCode.English ? "LOADING" : "CARGANDO"' in cartel,
         'el cartel no elige segun lo que el jugador acaba de tocar')
print('   CARGANDO / LOADING, segun la bandera tocada   OK')

print('')
print('5. El panel de partidas no se abre dos veces')

chequear(aplicar.index('GameLanguage.Select') < aplicar.index('IsOpen = false;'),
         '`IsOpen` se apaga antes del trabajo: el flujo de atras arrancaria a '
         'construir el panel encima')
chequear('SaveSlotPanel' not in SELECTOR,
         'el selector construye el panel por su cuenta ademas del flujo que ya '
         'lo hace: se abriria dos veces')
print('   `IsOpen` se apaga recien al final   OK')

print('')
print('6. El bloqueo y la pausa se sueltan igual')

destruir = SELECTOR[SELECTOR.index('private void OnDestroy()'):]
destruir = destruir[:destruir.index('\n    private static void AddText')]
chequear('if (IsOpen) IsOpen = false;' in destruir,
         'si lo destruyen a mitad del cartel, `IsOpen` queda en true para '
         'siempre y el juego no arranca nunca')
chequear('PlayerInputLock.Release();' in destruir,
         'el bloqueo de entrada no se suelta al destruirlo')
chequear('GameplayTimeScale.Release(this);' in destruir,
         'la pausa no se suelta al destruirlo')
print('   `OnDestroy` cubre los tres   OK')


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - el cartel se dibuja %d cuadros antes del trabajo pesado, late'
      % CUADROS)
print('con el reloj sin escalar, y el selector se queda puesto hasta que la')
print('pantalla siguiente esta lista')
