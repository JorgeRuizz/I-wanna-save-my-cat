# Plan 2 --- Ajustes, mecánicas nuevas e ideas de desarrollo

**Proyecto:** *I Wanna Save My Cat*\
**Objetivo:** organizar las propuestas en tareas independientes,
ordenadas de menor a mayor dificultad y consumo estimado de tokens para
implementarlas con Claude.

> **Importante:** el orden es una estimación inicial. Claude debe
> inspeccionar el código antes de editar, porque una tarea aparentemente
> pequeña puede depender de sistemas compartidos. Ejecuta cada tarea por
> separado, pruébala y actualiza el plan antes de continuar. Las ideas
> grandes se mantienen como propuestas de largo plazo y no deben
> implementarse anticipadamente.

## Criterios para trabajar con este plan

-   **Tokens bajos:** cambios localizados, visuales o de parámetros
    existentes.
-   **Tokens medios:** comportamiento de una entidad o sistema
    existente, con pruebas de regresión.
-   **Tokens altos:** interacción entre varios sistemas, persistencia,
    UI nueva, progresión o contenido procedural.
-   **Tokens muy altos:** sistemas transversales, varias dependencias,
    nuevas interfaces y mecánicas conectadas.
-   Antes de cada tarea, inspeccionar la implementación existente,
    localizar la fuente de verdad y reutilizar patrones actuales.
-   Evitar refactorizaciones amplias e implementar solo el alcance de la
    tarea actual.
-   Al finalizar, probar los criterios de aceptación y reportar archivos
    modificados, comportamiento validado y pendientes.

------------------------------------------------------------------------

# Nivel 1 --- Cambios pequeños y localizados

*Menor dificultad y menor consumo estimado de tokens.*

## 1. Mejorar la animación de movimiento de la araña

**Estimación:** baja.

Cuando la araña está muy herida, su movimiento de patas tiene una
animación más articulada y natural. Usar ese movimiento como animación
predeterminada, en lugar del movimiento actual que parece arrastrar las
patas estiradas.

-   Reutilizar la animación articulada existente como movimiento normal.
-   Ajustar la velocidad de desplazamiento para que coincida con el
    ritmo de la animación.
-   Mantener la coherencia entre animación y velocidad real.

**Aceptación:** la araña camina naturalmente desde el inicio, no parece
deslizarse y su estado de herida no rompe ni duplica la animación.

## 2. Ajustar el color y los límites de las tinieblas

**Estimación:** baja--media.

-   Cambiar el color de las tinieblas a gris opaco; evitar el negro
    excesivamente oscuro.
-   Las zonas oscuras deben respetar las paredes y no atravesarlas.
-   Las paredes deben actuar como límites de la oscuridad.
-   Evitar que el jugador aparezca inicialmente en una zona de
    tinieblas, si existe una posición segura alternativa.

**Aceptación:** color legible, oscuridad bloqueada por paredes y
aparición inicial segura cuando sea posible.

## 3. Rebote de flechas al chocar con una pared

**Estimación:** baja--media.

Cuando una flecha golpea una pared, debe perder toda su velocidad, girar
visualmente hacia la dirección contraria y caer al suelo antes de
desvanecerse.

**Aceptación:** no conserva impulso ni atraviesa la pared; el giro
comunica el rebote y luego cae y desaparece.

## 4. Ajustar la duración aleatoria de las maldiciones de grieta

**Estimación:** baja--media.

Aumentar la variabilidad de la duración de las maldiciones. El límite
máximo debe poder llegar hasta tres veces el máximo actual.

**Aceptación:** duración aleatoria dentro de un rango válido, máximo de
hasta 3× el límite actual y limpieza correcta del estado al terminar.

## 5. Corregir la entrega de habilidades al liberar gatos atrapados

**Estimación:** media.

La entrega de habilidades al liberar un gato parece inconsistente: en
algunas pruebas pasan varios minutos sin recibir ninguna habilidad,
mientras que antes podían aparecer demasiadas de golpe.

-   Inspeccionar probabilidades, temporizadores, condiciones de
    elegibilidad y límites actuales.
-   Evitar tanto la ausencia prolongada de recompensas como la entrega
    caótica de 5--6 habilidades simultáneas.
-   Mantener las reglas de rareza o progresión existentes, si las hay.

**Aceptación:** recompensas según las condiciones configuradas, sin
ráfagas no deseadas. Usar registros de diagnóstico solo si ayudan a
encontrar la causa.

## 6. Prioridad de ataque contra aliados convertidos con flechas de luz

**Estimación:** media.

Si un aliado convertido está atacando a un enemigo desde cerca y el
jugador está lejos y no lo está atacando, el enemigo debe priorizar
defenderse del aliado que lo está atacando.

**Aceptación:** la selección de objetivo considera amenaza, distancia y
ataques recibidos, sin romper la persecución normal cuando el jugador sí
es la amenaza principal.

------------------------------------------------------------------------

# Nivel 2 --- Comportamiento de combate moderado

*Consumo bajo--medio a medio.*

## 7. Ataque de grieta: parvada de vampiros

**Estimación:** media.

Crear un ataque común de grieta que genere una parvada de vampiros
cruzando el área en una dirección determinada.

-   Tamaño de la parvada aleatorio.
-   Velocidad, separación, distribución y formación variables.
-   Movimiento coordinado, rápido y difícil de esquivar, pero no
    imposible.
-   Cada vampiro tiene 1 HP y no necesita barra de vida.
-   Muere con un golpe, incluso de daga o habilidad especial.
-   Loot muy poco probable y limitado a energía, para evitar que
    matarlos sea demasiado rentable.

**Aceptación:** variedad sin atascos, movimiento coordinado y loot con
baja probabilidad.

## 8. Ataque de grieta: nubes con fuego coordinado alrededor de un hueco

**Estimación:** media.

Además del ataque normal de las nubes que lanzan fuego en posiciones
aleatorias del piso, permitir que ocasionalmente y sin aviso previo
coordinen un ataque alrededor de un hueco seleccionado al azar.

-   Seleccionar un hueco válido como objetivo.
-   Las nubes presentes participan y disparan más rápidamente alrededor
    del hueco.
-   Mantener la imprevisibilidad sin eliminar toda oportunidad de
    reacción.

**Aceptación:** el ataque normal sigue funcionando y el ataque
coordinado se activa aleatoriamente sin usar posiciones inválidas.

## 9. Ataque de maldición de grieta contra enemigos

**Estimación:** media.

La maldición debe afectar también a enemigos, no solo al jugador.
Adaptar los efectos compatibles con su arquitectura: quedar inmóviles,
dormidos con animación "Zzz", perder control de movimiento o moverse
caóticamente.

**Aceptación:** los enemigos válidos reciben el efecto y recuperan su
comportamiento al terminar; no quedan atascados en un estado de
maldición.

## 10. Muerte del jugador: estallido y pérdida de energía no gastada

**Estimación:** media--alta.

Al morir, el jugador expulsa de forma brusca la energía no gastada en
todas direcciones. Esto refuerza el incentivo de cuidar las vidas y
gastar energía en lugar de acumularla indefinidamente.

-   La intensidad depende de la dificultad, con un rango aleatorio.
-   El daño del golpe mortal influye en la intensidad: un golpe fuerte
    tiende a producir un estallido mayor y uno leve, uno menor, en
    relación con el HP máximo.
-   Las monedas salen despedidas con física de rebote.
-   Algunas monedas chocan con paredes, rebotan y caen al suelo
    perdiendo impulso.
-   Otras pueden atravesar el límite y perderse en el vacío, según su
    velocidad y las reglas físicas del juego.
-   La energía que cae en huecos o fuera del mapa se considera perdida.

**Idea adicional pendiente de definir:** si el jugador cae en un hueco,
el gato podría cobrar una cuota aleatoria de la energía disponible para
traerlo de vuelta, proporcional a lo que tenga y acompañada de una frase
aleatoria. Definir si esta cuota se suma a la pérdida por estallido o si
se aplica solo en casos concretos para evitar castigar dos veces la
misma muerte.

**Aceptación:** las monedas no se duplican ni quedan inaccesibles por
errores de física; energía recuperable y perdida se distinguen
correctamente y la muerte/respawn funciona aunque parte de la energía
salga del mapa.

------------------------------------------------------------------------

# Nivel 3 --- Cambios de UI e interacción

*Consumo medio; requieren integración con el HUD y los sistemas
existentes.*

## 11. Ocultar el HUD del jugador al abrir un minijuego

**Estimación:** media.

Cuando el jugador abre un minijuego, ocultar la interfaz del gameplay
real: botones de menú, tienda, barras de HP y demás indicadores.
Mantener únicamente el preview de cámara necesario para jugar.

La intención es que el jugador se concentre en el minijuego y pierda
acceso visual inmediato al estado de salud del gameplay real. Como el
juego continúa corriendo en segundo plano, podría sufrir daño mientras
juega.

**Aceptación:** HUD oculto al abrir, preview y controles del minijuego
intactos, HUD restaurado al cerrar y mundo sin pausa accidental si
actualmente sigue activo.

## 12. Botón «Comprar ronda N»: bloqueo informativo y guía

**Estimación:** media.

Cuando el jugador reúne la energía necesaria, el botón debe parecer
disponible, pero al pulsarlo informa que para desbloquear por completo
esa ventaja primero debe avanzar hasta el nivel 2 del centro de energía,
donde aprende a abrir los tres candados.

Opciones de la alerta: - **Volver:** cierra la alerta sin realizar la
compra. - **¿Cómo desbloquearlo? Guía:** abre el libro de asistencia del
gato en la sección de bookshelfs.

La guía muestra mensajes cortos y contextuales sobre el requisito,
además de la información normal de esa sección.

**Aceptación:** tener energía suficiente no evita el requisito; volver
no modifica el estado. Si el libro de asistencia aún no existe,
documentar la dependencia en vez de crear un sistema paralelo.

## 13. Libro de la asistencia del gato: guía de juego

**Estimación:** alta.

Crear un libro de ayuda con un icono minimalista dorado de gato y
apariencia de energía dorada. Será una guía interactiva mediante
opciones predefinidas, no un chatbot libre.

-   Respuestas guía escritas previamente.
-   Opciones seleccionables para aprender mecánicas.
-   Cada habilidad o mecánica que el jugador desbloquee o vea por
    primera vez se registra como descubierta.
-   Entradas descubiertas recientemente deben identificarse como nuevas.
-   Secciones de índice para bookshelfs, minijuegos, centros de energía,
    mecánicas y usos de energía.
-   La sección de bookshelfs permite consultar minijuegos e información
    con el patrón de dos páginas y botón Play.
-   La sección de centros de energía explica los centros descubiertos y
    sus características.
-   El jugador puede navegar por secciones descubiertas mediante la luz
    (haber visto o interactuado con una mecánica) y por habilidades
    aprendidas y usos de energía conocidos.

**Aceptación:** no presenta como descubierta información que el jugador
nunca vio o desbloqueó; el registro de descubrimientos es consistente y
la navegación no duplica contenido.

## 14. Habilidad de cámara/vigía para observar y controlar aliados

**Estimación:** alta.

Crear una habilidad activable/desactivable que permita controlar una
cámara secundaria y elegir a qué aliado observar.

-   Prioridad automática según daño o amenaza.
-   Selección manual de un aliado para fijar el enfoque.
-   Posibilidad de dejar la cámara fija en una posición elegida por el
    jugador.
-   La habilidad también permite golpear centros de energía como en el
    minijuego 1: el clic derecho produce un golpe de daga de 360 grados
    que mueve el centro en la dirección deseada.
-   La cámara debe sentirse como una pantalla táctil que permite vigilar
    e interactuar con el mundo.

**Aceptación:** activación/desactivación segura, objetivo estable cuando
se fija manualmente y golpe que reutiliza el sistema de
movimiento/impacto existente.

------------------------------------------------------------------------

# Nivel 4 --- Mecánicas con varias reglas conectadas

*Consumo medio--alto o alto.*

## 15. Tutorial: meteorito de impacto variable y goblin aliado secreto

**Estimación:** media--alta.

### Meteorito

El meteorito que crea el agujero de 4×4 para bajar al primer nivel debe
poder impactar en distintas zonas válidas del techo del tutorial.

-   Solo seleccionar zonas con piso válido.
-   Mantener al menos una cuadrícula de separación respecto a los huecos
    de aparición.
-   No apuntar a zonas que puedan impactar al jugador, al centro de
    energía, al gato o a un goblin convertido en aliado.
-   Validar de nuevo la seguridad justo antes del impacto.
-   Si no hay posición segura, buscar otra; no forzar un impacto
    peligroso.
-   Mantener el tamaño del agujero y el flujo actual de transición.

### Easter egg: goblin aliado

Si el jugador convierte a un goblin en aliado y lo empuja con la daga
hasta que caiga por el agujero de transición, ese goblin debe comenzar
el primer nivel como aliado.

-   Detectar que es un aliado convertido y que cayó por el agujero de
    transición.
-   Conservar la entidad o transferir su estado sin duplicarla.
-   No cambiar el comportamiento de goblins no convertidos ni de caídas
    producidas por otras causas.

**Aceptación:** impacto variable y seguro; agujero funcional; goblin que
cumple las condiciones llega como aliado.

## 16. Habilidad de libro «Aprende donde quieras»

**Estimación:** alta.

Esta habilidad activa un botón en el HUD que abre directamente el
bookshelf con el catálogo de minijuegos desbloqueado hasta el nivel
actual.

### Progresión

-   En el nivel 1 aparecen los tres minijuegos del nivel 1.
-   En el nivel 2 aparecen los seis minijuegos acumulados.
-   El catálogo crece conforme avanza el jugador, hasta los 21
    minijuegos planificados.
-   Cada minijuego enseña una mecánica sencilla inspirada en tipos de
    gameplay conocidos, con margen para aumentar la dificultad.
-   Si el jugador completa el tercer minijuego del nivel sin haber
    obtenido esta habilidad como loot, mostrar antes de empezar el nivel
    que «Aprende donde quieras» es una de las recompensas por vencerlo.
-   Crear un sprite de libro cerrado para representar la habilidad.

### Mejora

La habilidad tendrá cinco niveles: - Nivel 1: +20% de recompensa al usar
bookshelfs generados en el mapa. - Nivel 2: +40%. - Nivel 3: +60%. -
Nivel 4: +80%. - Nivel 5: +100%.

Usar el libro desde el HUD otorga la recompensa normal. Usar un
bookshelf del mapa puede otorgar recompensa adicional según el nivel de
mejora. Los bookshelfs del mapa pueden aparecer cerca de huecos, grietas
u otros peligros.

**Pendiente:** definir qué significa exactamente "recompensas y
aprendizajes", cómo se calcula y redondea el porcentaje y qué
recompensas quedan excluidas para evitar duplicaciones.

**Aceptación:** el catálogo refleja el progreso real; el botón solo
funciona cuando corresponde y la recompensa adicional se aplica solo al
bookshelf del mapa.

## 17. Trampa electrificante: compra, colocación, activación y mejora

**Estimación:** alta.

Crear una trampa electrificante que afecte a enemigos dentro de un área,
pero que no dañe al jugador ni a los centros de energía. Estos tendrán
un tipo de escudo blanco electrificado con apariencia de huevo que los
persigue dentro del rango de ataque de la trampa.

### Flujo de uso

1.  El jugador compra la trampa en la tienda.
2.  Al activarla, aparece un preview del área que se electrificará.
3.  El jugador confirma la ubicación.
4.  Aparece un switch para encender o apagar la trampa.
5.  Cuando el jugador está cerca de la palanca, aparece un botón para
    abrir el libro informativo. El libro no pausa el juego y el jugador
    puede recibir daño.
6.  El preview de cámara se enfoca en el jugador, siguiendo el patrón de
    los minijuegos.
7.  Al hacer clic en el botón de cámara/preview, este también sirve para
    cerrar el libro.

### Lentitud de enemigos

-   Sin mejoras: la electricidad ralentiza un 30% a los enemigos que la
    pisan.
-   La mejora permite aumentar la ralentización hasta un 90%.
-   Funciona como un banco o batería: solo utiliza la energía/monedas
    depositadas por el jugador.
-   Cuanta más energía se deposita, mayor es el porcentaje de
    ralentización.
-   La reserva se consume lentamente conforme los enemigos utilizan la
    red eléctrica.
-   Al agotarse el excedente, la ralentización baja progresivamente
    desde el porcentaje mejorado hasta el 30% base, sin cobro adicional.
-   El jugador puede depositar suficiente energía para alcanzar el 90% y
    mantenerlo más tiempo mediante un excedente.

**Aceptación:** la trampa no daña entidades protegidas; preview,
confirmación y switch funcionan; la reserva se consume de forma
coherente y, al agotarse, se conserva el efecto base del 30%.

## 18. Ayudas y checkpoints dentro de minijuegos

**Estimación:** muy alta.

### Ayuda tras varios intentos

Tras los primeros 10 intentos fallidos, el jugador ofrece ayuda desde un
diálogo sin pausar el minijuego: bajar la dificultad. Incluir tres
frases motivacionales distintas que animen a comenzar desde una
dificultad menor.

### Checkpoints según dificultad

-   **Difícil:** 1 checkpoint caro a mitad del recorrido.
-   **Normal:** 3 checkpoints de costo medio, aproximadamente cada
    tercio.
-   **Fácil:** 4 checkpoints baratos.

### Formas de pago

El jugador puede pagar con monedas de energía o flechas de luz. Si
utiliza una flecha, debe acertar al checkpoint; si falla, pierde la
flecha.

Al activarse, el checkpoint electrifica de forma controlada al centro
para impulsarlo un número de losas según la dificultad. Después, el
jugador comenta que este método requiere puntería.

### Riesgo de quedarse sin recursos

Si el jugador eligió pagar con flechas y se queda sin ellas, no puede
pagar el checkpoint ni atravesar los huecos que bloquean el pasillo. Al
intentar disparar con cero flechas, aparece un diálogo que explica que
no puede avanzar y ofrece reiniciar o explorar.

La opción de explorar plantea un secreto: ciertas paredes ocultas pueden
perder su colisión al ser tocadas, caer con una animación de gravedad y
revelar un piso con apariencia de universo negro y relieves blancos como
estrellas. Referencia visual: `captura_piso_universo.png`, si está
disponible en el proyecto.

**Aceptación:** ayudas oportunas, costo/cantidad/posición correctos,
flecha consumida incluso al fallar, bloqueo por falta de recursos
detectado y ruta secreta que no atrape al jugador permanentemente.

------------------------------------------------------------------------

# Nivel 5 --- Minijuegos y progresión de aprendizaje

*Consumo alto; implementar por etapas independientes.*

## 19. Minijuego 2: puzzle lógico de circuitos y candados

**Estimación:** alta--muy alta.

Cambiar la idea anterior del minijuego 2 (saltar hacia arriba): ese
concepto se reserva para el minijuego 3. El minijuego 2 será un puzzle
lógico con el centro de energía.

### Mecánica de losas

-   El jugador gira losas del piso que muestran circuitos lógicos.
-   Cada giro cuesta 1 unidad de energía.
-   Una losa puede girarse hasta cuatro veces.
-   El puzzle enseña operadores lógicos básicos mediante gameplay.
-   El objetivo es conectar correctamente el circuito para alcanzar el
    candado.

### Hackeo

-   El centro debe colocarse en una losa inicial con un diseño que
    indique dónde conectarse.
-   Al acercar el centro, aparece la opción de intentar desactivar la
    seguridad.
-   Cada intento cuesta 5 de energía.
-   Al pagar, el centro se centra automáticamente en la losa, queda
    sostenido visualmente, brilla intensamente y activa el circuito.
-   La electricidad avanza losa por losa hacia un candado eléctrico
    grande con dos conexiones.
-   Si el circuito está bien resuelto, la conexión llega al candado y se
    revela una clave aleatoria con una animación de desbloqueo.
-   El centro aprende la clave necesaria para abrir los candados.

### Tres candados

El minijuego enseña a resolver tres candados, aumentando progresivamente
la dificultad, el tamaño del circuito y la cantidad de losas que deben
girarse.

**Aceptación:** giros e intentos descuentan la energía correcta; los
circuitos incorrectos no desbloquean; el circuito correcto muestra la
conexión y revela la clave; la dificultad crece progresivamente.

## 20. Minijuego 3: ascenso de plataformas y operaciones matemáticas

**Estimación:** alta--muy alta.

El objetivo es subir por plataformas que rebotan al centro de energía
hacia plataformas más altas. La distancia objetivo depende de la
dificultad.

### Plataformas y progresión

-   Las plataformas se organizan visualmente en grupos irregulares de
    tres por piso.
-   No deben estar perfectamente alineadas horizontalmente; el patrón
    debe sentirse caótico y variable.
-   Al alcanzar cada nuevo piso, el jugador resuelve una operación
    matemática rápida.
-   Debe caer sobre la plataforma que contiene la respuesta correcta.
-   Las plataformas con respuestas incorrectas parecen sólidas, pero no
    lo son; caer en ellas provoca perder el intento.

### Rebotes según dificultad

-   **Fácil:** 3 rebotes disponibles en la plataforma actual.
-   **Normal:** 2 rebotes.
-   **Difícil:** 1 rebote; obliga a elegir rápidamente la respuesta y
    avanzar.

**Aceptación:** rebotes según dificultad, operaciones y respuestas
coherentes, plataformas incorrectas provocan el fallo esperado y el
diseño no genera saltos imposibles.

------------------------------------------------------------------------

# Nivel 6 --- Sistemas transversales y personalización

*Consumo muy alto; planificar por fases y dependencias.*

## 21. Personalizador de skins (largo plazo)

**Estimación:** muy alta.

Crear un sistema para personalizar skins desbloqueadas mediante
accesorios y ajustes controlables por código.

**Primera fase recomendada** - Definir cómo se representa una skin y qué
partes pueden personalizarse. - Establecer un sistema de accesorios y
parámetros permitidos. - Mantener separados los datos de configuración y
la representación visual. - Crear una interfaz solo después de validar
la estructura de datos.

**Pendiente:** definir accesorios, cómo se desbloquean, si afectan solo
la apariencia y cómo se guardan las configuraciones.

------------------------------------------------------------------------

# Orden recomendado de ejecución

Este orden prioriza tareas pequeñas y verificables. Las dependencias
pueden cambiarlo después de inspeccionar el proyecto.

1.  Animación de la araña.
2.  Color y límites de las tinieblas.
3.  Rebote de flechas.
4.  Variación de duración de maldiciones.
5.  Entrega de habilidades al liberar gatos.
6.  Prioridad de ataque contra aliados convertidos.
7.  Parvada de vampiros.
8.  Ataque coordinado de nubes de fuego.
9.  Maldición de grieta contra enemigos.
10. Estallido y pérdida de energía al morir.
11. Ocultar HUD al abrir minijuegos.
12. Bloqueo informativo de «Comprar ronda N».
13. Libro de asistencia del gato.
14. Cámara/vigía para aliados y centros de energía.
15. Meteorito variable y goblin aliado en el tutorial.
16. Habilidad «Aprende donde quieras».
17. Trampa electrificante y su reserva de energía.
18. Ayudas, checkpoints y ruta secreta en minijuegos.
19. Minijuego 2 de circuitos lógicos.
20. Minijuego 3 de plataformas y matemáticas.
21. Personalizador de skins.

------------------------------------------------------------------------

# Dependencias y decisiones pendientes

-   **Libro de asistencia:** requiere un registro fiable de mecánicas
    vistas, habilidades desbloqueadas y progreso.
-   **Aprende donde quieras:** requiere catálogo de minijuegos,
    desbloqueos por nivel y cálculo de recompensas.
-   **Minijuegos 2 y 3:** requieren definir cómo se guardan intentos,
    victorias, claves aprendidas y dificultad.
-   **Trampa electrificante:** definir la relación entre energía
    depositada, porcentaje de ralentización y duración de la reserva.
-   **Muerte y energía:** decidir cómo interactúa el estallido con la
    cuota del gato para evitar pérdidas duplicadas.
-   **Checkpoints:** definir si son permanentes durante un intento, si
    pueden reutilizarse y qué ocurre al reiniciar.
-   **Meteorito del tutorial:** confirmar entidades protegidas y
    transferencia del aliado entre escenas o niveles.
-   **Personalizador:** decidir si las skins son puramente cosméticas y
    qué datos persisten.

## Plantilla para prompts de Claude

Para ahorrar tokens, convertir cada tarea en un prompt independiente con
esta estructura:

1.  **Problema:** qué ocurre actualmente.
2.  **Resultado deseado:** comportamiento concreto.
3.  **Restricciones:** qué no debe cambiar y qué sistemas reutilizar.
4.  **Criterios de aceptación:** cómo verificar que funciona.
5.  **Alcance:** no adelantar tareas posteriores ni hacer
    refactorizaciones innecesarias.

No pedirle a Claude que implemente todo este documento en una sola
sesión. Este archivo es el backlog organizado; cada elemento debe
abordarse por separado.
