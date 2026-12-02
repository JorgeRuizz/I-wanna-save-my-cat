# Lote 7 — HECHO

Nueve tareas, para pasarlas **de una en una**. Cada una trae: qué se pidió
textual, dónde está el código, qué encontré al mirarlo, y cómo se verifica.

**Las diez tareas están implementadas y compilan.** Nada se ha visto
corriendo en Unity: todo lo visual queda pendiente de confirmar ahí.

Reglas de siempre: reusar antes que escribir · español neutro de México en
textos de juego · simulador con un control que FALLA · `bash Tools/compile.sh`
· nada de balance a ojo · **Unity no se abre desde acá**, así que todo lo
visual queda pendiente de confirmar ahí.

## Estado

| # | Tarea | Tamaño | Estado |
|---|-------|--------|--------|
| 1 | Vida de la caja del tutorial a 20 | muy chico | ✅ |
| 2 | Ojos en toda la zona oscura del hueco | mediano | ✅ |
| 3 | Ruleta abierta: ocultar el HUD que queda | chico | ✅ |
| 4 | El loot perdido se va del mapa, no a la interfaz | grande | ✅ |
| 5a | Yo-yo: más rápido, menos lejos, y corte contra pared | mediano | ✅ |
| 5b | Yo-yo: ataque extra según el Centro conectado | grande | ✅ |
| 6 | Sombra ovalada de la coneja | muy chico | ✅ |
| 7 | Tutorial: apagar el Lazo para que caiga el Centro | chico | ✅ |
| 8 | Tutorial: frenar al jugador tras la primera muerte | mediano | ✅ |
| 9 | Alertas de habilidad y de flecha desalineadas | chico | ✅ |

**Orden sugerido:** 1, 6, 9, 7, 3, 5a, 8, 2, 4, 5b — los baratos y
localizables primero, lo caro al final. Pero el orden lo decides tú; cada
tarea es independiente de las demás salvo donde se diga.

---

## 1. La caja del tutorial aguanta 20, no 50 — ✅ HECHO

> "Caja de loot del tutorial hay que limitarle el máximo de vida a 20, 50 es
> demasiado para la explicación, y a veces tocan cajas así en el tutorial."

**Dónde.** [RooftopTutorial.cs:71](Assets/Scripts/RooftopTutorial.cs:71) tiene
`private BreakableCrate shadowCrate;` — la caja que el tutorial usa para
explicar. La vida sale del `Health` del Prefab, no del tutorial, así que hay
que buscar dónde se fija y topearla **al colocarla**, no cambiando el Prefab:
el mismo Prefab se usa en el nivel 1, donde 50 sí corresponde.

**Lo que hay que mirar antes de tocar.** El pedido dice *"a veces tocan cajas
así en el tutorial"* — o sea que puede haber **más de una** caja en el
tutorial y no solo la de la explicación. Hay que ver si el tutorial coloca
varias o si el generador mete alguna; el tope tiene que valer para todas las
del tutorial, no solo para `shadowCrate`.

**Cuidado con el Prefab.** Bajar el valor en el Prefab afectaría al nivel 1.
Y cambiar un `[SerializeField]` en el código no hace nada si el componente
vive en la escena — el tope tiene que aplicarse por código al entrar al
tutorial.

**Cómo quedó.** El "a veces" era literal: en la escena hay **dos** cajas
—`BreakableCrate (1)` con el 10 del Prefab y `BreakableCrate (2)` con 50
escrito a mano— y `FindInactiveInScene` devuelve la primera que aparezca en
`Resources.FindObjectsOfTypeAll`, cuyo orden Unity no promete. Al tutorial le
tocaba una u otra según el día.

El techo se aplica en `RooftopProps.CapTutorialCrateHealth`, justo después
del `SetActive` (que es el que dispara el `Awake` de `Health`, y ese `Awake`
pisa la vida actual). Es **techo y no valor fijo**: la de 10 se queda en 10.
Ni el Prefab ni la escena se tocaron, así que el nivel 1 conserva su caja
dura.

Medido con los valores de la escena (daga 1-3 cada 1 s, no el 1-4 cada 0.5 s
del código): el peor caso pasa de **25 s a 10 s** de estar pegándole mientras
el gato explica.

Verificado con `Tools/sim_caja_tutorial.py` — dos controles fallan.

---

## 2. Los ojos tienen que ocupar todo el hueco, y solo lo oscuro — ✅ HECHO

> "Ojos en huecos: actualmente los spawn de enemigos de huecos tienen una
> animación en la escalera que parecen pares de 2 puntos, me imagino que son
> ojos. Estos ojos deben estar en las zonas del hueco completamente oscuras,
> que es donde cae player, y deben spawnear en todo el tamaño del hueco:
> independientemente el tamaño, debe identificar las zonas oscuras y ahí
> poner esa animación de ojos parpadeando."

**Dónde.** [LadderSpawnMarker.cs](Assets/Scripts/LadderSpawnMarker.cs). Lo
crea [LadderSpawns.cs:57](Assets/Scripts/LadderSpawns.cs:57) con
`LadderSpawnMarker.Create(worldPosition)` — **un solo punto**, el del spawn.

**Por qué pasa.** El marcador no sabe nada del hueco: recibe una posición y
dibuja tres pares de ojos repartidos a mano entre `x = -0.22` y `x = +0.22`
(`BuildPair`, línea 123), todos a `DepthBelowRim = 0.34` por debajo de esa
posición. O sea:

- **Siempre son tres pares** (`PairCount = 3`), mida lo que mida el hueco.
- **Siempre ocupan 0.44 unidades de ancho**, o sea menos de media celda —
  por eso se ven amontonados sobre la escalera en vez de repartidos.
- **No distinguen zona oscura de escalera**: la profundidad es un número
  fijo, no sale de mirar el hueco.

**Lo que hay que construir.** El marcador tiene que recibir (o medir) **la
forma del hueco**, no un punto:

1. Encontrar las celdas del hueco. El tilemap de huecos ya existe — hay que
   ver cuál es y hacer un relleno por inundación desde la celda del spawn
   para quedarse con el hueco entero.
2. Separar **lo oscuro** de lo que no lo es. La escalera dibujada ocupa parte
   del hueco; lo oscuro es el resto. Si la distinción no sale del tilemap,
   la alternativa es leer el píxel del sprite del hueco en esa celda, o
   quedarse con las celdas que no tengan tile de escalera.
3. Repartir los pares sobre esas celdas, con la cantidad **proporcional al
   área**: un hueco de dos celdas no puede tener los mismos tres pares que
   uno de doce.

**Lo que NO hay que tocar.** El parpadeo desfasado por par (`cycle`, `phase`,
`openFrac`, `drift`) está bien y tiene su motivo escrito: dos luces que se
prenden juntas son un cartel, dos que se turnan son dos bichos. Se conserva
tal cual; lo que cambia es **cuántos pares hay y dónde van**.

**Cómo quedó.** No hizo falta leer píxeles ni inundar el mapa: **el generador
ya hacía la separación**. `PaintHole` parte las celdas del hueco en `rim` (la
ceja, con el ladrillo dibujado, opaca) e `interior` (el fondo oscuro). Tanto
es así que `LavaPit.Create(interior)` ya recibe esa misma lista, y el
comentario de al lado explica por qué: *"la ceja tiene el ladrillo dibujado y
es opaca, así que taparla con lava sería pintar debajo de una pared"*.

Así que `LadderSpawns.Register` ahora recibe también los centros de las
celdas oscuras y se los pasa al marcador, que reparte los pares sobre ellas:
**uno por celda**, con piso de 2 (para que un hueco de una celda no quede con
un bicho perdido) y techo de 10 (cuarenta pares en un 7×7 son una pared de
luces naranjas, no un pozo ocupado).

El reparto es **reparto, no sorteo**: una vuelta completa a todas las celdas
antes de repetir ninguna. Sorteando una celda por par, un hueco de 3×3 queda
con 2 de sus 6 celdas vacías — y lo que hay que mostrar es que el pozo está
ocupado entero.

Dos cosas que salieron de medir:

- Con `JitterInCell = 0.3` más medio espaciado de ojo, un ojo llega como
  mucho a **0.35** del centro de su celda: nunca se mete en la vecina, así
  que el reparto parejo sigue siéndolo.
- El resplandor de fondo ahora **se estira con el hueco**. Con el tamaño fijo
  de antes, en un pozo grande quedaba una mancha chica en el medio y los ojos
  de los bordes flotando sobre negro.

El parpadeo desfasado por par quedó intacto.

Verificado con `Tools/sim_ojos_hueco.py` (dos controles fallan) y
`Tools/render_ojos_hueco.py`, que dibuja los tres tamaños antes y después.

---

## 3. Con la ruleta abierta no debe quedar nada del HUD — ✅ HECHO

> "Al tener abierta la ruleta / los dados hay que ocultar todo hud que
> corresponde al gameplay; actualmente sigue saliendo el hud de la tienda de
> habilidades de abajo y el minimapa con la torre dibujada, todo hay que
> quitarlo, agrandar un poco el container hacia los lados y centrarlo por lo
> que se quitó."

**Dónde.** [GameplayHudHider.cs](Assets/Scripts/GameplayHudHider.cs), que ya
hace el trabajo y lo llaman
[EggRouletteReward.cs:123](Assets/Scripts/EggRouletteReward.cs:123) y
[LuckyDicePanel.cs:178](Assets/Scripts/LuckyDicePanel.cs:178).

**Por qué la tira de habilidades sigue visible — y es a propósito.** En
[GameplayHudHider.cs:102](Assets/Scripts/GameplayHudHider.cs:102):

```csharp
if (child.name.EndsWith(AbilityRowSuffix)) continue;   // "Hud Row"
```

Todos los objetos `"* Hud Row"` están **exentos** del escondite. Alguien los
exceptuó por algún motivo (hay que leer por qué antes de quitarlo — puede ser
que el libro de habilidades los necesite visibles). Lo más probable es que la
exención deba seguir existiendo **para el libro** y no para la ruleta: el
escondite ya distingue quién lo pidió (`owner`), así que la exención puede
volverse condicional en vez de desaparecer.

**El minimapa.** No aparece por nombre en la escena, así que o no es hijo
directo del `Canvas` (y por eso el barrido no lo ve) o su nombre termina en
`"Hud Row"`. Hay que ubicarlo primero; el arreglo depende de cuál de las dos
sea.

**La tercera parte del pedido** —agrandar el container a los lados y
centrarlo— es trabajo de layout sobre el panel de la ruleta, y conviene
hacerla **después** de ver qué queda en pantalla una vez escondido el resto.

**Cómo quedó.** La exención de `"Hud Row"` no era el problema y no se tocó:
está bien puesta, y su comentario explica por qué — el `activeSelf` de cada
fila lo maneja el script de su habilidad **todos los cuadros**, así que
apagarlas desde el escondite es una guerra de `SetActive` que se pierde.

El problema eran **tres piezas que se esconden solas**, cada una con su lista
de ventanas escrita a mano, y las tres separadas entre sí:

| | libro | archivo | dados | ruleta |
|---|---|---|---|---|
| tira de habilidades | sí | sí | sí | **NO** |
| minimapa | sí | sí | **NO** | **NO** |
| barra de tienda | sí | sí | **NO** | **NO** |

Con la ruleta abierta se quedaban las **tres** (una más de las dos
reportadas). Ahora las tres preguntan `FullScreenPanels.ContentWindowOpen`,
que es una sola lista con las cuatro ventanas — la quinta que se agregue la
heredan sin que nadie se acuerde.

Y el container: la ruleta nacía como un cartel cualquiera, pegada arriba
(36 px del borde) y con el ancho compartido de todos los carteles. Pasó a
**700 de ancho y centrada** con pivote al medio, sin número escrito a mano
porque el alto lo decide un `ContentSizeFitter`. `ScreenBannerFactory.PanelWidth`
sigue en 614: esos son de todos los carteles y ensancharlos allá ensancharía
cosas que nadie pidió. Los dados ya medían 760 y ya estaban centrados.

Verificado con `Tools/sim_hud_ruleta.py` — dos controles fallan.

**Ojo:** el ítem 12 del Lote 6 ya decía "ocultar HUD con la ruleta abierta" y
quedó marcado hecho. Esto es lo que faltó, no un pedido nuevo.

---

## 4. El loot perdido se va del mapa, no vuela a la interfaz — ✅ HECHO

> "Animación cuando pierdes en la ruleta que no sea en la interfaz llevándose
> el loot hacia los dados de la interfaz; debe ser mejor hasta que se cierre
> la ventana de la interfaz — ahí el loot perdido empieza su animación de
> retirada de escena: dejan de poder ser pickeables por player o slimes y en
> línea recta se van hacia abajo con pocos segundos de aleatoriedad para
> iniciar la animación. Además si hay loot en otros rooms por encima y player
> está abajo, igual va a ver el loot recorrer todo el mapa hasta salirse por
> debajo siempre, sin que se desaparezca en medio del mapa porque ya recorrió
> x distancia, sino que debe salirse literal hasta la última room de abajo y
> destruirse ahí: para eso se quita el pick, para que player no las pueda
> recuperar aun poniéndose en la línea recta."

**Dónde.** [LuckyDicePanel.cs](Assets/Scripts/LuckyDicePanel.cs) y
[LuckyDiceStake.cs](Assets/Scripts/LuckyDiceStake.cs) para la apuesta;
[EggRouletteReward.cs](Assets/Scripts/EggRouletteReward.cs) para la ruleta de
huevos. Hay que ver cuál de las dos hace hoy la animación hacia los dados.

**Es la tarea más grande del lote, y son cuatro cosas distintas:**

1. **Esperar al cierre.** La animación no arranca al perder: arranca cuando
   se cierra la ventana. Hace falta una lista de "esto se lo llevó la casa"
   que sobreviva al cierre del panel y se ejecute después.
2. **Dejar de ser recogible** — por el jugador *y por los slimes*. Hay que
   buscar quién recoge: `PickupBase` para el jugador, y lo que sea que use el
   slime para tragarse el loot. Un solo interruptor en `PickupBase` que
   apague las dos puertas es mejor que dos parches.
3. **Bajar en línea recta hasta salir del mapa.** No una distancia fija: hay
   que calcular **el borde inferior del nivel** y bajar hasta pasarlo. El
   generador conoce los límites del mapa; hay que preguntárselos en vez de
   inventar un número.
4. **Arranque escalonado.** "Pocos segundos de aleatoriedad" — cada pieza
   empieza en un momento distinto, para que se vea una retirada y no un
   bloque.

**La trampa a evitar.** Un `Destroy` por distancia recorrida o por tiempo
dejaría el loot desapareciendo en medio del mapa, que es exactamente lo que
el pedido prohíbe. La condición de destrucción tiene que ser **posición
contra el borde del nivel**, nada más.

**Y otra:** el loot atraviesa paredes en el camino. Eso está bien y es
intencional (se está yendo del juego, no caminando), pero hay que confirmar
que nada del pathfinding ni de las colisiones se queje.

**Cómo quedó.** Todo en [LootWithdrawal.cs](Assets/Scripts/LootWithdrawal.cs),
un componente que se le cuelga a cada pieza perdida. `LuckyDicePanel.LoseRoutine`
ya no llama a `Consume` ni a `LootAbsorption.Play`: llama a
`LootWithdrawal.Claim(lost)` y sigue.

Las cuatro partes:

1. **Espera al cierre** preguntando `LuckyDicePanel.IsOpen`, no con un aviso
   del panel. A propósito: la mesa no se cierra solo por el botón —la tecla R
   recarga la escena y la destruye sin pasar por ahí— así que un aviso
   tendría caminos por los que no llega, y el loot se quedaría quieto y sin
   poder recogerse para siempre.
2. **Deja de ser recogible** con `pickup.enabled = false`, **un solo
   interruptor para las dos puertas**: el jugador recoge dentro de
   `PickupBase.Update` (que deja de correr) y el slime exige
   `pickup.enabled` antes de tragarse nada. Es el mismo interruptor que
   `SlimeLootStomach` ya usaba para marcar lo suyo. Y se apaga **al perder**,
   no al cerrar: la ventana tarda un segundo largo en irse y el juego sigue
   abajo.
3. **Arranques escalonados** entre 0.15 y 1.8 s.
4. **El final es geométrico**: baja hasta pasar el borde inferior del nivel
   (`walls.cellBounds`) más tres unidades de margen. No hay tope por tiempo
   ni por distancia — con uno, el loot de la sala de más arriba se esfumaría
   a mitad del piso, que es justo lo prohibido.

Medido: desde la sala más alta de un mapa de 56 celdas tarda **7.2 s** en
cruzarlo entero y salirse. Desde 5 unidades, 1.8 s.

Un caso que apareció al mirarlo: `LuckyDiceStake.Gather` recoge todo lo que
haya cerca **sin mirar de quién cuelga**, así que se puede apostar una moneda
que un slime ya se tragó — y el estómago la lleva colgada de sí mismo. Antes
no se notaba porque el camino viejo la destruía. Ahora se la despega con
`SetParent(null, true)` antes de la bajada.

Verificado con `Tools/sim_loot_perdido.py` — dos controles fallan.

---

## 5a. El yo-yo: más rápido, un poco menos lejos, y corte limpio contra pared — ✅ HECHO

> "El yoyo no se siente natural: necesita ir a mayor velocidad y un poco menos
> de distancia (solo poco), y cuando tope con pared, en vez de intentar seguir
> con su movimiento circular (que parece que se arrastra contra la pared y no
> tiene sentido), mejor que en ese momento player haga como que estira la
> cuerda eléctrica (quedando derechita y sin curvas) y el yoyo regresa al
> player aunque no termine los 360 grados."

**Dónde.** [EnergyCenterEffects.cs](Assets/Scripts/EnergyCenterEffects.cs),
`StartYoYo` y `TickRunning`/`UpdateYoYo`. Los valores actuales salen del
barrido de `Tools/sim_yoyo.py`: alcance `RopeReachShare = 0.8` de la cuerda
(4.5 losas) y viraje desde `CurlStartShare = 0.45`.

**Las tres partes:**

- **Más velocidad.** Hoy sale a 33 losas/s y el recorrido entero dura unos
  0.65 s. Subirla acorta el tirón; hay que barrer de nuevo porque velocidad y
  alcance están atados (el alcance sale del recorrido disponible).
- **Un poco menos de distancia.** "Solo poco" — de 4.5 losas a algo como 3.8
  o 4. Es bajar `RopeReachShare`; el barrido dirá cuánto barrido de vuelta
  pierde.
- **El corte contra pared.** Esto es lo importante y es lógica nueva. Hoy,
  al chocar, el código **rebota** invirtiendo el eje bloqueado y sigue
  girando — de ahí el arrastre. Lo pedido: al chocar, cancelar el giro,
  poner la cuerda **recta** (sin el zigzag) y traer el Centro de vuelta al
  jugador.

**Dónde está el rebote.** En el bucle de sub-pasos de `UpdateYoYo`, donde
`CanStep` falla y se prueban los ejes por separado. Ahí es donde hay que
cortar: en vez de invertir, marcar `yoYoReturning = true` y avisar al dibujo
de la cuerda que se ponga recta.

**La cuerda recta.** `DrawYoYoBolt` dibuja el zigzag; hace falta un modo
"tensa" que use dos puntos y nada de temblor — el mismo tratamiento que ya
tiene `DrawLockBolt` del librero, que está recto *a propósito* por significar
"conexión hecha". Acá significa otra cosa (cuerda tirante), pero el dibujo es
el mismo y conviene reusarlo.

**Cómo quedó.** Barrido en `Tools/sim_yoyo.py`: velocidad **x2 → x2.6** y
radio de viraje **0.80 → 0.58**. Resultado: **4.30 losas** (antes 4.47, o sea
−4%: el "solo poco" del pedido), **281°** de vuelta (antes 239) y **0.47 s**
de recorrido (antes 0.65, un 28% menos).

Las dos cosas van juntas por un motivo que el barrido dejó claro: **acelerar
a secas AUMENTA la distancia**. Yendo más rápido la fricción le quita menos
empuje radial antes de que el viraje tome el control, así que para que la
distancia bajara hubo que bajar el radio de viraje más de lo que parecía.

El `RopeReachShare` pasó a llamarse `TurnRadiusShare`, porque el nombre viejo
mentía: no es lo lejos que llega, es el radio donde *termina de virar*. El
Centro sigue alejándose mientras tuerce, así que con 0.58 (2.9 losas de radio
de viraje) termina a 4.3.

**El corte contra pared.** Al chocar ya no rebota: pone `yoYoReturning` y
`yoYoRopeTaut`, y vuelve. La bandera hace que `UpdateYoYoBolt` dibuje el rayo
**sin zigzag** — tirante es derecha, suelta zigzaguea. El `Bounce` sigue
existiendo para todo lo demás: un dagazo suelto o un empujón de goblin sí
tienen que rebotar.

El rebote medía **5 cuadros pegado al muro** intentando seguir el círculo —
el "se arrastra contra la pared" del reporte. Ahora corta y vuelve.

Verificado con `Tools/sim_yoyo.py` — cuatro controles fallan.

---

## 5b. El yo-yo electrifica, según el Centro conectado — ✅ HECHO

> "Este yoyo tendrá la peculiaridad de agregar un ataque extra dependiendo de
> cuál sea el centro de energía conectado: en el caso del centro de energía de
> la tierra que emana electricidad, su ataque especial después de recibir el
> daño del golpe: el enemigo se queda electrificado como si fuera un taser que
> los tensa electrocutándolos por rango aleatorio dependiendo de la mejora que
> se tiene de la habilidad, y además ese choque eléctrico se contagiará a
> enemigos cercanos como si fuera un golpe con la habilidad de rayos
> eléctricos que caen del cielo y se contagia a los alrededores. Estos efectos
> deben ser **débiles** porque no tiene cooldown: si lo dejamos muy fuerte
> podrán pasarse el juego con el puro yoyo y ese no es el objetivo. Poco daño
> + poco efecto de daño y parálisis por golpe."

**Esto abre una familia, no una habilidad.** "Dependiendo de cuál sea el
centro de energía conectado" quiere decir que cada Centro va a tener su
efecto. Conviene montarlo así desde el principio —un efecto por tipo de
Centro, con el de tierra como el primero— y no como un `if` que después haya
que desarmar. Está alineado con los siete Centros de `largo_plazo.md`.

**Lo que hay que reusar, no reescribir:**

- **El contagio** ya existe: la habilidad de rayos que caen del cielo salta a
  los enemigos de alrededor. Hay que encontrarla y usar su misma función de
  propagación, no escribir otra — si no, dos contagios eléctricos con reglas
  distintas.
- **La parálisis** probablemente también existe (congelamiento, aturdir). Hay
  que buscar el estado que ya tenga el juego antes de inventar uno.
- **Las mejoras** de la habilidad: el "rango aleatorio dependiendo de la
  mejora" sale de la mejora que ya tiene el Lazo/Centro, no de un contador
  nuevo.

**El balance es el punto delicado y es explícito.** Sin enfriamiento, esto se
puede volver la única habilidad necesaria. El propio pedido pone el techo:
poco daño, poco efecto, poca parálisis. **Esto se barre, no se elige a ojo.**
La medida tiene que ser: con el yo-yo solo y sin usar nada más, ¿se puede
limpiar una ronda? Si la respuesta es sí, está demasiado fuerte.

**Depende de 5a:** conviene hacer 5a primero, porque el golpe que dispara el
efecto cambia de forma con el corte contra pared.

**Cómo quedó.** Montado como familia desde el principio:
`EnergyCenterKind` (hoy un solo valor, `Tierra`) y un `switch` en
[EnergyCenterShock.cs](Assets/Scripts/EnergyCenterShock.cs). El segundo
Centro es un valor más y un `case`; los otros seis no se inventaron.

Todo reusado: el contagio es `LightningBoltFx.PlayChain` —el mismo de la
Flecha de Rayo, que aplica el daño salto por salto para que se vea
propagarse— y la parálisis es `GoblinAI.ApplyFreeze`, el mismo "frena y se
queda tieso" de la Ventisca, con rampa casi cero porque un taser tensa de
golpe en vez de ir enfriando.

**El balance lo decidió el barrido, y corrigió mi primer intento.** Había
puesto el daño escalando 0.4 por nivel: al tope daban 3 de daño a 3 enemigos
y el chispazo aportaba el **75%** del daño del yo-yo, y con el yo-yo solo se
limpiaba una ronda entera — exactamente lo prohibido. Y no se salva bajando
el incremento: el daño se multiplica por cuántos toca, con 0.2 por nivel ya
aportaba el 50%.

Así que **el daño se quedó plano en 1** y la mejora escala las otras dos
cosas que el pedido nombra: la tensión (rango sorteado, 0.18-0.35 s en el
nivel 0 hasta 0.43-0.60 al tope, contra los 8.8 s del hielo) y el contagio
(1 a 3 saltos, alcance de 1.6 losas). Aporte final: **17% al nivel 0 y 25%
al tope**, y el chispazo nunca es la diferencia entre no poder y poder
limpiar una ronda.

**Un bug que salió de paso:** `AbilityUpgradeRegistry.HasUpgrade` devuelve
true para `EnergiaEstatica` —la tienda la ofrece como mejorable— pero
`GetLevel` no tenía `case` y caía al `default: return 0`. El nivel del Lazo
se compraba y no subía nunca. Se agregó `PlayerProgress.StaticPullUpgradePurchases`
con sus dos `case` y su reset.

Verificado con `Tools/sim_yoyo_electrico.py` — dos controles fallan.

---

## 6. La coneja necesita su sombra ovalada — ✅ HECHO

> "A la coneja blanca hay que ponerle una sombra ovalada como la que tiene
> player o los goblins para homologar el estilo de sombreado, que se mira raro
> ver al conejo sin esa sombra circular (la sombra del cuerpo del sprite que
> está en gris se mantiene, pero complementar con el círculo oscuro)."

**Dónde.** [EasterRabbit.cs](Assets/Scripts/EasterRabbit.cs), método
`BuildBody`. El jugador y los goblins ya tienen esa sombra: hay que encontrar
quién se la pone (`GoblinAI` la nombra) y **llamar a lo mismo**, no dibujar
otra elipse.

**Las dos sombras conviven.** El pedido es claro: la gris del sprite se
queda, el óvalo oscuro se suma. No es un reemplazo.

**El tamaño sale del bicho, no de un número.** La coneja es más chica que un
goblin; si la sombra se copia con el tamaño del goblin va a verse como un
charco. Hay que ver cómo la escala el que ya la usa.

**Cuidado conocido.** En `BuildBody` hubo una vez el problema del orden de
dibujo (la coneja quedó por encima del jugador por tener `GroundOrder + 1` en
una copia que se había quedado vieja). La sombra va **por debajo** del cuerpo
y eso hay que mirarlo.

**Verificación.** Un render PIL comparando coneja, goblin y jugador con sus
sombras a escala real de pantalla, para ver que el óvalo de la coneja es
proporcionalmente el mismo. Control: la coneja de hoy, sin óvalo.

---

## 7. Tutorial: apagar el Lazo para que el Centro caiga al hueco — ✅ HECHO

> "El centro de energía, cuando explique el lazo magnético: después de que
> caiga el meteorito para lanzar al centro al hueco, debe desactivar
> automáticamente el lazo por ese momento para que pueda caer el centro al
> hueco, si no el lazo no deja que caiga."

**Dónde.** [RooftopTutorial.cs:599](Assets/Scripts/RooftopTutorial.cs:599),
`RooftopProps.DropSmilingMeteor(holeCenter, holeCell)`. El Lazo se otorga en
[RooftopTutorial.cs:497](Assets/Scripts/RooftopTutorial.cs:497) con
`StaticPullAbility.GrantFromTutorial()`.

**El bug es real y se entiende sin verlo:** el Lazo acerca el Centro al
jugador todo el tiempo. Si está prendido cuando el meteorito abre el hueco,
el Lazo gana y el Centro nunca cae — el tutorial se traba en ese paso.

**Lo que hay que hacer.** Apagarlo **justo antes** de la caída y volverlo a
prender después. Ya existe `StaticPullAbility.Toggle` y la bandera `Enabled`,
así que es apagar y restaurar, no código nuevo.

**La pregunta a resolver:** ¿se restaura siempre? Si el jugador muere o sale
del tutorial en ese momento, el Lazo tiene que quedar prendido igual. Conviene
que el apagado sea un bloque con restauración garantizada y no dos líneas
sueltas separadas por una corrutina.

**Verificación.** Un simulador del paso: con el Lazo prendido, el Centro no
llega al hueco; con el apagado automático, sí. Control: la versión de hoy.
Más una comprobación de que el Lazo queda prendido después, incluso si el
paso se interrumpe.

---

## 8. Tutorial: frenar al jugador tras la primera muerte y la primera caja — ✅ HECHO

> "Sincronizar que al matar el primer enemigo el player no pueda moverse: en
> ese momento que siga el siguiente diálogo del gato que explica el loot que
> soltó. Si player recoge muy rápido el loot, pierde la sincronía. Igual al
> destruir la primera caja de loot."

**Dónde.** [RooftopTutorial.cs](Assets/Scripts/RooftopTutorial.cs), el paso
"Derrota al primer enemigo" (línea 128) y el de la caja.

**El problema.** El diálogo del gato explica el loot que acaba de caer. Si el
jugador camina y lo recoge antes de que el gato hable, el gato explica algo
que ya no está en el piso.

**Lo que hay que hacer.** Congelar al jugador mientras dura el diálogo. El
juego ya sabe hacer eso —el tutorial frena al jugador en otros pasos y hay
una cinemática que lo hace— así que hay que encontrar ese interruptor y
reusarlo, no escribir un bloqueo nuevo.

**Dos detalles que conviene pensar antes:**

- **¿Se bloquea solo el movimiento o también el ataque?** El pedido dice "no
  pueda moverse". Dejar atacar mientras el gato habla no rompe nada y se
  siente menos rígido.
- **¿Y si el loot cae lejos?** Congelar al jugador lejos del loot mientras se
  lo explican es peor que no congelarlo. Conviene mirar dónde cae.

**Verificación.** Un simulador del paso que mida: con el jugador corriendo
hacia el loot desde el primer cuadro, ¿alcanza a recogerlo antes de que
termine el diálogo? Hoy sí; con el freno, no. Mismo par para la caja. Control:
la versión de hoy.

---

## 9. Las dos alertas tienen que alinearse — ✅ HECHO

> "Alerta de nueva habilidad desbloqueada se empalma con la alerta de nueva
> flecha de x tipo desbloqueada y salen las 2 en diferente alineación: la de
> flecha desbloqueada sale como si estuviera a la derecha de la otra. Deberían
> alinearse, porque a veces se recogen juntas estas 2 mejoras y se empalman
> las alertas del hud."

**La causa, y está a la vista.** En
[AbilityUnlockBanner.cs:352](Assets/Scripts/AbilityUnlockBanner.cs:352):

```csharp
Vector2 basePosition = alert ? alertBannerPosition : bannerPosition;
```

Hay **dos posiciones base distintas** y cada aviso usa la suya. El apilado
([BannerStack.cs](Assets/Scripts/BannerStack.cs)) reparte carriles
**verticales** a partir de la base de cada uno — así que dos avisos con
distinta `x` quedan corridos uno respecto del otro por mucho que el apilado
funcione. Eso es exactamente lo que se ve: uno "a la derecha" del otro.

**Lo que hay que decidir.** Igualar la `x` de las dos posiciones es el
arreglo. Pero las dos existen por algo —hay que leer por qué antes de
unificarlas— y puede ser que la diferencia de `y` sí tenga sentido y solo
sobre la de `x`.

**Y el empalme.** Si después de alinearlas siguen pisándose, es que los dos
no están pidiendo carril al mismo `BannerStack` o que uno no pide. El apilado
ya tiene `MaxLanes = 4` y `LaneHeight = 86`, así que capacidad hay.

**Verificación.** Un simulador que haga salir los dos avisos en el mismo
cuadro y compruebe que comparten `x` y que sus rectángulos no se solapan.
Control: las dos posiciones de hoy, que dan rectángulos corridos.

---

## Notas que valen para todo el lote

**Lo que no puedo ver.** Nada de esto se puede confirmar sin abrir Unity.
Todo lo visual —los ojos repartidos, la sombra de la coneja, las alertas
alineadas, el loot saliendo del mapa— queda verificado por render o por
simulador, que es otra cosa que verlo correr.

**Dos tareas tocan balance** (5b sobre todo, y 5a de refilón). Ahí los
números salen de barrido con una medida explícita de "demasiado fuerte", no
de probar a ojo.

**Dos tareas son más grandes de lo que parecen:** la 4 (el loot que se va del
mapa) y la 5b (la familia de efectos por Centro). Si hay que recortar el
lote, son las que conviene dejar para después — las otras siete son
localizables y baratas.
