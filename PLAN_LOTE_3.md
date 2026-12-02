# Lote 3 — tres mecánicas, una por una

Plan de lo que voy a construir, en el orden en que lo voy a construir. Cada
sección dice **qué pediste**, **cómo lo voy a resolver** y **qué supuse yo**
donde el pedido dejaba margen (pediste que no frenara a preguntar, así que
todo lo que faltaba lo decidí y lo dejo anotado acá para que puedas
corregirme después).

---

## Mecánica A — Minijuego 3: plataformas con vida propia y salto por clic

### Lo que pediste

- Que las plataformas **floten**, con un movimiento propio sobre su misma
  posición, como si la gravedad las tironeara.
- Que al pisarlas **giren** en vez de caer derecho hacia abajo, y que el giro
  dependa de **dónde las pisaste**, de **su tamaño** y de **su forma**.
- **Formas geométricas distintas**, que de paso hagan sentir que ahí se
  aprenden matemáticas.
- Cambiar el **bote automático** por un **clic para saltar**, cuando ya
  tengas la respuesta.
- Que el **nivel de la ecuación suba piso a piso**, sin volverse científico:
  cuentas que se puedan hacer de cabeza, para que nadie necesite calculadora.

### Cómo lo voy a resolver

**El flotar.** Cada plataforma guarda su posición de origen y oscila alrededor
de ella con un seno lento, con fase y amplitud propias. Dos cuidados: la
amplitud va en el eje Y y es chica (una fracción de la altura del piso), para
que no cambie si un salto llega o no; y la posición de origen se guarda aparte
para que el vaivén nunca se acumule — el mismo cuidado que ya está anotado en
`ShadowJamEffect`.

**El giro.** Al pisar, la plataforma deja de ser piso y empieza a girar sobre
su centro de masa, cayendo. El sentido y la velocidad salen de una cuenta de
torque simplificada:

```
brazo   = (dónde pisaste) − (centro de la plataforma)
torque  = brazo × peso
inercia = f(tamaño, forma)
giro    = torque / inercia
```

Pisar el centro la hace caer casi plana; pisar una punta la hace voltearse.
Una plataforma grande gira más lento que una chica. Esto es lo que convierte
"la pisé mal" en información y no en mala suerte.

**Las formas.** Cuadrado, triángulo, rombo, hexágono y trapecio, dibujados por
código como todo el arte del proyecto. Cada forma trae su propia inercia (un
triángulo se voltea más fácil que un hexágono), así que la forma **no es
decoración**: es parte de la física y se aprende mirando.

**El salto por clic.** Se va el bote automático. Al aterrizar, el Centro se
queda quieto sobre la plataforma y espera. Un clic salta hacia donde apunta el
ratón. Esto cambia el minijuego de raíz: antes el reloj te empujaba, ahora el
reloj lo llevás vos — pero la plataforma se te está girando debajo, así que
quedarte tampoco es gratis.

**Las ecuaciones.** Una escalera de cinco escalones por piso:

| Piso | Qué sale | Ejemplo |
|---|---|---|
| 1–2 | suma y resta de una cifra | `7 + 5` |
| 3–4 | suma/resta de dos cifras, multiplicación chica | `23 + 18`, `6 × 7` |
| 5–6 | multiplicación de dos cifras por una, división exacta | `14 × 3`, `72 ÷ 8` |
| 7–8 | dos operaciones encadenadas | `6 × 4 − 9` |
| 9+ | paréntesis y cuadrados chicos | `(5 + 3) × 2`, `9²` |

El techo está puesto donde una persona todavía puede resolverlo de cabeza en
el aire. Nada de raíces, decimales ni negativos.

### Lo que supuse

- **El giro arranca al pisar, no al rato.** Pisás, gira; si te quedás, te
  caés con ella. Es lo que le da urgencia al clic.
- **La plataforma correcta también gira.** Si solo giraran las equivocadas, el
  giro sería la respuesta y nadie haría la cuenta.
- **El clic apunta.** Saltar siempre derecho haría imposible elegir carril.

---

## Mecánica B — Minijuego 4: el osu de los botiquines

### Lo que pediste

- Un minijuego nuevo, **suelto**: su libro aparece con un sprite básico, **no**
  entra en el estante de este piso ni en los candados. Se abre, se gana, y
  desbloquea habilidades. Cuando exista el piso 2, se muda.
- Estilo **osu**: agarrás el Centro con clic y lo arrastrás con el ratón hasta
  donde cae lo que tenés que juntar.
- Lo que cae **no son meteoritos**: son **botiquines** — una mochila roja con
  una cruz blanca de 3×3 cuadritos iguales.
- El Centro **sigue al cursor**, y al agarrar un botiquín se activa el **imán**
  que lo atrae.
- El **cursor cambia**: fuera la cruz de puntería, entra una **manita de
  Windows** señalando con el dedo.
- Cada vez **caen más rápido** y **caen más**.
- El Centro juega **contra el tiempo**: sobrevivir un rato **sorteado por
  dificultad**, con **semilla memorizada** para que volver a entrar no te
  regenere una dificultad más fácil.
- Un **veneno verde** le hace daño cada tanto, con partículas, y le baja la
  vida: hay que moverse a juntar botiquines o se pierde y se reinicia desde
  cero.
- También caen **serpientes**, con el sprite y la animación que ya existen,
  más chicas para que entren en el tablero.

### Cómo lo voy a resolver

**Dónde vive.** Índice de juego `3`, fuera de `GamesPerFloor` (que sigue en 3).
Eso es lo que lo deja invisible para los objetivos, el estante y los candados
— que es justo lo pedido — pero `AbilityBookProgress` lo guarda igual, porque
su clave es `piso:juego` y no depende de la cuenta. Mudarlo al piso 2 después
va a ser cambiar un número.

**El tablero.** Mismo armazón que los otros tres: `Show(page, …)` dentro de la
ventana del libro, cámara propia, pausa y sesión guardada.

**El Centro y el cursor.** El Centro persigue la posición del ratón con un
seguimiento suave (no se teletransporta: tiene inercia, y esa inercia es la
dificultad). El cursor pasa a ser una manita dibujada por código mientras el
minijuego está abierto, y vuelve a la cruz al cerrarse.

**Los botiquines.** Mochila roja con la cruz blanca de 3×3. Caen desde arriba;
cuando el Centro se acerca lo suficiente, se activa el imán y van solos hacia
él — igual que el imán del juego grande. Cada uno cura.

**El reloj, el veneno y la semilla.** La duración sale de un rango por
dificultad y se guarda en la sesión: volver a entrar reanuda **esa** partida,
no sortea otra. El veneno pica cada n segundos, suelta partículas verdes y
baja vida; si la vida llega a cero, el intento vuelve a empezar.

**Las serpientes.** `SnakeSpriteFactory` ya existe con sus animaciones; caen
desde arriba a escala reducida y hacen daño al tocar.

### Lo que supuse

- **Básico quiere decir jugable, no un esqueleto.** Lo dejo terminado y
  funcional; lo "provisional" es dónde vive, no qué hace.
- **El libro no se puede recoger ni guardar** en el estante — aparece suelto en
  el piso y se abre ahí mismo.
- **Las serpientes no se pueden matar** dentro del minijuego: son obstáculos,
  no enemigos. Meter combate adentro sería otro minijuego.

---

## Mecánica C — El conejo de Pascua

### Lo que pediste

- **Conejos blancos**, no interactuables, cada uno apostado junto a **un huevo
  al azar** (no todos los huevos tienen conejo).
- Arrancan a correr **cuando entran en la vista de la cámara**.
- Si el jugador no se detiene, la animación se **sincroniza con su velocidad
  máxima**, porque el conejo **siempre** se esfuma: tiene que dar la ilusión de
  que se fundió con el huevo que ahora quedó a la vista.
- El jugador **nunca** lo alcanza ni lo ve chocar con el huevo.
- El conejo **siempre** es más rápido.
- Empieza a correr a una **distancia sorteada** en celdas, para verlo correr
  desde lejos y desde cerca.

### Cómo lo voy a resolver

**Quién lleva conejo.** Al repartir los huevos, una fracción se lleva uno. El
conejo se para a unas celdas del huevo, quieto, mirando.

**El disparo.** Cuando el conejo entra en el encuadre de la cámara y el jugador
está a menos de la distancia sorteada, arranca. Esa distancia se sortea por
conejo para que no todos arranquen a la misma.

**La velocidad.** Siempre `velocidad del jugador × 1.35`, leída en el momento
—no un número fijo— para que comprar velocidad no te deje alcanzarlo nunca. La
animación de patas se escala con esa velocidad, así que corre "de verdad".

**La desaparición.** Corre alejándose hasta salir del encuadre o hasta cruzar
una distancia mínima, y ahí se desvanece en un parpadeo corto. Nunca toca el
huevo y nunca se lo ve desaparecer de cerca: si el jugador se le acerca
demasiado, el conejo se esfuma antes.

**El sprite.** Conejo blanco dibujado por código, con frames de quieto y de
carrera.

### Lo que supuse

- **Uno por huevo como mucho**, y no más de unos pocos por piso: la gracia es
  que sea raro.
- **No deja nada ni da nada.** Es puro adorno narrativo, y lo que "da" es la
  pista de que ahí hay un huevo.
- **Atraviesa paredes si hace falta.** Es una ilusión, no una criatura: que se
  trabe contra una esquina rompería el efecto entero.

---

## Orden de trabajo

1. Mecánica A (minijuego 3) — es la más acotada y toca un archivo que ya
   existe.
2. Mecánica C (conejo) — autocontenida, no toca nada de lo anterior.
3. Mecánica B (minijuego 4) — la más grande; va última para que lo de arriba
   ya esté cerrado.

Cada una: implementar → compilar → simulador con controles que tienen que
fallar → seguir. El barrido completo de simuladores tarda más de ocho
minutos, así que corro los que tocan lo que cambié y dejo el barrido
completo para el final.

---

# Lo que pasó al construirlo

Escrito después, con lo que las mediciones y los renders cambiaron del plan.
Las tres mecánicas están completas y compilando.

## Mecánica A — la torre

Hecho: plataformas que flotan, vuelco por torque al pisar, cinco figuras
geométricas con inercias distintas, salto por clic apuntado y la escalera de
cinco niveles de ecuaciones.

**Dos números que el plan tenía mal y midiendo se vieron:**

- **El piso vertical del salto.** Lo puse en 0.82 por intuición. Medido, el
  salto más tumbado llega a 4.17 de alto contra los 4.91 que hay que superar
  — la torre quedaba **ingañable** apuntando de lado, sin ninguna pista de
  por qué. Subido a 0.92: apex 5.25 y todavía cruza el peor hueco (5.61
  contra 4.80).
- **El vuelco era una trampa sin salida.** Con los primeros valores, pisar el
  borde justo de un triángulo en Difícil daba **0.11 segundos** antes de
  darse vuelta: menos que el tiempo de reacción de una persona. Rebalanceado,
  el abanico va de 0.41 s (lo peor) a 11 s (lo mejor).

Y hubo que estrechar el abanico de inercias entre figuras por lo mismo: con
el rango ancho, la figura no se diferenciaba — decidía la partida sola.

## Mecánica C — el conejo

Hecho tal cual el plan. El sprite necesitó dos pasadas: la cola era un
cuadrado despegado del cuerpo que se leía como una caja blanca colgando, y
las patas de carrera desaparecían a tamaño real. Y un error mío que el
render no mostraba: usé `0` como relleno en una pose de patas, y cero es una
coordenada válida — dibujaba una pata suelta pegada al borde del cuadro.

## Mecánica B — la cura que cae

Hecho: arena propia, Centro con inercia siguiendo al cursor, botiquines con
imán, veneno, serpientes que caen, duración sorteada por dificultad con la
semilla guardada, y la manita de cursor que entra al abrir y vuelve por los
cuatro caminos de salida.

Dos cosas que decidí sobre la marcha:

- **Su libro tiene portada propia** (cruz blanca sobre cuero rojo). Caía en
  el `default` de la fábrica de portadas y salía con la de la torre: dos
  libros idénticos en el mismo piso.
- **Su ficha pisa la meta por defecto.** El texto común promete la clave de
  un candado de color, y en este sería mentira — no abre ninguno.

El cursor también necesitó una segunda pasada: la primera mano tenía el dedo
de un píxel y el puño rectangular, y se leía como un mitón sosteniendo un
palo.

## Lo que no pude verificar

Nada de esto se vio corriendo en Unity. Lo que está medido son las reglas y
la física (en los simuladores) y los sprites (en renders de PIL). Quedan
para ver en pantalla: cómo se siente el vuelco de verdad, si la lluvia de
botiquines satura, y si el conejo se lee como una aparición o como un bicho.
