# Inventario técnico de recursos CraftPix

## Alcance y método

Este inventario identifica recursos en las carpetas del proyecto atribuidas a CraftPix y cruza sus GUID de Unity contra escenas, prefabs, animaciones, assets y referencias serializadas. También revisa las cargas por ruta presentes en el código.

Una referencia en Unity demuestra que el proyecto conserva un vínculo con el archivo; no siempre demuestra que el sprite se vea durante una partida. En particular, se separan los objetos referenciados desde la escena o prefabs de los incluidos únicamente en un prefab de catálogo antiguo. La lista sirve como mapa para decidir reemplazos o una limpieza posterior; no es una conclusión legal.

Las carpetas revisadas son `1 Characters`, `2 Dungeon Tileset`, `3 Dungeon Enemies`, `4 GUI` y `5Tiled_files`. En el proyecto también existen `license.txt` y `Free Assets Craftpix!.url`.

## Recursos con referencias del proyecto

### Personaje, flecha y sombra — `1 Characters`

Sprites PNG encontrados con referencias: **12**.

- `1 Characters/1/`: `D_Attack.png`, `D_Death.png`, `D_Idle.png`, `D_Walk.png`, `S_Attack.png`, `S_Idle.png`, `S_Walk.png`, `U_Attack.png`, `U_Idle.png`, `U_Walk.png`.
- `1 Characters/Other/Arrow.png`: proyectil y recogida de flecha.
- `1 Characters/Other/Shadow.png`: sombra asociada al jugador.

### Piso, paredes, huecos y objetos — `2 Dungeon Tileset`

#### Base del nivel

- `2 Dungeon Tileset/1 Tiles/Tileset.png`: atlas principal del tileset. El generador tiene referencias serializadas a 210 assets `Tileset_N.asset` derivados de este atlas y elige piezas de ahí para paredes, piso y huecos.
- `2 Dungeon Tileset/3 Animated objects/Chest2_D.png` y `Chest2_S.png`: sprites del prefab `Chest`.
- `2 Dungeon Tileset/3 Animated objects/Spikes.png`: sprite del prefab `Spike`.

#### Objetos con referencias desde escenas o prefabs del juego

Hay **30 PNG** de objetos con vínculos serializados directos desde `SampleScene` o prefabs funcionales:

- `2 Objects/Blockage/`: `1.png`, `5.png`, `6.png`, `7.png`, `8.png`.
- `2 Objects/Bookshelf/`: `4.png`, `9.png`, `10.png`.
- `2 Objects/Bookshelf decor/`: `5.png`, `6.png`, `39.png`.
- `2 Objects/Boxes/`: `1.png`, `2.png`, `3.png`, `4.png`, `6.png`, `14.png`.
- `2 Objects/Chairs/`: `12.png`.
- `2 Objects/Other/`: `12.png`, `27.png`, `33.png`.
- `2 Objects/Tables/`: `1.png` a `8.png`.
- `2 Objects/Trapdoors/`: `1.png`.

Entre las referencias se encuentran los prefabs de cajas rompibles y barricada, la recogida de habilidad y los datos serializados del generador en `SampleScene`. El generador también contiene rutas de editor para `Blockage/5.png`–`8.png`, `Other/32.png` y `Other/34.png` como valores de respaldo si vuelve a hornearse la lista de decoración; la escena actual tiene su propia lista horneada.

#### Objetos que requieren comprobación en Unity antes de considerarlos activos

Otros **130 PNG** de `2 Objects` aparecen referenciados por assets de tiles y por `objects_level1.prefab`. Ese prefab no aparece enlazado desde otra escena o prefab en la búsqueda del proyecto, por lo que no los marco como sprites confirmados en gameplay. Podrían ser contenido de paleta/catálogo antiguo.

Las carpetas de esos archivos son `Blockage`, `Bookshelf`, `Bookshelf decor`, `Boxes`, `Chairs`, `Doors`, `Other`, `Tables`, `Torches` y `Trapdoors`. La mayoría usa nombres numéricos consecutivos. Hay además **1 PNG** de `2 Objects` sin referencia detectada.

### Enemigos — `3 Dungeon Enemies`

Sprites PNG encontrados con referencias: **13**.

- `3 Dungeon Enemies/1/D_Death.png`: referenciado por `Snake.prefab` y `Serpiente.prefab`.
- `3 Dungeon Enemies/2/`: `D_Death.png`, `D_Walk.png`, `S_Walk.png`, `U_Walk.png`; ligado a las animaciones/prefab del goblin base.
- `3 Dungeon Enemies/3/`: los mismos cuatro nombres; ligados a `GoblinSword.prefab`.
- `3 Dungeon Enemies/4/`: los mismos cuatro nombres; ligados a `GoblinFireball.prefab`.

### Interfaz y fuente — `4 GUI`

Recursos con referencias: **15 PNG y 1 fuente OTF**.

- `4 GUI/1 Interface/Window_Shop.png`.
- `4 GUI/2 Buttons/`: `Button_Exit.png`, `Button_NextLevel.png`, `Button_Shop.png`.
- `4 GUI/3 Icons/`: `Icon_01.png`, `Icon_04.png`, `Icon_05.png`, `Icon_06.png`, `Icon_07.png`, `Icon_09.png`, `Icon_11.png`, `Icon_17.png`, `Icon_41.png`, `Icon_43.png`.
- `4 GUI/4 Bars/Pip.png`.
- `4 GUI/TinyFontCraftpixPixel.otf`: fuente referenciada por elementos de la escena y prefabs de monedas y números de daño.

## Sprites que parecen no proceder de esos paquetes

- **Rata:** no encontré un sprite raster de rata en los paquetes revisados. `RatSpriteFactory` la genera mediante código y texturas creadas en tiempo de ejecución.
- Varios enemigos y efectos del proyecto también se dibujan con fábricas de sprites en código; no deben confundirse con PNG de CraftPix solo por tener estilo pixel art.

## Recursos sin referencias encontradas

Conteo de recursos raster/fuentes dentro de las carpetas de los paquetes; “sin referencia” significa que no encontré GUID usado en escenas, prefabs, animaciones, assets o código revisado.

| Carpeta | Recursos encontrados | Con referencia | Sin referencia |
|---|---:|---:|---:|
| `1 Characters` | 57 | 12 | 45 |
| `2 Dungeon Tileset` | 319 | 164 | 155 |
| `3 Dungeon Enemies` | 73 | 13 | 60 |
| `4 GUI` | 224 | 16 | 208 |
| `5Tiled_files` | 12 | 0 | 12 |

Los totales incluyen PNG, PSD y, en `4 GUI`, la fuente OTF. Los 12 PNG de `5Tiled_files` no tienen referencias Unity detectables; parecen exportaciones de hojas de Tiled o copias de las hojas fuente, no recursos conectados actualmente. “Sin referencia” es un buen candidato para revisión, pero antes de borrarlo conviene comprobar en Unity que no se use mediante una herramienta externa o flujo de edición manual.

## Resumen práctico

La sospecha inicial queda parcialmente confirmada: **el piso y los sprites del jugador sí son de estos paquetes; las ratas no**. Además hay recursos referenciados para flecha, sombra, varios goblins, el frame de muerte de serpiente, objetos del mapa, cofres/trampas, algunos iconos y la fuente de interfaz. Hay muchas más imágenes incluidas que las que tienen referencias detectables.

Los ZIP `craftpix-net-*.zip` están presentes localmente, pero no figuran como archivos versionados por Git en el estado revisado. Este inventario no cambia ni elimina ningún recurso.
