## Tarea before to start
readme: antes en el promt te mencioné 9 tareas, se actualizaron a 11, termina las 11 con las instrucciones específicas que antes te compartí: para hacerlas de 1 en 1 pero sin mi necesaria autorización.


## Tarea 1 — Ocultar HUD al abrir minijuego

Al abrir un minijuego, ocultar temporalmente la interfaz del gameplay para que el jugador pueda concentrarse en el minijuego.

### Comportamiento
- Ocultar el menú, tienda, barras de HP y los demás elementos del HUD correspondientes al gameplay.
- Conservar visibles el preview, la interfaz y los controles propios del minijuego.
- El mundo del juego puede continuar activo mientras se juega el minijuego.
- El jugador debe seguir pudiendo recibir daño durante este tiempo.
- Al cerrar el minijuego, restaurar el HUD del gameplay a su estado anterior.

### Instrucciones
- Inspeccionar cómo se abre y cierra actualmente cada minijuego y cómo se administra la visibilidad del HUD.
- Identificar los elementos pertenecientes al gameplay y diferenciarlos de los controles propios del minijuego.
- Evitar ocultar elementos necesarios para jugar el minijuego.
- Asegurar que la restauración funcione correctamente al cerrar el minijuego, sin duplicar elementos ni dejar componentes ocultos.
- No pausar el mundo ni modificar el sistema de daño del jugador.

### Criterios de aceptación
- Al abrir un minijuego desaparecen los elementos del HUD del gameplay.
- El preview y los controles del minijuego permanecen visibles.
- El mundo continúa activo y el jugador puede recibir daño.
- Al cerrar el minijuego, el HUD vuelve a mostrarse correctamente.


## Tarea 2 — Ayudas y checkpoints de minijuegos

dependencias importantes: inventario real de flechas de luz, persistencia de los huecos, respawn, movimiento del centro y estados de los minijuegos. Conviene que inspecciones esos sistemas antes de tocar el código.

Implementar un sistema de ayuda por intentos fallidos y checkpoints que permita al jugador reducir la dificultad de los minijuegos o recuperar el avance mediante energía o flechas de luz.

### 1. Ayuda después de intentos fallidos
- Después de 10 intentos fallidos, mostrar un diálogo que ofrezca al jugador la posibilidad de bajar la dificultad.
- El diálogo debe aparecer sin pausar el minijuego ni detener el mundo.
- Incluir tres frases motivacionales que puedan mostrarse durante este sistema.
- Inspeccionar cómo se contabilizan actualmente los intentos fallidos para evitar conteos duplicados o incorrectos.

### 2. Distribución de checkpoints

La cantidad y el costo de los checkpoints dependen de la dificultad:

- **Difícil:** 1 checkpoint, ubicado aproximadamente a mitad del recorrido y con costo elevado.
- **Normal:** 3 checkpoints, distribuidos aproximadamente cada tercio del recorrido y con costo medio.
- **Fácil:** 4 checkpoints, distribuidos a lo largo del recorrido y con costos bajos.

Los checkpoints deben tener costos progresivos según su ubicación: cuanto más adelante se encuentre el checkpoint, más caro debe ser activarlo.

### 3. Métodos de activación

El jugador puede elegir entre dos métodos de pago:

**A. Energía (monedas)**
- Pagar el costo correspondiente en energía para activar el checkpoint.
- Una vez confirmado el pago, iniciar automáticamente la secuencia de activación y modificación del escenario.
- No exigir puntería ni consumir flechas de luz.

**B. Flechas de luz**
- El jugador debe utilizar una flecha de luz de su inventario real y acertar al objetivo correspondiente.
- La flecha se consume aunque el jugador falle.
- Si falla, no se activa el checkpoint.
- Una vez elegido este método, no se puede cambiar al pago con energía ni alternar entre métodos para ese checkpoint.
- Validar la cantidad disponible de flechas antes de permitir el intento.

### 4. Activación visual y desplazamiento del checkpoint

Al activarse un checkpoint:
- El centro debe electrificarse de manera controlada y recibir un impulso que lo desplace cierta cantidad de losas según la dificultad.
- Priorizar que el centro termine sobre una losa con piso y no sobre un hueco.
- La cantidad de losas que se convertirán en huecos debe variar según la dificultad.
- La modificación debe afectar tanto el pasillo que queda detrás del jugador como el que tiene delante, tomando como referencia la dirección de avance.
- La única losa que debe permanecer como superficie segura en esa zona es aquella donde se encuentra el checkpoint.

**Cuando se utiliza energía:**
- Después de confirmar el pago, iniciar automáticamente la secuencia.
- Las losas y pisos de atrás deben comenzar a caer de una en una.
- La caída debe detenerse al llegar a la posición del checkpoint.

**Cuando se utilizan flechas de luz:**
- Si el jugador acierta, reproducir primero la animación del checkpoint encendiéndose.
- Tres segundos después, atraer al jugador hacia el checkpoint como si este lo jalara mediante un efecto magnético.
- Durante la secuencia, hacer que los rayos impulsen al jugador mientras el suelo se transforma en huecos.
- Hacer aparecer nuevamente los pisos y las losas hacia adelante, en dirección al avance del jugador.
- Si el jugador eligió este método, mostrar después un diálogo donde el personaje exprese confusión y comente que aparentemente necesita puntería para pagar de esa manera.

### 5. Recuperación y persistencia del escenario

El estado de los checkpoints y las modificaciones del suelo deben conservarse correctamente al morir y reaparecer.

- Si el jugador activa un checkpoint y posteriormente muere, el suelo de atrás debe continuar siendo un hueco al reaparecer.
- El piso de adelante debe volver a aparecer para permitir que el jugador continúe desde el checkpoint.
- No reconstruir el camino anterior: el jugador debe entender visualmente que ya no puede regresar y que debe avanzar.
- Esta regla debe aplicarse independientemente de si el checkpoint fue activado mediante energía o flechas de luz.
- Evitar que el respawn genere estados contradictorios entre la posición del jugador, el checkpoint y las losas.

### 6. Agotamiento de flechas de luz
- Si el jugador se queda sin flechas de luz y el camino restante no permite avanzar por los huecos del checkpoint, mostrar un menú de Game Over.
- Explicar claramente que no dispone de flechas para continuar.
- Incluir un botón de respawn.
- No permitir que el jugador quede atrapado en un estado sin posibilidad de avanzar y sin una salida clara.

### Instrucciones
- Inspeccionar primero cómo funcionan los minijuegos, sus intentos, dificultades, inventario de flechas, energía, centros, losas, huecos, checkpoints y respawn.
- Identificar las fuentes de verdad de cada sistema antes de implementar.
- Reutilizar los sistemas actuales de pago, consumo de inventario, movimiento y persistencia del escenario.
- Asegurar que los checkpoints guarden su estado y que el respawn reconstruya únicamente las partes del escenario que correspondan.
- Evitar duplicar los sistemas de inventario, energía o generación de losas.
- Implementar el comportamiento de forma compatible con las tres dificultades.
- No modificar minijuegos ajenos ni introducir pausas globales durante los diálogos o animaciones.

### Criterios de aceptación
- Después de 10 intentos fallidos aparece la ayuda para bajar dificultad sin pausar el mundo.
- La cantidad y distribución de checkpoints corresponden a la dificultad.
- Los costos aumentan conforme el checkpoint está más adelante.
- El jugador puede elegir energía o flechas de luz, pero no cambiar de método después de elegir.
- Las flechas se consumen incluso cuando fallan.
- La activación desplaza el centro y modifica los pisos según las reglas indicadas.
- Las secuencias de activación son diferentes según el método de pago.
- Los huecos y pisos se conservan correctamente después de morir y reaparecer.
- Si el jugador se queda sin flechas y no puede continuar, aparece el Game Over correspondiente.



## Tarea 3 — Iconografía de bookshelf y cofre

Actualizar el diseño visual del bookshelf y del cofre desbloqueable para reforzar su identidad futurista, eléctrica y mágica.

### 1. Cofre desbloqueable
- El cofre que se desbloquea al superar la ronda máxima debe tener un diseño futurista, eléctrico y mágico.
- Mantener coherencia visual con los bookshelfs existentes.
- Agregar feedback visual mágico que comunique que el cofre está activo o disponible.
- Incorporar un ojo en su diseño que sugiera consciencia y capacidad de detectar automáticamente cuando el jugador ha alcanzado el logro necesario.
- El ojo debe integrarse visualmente al cofre, no parecer un elemento independiente colocado sin relación.

### 2. Bookshelf
- Actualizar el sprite del bookshelf para incluir un cerebro como elemento visual distintivo.
- Integrarlo con el estilo visual existente del bookshelf.

### Instrucciones
- Inspeccionar los sprites actuales del bookshelf y el cofre, así como sus efectos visuales.
- Revisar los assets relacionados para mantener coherencia de estilo, proporciones y resolución.
- No modificar las condiciones de desbloqueo ni el funcionamiento de estos elementos.
- Limitar los cambios a su representación visual y feedback correspondiente.

### Criterios de aceptación
- El cofre tiene una identidad futurista, eléctrica y mágica.
- Incluye un ojo que comunica consciencia y detección del logro.
- El bookshelf incorpora un cerebro en su sprite.
- Ambos elementos mantienen coherencia visual entre sí y con el arte existente.



## Tarea 4 — Recompensas de habilidades al liberar gatos

Corregir un bug en el sistema de recompensas de habilidades que se activa al liberar gatos.

### Problema actual
El sistema anteriormente funcionaba correctamente, pero actualmente existe un bug que provoca que los gatos dejen de generar ráfagas aleatorias de habilidades como deberían.

Se presentan dos comportamientos incorrectos:
- Pueden pasar varios minutos sin que aparezca ninguna habilidad.
- En otros casos aparecen ráfagas excesivas de 5–6 habilidades.

### Objetivo
Recuperar el comportamiento anterior de recompensas aleatorias, manteniendo las probabilidades, rarezas y progresión que ya estaban implementadas.

### Instrucciones
- Inspeccionar el sistema actual de recompensas al liberar gatos.
- Revisar especialmente probabilidades, temporizadores, condiciones de elegibilidad, cooldowns y límites de generación.
- Identificar qué cambio o condición está provocando que se interrumpa la generación normal o que se acumulen varias recompensas.
- Corregir la causa del bug sin sustituir el sistema existente por uno nuevo.
- Mantener las rarezas, probabilidades y reglas de progresión actuales.
- Evitar modificar recompensas de otras fuentes.

### Criterios de aceptación
- Los gatos vuelven a generar ráfagas aleatorias de habilidades con el comportamiento esperado.
- No existen periodos anormalmente largos sin recompensas por errores de temporización o elegibilidad.
- No se generan ráfagas excesivas de 5–6 habilidades por acumulación o ejecución duplicada.
- Se conservan las probabilidades, rarezas y progresión originales.




## Tarea 5 — Muerte: estallido y pérdida de energía no gastada

Implementar un efecto de expulsión de energía cuando el jugador muere, representando visualmente la pérdida de la energía que todavía no ha utilizado.

### 1. Estallido de energía
- Al morir, expulsar las monedas de energía acumuladas en distintas direcciones desde la posición del jugador.
- La intensidad del estallido debe variar según la dificultad y tener también una variación aleatoria.
- El daño mortal recibido debe influir en la intensidad del estallido, considerando su relación con el HP máximo del jugador.
- Inspeccionar cómo se calcula y registra el daño mortal para utilizar información consistente.

### 2. Comportamiento de las monedas
- Las monedas expulsadas deben tener movimiento físico y poder rebotar contra las paredes.
- Cada rebote debe reducir progresivamente su impulso hasta que pierdan velocidad.
- Algunas monedas pueden salir del mapa y perderse en el vacío.
- La energía que caiga en huecos o fuera de los límites del mapa debe perderse definitivamente.
- No recuperar automáticamente monedas que hayan caído en zonas inválidas.

### Instrucciones
- Inspeccionar primero el sistema de energía, monedas, muerte del jugador, físicas, colisiones y detección de huecos.
- Reutilizar el sistema actual de monedas y recompensas siempre que sea posible.
- Evitar duplicar energía, generar monedas después de la muerte o contabilizar dos veces la misma pérdida.
- Asegurar que la cantidad expulsada corresponda a la energía no gastada del jugador.

### Criterios de aceptación
- Al morir, el jugador expulsa su energía no gastada en distintas direcciones.
- La intensidad responde a la dificultad, variación aleatoria y daño mortal respecto al HP máximo.
- Las monedas rebotan en paredes y pierden impulso progresivamente.
- Las monedas que caen en huecos o salen del mapa se pierden.
- No se generan duplicaciones ni se recupera energía que debería haberse perdido.

### Idea pendiente
Existe una posible interacción con el gato que rescata al jugador cuando cae en un hueco: podría cobrar una cuota aleatoria de energía.

Antes de implementar esa interacción, definir si la cuota se suma al estallido de energía o lo sustituye, para evitar castigar dos veces al jugador por el mismo evento. No implementar todavía una combinación que duplique la pérdida.




## Tarea 6 — Bug de meteorito en minijuego 1

Corregir un bug en el minijuego 1 donde se han producido varios Game Over porque un meteorito impactó en la posición del centro sin que el jugador pudiera ver previamente su caída.

### Objetivo
Asegurar que todo impacto dañino de un meteorito tenga una advertencia visual legible y que la zona anunciada coincida exactamente con la resolución del impacto.

### Instrucciones
- Inspeccionar cómo se selecciona el objetivo del meteorito.
- Revisar la advertencia previa al impacto, su posición, duración y visibilidad.
- Inspeccionar la trayectoria del meteorito y cómo se determina la zona final de colisión.
- Revisar la resolución del daño y las partículas que aparecen durante el impacto.
- Identificar por qué puede ocurrir un impacto en el centro sin que el jugador haya visto una advertencia correspondiente.
- Corregir posibles desincronizaciones entre objetivo, advertencia, trayectoria, colisión y partículas.
- No modificar innecesariamente otros ataques o mecánicas del minijuego.

### Criterios de aceptación
- Todo meteorito que pueda causar daño muestra previamente una advertencia visible y legible.
- La advertencia indica la misma zona donde realmente ocurrirá el impacto.
- La trayectoria y la resolución de colisión coinciden con el objetivo anunciado.
- Las partículas del impacto aparecen en la zona correcta.
- No pueden ocurrir impactos dañinos sin una señal previa correspondiente.





## Tarea 7 — Minijuego 1: recompensas variables con semilla persistente

Ampliar el sistema de recompensas del minijuego 1 para permitir hasta tres unidades de mejora por partida y garantizar que los resultados aleatorios permanezcan guardados mediante una semilla persistente.

### 1. Recompensas variables
Actualmente, el minijuego solo desbloquea una habilidad. Modificarlo para que pueda otorgar hasta tres unidades de mejora, dependiendo de la dificultad.

Las recompensas pueden distribuirse de distintas maneras:
- Tres habilidades diferentes, una unidad de mejora para cada una.
- Dos niveles de una habilidad y uno de otra.
- Tres niveles de una misma habilidad.

Reglas:
- La cantidad y distribución de recompensas deben estar influenciadas por la dificultad.
- Se pueden mejorar habilidades que el jugador ya posee.
- No limitar las recompensas exclusivamente a habilidades nuevas.
- Mantener la compatibilidad con los niveles y límites de mejora de cada habilidad.

### 2. Información previa en el libro
- El libro debe mostrar claramente qué habilidades y mejoras se ganarán al completar el minijuego.
- La información mostrada debe corresponder exactamente al resultado aleatorio guardado.
- No volver a sortear recompensas al abrir o consultar el libro.

### 3. Generación y persistencia de la semilla

La semilla y el resultado de las recompensas deben generarse la primera vez que se inicia un minijuego específico.

Flujo esperado:
1. Cuando el jugador inicia un minijuego por primera vez, comprobar si ya existe una semilla guardada para ese minijuego.
2. Si no existe, generar aleatoriamente las recompensas y la semilla correspondiente.
3. Guardar el resultado de las habilidades que se ganarán junto con la semilla.
4. Si el minijuego vuelve a iniciarse, comprobar si ya existe una semilla guardada.
5. Si existe, recuperar y utilizar exactamente el mismo resultado, sin volver a sortear las habilidades.

La persistencia debe mantenerse aunque el jugador:
- Cambie la dificultad.
- Reinicie el minijuego.
- Salga del minijuego.
- Cierre la partida y vuelva a cargarla.

Cambiar la dificultad no debe regenerar las recompensas una vez que el resultado ya fue establecido para ese minijuego.

### 4. Diseño global del sistema
- Diseñar la solución para que pueda utilizarse posteriormente en otros bookshelfs y minijuegos.
- No implementar una solución exclusiva y difícil de reutilizar para el minijuego 1.
- Cada minijuego debe poder conservar su propio resultado aleatorio persistente.
- Evitar que abrir distintos minijuegos sobrescriba o reutilice accidentalmente la semilla de otro.
- Mantener sincronizados el resultado guardado, la información del libro y las recompensas entregadas.

### Instrucciones
- Inspeccionar primero cómo funcionan actualmente los bookshelfs, minijuegos, generación aleatoria de habilidades, mejoras, dificultad y sistema de guardado.
- Identificar dónde se generan actualmente las recompensas y cuál es la fuente de verdad de los resultados.
- Implementar la persistencia de forma compatible con el sistema de guardado existente.
- Evitar generar resultados nuevos durante reinicios, cambios de dificultad o recargas.
- Asegurar que una recompensa no se entregue más de una vez por errores de carga, reinicio o cierre.
- No modificar las reglas de recompensas de otros sistemas ajenos a los bookshelfs.

### Criterios de aceptación
- El minijuego puede otorgar hasta tres unidades de mejora distribuidas entre habilidades nuevas o existentes.
- La dificultad influye en la distribución de las recompensas.
- El libro muestra las recompensas exactas antes de iniciar.
- La primera ejecución genera y guarda la semilla y el resultado.
- Los reinicios, cambios de dificultad, salidas y recargas recuperan el mismo resultado.
- Cada minijuego conserva su propio resultado sin interferir con otros.
- El sistema queda preparado para reutilizarse en futuros bookshelfs y minijuegos.


## Tarea 8 — Enemigos diagonales en modo cuadrícula
Corregir los casos en los que los enemigos se aproximan al jugador en diagonal, quedan pegados a él y dejan de avanzar o causar daño.
Comportamiento esperado
Identificar y corregir los problemas de movimiento y colisión que ocurren cuando un enemigo intenta acercarse al jugador desde una posición diagonal.
Evitar que los enemigos queden bloqueados contra el jugador sin poder completar su movimiento o ejecutar sus ataques.
Asegurar que puedan acercarse correctamente y causar daño cuando se encuentren dentro de las condiciones de ataque correspondientes.
Limitar las modificaciones al comportamiento del modo cuadrícula, sin alterar el movimiento ni las colisiones de otros modos.
Referencia visual
Revisar la imagen de assets captura_esquina_cuadricula.png para comprender mejor el problema y visualizar el caso de la esquina en modo cuadrícula.
Utilizar la captura como referencia para identificar el comportamiento incorrecto antes de realizar cambios.
Instrucciones
Inspeccionar primero cómo funcionan actualmente el desplazamiento, las colisiones, la detección de proximidad y los ataques de los enemigos en modo cuadrícula.
Identificar por qué los enemigos quedan bloqueados cuando se aproximan diagonalmente al jugador.
Corregir la causa del bloqueo sin introducir movimientos que permitan atravesar paredes u otros obstáculos.
Reutilizar la lógica existente siempre que sea posible y evitar modificar sistemas compartidos que afecten otros modos de juego.
Criterios de aceptación
Los enemigos pueden aproximarse al jugador desde posiciones diagonales sin quedarse pegados o bloqueados.
Pueden completar su acercamiento y atacar cuando corresponda.
Se respetan las colisiones y restricciones del escenario.
Los cambios afectan únicamente al modo cuadrícula y no alteran el comportamiento de otros modos.


## Tarea 9 — Slimes que se dividen — Media–alta
Implementar slimes que aparecen desde los huecos de spawn asociados a enemigos de tipo escalera y que, al morir, se dividen progresivamente en dos slimes más pequeños.
1. Aparición y generación
Los slimes no deben formar parte de las oleadas normales ni depender de que comience una ronda específica.
Pueden aparecer durante cualquier ronda, generándose desde los huecos utilizados para spawnear enemigos de tipo escalera.
Su frecuencia de aparición debe variar según la dificultad:
Fácil: pocos slimes y respawns poco frecuentes.
Normal: una cantidad moderada y algunos respawns adicionales.
Difícil: aparición considerablemente más frecuente, haciendo que puedan volverse tediosos por su cantidad, pero sin llegar a ser exagerados.
A mayor ronda, los slimes deben tener más vida y daño de ataque.
El tamaño inicial debe variar aleatoriamente según la ronda y dificultad, manteniendo una proporción visual coherente con su vida inicial: más vida significa mayor tamaño.
2. División al morir
Cuando un slime muera, debe dividirse en dos slimes nuevos, cada uno con la mitad del HP que tenía el original.
Repetir el proceso de división hasta alcanzar slimes pequeños de 5 HP.
Los slimes que lleguen a 5 HP representan el tamaño mínimo y ya no deben dividirse.
Cada división debe reducir proporcionalmente el tamaño visual de los nuevos slimes respecto al original.
Los slimes resultantes deben conservar las características correspondientes a su generación y no reiniciar sus estadísticas como si fueran enemigos nuevos.
3. Interacción especial con flechas
Todas las flechas del jugador deben atravesar los slimes sin detenerse.
Atravesar uno o varios slimes no debe reducir la fuerza, velocidad ni daño de la flecha.
Esta propiedad debe ser exclusiva de los slimes y no modificar las reglas de penetración o daño contra enemigos normales.
Revisar el comportamiento actual de las flechas contra enemigos normales antes de implementar esta excepción.
4. Instrucciones
Inspeccionar primero los sistemas actuales de spawn, especialmente los huecos utilizados por enemigos de tipo escalera.
Revisar cómo se calculan las estadísticas según ronda y dificultad, y reutilizar esas reglas cuando corresponda.
Inspeccionar el sistema de vida, muerte, división y generación de enemigos para evitar duplicaciones.
Evitar que un mismo slime se divida más de una vez al morir, incluso si recibe varios eventos de daño o muerte.
Controlar correctamente la cantidad de slimes generados y sus referencias para evitar duplicaciones, instancias huérfanas o divisiones después de su destrucción.
No incorporar los slimes al sistema de oleadas normales ni alterar el spawn de otros enemigos.
5. Criterios de aceptación
Los slimes pueden aparecer durante cualquier ronda desde los huecos de spawn indicados.
Su frecuencia aumenta según la dificultad, respetando las diferencias descritas.
Su vida, daño y tamaño inicial escalan según ronda y dificultad.
Cada muerte genera dos slimes con la mitad de la vida del original, hasta alcanzar el mínimo de 5 HP.
Los slimes de 5 HP no vuelven a dividirse.
El tamaño disminuye proporcionalmente en cada división.
Las flechas atraviesan todos los slimes sin perder daño ni fuerza.
No existen divisiones duplicadas ni alteraciones en el comportamiento de otros enemigos.




## Tarea 10 Corregir inmunidad durante la resurrección y evitar muertes duplicadas

**Objetivo:** Evitar que el jugador pueda morir nuevamente mientras el gato está ejecutando la animación de revivirlo, especialmente por el choque eléctrico de muerte instantánea de las grietas.

### Comportamiento esperado

- Mientras el gato ejecuta la animación de resurrección, el jugador debe tener inmunidad a los peligros, incluyendo el choque eléctrico de muerte instantánea de las grietas.
- Si el jugador atraviesa el trayecto de una grieta durante esa animación, no debe recibir daño mortal ni activar nuevamente el sistema de muerte.
- La secuencia de muerte y resurrección debe procesarse una sola vez por evento:
  - Una sola muerte registrada.
  - Un solo gato involucrado en la resurrección.
  - Una sola frase motivacional.
- Evitar que varias colisiones o detecciones simultáneas registren múltiples muertes mientras la primera secuencia todavía está en curso.

### Inspección e implementación

1. Inspeccionar cómo se activa y mantiene la inmunidad durante la animación de resurrección, así como el sistema de colisiones del choque eléctrico de las grietas.
2. Revisar el flujo de muerte, detección de jugador muerto, selección del gato y generación de frases motivacionales.
3. Identificar por qué el mismo evento puede procesarse más de una vez y corregirlo desde su origen.
4. Asegurar que la inmunidad cubra también los ataques de muerte instantánea, no solamente el daño convencional.
5. Mantener el comportamiento normal de las grietas y del sistema de resurrección fuera de este caso.

### Criterios de aceptación

- [ ] El jugador no puede morir por el choque eléctrico de una grieta durante la animación de resurrección.
- [ ] Las colisiones o detecciones repetidas no generan una segunda muerte durante una misma secuencia.
- [ ] Se registra exactamente una muerte, se utiliza un solo gato y aparece una sola frase motivacional.
- [ ] Al finalizar la resurrección, la inmunidad se retira correctamente y los peligros vuelven a funcionar con normalidad.
- [ ] No se alteran las mecánicas habituales de muerte, grietas ni resurrección.

**Restricción:** Inspeccionar primero los sistemas actuales de inmunidad, grietas, muerte y resurrección. Reutilizar los mecanismos existentes y realizar cambios puntuales, sin crear sistemas paralelos ni modificar comportamientos ajenos al problema.



## Tarea 11 Nueva mecánica: retirada, defensa y regeneración de la araña herida

**Objetivo:** Cuando la araña esté herida y decida huir, podrá buscar un rincón alejado del combate para esconderse, defenderse de los acercamientos del jugador y regenerar su vida antes de regresar a la pelea.

### Comportamiento esperado

1. **Retirada**
   - Cuando la araña esté herida y active su comportamiento de huida, deberá intentar alejarse del jugador y del lugar donde ocurre el combate.
   - Preferentemente buscará una esquina de otra habitación (room) distinta a la actual.
   - Si no encuentra una habitación adecuada, deberá intentar alejarse lo suficiente del jugador y del combate dentro de las posibilidades del escenario.

2. **Estado defensivo**
   - Al llegar a una esquina válida, la araña adoptará una postura que transmita miedo y alerta, como si estuviera acorralada.
   - Su orientación deberá mirar hacia el lado contrario de la esquina, dando la impresión de que está escondida y vigilando desde su refugio.
   - Mientras permanezca en esta posición defensiva, solo utilizará su ataque de arañas dirigidas cuando detecte que el jugador está cerca.
   - El propósito de este ataque es mantener al jugador a distancia e impedir que pueda acercarse lo suficiente para matarla mientras se recupera.
   - En este estado, el cooldown del disparo de arañas dirigidas deberá reducirse al 50% o menos de su duración habitual, permitiéndole disparar con mayor frecuencia como último recurso defensivo.
   - No deberá utilizar otros ataques mientras permanezca en esta posición.

3. **Regeneración**
   - Si permanece en la posición defensiva durante 5 segundos sin recibir daño, comenzará a regenerar su vida.
   - La araña recuperará vida progresivamente hasta alcanzar nuevamente su vida completa.
   - Una vez recuperada, deberá abandonar el escondite y regresar al comportamiento normal de combate.
   - Si recibe daño antes de completar los 5 segundos de espera, no deberá iniciar la regeneración y tendrá que reconsiderar su retirada.

### Criterios de aceptación

- [ ] La araña intenta huir hacia una habitación diferente de aquella donde se encuentra el combate.
- [ ] Si no puede llegar a otra habitación, busca alejarse lo suficiente del jugador y del enfrentamiento.
- [ ] Al encontrar una esquina, adopta una postura de miedo y alerta mirando hacia el lado contrario de esta.
- [ ] Mientras está en posición defensiva, dispara arañas dirigidas únicamente cuando el jugador se acerca.
- [ ] El cooldown de ese disparo se reduce al 50% o menos de su duración habitual durante la defensa.
- [ ] No utiliza otros ataques mientras permanece en posición defensiva.
- [ ] Necesita permanecer 5 segundos sin recibir daño para comenzar a regenerarse.
- [ ] La regeneración continúa hasta recuperar toda su vida.
- [ ] Al recuperarse, vuelve a estar disponible para combatir normalmente.
- [ ] La retirada no debe dejar a la araña atascada, fuera del escenario o en una posición inaccesible.

**Restricciones de implementación:** Inspeccionar primero la IA de la araña, su comportamiento actual de huida hacia huecos, el sistema de navegación entre habitaciones, el ataque de arañas dirigidas y su sistema de vida/regeneración. Reutilizar los sistemas existentes cuando sea posible. No modificar el comportamiento de huida de otros enemigos ni afectar las demás habilidades de la araña.