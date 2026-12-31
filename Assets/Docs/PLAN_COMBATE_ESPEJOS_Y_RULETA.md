# Pendientes de combate, espejos y ruleta

**I Wanna Save My Cat · Unity 2019.2.17f1 · Rama revisada movil/controles-touch**

Los ocho cambios están pendientes. Las rutas parten de Assets/. Cada apartado incluye el resultado esperado, los puntos de entrada y los casos que conviene comprobar. Los valores marcados como propuesta son ajustes iniciales.

## Instrucción para el siguiente chat

> Lee `Assets/Docs/PLAN_COMBATE_ESPEJOS_Y_RULETA.md` e implementa los apartados que te indique. Si te pido el lote completo, sigue el orden del documento. Conserva los cambios locales y adapta las referencias a la versión actual del código. Al terminar, indica qué apartados completaste, los valores elegidos y qué queda pendiente de comprobar en Unity.

## 1. Sonido de carne al golpear a la coneja con la daga

Cada dagazo que realmente dañe a la coneja debe producir el mismo sonido de rasgado que al golpear a un enemigo. El sonido se escucha aunque el Gato guarde silencio.

- En `Scripts/EasterRabbit.cs`, `HandleDamaged` ya recibe `Health.OnDamaged` y genera el destello y el número de daño. En los enemigos, `Scripts/HitFeedback.cs` reproduce el golpe con `HitSound.PlayAt`.
- En `EasterRabbit.HandleDamaged` comprueba que el golpe venga de `PlayerMelee.SourceName`, que `health.LastDamageShouldPlaySound` sea verdadero y que haya vida máxima válida. Reutiliza la intensidad de `HitFeedback`, `Mathf.Clamp01`(0.45f + amount / (float)`health.MaxHealth`), y emite el sonido en la posición de la coneja.
- Usa el golpe sintetizado de `HitSound.PlayAt`. `PlayArrowHit` y `FleshClip` corresponden a las flechas. Evita agregar todo el componente `HitFeedback`, porque también controla retroceso, cámara y números.
- Mantén una sola reproducción por impacto. El sonido y la frase del apartado 2 tienen condiciones independientes.

**Comprobación.** Golpea a un enemigo y a la coneja con la misma daga. El rasgado debe ser reconocible en ambos. Un barrido que falla, un golpe bloqueado o una flecha no deben añadir ese sonido de daga.

## 2. Frases ocasionales cuando el jugador hiere a la coneja

El Gato comenta de vez en cuando los golpes del jugador a la coneja. El daño de enemigos, trampas y peligros del mapa nunca provoca ese comentario.

- `EasterRabbit.ScoldForManualHit` ya comprueba las ventanas de libros, `PlayerMelee.IsManualPlayerAttack` y nextScoldAt. Actualmente, si pasa esos filtros, siempre pide una frase a `EasterRabbitHitPhrases.Next`.
- Añade un único sorteo por impacto elegible después de los filtros y antes de pedir la frase. **Propuesta inicial** de 25 % de probabilidad, ajustable. Si falla el sorteo, conserva el turno de la próxima frase y el globo que ya se esté mostrando.
- Conserva la pausa de 7,5 a 11 segundos de `EasterRabbitHitPhrases.GapSeconds` después de una frase efectiva. Reutiliza el globo, los textos y la duración actuales.
- Toma como referencia los ataques directos del jugador, incluidos el botón táctil de daga y el arco. En `PlayerMelee.PerformAttack` la daga manual, la automática y la copia de la Sombra pueden compartir el nombre «Daga». Si hace falta, distingue la autoría al aplicar el daño y conserva el nombre para los mensajes de muerte. El regaño por apuntar corresponde al ataque manual.
- Limita el cambio a los comentarios por daño. Conserva las indicaciones y las frases de rescate.

**Comprobación.** Alterna golpes manuales, golpes enemigos y daño ambiental. El sonido de la daga debe aparecer en cada impacto válido y las frases solo en algunos golpes del jugador. Una ráfaga de golpes no debe renovar el globo continuamente.

## 3. Flecha de Luz contra la jaula del gato

La flecha se detiene en la reja y estalla en luz alrededor del contacto. La jaula conserva su vida y el gato sigue preso. El estallido mantiene sus efectos habituales sobre los objetivos cercanos.

- En `Scripts/Arrow.cs`, revisa `OnTriggerEnter2D`, después del caso isLanded y dentro de la rama `ArrowType.Luz`, antes del tratamiento genérico de Health. Ya existe un caso parecido para Candelabra.
- Obtén el `TrappedCat` del collider o de su padre. Confirma `IsCaged` y que el contacto sea con la reja activa. Revisa el collider de la jaula en `Scripts/TrappedCat.cs`.
- Sitúa la explosión en el punto de entrada de la flecha en la reja. La jaula mide aproximadamente 1 × 2 unidades. Usar el centro del objeto desplazaría el destello al chocar con un borde. Si el proyectil ya está dentro del collider al recibir el evento, usa el tramo recorrido desde la posición anterior para localizar el contacto.
- Marca hasHit antes de procesar el impacto, llama una vez a `BurstIntoLight`, destruye la flecha y termina esa ruta. El estallido ya convierte enemigos válidos y enciende candelabros cercanos. Evita pasar por el daño directo, devolver munición o dejar la flecha clavada.

**Comprobación.** Dispara desde varios lados, incluso a un borde de la jaula. Comprueba el impacto único, la vida intacta, el efecto de área y que la flecha no siga hasta un enemigo detrás. Repite con la Sombra y con una flecha normal para comprobar que el cambio se limita a Luz.

## 4. Proyectada · Salida del láser desde la cabeza y profundidad

**Referencia pendiente.** En la copia revisada falta el script de Proyectada. En la versión que tenga la habilidad, localiza el chorro rojo en V y su canción sincronizada. Identifica el emisor, la dirección de apuntado, los renderers y el cálculo del área de daño. Los apartados 4 y 5 deben compartir el mismo origen.

El láser sale de la frente o los ojos en todas las direcciones. El primer tramo debe parecer que nace de la cabeza, incluso cuando el jugador camina, cambia de dirección o gira mientras dispara.

- En `Scripts/PlayerController.cs`, revisa `UpdateAnimation` y `LateUpdate`. La pose visible puede depender de `ChargedBowFacing` y la vista lateral usa flipX. Usa la pose realmente dibujada para elegir el anclaje y la profundidad. Conserva la dirección continua de apuntado para orientar la V.
- Define un punto de salida por pose a partir del sprite, su pivote y su escala. Refleja el desplazamiento horizontal al cambiar de lado. Evita usar la posición del cuerpo o un desplazamiento fijo a la altura del pecho.
- **Hacia arriba, con la espalda visible.** Dibuja el chorro detrás del jugador. La cabeza oculta el nacimiento y la luz asoma por el borde superior.
- **Hacia abajo, de frente.** Dibuja el chorro delante del jugador, a la altura de los ojos. En los perfiles, usa el lado de la cara que mira hacia el disparo. Para las diagonales, sigue la pose que muestra el sprite.
- Usa la misma capa de dibujo que el personaje y un orden relativo al `SpriteRenderer` del jugador. Revisa todas las piezas del efecto, incluido el núcleo y las partículas. Evita que un cambio de pose deje partículas antiguas atravesando la cara.

**Comprobación.** Recorre los 360° mientras el chorro está activo. Revisa especialmente las diagonales, los cambios de perfil y el paso de espalda a frente. El origen debe mantenerse en la cabeza y la profundidad debe cambiar al mismo tiempo que la pose.

## 5. Proyectada · Daño y empuje del enemigo según distancia

Un enemigo junto a la fuente recibe el golpe más fuerte y el mayor empuje hacia atrás. A medida que se aleja dentro de la V, recibe menos daño y menos empuje. El borde lejano sigue causando daño.

- Usa el origen de la cabeza del apartado 4 y el alcance efectivo del chorro. Para cada objetivo válido, calcula la distancia al punto de impacto más cercano de su cuerpo. Normalízala entre 0 y 1 con el alcance actual.
- **Propuesta inicial** de caída lineal. Usa t = Clamp01(distancia / alcance) y factor = Lerp(1, 0.35, t). Aplica el factor al daño y a la fuerza de empuje del enemigo. Ajusta el mínimo según el balance real. Mantén al menos un punto de daño en un impacto válido si el juego usa enteros.
- Evalúa la distancia en cada intervalo de daño. Conserva la cadencia, las mejoras, la apertura, los obstáculos y los filtros de objetivos. Una sola aplicación por enemigo e intervalo, aunque tenga varios colliders. La cantidad de partículas es visual.
- Revisa `Health.TakeDamage`, `HitFeedback.HandleDamaged` e IKnockbackable antes de añadir otro impulso. Si el golpe ya empuja, escala ese impulso para esta habilidad. Evita dos empujones por impacto. El retroceso del jugador se calcula por separado.

**Comprobación.** Compara tres enemigos iguales cerca, a mitad de alcance y en el extremo de la V, con las mismas mejoras. El daño y el desplazamiento deben disminuir con la distancia. Comprueba también un enemigo que se acerca durante el chorro y otro justo fuera del abanico.

## 6. Avalancha de Grieta · Apagar candelabros por impactos de bolas

Cada candelabro encendido resiste una cantidad aleatoria de bolas de una misma avalancha. El umbral es 3, 4 o 5. Si la avalancha termina sin alcanzarlo, el siguiente ataque empieza desde cero.

### Conteo de impactos

- En `Scripts/AvalancheAttack.cs`, `AvalancheMass.Create` y `BuildChunks` generan los objetos Bulto con `AvalancheChunk`. La masa baja en Update y cada bola gira. `UpdateCapture` usa un rectángulo para arrastrar personajes. Para el candelabro cuenta el contacto de cada bola individual.
- Guarda el recuento en la instancia de `AvalancheMass`, por candelabro. Al primer contacto válido sortea una sola vez `Random.Range`(3, 6) con enteros. Registra la identidad de cada bola que lo alcanzó. Una bola que sigue superpuesta durante varios frames aporta un solo impacto.
- Usa el tamaño visible de cada bola y el cuerpo del candelabro, sin contar el halo, las chispas ni la nieve que queda en el suelo. Comprueba el recorrido entre la posición anterior y la actual para detectar contactos a baja frecuencia de cuadros.
- Apaga al alcanzar el umbral y marca ese candelabro como resuelto para esa avalancha. Al destruirse la masa, descarta sus recuentos. Dos avalanchas simultáneas llevan cuentas independientes. Un candelabro apagado no acumula impactos.

### Apagado y reencendido

- En `Scripts/Candelabra.cs`, añade una operación de apagado que revierta `LightUp` y `RestoreAlreadyLit`. Restablece lit, el sprite Unlit, la brasa, el halo, el destello, el aviso de interacción y la luz local inicial de radio 1,1 y fuerza 0,5. Si el apagado ocurre durante el encendido, cancela la transición anterior para que no vuelva a iluminar la sala.
- `DarkZone.Clear` desvanece y destruye la zona. Guarda los datos originales de la sala antes de perder la referencia o haz reversible su ciclo de vida. Recupera la misma área y tipo de niebla sin duplicar mallas ni zonas. Si otra fuente mantiene esa sala iluminada, respeta su estado.
- En `Scripts/CandelabraProgress.cs`, añade la operación inversa de `SetLit` usando el mismo `IdFor`. Así `SaveSlots` guarda el estado apagado y una recarga no lo enciende por error. Permite volver a encenderlo con energía o Flecha de Luz.

**Comprobación.** Con umbral 4, tres bolas dejan la luz encendida y la cuarta la apaga. Una sola bola durante muchos frames cuenta una vez. Dos ataques de dos bolas no se suman. Repite con umbrales 3 y 5, dos candelabros y un apagado durante el encendido. Recarga el piso y vuelve a encender la sala.

## 7. Espejos · Drenaje solo en las tres casillas de enfrente

El jugador puede esquivar el espejo caminando por un lateral. Solo cuentan las tres casillas consecutivas alineadas con la cara del espejo. Las diagonales, la parte trasera y la cuarta casilla quedan fuera.

| Posición respecto al espejo | Drenaje y reflejo |
| --- | --- |
| Primera, segunda o tercera casilla de frente | Sí, con la Sombra activa |
| Una casilla a la izquierda o derecha de esa línea | No |
| Detrás o a cuatro casillas de frente | No |

- En `Scripts/BreakableMirror.cs`, `TickReflection` obtiene el primer punto con `MirrorShade.FrontOf` y calcula el segundo. En `Scripts/MirrorReflectionShades.cs`, `TryTrigger` usa la distancia a esos puntos y `TriggerRange` = 1.15f. Esa distancia circular admite posiciones laterales.
- Usa la cuadrícula del nivel para convertir el espejo, su primer punto frontal y la posición del jugador a celdas. Deriva el paso cardinal desde la celda del espejo hacia la primera celda frontal. Acepta únicamente espejo + paso × n con n igual a 1, 2 o 3. Usa la orientación real de cada espejo y evita atravesar un muro que corte la línea.
- Comparte la misma comprobación para crear el reflejo, iniciar el drenaje y mantenerlo. Mide desde el jugador, aunque la Sombra esté desplazada a su lado. Si el jugador cruza deprisa, comprueba el tramo recorrido para detectar el paso por una casilla válida.
- Conserva el encargo anterior de **un reflejo enemigo por entrada válida, 30 % de drenaje inmediato y 100 % en un máximo de 2 segundos** si permanece en la línea. Salir por un lado debe cortar el drenaje igual que alejarse de frente. Evita duplicar el reflejo al pasar de una casilla válida a otra.
- En esta copia, `TryTrigger` crea `MirrorShade.SpawnGlitched` y todavía tiene un cooldown de 5 segundos por espejo y un límite de seis reflejos. `ShadowCloneAbility` calcula jamAmount desde `BookshelfJammer`. Si la versión de trabajo ya incluye el drenaje del espejo, corrige su geometría. Si falta, conecta el drenaje al estado de la Sombra y su recuperación, sin alterar el radio de los libreros. Evita que un cooldown impida un nuevo cruce válido.

**Comprobación.** Camina en paralelo a la línea, cruza en diagonal sin entrar en ella y pasa rápidamente por cada una de las tres casillas. Comprueba que solo el cruce válido genera un reflejo. Quédate dentro, sal por un lado y vuelve a entrar. Repite con espejo entero y roto.

## 8. Ruleta · Giro fluido y parada cerca de los bordes

**Referencia de trabajo.** La ruleta circular de apuestas está en `Scripts/LuckyDicePanel.cs`. Es la que tiene una pluma que gira sobre sectores. `EggRouletteReward` usa tres carretes de premios. Confirma que la ruleta del gato que se quiere ajustar sea la circular antes de aplicar esta solución.

El indicador gira de forma continua, desacelera gradualmente y puede detenerse en cualquier posición dentro del sector que salió, incluso muy cerca de un borde. La punta debe coincidir con el resultado y el premio.

- En `LuckyDicePanel.RollRoutine`, el giro ya usa tiempo sin escalar, tres vueltas y frenado cúbico en 1,6 segundos. La parada usa siempre `LuckyDiceOdds.SlotCenter`(sum). Revisa Wheel y `SetPointer` para localizar el salto visual. El panel se abre con el juego pausado.
- Conserva `LuckyDiceOdds.Roll`(out first, out second) y `bet.Wins`(sum). Sortea una sola vez una fracción interior del sector obtenido. Usa `SlotStart`(sum) + `SlotSize`(sum) × fracción. Los sectores del 2 al 12 tienen anchos distintos. **Propuesta inicial** de fracción entre 0,02 y 0,98 para permitir paradas cerca de ambos bordes sin caer en la división exacta.
- Parte del ángulo actual y usa el mismo destino para calcular el recorrido y la parada. Interpola el ángulo cada frame sin redondear a sectores. Ajusta la velocidad inicial, el número de vueltas o la duración si la pluma recorre demasiado arco entre cuadros. La última posición animada debe coincidir con la posición final.
- Mantén fijo el arco de la apuesta. Comprueba el sentido de giro y el origen angular de la pluma frente al arco. Conserva las probabilidades, los premios y la resolución única de cada apuesta.

**Comprobación.** Observa varios giros seguidos, incluidos resultados 2, 7 y 12. Comprueba paradas cerca de ambos bordes, el paso por el inicio de la vuelta y la continuidad al volver a apostar. La punta, los dados y el resultado de la apuesta deben coincidir.
