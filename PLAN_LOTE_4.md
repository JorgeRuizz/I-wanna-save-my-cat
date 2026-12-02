# Lote 4 — plan de trabajo

Documento de ejecución. Está escrito para que al retomarlo no haya que
redescubrir nada: cada tarea trae **los archivos exactos**, **el recurso que
ya existe y hay que reusar** y **cómo se verifica**. Si una tarea no dice
"crear archivo nuevo", es porque NO hay que crearlo.

## Reglas del lote (aplican a todo)

1. **Reusar antes que escribir.** Antes de cada tarea, abrir el recurso que
   la tarea nombra en *Reusa*. Si no existe, buscarlo con `grep` antes de
   inventar uno. Ya pasó dos veces que algo se implementó dos veces.
2. **Estilo homologado.** Sprites por código con `ProceduralSpriteUtils`
   (masas sólidas + `ApplyOutline`, ver `RiftScarabSpriteFactory` como
   referencia reciente). Textos de juego en **español neutro de México, sin
   voseo**; comentarios de código mantienen el voseo existente.
3. **Un dueño por estado.** Si un panel ya decide su propia visibilidad, el
   cambio va adentro de ese panel, no en un segundo script que le pise el
   `SetActive` (precedente: `LevelObjectivesPanel` vs `MenuScreenLayout`).
4. **Verificación.** Por bloque: un simulador en `Tools/sim_*.py` **con
   control que debe FALLAR**, y `bash Tools/compile.sh` → `OK: compila`.
   Para cambios de arte, render PIL al tamaño real de pantalla.
5. **No medir a ojo.** Valores de balance (daños, HP, umbrales, tiempos) se
   barren con el simulador antes de fijarlos.
6. Unity no se puede abrir desde acá. Todo lo visual queda marcado como
   *pendiente de ver en Unity* en el reporte final.

## Entrada que falta

El pedido menciona *"pasa imagen captura referencia de colores y estilo de
pixel que se busca donde viene la tierra y el sol"* para el morado de la
ruleta y de la Calavera — **esa imagen no llegó**. Decisión tomada para no
bloquear: usar el morado que ya existe en el juego (`RiftSpriteFactory` /
`MirrorShatter`, el morado de las Grietas) como base, y dejar los colores en
constantes nombradas y juntas al principio del archivo para que cambiarlos
después sea una línea. Anotar en el reporte que está pendiente de confirmar
contra la captura.

---

# BLOQUE A — Grieta: escarabajos y murciélagos

Archivos: `RiftScarab.cs`, `RiftScarabSwarm.cs`, `RiftVampire.cs`,
`RiftVampireFlock.cs`, `RiftAttackController.cs`, `RatAI.cs`,
`EnemyTargeting.cs`, `Health.cs`.

Contexto ya conocido: `RiftScarab.Spawn` arma el bicho con
`CircleCollider2D` de radio fijo 0.42, `localScale` 0.46–0.58, sprite de
`RiftScarabSpriteFactory` (2 cuadros), ruta compartida `sharedRoute` y
`GroundDepth.Apply`. No rota ni se voltea.

### A1 · Dañan a todo lo que tenga HP, enemigos incluidos

Hoy los escarabajos y los murciélagos de línea recta solo lastiman al
jugador. Son un ataque **sin objetivo**: la Grieta los escupe y lastiman lo
que toquen.

- Pasar el daño por el mismo funnel que ya usa `PredictiveMeteorBarrage.Impact`
  (recorre `Physics2D.OverlapCircleAll`, busca `Health` y pega sin filtrar
  bando). **Reusa ese patrón, no escribas otro.**
- Excluir solo: la propia Grieta, otros escarabajos/murciélagos de la misma
  tanda, y los que ya estén muertos.
- Vale igual para `RiftVampire`.
- Aceptación: un goblin parado en la ruta recibe daño.

### A2 · No se esfuman al morir el jugador

Hoy desaparecen en el instante de la muerte. Deben **congelarse** con el
juego y retomar la ruta al reaparecer.

- Buscar quién los destruye en la muerte (`grep` por `RiftScarab` en
  `PlayerDeathHandler.cs` / `RoundManager.cs` / lo que aparezca).
- Reemplazar la destrucción por pausa: dejar de avanzar mientras
  `GameplayTimeScale` esté frenado o el Game Over esté abierto, y continuar
  desde el mismo waypoint al respawn.
- Solo "Empezar de nuevo" los borra.
- Aceptación: morir y reaparecer deja los escarabajos donde estaban,
  siguiendo la misma ruta.

### A3 · Ataque esporádico con foco al jugador

De vez en cuando, **algunos** escarabajos de la fila (no todos, no
contiguos) abandonan la ruta, se vuelven enemigos de verdad y persiguen al
jugador.

- **Reusa `RatAI`**: no escribir movimiento ni ataque nuevos. El escarabajo
  cambia a `RatAI` por detrás, conservando su propio `SpriteRenderer` (sin
  sprite de rata). Buscar en `RatAI`/`RatSpriteFactory` cómo se le asignan
  los cuadros y dejar el sprite del escarabajo puesto.
- HP y daño: los mismos que tendría una rata en la ronda actual. Leer de
  donde `RatAI` ya los calcula; no duplicar la fórmula.
- Barra de HP roja de enemigo (la estándar).
- Frecuencia: **esporádica**. La Grieta lanza muchas tandas; esto es
  especial. Parámetro: probabilidad por tanda, y dentro de la tanda una
  fracción de los bichos elegida al azar por índice (no por bloque
  contiguo, para que se vea natural). **Barrer el valor en el simulador**:
  objetivo ≈1 de cada 5–6 tandas, y entre 15% y 30% de la tanda.

### A4 · Flechas de hielo

Los escarabajos deben poder congelarse y **retomar su ruta** al
descongelarse, aunque hayan perdido de vista al resto de la fila.

- `FreezeOnHitSystem` ya existe: reusarlo. Hoy los escarabajos
  probablemente no son objetivo válido — revisar por qué (¿falta
  `Targetable`? ¿no tienen `Health`?).
- Al descongelar, recalcular el waypoint más cercano de `sharedRoute` en
  vez de continuar con el índice viejo.

### A5 · Flechas de luz

Convierten al escarabajo en **aliado**, y el aliado se comporta como una
rata de ese nivel.

- Mismo truco que A3: cambia a `RatAI` en modo aliado (`IsConvertedAlly`),
  conservando el sprite de escarabajo.
- Aceptación: el escarabajo convertido ataca goblins como lo haría una rata
  aliada.

**Simulador del bloque:** `Tools/sim_grieta_escarabajos.py`. Control: el
comportamiento actual (no dañan enemigos, se esfuman al morir, nunca hacen
foco). Barrer A3.

---

# BLOQUE B — Centro de Energía

Archivos: `EnergyCenterEffects.cs`, `ProceduralLevelGenerator.cs`,
`EarthSpriteFactory.cs`, `PredictiveMeteorBarrage.cs`, `MeteorStormAttack.cs`,
`EnergyCenterProgress.cs` (`LevitationUnlocked`).

### B1 · No spawnear sobre una roca

Al armar el nivel el Centro puede nacer encima de una roca y queda trabado
sin poder salir.

- En `ProceduralLevelGenerator`, donde se elige la posición del Centro,
  validar con `GridPathfinder.IsWalkableWorld` (**el funnel que ya existe**)
  y, si falla, buscar la celda transitable más cercana en espiral.
- Aceptación: 500 semillas simuladas, cero posiciones no transitables.

### B2 · La sombra pegada al Centro

Hoy la sombra queda separada unos píxeles y parece que el Centro flota —
pero los Centros **no flotan** hasta comprar Levitación.

- En `EnergyCenterEffects`, el offset de la sombra está en un
  `[SerializeField]`. **OJO (memoria): cambiar el default no hace nada si el
  componente está en `SampleScene.unity`** — hay que tocar el valor
  serializado en la escena también.
- Subirla ~10–15 px (en unidades locales según el `× 1.5` que ya documenta
  ese campo). Renderizar antes/después para elegir el número.
- Con Levitación comprada, la separación actual sí tiene sentido: dejarla
  condicionada a `RollsOnTheFloor`.

### B3 · Centro de Tierra: caras planas

Cambiar el círculo perfecto por una silueta de **dos hexágonos combinados**
(bordes planos, muchas caras).

- `EarthSpriteFactory.cs`. Mismo idioma que el resto: masas sólidas,
  `ApplyOutline`, un bloque de brillo. No tocar tamaño ni PPU.
- Verificar con render PIL al tamaño real antes de dar por bueno.

### B4 · Los meteoritos de la Grieta pegan al Centro

Los que **caen de arriba** golpean al Centro salvo que tenga Levitación
(flota, el meteorito pega en el piso). Los **directos** le pegan siempre.

- `PredictiveMeteorBarrage.Impact` ya pega a todo lo que tenga `Health`:
  comprobar si el Centro queda excluido en algún lado y quitar esa
  exclusión.
- Añadir la condición: si `EnergyCenterProgress.LevitationUnlocked`, el
  Centro se salta **solo** el daño de los que caen. Marcar el tipo de
  meteorito en el propio ataque, no adivinarlo en el receptor.

---

# BLOQUE C — Lazo Eléctrico

Archivos: `StaticPullAbility.cs`, `EnergyCenterEffects.cs`, `TopHud.cs`,
`RiftCurse.cs`, `CurseStatusWindow.cs`, `DamageNumber.cs`,
`PlayerProgress.cs` (stat de velocidad), `AbilityBookWindow.cs`.

Estado actual (hecho en el lote anterior): el Lazo fusiona Energía Estática
y el YoYo. `StaticPullAbility` decide quién está enlazado
(`EnergyCenterEffects.SetLassoed`), la cuerda la dibuja el Centro
(`yoYoGlow` + `yoYoCore`), el tope es `RopeLength` = 5 losas, y el dagazo
entra por `ApplyPlayerDaggerKnockback`.

### C1 · Golpe de curación al minuto de lazo intacto

Si el lazo aguanta **+1 minuto sin romperse**, cura a los dos.

- Contador en `StaticPullAbility`, reiniciado al romperse el lazo.
- Animación: la cuerda **se engrosa y chispea más** durante los segundos
  que dura. Reusar el `widthMultiplier` y el `ArrowFx.Burst` que la cuerda
  ya usa; no crear otro sistema de partículas.
- Círculo rosa en el piso, radio = distancia jugador↔Centro **+ margen**
  para garantizar que los dos queden dentro. Partículas de corazones.
- Texto flotante `+nHP`: **reusa `DamageNumber`** (ya tiene la variante de
  curación; si no la tiene, agregarla ahí, no en un script nuevo).
- Cantidad `n`: proporción del HP **máximo** del jugador, para que no cure
  igual de poco en ronda alta. Techo por dificultad: **Fácil 30%, Normal
  25%, Difícil 20%**. Dentro de eso, rango aleatorio; la dificultad también
  mueve el piso del rango.

### C2 · El Centro acelera con la velocidad del jugador

Hoy en nivel 0 el jugador va esperando al Centro. A nivel 5 debe ir casi a
la par.

- `StaticPullAbility.SpeedByLevel` hoy es `{1.1, 1.5, 1.9, 2.4}` (celdas/s,
  absoluto). Cambiar a **proporción de la velocidad del jugador**, leyendo
  el stat real (buscar `MoveSpeed`/bonus en `PlayerProgress`).
- Curva objetivo: nivel 0 ≈ 55–60% de la velocidad del jugador, subiendo
  hasta ≈90–95% al nivel máximo. **Siempre por debajo del 100%**: la idea es
  que el jugador espere cada vez menos, no que deje de esperar.
- **Barrer en el simulador** cuánto se separa el jugador en un recorrido
  típico por nivel, y elegir los números con esa tabla.

### C3 · Dos barras sobre el jugador

Con el lazo activo, el jugador muestra dos barras apiladas:

- **Rosa**: se llena hacia la próxima curación (el contador de C1).
- **Morada**: la **tensión**, que sube cuando el lazo está roto y baja poco
  a poco mientras esté conectado.
- Reusar el constructor de barras que ya existe (`BarRowSpriteFactory` /
  lo que use la barra de HP del jugador). No dibujar barras nuevas a mano.

### C4 · Tensión → maldiciones

La tensión acumulada va soltando maldiciones, **las mismas de la Grieta**.

- Reusar `RiftCurse` tal cual. Lo único propio es **el texto de la alerta**:
  no dice que la Grieta te marcó, sino que la maldición viene de estar lejos
  de tu conexión vital con el Centro.
- Sube lento; si se deja avanzar, las maldiciones se vuelven más molestas,
  obligando a reconectarse.
- Umbrales escalonados, barridos en el simulador.

### C5 · El lazo también sale del libro

Si el Centro está adentro de un minijuego/libro, la cuerda **se ve saliendo
del libro** y sigue al jugador a la distancia máxima; si el jugador se
aleja, se rompe igual, con los mismos efectos.

- Hoy `FinishYoYo` tira la cuerda cuando `bookReadingAbsorbed`. Cambiar: en
  ese estado el ancla de la cuerda pasa a ser la posición del libro.
- Cuidado con el residuo: al cerrar el libro, el ancla vuelve al Centro.

**Simulador:** `Tools/sim_lazo_v2.py`. Control: sin curación, velocidad
absoluta, sin tensión.

---

# BLOQUE D — HUD, pausa y alertas

Archivos: `GameplayHudHider.cs`, `FullScreenPanels.cs`, `MenuScreenLayout.cs`,
`TopHud.cs`, `ArrowTypeHud.cs`, `CurseStatusWindow.cs`, `RoundManager.cs`,
`AbilityUnlockBanner.cs` / `ScreenBannerFactory.cs`.

**Reusa `GameplayHudHider`**: ya esconde el HUD para minijuegos y apuestas,
y ya tiene la regla "solo devuelve lo que apagó". Es la pieza correcta para
todo este bloque; no escribir un segundo escondedor.

### D1 · Más cosas se esconden en pausa / Game Over

Al abrir el Menú (que es pausa, resumen y Game Over) deben irse también:

- Las **flechas** y el **retrato del jugador** de arriba a la izquierda, que
  acompañan a las barras.
- La ventana de **adelantar ronda** ("aliados atacan la grieta").
- El **timer**.
- Las **barras de progreso de maldiciones activas**.
- Y cualquier otra ventana del mismo tipo que aparezca al revisar: es
  información que solo importa en partida.

En el lote anterior ya quedó `FullScreenPanels.MenuOpen` y
`MenuScreenLayout` esconde `TopHud` + `SwitchableAbilitiesHud`. Extender
**esa lista**, no crear otra.

### D2 · La campana de ronda no se encima a las alertas de la Grieta

A veces no hay ronda activa pero sí ataques de Grieta, y los dos avisos se
solapan.

- Buscar el emisor de cada uno y meterlos en **una sola cola**: si hay una
  alerta en pantalla, la siguiente espera. Si ya existe una cola de banners,
  usarla.

---

# BLOQUE E — Libros y minijuegos

Archivos: `AbilityBookWindow.cs`, `BookMiniGameRuntime.cs`,
`MedkitRushMiniGame.cs`, `LevelObjectivesPanel.cs`, `Bookshelf.cs`,
`PlayerDeathHandler.cs`, y el clima (`SnowSystem`/`RainCurse` — buscar).

### E1 · Bug: no se puede sacar al Centro con "Salir"

El botón que debería sacar al Centro del minijuego no funciona. **Arreglar
esto primero**, porque E4 depende del mismo camino de salida.

- Seguir el botón "Salir" hasta el final y ver dónde se corta. Revisar
  `bookReadingAbsorbed` y quién lo limpia.

### E2 · Bug: "La cura que cae" carga el minijuego 1

`MedkitRushMiniGame.Index = 3`, pero al abrirlo sale el 1.

- Rastrear el despacho en `BookMiniGameRuntime` / `BookshelfChallenge`:
  probablemente el índice no se propaga y cae al default.

### E3 · Rediseño de "La cura que cae"

La versión actual no es lo pedido. Debe ser:

- Caen **botiquines con efecto de meteorito pero rosas**, que curan al
  **Centro de Energía** (no a una bola genérica).
- El Centro aguanta `n` segundos (según dificultad) hasta que el **veneno
  deja de hacer efecto**: sobrevivir = ganar, como si se hiciera inmune.
- También caen **serpientes**; cada picadura **sube la intensidad y el daño
  del veneno** de forma permanente para esa partida.
- **Punto de no retorno por dificultad**: con *Fácil* 7 picaduras todavía
  se puede ganar usando bien los botiquines; *Normal* 5; *Difícil* 3. Pasado
  ese número, el veneno supera a la curación máxima posible y se pierde sí o
  sí.
- **Esto hay que barrerlo con el simulador**, no estimarlo: modelar la
  curación máxima alcanzable (todos los botiquines) contra la curva de
  veneno, y ajustar el incremento por picadura hasta que el cruce caiga
  exactamente en 7 / 5 / 3.
- Reusar el arte de meteorito que ya existe (`MeteorVisualFactory`) tintado
  de rosa, y `MedkitSpriteFactory` que ya está hecho.

### E4 · Morir con un minijuego abierto lo cierra

Hoy el minijuego queda encimado al Game Over.

- Detectar la muerte **en el primer instante** y cerrar el minijuego como si
  se hubiera pulsado "Salir" (usa el camino arreglado en E1): sin pausarlo,
  sacando al Centro.
- Dejar la cámara enfocando la animación de muerte, y recién después el
  Game Over.

### E5 · Botón Play/Resumen oculto bajo clima

Cuando nieve, hielo o lluvia estén **encima del libro**, ocultar el botón
sin excepciones.

### E6 · Libros más grandes

Aprovechar el espacio que hoy ocupan los objetivos.

- Con un minijuego abierto, **ocultar los objetivos** (va adentro de
  `LevelObjectivesPanel`, que ya es el dueño de su visibilidad — regla 3).
- Crecer el libro a lo ancho y a lo alto manteniendo proporción: a la
  izquierda queda la miniatura de la partida, el resto es libro.
- **Calibrar con la ventana NO fullscreen**, que es tamaño fijo: ahí debe
  verse "usando todo el espacio posible".
- Poner un **ancho máximo** para que en pantallas anchas no salgan librotes.

---

# BLOQUE F — Ruleta y huevos de pascua

Archivos: `EggRouletteReward.cs`, `EggConfetti.cs`,
`GambleWheelSpriteFactory.cs`, `SecretEgg.cs`, `GameplayHudHider.cs`.

### F1 · Partículas del huevo

Al romperse, **reusar las partículas de caritas de gato** de la lluvia de
fiesta que sale al rescatar gatitos (buscarlas; están hechas).

- Salen **a mucha velocidad, en todas direcciones, muchas, sin gravedad**.
  Antes caían como confeti; ahora tiene que sentirse como algo muy bueno.

### F2 · La ruleta tapa todo lo demás

Mientras la ruleta está activa no debe verse **ninguna** ventana, alerta,
mensaje del Gato ni frase de las sombras del espejo.

- `GameplayHudHider.Hide()` + `OverlaySpeechBubble` (que ya sabe callarse
  con `FullScreenPanels.AnyOpen` — quizá alcance con registrar la ruleta ahí).

### F3 · Recoger o apostar

Hoy las 3 habilidades se entregan solas. Ahora, al terminar de girar:

- Dos botones: **Recoger recompensa** y **Apostar en la ruleta**.
- Si apuesta, la ruleta se abre **ÚNICAMENTE** con esas 3 habilidades ya
  seleccionadas en el inventario de apuesta, en **dificultad media**, y con
  el inventario de ganancia posible ya actualizado. (Subrayado por el
  usuario: que no se abra con otra cosa.)

### F4 · Interfaz de la ruleta

- **Botón de cerrar sin apostar bien visible** — hoy no se encuentra.
- Diseño: un **libro abierto de dos páginas** con la división apenas
  marcada, repartiendo la interfaz entre las dos hojas para que se lea como
  una sola (la interfaz es alargada y no entra en una hoja). Encaja con que
  el juego es de libros.
- Estilo **morado, llamativo**, con partículas emanando de los elementos, de
  la animación y de los contornos, como magia. Contorno del libro morado.
- Reusar `BookPageSpriteFactory` para las hojas si sirve.
- Ver *Entrada que falta* arriba sobre la paleta.

---

# BLOQUE G — Calavera lanzahuesos

Archivos: `Skeleton.cs`, `SkeletonSpriteFactory.cs`, `SkeletonSpawner.cs`,
`BoneProjectile.cs`, `LastStandBoneBurst.cs`.

### G1 · Tres veces más fuerte

HP y daño ×3 respecto a lo actual.

### G2 · Barra de HP bien puesta

Hoy está en el pecho y es delgadita como la de un slime chico. El enemigo
mide ~1.7–1.8 losas: la barra va **encima de la cabeza** y más gruesa, a
escala de su tamaño.

### G3 · Pivote en los pies

A veces camina sobre huecos porque el centro se toma desde el medio del
sprite y, siendo alto, los pies le sobresalen hacia abajo.

- Mover el pivote del sprite a los pies (o corregir el offset del collider)
  para que la celda que pisa sea la de los pies.

### G4 · Ataque de huesos en dos vueltas

Hoy hace un 360 lanzando huesos. Ahora:

- Al terminar el 360, **repite en sentido contrario** (de 360 a 0).
- Entre las dos vueltas, **máximo 1 segundo**, para que se lea como un solo
  ataque de dos direcciones.
- **No más huesos por vuelta** — la cantidad la sube la dificultad:
  **Difícil = 2× Normal**, **Fácil = ½ Normal**. El daño también escala con
  dificultad.

### G5 · Magia morada

Mismo efecto de electricidad morada emanando que la ruleta de F4
(componente compartido: hacerlo una sola vez y usarlo en los dos).

---

# BLOQUE H — Araña: soltarse del arpón

Archivo: `SpiderHarpoonWeb.cs` (+ `SpiderAI.cs`).

Hoy el agarre no se puede forcejear y termina con el mordisco. Cambia a:

### H1 · Soltarse a dagazos

- Se rompe **solo** tras recibir `n` dagazos. **Solo cuenta la cantidad**:
  ni el daño ni nada más influye.
- `n` aleatorio por dificultad: **Fácil 2–5, Normal 3–7, Difícil 4–8**.
- **Sin feedback** de cuántos faltan.

### H2 · La araña corre hacia la Grieta

Mientras el jugador está enganchado, la araña corre **a su máxima
velocidad** hacia la Grieta más cercana, para que lo electrocute (el ataque
de la Grieta es el más letal). Es su única prioridad en ese estado.

### H3 · El jugador queda expuesto

Mientras forcejea recibe daño de los enemigos cercanos — **salvo de la
propia araña**, que en ese estado solo corre.

Nota: el `PlayerInputLock` actual quita el control entero. Revisar que el
jugador **sí pueda dar dagazos** mientras está agarrado; si el candado lo
impide, hay que permitir la daga explícitamente.

---

# BLOQUE I — Slimes que roban loot

Archivos: `Slime.cs`, `SlimeLootStomach.cs`, `SlimeSpawner.cs`,
`CoinPickup.cs`, `HoleFall.cs`.

`SlimeLootStomach` ya existe y ya se traga el loot — **esa es la base**.

### I1 · Se retiran con el botín

Al acumular `n` monedas, el slime decide volver a su hueco de spawn:
simula que recupera la energía que el jugador le quita.

- Llega al hueco → **desaparece el loot** que llevaba → el slime vuelve a la
  superficie **curado y sin loot**.

### I2 · Cuánto aguanta cada uno

`n` es un rango aleatorio que depende de:

- **Tamaño**: los grandes (menos divisiones) tienden a juntar hasta **10**;
  los más chicos, **2**.
- **Dificultad**: en Difícil pueden robar hasta **15**.
- Las **flechas no cuentan** para ese tope, solo las monedas.

### I3 · El loot se divide con el slime

Un slime no muere: se divide. El loot también.

- Un grande con 10 se parte en dos de 5.
- Así hasta el más chico, que **sí muere** y es **el único que suelta el
  loot al piso**.
- Para recuperar todo hay que vencer a todas las divisiones.
- Si tras dividirse un hijo **ya supera su propio `n`**, se retira de
  inmediato a dejarlo. Si le tocó poco, sigue peleando y recogiendo lo que
  atraviese.

### I4 · Loot perdido en los huecos

Hoy, si un slime cargado cae a un hueco, el loot queda flotando en medio del
agujero. Debe **perderse**, como si se hubiera ido abajo con él.

**Simulador:** `Tools/sim_slime_loot.py`. Control: el reparto actual.
Verificar que la suma del loot se conserva en las divisiones y que no se
duplica.

---

# BLOQUE J — Tutorial: el Gato se disfraza de conejo

Archivos: `RooftopTutorial.cs`, `TutorialCat.cs`, `EasterRabbit.cs`,
`RabbitSpriteFactory.cs`, `CatSpriteFactory.cs`.

### J1 · Cambiar la despedida

Hoy el Gato dice que espera arriba porque los enemigos toman gatos
prisioneros. Ahora explica que **se disfraza de conejo**: los enemigos solo
apresan gatos, y de "conejo" pasa desapercibido durante la pelea.

Texto en español neutro de México, con el tono de torre/princesa/dragón que
ya usa el juego.

### J2 · La transformación

- Explosión de **caritas de gatito de colores** (las mismas partículas de la
  lluvia de fiesta — ver F1, es el mismo recurso).
- El Gato **desaparece con la explosión** y en ese mismo instante aparece el
  conejo, de modo que las partículas tapen el cambio.
- Mismo diseño y animación que el conejo de los huevos de pascua
  (`RabbitSpriteFactory`), desde el tutorial.

### J3 · El conejo ya se mueve mientras el jugador lee

- En cuanto se transforma, empieza a moverse por los alrededores del punto
  del cambio.
- **Reusa el movimiento que `EasterRabbit` ya tiene** para cuando encuentra
  el último huevo y se queda deambulando alrededor — pero con la posición
  del **jugador** en vez de la del huevo.

### J4 · El conejo es un aliado visible

- **Barra de HP verde** (la de aliado), para que se lea como alguien que
  ayuda y no como un conejo dando vueltas.
- **Profundidad por debajo de enemigos y aliados**: es chico, va atrás.
  Usar `GroundDepth` con un offset propio, no un `sortingOrder` suelto.

---

# BLOQUE K — Textos y detalles sueltos

### K1 · Frases del Gato al revivir

- **Agregar más frases.**
- **Bajar la frecuencia a 1/10 de la actual**: que hable en cada caída
  cansa; así cada frase pesa más.
- Buscar dónde está la probabilidad hoy (`CatDialogue.cs` /
  `RespawnCatCinematic`).

### K2 · Frases de la sombra del espejo

Más frases en `MirrorShadePhrases.cs` (hoy son 7, con bolsa barajada y la
corrección de costura ya adentro — **mantener esa estructura**).

- Que referencien el cristal roto y que las sombras quieren que lo repares
  para enmendar tu error.

### K3 · Profundidad del arco apuntando hacia arriba

Archivo: `PlayerBowVisual.cs`.

- Apuntando **hacia arriba**, el arco debe quedar **parcialmente tapado por
  la cabeza** del jugador (hoy sale encima, al revés de la perspectiva).
- Apuntando **hacia abajo**, el arco sí va encima. Es un cambio de orden
  según la dirección de apuntado.

---

# BLOQUE L — Habilidades especiales como cartas verticales

**Pedido después de arrancar el lote**, a hacer al final. Referencia visual
enviada por el usuario: una pantalla de "ELIGE UNA VENTAJA" con tres cartas
verticales lado a lado.

Lo que define esas cartas, leído de la referencia:

1. **Formato vertical**, alto bastante mayor que el ancho, con marco grueso y
   esquinas redondeadas; la carta elegida lleva un halo claro alrededor.
2. **Tres franjas apiladas**: arriba la CATEGORÍA en mayúsculas sobre fondo
   oscuro; en medio la ilustración grande sobre un fondo de color saturado
   con textura sucia; abajo el NOMBRE sobre una banda del mismo color pero
   más clara.
3. **Un color por categoría** (verde supervivencia, rojo combate, ámbar
   movilidad en la referencia). Acá hay que mapear un color por familia de
   habilidad nuestra.
4. **Al pie, en texto chico, el efecto numérico** con la forma `antes > después`.

### Cómo hacerlo acá

- **El dibujo de cada habilidad YA EXISTE**: `AbilityIconRegistry.Get(type, size)`
  los genera a tamaño arbitrario. La carta es un MARCO alrededor de ese
  ícono, no arte nuevo por habilidad.
- **Una sola fábrica de cartas**, con el color y los textos como parámetros,
  igual que `MoodIconFactory` o `BarRowSpriteFactory`. Nada de una carta
  hecha a mano por habilidad.
- Los nombres salen de `AbilityPickup.GetLabel`, los niveles de
  `AbilityUpgradeRegistry`.
- Reusar `ArcaneAura` (creado en el bloque F) para el halo de la carta
  seleccionada, en vez de un segundo sistema de brillo.
- **Dónde se usa**: revisar antes TODOS los sitios que hoy muestran una
  habilidad en lista o cuadrito —la ruleta de huevos, la tienda, el panel de
  apuestas, `EnergyCenterAbilityIcons`, el libro— y decidir cuáles pasan a
  carta. Pasar solo los de ELECCIÓN; una carta vertical no sirve como
  indicador chico al lado del Centro.
- Verificar con render PIL al tamaño real antes de darlo por bueno, y
  comparar contra la captura de referencia.

# ESTADO — LOTE COMPLETO

Los doce bloques están hechos y verificados. Lo único que queda del lote es
mirarlo corriendo en Unity.


| bloque | estado | simulador |
|---|---|---|
| A — Grieta: escarabajos y murciélagos | **hecho** | `sim_grieta_escarabajos.py` |
| B — Centro de Energía | **hecho** | `sim_centro.py` |
| C — Lazo Eléctrico | **hecho** | `sim_lazo_v2.py` |
| D — HUD y pausa | **hecho** | `sim_hud_pausa.py` |
| E — Libros y minijuegos | **hecho** | `sim_libros.py`, `sim_cura_que_cae_v2.py` |
| F — Ruleta y huevos | **hecho** | `sim_ruleta.py` |
| G — Calavera | **hecho** | `sim_calavera.py` |
| H — Araña: soltarse a dagazos | **hecho** | `sim_arana_slime.py` |
| I — Slimes que roban loot | **hecho** | `sim_slime_loot.py`, `sim_arana_slime.py` |
| J — Tutorial: Gato → conejo | **hecho** | `sim_conejo_y_textos.py` |
| K — Textos y arco | **hecho** | `sim_conejo_y_textos.py` |
| L — Cartas verticales | **hecho** | `sim_cartas.py` |

## (Cerrado) Lo que faltaba de I

**I4 ya está** (el loot se pierde en el pozo; la causa era que
`DiedInTheVoid` comparaba subcadenas y "Caído al vacío" no contiene ni
"hueco" ni "lava"). Faltan I1, I2 e I3:

- El estómago ya existe y funciona: `SlimeLootStomach`, con `stomach`,
  `Swallow`, `Spill` y `Discard`. **Esa es la base, no escribir otra.**
- La división está en `Slime.cs:422` (`hasSplit`) →
  `SlimeSpawner.TrySplit(...)`. Ahí es donde hay que repartir el contenido
  del estómago entre los dos hijos.
- `Slime` ya tiene el concepto de `Tier` (cuántas veces puede partirse):
  sirve directo para "los grandes acumulan más".
- El retiro al hueco de spawn: `SlimeSpawner` ya sabe de qué agujero salió
  cada slime — buscar ese campo antes de agregar uno.

# Orden de ejecución

Agrupado para no releer los mismos archivos dos veces:

1. **A** — Grieta (escarabajos y murciélagos)
2. **B** — Centro de Energía
3. **C** — Lazo Eléctrico *(depende de B: sombra y Centro)*
4. **D** — HUD y pausa
5. **E** — Libros y minijuegos *(E1 antes que E4)*
6. **F** — Ruleta y huevos *(F4 antes que G5: comparten el efecto morado)*
7. **G** — Calavera
8. **H** — Araña
9. **I** — Slimes
10. **J** — Tutorial y conejo
11. **K** — Textos y arco
12. **L** — Cartas verticales de habilidades *(pedido después; va al final
    porque toca pantallas que los bloques F y G acaban de cambiar)*

Al cerrar cada bloque: simulador con control que falla + `compile.sh`, y
anotar en el reporte lo que quedó pendiente de ver en Unity.
