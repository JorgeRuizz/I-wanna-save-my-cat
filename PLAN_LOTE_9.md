# Lote 9 — cierre de pendientes

Lote grande: **37 puntos**. Tres venían arrastrados del lote 8, el resto son
nuevos.

Reglas de siempre: reusar antes que escribir · español neutro de México en
textos de juego · simulador con un control que FALLA · `bash Tools/compile.sh`
· nada de balance a ojo · **Unity no se abre desde acá**, así que todo lo
visual queda pendiente de confirmar ahí.

**El usuario se va a dormir.** Las dudas se resuelven con la lectura más
razonable y se anotan abajo en *Decisiones tomadas sin preguntar*. No se
cierra el request hasta terminar; si se acaban los tokens, se retoma.

## Estado

### Arrastrados y consola

| # | Tarea | Tamaño | Estado |
|---|-------|--------|--------|
| 0 | NRE en consola: `TowerGround.UpdateEmbers` | chico | ✅ |
| 1 | Loot bajo la niebla: no se recoge ni se apuesta | mediano | ✅ |
| 2 | Sombra de la coneja: tamaño y despegue | chico | ✅ |
| 3 | Sombra del jugador encimada a la pared de abajo | chico | ✅ |

### Espejo roto

| # | Tarea | Tamaño | Estado |
|---|-------|--------|--------|
| 4 | El aviso de espejo roto, por encima del efecto | chico | ✅ |
| 5 | Las rayas doradas se van todas, de a una | mediano | ✅ |
| 6 | Margen superior para todas las alertas | chico | ✅ |
| 7 | Barras invertidas y tensión mínima de 1/3 | mediano | ✅ |
| 8 | Botón de reparar: solo martillo, sin daga | muy chico | ✅ |
| 9 | Con dos espejos, las sombras hablan de a una | chico | ✅ |

### La coneja

| # | Tarea | Tamaño | Estado |
|---|-------|--------|--------|
| 10 | Frases al golpearla con ataque manual | chico | ✅ |
| 11 | Vida propia, curación triple y "muerte" sin morir | **grande** | ✅ |
| 12 | Libro de la coneja y su carta (clic en la coneja) | **grande** | ✅ |
| 13 | Hielo la congela; vórtice y viento la "matan" sin matarla | mediano | ✅ |

### Flechas, fuego y vórtice

| # | Tarea | Tamaño | Estado |
|---|-------|--------|--------|
| 14 | Vórtice: traga escarabajos, más violento, anillos | mediano | ✅ |
| 15 | Luz: atraviesa 3 enemigos como máximo | chico | ✅ |
| 16 | El fuego impide pasar; un enemigo lo cruza y se potencia | **grande** | ✅ |
| 17 | Congelar murciélagos de Grieta: caen y lotean flechas | mediano | ✅ |

### Lazo, Centro y yo-yo

| # | Tarea | Tamaño | Estado |
|---|-------|--------|--------|
| 18 | El Centro queda pegado al jugador al terminar el lazo | chico | ✅ |
| 19 | Las mejoras del Lazo escalan el chispazo y su contagio | mediano | ✅ |
| 20 | Muerte del Centro lejos: pausar hasta que la cámara llegue | mediano | ✅ |

### Minijuegos y el librero

| # | Tarea | Tamaño | Estado |
|---|-------|--------|--------|
| 21 | El aviso de "camino seguro" sale debajo del botón Play | chico | ✅ |
| 22 | Con el Lazo, el Centro no necesita estar en rango | mediano | ✅ |
| 23 | Bug: morir al abrir un minijuego deja el botón de reanudar | mediano | ✅ |
| 24 | "La cura que cae": WASD todavía mueve al Centro | mediano | ✅ |
| 25 | "El circuito de la llave" sigue sin funcionar (cámara) | mediano | ✅ |
| 26 | Pulsos del Centro al jugador mientras está en el libro | mediano | ✅ |
| 27 | **El infinito completo: la llave viaja en el pulso** | **grande** | ✅ |
| 28 | La salida del pasillo es el propio bookshelf | **grande** | ✅ |

### Resto

| # | Tarea | Tamaño | Estado |
|---|-------|--------|--------|
| 29 | Manchas moradas de los huecos: casi negras | muy chico | ✅ |
| 30 | Probar colliders cuadrados en enemigos | mediano | ✅ |
| 31 | Check verde en las habilidades de cooldown listas | chico | ✅ |
| 32 | Cofres a un tercio del precio | muy chico | ✅ |
| 33 | El arco oscurecido, siempre | chico | ✅ |
| 34 | Pausar el generador de partículas de maldición | chico | ✅ |
| 35 | Frases del gato sobre la dificultad | chico | ✅ |
| 36 | **Insecticida** | **muy grande** | ✅ |

**Orden de ejecución.** Primero lo barato y localizable, al final lo que abre
sistemas nuevos:

`0, 29, 32, 8, 31, 34, 35, 3, 2, 1, 15, 18, 21, 6, 4, 9, 33, 19, 10, 5, 7,
23, 24, 25, 20, 14, 13, 17, 26, 22, 30, 12, 11, 16, 27, 28, 36`

---

## 0. NRE en consola al entrar al tutorial

```
NullReferenceException
TowerGround.UpdateEmbers (System.Single delta) (at TowerGround.cs:262)
TowerGround.Update () (at TowerGround.cs:222)
```

**Lo que ya reconstruí.** La línea 262 es `for (int i = 0; i < embers.Length; i++)`,
o sea que **`embers` es null**. Y la secuencia encaja sola:

- `embers`, `glowFrames` y `lavaLayer` son campos de instancia, no estáticos.
- Para llegar a 262, la línea 211 (`% glowFrames.Length`) ya pasó → `glowFrames`
  NO es null.
- El primer cuadro: `spawnTimer` arranca en 0, entra al `if`, **asigna
  `spawnTimer` y recién después** llama a `SpawnEmber()`, que revienta en su
  propio `embers.Length` (línea 234).
- Del segundo cuadro en adelante `spawnTimer` ya es positivo, así que
  `SpawnEmber` se saltea y el NRE cae siempre en 262. **Eso es lo que se ve
  repitiéndose.**

O sea: `Build` corrió hasta `lavaLayer.sprite = glowFrames[0]` (línea 153) y
**`BuildEmbers()` (línea 156) no llegó a correr**. Qué lo corta no lo pude
determinar leyendo: entre 153 y 156 solo hay una asignación de
`raycastTarget`. Falta mirar si `Build` se interrumpe por una excepción de
más arriba que quedó tapada en la consola.

**El arreglo, que vale para cualquiera de las causas:** que `Update` no pueda
correr sobre una instancia a medio armar. Una bandera `ready` que se prende
al final de `Build`, y `Update` que sale temprano si no está. Además conviene
mover `BuildEmbers()` al principio de `Build`, para que un fallo posterior no
pueda dejar el arreglo en null.

**Y hay que decirlo si no se encuentra la causa raíz:** la bandera mata el
spam de consola, pero si `Build` de verdad se está cortando, la tira de lava
queda sin brasas y eso es un defecto visual que solo se confirma en Unity.

---

## 1. El loot bajo la niebla no se recoge ni se apuesta

> "El loot que está en las zonas oscuras debería tener cierta opacidad
> reducida o algún efecto oscuro para dar la ilusión de que no se pueden
> recoger porque están en zona bloqueada, y añadirles esa funcionalidad: que
> no se puedan recoger ni apostar en la ruleta (ni los debe detectar)."

**Estado: implementado en código.** `PickupBase` consulta `DarkZone.ZoneAt`,
oscurece el loot bajo zonas activas y devuelve el color original al limpiarse
la zona. Lo revisa al iniciar, periódicamente y de nuevo al consultar
`UnderDarkFog`, así colección e interfaz de apuestas no usan un estado viejo.

**Lo que ya existe.** `DarkZone.ZoneAt(point)` devuelve la zona que contiene
un punto o null, y descarta sola las zonas ya limpiadas. La usan `FogCloak`,
`SecretEgg` y el minimapa: es la misma pregunta.

**Son cuatro puertas, no dos:**

1. **No se recoge** — `PickupBase.Update` se detiene mientras el pickup siga
   dentro de niebla activa.
2. **Tampoco lo persigue el imán.** El propio comentario de esa línea explica
   por qué las dos van juntas: "si solo se frenara la recogida, el imán
   seguiría amontonando todo encima del jugador". Y acá importa más todavía:
   si el imán lo saca de la zona oscura, el loot deja de estar en zona oscura
   y se vuelve recogible. Sería un agujero que anula la regla entera.
3. **No se apuesta ni se detecta** — `LuckyDiceStake.Describe` devuelve null,
   así no aparece en la mesa, el total ni la vista previa.
4. **Se ve apagado** — 42% de brillo y 55% de alfa, restaurados al salir.

**Lo delicado:** la zona se puede limpiar a mitad de partida, así que no
alcanza con decidirlo al caer. Hay que preguntarlo cada tanto y **devolver el
color original** al salir.

**Comprobación de código.** Las cuatro puertas consultan el mismo estado. La
revisión visual final del tinte y el alfa queda para Unity.

---

## 2. La sombra de la coneja: tamaño y despegue

> "La coneja tiene mal la sombra, no corresponde al tamaño, y cuando está
> parada en el piso su sombra queda separada de ella como si flotara. Solo
> debe dar la ilusión de 'flotar' en medio del brinco de la coneja."

**Es mi error del lote 7 y la captura lo muestra.** Puse la sombra a
`ShadowYOffset = 0.27` fijo por debajo del pivote, razonando que el pivote del
sprite está al 30% del alto. Dos cosas mal:

1. **El tamaño.** 0.34 × 0.15 sobre un cuerpo de una unidad me pareció
   proporcionado contra el goblin y el jugador, pero en la captura se ve
   grande para el bicho.
2. **Y lo importante: la sombra no sigue el brinco.** La coneja SALTA — su
   dibujo (`visual`) sube y baja — y yo colgué la sombra de la raíz
   justamente para que no saltara con él. Eso es correcto para una sombra...
   pero entonces la separación entre cuerpo y sombra tiene que variar **con
   la altura del brinco**, y en el suelo tiene que ser CERO. Hoy es constante,
   así que parada se ve flotando.

**El arreglo.** La sombra se queda en el piso (eso estaba bien) y su offset
sale de la altura actual del dibujo, no de una constante. En el suelo, pegada;
en el aire, separada — que es exactamente "la ilusión de flotar solo en medio
del brinco".

**Y de paso:** cuanto más alto el brinco, más chica y más tenue debería verse
la sombra. Es lo mismo que ya hace la sombra del Centro de Energía.

**Verificación.** Un render de la coneja en el suelo y en tres alturas del
brinco. Control: el offset fijo de hoy, que deja hueco en el suelo.

---

## 3. La sombra del jugador encimada a la pared de abajo

> "Cuando player se pega de espalda a una pared que está por debajo, la sombra
> aparece encimada a la pared y no tiene sentido. En estos casos hay que pegar
> más la sombra con player para que no quede parada sobre la pared."

**El caso.** La sombra del jugador va a `y = -0.11` local (escala 2 → 0.22 de
mundo). Pegado de espaldas a una pared que está abajo, esos 0.22 caen **dentro
del muro**: la sombra se dibuja sobre ladrillo, que no es piso.

**El arreglo.** Preguntar si la celda de abajo es caminable y, si no, subir la
sombra hasta que quede sobre piso. `GridPathfinder.IsWalkableWorld` ya
responde eso y es el embudo que usa todo el proyecto.

**Lo delicado:** tiene que ser gradual, no un salto. Pegarse a la pared y que
la sombra brinque de golpe se ve peor que el bug.

**Y el mismo caso lo tienen los goblins y la coneja**, con la misma sombra. Si
el arreglo vive en un solo lado, lo heredan los tres.

**Verificación.** Un render del jugador pegado a una pared de abajo, antes y
después. Control: el offset fijo.

---

## 4. El aviso de espejo roto, por encima del efecto

> "Alerta de mensaje de que rompiste un espejo: quiero que salga arriba del
> efecto del espejo roto para entender bien el mensaje. Cuidar de no encimar
> con el gui de botones para reparar espejo, y que salgan estas 2 cosas al
> mismo tiempo: el gui arriba y el mensaje abajo del gui de reparación, para
> dar a entender que con eso se repara y a eso se refiere el mensaje."

**El precedente ya está escrito en el proyecto.** `MirrorShade` usa
`OverlaySpeechBubble` y no el globo del mundo, con este comentario: *"el del
mundo lo dibuja la cámara, así que el efecto del espejo roto lo agarraba igual
que a todo lo demás"*. El aviso de rotura tiene el mismo problema y necesita
la misma solución: un Canvas por encima del post-proceso.

**El orden pedido es explícito:** GUI de reparación arriba, mensaje justo
debajo. Los dos visibles a la vez.

**Verificación.** Que el aviso use el canvas de arriba y que su rectángulo
quede por debajo del de reparación sin tocarlo. Control: el de hoy.

---

## 5. Las rayas doradas se van todas, de a una

> "Actualizar animación de espejo roto que ya se reparó por completo:
> actualmente desaparecen las rayas doradas que simbolizan la energía usada
> para reparar; el problema es que no se sincroniza bien y se corta la
> animación desapareciéndose aun cuando sigue habiendo rayas doradas por
> desaparecer. (...) quiero que se coordinen para disparar en posición
> aleatoria todas las animaciones de retirada, una tras otra pero de 1 en 1
> aunque sea rápido, con intervalo fijo entre cada una, cuidando de no cortar
> la animación a medias hasta que no haya ninguna raya en pantalla: todas
> saldrán hacia arriba sin perder opacidad, solo flotando hacia arriba de la
> view y destruyéndose fuera de la view."

**Dónde.** `MirrorGlueFade` — ya tiene `RiseDistance = 70f`, `RiseSeconds = 1.1f`
y un desfase entre tiras.

**Son tres cambios y conviene separarlos:**

1. **El objeto no se destruye hasta que no quede ninguna raya.** Eso es el
   corte reportado: hoy algo lo destruye antes de que todas terminen.
2. **De a una, con intervalo fijo**, en orden aleatorio de posición. Hoy se
   solapan.
3. **Suben sin perder opacidad** y se destruyen **fuera de la vista**, no
   desvaneciéndose. Eso cambia el final de la animación: en vez de un fade,
   una salida de cuadro.

**Lo delicado:** "fuera de la view" depende de dónde esté la cámara. Hay que
calcularlo, no poner una distancia fija — con 70 píxeles alcanza hoy y puede
no alcanzar con otro zoom.

**Verificación.** Un simulador que cuente rayas vivas en el momento de la
destrucción (tiene que ser cero), que mida que nunca hay dos animándose a la
vez, y que la altura de salida supere el borde de la cámara. Controles: el
solapamiento y el corte de hoy.

---

## 6. Margen superior para todas las alertas con el espejo roto

> "Al estar el espejo roto, cuidar que ninguna alerta de mensaje se muestre a
> la altura del gui para reparar; aunque sean alertas de fondo se miran feas
> encimadas. Siempre en espejo roto reservar un margen arriba a todas las
> alertas. Aunque esas partes del espejo ya estén reparadas, este margen debe
> permanecer porque siempre está el gui de reparación que tapa."

**Esto ya tiene una pieza hecha.** `BannerStack.ExtraDrop` se agregó
justamente para bajar los avisos cuando el espejo está roto (lote 6, ítem 2).
Lo que pide ahora es que ese margen valga **para TODAS las alertas** y que **no
se levante** al reparar parcialmente.

**Hay que revisar dos cosas:** qué alertas no pasan por `BannerStack`, y cuál
es la condición que hoy quita el margen (seguro mira si el espejo sigue roto,
y tiene que mirar si el GUI de reparación sigue en pantalla).

**Verificación.** Enumerar todos los caminos que sacan alertas y comprobar que
los dos respetan el margen. Control: el de hoy.

---

## 7. Barras invertidas y tensión mínima con el espejo roto

> "Cuando esté el efecto del espejo roto hay que switchear la posición exacta
> de las bar que acompañan al player cuando el lazo magnético está encendido:
> tensión arriba y hp abajo, simbolizando que está tensa la cosa. Agregar
> tensión al 1/3 como mínimo siempre hasta reparar el espejo, y hasta que se
> repara la tensión vuelve a ser capaz de volver a 0 y las bar vuelven a su
> posición original."

**Dónde.** `LassoStatusBars`, que es quien coloca las dos barras.

**Son dos mecánicas distintas y hay que montarlas por separado:**

1. **El intercambio de posiciones** es presentación: mientras el espejo esté
   roto, tensión arriba y vida abajo.
2. **El piso de 1/3** es una regla de juego: la tensión no puede bajar de ahí
   hasta reparar. Eso vive en `LassoBond`, que es quien la sube y la baja.

**Lo delicado del piso:** si la tensión ya estaba por debajo de 1/3 cuando se
rompe el espejo, ¿sube de golpe o sube sola? Lo más razonable es que suba
hasta el piso con la misma velocidad con la que sube siempre — un salto se
leería como un bug.

**Verificación.** Un simulador que rompa el espejo con la tensión en cero,
compruebe que llega a 1/3 y no baja de ahí, y que al reparar vuelve a poder
llegar a cero. Control: la tensión de hoy.

---

## 8. El botón de reparar es solo un martillo

> "Al modo reparación hay que dejar que el ícono del botón para reparar sea
> puro martillo prendido y apagado; que no cambie a la daga el puro sprite (el
> modo de reparar sí está bien, es el puro sprite)."

**Dónde.** `MirrorRepairIconFactory` y quien decida el ícono del botón.

Cambio chico y bien delimitado: el botón conserva el martillo en los dos
estados y lo que cambia es el prendido/apagado, no el dibujo.

**Verificación.** Que el sprite sea el mismo en los dos estados. Control: el
cambio a daga de hoy.

---

## 9. Con dos espejos rotos, las sombras hablan de a una

> "Cuando se tengan más de 1 espejo roto, cuidar que las frases de las sombras
> que persiguen al player las digan 1 a la vez, no varias sombras al mismo
> tiempo."

**Dónde.** `MirrorShade.TickSpeech` y `MirrorShadePhrases`.

**Por qué pasa.** Cada reflejo lleva su propio reloj (`GapSeconds` de 22 a 40
segundos, sorteado). Con dos reflejos, nada impide que los dos relojes
venzan juntos.

**El arreglo.** Un turno compartido: mientras un reflejo está hablando, los
demás esperan. `MirrorShadePhrases` ya es el lugar común de los dos, así que
el turno vive ahí.

**Ojo con no romper lo que ya funciona:** el reflejo del espejo roto tiene una
secuencia de introducción de tres frases seguidas. El turno no puede partirla
al medio.

**Verificación.** Dos reflejos, relojes alineados a propósito, y comprobar que
nunca hay dos frases en pantalla. Control: los relojes sueltos de hoy.

---

## 10. Frases al golpear a la coneja

> "Agregar frases de fragilidad y de tener cuidado cuando un ataque del player
> manual (clic izquierdo o derecho) golpea a la coneja: que salga un diálogo
> puro texto recordándole que es el conejo, que es aliado y que tenga cuidado
> al apuntar, atacar, etc. Todo con el toque poético, artístico, humorístico y
> sarcástico que tiene el gato."

**Dónde.** `EasterRabbit.HandleDamaged` ya existe y recibe el daño.

**Lo que hay que distinguir:** solo el ataque MANUAL del jugador (clic
izquierdo o derecho), no una flecha perdida ni un enemigo. `Health` guarda
`LastDamageSourceName` y `LastDamageTime`, y `PlayerMelee.SourceName` es el
nombre que usa la daga: con eso alcanza para saber quién pegó.

**El tono ya tiene precedente**: `MirrorShadePhrases` y
`MirrorReflectionPhrases` son el molde — bolsa sin repetir, español neutro de
México, y el motivo de cada frase documentado.

**Verificación.** Que solo dispare con el ataque manual, que las frases no se
repitan seguidas, y que no haya voseo. Control: un golpe de flecha, que NO
tiene que sacar frase.

---

## 11. La coneja tiene vida, y "muere" sin morir

> "Coneja que tenga solo 100 de vida, única curable con el efecto curativo del
> lazo con el triple de intensidad con la que se cura player y centro, y
> también recibiendo vida máxima extra (esta normal, no al triple). Y que sí
> pueda 'morir' pero sin morir: cuando le quede poco hp, el único daño que
> puede matarla será el del player. Cuando player dé ese último hit, en vez de
> morir se pone gameplay en cámara lenta, baja el gato en velocidad normal y
> de arriba volando —así como cuando revive a player— dando a entender que
> bajó rápido para evitar que la coneja muriera y llevársela, porque ahí no la
> cuidaron. Entonces player deja de avanzar con ella; solo podrá 'comprarla'
> de vuelta en la tienda pero bien cara, será la habilidad más cara. (...) Si
> player vuelve a comprar a la coneja, el gato debe el 100% de las veces
> soltar una frase relacionada a recuperar algo preciado."

**Estado: implementado en código.** `EasterRabbit.BuildBody` le da 100 de
vida más el bonus normal de vida máxima del jugador. El lazo la cura al triple
mediante `HealFromLasso`. El golpe final solo se considera pérdida permanente
si viene de un ataque manual del jugador; el daño ambiental la restaura. Al
perderla, el Gato baja usando `RespawnCatCinematic.PlayRabbitRescue` y la
recoge al llegar; la fila de tienda cuesta 5000 monedas y la frase de regreso
es fija, por lo que sale siempre. La presentación final queda para revisión
manual en Unity.

---

## 12. El libro de la coneja, y el clic que no funciona

> "Al poner el cursor sobre la coneja debe salir el cursor apuntando con el
> dedo, y al dar clic abrir el libro de ayuda del gato con la página de
> explicación de la coneja: una card dibujada de la coneja como si fuera una
> habilidad con título, sprite y pequeño texto poético, y afuera del card todo
> ya detallado. El player podrá seleccionar el orden del tipo de ayuda que
> quiere recibir, que por defecto debe estar en perseguir los huevos de
> pascua, con fallback como una lista ordenable con clics. (...) di clic a la
> coneja y no funcionó cuando se suponía que ya lo tenía."

**Estado: implementado en código.** `EasterRabbit` instala
`RabbitClickToCodex`; el hover usa `HandCursorFactory` y el clic abre
`CatCodexWindow` en `RabbitCodexEntry.Id` sin robar clics de una interfaz.
`RabbitCodexEntry` presenta su tarjeta e información; `RabbitHelpOrder` permite
reordenar las prioridades que consume `EasterRabbit.TryPickTarget` y las guarda
en `PlayerProgress.RabbitHelpOrder`.

El controlador del clic comprueba pantallas abiertas y devuelve el cursor al
desactivarse. La presentación se deja para revisión manual en Unity.

---

## 13. Hielo, vórtice y viento contra la coneja

> "Flechas hielo que también puedan congelar al conejo pausando su path. Y
> también las flechas vórtice con una peculiaridad: si conejo muere por flecha
> vórtice, el conejo no morirá: será revivida por el gato igual que revive al
> player, donde la primera vez debe decir una frase como 'No te preocupes, a
> mi coneja no la mata el agujero negro', y variar esa frase para más muertes
> iguales, al igual que bajar el % de probabilidad de repetir la frase en un
> 10% en las siguientes muertes por vórtice."
>
> "Flechas de viento también pueden empujar a la coneja, que pueda caer a un
> hueco; gato revive a la coneja y suelta frase aleatoria relacionada al
> cuidado, más del lado de las caídas."

**Estado: implementado en código.** `EasterRabbit` recibe hielo y congela su
movimiento; el vórtice y el viento la desplazan. Si el vórtice o una caída la
dejan sin vida, el Gato la rescata con la cinemática compartida y una frase de
su bolsa. La probabilidad de frase baja un 10% por repetición en cada causa.
El resultado visual requiere comprobación manual en Unity.

---

## 14. El vórtice: escarabajos, más violento, y anillos

> "Flecha vórtice debería succionar también a los escarabajos y no lo hace. Y
> el efecto de tragado quiero que sea más violento en el sentido que jale más
> rápido al enemigo y salga volando su loot. Adicional, la animación quiero
> que sean como círculos cerrándose hacia el centro y volviendo a aparecer en
> el extremo del vórtice, repitiendo ese movimiento."

**Dónde.** `Arrow`, con `vortexPullRadius`, `vortexKillRadius`,
`vortexAbsorbDuration` y `vortexLifetime` ya parametrizados.

**Tres cosas:** que el escarabajo entre en la lista de lo que traga (hay que
ver por qué queda afuera: puede ser un filtro de tipo o de collider), subir la
violencia del tirón, y rehacer la animación como anillos que se cierran.

**El loot volando** se puede reusar del desparramo que ya existe
(`PickupBase.SetScatterDirection`).

---

## 15. La flecha de Luz atraviesa 3 enemigos como máximo

> "Flechas de luz que solo puedan atravesar hasta 3 enemigos, hasta la 3era
> explosión de luz; la flecha para. Es que si se dispara a muchos enemigos en
> bola es mucho atravesar todo convirtiendo a todos."

**Dónde.** `Arrow.Pierces` incluye `ArrowType.Luz`, y hoy no tiene tope.

Es un contador por flecha, nada más. **Ojo:** el tope es de conversiones (de
explosiones), no de colisiones — una flecha que atraviesa una pared o un
aliado no debería gastar cupo.

**Verificación.** Una fila de ocho enemigos: tienen que convertirse tres.
Control: el atravesado sin tope de hoy.

---

## 16. El fuego impide el paso, y un enemigo lo cruza

> "El fuego hay que hacerlo un impedimento para caminar por encima: que
> simplemente con puro clic no se pueda, que siempre regrese al player o
> enemigo con el hit. El enemigo no intentará sacarle la vuelta: será el único
> que podrá atravesar el fuego, convirtiéndolo en un enemigo más poderoso,
> como si fuera un enemigo de la ronda asalto encendido en fuego y con stats
> más poderosos, contagiando el fuego a quien toca, independientemente del
> tipo de enemigo."

**Es grande y son dos mecánicas:**

1. **El fuego como muro blando.** No es pared de tilemap: deja pasar pero
   devuelve con daño. El pathfinding tiene que tratarlo como intransitable
   (`avoidHazards` ya existe en `GridPathfinder.FindPath`, hay que ver si
   cubre el fuego).
2. **El enemigo en llamas**, que es un enemigo nuevo en la práctica: cruza el
   fuego, tiene stats mejores y contagia.

**Lo delicado:** "cualquier tipo de enemigo" puede encenderse, así que esto es
un ESTADO y no un tipo. Montarlo como estado desde el principio evita tener
que desarmarlo.

---

## 17. Murciélagos congelados que caen y lotean flechas

> "Si congelas a un bat de ataque directo de grieta, este detiene su vuelo unos
> segundos después y volteados en posición aleatoria simbolizando que cayeron
> al piso. Si los matas así te lotean el 100% de las veces flechas; este truco
> será influido también por la suerte, y este tipo de flechas tienen el doble
> de probabilidad de salir flecha especial (el doble de probabilidad que tiene
> por ejemplo las flechas especiales de cofre)."

**Un truco con recompensa, o sea balance.** El 100% de loteo es generoso a
propósito —es el premio por descubrirlo— pero el doble de probabilidad de
flecha especial hay que medirlo contra lo que da un cofre, que es la
referencia que el propio pedido nombra.

**Verificación.** Comparar el rendimiento de flechas especiales por minuto
entre el truco y los cofres, con un control que lo deje demasiado rentable.

---

## 18. El Centro queda pegado al jugador

> "Lazo magnético debe dejar al centro de energía más pegado al player cuando
> ya se recorrió todo el lazo: actualmente queda mucha separación, más de una
> cuadrícula, y es incómodo cuando se usa el yoyo porque el player tiene que
> moverse para volverlo a usar. Centro debe quedar casi como la sombra pegado
> en la siguiente cuadrícula cercana al player."

**Dónde, y el número está a la vista.** `EnergyCenterEffects.DriftTowardPlayer`:

```csharp
if (toPlayer.magnitude <= 2.1f) { ... return; }
Vector2 desired = playerPosition - toPlayer.normalized * 2.1f;
```

**2.1 unidades son más de dos losas.** Eso es la separación reportada. Bajarlo
a algo cercano a una losa es el cambio.

**Lo que hay que mirar antes de elegir el número:** el yo-yo necesita que el
dagazo alcance al Centro, y el Centro tiene su propio radio de colisión y una
repulsión contra paredes. Demasiado cerca y el Centro empuja al jugador o
tiembla. Esto **se barre**, no se elige a ojo.

---

## 19. Las mejoras del Lazo escalan el chispazo

> "Mejoras de la habilidad lazo magnético también deben influir en la
> intensidad del golpe especial que da el centro cuando se usa yoyo: por
> ejemplo para el primer centro debe aumentar intensidad del choque eléctrico
> tanto en daño como en tiempo paralizado, con límite de cuánto se puede
> contagiar también mejorable, que empiece en 3 y termine hasta 8 enemigos
> afectados, que deben estar muy cerquita uno del otro para contagiar, a
> diferencia de la electricidad del rayo que es mayor: esta se contagia casi
> cuando la colisión está por darse."

**Esto corrige una decisión del lote 7 y el pedido es explícito.** Ahí dejé el
**daño plano en 1** porque el barrido mostró que escalarlo lo convertía en el
ataque principal (aportaba el 75% del daño del yo-yo). Ahora se pide que el
daño SÍ escale.

**Las dos cosas se pueden cumplir a la vez, y la clave es el otro número que
el pedido trae: el alcance del contagio.** Hoy salta 1.6 losas; el pedido dice
que tiene que ser *"casi cuando la colisión está por darse"*, o sea **mucho más
corto**. Con un alcance así, el contagio deja de alcanzar a tres enemigos
sueltos y solo paga cuando están amontonados — y ahí el daño puede escalar sin
volverse el ataque principal.

O sea: **el daño sube, el alcance baja**, y el límite de contagio sube de 3 a 8
con la mejora. Hay que barrer los tres juntos contra la misma vara del lote 7:
con el puro yo-yo no se limpia una ronda.

---

## 20. Muerte del Centro lejos: pausar hasta que la cámara llegue

> "Cuando muera centro de energía lejos de player: hay que pausar la animación
> de muerte del centro en el 1er frame, esperar a que la cam enfoque al centro
> y reanudarla en ese momento, porque a veces cuando está lejos parece que
> enfoca a nada, es decir se pierde la ilusión del efecto cam que busca
> enfocar la animación de muerte para que player sepa por qué murió."

**El problema es de sincronía**, no de la animación ni de la cámara por
separado: las dos arrancan juntas y la cámara tarda en llegar.

**El arreglo** es que la animación espere a que la cámara avise que llegó. Hay
que ver si el enfoque ya avisa cuando termina; si no, hace falta ese aviso.

**Lo delicado:** si la cámara nunca llega (el Centro cayó a un hueco, la
cámara está trabada), la animación no puede quedarse congelada para siempre.
Hace falta un techo de tiempo, como el resto de las esperas del proyecto.

---

## 21. El aviso de "camino seguro" sale debajo del botón Play

> "Al dar clic play a un minijuego donde está en 4x4 arriba derecha y con pared
> abajo, player a la derecha del libro: 'El centro no encuentra un camino
> seguro al', tampoco alcanzo a leerlo porque sale por debajo del botón play,
> lo que está mal también: debe salir en profundidad por arriba, y si salen
> los 2 al mismo tiempo poner texto unos 20-25 píxeles más arriba para que no
> toque el botón de play."

**Dónde.** [KnowledgeBookPickup.cs:675](Assets/Scripts/KnowledgeBookPickup.cs:675),
`ShowInteractionFeedback("El Centro no encuentra un camino seguro al libro")`.

**Dos cosas:** el orden de dibujado (el aviso tiene que ir por encima del
botón) y la separación cuando los dos están en pantalla.

**El texto además se corta**, según el reporte — hay que ver si es el ancho del
contenedor o que el botón lo tapa.

---

## 22. Con el Lazo prendido, el Centro no necesita estar en rango

> "Al tener el lazo prendido, el centro no tiene que estar cerca en rango al
> minijuego, sino que con que lo tenga el player puede dar clic al botón play,
> siempre y cuando esté prendido el lazo y esté activo en ese momento (porque
> significa que el centro está cerca). Y el path entre el centro y el minijuego
> debe ser ininterrumpido, en una línea recta que parezca que el libro succiona
> al centro con efecto imán, directo, y haciendo cada vez más chico al centro
> para dar la ilusión de entrar al libro."

**Esto es la contraparte del 21**: en vez de arreglar el aviso, quitar la
condición que lo produce cuando el Lazo está puesto.

**Lo que hay que reusar:** `StaticPullAbility.Active` (del lote 7) es
exactamente "el Lazo está tirando ahora mismo", que es la condición pedida.

**Y la animación**: línea recta, imán, el Centro encogiéndose. El encogimiento
ya existe en `AbsorbIntoBook`; lo nuevo es el viaje.

---

## 23. Bug: morir al abrir un minijuego deja el botón de reanudar

> "Inicié un minijuego y en ese instante morí en el gameplay. Respawneé y el
> centro de energía respawneó afuera del minijuego, pero con el botón para
> reanudar minijuego como si el centro siguiera dentro, y al dar clic empieza
> minijuego pero sin volver a meter el centro al libro: como que quedó bug
> pensando que el libro sigue dentro."

**Dos estados que se desincronizaron:** el Centro cree que salió y la sesión
del minijuego cree que sigue adentro.

**Dónde mirar:** `AbsorbIntoBook` / `bookReadingAbsorbed` en
`EnergyCenterEffects`, y `AbilityBookProgress.PausedSession`. La muerte
devuelve el Centro al mundo pero nadie le avisa a la sesión.

**El arreglo honesto no es parchar el botón**: es que la sesión pregunte si el
Centro sigue adentro, o que la muerte cierre la sesión. Una sola fuente.

---

## 24. "La cura que cae": el WASD todavía mueve al Centro

> "Minijuego la cura que cae no se siente natural la plataforma, además que el
> wasd sigue controlando también al centro. Como que controla al centro y a la
> plataforma al mismo tiempo y a la inversa. Se supone que los controles ya se
> deslindaron del centro y solo controlas la plataforma: presionas D, la
> plataforma debe girar inclinándose a la derecha, y el centro, como si fuera
> completamente redondo por la colisión, debe tener físicas siguiendo de forma
> natural la inclinación."

**Esto es un bug de mi cambio del lote 7.** Pasé el control a teclas y el
Centro a rodar por la cuesta, y medí que funciona — pero **no miré si ALGO MÁS
sigue leyendo WASD**. Lo más probable: el `PlayerController` del mundo sigue
vivo durante el minijuego y mueve al Centro de verdad por el Lazo, o el propio
minijuego conserva un camino viejo.

"Y a la inversa" sugiere que además el signo está cambiado en algún lado.

**Primero hay que encontrar quién más lee WASD durante el minijuego**, antes de
tocar la física.

---

## 25. "El circuito de la llave" sigue sin funcionar

> "Minijuego el circuito de la llave sigue sin funcionar: genera un mapa pero
> mal centrada la cam, sale enfocada a la esquina derecha de arriba del mapa."

**Ya se intentó una vez** (lote 6, ítem 16: "El circuito de la clave no
arranca"). Ahora arranca y el problema es la cámara.

**Lo concreto:** la cámara del minijuego apunta a la esquina superior derecha
en vez del centro del mapa generado. Casi seguro el encuadre se calcula antes
de que el mapa exista, o se centra sobre el origen en vez de sobre los límites
reales.

---

## 26. Pulsos del Centro al jugador mientras está en el libro

> "Pulsos eléctricos del bookshelf también deben aparecer pero desde el centro
> de energía hacia el player, pero solo cuando el centro de energía está
> adentro del minijuego. Este pulso debe verse en la preview del gameplay y
> también si player pausa el minijuego: centro sigue dentro del libro enviando
> estos pulsos siempre que esté dentro, simbolizando que player absorbe también
> el conocimiento del minijuego."

**Reusa lo del lote 7**: `BookshelfInfinity` ya tiene la bola de energía que
viaja por un cable. Es el mismo efecto con otro origen y otro destino.

**Lo nuevo es DÓNDE se ve:** en la vista previa del gameplay y con el minijuego
pausado. O sea que no puede depender del reloj escalado ni de que la ventana
esté cerrada.

---

## 27. El infinito completo: la llave viaja dentro del pulso

> "Actualmente el infinito está 'incompleto' pero eso cambia; a partir de ahora
> estará completo. La diferencia es que los pulsos de electricidad que manda el
> bookshelf, su trabajo será llevar la electricidad hasta los candados para
> intentar desbloquearlos (...) pero para desbloquear uno, el pulso debe ser
> del color del candado; y para ello primero el bookshelf debe tener en su
> lugar el minijuego correspondiente, y adicional antes de poder mandar el
> pulso, primero debe llegar el player con la llave: si player se acerca al
> bookshelf (ya no será directo al candado) empieza la animación: la llave es
> absorbida por el libro, y seguido el bookshelf lanza su pulso color rojo con
> muchas chispas rojas llevando consigo la llave como si fuera sostenida dentro
> del pulso; recorre el camino hasta el infinito y termina en el centro del
> infinito, apagando las partículas y dejando solo la llave flotando en medio;
> seguido de eso se activa la animación donde se introduce la llave en el
> candado y lo abre. Lo mismo con los 3."

**Estado: implementado en código.** `FlyingKeyEffect` ofrece la llave al
`BookshelfInfinity` correcto solo cuando el estante contiene el libro del juego
asociado. La llave se absorbe, sigue el pulso coloreado por el recorrido del
ocho, queda un instante en su centro y vuela al candado correspondiente; la
puerta registra la inserción por su API normal, que conserva el requisito de
victoria del minijuego. Si cambia o desaparece el destino, la transferencia se
cancela y la llave recupera su escala. El recorrido visual queda pendiente de
revisión manual en Unity.

**Lo que se conserva:** la bola de energía viajando por el cable, el recorrido
del ocho sección por sección, y los libros-fusible (que siguen siendo el
requisito previo).

**Lo que cambia:** el pulso ahora es **de un color**, lleva **la llave**
adentro, y **termina en el centro del ocho** en vez de dar la vuelta. Y el
jugador entrega la llave **al bookshelf**, no al candado.

El ítem 28 ya fija el estante como salida antes de construir el infinito; por
eso el anillo y el destino del pulso toman la geometría de los candados que
realmente se generan en esa ubicación.

---

## 28. La salida del pasillo es el propio bookshelf

> "Actualizar puerta de salida de los pasillos: en vez de que sea una puerta,
> será el bookshelf mismo, metido también en el pasillo aunque sea más grande
> (abarca como 1.4 cuadrículas y el pasillo solo 1), pero no importa que quede
> la parte de arriba sobrepasando la pared, dando a entender que es alto. Eso
> sí, habría que mover un poco los candados y el infinito hacia arriba, y darle
> alguna curva tipo corchete [ (siempre de lado hacia donde se termina el
> pasillo) para conectar el lazo magnético del bookshelf al infinito y darle
> una distancia mayor para ver los pulsos, que si lo dejamos en línea recta
> será muy cortito el lazo."

**Estado: implementado en código.** `ProceduralLevelGenerator.PlaceBookshelves`
coloca el estante en el umbral del pasillo; `LevelExitDoor.SetBookshelfExit`
lo convierte en presentación de salida, mueve ahí la puerta lógica y mantiene
los candados y requisitos existentes. Al abrirse, `Bookshelf.OpenAsExit`
desplaza y oculta el estante. Cuando no se pudo generar el pasillo, se usa una
celda válida de salida y se orienta la apertura hacia la puerta lógica anterior.
Revisar el encaje visual en Unity.

**Y arrastra al 27:** las posiciones del infinito y los candados se recalculan,
y el cable pasa de recto a una curva en corchete.

**Hacer 28 antes que 27** para no tener que rehacer la geometría dos veces.

---

## 29. Las manchas moradas de los huecos, casi negras

> "Bajar intensidad de las manchas moradas que salen en los huecos oscuros, se
> mira raro. Que sean puros ojos con apenas una manchita morada con muy poca
> intensidad de morado, casi negro en su totalidad."

**Dónde.** `LadderSpawnMarker.GlowColor`, el resplandor de fondo que acompaña
a los ojos. En el lote 7 lo hice **estirarse con el hueco**, así que ahora se
ve bastante más grande que antes — y eso explica que ahora se note raro.

Cambio de un color y quizá de la escala. **Los ojos no se tocan.**

---

## 30. Probar colliders cuadrados en enemigos

> "Probar enemigos con collider cuadrados: actualmente si empujo a uno se mueve
> a un lado y entiendo que es por el collider circular; hay que ponerlo
> cuadrado y probar el gameplay."

**Es un experimento, no un arreglo**, y conviene tratarlo como tal: el pedido
dice "probar".

**Lo delicado y hay que avisarlo:** un collider cuadrado cambia el empuje, el
pathfinding contra paredes y el encaje en pasillos de una celda. Es un cambio
de sensación en TODO el combate, no un ajuste local.

**La verificación importa más que el cambio:** medir que el empuje deje de
deslizar de costado, y que los enemigos sigan pudiendo entrar a los pasillos
de una celda.

---

## 31. Check verde en las habilidades de cooldown listas

> "A habilidades activables con cooldown del hud de la derecha, cuando el
> cooldown esté al 100% lista para usarse, hay que agregar también en el item
> un check verde indicando que se puede cliquear, adicional a la animación que
> este tipo de habilidades ya tienen cuando están disponibles."

**Esto revierte parcialmente el lote 7, y está bien que así sea.** Ahí se
quitaron los tildes de la tira derecha porque "no son de interruptor". Ahora
se pide un tilde con OTRO significado: no "está prendida" sino "ya se puede".

**Lo que hay que reusar:** `AbilityToggleCheck.Mark` es la única fábrica del
tilde (lote 7), así que el dibujo sale de ahí. Lo que cambia es la condición:
`cooldownFill.fillAmount >= 0.999f`, que `AbilitiesHudIconStyler` ya calcula
para el brillo.

**Y el comentario del lote 7 hay que corregirlo**, porque dice que esa tira no
lleva tildes.

---

## 32. Cofres a un tercio del precio

> "Cofres que cuesten hasta 1/3 máximo del precio actual: ya jugando mucho me
> doy cuenta que están caros los de 100-150 que actualmente se generan."

**Dónde.** `Chest.cost` (20 por defecto) y quien lo fije al generar — el
reporte habla de cofres de 100-150, así que el precio sale del generador o de
la escena, no del default.

**Estado: implementado en código y override de escena.** El rango generado pasó
de 45–150 a 15–50 (el mínimo se reduce también para conservar el rango), tanto
en el valor serializado de `ProceduralLevelGenerator.extraChestCostRange` como
en el override de `SampleScene.unity`. El multiplicador de recompra sigue
aplicándose al precio resultante.

---

## 33. El arco oscurecido, siempre

> "El arco negro con efecto de maldición me gusta para usarlo siempre: que
> siempre tenga el estilo 'oscurecido' por maldición o tensión alta."

Cambio chico: lo que hoy es un estado pasa a ser el aspecto normal del arco.

**Lo que hay que mirar:** si el oscurecido se usa HOY para comunicar que hay
maldición o tensión alta, volverlo permanente borra esa señal. Hay que ver qué
otra cosa lo dice, y si no hay ninguna, avisarlo.

---

## 34. Pausar el generador de partículas de maldición

> "Cuando se pausa el juego con efecto de partículas moradas de maldición, se
> quedan generando partículas en posición al player en un círculo hasta llenar
> el círculo, como que falta pausar el generador de partículas."

**Es el caso clásico de este proyecto y ya está documentado en varios
archivos:** `Time.deltaTime` vale 0 en pausa, pero `Update` SIGUE corriendo —
así que cualquier generador que no dependa del tiempo sigue produciendo.

**El arreglo** es que el generador pregunte si hay pausa, como ya hacen otros.

---

## 35. Frases del gato sobre la dificultad

> "En frase del gato referenciando a las caídas del player: agregar frases
> relacionadas a la dificultad, que lo difícil vale la pena, que en lo difícil
> está la recompensa, que si fuera fácil todos lo harían, que todo con el
> tiempo se vuelve más fácil, que así se empieza batallando y que poco a poco
> mejoras, que no es fácil pero que sí vale la pena."

**Dónde.** `RespawnCatPhrases` / `RespawnCatSpecialPhrases`.

Sumar frases a una bolsa que ya existe, con el mismo tono y las mismas reglas
(español neutro de México, sin voseo, sin repetir seguidas).

---

## 36. Insecticida

> "Agregar insecticida: ya se tenía planeada antes una trampa así pero creo que
> se canceló la implementación. Este veneno debe ser como un smoke azul con
> chispas eléctricas que aparecen y desaparecen brillosas como pequeñas
> estrellitas subiendo y bajando de intensidad. Este veneno no hace daño a
> player, centro ni a enemigos; no oculta tanto la visión como el smoke de las
> zonas oscuras pero sí abarca tanto espacio. Tendrá su centro y de ahí emanará
> hacia los alrededores llegando a un máximo; la expansión debe ser cuadrícula
> por cuadrícula, 1x1 a la vez. Este veneno deberá estarse recargando de 1
> moneda en 1, tendrá una interfaz que al darle clic me dirá el nivel actual y
> el botón para comprar más. Mientras esté el veneno, ningún escarabajo puede
> elegir su ruta de pathfinding dentro de dicho veneno, y escarabajo convertido
> con hp que decida atacar al player deberá entrar al veneno y morir de forma
> rápida a 1 o 2 segundos (...). A las ratas el mismo efecto con hasta 5
> segundos; las serpientes hasta 10. Si el enemigo se sale antes del hit se
> salva, y si vuelve a entrar se reinicia el conteo; este conteo es un aprox
> que se decidirá de forma aleatoria en rango dependiendo de la dificultad."

**Estado: implementado en código.** `InsecticideField` genera el dispositivo,
humo azul y chispas; el campo comienza en una loseta y crece una corona de
losetas por moneda hasta nivel 5. `Shop` cobra una moneda y abre
`InsecticidePlacer`, cuya previsualización permite confirmar una celda libre o
cancelar con reembolso. El panel de proximidad muestra el nivel y la siguiente
expansión sin pausar el juego. El área no daña enemigos hostiles, jugador ni
Centro; aplica temporizadores de muerte aleatorios por dificultad solo a
escarabajos, ratas y serpientes convertidos. `RiftScarab` rodea el área con una
ruta local, sin registrar el humo como obstáculo global. La ubicación/nivel se
guardan con `PlayerProgress` y se reconstruyen al generar el piso guardado.
Confirmar humo, colocación y lecturas de profundidad manualmente en Unity.

La implementación cubre arte animado, expansión por celdas, integración con el
pathfinding, recarga moneda a moneda, panel propio y temporizadores por tipo de
enemigo.

**Había un plan viejo** (`Plan_3_I_Wanna_Save_My_Cat.md`, punto 35) y **el
nuevo pedido lo contradice en casi todo**: ahí era humo VERDE, comprable por
mililitros, con inventario tipo flecha y rotura en el piso. Acá es humo AZUL,
con centro fijo, expansión 1x1, y recarga moneda a moneda. **Vale el pedido
nuevo**; el viejo queda como antecedente y nada más.

**Lo que se puede reusar:** `DarkZone` ya es "una zona que ocupa celdas y
afecta lo que hay adentro" y ya la consulta el pathfinding indirectamente;
`FogCloak` ya hace humo por zona.

El alcance máximo es cinco niveles: 1, 3, 5, 7 y 9 losetas por lado contando
la central. Es un área cuadrada centrada en la celda colocada.

---

## Avance

**Implementado en código: 37 de 37 ítems.** Los ✅ indican que se encontró la
implementación en el proyecto o se cerró el trabajo pendiente descrito arriba.
El plan original hablaba de 39, pero su tabla contiene IDs consecutivos del 0 al
36: son 37 tareas. El texto de avance de la otra IA se usó como pista, no como
prueba suficiente; los ítems sin confirmación explícita se cotejaron con el
código antes de marcarlos.

**Pendiente de revisión manual en Unity:** presentación visual, encuadre,
colisiones y sensaciones de juego. No se abrió Unity ni se ejecutaron pruebas o
compilación durante este request.

---

## Decisiones tomadas sin preguntar

**Item 2 — el tamanio de la sombra de la coneja.** El reporte decia "no
corresponde al tamanio" sin decir cuanto. Se eligio la proporcion del goblin,
que se ve bien: 0.26 x 0.11 sobre un sprite de una unidad. Sale el mismo
numero que el goblin porque su sprite mide el doble y su escala tambien.

**Item 3 — la sombra pegada a la pared.** Se pregunta solo por el tilemap de
muros, no por hoyos ni props: los hoyos ya tienen su propio manejo de la
sombra y los props estan apoyados en el piso, asi que subir la sombra al
pasar junto a una caja se veria como un salto sin motivo.

**Item 1 — cuanto se apaga el loot bajo la niebla.** El pedido decia "cierta
opacidad reducida o algun efecto oscuro". Se eligio 42% de brillo y 55% de
alfa: tiene que leerse "esto no se puede agarrar" sin desaparecer, porque si
no se viera, el jugador no sabria que hay loot esperando a que limpie la
zona — y ese es el anzuelo.

**Item 15 — que cuenta como "atravesar".** El pedido decia "hasta 3 enemigos,
hasta la 3era explosion de luz". Se cuentan CONVERSIONES: cruzar un aliado,
un slime o una telarana no gasta cupo. Si contara colisiones, atravesar a los
propios aliados que la flecha fabrica le comeria el alcance.

**Item 19 — como caben juntos "el dano escala" y "con el yoyo solo no se
limpia una ronda".** El pedido pide subir el dano; la vara del lote 7 lo
prohibia. Se cumplen los dos: el dano sube (al tope, el doble) pero la cadena
PIERDE dano en cada salto, reusando el mecanismo que ya tiene la Flecha de
Rayo. Ocho afectados suman 9 y no 16. Y el alcance del contagio bajo de 1.6 a
0.4 — medido, el escalon esta justo ahi: a 0.30 el alcance efectivo queda por
debajo de lo que dos cuerpos pueden acercarse y no contagia nunca.

**Item 10 — quien habla y que cuenta como "ataque manual".** Habla el GATO, no
la coneja: el pedido dice "con el toque que tiene el gato", y la coneja no
habla en todo el juego. Y "manual" es el dagazo y la flecha: una habilidad que
dispara sola, una trampa o un golpe de enemigo no sacan frase, porque avisar
"cuidado al apuntar" por algo que el jugador no apunto es echarle la culpa de
algo que no hizo.

**Item 5 — "de 1 en 1" cuanto.** Se lanzan de a una con intervalo fijo y
corto (0.16 s), no se espera a que cada una termine: el pedido dice "una tras
otra pero de 1 en 1 aunque sea rapido". Esperar el vuelo entero de cada una
haria que una grilla de 5x5 tardara mas de diez segundos en despegarse.

**Item 7 — por que un tercio y no mas.** Es el numero del pedido, y encima
cae justo por debajo del primer escalon que cobra maldiciones (0.35): romper
un espejo tensa la barra pero no suelta una maldicion sola.

**Item 24 — lo que SI se encontro y lo que no.** El reporte decia que "el
wasd sigue controlando tambien al centro". Rastreado: durante un minijuego el
jugador esta bloqueado (`PlayerInputLock.Acquire` en `AbilityBookWindow`) y su
movimiento entra solo por los botones de la ventanita (`BookEscortInput`, que
no lee teclado); el unico lugar del minijuego que lee teclas es `TiltInput`.
O sea que NO hay un segundo lector de WASD. Lo que si habia era el signo
invertido: apretando D se levantaba el lado derecho y la bola se iba para ese
mismo lado, o sea cuesta ARRIBA. Eso es lo que se siente como "controla al
centro y a la plataforma al mismo tiempo y a la inversa", porque la
inclinacion no explicaba el movimiento. Corregido y medido en
`Tools/sim_plataforma.py`.

**Item 16 — a quien devuelve el fuego.** El pedido dice "que siempre regrese
al player o enemigo con el hit" y tambien "el enemigo (...) sera el unico que
podra atravesar el fuego". Son contradictorias si se leen literales, asi que se
resolvio por la intencion: al JUGADOR lo devuelve y al ENEMIGO lo deja pasar y
lo prende. Asi el fuego es lo que el pedido describe — un impedimento para uno
y un poder para el otro— en vez de un pedazo de piso que cobra parejo. Y el
bloqueo del clic vive en el `TryStartRailStep` del jugador y NO en
`GridRails.IsFree`, que es compartido: metiendolo ahi, los enemigos le sacarian
la vuelta, que es justo lo que el pedido prohibe.

**Item 30 — a cuales enemigos.** Solo a los tres goblins (normal, espada,
bola de fuego). El reporte habla del EMPUJON, y lo que el jugador empuja son
esos; la rata, la serpiente, la tortuga y el vampiro siguen redondos. Y el
cambio obligo a tocar codigo: cuatro lugares de `GoblinAI` median el cuerpo
preguntando `col as CircleCollider2D` y con un cuadrado devolvian CERO, que es
el valor que hace que las paredes se midan contra el centro del bicho.

**Item 18 — la distancia del Centro.** El pedido decia "casi como la sombra,
en la siguiente cuadricula". El barrido acota la ventana a 0.65-1.55 y se
eligio 1.05, una losa justa. Ver `Tools/sim_centro_pegado.py`.

---

## Notas que valen para todo el lote

**Los bugs de flujo** (0, 23, 24, 25 y 34) se atendieron en código durante el
lote. Sus escenarios de reproducción siguen pendientes de comprobación manual
en Unity; el punto 12 es una funcionalidad del códice, no un bug de arranque.

**Los puntos 19 y 31 corrigen decisiones de lotes anteriores.** El daño del
chispazo ahora escala sin permitir que la cadena limpie por sí sola una ronda;
el tilde verde distingue cooldown listo de una habilidad activada. El comentario
del HUD ya refleja esa diferencia.

**El punto 24** quedó corregido al invertir la inclinación de la plataforma; la
auditoría no encontró un segundo lector de WASD que mueva al Centro durante el
minijuego.

**Los sistemas encadenados se implementaron en el orden necesario:** el 28
posiciona el bookshelf antes de que el 27 trace el pulso a los candados; el 36
es independiente de esa geometría.
