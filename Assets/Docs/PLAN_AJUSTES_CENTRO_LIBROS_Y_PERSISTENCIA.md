# Plan de ajustes del Centro, libros y persistencia

Este documento convierte nueve pendientes de gameplay/UI en prompts autocontenidos para implementarlos de uno en uno. Cada prompt pide auditar primero el código actual, hacer solo el cambio indicado y sus dependencias imprescindibles, y comprobar las regresiones señaladas. No implementar todos los puntos en una sola fase.

## Orden recomendado

| Orden | ID | Pendiente | Dependencia principal |
|---:|---|---|---|
| 1 | C01 | Atracción inteligente del Centro | Movimiento, pathfinding y terreno |
| 2 | C02 | Respawn centrado al caer en hueco | Estado seguro y tilemaps; revisar el arreglo vigente antes de tocarlo |
| 3 | C03 | Daño por impacto al rodar con impulso de daga | Física/rodamiento y daño de enemigos |
| 4 | B01 | Cámara lenta solo para gameplay real | Arbitraje de tiempo y reloj del minijuego |
| 5 | B02 | Reubicar progreso dentro de la página del minijuego | Layout de `BalanceMiniGame` |
| 6 | B03 | Indicadores en preview: cámara lenta, vida y ronda | `PlayerPreviewWindow`, HUD y estado de tiempo |
| 7 | B04 | Regresar al Centro al libro si lo desplazan mientras lee | Estado absorbido/lectura y movimiento seguro |
| 8 | L01 | Rediseño de bookshelf, conteo y entrega por proximidad | `Bookshelf`, `KnowledgeBookPickup`, victoria/entrega y candados |
| 9 | S01 | Persistir candelabros encendidos al cargar | `CandelabraProgress`, `SaveSlots`, generación de zonas oscuras |

Los puntos B01–B04 comparten el estado del libro/minijuego. Mantener el orden ayuda a separar el reloj global, el acomodo de controles y el comportamiento del Centro. C01–C03 son independientes de esa interfaz y no deben esperar que se implemente nada de libros.

---

# Fase C — Movimiento y contacto del Centro

## C01 — Atracción inteligente del Centro hacia el jugador

### Prompt para implementar

Audita cómo se activa la habilidad de atraer al Centro, dónde se decide su objetivo, y cómo se desplaza ahora con su fuerza de imán. Revisa `EnergyCenterEffects`, `EnergyCenterProgress`, `GridPathfinder`, `LavaTerrain`, `HoleSupport` y los sistemas de obstáculos dinámicos antes de cambiar movimiento.

Cuando la atracción está activa y el Centro persigue al jugador, debe elegir una ruta transitable alrededor de paredes, estantes, cajas, puertas, trampas u otros bloqueos que impidan avanzar en línea recta. Conserva la sensación de fuerza magnética en el desplazamiento, pero combina esa fuerza con una ruta que lo guíe alrededor de la geometría; que no intente empujar indefinidamente contra el obstáculo ni se quede congelado. Debe recalcular cuando cambie la ruta, el objetivo o una celda se bloquee, sin búsqueda pesada cada frame.

Usa el pathfinder y las reglas existentes del proyecto. El Centro debe seguir evitando paredes, huecos, lava y peligros según sus reglas vigentes. Si no existe ruta, esperar o hacer un intento controlado y volver a buscar cuando el escenario cambie; no atravesar obstáculos, teletransportarse ni oscilar entre rutas equivalentes. Mantén el interruptor de la habilidad, las velocidades y el comportamiento de rodamiento cuando la atracción está apagada.

### Límites

- No sustituir el movimiento general del Centro ni cambiar su física de daga/goblins.
- No modificar el pathfinding de enemigos como efecto secundario.
- No crear una segunda habilidad o un sistema global de navegación paralelo.

### Criterio de salida

Con la habilidad activa, el Centro rodea obstáculos y llega al jugador por una ruta segura; sin ruta, no se traba ni se teletransporta. Al apagarla conserva el comportamiento previo.

---

## C02 — Reaparecer al centro de una loseta segura después de caer en hueco

### Prompt para implementar

Audita el ciclo de caída y reanimación del Centro, el punto guardado como última posición segura y el código actual de `EnergyCenterEffects` que centra esa posición en una celda. Revisa `HoleSupport`, `HoleFall`, `LavaTerrain`, `GridPathfinder` y el comportamiento en mapas generados. Antes de editar, comprueba si ya existe un ajuste reciente para este problema y parte de ese estado; evita duplicar soluciones.

Cuando el Centro muera por caer en un hueco y sea revivido, debe aparecer en el centro geométrico de la loseta de piso segura por la que venía antes de perder apoyo, no en el último punto continuo junto al borde. Guarda/deriva una celda de apoyo válida antes de iniciar la caída y usa su centro de mundo al reaparecer. Si esa celda ya no es transitable, está ocupada, es hueco/lava o no admite el radio completo del Centro, busca la loseta segura más cercana y céntralo allí.

Usa los tilemaps y la conversión `WorldToCell`/`GetCellCenterWorld` del grid real. Maneja correctamente raíz con padre/transform local: el centro de celda calculado está en mundo y debe convertirse a local solo al asignarlo cuando corresponda. Valida el cuerpo completo con las reglas existentes de seguridad, no solo un punto central.

### Límites

- Solo aplicar el nuevo destino cuando la causa de muerte del Centro sea la caída al hueco.
- Mantener ubicación y comportamiento de reanimación para otras causas de muerte.
- Evitar un ciclo de respawn y caída inmediata; respetar inmunidad y efectos actuales.

### Criterio de salida

Después de caer, el Centro reaparece centrado en una loseta segura, alejado del borde lo suficiente para que su cuerpo quede apoyado. No reaparece sobre hueco, pared, objeto sólido, lava ni peligro y no cambia el respawn por otras causas.

---

## C03 — El Centro hace daño al enemigo que golpea mientras rueda con impulso

### Prompt para implementar

Audita la velocidad de rodamiento del Centro, el impulso reciente que recibe de la daga del jugador, las colisiones y el sistema de daño de enemigos. Revisa `EnergyCenterEffects`, `HitFeedback`, `Health`, los colliders del Centro y `GoblinAI` para identificar la forma más directa de registrar un contacto real.

Cuando el Centro ruede con velocidad suficiente por un impulso reciente de la daga del jugador, daña a los enemigos hostiles con los que choque, con una magnitud comparable a un golpe de daga y respetando la mejora/daño que ya corresponda al ataque. El daño debe depender del contacto físico y de la velocidad relevante, no de estar simplemente cerca. Aplica un cooldown o registro por enemigo para que un solo roce sostenido no cause daño ilimitado en cada frame, y evita reentradas/daño duplicado si collider y trigger reportan el mismo impacto.

Resuelve los enemigos por componente/identidad, excluyendo jugador, Centros, aliados convertidos o en proceso de conversión, libros, huevos, cajas y demás elementos neutrales. Reutiliza `Health.TakeDamage` y la fuente/feedback apropiados. Conserva el empuje, rebote y pérdida progresiva de velocidad del Centro.

### Límites

- No cambiar el daño que hace directamente la daga del jugador.
- No hacer que el Centro dañe por rodamiento normal de baja velocidad si no hay un impulso reciente válido de daga.
- No dañar objetivos neutrales ni cambiar daño de colisiones de otros actores.

### Criterio de salida

Una embestida rodante reciente del Centro daña una vez por contacto/cooldown a enemigos hostiles; el daño se detiene al perder velocidad o pasar el cooldown y no afecta aliados ni objetos neutrales.

---

# Fase B — Minijuego y vista del gameplay

## B01 — Cámara lenta solo para el gameplay real mientras el minijuego está abierto

### Prompt para implementar

Audita `GameplayTimeScale`, los propietarios de sus solicitudes, `ShadowCloneAbility`, `AbilityBookWindow`, `BalanceMiniGame` y los scripts del desafío. El requisito es separar relojes: el gameplay real alrededor del libro debe funcionar a cámara lenta mientras el minijuego de libro está abierto y la habilidad defensiva de la Sombra está activa; la física, movimiento, cronómetros y animaciones del minijuego deben avanzar a velocidad normal. La interfaz debe seguir respondiendo con normalidad.

No basta con que la cámara parezca moverse lento: identifica todas las actualizaciones y coroutines que pertenecen al minijuego (bola, obstáculos, temporizadores, meteoritos, animaciones, progreso y pausa/reanudación). Si el proyecto mantiene `Time.timeScale` global a 1/3 para ralentizar enemigos y mundo, migra el reloj interno del minijuego a tiempo no escalado de forma consistente (`unscaledDeltaTime`, esperas realtime o un reloj de desafío propio); evita mezclar ambos relojes dentro de un mismo cálculo.

Limita la solicitud del modo defensa a Centro absorbido + ventana del minijuego abierta + habilidad activa. Al pausar/cerrar la ventana, ganar, abandonar, morir o cambiar escena, conserva la prioridad del arbitraje existente: una pausa modal prevalece y al volver a una ventana de minijuego activa la cámara lenta solo si el modo defensor sigue habilitado. El gameplay vuelve a velocidad normal cuando ya no aplica la solicitud.

### Límites

- No acelerar ni ralentizar la interfaz de Unity/UI.
- No modificar velocidad, dificultad, daño o cadencia de los actores para simular el tiempo lento.
- No volver a escribir `Time.timeScale` directamente desde la Sombra o el minijuego; usar el árbitro por propietario.
- No alterar el comportamiento normal de copia de acciones de la Sombra fuera del estado de defensa del minijuego.

### Criterio de salida

Con libro abierto, el mundo del gameplay corre a 1/3 mientras el desafío sigue a ritmo normal. Al pausar/cerrar o terminar, cada sistema recupera su reloj correcto y no se pisan las pausas de menú.

---

## B02 — Reubicar la barra de progreso que se tapa con pausa y salida

### Prompt para implementar

Audita el layout que construye `BalanceMiniGame`, especialmente `BuildProgressBar`, `BuildPauseButton` y `BuildExitButton`, y la escala/resolución del Canvas del libro.

Reubica la barra de progreso del minijuego a una franja libre más abajo dentro de la página (o al borde inferior de la página si esa es la zona más estable). Debe quedar completamente visible, sin superponerse con el botón de pausa, el botón de salir, la bola, los indicadores de peligro ni los textos del desafío. Mantén el mismo valor de progreso actual y su frecuencia de actualización; cambia solo layout/anchors/tamaño necesario.

Comprueba el layout con los controles visibles en estado normal, al pausar y al reanudar. La barra debe seguir mostrando el progreso actual de la sesión (incluido retroceso), conservar el estilo pixel art y mantenerse dentro del área de página con escalas/resoluciones distintas.

### Límites

- No cambiar la ecuación de progreso, checkpoint, victoria ni derrota.
- No quitar ni reducir controles para abrir espacio.

### Criterio de salida

Barra legible y visible durante juego y pausa, sin tapar ni quedar tapada por los botones de salir/pausa.

---

## B03 — Mostrar velocidad, vida del jugador y progreso de ronda en el preview

### Prompt para implementar

Audita `PlayerPreviewWindow`, `AbilityBookWindow`, `GameplayTimeScale`, `Health`, `RoundManager`/`WaveManager` y el HUD de ronda. Dentro del preview del gameplay real, cuando el minijuego esté abierto, mostrar tres indicadores pequeños y legibles: (1) icono de reloj/cámara lenta que confirme que el gameplay está ralentizado, (2) barra de vida del jugador y (3) barra de progreso de la ronda actual.

Reutiliza los valores vivos existentes: vida actual/máxima del componente `Health` y el progreso oficial de ronda (daño/vida total o la fuente real que ya use el HUD). El icono de tiempo debe reflejar la solicitud efectiva del modo de sombra/minijuego, no aparecer si el tiempo no está realmente ralentizado. Si el arbitraje de `GameplayTimeScale` no expone estado consultable, agrega una consulta de solo lectura por propietario/estado efectivo sin exponer ni permitir escrituras.

Diseña la superposición dentro del marco del preview, con contraste pixel art y sin tapar la silueta del jugador ni impedir ver amenazas. Actualiza valores a frecuencia razonable y libera listeners/referencias al cerrar la preview. El valor debe mantenerse coherente al recibir daño, sanar, avanzar la ronda, pausar, reanudar, cerrar el minijuego o apagar el modo defensor.

### Límites

- No mostrar una copia desfasada de barras de HUD; usar los estados reales.
- No cambiar la vida, progreso de ronda, cámara secundaria ni interacción de clic/hover del preview.
- El indicador de cámara lenta describe el gameplay, no la velocidad del minijuego.

### Criterio de salida

El preview indica con claridad si el mundo está lento y enseña vida y progreso actual de ronda; los datos se actualizan y desaparecen limpiamente al cerrar.

---

## B04 — Si golpean al jugador mientras lee, devolverlo a la loseta del libro

### Prompt para implementar

Audita el estado de lectura/absorción en `KnowledgeBookPickup`, `EnergyCenterEffects`, `AbilityBookWindow`, `PlayerInputLock`, el flujo de cierre/pausa y los mecanismos que aplican knockback al jugador. Mientras el Centro esté absorbido y el minijuego del libro abierto, el jugador representa que está leyendo junto al libro; actualmente un golpe puede moverlo a otra loseta y dejarlo apartado del libro.

Conserva el daño y feedback normales del golpe, pero cuando el desplazamiento/knockback termine (o en el momento seguro que use la física actual), devuelve al jugador a la loseta de piso asociada al libro/posición de lectura. Hazlo mediante movimiento seguro y validando el collider completo contra paredes, obstáculos, huecos, lava y peligros; no teletransportar a través de geometría ni alterar la posición del libro o del Centro absorbido. Evita luchar contra el knockback reposicionándolo cada frame: define claramente el fin del empuje y un único retorno idempotente.

Si la posición original del lector está ocupada o ya no es segura, busca una celda transitable cercana alrededor del libro y conserva allí al jugador. Respeta muerte/respawn: no devolver un cadáver, no interferir con inmunidad, ni expulsar al Centro del libro. En pausa/cierre, mantener la regla que corresponda al flujo de libro existente.

### Límites

- No hacer invulnerable al jugador por leer ni cancelar el daño de enemigos.
- No alterar knockback general fuera del estado de lectura del libro.
- No crear una interacción que saque/reinicie el minijuego.

### Criterio de salida

Un golpe aún daña y desplaza al jugador normalmente durante su resolución, pero al finalizar este vuelve a una loseta segura junto al libro. Centro y desafío continúan en su estado correcto.

---

# Fase L — Archivo de libros y candados

## L01 — Rediseñar bookshelf, mostrar libros desbloqueados y entregar por proximidad

### Prompt para implementar

Audita `Bookshelf`, `BookshelfSpriteFactory`, `BookshelfArchive`, `BookshelfArchiveWindow`, `KnowledgeBookPickup`, `AbilityBookProgress` y `LevelExitDoor`. El estante debe tener un diseño mejor integrado con el cofre moderno/libros actuales. Cuando el jugador se acerque, mostrar una leyenda que indique cuántos libros/minijuegos requeridos están desbloqueados o ya vencidos, usando el font pixel y el estilo de los prompts de interacción vigentes.

La llegada del libro seguidor al bookshelf debe resolverse por proximidad comprobada por código, no por colisión física como condición de entrega. Revisa el flujo actual de `KnowledgeBookPickup.TryStartDelivery` y `BookDeliveryRange`: conserva la animación de acercamiento, el slot estable, la portada correcta y `Delivered` idempotente. Asegura que el libro se registre/coloque cuando entra en rango aunque no haya contacto entre colliders; si el sistema actual ya lo hace así, identifica por qué no se cumple en la escena y corrige solo esa causa.

La misma leyenda de progreso de libros debe estar disponible cerca de los candados/salida para que el jugador entienda cuántos faltan y qué falta para abrirlos. Reutiliza una función común para contar y redactar requisitos, pero adapta el texto al contexto del estante o candado. Mantén separados los estados de minijuego vencido (`Completed`), libro entregado (`Delivered`), llave insertada y candado abierto. No presentar una entrega como victoria ni desbloquear un candado si faltan sus requisitos reales.

### Límites

- Mantener una sola instancia visual de cada libro entregado; guardado/carga no deben duplicarlo.
- No modificar reglas de victoria, llaves, candados ni el número de minijuegos requeridos.
- No cambiar el pathfinding/huella sólida del bookshelf salvo lo necesario para el rediseño visual, prompts y la entrega por proximidad.

### Criterio de salida

El bookshelf tiene una apariencia mejorada; su proximidad informa el número/estado de libros; los candados explican el avance pendiente con la misma tipografía; el libro seguidor se entrega por rango sin requerir colisión y solo una vez.

---

# Fase P — Luz y guardado

## S01 — Persistir candelabros encendidos en cada ranura

### Prompt para implementar

Audita `Candelabra`, `CandelabraProgress`, `DarkZone`, `DarkLight`, `ProceduralLevelGenerator`, `SaveSlots` y la estructura `SaveData`. El proyecto ya registra candelabros encendidos en `CandelabraProgress` y los candelabros consultan ese estado al construirse; confirma el alcance/ID por piso y localiza por qué el estado se pierde al cargar un guardado. En particular, verifica si `SaveSlots.Capture/Restore` incluye `ExportLit/ImportLit`: la inspección actual no encontró esa integración.

Añade la persistencia por ranura usando el patrón de serialización existente. Al guardar, exportar los IDs encendidos; al cargar, importar ese conjunto antes de que el nivel procedural construya las zonas y candelabros. Si se carga un slot antiguo sin el campo, limpiar el estado de memoria para no heredar candelabros de otra ranura; el slot antiguo debe seguir cargando normalmente y los candelabros quedan apagados salvo que exista una migración explícita y fiable.

Preserva el ámbito por piso (`LevelScopedId`) para que las coordenadas repetidas en niveles distintos no se confundan. Al reconstruir el mapa, cada candelabro correspondiente debe nacer encendido y apagar su `DarkZone`/niebla, conservar luces, sprites y efectos correctos. `Empezar de Nuevo` debe limpiar los datos con el mecanismo existente (`CandelabraProgress.ResetAll`) sin borrar el estado de otra ranura accidentalmente.

### Límites

- No persistir por escena ni usar nombres de GameObject como ID.
- No cambiar costes, interacción, iluminación ni generación de zonas oscuras.
- No guardar un estado global compartido entre ranuras.

### Criterio de salida

Encender uno o más candelabros, guardar, cerrar/cargar la misma ranura y confirmar que las zonas continúan iluminadas. Cargar otra ranura no hereda la luz; los slots antiguos siguen siendo compatibles.

---

## Revisión común antes de cerrar cada punto

- Revisar la implementación actual, no inferir comportamientos solo por nombres de clase.
- No editar pendientes vecinos salvo una dependencia imprescindible y claramente explicada.
- Mantener las reglas existentes de seguridad: identidad por componentes/IDs, terreno por tilemaps, y estados de libro separados.
- Revisar muerte, pausa, reanudación, victoria/abandono, cambio de piso y guardado/carga cuando apliquen.
- Inspeccionar errores de compilación que introduzca el cambio. La prueba visual final se hace en Unity; la inspección estática no la reemplaza.
- En la petición de implementación, ejecutar el prompt del ID solicitado; no quedarse solo en auditoría ni avanzar al siguiente ID.
