# Plan de implementación: Trampa electrificante (funcionalidad 34)

**Prioridad:** Alta  
**Estado:** Fases 0–5 completadas; Fase 7 implementada; Fase 6 espera aprobación de la curva; Fase 8 documentada y pendiente de cierre después de completar la Fase 6.  
**Regla de trabajo:** completar y revisar una fase antes de iniciar la siguiente. No resolver por intuición las decisiones marcadas como pendientes.

## 1. Resultado deseado

El jugador compra una trampa electrificante en la tienda, coloca su generador en el mapa mediante una vista previa de área y confirma una ubicación válida. La trampa tiene una palanca para encenderla o apagarla. Alrededor de ella afecta únicamente a enemigos: su ralentización base es del 30% y puede mejorarse hasta un máximo del 90%.

La trampa funciona como una batería independiente. El jugador deposita energía en ella; esa reserva permite aplicar una ralentización superior a la base y se consume gradualmente mientras la función mejorada está activa. Si se agota, la intensidad vuelve progresivamente a la ralentización base sin cobrar más energía. Apagarla detiene el efecto y el consumo.

La electricidad de la trampa nunca daña al jugador ni al Centro de Energía. Los Centros dentro del área se representan dentro de un escudo blanco electrificado, con forma de huevo. Cerca de la palanca se ofrece un botón separado para abrir un libro explicativo. El libro no pausa el mundo y muestra la vista previa de cámara enfocada en el jugador; hacer clic en esa vista cierra el libro.

## 2. Inspección confirmada del proyecto

| Sistema | Lo que ya existe | Consecuencia para esta implementación |
|---|---|---|
| Tienda | `Shop` crea sus filas con `ShopRowData` y ya compra barricadas, pinchos y el Cañón de Meteoritos. | Agregar la compra mediante las filas y el flujo de pago existentes. No crear otra tienda ni otra moneda. |
| Colocación | `BarricadePlacer` y `SpikeTrapPlacer` tienen previews y confirmación/cancelación. `TrapPlacer` centraliza otra variante, pero recibe `DeployableTrap`. | La trampa de área no debe heredar automáticamente de `DeployableTrap`: esa base presupone munición, búsqueda de blancos y disparos. En la fase de colocación se decide si se generaliza el colocador o se crea uno específico reutilizando sus reglas visuales y validaciones. |
| Paneles de trampa | `TrapPanelUI` y `DeployableTrap` son para recargar, mejorar o mover trampas ofensivas desplegables. | La palanca y depósito requieren una interacción propia o una extensión desacoplada; no forzar este panel tipado a `DeployableTrap`. |
| Moneda y depósitos | `Currency` es la moneda disponible. `PlayerProgress.EnergyInUpgrades` registra el coste histórico de mejoras para la donación del Centro; no es una cartera ni energía libre. `EnergyDonation` reduce mejoras del jugador y no sirve para depositar en una trampa. | Decisión: el depósito confirmado transfiere monedas de `Currency` a una reserva propia, a razón de 1 moneda = 1 unidad de carga. No hay cobro automático ni se toca `EnergyInUpgrades`. |
| Ralentizaciones | `GoblinAI.SetSlowFactor` guarda un único multiplicador (`ExternalSlowFactor`). `EnergyCenterSlowField` y `SnowstormAttack` aplican y restablecen ese mismo valor; el factor también escala cadencia de ataque y proyectiles. | Decisión: la nueva ralentización se compondrá con las otras y prevalecerá la fuente más fuerte (el multiplicador menor), sin acumularse multiplicativamente. Hay que migrar los emisores existentes necesarios para que no se limpien entre sí. |
| Libro informativo | `AbilityBookWindow` no cambia `Time.timeScale`, pero toma `PlayerInputLock`, oculta HUD, desenfoca el fondo y abre `PlayerPreviewWindow`. | Se puede reutilizar la página y su estilo si admite una ficha informativa sin minijuego. La vista previa actual tiene un cierre ligado a `BalanceMiniGame.PauseLive` y un texto específico de minijuegos; se debe hacer configurable para este uso y conservar intacto el flujo actual de los minijuegos. |
| Interacción cercana | `BookshelfArchive` muestra un aviso al acercarse y abre su archivo con E. `TrapPanelUI` ya separa la interfaz de la interacción de mundo. | El botón del libro debe ser una acción claramente distinta de la palanca y del depósito. Ninguna debe activarse accidentalmente al abrir/cerrar otra. |
| Guardado y muerte | `PlayerDeathHandler` respawnea al jugador en la escena viva y no destruye objetos colocados; `SaveSlots` captura los progresos estáticos y después regenera la escena; `ProceduralLevelSeed.Seed` identifica el piso. | Decisión: conservar ubicación, interruptor, mejoras y carga durante muerte/respawn y cambios de ronda en el mismo piso; guardarlos en ranura; descartar las trampas de la semilla anterior al generar otro piso y al empezar partida nueva. Eliminar una trampa pierde su reserva. |

## 3. Reglas que se consideran fijadas

1. Solo los enemigos reciben el efecto de ralentización.
2. Jugador y Centros de Energía son inmunes a daño y ralentización de esta trampa.
3. El escudo blanco electrificado del Centro es una representación visual protectora; no debe cambiar su collider ni volverlo invulnerable a ataques enemigos ajenos a la trampa.
4. El nivel base ralentiza un 30% sin consumir energía. La reserva solo paga la mejora por encima de esa base.
5. Con la trampa apagada no se aplica ralentización, no se consume batería y se apagan los efectos visuales activos.
6. El jugador deposita explícitamente monedas de `Currency` en una batería por instancia, con tasa 1:1. El cobro ocurre al confirmar el depósito. La trampa no retira monedas automáticamente ni altera `PlayerProgress.EnergyInUpgrades`.
7. La energía de la batería disminuye de forma gradual mientras se usa la parte mejorada; al vaciarse, el efecto cae suavemente al nivel base, que continúa sin coste si la trampa sigue encendida.
8. Las mejoras pueden elevar el límite de ralentización hasta un máximo total del 90%. La curva entre nivel, depósito, consumo y duración sigue pendiente.
9. El libro informativo deja que avance el mundo: no se usará `Time.timeScale = 0`. La vista previa debe mostrar al jugador en vivo y cerrarse con un clic sin pausar un minijuego ni invocar `BalanceMiniGame.PauseLive`.
10. Mantener compatibilidad con ralentizaciones existentes; si varias fuentes afectan al mismo enemigo, se aplica la más fuerte, no se multiplican entre sí.
11. Cada instancia tiene identificador propio, carga y nivel propio; al colocarla inicia apagada y vacía. Se admiten varias por piso.
12. Las mejoras tienen cinco niveles, siguiendo el máximo común de las filas de habilidades especiales de `Shop`. El nivel solo determina un techo futuro; qué cifra corresponde a cada nivel continúa pendiente.
13. El campo encendido consume batería con el tiempo, aunque en ese instante no tenga enemigos dentro; solo la parte por encima de la base usará carga. El cálculo exacto de ritmo y degradación queda pendiente.
14. Al leer el libro no se pausa el mundo; se conserva el bloqueo de controles usado por `AbilityBookWindow`, y la preview informa/cierra el libro sin llamar a `BalanceMiniGame.PauseLive`.

## 4. Decisiones pendientes antes de programar

La auditoría cerró las decisiones que no requieren la fórmula de equilibrio. Los puntos siguientes siguen pendientes y no se deben inventar durante una fase de código.

- **Depósito/UI:** definir los controles para elegir la cantidad y los importes sugeridos. Unidad fijada: 1 moneda confirmada = 1 carga. No se definió una capacidad de batería; no imponer un límite de diseño hasta que la curva lo requiera (límite técnico `int`).
- **Fórmula de batería:** falta acordar cómo una reserva determina la ralentización inicial y cuánto tarda en degradarse hasta base. La relación debe ser monótona: más carga no puede producir menos efecto ni agotarse antes sin que la UI lo explique.
- **Mejoras:** el tope son cinco niveles por instancia; falta decidir qué valores de ralentización corresponden a cada nivel. El máximo global nunca supera 90%.
- **Área y preview:** la Fase 3 usa de inicio radio circular de 3 celdas, coincidente con el `EnergyCenterSlowField`; sigue provisional hasta revisar balance/alcance final.
- **Varios Centros:** todos los Centros dentro del área reciben el escudo visual compartido, sin tapar su cuerpo ni alterar la banda de profundidad.
- **Interacción:** switch con E cerca de la máquina; panel con F. Dentro del panel, controles visuales permiten seleccionar 1, 10 o todo el saldo y confirmar el depósito; el libro informativo tiene su acción separada.
- **Libro:** título y contenido descriptivo inicial ya están implementados; el mundo avanza, el input se bloquea como en `AbilityBookWindow`, y el clic en la preview cierra el libro sin pausar un minijuego.

## 5. Fases de desarrollo

### Fase 0 — Auditoría final y cierre de decisiones

**Objetivo:** revisar sistemas existentes y fijar los límites de diseño antes de programar.

- Revisar el ciclo de vida de `Shop`, `PlayerDeathHandler`, cambios de piso y `SaveSlots` para establecer dónde se guardarán trampas, niveles y carga.
- Revisar todos los emisores de `GoblinAI.SetSlowFactor`, además de `EnergyCenterSlowField`, `SnowstormAttack` y cualquier habilidad que limpie ralentización.
- Revisar el camino de `Shop.BuyBarricade`, `Shop.BuySpikeTrap`, `BarricadePlacer` y `SpikeTrapPlacer`: pago, vista previa, confirmación, cancelación y devolución.
- Confirmado: depósito explícito desde `Currency`, 1:1; batería y mejoras por instancia; cinco niveles; colocada apagada; persiste al respawn y durante el mismo piso; guardado por slot; nueva semilla descarta el piso anterior.
- Confirmado: 30% de ralentización es factor 0.70; 90% sería factor 0.10; se usa el slow más fuerte cuando varias fuentes coinciden.
- Fórmula de intensidad/consumo, radio/preview, y controles precisos de interacción permanecen pendientes.

**Salida:** auditoría y decisiones anotadas aquí. No se implementó el campo ni su presentación.

### Fase 1 — Estado de batería y progresión

**Objetivo:** crear el modelo de datos de la trampa sin activar todavía el campo.

- Crear un estado identificable por instancia de trampa: activa/apagada, carga depositada, nivel comprado y ubicación/identificador necesario para persistirla.
- Separar el saldo depositado de `Currency.Amount` y de `PlayerProgress.EnergyInUpgrades`. Los únicos cambios al saldo deben pasar por operaciones de depósito/consumo explícitas.
- Implementar topes, validación y serialización según la decisión de la Fase 0. Evitar dobles depósitos por doble clic, reload o callback repetido.
- Mantener `30%` como mínimo gratuito y el nivel de mejora como límite máximo. La parte de consumo no se habilita hasta que la fórmula esté aprobada.

**Implementado:** `ElectrifyingTrapProgress` mantiene registros por ID y semilla de piso, con posición, interruptor, carga y nivel. Incluye API de alta, consulta, depósito, consumo, modificación, eliminación y filtrado por piso. Guarda su JSON en `SaveSlots`, limpia el progreso en `Shop.StartOver` y descarta registros de otra semilla al iniciar la generación procedural.

**Criterio de salida:** cumplido para el modelo de datos y su ciclo de guardado/restauración. Todavía no hay objeto de mundo, depósito desde la tienda/panel ni consumo real; son fases posteriores.

### Fase 2 — Composición segura de ralentizaciones

**Objetivo:** permitir que varias fuentes reduzcan velocidad sin cancelarse al salir de sus áreas.

- Implementar un registro de factores por fuente en `GoblinAI`, con actualización y baja individual.
- Mantener la regla acordada: factor neutral = 1; se aplica el factor menor (slow más fuerte), sin multiplicación entre fuentes; ningún slow puede acelerar por encima de neutral.
- Migrar los escritores existentes de `EnergyCenterSlowField` y `SnowstormAttack` al API con propietario; liberar una fuente ya no limpia las demás.
- Conservar las reglas actuales de tormenta de nieve, campo del Centro, estados de congelación, ataques, proyectiles y jefes.

**Implementado:** `GoblinAI` mantiene factores por ID de fuente y calcula el más fuerte. `EnergyCenterSlowField` y `SnowstormAttack` ahora registran y retiran su propio factor. `ExternalSlowFactor` conserva la misma propiedad pública que leen movimiento, cadencia, ataques especiales, proyectiles y jefes. Se mantiene `SetSlowFactor(float)` como compatibilidad para llamadores antiguos; los sistemas de área deben usar la versión con fuente.

**Criterio de salida:** cumplido por revisión estática del registro y de los emisores existentes. La trampa aún no escribe slow; se conectará en su fase de campo.

### Fase 3 — Compra y colocación

**Objetivo:** integrar el generador en la tienda y colocarlo con validación clara.

- Añadir una fila de compra a `Shop` con coste, icono pixel art y callback existente de compra.
- Tras comprar, iniciar una preview de área circular (radio provisional 3 celdas) centrada en el cursor, ajustada a la cuadrícula y limitada a 8 celdas del jugador; color verde/rojo y rótulo aclaran validez.
- Confirmar con clic izquierdo; cancelar con Escape devuelve exactamente el coste, sin crear registro ni objeto.
- Validar paredes, huecos, objetos sólidos, otras trampas y superposición; no permitir colocar sobre jugador, Centro, palanca/puerta ni fuera del mapa.
- Reutilizar reglas de snap, ghost, teclado, Z y retorno de cancelación existentes. Elegir entre extender `TrapPlacer` con una interfaz genérica de colocación o implementar un colocador dedicado; no fingir que esta trampa dispara munición.
- Tras confirmar, crear una máquina con sprite pixel art generado por código, collider sólido y celda registrada en `DynamicObstacles`; habilitar aviso y switch E de proximidad. El switch persiste el estado, pero todavía no activa el campo.

**Implementado:** fila de tienda con icono/compra (coste inicial configurable de 50 monedas), colocador independiente del Cañón, preview radial, validación de celdas/objetos/puertas/Centros/otras trampas, confirmación/cancelación con reembolso, registro de estado y palanca E. El fantasma no tiene collider ni hace daño/ralentización.

**Criterio de salida:** cumplido por implementación; el coste y radio iniciales son provisionales y están expuestos para afinarlos tras la revisión visual.

### Fase 4 — Palanca, depósito y controles

**Objetivo:** operar la trampa cerca de su panel físico.

- Crear prompt contextual al acercarse, siguiendo el estilo de `BookshelfArchive` y paneles de trampas.
- Separar las acciones: switch on/off, depositar energía y abrir libro informativo. Mostrar estado de encendido, carga disponible y nivel de mejora.
- Descontar la moneda/carga de origen al confirmar el depósito y reflejar la transferencia. La carga solo pasa a la batería de esa trampa.
- Al apagar, detener aplicación del slow y consumo, pero conservar carga. Al encender vacía, mantener únicamente el 30% base gratuito.
- Esconder/cerrar prompts cuando el jugador se aleja, muere o se abre una interfaz incompatible; evitar que la misma pulsación accione la palanca y el libro a la vez.

**Criterio de salida:** no hay consumo pasivo mientras está apagada, no hay depósito sin saldo y la interfaz siempre coincide con el estado real.

**Implementado:** prompt contextual estilo pixel, único por la trampa más cercana, con E para el switch y F para abrir su panel. El panel muestra estado, carga, nivel y saldo; permite seleccionar 1, 10 o todo, y confirmar una transferencia desde `Currency` a la batería de esa instancia. Desde el panel se abre el libro informativo de la Fase 7. El panel se cierra al alejarse, morir, pausar o abrir diálogo, y Escape/X lo cierran liberando el bloqueo de controles.

**Revisión:** flujo de estado, cobro y cierres revisado estáticamente; falta la prueba manual en Unity.

### Fase 5 — Campo electrificado y protección visual

**Objetivo:** aplicar el efecto en el área confirmada.

- Detectar únicamente enemigos dentro del área y aplicar la intensidad actual mediante la API de ralentización compuesta.
- Actualizar el efecto a la frecuencia acordada; evitar asignaciones/arrays nuevos por frame cuando exista patrón no alloc del proyecto.
- Excluir jugador y Centro por tipo/identidad, no por una comparación frágil de nombres. Esta trampa no llama daño ni añade daño por contacto.
- Dibujar preview de área y campo activo con un borde/efecto pixel art eléctrico que no tape el escenario ni la lectura de profundidad.
- Dibujar alrededor de los Centros afectados un escudo ovalado blanco con arcos eléctricos tenues. El escudo es visual, no collider, no cambia su salud ni bloquea ataques ajenos.
- Liberar el factor solo de esta trampa cuando el enemigo salga, la apague, se destruya o se descargue su reserva mejorada.

**Criterio de salida:** solo enemigos se ralentizan; jugador/Centro nunca reciben daño ni slow de la trampa; ningún otro slow desaparece por salir de esta zona.

**Implementado:** campo circular con el mismo radio de 3 unidades que la preview; exploración no alloc cada 0.15 s con buffer fijo. Los `GoblinAI` hostiles vivos reciben el factor base 0.70 por fuente individual; aliados convertidos se excluyen. Al salir, apagarse o destruirse la trampa se limpia solo su fuente. Los Centros se identifican con `EnergyCenterEffects` y reciben un escudo ovalado pixel art, visual y sin collider; el escudo se comparte cuando se solapan campos. El borde activo es una línea eléctrica tenue, ordenada bajo los personajes. No se llama a daño.

**Revisión:** la fórmula de batería aún no existe en esta fase, así que el campo encendido usa el 30% gratuito. La mejora y el caso de agotamiento de carga se conectarán en Fase 6. Revisión estática hecha; falta la prueba manual en Unity.

### Fase 6 — Curva de consumo, degradación y mejoras

**Objetivo:** implementar la fórmula aprobada, no una fórmula provisional.

- Codificar la tabla/ecuación acordada para convertir nivel y carga en ralentización actual, siempre entre 30% y el techo de ese nivel (máximo 90%).
- Consumir carga a ritmo gradual únicamente mientras el campo mejorado está activo.
- Cuando la carga baje, reducir la mejora con transición gradual hasta el 30%; no dejar un salto visual ni consumir carga después de llegar a la base.
- Añadir las mejoras a la tienda existente; aplicar topes, costes, indicadores de nivel y persistencia con los mecanismos acordados.
- La reserva no debe causar ralentización mayor que la comprada ni saltarse el nivel máximo.

**Criterio de salida:** misma carga + mismo nivel produce el mismo estado; una carga mayor mantiene la mejora más tiempo y/o a mayor intensidad según la fórmula aprobada; al quedar en cero queda exactamente la base gratuita.

**Propuesta para revisar — no aplicada al gameplay:**

| Nivel por trampa | Ralentización máxima |
|---:|---:|
| 0 | 30% base gratuita |
| 1 | 42% |
| 2 | 54% |
| 3 | 66% |
| 4 | 78% |
| 5 | 90% |

- La carga conserva unidades enteras de `Currency`, con conversión 1:1. El máximo comprado limita el efecto; la batería determina cuánto del tramo entre 30% y ese máximo está disponible.
- 100 cargas sostienen el máximo del nivel. La fórmula propuesta es `slow = 30 + (cap(nivel) - 30) * clamp(carga / 100, 0, 1)`. Si hay más de 100, el exceso prolonga el tiempo al máximo antes de la degradación; por debajo de 100, cada carga menos baja el efecto gradualmente hasta 30%.
- Consumo propuesto: 1 carga por segundo únicamente con la trampa encendida y nivel mayor que cero, incluso si no hay enemigos dentro. Apagada conserva batería y no avanza el consumo. Carga cero equivale exactamente a 30%, sin cobro.
- Costes propuestos por nivel: 50, 75, 113, 169 y 253 monedas, creciendo 1.5x por compra como otras mejoras existentes.
- Recomendación de compra: mostrar el upgrade en el panel de la trampa cercana, usando `ShopRowData`/`ShopRowListBuilder`, porque nivel y batería son por instancia y la tienda global no sabría cuál generador mejorar si hay varios.

Estos valores quedan pendientes de aprobación. No se codificarán hasta que se confirme la curva, el consumo y la presentación de la compra.

### Fase 7 — Libro informativo y vista previa

**Objetivo:** explicar el uso cerca de la palanca sin congelar la partida.

- Crear una ficha informativa: qué afecta, inmunidad del jugador/Centro, switch, depósitos, base gratuita y relación entre carga y mejora. Mostrar números definitivos solo cuando la Fase 0/6 haya aprobado la curva.
- Reutilizar el estilo/página de `AbilityBookWindow` si soporta modo de solo lectura; si no, extraer una presentación informativa común sin duplicar minijuegos.
- Mantener el mundo corriendo y el input de juego según la decisión de Fase 0; no usar `Time.timeScale = 0`.
- Reutilizar la cámara viva de `PlayerPreviewWindow`, pero parametrizar la acción y el tooltip: para esta ficha el clic cierra el libro; no llama `BalanceMiniGame.PauseLive`.
- Al cerrar, destruir/restaurar cámara, tooltip, input lock, HUD y desenfoque de forma idempotente, igual con clic, Escape, botón X o cambio de escena.

**Criterio de salida:** el libro abre con la acción propia, la partida sigue avanzando, la preview sigue al jugador, y hacer clic en ella cierra solo el libro.

**Implementado:** ficha de solo lectura dentro de `AbilityBookWindow`, con ilustración pixel art del generador y su alcance; contenido sobre funcionamiento, controles, depósito 1:1, base gratuita y protección. La `PlayerPreviewWindow` recibe acción y tooltip configurables: en este libro el clic cierra el libro sin invocar `BalanceMiniGame.PauseLive`; los minijuegos conservan el comportamiento anterior. X, Escape, muerte y cambio de escena limpian cámara, input lock, HUD y desenfoque.

**Revisión:** flujo revisado estáticamente; prueba manual en Unity pendiente.

### Fase 8 — Persistencia, pulido y regresiones

**Objetivo:** confirmar el ciclo completo y que los sistemas existentes sigan igual.

- Esta fase empieza después de completar la Fase 6 con la curva aprobada e implementada. La Fase 7 puede desarrollarse antes, pero el texto del libro debe reflejar los valores definitivos antes de cerrar esta fase.
- Confirmar que solo se persisten trampas colocadas: una preview activa, una compra aún no confirmada o una colocación cancelada no dejan objetos ni registros guardados.
- Confirmar que cada trampa colocada conserva su ID único, semilla/piso, posición, estado de switch, nivel y reserva. Eliminar una trampa elimina su registro y descarta su reserva; no debe migrarse a otra instancia.
- Verificar ciclo de muerte y rondas: morir/respawnear y comenzar otra ronda en el mismo piso conserva cada trampa exactamente una vez, sin moverla, duplicarla, reiniciar su batería ni cobrar consumo durante la reconstrucción.
- Verificar ranuras: guardar y cargar restaura las trampas de la ranura correcta, con las mismas posiciones, niveles, switch y carga. Cargar repetidamente o reconstruir dos veces la escena no debe duplicar objetos ni volver a registrar una misma instancia.
- Verificar cambio de piso: al iniciar una semilla nueva no aparecen trampas del piso anterior; el cambio descarta su registro y los efectos asociados. `Shop.StartOver` limpia todos los datos de trampa y no deja residuos en otra ranura.
- Revisar orden de inicialización al restaurar: primero retirar objetos/registros obsoletos y fuentes de slow, luego recrear cada instancia, registrar su huella de pathfinding y finalmente aplicar el switch. Restaurar una trampa encendida aplica su efecto una sola vez y no consume batería adicional por cargar.
- Revisar limpieza idempotente al apagar, destruir, descargar la escena o cambiar de piso: cada trampa retira solo su factor de slow, su borde, su escudo compartido y sus referencias de interacción. No quedan fuentes registradas en enemigos ni efectos huérfanos.
- Revisar varios generadores cercanos o con campos solapados: cada uno conserva batería y switch independientes; el mayor slow prevalece; apagar/destruir uno no retira el efecto del otro ni los factores de nieve o Centro.
- Revisar lectura y controles: el libro no pausa el mundo, el botón de preview solo cierra el libro, y clic, Escape, X, muerte y cambio de escena restauran una sola vez cámara, HUD, desenfoque e input lock. No se abre la palanca ni el panel por la misma pulsación usada para abrir/cerrar el libro.
- Revisar la presentación en cámara de juego: preview válida e inválida, alcance circular, borde eléctrico, escudo blanco ovalado, capas de dibujo, legibilidad del generador/palanca y avisos de reserva baja/vacía. Los efectos visuales no ocultan al jugador, enemigos, Centro, caminos o loot.
- Hacer una pasada manual completa en Unity, en este orden: compra; colocación válida; ubicación inválida; cancelar y comprobar reembolso; confirmar y recargar escena; depósito parcial, total e insuficiente; encender/apagar; mejora y tope; consumo y degradación hasta base; batería vacía; enemigo entra/sale/muere; enemigo en dos campos; nieve + campo del Centro + trampa; jugador y Centro dentro; libro y preview; muerte/respawn; nueva ronda; guardar/cargar ranuras; cambio de piso; `StartOver`.
- Registrar para cada caso el resultado esperado y el observado, corregir regresiones antes de marcar la fase como completada y repetir los casos afectados por cada corrección.
- No cambiar la fórmula aprobada en la Fase 6 ni los valores existentes de otros slows durante el pulido. Si el balance requiere una modificación, actualizar primero la propuesta y su aprobación en el plan; conservar la composición por fuente de la Fase 2.

**Criterio final:** una partida nueva, una recarga de ranura y un cambio de piso dejan exactamente el estado previsto; no hay duplicados ni efectos huérfanos; tienda, colocación, batería, ralentización, protección visual, libro y persistencia pasan la lista manual sin regresiones a las otras fuentes de slow. La fase queda cerrada solo después de completar la Fase 6 y registrar la validación manual.

## 6. Instrucción para seguir fase por fase

Cuando se solicite una fase, trabajar solo esa fase y los arreglos indispensables para dejarla compilable. Antes de editar, releer la fase y revisar el estado actual de los scripts citados. Al terminar, informar archivos cambiados, comportamiento agregado, decisiones aplicadas y validación realizada. No adelantar la fase siguiente. Si aparece una decisión pendiente o una contradicción con este plan, detener únicamente la parte que depende de ella y actualizar este documento antes de continuar.
