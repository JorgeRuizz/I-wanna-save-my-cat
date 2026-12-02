# Plan de actualización del bookshelf y los libros de conocimiento

**Estado:** Fases 0–2 implementadas; Fases 3–7 implementadas en código, pendientes de revisión visual y de juego en Unity.  
**Alcance:** niveles procedurales, minijuegos de los libros, transporte del Centro de Energía y puerta del pasillo de salida.  
**Pendiente:** revisión manual en Unity; los minijuegos de índice 1 y 2 siguen provisionales y no bloquean la salida hasta que sean jugables.

## 1. Resultado que se busca

El bookshelf deja de ser el lugar donde se inicia directamente cada desafío. Habrá **un solo bookshelf**, situado en la entrada del pasillo de salida. Será un archivo: permite consultar los tres minijuegos, leer su información y volver a jugar únicamente los que ya se vencieron.

Los tres desafíos iniciales se representan también con **tres libros físicos**, repartidos al azar por el mapa procedural: uno por minijuego y sin duplicados. El jugador debe llevar el Centro de Energía hasta un libro y activarlo. El Centro se acomoda sobre el libro abierto, se presenta la interfaz de libro existente y empieza el desafío. Cuando el Centro gana, el libro se cierra, se convierte en una miniatura flotante que sigue al Centro y se lleva al candado de salida que le corresponde.

La salida conserva sus condiciones actuales de llaves de Grieta y de proximidad del Centro. El conocimiento que transportan los libros se integra como un requisito adicional, guardado por separado para no confundirlo con las llaves físicas.

## 2. Lo que existe hoy en el proyecto

Estos puntos se comprobaron en los scripts actuales y condicionan el orden de trabajo:

| Sistema | Implementación actual | Implicación para el plan |
|---|---|---|
| Generación del bookshelf | `ProceduralLevelGenerator.PlaceBookshelves()` conserva un solo estante y busca una posición apoyada contra pared cerca de la entrada del pasillo; los extras de una escena se eliminan durante la generación. | La posición queda reservada para el archivo único. La colocación de libros físicos corresponde a la Fase 3. |
| Interacción actual | `BookshelfArchive` muestra `Archivo de minijuegos (E)` al jugador cercano y abre `BookshelfArchiveWindow`. El selector permite consultar los tres desafíos. | El archivo solo ofrece rejugar juegos con victoria guardada y `BuildPlayArea` válido. El primer inicio vendrá de los libros físicos de las Fases 3–4. |
| Menú y página de libro | `AbilityBookWindow` ya presenta la interfaz de libro, información, vista previa, pausa del desafío y controles. No pausa el gameplay normal; bloquea el input del mago, oculta el HUD y desenfoca el gameplay. | Reutilizarla para ejecutar cada minijuego. No cambiar su política de pausa durante esta actualización sin una instrucción aparte. |
| Minijuegos | `BookshelfChallenge.InfoForGame()` tiene una ficha completa para el índice 0 y fichas/carátulas de muestra para los índices 1 y 2, ambos con `BuildPlayArea = null`. | La ficha del 0 reutiliza `BalanceMiniGame`. Los otros dos siguen sin botón de juego y sus conceptos deben aprobarse antes de implementarlos. |
| Victoria y recompensa | `BalanceMiniGame.Win()` llama a `AbilityBookProgress.MarkDone`, genera la clave con `MiniGameCodes.For()` y entrega la recompensa existente. | La victoria debe seguir siendo la única fuente de “minijuego vencido”; después de ella se crea o reconstruye el libro transportable. |
| Progreso persistente | `AbilityBookProgress.Completed` y `Delivered` almacenan victorias/entregas por piso y juego como texto estático. `SaveSlots` captura y restaura los campos estáticos de esa clase; victoria y entrega fuerzan un autoguardado. | Mantener los estados separados e idempotentes. No duplicar el progreso en otra estructura. |
| Salida, llaves y libros | `LockProgress` registra llaves de Grieta usadas y pendientes. `FlyingKeyEffect` abre su candado; `KnowledgeBookPickup` registra aparte la entrega del libro del mismo color. La puerta combina los requisitos y después requiere al Centro cerca para forzarla. | El estado de los libros sigue separado del de las llaves. Solo cuentan los minijuegos implementados en un pasillo procedural. |
| Candados y color | `MiniGameCodes` asocia cada índice de minijuego con un índice/color de candado. La clave se conoce al ganar ese minijuego; la llave sigue viniendo del guardián de Grieta. | Mantener el emparejamiento 0→0, 1→1 y 2→2, validándolo contra el orden real de `LevelExitDoor.rifts`. |
| Generación de libros físicos | `ProceduralLevelGenerator.PlaceKnowledgeBooks()` crea los índices no entregados; `KnowledgeBookPickup` lee, sigue al Centro y se entrega en el icono del candado de su color. | Una semilla local por mapa/piso conserva posiciones y no altera el azar global. El trigger permanece no sólido y se desactiva al transportar el libro. |
| Sprites y profundidad | `BookshelfSpriteFactory`, `BookPageSpriteFactory`, `AbilityBookCoverFactory`, `SortingGroup` y el orden por profundidad resuelven la presentación de mueble y libros. | Reutilizar arte y reglas de profundidad; evitar depender de sprites externos nuevos. |

## 3. Reglas de progreso que debemos conservar

Conviene mantener tres estados diferentes; “ganado”, “lo llevo” y “entregado” no son sinónimos:

1. **Desafío no vencido:** el libro de ese desafío aparece en el mapa y permite iniciarlo mediante el Centro. El bookshelf del pasillo deja consultar su ficha, pero no ofrece `Play`.
2. **Desafío vencido, libro no entregado:** `AbilityBookProgress.IsDone(floor, game)` ya es verdadero. El bookshelf habilita `Play` para volver a jugarlo. Un libro cerrado sigue al Centro y falta entregarlo en el candado.
3. **Libro entregado:** se conserva después de morir y recargar la escena; no vuelve a aparecer en el mapa ni a seguir al Centro. El candado correspondiente registra el conocimiento entregado.

La entrega no debe borrar `Completed`: vencer es permanente para ese piso, y entregar es un segundo progreso. Si el jugador muere después de vencer pero antes de entregar, al reconstruir el nivel debe reaparecer la miniatura siguiendo al Centro. Así no se pierde el trabajo hecho ni se crea un duplicado del desafío.

### Decisión recomendada para los tres libros del mapa

Crear **tres identidades fijas, una por minijuego, y sortear solo sus ubicaciones**. Se entiende “libros aleatorios” como posiciones aleatorias y orden de hallazgo impredecible, no como tres libros que puedan repetir el mismo desafío. La variedad puede cambiar por partida/piso si se conserva una asignación guardada y estable durante ese piso.

Si se desea que cada libro pueda iniciar cualquiera de los tres juegos, eso requiere otra regla de reparto y un mecanismo para que no falte uno; no conviene sortear duplicados sin resolver primero cómo se obtiene el tercero.

## 4. Arquitectura propuesta

### A. Archivo en el pasillo

- Mantener `Bookshelf` como representación visual del mueble, pero retirar de su papel todo lo relacionado con romper, recibir daño o soltar loot. Evaluar si se cambia su herencia de `BreakableLootObjectBase` a `MonoBehaviour`; hacerlo cuando el generador ya use el nuevo flujo para evitar regresiones.
- Sustituir la responsabilidad de `BookshelfChallenge` por un controlador de archivo, por ejemplo `BookshelfArchive`. Al interactuar con el bookshelf abre un selector de tres libros.
- El selector muestra los tres minijuegos desde el inicio. Al seleccionar uno, presenta su información completa aunque esté sellado. `Play` solo aparece o se habilita si el juego tiene `BuildPlayArea` válido **y** ya está vencido (`AbilityBookProgress.IsDone`).
- El archivo no otorga el libro de transporte ni vuelve a marcar una victoria. Sirve para consultar y rejugar.

### B. Libros del mapa y movimiento del Centro

- Añadir un componente propio para el ejemplar físico del mundo, por ejemplo `KnowledgeBookPickup`, con identidad `(piso, juego)`, sprite cerrado, collider de interacción y datos visuales.
- Añadir un controlador de interacción del Centro, por ejemplo `EnergyCenterBookInteraction`, o adaptar un módulo existente si ya expone la API necesaria. El prompt se muestra solo cuando el jugador está cerca para interactuar y el Centro vivo está dentro del rango del libro.
- Al confirmar la interacción, mover el Centro con una transición controlada hacia el punto de lectura del libro. No teletransportarlo ni usar fuerzas que lo hagan salir del piso, chocar con paredes o caer en huecos. Desactivar su persecución automática solo durante esa acción.
- En el punto de lectura, mostrar el libro abierto debajo del Centro con el orden de dibujo correcto. Iniciar el desafío dentro de `AbilityBookWindow` usando el minijuego asociado.
- Si se cancela el proceso antes de ganar, cerrar/restaurar la presentación y dejar el libro sin vencer en el mundo, sin marcar progreso ni consumir otra recompensa.

### C. Miniatura que sigue al Centro

- Reutilizar como referencia el patrón de seguimiento y entrega de `FlyingKeyEffect`, pero crear un efecto separado para el libro: sigue al **Centro**, no al jugador; usa un ícono cerrado; mantiene una separación visual propia y se acomoda si hay más de un libro pendiente.
- Al acercarse el Centro al candado de color correspondiente, la miniatura vuela al icono, hace una animación/efecto breve y marca `Delivered` para `(piso, juego)`.
- Derivar el libro que debe seguir de `Completed && !Delivered`, o guardar un campo explícito si durante la implementación aparece una razón concreta para distinguir “en el suelo” de “siguiendo”. Evitar estados redundantes.

### D. Progreso y puerta

- Usar `AbilityBookProgress.Delivered`, ya añadido en la Fase 3. Conectar `MarkDelivered` a la entrega idempotente y verificar su persistencia/restablecimiento con el guardado actual.
- No usar `LockProgress.SetUnlocked()` para entregar un libro. Ese método significa que la llave de una Grieta llegó y se usó.
- La puerta evalúa cada índice como una pareja de requisitos: **llave de Grieta usada + libro de conocimiento entregado**. Visualmente, cada uno de los tres candados solo se muestra completamente abierto cuando ambos requisitos se cumplen. Si la implementación UI actual no permite representar estados parciales claramente, mantener el candado cerrado y añadir un indicador secundario de libro/clave.
- Conservar sin cambios el requisito actual de Centro cerca, el tiempo de forzado, el pasillo, las llaves y la secuencia de salida.

## 5. Fases de desarrollo

Cada fase se termina y se revisa antes de empezar la siguiente. Los nombres de clases sugeridos son provisionales; se pueden ajustar al estilo final del proyecto.

### Fase 0 — Contratos y contenido de los minijuegos

**Objetivo:** dejar definidos los tres desafíos y sus fichas antes de conectar interacciones físicas.

**Trabajo:**

- Confirmar nombres, objetivo, instrucciones, controles, dificultad, recompensas y color/candado de cada minijuego.
- Revisar el minijuego de índice 0 (primero para el jugador), que ya implementa `BalanceMiniGame`.
- Dar una ficha y una carátula provisional a los índices 1 y 2. Se pueden consultar, pero no habilitar `Play` hasta que tengan lógica jugable y una condición de victoria.
- Conservar el comportamiento actual de repetición: una victoria otorga el plan guardado; volver a ganar en otra sesión vuelve a otorgar ese mismo plan. `GrantReward()` evita duplicarlo dentro de la misma ejecución de victoria.
- Confirmar que el progreso es por piso y que los índices se alinean con los colores/elementos de `LevelExitDoor.rifts`.

**Contenido de muestra definido el 8 de noviembre de 2026:**

| Índice interno | Nombre | Idea y carátula | Estado |
|---|---|---|---|
| 0 (primero) | **El peso del mundo** | El Centro de Energía real del piso junto a un hueco de lava; la ficha describe el minijuego `BalanceMiniGame` que ya existe. | Consultable y jugable. Color, clave y recompensa usan los sistemas existentes. |
| 1 (segundo) | **El puente de ceniza** | Cruzar losas que se hunden sobre lava y reunir tres brasas; carátula de puente pixel art sobre un canal incandescente. | Ficha y arte ficticios/provisionales. No jugable, `BuildPlayArea = null`. |
| 2 (tercero) | **La órbita del umbral** | Guiar al Centro por una órbita inestable, recoger tres fragmentos y entrar a un umbral alineado; carátula de núcleo azul con fragmentos orbitando. | Ficha y arte ficticios/provisionales. No jugable, `BuildPlayArea = null`. |

Las carátulas se generan en código y aparecen junto al título en la página. Las fichas 1 y 2 llevan la marca **“FICHA PROVISIONAL · AÚN NO JUGABLE”**. La información, controles, dificultad, objetivo y recompensa de esos dos juegos no son diseño aprobado: son contenido temporal para la fase de consulta.

**Matriz al cerrar esta fase:**

| Juego | Consultar información | Iniciar/continuar juego | Cuenta como vencido |
|---|---|---|---|
| Índice 0 | Sí | Sí, según el flujo existente de `BalanceMiniGame` | Solo al ganar (`AbilityBookProgress.MarkDone`) |
| Índices 1 y 2 | Sí, ficha provisional | No | No; no tienen rutina que pueda marcar victoria |

**Aceptación:** cada desafío tiene ficha y carátula; la del primero reutiliza el sprite real del Centro y muestra lava cerca; los otros dos están marcados como muestras; ningún botón inicia un juego si su `BuildPlayArea` es nulo.

### Fase 1 — Shelf único en la entrada del pasillo

**Objetivo:** cambiar únicamente la colocación y la función física del mueble.

**Trabajo:**

- En `ProceduralLevelGenerator`, dejar de ejecutar `EnsureThreeBookshelves()` y `PickBookshelfZone()` para repartir tres shelves por el mapa.
- Crear/reutilizar un solo bookshelf en la boca del pasillo de salida, sin bloquear la puerta, el tile de paso, la ruta del Centro ni la interacción con el pasillo.
- Mantener un fallback seguro cuando el generador no logre tallar el pasillo: ubicar el archivo en un punto de acceso de la zona de salida, sin bloquear la puerta.
- Quitar el vínculo entre shelf y `BookshelfChallenge` directo.
- Conservar el arte y la profundidad. La interacción del archivo se conecta en la Fase 2, ya con el selector listo; el estante no debe tener vida ni generar loot.

**Aceptación:** exactamente un bookshelf visible en el acceso al pasillo; no quedan shelves de desafío repartidos por las salas; el shelf no bloquea el paso ni se puede romper para conseguir loot. Su interacción con el archivo queda conectada en la Fase 2.

### Fase 2 — Selector/archivo de los tres minijuegos

**Objetivo:** convertir el bookshelf del pasillo en una biblioteca de consulta y rejuego.

**Estado de implementación:** el shelf abre un selector con los tres títulos, carátulas y estados; cada entrada muestra su ficha. El único botón de rejugar requiere victoria guardada y `BuildPlayArea` válido. El acceso temporal de prueba del HUD se retiró; el códice también exige victoria para ofrecer rejuego. Los índices 1 y 2 no crean planes de recompensa aleatorios mientras sean fichas provisionales.

**Trabajo:**

- Crear una interfaz para elegir entre los tres libros, reutilizando `AbilityBookWindow`, `AbilityBookGameInfo`, `AbilityIconRegistry` y los estilos pixel existentes donde sea adecuado.
- Mostrar cada minijuego con título, imagen/representación de libro, estado y acceso a su ficha completa.
- Permitir abrir la ficha informativa de cualquier juego desde el comienzo, incluso sellado.
- Separar la acción de “ver información” de “iniciar juego”. `Play` solo se permite para el juego correspondiente si `IsDone` ya es verdadero y el minijuego está implementado.
- Mostrar un mensaje legible de conocimiento pendiente en lugar de una página vacía; mantener controles e información final de la Fase 0.
- Ocultar el antiguo botón de prueba o cualquier camino que permita iniciar minijuegos desde un shelf suelto.

**Aceptación:** los tres libros se pueden seleccionar y consultar; un save nuevo no permite jugar desde el archivo; un juego vencido sí muestra `Play`; no se puede iniciar el 2 o 3 mientras sean stubs. Revisión visual pendiente dentro de Unity.

### Fase 3 — Generación de libros físicos

**Objetivo:** repartir tres ejemplares por el piso procedural, separados y alcanzables.

**Estado de implementación:** cada piso procedural genera un ejemplar por índice todavía no entregado. Los índices 0, 1 y 2 permanecen fijos; una semilla local derivada de `ProceduralLevelSeed` y del piso conserva las ubicaciones al recargar sin consumir el azar global del mapa. Cada libro usa su carátula, guarda piso/índice/si ya fue vencido y tiene un collider de proximidad en modo trigger, sin bloquear el paso. `AbilityBookProgress.Delivered` guarda la entrega por piso/minijuego para impedir reapariciones futuras.

Los libros vencidos pero no entregados ahora se reconstruyen como miniaturas seguidoras del Centro. Los libros entregados no se generan.

### Fase 4 — Requisito de proximidad del Centro y lectura

**Estado de implementación:** la interacción exige que jugador y Centro vivo estén cerca del libro, que no haya otra ventana abierta y que el desafío no esté vencido. Al pulsar E, el Centro se acomoda con pasos comprobados contra paredes, peligros y huecos; durante la aproximación y lectura se detiene su seguimiento normal, y cualquier golpe interrumpe el bloqueo. El libro muestra una ilustración abierta debajo del Centro y abre la ventana existente. Cancelar, perder al jugador/Centro, recibir un golpe o destruir el objeto de libro suelta el bloqueo y deja el desafío sin marcar como vencido.

### Fase 5 — Victoria, cierre y libro transportable

**Estado de implementación:** `BalanceMiniGame.Win()` conserva el registro de victoria y la entrega idempotente de la recompensa. El resultado queda visible 2,5 segundos; después la ventana se cierra, el libro se vuelve una miniatura seguidora del Centro y `Completed && !Delivered` permite reconstruirla tras recargar. Abandonar sin victoria mantiene el libro cerrado e interactuable. La entrega al candado y el requisito de salida siguen reservados para la Fase 6.

**Trabajo:**

- Añadir colocación para los tres índices dentro de `PlaceGameplayObjects()`, después de reservar el pasillo de salida y las zonas importantes.
- Elegir zonas/puntos válidos sin coincidir con jugador/Centro inicial, Grietas, huecos, paredes, cofres, cajas, monedas, bookshelf, puerta o pasillo de salida.
- Reservar zona/celda conforme se coloca cada libro, igual que el generador evita superponer loot y estantes.
- Mantener los índices fijos 0, 1 y 2; aleatorizar posiciones. Si las identidades cambian al recargar, guardar la asignación o derivarla de la semilla para que un libro vencido/pendiente no cambie de desafío.
- Elegir una estrategia de regeneración basada en progreso: minijuego sin vencer → libro interactuable en el mapa; vencido pero no entregado → miniatura reconstruida siguiendo al Centro; entregado → no aparece.

**Aceptación:** cada piso tiene como máximo un libro de cada índice no entregado, no hay duplicados ni posiciones bloqueadas, y recargar la escena conserva el mismo mapeo y ubicación de libro a desafío y respeta la victoria/entrega. Revisión visual pendiente dentro de Unity.

### Fase 4 — Requisito de proximidad del Centro y lectura

**Objetivo:** que el libro solo se active si el Centro puede leerlo.

**Trabajo:**

- Detectar jugador y Centro de Energía por sus componentes/estados existentes; no usar la posición del jugador como sustituto de la del Centro.
- Mostrar la indicación de interacción únicamente cuando el Centro esté vivo, dentro de rango, el libro no esté vencido y no haya otro minijuego/ventana bloqueando input.
- Al pulsar la tecla de interacción, atraer/acomodar el Centro en el punto del libro con transición, respetando físicas, paredes y hoyos. Impedir temporalmente el empuje/seguimiento que compita con la acción.
- Cambiar el sprite del libro de cerrado a abierto, ordenar su profundidad para que el Centro se vea encima y abrir la interfaz actual.
- Guardar/soltar `PlayerInputLock`, preview, blur y HUD siempre por los caminos ya usados por `AbilityBookWindow`.
- Si el Centro muere, se aleja, el jugador cancela o una ventana reemplaza al libro, abortar limpiamente y devolver el mundo a un estado válido.

**Aceptación:** el jugador no puede comenzar un desafío desde lejos usando solo su propia posición; el Centro llega al libro sin atravesar obstáculos; el Centro aparece leyendo encima del libro; la cancelación no consume progreso.

### Fase 5 — Victoria, cierre y libro transportable

**Objetivo:** conectar la victoria existente con el transporte físico del conocimiento.

**Trabajo:**

- Mantener `BalanceMiniGame.Win()` como fuente de `MarkDone` y recompensa; no marcar victoria al abrir ni por cerrar la ventana.
- Después de la secuencia de victoria, cerrar el minijuego y la ventana según el patrón existente, cerrar el libro en el mundo y crear/activar la miniatura que sigue al Centro.
- Asegurar ejecución única: una victoria no debe crear dos seguidores ni entregar la misma recompensa varias veces por callbacks simultáneos.
- Persistir victoria antes de instanciar el visual. Si el jugador muere durante el cierre o recarga, reconstruir la miniatura desde `Completed && !Delivered`.
- Al abandonar el minijuego sin ganar, dejar la copia física disponible y el estado `Completed` intacto (falso).

**Aceptación:** ganar crea exactamente una miniatura; morir antes de entregarla no la pierde; cerrar o perder no la crea; la recompensa actual se sigue entregando exactamente conforme a la política aprobada en Fase 0.

### Fase 6 — Entrega de libros y condición de salida

**Objetivo:** que cada libro llegue al candado correcto y complete el requisito de conocimiento.

**Estado de implementación:** cuando el Centro entra en rango del pasillo, cada miniatura vuela al candado que comparte su color y se registra como entregada antes de iniciar el efecto. La puerta conserva el estado de llaves de Grieta por separado y muestra iconos de libro para los minijuegos jugables. Solo exige entregas de minijuegos implementados; por ahora el índice 0 es el único jugable, así que los índices 1 y 2 provisionales no vuelven imposible la salida. Si un mapa no pudo colocar una copia jugable en un punto seguro, esa copia no se vuelve un requisito imposible. El requisito solo se activa en mapas procedurales con pasillo; escenas manuales, tutorial y mapas donde no se logró tallar el pasillo conservan el flujo previo.

**Trabajo:**

- Hacer que el libro siga al Centro con una composición visual legible y sin colisionar con el jugador ni el propio Centro.
- Cuando el Centro se acerque a la puerta, dirigir cada libro pendiente al candado que corresponde por índice/color, no hacia el jugador ni a un candado elegido al azar.
- Registrar entrega de manera persistente e idempotente antes/después del efecto visual con una regla que evite perderla si la escena se interrumpe.
- Modificar el chequeo de `LevelExitDoor` para requerir, por cada minijuego implementado, la llave de Grieta y el libro entregado. Nunca llamar `LockProgress.SetUnlocked()` para un libro.
- Actualizar iconos y mensajes de puerta para diferenciar “falta llave”, “falta conocimiento” y “falta acercar el Centro”. Mantener el timer actual de forzado una vez satisfechos todos los requisitos.
- Si hay niveles sin pasillo procedural, no bloquear accidentalmente la salida por datos de libros que esa escena no puede generar; las escenas hechas a mano y tutorial conservan el flujo previo. Los minijuegos provisionales tampoco cuentan como requisito.

**Aceptación:** cada miniatura desbloquea solo su índice/color; una llave sola no sustituye un libro ni viceversa; la puerta no abre con requisitos incompletos de minijuegos implementados; los requisitos actuales de Grieta y Centro siguen funcionando; tras morir o cargar partida no se duplican ni desaparecen entregas.

### Fase 7 — Pulido, regresiones y guardado

**Objetivo:** revisar las transiciones, cerrar regresiones de persistencia y dejar una lista reproducible para la revisión visual y de juego.

**Estado de implementación:** las victorias guardan juntas progreso, clave y recompensa; la entrega se registra y guarda antes del vuelo; los libros entregados no reaparecen al regenerar; el pasillo se configura explícitamente en cada armado y no conserva un `requiresWalkThrough` viejo; tutorial y escenas manuales no agregan requisitos de libros. La revisión de interacción y presentación requiere abrir el proyecto en Unity.

**Escenarios de revisión manual:**

1. Partida nueva: un shelf en el pasillo; tres libros de desafío repartidos; archivo consulta los tres; `Play` bloqueado para los no vencidos. Los índices 1 y 2 continúan como fichas provisionales.
2. Centro fuera de rango: no aparece interacción. Centro dentro de rango: aparece; al interactuar llega y queda sobre el libro.
3. Cerrar/pausar/perder el minijuego: el libro de mundo sigue disponible y no se marca vencido.
4. Ganar el índice jugable: se cierra la página y aparece una sola miniatura siguiendo al Centro; el archivo habilita volver a jugar ese minijuego.
5. Llevar el Centro a la salida: cada libro jugable llega al candado de color correcto; la entrega queda guardada.
6. Morir antes y después de ganar; recargar escena con R; cerrar y cargar una ranura: sin pérdida/duplicación y con la pareja correcta de índice/posición.
7. Completar llaves sin libros, libros sin llaves y ambos completos: la puerta da mensajes correctos y solo se fuerza cuando se cumplen ambos requisitos y el Centro está cerca.
8. Mapa con pasillo fallido, pocas zonas, habitaciones con huecos, bookshelf junto a pared y escenas no procedurales/tutorial: no deja progreso inalcanzable ni bloquea la salida.

**Aceptación final:** el recorrido disponible se puede completar desde una partida nueva, con progreso estable tras muerte, recarga de escena y carga de save; el minijuego y la biblioteca muestran siempre el mismo estado. Al implementar los índices 1 y 2, la puerta los incorporará automáticamente como requisitos.

## 6. Orden recomendado de trabajo

1. Fase 0: contenido y carátulas provisionales ya definidos; reemplazar las fichas del segundo y tercer juego cuando se aprueben sus diseños reales, manteniendo `Play` deshabilitado hasta implementarlos.
2. Fase 1: dejar un solo bookshelf en la salida.
3. Fase 2: selector informativo y bloqueo de `Play`.
4. Fase 3: generar las tres copias físicas.
5. Fase 4: interacción del Centro y lectura.
6. Fase 5: victoria y miniatura seguidora.
7. Fase 6: entrega y puerta.
8. Fase 7: revisión manual de regresiones.

No conectar la puerta a `AbilityBookProgress.AllDone()` antes de tener implementados los tres desafíos y el ciclo de entrega. El propio código de `AbilityBookProgress` advierte que hoy solo existe un minijuego jugable y que activar esa condición prematuramente dejaría el nivel imposible de terminar.

## 7. Límites para evitar regresiones

- Mantener aparte `Completed` (victoria), entrega del libro y `LockProgress` (llave de Grieta).
- No permitir que el bookshelf entregue loot, salud o habilidades por ser golpeado.
- No crear libros duplicados al regenerar objetos, al repetir callbacks de victoria o al cargar un save.
- No permitir iniciar el mismo minijuego a la vez desde el archivo y desde una copia física.
- No cambiar el control/rodamiento normal del Centro fuera del acercamiento breve a un libro.
- No modificar el minijuego 0 sin necesidad; preservar su pausa, reanudación, recompensa y guardado actuales.
- No cambiar el comportamiento de escena manual/tutorial sin una regla explícita; el generador y la puerta tienen caminos distintos cuando no se consigue tallar el pasillo.
- Las fases se implementan y revisan por separado; una fase no debe adelantar integración de fases posteriores.
