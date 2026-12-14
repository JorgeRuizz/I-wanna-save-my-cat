# Plan de versión móvil — controles táctiles y HUD

## Objetivo

Preparar una versión jugable en teléfono y tablet que permita recorrer el gameplay, combatir, usar las interacciones, consultar libros y completar los minijuegos mediante controles táctiles. La versión de escritorio debe conservar teclado y mouse como funcionan hoy.

Este documento define la implementación por fases. **No empezar a cambiar controles hasta revisar y aprobar las decisiones de la Fase 0.** Si una decisión queda abierta, usar la opción recomendada de este plan y anotarla aquí antes de codificar.

## Rama de trabajo

- Rama creada: `codex/mobile-touch-controls`.
- La rama se creó desde `main` con modificaciones locales previas en el workspace. Esas modificaciones siguen sin commit; no se hizo commit ni push.
- Todo el trabajo móvil futuro debe hacerse en esta rama. Antes de publicarlo, revisar y separar los cambios previos ajenos al móvil para que el historial de la funcionalidad sea claro.

## Auditoría inicial del proyecto

La implementación debe partir de estas conexiones existentes, verificándolas de nuevo en cada fase:

- `PlayerController.Update` lee `Horizontal` y `Vertical` con `Input.GetAxisRaw`. El movimiento ya contempla bloqueos con `PlayerInputLock`, maldiciones, física y movimiento por cuadrícula.
- `BookEscortPad` dibuja un pad de cuatro direcciones con `IPointerDownHandler`, `IPointerUpHandler` y `IPointerExitHandler`. `BookEscortInput` conserva la dirección mientras se mantiene el dedo y `PlayerPreviewWindow` decide cuándo puede mover al jugador. Este es el patrón visual y de presión sostenida que debe inspirar el pad móvil de gameplay.
- `PlayerAttack` apunta usando la posición del mouse. El arco carga mientras se mantiene clic izquierdo y dispara al soltar; Crossbow Automático tiene su propio ciclo de disparo/recarga. Debe conservarse esa diferencia.
- `PlayerMelee` tiene `RequestSwing()`, pero su dirección manual se calcula hoy desde el mouse.
- `PlayerInputLock` y `PlayerInputLock.AllowsMovement` son las puertas existentes para los controles del jugador. No desactivar componentes para implementar locks.
- `PlayerPreviewWindow` crea su propia cámara y UI. Puede ocultar el pad cuando el contexto requiere que el jugador permanezca junto a un objeto; los minijuegos pueden mostrar su pad actual.
- `Packages/manifest.json` no incluye el paquete Input System nuevo. El juego depende principalmente del Input Manager clásico y de `UnityEngine.Input`; existen más de cien lecturas directas de teclado/mouse, además de lecturas propias de los minijuegos.
- `InputManager.asset` ya define los ejes `Horizontal` y `Vertical`. `ProjectSettings.asset` permite Android e iOS y permite varias orientaciones; el HUD actual se diseñó principalmente para una vista apaisada 1280×720.
- Los botones de UI existentes usan EventSystem/UGUI. Los menús y varios controles ya son clicables, pero muchas interacciones de mundo siguen dependiendo exclusivamente de teclas o del mouse.

## Principios que deben conservarse

1. **PC sigue intacto:** no quitar WASD, mouse, TAB, Escape ni atajos actuales.
2. **Una sola acción por gesto:** una pulsación de un botón táctil no puede además disparar, dar un dagazo o activar una interacción por una lectura residual de mouse.
3. **Bloqueos actuales mandan:** pausa, muerte, diálogo, escritura del nombre de ranura, bookshelf, minijuego, stun, colocación de trampas y cambio de escena conservan sus reglas.
4. **Input mantenido con salida segura:** al levantar el dedo, salir del área, abrir un panel, perder foco o destruir el control se libera el movimiento/carga. Ningún dedo puede dejar al jugador caminando o cargando indefinidamente.
5. **Multitouch real:** un dedo puede mantener movimiento mientras otro apunta, carga, usa la daga o pulsa un control. Los controles deben guardar y liberar su propio `pointerId`.
6. **Tamaño táctil mayor que el dibujo:** mantener arte pixel art y botones discretos, pero usar hitboxes cómodas, preferentemente de al menos 48 dp en el dispositivo. No escalar íconos HUD indiscriminadamente.
7. **Safe Area y resolución:** ningún control esencial queda debajo del notch, bordes redondeados, barra del sistema o cámara frontal.
8. **Sin migración global de input en la primera versión:** no incorporar el paquete Input System nuevo salvo que la Fase 0 lo justifique. Primero crear una capa táctil pequeña que alimente las APIs actuales.
9. **No cambiar gameplay:** daño, velocidad, alcance, cadencias, munición, carga, reglas de minijuegos y tiempos no se ajustan para compensar controles nuevos.

## Decisiones que deben confirmarse antes de Fase 1

El plan propone valores por defecto para que la implementación pueda avanzar sin ambigüedades. Si el usuario quiere otra cosa, editar esta sección antes de implementar.

| Tema | Recomendación inicial | Alternativa / decisión requerida |
|---|---|---|
| Plataformas iniciales | Android como primera build; conservar compatibilidad de código con iOS | Android e iOS desde la primera entrega |
| Orientación | Paisaje fija. El mapa, la cámara y la distribución de combate son apaisados | Permitir giro automático o soportar también retrato con layout distinto |
| Movimiento | **CERRADO: pad táctil** de cuatro direcciones con presión sostenida y diagonales, con el estilo del `BookEscortPad`. Queda cerrado por descarte: el toque libre del mapa es del arco, así que el movimiento necesita control propio | Joystick virtual analógico (se puede cambiar después sin tocar el resto: los dos alimentan el mismo canal) |
| Apuntar y disparar con arco | **CERRADO: toque global en el mapa**, sin zona ni botón. Si el dedo no cae sobre HUD clicable, mantenerlo carga el arco y soltarlo dispara hacia el punto tocado. Es lo que el mouse ya hace: el arco no necesita NINGÚN botón nuevo | Zona derecha / stick más botón (descartadas por el propietario) |
| Daga | **CERRADO: botón fijo en la esquina de abajo a la derecha**, de 88 px (48 dp en el teléfono más chico), con el ícono de *Velocidad de Daga* de la Tienda; al pulsarlo tira el dagazo hacia el enemigo MÁS CERCANO. No usa la última dirección de apuntado: en touch no hay cursor que la deje apuntada. Reemplaza al botón flotante que seguía al mago, a pedido del propietario: *"ponerlo en otra posición más cómoda para el pulgar derecho"*. Lo que vivía en esa esquina —huevos, banco, deuda y objetivos— sube en bloque (ver `MobileHudSpace` y `Tools/sim_daga_esquina.py`) | Botón flotante pegado al mago (descartada: el botón de ataque se movía mientras el pulgar lo buscaba, y la mitad de las veces terminaba del lado del otro pulgar) |
| HUD móvil | Dos zonas de pulgares: movimiento abajo a la izquierda y acciones abajo a la derecha; acciones contextuales cerca del borde inferior | Otra distribución propuesta por el usuario |
| Editor de Unity | **CERRADO e IMPLEMENTADO: cartel de arranque "¿cómo vas a jugar?"** antes del idioma y de las ranuras (ver `InputModePrompt`). No es detección: es una elección, para poder probar el HUD móvil en la máquina donde se programa. La detección automática y las builds separadas quedan para después, a pedido del propietario | Probar solo en dispositivos físicos |

La recomendación prioriza paisaje, Android inicial, movimiento D-pad y apuntado por arrastre. Estos valores deben confirmarse o reemplazarse al abrir la Fase 0; el resto del plan depende de ellos.

---

## Auditoria de codigo para movimiento, arco y daga

Medido sobre `main` el 12/12/2026, con archivo y linea. Es la base de las
cuatro decisiones cerradas arriba.

### Los botones que hay que ANADIR al GUI

Son dos, no mas:

1. **Pad de movimiento** (abajo a la izquierda, dentro de Safe Area). Hace
   falta justamente porque el arco se queda con el toque libre del mapa: si
   caminar tambien fuera tocar el piso, cada paso seria un flechazo. El molde
   existe y esta probado - `BookEscortPad` dibuja cuatro flechas con
   `IPointerDownHandler`/`IPointerUpHandler`/`IPointerExitHandler`, y
   `BookEscortInput` guarda la direccion mientras el dedo este apoyado.

2. **Boton de daga que sigue al mago**, con icono de daga. Tambien tiene molde
   exacto: `SpiderEscapePrompt` ya es un boton que sigue al jugador
   (`follow = player`), vive en un `TopmostCanvas` y su `onClick` ya llama a
   `PlayerMelee.RequestSwing()`. `EnergyCenterShopButton` y `RabbitHealButton`
   hacen el seguimiento con `cam.WorldToScreenPoint(...)` por cuadro.

**El arco no necesita ningun boton.** Y eso no es una opinion de diseno: es que
su entrada entera son tres senales que el toque ya produce.

| Senal del arco | Donde se lee hoy | Que hace un dedo |
|---|---|---|
| A donde apunta | `PlayerAttack.GetAimDirection()` - `Camera.main.ScreenToWorldPoint(Input.mousePosition)` | En Android/iOS, `Input.mousePosition` ES la posicion del toque primario |
| Empieza a cargar | `Input.GetMouseButtonDown(0)` | El toque primario lo emula |
| Dispara | `Input.GetMouseButtonUp(0)` | Al levantar el dedo |
| "No, eso era un boton del HUD" | `PointerOverUi.BlocksAttack()` | Ya separa "interfaz para pulsar" de "interfaz que solo tapa" |

`PointerOverUi` es, tal cual, la regla que pidio el propietario ("si no choca
con otro hud item"): distingue un boton de la Tienda -que si frena el disparo-
de un rectangulo que esta ahi para tapar.

### El punto donde entra el movimiento

`PlayerController.Update` lee `Input.GetAxisRaw` y, tres lineas despues, ya
tiene una puerta para una direccion que viene de botones:

    moveInput.x = Input.GetAxisRaw("Horizontal");
    moveInput.y = Input.GetAxisRaw("Vertical");
    if (PlayerInputLock.IsLocked) moveInput = BookEscortInput.Current;

El pad movil entra por el mismo lugar, con una diferencia que importa: el del
libro PISA los ejes y solo trabaja con el candado puesto; el movil tiene que
SUMARSE a los ejes en el juego normal, sin candado. Y va igual de arriba, antes
de `RiftCurse.TransformInput`, para que los controles invertidos inviertan
tambien el pad - si entrara despues, el pad seria una forma de escaparle a la
maldicion.

### La daga ya sabe apuntar al mas cercano

`PlayerMelee` tiene las dos mitades de lo pedido y nunca se juntaron:

- `RequestSwing()` pide un dagazo desde codigo (hoy lo usa
  `SpiderEscapePrompt`), pero la direccion sale de `GetAimDirection()`, o sea
  del mouse.
- `TryAutoAttack()` apunta con `FindNearestGoblinInRange(range)` y
  `EnemyTargeting.GetHealth`, que es exactamente "el enemigo mas cercano al
  player".

O sea que el boton tactil no necesita logica nueva de punteria: necesita que la
peticion de dagazo pueda traer su propia direccion.

### Los tres bloqueadores reales, medidos

1. **`PointerOverUi` es de un solo dedo.** Usa `Input.mousePosition` y
   `EventSystem.current.IsPointerOverGameObject()` sin `pointerId`. Con dos
   dedos -uno en el pad y otro cargando el arco- la pregunta se contesta sobre
   el dedo equivocado: el que esta apoyado en el pad haria que el otro no pueda
   disparar. Es el primer trabajo de la capa tactil, y la API para arreglarlo ya
   existe (`IsPointerOverGameObject(int pointerId)`).

2. **El Canvas no escala.** La escena tiene UN solo `CanvasScaler` y esta en
   `ConstantPixelSize` (referencia 800x600, sin usar). En un telefono de 1080
   de ancho, un icono de HUD de 32 px mide menos de 2 mm - contra los 48 dp
   (~9 mm) que pide el principio 6 de este plan. La buena noticia es que hay un
   solo punto que arreglar: `TopmostCanvas` COPIA `uiScaleMode`, `scaleFactor`,
   `referenceResolution` y `matchWidthOrHeight` del Canvas del juego a cada
   Canvas que crea, asi que cambiarlo ahi arregla toda la familia de una vez.

3. **Las filas de habilidades del HUD tienen `Button` sin nada cableado.** Lo
   documenta el propio `AbilitiesHudIconStyler.AddClickGlow`: "hay filas con un
   Button que quedo ahi sin nada cableado en su OnClick (solo 3 habilidades
   tienen metodo de activacion)". Las que si se pueden pulsar son las que se
   etiquetan con `ClickableAbilityRow` (Cobra, Varita de Curacion, Sombra) y las
   de interruptor de `SwitchableAbilityButtons`. El resto solo responde a su
   tecla.

### Compatibilidad tactil de habilidades y tienda

**La tienda, si.** La escena trae un `EventSystem` con `StandaloneInputModule`
(que en Unity 2019 procesa toque además de mouse; `TouchInputModule` esta
obsoleto y no hace falta), un `GraphicRaycaster` y 76 `Button` de UGUI.
`QuickShopBar`, `ShopPanelUI`, `EnergyCenterShopUI` y `ShopRowListBuilder`
construyen filas con `Button` y `onClick`, y la barra sin pausa ya decide con
`refs.button.interactable`. Un toque sobre esos botones los activa sin tocar
codigo. Lo unico que les falta es TAMANO (bloqueador 2).

**Las habilidades, a medias.** Estas cuatro no tienen hoy ninguna ruta que no
sea el teclado, y necesitan boton propio en movil:

| Habilidad | Tecla | Script |
|---|---|---|
| Dash | Space | `DashAbility` |
| Lluvia de Meteoros | Q | `MeteorRainAbility` |
| Ventisca Helada | F | `IceBlizzardAbility` |
| Cetro Persuasivo | C | `ScepterAbility` |

Y ademas quedan sin ruta tactil: el cambio de flecha (Tab), todas las
interacciones de mundo con E (cofre, estante, Centro, puertas, libros), el
dagazo manual (clic derecho - lo cubre el boton nuevo) y los colocadores de
trampas (confirmar con clic, rotar con R/Q/E, cancelar con Escape).

---

## Fase 0 — Cerrar alcance y auditar escenas

### Objetivo

Fijar plataformas, orientación y controles primarios; ubicar el Canvas real, sus CanvasScaler, EventSystem, resolución de referencia, escenas iniciales y el contenido exacto que debe entrar en la primera versión móvil.

### Trabajo

- Confirmar la tabla de decisiones anterior.
- Localizar la escena inicial de menú, selección de idioma/dificultad/ranura, gameplay y escenas/transiciones de minijuegos.
- Auditar CanvasScaler, anchors, fuentes, sorting, safe area, EventSystem y módulos de input de las escenas. No asumir que una UI creada por código comparte el mismo Canvas o escala.
- Inventariar inputs directos por contexto: gameplay, preview/libro, cada minijuego, colocadores, pausa, tiendas, diálogos y configuración.
- Revisar cómo se bloquea el input al cambiar de escena, cerrar el libro, morir o abrir una ventana.
- Determinar qué interacciones ya tienen botón UGUI y cuáles son solo tecla/mouse; identificar APIs públicas que puedan invocarse sin duplicar lógica.
- Definir si la primera build móvil incluye todos los minijuegos actuales o si alguno queda declarado temporalmente no compatible. La recomendación es incluirlos todos antes de llamar al juego “jugable en móvil”.

### Criterio de salida

- Las decisiones están registradas en este archivo.
- Hay una matriz de escenas, canvases y acciones de input, con responsable/script y ruta táctil prevista.
- No se cambia todavía lógica de combate ni escenas.

---

## Fase 1 — Capa táctil común y ciclo de vida de controles

### Objetivo

Crear un puente acotado entre eventos UGUI táctiles y los puntos de entrada del gameplay, sin convertir todo el proyecto a otro sistema de input.

### Trabajo

- Crear un servicio/runtime táctil de gameplay, por ejemplo `MobileGameplayInput`, con estado para movimiento, apuntado, inicio/fin de carga y petición de daga. Los nombres finales deben seguir la convención de scripts existente.
- Mantener las señales por separado: `Touch` no equivale automáticamente a `MouseButton`; un control debe declarar qué acción solicita.
- Registrar `pointerId` para cada gesto. Aceptar dos o más dedos simultáneos sin que un dedo suelte el estado de otro.
- Al deshabilitarse un control o cambiar de modo, liberar su puntero; al pausar, abrir panel modal, comenzar diálogo, morir o cambiar escena, limpiar los estados mantenidos.
- Integrar las puertas `PlayerInputLock`, `AllowsMovement`, `SaveSlotPanel.IsNamingRun`, `PointerOverUi` y bloqueos de panel. Evitar una segunda lógica de pausa/input lock.
- Crear helper de `SafeArea` para el Canvas raíz táctil y decidir cómo responde al CanvasScaler existente. Los botones usan anchors y márgenes relativos, no coordenadas fijas 1280×720.
- Detectar la plataforma táctil en builds móviles. En Editor, permitir simulación configurable que no cambie la ejecución desktop normal.
- No crear un EventSystem duplicado si la escena ya tiene uno; comprobar que los botones existentes reciben touch mediante el módulo actual.

### Criterio de salida

- El servicio informa estado de toque y se libera correctamente en Up, Exit, Disable, Pause y cambio de escena.
- No activa gameplay por taps sobre UI y no altera la entrada de PC.

---

## Fase 2 — HUD táctil de movimiento

### Objetivo

Permitir caminar por el mapa usando un pad siempre disponible durante el gameplay normal.

### Trabajo

- Reutilizar `BookEscortPad` como referencia de estilo, dibujo de flechas y eventos Down/Up/Exit; no convertir la preview completa del jugador en un control de mundo.
- Construir el pad en el Canvas de gameplay como un componente móvil separado, en la parte inferior izquierda dentro de Safe Area. El tamaño táctil debe ser mayor que los botones de la mini-preview.
- Ingresar la dirección al punto existente de movimiento de `PlayerController` sin saltar `RiftCurse.TransformInput`, `PlayerInputLock.AllowsMovement`, el sistema de cuadricula, obstáculos ni animaciones.
- Permitir diagonales según decisión de Fase 0. Si son cuatro botones, las pulsaciones simultáneas deben combinar ejes y el Up de un botón no debe borrar el eje que mantiene otro dedo.
- No mostrar el pad sobre menus, ranuras, diálogo, game over, ventanas de libros que exigen quedarse junto al libro ni menús de pausa.
- Durante minijuegos, conservar el pad pequeño de la preview si ese contexto lo permite; no mostrar dos pads para el mismo jugador.
- Marcar visualmente la dirección activa sin tapar demasiado escenario; usar el mismo pixel art oscuro/translúcido de la UI ya existente.

### Criterio de salida

- El jugador camina en cuatro direcciones y diagonales si se aprobaron, se detiene al levantar el dedo y nunca queda moviéndose por un dedo cancelado.
- Cuadricula, paredes, huecos, control de movimiento y bloqueo de input mantienen su comportamiento actual.

---

## Fase 3 — Apuntar, arco, flechas y daga

### Objetivo

Traducir el control de combate a dos pulgares conservando cada mecánica de arma.

### Trabajo

- Diseñar una zona de puntería/ataque en el lado derecho de pantalla, dimensionada para no invadir la zona de movimiento ni botones de HUD.
- Con el diseño recomendado, Down inicia la acción de arco, el drag actualiza el vector de aim y Up suelta la flecha. La dirección debe convertirse a mundo usando la cámara principal y permanecer estable aunque cambie la resolución.
- Adaptar `PlayerAttack` para obtener aim y estado de carga desde teclado/mouse o el adaptador táctil. No alterar carga máxima, disparo, munición, arco normal, flechas especiales, flechas Tridente ni Crossbow Automático.
- Si se aprueba stick derecho + botón, el stick solo entrega dirección y el botón reproduce exactamente los estados Down/Hold/Up que ya usa el arco.
- Mantener el comportamiento de Crossbow Automático: disparo por toque de acuerdo con el ciclo actual, sin convertirlo en una carga manual.
- Agregar botón dedicado de daga que invoque `PlayerMelee.RequestSwing` y suministre el aim táctil; no crear daño, cooldown o barrido paralelo.
- Agregar botón Cancelar carga (equivalente a Escape) para los casos en que el jugador quiera conservar el disparo cargado; ocultarlo si no hay carga.
- Agregar botón de ciclo de flecha equivalente a TAB. Mantener tipo, orden personalizado, munición disponible y reglas de flechas agotadas.
- `PointerOverUi` debe aceptar el pointerId/posición del toque relevante para no confundir la zona de apuntado con los botones de compra, HUD o reparación de espejos.
- Evitar doble acción si el mismo touch genera PointerClick y el sistema antiguo lo interpreta como mouse.

### Criterio de salida

- Mantener, arrastrar y soltar produce una flecha desde la dirección táctil correcta; dagger y ciclo de flecha funcionan una vez por activación.
- Todas las rutas de combate de PC permanecen intactas.

---

## Fase 4 — Interacciones, habilidades y controles generales de gameplay

### Objetivo

Dar acceso táctil a las acciones que hoy dependen de teclado, sin replicar sus reglas.

### Trabajo

- Crear un botón contextual de interacción que aparezca solo al acercarse a un objeto que realmente permita actuar: libro, bookshelf, Centro, candelabro, cofre, puerta, palanca, trampa, espejo y demás objetivos confirmados en Fase 0.
- El botón debe llamar al mismo método que usa la interacción de teclado o el botón UGUI existente. Si dos objetos cercanos compiten, respetar el dueño/prioridad ya existente y ejecutar solo uno.
- Conservar el botón de interacción de libros y su estado contextual (abrir/reanudar); no hacerlo funcionar a través de paredes o fuera de rango.
- Mantener botones de habilidades activables existentes. Reposicionarlos o adaptar sus hitboxes para móvil sin cambiar cooldown, requisito o acción.
- Para habilidades de tecla, mostrar botones táctiles solo cuando la habilidad está desbloqueada, disponible y es realmente activable con clic. No mostrar botón de activación para pasivas automáticas.
- Agregar botones móviles para pausa, cambio de flechas y otros atajos imprescindibles que no tengan alternativa visual. No reproducir botones debug.
- Trampas y colocadores: exponer confirmar, rotar y cancelar mediante iconos contextuales cuando corresponda; bloquear el pad de disparo durante preview/placement.
- Evitar que una pulsación de confirmar placement dispare una flecha, y que el clic de una ventana de tienda se traduzca en ataque.

### Criterio de salida

- Toda acción necesaria para jugar un piso completo tiene equivalente táctil, con visibilidad contextual y una única activación.

---

## Fase 5 — Libros, preview viva y minijuegos

### Objetivo

Hacer completables con touch todos los desafíos y la pelea que sigue corriendo detrás del libro.

### Trabajo

- Auditar por minijuego el input concreto: movimiento, daga/ataque, salto, rotación/selección de piezas, compra, pausa, reanudar, abandonar y confirmar resultado.
- Reusar el pad táctil de movimiento para el Centro/jugador según el modelo del minijuego. No enviar el mismo gesto al minijuego y al mundo a la vez.
- Revisar al menos `BalanceMiniGame`, `AshBridgeMiniGame`, `CircuitCodeMiniGame`, `AscentMiniGame` y `MedkitRushMiniGame`, además de minijuegos nuevos presentes al implementar.
- Reemplazar acciones de teclado/mouse estrictamente necesarias por botones o gestos touch equivalentes; mantener mouse/teclado disponibles en escritorio.
- Circuitos y tableros deben aceptar tap y, si su mecánica conecta piezas, drag touch sin exigir precisión de mouse; zonas clicables deben tener hitboxes cómodas y feedback de pieza seleccionada/conectada.
- Ascent: convertir el click para saltar a botón táctil o tap en un área claramente separada de pausa/salida. No dejar que el tap que cierra una ventana también salte.
- MedkitRush y AshBridge: tener controles direccionales mantenidos; dagger/ataque como botón con la misma dirección de aim requerida por el juego.
- Preview: mantener el botón azul de pausa/reanudación independiente. No permitir que tocar toda la imagen pause o cierre si la regla actual lo prohíbe.
- PlayerPreviewWindow/BookEscortPad siguen ocultándose cuando el libro exige permanecer junto al bookshelf; no ofrecer movimiento que rompa alcance de interacción.
- Interacciones del libro: iniciar/reanudar/salir en touch según sus botones actuales; no cambiar el estado de victoria/checkpoint/abandono.
- Asegurar que UI del minijuego continúa interactiva durante cámara lenta/pausa conforme al flujo actual y que botones no se deshabilitan por `Time.timeScale`.

### Criterio de salida

- Cada minijuego puede iniciarse, jugarse, pausarse, reanudarse, abandonarse y ganarse con touch; la pelea real conserva los controles permitidos en preview.

---

## Fase 6 — Menús, HUD y adaptación a móviles

### Objetivo

Dejar todas las pantallas legibles y utilizables en dimensiones y safe areas reales.

### Trabajo

- Auditar HUD generado por código, CanvasScaler, resolución base y anchors de: HUD jugador, barras, ammo, minimapa, tienda, libro, diálogo, objetivo, pausa, selección de partida y game over.
- Crear capa de Safe Area para los elementos esenciales y ajustar layouts por anchors. Mantener la zona central de juego libre y usar los márgenes de pulgares para controles.
- Evitar arreglar una pantalla con coordenadas fijas que rompan otra resolución; probar relación 16:9, teléfono alargado 19.5:9/20:9 y tablet paisaje.
- Si paisaje queda fijo, usar el espacio extra de teléfonos alargados para márgenes/HUD, no estirar el mundo ni los sprites.
- Ajustar sólo el tamaño y distribución táctil, no reducir ilegiblemente fuentes pixel ni cambiar escalas de sprites del gameplay.
- Revisar en orientación elegida la barra de salud, ammo selector, objetivos, alertas de ronda, cartas de maldiciones, prompts de interacción, HUD del Centro y botones de tienda/pausa.
- Confirmar que no se superpongan joystick/D-pad, controles de arco, daga, habilidades, minimapa y botones del sistema.
- Revisar modo pantalla completa, rotación, reanudación desde background y foco perdido; limpiar gestos al recibir `OnApplicationPause`/cambio de foco.

### Criterio de salida

- Ningún control esencial queda oculto por el dispositivo y los menús existentes son legibles y tocables en los tamaños de pantalla acordados.

---

## Fase 7 — Persistencia de preferencia y accesibilidad táctil

### Objetivo

Conservar las preferencias de usuario y añadir ajustes útiles sin tocar el balance de combate.

### Trabajo

- Guardar en preferencias locales, no en el progreso de la ranura, opciones como opacidad/tamaño de controles, posición si se permite personalizar y vibración si se aprueba.
- Añadir modo zurdo invirtiendo zonas de movimiento y ataque si resulta sencillo y no afecta HUD esencial.
- Añadir ajuste de sensibilidad de apuntado y tamaño de hitbox solamente si Fase 0 aprueba opciones configurables. La sensibilidad no debe alterar el alcance de flecha.
- Mantener restauración segura de valores default al limpiar ajustes; no modificar datos de partida ni guardados viejos.
- No añadir vibración, orientación, permiso o popup del sistema sin confirmar que el proyecto realmente lo necesita.

### Criterio de salida

- Preferencias táctiles sobreviven reinicio de app, no se mezclan con los saves y tienen valores predeterminados seguros.

---

## Fase 8 — Builds y matriz de regresión móvil

### Objetivo

Preparar una build reproducible y comprobar que la capa táctil no rompe escritorio ni progresión.

### Trabajo

- Confirmar plataforma y módulos instalados en Unity. Android primero si esa recomendación se confirma; dejar iOS como build posterior si no hay provisioning/equipo Mac disponible.
- Configurar identificador, nombre, orientación, iconos, versión y API de plataforma únicamente con valores confirmados por el propietario. No inventar identificadores de tienda, firma ni secretos.
- Revisar calidad y rendimiento en teléfono de gama baja acordado: FPS estable, no render textures nuevas por cada frame, no buscar objetos por frame, no instanciar UI/partículas continuamente por touch.
- Mantener la versión desktop: comprobar WASD, mouse, TAB, clic de carga, dagger, Escape, editor y navegación por menús.
- Comprobar en dispositivo: simultaneidad de movimiento+apuntado; mantener/arrastrar/soltar y cancelar; taps rápidos; dedos que salen de botones; cambiar de app con botón sostenido; rotación/safe area; pause y reanudar.
- Recorrer: tutorial, primer combate, recoger flechas, libro, cada minijuego, tiendas, interacción bookshelf, trampas, pausa, muerte/respawn y cambio de piso.
- Verificar diferentes velocidades/relaciones de pantalla y una sesión larga para detectar estados táctiles que se queden pegados.
- Registrar errores, video/capturas, modelo/resolución y pasos de reproducción; corregir antes de marcar fase completa.

### Criterio de salida

- Build instalada en dispositivo real completa el flujo acordado sin bloqueos táctiles ni regresiones de escritorio; las plataformas aún no probadas permanecen identificadas como no validadas.

---

## Orden de implementación recomendado

1. Confirmar Fase 0 y modificar este plan si el usuario prefiere otro control.
2. Implementar fases 1 y 2; validar movimiento y ciclo Down/Up/Exit.
3. Implementar fase 3; validar arco, Crossbow, dagger y cambio de flechas.
4. Implementar fase 4 para completar el loop principal de gameplay.
5. Implementar fase 5 y probar cada minijuego por separado.
6. Hacer fase 6 después de ubicar todos los controles reales, no antes.
7. Añadir fase 7 solo con opciones de accesibilidad confirmadas.
8. Completar fase 8 en la plataforma acordada.

No combinar fases en un único cambio grande. Cada fase debe terminar con revisión de diff, revisión manual del estado de input y pruebas en Unity/dispositivo antes de avanzar.

## Definition of Done global

- El juego puede controlarse enteramente con touch en la plataforma acordada, incluyendo la pelea, libros, interacciones y todos los minijuegos declarados compatibles.
- El movimiento se mantiene mientras el dedo está abajo y cesa de forma fiable al levantarlo/cancelarlo.
- Arco, Crossbow y daga conservan mecánicas, dirección, potencia, daño, cadencia y munición actuales.
- Los botones táctiles no disparan acciones de mundo por debajo ni activan dos acciones a la vez.
- Pausa, overlays, input locks, preview y cambios de escena liberan correctamente todos los gestos mantenidos.
- HUD y controles quedan en Safe Area y funcionan en las relaciones de aspecto acordadas.
- Teclado y mouse siguen funcionando en desktop, y el proyecto no requiere el nuevo Input System si no se aprueba la migración.
- La matriz de dispositivos registra qué plataformas/resoluciones fueron realmente probadas y cuáles no.
