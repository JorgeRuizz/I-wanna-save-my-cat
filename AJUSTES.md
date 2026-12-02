# Ajustes pendientes — ordenados de menor a mayor dificultad

Lista de trabajo de la tanda de observaciones del **2026-10-12**. El orden es por
**esfuerzo e incertidumbre**, no por importancia: primero lo que es cambiar un
número o un color, al final lo que es diseñar un sistema entero.

Las ideas de lore, tutorial, minijuegos y guardado **no están acá** — viven en
`PLAN.md` secciones **7.4 a 7.10**, porque son diseño, no ajustes.

**Estado:** ⬜ pendiente · 🟦 en progreso · ✅ resuelto

> **Los 22 quedaron resueltos.** Lo que sigue pendiente de esta tanda son las
> features de diseño, que viven en `PLAN.md` 7.4 a 7.10: tutorial, sistema de
> diálogos, minijuegos de estanterías y guardado de partidas.

---

## Nivel 1 — Números y colores (minutos)

| # | Estado | Ajuste |
|---|---|---|
| 1 | ✅ | **Vida máxima a 500.** Jugador y Centro llegan hoy a 210 repartidos en 10 mejoras. Es poco. |
| 2 | ✅ | **Piso actual de la torre en amarillo cálido.** Hoy el piso donde estás sigue morado. Ver `PLAN.md` 7.5. |
| 3 | ✅ | **Game Over debe decir "GAME OVER".** Hoy no lo dice. |

## Nivel 2 — Un chequeo o una condición (poco rato)

| # | Estado | Ajuste |
|---|---|---|
| 4 | ✅ | **Tienda: bloquear la COMPRA de habilidades especiales.** Solo se compran mejoras. El powerup sale por suerte. Ver `PLAN.md` 7.10. |
| 5 | ✅ | **Texto de la cámara inicial se encima con el menú/tienda.** Ocultarlo mientras haya un panel abierto. |
| 6 | ✅ | **Botón "comprar ronda N" en Game Over se ve desbloqueado sin que alcance la energía.** Con 13 de energía ofrece una ronda de 30, con animación de check, y al hacer clic no deja. |
| 7 | ✅ | **Sombra del Centro de Energía encima de una pared.** Si está muy pegado a una pared por abajo, ocultar la sombra. |
| 8 | ✅ | **Enemigos nacen pisando la barra de vida de la Grieta.** |
| 9 | ✅ | **Monedas de la nube reventada caen en paredes y huecos de tileset.** |

## Nivel 3 — Visual con criterio (un rato)

| # | Estado | Ajuste |
|---|---|---|
| 10 | ✅ | **HUD de habilidades: las activables tienen que destacarse mucho más.** Hoy sueltan chispas que apenas se distinguen. |
| 11 | ✅ | **Habilidades activables con clic: efecto llamativo de partículas/brillo** que comunique "esto se puede clickear". |
| 12 | ✅ | **Objetos decorativos del tileset** (sin interacción) al generar el mapa. |

## Nivel 4 — Lógica de juego, riesgo medio

| # | Estado | Ajuste |
|---|---|---|
| 13 | ✅ | **La dificultad no se aplica a lo ya generado.** Los primeros enemigos nacen ANTES de que se elija dificultad y se quedan con los stats viejos. Además el jugador debe ser **inmune** hasta elegir (me mató una trampa antes de poder moverme). |
| 14 | ✅ | **La dificultad no llega a Grietas ni jefes.** En Fácil las grietas tenían 5000 y deberían 2500. Sospecha: `SetMaxHealth` corre en el `Awake` de la Grieta, antes de que exista la elección. |
| 15 | ✅ | **Los ataques del gato rescatado dañan al jugador.** Deben dañar solo a enemigos. |
| 16 | ✅ | **Enemigos se atoran en las jaulas de gato** o se van hacia ellas como si quisieran atacarlas. |
| 17 | ✅ | **La daga de la Sombra no golpea a enemigos pegados al jugador.** El rango debe arrancar DESDE el jugador y cubrirle la espalda. |
| 18 | ✅ | **Objetos que se siguen encimando** al generar el mapa. |
| 19 | ✅ | **Goblin atorado entre un hueco y un cofre**, y al final pasó en diagonal. Sin camino directo tiene que rodear, no forzar. |

## Nivel 5 — Persistencia y estado (riesgo alto)

| # | Estado | Ajuste |
|---|---|---|
| 20 | ✅ | **Puerta de salida: se pierden los candados ya abiertos al morir.** Deben ser persistentes — una llave usada no se puede volver a conseguir. Y si morís con una llave encima, tampoco debe perderse. |
| 21 | ✅ | **Game Over: informar cuándo perdiste por un Centro.** Hoy solo se ve el sprite del enemigo. Si murió un Centro hay que decirlo (sprite del Centro + calavera, o algo informativo): el jugador puede estar lejos y no enterarse de por qué perdió. |
| 22 | ✅ | **Grieta revivida queda rota.** Destruí un portal, el jefe me mató, reinicié varias rondas atrás; la Grieta volvió a aparecer pero **sin vida**, salieron poquitos enemigos, y ya no se puede destruir ni avanzar de ronda. |

---

## Ya resueltos en tandas anteriores

Estaban en la lista pero ya se habían hecho:

- ✅ **Ronda 6 nunca terminaba por un enemigo trabado** → `EnemyStuckWatchdog` + purga de enemigos destruidos en `WaveManager`.
- ✅ **Cofres: faltaban las direcciones derecha y arriba** → las 4 orientaciones, y cofres extra con precios escalonados.
- ✅ **Paredes raras que parecían dar la espalda a la pared** → los relieves ahora tienen que salir de una pared de verdad; si no tocan ninguna, no se colocan.


---

## Detalle de lo resuelto en esta tanda (2026-10-12)

**1 · Vida máxima a 500** — El incremento por nivel pasó de 10 a **49**: con la
vida base de 10 y los 10 niveles de mejora, jugador y Centro llegan a 500 exactos.
Antes el techo era 110.

**2 · El piso actual de la torre** — Las ventanas pasaron de dos estados a **tres**:
morado apagado (sin visitar), **amarillo cálido y con el resplandor 2.4× más
fuerte** (donde estás peleando) y negra con el vidrio roto (limpiado). El amarillo
no es un color cualquiera: es el del halo del gatito rescatado, o sea el color del
jugador — una ventana amarilla significa "acá estoy yo". El morado además se bajó
de intensidad, porque el brillo fuerte ahora es información y hay que reservarlo.

**3 · "GAME OVER"** — El panel de estadísticas ahora tiene título, construido por
código (el panel está armado a mano en la escena y agregarle elementos ahí obliga
a cablear referencias nuevas). Dice **GAME OVER** en rojo al morir y
*RESUMEN DE LA PARTIDA* cuando solo abriste el menú estando vivo.

**4 · Las habilidades especiales ya no se compran** — Las 18 filas de habilidades
quedan **bloqueadas hasta que la habilidad te salga por suerte**. Antes se podían
pagar las 5 mejoras de una habilidad que ni tenías: energía tirada que no se nota
hasta mucho después. La fila bloqueada dice "Bloqueada", sin monedita (dejarla
sugiere que es cuestión de juntar energía) y con el botón apagado. El bloqueo se
evalúa ANTES que "¿alcanza?" a propósito: al revés, la fila se pintaba de verde
comprable con el botón muerto, que es la peor combinación — parece que te alcanza
y no responde.

**5 · El texto de la intro ya no se encima** — Se esconde mientras haya un panel
abierto. No se pausa la presentación: la cámara sigue su recorrido por detrás,
solo se oculta el texto, que es lo único que estorba.

**7 · La sombra del Centro sobre una pared** — Si el punto donde se proyecta la
sombra no es piso caminable, la sombra **se apaga**. No hay piso ahí abajo que la
reciba, así que lo correcto es que no exista.

**9 · Botín dentro de paredes y huecos** — Arreglado en `PickupBase`, o sea para
**todo** el botín del juego y no solo para las monedas de la nube: goblins,
cofres, cajas y la explosión del gatito usan el mismo desparramo. Si el destino
cae en pared o hueco, el objeto se trae **de vuelta sobre su propia línea de
vuelo** hasta el primer punto válido — así siempre aterriza en la dirección en
que salió despedido, solo que más corto, que es lo que pasaría de verdad si
rebotara contra el muro.

**21 · Game Over cuando cae un Centro** — Era la única muerte del juego imposible
de deducir mirando: el ícono mostraba lo que destruyó al CENTRO, así que el
jugador veía un goblin y entendía "me mató ese goblin" aunque estuviera en la otra
punta del mapa sin un rasguño. Ahora `RunStats` recuerda que la causa fue un
Centro y el panel agrega una línea: **"Cayó un Centro de Energía (causa)"**.

**8 · La barra de vida de la Grieta tapada** — Estaba en orden 2 y los enemigos
en 4, así que un enemigo recién nacido (aterrizan a una o dos celdas del portal,
muchas veces justo arriba) la cubría. Subida a **12**: encima de los enemigos,
debajo de los proyectiles. Una barra de vida es información, y que un bicho se le
pare adelante justo mientras mides cuánto le falta a la Grieta es lo peor que
puede pasar.

**13 y 14 · La dificultad no se aplicaba** — El problema es de **orden**, no de
cuentas. Todo lo que depende de la dificultad (vida de Grietas, daño/vida/
velocidad de enemigos) se resuelve en el `Awake` de cada objeto, o sea al cargar
la escena. Pero la pregunta sale mucho después, al terminar la presentación de
cámara. En el medio ya nacieron las Grietas y los primeros enemigos leyendo el
valor por defecto: **Normal**. Por eso en Fácil las grietas te salieron con 5000.

No se arregla moviendo el `Awake` —algo tiene que existir antes de que haya a
quién preguntarle— sino **volviendo a aplicar la dificultad una sola vez, en el
instante de la elección** (`DifficultyApplier.ApplyToWorld`). Y es seguro: hasta
ese momento la dificultad vale Normal, cuyos multiplicadores son todos 1, así que
lo que corrió antes no tocó nada y esta es la primera aplicación real.

Además el jugador es **invulnerable hasta que elige**. Era a pedido y por un caso
concreto: podías nacer sobre una Trampa de Pinchos y perder vida leyendo el
cartel, sin poder moverte. Recibir daño por algo que todavía no se puede evitar
no es dificultad, es un castigo por leer. Con red de seguridad: si no hubo nada
que preguntar, la protección se suelta igual.

**15 · Los "ataques del gato" que te dañaban** — No eran del gato: era
`Spike.cs`, que lastima a **cualquier cosa** con vida. El powerup del gatito
prende habilidades al azar, entre ellas *Trampas al Morir*, así que de golpe el
mapa se llenaba de pinchos **propios** y el jugador se lastimaba con los que
acababa de regalarle el gato.

El flag `onlyDamageGoblins` ya existía en `Spike` y **nadie lo prendía nunca**.
Ahora lo prenden las tres fuentes del lado del jugador: la Trampa de Pinchos que
coloca él, las Trampas al Morir y los pinchos del Centro de Energía. Las trampas
que son parte del MAPA siguen lastimando a todos — son un peligro del terreno y
tienen que serlo para todos (por eso el ítem 13 se arregló con inmunidad y no
haciéndolas inofensivas).

**16 · Enemigos atorados en las jaulas** — La jaula tiene collider sólido pero no
es un `LootDropperBase`, así que **nadie la registraba** en `DynamicObstacles`.
Los goblins trazaban camino derecho a través de ella y se quedaban empujando
contra el collider. Ahora se registra mientras está cerrada y se da de baja al
liberarse al gato.

**17 · La daga de la Sombra** — El golpe se **dibuja** donde está la sombra pero
ahora se **mide desde el jugador**. La sombra está parada a cierta distancia
detrás, así que un enemigo pegado al cuerpo le quedaba fuera del cono (a veces
hasta fuera del radio) justo en el caso en que más hace falta: cuando el enemigo
ya llegó lo más cerca que puede. Midiendo desde el jugador y apuntando al revés,
la sombra le cubre la espalda de verdad, que es lo que la habilidad promete.

**22 · La Grieta revivida quedaba rota** — Era una cadena de tres cosas, todas
con la misma raíz: cuando una Grieta arranca YA ROTA —el caso normal al volver de
una muerte, porque la escena se recarga y `CrateProgress` se acuerda— su `Awake`
**se saltea el bloque de inicialización entero**. Después, al revivirla, no había
nada que "reactivar": nunca se había construido.

Faltaban tres cosas y ahora se reponen a mano al revivir: la **barra de vida**
(de ahí el "sin hp"), la **vida según la dificultad elegida** (el `Awake` de una
Grieta rota nunca la fija, así que revivía con el número que trajera de la
escena) y el **`RiftAttackController`** (una Grieta revivida se quedaba muda,
sin contraatacar nunca).

**20 · Candados y llaves que se perdían al morir** — `IsUnlocked` era un campo de
instancia, y los campos de instancia mueren con la escena. Morir recarga la
escena, así que **todos los candados ya abiertos volvían a cerrarse**. Y eso no
es un retroceso cualquiera: la llave de una Grieta la suelta su jefe UNA vez y
esa Grieta ya está rota, así que **la partida quedaba imposible de terminar**.

Ahora vive en `LockProgress`, estático, con la misma vida útil que
`CrateProgress`/`ChestProgress`: sobrevive a la tecla R y a morir, y solo se borra
con "Empezar de Nuevo".

Guarda **dos** estados distintos a propósito. `Unlocked` (la llave ya se usó) y
`KeyDropped` (el jefe ya la soltó pero nadie la levantó). El segundo hace falta
para el otro caso que reportaste: si morís con la llave todavía tirada en el
piso, al recargar desaparece con la escena — sin ese registro no habría forma de
saber que hay que reponerla. Ahora la Grieta la vuelve a soltar en su propia
posición al cargar el nivel, y antes comprueba que no haya ya una dando vueltas.

Y al revés: si el castigo por morir contra un jefe **revive** una Grieta, su
candado se vuelve a cerrar — si vuelve a estar viva, su llave vuelve a estar por
ganarse, y dejarlo abierto regalaría un tercio de la puerta.

**9 (ampliado) · Botín dentro de paredes** — El arreglo anterior se rendía cuando
el ORIGEN también caía en pared, y resulta que ese es el caso **normal** de las
monedas de una nube reventada: la nube vive pegada al borde de arriba de la
pantalla, o sea casi siempre sobre pared maciza, así que toda su línea de vuelo
arranca adentro del muro. Por eso seguías viendo monedas incrustadas. Ahora, si
no hay nada rescatable sobre la línea, se busca la celda caminable más cercana.

**19 · El goblin atorado que "pasó en diagonal"** — No era el pathfinding: ese ya
prohíbe cortar esquinas (una diagonal necesita sus dos lados ortogonales libres).
El problema era qué pasa cuando el camino FALLA.

Un goblin puede terminar parado en una celda bloqueada —lo empujó un golpe encima
de un cofre, le colocaron una Barricada en los pies, quedó pellizcado entre un
hueco y un objeto—. Desde ahí A* casi nunca encuentra salida: los únicos vecinos
son diagonales y las diagonales están prohibidas. El camino falla, y el goblin
cae en su rutina de desatasco: **empujones en direcciones al azar** hasta zafarse
de casualidad. Eso es lo que viste.

Ahora, si el que pide camino está parado en una celda bloqueada, la búsqueda
**arranca desde la celda caminable más cercana**. El forcejeo se convierte en una
decisión: sale del pellizco por donde se puede y rodea. Arreglado en
`GridPathfinder`, o sea para todos los que piden camino, no solo los goblins.

**18 · Objetos encimados** — Quedaba un hueco en el registro de ocupación que
armé antes: los **gatitos** eran el único objeto que no lo miraba. Se conformaban
con estar lejos de los otros gatitos y con que la celda fuera piso, así que podían
caer justo encima de un cofre o un estante.

**6 · El botón de comprar ronda** — Mezclaba dos condiciones distintas y solo
miraba una. Ahora van separadas: que la ronda **exista** como destino (la
superaste alguna vez) controla el CANDADO, y que te **alcance la energía**
controla el BOTÓN. Antes el botón quedaba encendido, sin candado y con el borde
de "comprable" aunque tuvieras 13 y costara 30 — y al hacer clic no pasaba nada,
que es la peor forma de decir que no: el juego ya te había dicho que sí. Además
se refresca cada cuadro con el menú abierto, porque la energía cambia con
cualquier otra compra del mismo menú.

**10 y 11 · El HUD de habilidades activables** — Subí resplandor y chispas (más
seguidas, más grandes, viajando más lejos), pero lo que de verdad lo resuelve es
un efecto nuevo: **el ícono entero late**. A tamaño de HUD una chispa son dos
píxeles y se pierde contra el fondo; el MOVIMIENTO de una forma grande se ve por
el rabillo del ojo sin estar mirándola. Las chispas y el resplandor acompañan,
el latido es lo que avisa.

También subí el alfa MÍNIMO del resplandor: antes casi se apagaba en el valle del
pulso y la habilidad pasaba medio segundo pareciendo apagada. Y el latido se
resetea al entrar en cooldown — si no, una habilidad que se usa justo en el pico
quedaba agrandada, y una fila más grande que las demás se lee como "esta está
lista", o sea al revés.

**12 · Objetos decorativos** — Sillas, mesas y cacharros del tileset repartidos
por el mapa, 10 a 20 por nivel, el 80% apoyados contra una pared.

**CORREGIDO despues de probarlo: ahora son solidos.** La primera version los
hacia atravesables, con el argumento de que un obstaculo sorteado al azar no
deberia cambiar por donde se pelea. El usuario pidio lo contrario y tiene razon
sobre el sintoma: un adorno que se pisa es un dibujo en el piso, no un mueble.

Asi que ahora tienen collider y se registran en `DynamicObstacles` (fisica Y
pathfinding), y el problema que yo temia se resuelve con una condicion de
colocacion en vez de con intangibilidad: cada adorno solo se planta donde quepa
ENTERO y donde se le pueda dar la vuelta por los cuatro lados, asi que nunca
puede ser el que sella el unico corredor.

Son pocos (4 a 8 por nivel) y la lista esta **curada a mano**, no barriendo
carpetas. Quedan afuera los cacharros de media celda (cuencos, botellas), porque
un obstaculo tan chico se lee como un error; y las ramas de "Blockage", porque
esas son la Barricada que se compra en la tienda. Prioridad a las rocas del piso
(Blockage 5 a 8 son piedra; 1 a 4 son las ramas): pesan 4 veces mas que el resto
en el sorteo.

**Todo es de 1x1 celda.** Hubo una version intermedia que aceptaba objetos de dos
celdas (las mesas del tileset miden 29x18 o 13x32 px) declarando su tamano real.
Se descarto a pedido del usuario y fue la decision correcta: cada objeto grande
era otro rectangulo que podia chocar con una pared, con un hueco o con otro
objeto, y bastaba una comprobacion de menos para que quedara montado encima de
algo. Con todo de una celda esa familia entera de errores no existe, y lo unico
que se pierde son las mesas, que eran justamente lo que necesitaba dos celdas.

Quedan seis rocas: Blockage 5 a 8 (de 14 a 16 px, casi la celda entera, peso 2) y
Other 32 y 34 (11x13 y 11x14, peso 1).

Sí respetan las celdas ocupadas: un adorno encima de un cofre tapa información de
verdad. Y la mayoría va contra la pared porque una silla contra el muro se lee
como mobiliario, mientras que la misma silla plantada en el centro de la sala se
lee como un obstáculo que después resulta que no obstaculiza — peor que no poner
nada.

Los sprites se **hornean** con `OnValidate` (mismo patrón que los tiles): hay que
abrir la escena en Unity y guardarla una vez. Si el array queda vacío, no se
generan adornos y el mapa queda como antes.

---

## Resueltos despues de los 22 (misma tanda de pruebas)

**Game Over integrado al menu** — El encabezado del propio panel pasa a decir
`GAME OVER` en rojo y vuelve a `MENU` en una pausa. Se quito el titulo flotante
que se dibujaba encima y tapaba las filas. La causa se cuenta con dos sprites en
la fila "Como perdiste": primero quien pego y despues el Centro que cayo, asi la
fila dice "este enemigo tiro este Centro" sin texto. De paso aparecio un bug
real: la marca de "murio por un Centro" se prendia y quedaba prendida toda la
partida, asi que marcaba igual a todas las muertes posteriores; ahora es una
marca pendiente que se consume al armar el resumen.

**Objetos decorativos** — Reducidos a seis rocas de 1x1, solidas, con collider y
registro en el pathfinding. Ver la entrada del ajuste 12 mas arriba para el
detalle y para por que se descartaron los objetos de dos celdas.

**Las ratas ya no pisan a los enemigos** — El problema no era que la rata
estuviera alta sino que estaba EMPATADA: todos los enemigos compartian
sortingOrder y el juego no ordena por Y, asi que el desempate lo decidia el azar
del orden de dibujo y salia distinto cada vez. Ahora los que se arrastran (rata,
serpiente, tortuga) van en 3 y los que caminan en 4. El murcielago quedo como
estaba a proposito: vuela. Las rocas bajaron a 2 para no crear un empate nuevo.

**La sombra ya no queda encima de la pared** — Pegado a un muro y apuntando al
lado contrario, el lugar detras del jugador caia dentro del muro. Ahora la
sombra se acerca por la misma linea hasta el primer lugar libre, y pegado al
muro termina practicamente fundida con el jugador, que es lo que se pidio.
Fundirse es la lectura correcta: la sombra ES el jugador, si no hay lugar atras
para separarse, no se separa.

**Tutorial (provisorio) y sistema de dialogos** — `DialogueBox` con retrato,
nombre y boton de continuar, mas variante con respuestas. El tutorial dice el
lore y las mecanicas en el orden pedido y se puede saltar desde cualquier cuadro.
No es lo pedido todavia: falta que sea un nivel aparte en el techo de la torre
(ver `PLAN.md` 7.7). Tres bugs del primer intento, arreglados: los enemigos
atacaban porque `Shop.CloseAll()` despausaba el juego en su `Start()` y el orden
entre los `Start()` no esta definido; el cuadro tapaba al Centro al que la camara
estaba enfocando; y el retrato usaba el `SpriteRenderer` de la raiz, que conserva
el sprite viejo del prefab y queda apagado, en vez del nucleo dibujado por codigo.

**QuickShopBar: NullReferenceException cada cuadro** — La guarda de `Update`
miraba `panelRoot` pero el metodo recorre `buttons`, y `panelRoot` se asignaba en
la primera linea de `BuildUI` mientras `buttons` se asignaba en la ultima: una
excepcion en el medio dejaba panel sin botones. Se reservo el array al principio
y se agrego a la guarda. **Sigue faltando la excepcion original**, que este error
tapaba al repetirse cada cuadro.

---

## Tanda de correcciones del tutorial (y bugs sueltos)

### Fuera del tutorial

**Flechas de Luz escondian las normales** — Al conseguir la primera Flecha de Luz
desaparecia el boton de las flechas NORMALES y no habia forma de volver a ellas.
El HUD decide si muestra "Normal" con un booleano que enumera las especiales
desbloqueadas, y la de Luz no estaba en esa lista.

**Dos cofres pegados uno encima del otro** — Cada uno estaba BIEN puesto por
separado (piso libre, pared detras, celda no ocupada), y por eso ninguna
comprobacion existente los rechazaba: `propCells` solo impide compartir LA MISMA
celda, y dos celdas vecinas son dos celdas distintas. Faltaba una regla sobre la
RELACION entre cofres, no sobre cada cofre: ahora se exige distancia minima de 3
celdas (Chebyshev, porque en diagonal se tocan igual que en linea recta).

**El Centro de Energia ya recibe las bolas de fuego de los pozos** — El reparo
anotado era que "el jugador lo perderia sin poder hacer nada", y no se cumple: el
Centro se puede mover empujandolo con la daga, asi que dejarlo al lado de un pozo
pasa a ser una decision y no una condena.

**El veneno no envenena cajas** — Ni el fuego las quema. El daño en el tiempo es
algo que le pasa a un CUERPO, y una caja de madera no tiene sangre que envenenar.
La regla vive en `StatusEffectTargets` y la consultan `PoisonEffect` y
`BurningEffect` en su propio `Awake`, asi que cubre TODOS los lugares que los
aplican de una vez — no solo las flechas. Es lista blanca (jugador, lo que use
`GoblinAI`, el Centro) y no lista negra: con lista negra, cada objeto rompible
nuevo naceria envenenable hasta que alguien se acordara de venir a agregarlo.

**El gato revienta-nubes daba demasiadas monedas** — Eran 14 a 26 POR NUBE y una
tormenta trae varias: con el gato suelto, una sola tormenta pagaba media tienda.
Bajado a 5-9.

### Tutorial

**El techo era enorme** — Se sacaba del tamaño del nivel y quedaba casi tan grande
como un piso de la torre. Ahora es fijo, 17x13. Rompia dos cosas: la torre dejaba
de leerse como torre (un edificio que termina en una azotea del tamaño de sus
pisos no tiene forma de torre), y sobre todo los huecos con escalera quedaban en
esquinas opuestas a quince celdas del jugador — fuera de la pantalla— asi que el
gato hablaba de unos agujeros que nadie habia visto. **El tamaño era la razon por
la que no aparecian los huecos**, no un detalle estetico. Ahora caen a tres celdas
del centro, uno a cada lado.

**Los dialogos ya no son carteles modales** — Se reemplazaron por `CatDialogue`:
una barra chica abajo que NO pausa el juego. El jugador sigue caminando mientras
el gato habla. Lo unico que se bloquea es disparar, y el arco de apuntado se
esconde: mientras conversan se supone que estan a salvo. Once ventanas modales
seguidas enseñaban a buscar el boton de saltar antes que a jugar.

**El gato es el DEL JUGADOR** — No el de la princesa (ese esta preso abajo). Negro
con el borde dorado, y vuela alrededor del jugador toda la charla con el giro de
moneda del gato rescatado pero mucho mas tranquilo: el rescatado es un premio que
dura poco, este acompaña todo el tutorial.

**La Sombra ya no viene puesta de arranque** — `unlockedForTesting` estaba en true
y rompia el tutorial de dos formas: el jugador aparecia con la Sombra antes de que
se la regalaran, y como ya la tenia, el item de la caja contaba como MEJORA en vez
de desbloqueo.

**La tienda** — Titulo propio arriba, visible (el de la escena quedaba tapado por
la primera fila de items). Y las explicaciones salen AL COSTADO con la tienda
abierta: antes el gato la abria, se callaba, y hablaba recien al cerrarse, asi que
el jugador veia una lista sin contexto y despues leia sobre algo que ya no tenia
delante.

**Icono de la Sombra: yin-yang** — Dos mitades de lo mismo, cada una cubriendo lo
que la otra no ve. El anterior (dos siluetas espalda con espalda) a tamaño de HUD
era una mancha simetrica. Y el candado dorado va AFUERA del icono: no es parte de
la habilidad, es una etiqueta sobre ella.

### Correcciones sobre la tanda anterior

**El dialogo no avanzaba y salia vacio** — Dos causas, una encima de la otra:

1. **El texto tenia altura NEGATIVA.** `BuildText` recibia un offsetMin y un
   offsetMax y los mezclaba al asignarlos al RectTransform, asi que el cuerpo del
   dialogo y la pista quedaban con el borde de abajo POR ENCIMA del de arriba: un
   rectangulo imposible de dibujar. El nombre del que hablaba si se veia porque
   su franja, por casualidad, daba positiva. O sea que el texto estaba ahi, pero
   en un rectangulo que no existe. Reescrito con dos numeros que se leen solos
   (`top` y `height`) en vez de cuatro offsets.
2. **Y la pista de "[Espacio]" era justamente uno de los textos invisibles**, asi
   que el jugador no tenia como saber con que avanzar. Ahora avanza con Espacio,
   Enter o **E** — una barra que no responde a la tecla que uno prueba primero se
   siente trabada, que es exactamente como se sintio.

**La barra azul del Centro aparecia antes de tener Centro** — El HUD mostraba la
vida de un objeto que el jugador todavia no tenia, y de paso le adelantaba que
iba a tenerlo. Ahora la fila se oculta mientras no haya un Centro VIVO en la
escena. La condicion es esa y no "estamos en el tutorial", asi vale para
cualquier momento futuro sin Centro.

De paso habia un bug escondido ahi: `FindGameObjectWithTag` NO ve objetos
apagados, y en el techo el Centro arranca apagado. Con la busqueda hecha una sola
vez al arrancar, el HUD se quedaba sin Centro **para siempre** — la barra no
habria aparecido ni despues del regalo. Ahora reintenta mientras no tenga uno.

### Tercera pasada del tutorial

**No se podia atacar al primer enemigo** — `CatDialogue.IsActive` devolvia
`current != null`, y el panel se crea UNA vez y se reusa linea a linea: o sea que
estaba en true desde la primera frase hasta el final del tutorial. Como ese
booleano es el que bloquea el disparo, **el jugador no podia disparar nunca**.
Aparecia el primer enemigo y lo unico que podia hacer era mirarlo acercarse.

Ahora solo bloquea mientras hay una linea ESPERANDO que la pasen, y el panel se
oculta entre una y otra. Entre frase y frase el jugador pelea.

**Los enemigos ya no salen a media explicacion** — `SpawnOneAndWait` espera a que
no haya dialogo en pantalla y deja ademas un respiro de 0.9s, para que el jugador
levante la vista del texto antes de que aparezca nada. Es la regla de ritmo del
tutorial entero, no un parche del primer enemigo.

**El gato se queda en su lugar** — Orbitaba alrededor del jugador eligiendo
puntos al azar, y se veia mal por una razon concreta: esta HABLANDO. Un personaje
que te explica algo mientras cruza la pantalla obliga a perseguirlo con la vista
en vez de escucharlo, y en un juego donde lo que se mueve suele ser una amenaza,
encima distrae. Ahora mantiene una posicion fija respecto del jugador y lo unico
que se mueve es el sobre su propio eje: el giro de moneda y un balanceo chico.

**No hay rondas en el techo** — Saltaba la alerta de "RONDA DE ASALTO" en medio
del tutorial. `RoundManager` se apaga en el nivel 0: ahi los enemigos los maneja
el guion, de a uno. Con el bucle de rondas corriendo encima tambien se habrian
sumado enemigos de oleada a un nivel pensado para tres.

**Fuera la barra de "Ronda" del HUD** — A pedido. El dato sigue existiendo (lo
lleva `RoundManager` y sale en el resumen de la partida), pero ocupaba una fila
del HUD para algo que no hace falta mirar mientras se pelea — y en el tutorial,
donde no hay rondas, era directamente informacion falsa. Son tres lineas
comentadas en `TopHud` si se quiere de vuelta.

### Paracaidas y camara de llegada

**El paracaidas era gigante y mal puesto** — Colgaba del jugador como hijo, y el
jugador tiene **escala 2** en la escena: el dibujo salia al doble sin que nadie lo
pidiera. Ahora es un objeto suelto que se coloca encima cada cuadro con su propio
tamano, asi que no hereda ni la escala ni la rotacion de quien cuelga.

**Y el dibujo estaba mal por tres cosas, todas el mismo error** — tratarlo como un
bicho mas:

1. **Las cuerdas se dibujaban ANTES del contorno**, asi que el pase de contorno le
   pintaba un borde negro a cada una: cuatro lineas de un pixel se convertian en
   cuatro barras negras gruesas. No eran cuerdas, era un pulpo. Ahora van despues.
2. **La cupula terminaba en punta.** Se vio dibujandolo en ASCII antes de
   compilar: con 24 px de alto, la elipse se cerraba y las ultimas filas eran una
   columna de un pixel. Bajado a 20, el domo queda redondo y ancho.
3. **El pivote estaba al centro** y habia que compensar a mano cada colocacion.
   Ahora esta abajo, donde convergen las cuerdas: ese punto es el arnes, asi que
   colocarlo es ponerlo en la cabeza de quien cuelga y nada mas.

**La camara ahora sigue la caida desde arriba** — Antes arrancaba encuadrando el
techo, asi que lo primero que el jugador veia era el destino y no el viaje: la
caida quedaba como una animacion encima de un escenario ya presentado. Ahora la
camara se planta sobre los que caen (muy por encima del techo) y baja con ellos.

Para eso hay que ensanchar los limites de la camara durante la caida y devolverlos
al aterrizar — con los limites del techo, el clamp la frena abajo y los dos caen
desde fuera de cuadro. Y el jugador se sube al cielo ANTES de fijar la camara: si
no, el snap lo agarraba todavia en el centro del techo y no servia de nada.

### Cuarta pasada del tutorial

**El gato ya tiene sombra** — Un piso entero por debajo (1 unidad), y eso es lo
que lo hace leerse como que vuela: sin ella, un gato dibujado a media altura es
simplemente un gato parado en el aire, porque nada dice a que altura esta.

NO es hija del gato, y eso es lo importante. El gato se achata en X para el giro
de moneda y sube y baja con la flotacion; una sombra que heredara las dos cosas
giraria con el y lo acompanaria arriba y abajo — o sea que estaria pegada al
cuerpo y dejaria de contar altura, que es su unico trabajo. Queda suelta y se la
coloca a mano: la X sigue al gato, la Y no.

**Se avanza tambien con clic** — Con una trampa que hubo que cuidar: el MISMO
clic que pasa la linea llegaria a `PlayerAttack` en el mismo cuadro (se ejecuta
despues) y el jugador soltaria un flechazo sin querer cada vez que avanza. Hay
una gracia de 0.12s despues de pasar una linea en la que el disparo sigue
bloqueado, asi que ese clic muere en la barra.

**El texto ya no se sale del recuadro** — Tres cosas a la vez, porque era un
problema de las tres:

1. Los saltos de linea DOBLES pasaron a simples. Un parrafo en blanco funciona en
   un cartel modal, pero en una barra de dos renglones se come la mitad del
   espacio.
2. Interlineado a 0.88. El de Unity deja un hueco pensado para texto corrido; en
   una barra se ve como si las frases no tuvieran nada que ver entre si.
3. **Y sobre todo: las frases largas se partieron en beats cortos.** Medido antes
   de tocar nada — con el ancho util y el tamano de fuente, en la barra entran
   unos 82 caracteres por renglon y unos 4 renglones; habia frases de 5. Seis de
   ellas se partieron en dos o tres lineas de dialogo.

   Eso no es una concesion al espacio, es el formato: el jugador sigue jugando
   mientras lee, y un parrafo lo obliga a parar. Ahora la peor frase ocupa 3
   renglones, con uno de margen.

**La sombra del jugador se queda en el piso durante la caida** — Es hija del
jugador, asi que lo acompanaba a trece metros de altura: una sombra flotando
justo debajo de alguien que esta en el aire, o sea lo contrario de lo que una
sombra significa.

Ahora se queda en el punto de aterrizaje y es el JUGADOR el que baja hacia ella.
En pantalla se ve como la sombra apareciendo abajo y el hueco entre los dos
cerrandose hasta que se juntan al tocar el piso — que ademas le dice al jugador
donde va a caer antes de caer.

Dos detalles que hacen que funcione:

- **La X sigue al jugador, la Y se queda en el piso.** Esa es la proyeccion
  correcta. El jugador se bambolea de lado mientras baja, y una sombra clavada
  tambien en X se quedaria atras del bamboleo: se veria como si fuera de otra
  cosa.
- **Crece de un tercio a su tamano normal.** Con la sombra quieta pero siempre
  igual, lo unico que diria es "vas a caer aca"; creciendo cuenta ademas CUANTO
  FALTA, que es lo que convierte la caida en algo legible en vez de una espera.

El punto exacto del piso sale del propio desplazamiento local de la sombra
convertido a mundo, no de un numero repetido a mano: asi queda donde quedaria
normalmente con el jugador parado ahi.

### Quinta pasada: el tutorial no se frena nunca

**El paron despues del primer goblin** — Era la espera de la moneda: 25 segundos
parado esperando a que el jugador recogiera energia. Basta con que las monedas
caigan en un hueco, o que el jugador no pase por encima, para que el tutorial se
quede mudo medio minuto. Y el jugador no tiene como saber que es el quien lo esta
trabando: para el, el tutorial simplemente se rompio.

Ahora espera 6 segundos —lo que tarda alguien que va a recogerlas— y si no,
sigue. **Y la frase se adapta**: si no recogio nada dice "¿ves eso que solto al
caer?" en vez de "eso que recogiste". Decirle "eso que recogiste" a alguien que no
recogio nada es la clase de detalle que hace que el jugador deje de confiar en lo
que le cuentan.

El peor silencio tras matar al primero bajo de **27 a 8 segundos**.

**Y se auditaron TODAS las esperas**, porque el pedido fue que no se detenga en
ningun momento. Habia tres mas que podian colgar el tutorial para siempre:

- **La caja**: `while (shadowCrate != null)` sin techo. Si la caja quedaba donde
  el jugador no podia pegarle —y se colocaba a la derecha del centro, justo donde
  esta uno de los dos huecos con escalera— el tutorial se quedaba ahi. Ahora la
  caja se coloca ARRIBA del jugador (lejos de los dos huecos) y ademas se corre
  sola a piso firme; y si pasados 45s sigue entera, el tutorial la abre el mismo.
  No se puede saltear el paso: las dos lineas que siguen hablan de la Sombra y de
  las Flechas de Luz por su nombre.
- **Las dos tiendas**: esperaban a que el jugador las cerrara, sin techo. Ademas
  la del jugador se daba por cerrada si tardaba un cuadro en abrirse, y las
  explicaciones pasaban de largo.
- **La pregunta**: esperaba la respuesta sin techo. Si el cartel no se pudiera
  armar, el tutorial se quedaba a un paso del final.

La unica espera que sigue sin techo es la de pasar una linea de dialogo, y esta
bien que asi sea: es la unica que DEBE depender del jugador, tiene la pista en
pantalla y el boton de saltar al lado.

**LA CAUSA DE RAIZ: el primer enemigo no soltaba moneda** — `coinDropChance` es
**0.45**, o sea que un enemigo normal no suelta nada mas de la mitad de las veces.
Esta bien en una partida (el loot es una sorpresa), pero el tutorial explica que
es la energia JUSTO DESPUES de que el jugador recoja la primera: con la
probabilidad normal, **mas de la mitad de las partidas empezaban esperando una
moneda que nunca iba a existir**.

Los tres enemigos del techo ahora sueltan energia SI O SI (`GuaranteeLootDrop`), y
al menos dos monedas — una pila chiquita sola en un techo vacio se puede pasar por
alto, y el tutorial necesita que el jugador la VEA.

Una leccion no puede depender de una tirada de dados. Lo de la pasada anterior
—acotar la espera y adaptar la frase— sigue valiendo como red: ahora cubre al
jugador que ve la moneda y decide no ir a buscarla, que es un caso legitimo.

### La explicacion de la energia llega ANTES de recoger la moneda

El orden estaba mal de raiz, no era lento: el jugador veia brillar algo, iba a
buscarlo, lo recogia — y recien segundos despues aparecia alguien a explicarle
que era. **La explicacion llegaba tarde a su propio tema.**

Ahora el gato habla con la energia todavia tirada en el suelo ("¿Ves eso que
solto al caer?"), asi que la frase señala algo que el jugador esta mirando y le
da un motivo para ir — que es para lo que sirve una explicacion en un tutorial.

`WaitForFirstCoin` se elimino entero. Era la espera que mas veces freno el
tutorial y ya no hay nada que esperar.

**Y se recortaron dos segundos mas de silencio tras cada muerte:**

- El cadaver se queda **un segundo entero** en pantalla antes de destruirse
  (`Destroy(gameObject, 1f)` en `GoblinAI`), y la espera cortaba cuando el objeto
  desaparecia. Ahora corta al MORIR, que ademas es el instante exacto en que cae
  la energia — o sea cuando hay algo que señalar.
- El respiro entre enemigos bajo de 1.8 a 1.1 s.

El retraso entre el golpe mortal y el comentario del gato bajo de **hasta 8.8
segundos a 1.1**.

---

# Trampa de palanca y reja de hierro (PENDIENTES #15, PLAN 8.5)

Archivos nuevos: `IPathBlocker.cs`, `IronGrateTrap.cs`, `GrateLever.cs`,
`GratePlacer.cs`, `IronGrateSpriteFactory.cs`. Tocados: `BarricadeGrid.cs`,
`Barricade.cs`, `GoblinAI.cs`, `Targetable.cs`, `Shop.cs`,
`AbilityIconFactory.cs`.

## Lo que decidio la forma de todo: no se escribio IA nueva

Las tres reglas que se pidieron para los enemigos (sala sellada → rompen; dos
objetivos y uno libre → van al libre; rodeo corto → rodean, rodeo largo →
rompen) **son la misma pregunta**: *¿me sale mas barato rodear o romper?* Y esa
comparacion ya estaba escrita y probada en `GoblinAI.RecomputePathTowards` para
la Barricada.

Entonces en vez de duplicarla se generalizo el registro: `BarricadeGrid` pasa de
guardar `Barricade` a guardar cualquier cosa que implemente **`IPathBlocker`**.
La reja entra ahi y hereda la decision entera. Duplicar esa logica habria
significado dos versiones de la parte mas delicada del pathfinding, condenadas a
separarse con el tiempo.

`Barricade` implementa la interfaz sin cambiar nada de su comportamiento.

## Dos bugs que la reja destapo en codigo que ya existia

Los dos salen de lo mismo: **la Barricada ocupa una celda y la reja ocupa hasta
ocho**, con un solo componente cuyo transform queda en una punta.

1. **`BarricadeGrid.TruncateAtBarricade` cortaba el camino en la celda del
   transform** del bloqueador. Para una reja, el enemigo caminaba hasta la punta
   del tramo en vez de hasta el pedazo que de verdad le tapaba el paso. Ahora
   corta en la primera celda del camino **que este registrada a ese
   bloqueador**.

2. **`GoblinAI` medía si ya habia llegado contra `attackBarricade.transform
   .position`** — en tres lugares. Un enemigo parado frente al medio de una reja
   de ocho estaba a siete celdas de ese transform: no se daba por llegado y se
   quedaba ahi sin pegarle a una reja que tenia pegada a la cara. Se agrego
   `IPathBlocker.ClosestPoint(from)`, que cada bloqueador contesta por su propia
   forma (la Barricada: su posicion; la reja: la celda mas cercana del tramo).

Tambien se la excluyo de `Targetable.FindNearest`, igual que la Barricada y por
el mismo motivo: es una barrera, no un blanco. Sin eso, un enemigo que pasa al
lado se pondria a pegarle con el camino libre — y una reja se instala justo en
los caminos de paso, asi que pasarian todos al lado.

## Como esta armada

Toda la parte que recibe golpes —`Health`, el collider, `Targetable`,
`HitFeedback`— vive en **el mismo objeto**, y los barrotes que se ven son hijos.
No es gusto: una flecha resuelve a quien le pego buscando el `Health` del objeto
del collider que toca (`Arrow`), asi que con la vida en el padre y los colliders
en los hijos las flechas atravesarian la reja sin tocarla.

Y de paso eso es lo que hace que **los 300 sean un pozo de vida compartido**: le
pegues al barrote que le pegues, le estas pegando a la misma reja. Con una vida
por barrote los enemigos abririan un agujero de un solo barrote y pasarian por
ahi dejando el resto de adorno.

El collider es **uno solo** para todo el tramo (una caja de N x 1), no uno por
celda: las costuras entre cajas pegadas son donde el jugador se queda trabado al
caminar al ras. Cubre solo la fila de piso, no los tres de alto que mide el
dibujo — lo alto es dibujo.

Al perder los 300 los barrotes se esconden y **no desaparece nada mas**: ni las
ranuras del piso, ni la palanca, ni la trampa. Se vuelve a levantar desde la
palanca por 40, sin pasar por la tienda. Por eso es la trampa mas cara de las
tres (70 contra 40 y 25): las otras dos se gastan y esta no.

## El preview y el limite de 8

El preview es **una linea**, no una celda: la reja ocupa un tramo entero, asi
que lo que hay que mostrar antes de confirmar es el tramo completo. El tramo
crece perpendicular a hacia donde mira el jugador — se pone cruzada al paso, no
a lo largo.

Vale solo si **toca las dos paredes dentro del alcance**. Que entre por poco no
alcanza: una reja que no llega de lado a lado deja el hueco por donde pasan. En
rojo **no deja confirmar** — un rojo que igual te deja colocar enseña que el
rojo no significa nada — y sale un cartel corto diciendo por que.

La palanca queda **en la pared**: la celda que sigue justo despues de la ultima
del tramo, que es pared por definicion porque es exactamente donde el barrido se
tuvo que detener. Asi no ocupa ninguna celda de piso y no estorba el paso por el
hueco que la reja protege. Se alcanza igual desde el piso (1 de distancia,
alcance 1.6).

## Los sprites, corregidos antes de compilar

Se renderizaron en ASCII primero. La primera version tenia tres defectos reales:

- **Tres barrotes por celda dejaban huecos de 1 pixel.** Cada barrote se lleva su
  ancho mas un pixel de contorno negro de cada lado, asi que con tres el dibujo
  quedaba casi macizo. Que se vea a traves no es adorno: es lo que deja al
  jugador mirar lo que se le viene encima mientras esta protegido. Quedaron
  **dos por celda, de 3 pixeles**, con huecos de 3 — y caen cada 8 pixeles, o
  sea que el espaciado queda parejo **tambien en el empalme entre celdas**, que
  es lo que delata una repeticion mal espaciada.
- **Las puntas no se veian.** El codigo pintaba la punta del mismo color que ya
  tenia. Ahora los dos renglones de arriba se afinan a un pixel.
- **El brazo de la palanca era de 1 pixel y tenia un corte en diagonal**: el
  contorno lo rodeaba de los dos lados y quedaba una linea negra con un punto de
  metal adentro. Ahora es de 3 pixeles y se dibuja paso a paso por el lado mas
  largo, asi sale continuo.

La palanca **se inclina a un lado o al otro**, no arriba y abajo. Lo obvio era
brazo arriba contra brazo abajo, y no funciono: el brazo hacia abajo termina
encima de su propia placa y los dos se fusionan en una manchita. El puño va
**rojo solo en el estado "reja baja"**, o sea el estado en que apretar hace
algo.

Y las ranuras del piso se dibujan **al borde de abajo de la celda**, no en su
centro: ahi apoya el pie de los barrotes, y una ranura medio metro corrida del
barrote que supuestamente la usa se ve enseguida.

---

# El enemigo del tutorial cruzaba el hueco por el vacio

**Sintoma.** El goblin aparecia en la escalera y en vez de salir por arriba y
rodear el agujero, lo cruzaba derecho por el vacio, temblando.

**Causa.** `RooftopEnemies.Spawn` instanciaba al enemigo **parado en la celda de
la escalera**. Esa celda es la ceja del hueco: esta pintada en
`Tilemap - Holes`, o sea que para el pathfinding no es caminable. De ahi salian
las dos mitades del sintoma:

- `GridPathfinder.FindPath` rescata el origen a la celda caminable mas cercana
  cuando quien pide esta en una celda bloqueada. El camino le quedaba empezando
  del otro lado del hueco, asi que lo cruzaba por el medio en vez de rodearlo.
- Y como **nacio adentro** del disparador del hueco, nunca *entro* en el, asi
  que `HoleFall` tampoco se enteraba. Ni caia ni rodeaba: se quedaba temblando
  en el medio.

**Arreglo.** El tutorial ahora usa `EnemySpawnLaunch.SetupClimb`, lo mismo que
ya usaban los refuerzos de la partida de verdad
(`WaveManager.TrySpawnLadderReinforcement`): el enemigo sube derecho una celda
desde la escalera —chiquito, sin collider y sin IA— y se apoya en la primera
celda caminable. Ademas de arreglar el camino, es la lectura que el tutorial
necesita: se ve **trepar**, que es justo lo que la escalera esta contando.

**No pasaba en la partida normal.** Era el unico spawn del juego que dejaba a un
enemigo en una celda no caminable: los de Grieta ya chequeaban
`IsWalkableWorld` y caian a `FindNearestWalkable`, y los de escalera ya trepaban.

---

# El candado del HUD: no era un candado y encima flotaba al costado

El tutorial dice *"la reconoces por el candado dorado"* y el jugador no veia
ningun candado: veia una mancha amarilla flotando al lado del icono. Eran **dos
bugs distintos sumados**.

## 1) El sprite no era un candado

`PadlockSpriteFactory.BuildLocked` dibujaba las dos patas del gancho y la barra
de arriba **tocandose entre si**, asi que el gancho salia como un rectangulo
macizo apoyado sobre otro rectangulo macizo. Nunca hubo arco. A 15 pixeles en el
HUD eso es, literalmente, una mancha.

Un candado se reconoce por **el hueco debajo del arco**, no por su silueta. Y
ese hueco tiene que sobrevivir al contorno negro, que se come un pixel de cada
lado: ahora la abertura va de 5 de alto por 3 de ancho para que queden 3 pixeles
de aire de verdad. Lo mismo la cerradura del cuerpo — un ojo de 3x3 con su
ranura, en vez del unico pixel de otro tono que tenia antes y que no se veia.

Se arreglo tambien el candado ABIERTO con el mismo cuerpo, para que entre los
dos estados cambie **solo** la parte de arriba: asi el jugador mira una sola
cosa en vez de comparar dos dibujos. Lo heredan la puerta de salida y el menu,
que usaban el mismo sprite.

## 2) Colgaba de la fila, que mide el triple que el icono

Este no se veia leyendo el codigo. La fila de habilidad es un `RectTransform` de
**100x100**, pero el icono que se ve es un hijo de **35**. El candado se colgaba
de la FILA, o sea que se anclaba a la esquina de una caja invisible tres veces
mas grande que el dibujo: terminaba a unos sesenta pixeles del icono que
supuestamente estaba marcando. De ahi el "esta volando al aire".

Y ademas iba por FUERA de la esquina de arriba a la derecha. La tira se empaqueta
contra el borde derecho de la pantalla (`Reflow` arranca en `-rightMargin`, 14
pixeles), asi que al icono de mas a la derecha ni siquiera le quedaba lugar: se
salia de pantalla.

Ahora cuelga del icono, apoyado ADENTRO de su esquina de abajo a la derecha, y
mide una fraccion del lado del icono en vez de un numero fijo de pixeles.

## 3) Y va en oro brillante, no apagado

`BuildLocked` oscurecia el color un 55%. Para la puerta de salida esta bien —un
candado cerrado ahi es algo pendiente y tiene que verse apagado—, pero este
candado dice lo contrario: *"esto ya es tuyo"*. Se le agrego `dim` (por defecto
true, asi la puerta y el menu no cambian) y el HUD lo pide en `false`.

---

# La electricidad de las Grietas (PLAN 8.1)

Pedido: *"mucho mas imponentes para que quede claro que debes tomar un buen
rango alejada de ella"*.

## El arreglo que importa es de una palabra

Los arcos salian a `electricRadius` (0.95) y el campo mata a `shockRadius`
(1.5). O sea que el jugador veia la electricidad **terminar bien adentro de la
zona en la que ya estaba muerto**: el efecto le estaba mintiendo justo sobre el
unico dato que necesitaba. Ahora los arcos llegan a `shockRadius`.

Eso convierte el adorno en informacion: lo que ves es exactamente lo que te
alcanza. `electricRadius` sigue mandando sobre las CHISPAS, que son el borde del
portal — otra cosa, y esa si vive ahi. Y si una Grieta no tuviera campo
(`hasShockField` apagado), los arcos se quedan en el borde: anunciar un peligro
que no existe seria la mentira simetrica.

No llegan TODOS al maximo sino entre el 72% y el 100%. Si todos terminaran a la
misma distancia el conjunto se leeria como un disco pintado con borde prolijo;
variando queda un erizo irregular cuyo alcance maximo igual se nota, y un borde
prolijo se ve menos peligroso que uno irregular.

## Y el dibujo (`RiftArcFx.cs`, nuevo)

Antes cada rayo era **una linea de tres puntos**: origen, un codo, punta. Ahora:

- **Nueve quiebres** por arco en vez de uno. Menos se ve como una linea doblada;
  muchos mas se promedian en una curva suave y pierden el codo.
- **Se ramifican**, con un 70% de probabilidad. Un rayo recto se lee como un
  palo; lo que hace que la electricidad parezca electricidad es que se abra
  buscando camino. Las ramas salen del tercio central — del arranque se verian
  como dos arcos sueltos, de la punta no les quedaria largo para notarse.
- **Dos capas por camino**: un trazo ancho y translucido del color de la Grieta
  y encima uno fino casi blanco. Es el mismo truco de `HighVoltageBolt` y
  `LightningBoltFx`, y es lo que separa "algo que ilumina" de "una linea de
  color": un trazo solo, por grueso que sea, nunca deja de parecer dibujado.
- **Tres arcos por tanda** en vez de uno, asi el portal crepita entero en vez de
  soltar una chispa cada tanto.
- **La punta se afina pero no desaparece.** Antes terminaba en alpha 0 y grosor
  0.15, o sea que se apagaba antes de llegar — justo la idea equivocada: llega,
  y lo que hay ahi todavia mata.

## Nota sobre los valores serializados

Las tres Grietas viven en `SampleScene.unity` con todos sus valores de
electricidad serializados, asi que cambiarles el default en el codigo no habria
hecho nada. Por eso los dos knobs nuevos (`electricBoltsPerTick`,
`electricBoltForkChance`) son **campos nuevos**: al no existir en la escena,
Unity usa el default del codigo. No hizo falta tocar el YAML.

---

# "Tienda de Habilidades" salia dos veces

El titulo aparecia duplicado: uno dorado encima del blanco que la escena ya
traia.

**El error de fondo fue arreglar dos veces el mismo problema.** El problema
original era que la lista de items arrancaba pegada al borde de arriba del panel
y le pasaba por encima al titulo de la escena (`TiendaText`, que `keepNames`
conserva vivo a proposito cuando `ShopPanelUI.HideOldContent` apaga todo lo demas
del panel viejo). La tienda se abria sin decir que era.

Para eso alcanzaba y sobraba con dejarle el hueco de `TitleHeight`, que es lo que
ya hace `BuildUI`. Pero ademas se agrego un `BuildTitle()` que dibujaba otro
titulo propio en ese mismo hueco — o sea, encima del que el hueco acababa de
destapar. Dibujar el segundo no arreglaba nada que el hueco no arreglara ya.

Se borro `BuildTitle()`. `TitleHeight` queda, con el comentario corregido: no es
el alto de un titulo que este archivo dibuje, es **el hueco que le deja al de la
escena**.

---

# Elegir la respuesta del gato disparaba una flecha

En la pregunta del tutorial ("¿entendiste por que es importante no ir solo?"), el
clic con el que el jugador elegia su respuesta **ademas le disparaba**. Hacia las
dos cosas.

## Por que

Hay DOS tipos de dialogo en el juego y `PlayerAttack` solo conocia uno:

- `CatDialogue` — la barra de abajo que no pausa. Esta si estaba contemplada.
- `DialogueBox` — el cuadro con retrato y botones de respuesta. Este no.

Y que `DialogueBox` pause el juego no alcanzaba para frenar nada: `Update` corre
igual con `timeScale` en 0, y el clic del mouse no sabe nada de pausas.

La unica proteccion que habia era `clickStartedOnUI`
(`EventSystem.IsPointerOverGameObject()`), que tapa el clic solo si cae **exacto
encima de un grafico que recibe raycast**. El fondo del cuadro no recibe
—`ScreenBannerFactory` lo deja apagado, que para un cartel pasivo esta bien— asi
que solo tapaban los botones. Y las tres respuestas de esta pregunta son textos
de varias lineas que pueden sobresalir del alto del boton: clic sobre el texto,
pero fuera del boton, y el clic se colaba al juego de atras.

## Que se arreglo

1. **`PlayerAttack` mira los dos dialogos**, no solo `CatDialogue`. Con cualquiera
   abierto no se dispara, igual que antes.
2. **Se cancela la carga en curso** al abrirse un dialogo. Sin esto, un tiro que
   el jugador ya venia cargando quedaba esperando y salia solo en cuanto el
   cuadro se cerraba, disparado por un clic dado para otra cosa.
3. **El fondo del `DialogueBox` ahora se come los clics** (`raycastTarget`). Es un
   cuadro modal: todo lo que caiga adentro tiene que quedarse adentro.
4. **La daga tambien se frena.** Es boton derecho, asi que no se la llevaba el
   clic de la respuesta, pero el agujero era exactamente el mismo.

El 1 y el 3 se arreglan solos entre si a proposito: el 3 evita que el clic se
escape, y el 1 hace que no importe si algun dia se escapa igual.

---

# El hueco del final del tutorial: las tres cosas

## 1) El hueco se veia pegado encima del piso

Era un **ovalo marron dibujado por codigo** (`SmilingMeteorSpriteFactory.Hole`)
puesto encima del piso. El techo YA tiene dos huecos hechos con el tileset —los
dos con escalera— y el jugador los tiene a la vista todo el tutorial, asi que el
ovalo se leia como una calcomania al lado de ellos: otro color, otra forma, otro
estilo.

Ahora se pinta con **los tiles de verdad**
(`ProceduralLevelGenerator.CarveTutorialExitHole`): ceja arriba, interior abajo,
la misma receta que `PaintHole` — y se borra el piso de abajo, que es la
diferencia entre un pozo y una mancha. Queda de la misma familia que los otros
dos.

No pasa por `PaintHole` aunque la receta sea la misma: `PaintHole` sortea
decoracion, y las dos que puede poner dicen cosas que aca estarian mal. La
escalera significa "por aca suben refuerzos" y las vigas cruzadas se leen como
"tapado". Este hueco significa "por aca se baja", asi que va liso.

El dibujo viejo queda como respaldo por si no hubiera generador a mano: es feo,
pero el tutorial sin agujero no tiene final.

## 2) La animacion del meteorito pasaba fuera de cuadro

El jugador estaba mirando a su gato o a donde lo hubiera dejado, el meteorito
caia en otro lado de la pantalla y lo unico que llegaba era el sacudon. Se
animaba el momento mas importante del cierre —de donde sale la salida del
nivel— y no se veia.

Ahora la camara se va al punto **antes del aviso**, no en el impacto: la idea es
que llegue a ver el circulo rojo y entienda que ahi va a pasar algo. Y se queda
mirando el agujero **1.1s despues del golpe** antes de volver; ese segundo es el
que convierte el sacudon en "mira lo que acaba de quedar ahi". El sacudon
tambien subio de 0.35 a 0.45.

## 3) Ya no obliga a bajar

La caida arrancaba sola apenas el gato terminaba de hablar, y eso le cerraba el
nivel 0 en la cara a alguien que todavia podia estar probando cosas: pegarle al
Centro de Energia, gastar las flechas de luz, mirar que hace la tienda. Un
tutorial que termina cuando el tutorial quiere y no cuando el jugador quiere le
quita justo lo unico que deberia dar, que es un lugar sin apuro para probar.

El hueco pasa a ser una **puerta**: esta ahi, se ve, y se usa cuando uno decide.
Se espera a que el jugador se acerque por su cuenta (`WaitForPlayerAtHole`), con
un cartelito flotante encima —mismo formato que el del Cofre y la Puerta de
Paga— que dice "Baja cuando estes listo". Hace falta justamente PORQUE ya no
baja solo: sin el, alguien que se queda probando un rato podria no acordarse de
como se seguia. La ultima linea del gato cambio de "Ahora baja" a "Baja cuando
estes listo".

El radio de disparo (1.35) es generoso a proposito: tiene que saltar ANTES de
que el jugador llegue a pisar la celda del hueco. Ahora que el hueco es de
verdad, pisarlo seria caerse por `HoleFallHazard`, y esa caida y la escena
guionada que termina el nivel no pueden pelearse por el mismo paso.

---

# El bug de las paredes, convertido en mecánica (PENDIENTES #16, PLAN 8.3)

Archivos nuevos: `WallWalkState.cs`, `WallClimbProgress.cs`, `BugAlertWindow.cs`,
`VoidFall.cs`, `WallRetaliation.cs`, `WallClimbAbility.cs`. Tocados:
`Targetable.cs`, `GoblinAI.cs`, `AvalancheAttack.cs`, `PlayerController.cs`,
`Shop.cs`.

## Por qué el bug es posible, que es lo que decidió cómo detectarlo

El tilemap de paredes tiene un `CompositeCollider2D`, y un composite funde todos
los tiles vecinos en **un solo polígono**: solo queda geometría en el *contorno*
de la masa de pared, no entre tile y tile. Adentro de esa masa no hay nada con
qué chocar, así que se camina libre; el piso queda del otro lado del contorno y
por eso frena.

O sea que el bug no es un agujero en la colisión: **es la colisión funcionando
al revés de lo que uno espera**. Y de ahí sale la detección entera, que es una
línea: el jugador está adentro de la pared si su celda tiene tile en el tilemap
de paredes. No hacen falta velocidades ni contactos.

## Lo que pasa mientras está arriba

- No recibe daño (`Health.IsInvulnerable`, y solo si no lo había prendido otro
  — pisar la protección de inicio de partida lo dejaría mortal antes de tiempo).
- Puede atacar igual.
- **Sale de la lista de objetivos.** Esto se hizo en DOS lugares y los dos hacen
  falta: `Targetable.FindNearest` y, aparte, la rama de aggro de `GoblinAI`. El
  aggro por haber recibido un flechazo pone al jugador de objetivo **sin pasar
  por la búsqueda del más cercano**, así que con un solo parche bastaba con
  disparar desde la pared para que todos volvieran a perseguirlo.

Lo último es lo que equilibra el estado: el juego sigue corriendo, los enemigos
se van a los Centros, y la presión que el jugador no se lleva se la comen sus
Centros. Quedarse arriba para siempre no es automáticamente lo mejor.

## La ventana de error

Es **la única pantalla del juego que rompe el estilo a propósito**, y contradice
la regla de 6.1 (todo cartel usa `ScreenBannerFactory`). Acá el objetivo es el
contrario: tiene que parecer que el juego se rompió. Con el marco dorado de
siempre se leería como un evento más del guion y el chiste no existiría. El
estilo de sistema operativo —gris, esquinas duras, barra de título,
[ Aceptar ]— es el chiste.

Sale una sola vez por partida: la segunda vez el jugador ya sabe lo que es.

El fondo de la ventana se come los clics a propósito, para que el clic con el
que se cierra no dispare además una flecha (el mismo problema que acababa de
aparecer en la pregunta del tutorial).

## La caída al vacío

Era lo que faltaba programar. La ventana le promete al jugador, con todas las
letras, que para volver abajo alcanza con saltar al vacío — sin esto esa promesa
era mentira y la única salida era la tecla R.

**No es una muerte**, y la diferencia es todo: caerse de la pared es *elegir
volver a la pelea*. Si costara una vida nadie lo haría nunca y el estado de
pared sería una trampa de la que conviene no salir.

El vacío es donde **no hay nada**: ni pared ni piso ni hueco. Las tres preguntas
hacen falta. Sin la de pared, el jugador adentro de la pared se caería al
instante — justo el estado que esto tiene que dejar existir. Sin la de hueco,
cada pozo del mapa contaría como vacío exterior, porque `PaintHole` le borra el
tile de piso justamente para que se vea el agujero.

Y devuelve al jugador **hacia adentro**, no al borde más cercano: desde el borde
quedaría a un paso de volver a caerse.

## La represalia, que además es la pista

La avalancha y no otro ataque, y no es estético: **es el único ataque del juego
que empuja**. Todo lo demás hace daño, y el daño no sirve acá porque arriba el
jugador no lo recibe. Hace falta algo que lo MUEVA.

Y de paso es la mitad de la deducción que regala Trepar Paredes: el jugador
aprende acá, a la fuerza, que una avalancha lo saca de la pared. Lo que el juego
premia es que se dé cuenta solo de que eso funciona **también al revés**. El
castigo es, literalmente, la pista.

## El seguimiento de los tres pasos

`WallClimbProgress` es una máquina de tres pasos **en orden**, no tres banderas
sueltas. Los tres sueltos los junta cualquiera a los tropezones; juntarlos en
ese orden significa que entendió la regla:

1. estuvo adentro de la pared,
2. una avalancha lo bajó,
3. y volvió a la pared **por avalancha**.

Estático como `LockProgress`, y por el mismo motivo: morir recarga la escena.
Un descubrimiento que se borra porque te mataron no es un descubrimiento, y este
en particular puede llevar varias partidas. Lo borra solo "Empezar de Nuevo".

## Nada de esto corre en el tutorial

El techo es un rectángulo tallado adentro de una masa de pared que llega hasta
el borde del mapa, así que **todo lo que rodea al jugador ahí es tile de
pared**. Hoy nada puede empujarlo afuera (el tutorial no tiene Grietas ni
avalanchas), pero el día que algo pueda, saltaría la ventana de "bug detectado"
en medio de la lección. `WallWalkState` y `VoidFall` se apagan con
`TutorialLevel.IsActive`.

## Lo que quedó afuera, y hay que decirlo

- **La fila dorada en el HUD de habilidades.** 8.3 pide que Trepar Paredes se
  vea como el gran hack de la partida, con más resplandor que ninguna. Hoy la
  habilidad funciona y se anuncia con su cartel al ganarla, y su cartel flotante
  en el mundo va en oro — pero **no tiene fila propia en la tira del HUD**. Eso
  necesita entrada en `AbilitiesHudIconStyler`, ícono en `AbilityIconRegistry` y
  un `AbilityType`, que es una tanda aparte.
- **El paso 3 depende de física que no pude probar.** Que la avalancha pueda
  empujar al jugador DENTRO de la pared (y no solo sacarlo) es lo que cierra la
  deducción, y eso depende de si el empujón alcanza para cruzar el contorno del
  composite. El código ya lo contempla; si en la práctica no pasa, el premio es
  inalcanzable y hay que darle más empuje a la avalancha o aflojar el paso 3.

---

# Tanda de correcciones (2026-10-15)

## Compilacion rota: `SpawnPointObjective.cs(61)`

Un `\n` dentro de un `[Tooltip(...)]` quedo como salto de linea DE VERDAD al
escribir el archivo, y eso parte el string literal en dos: `CS1010: Newline in
constant`. Es la trampa conocida de los heredocs, que se comen la barra. Se
reunio la linea. Desde ahora el `\n` se escribe siempre como `chr(92)+'n'`,
nunca literal.

## Lo que se arreglo

1. **El Centro de Energia apunalaba a los aliados** convertidos por Flecha de
   Luz. La causa estaba en `EnemyTargeting.GetHealth`, que es el unico lugar
   donde TODO lo del jugador —la daga del Centro, las explosiones, el hielo, el
   rayo— pregunta "esto es un enemigo valido". Como convertir no cambia ni el
   componente ni el tag, el aliado seguia contestando que si. Una linea ahi
   arregla todos los casos de una.

2. **Entrar al nivel 1 pasaba por Game Over.** Ahora que el hueco del final del
   tutorial es un hueco de verdad en el tilemap, `HoleFallHazard` veia al
   jugador caer en uno y lo mataba — justo lo que la animacion del final hace.
   Ese vigilante ya tenia un guardia (`playerController.enabled`), y la
   animacion no lo usaba. Ahora lo apaga antes de mover al jugador.

3. **Caja invulnerable con nieve encima.** Misma regla que ya tenia el Cofre, y
   por el mismo motivo: lo que esta debajo de la nieve el jugador no lo VE.
   Peor con las cajas, porque las rompe cualquier cosa que pase cerca — media
   tormenta podia llevarse el loot del nivel sin que se enterara de que existia.

4. **El segundo Centro ahora es una Luna** (`MoonSpriteFactory`). Antes copiaba
   el sprite del Centro vivo y le pasaba un gris por encima: el mismo planeta
   con un filtro, que se leia como marcador de programador. La Luna sigue
   siendo de la misma familia —cuerpo celeste redondo, mismo tamanio— asi que
   se entiende sin explicacion, y **no brilla con luz propia**, que es
   exactamente lo que hay que contar de un Centro apagado.

5. **Saltarse el tutorial ya no te deja sin la Sombra.** Salia de la caja que el
   gato aparece, y saltar destruia la caja sin abrirla: quien apretaba el boton
   empezaba el nivel 1 sin la unica habilidad que el juego da de arranque, y sin
   forma de conseguirla. Eso convertia el boton de saltar en un castigo
   escondido.

6. **La primera caja del tutorial, al centro de su celda.** Le llegaba una
   posicion calculada a mano que no caia en ninguna celda.

7. **La tienda del Centro ya se puede cerrar en el tutorial.** Compartia tecla
   con el avance del dialogo, asi que cada pulsacion hacia las dos cosas. Con
   dialogo en pantalla la tecla ahora es del dialogo y nada mas.

8. **La barra de Ronda vuelve, salvo en el techo.** Se habia sacado entera del
   HUD y eso fue pasarse: lo que molestaba era verla en el tutorial, donde no
   hay rondas.

9. **La Grieta ciega, contada como regla.** No reacciona a que un converso le
   pegue. En vez de arreglarlo se explica en el tutorial — y explicado deja de
   ser una falla y pasa a ser la mejor razon para usar esas flechas.

10. **La pausa ya no sacude la camara.** El sacudon corre con tiempo sin
    escalar (para no congelarse), y eso dejaba la camara temblando encima del
    menu sobre un juego quieto.

11. **Las rondas ya avanzan con aliados.** Un converso no se muere, asi que su
    `OnDied` nunca llegaba y seguia contando como enemigo vivo de la oleada: la
    ronda no terminaba jamas. Para la cuenta, convertir vale lo mismo que matar.

12. **Menos chispas en los enemigos en llamas** (intervalo 0.07 a 0.16, cantidad
    6 a 2). El fuego del piso queda igual.

13. **El agradecimiento del gato dura 3 segundos mas.** No es un aviso de
    sistema, es una frase, y con los cuatro de un aviso se iba a mitad de
    lectura.

14. **La embestida del jefe ya no patina.** Iba a 11 de velocidad con la
    animacion al ritmo de su caminata (1.5): cruzaba media pantalla mientras las
    patas daban un paso. Ahora va a 6.5 —sigue siendo mas del cuadruple de su
    caminata— y **la animacion se acelera en la misma proporcion** que el
    desplazamiento real.

15. **La salida del estado de pared.** No era un bug de deteccion: el relleno de
    pared se dibuja con un tile plano `voidBlue` (azul casi negro) y el vacio de
    verdad se ve EXACTAMENTE IGUAL. El jugador miraba dos cosas identicas de las
    que una lo sostiene y la otra no. Buscar el borde a ciegas no es una
    mecanica, es adivinar. La alerta ya prometia la salida con las palabras
    justas —*saltar al vacio CON FE*— asi que ahora **[Espacio] estando en la
    pared te tira**, literal: saltas sin ver adonde y el juego te deja abajo.

---

# Dos correcciones mas (2026-10-15)

## `[Tooltip]` duplicado rompia la compilacion (CS0579)

Un parche agrego un `[Tooltip]` arriba de un campo de `AssaultFlames` que ya
tenia uno. Se unieron en uno solo.

**El verificador no lo vio**, igual que no habia visto el string partido del
error anterior: su chequeo viejo solo miraba dos `[Tooltip]` exactamente
seguidos en el texto. Se reemplazo por uno que cuenta **por bloque de
atributos**, que es como lo ve el compilador, y que cubre `Tooltip`, `Header`,
`Space`, `Range`, `TextArea` y `HideInInspector`.

La sutileza esta en cuando se corta el bloque: `[SerializeField] private float
x = 1f;` es atributo Y declaracion en la misma linea, asi que CIERRA el bloque.
Sin eso el contador no se reinicia nunca y marca 2554 falsos positivos.

## La caja del tutorial no se podia romper — regresion mia

La invulnerabilidad por nieve que se agrego el request pasado preguntaba
`!SnowField.IsFree(...)`. Y `IsFree` devuelve **false cuando no hay tormenta**.

Eso esta bien para quien la escribio: la bola de nieve que cae pregunta "este
recuadro esta libre para que yo aterrice", y sin grilla de referencia la
respuesta prudente es "no". Pero **negada** significa "tiene nieve", asi que en
un nivel donde nunca nevo —o sea, en casi todos— el mapa entero figuraba
cubierto. La caja quedaba invulnerable siempre.

Se agrego `SnowField.HasSnow`, que es la pregunta que de verdad hacia falta y
contesta false sin tormenta. `IsFree` queda para sus dos usos originales (la
bola buscando donde caer).

**Y arreglo de paso un bug anterior que nadie habia reportado**: `Chest`
preguntaba igual, asi que los Cofres venian mostrando "Cubierto de nieve" en
niveles donde no habia nevado nunca.

## En pausa no se ve el dialogo del gato

El menu y la Tienda ocupan el centro de la pantalla y la barra de charla vive
abajo del todo: se encimaban. Ahora las dos clases de dialogo —`CatDialogue` y
`DialogueBox`— se esconden mientras haya un panel abierto.

Se BAJA EL ALPHA en vez de apagar el objeto: apagarlo pararia su propio
`Update`, que es justo el que vigila esto, y la barra quedaria escondida para
siempre despues de la primera pausa.

`DialogueBox` ademas apaga raycasts e interaccion, porque tiene botones:
invisible pero clickeable, el jugador apretaria "Reanudar" y estaria eligiendo
una respuesta del tutorial sin verla.

Lo que NO se toca es `waiting`: la linea sigue pendiente mientras el menu esta
abierto y vuelve tal cual al cerrarlo. La pausa no hace avanzar el tutorial.

---

# El tutorial ahora senala el HUD cuando explica las Flechas de Luz

El gato las explicaba con palabras mientras el jugador miraba el cuadro de
dialogo, abajo en la pantalla. La tira donde se eligen las flechas esta en otro
lado y no pasaba nada ahi, asi que **la explicacion y la cosa explicada nunca se
tocaban**: el jugador terminaba de leer sabiendo QUE hacen las flechas de luz y
sin haber mirado nunca DONDE se eligen.

`ArrowTypeHud.HighlightType(tipo, segundos)` hace las dos cosas juntas, y juntas
a proposito: **equipa** el tipo y lo deja **latiendo** en el HUD. Equiparlo solo
seria un cambio silencioso que el jugador no registra; latir sin equipar lo
obligaria a ir a buscarlo despues. Asi el boton se enciende, se marca solo, y la
primera vez que dispare despues de la explicacion va a salir justamente lo que le
acaban de explicar.

Tres detalles que decidieron la implementacion:

- **Late a 2 por segundo.** Mas lento no se lee como "mirame aca"; mas rapido es
  un parpadeo que compite con el texto que el jugador esta tratando de leer.
- **Crece poco (22%).** La tira de flechas es una fila apretada y un boton que
  se infla mucho se encima con sus vecinos.
- **Tiempo SIN escalar.** El cuadro de dialogo pone `timeScale` en 0, asi que
  con tiempo normal el boton se congelaria a mitad del latido — justo durante
  los unicos segundos en que tiene que estar vivo.

Y el latido corre **despues** de `RefreshAll`, que repinta el borde de todos los
botones en cada cuadro: puesto antes se perdia entero sin dejar rastro de por
que. El color del latido es el mismo dorado de "flecha seleccionada" que el
jugador va a ver el resto de la partida, asi que aprenderlo aca le sirve despues.

---

# Las dos tiendas: salir de una ventana sin pelearse

## La X de la Tienda de Habilidades volvia al menu

Estaba cableada a `BackToMenu`, asi que cerrar la tienda **abria el menu** y el
jugador tenia que cerrar dos ventanas para volver al juego. En el tutorial, donde
la tienda se abre sola para explicarse, era peor: el jugador nunca pidio el menu
y de golpe lo tenia encima.

Volver al menu es lo que hace una flecha o un "Volver"; **una X cierra**. Ahora
llama a `Continue()`, que es ademas lo que Escape ya hacia sobre ese mismo panel
— dos formas de salir que hacian cosas distintas es lo que vuelve impredecible
una interfaz.

## La Tienda del Centro no se podia cerrar — arreglo mio mal hecho

El request anterior bloqueaba la tecla de interaccion durante el dialogo del
tutorial, porque se comparte con el avance del gato. Pero bloqueaba **las dos
cosas, abrir y cerrar**: si el jugador abria la tienda y despues aparecia una
linea, quedaba encerrado sin salida.

La regla ahora es **asimetrica a proposito**: ABRIR espera a que no haya
dialogo, CERRAR funciona siempre. Un panel del que no se puede salir es bastante
peor que uno que se abre de mas.

Y ademas se le puso su propia **X**, igual en forma y color a la de la Tienda de
Habilidades. Se cerraba solo con una tecla, y una tecla no se ve: quien no
adivinaba cual era se quedaba mirando una ventana sin salida. Son dos tiendas, y
lo que se aprende en una tiene que servir en la otra.

---

# El cierre del tutorial: el Centro baja primero

Pedido: antes de tirarse por el hueco, el jugador tiene que **empujar el Centro
de Energia adentro**. Si lo manda a otro hueco, o si se tira el primero, esa
parte se repite con una explicacion del gato.

## Por que esta leccion va al final y por que no se puede leer

Todo el nivel 0 viene diciendo lo mismo con palabras —no vayas solo, lleva el
Centro contigo— y el jugador puede asentir sin haber entendido nada. Aca tiene
que **hacerlo**. Es la unica parte del tutorial que no se pasa leyendo.

**Repetir no es castigar.** No se pierde vida ni progreso ni hay que rehacer
nada: vuelve el Centro, el gato explica QUE salio mal, y se intenta otra vez. Lo
unico que cuesta equivocarse es volver a intentar.

Y el reintento es **donde se explica la daga**. No antes: antes seria una
instruccion mas entre otras y se olvidaria con el resto. Justo despues de
equivocarse, la pregunta "y entonces como lo muevo" ya esta en la cabeza del
jugador y la respuesta se queda.

Los dos errores dicen cosas distintas a proposito: tirarse primero es haberse
olvidado del Centro; mandarlo al hueco equivocado es otra cosa.

## Tres cosas que habrian roto esto, encontradas al armarlo

1. **Tirar el Centro a un hueco mataba al jugador.** `EnergyCenterGuard` escucha
   la muerte del Centro y mata al jugador con ella — normalmente correcto, es su
   compania y su objetivo a la vez. Pero aca tirarlo es ACERTAR: hacer bien el
   ultimo ejercicio del tutorial terminaba la partida con un Game Over, y
   equivocarse tambien. En el techo esa regla se apaga.

2. **El Centro revivido volvia muerto.** `SummonEnergyCenter` solo lo reubica y
   lo prende; no le toca la vida. Reaparecia con cero y se moria al cuadro
   siguiente, en un bucle infinito.

3. **Preguntar `activeInHierarchy` no servia.** Un Centro caido por un hueco
   queda con el objeto vivo y la vida en cero, asi que esa pregunta daba que si
   y el reintento esperaba para siempre a un Centro muerto. Hay que mirar la
   vida.

## Como se entera el guion

`EnergyCenterEffects` ahora deja un aviso estatico (`ReportedHoleFall` y en que
celda). Estatico y no un evento porque quien escucha es una corrutina que va y
viene: con un evento habria que suscribirse y desuscribirse en cada vuelta del
reintento, y olvidarse una sola vez dejaria al tutorial escuchando a un Centro
que ya no existe.

El hueco de salida son sus cuatro celdas, ceja incluida: el Centro empujado
contra la ceja se cae igual, y para el jugador eso fue acertar.

Y el Centro reaparece **lejos del agujero, del lado opuesto**: al borde haria
que el siguiente intento saliera bien de casualidad, y entonces no habria
aprendido a empujarlo, que es todo el punto.

---

# Tanda grande del 2026-10-15

Lo que cambia el juego de fondo (lluvia+ventisca, el gato que te atrapa, la
habilidad de desvio, el rediseno de la Rata con su trampa raticida, el cetro, el
movimiento estilo Tibia y el rediseno del Vampiro) se anoto en **PLAN.md
seccion 10**. Lo de abajo es lo que se arreglo.

## Una Grieta muerta se queda muerta

Lo que revivia la Grieta era el castigo de "ultimo aliento": si te matan cuando
la estabas rompiendo, vuelve. Suena justo y no lo era — se muere casi siempre
peleando contra el jefe DE ESA Grieta, o sea justo cuando ya la ganaste. Perder
el trabajo hecho por morirte en el ultimo golpe no ensenia nada.

La regla pasa a ser la que el jugador ya creia vigente, porque el resto del
progreso funciona asi: **rota es rota**. `ResetForPunishment` queda en pie sin
que nadie la llame — es la unica forma correcta de revivir una Grieta y el dia
que haga falta va a estar ahi.

## La pantalla temblaba por todo

`HitFeedback` lo lleva TODO lo que tiene vida —cada goblin, caja, barricada,
cofre— y su `shakeScreen` viene en true en todos los prefabs. O sea que la
camara temblaba en cada flechazo acertado: decenas de veces por pelea, y por
cosas que le pasaban al ENEMIGO.

Un sacudon dice "esto te pasa a vos". Usado para todo deja de decir nada. Ahora
solo tiembla por el jugador y por los Centros. Se saco tambien el temblor
continuo que la avalancha hacia cada 0.06s mientras te arrastra.

## El dagazo de la Sombra no alcanzaba lo que se veia que alcanzaba

El golpe se DIBUJABA donde esta la sombra pero se MEDIA desde el jugador. Eso
arreglaba un defecto viejo (un enemigo pegado al jugador quedaba fuera del cono
de la sombra) pero creaba uno peor: un enemigo **detras de la sombra** veia la
animacion atravesarlo sin recibir nada, porque medido desde el jugador estaba a
"distancia a la sombra + lo suyo" y se pasaba del alcance.

Un golpe que se ve acertar y no hace dano es de los peores errores posibles: el
jugador deja de confiar en lo que ve.

Ahora vale **cualquiera de los dos conos** — el de la sombra y el del jugador.
La union arregla los dos casos sin elegir cual sacrificar.

## Enemigos que caen a los huecos (`EnemyHoleFall`, nuevo)

Llegar ahi es siempre culpa de alguien: el pathfinding esquiva los huecos, asi
que si un enemigo esta adentro de uno es porque **algo lo empujo** — un
flechazo, una explosion, el viento, la avalancha, un dagazo, o el apreton de sus
propios companieros contra el borde. Eso convierte los huecos en **algo que el
jugador puede usar**.

Los dos huecos hacen cosas distintas, igual que ya se ven distintos:

- **Lava** → muere, y **el botin se quema con el**. Tirarlo ahi es cambiar su
  loot por sacartelo de encima ya.
- **Hueco normal** → **no muere**. Se cae, desaparece, y a los 2 segundos sube
  por el borde **con la vida que le quedaba**.

Que el hueco comun no mate es lo que impide que esto rompa el juego: si matara,
el empujon seria un boton de "ganar" gratis contra cualquier enemigo parado
cerca de un borde, y los mapas estan llenos de bordes. Asi, empujarlo es ganar
**tiempo**.

## El Centro de Energia

- **El Game Over dibujaba el sprite equivocado.** Se pedia el renderer de la
  raiz, que tiene el sprite viejo del prefab y encima esta apagado; lo que se ve
  de verdad se dibuja en un hijo. Ahora se pide `CoreSprite`, que existe
  exactamente por esto.
- **Los meteoritos de la Grieta no lo tocaban.** Buscaban `Health` solo en el
  objeto del collider. Era un ataque que no podia amenazar lo unico que el
  jugador esta obligado a defender.
- **Caer a un hueco dejaba la partida imposible de reintentar.** Moria, apretabas
  R, la escena recargaba y el Centro volvia a su posicion guardada — que era EL
  HUECO. Se caia otra vez, al instante. La unica salida era "Empezar de Nuevo",
  perdiendo todo. Ahora, al arrancar el nivel, un Centro parado sobre un hueco
  se corre al piso firme mas cercano.

## La reja de hierro cobraba por usarse

Cobraba los 40 cada vez que la subias, sin distinguir **bajar la palanca** de
**perder la reja**. Pero la palanca existe para abrirte paso y volver a cerrar:
cobrar eso convertia el gesto normal de usarla en un gasto, asi que la jugada
optima era no tocarla nunca — o sea, no usar la mitad de la trampa.

Ahora bajar y volver a subir es gratis, y vuelve **con los golpes que ya traia**
(si curara, bajar y subir seria una reparacion gratis). Los 40 se pagan solo
cuando te la destruyeron, y ahi vuelve entera. El cartel lo dice: "Levantar
reja" contra "Reparar reja (40 monedas)".

## El resto

- **El Centro se puede daniar con tus flechas en TODAS las dificultades**, no
  solo en dificil. Defenderlo deberia exigir punteria, no volumen de disparos;
  con el Centro inmune, la jugada optima en facil y normal era disparar a ciegas
  hacia el bulto.
- **Los meteoritos dirigidos ya no atraviesan paredes.** Caian sobre enemigos que
  el jugador no podia ni ver. Se comprueba linea de vista caminando la recta por
  celdas, que es como razona el resto del juego.
- **Los orbes pegan 6-11 (eran 2-5) y escalan con "Dano de Disparo"**, no con el
  de la daga. Son proyectiles que orbitan, no un arma cuerpo a cuerpo: el que
  subia disparo veia que sus orbes no cambiaban y no tenia como entender por que.
- **La camara ve mas mapa** (zoom 6 → 7.6 en la escena).
- **Los jefes no se mueven mientras hacen su ataque.** Los flechazos los
  arrastraban de costado durante la embestida: la animacion contaba una cosa y
  el cuerpo iba para otra, y rompia la unica forma justa de esquivarla, que es
  leer hacia donde apunta. El dano sigue igual.

---

# Bucle de muertes al entrar al nivel 1 — regresion mia

**Sintoma.** Saltar el tutorial, y durante la animacion de camara que presenta
las Grietas el jugador empezaba a morir en bucle. Respawnear volvia a la misma
muerte. En consola: *"Goblin(Clone): no se encontro camino hacia EnergyCenter"*.

## La causa: un `Awake` contra otro `Awake`

El request pasado agregue `RescueFromHoleAtStart` al Centro de Energia, para
arreglar un bug real (si el Centro se caia a un hueco, apretar R lo devolvia AL
HUECO y la partida quedaba imposible de reintentar). Lo puse en `Awake`.

**`ProceduralLevelGenerator` talla el mapa en SU `Awake`**, y Unity no garantiza
en que orden corren los `Awake` de dos objetos distintos. Cuando ganaba el
rescate, leia los tilemaps del nivel ANTERIOR, decidia que el Centro estaba
sobre un hueco que ya no iba a existir, y lo mudaba a una celda que el generador
convertia en pared un instante despues.

De ahi salian los dos sintomas de una:

- El Centro quedaba metido en una pared → los enemigos no encontraban camino
  hasta el (el mensaje de consola).
- O caia sobre un hueco de verdad → se caia, moria, y como la muerte del Centro
  mata al jugador (`EnergyCenterGuard`), empezaba el bucle. Respawnear recarga
  la escena, el mismo orden vuelve a darse, misma muerte.

Y el jugador era invulnerable en ese momento (`ProtectPlayerUntilChosen`), lo
que lo hacia mas raro de leer: `Health.Kill` no mira la invulnerabilidad a
proposito — es la muerte guionada, no un golpe.

## El arreglo

**El rescate se mudo a `Start`.** Unity SI garantiza que todos los `Awake`
corren antes que cualquier `Start`, asi que desde ahi el mapa ya existe y lo que
se lee es el nivel de verdad. El bug que el rescate arreglaba sigue arreglado.

## Y una segunda red, que vale por si misma

`EnergyCenterGuard` ahora **no termina la partida durante la presentacion del
nivel**. La camara pasea por las Grietas y la puerta antes de darle el control
al jugador: perder ahi, por lo que sea, no es una derrota — es que el juego se
termino solo.

El flag `LevelIntroSequence.IsPlaying` se apaga en un `finally` y **tambien en
`OnDisable`**: si la corrutina se corta de golpe (el objeto se destruye, una
recarga de escena) su `finally` no corre, Unity suelta el iterador y listo. Sin
esa segunda limpieza el flag podia quedar en true para siempre y la partida se
volvia imposible de perder por el Centro durante todo el resto del juego.

## Nota aparte: 10 de vida es lo normal

El "0/10" de la barra no es un bug. La vida base del jugador en la escena ES 10;
el 110/150 de capturas anteriores venia de las mejoras compradas en esa partida.
En una partida nueva se arranca con 10.

---

# Dos regresiones mias de la tanda anterior

## Los enemigos del tutorial salian diminutos

`EnemyHoleFall` (el componente nuevo que hace que los enemigos se caigan a los
huecos) no sabia distinguir "estoy adentro de un hueco" de "estoy APARECIENDO
por un hueco".

Los refuerzos suben **por la escalera de un hueco** (`LadderSpawns` +
`EnemySpawnLaunch.SetupClimb`): nacen parados en la celda de la escalera, que es
parte del hueco. Asi que el enemigo se "caia" en el mismo cuadro en que
aparecia.

Y el danio fue peor que un enemigo de menos. `EnemySpawnLaunch` lo hace nacer
**diminuto** y lo va agrandando mientras trepa; la caida le guardaba la escala
de ESE instante —o sea, diminuta— como su tamanio normal, y se la devolvia al
terminar. De ahi los enemigos que apenas se veian.

Ahora `EnemyHoleFall` se abstiene mientras exista `EnemySpawnLaunch` (que se
destruye solo al aterrizar, asi que su presencia es exactamente la pregunta
"todavia esta llegando") y tambien mientras la IA este apagada, que significa
que otro sistema esta manejando ese cuerpo.

## La daga le pegaba al propio jugador

Esta es mas fea y la cause al arreglar el alcance de la Sombra.

Antes el jugador se salvaba **por casualidad**: el circulo de busqueda salia de
el, asi que su propio collider entraba en la lista, pero la direccion hacia si
mismo daba cero y habia un `continue` para vectores nulos. Ese `continue` era lo
unico que impedia que se apunalara solo — un accidente feliz, no una regla
escrita en ningun lado.

Al reescribir el alcance, "pegado encima" paso a contar como acierto —y tiene
que contar, un enemigo encima del jugador debe recibir el golpe—, y con eso el
accidente feliz se termino: cada dagazo se lo cobraba el propio jugador.

Afectaba a las DOS dagas, la del jugador y la de la Sombra; se noto primero en
la de la Sombra porque pega desde atras y sin que uno la pida.

Ahora la regla esta dicha con todas las letras: el collider con tag `Player` se
saltea antes de cualquier otra cosa.

---

# El Centro ya no revienta si lo que paso fue que se cayo

Caerse por un hueco ya tiene su animacion entera: se hunde girando, se achica
hasta perderse y la sombra se apaga debajo. Reventar DESPUES de eso es contar
dos muertes distintas para el mismo hecho — y encima la explosion salia en la
boca del pozo, o sea en un lugar donde el Centro ya no estaba.

En el tutorial se notaba todavia mas, porque ahi tirarlo al hueco es justamente
lo que el juego pide: **acertar el ultimo ejercicio terminaba con el Centro
reventando como si lo hubieras perdido**.

La regla se puso por CAUSA y no por "si es el tutorial": si murio cayendose
(`HoleFallSourceName`), no explota. Vale igual en cualquier nivel, donde el
problema era el mismo aunque ahi perderlo si sea una derrota.

# Los carteles del hueco, legibles

Estaban flotando arriba del agujero, en celeste y chicos. El piso del techo es
gris azulado, asi que un texto celeste encima es **dos azules discutiendo** y
apenas se alcanzaba a leer.

Los dos carteles del agujero (el de empujar el Centro y el de bajar) ahora van:

- **Encima del negro del agujero.** Es lo unico negro del techo, o sea el unico
  lugar de la pantalla donde un texto claro tiene contraste de verdad.
- **En dorado**, que es el color que el juego ya usa para todo lo que importa y
  que sobre negro se lee de lejos.
- **Al doble de tamanio** (de 24 a 32 de fuente, y de 0.08 a 0.115 de escala).
- **En dos renglones**: en uno solo el texto es mas ancho que el agujero y las
  puntas se salian a la zona clara, que es justo donde no se lee.

---

# Sistema de guardado (PLAN 7.9)

Archivos nuevos: `SaveData.cs`, `SaveSlots.cs`, `SaveSlotPanel.cs`. Diez clases
de progreso ganaron un `Export`/`Import`.

## De donde salio la lista de que guardar

No se escribio adivinando. El juego ya tenia escrito, en un solo lugar,
exactamente que cosas componen una partida: el boton **"Empezar de Nuevo"**, que
las borra todas para arrancar limpio. Esa lista de reseteos es, palabra por
palabra, la lista de lo que hay que guardar — cualquier cosa que haya que
limpiar para empezar de cero es cosa que define la partida en curso.

Conviene tocar las dos juntas: el dia que se agregue algo que haya que
resetear, va a aparecer en ese metodo, y entonces tambien va aca.

## Por reflexion lo que se puede, a mano lo que no

`PlayerProgress` tiene cuarenta y pico de campos publicos y crece cada vez que
se agrega una mejora. Copiarlos a mano garantiza que algun dia alguien agregue
el numero 45 y se olvide — y un guardado al que le falta un campo **no falla
ruidosamente**: le devuelve al jugador una partida con una mejora de menos, que
es bastante peor que un error.

Asi que todo lo que son campos publicos sueltos se lee con reflexion y los
campos nuevos entran solos. Lo que tiene estado privado (diccionarios,
conjuntos, enums) no se puede leer asi, y para esos se agrego un
exportar/importar explicito.

Se guarda **por nombre y no por posicion**: agregar un campo en el medio de la
clase correria todos los de abajo, y un guardado viejo devolveria los valores
cambiados de lugar — el jugador abriria su partida y tendria la vida que le
correspondia a la municion.

## Archivos, no `PlayerPrefs`

`PlayerPrefs` es para preferencias y en Windows termina en el registro, donde el
jugador no lo puede ver, copiar ni respaldar. Una partida guardada es suya:
tiene que poder llevarsela, hacerle una copia antes de probar algo, o borrarla a
mano. Un `.json` en `persistentDataPath/partidas/` hace las tres cosas gratis.

**Escritura atomica**: se escribe a un temporal y recien despues se reemplaza el
bueno. Si el juego se cierra justo mientras guarda, lo que se rompe es el
temporal y el guardado anterior sigue entero.

## Cuando se guarda

**Al limpiar una ronda.** Es el unico momento en que el juego esta de verdad
quieto: no quedan enemigos, nadie esta cayendo a un hueco, ninguna animacion a
medias. Guardar en plena pelea congelaria un estado que al cargarlo no tendria
con que seguir.

**Y si no hay ranura elegida, se toma la primera libre.** Sin esto el sistema
tenia un agujero justo donde mas importa — la primera partida de todas: no hay
nada guardado, asi que la pantalla de seleccion no aparece (bien: tres ranuras
vacias no son una eleccion), asi que no hay ranura activa, asi que no se guarda
nada. El jugador jugaba una partida entera que no se guardaba en ningun lado y
lo descubria al volver.

Si las tres estan ocupadas **no se pisa ninguna**: borrar la partida de alguien
sin que lo haya pedido es peor que no guardar.

## La pantalla de partidas

Sale **una vez por ejecucion**, no por carga de escena: esta escena se recarga
todo el tiempo (al morir, con R, al pasar de piso) y volver a preguntar cada vez
seria insoportable.

Va **antes que la de dificultad**, y el orden no es arbitrario: cargar una
partida trae su dificultad puesta, asi que preguntarla antes seria preguntar
algo que la respuesta siguiente va a pisar.

Cada tarjeta muestra **el porcentaje de torre**, no "nivel 3 de 7". Fue un
pedido explicito con una razon buena: el jugador pasa la partida mirando el HUD
de la torre que se apaga piso por piso, asi que el porcentaje es un dato que ya
sabe leer.

Si no hay nada guardado **no se muestra nada**. Una pantalla de seleccion con
tres ranuras vacias es un tramite entre el jugador y el boton de jugar.

## Lo que NO se guarda, a proposito

- **`RunStats`** son los numeros del resumen de game over: pertenecen al intento,
  no a la partida. Cargar y que te diga "moriste hace tres dias por un goblin"
  no le sirve a nadie.
- **`LevelTimer`**, el cronometro del piso. Un guardado que recuerda el tiempo
  haria que el ranking premiara cerrar el juego.
- **`BossTierAssignment`**, que se rearma solo a partir de las Grietas del nivel.

## Lo que falta

Un boton **"Guardar en otra ranura"** en el menu de pausa. Hoy el guardado es
automatico y eso cubre el pedido —retomar donde quedaste— pero mover una partida
a otra ranura a mano todavia no se puede. Hace falta un boton en `MenuPanel` de
la escena; `MenuPanelUI` estiliza botones que ya existen por nombre, no los crea.

---

# Tres cosas, y un verificador que fallaba

## `Currency.cs` no compilaba

Tenia `using UnityEngine.Events;` pero no `using UnityEngine;`, y el `Import`
que le agregue usa `Mathf.Max`.

**Mi verificacion lo dejo pasar**, y asi fue como: revise los usings con un
`grep -c "using UnityEngine"`, que cuenta CUALQUIER sub-namespace. `using
UnityEngine.Events;` conto como si fuera `using UnityEngine;` y me dio un falso
OK. Tercera vez que un error de compilacion se me escapa por un chequeo flojo.

Se agrego **`check_usings.py`**, que pide la linea exacta. Costo dos vueltas
afinarlo porque tiene dos trampas que no son obvias:

- Un tipo escrito completo (`System.Collections.Generic.List<...>`) no necesita
  el using. Borrar solo el prefijo no sirve — deja `List<` suelto y lo delata.
  Hay que borrar la aparicion entera.
- `ObstacleTilemaps` contiene `Tilemap`. Sin bordes de palabra, cualquier
  identificador que contenga el nombre de un tipo da un falso positivo.

Pasa limpio sobre los 234 archivos.

## El Centro no volvia tras mandarlo al hueco equivocado

`isFallingIntoHole` se prendia al caerse y **no lo apagaba nadie**. Para el
juego, ese Centro seguia cayendose para siempre: `Update` entraba a
`UpdateHoleFall` y repetia todo — hundirlo, achicarlo al 5% y matarlo — en el
cuadro siguiente. **Revivirlo lo mataba de nuevo, en bucle.**

Por eso se veia la animacion de aparecer pero no el Centro: lo que aparecia se
mataba solo antes de llegar a verse.

Ahora revivir apaga la caida, reinicia su reloj y le devuelve el tamanio. Lo
ultimo es el mismo error que habia dejado a los enemigos del tutorial diminutos
— la caida achica y nadie se acordaba de deshacerlo.

El arreglo es general y no del tutorial: en un nivel normal pasaba igual, con
`RoundHealReset` reviviendo un Centro caido al empezar la ronda siguiente.

## Y reaparece mas lejos del hueco

A cuatro celdas, el jugador tenia que meterse en el espacio que quedaba ENTRE el
Centro y el agujero para empujarlo hacia alla — y ahi no entraba: se caia varias
veces antes de lograrlo. Ahora son seis, con sitio de sobra para pararse del
lado correcto y tomar impulso.

---

# La Rata, el Vampiro y sus hitboxes

El rediseno de la Rata estaba en PLAN 10.4 porque se pidio que lo grande fuera
al plan. Se implementa ahora.

## Lo que hace inatrapable a una rata no es la velocidad

Es que **no se la puede predecir**. Una rata rapida en linea recta es un blanco
facil: se apunta adelante y listo. Lo que desespera de una rata metida en la
casa es que cada vez que creias que la tenias, sale para otro lado.

De ahi las tres piezas de `RatAgility`, y las tres atacan la prediccion y no la
velocidad:

- **Zigzag constante.** Nunca va derecho: rodea su objetivo cruzandose de lado
  a lado mientras se acerca.
- **Cortes al azar.** Cada tanto, sin motivo visible, salta la fase del zigzag.
  Es lo que impide que el jugador le aprenda el ritmo — un zigzag perfectamente
  regular se vuelve predecible en diez segundos, que es justo el problema que
  esto viene a resolver.
- **Escapes.** Si el jugador se le acerca de mas, se escabulle de costado con un
  aceleron corto, con enfriamiento ALEATORIO. Con uno fijo, el jugador aprende a
  contar.

Cada rata arranca con su propia fase: si no, todas cruzan al mismo tiempo y la
camada se mueve como un banco de peces.

Y el zigzag **no la mete en las paredes**: cada desvio se comprueba contra el
mapa antes de aplicarse, y si el lado esta bloqueado va derecho ese cuadro. Sin
eso, una rata persiguiendo por un pasillo angosto se pasaria la vida rebotando.

### Donde se engancha, que es la decision de fondo

`GoblinAI` lo comparten TODOS los enemigos — Goblin, Serpiente, Tortuga,
Vampiro y los jefes. Un zigzag metido ahi adentro se lo comen todos, y ajustar
la Rata pasaria a significar ajustar el juego entero.

Asi que el pathfinding sigue intacto: hay UN punto, justo antes de asignar la
velocidad, donde se le pregunta a `RatAgility` si quiere torcer la direccion.
Cualquier enemigo que no tenga ese componente no se entera de que existe.

Y la Rata **se pone sola** el componente, mirando su tipo de dibujo
(`ProceduralEnemyKind.Rat`), en vez de depender de que alguien se acuerde de
arrastrarlo en el Editor.

## Tamanos por ronda

Tres tamanos, sorteados en un rango que sube con la ronda: rondas 1-3 entre los
dos chicos, de la 7 en adelante entre los dos grandes. Es la forma mas barata de
que un mismo enemigo siga diciendo algo nuevo en la ronda 10.

`GoblinAI.ApplyBodyScale` escala **las tres cosas juntas**: dibujo, dano y
collider. Un enemigo que se ve el doble de grande pero pega y se deja golpear
como uno chico es una mentira visual — el jugador aprende a leer el tamano y el
juego le miente.

## Hitboxes

La Rata tenia un collider de radio **0.16** y el Vampiro **0.13**. Para un bicho
que ademas se mueve rapido eso exige punteria de pixel. Rata a 0.3, Vampiro a
0.28.

## El Vampiro, redibujado

El anterior era una elipse oscura con dos alas del mismo color y dos puntos
rojos: a la distancia a la que se juega no se distinguia de una mancha, y el
aleteo —un cambio de tamano muy chico— no se notaba.

- **Alas con nervaduras y borde festoneado**, no bloques. Una franja mas clara
  cada tres columnas hace de hueso de dedo.
- **El aleteo mueve las PUNTAS**, no el tamano: las puntas suben y bajan
  mientras la base casi no se mueve. Escalar el ala entera —lo que hacia antes—
  se lee como que el bicho se acerca y se aleja, no como que vuela.
- **Tres tonos en el cuerpo**, con la luz de arriba a la izquierda como el resto
  del juego.
- **Cara**: ojos rojos, orejas puntiagudas y dos colmillos blancos.

### Dos defectos que solo aparecieron al renderizarlo

1. **Las alas salian como columnas de 1px separadas.** `round(19.5)` y
   `round(20.5)` dan **20 los dos** — redondeo bancario. Las columnas se
   calculan ahora con enteros.
2. **La cara salia corrida y se comia un colmillo.** Con `x + 0.5f - CenterX`,
   el pixel `CenterX-1` queda a -0.5 del centro y el `CenterX+1` a +1.5: la
   elipse no es simetrica y todo lo que se coloque en `CenterX±algo` sale
   torcido. Se mide en indices de pixel.

   Y al centrarla, el craneo paso a tapar **los dos** colmillos. Van dibujados
   al final de todo: lo ultimo que se pinta es lo que se ve.

---

# La pantalla de partidas, rehecha

## Se veia de otro juego

El panel se armaba con botones de layout automatico y tipografia Arial. Al lado
del menu de pausa parecia de otro juego — y la razon de fondo era una sola:
**la fuente de pixeles no se podia cargar por codigo**.

Es un asset del proyecto (`4 GUI/TinyFontCraftpixPixel.otf`) que los textos de
la escena tienen arrastrado desde el Inspector, pero **no esta en una carpeta
`Resources`**, asi que `Resources.Load` no la encuentra. Todo lo que el juego
dibuja por codigo terminaba en Arial.

Se agrego `UiFont`, que **se la pide prestada a un texto que ya este en
pantalla**: el Canvas esta lleno de textos de la escena que si la tienen, y
alcanza con quedarse con la del primero que no sea Arial. Mismo truco con el que
`HitFeedback` consigue el prefab del numero de daño sin tenerlo arrastrado. Si
no encuentra ninguno cae en Arial — nunca devuelve null, porque un `Text` sin
fuente no dibuja nada y un menu invisible es peor que uno feo.

Con eso resuelto, el panel copia las tres cosas que definen a los paneles de
`MenuPanelUI`: borde claro de 3px con relleno azul muy oscuro, barra de titulo
dorada de ancho completo, y los colores de boton que el jugador ya aprendio ahi
— azul la accion principal, verde empezar, rojo borrar.

## Los botones se salian del panel

Estaban en un `VerticalLayoutGroup` que repartia el alto disponible: con el
panel mas alto que el contenido, estiraba cada boton hasta que el ultimo se
salia por abajo, dejando aire arriba.

Ahora **el panel se dimensiona a partir de las filas**, no al reves: cuatro
filas de 38 con 6 de separacion dan 170 de contenido, mas la barra de titulo y
el relleno dan 232 de alto. Las filas se colocan a mano en posiciones ya
decididas. No hay nada que repartir, asi que no hay nada que se pueda estirar.

## Y va antes del tutorial

Era lo que mas importaba y estaba mal: aparecia al final de la presentacion de
camara, o sea DESPUES del tutorial. Un jugador que venia a retomar su partida
del piso 4 tenia que mirar entero el tutorial del techo antes de poder decir que
no lo queria.

Ahora lo piden las dos puertas de entrada —`RooftopTutorial.Run` y
`LevelIntroSequence.StartInner`— y el que llegue primero lo muestra; el estatico
hace que el otro no haga nada.

**Lo bueno es que la regla de "si cargo partida no hay tutorial" no hubo que
programarla.** La partida guardada se acuerda de si el tutorial ya se vio
(`TutorialProgress`), asi que cargarla trae la respuesta puesta — y cargar
ademas recarga la escena, con lo que la corrutina del tutorial ni llega a
correr. Una ranura vacia no cambia nada y el tutorial sigue como siempre.

## Y la pausa, reafirmada cada cuadro

Misma carrera perdida que ya le habia pasado al cuadro de dialogo del tutorial:
`Shop.CloseAll()` corre en su `Start()` y ahi pone `timeScale = 1`, y el orden
contra el momento en que aparece este panel no esta definido. Se reafirma en
`LateUpdate`, y se suelta en `OnDestroy` por si el panel muere por otra via —
un juego que arranca congelado para siempre es peor que uno sin pantalla de
seleccion.

---

# La ronda comprada no volvia al reabrir el juego

El jugador compraba "RONDA 2" para no repetir lo ya ganado, cerraba el juego, y
al volver arrancaba en la 1.

## El dato SI estaba guardado

`PlayerProgress.PurchasedCheckpointRound` es un campo publico estatico, y el
guardado captura esa clase entera por reflexion. Se guardaba bien.

**Lo que faltaba era que alguien lo aplicara.** `RoundManager.Start()` arrancaba
siempre con `CurrentRound = 1`; el checkpoint lo leia unicamente el respawn tras
morir (`Shop.Continue` → `RestartAtRound`). Abrir el juego lo ignoraba por
completo, asi que el jugador habia pagado por algo que se perdia al cerrar.

Ahora `Start` arranca en la ronda comprada. Por defecto vale 1, asi que para
quien no compro nada no cambia absolutamente nada.

## Y una auditoria que encontro un segundo bug del mismo tipo

Aprovechando que el reporte era "esto no se guardo", se reviso QUE captura de
verdad la reflexion en cada clase. Aparecio uno que nadie habia notado:

**`PlayerAmmo.EquippedType` no se guardaba.** Es un `enum`, y el filtro de tipos
soportados solo aceptaba int, bool, float y string. El jugador cargaba su
partida y volvia con las flechas normales puestas.

Es la peor forma de fallar que puede tener un guardado: **no revienta, devuelve
una partida con algo de menos**. Por eso la lista no se amplio agregando el caso
que fallo sino por FAMILIA de tipo —cualquier enum entra— asi el enum que
alguien agregue manana ya esta cubierto.

Los enum se guardan como su NUMERO y no como su nombre: un nombre cambia si
alguien renombra un valor del enum, y ahi los guardados viejos dejan de
entenderse.

Con eso, la auditoria da **0 campos perdidos** en las cuatro clases que se
guardan por reflexion (99 campos en total).

---

# Las rondas ahora empiezan de cero en cada piso

El pedido: la ronda comprada no es global, es por nivel. Cada piso nuevo hay que
volver a hacer todas las rondas.

## Se reinician DOS numeros, y el segundo es el que importa

- `PurchasedCheckpointRound` — donde arranca el piso.
- `FurthestClearedRound` — hasta donde te deja COMPRAR la tienda ("solo podes
  saltar a una ronda que ya ganaste").

Reiniciando solo el primero, en el piso 2 se podia comprar la ronda 9 **de
entrada** —porque ya se habia ganado en el piso 1— y el reinicio no servia de
nada. Van los dos.

## Lo que NO se reinicia

`RespawnSkipPurchases`, que cuenta cuantas veces se compro y encarece la
siguiente. Esa cuenta es de la PARTIDA: si se reiniciara por piso, comprar
rondas volveria a costar barato en cada uno y dejaria de tener freno.

**Es una decision de economia, no tecnica** — si la idea era que cada piso
empezara tambien con el precio barato, es una linea mas.

## Donde va el reinicio

Justo antes de cargar el piso siguiente, y no arriba junto a
`NotifyLevelCleared`: el panel de resultados que se acaba de mostrar habla del
piso que termino, asi que sus numeros tienen que seguir siendo los de ese piso
mientras el jugador lo lee.

`LevelExitDoor` es la unica via de avanzar de piso, asi que alcanza con tocar
ahi.

## Dos efectos secundarios, los dos coherentes

- **"RONDA MAXIMA"** en el resumen de partida (`MenuPanelUI`) pasa a ser la del
  piso actual en vez de la de toda la partida. Es mas util asi, pero es un
  cambio de significado y conviene saberlo.
- **Los cofres que se abren solos al superar una ronda record** vuelven a
  contar desde la ronda 1 en cada piso, que es lo que corresponde: son cofres
  distintos, de un piso distinto.


---

# Los aliados de luz, los jefes y el hielo

Cuatro reportes de una sola sesion de prueba. Tres de ellos resultaron ser la
misma clase de problema: **un sistema que pregunta "de que lado estas" en un
lugar, y otro que no pregunta en ninguno.**

## 1. Los aliados que pelean de lejos no le pegaban a nadie

El reporte: un Vampiro convertido por una Flecha de Luz no le hace dano a los
enemigos, el Goblin de Fuego convertido tampoco, **y ademas parecia que esos
tiros SI le pegaban al jugador**. Las tres cosas eran el mismo bug y la ultima
no era una impresion: era literal.

El cuerpo a cuerpo de un aliado funcionaba desde el primer dia porque le pega a
`currentTarget`, y ese objetivo sale de `Targetable.FindNearestHostile`, que ya
sabe de bandos. El ataque a distancia no pasa por ahi: crea un
`EnemyProjectile`, y ese proyectil tenia el bando **grabado en el codigo**:

    if (!hit.CompareTag("Player") && !hit.CompareTag("EnergyCenter")) continue;

O sea que el tiro de un aliado atravesaba a los enemigos sin tocarlos y se iba
derecho a buscar a quien lo habia convertido. Funcionaba exactamente como
estaba escrito.

**El arreglo tiene dos partes, y la segunda es la que importa a futuro.** La
primera: `EnemyProjectile.MarkAsFiredByAlly()`, que el que dispara llama justo
despues de `Launch` si cambio de bando — una decision que se toma una vez al
salir el tiro y no se revisa mas, igual que cualquier flecha del jugador.

La segunda: la cuenta de "quien es enemigo AHORA" se mudo a un solo lugar,
`Targetable.IsHostileToPlayer`. Estaba escrita identica en tres archivos
distintos (`FindNearestHostile`, `CobraVenom`, y la que faltaba justamente en
`EnemyProjectile`). Dejo de ser una pregunta de una linea el dia que un mismo
`GoblinAI` pudo estar de los dos lados; cada copia de esa cuenta es una copia
que se puede quedar vieja, y esta se quedo vieja.

De paso, la explosion del Goblin de Fuego convertido tambien cambio de lado — y
con ella aparecio un detalle nuevo: podia prender fuego a una **Grieta**. Se le
puso el mismo filtro que ya usa la Flecha de Fuego (`StatusEffectTargets`), que
es el que decide que el fuego prolongado es algo que le pasa a un cuerpo y no a
un portal.

## 2. Los aliados ahora salen verdes en el minimapa

Un punto rojo que esta de tu lado es informacion equivocada, no informacion
faltante. El color se decide en cada refresco de la lista y no al nacer el
punto, porque un enemigo puede cambiar de bando a mitad de la ronda: eso es
justamente para lo que uno mira el minimapa.

El verde del aliado es mas apagado y mas azulado que el del jugador, y su punto
es mas chico (5 contra 7): el punto propio tiene que seguir siendo el unico que
se encuentra de un vistazo.

## 3. Los jefes ya no se convierten con la Flecha de Luz

Pedido explicito, y por analogia con las Grietas: a una Grieta la Luz nunca le
hizo nada, y un jefe de Grieta es la misma clase de cosa — **el objetivo de la
ronda, no una pieza del tablero.**

Dos razones concretas, mas alla de que un jefe con el triple de estadisticas
peleando de tu lado es saltear la pelea en vez de ganarla:

- **El jefe es el que suelta la llave de su Grieta al morir.** Convertirlo
  dejaria esa llave del otro lado de una puerta que no se abre nunca mas.
- **El reparto de los tres jefes entre las tres Grietas se baraja por partida**
  (ver `BossTierAssignment`), asi que la inmunidad no podia colgarse del Prefab.
  Se pregunta por `LastStandBossIdentity`, que es la marca que
  `SpawnLastStandDefender` le pone a cualquier cosa que nazca como jefe.

**Y aparece un cartelito.** Sin el, un tiro de Luz a un jefe no produce
absolutamente nada en pantalla: la Flecha de Luz es la unica del juego que no
hace dano, asi que no hay numero, ni destello, ni conversion. El jugador no
concluye "los jefes son inmunes", concluye "la flecha fallo", y la vuelve a
probar. Una regla que no se puede ver no es una regla.

## 4. Congelado = no ataca. Ni los jefes.

El reporte: los jefes siguen soltando sus ataques especiales mientras estan
congelados.

**La causa es de arquitectura, no de un chequeo olvidado.** El freno por hielo
vivia en `GoblinAI.Update`, y las habilidades de jefe son componentes APARTE
(`LastStandBoneBurst`, `GoblinChargeAttack`, `BossAreaSlam`,
`BossTeleportDodge`), cada uno con su propio `Update`. Nunca se enteraban.

Tres cambios, y el del medio es el que hacia falta primero:

1. **`GoblinAI.IsFrozen` ahora es publico**, para que se pueda preguntar de
   afuera. Es la mitad "mientras dura" de `IsAvailableForSpecialAttack`, que es
   la que se mira para ARRANCAR una habilidad: una habilidad ya en curso no
   puede usar esa otra, porque para entonces ella misma ya puso
   `movementSuppressed` en true y se veria frenada por su propia mano.

2. **El hielo corre aunque otro tenga el volante.** `GoblinAI.Update` salia
   temprano con `if (movementSuppressed) return;` ANTES de descontar el
   congelamiento. O sea que mientras una habilidad de jefe tomaba el control del
   movimiento —varios segundos— el hielo no avanzaba ni un frame: se quedaba
   clavado donde estaba, el tinte celeste dejaba de profundizarse, y el jefe
   **nunca llegaba a contar como congelado del todo**, asi que ningun chequeo
   nuevo lo habria frenado. Esa salida ahora va despues. El veneno y el fuego
   nunca dependieron de eso; el hielo tampoco deberia.

3. **Cada habilidad se corta, no solo se abstiene de arrancar.** La embestida se
   interrumpe a mitad y le devuelve el control a `GoblinAI` (antes se veia un
   jefe escarchado y aparentemente quieto atropellando igual). El golpe de area
   y el golpe de llegada del teleport no salen si lo congelan durante el aro de
   aviso — esa ventana de casi un segundo es exactamente cuando el jugador tira
   el hielo. La rafaga circular se apaga a mitad del circulo.

**Y el reloj se pausa, no solo el disparo.** En los cuatro casos el chequeo va
ANTES de descontar el cooldown. Si siguiera corriendo bajo el hielo, el jefe
soltaria la habilidad en el frame exacto en que se descongela y congelarlo no
habria evitado nada: solo lo habria pospuesto. Es el mismo criterio que ya tenia
el ataque normal (su `attackTimer` esta despues del freno por hielo).

## 5. La vida de los jefes: la cuenta que explica el reporte

El reporte era "siento que no les bajo nada, no baja su barra de hp". No era una
sensacion.

Con **"Last Stand Health Relative To Rift"** tildado, el multiplicador se
aplica sobre la vida del PORTAL, y los portales estan en miles. Las tres
Grietas de la escena daban esto:

| Grieta | Vida del portal | Multiplicador | Vida del jefe |
|---|---|---|---|
| A | 3.000 | x20 relativo | **60.000** |
| B | 5.000 | x5 relativo | **25.000** |
| C | 10.000 | x12 **no** relativo | **288** |

El jefe es el epilogo de la pelea, y tenia entre 5 y 20 veces la vida de la
pelea entera. Y como el reparto de jefes se baraja, cual de los tres te toca con
60.000 cambia por partida — de ahi que el reporte nombre al de fuego y al de
espada.

**Ahora hay un techo:** `lastStandHealthCapRelativeToRift`, un campo NUEVO a
proposito (los multiplicadores de arriba estan serializados en las tres Grietas
de `SampleScene.unity`, asi que bajarles el default en el codigo no haria nada —
mismo truco que `electricBoltsPerTick`). Se aplica como un minimo, nunca como un
reemplazo: solo puede bajar la vida de un jefe.

Con 0.6, el jefe queda en poco mas de la mitad del portal que lo solto: **1.800
y 3.000** en esas dos Grietas. Sigue siendo el enemigo mas duro del nivel, pero
se le ve bajar la barra.

**Queda una incoherencia a la vista, y es la Grieta C.** Su jefe sigue en 288
—ya estaba muy por debajo del techo, asi que el cambio no lo toca— contra un
portal de 10.000. Es el mismo problema de raiz al reves, y no se toco porque
arreglarlo es SUBIR dificultad, y eso no se pidio. Si hace falta, es un piso
(`Mathf.Max`) de una linea.

## 6. El numero de dano ahora dice cuanto le queda

Contra un enemigo de mucha vida, un "-12" solo no dice nada: la barrita arriba
de la cabeza se mueve tan poco por golpe que la sensacion es que no le estas
haciendo NADA — que es exactamente lo que decia el reporte. El numero que queda
convierte eso en algo medible.

Tres decisiones chicas:

- **Solo los enemigos.** `HitFeedback` lo tiene todo lo que tiene vida: cajas,
  cofres, estanterias, jaulas, Centros, el propio jugador. De un cajon no te
  importa cuanto le queda, te importa que se rompa.
- **En dos lineas, no al lado.** En una sola linea `-12 (340)` mide el triple de
  ancho que `-12`, y a ese tamano de letra son tres celdas de cartel tapando el
  campo de batalla con cada flechazo.
- **Entre parentesis.** Separan "lo que le saque" de "lo que le queda"; si no,
  son dos numeros pegados sin explicacion.


---

# Carteles chicos, monedas que flotan y un interruptor para la Sombra

## 1. Los carteles, cuando el juego no está pausado

El reporte era que los mensajes de alerta tapan el gameplay. La cuenta explica
por qué: **el Canvas de este juego trabaja a 800x600**, y el cartel compartido
mide 614 de ancho — el **77% de la pantalla** — con un titular de alerta a
tamaño 60, o sea un sexto del alto por renglón.

Eso está bien cuando el juego está detenido y el cartel ES la pantalla: la
presentación del nivel, el cartel de dificultad, un diálogo del gato. Pero el
mismo cartel sale también a mitad de una ronda, y ahí tapa justo lo que hay que
mirar.

**Ahora hay un tercer tamaño, y no es un tamaño "a ojo".** El encabezado de
`ScreenBannerFactory` dice que hay dos tamaños y ningún intermedio, y eso sigue
siendo cierto: el tercero no es una elección por cartel, es una **regla** que
depende de una sola cosa — si el juego corre o no. Al 60%, con el panel en 440
(55% de la pantalla en vez del 77%).

Dos decisiones que importan:

- **Se decide al MOSTRARLO, no al armarlo.** Un aviso de habilidad desbloqueada
  puede caer en los dos casos: la Tienda pausa, un cofre abierto a mitad de
  ronda no. Si el tamaño se resolviera una vez en el `Awake`, la mitad de los
  carteles saldría del tamaño equivocado.
- **La posición no cambia.** El pivote del panel es su borde de ARRIBA, así que
  un cartel más chico arranca a la misma altura y simplemente termina antes. La
  altura donde el jugador ya aprendió a buscar los avisos se mantiene.

Cómo se sabe si está pausado: `Time.timeScale`. Es el único interruptor que
comparten todas las pausas del juego (el menú, la Tienda, el game over, los
diálogos, la dificultad, la donación, la ventana de bug) — todas ponen 0 y lo
restauran. Preguntar por los paneles por nombre cubriría solo algunos, y cada
pantalla nueva habría que acordarse de agregarla.

El cartel de "AQUÍ NO" al colocar una reja nace chico de entrada: ese nunca
tiene un caso pausado.

## 2. Las monedas, por encima de la nieve y flotando

**Dos cosas, y la primera era un bug de verdad.** La nieve del piso se dibuja en
el orden 1 y las monedas venían en 1 también; los pickups de habilidad, en 0.
Con el mismo orden, quién tapa a quién lo decide Unity por su cuenta: durante
una tormenta el botín aparecía y desaparecía debajo de los parches de nieve.

Se arregló **para todo el botín de una vez** (`PickupBase.LootSortingOrder`), no
solo para las monedas: es una regla del juego —el botín se ve por encima del
piso y de lo que caiga sobre el piso— y no una decisión de cada prefab. Los
pickups de flecha y de llave ya estaban en 2 y nunca tuvieron el problema; esto
nada más lleva a los demás al mismo lugar, y un pickup nuevo nace bien sin que
nadie se acuerde del número.

**Y ahora flotan.** El truco es el mismo que usan la Grieta y el Centro de
Energía: la moneda sube y baja un poquito, y una sombra ovalada se queda
CLAVADA en el piso. La sombra quieta es la mitad que importa — si acompañara el
movimiento vertical delataría que las dos cosas son el mismo objeto y se leería
como un dibujo temblando, no como algo flotando. La sombra además se achica un
poco cuando la moneda está arriba.

Tres detalles que hacen que funcione:

- **El flote se saca antes de que corra la lógica de `PickupBase` y se vuelve a
  poner después.** El imán mueve la moneda en pasos relativos y mide la
  distancia al jugador; si el flote quedara sumado mientras eso corre, se iría
  acumulando cuadro a cuadro (la moneda saldría volando hacia arriba) y la
  distancia de recogida estaría siempre un poco mal. Así la base siempre ve la
  posición real en el piso y el flote es puramente visual.
- **Fase al azar por moneda.** Un cofre suelta seis de golpe, y seis monedas
  subiendo y bajando al unísono se ven como un solo objeto de seis pedazos.
- **La moneda subió a 3 y su sombra ocupa el 2.** La sombra tiene que quedar por
  encima de la nieve (si no, desaparece durante una tormenta, justo cuando el
  fondo blanco más la necesita) y por debajo de la moneda.

Muy poco flote a propósito: 0.05 de mundo, alrededor de un séptimo del ancho de
la moneda. Lo pedido era que se vea apenas despegada del piso, no volando.

## 3. El arco de apuntar es HUD

Venía en el orden 5 y el jugador está en 4. La Sombra (`ShadowCloneAbility`) se
pone en 4+1 = **5 cuando pasa por delante** — o sea que **empataba** con el
arco, y un empate de sorting order lo resuelve Unity por su cuenta. De ahí que
el arco saliera tapado sin motivo aparente.

Ahora va en 13: por encima de todo cuerpo (jugador 4, proyectiles 6, copa de
árbol 7, barras de vida 12) y por debajo de los meteoros (15), que son lo único
que sí debería pasarle por delante — ahí tapar la pantalla es el punto.

Se pone por código y no en la escena a propósito, así el valor viaja con el
motivo escrito al lado en vez de ser un número suelto en el Inspector.

## 4. La Sombra se enciende y se apaga (tecla X)

Es el primer **tipo** de habilidad así en el juego: las demás son pasivas (están
siempre) o de un uso con recarga. Esta se queda prendida hasta que el jugador
decida apagarla.

**Y no es un lujo.** La Sombra copia todo ataque hacia el lado contrario, y eso
a veces es justo lo que no querés: una Flecha de Luz disparada al revés
convierte a un enemigo que tenías de espaldas, los meteoros caen donde no mirás,
y la silueta encima tapa cosas. Una habilidad que no se puede apagar es una
habilidad que en algunas situaciones juega en contra sin que el jugador tenga
con qué responder.

- **X**, que estaba libre y queda al alcance de la mano izquierda sin soltar
  WASD (Q y E son rotar e interactuar, Espacio es Dash, F es Ventisca y Trepar,
  R reinicia, Escape cierra paneles).
- **Solo responde con el juego corriendo**, con el mismo `IsLivePlay` de los
  carteles: sin eso, la X apagaría la Sombra mientras lees un diálogo del gato o
  navegás la Tienda.
- **Su fila del HUD se atenúa**, no se esconde. Esconderla diría "perdiste la
  habilidad", y lo que pasó es que la apagaste. Se hace con un `CanvasGroup`
  para atenuar ícono, candado y puntitos de una sin que esta clase tenga que
  saber cómo está construida la fila por dentro.
- **El estado no se guarda con la partida**: al volver a entrar está prendida.
  Es la opción indulgente — lo contrario sería que alguien retome su partida y
  no entienda por qué su habilidad "no funciona".
- **Un cartel por pulsación**, que además es donde el jugador se entera de que
  la tecla existe: al apagarla por accidente, el cartel le dice cómo volver.

El resto salió gratis: `IsActive` ya preguntaba por `shadow.activeSelf`, así que
apagar el clon apaga automáticamente las copias de TODAS las habilidades sin
tocar ninguna de ellas.

**El Monopatín quedó en el plan (10.8)**, junto con lo que falta decidir para que
este tipo de habilidad sea un tipo de verdad. Depende del movimiento por
casillas (10.6): su gracia es ser la excepción a la grilla, y hoy no hay grilla.


---

# B5: los tres jefes del nivel salian 60.000 / 25.000 / 288

El techo de la sesion pasada bajo los dos jefes imposibles, pero dejo a la vista
el mismo problema al reves: **el jefe de la tercera Grieta se moria en dos
segundos.**

## De donde salia cada numero

| Grieta | Portal | Configuracion | Jefe |
|---|---|---|---|
| A | 3.000 | x20 **relativo al portal** | 60.000 |
| B | 5.000 | x5 **relativo al portal** | 25.000 |
| C | 10.000 | x12 **NO relativo** | 192 a 288 |

Dos Grietas tienen "Relative To Rift" tildado, asi que su multiplicador se
aplica sobre la vida del PORTAL, que esta en miles. La tercera no lo tiene, asi
que su x12 se aplica sobre la vida base del PREFAB del jefe — 16, 20 o 24. El
mismo campo, con el mismo nombre, significando dos cosas que difieren por un
factor de mil.

Resultado: el jefe de la Grieta A tenia **veinte veces** la vida de la pelea que
el jugador acababa de ganar, y el de la C, **el 3%** de la suya. Rompes el portal
mas duro del nivel y lo que sale a defenderlo no aguanta nada.

## Por que la banda es relativa a la GRIETA y no al jefe

Esto es lo que decide el arreglo. **El reparto de los tres jefes entre las tres
Grietas se baraja por partida** (ver `BossTierAssignment`), asi que el mismo
Goblin Espada podia salir con 60.000 de vida o con 288 segun donde cayera. El
numero no tenia nada que ver con el jefe.

Y esta bien que no lo tenga: lo que define cuanta vida merece el epilogo no es
quien sale, es **que tan dura fue la pelea que acaba de terminar** — o sea la
Grieta. Por eso el piso y el techo se miden contra ella.

Se nota en que ahora el resultado es independiente del prefab: las nueve
combinaciones posibles (3 Grietas x 3 jefes) dan **exactamente** el mismo numero
por Grieta.

## Los numeros

Piso 0.35, techo 0.6, los dos como fraccion de la vida del portal:

| Grieta | Portal | Antes | Ahora | Quien manda |
|---|---|---|---|---|
| A | 3.000 | 60.000 | **1.800** | el techo |
| B | 5.000 | 25.000 | **3.000** | el techo |
| C | 10.000 | 288 | **3.500** | el piso |

Los tres quedan ordenados igual que sus portales, que es lo que se esperaria de
entrada.

**Por que el piso es 35% y el techo 60%.** A la altura de la tercera Grieta el
jugador pega muchisimo mas que cuando abrio la primera, asi que la misma
fraccion de un portal mas grande se siente mas larga, no igual. 35% de 10.000 ya
es el jefe mas duro del nivel en numero absoluto.

## Dos detalles de implementacion

- **El piso nunca puede pasar al techo.** Si alguien deja los dos campos
  cruzados (piso 0.7, techo 0.6) manda el techo, en vez de salir un jefe con mas
  vida que el maximo que alguien escribio a proposito.
- **Los dos son campos NUEVOS**, igual que el techo de la sesion pasada: los
  multiplicadores viejos estan serializados en las tres Grietas de
  `SampleScene.unity`, asi que cambiarles el default en el codigo no haria nada.
  Uno nuevo no esta en la escena y entonces el default del codigo si manda.

## Lo que NO se toco

El **dano** de los jefes. La Grieta A tiene `lastStandDamageFlatBonus: 100`, o
sea que su jefe pega alrededor de 100 por golpe contra los 500 de vida maxima del
jugador: cinco golpes. Es durisimo pero es jugable, y nadie lo reporto. Queda
anotado aca por si en algun momento se siente mal, porque es el mismo sistema y
el mismo tipo de numero suelto.


---

# El gato no te deja caer (PLAN 10.2)

Si te caes por un hueco con un gato liberado suelto, **a mitad de la caida el
gato se mete debajo y te saca.**

## Las dos preguntas que el plan dejaba abiertas se contestan con una sola regla

El plan decia: *"¿Una sola vez por gato, o siempre? Siempre lo vuelve una red de
seguridad permanente y las caidas dejan de dar miedo"* y *"Que pasa con el gato
despues. Si no pasa nada, se siente gratis."*

Las dos se resuelven con lo mismo: **el rescate adelanta la despedida del gato.**

- **Cuesta la escolta entera.** Dura entre 30 y 180 segundos, asi que el jugador
  normalmente pierde la mayor parte de su powerup. El rescate se paga con lo que
  le quedaba al gato por darte — que es, literalmente, lo que significa gastarse
  en salvar a alguien.
- **"Una sola vez" sale gratis de eso.** El gato se va, asi que no hay segundo
  rescate que limitar: no hace falta ninguna regla extra.
- **Y las caidas siguen dando miedo**, que era el riesgo que el plan marcaba:
  tener red de seguridad cuesta tener un gato suelto, y tenerlo suelto es
  exactamente lo que acabas de perder. Para tener otra hay que romper otra jaula,
  y esas tienen muchisima vida a proposito.

**No rescata si ya estaba despidiendose** (cargando energia o reventando en
monedas). Ahi no le queda escolta que adelantar, asi que seria gratis — y un
rescate gratis es justo lo que no se queria.

## El momento es la idea

Al **75%** de la caida, como se pidio, y el numero importa. Mucho antes y el
hueco deja de dar miedo porque nunca llegas a caer; mucho despues y no hay
rescate, hay resurreccion. El enganche esta en `UpdateFalling` y no en
`StartFalling` justamente por eso: el jugador tiene que haber VISTO que se caia.

El gato se teletransporta a tus pies. El plan pedia "una velocidad imposible", y
a esta escala, con el estallido de su halo encima, un salto instantaneo se lee
como un borron — mientras que cualquier vuelo real llegaria tarde, que es lo
unico que no puede pasar.

## En lava tambien, y es una decision

La caida a la lava dura dos decimas (`lavaFallDuration`), asi que el 75% de eso
es casi instantaneo: no se ve ningun rescate dramatico. Se dejo igual.

La regla que el jugador aprende es **"el gato no te deja caer"**. Tener que
acordarse de que en lava si te deja seria una excepcion sin ningun motivo que el
pueda ver. En el pozo se lee como un rescate al borde; en la lava, como que te
agarro antes de tocarla.

## Deshacer la caida

`RecoverFromFall` desarma exactamente lo que armo `StartFalling`, y es casi lo
mismo que hace el reintento despues de morir (`HandleRetryConfirmed`). La
diferencia: aca hay que devolver tambien el collider y los tres componentes de
control, porque en el reintento el jugador reaparece de cero y de eso se encarga
`PlayerDeathHandler` — pero aca nunca llego a morir, asi que nadie mas va a venir
a prenderle nada.

Dos detalles que si se olvidan rompen la escena:

- **Sacarlo del hueco.** La caida lo dejo en el centro del agujero, asi que sin
  moverlo se cae de nuevo en el acto. Se reusa el mismo rescate a la celda
  caminable mas cercana que ya usaba el reintento.
- **Reiniciar el cronometro de gracia** (`holeTimer`). Si no, vuelve al piso con
  el reloj del hueco casi cumplido y el primer paso en falso lo mata sin darle
  los 0.15s de siempre.

## Por que esto no es solo un salvavidas

Hasta hoy, liberar al gato era una ventaja medible y nada mas: mejores numeros
por un rato. Ahora el gato que soltaste te saca de la muerte, y eso le da a la
decision de romper esa jaula un peso que ninguna estadistica le iba a dar.


---

# Modo cuadricula: rieles para todos, y la casilla no es exclusiva

La combinacion que se eligio sobre el analisis de PLAN 10.6: **rieles para
jugador y enemigos, varios cuerpos por casilla, y melee a 1.5.**

## Se elige al empezar la partida

`GridMovementPrompt` sale justo despues del cartel de dificultad, clonado de el
en estilo y en mecanica. Dos modos: **Libre** (recomendado) y **Cuadricula**.

La eleccion es de la PARTIDA, igual que la dificultad: sobrevive a la tecla R,
viaja en el guardado y se borra con "Empezar de Nuevo". Un guardado viejo (donde
el campo no existia) vuelve en Libre y pregunta una vez, que es exactamente lo
que corresponde.

**Libre es el punto cero.** Todo el codigo nuevo esta detras de
`GridMovementMode.OnRails`, asi que en Libre el juego se comporta identico a
antes.

## El encadenado de los dos carteles tenia una trampa

Encadenar el segundo cartel desde el `Choose` del primero parecia trivial y
tenia un bug fino: el `OnDestroy` del cartel de dificultad corre al FINAL del
cuadro, veia `Time.timeScale` en 0 —puesto por el cartel nuevo— y lo
"restauraba" a 1. O sea que el cartel de movimiento aparecia **despausado**, con
los enemigos caminando detras mientras el jugador lee.

Se arreglo con un `timeScaleRestored`: el que ya devolvio el tiempo a mano no lo
vuelve a tocar al destruirse.

## Lo barato salio de que el juego YA era una grilla

La version vieja de PLAN 10.6 decia que esto era "reescribir `GoblinAI` entero".
Era falso:

- La celda mide exactamente **1 unidad de mundo**.
- **El A* ya devolvia CENTROS DE CELDA como waypoints.** Los enemigos ya
  caminaban de centro a centro.
- El A* **ya es de 8 direcciones y ya prohibe cortar esquinas** (exige las dos
  ortogonales libres para cruzar en diagonal). Esa regla, que un juego de grilla
  necesita si o si, ya estaba escrita — y `GridRails` la reusa para el jugador,
  para que no pueda colarse por un vertice por donde ningun enemigo lo seguiria.

Resultado: **el lado de los enemigos fueron dos cambios en una sola funcion** —
no mezclar la separacion, y apagar el zigzag de la Rata.

## El jugador: la regla que define el feeling

**Nunca frena.** Si suelta las teclas a mitad de casilla, el cuerpo sigue a
velocidad plena hasta el centro; si llega con una tecla apretada, arranca la
casilla siguiente en el mismo cuadro, sin pausa. Si en vez de eso desacelerara al
llegar, apareceria el "paso, pausa, paso" que se descarto explicitamente.

Y "llegue" es **"este cuadro me pasaria de largo"**, no un epsilon fijo: a
velocidad plena el cuerpo avanza 0.1 celdas por cuadro de fisica, asi que con un
epsilon mas chico que eso nunca se daria por llegado y oscilaria alrededor del
centro para siempre.

Dos concesiones para que no se sienta pegajoso, las dos a mitad de paso:

- **Marcha atras inmediata.** Si se pide la direccion contraria, el destino pasa
  a ser la celda de origen sin esperar a terminar la actual. Sin esto,
  arrepentirse cuesta medio paso mas, que es justo la clase de demora que se lee
  como controles pesados.
- **Diagonal que no entra, se parte.** Arriba+derecha contra una pared a la
  derecha sigue avanzando hacia arriba, en vez de dejar al jugador clavado
  apretando dos teclas.

## Lo que NO hubo que reescribir, y por que

Empujones, avalancha, vortice, Dash, embestida y teleport del jefe, la daga sobre
el Centro: **ninguno sabe nada de la grilla.** La regla es *"cuando nada te esta
empujando, estas en la grilla"*: el empujon mueve libre y, al terminar, el paso
siguiente encuentra al jugador descolocado y lo lleva al centro de la celda mas
cercana — con la misma caminata de siempre, asi que se ve como un ultimo tramo y
no como un salto.

**El detalle que si hacia falta y es facil de olvidar:** el destino de un paso es
"la celda de al lado de DONDE ESTABA el jugador". Si en el medio lo empuja algo,
muere y reaparece, o lo mueve una secuencia de camara, ese destino queda
apuntando a una celda que puede estar lejos o del otro lado de una pared — y al
recuperar el control el jugador se iria caminando solo hasta donde estaba antes.
Por eso el paso se descarta en los tres caminos que mueven el cuerpo por su
cuenta, al apagar y prender el componente, y al entrar en una pared con Trepar
Paredes (que ademas apaga el modo entero: ahi el jugador esta DENTRO de celdas no
caminables y cualquier chequeo de grilla lo dejaria clavado).

## La nieve si se tradujo

Resbalar es inercia, o sea continuo por definicion. Sobre rieles se convirtio en
**"te pasas de largo"**: si sueltas las teclas sobre nieve, te vas una casilla mas
en la direccion que traias, y seguis asi hasta salir de la nieve o chocar. Con
input, mandas vos.

Sin esto la Tormenta de Nieve de las Grietas —un ataque entero del juego—
simplemente no existiria en modo cuadricula. Y se conserva lo que importa: que
resbalar te pueda meter en un pozo.

## El alcance de 1.5, y una advertencia que da vuelta el analisis

Con los cuerpos en centros de celda, un vecino recto queda a 1.0 y un vecino
DIAGONAL a 1.414. El alcance del Goblin es exactamente 1.0, asi que sin tocarlo
solo podrian pegarte los 4 vecinos rectos. 1.5 incluye las diagonales.

**Pero el analisis de PLAN 10.6 decia que la grilla bajaba la presion de ~10
atacantes a 4, y eso valia para la version con ocupacion exclusiva — que NO se
hizo.** Con casillas compartidas y alcance 1.5 el resultado se da vuelta: 1.5 es
MAS que el 1.0 de antes, y nada limita cuantos cuerpos se apilan alrededor del
jugador.

Asi que **el modo cuadricula puede sentirse mas pesado, no mas facil.** Es lo
primero a mirar jugando, y la perilla es
`GridMovementMode.MeleeAttackRangeOnRails`.

Los enemigos a DISTANCIA no se tocaron: el Vampiro ya tiene 5.5 y retrocede, asi
que la grilla no le cambia nada.

## Dos cosas que se van a ver y son esperadas

- **Los enemigos apilados.** Sin la fuerza de separacion no hay nada que los
  reparta, y varios cuerpos en la misma casilla se superponen. Es lo que se pidio
  (sin ocupacion exclusiva), pero es lo primero que se nota en pantalla.
- **Los jefes desbordando su casilla.** Miden hasta 1.28 de diametro contra una
  celda de 1.0. No rompe nada justamente porque la casilla no es exclusiva, pero
  un jefe nunca va a verse "parado en una baldosa".

## Lo que quedo pendiente

**La Rata.** Todo su diseño es "no se la puede predecir": zigzag continuo, cortes
de fase al azar, escapes laterales. Recortado a los ejes se vuelve un vaiven de
una casilla, MAS legible y mas facil de acertar que ir derecho — o sea lo
contrario de lo que busca. El zigzag esta **apagado** en modo cuadricula y el
acelerón se queda. Hay que rediseñarla: lo imprevisible tendria que salir de otra
parte, por ejemplo cambios de rumbo decididos en los centros de celda, que es
donde la grilla si permite sorprender.


---

# Los enemigos vuelven a estorbarse, y pantalla completa

## El apilamiento en modo cuadricula

Reporte: tres goblins iguales caminando pegados, "antes caminaban todos separados
y chocando entre si, que era un poco la gracia".

**El error fue mio y fue de razonamiento, no de codigo.** Al poner los rieles
saque la fuerza de separacion en modo cuadricula, argumentando que empuja en
cualquier angulo y que eso es exactamente lo que saca a un enemigo de la linea.
Cerraba. Pero tres goblins persiguiendo al jugador reciben el MISMO camino del
A*, asi que sin nada que los aparte convergen sobre la misma fila de celdas. Y la
fuerza de sus colliders no alcanza para despegarlos, porque la velocidad del riel
los vuelve a meter cada cuadro.

Lo que no vi: **que se estorben no es un efecto secundario del movimiento libre,
es parte de como se lee una turba.** Un grupo que se empuja y se traba se ve como
muchos; uno que camina en fila india se ve como uno solo.

**El arreglo son dos lineas.** La separacion vuelve a correr siempre, y sobre
rieles su resultado se redondea a las ocho direcciones de la grilla con
`GridRails.SnapDirection`:

    Vector2 moveDir = ApplySeparation(toWaypoint.normalized);
    if (onRails) moveDir = GridRails.SnapDirection(moveDir);

A 45 grados y NO al eje dominante (que es lo que hace `RailDirection`, la otra
funcion): con el eje dominante solo podrian apartarse en cruz y se traban mucho
mas. Redondeando al multiplo de 45 se esquivan tambien en diagonal.

Sigue sin haber ocupacion exclusiva: la separacion es una fuerza blanda, asi que
cuando el lugar escasea igual comparten casilla, que es lo que se habia pedido.

## El boton de pantalla completa

Arriba a la derecha, debajo del cronometro del nivel (se acomoda solo buscandolo,
igual que `TowerProgressHud` con el minimapa). Tambien responde a **F11**, y la
eleccion se guarda en `PlayerPrefs` — es una preferencia de la MAQUINA, no de la
partida, asi que sobrevive a empezar de nuevo. `ScreenSetup` la respeta al
arrancar; sin eso el juego le sacaria la pantalla completa en cada inicio y el
boton se sentiria roto.

### Mantener el aspecto no es estetica, aca es el encuadre

El nivel se genera y la camara se acota a sus bordes (`CameraFollow.SetBounds`), y
cuanto mundo entra depende de la relacion de aspecto: a pantalla completa en un
monitor mas ancho que 16:9 entra mas mundo a lo ancho del que el nivel esta
pensado para mostrar. Es literalmente lo que `ScreenSetup` ya describia como
"parece que no genera el mapa, o que lo genera en otra parte".

**Como se mantiene:** se le recorta el viewport a la camara (`Camera.rect`) hasta
dejarlo en 16:9, y lo que queda afuera son barras negras. La parte linda de
hacerlo asi: `Camera.aspect` pasa a ser el del viewport recortado, **asi que
`CameraFollow` se corrige solo** — calcula sus limites con `cam.aspect` y no hubo
que tocarle una linea.

**En un monitor 16:9 no hay ninguna barra.** El juego trabaja a 1280x720, asi que
en la enorme mayoria de las pantallas el recorte es la pantalla entera y lo unico
que cambia es que se gana resolucion. Las barras aparecen solo en
ultrapanoramicos o 16:10.

### Dos detalles que no son obvios

- **Hace falta una segunda camara.** Lo que queda fuera del viewport de una camara
  NO se limpia: sin alguien que pinte el fondo, las barras muestran basura de
  framebuffer (el ultimo cuadro arrastrado). Se resuelve con una camara detras,
  con `cullingMask = 0`, que no dibuja nada y solo limpia a negro.
- **`FullScreenWindow` y no `ExclusiveFullScreen`.** Con exclusiva, quien decide
  que hacer cuando la resolucion no coincide con la del monitor es el driver de
  video: algunos estiran y otros ponen barras, y la decision deja de ser nuestra.
  Con ventana sin bordes a resolucion nativa, el recorte del viewport es lo unico
  que decide.

### Una consecuencia a proposito

**El recorte se aplica tambien en el Editor.** Si la vista de Game esta en "Free
Aspect", van a aparecer barras donde antes no habia. No es un bug: es que lo que
se prueba pase a ser lo que se juega. Con esto el encuadre del Editor y el del
build son el mismo.

## Y lo de quitar el modo libre quedo sin hacer

Se pidio y se desdijo antes de aplicarlo. El codigo estaba escrito pero no
ejecutado, asi que la eleccion de modo sigue entera: el cartel al empezar partida,
el guardado y el reinicio por "Empezar de Nuevo".


---

# El jugador trabado en una esquina (modo cuadricula)

Reporte: el personaje aparecio moviendose durante la primera animacion de camara,
quedo pegado a una esquina, y al terminar la animacion no se podia mover —
**pero si disparar.**

## Ese "pero si disparar" es el diagnostico entero

Disparar vive en `PlayerAttack` y moverse en `PlayerController`: que uno funcione
y el otro no dice que el problema no es el input ni una pausa, es el movimiento.
Y en modo cuadricula el movimiento es codigo mio de esta semana.

## La causa: el paso de cuadricula no tenia tiempo limite

El nucleo del movimiento sobre rieles es "voy hacia el centro de la celda de al
lado, y cuando llego decido el siguiente paso". El tramo de "todavia no llegue"
era este:

    if (delta.magnitude > reach) return delta.normalized * moveSpeed;

**Si el cuerpo no puede LLEGAR a ese centro, esa linea se cumple todos los
cuadros para siempre** — y como devuelve antes de leer el input, el jugador queda
empujando contra lo que sea que lo frena, sin ninguna forma de salir. No hay
error en consola porque nada falla: el codigo hace exactamente lo que dice.

Como se llega a un destino inalcanzable: la animacion de camara mueve al jugador
mientras hay un paso en vuelo, o lo deposita medio metido en una pared, o un
collider se interpone. Yo ya habia cubierto "algo movio el cuerpo" (el paso se
descarta con el dash, el empujon y el arrastre), pero no habia cubierto **"el
paso no se puede completar"**, que es otra cosa.

## Dos arreglos

**1. Tiempo limite por paso.** Se calcula al arrancar cada uno, a partir de lo
que mide y de la velocidad del jugador, por tres: un paso de una celda a
velocidad 5 tarda 0.2s y tiene 0.6s de margen, asi que el juego normal no lo roza
nunca. Al vencerse, se rinde y saca al jugador a la celda pisable mas cercana —
el mismo rescate que ya usan `GoblinAI` (para un goblin que el Vortice dejo fuera
del piso) y `HoleFallHazard` (para no reaparecer dentro del mismo pozo).

**2. El re-centrado ya no apunta a una pared.** Cuando el jugador queda
descolocado, el movimiento lo lleva de vuelta al centro de su celda. Faltaba
preguntar si esa celda se puede pisar: si quedo medio metido en una pared, su
celda ES la pared, y esto lo mandaba a caminar hacia adentro de la piedra.
Sumado a la falta de tiempo limite, quedaba trabado sin salida.

El rescate del punto 2 **espera 0.6s**, y esa espera no es opcional: meterse
dentro de una pared es una MECANICA de este juego (Trepar Paredes, PLAN 8.3) y
`WallWalkState` tarda 0.35s en confirmarla. Rescatar al instante le arrancaria la
pared al jugador justo cuando acaba de entrar, y esa habilidad dejaria de
existir. Esperando mas que ese confirmado, el caso legitimo se resuelve solo:
para cuando el timer llega, `WallWalkState.IsActive` ya es true y la rama de
cuadricula ni corre.

Y el input se lee ANTES de cualquier rescate, asi que estar en una celda imposible
con una direccion libre al lado se resuelve caminando, no teletransportandose. El
rescate es el ultimo recurso, no la primera respuesta.

## Lo que esto deja claro del modo cuadricula

Los dos bugs son de la misma familia: **un paso discreto puede fallar, y el
movimiento libre no tenia esa categoria de error.** Antes, "no puedo avanzar"
significaba que la velocidad se aplicaba y la fisica la frenaba — nunca que el
jugador perdiera el control. Con pasos hay un estado en curso, y todo estado en
curso necesita saber rendirse.


---

# Cinco de una tanda de prueba

## 1. El bucle de muerte al caer por un hueco

Reporte: caes por el borde de abajo de un hueco grande, reapareces en el piso de
abajo, el personaje camina solo hacia arriba y se vuelve a caer. En cada
respawn.

**La causa es donde reaparecia.** El reintento dejaba al jugador en el PUNTO DE
IMPACTO —que `HoleFall` calcula hasta tres celdas mas abajo de por donde entro— y
de ahi lo sacaba buscando la celda caminable mas cercana. Con un hueco grande esa
celda puede quedar justo del otro lado del borde por el que se acababa de caer:
reaparecia pegado al pozo y volvia a caer.

**Ahora reaparece donde estaba parado antes de caer.** `HoleFallHazard` anota la
ultima posicion en la que el jugador estuvo sobre piso de verdad (no hueco, y
celda caminable) y el reintento lo devuelve ahi. Esa posicion no puede estar mal
por definicion: es un lugar donde el jugador YA estaba parado sin caerse.

La busqueda de celda caminable se queda como red de seguridad, para quien muera
en el primer segundo de la partida sin haber pisado nada todavia.

## 2. El "(hp)" en cada golpe se fue

Se saco de todos lados, a pedido. La necesidad que lo habia originado era real
pero era de los JEFES, no de todos los enemigos: son los unicos con tanta vida
que la barrita arriba de la cabeza no alcanza a moverse de un golpe.

**En los jefes se resolvio como en las Grietas:** el numero de vida flotante
(`HealthNumberDisplay`) con disparador `Proximity`, asi aparece tambien cuando te
le acercas sin haberlo tocado todavia. Y como un jefe te persigue, en la practica
esta a la vista toda la pelea.

Un solo numero, en un solo lugar, y solo donde hacia falta — en vez de dos numeros
por cada golpe a cada bicho del mapa.

## 3. La daga no alcanzaba la caja que tenia al lado

Era un bug de una linea y venia de lejos:

    Vector2 target = hit.transform.position;

**El CENTRO del objeto.** Una Caja pegada al jugador, con medio cuerpo bien
adentro del arco dibujado, no recibia el golpe porque su centro quedaba unos
centimetros fuera del alcance. El arco se veia tapando la caja y la caja no se
rompia — exactamente el reporte.

Ahora se usa `hit.ClosestPoint(origen)`: el punto mas cercano del collider. "Esta
en los alrededores" pasa a significar lo que parece. Y se calcula **por origen**,
porque el punto mas cercano al jugador no es el mismo que el mas cercano a la
Sombra parada atras suyo.

## 4. La jaula del gato, electrificada

Es lore antes que adorno. El gato suelto es el bonus mas fuerte del juego —te
presta poderes, contesta los ataques de las Grietas con rayos, te saca de un
pozo— y un bicho que puede hacer todo eso **no se queda adentro de unos barrotes
porque si**. La pregunta "¿y por que no se escapa?" se la hace cualquiera que
mire la escena dos segundos; los chispazos la contestan sin una linea de dialogo.

Y de paso arregla algo que faltaba: la jaula tiene MUCHA vida a proposito, pero
nada en el dibujo lo decia. Una jaula que crepita se lee como algo serio antes del
primer flechazo.

**Dos ritmos distintos, y es lo que lo hace leer como electricidad y no como una
fogata:** chispas rapidas y constantes sobre el BORDE de la jaula (dicen "esto
esta encendido") y, cada tanto, un arco quebrado que la cruza (dice "esto te
electrocuta"). Un solo ritmo se vuelve un patron y deja de mirarse a los diez
segundos.

Las chispas nacen en el contorno y no en el centro: la corriente corre por los
barrotes, y chispas saliendo del medio se verian como si el que chispea fuera el
gato. Reusa las mismas dos herramientas que la cerca electrica de las Grietas, asi
que jaula y portal crepitan con el mismo idioma.

## 5. Solo los huecos CON ESCALERA devuelven al enemigo

Antes ningun hueco comun mataba: el enemigo caia y volvia a los dos segundos.
Esa regla existia por miedo a que empujar al vacio fuera un boton de "ganar"
gratis, porque los mapas estan llenos de bordes. **Pero el precio era que el mapa
MENTIA:** un agujero pelado devolvia al enemigo intacto, igual que una escalera.

Ahora:

- **Hueco con escalera** → vuelve a subir con la vida que le quedaba, trepando.
  Tiene sentido: esos huecos ya son por donde suben los refuerzos, asi que ahi
  abajo hay un camino de vuelta.
- **Lava** → muere, y el botin se quema con el (como siempre).
- **Cualquier otro hueco** → muere igual, y sin soltar nada.

**La escalera resuelve las dos cosas a la vez.** El empujon sigue sin ser gratis
—se pierde el botin, el mismo trato que ya tenia la lava— y ademas ahora hay que
ELEGIR el borde: tirar un goblin por la escalera te da dos segundos, tirarlo por
el agujero de al lado te lo saca de encima para siempre. El mapa pasa a tener
bordes mejores y bordes peores, que es informacion que el jugador puede leer y
usar.

Se mide contra las escaleras REGISTRADAS (`LadderSpawns`, las mismas por las que
suben los refuerzos) y no contra el tile dibujado: la escalera es un dibujo
adentro del hueco, asi que preguntarle al tilemap diria "hay un hueco", no "hay
una escalera".

### Un comentario mio que era mentira, y por que importa

Al escribir esto puse que se reusaba `BurnInLava` entera porque "el color del
estallido lo decide `HoleFall.SpawnImpact` segun el tipo de hueco". **Era falso**:
esa rutina tenia fijos el chapoteo naranja Y el texto "Caido a la lava". Un goblin
cayendo por un agujero pelado habria salpicado lava.

Se encontro verificando el comentario en vez de confiar en el. Ahora el final
mortal esta parametrizado (`SinkAndDie(impact, intoLava)`): mismo hundirse y
mismo morir sin loot, pero con el polvo violeta del vacio y muriendo "al vacio"
cuando no hay lava.


---

# Los enemigos pegaban desde media casilla de aire

Reporte: en modo cuadricula los enemigos golpean desde donde el jugador ni
siquiera llega con la daga — "casi 75% de un recuadro del piso de distancia".

## El numero era mio y el error era mas fino que el numero

Dos tandas atras se pidio alcance **1.5** para el cuerpo a cuerpo en modo
cuadricula, y tenia una razon geometrica buena: con los cuerpos en centros de
celda, un vecino recto queda a 1.0 y un vecino **diagonal a 1.414**, asi que con
el alcance de 1.0 del Goblin solo podrian pegarte los 4 vecinos rectos.

Lo que no vi: **1.5 alcanza la diagonal, pero se aplica en TODAS las direcciones
por igual.** En linea recta, 1.5 es la casilla de al lado mas media casilla de
aire.

Y se nota a simple vista. Midiendo los cuerpos de verdad —el jugador ocupa 0.77
de celda y un goblin 0.64— el hueco VISIBLE entre los dos sprites queda:

| Distancia centro a centro | Hueco visible |
|---|---|
| 1.5 (el intento anterior) | **0.79 de celda** |
| 1.05 (ahora, en linea recta) | 0.34 |
| 1.41 (en diagonal, la diagonal real de una casilla) | 0.71 |

El 0.79 coincide exactamente con el "casi 75% de un recuadro" del reporte, asi que
no hubo que adivinar cual era la causa.

## La regla correcta no es un radio

Es **"la casilla de al lado"**, o sea la distancia de Chebyshev: el mayor de los
dos ejes, no la linea recta.

- vecino recto (1.0, 0) → 1.0, entra
- vecino diagonal (1.0, 1.0) → 1.0, entra
- media casilla de aire (1.5, 0) → 1.5, **no entra**

Las ocho casillas de alrededor siguen en alcance —mantener la presion de la turba
era todo el punto del cambio original— pero ni un centimetro mas.

## Dos detalles de implementacion

**La holgura es chica a proposito (1.05, casi la casilla exacta).** La tentacion
es dejarla grande para que un enemigo empujado fuera del centro igual pueda
atacar, pero no hace falta: si no alcanza, **sigue caminando y alcanza un
instante despues**. Lo unico que tiene que cubrir es el redondeo. Y de mas cuesta
caro, porque es exactamente el bug que se esta arreglando.

**El radio no desaparecio, cambio de trabajo.** El vigilante de atascos
(`EnemyStuckWatchdog`) y los gizmos del Editor necesitan un numero y no una caja,
asi que quedo `EffectiveAttackRadius` para ellos — la diagonal de una casilla.
Pero **ya no decide ningun ataque**: eso ahora lo decide
`IsWithinAttackRange`, que compara por eje.

## Y el jugador vuelve a tener ventaja de alcance

Es la mitad del reporte que importaba de verdad: *"a esa distancia no puedo
golpearlos"*. La daga del jugador llega a 1.7 en un cono de 55 grados. Contra
enemigos a 1.5 la ventaja era de 0.2 y en la practica inexistente, porque el cono
tiene que estar apuntando. Contra enemigos a 1.05 (recto) o 1.41 (diagonal), la
daga alcanza con margen en las ocho direcciones.


---

# El hueco de bajada al final del pasillo de salida

Ahora el pase al piso siguiente es **tirarse por un hueco de 1 x 3** al fondo del
pasillo, en vez de pisar un trigger invisible.

## La secuencia queda contada por el propio pasillo

El orden sale del lugar de cada cosa, sin ninguna maquinaria extra:

1. **La puerta**, en la boca del pasillo (celda 2).
2. **El Centro de Energia dormido**, tres celdas adentro — ahi se decide si se
   despierta.
3. **El hueco**, en las tres ultimas celdas.

Con pasillos de 12 a 20 celdas, entre el Centro y el hueco siempre quedan varias
celdas de camino, asi que nadie se cae antes de poder decidir. Y hay un chequeo
explicito que no talla el hueco si el pasillo fuera tan corto que los dos
quedarian encimados.

El ancho no se eligio: **es el del pasillo, que mide una celda.**

## Va liso, sin escalera

Mismo criterio que el hueco del tutorial (`CarveTutorialExitHole`, que ya lo
explicaba): la escalera significa "por aqui suben refuerzos" y las vigas cruzadas
se leen como "tapado". Este hueco significa "por aqui se baja", y nada mas.

Y desde el cambio de la tanda anterior hay una segunda razon, mas concreta: un
hueco CON escalera deja que un enemigo caido vuelva a subir. La bajada del jugador
no puede ser tambien la escalera de vuelta de las hordas.

## La ceja se decide por celda, y eso resuelve las dos orientaciones

Los huecos de este tileset se dibujan con una ceja de ladrillo arriba (la pared
del fondo del pozo vista desde arriba) e interior oscuro abajo. Pero el pasillo
puede correr en cualquiera de las cuatro direcciones, asi que una regla fija no
sirve. La regla es: **ceja solo si en la celda de arriba se puede estar parado.**

- **Pasillo vertical:** la celda de mas arriba tiene piso encima → ceja de
  ladrillo, y las otras dos interior oscuro. El pozo se ve hondo.
- **Pasillo horizontal:** las tres tienen pared arriba y abajo (el pasillo mide
  una celda de ancho) → las tres van de interior. El oscuro enmarcado por las dos
  paredes ya se lee como pozo, y una ceja ahi se veria como un escalon de ladrillo
  en medio del piso.

## Caer por este hueco se dibuja distinto

No alcanza con que no mate: tambien tiene que **verse** que el jugador se tiro a
proposito. La caida de siempre gira cada vez mas rapido y se bambolea, porque
cuenta que perdio el control. Esta baja derecha, sin giro y sin bamboleo. El
achique si se queda — es lo que cuenta la profundidad, y bajar hondo pasa en los
dos casos.

## Dos cosas que podrian haber salido mal

**El codo del pasillo.** Lo natural para caminar hacia atras desde el fondo es
sacar la direccion comparando la puerta con el fondo — y esta MAL: el pasillo
puede DOBLAR, y con un codo hay desplazamiento en los dos ejes, asi que esa cuenta
da una diagonal. Caminar en diagonal desde el fondo de un pasillo de una celda de
ancho mete en la pared a la primera. Se arreglo guardando la direccion del ULTIMO
tramo (`exitCorridorStep`) al tallar el pasillo, mas un chequeo de piso celda por
celda como red de seguridad.

**Quedarse sin salida.** Si el hueco no se puede tallar (sin tilemap de huecos,
pasillo demasiado corto, o el codo justo ahi), **vuelve el trigger invisible de
siempre**. Un nivel sin forma de pasar seria mucho peor que un nivel con una
salida menos vistosa.


---

# La daga no alcanzaba en diagonal, y el numero que lo explicaba estaba en la escena

Reporte: en modo cuadricula los enemigos pegan perfecto y la daga no llega —
"parece que en vertical ya se arreglo pero en horizontal sigo sintiendo mucha
distancia".

## El numero que yo no habia mirado

Todas mis cuentas de las tandas anteriores usaban `attackRange = 1.7`, el valor
que dice el codigo. **La escena lo pisa a 1.1.** Con el valor real, las cuentas se
dan vuelta:

| | Alcance | Angulo |
|---|---|---|
| Enemigo en modo cuadricula | hasta **1.48** (la esquina de su caja de Chebyshev) | cualquiera |
| Daga del jugador | 1.1 + 0.32 del cuerpo del goblin = **~1.42** | **solo +-27.5 grados** del mouse |

O sea que un enemigo en diagonal estaba fuera **por las dos cosas a la vez**: mas
lejos de lo que la daga llega, y fuera del cono. Eso explica exactamente el
sintoma reportado: en cruz la distancia alcanza, y apenas el enemigo se corre a la
diagonal deja de alcanzar.

## La asimetria de fondo: una caja contra un cono

El enemigo ataca desde un CUADRADO (distancia de Chebyshev, las ocho casillas de
alrededor). El jugador ataca en un CONO angosto. En las esquinas de ese cuadrado
el enemigo pega y el cono no llega — ni en distancia ni en angulo.

**La regla pasa a ser "si me puede pegar, le puedo pegar".** En modo cuadricula la
daga tiene dos minimos:

- **Alcance**: exactamente el del enemigo (la diagonal de su caja). Y sale de la
  MISMA constante, no es un numero suelto: si alguien ajusta el alcance de ellos,
  el del jugador lo sigue solo y la simetria no se puede romper por descuido.
- **Apertura**: 100 grados. Apuntando en cruz, la casilla diagonal esta a 45, asi
  que hacen falta +-45 para cubrir las ocho vecinas; los 100 son esos 90 mas
  holgura.

Los dos son MINIMOS: las mejoras compradas de "Alcance de Daga" siguen sumando
encima, y en modo libre no cambia absolutamente nada.

**Y el arco dibujado usa los valores efectivos.** Si no, volveria el bug de
siempre —el jugador ve el arco tapando al enemigo y el golpe no entra— que es
justo la forma en que este problema se reporto las dos veces.

## Por que un cono de 100 grados no es demasiado

En modo cuadricula el jugador puede tener hasta ocho enemigos pegados: no hay
ocupacion exclusiva. Una daga que solo contesta a uno por vez es la mitad de un
arma. El juego ya habla este idioma — la mejora de la Daga Automatica llega a 360
grados en su nivel 5.


---

# El orden en Z de los cuerpos, y la escalera del hueco de salida

## 1. Quien esta mas abajo se dibuja adelante

Reporte: un enemigo que esta mas lejos (mas arriba en pantalla) se dibujaba
ENCIMA del que esta mas cerca.

**La causa:** todos los enemigos que caminan comparten el mismo `sortingOrder`
(4, igual que el jugador), y dos sprites con el mismo orden los desempata Unity
por su cuenta — por distancia en el eje Z, que en un juego 2D donde todo esta en
z=0 es practicamente al azar.

**La solucion NO fue tocar los ordenes.** La tentacion es derivar el
`sortingOrder` de la altura, pero la tabla de capas de este proyecto esta bien
repartida y apretada: piso 0, objetos 1, arte de piso 2, los que se arrastran 3,
el jugador y los que caminan 4, grietas 5, proyectiles 6, copa de arbol 7. Meter
variacion por altura adentro de esa tabla haria que un enemigo se dibujara encima
de un proyectil o debajo del arte del piso.

Lo que se cambio es **como se desempata dentro de un mismo orden**: la camara pasa
a `TransparencySortMode.CustomAxis` con el eje Y, asi que Unity ordena los
sprites del mismo `sortingOrder` por su altura — dibujando primero (o sea mas
atras) a los que tienen la Y mas alta.

**La tabla de capas queda intacta y el desempate pasa a tener sentido.** Arregla
de una sola vez enemigo contra enemigo, enemigo contra jugador y cualquier cuerpo
futuro que comparta capa.

Va por codigo en `CameraFollow` y no en Project Settings a proposito: ahi el
motivo queda escrito al lado del valor, y en el .asset de Graphics serian dos
numeros sin ninguna explicacion.

## 2. La escalera del hueco de salida

El hueco de bajada era un rectangulo negro y nada mas — y un rectangulo negro
dice **"aca te caes"**, no **"aca se baja"**. Son dos mensajes distintos y el
juego necesita el segundo: esa es la salida del piso, no una forma de morir.

### Como estan dibujados los escalones

Tres cosas, y las tres hacen falta a esta escala:

- **Cada escalon son DOS franjas, no una.** Arriba la huella (donde se pisa),
  clara; abajo la contrahuella, oscura. Un escalon de un solo tono es una raya;
  lo que lo convierte en escalon es el par claro/oscuro, porque es lo que hace el
  ojo con una escalera real: ve la cara iluminada y la sombra debajo.
- **El borde de la huella va mas claro todavia**, un pixel de canto. Sin eso,
  tres escalones seguidos se leen como un degrade en vez de como tres cosas.
- **Cada celda del hueco va mas oscura que la anterior.** Es lo que cuenta que la
  escalera se mete hacia abajo: a esta escala no hay perspectiva que valga, asi
  que la profundidad la tiene que dar la luz. No baja hasta negro — si el ultimo
  escalon se apagara del todo, la escalera terminaria en el mismo rectangulo
  negro que esto vino a reemplazar, y justo en el extremo al que el jugador
  camina.

**Las franjas van siempre perpendiculares a la bajada**, porque el pasillo de
salida puede correr en las cuatro direcciones: en uno vertical quedan
horizontales, en uno horizontal quedan verticales.

### Y el jugador BAJA, no se cae

La animacion de caida de siempre tira al centro del pozo, gira cada vez mas
rapido y se achica. Ninguna de esas tres cosas sirve para contar un descenso, asi
que las tres cambian:

| | Caida | Bajada por la escalera |
|---|---|---|
| Recorrido | al centro del pozo | **derecho hasta el fondo del hueco**, de punta a punta de la escalera |
| Ritmo | ease-out (se desploma y se frena) | **lineal** — bajar una escalera es parejo |
| Giro y bamboleo | si, cada vez mas rapido | no |
| El cuerpo | se achica (se aleja) | **se apaga**, lineal y desde el principio |

El achique contra el apagado es la diferencia que mas se nota: **achicarse cuenta
que algo se aleja hacia el fondo de un pozo, y lo que esto tiene que contar es un
cuerpo que se mete debajo del piso.** Eso se ve como taparse, no como alejarse.

Y el desvanecido arranca enseguida y va parejo: con la curva de la caida (el
cuadrado del tiempo) el cuerpo se queda entero casi todo el recorrido y
desaparece de golpe al final, que es lo contrario de ir tapandose escalon por
escalon.

### Un dato que habia que guardar

Adonde camina el jugador al bajar lo anota el generador al tallar
(`ExitHole.DescentEnd`), porque **es el unico que sabe hacia donde corre el
pasillo**. Deducirlo despues seria adivinar: desde una celda cualquiera del hueco
no hay forma de saber cual de sus vecinas es "mas adentro".


---

# Enemigos atascados sin sacarle la vuelta: lo que se descarto y lo que se arreglo

Reporte: los enemigos se apilan contra una pared queriendo llegar al jugador en
linea directa, sin tomar el camino largo que si existe. "Y asi con todos".

## Ese "y asi con todos" es el dato mas importante

Un problema de geometria afecta a UN enemigo (el que esta pegado al mueble). Que
les pase a todos a la vez apunta a algo compartido: o el camino no existe para
nadie, o el objetivo es inalcanzable para nadie.

Y los cuatro **superpuestos** de la captura dicen algo mas preciso todavia: no
estan empujando, estan **frenados en seco**. La rama de "no hay camino" ponia
`velocity = Vector2.zero` y devolvia ANTES de la fuerza de separacion, asi que
cuatro enemigos sin camino quedaban exactamente encimados.

## Lo que se descarto, con numeros

| Sospecha | Veredicto |
|---|---|
| Tope de busqueda del A* | **No.** `MaxSearchCells` es 16000 y el mapa entero tiene ~4356 celdas: el limite no se puede alcanzar. |
| El cofre bloquea mas de la celda que registra | **No.** Medido: el collider va de −0.497 a +0.365 respecto del centro de su celda (que abarca ±0.5). Entra, por 3 milesimas. `EnergyCenterEarthSpikes` ya documentaba que el collider del cofre es a proposito mas chico que su sprite. |
| El pivot del mueble registra la celda equivocada | **No.** Haria falta un sprite de mas de 2 celdas de alto; el mas alto del juego es el cofre con 1.5. |
| Celdas fantasma al reubicar los muebles | **No.** El generador corre con `DefaultExecutionOrder(-1000)`, asi que mueve los muebles ANTES de que corra el Awake que los registra. |
| Enemigos sin tilemaps (A* devolviendo linea recta) | **No.** El prefab los trae en null, pero `GoblinAI.Awake` los resuelve por nombre. |

## Dos agujeros reales que si aparecieron

### 1. El A* rescataba la celda de origen pero NO la de destino

Era una asimetria del codigo: habia un comentario largo explicando por que hay
que rescatar un ORIGEN bloqueado (al que pide camino lo pueden haber empujado
encima de un cofre), y nada equivalente para el DESTINO.

**Y el destino bloqueado es mucho peor**, porque A* nunca puede llegar a una
celda que no es caminable: un origen bloqueado deja sin camino a un enemigo, un
destino bloqueado los deja sin camino **a todos a la vez**.

Pasa de verdad: al jugador lo pueden empujar encima de algo, y al Centro de
Energia se lo empuja a mano con la daga. Desde afuera se ve exactamente como el
reporte — "los enemigos se atoran y no me buscan" — sin ninguna pista de por que.

Se arreglo igual que el origen: se apunta a la celda caminable mas cercana. El
camino termina a un paso del objetivo en vez de encima, y eso alcanza, porque el
alcance de ataque cubre la casilla de al lado.

### 2. Sin camino se fundian en un solo bulto

Arreglado como se describe arriba: ahora, sin camino, siguen sin avanzar pero
**si se apartan entre ellos**. No arregla que no encuentren camino, pero se ven
como cuatro cuerpos y no como uno roto.

## Y el aviso de la consola ahora dice DONDE

`HandlePathResult` ya avisaba cuando el A* fallaba, pero decia nada mas "no se
encontro camino" — y con eso no se diagnostica nada: no distingue "mi celda esta
bloqueada" de "la celda del objetivo esta bloqueada" de "hay una pared en el
medio", que son tres problemas distintos con tres arreglos distintos.

Ahora incluye las dos celdas y si cada una es caminable. **La causa exacta de
este reporte sigue sin confirmar**, y ese aviso es lo que la va a decidir en la
proxima partida en vez de seguir midiendo colliders a mano.
