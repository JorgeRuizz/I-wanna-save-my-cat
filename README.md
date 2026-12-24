# I Wanna Save My Cat

*Nombre interno actual del proyecto Unity: `wizards vs goblins`.*

Una aventura 2D de acción, magia y fantasía con estética pixel art. Explora mazmorras cambiantes, combate con armas y habilidades, protege al Centro de Energía y rescata a tu gato, prisionero de fuerzas oscuras que usan su energía para alimentar su negatividad.

El proyecto está en desarrollo activo. Los sistemas, reglas y documentos pueden cambiar entre versiones.

Si te interesa colaborar en este mismo proyecto, puedes solicitar acceso al repositorio para participar directamente en el desarrollo. Cualquier tipo de aportación es bienvenida. En caso de que el proyecto genere beneficios, estos se compartirán entre sus colaboradores. Para participar, envía un mensaje a nuestra [página de Facebook](https://www.facebook.com/profile.php?id=61596818685792) y te proporcionaré acceso.


## Repositorio y atribución

Este proyecto se publica en [GitHub](https://github.com/JorgeRuizz/I-wanna-save-my-cat) como base abierta para practicar desarrollo de juegos 2D con ayuda de IA. La pantalla de créditos del juego también enlaza a este repositorio. Antes de redistribuir código o recursos, revisa las licencias de sus componentes y assets.

## Seguir novedades del proyecto

Publicaremos avances, anuncios y novedades sobre nuevos niveles en nuestra [página de Facebook](https://www.facebook.com/profile.php?id=61596818685792). Síguenos para enterarte cuando el proyecto reciba actualizaciones.

## Abrir y ejecutar el proyecto

1. Instala **Unity 2019.2.17f1** desde Unity Hub. Esta es la versión registrada en `ProjectSettings/ProjectVersion.txt`.
2. Clona o descarga el repositorio y, desde Unity Hub, abre la carpeta que contiene `Assets`, `Packages` y `ProjectSettings`.
3. Espera a que Unity termine de importar los assets. La escena actualmente configurada para build es `Assets/Scenes/SampleScene.unity`.
4. Abre esa escena si no se cargó automáticamente y entra en Play Mode.

No actualices la versión de Unity o sus paquetes como parte de una tarea de contenido sin revisar primero los cambios de compatibilidad y probarlos por separado.

## Estructura del proyecto

| Ruta | Contenido |
| --- | --- |
| `Assets/Scenes/` | Escenas de Unity. `SampleScene.unity` es la escena configurada actualmente. |
| `Assets/Scripts/` | Gameplay, generación procedural, enemigos, interfaz, guardado y fábricas visuales por código. |
| `Assets/prefabs/` | Prefabs que se instancian o se configuran desde las escenas y sistemas de gameplay. |
| `Assets/Resources/` | Recursos que algunos sistemas cargan durante la ejecución, como audio y fuentes. |
| `Assets/Docs/` | Planes detallados por funcionalidad o lote de trabajo. |
| `Packages/` | Manifiesto y dependencias de Unity. |
| `ProjectSettings/` | Versión del editor, escenas de build, tags y configuración del proyecto. |
| `PLAN.md`, `PLAN_LOTE_*.md` y otros `.md` de la raíz | Notas y planes de desarrollo acumulados durante el proyecto. Algunos son históricos. |

### Puntos de entrada útiles para explorar el código

Estos archivos son rutas iniciales para investigar, no instrucciones para modificarlos sin seguir sus referencias y dependencias:

| Sistema | Archivos iniciales |
| --- | --- |
| Generación de mapas | `ProceduralLevelGenerator.cs`, `GridPathfinder.cs`, `DynamicObstacles.cs`, `LavaPit.cs` |
| Jugador y daño | `PlayerController.cs`, `PlayerAttack.cs`, `PlayerMelee.cs`, `Health.cs`, `HitFeedback.cs` |
| Centro de Energía | `EnergyCenterEffects.cs` y los componentes `EnergyCenter*` relacionados con cada habilidad |
| Enemigos y rondas | `GoblinAI.cs`, las IA especializadas, `RoundManager.cs`, `WaveManager.cs` |
| Salida y progreso | `LevelExitDoor.cs`, `SaveSlots.cs` y los componentes de llaves/libros asociados |
| Pausa, input y tiempo | `PlayerInputLock.cs`, `GameplayTimeScale.cs`, `EscapeCloser.cs` y el dueño real de la interfaz afectada |
| Arte procedural | `ProceduralSpriteUtils.cs` y la fábrica visual específica del objeto, por ejemplo `SpiderSpriteFactory.cs` o `BookshelfSpriteFactory.cs` |

## Ampliar el juego

### Agregar niveles

Antes de diseñar el nivel, define qué experiencia debe ofrecer: tema visual, objetivo, ritmo, enemigos, recompensas, conexión con la progresión y condición de salida. Después, pide a la IA que trace cómo el nivel actual genera y registra habitaciones, suelo, paredes, huecos, objetos, spawns y salida. La generación de cada categoría puede tener restricciones propias; no asumas que añadir una escena o una lista de habitaciones resuelve todas las dependencias.

Para el plan, solicita que especifique qué scripts, datos serializados, tilemaps, guardado y transiciones pueden verse afectados. Implementa y revisa una fase concreta por turno. Conserva las reglas compartidas de generación y añade excepciones de nivel solo donde corresponda.

### Agregar enemigos, ataques o habilidades

Define primero el comportamiento y los límites: objetivo válido, facción, alcance, aviso del ataque, daño, cooldown, conversión a aliado, muerte, loot, dificultad y persistencia. Luego sigue el flujo actual de selección de objetivos, salud, proyectiles y registro de spawns. Reutiliza las APIs existentes cuando encajen; evita crear una segunda versión de pathfinding, daño, pausa, munición o guardado.

Para una habilidad, aclara si se desbloquea, se activa manualmente o funciona automáticamente; qué muestra su botón; qué recursos consume; y cómo se comportan sus mejoras. Esto evita que la interfaz sugiera una interacción que la habilidad no admite.

### Cambiar diseños y presentación

Incluye una captura o referencia y describe qué debe cambiar y qué debe conservarse. Especifica el tamaño relativo a una loseta, orientación, punto de apoyo, profundidad, paleta, animaciones, estado de hover y visibilidad. Si el objeto ya se dibuja mediante una fábrica de sprites, extiéndela antes de crear otra ruta de dibujo.

Separa el arte de las colisiones: comprueba que el collider, el área de daño/interacción y la profundidad coincidan con lo que se ve. Mantén el filtrado pixel art y conserva los archivos `.meta` de Unity al mover o renombrar recursos.

## Cómo trabajar con una IA

El resultado mejora cuando la petición incluye el contexto funcional y técnico, no solo el síntoma. Para un cambio grande, trabaja en dos pasos: primero un plan revisable y después su implementación fase por fase.

### Información útil para cada solicitud

- **Resultado:** qué debe ver o poder hacer el jugador.
- **Situación actual:** qué ocurre ahora y por qué está mal.
- **Reproducción:** escena/nivel, estado, acciones y resultado observado.
- **Referencias:** captura, mensaje completo de consola, nombres de objetos, scripts o documentos relacionados, si los conoces.
- **Límites:** qué sistemas o valores deben permanecer iguales.
- **Aceptación:** casos concretos que permitan decidir si quedó resuelto.
- **Verificación esperada:** revisión estática, compilación, prueba en Unity o combinación de ellas.

No hace falta que encuentres todos los scripts antes de pedir ayuda. Sí ayuda mucho compartir los pasos para reproducir el problema, el error completo y cualquier decisión de diseño ya tomada.

### Para planificar una función grande

```text
Antes de implementar, audita el código actual y crea/actualiza un plan Markdown.
Divide el trabajo en fases pequeñas con objetivo, sistemas relacionados,
dependencias, restricciones, decisiones pendientes y criterios de salida.
Incluye qué estados, eventos, guardado, input, UI y limpieza hay que revisar.
No implementes todavía. Distingue explícitamente las decisiones confirmadas
de las suposiciones.
```

### Para implementar una fase

```text
Implementa la fase [ID] de [archivo del plan]. Lee el plan y audita primero
la implementación actual y sus conexiones. Trabaja solo esa fase y las
dependencias imprescindibles. Si la instrucción pide implementar, no te
detengas después de la auditoría: haz el cambio, actualiza el estado del plan
y resume archivos modificados, decisiones, verificación y pendientes.
Conserva los comportamientos que las restricciones indiquen como intactos.
```

### Para reportar un bug

```text
Bug: [resultado incorrecto].
Para reproducirlo: [pasos exactos].
Esperado: [resultado]. Actual: [resultado].
Audita el dueño real del estado y el orden de los callbacks; confirma la causa
antes de cambiar código. Corrige esa causa sin alterar [sistemas/valores que
deben conservarse]. Verifica [casos de aceptación] y registra el resultado.
```

Si el comportamiento deseado todavía no está definido, pide una propuesta de diseño antes de implementar. Si ya está decidido, indica a la IA que resuelva detalles menores con criterio y los anote, en vez de interrumpir el trabajo por cada decisión de implementación.

## Reglas de colaboración para cambios seguros

1. **Auditar antes de tocar:** encontrar quién crea, posee, actualiza y destruye el estado involucrado. Seguir eventos y referencias a escenas, prefabs y sistemas relacionados.
2. **No duplicar sistemas:** reutilizar salud, objetivos, pathfinding, obstáculos dinámicos, locks de input, dueños de escala de tiempo, guardado, fábricas visuales y estilos existentes.
3. **Respetar lo serializado:** un valor escrito en un prefab o escena puede sobrescribir el valor por defecto del código. Revisar ambos antes de cambiar números o referencias.
4. **Limpiar el ciclo de vida:** al destruir o cambiar escena, liberar colliders, registros, coroutines, listeners, cámaras, input locks y efectos temporales que pertenezcan al sistema.
5. **Mantener el estilo del juego:** pixel art, escala basada en losetas, tipografía y paletas existentes, profundidad cenital y feedback coherente con la interfaz actual.
6. **Acotar cada cambio:** no modificar daño, cadencia, dificultad, loot, controles o persistencia si el pedido no los incluye.
7. **Cerrar la tarea:** actualizar el plan correspondiente y reportar qué se modificó, cómo se verificó y qué quedó pendiente. No marcar algo como probado en Unity si solo se inspeccionó el código.

## Git y forks

### Una sola rama: `main`

El repositorio trabaja con **una sola rama, `main`**, y no hay ninguna otra ni aquí ni en el remoto. Las ramas de trabajo que existieron en su momento ya se integraron y se borraron: todo lo que está hecho vive en `main`, así que para ponerse al día alcanza con `git pull origin main` y no hay que buscar en qué rama quedó cada cosa.

Esto no cambia cómo se contribuye desde fuera: quien quiera proponer algo sigue creando una rama **en su propio fork** y abriendo un Pull Request hacia `main` (ver abajo). Lo que no hay son ramas de larga duración en este repositorio.

En el ejemplo de abajo, reemplaza `OWNER`, `PROJECT`, `USER` y los nombres de rama por los reales. Se usa `main` como nombre de rama principal; si el repositorio usa `master` u otro nombre, cámbialo en los comandos.

### Público no significa permiso para subir directamente

Este repositorio es público: cualquiera puede verlo, clonarlo y crear un fork. Eso no permite hacer `push` directamente a este repositorio ni modificar `main`. Para proponer cambios, crea un fork en tu cuenta, trabaja en una rama de ese fork y súbela a tu repositorio; después abre un **Pull Request** hacia este proyecto. Revisaré la propuesta antes de integrarla. Solo las personas invitadas como colaboradoras pueden subir ramas directamente aquí.

```bash
git switch -c feature/mi-cambio
# hacer cambios y crear commits
git push -u origin feature/mi-cambio
```

Luego abre el repositorio de tu fork en GitHub y elige **Contribute → Open pull request**. GitHub describe el flujo en [Writing code for a project](https://docs.github.com/en/pull-requests/concepts/writing-code-for-a-project). No compartas tu contraseña ni tokens para enviar una contribución.

### Clonar y recibir mis cambios futuros

Para descargar el proyecto por primera vez:

```bash
git clone https://github.com/JorgeRuizz/I-wanna-save-my-cat.git
cd I-wanna-save-my-cat
```

Si solo quieren jugar o revisar el código, pueden descargar cambios posteriores así:

```bash
git switch main
git pull origin main
```

`origin` es el repositorio desde el que se clonó el proyecto. `git pull` trae los commits nuevos y los integra en la rama actual. Antes de actualizar, guarden sus cambios en un commit o en una rama para que Git no los mezcle accidentalmente.

### Mantener un fork personal al día

Si crean un fork propio en GitHub o importan el proyecto a GitLab, configuren dos remotos: `origin` apunta a su copia, donde sí pueden subir cambios; `upstream` apunta a mi repositorio público, desde donde recibirán mis actualizaciones.

```bash
git clone https://gitlab.com/USER/I-wanna-save-my-cat.git
cd I-wanna-save-my-cat
git remote add upstream https://github.com/JorgeRuizz/I-wanna-save-my-cat.git
git remote -v
```

Para actualizar su fork desde mi rama principal:

```bash
git switch main
git fetch upstream
git merge upstream/main
git push origin main
```

Si Git informa conflictos, deténganse y resuélvanlos revisando cada archivo; no usen `git push --force` para intentar arreglarlos. GitLab también documenta la actualización de forks desde su interfaz y desde la terminal: [Actualizar un fork en GitLab](https://docs.gitlab.com/topics/git/forks/).

### Enviar cambios desde un fork alojado en GitLab

Git puede conectar repositorios aunque estén en servicios distintos. Si el proyecto principal está en GitHub y alguien trabaja en una copia de GitLab, esa persona puede crear una rama para su aporte y subirla a su fork:

```bash
git switch -c feature/descripcion-corta
# hacer cambios y crear commits
git push -u origin feature/descripcion-corta
```

Después debe compartir conmigo la URL pública de su fork de GitLab y el nombre de la rama. En mi copia local del repositorio principal puedo traer ese aporte con un remoto adicional:

```bash
git remote add aporte https://gitlab.com/USER/PROJECT.git
git fetch aporte
git switch main
git pull origin main
git switch -c review/USER-descripcion
git merge --no-ff aporte/feature/descripcion-corta
```

Antes de aceptar el aporte, reviso el diff, resuelvo conflictos si los hay y abro el proyecto en Unity para verificarlo. Si queda bien, subo la rama de revisión a GitHub y creo un Pull Request hacia `main`:

```bash
git push -u origin review/USER-descripcion
```

Luego de integrar el cambio, puedo quitar el remoto temporal con `git remote remove aporte`. Si el aporte se rechaza, mi rama `main` no cambia.

**Qué se conecta automáticamente y qué no:** Git permite descargar commits desde GitLab y GitHub usando remotos, pero un fork alojado en GitLab no crea por sí solo un Pull Request dentro de GitHub. Para una revisión integrada y sencilla, lo mejor es que cada persona haga su fork también en GitHub y abra allí un Pull Request. Si prefiere GitLab, el flujo anterior funciona, pero yo debo traer y revisar su rama manualmente. GitLab explica también cómo mantener sincronizada una copia de un proyecto de GitHub: [Sincronizar un proyecto de GitHub en GitLab](https://docs.gitlab.com/user/project/import/github_sync/). La referencia de Git para remotos está en [git-remote](https://git-scm.com/docs/git-remote).

### Ramas, commits y archivos Unity

Trabaja en una rama por tarea, por ejemplo `feature/nuevo-nivel-lunar` o `fix/fuego-contacto`. Mantén cada commit centrado en un cambio y conserva los `.meta` junto a sus assets. En un proyecto Unity, normalmente se versionan `Assets/`, `Packages/` y `ProjectSettings/`. Antes de publicar, crea o revisa `.gitignore` para excluir `Library/`, `Temp/`, `Logs/` y archivos generados por el editor.

Antes de hacer público el repositorio, confirma que las imágenes, fuentes, música, sonidos y otros assets externos permiten redistribución dentro de un fork. Documenta sus licencias cuando corresponda.
