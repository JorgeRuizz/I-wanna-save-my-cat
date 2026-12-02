# Plan de desarrollo — Minijuego 2: El puente de ceniza

**Estado:** implementación estática completada con las decisiones aprobadas; pendiente de revisión visual y de juego en Unity.  
**Alcance:** convertir el minijuego de índice `1` —el segundo para el jugador— de ficha provisional a desafío jugable dentro del libro.  
**Regla de trabajo:** las fases 0–7 se implementaron consecutivamente en una sola solicitud. Las observaciones de prueba se tratarán después como correcciones puntuales, sin volver a detener la integración entre fases.

## 1. Resultado propuesto

El Centro de Energía explora un laberinto de pasillos de piedra sobre lava. Cada losa que pisa empieza a agrietarse, avisa antes de ceder y termina hundiéndose. El jugador combina correcciones suaves con WASD y golpes de daga apuntados para dirigir una esfera con inercia. En tres ramales apartados encuentra las cifras del segundo candado, debe recordarlas en el orden marcado y alcanzar el terminal de salida.

La carátula existente de **El puente de ceniza** ya muestra losas, lava y brasas. Se conserva como identidad visual, sin rediseñarla como parte de esta corrección. El tablero jugable debe seguir la perspectiva cenital y el pixel art del juego; no se convierte en una plataforma lateral.

### Hilo temático de la trilogía de los candados

Los tres desafíos pueden formar una progresión temática: **El peso del mundo** enseña equilibrio y contrapesos; **El puente de ceniza** enseña a encontrar y recordar la clave del segundo candado; **La órbita del umbral** trata de alinear anillos o discos para abrir el último mecanismo. Estos nombres describen el concepto de la trilogía y no cambian por sí solos los títulos, las fichas ni la disponibilidad actuales de los otros minijuegos.

| Índice | Tema del desafío | Conocimiento que corresponde |
|---|---|---|
| `0` | **El peso del mundo** — equilibrio y contrapesos; conserva la mecánica ya implementada. | Código del primer candado. |
| `1` | **El puente de ceniza** — encontrar tres cifras en un laberinto y recordarlas en orden. | Clave de tres cifras del segundo candado. |
| `2` | **La órbita del umbral** — alinear anillos o discos; sigue como concepto para el minijuego futuro. | Código del tercer candado. |

Cada desafío enseña o revela el conocimiento de un solo candado. Para este plan, el índice `1` corresponde al segundo candado y sus tres cifras coinciden con la clave que guarda `MiniGameCodes`. La llave física que cae del rift sigue siendo un requisito separado: completar el minijuego no genera ni sustituye la llave.

## 2. Referencia visual y reglas de estilo

La captura compartida por el usuario es una **referencia de estilo del juego**, no una plantilla de distribución para el minijuego. Sus rasgos relevantes son:

- Cámara cenital ortográfica y movimiento sobre cuadrícula.
- Piso de losas azul grisáceas con juntas y contornos azul marino oscuros.
- Paredes de piedra más claras, detalles agrietados y vacío azul casi negro.
- Personajes, objetos y efectos dibujados como pixel art legible a tamaño pequeño.
- HUD compuesto por paneles oscuros compactos, iconos pixelados y acentos amarillo/oro.

Para el tablero del libro:

- Reutilizar la textura Point/pixel art y las paletas de `AbilityBookTileFactory`, `AbilityBookMiniMap` y `LavaSpriteFactory` cuando correspondan. La lava será el acento cálido principal; la piedra y el vacío conservarán la paleta fría del escenario.
- Dibujar los estados de las losas mediante píxeles y señales que sigan siendo distinguibles en la ventana pequeña: intacta, agrietándose, hundiéndose y hueco/lava. No depender solo de un cambio sutil de color.
- Dibujar cada cifra como una placa pixelada legible y marcar su orden con uno, dos o tres puntos. Al encontrarla, mostrar brevemente su posición en la clave y la cifra para que el jugador la recuerde.
- Usar el sprite del Centro correspondiente al piso, conservando su proporción y lectura. No sustituirlo por una bola genérica.
- Mantener tipografía `UiFont.Pixel`, barras y carteles existentes del libro. No crear un HUD externo que compita con el resto del juego.
- Generar las piezas de escenario con las fábricas de sprites del proyecto; no introducir dependencias de imágenes externas para esta fase.
- Usar `SortingGroup`/órdenes de dibujo ya vigentes para que la esfera se vea por encima del piso y no desaparezca bajo los tiles.

## 3. Mecánica implementada

### Recorrido

- Vista cenital de un laberinto de pasillos conectados y ramales sin salida. La semilla debe generar recorridos variados, transitables y con varias decisiones; no debe ser una línea serpenteante.
- Los pasillos deben respetar la huella de la esfera. El suelo alterna con lava para que el contorno de cada ruta sea claro.
- Las tres cifras se colocan en ramales distintos, preferentemente apartados de la ruta más corta. Se muestran en orden con marcas visuales; al encontrarlas, el jugador recibe una indicación breve que debe recordar.
- No dibujar líneas, circuitos ni flechas que tracen un camino recomendado por el laberinto. Reutilizar `AbilityBookMiniCamera` para seguir al Centro y dejar que el jugador explore.

### Controles aplicados

- **WASD:** aplica una corrección magnética suave en la dirección mantenida. No mueve al mago ni cambia la posición del libro.
- **Clic derecho:** golpea al Centro con la daga en la dirección de apuntado, creando el impulso fuerte. Reutilizar la puntería y la animación de daga existentes en el minijuego, en vez de inventar una segunda daga.
- **Pausa:** usa el botón de pausa estándar del libro. Cerrar la ventana conserva el Centro dentro del libro y deja la sesión pausada para reanudar desde el botón contextual.
- **Salir del minijuego:** opción separada de pausa que abandona el desafío sin victoria y devuelve el Centro a la pelea, siguiendo el flujo actual de los libros.

WASD aplica una corrección de velocidad limitada y la daga conserva el impulso fuerte del minijuego 1. El control direccional se mantiene por debajo de la velocidad del golpe para que la inercia siga siendo parte del reto.

### Losas y peligro

Cada losa sigue una única secuencia de estados:

1. **Estable:** acepta el peso de la esfera.
2. **Agrietándose:** al primer contacto inicia un aviso visible y un temporizador.
3. **Hundimiento:** al terminar el aviso, anima la losa hacia la lava y deja de soportar la esfera.
4. **Vacía:** queda un hueco letal hasta que el intento se reinicia o se reconstruye desde un checkpoint aprobado.

La losa avisa antes de hundirse; no debe desaparecer sin anticipación. Si el Centro sigue sobre ella cuando termina el aviso, cae y se procesa una sola pérdida. El contacto repetido con una losa agrietada no reinicia el temporizador ni duplica efectos.

### Cifras de la clave, terminal y derrota

- Cada cifra se encuentra una sola vez cuando el Centro entra en su zona. Su placa desaparece, actualiza el indicador `0/3`–`3/3` y muestra brevemente su posición y valor.
- Las placas tienen marcas de orden para reconstruir la secuencia aunque el jugador las encuentre en otro orden. Las tres cifras forman la clave de tres cifras del segundo candado.
- Con menos de tres cifras, tocar el terminal no gana; se muestra una señal breve y legible de cuántas faltan.
- Al encontrar las tres, llegar con el Centro al terminal termina el desafío una sola vez. No aparece una línea que revele cómo atravesar el laberinto.
- Caer conserva las cifras encontradas; agotar el tiempo y empezar un nuevo intento las reinicia. Solo la victoria completa registra `Completed` para el índice `1` y marca conocida la clave del segundo candado.
- Caer, agotarse el tiempo, pausar, cerrar la ventana, reanudar y abandonar deben tener estados distintos. Abandonar nunca llama a victoria ni genera libro seguidor.
- No se añaden meteoritos, enemigos ni daño por contacto: la presión del minijuego es el suelo temporal y el control de la inercia. Así se evitan peligros duplicados del primer minijuego.

### Dificultad aplicada

La dificultad modifica la preparación del puente y el margen de reacción, no el control básico:

| Dificultad | Parámetros aplicados |
|---|---|
| Fácil | `6:00`, habitaciones amplias y aviso de `1.65 s`. |
| Normal | `5:00`, pasillos de dos losas y aviso de `1.28 s`. |
| Difícil | `4:00`, pasillos de dos losas y aviso de `0.92 s`. |

En las tres dificultades, el hundimiento visual dura `0.24 s`. Estos valores siguen disponibles para ajuste después de la revisión en Unity.

## 4. Integración aplicada

Estos son los sistemas que conecta la implementación. Los hallazgos describen el estado anterior y la decisión aplicada:

| Área | Estado conocido | Decisión para el trabajo |
|---|---|---|
| Ficha y carátula | `BookshelfChallenge.InfoForGame(1)` definía el nombre y texto, pero no iniciaba un juego. | Conserva título y carátula; ahora presenta controles, meta, dificultad y condiciones reales, y abre el desafío implementado. |
| Disponibilidad y puerta | El archivo excluye los juegos marcados provisionales y la puerta toma los índices jugables. | El índice 1 queda disponible conforme al desbloqueo secuencial existente. La llave física sigue siendo independiente de victoria/código. |
| Ventana | `AbilityBookWindow` recibe `BuildPlayArea`, dibuja el libro, preview, información y cierre. | Reutilizarla. No duplicar una ventana ni cambiar su escala o política modal para este desafío. |
| Minijuego 1 | `BalanceMiniGame` coordina `AbilityBookMiniMap`, `AbilityBookBall`, pausa, derrota, recompensa, checkpoints y guardado. Está acoplado al recorrido del primer juego. | Reutilizar componentes solo si su contrato es realmente común. No introducir ramas que alteren la generación, controles, dificultad o física del índice 0. |
| Cámara y tablero | `AbilityBookMiniCamera` renderiza la sala remota en la página y `AbilityBookMiniMap` construye un recorrido en espacio aislado. Varios sistemas globales buscan tilemaps por nombre. | La escena del puente debe vivir aislada y no llamarse `Tilemap`/`Objects`; no registrarla en `SnowField`, `DarkZone`, `DynamicObstacles` ni pathfinding del gameplay. |
| Libro físico | El flujo anterior consultaba directamente `BalanceMiniGame`. | `BookMiniGameRuntime` despacha sesión, pausa, salida y progreso por índice; el índice 0 conserva su controlador y el 1 usa el puente. |
| Sesión y guardado | `AbilityBookProgress.PausedSession` es una cadena serializada que SaveSlots ya guarda. | El payload versión 2 guarda máscara de cifras encontradas, checkpoints pagados y losas. Las sesiones versión 1 conservan checkpoints pagados, descartan el estado de brasas que ya no existe y se reposicionan de forma segura en el laberinto nuevo. |
| Recompensas y progreso | `MiniGameRewards`, `MiniGameCodes`, `MiniGameAttempts` y `AbilityBookProgress` ya usan piso/índice. `Win` del índice 0 marca victoria, genera clave y otorga recompensa. | Usar índice 1 en los mismos sistemas. Vista previa y entrega deben leer el mismo resultado; solo victoria marca `Completed`. |
| Daga y reloj | `AbilityBookDagger`, la cámara y el reloj de desafío ya resuelven la entrada de mouse, la física y la escala desacoplada del gameplay. | Revisar su compatibilidad con el segundo controlador. No permitir que WASD controle simultáneamente al mago mientras el libro captura el input. |

## 5. Decisiones aprobadas e implementadas

| Punto | Decisión aplicada |
|---|---|
| Controles | WASD corrige suavemente la trayectoria; clic derecho con la daga da el impulso fuerte. El input no llega al movimiento del mago. |
| Reloj | Usa el mismo límite del minijuego 1: Fácil `6:00`, Normal `5:00`, Difícil `4:00`. Solo corre con el desafío activo; los menús de pausa/checkpoint y la pausa guardada lo detienen. |
| Losas | Aviso y colapso rápidos para mantener al Centro en movimiento: aviso de `1.65 s` en Fácil, `1.28 s` en Normal y `0.92 s` en Difícil, seguido por `0.24 s` de hundimiento. |
| Caídas | Reaparece en el último checkpoint pagado; si no hay uno, vuelve al inicio. Las tres cifras encontradas se conservan y las losas se recomponen para evitar un softlock. |
| Checkpoints | Se ofrecen al acercar el Centro y se pagan únicamente con monedas sueltas mediante `CoinPickup.TrySpendFromGround`. Reusan la posición/cantidad de `MiniGameCheckpoints`; el precio usa 5% de su coste base, con mínimo de 5 monedas, para mantenerlo viable en la economía de loot. No se aceptan energía ni flechas. |
| Victoria | Encontrar las tres cifras de la clave y tocar el terminal del final. Las cifras del segundo candado son `100`–`999`; otros candados conservan sus claves vigentes. |
| Candado | El índice `1` conoce únicamente el código del segundo candado al ganar. Su llave física continúa llegando del rift y es requisito independiente. |
| Trilogía | Se conserva la disponibilidad secuencial que ya usa el bookshelf. Esta implementación no cambia los otros juegos ni los habilita. |
| Recompensa | Usa `MiniGameRewards`, `AbilityBookRewards`, `MiniGameCodes` y el guardado del libro, igual que el minijuego 1. |
| Pausa y guardado | Guardar y reanudar registra piso/juego, semilla, posición, tiempo, dificultad, caídas, progreso, cifras encontradas, checkpoints pagados y losas agrietadas/hundidas. Cerrar la ventana pausa y guarda; el botón contextual reanuda la misma sesión. |

## 6. Fases de desarrollo

Las fases siguientes documentan el orden de implementación que se aplicó en esta solicitud y sirven como mapa para futuras correcciones. El usuario pidió completar la integración de una vez; no se detuvo el trabajo entre fases.

### Fase 0 — Auditoría y contrato final de diseño (completada)

**Objetivo:** confirmar cómo se conectará el segundo desafío y cerrar las decisiones de la sección 5 sin cambiar código.

**Prompt para ejecutar:**

> Audita el minijuego 2 de índice 1, su ficha y carátula, la captura del gameplay usada como referencia, `AbilityBookWindow`, `KnowledgeBookPickup`, el ciclo de vida del minijuego 1, los controles de `AbilityBookDagger`, la física de `AbilityBookBall`, la cámara, recompensas, intentos, checkpoints y guardado. No edites archivos. Devuelve una propuesta final para cada decisión de la sección 5, señalando dependencias y riesgos de softlock. Conserva “El puente de ceniza” y su carátula; define cómo se hallan sus tres cifras y cómo se abre el terminal; confirma el mapeo del índice `1` a una clave de tres cifras y mantén la llave física separada. Cierra con el contrato de diseño que implementaremos fase por fase.

**Criterio de salida:** decisiones cerradas por el usuario y registradas en la tabla aprobada de esta sección.

### Fase 1 — Ciclo de vida común sin cambiar el minijuego 1 (implementada)

**Objetivo:** permitir que un segundo controlador de desafío se pause, reanude, abandone y publique progreso a través del libro físico.

**Instrucciones:**

- Implementa la interfaz mínima que necesiten `AbilityBookWindow`, `KnowledgeBookPickup` y muerte/respawn para consultar sesión activa, pausar y guardar, reanudar, abandonar y leer progreso por `(piso, juego)`.
- Conecta el flujo actual de `BalanceMiniGame` como primer proveedor/adaptador sin cambiar su mapa, física, dificultad, inputs, textos, recompensas ni reglas de pausa.
- Define el payload de sesión de índice 1 con versión explícita y campos que acordó Fase 0. Mantén lectura de sesiones viejas de índice 0 y descarta/espera de forma segura una sesión de otro índice.
- Diferencia ventana cerrada/pausada, victoria y salida explícita. Solo la salida explícita libera al Centro del libro sin victoria.
- Evita una segunda variable estática paralela para representar una misma sesión; el libro contextual debe preguntar al ciclo de vida compartido.

**Criterio de salida:** el desafío actual conserva el comportamiento observado antes; el libro y la muerte pueden consultar/pausar/reanudar una sesión genérica sin asumir que siempre es `BalanceMiniGame`.

### Fase 2 — Tablero aislado y arte pixel art (implementada)

**Objetivo:** crear el puente de ceniza determinista en la página del libro, inicialmente sin colapso ni victoria.

**Instrucciones:**

- Crear un generador/controlador propio del puente (nombre sugerido `AshBridgeMiniMap`) o extender una abstracción común solo si evita duplicar geometría. No añadir el mapa al tilemap de gameplay ni usar nombres que los sistemas globales busquen.
- Usar una semilla asociada al piso, al índice 1 y a la sesión. La misma dificultad/semilla debe reproducir el mismo puente; la generación no debe consumir ni restaurar de forma incorrecta el azar global.
- Generar una cuadrícula de laberinto con varios pasillos conectados, ramales sin salida y algunos ciclos. Ubicar tres placas con cifras en ramales separados, lejos de una línea directa hacia el terminal. Verificar conectividad y que la esfera pueda circular por cada pasillo.
- No dibujar una línea de recorrido, circuito, flechas ni otro indicador que revele el camino por el laberinto. Crear las placas de cifras en `AshBridgeTileFactory`, con orden legible y la paleta dorada sobre piedra azul grisácea; usar `FilterMode.Point` y tamaños coherentes con la cuadrícula del libro.
- Preparar estados visuales de losa en un solo lugar para que la fase siguiente pueda animarlos sin regenerar mapas.
- Reutilizar `AbilityBookMiniCamera` y el `RenderTexture` si el encuadre sirve; no copiar el canvas, la ventana o la carátula.

**Criterio de salida:** el índice 1 puede abrir un tablero estático de prueba dentro de la página; el índice 0 y el mapa real no cambian.

### Fase 3 — Física del Centro y controles (implementada)

**Objetivo:** mover el Centro por el puente con peso, inercia y control legible.

**Instrucciones:**

- Reusar `AbilityBookBall` mediante un contrato de terreno/hazard si su acoplamiento con `AbilityBookMiniMap` lo permite. Si no, crear un controlador específico pequeño y separar solo el comportamiento común imprescindible. No copiar el minijuego entero.
- Conservar el tamaño visible, collider, masa, fricción, rebote y conversión de velocidad para cámara lenta del juego real. El reto debe avanzar a velocidad normal aun si el gameplay exterior está ralentizado.
- Implementar exactamente los controles aprobados en Fase 0. WASD no debe llegar al `PlayerController`; el clic de daga debe apuntar dentro del preview con conversión correcta entre pantalla, `RenderTexture` y mundo del puente.
- Mantener límites de velocidad y pasos de colisión acordes con el radio de la bola; un impulso no puede saltarse una losa, cruzar una pared ni atravesar el canal.
- Si el Centro queda detenido o una orden apunta fuera del puente, conservar una respuesta predecible; no teletransportar ni aplicar correcciones que contradigan su inercia.

**Criterio de salida:** se puede impulsar y corregir al Centro dentro de una ruta estática; no mueve al mago, no altera los controles de daga en gameplay normal ni rompe el índice 0.

### Fase 4 — Losas temporales, cifras y terminal (implementada)

**Objetivo:** implementar el ciclo principal de riesgo, la búsqueda de cifras y la condición de victoria.

**Instrucciones:**

- Implementar la máquina de estados estable → agrietándose → hundimiento → vacío con las duraciones aprobadas. El aviso debe preceder todo colapso que pueda causar una caída.
- La activación de colapso debe ser idempotente por losa. No iniciar coroutines duplicadas ni hacer búsquedas/allocs de arrays por cada cuadro.
- Resolver el soporte del Centro usando su huella, no solo una posición decorativa del sprite. Si la losa se hunde con el Centro encima, llamar un único flujo de caída.
- Encontrar cada cifra una sola vez por proximidad real del Centro. Actualizar contador/feedback, ocultar la placa y mostrar brevemente el orden y el valor para que el jugador lo recuerde. Conservar las cifras encontradas tras una caída.
- El terminal se activa al hallar las tres cifras; solo el Centro en el área válida llama a victoria. Bloquear dobles llamadas en el mismo cuadro.
- Las cifras forman la clave de tres dígitos del segundo candado a través de `MiniGameCodes`; no dan ni sustituyen la llave física. Otros candados conservan su longitud existente.
- No introducir meteoritos, enemigos, daños por contacto ni efectos externos que no estén en el contrato aprobado.

**Criterio de salida:** el laberinto se puede recorrer; el aviso se entiende, cada cifra y el terminal responden una vez, no hay guía visual de ruta y una caída no deja al Centro atrapado ni provoca victoria.

### Fase 5 — Dificultad, caída, pausa y persistencia de sesión (implementada)

**Objetivo:** hacer que el desafío se comporte de forma estable al perder, pausar, cerrar y volver a abrir.

**Instrucciones:**

- Reusar menú común de dificultad, Game Over/ayuda, intentos y textos del libro donde su contrato sea común. No cambiar cifras/reglas del índice 0.
- Aplicar únicamente los cambios aprobados por dificultad: duración de aviso, geometría/giros y tiempo. Una semilla guardada no cambia al pausar o reanudar.
- Al pausar, guardar semilla, posición de la bola, tiempo, dificultad, caídas, cifras encontradas, checkpoints pagados, progreso y estado de las losas. Igual que en el minijuego 1, al reanudar la bola se detiene en la posición guardada y no conserva velocidad residual.
- Reabrir la misma sesión desde el libro contextual, no iniciar otra partida. Cerrar la ventana pausa el reto y conserva el Centro absorbido; el botón **Salir** es la única acción que lo devuelve a la pelea sin victoria.
- Si el jugador muere mientras el Centro está dentro del libro, aplicar el ciclo común de pausa y conservar la sesión sin sacar ni duplicar el Centro.
- Al cambiar de escena o destruir la ventana, liberar cámara, coroutines, locks e input. Pausa modal prevalece sobre la escala de tiempo y el reto usa su reloj desacoplado.

**Criterio de salida:** pausar/cerrar/retomar conserva estado y no daña ni duplica al Centro; morir no borra la sesión ni crea una copia en gameplay.

### Fase 6 — Ficha, recompensa y habilitación segura del índice 1 (implementada)

**Objetivo:** presentar la ficha final y activar la integración de progreso solo cuando el reto entero esté listo.

**Instrucciones:**

- Actualizar `BookshelfChallenge.InfoForGame(1)` con controles, objetivo de buscar y memorizar tres cifras, dificultad y notas que coincidan exactamente con el juego implementado. Mantener título y carátula existentes.
- Conectar `BuildPlayArea` al controlador del puente. No ofrecer un área que abra una página vacía o una partida que aún no pueda completar.
- Definir la vista previa y entrega con `MiniGameRewards.For(floor, 1, difficulty)` y el sistema existente; mostrar lo mismo que realmente se otorga. No crear una recompensa exclusiva en otro catálogo.
- Al ganar una sola vez: actualizar `AbilityStateLabel`/resultado, llamar `AbilityBookProgress.MarkDone(floor, 1)`, obtener mediante `MiniGameCodes` únicamente el código asociado al segundo candado, otorgar la recompensa existente, autoguardar y cerrar/convertir el libro según el flujo existente. La llave física correspondiente sigue viniendo del rift y se valida por separado.
- Solo después de cumplir todo lo anterior, poner `IsProvisional = false`. Confirmar que `IsGamePlayable(1)`, bookshelf, generación de libros físicos, contador de progreso y `LevelExitDoor` reconocen el índice 1.
- Verificar que el libro físico no se pierda por una ubicación no válida y que habilitarlo no vuelva imposible la salida.

**Criterio de salida:** el índice 1 se consulta, juega, gana y entrega con una sola recompensa/victoria; se convierte en requisito de salida de manera segura; el índice 2 sigue provisional.

### Fase 7 — Revisión estática realizada; revisión visual pendiente en Unity

**Objetivo:** revisar legibilidad, controles, estados y convivencia con los sistemas existentes.

**Lista de revisión:**

- El laberinto, las grietas, el hueco, la lava, las placas con cifras y el Centro se distinguen en el tamaño de preview de la página.
- El tablero mantiene pixel art y la paleta del proyecto en estados estables, de aviso, hundimiento y vacío.
- La barra de progreso expresa el avance por el laberinto y coincide con el botón contextual al pausar; no confundir cifras encontradas con distancia recorrida.
- Inicio nuevo, pausa, cierre de ventana, reanudación, caída, timeout, salida voluntaria, victoria, muerte de jugador, guardado/carga y cambio de escena no dejan estados huérfanos ni duplican cifras encontradas.
- Completar este juego solo registra el conocimiento/código del segundo candado; no concede su llave, no revela los otros dos códigos y no cambia el requisito de llave más victoria que usa la puerta.
- El índice 0 conserva cámara, controles, dificultad, checkpoints, meteoritos, premios, progreso y guardados previos.
- El índice 2 conserva su ficha y portada provisionales. La puerta no exige un juego que siga sin implementar.
- No quedan tilemaps, colliders, cámaras, input locks, solicitudes de tiempo ni coroutines del minijuego al cerrar/destruir.

**Criterio de cierre:** la revisión estática no encuentra errores de integración. La revisión visual y de juego se realizará en Unity cuando el usuario la solicite; no forma parte de este documento ni se ha ejecutado al redactarlo.

## 7. Límites globales

- No cambiar el minijuego 1 como atajo para hacer funcionar el puente.
- No habilitar el índice 2 ni alterar la disponibilidad secuencial hasta implementar ese desafío.
- No usar `Time.timeScale` directamente desde el minijuego; respetar `GameplayTimeScale` y el reloj de desafío existente.
- No enviar WASD al movimiento real del jugador mientras controla el Centro en el libro.
- No añadir daño a jugadores, Centros ni enemigos; no usar flechas especiales ni munición del jugador.
- No registrar el tablero remoto en tilemaps/pathfinding, nieve, niebla, lava o DynamicObstacles del mapa principal.
- No generar un sistema de progreso/recompensas/guardado paralelo si los contratos actuales pueden extenderse con compatibilidad.
- Las tres cifras visibles en el laberinto deben coincidir con la clave persistida del segundo candado en `MiniGameCodes`; no crear otra clave ni alterar la longitud de los demás candados. La llave física sigue siendo independiente.
- Mantener nombres, interacciones y texto en español, con fuente pixel y la escala legible ya usada por las páginas del libro.

## 8. Prompt de continuación para correcciones posteriores

> Corrige la observación concreta que te describiré para el minijuego 2, guiándote por `Docs/PLAN_MINIJUEGO_2_PUENTE_DE_CENIZA.md` y el código ya implementado. Audita primero el flujo afectado, conserva las decisiones aprobadas de la sección 5 y trabaja solo la corrección y sus dependencias imprescindibles. No rehagas fases completas ni cambies el minijuego 1 salvo que una dependencia compartida lo exija.
