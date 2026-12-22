# Ninja del Sol

## Encargo

Implementa **Ninja del Sol** como una habilidad especial automática del jugador. Lanza estrellas ninja amarillas con partículas luminosas hacia enemigos cercanos cuando la recarga esté lista. Cada estrella sale de un catálogo de cinco variantes, con silueta, efecto de impacto y comportamiento propios. El objetivo es abrir oportunidades para escapar, reposicionarse o romper una persecución.

Trabaja sobre Unity 2019.2 y reutiliza las rutas actuales de habilidades, proyectiles, IA, tienda y guardado. Implementa la habilidad por etapas y revisa cada una antes de pasar a la siguiente.

## 1. Desbloqueo y progresión

- El primer pickup desbloquea la habilidad y ya permite disparar una estrella. Conserva el patrón de **cinco mejoras** del registro. La primera compra reduce la recarga; las compras 2 a 5 suman una estrella y reducen la recarga.
- Los cinco tipos pueden salir desde el primer disparo, incluidos antes de comprar mejoras. Cada estrella se sortea de forma independiente y uniforme entre los cinco tipos. Una ráfaga de cinco puede traer cinco tipos distintos o repetir cualquiera.
- Usa una misma fuente de progreso para la tienda, el loot, el HUD y el disparo. El tipo seleccionado, los blancos y las estrellas en vuelo pertenecen a la partida en curso. El desbloqueo y las mejoras se conservan por ranura.

| Mejoras | Estrellas por ráfaga | Recarga inicial propuesta |
|---:|---:|---:|
| 0, con la habilidad desbloqueada | 1 | 8 s |
| 1 | 1 | 7.5 s |
| 2 | 2 | 7 s |
| 3 | 3 | 6.5 s |
| 4 | 4 | 6 s |
| 5 | 5 | 5.5 s |

Valores iniciales ajustables. Mantén la reducción de recarga en cada compra y el tope de cinco proyectiles.

**Integración.** Añade el tipo al final de `SpecialAbilityType.cs`, conservando los IDs actuales. Usa `AbilityPickup.cs`, `AbilityUpgradeRegistry.cs` y `PlayerProgress.cs` para alta, niveles y reinicio. Verifica que el snapshot de `SaveData.cs` / `SaveSlots.cs` capture los campos y que una ranura antigua arranque con la habilidad sin adquirir. Registra el tipo en el pool de `LootDropperBase.cs` para cajas y cofres. Reutiliza la política de rareza y mejora de una habilidad automática comparable.

En `Shop.cs` y `QuickShopBar.cs` ofrece las mejoras con los mismos requisitos de propiedad, precio y tope de las demás. Si el gato presta temporalmente la habilidad, esa copia sigue las reglas de las habilidades prestadas y queda excluida de las compras hasta que el jugador la posea. Añade su icono a `AbilityHudArt.cs` y al HUD de habilidades automáticas. Usa un indicador de recarga pasivo, sin botón, animación de clic ni check de activación manual. Localiza nombre, descripción y mejoras en ES y EN. Nombre en inglés propuesto: **Sun Ninja**.

## 2. Detección y ráfaga

1. Usa `BoneThrowAbility.cs` o `FlyingAxesAbility.cs` como referencia para el ciclo automático y las guardas de combate. La recarga lista espera hasta encontrar un blanco válido. Empieza a contar al soltar la primera estrella.
2. Radio inicial propuesto de **8 losetas**. Usa las consultas espaciales actuales y reutiliza `EnemyTargeting` para validar el bando. Esta habilidad busca **enemigos vivos que se mueven por el mapa**. Filtra explícitamente los demás resultados de ese helper, porque también reconoce grietas y jaulas. Las cajas, espejos y puertas pueden interceptar la estrella como sólidos.
3. Valida la línea de tiro desde el punto real de lanzamiento. Entre los enemigos a tiro, prioriza los más cercanos al jugador. Lanza las estrellas una por una, con un intervalo inicial de **0.09 s**. Reparte primero entre blancos distintos y luego repite desde el más cercano si quedan estrellas. Con dos enemigos y cinco estrellas, el orden esperado si ambos siguen disponibles es A, B, A, B, A. Con un solo enemigo, las cinco apuntan a él.
4. Antes de soltar cada estrella, comprueba que el blanco siga vivo, hostil, en rango y a tiro. Si murió, fue convertido o quedó detrás de un sólido, busca otro válido. Si ya no hay ninguno, termina la ráfaga con las estrellas que alcanzó a lanzar. Mantén una sola ráfaga activa.
5. Usa tiempo de juego para la recarga, las salidas y los efectos. La pausa congela la ráfaga y la reanudación continúa desde el mismo disparo. Cancela lo pendiente al morir, salir del piso o perder la habilidad; limpia la ráfaga y sus referencias sin alterar lo guardado. Respeta las restricciones vigentes del tutorial, Game Over y minijuegos. La Sombra no añade otra copia de la ráfaga.

## 3. Daño, colisión y final del vuelo

- Por estrella, usa como centro del rango el **máximo daño base de una flecha normal del jugador al 100 % de carga**, con sus mejoras actuales de daño. En `PlayerAttack.cs`, el valor efectivo es `maxDamageAtFullCharge` tras aplicar `IncreaseDamage`. Expón una lectura desde ese componente. El valor ya contiene el bono aplicado por `Shop`; sumarlo otra vez duplicaría la mejora. Excluye críticos, tipos especiales, disparo triple y daño de la Sombra.
- Tira un entero independiente en el intervalo inclusivo `[max(1, D - n), D + n]`. Valor inicial propuesto de **n = 2**. Las compras propias cambian cantidad y recarga. La potencia efectiva sigue el daño actual del arco. Registra el daño por `Health` con la identidad de Ninja del Sol; conserva los filtros de daño y la respuesta visual vigente. Aplica el efecto especial después de un golpe aceptado y si la víctima sigue viva.
- Velocidad y alcance iniciales ajustables de **16 losetas/s** y **9 losetas**. Lanza hacia la posición del blanco al salir; la estrella conserva esa trayectoria. Reutiliza el criterio de sólidos y la comprobación barrida del tramo de `Arrow.cs` para detectar el primer impacto incluso a velocidad alta. Una puerta que se cierra después del disparo debe interceptarlo.
- Ante un enemigo, una estrella registra un solo golpe aunque encuentre varios colliders del mismo actor. Ante un sólido, desactiva de inmediato su capacidad de dañar, reproduce un rebote visual breve, déjala caer y desvanece el sprite. Si alcanza su distancia máxima, usa la misma salida visual sin impacto. La estrella caída desaparece y queda fuera de la recogida de loot y munición. El contacto con geometría no inflige daño al objeto.

## 4. Catálogo de cinco estrellas

Las duraciones son valores iniciales de ajuste. Aplica cada efecto una sola vez por impacto. Si vuelve a salir la misma variante sobre ese enemigo, refresca su duración sin sumar desplazamientos, interrupciones ni ataques pendientes. Cuando coincidan efectos, usa los estados existentes de la IA y conserva prioridad para muerte, caída, control externo y ataques guionados de jefe.

| Tipo | Efecto y final | Dibujo procedural |
|---|---|---|
| **Destello solar** | Interrumpe la preparación de un ataque normal y desorienta durante **0.5 s**. Un proyectil que ya salió sigue su curso. Al terminar, el enemigo retoma su lógica de ataque habitual. | Cuatro puntas anchas, núcleo blanco y fogonazo amarillo breve. |
| **Rastro falso** | Durante hasta **1.1 s**, el enemigo va a la última posición del jugador registrada al recibir el impacto. Ese punto queda fijo mientras el jugador puede doblar la esquina. Al llegar, agotar el tiempo o quedarse sin ruta, vuelve a elegir objetivo. Aprovecha el patrón de objetivo temporal existente sin crear un señuelo que bloquee o reciba golpes. | Cinco puntas y una estela corta de huellas doradas en el piso. |
| **Brújula rota** | El enemigo da un paso lateral o diagonal hacia una celda válida, en un máximo inicial de **0.7 s**. Elige el lado al aplicar el efecto, valida con la navegación vigente y deja que siga normal si ambos lados están bloqueados. | Tres puntas curvas asimétricas, con chispas que giran en sentidos opuestos. |
| **Corona solar** | El enemigo retrocede hasta **una loseta** alejándose del jugador en **0.45 s**. Usa el movimiento o retroceso vigente, conserva colisión y detente donde termina el suelo transitable. | Ocho rayos cortos y anillo dorado que se expande al impactar. |
| **Señal cruzada** | Durante hasta **1.5 s** el enemigo confunde a otro hostil cercano y dedica su próximo ataque normal a ese blanco. Busca un hostil distinto, vivo y alcanzable dentro del rango del ataque. Si está solo, fija el siguiente ataque hacia un costado libre. Consume el desvío al atacar o al vencer el plazo y recupera su objetivo. El cambio se limita a ese ataque: conserva la facción de ambos y evita un objetivo que pueda hacerle daño al jugador por redirección implícita del ataque. | Seis puntas en dos tonos de oro y dos destellos que se cruzan al impactar. |

**Integración de los efectos.** En `GoblinAI.cs`, reutiliza las rutas de selección de objetivo, navegación y ataque. `GetMirageTarget` y `MirageArrowDecoy.cs` sirven de referencia para objetivos temporales. Mantén el comportamiento de la Flecha de Espejismo. Para **Señal cruzada**, el golpe redirigido solo puede dañar a su blanco hostil válido y debe usar la resolución de daño habitual. Las IA que carecen de la fase requerida reciben el daño aunque el efecto no aplique. Los jefes conservan sus secuencias: pueden mostrar el impacto luminoso y recibir daño, con efecto breve únicamente en movimientos o ataques ordinarios compatibles. Limpia los efectos transitorios si el enemigo muere, se convierte o abandona la escena.

## 5. Arte pixel dibujado por código

- Genera **los cinco sprites de las estrellas, el icono del pickup/HUD/tienda y los gráficos auxiliares propios por código**, mediante matrices de píxeles y `ProceduralSpriteUtils`. Usa fondo transparente, filtro `Point`, sin mipmaps, pivote al centro y una silueta legible durante la rotación. Reutiliza los sprites y texturas ya generados durante toda la sesión. Cada disparo instancia su proyectil y efectos, no una textura nueva.
- Toma `ESTILO_PIXEL.md` y `AbilityHudArt.cs` como referencia. Base sugerida de **16 × 16 px por estrella**, figura visible de 7–9 píxeles de ancho y borde de un píxel. Usa una misma densidad visual de píxel para las cinco. Como punto de partida, conserva la densidad de aproximadamente 16 píxeles de arte por loseta y verifica la escala junto al HUD y al jugador.
- Paleta sugerida de contorno `#181425`, sombra dorada `#A75A1C`, oro `#F9A92F`, amarillo `#FFE36A` y destello `#FFF7C9`. Reserva el color casi blanco para núcleos y chispas. La diferencia entre estrellas debe leerse por su silueta y su efecto, incluso al girar o en móvil.
- Da a cada estrella un giro veloz, una estela corta de píxeles amarillos y un destello al golpear. Ajusta densidad y vida de partículas para que una ráfaga de cinco permita seguir viendo enemigos, paredes y avisos. Para el icono de habilidad usa una estrella dorada en diagonal sobre un pequeño halo solar, con el marco medieval que ya usa la tienda.

## 6. Verificación por etapas

1. **Alta y guardado.** El pickup puede aparecer en los contenedores elegibles y habilita el ataque. Tiendas y HUD reflejan el nivel, el tope de 5 y la propiedad permanente. Guarda y carga otra ranura y verifica que no se transfieran mejoras.
2. **Disparo.** Prueba cero blancos, un enemigo, dos y al menos cinco. Comprueba alternancia, alternativas al morir o convertirse un blanco y que una pared bloquee la línea; cierra además una puerta después de lanzar. Pausa a mitad de una ráfaga, reanuda y verifica que no haya tiros extra.
3. **Daño.** Compara el rango con el máximo real del arco antes y después de comprar daño. Confirma que la recarga es menor tras cada mejora y que el HUD no ofrece clic. Prueba cinco impactos sobre el mismo enemigo y revisa que los estados repetidos no se acumulen.
4. **Efectos y arte.** Fuerza temporalmente cada variante para verificar su efecto, su silueta y la limpieza al morir o convertirse el blanco. Prueba un enemigo detrás de un obstáculo, la colisión de una estrella con el sólido y **Señal cruzada** con y sin segundo hostil. Retira cualquier forzado de depuración al finalizar.

Al entregar la implementación, enumera los archivos cambiados, los valores finales de balance y las pruebas realizadas en Unity.
