# Lote 10

Dieciséis pedidos. Los tres primeros ya estaban hechos cuando llegó la lista
completa (se pidieron sueltos un momento antes), así que quedan trece.

**Regla de trabajo:** antes de escribir nada, buscar si el juego ya tiene algo
parecido y reusarlo. Cada ítem termina con `bash Tools/compile.sh` en `OK` y
un simulador con al menos un control que TIENE que fallar.

## Progreso

| # | Ítem | Estado | Notas |
|---|---|---|---|
| L10-01 | Avalancha en todo comienzo de partida | ✅ Hecho | `LevelIntroSequence` la lanza antes del recorrido; `Tools/sim_avalancha_inicio.py`. |
| L10-02 | Martillo como puntero en modo reparación | ✅ Hecho | `RepairCursorFactory`, reusa el martillo del botón; `Tools/sim_martillo_y_fallo.py`. |
| L10-03 | Máximo 3 "¡Falló!" por segundo | ✅ Hecho | Ventana deslizante en `LuckyCatDodge`; mismo simulador. |
| L10-04 | Un solo texto de sombra a la vez | ✅ Hecho | El turno de `MirrorShadePhrases` **existía y nadie lo preguntaba**: esa era la causa. Ahora los dos caminos preguntan, y el del espejo roto gana (puede callar al otro). |
| L10-05 | Vórtice que mata un Slime con loot | ✅ Hecho | Mitad comida, mitad escupida con `SetViolentScatter` + `AllowHoleLoss`. Y el amontonamiento: el derrame usaba un radio de 0.5 con celdas de 1, así que ocho flechas caían en **una** celda; ahora cada objeto toma la suya. |
| L10-06 | Partículas del vórtice giran juntas | ✅ Hecho | Las partículas eran **hijas del vórtice**, que gira: una sola rotación para todas. Se contragira el contenedor y cada una recibe su propia órbita, con el ángulo derivado de la edad. |
| L10-07 | Digestión de los Slimes (+ cantidad y vida) | ✅ Hecho | Digestión por slime (Fácil 15-23s, Normal 10-16s, Difícil 7-11s), más lenta cuanto más lleva (techo 2.2×), reiniciada al dividirse. Vivos 28→21, vida base 10→7. |
| L10-08 | Loot indivisible con inmunidad | ✅ Hecho | Con 1 objeto siempre, con >3 el 30% suelta un tercio. 15 s de inmunidad, y el estómago la respeta al tragar. |
| L10-09 | Flecha vórtice: uno solo, y no la traspasa el Slime | ✅ Hecho | La de Vórtice no perfora ni la traspasa un Slime. Y la fusión perdió la condición de contacto: el segundo viaja hasta el primero, queden donde queden. |
| L10-10 | El vórtice se traga a los congelados | ✅ Hecho | Entrar al vórtice le corta el hielo. En el código el vórtice ya mandaba, pero el bicho se iba con la pose y el tinte puestos. |
| L10-11 | Cámara quieta en el revivir automático | ✅ Hecho | Cámara clavada en un ancla en el punto de muerte, y el cuerpo **vuelve ahí** al terminar el vuelo (en un `finally`): por eso el Gato aparecía arriba. |
| L10-12 | Hover con lo que hace cada interruptor | ✅ Hecho | `Entry.Hint` lo arma cada habilidad, en futuro y según el estado ("Prender tu Sombra" / "Apagar…"). `SwitchHoverRelay` + el tooltip que ya existía. |
| L10-13 | El Centro muere con el jugador si están enlazados | ✅ Hecho | Estalla con su propio reventón, **sin morir**: el Centro en cero es la condición de derrota, así que matarlo haría Game Over en cada muerte enlazada. |
| L10-14 | Banco de monedas del Centro de Tierra | ✅ Hecho | `EnergyCenterBank` + escaneo del Centro + panel en la sección "Los centros" del códice. Guardado en la partida. |
| L10-15 | Quitar la F de trepar paredes | ✅ Hecho | Borrada `WallClimbAbility`. `WallClimbProgress` y el bug siguen; el cartel del hallazgo dejó de prometer una tecla. |
| L10-16 | El yoyo en ataque no recibe golpes ni cae | ✅ Hecho | El hueco perdona **todo** el ataque (antes solo la ida, y en el punto de retorno la velocidad es cero), y no recibe golpes mientras dura. |

---

## L10-04 — Un solo texto de sombra a la vez

> "Evitar que 2 o más sombras generen texto motivando a player a reparar el
> espejo: aunque sean de distinto tipo, no deben generar 2 textos de este tipo
> al mismo tiempo; porque si sombra de espejo roto genera texto al mismo tiempo
> que sombra de espejo reflejado se encíman los textos y 1 queda tapado. Para
> estos casos dar prioridad al texto generado por la sombra del espejo roto."

Hay dos fuentes de frases y se pisan. La regla: uno por vez, y si compiten,
gana el del espejo **roto**.

## L10-05 — Vórtice que mata un Slime con loot

> "Ataque vórtice cuando mate a un slime cargando con loot de player recogido:
> este debe 'comerse el 50%' del loot y el otro 50% lanzarlo expulsado pero de
> forma fuerte alrededor del vórtice: con la posibilidad de perder más loot si
> dicho loot cae en huecos. Además que noto que cuando es mucho el loot que
> cargan y mato muchos slimes con el vórtice, este me deja puños de flechas
> como todas amontonadas giradas de manera distinta pero en la misma cuadrícula
> del piso."

Dos cosas: el reparto mitad y mitad con expulsión violenta, y el defecto de
que el loot cae todo en la misma celda.

## L10-06 — Partículas del vórtice giran juntas

> "Efecto de partículas del vórtice están mal: giran como todas juntas al mismo
> tiempo en vez de sentirse que giran libremente sin depender de la view
> cuadrada."

## L10-07 — Digestión de los Slimes

> "Slimes agregarles digestión: aleatoria en rango dependiendo de la
> dificultad, cada slime tendrá su ratio de digestión donde cada n tiempo
> digerirá 1 item de los que lleva tragados. Este tiempo de digestión también
> aumentará de forma gradual conforme slime tenga mayor cantidad de items en su
> estómago y reiniciando el cooldown de digestión cuando player mata a 1 slime y
> este se divide en 2, los 2 nuevos deben reiniciar el tiempo para la siguiente
> digestión para que no sea tan complicado para el player. Y reducir otra vez en
> 1/4 la cantidad de slimes que la torre genera por huecos. Y además de
> reducirles también en 1/3 su vida base, que se batalla mucho para matarlos."

## L10-08 — Loot indivisible con inmunidad

> "Agregar caso especial cuando slime solo lleva 1 item y es matado dividido en
> 2: actualmente la división del loot se hace equitativa, para estos casos
> indivisibles porque es 1 solo item, el item debe caerse con unos segundos de
> inmunidad contra otros slimes llevándose dicho item; adicional este caso
> especial aplicará también con más de 3 items con el 30% de probabilidad de que
> el slime tire al suelo con la misma inmunidad, el 33% de los items que carga.
> La inmunidad debe tardar algunos 15 segundos para darle tiempo al player de
> recoger."

## L10-09 — Flecha vórtice: uno solo, y no la traspasa el Slime

> "Flecha vórtice únicamente debe generar 1 vórtice a la vez: si golpea a un
> slime que traspasa flechas, esta no debe ser traspasada y explotar en ese
> instante, al igual que las flechas de luz."

## L10-10 — El vórtice se traga a los congelados

> "Vórtices deben afectar también a enemigos congelados por flechas de hielo."

## L10-11 — Cámara quieta en el revivir automático

> "Funciona mal el revivir automático: no debe seguir la cam al player mientras
> player muerto asciende para ser revivido por el gato, la cam debe pausarse
> donde murió porque ahí es donde gato lo va a respawnear. Además debido a este
> bug gato respawnea a veces arriba (debido al recorrido que hace el player
> muerto)."

Es el `FloatCorpseAway` del Renacer Automático: el cuerpo sube y la cámara lo
sigue, así que el punto de reaparición se calcula arriba.

## L10-12 — Hover con lo que hace cada interruptor

> "Habilidades tipo switch on off que den feedback de lo que harán si doy clic
> al hacer hover: Por ejemplo prender tu sombra, activar respawn automático,
> desactivarlo, etc."

## L10-13 — El Centro muere con el jugador si están enlazados

> "Cuando player muera conectado por lazo al centro, el centro también en ese
> momento debe 'morir' estallando en partículas como si lo matara un enemigo,
> para que al revivir al player, el centro también tenga la inmunidad: la
> inmunidad con lazo activo y conectado debe aplicar para ambos."

## L10-14 — Banco de monedas del Centro de Tierra

> "Implementar banco donde player puede retirar monedas: este banco es propiedad
> del primer centro de energía, el de la tierra y debe salir en el libro sección
> del centro y ahí saldrán la cantidad de energía acumulada que player puede
> cobrar cuando quiera, aquí mismo player podrá decidir cuánta cantidad de
> monedas debe ser absorbida por el centro de energía: si pone 30% lo que
> significa es que cada moneda que colisione con el centro tendrá un 30% de
> probabilidades de caer al banco. Un máximo del 100% incluso, ya que no
> significa que todo va para el centro, sino las monedas que este toca."

## L10-15 — Quitar la F de trepar paredes

> "Quitar lo de F para trepar paredes, que solo se puedan trepar con bugs"

## L10-16 — El yoyo en ataque no recibe golpes ni cae

> "Cuando yoyo esté con el ataque en curso: no debe poder recibir golpes porque
> se supone que va rápido el centro, ni caer en huecos aun cuando la velocidad
> del yoyo es 0 porque está por regresarse al player."

---

## Decisiones tomadas sin preguntar

| Ítem | Duda | Qué se decidió |
|---|---|---|
| L10-09 | "Un solo vórtice a la vez" choca con la fusión que se pidió un momento antes: si el arco es la única fuente, con uno solo la fusión nunca pasaría. | Se leyó como **estado final**: el segundo vórtice nace, viaja hasta el primero y se funden. Queda uno solo, y la animación de fusión que se pidió sigue siendo la que lo cuenta. |
| L10-13 | "El centro también debe morir" — matarlo de verdad termina la partida. | Solo el estallido. La palabra venía entrecomillada en el pedido y la inmunidad compartida, que es lo que el pedido persigue, ya existía. |
| L10-12 | La tecla del panel de objetivos chocaba con Tab. | El panel se mudó a **O**; Tab es de combate y se usa mucho más seguido. No había ningún cartel anunciando la tecla vieja. |
| L10-07 | "Reducir en 1/3 la vida base" baja también el tamaño, porque sale de la vida. | Se dejó: el que aguanta menos también se ve menos imponente. |
