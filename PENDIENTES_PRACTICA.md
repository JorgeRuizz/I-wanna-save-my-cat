# Lista única de pendientes para practicar con IA

Este archivo reemplaza las listas anteriores cuyo nombre contenía `pendiente`. Cada Pxx está escrito para enviarse por separado a una IA: primero debe auditar el proyecto y después implementar únicamente ese punto y sus dependencias necesarias.

## Cómo trabajar con esta lista

1. Empieza por P01 y envía solo un prompt por turno.
2. Pide a la IA que compruebe el comportamiento actual en código antes de cambiarlo. La auditoría es el comienzo del trabajo, no su resultado.
3. Al cerrar cada punto, revisa qué archivos cambió, qué casos comprobó y qué quedó pendiente. Luego elige el siguiente Pxx.
4. Si durante la lluvia de ideas cambia una decisión, actualiza el prompt antes de implementarlo. No hace falta conservar ideas que ya descartaste.
5. En este proyecto de Unity, confirma también escena/prefab, guardado, input, colisiones, profundidad y limpieza al morir o cambiar de escena cuando el sistema afectado los use.

## Ejemplo: de una idea inicial a un prompt implementable

La lluvia de ideas sirve para convertir una sensación o un síntoma en decisiones comprobables. No significa que la IA deba inventar requisitos: las preguntas sirven para que tú confirmes qué resultado quieres y qué comportamientos se deben conservar.

### Antes: idea sin contexto

> La araña se atora junto a la grieta. Arréglala.

Esto comunica el síntoma, pero deja sin respuesta qué camino intenta tomar, cuándo ocurre, qué debe conservar la IA y cómo se reconoce una solución.

### Lluvia de ideas que concreta la petición

- **Situación:** la araña está en un pasillo sin salida junto a una grieta y trata de alcanzar una grieta cercana al otro lado de una pared.
- **Esperado:** rodear la pared por un camino transitable o elegir un destino alcanzable; nunca intentar caminar atravesando la esquina.
- **Límites:** conservar sus objetivos, ataques y rapidez; no recalcular rutas costosas cada frame ni quedar oscilando entre dos grietas.
- **Comprobación:** repetir con una grieta detrás de pared, con otra grieta accesible y con una ruta bloqueada por un obstáculo dinámico.

### Después: prompt listo para implementar

> Implementa P05 de `PENDIENTES_PRACTICA.md`. Reproduce el atasco de la araña en un corredor sin salida junto a una grieta. Audita qué objetivo elige, cómo construye la ruta y cómo participan `GridPathfinder` y `DynamicObstacles`. Si la ruta a la grieta cruza una pared o no es alcanzable, busca un camino transitable o cambia a otro destino válido. Recalcula solo al cambiar el objetivo, invalidarse la ruta o modificarse el mapa; evita atravesar paredes, oscilaciones y búsquedas por frame. Conserva ataques, vida, cooldowns y prioridades actuales. Aceptación: la araña rodea la pared cuando hay ruta; si no la hay, espera o elige otra ruta de forma controlada y vuelve a intentarlo cuando cambie el mapa.

La diferencia es que el prompt final dice **dónde ocurre, qué debe hacer, qué no debe cambiar y cómo comprobarlo**. Ese mismo patrón se usa en los puntos siguientes.

---

## Auditoría breve de requisitos que ya existen

### Selección de flechas con TAB — base ya implementada

La función básica de TAB ya está en `PlayerAttack`: recorre los tipos del array `Rotables`, ignora los bloqueados o sin munición y no actúa con el mundo detenido ni al escribir el nombre de una ranura. `LevelObjectivesPanel` usa O para mostrar/ocultar objetivos. **No reconstruir esa función desde cero.**

Lo pendiente de flechas es que el orden pueda personalizarse desde el libro, que el inventario use ese mismo orden y que TAB lo respete. P01 y P02 cubren esa extensión.

## Orden recomendado

| Orden | ID | Pendiente | Dependencia |
|---:|---|---|---|
| 1 | ✅ P01 | Ordenar flechas desde el libro | Define el orden canónico |
| 2 | ✅ P02 | Hacer que TAB use el orden elegido | Requiere P01 |
| 3 | ✅ P03 | Protección acumulativa contra fuego | Independiente |
| 4 | ✅ P04 | Frases contextuales de la araña | Independiente del pathfinding |
| 5 | ✅ P05 | Ruta de araña bloqueada por pared | Pathfinding/obstáculos actuales |
| 6 | ✅ P06 | Recuperación de enemigos metidos en paredes | Detección de pared y ciclo de spawns |
| 7 | P07 | ✅ Separar flechas que se amontonan al caer | Sistema de pickups/loot |
| 8 | ✅ P08 | Rediseñar visualmente los espejos de pared | Fábrica de sprite/efectos visuales |

---

## P01 — ✅ Ordenar las flechas desde la página del libro

### Prompt para implementar

Audita la página de explicación de flechas del libro del gato, incluyendo `AbilityBookPageMenu`, el HUD/inventario de flechas, `PlayerAttack`, `PlayerAmmo` y `SaveSlots`. Añade a esa página una sección visual con los sprites/iconos de los tipos de flecha que el jugador puede manejar y una forma clara de reordenarlos, idealmente arrastrando sus fichas.

El orden inicial de la página debe salir del orden canónico actual del inventario/HUD. Cuando el jugador cambie el orden, actualiza **la misma fuente de datos** que usa el inventario; no mantengas una lista visual paralela que pueda desincronizarse. La siguiente ficha debe ocupar el espacio dejado por la anterior y cada tipo debe aparecer una sola vez.

Conserva cantidades, desbloqueos y tipo equipado: ordenar no entrega, elimina ni consume flechas. Muestra una respuesta visual clara mientras se arrastra y al soltar; descarta el cambio si el arrastre termina fuera de una posición válida. Las fichas con cero flechas pueden seguir apareciendo para que el jugador organice su inventario, pero deben indicar que están vacías y nunca recibir munición por reordenarse. No permitas ordenar tipos que el juego considera no seleccionables sin revisar primero su propósito actual.

Inspecciona el guardado por ranura. Guarda el orden personalizado asociado a la partida para que no se pierda al cerrar/cargar, reutilizando el formato de guardado vigente y dando un orden inicial válido a ranuras antiguas sin datos. Si existe una fuente canónica que ya persiste el orden, úsala en vez de añadir otro campo redundante. La ordenación debe actualizar HUD e inventario inmediatamente y no cambiar la flecha equipada.

### Aceptación

- La página del libro muestra los iconos correspondientes a los tipos válidos.
- El jugador puede reordenarlos y ve el mismo orden en el inventario/HUD.
- El cambio no modifica munición, desbloqueos ni tipo equipado.
- El orden se conserva por ranura al guardar y cargar; guardados antiguos reciben un orden inicial seguro.
- No hay fichas duplicadas, saltos vacíos ni drag-and-drop activo mientras otra interfaz bloquea el input.

**Estado:** implementación realizada. Falta comprobar visualmente en Unity el arrastre, el reordenamiento del HUD y la conservación del orden después de guardar/cargar.

---

## P02 — ✅ Sincronizar TAB con el orden personalizado de flechas

### Prompt para implementar

La rotación básica con TAB ya existe en `PlayerAttack.CycleEquippedArrow`; audita esa implementación y los cambios de P01 antes de tocarla. Sustituye únicamente el orden fijo de rotación por el orden canónico personalizado del inventario/libro.

Al pulsar TAB, avanza a la siguiente flecha desbloqueada, manualmente seleccionable y con al menos una unidad disponible, siguiendo el orden elegido por el jugador. Omite los tipos vacíos o no seleccionables, continúa desde el principio al llegar al final y no cambia nada si no existe otra opción válida. Actualiza la selección equipada, su indicador del HUD y el estado guardado usando el flujo ya existente.

Conserva los bloqueos actuales: no cambiar flechas mientras el mundo está pausado, durante diálogos/locks de input o al escribir el nombre de una ranura. No vuelvas a asignar TAB a los objetivos; esa acción usa O. Revisa si Luz/Telaraña u otros tipos son manualmente seleccionables o tienen un uso especial y no los habilites por accidente. El clic del HUD y TAB deben aplicar las mismas reglas de elegibilidad, sin gastar munición ni cancelar/cambiar un disparo ya liberado.

### Aceptación

- TAB sigue el orden que se ve en el libro y el inventario.
- Solo selecciona tipos elegibles con al menos una flecha; salta los vacíos.
- Si hay una sola opción disponible, no provoca cambios ni avisos falsos.
- El tipo seleccionado y el HUD quedan sincronizados, incluso después de cargar una ranura.
- O sigue mostrando/ocultando objetivos y los bloqueos de input se conservan.

**Estado:** implementación realizada. Falta comprobar en Unity la rotación real, los tipos especiales Luz/Telarana y el comportamiento de los botones agotados.

---

## P03 — ✅ Racha de impactos de fuego con inmunidad temporal al fuego

### Prompt para implementar

Audita cómo `FirePatch`/`BurningEffect` aplican daño al jugador, cómo `Health` registra un impacto aceptado, cómo se obtiene la dificultad actual y cómo se representa el estado visual del jugador. Implementa una protección temporal **solo contra daño de fuego** que permita escapar cuando el jugador permanece dentro de llamas.

Cuenta impactos de fuego consecutivos que realmente quitaron vida. Si transcurre un segundo sin recibir el siguiente impacto de fuego, reinicia el contador a cero. Al alcanzar el umbral de la dificultad activa, concede inmunidad al daño de fuego por esta duración:

| Dificultad | Impactos consecutivos | Inmunidad al fuego |
|---|---:|---:|
| Fácil | 3 | 3 segundos |
| Normal | 4 | 2 segundos |
| Difícil | 5 | 1 segundo |

Durante la inmunidad, ignora daño proveniente de todas las fuentes de fuego compatibles, pero no bloquees daño de enemigos, flechas, grietas u otros sistemas. No cuentes un contacto que fue rechazado por invulnerabilidad global, respawn, pausa u otra inmunidad: la racha representa daño recibido, no intentos de daño. Al conceder inmunidad, empieza una nueva racha desde cero; los golpes mientras es inmune no cuentan para activarla de nuevo.

Mientras el jugador esté en contacto con fuego, muestra una tonalidad roja y un efecto discreto de quemadura. Si gana inmunidad, conserva el efecto y permite atravesar el fuego durante esa ventana. Al terminar la inmunidad, si sigue dentro, el efecto visual continúa pero el daño normal vuelve y tendrá que acumular otra racha completa para obtener protección nuevamente. Al salir del fuego, detén todo daño pendiente, apaga el efecto y reinicia la racha.

Reutiliza las rutas existentes de contacto/daño y los materiales/efectos del jugador; no añadas un segundo collider ni cambies el knockback actual. La duración debe respetar la pausa, escala temporal y ciclo de vida del juego. Limpia contador, coroutine/timer, tintado y partículas al morir, respawnear, cambiar escena o destruirse el efecto de fuego.

### Aceptación

- Los umbrales y duraciones coinciden exactamente con la tabla.
- La racha se reinicia tras un segundo sin un impacto de fuego válido.
- La protección solo bloquea fuego, no otros daños.
- La animación permite escapar sin impedir el movimiento; al expirar, el fuego vuelve a dañar normalmente.
- Salir de las llamas quita el efecto y evita ticks tardíos.

**Estado:** implementación realizada en `Health`, `PlayerFireDamageProtection`, `FirePatch`, `BurningEffect`, `Arrow`, `PurpleFireTrap`, `HitFeedback` y `PlayerController`. La comprobación visual y de dificultad en Unity queda pendiente.

---

## P04 — ✅ Frases de la araña por estado, con voz correctora y oscura

### Prompt para implementar

Audita cómo la araña y otros enemigos muestran frases, qué eventos representan combate, ataque de telaraña, huida/curación y muerte, y cómo se evita repetir mensajes. Añade a la araña frases propias para cuatro situaciones. El tono debe recordar a una figura adulta severa que regaña y aconseja, pero manipula al jugador para atraerlo al bando oscuro. **Nunca digas que la araña es madre del jugador ni afirmes parentesco literal.**

1. **Combate normal, excepto al disparar la telaraña que atrae al jugador:** reproches, confusión y falsa familiaridad; puede insinuar que el jugador antes pertenecía al lado oscuro y que está desperdiciando su poder.
2. **Ataque de telaraña que atrae al jugador:** frases seductoras/manipuladoras que sugieren que estará mejor con las sombras y que el bando oscuro necesita su fuerza.
3. **Huida para curarse:** tono provocativo; deja claro que solo se está recuperando y regresará, para tentar al jugador a perseguirla.
4. **Muerte:** frases que comuniquen que terminó esta pelea, no la guerra, y que la araña volverá mejor preparada porque aprende de las habilidades del jugador. Esto anticipa una mecánica futura sin implementarla ahora.

Como inspiración de tono (no es texto obligatorio), pueden usarse ideas como: «¿Otra vez desobedeciendo?», «A tu lado oscuro le vendría bien alguien como tú», «Solo necesito recuperarme» y «Esta pelea termina aquí; la guerra, no».

Reutiliza el sistema actual de diálogo/frases, sus fuentes de pixel art, audio y reglas de prioridad. Dispara cada grupo al entrar en el estado correspondiente, con cooldown y selección aleatoria sin repetición inmediata; no desde cada `Update`. La muerte debe ganar prioridad frente a combate/huida y no dejar una frase viva tras destruir la araña o cambiar de escena. No cambies IA, ataque, cooldown, vida ni balance.

### Aceptación

- Cada uno de los cuatro estados tiene frases propias y no intercambia frases de otra categoría.
- No hay frase literal que diga que es la mamá del jugador.
- Las frases no hacen spam ni interrumpen textos de mayor prioridad.
- Al morir, solo se muestra la despedida de muerte y la araña no deja textos residuales.

**Estado:** implementación realizada en `SpiderPhrases` y conectada a los eventos de ataque, arpón, retirada y muerte de `SpiderAI`. Se agregaron frases en español e inglés; la comprobación visual de duración y prioridad en Unity queda pendiente.

---

## P05 — ✅ Araña atascada al buscar una grieta tras una pared

### Prompt para implementar

Reproduce el atasco descrito: la araña queda en un pasillo sin salida, junto a una grieta, y trata de alcanzar una grieta cercana que está del otro lado de una pared. Audita qué componente elige la grieta/destino, cómo se calcula el path y si el fallo ocurre durante la preparación, ejecución o recuperación del ataque de telaraña que atrae al jugador. No presupongas que el ataque es quien decide la ruta: confirma al propietario real.

Usa `GridPathfinder`, `DynamicObstacles` y las reglas vigentes de paredes, huecos, puertas y celdas bloqueadas. Si el destino más cercano no es alcanzable desde la región actual, elige otra grieta/destino transitable o busca una ruta de rodeo válida. Si no existe ruta, la araña debe dejar de empujar contra la esquina, esperar/moverse de forma controlada y reintentar cuando cambie el mapa o aparezca una ruta. Recalcula al cambiar el destino, invalidarse el camino o cambiar obstáculos; no hagas búsquedas por frame.

Evita oscilaciones entre grietas, teletransporte, atravesar paredes y hacer que el ataque de telaraña deje velocidad o estado de control atascado. Conserva la prioridad de objetivos, tiempo de curación, ataques, vida y velocidad fuera de este caso.

### Aceptación

- En el caso reproducido, la araña rodea la pared si hay ruta.
- Si no hay ruta, no intenta caminar a través de la esquina ni queda empujando indefinidamente.
- Cambios en puertas/obstáculos permiten reintentar sin reiniciar la ronda.
- Ataque y succión de telaraña siguen funcionando y limpian su estado al terminar.

**Estado:** causa confirmada en `SpiderHarpoonWeb`: al atrapar al jugador, la araña se movía en línea recta al rift más cercano. Ahora elige un portal alcanzable y recorre el path de `GridPathfinder`, recalculando a intervalos y ante bloqueos/cambios de destino. Validación en Unity pendiente.

---

## P06 — ✅ Recuperar enemigos que entran por error en una pared sin contarlos como muertos

### Prompt para implementar

Audita cómo `WallWalkState` detecta al jugador dentro de una pared, cómo se crean los enemigos desde grietas/huecos, el `EnemyStuckWatchdog`, el conteo de spawns/ronda, `Health.OnDied`, `Targetable` y los efectos de partículas moradas. Añade una recuperación para un enemigo que, por un bug, haya penetrado una pared sólida.

Primero distingue penetración real de pared de enemigos que legítimamente pueden caminar por una pared o tienen un collider/animación parcialmente superpuesto. Confirma la detección durante más de un frame y con la geometría de colisión real; evita basarte solo en el centro del sprite o en estar quieto. Conserva el watchdog de enemigos inmóviles como una ruta separada para no confundir “atascado” con “dentro de pared”.

Cuando se confirme la penetración accidental, ejecuta una salida visual breve: desactiva ataques, selección de objetivos, daño recibido y colliders del enemigo; anímalo descendiendo por debajo de la pantalla con muchas partículas moradas. Al desaparecer, devuelve ese mismo enemigo a su punto de aparición original (grieta o hueco) y restablece su estado vivo y comportamiento. Si la arquitectura exige reemplazar el objeto, transfiere correctamente el registro de ronda y el tipo de spawn para que siga contando como el mismo enemigo pendiente.

No lo proceses como una muerte normal: no soltar loot, no sumar una baja, no activar recompensas ni decrementos de enemigos pendientes. La recuperación no debe duplicar enemigos, invocar `OnDied` ni activar la condición de victoria/ronda por error. Guarda una referencia estable al origen al instanciarlo; no intentes inferirlo después por la grieta más cercana. Limpia la recuperación si el piso cambia o la ronda termina.

### Aceptación

- Una intersección accidental confirmada lo detecta; un solapamiento legítimo no.
- El enemigo cae con efecto morado, queda inofensivo durante la animación y vuelve a su spawn original.
- No genera loot/bajas ni altera el conteo de enemigos/ronda.
- `EnemyStuckWatchdog` conserva su trabajo actual y no crea recuperaciones duplicadas.

**Estado:** implementación realizada en `EnemyWallRecovery`, conectada desde `GoblinAI`. Confirma la celda de pared durante 0.4 s, excluye estados de atravesar/entrar al mapa, baja al enemigo con partículas moradas, cancela el arpón si aplica y lo devuelve al spawn usando `RescueToSpawn` sin `Kill` ni cambio de salud. El watchdog se conserva y su timer se reinicia. Validación en Unity pendiente.

---

## P07 — ✅ Evitar que flechas soltadas se amontonen en una sola loseta

### Prompt para implementar

Audita las rutas que dejan flechas como pickups al morir un enemigo, soltar loot o liberar lo que llevaba un slime. Sigue la lógica de `ArrowPickup`, `PickupBase`, la dispersión, el snap a losetas, colisiones y profundidad. Reproduce el caso donde varias flechas aparecen centradas en la misma loseta con rotaciones diferentes.

Distribuye cada pickup de flecha en un punto visible y separado. Si se generan varias en el mismo evento, calcula sus posiciones como un lote y reserva destinos distintos antes de instanciar; usa celdas de piso transitables cercanas cuando alcance el espacio y offsets pequeños validados si no lo hay. No elijas paredes, huecos, lava, cofres u objetos sólidos. Si literalmente no existe espacio suficiente, representa el excedente como una pila legible con contador en vez de superponer sprites/colliders sin explicación.

Normaliza la orientación visual de flechas del mismo tipo para que no parezcan rotadas al azar. Mantén distinguibles los tipos, cantidades y reglas de recoger; no conviertas flechas diferentes en una sola, no cambies la cantidad de loot ni su probabilidad, y evita que una colisión recoja varias copias en el mismo frame. Conserva el scatter de otros tipos de loot.

### Aceptación

- Una lluvia de varias flechas no produce sprites/colliders coincidentes en la misma posición.
- Todas conservan tipo, cantidad y orientación coherente.
- Cada pickup puede recogerse; ninguno cae en hueco, pared o dentro de un objeto.
- Otros loot conservan su dispersión actual.

**Estado:** implementación realizada en `PickupBase` y `ArrowPickup`. Los destinos de dispersión de flechas ahora rechazan celdas que ya estén reservadas por otro pickup de flecha activo y buscan una celda caminable libre usando las validaciones compartidas de paredes, huecos y objetos. Los demás pickups conservan su scatter normal. Las flechas mantienen una orientación uniforme para que su diseño sea legible. Validación visual en Unity pendiente.

---

## P08 — ✅ Espejos de pared oscuros con magia morada sutil

### Prompt para implementar

Audita `MirrorSpriteFactory`, el render del espejo completo/roto, las referencias de `BreakableMirror`, sorting layer/profundidad, daño, reparación y efectos de grieta. Rediseña la presentación visual del espejo de pared para que se perciba como un objeto del enemigo y de magia oscura: marco/cristal más oscuro, energía morada que emana de él y electricidad sutil inspirada en la grieta.

Mantén el tamaño actual respecto a la loseta, la orientación anclada a pared, la silueta reconocible como espejo y el contraste necesario para distinguirlo del muro. Reemplaza la paleta del arte existente de forma coherente; no pongas simplemente una capa morada sobre el brillo azul actual. Usa tonos morados/negros y pequeños acentos eléctricos. La electricidad debe acompañar la superficie sin tapar el reflejo, el contorno, el estado completo/roto ni los avisos de reparación.

Implementa el diseño en la fábrica visual vigente o en el componente visual ya asociado. Si usas partículas animadas, reutiliza un patrón ligero, no asignes memoria cada frame y límpialas al desactivar/destruir/cambiar escena. No alteres collider, salud, daño, reflejo, reparación, precio, generación procedural, cantidad de espejos ni mecánica del espejo roto.

### Aceptación

- El espejo completo y el roto usan una estética oscura morada coherente con las grietas.
- La electricidad es sutil y no tapa los detalles que permiten reconocer el estado del espejo.
- Mantiene tamaño, profundidad, colisiones, interacción, reparación y generación actuales.

**Estado:** implementación visual realizada en `MirrorSpriteFactory` y `BreakableMirror`. Los sprites conservan la resolución, el anclaje y la silueta, pero ahora usan marco y cristal violeta oscuro, reflejo lavanda y destellos eléctricos pixelados en dos variantes que alternan suavemente. Los estados entero y roto tienen sus propias variantes y conservan la lectura de las fisuras. No se modificó la lógica de daño, reflejo ni reparación. Validación visual en Unity pendiente.

---

## Cierre de cada pendiente

Al implementar un Pxx, informa:

- qué scripts, prefabs o escenas cambiaste y por qué;
- qué comportamiento previo reutilizaste;
- qué criterios verificaste y cuáles requieren probarse manualmente en Unity;
- cualquier supuesto o límite que quede pendiente.

No marques como probado visualmente algo que solo se revisó en código. No implementes dos Pxx a la vez salvo que el usuario lo pida explícitamente.
