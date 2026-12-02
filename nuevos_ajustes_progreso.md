# Progreso de `nuevos_ajustes.md`

Registro persistente de la ejecución autónoma de las 9 tareas.
Si la sesión se reinicia o se compacta el contexto: leer este archivo, leer la
tarea correspondiente en `nuevos_ajustes.md`, inspeccionar el estado real del
código y continuar desde el último punto registrado.

**Siguiente tarea pendiente: ninguna — las nueve están completadas.**

## Estado general

| # | Tarea | Estado |
|---|-------|--------|
| 1 | Ocultar HUD al abrir minijuego | **completada** |
| 2 | Ayudas y checkpoints de minijuegos | **completada (con reservas, ver nota)** |
| 3 | Iconografía de bookshelf y cofre | **completada** |
| 4 | Recompensas de habilidades al liberar gatos | **completada** |
| 5 | Muerte: estallido y pérdida de energía no gastada | **completada** |
| 6 | Bug de meteorito en minijuego 1 | **completada** |
| 7 | Minijuego 1: recompensas variables con semilla persistente | **completada** |
| 8 | Enemigos diagonales en modo cuadrícula | **completada** |
| 9 | Slimes que se dividen | **completada** |

## Cómo se comprueba en este proyecto

- `bash Tools/compile.sh` compila con Roslyn sin abrir Unity. Imprime
  `OK: compila`.
- `Tools/sim_*.py` son simuladores que reimplementan la lógica y fallan con
  código 1. Se corren todos salvo `sim_slots.py`, que tarda varios minutos.
- **No se puede** abrir Unity ni ejecutar el juego desde aquí: toda
  verificación visual o de runtime queda anotada como pendiente del usuario.

---

## Bitácora por tarea

### Tarea 1 — Ocultar HUD al abrir minijuego
Estado: **completada**

**Qué se encontró.** El libro (`AbilityBookWindow`) ya tenía sus dos ganchos
claros: `Build()` al abrir y `Close()`/`OnDestroy()` al cerrar. Y el proyecto
ya tenía un patrón: `Minimap` y `QuickShopBar` se esconden solos preguntando
por `AbilityBookWindow.IsOpen`. Faltaba el resto del HUD.

**Qué se implementó.**
- `Assets/Scripts/GameplayHudHider.cs` (nuevo): apaga los hijos directos del
  Canvas y guarda la lista EXACTA de lo que apagó; al volver prende solo eso.
  Lo que ya estaba apagado (la tienda cerrada) no se toca ni al ir ni al
  volver.
- `AbilityBookWindow.Build()` llama a `Hide(root)` **antes** de abrir la vista
  previa — ese orden es lo que hace que la vista previa nunca se esconda, sin
  necesidad de una excepción escrita.
- `AbilityBookWindow.Close()` y `OnDestroy()` llaman a `Show()`.
- `AbilitiesHudIconStyler`: se le sumó `|| AbilityBookWindow.IsOpen` a la
  condición `paused` que ya tenía. Las filas de habilidades NO las apaga el
  ocultador — su `activeSelf` lo maneja el script de cada habilidad todos los
  cuadros, y el styler ya resolvía eso corriéndolas fuera de pantalla.

**Lo que NO se tocó**: `Time.timeScale`, el jugador, los enemigos y el sistema
de daño. Solo se apagan dibujos, así que el mundo sigue andando y el jugador
sigue recibiendo golpes.

**Comprobaciones.** `bash Tools/compile.sh` → OK. Nuevo
`Tools/sim_hud_minijuego.py`: verifica que tras abrir y cerrar cada elemento
quede exactamente como estaba, que el libro y la vista previa nunca se
escondan, que las filas de habilidades no se toquen, que esconder dos veces no
pierda el estado y que devolver sin esconder no prenda nada. El control con la
versión ingenua (prender todo al volver) deja la tienda abierta, como se
espera. Los 24 simuladores del proyecto en verde.

**Pendiente de comprobar por el usuario** (no se puede abrir Unity desde
aquí): que visualmente no quede ningún elemento de gameplay a la vista y que
el HUD vuelva bien al cerrar con Escape.

### Tarea 2 — Ayudas y checkpoints de minijuegos
Estado: **completada** — con dos puntos anotados abajo que el usuario debe
juzgar en el juego.

**Fuentes de verdad que se inspeccionaron antes de tocar nada.**
- Intentos: existía `Session.Falls`, pero cuenta CAÍDAS dentro de un intento,
  no intentos perdidos. Hacía falta un contador nuevo.
- Flechas de luz: el inventario vivo lo tiene `PlayerAttack` (campo
  `lightAmmo`) y lo vuelca a `PlayerAmmo.LightAmmo` en `UpdateAmmoUI`. El
  estático es la copia que se guarda, así que consumir hay que hacerlo por el
  componente.
- Energía: `Currency.Add(-n)`.
- El corredor: `AbilityBookMiniMap` con `path`, `holes`, `floorMap`.
- Respawn: el minijuego se reconstruye con la misma semilla, así que el
  escenario modificado hay que volver a aplicarlo.

**Qué se implementó.**
- `Assets/Scripts/MiniGameCheckpoints.cs` (nuevo): las REGLAS puras —cuántos
  checkpoints por dificultad, dónde caen, cuánto cuestan, cuál se pagó y con
  qué método, hasta dónde está hundido el camino, y la condición de «sin
  salida»— más `MiniGameAttempts` (contador de intentos perdidos y las tres
  frases). Sin Unity de por medio, por eso es comprobable.
- `AbilityBookMiniMap`: API nueva y mínima — `PathCellAt`/`PathPointAt`,
  `ProgressAt`, `CarveHoleAt`, `RestoreFloorAt`. Hunde el ANCHO del pasillo
  (3 celdas), no una sola, y nunca toca lava, nieve ni refugios.
- `PlayerAttack.TryConsumeAmmo(ArrowType)`: público, reusa `GetAmmo` +
  `ConsumeAmmo` + `UpdateAmmoUI`.
- `BalanceMiniGame`: botón ATAJO, menú con los dos métodos, las dos secuencias
  de activación, el «sin salida», `RestoreSunkPath()` al armar, y el conteo de
  intentos perdidos en `ShowGameOverMenu` (único lugar por el que pasan las
  dos formas de perder → sin conteo doble) con el menú de ayuda cada 10.
- `Shop`: `ClearAll()` de ambos al empezar partida nueva.

**Reparto resultante** (verificado): Difícil 1 al 50% por 450; Normal 3 al
25/50/75% por 112/225/338; Fácil 4 al 20/40/60/80% por 44/88/132/176.

**Decisiones que conviene que revises:**
1. *«Normal: cada tercio»* → quedó en 25/50/75% (cuartos). Con 3 checkpoints
   repartidos parejo no hay una división en tercios exacta; la fórmula
   uniforme `i/(n+1)` evita que las tres dificultades se contradigan. El
   encargo dice «aproximadamente».
2. *El desplazamiento del Centro* se hizo como un viaje CONTROLADO al
   checkpoint, no como un impulso de física. El encargo pide a la vez
   «impulso» y «priorizar que termine sobre una losa con piso»: un impulso no
   puede prometer lo segundo. La celda del checkpoint nunca se hunde, así que
   llegar ahí es llegar a piso firme.

**Comprobaciones.** `bash Tools/compile.sh` → OK. Nuevo
`Tools/sim_checkpoints.py`: cantidad y reparto por dificultad, progresión de
costos en las tres, método de pago que no se puede alternar, aislamiento entre
checkpoints/minijuegos/pisos, frontera que solo avanza y sobrevive al respawn,
las cuatro combinaciones del «sin salida», y la ayuda exactamente en 10/20/30/
40. Control con costos planos falla, como debe. Los 25 simuladores en verde.

**Pendiente de comprobar por el usuario** (no se puede abrir Unity): toda la
coreografía visual —la electrificación, el imán, los rayos empujando, el
hundimiento losa por losa y el diálogo de confusión— y que el botón ATAJO
quede bien ubicado en la página. La puntería de la flecha es una probabilidad
en función de la distancia al checkpoint (`ArrowMissPerFraction`), no un
disparo real con colisión: si prefieres que sea un tiro de verdad con el
ratón, hay que decidir cómo se dibuja el objetivo dentro de la página.

### Tarea 3 — Iconografía de bookshelf y cofre
Estado: **completada**

**Qué se encontró.** El bookshelf ya se dibuja por código
(`BookshelfSpriteFactory`, 40×45) y tenía una gema dorada en la cresta. El
cofre, en cambio, usaba sprites IMPORTADOS (`ChestN_D/_U/_S`, 4 cuadros de
apertura) cableados en el prefab. Pedir «coherencia visual» entre dos familias
de arte distintas es pedir que se parezcan de casualidad.

**Qué se implementó.**
- `BookshelfSpriteFactory.BuildBrain()`: un cerebro rosa de dos lóbulos con
  fisura central y circunvoluciones, en la cresta. **Reemplaza a la gema**, no
  se le suma — dos focos de luz pegados se pelean (es el mismo motivo por el
  que la runa va abajo). Nace en la línea del arco con un tallo, así que el
  hierro lo corona en vez de servirle de repisa. Simétrico por construcción.
- `Assets/Scripts/ArcaneChestSpriteFactory.cs` (nuevo): el cofre AutoFree
  redibujado por código, 32×34, 4 cuadros, con **exactamente los mismos
  colores** que el bookshelf (hierro, cian de runa, oro). El ojo está hundido
  en una cuenca excavada, **su pupila es la cerradura**, los nervios de luz
  nacen de él, y el párpado se abre junto con la tapa.
- `Chest.Awake`: si `IsAutoFree`, usa los cuadros procedurales y engancha
  `BookshelfAura` — la misma aura de los bookshelfs, que es el feedback mágico
  pedido. Los cofres de compra siguen con su arte importado intacto.

**Nada de esto toca condiciones de desbloqueo, `ChestProgress` ni cuánto da el
cofre.** Es representación y feedback.

**Comprobaciones.** `bash Tools/compile.sh` → OK. Verificación visual con
renders PIL que replican el código pixel a pixel; hicieron falta **tres
iteraciones** del cofre y el registro de los dos fallos está en los
comentarios del archivo:
1. Con alto 26 la tapa levantada se salía del lienzo y los dos últimos cuadros
   mostraban el ojo cortado → alto 34.
2. El ojo se dibujaba solo en la fila del medio y la pupila se comía esa fila:
   quedaban dos manchas blancas separadas, que no se leen como un ojo → la
   almendra se pinta entera y la pupila va encima.
Los 25 simuladores en verde.

**Pendiente de comprobar por el usuario**: cómo quedan los dos objetos en el
juego, a tamaño real y con el aura animada. El cofre tiene pivote abajo-centro
y 32 px por unidad, igual que el bookshelf, pero si el prefab traía otra
escala puede verse más grande o más chico de lo esperado.

### Tarea 4 — Recompensas de habilidades al liberar gatos
Estado: **completada**

**La causa: un solo defecto explica los DOS síntomas.** En
`LuckyCatBuff.Update` la primera línea era
`if (TrappedCat.AnyEscorting) return;`. La intención era correcta —que el buff
no se gaste mientras el gato acompaña— pero cortaba el `Update` **entero**, y
de paso congelaba los tres temporizadores de regalos, que no tienen nada que
ver con la cuenta regresiva.

De ahí salían los dos comportamientos reportados:
- *Minutos sin ninguna habilidad*: el gato acompaña entre 30 s y 3 min
  (`TrappedCat.followDurationRange`) y en todo ese rato no se sorteaba nada.
  Justo mientras dura el premio.
- *Ráfagas de 5–6*: `BeginInternal` deja los tres temporizadores en cero.
  Congelados toda la escolta, los tres vencían en el **mismo cuadro** al
  irse el último gato — stats + habilidades + mejoras juntas, y
  `RerollAbilities` presta de 3 a 7 de una (`lentAbilityCount`). No era una
  ráfaga de más: era la de siempre, amontonada al final.

**El arreglo** (`Assets/Scripts/LuckyCatBuff.cs`): la condición se queda pero
rodea **solo** la cuenta regresiva. Los sorteos corren desde el primer cuadro.
No se tocaron `lentAbilityCount`, ni los intervalos, ni las rarezas, ni la
progresión — el encargo pedía recuperar el comportamiento, no cambiarlo.

**Comprobaciones.** `bash Tools/compile.sh` → OK. Nuevo
`Tools/sim_gato_regalos.py`, que mide los dos síntomas:

| escolta | habilidades | durante la escolta | silencio máx |
|---|---|---|---|
| 30 s | 12 | 9 | 4.5 s |
| 180 s | 53 | 51 | 4.9 s |

El control con el modelo viejo da 0 habilidades durante la escolta en las 4
pruebas, espera de hasta 180 s, y el sorteo triple cae a los 30/60/120/180 s.
Con el arreglo cae a los 0.0 s en las cuatro — o sea al rescatar al gato, que
es el regalo de bienvenida, no una ráfaga acumulada. También se verifica que
el buff siga durando escolta + cola (132 s con 120+12), porque eso **no** era
el bug y no se podía romper al arreglarlo. Los 26 simuladores en verde.

**Pendiente de comprobar por el usuario**: la sensación en partida — ahora los
regalos llegan repartidos durante toda la compañía del gato.

### Tarea 5 — Muerte: estallido y pérdida de energía no gastada
Estado: **completada**

**Qué se inspeccionó.** Morir **no** recarga la escena: el jugador revive en
el sitio (`RespawnCatCinematic`), así que las monedas expulsadas siguen en el
mundo y se pueden volver a juntar — eso es lo que hace que el efecto tenga
sentido. `Health` **no** guardaba cuánto pegó el último golpe (solo quién y
con qué sprite). `PickupBase` ya esparce botín, pero interpolando hacia un
destino que **valida que sea piso firme**, que es justo lo contrario de lo
pedido aquí.

**Qué se implementó.**
- `Health.LastDamageAmount` (nuevo): se guarda junto a `LastDamageSourceName`
  y `LastDamageSourceSprite`, que son datos del mismo golpe. Así el estallido
  y el icono de «cómo perdiste» salen de **una sola fuente**.
- `PickupBase.CancelScatter()`: apaga el esparcido de la clase base, para que
  dos sistemas no muevan la misma moneda.
- `Assets/Scripts/DeathEnergyBurst.cs` (nuevo): reparte `Currency.Amount`
  entre 6–16 monedas (cada una lleva su valor, `CoinPickup.Setup`) y
  **descuenta la energía antes de crearlas** — es lo que impide duplicarla.
  `EnergyBurstCoin` las mueve a mano: rebote contra paredes vía
  `LavaTerrain.IsBlocked`, rozamiento, y pérdida si frenan sobre un hueco o
  se alejan del mapa.
- `PlayerDeathHandler.HandleDied`: lo dispara **después** de
  `CaptureDeathSnapshot`, para que el resumen muestre con cuánta energía
  murió y no cero.

**Por qué sin `Rigidbody2D`**: la moneda ya tiene collider de recogida y darle
cuerpo físico la haría empujar al jugador y a los enemigos en el peor momento;
además las paredes de este juego son tilemap, y quien sabe leerlo es
`LavaTerrain` — el mismo juez que telarañas, flechas y fuego.

**Comprobaciones.** `bash Tools/compile.sh` → OK. Nuevo
`Tools/sim_estallido.py`: 54 repartos (de 1 a 9999 de energía × 3
dificultades × 3 golpes) y **ninguno descuadra**; intensidad medida —Fácil
0.71→1.54, Normal 0.94→2.05, Difícil 1.27→2.77 según el golpe mortal sobre el
HP máximo; 3000 monedas voladas: 21% rebotan, 8% se pierden, **0 quedan
dentro de una pared** y **0 dejan de frenar**. El control que rebota con el
vector entero manda la moneda hacia atrás (−0.15 en Y) en vez de deslizarla
por la pared (+1.46), que es por qué se prueban los ejes por separado. Los 27
simuladores en verde.

**NO implementado, a pedido expreso del encargo**: la «idea pendiente» del
gato que rescata en el hueco cobrando una cuota. El propio texto dice que
antes hay que decidir si esa cuota **se suma** al estallido o **lo
sustituye**, y que no se implemente una combinación que duplique la pérdida.
Queda esperando esa decisión.

**Pendiente de comprobar por el usuario**: cómo se siente el estallido en
pantalla (cantidad de monedas, violencia, cuántas se pierden de verdad en un
mapa real con sus huecos).

### Tarea 6 — Bug de meteorito en minijuego 1
Estado: **completada**

**La causa, medida.** No era que faltara la advertencia: era que **la
advertencia dibujaba una zona más chica que la que hacía daño**.

- El sprite del aro (`MeteorVisualFactory.BuildRing`) es de 64 px a 64 px por
  unidad, con el borde exterior a `size/2 − 2` → **0.469 unidades de radio a
  escala 1**.
- La animación lo cerraba hasta escala **1.3** → círculo naranja de **0.61**.
- Pero `BlastRadius` vale **1.1**.

O sea que había una franja de **0.49 unidades de ancho**, entre 0.61 y 1.10,
donde el Centro recibía el golpe estando **visiblemente fuera** del círculo.
Desde el otro lado de la pantalla eso se ve exactamente como lo reportado: un
meteorito que cayó sin avisar.

**El arreglo.**
- `MeteorVisualFactory.RingUnitRadius` (nuevo): la fábrica publica cuánto mide
  su propio dibujo, calculado con **los mismos números** con los que lo pinta,
  así no se pueden separar.
- `AbilityBookMeteors`: la escala final ya no es un número escrito sino
  `BlastRadius / RingUnitRadius`. Si alguien toca el radio del golpe, el aviso
  lo sigue solo. Se conservó la proporción de apertura (2.3×) para que el aro
  siga sirviendo de cuenta regresiva.
- Las partículas del impacto salen hasta `BlastRadius` en vez de 1.2 — poco,
  pero por el mismo motivo: las tres cosas tienen que salir del mismo número.

**No se tocó** la selección de objetivo, el `grace`, la comprobación de
refugio al apuntar y al impactar, ni la duración del aviso (1.6 s). El resto
del minijuego queda igual.

**Comprobaciones.** `bash Tools/compile.sh` → OK. Nuevo
`Tools/sim_meteorito.py`: barre todas las distancias con paso 0.005 y cuenta
cuántas «golpean sin aviso» — **99 con la versión vieja (de 0.61 a 1.10), 0
con la nueva**. También verifica que las partículas coincidan, que el aro siga
abriéndose y cerrándose (2.53 → 1.10) y que 1.6 s alcancen para salir del
radio. Los 28 simuladores en verde.

**Pendiente de comprobar por el usuario**: que el aro agrandado no tape
demasiado el pasillo en pantalla — ahora el aviso nace a 2.53 de radio en vez
de 1.41, que es más del doble.

### Tarea 7 — Minijuego 1: recompensas variables con semilla persistente
Estado: **completada**

**Qué se encontró.** `AbilityBookProgress.Assignments` ya sorteaba UNA
habilidad por hueco (piso, minijuego) y la persistía. `AbilityBookRewards.Grant`
ya respeta el tope de niveles y avisa cuando una habilidad está al máximo.
Y `AbilityBookProgress` entero se vuelca con `StaticFieldDump`, así que
**cualquier `public static string` nuevo se guarda solo** — no hizo falta
tocar `SaveData` ni el formato del archivo.

**Qué se implementó.**
- `Assets/Scripts/MiniGameRewards.cs` (nuevo): el plan de cada minijuego,
  bajo su propia clave `piso:juego`. 1/2/3 unidades según Fácil/Normal/Difícil.
  Las unidades se reparten con un 40% de probabilidad de caer sobre una
  habilidad ya sorteada, lo que produce los **tres repartos pedidos** sin
  escribirlos a mano. Sortea con un `System.Random` propio sembrado, no con
  el global (sembrarlo le correría la secuencia al generador del mapa).
- `AbilityBookProgress.MiniGameRewards`: el texto persistido
  (`piso:juego:semilla:id,id,id`).
- `AbilityBookGameInfo.TaughtAbilities` + `AbilityBookWindow.BuildTaughtRow`:
  el libro lista las habilidades con su «x2»/«x3».
- `BalanceMiniGame.GrantReward`: entrega todas, una llamada a
  `AbilityBookRewards.Grant` por unidad — así los límites de nivel se respetan
  sin reimplementarlos.
- `Shop` resetea en partida nueva; `SaveSlots` llama a `Reload()` al cargar.

**Dos decisiones que resuelven contradicciones del encargo:**
1. *«La dificultad influye» vs «cambiar la dificultad no regenera»*: la
   dificultad decide **solo en el momento del primer sorteo**. Después el
   resultado está escrito.
2. *Se guarda el RESULTADO, no solo la semilla.* Una semilla solo reproduce el
   mismo sorteo mientras el algoritmo no cambie: el día que alguien agregue
   una habilidad al pool, la misma semilla daría otro resultado y el libro
   empezaría a prometer algo distinto de lo que entrega. La semilla se guarda
   igual, porque el encargo la pide y sirve para rastrear.

**Reutilizable**: la clave es `piso:juego`, así que un librero nuevo es una
clave nueva, no un caso nuevo.

**Comprobaciones.** `bash Tools/compile.sh` → OK. Nuevo
`Tools/sim_recompensas_semilla.py` (20.000 sorteos por dificultad):

| dificultad | unidades | repartos |
|---|---|---|
| Fácil | 1 | 1 : 100% |
| Normal | 2 | 1+1 : 56%, 2 : 44% |
| Difícil | 3 | 1+1+1 : 28%, **2+1 : 52%**, **3 : 20%** |

Los tres repartos del encargo aparecen. Persistencia verificada contra
reintentar, subir y bajar la dificultad, salir y volver, y recargar desde el
texto: **un solo sorteo** y siempre el mismo premio. Tres minijuegos no se
pisan; 9 planes sobreviven la ida y vuelta del texto idénticos; lo que muestra
el libro es lo que se entrega. El control sin guardar el resultado sí
regenera, como debe. Los 29 simuladores en verde.

**Pendiente de comprobar por el usuario**: cómo se ve la lista de hasta tres
líneas en la página del libro (puede quedar apretada), y que el cartel de
victoria —que muestra solo la primera recompensa— sea suficiente o convenga
que liste las tres.

### Tarea 8 — Enemigos diagonales en modo cuadrícula
Estado: **pendiente**

### Tarea 9 — Slimes que se dividen
Estado: **pendiente**

---

## Tarea 8 — Enemigos diagonales en modo cuadrícula — **completada**

### Las dos causas (encontradas por simulación, no por lectura)

**Causa 1 — `TryGetStep` contestando una pregunta que no se le hizo.**

El enemigo entra en diagonal a la casilla que reservó y queda descentrado: en
diagonal `RailRecentering` está apagado a propósito, así que nadie lo trae al
centro. Para terminar de plantarse le falta un movimiento *dentro* de su propia
celda.

`SnapToFreeRail` le pregunta a `GridRails.TryGetStep` si puede dar ese paso, y
`TryGetStep` entiende «paso» como «entrar a la celda de al lado». Si esa vecina
es pared contesta que no — correctamente, para la pregunta que le hicieron. Pero
el cuerpo no quería cambiar de celda.

Y el respaldo de `SnapToFreeRail` existe **sólo para las diagonales**: con un
*eje* bloqueado no hay a dónde bajarse, así que devolvía `Vector2.zero`, y eso en
`MoveAlongPath` es `rb.velocity = zero` + `SetAnimSpeed(0)`. Congelado a media
casilla de su lugar, pegado al jugador y descentrado — o sea también fuera de la
caja de ataque. «No avanza y no pega», textual.

Medido: **100 % de los acercamientos diagonales con una pared al lado del
jugador, 0 % de los rectos.** Esa es la asimetría del reporte.

**Causa 2 — la caja de ataque no contaba la holgura de llegada.**

`ClampToReach` garantiza que el punto reservado esté a 1.00 por eje, dentro de la
caja de 1.05. Pero el enemigo frena cuando entra en `waypointReachedDistance`
(0.15) de ese punto, así que su posición final puede quedar a Chebyshev 1.15.
Quieto, a un paso del jugador, sin pegar nunca. En las casillas rectas el eje
transversal tapa la holgura; **en diagonal los dos ejes están al límite a la vez
y no hay nada que la tape.** Medido: 282 de 500 casos.

### Los arreglos

1. **Guardia sub-celda** en `GoblinAI.SnapToFreeRail` + ayudante
   `StaysInsideOwnCell`: si lo que falta para el waypoint no saca al cuerpo de la
   celda en la que ya está, la dirección se devuelve sin pasar por `TryGetStep`.
   No abre ningún agujero — el destino está dentro de una celda que el enemigo ya
   está pisando, así que no hay pared que cruzar ni vértice que cortar. La regla
   de las diagonales queda intacta para todo paso que sí cambia de celda.

2. **`GridMovementMode.MeleeAttackReachPerAxisOnRails`** (1.05 + 0.15 = 1.20),
   usada por `GoblinAI.IsWithinAttackRange`. La caja de la *casilla* y la caja del
   *ataque* pasan a ser dos cosas distintas, que es lo que eran conceptualmente.
   1.20 no afloja nada: dos casillas son 2.00 y una casilla más media de aire son
   1.50, las dos siguen afuera.

**Dos alternativas probadas y descartadas, ambas medidas:**
- Subir `GridCrowding.ReachMargin` a 0.20 arregla el alcance y **derrumba la
  separación del amontonamiento de 0.36 a 0.15**, por debajo de medio cuerpo de
  goblin (0.32) — cambiaría este bug por el de los cuerpos encimados.
- Apretar la tolerancia de llegada a 0.05 arregla el alcance a velocidad normal y
  **rompe a los enemigos rápidos**: a velocidad 7 el paso por cuadro es 0.117,
  más grande que la tolerancia, y el cuerpo orbita el punto sin asentarse
  (26 de 500 no llegaban).

### Archivos tocados
- `Assets/Scripts/GoblinAI.cs` — guardia sub-celda, `StaysInsideOwnCell`, caja de ataque
- `Assets/Scripts/GridMovementMode.cs` — `SlotArrivalSlackOnRails`, `MeleeAttackReachPerAxisOnRails`
- `Tools/sim_diagonales.py` — nuevo

**No se tocó** `GridCrowding`, ni `GridRails`, ni el movimiento libre, ni la daga
del jugador (`PlayerMeleeReachOnRails` sigue saliendo de `MeleeRadiusOnRails`), ni
`EffectiveAttackRadius` (vigilante de atascos y gizmos, no decide ataques).

### Verificaciones hechas
- `bash Tools/compile.sh` → **OK: compila** (sólo warnings preexistentes).
- `python Tools/sim_diagonales.py` → **TODO OK**. 500 casos (3 escenarios ×
  25 posiciones del jugador dentro de su casilla × 8 vecinas):
  congelados 100 → **0**, fuera de alcance 282 → **0**, vértices prohibidos
  cruzados **0**. Repetido para velocidades 1.2 / 2.2 / 3.5 / 5.0 / 7.0, todas en
  cero. El **control** (código de antes) reproduce los dos síntomas, así que la
  prueba tiene dientes.
- Las 28 simulaciones del repo (todas menos la lenta `sim_slots.py`) siguen en
  verde; `sim_crowd.py` conserva su separación de 0.36.

### Verificación que NO se pudo hacer — y por qué
- **La referencia visual `assets/captura_esquina_cuadricula.png` no existe en el
  repositorio.** Buscada con `find . -iname "*captura*" -not -path "./Library/*"`
  → sin resultados. El diagnóstico se reconstruyó desde el código y se confirmó
  por simulación; el escenario «esquina» del simulador es una reconstrucción
  razonada del caso, no una lectura de la captura. Si la imagen muestra algo
  distinto de lo descrito arriba, conviene revisarla.
- **No se pudo abrir Unity desde aquí**, así que no hay comprobación en ejecución
  real: todo lo anterior es compilación + simulación.

---

## Tarea 9 — Slimes que se dividen — **completada**

### La decisión de la que cuelga todo: la vida es `5 · 2ⁿ`

El encargo pide partir la vida en dos «hasta alcanzar slimes pequeños de 5 HP».
Eso sólo cierra exacto si la vida inicial es `5 · 2ⁿ`: 40 → 20 → 10 → 5 y se
acabó. Con cualquier otro número la cadena no aterriza en 5 y hay que inventar
un redondeo, o sea una regla que el encargo no pidió y que el jugador no puede
leer. (El control de la simulación lo muestra: 37 → 18 → 9, termina en 9.)

Así que **lo que escala con la ronda y la dificultad no es «la vida» sino el
exponente**: cuántas veces se puede partir antes del mínimo.

| | franja de vida | cuerpos del linaje |
|---|---|---|
| Fácil | 5 – 20 | hasta 7 |
| Normal | 5 – 40 | hasta 15 |
| Difícil | 10 – 80 | hasta 31 |

La frecuencia va por el otro lado: intervalos de 30–55 s (Fácil), 16–28 s
(Normal) y 7–14 s (Difícil), y en Difícil además salen de a dos el 35 % de las
veces. Las dos cosas juntas son lo que el encargo pide para Difícil
(«considerablemente más frecuente… tediosos por su cantidad»).

### Archivos nuevos
- `Assets/Scripts/Slime.cs` — el cuerpo, la división y el candado
- `Assets/Scripts/SlimeSpawner.cs` — el reloj y la fábrica de mitades
- `Assets/Scripts/SlimeSpriteFactory.cs` — el dibujo
- `Tools/sim_slimes.py` — la simulación

### Archivos tocados
- `Assets/Scripts/ProceduralSpriteAnimator.cs` — `ProceduralEnemyKind.Slime`
- `Assets/Scripts/GoblinAI.cs` — `SetMeleeDamage`, `MinMeleeDamage`/`MaxMeleeDamage`,
  `SetLootChanceMultiplier`
- `Assets/Scripts/Arrow.cs` — las flechas atraviesan slimes

### Lo que se reutilizó en vez de rehacer
- `LadderSpawns.TryPickNear` — el mismo sorteo de huecos que usan los refuerzos y
  la Araña, así que los slimes salen por donde el jugador ya aprendió que salen cosas.
- `EnemySpawnLaunch.SetupClimb` — el mismo efecto de trepar que un refuerzo.
- El prefab `goblin` como base, igual que la Araña se clona del Goblin Espada:
  trae el pathfinding, el collider, la barra y la dificultad ya aplicada.
- `GridPathfinder.FindNearestWalkable` y `LavaTerrain.IsBlocked` como únicos
  jueces de «esto es piso».
- El patrón de instalación por `sceneLoaded` de `SpiderSpawner`, con su bug ya
  documentado (sin él, el spawner muere en la primera recarga de escena).

### Tres defectos que encontré en mi propio código antes de cerrar
1. **El lanzamiento iba antes de vestir al slime.** `EnemySpawnLaunch.Begin` se
   guarda la escala del transform *en ese momento* como la escala a la que va a
   crecer durante el vuelo. Puesto antes, todos los slimes terminaban el vuelo
   con el tamaño del prefab del goblin en vez del suyo.
2. **La cuenta de vivos no se reiniciaba al recargar escena**, así que el tope
   podía quedar tapado para siempre y no salir ningún slime más.
3. **Fácil y Normal daban exactamente los mismos tamaños hasta la ronda 9** (las
   franjas coinciden al principio). Lo cazó la simulación: vida media 7.4 en las
   dos en la ronda 1. Resuelto inclinando el sorteo (Fácil se queda con la menor
   de dos tiradas, Difícil con la mayor) en vez de mover las franjas, para que un
   slime de 5 pueda seguir saliendo en las tres dificultades.

### Una decisión de balance que el encargo no especifica — conviene revisarla
**El botín.** Un linaje deja hasta 31 cuerpos y cada cuerpo que muere tira el
botín de un enemigo: sin tocar nada, matar un slime pagaría 31 veces lo que paga
matar un goblin. Lo dejé repartido según la fracción del linaje que cada cuerpo
representa, así que el linaje entero da **una tirada por nivel de división** (1,
2, 3, 4 ó 5 según el tamaño) en vez de 31.

No es «no decidir» dejarlo como estaba: eso también es una decisión, y mucho más
grande. Pero es tuya — si querés otra cosa, el único número a tocar es
`Slime.LootShare`.

### Verificaciones hechas
- `bash Tools/compile.sh` → **OK: compila**.
- `python Tools/sim_slimes.py` → **TODO OK**. Comprueba: la cadena aterriza en 5
  para las cinco vidas posibles y el de 5 no se parte; vida y daño suben con la
  ronda y la dificultad ordena las medias en todas las rondas; el tamaño sale de
  la vida y las dos mitades juntas ocupan exactamente lo que ocupaba el padre;
  un slime se divide una sola vez aunque reciba 4 eventos de muerte (sin candado:
  259 cuerpos en vez de 15); el linaje está acotado en 31 y el tope de vivos no
  corta ninguna división; las flechas normales y perforantes atraviesan slimes
  sin perder daño y **la regla de penetración de los enemigos normales queda
  idéntica**. Los cuatro controles reproducen cada problema.
- **Verificación visual**: render en PIL de los 5 cuadros y de los 5 tamaños.
  Encontró y corrigió dos cosas — el núcleo oscuro era un rectángulo que se leía
  como una boca cuadrada, y los cuadros 1 y 3 salían idénticos (el seno vale lo
  mismo en 0 y en π), así que el bamboleo era un parpadeo de dos posiciones.
- Las 29 simulaciones del repo (todas menos la lenta `sim_slots.py`) siguen en verde.

### Verificación que NO se pudo hacer
- **No se pudo abrir Unity**, así que nada de esto está probado en ejecución real:
  es compilación + simulación + render. En particular quedan sin comprobar en el
  juego el aspecto del slime trepando por el hueco, y que el collider reducido de
  un slime de 80 (1.36 celdas de dibujo, 0.42 de cuerpo) se lea bien al pasar por
  un pasillo de una celda.
