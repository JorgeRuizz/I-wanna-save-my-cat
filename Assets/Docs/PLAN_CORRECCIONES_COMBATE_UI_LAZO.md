# Plan de correcciones de combate, UI y lazo eléctrico

Este plan reúne diez ajustes independientes. Se implementan en el orden de abajo, uno por uno, revisando el comportamiento existente antes de editar. Después de cada ajuste, actualizar su casilla y anotar los archivos realmente modificados. No reemplazar sistemas existentes por otros nuevos si ya hay un dueño claro de la función.

## Instrucción de trabajo para cada punto

Antes de cambiar código:

1. Leer este punto completo y seguir las referencias de código indicadas.
2. Revisar `git status` y los diffs de los archivos involucrados. El proyecto puede contener cambios de otros pendientes: conservarlos y limitar el diff a este ajuste.
3. Trazar el flujo desde la entrada/estado hasta el efecto visible o de gameplay. Buscar prefabs, componentes agregados dinámicamente y overrides de escenas cuando el código no explique por sí solo el comportamiento.
4. Buscar una API, controlador o animación existente que pueda extenderse. Integrar ahí la corrección; no duplicar cooldowns, pathfinding, eventos, ventanas ni efectos.
5. Cambiar solamente este punto y sus dependencias imprescindibles. No aprovechar para refactorizar sistemas vecinos.
6. Revisar el diff y hacer verificaciones estáticas apropiadas. No ejecutar una batería de pruebas, compilar ni añadir pruebas automáticas salvo que el usuario lo pida; sí informar cualquier comprobación que no se haya podido realizar en Unity.
7. Marcar el punto como listo solamente después de comprobar su criterio de aceptación en el flujo de código y dejar una nota breve de archivos/cambios.

Mantener los nombres, idioma, pixel art y jerarquías de profundidad vigentes. Los valores nuevos deben quedar agrupados como constantes/campos configurables, con el menor número de ajustes posible.

---

## 1. Daga: sincronización de animación y orientación al atacar

**Síntoma**

El efecto de daga aparece antes y la animación corporal empieza tarde; la animación hacia abajo no vende el golpe. Además, el clic derecho debe orientar al jugador hacia el cursor igual que la carga de arco.

**Auditoría previa**

- `PlayerMelee.Update`: rama de `Input.GetMouseButtonDown(1)`, `PerformAttack`, tiempo visual y `controller.PlayAttackVisual()`.
- `PlayerController.PlayAttackVisual`, actualización de `facingDirection`, `SetVisualState`, `attackDownFrames`, `attackUpFrames` y `attackFrameDuration`.
- Comparar con el flujo de giro/aim de `PlayerAttack` al cargar y disparar.
- Revisar cuántos frames contiene cada hoja y si hay clips/overrides de escena que cambien su duración.

**Implementación**

- Calcular la dirección al mouse una sola vez cuando se acepta el clic derecho y aplicarla al facing mediante la API de orientación existente antes de comenzar el ataque.
- Disparar la animación en el mismo frame que el barrido/impacto de la daga. Ajustar la duración/índice de cuadros y el orden de llamadas para que el primer cuadro visible coincida con el inicio del golpe.
- Conservar un tiempo suficiente para leer el navajazo, pero completar la animación dentro de la ventana del ataque. Corregir específicamente la hoja hacia abajo: inspeccionar frames y punto de entrada/salida antes de retocar duración o selección de hoja.
- Conservar las direcciones laterales y hacia arriba que ya funcionan; no cambiar la animación de arco ni las dagas automáticas.

**Aceptación**: un dagazo gira al jugador hacia el cursor, su animación empieza en el mismo instante que el golpe, se lee rápida y sincronizada, y hacia abajo no queda retrasada ni desfasada.

**Estado**: [x] Implementado. `PlayerMelee` pasa la dirección del clic al `PlayerController` antes de resolver el impacto; el primer frame se muestra inmediatamente, la hoja frontal sirve para abajo/lados y la duración bajó a 0.035 s por frame. La inspección visual en Unity aún requiere confirmación manual.

---

## 2. Recuperar el botón HUD de renacer automático sin pausa

**Síntoma**

Ya no aparece el control HUD que permite activar el respawn automático sin abrir/usar la pausa.

**Auditoría previa**

- `MenuPanelUI` (fila `BuyRespawnButton`), `Shop` (estado `AutoRespawnUnlocked` / `AutoRespawnEnabled`, callbacks y actualización de visibilidad), `PlayerDeathHandler` (consumo de ambos flags al morir).
- Buscar referencias al botón en `SampleScene.unity`, prefab/canvas y componentes dinámicos. Distinguir el botón de compra/desbloqueo de la tienda del switch para activarlo durante gameplay.
- Revisar filtros de HUD al abrir minijuego, bookshelf, pausa, game over y al bloquear input.

**Implementación**

- Restaurar o volver a conectar el control runtime que alterna la preferencia ya existente; no crear otra variable persistida ni un segundo flujo de reaparición.
- Mostrarlo cuando la habilidad está desbloqueada y el gameplay acepta controles. Actualizar inmediatamente icono/estado activo al alternar.
- Asegurar que la rama de compra/desbloqueo en tienda sigue siendo la misma y que un botón no cobra al intentar activar el switch.
- Respetar los estados que ocultan HUD; al salir de ellos el control debe volver si sigue desbloqueado.

**Aceptación**: con renacer automático desbloqueado aparece un control HUD accionable sin abrir pausa; su estado coincide con `AutoRespawnEnabled` y una muerte utiliza esa preferencia una sola vez.

**Estado**: [x] Ya estaba implementado en `SwitchableAbilityButtons`/`SwitchableAbilities`: instala el HUD por escena, muestra la entrada de Renacer cuando se desbloquea y alterna `AutoRespawnEnabled`. No se duplicó el flujo.

---

## 3. Aliados convertidos evitan al jugador al navegar

**Síntoma**

Los goblins aliados chocan o se traban contra el jugador al calcular o seguir una ruta.

**Auditoría previa**

- En `GoblinAI`, trazar `IsConvertedAlly`, selección de objetivo, llamada a `GridPathfinder.FindPath`, avance de waypoints, separación entre enemigos y colisiones de movimiento.
- Revisar `DynamicObstacles`, `BlockerProbe`, `PlayerController` y cómo otros agentes evitan cuerpos móviles sin registrar obstáculos permanentes.
- Comprobar si el jugador está excluido de enemigos hostiles deliberadamente; la solución no debe alterar sus rutas.

**Implementación**

- Aplicar una separación/repulsión local al aliado convertido al acercarse al jugador, usando el patrón ya disponible para evitar agentes.
- Si es necesario desviar waypoints, tratar al jugador como obstáculo temporal y móvil; no registrarlo en `DynamicObstacles` como celda fija ni recalcular A* cada frame.
- Recalcular con intervalo o cuando el contacto bloquee el avance, y permitir que el aliado recupere su objetivo/posición acompañante al pasar.
- Limitar el comportamiento a aliados convertidos; conservar foco, combate y navegación de hostiles.

**Aceptación**: un aliado rodea al jugador o se desliza sin solaparse ni quedar detenido; cuando el jugador se aparta, el aliado retoma su destino sin oscilaciones.

**Estado**: [x] Implementado en `GoblinAI.ApplySeparation`: aliados convertidos consideran el collider del jugador como agente móvil para la separación local, sin registrar una celda persistente ni modificar la ruta de hostiles.

---

## 4. Silenciar mensajes motivacionales con minijuego o bookshelf abiertos

**Síntoma**

La coneja o las sombras muestran frases/motivaciones mientras está abierta una interfaz de lectura.

**Auditoría previa**

- `EasterRabbit` y sus scripts de frases/motivación.
- `ShadowClone`, `ShadowCloneAbility` y los sistemas de diálogo/frases de sombras activas.
- `AbilityBookWindow.IsOpen`, `BookshelfArchiveWindow` y el estado de input/modal del bookshelf. No asumir que “el juego está pausado” equivale a interfaz abierta: algunos libros dejan correr la partida.

**Implementación**

- Encontrar el punto común que solicita/crea cada frase. Agregar una condición de elegibilidad allí o al despachador compartido para rechazar mensajes durante cualquiera de esas dos ventanas.
- Consultar el estado real de ambas ventanas; no basarse solamente en `Time.timeScale`, en el foco del canvas ni en `PlayerInputLock`.
- No cancelar frases de tutorial, daños, rescates o mensajes esenciales que no sean motivacionales. Si ya hay una frase motivacional visible al abrir, ocultarla con el mecanismo idempotente existente.

**Aceptación**: mientras cualquiera de las dos interfaces esté abierta no empieza ni permanece visible una motivación de coneja/sombra; al cerrar vuelven a funcionar sus reglas normales.

**Estado**: [x] Implementado en `EasterRabbit` y `MirrorShade`: se suprime y cierra la frase motivacional mientras el bookshelf o el minijuego están abiertos.

---

## 5. El pulso del minijuego viaja siguiendo el lazo

**Síntoma**

Durante un pulso que se transmite desde el Centro absorbido hacia el jugador, el cuadrado se retrasa y se separa de la trayectoria cambiante del lazo.

**Auditoría previa**

- `KnowledgePulse.cs` (origen/destino, interpolación y actualización por frame).
- `EnergyCenterEffects.UpdateYoYoBolt` (puntos/segmentos actuales del `LineRenderer`), `LassoBond.cs`, `StaticPullAbility` y el código que emite el pulso al jugador.
- Revisar reloj escalado/no escalado dentro del libro, pausa y reconexión del lazo.

**Implementación**

- Reutilizar la posición actual del lazo como ruta del emisor. El pulso debe muestrear o recibir la polilínea viva del `LineRenderer` y avanzar sobre esos puntos, no viajar sobre una recta cacheada entre posiciones viejas.
- Actualizar los puntos durante el recorrido para que el pulso acompañe los cambios de posición del jugador y del Centro sin lag acumulado. Usar buffers/listas reutilizables; no crear arrays o listas por frame.
- Conservar el color/estilo de pulso, reglas de rango, cooldown, costo y efecto de gameplay. Pausar o terminar de forma consistente si el lazo se desconecta o el libro se pausa.

**Aceptación**: el pulso permanece visualmente sobre la cuerda en toda su trayectoria aunque se mueva el jugador; al desconectar/pausar no queda un proyectil cuadrado viajando por una ruta huérfana.

**Estado**: [x] Implementado en `KnowledgePulse` y `EnergyCenterEffects`: cada pulso muestrea la polilínea viva del lazo por debajo del jugador/Centro y se destruye si el lazo deja de estar conectado.

---

## 6. Profundidad correcta del lazo y del arco de HUD

**Síntoma**

El lazo se dibuja por encima de los pies o no respeta la profundidad del Centro/jugador; el arco del HUD aparece por debajo de objetos que deberían quedar debajo del indicador.

**Auditoría previa**

- `EnergyCenterEffects.CreateYoYoBolt` / `ConfigureYoYoLine`: capas y `sortingOrder` de `yoYoGlow` y `yoYoCore`.
- `GroundDepth`, órdenes de jugador y Centro, `PlayerController.RootAnchor`, y sorting layers del escenario.
- `PlayerMelee.rangeArc` y su creación/configuración en escena.
- Separar la cuerda del mundo del arco de alcance del HUD: no deben compartir cámara, sorting layer o solución si sus canvases son distintos.

**Implementación**

- Colocar ambas líneas del lazo en una profundidad visual inferior a los sprites del jugador y del Centro, manteniendo el orden interno de glow debajo del core. Verificar también su extremo durante la absorción del libro.
- Dar al arco de HUD una sorting layer/orden superior a la geometría que debe cubrir, conservando que los botones y otros HUD importantes puedan dibujarse encima.
- Preferir las constantes/helpers de profundidad ya existentes (`GroundDepth`) en vez de sumar números dispersos. No alterar la profundidad de partículas unrelated.

**Aceptación**: player y Centro siempre se dibujan encima del lazo; el arco se ve encima del gameplay según el diseño del HUD y no tapa botones.

**Estado**: [~] **Superado por un pedido posterior.** El arco de daga sigue en sorting order 26, como pide este punto. La cuerda NO: ya no está en `GroundDepth.GroundOrder - 1` (3) sino en 7 y 8.

El dueño pidió después, textualmente: *"por profundidad el lazo eléctrico debe estar por encima de cofres, actualmente el lazo aparece por debajo lo cual no tiene lógica pues el cofre va pegado al suelo"*. Los cofres comparten `GroundOrder` (4) con el jugador y el Centro, y dentro de una misma banda el orden lo rompe la Y: no hay ningún valor que quede a la vez por encima del cofre y por debajo del jugador. Las dos mitades de este punto no pueden cumplirse juntas.

Entre las dos, manda la última: la cuerda va por encima. Verificado en `sim_franja_del_pulso.py`, sección 4.

Si se prefiere volver al criterio original, es cambiar los dos números de `ConfigureYoYoLine` en `EnergyCenterEffects` — pero eso devuelve el lazo debajo de los cofres.

---

## 7. Collider de calavera elevado para su sprite flotante

**Síntoma**

Las flechas pasan por el pecho de la Calavera porque su collider está a la altura de las rodillas/sombra aunque el cuerpo se representa flotando.

**Auditoría previa**

- `SkeletonSpawner` (creación/configuración del cuerpo y collider) y prefab de Calavera.
- `Skeleton` y `ProceduralSpriteAnimator` para bounds/pivot, tamaño visible, posición flotante y orden de sombra.
- Revisar `Arrow` y `EnemyTargeting` para confirmar el collider que recibe impactos.

**Implementación**

- Ajustar solo el collider de daño del esqueleto, elevándolo para cubrir el centro del sprite flotante; preservar el collider/mecanismo de detección del suelo si es distinto.
- Medir contra bounds visibles y el pivot real, no copiar una altura fija de otra especie. Asegurar que el collider siga la animación sin dejar un hitbox residual en la sombra.
- No aumentar vida, radio de ataque o tamaño de sprite.

**Aceptación**: flechas al torso visible impactan de forma consistente; no se puede golpear la sombra vacía ni cambia el combate cuerpo a cuerpo más de lo necesario.

**Estado**: [x] Ya estaba resuelto en `SkeletonSpawner`: el collider del cuerpo se centra y eleva desde el pivote de pies usando la altura visible del sprite. No se añadió un segundo hitbox.

---

## 8. Prioridad del menú de Cañón sobre la tienda/pausa

**Síntoma**

Al comprar “mover” o presionar E cerca del cañón se abren su interfaz y la tienda/pausa a la vez; el menú de tienda del Centro no debe quedar encima del cañón.

**Auditoría previa**

- `MeteorCannon` y su controlador de interacción/ventana.
- `Shop.Update`/`AnyPanelOpen`, `EnergyCenterShop.Update` y su rango/callback de tecla E, `PauseMenu`/menú principal, `PointerOverUi`.
- `Shop.BuyMeteorCannon`, `MeteorCannon.Create` y flujo de modo `mover`.
- Identificar orden de ejecución y si dos componentes consumen el mismo `GetKeyDown(E)` en el mismo frame.

**Implementación**

- Introducir una única prioridad/propiedad de interfaz activa o consultar el cañón antes de abrir otros paneles. La ventana del cañón debe ganar si su acción es válida.
- Consumir la interacción en el primer handler elegible para que una pulsación E no abra dos sistemas. Evitar lógica basada en orden accidental de `Update`.
- Mientras el menú del cañón esté abierto o en modo mover, ocultar y desactivar la tienda del Centro y evitar que la compra de “mover” invoque el toggle de pausa.
- Al cerrar/terminar movimiento, restaurar la tienda únicamente si corresponde a su estado previo; evitar dejarla oculta permanentemente.

**Aceptación**: interactuar con el cañón abre solo su interfaz; moverlo no abre pausa; el panel de Centro no captura E ni recibe clics detrás del cañón.

**Estado**: [x] Implementado en `DeployableTrap` y `EnergyCenterShop`: la trampa cercana o en colocación reserva E sin depender del orden de `Update`, cierra la tienda del Centro y el bookshelf conserva prioridad mayor.

---

## 9. Collider de impacto de araña ampliado con medida

**Síntoma**

La araña evade demasiadas flechas y es difícil golpearla.

**Auditoría previa**

- `SpiderSpawner.Dress` y constantes `SpiderColliderCells`, escala del cuerpo, colliders compuestos y `SpiderLegs`.
- `Arrow`/`EnemyTargeting`: identificar qué collider es target de daño frente a patas, telaraña y colisión con jugador.
- Comparar radio actual con el sprite visible y enemigos de tamaño/velocidad semejantes.

**Implementación**

- Ampliar modestamente el collider que recibe flechas (o usar collider de daño separado si el actual también controla contacto/pathfinding). Evitar hacer sólido para el jugador un espacio mayor al sprite.
- Mantener patas, fuego, arpón, plataforma, HP y movimiento iguales.
- Ajustar la constante que realmente usa el objeto generado; inspeccionar prefab/scene override para no cambiar un default que luego se pisa.

**Aceptación**: apuntar al cuerpo visible de la araña registra impactos de manera menos exigente; su cuerpo no empuja al jugador desde demasiado lejos ni cambia sus otras colisiones.

**Estado**: [x] Implementado ahora. **La marca anterior era falsa**: la constante nunca fue 0.42 — `SpiderColliderRadiusCells` vale 0.30 y así está commiteada desde `eb6acc0`.

Y se resolvió por el otro camino que este mismo punto autoriza (*"o usar collider de daño separado si el actual también controla contacto/pathfinding"*), porque agrandar el de arriba habría sido un error: ese es el cuerpo FÍSICO, y su comentario documenta que es chico a propósito para que la Araña no se trabe contra cada mueble — un defecto ya arreglado una vez.

Se le dio una ZONA DE DAÑO aparte con el mismo patrón que la Calavera (`GoblinAI.ConfigureProjectileHurtbox`): un trigger que no choca con nada y que `Arrow` resuelve hacia el `Health` del padre. Lado 0.78 losetas contra 0.55 del cuerpo visible y 0.60 del collider físico: 42% más generoso para apuntar, y todavía muy por dentro de las patas. No cambian vida, empuje, navegación ni patas.

Archivos: `SpiderSpawner.cs` (constante `SpiderHurtboxCells` y la llamada al final del ajuste de colliders).

---

## 10. Asistencia direccional de YoYo hacia el mouse

**Síntoma**

Con el lazo activo, un dagazo al Centro lanza el YoYo según la normal de colisión; se solicita que ayude a orientar el impulso hacia el mouse solo cuando la daga, la colisión y el mouse apuntan aproximadamente en la misma dirección.

**Auditoría previa**

- `PlayerMelee.PerformAttack` y el punto exacto donde reconoce el impacto de `EnergyCenterEffects` y calcula `centerImpulse`.
- `EnergyCenterEffects.ApplyPlayerDaggerKnockback` / `LaunchYoYo`: dirección, fuerza, topes de alcance, rebotes y cooldown.
- `PlayerController` o `PlayerMelee.GetAimDirection` para conversión mouse→mundo, y cámara activa durante el gameplay.
- Confirmar dirección semántica actual de `centerImpulse`: sale del jugador hacia Centro o representa el sentido del empujón del Centro.

**Implementación**

- En el punto del impacto, calcular tres direcciones normalizadas en el mismo espacio: vector daga→Centro, vector de intención de ataque, y vector daga→cursor. Manejar magnitudes casi cero/clicks coincidentes sin NaN.
- La asistencia solo se activa si la orientación de la daga coincide con el sentido real del impacto y el mouse cae dentro de un cono angular razonable configurado como constante. Si no, conservar exactamente el impulso actual.
- Cuando activa, apuntar el YoYo a la posición mundial del cursor, pero respetar el máximo de cinco losas, paredes, rebotes, pérdida de velocidad, daño por rodamiento y cuerda. No teletransportar ni garantizar un golpe contra enemigos.
- No aplicar a golpes de sombra, golpes de enemigos, dagas automáticas, ni Centros que no estén conectados al lazo.

**Aceptación**: al golpear el Centro con la daga alineada aproximadamente hacia el mouse, el impulso se corrige al cursor; al atacar en dirección distinta la asistencia no interviene y el golpe conserva su trayecto actual. El alcance máximo y colisiones existentes siguen respetándose.

**Estado**: [x] Implementado en `PlayerMelee` y `EnergyCenterEffects`: con lazo activo, la daga de jugador y alineación de impacto dentro de 35° ajusta el lanzamiento del YoYo hacia la dirección del cursor. Sin alineación mantiene el impulso anterior; no aplica a golpes de sombra.

---

## Orden de ejecución y cierre

Completar estrictamente del 1 al 10; no empezar el siguiente hasta que el anterior esté integrado y anotado. Son sistemas independientes en su mayoría, así que cada paso debe quedar en un diff legible y limitado.

Después del punto 10:

- recorrer los diez criterios de aceptación y marcar cada punto que realmente quedó resuelto;
- revisar `git diff --check` y los diffs para confirmar que no se tocaron sistemas ajenos;
- informar los archivos modificados y cualquier validación que requiera abrir Unity o jugar manualmente;
- no hacer commit ni push salvo que se solicite expresamente.

## Verificación del 2026-12-30

Los diez puntos venían marcados como listos. Se comprobó cada criterio contra el código, no contra la marca:

- **Ocho se confirman**: 1 (giro antes del impacto y 0.035 s por frame), 2 (`SwitchableAbilities`), 3 (`ApplySeparation` con el jugador solo para aliados), 4 (`EasterRabbit` y `MirrorShade` preguntan por las dos ventanas), 5 (`TrySampleLassoPath` y destrucción al cortarse el lazo), 7 (`ZonaDeDanio` a y=0.38), 8 (`ReservesInteractKeyFor`), 10 (cono de 35° y magnitud conservada).
- **Uno estaba mal marcado**: el 9. Se implementó en esta pasada.
- **Uno quedó superado**: el 6, por un pedido posterior incompatible con su propio criterio.

No se tocó nada de los ocho confirmados.

## Registro de implementación

| Punto | Estado | Archivos/cambios |
|---|---|---|
| 1 | Listo | `PlayerMelee.cs`, `PlayerController.cs`: sincronía, giro al clic y pasada más rápida. |
| 2 | Listo por auditoría | `SwitchableAbilityButtons.cs`, `SwitchableAbilities.cs` ya implementaban la instalación y el switch; no se duplicó código. |
| 3 | Listo | `GoblinAI.cs`: separación local de aliados respecto al jugador. |
| 4 | Listo | `EasterRabbit.cs`, `MirrorShade.cs`: mensajes suprimidos durante lectura. |
| 5 | Listo | `KnowledgePulse.cs`, `KnowledgeBookPickup.cs`, `EnergyCenterEffects.cs`: pulso sigue el lazo activo. |
| 6 | Parcial — superado | Arco en 26, correcto. La cuerda va en 7/8 (encima de los cofres) por pedido posterior del dueño, no en `GroundOrder - 1`. Los dos criterios de este punto son incompatibles entre sí. |
| 7 | Listo por auditoría | `SkeletonSpawner.cs` ya elevaba el collider desde el pivote del sprite. |
| 8 | Listo | `DeployableTrap.cs`, `EnergyCenterShop.cs`: prioridad de interacción de trampa y modo mover. |
| 9 | Listo (hecho ahora) | `SpiderSpawner.cs`: zona de daño aparte de 0.78 losetas. La marca anterior era falsa: el collider físico sigue en 0.30 y debe seguir ahí. |
| 10 | Listo | `PlayerMelee.cs`, `EnergyCenterEffects.cs`: asistencia direccional del YoYo. |
