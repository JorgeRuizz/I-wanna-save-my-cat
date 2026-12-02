# I Wanna Save My Cat — Plan maestro de trabajo

> **Propósito:** usar este documento como mapa de referencia del proyecto y backlog organizado. El usuario podrá traer un punto por vez para analizarlo, revisar Unity y preparar una instrucción precisa para Claude.
>
> **Orden:** de menor a mayor dificultad/riesgo técnico estimado, dando prioridad a correcciones pequeñas antes de cambios sistémicos y contenido nuevo. La dificultad es provisional: hay que verificar la arquitectura real del proyecto antes de prometer alcance.

## 0. Reglas del proyecto y del flujo de trabajo

### Núcleo narrativo vigente — no negociar sin hablarlo

- El juego se llama **I Wanna Save My Cat**.
- La historia transforma poéticamente el miedo real de perder un gato y salir a buscarlo en una aventura de fantasía oscura.
- La torre representa simbólicamente el mundo/ciudad peligroso. Los gatos están “prisioneros” porque están lejos de casa, donde deberían estar.
- El objetivo de la misión es avanzar por la torre, rescatar tantos gatos como sea posible y llegar al piso más profundo para rescatar al gato del jugador y volver a casa con él.
- El gato habla como recurso de fantasía. La narrativa se comunica sobre todo mediante escenarios, símbolos, animaciones, mecánicas y textos breves, poéticos e indirectos; no debe explicarlo todo con diálogo literal.
- El jugador puede ir solo o acompañado por la novia, controlada por IA o por un segundo jugador local. La novia es compañera, **no el objetivo del rescate**. Su gato no acompaña la misión.
- Dificultad elegida al empezar: Fácil, Normal o Difícil. Completar Difícil desbloquea Infierno, planteado como el doble de difícil que Difícil.
- Pixel art top-down de fantasía oscura; piedra azul grisácea, sombras profundas y elementos jugables más saturados. UI retro funcional. La torre debe sentirse como una entidad que pone a prueba al jugador.
- Se descarta el lore antiguo de rescatar a una princesa o un rey. Cualquier nota que todavía use ese objetivo es obsoleta y debe reinterpretarse o excluirse.

### Mecánicas base conocidas

- Campaña planeada de 7 pisos y 10 rondas por piso.
- Tres grietas por piso; cada una tiene un boss que protege una llave. Las tres llaves permiten desbloquear la salida, pero también hace falta que un centro de energía la decodifique.
- El jugador comienza con arco y flechas normales y puede conseguir aproximadamente 9–10 tipos de flechas especiales.
- Estadísticas principales que se han mencionado para mejorar: daño, velocidad, velocidad de carga/disparo, daño de daga, vida del jugador y vida del centro de energía. Confirmar nombres/cálculos con el sistema real de atributos en Unity.
- Las habilidades pueden venir de loot, cajas/cofres, tienda y recompensas por avanzar rondas; los libreros con minijuegos son una posibilidad aún en desarrollo. Las recompensas repetidas pueden mejorar el nivel de habilidades existentes.
- Energía de enemigos y gatos rescatados alimenta mejoras, compras y sistemas de progresión.
- El jugador reaparece conservando el progreso esencial gracias a un bucle temporal; la ronda de reaparición puede retroceder. El objeto que acaba de reaparecer necesita protección temporal para no entrar en un ciclo inmediato de muerte.
- Centros de energía: máquinas inmóviles por defecto, con temática de cuerpos del sistema solar, que ayudan a combatir y a abrir puertas. Tienen una habilidad primaria y habilidades secundarias de ataque/defensa que pueden mejorarse hasta nivel 5. Deben escoltarse y protegerse. Pueden moverse por habilidades, golpes o una mecánica de atracción con el cursor.
- Sombra: habilidad/personaje permanente del jugador que replica acciones y ataca hacia el sentido opuesto; exige apuntar con cuidado para no alcanzar aliados ni centros.
- El enfoque inicial es estabilizar el modo de un jugador y completar los pisos. El multijugador local es posterior; la IA compañera también requiere planificación independiente.

### Protocolo para trabajar cada tarea

1. El usuario devuelve un punto o identificador de este plan.
2. Primero aclaramos el objetivo, el comportamiento esperado y el criterio para darlo por terminado.
3. Si el contexto de Unity no basta, guiar al usuario para encontrar la escena, GameObject, prefab, componente o script exacto. No adivinar nombres de archivos.
4. Preparar un prompt para Claude con: contexto necesario, archivos fuente adjuntos, alcance, comportamiento requerido, casos límite, restricciones visuales/de lore y pruebas de aceptación.
5. Procurar **1–2 cambios relacionados por solicitud**, evitando refactorizaciones amplias no solicitadas.
6. Después de implementar, probar y registrar resultado, errores restantes y dependencias.

### Estados usados en este documento

- **Corrección:** error reportado en el juego actual.
- **Pulido:** comportamiento existe pero necesita mejor respuesta visual o balance.
- **Propuesta:** idea futura todavía no aprobada como diseño definitivo.
- **Investigación:** hace falta inspeccionar Unity/código antes de decidir la solución.
- Los identificadores entre corchetes conservan el número de la nota original para facilitar búsquedas. Los números originales estaban repetidos y no equivalen a prioridad.

---

# Fase 1 — Tareas pequeñas de interfaz y feedback

**Objetivo:** comenzar con cambios acotados, fáciles de comprobar y con poco riesgo de romper otros sistemas.

## 1.1 Corregir las barras y cifras de vida de los bosses
**Origen:** [7] — **Dificultad estimada:** Fácil.

- Aumentar un poco el tamaño del texto de HP restante de los bosses del primer piso: la reducción anterior lo dejó ilegible.
- En el boss goblin que arroja bombas explosivas y el goblin de espada, el sprite tapa la barra de HP. Ajustar orden de dibujado o posición para que barra y texto sean siempre visibles.
- Mantener legibilidad durante movimiento y animaciones. No arreglarlo simplemente haciendo que todo el HUD sea enorme.
- **Aceptación:** la barra y el número se distinguen de forma consistente en los bosses grandes.

## 1.2 Reubicar los iconos de habilidades activables
**Origen:** [20] — **Dificultad estimada:** Fácil.

- Los iconos que aparecen junto al sprite del jugador quedan demasiado arriba y se salen de pantalla.
- Inspeccionar anchors, coordenadas locales, escalado de canvas y resolución antes de modificar posiciones. La sugerencia visual original de moverlos aproximadamente 200 px a la izquierda y 100 px abajo es solo una referencia, no una medida confirmada.
- **Aceptación:** los iconos aparecen junto al jugador, dentro de la pantalla y sin desplazarse mal al cambiar resolución/cámara.

## 1.3 Corregir nombres y tooltips de la tienda durante el gameplay
**Origen:** [55] — **Dificultad estimada:** Fácil.

- Al pasar el cursor sobre cursos/habilidades de la tienda, los nombres aparecen cortados o se ocultan debajo del panel.
- Ajustar anchura, salto de línea, altura, orden de capas y límites del tooltip.
- Unificar el tipo de letra del HUD con la identidad pixelada del menú. Si hace falta, se acepta aumentar el texto aproximadamente 1–3 px, priorizando legibilidad.
- **Aceptación:** todos los nombres y descripciones relevantes pueden leerse completos sin salir del panel o de pantalla.

## 1.4 Hacer legible y cerrable la alerta de un centro recién despertado
**Origen:** [8] — **Dificultad estimada:** Fácil.

- El mensaje que resume energía donada y habilidades del nuevo centro desaparece demasiado rápido.
- Mostrarlo hasta que el jugador pulse un botón de cerrar; no perder el mensaje por un temporizador corto.
- El resumen debe enumerar claramente cuánta energía recibió el centro y qué atributos/habilidades se desbloquearon.
- **Aceptación:** el jugador puede leer el resumen a su ritmo y cerrarlo manualmente.

## 1.5 Mejorar la señal visual de las puertas de salida
**Origen:** [52] — **Dificultad estimada:** Fácil.

- La puerta del pasillo al siguiente piso todavía parece de madera y no comunica que es irrompible por medios normales.
- Dibujar por código o con recursos existentes una puerta de hierro/barrotes, visualmente distinta de puertas comunes. Solo debe abrirse mediante el mecanismo previsto.
- **Aceptación:** el jugador entiende visualmente que es una salida sellada y no una puerta de madera destruible.

## 1.6 Pulir la indicación de huecos con escaleras que no son rutas del jugador
**Origen:** [19] — **Dificultad estimada:** Fácil–media.

- Añadir telarañas u otra señal inequívoca sobre los huecos con escaleras que pertenecen a rutas de spawn/enemigos.
- El propósito es evitar que un jugador que saltó el tutorial crea que puede bajar por ahí.
- No cambiar el diseño de generación hasta confirmar qué tiles tienen escaleras y para qué se usan.
- **Aceptación:** dichos huecos se perciben peligrosos/no transitables, sin confundirlos con la salida al siguiente piso.

## 1.7 Dar feedback al impacto de la flecha eléctrica sobre un centro
**Origen:** [21] — **Dificultad estimada:** Fácil–media.

- Si el efecto eléctrico de una flecha llega al centro de energía, ese impacto debe restaurar vida al centro en lugar de dañarlo.
- Mostrar texto flotante `+N HP` con el valor real curado.
- Revisar que el efecto se aplique una sola vez por impacto/propagación y que otros tipos de daño no se conviertan accidentalmente en curación.
- **Aceptación:** la flecha eléctrica cura al centro y el feedback corresponde al valor aplicado.

---

# Fase 2 — Pulido visual, animaciones y reglas de representación

**Objetivo:** corregir errores visuales/espaciales localizados sin rediseñar todavía los sistemas principales.

## 2.1 Corregir profundidad por coordenada Y
**Origen:** [38] — **Dificultad estimada:** Media.

- En vista top-down/2.5D, los objetos que aparecen más abajo en pantalla (menor/según la convención real de Y) deben representarse por delante de los que están más arriba.
- Inspeccionar la convención Y, sorting layers, pivots y orden de renderizado que ya utiliza el proyecto antes de cambiarla.
- Definir excepciones para elementos flotantes como centros y grietas.
- **Aceptación:** dos entidades sobre el suelo se solapan según profundidad aparente, no según cuál sprite se dibujó primero.

## 2.2 Resolver parpadeo y objetos que se dibujan bajo nieve/hielo
**Origen:** [28] — **Dificultad estimada:** Media.

- Algunos objetos y enemigos pasan temporalmente debajo de la nieve/hielo del suelo o parpadean entre capas.
- Inspeccionar sorting layers, renderers, orden de ejecución y cambios de estado de la nieve. No solucionar con una modificación global si hay objetos que legítimamente deben quedar debajo.
- **Aceptación:** el suelo permanece bajo jugador, enemigos, Sombra y objetos móviles; no hay alternancia de capas visible.

## 2.3 Corregir flechas que caen al vacío
**Origen:** [29] — **Dificultad estimada:** Fácil–media.

- Cuando una flecha cruza un hueco o abandona el área jugable, debe caer/desaparecer con un efecto apropiado; no quedarse suspendida como si hubiese suelo.
- **Aceptación:** no quedan proyectiles persistentes flotando en tiles vacíos ni fuera de los límites del mapa.

## 2.4 Corregir la orientación del jugador y la Sombra después de morir en un hueco
**Origen:** [49] — **Dificultad estimada:** Fácil–media.

- Se observó al jugador tumbado horizontalmente y a la Sombra vertical tras reaparecer.
- Restaurar la orientación/animación válida al respawn sin borrar el estado de juego que debe conservarse.
- **Aceptación:** ambos reaparecen con una orientación válida y coherente con la animación inicial.

## 2.5 Mejorar la caída visual a los huecos
**Origen:** [51] — **Dificultad estimada:** Media.

- Revisar la altura aparente de la caída según las filas/tiles desde los que el personaje cae, incluyendo una caída desde el borde/pared superior del hueco.
- Aprovechar el sistema existente si ya calcula correctamente algunas alturas; ajustar solo los casos incorrectos.
- **Aceptación:** la animación y duración de caída transmiten la altura de origen y no parecen iguales para todos los casos.

## 2.6 Corregir un tile bloqueado por una pared u objeto invisible
**Origen:** [36] — **Dificultad estimada:** Media; requiere `captura_invisible.png` si la inspección de Unity no basta.

- Hay una zona transitable aparentemente vacía, junto a una roca y debajo de una pared, que bloquea al jugador aunque no se vea un objeto en pantalla ni en la Scene.
- Inspeccionar colliders, tilemaps, prefabs y objetos inactivos antes de borrar nada.
- **Aceptación:** el tile queda transitable o se identifica y documenta el collider legítimo que lo bloquea.

## 2.7 Mejorar la prisión del gato
**Origen:** [31] — **Dificultad estimada:** Media, principalmente visual.

- La prisión debe sentirse como un sello mágico de alta seguridad, no como una jaula común capaz de sujetar a un gato que después resulta poderosísimo.
- Añadir electricidad visible, runas/símbolos inventados en rojos y efectos de magia oscura sobre las rejas.
- El gato estará dormido/hipnotizado por el hechizo, con letras `Z` estilizadas que suben y desaparecen continuamente.
- Mantener el lenguaje visual del pixel art. La magia debe explicar visualmente por qué el gato no se libera solo.
- **Aceptación:** prisión y gato transmiten hechizo/hipnosis y tienen impacto visual sin saturar la escena.

## 2.8 Rediseñar la serpiente de veneno
**Origen:** [9] — **Dificultad estimada:** Media.

- El sprite actual es demasiado grande y su movimiento no encaja con las otras serpientes.
- Reutilizar como referencia la escala y sencillez de una serpiente enemiga normal, con una cabeza distintiva y ataque de veneno a distancia en lugar de ataque melee.
- **Aceptación:** tamaño y animación son coherentes con la familia de enemigos, y el disparo de veneno resulta legible.

## 2.9 Rehacer la animación de caminar de la araña especial
**Origen:** [25] — **Dificultad estimada:** Media.

- Usar como animación de caminar principal la animación actual del estado herido/retirada, porque su ciclo de patas se siente más natural.
- En estado normal, reproducirla más rápido y de manera más enérgica/caótica; herida/retirada, más lentamente, manteniendo el mismo estilo de movimiento.
- **Aceptación:** no hay una segunda animación de caminar que se sienta defectuosa; solo cambia la velocidad/intención según el estado.

## 2.10 Mejorar la animación de transferencia de energía a un nuevo centro
**Origen:** [8] — **Dificultad estimada:** Media.

- Al donar energía, mostrar monedas/fragmentos energéticos que salen del jugador en todas direcciones y vuelan como atraídos por un imán hacia el centro inactivo.
- El centro se anima mientras absorbe las partículas y emite chispas; las partículas deben llegar al centro, no desaparecer sin conexión espacial.
- La cantidad visual debe corresponder al monto transferido, sin requerir una moneda por unidad si el monto fuera demasiado grande.
- **Aceptación:** se entiende qué cantidad se transfiere y a dónde va, con animación fluida y sin exceso de partículas.

---

# Fase 3 — Correcciones localizadas de combate, enemigos y habilidades

**Objetivo:** reparar comportamientos de una entidad o habilidad antes de abordar la IA global y la lógica de rondas.

## 3.1 Evitar que la araña intente bloquear repetidamente una misma flecha de luz
**Origen:** [25] — **Dificultad estimada:** Media.

- Cada flecha de luz debe provocar como máximo un intento de defensa/explosión de telaraña por parte de la araña.
- Si falla en detener esa flecha, no debe seguir creando telarañas sobre el mismo proyectil. Una flecha nueva puede activar otro intento, independientemente del cooldown normal si así se diseñó.
- **Aceptación:** una sola flecha no genera decenas de telarañas superpuestas.

## 3.2 Evitar que las telarañas ralenticen a la propia araña
**Origen:** [30] — **Dificultad estimada:** Fácil–media.

- La telaraña dirigida de la araña puede afectar al jugador/enemigos según diseño, pero no debe aplicar su ralentización a la propia araña.
- **Aceptación:** la araña mantiene su velocidad al pasar por sus telarañas.

## 3.3 Dar más vida y barra de vida a la araña especial
**Origen:** [30] — **Dificultad estimada:** Fácil–media.

- Añadir una barra de HP visible y multiplicar por al menos 5 su vida actual como primer ajuste, validándolo en juego.
- Tratarla como enemigo especial, más resistente que un enemigo común, pero sin convertirla automáticamente en boss.
- **Aceptación:** se ve su vida y requiere claramente más esfuerzo para derrotarla.

## 3.4 Impedir que la araña normal se meta en huecos de lava al huir
**Origen:** [61] — **Dificultad estimada:** Media.

- La araña normal no debe seleccionar un hueco de lava como destino de retirada cuando está herida.
- Separar sus reglas de navegación de la futura variante de araña de lava.
- **Aceptación:** la araña normal no se suicida ni queda atrapada en zonas de lava por una ruta de huida inválida.

## 3.5 Balancear el daño del boss goblin de espada
**Origen:** [35] — **Dificultad estimada:** Fácil.

- Su golpe quitó solo 4 HP cuando el jugador tenía unos 140 HP, haciendo que la amenaza sea irrelevante.
- Revisar el daño real, la dificultad, el escalado por ronda y cualquier mitigación antes de fijar el número final.
- **Aceptación:** el boss representa una amenaza coherente para el nivel y la dificultad sin matar injustamente.

## 3.6 Corregir colisiones y aturdimiento del boss goblin de emboscada
**Origen:** [40] — **Dificultad estimada:** Media–alta; `Captura_boss_caja.png` puede ayudar.

- Al chocar con una pared u objeto sólido, debe detener la emboscada y quedar aturdido; ahora sigue corriendo contra el obstáculo.
- También puede atascarse en pasillos de un solo tile, posiblemente porque la cabeza colisiona antes que cuerpo/piernas.
- Inspeccionar colliders, hurtboxes, navegación y estado de embestida. Probar si la colisión debe depender principalmente del cuerpo/piernas, pero conservar una zona de daño clara para las flechas y evitar que los proyectiles atraviesen zonas que deberían recibir daño.
- **Aceptación:** choca, se aturde y puede salir del atasco; sus zonas de impacto y vulnerabilidad siguen siendo coherentes.

## 3.7 Hacer funcionar la habilidad de esquiva/persuasión del centro
**Origen:** [23] y parte de [53] — **Dificultad estimada:** Media.

- El centro recibe ataques repetidos pero no se mueve ni esquiva, aunque la habilidad debería permitirlo.
- Revisar desbloqueo, activación, cooldown, condiciones de peligro y lógica de movimiento. Separar la habilidad automática de esquiva del control manual por cursor si son sistemas distintos.
- **Aceptación:** cuando se cumplen las condiciones de esquiva, el centro se mueve y luego vuelve a un estado estable sin romper el seguimiento del jugador.

## 3.8 Evitar que un centro atraviese una puerta cerrada
**Origen:** [34] — **Dificultad estimada:** Media.

- El centro puede atravesar físicamente la puerta cerrada si recibe un golpe del jugador o un enemigo.
- Revisar el collider de la puerta, los colliders del centro y los efectos de knockback. La interacción de daño no debe omitir las colisiones del mundo.
- **Aceptación:** ninguna fuerza mueve al centro a través de la puerta sellada.

## 3.9 Corregir el ataque melee/venenoso y los efectos de la nueva araña de lava
**Origen:** [61] — **Dificultad estimada:** Media–alta; contenido nuevo.

- Añadir una variante de araña asociada a los huecos de lava.
- Su telaraña atrapa y quema al mismo tiempo; el daño y la intensidad visual del fuego escalan con la ronda.
- La araña de lava también se presenta ardiendo por patas/cuerpo; sus ataques sin telaraña pueden infligir el efecto de quemadura según el diseño final.
- No reutilizarla como excusa para que la araña normal entre en lava.
- **Aceptación:** se distingue visual y mecánicamente de la araña normal y los efectos de quemadura tienen límites/cooldowns claros.

---

# Fase 4 — Bugs importantes de rondas, objetivos, muerte y persistencia

**Objetivo:** estabilizar el ciclo principal de combate/progresión antes de agregar más sistemas que dependan de él.

## 4.1 Investigar por qué dejan de aparecer enemigos en ciertas rondas
**Origen:** [11] y [54] — **Dificultad estimada:** Alta por posible relación con múltiples sistemas.

- Se ha repetido un bug: en rondas 4–5, tras destruir dos grietas y matar dos bosses, no aparecen nuevos enemigos aunque quede una grieta/boss activo. Volver a una ronda anterior mediante muerte puede hacer reaparecer enemigos, pero el bug vuelve al avanzar.
- Revisar el ciclo de vida de las rondas: condiciones de spawn, destrucción de grietas, muerte de boss, ronda actual, pausa/descanso, compra de reaparición y persistencia después de morir.
- Añadir logs temporales y medibles antes de reescribir el sistema: número de ronda, grieta activa, boss vivo, spawn habilitado y motivo por el que el spawn no ocurre.
- **Aceptación:** al reproducir el escenario de prueba, toda ronda elegible inicia su spawn y ninguna queda bloqueada en un estado imposible.

## 4.2 Pulir la selección y persistencia de objetivos de los enemigos
**Origen:** [29] — **Dificultad estimada:** Alta.

- Los enemigos cambian sin razón entre player y centro. Algunos atacan al jugador desde otra habitación aunque el centro esté más cerca; otros interpretan daño causado por una habilidad del centro como si lo hubiera causado el jugador.
- El target debe cambiar por eventos lógicos: el enemigo recibió daño atribuible al jugador, perdió acceso al target, el target dejó de ser válido o una regla de prioridad lo exige. No debe cambiar solo por proximidad leve o daño infligido por el centro.
- Definir prioridades explícitas y cómo conservar target entre habitaciones, distancia de detección, línea de paso y reevaluación. No inventar prioridades nuevas sin comparar con el comportamiento actual previsto.
- **Aceptación:** los enemigos mantienen un target por razones comprensibles y la fuente de cada daño se atribuye correctamente.

## 4.3 Arreglar el ciclo de muerte por electricidad de grieta y respawn en hueco
**Origen:** [37] — **Dificultad estimada:** Media–alta.

- Si el choque eléctrico de una grieta lanza al jugador hacia un hueco, el sistema de respawn parece escoger repetidamente la posición peligrosa junto a esa grieta y puede entrar en un ciclo.
- Revisar la elección de último lugar seguro y excluir posiciones de hueco, daño letal inmediato o proximidad peligrosa al origen de muerte.
- **Aceptación:** el jugador reaparece en un punto válido y no vuelve a morir por el mismo evento antes de recuperar control.

## 4.5 Restaurar la grieta final si el boss final mata al jugador
**Origen:** [39] — **Dificultad estimada:** Media–alta.

- Si ya solo queda el último boss y mata al jugador, regenerar temporalmente su grieta para permitir que continúen apareciendo enemigos y así el jugador pueda recuperar energía/flechas.
- Cuando el jugador derrota al boss, la grieta regenerada muere también con una secuencia de explosiones encadenadas de unos 7–10 segundos como máximo, con daño elevado para evitar que esa secuencia sea excesivamente larga.
- **Aceptación:** el encuentro final no puede quedar sin fuentes de recursos por haber agotado cajas/cofres, y el cierre del encuentro elimina la grieta restaurada.

## 4.6 Corregir persistencia de llaves, grietas y candados al cargar la partida
**Origen:** [58] — **Dificultad estimada:** Alta.

- Al cargar una partida parcialmente completada, algunas grietas/candados vuelven a estar cerrados, pero las llaves/grietas asociadas ya no existen y no se pueden recuperar.
- Auditar el sistema de guardado/carga y definir una fuente de verdad para el estado de cada grieta, boss, llave, candado y puerta.
- Guardar/restaurar estados compatibles entre sí; si el juego decide reiniciar el piso al cargar, debe hacerlo de forma explícita y restaurar también los recursos necesarios. No mezclar parte del estado antiguo con parte del estado nuevo.
- **Aceptación:** cerrar y volver a abrir una partida produce un estado jugable consistente; no hay llaves inaccesibles ni candados sin solución.


## 4.8 Mejorar distribución de enemigos por cuadrícula
**Origen:** [50] — **Dificultad estimada:** Media–alta.

- Mientras persiguen al jugador, los enemigos no deben amontonarse en una sola fila; deben intentar ocupar cuadrículas disponibles alrededor del objetivo manteniendo la persecución.
- Cuando el jugador se detiene, sí se permite que compartan cuadrícula hasta un máximo de 3 enemigos. El cuarto debe buscar una cuadrícula adyacente válida para acercarse/atacar.
- Mantener agrupaciones en los casos normales donde no generan solapamiento visual excesivo.
- **Aceptación:** los enemigos se distribuyen de forma legible y ninguno queda sin actuar por no poder ocupar una cuadrícula llena.

## 4.9 Planificar y probar el modo de caminar por cuadrícula
**Origen:** [42] y [59] — **Dificultad estimada:** Alta por afectar movimiento general.

- Investigar alternativas para que el movimiento por cuadrícula se sienta mejor, en especial cuando el jugador queda atrapado en telaraña.
- Actualmente, al soltar una tecla el personaje puede patinar hasta el centro de la cuadrícula aunque debería quedarse atrapado en su posición mientras la telaraña lo inmoviliza.
- Al liberarse o al desaparecer la telaraña, el movimiento cuadriculado debe volver a su comportamiento normal.
- Primero documentar la implementación actual y sus restricciones en Unity antes de cambiarla.
- **Aceptación:** el estado de inmovilización prevalece sobre la corrección automática a centro de tile y no deja al jugador en un estado de movimiento residual.

---

# Fase 5 — Mejoras de flujo de nivel y mecánicas de los centros de energía

**Objetivo:** consolidar el paso de un piso al siguiente y la mecánica estratégica de escoltar, alimentar y usar centros.

## 5.1 Definir el ciclo correcto de transición entre pisos
**Origen:** [2] — **Dificultad estimada:** Alta.

- Después de abrir la salida con las tres llaves/candados y la decodificación del centro, el jugador y sus centros pueden elegir quién cruza primero.
- El piso siguiente tiene un pasillo/área de entrada separado por una puerta de hierro cerrada sin candados. Puede cruzar primero el jugador o un centro, según la opción seleccionada.
- En cuanto alguien activa el nuevo nivel al bajar, empieza la ronda, se actualiza la luz amarilla de la torre sobre el minimapa y comienza el spawn.
- Si el jugador tarda en abrir la puerta de entrada, los enemigos se acumulan detrás. Deben moverse/patrullar cerca de sus puntos de spawn en vez de quedar congelados en una pose, y atacan cuando se abre la puerta.
- Al llegar un centro, una animación de cámara similar a la del nivel 1 explica la situación y advierte que los enemigos se están agrupando.
- La versión actual planteada abre la puerta con unos 10 segundos de acción eléctrica/hackeo del centro. En el futuro se propone un reto manual variable (ganzúa, patrón/ritmo, contraseña o seleccionar una llave correcta); los errores hacen que la apertura tarde más.
- La puerta ya abierta permanece abierta al morir y reaparecer durante esa sesión. Al cargar una partida, si la restauración reinicia el piso, puede volver a cerrarse, pero todos los demás estados deben seguir siendo coherentes.
- **Aceptación:** el jugador no puede saltarse el comienzo del piso sin coste, los enemigos se acumulan de forma comprensible y el estado de la puerta no se contradice.

## 5.2 Corregir/implementar movimiento manual del centro mediante cursor
**Origen:** [53] — **Dificultad estimada:** Media–alta.

- La habilidad base enseña que el cursor cerca del centro cambia a icono de mano abierta y permite atraerlo con una fuerza/estática hacia el cursor, como el seguimiento cercano que ya existe hacia el jugador.
- Definir radio, velocidad, fricción y cómo interactúa con puertas, colisiones, daño y movimientos por knockback.
- No confundir el control manual del centro con la habilidad automática de esquiva; son comportamientos distintos salvo que el código actual indique lo contrario.
- **Aceptación:** se puede guiar al centro por el mapa sin que atraviese obstáculos ni se vuelva imposible de proteger.

## 5.3 Diseñar la donación de energía al nuevo centro
**Origen:** bloque inicial de centros y [8] — **Dificultad estimada:** Alta.

- Al abrir la puerta al siguiente piso, el jugador encuentra un nuevo centro/planeta inactivo.
- Puede donar una cantidad elegida de energía. La donación se descuenta al jugador y determina los recursos de inicio del centro: potencia base, ataque/defensa y cantidad/tipo de habilidades especiales desbloqueadas.
- La transferencia puede implicar una reducción o downgrade temporal de stats/habilidades del jugador; hay que definir reglas y límites exactos antes de programarlos.
- El centro receptor empieza inmóvil, por lo que conviene que una donación alta lo haga más capaz de proteger al equipo mientras el jugador recupera su poder.
- El tutorial/diálogo debe comunicar que donar es opcional y que donar todo puede ser estratégicamente útil, sin ocultar el coste al jugador.
- **Aceptación:** donación, reducción del jugador, energía recibida y conjunto de habilidades del nuevo centro coinciden entre UI, datos y animación.

## 5.4 Añadir centros nuevos con sprite, estadísticas y habilidad propia
**Origen:** [1] — **Dificultad estimada:** Alta.

- Diseñar nuevos centros con sprite, temática de cuerpo solar, estadísticas propias y habilidad primaria única.
- Mantener la estructura común: habilidad primaria y hasta cinco habilidades secundarias ofensivas/defensivas, mejorables hasta nivel 5 según el sistema existente.
- No implementar antes de conocer cómo está modelado el primer centro y cómo se serializan habilidades/estados.
- **Aceptación:** un nuevo centro encaja en el flujo de selección, donación, combate, guardado y apertura de puertas.

## 5.5 Definir descanso opcional de las grietas tras vencer un boss
**Origen:** [54.1] — **Dificultad estimada:** Media–alta.

- Al derrotar a un boss/grieta, puede comenzar un descanso con barra de progreso en el HUD de ronda y un icono `Zzz` junto a una campana.
- Al pasar el cursor sobre el descanso, mostrar un mensaje breve y temático: los enemigos recuperan fuerzas antes de continuar.
- Mientras descansa, esa grieta no envía hordas ni se defiende. El jugador puede pulsar la campana para terminar el descanso y comenzar la siguiente ronda de inmediato.
- La duración depende de dificultad, tamaño/tipo de boss y una variación aleatoria acotada.
- Acordar cómo convive con las tres grietas, los bosses aún vivos y los estados de ronda antes de implementar; no usar el descanso para ocultar el bug de spawn de la Fase 4.
- **Aceptación:** el descanso se distingue de un spawn roto y se puede terminar manualmente de forma fiable.

---

# Fase 6 — Mecánicas nuevas de complejidad media/alta

**Objetivo:** añadir opciones de gameplay cuando combate, spawn, guardado y movimiento sean estables.

## 6.1 Añadir flechas de telaraña adhesiva
**Origen:** [47] — **Dificultad estimada:** Media.

- Nueva flecha que atrapa a su objetivo en una telaraña amplia y pegajosa, reduciendo de forma notable la movilidad.
- Duración objetivo preliminar: 10–15 segundos; debe poder finalizar antes por una regla clara, si se diseña así.
- Definir cómo interactúa con estados de movimiento por cuadrícula y cómo se evita atrapar al propio usuario o bloquear permanentemente una entidad.
- **Aceptación:** el objetivo entiende que está atrapado, ve/recibe feedback y recupera movilidad al terminar el efecto.

## 6.2 Añadir oscuridad, niebla y candelabros de iluminación
**Origen:** [56] — **Dificultad estimada:** Alta.

- Algunas zonas quedan casi a oscuras. El jugador apenas puede distinguir el entorno necesario para localizar un candelabro apagado y activarlo pagando una cantidad de energía que puede variar con la dificultad.
- Encenderlo elimina la oscuridad de la zona y permite explorar/pelear con normalidad. Cada zona oscura procedural tendría un candelabro; no colocarlo demasiado cerca de grietas que ya emiten luz.
- La grieta ilumina con su electricidad y el centro da una iluminación pequeña, de alrededor de 2×2 cuadrículas, que no elimina toda la oscuridad.
- Añadir partículas/luz al candelabro y ampliar los mapas con más rooms solo después de probar el coste de rendimiento y el efecto de juego.
- **Aceptación:** la oscuridad cambia la exploración, pero el jugador puede encontrar el mecanismo para iluminar la zona sin quedar bloqueado injustamente.

## 6.3 Ampliar el minimapa para mostrar zonas oscuras
**Origen:** [57] — **Dificultad estimada:** Media, dependiente de [56].

- Permitir ampliar el minimapa e indicar de forma distinta habitaciones oscuras o que aún requieren iluminación.
- No revelar información que el juego quiera mantener oculta; definir si el mapa muestra geometría desconocida o solo zonas conocidas con niebla.
- **Aceptación:** el jugador puede orientarse y distinguir áreas iluminadas/pendientes sin confundirlas con paredes o huecos.

## 6.4 Añadir los huevos secretos y su premio aleatorio
**Origen:** [14] — **Dificultad estimada:** Alta.

- En una proporción de partidas aleatorias aún por balancear (propuesta actual: 33 %, descrita como baja-media), aparecen de forma aleatoria varios huevos de colores/diseños distintos distribuidos por el mapa.
- No se debe decir al jugador que romperlos concede un premio. Si rompe todos, el último inicia la recompensa: el huevo se divide en dos mitades y aparecen entre 1 y 5 slots tipo ruleta/tragamonedas.
- Los slots giran y se detienen en habilidades especiales aleatorias del jugador o de centros: pueden ser habilidades nuevas o subir el nivel de una repetida.
- Acompañar con una animación alegre de partículas y lluvia de gatitos, como al rescatar un gato.
- El juego siempre concede entre 1 y 5 resultados; definir probabilidades y proteger contra resultados inválidos o habilidades incompatibles.
- **Aceptación:** el easter egg no se anuncia, se activa solo al romper todos los huevos y entrega correctamente la cantidad de recompensas representada.

## 6.5 Añadir la habilidad “Dados de la suerte”
**Origen:** [48] — **Dificultad estimada:** Alta.

- Habilidad disponible por defecto y explicada en el tutorial como algo que debe usarse con responsabilidad.
- Permite apostar loot que ya esté en el suelo (energía y objetos/skills recogibles). El minijuego permite elegir una condición sobre dos dados: suma mayor/menor que un valor, rango o resultado concreto.
- El riesgo y la recompensa deben reflejar la probabilidad real. Antes de lanzar, la interfaz lista lo apostado y la ganancia/pérdida posible.
- La habilidad de imán de loot pasa a ser activable/desactivable para poder conservar loot en el suelo. Si está encendida, el minijuego advierte que no queda loot disponible y explica que se apague el imán si el jugador desea apostar.
- Definir cómo se protege loot que aparece durante la apuesta, cómo se resuelven desconexión/muerte y cómo se calcula valor de una habilidad frente a energía.
- **Aceptación:** no puede apostarse loot inexistente, las probabilidades y pagos son consistentes y el minijuego no duplica ni borra recompensas de forma accidental.

## 6.6 Añadir maldiciones inversas de las grietas
**Origen:** [45] — **Dificultad estimada:** Alta.

- La grieta puede lanzar un proyectil/meteorito morado con partículas eléctricas púrpuras. Al golpear al jugador, mostrar una alerta grande y poética que anuncie una maldición sin dar una explicación técnica fría.
- La maldición se activa más tarde, en un momento aleatorio, preferiblemente cuando haya enemigos cerca. Efectos propuestos: invertir cámara, invertir controles, reducir temporalmente stats/habilidades a valores base, movimiento errático tipo borracho, reducir jugador y Sombra con movimiento lento, ampliar zonas de lava junto a huecos o crear fantasmas que “roban” tiles delante del jugador y los convierten brevemente en huecos.
- No activar todos los efectos a la vez por defecto. Diseñar cada efecto como variante independiente con duración, telegraph, feedback, límites de frecuencia y opción de evitar estados imposibles.
- **Aceptación:** cada maldición es legible, temporal y peligrosa sin causar una muerte arbitraria que el jugador no pueda interpretar.

## 6.7 Añadir un nivel de puzzles/escape room
**Origen:** [46] — **Dificultad estimada:** Alta.

- Un piso o sección combina acertijos y objetivos de escape. Los errores activan feedback peligroso: enemigos, ataques, maldiciones o fuego.
- Alinear el estilo de los acertijos con el lore indirecto y la fantasía oscura; evitar que el reto parezca un minijuego inconexo.
- **Aceptación:** el jugador puede entender las reglas, aprender de errores y completar el reto sin depender de ensayo ciego injusto.

## 6.8 Añadir un objeto/efecto visible relacionado con el átomo
**Origen:** [33] — **Dificultad estimada:** Media–alta.

- El átomo debe existir como objeto animado dentro del escenario, no únicamente como icono del HUD.
- Puede convertirse en una habilidad de jugador o centro; aún falta definir la función concreta. Mantener la temática científica/fantástica y evitar duplicar sin propósito el tema de los cuerpos solares de los centros.
- **Aceptación:** antes de programar el sprite/efecto, existe una función de gameplay aprobada que justifica su presencia.

---

# Fase 7 — Nuevos enemigos, bosses y temáticas de pisos

**Objetivo:** ampliar contenido luego de que las reglas compartidas de vida, targeting, spawn, colisiones, proyectiles y guardado sean fiables.

## 7.1 Nivel 2: grietas con tentáculos que repelen
**Origen:** [22] — **Dificultad estimada:** Alta.

- Las grietas del nivel 2 conservan sus ataques eléctricos y suman tentáculos alienígenas que manotean de forma aleatoria cuando reciben daño.
- Un tentáculo puede golpear y lanzar lejos a cualquier entidad cercana, incluidos jugadores, aliados y enemigos. Usar cooldown para permitir acercamientos melee y evitar una repulsión ininterrumpida.
- Parte del propósito es contrarrestar estrategias que hacen demasiado fácil atacar portales a distancia con flechas de luz.
- **Aceptación:** la grieta crea una zona de peligro con ventanas de oportunidad; el ataque respeta cooldown, radio y colisiones.

## 7.2 Boss del nivel 2: pirámide con espejos flotantes
**Origen:** [15] — **Dificultad estimada:** Alta.

- Boss con forma de pirámide con patas/rostro enfadado; su fantasía y escala deben encajar en una progresión hacia enemigos más mágicos.
- Lanza espejos que flotan y no tocan el piso. Si el jugador con la habilidad Sombra activa se acerca, cada espejo invoca una copia temporal con los mismos stats/ataques que su Sombra actual.
- Puede generar varias copias simultáneas (por ejemplo, tres espejos = tres sombras). Las copias duran un tiempo definido, no pueden recibir daño del jugador y desaparecen al expirar.
- Si la Sombra permanente está desactivada, los espejos no pueden reflejarla ni producir esas copias, aunque el boss aún puede atacar por otros medios.
- Cada espejo se rompe con un solo golpe de flecha o daga. Definir de forma inequívoca qué ataques puede realizar la copia y cómo evitar efectos recursivos.
- **Aceptación:** los espejos y copias generan presión sin crear copias infinitas ni dañar al juego por referencias circulares.

## 7.3 Boss de esfera Dyson y piso de robots
**Origen:** [32] — **Dificultad estimada:** Alta.

- Crear boss que se perciba como mini-sol potente rodeado de anillos que evocan la absorción de energía.
- Su tecnología se expresa con disparos, misiles dirigidos, misiles que caen del cielo y lanzallamas, no solo ataques mágicos genéricos.
- Asignarlo a un piso de temática robótica. La ubicación del piso debe confirmarse con el plan global de 7 niveles.
- **Aceptación:** identidad visual y repertorio de ataques tecnológicos reconocibles, con telegraph y contrajuego.

## 7.4 Boss numérico “infinito incompleto”
**Origen:** [43] — **Dificultad estimada:** Muy alta.

- Entidad roja en forma de símbolo de infinito abierto/incompleto, agresiva, que lanza muchos ataques numéricos de diferentes clases.
- Posible mecánica opcional: resolver ecuaciones bajo presión para esquivar/cancelar un ataque. Asegurar que el minijuego sea accesible, justo y tenga alternativa comprensible si el tiempo se agota.
- Al derrotarlo, su cuerpo permanece en el suelo y la llave se comporta como atraída por el jugador, pero se niega a alejarse demasiado del cadáver. Al interactuar, un mensaje aclara que el jugador debe llevar consigo al infinito/cuerpo para que la llave lo siga. La lógica y representación exactas de “llevar al infinito” quedan por diseñar.
- **Aceptación:** la mecánica de la llave se comunica visualmente y no bloquea el progreso si el jugador no entiende un texto escondido.

## 7.5 Araña de hueco de lava
**Origen:** [61] — **Dificultad estimada:** Alta; la regla de que la araña normal evite lava debe resolverse antes.

- Araña variante asociada a huecos con lava; usa telarañas incendiarias que inmovilizan y queman.
- Intensidad del daño y las partículas aumenta según ronda. El cuerpo y las patas deben verse en llamas y sus ataques pueden aplicar quemadura.
- **Aceptación:** la variante tiene reglas de navegación propias y no hereda accidentalmente la conducta que está prohibida a la araña normal.

## 7.6 Brainstorm de bosses mágicos adicionales
**Origen:** [16] — **Dificultad estimada:** Variable; primero diseño, luego implementación.

- Crear unas cinco propuestas nuevas con habilidades principales absurdas/sobrenaturales, priorizando ideas jugables distintas, no solo apariencias.
- Ideas semilla del usuario: **boss de deuda/billete** que lanza hojas que roban energía y rebajan upgrades; **boss-virus** que absorbe al jugador y exige una ráfaga de clics para escapar dentro de un límite de tiempo, con contador visual de clics necesarios/realizados.
- Las ideas deben respetar reglas de control, accesibilidad, lectura visual, dificultad y tema del piso asignado. Cada propuesta necesita objetivo, ataque principal, counterplay, escalado y riesgo de frustración antes de pasar a código.
- **Aceptación:** elegir y aprobar los bosses antes de añadirlos al backlog de implementación.

---

# Fase 8 — Tutorial, acompañante IA y nueva progresión del jugador

**Objetivo:** consolidar las explicaciones y los acompañantes del modo de un jugador antes de afrontar cooperativo local.

## 8.1 Rediseñar y condensar el tutorial
**Origen:** [24] y [2] — **Dificultad estimada:** Alta por integrar varios sistemas.

- Reducir la cantidad de pantallas y avances de diálogo; explicar las mecánicas esenciales en menos pasos, sin eliminar explicaciones indispensables.
- Mantener el tono poético/indirecto y usar parábolas o metáforas, no un manual seco.
- El centro ayuda a explicar el objetivo de piso, grietas, enemigos, bosses, tres llaves, decodificación de la puerta, escolta/protección y progresión.
- El jugador puede omitir el tutorial. Los elementos de tutorialización que aparecen al jugar normalmente deben seguir siendo comprensibles sin él.
- **Aceptación:** el jugador entiende el bucle principal con pocas interrupciones y conserva el tono narrativo.

## 8.2 Cinemática de reaparición con el gato brillante
**Origen:** [27] — **Dificultad estimada:** Alta.

- Solo se activa cuando el jugador muere, no cuando baja por primera vez a un piso.
- Un gato brillante desciende del cielo, sostiene al jugador, lo lleva a un lugar seguro, lo suelta y muestra un globo de diálogo corto antes de salir volando a toda velocidad hacia arriba, dejando partículas/chispas doradas.
- Preparar una lista de 33 frases motivadoras cortas, poéticas o literarias; deben animar al jugador a intentarlo de nuevo sin culpabilizarlo. Mantener texto legible y duración suficiente (alrededor de dos segundos para una frase corta, o la duración necesaria según longitud).
- Integrar la inmunidad de reaparición de la Fase 4 y no duplicar la lógica de respawn.
- **Aceptación:** la secuencia se entiende, no bloquea más de lo necesario y no se dispara en transiciones normales entre pisos.

## 8.3 IA de la novia como compañera de combate
**Origen:** diseño base inicial del usuario — **Dificultad estimada:** Muy alta; se implementa después de estabilizar combate y navegación.

- La novia sigue cerca al jugador, puede orientarse en todas direcciones, atacar y defenderse; debe evitar apuntar directamente al jugador o a los centros de energía, sin convertirla en una compañera infalible.
- Puede recibir daño, huir cuando la persiguen, buscar espacio para escapar y atacar si no tiene ruta clara de huida. Debe priorizar sobrevivir y ayudar, no bloquear al jugador.
- Puede golpear accidentalmente en casos excepcionales; esos fallos pueden recibir una reacción narrativa breve, pero la IA debe evitarlo en condiciones normales.
- Cuando acompaña al jugador, la Sombra del jugador sigue activa. La novia también tiene su propia Sombra/ataques según las reglas ya descritas; la lógica debe impedir friendly fire sobre jugador, novia, centros y aliados salvo que el juego defina otra cosa de manera explícita.
- Empieza con 30 % de la capacidad ofensiva relevante de la Sombra y puede llegar al 50 % con la mejora “Repartición de fuerzas”. Confirmar con código qué estadísticas comparte y cuáles son independientes.
- **Aceptación:** la IA acompaña y combate de manera útil, usa rutas legibles y rara vez interfiere con ataques/objetivos del jugador.

## 8.4 Desbloquear formas de combate para el jugador en pisos posteriores
**Origen:** [2] — **Dificultad estimada:** Alta.

- Propuesta: en el piso 2 desbloquear forma de guerrero, con mucha vida, menor velocidad y ataques melee de espada larga; en el piso 3 desbloquear mago. Los pisos siguientes pueden ofrecer nuevas formas/skins/habilidades con ataques base diferentes.
- Estas formas son una propuesta de progresión, no un sistema que deba implementarse de golpe. Definir armas, estadísticas, controles, compatibilidad con flechas y forma de cambiar entre ellas antes de programar.
- **Aceptación:** cada forma abre una estrategia diferente y no invalida ni rompe las habilidades ya obtenidas.

---

# Fase 9 — Final de campaña, rejugabilidad y modos extra

**Objetivo:** no trabajar estos elementos hasta que los siete pisos, el guardado, el combate y los centros formen un recorrido consistente.

## 9.1 Puzzle final de ordenar los centros de energía
**Origen:** [44] — **Dificultad estimada:** Muy alta.

- En el último piso, el jugador debe ubicar los centros en pilares/puntos de conexión siguiendo un orden inverso al orden en que se desbloquearon.
- La relación correcta se revela por caminos estrechos, sinuosos, poco visibles y con cruces. El final de cada camino indica qué centro espera recibir energía.
- Una conexión incorrecta genera en alrededor de un segundo una ronda de enemigos; cada error aumenta la fuerza de los grupos.
- El jugador puede resolverlo estudiando caminos, probando con riesgo controlado o deduciendo el orden inverso. Debe existir una forma de detectar si falta un centro que el jugador decidió no llevar consigo. La nota original queda cortada en este punto, así que el caso de centro faltante requiere definir diseño.
- **Aceptación:** el puzzle es difícil pero legible y no hace imposible terminar la partida si falta un centro, salvo que se decida explícitamente que traerlos todos es obligatorio.

## 9.2 Final del juego: rescate del gato, cierre y secuencia poética
**Origen:** [18] reinterpretado con el lore vigente — **Dificultad estimada:** Muy alta; diseño pendiente.

- La condición narrativa innegociable es llegar al piso más profundo y rescatar al gato del jugador. Sustituir cualquier referencia antigua a rescatar princesa/rey como objetivo principal.
- La idea antigua del clímax incluía: 7 pilares estructurales, de los que se destruye una cantidad aleatoria no anunciada para iniciar el colapso; un boss final tipo dragón que bloquea la salida; una pelea durante una subida contrarreloj; la torre cada vez más destruida/inclinada en la representación del minimapa; cámara temblorosa y quizá rotación; huecos de lava que lanzan meteoritos/explosiones; y una condición de muerte súbita si se llega al final sin derrotar al boss. Son propuestas, no requisitos aprobados.
- El antiguo epílogo planteaba que el gato (ahora el gato rescatado por el jugador, no “el gato de una princesa”) necesitara energía para ayudar al jugador y a su compañera a volar; una secuencia ascendente con aura dorada, salida al espacio esquivando meteoritos/planetas y llegada a un planeta verde/natural, donde se ve a otros aventureros con sus compañeros y gatos. El cierre sería silencioso, sin moraleja explicada, para que el jugador saque su conclusión.
- El objetivo narrativo ahora es llegar al piso más profundo y rescatar al gato. Cualquier fase de huida/ascenso puede diseñarse **después del rescate** si sigue teniendo sentido. No mover la ubicación del gato al techo ni convertir el rescate de la novia en la misión sin confirmación del usuario.
- La antigua idea de decidir salvar princesas/seguir rescatando otras y reiniciar torres no forma parte del lore vigente. La rejugabilidad tras completar una misión debe aprobarse como sistema separado; no asumir que el jugador dona energía, reinicia una campaña infinita o pierde progreso automáticamente.
- **Aceptación:** el final cierra emocionalmente la misión del gato, mantiene el estilo narrativo indirecto y no revive el lore descartado.

## 9.3 Dificultad Infierno
**Origen:** [18] y aclaración posterior — **Dificultad estimada:** Alta.

- Desbloquear solo después de completar Difícil.
- Diseñarla como aproximadamente el doble de difícil que Difícil, con estadísticas/spawns/trampas ajustados de manera consistente.
- Propuesta original: añadir zonas de lava en todos los huecos y combinar peligros que en dificultades anteriores aparecen por separado, como huecos de lava y escaleras/spawns. Confirmar que esa regla sigue teniendo sentido con el mapa final.
- **Aceptación:** Infierno se desbloquea correctamente, es claramente más dura que Difícil y sigue siendo posible con habilidad; no se confunde con la dificultad elegida de partidas anteriores.

## 9.4 Estadísticas, ranking y resultados narrativos de la misión
**Origen:** [26] — **Dificultad estimada:** Alta.

- Contar muertes/intentos, tiempo y energía obtenida. Usar esos datos para evaluar el desempeño por piso y al final.
- Diseñar una fórmula que combine esfuerzo, tiempo, recursos y resultados, sin premiar solo la velocidad o penalizar en exceso experimentar.
- Crear varios outcomes con reflexiones poéticas/humorísticas sobre el estilo de juego y sugerencias para mejorar tanto dentro del juego como en general. Aclarar que son interpretaciones lúdicas de esa partida, no análisis psicológico ni consejos profesionales.
- **Aceptación:** los datos se recopilan correctamente y la evaluación explica en qué observaciones del gameplay se basa.

## 9.5 Sistema de slots con historial de partidas completadas
**Origen:** [18] y [60] — **Dificultad estimada:** Alta, posterior a corregir guardado.

- Cada slot debe señalar si ya se completó una misión, con qué dificultad y cuántas veces se reinició/terminó en ese slot. Ofrecer un resumen ampliado de estadísticas de las partidas anteriores.
- Iniciar una nueva partida en un slot completado reinicia el progreso jugable a cero, pero mantiene la huella/historial visible, si ese comportamiento se confirma como diseño final.
- Completar una partida debe guardar con seguridad los datos del final sin producir un estado intermedio corrupto.
- **Aceptación:** el historial sobrevive a reinicios del slot y la partida nueva no hereda energía ni habilidades de la partida anterior.

## 9.6 Multijugador local con segundo jugador
**Origen:** planteamiento inicial y [18.1] como alternativa antigua — **Dificultad estimada:** Muy alta; fase posterior.

- El modo cooperativo local queda para después de completar/estabilizar los siete pisos en single-player.
- Diseño base original: jugador principal con teclado/ratón y segundo jugador de apoyo mediante dos crucetas para movimiento/apuntado y un botón de disparo/acción; el segundo no accede al ratón salvo que se intercambie quién controla el personaje/interfaz principal.
- Considerar un intercambio del rol de jugador principal: cambiar quién tiene acceso a tienda/HUD/mejoras y transferir visualmente la proporción de energía/poder correspondiente entre ambos personajes. La propuesta de transferencia visual simultánea y porcentajes debe verificarse y detallarse antes de implementarla.
- Antes se propuso intercambiar la distribución del poder/energía mediante una fusión visual, pero las notas antiguas también incluyen sistemas de género, rey/princesa y esposas que **no se consideran canon ni requisitos activos**. Conservar únicamente la idea general de cooperación local si se confirma.
- Hay que definir dispositivos, controles remapeables, cámara, uso de tienda/HUD, propiedad de energía/mejoras, daño aliado, y cómo se representan Sombra y centro en coop antes de implementar.
- **Aceptación:** ambos jugadores pueden combatir de forma clara y cambiar funciones sin perder recursos, romper la interfaz ni duplicar estados.

---

# Fase 10 — Ideas de diseño sin especificación suficiente

Estas ideas deben quedarse en la lista de exploración hasta convertirlas en requisitos claros y probar que refuerzan el núcleo del juego.

## 10.1 Cinco ideas nuevas de bosses
**Origen:** [16].

- Preparar cinco conceptos distintos y elegir solo los que aporten una decisión de combate real.
- Semillas confirmadas para explorar: deuda/billete que roba energía y degrada upgrades; virus que absorbe al jugador y exige clics rápidos para liberarse.
- Otros conceptos deben inventarse como propuestas, no asumirse implementados ni canonizados.

## 10.2 Mecánica de átomo en escena
**Origen:** [33].

- Falta decidir si el átomo es una habilidad, un objeto de puzzle o una interacción de centro. Elegir función antes de hacer sprites.

## 10.3 Variantes de retos para puertas de entrada
**Origen:** [2].

- Explorar ganzúa, patrones rítmicos, contraseñas o seleccionar una llave entre muchas. No implementar todas a la vez: elegir un prototipo y medir si añade tensión sin frenar demasiado el combate.

## 10.4 Contenido procedural y ampliación de mapas
**Origen:** [56] y [14].

- Oscuridad, huevos secretos y mayor cantidad de rooms deben probarse de forma modular y medir impacto en rendimiento, navegación, generación y guardado.

## 10.5 Ideas de lore antiguas que deben excluirse
**Origen:** [18] y [18.1].

- No utilizar como requisitos activos: misión principal de rescatar princesa/rey, elección de género para invertir el lore, dos personajes masculino/femenino que reemplazan la Sombra, y cadenas/esposas como justificación central del vínculo temporal.
- La compañera actual es la novia que puede acompañar al jugador; el gato del jugador es el objetivo del rescate. El bucle temporal sigue siendo la explicación base de la reaparición, salvo nueva decisión del usuario.

---

# Índice de referencia rápida por idea original

| Origen | Dónde quedó organizado |
|---|---|
| Nota de centros de energía y movimiento | Reglas base; Fases 5.2–5.4 |
| 1 | 5.4 Nuevos centros de energía |
| 2 | 5.1 Transición entre pisos; 8.4 formas de combate; 10.3 retos de puertas |
| 7 | 1.1 Vida de bosses |
| 8 | 1.4 alerta; 2.10 transferencia visual; 5.3 donación |
| 9 | 2.8 serpiente de veneno |
| 11 | 4.1 spawns de rondas |
| 14 | 6.4 huevos secretos |
| 15 | 7.2 boss pirámide/espejos |
| 16 | 7.6 y 10.1 ideas de bosses |
| 17 | Nivel zombie pendiente de plan global; ver nota debajo |
| 18 | 9.2 final reescrito; 9.3 Infierno; 9.5 historial de slots |
| 18.1 | 9.6 coop: conservar solo lo que no contradiga el lore actualizado |
| 19 | 1.6 comunicar huecos con escaleras |
| 20 | 1.2 posición de iconos de habilidades |
| 21 | 1.7 flecha eléctrica cura centro |
| 22 | 7.1 tentáculos de grietas del nivel 2 |
| 23 | 3.7 esquiva del centro |
| 24 | 8.1 tutorial |
| 25 | 3.1 y 2.9 araña/flecha de luz/animación |
| 26 | 9.4 evaluación de misión |
| 27 | 8.2 respawn con gato brillante |
| 28 | 2.2 profundidad de nieve/hielo |
| 29 (targeting) | 4.2 selección de objetivos |
| 29 (flechas al vacío) | 2.3 flechas que caen |
| 30 | 3.2–3.3 telaraña y HP de araña |
| 31 | 2.7 prisión mágica del gato |
| 32 | 7.3 esfera Dyson/robots |
| 33 | 6.8 átomo animado |
| 34 | 3.8 centros y puertas |
| 35 | 3.5 daño del boss goblin de espada |
| 36 | 2.6 collider invisible |
| 37 | 4.3 respawn en hueco |
| 38 | 2.1 orden de profundidad por Y |
| 39 | 4.5 regeneración de grieta final |
| 40 | 3.6 colisiones del boss de emboscada |
| 41 | 4.4 inmunidad de respawn |
| 42 | 4.9 movimiento por cuadrícula |
| 43 | 7.4 boss infinito incompleto |
| 44 | 9.1 puzzle final de centros |
| 45 | 6.6 maldiciones inversas |
| 46 | 6.7 escape room |
| 47 | 6.1 flecha telaraña adhesiva |
| 48 | 6.5 dados de la suerte |
| 49 | 2.4 orientación al respawn |
| 50 | 4.8 distribución de enemigos |
| 51 | 2.5 caída a huecos |
| 52 | 1.5 puerta de hierro |
| 53 | 5.2 movimiento manual del centro |
| 54 | 4.1 spawns bloqueados; 5.5 descanso de boss |
| 55 | 1.3 tooltips y tipografía HUD |
| 56 | 6.2 oscuridad y candelabros |
| 57 | 6.3 minimapa ampliable |
| 58 | 4.6 persistencia de llaves/grietas/candados |
| 59 | 4.9 cuadrícula y telarañas |
| 60 | 4.7 slots y nombres; 9.5 historial |
| 61 | 3.4 araña normal evita lava; 3.9/7.5 araña de lava |
| 62 | Sin descripción en la nota original; pendiente de recibir contenido. |

### Nota sobre el nivel 3 de zombies

La propuesta original [17] especifica que el tercer piso tenga temática de zombies y solo enemigos/bosses zombis, con la idea de que los zombies dominan/atacan a las demás criaturas. Aún falta diseñar enemigos, boss, mecánicas y cómo encaja con las formas de combate desbloqueables. Se incorpora como tarea de diseño del mapa global de niveles, antes de producir los enemigos definitivos.

---

# Primeros trabajos recomendados para probar el flujo

Empezar con tareas pequeñas y verificables, evitando de entrada los bugs de persistencia y spawns:

1. **1.1 — Corregir barras de vida de bosses.** Requiere localizar prefab/script del boss, UI de HP y sorting/Canvas.
2. **1.2 — Reubicar iconos de habilidades.** Requiere localizar el prefab/canvas del HUD y revisar anchors/coordenadas.
3. **1.3 — Tooltips de tienda y tipografía HUD.** Requiere ubicar el prefab/script de tienda y el componente que crea la etiqueta al pasar el cursor.
4. **1.4 — Alerta cerrable del nuevo centro.** Solo después de ubicar el flujo de despertar/donar y el componente visual de alerta.

Para cualquiera de estas tareas, antes de escribir el prompt final para Claude, recoger en Unity: nombre de la escena activa, GameObject relevante en Hierarchy, prefab asociado (si existe), script(s) conectados al componente, y una captura de Inspector. Si el usuario tiene terminal o IDE disponible, incluir también las rutas de los archivos fuente y el fragmento relevante. No adjuntar carpetas completas ni pedir a Claude una búsqueda sin acotar cuando se puede localizar la referencia directamente.
