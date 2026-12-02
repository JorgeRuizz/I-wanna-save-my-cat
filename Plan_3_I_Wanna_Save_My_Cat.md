# Plan 3 — Backlog maestro fusionado
**Proyecto:** I Wanna Save My Cat  
**Base:** Plan 2 + lista de nuevas ideas y bugs.  
**Estado:** planificación; todavía no son prompts para Claude.

> Cada tarea se trabajará individualmente más adelante. Antes de implementarla, Claude deberá inspeccionar el código, localizar la fuente de verdad y reutilizar los sistemas existentes. Evitar refactorizaciones amplias y no adelantar tareas posteriores. Las estimaciones son orientativas.

## Criterios
- **Baja:** ajuste localizado, visual o de parámetros.
- **Media:** comportamiento de una entidad/sistema existente.
- **Alta:** interacción entre sistemas, UI, progresión o persistencia.
- **Muy alta:** sistema transversal con varias dependencias.
- Probar cada tarea por separado y registrar cambios, validación y pendientes.

---

# Nivel 1 — Ajustes visuales y correcciones localizadas

## 1. Animación de movimiento de la araña — Baja
Usar como animación predeterminada la animación articulada de patas que actualmente aparece cuando está muy herida. Ajustar la velocidad de desplazamiento al ritmo de la animación. El estado de herida no debe duplicarla ni romperla.

## 5. Electricidad roja en telarañas y límite contra paredes — Baja–media
Agregar un efecto eléctrico rojo que comunique que la electricidad influye en la lentitud al pisarlas. Cuando una telaraña alcance una pared, detener su generación allí; no debe aparecer sobre la pared ni continuar detrás de ella.

## 7. Desbloqueo de araña de lava — Baja
La araña de lava no debe aparecer hasta que el jugador haya superado como ronda máxima la ronda 3.f


## 2. Color y límites de las tinieblas — Baja–media
Cambiar el color a gris opaco, menos oscuro que el negro actual. Las paredes deben bloquear la oscuridad. Evitar que el jugador aparezca inicialmente en una zona oscura si existe una posición segura.

## 3. Rebote de flechas contra paredes — Baja–media
Al chocar, la flecha pierde toda velocidad, gira visualmente hacia la dirección contraria, cae al suelo y desaparece. No debe conservar impulso ni atravesar la pared.

## 4. Variabilidad de duración de maldiciones de grieta — Baja–media
Aumentar la variabilidad; el máximo debe poder llegar hasta 3× el máximo actual. Limpiar correctamente el estado al terminar.


## 8. Enemigos ocultos en tinieblas y minimapa — Baja–media
Los enemigos ocultos por las tinieblas no deben mostrar su posición en el minimapa mientras no hayan sido descubiertos.


## 6. Distribución de huevos del easter egg — Baja–media
Evitar que los huevos ocultos aparezcan juntos o demasiado cerca. En pruebas llegaron a aparecer cuatro en una misma habitación.

## 16. Prioridad de ataque contra aliados convertidos — Media
Si un aliado convertido ataca a un enemigo desde cerca y el jugador está lejos y no lo ataca, el enemigo debe priorizar defenderse del aliado. Considerar amenaza, distancia y ataques recibidos sin romper la persecución normal cuando el jugador es la amenaza principal.

## 17. Ataque de grieta: parvada de vampiros — Media
Generar vampiros que crucen el área en una dirección. Tamaño, velocidad, separación, distribución y formación variables; movimiento coordinado y difícil pero posible de esquivar. Cada vampiro tiene 1 HP, sin barra, muere de un golpe incluso de daga/habilidad especial. Loot muy poco probable y limitado a energía.

## 18. Ataque de grieta: nubes con fuego coordinado — Media
Además del fuego en posiciones aleatorias, permitir que las nubes coordinen ocasionalmente un ataque rápido alrededor de un hueco válido elegido al azar. Mantener oportunidad de reacción y no usar posiciones inválidas.

## 19. Maldición de grieta contra enemigos — Media
Permitir que la maldición afecte enemigos con efectos compatibles: inmovilidad, sueño con «Zzz», pérdida de control o movimiento caótico. Deben recuperar su IA al terminar.

## 20. Nueva maldición «Lengua desatada» — Media
El jugador maldice con palabras censuradas incomprensibles. Frases de hasta cinco palabras censuradas; cada una resta 3% de la vida total (tres palabras = 9%). Intercalar palabras normales cortas como «y», «o», «tú», «de», «que», «se». No mostrar groserías explícitas ni hacer identificable con certeza la palabra original.

## 21. Nueva maldición «Ahora eres solo tu sombra» — Media–alta
El jugador desaparece y queda solo su sombra, sin habilidades y con daño de ataque reducido según el nivel de mejora. **Pendiente:** definir qué acciones conserva y la fórmula de reducción.

## 22. Enemigos diagonales en modo cuadrícula — Media
Corregir casos donde enemigos en diagonal quedan pegados al jugador sin acercarse ni hacer daño. Limitar el cambio al modo cuadrícula cuando corresponda.

## 9. Indicador de ataque melee enemigo — Baja–media
Mostrar un efecto de golpe similar al de la daga, pero rojo y con un arco más pequeño que represente el alcance/área real del ataque.

## 10. Bola disco al liberar gatos — Baja–media
Agregar una bola disco con brillos de colores. Los gatitos de colores que caen como lluvia deben parecer salir de ella en distintas direcciones.

## 11. Seguimiento del gato al revivir — Baja–media
Durante el diálogo motivacional del respawn, el gato debe seguir al jugador con movimiento retrasado, en vez de quedarse atrás hablando solo.

## 12. Inmunidad desde el inicio del respawn — Media
La inmunidad comienza cuando el gato empieza a devolver al jugador a la pelea, no cuando toca el suelo. Evitar daño si la ruta del gato cruza enemigos.

## 13. Tutorial: explicar la daga — Baja–media
Bajar el HP de la caja del tutorial a 30. Después de dos flechas, mostrar un texto informativo no invasivo que indique que también puede usarse la daga con clic derecho.

## 14. Tutorial: highlight de la sombra — Baja–media
En el diálogo «La sombra es tu segundo tu…», agregar un highlight equivalente al de las flechas de luz. Actualmente solo se destaca la flecha del inventario.

## 15. Medición de fuerza de daga — Media
Agregar a la daga un indicador de fuerza en el GUI, similar al arco. Aplicarlo al gameplay y al minijuego 1 al golpear el centro. Un clic sin sostener ejecuta el golpe a máxima fuerza. Cada nivel de fuerza tiene variación aleatoria de daño de −20% a +20%; el mínimo posible es `miss` (0).

---

# Nivel 2 — Enemigos, combate y grietas



## 23. Slimes que se dividen — Media–alta
Al morir, un slime se divide en dos con la mitad del HP del original. Repetir hasta llegar a slimes pequeños de 5 HP. Tamaño inicial aleatorio según ronda y dificultad. Evitar duplicaciones y detener la división en el mínimo.

## 24. Grietas como portales activos — Media–alta
Animar el interior de las grietas y agregar movimiento dentro del área donde aparecieron, para que no se vean estáticas. Respetar límites y puntos válidos de spawn.

## 25. Integración de ataques y maldiciones de grieta — Media–alta
Probar en conjunto parvada, nubes, maldiciones y movimiento de grietas con tinieblas, huecos, minimapa y estados de enemigos. No sustituye la implementación individual.

## 26. Avalanchas deben sacar al jugador de paredes — Media–alta
Si el jugador queda dentro de una pared, permitir que la avalancha resuelva la colisión desde fuera hacia dentro para expulsarlo. La habilidad no debe introducirlo en paredes por sí sola. Corregir también la detección de vacío en paredes interiores del mapa cuando haya huecos, igual que en límites exteriores.

---

# Nivel 3 — UI, tutorial y experiencia

## 27. Ocultar HUD al abrir minijuego — Media
Ocultar menú, tienda, barras de HP y demás HUD del gameplay; conservar preview y controles del minijuego. El mundo puede seguir activo y el jugador puede recibir daño. Restaurar el HUD al cerrar.

## 28. Acomodo de GUI en pantalla completa — Media–alta
Corregir elementos que se desacomodan al usar pantalla completa. Caso identificado: botones de tienda del centro aparecen demasiado pequeños y lejos del centro. **Pendiente:** el texto original termina después del primer punto; agregar los demás casos cuando se identifiquen.

## 29. «Comprar ronda N»: bloqueo informativo — Media
Aunque haya energía suficiente, al pulsar informar que se requiere avanzar hasta el nivel 2 del centro, donde aprende a abrir los tres candados. Opciones: «Volver» cierra sin comprar; «¿Cómo desbloquearlo? Guía» abre el libro del gato en bookshelfs. Si el libro aún no existe, registrar dependencia y no crear otro sistema.

## 30. Libro de asistencia del gato — Alta
Crear guía interactiva de opciones predefinidas, no chatbot libre, con icono minimalista dorado de gato y apariencia de energía dorada. Registrar mecánicas vistas y habilidades desbloqueadas; marcar descubrimientos nuevos; incluir índice de bookshelfs, minijuegos, centros, mecánicas y usos de energía. Consultar minijuegos con patrón de dos páginas y botón Play; mostrar centros descubiertos y sus características. No revelar contenido no descubierto ni duplicar entradas.

## 31. Iconografía de bookshelf y cofre — Baja–media
El cofre desbloqueable al superar la ronda máxima tendrá diseño futurista, eléctrico y mágico, coherente con bookshelfs, con feedback mágico y un ojo que sugiera consciencia/detección automática del logro. El sprite del bookshelf debe incluir un cerebro.

## 32. Frases motivacionales del gato al revivir — Baja–media
Ampliar frases aleatorias del gato. Incluir «Tómalo con calma, todo está bien». **Pendiente:** completar la lista propuesta.

## 33. Frases contextuales en minijuegos — Media
Agregar frases como si el jugador hablara al centro, vinculadas a situaciones concretas. Ejemplo: si el centro cae dos veces en el mismo hueco de nieve del escenario (no de una tormenta), mostrar una frase sobre aprender de los errores. Identificar situaciones de cada minijuego y crear frases aleatorias específicas.

## 34. Trampa electrificante — Alta
Compra en tienda, preview de área, confirmación de ubicación y switch on/off. No daña jugador ni centros; centros protegidos con escudo blanco electrificado tipo huevo. Cerca de la palanca, botón para abrir libro informativo sin pausar el juego; preview enfocado en jugador y botón de cámara también cierra el libro.
- Base: ralentiza enemigos 30%; mejoras hasta 90%.
- Funciona como batería: solo consume energía depositada por jugador.
- Más energía depositada = mayor ralentización; reserva se consume gradualmente.
- Al agotarse el excedente, baja progresivamente hasta 30% base sin cobro adicional.
- **Pendiente:** fórmula exacta entre depósito, porcentaje y duración.

## 35. Insecticida/repelente comprable por mililitros — Alta–muy alta
Elegir mililitros antes de comprar; cantidad define duración. Afecta inicialmente ratas, arañas normales y arañas de lava. Enemigos evitan el área salvo que reciban daño del jugador o centros.
- Duración base por ml y área dependen de dificultad.
- Inventario tipo flecha, con sprite de botella/veneno.
- Al romperse en piso, humo verde se expande gradualmente y rápido por el área.
- Si golpea pared, el veneno se expande en dirección contraria a ella, no en todas direcciones.
- Humo verde animado emana de losetas y asciende.
- **Pendiente:** precio, límites de ml, fórmulas de duración/área y reacción de enemigos dañados dentro del área.

## 36. Cámara/vigía para aliados y centros — Alta
Habilidad activable/desactivable con cámara secundaria: prioridad automática por daño/amenaza, selección manual de aliado y opción de fijar cámara en posición. También permite golpear centros como en minijuego 1: clic derecho ejecuta golpe de daga 360° que mueve el centro. Reutilizar el sistema de impacto existente.

## 37. Habilidad «Aprende donde quieras» — Alta
Botón HUD que abre el bookshelf con catálogo hasta el nivel actual: 3 minijuegos en nivel 1, 6 acumulados en nivel 2, hasta 21 planeados. Cada minijuego enseña mecánicas sencillas inspiradas en gameplay conocido. Si se completa el tercer minijuego del nivel sin haber obtenido la habilidad, avisar antes del siguiente nivel que es una recompensa por vencerlo. Crear sprite de libro cerrado.
Mejora de cinco niveles: +20%, +40%, +60%, +80%, +100% de recompensa adicional al usar bookshelfs generados en el mapa. Abrir desde HUD da recompensa normal; bookshelf del mapa puede dar adicional y puede aparecer cerca de peligros.
**Pendiente:** definir qué son «recompensas y aprendizajes», cálculo/redondeo y exclusiones para evitar duplicados.

---

# Nivel 4 — Progresión, muerte y aliados

## 38. Recompensas de habilidades al liberar gatos — Media
Inspeccionar probabilidades, temporizadores, elegibilidad y límites. Corregir tanto la ausencia de habilidades durante varios minutos como ráfagas de 5–6 habilidades. Mantener rarezas/progresión existentes.

## 39. Muerte: estallido y pérdida de energía no gastada — Media–alta
Al morir, expulsar energía en todas direcciones. Intensidad influida por dificultad y variación aleatoria; el daño mortal influye en relación con HP máximo. Monedas rebotan en paredes, pierden impulso y algunas pueden salir del mapa/perderse en el vacío. Energía que cae en huecos o fuera del mapa se pierde. **Idea pendiente:** si el gato cobra una cuota aleatoria de energía al rescatar al jugador que cae en un hueco, definir si se suma al estallido o lo sustituye para no castigar dos veces.

## 40. Bug de meteorito en minijuego 1 — Media–alta
Se reportó game over porque un meteorito impactó donde estaba el centro sin que el jugador viera caer ese meteorito. Inspeccionar objetivo, advertencia, trayectoria y resolución. Todo impacto dañino debe tener señal legible y coincidir con las partículas/zona anunciadas.

## 41. Meteorito variable y goblin aliado secreto en tutorial — Media–alta
El meteorito que crea el agujero 4×4 debe impactar zonas válidas variables: piso válido, al menos una cuadrícula de separación de huecos de aparición, sin impactar jugador, centro, gato ni goblin aliado. Revalidar seguridad antes del impacto; buscar otra posición si no hay una segura; conservar flujo y tamaño del agujero.
Easter egg: si el jugador convierte un goblin en aliado y lo empuja con daga hasta que caiga por el agujero, debe comenzar el primer nivel como aliado. Transferir/conservar estado sin duplicar entidad. No afectar goblins no convertidos ni caídas por otras causas.

## 42. Libro de administración de aliados convertidos — Muy alta
Al hacer clic en un aliado convertido por luz, abrir libro con lista de todos los tipos convertibles y sus stats base. Lista a la izquierda; información del seleccionado a la derecha; opción de cambiar target. Añadir checks para incluir/excluir categorías como grietas y bosses.
Prioridades reordenables por drag & drop: enemigos cercanos, más fuertes, más lejanos, más débiles, defender player, defensa propia (atacar a quien dañe al aliado), defender centro específico y todos los demás casos de objetivo válidos identificados al revisar el juego. Generar inicialmente orden aleatorio de prioridades/fallbacks por aliado para que no todos actúen igual; permitir personalización.

## 43. Varita de curación — Alta
Habilidad desbloqueable con cooldown. Magia rosa de amor y corazones; frase motivacional nace del suelo y asciende hasta salir de pantalla. Durante el recorrido cura en varios incrementos `+x HP`, aleatorios, según nivel de mejora. Cura al jugador y también al centro si está dentro del rango. Frases pueden ser motivacionales, bonitas, consejos sanadores o humorísticas, por ejemplo: «Tranquilo, no te matará», «Todo está bajo control», «Todo está bien, lo lograrás», «Deja de llorar, somos hombres no payasos», «Tu negatividad les da poder, anímate hombre».
**Pendiente:** cantidad de curación, rango, cooldown, escalado y prioridades si ambos objetivos están heridos.

## 44. «Tregua forzada» — Alta
Habilidad activable con cooldown (no toggle), símbolo de banderín blanco que sigue al jugador con retraso. Barra de progreso indica duración. Congela todo menos al jugador, incluidos ataques manuales/clics izquierdo y derecho/daga; el jugador puede moverse, comprar cofres, explorar estrategias y usar bookshelfs. Cinco niveles aumentan duración y también considerablemente el cooldown.
**Pendiente:** definir exactamente qué se congela (proyectiles, efectos persistentes, timers, centros, daño, tienda, animaciones) y qué acciones sí se permiten.

---

# Nivel 5 — Mecánica central y minijuegos

## 45. Reescritura de centros de energía, bookshelfs y candados — Muy alta / diseño prioritario
Esta propuesta cambia el flujo actual: el centro hackea los tres candados primero; las llaves solo pueden usarse mientras ese hackeo simultáneo está activo.

### Centro físico rodante
Comienza en el suelo, sin flotar, rodando con rotación e inercia como una canica. Los golpes lo hacen rebotar y son más difíciles de controlar; aumenta el riesgo de caer en huecos. Flotar pasa a ser habilidad obtenible por loot o compra en tienda del centro.

### Explicación inicial
Diálogo player-centro explica que hacen falta llaves físicas y códigos numéricos que se consiguen en bookshelfs.

### Tres bookshelfs alimentados por energía
Cada bookshelf del mapa exige una cantidad mínima de energía del centro para habilitar su minijuego. La energía no se consume: debe alimentar continuamente al bookshelf. El centro se coloca sobre una losa metálica eléctrica con succión de energía, chispas y estática. El jugador acumula energía superando rondas. Cada minijuego sucesivo requiere una cuota mayor.
Aunque se encuentre primero bookshelf 2 o 3, el menú informa que el minijuego previo sigue bloqueado; debe completarse 1, luego 2 y luego 3.

### Códigos y llaves
Los tres minijuegos entregan códigos numéricos asociados a llaves de colores. El jugador debe conocer/guardar el código de cada llave:
1. Llave correcta + código correcto: se enlaza al candado correspondiente y lo abre.
2. Llave correcta + código incorrecto: anima el intento y luego es rechazada.
3. Llave sin código: rechazo inmediato al tocar el candado, sin animación larga de verificación.
Las animaciones deben durar aprox. 1–2 segundos.

### Hackeo final
El jugador lleva el centro a la puerta. El centro se enlaza con los tres candados y hackea simultáneamente con energía suficiente. Las llaves no pueden usarse hasta que ese hackeo esté activo. Entonces se insertan las llaves con sus códigos; se necesitan las tres.

**Decisiones pendientes:** cuota fija/variable y por dificultad; si energía se consume o solo se reserva; qué ocurre al desconectar el centro; cómo recuperar centro caído/atascado; persistencia de códigos, minijuegos y candados; relación con requisito de nivel 2 del centro mencionado en «Comprar ronda N».

## 46. Minijuego 1: llave al final del pasillo — Media–alta
Mover la llave al final del pasillo. Debe tener forma y mecánica de las llaves de boss: color, flotante y persigue al jugador con retraso, sin control directo del jugador.

## 47. Minijuego 1: recompensas variables con semilla persistente — Alta–muy alta
Actualmente solo desbloquea una habilidad. Debe poder dar hasta tres unidades de mejora, influido por dificultad: tres habilidades distintas, dos niveles de una y uno de otra, o tres niveles de una misma. Puede mejorar habilidades ya poseídas. El libro muestra claramente qué se ganará.
Generar semilla/resultado al iniciar el minijuego y persistirlo aunque se cambie dificultad, reinicie, salga o cierre la partida; cambiar de dificultad y volver no debe regenerar premios. Diseñar la solución global para bookshelfs/minijuegos, no solo el minijuego 1.
**Pendiente:** cuándo se genera/renueva la semilla: por partida, nivel, bookshelf o minijuego iniciado.

## 48. Minijuego 2: puzzle lógico de circuitos y candados — Alta–muy alta
**Futuro; actualmente solo existe minijuego 1.** El concepto anterior de saltar hacia arriba se reserva para minijuego 3.
Jugador gira losas con circuitos lógicos; cada giro cuesta 1 energía y cada losa puede girarse hasta cuatro veces. Objetivo: conectar circuito al candado y enseñar operadores lógicos.
Centro se coloca en losa inicial indicada; al acercarse aparece opción de desactivar seguridad. Cada intento cuesta 5 energía. Al pagar, centro se centra/sostiene visualmente, brilla y activa circuito. Electricidad avanza losa por losa a un candado eléctrico grande de dos conexiones. Circuito correcto revela clave aleatoria con animación; centro aprende la clave. Tres candados progresivamente más difíciles, circuitos mayores y más losas.
Aceptación: costos correctos, circuito incorrecto no desbloquea, circuito correcto revela conexión/clave.

## 49. Minijuego 2: ronda de asalto con ratas incendiadas y meteoritos — Muy alta
**Futuro; minijuego 2 no está implementado.** Incluir ronda de asalto activa; los únicos enemigos de esa ronda serán ratas incendiándose. El jugador las mata provocando que les caiga un meteorito sin golpear al centro, además de los demás desafíos del nivel.
**Pendiente de integración:** definir cómo se selecciona/atrae meteorito, cómo se advierte el impacto y cómo se combina esta ronda con el puzzle lógico de circuitos. Por ahora ambos conceptos pertenecen al minijuego 2; no asumir que son dos minijuegos separados.

## 50. Minijuego 3: plataformas y operaciones matemáticas — Alta–muy alta
**Futuro.** Centro rebota entre plataformas para ascender; distancia depende de dificultad. Plataformas en grupos irregulares de tres por piso, sin alineación horizontal perfecta. Al llegar a cada piso, resolver operación matemática y caer en la plataforma con respuesta correcta. Las incorrectas parecen sólidas pero no lo son y provocan fallo.
Rebotes: Fácil 3; Normal 2; Difícil 1. Evitar saltos imposibles.

## 51. Ayudas y checkpoints de minijuegos — Muy alta
Tras 10 intentos fallidos, diálogo ofrece bajar dificultad sin pausar; incluir tres frases motivacionales.
Checkpoints: Difícil 1 caro a mitad; Normal 3 de costo medio aprox. cada tercio; Fácil 4 baratos. Pago con energía o flechas de luz; con flecha hay que acertar y se pierde aunque falle. Activación electrifica controladamente el centro y lo impulsa cierta cantidad de losas según dificultad; después el jugador comenta que requiere puntería.
Si se queda sin flechas y no puede pagar ni cruzar huecos, disparar con cero flechas muestra diálogo que explica bloqueo y ofrece reiniciar o explorar. Explorar revela paredes ocultas que pierden colisión, caen por gravedad y muestran piso de universo negro con relieves blancos como estrellas. Referencia `captura_piso_universo.png` si existe.
**Pendiente:** persistencia/reutilización de checkpoints y qué ocurre al reiniciar.

## 52. Inmunidad y controles al reiniciar minijuegos — Baja–media
La inmunidad y el desbloqueo de controles al iniciar gameplay real no aplican en minijuegos. Reiniciar comienzo/checkpoint no debe activar inmunidad; esta protección es solo para respawns reales en lugares inseguros.

---

# Nivel 6 — Sistemas transversales y largo plazo

## 53. Integrar «Aprende donde quieras» con libro de asistencia — Alta–muy alta
Compartir catálogo, desbloqueos y registro de descubrimientos. Evitar dos fuentes de verdad. La habilidad abre catálogo hasta nivel actual y el libro muestra lo conocido/disponible.

## 54. Personalizador de skins — Muy alta / largo plazo
Primero definir representación de skin, partes personalizables, accesorios y parámetros permitidos; separar datos de configuración y representación visual. Crear interfaz después de validar estructura. **Pendiente:** accesorios, desbloqueos, si son cosméticos y persistencia.

## 55. Modo Speedrun tras vencer Infierno — Alta
Desbloquear al superar modo Infierno. Quitar el factor de aleatoriedad. **Pendiente:** precisar qué aleatoriedad se elimina (mapa, enemigos, loot, recompensas, habilidades, eventos, ataques, etc.), qué permanece y cómo guardar/medir tiempos.

## 56. Integración transversal de progreso y guardado — Muy alta
Verificar fuente de verdad común para Speedrun, códigos, recompensas aleatorias, catálogo, habilidades, aliados y mejoras. No crear sistemas paralelos de guardado.

---

# Orden recomendado de ejecución
Orden inicial, sujeto a dependencias:
1. Animación araña.
2. Tinieblas: color/límites.
3. Rebote flechas.
4. Duración maldiciones.
5. Telarañas eléctricas/límites.
6. Separación huevos.
7. Desbloqueo araña lava.
8. Minimapa y enemigos ocultos.
9. Indicador melee.
10. Bola disco gato.
11. Seguimiento gato al revivir.
12. Inmunidad respawn.
13. Tutorial daga.
14. Highlight sombra.
15. Fuerza de daga.
16. Prioridad de enemigos contra aliados.
17. Vampiros.
18. Nubes coordinadas.
19. Maldición contra enemigos.
20. Lengua desatada.
21. Solo tu sombra.
22. Enemigos diagonales.
23. Slimes.
24. Animación grietas.
25. Avalanchas/colisiones.
26. Ocultar HUD minijuegos.
27. GUI pantalla completa.
28. Comprar ronda N.
29. Libro de asistencia.
30. Iconografía cofre/bookshelf.
31. Frases gato.
32. Frases minijuegos.
33. Trampa eléctrica.
34. Insecticida.
35. Cámara/vigía.
36. Aprende donde quieras.
37. Recompensas al liberar gatos.
38. Muerte/energía.
39. Bug meteoritos minijuego 1.
40. Meteorito/goblin tutorial.
41. Libro de aliados.
42. Varita curación.
43. Tregua forzada.
44. Rediseño centros/bookshelfs/candados.
45. Llave minijuego 1.
46. Recompensas minijuego 1.
47. Minijuego 2 (circuitos + asalto).
48. Minijuego 3.
49. Ayudas/checkpoints.
50. Inmunidad/reinicio minijuegos.
51. Integración libro/catálogo.
52. Personalizador skins.
53. Speedrun.
54. Guardado/progreso transversal.

# Dependencias y decisiones pendientes
- Centros: física rodante, control, recuperación de huecos, habilidad de flotar.
- Bookshelfs: cuotas, reserva mínima, alimentación continua y desconexión.
- Candados: consumo o reserva durante hackeo, conexión continua y persistencia.
- Códigos/llaves: asociación color-código y persistencia al salir/reiniciar.
- Minijuegos: actualmente solo existe el 1. Minijuego 2 reúne circuito lógico y ronda de asalto con ratas/meteoritos; diseñar su integración.
- Semilla de recompensas: cuándo se genera/renueva y cómo se guarda para impedir rerolls.
- Libro de asistencia: registro fiable de mecánicas vistas, habilidades y progreso.
- Aliados: todos los objetivos/filtros válidos y resolución de prioridades.
- Tregua: sistemas congelados y acciones permitidas.
- Curación: cantidad, rango, cooldown, escalado y objetivos.
- Insecticida: precio, mililitros, duración y área por dificultad.
- Muerte: interacción entre estallido y posible cuota del gato para evitar doble castigo.
- Checkpoints: persistencia, reutilización y reinicio.
- Meteorito tutorial: entidades protegidas y transferencia de aliado entre niveles.
- Pantalla completa: lista original incompleta después del primer problema.
- Frases: completar frases del gato y generar frases contextuales para cada minijuego.
- Speedrun: definir aleatoriedad eliminada y récords.
- Skins: cosmético o funcional y persistencia.

# Registro de integración
- Se conservaron las 21 tareas de Plan 2 y se incorporaron las nuevas propuestas del texto.
- Se reagruparon y renumeraron; los números de este documento son identificadores del Plan 3.
- No se redactaron prompts para Claude.
- No se asumió que minijuegos 2 y 3 estén implementados.
- Los conceptos de minijuego 2 se mantienen juntos como diseño pendiente.
- Los puntos incompletos del texto original permanecen señalados como pendientes, sin completarlos mediante suposiciones.
