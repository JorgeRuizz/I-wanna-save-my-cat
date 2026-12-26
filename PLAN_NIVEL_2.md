# Plan — Nivel 2: la Luna baja con vos

El nivel 2 no es un mapa nuevo: es el mismo generador con `CurrentFloor == 2`.
Lo que falta no es contenido, es **la regla de que al piso siguiente se baja
acompañado**, y todo lo que esa regla arrastra: un librero que se aparta en vez
de desaparecer, una donación sin salida, un Centro que queda sosteniendo el
paso, y una vuelta que algún día hay que subir a buscarlo.

Reglas de siempre: reusar antes que escribir · español neutro de México en los
textos de juego · simulador con un control que FALLA · `bash Tools/compile.sh` ·
nada de balance a ojo · **Unity no se abre desde acá**, así que todo lo visual
queda pendiente de confirmar ahí.

---

## Estado — lo que YA está hecho

Esto no se vuelve a escribir. Conviene leerlo antes de tocar nada, porque buena
parte del nivel 2 ya existe y el trabajo es **conectarlo**, no inventarlo.

| Pieza | Dónde | Qué hace hoy |
|---|---|---|
| El piso actual | `EnergyCenterBallLibrary.CurrentFloor` | `ChakraProgress.FurthestLevelCleared + 1`. Sin contador propio. |
| La Luna como objeto | `MoonSpriteFactory`, `EnergyCenterBallLibrary` (Tierra piso 1, Luna piso 2) | Ya tiene dibujo vivo y dormido, y ya alimenta los minijuegos del librero. |
| El Centro dormido | `DormantEnergyCenter` + `ProceduralLevelGenerator.PlaceDormantEnergyCenter` | Nace en el pasillo de salida, apagado y apoyado en el piso. Al tocarlo abre la elección. |
| La donación | `EnergyDonation`, `EnergyDonationDialog`, `EnergyTransferAnimation` | Cuatro opciones (Todo / Mitad / Lo justo / **Nada**), merma inversa a la generosidad, y el Centro gasta lo donado al azar. |
| El despertar | `DormantEnergyCenter.Awaken` | Clona el Centro vivo, le pone la cara de la Luna… y llama a `DemoEndScreen.Show`. **Ahí termina el juego hoy.** |
| Ataque base de la Luna | `EnergyCenterMoonRocks` | "Lluvia de Rocas": cae sobre los enemigos cercanos, daña, aturde y revienta en esquirlas. Gratis, siempre activa desde el piso 2, escala con `ChakraProgress.Chakra2Level`. |
| Habilidad comprable lunar | `EnergyCenterEclipse` | "Eclipse Lunar": arrastra enemigos hacia el Centro y los aturde al soltarlos. Ya está en la tienda, con la fila `"Eclipse Lunar (desde el piso 2)"`. |
| Defensas por Centro | `EnergyCenterUpgrades` | Ya **no** es global: cada Centro lleva las suyas, con ranura (0 el primero, 1 el segundo) y guardado. La limitación que anota el comentario de `DormantEnergyCenter` ya está resuelta. |
| El librero como puerta | `Bookshelf.SetAsExitDisplay` / `OpenAsExit`, llamado desde `LevelExitDoor` | Se corre 1.5 celdas y **apaga sus renderers**. |
| El circuito | `BookshelfInfinity` | Pulsos de energía del estante al símbolo de infinito; cada libro entregado es un fusible; con los tres, la corriente queda fija "y pasa de largo hacia la puerta". |
| Bajar de piso | `ExitHole` + `HoleFallHazard` (o `LevelExitTrigger` si no hay hueco) | Al fondo del pasillo hay un hueco que **no** mata: es la bajada. |
| La torre del HUD | `TowerProgressHud` | Siete pisos, se apagan de arriba hacia abajo. `SetClearedFloors` existe y **nadie lo llama**. |

### Dos cosas que hay que saber antes de diseñar

1. **Se BAJA, no se sube.** `TowerProgressHud` lo dice explícito: el jugador
   empieza arriba y desciende, y se baja por un hueco. Así que la vuelta del
   final es subir, y eso encaja con el pedido ("a que subas después por él").

2. **El Centro no puede pisar un hueco.** `EnergyCenterEffects.CanStep` valida
   contra los tilemaps sólidos y además `IsHoleAt` + `HoleSupport.LostSupport`
   le impiden quedar sin apoyo. O sea: hoy es *imposible* que el Centro baje al
   piso siguiente. Esto no es un detalle — es el corazón del punto 2 de abajo.

### Un bloqueo real que hay que arreglar sí o sí

`LevelExitDoor` tiene `[SerializeField] private int gameLevelNumber = 1;` y
avanzar recarga **la misma escena**, así que ese 1 vuelve a valer 1 en el piso
2. Como `ChakraProgress.NotifyLevelCleared(1)` solo sube si el número es mayor
que el máximo, **limpiar el piso 2 no registra nada y el piso 3 es inalcanzable**.
Hay que derivarlo de `EnergyCenterBallLibrary.CurrentFloor` en vez de serializarlo.
Sin esto, todo lo demás de este plan funciona una vez y se queda ahí.

---

## Ya hecho — primer lote

Cuatro cosas, todas con simulador en verde y `bash Tools/compile.sh` OK.

| Qué | Dónde | Simulador |
|---|---|---|
| **El bloqueo del punto 0.** `gameLevelNumber` dejó de decidir: el nivel que se registra al limpiar sale del piso (`FloorProgression.Floor`). Sin esto el piso 3 era inalcanzable y todo el ranking se guardaba bajo "nivel 1". | `LevelExitDoor.cs` | `sim_piso_dos.py` |
| **Cada piso pesa más que el anterior.** Un solo lugar (`FloorProgression`) decide dos cosas: dónde empieza la tabla de rondas (corrida 4 por piso, así el piso 2 arranca en la ronda 5 — la primera con goblins de espada) y cuánto aguantan y pegan los enemigos (+25% por piso, velocidad con raíz). El piso 1 queda idéntico. | `FloorProgression.cs` (nuevo), `RoundManager.cs`, `GoblinAI.cs`, `WaveManager.cs` | `sim_piso_dos.py` |
| **El despertar de la Luna ya no termina el juego.** `DemoEndScreen` se movió al final de verdad: mientras quede torre, el cartel del despertar se cierra y se sigue bajando. | `DormantEnergyCenter.cs` | `sim_piso_dos.py` |
| **Eco Lunar**, la habilidad nueva de la tienda del Centro lunar (ver abajo). | `EnergyCenterEcho.cs` (nuevo) + 10 archivos de cableado | `sim_eco_lunar.py` |

### La habilidad nueva de la Luna: Eco Lunar

Cada tanto, el Centro **repite un golpe tuyo**: el enemigo al que le pegaste
recibe un segundo impacto, más débil y con retraso, que sale del Centro. La
Luna no tiene luz propia — devuelve la ajena.

- **Entra por la única puerta del daño** (`Health.TryTakeDamage`, donde ya
  entran el gato de la suerte y el escudo), así que funciona con las diez
  habilidades y con las que vengan, sin tocar ninguna. La Sombra necesita un
  bloque propio en cada una; esto no.
- **Un eco cada 1.2 s**, 50% del golpe, hasta 7 celdas. El descanso es el techo
  de la habilidad: medido contra una tanda de dagas arrojadizas, suma un 33% de
  tu daño si pegás lento y un 7% si pegás rápido. Sin descanso llegaría al 62%.
- **No se puede ecoar a sí mismo** (el eco firma su daño), solo contesta golpes
  a enemigos, y con dos Centros corta en el primero que puede.
- Solo trabaja desde el piso 2, igual que el Eclipse. Cuesta 60.

**Guardián Compartido queda descartado**, por decisión del usuario: la donación
de energía ya cubre esa idea (el Centro usa lo donado para comprarse mejoras y
sube con ellas).

**Un arreglo de paso que hacía falta:** `EnergyCenterUpgrades.Import` rechazaba
entero cualquier arreglo más corto que `Count`. Al pasar de diez defensas a
once, cada partida guardada habría perdido **las diez**, no solo la nueva. Ahora
lee lo que haya.

---

## 1 · El librero se aparta porque el Centro cierra el circuito

**Es el primer punto a propósito**: es el que le da sentido físico a todo lo
demás. Si el paso se abre porque un Centro está ahí sosteniéndolo, entonces
llevárselo vuelve a cerrarlo, y entonces el Centro que dejás atrás *tiene* un
motivo para quedarse.

### Qué hay hoy

`Bookshelf.OpenExitRoutine` corre el mueble 1.5 celdas y después
`spriteRenderer.enabled = false` (y los libros, y los entregados). El mueble
desaparece. La puerta lógica es `LevelExitDoor`, que exige los candados, los
libros **y** tener el Centro a menos de 3.5 celdas (`energyCenterRequiredRange`).

### Qué hacer

1. **Una ranura en el mueble.** Un punto de acople visible en el costado del
   librero (una cuna, un contacto, dos bornes), dibujado por
   `BookshelfSpriteFactory` para no depender de arte nuevo. Apagada mientras
   esté vacía.

2. **Acoplar = empujar el Centro hasta la ranura.** Ya se empuja con la daga
   (`PlayerMelee` → `IKnockbackable` en `EnergyCenterEffects`), así que no hace
   falta verbo nuevo: entra al radio de la ranura, se imanta al punto exacto y
   se queda. Reusar el imán que el Centro ya tiene en vez de escribir un acople
   propio.

3. **El circuito se cierra de verdad.** `BookshelfInfinity` ya sabe contar un
   circuito que falla y un fusible que conduce. El Centro acoplado es **el
   último fusible**: con los tres libros puestos pero sin Centro, el pulso llega
   hasta la ranura y revienta ahí. Con el Centro, pasa y el ocho queda fijo.
   Esto reemplaza al requisito invisible de "tenerlo a 3.5 celdas" por el mismo
   requisito, pero *visto*.

4. **Apartarse, no desaparecer.** Sacar el apagado de renderers de
   `OpenExitRoutine`. El mueble se corre y se queda ahí, corrido, con el cable
   tenso y el Centro encastrado. Hay que revisar que el hueco que deja sea
   caminable (`UnregisterObstacleCell` ya se llama en `SetAsExitDisplay`) y que
   el mueble corrido no tape el pasillo ni al jugador: si el `sortingOrder`
   queda mal, el jugador camina por detrás del mueble y se pierde.

5. **Al sacarlo, vuelve a bloquear.** `CloseAsExit()`: el inverso de
   `OpenAsExit`, mismo tiempo y mismo easing. Lo dispara desacoplar el Centro.
   El circuito se apaga primero y el mueble se mueve después — el orden importa,
   porque es lo que dice que el mueble se cierra *por* el circuito y no porque sí.

6. **Estado por piso.** Qué piso tiene su librero abierto y con qué Centro
   encastrado tiene que sobrevivir al cambio de piso y al guardado: un estático
   nuevo (`BookshelfCircuitProgress`) con la misma forma que `AbilityBookProgress`
   (claves por piso) y su `Export`/`Import` en `SaveSlots`.

**Archivos:** `Bookshelf.cs`, `BookshelfSpriteFactory.cs`, `BookshelfInfinity.cs`,
`LevelExitDoor.cs`, `EnergyCenterEffects.cs`, + `BookshelfCircuitProgress.cs` (nuevo).

**Cómo se prueba:** simulador `sim_circuito_del_librero.py` — el mueble se
corre pero sigue dibujado; sin Centro acoplado el pulso revienta en la ranura;
acoplado llega a la puerta; desacoplar cierra; y el control que falla: un
`OpenExitRoutine` que apague los renderers (el de hoy) tiene que dar rojo.

---

## 2 · Al piso 2 no se baja solo

### Qué hay hoy

Nada lo impide, y peor: nada lo *permite*. El Centro no puede pisar huecos
(ver arriba), así que hoy el jugador baja siempre solo por definición. La
opción "Nada" del diálogo incluso lo dice con todas las letras: *"SIGUES SOLO.
El corazón dormido se queda en el umbral. Subes entero."*

### Qué hacer

1. **El hueco de bajada acepta al Centro, y solo ése.** `ExitHole` ya distingue
   "qué hueco es la bajada y no una forma de morir". `CanStep` pasa a
   preguntarle: si la celda está registrada en `ExitHole`, el Centro puede
   entrar. Cualquier otro hueco lo sigue frenando, así que no se abre la puerta
   a hundir el Centro en el primer pozo del mapa.

2. **Bajarlo es un acto, no un trámite.** El jugador empuja la Luna al hueco y
   recién después salta él. Reusar `HoleFallHazard` con su `descentTarget` para
   que caigan los dos al mismo sitio; el Centro aterriza primero y lo está
   esperando abajo. (Alternativa más barata si la caída del Centro se complica:
   el Centro despierto **sigue** al jugador y cae con él automáticamente. Es
   menos expresivo y hay que decidirlo antes de empezar.)

3. **Sin Centro no se baja.** El trigger / la caída de salida preguntan por un
   Centro despierto en el pasillo. Si no está, no se avanza y se avisa por qué
   — con el cartel de siempre (`AbilityUnlockBanner.ShowAlert`), no con un
   texto nuevo.

4. **Y el otro se queda.** El Centro del piso que terminás no baja: está
   encastrado en su librero (punto 1), sosteniendo un paso que vas a necesitar
   a la vuelta. No hace falta programar que "se quede": hace falta programar
   que **el piso lo recuerde** (`BookshelfCircuitProgress`), porque la escena se
   recarga y el objeto no sobrevive.

**Archivos:** `EnergyCenterEffects.cs` (`CanStep`), `ExitHole.cs`,
`HoleFallHazard.cs`, `LevelExitTrigger.cs`, `LevelExitDoor.cs`.

**Cómo se prueba:** `sim_bajar_con_el_centro.py` — el Centro entra al hueco de
salida y a ningún otro; sin Centro el avance no dispara; con Centro los dos
terminan en `ExitHole.DescentEnd`. Control que falla: el `CanStep` de hoy, que
no deja entrar a ninguno.

---

## 3 · La donación ya no tiene salida

### Qué hay hoy

`EnergyDonationChoice` tiene cuatro valores y `Nada` es uno de ellos, con su
fracción 0, su botón en el diálogo (`EnergyDonationDialog` línea ~267), su rama
en `DormantEnergyCenter.HandleChoice` y hasta un atajo: si el diálogo no se
puede mostrar, se resuelve como `Nada`.

### Qué hacer

1. **Sacar `Nada` del diálogo** y de `HandleChoice`. **El enum se queda** —
   borrarlo rompe el guardado de partidas viejas y la animación de traspaso lo
   usa como "sin merma". Queda como valor interno inalcanzable, documentado.

2. **El atajo cambia de default.** Donde hoy falla hacia `Nada`, ahora falla
   hacia `LoJusto`: si por lo que sea no hay diálogo, el Centro igual despierta,
   porque ahora despertar no es opcional.

3. **Se sigue eligiendo CUÁNTO.** Todo / Mitad / Lo justo, con su merma inversa,
   su previsualización y sus recompensas sorteadas: eso no se toca. Lo único
   que desaparece es la cuarta puerta.

4. **El texto cambia de pregunta.** Hoy el diálogo pregunta "¿le doy?"; ahora
   pregunta "¿cuánto le doy?". Los tres textos existentes siguen sirviendo casi
   enteros; hay que revisar el de `Todo` ("subes desnudo") para que no suene a
   que había alternativa.

**Archivos:** `EnergyDonation.cs`, `EnergyDonationDialog.cs`,
`DormantEnergyCenter.cs`.

**Cómo se prueba:** `sim_despertar_obligatorio.py` — tres opciones y ninguna
con fracción 0; todos los caminos terminan en `Awaken`; el enum conserva sus
cuatro valores para no romper el guardado. Control que falla: un diálogo con
cuatro botones.

---

## 4 · La explicación, en el primer encuentro

El pedido: esto se explica cuando el jugador se topa por primera vez con el
segundo Centro. Es el único momento en que la regla importa y el único en que
el jugador tiene las dos cosas delante (el librero corrido y el Centro apagado).

### Qué hacer

Antes del diálogo de donación, una secuencia corta de tres latidos, con lo que
ya existe (`OverlaySpeechBubble` o `AbilityUnlockBanner`, y la cámara de
`LevelIntroSequence` si se quiere señalar):

1. **El que se queda.** Señalar el librero corrido del piso: *ese* Centro está
   sosteniendo el paso. Si no estuviera, el mueble volvería.
2. **El que viene.** Señalar la Luna apagada: baja con vos o no bajás.
3. **La promesa.** Volvés por los dos. Es lo que convierte "lo dejo atrás" en
   "lo dejo esperando".

Una sola vez por partida (`CenterLoreProgress` ya guarda cosas así, o una
bandera propia con su `Export`/`Import`). No se repite al reentrar al pasillo.

**Archivos:** `DormantEnergyCenter.cs`, `CenterLoreProgress.cs`,
`CenterVoice.cs` (si habla el Centro).

---

## 5 · La Luna es el Centro del piso 2

### Qué hay hoy

`Awaken` clona el Centro vivo y le cambia el sprite al de la Luna. Funciona
para el pasillo, pero lo que baja al piso 2 tiene que ser la Luna **desde que
arranca el piso**, no un clon de la Tierra con otra cara.

### Qué hacer

1. **El generador pone la Luna en el piso 2.** `EnergyCenterBallLibrary.ForCurrentFloor()`
   ya devuelve la bola correcta y el generador ya la consulta: hay que
   asegurarse de que el Centro vivo del piso nazca con esa cara y con su chakra
   (`ChakraProgress.Chakra2Level`), no con los de la Tierra.
2. **Ataque base y tienda: nada que escribir.** `EnergyCenterMoonRocks` se
   prende sola desde el piso 2 y `EnergyCenterEclipse` ya está en la tienda. Lo
   único a verificar es que la Luna del piso 2 sea la que las recibe (ambas se
   montan desde `EnergyCenterEffects`, por `Ensure`).
3. **Las defensas compradas bajan con ella.** `EnergyCenterUpgrades` tiene
   ranura y guardado; hay que confirmar que la Luna conserve su ranura al
   cambiar de piso y no herede las de la Tierra.
4. **Lo que hoy es "solo piso 1" hay que mirarlo uno por uno.**
   `LevelObjectivesPanel` tiene tres caminos con `CurrentFloor == 1` (la espera
   del recorrido de cámara, el despliegue de la lista). Decidir para cada uno si
   es "solo la primera vez" o "cada piso nuevo".

**Archivos:** `ProceduralLevelGenerator.cs`, `EnergyCenterEffects.cs`,
`LevelObjectivesPanel.cs`, `LevelExitDoor.cs` (el `gameLevelNumber` del bloqueo).

---

## 6 · La etiqueta "NUEVA" en la tienda del Centro

### Qué hay hoy

`EnergyCenterShop` arma sus filas con `ShopRowData` (`label`, `icon`,
`getCost`, `getPurchases`, `maxLevel`, `buy`). No hay ningún concepto de
novedad: la fila de Eclipse se distingue solo porque su texto dice "(desde el
piso 2)".

### Qué hacer

1. **Un campo más en `ShopRowData`:** `isNew`, una función como las otras
   (`() => !Has(Mine, m => m.Eclipse) && CurrentFloor == MoonFloor`). Función y
   no bool, porque tiene que dejar de ser nueva **en el momento** en que se
   compra, sin esperar a que alguien reconstruya las filas.
2. **El distintivo.** Una plaquita "NUEVA" sobre la fila, con el estilo metálico
   oxidado que ya usa todo el HUD (el mismo de los diálogos motivacionales y el
   resumen de partida). Dorada, que es el color de lo valioso en este juego.
3. **La regla.** Aparece durante todo el piso en que la habilidad se estrena y
   se apaga sola al comprarla. Si el jugador no la compra, el piso siguiente ya
   no la anuncia: lo nuevo dejó de serlo.
4. **Generalizar, no casuistiquear.** La etiqueta tiene que servir para la
   habilidad del piso 3 sin tocar nada: conviene una tabla
   `piso → habilidad estrenada` en un solo lugar (junto a
   `EnergyCenterBallLibrary.Floors`, que ya es la tabla de pisos) en vez de un
   `if` por habilidad.

**Archivos:** `EnergyCenterShop.cs`, `EnergyCenterShopUI.cs`,
`EnergyCenterBallLibrary.cs`.

**Cómo se prueba:** `sim_etiqueta_nueva.py` — la etiqueta aparece en el piso de
estreno, desaparece al comprar, no reaparece en el piso siguiente, y ninguna
otra fila la lleva. Control que falla: una `isNew` de tipo bool capturada al
armar las filas (no se apaga al comprar).

---

## 7 · La vuelta — andamiaje, no implementación

El arco completo es: bajás siete pisos dejando un Centro encastrado en cada
librero, rescatás al gato en el último, y volvés **subiendo**, recogiendo cada
Centro. Al sacar uno, su librero vuelve a bloquear detrás tuyo. Recién al
pasar el último piso el jugador conecta todos los Centros con él a la vez y
escapa de la torre.

Esto **no se programa en este lote** — hace falta que existan los siete pisos
antes. Lo que sí se hace ahora es dejarlo posible:

1. `BookshelfCircuitProgress` guarda, por piso, si su librero está abierto y qué
   Centro lo sostiene. Es el dato que la vuelta va a leer.
2. `TowerProgressHud.SetClearedFloors` se conecta a `ChakraProgress.FurthestLevelCleared`
   (hoy nadie lo llama) y se le deja previsto un modo "de vuelta", en el que las
   ventanas se vuelven a encender a medida que recuperás cada Centro.
3. Una bandera de fase de partida (`bajando` / `subiendo`) en un solo lugar, para
   que el día que exista la vuelta no haya que adivinarla desde el número de piso.
4. `DemoEndScreen` deja de ser el final del despertar y pasa a ser el final del
   **último piso disponible**: mientras haya piso siguiente, se baja; cuando no,
   aparece ella.

---

## 8 · Guardado

Todo lo nuevo tiene que entrar a `SaveSlots` con el patrón de siempre
(`Export`/`Import` explícitos, nada de reflexión nueva):

- `BookshelfCircuitProgress` — por piso: abierto / Centro que lo sostiene.
- La bandera de "ya se explicó el circuito".
- La fase bajando/subiendo.
- Verificar que `EnergyCenterUpgrades` siga reconstruyendo las ranuras bien con
  dos Centros en pisos distintos (hoy la ranura es el orden de aparición, y con
  un Centro que quedó en otro piso ese orden hay que mirarlo de nuevo).

---

## Orden de trabajo

| # | Tarea | Tamaño | Bloquea a |
|---|-------|--------|-----------|
| 0 | ✅ `gameLevelNumber` derivado del piso | muy chico | todo |
| 0b | ✅ Cada piso más fuerte que el anterior (provisional) | mediano | — |
| 0c | ✅ Eco Lunar | mediano | 6 |
| 1 | El librero se aparta y la ranura del Centro | grande | 2, 4, 7 |
| 2 | El Centro baja por el hueco de salida | grande | 5 |
| 3 | Quitar la opción "Nada" | chico | 4 |
| 4 | La explicación del primer encuentro | mediano | — |
| 5 | La Luna como Centro del piso 2 | mediano | 6 |
| 6 | La etiqueta "NUEVA" | chico | — |
| 7 | Andamiaje de la vuelta | mediano | — |
| 8 | Guardado | mediano | cierre |

El 0 va primero porque sin él el piso 3 no existe y no se puede probar nada de
esto dos veces seguidas. El 1 va antes que el 2 porque es el que le da motivo
al Centro para quedarse.

---

## Decisiones tomadas sin preguntar

- **El enum `EnergyDonationChoice.Nada` se conserva** aunque su botón
  desaparezca: borrarlo rompería las partidas guardadas y la animación de
  traspaso lo usa como "sin merma".
- **El fallback del diálogo pasa a `LoJusto`** en vez de `Nada`, porque
  despertar dejó de ser opcional y un fallo técnico no puede decidir la partida.
- **La etiqueta "NUEVA" se apaga al comprar, no al cambiar de piso**, y además
  no reaparece después: lo nuevo deja de serlo aunque no lo hayas comprado.
- **El requisito invisible de "el Centro a 3.5 celdas" se reemplaza por el
  acople**, no se suma: dos requisitos para lo mismo serían dos verdades que se
  pueden desfasar.

## Para confirmar con el usuario

1. **¿El Centro se empuja al hueco o cae solo con el jugador?** Empujarlo es
   mucho más expresivo (y simétrico con subirlo a la vuelta), pero es más
   trabajo y puede frustrar. El plan asume empujarlo.
2. **¿Qué pasa si el jugador muere con el Centro ya tirado al hueco?** Lo más
   limpio es que el piso siguiente ya lo tenga esperando, pero hay que decidirlo.
3. **¿La explicación la da el Centro, el gato o un cartel?** El plan asume el
   Centro (`CenterVoice` existe), que es quien tiene algo que decir.

## Lo provisional, y qué lo reemplaza

El escalado por piso es **explícitamente temporal**, como se pidió: "por
mientras hagamos eso, para tener la base... después armamos ya el nivel 2 más
personalizado con sus propias reglas y estilos de sprites y enemigos".

Dos cosas que conviene tener a la vista cuando llegue ese momento:

1. **La tabla se agota.** Tiene diez rondas; con el corrimiento de 4, el piso 3
   ya arranca en la 9 y del 4 en adelante siempre en la 10. De ahí para arriba
   lo único que sube es el factor de fuerza. El piso 2 tiene tabla propia;
   los de más abajo todavía no.
2. **El salto al piso 2 es grande.** Medido: la ronda 1 del piso 1 tiene 45 de
   vida total y la ronda con la que te recibe el piso 2 tiene 1789. Es la ronda
   5 de la tabla, que el jugador ya jugó en el piso 1 — pero solo si llegó
   hasta ahí: la puerta se abre con candados, libros y el Centro, no con diez
   rondas. Quien baje en la ronda 3 se encuentra la 5 en frío. El knob es
   `FloorProgression.RoundsPerFloorStep`.

## Fuera de este plan

Los **ataques base** de los pisos 3 en adelante (la Luna ya tiene el suyo:
`EnergyCenterMoonRocks`, la Lluvia de Rocas).
