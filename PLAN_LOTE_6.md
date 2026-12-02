# Lote 6 — HECHO

**Los 21 puntos están implementados y compilan.** Nada se ha visto corriendo
en Unity: todo lo visual queda pendiente de confirmar ahí.

Simuladores nuevos: `sim_plataforma.py`. Renders nuevos: `Tools/infinito.png`.

Documento de ejecución. Orden pensado para gastar lo menos posible: **los
bugs baratos primero** (archivo chico, causa localizable), **lo caro al
final**. Cada tarea trae dónde mirar y con qué se verifica.

Reglas de siempre: reusar antes que escribir · español neutro de México en
textos de juego · simulador con control que FALLA · `bash Tools/compile.sh` ·
nada de balance a ojo · Unity no se abre desde acá.

**Mientras el usuario duerme: no preguntar.** Las dudas se resuelven con la
lectura más razonable y se anotan abajo en *Decisiones tomadas sin preguntar*.

## Estado

| # | Tarea | Estado |
|---|-------|--------|
| 1 | X roja al nombrar partida | ✅ |
| 2 | Alertas más abajo con espejo roto | ✅ |
| 3 | Barras del lazo oscuras tras maldición | ✅ |
| 4 | Barra de tiempo de la carta de maldición clavada al 100% | ✅ |
| 5 | "Olvidaste lo que sabías" apaga el lazo | ✅ |
| 6 | HP bars: fondo oscuro y vaciado derecha→izquierda | ✅ |
| 7 | HP bars de bosses: altura y la doble del goblin | ✅ |
| 8 | Collider de la Calavera | ✅ |
| 9 | Loot de cajas en huecos | ✅ |
| 10 | Loot del slime: tamaño y recogida | ✅ |
| 11 | Atacar Grietas adelanta la ronda | ✅ |
| 12 | Ocultar HUD con la ruleta abierta | ✅ |
| 13 | Flechas fantasma al perder mucho loot | ✅ |
| 14 | Minijuego: pausa real lo pausa | ✅ |
| 15 | Minijuego: empujón en el puente de ceniza | ✅ |
| 16 | Minijuego: "El circuito de la clave" no arranca | ✅ |
| 17 | Libro del bookshelf como los de minijuego | ✅ |
| 18 | Araña: telaraña contra pared + botón de daga | ✅ |
| 19 | Centro dentro de la pared: GUI de flechas | ✅ |
| 20 | "La cura que cae": plataforma que se inclina | ✅ |
| 21 | Bookshelf del infinito incompleto | ✅ |
| — | Pad de flechas, habilidades en preview, tamaño/alfa/altura | ✅ hecho |

---

## 1 · X roja al nombrar partida

> Al elegir partida y se está escribiendo el nombre, poner botón X rojo
> también en la ranura nueva que se quiere empezar, para cancelar el escribir
> el nombre y poder elegir otra partida.

- **Archivo:** `SaveSlotPanel.cs` (`IsNamingRun` ya existe).
- **Reusa:** la X roja que ya tienen las ranuras con partida — misma fábrica,
  mismo color, mismo tamaño.

## 2 · Alertas más abajo con espejo roto

> Las alertas de arriba se empalman con el HUD de los botones del espejo roto.
> Que dejen de margen el alto de la sección de botones + 15 px.

- **Archivos:** `MirrorRepairHud.cs`, `AbilityUnlockBanner.cs` / `BannerStack.cs`.
- **El margen se CALCULA del HUD**, no se escribe a mano: si mañana el panel
  cambia de alto, las alertas se corren solas.

## 3 · Barras del lazo oscuras tras maldición

> Un bug de maldición dejó las barras del lazo oscuras sin recuperar su rosa y
> morado.

- **Archivos:** `LassoStatusBars.cs`, `RiftCurse.cs` (o quien tiña).
- **Sospecha:** alguien escribe el color y no lo devuelve — mismo patrón que
  `RespawnImmunity` con los alfas. Buscar quién tiñe esos `SpriteRenderer`.

## 4 · La barra de la carta de maldición, clavada al 100%

- **Archivos:** `CurseStatusWindow.cs`, `RiftCurse.cs:397` (`SetRemaining`).
- **Sospecha fuerte:** al rehacer la ventana como carta se perdió el guardado
  de `barFill`, o `total` queda en el valor equivocado.

## 5 · "Olvidaste lo que sabías" apaga el lazo

> Debe apagar el lazo y afectar la tensión del jugador.

- **Archivos:** `RiftCurse.cs` (`SinMejoras` → `RestoreStats`),
  `StaticPullAbility.cs` (`Enabled`).
- Apagarlo hace que la tensión suba sola: `LassoBond.Tick(false, …)`.

## 6 · HP bars: fondo oscuro y vaciado derecha→izquierda

> La de maldición debe ir de derecha a izquierda con su fondo oscuro como la
> barra de tensión, no una sola barra que se termina hacia el centro. Igual
> las HP bar de enemigos.

- **Reusa:** `LassoStatusBars.SetBar`, que ya hace exactamente eso (fondo +
  relleno anclado a un borde).
- Sospecha de que el defecto "se termina hacia el centro" es un pivote 0.5.

## 7 · HP bars de bosses

> Salen casi una casilla por encima de la cabeza; debería ser ~1/4. Y el
> goblin boss melee tiene DOS barras: la correcta y otra mal de tamaño y
> posición, más arriba.

- La doble barra es el bug grande: alguien crea una segunda. Buscar quién.

## 8 · Collider de la Calavera

> Le disparé a nivel de las piernas y la flecha atravesó.

- **Ojo:** la Calavera ahora flota con deriva (`Skeleton.LateUpdate`). Revisar
  que el collider cubra el alto real del sprite con el pivote en los pies.

## 9 · Loot de cajas en huecos

> Que no caiga loot de cajas en hueco; si cayó, destruirlo con efecto de caída.

- **Reusa:** `DeathEnergyBurst` ya resuelve esto para las monedas de la muerte
  (`LavaTerrain.IsHole` + `Lose()`), y `GridPathfinder.FindNearestWalkable`.

## 10 · Loot del slime

> El loot recuperado del slime debe recuperar su tamaño y poder recogerse: vi
> loot empequeñecido en el suelo sin poder agarrarlo.

- **Archivo:** `SlimeLootStomach.cs`.

## 11 · Atacar Grietas adelanta la ronda

> Atacar Grietas mientras está abierta "la siguiente ronda se prepara" debe
> tener el mismo efecto que el botón de adelantar, partículas incluidas.

- **Reusa:** `RoundManager.RingTheBell()` — ya hace el estallido y adelanta.
  Es llamar a eso, no repetir nada.

## 12 · Ocultar todo el HUD con la ruleta

- **Reusa:** `GameplayHudHider.Hide(keep, requester)` con su token.
  `LuckyDicePanel` ya pausa; que además esconda.

## 13 · Flechas fantasma al perder mucho loot

> Con demasiado loot apostado, al perder las flechas se quedan flotando en el
> HUD persiguiendo la cámara, y siguen llegando al jugador mucho después de
> cerrada la ruleta.

- Sospecha: una partícula por unidad perdida, sin tope y sin dueño que las
  limpie al cerrar.

## 14 · Pausa real con minijuego abierto

> Que pause el minijuego también, volviendo al modo normal del juego.

- **Reusa:** `PlayerPreviewWindow.PauseMiniGameAndReturnToFight` (pausa y
  cierra). Engancharlo a que se abra el menú.

## 15 · Empujón en el puente de ceniza

> Algo me empuja lejos del libro hasta que se cierra el minijuego.

- **Ojo:** este lote ya sacó el retorno automático al libro
  (`KnowledgeBookPickup.MaintainPlayerReadingPosition`). Revisar si el empujón
  era eso o es del propio `AshBridgeMiniGame`.

## 16 · "El circuito de la clave" no arranca

> Sale una esquina de una room sin enfocar la zona del minijuego, y un bar
> lleno que dice "rearma la resta y guía al centro con la daga".

- **Archivo:** `CircuitCodeMiniGame.cs`.

## 17 · Libro del bookshelf como los de minijuego

> Mismo tamaño que los libros de minijuego, ocultar el GUI del gameplay
> mientras está abierto, sin pausa, y con la preview cam del jugador.

- **Reusa:** `AbilityBookWindow` + `PlayerPreviewWindow` enteros.
- **Archivo:** `BookshelfArchiveWindow.cs`, que hoy pausa y no usa nada de eso.

## 18 · Araña: telaraña contra pared, y el botón de la daga

> Si la telaraña pasa por pared debería jalar al jugador hasta la esquina
> esquivando la pared; hoy se traba. Además, a nivel del jugador debe salir un
> botón con el ícono de la daga y la cantidad de dagazos restantes; al clic
> izquierdo, el jugador da el dagazo.

- **Archivo:** `SpiderHarpoonWeb.cs`.
- **Reusa:** `GridPathfinder.FindPath` para el tirón que esquiva;
  `QuickShopIconFactory.Blade` para el ícono.

## 19 · Centro dentro de la pared

> GUI de flechas siguiendo al Centro para moverlo, la cámara lo enfoca, el
> jugador conserva sus controles, la Sombra aliada persigue al Centro sin
> cambiar de forma, y el lazo mantiene sus efectos (tensión y curación) pero
> sin atracción al jugador.

- **Reusa:** `BookEscortPad` (el pad de cuatro flechas ya existe y ya sabe
  alimentar un canal de input aparte) y `BookEscortInput` como molde.

## 20 · "La cura que cae": plataforma que se inclina

> El Centro no debe flotar: va sobre una plataforma que se balancea. Sigue al
> mouse pero con gravedad y con la inclinación de la plataforma; si se pone de
> un lado, la plataforma se inclina a ese lado, y a más inclinación más
> difícil nivelarla. Si se inclina mucho, se cae.

- **Archivo:** `MedkitRushMiniGame.cs`.
- **Valores a barrer con simulador:** par de inclinación, amortiguación y
  ángulo de caída.

## 21 · Bookshelf del infinito incompleto

> Partículas blancas que cierran un circuito en forma de 8 acostado. Una punta
> del infinito está conectada con un lazo eléctrico al bookshelf. Cada 3
> segundos sale un choque desde el bookshelf que intenta "prender la luz del
> infinito": la luz avanza casilla por casilla sin apagar lo ya recorrido, y
> si choca con una casilla negra —un libro de minijuego sin terminar— se corta
> y todo vuelve a apagarse, repitiendo el pulso cada 3 s hasta cerrarse. Al
> cerrarse, sale otro lazo desde el centro del infinito hacia el contenedor de
> candados; ese lazo es la misma electricidad pero RECTA y sin animación de
> movimiento.

- Es la tarea más grande del lote: va al final.
- **Reusa:** el zigzag del lazo (`EnergyCenterEffects.UpdateYoYoBolt`) para la
  cuerda animada, y una versión recta del mismo para la del candado.

---

## Decisiones tomadas sin preguntar

1. **#1, la X al nombrar.** El comentario del codigo decia que NO habia X a
   proposito, para no poner "borrar partida" donde un segundo antes habia
   otra cosa. Esa X era de BORRAR; la que se pidio CANCELA. Puse la de
   cancelar y deje la de borrar fuera, asi que el motivo original sigue en
   pie.

2. **#2, el margen de las alertas.** No se las bajo con un carril de la pila
   (86 px de golpe, y encima le robaria el carril 0 a los avisos). Se corrio
   el PISO de todas con `BannerStack.ExtraDrop`, calculado del HUD del espejo:
   8 de posicion + 30 de alto + los 15 pedidos.

3. **#3, barras del lazo oscuras.** La causa es `ShadowFormCurse`, que
   oscurece todos los renderers hijos del jugador y solo devuelve los que
   reconoce. En vez de parchear esa devolucion, las barras ahora REAFIRMAN su
   color por cuadro: se arregla para cualquier sistema de tintado, no solo
   para ese.

4. **#5, el lazo y la tension.** "Apagar el lazo" ya pasaba solo (la
   maldicion pone todo `PlayerProgress` en cero). Lo que faltaba era que la
   tension siguiera corriendo: ahora el lazo apagado —por maldicion o a
   mano— cuenta como DESCONECTADO y la barra sube. De paso separe la
   curacion, que si necesita Grietas, de la cuenta de tension, que no.

5. **#11, atacar Grietas.** Entra por `RingTheBell`, el mismo metodo del
   boton, asi que se lleva el estallido de campanas gratis. Cualquier golpe
   cuenta, incluido el de un aliado convertido: pelea del lado del jugador.

6. **#13, flechas fantasma.** Dos topes: como mucho 24 iconos, y el
   escalonado entero dura 0.9 s sin importar cuantos sean. Antes eran
   `indice * 0.055` sin techo — doscientos objetos daban once segundos.

7. **#6, las barras de vida.** `WorldHealthBar` solo escalaba en X con el
   pivote al centro: por eso se vaciaban hacia adentro. Ahora el relleno se
   corre media diferencia a la izquierda y las barras de enemigos ademas
   llevan fondo oscuro, el mismo de las del Lazo.

8. **#7, las dos barras del jefe.** Dos defectos distintos:
   `PlaceHealthBarAboveBody` tomaba el MAYOR entre la coronilla y el offset
   del Prefab —y en un jefe ganaba el offset, de ahi la casilla de
   separacion—, y `RebuildHealthBar` buscaba UNA barra por componente, asi
   que una barra del Prefab sin `WorldHealthBar` quedaba invisible para el
   barrido y se armaba otra al lado.

9. **#8, el collider de la Calavera.** Heredaba el del goblin: un circulo de
   radio 0.16 centrado en el pivote, que en un cuerpo de 1.75 losas con el
   pivote EN LOS PIES cubre los tobillos y nada mas. Se redimensiona en vez
   de reemplazarse porque `GoblinAI` se guarda la referencia en su `Awake`.

10. **#15, el empujon del puente de ceniza.** `AshBridgeMiniGame` no toca al
    jugador en ninguna linea. Lo unico que lo movia con el libro abierto era
    el retorno automatico a la loseta de lectura, que este mismo lote quito
    (ver #1 del request anterior). Queda como PROBABLEMENTE RESUELTO: hay que
    confirmarlo jugando.

11. **#16, el Circuito de la clave.** La causa no estaba en el Circuito: una
    sesion vieja de la Torre guardada en ese piso hacia que el libro abriera
    SIEMPRE la Torre —que en ese contexto se dibuja mal, la "esquina de una
    room" del reporte— y no habia forma de abandonarla. Entre conservar un
    avance que no se puede terminar y poder jugar el minijuego, elegi poder
    jugarlo: la sesion vieja se descarta. Y la bifurcacion, que estaba
    duplicada en dos archivos, quedo en uno solo.

12. **#18, el aviso de dagazos.** El codigo decia explicitamente que NO habia
    aviso a proposito ("panico en vez de aritmetica"). Lo cambie igual porque
    el pedido es posterior y el motivo nuevo es mejor: sin ningun aviso, el
    que no se sabe la mecanica no entra en panico, mira como se lo llevan.

13. **#20, la plataforma.** Mi primer intento mataba al jugador en 1.2
    segundos de pararse en un borde. El barrido lo rechazo y tambien rechazo
    mi primer SIMULADOR, que modelaba un jugador quieto en el eje exacto: la
    prueba pasaba sin probar nada. Con un jugador que esquiva, los valores
    quedaron en par 34, resorte 3, amortiguador 4.

14. **#21, el infinito.** Las tres casillas negras repartidas en cuartos
    caian dos de ellas en el CRUCE del ocho, superpuestas: la lemniscata pasa
    por su centro en 1/4 y 3/4 del recorrido. Lo cazo el render. Van en los
    medios de cada tercio.

15. **#10, loot del slime.** Encontre y arregle un defecto demostrable: al
   partirse, el traspaso no recalculaba la escala para el hijo (mas chico),
   asi que cada division encogia el objeto otra vez. La mitad de "no se puede
   agarrar" NO la pude reproducir leyendo el codigo, asi que la salida ahora
   devuelve todo —componente, collider y padre— aunque en algun camino sea
   redundante.
