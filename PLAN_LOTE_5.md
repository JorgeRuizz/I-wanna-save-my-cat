# Lote 5 — HECHO

**Los 16 puntos están implementados y compilan.** Nada se ha visto corriendo
en Unity: todo lo visual queda pendiente de confirmar ahí.

Simuladores nuevos de este lote, todos con su control que falla:
`sim_libro_lazo.py`, `sim_campana.py`, `sim_probabilidades.py`,
`sim_yoyo.py`.

Dos cosas que NO salieron como decía el plan, y están explicadas en su punto:

- **6** — `ArcaneAura.RingBurstUi` no servía: su `Update` repinta cada
  partícula de morado y se come el color que se le pasa. El estallido dorado
  es `BellBurst`, aparte.
- **16** — un círculo ENTERO alrededor del jugador no entra en las 5 losas de
  cuerda (son 11 de recorrido). Quedó en media vuelta larga, 178 grados.

---


**Solo lo que falta.** Nada de lo que ya está hecho entra acá; el registro del
lote anterior vive en `PLAN_LOTE_4.md` y no hace falta volver a abrirlo.

Los 16 pedidos están **en el orden en que los diste y con tus palabras**. Tres
pendientes que arrastraba el lote anterior se fusionaron adentro del pedido
nuevo que les corresponde — están marcados **[+ARRASTRE]** en el índice y
dentro de su punto.

Reglas de siempre: reusar antes que escribir, español neutro de México en los
textos del juego, simulador con control que debe FALLAR, `bash
Tools/compile.sh`, nada de balance a ojo, Unity no se abre desde acá.

## Índice

| # | Pendiente | |
|---|-----------|---|
| 1 | El mensaje de la tensión se encima a las alertas de la animación de cámara | |
| 2 | El conejo debe pasar por debajo del jugador | |
| 3 | "Se necesita el Centro de Energía" sale encima del menú de pausa | |
| 4 | El rayo del lazo se traba cuando el Centro entra al minijuego | |
| 5 | Cuatro botones de movimiento en la preview del minijuego | |
| 6 | Ocultar alertas con minijuego abierto + partículas de la campana | **[+ARRASTRE]** |
| 7 | Aliados de luz fuera de las paredes, y monedas dentro de paredes | |
| 8 | La Calavera flota: T-pose en vez de mover los pies | |
| 9 | Un bug me revivió invisible | |
| 10 | Las maldiciones como cartas | |
| 11 | La sombra del Centro es apenas una manchita | **[+ARRASTRE]** |
| 12 | Bajar a la mitad los escarabajos que desertan de la horda | **[+ARRASTRE]** |
| 13 | Partículas "Z" moradas desde el suelo al golpe morado de la Grieta | |
| 14 | La curación del lazo solo con Grietas, y sube el HP máximo | |
| 15 | La flecha de vórtice no mata slimes ni escarabajos (+ rediseño) | |
| 16 | El golpe al Centro con el lazo sale como yo-yo | |

---

## 1 · El mensaje de la tensión se encima a las alertas de la cámara

> La explicación debe salir hasta que se termine la animación de cámara y
> cuando enfoque al jugador, cuidando que no se encime a los mensajes de
> explicación de la animación de cámara, y hasta la elección de dificultad y
> de forma de caminar, que es cuando realmente inicia el nivel.

Las cuatro condiciones, en orden: termina la animación de cámara → la cámara
ya enfoca al jugador → no queda ningún cartel de la animación → ya se eligió
**dificultad** y **forma de caminar**.

- **Archivos:** `StaticPullAbility.cs`, `PlayerProgress.cs`.
- **Reusa:** `PlayerProgress.LassoTensionExplained` ya existe y es por partida;
  falta nada más la condición de *cuándo*.
- **A confirmar con vos:** si alguna de las dos elecciones puede no aparecer en
  ciertas partidas, el aviso no saldría nunca. Pienso ponerle un tope de
  tiempo por las dudas, salvo que digas otra cosa.

## 2 · El conejo debe pasar por debajo del jugador

> Al caminar brincando, si coincide con el jugador le pasa brincando por
> encima en el mismo piso, entonces no tiene sentido la profundidad. El conejo
> es chiquito, siempre va por debajo.

- **Archivos:** `EasterRabbit.cs`.
- **Ojo:** ya está en `GroundDepth.GroundOrder - 1`, o sea que **el número no
  es el problema**. Hay que encontrar qué lo sube: el salto mueve el hijo
  `visual`, el `spriteSortPoint = Pivot`, o la `BarraAliado` que le cuelga.
  Mover el número otra vez sin encontrar la causa es el error a no repetir.

## 3 · "Se necesita el Centro de Energía" sale encima del menú de pausa

- **Archivos:** `KnowledgeBookPickup.cs`.
- **Reusa:** `FullScreenPanels.AnyOpen` (ya sabe si el menú está abierto) y
  `TopmostCanvas.Order`.

## 4 · El rayo del lazo se traba cuando el Centro entra al minijuego

Son cuatro cosas de un mismo pedido:

> a) Aparece el rayo trabado en la última posición del jugador, pero el
> jugador puede moverse por golpes o temas de gameplay: el rayo debería
> perseguir siempre al jugador, conectando el libro del minijuego con él, así
> como antes se conectaba con el Centro.
>
> b) La animación del rayo no debería detenerse: debe seguir animada como
> electricidad zigzagueando igual que en el gameplay.
>
> c) Hay una mecánica que siempre devuelve al jugador centrado al libro: eso
> hay que quitarlo. Si recibe un golpe o cualquier factor lo mueve, ese
> movimiento debe conservarse.
>
> d) El rango que va a tener el jugador para alejarse del libro antes de que
> se cierre el minijuego será **el mismo rango del lazo**; cuando se rompa el
> lazo con el minijuego abierto, este debe pausarse y cerrarse para reanudar.

- **Archivos:** `StaticPullAbility.cs`, `LassoBond.cs`, los cinco
  `*MiniGame.cs`, `MiniGameButton.cs`.
- **No es tarea nueva:** el lote 4 ya la intentó (su tarea C5, "el lazo también
  sale del libro") y quedó a medias — por eso el rayo aparece pero congelado.
  Abrir primero `FinishYoYo` / `bookReadingAbsorbed`.
- **Reusa:** el generador de zigzag del lazo normal; el rango del lazo que ya
  existe (no copiar el número); el pausar/reanudar que los minijuegos ya
  tienen por el botón PAUSAR.
- **Trampa conocida:** el minijuego corre en cámara lenta. Si el zigzag usa
  `Time.deltaTime` escalado se va a ver congelado igual.

## 5 · Cuatro botones de movimiento en la preview del minijuego

> En la preview cam del gameplay, cuando se tiene minijuego abierto, poner 4
> botones de movimiento (flechas en las 4 direcciones) donde se podrá mover al
> jugador aun estando en cámara lenta, para poder esquivar ataques mientras se
> juega al minijuego sin tener que pausarlo.

- Botones de interfaz, no teclas: el teclado lo está usando el minijuego.
- Respeta `GridPathfinder.IsWalkableWorld` y el modo de caminar elegido.

## 6 · Ocultar alertas con minijuego abierto, y las partículas de la campana **[+ARRASTRE]**

> Cuando se tiene minijuego abierto hay que ocultar mensajes de alerta que
> salen en ese gameplay fuera del minijuego: por ejemplo la ventana para
> adelantar la siguiente ronda tocando el botón de campana.
>
> Además al botón de campana hay que ponerle partículas doradas
> semitransparentes en forma de campana explotando desde la campana en el HUD
> al darle clic; en ese momento se quita la ventana y se quedan las partículas
> terminando su animación. Que sea una explosión fuerte lanzando partículas en
> forma de campana, rotando y a mucha velocidad en línea recta a todas
> direcciones en 360 grados, simulando que es el sonido que viaja en línea
> recta en todas direcciones, y al mismo tiempo haciendo ondas sobre esa recta.

**[+ARRASTRE del lote anterior]** — va en el mismo toque porque es el mismo
botón: *"este botón de campana no parece botón"*. Borde, etiqueta y un pulso
que lo señale.

- **Archivos:** `RoundManager.cs`, `ArcaneAura.cs`, `GameplayHudHider.cs`.
- **Reusa:**
  - `ArcaneAura.RingBurstUi(frame, count, tint, speed)` **ya está escrito y
    compila, nunca se conectó**. Si le falta la ondulación, agregarla ahí
    adentro, no hacer un segundo sistema.
  - El latido de `MirrorRepairHud.TickCallPulse` para que parezca botón —
    mismo problema ya resuelto.
  - `GameplayHudHider` **con su token de dueño**: ya lo usan dos sistemas, un
    tercero sin token lo rompe.

## 7 · Aliados de luz fuera de las paredes, y monedas dentro de paredes

> Cuidar que aliados convertidos por luz no puedan estar fuera de las paredes
> afuera del mapa: un bug sacó escarabajos convertidos afuera de paredes y los
> enemigos querían darles focus y se quedaban queriendo caminar atravesando la
> pared. Adicional, cuidar también que las monedas que explotan del jugador
> cuando muere tampoco puedan caer dentro de paredes — no caen en las afueras,
> pero sí en paredes.

Dos cosas en el aliado: que **no pueda quedar ahí**, y que un objetivo
inalcanzable **no trabe** al que lo persigue.

- **Reusa:** `GridPathfinder.IsWalkableWorld` y
  `GridPathfinder.FindNearestWalkable` — el embudo que ya decide esto para
  todo lo demás.

## 8 · La Calavera flota: T-pose en vez de mover los pies

> Va flotando y con perspectiva de profundidad siempre por encima de otros
> enemigos, pues es más grande y flota; entonces no es necesario que vaya
> moviendo los pies. Mejor que esté en T-pose con los brazos estirados y los
> pies derechos, con animación de flotar algunos píxeles alrededor de la
> posición donde está, tanto arriba y abajo como izquierda y derecha, para
> darle más efecto de flotar sin que parezca tan estático el movimiento.

- **Reusa:** `SkullSpriteFactory` y `Tools/sim_calavera.py`, que ya existen.
- **Verificación:** render PIL al tamaño real, como se hizo con el librero.

## 9 · Un bug me revivió invisible

> Hasta pausar volvió el sprite del jugador.

Que vuelva al pausar es **la pista**: algo del menú reactiva el renderer, así
que el culpable es quien lo apagó y no lo volvió a prender. Candidatos: el
parpadeo de inmunidad, la animación de muerte, `GameplayHudHider`.

## 10 · Las maldiciones como cartas

> Diseñar las maldiciones tipo cartas, con sprites básicos de estilo oscuro y
> morado. Cada maldición incluye título, ícono de la maldición y texto que
> explica a resumidas cuentas la maldición que recibió. Esta carta misma es la
> que tiene el timer de cuánto tiempo resta a la maldición. Actualmente ya
> existe este timer y la ventana de título de la maldición: hay que
> combinarlos en una sola carta con diseño bonito como carta de juego, y
> adicionando lo que pedí.

- **Archivos:** `RiftCurse.cs`, el cartel de título y el timer (hoy sueltos),
  `AbilityCardFactory.cs`.
- **Reusa:** `AbilityCardFactory` — las cartas verticales ya existen con marco,
  franjas e `InkOver`. Una maldición es una carta más, con paleta morada en
  vez del color de familia. **No escribir una segunda fábrica de cartas.**

## 11 · La sombra del Centro es apenas una manchita **[+ARRASTRE]**

> Al Centro de Energía ahora no se le mira la sombra, apenas una manchita que
> no representa bien el tamaño del sprite del mundo. Debe estar un poco más
> abajo o más grandecita, por poquitos píxeles.

**[+ARRASTRE del lote anterior]** — la otra mitad de las sombras: *"cuando el
jugador cae a un hueco, hay que desaparecer la sombra"*.
`EnergyCenterEffects.UpdateHoleFall` ya hace exactamente eso con la sombra del
Centro y tiene el comentario que explica por qué; es copiar ese
comportamiento al jugador.

## 12 · Bajar a la mitad los escarabajos que desertan de la horda **[+ARRASTRE]**

> Bajar a la mitad la probabilidad actual de que escarabajos de una horda
> decidan convertirse en enemigos del jugador con HP y atacarlo directamente
> fuera de la horda.

El valor está puesto en el lote 4, tarea A3. Es bajarlo, no rehacerlo.

**[+ARRASTRE del lote anterior]**, la otra perilla de probabilidad: *"los
drops de flechas, cambiar las probabilidades equitativas a darle el doble de
probabilidad a un tipo de flecha que ya se tiene"*.

- **Reusa:** `Tools/sim_grieta_escarabajos.py` y `Tools/sim_flechas.py`, que ya
  miden estas dos cosas. Se barren con simulador, no se eligen a ojo.

## 13 · Partículas "Z" moradas desde el suelo

> Cuando la Grieta golpea al jugador con el ataque morado que dispara a todas
> direcciones y rebota en pared, salen partículas moradas como que el jugador
> está bajo una maldición. A esas partículas hay que agregarles también
> partículas saliendo del suelo: "Z" en forma de "Z", giradas de diferente
> forma, flotando hacia arriba y desapareciendo en el acto. Moradas también.

- **Reusa:** el emisor de las partículas moradas que ya salen en ese golpe —
  agregarle la variante "Z", no un emisor nuevo.

## 14 · La curación del lazo solo con Grietas, y sube el HP máximo

> La habilidad del lazo magnético solo debe activar la ayuda de HP en rango que
> cura al jugador y al Centro cuando exista en juego al menos 1 Grieta; de lo
> contrario la curación debe parar. Esto debido a la nueva adición: además de
> curar la vida actual, cada curación subirá por +1 el HP máximo del jugador y
> del Centro.

- **Reusa:** el pulso que ya existe (`LassoBond.HealInterval`, 60 s) y el
  conteo de Grietas vivas que ya debe existir para las alertas.
- **Ojo:** el HP máximo es progreso. Hay que decidir si entra en el guardado
  (`StaticFieldDump` captura estáticos públicos).

## 15 · La flecha de vórtice no mata slimes ni escarabajos

> O sí los mata, porque se quedan bug pequeños y sin moverse, con su HP, y no
> los puedo matar de ninguna forma — y sí debería. Adicional, actualizar la
> animación: en vez de un vórtice girando como agujero negro, que sea un
> portal morado tipo la Grieta del enemigo, pero con animación succionando al
> centro directamente.

**Primero el bug, después el dibujo.** Hay que encontrar en qué estado quedan
antes de tocar el daño.

- **Reusa (para el dibujo):** `RiftSpriteFactory` — el morado y la forma de la
  Grieta ya están dibujados.

## 16 · El golpe al Centro con el lazo sale como yo-yo

> Cada golpe que le doy al Centro de Energía, si se tiene activa la habilidad
> del lazo magnético, debería ser como si la daga lo golpeara a toda velocidad
> en línea recta y al mismo tiempo en dirección al dagazo, para dar un efecto
> de yo-yo: que al mismo tiempo que avanza en línea recta, también intente dar
> un círculo sobre el jugador, mientras al mismo tiempo este se cierra
> volviendo al jugador y terminando el círculo en ese punto.
>
> Y ojo que no necesariamente se va a cumplir, porque a veces chocará con
> objetos o con paredes; pero el efecto que busco lograr es que, si no hay
> ningún obstáculo alrededor, el golpe inicial tenga esas variables que
> busquen simular ese movimiento.

- **Reusa:** el YoYo original de donde salió esta habilidad (lote 4, bloque C:
  Estática + YoYo se fusionaron en el Lazo Eléctrico). La curva ya existía
  ahí; esto es recuperarla, no inventarla.
