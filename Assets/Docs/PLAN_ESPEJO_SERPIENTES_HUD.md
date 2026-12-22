# Plan de ajustes — espejo, serpientes y HUD

## Cómo ejecutar este plan

Trabajar un pendiente a la vez, en el orden indicado. Antes de editar, abrir los archivos indicados y comprobar si el comportamiento ya existe. Reutilizar sus métodos, estados, arte y controles. Mantener los cambios ajenos del árbol de trabajo. Marcar cada punto como resuelto al verificarlo y anotar la prueba realizada. Las rutas son relativas a `Assets/`.

Orden propuesto por dependencias

1. Menús y HUD durante el espejo (P01–P04).
2. Radio y accesos de silencio (P05).
3. Coneja y diálogos (P06).
4. Calaveras y martillos (P07–P08).
5. Serpientes y lluvia (P09–P11).
6. Estilo de botones (P12).

## 🟨 P01 — Menús vacíos con espejo roto

Archivos base: `Scripts/Shop.cs`, `MenuPanelUI.cs`, `MenuScreenLayout.cs`, `GameOverStats.cs`, `PlayerDeathHandler.cs`, `TopmostCanvas.cs`, `MirrorShardBlockers.cs`, `MirrorShatterEffect.cs`, `GameplayHudHider.cs`.

- Reproducir con espejo intacto, roto y parcialmente reparado. Abrir resumen de partida y provocar Game Over. Revisar jerarquía, estado activo de hijos, CanvasGroup (alpha, interactable, blocksRaycasts), orden de Canvas y máscaras. El título visible con contenido vacío puede venir de ocultar hijos del propio menú.
- Seguir apertura y cierre desde Shop y el flujo de muerte. Verificar qué objetos guarda y desactiva GameplayHudHider. Conservar raíz del menú, panel de estadísticas y botones durante todo el flujo. Revisar si un Canvas de juego queda detrás del postproceso del espejo.
- Asegurar que menú completo y sus botones estén en la capa de menú de TopmostCanvas cuando corresponda. Si se mueve una raíz, preservar referencias, anclas, eventos y restauración. Reutilizar TopmostCanvas.Order.Menu y comprobar que no haya un Canvas hijo con orden inferior.
- Verificar cifras de monedas, rondas, enemigos, tiempo y ronda máxima, botones de continuar cuando proceda, reinicio, tienda, créditos y reseñas. Probar apertura y cierre repetidos, muerte y reintento con espejo roto.

## 🟨 P02 — Ocultar HUD completo al abrir resumen o Game Over

Archivos base: `Scripts/GameplayHudHider.cs`, `Shop.cs`, `MenuPanelUI.cs`, `MobileTouchHud.cs`, `LevelTimerDisplay.cs`, `TopHud.cs`, `ArrowTypeHud.cs`, `Minimap.cs`.

- Localizar también los objetos de escena para tiempo, muertes, pantalla completa, retrato idle del jugador, gato sobre minimapa, barras, selector de flechas, filas de habilidades y botones de pausa, tienda y CTR shader.
- Extender la ocultación modal existente para cubrir esos objetos y Canvas auxiliares. Mantener visibles solo el menú y sus controles. Verificar propietarios antes de ocultar el Canvas completo.
- Registrar el estado previo y restaurar al cerrar el resumen. En Game Over mantener oculto hasta el flujo de reinicio o salida. Respetar otros propietarios de ocultación y elementos que ya estaban apagados.
- Probar PC y móvil con pausa, Game Over, reanudar y abrir otra ventana. Comprobar que el minimapa y el gato reaparecen juntos y ningún botón invisible recibe clics.

## 🟨 P03 — Habilidades del HUD reparado y menús sobre el espejo

Archivos base: `Scripts/MirrorShardBlockers.cs`, `MirrorShardGrid.cs`, `MirrorShatterEffect.cs`, `MirrorRepairHud.cs`, `AbilitiesHudIconStyler.cs`, `SwitchableAbilityButtons.cs`, `PointerOverUi.cs`, `TopmostCanvas.cs`.

- Revisar el mapeo de posición de pantalla a fragmento y la actualización de raycastTarget al reparar. Comparar botones switch y activables con pausa, tienda y cambio de flecha que ya funcionan.
- Cuando el fragmento está reparado, retirar su bloqueador y cualquier máscara de entrada que siga interceptando sus controles. Mantener bloqueados los controles sobre fragmentos pendientes. Revisar elementos hijos y orden real de raycast.
- Los menús abiertos desde una zona reparada deben presentar raíz, contenido y cierre sobre el efecto. Usar la misma gestión de capas para abrir y cerrar. Evitar que elevar el menú habilite controles de fragmentos sin reparar.
- Probar reparar esquina superior izquierda, pulsar cada switch y activable, abrir tienda y cerrarla. Repetir tras volver a romper y con reparación parcial.

## 🟨 P04 — Interacción móvil y persistencia al morir

Archivos base: `Scripts/MobileMoveStick.cs`, `MobileTouchHud.cs`, `MobileHudSpace.cs`, `MirrorShardBlockers.cs`, `MirrorRepairHud.cs`, `PlayerDeathHandler.cs`, `MirrorShatterEffect.cs`.

- Solo en modo táctil, dibujar minimapa y palanca de gato por encima del espejo. Conservar sus zonas táctiles y permitir reparar con otro dedo. Revisar quién captura el pointerId al iniciar el toque.
- Alinear a la derecha los pips de costo del fragmento inferior izquierdo que coincide con minimapa y palanca. Calcular con el rectángulo del fragmento y el área segura de pantalla, comprobar que no se superponen. Los demás pips conservan su posición.
- Si el toque cae en el control de reparación, la palanca no debe tomar ese dedo. Si el toque comienza en la palanca, conservar su propiedad hasta soltarlo. Probar distintas relaciones de aspecto.
- Guardar el modo de reparación antes de la muerte y restaurarlo al terminar el respawn si el espejo sigue activo. Durante la cinemática impedir reparación y ocultar sus botones. Revisar SetRepairMode, Hide y Show para evitar que un reinicio de HUD borre la intención del jugador. Si el espejo se reparó por completo, dejar el modo apagado.
- Verificar morir con modo activo e inactivo, reaparecer y tocar cada control. En PC conservar la distribución actual.

## 🟨 P05 — Silencio de la radio accesible

Archivos base: `Scripts/PlayerHeadphoneMusic.cs`, `WalkieTalkiePanel.cs`, `WalkieTalkieMini.cs`, `MenuPanelUI.cs`, `ProjectCreditsMenu.cs`, `MedievalMenuArt.cs`, `MirrorRepairHud.cs`.

- Reutilizar la propiedad Muted y el estado de volumen de la radio. Exponer una operación compartida para alternar silencio y actualizar todas las vistas. Mantener posición de pista, volumen elegido y estado de pausa. Revisar por separado la música del gato y respetar que el pedido afecta al walkie talkie.
- Añadir botón cuadrado pequeño debajo de redes sociales del menú, con altavoz y altavoz tachado dibujados en píxeles. Reutilizar el estilo de botones sociales, con estados de foco y pulsación visibles.
- Añadir el mismo control al HUD del espejo, a la derecha de cerrar, sin tapar monedas, texto ni botones. Usar capa de reparación y respetar pausa y permisos de clic. El estado visual debe actualizarse también cuando se cambie desde el panel de radio.
- Probar mutear y desmutear desde los tres lugares, incluso con canción pausada, sin pistas y durante el cambio musical del gato.

## 🟨 P06 — Coneja que ayuda con monedas

Archivos base: `Scripts/EasterRabbit.cs`, `EasterRabbitHitPhrases.cs`, `CoinPickup.cs`, `OverlaySpeechBubble.cs`, `MirrorShatterEffect.cs`.

- Separar la prioridad de buscar monedas de la decisión de hablar. Con espejo roto, conservar búsqueda de monedas cercanas y seguimiento. Emitir frases solo en algunas oportunidades, con intervalo aleatorio y límite para evitar repetirlas al recalcular cada cuadro.
- Acortar el catálogo bilingüe de NextMirrorCoinGuide a frases como “¡Por aquí, hay luz!” o “Sígueme, encontré monedas”. Alternar sin repetir inmediatamente. Ajustar probabilidad y distancia de ayuda para que se sienta ocasional.
- Permitir únicamente a estos mensajes de guía de monedas aparecer sobre el espejo. Revisar el canal u orden de Canvas de OverlaySpeechBubble y pasar una opción explícita para esta ocasión. Mantener el resto de mensajes bajo el efecto según su comportamiento actual.
- Probar con monedas cercanas y lejanas, sin monedas, durante reparación y tras morir. El texto debe leerse completo y seguir a la coneja.

## 🟨 P07 — Salida visual de calaveras

Archivos base: `Scripts/Skeleton.cs`, `EnemyProjectile.cs`, `SkeletonSpriteFactory.cs`.

- Localizar SkullVolley, ThrowSkull, Launch y ConfigureFloating. Identificar el desplazamiento de la cabeza del sprite del esqueleto y usar ese punto como origen visual del lanzamiento.
- Cada calavera nace erguida, con la coronilla hacia arriba, en la altura de la cabeza. Tras la salida orientar suavemente hacia su dirección de viaje. Distribuir las direcciones en 360 grados y conservar el comportamiento de vuelo y colisión.
- Escalonar las salidas una por una en un intervalo breve, conservando el patrón angular de 360°. Cancelar emisiones pendientes si muere el emisor. Separar altura visual de coordenadas físicas para que el proyectil no nazca en una celda de pared.
- Verificar las cuatro orientaciones del esqueleto y la salida de cada dirección sin saltos de rotación.

## 🟨 P08 — Martillos que salen del mapa

Localizar primero el propietario de la habilidad buscando su nombre visible, referencias de la tienda y clase del proyectil. El nombre de clase de vuelo queda por confirmar. Revisar también `Scripts/EnemyProjectile.cs` como referencia de límites de cámara y `PlayerDeathHandler.cs` para la transición de muerte.

- Identificar la condición que destruye el objeto al morir el Centro o salir de cámara. Permitir que los martillos ya lanzados continúen su recorrido hasta superar el límite inferior del área jugable más un margen suficiente para la cámara de muerte.
- Obtener límites del generador o del Tilemap y conservar la dirección prevista. Evitar proyectiles eternos si salen lateralmente o cambia la escena. Limpiar al terminar la escena.
- Mantener colisión y daño válidos durante el recorrido restante, incluyendo enemigos encontrados después de salir de la vista inicial. Evitar impactos repetidos indebidos según las reglas actuales de cada martillo.
- Probar con jugador arriba y Centro abajo durante la cámara de muerte, con enemigos en el trayecto y al cambiar de piso.

## 🟨 P09 — Diseño modular de serpientes

Archivos base: `Scripts/SnakeSpriteFactory.cs`, `ProceduralSpriteUtils.cs`, `ProceduralSpriteAnimator.cs`, `GoblinAI.cs`, `CobraSpriteFactory.cs` como referencia visual relacionada, `Docs/ESTILO_PIXEL.md`.

- Revisar el arte existente y la escala del prefab Snake. Diseñar cabeza, cuello, segmentos de cuerpo y cola con píxeles gruesos, contorno oscuro y paleta del juego. Dibujar por código con utilidades existentes y filtrado Point.
- Crear variaciones deterministas por individuo de longitud, grosor, paleta y manchas. Mantener un tamaño de píxel coherente y unir segmentos sin huecos al girar. Evitar estirar un sprite completo para representar otra longitud.
- Definir puntos de anclaje y orden de profundidad. Integrar muerte, daño, congelación, oscuridad y efectos visuales con los renderers existentes. Reutilizar caché de sprites y materiales por variante.
- Verificar a tamaño de una loseta y en zoom de gameplay que se distingan cabeza, cuerpo y cola.

## 🟨 P10 — Movimiento de serpientes sincronizado

Archivos base: `Scripts/GoblinAI.cs`, `ProceduralSpriteAnimator.cs`, `SnakeSpriteFactory.cs`.

- Auditar velocidad real y animación de la serpiente. Reducir amplitud de zigzag y ligar la fase a distancia recorrida. Al detenerse, el cuerpo deja de avanzar por la onda.
- Guardar historial de posiciones de la cabeza y colocar segmentos a distancias constantes sobre el recorrido. Suavizar curvas sin atravesar paredes ni huecos. La cabeza sigue la ruta y el cuerpo la acompaña.
- Variar amplitud y longitud de onda por individuo dentro de límites moderados. Usar el movimiento real después de colisiones para evitar patinaje. Conservar pathfinding, separación, daño y velocidad de juego.
- Probar marcha recta, diagonal, giros de pasillo, atasco, ralentización y empujón. Revisar costo con varias serpientes y evitar crear objetos o sprites por cuadro.

## 🟨 P11 — Lluvia de serpientes pequeñas

Archivos base: `Scripts/RiftSnakeRainAttack.cs`, `RainOverlay.cs`, `SnakeSpriteFactory.cs`, `GoblinAI.cs` (ConfigureRainSnake).

- Compartir el arte modular y la animación con las serpientes normales, conservando tamaño y daño reducidos de la lluvia.
- Revisar TryQueueDrop y UpdateDrops. La posición inicial debe estar como mínimo una altura completa de la vista de cámara por encima del jugador, con margen para movimiento y zoom. Comprobar proyección antes de mostrar el sprite. El aviso de suelo conserva la posición de aterrizaje.
- Interpolar desde esa altura hasta Landing con duración coherente. Validar terreno y reservas al aterrizar. Limpiar marcadores y sprites si termina la tormenta o cambia la escena.
- Probar con cámara desplazándose, zoom, varias tandas y pausa. La serpiente debe entrar desde arriba de la vista y aterrizar donde indica el aviso.

## 🟨 P12 — Estilo de tres botones del HUD

Archivos base: `Scripts/AbilitiesHudIconStyler.cs`, `AbilityHudArt.cs`, `MedievalMenuArt.cs`, `TopHud.cs`, `MenuPanelUI.cs`, `MobileTouchHud.cs`.

- Localizar los botones reales de pausa, tienda y CTR shader en la escena y en el código que los estiliza. Revisar si ya reciben placa de habilidades.
- Reutilizar la placa y bordes pixelados de AbilityHudArt, con iconos originales dibujados por código para pausa, bolsa de tienda y control del shader. Mantener siluetas legibles a tamaño HUD, textura Point y contraste suficiente.
- Conservar eventos, áreas táctiles y estados habilitado, deshabilitado y activo. Comprobar que el código de estilo no duplique imágenes ni se reescriba al abrir menús.
- Verificar en PC y móvil junto a los switches, durante pausa y después de reparar la esquina del espejo.

## Estado de la revisión continua

Los puntos amarillos tienen código aplicado en las revisiones disponibles.
La validación visual y de interacción en Unity y en dispositivo sigue pendiente.
La compilación con las referencias del proyecto dio 0 errores en 552 scripts.
Se mantienen las advertencias existentes del proyecto.

- P01 — Se comprobó en la escena que GameOverPanel cuelga de MenuPanel. Se conserva la elevación del menú completo sobre el espejo.
- P02 — El ocultamiento modal incluye el Canvas independiente de controles táctiles y restaura su estado anterior.
- P03 — Los controles de la tira consultan el fragmento de su centro. La tienda del menú recupera acceso cuando se repara la zona de su botón de HUD.
- P04 — La reparación se suspende durante pausa y reaparición sin borrar la selección. El minimapa y la palanca conservan su área en pantalla al cambiar de Canvas. Se comprobó la fórmula de anclaje con 10 000 casos sintéticos.
- P05 — El silencio afecta solo a la radio. La canción del gato conserva el volumen configurado. Los iconos de silencio se reutilizan con filtrado Point.
- P06 — Se revisó la separación entre búsqueda de monedas y frecuencia de diálogo. Falta comprobar visualmente la lectura sobre el espejo.
- P07 — Se conserva el estado anterior. Pendiente de validación en ejecución.
- P08 — Se conserva la asociación provisional anterior. La correspondencia con el nombre del plan sigue sin confirmar.
- P09 — La pose de muerte usa una variante del arte modular y deja de animar la onda.
- P10 — El historial visual se reinicia ante traslados grandes y limita la inicialización a terreno transitable.
- P11 — Se revisó la altura inicial y la limpieza de avisos en el código existente. Falta probar cámara móvil y pausa en ejecución.
- P12 — Los tres iconos de sistema comparten placa y arte pixelado. Se verificaron sus matrices de 12 × 12.

## Verificación y cierre

- Compilar scripts con la versión de Unity del proyecto y revisar errores de consola. Revisar diferencias de archivos para evitar cambios de formato.
- Probar primero cada pendiente y después los cruces de espejo, muerte, radio y controles móviles.
- Marcar con una casilla cada punto completado y registrar cualquier prueba visual pendiente. Mantener el plan actualizado al retomar otra sesión.
