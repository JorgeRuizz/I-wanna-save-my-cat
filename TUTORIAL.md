# Análisis del tutorial del techo — para recortar

**Fecha:** 2026-10-17 · **APLICADO el 2026-10-17**, con una excepción: se
mantiene al gato como narrador y el lore original (*I wanna save my princess*),
así que el paso 6 (reescribir con el lore de la sección 9) **no se aplicó**.

Resultado real: **37 cuadros → 17** y **1 030 palabras → 332** (−68%). Lo que
queda sin hacer está al final, en "Lo que no se aplicó".

**Objetivo (textual):** *"Quiero que el tutorial sea lo más resumido y entendible
posible, sin tanto texto ni explicaciones, solo que se entienda bien el lore"*.
O sea: el criterio de éxito es **menos texto y menos pasos**, conservando que el
lore se entienda.

---

## El estado actual, en números

| | Hoy | Propuesta |
|---|---|---|
| Cuadros de diálogo que hay que cerrar a mano | **33** | **11** |
| Palabras de diálogo (camino limpio) | **920** | **~180** |
| Lectura pura (a 2.5 palabras/s) | **6 min** | 1 min 12 s |
| Duración total estimada del nivel 0 | **8 a 12 min** | **~3 min** |

Desglose del texto: 25 líneas del gato (612 palabras), 7 del Centro de Energía
(119), la pregunta con sus 3 opciones y su respuesta (131), 2 notas de la tienda
(78), 3 líneas de error del ejercicio (79) y 2 carteles en el mundo (11).

---

## El hallazgo principal

**El 31% del tutorial explica sistemas que no existen en el techo.**

`ProceduralLevelGenerator.HideSceneFurnitureForRooftop` apaga en el nivel 0 las
Grietas, las estanterías, los cofres, las cajas de escena, el baúl y las jaulas.
Y aun así el tutorial dedica ~285 palabras a:

| Tema | Palabras | Por qué no aplica en el techo |
|---|---|---|
| Las Grietas están ciegas ante un converso | **50** | No hay Grietas. Es la línea más larga del juego. |
| Esperar al enemigo "del medio" | 38 | Los enemigos suben **de a uno**, nunca hay un medio. |
| Estanterías, baúl de ronda máxima, cofres forzados | 71 | Los tres están apagados. El baúl es imposible: `RoundManager` no corre en el nivel 0. |
| La Tienda, abierta a la fuerza | 95 | El propio texto admite *"ahora no te alcanza para nada"*. |
| Donar energía al Centro | 31 | El Centro ya trae su propio cartel: *"Tienda del Centro (E)"*. |

**El tutorial del techo está explicando el nivel 1.** Ese es el patrón, y es el
que más palabras explica por sí solo.

---

## Los seis recortes que hacen el 69% del trabajo

| # | Qué se saca | Palabras | Motivo |
|---|---|---|---|
| 1 | La pregunta con 3 respuestas | **131** | Examen de lectura sin consecuencia, y el ejercicio de empujar el Centro ya enseña lo mismo **haciéndolo**. |
| 2 | 4 de las 5 líneas de Flechas de Luz | **136** | Hablan de Grietas y de pelea en grupo; no hay ni una cosa ni la otra. |
| 3 | 5 de las 7 líneas del Centro | **113** | Repiten el bucle temporal y explican una tienda que se abre sola. |
| 4 | Las tres fuentes de habilidades | **71** | Los tres objetos están apagados. |
| 5 | La apertura forzada de la Tienda | **95** | Hasta 125 s de espera por un catálogo que no se puede usar. |
| 6 | 2 de 3 líneas de escaleras + 2 de 3 de la Sombra | **91** | El hueco mata solo, el enemigo se ve trepar solo, el candado dorado ya está dibujado. |
| | **Total** | **637 (69%)** | |

Los seis son **borrados puros**: no tocan ninguna mecánica. Por sí solos llevan
el tutorial de 920 a 283 palabras y de 33 a 18 cuadros.

---

## Las repeticiones

**El bucle temporal se explica CUATRO veces**: el gato en el minuto uno (32
palabras), la nota de la tienda (37), el Centro 3/7 (12) y la Sombra 2/3 (19,
desde otro ángulo). Con una vez alcanza — y es de las cosas que sí tienen que
quedarse, porque cambia cómo se juega.

---

## Dos defectos de verdad que aparecieron de paso

Verificados en el código, no son opinión:

### 1. Saltarse el tutorial te quita las Flechas de Luz

`GiveWhatTheTutorialWouldHaveGiven()` (`RooftopTutorial.cs:938`) solo entrega
`SpecialAbilityType.Sombra`. La caja del tutorial también daba **4 Flechas de
Luz** (`RooftopProps`, `ForceArrowDrop(ArrowType.Luz, 4)`), y saltar destruye la
caja sin abrirla. El comentario de ese mismo método argumenta que saltar no debe
ser un castigo escondido — y hoy lo es. **Falta una línea.**

### 2. Quien acierta a la primera nunca aprende el clic derecho

La línea que explica *"empújalo con tu daga, con el clic derecho"*
(`RooftopTutorial.cs:688`) está **dentro del bucle de reintento**, después de las
dos ramas de error. El jugador que empuja bien el Centro a la primera no la lee
nunca.

Y es la única explicación que existe: `grep "clic derecho"` en todo
`Assets/Scripts` devuelve solo esa línea, el cartel del mundo (`:795`) y un
comentario de código en `PlayerMelee`. **El ataque cuerpo a cuerpo del juego se
enseña en un cartel de 7 palabras, o en ninguna parte.**

---

## Problemas de ritmo

| # | Problema | Evidencia |
|---|---|---|
| R1 | **8 cuadros seguidos, 259 palabras (~104 s) justo después de recibir la Sombra y las Flechas de Luz.** El tutorial le da juguetes nuevos y después minuto y medio de lectura antes de dejarlo probarlos. | beats 11-21 |
| R2 | La caja entrega **dos sistemas a la vez** (habilidad permanente + munición) sin un combate en medio que los separe. | `GiveCrate` → `ExplainLightArrows` |
| R3 | **El cartel que señala deja de señalar a mitad de la explicación**: `LightArrowHighlightSeconds = 26 s` contra 156 palabras (~62 s de lectura). El comentario del código dice "cubre las cuatro líneas" y hay **cinco**. | `:272`, `:287` |
| R4 | *"Acabas de aprender la Sombra"* se dice **antes** de que el jugador recoja el pickup; el cartel "¡Sombra desbloqueada!" sale después. Y *"la reconoces por el candado dorado"* apunta a una fila del HUD que puede estar todavía apagada. | `:238-248` |
| R5 | El cierre pone **61 palabras** entre el jugador y un hueco que ya está abierto con un cartel encima. Es el punto de máxima impaciencia del nivel. | beats 44-45 |
| R6 | **`SendTheCenterDown` es la única espera sin tope** (`while (!skipped)`). Todas las demás tienen techo. Quien no logre empujar el Centro solo puede salir saltando el tutorial — y así se pierde justo lo único que el ejercicio enseñaba. | `:638` |
| R7 | Topes de seguridad que suman hasta **6 min 50 s** de tutorial donde nada avanza solo: 120 s la Tienda, 120 s la tienda del Centro, 120 s la pregunta, 45 s la caja, 5 s forzados en una nota. | varios |

---

## Lo que se puede enseñar con mecánica en vez de texto

**~207 palabras**, de las cuales **145 se ahorran sin escribir una línea de
código** (ya están enseñadas y nadie lo aprovechó):

| Hoy, con texto | Ya lo enseña | Palabras |
|---|---|---|
| "Mira esos agujeros con escalera… por donde te mandan enemigos" | `EnemySpawnLaunch.SetupClimb` hace que el enemigo **trepe en pantalla** por la escalera | 27 |
| "Unos dan al vacío… por los agujeros se mira, no se baja" | Los huecos del techo son huecos de verdad: pisarlo enseña la lección en un segundo. (Y además **contradice el final**, que te obliga a entrar por un hueco.) | 22 |
| "Puedo aprender más si me donas energía…" | El cartel *"Tienda del Centro (E)"* y la tienda que se abre sola | 31 |
| "De ellas sale energía, flechas y habilidades" | La caja se rompe 10 s después y suelta exactamente eso, con dos carteles propios | 14 |
| "Mientras más tengas, más poderoso te vuelves" | El contador de energía del HUD y los "+N" flotantes | 13 |

Y dos que cuestan poco código:

- **El candado dorado**: en vez de explicarlo, hacerlo brillar una vez.
  `ArrowTypeHud.HighlightType` ya implementa exactamente ese latido para los
  botones de flecha. −18 palabras.
- **Los dos últimos goblins suben JUNTOS**: el jugador con 4 Flechas de Luz
  convierte a uno y **ve** al converso pelear contra el otro. La lección de "a
  quién convertir" se vive en 4 segundos en vez de leerse en 38 palabras. Y de
  paso desaparece la línea del enemigo extra (16 más) y su lógica.

**Lo único que valdría la pena AGREGAR:** no hay enseñanza de controles en
ninguna parte del proyecto. El tutorial gasta 920 palabras en lore y sistemas, y
**cero en moverse y disparar**. Un cartel en el mundo en el punto de aterrizaje
—"WASD para moverte · clic izquierdo para disparar", 7 palabras, que se destruya
al primer disparo— cubre el hueco más grande del tutorial actual.

---

## Choque con el lore nuevo (PLAN.md sección 9)

**~235 de las 920 palabras cuentan lore que la sección 9 deroga.** Recortar ahora
con el lore nuevo en la mano evita escribir el tutorial dos veces.

| Qué dice hoy | Qué dice la sección 9 |
|---|---|
| *"hasta el último piso están encerradas **la princesa y su gato**"* (`:100`) | La princesa **no está presa**: te acompaña. Abajo está preso **tu gato**. La línea de apertura cuenta el lore viejo completo. |
| Narra el gato (`CatName = "Tu gato"`, retrato de gato) | Quien cae en paracaídas contigo es **la princesa**, y es ella quien explica la misión. |
| *"**Yo no bajo**: ahí abajo es feo y peligroso… no pienso acabar en una jaula"* (`:598`) | **Aquí va la decisión de la princesa**, que es el interruptor del segundo jugador. Hoy ese momento es un hecho consumado con un chiste, dicho por el personaje que la sección 9 saca de ese rol. **Es la desalineación más cara: no solo cuenta lore viejo, ocupa el hueco donde va la mecánica nueva.** |
| Las **tres** opciones de la pregunta dicen "rescatar a la princesa" | El objetivo es el gato. Las tres están mal de lore — un argumento más para borrarla. |
| *"ya hemos derribado muchas torres enemigas antes"* (`:570`) | Convierte al narrador en un comando veterano. El giro busca lo contrario: algo personal. |
| *"Si ves a alguno preso, suéltalo. Ese gatito tiene mucha energía"* (`:602`) | **Vale más, pero en otro lugar**: cada jaula es una vista previa de lo que le puede estar pasando al tuyo. Dicho ante la primera jaula del nivel 1 se entiende solo, y sin hablar de energía. |

También: los **comentarios del código** afirman el lore viejo como si fuera
vigente (*"ES MI GATO, no el de la princesa"*, `RooftopTutorial.cs:35`), y van a
desorientar a quien implemente la sección 9.

---

## La propuesta: 11 cuadros, ~180 palabras, ~3 minutos

Textos en español neutro de México, tono de torre, vocabulario de PLAN 6.1
(*sellos*, *piso de la torre*, *energía* y no *monedas*, *se baja*).

| # | Beat | Quién | Texto | Pal. |
|---|---|---|---|---|
| 1 | Caída en paracaídas | — | *(sin texto, igual que hoy)* | 0 |
| 2 | La misión | Princesa | "Esta torre no se sube: se baja. En el piso más profundo tienen preso a tu gato.\nVamos por él." | 20 |
| 3 | El bucle | Princesa | "No temas morir. Tenemos un bucle temporal: si caes, vuelves a intentarlo con todo lo que ya aprendiste." | 19 |
| 4 | **Enemigo 1**, trepando por la escalera | — | *(sin texto — la escalera se explica sola)* | 0 |
| 5 | La energía | Princesa | "Lo que soltó no son monedas: es energía pura, y la energía nunca se pierde. Júntala toda." | 17 |
| 6 | Aparece la caja | Princesa | "Rompe todas las cajas que veas allá abajo. Te dejo una de muestra." | 13 |
| 7 | La Sombra *(el candado del HUD brilla una vez)* | Princesa | "Esa es la Sombra: un segundo tú, espalda con espalda. Cubre lo que no estás mirando, y es tuya para siempre." | 22 |
| 8 | Flechas de Luz *(el botón del HUD late 10 s)* | Princesa | "Las flechas doradas son de Luz: no matan, cambian de bando al que tocan. Llegan contadas." | 16 |
| 9 | **Enemigos 2 y 3, JUNTOS** | — | *(sin texto — aquí se aprende para qué sirve convertir)* | 0 |
| 10 | Por qué no bajas solo | Princesa | "Allá abajo hay sellos que no vas a poder romper a la fuerza. Por eso no bajas solo." | 18 |
| 11 | El Centro | Centro | "Soy un Centro de Energía: el único que sabe abrir esos sellos.\nDesde ahora vamos sincronizados: si uno cae, cae el otro." | 22 |
| 12 | El encargo *(aparece el cartel que lo sigue)* | Centro | "No puedo seguirte. Empújame con tu daga —clic derecho— y llévame piso por piso." | 14 |
| 13 | Meteorito → hueco | — | *(sin texto, igual que hoy)* | 0 |
| 14 | La entrada | Princesa | "Ahí está tu entrada.\nPero el Centro baja primero: empújalo tú al hueco." | 13 |
| 15 | **Ejercicio: empujar el Centro** | — | *(igual que hoy, con tope de 90 s)* | 0 |
| 16 | Listo | Centro | "Ya estoy abajo. Baja tú." | 5 |

Más los dos carteles del mundo (9 palabras). **Total: 179 palabras de diálogo.**

### Lo que se muda al nivel 1 (no se pierde)

| Texto | Nuevo lugar |
|---|---|
| "Las grietas están ciegas…" (50 pal.) | La primera vez que ves una Grieta — lo dice el Centro |
| "Espera al que está en medio de todos" (38) | Primera oleada con 3+ enemigos juntos |
| "Si ves a alguno preso, suéltalo" (28) | Ante la primera jaula, reformulado: *"Esa jaula es como la de tu gato. Rómpela."* (9 palabras) |
| Estanterías / baúl / cofres (71) | Los carteles que esos sistemas ya disparan solos |

---

## Qué debe quedarse sí o sí

**El mínimo irreducible del lore son tres frases:** *(1)* abajo está preso tu
gato, *(2)* esta torre se baja, *(3)* morir no te quita nada. Con eso el jugador
sabe a dónde va, por dónde y con qué actitud.

Y además, por motivos mecánicos:

- **El vínculo vital con el Centro** ("si uno cae, cae el otro"). Es la única
  regla del juego que puede matarte sin aviso en pantalla — y `EnergyCenterGuard`
  está apagada en el tutorial, así que el techo es el único lugar donde se puede
  *contar* sin que cueste la vida.
- **Que el Centro no te sigue y se mueve con clic derecho.** Si sale del
  tutorial, el ataque cuerpo a cuerpo no se enseña en ninguna parte.
- **Que hay sellos que no puedes romper a la fuerza.** Es el *por qué* del
  Centro: sin eso, cargarlo siete pisos se lee como una tarea impuesta.
- **Que la energía no se pierde.** Es lo único de la energía que el HUD no puede
  comunicar.
- **El ejercicio de empujar el Centro al hueco.** La única lección que el tutorial
  enseña haciendo, y la más importante de las siete horas siguientes.
- **El sistema de diálogo del gato/princesa** (retrato, nombre, no pausa el
  juego). Lo que se recorta es cuánto habla, no que hable.
- **El botón "Saltar el tutorial"**, en todos los cuadros.

Todo el resto del lore actual —la prisión, la princesa encerrada, las torres
derribadas antes, las jaulas de rehenes— es color que **no cambia una sola
decisión** del jugador en el techo.

---

## Orden de aplicación sugerido

| Paso | Qué | Ahorro | Riesgo |
|---|---|---|---|
| 1 | Borrar `AskTheQuestion()` y su llamada | −131 pal., −2 cuadros | Nulo |
| 2 | Borrar `ShowShop()` y los 3 `Say` de las fuentes de habilidades | −166 pal., −5 cuadros, −125 s de tope | Nulo |
| 3 | `ExplainLightArrows()` → 1 línea; highlight 26 → 10 s | −136 pal., −4 cuadros | Nulo |
| 4 | `GiveEnergyCenter()` → 2 líneas, sin abrir su tienda | −113 pal., −5 cuadros | Nulo |
| 5 | `ExplainLadders()` → 1 línea; Sombra → 1 línea | −91 pal., −4 cuadros | Nulo |
| 6 | Reescribir la apertura y el cierre con el lore de la sección 9 | −67 pal. | **Decisión de diseño:** implica cambiar el narrador |
| 7 | Los dos últimos goblins juntos | −16 pal. y código más simple | Chico: probar que dos a la vez sigan siendo fáciles |
| 8 | El cartel del Centro, desde que aparece y siguiéndolo | −28 pal. | Chico |
| 9 | Tope en `SendTheCenterDown`; `CrateWait` 45 → 20 | −25 s de riesgo | Chico |
| 10 | Brillo del candado dorado al desbloquear la Sombra | — | Chico |
| 11 | Agregar las 4 Flechas de Luz al saltar el tutorial | — | Nulo (**es un defecto**) |
| 12 | *(opcional)* Cartel de controles al aterrizar | +7 pal. | Nulo |

**Los pasos 1 a 5 son borrados puros** y no tocan ninguna mecánica: por sí solos
llevan el tutorial de **920 a 283 palabras (−69%)** y de **33 a 18 cuadros**. Si
hay que entregar algo sin decidir nada de la sección 9, esos cinco son el recorte.


---

# Lo que se aplicó, y lo que no (2026-10-17)

## Aplicado

| Paso | Qué | Resultado |
|---|---|---|
| 1 | Borrada `AskTheQuestion()` entera | −131 palabras, −2 cuadros |
| 2 | Borrada `ShowShop()` y las 3 líneas de estanterías/baúl/cofres | −166 palabras, −5 cuadros, −125 s de tope |
| 3 | `ExplainLightArrows()` de 5 líneas a 1; el latido del HUD de 26 a 10 s | −136 palabras, −4 cuadros |
| 4 | `GiveEnergyCenter()` de 7 líneas a 2, sin abrirle la tienda | −113 palabras, −5 cuadros |
| 5 | `ExplainLadders()` y la Sombra, de 3 líneas a 1 cada una | −91 palabras, −4 cuadros |
| 7 | Los dos últimos goblins suben JUNTOS; borrada la línea del enemigo extra | −16 palabras, y `RemainingEnemies` quedó más simple |
| 9 | Tope de 90 s en el ejercicio del Centro; `CrateWait` de 45 a 20 s | la última espera sin reloj del tutorial |
| 11 | Al saltar el tutorial ahora también se reponen las 4 Flechas de Luz | era un defecto |
| 12 | Cartel de controles al aterrizar | +7 palabras |

Más los recortes menores: la segunda mitad del bucle temporal, las dos líneas de
la energía fundidas en una, la segunda mitad de la línea de las cajas, y el
cierre acortado.

### Dos cosas que cambiaron de lugar, no de existencia

**El clic derecho ahora se explica siempre.** Era un defecto: esa línea vivía
dentro del bucle de reintento del ejercicio, así que quien empujaba bien el
Centro a la primera **nunca se enteraba de para qué sirve el clic derecho** — y
es el ataque cuerpo a cuerpo del juego entero. Ahora lo dice el propio Centro al
presentarse: *"No puedo seguirte. Empújame con tu daga —clic derecho— y llévame
contigo piso por piso."*

**Los dos últimos goblins juntos reemplazan 38 palabras.** Las que se borraron
decían *"no las gastes en el primero que se te cruce: espera al que está en medio
de todos"* — un consejo que no se podía practicar donde se daba, porque los
enemigos subían de a uno y nunca había un "medio". Con dos a la vez y cuatro
Flechas de Luz en la mochila, el jugador convierte a uno y **ve** al converso
pelear contra el otro. Siguen sin ser peligrosos: cargan `TutorialStats` (6 de
vida, 1 de daño, lentos), así que dos juntos son menos que un goblin del nivel 1.

### Y el ejercicio ya no puede colgar el tutorial

Era la única espera sin reloj (`while (!skipped)` pelado). Ahora tiene 90 s —
generoso a propósito, porque equivocarse y reintentar **es** el ejercicio y no
cuesta nada. Lo que el tope corta es quedarse trabado, no insistir. Y al
vencerse **el gato baja el Centro él mismo**: seguir al *"bájate tú"* con el
Centro todavía arriba contradiría lo único que el ejercicio acaba de enseñar.

## No se aplicó

**Paso 6 — el cambio de narradora.** Decisión del dueño: el lore se queda como
estaba, *I wanna save my princess*, con el gato narrando y la princesa y su gato
presos abajo. Todas las líneas se reescribieron **conservando ese lore**.

**Consecuencia para PLAN.md sección 9:** el giro de *I wanna save my cat* queda en
duda. La sección sigue en el plan sin tocar, pero conviene decidir
explícitamente qué pasa con ella — en particular con **el modo de dos jugadores**,
que estaba atado a la decisión de la princesa de bajar contigo. Si el lore
original se queda, ese interruptor necesita otro lugar.

**Paso 8 — el cartel del Centro desde que aparece.** Perdió urgencia: lo que
resolvía era que nadie aprendiera el clic derecho, y eso ya lo arregló el paso 4
poniéndolo en boca del Centro.

**Paso 10 — el brillo del candado dorado.** La línea de la Sombra ahora dice *"es
tuya para siempre"*, que comunica lo mismo sin pedirle al jugador que mire un
ícono del HUD que en ese momento puede estar todavía apagado.

---

# Segunda pasada: el Centro cuenta la torre (2026-10-24)

**Pedido:** menos pantallas y menos avances de diálogo, tono poético e
indirecto por parábolas, y que **el Centro de Energía** explique el objetivo de
cada piso, las grietas, los enemigos, los jefes, las tres llaves, la
decodificación de la puerta, la escolta y la progresión. Sin perder nada
indispensable, con el tutorial salteable, y que el juego se entienda igual sin
él.

## El movimiento que resuelve casi todo

La pasada anterior ya había encontrado el patrón: **el tutorial del techo
explicaba el nivel 1**. Esta pasada lo termina. Los ocho temas que pidió el
usuario **no se agregaron al techo**: se los dice el Centro **en la torre, cada
uno la primera vez que esa cosa aparece** (`CenterVoice.cs`).

Eso resuelve tres cosas de una:

1. **Menos interrupciones en el techo.** Lo que se explica ahí vuelve a ser solo
   lo que ahí existe.
2. **Frases más cortas.** Dicha frente a una grieta latiendo, la explicación de
   qué es una grieta cuesta una frase en vez de un párrafo: la mitad ya está en
   pantalla.
3. **Saltar el tutorial deja de costar información.** Las ocho frases no viven
   en el tutorial, viven en la torre. El que aprieta "Saltar" las escucha igual.

## Números

| | Antes (1ª pasada) | Ahora |
|---|---|---|
| Cuadros del techo, camino limpio | 13 | **7** |
| Palabras del techo, camino limpio | 254 | **188** |
| Temas explicados | 7 | **15** (7 en el techo + 8 en la torre) |
| Palabras de la voz del Centro en partida | 0 | 156 |

Siete cuadros contra trece: **seis clics menos** antes de empezar a jugar.

## Qué se fusionó y por qué

| Antes | Ahora | Motivo |
|---|---|---|
| Misión + bucle temporal | 1 cuadro | Es el mismo momento: a dónde vamos y con qué actitud. |
| "Los agujeros con escalera…" | *(borrado)* | El primer enemigo **trepa por una** tres segundos después. |
| Energía + cajas | 1 cuadro | Van pegados en el tiempo y la segunda mitad se apoya en la primera. |
| Sombra + Flechas de Luz | 1 cuadro | Salieron del **mismo** golpe a la caja. |
| "Hay candados…" + el Centro presentándose | 1 cuadro | Presentarse es trabajo del que llega. |
| Las dos del cierre | 1 cuadro | Es el punto de máxima impaciencia: el agujero ya está a la vista. |

## Las ocho frases de la torre

Todas en `CenterVoice.cs`, juntas a propósito: el tono se rompe cuando las
frases viven desparramadas en ocho archivos.

| Tema | Cuándo | Disparador |
|---|---|---|
| Objetivo del piso | Al llegar a uno nuevo | `EnergyCenterEffects.Start` |
| Grietas | A 4.5 de la primera | `SpawnPointObjective.Update` |
| La horda | Primera oleada | `WaveManager.StartWave` |
| Jefes | Primer guardián | `SpawnPointObjective` (tras `AddTierAbilities`) |
| Tres llaves | Primera llave | `SpawnPointObjective` (antes de `DropKeyAt`) |
| Sellos de la puerta | Al empezar a descifrar | `EnergyCenterEffects.BeginDoorHack` |
| Escolta | Primer golpe que recibe el Centro | `Health.OnDamaged` del Centro |
| Progresión | Primera habilidad nueva | `AbilityPickup.SetUnlocked` |

## La parte que no se podía saltear

**La barra de diálogo bloquea disparar y la daga** (`PlayerAttack`, `PlayerMelee`:
"si hay algo que leer, no se apunta"). Una frase saltando en mitad de una oleada
deja al jugador desarmado justo cuando lo rodean.

Por eso `CenterVoice` **no muestra nada en el momento**: encola, y saca la frase
en el primer respiro — sin diálogo abierto y sin enemigos a 7 del jugador. Y se
cierra sola pasado el tiempo de lectura. Además se calla entero mientras corre
el tutorial, que es el dueño de esa barra en el techo.
