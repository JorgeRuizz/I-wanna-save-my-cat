# Plan de implementación: YoYo, objetivos, conejo y meteoritos

Este documento convierte cuatro ajustes pendientes en instrucciones independientes para implementarlos de uno en uno. **No implementa los cambios.** Al trabajar un punto, audita primero el código actual, sigue solo ese apartado y sus dependencias imprescindibles, y deja los otros tres intactos.

## Reglas comunes para cada implementación

- Mantener el estilo pixel art, las fábricas de sprites y los componentes de interfaz que ya usa el proyecto.
- Reutilizar los sistemas actuales de movimiento, daño, vida, colisiones, guardado, interacción y objetivos. No crear un sistema paralelo cuando el existente se pueda extender.
- No cambiar balance, controles, drops, objetivos, daño ni ataques ajenos al ajuste seleccionado.
- Evitar búsquedas, arrays, texturas, sprites, corutinas o instancias innecesarias por frame. Limpiar efectos, listeners y referencias al destruir objetos o cambiar de escena.
- No modificar prefabs/escenas sin necesidad. Cuando una instancia se construya en runtime, configurar desde código los componentes nuevos y sus valores.
- Al terminar cada punto, informar qué archivos cambiaron y qué verificaciones se hicieron. No añadir ni ejecutar tests automatizados salvo que se pidan; sí corregir errores de compilación que introduzca el cambio.

---

## P01 — Habilidad especial del Centro: YoYo

### Prompt para implementar

Audita `EnergyCenterEffects`, `PlayerMelee`, `EnergyCenterProgress`, `EnergyCenterShop`, `EnergyCenterShopUI`, `EnergyCenterAbilityIcons`, `AbilityPickup`, `AbilityIconRegistry`, `SpecialAbilityType` y `SaveSlots`. Implementa una habilidad comprable del Centro llamada **YoYo** que convierte el contacto cercano del jugador con el Centro en un lanzamiento y retorno eléctrico.

### Integración y desbloqueo

1. Añade YoYo como una habilidad única del Centro, siguiendo el patrón de compra de una sola vez de `EnergyCenterShop` y el patrón de desbloqueo de las demás habilidades del Centro. No agregues un árbol de mejoras propio para YoYo.
2. Añade un `SpecialAbilityType` nuevo al final del enum para conservar los valores numéricos que ya pueden estar guardados. Registra su estado de desbloqueo en `EnergyCenterProgress`, `AbilityPickup.IsUnlocked/SetUnlocked`, la tienda, los iconos del Centro y `AbilityIconRegistry`.
3. Usa `EnergyCenterShop.GetRows()` y `EnergyCenterShopUI` para mostrar la compra con icono generado por código, precio configurable y estado de comprado. Sigue el mecanismo actual de donación/desbloqueo gratuito donde corresponda; no dupliques el sistema de compra.
4. Los campos públicos estáticos de `EnergyCenterProgress` ya se capturan mediante `StaticFieldDump` en `SaveSlots`. Confirma que el nuevo estado entra en guardado, carga y reinicio de partida; no añadas otra fuente de persistencia.
5. Propón un precio razonable usando el rango de precios actual de habilidades del Centro y déjalo configurable como los precios vecinos. No detengas la implementación para pedir un valor.

### Activación y lanzamiento

- YoYo es pasiva después de comprarse: se activa al primer contacto físico real del jugador con el Centro. No requiere tecla ni clic y no debe activarse por la daga, una flecha, un enemigo o el contacto con otro objeto.
- Audita los colliders y el movimiento actuales para detectar el contacto una vez al entrar en alcance. Usa el collider/normal de contacto; si no existe una normal útil, calcula la dirección del jugador hacia el Centro. El Centro sale en la dirección opuesta al contacto, alejándose del jugador.
- Ignora el evento si jugador o Centro están muertos, cayendo, en transición de respawn, bloqueados o absorbidos por un libro/minijuego. Evita múltiples activaciones mientras los colliders siguen tocándose: rearma al separarse o al concluir el ciclo, sin agregar una cadencia nueva que altere los controles.
- Reutiliza la física de rodamiento y los chequeos de pared/hueco de `EnergyCenterEffects`. No muevas el `Transform` ignorando sus colisiones ni cambies el comportamiento normal de daga, levitación, caída, rebote o rodamiento.

### Daño y velocidad

- Calcula una sola tirada de daño usando `PlayerMelee.RollImpactDamage(out isCrit)`, que ya incorpora la mejora de Daño de Daga y la tirada crítica. El daño por contacto del Centro durante el tramo de YoYo es **exactamente el doble** de esa tirada; conserva el resultado crítico original y no vuelvas a tirar el crítico.
- El lanzamiento normal de daga del Centro usa actualmente `energyCenterPushForce` y `energyCenterPushDuration`. Calcula la velocidad inicial efectiva que ese golpe produce bajo el modelo de rodamiento actual, no confundas el valor de fuerza configurado con la velocidad final.
- Velocidad base de YoYo: **2 × la velocidad inicial efectiva de un dagazo normal al Centro**. La mejora `PlayerProgress.MeleeSpeedBonus` aumenta esa velocidad proporcionalmente, usando la curva que ya concede `Shop.BuyMeleeSpeed` (actualmente 0.1 por nivel): `velocidadYoYo = velocidadDagaEfectiva × 2 × (1 + MeleeSpeedBonus)`. No multipliques también por `MeleeSpeedPurchases`; ese contador solo sirve para consultar nivel si la auditoría demuestra que el bonus no está disponible.
- Mantén la velocidad/duración dentro de los límites de colisión que ya emplea `EnergyCenterEffects`. Si hace falta una API para aplicar una velocidad inicial específica, extiende el sistema de impulso existente sin duplicar el rodamiento ni permitir atravesar paredes.
- Mantén los cooldowns de daño por enemigo que ya usa `UpdateRollImpactDamage`. El multiplicador doble solo vive mientras el impulso de YoYo está activo y se limpia al terminar, cancelarse o cambiar de escena; los impulsos normales siguen haciendo el daño actual.

### Límite de pared, retorno y cuerda visual

- Antes de lanzar, calcula en línea recta la distancia al primer obstáculo sólido en la dirección de salida. Usa los tilemaps/colliders sólidos reales del nivel, el radio del Centro (`collisionRadius`) y un margen de seguridad para que el Centro empiece a regresar antes de pegarse a la pared.
- Si no hay una pared en esa dirección, limita el recorrido máximo a **dos veces la distancia de desplazamiento de un dagazo normal**, para que no se pierda fuera del mapa. Un hueco, lava u obstáculo distinto de pared sigue siendo peligroso y debe respetar las protecciones actuales del Centro; YoYo no le concede inmunidad.
- Cuando alcance el punto de retorno calculado, recógelo hacia la posición actual del jugador mediante la cuerda. El regreso también debe respetar paredes, celdas no transitables y huecos; si la ruta directa está bloqueada, usa `GridPathfinder`/la navegación existente o espera una ruta segura. Nunca lo teletransportes ni lo fuerces a través de una pared.
- Dibuja una cuerda de electricidad azul entre el jugador y el Centro durante el lanzamiento y el retorno. Debe tener zigzag, halo y núcleo brillante coherentes con `LightningBoltFx`/`EnergyCenterElectricBurst`, con parpadeo breve similar a los rayos del juego. Es solo visual: sin collider, daño ni bloqueo.
- Mantén vivos los extremos de la cuerda siguiendo al jugador y al Centro. No llames a una animación que cree efectos nuevos cada frame; reutiliza/actualiza el efecto y destrúyelo al terminar el ciclo, morir cualquiera de los dos o cambiar de escena.

### Restricciones

- No cambiar el daño recibido por el Centro, el daño de la daga del jugador, sus rangos ni la velocidad de ataque.
- No dar daño al jugador por tocar el Centro ni permitir que la habilidad lo empuje repetidamente contra el mismo jugador.
- No afectar a los Centros absorbidos dentro de un libro, en respawn o cayendo en un hueco.

### Aceptación

- Sin comprar YoYo, contacto jugador-Centro conserva exactamente el comportamiento actual.
- Con YoYo, un contacto válido lanza el Centro en dirección opuesta al jugador y muestra la cuerda eléctrica; el Centro regresa antes de la pared o al alcanzar la distancia máxima.
- La velocidad base del ciclo es 2× la efectiva del dagazo; cada nivel de Velocidad de Daga la incrementa según la fórmula indicada. El impacto rodante del YoYo hace 2× el daño normal de daga con sus mejoras y una sola tirada crítica.
- No atraviesa geometría, no genera activaciones repetidas al mantener contacto y no altera los demás impulsos del Centro.
- El desbloqueo sobrevive guardar/cargar y se limpia al empezar una partida nueva.

---

## P02 — Botón de mostrar/ocultar en la caja de objetivos

### Prompt para implementar

Audita `LevelObjectivesPanel` y los patrones de botones runtime en el HUD. Convierte el encabezado actual de objetivos en un control realmente accionable y simplifica su presentación.

### Comportamiento

- Conserva `LevelObjectivesPanel` como única fuente y panel de objetivos; no crees otra caja o sistema paralelo.
- En `Build`, añade un `Button` con `Image` en el encabezado. Al pulsarlo debe plegar/desplegar el cuerpo y actualizar el tamaño del panel usando la misma lógica que el atajo actual. El botón debe tener una superficie de clic legible, recibir eventos del EventSystem y evitar que ese clic se interprete también como ataque.
- Dibuja por código un icono pixel art pequeño y claro para el estado: ojo abierto cuando la lista está visible y ojo tachado/cerrado cuando está plegada. Reutiliza una fábrica existente si ya ofrece un icono equivalente; de lo contrario crea una fábrica pequeña acorde con el HUD.
- El título queda como `OBJETIVOS` o `OBJETIVOS DEL TUTORIAL`, con el indicador de listo cuando corresponda. Elimina de todos los estados la instrucción textual `TAB: OCULTAR/VER` y cualquier `TAG` residual. El atajo Tab puede seguir funcionando como alternativa; no debe reemplazar el botón.
- Reduce la opacidad del fondo —el valor actual de `Panel` usa alpha 0.90— a aproximadamente 0.60–0.68. Conserva el contraste del borde y deja el texto y el icono opacos para que sigan siendo legibles sobre el mapa.
- Reacomoda el título y el icono dentro del ancho actual sin tapar las filas. Mantén la posición, el plegado por defecto, el tutorial, la espera de presentación de cámara del primer nivel, el estado de objetivos cumplidos y la lógica de `Refresh`.
- Si el jugador hace clic sobre el botón, no debe disparar una flecha/daga por debajo. Sigue el patrón existente de UI y `PointerOverUi`.

### Restricciones

- No cambiar qué objetivos aparecen, sus condiciones, sus colores de pendientes/completados ni sus contadores.
- No ocultar el panel permanentemente ni interferir con el input de escritura de ranura.
- Mantener Tab como opción de teclado salvo que la auditoría encuentre una restricción concreta de input; el texto del título ya no debe depender de él.

### Aceptación

- El botón abre y cierra la lista con clic y el icono refleja el estado real.
- El clic no activa un ataque debajo del HUD.
- El título ya no contiene `TAG` ni `TAB: ...`.
- El fondo es visiblemente semitransparente y las filas siguen siendo legibles.
- Tutorial, primer nivel y objetivos normales mantienen sus flujos y datos actuales.

---

## P03 — Conejo blanco con vida alta y feedback al recibir daño

### Prompt para implementar

Audita `EasterRabbit`, `Health`, `HitFeedback`, `DamageNumber`, `EnemyTargeting`, `Targetable` y los peligros ambientales que aplican daño por collider o área. El conejo debe poder recibir daño del escenario y mostrar cuánto recibió, pero no debe convertirse en objetivo de los enemigos.

### Vida, identidad y daños

- El conejo se crea en runtime desde `EasterRabbit.SpawnForEggs` y dibuja su sprite en el hijo `Dibujo`. Configura en esa creación una vida máxima de **10,000 HP** y vida inicial completa en cada conejo nuevo.
- Permite que peligros y ataques de área ambientales que ya dañan objetos con `Health` puedan dañarlo. Audita cómo cada hazard encuentra `Health` para que el collider correcto del conejo sea detectable; no agregues un collider gigante que bloquee al jugador, al Centro o el movimiento del propio conejo.
- No registres al conejo como `Targetable`, enemigo, aliado combatiente ni enemigo convertido. No debe entrar en `EnemyTargeting`, `Targetable.FindNearest*`, prioridades de focus, lista de enemigos ni lógica de rescate. Si algún escaneo genérico por collider puede seleccionarlo como objetivo, añade una exclusión explícita por identidad/componente sin afectar a otros objetivos.
- Mantén el valor de HP en el modelo `Health`; no fabriques una barra de vida nueva si el conejo no usa una actualmente. Los 10,000 HP están para que ningún daño común lo mate, no para convertirlo en una unidad que atraiga ataques.
- No añadas muerte de enemigo, loot, score, respawn del conejo ni final de la ruta de huevos. Si daño acumulado llegara a dejarlo en 0 HP, conserva la entidad activa y su recorrido; procesa el feedback del golpe y recupera su vida con la API existente (por ejemplo, `Health.ReviveFull`) sin disparar loot ni efectos de muerte. No lo marques invulnerable: los golpes deben seguir registrándose y mostrando su daño.

### Feedback visual

- Al recibir daño, hacer un flash breve del sprite visible del hijo `Dibujo` y mostrar sobre el conejo un número flotante con la cantidad exacta recibida, usando el prefab y estilo existente de `DamageNumber`.
- Reutiliza el evento `Health.OnDamaged` y el prefab que expone `HitFeedback.FindSharedDamageNumberPrefab`. Como `HitFeedback` actualmente requiere un `SpriteRenderer` en el mismo GameObject que `Health`, adapta la conexión para apuntar explícitamente al renderer hijo o crea un adaptador pequeño y exclusivo de `EasterRabbit`; no generes otro sistema global de números ni cambies el feedback de enemigos.
- La posición del número debe seguir al conejo en mundo y permanecer sobre el sprite; el efecto de brinco (`visual.localPosition`) no debe separarlo visualmente del conejo. Desuscribe eventos y destruye cualquier feedback al limpiar el conejo o cambiar de escena.

### Restricciones

- El conejo conserva su recorrido aleatorio, pausas, saltos entre celdas y foco en huevos. El jugador puede seguir acercándose sin que el conejo huya.
- No recibe ataques deliberados como objetivo de la IA. Los ataques de área ambientales que lo alcancen pueden restar HP; no cambies el daño a jugador, Centro ni otros objetos.
- No crear una segunda cacería ni modificar `SecretEgg`/el contador de huevos.

### Aceptación

- Cada conejo creado tiene 10,000 HP y nunca es elegido como objetivo/focus de enemigos.
- Un hazard ambiental que alcance su collider le resta vida sin bloquear el paso normal del mapa.
- Cada golpe hace parpadear el sprite visible y muestra un `DamageNumber` con el daño correcto.
- El conejo sigue recorriendo los huevos y nunca suelta loot ni se destruye por la ruta normal de daño.

---

## P04 — Meteoritos de Espejo Roto homologados a los de las Grietas

### Prompt para implementar

Audita `PredictiveMeteorBarrage`, `MeteorStormAttack` y `MeteorVisualFactory`. Homologa el tamaño de la roca y la escala/animación del indicador de impacto de los meteoritos que aparecen con Espejo Roto, usando como referencia el ataque de meteoritos de las Grietas.

### Homologación visual

- Conserva el mismo arte generado por `MeteorVisualFactory.Rock` y `MeteorVisualFactory.Ring`; no introduzcas sprites externos ni una roca redibujada distinta.
- Usa los mismos parámetros efectivos de escala de roca que `MeteorStormAttack` (actualmente el ataque de Grieta usa `meteorScale` y `PredictiveMeteorBarrage` parte de `MeteorScale = 0.7`). Compara el tamaño en pantalla durante toda la caída, no solo el valor final: la roca del espejo debe verse igual de grande al entrar desde arriba, acercarse al suelo y tocarlo.
- Iguala el tamaño visible del anillo al del ataque de Grieta: contempla toda su animación de inicio a fin, alpha, pulso y radio efectivo; no compares solo `Transform.localScale`, porque el sprite del anillo tiene sus propios bounds. Reutiliza constantes/configuración común cuando sea práctico para evitar que vuelvan a divergir.
- Mantén el tinte/contraste que identifica el meteorito de Espejo Roto si la Grieta usa otro color. La homologación solicitada es de arte, escala y lectura; conserva la diferencia de color necesaria para reconocer de qué ataque viene.

### Ciclo de aviso y caída

- El punto calculado por `PredictiveMeteorBarrage.Predict()` queda fijo desde que aparece el indicador. Si el jugador se aleja o cambia de dirección, el anillo no lo persigue y la roca no se convierte en proyectil teledirigido: al terminar el aviso, la roca aparece arriba y cae verticalmente desde `FallHeight` hasta ese punto, como una roca de `MeteorStormAttack`.
- La roca y el anillo deben compartir exactamente el mismo punto de impacto. No recalcular el destino entre aviso, caída y daño.
- Conserva la duración de aviso/caída, frecuencia, máximo de meteoritos activos, fórmula predictiva, radio de daño, daño, partículas y sacudida de cámara actuales. Este punto es visual y de lectura del ataque, no un rebalanceo.
- Asegura que al detener el Espejo Roto, morir el jugador o cambiar de escena se limpien tanto anillos como rocas en vuelo; no deben quedar meteoritos suspendidos.

### Restricciones

- No alterar `ShatteredMirrorRage`, la tensión de grietas ni el ataque de meteoritos de las Grietas.
- No hacer que el anillo siga al jugador después de mostrarse ni que la roca corrija su ruta durante la caída.
- No cambiar qué entidades reciben daño.

### Aceptación

- Roca y marcador de los meteoritos del Espejo Roto tienen el mismo tamaño visible que sus equivalentes de Grieta durante todo el ciclo.
- Al aparecer el aviso queda fijado el lugar; el jugador puede salir de ahí y la roca cae desde arriba al indicador que vio.
- Daño, ritmo, predicción, colores distintivos y ciclo de vida se conservan.
- Al terminar el efecto o cambiar de escena no quedan indicadores ni rocas huérfanas.

