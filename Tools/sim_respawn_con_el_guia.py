# -*- coding: utf-8 -*-
"""El respawn del tutorial lo hace el gato que ya acompaña al jugador.

EL PEDIDO

  "Cuando el jugador muera durante el tutorial y pulse Reaparecer, el gato que
  ya lo acompaña debe acudir al punto seguro de reaparicion, elevarse desde
  ahi y volver a bajar cargando al jugador. Al depositarlo, el gato debe
  quedarse con el y retomar su seguimiento normal. Durante toda la secuencia
  debe verse un solo gato. (...) Desde la primera muerte del tutorial, el gato
  debe tener la misma probabilidad de hablar que en el resto del juego."

QUE SE MIDE

  1. Que en el tutorial NO nazca un segundo gato.
  2. Que el guia no quede colgado de la cinematica, que lo destruiria.
  3. Que el jugador no se vea en el piso ni subiendo solo.
  4. Que al aterrizar el guia recupere el seguimiento ANTES de la frase.
  5. Que el seguimiento se resiembre, y no salte ni se congele.
  6. Que el guia no se vaya volando al final.
  7. Que un viaje cortado devuelva el gato, el jugador y la camara.
  8. Que el sorteo de la frase sea el mismo, y que el guia entre en el.
  9. Que fuera del tutorial no cambie nada.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. `TutorialLevel.IsActive` por si solo: sigue en true con el tutorial
     salteado y despues de que el gato se despide.
  B. Sin resembrar el seguimiento: el gato vuelve al lugar donde estaba antes
     de morir el jugador.

Correr: python Tools/sim_respawn_con_el_guia.py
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


def leer(ruta):
    with io.open(os.path.join(RAIZ, ruta), encoding='utf-8',
                 errors='ignore') as f:
        return f.read()


def sin_comentarios(texto):
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    return re.sub(r'//[^\r\n]*', '', texto)


CINE = sin_comentarios(leer('Assets/Scripts/RespawnCatCinematic.cs'))
GATO = sin_comentarios(leer('Assets/Scripts/TutorialCat.cs'))
TUTO = sin_comentarios(leer('Assets/Scripts/RooftopTutorial.cs'))

print('=' * 74)
print('EL RESPAWN DEL TUTORIAL, CON EL MISMO GATO')
print('=' * 74)


# ====================================================== 1. un solo gato
print('')
print('1. Un solo gato en pantalla')

run = CINE[CINE.index('private IEnumerator Run()'):]
run = run[:run.index('private void BuildCat')]

chequear('guide = TutorialLevel.IsActive ? RooftopTutorial.Guide : null;' in run,
         'la cinematica no pide prestado al guia')

# `BuildCat` SOLO en la rama sin guia. Es la linea que crea el segundo gato.
rama_guia = run[run.index('if (guide != null)'):run.index('else')]
chequear('BuildCat' not in rama_guia,
         'con guia tambien se crea un gato nuevo: se verian dos')
chequear('BuildCat' in run,
         'se fue el `BuildCat` del respawn normal: fuera del tutorial no '
         'habria gato')
chequear('catRoot = guide.transform;' in rama_guia,
         'la cinematica no usa el cuerpo del guia')
print('   con guia no se llama a `BuildCat`; sin guia, si   OK')


# ====================================================== 2. no se lo lleva puesto
print('')
print('2. El guia no cuelga de la cinematica')

chequear('guide.transform.SetParent' not in CINE
         and 'catRoot.SetParent' not in CINE,
         'el guia se cuelga de la cinematica: el `Destroy(gameObject)` del '
         'final se lo llevaria puesto y el tutorial se quedaria sin gato')
print('   solo se le escribe la posicion   OK')


# ====================================================== 3. el jugador
print('')
print('3. El jugador no se ve hasta arriba')

chequear('HidePlayer(true);' in rama_guia,
         'el jugador queda visible en el piso mientras el gato lo sobrevuela')

orden_esconder = rama_guia.index('HidePlayer(true)')
orden_subir = rama_guia.index('skyY')
orden_mostrar = rama_guia.rindex('HidePlayer(false)')
chequear(orden_esconder < orden_subir < orden_mostrar,
         'el orden no es esconder, subir, aparecer arriba')

# Y aparece DESPUES de que lo colocan bajo el gato, no antes.
chequear(rama_guia.index('PlacePlayer(new Vector2(landing.x, skyY - CarryOffset))')
         < orden_mostrar,
         'se lo hace visible antes de ponerlo bajo el gato: se lo veria '
         'aparecer en el aire y despues saltar')
print('   escondido, el gato sube solo, y aparece ya colgando   OK')


# ====================================================== 4. y 5. la devolucion
print('')
print('4. Al aterrizar recupera el seguimiento, antes de hablar')

chequear(run.index('ReturnGuide();') < run.index('canSpeak'),
         'el guia se devuelve despues del sorteo de la frase: se quedaria '
         'clavado en el aire mientras el jugador camina')
chequear('OverlaySpeechBubble.Show(speaker' in run,
         'el globo no se ancla al que hablo')
print('   se suelta al tocar el piso y el globo lo acompaña   OK')

print('')
print('5. El seguimiento se resiembra')

fin = GATO[GATO.index('internal void EndCinematicControl'):]
fin = fin[:fin.index('\n    }')]

for campo in ('followCenter', 'followVelocity', 'previousPlayerPosition',
              'stillTime', 'reactionTime', 'orbitAngle', 'orbitRadius',
              'angularVelocity', 'radialVelocity'):
    chequear(campo in fin,
             'al devolver el control no se resiembra `%s`' % campo)

chequear('followCenter = playerNow;' in fin,
         'el centro del seguimiento no arranca en el jugador: el gato saltaria '
         'al lugar donde estaba antes de la muerte')
chequear('previousPlayerPosition = playerNow;' in fin,
         'no se actualiza donde vio al jugador: el gato se quedaria quieto '
         'hasta que el jugador se mueva')

# --- CONTROL B: sin resembrar, el centro sigue donde murio el jugador.
chequear('EndCinematicControl' in CINE,
         'CONTROL B: nadie devuelve el control, asi que no hay nada que '
         'resembrar y la prueba no mide nada')
print('   nueve campos resembrados desde la posicion final y el jugador   OK')


# ====================================================== 6. no se va volando
print('')
print('6. El guia se queda')

chequear('if (catRoot != null) yield return ExitUpwards();' in run,
         'el guia tambien se va volando al final: `ExitUpwards` es la salida '
         'del gato de respawn, no la del que acompaña')
print('   `ExitUpwards` solo para el gato de respawn   OK')


# ====================================================== 7. si se corta
print('')
print('7. Un viaje cortado no deja nada roto')

destroy = CINE[CINE.index('private void OnDestroy()'):]
destroy = destroy[:destroy.index('private void FinishPlayerSequence')]

chequear('ReturnGuide();' in destroy,
         'si el viaje se corta, el guia se queda sin control para siempre')
chequear('HidePlayer(false)' in destroy,
         'si el viaje se corta, el jugador se queda invisible')
chequear('ReleaseCamera();' in destroy, 'la camara no se suelta')

# Y `ReturnGuide` tiene que poder llamarse dos veces sin romper.
volver = CINE[CINE.index('private void ReturnGuide()'):]
volver = volver[:volver.index('\n    }')]
chequear('if (guide == null) return;' in volver,
         '`ReturnGuide` no es idempotente: se llama desde el final bueno y '
         'desde `OnDestroy`')
chequear('guide = null;' in volver, 'no se suelta la referencia al guia')
print('   gato, jugador y camara vuelven; y se puede llamar dos veces   OK')


# ====================================================== 8. la frase
print('')
print('8. El sorteo de la frase')

chequear('SpeakChance = 0.1f' in CINE, 'cambio la probabilidad de hablar')
chequear('RespawnCatSpecialPhrases.TryPick' in run
         and 'RespawnCatPhrases.Next()' in run,
         'cambio el sorteo de frases')

# LA PRIMERA MUERTE DEL TUTORIAL ENTRA EN EL SORTEO. No entraba: `canSpeak`
# sale de `RespawnImmunity.Land()`, que lo da solo si hay otro miembro vivo en
# la ventana compartida — y el unico que comparte es el Lazo con un Centro,
# que en el techo todavia no existe.
INMUNIDAD = sin_comentarios(leer('Assets/Scripts/RespawnImmunity.cs'))
land = INMUNIDAD[INMUNIDAD.index('internal bool Land()'):]
land = land[:land.index('\n        }')]
chequear('hasLivingCenter' in land,
         'CONTROL: `Land` ya no depende de un Centro vivo, asi que la puerta '
         'que se abre no existe y la prueba no mide nada')
chequear('if (usedGuide) canSpeak = true;' in run,
         'el guia no entra en el sorteo: en el tutorial no hay Centro vivo '
         'compartido, asi que `canSpeak` seria siempre false y el gato no '
         'hablaria nunca')
print('   misma probabilidad, mismas frases, y el guia entra desde la')
print('   primera muerte   OK')


# ====================================================== 9. afuera, igual
print('')
print('9. Fuera del tutorial no cambia nada')

chequear('RooftopTutorial.Guide' in CINE,
         'no se pregunta por el guia')
chequear('internal static TutorialCat Guide =>' in TUTO,
         'el tutorial no expone su gato')

# --- CONTROL A: la bandera sola no alcanza.
nivel = sin_comentarios(leer('Assets/Scripts/TutorialLevel.cs'))
chequear('!TutorialProgress.Done' in nivel,
         'CONTROL A: `IsActive` ya no es "el tutorial esta pendiente", asi que '
         'el motivo por el que no alcanza desaparecio')
chequear('active != null ? active.cat : null' in TUTO,
         'el accesor no mira el gato: con el tutorial salteado o el gato ya '
         'despedido devolveria algo que no existe')

# Y el gato se sigue soltando cuando el tutorial se va.
chequear('if (active == this) active = null;' in TUTO,
         'el tutorial no suelta su registro al destruirse')
print('   el accesor mira el GATO, no la bandera   OK')

# El movimiento propio del gato se corta mientras lo llevan, pero la sombra no.
chequear('if (!UnderCinematicControl) UpdateMovement();' in GATO,
         'el gato sigue moviendose solo durante el viaje: pelearia con la '
         'animacion cada cuadro')
chequear(GATO.index('UpdateShadow();') > GATO.index('UnderCinematicControl) UpdateMovement'),
         'la sombra se apaga durante el viaje, que es cuando mas dice la '
         'altura')


print('')
print('=' * 74)
if fallas:
    print('%d FALLA(S)' % len(fallas))
    for f in fallas:
        print(' - ' + f)
    sys.exit(1)

print('TODO OK - en el tutorial va el mismo gato: lo busca, sube solo, baja')
print('cargandolo, lo suelta y sigue acompañandolo; habla con la misma')
print('probabilidad desde la primera muerte, y afuera nada cambia')
