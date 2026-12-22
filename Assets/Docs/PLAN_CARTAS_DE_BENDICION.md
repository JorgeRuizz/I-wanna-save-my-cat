# Cartas de bendición

## Objetivo

Cuando el Centro de Energía completa una curación por mantener conectado el Lazo Eléctrico, otorga automáticamente una carta de bendición al jugador. La carta potencia temporalmente un stat o una habilidad especial que ya posee. Tiene un título, un sprite propio, una cita literaria, el icono de lo que mejora, sus niveles y un contador. El estilo rosa y dorado comunica el origen afectuoso de la magia, igual que el anillo de curación del Centro.

Implementa por etapas. Empieza por la activación y el estado temporal, después conecta los valores de combate y al final incorpora el HUD y el arte. Reutiliza los sistemas existentes de Unity 2019.2.

## 1. Activación con la curación del Lazo

- Engancha la entrega a `StaticPullAbility.HealBoth`, inmediatamente después de que la curación del jugador se aplique con éxito. `TickBond` ya llama a ese método cuando `LassoBond.Tick` confirma el pulso y quedan grietas vivas. El intervalo visible ya lo gobiernan `LassoBond.HealInterval` y `LassoStatusBars`; actualmente son 60 segundos de conexión seguida.
- Entrega **una carta por pulso de curación del jugador**, aunque el mismo pulso cure al Centro, a la coneja y a varios aliados. Una curación válida a vida llena también cuenta si el pulso otorgó su incremento habitual de vida máxima. Conserva la cura y ese incremento tal como funcionan ahora. Evita engancharte al pulso visual de `EnergyCenterEffects` o al método genérico `Health.Heal`, porque reciben llamadas de otros sistemas.
- Mantén los requisitos y las interrupciones actuales del Lazo. La desconexión reinicia la carga del siguiente pulso. Una bendición ya ganada conserva su tiempo, aunque el lazo se corte después. Los pulsos visuales del minijuego, la Varita, el respawn y la curación de un aliado por sí sola no emiten cartas.
- La carta llega directa al HUD y se aplica al instante. El jugador puede seguir jugando sin recoger un objeto, abrir un menú ni confirmar la carta.

## 2. Sorteo, duración y reemplazo

Guarda un único estado activo con el ID de la carta, el tipo e ID del objetivo, el bono de niveles sorteado, la duración total y el tiempo de juego restante. Sortea la ilustración y el premio de forma independiente. Cualquiera de las ocho cartas puede traer un stat o una habilidad.

1. Arma dos grupos de candidatos que todavía puedan subir al menos un nivel. Sortea **50 % stat y 50 % habilidad** si ambos grupos tienen opciones. Si solo uno tiene candidatos, úsalo. Elige un objetivo al azar dentro del grupo. Si todo está al máximo, conserva la curación y el estado actual; espera a otro pulso para volver a sortear.
2. Los stats elegibles son las mejoras de diez niveles que pertenecen al jugador. Consulta el catálogo de `Shop.cs`. Excluye mejoras del Centro, consumibles, trampas y compras de ronda. Para habilidades, usa `AbilityUpgradeRegistry.HasUpgrade` y `AbilityPickup.IsOwned` o la consulta permanente equivalente. Así quedan fuera las habilidades que el gato solo presta, las del Centro y las que carecen de niveles.
3. En una entrega válida, la nueva carta reemplaza a la anterior aunque los objetivos sean distintos. Quita el aporte de la anterior y actualiza el efecto y el HUD como una sola transición. Si vuelve a salir el mismo objetivo, aplica únicamente el bono recién sorteado y su nuevo tiempo.
4. Usa las duraciones de la tabla como punto de partida. Interpreta «al menos tres veces» como **tres veces la duración base de maldición más larga**, antes de su tirada aleatoria excepcional. Hoy `RiftCurse` usa una base máxima de 20 s multiplicada por 1.5, así que el mínimo de bendición sale en **90 s**. Comparte esa referencia nominal desde `RiftCurse` y no cambies su balance ni ejecutes su sorteo para obtenerla.

| Dificultad | Niveles temporales sorteados | Duración inicial en tiempo de gameplay |
|---|---:|---:|
| Fácil | +2 a +4 | 125–150 s |
| Normal | +1 a +3 | 105–125 s |
| Difícil | +1 a +2 | 90–105 s |

Usa el tope vigente de cada objetivo y aplica el piso de duración de 3× incluso si más adelante cambia la referencia de maldición. El sorteo puede dar, por ejemplo, +3 para llevar una habilidad de nivel 2 a nivel 5. La compra de niveles durante una bendición no reinicia su contador.

## 3. Nivel permanente y nivel con bendición

Mantén separados el nivel que el jugador compró o ganó y el incremento temporal que lee el gameplay.

```text
nivelConBendicion = min(tope, nivelPermanente + bonoSorteado)
pipsDorados = nivelConBendicion - nivelPermanente
```

- **Ejemplo de habilidad.** Ninja del Sol está en 2 y sale +2. Muestra `[normal, normal, oro, oro, vacío]` y aplica realmente el nivel 4. Si el jugador compra un nivel durante esa carta, se vuelve `[normal, normal, normal, oro, oro]` y aplica el nivel 5. Cuando termine, sigue en 3. Si parte de 4 y sale +2, solo se aplica y se muestra un pip dorado, porque el tope es 5.
- **Ejemplo de stat.** Un stat en 6 con +3 se usa a nivel 9 y muestra seis pips comprados, tres dorados y uno vacío. Si alcanza el tope mediante compras mientras la carta sigue activa, todos los pips pasan a ser permanentes. El contador restante conserva su curso.

### Integración en el juego real

- Usa `PlayerProgress`, `Shop` y `AbilityUpgradeRegistry` para los niveles permanentes. Las tiendas y el loot siguen leyendo propiedad, precio y nivel permanente; registra la carta como una capa temporal. Para los consumidores que hoy leen campos directos, añade una lectura de nivel efectivo o un modificador calculado desde los valores existentes. Ejemplo concreto en `SunNinjaAbility.cs`, donde el nivel debe afectar de verdad la cantidad de estrellas y la recarga. Sigue su configuración de nivel y de ráfaga actual.
- En stats, aplica el equivalente de los niveles adicionales usando las mismas curvas, valores serializados y límites de la tienda. Revisa los valores cacheados o incrementales en `PlayerAttack.cs`, `PlayerController.cs`, `PlayerMelee.cs` y los consumidores de Suerte y crítico. Incluye efectos derivados como velocidad y alcance de flecha si el stat vigente los controla. Las compras siguen aplicándose por sus rutas normales.
- Para Vida, agrega y retira solo la capacidad temporal. Conserva la vida ganada permanentemente por la cura del Lazo, respeta las barras y evita curar de nuevo al recalcular la carta o revivir un jugador muerto al expirar. Para Capacidad de Flechas, la bendición modifica el tope sin entregar munición gratuita. Al vencer aplica la regla de ajuste de munición de una reducción de capacidad del juego.
- Recalcula el efecto y repinta los pips cuando cambie el nivel real mediante tienda, pickup de mejora o restauración de partida. El bono sorteado se conserva mientras exista la carta. Actualiza por cambios de estado, sin reconstruir las filas cada frame.
- Audita `LuckyCatBuff` y `RiftCurse.SuppressStats/RestoreStats`. El primero presta habilidades y niveles y el segundo puede poner temporalmente los campos de `PlayerProgress` a cero. Para el HUD identifica el valor que se conserva realmente al terminar esos efectos. Aplica la bendición una vez sobre el progreso permitido por las reglas actuales, respetando topes y la supresión de «Sin mejoras». Al restaurar esas reglas, reaplica únicamente el bono que sigue vigente.

### Tiempo y ciclo de partida

Usa un solo contador en tiempo de gameplay. La pausa conserva los segundos restantes. Ocultar la carta por una interfaz no altera la cuenta si el mundo sigue activo. Al expirar, retira solo el bono temporal.

Conserva la carta por el tiempo que le quede durante el reintento y al cambiar de piso dentro de la misma partida. Si se guarda y se retoma esa ranura, restaura ID, objetivo, bono, duración y segundos restantes como estado temporal independiente. `SaveSlots.cs` toma un snapshot de `PlayerProgress`, así que guarda la información de la carta en un campo separado de `SaveData.cs` y aplica el bono después de restaurar el progreso. El reloj no cuenta tiempo fuera del juego. Al comenzar una partida, cargar otra ranura o abrir un guardado antiguo sin carta, limpia el estado anterior. Si falta el objetivo o el tiempo está vencido en el guardado, inicia sin bendición.

## 4. Carta, contador y pips

- Reutiliza el anclaje de `CurseStatusWindow` bajo las habilidades del lado derecho. Usa `AbilityCardFactory.Build/FillPlain` para compartir la estructura medieval y `BannerStack` para coordinar espacios. Cuando solo haya bendición, ocupa la posición habitual de la carta de maldición. Si coinciden, deja arriba la maldición y acomoda debajo la bendición con una separación breve y sin tapar las habilidades. Cada tipo conserva su propio efecto y contador.
- Orden visual de la carta. Encabezado **BENDICIÓN**, ilustración, título, cita breve, icono de lo que se mejora junto a sus pips, y barra de duración con contador `m:ss`. Usa `ShopStatIconFactory` para stats y `AbilityHudArt` o el catálogo vigente para habilidades. La ilustración es la identidad de la carta; el icono inferior identifica el beneficio sorteado.
- Reutiliza o extiende `LevelPipBar` con tres estados. **Comprado** en rosa profundo o marfil de alto contraste, **temporal** en oro brillante con un píxel de brillo y **vacío** con borde y fondo oscuro. Usa una fila de cinco para habilidades y diez pips para stats, en una fila si cabe o en dos filas de cinco en pantallas estrechas. El texto de la cita puede ajustar a varios renglones y siempre deja espacio al icono, pips y contador.
- Oculta la carta cuando se oculta la carta de maldición por pausa, tienda, Game Over, minijuego abierto u otra interfaz que reserve el HUD. Usa las guardas de `CurseStatusWindow` y `GameplayHudHider`. Si caduca mientras está oculta, libera el espacio de `BannerStack` y conserva el HUD vacío al cerrar la interfaz.
- Genera **ocho sprites de arte por código**, con `ProceduralSpriteUtils`, fondo transparente, filtro Point, borde pixelado y caché. Paleta sugerida de contorno `#301A2A`, rosa oscuro `#A44970`, rosa `#EF87AE`, rosa pálido `#FFD6E7`, marfil `#FFF4E9` y oro `#FFC85C`. Comparte el marco y distingue las ocho ilustraciones por silueta. Un destello rosa breve al recibir la carta puede acompañar el pulso de curación con las partículas del juego.

## 5. Ocho cartas y citas

Usa fragmentos breves de las obras originales y traducciones propias para el segundo idioma. Guarda autor, obra y fuente junto al dato de la carta y conserva esa atribución en los archivos o créditos. Cada receta visual tiene su propio ID y puede acompañar cualquier premio.

| Carta ES / EN | Sprite pixel | Cita ES | Cita EN y fuente |
|---|---|---|---|
| **Pluma de esperanza / Feather of Hope** | Pluma curva rosa sobre una pequeña chispa dorada. | «La esperanza es esa cosa con plumas». | “Hope is the thing with feathers.” Emily Dickinson, poesía. [Texto en la Universidad de Toronto](https://rpo.library.utoronto.ca/content/hope-thing-feathers-254) |
| **La pequeña vela / The Little Candle** | Vela de cera rosa con una llama marfil rodeada de tres destellos. | «Así brilla una buena acción en un mundo travieso». | “So shines a good deed in a naughty world.” William Shakespeare, *El mercader de Venecia*, acto V. [Texto en Folger Shakespeare Library](https://www.folger.edu/explore/shakespeares-works/the-merchant-of-venice/read/5/1/) |
| **La vela entre tormentas / Sail Through the Storm** | Velero de casco dorado con vela rosa sobre dos olas. | «No temo a las tormentas, porque estoy aprendiendo a navegar mi barco». | “I’m not afraid of storms, for I’m learning how to sail my ship.” Louisa May Alcott, *Mujercitas*. [Texto en Project Gutenberg](https://www.gutenberg.org/files/514/514-h/514-h.htm) |
| **Un nuevo día / A New Day** | Sol rosa que sale entre dos colinas con un pequeño camino hacia el frente. | «Mañana es un día nuevo, todavía sin errores». | “Tomorrow is a new day with no mistakes in it yet.” L. M. Montgomery, *Ana de las Tejas Verdes*. [Texto en Project Gutenberg](https://www.gutenberg.org/files/45/45-h/45-h.htm) |
| **Cuida una rosa / Tend a Rose** | Rosa de pétalos grandes con dos hojas y una gota de rocío. | «Donde cuidas una rosa, muchacho, no puede crecer un cardo». | “Where you tend a rose, my lad, a thistle cannot grow.” Frances Hodgson Burnett, *El jardín secreto*. [Texto en Project Gutenberg](https://www.gutenberg.org/files/17396/17396-h/17396-h.htm) |
| **Amistad pequeña / A Little Friend** | Ratón rosa y dos cabos abiertos de un nudo, con una garra grande al fondo. | «Los amigos pequeños pueden resultar grandes amigos». | “Little friends may prove great friends.” Fábulas de Esopo, *El león y el ratón*, versión de Joseph Jacobs. [Texto en Project Gutenberg](https://www.gutenberg.org/cache/epub/28/pg28-images.html) |
| **El don de la libertad / The Gift of Freedom** | Reja abierta y un pájaro pequeño que cruza por el centro. | «La libertad, Sancho, es uno de los más preciosos dones que a los hombres dieron los cielos». | “Freedom, Sancho, is one of the most precious gifts heaven gave to humankind.” Miguel de Cervantes, *Don Quijote*, segunda parte, cap. LVIII. [Texto en Biblioteca Virtual Miguel de Cervantes](https://www.cervantesvirtual.com/obra-visor/el-ingenioso-hidalgo-don-quijote-de-la-mancha--0/html/fef04e52-82b1-11df-acc7-002185ce6064_116.html) |
| **Estrella de Margarita / Margarita’s Star** | Broche con una estrella rosa, una perla clara, una pluma y una flor pequeña. | «Pues ya tiene el prendedor, en que lucen, con la estrella, verso, perla, pluma y flor». | “Now she has her brooch, where verse, pearl, feather and flower shine beside the star.” Rubén Darío, *A Margarita Debayle*, cuento en verso. [Texto en Wikisource](https://es.wikisource.org/wiki/A_Margarita_Debayle) |

## 6. Pruebas de aceptación

1. Completa un pulso real manteniendo el Lazo. Sale una carta aunque la cura también alcance a varios aliados. Cortar y volver a conectar antes del pulso debe reiniciar la carga. Comprueba la cura a vida llena y la ausencia de carta al curar con la Varita.
2. Prueba los tres niveles de dificultad y los dos tipos de premio. Fuerza una habilidad 2 con +2 y compra un nivel mientras corre la carta. Comprueba las dos distribuciones de pips, el efecto real de nivel 4 y luego 5, y el retorno a 3.
3. Prueba un stat de diez pips y casos cercanos al tope, incluido Vida y Capacidad de Flechas. Reemplaza una carta por otra con objetivo distinto y comprueba que el efecto anterior se retire exactamente una vez. Activa «Sin mejoras» y el préstamo del gato en distinto orden y verifica que recuperas el mismo progreso permanente.
4. Verifica el HUD con una sola carta y con maldición simultánea, en PC y móvil, ES y EN. Pausa y reanuda en mitad del contador y abre un libro mientras el gameplay sigue activo. Si la bendición expira ahí, debe desaparecer sin volver cuando cierres el libro.
5. Guarda y carga con segundos restantes, cambia de piso y alterna entre dos ranuras. Comprueba que se restaure la carta correcta, que el nivel permanente quede intacto y que una ranura antigua arranque sin efecto temporal.

Al entregar, indica qué stats y habilidades se verificaron en gameplay y qué valores de balance quedaron configurados.
