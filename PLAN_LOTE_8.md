# Lote 8 — pendiente

Ocho ajustes. Cada uno trae: qué se pidió textual, dónde está el código, qué
encontré al mirarlo antes de tocar nada, y cómo se verifica.

Reglas de siempre: reusar antes que escribir · español neutro de México en
textos de juego · simulador con un control que FALLA · `bash Tools/compile.sh`
· nada de balance a ojo · **Unity no se abre desde acá**, así que todo lo
visual queda pendiente de confirmar ahí.

## Estado

| # | Tarea | Tamaño | Estado |
|---|-------|--------|--------|
| 1 | Empezar el nivel 1 con el Lazo apagado | chico | ⬜ |
| 2 | El Centro atado no da la vuelta: abre paso | mediano | ⬜ |
| 3 | Easter egg de la coneja: cursor, carta y lista de prioridades | grande | ⬜ |
| 4 | Ocultar "la siguiente horda se prepara" en pausa | muy chico | ⬜ |
| 5 | El loot de las zonas oscuras no se recoge ni se apuesta | mediano | ⬜ |
| 6 | **Bug: deja de poder recogerse TODO el loot** | chico | ✅ |
| 7 | Sombra de las monedas y giro de las flechas al caer | mediano | ⬜ |
| 8 | Enemigos golpean por la esquina a través de dos paredes | mediano | ⬜ |

**El 6 va primero**: es el único que rompe una partida entera, y además
sospecho que es la causa de la mitad del 5 ("se sigue recogiendo aun cuando
antes ya pedimos que no" puede ser otra cosa, pero conviene descartarlo).

Orden sugerido para el resto: 4, 1, 7, 8, 2, 5, 3.

---

## 1. El nivel 1 empieza con el Lazo apagado

> "Al empezar el primer nivel explica la tensión pero player aún no tiene
> tensión porque tiene el lazo prendido por default: hay que empezar el nivel
> con el lazo apagado para aumentar la tensión y que la explicación de la
> tensión se quite, y si en ese momento aún no se enlaza con el centro, debe
> hacerlo en automático."

**Dónde.** [StaticPullAbility.cs:408](Assets/Scripts/StaticPullAbility.cs:408),
el bloque que saca `"LA BARRA MORADA ES TU TENSIÓN"` cuando
`LevelHasReallyStarted()`.

**El problema, y es de sincronía.** La explicación sale al empezar el piso 1,
pero la tensión **sube solo cuando el Lazo está desconectado** — y el Lazo
viene prendido de fábrica (`Enabled = true`, y el tutorial lo entrega
encendido). Así que el jugador lee una explicación sobre una barra que en ese
momento no se mueve.

**Lo pedido son tres cosas, y conviene no mezclarlas:**

1. **Empezar el piso 1 con el Lazo apagado**, para que la tensión suba de
   verdad y la explicación hable de algo que está pasando.
2. **Que la explicación se quite** cuando deje de aplicar.
3. **Que se enlace automáticamente** si en ese momento todavía no lo hizo.

**Lo que ya existe y hay que reusar.** `StaticPullAbility.Suspend`/`Resume`
(del lote 7) hace exactamente "apagado temporal sin tocar la preferencia del
jugador ni sacar cartel". Apagar con `Toggle` escribiría en `PlayerPrefs` y
dejaría el Lazo apagado la próxima partida, que no es lo pedido.

**La duda que hay que resolver mirando el código:** qué significa "que se
quite" — si la explicación desaparece sola al reconectarse, o si se quita al
cumplirse la condición. Y cuándo termina el apagado inicial: al reconectar,
al pasar X segundos, o al bajar la tensión.

**Verificación.** Un simulador del arranque del piso 1 que compruebe que la
tensión sube durante la explicación, que el Lazo vuelve solo, y que la
preferencia del jugador no quedó escrita. Control: el arranque de hoy, con el
Lazo prendido y la tensión clavada en cero mientras el cartel explica.

---

## 2. El Centro atado no da la vuelta: abre paso

> "Cuando el camino es estrecho de una sola loseta del piso y el player cruzó
> por ese estrecho con el lazo prendido: si durante ese momento un enemigo va
> pasando por esa sección del piso, el path detecta que no hay camino por ahí
> e intenta sacarle la vuelta volviéndose hacia atrás cuando no tiene
> sentido. Debería seguir aun cuando el camino está ocupado, se debe buscar
> abrir paso. Eso de evitar paths bloqueados es comportamiento de enemigos
> creo, pero este caso no aplica porque el centro va amarrado se supone, solo
> con mucha distancia se separa."

**Dónde.** `EnergyCenterEffects.DriftTowardPlayer`, que es como el Centro
atado sigue al jugador:

```csharp
List<Vector2> route = GridPathfinder.FindPath(current, desired,
    obstacleTilemaps, avoidHazards: true);
```

**Por qué pasa.** `GridPathfinder` trata a los `DynamicObstacles` como pared
([GridPathfinder.cs:385](Assets/Scripts/GridPathfinder.cs:385)). Eso está
bien para un enemigo que camina: rodear a otro bicho es lo correcto. Pero el
Centro **va atado**: no está buscando un camino, está siendo arrastrado. Con
un pasillo de una celda ocupado, el pathfinder le devuelve el rodeo largo —
o nada— y el Centro se da media vuelta.

**La idea del arreglo.** Que el Centro atado pida la ruta **ignorando los
obstáculos dinámicos** y respetando solo las paredes de verdad. El usuario lo
dijo con precisión: el Centro va amarrado, no navegando.

**Lo que hay que mirar antes:** `FindPath` tiene una sobrecarga con
`treatBarricadesAsWalkable`, que ya distingue entre pared de tilemap y
bloqueador dinámico. Puede que alcance con eso o puede que haga falta un
parámetro nuevo; hay que leer `GridPathfinder.IsWalkableCell` antes de
decidir.

**Y el riesgo:** ignorar dinámicos también ignora puertas, estantes y cofres.
Un Centro que atraviesa un cofre sería otro bug. Hay que distinguir "criatura
parada ahí" de "mueble sólido".

**Verificación.** Un simulador con un pasillo de una celda, el jugador de un
lado y un enemigo en el medio: el Centro tiene que terminar del lado del
jugador en vez de retroceder. Control: la ruta de hoy, midiendo que da media
vuelta.

---

## 3. El easter egg de la coneja

> "Otro easter egg sin explicar: al poner el cursor sobre la coneja debe salir
> el cursor apuntando con el dedo y dar clic abrir el libro de ayuda del gato
> con la página de explicación de la coneja, con una card dibujada de la
> coneja como si fuera una habilidad con título, sprite y pequeño texto
> poético de la explicación, y afuera del card poner todo ya detallado. Y el
> player podrá seleccionar el orden del tipo de ayuda o guía que quiere
> recibir, que por defecto debe estar en perseguir a los huevos de pascua,
> pero tendrá fallback como una lista ordenable con clics para seleccionar el
> objetivo que tendrá la coneja para buscar, en caso de que una no exista
> seguir con las otras ayudas en orden de prioridad. Y bug que veo que sigue
> es que aparezco spawneado en el primer nivel y la coneja no deja de
> seguirme en vez de ir por los huevos que es el default para guiar."

**Es la tarea más grande del lote y son cuatro cosas distintas:**

1. **El cursor de manita sobre la coneja.** Ya existe `HandCursorFactory`
   (`MedkitRushMiniGame.SwapCursor` lo usa). Falta detectar el hover sobre un
   objeto del mundo, que es distinto a un botón de interfaz.
2. **Abrir el libro de ayuda en la página de la coneja.** Hay que ver qué
   libro es: `CatCodex`/`CatCodexWindow` es el candidato — ya es "el libro del
   gato" con entradas descubribles.
3. **La carta de la coneja**, con el formato de las cartas de habilidad.
   `AbilityCardFactory` ya existe y lo usa la ruleta.
4. **La lista ordenable de prioridades**, que es lo único que cambia
   comportamiento: hoy el orden está escrito a mano en
   `EasterRabbit.TryPickTarget` (huevos → gatitos/cofres → cajas). Hay que
   sacarlo a algo que el jugador pueda reordenar y que se guarde.

**Y el bug del final es aparte, y es el que conviene mirar primero.** En el
lote anterior se cambió la coneja a prioridades y se midió que con el alcance
nuevo (24) se queda sin destino el 0% del tiempo. Si al aparecer en el piso 1
sigue pegada al jugador, hay algo que el simulador no está viendo:

- Puede que al **spawnear** no haya huevos todavía (el generador los coloca
  después), y la coneja se quede anclada al jugador sin volver a mirar.
- Puede que `SpawnForFloor` la cree antes que los huevos y nadie vuelva a
  preguntar.
- Puede que el ancla se recalcule solo al replanificar y la primera
  planificación se haga con el piso vacío.

Es una hipótesis que se puede confirmar leyendo el orden de arranque del
generador, y conviene hacerlo **antes** de construir las otras tres partes.

**Verificación.** Para el bug: un simulador del orden de arranque que
compruebe que la coneja elige destino después de que existan los huevos.
Para la lista: que el orden por defecto sea huevos y que reordenarla cambie a
quién persigue, con el fallback entrando cuando el primero no existe.

---

## 4. En pausa no se ve "la siguiente horda se prepara"

> "En menú pausa hay que ocultar la ventana de 'la siguiente horda se
> prepara'."

**Dónde.** [RoundManager.cs:499](Assets/Scripts/RoundManager.cs:499),
[571](Assets/Scripts/RoundManager.cs:571) y
[689](Assets/Scripts/RoundManager.cs:689) ponen ese texto.

**Lo más probable, por lo que ya se vio dos veces en este proyecto:** ese
cartel se reafirma por cuadro, igual que el minimapa y la barra de tienda — y
entonces `GameplayHudHider` lo apaga y él se vuelve a prender. Si es así, el
arreglo es el mismo del lote 7: que pregunte por el estado en su propio
`Update` en vez de que lo apaguen desde afuera.

**Hay que confirmar cuál es el caso antes de tocar:** si es un hijo del Canvas
que el escondite ya apaga, entonces el problema es otro y hay que buscarlo.

**Verificación.** Un simulador que compruebe que con el menú abierto el cartel
no se ve. Control: la condición de hoy.

---

## 5. El loot de las zonas oscuras no se recoge ni se apuesta

> "El loot que está en las zonas oscuras debería tener cierta opacidad
> reducida o ponerles algún efecto oscuro para dar la ilusión de que esos
> items no se pueden recoger porque están en zona bloqueada, y añadirles esa
> funcionalidad: que no se puedan recoger ni apostar en la ruleta (ni los debe
> detectar). Actualmente salen con sprite normal por debajo de la niebla gris
> pero sigue dando el feeling de poder recoger dicho loot y se sigue
> recogiendo aun cuando antes ya pedimos que no. Revisa si ya está
> implementado con bug, corrígelo, o si no implementa esta función."

**Lo revisé: NO está implementado.** `PickupBase` no menciona `DarkZone` por
ningún lado. Así que no es un bug de algo existente — es la función que falta.

**Lo que ya existe y hay que reusar.** `DarkZone.ZoneAt(point)` devuelve la
zona oscura que contiene un punto, o null, y ya lo consultan `FogCloak`,
`SecretEgg` y el minimapa. Es la misma pregunta.

**Son tres puertas y conviene cerrarlas en el mismo lugar:**

1. **No se recoge.** `PickupBase.Update`, donde ya está el
   `if (CollectionSuspended) return;`.
2. **No se apuesta.** `LuckyDiceStake.Describe`, que es el filtro de qué entra
   a la mesa — ahí mismo rechaza las llaves.
3. **Se ve apagado.** Bajarle la opacidad o teñirlo mientras esté en zona
   oscura, y devolverlo al salir (la zona se puede limpiar: `ZoneAt` ya
   descarta las `cleared`).

**Lo delicado:** la zona oscura se puede **limpiar** durante la partida, y
entonces ese loot tiene que volver a ser normal. O sea que no alcanza con
decidirlo al caer: hay que preguntarlo cada tanto.

**Verificación.** Un simulador que ponga loot dentro y fuera de una zona
oscura y compruebe las tres puertas, más que al limpiar la zona todo vuelva a
la normalidad. Control: el comportamiento de hoy, que lo deja recoger.

---

## 6. Bug: deja de poder recogerse todo el loot — ✅ HECHO

> "Bug: me quitó la posibilidad de recoger el loot. Empecé la partida normal y
> de repente player ya no pudo recoger ningún tipo de loot del suelo, abrí
> cofre y tampoco, paso por encima y mantiene el loot ahí sin agarrarlo."

**Tengo un sospechoso concreto y encaja con el síntoma.**

`PickupBase` tiene un candado global para pausar la recogida:

```csharp
public static bool CollectionSuspended => collectionHolds > 0;
```

El único que lo toma es `PlayerDeathHandler`:

```csharp
private bool lootPausedByDeath;          // <- de INSTANCIA

private void PauseLootForDeath()  { if (lootPausedByDeath) return; lootPausedByDeath = true;  PickupBase.SuspendCollection(); }
private void ResumeLootAfterDeath(){ if (!lootPausedByDeath) return; lootPausedByDeath = false; PickupBase.ResumeCollection(); }
```

El par es idempotente **dentro de una instancia**. Pero `collectionHolds` es
**estático** y `lootPausedByDeath` es **de instancia**: si el jugador se
destruye y se vuelve a crear mientras está suspendido —recarga de escena,
cambio de piso, reaparición— la instancia nueva arranca con
`lootPausedByDeath = false` y nadie suelta el hold. El contador queda en 1
**para el resto de la partida**, y eso es exactamente el síntoma: no se
recoge nada, ni del piso ni de un cofre, y el loot se queda ahí.

Hay dos escapes (`SaveSlots` y `Shop` llaman a `ResumeAllCollection`), pero no
cubren todos los caminos — por eso aparece "de repente".

**Hay que confirmarlo leyendo cuándo corre cada uno**, y el arreglo honesto no
es sumar un tercer `ResumeAllCollection`: es que el candado no pueda quedar
colgado. Las opciones a evaluar son que el hold viva donde vive su dueño, o
que se suelte al arrancar la partida igual que `StaticPullAbility.ClearSuspensions`.

**Confirmado, y la prueba estaba al lado.** `PlayerDeathHandler.Awake` ya
suelta DOS supresiones globales que pudieron quedar tomadas por la vida
anterior:

```csharp
OverlaySpeechBubble.ResumeAfterGameOver();
AbilityUnlockBanner.ResumeAfterGameOver();
```

La de la recogida es exactamente la misma clase de cosa y era la única de las
tres que faltaba. Se agregó `PickupBase.ResumeAllCollection()` ahí, junto a
sus dos hermanas.

Y se cerró el otro lado con un `OnDestroy` que suelta la pausa si el objeto se
va con ella tomada — así no queda esperando a que alguien nazca. Las dos son
idempotentes (`lootPausedByDeath`), así que una muerte que sí pasa por
"reintentar" no suelta dos veces.

La pausa sigue haciendo su trabajo: al morir se toma **antes** de escupir la
energía (si no, el imán la levantaría en el mismo cuadro en que aparece) y se
devuelve al reintentar.

Verificado con `Tools/sim_recogida_trabada.py`, que reproduce la máquina de
estados —morir, recargar la escena sin reintentar, volver a nacer— con y sin
cada red. El control falla.

---

## 7. Sombra de las monedas y giro de las flechas

> "Agregar el mismo tipo de sombra ovalada en las monedas para que dé una
> mejor ilusión de flotar aunque sea cerca del suelo. Adicional, las flechas
> que caen al piso caen todas en la misma dirección apuntando hacia la derecha
> y no se siente natural: animar giro que se detenga cuando la flecha deja de
> caer al tocar el piso, quedando en rotación aleatoria dependiendo de la
> intensidad del giro, que se decide dependiendo del loot."

**Son dos cosas sin relación entre sí más que el archivo.**

**La sombra de la moneda.** `CoinPickup` **ya tiene** una sombra ovalada — es
una de las cuatro copias del generador que encontré en el lote 7, y su
comentario habla de "la sombra ovalada se queda CLAVADA en el piso mientras
ella se mueve". Así que la pregunta no es agregarla sino **por qué no se
está viendo**: puede estar apagada, mal escalada, o tapada. Hay que leer
`CoinPickup` antes de escribir nada, y si de verdad falta, usar
`GroundShadowSpriteFactory` (del lote 7) en vez de una quinta copia.

**El giro de las flechas.** Caen todas apuntando igual porque nadie les da
rotación. Lo pedido:

- gira mientras cae,
- **se detiene al tocar el piso**, no al cumplirse un tiempo,
- y la rotación final queda donde haya quedado, que es lo que la hace
  aleatoria sin sortearla,
- con la intensidad del giro **decidida por el tipo de loot**.

El desparramo ya sabe cuándo termina (`PickupBase.IsScattering` y
`UpdateScatter`), así que el "deja de caer" ya existe y hay que engancharse
ahí en vez de inventar un reloj.

**Verificación.** Un render de varias flechas caídas para ver que las
rotaciones se reparten, y un simulador que compruebe que el giro se corta con
el aterrizaje y no con un temporizador. Control: la caída de hoy, con todas
en el mismo ángulo.

---

## 8. Golpes a través de la esquina

> "Enemigos pueden golpear a player que está en una esquina que comparte
> esquina con otra room aunque haya paredes esquineadas de por medio, como un
> 4x4 donde hay pared arriba izquierda y abajo derecha y player y enemigo
> están en opuestos. Como que enemigo logra golpear a través de este cruce de
> paredes. Me atacó un escarabajo, no sé si la causa sea el tamaño; igual
> impedirlo en todos los tamaños y ataques, por ejemplo a distancia donde
> apuntan al player con algún proyectil."

**La causa está a la vista.** `GoblinAI.IsWithinAttackRange` es una
comparación de **distancia pura**:

```csharp
if (isRangedAttacker)
    return Vector2.Distance(myPos, targetPos) <= attackRange;
```

No hay ninguna pregunta sobre qué hay en el medio. Dos bichos en esquinas
opuestas de un cruce diagonal están a ~1.4 celdas, o sea dentro del alcance
de casi cualquier ataque cuerpo a cuerpo, aunque entre ellos haya dos paredes.

**El arreglo es una línea de visión**, y el usuario pidió explícitamente que
valga para todos los tamaños y también para los de distancia. Hay que:

1. Escribir la pregunta UNA vez —"¿hay pared entre estos dos puntos?"— con
   `GridPathfinder.IsWalkableWorld` muestreando el segmento, y ponerla donde
   todos pasen.
2. Aplicarla al cuerpo a cuerpo y al disparo.

**Lo delicado, y hay que medirlo:** una línea de visión demasiado estricta
rompe el juego al revés — un enemigo pegado al jugador en diagonal, con una
esquina de pared rozando la línea, dejaría de poder atacar nunca. El muestreo
tiene que tolerar rozar una esquina y cortar cuando de verdad hay muro.

**Y hay un caso que NO se puede romper:** los que atacan desde adentro de una
pared o a través de ella a propósito, si los hay. Hay que buscarlos antes.

**Verificación.** Un simulador con el 4x4 del reporte —paredes arriba a la
izquierda y abajo a la derecha, jugador y enemigo en esquinas opuestas— que
compruebe que no hay golpe; más un caso de diagonal limpia que SÍ tiene que
poder golpear, que es el que evita pasarse de estricto. Controles: la
distancia pura de hoy, y una versión demasiado estricta que deje sin atacar a
un enemigo con línea libre.

---

## Notas que valen para todo el lote

**Dos de estos son bugs y no ajustes** (el 6 y la mitad del 3 y del 5). Para
esos, lo primero es reproducir la causa, no escribir el arreglo: el 6 tiene un
sospechoso concreto que puede confirmarse leyendo, y el de la coneja contradice
una medición del lote anterior, así que ahí hay algo que el simulador no está
viendo.

**El 3 es mucho más grande que los demás.** Son cuatro piezas (cursor, libro,
carta, lista ordenable con guardado) y solo la última cambia comportamiento.
Si hay que recortar, el bug de la coneja y la lista son lo que vale; el cursor
y la carta son presentación.

**El 8 toca combate.** Cualquier cambio ahí puede dejar enemigos sin poder
atacar, que es peor que el bug original. El simulador tiene que traer el caso
que debe SEGUIR funcionando, no solo el que hay que cortar.
