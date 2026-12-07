# El estilo pixel del juego

Medido sobre las hojas originales (respaldadas en `Tools/originales_goblin/`),
no descrito de memoria. Sirve para reemplazar el arte de Craft Pix por arte
propio sin que se note el cambio.

## El número que lo explica todo

**Un píxel de arte mide 4.4 píxeles de pantalla a 1080p.**

De ahí sale la sensación de "píxeles muy grandes". La cuenta:

| | |
|---|---|
| Lienzo por cuadro | **32 × 32 px** |
| Pixels Per Unit (import) | **32** |
| Escala raíz del prefab | **2** |
| → 1 píxel de arte | 2 ÷ 32 = **0.0625 unidades de mundo** |
| 1 cuadrícula del piso | **1 unidad** |
| → 1 píxel de arte | **1/16 de cuadrícula** |

Con la cámara de la escena (`baseZoom` 7.6, o sea 15.2 unidades de alto):

- a **1080p**: 1 píxel de arte = **4.4 px de pantalla**
- a **720p**: 1 píxel de arte = **3.0 px de pantalla**

## Lo que de verdad se dibuja

El lienzo es 32×32 pero **el personaje ocupa mucho menos**: el resto es aire
para que quepan los brazos de los ataques sin cambiar de lienzo.

| | goblin |
|---|---|
| Dibujo | **13 × 14 px** (11–15 según la pose) |
| Filas que ocupa | **y 7 a 20** de 32 |
| Los pies, siempre | **fila 20** |
| Centro horizontal | **x 14** |
| Alto en el juego | 14 × 0.0625 = **0.88 cuadrículas** |

Que los pies caigan SIEMPRE en la misma fila es lo que impide que el
personaje "salte" al cambiar de animación.

## La paleta: EDG32, y nada más

Los tres goblins juntos usan **12 colores, y los 12 son de la paleta
ENDESGA 32** (EDG32). No hay un solo color inventado.

El goblin verde usa **7**:

| hex | qué es | cuánto |
|---|---|---|
| `#181425` | contorno y sombra dura | 43% |
| `#63C74D` | verde del cuerpo | 21% |
| `#3E8948` | verde en sombra | 16% |
| `#733E39` | marrón del taparrabos | 10% |
| `#B86F50` | marrón claro | 6% |
| `#265C42` | verde más oscuro | 4% |
| `#3E2731` | marrón oscuro | 0.5% |

El de la espada suma `#E43B44` y `#A22633` (el rojo del pantalón y la ceja);
el de la máscara, `#FFFFFF` y `#C0CBDC`.

**Casi la mitad de los píxeles son el contorno.** A este tamaño el contorno no
es un detalle: es la mitad del dibujo, y es lo que hace que la silueta se lea
sobre un piso oscuro.

## Las reglas que el arte cumple

- **Contorno de 1 px** en `#181425`, cerrado alrededor de toda la silueta.
- **Sin antialiasing, sin degradados, sin tramado.** Cada color es un bloque
  plano. Siete colores en 13×14 píxeles no dan para más.
- **Dos a tres tonos por material**: base, sombra y (a veces) un tercero. El
  verde tiene tres; el marrón, tres.
- **Los ojos son dos píxeles oscuros** en la cara, separados por un píxel de
  nariz. En el juego van pintados con el rojo de `EnemyEyeColor`.
- **Luz desde arriba**: la sombra va abajo y a un lado, nunca arriba.

## Las hojas

Una tira **horizontal**, todos los cuadros de 32×32 pegados, sin márgenes ni
separadores.

| acción | cuadros | hoja |
|---|---|---|
| Idle | 4 | 128 × 32 |
| Walk | 6 | 192 × 32 |
| Attack | 4 | 128 × 32 |
| Hurt | 2 | 64 × 32 |
| Death | 8 | 256 × 32 |

Y **tres vistas** por acción, con el prefijo en el nombre:

- `D_` — de frente (bajando hacia la cámara)
- `S_` — de perfil, **mirando a la DERECHA** (el juego lo espeja solo)
- `U_` — de espaldas (subiendo). **Sin ojos**: no se le ve la cara.

## El import en Unity

```
Texture Type       Sprite (2D and UI)
Sprite Mode        Multiple   (la tira se corta en cuadros de 32)
Pixels Per Unit    32
Filter Mode        Point (no filter)
Compression        None
Alpha Is Transparency  ✔
```

`Filter Mode: Point` y `Compression: None` no son opcionales: con filtrado
bilineal los bordes se ensucian y con compresión aparecen colores que no están
en la paleta.

---

## Por qué el generador no está dando el estilo

Medido sobre lo que hay hoy en `Assets/3 Dungeon Enemies/2/`:

| archivo | cuadro | dibujo | colores |
|---|---|---|---|
| **original** | 32×32 | 13×14 | **7** |
| `Goblin_Walk_Down_sheet.png` | 38×38 | 26×38 | **70** |
| `Goblin_Walk_Up_sheet.png` | 42×42 | 28×42 | **69** |
| `goblin-death.png` | 132×132 | 73×127 | **1438** |

Son dos problemas distintos:

1. **El dibujo tiene el doble de resolución** (26×38 contra 13×14). Al
   encogerlo para que mida una cuadrícula, cada píxel de arte queda de la
   mitad del tamaño — y el personaje deja de verse "pixelado" al lado de los
   demás.
2. **La paleta se fue de las manos.** 70 colores en un sprite de este tamaño
   significan degradados y bordes suavizados; `goblin-death.png`, con 1438,
   directamente es una ilustración renderizada, no pixel art.

El tamaño del lienzo importa menos que las otras dos cosas: si el generador
entrega 32×32 con 7 colores, encaja; si entrega 38×38 con 70, no hay escala
que lo arregle.

---

## Prompt para pasarle a la otra IA

> Genera un sprite sheet de pixel art con estas reglas exactas:
>
> **Lienzo:** una tira horizontal de cuadros de **32×32 píxeles**, sin
> márgenes ni separación entre cuadros. Para idle: 4 cuadros (128×32 en
> total). Para caminar: 6 cuadros (192×32). Para atacar: 4. Para daño: 2.
> Para muerte: 8.
>
> **Tamaño del personaje dentro del cuadro:** el dibujo debe ocupar
> aproximadamente **13 píxeles de ancho por 14 de alto**, NO el lienzo
> completo. Debe quedar centrado horizontalmente y apoyado de manera que los
> pies caigan siempre en la **misma fila** en todos los cuadros de todas las
> animaciones (sobra espacio arriba para los brazos del ataque).
>
> **Paleta:** máximo **7 colores**, todos tomados de la paleta **ENDESGA 32
> (EDG32)**. Nada fuera de esa paleta. Para un personaje verde usa
> exactamente: `#181425` (contorno y sombra dura), `#63C74D` (base),
> `#3E8948` (sombra), `#265C42` (sombra profunda), `#733E39` y `#B86F50`
> (marrones de la ropa), `#3E2731` (marrón oscuro).
>
> **Técnica:** contorno cerrado de **1 píxel** en `#181425` alrededor de toda
> la silueta. **Sin antialiasing, sin degradados, sin tramado (dithering),
> sin sombras suaves.** Cada material se resuelve con 2 o 3 tonos planos. La
> luz viene de arriba: las sombras van abajo. Los ojos son **2 píxeles
> oscuros** en la cara, separados por 1 píxel.
>
> **Vistas:** tres hojas por animación — de frente, de perfil mirando a la
> **derecha**, y de espaldas. La de espaldas **no lleva ojos**.
>
> **Entrega:** PNG con fondo transparente, sin escalar. No agrandes la imagen:
> tiene que salir a 32 píxeles de alto reales.

Si el generador entrega algo más grande, **no lo reescales con suavizado**:
hay que redibujarlo a 32×32, o reducirlo con vecino más cercano y después
reducir la paleta a mano a los 7 colores de arriba.


---

# El estilo de los tilesets

Medido sobre `Assets/2 Dungeon Tileset/`, no descrito de memoria. Es lo que
hay que reproducir para sacar el tileset de Craft Pix sin que el piso cambie
de aspecto.

## El número que lo explica todo (y no es el de los personajes)

**Un tile mide 16 × 16 píxeles y ocupa exactamente una cuadrícula.**

| | |
|---|---|
| Tile | **16 × 16 px** |
| Pixels Per Unit | **16** |
| → 1 tile | 16 ÷ 16 = **1.00 unidad de mundo = 1 cuadrícula** |

Y acá está la trampa, porque **el piso tiene el píxel MÁS GRANDE que los
personajes**:

| | px de arte por cuadrícula |
|---|---|
| Tileset | **16** |
| Goblin | 33 |
| Mago | 46 |

O sea que un píxel del piso mide dos o tres píxeles de personaje. Es a
propósito y es parte del look: el piso es un fondo tranquilo de bloques
grandes y los personajes son la capa con detalle. **Si el generador entrega
tiles de 32 × 32 para una cuadrícula, el piso deja de verse como este juego**
aunque los colores sean correctos.

## La paleta: 9 colores, y los 9 son EDG32

Toda la hoja `Tileset.png` usa **nueve** colores. Sumando los objetos y los
animados, el tileset completo usa **diecisiete**, y **los diecisiete son de
ENDESGA 32**. No hay un solo color inventado.

Una rampa de piedra azulada de seis pasos:

| hex | qué es | cuánto |
|---|---|---|
| `#C0CBDC` | piedra clara, la cara de arriba | 31% |
| `#5A6988` | piedra media, el relleno | 21% |
| `#181425` | contorno y juntas | 18% |
| `#8B9BB4` | piedra clara en sombra | 14% |
| `#3A4466` | piedra oscura | 11% |
| `#262B44` | piedra más oscura, el fondo de los huecos | 3.5% |

Y una rampa de madera de tres, solo para escaleras y vigas:

| hex | cuánto |
|---|---|
| `#733E39` | 0.9% |
| `#3E2731` | 0.5% |
| `#B86F50` | 0.3% |

**Seis tonos de un solo material.** Eso es lo que da la lectura de piedra sin
usar textura ni ruido: el volumen se cuenta con pasos planos de la rampa, no
con píxeles sueltos salpicados.

## Cómo está armada la hoja

`Tileset.png` es **304 × 176 px**: una reja de **19 × 11 celdas de 16**, con
**83 tiles** recortados y el resto vacío. Sin márgenes ni separadores.

Lo que hay adentro, por grupos:

- **Un juego completo de muro autotile.** El bloque de arriba a la izquierda
  es una sala entera: cara superior del muro, las cuatro esquinas exteriores,
  las cuatro interiores, los cuatro lados y el relleno de piso. Es lo que
  permite dibujar cualquier forma de sala sin que se noten las uniones.
- **Piezas sueltas de muro**: tramos de uno, remates, cruces en T y
  transiciones en diagonal, para los pasillos y los recortes.
- **Piso**, liso y con variantes de grietas y juntas.
- **Huecos**: tiles casi negros (`#181425` y `#262B44`) con vigas y escaleras
  de madera en los bordes.
- **Una estructura redonda de 3 × 3** tiles.

## Los objetos son archivos aparte

Cajas, mesas, estanterías, barricadas: cada uno su propio PNG, **Sprite Mode
Single**, también a **PPU 16**, y de **4 colores** cada uno. Miden celdas
enteras o medias:

| ejemplo | píxeles | en cuadrículas |
|---|---|---|
| caja | 13 × 15 | 0.81 × 0.94 |
| mesa | 29 × 18 | 1.81 × 1.12 |
| barricada | 16 × 12 | 1.00 × 0.75 |

Los animados son **tiras horizontales**, igual que los personajes: el cofre
son 4 cuadros de 16 × 24, los pinchos 6 cuadros de 17 × 17.

## El import en Unity

```
Texture Type       Sprite (2D and UI)
Sprite Mode        Multiple   (la hoja), Single (cada objeto)
Pixels Per Unit    16
Filter Mode        Point (no filter)
Compression        None
Alpha Is Transparency  ✔
```

---

## Prompt para pasarle a la otra IA

> Genera un tileset de mazmorra en pixel art con estas reglas exactas:
>
> **Tamaño:** una hoja con una reja de tiles de **16 × 16 píxeles exactos**,
> sin márgenes ni separación entre tiles. Entrega la hoja como PNG con fondo
> transparente, sin escalar. **No la agrandes: los tiles tienen que salir a 16
> píxeles reales.** Es un tile deliberadamente de píxel grueso: cada tile es
> una loseta completa del piso.
>
> **Paleta: exactamente estos 9 colores y ninguno más**, todos de ENDESGA 32
> (EDG32):
> `#C0CBDC` (piedra clara, cara superior), `#8B9BB4` (piedra clara en
> sombra), `#5A6988` (piedra media, relleno), `#3A4466` (piedra oscura),
> `#262B44` (la más oscura, fondo de huecos), `#181425` (contorno y juntas),
> y para la madera `#B86F50`, `#733E39`, `#3E2731`.
>
> **Técnica:** el volumen se resuelve con **pasos planos de la rampa de
> piedra**, nunca con textura, ruido, tramado (dithering) ni degradados. Sin
> antialiasing. Las juntas entre bloques se dibujan con líneas de 1 píxel en
> `#181425`. La luz viene de arriba: la cara superior de los muros es la
> clara, el frente es el medio, la base es la oscura.
>
> **Lo que la hoja tiene que incluir:**
> 1. Un **juego completo de muro para autotile**: cara superior, las 4
>    esquinas exteriores, las 4 interiores, los 4 lados y el relleno. Tiene
>    que poder dibujar cualquier forma de sala sin uniones visibles.
> 2. **Piezas sueltas de muro**: tramos de un tile, remates, cruces en T.
> 3. **Piso**: una versión lisa y 3 o 4 variantes con grietas y juntas
>    distintas, para romper la repetición.
> 4. **Huecos**: tiles casi negros con bordes de madera, para los pozos.
>
> **Los objetos van en archivos aparte** (uno por objeto, no en la hoja), en
> la misma escala de 16 píxeles por loseta, con **4 colores cada uno**:
> cajas (~13 × 15 px), mesas (~29 × 18), estanterías, barricadas (~16 × 12).
>
> **Los objetos animados** son tiras horizontales de cuadros pegados, sin
> separación: por ejemplo un cofre de 4 cuadros de 16 × 24 px.

Si el generador entrega tiles más grandes de 16 px, **no los reescales con
suavizado**: hay que redibujarlos a 16 × 16, o reducirlos con vecino más
cercano y después reducir la paleta a mano a los 9 colores de arriba.
