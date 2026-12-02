# I wanna save my princess — Plan de Desarrollo

Documento vivo. Lo iremos marcando/actualizando a medida que avancemos. Unity **2019.2.17f1**.

> **El juego se llamaba "Wizards vs Goblins"** y pasó a llamarse **I wanna save
> my princess**. No es solo un nombre: el título dice la misión, y la misión es
> lo que reordenó todo el lore (ver **7.4**). Las carpetas y la escena siguen con
> el nombre viejo — cambiarlas rompería referencias sin ganar nada.

> **Ojo con las secciones 1 a 6.** Son el registro histórico de cómo se construyó
> el juego, en orden cronológico, y **no se actualizan**: valen como "por qué
> esto quedó así". Lo que está VIGENTE sobre historia, dirección y reglas nuevas
> está en la **sección 7 en adelante** — y donde las dos se contradicen, manda la
> 7.

## 1. La idea del juego (para no perdernos)

> **Parcialmente superada — ver 7.4.** Lo que sigue valiendo: el loop de rondas,
> la fase de preparación, que perder no borra el progreso, y que si muere un
> Centro perdés. Lo que NO: los 7 centros simultáneos y la idea de que cada nivel
> suma uno. Hoy el jugador lleva UN Centro consigo, que además es un personaje
> que habla.

- Un **mago** defiende **centros de energía** (7 en total, tipo chakras) dentro de un dungeon.
- Cada **nivel** activa un centro de energía más que el anterior: Nivel 1 = defender **1 centro** + a vos mismo. Nivel 2 = **2 centros** + vos. ... Nivel 7 = los **7 centros** + vos. Cada nivel nuevo es más difícil no solo por los enemigos, sino porque hay más puntos que proteger **al mismo tiempo**.
- Si **cualquiera** de los centros activos muere, o si morís vos, **perdés el nivel**.
- El juego avanza por **rondas** dentro de cada nivel: cada ronda llegan goblins a atacar, y cada ronda siguiente es más difícil (más goblins, más fuertes, más rápido, etc.). **Cada nivel tiene 10 rondas.**
- Los goblins **atacan lo que tengan más cerca** (vos o cualquiera de los centros activos), no siempre van directo a un único objetivo fijo.
- Entre ronda y ronda hay una **fase de preparación**: el jugador gasta lo ganado en mejorar su ataque, poner trampas, curarse.
- Objetivo del **nivel**: sobrevivir las 10 rondas sin perder ningún centro activo ni morir vos.
- Si pierdes, vuelves a la ronda 0 del nivel — **pero sin perder dinero ni habilidades/mejoras** ya conseguidas. Además, vas a poder **comprar arrancar directo desde una ronda más alta** en vez de repetir todo desde 0.

Esto es en el fondo un **tower-defense/survival de rondas con progresión tipo roguelite** (se parece a Vampire Survivors / Legion TD / 20 Minutes Till Dawn en el loop de "combate → prep → combate", con retención de progreso entre corridas), con la particularidad de **múltiples puntos a defender simultáneamente** que crecen nivel a nivel.

## 2. Qué hay hecho hoy en el proyecto

Reviso el proyecto y esto es lo que ya existe:

- Escena `Assets/Scenes/SampleScene.unity` con: `Grid` + `Tilemap`, un `Main Camera`, y un GameObject llamado **"Player"** que **solo tiene un SpriteRenderer** (Transform + SpriteRenderer, nada más) — todavía no tiene Rigidbody2D, Collider2D, Animator ni ningún script. Es literalmente una imagen estática puesta en la escena.
- Assets de arte ya importados: `1 Characters/` (3 variantes de personaje, cada una con animaciones Idle/Walk/Attack/Hurt/Death en 3 orientaciones: `D_` abajo, `U_` arriba, `S_` lateral), `2 Dungeon Tileset/`, `3 Dungeon Enemies/` (4 variantes de enemigos, mismo esquema de animaciones), `4 GUI/` (interfaz, botones, iconos, barras).
- ✅ **Actualización:** el personaje **"1"** (`Assets/1 Characters/1/`) ya tiene sus 15 PNG de animación (Idle/Walk/Attack/Hurt/Death × D/U/S) importados como **Sprite Mode: Multiple** + **Filter Mode: Point**, ya cortados en frames de 32x32 (ej. `D_Idle_0`..`D_Idle_3`). Esto seguramente lo hiciste con la herramienta `Assets/Editor/SpriteGridSlicer.cs` que ya está en el proyecto (menú `Tools → Slice Selected Sprites (32x32)`). Los goblins de `3 Dungeon Enemies/` todavía están en **Sprite Mode: Single** sin cortar — no bloquea la Fase 1, pero lo vamos a necesitar en la Fase 3 (misma herramienta).
- Ya existen dos Animation Clips en `Assets/animations/` (`idle.anim`, `run.anim`), pero están **vacíos** (sin keyframes/sprites asignados todavía) — hay que llenarlos con los frames ya cortados.
- No hay ningún script `.cs` de gameplay todavía (solo la herramienta de Editor para cortar sprites) — arrancamos la programación de gameplay desde cero.

## 3. Roadmap completo (visión general)

No lo vamos a hacer todo de una — esto es el mapa completo para que veas hacia dónde vamos. Iremos fase por fase, probando en el Editor en cada paso.

| Fase | Nombre | Qué logramos |
|---|---|---|
| **1** | **Player: movimiento + animación** | El mago se mueve por el dungeon con animaciones correctas por dirección |
| 2 | Centros de energía y sistema de vida | Componente de salud reutilizable (`Health.cs`, ya escrito); un `EnergyCenter` como prefab reusable (no un único corazón fijo) |
| 3 | Goblins: IA básica + oleadas | Prefab de goblin que ataca **al objetivo más cercano** (vos o cualquier centro activo), no un destino fijo; un `WaveManager` que los spawnea |
| 4 | Combate del mago | Ataque a distancia (fireball) del asset pack, daño a goblins |
| 5 | Loop de rondas (Combate ⇄ Preparación) | Máquina de estados de ronda sobre el `WaveManager`, UI de "ronda X", tienda entre rondas — ver diseño completo en **4.9** |
| 6 | Economía y mejoras | Monedas por matar goblins, tienda (HP, flechas, stats, luego trampas/habilidades) — ver **4.9** |
| 7 | Progresión entre corridas (roguelite) | Dinero/mejoras persisten al morir, comprar arrancar en ronda más alta (cada vez más caro) — ver **4.9** |
| 8 | Nivel ("room") y condición de victoria | Puerta que se abre juntando X monedas (ej. 500) para pasar a la siguiente room/nivel — ver **4.9** |
| 9 | Pulido | Menús (inicio, pausa, game over), sonido, efectos, cámara, balance |

Cada fase, cuando la ataquemos, la vamos a dividir en pasos chiquitos: qué hacer en el Editor (a mano) vs. qué script te voy a escribir y por qué.

## 4. Fase 1 en detalle — Player: movimiento + animación

**Objetivo:** que el mago camine con WASD/flechas por las 4 direcciones con su animación correspondiente, y quede listo para más adelante colgarle el ataque.

Supuestos que voy a tomar (los cambiamos si prefieres otra cosa):
- Usamos el personaje **"1"** de `Assets/1 Characters/1/` como el mago.
- Movimiento con **WASD / flechas**, sin física de "empuje" (no necesitamos gravedad ni salto, es top-down).
- Cámara **fija** por ahora, encuadrando el área del corazón (la ajustamos cuando armemos el dungeon completo). Si el mapa termina siendo más grande que la pantalla, en Fase 9 le agregamos seguimiento de cámara.

Pasos:

1. ~~Arreglar el import de los sprites~~ ✅ **Ya hecho** para el personaje 1 (Multiple + Point + cortados). No hace falta tocar nada acá.
2. **Crear los Animation Clips** que faltan (ya tienes `idle` y `run` como punto de partida, pero están vacíos) para Idle/Walk en las 3 direcciones, arrastrando los frames ya cortados al panel de Animation.
3. **Verificar el Animator Controller**: ya se creó solo (junto con el primer clip) y ya debería tener los 6 estados (`Idle_Down`, `Idle_Up`, `Idle_Side`, `Walk_Down`, `Walk_Up`, `Walk_Side`). Solo hay que confirmar que los nombres estén bien escritos (van a ser strings que usa el código). **Cambio de enfoque:** en vez de armar Parameters (Speed/Direction) y transiciones a mano en el grafo, vamos a cambiar de animación **desde código** con `Animator.Play("NombreDelEstado")` — mismo resultado, muchos menos clicks propensos a error en el Editor. El flip horizontal (para reusar la animación lateral en izquierda y derecha) también se resuelve por script.
4. **Preparar el GameObject del jugador**: agregar un `Collider2D` (Capsule o Box) para que después pueda chocar con goblins/trampas/paredes. El `Rigidbody2D` no hace falta agregarlo a mano — el script del paso 5 lo agrega y configura solo (`RequireComponent`).
5. ✅ **Script `PlayerController.cs`** (ya escrito en `Assets/Scripts/`): lee WASD/flechas, mueve el Rigidbody2D, decide Idle/Walk × Down/Up/Side según el input y llama `Animator.Play(...)` con el nombre exacto del estado, y hace flip horizontal para reusar la animación lateral en izquierda/derecha.
6. **Probar en el Editor**: moverse en las 4 direcciones, confirmar que la animación cambia bien (incluye el flip para izquierda/derecha) y no se traba en los bordes del tilemap.

✅ **Fase 1 completa**: mago con movimiento WASD, animaciones por dirección, flip correcto, escala ajustada (2x) y probado sobre el dungeon real importado del .tmx.

## 4.5 Nivel base (descubrimiento)

El pack trae el diseño original de Tiled sin convertir a Unity: `Assets/5Tiled_files/Dungeon Tileset.tmx`, un dungeon de ~32x32 tiles con paredes/piso ya combinados (probablemente la base de la imagen promocional del pack). También trae objetos decorativos sin usar en `2 Dungeon Tileset/2 Objects/` (160 props estáticos + paleta `objects_level1.prefab`) y `3 Animated objects/` (puertas, cofres, antorcha, **palancas y pinchos** — útiles para la fase de trampas).

Se armó `Assets/Editor/TmxTilesImporter.cs` (menú **Tools → Importar Dungeon (capa Tiles)**) que lee el `.tmx` y pinta automáticamente la capa base de paredes/piso en el Tilemap de la escena, reusando los tiles ya importados. Solo importa la capa "Tiles" (piso/paredes); los objetos decorativos (cofres, sacos, etc.) quedan para colocarse a mano después con la paleta `objects_level1`.

## 4.6 Feeling / pulido (hecho antes de seguir con la Fase 2)

Pausa para mejorar la sensación general antes de seguir con las fases de gameplay. Todo esto quedó funcionando:

- **Sombra del jugador**: `Assets/1 Characters/Other/Shadow.png` (PPU ajustado a 32), como hijo de Player, Order in Layer entre el piso y el personaje.
- **Capas de Tilemap**: `Tilemap` (piso/paredes, Order in Layer 0) → `Objects` (muebles grandes, Order 1) → `Objects2` (detalles que van encima, ej. libros sobre un librero, Order 2) → `Shadow` (Order 3) → `Player` (Order 4). Cada capa nueva necesita ir empujando los números de arriba.
- **Objetos decorativos — fuente correcta**: la hoja combinada `2 Dungeon Tileset/2 Objects/Objects.png` viene mal recortada de fábrica (rects no alineados a grilla) — **no usar**. La fuente buena son las carpetas por categoría: `2 Dungeon Tileset/2 Objects/{Blockage, Bookshelf, Bookshelf decor, Boxes, Chairs, Doors, Other, Tables, Torches, Trapdoors}/`, un PNG prolijo por objeto. Se armó `Assets/Editor/BuildObjectTilesFromFolders.cs` (menú **Tools → Armar tiles desde carpetas de Objects**) que configura el import (PPU 16, Point, Uncompressed) y genera un Tile asset por imagen en `2 Dungeon Tileset/2 Objects/Tiles/`. La paleta `objects_level1` se reconstruyó a mano (Create New Palette + arrastrar los tiles de esa carpeta).
- **Colisiones**: `Tilemap`, `Objects` y cualquier capa que deba bloquear necesitan: `Tilemap Collider 2D` (con "Used By Composite" tildado) + `Composite Collider 2D` + `Rigidbody2D` en **Static**. Los tiles individuales controlan si bloquean vía su **Collider Type** (None = no bloquea, Sprite = bloquea con la forma del sprite). Para paredes del tileset de piso, el default es "Sprite" (bloquea) y hay que poner "None" a mano en los que son piso. Para los objetos nuevos (`BuildObjectTilesFromFolders`), el default es "None" y hay que poner "Sprite" a mano en los que deban bloquear.
  - Truco para cambiar el Collider Type sin perderse entre nombres duplicados: Tile Palette → botón **Edit** → clic en la celda → en el Inspector, doble clic sobre "Tile: NombreDelTile (Tile)" para saltar al asset real → recién ahí cambiar Collider Type en el Inspector normal.
  - Si un objeto no bloquea después de cambiarle el Collider Type porque ya estaba pintado, hay que borrarlo y repintarlo (el Composite Collider no siempre refresca retroactivo).
- **Física del jugador**: se le agregó un `Physics Material 2D` sin fricción (`NoFriction`, Friction 0) al Rigidbody2D del Player, para que no se trabe/frene al caminar en diagonal contra una pared.
- **Cámara**: `Assets/Scripts/CameraFollow.cs` en Main Camera — sigue al Player con SmoothDamp, zoom dinámico (se aleja al moverse, se acerca al parar), y clampeado a los límites reales del dungeon (`mapMin`/`mapMax`, ya precargados con los bordes del `.tmx`: X -32 a 0, Y -15 a 17).
- **Shader CRT retro**: `Assets/Shaders/CRTEffect.shader` + `Assets/Scripts/CRTEffect.cs` (componente en Main Camera) — scanlines, viñeta y curvatura leve, todo ajustable desde el Inspector.

## 4.7 Fase 3 en progreso — Goblins

- `Assets/Scripts/Targetable.cs`: marca objetos atacables (Player y EnergyCenter lo tienen). `Targetable.FindNearest(pos)` devuelve el más cercano — así los goblins no necesitan saber si atacan al jugador o a un centro.
- `Assets/Scripts/GoblinAI.cs`: persigue al `Targetable` más cercano, ataca por contacto (daño cada `attackCooldown` segundos al estar en `attackRange`), usa `Health` (reusa el mismo componente de Fase 2) y se destruye al morir.
- **El sprite del goblin que estamos usando está en `3 Dungeon Enemies/2/`** (no en `/1/` — esa carpeta es otra criatura). Animaciones reducidas a 4 clips: `Walk_Down`, `Walk_Up`, `Walk_Side`, `Death_Down` (sin Idle/Attack propios por ahora, se puede sumar como pulido en la Fase 4).
- `Assets/Scripts/WaveManager.cs` (en el GameObject **GameManager**): spawnea goblins desde una lista de `SpawnPoints`, de a uno con un delay entre cada uno, y dispara `OnWaveCleared` cuando ya no queda ninguno vivo (para enganchar ahí el loop de rondas de la Fase 5).
- ✅ **Fase 3 completa.**
- **Lección aprendida (importante para el resto del proyecto):** cuando convertís un GameObject en Prefab, las referencias a **objetos que viven en la escena** (como el Tilemap) se rompen — un Prefab no puede depender de forma confiable de algo que solo existe en una escena particular. `GoblinAI.cs` ahora se autorepara: si `Walls Tilemap`/`Objects Tilemap` quedan en None, los busca por nombre (`GameObject.Find("Tilemap")` / `"Objects"`) en su propio `Awake()`. Si en el futuro otro Prefab necesita referenciar algo de la escena, aplicar el mismo patrón en vez de arrastrar la referencia a mano.

## 4.8 Fase 4 en progreso — Combate del mago (arco y flecha)

- `Assets/Scripts/PlayerAttack.cs`: clic sostenido para cargar, la potencia sube y baja en bucle (`Mathf.PingPong`) mientras mantengas — soltás en el punto que quieras. Velocidad, alcance y daño de la flecha escalan con la potencia del momento del disparo.
- `Assets/Scripts/Arrow.cs`: viaja recto, al llegar a su alcance máximo se queda quieta en el piso (no desaparece) — caminando sobre ella se recupera 1 de munición. Si pega en un goblin o en una pared/objeto sólido, desaparece ahí mismo.
- Munición real conectada a la barra de UI (`SimpleStatBar`) — bloquea poder cargar si está en 0.
- Feedback visual mientras se apunta: un `LineRenderer` (`AimArc`) dibuja el arco (perpendicular a la dirección de tiro, no una flecha radial) delante del mago, con un leve curvado y coloreado según la potencia; una barrita (`PowerBarFill`) debajo del personaje muestra lo mismo.
- **Decisión a propósito:** el cuerpo del mago sigue con su animación normal de caminar/quieto mientras se apunta/dispara — no hay pose de "disparando" todavía, porque con solo 3 poses (Down/Up/Side) no se puede rotar bien para cubrir los 360° del apuntado sin verse roto (ya lo probamos con rotación del sprite y quedaba cabeza abajo). Retomar esto en un pulido posterior si se consigue más arte direccional. Mientras se apunta, `PlayerController.SetFacingOverride(dir)` hace que el personaje mire hacia el mouse aunque se esté moviendo en otra dirección.
- `Assets/Scripts/HitFeedback.cs` (Player, Goblin, EnergyCenter) centraliza el feedback de recibir daño: flash de color, rebote (knockback), shake de cámara, y ahora también **números de daño flotantes** (`DamageNumber.cs`, TextMesh 3D — ojo, es "3D Text" en el menú de Unity, no "TextMeshPro", son componentes distintos).
- `Assets/Scripts/WorldHealthBar.cs`: barra de vida simple en el mundo (sin texto, sin Canvas) para Goblin y EnergyCenter — se achica desde el **centro** (limitación conocida y aceptada del pivote del sprite `WhiteSquare`; se puede mejorar más adelante con un `Sprite Mask` si hace falta que se vacíe de un solo lado).
- ✅ **Fase 4 — combate base completo** (arco, flechas, munición, feedback de daño, barras de vida de enemigos). Falta para más adelante: pulir la pose de disparo direccional, y el balance de números (daño/velocidad/cooldowns) una vez que haya más contenido para probar contra.

## 4.9 Economía y progresión de rondas — diseño detallado (Fases 5-8)

Esto reemplaza/completa lo que estaba anotado suelto en el roadmap para las Fases 5-8. Es el diseño que definiste, con un par de interpretaciones mías marcadas para confirmar.

**Estructura de "room" (= nivel):**
- Cada **room** tiene **10 rondas** de goblins y defiende **N centros de energía** (room 1 = 1 centro, room 2 = 2 centros, etc. — mismo esquema que ya teníamos para "nivel").
- Dentro de la room hay una **puerta** que se abre al juntar **X monedas** (ej. 500). Al abrirla, se pasa a la siguiente room.
- Las monedas se ganan matando goblins durante las rondas de esa room.

**Entre ronda y ronda** (al terminar una ronda, antes de la siguiente) se activa una **tienda** donde gastar las monedas juntadas:
- Subir Max HP del jugador.
- Subir Max HP del EnergyCenter (¿de todos los centros activos, o de a uno? — a decidir).
- **Comprar flechas** — la munición **no se regala** entre rondas, hay que comprarla con monedas.
- Stats del jugador: velocidad de movimiento, daño/potencia del disparo, velocidad de carga del arco.
- Trampas — **prioridad baja, se implementa último**.
- Habilidades especiales — **prioridad baja, se implementa último**.

**Si el jugador pierde** (muere él o muere un centro activo):
- Vuelve a arrancar la room, pero **sin perder el dinero ni las mejoras/stats ya compradas**.
- Puede **pagar para arrancar en una ronda más alta** en vez de repetir desde la ronda 1 (ronda 2, 3, 4...), y **cada ronda que se salta cuesta más** que la anterior.

**El objetivo de diseño** es que el jugador administre su dinero de forma inteligente: gastarlo en sobrevivir mejor (stats/HP/flechas), en asegurar progreso (comprar el checkpoint de ronda, ver abajo), o guardarlo para juntar las 500 y abrir la puerta — no le alcanza para todo a la vez.

**Confirmado — el dinero es un solo pozo compartido y nunca se pierde.** Las mismas monedas sirven para la tienda, para comprar el checkpoint de ronda, y para juntar el umbral de la puerta (500). Se van acumulando a lo largo de todos los intentos dentro de esa room — representa "vidas pasadas" acumulando poder, como los chakras. Por eso hay tensión real: gastar en flechas ahora atrasa juntar las 500, por ejemplo.

**Sistema de checkpoint de ronda (reemplaza la idea original de "pagar para saltar rondas"):**
- El jugador tiene una **ronda mínima comprada** (arranca en 1). Siempre que reinicia la room (por morir), arranca en esa ronda mínima, **no en la ronda 1 ni en la última ronda alcanzada**.
- Cuando el jugador **limpia** una ronda que está por encima de su mínima comprada, en la tienda de esa transición aparece la opción de **comprar esa ronda como la nueva mínima**. El costo sube cada vez que subís el checkpoint (comprar ronda 4 cuesta más que lo que costó comprar la ronda 3).
- Si el jugador **no compra** el checkpoint y sigue jugando de largo, y **muere más adelante**, vuelve a la **última ronda que sí compró** — no a la última que alcanzó jugando. Ejemplo: mínima comprada = ronda 3. Llega a la ronda 4, no la compra, sigue, llega a la ronda 5 y muere ahí → vuelve a arrancar en la ronda 3 (perdiendo el progreso de haber llegado a 4 y 5, aunque conserva todo el dinero/stats ya comprados).
- Esto crea la decisión real en cada transición de ronda: ¿aseguro este progreso pagando el checkpoint, o me arriesgo y seguí gastando/ahorrando para otra cosa?

## 4.10 Fase 5 en progreso — Loop de rondas

- `Assets/Scripts/RoundManager.cs`: máquina de estados sobre el `WaveManager` existente. Arranca en la ronda 1, y cada vez que `WaveManager.OnWaveCleared` dispara, espera `prepDuration` segundos (preparación, todavía sin tienda real — eso es la Fase 6) y arranca la siguiente ronda. **Cada una de las 10 rondas es configurable individualmente** vía el array `rounds` en el Inspector (`Round Config`: cantidad de goblins + rango min/max de intervalo de spawn), no una fórmula automática — así se puede armar a mano la curva de dificultad ronda por ronda. El array trae 10 entradas de ejemplo con dificultad creciente que sirven de punto de partida. `TotalRounds` = `rounds.Length`, así que agregar/quitar elementos del array también cambia cuántas rondas tiene la room.
- `Assets/Scripts/WaveManager.cs`: en vez de un `spawnInterval` fijo, ahora tiene `minSpawnInterval`/`maxSpawnInterval` — el tiempo entre cada goblin que spawnea es `Random.Range(min, max)`, distinto cada vez (esto es lo que resuelve "que los goblins spawneen de forma aleatoria"). `SetSpawnIntervalRange(min, max)` es lo que usa `RoundManager` para aplicar el rango de cada ronda. El punto de spawn en sí ya era random entre los `spawnPoints` disponibles (eso no cambió).
- `Assets/Scripts/RoundUI.cs`: texto "Ronda X / 10" + un texto de estado ("¡Ronda X!", "Ronda X completada", "Preparate para la siguiente ronda...", "¡Sala completada!").
- **Importante:** ahora que `RoundManager` es quien arranca las oleadas, hay que desactivar `Auto Start On Play` en el `WaveManager` de la escena — si queda tildado, la primera oleada arranca sola con los valores default antes de que `RoundManager` la controle.
- Todavía no hay tienda entre rondas (eso es la Fase 6) — por ahora la preparación es solo una pausa con mensaje en pantalla.

## 4.11 Loot de los goblins — monedas y flechas

- `Assets/Scripts/PickupBase.cs`: clase base compartida para "objetos que el jugador junta caminando cerca" — imán (`Magnet Range`/`Magnet Speed`), recolección al tocar (`Pickup Distance`), y el efecto de "salir disparado" al nacer (`Scatter Radius`/`Scatter Duration`/`Scatter Arc Height`, un pequeño salto en arco a un punto random cercano). Las subclases solo definen qué pasa al recolectarlo (`Collect()`).
- `Assets/Scripts/CoinPickup.cs`: ahora hereda de `PickupBase`, `Collect()` llama `Currency.Add(value)`.
- `Assets/Scripts/ArrowPickup.cs`: nuevo, mismo comportamiento de imán/scatter, `Collect()` llama `PlayerAttack.ReturnAmmo()` (+1 munición, el mismo método que ya usaban las flechas clavadas en el piso al caminarles encima).
- `Assets/Scripts/GoblinAI.cs`: además del drop de monedas (0-3, ya existente), ahora tiene un segundo drop independiente de flechas — con `Arrow Drop Chance` (25% por defecto, bastante menos frecuente que las monedas) de largar entre `Min Arrow Drop` y `Max Arrow Drop` (1 a 3) pickups de flecha. Todos estos números están expuestos en el Inspector del Goblin para ajustar en vivo.
- **Falta en el Editor:** crear el Prefab `ArrowPickup` (mismo patrón que `CoinPickup`: un GameObject con `SpriteRenderer` + `Collider2D` en modo Trigger + el script `ArrowPickup`) y asignarlo al campo `Arrow Pickup Prefab` del Goblin — misma mecánica de "abrir el Prefab, cambiar, guardar con la flechita `<`" que ya usamos antes.

## 4.12 Fase 6 en progreso — Tienda entre rondas

- **Cambio de comportamiento en `RoundManager`**: la preparación entre rondas ya no espera un tiempo fijo (`prepDuration` se eliminó) — ahora `OnPrepStarted` abre la tienda y se queda esperando indefinidamente hasta que la tienda llama a `RoundManager.ContinueToNextRound()` (botón "Continuar"). Así el jugador puede tomarse el tiempo que quiera para comprar sin presión de un reloj.
- `Assets/Scripts/Shop.cs`: un componente con un método `Buy...()` por cada mejora del diseño (4.9): Max HP jugador, Max HP de **todos** los centros de energía activos a la vez (ver nota abajo), flechas (precio fijo, no sube), velocidad de movimiento, daño de disparo, velocidad de carga. Cada compra usa `Currency.TrySpend(costo)`; si alcanza, aplica la mejora y sube el costo para la próxima (excepto flechas, que tienen precio fijo por ser consumible). Todos los números (incrementos, costos iniciales, crecimiento del costo) están expuestos en el Inspector.
- **Decisión tomada (estaba abierta en la sección 5): la mejora de Max HP de centros de energía se aplica a TODOS los centros activos a la vez**, no a uno elegido — un único botón, mismo dinero mejora a todos los que estén defendiendo esa room. Si más adelante se siente mejor elegir uno por uno, se puede cambiar.
- Para identificar "todos los centros activos" sin acoplar el Shop a una lista fija, se usa el **Tag de Unity `EnergyCenter`** (nuevo, hay que crearlo) puesto en el Prefab de EnergyCenter — `Shop.BuyEnergyCenterMaxHp()` busca por ese tag.
- Métodos nuevos que se le agregaron a scripts existentes para soportar esto: `Health.IncreaseMaxHealth(amount)` (sube el máximo y cura lo mismo), `PlayerController.IncreaseMoveSpeed(amount)`, `PlayerAttack.AddAmmo(amount)` / `IncreaseDamage(amount)` (sube todo el rango de daño parejo) / `IncreaseChargeSpeed(amount)` (baja `maxChargeTime`, con piso de 0.2s).
- Todavía falta armar la UI de la tienda en el Editor (panel + botones + textos de costo) y conectarla — ver pasos abajo.
- **Aviso de fondos insuficientes**: `Shop.cs` ahora tiene `Status Text` — si intentás comprar algo que no podés pagar, `Currency.TrySpend` sigue sin descontar nada (ya funcionaba bien), pero ahora además se muestra un mensaje ("No te alcanza") un par de segundos. Si antes parecía que se descontaba dinero sin dar la mejora, lo más probable es que el costo configurado en el Inspector fuera menor al esperado y la compra en realidad sí se hubiera concretado — solo que no se notaba porque la barra de vida (fill %) no crece de tamaño al subir el máximo, solo cambia el porcentaje lleno.
- **Bug: clickear botones de la tienda gastaba flechas.** `PlayerAttack.cs` escuchaba `Input.GetMouseButtonDown(0)` en toda la pantalla sin fijarse si el click empezó sobre UI, así que clickear un botón de la tienda también le disparaba al jugador de fondo. Ahora chequea `EventSystem.current.IsPointerOverGameObject()` antes de arrancar a cargar el tiro.
- **Flechas caídas en el piso ahora también tienen imán.** Antes había que pisar literalmente encima de la flecha para recuperarla (`Arrow.OnTriggerEnter2D`). Se le agregó a `Arrow.cs` el mismo patrón de imán que usan `CoinPickup`/`ArrowPickup` (`Magnet Range`, `Magnet Speed`, `Pickup Distance`, expuestos en el Inspector de la flecha), que se activa recién cuando la flecha ya aterrizó (`isLanded`).
- **Probabilidad de drop de flechas de los goblins subida** de 0.25 a 0.5 por defecto en el código — pero como ese campo ya estaba guardado en el Prefab del Goblin con el valor viejo (0.25), cambiar el default en el script no lo actualiza solo: hay que abrir el Prefab del Goblin y subir a mano `Arrow Drop Chance` a 0.5 (o el valor que se sienta mejor) en el Inspector.

## 4.13 Bug arreglado — los stats comprados en la tienda se reiniciaban con R

- **Causa:** `RestartOnKey.cs` hace `SceneManager.LoadScene(...)`, que recrea todos los GameObjects de la escena desde cero — así que el jugador, sus stats (velocidad, daño, vida) y los centros de energía volvían a sus valores originales del Inspector. La moneda (`Currency`, clase estática) no se perdía porque las clases estáticas sobreviven a una recarga de escena, pero las mejoras compradas sí, porque viven como campos de instancia en los MonoBehaviours de la escena.
- **Regla de diseño confirmada:** presionar R (reiniciar la ronda/intento actual) no debe borrar ningún progreso — ni moneda ni mejoras compradas. Un reseteo completo de verdad solo debería pasar al iniciar una partida nueva (todavía no existe ese flujo, es para más adelante — un menú principal / pantalla de Game Over).
- **Solución:** `Assets/Scripts/PlayerProgress.cs` (nuevo) — una clase estática, igual que `Currency`, que guarda cuántas veces compraste cada mejora y el bono total acumulado de cada una. `Shop.cs` ahora calcula el costo actual de cada mejora a partir de esa cantidad de compras (los campos del Inspector como `Player Hp Base Cost` siguen siendo el punto de partida ajustable, no el costo actual), y al arrancar la escena (`Start()`) reaplica automáticamente todos los bonos guardados sobre el jugador/centros de energía recién instanciados — así sobreviven a la recarga de escena.
- Cuando en el futuro se arme el flujo de "Nueva Partida", ahí sí hay que llamar a `Currency.ResetAll()` **y** `PlayerProgress.ResetAll()` juntos para que sea un reseteo real de cero.

## 4.14 Arco de carga como progress bar

- `PlayerAttack.UpdateAimArc` ahora arma un `Gradient` por frame (`arcFillGradient`) con un corte duro en la posición `chargeT` a lo largo del arco: de una punta hasta ese punto usa el color de `Charge Color Gradient` (igual que antes), y del resto en adelante queda blanco puro. Con `chargeT = 0` (recién apuntando, sin cargar) el arco se ve blanco casi entero; a medida que cargás, el relleno de color avanza de una punta del arco a la otra como una barra de progreso, y el color del relleno sigue cambiando según la carga como ya pasaba antes. No requiere tocar nada en el Editor, usa el mismo `Line Renderer` y el mismo `Charge Color Gradient` ya asignados.
- **Bug arreglado:** el barrido del relleno se invertía (arriba↔abajo) según si apuntabas a la izquierda o a la derecha, porque el arco siempre se dibuja perpendicular a la dirección de apuntado y el orden de sus vértices dependía de esa perpendicular. Se agregó `flipSweep` en `UpdateAimArc` para que el sentido del relleno sea siempre el mismo (abajo→arriba apuntando a los costados, izquierda→derecha apuntando arriba/abajo) sin importar hacia qué lado mires.

## 4.15 Dos botones más en la tienda — Suerte y Reiniciar Nivel

- **Suerte** (`Shop.BuyLuck()`): sube a la vez el loot de monedas (`PlayerProgress.CoinDropBonus`, se suma a `Min/Max Coin Drop` de cada goblin) y la chance de que dropeen flechas (`PlayerProgress.ArrowChanceBonus`, se suma a `Arrow Drop Chance`, tope 100%). `GoblinAI.HandleDied()` ahora lee esos dos bonos al calcular el loot de cada goblin. Como es un bono global leído en el momento de morir (no algo que haya que reaplicar a una instancia), sobrevive solo a la recarga de escena por R sin necesitar el paso de "reaplicar" que sí usan las otras mejoras.
- **Empezar de Nuevo** (`Shop.StartOver()`) — **corregido**: a diferencia de R (que mantiene moneda y mejoras a propósito), este botón es la vía de escape para cuando el jugador se queda sin plata y sin flechas y no puede seguir avanzando — hace un reseteo total real: `Currency.ResetAll()` + `PlayerProgress.ResetAll()` y recién ahí recarga la escena, como si el juego hubiera arrancado de cero. (Se llamaba `RestartLevel` e imitaba a R; se renombró y se le agregó el reseteo real porque no era lo que hacía falta.)
- **La munición actual ahora persiste igual que la moneda.** Antes `PlayerAttack.Awake()` siempre te devolvía a `maxAmmo` en cada recarga de escena (R o avance de ronda), lo cual podía dejarte sin plata y sin flechas al mismo tiempo si gastaste todo. `Assets/Scripts/PlayerAmmo.cs` (nuevo, misma idea que `Currency`) guarda tu munición actual entre recargas de escena; `PlayerAttack` la lee al arrancar y la sincroniza en `UpdateAmmoUI()` (el único punto por el que pasan todas las mutaciones de munición). Solo se borra con "Empezar de Nuevo" (`Shop.StartOver()` ahora también llama `PlayerAmmo.ResetAll()`). La vida sigue reiniciándose a tope en cada restart/ronda (ya incluye tus mejoras de Max HP compradas) — eso no cambió, es el comportamiento que sí querías mantener.
- **Falta en el Editor:** agregar dos botones más al `ShopPanel` (misma mecánica que los demás: `Button` + wire de `On Click()` a `Shop.BuyLuck` / `Shop.StartOver`), y opcionalmente un `Text` hijo del botón de Suerte conectado a `Luck Cost Text` para mostrar el precio. Si ya habías creado el botón "Reiniciar Nivel" apuntando a `RestartLevel`, hay que renombrarlo a "Empezar de Nuevo" y volver a apuntar su `On Click()` a `Shop.StartOver` (el método viejo ya no existe).

## 4.16 Cambio de arquitectura — la tienda ya no frena las rondas, se abre cuando el jugador quiera

- **Antes:** al limpiar una ronda, el juego se quedaba esperando (`OnPrepStarted`) hasta que el jugador clickeaba "Continuar" en la tienda, que era el único momento en que se podía abrir.
- **Ahora:** `RoundManager.HandleWaveCleared()` pasa a la siguiente ronda automáticamente y de inmediato (sin esperar nada) — las rondas van una atrás de otra sin parar, del 1 al 10. Se eliminaron `RoundManager.OnPrepStarted` y `RoundManager.ContinueToNextRound()` porque ya no los usa nadie.
- `Shop.Open()` ahora es público — cualquier botón lo puede llamar en cualquier momento, no depende más de `RoundManager`. Se eliminó el campo `Round Manager` del `Shop` (ya no lo necesita). El botón "Continuar" de adentro de la tienda ahora solo cierra el panel (`Shop.Continue()` → `Close()`), no avanza rondas (las rondas avanzan solas, la tienda no las controla).
- `RoundUI.cs`: se sacó el mensaje "Preparate para la siguiente ronda..." (ya no existe esa espera).
- **Importante — todavía sin pausa real:** el usuario pidió que en el futuro abrir la tienda ponga pausa al juego (los goblins siguen atacando/moviéndose mientras la tienda está abierta, por ahora). Queda pendiente para más adelante.
- **Falta en el Editor:**
  1. Agregar un botón "Tienda" en el HUD del jugador, cerca de donde está `CoinText` — **On Click () → Shop.Open**.
  2. Contador de ronda: `RoundUI.cs` ya tenía el código para esto desde el principio (`Round Text` → `"Ronda X / 10"`), solo faltaba el `Text` en el Canvas. Creá un `Text` visible en el HUD y asignalo al campo **Round Text** del componente `Round UI`.

## 4.17 Trampa de spikes (pinches) — primer paso: el Prefab

- Hasta ahora los spikes eran solo un tile visual en el Tilemap, sin ninguna lógica — no hacían daño.
- `Assets/Scripts/Spike.cs` (nuevo): un `GameObject` con `Collider2D` (se fuerza a Trigger solo) que reproduce la animación completa del spritesheet `Spikes.png` (6 cuadros de 17x17px, ya cortados en el Editor con Sprite Mode "Multiple") en vez de solo alternar 2 sprites — se ve mucho mejor. Mientras espera muestra el cuadro 0 (cerrado); cada `Activation Interval` segundos arranca la secuencia completa (`Frame Duration` por cuadro) y, mientras el cuadro actual está dentro del rango `First/Last Danger Frame` (por defecto 3 a 4, los cuadros con los picos totalmente afuera), hace `Damage` a **todo lo que tenga un componente `Health` encima** — no está atado a "Player" o "Goblin" específicamente, así que va a funcionar automáticamente con cualquier tipo de enemigo nuevo que agregues más adelante, sin tocar este script. El array `Frames` acepta cualquier cantidad de cuadros (4, 6, los que arrastres), no está hardcodeado a 6.
- Si algo camina sobre un spike que ya está en su ventana de peligro (en vez de estar parado cuando arranca), igual recibe daño al entrar — no se puede "esquivar" pisando tarde.
- **Velocidad y daño ahora son rangos al azar**, no valores fijos: `Min/Max Activation Interval` (por defecto 2s a 3s — un poco más lento que el original) sortea cuánto tarda en volver a activarse cada vez, y `Min/Max Damage` (por defecto 1 a 3) sortea el daño de cada activación (un solo sorteo por ciclo, se usa en todos los cuadros de peligro de esa activación). Pensado para que más adelante, cuando se compren mejoras de spikes en la tienda, se puedan angostar/subir esos rangos (por ejemplo min y max de daño más altos, o intervalo más rápido) sin cambiar la estructura del script.
- Todos los números (`Frame Duration`, `Min/Max Activation Interval`, `Min/Max Damage`, `First/Last Danger Frame`) están expuestos en el Inspector para que los ajustes en vivo.
- **Falta en el Editor:**
  1. En `Spikes.png` (`Assets/2 Dungeon Tileset/3 Animated objects`): Sprite Mode → Multiple → Apply → Sprite Editor → Slice → Grid By Cell Size, 17x17 → Slice → Apply. Esto genera 6 sub-sprites (`Spikes_0` a `Spikes_5`).
  2. Creá un GameObject nuevo (`Spike`), agregale **Sprite Renderer** (sprite inicial = `Spikes_0`), un **Box Collider 2D** ajustado al tamaño de la celda, y **Add Component → Spike**.
  3. En el campo `Frames` del componente, poné el tamaño en 6 (o los cuadros que quieras usar) y arrastrá `Spikes_0` a `Spikes_5` en orden.
  4. Ajustá `Damage` y `Activation Interval` a gusto.
  5. Arrastralo a tu carpeta de Prefabs para guardarlo.
  6. En el Tilemap, borrá el tile de spikes que está puesto ahí solo como visual, y poné el Prefab `Spike` en esa misma posición (mismo layer que uses para objetos con colisión, por ejemplo el mismo que EnergyCenter/obstáculos).
- **Planeado para después (anotado, no se implementa todavía):**
  - Mejoras de spikes comprables en la tienda — subir `Damage` y bajar `Activation Interval` con dinero, en vivo durante la partida (mismo patrón que las otras mejoras de `Shop.cs`).
  - El jugador podrá comprar spikes nuevos en la tienda y colocarlos donde quiera en el nivel (un modo de colocación) — pensado como red de seguridad para cuando se queda sin flechas y sin plata para comprarlas, no como algo obligatorio para progresar.

## 4.18 Daño de los goblins ahora es un rango

- `GoblinAI.cs`: `Attack Damage` (fijo, 1) se reemplazó por `Min/Max Attack Damage` (por defecto 1 a 2), sorteado en cada golpe con `Random.Range`. Como el campo viejo se llamaba distinto, no hace falta corregir nada a mano en el Prefab del Goblin — los valores por defecto nuevos (1 y 2) ya son justo los que pediste.

## 4.19 Loot y Suerte subidos un escalón

Sin número exacto pedido, subí todo un escalón razonable — ajustable si no se siente bien:
- `GoblinAI.cs`: `Min/Max Coin Drop` 0-3 → **1-5** (ahora siempre sueltan al menos 1 moneda), `Arrow Drop Chance` 0.5 → **0.7**, `Max Arrow Drop` 3 → **4**.
- `Shop.cs`: incrementos por compra de Suerte — `Luck Coin Increase` 1 → **2**, `Luck Arrow Chance Increase` 0.1 → **0.15**.
- **Importante:** estos campos ya existían con los valores viejos guardados en el Prefab del Goblin y en el componente `Shop` de la escena — cambiar el default en el script no los actualiza solos. Hay que ir a mano al Inspector del Goblin y del Shop y poner los números nuevos.

## 4.20 Vida al 100% en cada ronda, y muerte del jugador (nuevo)

**Curación cada ronda:**
- `Assets/Scripts/RoundHealReset.cs` (nuevo): escucha `RoundManager.OnRoundStarted` y revive/cura al 100% tanto al jugador como a **todos** los centros de energía activos (por tag `EnergyCenter`, igual que hace `Shop`). Como este evento se dispara en cada ronda nueva Y también al reintentar una ronda tras morir, la curación queda cubierta en los dos casos con el mismo código.
- `Health.cs`: se agregó `ReviveFull()` — a diferencia de `Heal()`, este método SÍ funciona aunque la vida esté en 0 (Heal se niega a curar algo "muerto" a propósito); hacía falta para poder revivir al jugador.

**Muerte del jugador (no existía nada, no pasaba nada al llegar a 0 HP):**
- `Assets/Scripts/PlayerDeathHandler.cs` (nuevo, va en el Player): al morir (`Health.OnDied`) desactiva `Player Controller` y `Player Attack` (no se puede mover ni disparar), limpia todos los goblins vivos de esa ronda (`WaveManager.ClearWave()`, nuevo), y reproduce un efecto de muerte.
- **Sobre la animación:** el proyecto no tiene ningún sprite/clip de "muerte" para el jugador todavía (sí existe para el Goblin, `Death_Down.anim`, pero nada análogo para el Player — reviśé `Assets/animations/`). Por eso, mientras no haya arte, el "efecto de muerte" es un placeholder 100% por código: rota el sprite 90° y le baja la opacidad durante `Death Effect Duration` (0.8s) — nada de esto requiere arte nuevo. Cuando tengas un sprite/animación de muerte real, avisame y cambiamos `PlayerDeathHandler` para que dispare esa animación (`animator.Play("Death_...")`) en vez del rotar+desvanecer.
- Terminado el efecto, se abre la tienda automáticamente en "modo reintentar" (`Shop.OpenForRetry(ronda)`), que cambia el texto del botón Continuar a **"CONTINUAR RONDA X"** (X = la ronda en la que moriste). El jugador puede comprar con el dinero que ya tenía (nada se resetea) y cuando aprieta ese botón: se revierte el efecto visual, se reactivan los controles, y `RoundManager.RestartCurrentRound()` (nuevo) vuelve a lanzar esa misma ronda desde cero — lo cual dispara `OnRoundStarted` y por lo tanto cura al 100% al jugador y a los centros vía `RoundHealReset`.
- `Shop.cs`: `Open()` ahora es de verdad público (ya lo era desde antes), se agregó `OpenForRetry(round)`, un evento `OnRetryConfirmed` (para que `PlayerDeathHandler` sepa cuándo el jugador confirmó seguir sin que `Shop` necesite conocer a `RoundManager`/`Player` directamente), y `Continue Button Text` para mostrar el texto dinámico.
- **Pendiente para después (anotado, no bloquea):** un botón para comprar "+1" de algo (probablemente vidas extra / continues) — por ahora alcanza con mostrar a qué ronda se vuelve.
- **Falta en el Editor:**
  1. En el `Player`, **Add Component → Player Death Handler**. Asignale `Round Manager`, `Wave Manager`, `Shop`, `Player Controller`, `Player Attack`, su propio `Sprite Renderer` y `Animator`.
  2. En el `GameManager` (o donde tengas los demás managers), **Add Component → Round Heal Reset**. Asignale `Round Manager` y el `Health` del jugador (el tag `EnergyCenter` ya viene por defecto).
  3. En el `Shop`, agregá un `Text` para el botón "Continuar" (si no lo tenía ya como hijo del botón) y asignalo a **Continue Button Text**.
  4. Probá bajándole la vida al jugador a mano (`Health` tiene un botón de contexto "Test: Recibir 5 de daño" — click derecho en el componente en el Inspector durante Play) varias veces hasta morir, y confirmá: se cae/desvanece, se limpian los goblins, se abre la tienda con "CONTINUAR RONDA X", y al continuar arranca esa ronda de nuevo con todo (HP, centros) al 100%.

## 4.21 Bug arreglado — el aggro de los goblins duraba mucho menos de lo que decían los números

- **Causa:** el aggro estaba hecho como un "descuento de distancia" — al recibir daño, el jugador se sentía entre 1.5 y 4 unidades más cerca de lo que estaba en realidad, por un rato que decaía solo. El problema es que si el centro de energía estaba mucho más cerca que vos (lo normal, ya que el goblin lo está atacando de cerca), ese descuento dejaba de alcanzar para "ganarle" al centro apenas decaía un poco — a veces en menos de medio segundo, muy lejos de los 1.5-4 segundos que sugerían los campos del Inspector.
- **Arreglo:** ahora `GoblinAI.cs` fuerza el objetivo al jugador durante `Aggro Duration` segundos (5 por defecto) al recibir daño, ignorando por completo la comparación de distancias durante ese tiempo — recién cuando se cumplen los 5 segundos vuelve a elegir el objetivo más cercano normalmente. Se sacaron los campos viejos (`Min/Max Aggro Bias`, `Aggro Decay Per Second`) y `Targetable.FindNearest` se simplificó (ya no necesita el parámetro de bias, no lo usa nadie más).
- Como el campo cambió de nombre (`Aggro Duration` es nuevo), hay que ir al Prefab del Goblin y confirmar que `Aggro Duration` tenga el valor que quieras (por defecto 5s, que es justo lo que pediste).

## 4.22 Bug arreglado — jugador quedaba rojo para siempre tras revivir

- **Causa:** el golpe que te mata dispara casi al mismo tiempo el flash rojo de `HitFeedback` (`Health.OnDamaged`) y el efecto de muerte (`Health.OnDied`). `PlayerDeathHandler` tomaba "el color actual del sprite" como base para el desvanecido — pero en ese instante todavía estaba puesto el rojo del flash, así que el jugador terminaba revivido con ese rojo pegado, hasta que otro golpe lo pisaba (por eso se arreglaba al recibir daño de nuevo).
- **Arreglo:** `PlayerDeathHandler.cs` ahora guarda el color original del sprite una sola vez en `Awake()` (antes de que pueda pasar cualquier flash) y lo usa siempre como base, tanto para el desvanecido como para la restauración al revivir — ya no depende de qué color tenga el sprite en el momento exacto de morir.

## 4.23 Checkpoint de ronda comprable, de a uno (corregido)

Primer intento (guardado en el historial de esta sección) fue "morir en ronda N te devuelve gratis a N-1" — **no era lo que se pedía**. El diseño correcto:

- Hay un **checkpoint comprado** (`PlayerProgress.PurchasedCheckpointRound`, arranca en 1) que es totalmente independiente de qué tan lejos llegaste jugando. Aunque hayas superado la ronda 5, si nunca compraste nada, seguís reapareciendo en la ronda 1 — el botón "Continuar" siempre dice **"CONTINUAR RONDA {checkpoint comprado}"**.
- Por separado, `PlayerProgress.FurthestClearedRound` (nuevo, lo actualiza `RoundManager.HandleWaveCleared` cada vez que se limpia una ronda) recuerda la ronda más lejana que efectivamente superaste — esto es lo que "desbloquea" poder comprar el próximo checkpoint.
- En la pantalla de muerte aparece un botón **"COMPRAR RONDA {checkpoint+1}"** — solo visible si `checkpoint + 1 <= FurthestClearedRound` (o sea, ya superaste esa ronda alguna vez). Comprarlo avanza el checkpoint en 1 y el botón se actualiza solo (tanto el texto de "Continuar" como, si corresponde, el siguiente "Comprar Ronda X+1") — se puede comprar de a una, varias veces seguidas en la misma pantalla, mientras alcance la plata y ya hayas superado esa ronda antes.
- El precio de cada compra escala (`Respawn Skip Base Cost` / `Respawn Skip Cost Growth`, mismo patrón que las otras mejoras) y esa progresión, junto con el checkpoint comprado y la ronda más lejana superada, **sobrevive a R** — solo se resetea con "Empezar de Nuevo".
- `RoundManager.cs`: `RestartCurrentRound()` se reemplazó por `RestartAtRound(round)` (manda a cualquier ronda, no solo la actual).
- `Shop.cs`: `OnRetryConfirmed` es un `RoundEvent` (lleva el número de ronda) — tanto "Continuar" como después de comprar checkpoints, siempre usa `PlayerProgress.PurchasedCheckpointRound` al momento de confirmar.
- **Falta en el Editor:**
  1. Copiá el botón "Continuar" de la tienda, pegalo al lado, renombralo (por ejemplo `BuyRespawnButton`) — el texto se arma solo desde el código, no hace falta escribirlo.
  2. En su **On Click () → Shop.BuyRespawnSkip**.
  3. Agregale un `Text` chico para el costo (igual que los otros botones de compra).
  4. En el componente `Shop`, asigná: **Buy Respawn Button** (el GameObject del botón entero, para poder ocultarlo), **Buy Respawn Label Text** (el texto principal), **Buy Respawn Cost Text** (el del precio).
- El texto del botón "Continuar" ahora dice **"RESPAWNEAR RONDA X"** en vez de "CONTINUAR RONDA X".

## 4.24 Los goblins ya no desaparecen al morir — se retiran, y vuelven si reanudás la misma ronda

- **Antes:** morir destruía instantáneamente todos los goblins vivos de esa ronda (`WaveManager.ClearWave()`), sin importar a qué ronda volvieras.
- **Ahora se separan dos casos, según a qué ronda decidís ir desde la pantalla de muerte:**
  - **Reanudar la MISMA ronda en la que moriste** (ej: tenías comprado el checkpoint de la ronda 2 y morís en la ronda 2): los goblins que estaban vivos **no se destruyen** — al morir, entran en modo "retirada" y caminan de vuelta a su punto de spawn (mismo pathfinding que usan para perseguir) en vez de desaparecer de golpe. Si confirmás seguir en esa misma ronda, esos mismos goblins cancelan la retirada y vuelven a atacar normalmente — no se genera ninguna oleada nueva, solo se cura al jugador y a los centros al 100%.
  - **Ir a una ronda ANTERIOR** (ej: checkpoint en ronda 1, morís en ronda 3): ahí sí se destruyen los goblins que estaban retirándose, y arranca esa ronda anterior desde cero con una oleada nueva (como ya funcionaba).
- Para esto hizo falta separar "curar" de "generar oleada nueva", que antes estaban pegados al mismo evento:
  - `RoundManager.cs`: nuevo evento `OnRoundResumed` (se dispara con `ResumeCurrentRound()`, sin tocar `WaveManager` ni reiniciar nada) — separado de `OnRoundStarted` (que sí sigue disparando una oleada nueva vía `StartRound`).
  - `RoundHealReset.cs`: ahora escucha los dos eventos (`OnRoundStarted` **y** `OnRoundResumed`) con el mismo método — la curación es igual sin importar el motivo.
  - `WaveManager.cs`: nuevo `RetreatAll()` (ordena retirada a todos los goblins vivos, sin destruirlos) y `ResumeRetreat()` (cancela la retirada). `ClearWave()` (destruir) se mantiene para el caso de "ronda anterior". Cada goblin ahora recuerda su punto de spawn (`SetSpawnPoint`, asignado automáticamente al spawnear).
  - `GoblinAI.cs`: nuevo estado de retirada (`BeginRetreat`/`CancelRetreat`) — mientras se retira, ignora objetivos y aggro, y camina hacia su spawn point con el mismo sistema de pathfinding; al llegar, se queda parado esperando. Se refactorizó el "seguir un camino punto a punto" a un método compartido (`MoveAlongPath`) para no duplicar esa lógica entre perseguir y retirarse.
  - `PlayerDeathHandler.cs`: guarda en qué ronda moriste (`diedRound`) al momento de morir, llama `RetreatAll()` en vez de `ClearWave()`, y al confirmar compara la ronda elegida contra `diedRound` para decidir entre "reanudar" (`ResumeRetreat` + `ResumeCurrentRound`) o "reiniciar" (`ClearWave` + `RestartAtRound`).
- No hace falta nada nuevo en el Editor — todas las referencias ya estaban conectadas de antes.
- **Bug arreglado:** el cuerpo del jugador seguía teniendo colisión física mientras estaba muerto, así que los goblins que caminaban (por ejemplo, retirándose) lo empujaban y arrastraban por el piso. `GoblinAI` ya se desactivaba su propio collider al morir (`col.enabled = false` en `HandleDied`), pero al `Player` le faltaba el mismo tratamiento. `PlayerDeathHandler.cs` ahora también desactiva el `Collider2D` del cuerpo al morir y lo reactiva al revivir — no afecta flechas ni pickups porque esos ya usan distancia manual, no colisión física, para detectarte.
- **Falta en el Editor (nuevo):** en el `Player`, revisá que el campo **Body Collider** del componente `Player Death Handler` haya quedado asignado — si tenés un solo `Collider2D` en el GameObject raíz del Player, se autocompleta solo; si el collider físico está en un hijo o es otro, asignalo a mano.
- **Bug arreglado: salías disparado sin parar al morir.** Si el golpe que te mata también trae knockback (`HitFeedback` le pone velocidad al Rigidbody2D del jugador), y `PlayerDeathHandler` desactivaba `Player Controller` inmediatamente — como `Player Controller` es el único que toca `rb.velocity` cada frame, al desactivarlo esa velocidad del empujón quedaba puesta para siempre (la física no la frena sola sin fricción). Ahora `PlayerDeathHandler.HandleDied()` pone `rb.velocity = Vector2.zero` antes de desactivar el control, así que el cuerpo queda quieto en el lugar. Igual que con el collider, si el `Rigidbody2D` no está en el GameObject raíz del Player, hay que asignar el campo **Rb** a mano.

## 4.25 Loot base subido otra vez

Sin número exacto, otro escalón hacia arriba (recordá corregir el Prefab del Goblin a mano, el cambio de código no lo actualiza solo):
- `Min/Max Coin Drop`: 1-5 → **2-7**.
- `Arrow Drop Chance`: 0.7 → **0.85**.
- `Min/Max Arrow Drop`: 1-4 → **2-5**.

## 4.26 Ataque cuerpo a cuerpo (cuchillo) — clic derecho

- `Assets/Scripts/PlayerMelee.cs` (nuevo, va en el Player): clic derecho ataca cuerpo a cuerpo con cooldown (`Attack Cooldown`, mejorable después). El golpe es un **cono direccional**: pega a los goblins que estén dentro de `Attack Range` **y** dentro de `Attack Angle` grados alrededor de hacia dónde apuntás con el mouse (no es un círculo completo alrededor tuyo, solo lo que tenés adelante). Daño al azar `Min/Max Damage` (1 a 4, como pediste).
- **El "arco alrededor del jugador"** se dibuja con un `Line Renderer` (campo `Range Arc`, opcional) que arma un arco real a la distancia `Attack Range`, cubriendo el ángulo `Attack Angle`, centrado en hacia dónde apuntás — mismo estilo/idea que el arco del arco de tiro, pero mostrando el alcance real del cuchillo en vez de la carga.
- **Efecto de navajazo:** en vez de un `ParticleSystem` de Unity (difícil de armar bien a mano y de que yo te lo arme por código de forma confiable), generé partículas cuadradas 100% por código — no dependen de ningún sprite que tengas que crear vos. Aparecen en fila desde la punta de arriba del arco hasta la de abajo (barrido rápido, `Slash Sweep Duration`), cada una se desvanece sola (`Slash Particle Lifetime`). Tamaño y color configurables.
- **Alcance a futuro:** por ahora solo golpea objetos con el componente `GoblinAI` específicamente (no cualquier `Health`) — a diferencia de los spikes, que son genéricos. Si en el futuro los enemigos nuevos no todos heredan de `GoblinAI`, hay que revisar este chequeo (por ejemplo con un tag compartido "Enemy"). Ya se agregó `IncreaseAttackSpeed(amount)` (baja el cooldown, con piso de 0.1s) lista para conectar a un futuro botón de la tienda, pero todavía no hay botón — eso queda pendiente, como pediste.
- **Falta en el Editor:**
  1. En el `Player`, **Add Component → Player Melee**.
  2. (Opcional pero recomendado) Creá un GameObject hijo del Player llamado algo como `MeleeRangeArc`, agregale un **Line Renderer** (mismo tipo de configuración que el `Aim Arc` del arco: sin material específico necesario, ancho fino), y asignalo al campo **Range Arc** del `Player Melee`.
  3. Ajustá `Attack Range`, `Attack Angle`, `Attack Cooldown` y los valores del navajazo a gusto y probá.
- **Bug arreglado + rango subido:** el arco se dibujaba en espacio local del propio GameObject `Range Arc` — si ese hijo no queda exactamente centrado en el jugador (posición 0,0,0 relativa al Player), el arco se ve dibujado lejos de donde realmente pega el ataque. Ahora usa espacio global calculado siempre desde la posición real del jugador, así que no importa dónde haya quedado ese hijo en la Hierarchy. De paso, `Attack Range` subió de 1 a **1.8** — bastante más alcance que el arco de tiro, como pediste.
- **Corrección sobre el efecto de partículas (consejo anterior estaba al revés):** para que las partículas se vean como un rastro conectado (el arco completo visible un instante) en vez de puntos sueltos, la vida de cada partícula (`Slash Particle Lifetime`) tiene que ser **igual o mayor** que el tiempo del barrido (`Slash Sweep Duration`) — así todas quedan vivas juntas un instante antes de desvanecerse. Había recomendado lo contrario. Valores nuevos: `Slash Particle Count` 8, `Slash Particle Size` 0.18 (más grande, más visible), `Slash Sweep Duration` 0.08, `Slash Particle Lifetime` 0.16.
- **Nuevo: flash en el arco al golpear.** Para no depender solo de que las partículas se vean bien, el propio `Range Arc` (el `Line Renderer`) ahora se pone más ancho y brillante (`Slash Flash Color`/`Slash Flash Width`) durante `Slash Flash Duration` (0.1s) justo en el instante del golpe — un navajazo claro e inconfundible incluso si las partículas quedan chicas o mal ajustadas.
- **Seguía sintiéndose lento incluso con las partículas ya rápidas (0.05-0.08s) y sin tocar el `Attack Cooldown`** (el usuario aclaró que ese lo quiere en 1s a propósito — no quiere atacar más seguido, solo que el golpe en sí se sienta instantáneo). Diagnóstico: el personaje no reaccionaba visualmente al atacar — solo aparecían partículas cerca suyo mientras el sprite seguía con su animación normal de caminar/parado, así que se sentía desconectado. Se agregó un "pop" de escala rápido (`Punch Scale`/`Punch Duration`) directamente sobre el `transform` del jugador, sincronizado con el navajazo — un golpe de impacto visual en el personaje mismo, no solo en las partículas de al lado.

- **Bug arreglado: el barrido salía invertido (abajo→arriba) apuntando a la izquierda.** Mismo tipo de problema que ya habíamos arreglado en el arco de tiro — el orden de las partículas se calculaba en base al ángulo absoluto de apuntado, así que al mirar a la izquierda el sentido rotacional se invertía. Se agregó `flipSweep` en `SlashEffectRoutine` (misma idea que en `PlayerAttack.UpdateAimArc`) para que el barrido siempre vaya arriba→abajo (apuntando a los costados) o izquierda→derecha (apuntando arriba/abajo), sin importar hacia qué lado mires.

## 4.27 Tienda: mejoras de la daga

Mismo patrón que las mejoras del arco — tres botones nuevos e independientes, cada uno con su propio costo escalable:
- `Shop.BuyMeleeDamage()` → `PlayerMelee.IncreaseDamage(int)` (sube min y max daño de la daga parejo).
- `Shop.BuyMeleeRange()` → `PlayerMelee.IncreaseRange(float)` (sube `Attack Range`).
- `Shop.BuyMeleeSpeed()` → `PlayerMelee.IncreaseAttackSpeed(float)` (el método ya existía, preparado desde que armamos la daga — baja el cooldown, con piso de 0.1s).
- Todo persiste entre reinicios con R igual que las demás mejoras (`PlayerProgress.MeleeDamageBonus/MeleeRangeBonus/MeleeSpeedBonus`, reaplicados en `Shop.ReapplyStoredProgress()`).
- **Falta en el Editor:** 3 botones nuevos en el `ShopPanel` (mismo patrón de siempre: `Button` + `Text` de costo + `On Click() → Shop.BuyMeleeDamage` / `Shop.BuyMeleeRange` / `Shop.BuyMeleeSpeed`), y asignar **Player Melee** en el campo nuevo del componente `Shop`.

## 4.28 Sistema de stats de enemigos por ronda (genérico, pensado para futuros enemigos)

- **El problema:** antes, el daño/vida/velocidad/cooldown de ataque de los goblins eran fijos en el Prefab — los mismos en la ronda 1 que en la ronda 10. No había forma de armar una curva de dificultad ni de controlar stats de un enemigo específico por ronda.
- **La solución, genérica (no atada a "Goblin" en el código):**
  - `Assets/Scripts/EnemyStatOverride.cs` (nuevo): una clase simple con `Max Health`, `Min/Max Damage`, `Attack Cooldown`, `Move Speed`; y una interfaz `IEnemyStatOverride` con un solo método `ApplyStatOverride(stats)`.
  - `GoblinAI.cs` ahora implementa `IEnemyStatOverride` — al aplicarse, sobreescribe sus propios `moveSpeed`, `attackCooldown`, `minAttackDamage`, `maxAttackDamage`, y llama a `Health.SetMaxHealth(...)` (nuevo, fija el máximo directamente — a diferencia de `IncreaseMaxHealth`, que suma).
  - `RoundManager.RoundConfig` (la config de cada una de las 10 rondas) ahora tiene un campo `Enemy Stats` con esos 5 valores. Ya le puse una curva de dificultad de arranque (vida 10→36, daño 1-2→4-6, cooldown 1.0→0.55, velocidad 1.5→2.2 a lo largo de las 10 rondas) — son solo un punto de partida razonable, la idea es que la ajustes vos a gusto en el Inspector.
  - `WaveManager.cs`: nuevo `SetEnemyStatOverride(stats)` — al spawnear cada enemigo, si el prefab tiene un componente que implemente `IEnemyStatOverride`, le aplica esos stats automáticamente. `RoundManager.StartRound()` le pasa el `Enemy Stats` de la ronda actual antes de lanzar la oleada.
- **Por qué es "genérico para futuros enemigos":** el chequeo en `WaveManager` es `goblin.GetComponent<IEnemyStatOverride>()` — no pregunta "¿sos un Goblin?", pregunta "¿implementás esta interfaz?". Cualquier script de enemigo nuevo que se agregue más adelante (`OrcAI`, `SkeletonAI`, lo que sea) solo necesita implementar `IEnemyStatOverride` (un solo método) para heredar automáticamente este mismo sistema de stats por ronda, sin tocar `WaveManager` ni `RoundManager`.
- **Límite actual (anotado, no resuelto):** `WaveManager` todavía solo sabe spawnear **un tipo de enemigo por ronda** (`Goblin Prefab` es un solo campo). Si más adelante querés que una ronda tenga, por ejemplo, goblins Y orcos mezclados con stats distintos cada uno, va a hacer falta extender `WaveManager`/`RoundConfig` para manejar una lista de "grupos de spawn" en vez de un solo prefab — no lo armé porque hoy solo existe un tipo de enemigo, pero la interfaz `IEnemyStatOverride` ya deja el terreno preparado para esa expansión.
- **No hace falta nada en el Editor** para esto — los 10 valores por ronda ya vienen precargados en el código, editables directamente en el Inspector del `Round Manager` (desplegando `Rounds → Element N → Enemy Stats`).

## 4.29 ESC cierra la tienda

`Shop.cs`: con la tienda abierta, `Esc` ahora hace exactamente lo mismo que clickear "Continuar"/"Respawnear Ronda X" (llama al mismo `Continue()`) — funciona igual en las dos situaciones (compra normal a mitad de partida, o pantalla de muerte). No requiere nada en el Editor.

## 4.30 Comprar más capacidad máxima de flechas

- `PlayerAttack.cs`: nuevo `IncreaseMaxAmmo(amount)` — sube `Max Ammo` **y** te da esa cantidad de flechas gratis en el momento (mismo criterio que subir la vida máxima: el upgrade también rellena, se siente mejor que solo subir un número invisible).
- `Shop.cs`: nuevo botón `Buy Max Ammo` — costo escalable, mismo patrón que las demás mejoras.
- **Detalle técnico importante (por qué no se reutilizó `Shop.ReapplyStoredProgress()`):** la munición actual (`PlayerAmmo.CurrentAmmo`) ya persistía entre reinicios de escena desde antes, y `PlayerAttack.Awake()` la recorta a `Mathf.Min(maxAmmo, ...)` para no pasarse del máximo. Si el bono de `Max Ammo` se reaplicara recién en `Shop.Start()` (que corre después de `Awake()`), la munición guardada se recortaría primero contra el máximo VIEJO (por ejemplo 20) antes de que el máximo subiera a 30, perdiendo flechas de más. Por eso `PlayerAttack.Awake()` ahora suma `PlayerProgress.MaxAmmoBonus` a `maxAmmo` **antes** de hacer ese recorte — se autogestiona, no depende de `Shop`.
- **Falta en el Editor:** un botón más en el `ShopPanel` (mismo patrón: `Button` + `Text` de costo + `On Click() → Shop.BuyMaxAmmo`).

## 4.31 Centro de energía destruido mata al jugador + barras de HP con "good feeling"

**Centro destruido → muerte del jugador:**
- `Health.cs`: nuevo `Kill()` — fuerza la muerte instantánea (pone la vida en 0 y dispara `OnDied`), sin importar el daño. Sirve para "muertes forzadas" como esta, no solo daño acumulado.
- `Assets/Scripts/EnergyCenterGuard.cs` (nuevo, va en el `GameManager`): al arrancar, busca todos los centros de energía (por tag `EnergyCenter`, igual que hace `Shop`) y escucha el `OnDied` de cada uno. Si **cualquiera** de los centros llega a 0 HP, llama `playerHealth.Kill()` — dispara toda la cadena de muerte que ya existe (`PlayerDeathHandler`, pantalla de reintentar, etc.), sin duplicar lógica.
- Como `RoundHealReset` ya revive y cura todos los centros al arrancar/reanudar una ronda, si morís por esto y volvés a jugar esa misma ronda, el centro destruido también vuelve a estar sano — no hizo falta tocar nada ahí.
- **Falta en el Editor:** en el `GameManager`, **Add Component → Energy Center Guard**, asignale el `Health` del jugador (el tag `EnergyCenter` ya viene por defecto).

**Barras de HP con "good feeling" al recibir daño:**
- `HealthBar.cs` (el que usa el HUD para las barras de vida del jugador y del centro de energía) ahora tiene, opcionalmente:
  - **Barra fantasma con retraso** (`Trail Fill Image`): al recibir daño, la barra principal baja al toque, pero una segunda barra (detrás, de otro color) se queda en el valor viejo un instante (`Trail Delay`) y después "cae" suavemente hasta alcanzar a la real (`Trail Catch Up Speed`) — el clásico efecto de "cuánto acabás de perder" que se ve en la mayoría de los juegos con buen feedback de daño.
  - **Shake rápido** (`Shake Magnitude`/`Shake Duration`): la barra tiembla un instante al recibir el golpe.
  - Todo es opcional — si no asignás `Trail Fill Image`, simplemente no aparece esa barra fantasma, el resto sigue funcionando igual que antes.
- **Bug arreglado:** al morir, la barra fantasma podía quedar a mitad de camino (mostrando 80-90% aunque el texto ya dijera "0/10") porque el efecto de "caída suave" no tenía garantía de terminar a tiempo. Ahora `HealthBar` escucha `Health.OnDied` y fuerza la barra fantasma directo a 0 sin animación en ese momento — no depende de que el efecto normal alcance a tiempo.
- No toqué `WorldHealthBar.cs` (si existe una barra flotante separada sobre los personajes en el mundo, no el HUD) — quedó fuera de esto, avisame si también la querés con este efecto.
- **Falta en el Editor:** para ver la barra fantasma, hay que duplicar el `Image` de fill de cada barra de HP (Player y Energy Center en el HUD), ponerlo **detrás** del fill actual en la Hierarchy (mismo tamaño/posición, "Image Type: Filled" igual que el original), con un color distinto (blanco o naranja suelen funcionar bien), y asignarlo al campo **Trail Fill Image** del componente `Health Bar`. El shake funciona sin tocar nada más.

## 4.32 Las flechas ya no chocan contra los huecos (tiles sólidos pero sin piso)

- Hay tiles que son "hueco" (sin piso, el jugador no puede caminar ahí todavía — a futuro se podrá caer) pero que hoy están marcados como sólidos para bloquear al jugador. El problema: las flechas también los trataban como pared y se destruían ahí, lo cual se ve raro (una flecha no debería chocar contra un hueco).
- `Arrow.cs`: si el colisionador tiene el tag `Hole`, la flecha lo ignora por completo y sigue de largo — no se destruye, no cuenta como impacto.
- **Falta en el Editor:**
  1. Creá el Tag `Hole` (Inspector → Tag → Add Tag...) si no existe.
  2. Los tiles de hueco necesitan estar en su **propio Tilemap** (un GameObject de Tilemap separado del resto de paredes/piso, con su propio `Tilemap Collider 2D`) para poder taggearlos independientemente — un Tag se pone por GameObject, no por tile individual dentro de un mismo Tilemap. Si ya los tenés en un Tilemap separado, simplemente asignale el tag `Hole` a ese GameObject.
  3. Si todavía están mezclados en el mismo Tilemap que las paredes normales: hay que cortar esos tiles de ahí (Tilemap → Eraser en las celdas de hueco) y volver a pintarlos en un Tilemap nuevo (`Create → 2D Object → Tilemap` dentro del mismo Grid), con su propio `Tilemap Collider 2D`, tagueado `Hole`.
- **Bug arreglado — los goblins se atoraban contra el hueco.** `GoblinAI` calculaba caminos usando solo dos Tilemaps como obstáculo ("Tilemap" y "Objects", detectados por nombre) — como el hueco ahora vive en un Tilemap nuevo y separado, el pathfinder no sabía que ahí no se podía pasar, calculaba un camino derecho a través del hueco, y el goblin quedaba trabado contra el collider sólido sin poder avanzar. Se agregó `holesTilemap` (auto-detectado buscando un GameObject llamado exactamente `Tilemap - Holes`) a la lista de obstáculos del pathfinder — ahora los goblins también lo rodean.
- **Importante:** para que el auto-detectado funcione, el Tilemap del hueco tiene que llamarse **exactamente** `Tilemap - Holes` (mismo nombre que usé en las instrucciones del punto anterior). Si le pusiste otro nombre, o si querés asignarlo a mano igual, andá al Prefab del Goblin → componente `Goblin AI` → campo **Holes Tilemap**, y arrastralo ahí directamente (así no depende del nombre exacto).

## 4.33 Rediseño de la tienda — primera etapa (sistema de niveles + shake)

Se descartó la idea del árbol de habilidades conectado (4.28.2) por algo más simple: cada mejora ahora tiene un **nivel con tope**, mostrado como "3/5", en vez de subir para siempre.

- `Shop.cs`: nuevo `Max Upgrade Level` (5 por defecto, compartido por las 10 mejoras que suben de nivel — Vida jugador, Vida centros, Capacidad de flechas, Velocidad de movimiento, Daño distancia, Velocidad de carga, Suerte, Daño daga, Alcance daga, Velocidad daga). Al llegar al tope, el botón ya no cobra nada — el precio muestra **"MAX"** en vez de un número, y clickearlo de nuevo solo tira el aviso "Nivel máximo" con el mismo shake de cámara que "no te alcanza".
- Cada una de esas 10 mejoras tiene ahora un campo de texto nuevo (`...Level Text`) que muestra `"{compras}/{Max Upgrade Level}"` — ese es el indicador gráfico de nivel que pediste, mucho más simple que el árbol de nodos.
- "Comprar Flechas" (relleno, precio fijo) y "Comprar Respawn Ronda X" (tope natural por rondas superadas, no por nivel) quedaron fuera de este sistema — no tiene sentido ponerles un nivel fijo.
- **Shake de cámara al fallar una compra:** `Shop.cs` ahora tiene una referencia a `Camera Follow` y usa el mismo método `Shake()` que ya usa `HitFeedback` cuando te pegan — se dispara tanto en "no te alcanza" como en "nivel máximo".
- **Sobre el bug reportado del botón de respawn:** revisé el código a fondo y, en la captura que mandaste (moriste en la ronda 1, sin haber superado ninguna todavía), el botón pago **"Comprar Ronda X" correctamente no aparece** — la lógica ya lo oculta bien (`FurthestClearedRound` tiene que ser al menos checkpoint+1). Sospecho que lo que viste como "bug" es en realidad el botón **gratis** "RESPAWNEAR RONDA 1", que hoy tiene exactamente el mismo estilo visual que todos los botones de compra (mismo blanco, mismo precio en rojo al lado) — así que parece que "debería costar algo pero no te cobra nada", cuando en realidad nunca debe cobrar porque es gratis por diseño. La solución es de estilo, no de lógica: hay que diferenciarlo visualmente (ver el punto siguiente).
- **Falta en el Editor:**
  1. En el componente `Shop`, asigná **Camera Follow** (la cámara principal con ese componente).
  2. Por cada una de las 10 mejoras con nivel, agregá un `Text` más (podés duplicar el de costo) mostrando el nivel, y asignalo al campo `...Level Text` correspondiente (por ejemplo `Player Hp Level Text`, `Damage Level Text`, etc. — los nombres siguen el mismo patrón que ya conocés).

## 4.34 Guía de estilo para pulir los botones de la tienda (a hacer en el Editor, guiado)

Esto es trabajo de Editor, no de código — pero te dejo una guía concreta para ir avanzando:

**Textos más cortos sugeridos** (para que quepan bien con el badge de nivel al lado):
| Actual | Sugerido |
|---|---|
| VIDA (+) | VIDA |
| VIDA CENTROS (+) | VIDA CENTROS |
| +5 CAPACIDAD Y LLENAR | +CAPACIDAD |
| VELOCIDAD AL CAMINAR (+) | VELOCIDAD |
| DAÑO DISTANCIA (+) | DAÑO ARCO |
| DAÑO CUERPO A CUERPO (+) | DAÑO DAGA |
| VELOCIDAD DE CARGA A DISTANCIA (+) | CARGA ARCO |
| COOLDOWN CUERPO A CUERPO (+) | VELOCIDAD DAGA |
| DISTANCIA CUERPO A CUERPO (+) | ALCANCE DAGA |
| SUERTE (+) | SUERTE |

Usar "ARCO" y "DAGA" de forma consistente en vez de "A DISTANCIA"/"CUERPO A CUERPO" repetido en cada uno — se lee más rápido de un vistazo.

**Reacomodo sugerido de cada botón** (de izquierda a derecha): ícono chico del stat (opcional) → nombre corto → badge de nivel "3/5" (chip redondeado, esquina o al lado del texto) → precio, alineado a la derecha, con su propio fondo/chip en vez de flotando suelto en rojo.

**Para que el botón gratis (Respawnear/Continuar) no se confunda con uno de compra:** dale un color de fondo distinto (verde o azul, algo que lea "acción/confirmar" en vez de "comprar") y sacale cualquier parecido a precio.

**Estilo general (para que no se vea "plano"):**
- Reemplazá el `Source Image` del `Button`/`Image` de fondo por un sprite con bordes redondeados en vez del rectángulo blanco default de Unity — si no tenés uno en tus assets, un sprite 9-sliced simple (un cuadrado con esquinas redondeadas, `Image Type: Sliced`) alcanza y se puede reusar en todos los botones.
- En el componente `Button`, la pestaña **Transition → Color Tint** ya trae por defecto un color más oscuro al pasar el mouse/clickear — hoy probablemente está en blanco puro, cambiá el `Normal Color` a algo con más personalidad (un tono oscuro/marrón que combine con tu paleta de dungeon) y dejá que el highlight/pressed se vean solos.
- Metele un poco de espaciado entre botones (`Vertical/Grid Layout Group` en el panel contenedor con `Spacing` > 0) si hoy están pegados.

Esto es un punto de partida — cuando quieras, seguimos afinando colores/tamaños puntuales viendo cómo va quedando en el Editor.

## 4.35 Goblins atascados en pasillos angostos

**Causa:** varios goblins con collider sólido tratando de pasar por un pasillo de 1 celda al mismo tiempo se empujan entre sí sin poder avanzar — clásico "atasco de tráfico" de agentes físicos sin lógica de esquivar entre ellos. El pathfinding tampoco sabe de otros goblins, solo de paredes/objetos/huecos estáticos, así que varios calculan el mismo camino y convergen en el mismo cuello de botella.

**Decisión final (corregida): no desactivar la colisión entre goblins.** La primera idea (Layer Collision Matrix, dejarlos superponerse libremente) se descartó — el usuario no quiere que 3 goblins amontonados se vean como 1 solo. En cambio, se resolvió **por IA de movimiento**, sin tocar la física:

- `GoblinAI.cs`: nueva `ApplySeparation()` — mientras camina (persiguiendo o retirándose), cada goblin revisa qué otros goblins tiene cerca (`Separation Radius`, 0.5 por defecto) y suma una fuerza que lo empuja levemente lejos de cada uno, mezclada con la dirección hacia donde ya quería ir (`Separation Weight`, 0.6 — qué tan fuerte pesa "alejarse" contra "seguir el camino"). Es la técnica clásica de "separación" de IA de bandada (boids): no es esquivar perfecto, es una tendencia a no pisarse. Si ya hay un goblin parado atacando el centro, uno nuevo que se acerca lo va a sentir como "vecino cercano" y va a tender a acomodarse al lado en vez de caminar directamente encima.
- Como la colisión física sigue activa entre ellos, ahora se combinan tres capas: (1) tienden a no acercarse tanto por la separación, (2) si aun así chocan, la física los empuja como siempre, (3) si con todo eso igual quedan atascados, el empujón de emergencia (`Anti-atascamiento`, ya implementado antes) los desatasca.
- No hace falta tocar Layers ni Physics2D — quedó descartado ese paso del Editor. Si después de probar esto seguís viendo demasiado amontonamiento, ahí sí retomamos la opción de aflojar la colisión entre ellos (o combinarla con esto).

## 4.36 Cooldown de la daga — aclaración (no era bug ni FPS)

- El usuario notó la daga "lenta de nuevo" — no era ni un cambio accidental ni FPS: `Attack Cooldown` había quedado a propósito en **1 segundo**, por pedido explícito de un mensaje anterior ("no quiero poder atacar tan rápido"). El barrido/animación del golpe sí se había hecho rápido, pero el tiempo **entre** golpes seguía en 1s completo.
- Bajé el default del código a **0.5s** como punto medio. Falta poner ese valor a mano en el Inspector del `Player Melee` (el campo ya existía con 1 guardado).
- **Aclaración siguiente:** el usuario en realidad se refería a otra cosa — el barrido de las partículas (de arriba a abajo del arco), que se sentía lento otra vez. Después de varias rondas de ida y vuelta con `Slash Sweep Duration` y `Slash Particle Lifetime` como dos números independientes que había que mantener coordinados a mano (y que se seguían desincronizando), se simplificó: **`Slash Particle Lifetime` dejó de ser un campo editable** y ahora se calcula solo como `Slash Sweep Duration × Slash Particle Lifetime Multiplier` (2 por defecto) — con un solo número (`Slash Sweep Duration`, bajado a 0.06) alcanza para controlar qué tan rápido se siente todo el efecto, sin poder volver a desincronizarse.
- **Falta en el Editor:** el campo viejo `Slash Particle Lifetime` va a desaparecer del Inspector (ya no existe) y va a aparecer uno nuevo, `Slash Particle Lifetime Multiplier` — no hace falta tocarlo, el default (2) ya da un buen resultado. Sí conviene poner `Slash Sweep Duration` en 0.06 a mano.

## 4.37 Curva de precios — probado y revertido

Se probó bajar `Cost Growth` (1.3 → 1.29/1.26 según costo base) para que el nivel 10 terminara cerca de $200, pero el usuario aclaró que $200 fue un cálculo aproximado al pasar, no un tope real — **se revirtió todo a 1.3** (como estaba antes de este experimento) en las 10 mejoras con nivel. Con 1.3, el nivel 10 termina en ~$212 (costo base 20) o ~$265 (costo base 25) — así queda, sin cambios pendientes en el Editor por esto.

## 4.38 Precios base de la tienda bajados a la mitad

Sin número exacto pedido, bajé todos los `Base Cost` a la mitad (con el mismo `Cost Growth` de antes, la curva completa se corre para abajo):
- Costo base 20 → **10**: Vida jugador, Vida centros, Velocidad de movimiento, Daño Daga, Alcance Daga, Velocidad Daga, Suerte.
- Costo base 25 → **15**: Daño Distancia, Velocidad de Carga, Capacidad de Flechas.
- `Arrow Batch Cost` (Comprar Flechas, precio fijo) 15 → **8**.
- `Respawn Skip Base Cost` 30 → **15**.
- `Luck Base Cost` bajado otro poco más, aparte de los demás: 10 → **5** (el primer nivel de Suerte queda en $5).
- **Falta en el Editor:** estos campos ya están guardados en el `Shop` de la escena con los valores viejos — hay que ir campo por campo y poner los nuevos a mano.

## 4.39 Rediseño visual de la tienda — Fase 1 y 2 (ventana)

- El GUI kit (`Assets/4 GUI`) ya viene con todas las piezas exportadas por separado (`1 Interface`, `2 Buttons`, `3 Icons`, `4 Bars`) — no hizo falta tocar los `.psd`.
- Las piezas individuales de `1 Interface/Tile_XX.png` son de 16x16px cada una, y se combinan de a 3 para formar tiras (izquierda/medio/derecha). Identifiqué las 9 exactas que arman una ventana completa con título:
  - Arriba (título): `Tile_07`, `Tile_08`, `Tile_09`
  - Cuerpo (se repite verticalmente): `Tile_19`, `Tile_20`, `Tile_21`
  - Abajo: `Tile_22`, `Tile_23`, `Tile_24`
- Las combiné en un solo sprite de 48x48px, guardado en `Assets/4 GUI/1 Interface/Window_Shop.png` — listo para 9-slice con **Border L/R/T/B = 16** cada uno (justo un tercio, porque cada tile es 16px). Probé cómo se ve estirado a tamaño real de ventana y funciona limpio, sin artefactos.
- **Falta en el Editor:**
  1. Dale foco a Unity (o `Ctrl+R`) para que detecte `Window_Shop.png`.
  2. Seleccionalo → Inspector → **Filter Mode: Point** (para que se vea nítido, no borroso) → Apply.
  3. Abrí el **Sprite Editor** → panel **Border** → poné `L=16, R=16, T=16, B=16` → Apply → cerrar.
  4. En el `Image` de fondo del `ShopPanel`: **Source Image → Window_Shop**, **Image Type → Sliced**, tildar **Fill Center**.
  5. Dentro del panel, en la "pestañita" oscura que queda arriba (ese es el lugar pensado para el título), poné un `Text` que diga "TIENDA" con la fuente `TinyFontCraftpixPixel`.

## 4.40 Bug arreglado: "+Capacidad y Llenar" no llenaba de verdad

`PlayerAttack.IncreaseMaxAmmo` solo sumaba el incremento a la munición actual (`currentAmmo += amount`), no la llenaba al 100% — si no estabas al máximo antes de comprar, seguías sin estarlo después, aunque el botón prometa "Y LLENAR". Ahora hace `currentAmmo = maxAmmo` después de subir el máximo, llenando siempre por completo. Además, el campo `Max Ammo Increase` del `Shop` quedó en 10 mientras el texto del botón dice "+5" — hay que igualar uno de los dos a mano en el Inspector.

## 4.41 Botón "Comprar Ronda X" siempre visible, bloqueado con candado en vez de desaparecer

- `Shop.cs`: el botón ya no se oculta con `SetActive(false)` cuando no está disponible — ahora se queda siempre visible, pero se deshabilita con `Button.interactable = false` (el mecanismo nativo de Unity: no se puede clickear, y el propio `Button` ya atenúa su color solo en ese estado vía su `Color Tint`). Encima se prende un ícono de candado (`Buy Respawn Lock Icon`) cuando está bloqueado. El texto sigue mostrando "COMPRAR RONDA X" siempre (para que sepas qué se desbloquea), y el precio se vacía mientras esté bloqueado.
- El campo `Buy Respawn Button` cambió de tipo (`GameObject` → `Button`) — **hay que volver a arrastrar la referencia en el Inspector**, la vieja se pierde con el cambio de tipo.
- **Falta en el Editor:**
  1. En el `Shop`, volvé a asignar **Buy Respawn Button** (ahora pide un `Button`, no cualquier GameObject — arrastrá el mismo botón de siempre, Unity va a tomar su componente Button automáticamente).
  2. Agregá un ícono de candado como hijo del botón (por ejemplo `Icon_06` del kit, o cualquiera que tengas a mano), posicionado donde quieras que se vea (por ejemplo superpuesto al precio). Asignalo al campo nuevo **Buy Respawn Lock Icon**.
  3. Dejalo desactivado por defecto en la escena (se prende y apaga solo desde código).

## 4.42 Íconos + barra de niveles en pips (cuadraditos) por mejora

- `Assets/4 GUI/4 Bars/Pip.png` (nuevo, generado por código): un cuadradito blanco de 10x10 con borde oscuro, **neutro a propósito** — un tile del kit ya coloreado se mezcla feo al tintarlo, uno blanco tiñe limpio con cualquier color que le pongas en `Level Pip Bar → Filled Color`.
- `Shop.cs`: se agregó un campo `LevelPipBar` al lado de cada `LevelText` de las 10 mejoras con nivel (`playerHpPipBar`, `damagePipBar`, etc.) y `UpdateLevelText` ahora también actualiza el pip bar si está asignado — no hace falta sacar los campos de texto viejos, simplemente no les asignes nada si ya no los querés mostrar (el espacio libre queda para los 10 pips, como pediste).
- **Íconos sugeridos** (todos ya están en `Assets/4 GUI/3 Icons/`, no hace falta copiar nada):

| Mejora | Ícono |
|---|---|
| Vida (jugador) | `Icon_41` (corazón) |
| Vida Centros | `Icon_41` (corazón, distinto tinte) o `Icon_01` (escudo) |
| +10 Flechas | `Icon_23` (flecha) — sin pips, no tiene nivel |
| +Capacidad y Llenar | `Icon_23` (flecha) o `Icon_46` (grilla) |
| Velocidad al Caminar | `Icon_28` (rayo) |
| Daño Distancia | `Icon_23`/`Icon_31` (flecha/impacto) |
| Carga Flecha | `Icon_04` (reloj) |
| Daño Daga | `Icon_07` o `Icon_30` (cruzado) |
| Cooldown Daga | `Icon_04` (reloj, mismo que Carga Flecha, distinto tinte) |
| Distancia Daga | `Icon_09` (aro/diana) |
| Suerte | `Icon_05` (estrella) |

- **Falta en el Editor — armar UNA fila como plantilla (por ejemplo "Vida (+)"), después duplicar:**
  1. Arrastrá `Icon_41` como `Image` hijo del botón, a la izquierda del texto.
  2. Creá un GameObject vacío `LevelPips` (hijo del botón, después del texto), agregale **Horizontal Layout Group** (Spacing chico, 1-2px) y el componente **Level Pip Bar**.
  3. En un lugar cualquiera de la escena (puede ser el mismo `LevelPips` desactivado como plantilla, o un prefab), armá UN `Image` chico (10x10 aprox) con `Sprite = Pip`, y arrastralo al campo **Pip Prefab** del `Level Pip Bar`.
  4. En **Filled Color**, elegí un color por mejora (por ejemplo rojo para Vida, amarillo para Suerte, celeste para velocidad) — así cada fila se distingue como en tu referencia. En **Empty Color**, un gris apagado con poca opacidad para todas.
  5. En el componente `Shop`, arrastrá ese `Level Pip Bar` al campo correspondiente (`Player Hp Pip Bar`, etc.).
  6. Repetí para las otras 9 mejoras con nivel, cambiando ícono y color de relleno en cada una.

## 4.43 Precios de la tienda sin el símbolo $

`Shop.cs`: los precios ahora muestran solo el número (`text.text = cost.ToString()`), sin el `$` adelante.

**Actualización:** `CoinText.cs` (el contador de monedas del HUD arriba a la izquierda) también se cambió para mostrar solo el número, sin `$` — ya no queda ningún `$` en toda la UI.

## 4.44 Bug arreglado: "Comprar Ronda X" salía desbloqueado antes de morir nunca

- **Causa:** el estado bloqueado/desbloqueado del botón solo se calculaba dentro de `OpenForRetry()` (la pantalla de muerte). Si abrías la tienda voluntariamente (botón SHOP del HUD) antes de haber muerto ni una vez en esa partida, ese cálculo nunca había corrido — el botón se quedaba con lo que tuviera puesto en el Editor (interactable = true por defecto de Unity), sin importar tu progreso real.
- **Arreglo:** `Shop.Open()` ahora también llama a `UpdateRetryButtons()` cada vez que se abre la tienda, sea voluntario o por muerte. Además, `canBuyNext` ahora también exige `isRetryPending` (solo tiene sentido comprar un salto de ronda durante la pantalla de reintentar, no navegando la tienda en medio de una ronda con vida) — así que fuera de la pantalla de muerte, el botón queda bloqueado siempre, correctamente.

## 4.45 Cono de ataque de la daga más chico y más cerca del jugador

`PlayerMelee.cs`: el arco morado (indicador de rango) pegaba a demasiados goblins de golpe porque era muy ancho y llegaba muy lejos. Se redujeron los dos valores por defecto:

- `Attack Angle`: 90° → 55° (cono bastante más angosto, ya no barre casi medio círculo).
- `Attack Range`: 2.5 → 1.7 (el arco queda más pegado al jugador).

**Falta en el Editor:** estos son solo los valores por defecto del código — como siempre, si tu `Player Melee` en la escena ya tiene otros números guardados (los que quedaron de cuando lo subiste a 2.5/90), no se actualizan solos. Volvé a poner **Attack Range = 1.7** y **Attack Angle = 55** a mano en el Inspector. Si al probarlo lo sentís todavía muy angosto o muy corto, son solo un punto de partida — ajustalos a tu gusto desde ahí.

## 4.46 Bug arreglado: el barrido de partículas del dagazo se sentía en cámara lenta

- **Causa real (no era el cooldown):** `SlashEffectRoutine` repartía las partículas del barrido con un `yield return new WaitForSeconds(stepDelay)` **por cada partícula**. Un coroutine de Unity solo puede reanudar como máximo una vez por frame renderizado — así que si `stepDelay` pedido es más chico que la duración de un frame (que es case siempre, con `Slash Sweep Duration = 0.05` repartido entre varias partículas), cada paso terminaba tardando **un frame completo igual**, sin importar qué tan chico fuera el número pedido. Resultado: entre más `Slash Particle Count` le subías (lo tenías en 15, el default es 8), más frames completos tardaba el barrido entero — con 15 partículas eran 14 pasos de mínimo 1 frame cada uno, casi el doble que con 8. Por eso se sentía "en cámara lenta" aunque `Slash Sweep Duration` siguiera diciendo 0.05.
- **Arreglo:** `SlashEffectRoutine` ahora reparte las partículas por **tiempo real transcurrido** (acumulando `Time.deltaTime` y comparando contra el umbral de cada partícula) en vez de un `WaitForSeconds` por partícula — puede spawnear varias partículas en el mismo frame si les toca. Así el barrido completo nunca dura más que `Slash Sweep Duration` (como mucho un frame de margen), sin importar cuántas partículas le pongas a `Slash Particle Count`.
- **No hace falta tocar nada en el Editor** — este arreglo es de lógica interna, no cambia ningún valor por defecto serializado, así que tus números actuales (`Slash Particle Count = 15`, `Slash Sweep Duration = 0.05`, etc.) quedan igual y ahora sí se respetan de verdad.

## 4.47 Teclas de debug: sumar monedas y saltar de ronda

- **`Assets/Scripts/DebugKeys.cs`** (nuevo): componente chico con dos teclas configurables:
  - **F1** → suma monedas (`Currency.Add`, 10 por default, ajustable en `Coins Per Press`).
  - **F2** → fuerza el fin de la ronda actual: mata a todos los goblins vivos (sin loot, `Destroy` directo) y dispara el mismo evento que se dispara al limpiar la ronda de verdad, así `RoundManager` avanza a la siguiente ronda con su flujo normal (guarda `FurthestClearedRound`, aplica los stats de la nueva ronda, etc.).
- **`WaveManager.cs`**: se agregó `ForceCompleteWave()` — corta el spawneo, destruye a los goblins vivos y llama a `OnWaveCleared`. Es el mismo evento que ya escuchaba `RoundManager`, así que no hubo que tocar `RoundManager.cs` para nada.
- **Falta en el Editor:**
  1. Agregá el componente **Debug Keys** a cualquier GameObject de la escena (por ejemplo el mismo que tiene `RoundManager`/`WaveManager`, o uno nuevo vacío).
  2. Asignale el campo **Wave Manager** (arrastrá el GameObject que tiene el componente `WaveManager`).
  3. Listo — F1 suma monedas, F2 salta de ronda. Si querés otras teclas, cambialas en **Add Coins Key** / **Next Round Key**.

## 4.48 Botones Salir / Avanzar de Nivel + se quitó el tope de 10 rondas

- **Botones nuevos** (recortados de `ButtonsMap.png`, mismo estilo "con marco" que `Button_Shop.png`, mismo tamaño 14x14):
  - `Assets/4 GUI/2 Buttons/Button_Exit.png` — rojo (cuerpo rojo oscuro, marco/esquinas naranja).
  - `Assets/4 GUI/2 Buttons/Button_NextLevel.png` — verde (cuerpo verde oscuro, marco/esquinas verde brillante).
- **`Shop.cs`**:
  - `ExitGame()`: llama a `Application.Quit()`. **Ojo:** eso no hace nada dentro del Editor (es una limitación de Unity, no un bug) — por eso dentro del Editor en su lugar corta el modo Play, así se puede probar el botón igual sin hacer un build.
  - `BuyNextLevel()`: botón verde. **A diferencia de las demás mejoras, el precio NO usa una fórmula de crecimiento** — es una lista manual (`Next Level Costs`, array editable en el Inspector, ej. `[20, 50, 100, 200, 400]`) porque van a ser pocos niveles y con precios muy distintos entre sí. El nivel N cobra `Next Level Costs[N-1]`; si comprás más niveles de los que tiene la lista, se repite el último precio de la lista. **Por ahora es un placeholder:** como todavía no existen "niveles" de verdad más allá de las 10 rondas ya diseñadas, comprarlo simplemente recarga la escena (igual que la tecla R) — como `PlayerProgress`/`Currency`/`PlayerAmmo` son estáticos, se mantienen tus monedas y mejoras, así que en la práctica te regresa a la ronda 1 pero sin perder nada de lo comprado. Cuando diseñemos niveles de verdad, hay que cambiar el cuerpo de este método para que lleve al siguiente nivel real.
- **Se quitó el tope de 10 rondas** (`RoundManager.cs`): antes, al limpiar la ronda 10 se disparaba `OnRoomCleared` y el juego dejaba de avanzar. Ahora `HandleWaveCleared` siempre suma una ronda y sigue — si la ronda pedida no tiene configuración diseñada a mano (pasa de la 10), se reusa la configuración de la ronda 10 (la más difícil) para las rondas siguientes, en vez de cortar. `RoundEvent OnRoomCleared` se dejó declarado por si en el futuro quieren un "final" de verdad (por ejemplo un jefe), pero ya no se dispara solo. `RoundUI.cs` ya no muestra "Ronda X / 10", ahora solo "Ronda X" (el "/10" ya no tenía sentido sin tope).
- **Falta en el Editor:**
  1. Importa los dos PNG nuevos como Sprite igual que se hizo con `Button_Shop.png`: `Texture Type = Sprite (2D and UI)`, `Filter Mode = Point`, y en el **Sprite Editor** ponele Border `L2 R2 T2 B2` (igual que el de la tienda) para que escale bien en 9-slice.
  2. Arma los dos botones en el menú (`Image` con `Sprite = Button_Exit`/`Button_NextLevel`, `Image Type = Sliced`) con su texto encima (por ejemplo "SALIR" y "AVANZAR" o "SIGUIENTE NIVEL") — como siempre, el texto va aparte como `Text` hijo, no viene pintado en el PNG.
  3. En el `OnClick` del botón rojo, asigná `Shop.ExitGame()`. En el del verde, `Shop.BuyNextLevel()`.
  4. Opcional: agregale un `Text` chico debajo/al lado del botón verde para el costo, y asignalo a **Next Level Cost Text** en el `Shop`. Si querés mostrar cuántas veces lo compraste, hay otro campo **Next Level Level Text** que muestra "Nivel X".
  5. Ajustá la lista **Next Level Costs** en el Inspector: cada casilla (`Element 0`, `Element 1`, ...) es el precio de ese nivel — `Element 0` = precio del nivel 1, `Element 1` = precio del nivel 2, etc. Podés agregar o quitar casillas con el `+`/`-` de la lista para tener tantos niveles con precio propio como quieras.

## 4.49 Bug arreglado: el texto del botón "Avanzar de Nivel" decía "Nivel 1" en vez de "Desbloquear Nivel 2"

- **Causa:** `UpdateNextLevelTexts()` mostraba `Nivel {LevelPurchases + 1}`, pero ya arrancás en el nivel 1 sin comprar nada — la primera compra (que pasa `LevelPurchases` de 0 a 1) en realidad desbloquea el **nivel 2**, no el 1. Faltaba sumar uno más.
- **Arreglo:** ahora dice `Desbloquear Nivel {LevelPurchases + 2}` — con 0 compras dice "Desbloquear Nivel 2", con 1 compra "Desbloquear Nivel 3", etc.
- No hace falta tocar nada en el Editor, es lógica de código.

## 4.50 Monedas agrupadas en pilas (x5, x10, x20...) en vez de una por una

- **`Assets/Scripts/CoinStacker.cs`** (nuevo): reparte una cantidad total de monedas en pocas "pilas":
  - 5 o menos → sin agrupar, una pila de valor 1 por moneda (no hace falta agrupar algo tan chico).
  - Entre 6 y 10 → pilas de 5 y 1.
  - Más de 10 → pilas de 10, 5 y 1 — y **todos** los dieces que hagan falta se fusionan en una sola pila (ej. 95 monedas dan una pila de "x90" + una de "x5", no nueve pilas de "x10" sueltas). Así, aunque el loot sea gigante, nunca aparecen "muchísimas monedas" en el piso.
  - Ejemplo tal cual lo diste: 26 monedas → pila de 20 + pila de 5 + pila de 1 ✔.
  - **Ojo con tu primer ejemplo (17 → "3 de 5 y 2 de 1"):** con la regla de arriba, 17 ya cae en el caso "más de 10", así que usa dieces: da pila de 10 + pila de 5 + pila de 2 (3 pilas en vez de 5). Me pareció que esto encaja mejor con lo que pediste al final ("que no se vean muchísimas monedas") — si en realidad querías que el corte fuera en otro número (por ejemplo que los dieces recién entren después de 20, no de 10), dímelo y lo ajusto, es un solo número para cambiar.
- **`CoinPickup.cs`**: se agregó el campo `Value Label` (un `TextMesh`) — cuando `Setup(valor)` recibe algo mayor a 1, le pone el texto `"x{valor}"`; una moneda de valor 1 no muestra tag (no hace falta, no es un grupo).
- **`Assets/prefabs/CoinPickup.prefab`**: le agregué directo (sin que tuvieras que armarlo a mano) un hijo `ValueLabel` con un `TextMesh` — reusa la misma fuente que ya usa `DamageNumber` (los números de daño), para que se vea consistente. Ya quedó asignado al campo `Value Label` del `CoinPickup`.
- **`GoblinAI.cs`**: `HandleDied()` ahora calcula el total de monedas a soltar (como antes: `dropCount * coinValue`, con la bonificación de Suerte incluida) y en vez de instanciar una `CoinPickup` por unidad, usa `CoinStacker.Split(total)` e instancia una por cada pila resultante.
- **Falta en el Editor:**
  1. Dale Play y mata un par de goblins para ver cómo se ven las pilas y el tag "xN" sobre la moneda — como coloqué la posición/tamaño del `ValueLabel` a ojo (sin poder ver Unity), es muy probable que necesites reacomodarlo: abrí `Assets/prefabs/CoinPickup.prefab`, seleccioná el hijo **ValueLabel**, y ajustá su `Pos Y` (subirlo/bajarlo) y `Scale` (agrandarlo/achicarlo) hasta que quede bien sobre la moneda.
  2. Si el número de monedas por goblin (`Min Coin Drop` / `Max Coin Drop` en `GoblinAI`) casi nunca pasa de 10, vas a ver sobre todo pilas de "x5" y "x1" — subí esos valores (o la Suerte comprada) si querés ver más seguido las pilas de "x10"/"x20" en acción.

## 4.51 Tag de moneda más chico + F1 ahora suma 100 monedas

- **`Assets/prefabs/CoinPickup.prefab`**: el hijo `ValueLabel` (el tag "xN") se achicó — de escala `1.4` a `0.45` (combinado con la escala 0.5 del padre, queda bastante más chico, acorde a que la moneda es pequeña), y se bajó un poco su `Pos Y` (de 1.1 a 0.85) para que quede pegado a la moneda otra vez. **Como esto lo edité directo en el archivo del prefab (no es un default de código), no hace falta que toques nada en el Inspector** — ya va a salir chico la próxima vez que Unity recargue el proyecto. Si igual lo sentís grande o chico, es el mismo lugar: `CoinPickup.prefab` → hijo **ValueLabel** → `Scale`.
- **`DebugKeys.cs`**: `Coins Per Press` (tecla F1) pasó de 10 a 100 monedas por toque. **Este sí es un default de código** — como ya armaste el componente `Debug Keys` en la escena con el valor viejo (10) guardado, tenés que ir al Inspector y cambiar **Coins Per Press** a `100` a mano.

## 4.52 Pantalla de Game Over (estadísticas de la partida)

**Backlog ítem 1.** Va adentro del mismo panel de la tienda/menú (no una escena aparte), y solo aparece cuando morís (no si abrís la tienda voluntariamente a mitad de ronda).

**Sistema de estadísticas — `Assets/Scripts/RunStats.cs`** (nuevo, clase estática): lleva la cuenta de "este intento" (desde que revivís hasta la próxima muerte):
- `Coins Collected` — monedas recolectadas (no tu saldo actual, que baja al gastar en la tienda — esto es un contador que solo sube, cuánto **juntaste** en total).
- `Goblins Killed` — cuántos goblins mataste.
- Tiempo transcurrido desde que arrancó el intento (para "tiempo sobrevivido").
- Al morir, `CaptureDeathSnapshot()` congela una "foto" de todo esto (`Coins At Death`, `Goblins Killed At Death`, `Rounds Survived At Death`, `Survival Seconds At Death`) más la causa de muerte, para que la pantalla de Game Over siga mostrando los números correctos aunque sigas jugando después.
- `BeginAttempt()` (resetea los contadores) se llama al arrancar el juego y cada vez que confirmás seguir tras morir — así "este intento" siempre arranca en cero en cada vida nueva. `ResetAll()` (el reseteo total) se llama desde `Shop.StartOver()`, igual que `Currency`/`PlayerProgress`.

**Quién te mató y cómo — cambios en `Health.cs`:**
- Nuevo `Last Damage Source Name` (texto) — se actualiza cada vez que `TakeDamage(...)` recibe un tercer parámetro opcional con el nombre de la fuente. `GoblinAI.cs` ahora pasa `"Goblin"` en su ataque, `Spike.cs` pasa `"Trampa de Pinchos"`. `Arrow.cs`/`PlayerMelee.cs` (tus propios ataques a los goblins) no se tocaron, no hace falta para esto.
- **El caso difícil — morir por un centro de energía destruido:** cuando morís por el `Kill()` que dispara `EnergyCenterGuard` (no por daño directo tuyo), `Health.LastDamageSourceName` del JUGADOR nunca se actualiza (nadie te pegó a vos directamente). Por eso `EnergyCenterGuard.cs` ahora arma el mensaje completo (qué centro, y qué lo destruyó a ÉL) y se lo pasa a `PlayerDeathHandler` a través de `RunStats.PendingDeathCause` justo antes de matarte — `PlayerDeathHandler.HandleDied()` usa ese mensaje si existe; si no, arma uno genérico con `Last Damage Source Name` (murió por daño directo).
- Ejemplos de causa final: **"Goblin te dio el golpe final."** / **"Trampa de Pinchos te dio el golpe final."** / **"Destruyeron EnergyCenter (Goblin), y eso también te mató a vos."** (el nombre del centro es el nombre real del GameObject en tu escena — si le pusiste otro nombre como "Centro 1", va a aparecer así).

**`Assets/Scripts/GameOverStats.cs`** (nuevo): un componente con 5 campos de `Text` opcionales (`Coins Text`, `Rounds Text`, `Cause Text`, `Goblins Killed Text`, `Survival Time Text`) — `Refresh()` los llena desde `RunStats`. `Shop.OpenForRetry()` lo llama justo antes de mostrar la pantalla.

**Panel condicional:** `Shop.cs` tiene un campo nuevo `Game Over Panel` (GameObject) — se prende solo cuando `isRetryPending` es true (o sea, llegaste por morir), se apaga si abrís la tienda por tu cuenta. No hace falta que lo actives/desactives vos a mano, el código ya lo maneja.

**Sprites que ya tenés y quedan bien para esto** (no hizo falta crear nada nuevo):
| Estadística | Sprite sugerido |
|---|---|
| Monedas recolectadas | `Assets/Separately/Icon26_1_2.png` — la misma moneda dorada que ya usás en `CoinPickup`, la más apropiada de todas. |
| Rondas sobrevividas | `Assets/4 GUI/3 Icons/Icon_02.png` (banderita/pennant — "hasta dónde llegaste"). |
| Goblins eliminados | `Assets/4 GUI/3 Icons/Icon_22.png` (trofeo). |
| Cómo perdiste | **Ya no es un ícono fijo** — ver 4.53, ahora se llena solo con el sprite real de lo que te mató. |
| Tiempo sobrevivido | `Assets/4 GUI/3 Icons/Icon_04.png` (reloj — el mismo que ya usás en "Carga Flecha"/"Cooldown Daga"). |

No encontré un ícono de calavera en el kit (los 60 íconos de `3 Icons/` son genéricos de UI: corazones, rayo, trofeo, candado, etc., sin calavera ni espadas cruzadas de verdad) — la "X" de `Icon_30` es lo más parecido a un símbolo de "muerte" que hay sin inventar arte nuevo.

**Falta en el Editor:**
1. Dentro del mismo panel donde tenés "MENU" y "TIENDA DE HABILIDADES", agregá un tercer panel **GameOverPanel** (podés reusar `Window_Shop` como fondo para que combine, o tintarlo de un rojo oscuro en el `Color` del `Image` para que se note que es distinto — es solo cambiar el color, no hace falta un sprite nuevo).
2. Dentro, armá 5 filas (ícono + `Text`), una por estadística, usando la tabla de arriba:
   - Ícono `Image` a la izquierda + `Text` con el número/mensaje a la derecha, mismo patrón que ya usaste en los botones de la tienda.
   - Para "Cómo moriste", el texto puede ser más largo (una oración), dale más ancho a ese `Text` que a los demás.
3. Asigná los 5 `Text` al componente **Game Over Stats** (`Coins Text`, `Rounds Text`, `Cause Text`, `Goblins Killed Text`, `Survival Time Text`) — el que no uses, dejalo en None.
4. En el componente `Shop`, asigná **Game Over Stats** (el componente que armaste) y **Game Over Panel** (el GameObject del panel entero, para que se prenda/apague solo).
5. Probá: bajate la vida a mano con el botón de contexto de `Health` ("Test: Recibir 5 de daño") hasta morir, y confirmá que las 5 estadísticas aparecen bien. Probá también morir por un centro de energía destruido (bajale la vida a él en vez de a vos) para ver el mensaje distinto de causa.

## 4.53 Ajustes al panel de estadísticas: ícono en vez de frase + visible también sin haber perdido

Tres cambios sobre 4.52, a pedido tuyo:

**1. "Cómo perdiste" ahora es un ícono, no una frase.** En vez de armar un texto como "Goblin te dio el golpe final.", ahora se guarda y muestra directamente el **sprite real** del enemigo/trampa que dio el último golpe:
- `Health.cs`: nuevo `Last Damage Source Sprite` — igual que `Last Damage Source Name`, pero guarda el `Sprite` en vez del texto. `GoblinAI.cs` pasa `spriteRenderer.sprite` (el sprite que el goblin tiene puesto en ese instante — no un ícono fijo, es literalmente una foto de cómo se veía ese goblin en particular cuando te pegó), `Spike.cs` pasa el suyo también.
- El caso de morir por un centro de energía destruido funciona igual que antes pero con sprite: `EnergyCenterGuard.cs` toma `Last Damage Source Sprite` del centro que murió (o sea, el sprite de lo que destruyó a ESE centro) y se lo pasa a tu muerte.
- `GameOverStats.cs`: el campo `Cause Text` se reemplazó por **`Cause Image`** (un `Image` normal). Si no hay sprite registrado (caso raro), la imagen se desactiva sola en vez de mostrarse vacía/rota.

**2. El panel ya no se pone invisible — ahora se ve siempre que abrís el menú, no solo al morir.** Se sacó el `SetActive(isRetryPending)` que lo escondía. Como todavía no morir y estar vivo son dos situaciones distintas con números distintos, `GameOverStats.cs` ahora tiene **dos formas de refrescarse**:
- `RefreshLive(ronda actual)`: para cuando abrís el menú estando vivo (lo que hoy hace de "pausa") — muestra los números tal como van *hasta ahora* en este intento (monedas juntadas, goblins matados, ronda actual, tiempo transcurrido), y el ícono de "cómo perdiste" se apaga (todavía no perdiste, no hay nada que mostrar ahí).
- `RefreshDeathSnapshot()`: para cuando llegaste por haber muerto — muestra la foto congelada de ese momento (igual que antes).
- `Shop.Open()` elige sola cuál de las dos llamar según `isRetryPending`. Para saber la ronda actual en el modo "en vivo", `Shop.cs` necesitó de vuelta una referencia a **Round Manager** (se había sacado en 4.16 porque no hacía falta — ahora sí).

**3. Nombre sugerido del rótulo:** en el panel, donde tengas el texto fijo que dice "Cómo moriste" (el título de esa fila, no un campo que llena el código), cambialo a **"Cómo perdiste"** — es solo texto tuyo en la escena, no hace falta tocar nada de código para esto.

**Falta en el Editor:**
1. En el `Shop`, asigná el campo nuevo **Round Manager** (arrastrá el GameObject que tiene ese componente).
2. Donde tenías el `Text` de "Cause Text" en el `Game Over Stats`, ahora es un campo `Image` llamado **Cause Image** — reemplazá ese `Text` por un `Image` (o agregá uno nuevo) del tamaño de un ícono, y asignalo ahí. El `Text` viejo ya no se usa, podés borrarlo o dejarlo sin asignar.
3. Cambiá el rótulo de esa fila de "Cómo moriste" a "Cómo perdiste".
4. Ya no hace falta que el panel esté oculto por defecto — dejalo activo, el código ya lo maneja (se actualiza solo cada vez que abrís el menú, sea por pausa o por muerte).
5. Probá abriendo el menú en medio de una ronda (sin morir) — deberías ver los números subiendo en vivo (monedas, goblins matados, ronda actual, tiempo) y el ícono de "cómo perdiste" vacío/apagado. Después probá morir y confirmá que ahí sí aparece el sprite del goblin (o la trampa) que te dio el golpe final.

## 4.54 Flechas especiales: Fuego, Veneno, Explosiva

**Backlog ítem 6.** Tres tipos nuevos de flecha, cada uno desbloqueable en la tienda (compra única) y solo conseguible después por loot de goblins — no hay "comprar batch" para estas, a propósito.

**Nuevo `ArrowType.cs`** (enum: `Normal`, `Fuego`, `Veneno`, `Explosiva`).

**Desbloqueo — `Shop.cs`:** 3 botones nuevos, compra única (no escala de precio, no tiene nivel):
- `Buy Fire Arrow Unlock` — `Fire Arrow Unlock Cost` (100 por defecto).
- `Buy Poison Arrow Unlock` — `Poison Arrow Unlock Cost` (80).
- `Buy Explosive Arrow Unlock` — `Explosive Arrow Unlock Cost` (150).

Una vez comprado, el botón se deshabilita solo (`Button.interactable = false`) y el texto de precio cambia a "DESBLOQUEADO" — no hace falta lógica de "MAX", es simplemente sí/no. Guardado en `PlayerProgress.FireArrowUnlocked`/`PoisonArrowUnlocked`/`ExplosiveArrowUnlocked` (persiste con R, se borra con "Empezar de Nuevo").

**Loot — `GoblinAI.cs`:** nuevo `Special Arrow Drop Chance` (6% por defecto) — al morir, un goblin tira un roll **independiente por cada tipo desbloqueado** (si no lo desbloqueaste todavía, ni siquiera intenta tirarlo). Cuando toca, suelta exactamente 1 `ArrowPickup` de ese tipo. Es aparte del drop de flechas normales (que sigue igual que antes).

**Munición — sin capacidad máxima, separada de la normal:**
- `PlayerAmmo.cs`: `Fire Ammo`/`Poison Ammo`/`Explosive Ammo` (arrancan en 0, solo suben con loot) + `Equipped Type` (cuál tenés seleccionada ahora) — todo persiste con R igual que la munición normal, se borra con "Empezar de Nuevo".
- `PlayerAttack.cs`: ahora dispara la flecha del **tipo equipado** (`Equipped Type`), no siempre Normal — y descuenta de la pila correspondiente. Si la equipada llega a 0, no podés cargar el arco hasta cambiar de tipo (mismo comportamiento que quedarte sin flechas normales).
- Nuevo `SelectArrowType(int)` — pensado para un `Button.OnClick` (0=Normal, 1=Fuego, 2=Veneno, 3=Explosiva). Ignora el click si ese tipo todavía no está desbloqueado.
- Si recuperás una flecha del piso (caminando sobre una clavada, o el imán de una que dropeó un goblin), vuelve a la pila correcta según su tipo — ya no siempre suma a la normal.

**Qué hace cada una al pegarle a un goblin — `Arrow.cs`:**
- **Fuego** (`Fire Tick Damage`=1, cada `Fire Tick Interval`=0.5s, por `Fire Duration`=3s): daño en el tiempo + agrega el componente `BurningEffect` al goblin. Cada `Fire Spread Check Interval`=1s revisa goblins a `Fire Spread Radius`=1.3 de distancia que no estén ya prendidos y les contagia el fuego (mismos números, se re-dispara la cadena solo). Partículas naranjas en cada tick.
- **Veneno** (`Poison Tick Damage`=2, cada `Poison Tick Interval`=0.5s, por `Poison Duration`=4s): daño en el tiempo, sin contagio. `HitFeedback.cs` ahora detecta el nombre de fuente "Veneno" y hace el flash **verde** (`Poison Flash Color`) en vez del rojo normal.
- **Explosiva**: no pega daño directo al que golpea de lleno — en vez de eso hace `Physics2D.OverlapCircleAll` en `Explosion Radius`=1.5 alrededor del impacto y daña a **todos** los goblins ahí adentro (el que recibió el golpe directo ya queda incluido, así no se duplica el daño). Partículas amarillas/blancas en el impacto.
- Los efectos de fuego/explosión son partículas cuadradas generadas por código (`ArrowFx.cs`, mismo truco que el navajazo de `PlayerMelee`) — no dependen de sprites nuevos.
- Todos estos números viven en el mismo Prefab `Arrow` (una sola flecha reusada para los 4 tipos, no hace falta un prefab por tipo).

**Falta en el Editor:**
1. En el `Shop`, agregá los 3 botones de desbloqueo (mismo patrón de siempre: `Button` + `Text` de costo + `On Click()` → `Shop.BuyFireArrowUnlock` / `BuyPoisonArrowUnlock` / `BuyExplosiveArrowUnlock`), y asigná los campos correspondientes (`Fire/Poison/Explosive Arrow Cost Text` y `...Unlock Button`).
2. En el HUD, donde ya está el contador de flechas normales, agregá 3 filas más (ícono + número) para fuego/veneno/explosiva, y asignalas en `Player Attack` → `Fire/Poison/Explosive Ammo Text`.
3. Agregá 4 botones "equipar" (Normal/Fuego/Veneno/Explosiva) cerca de esa munición, cada uno con `On Click() → Player Attack.SelectArrowType` pasando el índice (0/1/2/3 respectivamente — el campo del evento va a pedir un `int`, escribilo ahí en el Inspector, no hace falta código).
4. (Opcional) por cada botón de equipar, un ícono/marco que se prenda solo cuando esté seleccionado — asignalo a `Normal/Fire/Poison/Explosive Selected Highlight` en `Player Attack`.
5. En `Arrow` (el Prefab, `Assets/prefabs/Arrow.prefab` o donde lo tengas), revisá los números nuevos (`Fire Tick Damage`, `Poison Duration`, `Explosion Radius`, etc.) — son solo un punto de partida, ajustalos a gusto.
6. En `HitFeedback.cs` del Goblin, revisá el nuevo campo **Poison Flash Color** (verde por defecto) si querés otro tono.
7. Probá: desbloqueá los 3 tipos en la tienda con las teclas de debug (F1 suma monedas), farmeá un rato hasta que algún goblin te tire una flecha especial, equipala, y probá cada efecto — el contagio de fuego se nota mejor con varios goblins juntos.

## 4.55 Cambio de plan: las flechas especiales se desbloquean con cofres, no en la tienda

Se revirtió todo lo de 4.54 relacionado a comprar el desbloqueo en la tienda (los 3 botones, los campos de costo) — **las flechas de fuego/veneno/explosiva ya no se compran, se consiguen abriendo cofres.** El resto de 4.54 (cómo funciona cada flecha al pegarle a un goblin, la munición separada por tipo, el selector de equipada) sigue igual sin cambios.

**Nuevo `Assets/Scripts/Chest.cs`:** cofre interactivo, mismo patrón que `Spike.cs` (animación por cuadros generada desde un array de sprites, sin depender de Animator).

- **Precio configurable** (`Cost`, 0 = gratis) — se cobra con `Currency.TrySpend`, así que si no te alcanza no pasa nada (mismo shake de cámara que la tienda).
- **Interacción:** al acercarte (`Interact Range`) aparece un texto flotante con el precio ("Abrir (20)" o "Abrir (gratis)"); presionando **E** (`Interact Key`, cambiable) lo abre.
- **Recompensa al azar** (mismo peso las 5, por ahora): Flecha de Fuego, Flecha de Veneno, Flecha Explosiva, Recargar flechas normales al máximo, o Monedas (rango `Coins Base Min`=10 a `Coins Per Round Multiplier`=10 × ronda actual — por ejemplo en la ronda 5 podés sacar entre 10 y 50).
  - Si te toca una flecha especial que **nunca desbloqueaste**, el cofre la desbloquea (`PlayerProgress.FireArrowUnlocked`/etc., igual que iba a hacer la tienda) y te da `Special Arrow First Time Amount`=10. Si ya la tenías desbloqueada, te da un empujón más chico, `Special Arrow Repeat Amount`=5 — así un cofre repetido no es un desperdicio total.
  - El mismo texto flotante muestra el resultado ("¡Flecha de Fuego desbloqueada! +10" / "+35 monedas") un par de segundos y después se apaga solo.
- Una vez abierto, el cofre queda así (`isOpened`) y no se puede volver a abrir — como todo lo demás en la escena, vuelve a estar cerrado si recargás (R, nueva ronda desde 0, etc.), mismo comportamiento que ya tienen los goblins/trampas.
- Pensado para poder sumar más tipos de recompensa después (por ejemplo los "poderes especiales" del backlog) sin tocar el resto del cofre — solo agregar un caso más en `GrantRandomReward()`.

**Falta en el Editor — pasos, en orden:**

1. **Cortar el spritesheet del cofre.** Usá `Assets/2 Dungeon Tileset/3 Animated objects/Chest2_D.png` (64x24, 4 cuadros de 16x24: cerrado → abriendo → abriendo → abierto). Seleccionalo → Inspector → **Sprite Mode: Multiple** → Apply → **Sprite Editor** → Slice → **Grid By Cell Size**, ancho 16 / alto 24 → Slice → Apply. Esto genera `Chest2_D_0` a `Chest2_D_3`.
2. **Armá el GameObject:**
   - Creá un GameObject nuevo, llamalo `Chest`.
   - **Add Component → Sprite Renderer**, sprite inicial `Chest2_D_0`.
   - **Add Component → Box Collider 2D** (ajustalo al tamaño del cofre; el script ya lo fuerza a Trigger solo, no hace falta tildarlo a mano).
   - **Add Component → Chest**.
   - En el campo **Frames**, tamaño 4, arrastrá `Chest2_D_0` a `Chest2_D_3` en orden.
3. **Texto flotante:** creá un hijo del `Chest` (GameObject vacío, `Add Component → 3D Text` — ojo, es "3D Text" del menú de Unity, no TextMeshPro, mismo que ya usamos en `DamageNumber`/las pilas de moneda), posicionalo arriba del cofre, y asignalo al campo **Prompt Label** del `Chest`.
4. **Ajustá `Cost`** a lo que quieras para ese cofre en particular (0 para uno gratis, o cualquier número — es por-cofre, no global).
5. Arrastralo a tu carpeta de Prefabs para guardarlo (por si querés poner varios cofres repitiendo el mismo Prefab).
6. **Reemplazá el tile decorativo:** en el Tilemap donde hoy tenés el cofre pintado solo como visual, borrá ese tile (Eraser) y poné el Prefab `Chest` en esa misma posición — mismo procedimiento que ya hiciste con los spikes en 4.17.
7. Repetí el paso 6 (arrastrar el mismo Prefab, no repetir todo el armado) por cada cofre que tengas puesto en el mapa.
8. Probá: acercate, confirmá que aparece "Abrir (20)" (o el precio que pusiste), presioná E, mirá la animación de apertura y el mensaje de recompensa.

## 4.56 Los cofres ahora tiran todo al piso (como un goblin al morir), y el mensaje de desbloqueo se movió a cuando agarrás la flecha

Dos cambios de diseño sobre 4.55:

**1. El cofre da varias cosas a la vez, tiradas al piso — no una sola al azar ni instantánea.** `Chest.cs` ya no llama directo a `PlayerAttack`/`Currency` — ahora instancia pickups reales (`CoinPickup`/`ArrowPickup`) en su posición, que salen "disparados" solos gracias al mismo efecto de scatter que ya tiene `PickupBase` (el mismo salto en arco que ya usan las monedas/flechas de los goblins). Cada vez que abrís un cofre, tira:
- **Monedas** (agrupadas en pilas con `CoinStacker`, mismo sistema que los goblins) — rango `Coins Base Min`=10 a `Coins Per Round Multiplier`=10 × ronda actual.
- **Flechas normales** — `Min/Max Normal Arrow Drop` (3 a 6), mismo patrón que sueltan los goblins.
- **Una flecha especial al azar** (Fuego/Veneno o Explosiva, elegida entre las 3 con la misma probabilidad) — `Special Arrow Chance` (100% por defecto, siempre sale una; bajalo si más adelante querés que a veces no toque).

**2. El mensaje "¡Flecha de Fuego desbloqueada!" ahora sale al RECOGER la flecha del piso, no al abrir el cofre.** Tiene más sentido: quien vea/lea el mensaje es porque ya la tiene en la mano.
- `ArrowPickup.cs`: ahora es dueño de toda la lógica de "primera vez" — al recoger una flecha especial, si nunca la habías conseguido, la desbloquea (`PlayerProgress.FireArrowUnlocked`/etc.) y te da `Special First Time Amount`=10; si ya la tenías, solo `Special Repeat Amount`=5, sin mensaje. Como esto vive en el pickup y no en el cofre, **también aplica solano a las flechas especiales que sueltan los goblins** (ver 4.54) — cualquier fuente te puede dar el primer desbloqueo ahora.
- El mensaje reusa el mismo Prefab `DamageNumber` (los números de daño flotantes) con un método nuevo, `DamageNumber.Setup(string, Color, float)` — mismo font/sorting ya probado, sin pelear de nuevo con el Inspector del Mesh Renderer.
- **Ojo:** para que los goblins puedan dropear una flecha especial, primero tiene que estar desbloqueada — y la única forma de desbloquearla es agarrando una del piso por primera vez (de un cofre, ya que son la única fuente que la tira sin pedir que ya esté desbloqueada). O sea: los cofres son la puerta de entrada, los goblins son un extra una vez que ya la abriste.

**Falta en el Editor (`Chest`):**
1. El componente `Chest` perdió el campo **Player Attack** (ya no lo necesita, ahora todo pasa por los pickups) y **Reward Message Duration** (ya no hay mensaje de recompensa en el cofre mismo) — si los tenías asignados, no pasa nada, simplemente desaparecieron del Inspector.
2. Asigná dos campos nuevos, obligatorios: **Coin Pickup Prefab** (arrastrá `Assets/prefabs/CoinPickup.prefab`) y **Arrow Pickup Prefab** (arrastrá `Assets/prefabs/ArrowPickup.prefab`).
3. Ajustá `Min/Max Normal Arrow Drop`, `Coins Base Min`/`Coins Per Round Multiplier` y `Special Arrow Chance` a gusto.
4. **No hace falta tocar nada en `ArrowPickup.prefab`** — el mensaje de desbloqueo ya quedó conectado solo al mismo `DamageNumber` que ya usás.
5. Probá: abrí un cofre y confirmá que salen varias cosas disparadas al piso (monedas + flechas + una especial) — recogé la especial y mirá que aparezca "¡Flecha de X desbloqueada!" flotando. Abrí otro cofre y agarrá otra del mismo tipo — esta vez no debería salir el mensaje, solo sumar munición.

## 4.57 Resumen de lo que dropeó el cofre (texto chico al lado, se desvanece solo)

`Chest.cs`: al abrir el cofre, el mismo texto flotante que mostraba "Abrir (20)" ahora muestra una lista de lo que tiró, por ejemplo:

```
+5 flechas
+35 monedas
+flecha explosiva
```

(Solo lista las líneas que corresponden — si no salió flecha especial esa vez, no aparece esa línea.) Se queda **`Summary Duration`**=2 segundos fijo y después se desvanece solo en **`Summary Fade Duration`**=0.35s (baja el alpha del texto a 0, no es un corte seco) — mismo `TextMesh` de siempre, no hace falta ningún objeto nuevo.

**No hace falta nada en el Editor** — reusa el mismo `Prompt Label` que ya tenías asignado.

## 4.58 Selector de flecha equipada: 1 sola barra compartida, filas que aparecen solas al desbloquear

Rediseño completo del HUD de munición, como lo pediste:

- **Al arrancar, no se ve nada de esto** — solo la barra de flechas normales de siempre. Nada de "0 flechas de veneno" ni íconos de tipos que no tenés.
- **Apenas desbloqueás la primera especial** (abriendo un cofre, ver 4.55-4.57), aparecen automáticamente **2 filas**: la de **Flecha Normal** + la del tipo que acabás de desbloquear. Si más adelante desbloqueás otra, aparece una fila más — nunca hay que tocar nada a mano, `PlayerAttack` chequea esto solo en cada frame (`UpdateArrowRowsVisibility`, cuatro chequeos de bool, no pesa nada).
- **Cada fila = ícono + número chico** con la cantidad de ese tipo (`Normal/Fire/Poison/Explosive Ammo Text`).
- **Clickear una fila la equipa** (`PlayerAttack.SelectArrowType(index)`, ya existía) y prende su resaltado (`...Selected Highlight`, ya existía).
- **La barra de munición de siempre ("Ammo: X / Y") ahora es UNA SOLA y compartida** — deja de mostrar siempre la normal, muestra el tipo que tengas **equipado**:
  - Con Normal equipada: se ve igual que siempre, "Ammo: 12 / 20" (con tope).
  - Con una especial equipada: `SimpleStatBar.cs` tiene un modo nuevo, `SetUncapped()` — la barra se ve llena mientras tengas al menos 1, vacía en 0, y el texto muestra solo el número ("Ammo: 7") sin "/ tope", porque las especiales no tienen capacidad máxima de verdad.

**Íconos** — encontré los 3 que marcaste en `Assets/Big_icons_for_Shop/Down_cell.png` y los recorté como sprites individuales (32x32), ya guardados en el proyecto:
| Tipo | Archivo |
|---|---|
| Fuego | `Assets/Big_icons_for_Shop/Icon_ArrowFuego.png` (llamas) |
| Veneno | `Assets/Big_icons_for_Shop/Icon_ArrowVeneno.png` (enredadera) |
| Explosiva | `Assets/Big_icons_for_Shop/Icon_ArrowExplosiva.png` (rayo/chispas — fue el más parecido a "explosión" del set, dime si preferís buscar otro) |
| Normal | No recorté nada nuevo — te recomiendo reusar `Assets/4 GUI/3 Icons/Icon_23.png` (la flecha que ya usás en "Daño Distancia" de la tienda), para que se vea consistente con el resto. |

**Falta en el Editor:**
1. Importá los 3 PNG nuevos como Sprite normal (`Sprite (2D and UI)`, Filter Point si querés que se vea nítido y no borroso — son 32x32, bastante más grandes que los íconos chicos de 16x16 del kit de GUI, así que a lo mejor no hace falta Point, probalo con y sin).
2. Armá **4 filas** (una por tipo) en el HUD, cerca de donde ya tenés la barra de munición — cada fila: `Image` (el ícono) + `Text` chico (el número) + `Button` (toda la fila, o un botón invisible encima) con `On Click() → Player Attack.SelectArrowType` y el índice correspondiente (Normal=0, Fuego=1, Veneno=2, Explosiva=3).
3. En el componente `Player Attack`, asigná por cada fila:
   - El GameObject contenedor completo → **Normal/Fire/Poison/Explosive Arrow Row**.
   - El `Text` del número → **Normal/Fire/Poison/Explosive Ammo Text**.
   - (Opcional) un ícono/marco de "seleccionado" → **Normal/Fire/Poison/Explosive Selected Highlight**.
4. **Dejá las 4 filas activas en la escena** (no las desactives a mano) — el código las prende/apaga solo según lo que tengas desbloqueado. Si las dejás desactivadas de entrada en el Editor y el código nunca las activa porque ya estaban en `false` de por sí... no, tranquilo, `SetActive(true/false)` fuerza el estado sin importar cómo empezó, así que da igual cómo las dejes en el Editor.
5. Probá: sin ninguna flecha especial desbloqueada, no debería verse ninguna fila. Abrí un cofre, recogé una especial, y confirmá que aparecen 2 filas (Normal + esa). Clickeá la especial y mirá que la barra de munición cambie a mostrar su cantidad sin "/ tope".

## 4.59 4ta flecha especial: Rayo (se propaga, perdiendo daño en cada salto)

Mismo patrón que las otras 3 (desbloqueo por cofre/loot, sin capacidad máxima, ver 4.54-4.58) — `ArrowType` ahora tiene un quinto valor, **`Rayo = 4`** (por eso el botón de equipar va con índice **4** en el `On Click()`, como ya sospechabas).

**Qué hace (`Arrow.cs → ApplyLightning`):** le pega al primer goblin, y desde ahí salta solo al goblin vivo más cercano (dentro de `Lightning Chain Radius`=2.2) que el rayo todavía no haya tocado, perdiendo `Lightning Damage Falloff`=2 de daño en cada salto. Se corta solo cuando pasa cualquiera de estas tres cosas:
- El daño llega a 0 (se "gastó" el rayo).
- No hay otro goblin sin tocar dentro del radio (se quedó sin a quién saltar).
- Se pasa de `Lightning Max Chains`=8 saltos (tope de seguridad, para que nunca quede en un loop raro).

Cada salto larga una ráfaga de partículas celestes (`ArrowFx`, mismo sistema que fuego/explosión) en la posición de cada goblin golpeado, así se ve el camino que fue tomando el rayo.

**Igual que las otras 3:** también puede salir de los cofres (`Chest.SpecialTypes` ahora tiene 4 tipos) y de los goblins una vez desbloqueada (`GoblinAI` ya la tira con la misma chance que las demás). `PlayerProgress.LightningArrowUnlocked` / `PlayerAmmo.LightningAmmo` siguen el mismo esquema de siempre.

**Falta en el Editor:** exactamente los mismos pasos de la fila #4 que ya hiciste para las otras 3 (ver 4.58) — en `Player Attack`, asigná **Lightning Arrow Row**, **Lightning Ammo Text**, y (opcional) **Lightning Selected Highlight**. En el botón de equipar de Rayo que ya armaste, confirmá que el índice del `On Click()` sea `4`. No hace falta ícono nuevo si ya le pusiste uno en el UI, como dijiste.

## 4.60 Rayo de verdad (línea quebrada) + más partículas en fuego/veneno/rayo

**El problema real del rayo:** no era que faltaran partículas, era que **nunca se dibujaba el rayo en sí** — solo ráfagas de partículas sueltas en cada goblin, así que no se leía como "un rayo saltando de uno a otro" (como en la referencia que mandaste). Arreglado:

- **`Assets/Scripts/LightningBoltFx.cs`** (nuevo): dibuja una **línea quebrada de verdad** (zigzag, con un halo ancho/tenue por fuera y un núcleo brillante por dentro, dos `LineRenderer` generados por código) que conecta **en orden** a todos los goblins que encadenó el rayo — no puntos sueltos, una línea continua entre el 1º y 2º, el 2º y 3º, etc. Aparece con un par de parpadeos rápidos y se apaga sola en `Lightning Bolt Lifetime`=0.25s — pensado para leerse como un chispazo instantáneo, no una luz que se queda prendida.
- `Arrow.cs → ApplyLightning` ahora guarda el camino (`path`, la lista de posiciones en el orden que fue saltando) y al final llama a `LightningBoltFx.Draw(...)`.
- Nuevos campos en `Arrow` para ajustar el look: `Lightning Core Color` (el brillo blanco/celeste del centro), `Lightning Glow Color` (el halo azul de afuera, con menos alpha), `Lightning Jitter` (qué tan "temblorosa"/quebrada se ve la línea — más alto, más zigzag), `Lightning Segments Per Hop` (cuántos quiebres tiene cada tramo entre dos goblins).

**Más partículas, como pediste:**
- Fuego: de 10 a **18** en el golpe inicial, de 3 a **8** por tick de `BurningEffect`.
- Veneno: **antes no tenía ninguna** — ahora tira 16 partículas verdes en el golpe inicial y 6 más en cada tick de `PoisonEffect` (mismo color configurable, `Poison Particle Color`).
- Rayo: de 6 a **10** por goblin encadenado (además de la línea nueva).

**Falta en el Editor:** nada nuevo que armar — son todos ajustes de números y un efecto que se genera solo por código, igual que el resto de las partículas de este proyecto. Si el rayo se ve muy tembloroso o muy recto, jugá con `Lightning Jitter` (0.18 por defecto); si dura muy poco o mucho, con `Lightning Bolt Lifetime` (0.25s).

## 4.61 Fuego más lento y random (1-3), y las 4 especiales pegan más fuerte en rondas altas

**Fuego:** `BurningEffect.cs` pasó de un daño fijo por tick a un rango — `Fire Tick Damage Min`=1 / `Fire Tick Damage Max`=3 (tira un `Random.Range` cada vez, como pediste), y `Fire Tick Interval` subió de 0.5s a **0.9s** (más lento entre tick y tick). Como el campo viejo se llamaba `Fire Tick Damage` (uno solo) y ahora son dos campos nuevos, no hay ningún valor viejo que pisar — van a aparecer ya con los defaults de arriba.

**Multiplicador de daño por ronda (las 4 especiales, no la normal):** `Arrow.cs` ahora busca solo el `Round Manager` de la escena (autocompletado, como el resto de los scripts de este proyecto) y calcula un multiplicador: **1.0 en la ronda 1, +`Special Damage Per Round Bonus`=10% por cada ronda de más** (ronda 5 = x1.4, ronda 10 = x1.9). Se aplica a:
- El golpe directo de fuego y veneno, y al daño de sus ticks.
- El daño de la explosión completa.
- El daño INICIAL del rayo (el `Lightning Damage Falloff` de cada salto se resta aparte, sin multiplicar — así el rayo no se vuelve infinito de fuerte en rondas altas, solo pega más fuerte de entrada).

**Falta en el Editor:** nada obligatorio — el `Round Manager` se autocompleta solo. Si por algún motivo tenés más de un `RoundManager` en la escena (no debería), asignalo a mano en el campo **Round Manager** del Prefab `Arrow`. Ajustá `Special Damage Per Round Bonus` (10% por defecto) si lo sentís muy fuerte o muy flojo en rondas avanzadas.

## 4.62 Flecha explosiva más potente: más radio, más partículas volando lejos, y empujón fuerte

`Arrow.cs`:
- **`Explosion Radius`**: 1.5 → **2.2** (el área de daño real, no solo lo visual).
- **Partículas**: de 16 a **26**, y ahora salen disparadas hasta `Explosion Radius × 0.65` de distancia (antes un valor fijo de 0.6 sin relación con el radio real) — así si en el futuro subís el radio, las partículas automáticamente vuelan más lejos también, sin tener que ajustar dos números por separado.
- **Empujón (nuevo):** cada goblin adentro de la explosión ahora sale disparado hacia afuera desde el punto de impacto, con `Explosion Knockback Force`=14 (bastante más fuerte que el empujoncito normal de un golpe cualquiera) y `Explosion Knockback Duration`=0.3s. El empuje es más fuerte cuanto **más cerca** estaba el goblin del centro (con un piso de 35% de fuerza incluso en el borde del radio, para que no se sienta "nada" justo en el límite).

**Falta en el Editor:** el `Explosion Radius` es un campo que ya existía con el valor viejo (1.5) guardado en el Prefab `Arrow` — como siempre, hay que subirlo a mano a **2.2** (o el número que prefieras) para que se note. Los dos campos de knockback son nuevos, van a aparecer ya con sus defaults.

## 4.63 Explosiva: el doble de daño y un poco más de radio

`Arrow.cs`:
- **`Explosion Damage Multiplier`** (nuevo, 2.0 por defecto): el daño de la explosión ahora es el daño normal de la flecha (según carga y ronda) **multiplicado x2** — antes pegaba lo mismo que una flecha común, ahora pega el doble.
- **`Explosion Radius`**: 2.2 → **2.6** (un poco más de alcance, como pediste). Las partículas siguen atadas a este número (vuelan hasta `Explosion Radius × 0.65`), así que también se ven un poco más lejos automáticamente.

**Falta en el Editor:** `Explosion Radius` ya tenía el valor viejo (2.2) guardado en el Prefab `Arrow` — subilo a mano a **2.6**. `Explosion Damage Multiplier` es un campo nuevo, va a aparecer directo en 2.0.

## 4.64 El rayo ahora viaja de verdad (antes aparecía completo de golpe)

**El problema real:** todo el rayo (los `n` saltos, el daño, y el dibujo completo de la línea) pasaba en el mismo instante — por eso, por más que la línea después se dibujara bien, no se **veía viajar**, aparecía ya completa y solo quedaba un parpadeo corto antes de apagarse.

**Arreglo — rediseño completo de `LightningBoltFx.cs` + `Arrow.ApplyLightning`:**
- `Arrow.cs` ahora solo arma la **lista de saltos** (a quién le toca y cuánto daño, sin aplicarlo todavía).
- Un nuevo componente, `LightningChainRunner`, corre una coroutine que va **salto por salto, en vivo**: dibuja el tramo de línea hasta el siguiente goblin, recién ahí le aplica el daño (con una ráfaga de partículas en el momento exacto que "llega"), espera `Lightning Hop Delay`=0.18s, y pasa al siguiente. Así podés seguir con la vista cómo la línea va creciendo y saltando de goblin en goblin, como en la referencia que mandaste.
- Terminados todos los saltos, se queda un instante más visible (0.15s) y recién ahí se apaga con un fundido de 0.25s.
- **Se sacó el campo `Lightning Bolt Lifetime`** (ya no tiene sentido, el tiempo total ahora depende de cuántos saltos haya × `Lightning Hop Delay`, no de un número fijo) — en su lugar está el nuevo **`Lightning Hop Delay`**, que es el que controla qué tan rápido/lento se ve viajar el rayo. Subilo si lo querés ver todavía más lento, bajalo para que sea más rápido.

**Falta en el Editor:** el campo `Lightning Bolt Lifetime` va a desaparecer del Inspector del Prefab `Arrow` (ya no existe) y va a aparecer uno nuevo, `Lightning Hop Delay` (0.18s por defecto) — no hace falta tocarlo, pero ahí está si lo querés ajustar.

## 4.65 Rayo: más alcance entre saltos, y pierde menos daño en cada uno

`Arrow.cs`:
- **`Lightning Chain Radius`**: 2.2 → **3.5** (salta a goblins más lejos).
- **`Lightning Damage Falloff`**: 2 → **1** (pierde la mitad de daño por salto que antes — llega más lejos en la cadena antes de apagarse).

**Falta en el Editor:** los dos ya tenían valores viejos guardados en el Prefab `Arrow` — súbelos/bájalos a mano a los de arriba.

## 4.66 Fuego: contagio instantáneo tipo molotov + mucho más fuego visual

**Contagio instantáneo (`BurningEffect.cs`):** antes, aunque hubiera un goblin justo al lado del que recibió el flechazo, tenía que esperar hasta 1 segundo (`Spread Check Interval`) para prenderse. Ahora, apenas un goblin se prende (ya sea por la flecha directa o por contagio de otro), revisa **al toque** quién tiene cerca y los prende a todos en el mismo instante — y como cada uno de esos también revisa sus propios vecinos al toque, un grupo entero de goblins juntos se prende todo junto, como una molotov, no de a uno por segundo. El chequeo periódico de siempre (`Spread Check Interval`) se mantiene además, por si alguien se acerca caminando después.

**Más radio:** `Fire Spread Radius` (en `Arrow.cs`) de 1.3 a **2.0**.

**Mucho más fuego visual, sin tocar el daño:** pediste específicamente que se sienta que el goblin está en llamas aunque no reciba más daño — así que:
- El estallido de partículas del golpe inicial subió de 18 a **28** (`Arrow.cs`).
- El de cada tick de daño subió de 8 a **14** (`BurningEffect.cs`).
- **Nuevo:** un tercer emisor de partículas, puramente visual, **sin relación con el daño** — dispara `Ambient Particle Count`=4 partículas chicas cada `Ambient Particle Interval`=0.12s (bastante más seguido que el tick de daño de 0.9s), para que el goblin se vea envuelto en llamas todo el tiempo que esté ardiendo, no solo en el instante exacto del tick.

**Falta en el Editor:** `Fire Spread Radius` (en el Prefab `Arrow`) ya tenía 1.3 guardado — subilo a mano a **2.0**. Los campos de `Ambient Particle...` son nuevos en `BurningEffect` — pero como `BurningEffect` se agrega **por código** (no es un componente que armes vos en un GameObject de la escena), no hay nada que buscar ni asignar ahí, ya vienen con sus defaults.

## 4.67 Veneno: mismo tratamiento que el fuego (más partículas + ambiente) + daño más lento y más fuerte

**Daño más lento pero más fuerte, nivelado (`Arrow.cs`):**
- `Poison Tick Damage`: 2 → **4**.
- `Poison Tick Interval`: 0.5s → **1s** (la mitad de seguido).
- Con la duración igual (4s), antes eran ~8 golpes de 2 (16 de daño total); ahora son ~4 golpes de 4 (16 de daño total) — mismo total, pero cada golpe pega el doble y se siente bastante más lento/pesado en vez de un cosquilleo constante.

**Más partículas, mismo criterio que el fuego (`PoisonEffect.cs` + `Arrow.cs`):**
- Estallido inicial: 16 → **28** partículas.
- Cada tick de daño: 6 → **14** partículas.
- **Nuevo:** emisor ambiente puramente visual (no hace daño extra) — `Ambient Particle Count`=3 partículas chicas cada `Ambient Particle Interval`=0.14s, para que se note que el goblin sigue envenenado todo el tiempo, no solo en el instante del tick.

**Falta en el Editor:** `Poison Tick Damage` (2) y `Poison Tick Interval` (0.5) ya tenían valores viejos guardados en el Prefab `Arrow` — subilos/bajalos a mano a **4** y **1**. Los campos de `Ambient Particle...` viven en `PoisonEffect`, que se agrega por código (no es un componente que armes en la escena), así que no hay nada que buscar ahí.

## 4.68 Flecha de veneno: más probabilidad de drop (compensa que es más débil que las otras 3)

`GoblinAI.cs`: nuevo `Poison Drop Chance Bonus Multiplier` (1.5 por defecto) — el veneno ahora sale un 50% más seguido que fuego/explosiva/rayo (que siguen compartiendo `Special Arrow Drop Chance Multiplier` entre sí, sin cambios). Fórmula: `chance veneno = chance especial normal × 1.5`.

**Falta en el Editor:** nada, es un campo nuevo, ya viene con el 1.5 puesto.

## 4.70 Aviso de habilidad desbloqueada — grande y centrado, + indicador en el HUD

**Por qué se veía mal:** el mensaje de desbloqueo de habilidades reusaba el mismo `DamageNumber` (TextMesh en el mundo) que las flechas especiales — chico, flotando sobre el personaje, y peleando por sorting con lo que hubiera alrededor (por eso salía "por debajo" de otros textos). Para las flechas eso funciona bien (son mensajes secundarios, cerquita de donde recogiste algo), pero para una habilidad pasiva (algo importante, permanente) pediste que se sienta como un aviso de verdad.

**Arreglo — `Assets/Scripts/AbilityUnlockBanner.cs`** (nuevo): un mensaje de **UI de pantalla** (no del mundo), pensado para vivir centrado y grande en el Canvas — siempre se dibuja por encima de todo (es UI, no compite por sorting con nada del mundo). `AbilityPickup.cs` ya no usa `DamageNumber` para esto — llama a `AbilityUnlockBanner.Show(mensaje)`, y como se autocompleta solo (`FindObjectOfType`), no hace falta asignarlo a mano en cada `AbilityPickup` que tengas.

**Indicador en el HUD (`PlayerMelee.cs`):** nuevo campo `Auto Dagger Hud Row` — mismo criterio que las filas de flechas (`PlayerAttack.cs`): se prende solo apenas `PlayerProgress.AutoDaggerUnlocked` es verdadero, sin que hagas nada. A diferencia de las flechas, esta fila **no necesita botón ni resaltado de "seleccionado"** — es pasiva, siempre está activa sola, no hay nada que elegir. Solo un ícono que aparece cuando la tenés.

**Falta en el Editor:**
1. **Armar el banner grande:** en tu Canvas, creá un `Text` nuevo, grande (tipo 36-48 de tamaño de fuente), **anclado al centro de la pantalla**, con la fuente `TinyFontCraftpixPixel` como el resto de la UI. Dejalo con el texto vacío y el alpha en 0 (transparente) para empezar — el script lo maneja solo.
2. Creá un GameObject vacío (o usá el mismo `Text`), agregale **Add Component → Ability Unlock Banner**, y asignale ese `Text` al campo **Label**.
3. No hace falta asignar este banner en ningún otro lado — `AbilityPickup` lo encuentra solo (`FindObjectOfType`) la primera vez que se necesita.
4. **Fila del HUD:** al lado de las filas de flechas (Normal/Fuego/Veneno/etc.), agregá una fila más con el ícono de la daga (el mismo `Icon_07`/`Icon_30` que ya usaste en el `AbilityPickup`) — sin número, sin botón. Asigná el GameObject contenedor de esa fila al campo **Auto Dagger Hud Row** del `Player Melee`.
5. Dejala activa o inactiva en el Editor, da igual — el código la prende/apaga solo.
6. Probá: agarrá una `AbilityPickup` y confirmá que ahora el aviso sale grande, centrado, y que la fila del HUD aparece sola.

## 4.71 Segunda habilidad pasiva: Boomerang Mágico

Mismo criterio que la Daga Automática: una vez desbloqueada, se lanza **sola**, sin que el jugador haga nada.

**La habilidad (`Assets/Scripts/BoomerangAbility.cs`, nuevo, va en el Player):** cada `Throw Cooldown`=4s (si `PlayerProgress.BoomerangUnlocked` es true), lanza un boomerang de verdad — cualquier goblin que toque en el camino recibe daño (`Min/Max Damage` 2-4), **una sola vez por lanzamiento**. El sprite gira sobre sí mismo mientras vuela.

**Historia de la trayectoria (se rehizo 3 veces hasta quedar bien — dejo el resumen final, no vale la pena leer las versiones intermedias):**
1. Primera versión: radio constante orbitando — se sentía "una bola mágica dando vueltas", no un lanzamiento.
2. Segunda versión: ida (ease-out hacia el goblin más cercano) + vuelta (smoothstep de regreso, siguiendo al jugador EN VIVO) + una 3ra fase de "salida" que seguía de largo al llegar a vos. Se descartó por dos problemas de fondo: (a) como la vuelta usaba un smoothstep que frena del todo justo al llegar, la velocidad real en ese punto era casi cero, así que calcular "hacia dónde seguir de largo" a partir de ahí daba direcciones sin sentido (tirado a 30°, salía a 120°); y (b) como la "vuelta" recalculaba el centro cada frame contra `transform.position` (la posición del jugador en vivo), moverte mientras volaba distorsionaba toda la curva y también lo mandaba para cualquier lado.
3. **Intento 3 (2026-09-04), sin curva de vuelta real:** se probó sacar la fase de "vuelta" del todo — un lanzamiento de una sola pasada, curvando con velocidad constante desde el origen fijo, sin nunca acercarse de nuevo. Resolvía el bug de dirección, pero el usuario notó que así **ya no se sentía como un boomerang** — se perdía el efecto de "vuelve hacia el jugador" que le da su identidad.
4. **Intento 4 (2026-09-04), la vuelta real pero con radio cruzando a negativo:** origen fijo + radio bajando a velocidad constante desde +Max Radius, pasando por 0 y siguiendo en negativo. Volvía la sensación de boomerang, pero el ángulo seguía usando **grados por segundo** (`Curve Degrees Per Second`) — o sea, acumulativo por tiempo. Con la fase de salida durando lo suyo, el ángulo se pasaba de rosca y el resultado eran **dos vueltas** antes de irse.
5. **Versión final (2026-09-04) — la clave: barrido TOTAL fijo, no grados por segundo.** El error de fondo que se venía arrastrando en todos los intentos era usar una velocidad angular (°/s): el giro total dependía de cuánto durara el vuelo, así que cualquier cambio de velocidad o distancia cambiaba la forma de la curva, y de más se convertía en vueltas de sobra. Ahora el barrido es un **número fijo repartido sobre el progreso normalizado** del vuelo (u de 0 a 1), así que la trayectoria es **siempre la misma**, pase lo que pase con las velocidades:
   - El origen y el ángulo base se fijan **una sola vez** al lanzarlo — la rutina nunca vuelve a leer `transform.position`, así que moverte mientras vuela no distorsiona nada. "Vuelve" hacia donde estabas parado AL LANZARLO.
   - **Fase 1 (ida y vuelta completas, un solo tramo):** `radio(u) = Max Radius × sin(π·u)` — vale 0 al salir de tu mano, llega al máximo (`Max Radius`=3.5) a mitad de camino, y vuelve a 0 justo cuando te cruza. Una sola ida y una sola vuelta, garantizado por la forma del seno. `ángulo(u) = base + Sweep Degrees × u`, con `Sweep Degrees`=55° **en total** — eso le da la forma de gancho alargado y angosto de un boomerang de verdad (valores más altos lo abren en una vuelta más redonda; nunca da más de una vuelta sea cual sea el valor). Todo en `Loop Duration`=1.1s.
   - **Fase 2 (salida):** la dirección se saca de la **derivada exacta** de la curva en u=1 (como ahí el radio es 0, la velocidad apunta justo en contra del ángulo final) — no de muestrear posiciones, que es lo que fallaba antes. Sigue derecho a `Exit Speed`=10 por `Exit Distance`=12 y se destruye. El `Exit Speed` por defecto está elegido para coincidir con la velocidad real que traía al cruzarte (`Max Radius × π / Loop Duration` ≈ 10), así que el cruce no se ve como un cambio brusco de ritmo.
   - Resultado: sale, se abre en gancho, vuelve hacia donde lo tiraste, te cruza sin frenar, y se pierde de pantalla. Una sola ida y vuelta, siempre igual.
   - Sigue pegando una sola vez por goblin en todo el trayecto (ida + vuelta + salida juntas), con la misma estela de partículas amarillas y el mismo giro visual del sprite (`Boomerang Spin Degrees Per Second`=480) de antes.

**Multiplicador de daño (no depende de la ronda):** depende de cuántas veces compraste **"Daño Distancia"** en la tienda (`PlayerProgress.DamagePurchases`). Fórmula: `x1 + compras × Damage Per Ranged Level Bonus` (0.5 por defecto) — sin ninguna compra, x1 (nada gratis); con 1 compra, x1.5; con 2, x2; hasta un máximo teórico de x6 con las 10 compras posibles de esa mejora. Así el boomerang mejora junto con la misma inversión que ya hacés en el arco.

**Cooldown también mejora con la tienda:** cada nivel comprado de **"Carga Flecha"** (`PlayerProgress.ChargeSpeedPurchases` — la misma mejora que ya acelera la carga del arco) acorta el `Throw Cooldown`. Fórmula: `cooldown = Throw Cooldown / (1 + compras × Cooldown Reduction Per Charge Level)` (0.1 por defecto) — nunca llega a 0, sin ninguna compra tarda los 4s de siempre, con las 10 compras posibles el divisor llega a 2 (cooldown de 2s, la mitad). Así "Carga Flecha" ahora sirve para dos cosas a la vez: cargas el arco más rápido Y el boomerang sale más seguido.

**Reutiliza toda la infraestructura de la Daga Automática** (mismo patrón, generalizado):
- `PassiveAbilityType` ahora tiene un segundo valor, **`Boomerang`**.
- `AbilityPickup.cs` ya sabe desbloquear cualquiera de las dos (`PlayerProgress.BoomerangUnlocked`), y ahora además puede mostrar un **sprite distinto según el tipo** (`Daga Automatica Sprite` / `Boomerang Sprite`, ambos opcionales) para que el item en el piso se vea distinto según cuál sea.
- `Chest.cs` ya puede soltar cualquiera de las dos al azar (misma `Ability Drop Chance` de antes, ahora reparte entre 2 en vez de 1).
- Mismo aviso grande centrado en pantalla (`AbilityUnlockBanner`, ya armado, no hay que tocar nada ahí) y mismo patrón de fila de HUD sin selección.

**Sobre el sprite:** no hay un boomerang de verdad en tus assets — usé el ícono de **luna creciente** de `Assets/Big_icons_for_Shop/Icon_Boomerang.png` (celeste, forma curva) como reemplazo — calza razonable con "mágico" pero no es un boomerang literal. Avisame si querés que busque otra opción o lo armamos por código (un sprite generado, como las partículas).

**Falta en el Editor:**
1. En el **Player**, ya debería estar el componente **Boomerang Ability** de antes — todos los campos de los intentos pasados (`Flight Duration`, `Outbound Fraction`, `Outbound Duration`, `Curve Degrees`, `Curve Degrees Per Second`, `Return Speed`, `Exit Travel Distance`, `Launch Speed`, `Launch Ramp Duration`, `Exit Speed Ramp Duration`, `Max Lifetime`) ya no existen. Los campos actuales son: `Aim Search Radius`, `Max Radius`, `Loop Duration`, `Sweep Degrees`, `Exit Speed`, `Exit Distance` — todos con sus defaults ya puestos, no hay nada que migrar a mano. Los dos que vale la pena tocar si querés ajustar el "feeling": **`Sweep Degrees`** (55 = gancho angosto tipo boomerang real; subilo para una vuelta más abierta y redonda) y **`Loop Duration`** (1.1s = cuánto tarda la ida y vuelta completa).
2. En el campo **Boomerang Sprite**, arrastrá el sprite que quieras usar (por ahora hay una estrella de 8 puntas puesta, `Icon3_1_2.png`).
3. Armá una fila más en el HUD (igual que la de la Daga Automática) con ese mismo ícono, sin número ni botón, y asigná su contenedor a **Boomerang Hud Row**.
4. (Opcional pero recomendado) En el Prefab `AbilityPickup`, asigná **Daga Automatica Sprite** y **Boomerang Sprite** — así cuando un cofre suelte una u otra, se ve el ícono correcto tirado en el piso en vez de siempre el mismo.
5. Probá: abrí cofres hasta que te toque el boomerang, agarralo, y confirmá que cada ~4s sale disparado hacia el goblin más cercano, curva solo, y se pierde de la pantalla sin volver — y que moverte mientras vuela no le cambia la dirección de golpe.

## 4.72 Cofre: sin habilidades repetidas + sistema de recompra con precio creciente

**1. Sin habilidades repetidas (`Chest.DropAbility`):** antes elegía al azar entre las 2 (Daga/Boomerang) sin fijarse si ya las tenías. Ahora arma la lista de candidatas **excluyendo las que ya desbloqueaste** (`AbilityPickup.IsUnlocked`, ahora público para que `Chest` lo pueda usar) — si ya tenés las dos, ese roll de habilidad directamente no da nada (nunca falla dándote una repetida). Cuando agreguemos el Crossbow, entra solo a la lista, sin tocar esta lógica.

**2. El cofre se puede recomprar, cada vez más caro:**
- Nuevo `Max Purchases`=5 — cuántas veces en total se puede abrir ESTE cofre (contando la primera). Al llegar al tope, se queda abierto para siempre (ya no aparece "Abrir", ni el texto ni la interacción).
- Nuevo `Repurchase Price Multiplier`=1.5 — por defecto, cada compra sucesiva cuesta `Cost × 1.5^compras` (1ra compra = `Cost` tal cual, 2da = `Cost × 1.5`, 3ra = `Cost × 2.25`, etc.).
- Nuevo `Manual Purchase Costs` (array, opcional, vacío por defecto) — mismo patrón que `Next Level Costs` de la tienda: si le ponés un número a mano para una compra en particular (`Element 0` = precio de la 1ra compra, `Element 1` = la 2da, etc.), ese pisa el cálculo automático solo para esa compra puntual; las que no tengan número puesto siguen usando la fórmula. Así podés, por ejemplo, dejar la 1ra y 2da en automático pero poner la 5ta a mano en lo que quieras.
- El cofre **se recompone visualmente solo** (vuelve al cuadro cerrado) apenas se apaga el resumen de la última apertura, si todavía le quedan compras disponibles — como si fuera un cofre nuevo esperando.
- **Importante sobre cuándo aplica esto:** morir y reintentar/reiniciar una ronda **no recarga la escena** en este juego (eso ya lo sabías, ver 4.24) — así que el MISMO cofre (con su cuenta de compras) sigue ahí. **Corregido en 4.73:** presionar R sí recarga la escena, pero eso YA NO reinicia los cofres — ver 4.73 para el motivo y el arreglo.

**Falta en el Editor:** nada obligatorio — los 3 campos nuevos (`Max Purchases`, `Repurchase Price Multiplier`, `Manual Purchase Costs`) ya vienen con sus defaults. Ajustalos si querés otra curva de precio o otro tope de compras.

## 4.73 Dos bugs de la recompra del cofre: el precio nuevo quedaba invisible, y R lo reiniciaba a 0 compras

Después de probarlo, aparecieron dos problemas con lo de 4.72:

**1. El precio de recompra quedaba invisible.** El texto del resumen del loot ("+X monedas", etc.) se desvanece solo bajándole el alpha hasta 0 — pero una vez que terminaba de desvanecerse, el código que vuelve a mostrar "Abrir (precio)" nunca le devolvía el alpha a 1. El texto se asignaba bien por dentro, pero no se veía nada — daba la sensación de que el cofre se había quedado sin la opción de abrir para siempre, cuando en realidad sí funcionaba, solo que a ciegas. Arreglado en `Chest.Update()`: ahora se fuerza el alpha a 1 cada vez que toca mostrar el precio de recompra.

**2. Presionar R sí reiniciaba el cofre (esto estaba mal dicho en 4.72).** `purchasesCount` vivía solo en la instancia del `Chest` en la escena — y la tecla R (`RestartOnKey.cs`) recarga la escena entera (`SceneManager.LoadScene`), lo que crea un cofre nuevo desde cero. Como R **no** debe reiniciar nada más que la vida/posición del jugador (solo "Empezar de Nuevo" debe borrar el progreso de verdad), esto era un bug: te devolvía el cofre a su precio base como si nunca lo hubieras abierto.
- Arreglado con una clase nueva, **`ChestProgress`** (estática, mismo patrón que `Currency`/`PlayerProgress`/`PlayerAmmo`/`RunStats`): guarda cuántas veces se compró cada cofre por un **ID** (`Chest Id` en el Inspector, opcional — si lo dejás vacío usa el nombre del GameObject). Al cargar la escena, el cofre lee su cuenta guardada en vez de empezar en 0, así que R ya respeta compras anteriores y el precio sigue subiendo de donde iba.
- `Shop.StartOver()` ("Empezar de Nuevo") sí llama a `ChestProgress.ResetAll()` — ese botón es el único que borra esto, junto con monedas, mejoras y flechas.
- **Nota para el futuro:** hoy hay un solo cofre en la escena, así que el ID por defecto (nombre del GameObject) alcanza. Si en algún momento agregás un segundo cofre, hay que ponerle un `Chest Id` distinto a cada uno en el Inspector — si no, van a compartir el mismo contador de compras por error.

**Falta en el Editor:** nada obligatorio. El campo `Chest Id` puede quedarse vacío mientras haya un solo cofre.

## 4.74 Tercera habilidad especial, y la primera ACTIVA: Lluvia de Meteoros

Hasta ahora las 2 habilidades (Daga Automática, Boomerang) eran **pasivas**: una vez desbloqueadas, se activan solas, el jugador no aprieta nada. Esta es la primera **activa**: el jugador la dispara a mano con una tecla (**Q** por defecto), tiene **cooldown** (12s por defecto) pero **usos infinitos** — un "botón de pánico" para cuando lo estén rodeando, en contraste con todo lo demás que corre solo.

**Cambio de nombre (sin perder nada):** como ya no todas las habilidades son pasivas, `PassiveAbilityType` se renombró a **`SpecialAbilityType`** (mismo enum, mismo mecanismo de desbloqueo por cofre, solo el nombre — no hay nada que migrar a mano en el Editor, es transparente). Ahora tiene 3 valores: `DagaAutomatica`, `Boomerang`, `LluviaDeMeteoros`.

**La habilidad (`Assets/Scripts/MeteorRainAbility.cs`, nuevo, va en el Player):**
- Al presionar **Q** (si `PlayerProgress.MeteorRainUnlocked` es true y no está en cooldown), caen entre `Min/Max Meteors`=8-12 meteoritos en puntos al azar dentro de un `Radius`=6.5 **centrado en el jugador** — el centro se fija en el momento de apretar Q, si te movés después la lluvia se queda donde estabas parado.
- Cada meteorito sale con un poquito de diferencia de tiempo entre sí (no todos a la vez), para que se sienta como una lluvia y no una explosión instantánea.
- **Cada meteorito individual tiene 3 fases, pensadas para que se vea bien y sea justo:**
  1. **Advertencia:** un círculo rojo/naranja transparente aparece en el punto exacto donde va a caer, y parpadea cada vez más rápido durante `Warning Duration`=0.5s — le da tiempo al jugador de leer dónde va a pegar (y a los goblins de quedar ahí parados, já).
  2. **Caída:** el meteorito (una esfera con núcleo brillante y borde oscuro, con textura generada por código — ver "Sobre el sprite" abajo) baja desde "arriba" en `Fall Duration`=0.28s, acelerando y creciendo un poco a medida que se acerca, girando sobre sí mismo, y dejando una cola de chispas naranjas atrás.
  3. **Impacto:** explosión de partículas (dos capas de color, naranja fuerte + amarillo claro) + shake de cámara + daño en área (`Impact Radius`=1.1) a cualquier goblin ahí, con un empujón chico hacia afuera (`Knockback Force`=6).
- **Daño** (`Min/Max Damage`=3-6 por meteorito) escala igual que el Boomerang: con cada nivel comprado de **"Daño Distancia"** en la tienda, `x1 + compras × Damage Per Ranged Level Bonus` (0.3 por defecto, un poco menos agresivo que el Boomerang porque acá pega hasta 12 veces por uso en vez de una sola).
- **Barra de cooldown en el HUD (opcional):** si le asignás una `Image` de tipo "Filled" al campo `Cooldown Fill Image`, se llena sola — **llena (100%) = lista para usarse, vacía (0%) = recién usada**, y se va rellenando de nuevo a medida que se recupera el cooldown. Si lo dejás en None, simplemente no se muestra, no rompe nada.
- **También se puede activar haciendo clic en el ícono del HUD**, no solo con la tecla Q — ver el paso 4 de "Falta en el Editor" para cómo conectarlo.

**Sobre el sprite:** no hay un sprite de meteorito en tus assets — igual que con el boomerang, generé uno por código (esfera con degradado amarillo→rojo oscuro y un ruido chico para que no se vea un círculo perfecto) para no bloquear el desarrollo. Si le asignás algo en `Meteor Sprite` en el Inspector, usa ese en su lugar. Avisame si querés que busque/arme un sprite mejor.

**Reutiliza infraestructura existente:** mismo patrón de desbloqueo por cofre (`AbilityPickup`, ahora con un tercer sprite opcional `Lluvia De Meteoros Sprite`), mismo aviso grande centrado (`AbilityUnlockBanner`), mismas partículas cuadradas (`ArrowFx.Burst`, ya usado por fuego/explosiva) para los impactos y la cola de chispas, mismo `CameraFollow.Shake` que ya usan las explosivas.

**Falta en el Editor:**
1. En el **Player**, **Add Component → Meteor Rain Ability**.
2. (Opcional) Asigná un **Meteor Sprite** propio si tenés uno — si no, se ve bien igual con el generado por código.
3. Armá una fila más en el HUD (mismo patrón que Daga Automática/Boomerang) con un ícono para esta habilidad, y asignala a **Meteor Hud Row**.
4. (Opcional pero recomendado para que se note cuándo está lista) Agregá una `Image` chica de tipo "Filled" cerca de ese ícono y asignala a **Cooldown Fill Image**. Para que además se pueda **activar con clic** en el ícono: agregále un componente **Button** al ícono (o a la fila completa), y en su **OnClick()** arrastrá el **GameObject del Player** (el que tiene el componente `Meteor Rain Ability`, no el script) y elegí la función **`MeteorRainAbility → TryActivate()`**.
5. En el Prefab `AbilityPickup`, asigná **Lluvia De Meteoros Sprite** (algún ícono de meteorito/bola de fuego) para que se vea distinto en el piso cuando un cofre la suelte.
6. Probá: abrí cofres hasta que te toque (ahora hay 3 posibles, la `Ability Drop Chance` sigue igual pero repartida entre las 3), agarrala, presioná **Q** (o hacé clic en el ícono del HUD si le agregaste el Button) y confirmá que caen varios meteoritos alrededor tuyo con advertencia antes de cada impacto.

## 4.75 Nueva mejora en la tienda: Probabilidad de Crítico (aplica a TODOS los ataques)

Mejora nueva, no una habilidad de cofre — se compra en la tienda como Daño, Suerte, etc. A diferencia de esas, esta no le sube número a un arma en particular: le da a **cualquier daño que hagas** (flecha normal, flecha especial, daga, boomerang, meteoros — todo lo que exista ahora y lo que se agregue después) una probabilidad de salir crítico y pegar mucho más fuerte.

**Cómo funciona (`Assets/Scripts/CritSystem.cs`, nuevo, punto único donde se tira el dado):**
- Cada compra sube `PlayerProgress.CritChanceBonus` en `Crit Chance Increase`=5% (0 al principio — sin comprar nada, los críticos no existen todavía). Mismo tope de 10 niveles que las demás mejoras → 50% de probabilidad máxima.
- Cuando sale crítico, el daño se multiplica por un número al azar entre `Crit Multiplier Min`=1.5 y `Crit Multiplier Max`=2.5 (estos dos NO suben con las compras, son fijos — solo la probabilidad de que pase sube).
- Wireado en los 8 lugares del código donde el jugador le hace daño a un goblin: flecha normal, fuego, veneno, explosiva (incluye el daño de área), rayo (cada salto de la cadena tira su propio dado), daga, boomerang y meteoros.
- **A propósito NO incluye el daño por tiempo** (los tics de fuego/veneno que siguen solos después del golpe inicial) — un crítico ahí se sentiría más como ruido visual constante que como un golpe especial. Si después preferís que también critiquen, es un cambio chico.
- El daño a la trampa de pinchos y el daño que TE hacen los goblins nunca critican (obviamente, es solo para vos).

**Feedback visual (ajustado tras probarlo — el dorado grande no convenció):** un golpe crítico se ve — el número de daño flotante sale en **rojo** (con un "!" al final, ej. "-14!") apenas un poco más grande que uno normal (`Crit Scale`=1.2, antes 1.7), y hay un chispazo rojo a juego en el punto de impacto (`HitFeedback.cs`, `DamageNumber.cs`).

**Falta en el Editor:**
1. Armá un botón más en la tienda (mismo patrón que "Suerte" — costo, nivel X/10, pip bar) con su OnClick apuntando a **`Shop → BuyCritChance()`**.
2. Asigná los 3 `Text` (`Crit Chance Cost Text`, `Crit Chance Level Text`) y el `LevelPipBar` (`Crit Chance Pip Bar`) del Shop a esos elementos del botón nuevo.
3. Nada más es obligatorio — `Crit Chance Increase`/`Crit Multiplier Min`/`Crit Multiplier Max` ya traen sus defaults (5%, x1.5, x2.5).

## 4.76 Cuarta habilidad especial: Meteoros Dirigidos (pasiva, distinta de la Lluvia de Meteoros)

A diferencia de la Lluvia de Meteoros (4.74, que cae del cielo en un área alrededor tuyo), esta es **pasiva** como la Daga Automática y el Boomerang: una vez desbloqueada, dispara **sola** cada cierto tiempo, sin que el jugador apriete nada.

**Cómo funciona (`Assets/Scripts/DirectedMeteorsAbility.cs`, nuevo, va en el Player):**
- Cada `Throw Cooldown`=6s (se acorta con "Carga Flecha", igual que el Boomerang), busca al goblin más cercano dentro de `Aim Search Radius`=7 y le lanza una **ráfaga de `Min/Max Meteors`=2 a 5 meteoritos desde el jugador, en línea recta** hacia ese punto — es un proyectil normal, no algo que cae de arriba.
- Si no hay ningún goblin cerca para apuntar, no dispara nada (no tiene sentido "dirigir" sin objetivo) y reintenta pronto (`No Target Retry Delay`=0.3s) en vez de esperar el cooldown completo — así dispara apenas aparece un goblin, sin sentirse "atascada".
- **Cada meteorito de la ráfaga sale con una pequeña dispersión angular al azar** (`Spread Degrees`=±9°) respecto a la dirección exacta al objetivo — por eso no todos pegan necesariamente en el mismo goblin, algunos pueden cruzarse con otros goblins cercanos al objetivo original.
- **Cada meteorito es independiente y de un solo impacto:** apenas toca a CUALQUIER goblin, explota ahí (partículas + daño en área chica `Explosion Radius`=1 + empujón) y se destruye. Si no choca con nada, sigue derecho a velocidad constante (no persigue, no gira) hasta `Max Travel Distance`=13, y ahí se destruye sin más. Por eso, si de 5 meteoritos solo 1 le pega al objetivo, los otros 4 simplemente siguen su camino hasta chocar con algo más o perderse — exactamente lo pedido.
- Shake de cámara opcional pero bajo por defecto (`Camera Shake Magnitude`=0.04, ver Boomerang/Lluvia que usan más) porque acá pueden explotar hasta 5 veces seguidas en menos de un segundo y un shake fuerte se sentiría excesivo.
- **Daño** (`Min/Max Damage`=3-6 por meteorito) escala igual que el Boomerang y la Lluvia: `x1 + compras de "Daño Distancia" × Damage Per Ranged Level Bonus` (0.4 por defecto). Pasa por `CritSystem.Roll` como todo lo demás.

**Reutiliza infraestructura existente:** mismo patrón de desbloqueo por cofre (`AbilityPickup`, ahora con un cuarto sprite opcional `Meteoros Dirigidos Sprite`), mismo aviso grande centrado (`AbilityUnlockBanner`), mismas partículas (`ArrowFx.Burst`) para la cola y la explosión, mismo sprite de meteorito generado por código que la Lluvia (esfera con degradado amarillo→rojo oscuro) si no le asignás uno propio en `Meteor Sprite`.

**Falta en el Editor:**
1. En el **Player**, **Add Component → Directed Meteors Ability**.
2. (Opcional) Asigná un **Meteor Sprite** propio si tenés uno — si no, se ve bien igual con el generado por código (mismo estilo que la Lluvia de Meteoros).
3. Armá una fila más en el HUD (mismo patrón que Daga/Boomerang/Lluvia) con un ícono para esta habilidad, y asignala a **Meteoros Hud Row**. No necesita barra de cooldown ni botón de clic — es pasiva, siempre está sola.
4. En el Prefab `AbilityPickup`, asigná **Meteoros Dirigidos Sprite** (algún ícono de meteorito/bola de fuego chica) para que se vea distinto en el piso cuando un cofre la suelte. Si lo dejás en None, usa el sprite que ya tenga el prefab.
5. Probá: abrí cofres hasta que te toque (ahora hay 4 posibles), agarrala, y confirmá que cada pocos segundos le tira una ráfaga de meteoritos al goblin más cercano, y que los que no le pegan al objetivo siguen derecho y explotan si cruzan a otro goblin.

## 4.77 Bug: las habilidades pasivas/activas seguían disparando durante la animación de muerte

`PlayerDeathHandler.HandleDied()` apagaba `PlayerController` (movimiento) y `PlayerAttack` (arco), pero nunca tocaba `PlayerMelee` (daga manual + Daga Automática), `BoomerangAbility`, `MeteorRainAbility` ni `DirectedMeteorsAbility` — esos componentes siguen viviendo en el mismo GameObject del Player y su `Update()` no dependía de si el jugador estaba vivo, así que seguían contando cooldown y disparándose solos mientras corría la animación/rotación de muerte (se veía al personaje "atacar" o lanzar el boomerang ya muerto).

**Arreglo:** `PlayerDeathHandler.cs` ahora también apaga esos 4 componentes en `HandleDied()` y los reprende en `HandleRetryConfirmed()`, igual que ya hacía con `PlayerController`/`PlayerAttack`. Las referencias se autocompletan solas con `GetComponent<T>()` si las dejás en None (viven en el mismo GameObject), así que **cualquier habilidad nueva que se agregue en el futuro también hay que sumarla acá** para que no quede "viva" durante la muerte — es la única parte del código que hay que recordar tocar al agregar una habilidad pasiva/activa nueva (los demás pasos ya están en las secciones 4.71/4.74/4.76).

No requiere nada en el Editor — las referencias se autocompletan solas.

## 4.78 Quinta habilidad especial: Hacha Voladora (pasiva, dos hachas simultáneas)

Distinto del diseño original anotado en el backlog (una sola hacha hacia el lado que el jugador mira): **se lanzan DOS hachas en cada ciclo**, no apuntan a ningún goblin en particular. A qué lado sale cada una es al azar pero con más chance hacia donde el jugador está mirando (ver más abajo, "A qué lado sale cada una") — no es un simple "siempre una a cada lado".

**Cómo funciona (`Assets/Scripts/FlyingAxesAbility.cs`, nuevo, va en el Player):**
- Cada `Throw Cooldown`=5s (se acorta con "Carga Flecha", igual que las demás pasivas), lanza las 2 hachas juntas desde la posición del jugador en ese momento.
- Cada hacha sigue un **tiro parabólico real** (no un truco de altura falsa como la Lluvia de Meteoros, sino una trayectoria de verdad en el plano X/Y del juego): sale con velocidad horizontal hacia su lado y velocidad vertical inicial hacia arriba, la `Gravity`=14 la va frenando y después el punto más alto la hace bajar — en vez de "aterrizar" cuando cruza de nuevo la altura del origen, **sigue cayendo de largo** hasta alejarse `Max Fall Distance`=9 por debajo del punto de lanzamiento, recién ahí se destruye (perdida de pantalla). Nunca choca contra el piso ni contra paredes.
- **Ajuste pedido tras probarla — que se sienta más aleatoria:** cada hacha ahora tira sus propios valores de velocidad al azar dentro de un rango (`Min/Max Launch Horizontal Speed`=3.5-6.5, `Min/Max Launch Vertical Speed`=4.5-7.5), así una puede llegar más lejos/alto que la otra y no siempre alcanzan la misma distancia entre lanzamientos. Además, ya no salen exactamente juntas: se lanza primero la de la izquierda, después un retraso al azar chico (`Min/Max Axe Stagger`=0.05-0.3s, distinto cada vez) y recién ahí sale la de la derecha.
- Gira sobre sí misma todo el vuelo (`Spin Degrees Per Second`=520, cada una gira para su lado) y crece un poco de tamaño en el punto más alto del arco (`Height Scale Boost`=25%) para que se note la "altura" a pesar de ser un juego top-down.
- **Daño** (una vez por goblin por hacha, igual mecánica que el Boomerang — puede cruzar y pegarle a varios goblins en su camino): `Min/Max Damage`=9-15 (subido de 3-6 tras pedir que "se note que son armas fuertes" — son las que más pegan de las habilidades a distancia), escala con "Daño Distancia" igual que las demás (`Damage Per Ranged Level Bonus`=0.5, también subido de 0.4). Pasa por `CritSystem.Roll`.
- Deja una estela de chispas metálicas grises (no doradas como el Boomerang, para diferenciarse a simple vista).
- **A qué lado sale cada una (rediseñado tras pedirlo más aleatorio):** ya NO es "siempre una a cada lado" — cada hacha tira su lado por separado, con `Preferred Side Chance`=72% de probabilidad de salir hacia el lado que el jugador está mirando en ese momento (`PlayerController.FacingDirection.x`) en vez del contrario. Como se tira una vez por cada hacha, lo más común (~52% del tiempo) es que las 2 coincidan hacia el lado que mirás, pero perfectamente puede tocar una a cada lado (~40%) o, menos seguido (~8%), las 2 para el lado contrario — exactamente la mezcla pedida: más probable hacia donde mirás, pero nunca garantizado.

**Sobre el sprite:** no había ningún ícono de hacha en tus assets (`Assets/4 GUI/3 Icons` son objetos genéricos, `Big_icons_for_Shop` trae herramientas tipo pico/martillo pero ninguna hachuela clara) — generé una por código (mango de madera + filo en media luna gris con textura, mismo truco que el meteorito/anillo) para no bloquear el desarrollo. Si le asignás algo en `Axe Sprite` en el Inspector, usa ese en su lugar.

**Reutiliza infraestructura existente:** mismo patrón de desbloqueo por cofre (`AbilityPickup`, ahora con un quinto sprite opcional `Hacha Voladora Sprite`), mismo aviso grande centrado, mismas partículas (`ArrowFx.Burst`). También se agregó a la lista de habilidades que se apagan durante la animación de muerte (ver 4.77).

**Falta en el Editor:**
1. En el **Player**, **Add Component → Flying Axes Ability**.
2. (Opcional) Asigná un **Axe Sprite** propio si tenés uno — si no, se ve bien igual con el generado por código.
3. Armá una fila más en el HUD (mismo patrón que las otras 4) con un ícono, y asignala a **Axes Hud Row**. No necesita barra de cooldown ni botón de clic — es pasiva.
4. En el Prefab `AbilityPickup`, asigná **Hacha Voladora Sprite** (opcional) para que se vea distinto en el piso cuando un cofre la suelte.
5. Probá: abrí cofres hasta que te toque (ahora hay 5 posibles), agarrala, y confirmá que cada pocos segundos salen 2 hachas —una para cada lado— haciendo un arco hacia arriba y cayendo de largo hasta perderse de pantalla, pegándole a lo que se les cruce.

## 4.79 Revertido: la tienda SÍ pausa — pero separada del menú, cada una con su propio botón (sin implementar todavía)

**Se dio marcha atrás a la idea de 4.79 original** ("tienda sin pausar en el HUD") — decisión tomada el 2026-09-10, antes de programar nada de esa versión, así que no hay que deshacer código, solo el plan.

**Lo nuevo que se quiere en su lugar:** la tienda sigue pausando el juego como siempre (`Time.timeScale = 0`), pero **el Menú y la Tienda de Habilidades dejan de ser la misma cosa** — hoy `Shop.cs` maneja un solo `shopPanel` que se abre con `Open()`; a partir de ahora tienen que ser **dos botones/paneles separados**: uno abre ÚNICAMENTE la tienda (comprar mejoras/niveles), el otro abre el menú del juego (lo que sea que viva ahí — reiniciar, volver, etc., a definir qué contiene exactamente). Ahora mismo en el Canvas conviven como "MENU" y "TIENDA DE HABILIDADES" dentro del mismo panel (ver referencia en 4.52) — hay que separarlos de verdad en dos flujos independientes.

**A definir antes de programarlo:** qué contiene el panel de Menú si ya no incluye la tienda (¿reiniciar ronda, volver al inicio, ajustes?), y si ambos botones conviven siempre visibles en el HUD o solo aparecen en ciertos momentos (pausa manual, entre rondas, al morir) como hoy.

No se tocó código todavía — queda anotado acá para retomarlo cuando lo pidas.

## 4.80 Sexta habilidad especial: Dagas Arrojadizas (pasiva, la última que quedaba anotada)

**Cómo funciona (`Assets/Scripts/ThrowingDaggersAbility.cs`, nuevo, va en el Player):**
- Cada `Throw Cooldown`=2.5s (bajado de 4.5s tras probarla — se sentía poco frecuente; se acorta más todavía con "Carga Flecha", igual que las demás pasivas), lanza **`Min/Max Daggers Per Throw`=2 a 3 dagas seguidas**, una tras de otra con un **retraso al azar** entre cada una (`Min/Max Interval Between Daggers`=0.05-0.15s, distinto cada vez — pedido explícitamente así, sin ritmo fijo).
- Cada daga vuela en **línea recta a alta velocidad** (`Dagger Speed`=14, bastante más rápido que el resto de las habilidades) hacia donde estaba el objetivo al momento de lanzarla — no persigue, no se curva. Gira rápido en el aire (`Spin Degrees Per Second`=720) para que se lea como un giro de hoja.
- **Un solo impacto por daga:** apenas toca a cualquier goblin, se incrusta ahí (chispazo metálico + daño) y se destruye — a diferencia del Boomerang/Hacha que pueden pegarle a varios en su camino, cada daga solo golpea una vez y ya. Si no choca con nada, sigue derecho hasta `Max Travel Distance`=10 y se pierde sin más.
- **Daño** (`Min/Max Damage`=2-4, el más bajo de todas las habilidades a propósito — es un golpe complementario, no la fuente principal de daño) escala con "Daño Distancia" (`Damage Per Ranged Level Bonus`=0.35) y pasa por `CritSystem.Roll`.

**Corregido tras probarla (cambio de diseño pedido):**
- **Ya NO apunta al goblin más cercano.** Ahora dispara hacia donde el jugador está mirando: se agregó `PlayerController.FacingDirection` (getter público nuevo sobre el campo privado que ya existía y decidía la animación Up/Down/Side), la misma dirección de siempre — última dirección en la que te moviste, o hacia el mouse mientras cargás el arco. Si no hay ningún goblin cerca ya no importa, siempre dispara en esa dirección.
- **Corregido de nuevo (2026-09-10):** apuntar según `FacingDirection` (la dirección del sprite/movimiento) se sentía raro — las dagas no salían hacia donde el jugador realmente quería. Se cambió a apuntar directo al mouse (`GetAimDirection()`, el mismo criterio que ya usan el arco y la daga manual: `Camera.main.ScreenToWorldPoint(Input.mousePosition)` menos la posición del jugador). Ya no depende de `PlayerController` para nada — se sacó esa referencia del script.
- **Ahora SÍ choca contra obstáculos y paredes** (a diferencia de TODAS las demás habilidades a distancia, que nunca chocan con nada del escenario) — se destruye ahí sin hacer daño, con un chispazo chico. Usa una `Layer Mask` (`Obstacle Layer Mask`, por defecto la capa **"Obstacles"**, índice 8 en el proyecto) para decidir qué cuenta como obstáculo — es el primer sistema del juego que hace esta clase de chequeo, así que si más adelante otra habilidad también necesita chocar con paredes, esta es la referencia a copiar.

**Sobre el sprite:** generé una daga por código (hoja tipo "hoja de planta" con filo degradado + guarda oscura + mango envuelto), mismo truco que el meteorito/hacha. Si le asignás algo en `Dagger Sprite` en el Inspector, usa ese en su lugar.

**Reutiliza infraestructura existente:** mismo patrón de desbloqueo por cofre (`AbilityPickup`, ahora con un sexto sprite opcional `Dagas Arrojadizas Sprite`), mismo aviso grande centrado, mismas partículas (`ArrowFx.Burst`) para el chispazo de impacto. También se agregó a la lista de habilidades que se apagan durante la animación de muerte (ver 4.77).

Con esta se completan las 3 ideas nuevas anotadas en la sección 6, ítem 10 — no queda ninguna habilidad pendiente de implementar por ahora (solo el Crossbow Automático, que es un cambio de arma, no una habilidad de cofre).

**Falta en el Editor:**
1. En el **Player**, **Add Component → Throwing Daggers Ability**.
2. (Opcional) Asigná un **Dagger Sprite** propio si tenés uno — si no, se ve bien igual con el generado por código.
3. Armá una fila más en el HUD (mismo patrón que las otras 5) con un ícono, y asignala a **Daggers Hud Row**. No necesita barra de cooldown ni botón de clic — es pasiva.
4. En el Prefab `AbilityPickup`, asigná **Dagas Arrojadizas Sprite** (opcional) — o reusá el mismo ícono de daga que ya tenés en "Daño Daga" de la tienda (`Icon_07` o `Icon_30`), ya es literalmente una daga.
5. Probá: abrí cofres hasta que te toque (ahora hay 6 posibles), agarrala, y confirmá que cada pocos segundos salen 2-3 dagas rápidas hacia el goblin más cercano, una tras otra con un ritmo distinto cada vez.

## 4.81 Séptima habilidad especial: Disparo Triple (pasiva, modifica el disparo normal en vez de sumar un proyectil aparte)

Distinta de las otras 6: en vez de agregar un objeto nuevo que vuela solo (boomerang, hacha, dagas, meteoros), esta **modifica el disparo de arco de siempre** — no tiene su propio cooldown ni GameObject propio, se aplica automáticamente cada vez que soltás el clic para disparar.

**Cómo funciona (cambio directo en `Assets/Scripts/PlayerAttack.cs`, no un componente nuevo):**
- Una vez desbloqueada (`PlayerProgress.TripleShotUnlocked`), **cada disparo sale como 3 flechas en vez de 1, gastando la MISMA 1 sola munición** (`ConsumeAmmo` ya restaba solo 1 antes de este cambio, no se tocó).
- Las 3 comparten exactamente el mismo daño/velocidad/alcance que le tocaba a ese disparo según cuánto cargaste el arco — la del medio va **exactamente hacia donde apuntabas** (mouse), y las otras 2 salen anguladas `Triple Shot Spread Angle Degrees`=±12° — una "por arriba" y otra "por abajo" de esa, como un abanico de escopeta.
- Aplica a **cualquier tipo de flecha equipado** (Normal, Fuego, Veneno, Explosiva, Rayo) — no se restringió a la Normal porque el pedido fue genérico ("mis disparos"); si sentís que con Explosiva/Rayo triplicado queda muy fuerte, es un cambio chico restringirlo solo a Normal.
- Cada una de las 3 flechas resuelve su propio golpe (y su propio crítico vía `CritSystem.Roll`) por separado al impactar, como cualquier flecha normal — no hay nada especial que hacer ahí, ya lo maneja `Arrow.cs` como siempre.

**Reutiliza infraestructura existente:** mismo patrón de desbloqueo por cofre (`AbilityPickup`, ahora con un séptimo sprite opcional `Disparo Triple Sprite`), mismo aviso grande centrado. No necesita nada en `PlayerDeathHandler` (ver 4.77) porque no tiene Update() propio ni cooldown — al morir, `PlayerAttack` ya se desactiva entero como siempre, así que el disparo (triple o no) ya queda cortado de raíz.

**Falta en el Editor:**
1. No hace falta agregar ningún componente nuevo — el cambio vive dentro de `PlayerAttack.cs`, que ya está en el Player.
2. Armá una fila más en el HUD (mismo patrón que las otras 6) con un ícono, y asignala a **Triple Shot Hud Row** en el `Player Attack` del Player. Es opcional — si lo dejás en None, simplemente no se muestra ningún indicador.
3. En el Prefab `AbilityPickup`, asigná **Disparo Triple Sprite** (opcional).
4. Probá: abrí cofres hasta que te toque (ahora hay 7 posibles), agarrala, y confirmá que cada disparo normal sale como 3 flechas en abanico gastando 1 sola.

## 4.82 Octava habilidad especial: Crossbow Automático (pasiva, cambia el mecanismo de disparo del arco)

**Cómo se desbloquea:** igual que las otras 7, por cofre (se dudó entre cofre o tienda — se preguntó y se eligió **cofre**, mismo sistema de `AbilityPickup`/`Chest`).

**Qué cambia (en `Assets/Scripts/PlayerAttack.cs`, no un componente nuevo — modifica el disparo existente):**
- El arco de siempre es *mantener clic para cargar, soltar para disparar con la potencia acumulada*. Una vez desbloqueado el Crossbow, eso cambia a: **un clic dispara al instante, siempre a máxima potencia** (`chargeT`=1, las mismas fórmulas de daño/velocidad/alcance que ya existían para un tiro cargado al 100% — no hay stats nuevos que balancear), y después hay que esperar una **recarga** (`Crossbow Reload Time`=0.6s, bastante más corta que los 1.2s que toma cargar el arco al máximo a mano) antes de poder disparar de nuevo — simula meter una flecha nueva. Se acorta más todavía con "Carga Flecha" (misma escala que el resto de las habilidades con cooldown).
- Aplica a **cualquier tipo de flecha equipado**, igual que Disparo Triple — y de hecho **se combinan solos** sin código extra: si tenés las dos, cada clic dispara 3 flechas instantáneas a máxima potencia con recarga corta.
- **Reusa la misma barra de poder de siempre** (`Power Bar Fill`) en vez de pedir una UI nueva — mientras el arco se recargaba mostraba cuánto llevabas cargado, ahora muestra cuánto falta para la recarga (mismo widget, mismo lugar, doble propósito). No hace falta agregar nada nuevo en el Canvas para esto.
- Internamente el `Update()` de `PlayerAttack` se dividió en dos métodos (`UpdateBowChargeMode` / `UpdateCrossbowMode`) que se eligen según `PlayerProgress.CrossbowUnlocked` — el modo arco de toda la vida no se tocó, solo se movió tal cual a su propio método.

**Falta en el Editor:**
1. No hace falta agregar ningún componente nuevo — vive dentro de `PlayerAttack.cs`, que ya está en el Player.
2. Armá una fila más en el HUD (mismo patrón que las otras 7) con un ícono, y asignala a **Crossbow Hud Row** en el `Player Attack`. Opcional.
3. En el Prefab `AbilityPickup`, asigná **Crossbow Sprite** (opcional).
4. Probá: abrí cofres hasta que te toque (ahora hay 8 posibles), agarralo, y confirmá que un solo clic dispara al instante a máxima potencia, con una recarga cortita después — y que la barra de poder ahora muestra el progreso de esa recarga.

## 4.83 Novena habilidad especial: Ventisca Helada (activa, la segunda con tecla propia después de la Lluvia de Meteoros)

**Cómo se desbloquea:** por cofre, igual que las otras 8.

**Cómo funciona (`Assets/Scripts/IceBlizzardAbility.cs`, nuevo, va en el Player — mismo patrón que `MeteorRainAbility.cs`):**
- Tecla propia (**F** por defecto), cooldown (`Cooldown`=14s) pero usos infinitos. Al activarla, se fija el centro en la posición del jugador ese instante (igual que la Lluvia de Meteoros) y **todos los goblins vivos dentro de `Radius`=6 en ESE momento** quedan marcados para congelarse — no se vuelve a chequear el radio después, así que un goblin que entra corriendo al área DESPUÉS de activarla no se ve afectado (coherente con "el centro se fija al activar").
- **El congelamiento es gradual, no instantáneo** (pedido explícito): `GoblinAI.ApplyFreeze(rampDuration, holdDuration)` hace que cada goblin afectado camine cada vez más lento durante `Freeze Ramp Duration`=3s (interpolación lineal de velocidad normal a 0), hasta quedar **completamente inmóvil y sin atacar** durante `Freeze Hold Duration`=2.5s, y después se descongela solo y vuelve a la normalidad — nadie más tiene que hacer nada, es automático.
- **Feedback visual en el propio goblin:** se le va tiñendo el sprite de celeste/blanco a medida que se congela — se agregó `HitFeedback.SetFreezeAmount(0 a 1)` (nuevo método público), que usa el MISMO sistema de color que ya tenía el flash rojo al recibir un golpe (`originalColor`/`flashTimer`), solo que ahora ese color "de descanso" se calcula como `Lerp(originalColor, frozenColor, freezeAmount)` en vez de ser siempre el original — un golpe normal sigue tapándolo un instante con el flash de siempre, como toda la vida.
- **Efecto de área:** una neblina helada translúcida (círculo con degradado suave, generado por código) cubre todo el radio, apareciendo y desapareciendo con fade; y copos de nieve individuales aparecen al azar dentro del radio y flotan con "viento" (`Wind Direction`) durante toda la rampa — ninguno de los dos afecta el gameplay, son puramente atmosféricos.

**Por qué no reusa `ArrowFx.Burst` para la nieve:** esa utilidad genera partículas que solo se quedan quietas y se desvanecen (sin movimiento), y acá hacía falta que los copos DERIVEN con el viento — se escribió un mini sistema de partículas propio (`SnowflakeRoutine`) en vez de forzarlo, mismo criterio que ya se usó para los meteoritos cayendo.

**Falta en el Editor:**
1. En el **Player**, **Add Component → Ice Blizzard Ability**.
2. Armá una fila más en el HUD (mismo patrón que las otras 8) con un ícono, y asignala a **Blizzard Hud Row**. Opcional: una `Image` tipo "Filled" para **Cooldown Fill Image**, y si querés que también se pueda activar con clic en el ícono, un **Button** con su OnClick apuntando a `Ice Blizzard Ability → TryActivate()` (mismo mecanismo que la Lluvia de Meteoros, ver 4.74).
3. En el Prefab `AbilityPickup`, asigná **Ventisca Helada Sprite** (opcional).
4. Probá: abrí cofres hasta que te toque (ahora hay 9 posibles), agarrala, rodeate de goblins y presioná **F** — deberían empezar a caminar cada vez más lento y ponerse celestes/blancos, hasta quedar congelados del todo por un rato, y después descongelarse solos.

## 4.84 Quinto tipo de flecha: Hielo (mismo sistema que Fuego/Veneno/Explosiva/Rayo)

Se le ocurrió al usuario mientras probaba la Ventisca Helada (4.83) — mismo mecanismo que la flecha de Fuego (daño directo + efecto especial al impactar), pero en vez de quemar, esparce hielo en área y usa el `GoblinAI.ApplyFreeze` recién agregado para esa habilidad.

**Cómo funciona (`Assets/Scripts/Arrow.cs`, nuevo caso en `ApplyHit`, `ArrowType.Hielo` = 5):**
- Pega daño directo al goblin que recibió el flechazo (como cualquier flecha, con `CritSystem.Roll`).
- **Al momento del impacto** (no algo que se contagia con el tiempo como el fuego) el hielo se esparce en `Ice Spread Radius`=2.2 alrededor del punto de impacto — **incluye al goblin golpeado directamente, más cualquier otro cerca**. A todos los que caen dentro les aplica `GoblinAI.ApplyFreeze(Ice Freeze Ramp Duration, Ice Freeze Hold Duration)` — el MISMO mecanismo de congelamiento gradual de la Ventisca Helada, pero con una rampa bastante más corta (`Ice Freeze Ramp Duration`=1.2s vs. los 3s de la ventisca) porque un flechazo tiene que sentirse más inmediato/puntual que un hechizo de área.
- Partículas celestes (`Ice Particle Color`) en el impacto, mismo `ArrowFx.Burst` que usan fuego/veneno.

**Reutiliza TODA la infraestructura de flechas especiales que ya existía** — no hizo falta inventar nada nuevo del sistema de munición/selector/cofres, solo agregar el 5to caso en cada lugar donde ya existían Fuego/Veneno/Explosiva/Rayo:
- `ArrowType.cs`: `Hielo = 5`.
- `PlayerAmmo.cs`: `IceAmmo` (munición sin tope, como las demás especiales).
- `PlayerProgress.cs`: `IceArrowUnlocked` (persiste con R, se borra con "Empezar de Nuevo").
- `PlayerAttack.cs`: fila propia en el selector del HUD (`Ice Arrow Row`/`Ice Ammo Text`/`Ice Selected Highlight`), munición, selección, barra compartida — los mismos 8 lugares que ya tenían Rayo.
- `ArrowPickup.cs`: mensaje de desbloqueo "¡Flecha de Hielo desbloqueada!" al agarrarla la primera vez del piso.
- `Chest.cs`: se agregó a la lista de flechas especiales que puede soltar un cofre (ahora 5 posibles).
- `GoblinAI.cs`: los goblins también pueden soltarla al morir (mismo % que las demás, ver `HandleDied`).

**Falta en el Editor:**
1. Armá una fila más en el selector de munición del HUD (mismo patrón que Rayo — ver 4.65/4.59) con ícono + número, y asignala a **Ice Arrow Row** / **Ice Ammo Text** / **Ice Selected Highlight** en el `Player Attack`.
2. Agregá un botón "equipar Hielo" con `On Click() → Player Attack.SelectArrowType(5)` cerca de los demás.
3. Probá: matá goblins o abrí cofres hasta que suelten una flecha de hielo (ícono genérico de flecha por ahora, como las demás — no tiene sprite propio en el piso), equipala, pegale a un goblin y confirmá que se congela gradualmente junto con los que tenga cerca.

## 4.85 Flecha de Hielo: duración subida a 10s + bug real de cofres (items que se dispersaban fuera del alcance del imán)

**1. Duración del congelamiento de la Flecha de Hielo, subida a 10s totales** (pedido explícito, antes eran 3.2s). `Ice Freeze Ramp Duration` se dejó igual (1.2s, el "se va poniendo cada vez más lento"), y `Ice Freeze Hold Duration` subió de 2s a **8.8s** — la suma da exactamente 10 segundos desde que la flecha pega hasta que se descongela solo.

**2. El bug real detrás de "el cofre me dijo que me dio Hacha Voladora pero no me la dio":** no era un problema de que el texto mostrara algo distinto a lo que realmente pasó — el texto es honesto, describe lo que se **tiró al piso**, no lo que ya tenés (igual que "+15 monedas" tampoco significa que ya las agarraste). El bug real estaba en `PickupBase.cs`, y afecta a CUALQUIER pickup (monedas, flechas, habilidades), no solo a las de cofre:

- Cada item que se suelta hace un "scatter" (`Scatter Radius`=0.6) a un punto al azar cerca de donde se soltó, y después un imán (`Magnet Range`=1.5) lo atrae solo cuando el jugador se acerca lo suficiente.
- El cofre tiene `Interact Range`=1.5 (confirmado leyendo el prefab, no el default del código que dice 1.2) — es decir, **podés abrirlo parado hasta 1.5 de distancia**.
- Peor caso: parado en el borde de ese rango (1.5) + el item dispersándose en la dirección contraria (0.6 más) = hasta **2.1 de distancia real entre vos y el item**, más lejos que el imán (1.5). El imán nunca lo alcanzaba, y como no hay ningún aviso de "che, quedó algo tirado", quedaba ahí para siempre sin que te dieras cuenta — con monedas/flechas no se nota (hay varias, perder una no se ve), pero con una habilidad de cofre (un solo roll, 30% de probabilidad) perder ESA la sentís como "no me dio nada".

**Arreglo (v1):** en `PickupBase.Start()`, el punto de dispersión se recortaba para que NUNCA quedara a más del 90% del `Magnet Range` de donde estuviera el jugador **en el instante en que se suelta el item**.

**Seguía fallando — reportado de nuevo con Ráfaga de Huesos y otra habilidad (2026-09-10):** el arreglo v1 solo protegía el instante exacto en que se abre el cofre — pero el "scatter" (el item deslizándose a su punto final) tarda `Scatter Duration`=0.35s, y si en ese ratito el jugador se alejaba caminando (algo normal, nadie se queda parado esperando a que el cofre termine de animar), la distancia real terminaba pasándose del `Magnet Range` de nuevo apenas terminaba de dispersarse — el imán nunca llegaba a activarse ni una sola vez, y el item quedaba clavado ahí para siempre. Con `moveSpeed`=3 caminando en esos 0.35s de scatter, alcanza de sobra para volver a romper el margen del 90% calculado en v1.

**Arreglo (v2, el bueno):** se sacó el concepto de "Magnet Range" por completo — ya no existe un radio máximo dentro del cual recién ahí empieza a atraer. Apenas el item termina de dispersarse, **siempre** va detrás del jugador sin importar la distancia (más lento si está lejos, pero garantizado que tarde o temprano llega, mismo `Magnet Speed`=6 de siempre). Ya no depende de que el jugador esté parado cerca en ningún momento particular — no hay forma de que un item quede "fuera de alcance" nunca más, sea cofre, goblin, o lo que sea. Aplica automáticamente a monedas, flechas y habilidades por igual (es la clase base de la que heredan los 3).

No hace falta tocar nada en el Editor — son valores de código y lógica interna. El campo `Magnet Range` que tenían asignado los 3 prefabs (`CoinPickup`, `ArrowPickup`, `Ability Pickup`) simplemente ya no existe, Unity lo va a ignorar solo sin que haga falta tocar nada a mano.

**Resuelto de verdad (2026-09-10):** después del arreglo v2 el problema seguía pasando en casos puntuales (Crossbow, Ráfaga de Huesos, y una vez confirmado con Daga Automática que el sprite SÍ llegaba por el imán pero la habilidad no se activaba). Se agregó logging temporal en `AbilityPickup.Collect()` y `Chest.DropAbility()` para diagnosticar — pero antes de terminar de investigar, el usuario identificó la causa real: **el cofre estaba puesto pegado a un hoyo (`Tilemap - Holes`) en el mapa**, y el item se dispersaba (`scatter`) encima del hoyo. No hay ningún código que destruya nada por caer en un hoyo (se revisó `PickupBase.cs`, `Arrow.cs`, `GoblinAI.cs` — el único manejo de "Hole" es que las flechas lo ignoran al volar y los goblins lo evitan al planear el camino, nada más), así que lo más probable es que el tile del hoyo se dibuje por encima del sprite del pickup (sorting order), tapándolo visualmente y dando la sensación de que "cayó adentro" — no era un bug de lógica en ningún momento. **Al mover el cofre lejos del hoyo, dejó de pasar.** El logging temporal ya se sacó (no hacía falta, era un problema de layout del nivel, no de código) — si en algún momento se vuelve a armar un cofre cerca de un hoyo/borde raro del mapa, tenerlo en cuenta antes de asumir que es un bug de nuevo.

## 4.86 Décima habilidad especial: Dash (activa, cooldown cortito de 3s, invencible durante el impulso)

**Cómo se desbloquea:** por cofre, igual que las otras 9.

**Cómo funciona (`Assets/Scripts/DashAbility.cs`, nuevo, va en el Player):**
- Tecla propia (**Espacio** por defecto), `Cooldown`=3s (pedido explícito) pero usos infinitos.
- Al activarla, el jugador sale disparado en la dirección hacia la que está mirando (`PlayerController.FacingDirection`, la misma que ya usan las Dagas Arrojadizas) — `Dash Distance`=3.5 en `Dash Duration`=0.18s, bastante más rápido que caminar (~6 veces la velocidad normal).
- **Es completamente invencible durante el impulso** (pedido explícito, "sin recibir daño como si se estuviera teletransportando"): se agregó `Health.IsInvulnerable` (nuevo, `TakeDamage` no hace nada mientras esté en true) y `DashAbility` lo prende justo antes de moverse y lo apaga apenas termina.
- El movimiento en sí lo maneja `PlayerController.StartDash(velocity, duration)` (nuevo) — tiene **más prioridad que el knockback** en el `FixedUpdate` del Player, así que nada lo interrumpe a mitad de camino (ni un golpe que de otra forma te empujaría).
- **Efecto visual ("como dash, no como teletransportación invisible"):** una estela de siluetas fantasma — copias translúcidas celestes del sprite actual del jugador, dejadas atrás a medida que avanza (`Ghost Count`=5), que se desvanecen solas.

**Falta en el Editor:**
1. En el **Player**, **Add Component → Dash Ability**.
2. Armá una fila más en el HUD (mismo patrón que las otras 9) con un ícono, y asignala a **Dash Hud Row**. Opcional: una `Image` tipo "Filled" para **Cooldown Fill Image**, y un **Button** con OnClick → `Dash Ability → TryActivate()` si querés poder activarlo con clic además de la tecla.
3. En el Prefab `AbilityPickup`, asigná **Dash Sprite** (opcional).
4. Probá: abrí cofres hasta que te toque (ahora hay 10 posibles), agarralo, y presioná **Espacio** rodeado de goblins atacándote — deberías salir disparado sin recibir daño, con una estela fantasma detrás, y poder repetirlo cada 3 segundos.

## 4.87 Habilidades 11 y 12: Hueso Rebotante y Ráfaga de Huesos (pasivas, comparten el mismo proyectil)

Las dos usan el mismo proyectil "Hueso" (`Assets/Scripts/BoneProjectile.cs`, nuevo, compartido) — la diferencia entre las dos habilidades es solo CÓMO y CUÁNDO se lanza, no cómo vuela.

**El hueso en sí (`BoneProjectile.cs`):**
- Vuela en línea recta y **rebota** contra goblins y contra obstáculos/paredes (capa "Obstacles", mismo precedente de chocar con paredes que ya tienen las Dagas Arrojadizas — ver 4.80/4.85). No usa física real de Unity (nada de Rigidbody2D dinámico ni `PhysicsMaterial2D`) para no empujar a los goblins por accidente ni pelear con su propio movimiento — en vez de eso, aproxima la normal de rebote con `Collider2D.ClosestPoint` y refleja la dirección a mano (`Vector2.Reflect`), mismo espíritu "manual" que el resto de las trayectorias de este juego.
- Cada vez que rebota (contra lo que sea) gasta un rebote de `Max Bounces`. Se destruye (con un fizzle de partículas, "perdiendo fuerza") apenas pasa lo que ocurra primero: **se le acaban los rebotes, o se le acaba el tiempo de vida** (`Max Lifetime`) — exactamente lo pedido.
- Después de pegarle a un goblin, ese mismo goblin queda "de descanso" 0.15s antes de poder volver a recibir daño de este hueso — evita golpes dobles si queda pegado rebotando encima suyo, pero no lo excluye para siempre (si el hueso vuelve a cruzarlo más tarde, sí le puede volver a pegar).
- Sprite generado por código (hueso de perro: barra + 4 nudillos redondos) si no le asignás uno propio.

**Hueso Rebotante (`BoneThrowAbility.cs`, nuevo):**
- Cada `Throw Cooldown`=2.5s (se acorta con "Carga Flecha"), si hay un goblin dentro de `Aim Search Radius`=5, le lanza UN hueso apuntado — mismo patrón de "sin objetivo no dispara, reintenta pronto" que los Meteoros Dirigidos.
- `Max Bounces`=6, bastante generoso porque es un solo hueso a la vez.

**Ráfaga de Huesos (`BoneBurstAbility.cs`, nuevo):**
- Cada `Burst Cooldown`=9s (se acorta con "Carga Flecha"), dispara **8 huesos en las 8 direcciones de un círculo completo (360°), uno por uno bien rápido** (`Interval Between Bones`=0.05s) — no apunta a nadie, siempre las 8 direcciones fijas (con un ángulo inicial al azar cada vez para que no sea siempre la misma "cruz"). No depende de que haya goblins cerca, es pura defensa de área.
- `Max Bounces`=3 (más bajo que el Hueso Rebotante a propósito — son 8 a la vez, no 1, así que el potencial total de golpes ya es alto de por sí).

**Daño** en las dos: `Min/Max Damage`=3-6, escala con "Daño Distancia" (`Damage Per Ranged Level Bonus`=0.4) igual que las demás, y pasa por `CritSystem.Roll`.

**Se agregaron a la lista de habilidades que se apagan durante la animación de muerte** (ver 4.77) — ambas son de disparo automático periódico, como la Lluvia de Meteoros/Meteoros Dirigidos.

**Falta en el Editor:**
1. En el **Player**, **Add Component → Bone Throw Ability** y **Add Component → Bone Burst Ability** (son 2 componentes separados).
2. (Opcional) Asignales un **Bone Sprite** propio a cada una si tenés uno — si no, usan el mismo hueso generado por código.
3. Armá 2 filas más en el HUD (mismo patrón que las demás) con un ícono cada una, y asignalas a **Bone Hud Row** / **Bone Burst Hud Row** respectivamente. Ninguna necesita barra de cooldown ni botón — son pasivas.
4. En el Prefab `AbilityPickup`, asigná **Hueso Rebotante Sprite** / **Rafaga De Huesos Sprite** (opcional).
5. Probá: abrí cofres hasta que te toquen (ahora hay 12 habilidades posibles en total), agarralas, y confirmá que el Hueso Rebotante le tira al goblin más cercano cada pocos segundos rebotando por el escenario, y que la Ráfaga de Huesos dispara 8 de golpe en todas direcciones cada 9s.

## 4.88 Ronda de Asalto — implementada, PERO encontré un bug viejo que la bloquea (falta un componente en el Editor)

**Cómo funciona (`RoundManager.cs`, `WaveManager.cs`, `GoblinAI.cs`, `Targetable.cs`):**
- Cada vez que arranca una ronda (`RoundManager.StartRound`), se tira el dado: `Assault Round Chance`=20% de que sea **Ronda de Asalto** (se vuelve a sortear en cada ronda, no es fijo por número — la ronda 3 puede tocar una vez y no tocar la próxima vez que la juegues).
- **Corregido tras probarlo (pedido explícito): la primera ronda de cada intento NUNCA es de asalto.** `StartRound` ahora recibe un `allowAssault` — el sorteo (20%) solo pasa en `HandleWaveCleared` (avanzar de ronda de verdad, después de limpiar la anterior). Arrancar el juego (`Start()`), presionar R, y volver a un checkpoint después de morir (`RestartAtRound`) siempre llaman `StartRound(round, allowAssault: false)` — así te encontrás la primera ronda del intento siempre normal, sin importar en qué número de ronda arranques. Resumir la MISMA ronda tras morir (`ResumeCurrentRound`, cuando no cambiás de ronda) ni siquiera vuelve a llamar `StartRound`, así que tampoco puede reencontrarse asalto de la nada ni perderlo a mitad de pelea.
- Si toca, aparece el aviso grande centrado **"¡RONDA DE ASALTO!"** — reusa el mismo `AbilityUnlockBanner` que ya usás para avisar habilidades desbloqueadas (`Show(mensaje)` es genérico, no hacía falta un componente de UI nuevo).
- `WaveManager.SetAssaultRound(bool)` guarda el estado, y cada goblin que se spawnea mientras esté en true recibe `GoblinAI.SetAssaultMode(true)` — así queda marcado para toda su vida (los goblins no sobreviven entre rondas, así que no hace falta "apagarlo" después).
- **Con `isAssaultMode` en true, el goblin ignora al jugador por completo**: en `GoblinAI.Update()`, la rama de targeting de asalto se evalúa ANTES que el aggro (el `else if (aggroTimer > 0f)` que normalmente fuerza perseguirte cuando le pegás) — así, aunque le hagas daño, nunca cambia de objetivo. Siempre va detrás del `Targetable.FindNearestEnergyCenter(...)` más cercano (método nuevo en `Targetable.cs`, filtra por tag `"EnergyCenter"` sobre la misma lista que ya usa `FindNearest`).

**⚠️ Bug viejo que encontré de paso, y que hay que arreglar para que esto (y la defensa del centro en general) funcione de verdad:** leí el `.unity` de la escena (mismo método de siempre: rastrear el GUID de `Targetable.cs` en el archivo de la escena) y **el único `Targetable` que existe en toda la escena está en el Player** — el `EnergyCenter` NO tiene el componente `Targetable`, ni en el prefab ni agregado a mano en la instancia de la escena. El propio PLAN.md (línea 88, de la Fase 3) decía "Player y EnergyCenter lo tienen" — pero en la escena real no es así. Esto significa que, hoy, **los goblins nunca atacan al centro de energía en ninguna ronda**, ni siquiera fuera de la Ronda de Asalto — `Targetable.FindNearest()` solo puede devolver al jugador porque es el único candidato que existe. La Ronda de Asalto queda con el código listo, pero sin nada que targetear hasta que se corrija esto (un goblin en modo asalto sin centro que atacar simplemente se queda parado quieto, por el chequeo de `currentTarget == null` que ya existía).

**Falta en el Editor (esto es lo que desbloquea todo):**
1. ✅ **Hecho** — confirmado directamente en `EnergyCenter.prefab`: ya tiene el componente `Targetable` agregado y habilitado.
2. Si tenés más de un centro de energía puesto en la escena (instancias sueltas, no todas desde el mismo prefab), repetí el paso 1 en cada una.
3. En el `Round Manager`, asigná **Screen Banner** si no se autocompleta solo (busca un `AbilityUnlockBanner` en la escena con `FindObjectOfType`, así que si ya tenés uno para las habilidades, no hace falta tocar nada acá).
4. Probá: dejá pasar rondas hasta que salga "¡RONDA DE ASALTO!" (20% por ronda, puede tardar unas cuantas) y confirmá que los goblins de esa ronda van derecho al centro de energía ignorándote, incluso si les disparás.

## 4.89 Habilidad 13: Tormenta Eléctrica (pasiva, primera con mejora propia dedicada en la tienda en vez de auto-escalar)

**Cómo funciona (`Assets/Scripts/LightningStormAbility.cs`, nuevo, va en el Player):**
- Cada `Cooldown`=15s (se acorta con "Carga Flecha", igual que las demás), si hay algún goblin visible en cámara, caen varios rayos del cielo sobre goblins **al azar** entre los visibles — no le pega a todos, solo a los que le toque en el sorteo (`PickRandomDistinct`, sin repetir el mismo goblin dos veces en la misma tormenta).
- **Cuántos rayos caen:** al azar entre `Min Bolts`=1 y un máximo que arranca en `Base Max Bolts`=2 — pedido explícito ("aleatorio entre 1 y 2" al principio). Cada rayo cae con un pequeño intervalo entre sí (`Min/Max Gap Between Bolts`=0.12-0.3s) para que se sienta como una tormenta y no un solo golpe instantáneo.
- **Visual — cae del cielo, no sale del jugador** (diferencia clave con la Flecha de Rayo): reusa el mismo dibujo de rayo (`LightningBoltFx`, zigzag con halo + núcleo), armando una "cadena" falsa de 2 puntos por rayo — un punto arriba y el goblin de verdad — así se ve cayendo desde arriba en vez de saltando horizontal entre goblins.

**Corregido tras probarla (bug real, no solo un pedido de estilo):** el radio fijo (11, centrado en el jugador) no tenía nada que ver con lo que la cámara realmente mostraba — si el jugador estaba en una punta del mapa y el goblin lejos, afuera de la vista, el rayo terminaba "naciendo" a mitad de la pantalla (el punto de cielo, a una altura fija sobre el goblin invisible, caía DENTRO de lo que sí se veía) y se perdía cayendo hacia un goblin que ni se veía. Se cambió todo el criterio:
- **A quién le puede tocar:** ya no es un radio — `FindGoblinsInView()` recorre todos los `GoblinAI` de la escena (`FindObjectsOfType`, barato porque se llama una sola vez cada ~15s) y filtra por `Camera.main.WorldToViewportPoint(...)`, con un margen de borde (`Viewport Edge Margin`=5%) para que un goblin justo cortado en el borde no cuente. Solo entran al sorteo los que la cámara está mostrando de verdad en ese instante.
- **De dónde cae cada rayo:** ya no es una altura fija sobre el goblin (`Fall Height`) — ahora es `Sky Margin Above Camera`=1.5 por ENCIMA del borde superior de lo que la cámara alcanza a ver ahora mismo (calculado con `cam.transform.position.y + cam.orthographicSize`, la cámara es ortográfica) — así el rayo siempre entra desde afuera de la pantalla, nunca aparece de la nada a mitad de la vista, sin importar dónde esté el goblin dentro de lo visible.
- **Daño** (`Min/Max Damage`=4-7 por rayo) escala con "Daño Distancia" igual que las demás (`Damage Per Ranged Level Bonus`=0.4), y pasa por `CritSystem.Roll` (lo hace `LightningBoltFx` internamente, mismo mecanismo que ya usaba la Flecha de Rayo).

**Cambio de arquitectura pedido — la primera habilidad con mejora propia en la tienda:** en vez de que el máximo de rayos suba solo (como el daño de todo lo demás, atado a "Daño Distancia"), se agregó **"Tormenta Eléctrica" como mejora nueva y separada en `Shop.cs`** — cada nivel comprado (`PlayerProgress.StormBoltPurchases`) le suma +1 al máximo de rayos por tormenta. Es el primer caso real de lo anotado en la sección 6, ítem 20 (las habilidades dejando de depender solo de las stats generales) — no se tocó ninguna de las 12 habilidades anteriores, esta es la primera hecha así desde cero.

**Cambio de infraestructura reutilizado:** `LightningBoltFx.PlayChain(...)` ahora acepta un `sourceName` opcional (por defecto `"Flecha de Rayo"`, para no romper el call site que ya existía en `Arrow.cs`) — la Tormenta Eléctrica pasa `"Tormenta Eléctrica"` en su lugar, así el número de daño y los logs de causa de muerte dicen la fuente correcta en vez de decir siempre "Flecha de Rayo".

**Falta en el Editor:**
1. En el **Player**, **Add Component → Lightning Storm Ability**.
2. Armá un botón más en la tienda (mismo patrón que "Suerte"/"Crítico" — costo, nivel X/10, pip bar) con su OnClick apuntando a **`Shop → BuyStormBolt()`**, y asignale los 3 campos nuevos del Shop (`Storm Bolt Cost Text`, `Storm Bolt Level Text`, `Storm Bolt Pip Bar`).
3. Armá una fila más en el HUD de habilidades (mismo patrón que las otras 12) con un ícono, y asignala a **Storm Hud Row**. No necesita barra de cooldown ni botón — es pasiva.
4. En el Prefab `AbilityPickup`, asigná **Tormenta Electrica Sprite** (opcional).
5. Probá: abrí cofres hasta que te toque (ahora hay 13 habilidades posibles), agarrala, y confirmá que cada ~15s caen 1-2 rayos del cielo sobre goblins al azar en pantalla — y que comprando "Tormenta Eléctrica" en la tienda empiezan a caer más.

## 4.90 Sexto tipo de flecha: Perforante (atraviesa goblins, se destruye contra paredes)

**Cómo funciona (`Assets/Scripts/Arrow.cs`, nuevo caso, `ArrowType.Perforante` = 6):**
- Daño directo normal (con `CritSystem.Roll`, escala con la ronda igual que las demás especiales) a CADA goblin que atraviesa — no solo al primero.
- **La diferencia está en `OnTriggerEnter2D`:** todas las demás flechas, al tocar un goblin, se destruyen ahí mismo (`hasHit = true; Destroy(gameObject);`). La Perforante es la única que NO hace eso — sigue de largo. El propio sistema de triggers de Unity ya evita pegarle dos veces al mismo goblin (`OnTriggerEnter2D` no vuelve a dispararse a menos que salga y vuelva a entrar en su collider), así que no hizo falta ningún `HashSet` de "ya golpeados".
- Se destruye igual que cualquier flecha contra una pared/obstáculo sólido (ese código ya existía, no se tocó), y si no choca con nada, "aterriza" normalmente al quedarse sin rango (`Land()`, sin cambios) — queda tirada en el piso para recogerla como cualquier otra.

**Reutiliza TODA la infraestructura de flechas especiales que ya existía** — mismo patrón que la de Hielo (4.84): `ArrowType.cs`, `PlayerAmmo.cs` (`PiercingAmmo`), `PlayerProgress.cs` (`PiercingArrowUnlocked`), `PlayerAttack.cs` (fila propia en el selector — mismos 8 lugares que las demás), `ArrowPickup.cs` (mensaje de desbloqueo), `Chest.cs` y `GoblinAI.cs` (puede salir de cofres o dropear al morir un goblin, ahora 6 tipos especiales posibles).

**Falta en el Editor:**
1. Armá una fila más en el selector de munición del HUD (mismo patrón que las demás) con ícono + número, y asignala a **Piercing Arrow Row** / **Piercing Ammo Text** / **Piercing Selected Highlight** en el `Player Attack`.
2. Agregá un botón "equipar Perforante" con `On Click() → Player Attack.SelectArrowType(6)`.
3. Probá: conseguila, equipala, y tirale a una fila de goblins uno detrás de otro — la misma flecha debería pegarles a todos en el camino hasta chocar con una pared o perderse de rango.

## 4.91 Séptimo tipo de flecha: Viento (poco daño, empujón grande en área — para despejar el camino)

**Cómo funciona (`Assets/Scripts/Arrow.cs`, nuevo caso, `ArrowType.Viento` = 7):**
- **Daño reducido a propósito** (`Wind Damage Multiplier`=0.5, la mitad de lo que pegaría una flecha normal con esa misma carga) — no está pensada para matar.
- **Empujón grande en área** (`Wind Push Radius`=2.2, `Wind Knockback Force`=20): a diferencia de la Explosiva (que empuja "hacia afuera" desde el centro del impacto, radial), acá **todos los goblins alcanzados salen volando en la MISMA dirección** — la que traía la flecha volando (`rb.velocity` en el momento del impacto). Se siente como una ráfaga de viento que atraviesa un pasillo entero y barre a todos los goblins hacia adelante, no como una explosión que los dispersa en todas direcciones.
- Solo el goblin golpeado directamente recibe daño (una vez, como cualquier flecha normal); el empujón sí alcanza a todos los que estén dentro del radio, golpeados o no.

**Reutiliza TODA la infraestructura de flechas especiales que ya existía** — mismo patrón que Hielo/Perforante: `ArrowType.cs`, `PlayerAmmo.cs` (`WindAmmo`), `PlayerProgress.cs` (`WindArrowUnlocked`), `PlayerAttack.cs` (fila propia en el selector, mismos 8 lugares), `ArrowPickup.cs` (mensaje de desbloqueo), `Chest.cs` y `GoblinAI.cs` (ahora 7 tipos especiales posibles).

**Falta en el Editor:**
1. Armá una fila más en el selector de munición del HUD con ícono + número, y asignala a **Wind Arrow Row** / **Wind Ammo Text** / **Wind Selected Highlight** en el `Player Attack`.
2. Agregá un botón "equipar Viento" con `On Click() → Player Attack.SelectArrowType(7)`.
3. Probá: pegale a un goblin en medio de un grupo — debería salir volando junto con los que tenga cerca, todos hacia el mismo lado (la dirección en la que ibas apuntando), con poco daño.

## 4.92 Habilidad 14: Aura de Espinas (pasiva, reactiva — sin cooldown ni Update propio de verdad)

**Cómo funciona (`Assets/Scripts/ThornsAuraAbility.cs`, nuevo, va en el Player):**
- A diferencia de TODAS las demás pasivas (que se disparan solas cada cierto tiempo), esta no tiene cooldown — se queda escuchando `Health.OnDamaged` del jugador (el mismo evento que ya usa `HitFeedback` para el flash rojo y el knockback) y reacciona en el momento exacto en que te pegan.
- Cuando el daño recibido vino de un golpe cuerpo a cuerpo de un goblin (`Health.LastDamageSourceName == "Goblin"` — descarta trampas, veneno, fuego, etc.), busca qué `GoblinAI` hay parado justo en la posición de donde vino el golpe (`Health.OnDamaged` ya manda esa posición exacta, porque `GoblinAI` pasa su propio `transform.position` al llamar `TakeDamage`) y le devuelve daño automáticamente.
- **Daño reflejado** (`Min/Max Damage`=2-4) escala con **"Daño Daga"** (`PlayerProgress.MeleeDamagePurchases`, `Damage Per Melee Level Bonus`=0.5) — es la primera habilidad que cuelga de esa stat en vez de "Daño Distancia", tal como se pidió. Pasa por `CritSystem.Roll`.
- Chispazo violeta en el goblin golpeado como feedback visual (`ArrowFx.Burst`).
- **No hace falta agregarla a `PlayerDeathHandler`** (a diferencia de las demás) — al morir, `Health.TakeDamage` ya se corta solo (`if (currentHealth <= 0) return;`), así que `OnDamaged` nunca vuelve a dispararse después de la muerte sin que haga falta apagar nada a mano.

**Falta en el Editor:**
1. En el **Player**, **Add Component → Thorns Aura Ability**.
2. Armá una fila más en el HUD (mismo patrón que las otras 13) con un ícono, y asignala a **Thorns Hud Row**. No necesita barra de cooldown ni botón — es pasiva y reactiva.
3. En el Prefab `AbilityPickup`, asigná **Aura De Espinas Sprite** (opcional).
4. Probá: abrí cofres hasta que te toque (ahora hay 14 habilidades posibles), agarrala, dejá que un goblin te pegue cuerpo a cuerpo, y confirmá que le devuelve daño automáticamente (y que sube si comprás "Daño Daga" en la tienda).

## 4.93 Habilidad 15: Orbe Orbital (pasiva, defensa de "anillo" a radio fijo)

**Cómo funciona (`Assets/Scripts/OrbitalOrbsAbility.cs`, nuevo, va en el Player):**
- `Orb Count`=3 esferas (subido de 2 tras pedirlo) giran sin parar alrededor del jugador a `Orbit Radius`=2.5, repartidas en partes iguales sobre el círculo (360°/cantidad), siempre activas mientras la habilidad esté desbloqueada — no tienen cooldown ni se "disparan", están ahí.
- **Pensado para poder subir la cantidad más adelante:** los orbes viven en un array (`GameObject[] orbs`), no en 2 campos sueltos — subir `Orb Count` en el Inspector alcanza para tener más, y el día que se quiera una mejora comprable en la tienda (mismo espíritu que "Tormenta Eléctrica" con la cantidad de rayos), solo hay que sumarle a `orbCount` desde código, no hace falta tocar el resto del script.
- **La regla clave, pedida explícitamente:** los orbes SOLO pueden golpear goblins que estén justo a esa distancia del jugador — un goblin que ya logró meterse más cerca (adentro del anillo) queda automáticamente a salvo de ellos, porque los orbes nunca viajan por adentro, solo por el borde exacto del círculo. Es una defensa de perímetro a propósito, no de área completa — para lo que se cuela adentro hace falta otra cosa (daga, dash, etc.).
- Pegan de a pulsos (`Damage Tick Interval`=0.4s) en vez de una sola vez por contacto, así un goblin parado justo en el borde recibe daño repetido mientras se quede ahí, no solo un golpe.
- **Daño** (`Min/Max Damage`=1-3 por pulso, por orbe) escala con **"Daño Daga"** (`Damage Per Melee Level Bonus`=0.3), igual que el Aura de Espinas — segunda habilidad que cuelga de esa stat en vez de "Daño Distancia". Pasa por `CritSystem.Roll`.
- Sprite generado por código (esfera con degradado blanco→gris, tintada del color que le pongas en `Orb Color`) si no le asignás uno propio.
- Al morir, los orbes desaparecen con el jugador (`OnDisable` los oculta) en vez de quedar flotando quietos alrededor de un cuerpo muerto — se agregó a la lista de habilidades que se apagan en `PlayerDeathHandler` (ver 4.77).

**Falta en el Editor:**
1. En el **Player**, **Add Component → Orbital Orbs Ability**.
2. Armá una fila más en el HUD (mismo patrón que las otras 14) con un ícono, y asignala a **Orbs Hud Row**. No necesita barra de cooldown ni botón — es pasiva y siempre está activa.
3. En el Prefab `AbilityPickup`, asigná **Orbe Orbital Sprite** (opcional).
4. Probá: abrí cofres hasta que te toque (ahora hay 15 habilidades posibles), agarrala, y confirmá que los 2 orbes giran alrededor tuyo dañando a los goblins que toquen el anillo — y que un goblin que ya está pegado a vos (más cerca que el radio) NO recibe daño de ellos.

## 4.94 Habilidad 16: Vampiro Acompañante (pasiva, primer "familiar" del juego)

**Cómo funciona (`Assets/Scripts/VampireCompanionAbility.cs`, nuevo, va en el Player):**
- Un familiar chico sigue de cerquita al jugador — no se pega instantáneamente a la posición, usa un `Follow Lerp Speed`=6 (un poco de retraso suave, como si "volara detrás") más un flotecito sinusoidal (`Bob Height`/`Bob Speed`) para que se sienta vivo aunque el sprite todavía no tenga animación de vuelo real. Se voltea (`flipX`) según hacia dónde esté mirando el jugador.
- Cada `Cast Cooldown`=2.5s (se acorta con "Carga Flecha", igual que las demás pasivas), si hay un goblin dentro de `Aim Search Radius`=7 (medido desde la posición del vampirito, no del jugador), le tira **una bola mágica** — vuelo recto, un solo impacto (mismo patrón que las Dagas Arrojadizas/Meteoros Dirigidos), con estela de partículas moradas y estallido al pegar.
- **Daño** (`Min/Max Damage`=2-4) escala con **"Daño Distancia"** (`Damage Per Ranged Level Bonus`=0.4), tal como se pidió explícitamente ("su daño aumentará también conforme el player mejore daño a distancia"). Pasa por `CritSystem.Roll`.
- Si no hay ningún goblin cerca, no tira nada y reintenta pronto, igual que los Meteoros Dirigidos/Hueso Rebotante.

**Sobre el sprite (pedido explícito — "hazlo tú, sencillo, sin animación, por lo pronto"):** generé un vampirito chico por código (murciélago/duende: cuerpo ovalado morado oscuro + un par de alas triangulares que se angostan hacia la punta + ojitos rojos) — mismo truco de siempre (`Texture2D`/`Sprite.Create`, sin depender de ningún archivo de arte). Vive en el campo `Vampire Sprite`, dejalo en **None** por ahora — el día que tengas un sprite (o spritesheet animado) de verdad, asignalo ahí y listo, no hace falta tocar código.

**Se agregó a la lista de habilidades que se apagan durante la animación de muerte** (ver 4.77) — el vampirito también desaparece con el jugador (`OnDisable` lo oculta) en vez de quedar flotando quieto.

**Falta en el Editor:**
1. En el **Player**, **Add Component → Vampire Companion Ability**.
2. Armá una fila más en el HUD (mismo patrón que las otras 15) con un ícono, y asignala a **Vampire Hud Row**. No necesita barra de cooldown ni botón — es pasiva.
3. En el Prefab `AbilityPickup`, asigná **Vampiro Acompanante Sprite** (opcional).
4. Probá: abrí cofres hasta que te toque (ahora hay 16 habilidades posibles), agarrala, y confirmá que el vampirito te sigue de cerca y le tira bolas mágicas solo a los goblins cercanos.

## 4.95 Bug: goblins empujados por la Flecha de Viento quedaban atascados dentro de una pared

**Causa (confirmada leyendo el prefab):** el `Rigidbody2D` del Goblin tiene `Collision Detection` en **Discrete** — con detección discreta, Unity solo revisa colisiones al principio y al final de cada paso de física, no el camino completo recorrido en el medio. Con un empujón lo bastante fuerte (el `Wind Knockback Force`=20 de la Flecha de Viento, ver 4.91, es el más alto de todas las habilidades hasta ahora), el goblin puede recorrer más distancia en un solo frame que el grosor de una pared delgada (las paredes del Tilemap), terminando del otro lado sin que el motor de física llegue a detectar el cruce — es un problema clásico de física ("tunneling"), no un bug de lógica en la flecha ni en `GoblinAI.ApplyKnockback`.

**Arreglo — Falta en el Editor (un solo cambio, en el `Rigidbody2D` del prefab `Assets/prefabs/enemies/Goblin.prefab`):** cambiar **Collision Detection** de **Discrete** a **Continuous** — así Unity revisa el camino completo (barrido) en vez de solo el punto final, y no se puede cruzar paredes delgadas de un salto sin importar qué tan fuerte sea el empujón.

No se tocó nada de código — es puramente una configuración de física del Rigidbody2D. Si después de este cambio se lo sigue viendo pasar, la Flecha de Viento tiene el knockback más alto del juego (20, contra 14 de la Explosiva) y se le podría bajar como respaldo.

## 4.96 Separar Menú y Tienda en dos paneles (base para poder agregar mejoras por habilidad, una por una)

**Por qué:** vas a ir agregando, de a una, una mejora comprable propia para cada una de las 16 habilidades especiales (cada una con lo suyo — ataque, disparos, velocidad, etc., como la cantidad de rayos que ya tiene la Tormenta Eléctrica). Para que quepan todas, la tienda necesita ser un panel grande y dedicado, separado del menú (Continuar/Empezar de Nuevo/Salir/estadísticas de Game Over), que antes vivían todos juntos apretados en el mismo panel.

**Cómo quedó en código (`Shop.cs`):**
- Campo nuevo: `Menu Panel` (además del `Shop Panel` que ya existía).
- **`Open()` ahora abre el MENÚ**, no la tienda — muestra `menuPanel` (Continuar/Empezar de Nuevo/Salir/estadísticas) y oculta `shopPanel`. El botón que ya tenías conectado a `Shop → Open()` **no hay que tocarlo**, sigue funcionando, solo que ahora te lleva al menú en vez de directo a la tienda.
- **`OpenShop()` (nuevo):** muestra `shopPanel` (las compras) y oculta `menuPanel`. Necesita un botón nuevo, típicamente uno "Tienda de Habilidades" adentro del menú.
- **`BackToMenu()` (nuevo):** vuelve del panel de la tienda al del menú, sin cerrar todo — para un botón "Volver" adentro de la tienda.
- `Continue()` y el `Escape` siguen cerrando TODO (`CloseAll()`, antes se llamaba `Close()` y solo apagaba `shopPanel` — ahora apaga los dos).
- Se sacó un `Debug.Log` de diagnóstico que había quedado old (de cuando se investigó un bug de Game Over hace un tiempo) — ya no hacía falta.

**Falta en el Editor (esto es trabajo de verdad, no un campo suelto):**
1. Duplicá o creá un GameObject nuevo para el **Menú** (`Menu Panel`) — puede ser el `shopPanel` actual renombrado, moviendo TODO lo que hoy tiene adentro que no sea "comprar una mejora": el texto de "Continuar"/"Empezar de Nuevo"/"Salir", los botones de recompra de ronda (`Buy Respawn...`), y el panel de estadísticas de Game Over.
2. Lo que quede — todos los botones de comprar mejoras (vida, velocidad, daño, daga x3, suerte, crítico, munición, y de acá en más las de habilidades) — se queda en (o se muda a) el `Shop Panel`, que ahora podés agrandar/reacomodar con más espacio libre.
3. En el componente `Shop` (GameObject `GameManager`), asigná el nuevo **Menu Panel**.
4. Agregá un botón **"Tienda de Habilidades"** adentro del menú, con `On Click() → Shop.OpenShop()`.
5. Agregá un botón **"Volver"** adentro de la tienda, con `On Click() → Shop.BackToMenu()` (opcional pero recomendado — si no, la única forma de salir de la tienda sería con Escape, que cierra todo de una).
6. Probá el flujo completo: morir → se abre el menú → tocar "Tienda de Habilidades" → se abre la tienda (menú se oculta) → "Volver" → vuelve al menú → "Continuar" → cierra todo y reanuda.

**Actualización (2026-09-10):** el botón "Desbloquear Nivel" (verde, antes ligado a `BuyNextLevel()`) se reutiliza ahora para abrir la tienda — el avance de nivel real va a ser jugando todas las rondas de un nivel y matando al boss, no comprándolo. Se sacó `UpdateNextLevelTexts()` (ya no le cambia el texto al botón con "Desbloquear Nivel X" ni el costo). **Falta en el Editor:** cambiá el `On Click()` de ese botón de `Shop.BuyNextLevel()` a `Shop.OpenShop()`. El método `BuyNextLevel()`, `Current Next Level Cost`, y los campos `Next Level Cost Text`/`Next Level Level Text` se dejaron sin tocar en el código (por si todavía los usás en otro lado o los querés sacar del todo más adelante) — avisame si querés que los borre del todo cuando se termine de definir cómo va a funcionar el avance de nivel real.

Con esto ya armado, seguimos agregando de a una las mejoras por habilidad que pediste (empezando por la que seguía en la lista) — cada una a su propio ritmo, sin apurar el resto.

## 4.97 Habilidades bloqueadas en la Tienda + ocultar el HUD de habilidades mientras la tienda/menú están abiertos

**1. Habilidades en la Tienda, con candado hasta conseguirlas (`Assets/Scripts/AbilityShopEntry.cs`, nuevo):**
- Un componente genérico, uno por cada fila de habilidad en la tienda — no hace falta escribir lógica nueva por habilidad. Tiene un dropdown **Ability Type** (elegís cuál de las 16 es esa fila) y dos grupos: **Locked Group** (candado/texto grisado, lo que le quieras poner visualmente) y **Unlocked Group** (donde van a ir los botones de mejora reales de esa habilidad, agregados de a uno a medida que se definan — mismo patrón que ya tiene la Tormenta Eléctrica).
- Prende uno u otro automáticamente según `AbilityPickup.IsUnlocked(abilityType)` — el mismo chequeo genérico que ya usan los cofres y el HUD, así que no hay ningún estado nuevo que mantener.

**2. El HUD de íconos de habilidades ya no se ve detrás de la tienda/menú:** se agregó `Abilities Hud` (nuevo campo en `Shop`) — un contenedor único que agrupa TODAS las filas de ícono del HUD (`Auto Dagger Hud Row`, `Boomerang Hud Row`, etc., las ~16). Se oculta apenas se abre el menú o la tienda, y vuelve a aparecer al cerrar todo (`Continue()`/Escape). Cada habilidad sigue prendiendo/apagando su propia fila con su lógica normal (`if (unlocked) hudRow.SetActive(true)`) — eso no cambió, solo que ahora vive adentro de un contenedor que la tienda puede tapar de un saque.

**Falta en el Editor:**
1. Creá un GameObject vacío nuevo en el Canvas (ej. `AbilitiesHud`), y arrastrale adentro TODAS las filas de ícono de habilidades que hoy están sueltas al mismo nivel que `MenuPanel`/`ShopPanel` (`Auto Dagger Hud Row`, `Boomerang Hud Row`, `Meteor Hud Row`, `Meteor2 Hud Row`, `Axe Hud Row`, `Dagers Hud Row`, `Triple Shot Hud Row`, `Crossbow Hud Row`, `Ventisca Hud Row`, `Dash Hud Row`, `Bone throw Hud Row`, `Bone burst Hud Row`, y las que falten — Tormenta Eléctrica, Aura de Espinas, Orbe Orbital, Vampiro). Ojo: moverlas de padre NO les cambia la posición en pantalla si mantenés el mismo `Anchor`/`Anchored Position` relativo, pero convendría verificarlo después de mover.
2. En el componente `Shop` (`GameManager`), asigná ese contenedor nuevo al campo **Abilities Hud**.
3. Para cada habilidad en la fila de la Tienda de Habilidades (los 16 íconos que se ven ahora sueltos en la captura): agregale el componente **Ability Shop Entry**, elegí su **Ability Type**, y armá/asigná un **Locked Group** (candado) y un **Unlocked Group** (vacío por ahora, ahí van los botones de mejora que se agreguen de a uno).
4. Probá: con una habilidad SIN conseguir, debería verse el candado; conseguila de un cofre, volvé a abrir la tienda, y debería cambiar solo al grupo desbloqueado (vacío todavía). Abrí la tienda/menú y confirmá que la fila de íconos del HUD desaparece, y que vuelve a aparecer al cerrar.

## 4.98 Primera mejora por habilidad de verdad: Boomerang — plantilla para las 15 restantes

**Reglas generales que se van a repetir en las 16** (definidas en esta pasada, versión final tras varias vueltas):
- Tope de **5 niveles**, no 10 — se usa un campo nuevo y compartido `Ability Max Upgrade Level`=5 en `Shop.cs` (los `TryLevelUp`/`UpdateCostText`/`UpdateLevelText` ahora tienen overloads que aceptan un tope custom, sin tocar las mejoras generales que siguen en 10).
- Más caras que las generales (bases ~30-35 con crecimiento 1.5, contra 10-20 con 1.3 de las generales).
- **Cada nivel tiene que notarse mucho** — nada de +5%, saltos grandes (25% por paso, o directamente sumar una unidad más de lo que sea).
- **El daño NUNCA es parte de estas mejoras** — se queda en "Daño Distancia" (o "Daño Daga" para las de cuerpo a cuerpo) de la tienda general, siempre.
- **No todas las 16 habilidades tienen mejora propia** — solo las que son un mecanismo genuinamente independiente. Las que en realidad son una variante de un sistema general ya existente (ejemplo: la Daga Automática, que reusa `PlayerMelee` tal cual — su daño y velocidad ya los cubren "Daño Daga"/"Velocidad Daga") **no llevan ninguna mejora propia**: su `Unlocked Group` en la Tienda de Habilidades va sin botones de compra (a lo mucho un texto informativo).
- **Un solo botón/track de compra por habilidad que sí aplica** — nunca 2 barras separadas. Si una habilidad necesita mejorar dos cosas a la vez (p. ej. cooldown y velocidad), esos efectos van **combinados en los mismos niveles**, no alternados ni en botones distintos.

**Boomerang — un solo track, `PlayerProgress.BoomerangUpgradePurchases`:**

| Nivel | Efecto |
|---|---|
| 1 | Cooldown -15% + Velocidad +25% |
| 2 | **+1 boomerang** (2 en total) |
| 3 | Cooldown -15% más + Velocidad +25% más (acumulado: cooldown -30%, velocidad +50%) |
| 4 | Cooldown -15% más + Velocidad +25% más (acumulado: cooldown -45%, velocidad +75%) |
| 5 | **+1 boomerang más** (3 en total) |

**Cómo se implementó (`BoomerangAbility.cs`):**
- `GetSpeedUpgradeSteps()` cuenta cuántos de los niveles 1/3/4 ya están comprados — ese mismo número alimenta tanto `GetEffectiveCooldown()` (`throwCooldown / (1 + steps × Cooldown Reduction Per Step)`, 0.15 por paso) como `GetVelocityMultiplier()` (`1 + steps × Velocity Bonus Per Step`, 0.25 por paso), así ambos suben siempre juntos en los mismos niveles, nunca por separado.
- `GetBoomerangCount()` sigue leyendo el mismo `BoomerangUpgradePurchases`: 1 de base, 2 desde el nivel 2, 3 desde el nivel 5.
- La "velocidad" no distorsiona la forma del gancho (`Max Radius`/`Sweep Degrees` no cambian) — divide `Loop Duration` y multiplica `Exit Speed` por el mismo multiplicador, así el mismo recorrido se completa más rápido sin verse raro.
- Lanzar más de un boomerang a la vez se resolvió con un **abanico**: los boomerangs extra salen con un offset de ángulo (`Multi Throw Angle Spread`=14°, centrado en 0) respecto a la dirección de siempre, cada uno con su propia coroutine totalmente independiente (mismo origen y velocidad, pero cada uno se guía y pega solo). El `bool isFlying` (bloqueaba un segundo lanzamiento mientras el boomerang volaba) se cambió por un contador `activeBoomerangs`, porque ahora puede haber más de uno volando a la vez del mismo lanzamiento.
- En `Shop.cs`: un solo grupo de campos (`boomerangUpgradeBaseCost`/`CostGrowth`/`CostText`/`LevelText`/`PipBar`) y un solo método `BuyBoomerangUpgrade()` que hace `TryLevelUp` + cobra + incrementa `PlayerProgress.BoomerangUpgradePurchases` — reemplazó por completo el diseño anterior de 2 botones separados (Carga/Ataque), que quedó descartado.

**Falta en el Editor:**
1. En la fila del Boomerang dentro de la Tienda de Habilidades (adentro de su `Unlocked Group`, ver 4.97), armá **un solo botón** (`On Click() → Shop.BuyBoomerangUpgrade()`) con su texto de costo/nivel y pip bar, asignados a los campos nuevos del `Shop` (`Boomerang Upgrade Cost/Level Text`/`Pip Bar`).
2. Probá: comprá los 5 niveles y confirmá que en el nivel 2 salen 2 boomerangs en abanico, en el nivel 5 salen 3, y que cooldown/velocidad suben juntos en los niveles 1, 3 y 4.

Con este patrón ya establecido (1 solo botón, tope 5, saltos grandes combinados, sin tocar daño, no todas las habilidades aplican), seguimos con la siguiente habilidad cuando quieras.

## 4.99 Segunda mejora por habilidad: Lluvia de Meteoros

Es la única de las 16 que es **activa** (tecla Q, cooldown fijo, sin depender de "Carga Flecha"), así que acá se pudo tocar más cosas que en el Boomerang: cooldown, densidad entre caídas, radio del área, velocidad de caída y área de impacto — todo menos el daño, que se confirmó (otra vez) que se queda siempre en "Daño Distancia"/"Daño Daga" de la tienda general, nunca en la mejora propia de la habilidad.

**`PlayerProgress.MeteorRainUpgradePurchases`** (track único):

| Nivel | Efecto |
|---|---|
| 1 | Cooldown -20% + Densidad (intervalo entre caídas) -30% |
| 2 | **+4 meteoritos** por lluvia (de 8-12 pasa a 12-16) |
| 3 | Cooldown -20% más + Densidad -30% más + Radio del área +20% |
| 4 | Velocidad de caída +30% (menos tiempo entre advertencia e impacto) + Área de impacto por meteorito +25% |
| 5 | **+4 meteoritos más** (de 12-16 pasa a 16-20) |

**Cómo se implementó (`MeteorRainAbility.cs`):**
- `GetCooldownDensitySteps()` cuenta cuántos de los niveles 1 y 3 están comprados — alimenta tanto `GetEffectiveCooldown()` como `GetGapMultiplier()`, así bajan siempre juntos.
- `GetAreaRadius()` (radio de toda la lluvia) y `GetFallDuration()`/`GetImpactRadius()` son bonos de una sola vez, activos desde el nivel 3 y 4 respectivamente (no van escalando por pasos como cooldown/densidad, porque solo se otorgan una vez).
- `GetMeteorCountBonus()` sigue el mismo patrón que el Boomerang: cuenta niveles 2 y 5 alcanzados, `× meteorCountBonusPerBigLevel` (4).
- El radio de impacto efectivo (`GetImpactRadius()`) se calcula una vez por meteorito y se pasa como parámetro tanto al círculo de advertencia (`CreateWarningRing`/`AnimateWarningRing`) como al cálculo de daño (`DealDamage`), para que el círculo que ves en el piso siempre coincida con el área real que va a explotar.
- La barra de cooldown del HUD (`cooldownFillImage`) ahora usa `GetEffectiveCooldown()` como denominador, no el cooldown base, para que se vea acorde a las mejoras compradas.

**Falta en el Editor:**
1. En la fila de Lluvia de Meteoros dentro de la Tienda de Habilidades, armá un solo botón (`On Click() → Shop.BuyMeteorRainUpgrade()`) con su texto de costo/nivel y pip bar, asignados a `Meteor Rain Upgrade Cost/Level Text` / `Pip Bar` del `Shop`.
2. Probá: activá la lluvia (Q) en cada nivel y confirmá que en el nivel 2 caen más meteoritos (12-16), en el nivel 3 el área cubre más terreno y el cooldown/intervalo bajan más, en el nivel 4 caen más rápido y explotan en un área más grande, y en el nivel 5 caen 16-20 meteoritos por uso.

## 5.00 Tercera mejora por habilidad: Hacha Voladora

Es una pasiva normal (dispara sola, cooldown atado a "Carga Flecha" antes de esto), así que se pudo desligar cooldown + velocidad de lanzamiento (alcance/altura) igual que el Boomerang, y además sumarle distancia máxima, radio de golpe y hasta la precisión de a qué lado apunta — todo menos el daño, que se queda en "Daño Distancia" (confirmado otra vez).

**`PlayerProgress.FlyingAxesUpgradePurchases`** (track único):

| Nivel | Efecto |
|---|---|
| 1 | Cooldown -15% + Velocidad de lanzamiento +20% + Precisión de lado +10pp |
| 2 | **+1 hacha** por lanzamiento (de 2 pasa a 3) |
| 3 | Cooldown -15% más (acum. -30%) + Velocidad +20% más (acum. +40%) |
| 4 | Cooldown -15% más (acum. -45%) + Velocidad +20% más (acum. +60%) + Distancia máxima +30% + Radio de golpe +25% |
| 5 | **+2 hachas más** (de 3 pasa a 5) |

**Cómo se implementó (`FlyingAxesAbility.cs`):**
- `GetCooldownVelocitySteps()` cuenta niveles 1/3/4 (igual patrón que el Boomerang) — alimenta `GetEffectiveCooldown()` y `GetVelocityMultiplier()` juntos, así el cooldown llega a -45% acumulado justo en el nivel 4.
- La velocidad se aplica multiplicando `horizontalSpeed`/`verticalSpeed` (el rango aleatorio de lanzamiento) por `GetVelocityMultiplier()` — más alcance y más altura sin tocar la gravedad.
- `GetPreferredSideChance()`, `GetMaxFallDistance()` y `GetHitRadius()` son bonos de una sola vez (niveles 1 y 4 respectivamente), no escalan por pasos.
- `GetAxeCount()` reemplaza el viejo "siempre 2 hachas": 2 de base, +1 al nivel 2, +2 más al nivel 5 (total 5) — pedido explícito del usuario en vez del +1/+1 simétrico que se usó en Boomerang/Meteoros.
- `ThrowBothRoutine` se generalizó a `ThrowAllRoutine`, que lanza `GetAxeCount()` hachas en fila con el mismo stagger aleatorio de antes, en vez de estar hardcodeado a 2.

**Falta en el Editor:**
1. En la fila de Hacha Voladora dentro de la Tienda de Habilidades, armá un solo botón (`On Click() → Shop.BuyFlyingAxesUpgrade()`) con su texto de costo/nivel y pip bar, asignados a `Flying Axes Upgrade Cost/Level Text` / `Pip Bar` del `Shop`.
2. Probá: en el nivel 2 deberían salir 3 hachas por lanzamiento, en el nivel 4 el cooldown debería sentirse notablemente más corto y las hachas llegar más lejos, y en el nivel 5 deberían salir 5 hachas de una.

## 5.01 Cuarta mejora por habilidad: Dagas Arrojadizas

Es prácticamente un primo del Meteoro Dirigido (apunta al mouse, línea recta, un solo golpe por daga), así que se aplicó la misma plantilla de cooldown+velocidad, sumándole también el intervalo entre dagas (como la "densidad" de la Lluvia de Meteoros) y distancia/radio de golpe (como Hacha Voladora) — sin tocar el daño.

**`PlayerProgress.ThrowingDaggersUpgradePurchases`** (track único):

| Nivel | Efecto |
|---|---|
| 1 | Cooldown -15% + Velocidad +20% + Intervalo entre dagas -30% |
| 2 | **+1 daga** por lanzamiento (de 2-3 pasa a 3-4) |
| 3 | Cooldown -15% más (acum. -30%) + Velocidad +20% más (acum. +40%) + Intervalo -30% más (acum. -50%) |
| 4 | Cooldown -15% más (acum. -45%) + Velocidad +20% más (acum. +60%) + Distancia máxima +30% + Radio de golpe +25% |
| 5 | **+2 dagas más** (de 3-4 pasa a 5-6) |

**Cómo se implementó (`ThrowingDaggersAbility.cs`):**
- `GetCooldownVelocitySteps()` (niveles 1/3/4) alimenta cooldown y velocidad juntos, igual patrón que Hacha Voladora/Boomerang.
- `GetIntervalMultiplier()` es un conteo aparte que solo llega hasta el nivel 3 (2 pasos) — el intervalo entre dagas no sigue bajando en el nivel 4, ahí entran distancia/radio en su lugar.
- `GetMaxTravelDistance()`/`GetHitDetectRadius()` son bonos de una sola vez desde el nivel 4, igual que en Hacha Voladora.
- `GetDaggerCountBonus()`: +1 en el nivel 2, +2 más en el nivel 5 (asimétrico, a pedido del usuario, en vez del +1/+1 simétrico de Boomerang/Meteoros/Hacha).
- La velocidad se aplica multiplicando `daggerSpeed` antes de calcular el recorrido de cada daga; distancia y radio de golpe efectivos se calculan una vez por lanzamiento y se pasan como parámetro a `SingleDaggerRoutine`/`FindGoblinAt`, igual que en Lluvia de Meteoros/Hacha Voladora.

**Falta en el Editor:**
1. En la fila de Dagas Arrojadizas dentro de la Tienda de Habilidades, armá un solo botón (`On Click() → Shop.BuyThrowingDaggersUpgrade()`) con su texto de costo/nivel y pip bar, asignados a `Throwing Daggers Upgrade Cost/Level Text` / `Pip Bar` del `Shop`.
2. Probá: en el nivel 2 deberían salir 3-4 dagas por lanzamiento, en el nivel 4 el cooldown/velocidad deberían notarse mucho y las dagas llegar más lejos con más radio de golpe, y en el nivel 5 deberían salir 5-6 dagas de una.

## 5.02 Quinta mejora por habilidad: Meteoros Dirigidos

Se retomó el diseño que se había quedado a medio camino en 4.99 (nos desviamos hacia la regla del daño). Misma plantilla que el Boomerang: cooldown y velocidad combinados en 1/3/4, cantidad de meteoritos como salto grande — sin tocar el daño (se confirmó otra vez que se queda en "Daño Distancia").

**`PlayerProgress.DirectedMeteorsUpgradePurchases`** (track único):

| Nivel | Efecto |
|---|---|
| 1 | Cooldown -15% + Velocidad de vuelo +20% |
| 2 | **+1 meteorito** por ráfaga (de 2-5 pasa a 3-6) |
| 3 | Cooldown -15% más (acum. -30%) + Velocidad +20% más (acum. +40%) |
| 4 | Cooldown -15% más (acum. -45%) + Velocidad +20% más (acum. +60%) |
| 5 | **+2 meteoritos más** (de 3-6 pasa a 5-8) |

**Cómo se implementó (`DirectedMeteorsAbility.cs`):** mismo patrón que Hacha Voladora/Dagas — `GetCooldownVelocitySteps()` (niveles 1/3/4) alimenta cooldown y velocidad juntos; `GetMeteorCountBonus()` cuenta niveles 2 y 5 (asimétrico: +1 luego +2, a pedido del usuario); la velocidad se aplica multiplicando `meteorSpeed` antes de calcular el recorrido de cada meteorito.

**Falta en el Editor:**
1. En la fila de Meteoros Dirigidos dentro de la Tienda de Habilidades, armá un solo botón (`On Click() → Shop.BuyDirectedMeteorsUpgrade()`) con su texto de costo/nivel y pip bar, asignados a `Directed Meteors Upgrade Cost/Level Text` / `Pip Bar` del `Shop`.
2. Probá: en el nivel 2 deberían salir 3-6 meteoritos por ráfaga, en el nivel 4 el cooldown/velocidad deberían notarse mucho, y en el nivel 5 deberían salir 5-8 meteoritos de una.

## 5.03 Sexta y séptima mejora por habilidad: Hueso Rebotante y Ráfaga de Huesos

De paso se decidió (a pregunta del usuario) que **Daga Automática y Crossbow Automático NO llevan mejora propia**: la Daga Automática reusa 100% `PlayerMelee.Attack()` (mismo rango/cooldown/daño que el ataque manual, sin ningún parámetro exclusivo), y el Crossbow Automático solo tiene su tiempo de recarga como parámetro propio, que el usuario prefiere seguir controlando con "Carga Flecha" en vez de crear una mejora dedicada para eso solo. Sus filas en la Tienda de Habilidades quedan sin botones de compra en el `Unlocked Group`.

**Hueso Rebotante** (apunta a un goblin, como Meteoros Dirigidos) — **`PlayerProgress.BoneThrowUpgradePurchases`**:

| Nivel | Efecto |
|---|---|
| 1 | Cooldown -15% + Velocidad +20% |
| 2 | **+1 hueso** por lanzamiento (2 en total) |
| 3 | Cooldown -15% más (acum. -30%) + Velocidad +20% más (acum. +40%) |
| 4 | Cooldown -15% más (acum. -45%) + Velocidad +20% más (acum. +60%) + Rebotes +3 (de 6 a 9) + Radio de golpe +25% |
| 5 | **+1 hueso más** (3 en total) |

Se convirtió el lanzamiento de un solo `ThrowBone()` directo a una coroutine `ThrowSequenceRoutine` que reparte "count" huesos en abanico (`GetAngleOffsets`, mismo helper que el Boomerang/Hacha) con un retraso al azar entre cada uno, igual que las Dagas Arrojadizas.

**Ráfaga de Huesos** (burst en área, como Lluvia de Meteoros) — **`PlayerProgress.BoneBurstUpgradePurchases`**:

| Nivel | Efecto |
|---|---|
| 1 | Cooldown -15% + Densidad (intervalo entre huesos) -30% |
| 2 | **+4 huesos** (de 8 a 12 — círculo más denso) |
| 3 | Cooldown -15% más (acum. -30%) + Densidad -30% más (acum. -50%) |
| 4 | Velocidad +25% + Rebotes +2 (de 3 a 5) + Radio de golpe +25% |
| 5 | **+4 huesos más** (de 12 a 16) |

**Falta en el Editor:**
1. En las filas de Hueso Rebotante y Ráfaga de Huesos, armá un botón cada una (`On Click() → Shop.BuyBoneThrowUpgrade()` / `Shop.BuyBoneBurstUpgrade()`) con su texto de costo/nivel y pip bar, asignados a `Bone Throw Upgrade Cost/Level Text`/`Pip Bar` y `Bone Burst Upgrade Cost/Level Text`/`Pip Bar` del `Shop`.
2. En las filas de Daga Automática y Crossbow Automático, dejá el `Unlocked Group` sin botones (o con un texto tipo "Sin mejoras" si querés dejarlo explícito).
3. Probá: Hueso Rebotante debería lanzar 2 huesos en abanico al nivel 2 y 3 al nivel 5; Ráfaga de Huesos debería verse notablemente más densa (12 y luego 16 huesos) en los niveles 2 y 5.

## 5.04 Octava y novena mejora por habilidad: Tormenta Eléctrica y Orbe Orbital

**Tormenta Eléctrica ya tenía una mejora vieja** (`PlayerProgress.StormBoltPurchases`, hasta 10 niveles, solo subía la cantidad de rayos, nunca se conectó en el Editor) de antes de establecer el sistema actual — se **reemplazó por completo** por el nuevo sistema de 5 niveles/un botón. `Shop.BuyStormBolt()` y todos sus campos (`stormBoltBaseCost`, etc.) se eliminaron.

**Tormenta Eléctrica** (rayos caen sobre goblins visibles al azar, sin "velocidad de vuelo" propia) — **`PlayerProgress.LightningStormUpgradePurchases`**:

| Nivel | Efecto |
|---|---|
| 1 | Cooldown -15% + Densidad (intervalo entre rayos) -30% |
| 2 | **+2 rayos máximos** (de 2 a 4) |
| 3 | Cooldown -15% más (acum. -30%) + Densidad -30% más (acum. -50%) |
| 4 | Margen de borde de pantalla -60% (alcanza a golpear goblins más cerca del borde de la vista) |
| 5 | **+2 rayos máximos más** (de 4 a 6) |

**Orbe Orbital** (anillo persistente, sin cooldown propio — se usó la frecuencia de daño como equivalente de "cooldown" y la velocidad de giro como equivalente de "velocidad") — **`PlayerProgress.OrbitalOrbsUpgradePurchases`**:

| Nivel | Efecto |
|---|---|
| 1 | Frecuencia de daño +25% (golpea más seguido) + Velocidad de giro +25% |
| 2 | **+1 orbe** (de 3 a 4) |
| 3 | Frecuencia +25% más (acum.) + Velocidad de giro +25% más (acum.) |
| 4 | Frecuencia +25% más (acum.) + Velocidad +25% más (acum.) + Radio de golpe +25% |
| 5 | **+2 orbes más** (de 4 a 6) |

**Cómo se implementó (`OrbitalOrbsAbility.cs`):** el array de orbes ahora se crea de entrada al máximo posible (`orbCount` + ambos bonos) en `Awake()`, y `Update()` activa/desactiva de a uno según `GetEffectiveOrbCount()` en vez de recrear el array — así subir de nivel en pleno juego no rompe nada.

**Falta en el Editor:**
1. Reemplazá cualquier wiring viejo de "Storm Bolt" (si llegaste a conectar algo) por un botón nuevo `On Click() → Shop.BuyLightningStormUpgrade()`, con costo/nivel/pip bar en `Lightning Storm Upgrade Cost/Level Text`/`Pip Bar`.
2. En la fila de Orbe Orbital, armá un botón (`On Click() → Shop.BuyOrbitalOrbsUpgrade()`) con costo/nivel/pip bar en `Orbital Orbs Upgrade Cost/Level Text`/`Pip Bar`.
3. Probá: Tormenta Eléctrica debería notarse en cooldown/densidad hasta el nivel 3, alcanzar goblins más cerca del borde en el nivel 4, y caer hasta 6 rayos en el nivel 5; Orbe Orbital debería pulsar más rápido y girar más rápido hasta el nivel 4, y terminar con 6 orbes en el nivel 5.

## 5.05 Décima mejora por habilidad: Vampiro Acompañante (y Aura de Espinas confirmada sin mejora)

**Aura de Espinas queda sin mejora propia** (decisión del usuario) — su fila en la Tienda de Habilidades no lleva botones de compra en el `Unlocked Group`.

**Vampiro Acompañante** (bola mágica recta al goblin más cercano, muy parecido al Hueso Rebotante) — **`PlayerProgress.VampireCompanionUpgradePurchases`**:

| Nivel | Efecto |
|---|---|
| 1 | Cooldown -15% + Velocidad +20% |
| 2 | **+1 bola** por lanzamiento (2 en total) |
| 3 | Cooldown -15% más (acum. -30%) + Velocidad +20% más (acum. +40%) |
| 4 | Cooldown -15% más (acum. -45%) + Velocidad +20% más (acum. +60%) + Distancia máxima +30% + Radio de golpe +25% |
| 5 | **+2 bolas más** (4 en total) |

Se convirtió `CastBolt()` de una llamada directa a una coroutine `CastSequenceRoutine` que reparte "count" bolas en abanico (mismo `GetAngleOffsets` que el Hueso Rebotante) con retraso al azar entre cada una.

**Falta en el Editor:**
1. En la fila de Vampiro Acompañante, armá un botón (`On Click() → Shop.BuyVampireCompanionUpgrade()`) con costo/nivel/pip bar en `Vampire Companion Upgrade Cost/Level Text`/`Pip Bar`.
2. En la fila de Aura de Espinas, dejá el `Unlocked Group` sin botones.
3. Probá: al nivel 2 deberían salir 2 bolas en abanico, al nivel 4 el cooldown/velocidad deberían notarse mucho y la bola llegar más lejos, y al nivel 5 deberían salir 4 bolas de una.

**Recordatorio de funciones de compra ya implementadas (una por habilidad, todas en `Shop.cs`):** `BuyBoomerangUpgrade`, `BuyMeteorRainUpgrade`, `BuyFlyingAxesUpgrade`, `BuyThrowingDaggersUpgrade`, `BuyDirectedMeteorsUpgrade`, `BuyBoneThrowUpgrade`, `BuyBoneBurstUpgrade`, `BuyLightningStormUpgrade`, `BuyOrbitalOrbsUpgrade`, `BuyVampireCompanionUpgrade`, `BuyIceBlizzardUpgrade`.

## 5.06 Undécima mejora por habilidad: Ventisca Helada (y Disparo Triple confirmada sin mejora)

**Disparo Triple queda sin mejora propia** (decisión del usuario) — su fila en la Tienda de Habilidades no lleva botones de compra.

**Ventisca Helada NO hace daño** (es puro control de grupo), así que acá no aplica la regla de "el daño se queda en la stat general" — hay margen en cooldown, radio, y las dos duraciones del congelamiento. Se usó el radio como el salto grande (cubrir mucho más terreno se siente dramático) y cooldown+rampa combinados en los niveles normales — **`PlayerProgress.IceBlizzardUpgradePurchases`**:

| Nivel | Efecto |
|---|---|
| 1 | Cooldown -15% + Rampa de congelamiento -20% (se congelan más rápido) |
| 2 | **Radio +25%** |
| 3 | Cooldown -15% más (acum. -30%) + Rampa -20% más (acum. -40%) |
| 4 | Tiempo congelado +40% |
| 5 | **Radio +25% más** (acum. +50%) + Tiempo congelado +10% más (acum. +50%) |

**Cómo se implementó (`IceBlizzardAbility.cs`):** `GetCooldownRampSteps()` (niveles 1/3) alimenta cooldown y rampa juntos; `GetRadius()` y `GetFreezeHoldDuration()` acumulan bonos de niveles específicos (2+5 para radio, 4+5 para tiempo congelado) en vez de "steps" continuos, ya que no son bonos que se repitan en niveles consecutivos. Los valores efectivos se calculan una sola vez en `TryActivate()` y se pasan como parámetro a `FreezeGoblinsInRange`/`FogRoutine`/`SnowfallRoutine`, para que el círculo de neblina, la nevada y el freeze real siempre coincidan.

**Falta en el Editor:**
1. En la fila de Ventisca Helada, armá un botón (`On Click() → Shop.BuyIceBlizzardUpgrade()`) con costo/nivel/pip bar en `Ice Blizzard Upgrade Cost/Level Text`/`Pip Bar`.
2. En la fila de Disparo Triple, dejá el `Unlocked Group` sin botones.
3. Probá: al nivel 2 el área debería verse notablemente más grande, al nivel 4 los goblins deberían quedar congelados mucho más tiempo, y al nivel 5 el radio y el tiempo congelado deberían sumar sus bonos acumulados.

## 5.07 Se reconsidera la Daga Automática: ahora SÍ tiene mejora propia

Se volvió sobre la decisión de 4.98/5.03 (que decía que la Daga Automática no aplicaba porque reusaba 100% el ataque manual) — a pedido del usuario, ahora la Daga Automática tiene su propia mejora de 5 niveles, **desligada por completo** del ataque manual y de sus stats generales ("Daño Daga"/"Velocidad Daga"/"Rango Daga").

**`PlayerProgress.AutoDaggerUpgradePurchases`** (track único):

| Nivel | Efecto |
|---|---|
| 1 | Cooldown -15% + Rango +20% |
| 2 | **Ángulo del cono +65°** (de 55° a 120° — barre mucho más terreno) |
| 3 | Cooldown -15% más (acum. -30%) + Rango +20% más (acum. +40%) |
| 4 | Cooldown -15% más (acum. -45%) + Rango +20% más (acum. +60%) |
| 5 | **Ángulo del cono a 360°** — deja de ser un cono, golpea en cualquier dirección alrededor |

**Cómo se implementó (`PlayerMelee.cs`):** se separó el ataque en dos "carriles" totalmente independientes:
- **Manual** (clic derecho): sigue usando `attackRange`/`attackAngle`/`attackCooldown` y su propio `cooldownTimer`, gobernados como siempre por "Daño Daga"/"Velocidad Daga"/"Rango Daga" (`IncreaseRange`/`IncreaseAttackSpeed`, sin cambios).
- **Automático**: nuevos campos propios `autoAttackRange`/`autoAttackAngle`/`autoAttackCooldown` y su propio `autoCooldownTimer`, gobernados únicamente por esta mejora nueva.
- Ambos comparten un único método `PerformAttack(aim, range, angle)` (antes `Attack(aim)`, que leía los campos compartidos directo) — ahora recibe range/angle como parámetro, así cada carril le pasa los suyos. Un ángulo de 360° no necesita ningún caso especial: `Vector2.Angle` nunca da más de 180°, así que la condición `> angle * 0.5f` nunca descarta a nadie y termina golpeando en cualquier dirección solo.
- El arco visual de rango (`UpdateRangeArc`) se quedó sin cambios, sigue mostrando el área del ataque MANUAL nomás (igual que antes) — la Daga Automática nunca tuvo su propio indicador visual.

**Falta en el Editor:**
1. En la fila de Daga Automática, armá un botón (`On Click() → Shop.BuyAutoDaggerUpgrade()`) con costo/nivel/pip bar en `Auto Dagger Upgrade Cost/Level Text`/`Pip Bar`.
2. Probá: con la Daga Automática desbloqueada, subí los 5 niveles y confirmá que el cono se agranda en el nivel 2, y que en el nivel 5 pega a goblins que estén detrás tuyo (360°) sin que el ataque manual (clic derecho) se vea afectado en nada.

## 5.08 Se reconsidera el Disparo Triple: ahora SÍ tiene mejora propia

También se volvió sobre la decisión de 5.06 (Disparo Triple sin mejora) — a pedido del usuario, se le buscó una idea creativa ya que esta habilidad es un caso especial: **no tiene cooldown propio** (se dispara junto con el arco de siempre, gobernado por "Carga Flecha"), así que no hay de dónde sacar el patrón de "cooldown+velocidad" que usan casi todas las demás. Entre 3 ideas propuestas (más flechas, "se vuelve escopeta" con retraso entre flechas, o cada flecha extra de un elemento distinto), el usuario eligió la más directa: **cada nivel simplemente suma 2 flechas más al abanico**.

**`PlayerProgress.TripleShotUpgradePurchases`** (track único):

| Nivel | Cantidad de flechas |
|---|---|
| 0 (sin comprar) | 3 (comportamiento original) |
| 1 | 5 |
| 2 | 7 |
| 3 | 9 |
| 4 | 11 |
| 5 | 13 |

Todas gastan la MISMA 1 munición de siempre, sin tocar el daño. El ángulo entre flechas adyacentes (`Triple Shot Spread Angle Degrees`, 12° por defecto) se queda fijo — como hay más flechas, el abanico total se ve más ancho solo, sin necesidad de otro parámetro.

**Cómo se implementó (`PlayerAttack.cs`):** se agregó `GetTripleShotArrowCount()` (`tripleShotBaseArrowCount + tripleShotArrowCountBonusPerLevel × nivel`) y un helper `GetAngleOffsets(count, spreadDegrees)` (mismo patrón que Boomerang/Hacha Voladora) que reparte "count" flechas simétricas alrededor de la dirección apuntada. El bloque fijo de 3 `SpawnArrow` se reemplazó por un `foreach` sobre esos offsets.

**Falta en el Editor:**
1. En la fila de Disparo Triple, armá un botón (`On Click() → Shop.BuyTripleShotUpgrade()`) con costo/nivel/pip bar en `Triple Shot Upgrade Cost/Level Text`/`Pip Bar`.
2. Probá: con Disparo Triple desbloqueado, cada disparo normal debería salir con más flechas a medida que subís de nivel, hasta 13 en el nivel 5, gastando siempre 1 sola munición.

## 5.09 Se reconsidera el Crossbow Automático: ahora SÍ tiene mejora propia

Tercera reconsideración de la tanda (después de Daga Automática y Disparo Triple) — el Crossbow pasa de "recarga controlada por Carga Flecha, sin mejora propia" a tener su propia mecánica: una **recámara** que puede guardar más de un disparo listo, convirtiéndose de a poco en una ballesta repetidora.

**`PlayerProgress.CrossbowUpgradePurchases`** (track único):

| Nivel | Efecto |
|---|---|
| 1 | Recarga -15% (desligada de "Carga Flecha") |
| 2 | **Recámara +1** (2 disparos seguidos antes de recargar) |
| 3 | Recarga -15% más (acum. -30%) |
| 4 | Recarga -15% más (acum. -45%) |
| 5 | **Recámara +1 más** (3 disparos seguidos antes de recargar) |

**Cómo se implementó (`PlayerAttack.cs`):** nuevo campo de estado `chamberedShots` (disparos guardados) reemplaza la lógica de "listo/recargando" binaria. Mientras `chamberedShots > 0`, cada clic dispara a máxima potencia y descuenta uno, sin arrancar la recarga — recién cuando llega a 0 empieza `crossbowReloadTimer`, y al completarse rellena la recámara ENTERA de una sola vez (no de a un disparo). `GetMagazineSize()` calcula el tamaño según el nivel (1/2/3), y `GetCrossbowReloadSteps()` (niveles 1/3/4) sigue el mismo patrón de "steps" que las demás habilidades para la recarga.

**Falta en el Editor:**
1. En la fila de Crossbow Automático, armá un botón (`On Click() → Shop.BuyCrossbowUpgrade()`) con costo/nivel/pip bar en `Crossbow Upgrade Cost/Level Text`/`Pip Bar`.
2. Probá: con Crossbow desbloqueado, en el nivel 2 deberías poder disparar 2 veces seguidas sin esperar recarga, y en el nivel 5, 3 veces seguidas — la recarga (más corta con cada nivel) solo debería arrancar después de gastar toda la recámara.

## 5.10 Se reconsidera el Aura de Espinas: ahora SÍ tiene mejora propia (y agrega una mecánica nueva)

Cuarta reconsideración de la tanda. Idea del propio usuario: en vez de solo reflejar daño al atacante (como hace hoy, sin cambios), la mejora agrega una **ráfaga de espinas en 360°** que golpea a OTROS goblins cercanos cada vez que te pegan — convierte el "reflejo a uno" en una verdadera aura de área.

**`PlayerProgress.ThornsAuraUpgradePurchases`** (track único):

| Nivel | Efecto |
|---|---|
| 1 | **Desbloquea la Ráfaga de Espinas**: cada vez que un goblin te golpea cuerpo a cuerpo (además del reflejo de siempre a ÉL), salen 6 espinas en 360° golpeando a cualquier OTRO goblin cercano. Cooldown interno de 1s entre ráfagas. |
| 2 | **+4 espinas** (10 en total) |
| 3 | Cooldown interno de la ráfaga -40% |
| 4 | Radio de golpe +25% + Distancia +30% |
| 5 | **+4 espinas más** (14 en total) |

**Cómo se implementó:**
- El reflejo al atacante original (`HandleDamaged`) no cambió en nada — sigue igual, sin mejora.
- La ráfaga nueva (`TryFireSpineBurst`) reutiliza **`BoneProjectile`** (el mismo proyectil del Hueso Rebotante/Ráfaga de Huesos) pero con `maxBounces = 0` — se destruye en el primer golpe, sin rebotar, para diferenciarse del Hueso.
- Se le agregó a `BoneProjectile.Launch(...)` un parámetro opcional nuevo `sourceLabel = "Hueso"` (mismo patrón que se usó antes con `LightningBoltFx.PlayChain`) para que el daño se reporte como "Aura de Espinas" en vez de "Hueso" — 100% retrocompatible, los dos usos viejos (Hueso Rebotante/Ráfaga de Huesos) no necesitaron tocarse.
- Sin ningún nivel comprado, el Aura sigue exactamente como estaba antes (`PlayerProgress.ThornsAuraUpgradePurchases < 1` corta la función antes de hacer nada).

**Falta en el Editor:**
1. En la fila de Aura de Espinas, armá un botón (`On Click() → Shop.BuyThornsAuraUpgrade()`) con costo/nivel/pip bar en `Thorns Aura Upgrade Cost/Level Text`/`Pip Bar`.
2. Probá: con Aura de Espinas desbloqueada y al menos el nivel 1 de la mejora comprado, dejate golpear por un goblin rodeado de otros y confirmá que salen espinas en todas direcciones además del reflejo de siempre; en el nivel 2/5 deberían ser notablemente más (10, luego 14).

**Con esto, de las 16 habilidades especiales:** 15 ya tienen mejora propia (todas menos **Dash**, la única que falta revisar para cerrar la lista completa).

## 5.11 Barra de progreso de ronda (por vida enemiga real), cofre auto-loot por ronda récord, y cajas rompibles

Feature grande de tres partes. La barra de "nivel" pasó por un rediseño en el camino — la primera versión (XP acumulada por matar goblins, con curva y persistencia entre muertes) se **descartó por completo** apenas se pidió el cambio, reemplazada por esta segunda versión antes de que se llegara a cablear nada en el Editor (`PlayerLevelSystem.cs`/`PlayerLevelUI.cs` se borraron, `GoblinAI.xpReward` y la llamada a `AddXp` se revirtieron). Resumen de decisiones tomadas en la versión que quedó (avisadas acá porque el pedido original tenía puntos ambiguos):

- **Interpretación de "cada nivel se abrirá el cofre"**: se entendió como "cada RONDA récord" (no cada nivel/vuelta de la barra), porque el propio pedido lo aclaraba después ("1 vez por ronda"). La barra de progreso de ronda y el auto-loot del cofre son sistemas independientes.
- **La compra manual del cofre (pagar con monedas para reabrirlo) NO se quitó** — se mantiene 100% como estaba. El auto-loot gratis por ronda récord es una mecánica ADICIONAL, separada (no gasta `maxPurchases` ni cuesta nada). Si en realidad querías que la compra manual desapareciera, avisame y la saco.
- **Las cajas rompibles solo reciben daño de flechas y de la daga (manual + automática)** por ahora — las otras 15 habilidades especiales (Boomerang, Hacha, Meteoros, Huesos, etc.) siguen revisando específicamente `GetComponent<GoblinAI>()` en sus propios scripts, así que no le pegan a una caja todavía. Extenderlo a todas sería tocar ~15 archivos más; quedó fuera de esta pasada a propósito. Avisame si lo querés completo.

### Barra de progreso de ronda (ligada a vida enemiga real, no a cantidad de muertes)

**`WaveManager.cs`** ahora calcula, en el mismo instante en que arranca cada ronda (`StartWave`), la vida total de todos los goblins que van a salir esa ronda: `RoundTotalEnemyHealth = cantidad de goblins × vida por goblin según el EnemyStatOverride de esa ronda` — un número fijo que no cambia mientras dura la ronda. Después, a medida que los goblins reciben golpes (no solo cuando mueren), va sumando `DamageDealtThisRound` con la vida REAL sacada — se subscribe a `Health.OnHealthChanged` de cada goblin apenas spawnea y compara contra el último valor visto de ESE goblin (`HandleGoblinHealthChanged`), en vez de sumar el "amount" crudo del golpe — así un golpe que remata con mucho exceso de daño no hace que la barra se pase de la vida real que tenía ese goblin. Llega exactamente a `RoundTotalEnemyHealth` cuando se limpia la ronda entera, sea cual sea la mezcla de golpes que la fue vaciando.

- **Se recalcula solo, desde cero, cada vez que arranca una ronda** (`StartWave`) — incluye tanto avanzar a la siguiente ronda como volver a una ronda anterior después de morir (`RestartAtRound`). Si morís y **resumís la misma ronda** en la que estabas (sin comprar checkpoint), el progreso de esa ronda sigue exactamente donde estaba — no se reinicia, porque `WaveManager` no se reinicia en ese caso (solo `RetreatAll`/`ResumeRetreat`, los goblins ya muertos siguen muertos).
- **`RoundProgressUI.cs`** (nuevo componente de UI): lee `WaveManager.RoundTotalEnemyHealth`/`DamageDealtThisRound` cada frame (mismo patrón barato de polling que el resto del HUD) para un `Image` con `Fill Amount`, y opcionalmente un `Text` con el número de ronda actual (leído de `RoundManager.CurrentRound`).
- **`RoundUI.cs`**: se sacó el campo `Round Text` y `UpdateRoundText()` — era el texto fijo de "Ronda N" que quedaba pegado en el centro de la pantalla todo el tiempo. El mensaje transitorio que aparece y se desvanece solo (`"¡Ronda N!"` al empezar, `"Ronda N completada"` al limpiar) se dejó intacto en `statusText`, sin cambios. **El GameObject de texto que tenías asignado a `Round Text` quedó suelto/sin usar** — podés borrarlo o reciclarlo para el nuevo `Round Number Text` de `RoundProgressUI`.

### Cofre: auto-loot gratis al superar una ronda récord

`Chest.cs` ahora hereda de una nueva clase base compartida `LootDropperBase.cs` (ver abajo) y agrega:
- Se suscribe a `RoundManager.OnRoundCleared`. Como ese evento se dispara ANTES de que `RoundManager` actualice `PlayerProgress.FurthestClearedRound`, comparar `clearedRound` contra el valor viejo de `FurthestClearedRound` dice con certeza si es un récord nuevo de verdad.
- Si es récord Y este cofre todavía no soltó loot para esa ronda o una mayor (`ChestProgress.GetLastAutoOpenRound`), se abre solo, gratis, sin tocar `purchasesCount`/la compra manual.
- Se cierra (vuelve al cuadro 0) apenas el jugador entra en `Interact Range` — no hace falta apretar nada.
- Morir y volver a limpiar una ronda ya reclamada en esta partida NO reabre el cofre — solo una ronda genuinamente nueva lo hace. Esto se resetea únicamente con "Empezar de Nuevo" (`ChestProgress.ResetAll`, ya llamado desde `Shop.StartOver`).
- Nuevo campo `Auto Open On New Round` (bool, default true) por si en algún momento querés un cofre que NO reaccione a esto.
- **No necesita nada nuevo en el Editor** — el cofre que ya está en la escena empieza a auto-abrirse solo, porque `roundManager` ya se auto-encuentra con `FindObjectOfType`.

### Cajas rompibles (nuevo objeto para el mapa)

**`LootDropperBase.cs`** (nuevo, clase base abstracta): se sacó de `Chest.cs` toda la lógica de soltar recompensas (monedas escaladas por ronda, flechas normales, una flecha especial al azar, una habilidad especial al azar sin repetir) para que `Chest` y la nueva `BreakableCrate` la compartan sin duplicar código.

**`BreakableCrate.cs`** (nuevo): objeto del mapa con un componente `Health` (mismo que usan goblins y jugador) — **cada caja tiene su propia vida** configurando `Max Health` en ese componente, sin nada nuevo que aprender. Al llegar a 0 (`Health.OnDied`): suelta el mismo tipo de loot que el cofre y se destruye a los 0.5s (con un chispazo de partículas). Una vez rota, queda marcada en `CrateProgress` (estático, nuevo, mismo espíritu que `ChestProgress`) y no vuelve a aparecer ni se puede romper de nuevo hasta "Empezar de Nuevo".

**Retoque necesario para que las cajas reciban daño (`Arrow.cs` y `PlayerMelee.cs`):** antes, el golpe directo de una flecha y el cono de la daga exigían específicamente un `GoblinAI` en el collider golpeado — una caja sin esa IA nunca podía recibir daño de nada. Se cambió el chequeo para que alcance con tener un componente `Health` (goblin O caja) — los efectos de ÁREA de las flechas especiales (explosión, hielo, rayo, viento), que buscan objetivos con `OverlapCircleAll` + `GetComponent<GoblinAI>()`, no se tocaron (siguen siendo solo-goblin), así que una explosiva SÍ rompe una caja si le pega directo, pero no encadena a otra caja cercana.

**Sprites por estado de vida (agregado a pedido, usando el tileset de cajas que ya tenías):** `BreakableCrate.Damage State Sprites` es un array — Element 0 = caja sana, el último elemento = a punto de romperse. `UpdateDamageSprite()` calcula qué fracción de vida quedó y elige el sprite correspondiente, repartiendo la lista en partes iguales (con 5 sprites: 100-81% de vida usa Element 0, ..., 20-1% usa Element 4). Al llegar a 0 de vida, la caja desaparece directo (no hay un sprite "roto" aparte — se sacó el campo `Broken Sprite` que había antes, ya no se usa).

**Feedback al golpear (reusa componentes que YA existen para los goblins, no se programó nada nuevo):**
- **`HitFeedback.cs`**: mismo componente que usan goblins/jugador para el flash de color + el número flotante "-N" + shake de cámara al recibir daño. No tiene nada goblin-específico en el fondo (las partes de knockback simplemente no hacen nada si no hay `GoblinAI`/`PlayerController`), así que se puede agregar tal cual a una caja.
- **`WorldHealthBar.cs`** (se le agregó una opción nueva, sin tocar el comportamiento de los goblins): campo nuevo `Show Only While Damaged` (default `false` = se comporta exactamente igual que siempre, visible todo el tiempo). Activado, la barra arranca oculta y solo se muestra un rato (`Hide Delay After Last Hit`, 2s por defecto) cada vez que el `target` recibe daño — pensado para la caja, que no necesita mostrar vida hasta que la estés rompiendo. **Importante:** el campo nuevo `Visual Root` tiene que apuntar a un GameObject HIJO (el que tiene el fondo + el fill), nunca al mismo GameObject donde vive el script `World Health Bar` — apagar ese mismo objeto apagaría también el script y sus listeners, dejando la barra sorda para siempre.

**Falta en el Editor:**
1. **Barra de progreso de ronda**: armá una `Image` en el HUD con `Image Type = Filled` (`Fill Method = Horizontal` es lo más común para una barra), agregale el componente `Round Progress UI` a algún GameObject (puede ser el mismo de la barra), y asignale `Fill Image` a esa `Image`. Opcional: un `Text` para el número de ronda en `Round Number Text` — podés reciclar el GameObject de texto que le sacamos a `Round UI` (el campo `Round Text` de ese componente ya no existe, va a aparecer sin usar en el Inspector — es seguro borrarlo de ahí y reasignar el mismo `Text` acá).
2. **Cofre**: nada que hacer, ya funciona con la config actual. Si querés que NO se auto-abra, desmarcá `Auto Open On New Round` en su Inspector.
3. **Caja rompible**: creá un GameObject nuevo en el mapa (`GameObject > Create Empty`), agregale un `SpriteRenderer`, un `Collider2D` sólido (NO trigger, para que bloquee el paso igual que el cofre — `BoxCollider2D` o `CircleCollider2D`), y el componente `Breakable Crate` (esto agrega automáticamente `Health` si no lo tenía, por el `RequireComponent`). En el Inspector:
   - Arrastrá tus sprites de `2 Dungeon Tileset/2 Objects/Boxes` al array `Damage State Sprites`, en orden de sana a más dañada (por ejemplo, si usás 5 de los 8 tiles que tenés, el orden importa — Element 0 = la más sana).
   - Ajustá `Max Health` (en el componente `Health`, no en `Breakable Crate`) para decidir qué tan difícil de romper es esa caja en particular — poné valores distintos en cada caja que agregues para variedad.
   - Asignale los prefabs `Coin Pickup Prefab`/`Arrow Pickup Prefab`/`Ability Pickup Prefab` (los mismos que ya usa el Cofre — copiá esos 3 campos de ahí) para que pueda soltar loot.
   - Si vas a poner más de una caja en el mapa, ponele un `Crate Id` distinto a cada una (si lo dejás vacío usa el nombre del GameObject, así que con nombres distintos por GameObject ya alcanza).
   - Agregale el componente **`Hit Feedback`** y asignale `Damage Number Prefab` (el mismo prefab de texto flotante que usan los goblins) — así aparece el "-N" al golpearla. Opcional: desmarcá `Shake Screen` si un shake de cámara por cada golpe a una caja se siente excesivo.
   - Para la barra de vida: creá un GameObject hijo (ej. "HealthBarAnchor") con el componente **`World Health Bar`**, y adentro de ESE, otro hijo más (ej. "BarVisual") con el fondo + la barra de relleno (un `SpriteRenderer` o `Image` en modo Filled). Asignale a `World Health Bar`: `Target` = el `Health` de la caja, `Fill Transform` = el transform del relleno, `Show Only While Damaged` = tildado, y `Visual Root` = el GameObject "BarVisual" (el hijo, NO "HealthBarAnchor").
4. Probá: al empezar una ronda la barra de progreso debería estar en 0 y llenarse a medida que le pegás a los goblins (no solo al matarlos), llegando a 100% justo cuando se limpia toda la ronda; superá una ronda nueva y confirmá que el cofre se abre solo (y se cierra al acercarte); pegale a una caja y confirmá que el sprite va cambiando de estado, aparece el "-N" flotante y la barra de vida arriba, y que al romperse suelta loot y desaparece (no se puede volver a romper hasta "Empezar de Nuevo").

## 5.12 Cofres y cajas pueden "repetir" una habilidad — la convierten en mejora +2 niveles

Antes, si el sorteo de habilidad (`DropAbility`) caía en una que ya tenías desbloqueada, simplemente no pasaba nada (se filtraba del todo). Ahora, a pedido del usuario, ese caso se aprovecha: en vez de descartarla, se ofrece como **mejora directa de esa habilidad, +2 niveles de una**, gratis, sin pasar por la Tienda — y aplica tanto a cofres como a cajas rompibles, porque ambos comparten `LootDropperBase.DropAbility()`.

**`AbilityUpgradeRegistry.cs`** (nuevo, estático): el punto central que sabe, para cualquiera de las 16 habilidades, si tiene mejora propia (`HasUpgrade`) y permite subirle el nivel directo (`AddLevels`, clamp al tope de 5) sin tocar `Shop`. **Dash es la única sin mejora propia todavía** — `HasUpgrade(Dash)` da `false`, así que nunca se ofrece como "repetible", igual que antes de esta feature (si sale de nuevo estando ya desbloqueada, el cofre/caja no la ofrece).

**`LootDropperBase.DropAbility()`**: el sorteo ahora incluye una habilidad ya desbloqueada SI todavía puede subir de nivel (`AbilityUpgradeRegistry.CanStillUpgrade`) — si ya está en el tope (nivel 5), se sigue excluyendo del todo, para no ofrecer un drop que no haría nada.

**`AbilityPickup.Collect()`** (se recoge caminando encima, como siempre): si la habilidad ya estaba desbloqueada, en vez de no hacer nada, llama a `AbilityUpgradeRegistry.AddLevels(tipo, Repeat Upgrade Levels)` (campo nuevo, 2 por defecto) y muestra el aviso grande de siempre (`AbilityUnlockBanner`) pero con el mensaje **"¡Mejora de X! (Nivel N)"** en vez de "¡X desbloqueada!".

**Bonus (no pedido explícitamente, pero consistente):** el resumen chiquito de texto que ya mostraba el Cofre al abrirse (antes de que camines a recogerlo) también distingue ahora entre "+Nombre" (nueva) y "Mejora de Nombre" (repetida), chequeando `AbilityPickup.IsUnlocked` en el momento del drop.

**Falta en el Editor:** nada nuevo — reusa el mismo prefab `AbilityPickup` que ya tenías asignado en `Chest`/`Breakable Crate`. Si querés cambiar cuántos niveles sube al repetir, ajustá `Repeat Upgrade Levels` en el prefab de `AbilityPickup`.

## 5.13 Tres ajustes: explosiva nivelada, loot requiere acercarse (+ nueva habilidad Imán), cofre avisa la próxima ronda

**Flecha Explosiva nivelada (`Arrow.cs`):** antes pegaba el 100% del daño (×2 el multiplicador) a TODOS los goblins dentro del radio (2.6), sin importar qué tan lejos del centro estuvieran parados — un solo flechazo licuaba a un grupo entero a máximo daño cada uno. Ahora: `Explosion Damage Multiplier` bajó de 2 a 1.5, y se agregó caída de daño por distancia (`Explosion Min Damage Fraction`, 0.4 por defecto) — el que recibe el golpe directo sigue pegando el 100%, pero el resto del grupo recibe cada vez menos cuanto más cerca del borde del radio estén parados (mismo patrón que ya usaba el knockback, ahora también aplica al daño).

**El loot vuelve a requerir acercarse — Imán de Loot nueva habilidad (17ma), con dos niveles de fuerza:** la v2 del imán (turno anterior) hacía que CUALQUIER loot volara detrás tuyo desde cualquier distancia, sin excepción — resultaba en que nunca hacía falta acercarse a nada, ni siquiera al cofre. Se corrigió dos veces:
- Primero se agregó **`SpecialAbilityType.ImanDeLoot`** como una 17ma habilidad (mismo mecanismo de siempre: la sueltan cofres/cajas, se recoge caminando encima, desbloqueo único y permanente, sin niveles — `AbilityUpgradeRegistry.HasUpgrade` devuelve `false` para ella, igual que Dash).
- Después se ajustó `PickupBase.cs` una vez más a pedido del usuario: **sin la habilidad, igual hay un imán "de base" bien débil** (`Weak Magnet Range`=1.2, `Weak Magnet Speed`=1.5 — solo tira del loot si ya estás bastante cerca, apenas se nota) — no es "cero imán", es un imán chiquito. **Con la habilidad desbloqueada**, el imán se vuelve fuerte y de alcance global (`Magnet Speed`=9, sin límite de distancia), como se pidió ("muy potente y sobre todo el mapa").
- **Nota:** la Tienda de Habilidades solo debe listar habilidades con mejora propia comprable (regla confirmada por el usuario) — como el Imán de Loot es un desbloqueo único sin niveles, NO lleva fila en la Tienda, solo en el HUD (`LootMagnetHud.cs`, nuevo componente chiquito — a diferencia de las otras 16, el Imán no tiene ningún script propio con Update() donde colgar el toggle del ícono, así que se armó uno dedicado a eso nada más).

**El cofre avisa en qué ronda se vuelve a abrir solo (`Chest.cs`):** el texto flotante al acercarte ahora muestra una segunda línea, `"Se abre solo al superar la ronda N"` (calculado como el máximo entre `ChestProgress.GetLastAutoOpenRound` y `PlayerProgress.FurthestClearedRound`, +1 — así siempre apunta al próximo récord real que lo va a disparar). Se muestra junto con el precio de la compra manual, y se oculta mientras el cofre está mostrando el resumen de un loot recién soltado. Esto además revela que el bug original de "el cofre se queda abierto" probablemente era un síntoma del imán global viejo: como el loot volaba directo al jugador, nunca hacía falta caminar hasta el cofre para activar `UpdateAutoOpenClose()` (que depende de que el jugador entre en `Interact Range`) — con el imán ahora opcional, debería cerrarse solo apenas te acerques a agarrar lo que soltó.

**Falta en el Editor:**
1. Nada para la Explosiva ni para el aviso del cofre — son ajustes de números/texto, ya activos.
2. Para el Imán de Loot: opcionalmente asignale un sprite propio (`Iman De Loot Sprite`) en el prefab `AbilityPickup` — si lo dejás en None, usa el sprite por defecto del prefab, igual que las demás.
3. Probá: tirá una explosiva a un grupo de goblins y confirmá que el de más lejos del impacto recibe menos daño que el del centro; dejá caer loot de un cofre/caja SIN tener el Imán y confirmá que se queda quieto hasta que camines encima; agarrá el Imán (o dátelo de prueba activando `PlayerProgress.LootMagnetUnlocked` a mano) y confirmá que ahí sí el loot empieza a perseguirte; acercate a un cofre cerrado y confirmá que el texto te dice en qué ronda se vuelve a abrir.

## 5.14 Nueva flecha especial (9na): Vórtice / Agujero Negro

Se integró como un **9no `ArrowType`** siguiendo exactamente el mismo patrón que ya usa la Flecha de Viento (la más reciente antes de esta) — municiones propias sin tope, fila de selector en el HUD, desbloqueo por cofre/caja/goblin, etc. Es mecánicamente la más distinta de las 9: no reparte daño normal, **mata**.

**Comportamiento (`Arrow.cs` + `VortexEffect.cs`, nuevo):**
- El goblin que recibe el **impacto directo** muere al instante (`Health.Kill`, sin importar cuánta vida le quedaba) con su chance de loot **normal**, sin cambios.
- En el punto de impacto queda flotando un **agujero negro** (`VortexEffect`, nuevo componente) durante `Vortex Lifetime` (3s por defecto), que arrastra hacia su centro a cualquier OTRO goblin dentro de `Vortex Pull Radius` (3.2).
- El arrastre reusa `GoblinAI.ApplyKnockback` refrescado cada frame hacia el centro — el mismo mecanismo "seguro" que ya usa el empujón de la Flecha de Viento, para no pelear con el pathfinding propio del goblin.
- Un goblin que llega a `Vortex Kill Radius` (0.35, bien pegado al centro) muere — reutiliza la misma animación de muerte de siempre (no se armó una animación de "succión" nueva a medida, ver nota abajo) y con una probabilidad de loot MÁS BAJA que un kill normal (`Vortex Absorbed Loot Chance`) — nuevo método `GoblinAI.KillWithReducedLoot(chance, sourceName)` + `HandleDied()` ahora envuelve todo el bloque de drops (monedas/flechas/especiales) en un chequeo de probabilidad, en vez de soltar siempre.
- **Tal como pediste, `Vortex Absorbed Loot Chance` quedó en 0.9 (alta) para probar** — bajalo a algo como 0.1-0.2 cuando quieras el comportamiento final "bien bajo".
- Si un goblin no llega al centro antes de que se cumplan los 3s, el vórtice se destruye solo y ese goblin queda libre, sin efecto residual.

**Nota sobre "debe tener animación":** no se armó una animación nueva de "ser succionado" (ni sprite-frame ni Animator) — el goblin absorbido simplemente muere con la misma animación de muerte de siempre (`Death_Down`). Si querías algo más distintivo (encogerse/girar hacia el centro antes de desaparecer), avisame y lo armamos aparte como un efecto visual por código, similar al resto de los efectos de este juego.

**Archivos tocados para integrar el 9no tipo de flecha** (mismo patrón que Viento, sin sorpresas): `ArrowType.cs` (nuevo valor `Vortice = 8`), `PlayerProgress.cs` (`VortexArrowUnlocked`), `PlayerAmmo.cs` (`VortexAmmo`), `PlayerAttack.cs` (fila de selector + munición + todos los switch de siempre), `ArrowPickup.cs` (label/unlock), `GoblinAI.cs` (drop de esta flecha al morir + el cambio de probabilidad de loot ya explicado), `LootDropperBase.cs` (entra al sorteo de flecha especial de cofres/cajas).

**Falta en el Editor:**
1. Armá una fila de selector más en el HUD de flechas (mismo patrón que las otras 8: ícono + número + highlight), asigná sus 3 campos (`Vortex Arrow Row`/`Vortex Ammo Text`/`Vortex Selected Highlight`) en `Player Attack`, y conectá su botón (si usás botones para elegir tipo) a `PlayerAttack.SelectArrowType(8)`.
2. En el prefab del `Arrow`, revisá el nuevo header **"Flecha de Vórtice"** al fondo del Inspector — ahí están todos los números (radio de arrastre, radio de muerte, velocidad, duración, chance de loot) por si querés ajustarlos antes de probar. `Vortex Sprite` es opcional (si lo dejás en None, usa un remolino generado por código).
3. Probá: dispará una Vórtice a un goblin rodeado de otros y confirmá que el que recibió el flechazo muere al instante, que los demás empiezan a ser arrastrados hacia el punto de impacto, y que los que llegan al centro mueren también (con loot frecuente ahora, por el 0.9 de prueba).

## 5.15 Dos ajustes rápidos: velocidad del imán base, y cofre sin precio (solo pruebas)

**Imán base más rápido (`PickupBase.cs`):** `Weak Magnet Speed` subió de 1.5 a **6** (misma velocidad que ya usa el imán de las flechas en el piso, `Arrow.cs`'s "Imán al quedar en el piso" — la referencia que dio el usuario de "cómo se debe sentir") — el alcance (`Weak Magnet Range`=1.2) no cambió, sigue siendo corto a propósito. El imán potente (`Magnet Speed`, con la habilidad Imán de Loot) también subió, de 9 a **12**, para que la diferencia entre "sin habilidad" y "con habilidad" se siga sintiendo grande.

**Cofre: la compra manual queda solo para pruebas (`Chest.cs`):** nuevo campo **`Allow Manual Open`** (default `true`) — mientras esté prendido, el cofre se puede seguir abriendo con la tecla de interactuar, pero **`Cost` bajó de 20 a 0** (siempre gratis) y el texto ya no muestra ningún precio, solo `"Abrir"` a secas (antes decía `"Abrir (20)"` o `"Abrir (gratis)"`). Cuando quieras que el cofre **únicamente** se abra al pasar de ronda (la mecánica real, ya armada), desmarcá `Allow Manual Open` — ahí desaparece el texto y la tecla E deja de hacer algo en el cofre, y solo queda el aviso de "Se abre solo al superar la ronda N".

**Falta en el Editor:** nada nuevo — son valores por defecto que ya vienen así en el código. Si el prefab del Cofre en tu escena ya tenía `Cost` en 20 puesto a mano, bajalo a 0 vos mismo (los valores por defecto del script no pisan lo que ya esté guardado en la escena).

**Bug real encontrado de paso:** `CoinPickup.prefab` y `ArrowPickup.prefab` tenían un campo viejo `magnetRange` (de una versión anterior de `PickupBase.cs`, ya no existe en el código) y — más importante — un `magnetSpeed: 6` guardado explícitamente desde antes, que Unity prioriza por encima de cualquier valor por defecto nuevo del script. Por eso subir el número en el código nunca les llegaba a esos dos, aunque sí funcionaba en `AbilityPickup`. Se corrigieron los dos archivos directo (`Weak Magnet Range=1.2`, `Weak Magnet Speed=15`, `Magnet Speed=22`, iguales a los nuevos defaults).

## 5.16 El loot del cofre/caja ya no cae hacia atrás de una pared (ni encima del cofre)

`PickupBase.cs` ahora soporta un desparramo **direccional** en vez de siempre un círculo completo:
- Nuevo método público `SetScatterDirection(direction, halfAngle)` — si se llama antes de que el pickup corra su propio `Start()`, el ángulo del desparramo se limita a un arco de `±halfAngle` alrededor de `direction` en vez de cualquier ángulo de 0 a 360. Si nunca se llama, sigue siendo círculo completo (comportamiento de siempre — goblins al morir, por ejemplo, no lo usan).
- Nuevo campo `Scatter Min Radius` (0.25 por defecto) — el loot ya nunca cae más cerca del punto de origen que esto, para que no quede pegado o encima del cofre/caja.

`LootDropperBase.cs` (la base de `Chest` y `BreakableCrate`) le pasa esta dirección a cada item que suelta: nuevos campos **`Scatter Facing Direction`** (hacia dónde "da el frente" de ESE cofre/caja en particular — default `(0,-1)`, o sea hacia abajo) y **`Scatter Cone Half Angle`** (90° por defecto = medio círculo hacia el frente, nunca hacia atrás — frente + los dos lados, como se pidió).

**Falta en el Editor:**
1. En el Cofre de tu captura (con la pared arriba), seleccionalo y ajustá **`Scatter Facing Direction`** para que apunte hacia abajo/al frente real de ESE cofre (probá con `(0,-1)` si el frente mira hacia abajo en pantalla, o `(1,0)`/`(-1,0)` si mira a un lado — depende de cómo esté rotado/posicionado en tu mapa).
2. Si algún cofre/caja necesita un ángulo más angosto (por ejemplo, un pasillo angosto en vez de un cuarto abierto), bajá `Scatter Cone Half Angle` (menos de 90 = un cono más concentrado hacia el frente).
3. Probá: abrí ese cofre y confirmá que ya no cae nada detrás de la pared ni pegado al cofre mismo.

**Ajuste posterior — más fuerza al lanzar (se sentía como que caía encima del cofre):** `PickupBase.cs` ahora usa por defecto `Scatter Radius = 2.4` (antes 0.6), `Scatter Min Radius = 1` (antes 0.25), `Scatter Duration = 0.45` y `Scatter Arc Height = 0.6` — el loot ahora vuela bastante más lejos con un arco más marcado, y nunca cae a menos de 1 unidad del cofre/caja. `ArrowPickup.prefab` y `Ability Pickup.prefab` tenían estos mismos campos guardados a mano con los valores viejos (0.6/0.35/0.35) y ya se corrigieron ahí también — `CoinPickup.prefab` no los tenía guardados, así que toma el nuevo default solo.

**Bug real encontrado de paso (independiente del ajuste anterior):** `Ability Pickup.prefab` tenía los 3 valores del imán guardados **cruzados**: `weakMagnetRange: 15` (el imán débil, sin ninguna habilidad, alcanzaba 15 unidades — casi global), `weakMagnetSpeed: 22` y `magnetSpeed: 6` (el imán fuerte, CON la habilidad de Imán de Loot desbloqueada, era el más lento de los dos). Ya se corrigió a `weakMagnetRange: 1.2`, `weakMagnetSpeed: 15`, `magnetSpeed: 22` — iguales a Coin y Arrow. Si notaste que el loot de una habilidad se comportaba raro con el imán, era por esto.

## 5.17 Vórtice: ahora es un remolino de verdad (giro + encogimiento), no solo un jalón directo

Antes el vórtice tiraba a los goblins en línea recta hacia el centro. Ahora `VortexEffect.cs` combina esa fuerza radial con una fuerza **tangencial** (perpendicular al centro): lejos del vórtice casi toda la fuerza es tangencial (el goblin gira fuerte alrededor, como atrapado en la corriente), y a medida que se acerca al centro esa componente se va apagando hasta quedar casi puro tirón directo — el resultado es una espiral que se va cerrando, no una línea recta.

Al mismo tiempo, cada goblin atrapado se va **encogiendo** progresivamente (tamaño normal en el borde del radio de arrastre, casi nada justo antes del centro) hasta que lo traga: en ese momento muere sin la animación de muerte de siempre y sin dejar cadáver (ya se ve diminuto), en vez de reproducir `Death_Down` como cualquier otro kill. Si el vórtice se apaga solo (se acabó `Vortex Lifetime`) antes de que un goblin llegue al centro, se le devuelve su tamaño normal y sigue de largo, sin quedar chiquito para siempre.

Dos campos nuevos en el Inspector de `Arrow` (sección "Flecha de Vórtice"):
- **`Vortex Spiral Strength`** (0 a 1, default 0.85) — qué tan marcado es el giro. En 0 sería el comportamiento viejo (línea recta al centro); más alto = gira más antes de dejarse llevar hacia adentro.
- **`Vortex Min Absorb Scale`** (0.01 a 1, default 0.05) — qué tan chico llega a verse un goblin justo antes de desaparecer tragado.

**Falta en el Editor:** nada obligatorio — son valores nuevos con default ya puestos. Si el remolino se siente muy mareado o muy poco marcado, ajustá `Vortex Spiral Strength` a gusto; si querés que se note más o menos el encogimiento, ajustá `Vortex Min Absorb Scale`.

**Corrección (mismo día):** el `Scatter Radius`=2.4 de la 5.16 resultó demasiado — el loot volaba 2-3 cuadros y terminaba metido en paredes, y en las cajas se veía "exagerado". Se bajó a `Scatter Radius`=1.2, `Scatter Min Radius`=0.4, `Scatter Duration`=0.35, `Scatter Arc Height`=0.4 (entre el original 0.6 de siempre y el 2.4 que se pasó de largo) — cae en los recuadros de alrededor, ya no encima del cofre/caja pero tampoco lejos. Ya corregido en `PickupBase.cs` y en los dos prefabs que tenían el valor guardado a mano (`ArrowPickup.prefab`, `Ability Pickup.prefab`).

## 5.18 Estante de Libros: como la Caja Rompible, pero solo suelta habilidades (rehecho — el estante NO desaparece, se queda roto)

Nuevo objeto rompible para el mapa, pensado como recompensa de habilidades en vez de loot general. Comparte con la Caja la vida propia, el texto flotante "-HP" y la barra de vida (reusando `HitFeedback`/`WorldHealthBar`) y el "una vez roto no se puede volver a romper hasta Empezar de Nuevo" — pero se diferencia en DOS cosas grandes, a pedido explícito del usuario después de ver cómo había quedado la primera vez:

- **Solo tiene 2 sprites, no un array de estados como la Caja:** `Default Sprite` (sano, el estante con sus 3 libros de siempre — el mismo tile que ya existía en el tileset) todo el tiempo mientras tiene vida, y `Broken Sprite` (el mismo mueble pero sin libros) apenas se rompe. No hay pasos intermedios — se ve exactamente igual hasta el último golpe.
- **Al romperse NO desaparece.** Se queda ahí para siempre mostrando el `Broken Sprite`, con el collider desactivado (ya no se le puede pegar ni interactuar) — a diferencia de la Caja, que se destruye del todo.

Y el loot:
- **Nunca suelta monedas ni flechas** — solo habilidades especiales (nuevas o mejoras de una que ya tengas).
- **Siempre suelta al menos una** al romperse.
- **Probabilidad de una segunda** (20% base, sube con la Suerte comprada hasta 50%).
- **Probabilidad de una tercera — pero SOLO SI ya salió la segunda** (15% base, sube con la Suerte hasta 40%, evaluada nada más si la tirada de la segunda ya tuvo éxito). Esto hace que sacar 3 de una sea poco frecuente sin necesitar un número artificialmente diminuto: hacen falta las dos tiradas seguidas (sin Suerte, 20%×15%=3% de terminar con 3; con Suerte al tope, 50%×40%=20%).

**Cómo quedó armado en el código:**
- **`BreakableLootObjectBase.cs`** (compartida con `BreakableCrate`) ahora tiene 3 puntos que cada subclase puede pisar: `InitializeVisual()` (cómo se ve sano — la Caja usa el array de estados de siempre, el Estante usa su propio `Default Sprite`), `OnBroken()` (qué pasa al romperse — la Caja desaparece, el Estante cambia al `Broken Sprite` y se queda) y `HandleAlreadyBroken()` (qué pasa si ya estaba roto desde antes, ej. después de apretar R — mismo criterio que `OnBroken` para cada una).
- **`Bookshelf.cs`** — define esos 3 puntos, más `DropLoot()` con las tiradas de 2da/3ra habilidad encadenadas.
- El estante trae sprites de relleno generados por código (uno con libros, uno sin) para no quedar invisible mientras no le asignes tu propio arte.

**Falta en el Editor — armar el Prefab desde cero:**
1. Andá a donde esté puesto el tile de "3 libros" en tu Tilemap (capa `Objects2`, según la convención del proyecto) y anotá qué sprite es — lo vas a necesitar en el paso 4. **Sacá ese tile del Tilemap** en esa celda (para no tener el dibujo duplicado: uno fijo del Tilemap y otro del GameObject nuevo encima).
2. **Te falta crear el sprite "sin libros"**: duplicá ese mismo tile en tu editor de imágenes (Aseprite, Photoshop, lo que uses) y borrale los 3 libros, dejando el mueble vacío — expórtalo como un sprite nuevo e importalo a Unity (`Sprite (2D and UI)`, mismo pixels-per-unit que el resto del tileset). Esto es lo que vos llamaste "agregarlo como obj" — es un sprite nuevo, no hace falta que sea parte del tileset original, cualquier imagen suelta sirve.
3. Creá un GameObject nuevo en la escena, en la misma posición donde estaba el tile, con estos componentes:
   - `SpriteRenderer` (para que se dibuje).
   - `BoxCollider2D` (o el que corresponda a la forma del mueble) — dejalo como NO trigger (sólido), a menos que quieras que el jugador pueda caminar por encima.
   - `Health` — ponele la vida que quieras en `Max Health`.
   - **`Bookshelf`** (el componente nuevo).
4. En el `Bookshelf`, asigná:
   - **`Default Sprite`**: el sprite original con los 3 libros (paso 1).
   - **`Broken Sprite`**: el sprite nuevo sin libros (paso 2).
   - **`Ability Pickup Prefab`**: el mismo prefab de siempre.
   - Dejá `Damage State Sprites` vacío (el Estante no lo usa, es solo para la Caja).
   - Si querés, ajustá `Second/Third Ability Base/Max Chance` y `...Per Luck Level` a gusto.
5. Agregale **`Hit Feedback`** (con su `Damage Number Prefab`) y **`World Health Bar`** (con `Show Only While Damaged` activado y un `Visual Root` que sea un hijo del GameObject, no el mismo) — mismos pasos que ya hiciste para la Caja.
6. Guardalo como Prefab (arrastralo a `Assets/prefabs/`) y colocá las instancias que quieras en el mapa, en el lugar exacto de cada tile de librero que quieras convertir. Cada una necesita un **`Object Id`** propio SOLO si el nombre del GameObject se repite en la escena (si no, dejalo vacío, usa el nombre del GameObject solo).
7. Probá: rompelo y confirmá que (a) sale al menos una habilidad y a veces 2 o 3, (b) el texto "-HP" y la barra de vida aparecen al golpearlo, (c) al romperse cambia al sprite sin libros y se queda ahí — no desaparece ni se puede volver a golpear, y (d) presionando R sigue mostrando el sprite roto (no vuelve a aparecer con libros).

## 5.19 Vórtice: 3 fallos reales encontrados y corregidos

Después de probarlo, aparecieron 3 problemas separados — los 3 ya corregidos:

**1. "Aparece una flecha grande" — el sprite del vórtice estaba mal asignado.** En `Arrow.prefab`, el campo `Vortex Sprite` apuntaba literalmente al MISMO sprite que usa la flecha voladora (mismo GUID), escalado 1.6x — por eso lo que se veía al impactar no era ningún remolino, era la flecha de siempre pero grande y girando. Se limpió ese campo (`vortexSprite: {fileID: 0}`) para que vuelva a usar el remolino violeta generado por código (`VortexEffect.GetFallbackVortexSprite`), que es lo que estaba pensado desde el principio. Esto probablemente también explica la sensación de "se desaparece inmediato": una flecha grande girando en el lugar no se lee como un agujero negro persistente, así que de un vistazo parecía que "algo" terminaba enseguida aunque el objeto siguiera vivo.

**2. El giro en espiral no se notaba ("parece que se lo traga de una").** El cálculo de la 5.17 sumaba la fuerza tangencial (el giro) ARRIBA de una fuerza radial que siempre estaba al 100% — por más giro que hubiera, nunca se alejaba más de ~40° de una línea recta al centro, así que en la práctica era casi un tirón directo con un desvío leve, no una espiral visible. Se corrigió para que las dos fuerzas se repartan el peso entre sí: lejos del centro casi todo el peso es tangencial (gira fuerte, casi sin avanzar hacia adentro) y cerca del centro se invierte a casi puro tirón directo (para el tramo final de "ya lo atrapé"). De paso se retocaron los números para que el giro se note dentro del tiempo de vida del vórtice: `Vortex Pull Radius` 3.2→2.4, `Vortex Pull Speed` 4.5→7.5, `Vortex Lifetime` 3→4.5. **Aviso:** no pude probarlo visualmente yo mismo (no hay forma de correr Unity desde acá) — son números calculados a mano para que dé más o menos 1-2 vueltas visibles antes de tragarlo; si se ve demasiado rápido/lento o marea mucho/poco, los 4 campos (`Vortex Pull Radius/Speed/Lifetime`, `Vortex Spiral Strength`) están todos en el Inspector de `Arrow` para ajustar a ojo.

**3. Debía tener prioridad sobre cualquier otro ataque mientras arrastra a un goblin.** Antes, un goblin atrapado por el vórtice podía morir por daño normal (flechas/daga del jugador) ANTES de llegar al centro — en ese caso moría con su animación y loot de siempre, no con el efecto de succión (loot bajo, sin cadáver) pensado para el vórtice. Además, otros efectos de empuje (Explosión, Viento, Meteoros) podían interrumpir el arrastre a mitad de camino si golpeaban al mismo goblin. Los dos casos ya están resueltos: `GoblinAI` tiene un nuevo `ApplyVortexPull` (en vez de `ApplyKnockback`) que, mientras dura el arrastre, marca al goblin como "atrapado" — lo vuelve invulnerable a cualquier otro daño (`Health.IsInvulnerable`, un campo que ya existía para esto) e ignora cualquier `ApplyKnockback` de otro origen. Solo llegar al centro del vórtice lo mata, sin importar la vida que tuviera. Si se escapa del radio antes de llegar al centro, o el vórtice se apaga solo, se libera con `ReleaseFromVortex()` (vuelve a ser dañable normalmente).

**Falta en el Editor:** nada obligatorio, ya está todo corregido en `Arrow.prefab`. Si después de probarlo el giro no se siente bien, ajustá `Vortex Pull Speed`/`Vortex Pull Radius`/`Vortex Spiral Strength`/`Vortex Lifetime` a gusto — avisame igual cómo se sintió para afinar los valores por defecto.

## 5.20 Vórtice, ronda 2: al usuario ya le gustó el efecto, pero encontró 3 fallos más

**1. Los goblins quedaban atorados contra las paredes mientras giraban.** Causa: el `CircleCollider2D` del goblin es sólido (`m_IsTrigger: 0`) sobre un `Rigidbody2D` dinámico — al arrastrarlo el vórtice en una curva que no sigue el pathfinding de siempre, cualquier pared que se cruzara en el camino lo frenaba físicamente (colisión real, no solo visual). Arreglado: `GoblinAI.ApplyVortexPull` ahora vuelve el collider del goblin **trigger** mientras dura el arrastre (atraviesa paredes y otros goblins, como corresponde a un tirón mágico) y `ReleaseFromVortex` se lo devuelve a sólido apenas se libera (llega al centro, se escapa, o el vórtice se apaga).

**2. Un goblin que no llegaba a tiempo al centro debía recuperar su tamaño original.** Esto YA estaba en el código de la 5.19 (`RestoreEscapedGoblins`/`OnDestroy` en `VortexEffect`) — el motivo más probable de que no se sintiera así es el fallo #1: al quedar atorado contra una pared, un goblin nunca llegaba al centro NI se salía del radio de arrastre, así que se quedaba chico durante TODO el tiempo de vida del vórtice antes de recién ahí recuperar su tamaño — con el fallo #1 resuelto, esto debería sentirse mucho más inmediato. De paso se blindó un caso raro pero real: si dos vórtices llegaran a superponerse sobre el mismo goblin, el segundo ahora directamente no lo toca mientras el primero lo tenga atrapado (`GoblinAI.IsVortexCaught`) — si no, el segundo guardaría como "tamaño original" un tamaño que ya venía encogido por el primero, y el goblin quedaría chico para siempre incluso después de "liberarse".

**3. El alcance de arrastre no coincidía con el tamaño visual del remolino.** `Vortex Pull Radius` (2.4) era como 3 veces más grande que el radio visible del sprite a `Vortex Scale`=1.6 (~0.8 de radio) — por eso se veía arrastrar goblins desde bien lejos del dibujo, como si el remolino tirara de la nada. Se bajó `Vortex Pull Radius` a 1.4 (más acorde al tamaño visible) y, para mantener la misma sensación de giro de la 5.19 (ya no marear de más ni ir demasiado lento), se ajustó `Vortex Pull Speed` a 4.4 y `Vortex Kill Radius` a 0.25 en la misma proporción — la matemática del giro es toda relativa al radio, así que debería sentirse igual de "vueltas visibles" que antes, solo que con un alcance que ahora sí coincide con lo que se ve.

**Falta en el Editor:** nada obligatorio, ya corregido en `Arrow.prefab`. Seguís teniendo los mismos 4 campos (`Vortex Pull Radius/Speed/Lifetime`, `Vortex Spiral Strength`) para afinar a ojo si hace falta.

## 5.21 Vórtice, ronda 3: al usuario ya le gustó, pero lo quiere más rápido, con más vueltas, y que el goblin también gire sobre sí mismo

**El pedido:** "necesito que sea más rápido y que al mismo tiempo el enemigo dé más vueltas alrededor antes de que sea tragado" + "quiero que tenga efecto también de giro del enemigo, actualmente da vueltas alrededor pero siempre volteando a la misma dirección".

**Por qué el cálculo de la 5.20 no daba muchas vueltas:** la fórmula vieja repartía el peso radial/tangencial en línea recta contra la distancia (`Mathf.Lerp` directo sobre `shrinkT`) — pero como `Pull Speed` es grande comparado con el `Pull Radius` chico (1.4), ALCANZABA con un peso radial chico para cruzar todo el radio muy rápido: probado con una simulación numérica aparte (no se puede correr Unity desde acá, así que se armó una simulación de la misma fórmula en Node para medir esto de verdad en vez de calcularlo a mano) — con los valores de la 5.20 el goblin llegaba al centro en 0.57s dando apenas **1/3 de vuelta**. Se cambió la fórmula a una curva no lineal (`Vortex Spiral Tightness`, un exponente sobre "qué tan cerca del centro está") que se queda mayormente tangencial (girando) durante CASI TODO el recorrido y recién se dispara a mayormente radial (tirón directo) en el último tramo — eso sí da varias vueltas antes de la zambullida final. **Ojo:** esta fórmula tiene una zona inestable si `Spiral Strength`/`Tightness`/`Pull Speed` se suben demasiado juntos (el goblin puede quedar orbitando para siempre, sin converger nunca al centro) — los valores por defecto (`Pull Speed`=14, `Spiral Strength`=0.88, `Spiral Tightness`=4) se probaron con la misma simulación y dan entre 2.5 y 6 vueltas visibles según qué tan lejos del centro lo agarre el vórtice, siempre convergiendo en menos de 3 segundos — con margen real antes de esa zona inestable. Si les tocás mano, subilos de a poco y probando, no de golpe.

**El giro del propio goblin:** mientras está atrapado, `GoblinAI.Update()` corta directo en la rama de knockback (así funciona desde siempre, para todos los empujones) sin llegar nunca al código que actualiza hacia dónde mira el sprite — por eso giraba ALREDEDOR del vórtice pero seguía "mirando" siempre para el mismo lado. Se agregó un giro nuevo, exclusivo de `VortexEffect` (no toca el resto de los empujones/knockbacks del juego): mientras dura el arrastre, el propio `transform` del goblin gira sobre su eje (`Vortex Goblin Spin Min/Max Degrees Per Second`, cada vez más rápido cuanto más cerca del centro) — y se le devuelve su rotación original si se escapa o el vórtice se apaga, igual que ya se hacía con el tamaño.

**Falta en el Editor:** nada obligatorio, ya está todo con sus valores por defecto en el código y en `Arrow.prefab`. Los campos nuevos (`Vortex Spiral Tightness`, `Vortex Goblin Spin Min/Max Degrees Per Second`) están en el Inspector de `Arrow` por si querés afinarlos — leé el aviso de la zona inestable antes de subir `Spiral Strength`/`Tightness`/`Pull Speed` de una.

## 5.23 Estante de Libros: aclaración del usuario — son 3 sprites separados, no un "estante con libros" combinado

El usuario aclaró que el arte real no es lo que 5.18 asumía: no hay un sprite "estantería llena de libros" ya dibujado como una sola imagen. Lo que tiene son **3 piezas sueltas**: la estantería vacía, los libros sueltos (que van apoyados ENCIMA de la estantería, como una capa aparte) y la estantería rota. El efecto pedido: verse "con libros" mientras tiene vida, y que al romperse los libros desaparezcan y quede a la vista la estantería rota — no que cambie de un sprite combinado a otro.

**Solución (`Bookshelf.cs`):** se agregó un SEGUNDO `SpriteRenderer`, en un GameObject hijo, dedicado solo a los libros:
- **`Default Sprite`** (el mismo campo de siempre, en el `SpriteRenderer` del propio objeto) ahora es la estantería **vacía**, no "con libros" — se ve todo el tiempo, tanto sana como (más tarde, con otro sprite) rota.
- **`Books Renderer`** (nuevo, arrastrás ahí el `SpriteRenderer` del hijo) + **`Books Sprite`** (nuevo, el sprite de los libros sueltos) — se dibuja ENCIMA de la estantería vacía mientras el mueble tiene vida, dando el efecto de "estantería llena" sin necesitar un sprite ya combinado.
- Al romperse (`OnBroken`) o si ya estaba roto de antes (`HandleAlreadyBroken`): la base cambia a **`Broken Sprite`** (sin tocar) y el `Books Renderer` se apaga (`enabled = false`) — los libros desaparecen de la vista, queda solo el mueble roto.

Los sprites de relleno generados por código (por si dejás algún campo en None) también se separaron en 3 piezas independientes: `GetFallbackSprite()` ahora es un mueble vacío (antes tenía libros dibujados adentro), se sumó `BuildBooksOverlaySprite()` (los libros solos, sobre fondo TRANSPARENTE, pensado para el renderer hijo) y el relleno roto ahora dibuja una rajadura diagonal en vez de simplemente "vacío" (para poder distinguirlo a simple vista de la estantería sana, que ahora también se ve vacía por default).

**Falta en el Editor — esto reemplaza los pasos 3-4 de 5.18, el resto de esa sección sigue valiendo igual:**
1. En el GameObject del Estante, revisá que **`Default Sprite`** tenga la estantería **VACÍA** (sin libros) — si ahí tenías puesto el sprite que pensabas que era "con libros", cambialo.
2. Asigná **`Broken Sprite`** con la estantería rota, como ya tenías.
3. Creá un GameObject **hijo** nuevo (ej. "Books") del Estante, en la posición (0,0,0) relativa (para que quede exactamente superpuesto), con un `SpriteRenderer` — no hace falta ponerle nada más, ni collider ni script.
4. En ese `SpriteRenderer` hijo, subí el **Sorting Order** en al menos 1 por encima del `SpriteRenderer` de la base (para que los libros se dibujen ENCIMA de la estantería vacía, no debajo).
5. En el componente `Bookshelf` del padre, arrastrá ese `SpriteRenderer` hijo al campo **`Books Renderer`**, y asignale el sprite de los libros sueltos en **`Books Sprite`**.
6. Probá: debería verse la estantería con los libros encima mientras tiene vida, y al romperla los libros deberían desaparecer de golpe quedando solo el mueble roto a la vista — presioná R después de romperla y confirmá que sigue sin libros (no vuelve a aparecer con ellos).

## 5.24 Vórtice, ronda 4: la causa real de "nunca cae al centro" era de dónde vivía el cálculo, no de los números

El usuario reportó que con los valores de la ronda 3 el vórtice se veía bien al principio, pero terminó dando muchísimas vueltas sin que el goblin cayera nunca, y que un goblin que sobrevivió (no llegó al centro) quedó atorado en un hueco del tileset. Investigando esto salió una causa real distinta a "los números están mal":

**El cálculo de arrastre vivía en `Update()`, que corre con un paso de tiempo (`Time.deltaTime`) variable según el framerate.** La espiral recalcula la dirección de tirón "hacia dónde apunta ahora mismo" en cada paso — con un paso chico y parejo (como el que usa Unity para física, `FixedUpdate`, fijo en ~1/50s) converge bien; pero si el framerate cae (varios goblins + partículas + pathfinding compitiendo a la vez, algo bien probable justo cuando hay un vórtice activo con varios goblins alrededor), el paso se agranda, y en una órbita mayormente tangencial eso es exactamente la receta del error clásico de integración de Euler en movimiento circular: en vez de ir cerrando el círculo, el goblin se va empujando hacia AFUERA en cada paso grande. Se confirmó simulando el MISMO cálculo con un paso de 1/20s (20 FPS) en vez de 1/50s: los mismos parámetros que convergían en ~1.3-2.2s con paso fijo, con paso grande **nunca** llegaban al centro — orbitando para siempre, tal cual lo describió el usuario.

**Arreglo:** el arrastre de goblins (`VortexEffect`) se movió de `Update()` a `FixedUpdate()`, que SIEMPRE corre con el paso fijo de Unity sin importar cuántos cuadros por segundo esté dando el juego en ese momento — la espiral converge igual de bien tenga el juego lag o no. El giro visual del remolino en sí (puramente estético) se quedó en `Update()`, no le hace falta el paso fijo.

**De paso, se aprovechó para aplicar los otros 2 pedidos de esta ronda:**
- **Rango más grande** (se sentía chico): `Vortex Pull Radius` 1.4 → **2**, `Vortex Kill Radius` 0.25 → **0.35**, `Vortex Scale` (tamaño visual) 1.6 → **2.2** (mismo criterio de siempre: el alcance real y el dibujo tienen que verse parejos). `Vortex Pull Speed` subió de 14 a **18** y `Vortex Spiral Strength` bajó un toque, de 0.88 a **0.86**, para mantener el mismo margen de seguridad ante el radio más grande (confirmado con una nueva simulación: converge entre 1.3s y 2.2s según qué tan lejos del centro entre el goblin, bien lejos de los ~5.5s de `Vortex Lifetime`).
- **Goblin atorado en pared/hueco tras sobrevivir:** `GoblinAI.ReleaseFromVortex()` ahora primero chequea si el goblin quedó parado en piso caminable (`GridPathfinder.IsWalkableWorld`, ya existía). Si sí, el collider vuelve a ser sólido de una, como siempre. Si NO (quedó atravesando una pared o un hueco, algo que el vórtice sí le permite mientras dura el arrastre), en vez de "trabar" el collider sólido justo ahí, entra en un estado nuevo de gracia (`isReturningToFloor`, hasta `Vortex Return To Floor Max Duration` = 2.5s por defecto): el collider se queda en trigger y el goblin camina derecho hacia la celda caminable más cercana (nuevo `GridPathfinder.FindNearestWalkable`, busca anillo por anillo alrededor de su posición) hasta pisarla — recién ahí (o si se agota el tiempo de gracia, tope de seguridad) recupera el collider sólido y sigue con su IA normal.

**Falta en el Editor:** nada obligatorio, son valores nuevos con default ya puestos en `Arrow.prefab` y en el código. Si el rango sigue sintiéndose chico o grande, es `Vortex Pull Radius`/`Vortex Scale` en el Inspector del prefab `Arrow` (sección "Flecha de Vórtice") — subilos juntos y en una proporción parecida para que el dibujo siga coincidiendo con el alcance real. Probá: tirale una Vórtice a un grupo, confirmá que ahora sí varios goblins terminan cayendo al centro (no solo girando para siempre) y que si dejás que el vórtice se apague con alguno todavía girando, ese goblin no queda pegado en una pared/hueco al liberarse.

## 5.25 Orbe Orbital: ahora son corazones rojos envueltos en fuego azul

Pedido puntual sobre la habilidad de esferas girando alrededor del jugador: que tengan forma de corazón rojo, con un efecto de partículas como si estuvieran ardiendo en fuego azul.

**`OrbitalOrbsAbility.cs`:**
- El sprite de relleno (`GetFallbackOrbSprite`, se usa si dejás `Orb Sprite` en None) pasó de ser una esfera gris a un corazón rojo — generado con la curva implícita clásica del corazón `(x²+y²-1)³ ≤ x²y³`, mismo truco de "textura generada por código" que el resto del juego.
- `Orb Color` (el tinte que se multiplica sobre el sprite) pasó de un celeste a **blanco** — así el corazón se ve de su color real en vez de teñido; si algún día le asignás un sprite propio con su color ya definido, tampoco se lo va a alterar.
- Nuevo: cada pocos instantes (`Ember Particle Interval`, 0.12s por defecto) se dispara una ráfaga chica de partículas azules en la posición de cada orbe activo (`Ember Particle Color`/`Count`/`Size`) — el mismo truco que ya usa `BurningEffect` para el "fuego ambiente" de un goblin envenenado... digo, quemándose (ráfagas cortas y frecuentes en vez de un `ParticleSystem` de Unity de verdad), para que se sienta que están ardiendo todo el tiempo sin agregar un sistema de partículas nuevo al proyecto.

**Bug real encontrado de paso:** la escena ya tenía `Orb Color` guardado a mano en un celeste (`{r: 0.74, g: 0.90, b: 1}`) desde antes — se corrigió directo en `SampleScene.unity` a blanco, si no el corazón rojo nuevo iba a salir teñido de celeste pese al cambio en el código (mismo patrón de "valor viejo guardado en la escena pisa el default nuevo del script" que ya apareció varias veces con otros prefabs).

**Falta en el Editor:** nada obligatorio. Si tenés arte propio de corazón, asignalo en `Orb Sprite` (con `Orb Color` en blanco para que se vea con sus colores reales, o tintealo a gusto). Probá: activá/dátela de prueba y confirmá que las 3 (o más, según nivel de mejora) formas girando alrededor tuyo ahora se ven como corazones rojos con chispitas azules alrededor en vez de esferas lisas.

## 5.26 Economía de loot de flechas especiales: rebalanceo general (se sentían demasiado generosas)

El usuario reportó juntar unas 100 flechas de veneno en pocos reinicios, y que la Explosiva sigue pegando muy fuerte — pidió analizar bien qué porcentajes usar. La causa principal: `GoblinAI.HandleDied()` tira, **en CADA goblin muerto**, una probabilidad INDEPENDIENTE por cada uno de los 8 tipos especiales ya desbloqueados (no una sola tirada "a ver si sale una especial cualquiera") — con `Special Arrow Drop Chance Multiplier` en 0.5 (la mitad de la chance de flecha normal, ~85%) cada tipo salía casi la mitad de las veces, y el Veneno todavía tenía un bono extra (`Poison Drop Chance Bonus Multiplier`=1.5) para compensar que pega más flojo — sumando las 8 tiradas, un goblin cualquiera soltaba en promedio más de 3 flechas especiales, la mayoría rondas de decenas de goblins por partida. Con eso, "100 de las venenosas" no era un bug puntual, era el resultado esperado de esas probabilidades.

**Cambios en `GoblinAI.cs`:**
- `Special Arrow Drop Chance Multiplier`: 0.5 → **0.12** (recorte grande a la base de la que salen todas). Con `Arrow Drop Chance`=0.85 sin Suerte, esto deja la chance base de una especial cualquiera en ~10% por goblin (antes ~42%).
- `Poison Drop Chance Bonus Multiplier`: 1.5 → **1.3** (el Veneno sigue compensando por ser más débil, pero menos extremo).
- Dos multiplicadores nuevos, aplicados sobre esa misma base, para las dos flechas más fuertes — al revés que el Veneno, para abajo: **`Explosive Drop Chance Multiplier`** (0.5) y **`Vortex Drop Chance Multiplier`** (0.3, la más escasa de las 8 — instakill + arrastra en área a todo alrededor, es la más fuerte de todas).
- La flecha normal (`Arrow Drop Chance`) no se tocó — es la munición base, tiene que seguir sintiéndose abundante.

**Cofres/Cajas (`LootDropperBase.cs`):** al abrir uno, la especial que garantiza (`Special Arrow Chance`, sigue en 1 = siempre da una) antes se elegía uniforme entre las 8 (1/8 cada una); ahora es un sorteo con **peso** (`SpecialTypeWeights`: 1 para la mayoría, 0.5 Explosiva, 0.3 Vórtice) — sigue garantizando descubrir alguna, pero es menos probable que te toque justo una de esas dos.

**Explosiva más floja (`Arrow.cs` + `Arrow.prefab`):** `Explosion Damage Multiplier` bajó de 2 a **1.4** — de paso se corrigió que el prefab tenía guardado un 2 mientras el código por defecto ya decía 1.5 (otro caso del mismo bug de siempre: el valor viejo del prefab pisaba el default del script, así que una rebaja anterior en el código nunca había llegado a la flecha real).

**Vórtice da menos munición (`ArrowPickup.cs`):** como se pidió, la de Vórtice ahora es la única con su propio monto — **`Vortex First Time Amount`** = 5 (antes compartía el `Special First Time Amount`=10 del resto) y **`Vortex Repeat Amount`** = 3 (antes 5). El resto de las especiales no cambió (10 la primera vez, 5 después).

**De paso, aprovechando que ya estaba en esta flecha:** `Vortex Absorbed Loot Chance` (probabilidad de que un goblin tragado por el remolino suelte loot) bajó de 0.9 a **0.25** — quedó en 0.9 desde la ronda 1 a propósito, "alto mientras se prueba", avisado en su momento por el propio usuario; con el vórtice ya funcionando bien después de 4 rondas de ajustes, tiene sentido bajarlo por fin al valor real.

**Falta en el Editor:** nada obligatorio, son valores nuevos con default ya puestos en el código y en `Arrow.prefab`. Como esto es un ajuste de sensación de juego y no algo que se pueda verificar con matemática pura, jugá unas rondas y fijate cómo se siente — todos estos números están expuestos en el Inspector (`GoblinAI` para la frecuencia por goblin, `LootDropperBase`/`Chest`/`Breakable Crate` para los pesos de cofres/cajas, `ArrowPickup` para las cantidades) por si hace falta afinar más para un lado o el otro.

## 5.27 Estante de Libros: collider tras romperse, la habilidad salía tapada por el mueble, y ángulo de disparo propio para habilidades

Tres problemas reportados después de probar 5.23:

**1. El collider debía seguir bloqueando el paso una vez roto.** `BreakableLootObjectBase.HandleBroken()` desactiva el collider justo antes de llamar a `OnBroken()` (pensado para la Caja, que de todas formas desaparece del todo medio segundo después). El Estante no desaparece nunca, así que dejarlo desactivado abría un hueco caminable donde antes había un mueble sólido. `Bookshelf.OnBroken()`/`HandleAlreadyBroken()` ahora lo vuelven a activar — sigue sin poder golpearse (`Health.TakeDamage` ya no hace nada una vez en 0) pero sigue siendo sólido.

**2. La habilidad soltada aparecía tapada por el propio mueble.** Causa: el Estante usa Z de mundo (no Sorting Layer con nombre) para ordenarse contra sí mismo — la base está en Z=-1 y el hijo "Books" en Z=-2 (más cerca de cámara, por eso se dibuja encima, a propósito). El loot se instanciaba en `transform.position` (Z=-1, empatado con la base y DETRÁS de los libros) — por eso salía "por debajo". Se agregó **`Loot Spawn Forward Offset`** (nuevo, default 2) en `LootDropperBase` — todo el loot (monedas, flechas, habilidades) ahora nace 2 unidades de Z más "al frente" que el objeto que lo suelta, así siempre gana el empate contra cualquier decoración encima suyo. Aplica también a Cofre/Caja, no solo al Estante (incluso si ahí no se notaba el problema).

**3. Ángulo de disparo propio para las habilidades.** Antes las habilidades compartían `Scatter Facing Direction`/`Scatter Cone Half Angle` (un Vector2 + medio ángulo) con monedas/flechas. Se agregó un par dedicado, en grados (más intuitivo): **`Ability Scatter Angle`** (default 90° = "arriba", medido como Unity: 0°=derecha, 90°=arriba) y **`Ability Scatter Angle Range`** (default 45°, el ± de aleatoriedad alrededor de ese ángulo) — independiente del ángulo que uses para el resto del loot.

**Falta en el Editor:** nada obligatorio, son valores nuevos con default ya puestos. Si en algún Cofre/Caja/Estante en particular el loot sigue apareciendo tapado, subí `Loot Spawn Forward Offset` un poco más en ESA instancia; para elegir hacia dónde salen disparadas las habilidades de cada mueble, ajustá `Ability Scatter Angle`/`Ability Scatter Angle Range` en el Inspector de `Bookshelf`/`Chest`/`Breakable Crate`.

## 5.28 Nueva habilidad pasiva (18va): Trampas al Morir + la Explosiva ahora también quema a todos los que agarra

**Explosiva + quemadura (`Arrow.cs`):** `ApplyExplosion` ahora, además del daño con caída por distancia de siempre, le aplica `ApplyBurning` (el mismo fuego de la Flecha de Fuego, escalado igual por ronda) a **todos** los goblins que agarra la explosión, no solo al que recibió el flechazo directo — un solo tiro deja ardiendo a todo el grupo.

**Trampas al Morir (18va habilidad especial, pasiva):** mientras esté desbloqueada, cada goblin que muere (y suelta loot — mismo chequeo que monedas/flechas) tiene una probabilidad (`Death Trap Drop Chance`, 12% por defecto) de dejar una trampa tirada cerca de donde cayó. Mismo patrón de siempre: se desbloquea agarrando el item que sueltan cofres/cajas/estantes, permanente, sin apretar nada.

- **Extensible a propósito:** en vez de un campo fijo para "la trampa de pinchos", `GoblinAI.cs` tiene un array **`Death Trap Prefabs`** — se elige uno al azar cada vez. Hoy solo va a tener una entrada (Pinchos); el día que haya otro tipo de trampa (hielo, fuego, lo que sea), se agrega ahí mismo sin tocar código.
- **La trampa "cae" con gravedad, no aparece de golpe:** nuevo componente **`FallingTrapSpawn.cs`** — se agrega por código apenas se instancia, arranca arriba (`Death Trap Fall Height`) y baja con una curva que acelera (tipo gravedad real) hasta su posición final en `Death Trap Fall Duration` segundos, con una nube de polvo al aterrizar. Mientras cae, el collider y el propio comportamiento de la trampa quedan desactivados — no puede lastimar a nadie en el aire.
- **Encaje perfecto a la grilla del Tilemap:** se elige un punto al azar dentro de `Death Trap Scatter Radius` alrededor de la muerte del goblin, y se ajusta con **`GridPathfinder.FindNearestWalkable`** (nuevo método, reusa el mismo Tilemap que ya usa el pathfinding — buscado en 5.24 para el "regreso a piso jugable" del Vórtice) — busca anillo por anillo la celda caminable más cercana y devuelve su centro exacto, así la trampa nunca cae encima de una pared o un hueco, ni queda a mitad de camino entre dos celdas.
- **La trampa solo lastima goblins, no al jugador:** `Spike.cs` (la trampa de pinchos, ya existía como trampa fija de mapa) ahora tiene un flag nuevo, **`Only Damage Goblins`** — las trampas puestas a mano en el nivel lo dejan destildado (siguen lastimando al jugador también, como trampas de nivel de siempre), pero la variante que suelta esta habilidad usa un Prefab aparte con esto tildado.
- **HUD:** nuevo `DeathTrapsHud.cs` (mismo patrón mínimo que `LootMagnetHud.cs` — esta habilidad tampoco tiene su propio componente con Update() de por sí, vive toda dentro de `GoblinAI`).
- **Sin mejora propia por ahora** (`AbilityUpgradeRegistry.HasUpgrade` devuelve `false` para esta, igual que Dash e Imán de Loot) — se le puede sumar una después si hace falta.

**Falta en el Editor:**
1. Armá el Prefab de la trampa que suelta esta habilidad: duplicá tu Prefab de trampa de Pinchos existente (el que ya usás puesto a mano en el mapa), renombralo (ej. "Ability Spike Trap"), y en su componente **Spike** tildá **Only Damage Goblins**. NO le agregues `FallingTrapSpawn` a mano — se agrega solo por código al soltarse.
2. En el/los Prefab(s) de `Goblin`, en la nueva sección "Habilidad especial Trampas al Morir", arrastrá ese Prefab nuevo al array **`Death Trap Prefabs`** (Size 1, Element 0).
3. Armá el item de desbloqueo: mismo prefab `AbilityPickup` de siempre — asignale un sprite en **`Trampas Al Morir Sprite`** si querés uno propio (si no, usa el sprite que ya traiga el Prefab).
4. Para el ícono en el HUD: agregá el componente **`Death Traps Hud`** en algún GameObject del Canvas (el mismo que ya tengan las otras habilidades) y asignale una fila de ícono nueva en **`Death Traps Hud Row`** (podés duplicar la fila del Imán de Loot como punto de partida).
5. Probá: activá la habilidad (agarrando el item o forzando `PlayerProgress.DeathTrapsUnlocked = true` a mano), matá varios goblins y confirmá que de vez en cuando cae una trampa de pinchos desde arriba, encajada prolijo en una celda del piso — pisala vos mismo (no debería lastimarte) y hacé que un goblin la pise (si te queda alguno vivo cerca) para confirmar que a ELLOS sí les pega. También tirale una Explosiva a un grupo y confirmá que todos los que agarró la explosión quedan ardiendo, no solo el del centro.

## 5.29 Caja/Estante sin barra de vida — no era un bug de código, faltaba el paso de Editor

El usuario notó que romper una Caja o un Estante no muestra ninguna barra de vida (solo el "-HP" flotante). Revisando la escena: `WorldHealthBar.cs` ya soporta exactamente lo pedido desde 5.11 (`Show Only While Damaged` — arranca oculta, se muestra al recibir un golpe, se vuelve a ocultar sola pasado `Hide Delay After Last Hit` sin más golpes) pero **nunca se llegó a agregar el componente** a ninguna Caja ni al Estante en la escena — la única instancia de `WorldHealthBar` que existe hoy es la del Centro de Energía (siempre visible, `Show Only While Damaged` destildado). No hacía falta ningún cambio de código, solo se subió el default de `Hide Delay After Last Hit` de 2 a **5 segundos**, como se pidió.

**Falta en el Editor (para cada Caja y para el Estante):**
1. Creá un GameObject **hijo** (ej. "HealthBarAnchor") del objeto.
2. Adentro de ESE, otro hijo más (ej. "BarVisual") — ahí van el/los `SpriteRenderer` de la barra (fondo + relleno; para el relleno podés copiar directo el GameObject **`GoblinBarFill`** de adentro del Prefab `Goblin` como punto de partida, ya tiene el sprite, la escala y la posición en Z correctas para que se dibuje bien al frente).
3. En "HealthBarAnchor", agregá el componente **`World Health Bar`** y asignale: **`Target`** = el `Health` de la Caja/Estante, **`Fill Transform`** = el transform del relleno (adentro de "BarVisual"), **`Show Only While Damaged`** = tildado, **`Visual Root`** = "BarVisual" (el hijo — NUNCA "HealthBarAnchor", que es donde vive el script).
4. Repetí para cada instancia (o hacelo una vez en el Prefab de la Caja si todas comparten uno).
5. Probá: pegale una vez a una Caja/Estante y confirmá que aparece la barra achicada según el daño, y que se oculta sola si pasan 5 segundos sin volver a pegarle.

## 5.30 Boomerang: cuando salen varios a la vez, ahora uno tras otro en vez de todos juntos

Con la mejora propia de Boomerang en niveles 2 y 5 salían 2-3 boomerangs, pero los 3 arrancaban a volar en el MISMO instante (`LaunchVolley` los lanzaba a todos en un solo `foreach`, sin ninguna espera entre ellos) — el usuario lo sentía como una sola ráfaga simultánea, no como varios lanzamientos.

`BoomerangAbility.cs`: `LaunchVolley` ahora arranca una coroutine (`LaunchVolleyRoutine`) que lanza los boomerangs de a uno, esperando **`Multi Throw Stagger Delay`** (nuevo, default 0.12s) entre uno y el siguiente — mismo origen y mismo abanico de ángulos de siempre (`Multi Throw Angle Spread`), solo que ahora escalonados en el tiempo.

**Falta en el Editor:** nada obligatorio, valor nuevo con default ya puesto. Si el delay se siente muy poco o demasiado notorio, ajustá `Multi Throw Stagger Delay` en el Inspector de `BoomerangAbility`.

## 5.31 Barricadas comprables (pendiente — pedido grande, se deja para después)

Idea anotada (no implementada todavía, a pedido explícito del usuario de dejarla para más adelante): el jugador podrá **comprar** barricadas en la tienda y **colocarlas donde quiera** en el mapa para tapar el camino de los goblins, con la misma vida máxima que el jugador. Esto necesita, como mínimo: un modo de "colocación" (elegir posición con el mouse/teclado antes de confirmar), validar que la casilla elegida sea válida (no bloquear el único camino hacia un centro, no superponerse con otra barricada/pared), integrarla con el pathfinding de los goblins (`GridPathfinder`) para que la rodeen, y decidir si se puede volver a levantar o es de un solo uso por partida. Se retoma cuando el usuario lo pida.

## 5.32 Vórtice, ronda 5: se tiró la fórmula y se rehízo — el problema no eran los números, era el método

El usuario reportó que el vórtice "hace cosas raras: lanza a los enemigos lejos, no giran correctamente, o de plano no funciona". Analizando el cálculo completo aparecieron **6 fallos reales**, y los dos primeros explican solos casi todo lo que se veía:

**1. El efecto honda (esto es lo que "lanzaba a los enemigos lejos").** `GoblinAI.ReleaseFromVortex()` nunca limpiaba `knockbackVelocity`/`knockbackTimer` ni ponía `rb.velocity` en cero. Cuando un goblin salía del radio de arrastre, se liberaba **con los 18 u/s tangenciales del último paso todavía cargados durante ~0.15s** — o sea, salía disparado en línea recta unas 2.7 unidades, más que todo el radio del vórtice. Era literalmente una honda.

**2. La ronda 4 no arregló lo que creía haber arreglado.** El cálculo se movió de `Update()` a `FixedUpdate()`, pero la velocidad se seguía **aplicando** en `GoblinAI.Update()` (`rb.velocity = knockbackVelocity`). O sea: la dirección se muestreaba a paso fijo, pero se actuaba a paso de frame, con hasta 1-2 pasos de física de retraso. El error de Euler hacia afuera seguía intacto, solo que ahora era más difícil de ver en el código.

**3. Velocidad constante ⇒ la velocidad angular explota cerca del centro.** `Pull Speed` era el módulo de un vector *normalizado*: 18 u/s a cualquier distancia. A radio 0.4 eso da ω ≈ 39 rad/s = **44° por paso de física**. Eso no es una órbita, es un polígono de 8 lados — se ve como vibrar o teletransportarse, no como girar.

**4. El radio de muerte se podía saltear de largo.** El goblin avanzaba 18 × 0.02 = **0.36 unidades por paso**, y `Vortex Kill Radius` era 0.35. Podía cruzar la zona de muerte entera en un solo paso sin que `dist <= killRadius` se cumpliera nunca, salir por el otro lado y seguir girando.

**5. `Time.deltaTime` dentro de `FixedUpdate`** (el giro del propio goblin sobre su eje): el mismo bug de framerate que supuestamente se había arreglado en la ronda 4.

**6. La fórmula desperdiciaba casi toda la velocidad.** En el borde del radio, la mezcla normalizada dejaba solo un **16%** de componente radial. El margen de convergencia era de hilo — de ahí los avisos de "zona inestable" que había en el propio código y en los tooltips del Inspector.

### Se confirmó simulando las dos fórmulas

Se reimplementó la fórmula VIEJA en una simulación aparte (no se puede correr Unity desde acá) con sus valores de la ronda 4 (`Pull Speed`=18, `Strength`=0.86, `Tightness`=4):

| paso | goblin entrando en el borde (r=2) |
|---|---|
| 0.02s (50 Hz) | tragado en 1.46s, 3.6 vueltas ✔ |
| 0.05s (20 Hz) | **se escapa del radio a los 0.05s y sale disparado a 18 u/s** ✘ |
| 0.1s (10 Hz) | **se escapa a los 0.10s, llega a radio 2.47 antes de salir volando** ✘ |

O sea: la fórmula vieja solo funcionaba en el caso perfecto de 50 Hz exactos. Con cualquier paso más grande **todos** los casos terminaban en "sale disparado", que es exactamente lo que reportó el usuario.

### El arreglo: no se integra nada, la trayectoria es una fórmula cerrada

En vez de calcular una dirección de tirón y empujar esperando que la curva cierre sola, ahora cada goblin atrapado guarda su radio y ángulo iniciales, y su posición exacta sale de un único número de progreso `p` (0 = recién atrapado, 1 = tragado):

```
radio  = radio0 * (1 - p^diveEase)
ángulo = ángulo0 ± 2π * vueltas * p^swirlEase
pos    = centro + (cos ángulo, sin ángulo) * radio
```

Lo que sale **gratis** de escribirlo así, sin depender de ningún ajuste fino:

- El radio baja siempre y llega a 0 justo en `p=1`: **es matemáticamente imposible que quede orbitando**. Se terminó la "zona inestable" y los avisos de "no lo subas de más".
- Da **exactamente** las vueltas que le pidas, un número que se elige a dedo en vez de salir de rebote de la física.
- No hay error de integración, así que el framerate no puede afectarlo (se verificó: mismo tiempo y mismas vueltas con pasos de 0.02s, 0.05s y 0.1s — lo único que cambia con lag es la suavidad del dibujo, no el resultado).
- La duración se recorta sola a la vida que le queda al vórtice, así que **siempre** cae al centro antes de que se acabe `Vortex Lifetime`, que era justo lo pedido.

Y sobre todo: el vórtice ahora **escribe la posición** del goblin (`GoblinAI.MoveWhileVortexCaught`, con la velocidad forzada a cero en cada paso) en vez de pasarle una velocidad. Al no quedar ninguna inercia guardada, es imposible que un goblin salga disparado al liberarse — el fallo #1 no puede volver a pasar ni por accidente.

Efecto secundario bueno: un goblin atrapado ya **no puede escaparse** del radio a mitad de camino. El radio solo decide a quién agarra el remolino, no quién sigue agarrado. Eso también elimina el "pop" de tamaño que se veía cuando un goblin cruzaba el borde para afuera y para adentro varias veces seguidas.

### Cambios de API (`GoblinAI.cs`)

- `ApplyVortexPull(velocity, duration)` → reemplazado por **`EnterVortex()`** (marca al goblin como atrapado, lo hace invulnerable, le pone el collider en trigger y le corta todo el estado de movimiento anterior) y **`MoveWhileVortexCaught(position)`**.
- `Update()` tiene una rama nueva al principio: si está atrapado, pone la velocidad en cero y corta — el vórtice manda sobre todo (congelamiento, vuelta al piso, knockback, pathfinding).
- `ReleaseFromVortex()` ahora limpia `knockbackVelocity`/`knockbackTimer`/`path` y pone `rb.velocity` en cero antes de devolverle el control a la IA.
- Se blindó un caso que ya estaba latente: si el vórtice agarraba a un goblin que venía de la gracia post-vórtice (`isReturningToFloor`, con el collider ya en trigger), guardaba "trigger" como su estado original y el goblin quedaba atravesando paredes para siempre. Ahora no se pisa el valor guardado en ese caso.

### Campos del Inspector (sección "Flecha de Vórtice" en `Arrow`)

Los tres campos cuyo significado cambió se **renombraron a propósito**, para que Unity descarte el valor viejo ya serializado en `Arrow.prefab` y tome el default nuevo (si se mantenía el nombre, `Pull Speed`=18 hubiera quedado pegado con un significado completamente distinto). También se limpió la clave huérfana `vortexPullSpeed: 18` del prefab.

| Antes | Ahora | Default | Qué hace |
|---|---|---|---|
| `Vortex Pull Speed` (18) | **`Vortex Absorb Duration`** | 1.8 | Cuánto tarda en ser tragado un goblin agarrado justo en el borde. Control principal de velocidad. |
| `Vortex Spiral Strength` (0.86) | **`Vortex Orbit Turns`** | 2.8 | Cuántas vueltas completas da antes de caer. Número exacto, no puede romper la convergencia. |
| `Vortex Spiral Tightness` (4) | **`Vortex Dive Ease`** | 2.5 | Qué tan tarde se zambulle (1 = espiral pareja; más alto = gira cerca del borde y cae de golpe al final). |
| — | **`Vortex Swirl Ease`** (nuevo) | 2.2 | Cuánto **acelera** el giro hacia el final. |

`Vortex Swirl Ease` resultó ser el campo que más cambia la sensación: con 1.4 el goblin arrancaba a 15 u/s de golpe apenas lo agarraban (se leía como "lo tiró"); con 2.2 arranca a **0.3 u/s** y acelera hasta ~17 en el medio de la espiral. Es la diferencia entre "el vórtice lo lanzó" y "el vórtice lo está chupando".

Números medidos con los defaults nuevos (goblin entrando por el borde, r=2): tragado en **1.68s**, **2.41 vueltas**, velocidad inicial 0.3 u/s, máxima 16.9 u/s, paso angular máximo 22.5° (y eso pasa a radio 0.32, con el goblin ya al 19% de su tamaño). Con `Vortex Lifetime` en 5.5s hay margen de sobra.

**Falta en el Editor:** nada obligatorio. Los 4 campos nuevos toman sus defaults del código (el prefab no tenía guardados los viejos, salvo `Pull Speed`, que se limpió). Probá tirarle una Vórtice a un grupo y confirmá las 3 cosas que fallaban: que **ninguno sale disparado**, que giran varias vueltas en espiral de verdad, y que **todos** terminan cayendo al centro. Si querés más/menos vueltas es `Vortex Orbit Turns` (subilo sin miedo, ya no hay zona inestable); si lo querés más rápido o más lento, `Vortex Absorb Duration`.

## 5.33 Vórtice, ronda 6: cuando agarraba a varios, todos se movían exactamente igual

El usuario reportó que con un solo goblin se veía bien, pero que cuando el vórtice agarra a 3 a la vez "los 3 se mueven exactamente igual y no se mira natural".

**Causa:** era literal, no una impresión. En la ronda 5, la duración y las vueltas de cada goblin salían **determinísticamente** de su distancia de entrada (`reach`). Dos goblins agarrados a la misma distancia — que es exactamente lo que pasa en un grupo apretado alrededor del punto de impacto — recibían valores *idénticos* y arrancaban en el mismo paso de física. Resultado: recorrían la misma espiral con la misma velocidad angular, manteniendo la separación inicial entre ellos de principio a fin. El grupo giraba en bloque, como un plato giratorio, y los tres se zambullían al centro en el mismo fotograma.

Se confirmó simulando 3 goblins entrando a la misma distancia, separados 120° entre sí, y midiendo cuánto se corren entre ellos a lo largo del recorrido: **exactamente 0.000° de desfase y 0.00 unidades de separación radial**. Movimiento de plato giratorio, matemáticamente perfecto.

**Arreglo:** cada goblin se lleva ahora su **propia copia** de las curvas, corrida al azar en el momento de ser agarrado (`VortexEffect.Jitter`): vueltas, duración, momento de la zambullida (`dive`), aceleración del giro (`swirl`) y velocidad de su giro sobre el propio eje. Más un **bamboleo radial** chico y propio de cada uno (se acerca y se aleja un poco mientras gira, con signo y frecuencia al azar, en vez de seguir una curva perfecta).

Lo que más rompe el efecto de plato giratorio es la variación en las **vueltas**, porque es lo que les da velocidades angulares distintas — las otras son el condimento.

Todo eso se controla con **un solo campo nuevo** en el Inspector de `Arrow`:

- **`Vortex Variation`** (0 a 1, default **0.35**) — en 0 vuelve al comportamiento determinista de la ronda 5 (útil si alguna vez hay que depurar algo); subirlo desparrama más a cada goblin.

**Ninguna de las garantías de la ronda 5 se toca.** La variación reparametriza las curvas, no les cambia la forma: el radio sigue bajando siempre y llegando a 0, así que sigue siendo imposible que un goblin quede orbitando. El bamboleo es multiplicativo y se apaga hacia el final (factor `1-p`), así que no puede tocar la zambullida. Y el recorte de la duración a la vida que le queda al vórtice se aplica **después** de sortear la variación, así que "siempre cae antes de que se apague" sigue valiendo pase lo que pase.

Medido sobre 3 goblins entrando a la misma distancia (1000 tiradas por nivel, RNG real):

| Variation | desfase angular entre los 3 | separación radial | los 3 caen separados por | último en caer (peor caso) |
|---|---|---|---|---|
| 0 | 0° | 0.00 u | 0.000s (al unísono) | 1.68s |
| 0.20 | ~116° | 0.23 u | 0.099s | 1.78s |
| **0.35** | **~193°** | **0.38 u** | **0.171s** | **1.86s** |
| 0.60 | ~308° | 0.60 u | 0.300s | 2.00s |
| 1.00 | ~461° | 0.89 u | 0.495s | 2.22s |

Con `Vortex Lifetime` en 5.5s hay margen de sobra incluso en 1.0. **Cero fallos de convergencia en 3000 tiradas** por nivel.

Un detalle honesto sobre cómo se ve: la desincronización se va **acumulando** a lo largo de la espiral, no es instantánea. Como `Swirl Ease` (2.2) hace que arranquen muy lento (~0.3 u/s), durante la primera fracción de segundo los goblins agarrados juntos todavía se ven parecidos; de ahí en adelante se despegan. Si querés que se note diferente desde el primer instante, subí `Vortex Variation`.

**Falta en el Editor:** nada obligatorio, `Vortex Variation` toma su default del código. Probá tirarle una Vórtice al medio de un grupo de 3 o más y confirmá que cada uno hace su propia espiral y que caen uno tras otro en vez de todos juntos. Si todavía se ve muy coordinado, subilo a 0.5-0.6; si se ve demasiado desparramado (como si no fuera el mismo remolino tirando de todos), bajalo a 0.2.

## 5.34 Ability Pickup: caía para siempre por gravedad + siempre mostraba el ícono de la daga

Dos bugs reales, los dos directo en `Ability Pickup.prefab` (no en el código):

**Caía sin parar hasta salirse de pantalla:** el prefab tenía un `Rigidbody2D` con `Body Type: Dynamic` y `Gravity Scale: 1` — ni `CoinPickup` ni `ArrowPickup` tienen nada así (`PickupBase` mueve el `transform` a mano, no usa física). Con eso puesto, Unity le aplicaba gravedad real cada frame y como no había nada abajo para frenarlo, seguía cayendo para siempre. Sacado del todo.

**Siempre salía el ícono de la Daga:** el prefab tenía DOS GameObjects hijos sueltos ("New Sprite" y "New Sprite (1)"), cada uno con su propio `SpriteRenderer` — uno de ellos apuntaba exactamente al mismo sprite que `Daga Automática Sprite`. Ninguno de los dos lo toca `AbilityPickup.ApplySprite()` (que solo cambia el sprite del `SpriteRenderer` del objeto RAÍZ) — quedaban ahí siempre visibles tapando el ícono correcto que sí se actualizaba por atrás, sin que se notara. Se borraron los dos; ahora solo queda el `SpriteRenderer` del objeto raíz, que sí responde a `abilityType`.

**De paso, quedó anotado (no tocado, puede ser a propósito):** `Rafaga De Huesos Sprite` usa el mismo ícono que `Hueso Rebotante Sprite`, y `Vampiro Acompañante Sprite` el mismo que `Crossbow Sprite` — si no era intencional (ícono de relleno compartido), asignales uno propio a cada una en el Inspector de `Ability Pickup`.

**Falta en el Editor:** nada — quedó arreglado directo en el archivo del Prefab. Probá: soltá varias habilidades distintas de un cofre/caja/estante y confirmá que (a) se quedan quietas en el piso después de desparramarse, sin seguir cayendo, y (b) cada una muestra su propio ícono.

## 5.35 Flecha Perforante: ahora pierde fuerza en cada enemigo que atraviesa

Antes pegaba exactamente el mismo daño a cada goblin que cruzaba en su camino, sin importar cuántos ya había atravesado. Ahora, en `Arrow.cs`, cada golpe de una Perforante se multiplica por `(1 - Piercing Damage Falloff Per Hit) ^ (cantidad de enemigos ya atravesados antes de este)` — con el default (10%): el primero recibe el 100%, el segundo 90%, el tercero 81%, el cuarto 72.9%, etc. (nunca baja de 1 de daño). Mismo criterio multiplicativo que ya usa la caída de daño de la Explosiva por distancia, solo que acá el "paso" es cada enemigo en vez de la distancia.

**Falta en el Editor:** nada obligatorio, valor nuevo con default en 10% ya puesto (`Piercing Damage Falloff Per Hit`, sección "Flecha Perforante" en el Inspector de `Arrow`). Si querés que pierda fuerza más rápido o más despacio, ajustalo ahí — en 0 vuelve al comportamiento de siempre (mismo daño a todos).

## 5.36 Ability Pickup ahora invisible tras sacar los sprites hijos de 5.34 — se forzó el Sorting Order

Después de sacar los dos GameObjects hijos sobrantes de `Ability Pickup.prefab` (5.34), el usuario reportó que ahora las habilidades sueltas no se ven NADA (ícono invisible), aunque se siguen pudiendo recoger acercándose. Investigado a fondo (código, prefab, import del sprite de un ícono) sin encontrar una causa 100% confirmada — la sospecha con más sustento: el `SpriteRenderer` del pickup siempre tuvo `Sorting Order: 0`, igual que cajas/decoración/otros objetos sueltos en el piso (todos en el Sorting Layer "Default", donde el desempate entre iguales lo decide la posición Z). Antes, el hijo "New Sprite" que se borró puede haber estado ganando ese desempate casi siempre por casualidad; sin él, el ícono real queda al mismo nivel que cualquier otra cosa alrededor y puede terminar dibujado detrás.

**Arreglo defensivo (`AbilityPickup.cs`):** nuevo campo **`Sprite Sorting Order`** (default 8) que se fuerza por código en `Awake()`, junto con `spriteRenderer.color = Color.white` (por si alguna vez quedó un tinte raro guardado) — mismo criterio que ya usan el meteorito (15), el vórtice (5) y los orbes (6) para garantizar que se dibujen por encima de cualquier cosa del piso.

**Si esto NO resuelve la invisibilidad**, hace falta un dato que no se puede sacar leyendo archivos: en Play, seleccionar en la Hierarchy una habilidad recién soltada y mirar el campo `Sprite` del `Sprite Renderer` en el Inspector — si aparece un thumbnail válido pero no se ve en la escena, es 100% un tema de sorting/profundidad (subir aún más `Sprite Sorting Order`); si el campo aparece vacío/None, el bug está en otro lado (`ApplySprite()` no está resolviendo ningún sprite para ese tipo) y hay que mirar ahí.

**Falta en el Editor:** nada obligatorio, default ya puesto. Probá soltar varias habilidades y confirmar si ahora se ven. Si alguna sigue sin aparecer, decime si podés hacer el chequeo del Inspector de arriba.

## 5.37 Centro de Energía: flota, pulsa y le orbitan chispas alrededor

Pedido: que el Centro de Energía se sienta más como una fuente de energía de verdad en vez de un sprite plano quieto — flotando, con partículas girando alrededor. Averigüé que hoy el Centro de Energía NO tiene ningún script propio (`EnergyCenter.prefab` es solo Transform + SpriteRenderer estático + `Health` + `HitFeedback` + `Targetable`, nada anima nada), así que se armó todo nuevo desde cero por código.

**`EnergyCenterEffects.cs`** (nuevo, se agrega como componente aparte, no reemplaza nada existente):
- **Flotación**: bamboleo vertical suave (seno) sobre `transform.localPosition`.
- **Pulso**: la escala respira un poco de más a menos, como si "inhalara" energía.
- **Chispas orbitando**: 3 puntos de luz (generados por código, mismo truco que el resto del juego) giran en círculo alrededor a velocidad constante, dejando de a ratos una chispita de estela atrás (reusa `ArrowFx.Burst`, mismo mecanismo que ya usa el fuego ambiente de `BurningEffect` y las llamas azules del Orbe Orbital).

**Por qué es seguro tocar el transform sin romper nada:** `HitFeedback` (ya estaba en el Centro de Energía) solo cambia el COLOR del sprite al recibir un golpe — el knockback que también sabe aplicar busca un `PlayerController` o un `GoblinAI` en el mismo GameObject para dárselo, y el Centro de Energía no tiene ninguno de los dos, así que ese knockback ya era un no-op ahí. Nada más toca `transform.position`/`localScale` del Centro, así que la flotación y el pulso no compiten con nada.

**Actualización — el usuario pidió que el sprite en sí también sea un corazón, "así como los orbes":** `EnergyCenterEffects.Awake()` ahora reemplaza el sprite del `SpriteRenderer` del propio Centro por un corazón generado por código — misma curva implícita y mismos colores que `OrbitalOrbsAbility.GetFallbackOrbSprite()` (ver 5.25), solo que a más resolución (64px en vez de 24, se ve mucho más grande en pantalla que un orbe). Nuevo campo opcional **`Core Sprite`** por si en algún momento se le quiere asignar arte propio en vez del corazón generado (dejalo en None para el corazón). A propósito el color queda HORNEADO en los píxeles de la textura, no aplicado como tinte sobre `SpriteRenderer.color` — así no compite con `HitFeedback`, que usa ese mismo color para el flash de golpe y lo captura como "original" en su propio Awake().

**Falta en el Editor:** el script es nuevo, así que Unity todavía no le asignó un GUID — no se pudo dejar ya enchufado en el Prefab a mano. Abrí `EnergyCenter.prefab` (o el objeto en la escena) y agregale el componente **`Energy Center Effects`** (Add Component) — no hace falta tocar ningún campo, todos tienen default. Probá: el Centro debería quedar flotando suave y con 3 chispitas celestes girando alrededor todo el tiempo. Si querés más/menos partículas, radio, velocidad de giro o de flotación, todo está expuesto en el Inspector.

## 5.38 El corazón no se veía como uno — cambiada la curva por una geometría más robusta

El usuario probó el corazón nuevo del Centro de Energía y no se veía como un corazón, más bien como una gota redonda. Confirmé el problema simulando la curva a mano: la fórmula algebraica clásica ((x²+y²-1)³ ≤ x²y³) matemáticamente ES un corazón, pero a los tamaños chicos con los que se ve todo en este juego el hueco entre los dos lóbulos queda tan sutil que se pierde — se lee como un óvalo con una abolladura arriba, no como un corazón reconocible.

**Arreglo:** se cambió a una geometría simple y a prueba de escala — dos círculos arriba (los lóbulos) + un triángulo abajo (la punta), como se dibuja un corazón de toda la vida. Se armó **`HeartSpriteFactory.cs`** (nuevo, estático, compartido) para que el Centro de Energía y el Orbe Orbital usen exactamente el mismo generador y se vean idénticos — antes cada uno tenía su propia copia pegada de la fórmula vieja. `OrbitalOrbsAbility.GetFallbackOrbSprite()` y `EnergyCenterEffects.GetFallbackHeartSprite()` ahora solo llaman a `HeartSpriteFactory.Build(size, colorPrincipal, colorSombra)`.

**Falta en el Editor:** nada — mismos componentes ya agregados, la forma se corrige sola en el siguiente Play. Probá y confirmá que ahora se lee claramente como un corazón, tanto en el Centro de Energía como en los orbes.

## 5.39 Disparo Triple: munición infinita arreglada + partículas de impacto genéricas

**Exploit de munición infinita con Disparo Triple.** Un solo disparo gasta 1 munición (`ConsumeAmmo` se llama una sola vez en `Fire()`), pero con la habilidad reparte esa flecha en un abanico de hasta 13 (3 de base + mejoras). Como las 13 quedaban tiradas en el piso y CADA UNA devolvía 1 munición al caminar encima, un solo tiro devolvía hasta 13 — municición infinita a fuerza de tirar despacito y volver a caminar sobre el abanico entero, tal cual lo describió el usuario.

Investigando esto encontré que `Arrow.cs` ya tenía armado (pero nunca conectado) el mecanismo para arreglarlo justo: `SetCollectible(bool)` + el chequeo en `Land()` que hace desaparecer la flecha en vez de dejarla recogible — existía la pieza pero `PlayerAttack.cs` nunca la llamaba. Se conectó: **solo la flecha del medio del abanico (la que apunta exactamente adonde apuntabas) es recogible ahora**; el resto desaparece solo al llegar a su alcance máximo, sin quedar tirada.

**Partículas al golpear un enemigo.** El usuario notó que la flecha Normal (y de paso la Perforante) no tiraban ninguna partícula al golpear, a diferencia del resto de las especiales (Fuego, Veneno, Explosiva, Hielo, Viento, Vórtice, que ya tenían su propia explosión de partículas). Se agregó un `ArrowFx.Burst` genérico también para esos dos casos — sección nueva **"Impacto genérico"** en el Inspector de `Arrow` (color, cantidad, tamaño, vida y dispersión de las partículas, todo ajustable).

**Falta en el Editor:** nada obligatorio, valores nuevos con default ya puestos. Probá: dispará Disparo Triple varias veces despacito y confirmá que solo una de las 3 (o más) flechas del abanico se puede recoger caminando encima — las de los costados deberían desaparecer solas al llegar a su alcance máximo. Pegale a un goblin con una flecha Normal y confirmá que ahora también salta un chispazo de partículas al golpear, igual que ya hacían las especiales.

## 5.40 Ability Pickup seguía invisible — se dejó de usar el SpriteRenderer del Prefab

El arreglo de 5.36 (subir el Sorting Order) no resolvió nada — el usuario confirmó que seguía sin verse. Se investigó mucho más a fondo esta vez:

- **Log del compilador** (`Editor.log`): compila limpio, ni un solo error — solo warnings CS0649 normales de campos `[SerializeField]` (esperable, no es la causa).
- **Log de runtime**: ninguna excepción ni advertencia relacionada a `AbilityPickup`/`SpriteRenderer` en toda la sesión.
- **Import de los sprites de ícono**: se abrió uno directo (`Icon3_1_2.png`, el de Boomerang) — es una imagen válida y visible, no está roto ni vacío.
- **Comparación byte a byte contra `CoinPickup.prefab`** (que sí se ve bien): misma estructura exacta (Transform + SpriteRenderer + CircleCollider2D + script), mismo `m_DrawMode`, sin ninguna diferencia que explique por qué uno se ve y el otro no.

No se encontró una causa concreta. En vez de seguir adivinando sobre el `SpriteRenderer` que ya trae el Prefab en la raíz, se cambió de estrategia: **el ícono ahora se dibuja con un SpriteRenderer creado en caliente por código, en un GameObject hijo nuevo** — el MISMO patrón que ya usan con éxito el Orbe Orbital, las chispas del Centro de Energía y el Vórtice (ninguno de esos depende de un SpriteRenderer preexistente del Prefab). El de la raíz se apaga por código (no se borra del Prefab) en vez de reusarlo.

**De paso, se agregó una red de seguridad que no existía:** si por cualquier motivo ningún sprite propio queda asignado para un tipo de habilidad, antes se quedaba con lo que ya tuviera el SpriteRenderer (ahora uno recién creado, es decir: nada, invisible y sin aviso). Ahora cae a un rombo amarillo genérico generado por código — nunca más debería quedar 100% invisible, aunque sea con un ícono de relleno en vez del correcto.

**Falta en el Editor:** nada — nada que reconfigurar, el cambio es puramente de código. Probá soltar varias habilidades y confirmar si esta vez sí se ven. Si INCLUSO ASÍ siguen invisibles, ya se agotaron las explicaciones razonables por análisis de archivos — en ese caso hace falta mirarlo en vivo: pausar el juego justo cuando cae una, seleccionarla en la Hierarchy, y contarme qué muestra el Inspector para el GameObject "Icon" que cuelga de ella (¿existe? ¿tiene un Sprite Renderer? ¿qué Sprite tiene asignado?).

## 5.41 Centro de Energía: corazón más chico + electricidad saliendo hacia afuera en vez de partículas orbitando

El usuario mandó una imagen de referencia (un ícono de corazón "electrificado", con rayos saliendo hacia todos lados) y pidió tres cosas: que el corazón se vea más chico, que las partículas ya no giren alrededor sino que salgan disparadas desde adentro hacia afuera como electricidad, y acercar la forma/sombreado del corazón a esa referencia.

**Corazón más chico, desacoplado de la escala real del objeto (`EnergyCenterEffects.cs`):** el corazón ahora se dibuja en un GameObject hijo nuevo ("Visual") con su propia escala (**`Core Visual Scale`**, default 0.5) en vez de directo en la raíz — así el tamaño en pantalla se controla aparte sin tocar el `transform` real del Centro (el que usan `Health`/`HitFeedback`/`Targetable`). El pulso de "respirar" ahora anima la escala de este hijo, no la del objeto raíz.

**Electricidad en vez de partículas orbitando:** se sacó el sistema de chispas girando en círculo (`sparkCount`/`orbitRadius`/etc.) y se reemplazó por rayos cortos y quebrados (`LineRenderer`, mismo recurso que ya usa la Flecha de Rayo en `LightningBoltFx.cs`) que salen del centro del corazón hacia un ángulo al azar cada `Bolt Interval` (0.05s por defecto), se desvanecen en `Bolt Lifetime` (0.15s) y desaparecen — con una chispita de partículas en la punta. Todo ajustable: cuántos por tick, largo mínimo/máximo, qué tan quebrado se ve cada uno (`Bolt Jitter`), grosor y color.

**Forma y sombreado más parecidos a la referencia (`HeartSpriteFactory.cs`, compartido con los orbes):** se agregó un borde más oscuro parejo alrededor de todo el contorno (una copia achicada del mismo corazón, todo lo que cae entre las dos siluetas es el borde) y un reflejo claro arriba a la izquierda (blend hacia blanco según la distancia a un punto fijo) — mismo truco que cualquier ícono "gomoso"/brillante. Esto también mejora los orbes, que comparten el mismo generador.

**Falta en el Editor:** nada — los campos viejos de las chispas orbitando (`Spark Count`, `Orbit Radius`, etc.) que ya estaban guardados en el Prefab simplemente se ignoran solos (Unity descarta los campos que ya no existen en el script sin avisar ni romper nada); los campos nuevos de los rayos toman su default de código. Probá y confirmá que el corazón se ve más chico, con el reflejo/borde nuevo, y que la "electricidad" sale disparada desde adentro en vez de girar en círculo.

## 5.42 Electricidad del Centro de Energía: llegaba demasiado lejos — se cambió de rayos de línea a chispas calibradas al radio real

El usuario probó 5.41 y la electricidad se veía mal por dos motivos: quería más partículas (no unas pocas líneas quebradas) y, sobre todo, llegaban MUY lejos — "abarcando todo el recuadro" mientras el corazón ocupaba medio recuadro. Causa real: los rayos de línea (`LineRenderer`) medían 0.35-0.65 unidades FIJAS, sin importar el tamaño real del corazón — y el corazón, después de 5.41 (`Core Visual Scale`=0.5), termina dibujado con un radio de apenas ~0.24 unidades. O sea, cada rayo llegaba a **2-3 veces el propio radio del corazón**, no "apenas pasando el borde".

**Arreglo — el largo ahora se calcula del radio REAL, no un número fijo a ojo:** `HeartSpriteFactory.DomainScale` (0.32, la constante que define qué tan grande queda dibujado el corazón adentro del sprite) se hizo pública, y `EnergyCenterEffects.GetHeartRadius()` la combina con `visual.lossyScale` (la escala real ya con el padre incluido) para saber EXACTAMENTE hasta dónde llega el borde del corazón en cada momento — ya no hay que adivinar un número en unidades del mundo cada vez que cambie `Core Visual Scale`.

**Rayos de línea → chispas de electricidad (más partículas, como se pidió):** se sacó el `LineRenderer` por completo y se reemplazó por **`OutwardSpark`** (nuevo) — puntitos chicos que nacen ya casi en el borde del corazón (`Spark Start Radius Fraction`, 90% del radio) y viajan un poquito más hacia afuera (`Spark Travel Min/Max Fraction`, 15%-45% del radio — bien cerca, a propósito) mientras se desvanecen. Salen **5 por tanda cada 0.04s** (`Sparks Per Tick`/`Spark Interval`) — con una vida de 0.22s cada una, hay unas 25-30 dando vueltas en cualquier momento, mucho más denso que los rayos de antes.

**Falta en el Editor:** nada — valores nuevos con default ya puestos. Probá y confirmá que ahora la electricidad se queda pegada cerca del contorno del corazón en vez de cruzar la pantalla, y que se ve como una lluvia de chispas en vez de unas pocas líneas.

## 5.43 Electricidad del Centro de Energía: rayos de línea de vuelta, ahora junto con las chispas

Al usuario le había gustado el efecto de rayos de línea de 5.41, solo que llegaban demasiado lejos (arreglado en 5.42 cambiándolos por chispas de partículas calibradas al radio real) — pero quería los DOS efectos juntos, no que uno reemplazara al otro. Se volvió a agregar `SpawnElectricBolt()` (rayo quebrado con `LineRenderer`, exactamente como en 5.41) pero calibrado igual que las chispas: el largo sale de `GetHeartRadius()` en vez de un número fijo en unidades del mundo, así que ahora sí se queda cerca del borde (`Bolt End Radius Min/Max Fraction`, 0.9x a 1.3x el radio) en vez de cruzar la pantalla.

Corren los dos sistemas en paralelo, con sus propios timers independientes (`Spark Interval`/`Bolt Interval`) — chispas de partículas viajando hacia afuera + rayos de línea quebrados, ambos calibrados al tamaño real del corazón.

**Falta en el Editor:** nada, valores nuevos con default ya puestos. Probá y confirmá que ahora se ven los dos efectos juntos, ambos pegados cerca del corazón.

## 5.44 Centro de Energía: se puede empujar/reacomodar, y explota al ser destruido

Pedido grande con varias partes: que la daga del jugador empuje al Centro de Energía (sin dañarlo) para poder reacomodarlo a gusto, que los goblins TAMBIÉN lo empujen al pegarle (pero de verdad con daño, como ya hacían), un efecto de explosión al destruirlo, y que la posición se mantenga entre rondas/reinicios pero no con "Empezar de Nuevo".

**Empujón genérico, no solo para goblins (`IKnockbackable.cs`, nuevo):** antes `HitFeedback.cs` tenía el empujón hardcodeado a dos tipos nomás (`if (playerController != null) ... if (goblinAI != null) ...`). Se sacó eso y se reemplazó por una interfaz — `PlayerController`, `GoblinAI` y ahora `EnergyCenterEffects` la implementan, y `HitFeedback` solo busca `GetComponent<IKnockbackable>()` sin conocer de antemano cada tipo. Sumar un empujable nuevo en el futuro es solo declarar la interfaz, sin tocar `HitFeedback`.

**El Centro ahora se puede empujar (`EnergyCenterEffects.cs`):** implementa `ApplyKnockback` — el empujón mueve la posición de "reposo" PARA SIEMPRE (no es un rebote que vuelve solo), y la flotación/pulso siguen animando ENCIMA de esa posición nueva. Como el `Health.OnDamaged` de un goblin atacando al Centro ya pasaba por `HitFeedback` de siempre, **el empujón de los goblins con daño real funciona solo**, sin tocar `GoblinAI` — es la misma generalización de arriba haciendo su trabajo.

**La daga empuja sin dañar (`PlayerMelee.cs`):** el golpe manual ahora reconoce el tag `"EnergyCenter"` entre sus blancos y, en vez de aplicarle daño como a cualquier otro `Health`, le aplica `ApplyKnockback` directo y sigue de largo — nuevos campos `Energy Center Push Force`/`Duration`.

**Bug real que esto destapó — el Centro no tenía collider:** para que `PlayerMelee` (que detecta blancos con `Physics2D.OverlapCircleAll`, no por tag/distancia como los goblins) pudiera siquiera VER al Centro, hacía falta un `Collider2D` — no tenía ninguno. Se le agregó un `CircleCollider2D` **trigger** (no bloquea físicamente nada, solo lo hace detectable) directo en `EnergyCenter.prefab`. Efecto secundario que había que tapar: con collider nuevo, una flecha CUALQUIERA (¡hasta una de Vórtice, que mata al instante!) hubiera podido dañar o destruir el Centro directo, algo nunca pedido y que dejaría perder el objetivo por accidente — se agregó un chequeo de tag en `Arrow.OnTriggerEnter2D` (mismo criterio que ya usa para ignorar el tag "Hole") para que las flechas seteen de largo através suyo, exactamente como antes de tener collider.

**Explosión al ser destruido:** `EnergyCenterEffects` escucha `Health.OnDied` — oculta el corazón (no destruye el GameObject entero, eso rompería a `RoundHealReset`/`EnergyCenterGuard`, que lo buscan por tag para revivirlo/matarlo la próxima ronda) y dispara ~26 pedazos rojos (`ExplosionDebris`, nuevo) que salen disparados hacia afuera y arriba, la gravedad los va frenando y cayendo, y se desvanecen solos. Si algo lo revive después (`Health.ReviveFull`, en `RoundHealReset` al empezar la ronda siguiente), el corazón vuelve a aparecer solo.

**Persistencia de posición — resultó no necesitar código nuevo:** investigando cómo funcionan hoy las rondas, el GameObject del Centro NUNCA se destruye entre rondas ni al reintentar después de morir (`RoundHealReset` solo llama `Health.ReviveFull()` sobre el mismo objeto de siempre) — así que la posición YA se mantenía sola sin que hiciera falta guardar nada a mano. Lo único que sí recarga la escena entera (y por lo tanto reinicia el Centro a su posición original de fábrica) es "Empezar de Nuevo" (`Shop.StartOver`), que es justo el comportamiento pedido.

**Falta en el Editor:** nada obligatorio — el collider ya quedó en el Prefab y los campos nuevos de la explosión tienen su default puesto. Probá: golpeá el Centro con la daga (clic derecho) y confirmá que se corre en esa dirección sin bajarle la vida ni la barra; dejá que un goblin le pegue y confirmá que TAMBIÉN se corre, esta vez sí perdiendo vida; y bajale la vida a 0 (con goblins) para confirmar que explota en pedazos rojos, el corazón desaparece, y vuelve a aparecer sano al empezar la ronda siguiente.

## 5.45 Dos bugs de 5.44: el Centro se podía empujar a través de una pared, y los goblins se atoraban con las cajas

**El Centro atravesaba paredes al empujarlo.** Un goblin (con collider sólido de verdad) queda frenado solo por la física al chocar contra una pared — pero el empujón del Centro mueve el `transform` a mano, sin ninguna física de por medio, así que varios golpes seguidos podían mandarlo derecho a través de una pared y perderlo afuera del mapa (justo lo que se ve en la captura). Arreglado en `EnergyCenterEffects.cs`: antes de aplicar cada paso del empujón, se chequea con `GridPathfinder.IsWalkableWorld` (mismo sistema que ya usan los goblins para no caminar sobre paredes) si la próxima posición cae en una celda caminable — si no, se corta el empujón ahí mismo en vez de seguir empujando a través.

**Los goblins se atoraban contra cajas/cofres/estantes.** Causa real: `GridPathfinder` solo sabía de paredes/objetos/huecos por sus Tilemaps — un Cofre, Caja Rompible o Estante es un GameObject suelto con su propio collider sólido, pero el pathfinding no tenía forma de saber que estaba ahí. Los goblins trazaban camino derecho A TRAVÉS de esos muebles (el algoritmo no los veía como obstáculo) y después chocaban de verdad contra su collider real al intentar caminar por ese camino — de ahí el "atorado" pegado a la caja de la captura.

**Arreglo — un registro de obstáculos "sueltos" (`DynamicObstacles.cs`, nuevo):** `LootDropperBase` (la base común de Cofre/Caja/Estante) ahora se registra solo como obstáculo en su propio `Awake()` y se desregistra en `OnDestroy()` (una Caja que se rompe y desaparece libera el camino; un Estante, que se queda para siempre aunque roto, sigue bloqueando — consistente con que su collider también se queda sólido para siempre). `GridPathfinder.IsWalkable` ahora consulta este registro además de los Tilemaps de siempre — un cambio en un solo lugar, así que tanto el pathfinding de los goblins como el chequeo de pared nuevo del Centro de Energía (arriba) se benefician los dos solos.

**Falta en el Editor:** nada — se resuelve solo con estos cambios de código, no hace falta mover ni marcar nada a mano en el mapa. Probá: dejá que varios goblins peguen seguido al Centro cerca de una pared y confirmá que se frena en vez de cruzarla; y confirmá que los goblins ahora rodean cofres/cajas/estantes al pasar cerca en vez de quedarse pegados contra ellos.

## 5.46 El Centro todavía se metía en la pared a fuerza de golpes, y eso trababa el juego unos segundos

El arreglo de 5.45 chequeaba la pared, pero solo mirando el PUNTO CENTRAL del Centro de Energía — a fuerza de pegarle varias veces seguidas contra una pared, el centro podía quedar técnicamente todavía en una celda caminable mientras el CONTORNO real del corazón (que tiene un tamaño, no es un punto) ya se metía adentro de la pared de al lado. Arreglado en `EnergyCenterEffects.cs`: el chequeo ahora también mira un punto más allá en la dirección hacia la que se está empujando (`Collision Radius`, nuevo, default 0.45 — pensado para coincidir con el radio real del `Circle Collider 2D`) — si ESE punto ya no es caminable, se corta el empujón, aunque el centro todavía técnicamente "podría" avanzar un poco más.

**Por qué se trababa el juego al quedar adentro de la pared:** una vez sellado ahí, TODOS los goblins que lo tuvieran de objetivo intentaban recalcularle un camino cada `Path Recalc Interval` (0.4s) — como quedó inalcanzable, cada intento es una búsqueda A* completa (hasta 4000 celdas) que termina en fracaso, y con varios goblins haciendo esa búsqueda cara a la vez y tan seguido, se sentía como que el juego se trababa. Se agregó un **backoff** en `GoblinAI.cs`: si no se encuentra NINGÚN camino, el próximo reintento espera `Failed Path Retry Delay` (nuevo, default 2s) en vez del intervalo normal — mismo criterio en cualquier escenario futuro donde un objetivo quede sellado, no solo este.

**Si el Centro quedó atorado en tu partida actual:** como su posición vive en memoria mientras el GameObject sigue vivo (nunca se destruye entre rondas), reiniciar la RONDA no lo va a destrancar — hace falta parar y volver a entrar en Play, o "Empezar de Nuevo" (que sí recarga la escena entera y lo vuelve a su lugar de fábrica).

**Falta en el Editor:** nada obligatorio. Si `Collision Radius` no coincide bien con el tamaño real del Circle Collider 2D del Prefab (por ejemplo si más adelante le cambiás el tamaño al corazón), ajustalo a mano ahí. Probá: pegale varias veces seguidas contra una pared y confirmá que se frena bien antes de meterse, sin trabar el juego.

## 5.47 Barricadas comprables — implementación completa (retoma el pendiente de 5.30)

Se retomó el pendiente marcado como "para después" desde hace muchas secciones: el jugador puede comprar una Barricada de madera en la Tienda, colocarla donde quiera con una vista previa fantasma, y los goblins la tratan como un obstáculo real hasta romperla — ahí sí, focalizando el ataque en ELLA en vez de en su objetivo real, mientras les tape el único camino.

**Flujo completo:**
1. **Comprar (`Shop.BuyBarricade`)** — cuesta `Barricade Cost` (40 por defecto, precio fijo). Cierra la Tienda sola y le pasa a `BarricadePlacer` la vida máxima ACTUAL del jugador (`Health.MaxHealth`) — la Barricada copia esa vida, tal cual se pidió.
2. **Colocación (`BarricadePlacer.cs`, nuevo, va en el Player)** — aparece una vista previa semitransparente (el mismo Prefab de la Barricada de verdad, con el collider apagado mientras tanto) que sigue al mouse dentro de un radio máximo desde el jugador (`Max Placement Range`, 4 por defecto — así el jugador la puede "perseguir" caminando y a la vez apuntar con precisión). Se rota con **Q/E** (45° por paso, `Rotation Step Degrees`), se confirma con **Espacio** y se cancela con **Escape** (devuelve el costo completo — `Currency.Add`). Mientras se coloca, el arco y la daga del jugador no disparan (`PlayerAttack`/`PlayerMelee` chequean `BarricadePlacer.IsPlacing`, estático) para no pelear por el mismo mouse. La vista previa se pinta verde si el lugar es válido (celda caminable) o roja si no — no se puede confirmar sobre un lugar inválido.
3. **Colocada (`Barricade.cs`, nuevo)** — al confirmar, `Setup(maxHealth)` le pone la vida real y la registra en `DynamicObstacles` (el mismo registro de "obstáculos sueltos" de 5.45, compartido con Cofre/Caja/Estante) — a partir de ahí bloquea de verdad tanto la física (collider sólido) como el pathfinding de los goblins.
4. **Los goblins la esquivan si pueden, y la atacan si no pueden:** si el único camino hacia el objetivo real de un goblin queda sellado por la Barricada, `GoblinAI` (mismo mecanismo que ya cortaba la búsqueda cara en 5.46) la detecta como "objetivo de emergencia" y **cambia el foco de ataque a ella** hasta romperla — recién ahí vuelve a perseguir su objetivo real. Si hay un camino alternativo (aunque sea más largo), el goblin simplemente rodea la Barricada sin tocarla nunca — no es un imán de agresión, solo bloquea.
5. **Feedback al recibir daño:** reusa `HitFeedback` igual que cualquier otro objeto con vida de este juego (flash de color + número flotante "-N" + shake), más una ráfaga de astillas de madera propia al recibir cada golpe.
6. **Al romperse:** cambia al sprite de escombros, el collider se desactiva del todo (los goblins ya pueden caminar por encima, tal cual se pidió) y se desregistra de `DynamicObstacles` — deja de bloquear pathfinding también.

**Decisiones de diseño (avisadas por si alguna no es la esperada):**
- Los goblins **solo** la atacan cuando de verdad les tapa el único camino — no la "detectan" como blanco por estar cerca sin más razón (`Targetable.FindNearest` la excluye a propósito).
- Se eligió que la vista previa siga al MOUSE (dentro de un radio desde el jugador) en vez de solo la posición del jugador — da control preciso para "acomodarla" como se pidió, y al estar acotada a un radio, de todas formas se siente como que "te sigue" mientras caminás.
- No se valida que colocarla no selle el nivel entero sin salida — como es destructible, un mal lugar es una decisión arriesgada del jugador, no un softlock permanente (los goblins eventualmente la rompen si no hay otro camino).
- El estado (rota o no) NO se guarda entre reinicios de ronda con ningún sistema tipo `CrateProgress` — es un objeto runtime normal: si no se destruye, sigue estando (igual que el Centro de Energía); "Empezar de Nuevo" la borra al recargar la escena entera.
- Reutiliza el `HitFeedback`/`WorldHealthBar` de siempre, así que no hay ningún componente de barra de vida nuevo que aprender.

**Bug real corregido de paso (necesario para que esto funcionara sin trabar el juego):** el backoff de 5.46 tenía un error — `shouldRecalc` daba `true` para siempre mientras el camino siguiera sin encontrarse (por el propio `path == null`), así que el temporizador de espera nunca llegaba a frenar nada, la búsqueda cara se seguía repitiendo cada frame igual. Se separó en un chequeo aparte (`lastPathFindFailed` + `pathRecalcTimer`) que sí respeta la espera.

**Falta en el Editor — armar el Prefab de la Barricada desde cero:**
1. Creá un GameObject nuevo vacío en la escena, ej. "Barricade".
2. Agregale un **`Sprite Renderer`**, un **`Box Collider 2D`** (ajustá el tamaño al de tu sprite de barrera) y el componente **`Barricade`** (nuevo — al agregarlo, Unity solo va a sumar automáticamente `Health` y `Targetable`, no hace falta agregarlos a mano).
3. En `Barricade`, asignale **`Sprite Renderer`** = el que ya tiene el mismo GameObject, y opcionalmente **`Intact Sprite`**/**`Broken Sprite`** con tu arte real (la categoría "Blockage" de `2 Dungeon Tileset/2 Objects/Tiles/` tiene justo este tipo de barrera, según lo que ya tenías puesto en el tileset) — si los dejás en None, usa una barricada de madera generada por código.
4. Agregale **`Hit Feedback`** (asignale `Damage Number Prefab`, el mismo de siempre) para el flash + "-HP" flotante.
5. Opcional pero recomendado — barra de vida: mismo recipe de siempre (ver 5.29): un hijo "HealthBarAnchor" con `World Health Bar` (`Target` = el `Health` de la Barricada, `Show Only While Damaged` tildado) y adentro otro hijo "BarVisual" con el relleno.
6. Arrastralo a `Assets/prefabs/` para convertirlo en Prefab, y borralo de la escena (solo hace falta el asset, `BarricadePlacer` lo instancia por código).
7. Seleccioná al **Player** en la escena y agregale el componente **`Barricade Placer`** (nuevo) — asignale **`Barricade Prefab`** = el Prefab que acabás de crear.
8. En el componente **`Shop`**, asignale el campo nuevo **`Barricade Placer`** (arrastrá el Player) — `Player Health` ya debería estar asignado de antes.
9. En el Canvas de la Tienda, armá un botón nuevo "Comprar Barricada" (podés duplicar el de "Comprar Flechas" como punto de partida) — en su **OnClick**, apuntá a `Shop.BuyBarricade()`. Si querés mostrar el precio, agregale un `Text` y asignalo en `Barricade Cost Text` de `Shop`.
10. Probá: comprá la Barricada, confirmá que aparece semitransparente siguiendo al mouse cerca tuyo, que Q/E la rota, que se pone roja sobre una pared y verde en piso libre, que Espacio la coloca (ya sólida) y Escape la cancela devolviendo la plata. Colocá una tapando un pasillo angosto y confirmá que los goblins primero intentan rodearla si pueden, y si no tienen otro camino, se plantan a pegarle hasta romperla — y que después de romperse pueden pasar caminando por encima.

## 5.48 Cofre: tipo (automático/comprable), dirección hacia dónde mira, y variantes de arte

Tres pedidos sobre `Chest.cs`, todos por-instancia (cada cofre que pongas en la escena elige los tres de forma independiente):

**1. Tipo de cofre (`ChestType`, reemplaza los viejos `Allow Manual Open`/`Auto Open On New Round`):**
- `AutoFree` (default, "la mecánica de siempre"): se abre solo y gratis al superar una ronda récord, no se puede abrir a mano.
- `Purchasable`: no se abre solo NUNCA — se abre a mano acercándose y apretando `Interact Key` (E), pagando `Cost` (sube cada recompra: `Cost x Repurchase Price Multiplier ^ compras`, hasta `Max Purchases`). Este mecanismo (`GetCurrentCost`, `Repurchase Price Multiplier`, `Max Purchases`, `Manual Purchase Costs`) ya existía en el código de antes — estaba ahí pero mal expuesto (los dos comportamientos convivían siempre al mismo tiempo, sin poder elegir uno o el otro, y el precio no se mostraba en el texto flotante, solo decía "Abrir" a secas). Ahora es una sola decisión con un dropdown, y el precio si aplica se ve en el prompt ("Abrir (30 monedas)").
- **Importante sobre el cofre que YA tenés puesto en la escena:** en `SampleScene.unity` hay un solo Cofre puesto (cerca de -25.5, 2.8), con `Cost: 30` y `Max Purchases: 10` ya cargados desde antes — pero como `Chest Type` es un campo nuevo que ese cofre todavía no tiene guardado, al abrir el proyecto va a tomar el default (`AutoFree`) y el `Cost`/`Max Purchases` que ya tenía puestos van a quedar sin usarse hasta que vos mismo le cambies el `Chest Type` a `Purchasable` en el Inspector (o dejalo en `AutoFree` si preferís que ese cofre en particular siga siendo el gratuito).

**2. Dirección hacia dónde mira (`ChestFacing`: Down/Up/Left/Right) + sincronizada con hacia dónde sale el loot:**
- Revisé el tileset (`Assets/2 Dungeon Tileset/3 Animated objects/`) y ya trae sprites para esto: por cada variante de cofre hay `ChestN_D.png` (Down, con la animación completa de apertura, 4 cuadros — la única dirección con animación real), `ChestN_U.png` (Up) y `ChestN_S.png` (Side) — estas dos últimas son un solo sprite estático de cofre cerrado, sin cuadros de apertura dibujados. Por eso `Chest.cs` quedó con 3 sets de sprites (`Frames` = Down, `Frames Up`, `Frames Side`) en vez de 4 — Left y Right comparten el mismo `Frames Side`, espejado solo con Flip X para Left. Si en algún cofre dejás `Frames Up`/`Frames Side` vacíos, reusa `Frames` (Down) tal cual en vez de quedarse sin sprite.
- Al elegir `Facing Direction`, `scatterFacingDirection` (la dirección hacia dónde se desparrama el loot al abrirse, que ya existía en `LootDropperBase`) se pisa sola para apuntar hacia el mismo lado — no hace falta configurarla dos veces. Si en algún cofre puntual la querés distinta de hacia dónde mira el sprite, apagá `Auto Align Scatter To Facing` en ese cofre y configurá `Scatter Facing Direction` a mano como siempre.
- Limitación real (del arte, no del código): un cofre con `Facing Direction = Up` o `Left`/`Right` no tiene animación de apertura dibujada — al abrirse simplemente no cambia de sprite (sigue viéndose "cerrado" aunque ya soltó el loot), porque el tileset no trae esos cuadros. Si en algún momento se consigue/dibuja una animación completa para esas direcciones, alcanza con asignar los cuadros correspondientes a `Frames Up`/`Frames Side` y empieza a animar solo.

**3. "Variantes de cada tipo de cofre":** no hizo falta agregar ningún campo nuevo para esto — el tileset ya tiene 2 variantes de arte completas (`Chest1_*` y `Chest2_*`, cada una con sus propios `_D`/`_U`/`_S`), y como cada instancia de `Chest.prefab` en la escena puede tener su propio `Frames`/`Frames Up`/`Frames Side` (son overrides de Prefab normales de Unity), simplemente armás cofres distintos arrastrándoles los sprites de una variante u otra. El cofre que ya tenés puesto usa `Chest2_D` — `Chest1_*` está libre para el próximo cofre que agregues.

**Falta en el Editor:**
1. Abrí el Cofre que ya está en la escena (`Chest`, cerca de -25.5, 2.8) y fijate su `Chest Type` — quedó en `AutoFree` por default (ver nota de arriba). Si ese cofre lo querés comprable como antes, cambialo a `Purchasable` (ya tiene `Cost: 30` y `Max Purchases: 10` cargados).
2. Si querés más cofres: duplicá `Chest` (Ctrl+D) o instanciá `Assets/prefabs/Chest.prefab` de nuevo, movelo a su lugar, y en el Inspector de CADA copia elegí su propio `Chest Type` y `Facing Direction`.
3. Para que un cofre "mire" hacia otro lado con el sprite correcto: con `Facing Direction` en `Up`, arrastrá `Chest1_U`/`Chest2_U` (el que elijas) a `Frames Up`; con `Left`/`Right`, arrastrá `Chest1_S`/`Chest2_S` a `Frames Side` (son sprites sueltos, no una animación — un solo elemento en el array alcanza). Si lo dejás vacío, no pasa nada malo, solo sigue usando el sprite de Down para esas direcciones también.
4. Para darle a un cofre la variante de arte distinta (`Chest1` en vez de `Chest2`, el que ya está puesto): reemplazá los sprites de `Frames` (y `Frames Up`/`Frames Side` si los usás) por los `Chest1_D_0..3`/`Chest1_U`/`Chest1_S` correspondientes — están en `Assets/2 Dungeon Tileset/3 Animated objects/`.
5. Si querés que el precio de recompra le suene bien a un cofre `Purchasable` puntual, ajustá `Cost`/`Repurchase Price Multiplier`/`Max Purchases` en ESA instancia (no hace falta tocar el Prefab si querés que sea distinto solo para ese cofre).
6. Probá: un cofre `AutoFree` sigue abriéndose solo y gratis al pasar de ronda como siempre; un cofre `Purchasable` no se abre solo nunca, muestra "Abrir (N monedas)" al acercarte y sube de precio cada vez que lo comprás; y un cofre con `Facing Direction` distinto de `Down` tira el loot hacia ese lado en vez de hacia abajo.

**Addendum — `Chest2_S.png` no estaba cortado en cuadros:** el usuario pidió usar la variante que mira hacia la derecha (`Chest2_S`) y resultó que, a pesar de ser una tira de 4 cuadros de 64x24px (igual que `Chest2_D`), nunca se había configurado el slicing en el import (`Sprite Mode` en Single en vez de Multiple) — el archivo SÍ tenía la animación completa dibujada, solo faltaba la config. Se cortó a mano en el `.meta` (mismo criterio que `Chest2_D`: 4 cuadros de 16x24, `Pixels Per Unit` 16, pivot (0,0)) y se aplicó directo en `Chest.prefab` (`facingDirection: 3` = Right, `framesSide` con los 4 cuadros nuevos) — como hoy solo existe un Prefab y una instancia de Cofre en el juego, tocar el Prefab alcanza, no hizo falta editar la instancia de la escena por separado. Si el collider (tuneado para el sprite de Down) se ve desalineado con el de Side una vez que lo veas en el Editor, avisá y se ajusta.

## 5.49 Nueva habilidad pasiva: Flechas Tridente

Pedido: una habilidad más (mismo desbloqueo por cofre/caja de siempre, sprite hecho por código como pidió el usuario) que convierte TODAS las flechas — la normal y las 8 especiales, no solo una equipada aparte — en flechas de tridente: más grandes, con más daño, penetración (atraviesan a todo enemigo en su camino) y más probabilidad de crítico. Igual que "Crossbow Automático", es una habilidad pasiva que no agrega un botón nuevo ni gasta nada aparte: una vez desbloqueada queda prendida para siempre y afecta CUALQUIER flecha que dispares con el arco de toda la vida.

**Dónde vive el efecto — casi todo en `Arrow.cs`, no en `PlayerAttack.cs`:** a diferencia de Disparo Triple (cambia cuántas flechas salen) o Crossbow (cambia el mecanismo de carga/disparo), Flechas Tridente no cambia CÓMO se dispara — cambia qué le pasa a la flecha ya en vuelo. Por eso `PlayerAttack.cs` no tuvo que tocarse en su lógica de disparo, solo se le sumó una fila de HUD opcional (`Trident Hud Row`) para avisar que está activa, igual que las otras dos.

**Qué hace exactamente `Arrow.cs` cuando `PlayerProgress.TridentUnlocked` es true (revisa esto en su propio `Awake()`, así que aplica solo, sin que nadie tenga que avisarle):**
1. **Sprite más grande:** cambia su propio `SpriteRenderer` (el de la raíz — la flecha nunca tuvo sprites por tipo, siempre fue el mismo genérico para las 9) a un tridente apuntando a la derecha generado por código (`TridentSpriteFactory.BuildProjectileSprite`, sin arte propio) y agranda su `transform.localScale` (`Trident Visual Scale`, 0.65 por defecto — sale bastante más grande que la flecha normal, sin ser exagerado).
2. **Más daño:** `Trident Damage Multiplier` (1.4 por defecto, +40%) se aplica en `ApplyHit` ANTES de repartirse en las ramas de cada tipo — así también escala la explosión de la Explosiva y el daño inicial de la cadena del Rayo, no solo el golpe directo.
3. **Penetración para TODOS los tipos:** antes, atravesar sin destruirse era exclusivo de la flecha Perforante (`arrowType == ArrowType.Perforante` en `OnTriggerEnter2D`). Ahora hay una propiedad `Pierces` (`arrowType == ArrowType.Perforante || PlayerProgress.TridentUnlocked`) que se usa en su lugar — y la pérdida de fuerza por cada enemigo ya atravesado (mismo `Piercing Damage Falloff Per Hit` que ya usaba la Perforante, 10% por defecto) ahora se aplica de forma genérica a cualquier tipo que esté atravesando, no solo a la Perforante.
4. **Crítico extra:** `Trident Extra Crit Chance` (0.25 = +25 puntos porcentuales por defecto) se suma AL VUELO sobre la Probabilidad de Crítico general de la Tienda — no la reemplaza, se suman. `CritSystem.Roll` ahora acepta un tercer parámetro opcional `extraChance` (default 0, así que ningún otro llamador del juego se vio afectado) para esto.

**Combos a tener en cuenta (avisado, no necesariamente un problema):** como la penetración ahora es genérica, una Explosiva con Tridente sigue de largo y puede encadenar una explosión por cada enemigo que cruce; una de Vórtice puede dejar un agujero negro por cada uno también. Es un combo fuerte a propósito (es una habilidad, se supone que pega fuerte) pero si en el juego real se siente demasiado roto, `Trident Damage Multiplier`/`Trident Extra Crit Chance` están para bajarlos sin tocar nada más.

**Wiring de la habilidad (mismo patrón que las otras 17):** `SpecialAbilityType.FlechasTridente` (nuevo), `PlayerProgress.TridentUnlocked` (persiste con R, se borra con "Empezar de Nuevo"), sin mejora propia en la Tienda por ahora (`AbilityUpgradeRegistry.HasUpgrade` la excluye, mismo trato que Dash) y agregada a la lista de habilidades que pueden salir de un cofre/caja (`LootDropperBase.AbilityTypes`). El ícono del pickup en el piso también es 100% por código (`TridentSpriteFactory.BuildIconSprite`, un tridente parado) — hay un campo `Tridente Sprite` opcional en el Prefab `AbilityPickup` por si el día de mañana se consigue/dibuja arte de verdad, pero no hace falta asignarle nada para que funcione ya mismo.

**Falta en el Editor — nada obligatorio, esto ya funciona con solo abrir Unity (todo es código + el `AbilityPickup.prefab` que ya existe, no hace falta un Prefab nuevo):**
1. (Opcional) Si querés un indicador en el HUD de que la habilidad está activa: agregá un ícono/fila nueva a tu Canvas (podés duplicar la fila del Crossbow) y asignala en `Trident Hud Row` del Player.
2. (Opcional) Si en algún momento conseguís/dibujás un ícono de tridente de verdad en vez del generado por código, arrastralo a `Tridente Sprite` en el `AbilityPickup.prefab`.
3. Probá: agarrá la habilidad de un cofre/caja, y confirmá que a partir de ahí CUALQUIER flecha que dispares (probá cambiando de tipo equipado) sale como un tridente más grande, atraviesa a más de un goblin en línea, y pega notablemente más fuerte. Si tenés algo de Probabilidad de Crítico comprado en la Tienda, deberías ver muchos más números de crítico que antes.

## 5.50 Trampas al Morir: arreglos de bug (invisibles, tamaño, daño) + duración de 1 ronda + mejora propia en la Tienda

Sesión larga de debugging de la habilidad "Trampas al Morir" (18va) hasta dejarla funcionando de punta a punta. En orden:

**Bug 1 — nunca dropeaban nada:** el array `Death Trap Prefabs` del Goblin tenía asignada una copia de la trampa que el usuario había anidado como HIJO del propio Prefab `Goblin` (para probar) — al borrar esa copia, la referencia quedó vacía. Se reasignó al Prefab real del Project (`Assets/prefabs/Ability Spike Trap Variant.prefab`) — nada de código, error de asignación.

**Bug 2 — las trampas eran invisibles pero seguían lastimando:** `GoblinAI.TryDropDeathTrap` instanciaba la trampa en el punto de aterrizaje pasando un `Vector2` directo como posición, que Unity convierte solo a `Vector3` con **Z=0**. El Prefab base `Spike.prefab` (y por lo tanto el Variant de la habilidad) tiene guardado un Z roto de algún momento anterior (**-1047.68**) sin relación con el resto del nivel — ninguno de los dos Z sirve. Comparando contra una trampa de Pinchos puesta a mano (que sí se ve bien), su Z real es **-1**. Se agregó `Death Trap Spawn Z` (nuevo campo en `GoblinAI`, default -1) y ahora se fuerza explícitamente ese Z al instanciar, sin importar qué traiga el Prefab. La colisión 2D nunca dependió del Z (por eso lastimaban aunque no se vieran) — el bug era puramente de renderizado/cámara.

**Bug 3 — tamaño mitad de lo normal:** `Ability Spike Trap Variant.prefab` tenía `Local Scale` pisado a 0.5 (de cuando se probó anidándolo dentro del Goblin) — se le sacó el override, vuelve a heredar el 1 del Prefab base.

**Bug 4 — dañaba al jugador, no solo a goblins:** la variante de la habilidad nunca tuvo tildado `Only Damage Goblins` en su componente `Spike` (cero overrides de ese componente en el Prefab) — se agregó el override directo en el Prefab (`onlyDamageGoblins: 1`).

**Cambio de diseño — daño y velocidad sincronizados con la daga:** a pedido explícito, `Spike.cs` (afecta a AMBAS — la de la habilidad Y la puesta a mano en el nivel, comparten el mismo script) ya no tiene su propio daño/cooldown fijos: busca el `PlayerMelee` de la escena y usa sus valores en vivo (`MinDamage`/`MaxDamage`/`AttackCooldown`, nuevas propiedades públicas de solo lectura) — si mejorás "Daño Daga" o "Velocidad Daga" en la Tienda, las trampas pegan más fuerte/seguido solas. El daño ahora se tira POR BLANCO golpeado (no un número precalculado por activación) y pasa por `CritSystem.Roll`, igual que un golpe de daga real — puede critear. Quedan campos `Fallback Min/Max Damage` y `Fallback Min/Max Activation Interval` por si algún día se usa sin ningún Player en la escena (caso raro), pero mientras haya uno, se ignoran.

**Duración máxima de 1 ronda (nuevo `DeathTrapLifetime.cs`):** las trampas que suelta la habilidad (nunca las puestas a mano) se autodestruyen solas apenas arranca la cantidad de rondas nuevas que les toque según el nivel comprado (ver abajo) — sin comprar nada, siempre 1 ronda. Así no se van acumulando trampas viejas de rondas pasadas por todo el mapa.

**Mejora propia en la Tienda (5 niveles, un solo botón — `Shop.BuyDeathTrapsUpgrade`):**

| Nivel | Drop Chance | Duración |
|---|---|---|
| Base (sin comprar) | 12% | 1 ronda |
| 1 | 20% | 1 ronda |
| 2 | 28% | 2 rondas |
| 3 | 36% | 2 rondas |
| 4 | 45% | 3 rondas |
| 5 | 60% | 3 rondas + **suelta 2 trampas por vez** en lugar de 1 |

El daño no se toca en esta mejora (ya está atado 1:1 a la daga, subirlo acá duplicaría lo que ya hace "Daño Daga"). En el nivel 5, cuando toca soltar, ahora salen 2 trampas en vez de 1 — se buscan puntos de aterrizaje separados entre sí por lo menos `Death Trap Multi Drop Min Separation` (0.8 por defecto) para que no queden encimadas (hasta 8 intentos; si el mapa es muy angosto y ninguno da separado, suelta las 2 igual antes que soltar solo 1).

**Falta en el Editor:**
1. En el Prefab `Goblin`, agregá una fila de UI para esta mejora en tu Canvas de la Tienda (podés duplicar la fila de "Aura de Espinas" como punto de partida) con un botón que llame a `Shop.BuyDeathTrapsUpgrade()`.
2. En el componente `Shop`, asigná esa fila nueva a los campos **`Death Traps Upgrade Cost Text`**, **`Death Traps Upgrade Level Text`** y **`Death Traps Upgrade Pip Bar`** (sección "Trampas al Morir" en el Inspector).
3. Probá: comprá los 5 niveles y confirmá que el precio sube cada vez (empieza en 30, x1.4 por nivel), que las trampas empiezan a caer más seguido, que sobreviven más rondas antes de desaparecer solas, y que en el nivel 5 caen 2 trampas separadas (no una arriba de la otra) cada vez que le toca a un goblin soltar.
4. Nada más que revisar de los bugs anteriores — ya deberían verse bien, del tamaño correcto, solo lastimando goblins, y con el mismo daño que tu daga.

## 5.51 Barricadas: rodear vs romper por costo real, colocación anclada a pared, y arreglo de un error de compilación

Retoma y COMPLETA el sistema de barricadas (5.47), que había quedado a medias y **sin compilar**: `GridPathfinder` llamaba a un `IsWalkable` de 3 argumentos (`treatBarricadesAsWalkable`) que nunca se había definido, y `BarricadeGrid.cs` existía pero era código muerto (ninguna Barricada se registraba en él — seguían usando `DynamicObstacles`). Todo eso era el andamiaje a medio hacer de exactamente lo que se pidió ahora.

**1. Error de compilación arreglado (`GridPathfinder.cs`):** se agregó el overload real `IsWalkable(cell, tilemaps, treatBarricadesAsWalkable)`. Las paredes del Tilemap y los Cofres/Cajas/Estantes (`DynamicObstacles`) SIEMPRE bloquean; solo las Barricadas (`BarricadeGrid`) se pueden "ignorar" con el flag. El overload de 2 argumentos ahora delega en este con `false`.

**2. Las Barricadas viven en `BarricadeGrid`, no en `DynamicObstacles` (`Barricade.cs`):** la diferencia es la clave de todo — el pathfinding necesita poder trazar el "camino ideal" (como si las barreras no existieran) para compararlo con el camino real y decidir. Un cofre/caja nunca se rompe para pasar, por eso esos siguen en `DynamicObstacles`; una barrera sí, por eso va aparte.

**3. Colocación anclada a una pared (`BarricadePlacer.cs` + `GridPathfinder`):** la vista previa ahora se "pega" a la grilla del Tilemap (cae en el centro de una celda, `SnapToCellCenter`) en vez de flotar libre — así cada barrera ocupa una celda exacta y en un pasillo de 2 de ancho las dos caen alineadas en sus dos celdas. Y solo es válido colocar en una celda libre que TOQUE una pared o otra barrera ya puesta (`IsWallOrBarricadeAdjacent`, chequea las 4 direcciones rectas). En un pasillo de 1 de ancho, una barrera toca las dos paredes → tapa todo. En uno de 2 de ancho, hacen falta 2, una en cada extremo (cada una tocando su pared). No se puede poner una barrera flotando en medio de una sala (no anclaría a nada, no sellaría nada).

**4. Rodear vs romper, por costo real (`GoblinAI.RecomputePathTowards`):** reemplaza al viejo `TryTargetBlockingBarricade` (que solo miraba "la barrera más cercana" cuando el camino quedaba 100% sellado). Ahora, cuando la ruta más corta de un goblin cruza una barrera, compara:
   - **Camino ideal** = costo de ir como si la barrera no estuviera (por donde está).
   - **Camino real** = costo de rodearla de verdad (barrera sólida).
   - Si rodear cuesta como mucho `Barricade Detour Tolerance Tiles` (6 por defecto) tiles más que pasar de largo → **la rodea**. Esto cubre solo con la comparación de costo los dos casos pedidos: una barrera MAL puesta que no sella nada (rodearla cuesta casi 0 → la rodea sin tocarla), y una bien puesta pero con un atajo cerca (desvío corto → la rodea igual).
   - Si rodear sale más caro que eso, o directamente no hay ninguna salida → **se planta a romperla** (la primera barrera sobre su camino ideal, `BarricadeGrid.FirstOnPath`), caminando hasta ella con el path recortado ahí (`TruncateAtBarricade`).
   - Como esto se reevalúa cada `Path Recalc Interval` (incluso mientras la está rompiendo), si en el medio se abre una ruta más corta (rompió otra barrera, el jugador se movió, etc.) la abandona y rodea — tal cual se pidió.
   - **El objetivo real (`currentTarget`) nunca se pisa con la barrera** — romperla es un desvío aparte (`attackBarricade`), así que apenas la rompe sigue con su objetivo real al instante.
   - **Rendimiento:** con barreras puestas lejos, un goblin cuya ruta no cruza ninguna paga UN solo A* (si el camino ideal no toca ninguna barrera, ese camino ya es real-caminable). La segunda búsqueda (rodear) solo se paga cuando la ruta más corta sí cruza una barrera. Y si no hay ninguna barrera colocada (`BarricadeGrid.IsEmpty`), es exactamente el camino de siempre, sin costo extra.
   - Ataca la barrera con un `Barricade Attack Range` propio (1.1, un poco más largo que el Attack Range normal de 0.6) para pegarle desde la celda de al lado sin encimarse a su collider sólido.

**Falta en el Editor — TODO esto de las barricadas todavía no está armado (ni de 5.47 ni de ahora; el código está listo pero nada está conectado en la escena):**
1. **Crear el Prefab `Barricade`:** un GameObject nuevo con `SpriteRenderer` + `BoxCollider2D` (sólido, NO trigger) + `Health` + `Targetable` + el script `Barricade`. Opcional pero recomendado: `HitFeedback` (flash/número al recibir golpes) y un `WorldHealthBar` (barra de vida, misma receta que las Cajas de 5.29). Si querés, asignale sprites reales del tileset en `Intact Sprite`/`Broken Sprite` (categoría "Blockage" de `2 Dungeon Tileset/2 Objects/Tiles/`); si los dejás vacíos usa los de relleno generados por código. Guardalo en `Assets/prefabs/`.
2. **Agregar `Barricade Placer` al Player** (Add Component) y arrastrar el Prefab del paso 1 a su campo `Barricade Prefab`.
3. **Conectar la Tienda:** en el componente `Shop`, arrastrar el Player (o donde pusiste el `BarricadePlacer`) a su campo **`Barricade Placer`** (ahora está en None). `Barricade Cost` ya está en 40.
4. **Botón "Comprar Barricada":** en el panel de la Tienda, un botón nuevo cuyo `OnClick` llame a `Shop.BuyBarricade()`. Opcional: un `Text` para el precio, asignado en `Shop.Barricade Cost Text`.
5. **Controles ya definidos en el código** (avisar al jugador): Q/E rotan la vista previa, Espacio confirma, Escape cancela (devuelve el costo). El mouse la mueve (pegada a la grilla, dentro de un rango del jugador).
6. **Probar los casos:** pasillo de 1 de ancho tapado con 1 barrera → los goblins la rompen (si el rodeo es largo) o la rodean (si es corto). Pasillo de 2 de ancho: con 1 sola barrera mal puesta (deja el otro carril libre) → los goblins pasan de largo sin tocarla; con 2 bien alineadas → se plantan a romper una para abrir un hueco. Y confirmar que si hay un atajo cortito al lado, prefieren rodear antes que romper.

**Addendum (bug reportado probando):** el usuario puso una Barricada DIRECTO en la escena (arrastrada a mano, no a través del flujo de compra) y el goblin quedaba chocando contra ella sin atacarla nunca. Causa: `Setup()` — el único lugar que registra la Barricada en `BarricadeGrid` y le pone la vida — solo lo llama `BarricadePlacer` al confirmar una colocación; una instancia puesta a mano nunca lo recibe, así que bloquea físicamente (el Collider2D sí es sólido) pero el pathfinding no se entera de que existe, y el goblin nunca la elige para atacarla. Se agregó **`Activate On Awake`** (nuevo campo en `Barricade`, destildado por default) — tildalo en cualquier instancia que pongas directo en la escena (para nivel/pruebas) y se activa sola en su propio `Awake` con la vida que ya tenga puesta. Dejalo SIEMPRE destildado en el Prefab que uses para `BarricadePlacer` — el fantasma de vista previa no debe activarse solo.

## 5.52 Los enemigos también dropean cajas rompibles al morir (misma vida que el enemigo, cae y se encaja a la grilla igual que Trampas al Morir)

Pedido: además de monedas/flechas/habilidades, un goblin al morir también puede dejar una **caja rompible** (`BreakableCrate`, ya existía para cajas puestas a mano en el nivel) con la MISMA vida máxima que tenía el goblin en el momento de morir (ya escalada por ronda), cayendo desde arriba y encajada a la grilla — mismo mecanismo que Trampas al Morir (`FallingTrapSpawn` + `GridPathfinder.FindNearestWalkable`), reusado tal cual. A diferencia de Trampas al Morir, esto **no depende de ninguna habilidad desbloqueada** — es un drop base más, como las monedas.

**Bug real encontrado y arreglado antes de que llegara a pasar (`BreakableLootObjectBase.cs`):** `BreakableCrate`/Bookshelf recuerdan para siempre (`CrateProgress`, sobrevive la tecla R) si YA se rompieron, usando como ID el nombre del GameObject si no le asignás uno a mano. El problema: **todas las cajas instanciadas en vivo por código comparten el mismo nombre de clon** ("BreakableCrate(Clone)", Unity no las numera solo) — sin arreglar esto, la PRIMERA caja que un jugador rompiera marcaría ese nombre como "roto para siempre", y CUALQUIER caja nueva que soltara CUALQUIER otro goblin de ahí en adelante nacería ya invisible (`HandleAlreadyBroken` la desactiva en su propio Awake, antes de que nadie la vea). Se agregó un flag nuevo, **`Is Ephemeral Runtime Drop`**, que salteando esa memoria por completo — hay que tildarlo en el Prefab que uses para esto (ver Falta en el Editor).

**Cómo cae y encaja a la grilla (`GoblinAI.TryDropCrate`):** mismo patrón que las trampas — un punto al azar dentro de `Crate Scatter Radius` alrededor de donde murió, ajustado a la celda caminable más cercana, con un `Crate Spawn Z` fijo (mismo -1 que usan las trampas y el resto de los objetos del piso). Con una diferencia importante respecto a cómo se instancian las trampas: la caja se **instancia YA en su posición final** (no se mueve después) — porque a diferencia de `Spike`, `BreakableCrate` se registra sola como obstáculo de pathfinding en su propio `Awake` (`LootDropperBase`, igual que Cofre/Estante); si se reposicionara recién después de instanciarse, quedaría registrada en la celda equivocada (la del Prefab) en vez de donde realmente cae.

**Vida = la del goblin:** apenas se instancia, se llama `Health.SetMaxHealth(health.MaxHealth)` con la vida máxima ACTUAL de este mismo goblin (ya con cualquier escala por ronda aplicada) — así una caja que suelta un goblin en la ronda 10 aguanta más golpes que una de la ronda 1, tal cual se pidió.

**Probabilidad EXAGERADA a propósito para que puedas probar de una** (`Crate Drop Chance` = 0.9, 90%) — bajala a algo razonable (sugerido 0.06-0.1, en la misma zona que el resto de los drops raros) en el Inspector del Prefab `Goblin` cuando confirmes que todo funciona. Avisame si querés que te ayude a elegir el número final o si preferís que te lo baje yo directamente.

**Falta en el Editor:**
1. **`BreakableCrate` no tiene ningún Prefab hoy** — la única que existe está puesta a mano directo en la escena (`SampleScene.unity`), nunca se guardó como asset reusable. Arrastrá esa caja de la Jerarquía a `Assets/prefabs/` para crear el Prefab base (Unity te va a preguntar "Original Prefab" — elegí esa opción, no Variant, para esta primera).
2. **Creá una Prefab Variant** de ese Prefab base (clic derecho sobre él en el Project → Create → Prefab Variant), renombrala (ej. "Goblin Drop Crate"), y en su componente `Breakable Crate`/`Breakable Loot Object Base` tildá **`Is Ephemeral Runtime Drop`** (sección "Identidad" del Inspector). Sin este paso, la primera caja rota deja invisibles a todas las próximas — no te lo saltees.
3. En el Prefab `Goblin`, sección **"Cajas que sueltan los enemigos al morir"**, arrastrá esa Variant al array **`Crate Drop Prefabs`** (Size 1, Element 0).
4. Probá: matá varios goblins (con el 90% de drop actual, casi todos van a soltar una) y confirmá que la caja cae con la misma animación que las trampas de Pinchos, queda encajada prolija en una celda de piso, y que si le pegás con el arco/daga aguanta más golpes cuanto más alta sea la ronda en la que murió el goblin que la soltó (compará una caja soltada en ronda 1 contra una de una ronda bien avanzada). Rompé varias seguidas y confirmá que TODAS sueltan loot normal — ninguna debería aparecer ya invisible/rota de entrada.
5. Cuando confirmes que anda bien, bajá `Crate Drop Chance` del Prefab `Goblin` a un valor real (sugerido 0.06-0.1) — quedó en 0.9 a propósito para la prueba.

## 5.53 Trampas de Pinchos comprables en la Tienda (mismo flujo que la Barricada, sin anclaje, 5 rondas)

Pedido: igual que la Barricada, el jugador podrá **comprar** una trampa de Pinchos en la Tienda y **colocarla** donde quiera (modo fantasma, confirmar/cancelar) — a diferencia de la Barricada, no necesita anclarse a una pared (se puede poner en cualquier celda caminable del mapa, porque no bloquea el paso de nadie) y dura **5 rondas**, contando tanto rondas superadas de verdad como reinicios/muertes que vuelven a un checkpoint.

**`SpikeTrapPlacer.cs` (nuevo, va en el Player)** — copia deliberada de `BarricadePlacer` con dos simplificaciones a propósito:
- **Sin rotación** (Q/E no hacen nada acá) — un pincho no "mira" hacia ningún lado.
- **Sin chequeo de anclaje** (`GridPathfinder.IsWallOrBarricadeAdjacent` NO se usa) — solo hace falta que la celda sea caminable (`IsWalkableWorld`), a diferencia de la Barricada que sí necesita tocar una pared u otra Barricada.
- Aparece directo ya lista al confirmar (no "cae" desde arriba como las de la habilidad — mismo criterio que la Barricada).
- **Reusa el Prefab `Ability Spike Trap Variant`** (el mismo de la habilidad "Trampas al Morir", 5.28/5.50) — ya tiene `Only Damage Goblins` tildado, así el jugador nunca se lastima solo con sus propias trampas, y el daño/velocidad de la trampa colocada sale sincronizado con la daga automáticamente (`Spike.cs` ya lee `PlayerMelee` en vivo desde 5.50, para CUALQUIER trampa de Pinchos sin importar de dónde salga — no hizo falta tocar nada ahí).

**Duración de 5 rondas — reusa `DeathTrapLifetime` tal cual** (el mismo componente de 5.50, ahora con doc comment actualizado para reflejar los dos usos): al confirmar la colocación, se le agrega con `Setup(5)`. Como ese componente escucha `RoundManager.OnRoundStarted` — que se dispara TANTO al superar una ronda de verdad (`HandleWaveCleared`) COMO al reiniciar/morir y volver a un checkpoint (`RestartAtRound`) — la cuenta de 5 avanza en cualquiera de los dos casos, exactamente como se pidió ("ya sea superadas o con reinicio"), sin que hiciera falta escribir nada nuevo para eso.

**`PlayerAttack.cs`/`PlayerMelee.cs`**: el chequeo `if (BarricadePlacer.IsPlacing) return;` de siempre ahora también incluye `SpikeTrapPlacer.IsPlacing` — mientras se coloca una trampa, el arco/daga tampoco disparan por encima (mismo criterio que la Barricada).

**`Shop.cs` — `BuySpikeTrap()`**: mismo patrón que `BuyBarricade()` — precio fijo (`Spike Trap Cost`, 25 por defecto, sin niveles), abre el modo colocación y cierra la Tienda sola; si cancelás la colocación, se devuelve el costo completo.

**Falta en el Editor:**
1. En el **Player**, **Add Component → Spike Trap Placer**, y arrastrale el Prefab **`Ability Spike Trap Variant`** (el mismo de 5.50 — no hace falta crear uno nuevo) al campo **`Spike Trap Prefab`**.
2. En el componente `Shop`, asigná el Player (o donde pusiste el `Spike Trap Placer`) al campo **`Spike Trap Placer`** (nuevo, en None).
3. Botón **"Comprar Trampa"** en el panel de la Tienda (podés duplicar el de "Comprar Barricada") con `OnClick` → `Shop.BuySpikeTrap()`. Opcional: un `Text` para el precio, asignado en `Shop.Spike Trap Cost Text`.
4. Probá: comprá la trampa, confirmá que la vista previa te sigue el mouse (sin rotar), se pone verde en cualquier piso libre (no hace falta que esté pegada a una pared, a diferencia de la Barricada) y roja sobre pared/hueco, que Espacio la coloca activa de una (sin caer desde arriba) y Escape cancela devolviendo la plata. Colocá una y confirmá que solo lastima goblins, nunca a vos. Para probar la duración sin esperar 5 rondas de verdad, podés bajar el 5 de `Spike Trap Placer.Lifetime Rounds` a 1 temporalmente, avanzar de ronda (o morir y reiniciar) y confirmar que desaparece sola.

## 5.54 Segundo tipo de enemigo: la Serpiente (mordida envenenada, sprite y animación 100% por código)

Pedido grande — un 2do tipo de enemigo con animaciones simples hechas por código (pixel, secciones cuadradas) que envenena al jugador al morder: daño del mordisco Y del veneno el mismo valor (tirado una sola vez por mordida), en un rango que depende de la ronda, con 3 tics de veneno cada 3 segundos (10s de duración total).

**Decisión de arquitectura, la parte más importante de esta feature — no se creó un `SnakeAI.cs` separado.** Antes de escribir nada, revisé cuántos lugares del juego reconocen a un enemigo específicamente como `GoblinAI` (no como "cualquier cosa con Health"): **más de 25 lugares en 18 archivos** — TODAS las habilidades de área (Boomerang, Meteoros, Hueso, Hacha Voladora, Ventisca, Tormenta Eléctrica, Orbe Orbital, Aura de Espinas, Dagas Arrojadizas, Vampiro), las flechas de área (Explosiva, Viento, Hielo, Rayo — el salto de la cadena), el propio golpe de la daga, `VortexEffect` entero, `Spike.CanDamage`, y `WaveManager` mismo. Si la Serpiente hubiera sido una clase nueva, habría sido **inmune a la mitad de las habilidades del juego** (nada de eso reconoce nada que no sea literalmente un `GoblinAI`) — arreglar eso bien hecho habría significado tocar los 18 archivos, con mucho más riesgo que la alternativa.

**La alternativa, la que se hizo:** `GoblinAI.cs` pasó a representar "cualquier enemigo terrestre cuerpo a cuerpo", no solo al Goblin — la Serpiente es el MISMO script, con un Prefab distinto. Comparte gratis y sin tocar nada: pathfinding, decisión de rodear/romper Barricadas, aggro, Ronda de Asalto, interacción con el Vórtice/congelamiento/knockback, y el loot al morir (monedas, flechas, Trampas al Morir, cajas) — y sigue siendo 100% compatible con las 25+ integraciones existentes, porque literalmente sigue siendo un `GoblinAI`. Quedó documentado en el comment de la clase para que no sorprenda a futuro. Lo único nuevo son tres cosas, todas opcionales/configurables por Prefab:

**1. Animación 100% por código, sin Animator Controller (`SnakeSpriteFactory.cs` + `ProceduralSpriteAnimator.cs` + `IEnemyAnimator.cs`, nuevos):** el Goblin usa un Animator real de siempre; ahora es OPCIONAL (`[RequireComponent(typeof(Animator))]` se sacó de `GoblinAI`) — si el Prefab no tiene ninguno, `GoblinAI` usa en su lugar cualquier componente que implemente `IEnemyAnimator` (chequeado en Awake). `ProceduralSpriteAnimator` es esa implementación: cicla sprites generados por código en vez de reproducir clips — nada que armar en el Editor, ni un solo sprite que dibujar o Animator Controller que configurar.
   - `SnakeSpriteFactory` arma la serpiente a pura matemática de píxeles: 5 segmentos cuadrados en curva de "S" (cabeza más grande con dos ojitos en una punta, cola angostándose en la otra), 2 orientaciones (horizontal para "Walk_Side" — cabeza del lado izquierdo sin voltear, para que `GoblinAI.SetFacing` la espeje bien al mirar a la derecha, mismo criterio que toda la fauna de este juego; vertical para "Walk_Down"/"Walk_Up", reusando el mismo set para las dos direcciones — simplificación a propósito, la "animación simple" pedida), cada una con 2 cuadros para un wiggle, más un cuadro quieto y estirado para "Death_Down".

**2. Mordida envenenada (nuevos campos en `GoblinAI`, sección "Ataque envenenado"):** `Applies Poison On Hit` (tildado en la Serpiente, destildado en el Goblin — comportamiento normal "seco") hace que, al conectar el golpe directo contra el JUGADOR específicamente (nunca contra el Centro de Energía ni una Barricada — envenenarlos no tiene sentido), además de aplicar el daño directo de siempre, se le agregue (o reinicie, si ya estaba envenenado) un `PoisonEffect` — el MISMO componente que ya usa la Flecha de Veneno, reusado tal cual, nunca antes usado contra el jugador. La clave del pedido ("el daño hecho por el golpe será el mismo dentro del rango, y su veneno hará el mismo daño"): el daño se tira UNA sola vez (`Random.Range(minAttackDamage, maxAttackDamage + 1)`) y ESE número se usa tanto para el golpe directo como para cada tic de veneno — no se vuelve a tirar aparte. `Poison Tick Interval`=3 y `Poison Duration`=10 dan exactamente 3 tics (a los 3s, 6s y 9s), como se pidió.

**3. Daño "dependiendo de la ronda" — ya estaba resuelto, no hizo falta nada nuevo:** `minAttackDamage`/`maxAttackDamage` de CUALQUIER `GoblinAI` (Goblin o Serpiente) ya se pisan solos cada ronda desde `RoundManager`/`WaveManager` (`RoundConfig.enemyStats`, el mismo array de 10 rondas que ya escala la vida/daño/velocidad de los goblins) — como la Serpiente usa el mismo mecanismo de siempre (`IEnemyStatOverride.ApplyStatOverride`), su rango de daño YA depende de la ronda automáticamente, junto con el Goblin. **Ojo:** por ahora comparten exactamente el mismo `RoundConfig` que el Goblin (misma vida/daño/velocidad por ronda) — si en algún momento querés que la Serpiente sea más floja/fuerte que el Goblin en las mismas rondas, avisame y le sumamos su propio array, hoy no lo tiene.

**4. Mezclar Serpientes en las oleadas (`WaveManager.cs`):** nuevo `Snake Prefab` (opcional, en None por defecto) + `Snake Spawn Chance` (25% por defecto) — cada enemigo que sale en una oleada tiene esa probabilidad de ser el Prefab de la Serpiente en vez del de Goblin. Con `Snake Prefab` en None, las oleadas siguen siendo 100% Goblin, sin cambios.

**Identidad separada (`Attack Source Name`, nuevo campo):** antes el texto de "quién te pegó" (usado en el feedback de golpe y en "Cómo perdiste" de la pantalla de Game Over) estaba escrito a fuego como `"Goblin"` en el código — ahora es un campo del Prefab, así la Serpiente puede decir "Serpiente" en vez de "Goblin" cuando te muerde.

**Falta en el Editor:**
1. Creá un GameObject nuevo para el Prefab de la Serpiente: `Rigidbody2D` + `Collider2D` (Circle o Box, Trigger apagado) + `SpriteRenderer` + `Health` + `Targetable` + el script `GoblinAI` + el script nuevo **`Procedural Sprite Animator`** — **NO le agregues ningún Animator** (a propósito: si `GoblinAI` encuentra uno, lo usa a él en vez del procedural). Opcional pero recomendado: `HitFeedback` (mismo componente que usa el Goblin).
2. En el `Procedural Sprite Animator`, asignale el `Sprite Renderer` del mismo GameObject en su campo `Sprite Renderer` (si lo dejás en None, lo busca solo en Awake, pero mejor asignarlo).
3. En el `GoblinAI` de este Prefab, sección **"Ataque envenenado"**: tildá **`Applies Poison On Hit`**. Sección **"Identidad"**: poné `Attack Source Name` = **"Serpiente"** (o el nombre que prefieras). El resto de los campos (vida, daño, velocidad) podés dejarlos con cualquier valor razonable — en juego real, la oleada los va a pisar solos con los del `RoundConfig` de la ronda actual, igual que al Goblin.
4. Configurá el `Collider2D`/tamaño/lo que haga falta para que se vea proporcionado — el sprite generado usa un canvas de 32x32, mismo criterio que el resto de los sprites de relleno de este juego.
5. Guardalo como Prefab en `Assets/prefabs/enemies/` (junto al de `Goblin`).
6. En el `WaveManager` de la escena, arrastrá este Prefab nuevo a **`Snake Prefab`** — `Snake Spawn Chance` ya viene en 25%, subilo si querés verlas aparecer más seguido mientras probás.
7. Probá: jugá una ronda y confirmá que aparecen serpientes mezcladas con goblins, que se mueven/persiguen igual (rodean Barricadas igual que un goblin), que la animación se ve como un wiggle de segmentos cuadrados verdes cambiando de dirección al moverse, y que muere con el mismo sprite "estirado" sin importar hacia dónde miraba. Dejate morder por una: confirmá que el golpe directo Y el efecto de veneno (verde, "Veneno" en el feedback) pegan EXACTAMENTE el mismo número cada vez, y que el veneno tira 3 golpes cada 3 segundos antes de cortarse solo. Confirmá también que "Cómo perdiste" en la pantalla de Game Over dice "Serpiente" si te mata una, y "Goblin" si te mata un goblin.

## 5.55 Los enemigos (Goblin y Serpiente, comparten IA) prefieren SIEMPRE rodear Barricadas y trampas de Pinchos — solo atacan/cruzan si no queda otra

Pedido: que ningún enemigo sea "tonto" — si existe cualquier forma de llegar al Player/Centro de Energía sin tocar una Barricada o pisar una trampa (aunque el camino sea mucho más largo), que la tome. La única manera de que el objetivo esté realmente a salvo es un cuarto completamente sellado por Barricadas — ahí sí, sin ninguna otra salida, recién ahí atacan la barrera o cruzan la trampa.

**Barricadas (`GoblinAI.RecomputePathTowards`) — cambio de criterio, ya no por costo tolerado:** antes comparaba "cuánto más caro es rodear vs romper" y rompía si el desvío pasaba de `Barricade Detour Tolerance Tiles` (6 tiles) — ese campo se sacó por completo. Ahora es mucho más simple y directo: **si existe CUALQUIER camino real (por más largo que sea), lo toma — nunca ataca la barrera mientras haya una salida.** Solo se planta a romperla cuando el segundo A* (con la barrera sólida) devuelve `null` — o sea, el objetivo quedó matemáticamente sellado, ni un solo camino posible.

**Trampas de Pinchos (`HazardGrid.cs`, nuevo + `GridPathfinder.cs`) — mecanismo nuevo, distinto al de las Barricadas:** una trampa NO bloquea físicamente (se puede caminar encima, a diferencia de una Barricada que hay que romper primero) — por eso en vez de un bloqueo duro con dos búsquedas, cada celda con una trampa activa le suma un costo extra bien alto (`Hazard Step Penalty` = 500, ver `GridPathfinder`) al A*. Con eso, el algoritmo naturalmente prefiere cualquier rodeo razonable en vez de cruzarla — pero si esa es la ÚNICA forma de llegar al objetivo, el A* la sigue encontrando igual (más cara que cualquier otra, pero sigue siendo mejor que ningún camino) y el enemigo cruza aceptando el golpe. `HazardGrid` registra CUALQUIER `Spike` activo — puesta a mano, soltada por "Trampas al Morir", o comprada y colocada (`SpikeTrapPlacer`) — todas, sin importar si "Only Damage Goblins" está tildado, porque en cualquiera de los dos casos la trampa puede llegar a lastimar a un enemigo que pase encima.

**Nada de esto necesita Prefabs nuevos ni tocar nada en el Editor** — es 100% código, y usa exactamente los mismos Prefabs de Barricada/Trampa que ya ibas a armar para 5.47/5.51/5.53. Cuando termines de armarlos, este comportamiento ya va a estar andando solo.

**Para probar (una vez que tengas Barricadas y Trampas de Pinchos armadas en el Editor):**
1. Encerrá al Player o al Centro en una sala con UNA sola salida angosta, y ponele una Barricada ahí — los goblins/serpientes deberían romperla (no tienen otra opción).
2. Dejá una Barricada tapando un camino, pero con otra ruta alternativa MUCHO más larga hacia el mismo objetivo — confirmá que los enemigos prefieren la vuelta larga antes que atacar la barrera, sin importar lo lejos que quede.
3. Poné una trampa de Pinchos en el único pasillo hacia el objetivo — los enemigos deberían cruzarla igual (no tienen otra opción) y recibir el golpe.
4. Poné una trampa de Pinchos en un pasillo que tiene otra ruta alternativa — confirmá que los enemigos prefieren la otra ruta y ni se acercan a la trampa.
5. Encerrá al objetivo por completo con Barricadas por los 4 lados (sin ningún hueco) — confirmá que ahí sí, recién ahí, los enemigos se plantan a romper una para poder entrar.

## 5.56 Corrección de 5.55: vuelve una comparación de distancia (no "siempre rodear") + Barricada con 3x la vida del jugador

Probando 5.55, el usuario reportó que los enemigos rodeaban SIEMPRE aunque el rodeo quedara larguísimo — exactamente lo que decía el diseño anterior, pero no lo que en el fondo se quería. Corrección: `GoblinAI.RecomputePathTowards` vuelve a comparar distancias, esta vez por PROPORCIÓN en vez del viejo offset fijo en tiles de 5.51 — compara "el camino que se interpone" (directo, como si la barrera no estuviera) contra "el camino de sacarle la vuelta" (rodeándola de verdad): si el rodeo no se pasa de **`Barricade Detour Cost Multiplier`** (2.5 por defecto) veces el directo, lo toma; si se pasa, o si de plano no hay ninguna ruta real (sellado del todo), se planta a romperla. Ejemplo con el default: un objetivo a 10 tiles en línea recta tolera un rodeo de hasta 25 tiles antes de que convenga más romper. Si 2.5 no se siente bien (muy exigente o muy permisivo), es un campo del Inspector del Goblin/Serpiente, ajustalo sin tocar código.

**Barricada con 3x la vida del jugador, siempre (`Shop.cs`):** nuevo `Barricade Health Multiplier` (3 por defecto) — `Shop.BuyBarricade()` ahora calcula la vida de la Barricada como `Vida Máxima del Jugador × 3` (antes era una copia 1:1) antes de pasársela a `BarricadePlacer`. Aplica a CUALQUIER Barricada comprada por la Tienda, siempre, automáticamente — no hay que tocar nada por partida a partida ni por Barricada.

**Ojo con esto:** el multiplicador de vida solo aplica a las Barricadas que pasan por `Shop.BuyBarricade()` — una Barricada puesta DIRECTO en la escena (con `Activate On Awake` tildado, ver el addendum de 5.51) usa la vida que ya tenga puesta a mano su propio `Health`, no se le aplica ningún x3 automático. Si querés que la que estás probando ahora tenga 3x la vida del jugador, poné ese número a mano en su `Health.Max Health`.

## 5.57 Bug compartido: el fantasma de colocación quedaba invisible (Z en 0) + la Trampa de Pinchos ahora se coloca por dirección del jugador, no con el mouse

**Bug (afectaba a `BarricadePlacer` Y `SpikeTrapPlacer` por igual):** el usuario compró la Trampa de Pinchos y no pasó nada visible — plata descontada, sin fantasma, Space sin efecto. Causa: `GridPathfinder.SnapToCellCenter` devuelve un `Vector2` (a propósito, es un punto 2D), pero ambos Placer lo asignaban DIRECTO a `ghost.transform.position` (un `Vector3`) — la conversión implícita de Vector2 a Vector3 pone **Z=0**, pisando el Z real con el que se había instanciado el fantasma (el del Player, uno normal y visible). Mismo bug exacto que ya habíamos encontrado y arreglado con las trampas de "Trampas al Morir" (`GoblinAI.TryDropDeathTrap`, ver 5.50) — acá volvió a aparecer en un lugar distinto. Arreglado en los dos scripts: ahora se pisan solo X/Y de `transform.position`, nunca Z.

**Cambio de UX pedido — la Trampa de Pinchos ya NO se coloca con el mouse (`SpikeTrapPlacer.cs`):** en vez de una vista previa que sigue al cursor dentro de un rango, ahora se engancha sola a la celda de la grilla inmediatamente enfrente de hacia dónde está mirando el jugador — reusa `PlayerController.FacingDirection` (la misma dirección que ya usan las Dagas Arrojadizas para apuntar sin mouse, es la última dirección en la que te moviste, se queda fija si dejás de caminar, nunca "se resetea" sola). A medida que caminás o girás, la vista previa la va siguiendo sola; con Space la confirmás donde esté en ese momento, con Escape cancelás y se devuelve la plata, igual que antes. Se sacó `Max Placement Range` (ya no aplica, no hay mouse) y se agregó `Placement Distance` (1 por defecto = una celda de distancia).

**La Barricada NO cambió** — sigue con el flujo de mouse + rango + rotación de siempre (Q/E, Space, Escape), porque necesita precisión para anclarse bien a una pared; solo se le arregló el bug del Z.

**Falta en el Editor:** nada nuevo — el `Spike Trap Placer` ya armado en el paso anterior sigue funcionando igual, solo cambió CÓMO se posiciona la vista previa (dirección del jugador en vez de mouse). Probá: comprá la trampa, caminá mirando hacia distintos lados y confirmá que la vista previa (ahora sí visible) se reacomoda sola a la celda de enfrente sin que muevas el mouse, y que Space la confirma donde esté parada en ese momento.

## 5.58 Trampa de Pinchos: alineación prolija, no se puede apilar sobre otra trampa, y ya no queda trabada si morís colocándola

**Bug de alineación (reportado con captura — 6 trampas en una grilla de 2 columnas visiblemente descuadrada):** `SpikeTrapPlacer.GetSnappedPositionInFrontOfPlayer` calculaba `posición cruda del jugador + dirección × distancia` y RECIÉN DESPUÉS encajaba ese punto combinado a la grilla — como la posición del jugador casi nunca cae justo en el centro de su propia celda, el mismo "mirando hacia abajo" podía terminar en columnas distintas según en qué pedacito de su celda estuviera parado, dando una fila desalineada. Arreglado encajando primero la posición del PROPIO jugador a su celda, y recién ahí sumando exactamente un paso cardinal (arriba/abajo/izquierda/derecha, redondeando la dirección diagonal a la más cercana de las cuatro, mismo criterio que ya usa `GoblinAI.SetFacing`) — así la celda de destino depende solo de en qué celda estás parado y hacia dónde mirás, nunca de tu posición exacta en píxeles dentro de esa celda.

**No se puede colocar una trampa encima de otra:** ya estaba cubierto que no se pueda colocar sobre Cofres/Cajas/Estantes, Barricadas, paredes o huecos (`GridPathfinder.IsWalkableWorld`, esto no cambió). Lo que faltaba era el caso de otra trampa de Pinchos ya puesta ahí (a mano, soltada por "Trampas al Morir", o comprada antes) — para el pathfinding una celda con trampa sigue siendo "caminable pero cara" a propósito (`HazardGrid`, ver 5.57/`GridPathfinder.HazardStepPenalty`), no bloqueada, así que `IsWalkableWorld` sola no alcanzaba para impedir apilarlas. Se agregó `GridPathfinder.IsHazardousWorld(Vector2, Tilemap[])` (mismo patrón que `IsWalkableWorld`, consulta `HazardGrid`) y un nuevo `SpikeTrapPlacer.IsSpotValid` que exige `IsWalkableWorld && !IsHazardousWorld` — se usa tanto en el `Update()` de todos los días como en el arreglo de abajo.

**Bug más serio encontrado de paso (no lo pediste, pero afecta directo al combate): morir a mitad de colocación dejaba el ataque trabado para siempre.** Ni `BarricadePlacer` ni `SpikeTrapPlacer` le avisaban nada a `PlayerDeathHandler` — si morías con el fantasma todavía activo (nunca confirmado ni cancelado), `IsPlacing` se quedaba en `true` PARA SIEMPRE, y como `PlayerAttack`/`PlayerMelee` chequean `if (BarricadePlacer.IsPlacing || SpikeTrapPlacer.IsPlacing) return;`, eso bloqueaba el ataque incluso después de reaparecer/reiniciar la ronda. Arreglado con dos comportamientos DISTINTOS a propósito:
- **Trampa de Pinchos → `SpikeTrapPlacer.ForceConfirmOnDeath()`:** la coloca directo donde moriste (o, si esa celda puntual no es válida — por ejemplo caíste encima de un objeto — en la caminable más cercana, `GridPathfinder.FindNearestWalkable`), tal como pediste ("donde morí, o la posición más cerca que se pueda"). Es seguro forzarla ahí porque una trampa puede ir en CUALQUIER celda caminable, no necesita anclarse a nada.
- **Barricada → `BarricadePlacer.CancelIfPlacing()`:** en cambio esta cancela y devuelve la plata, NO la fuerza a colocarse donde moriste. Decisión mía, no la pediste explícitamente para la Barricada — la razón es que una Barricada sí tiene un requisito extra (`IsWallOrBarricadeAdjacent`, tiene que tocar una pared u otra Barricada para sellar algo de verdad) que el punto exacto donde moriste probablemente no cumple; forzarla ahí podría dejarla plantada sin sellar nada. Cancelar+reembolsar evita eso y de paso resuelve el mismo bug de `IsPlacing` trabado.

Ambos métodos se llaman desde `PlayerDeathHandler.HandleDied()`, junto con el resto de las habilidades que se desactivan al morir.

**Falta en el Editor:** nada nuevo — no se creó ningún Prefab ni campo nuevo que haya que asignar a mano; `PlayerDeathHandler` ya tenía auto-asignación por `GetComponent` para los dos Placer, así que si ambos scripts (`BarricadePlacer`/`SpikeTrapPlacer`) ya están en el GameObject del Player (deberían estarlo desde que se armó la compra de Barricada/Trampa), esto funciona solo. Para probar: comprá una trampa (o una barricada), dejala a medio colocar (fantasma activo, sin apretar Space ni Escape) y dejate matar por un goblin — al reaparecer, confirmá que SÍ podés atacar de nuevo (antes se quedaba trabado).

## 5.59 Serpiente: borde negro, barra de vida propia y animación a 4 cuadros (más fluida)

Tres retoques al arte 100% por código de la Serpiente (`SnakeSpriteFactory`, ver 5.54), pedidos comparándola con cómo se ven la Barricada y los Goblins:

**Borde negro (`SnakeSpriteFactory`):** cada cuadro (los de caminar Y el de muerte) ahora pasa por un `ApplyOutline` nuevo al final — dibuja el cuerpo como siempre y recién ahí rellena de negro cualquier pixel transparente que toque al cuerpo, incluso en diagonal (para que las esquinas del contorno queden selladas y no con muescas). Mismo efecto visual que el contorno negro de la Barricada, pero calculado, no dibujado a mano — como toda la Serpiente no tiene arte propio, no hay un sprite fuente del que "copiar" el borde.

**Barra de vida (`GoblinAI` + `WorldHealthBar`):** hasta ahora la barra de vida de los enemigos era 100% manual — un GameObject hijo (`GoblinBarFill`) armado a mano dentro de `Goblin.prefab`, con `WorldHealthBar` apuntando por Inspector a su `Health` y a sí mismo como `fillTransform`. Como todavía no existe ningún Prefab de Serpiente armado en el Editor (sigue pendiente, ver la lista de instrucciones), copiar ese mismo cableado a mano habría sido un paso más agregado a esa lista. En cambio, `GoblinAI.Awake()` ahora llama a un `EnsureHealthBar()` nuevo: si NO encuentra ya un `WorldHealthBar` entre sus hijos (`GetComponentInChildren`), arma uno solo — mismo color rojo-naranja semitransparente, mismo tamaño relativo y misma posición sobre la cabeza que la barra real del Goblin, calcados de `Goblin.prefab` para que se vean idénticas. Para esto `WorldHealthBar` ganó un método público `Setup(Health, Transform)` (antes solo se armaba a través de los campos `[SerializeField]` del Inspector). El Goblin real, que YA trae su barra armada a mano, no se toca — `EnsureHealthBar` la detecta y no hace nada. Resultado práctico: cuando armes el Prefab de la Serpiente en el Editor, sale con barra de vida sola, sin ningún paso extra ahí (se puede desactivar con el nuevo campo `Auto Create Health Bar If Missing` en el Inspector de `GoblinAI` si alguna vez no se quiere).

**Animación más fluida (`SnakeSpriteFactory`):** el wiggle tenía solo 2 cuadros, ubicados en las puntas opuestas de la onda (fase 0 y fase π) — se sentía como un parpadeo entre 2 poses en vez de una serpiente reptando. Ahora son 4 cuadros, repartidos parejo en todo el ciclo (fase 0, π/2, π, 3π/2), tanto para el set horizontal como el vertical. `ProceduralSpriteAnimator` no necesitó ningún cambio — ya ciclaba genéricamente por `frames.Length`, así que reconoce los 4 cuadros nuevos solo.

**Falta en el Editor:** nada nuevo por esto — sigue pendiente lo de siempre (armar el Prefab de la Serpiente: `SpriteRenderer` + `Collider2D` + `Rigidbody2D` + `GoblinAI` + `ProceduralSpriteAnimator`, SIN `Animator`, con `Applies Poison On Hit` tildado), pero con este cambio ese Prefab va a salir con borde negro, barra de vida y animación de 4 cuadros solo, sin pasos nuevos que agregar a esa lista.

**Corrección (2026-09-21):** resultó que SÍ había una Serpiente ya armada — puesta directo en la escena (`SampleScene.unity`, GameObject "Serpiente") en vez de guardada como Prefab aparte, por eso no aparecía al buscar archivos `.prefab`. Los dos bugs de 5.60 (abajo) se encontraron y arreglaron revisando ESA instancia.

## 5.60 Serpiente: dos bugs encontrados jugando — animación "Arriba" volteada y nunca ataca al Centro de Energía

**Bug 1 — caminando hacia arriba se ve mirando hacia abajo:** a propósito, `SnakeSpriteFactory.VerticalFrames` reusa el MISMO set de cuadros (cabeza fija abajo) tanto para "Walk_Down" como para "Walk_Up" (ver 5.54) — una simplificación mía para no tener que generar un segundo set de cuadros, pero se ve mal: caminando hacia arriba, la cabeza (con los ojos) sigue apuntando para abajo. Arreglado en `ProceduralSpriteAnimator.Play(string state)`: ahora espeja el sprite en vertical (`spriteRenderer.flipY = state == "Walk_Up"`) cuando el estado es "Walk_Up", dejándolo tal cual para cualquier otro estado (Down, Side, la muerte). Va ahí y no en `GoblinAI.SetFacing` a propósito — ESE flip es un detalle de cómo `SnakeSpriteFactory` arma sus cuadros (reusa el mismo set para las 2 direcciones), no algo genérico de todo enemigo; el Goblin usa un Animator de verdad con un clip PROPIO para cada dirección, así que tocar `SetFacing` lo hubiera afectado también y arruinado su sprite de "Arriba" real.

**Bug 2 — nunca ataca al Centro de Energía:** la causa no tenía nada que ver con colisiones ni con `Attack Range` (se descartó esa hipótesis: el Centro de Energía no tiene `Rigidbody2D` y su `CircleCollider2D` es un Trigger, así que nunca bloquea físicamente a nadie). La causa real: la Serpiente puesta en la escena tenía, de más, un componente `Targetable` sobre sí misma — nada en el juego le pone uno a un enemigo a propósito (`Goblin.prefab` no tiene ninguno; solo lo tienen el Jugador, los Centros de Energía y las Barricadas, que sí necesitan poder ser "el objetivo" de un GoblinAI). Con ese Targetable de más, `Targetable.FindNearest` (la búsqueda de "objetivo más cercano" que usa quien NO está en Ronda de Asalto ni enganchado en aggro con el jugador) se encontraba a SÍ MISMA como candidata — a distancia 0, le ganaba SIEMPRE a cualquier otro objetivo real (jugador o centro), así que se quedaba trabada "persiguiéndose a sí misma" en vez de ir hacia el centro. Como mientras pelea de cerca con el jugador el aggro (`aggroTimer`) fuerza el objetivo al jugador igual, ESE caso se veía bien — el bug solo se notaba en el modo "ir al objetivo más cercano" normal, que es el que decide si va al centro.

Arreglo con dos partes:
- Se sacó ese `Targetable` de más de la Serpiente en la escena.
- Se blindó `Targetable.FindNearest` en código para que ESTO no pueda volver a pasar en silencio con ningún enemigo futuro: ahora salta cualquier candidato que tenga un `GoblinAI` (mismo criterio que ya usaba para saltarse las Barricadas) — así que aunque algún Prefab de enemigo termine con un Targetable de más por error, nunca se va a poder autoelegir ni elegir a otro enemigo como blanco.

**Falta en el Editor:** nada — la Serpiente de la escena ya quedó arreglada directamente (no hay ningún Prefab separado que además haya que corregir). Para probar: dejá que la Serpiente pierda de vista al jugador (que se le pase el aggro, alejate y esperá esos ~5 segundos) y confirmá que camina derecho hacia el Centro de Energía más cercano y lo ataca al llegar — antes se quedaba dando vueltas sin ir a ningún lado.

## 5.61 Serpiente: se atoraba contra cajas/cofres en vez de rodearlos, y la barra de vida se veía muy chica

**Se atoraba contra cajas/cofres (`SampleScene.unity`, GameObject "Serpiente"):** no era un problema de pathfinding — la búsqueda de camino (`GridPathfinder`) ya evita bien las celdas con Cofre/Caja/Estante (`DynamicObstacles`), eso nunca cambió. El problema era el propio `Collider2D` de la Serpiente: tenía un `BoxCollider2D` de 1x1 — es decir, un cuerpo físico del mismo ancho que una celda ENTERA de la grilla. El Goblin, en cambio, usa un `CircleCollider2D` bien chico (radio 0.16, menos de un tercio de una celda). Con un cuerpo casi tan ancho como el pasillo mismo, la Serpiente rozaba/chocaba contra cualquier obstáculo en una celda vecina aunque el camino elegido pasara por la celda de al lado — se veía como si "intentara atravesar" la caja, cuando en realidad su propio cuerpo no entraba en el hueco que el pathfinding sí consideraba libre. Arreglado cambiando ese `BoxCollider2D` por un `CircleCollider2D` de radio 0.22 (mismo tipo de collider que el Goblin, chico, para deslizarse bien en las esquinas — un círculo no se "engancha" en cantos como puede pasarle a una caja).

**Barra de vida muy chica:** tenía razón — medí las barras reales del Goblin y del Centro de Energía y las dos terminan viéndose de un tamaño de MUNDO de aproximadamente 0.64 de ancho x 0.08 de alto. La barra que le armé a la Serpiente en 5.59 usaba esos mismos números pero pensados como si fueran ESCALA LOCAL (0.32x0.04) — para el Goblin eso funciona porque su Transform raíz ya está escalado 2x (así que 0.32 termina viéndose como 0.64 de verdad), pero la Serpiente no tiene ese 2x, así que su barra terminaba literalmente a la MITAD del tamaño real de las de referencia. Arreglado en `GoblinAI.cs`: `Health Bar Size` ahora es directamente 0.64x0.08 (tamaño de mundo ya calculado, no algo para multiplicar por la escala del Prefab) — se ve igual de gruesa que la del Goblin/Centro sin importar a qué escala esté el sprite del enemigo.

**Falta en el Editor:** nada — los dos arreglos son directo sobre la Serpiente de la escena (el collider) y sobre el valor por defecto en el script (la barra, que al no estar todavía guardado ningún valor a mano en la escena para ese campo nuevo, toma el default nuevo solo). Para probar: caminá con la Serpiente hacia un Cofre/Caja puesto en un pasillo angosto y confirmá que lo esquiva en vez de trabarse, y mirá que su barra de vida ahora se vea tan gruesa como la de un Goblin.

## 5.62 Rondas: configuración agrupada por tipo de enemigo (cuántos Goblins, cuántas Serpientes, con su propio intervalo y stats, en vez de una probabilidad al azar)

**Pedido:** poder configurar, por ronda, cuántos Goblins y cuántas Serpientes salen, cada uno con su propio intervalo de spawn y sus propios stats — y que agregar un 3er/4to tipo de enemigo más adelante sea fácil, no algo para reescribir todo de nuevo. Reemplaza por completo el viejo sistema de `Snake Spawn Chance` (una probabilidad global de que CADA enemigo que saliera fuera Serpiente en vez de Goblin, sorteada al azar, sin control de cantidades reales).

**Diseño nuevo — dos piezas separadas a propósito:**
- **`WaveManager.Enemy Types`** (el "roster"): la lista de qué tipos de enemigo existen y su Prefab — se asigna UNA sola vez acá, con un `Id` de texto corto (`goblin`, `snake`, ...). Agregar un tipo de enemigo nuevo a futuro es sumar una fila acá con su Prefab; nada más hay que tocar en código.
- **`RoundManager.rounds[].enemyGroups[]`** (la config por ronda): cada ronda tiene ahora una LISTA de grupos en vez de una sola configuración plana — un grupo por tipo de enemigo que esa ronda quiera usar, cada uno con `Enemy Type Id` (tiene que coincidir EXACTO con algún `Id` de arriba), `Count`, `Min/Max Spawn Interval` y `Stats` (vida/daño/cooldown/velocidad) — completamente independientes entre grupos. Los grupos de una misma ronda spawnean TODOS EN PARALELO (cada uno con su propio timer), así los tipos se van mezclando en el tiempo en vez de salir todos los Goblins primero y recién después las Serpientes.

**Se migraron las 10 rondas ya afinadas a mano** (las que tenías tuneadas en `SampleScene.unity`, no las del código — esas seguían un poco desactualizadas) al nuevo formato SIN perder ningún número: cada ronda quedó con un grupo `goblin` con exactamente el mismo Count/Intervalo/Stats que ya tenías, más un grupo `snake` nuevo con **Count en 0** (o sea: desactivado, no rompe nada de lo que ya tenías funcionando) y las stats arrancando en espejo de las del Goblin de esa misma ronda, listas para que las subas de a poco. Para activar Serpientes en una ronda: entrá al Inspector de `RoundManager` → `Rounds` → la ronda que quieras → el grupo `snake` → subile `Count` (y ajustá `Stats`/intervalo a gusto).

**También se creó `Assets/prefabs/enemies/Snake.prefab`** — hasta ahora la Serpiente SOLO existía como un GameObject suelto puesto a mano en la escena (por eso no aparecía al buscar archivos `.prefab`, ver la corrección en 5.59), así que no había ningún Prefab real que el roster de arriba pudiera referenciar. Se armó copiando la configuración actual (ya con todos los arreglos: `CircleCollider2D` de 5.61, barra de vida de 5.61, veneno al golpear, etc.) de esa instancia de la escena a un Prefab de verdad, mismo criterio que `Goblin.prefab`. La Serpiente suelta que ya tenías en la escena para pruebas NO se tocó — sigue ahí igual que antes, aparte de este Prefab nuevo.

**Qué se sacó:** `WaveManager.Goblin/Snake Prefab`, `Snake Spawn Chance`, `Goblin Count`, `Min/Max Spawn Interval`, `Auto Start On Play` (no se usaba — ya estaba destildado en la escena, `RoundManager` es el único que de verdad arranca la primera ronda) y los métodos `SetSpawnIntervalRange`/`SetEnemyStatOverride` — todos reemplazados por `Enemy Types` + `StartWave(EnemyGroupConfig[])`. `RoundConfig` pasó de 4 campos planos a un solo array `enemyGroups`.

**Falta en el Editor:** nada para que siga funcionando como antes (la migración ya dejó todo con los mismos números de Goblins que tenías, y `Enemy Types` ya quedó con el Goblin y la Serpiente nueva asignados). Lo único que queda es DECISIÓN de diseño tuya: en qué rondas querés que aparezcan Serpientes y cuántas — subí el `Count` del grupo `snake` en las rondas que quieras desde el Inspector de `RoundManager`.

## 5.63 Tercer tipo de enemigo: la Rata (la más débil, la más rápida, loot mínimo) + se preparó el terreno para meter más tipos de Goblin

**Contexto del pedido:** el plan a futuro es que los primeros niveles sean Ratas y Serpientes, después Goblins, y más adelante combinaciones de todo — además de ir sumando más VARIANTES de Goblin con el tiempo. Esta entrada agrega la Rata en sí (arte, Prefab, stats, enganchada al sistema agrupado de 5.62) y dos piezas de infraestructura para que sumar el próximo tipo sea cada vez más liviano — la curva real de "qué aparece en qué ronda" queda como decisión tuya, igual que quedó la Serpiente en 5.62 (ver más abajo).

**La Rata en sí:** mismo criterio que la Serpiente — reusa `GoblinAI` entero (nada de clase nueva, automáticamente compatible con TODAS las habilidades/mecánicas que ya integran contra `GoblinAI`) con su propio sprite generado por código (`RatSpriteFactory.cs`), sin `Animator`, con `ProceduralSpriteAnimator`. Identidad: la más débil (6 de vida base), la más rápida (2.2 de velocidad base, contra 1 del Goblin), el ataque más flojo (1 de daño fijo) y el loot más flaco (0-1 monedas, nada de flechas) — todo esto vive en `Assets/prefabs/enemies/Rat.prefab`. El sprite (24x24, más chico que el lienzo de 32 de la Serpiente, Y ADEMÁS renderizado a 0.75 unidades de mundo en vez de 1 — ver el Pixels Per Unit en `RatSpriteFactory`) es un cuerpo chico + cabeza con orejas/hocico rosado/ojo + una cola fina que "late" de lado a lado en 4 cuadros, mismo tratamiento de borde negro que la Serpiente.

**Infraestructura para que sumar el PRÓXIMO tipo sea más fácil:**
- **`ProceduralSpriteUtils.cs` (nuevo):** las herramientas de dibujo (textura transparente, cuadrado, rectángulo, borde negro de 1px) que antes vivían duplicadas DENTRO de `SnakeSpriteFactory` se sacaron a esta clase compartida — `SnakeSpriteFactory` y `RatSpriteFactory` la usan las dos, y el próximo enemigo "de cuadraditos" también va a poder reusarla sin copiar nada.
- **`ProceduralSpriteAnimator` ahora tiene un campo `Kind`** (`Snake`/`Rat`, un enum nuevo `ProceduralEnemyKind`) en vez de tener `SnakeSpriteFactory` pegado a fuego en el código — elige de qué *SpriteFactory sacar los cuadros según ese campo. Sumar un tipo de enemigo "simple" (sin Animator, arte por código) nuevo a futuro es: crear su propio `TalCosaSpriteFactory.cs` (reusando `ProceduralSpriteUtils`), sumar un valor al enum, y un `case` en `GetFramesForState` — no hay que tocar nada más. (Las instancias ya existentes de la Serpiente no se rompen: `Kind` no estaba guardado antes, así que toma el valor por defecto del enum, que es `Snake`.)

**Enganchada al sistema de 5.62:** se agregó `id: rat` al roster de `WaveManager.Enemy Types` (apuntando a `Rat.prefab`), y un grupo `rat` nuevo a las 10 rondas (tanto en `SampleScene.unity` como en el default de `RoundManager.cs`) — con **`Count` en 0** en todas (no cambia nada de lo que ya tenías andando) y stats ya pensadas para sentirse "débil y rápida" en relación al Goblin de esa misma ronda (vida ~40% de la del Goblin, daño bastante más bajo, velocidad ~40-50% más alta), listas para subir el `Count` en las rondas que quieras.

**Lo que quedó como decisión tuya (no lo toqué):** en qué rondas exactas metés Ratas/Serpientes/Goblins y en qué proporción — el plan que describiste ("primeros niveles Ratas y Serpientes, después Goblins, después combinado") es una decisión de diseño de curva de dificultad, no algo que tenga sentido que decida por vos. Con el sistema de 5.62 + esto, armar esa curva es puro trabajo de Inspector: subir/bajar `Count` por grupo en cada ronda de `RoundManager`.

**Falta en el Editor:** nada para que compile y siga funcionando — `Enemy Types` ya quedó con los 3 tipos asignados y los grupos `rat` ya están en las 10 rondas con `Count: 0`. Para probar la Rata ahora mismo sin esperar a armar la curva completa: en cualquier ronda, Inspector de `RoundManager` → esa ronda → grupo `rat` → subile el `Count`.

**Retoque de consistencia (post-check pedido por el usuario, "¿qué falta en el Editor?"):** al armar `Snake.prefab`/`Rat.prefab` copiando la instancia vieja de la escena, se arrastraron dos cosas sin actualizar — `Death Trap Prefabs`/`Crate Drop Prefabs` quedaron vacíos (así que matar una Serpiente o una Rata no soltaba trampa/caja aunque el jugador tuviera esas habilidades desbloqueadas, a diferencia del Goblin) y `Crate Drop Chance` seguía en el 0.9 "exagerado a propósito para probar" de 5.52, nunca bajado a los 0.1 de siempre para estos dos Prefabs. Se corrigieron los dos: ambos Prefabs ahora apuntan a los mismos `Ability Spike Trap Variant`/`BreakableCrate Is Ephemeral` que ya usa el Goblin, con `Crate Drop Chance` en 0.1 como corresponde.

## 5.64 Dos bugs más de la Serpiente/Rata encontrados jugando: el Aura de Espinas las ignoraba, y la Serpiente dejaba caer demasiadas monedas (con una etiqueta "xN" que confundía)

**El Aura de Espinas no reaccionaba a las Ratas (ni a las Serpientes):** causa real en `ThornsAuraAbility.HandleDamaged` — el reflejo de daño Y la ráfaga de espinas en 360° estaban los DOS atados a un solo chequeo, `if (health.LastDamageSourceName != "Goblin") return;`, un string fijo. Como `GoblinAI.attackSourceName` es configurable por Prefab (para el texto de "cómo perdiste" y el feedback de golpe — el Goblin usa `"Goblin"`, la Serpiente `"Serpiente"`, la Rata `"Rata"`), cualquier golpe que NO viniera literalmente de algo llamado "Goblin" pasaba de largo sin activar nada del Aura, ni el reflejo ni la ráfaga. Arreglado sin volver a hardcodear una lista de nombres (que se habría vuelto a romper con el próximo tipo de enemigo): `GoblinAI` ahora expone `AttackSourceName` como propiedad pública, y `ThornsAuraAbility` compara el nombre del golpe contra el `AttackSourceName` DEL ATACANTE ENCONTRADO en esa posición (no contra un string fijo) — funciona igual para cualquier GoblinAI, sea cual sea su nombre, sin tener que acordarse de tocar este archivo cada vez que se agregue un tipo nuevo.

**La Serpiente dejaba caer demasiadas monedas, y a veces con una etiqueta "xN" que parecía mentir:** revisando a fondo `CoinStacker`/`CoinPickup`/`Currency` (la moneda que se ve en el piso con una etiqueta "x10" SÍ tiene `value = 10` de verdad, y `Collect()` suma exactamente ese número — no encontré ningún bug de fondo ahí; de hecho los Cofres/Cajas ya vienen usando totales grandes con este mismo sistema hace rato sin este problema) — la causa real era mucho más simple: `Snake.prefab` había quedado con `Min/Max Coin Drop` en **2 a 10** (copiado tal cual de la vieja instancia de prueba en la escena), contra el 0 a 3 del Goblin. Con un rango tan alto, era fácil que el total cayera justo en 10 — el único caso en que `CoinStacker` junta TODO en una sola pila "x10" en vez de repartirlo en 2-3 monedas más chicas — y de ahí la sensación de "esto no puede ser cierto". Bajado a **0 a 3**, igual que el Goblin — con ese rango, el total nunca llega a los 6+ que hacen falta para que aparezca una etiqueta "xN" siquiera.

**Si en algún momento volvés a ver una moneda con una etiqueta que no coincide con lo que te da (con CUALQUIER enemigo, no solo la Serpiente):** avisame con el número exacto que viste y cuánto te dio de verdad — con eso confirmado de forma reproducible puedo mirarlo más a fondo. Por ahora, con el rango bajado, no debería volver a pasar con la Serpiente.

**Falta en el Editor:** nada — los dos arreglos son directo sobre el script (`ThornsAuraAbility`/`GoblinAI`) y sobre `Snake.prefab` (`Min/Max Coin Drop`). Para probar: dejá que una Rata o una Serpiente te peguen con el Aura de Espinas desbloqueada y confirmá que también les rebota daño y sale la ráfaga de espinas (antes solo pasaba con Goblins); y matá varias Serpientes seguidas y confirmá que el loot de monedas se siente parecido al de un Goblin, sin picos raros.

## 5.65 Orbe Orbital: más daño y corazones más grandes (costaba atinarle a enemigos chicos como la Rata)

Pedido directo: la habilidad hacía poco daño y el área de golpe se sentía muy chica, sobre todo contra la Rata (0.75 unidades de mundo, más chica que Goblin/Serpiente — ver 5.63) — con corazones chicos y girando, fácil que un enemigo rápido y angosto cruce el anillo entre un pulso de daño y el siguiente sin llegar a tocarlo. Subidos en `OrbitalOrbsAbility.cs` (y reflejado en la instancia real del Jugador en `SampleScene.unity`, que ya tenía estos valores guardados a mano):

- **`Hit Radius`** (el área de golpe de verdad, la que usa `Physics2D.OverlapCircleAll` para detectar a quién le pega): 0.35 → **0.55**.
- **`Orb Scale`** (el tamaño VISUAL del corazón): 0.35 → **0.55**, subido en la misma proporción que el `Hit Radius` a propósito — así el corazón que se ve grande es el mismo que realmente pega grande, sin "radio invisible" de más ni de menos.
- **`Min/Max Damage`**: 1-3 → **2-5** por pulso (recordá que además escala con cada nivel de "Daño Daga" comprado en la tienda general, eso no cambió).

La mejora propia (nivel 4, +25% de `Hit Radius`) sigue funcionando igual — como es un porcentaje sobre el valor base, ahora escala desde el 0.55 nuevo en vez del 0.35 viejo, automáticamente.

**Falta en el Editor:** nada — los tres valores ya quedaron actualizados directo en la instancia del Jugador en la escena. Para probar: desbloqueá/tené la habilidad activa, dejá que los corazones giren cerca de una Rata y confirmá que ahora es mucho más fácil que la agarren de refilón, y que el daño por pulso se siente notoriamente más fuerte que antes.

## 5.66 Cuarto tipo de enemigo: el Vampiro (ataca a distancia, mismo bicho que el Vampiro Acompañante pero hostil)

**Primer enemigo a DISTANCIA del juego** — hasta ahora Goblin/Serpiente/Rata son los tres cuerpo a cuerpo (`GoblinAI` corre hasta `Attack Range` y pega directo). El Vampiro necesitaba una forma de "atacar" distinta (disparar en vez de pegar) sin duplicar todo el resto de `GoblinAI` (pathfinding, esquivar barricadas/trampas, barra de vida, loot, integración con las 25+ habilidades que ya buscan `GoblinAI` por el mapa) — mismo criterio de siempre: se generaliza `GoblinAI`, no se crea una clase aparte.

**Cómo funciona el ataque a distancia (`GoblinAI.cs`):** nuevo flag `Is Ranged Attacker` — tildado, en vez de pegarle directo al objetivo cuando está a `Attack Range`, dispara un `EnemyProjectile` (nuevo, vuelo recto sin rebote ni homing, apunta a donde estaba el objetivo AL DISPARAR — mismo criterio "sin perseguir" que el resto de los proyectiles de este juego) que recién hace daño si de verdad llega a tocar al jugador. El truco para que "ataque de lejos" salga gratis con la lógica que YA existe: `Attack Range` en el Vampiro está puesto bien grande (5.5) en vez del ~1 de un cuerpo a cuerpo — como `GoblinAI` ya se queda quieto y "ataca" apenas está a `Attack Range` o menos (sin seguir acercándose), un rango grande hace que se quede lejos solo, sin tocar nada del movimiento/pathfinding. Antes de disparar se traza una línea recta contra la capa Obstacles (capa 8, la misma que ya usan el Aura de Espinas y el Vampiro Acompañante) — si hay una pared en el medio, no dispara esa vez (para que no tire "a través" de una pared), pero el cooldown se reinicia igual así no reintenta frame a frame.

**`EnemyProjectile.cs` (nuevo):** hermano de `BoneProjectile` pero al revés — ese solo puede dañar `GoblinAI` (proyectiles del jugador), este solo daña al Jugador (proyectiles de un enemigo). Se separaron a propósito en vez de generalizar una sola clase para las dos direcciones.

**El sprite del Vampiro (`VampireSpriteFactory.cs`, nuevo) reusa la silueta que ya tenía `VampireCompanionAbility`** (cuerpo ovalado + alas de murciélago + ojos rojos) — el enemigo hostil y el familiar aliado se leen como el mismo bicho, a propósito. Con el borde negro de 1px de siempre (`ProceduralSpriteUtils`). A diferencia de la Serpiente/Rata, esta silueta es SIMÉTRICA (un murciélago visto desde arriba) — no hace falta un set horizontal distinto del vertical, el mismo set de 4 cuadros sirve para las 3 direcciones de caminar, la animación la da el aleteo de las alas (se abren y cierran), no un cambio de silueta por dirección. `ProceduralSpriteAnimator` ganó un 3er valor en su enum `Kind` (`Vampire`) para poder elegirlo.

**Identidad del Vampiro** (`Assets/prefabs/enemies/Vampire.prefab`, nuevo): vida media (14 en la ronda 1, escala ~0.7x la del Goblin de esa misma ronda por ronda), daño parecido al del Goblin (no pega más fuerte por ser a distancia), cooldown de disparo ~30% más lento que el cooldown de golpe del Goblin (para compensar la ventaja de no tener que acercarse), y MUY lento caminando (~0.5x la velocidad del Goblin — se queda plantado disparando en vez de perseguir). Reusa `Ability Spike Trap Variant`/`BreakableCrate Is Ephemeral` para Trampas al Morir/Cajas, igual que Goblin/Serpiente/Rata (ver el retoque de consistencia más arriba).

**Enganchado al sistema de 5.62/5.63:** se agregó `id: vampire` al roster de `WaveManager.Enemy Types` (apuntando a `Vampire.prefab`), y un grupo `vampire` nuevo a las 10 rondas (tanto en `SampleScene.unity` como en el default de `RoundManager.cs`) con **`Count` en 0** en todas — no cambia nada de lo que ya tenías andando (incluida tu propia tuneada de rondas 1-3 con Serpientes/Ratas activas, no se tocó). Stats ya escaladas por ronda, listas para subir el `Count` cuando quieras.

**Falta en el Editor:** nada para que compile y funcione — todo ya quedó asignado (roster + los 10 grupos). Para activarlo: mismo paso de siempre, Inspector de `RoundManager` → la ronda → grupo `vampire` → subile el `Count`. Para probar de una: dejá que te dispare desde lejos y confirmá que se queda plantado a distancia (no viene a pegarte de cerca), que no te tira a través de una pared, y que muere/suelta loot igual que cualquier otro enemigo.

## 5.67 El contador de Flechas de Hielo siempre mostraba "20" — apuntaba al mismo texto que el de Perforante

**Reportado por el usuario:** el número de flechas de hielo en el HUD siempre decía "20", sin importar cuántas tuviera de verdad.

**Causa (no era código, era un campo del Inspector mal apuntado):** `PlayerAttack.iceAmmoText` y `PlayerAttack.piercingAmmoText` estaban señalando AL MISMO objeto de texto en la escena (`fileID: 1237488944`, hijo de `piercingArrowRow`) — probablemente de cuando se armó la fila de Perforante copiando la de Hielo (o viceversa) y no se reapuntó uno de los dos campos. `UpdateAmmoUI()` escribe primero `iceAmmoText.text = ...` y ENSEGUIDA `piercingAmmoText.text = ...` — como es el mismo objeto, el segundo siempre pisaba al primero, así que ese texto terminaba mostrando siempre `Piercing Ammo`, nunca `Ice Ammo` — y como el jugador todavía no había agarrado ninguna flecha Perforante, se quedaba en el "20" que traía ese Text de fábrica (nunca se llegaba a sobreescribir con un 0 real porque JUSTO en ese momento coincidía, y aun cuando cambiara, jamás iba a reflejar el número de Hielo).

**Arreglo:** revisando la fila de Hielo en la escena (`iceArrowRow`) resultó que YA tenía su propio objeto `text` (mismo patrón que el resto de las filas: Image + Button + text) — simplemente nunca se había conectado al campo `Ice Ammo Text` del Inspector. Se repuntó `iceAmmoText` a ESE objeto (`fileID: 1951877838`), dejando `piercingAmmoText` con el suyo de siempre — no hizo falta crear ni mover nada, ambos textos ya estaban bien ubicados en sus respectivas filas.

**Falta en el Editor:** nada — el arreglo es directo sobre la referencia en la escena. Para probar: agarrá una flecha de Hielo (cofre/caja/enemigo) y confirmá que el contador de esa fila sube de verdad, y que el de Perforante ya no se ve afectado por eso.

## 5.68 El Vampiro ahora retrocede si te acercás demasiado (kiting) — antes se quedaba plantado disparando a quemarropa

**Pedido:** que el Vampiro evite el cuerpo a cuerpo de verdad — si el jugador se le pega mucho, que se aleje en vez de quedarse plantado tirando desde ahí mismo.

**`GoblinAI.cs` — nuevo campo `Retreat Distance`** (0 por defecto = comportamiento de siempre, se queda plantado; pensado solo para atacantes a distancia, no tiene sentido en un enemigo cuerpo a cuerpo): dentro del rango de ataque, si el objetivo está MÁS CERCA que `Retreat Distance`, en vez de `rb.velocity = Vector2.zero` se llama a un `Retreat()` nuevo que empuja al enemigo en línea recta alejándose del objetivo (a `Move Speed`, el mismo de siempre) — sigue mirando hacia el objetivo y disparando igual si el cooldown ya dio (kiting de verdad: dispara MIENTRAS retrocede, no se queda mudo). Sin pathfinding de por medio (mismo criterio "manual" que el resto de las trayectorias de este juego) — antes de moverse se fija si el paso hacia atrás cae en una celda caminable (`GridPathfinder.IsWalkableWorld`); si hay una pared justo detrás y no puede seguir alejándose, se queda quieto en el lugar en vez de tratar de bordear.

**`Vampire.prefab`: `Retreat Distance = 3`** (con `Attack Range = 5.5`) — le queda una "zona cómoda" entre 3 y 5.5 unidades donde se planta y dispara tranquilo; si te metés a menos de 3, empieza a alejarse mientras te sigue tirando.

**Falta en el Editor:** nada — el valor ya quedó puesto en el Prefab. Para probar: acercate mucho a un Vampiro y confirmá que empieza a alejarse (sin dejar de dispararte) en vez de quedarse quieto a tu lado; si lo arrinconás contra una pared, confirmá que se queda plantado tirando en vez de intentar cruzarla.

## 5.69 Dos bugs más encontrados jugando: la 2da flecha de Hielo "descongelaba" al enemigo para volver a congelarlo, y los enemigos nuevos se dibujaban por detrás de los escombros de Barricada

**El congelamiento se reiniciaba con cada golpe nuevo (`GoblinAI.cs`):** `ApplyFreeze(rampDuration, holdDuration)` pisaba `freezeTimer` con `rampDuration + holdDuration` cada vez que se llamaba — como `GetFreezeProgress()` calculaba cuánto llevaba congelándose RESTANDO ese mismo `freezeTimer` de su propio total (`elapsed = total - freezeTimer`), pisar `freezeTimer` de vuelta al total hacía que "elapsed" volviera a 0 de golpe — es decir, un segundo flechazo mientras el enemigo ya estaba congelado (o a mitad de la animación de congelarse) hacía que el cálculo pensara que recién estaba arrancando de nuevo, y la animación de congelamiento se reproducía desde cero. Arreglado separando "cuánto le queda de efecto en total" (`freezeTimer`, lo que SÍ debe estirarse con cada golpe nuevo) de "cuánto le falta a la rampa de congelarse" (`freezeRampRemaining`, nuevo — esto NO se toca si ya estaba afectado, sigue su curso solo). Ahora `ApplyFreeze` en un enemigo YA congelado (o congelándose) solo estira `freezeTimer` — la animación no se reinicia, si ya estaba a pleno se queda a pleno, y encima dura más.

**Los enemigos nuevos (Serpiente/Rata/Vampiro) se dibujaban por detrás de los escombros de una Barricada rota:** no era nada del Vampiro en particular — los 3 Prefabs nuevos (`Snake.prefab`/`Rat.prefab`/`Vampire.prefab`, más la Serpiente puesta a mano en la escena) habían quedado con `Sorting Order` en 0 en su `Sprite Renderer` (el valor por defecto, nunca tocado al armarlos), mientras que `Goblin.prefab` usa **4** a propósito — con los dos objetos en 0 (mismo Sorting Order que el Goblin no tiene, pero los escombros de Barricada sí), Unity desempata por otro criterio (posición/profundidad) que en este caso los dejaba atrás. Subido el `Sorting Order` de los 4 (Serpiente, Rata, Vampiro, y la Serpiente de prueba en la escena) a 4, igual que el Goblin — ya no debería importar en qué orden se pisen con props del piso.

**Falta en el Editor:** nada — los dos arreglos son directo sobre `GoblinAI.cs` y sobre el `Sorting Order` de los 4 Prefabs/instancia. Para probar: congelá a un enemigo con Hielo y volvé a pegarle con otra flecha de Hielo antes de que se le pase — confirmá que sigue congelado sin "destemplarse" a mitad de camino; y hacé que una Serpiente/Rata/Vampiro camine sobre escombros de una Barricada rota, confirmando que se dibuja POR ENCIMA, no por detrás.

## 5.70 Crash real al morir envenenado por una Serpiente + Serpiente/Rata/Vampiro sin el "-HP" flotante al golpearlos

**`NullReferenceException` en `GoblinAI.Update()` (reportado con captura de la consola):** pasaba cuando el mordisco de una Serpiente era el que remataba al jugador. La cadena completa: `Health.TakeDamage` dispara `OnDied` EN EL MOMENTO (síncrono, no al frame siguiente) → eso corre `PlayerDeathHandler.HandleDied()` → que llama a `WaveManager.RetreatAll()` → que le avisa a TODOS los enemigos activos que se retiren, **incluida la propia Serpiente que en ese instante todavía está a mitad de su propio `Update()`** → `GoblinAI.BeginRetreat()` pone `currentTarget` en null. Dos líneas más abajo, el chequeo de veneno volvía a usar `currentTarget` sin fijarse si seguía existiendo — si la mordida que mataba al jugador era justo la de una Serpiente (la única con veneno), reventaba ahí mismo. Arreglado agregando el chequeo de null que faltaba antes de tocar `currentTarget` de nuevo.

**Serpiente/Rata/Vampiro sin el "-HP" flotante al recibir daño:** mismo tipo de bug que el "Sorting Order" de 5.69 — al armar los 3 Prefabs nuevos (copiando la vieja instancia de prueba de la Serpiente en la escena) se arrastró `Damage Number Prefab` vacío en el `Hit Feedback` de los tres, cuando `Goblin.prefab` sí lo tiene asignado. Apuntados los tres (más la Serpiente de prueba en la escena) al mismo Prefab de número flotante que ya usa el Goblin.

**Falta en el Editor:** nada — los dos arreglos son directo sobre `GoblinAI.cs` y sobre `Damage Number Prefab` en los 3 Prefabs + la instancia de la escena. Para probar: dejá que una Serpiente envenenada remate al jugador (antes crasheaba, ahora no debería); y pegale a una Serpiente/Rata/Vampiro y confirmá que ahora sí aparece el "-N" flotante, igual que con un Goblin.

## 5.71 Dos tipos de Goblin más, con arte de verdad: Goblin Espada (cuerpo a cuerpo, 3x daño) y Goblin de Fuego (bolas explosivas)

**Primera vez que un enemigo nuevo usa arte YA HECHO en vez de generado por código** — `Assets/3 Dungeon Enemies/3` (Goblin Espada) y `/4` (Goblin de Fuego) son sheets de animación de verdad (Idle/Walk/Attack/Hurt/Death × 3 direcciones), la misma familia de asset de la que ya sale el Goblin original (confirmado: el sprite base de `Goblin.prefab` sale de la carpeta `/2` de esta misma colección). Solo hacían falta los cuadros de **caminar** (`D_Walk`/`S_Walk`/`U_Walk`, 6 cuadros cada uno) y **un cuadro de muerte** (`D_Death`, se usó el cuadro del medio de los 8) — `GoblinAI` nunca reproduce una animación de "Attack" propia (ni el Goblin original ni la Serpiente/Rata/Vampiro la tienen: atacar es plantarse quieto con el Walk congelado), así que no hacía falta tocar esos sheets para nada.

**Sprites cortados a mano en los `.meta`** (mismo truco que `Chest2_S.png` en 5.48, pero automatizado con un script en vez de 4 sprites a mano — acá eran 6 a 8 por sheet, x8 sheets): cada `D_Walk`/`S_Walk`/`U_Walk` (192x32px) se cortó en 6 cuadros de 32x32, cada `D_Death` (256x32px) en 8 — con `Pixels Per Unit` en 32 (no en el 100 que traía por defecto la importación) para que cada cuadro renderice a 1 unidad de mundo, igual que el resto del roster.

**`SpriteSheetAnimator.cs` (nuevo):** hermano de `ProceduralSpriteAnimator` (implementa el mismo `IEnemyAnimator`) pero en vez de GENERAR los cuadros por código, cicla sprites YA CORTADOS — 3 arrays (`Walk Down/Up/Side Frames`) más un `Death Sprite` fijo, mismo contrato de estados que toda esta familia. A diferencia de la Serpiente/Rata, acá SÍ hay un array de "Up" separado (el sheet ya lo trae, no hacía falta la simplificación de espejar "Down").

**Goblin Espada — cuerpo a cuerpo de siempre, con 3x el daño de un Goblin normal:** ningún código nuevo, es 100% un Goblin de siempre (`isRangedAttacker` destildado) con `Min/Max Attack Damage` puestos en 3x los del Goblin base de cada ronda (resto de los stats — vida, cooldown, velocidad — igual que un Goblin normal, tal como se pidió: "hará el triple de daño que uno normal", no más rápido ni más resistente).

**Goblin de Fuego — dispara bolas explosivas, mismo mecanismo que tu Flecha Explosiva:** reusa el `isRangedAttacker`/`Attack Range` grande del Vampiro (ver 5.66) para quedarse lejos, pero el proyectil ahora puede ser EXPLOSIVO — `EnemyProjectile` ganó un `ConfigureExplosion(...)` opcional: al pegarle al jugador, en vez de un golpe directo hace una explosión en área con **daño que cae con la distancia** (100% solo el golpe directo), **empujón hacia afuera** (usa la interfaz `IKnockbackable` — la misma que ya implementa `PlayerController`, así que "salgas volando" sale gratis sin tener que escribir nada nuevo del lado del jugador) y **fuego** (`BurningEffect`, ya era genérico sobre cualquier `Health`, nunca hacía falta nada nuevo para que prendiera al jugador — solo nadie se lo había pedido todavía). Mismos números que tu Flecha Explosiva (radio 2.6, empujón 14, 3 tics de fuego).

**Falta en el Editor:** nada para que compile y funcione — `Enemy Types` ya quedó con los 6 tipos asignados (`goblin`, `snake`, `rat`, `vampire`, `goblinSword`, `goblinFireball`) y los dos grupos nuevos ya están en las 10 rondas con `Count: 0` (tus rondas 1-3 ya tuneadas a mano con Serpientes/Ratas/Vampiros activos NO se tocaron). Para activarlos: mismo paso de siempre, Inspector de `RoundManager` → la ronda → el grupo → subile el `Count`. Para probar: dejá que un Goblin Espada te pegue y confirmá que el golpe duele mucho más que uno normal; y dejá que un Goblin de Fuego te acierte una bola desde lejos y confirmá que salís volando y quedás ardiendo un rato, no solo un golpe seco.

**Retoque (reportado jugando — se veían borrosos y con la barra de vida gigante):**
- **Borrosos:** los 8 sheets que corté quedaron con `Filter Mode` en "-1" (default, que en este proyecto termina siendo difuminado) en vez de "Point" — comparé contra la carpeta `/2` (de donde sale el Goblin real, misma colección) y ahí SÍ está en `Point` (0). Corregido en los 8.
- **Barra de vida gigante — primer intento (a mano) no alcanzó, arreglado de raíz en código:** el primer arreglo bajó `Health Bar Size` a la mitad SOLO en estos 2 Prefabs (para compensar su Transform en 2x) — pero el usuario reportó que seguía viéndose grande, y con razón: era un parche frágil, ajustado a mano por Prefab, fácil de volver a romper (y de hecho lo mismo iba a pasarle a cualquier enemigo futuro que también use 2x). Arreglado de raíz en `GoblinAI.EnsureHealthBar()`: ahora divide `Health Bar Size`/`Health Bar Offset` por la escala real del propio Transform (`transform.lossyScale`) ANTES de asignarlos como escala/posición LOCAL de la barra — como Unity multiplica esa escala local por la del padre para el tamaño final en pantalla, dividir antes cancela esa multiplicación, y el resultado en pantalla termina siendo SIEMPRE el mismo tamaño (0.64x0.08 de mundo) sin importar en qué escala esté el Prefab del enemigo. Se revirtieron los 2 Prefabs a los mismos valores que ya usan Serpiente/Rata/Vampiro (0.64x0.08, offset 0.4) — ya no hace falta (ni va a hacer falta a futuro) ajustar nada a mano por Prefab según su escala.

## 5.72 Centro de Energía: se repele solo de las paredes (para poder meterse entre él y la pared) + Vampiro más chico y con aleteo continuo

**Centro de Energía pegado a una pared, imposible de seguir moviendo:** el empujón (daga/golpes) ya paraba en seco al llegar a una pared (ver 5.45/5.46), pero eso significaba que, una vez bien pegado, no quedaba NINGÚN hueco libre donde el jugador pudiera pararse para seguir empujándolo desde el lado de la pared — se quedaba trabado ahí para siempre. Se agregó `EnergyCenterEffects.UpdateWallRepulsion()`, que corre TODO el tiempo (no solo durante un empujón): revisa las 4 direcciones cardinales a `Wall Repel Check Distance` (0.55) de distancia, y por cada una que caiga en pared/objeto/hueco, lo empuja de a poquito hacia el lado contrario (`Wall Repel Speed`, lento a propósito, se nota como un acomodo suave). Mismo espíritu que dos imanes con el mismo polo enfrentado — nunca queda perfectamente pegado, siempre deja un hueco angosto donde meterse.

**Vampiro: más chico + deja de congelarse en el aire al atacar.** Dos cambios en `Vampire.prefab`:
- Escala del Transform bajada a 0.7 (y el `Circle Collider 2D` de 0.18 a 0.13 a la par) — se ve notoriamente más chico que el resto del roster.
- Nuevo campo en `GoblinAI`, `Animate While Stationary` (default destildado, no afecta a nadie más) — normalmente, al plantarse a atacar, la animación se congela a mitad de ciclo (tiene sentido para un mordisco o un hachazo, un golpe puntual). Para algo que "flota" con aleteo CONTINUO como el Vampiro, congelarlo se veía como una bola quieta en el aire sin vida — con este campo tildado en su Prefab, el aleteo sigue andando aunque esté parado disparando.

**Falta en el Editor:** nada — los tres ajustes son directo sobre `EnergyCenterEffects.cs`/`GoblinAI.cs` y sobre `Vampire.prefab`. Para probar: empujá el Centro contra una pared varias veces y confirmá que ahora se queda con un huequito en vez de pegado del todo (y que podés meterte ahí a seguir empujándolo); y confirmá que el Vampiro ahora se ve más chico y sigue aleteando todo el tiempo, parado o no.

## 5.73 El aleteo del Vampiro (5.72) no alcanzaba + sus disparos no dañaban al Centro de Energía

**"Sigue sin animar el idle/disparo del Vampiro, se mira muy raro":** el aleteo de sprite agregado en 5.72 (`Animate While Stationary`) no bastaba — un ciclo de alas nada más es muy sutil para leerse como "está vivo" cuando el resto del cuerpo queda perfectamente clavado en un punto. Se agregó movimiento de POSICIÓN de verdad: nuevo `HoverInPlace()` en `GoblinAI.cs`, que solo entra en juego cuando `Animate While Stationary` está tildado (hoy nada más el Vampiro) — en vez de `rb.velocity = Vector2.zero` al plantarse a atacar (cuerpo a cuerpo o a distancia, y también plantado rompiendo una Barricada), oscila en velocidad alrededor del punto donde se plantó (el "hoverAnchor", capturado una sola vez y reseteado apenas vuelve a moverse de verdad por `MoveAlongPath`) trazando una especie de ochito/elipse — un seno vertical (`Hover Vertical Amplitude/Speed`, default 0.08/2.2) desfasado 90° de uno horizontal (`Hover Horizontal Amplitude/Speed`, default 0.05/1.5), con una fase al azar por instancia (`hoverPhase`) para que dos vampiros parados juntos no quede sincronizados como espejo. Se mueve por velocidad, no teletransportando la posición, para no perder colisiones (mismo motivo por el que el resto de `GoblinAI` ya se mueve así). Campos nuevos con default razonable — no hace falta tocar `Vampire.prefab` para que se vea el cambio, pero quedan ahí por si conviene ajustar la amplitud/velocidad a ojo más adelante.

**"Sus disparos no hacen daño a los centros":** confirmado — `EnemyProjectile.cs` (el proyectil genérico de todo enemigo con `Is Ranged Attacker`, hoy Vampiro y Goblin de Fuego) filtraba sus impactos con `if (!hit.CompareTag("Player")) continue;`, tanto en el golpe directo (`TryHitPlayer`) como en la explosión (`Explode`) — nunca iba a matchear el tag `"EnergyCenter"`, así que en la Ronda de Asalto (donde los goblins van derecho a un centro, ver 4.88) un Vampiro o Goblin de Fuego le disparaba al centro sin efecto. Se amplió el filtro a `CompareTag("Player") || CompareTag("EnergyCenter")` en los dos métodos — mismo criterio que ya usa el cuerpo a cuerpo de `GoblinAI` (que nunca filtró por tag, solo por `Health`) y que `Targetable.FindNearestEnergyCenter` ya usa para elegir el centro como blanco. El empujón de la explosión ya funcionaba sin cambios (`IKnockbackable` también lo implementa `EnergyCenterEffects`) y el fuego también (`BurningEffect` es genérico sobre cualquier `Health`) — el único problema real era el filtro de tag.

**Falta en el Editor:** nada, los dos cambios son directo en `GoblinAI.cs`/`EnemyProjectile.cs`. Para probar: dejá a un Vampiro plantado disparando y confirmá que ahora se mueve solo de a poquito en vez de quedar clavado; y en una Ronda de Asalto, confirmá que los disparos del Vampiro/Goblin de Fuego ahora sí le bajan vida al Centro de Energía.

**Bug nuevo que introdujo el aleteo de arriba: "si me acerco mucho al Vampiro se teletransporta, se vuelve loco".** Causa: `HoverInPlace()` movía por velocidad calculando `(destino - posición actual) / Time.deltaTime` para volver al "ancla" — funciona perfecto para las correcciones chiquitas del aleteo en sí, pero si la posición real se había alejado del ancla por OTRO motivo (el jugador lo golpea y dispara `ApplyKnockback`, o el propio `retreatDistance` lo hace `Retreat()` alejándose al acercarse el jugador cuerpo a cuerpo) el ancla quedaba vieja/lejana, y al retomar el aleteo la "corrección" de un solo frame era gigante — un salto instantáneo, no un deslizamiento. Se acercaba mucho el jugador → entraba y salía todo el rato de `retreatDistance`/knockback → saltos para todos lados. Dos partes al arreglo:
- **Invalidar el ancla** (`hasHoverAnchor = false`) apenas pasa algo que lo saca de encima por otro motivo — dentro de `ApplyKnockback()` y al entrar a la rama `tooClose`/`Retreat()` — así, al volver a plantarse, arranca un ancla nueva fresca en vez de intentar volver de un tirón a la vieja.
- **Tope de velocidad de corrección** (2 unidades/seg) en `HoverInPlace()` como red de seguridad — aunque quedara algún caso sin invalidar a mano, ahora la corrección más grande que puede hacer en un frame es chica, así que en el peor caso se desliza de vuelta en un ratito en vez de saltar de golpe.

**El Centro de Energía tampoco mostraba el "-HP" al recibir un golpe** (aunque sí el empujón y el flash rojo — esos venían de `HitFeedback`, que ya estaba puesto): mismo bug exacto que 5.70 (Serpiente/Rata/Vampiro) pero en `EnergyCenter.prefab` — su `Hit Feedback.Damage Number Prefab` había quedado sin asignar (`{fileID: 0}`). Apuntado ahora al mismo `DamageNumber.prefab` que usa el resto (Goblin, Serpiente, Rata, Vampiro, etc.). La escena tiene un solo Centro puesto hoy y es una instancia normal del Prefab sin override propio en ese campo, así que este único cambio en el Prefab alcanza.

## 5.74 La Flecha de Viento empujaba a los enemigos nuevos adentro/a través de las paredes

**Causa:** el empujón de la Flecha de Viento (`Arrow.ApplyWindPush`) es un único golpe de velocidad grande aplicado de un frame (`GoblinAI.ApplyKnockback` → `rb.velocity = knockbackVelocity` directo, sin chequeo de pared como el que sí tiene `Retreat()`) — para que eso no atraviese una pared, hace falta que Unity detecte la colisión a mitad del movimiento, y eso depende de `Rigidbody2D.Collision Detection`. El `Goblin.prefab` original tiene ese campo en **Continuous** (chequeo "barrido", detecta la pared aunque el salto de un frame sea grande). Los 5 enemigos nuevos (`Snake`, `Rat`, `Vampire`, `GoblinSword`, `GoblinFireball`) se armaron con el Rigidbody2D dejado en el default de Unity al crearlo, **Discrete** — con un empujón fuerte, el chequeo discreto puede "saltarse" el collider delgado de la pared en un solo paso de física y el enemigo termina del otro lado (tunneling), como si lo hubiese atravesado.

**Arreglo:** `m_CollisionDetection: 0` → `1` (Continuous) en los 5 Prefabs, para que queden igual que `Goblin.prefab` — nada más cambió (mismo `Mass`/`Drag`/`Gravity Scale`/etc., ya eran idénticos). No hace falta tocar código ni nada en el Editor. No se encontraron copias sueltas de estos enemigos pegadas directo en la escena (solo instancias del Prefab), así que este cambio alcanza para todos los que haya puestos.

## 5.75 Nivelación general: todas las fuentes de progresión del jugador bajadas un 30% (2026-09-23)

**Pedido:** "demasiado rápido me hice muy poderoso" — bajar un 30% TODAS las fuentes que alimentan esa progresión (monedas, probabilidades de drop, cantidades), no solo una cosa puntual.

**Análisis — qué cuenta como "fuente de poder" y qué no:** se identificaron dos sistemas completos de economía de loot (código + los 9 Prefabs que lo sobreescriben por instancia):
1. **Lo que sueltan los enemigos al morir** (`GoblinAI.cs`, campos por Prefab en los 6 enemigos: Goblin, Serpiente, Rata, Vampiro, Goblin Espada, Goblin de Fuego) — monedas, flechas normales, flechas especiales (Fuego/Veneno/Explosiva/Rayo/Hielo/Perforante/Viento/Vórtice, cada una con su propio multiplicador de chance), Trampas al Morir (pasiva comprable, 5 niveles) y Cajas Rompibles.
2. **Lo que sueltan Cofres/Cajas Rompibles al abrirse/romperse** (`LootDropperBase.cs`, base compartida por `Chest.prefab`, `BreakableCrate.prefab` y su variante "Is Ephemeral") — monedas (escalan con la ronda), flechas normales, una flecha especial garantizada, y una habilidad especial al azar.
3. **Cuánta munición especial da cada flecha que recogés del piso** (`ArrowPickup.cs`) — primera vez vs. repetición, y el caso aparte de Vórtice.

Se dejó **afuera** a propósito: precios de la tienda, bonos comprables (`PlayerProgress.CoinDropBonus`/`ArrowChanceBonus`/etc. — ya cuestan monedas, así que bajar el ingreso de monedas ya los frena indirectamente), stats de combate de los enemigos (dificultad, no es "cuán poderoso te volvés"), y el Estante de Libros (`abilityDropChance: 1` en la escena) — es un mueble único que SIEMPRE da una habilidad garantizada a propósito (sus campos de monedas/flechas ni siquiera están conectados a un Prefab, así que no hacen nada), no una fuente repetible que se acumule ronda a ronda.

**Aplicado ×0.7 en código (defaults de clase, para que cualquier Prefab nuevo herede ya la base nivelada) y en los 9 Prefabs que lo sobreescriben:**
- `GoblinAI.cs` + los 6 Prefabs de enemigo: `minCoinDrop`/`maxCoinDrop`, `arrowDropChance`, `minArrowDrop`/`maxArrowDrop`, `specialArrowDropChanceMultiplier`, `poisonDropChanceBonusMultiplier`, `explosiveDropChanceMultiplier`, `vortexDropChanceMultiplier`, `deathTrapDropChance` (+ las 5 del array de niveles comprados), `crateDropChance`.
- `LootDropperBase.cs` + `Chest.prefab`/`BreakableCrate.prefab`/`BreakableCrate Is Ephemeral.prefab`: `coinsBaseMin`, `coinsPerRoundMultiplier`, `minNormalArrowDrop`/`maxNormalArrowDrop`, `specialArrowChance`, `abilityDropChance`.
- `ArrowPickup.cs` + `ArrowPickup.prefab`: `specialFirstTimeAmount`, `specialRepeatAmount`, `vortexFirstTimeAmount`, `vortexRepeatAmount`.

**Nota sobre redondeo:** los campos de cantidad (`minCoinDrop`, `maxCoinDrop`, etc.) son enteros chicos (0 a 7) — al redondear ×0.7 algunos no bajan (ej. Rata ya soltaba 0-1 monedas, `1×0.7=0.7` redondea de nuevo a 1) porque ya estaban en el piso de "algo mínimo o nada". No se fuerza a 0 un valor que ya era el mínimo razonable — el recorte de esos casos puntuales queda repartido en el resto de los campos (chance de que suelte algo, por ejemplo).

**Falta en el Editor:** nada, todo directo en código + Prefabs. Para probar: jugá unas rondas y comparás el ritmo al que se junta oro/flechas/habilidades contra antes — debería sentirse notoriamente más lento en subir de poder, sin que la dificultad de los enemigos en sí haya cambiado (eso no se tocó).

## 5.76 Nivelación general, parte 2: "Daño Distancia" pegaba demasiado fuerte por nivel

**Pedido (mismo hilo que 5.75):** "el daño que sube daño distancia hay que bajarle que no sea demasiada".

**Por qué pegaba tan fuerte:** cada nivel comprado de "Daño Distancia" (`PlayerProgress.DamagePurchases`) hace DOS cosas a la vez:
1. Suma daño plano al arco normal (`Shop.damageIncrease`, tenías **3** de más por nivel puesto a mano en la escena).
2. Multiplica el daño de las **9 habilidades a distancia** que existen hoy (Boomerang, Hacha Voladora, Dagas Arrojadizas, Hueso Rebotante, Ráfaga de Huesos, Meteoros Dirigidos, Lluvia de Meteoros, Tormenta Eléctrica, Vampiro Acompañante) vía `multiplier = 1 + DamagePurchases × damagePerRangedLevelBonus` — cada habilidad trae su propio `damagePerRangedLevelBonus` (0.3 a 0.5 según la habilidad). Con eso en **0.4** (el más común), 10 niveles comprados ya te daban **5x** de daño en esas habilidades — de ahí el salto de poder tan brusco.

(La versión "Daño Cuerpo a Cuerpo"/`MeleeDamagePurchases` — Orbe Orbital y Aura de Espinas — es un botón aparte en la tienda y no se tocó, el pedido fue específicamente sobre Daño **Distancia**.)

**Arreglo — mismo criterio ×0.7 que el resto de esta nivelación:**
- `Shop.cs` (`damageIncrease`, default de clase) 1 → 0.7, y el valor real puesto en la escena 3 → **2**.
- `damagePerRangedLevelBonus` bajado ×0.7 en las 9 habilidades (código + su valor real en la escena) — quedan en 0.21 (Lluvia de Meteoros), 0.245 (Dagas Arrojadizas), 0.28 (Meteoros Dirigidos/Hacha Voladora/Ráfaga de Huesos/Hueso Rebotante/Tormenta Eléctrica/Vampiro Acompañante) y 0.35 (Boomerang). Ahora 10 niveles comprados dan ~3.8x en vez de 5x.
- Nota: el Hacha Voladora ya la tenías vos mismo bajada a mano en la escena (0.4 en vez del 0.5 de fábrica) — el ×0.7 se aplicó sobre ESE valor tuyo (0.4 → 0.28), no sobre el de fábrica, para no pisar ese ajuste tuyo.

**Falta en el Editor:** nada. Para probar: comprá varios niveles de "Daño Distancia" y compará cuánto sube el daño del arco y de alguna habilidad a distancia (ej. Boomerang) contra antes.

## 5.77 Nuevo enemigo: Tortuga con picos — chica, lenta, aguanta mucho

**Pedido:** "un tipo tortugas con spikes, haz tu el sprite sencillo con código, así chicas, lentas pero aguantarán mucho".

**Sprite 100% por código — `TurtleSpriteFactory.cs`** (nuevo, mismo mecanismo que `SnakeSpriteFactory`/`RatSpriteFactory`: rectángulos sobre `ProceduralSpriteUtils`, borde negro de 1px al final). Lienzo de 28px (entre el de la Rata -24- y la Serpiente -32-), caparazón como bloque grande, picos de verdad sobresaliendo del borde superior (más altos al medio, más bajos a los costados), un par de marcas de textura en el caparazón, cabeza chica + hocico + ojo(s), colita, y patitas asomando por debajo que se mueven de a poquito en fase opuesta entre sí (en vez de la cola que "late" de Serpiente/Rata) — un paso lento acorde a que es lenta. Registrado como `ProceduralEnemyKind.Turtle` en `ProceduralSpriteAnimator.cs` (nuevo valor de enum + caso en `GetFramesForState`), mismo patrón que los 3 tipos anteriores — nada de Animator Controller a mano.

**`Turtle.prefab` (nuevo)** — reusa `GoblinAI` directamente (ver la nota de arquitectura: "GoblinAI representa cualquier enemigo terrestre/de rango, no solo goblins"), sin ninguna clase nueva:
- **Chica:** renderiza a 0.875 unidades de mundo (Pixels Per Unit 32 sobre el lienzo de 28) — más grande que la Rata (0.75) pero claramente menor que Serpiente/Goblin (1-2), acorde a que su caparazón necesita leerse bien.
- **Lenta:** `Move Speed` 0.45 — la más lenta del roster (el resto anda entre 0.8 y 2.2).
- **Aguanta mucho:** `Max Health` 55 en el Prefab (el Goblin Espada, el más tanque hasta ahora, tiene 24) — con daño de ataque bajo (1-2, igual que un Goblin normal) y `Attack Cooldown` más lento (1s) para que sea un "muro" que aguanta y estorba, no una amenaza de daño.
- `Knockback Force` bajado a 3 (vs. 5-7 del resto) — pensado como una criatura pesada, no se la empuja tan fácil al golpearla.
- Aprendizaje de 5.74/5.70 aplicado de entrada esta vez (no como arreglo después): `Rigidbody2D.Collision Detection` en **Continuous** desde el vamos (evita el bug de las Flechas de Viento atravesando paredes) y `Hit Feedback.Damage Number Prefab` asignado desde el vamos (el "-HP" flotante funciona de una).
- Economía de loot (monedas/flechas/trampas/cajas) puesta en línea con el resto del roster post-nivelación (ver 5.75) — mismos valores que Serpiente/Vampiro, no los "de fábrica" sin nivelar.

**Registrado en `WaveManager.enemyTypes`** (id `turtle`) **y agregado a los 6 grupos existentes → 7 en las 10 rondas** de `RoundManager.rounds[]` (código) y `SampleScene.unity` (la escena real) — mismo criterio que al sumar Goblin Espada/de Fuego: `count: 0` en todas por default (no aparece hasta que vos la actives a mano por ronda), con `stats` por ronda escaladas a partir del Goblin de esa ronda (vida ×2.5, daño igual, cooldown ×1.3, velocidad ×0.35 — bien tanque y bien lenta en cualquier ronda).

**Falta en el Editor:** nada — Prefab, sprite y las 10 rondas ya están armados. Para probar: subile el `count` de `turtle` a alguna ronda desde el Inspector (`RoundManager` en la escena) y confirmá que aparece una tortuga chica con picos, que se mueve lento, que cuesta bastante bajarle toda la vida, y que muestra el "-HP" al golpearla.

## 5.78 Sistema de "avanzar de nivel": Grietas rompibles + último intento de defensa + jefe final + llave + puerta

**De dónde sale esto:** se le pidió a un agente con personalidad de Level Designer (ver `.claude/agents/level-designer.md`) que puliera la idea del desarrollador — pasó de "comprar la salida" a "jefe en la ronda 10 suelta la llave" a "romper los puntos de spawn, uno de ellos guardado por un jefe, y el jefe suelta la llave". El agente encontró dos cosas del código real antes de proponer nada: (1) la ronda 10 ya NO es un tope — `RoundManager` loopea infinito reusando la config de la ronda más difícil; (2) "comprar la salida" ya estaba medio construido en `Shop.cs` (`nextLevelCosts`/`BuyNextLevel`, un stub que solo recargaba la escena) — se retiró para no dejar dos salidas compitiendo. El pedido final del desarrollador agregó una vuelta de tuerca: cada Grieta, al romperse, suelta como "último intento de defensa" un enemigo agrandado — no solo el jefe final.

**`SpawnPointObjective.cs` (nuevo) — los `spawnPoints` de `WaveManager` dejaron de ser `Transform` invisibles.** Ahora son Grietas físicas y rompibles (heredan de `BreakableLootObjectBase`, misma base que `BreakableCrate`: vida propia, sprite según daño, partículas al romperse, recuerdan si ya se rompieron incluso con R). Dos comportamientos propios:
- **`Is Reinforced`** — mientras esté tildado, la Grieta es indestructible (`Health.IsInvulnerable`) para que `WaveManager` nunca se quede sin ninguna de donde elegir. `LevelExitController` se la saca apenas muere el jefe final.
- **"Último intento de defensa"** — al romperse (`DropLoot`), además de un puñado de monedas (nada de flechas/habilidades — no debe competir con matar goblins de verdad como mejor fuente de loot), suelta UN enemigo reforzado parado en su lugar vía `GoblinAI.ApplyLastStandBuff(healthMult, damageMult, sizeMult)` (nuevo en `GoblinAI.cs`) — MULTIPLICA lo que ese Prefab ya traía (no lo reemplaza como `ApplyStatOverride`) y agranda `transform.localScale` de verdad (sprite/collider/barra de vida ya escalan solos gracias al fix de 5.7x). Hoy probando con **Goblin Espada × 2 de tamaño, × 3 de daño, × 2 de vida** en las 2 Grietas puestas en la escena — son campos del Inspector, se pueden variar por Grieta.
- **Grieta negra tipo portal, con partículas** (pedido explícito) — `RiftSpriteFactory.cs` (nuevo): un vacío negro irregular (6 "picos", no un círculo prolijo) con aro violeta brillante y chispas adentro, que se ve más chico y apagado en cada estado de daño (3 sprites, el mismo mecanismo `damageStateSprites` de `BreakableCrate`). La Reforzada tiene un aro dorado extra de advertencia por fuera del violeta. Partículas violeta ambiente todo el tiempo (`ArrowFx.Burst`, no solo al romperse), no genéricas del sistema de partículas marrón de `BreakableLootObjectBase` — se le pisó el color.
- A diferencia de una Caja, la Grieta rota NO desaparece — queda como cicatriz permanente (último sprite de daño) en vez de con `Destroy`, así `WaveManager` nunca se queda con un hueco `null` en el array a mitad de partida.

**`WaveManager.cs`** — `spawnPoints` pasó de `Transform[]` a `SpawnPointObjective[]`; `SpawnOne` ahora elige al azar solo entre las que sigan vivas (`IsAlive`) — el número total de enemigos por ronda no cambia en absoluto (eso sigue siendo 100% `RoundConfig`), lo que cambia es de cuántas entradas salen: menos Grietas vivas = los mismos enemigos concentrados en menos frentes.

**`RoundManager.cs`** — nuevo `PauseRounds()`/`ResumeRounds()` (`RoundsPaused`), chequeado justo antes de arrancar la ronda siguiente en `HandleWaveCleared` — NO corta la oleada en curso (se sentiría injusto), solo evita que arranque una ronda nueva una vez que la actual termine sola. Así la pelea de jefe no tiene una oleada normal amenazando al Centro de Energía a espaldas del jugador.

**`LevelExitController.cs` (nuevo, ya puesto en la escena)** — orquesta todo: escucha cuándo mueren las Grietas NO reforzadas; apenas solo queda viva la Reforzada Y ya se llegó a la última ronda diseñada a mano (`CurrentRound >= TotalRounds`), banner de aviso (reusa `AbilityUnlockBanner`, mismo que "¡RONDA DE ASALTO!"), pausa las rondas, y spawnea al jefe — mismo mecanismo `ApplyLastStandBuff` que las Grietas, con multiplicadores más grandes (hoy × 6 vida, × 4 daño, × 2.5 tamaño, también Goblin Espada). Al morir el jefe: la Grieta Reforzada se libera, las rondas se reanudan, y aparece la Llave del Jefe en su lugar.

**`BossKeyPickup.cs`/`.prefab` (nuevo)** — pickup normal (mismo imán de siempre), sprite de llave dorada generado por código. Marca `PlayerProgress.HasBossKey` (nuevo, sobrevive a R, se borra con "Empezar de Nuevo").

**`LevelExitDoor.cs`/`.prefab` (nuevo, reemplaza el stub de Shop.cs)** — mismo patrón de interacción que un Cofre (rango + tecla E + texto flotante) pero sin costo: la única condición es `PlayerProgress.HasBossKey`. Sin la llave, el prompt AVISA qué falta en vez de no responder ("Necesitás la Llave del Jefe") — nunca un "no pasa nada" mudo. Sprite de arco de piedra generado por código, que cambia a dorado/brillante apenas tenés la llave. Campo `Next Scene Name`: vacío = recarga la escena actual (mismo comportamiento placeholder que tenía el viejo botón), así se puede probar el flujo completo de punta a punta antes de tener un segundo nivel armado de verdad.

**`Shop.cs` — se retiró el viejo stub "Avanzar de Nivel"** (`nextLevelCosts`, `nextLevelCostText`, `nextLevelLevelText`, `CurrentNextLevelCost`, `BuyNextLevel()`, y el campo `PlayerProgress.LevelPurchases` que solo usaba eso) — quedaba compitiendo con la puerta nueva. El `Text` que mostraba el nivel comprado (antes referenciado por `nextLevelLevelText`) sigue existiendo en el Canvas, ahora sin usar — libre para repurpuesarlo como el readout de solo-lectura que sugirió el Level Designer ("Grietas rotas X/Y" + "Llave: Sí/No"), ver Falta en el Editor.

**Falta en el Editor (esto sí necesita tu ojo, no lo puedo armar a ciegas sin ver el mapa):**
1. **Las 2 Grietas ya existen** en los puntos de spawn de siempre (`SpawnPoint1` = rompible normal, `SpawnPoint2` = Reforzada) — no hace falta crear nada para probar el loop básico. Si querés más de 2 (el Level Designer recomendaba 4-6 para que la narrowing se sienta), duplicá cualquiera de los dos GameObjects `SpawnPoint1`/`SpawnPoint2` en la escena, reubicalo, y agregalo al array `Rifts` de `LevelExitController` (además de a `Spawn Points` de `WaveManager`).
2. **`Boss Spawn Point`** (campo del `LevelExitController`, hoy vacío): sin asignar, el jefe aparece encima de la Grieta Reforzada — funciona para probar, pero si querés la "cámara sellada aparte" que proponía el Level Designer, armá esa sala y poné un Transform vacío ahí.
3. **`LevelExitDoor.prefab`** todavía no está puesto en ningún lado del mapa — arrastralo a la sala donde quieras que quede la salida (después de la cámara del jefe, idealmente) y ajustá su posición/collider al corredor real.
4. **Opcional — texto flotante de la puerta:** `LevelExitDoor.promptLabel` quedó sin asignar (necesita un `TextMesh` como el de `Chest`, no armé uno a ciegas por el riesgo de la fuente/material) — copiale el hijo de texto de `Chest.prefab` si querés el mismo prompt flotante que los cofres.
5. **Opcional — panel de la Tienda:** el botón viejo "AVANZAR"/"SIGUIENTE NIVEL" (si existía como tal en el Canvas) y el `Text` huérfano mencionado arriba quedan para que los repurpuses vos a mano como el readout de progreso.

Para probar de punta a punta: llegá a la ronda 10 (o usá el checkpoint), rompé la Grieta normal (spawnea un Goblin Espada grandote — bajale la vida), seguí jugando hasta que se cumpla la condición, confirmá el banner + que deja de spawnear oleadas nuevas, matá al jefe (otro Goblin Espada, bastante más grande), confirmá que aparece la llave, agarrala, y probá la puerta una vez la pongas en el mapa.

## 5.79 La puerta, parte 2: un candado por Grieta en vez de una sola llave global

**Pedido:** "si hay 3 grietas, que en la puerta aparezcan en el hud encima de la puerta el símbolo de 3 candados de diferente color... y cada jefe al matarlo soltará una llave que abrirá un candado". Esto simplifica y reemplaza el diseño de 5.78 (un solo "jefe final" aparte, guardado por una Grieta Reforzada) — ahora CADA Grieta es dueña de su propio candado, y su propio "último intento de defensa" (el enemigo agrandado que ya soltaba, sin cambios ahí) pasa a ser, en los hechos, el jefe de ESE candado.

**Se sacó por completo el concepto de "Grieta Reforzada"** (`isReinforced`/`reinforcedSprite`/`ClearReinforced` de `SpawnPointObjective`, y todo lo que `LevelExitController` hacía para spawnear un jefe aparte) — ya no hace falta garantizar que quede siempre una Grieta viva: con el nuevo diseño, romper la ÚLTIMA Grieta (y agarrar su llave) es justamente la condición de victoria, no un problema a evitar. `LevelExitController` quedó reducido a una sola cosa: escuchar cuándo se rompieron TODAS las Grietas y ahí sí pausar el loop de rondas (`RoundManager.PauseRounds`) — sin esto, con cero puntos de spawn vivos cada ronda se "limpiaría" sola casi al instante y el loop giraría en vacío sin parar.

**`SpawnPointObjective.cs`** — nuevo campo `Lock Color` (un color distinto por Grieta, puesto a mano en el Inspector — hoy rojo para `SpawnPoint1`, azul para `SpawnPoint2`) y `IsUnlocked` (arranca en `false`, lo pone en `true` `LockKeyPickup.Collect()`). El "último intento de defensa" (el enemigo agrandado) ahora, al morir, suelta una `LockKeyPickup` — la llave de ESA Grieta en particular, no una llave global.

**`LockKeyPickup.cs`/`.prefab` (nuevo, reemplaza a `BossKeyPickup`)** — pickup normal (mismo imán de siempre) que sabe a qué Grieta pertenece (`Setup(rift)`, llamado por la Grieta al instanciarla) — al recogerla, tiñe su propio sprite del `Lock Color` de esa Grieta y marca solo SU candado como abierto. Sprite de llave simple generado por código, en blanco puro — el tinte real lo pone `SpriteRenderer.color` según la Grieta, así no hace falta generar un sprite por color.

**`PadlockSpriteFactory.cs` (nuevo)** — candado cerrado (gancho completo, colores oscurecidos) y candado abierto (gancho colgando de un solo lado, colores a todo brillo) generados por código, coloreados como parámetro (no hay nada fijo para cachear como con los enemigos — cada Grieta pide su propio par).

**`LevelExitDoor.cs`** — ya no depende de `PlayerProgress.HasBossKey` (se sacó ese campo de `PlayerProgress.cs`, era una sola llave global que ya no existe). Ahora tiene su propio array `Rifts` (mismo que `WaveManager`/`LevelExitController`) y arma solo, por código, una fila de íconos de candado (uno por Grieta, posicionados arriba de la puerta, separados por `Lock Icon Spacing`) que se refrescan automáticamente cuando cambia el estado de alguno. La puerta en sí se ilumina de dorado recién cuando TODOS los candados están abiertos, y el prompt dice cuántos faltan ("Faltan 2 candados") en vez de un mensaje fijo.

**Nota de alcance:** `IsUnlocked` es un bool de runtime nomás, no persiste todavía con la tecla R (a diferencia de si la Grieta ya se rompió, que sí persiste vía `CrateProgress`) — si en algún momento importa que sobreviva a un reinicio de escena, hay que sumarle un ID propio y guardarlo parecido a como ya se guarda "ya se rompió". Se dejó afuera por ahora porque esto sigue siendo una primera pasada en vivo, no algo cerca de estar listo para jugarse de punta a punta.

**Falta en el Editor:** lo mismo que en 5.78 (la puerta todavía no está puesta en el mapa, el prompt flotante no tiene `TextMesh` asignado) — sumale ahora: cuando pongas `LevelExitDoor.prefab` en el mapa, asignale el array `Rifts` (las mismas 2 Grietas, o las que termines teniendo).

## 5.80 Tortuga que no aparecía (bug recurrente) + Grietas con electricidad y barra de vida grande

**"La tortuga no aparece" + warning en consola ("WaveManager: no encontré ningún Enemy Type con Id...")** — es el MISMO bug de la sección 5.77/turno anterior: la referencia al Prefab de la Tortuga en `WaveManager.enemyTypes` había vuelto a quedar vacía (`fileID: 0`). Ya la reapliqué, pero como es la SEGUNDA vez que se cae sola, el arreglo por archivo de texto no está quedando firme — el motivo más probable es que Unity haya seguido con la escena vieja cargada en memoria (con la referencia rota) y la haya vuelto a guardar encima de mi arreglo anterior, tal como avisé la vez pasada. **Esta vez, para que quede firme de una vez por todas:** además de mi arreglo, lo más seguro es que yo o vos asignemos el Prefab a mano desde el Inspector de Unity (`WaveManager` → `Enemy Types` → la fila `turtle` → arrastrar `Assets/prefabs/enemies/Turtle.prefab` al campo `Prefab`) y guardar (Ctrl+S) — así quien "gana" es la referencia que arma el propio Editor, no dos ediciones de texto peleándose por quién se guarda último.

**Grietas con partículas de electricidad ("como el corazón")** — pedido explícito de replicar el efecto del Centro de Energía (`EnergyCenterEffects`). En vez de duplicar toda la lógica, `SpawnPointObjective.cs` reusa DIRECTAMENTE los dos componentes internos que ya tiene `EnergyCenterEffects.cs` para esto (`OutwardSpark` y `FadingLineRenderer` — son `internal`, así que cualquier script del proyecto los puede usar sin tocar ese archivo): chispas que salen disparadas desde el borde de la Grieta hacia afuera + rayos quebrados cortos de `LineRenderer`, mismo celeste eléctrico (`Electric Color`) que usa el corazón. La única diferencia real es de dónde sale el radio: el corazón lo calcula del tamaño real de su sprite (`HeartSpriteFactory.DomainScale` × escala visual), acá es un número fijo (`Electric Radius`) porque la Grieta no tiene ese mismo sistema de sprite con dominio conocido. Se apaga solo (deja de spawnear tanto esto como las partículas violeta de antes) apenas la Grieta se rompe — una cicatriz no debería seguir chispeando.

**Barra de vida grande arriba de cada Grieta** — no tenía ninguna (a diferencia de los enemigos, que la traen sola vía `GoblinAI.EnsureHealthBar`). Se agregó el mismo mecanismo EXACTO (mismo componente compartido `WorldHealthBar`, misma matemática robusta dividiendo por `transform.lossyScale` para que el tamaño final en pantalla no dependa de la escala real del objeto) pero duplicado dentro de `SpawnPointObjective.cs` en vez de compartido (no hereda de `GoblinAI`). A propósito bastante más ancha que la de un enemigo (`Health Bar Size` 1×0.16 contra 0.64×0.08) — se pidió "de buen tamaño" y una Grieta es un objetivo que en general se mira más de cerca y más rato que un enemigo de paso. Se oculta sola en cuanto la Grieta se rompe (no tiene sentido seguir mostrando una barra vacía sobre una cicatriz permanente).

**Bug de paso, encontrado al tocar esto — `IsAlive` podía mentir después de un R:** `Health.Awake()` siempre arranca con `currentHealth = maxHealth` (vida llena), así que una Grieta que ya se había roto en una partida anterior (recordado por `CrateProgress`, ver `HandleAlreadyBroken`) volvía a tener `CurrentHealth > 0` al recargar la escena con la tecla R — sin este arreglo, `WaveManager` la hubiera podido volver a elegir como punto de spawn después de un R, aunque visualmente ya estuviera mostrada como rota. Se agregó un flag `startedBroken` (se prende en `HandleAlreadyBroken`) y `IsAlive` ahora chequea los dos.

**Falta en el Editor:** el arreglo de la Tortuga (ver arriba, asignar el Prefab a mano y guardar). El resto (electricidad + barra de vida) es 100% código, no necesita nada nuevo en el Editor — se ve solo apenas entrás a Play.

## 5.81 Centro de Energía "trabado" contra una pared cuando un goblin le pega ahí

**Pedido:** "cuando un enemigo golpea un centro de energía hacía la pared, se traba por algunos segundos, como que quiere atravesar la pared... un efecto tipo imán que repela las paredes con una buena distancia, para que no alcance a pegarse a la pared".

**Causa:** el "imán" de repulsión de pared que ya existía (`EnergyCenterEffects.UpdateWallRepulsion`, ver 5.72) revisaba pared a una distancia muy corta (`Wall Repel Check Distance` 0.55) y se alejaba bastante lento (`Wall Repel Speed` 0.6, "a propósito lento" — pensado para el empujón puntual de la daga del jugador, no para esto). Contra un goblin pegándole repetido al Centro empujándolo hacia la misma pared (cada golpe es un empujón instantáneo, no algo gradual), esa combinación perdía la carrera: el golpe lo acercaba más rápido de lo que el acomodo lo alejaba, así que quedaba pegado a la pared, con el golpe siguiente empujándolo otra vez contra ella — ahí se veía como "trabado, queriendo atravesarla" mientras el goblin lo siguiera golpeando.

**Arreglo:** subí los dos números — `Wall Repel Check Distance` 0.55 → 1.1 (empieza a alejarse bastante antes de que un golpe lo alcance a pegar de verdad) y `Wall Repel Speed` 0.6 → 2.5 (ahora sí le gana en velocidad a un empujón instantáneo repetido, no es el acomodo lento de antes). Nada más cambió — mismo mecanismo de 4 direcciones cardinales, mismo criterio de "nunca perfectamente pegado, siempre un hueco". No hay ninguna instancia en la escena ni en `EnergyCenter.prefab` con estos dos campos sobreescritos, así que el cambio de default en el código ya alcanza solo.

**Falta en el Editor:** nada. Para probar: dejá que un grupo de goblins arrincone al Centro contra una pared y le peguen seguido — ya no debería quedarse pegado ni verse trabado, tiene que mantener siempre un huequito visible.

## 5.82 Retirada al morir el jugador: rompían Barricadas sin necesidad y se quedaban pegados a la Grieta sin entrar

**Pedido:** al morir el jugador, los enemigos activos se retiran hacia su punto de spawn (ver `WaveManager.RetreatAll`/`GoblinAI.BeginRetreat`) — dos problemas reportados: (1) si una Barricada les tapaba el camino de vuelta, no la rompían, se quedaban atorados sin más; (2) al llegar cerca de la Grieta, se quedaban dando vueltas al lado en vez de entrar y desaparecer. Se pidieron 3 prioridades para lo primero (nunca romper de entrada) y que la Grieta "se los trague" para lo segundo.

**Causa de lo primero:** `UpdateRetreat()` (antes de este cambio) le pedía a `GridPathfinder.FindPath` una ruta directa a `spawnPoint`, sin ningún trato especial para Barricadas — a diferencia de `RecomputePathTowards` (la persecución normal), que SÍ tiene toda la lógica de "rodear si el desvío no sale caro, si no plantarse a romper". Como una Barricada por default SÍ bloquea el pathfinding (`BarricadeGrid.IsBlocked`), si tapaba la única salida de vuelta `FindPath` devolvía `null` y el enemigo se quedaba quieto para siempre — ni rodeaba (no tenía esa lógica) ni rompía (tampoco).

**Causa de lo segundo:** `UpdateRetreat()`, al llegar cerca de `spawnPoint`, simplemente hacía `rb.velocity = Vector2.zero` — se plantaba ahí y no pasaba nada más. Nunca se destruía ni desaparecía.

**Arreglo — `GoblinAI.cs`, `UpdateRetreat()` reescrito + `RecomputeRetreatPath()` (nuevo):**
1. **Prioridad 1 — rodear:** mismo criterio que la persecución normal (`Barricade Detour Cost Multiplier`) pero apuntando a `spawnPoint` en vez del objetivo real — si el desvío para esquivar la Barricada no sale demasiado caro, lo toma.
2. **Prioridad 2 — otra Grieta:** si la propia sale sellada o el desvío es carísimo, prueba lo mismo hacia cualquier OTRA Grieta que siga viva (`WaveManager.GetAliveSpawnPositions()`, nuevo método público) — la primera que dé una ruta razonable, la usa.
3. **Prioridad 3 — recién ahí romper:** solo si NINGUNA Grieta (ni la propia ni ninguna otra) tiene una ruta razonable, se planta a romper la Barricada que tapaba la primera que probó — mismo mecanismo de ataque que ya usa la persecución normal (mismo daño, mismo `Barricade Attack Range`), solo que corriendo dentro de `UpdateRetreat()` en vez del `Update()` de siempre (durante la retirada nunca se llega a ese otro bloque). Sobre el comentario de "ilusoriamente" del pedido: confirmado que las Barricadas NO tienen memoria de "ya se rompió" entre partidas como sí tienen Cofres/Cajas/Grietas (`CrateProgress`) — así que romper una durante un game over no deja nada permanente, se resetea solo con cualquier recarga de nivel.

**Arreglo — la Grieta "se lo traga":** al llegar a destino (la propia Grieta o la que haya elegido en el camino), `EnterSpawnPoint()` (nuevo) tira un estallido de partículas violeta en el lugar y llama `KillWithReducedLoot(0f, "Grieta", silent: true)` — el mismo mecanismo que ya usa el Vórtice para los goblins que absorbe: sin loot, sin animación de muerte, desaparece al instante en vez de quedarse ahí "tocando timbre".

**Falta en el Editor:** nada, 100% código. Para probar: colocá una Barricada tapando el único camino de vuelta de algún enemigo, morí a propósito, y confirmá que el enemigo NO se queda atorado — rodea si puede, si no busca otra Grieta, y si de plano no hay otra salida recién ahí rompe la Barricada; y en cualquier caso, confirmá que al llegar a la Grieta desaparece con un estallido violeta en vez de quedarse dando vueltas al lado.

## 5.83 La traba de 10-15 segundos era al morir el jugador/explotar el centro, no la pared

**Aclaración del usuario:** después de probar el arreglo de 5.81 (el imán de pared), la traba real seguía pasando — y resultó ser otra cosa: "el error al trabarse es cuando destruyen al centro, como que al explotar se traba por varios segundos, 10-15, trabado en la animación del centro explotando y el jugador muriendo".

**Causa real — un pico de cálculo, no la explosión en sí:** al morir el centro, el jugador muere también (regla de siempre), y eso dispara `WaveManager.RetreatAll()` → `GoblinAI.BeginRetreat()` de **todos** los enemigos activos, en el mismo frame. Cada uno, apenas le toca su primer `Update()`, calcula su ruta de vuelta de verdad (`RecomputeRetreatPath`, ver 5.82) — en una ronda grande (30+ enemigos, algo común llegando a la ronda 10 en adelante) eso son decenas de búsquedas de pathfinding A* — más todavía si hay Barricadas de por medio, ahí cada una puede pagar hasta 2 búsquedas por Grieta candidata (ver la lógica de 3 prioridades) — apiladas TODAS en el mismo frame. Eso es lo que se sentía como el juego "trabado" 10-15 segundos: no es la animación de la explosión (esa es liviana, nomás partículas), es el hilo principal ocupado resolviendo cientos de búsquedas de golpe.

**Arreglo — escalonar cuándo arranca cada uno:** `GoblinAI.BeginRetreat()` ahora le asigna a cada goblin un retraso al azar (`Retreat Start Delay Max`, default 0.6s) antes de que recién ahí calcule su ruta real — durante ese retrasito se queda quieto nomás (imperceptible, el jugador está viendo la pantalla de game over en ese momento, no mirando de cerca a los goblins). Con eso, en vez de todas las búsquedas cayendo en el mismo frame, quedan reparticas a lo largo de hasta poco más de medio segundo — con 30 enemigos eso es menos de una búsqueda por frame en vez de 30 de golpe.

**Falta en el Editor:** nada, el campo nuevo (`Retreat Start Delay Max`) ya tiene un default razonable en todos los enemigos existentes (0.6s) sin tocar ningún Prefab. Para probar: dejate morir con una ronda bien cargada de enemigos activos (ronda 8-10 en adelante) y confirmá que la pantalla de game over/explosión del centro ya no se siente trabada.

## 5.84 La traba de 5.83 seguía pasando (peor incluso) — el algoritmo de pathfinding en sí era el cuello de botella

**Aviso del usuario:** el escalonado de 5.83 no alcanzó — "se sigue trabajando exagerado el explotar el centro, se pone a menos de 1fps como por 20 segundos". Escalonar CUÁNDO arranca cada goblin no alcanzaba si el trabajo TOTAL seguía siendo demasiado — hacía falta bajar el costo real, no solo repartir el momento.

**La causa de fondo — `GridPathfinder.FindPath` (A*) usaba una lista común en vez de una cola de prioridad:** cada paso del algoritmo necesita sacar "la celda más barata pendiente" — con una `List<Vector2Int>` recorrida entera cada vez (`GetLowestFCost`) más otro recorrido entero para chequear si una celda ya estaba pendiente (`open.Contains`), una búsqueda que se queda sin salida real (exactamente lo que pasa cuando varios enemigos se retiran a la vez con Barricadas de por medio, ver 5.82) paga hasta `MaxSearchCells` (4000) al cuadrado en el peor caso — del orden de 16 millones de comparaciones POR búsqueda agotada. Con 30+ enemigos retirándose juntos y cada uno pagando varias de esas búsquedas (la lógica de 3 prioridades de 5.82 prueba hasta 2 Grietas × 2 tipos de camino cada una), el escalonado de 5.83 repartía CUÁNDO empezaba cada uno, pero la CANTIDAD total de trabajo pendiente seguía siendo enorme — con un trabajo total tan grande, igual se sentía como una traba larga aunque no cayera literalmente todo en el mismo frame.

**Arreglo — dos partes, la primera es la de fondo:**
1. **`GridPathfinder.cs` reescrito con un heap binario (cola de prioridad) propio** (`MinHeap`, nuevo, adentro del mismo archivo) en vez de la lista — "cuál es la celda más barata" y "agregar una celda pendiente" pasan de O(n) a O(log n) cada uno. Mismo algoritmo A* exactamente, mismo resultado para cualquier búsqueda — nomás la estructura de datos interna cambia, así que no debería notarse ninguna diferencia de comportamiento, solo de velocidad (una búsqueda agotada que antes costaba ~16 millones de comparaciones ahora cuesta un puñado de miles). Esto no es solo para la retirada — ayuda a CUALQUIER pathfinding del juego, así que de paso debería sentirse mejor en general con rondas grandes.
2. **Tope duro de cuántos goblins pueden calcular su ruta de retirada por frame** (`GoblinAI.RetreatPathBudgetPerFrame`, 4 en total, no por instancia) — el escalonado al azar de 5.83 quedaba en pie como primera capa (reparte CUÁNDO arranca cada uno), pero ahora hay una segunda capa que GARANTIZA que nunca se calculen más de 4 rutas de golpe en un mismo frame sin importar cuántos enemigos se estén retirando a la vez — el que no consigue turno reintenta al frame siguiente, formando una cola en vez de acumularse.

**Falta en el Editor:** nada, es 100% código y el tope nuevo es una constante interna (no un campo de Prefab). Para probar: lo mismo que 5.83 pero prestando atención a que ahora si de verdad se sienta fluido, no solo "menos trabado" — dejate morir con una ronda bien cargada (8-10+) y con Barricadas puestas de por medio.

## 5.85 La traba de 5.84 SEGUÍA pasando (esta vez ni con el centro — matando al jugador directo) — no era el pathfinding, era la física

**Aviso del usuario:** "sigue pasando y ahora me mataron al player, no al centro de energía, así que creo que en otra cosa va a estar el error" — pista clave: la traba correlaciona con MORIR en general (dispara `WaveManager.RetreatAll` en los dos casos, centro o daño directo), no con la explosión del centro puntualmente. Con dos arreglos de pathfinding ya puestos (5.83/5.84) y sin ningún cambio percibido, tocaba dejar de asumir que era pathfinding y revisar todo lo demás que pasa al morir (`PlayerDeathHandler.cs`, `RunStats.cs`, `GameOverStats.cs`, `EnergyCenterGuard.cs`) antes de tocar nada más.

**La causa real — física, no cálculo de rutas:** cuando el jugador muere, TODOS los enemigos activos se retiran hacia la(s) misma(s) 1-2 Grietas — y sus `CircleCollider2D` son SÓLIDOS (`Is Trigger` apagado), así que a medida que docenas convergen apretados en el mismo puntito, Unity tiene que resolver físicamente el contacto entre cada par de cuerpos superpuestos, TODOS los pasos de física, mientras dure el amontonamiento (varios segundos, porque van entrando de a uno a la Grieta) — un caso clásico de "sopa de física" con muchos `Rigidbody2D` dinámicos apilados en el mismo lugar. Esto no tiene NADA que ver con el pathfinding (por eso 5.83/5.84 no cambiaron nada) y tampoco depende de que sea el centro o daño directo lo que mate al jugador (los dos disparan el mismo `RetreatAll`).

**De paso se encontraron dos cosas más revisando todo el flujo de la muerte:**
- Un `Debug.Log` de diagnóstico (`[DIAGNOSTICO] GameOverStats.RefreshLive()...`) que había quedado olvidado en `GameOverStats.cs` — no alcanza para 10-20 segundos de traba por sí solo (se dispara una sola vez al abrir el menú, no en un loop), pero no tenía por qué seguir ahí. Retirado.
- Los enemigos ya venían chocando entre ellos más de lo necesario en general (no solo en la retirada) — la separación por steering (`ApplySeparation`) ya se encarga de que no se apilen exactamente encima uno del otro, así que la colisión física sólida entre ellos era pura redundancia cara.

**Arreglo:**
1. **Los 6 enemigos nuevos (Serpiente/Rata/Vampiro/Goblin Espada/Goblin de Fuego/Tortuga) pasaron a la capa "Goblin" (9)** — igual que el Goblin original, que YA estaba ahí (venían en "Default"/0 desde que se crearon, una inconsistencia notada de pasada en 5.74 pero no corregida hasta ahora).
2. **`GoblinAI.Awake()` llama `Physics2D.IgnoreLayerCollision(9, 9, true)`** — los enemigos dejan de colisionar FÍSICAMENTE entre ellos (capa 9 contra sí misma nomás), pero siguen chocando normal contra el jugador y las paredes (esas están en otras capas, sin tocar). Se llama en cada `Awake` sin guardia a propósito (es barato e idempotente) para no depender de si Unity conserva esta configuración entre recargas de escena.

**Falta en el Editor:** nada, 100% código/Prefabs. Para probar: la misma prueba de siempre (morir con una ronda bien cargada) — esta vez sí debería sentirse fluido de verdad, sin importar cuántos enemigos converjan al mismo punto.

## 5.86 Pedido aparte: el efecto de electricidad del Centro de Energía, más sutil (como el de las Grietas)

**Pedido:** "me gusta más el efecto de electricidad que tienen las grietas, quiero que ese mismo efecto lo clones en los centros de energía. Es más sutil el de las grietas, como que no se mira tan exagerado".

Comparando ambos: el tamaño/duración/grosor de cada chispa y rayo YA eran iguales entre las Grietas y el Centro (los copié tal cual al armar el efecto de las Grietas, ver 5.80) — la diferencia real estaba en la FRECUENCIA: el Centro disparaba chispas cada 0.04s ×5 por tanda (~125/seg) y rayos cada 0.07s ×2 (~28/seg), contra 0.12s ×2 (~17/seg) y 0.3s ×1 (~3/seg) de la Grieta — mucho más espaciado, por eso se siente más sutil.

**Arreglo:** en `EnergyCenterEffects.cs`, `Spark Interval` 0.04 → 0.12, `Sparks Per Tick` 5 → 2, `Bolt Interval` 0.07 → 0.3, `Bolts Per Tick` 2 → 1 — misma cadencia que las Grietas exactamente. Nada más cambió (tamaño, color, grosor, quiebre de los rayos siguen iguales). Sin overrides por instancia ni en el Prefab ni en la escena, así que el nuevo default alcanza solo.

**Falta en el Editor:** nada. Para probar: mirá el Centro de Energía un rato y compará contra una Grieta — deberían sentirse con la misma calma ahora.

## 5.87 La puerta: candados vacíos (0 en vez de 2) + pisaba el sprite que el usuario había puesto a mano

**Pedido:** "siguen sin funcionar las tortugas, ni la puerta para salir del nivel, me cambió el sprite y además no puso los 3 candados arriba para abrirla".

Dos bugs reales, ambos en `LevelExitDoor`, nada que ver entre sí:

1. **Candados:** el array `rifts` de `LevelExitDoor` (el que arma un candado por Grieta) había quedado **vacío en la instancia de la escena** — el Prefab lo trae vacío por diseño (se llena a mano por instancia, igual que `LevelExitController.rifts`/`WaveManager.spawnPoints`), pero nunca se hizo el paso de asignarlo en el `LevelExitDoor` puntual de esta escena. Con 0 Grietas asignadas, `BuildLockIcons()` arma 0 íconos — de ahí "no puso los candados". (De paso: hoy hay 2 Grietas en la escena, no 3 — el "3" del pedido original era solo un ejemplo.)
2. **Sprite:** `RefreshDoorSprite()` pisaba el `spriteRenderer.sprite` con el arco de piedra generado por código **siempre**, sin mirar si ya había un sprite puesto a mano en el Inspector — a pesar de que el propio comentario del script decía "vacío = generado por código". El usuario sí tenía un sprite propio asignado ahí, y por eso se veía "cambiado" cada vez que arrancaba el juego.

**Arreglo:**
- `LevelExitDoor.cs`: nuevo campo `hasCustomSprite`, calculado en `Awake()` ANTES de que `RefreshDoorSprite()` corra (`spriteRenderer.sprite != null` al arrancar) — `RefreshDoorSprite()` ahora solo pisa el sprite si `!hasCustomSprite`. Si el usuario deja el slot vacío, sigue generándose el arco por código como siempre (dorado/oscuro según estado).
- `SampleScene.unity`: agregado el override que faltaba en la `PrefabInstance` de `LevelExitDoor` — `rifts.Array.size: 2` + `rifts.Array.data[0]`/`[1]` apuntando a las mismas dos Grietas (`fileID 8810000000000004`/`8811000000000004`) que ya usan `LevelExitController` y `WaveManager`.

**Tortuga:** revisé de nuevo TODO lo que la involucra — la referencia en `WaveManager.enemyTypes` (fileID/guid), la estructura completa del Prefab (Health, GoblinAI, Rigidbody2D en capa 9, `ProceduralSpriteAnimator` con `kind: Turtle` bien puesto), y la entrada de oleada (`count: 1`) — todo está correcto y consistente con los demás enemigos que sí andan. No encontré ningún bug de datos ni de código esta vez. Si sigue sin aparecer después de este arreglo, el siguiente paso no es que yo seguir adivinando arreglos de texto — es confirmar en el Editor mismo: (a) cerrar Unity del todo y volver a abrirlo (no alcanza con parar el Play) para asegurar que relea estos archivos, (b) mirar la consola por cualquier error en rojo al abrir el proyecto, y (c) si el slot de Prefab de `turtle` en `WaveManager` se ve vacío en el Inspector a pesar de este arreglo, arrastrar `Assets/prefabs/enemies/Turtle.prefab` ahí a mano una vez y guardar — el override de texto ya se rompió solo 3 veces seguidas, así que un arrastre manual en el Editor es la forma más confiable de que quede pegado.

**Falta en el Editor:** nada para los candados/sprite (los dos quedaron resueltos en archivo). Para la tortuga: seguir los 3 pasos de arriba si el problema persiste después de reabrir Unity.

## 5.88 Rodear Trampas de Pinchos debía ser solo de la Serpiente, no de todos los enemigos nuevos

**Pedido:** "que todos los nuevos enemigos se quedaron con el algoritmo de sacarle la vuelta a las trampas, eso solo debe pasarle a las serpientes, los demás tipos de enemigos está bien que pasen por encima de spikes".

**Causa:** el castigo de costo por pisar una celda con Pinchos (`HazardStepPenalty` en `GridPathfinder.FindPath`) se sumaba SIEMPRE, para cualquiera que pidiera un camino — no era una decisión por tipo de enemigo, estaba metido en el propio algoritmo de forma incondicional. Como ahora todos los enemigos (Goblin, Serpiente, Rata, Vampiro, Goblin Espada, Goblin de Fuego, Tortuga) comparten el mismo `GoblinAI`/`GridPathfinder`, lo que se pensó en su momento solo para la Serpiente (ver 5.55/5.56) terminó aplicándose a todos sin querer.

**Arreglo:**
- `GridPathfinder.cs`: `FindPath` ahora recibe un parámetro `avoidHazards` (default `false`) — el costo extra por Pinchos solo se suma `if (avoidHazards && HazardGrid.IsHazardous(neighbor))`. Los 6 call sites de `FindPath` en `GoblinAI.cs` (camino directo, camino ideal/real de Barricadas, y los 3 equivalentes de la retirada) ahora pasan el nuevo campo `avoidsSpikeTraps` de la instancia.
- `GoblinAI.cs`: nuevo `[SerializeField] private bool avoidsSpikeTraps = false`, con tooltip aclarando que es solo para la Serpiente.
- `Snake.prefab`: único Prefab con `avoidsSpikeTraps: 1`. El resto (Goblin, Rata, Vampiro, Goblin Espada, Goblin de Fuego, Tortuga) no necesitó tocarse — al ser un campo nuevo, Unity lo completa solo con el default de la clase (`false`) en cualquier Prefab que no lo tenga explícito.

**Falta en el Editor:** nada — es puro default de C#, no requiere tocar ningún Prefab a mano salvo el de la Serpiente (ya hecho en archivo).

## 5.89 El spawn no debe nacer enemigos encima de una pared

**Pedido:** captura mostrando una Grieta pegada al borde de una pared — "hay que cuidar que el spawn no spawnee enemigos sobre paredes".

**Causa:** `WaveManager.SpawnOne()` instanciaba siempre exactamente en `point.transform.position` (la posición de la Grieta), sin ningún chequeo — si la Grieta queda pegada o ligeramente encimada a una pared/objeto (como en la captura), cualquier enemigo que salga de ahí nace adentro de esa pared.

**Arreglo:** en `WaveManager.cs`, antes de instanciar, se chequea `GridPathfinder.IsWalkableWorld` sobre la posición de spawn — si cae en una celda no caminable (pared, objeto sólido, Barricada), se corrige con `GridPathfinder.FindNearestWalkable` (mismo mecanismo que ya usa `GoblinAI` para rescatar a un enemigo que un Vórtice dejó fuera del piso jugable) para nacer en la celda caminable más cercana en vez de encima. Los 3 Tilemaps de referencia (`Tilemap`, `Objects`, `Tilemap - Holes`) se resuelven por nombre una sola vez, igual que hace `GoblinAI`. La posición que se guarda como "spawn point propio" del enemigo (para la retirada) sigue siendo la de la Grieta tal cual, sin corregir — eso no cambió.

**Falta en el Editor:** nada, es puro código — corrige cualquier Grieta mal ubicada automáticamente en tiempo de juego, sin tener que reposicionar nada a mano.

## 5. Decisiones de diseño ya tomadas, pendientes de aplicar (anotado 2026-09-24)

- **Ataque del mago:** apunta al mouse. ✅ ya es así — `PlayerAttack.GetAimDirection()` ya apunta al mouse (con `Vector2.down` como fallback si el mouse cae justo encima del jugador). No hace falta ningún cambio.
- **Trampas nuevas (ver backlog ítem 13 más abajo):** solo en puntos predefinidos por el nivel (no en cualquier tile libre), y esos puntos alineados a la cuadrícula igual que la Trampa de Pinchos actual (que ya usa `GridPathfinder.SnapToCellCenter`). **No aplica todavía** — item 13 sigue sin implementarse (ni el tipo de trampa nuevo, ni cómo se consiguen las cargas), esto solo fija UNA de sus reglas para cuando se retome.
- **Progresión entre corridas:** debe guardarse a disco, por NIVEL (cada nivel guarda su propio progreso). **No aplica todavía, a propósito** — el usuario aclaró que por ahora solo existe el Nivel 1 y no quiere definir ni tocar esto hasta que haya más de un nivel.
- **Camino de los goblins hacia los centros:** varios accesos/carriles (no uno solo). Decisión de diseño de nivel — se aplica al armar el layout de cada nivel a mano (ver nota de 2026-09-10: los mapas se diseñan enteros a mano, no por código), no requiere cambios de código ahora.
- **Aspecto de los 7 centros de energía:** SÍ son distintos entre sí — cada uno viene con una habilidad especial propia por default, pero el desbloqueo es progresivo por nivel: Nivel 1 desbloquea 1 centro, Nivel 2 desbloquea 2, ..., hasta los 7 en el Nivel 7. Sin implementar — depende de que exista más de un nivel y de definir qué habilidad especial trae cada uno de los 7 (falta esa lista).
- **Posición de los centros:** se van agregando en zonas específicas del mapa (definidas por nivel, a mano), y TODOS son movibles — por el jugador empujándolos, o al recibir daño. La parte de "movible al recibir daño/empujable" ya existe hoy para el centro del Nivel 1 (ver 5.44/5.72/5.81 más abajo); lo que falta es solo la parte de nivel-design (definir la zona de cada centro nuevo a medida que se agreguen más niveles).

## 6. Backlog de próximas features (anotado 2026-08-29, sin implementar todavía)

1. ~~**Pantalla de Game Over** — que muestre por qué moriste~~ — ✅ **hecho** (ver 4.52) — confirmado en la escena: `GameOverPanel` existe y está conectado en `Shop` (`Game Over Panel`/`Game Over Stats` ya no están vacíos).
2. ~~**Mejorar la tienda** — árbol/mapa de habilidades conectado~~ — se descartó esa idea por algo más simple: cada mejora con un **nivel numerado con tope** ("3/5"), ver 4.33/4.34 más arriba (en progreso — el sistema de niveles ya está en código, falta pulir el estilo visual de los botones).
3. ~~**El centro de energía podrá spawnear en cualquier parte del mapa**~~ — **descartado (2026-09-10)**: en vez de posiciones aleatorias, los mapas van a estar diseñados a mano por completo (cada nivel es un diseño propio, y la posición del centro es parte de ese diseño) — no hace falta que el centro sepa ubicarse solo.
4. ~~**Si matan al centro de energía, el jugador muere también** + "buen feeling" en las barras de HP~~ — **hecho**, ver 4.31 más abajo.
5. ~~**Comprar más capacidad de flechas**~~ — **hecho**, ver 4.30 más abajo.
6. ~~**Otros tipos de flecha**~~ — **código listo**, ver 4.54 y 4.55 más arriba (en progreso — falta armar el selector en el HUD y los cofres en el Editor). Se agregó también una tercera, **explosiva** (daño en área), no estaba en la lista original. Cambio de plan sobre la marcha: no se compran en la tienda, se desbloquean abriendo cofres (ver 4.55) — de paso esto dio pie a un sistema de cofres interactivos reusable para más recompensas a futuro.
7. **Comprar y mejorar habilidades especiales:**
   - ~~Cada ataque tiene X% de probabilidad de congelar al goblin~~ — ✅ **hecho** (habilidad "Golpe Congelante", pasiva con 5 niveles).
   - ~~Cada ataque puede soltar un rayo que salta y golpea a varios goblins~~ — **hecho**, se convirtió en la flecha de Rayo (ver 4.59, 4.65), no una probabilidad sobre el ataque normal sino un 4to tipo de flecha con su propia munición.
   - ~~Cada goblin muerto tiene probabilidad de soltar spikes al piso alrededor de donde murió~~ — **descartado (2026-09-24)**: ya es exactamente lo que hace la habilidad Trampas al Morir (ver 5.28), no hace falta una segunda versión de lo mismo.
8. **Otros tipos de skins de personaje** con ataques a distancia y cuerpo a cuerpo distintos (por ejemplo, un mago) — el usuario aclaró que esto se agrega **al final**, después de todo lo demás.
9. ~~**Pedir un préstamo de monedas.**~~ — **descartado (2026-09-10)**. Ya no se va a implementar.
10. **Habilidades pasivas y armas nuevas, obtenibles en los cofres** (anotado 2026-09-03):
    - **La idea central, aclarada:** una habilidad pasiva, una vez desbloqueada, queda **activa para siempre, sola** — el jugador no tiene que apretar nada ni cambiar de arma para usarla, y se puede combinar con lo que ya tenga equipado (ej. arco + daga automática andando los dos a la vez). El objetivo es que el juego se pueda sentir caótico (muchos enemigos, rondas difíciles) sin que eso signifique más botones que apretar — las pasivas asisten solas, la comodidad del jugador es la prioridad.
    - **Daga automática** — ✅ **implementada** (ver 4.69).
    - **Boomerang mágico** — ✅ **implementada** (ver 4.71).
    - **Ampliación (anotado 2026-09-04):** además de pasivas, ahora el sistema también admite habilidades **activas** (el jugador las dispara a mano con una tecla, con cooldown pero usos infinitos) — mismo mecanismo de desbloqueo por cofre, el enum pasó a llamarse `SpecialAbilityType`. La primera es:
    - **Lluvia de Meteoros** (activa) — ✅ **implementada** (ver 4.74).
    - **Meteoros Dirigidos** (pasiva) — ✅ **implementada** (ver 4.76).
    - **Hacha Voladora** (pasiva) — ✅ **implementada** (ver 4.78) — cambio sobre la idea original: en vez de una sola hacha hacia el lado que mira el jugador, se lanzan **dos a la vez, una a cada lado**.
    - **Dagas Arrojadizas** (pasiva) — ✅ **implementada** (ver 4.80). Con esta se completan las 3 ideas nuevas anotadas.
    - **Disparo Triple** (pasiva, no estaba en la lista original) — ✅ **implementada** (ver 4.81).
    - **Crossbow Automático** — ✅ **implementada** (ver 4.82) — se desbloquea por cofre, igual que las demás (se dudó y se decidió así). No queda ninguna habilidad de cofre pendiente por ahora.
    - Cada habilidad se programa distinto (cada una con sus propios tiempos/rangos/mecánica), pero las pasivas comparten el mismo principio de siempre (**automáticas, indefinidas, sin gestión manual**) y las activas comparten el suyo (**tecla propia + cooldown + usos infinitos**).
11. ~~**Tienda separada del menú, con pausa**~~ — **código listo** (ver 4.96) — falta la reorganización real del Canvas en el Editor (mover botones de un panel al otro, ver el detalle en 4.96).
12. ~~**Arma de invocación — Vampiro acompañante**~~ — ✅ **implementada** (ver 4.94) — se desbloquea por cofre, igual que las demás.
13. ~~**Trampas colocables por el jugador**~~ — ✅ **ya está** (2026-09-25): el usuario aclaró que esto ya es exactamente la Trampa de Pinchos comprable en la Tienda (ver 5.53) — el jugador la compra y la planta donde quiera, con la cuadrícula/alineación resuelta. No hace falta un sistema nuevo aparte.
14. ~~**Flecha Perforante**~~ — ✅ **implementada** (ver 4.90).
15. ~~**Flecha de Viento**~~ — ✅ **implementada** (ver 4.91).
16. ~~**Habilidad especial: Aura de Espinas**~~ — ✅ **implementada** (ver 4.92).
17. ~~**Habilidad especial: Orbe Orbital, 2 orbes**~~ — ✅ **implementada** (ver 4.93).
18. **Tienda propia para el Centro de Energía** (anotado 2026-09-10) — ✅ **hecha la base** (`EnergyCenterShop.cs`): un botón que abre una tienda distinta a la del jugador, caminando cerca y con E. Se compran con la misma moneda de siempre, cada una un pago único (sin niveles), y también pueden salir por sorteo de cofres/cajas/estantes igual que las del jugador. Habilidades ya implementadas ahí:
    - ✅ Daga Automática del Centro (`EnergyCenterAutoDagger.cs`) — cono de 45° apuntando al más cercano, golpea a todos los que entren, rango empieza chico y crece con "Distancia Daga".
    - ✅ Vampiro Guardia (`EnergyCenterVampireGuard.cs`) — dispara al más cercano, solo si entra en su propio radio.
    - ✅ Barrera de Espinas (`EnergyCenterThornsBarrier.cs`) — refleja daño a quien golpee al centro cuerpo a cuerpo.
    - ✅ Golpe Congelante Propio (`EnergyCenterFreezeBurst.cs`) — al recibir un golpe, congela en área grande a su alrededor (cooldown = rampa + tiempo congelado + 10s).
    - ✅ Contragolpe Eléctrico (`EnergyCenterElectricBurst.cs`) — al recibir un golpe, daño en área con electricidad (cooldown fijo de 10s).
    - ~~Torreta de Defensa~~ — **descartada como ítem aparte (2026-09-25)**: el usuario aclaró que Vampiro Guardia ya cumple ese rol (dispara sola a distancia a los goblins que se acerquen al centro).
    - **Ideas de defensa que quedan SIN implementar:**
      - Escudo regenerable — absorbe daño antes de que le toque a la vida real del centro, se recarga solo con el tiempo.
      - Campo de ralentización — un aura fija que enlentece a cualquier goblin que entre, sin dañarlo.
      - Trampas automáticas — el centro suelta una Trampa de Pinchos cerca suyo cada cierto tiempo si hay enemigos acercándose (preventiva, no al morir).
      - Regeneración pasiva de vida — el centro recupera una cantidad chica de vida por segundo mientras no lo golpeen.
    - Y las que se vayan agregando después — la lista queda abierta a propósito.
19. ~~**Ronda de Asalto**~~ — ✅ **implementada** (ver 4.88, corregida en el mismo apartado para que nunca toque en la primera ronda de un intento).
20. **Las habilidades especiales dejan de escalar solas con las mejoras generales del jugador — ahora también se les compran mejoras propias** (anotado 2026-09-10): hoy CADA habilidad (Boomerang, Hacha, Dagas, Meteoros, Meteoros Dirigidos, Ventisca, etc.) escala su daño con `PlayerProgress.DamagePurchases` ("Daño Distancia") y su cooldown con `PlayerProgress.ChargeSpeedPurchases` ("Carga Flecha") automáticamente, gratis, sin comprar nada aparte — fue el patrón usado en TODAS las habilidades implementadas hasta ahora. El pedido nuevo es que esto deje de ser automático: cada habilidad (o al menos su daño/cooldown) necesitaría su propia mejora comprable en la tienda, separada de las stats generales del jugador. **Esto es un cambio de diseño grande, no chico** — afecta a las 15 habilidades ya implementadas, no solo a las nuevas: hay que decidir si las stats generales (Daño Distancia/Carga Flecha) dejan de tocarlas por completo, o si siguen dando un bonus menor y la compra nueva es lo que las lleva más alto. **Primer caso real (2026-09-10):** la Tormenta Eléctrica (ver 4.89) ya se hizo así desde cero — su cantidad de rayos tiene su propia mejora dedicada en la tienda en vez de depender de una stat general (el daño/cooldown de esa sí siguen escalando con las stats generales, sin cambios). El Orbe Orbital (ver 4.93) también quedó preparado para esto (array de orbes, fácil de sumarle una compra después). Sigue sin decidirse si se retrofitea a las 14 habilidades restantes o se deja como está.
21. ~~**Objetos destructibles en el mapa**~~ — ✅ **implementado** (ver 5.11, `BreakableCrate.cs`).
22. **Contador de tiempo + ranking por nivel** (anotado 2026-09-26, para trabajar después): el objetivo del nivel pasa a ser también terminarlo (llegar a la puerta) en el menor tiempo posible — cada nivel tendría su propio "ranking" global con los mejores tiempos. Sin definir todavía: si esto reemplaza o convive con el loop de rondas infinito actual, dónde se muestra el cronómetro en el HUD, y cómo/dónde se guarda el ranking (¿local nomás, o necesita un backend/servicio online para que sea "global" de verdad entre jugadores distintos?).

## 4.69 Primera habilidad pasiva: Daga Automática

**La habilidad (`PlayerMelee.cs`):** una vez que `PlayerProgress.AutoDaggerUnlocked` es `true`, el jugador ataca cuerpo a cuerpo **solo**, sin apretar clic derecho — cada vez que el cooldown de la daga esté listo, si hay algún goblin vivo dentro de `Attack Range`, le pega automáticamente (apuntando derecho a él, no al mouse). Convive sin problema con el ataque manual: si apretás clic derecho vos mismo, ese toma prioridad ese frame; si no, el automático se encarga solo. Funciona en paralelo con cualquier arma que tengas equipada (arco normal, fuego, veneno, etc.) — son sistemas totalmente independientes.

**El item que la desbloquea:**
- **`PassiveAbilityType.cs`** (nuevo enum) — pensado para poder sumar `Boomerang`/`Crossbow` ahí mismo el día que se implementen, sin tener que rehacer nada de este sistema.
- **`AbilityPickup.cs`** (nuevo, mismo patrón que `ArrowPickup`) — un item que dropean los cofres; **agarrarlo del piso es lo que desbloquea la habilidad** (no el cofre directamente), con un mensaje flotante "¡Daga Automática desbloqueada!" la primera vez (reusa el mismo `DamageNumber` que ya usan las flechas especiales). Si ya la tenías y agarrás otra copia, no pasa nada (es permanente, no se "mejora" con copias, por ahora).
- **`Chest.cs`**: nuevo `Ability Pickup Prefab` + `Ability Drop Chance` (30% por defecto) — un cofre puede soltar, además de todo lo demás, una habilidad pasiva al azar (por ahora la única que existe es la daga, pero está armado para elegir entre varias el día que haya más). Aparece también en el resumen flotante del cofre ("+Daga Automática").
- `PlayerProgress.AutoDaggerUnlocked` sigue el mismo esquema de siempre (persiste con R, se borra con "Empezar de Nuevo").

**Sobre el ícono:** busqué en `Assets/Big_icons_for_Shop/Down_cell.png` (donde salieron los íconos de las flechas) pero no hay ningún ícono de daga/cuchillo limpio ahí — esa hoja trae herramientas (pico, martillo, mortero), no armas cuerpo a cuerpo. Mejor reusar el mismo ícono de daga que ya tenés puesto en "Daño Daga" de la tienda (`Icon_07` o `Icon_30` de `Assets/4 GUI/3 Icons/`) para el item del cofre — ya es literalmente una daga, no hace falta inventar uno nuevo.

**Falta en el Editor — armar el Prefab `AbilityPickup` (mismo patrón que `ArrowPickup`/`CoinPickup`):**
1. Duplicá `Assets/prefabs/ArrowPickup.prefab` (Ctrl+D en el Project) y renombralo a `AbilityPickup`.
2. Abrilo, sacale el componente **Arrow Pickup** (el script viejo) y agregale **Ability Pickup** en su lugar.
3. Cambiale el sprite (`Sprite Renderer`) a un ícono de daga — por ejemplo `Icon_07` de `4 GUI/3 Icons/` (el mismo que ya usás en la tienda).
4. En el campo **Unlock Message Prefab**, arrastrá `Assets/prefabs/DamageNumber.prefab` (el mismo que ya usan las flechas especiales para el mensaje de desbloqueo).
5. Guardalo, y en el `Chest` (el Prefab, o cada cofre que tengas puesto), arrastrá este nuevo Prefab al campo **Ability Pickup Prefab**.
6. Probá: abrí cofres hasta que te toque la daga (30% de probabilidad cada vez), agarrala del piso, y confirmá que el mensaje aparece y que a partir de ahí tu personaje ataca solo cuerpo a cuerpo cuando hay un goblin cerca — sin que hagas clic derecho.

## 6.1 Estilo único de carteles, avisos y alertas en pantalla (+ cómo se escriben los textos del juego)

Acordado 2026-10-09. **Todo texto que el jugador lea en pantalla usa este mismo estilo y este mismo tono.** El código vive en `ScreenBannerFactory.cs` — nadie arma un cartel a mano, se pide desde ahí.

### El cartel (diseño)

- Panel **oscuro casi opaco** (`0.04, 0.04, 0.07` al 88%), **centrado y pegado al borde de arriba** de la pantalla. Se autoajusta al texto (`ContentSizeFitter`), nunca tiene tamaño fijo.
- **Dos renglones:**
  - **TITULAR** en MAYÚSCULAS, **dorado** (`1, 0.86, 0.35`) y en **negrita** — dice QUÉ pasa, en 3 o 4 palabras.
  - **Subtítulo** chico, gris claro (`0.88, 0.9, 0.95`), normal — dice qué significa o qué hacer. Es opcional.
- **Franjas de acento rojas** (`0.85, 0.2, 0.18`) arriba y abajo del panel, al ancho completo.
- **Entra con un rebote corto** (ease-out-back, ~0.26s, arranca al 80% del tamaño): un cartel que aparece así se nota con el rabillo del ojo, uno que aparece sin más no.
- Se dibuja siempre como **último hijo del Canvas** (`SetAsLastSibling`): hay UI que se arma más tarde por código (barra de compra rápida, tira de habilidades, paneles de Tienda) y, al ser hermana más nueva, taparía el cartel.
- Todos los tiempos van en **`Time.unscaledDeltaTime`**: si el aviso cae justo cuando algo pausa el juego, el cartel tiene que cumplir su tiempo igual y no quedarse congelado para siempre.

### Dos tamaños, ninguno intermedio

| Tamaño | Titular / Subtítulo | Para qué | Quién lo usa |
|---|---|---|---|
| **Story** | 32 / 17 | El cartel ACOMPAÑA algo que el jugador está mirando. No es la estrella. | Presentación del nivel (`LevelIntroSequence`) |
| **Alert** | 60 / 23 | El cartel ES la noticia: algo que no se puede pasar por alto peleando. Suma latido en las franjas rojas y más tiempo en pantalla. | Ronda de Asalto (`AbilityUnlockBanner.ShowAlert`) |

Los avisos comunes (desbloqueaste una habilidad, subió un nivel de mejora) van en un intermedio que ya está puesto en la escena (42 / 18) y se quedan más abajo (`y = -120`) para no pelear con el lugar de las alertas. **Titular largo = tamaño Story o aviso normal, nunca Alert** (a 60px un titular largo se sale de la pantalla).

### Cómo se escriben los textos

- **Español neutro de México.** NO voseo ni formas rioplatenses: "destruye", no "destruí"; "trae", no "traé"; "sigue", no "seguí"; "acércate", no "acercate"; "tú/te", no "vos/te" argentino.
- **Nada literal de manual.** El juego es un **guerrero mago arquero** que sube una **torre de 7 pisos** limpiando enemigos y jefes piso por piso; arriba hay una **princesa secuestrada por demonios** y un **dragón** que hay que vencer para salvarla. Los textos tienen que sonar a eso, aunque la historia todavía no esté metida en el juego.
- Vocabulario acordado: **grietas** (no "portales"), **sellos** (los candados de la puerta de salida), **la horda** (los enemigos de una ronda), **subir / el camino hacia arriba** (pasar de nivel), **piso de la torre** (nivel).
- El titular da el golpe, el subtítulo da la información útil. La info de gameplay no se sacrifica por el tono: "Los jefes de las grietas guardan sus llaves" dice de dónde salen las llaves Y suena al juego.

---

## 7. Lore: la historia principal (lluvia de ideas, anotado 2026-10-10)

Esta sección existe para ir armando la historia del juego. Todavía NO está metida
en el juego — lo que hay acá es el material del que salen los textos (ver 6.1) y
el porqué de las mecánicas. Se va a ir llenando.

### El esqueleto que ya está acordado

> **DEROGADO — ver 7.4.** Este era el primer esqueleto y quedó dado vuelta: ahora
> se DESCIENDE, la princesa está en el fondo (con su gato) y no hay dragón. Se
> deja escrito porque explica por qué varias cosas del juego se llamaron como se
> llaman.

Un **guerrero mago arquero** sube una **torre de 7 pisos**. Cada piso hay que
limpiarlo entero: matar la horda y destruir las **grietas**. Hasta arriba hay una
**princesa secuestrada por demonios** y un **dragón** que hay que vencer para
salvarla.

### Qué son las grietas (y por qué ahora se defienden)

Las grietas no son puertas: son **heridas** en la torre por donde el otro lado
mete su gente. No se "abren", **supuran**. Eso explica tres cosas que el juego ya
hace y que hasta ahora eran solo mecánica suelta:

- **Por qué tienen tanta vida.** No estás rompiendo una puerta, estás cerrando una
  herida de un edificio que está vivo y no se quiere dejar curar.
- **Por qué escupen un jefe al romperlas.** Es el último intento de defensa de la
  herida: lo que estaba del otro lado sale a tapar el agujero con su cuerpo.
- **Por qué escupen un gatito enjaulado** (ver `TrappedCat`). Los demonios se
  traen prisioneros del otro lado. Que salga uno junto con el jefe no es
  casualidad: era carga, y la herida la vomita toda junta.

A partir de ahora las grietas además **contraatacan** cuando sienten que las están
cerrando (ver `RiftAttackController`). El tono de esos ataques es el de algo
que entra en pánico: no pelea con técnica, **tira el clima encima**. Nieve, fuego,
piedras del cielo. Es una herida gritando.

### Los gatitos

Son **prisioneros** que los demonios se trajeron del otro lado, enjaulados en gris
—el único color muerto de todo el juego—. Liberarlos no da un bonus porque sí: el
gato **te agradece**, y lo que te presta es literalmente suerte. Por eso los
poderes que te da son caóticos y no un buff ordenado: no es un sistema, es un
animal contento repartiendo lo que tiene. Cuando se va, revienta de felicidad en
monedas y se sube al cielo.

El gato libre no camina: **flota girando como una moneda** y va y viene a toda
velocidad, frenando de golpe para brincar en el lugar. Eso tampoco es decoración
—es lo que cuenta que acaba de salir de una jaula—. Un gato que se desplazara
prolijo y parejo estaría contando otra cosa.

**Y encima pelea.** Si las Grietas se defienden mientras el gato está suelto, a
cada nube de tormenta que tira su primer ataque el gato le contesta con un rayo
de alto voltaje que la deja paralizada, la infla de estática y la **revienta en
energía** (ver `CatCounterStrike`). La lectura importa: el gato NO apaga el
ataque de la Grieta, lo **convierte en premio**. Y deja pasar el primer golpe a
propósito —si bajara las nubes al aparecer, el jugador no vería nunca de qué se
salvó, y se leería como que las nubes están rotas en vez de como que alguien lo
está defendiendo—.

Lo que esto hace con el ritmo del juego: tener un gato suelto te vuelve el mejor
momento posible para ir a romper una Grieta, y eso le da al rescate un **para
qué** táctico además del bonus. Antes era un premio que te tocaba; ahora es una
ventana que podés elegir aprovechar.

### Hilos sueltos para desarrollar

- ¿Quién enjauló a los gatos? ¿Son mascotas de la princesa? ¿Mensajeros?
- ¿El dragón de arriba es carcelero o también prisionero?
- Los 7 pisos como 7 etapas de algo (¿sellos? ¿los mismos sellos de la puerta?).
- El Centro de Energía: qué es y por qué hay que defenderlo (ver también la idea
  en cola de que cada nivel "libere" un Centro nuevo detrás de la puerta).

---

## 7.1 Ataques de las Grietas (anotado 2026-10-10)

Cuatro ataques pensados, **los cuatro implementados**.

### La Grieta no se puede tocar (anotado 2026-10-12)

Acercarse a menos de **1.5 recuadros** del centro de una Grieta viva **mata**
(ver `RiftShock`). Funciona como una cerca eléctrica: te fulmina con un rayo, te
saca volando unos 5 recuadros dando tumbos hacia donde estabas, y el cuerpo
queda tirado en el piso.

Esto cambia de verdad cómo se pelea contra una Grieta. Antes era un saco de
boxeo: te parabas al lado y la golpeabas. Ahora el portal tiene un espacio
propio que no se puede pisar, así que la pelea pasa a ser **a distancia y
alrededor** mientras los goblins te empujan hacia adentro. El peligro no es la
Grieta: son los enemigos usando a la Grieta.

**Consecuencia de balance a tener en el radar:** el alcance de la daga es 1.1 en
la escena, o sea MENOS que el radio de la cerca, así que hoy la Grieta ya no se
puede golpear cuerpo a cuerpo salvo comprando mejoras de alcance. Pasa a ser un
objetivo de ataques a distancia. Si se quiere que el cuerpo a cuerpo siga siendo
viable, el número a bajar es `shockRadius` en la Grieta (no está en la escena
todavía, así que vale el default del código).

**La muerte no abre el Game Over de una.** El golpe saca exactamente la vida que
tenía el jugador (el número flotante dice lo que tenía, y se lee como "me vació
de un saque"), pero la pantalla recién sale **un segundo después** de que el
cuerpo terminó de caer — si no, taparía justo la única parte que vale la pena
mirar. `PlayerDeathHandler` reconoce esta muerte por su nombre de origen y se va
por una rama propia, el mismo truco que ya usaba la caída en un hueco.

### Reglas comunes a todos

- Son ataques **raros y caros**. Las grietas tienen muchísima vida, así que un
  ataque tiene que sentirse como un evento, no como una respuesta automática a
  cada flecha.
- **El cooldown es la duración del ataque.** Nunca se encima uno con otro: el
  siguiente recién puede empezar cuando el anterior terminó del todo (en la
  nieve, "terminó" significa que se derritió hasta el último parche).
- **Modo de pruebas actual:** `RiftAttackController.testingMode = true` hace que
  CUALQUIER golpe dispare un ataque, para poder probarlos sin pelear media
  ronda. El modo definitivo ya está escrito y se prende destildándolo: ataca solo
  por debajo del 70% de vida, con cooldown de 18-34 s y 35% de probabilidad por
  golpe.
- El sorteo del ataque sale solo de los valores del enum `RiftAttackType`: sumar
  uno nuevo lo mete automáticamente en la ruleta.
- Las dos tormentas de nubes (Nieve y Fuego) comparten la MISMA nube
  (`AngryCloud` vía la interfaz `IStormCloudOwner`): la nube se ocupa de volar,
  derivar y elegir cuándo y dónde soltar algo, y cada tormenta se ocupa de QUÉ
  suelta. La de fuego solo la tiñe de brasa — no hay dos nubes casi iguales.
- **Las nubes tienen un punto débil: el gatito rescatado.** Si hay un gato suelto
  (ver la sección 7, "Los gatitos"), cada nube que tira su primer ataque se come
  un rayo del gato y revienta en energía. Esto vale para las dos tormentas de
  nubes y para ninguno de los otros dos ataques: la Lluvia de Meteoritos y la
  Avalancha no tienen nubes que suban y bombardeen, así que no hay nada ahí que
  el gato pueda "mirar como amenaza". Si algún día se quiere que el gato también
  les conteste a esos dos, hay que inventarle a cada uno su propio momento de
  exposición — no alcanza con enganchar el mismo aviso.

### 1. Tormenta de Nieve — IMPLEMENTADO

Nubes con cara de enojada (rojas de la bronca) salen **de a una** del portal, suben
al **borde de arriba de lo que ve la cámara** y ahí se quedan derivando de lado a
lado mientras bombardean bolas de nieve. Las nubes se enganchan a la **cámara, no
al mapa**: si el jugador camina, la tormenta lo persigue.

Cada bola cae hasta una **altura al azar de la vista** (no hasta el piso), así el
campo se llena parejo de arriba a abajo. Una bola por recuadro.

La nieve tiene **tres estados** —sólida, derritiéndose, semi-líquida— y **los tres
resbalan**: el cambio es para que se vea que la tormenta se va, no para que el
piso deje de ser traicionero de a poco.

**El número primario.** Al arrancar, la tormenta sortea UNA duración y todas las
bolas de esa tormenta se derriten alrededor de ese número, ±10 s. Es lo que hace
que el campo se derrita más o menos junto pero nunca parejo. Si cada parche
sorteara su vida de cero, la nieve se iría como una cortina uniforme; si todas
duraran lo mismo, desaparecería de golpe como un interruptor.

**El objetivo del ataque no es el daño, es el control:** sobre nieve el jugador
patina y le cuesta frenar o doblar, lo que lo empuja lejos de la grieta, lo puede
mandar a un pozo, y vuelve la pelea contra el jefe mucho más incómoda. Los goblins
también se frenan sobre la nieve.

Decisión tomada: **la nieve no tapa pozos**. Esconder un agujero bajo la nieve no
es dificultad, es una trampa injusta — la gracia es que resbales HACIA el pozo
viéndolo venir.

### 2. Tormenta de Fuego — IMPLEMENTADO

Misma estructura que la nieve (nubes al borde de la vista bombardeando) pero con
llamas, y **cubriendo bastante menos superficie**. Las llamas quedan en el piso
y **dañan a TODO lo que pase por encima**, enemigos incluidos.

La diferencia de propósito es la que manda todos los números:

- La **nieve** llena la pantalla porque su ataque es el **control**: cuanta más
  superficie cubra, más patina el jugador. Nunca hace daño.
- El **fuego** cubre mucho menos a propósito: sí hace daño, así que si llenara
  la vista dejaría de ser esquivable y pasaría a ser un impuesto por estar cerca
  de la grieta. **La nieve se sufre, el fuego se rodea.**

Por eso: menos nubes (2-4 contra 4-7), tiran mucho más espaciado, el tope de
llamas vivas es 45 contra 320 parches de nieve, y cada llama dura segundos en vez
de minutos.

Dos decisiones chicas que importan: el daño va **por tics** y no por cuadro (cruzar
corriendo cuesta un tic, quedarse parado cuesta todos), y **nunca se apilan dos
llamas en la misma celda** — se verían como una sola pero harían el doble de daño,
que es el tipo de castigo invisible que no queremos.

### 3. Lluvia de Meteoritos — IMPLEMENTADO

Con **mucho temblor de pantalla** para desconcentrar. Mismo efecto visual que la
habilidad de meteoritos del jugador (incluido el aviso de dónde va a caer), pero
dañando a todo: al jugador, a los objetos rompibles y **a sus propios aliados** —
que es la lectura temática: al otro lado no le importa quemar a los suyos con tal
de que no cierres la herida.

Secuencia: primero salen **dirigidos al jugador** (como "Meteoros Dirigidos");
cuando el jugador se aleja, da la ilusión de que los tira **al techo** y de ahí
caen como lluvia. La fase se decide **por meteorito**, no una vez al principio:
si el jugador corre a mitad de la andanada, los que falten cambian de modo con él.
Alejarse no apaga el ataque, lo cambia.

El arte sale de `MeteorVisualFactory`, extraído de `MeteorRainAbility` para que
los dos lados usen exactamente la misma roca y el mismo anillo de aviso: la gracia
del ataque es el reconocimiento ("esto es lo mismo que yo tiro"). Lo único
distinto es que el anillo enemigo es más rojo, para poder distinguir de un vistazo
el que hay que esquivar del propio.

El meteorito dirigido apunta con una pizca de adelanto al movimiento, así caminar
en línea recta no lo esquiva solo — pero **no es teledirigido**: el destino se fija
al salir y cambiar de rumbo sí lo esquiva. Esa es la diferencia entre un ataque
exigente y uno injusto.

### 4. Avalancha — IMPLEMENTADO

Una **nube monstruo** enorme aparece arriba de la vista, se infla temblando cada
vez más fuerte (el aviso: el jugador tiene que poder empezar a moverse ANTES de
ver caer nada) y suelta un cúmulo de nieve del ancho de **5 recuadros** que baja
por toda la pantalla a velocidad media. Si toca al jugador, se lo **lleva
arrastrando**.

Es el único de los cuatro que **no hace daño**. El castigo no es perder vida, es
perder POSICIÓN: te saca de encima de la grieta justo cuando la estabas rompiendo,
y de paso te puede dejar servido sobre un pozo.

**Toda la mecánica está construida alrededor de una regla: tiene que ser
escapable.** Por eso baja medio rápido y no rápido. Una vez atrapado el jugador se
mueve a la misma velocidad que la avalancha, así que no está perdido, está
ocupado.

Cómo se implementó el escape (`PlayerController.GetCarriedVelocity`): mientras te
lleva, tu input se parte en dos. La parte **perpendicular** a la corriente conserva
el control (un 15% MÁS que caminando normal, a propósito, para que salirse de
costado se sienta posible y premie la reacción); la parte **paralela** queda al 30%.
Eso es el diseño entero en tres líneas: **pelearle de frente a la avalancha no
sirve, salirse de costado sí.**

Dos decisiones de implementación que importan:

- El arrastre se aplica refrescando un timer de 0.12 s todos los cuadros, en vez
  de prenderlo y apagarlo. Si fuera un `ClearCarry()` explícito, cualquier camino
  por el que la avalancha desaparezca sin llamarlo (el jugador muere, se recarga el
  nivel, se destruye el objeto a mitad de cuadro) dejaría al jugador arrastrado
  para siempre por una avalancha que ya no existe.
- El cúmulo tiene un **tope duro de vida de 7 segundos**, y no es una red de
  seguridad cualquiera: sin eso el ataque no termina nunca en el peor caso.
  Mientras arrastra al jugador los dos bajan a la misma velocidad y la cámara sigue
  al jugador, así que el cúmulo queda clavado en la misma posición relativa a la
  pantalla y nunca "sale por abajo". El tope además le pone una distancia máxima
  conocida al arrastre, que es sano: te saca de lugar, no te manda al otro extremo
  del mapa.

Agregado que no estaba en el pedido original (y se puede apagar con `Leaves Snow
Trail`): la avalancha **va dejando nieve por donde pasa**, reusando los parches de
la Tormenta de Nieve con vida más corta. Es lo que la conecta con su familia —
después de que pasa, esa franja del piso queda resbalosa un rato.

---

## 7.2 El pasillo de salida, los Centros y el final (anotado 2026-10-10)

### Cambio de vocabulario: monedas → ENERGÍA

A partir de ahora, en todos los textos del juego las monedas se llaman
**energía**. Cada moneda es una unidad de energía. No es solo cosmético: es lo
que hace que "donar tu energía a un Centro de Energía" se entienda sin
explicar nada, y lo que conecta las monedas con los pilares del final.

Pendiente: barrer los textos de UI que todavía digan "monedas".

### Qué hay detrás de la puerta

Limpiaste el piso, se abrió la puerta, y en el pasillo —tres celdas adentro—
no está la escalera: está **otro Centro de Energía, dormido**. Apagado, gris,
apoyado en el piso, sin flotar y sin electricidad. Esas dos ausencias (flotar
y chispear) son lo único que comunica que está muerto, porque son justo lo que
hace el Centro que el jugador ya conoce.

Al tocarlo se abre la elección. **Pausa el juego**: la decisión no se puede
deshacer en toda la partida, así que tomarla con goblins encima sería una
trampa. El cartel muestra además un resumen de lo que el Centro trae puesto
(vida y cuáles de sus seis defensas están despiertas), para que la decisión sea
informada y no una apuesta a ciegas.

**No es obligatorio despertar ningún Centro para subir la torre.** Queda
abierto a los que el jugador quiera.

### Las cuatro opciones

| Opción | Dona | Merma | Qué pierde el jugador |
|---|---|---|---|
| **Darlo todo** (recomendada) | 100% | 0% | Todos los niveles de mejora, todas las habilidades especiales y todas las flechas |
| Partir la mitad | 50% | 10-30% | La mitad de sus niveles de mejora |
| Lo justo | 33% | 25-50% | Un tercio de sus niveles |
| Seguir solo | 0% | — | Nada |

**La merma es un porcentaje de lo DONADO**, y es inversa a la generosidad:
donando todo no se pierde nada; donando lo justo se evapora entre un cuarto y
la mitad. El mensaje del sistema es "la energía mezquina se desperdicia, la
energía entregada entera llega completa", y se ve literalmente en la animación:
las monedas mermadas salen volando hacia el Centro, pierden fuerza a mitad de
camino y se caen por abajo de la pantalla.

Lo donado se reparte en el Centro **totalmente al azar**, sin preferir nada:
se sortea un objetivo que se pueda pagar y se compra, hasta que no alcance para
nada más. Lo que sobre se pierde — un Centro no da vuelto. Los objetivos son
sus seis defensas (unos 285 de energía entre todas) más la Vida de los Centros,
que es el único repetible y existe para que una donación grande tenga dónde ir.

Por qué "darlo todo" es la recomendada: cada piso las hordas y los jefes pegan
más fuerte, y conviene subir con al menos un Centro bien armado que te cubra
la espalda mientras vos volvés a crecer. Es el gesto del guerrero que se tira
a salvar a la princesa sin guardarse nada.

### El bad ending — por qué la avaricia se paga

La princesa está en una **celda de máxima seguridad** que NO se puede romper.
Solo se abre con energía: hay **7 pilares** repartidos por el último mapa, y
cada pilar, alimentado, prende un circuito que llega a la puerta de la celda.
La celda tiene **7 foquitos de distinto color**, uno por Centro; cada pilar
conectado prende el suyo.

Los 7 pilares se alimentan con los **7 Centros de Energía** — uno por piso de
la torre. Si llegás arriba con menos de 7, **no alcanza**, y no hay forma de
compensarlo: todo intento es en vano.

Y **no se le avisa al jugador hasta que lo descubre**. Al matar al jefe final
se abre la puerta a la celda; ahí, según cuántos Centros traiga, es el final:

- **Con los 7:** abre la celda y salva a la princesa.
- **Con menos:** bad ending. Se le explica que la avaricia y el camino fácil
  muchas veces no son el mejor camino — pero se le ofrece una **segunda
  oportunidad**: empezar de nuevo desde el principio, pero conservando los
  Centros de Energía con los que llegó arriba, y ya sabiendo lo que se pide.

El último nivel tiene **rondas infinitas** mientras el jugador alimenta los
pilares.

### Estado de implementación

Hecho: el Centro dormido en el pasillo, el cartel de elección con las cuatro
opciones y el resumen del Centro, el cálculo de donación y merma, el despojo
proporcional de niveles y habilidades del jugador, el reparto al azar en el
Centro, la animación del traspaso con las monedas mermadas cayéndose, y el
despertar del Centro.

Pendiente, en orden:

1. **`EnergyCenterProgress` es GLOBAL, no por-Centro** (ya lo dice su propio
   comentario). Hoy las defensas que compra la donación las tienen LOS DOS
   Centros. Hay que pasarlo a por-instancia — es el mismo trabajo que pide el
   selector de Centros de la tienda, así que conviene hacerlos juntos.
2. **Selector de Centros en la tienda**, estilo `select` de web, para elegir a
   cuál le estás comprando.
3. Que los Centros despertados **acompañen al jugador al piso siguiente** (hoy
   el despertado vive solo en el nivel donde se despertó).
4. Un **Centro propio por piso**, con su arte y sus defensas, en vez de repetir
   el del primer nivel (hoy se clona ese a propósito, para poder probar el
   flujo).
5. Los **7 pilares, la celda y los dos finales**.
6. Barrer los textos que todavía digan "monedas" y pasarlos a "energía".

---

## 7.3 Los huecos: más formas, y los pozos de lava (anotado 2026-10-12)

### Qué cambió en los huecos de siempre

Antes un hueco era un rectángulo de ancho x alto y nada más. Con los topes que
tenía, eso daba **nueve formas posibles en todo el juego**, así que por más que
cada hueco cayera en otro lado el mapa se veía repetido.

Ahora el hueco se arma con una **máscara**, y hay **dos formas posibles**:

| Forma | Peso | Qué aporta |
|---|---|---|
| Rectángulo | 82% | Compacto (1x1 hasta 4x4) la mayoría de las veces, y **alargado** (hasta 7 de largo por 1-2 de ancho) una de cada cinco. El alargado cambia cómo se rodea el pozo: hay que elegir por qué punta. |
| Cruz | 18% | Dos rectángulos cruzándose, uno horizontal y uno vertical. Cada brazo sortea su grosor y dónde se cruzan, así que salen cruces finitas, anchas y descentradas que parecen una T. |

Medido sobre 30.000 huecos simulados: **40 tamaños distintos** contra 9 de
antes, de 1 a 20 celdas, 7.3 de promedio.

**Hubo una vuelta intermedia con zanjas con ensanche, eles y manchas orgánicas,
y se descartó.** Daba muchísima más variedad y quedaba MAL: los contornos
irregulares no se llevan con un tileset de bordes rectos — la ceja de ladrillo
se corta en escalones raros y el pozo deja de leerse como un agujero del
calabozo para parecer una mancha pegada encima. Quedaron las dos formas que son
todo bordes rectos, que son las dos con las que la ceja calza bien.

Al quedar solo rectángulos y cruces, se pudieron sacar dos revisiones que ya no
hacen falta: recortar la máscara a su contenido (las dos formas salen siempre
ajustadas) y comprobar que no encierre piso adentro (ninguna de las dos puede).
**Si alguna vez se agrega una forma cóncava, hay que traer la segunda de
vuelta**, o una "C" que casi se cierre va a dejar una celda de piso
inalcanzable para siempre.

**Las salas chicas ya no se quedan peladas.** El cambio clave no fue subir
ninguna probabilidad: es que la forma ahora se sortea DENTRO de lo que la sala
aguanta, en vez de sortearse a ciegas y descartarse si no entraba. Simulado,
una sala de 3x3 pasó de quedarse casi siempre sin nada a tener hueco el 100% de
las veces, con 9 variantes posibles. Además ahora se intenta en TODAS las zonas
(antes 80%) y se tiran de 3 a 7 huecos por zona (antes 1 a 4).

Dos reglas viejas que se mantuvieron y una que se generalizó:

- **El anillo de piso limpio alrededor** sigue siendo obligatorio — es lo que
  garantiza que un hueco nunca pueda cortar el mapa en dos. Pero ahora se mide
  alrededor de CADA celda de la forma, no del contorno de su caja: en una ele o
  una mancha, la caja incluye celdas que no son hueco, y exigirlas libres
  rechazaba lugares perfectamente buenos.
- **La ceja** (el ladrillo del fondo del pozo) pasó de ser "la fila de más
  arriba del rectángulo" a ser **toda celda sin hueco encima pero con hueco
  debajo**. Dicho así —hay pared atrás, hay fondo abajo— la regla sale sola
  para cualquier forma, da exactamente lo mismo que antes para un rectángulo,
  y de paso resuelve sola el caso del hueco de una sola fila (no tiene nada
  debajo, así que no lleva ceja: no hay lugar donde se lea la profundidad).
- **Formas que encierran piso** (una "C" que casi se cierra) se descartan y se
  vuelve a sortear. El anillo garantiza que el hueco se pueda rodear, pero no
  sabe nada de un patio interno, y una celda de piso encerrada para siempre es
  un lugar donde algo puede nacer sin que el jugador pueda llegar.

**Los objetos no se alejan de los huecos**, solo evitan caer adentro. Está así
a propósito: una caja pegadita al borde de un pozo se ve bien y se juega bien.

### Los huecos con escalera (3er tipo)

Un hueco puede llevar una decoración asomando por el borde de arriba, y el
tileset tiene dos dibujos: una **escalera** y unas **vigas de madera** cruzadas.
Hasta ahora los dos eran adorno. Pero una escalera apoyada contra la boca de un
pozo está contando algo distinto a unas tablas rotas: dice que ese agujero **se
usa**. Así que ahora lo dice de verdad — cada tanto **sube un enemigo por ahí**.

Sin decir una palabra, le enseña al jugador a leer el mapa: los pozos con
escalera no son por donde se baja, son por donde te mandan gente. Las vigas
siguen siendo adorno puro, y eso también importa: si todos los huecos decorados
escupieran enemigos, la escalera dejaría de significar nada.

- **No se pueden destruir**, y por eso no hay ni GameObject ni vida: una
  escalera es una posición anotada en una lista. No hay nada a lo que pegarle,
  que es la forma más honesta de que algo sea indestructible (igual que el gato
  rescatado, invulnerable porque literalmente no tiene collider).
- **Solo mientras quede alguna Grieta viva.** No es un detalle: una vez rotas
  todas, el nivel entra en su fase final y el loop de rondas se pausa. Si las
  escaleras siguieran mandando gente, la fase final sería una pelea infinita.
  Las escaleras son refuerzos DE las Grietas.
- **Un solo reloj para todo el mapa**, no uno por escalera. Es la decisión que
  importa: un mapa puede tener ocho escaleras, y con un reloj cada una la
  cantidad de refuerzos dependería de cuántas le tocaron al nivel. Con un reloj
  global el ritmo es siempre el mismo (uno cada 16-38 s) y lo que cambia es de
  dónde salen.
- Se elige una escalera **ni muy cerca ni muy lejos** del jugador (4 a 16
  celdas). Muy cerca sería una emboscada tramposa; muy lejos, el enemigo sube
  sin que nadie lo vea y todo el efecto se pierde.
- El enemigo **sube derecho en +Y** mientras crece, con la misma animación de
  aparición del portal pero sin arco y más lenta — un salto parabólico diría
  "me escupieron", que es lo contrario de trepar.

**Los tres tipos de hueco son excluyentes**: con escalera, con lava, o normal.
Si pudieran combinarse, un mismo hueco estaría contando dos cosas a la vez
("por acá suben" y "acá te quemás") y el jugador no podría aprender a leer
ninguna de las dos de un vistazo, que es el único motivo por el que vale la
pena que los huecos se distingan entre sí.

### Los pozos de lava (30%)

Tres de cada diez huecos, en vez de caer al vacío negro, tienen **lava** en el
fondo. Para caminar son exactamente el mismo obstáculo; lo que cambia es que
dejan de ser un adorno que se esquiva y pasan a ser algo de lo que hay que
cuidarse **aunque estés lejos**.

**La intensidad es el número del que cuelga todo**, y se sortea una vez por
pozo. De ella salen cada cuánto escupe, hasta dónde llega, qué tan rápido y
brillante se ve la lava, y si además erupciona. Es un solo número y no cinco
sueltos a propósito: así dos pozos nunca se sienten iguales, pero cada pozo se
siente coherente consigo mismo — uno que escupe seguido también llega lejos y
también se ve más encendido, y **el jugador puede aprender a leer de lejos cuál
conviene rodear**.

Lo que escupe:

- **Bolas de fuego** (siempre). Salen en arco desde una celda del pozo hacia un
  punto al azar de los alrededores, dentro del alcance del pozo. La distancia
  se sortea dentro de ese alcance y no es siempre el máximo, así que no se
  puede aprender una distancia segura. Si en el camino se llevan por delante un
  muro, **rebotan, pierden fuerza y se desploman mucho más cerca**.
- **Erupciones** (solo intensidad alta). Una burbuja grande se infla en el medio
  del pozo —ese es el único aviso— y al reventar suelta una andanada de bolas
  de fuego más largas Y dos a cuatro **meteoritos**, que hacen más daño, avisan
  con el mismo anillo rojo que ya conoce el jugador, y **empujan**.

Ese empujón es el detalle que hace al meteorito peligroso de verdad, y no por
el daño: al lado de un pozo, salir volando es lo que te puede terminar metiendo
adentro (los huecos son trigger, no pared — ver `HoleFallHazard`). El meteorito
no te hace daño, te hace **perder el lugar**.

**La lava solo le pega a lo que camina** — al jugador y a los goblins, a nadie
más. Es la decisión de balance importante, y el motivo es que un pozo de lava
es un peligro PERMANENTE, no un ataque que pasa y se va como los de las
Grietas. Todo lo que tenga vida y se quede quieto al lado de un pozo se
rompería solo sin que el jugador hiciera nada, y cada una de esas cosas es algo
que alguien tenía que ganarse: cajas y cofres (el botín pasaría a depender de
dónde cayó el mapa), las jaulas de los gatitos (tienen muchísima vida a
propósito), las Grietas (sería regalar la ronda), y al revés las barricadas y
el Centro de Energía (el jugador los perdería sin poder hacer nada).

A los goblins SÍ les pega, igual que al jugador. La lava no está de parte de
nadie, y verla achicharrar a un goblin es justamente lo que le enseña al
jugador que a él también lo va a achicharrar.

### Cómo está dibujada la lava

**Es a propósito pobre en detalle.** La primera versión la generaba con ruido
Perlin sobre un atlas continuo: quedaba una superficie rica, con degradados y
vetas serpenteando, y se veía mal — porque no se parecía en nada al resto del
juego. El tileset del calabozo son cuadrados planos de dos o tres tonos con
alguna manchita suelta, y los sprites generados por código siguen esa misma
regla. Una textura con cien tonos metida entre ellos no se lee como "más
linda": se lee como de otro juego.

Así que no hay ruido, ni degradados, ni continuidad entre celdas: hay un **fondo
rojo oscuro plano** y un puñado de manchitas de uno o dos píxeles puestas a
dedo. El modelo es el parche de nieve de las tormentas, que es justamente el que
quedó bien. Son cuatro tonos en total, igual que un tile del calabozo.

**Tres capas, cada una muy simple**, porque el movimiento tiene que salir de
combinarlas y no de que cada una sea complicada:

1. La **roca**: fondo plano con manchitas (unos 16 píxeles acentuados de 256).
   Cada celda elige una de cuatro variantes **y se queda con ella** — no se
   anima. Es roca; una roca que hierve entera se ve como estática de televisor.
   Encima lleva un cuarto de vuelta al azar, que es gratis y da 16 aspectos
   posibles por celda con solo cuatro dibujos.
2. Las **brasas**: tres o cuatro píxeles incandescentes por celda (un 2% de la
   superficie), que sí cambian de cuadro. Cada celda lleva **su propio reloj y
   su propio desfase**, y ese desorden entre celdas es todo el "está
   hirviendo" — una sola capa de píxeles sueltos, pero sin dos celdas nunca
   sincronizadas.
3. **Burbujas sueltas** que aparecen, crecen y revientan en una celda al azar.

Los pozos **se apagan fuera de cámara**: no tiene sentido animar, ni mucho
menos bombardear, uno que está a treinta celdas — sería trabajo invisible y
encima podría matar goblins que el jugador nunca vio.

### Dónde tocar si hay que ajustar

- Cantidad y tamaño de huecos: los campos del generador en la escena
  (`holeChancePerZone`, `minHolesPerZone`/`maxHolesPerZone`, `minHoleSize`/
  `maxHoleSize`, `maxTrenchLength`). **Ojo: estos están serializados en la
  escena, así que cambiar el default del código no hace nada.**
- Cuántos huecos son de lava: `lavaHoleChance` en el generador (0.3). Este
  todavía NO está en la escena, así que vale el default del código hasta que
  alguien guarde la escena.
- Cuántos huecos llevan escalera: `ladderDecorChance` (0.45 de los que llevan
  decoración) y el ritmo de refuerzos, en `LadderReinforcements`.
- Cómo se ve la lava: los cuatro colores y las cuentas de `Scatter` en
  `LavaSpriteFactory.BuildSurface` (manchitas del fondo) y `BuildGlow` (brasas
  que titilan). Todo son números de píxeles sueltos, no hay curvas que ajustar.
- Daño: las constantes de `LavaFireball` (1-2) y `LavaMeteor` (3-5). Calibradas
  contra la vida base del jugador, que es 10.

---

## 7.4 El lore definitivo: *I wanna save my princess* (anotado 2026-10-12)

> **SUPERADA EN PARTE POR LA SECCIÓN 9** (anotado 2026-10-15). El título pasa a
> ser *I wanna save my cat*: abajo está preso **el gato del jugador** y es al
> único que hay que rescatar, y **la princesa te acompaña desde el principio**
> en vez de estar presa. Todo lo demás de esta sección sigue en pie —el
> descenso, las luces, las grietas, los Centros, la torre que se cae—. Leer la
> 9 antes de usar esta para escribir nada.

Esta sección **reemplaza** al esqueleto viejo de la sección 7 (el guerrero que
sube una torre a rescatar a una princesa de un dragón). La historia es otra, y
sobre todo se **cuenta al revés**.

### La vuelta de tuerca: se desciende, no se sube

El jugador cae **sobre el techo** de la torre y va **bajando** piso por piso
hasta el fondo, donde están presos **la princesa y su gato**.

Los niveles siguen siendo 1→7 en orden ascendente de dificultad, pero la
historia va al revés: el nivel 1 es el techo y el nivel 7 es el sótano. Eso no
es un detalle de ambientación, es lo que le da sentido a todo lo demás:

- **Cuanto más bajás, peor se pone.** Descender a una prisión es naturalmente
  más amenazante que subir a una torre, y la dificultad creciente deja de
  necesitar excusa.
- **Las luces de la torre cuentan el progreso al revés.** Arrancan las 7
  prendidas (la torre entera está viva y en manos del enemigo) y se van
  apagando de arriba hacia abajo (ver 7.5).
- **La escena final es la torre cayéndose**, con todas las ventanas rotas,
  después de sacar a la princesa y al gato. No se conquista la torre: se la
  demuele.

### Quiénes son

- **El jugador** — un mago arquero. No es un elegido ni un héroe de profecía:
  es alguien que viene a sacar a dos prisioneros y a tirar abajo el edificio.
- **El gato del jugador** — cae con él en paracaídas y es quien da el tutorial.
  Se queda arriba: no entra a la torre porque ahí adentro **toman gatos de
  rehén**, y eso es exactamente lo que explica por qué hay gatitos enjaulados
  en todos los pisos.
- **El Centro de Energía** — NO es un objeto: es un **ente pensante** que habla.
  Es el compañero de viaje y el narrador de todo el juego a partir del nivel 1
  (ver 7.6).
- **La princesa y su gato** — los dos prisioneros del fondo. Que sean dos, y que
  uno sea un gato, ata el final con los gatitos enjaulados que el jugador fue
  liberando todo el camino.

### El bucle temporal (por qué morir no borra nada)

El tutorial lo deja dicho de entrada: el jugador tiene **un bucle temporal**.
Morir no cuesta la vida ni el conocimiento — vuelve a intentarlo conservando
habilidades y estadísticas.

Esto no es una justificación puesta después: es lo que vuelve coherente algo que
el juego YA hace y que, sin explicación, se lee como una concesión de diseño.
Decirlo en el minuto uno convierte "el juego es generoso al morir" en "así
funciona este mundo".

### El vínculo vital con el Centro de Energía

El Centro y el jugador van **sincronizados vitalmente**: si uno cae, caen los
dos. Ninguno muere de verdad — el bucle los devuelve juntos a su último lugar
seguro.

Esto le da por fin una razón narrativa a la regla más dura del juego
(`EnergyCenterGuard` mata al jugador cuando muere un Centro), que hasta ahora
era una regla a secas.

Y le da una razón a la otra mitad: **hay que llevarlo consigo**. El Centro es el
único que sabe descifrar los candados de las puertas de cada piso; el jugador
todavía no controla sus poderes lo suficiente para romper esa seguridad. Por eso
hay que empujarlo por todo el nivel en vez de dejarlo en un rincón, y por eso el
Centro puede moverse pero no viajar solo.

### Qué es la energía

Las "monedas" no son monedas: son **unidades de energía que nunca se pierde**.
Cuanta más acumulás, más poderoso te volvés — si la usás bien. Sirve para
aprender y mejorar habilidades, y para donarla al Centro.

Ese "nunca se pierde" es la misma idea del bucle temporal aplicada al dinero, y
explica por qué el jugador conserva su energía al morir.

### Las tres fuentes de habilidades (y cómo se cuentan)

El tutorial las presenta con lógica poética, no como una lista de menús:

1. **Las estanterías de libros.** "Las estanterías tienen mucho conocimiento
   dentro de sus libros; si tenés suerte y buscás en ellas, puede que encuentres
   información muy valiosa." → ver 7.7, que convierte esto en minijuegos.
2. **El baúl de la ronda máxima.** "Al superar tu ronda máxima se abre tu baúl de
   recompensas con nuevas habilidades aprendidas."
3. **Los cofres comprables.** "Podés gastar tu energía en forzar cofres; tal vez
   encuentres buenos tesoros que lo valgan."

### Cómo queda la sección 7 vieja

Lo que sigue valiendo del material anterior:

- **Qué son las grietas** (heridas que supuran, no puertas) — intacto.
- **Los gatitos enjaulados** — intacto, y ahora mejor justificado: el gato del
  jugador avisa en el tutorial que ahí adentro toman gatos de rehén.
- **Los ataques de las grietas** (7.1) — intacto.
- **Los Centros y el final** (7.2) — se mantiene, pero el Centro pasa de ser un
  objeto a defender a ser un **personaje que habla**.

Lo que queda **derogado**: el dragón de arriba, la princesa en la cima, y la
dirección de subida.

---

## 7.5 Las luces de la torre: tres estados, no dos (anotado 2026-10-12)

El HUD de la torre (ver `TowerProgressHud`) tiene que mostrar **tres** estados
por ventana, no los dos actuales:

| Estado | Luz | Qué significa |
|---|---|---|
| Sin visitar | **Morado opaco**, apenas brilla | Ese piso sigue en manos del enemigo |
| Piso actual | **Amarillo cálido**, brillante | *Estás peleando acá ahora mismo* |
| Limpiado | **Negra y rota** (vidrio quebrado) | Lo limpiaste y te fuiste |

**YA ESTA IMPLEMENTADO** (`TowerProgressHud`: `litColor` morado, `currentFloorColor`
amarillo con pulso, y el vidrio roto). Este apartado quedo un tiempo anotado como
pendiente por error.

El estado del medio es el mas importante de los tres: es lo unico que le dice al
jugador **donde esta** sin que tenga que acordarse. Y el
contraste morado→amarillo tiene lectura propia: el amarillo es el color del
jugador (el mismo del halo del gatito rescatado), así que "la ventana amarilla"
literalmente significa "acá estoy yo".

El morado también baja de intensidad respecto de hoy: tiene que leerse como
**apagado y lejano**, no como un piso lleno de actividad. El brillo fuerte se
reserva para el piso actual.

Y el final de la historia es exactamente este HUD llevado al extremo: la torre
con **las siete ventanas rotas**, cayéndose.

---

## 7.6 El Centro de Energía como narrador, y el sistema de diálogos (anotado 2026-10-12)

**Todo el texto explicativo del juego pasa a ser diálogo**, y lo dice el Centro
de Energía (salvo el tutorial del techo, que lo da el gato del jugador).

Esto no es un cambio estético. Hoy los carteles de `ScreenBannerFactory` son una
voz sin dueño: aparece texto en pantalla y nadie lo está diciendo. Poniéndole
una cara que habla, cada explicación pasa a ser alguien ayudándote, que es
justamente lo que el Centro es.

### Qué necesita el sistema de diálogo

- **Retrato del hablante** al costado del texto: el sprite del Centro que está
  hablando (o el del gato en el tutorial). Es lo que distingue un diálogo de un
  cartel.
- **Opciones de respuesta** con selección, para las preguntas del tutorial.
- Reusar el cartel de ancho fijo que ya existe (ver 6.1): mismo tamaño, mismo
  salto de línea, misma familia visual. Lo que se agrega es el retrato y los
  botones de respuesta.

### El guion del nivel 1, reordenado

Hoy la presentación de cámara muestra las Grietas y después la puerta. **Se
invierte**, y lo dice el Centro:

1. "Ya analicé todo el piso de la torre. Esto es lo que encontré."
2. **La puerta primero**: tiene 3 candados y necesita 3 llaves distintas, que
   están en manos de guardias.
3. **Las grietas después**: destruilas para hacer salir a esos guardias. Ya están
   alertadas y mandan tropas cada vez más fuertes.
4. Cuando el jugador junta las 3 llaves y abre los 3 candados, si el Centro NO
   está cerca de la puerta, salta un diálogo suyo: *"Acordate de que vos no
   sabés abrir estas puertas. Me necesitás cerca."*

El cambio de orden importa: primero el OBJETIVO (la puerta), después el MEDIO
(las grietas). Al revés, el jugador escucha "rompé esas cosas" sin saber todavía
para qué.

---

## 7.7 El tutorial del techo (anotado 2026-10-12 — IMPLEMENTADO)

> **VA A CAMBIAR CUANDO SE EMPIECE LA SECCIÓN 9.** Quien cae en paracaídas con
> el jugador deja de ser el gato y pasa a ser **la princesa**, y su decisión de
> quedarse o bajar es lo que enciende el segundo jugador. Lo de abajo describe
> el tutorial tal como está hoy y tal como funciona; no se toca hasta entonces.

> **Estado: hecho.** Vive en `TutorialLevel` (el nivel 0), `RooftopTutorial` (el
> guion), `RooftopArrival` (los paracaidas), `RooftopEnemies` (los tres
> enemigos), `RooftopProps` (caja, Centro, meteorito, hueco) y dos fabricas de
> sprites nuevas: `ParachuteSpriteFactory` y `SmilingMeteorSpriteFactory`.
>
> **EL ORDEN FINAL quedo distinto del que describe la lista de mas abajo**, y
> esto es lo que vale:
>
> 1. Caida en paracaidas + lore + bucle temporal.
> 2. **Las escaleras**: el gato explica los huecos con escalera ANTES de que
>    suba nadie — por ahi mandan gente, no se pueden tapar, y no hay que
>    meterse (unos dan al vacio, otros tienen trampas). De ahi salen los
>    enemigos del tutorial, asi que la leccion se ve, no se lee.
> 3. **El primer enemigo, a mano limpia.** Sube por una escalera.
> 4. Al recoger su energia → que es la energia.
> 5. **La caja, aparecida por el gato** (mismo destello que el Centro): explica
>    que de las cajas sale energia, flechas de muchos tipos y a veces
>    habilidades. Suelta SIEMPRE energia + la Sombra + 4 Flechas de Luz.
> 6. Dialogo de la Sombra (permanente, candado dorado) y de la Flecha de Luz
>    (que convierte, y que **no conviene usarla siempre** — llegan contadas, y
>    convertir al del medio da vuelta la pelea mientras que convertir a uno
>    suelto es solo un enemigo menos).
> 7. **Los dos enemigos que faltan, de a uno**, para practicar con las dos
>    cosas. Si el jugador CONVIERTE a uno, el siguiente sube enseguida; si
>    convierte al ultimo, **sube un cuarto** — una vez — porque la parte de
>    combate no puede terminar sin que haya peleado con lo que le dieron.
> 8. Tienda + las tres fuentes de habilidades.
> 9. El Centro de Energia, regalado por el gato.
> 10. La pregunta con las tres respuestas.
> 11. Meteorito sonriente → hueco → nivel 1.
>
> **Y tres cosas se agregaron sobre lo escrito aca abajo**, a pedido posterior:
>
> - **La primera caja da SIEMPRE energia y la Sombra**, y va ANTES de los tres
>   enemigos para que el jugador pelee sus primeros combates ya con ella. La
>   Sombra es ademas la primera habilidad **permanente** del juego: no se puede
>   perder de ningun modo, y en el HUD se distingue con un **candado dorado**
>   (dorado a proposito: un candado gris se leeria como "bloqueado", que es lo
>   contrario). De paso se arreglo que la Sombra era la unica habilidad del
>   juego **sin icono en el HUD** — su fila nunca existio, porque
>   `ShadowCloneAbility` se agrega por codigo y su campo quedo sin cablear.
> - **El Centro de Energia lo REGALA el gato**: sale de el con el mismo destello
>   con el que las Grietas escupen enemigos, ya flotando y encendido. No estaba
>   en el techo de antes.


Es la primera partida, antes del nivel 1, y pasa **arriba de la torre**.

### La secuencia

1. **Caída en paracaídas.** El jugador y su gato caen de unas nubes, los dos con
   cara feliz, los dos con paracaídas (el del gato, chiquito). Aterrizan en el
   techo.
2. **El gato explica el lore**: hay que rescatar a una princesa y su gato, presos
   en el fondo de esta prision, y la mision es rescatarla a como de lugar. Y el
   bucle temporal, con el matiz exacto que se pidio: *no te preocupes por morir,
   porque tenemos el poder de un bucle temporal para volver a intentarlo* **sin
   perder tu vida ni el conocimiento** *— por eso no pierdes tus habilidades
   aprendidas ni tus estadisticas*. Esa segunda mitad importa: no es "morir no
   cuesta nada", es "lo aprendido no se pierde", que es literalmente como
   funciona el progreso del juego.
3. **Gameplay**: llegan **3 goblins muy fáciles** que sueltan las primeras
   monedas de energía.
4. Al recoger las monedas → dialogo: **que es la energia**. La idea literal:
   *estas "monedas" en realidad son unidades de energia muy poderosa que nunca se
   pierde; mientras mas tengas, mas poderoso te vuelves si las usas sabiamente*.
   Y se abre la **tienda temporalmente** para mostrar que se puede aprender.
   *Sin* mostrar todavia las habilidades del Centro de Energia.
5. En esa misma tienda se aclara que **no es la unica forma de aprender**, y se
   presentan las tres fuentes. Cada una con su lectura poetica, que es como se
   pidio:
   - **Estanterias**: los libros guardan mucho conocimiento; si tienes suerte y
     buscas en ellas, puede que encuentres informacion muy valiosa.
   - **Baul de ronda maxima**: al superar tu ronda maxima se abre tu baul de
     recompensas con nuevas habilidades aprendidas.
   - **Cofres de compra**: puedes gastar energia en forzar cofres; tal vez
     encuentres buenos tesoros que lo valgan.
6. Al cerrarse la tienda, el gato abre el diálogo **del Centro de Energía**:
   - Te acompaña porque es el único que puede descifrar los candados.
   - Van **vitalmente sincronizados**: si cae uno, cae el otro. Con la aclaracion
     que se pidio y que mi version anterior se habia comido: **ninguno de los dos
     muere de verdad** — a los dos los regresan JUNTOS a su ultimo lugar seguro.
     Es la misma idea del bucle temporal del paso 2, aplicada a los dos a la vez.
   - Que **tu aun no controlas bien tus poderes** para tumbar tanta seguridad: por
     eso hace falta el Centro, no es un acompanante opcional.
   - Es un ente pensante, se mueve, y tiene una **habilidad base** (las trampas
     de pinchos donde vea enemigos).
   - Puede desbloquear más habilidades si le **donás energía** → se abre la
     tienda del Centro, explicando que esas habilidades lo vuelven más
     independiente y liberan al jugador para ir por los enemigos.
   - Y que depende del jugador **moverlo y llevarlo** en toda la aventura.

### La pregunta con respuestas

El gato pregunta: **"¿Entendiste por qué es importante no ir solo y llevar esta
herramienta mágica contigo?"**

1. *"Porque me ayudará en mi travesía hasta rescatar a la princesa: hay cosas que
   yo no puedo hacer pero la herramienta sí, y la herramienta no puede ir sola,
   necesita que yo la guíe."* ← **correcta**
2. *"Porque me haré más poderoso para derrotar a más enemigos y salvar a la
   princesa."*
3. *"Para que esta herramienta haga todo el trabajo y rescate a la princesa por
   mí."*

- **Si acierta**: el gato le dice que sí está prestando atención a la misión y a
  las instrucciones, que confíe — ya se han derribado muchas torres enemigas
  antes, sabemos cómo hacerlo sin poner en peligro la misión ni a nadie en ella.
- **Si falla**: el gato muestra disgusto y le recomienda ordenar mejor sus
  prioridades si quiere que le vaya bien en la misión.

Las tres respuestas son plausibles a propósito: la 2 es egoísta pero no idiota, y
la 3 es la trampa cómoda. No hay castigo mecánico por fallar — el castigo es que
el gato te mire mal, que para un tutorial alcanza y sobra.

### El cierre

Cae del cielo un **meteorito sonriente** que abre un hueco en el techo. El gato
avisa que él no puede entrar —es feo y peligroso ahí abajo, y **ahí toman gatos
de rehén**— y le pide al jugador que, si ve a alguno prisionero en el camino, lo
libere: ese gatito tiene mucha energía y seguro se lo va a agradecer ayudándolo.

(Ese pedido es lo que convierte a `TrappedCat` de bonus suelto en **un encargo
personal**, y es gratis: es una línea de diálogo.)

Y el jugador entra por el hueco al nivel 1.

---

## 7.8 Minijuegos en las estanterías (anotado 2026-10-12)

Hoy una estantería se rompe y suelta libros. La idea es que, en vez de eso, sea
**aprendizaje de verdad**: un minijuego corto que, al ganarse, desbloquea 1 o 2
habilidades especiales (o mejoras) al azar.

### La regla que lo hace interesante: NO pausa el juego

Mientras el jugador está en el minijuego, **la pelea sigue**. Lo cubre su
**Sombra** (ver `ShadowCloneAbility`), que ataca al enemigo más cercano con todo
lo que tenga.

- Si lo golpean, **recibe daño de verdad y puede morir**.
- Una **alerta chica** —que no invada el minijuego— avisa que está recibiendo
  daño y ofrece salir.
- **Si sale, no se lleva nada.** Ninguna habilidad.

Eso convierte cada estantería en una apuesta: *¿me alcanza la vida para terminar
esto?* Y de paso le da por fin un trabajo claro a la Sombra.

### Los cinco minijuegos

Mecánicas básicas, sprites dibujados por código, dificultad ajustable. La
habilidad que se gana depende de la dificultad elegida y de cómo le fue:

1. **La rana que cruza** (tipo *Frogger*) — esquivar obstáculos en carriles para
   llegar al otro lado. Enseña lectura de patrones.
2. **Saltar de nube en nube** hacia arriba (tipo *Doodle Jump*) — rebotar sin
   caerse. Cuanto más alto, mejor el premio.
3. **Memoria de runas** — se encienden símbolos en secuencia y hay que repetirla.
   La secuencia crece. Es el que mejor encaja con "estás leyendo un libro".
4. **Esquivar la lluvia de tinta** — un punto que se mueve en un cuadro mientras
   caen obstáculos; aguantar X segundos. El más fácil de hacer y el más tenso,
   porque corre contra el reloj de la pelea real.
5. **Ordenar el hechizo** — fragmentos de una frase/símbolo desordenados que hay
   que acomodar antes de que se acabe el tiempo.

Los cinco comparten la misma carcasa: una ventana, un reloj, una condición de
victoria y un premio. Lo que cambia es la mecánica de adentro.

---

## 7.9 Sistema de guardado (anotado 2026-10-12 — IMPLEMENTADO)

Hoy una partida se pierde al cerrar el juego. Hace falta:

- **Múltiples slots** de guardado.
- Al empezar partida, una pantalla para **elegir o crear** slot.
- Retomar exactamente donde se quedó, **sin** el efecto de "empezar de nuevo".
- Cada slot muestra visualmente **qué porcentaje de la torre lleva vencido** y en
  **qué dificultad** está jugando.

El porcentaje de torre es la métrica correcta y no "nivel 3 de 7": es la misma
información pero conectada con el HUD de la torre que el jugador ya está mirando
todo el tiempo.

---

## 7.10 Cambio de reglas de la tienda (anotado 2026-10-12)

**Las habilidades especiales ya no se compran.** En la tienda solo se pueden
comprar **mejoras** (los 5 niveles de cada una, eso queda igual).

El powerup en sí tiene que salir **por suerte**: estantería, baúl de ronda
máxima o cofre.

Es un cambio de economía importante y a favor: si se pueden comprar, la energía
se convierte en una lista de compras y las tres fuentes de habilidades del lore
(7.4) pierden sentido por completo. Comprando solo mejoras, la energía sirve para
**profundizar** lo que la suerte te dio, que es una decisión mucho más
interesante que elegir ítem de un catálogo.

---

# 8. Ronda de pruebas: ideas y ajustes

Todo lo de esta sección sale de una sesión de pruebas del usuario. Está escrito
con el detalle suficiente para implementarlo sin volver a preguntar; donde una
idea admite dos lecturas, la ambigüedad queda marcada con **[INTERPRETACIÓN]** y
dice cuál se eligió y por qué.

Lo que ya quedó resuelto en esta misma tanda está en `AJUSTES.md`.

`PENDIENTES.md` ya no existe: era de esta época y quedó vieja — casi todo se
resolvió o dejó de aplicar. Lo que seguía vivo de ella está repartido así:

- lo que depende de que haya más niveles, en `largo_plazo.md`;
- lo que se está haciendo ahora, en el `PLAN_LOTE_*.md` más reciente.

---

## 8.1 Grietas: que se sientan peligrosas antes de tocarlas (IMPLEMENTADO)

### Electricidad más intensa (IMPLEMENTADO)

Las Grietas ya tienen un efecto de electricidad estática que brota del portal.
Hay que subirlo bastante: **tiene que leerse como "esto electrocuta" antes de
que el jugador se acerque lo suficiente para averiguarlo**.

Esto no es decoración, es información. El campo de choque de la Grieta mata con
el total de la vida actual del jugador (ver 7.2), así que es la única cosa del
juego que no perdona un error de distancia. Un aviso visual fuerte es lo que
hace que esa muerte se sienta justa en vez de arbitraria.

Qué subir: cantidad de arcos, frecuencia con la que nacen, largo y grosor,
brillo, y alcance (que los arcos lleguen visiblemente cerca del radio de 1.5
celdas donde empieza a matar, para que el aviso coincida con el peligro real).

### Las nubes vuelven a la Grieta, no desaparecen (IMPLEMENTADO)

Las nubes de tormenta que lanza la Grieta hoy simplemente se apagan cuando
terminan, y se ve mal: una cosa sólida que deja de existir.

En vez de eso tienen que **regresar a la Grieta de la que salieron**, encogiendo
mientras vuelan hacia ella, hasta desaparecer del todo justo al llegar. La
ilusión buscada es que la Grieta se las tragó de vuelta.

Detalles que importan:

- Cada nube tiene que recordar **de cuál** Grieta salió. Si esa Grieta murió
  mientras la nube estaba afuera, hay que decidir el caso: lo coherente es que
  la nube se disuelva en el lugar, porque ya no hay adónde volver.
- El encogido va atado al trayecto, no a un reloj aparte: escala proporcional a
  la distancia que falta. Así llega a cero exactamente cuando toca el portal, y
  no se apaga a mitad de camino ni se queda parada encima de la Grieta.
- Mientras vuelve ya no ataca ni recibe daño. Es una salida, no una fase de
  combate.

---

## 8.2 La nieve no debe tapar lo que el jugador necesita ver

Dos problemas del mismo ataque.

### Un cofre tapado de nieve no se puede comprar

Cuando la nieve cae encima de un cofre, el cofre sigue ofreciendo su botón de
compra al pasar cerca. Está mal por una razón simple: **el jugador no puede ver
el cofre**, así que no puede saber qué está comprando.

Mientras el cofre esté cubierto, la compra se bloquea. Cuando la nieve se
derrite, vuelve a ofrecerse normalmente. No hace falta ningún aviso: el cofre
tapado ya explica solo por qué no se puede.

### La nieve no debe caer encima de la Grieta

Hoy la nieve tapa el portal. No corresponde, porque **la Grieta no está apoyada
en el piso**: flota, y la prueba es que su sombra se dibuja una celda más abajo
(ver 7.2). Una nube que suelta nieve sobre el piso no tendría por qué pintar
algo que está en el aire.

**RESUELTO.** El usuario confirmo y preciso la regla: la nieve **si** cae en esas
celdas, y el apilado queda asi, de abajo hacia arriba:

    piso -> capas de nieve -> portal
    piso -> capas de nieve -> sombra del portal

Asi se simula una nevada de verdad, donde se llena todo el piso y la Grieta queda
flotando encima.

La causa era una inversion de orden de dibujado, no una regla faltante: el sprite
del portal venia de la escena en orden **0** (el mismo del tilemap del piso) y los
parches de nieve se dibujan en **1**, asi que la nevada le pasaba por encima. La
nieve nunca excluyo esas celdas, solo se dibujaba mal.

Arreglado subiendo el portal a orden **5** (por encima de todo lo que pisa el
piso; es el unico libre, y no causa problemas porque el campo de choque impide
que nada se pare lo bastante cerca como para solaparse) y bajando su sombra de 3
a **2** (por encima de la nieve, por debajo de todo lo que camina, y sin empatar
con los bichos que se arrastran, que ahora van en 3).

---

## 8.3 El bug de las paredes, convertido en mecánica (IMPLEMENTADO — ver la nota del final)

Es la idea más grande de esta tanda y conviene leerla entera antes de tocar
nada.

### De dónde sale

Un rayo de la Grieta mandó al jugador atravesando dos paredes y lo dejó
**adentro** del bloque de pared. Desde ahí se puede caminar libremente por las
paredes, pero no entrar a los bloques de piso: el piso se comporta como la pared
y lo frena.

La decisión del usuario es **no arreglarlo**: se queda como mecánica del juego.
Lo que sigue es cómo convertirlo en algo deliberado.

### La alerta de "bug detectado"

Cuando el juego detecta que el jugador quedó dentro de las paredes, aparece una
ventana **con diseño de error**: que parezca que el juego se rompió, no una
ventana del juego. Estética de alerta técnica.

El texto lo **dice el jugador**, en primera persona, con el tono de alguien que
descubre algo que no debería poder hacer. La idea del usuario, para reescribir
con el vocabulario de 6.1:

> Espera. Estoy dentro de las paredes y me puedo mover sin problema. Creo que
> voy a aprovecharlo: aquí adentro nada me alcanza. Y si quiero volver, basta
> con saltar al vacío con fe, que reaparezco abajo en plena pelea.

Dos cosas que el texto tiene que dejar claras porque son las reglas del estado:
que adentro de la pared hay **protección**, y que la **salida es saltar al
vacío**.

### Cómo se sale

Dos caminos:

1. La tecla **R** de siempre.
2. **Saltar al vacío** por fuera del límite del piso. Esto **hay que
   programarlo**: hoy el jugador se puede quedar parado sobre el espacio vacío
   del exterior sin caerse. Tiene que caer, y la caída lo devuelve al piso
   dentro de la pelea (no es una muerte).

### La represalia de los enemigos

Apenas se cierra el diálogo, los enemigos "se dan cuenta" y empiezan a mandar
**el ataque que mejor saca al jugador de la pared**: la nube grande de avalancha
infinita, con un cooldown muy corto, insistiendo hasta lograrlo.

El resultado puede ser cualquiera de estos tres, y los tres sirven: que lo
devuelva al piso donde los enemigos sí lo alcanzan, que lo tire al vacío, o que
lo tire a un hueco. Lo único que importa es que **la ventaja no sea gratis ni
permanente**.

### Las dos formas de subirse a la pared

Una vez que esto pasa, el jugador sabe que la pared es un lugar al que se puede
llegar. Hay dos formas:

1. **El rayo de la Grieta** — la que acaba de descubrir: lo lanza fuera del
   límite del piso y lo mete dentro de la pared.
2. **La avalancha** — el jugador puede atravesar la pared y, si sale **en el
   momento justo** de la avalancha, queda con el mismo estado encima de la
   pared.

Si el jugador descubre **primero** la de la avalancha, también salta la alerta de
bug, con el mismo diseño de error y el mismo tono de sorpresa.

### El premio: Trepar Paredes

Este es el corazón de la idea. Si el jugador:

1. descubre el estado por el rayo,
2. baja con la avalancha,
3. y **deduce solo** que con esa misma avalancha puede volver a subir,

entonces el juego le **regala una habilidad oculta** que no aparece en una
partida normal: **Trepar Paredes**.

Qué la hace distinta de todo lo demás:

- **No se mejora.** No tiene niveles ni aparece en la tienda. Es un premio a una
  deducción, no una compra.
- **Tiene que verse como el gran hack de la partida.** Oro, con el mismo color y
  lenguaje visual que usa la energía en todo el juego, y con **mucho
  resplandor** — más que cualquier otra habilidad del HUD. El jugador tiene que
  mirarla y entender que encontró algo que el juego no reparte.
- **Qué hace:** estando cerca de una pared aparece un botón del estilo "presiona
  [tecla] para trepar", y al presionarlo **teletransporta** al jugador a la pared
  desde la que se ofreció la opción.

Lo delicado de esta habilidad es el seguimiento del descubrimiento: hay que
llevar registro de que el jugador pasó por los tres pasos **en ese orden**, y eso
tiene que sobrevivir a morir y a la tecla R igual que `LockProgress`.

### Que pasa mientras el jugador esta encima de la pared

Esta es la parte que define el equilibrio del estado, y es lo que lo vuelve una
ventaja de verdad en lugar de un escondite inutil:

- **El jugador no recibe dano** de los enemigos que estan en el piso.
- **Pero si puede atacarlos a ellos.** El intercambio es completamente a su
  favor, y esta bien que lo sea: es el premio por haber llegado ahi.
- **El jugador sale de la lista de objetivos de los enemigos.** No es que no lo
  alcancen: es que dejan de tenerlo en cuenta. Automaticamente cambian el foco a
  los Centros de Energia, o a lo que tengan mas cerca que puedan atacar.
- **La unica excepcion es la nube** que lo quiere bajar de la pared (ver la
  represalia, mas arriba). Esa si lo tiene como objetivo, y es lo unico que lo
  tiene.

El efecto neto es que **el juego sigue corriendo igual** mientras tanto. Los
enemigos no se quedan tildados esperando a un jugador inalcanzable: siguen
atacando Centros y objetivos, asi que el jugador no puede usar la pared para
congelar la partida. Puede disparar desde arriba sin recibir dano, pero mientras
lo hace sus Centros se estan comiendo toda la presion que normalmente se reparte
con el. Esa es la contrapartida, y es la que hace que quedarse arriba para
siempre no sea automaticamente lo mejor.

Para implementarlo, la pieza clave es que el estado "en la pared" tiene que ser
consultable desde la seleccion de objetivos de `GoblinAI` (como lo es hoy
`SetPlayerProtected` de `DifficultyApplier`), y que la nube de represalia lo
ignore a proposito.

---

## 8.4 Dificultad difícil: el Centro de Energía queda realmente expuesto

Tres cambios que solo aplican en dificultad difícil, salvo el último.

### Los enemigos aguantan golpes antes de soltar el Centro (IMPLEMENTADO)

Un enemigo que esta atacando un Centro de Energia **aguanta varios golpes antes
de girarse hacia el jugador**. Cuantos, lo decide la dificultad — y aplica a las
TRES, no solo a dificil (corregido a pedido; antes decia 3 o 4 solo en dificil):

| Dificultad | Golpes que aguanta |
|---|---|
| Facil | 1 (el comportamiento de siempre) |
| Normal | 1 o 2 |
| Dificil | 2 o 3 |

**El rango se sortea por enemigo**, no es fijo. Con un numero exacto el jugador
aprende a contar golpes y la decision se vuelve aritmetica; con un rango tiene
que leer la situacion. Y se sortea UNA vez por racha, no en cada golpe: si no, el
enemigo se daria vuelta en cuanto saliera un 1 y el rango no significaria nada.

La paciencia se reinicia al cambiar de objetivo: es por racha, no de por vida.

Es un cambio de dificultad con mucho fondo: hoy pegarle a un enemigo basta para
sacárselo de encima al Centro, así que defender se reduce a repartir flechazos.
Con el umbral de tres o cuatro golpes, el jugador tiene que **elegir** entre
seguir pegándole al que está rompiendo el Centro o atender lo que le viene
encima, que es la decisión que esta dificultad debería producir.

Implementación: un contador de golpes recibidos por enemigo mientras tiene al
Centro como objetivo, que se reinicia al cambiar de objetivo.

### Fuego amigo

En difícil, **las flechas y los ataques dirigidos del jugador dañan al Centro de
Energía**. Hoy lo atraviesan sin tocarlo (ver la lista blanca de `LavaFx.Damage`
y la condición de `Arrow` que ignora el tag "EnergyCenter").

Esto hace que pelear pegado al Centro sea un riesgo propio y no solo una
posición cómoda, que es exactamente la tensión que la dificultad difícil
necesita: el Centro deja de ser una pared amiga y pasa a ser algo que hay que
cuidar de uno mismo también.

### La barra de vida del Centro no va en rojo (todas las dificultades)

El Centro de Energía es un **aliado**, y una barra roja lo cuenta como enemigo.
Tiene que usar el mismo **azul cielo** que ya usa la barra del jugador en el GUI
(la que va debajo de la vida del jugador).

Es el mismo criterio de color que el resto del juego ya aplica y que esta misma
tanda usa en dos lugares más: rojo = cosa que hay que romper (ver 8.6, la jaula
del gato), azul/verde = cosa que hay que cuidar.

---

## 8.5 Trampa nueva: palanca y reja de hierro (IMPLEMENTADO)

Una trampa comprable, distinta de todas las anteriores porque **se puede apagar
y volver a encender**.

### Qué es

Una **palanca en la pared** que levanta una **reja de hierro** (dibujada por
código, ver el convenio de 6.x) que sube **de pared a pared**, cerrando el paso
a lo largo de todo el tramo.

### La vista previa y el límite de alcance

El preview funciona como el de los spikes pero de **una sola línea**.

**El alcance maximo es de 8 bloques de piso** (confirmado y corregido por el
usuario; antes se habia anotado 12 por error).

Las dos situaciones:

- **Tramo de 8 bloques o menos** — se puede colocar. Las barras se ponen
  **todas en linea** cubriendo el tramo completo, de pared a pared. Que la
  pared sea mas corta que el alcance no es ningun problema.
- **Tramo de mas de 8 bloques** — no se puede colocar. Se ponen en **rojo** las
  dos cosas: el preview de colocacion de la trampa y el preview de las barras
  protectoras. Y ademas **no deja colocarla**: el rojo avisa, pero el clic no
  hace nada.

El motivo es que una reja que no llega a la pared del fondo deja un hueco, y los
enemigos le sacarian la vuelta por ahi: la trampa no serviria de nada.

Cuando esta en rojo sale un **mensaje corto** explicando por que no se puede. En
pocas palabras, con el vocabulario de 6.1 — el jugador tiene que entender el
limite sin leer un parrafo. Algo del orden de "Demasiado ancho: la reja no
llegaria a la otra pared".

### El efecto de altura

Las barras suben **alto**, y hay que buscar que se note: sombreado o perspectiva
que dé sensación de altitud. Una reja que se lee plana parece pintada en el
piso.

### Vida y reutilización

- **300 HP.**
- Al perderlos, las barras **se vuelven a ocultar** pero **no desaparece nada
  más**: ni la trampa, ni los huecos del piso por donde salen las barras, ni la
  palanca.
- El jugador puede **volver a activarla sin comprarla de nuevo** en la tienda:
  acercándose a la palanca aparece un botón con un precio para reactivarla.
- Una vez comprada, el jugador puede subir y bajar la reja **cuando quiera**:
  para que dejen de dañarla, o para entrar y salir de la zona protegida.

### Cómo deciden los enemigos (lo importante)

Tres reglas, en orden:

1. **Sala sellada.** Cuando el jugador y el Centro quedaron encerrados sin
   ninguna otra entrada por la que un enemigo pueda llegar a un objetivo, los
   enemigos **atacan las barras** hasta que el jugador baje la palanca para que
   dejen de hacerle daño.

2. **Dos objetivos cerca.** Si un enemigo tiene cerca al Centro protegido por la
   reja y al jugador con el camino libre, **prefiere al jugador**. Si el jugador
   está lejos y lo único cerca es el Centro protegido, **ataca las barras**.

3. **Rodear o romper.** Si la reja tapa una entrada pero hay otra sin proteger,
   el enemigo compara: si el rodeo es de **pocos bloques**, le saca la vuelta y
   entra por donde no hay nada — eso es lo que los hace ver inteligentes. Si el
   rodeo es **muy largo**, decide romper las barras.

Las tres reglas son la misma pregunta vista de tres formas: *¿me sale más barato
rodear o romper?* Conviene implementarlas como una sola comparación de costo
(largo del camino alternativo contra vida restante de la reja) en vez de como
tres casos sueltos, porque así la regla 1 sale gratis: con la sala sellada no hay
camino alternativo, así que romper siempre gana.

---

## 8.6 La jaula del gato, y que mas puede romperla (IMPLEMENTADO)

**CORRECCION IMPORTANTE.** La primera version de esta seccion decia que los
enemigos tenian que poder romper la jaula. Estaba mal leido y el usuario lo
corrigio: **no tiene sentido, porque el gato ayuda al jugador** — un enemigo
liberandolo estaria trabajando en contra de si mismo.

Lo que si se pidio:

- La **barra de vida de la jaula va en rojo**, para que se lea como "esto hay que
  romperlo" y para que las habilidades que buscan objetivos la tomen sola.
- **Los METEORITOS de los pozos de lava pueden danar la jaula** (el gato a veces
  aparece cerca de un pozo que los lanza al azar) **y tambien las cajas de
  loot**.

### Por qué esto mejora la decisión de cuándo liberar al gato

Hoy liberar al gato es cuestión de pegarle a la jaula cuando a uno le conviene.
Con el cambio, el momento deja de ser solo del jugador:

- Si el jugador quiere un momento **específico**, ahora tiene que **cuidar de no
  romper la jaula sin querer**: estando cerca, las habilidades que enfocan
  enemigos van a intentar destruirla.
- Y al revés, es **útil**: la jaula tiene mucha vida, así que ayuda que algo más
  que el jugador le pegue.

### Qué le hace daño a la reja

Hay un bug acá: **las flechas explosivas no le hacen daño y deberían**. Hay que
revisar qué otros tipos de flecha deberían poder dañar una reja de hierro, y que
esas flechas sirvan también para liberar al gato.

---

## 8.7 Flechas de luz (IMPLEMENTADO)

Un tipo de flecha nuevo. Doradas y brillantes, como hechas de luz.

> **CAMBIO SOBRE LA IDEA ORIGINAL.** La primera version decia que iban
> explotando y danando. Se reemplazo por algo bastante mejor: **no hacen dano,
> CONVIERTEN**. Todo enemigo que toquen —de frente o con la explosion de luz del
> final— cambia de bando: curado al 100%, con el **triple** de vida, dano y
> velocidad, barra de vida **verde**, y peleando contra todo enemigo **incluidas
> las Grietas**.
>
> Es, medida por lo que le hace a una pelea, la flecha mas fuerte del juego — y
> no resta un solo punto de vida. Un enemigo muerto es una amenaza menos; uno
> convertido es una amenaza menos MAS una unidad propia, y ademas los enemigos
> que quedan tienen que repartirse entre el jugador y ella. Por eso sale tan
> poco como la de Vortice.
>
> La conversion es **irreversible y sin duracion**: un aliado temporal obligaria
> al jugador a llevar la cuenta de cuanto le queda a cada uno, que es la clase de
> contabilidad que este juego evita.

- **Atraviesan enemigos sin límite** hasta topar con una pared, y ahí **explotan
  una última vez** en luz, convirtiendo tambien a los que esten alrededor.
- **No tienen gravedad.**
- **No las afecta la intensidad del disparo**: aunque el jugador suelte el arco
  sin cargar, la flecha sale igual de fuerte.

### Lo que no se explica

Esto último **no se le cuenta al jugador**. La idea es que lo intuya solo: que
descubra que con estas flechas no hace falta cargar el arco al tope y que
siempre funcionan igual.

Es el mismo criterio que la habilidad de 8.3: el juego premia al que se da
cuenta, no al que lee un cartel.

---

## 8.8 Habilidad especial: la Cobra (IMPLEMENTADO)

> **Hecho.** Vive en `CobraAbility` (el rito), `CobraCompanion` (la compañera),
> `CobraVenom` (el escupitajo), `MusicNote` + `MusicNoteSpriteFactory` (las notas)
> y `CobraSpriteFactory` (el dibujo). Mas el registro de siempre: tipo de
> habilidad, progreso, mejora de 5 niveles a 50 el primero, icono, fila de HUD y
> entrada al sorteo de cofres.
>
> **Tres decisiones que no estaban escritas y hubo que tomar:**
>
> - **La serpiente encantada es INMUNE AL JUGADOR desde la primera nota.** Sin
>   eso, un flechazo perdido a mitad del rito mataria justo a la que el jugador
>   acaba de elegir — el peor final posible para algo que acaba de decidir.
> - **Solo puede haber UNA Cobra a la vez.** Usar la habilidad con una viva
>   avisa en vez de encantar otra: con varias, la pantalla se llena de aliadas
>   dando saltos y deja de verse quien es quien.
> - **Al morir se destruye sola.** Quien destruia el objeto al morir era
>   `GoblinAI`, y la conversion lo elimina: sin esto la Cobra muerta quedaba
>   tirada para siempre con la barra en cero.



Una compañera independiente, en la línea del Vampiro: acompaña al jugador y lo
defiende. Dibujada y animada por código.

### Cómo se mueve

El pedido explícito es que el movimiento se vea **antinatural, como si tuviera
muchos reflejos**: rápida, escurridiza y caótica al mismo tiempo.

En concreto:

- Sigue al jugador pero **no se para siempre a la misma distancia**: se detiene
  cerca, en un punto al azar, y vuelve a moverse.
- **Se aleja de los enemigos** que entran al rango cercano al jugador, en vez de
  ir a encontrarlos.
- Su ataque es **a distancia**: escupe veneno a los enemigos cercanos.

Lo que hace que esto se lea como reflejos y no como nerviosismo es que los
cambios de dirección sean **bruscos y las pausas largas**: quieta, quieta, y de
golpe en otro lado. Una interpolación suave entre puntos al azar se ve como una
mosca, no como una cobra.

### Vida, daño y mejoras

- **Se puede dañar** y tiene **vida visible**.
- Es **mejorable**: 5 niveles, el primero cuesta **50**.
- **No muere fácil.** Al bajar al **30% de vida** usa su "refugio": se esconde
  **dentro del jugador** y **regenera vida**. Mientras regenera, el botón de la
  habilidad en el HUD se muestra **como si estuviera cargando su cooldown**, y
  vuelve a estar lista recién cuando la cobra llega al 100%.
- **Solo muere** si un único ataque le quita toda la vida de una.

### La activación, paso a paso

Esta habilidad no se invoca: se **doma** una serpiente enemiga que ya esté en el
mapa.

1. La habilidad está lista, con la animación de "ya no tiene cooldown".
2. El jugador la activa **sin ninguna serpiente enemiga cerca**: salta un
   mensaje de alerta avisando que la habilidad se usa cuando hay una serpiente
   cerca.
3. El jugador ve una serpiente, se acerca y presiona la habilidad: salen **notas
   musicales** del jugador, **de a una**, como si estuviera tocando un
   instrumento (cuando haya sonido, será una flauta). Las notas vuelan hasta
   estrellarse contra la serpiente más cercana. **El objetivo se fija en la
   primera nota y ya no cambia**: todas las notas tienen que chocar contra esa
   misma serpiente.
4. Mientras tanto la serpiente **deja de moverse** y se vuelve **inmune a los
   ataques del jugador** — desde la primera nota ya cuenta como del equipo.
5. Al recibir las N notas **se convierte**: cambia el sprite a cobra, la barra de
   vida a **verde**, y empieza a atacar enemigos como se describió arriba.

### El ritmo y el dibujo de las notas

Todo el proceso tiene que durar **2 a 3 segundos como mucho**. Es una habilidad
de combate, no una cutscene.

Las notas se mueven **en onda**, girando de izquierda a derecha como si fueran
bailando por el aire. El movimiento es la mitad del efecto: notas que viajan
derecho no se leen como música.

---

## 8.9 Ataque de horda: los enemigos rojos se queman

Los enemigos rojos del ataque de horda tienen que **arder**.

- Llevan **partículas de fuego encima**, como si se estuvieran quemando. Tiene
  que verse **exagerado y muy notorio** — no tanto como para tapar al enemigo,
  pero sin duda de que están en llamas.
- Al morir **dejan rastros de fuego** donde murieron y en los alrededores.

### Por qué esto cambia cómo se pelea

No es un efecto visual: es una regla nueva de posicionamiento.

- **El fuego se contagia al jugador** y lo quema, así que **no se los puede
  tocar**.
- Eso saca de la mesa la táctica de **taparlos con el cuerpo** para que no
  pasen: hay que mantenerse lejos.
- Y al morir, las llamas que explotan alrededor pueden alcanzar **al jugador o a
  sus Centros de Energía**, así que además hay que elegir **dónde** matarlos.

Esto último es lo más interesante del cambio: convierte "matar al enemigo rojo"
en una decisión con lugar, no solo con momento.

---

## 8.10 Tienda: las filas bloqueadas no muestran pips (IMPLEMENTADO)

Una fila bloqueada hoy muestra "Bloqueada" **y además los pips de nivel**, y los
pips confunden: sugieren que la mejora tiene niveles disponibles cuando todavía
ni existe para el jugador.

Mientras esté bloqueada, **solo el texto "Bloqueada"**. Los pips aparecen recién
cuando la habilidad se desbloquea.

---

# 9. El giro: *I wanna save my cat* y los dos jugadores (anotado 2026-10-15)

> **ESTO ES LA IDEA BASE Y NADA MÁS.** Se anota ahora para no perderla y para
> que las próximas decisiones no la contradigan sin querer. **No se empieza
> hasta terminar todos los pendientes y bugs hasta el nivel 1**, y mientras
> tanto se sigue trabajando con **un solo jugador**. Falta pulir casi todo: el
> tutorial, los diálogos, el equilibrio y las posibilidades que abre.

Esta sección **reemplaza el marco** de 7.4 (*I wanna save my princess*). El
descenso, las luces, las grietas, los Centros y la torre que se cae siguen
igual: lo que cambia es **a quién se va a rescatar y quién te acompaña**.

## 9.1 El cambio de lore

**El título pasa a ser *I wanna save my cat*.**

- **Abajo está preso tu gato, y es al único que hay que rescatar.** Se lo
  secuestraron. Esa es toda la misión.
- **La princesa ya no está abajo: está contigo desde el principio.** No es un
  objetivo, es la acompañante.
- En el tutorial, **quien cae en paracaídas contigo ya no es el gato sino la
  princesa**. Es ella quien te explica lo que pasó y cuál es la misión.

### Por qué el cambio mejora la historia

En 7.4 el jugador bajaba a rescatar a dos desconocidos y el gato era el que
daba el tutorial y se quedaba arriba. El vínculo con los prisioneros había que
dárselo por escrito.

Al invertirlo, el vínculo ya existe antes de empezar: **es tu gato**. Y los
gatitos enjaulados que ya hay repartidos por los pisos dejan de ser un detalle
de ambientación y pasan a ser la amenaza — cada jaula es una vista previa de lo
que le puede estar pasando al tuyo. Eso no hay que explicarlo, se entiende solo.

El resto del lore aguanta el cambio sin tocarse: sigue habiendo torre, sigue
descendiéndose, siguen las grietas, y el Centro de Energía sigue siendo el
narrador del nivel 1 en adelante (7.6).

## 9.2 La decisión de la princesa, que es el interruptor del segundo jugador

Después de explicar la misión, **la princesa decide**: se queda esperando en el
techo, o baja contigo.

Y acá está lo bueno de la idea: **esa decisión es lo que activa el modo de dos
jugadores.** No hay un menú de "1 jugador / 2 jugadores" — hay un personaje
decidiendo si te acompaña al peligro.

- **"Me quedo"** → la partida sigue como hoy, un solo jugador.
- **"Bajo contigo"** → aparece el **segundo jugador**, local, que maneja a la
  princesa.

Por qué vale la pena hacerlo así y no con un menú:

- **El modo cooperativo deja de ser una opción técnica y pasa a ser un momento
  de la historia.** La misma pregunta sirve para las dos cosas.
- **Justifica que la princesa pelee.** Si fuera un menú, habría que explicar por
  qué de pronto hay dos personajes; así el jugador la vio decidirlo.
- **Deja la puerta abierta a que la decisión tenga peso.** Bajar acompañado
  debería costar algo — ella corre el mismo peligro que tú.

## 9.3 Los controles del segundo jugador

**Local, en el mismo teclado**, con teclas distintas de las del jugador 1.

El problema conocido: **el jugador 1 ya usa el mouse** para apuntar y disparar,
y no hay un segundo mouse. Por ahora el jugador 2 va **solo con teclado** —
moverse con un grupo de teclas y atacar/apuntar con otro.

Eso se arregla después. Las salidas posibles, para cuando toque:

- Soporte de **gamepad** para el jugador 2 (lo más natural, y Unity ya lo
  resuelve).
- Apuntado **relativo a la dirección en la que camina**, sin mouse, como un
  twin-stick de un solo stick.
- Invertir quién usa qué según quién se conectó primero.

No hace falta decidirlo ahora. Lo único que hay que tener presente mientras
tanto es **no atar nada nuevo al mouse de forma que no se pueda duplicar
después**.

## 9.4 Qué hay que revisar cuando esto se empiece

Lista para la futura sesión, no para ahora:

- **El tutorial entero.** Hoy está escrito para el gato (7.7): el paracaídas, la
  sombra, los diálogos, el regalo del Centro de Energía, la pregunta de "¿por
  qué no ir solo?". Esa pregunta en particular pasa a tener otro sentido, y
  puede que mejor.
- **`TutorialCat` y `CatDialogue`** pasan a ser la princesa. El nombre interno
  puede quedarse (mismo criterio que con el "vampiro" que terminó siendo un
  marcianito verde): renombrar archivos no mejora el juego.
- **El gato preso del final** y las jaulas de los pisos (8.6) ahora apuntan a lo
  mismo, así que conviene que se parezcan.
- **Todo lo que hoy asume un solo jugador**: la cámara, la muerte y el reintento,
  la tienda, las habilidades, los objetivos de los enemigos, el Centro de
  Energía que sigue al jugador, la pantalla de Game Over.
- **Qué pasa si uno de los dos muere.** Es la pregunta más importante del modo y
  conviene no improvisarla.

---

# 10. Ronda de ideas del 2026-10-15 (lo grande, para pensar antes de tocar)

> Lo que entra acá es lo que **cambia el juego**, no lo que arregla un detalle.
> Los bugs y los ajustes chicos de la misma tanda se hicieron directo y están en
> `AJUSTES.md`.

## 10.1 Ataque de Grieta nuevo: lluvia y después ventisca helada (IMPLEMENTADO 2026-10-17)

Un ataque en **dos tiempos**, que es lo que lo separa de los que ya hay (7.1).
Todos los actuales son un solo golpe; este es una situación que cambia mientras
pasa.

**Primer tiempo — la lluvia.** Moja el piso en un área **mucho mayor** que
cualquier otro ataque. Lo importante no es el daño: es que **molesta la vista**.
La pantalla se ve como una cámara mojada — gotas en el lente, la imagen
distorsionada. El jugador puede seguir peleando, pero peor.

**Segundo tiempo — la ventisca.** Cuando para de llover llega el frío y
**convierte toda esa agua en hielo resbaladizo**, con el mismo comportamiento
que ya tiene la nieve (`SnowField`, factor de resbalón por celda).

### Por qué la combinación vale más que las dos partes

El ataque *castiga quedarse quieto*: mientras llueve, moverse es incómodo porque
no ves bien, así que el instinto es esperar a que pase — y justo esperar es lo
que te deja parado sobre el hielo cuando llega. Es el primer ataque del juego
que te hace tomar una decisión **durante**, no reaccionar después.

### Lo que había que resolver, y cómo quedó

**El shader no valía.** El proyecto usa el pipeline built-in y no tiene ni un
shader propio: el primero traería su material, su archivo y su riesgo de no
compilar en algún equipo, todo para una distorsión que a esta escala de pixel art
casi no se notaría. Se hizo con dos capas de `Image` (`RainOverlay`), que son dos
cosas distintas a propósito: **rayas que caen** (dicen "llueve") y **gotas
QUIETAS pegadas al lente** (las que de verdad molestan la vista, que es lo que el
ataque busca). Va debajo del HUD, igual que la lluvia de gatitos.

**Cuánto hielo queda: `freezeFraction`, en 0.55.** Solo esa parte del agua se
congela, sorteada celda por celda, así que quedan **placas sueltas con piso seco
entre medio** — un campo que se cruza con cuidado en vez de una pista de
patinaje. El resto del agua se seca. Y el hielo dura menos que una tormenta de
nieve, justamente porque el área es muchísimo más grande.

**El estado "mojado" no hace nada mecánicamente**, como sugería el plan: es el
aviso. Si el agua también resbalara, el segundo tiempo dejaría de ser una
sorpresa y sería "más de lo mismo".

**Y el hielo reusa `SnowPatch` entero**, teñido de celeste: el resbalón, el
registro en `SnowField` y el derretido en tres estados vienen gratis. Reusar
también el DIBUJO es deliberado — lo que importa del hielo es que resbala, y eso
el jugador ya lo aprendió con la nieve.

## 10.2 El gato rescatado te atrapa antes de caer al hueco (IMPLEMENTADO 2026-10-17)

Si el jugador se cae por un hueco **teniendo un gato liberado** (`TrappedCat`),
el gato **no deja que caiga**: al **75% de la animación**, justo antes del punto
sin retorno, usa una velocidad imposible para ponerse debajo y sacarlo.

Con un diálogo **no invasivo** diciéndole que no se preocupe, que lo tiene bajo
control.

### Por qué esto es más que un salvavidas

Hoy liberar al gato es una ventaja medible (ayuda a pelear) y nada más. Esto lo
convierte en un **vínculo**: el gato que soltaste te saca de la muerte. Y le da
un peso real a la decisión de liberarlo que ninguna estadística le iba a dar.

El momento importa: **al 75%**, no al principio. Tiene que verse que te estabas
cayendo de verdad.

### Lo que había que resolver, y cómo quedó

Las dos preguntas abiertas (¿una vez o siempre? ¿qué le pasa al gato después?)
**se contestaron con la misma regla**: el rescate **adelanta la despedida del
gato**.

- **Una sola vez por gato**, y sale gratis de la regla del costo: el gato se va,
  así que no hay segundo rescate que limitar.
- **Cuesta la escolta entera.** Dura entre 30 y 180 segundos, así que el jugador
  normalmente pierde la mayor parte de su powerup. El rescate se paga con lo que
  le quedaba al gato por darte, que es lo que "gastarse en salvarte" significa.
- **Las caídas siguen dando miedo**, que era el riesgo: tener red de seguridad
  cuesta tener un gato suelto, y tenerlo suelto es exactamente lo que acabás de
  perder. Si querés otra, hay que romper otra jaula.
- **No rescata si ya estaba despidiéndose** (cargando energía o reventando en
  monedas): ahí no le queda escolta que adelantar, así que sería gratis.

Al 75% de la caída, como se pidió. Y en LAVA pasa igualmente, aunque esa caída
dura dos décimas y el rescate es casi instantáneo: la regla que el jugador
aprende es "el gato no te deja caer", y tener que recordar que en lava sí te deja
sería una excepción sin ningún motivo visible.

Ver `TrappedCat.TryHoleRescue` y `HoleFallHazard.TryCatRescue`.

## 10.3 Habilidad especial nueva: el desvío (IMPLEMENTADO 2026-10-17)

Una habilidad que **se activa sola** cuando se cumplen las condiciones, sin
cooldown y sin botón: *el arquero extiende el brazo cuan largo es y desvía el
ataque*.

Es la primera habilidad **defensiva** y la primera **automática** del juego — las
demás se aprietan. Se aprende igual que el resto (cae de una caja al azar).

### Lo que había que definir, y cómo quedó (las cuatro como las proponía el plan)

- **Qué desvía:** solo `EnemyProjectile` — la bola del Vampiro, la del Goblin de
  Fuego y la ráfaga de los jefes. Nada de meteoritos ni avalanchas: son ataques
  de ÁREA y desviar un área no quiere decir nada.
- **La condición:** dentro de un cono de 55 grados a cada lado de hacia dónde
  mirás, y a 1.6 de distancia. Los tiros por la espalda te pegan enteros, que es
  lo que impide que sea un escudo permanente.
- **Lo desviado vuelve Y CAMBIA DE BANDO.** Se le da vuelta la dirección (que es
  por donde vino, o sea hacia quien lo tiró — estos proyectiles no persiguen, así
  que no hace falta guardar al tirador) y se lo marca con `MarkAsFiredByAlly`,
  que ya existía para los enemigos convertidos por la Flecha de Luz. La habilidad
  pasa de "no te pegan" a "convertís su ataque en tu ataque".
- **Cómo se ve:** una línea que sale del jugador hasta el punto de contacto, crece
  de golpe y se apaga en un cuarto de segundo, con chispazo en la punta
  (`DeflectArmFx`). Es una línea y no cuadros de animación nuevos porque el
  jugador tiene sprites a mano para cuatro direcciones: un brazo estirado serían
  ocho dibujos nuevos, y una línea funciona en cualquier ángulo.

**Sin mejora propia**, a propósito: lo único que la haría más fuerte sería ampliar
el cono o el alcance, y las dos cosas la acercan al escudo permanente que la
condición evita.

**Detalle de implementación que no era obvio:** estos proyectiles NO tienen
collider (son ellos los que preguntan a quién tocaron), así que para la física no
existen y `OverlapCircle` no los encuentra. `EnemyProjectile` ahora lleva una
lista estática de los vivos y un buscador `FindDeflectable`, del mismo estilo que
los de `Targetable`.

## 10.4 La Rata, de enemigo débil a enemigo molesto

Hoy la Rata es "el goblin pero más rápido y más débil". El pedido es que se
comporte como **una rata de verdad metida en tu casa**: imposible de agarrar.

### Movimiento

- **Zigzag** al perseguir, no línea recta. Si el jugador está abajo, que cruce de
  izquierda a derecha mientras se acerca.
- **Esquiva**: cuando el jugador se acerca, o cuando le viene un ataque dirigido,
  se sale del camino.
- **Cooldowns de esquive aleatorios** — si fueran fijos, el jugador aprende el
  ritmo y deja de ser impredecible, que es lo único que esta enemiga aporta.
- **Más cantidad.** Una rata molesta; un montón es una situación.

### Tamaños por ronda

Tres tamaños, sorteados dentro de un rango que **sube con la ronda**: las
primeras son chicas, las de rondas altas son grandes. Las grandes pegan más.

Es la forma más barata de que un mismo enemigo siga diciendo algo nuevo en la
ronda 10, sin inventar una rata nueva.

### La respuesta del jugador: la trampa "Raticida"

Una compra de tienda nueva — un **humo verde** que:

- **Solo daña ratas**, y lento.
- Las deja **envenenadas** si logran salir.
- Mientras están adentro, **su única prioridad es salir** — se olvidan de su
  objetivo.
- Si su objetivo está ADENTRO del humo, se quedan dando vueltas **caóticamente
  cerca del borde**, esperando a que salga, y esquivando los ataques que les
  tiren desde adentro.

Esa última parte es la que la hace interesante: el humo no las mata, las
**administra**. Y le da al jugador una herramienta que resuelve exactamente un
problema, que es mejor que una que hace daño genérico.

### Por qué esto va al plan y no se hace de una

Cambia el pathfinding de un enemigo que **comparte `GoblinAI` con todos los
demás** (Serpiente, Tortuga, Goblin, jefes). Un zigzag mal puesto ahí se lo
comen todos. Probablemente necesite ser un componente aparte que pida desvíos
sobre el camino ya calculado, no un cambio adentro de `GoblinAI`.

## 10.5 Habilidad del Cetro: persuasivo (IMPLEMENTADO 2026-10-17)

**El efecto quedó definido así: levantás el cetro y los enemigos de alrededor se
arrepienten y se vuelven a su Grieta por unos segundos.** Después se les pasa y
vuelven.

### Qué decidió el diseño

Lo que cerró la decisión fue mirar qué herramienta le FALTA al juego:

- **Cambiar de bando ya existe** y es la Flecha de Luz: permanente, sobre uno
  solo, con el triple de estadísticas.
- **Congelar ya existe**: los deja clavados al lado tuyo. Lo que compra es una
  ventana para PEGAR.
- **Lo que no existe es sacárselos de encima.** Ninguna habilidad te da espacio.

Así que el Cetro es el primer botón de **"que se vayan"** del juego, y eso es
exactamente lo que "persuasivo" quiere decir: no los matás, no los convertís —
los convencés de que mejor se van.

Se siente distinto de congelar, que es su vecino más cercano: **congelar premia
quedarse y aprovechar; el Cetro premia necesitar aire.** Son dos respuestas a dos
aprietos distintos.

Y **premia usarlo sobre una multitud**: contra un enemigo suelto es casi un
desperdicio, contra ocho encima tuyo te salva la ronda. Eso le da a "cuándo lo
aprieto" una respuesta de verdad, que es lo que la Flecha de Luz —mejor siempre
contra el más fuerte— no tiene.

### Lo que NO hace

**No esquiva ataques al detectar enemigos cerca.** El plan lo preguntaba, y esa
idea ya tiene mejor casa: es el Desvío (10.3), automática y defensiva de
nacimiento. Meterle esquive al Cetro sería dos habilidades en una y les quitaría
claridad a las dos.

### Por qué salió barato

**Reusa el miedo que ya estaba escrito.** `GoblinAI.BeginRetreat()` y
`CancelRetreat()` existen desde que los enemigos vuelven a su portal cuando el
jugador muere (`WaveManager.RetreatAll`), así que la huida ya estaba probada
entera — el pathfinding de vuelta, la animación, el soltar el objetivo. Esta
habilidad **no tocó una línea de la IA**, que es la parte más delicada del juego.

Activa, con tecla **C** y cooldown de 22s. Sin mejora propia.

## 10.6 Movimiento sobre la cuadrícula (IMPLEMENTADO 2026-10-17)

> **NO es Tibia.** El planteo original (paso, pausa, siguiente paso) quedó
> descartado por el usuario. Lo que se quiere es **caminar fluido**, sin
> sensación de turnos, pero con el movimiento **sobre los rieles de la
> cuadrícula**: solo en X, solo en Y, y en diagonal únicamente con dos teclas a
> la vez. Y que al soltar las teclas el cuerpo **siempre termine centrado en una
> casilla**. Para el jugador Y para los enemigos.
>
> Esta sección es el análisis que se pidió ANTES de tocar código. **Abajo, en
> "Qué se implementó", está lo que quedó hecho y lo que sigue abierto.**

### Lo que el proyecto ya tiene a favor (y es más de lo que decía la versión vieja de esta sección)

La versión anterior decía que esto era "reescribir `GoblinAI` entero". **Eso es
falso, y conviene saberlo antes de presupuestar nada:**

- **La celda mide exactamente 1 unidad de mundo** (`Grid.m_CellSize` en la
  escena). O sea que celda y unidad son lo mismo: no hay conversiones raras.
- **El A* ya devuelve CENTROS DE CELDA como waypoints**
  (`GridPathfinder.cs`, `path.Add(CellCenter(grid, current))`). Los enemigos ya
  caminan de centro a centro. Lo único que los saca del riel son tres cosas
  puntuales, no su arquitectura: la mezcla de la fuerza de separación, la
  tolerancia `waypointReachedDistance` (que les deja cortar las esquinas), y
  `RatAgility`.
- **El A* ya es de 8 direcciones y ya prohíbe cortar esquinas**: para una
  diagonal exige que las dos celdas ortogonales estén libres (`sideA`/`sideB`).
  Esa regla, que un juego de grilla necesita sí o sí, ya está escrita.
- **Todo lo que se coloca ya está alineado a la grilla**: trampas de pinchos,
  Barricadas, la Reja de Hierro, los huecos, los Centros.

### Las medidas reales, que es de donde salen las implicaciones

| Cosa | Tamaño en el mundo | ¿Entra en una celda de 1x1? |
|---|---|---|
| Jugador (BoxCollider) | 0.773 x 0.773 | sí, ocupa el 77% |
| Goblin / Espada / Fuego | diámetro 0.64 | sí |
| Rata | 0.60 | sí |
| Tortuga / Serpiente | 0.44 | sí |
| Vampiro | 0.39 | sí |
| **Jefe de Grieta** | **hasta 1.28** | **NO** |

Velocidades: el jugador va a **5 celdas por segundo** (`moveSpeed: 5`), o sea
0.2s por celda. La rata de la última ronda, a 3.92.

---

## Las implicaciones

### 1. Un solo cuerpo por casilla = como mucho CUATRO atacantes, no ocho

La intuición del usuario es correcta y el número es más fuerte de lo que parece.
`attackRange` del Goblin es **exactamente 1.0**. Una celda ortogonal está a
distancia 1.0 (entra), pero **una diagonal está a 1.414 (NO entra)**. Así que con
un cuerpo por celda, solo los 4 vecinos rectos pueden pegarte.

Hoy, en cambio, la separación entre enemigos es de radio 0.5, así que en un
anillo de radio ~1 alrededor del jugador caben del orden de **8 a 12 cuerpos**,
todos dentro de alcance.

**Es la mayor consecuencia de balance de todo el cambio.** La última ronda tira
**76 enemigos** (25 goblins + 12 ratas + 10 serpientes + 9 vampiros + 8 de fuego
+ 7 de espada + 5 tortugas). Pasar de ~10 atacantes simultáneos a 4 divide por
dos y media el daño entrante en una turba, y eso vuelve trivial una ronda
calibrada para la turba.

Hay perilla para corregirlo: subir `attackRange` a 1.5 incluye las diagonales y
vuelve a 8 atacantes; o se deja en 4 y se sube el daño por golpe. Pero es una
decisión de balance que hay que tomar a propósito, no algo que se acomode solo.

### 2. Los otros 72 tienen que hacer FILA, y esa es la parte difícil de verdad

Con un cuerpo por celda, las celdas alrededor del jugador pasan a ser un recurso
escaso, y eso obliga a algo que el juego hoy no tiene: **reserva de casillas.**
Cada enemigo tiene que pedir su próxima celda antes de entrar y liberar la que
deja.

Sin eso hay bloqueo mutuo garantizado: en un pasillo de 3 de ancho (el mínimo que
genera el nivel), dos enemigos que quieren la misma celda se frenan los dos y no
se mueve ninguno. Y la cola no es un detalle: son 76 cuerpos queriendo llegar a 4
casillas.

Esto es **el trabajo real del cambio**, y además es donde van a salir los peores
bugs (enemigos congelados para siempre, dos cuerpos en la misma celda después de
un empujón). Hoy ese problema lo resuelve `separationRadius`/`separationWeight`,
que es una fuerza blanda: nadie se bloquea porque nadie es dueño de nada.

### 3. Las zonas abiertas dejan de ser más peligrosas que los pasillos

Hoy en campo abierto la turba te ENVUELVE, y en un pasillo te enfrenta de a
pocos. Esa diferencia es lo que le da sentido a que el generador haga zonas de 7
a 11 celdas y pasillos de 3 a 5.

Con 4 atacantes como tope, **toda pelea se parece a una pelea de pasillo**. El
nivel pierde una de sus dos texturas, y la generación procedural pierde parte de
su gracia.

### 4. Los jefes no caben

`lastStandSizeMultiplier` va de 1.6 a 2 sobre un goblin que ya está en escala 2:
el collider del jefe llega a **1.28 de diámetro contra una celda de 1.0**. Tres
salidas, y las tres cuestan:

- **Que ocupe 2x2 celdas.** Es lo correcto, y es bastante más trabajo: la reserva
  de casillas pasa a tener que manejar cuerpos de varias celdas.
- **Achicarlo para que entre.** Barato, pero el tamaño ES la presencia del jefe.
- **Dejarlo libre, fuera de la grilla.** Lo más barato, y se va a ver roto al lado
  de súbditos que caminan en rieles.

### 5. El Vampiro casi no se entera, y eso está bien

`attackRange` 5.5 y `retreatDistance` 3: se queda lejos y dispara. Sus
proyectiles son continuos y pueden seguir siéndolo. Los enemigos a distancia son
los que menos sufren el cambio — lo que significa que **su peso relativo en el
juego sube solo**, porque los de cuerpo a cuerpo se debilitan y ellos no.

### 6. El jugador sale ganando dos veces, y la segunda es menos obvia

La primera es el tope de 4 atacantes. La segunda: **el jugador apunta libre (con
el mouse, a cualquier ángulo) mientras los cuerpos enemigos quedan en rieles.** Un
goblin caminando sobre un riel es un blanco de predicción trivial — se tira la
flecha adelante y se acierta siempre. Hoy, un enemigo que te rodea en curva es
mucho más difícil de adelantar.

Sumadas las dos, el cambio es un buff grande al jugador aunque nadie toque un
número de daño.

### 7. Todo lo que empuja sigue siendo continuo, y hay una salida barata

Escriben posición en cualquier ángulo: knockback de cada golpe, avalancha
(`ApplyCarry`), vórtice, Dash, la embestida del jefe, el teletransporte del jefe,
la aparición de los enemigos (`EnemySpawnLaunch`), la caída por el hueco, y la
daga empujando al Centro de Energía.

**No hace falta reescribir ninguno.** Alcanza con que la regla sea *"cuando nada
te está empujando, estás en la grilla"*: el empujón mueve libre, y al terminar el
cuerpo se re-centra en la celda más cercana. Es baratísimo y salva todas esas
mecánicas.

El precio: la grilla **no es invariante**. Hay instantes fuera de ella, y durante
un empujón se puede violar el "uno por celda" (dos cuerpos metidos en la misma
casilla). La reserva de casillas tiene que tolerar eso sin romperse.

### 8. La nieve resbala, y resbalar es continuo por definición

Hoy la nieve no te frena: te quita respuesta (`iceAccelerationMin/Max`), así que
cambiar de dirección te lleva de largo. Sobre rieles eso se traduce a **"te pasás
N casillas de donde soltaste"**. Sobrevive, pero hay que reescribirlo como
sobrepaso discreto en vez de inercia.

### 9. La Rata es la única baja real, y se acaba de hacer

`RatAgility` es, textualmente, "lo que vuelve inatrapable a una rata no es la
velocidad: es que no se la puede predecir". Zigzag continuo, cortes de fase al
azar y escapes laterales. **Sobre rieles el zigzag se vuelve un vaivén de una
celda a izquierda y derecha**: perfectamente legible, y perfectamente fácil de
acertar. La rata que se diseñó esta semana deja de funcionar y hay que
rediseñarla.

### 10. El bug de las paredes como mecánica se pelea con la grilla

En Trepar Paredes (8.3) el jugador está DENTRO de celdas de pared, que son no
caminables. Si el movimiento en grilla pregunta "¿esta celda es caminable?" antes
de cada paso, ahí se queda clavado para siempre. Hay que suspender el modo grilla
mientras `WallWalkState.IsActive`.

### 11. La latencia al girar es lo que más riesgo tiene de sentirse mal

Sobre rieles, cambiar de horizontal a vertical solo puede pasar en un centro de
celda. A 5 celdas por segundo eso es **hasta 0.2s de demora en cada giro**. No es
un bug, es la consecuencia directa de la regla — y es lo primero que se va a
sentir raro.

Tres mitigaciones, y ninguna es gratis:

- **Buffer de input**: se guarda la tecla y el giro sale en el próximo centro. La
  demora sigue existiendo pero es predecible. Es lo que hacen los juegos de
  grilla que se sienten bien.
- **Dejar girar en el acto** y curvar hacia el riel nuevo. Se siente mejor y rompe
  "siempre sobre la cuadrícula".
- **Celdas más chicas** (media celda de paso). Baja la demora a 0.1s pero rompe la
  correspondencia con el tilemap, que es justo lo que hace barato todo lo demás.

### 12. "Siempre termina centrado" tiene un detalle que define el feeling

Al soltar las teclas a mitad de casilla, el cuerpo tiene que seguir hasta el
centro. **Ese deslizamiento final hay que hacerlo a velocidad plena, no
frenando**: si desacelera, aparece exactamente la sensación de "paso, pausa,
paso" que se descartó. Y si el jugador suelta y aprieta la dirección CONTRARIA a
mitad de camino, hay que dejarlo volver sin terminar la casilla, o se siente
pegajoso.

### 13. Los enemigos van a verse más robóticos

Hoy cortan las esquinas por la tolerancia de waypoint. Sobre rieles doblan en
ángulo recto. Se lee distinto: más legible y más predecible (lo cual ayuda al
jugador, ver implicación 6), pero también más de autómata y menos de bicho.

---

## Qué tan difícil es

| Pieza | Costo | Por qué |
|---|---|---|
| Jugador sobre rieles | **Bajo** | Un archivo (`PlayerController`), ~1 rama nueva en `FixedUpdate`. Lo difícil no es el código, es calibrar el feeling (implicaciones 11 y 12). |
| Enemigos sobre rieles | **Bajo-medio** | El A* ya da centros de celda. Es sacar la mezcla de separación, cerrar la tolerancia de waypoint y apagar el zigzag de la rata. NO es reescribir `GoblinAI`. |
| **Un cuerpo por celda** | **ALTO** | Grilla de ocupación + reserva de la próxima celda + resolución de bloqueos + tolerar los empujones que violan la regla. Acá van a salir los bugs peores. |
| Jefes que no caben | **Medio** | Cuerpos de 2x2 en la reserva, o decidir achicarlos. |
| Nieve y Rata | **Medio** | Dos rediseños, no dos ajustes. |
| **Rebalanceo** | **El más caro, y no es código** | 7 rondas x 7 tipos de enemigo de cantidades, vida y daño están calibradas para una turba que te envuelve. El tope de 4 atacantes invalida esa calibración, y no hay forma de verificarla sin jugar. |

**Lo mecánico son dos o tres sesiones enfocadas. El rebalanceo es el costo real.**

---

## Recomendación: partirlo en dos decisiones que hoy están pegadas

**"Moverse sobre rieles" y "un cuerpo por celda" son dos cosas distintas**, y
mezclarlas es lo que hace que esto parezca imposible. Se pueden tener rieles sin
ocupación exclusiva: los enemigos caminarían por la cuadrícula y se seguirían
apretujando con la fuerza de separación de siempre.

Orden propuesto:

1. **El jugador sobre rieles, con tecla para alternar en vivo.** Es barato,
   reversible, y es justamente la mitad que hay que SENTIR para poder opinar.
   Nada de balance se toca.
2. **Los enemigos sobre rieles, sin ocupación exclusiva.** También barato. Acá ya
   se ve si el conjunto se lee bien o se ve de autómatas (implicación 13).
3. **Recién entonces, un cuerpo por celda** — con el rebalanceo que arrastra, y
   decidiendo antes qué pasa con los jefes.

Si el paso 1 no se siente bien, los pasos 2 y 3 no hay que hacerlos, y eso se
averigua en una sesión en vez de en seis.

---

## Qué se implementó (2026-10-17)

El usuario eligió una combinación: **los pasos 1 y 2 sí, el 3 no.** O sea rieles
para jugador y enemigos, **sin ocupación exclusiva** (varios cuerpos pueden
compartir casilla), y alcance de cuerpo a cuerpo a **1.5** para que las
diagonales cuenten.

### Se elige al empezar la partida

`GridMovementPrompt`, un clon de `DifficultyPrompt` en el mismo estilo, que sale
**justo después** del cartel de dificultad. Dos modos: **Libre** (recomendado, el
de siempre) y **Cuadrícula**.

`GridMovementMode` guarda la elección. Es de la PARTIDA: sobrevive a la tecla R,
viaja en el guardado (`SaveSlots`) y se borra con "Empezar de Nuevo". Un save
viejo —donde el campo no existía— vuelve en Libre y pregunta una vez.

**Libre es el punto cero**: todo el código nuevo está detrás de
`GridMovementMode.OnRails`, así que en modo Libre el juego se comporta
exactamente como antes.

### Lo barato salió de que el juego ya era una grilla

`GridRails` es toda la matemática compartida (centro de celda, si un paso está
libre, cómo recortar una dirección a los ejes). Y el A* ya devolvía centros de
celda como waypoints, así que **el lado de los enemigos fueron dos cambios en
una sola función**: no mezclar la separación y apagar el zigzag de la Rata.

### El jugador: la regla que define el feeling

**Nunca frena.** Si suelta las teclas a mitad de casilla, el cuerpo sigue a
velocidad plena hasta el centro; si llega con una tecla apretada, arranca la
casilla siguiente en el mismo cuadro. Desacelerar al llegar habría producido el
"paso, pausa, paso" que se descartó.

Dos concesiones para que no se sienta pegajoso:

- **Marcha atrás inmediata** a mitad de paso: el destino pasa a ser la celda de
  origen, sin esperar a terminar la actual.
- **Diagonal que no entra, se parte**: arriba+derecha contra una pared a la
  derecha sigue avanzando hacia arriba.

### Lo que NO hubo que reescribir

Empujones, avalancha, vórtice, Dash, embestida y teleport del jefe, la daga sobre
el Centro: **ninguno sabe nada de la grilla**. La regla es *"cuando nada te está
empujando, estás en la grilla"* — el empujón mueve libre y, al terminar, el
siguiente paso encuentra al jugador descolocado y lo lleva al centro de la celda
más cercana. Trepar Paredes apaga el modo mientras el jugador esté dentro de la
pared.

**La nieve sí se tradujo**: resbalar es inercia, o sea continuo por definición.
Sobre rieles se convirtió en "te pasás de largo" — si soltás las teclas sobre
nieve, te vas una casilla más en la dirección que traías, y seguís así hasta
salir de la nieve o chocar. Si hay input, mandás vos.

---

## Lo que queda abierto, y conviene mirarlo jugando

### 1. El alcance de 1.5 estaba mal medido — CORREGIDO el 2026-10-17

El 1.5 alcanzaba las diagonales (que era el punto) pero **se aplicaba en todas
las direcciones por igual**: en línea recta, 1.5 es la casilla de al lado MÁS
MEDIA CASILLA DE AIRE. Los enemigos pegaban desde un hueco visible, y encima
desde más lejos de lo que el jugador podía contestar con la daga.

Midiendo los cuerpos de verdad, el hueco visible entre sprites a 1.5 era de
**0.79 de celda** — el reporte fue textualmente "casi 75% de un recuadro".

**La regla correcta es "la casilla de al lado", que no es un radio**: es la
distancia de Chebyshev, el mayor de los dos ejes. Vecino recto y vecino diagonal
valen lo mismo (1.0); media casilla de aire en línea recta (1.5) no entra. Las
ocho casillas de alrededor siguen en alcance —mantener la presión de la turba
era todo el punto— pero ni un centímetro más.

Queda en `GridMovementMode.MeleeReachPerAxisOnRails` (1.05, casi la casilla
exacta: la holgura solo tiene que cubrir el redondeo, porque un enemigo que no
alcanza sigue caminando y alcanza un instante después).

**Lo que sigue en pie de esta advertencia:** con casillas compartidas nada limita
cuántos cuerpos se apilan alrededor del jugador, así que la presión de una turba
puede ser mayor que en modo libre. Eso es lo que hay que mirar jugando.

### 2. Los enemigos se veían apilados — CORREGIDO el 2026-10-17

Se había sacado la fuerza de separación en modo cuadrícula, con el argumento de
que empuja en cualquier ángulo y eso es justo lo que saca a un enemigo de la
línea. **El razonamiento cerraba y el resultado era feo:** tres goblins reciben
el mismo camino del A*, así que sin nada que los aparte convergen sobre la misma
fila de celdas y caminan encimados como un solo bicho de tres cabezas.

Que se estorben entre ellos no es un efecto secundario, es parte de cómo se lee
una turba: un grupo que se empuja se ve como muchos, uno en fila india se ve como
uno solo.

**Arreglo:** la separación vuelve a correr siempre, y sobre rieles su resultado
se redondea a las ocho direcciones de la grilla (`GridRails.SnapDirection`). A 45°
y no al eje dominante, para que puedan esquivarse en diagonal — en cruz se traban
mucho más. Sigue sin haber ocupación exclusiva: es una fuerza blanda, así que
cuando el lugar escasea igual comparten casilla.

### 3. La Rata perdió su gracia en este modo

Su diseño entero es "no se la puede predecir" (zigzag continuo, cortes de fase al
azar, escapes laterales). Recortado a los ejes se vuelve un vaivén de una casilla
y queda MÁS fácil de acertar que ir derecho, así que el zigzag está **apagado**
en modo cuadrícula. El acelerón se queda. **Falta rediseñar la Rata para rieles**
— lo imprevisible tendría que salir de otra parte (cambios de rumbo en los
centros de celda, por ejemplo, que es donde la grilla sí permite sorprender).

### 4. Los jefes no caben en una casilla

Hasta 1.28 de diámetro contra una celda de 1.0. Hoy no rompe nada —al no haber
ocupación exclusiva, simplemente se desborda sobre las celdas vecinas— pero un
jefe nunca va a verse "parado en una baldosa". Si alguna vez se quiere ocupación
exclusiva, esto pasa a ser trabajo de verdad (cuerpos de 2x2).

### 5. La latencia al girar es la que hay que juzgar

Girar solo se puede en un centro de celda: a 5 celdas por segundo, hasta 0.2s de
espera para doblar. No es un bug, es la regla. Si se siente mal, las salidas
están en la implicación 11 de arriba.

## 10.7 Rediseño del Vampiro (IMPLEMENTADO)

Mismo tratamiento que tuvo el marcianito verde: sprite nuevo con cuerpo propio,
animación y movimiento mejores. Hoy es el más pobre visualmente de los
enemigos.

Va al plan y no a arreglos porque dibujar un enemigo entero —cuerpo, alas,
cuadros de animación, sombra— es una tanda completa, no un retoque.

## 10.8 El Monopatín y un tipo de habilidad que no existe todavía (anotado 2026-10-17)

**Depende de 10.6.** El Monopatín no tiene sentido antes del movimiento por
casillas: su gracia es ser *la excepción a la grilla*, y hoy no hay grilla a la
que ser excepción.

### El tipo de habilidad: se enciende y se queda encendida

Hoy este juego tiene dos tipos nada más:

- **Pasivas**: una vez desbloqueadas están siempre (Sombra, Imán de Loot, Aura
  de Espinas, Crossbow).
- **De un uso con recarga**: se aprietan, pasa algo, hay que esperar (Dash,
  Ventisca, Lluvia de Meteoros).

Falta el tercero: **se aprieta y se QUEDA**, indefinidamente, hasta que el
jugador decida apagarla. No es un detalle de implementación — cambia de quién
es la decisión. En las pasivas decide el desbloqueo; en las de un uso decide el
cooldown; acá decide el jugador, y eso solo vale la pena cuando la habilidad
tiene un costo o una contra que a veces no conviene pagar.

**La Sombra ya se convirtió en una de estas** (hecho el 2026-10-17, ver
`AJUSTES.md`) — tecla X, su fila del HUD se atenúa cuando está apagada. Fue el
caso que probó que el tipo hacía falta: la Sombra copia todo ataque hacia el
lado contrario, y eso a veces juega en contra (una Flecha de Luz al revés
convierte a un enemigo que tenías de espaldas, los meteoros caen donde no
mirás), así que no poder apagarla era quedarse sin respuesta.

### Lo que falta decidir para que el tipo sea un tipo de verdad

- **¿Las de este tipo gastan algo mientras están prendidas?** Si no gastan
  nada, "apagarla" nunca es una decisión interesante: siempre conviene tenerla
  prendida salvo en los casos raros. La Sombra funciona así hoy y está bien
  porque su contra es situacional, pero el Monopatín probablemente necesite un
  costo (energía por segundo, o que no te deje disparar).
- **¿Cómo se muestra "prendida" en el HUD?** Hoy la Sombra lo resuelve
  atenuando su fila. Con dos o tres habilidades de este tipo hace falta algo
  más claro — un borde, un color, algo que se lea de un vistazo.
- **Las teclas.** Ya hay choques en el juego (F es Ventisca Helada *y* Trepar
  Paredes). Si van a existir varias de encendido, conviene resolver el mapa de
  teclas entero antes y no una por una.

### El Monopatín

- **Velocidad**, como cualquier mejora de movimiento.
- **Y lo que de verdad importa: te saca de la cuadrícula.** Con 10.6 puesto,
  el jugador se mueve de casilla en casilla igual que en Tibia. El Monopatín lo
  devuelve al movimiento libre y continuo, mientras **los enemigos siguen
  atados a la grilla**.

Eso es lo potente: no es "más rápido", es **jugar con otras reglas que el
resto del tablero**. Esquivar deja de ser elegir una casilla y vuelve a ser
deslizarse entre dos enemigos por un hueco que en la grilla no existe.

Y es también por qué no se puede hacer antes: hoy el jugador YA se mueve libre,
así que el Monopatín sería nada más un bonus de velocidad.

**Para pensar cuando se llegue:** si el jugador sale de la grilla, ¿cómo
apuntan los enemigos que sí están en ella? ¿Siguen apuntando a la casilla donde
estuvo, y por eso fallan? Si es así, el Monopatín no es solo movilidad, es
también defensa — y entonces el costo de tenerlo prendido importa mucho.

---

## 10.9 Partículas por tipo en las flechas del piso

**Qué falta:** las flechas tiradas en el suelo se ven todas iguales. Hay que
darles unas pocas partículas del color de su tipo —las mismas que salen al
disparar esa flecha— para que el jugador sepa de cuál es **antes** de
acercarse.

**Por qué ahora importa más que antes.** Hasta ahora daba lo mismo: todo lo que
pisabas se recogía. Desde que cada tipo tiene su propio tope (igual al de las
normales, y sube con la misma mejora), una flecha puede quedarse en el piso
porque ya tienes el carcaj lleno de ÉSE tipo. Sin saber de cuál es, eso se lee
como un bug: "la piso y no la agarro".

Con el color encima, la lectura se completa sola — *ah, es de veneno y voy
lleno de veneno*.

**Cómo:** pocas partículas y lentas, no un chorro. Lo que tiene que hacer es
teñir el lugar, no llamar la atención: en pantalla puede haber diez flechas
tiradas a la vez y diez surtidores serían ruido. Reusar los colores que cada
tipo ya tiene definidos para su impacto, para que el código no invente una
segunda paleta.
