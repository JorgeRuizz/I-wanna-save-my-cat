using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// El mapa del minijuego del libro: un recorrido procedural de inicio a meta,
/// construido lejos del mundo real y con tres superficies planas.
///
/// VIVE A 5000 UNIDADES DEL MAPA DE VERDAD, y esa es toda la separación que
/// hace falta. Era la parte con más formas de salir mal —que la bola empuje a
/// un goblin, que un meteoro caiga adentro, que el vigilante de atascos
/// rescate a la bola— y todas se resuelven igual: si no hay nada cerca, nada
/// se puede tocar. Funciona porque TODO este juego pregunta por cercanía
/// (`OverlapCircle`, distancia al jugador, radios), y la cámara principal está
/// recortada a los límites del mapa (ver `CameraFollow.SetBounds`).
///
/// ============================ EL GENERADOR ============================
///
/// YA NO ES UN LABERINTO, Y ESE FUE EL CAMBIO MÁS GRANDE QUE TUVO.
///
/// Durante varias versiones esto reusaba el algoritmo de
/// `ProceduralLevelGenerator` paso por paso: salas repartidas por muestreo con
/// rechazo, unidas con un árbol de expansión. Daba mapas buenos y resolvía el
/// problema equivocado — ver el comentario de `Generate`, que explica por qué
/// un laberinto le agrega a este minijuego una dificultad que no es la suya.
///
/// Ahora es un PASILLO SERPENTEANTE: carriles horizontales que alternan
/// sentido, unidos por un codo en cada punta. Una sola ruta, sin cruces y sin
/// callejones, con la dificultad puesta en los peligros y en los giros de 180
/// grados en vez de en acordarse por dónde se vino.
///
/// LO QUE SOBREVIVIÓ del generador viejo es todo lo que no dependía de la
/// forma: el tallado de huecos y lava con su comprobación de ruta, la nieve,
/// los refugios y la semilla. Lo que se fue son las salas.
///
/// POR QUÉ ESTÁ ESCRITO ACÁ Y NO SE LLAMA AL OTRO. `ProceduralLevelGenerator`
/// es un MonoBehaviour de 3000 líneas atado a los tilemaps de la escena, a las
/// Grietas, a los cofres y a la puerta de salida: no hay forma de pedirle "un
/// mapa de 40x30 en este otro lado" sin reescribirlo. Y extraer el algoritmo a
/// un ayudante compartido significaba tocar la generación de los mapas
/// normales, que es justo lo que no había que hacer. Se deja anotado como
/// refactor posible: si algún día hay un tercer usuario, los cuatro pasos de
/// arriba salen limpios a una clase estática.
///
/// TRES SUPERFICIES Y NADA MÁS: piso negro, pared gris, nieve blanca. Tiles
/// planos de un color, hechos con el mismo molde que usa el generador del
/// juego cuando no tiene tileset (`CreateFlatTile`). Sin arte todavía, a
/// propósito: lo que hay que poder juzgar en esta etapa es el recorrido y el
/// movimiento, y el arte tapa los dos.
///
/// NO SE LLAMA "Tilemap". Varios sistemas buscan los tilemaps de la partida
/// por nombre (`GameObject.Find("Tilemap")` en `GridRails`, `DarkZone`,
/// `LavaTerrain`). Un tilemap del minijuego con ese nombre podría ganarles la
/// búsqueda y mandar al pathfinding del juego real a leer esta salita.
/// </summary>
public class AbilityBookMiniMap : MonoBehaviour
{
    /// <summary>Lejos, y en una dirección en la que el generador no talla
    /// nunca. El mapa real mide como mucho un par de cientos de celdas.</summary>
    public static readonly Vector2 Origin = new Vector2(5000f, 5000f);

    /// <summary>EL TAMAÑO YA NO ES FIJO: lo decide el largo que se le pida al
    /// recorrido.
    ///
    /// La medida de referencia son las 54x38 casillas que tenía el mapa corto.
    /// Un recorrido "del doble" no es un mapa del doble de ancho —eso lo haría
    /// cuatro veces más grande— sino uno con el doble de ÁREA, o sea cada lado
    /// multiplicado por la raíz del factor. Así el largo del camino crece como
    /// se pidió y la sala no se deforma.
    ///
    /// Y la ventana del libro sigue mostrando 11 casillas, así que cuanto más
    /// largo el recorrido, menos se ve de una: la exploración es parte del
    /// desafío.</summary>
    /// <summary>LAS MEDIDAS DEL PASILLO. Son tres números y de ellos sale
    /// toda la forma del mapa.
    ///
    /// TRES DE ANCHO porque la bola mide 0.62: le queda más de una casilla de
    /// aire a cada lado, que es lo que permite corregir adentro del pasillo en
    /// vez de ir raspando. Con dos, cualquier golpe torcido termina en la
    /// pared; con cuatro, el pasillo deja de sentirse como un pasillo.
    ///
    /// DOS DE PARED entre carril y carril. Es el grosor que se ve en el
    /// dibujo: un tabique de uno se lee como una línea, y es justo el borde
    /// donde el relieve de los bloques tiene que notarse (ver
    /// `AbilityBookTileFactory`).</summary>
    private const int CorridorWidth = 3;
    private const int WallThickness = 2;
    private const int Margin = 2;

    /// <summary>El largo de cada carril, en casillas. Fijo a propósito: lo que
    /// alarga el recorrido es la cantidad de CARRILES, no estirar cada uno.
    ///
    /// Estirándolos, un mapa difícil sería el mismo pasillo más largo —la
    /// misma maniobra repetida más veces— y la ventana del libro muestra once
    /// casillas, así que un carril muy largo es un tramo recto en el que no
    /// pasa nada. Sumando carriles se suman CODOS, que es donde está la
    /// maniobra difícil.</summary>
    private const int LaneLength = 46;

    public int Width { get; private set; }
    public int Height { get; private set; }

    /// <summary>Cuántos carriles tiene ESTE pasillo. Es la única palanca del
    /// largo del recorrido: cada carril suma su largo más un codo.</summary>
    private int lanes;

    /// <summary>El recorrido, casilla por casilla, de la salida a la meta.
    ///
    /// LO SABE EL GENERADOR MIENTRAS DIBUJA, así que no hay que buscarlo
    /// después. Es la ventaja concreta de que el mapa sea un pasillo: la
    /// llave, los refugios y los parches de nieve se ubican por FRACCIÓN DEL
    /// CAMINO en vez de por coordenada suelta, que es como se ubican cosas en
    /// un recorrido que de verdad tiene un orden.</summary>
    private List<Vector2Int> path;

    // -------------------------------------------------------------- colores

    /// <summary>LA PALETA SALE DE LA REFERENCIA DEL JUEGO, no de inventar
    /// colores. Son los cuatro valores que se pidieron, y cada uno tiene un
    /// trabajo distinto que hacer:
    ///
    /// - **Vacío** (el fondo de la cámara, ver `AbilityBookMiniCamera`): el
    ///   azul casi negro del borde superior de la referencia. Es lo que hay
    ///   MÁS ALLÁ del mapa, y tiene que leerse como "acá no hay nada".
    /// - **Pared**: el gris azulado blanquecino. Es lo más claro de los
    ///   cuatro a propósito — la pared es el límite y tiene que saltar a la
    ///   vista antes que nada.
    /// - **Piso**: el azul oscuro. Transitable, pero oscuro: el protagonista
    ///   es la bola, no el suelo.
    /// - **Hueco**: NEGRO PURO, y por eso funciona. Es el único color de la
    ///   paleta sin nada de azul, así que no se puede confundir con el piso
    ///   por oscuro que esté el monitor. Un hueco que se parece al suelo es
    ///   una muerte que el jugador no entiende.</summary>
    /// <summary>La cúpula del refugio: AZUL PÁLIDO, ya no verde.
    ///
    /// El verde se fue de todo el minijuego porque ensuciaba la lectura del
    /// mapa. Lo que dice "acá hay techo" ahora es la LUZ: el piso del refugio
    /// es el mismo azul encendido (ver `AbilityBookTileFactory`) y encima late
    /// esta cúpula clara, como si la luz rebotara contra algo. Es la misma
    /// información con la paleta que se pidió.</summary>
    private static readonly Color ShelterRoofColor = new Color(0.72f, 0.86f, 1f);

    /// <summary>La lava. Naranja encendido, que es el único color cálido de
    /// toda la paleta: no se puede confundir con nada más de la pantalla.</summary>
    private static readonly Color LavaColor = new Color(0.78f, 0.27f, 0.09f);
    private static readonly Color LavaGlowColor = new Color(1f, 0.56f, 0.16f);

    /// <summary>El vacío de afuera del mapa. Lo pinta la cámara, no un tile:
    /// es lo que se ve donde el mapa se termina.</summary>
    public static readonly Color VoidColor = new Color(0.07f, 0.09f, 0.14f);

    private Tilemap floorMap;
    private Tilemap wallMap;

    private bool[,] solid;

    /// <summary>Las celdas con nieve. REGISTRO PROPIO Y NO `SnowField`: ese es
    /// global, está atado al tilemap de la partida y lo vacía `ClearAll()` al
    /// recargar un nivel. La nieve del libro no tiene por qué desaparecer
    /// porque el jugador bajó un piso, ni aparecer en el mapa de verdad.</summary>
    private readonly HashSet<Vector2Int> snow = new HashSet<Vector2Int>();

    /// <summary>Las celdas que son hueco. Se guardan aparte de `solid` porque
    /// NO son lo mismo: una pared frena a la bola y un hueco la deja pasar
    /// para que se caiga. Para la física el hueco es piso; para el minijuego
    /// es el final del intento.</summary>
    private readonly HashSet<Vector2Int> holes = new HashSet<Vector2Int>();

    /// <summary>Las celdas de lava. MISMA MECÁNICA QUE UN HUECO —se pasa por
    /// encima y se pierde el intento— y por eso comparten casi todo el camino
    /// de código. Lo que cambia es QUÉ SE VE: un hueco es un vacío negro y la
    /// lava es naranja y brilla, así que el jugador sabe que son dos peligros
    /// distintos aunque el castigo sea el mismo.
    ///
    /// Se guardan aparte de `holes` por eso: para poder pintarlas distinto y
    /// para que la caída sepa cuál de las dos animaciones corresponde.</summary>
    private readonly HashSet<Vector2Int> lava = new HashSet<Vector2Int>();

    /// <summary>Las casillas de refugio, y aparte los centros de cada uno
    /// para dibujarles el techo.
    ///
    /// SON LAS ÚNICAS CASILLAS QUE NO MATAN NI DEJAN MORIR. Un hueco y la lava
    /// matan al pisarlos; el piso común no mata, pero tampoco protege del
    /// meteorito que cae de arriba. El refugio es lo tercero: tiene techo (ver
    /// `AbilityBookMeteors`, que no apunta ni lastima a una bola refugiada).
    ///
    /// Se guardan aparte de `snow` y de `lava` por lo mismo que esas dos entre
    /// sí: comparten el ser "piso con una propiedad", y lo que cambia es que
    /// esa propiedad es buena.</summary>
    private readonly HashSet<Vector2Int> shelters = new HashSet<Vector2Int>();

    private readonly List<Vector2Int> shelterCores = new List<Vector2Int>();

    /// <summary>True si ese punto del mundo está bajo techo. Mismo criterio de
    /// CENTRO que `IsHole`: media bola asomada afuera no cuenta, ni para bien
    /// ni para mal.</summary>
    public bool IsSheltered(Vector2 world)
    {
        return shelters.Contains(ToCell(world));
    }

    /// <summary>Dónde nace la bola y dónde está la meta, en mundo.</summary>
    public Vector2 BallStart { get; private set; }
    public Vector2 Goal { get; private set; }

    /// <summary>Dónde está la llave. La meta no se abre sin ella, así que el
    /// recorrido no es "ir de A a B": es ir a buscar algo y recién después
    /// llegar. Eso dobla el camino sin agregar un metro de mapa y, sobre todo,
    /// convierte el trayecto en una DECISIÓN de ruta en vez de una línea.</summary>
    public Vector2 Key { get; private set; }

    private Vector2Int keyCell;

    public Rect Bounds => new Rect(Origin.x, Origin.y, Width, Height);

    /// <summary>True si en ese punto del mundo hay nieve. Lo pregunta la bola
    /// en cada cuadro de física.</summary>
    public bool HasSnow(Vector2 world)
    {
        return snow.Contains(ToCell(world));
    }

    /// <summary>True si ese punto del mundo cae adentro de un hueco. Lo
    /// pregunta la bola por su CENTRO: media bola asomada al borde no cuenta,
    /// igual que en el juego grande, donde el Centro de Energía se cae recién
    /// cuando su centro está sobre la celda (ver
    /// `EnergyCenterEffects.TryStartHoleFall`).</summary>
    public bool IsHole(Vector2 world)
    {
        return holes.Contains(ToCell(world));
    }

    /// <summary>True si ese punto es lava. Mismo criterio de centro que
    /// `IsHole`.</summary>
    public bool IsLava(Vector2 world)
    {
        return lava.Contains(ToCell(world));
    }

    /// <summary>True si ahí se pierde el intento, sea hueco o lava. Es lo que
    /// pregunta la bola: no le importa de cuál de los dos se trata, solo si
    /// puede seguir rodando.</summary>
    public bool IsDeadly(Vector2 world)
    {
        Vector2Int cell = ToCell(world);
        return holes.Contains(cell) || lava.Contains(cell);
    }

    /// <summary>El centro de la celda de hueco que contiene ese punto. Es a
    /// donde cae la bola: al medio del agujero y no al borde por el que
    /// entró.</summary>
    public Vector2 HoleCenter(Vector2 world)
    {
        Vector2Int cell = ToCell(world);
        return CellCenterWorld(cell);
    }

    /// <summary>Arma el mapa a partir de una SEMILLA.
    ///
    /// LA SEMILLA ES LO QUE HACE POSIBLE PAUSAR. Guardar un recorrido de cien
    /// por setenta celdas sería un archivo enorme y frágil; guardar el número
    /// con el que se sorteó son cuatro bytes, y volver a sembrar el azar con
    /// él devuelve EXACTAMENTE el mismo mapa — los mismos carriles, los mismos
    /// codos, los mismos huecos y la misma lava. Es la misma idea con la
    /// que el juego guarda sus pisos (`ProceduralLevelSeed`).
    ///
    /// SE RESTAURA EL AZAR GLOBAL AL TERMINAR. `Random.InitState` es de todo
    /// Unity: sembrarlo y dejarlo sembrado haría que el resto de la partida
    /// —qué suelta un goblin, qué sale en los Dados— quedara enganchado a la
    /// semilla del minijuego. Se guarda el estado antes y se devuelve después,
    /// así esto no le toca el azar a nadie.</summary>
    public static AbilityBookMiniMap Create(int seed, float lengthFactor, int hazardLevel)
    {
        GameObject gridObj = new GameObject("MinijuegoLibro");
        gridObj.transform.position = new Vector3(Origin.x, Origin.y, 0f);

        Grid grid = gridObj.AddComponent<Grid>();
        grid.cellSize = new Vector3(1f, 1f, 0f);

        AbilityBookMiniMap map = gridObj.AddComponent<AbilityBookMiniMap>();

        map.Seed = seed;
        map.hazardLevel = hazardLevel;

        // EL MAPA SE MIDE DESDE EL PASILLO, no al revés. Antes se elegía un
        // rectángulo y se metían salas adentro; ahora se decide cuántos
        // carriles tiene el recorrido y el rectángulo es exactamente el que
        // hace falta para que entren. Así no queda un solo tile de relleno.
        map.lanes = Mathf.Clamp(Mathf.RoundToInt(3.2f * lengthFactor), 4, 12);

        map.Width = LaneLength + Margin * 2;
        map.Height = Margin * 2 + map.lanes * CorridorWidth
            + (map.lanes - 1) * WallThickness;

        Random.State before = Random.state;
        Random.InitState(seed);

        map.Build(gridObj.transform);

        Random.state = before;

        return map;
    }

    /// <summary>La semilla con la que se armó. La guarda la sesión pausada
    /// (ver `AbilityBookProgress`).</summary>
    public int Seed { get; private set; }

    /// <summary>Cuántos peligros poner, de 0 (suave) a 2 (bravo). Sale de la
    /// dificultad elegida para la partida.</summary>
    private int hazardLevel;

    // ================================================================ armado

    private void Build(Transform parent)
    {
        // DOS TILEMAPS, COMO EN EL JUEGO DE VERDAD: uno de piso sin collider y
        // otro de paredes con collider. Un solo tilemap con collider pondría
        // pared también debajo del piso y la bola no podría moverse.
        floorMap = NewTilemap(parent, "MinijuegoPiso", 0, false);
        wallMap = NewTilemap(parent, "MinijuegoParedes", 1, true);

        Generate();

        // ================ EL DIBUJO MIRA A LOS VECINOS ================
        //
        // Antes cada celda se pintaba sola, con un color plano, y el mapa
        // quedaba como un papel cuadriculado. Ahora cada tile se elige
        // sabiendo QUÉ TIENE ENCIMA Y DEBAJO, y de ahí sale todo el relieve
        // (ver `AbilityBookTileFactory`, que explica de dónde viene la luz):
        //
        // - Una pared con piso ABAJO es el borde del corredor que el jugador
        //   mira de frente: se le marca el grosor en su canto inferior.
        // - Un piso con pared ARRIBA recibe la sombra que esa pared proyecta.
        //   Es la pieza que hace que la pared se apoye en vez de flotar.
        //
        // Las dos preguntas son de una celda de distancia, se hacen una vez al
        // armar el mapa y no cuestan nada.
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                Vector3Int cell = new Vector3Int(x, y, 0);
                int variant = VariantFor(x, y);

                if (solid[x, y])
                {
                    bool facingCorridor = y > 0 && !solid[x, y - 1];

                    wallMap.SetTile(cell, AbilityBookTileFactory.Wall(variant, facingCorridor));
                    continue;
                }

                Vector2Int flat = new Vector2Int(x, y);
                bool underWall = y + 1 < Height && solid[x, y + 1];

                // EL HUECO NO LLEVA SOMBRA NI VARIANTE: es negro puro y vacío,
                // y cualquier cosa dibujada adentro lo acercaría a la nieve
                // —que ahora también es negra— justo cuando la diferencia
                // entre los dos es perder el intento o no.
                if (holes.Contains(flat))
                {
                    floorMap.SetTile(cell, AbilityBookTileFactory.Hole());
                }
                else if (lava.Contains(flat))
                {
                    floorMap.SetTile(cell, AbilityBookTileFactory.Lava(variant));
                }
                else if (shelters.Contains(flat))
                {
                    floorMap.SetTile(cell, AbilityBookTileFactory.Shelter(variant, underWall));
                }
                else if (snow.Contains(flat))
                {
                    floorMap.SetTile(cell, AbilityBookTileFactory.Snow(variant, underWall));
                }
                else
                {
                    floorMap.SetTile(cell, AbilityBookTileFactory.Floor(variant, underWall));
                }
            }
        }

        PaintLavaGlow(parent);
        PaintShelterRoofs(parent);
    }

    private static Tilemap NewTilemap(Transform parent, string name, int order, bool solidMap)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);

        Tilemap map = obj.AddComponent<Tilemap>();

        TilemapRenderer renderer = obj.AddComponent<TilemapRenderer>();
        renderer.sortingOrder = order;

        if (!solidMap) return map;

        // `TilemapCollider2D` + `CompositeCollider2D` y no el collider pelado.
        // El pelado hace una caja POR TILE, y una bola rápida que cruza la
        // junta entre dos cajas vecinas se engancha en el borde invisible: es
        // el clásico "se traba en una pared lisa". El compuesto funde todas las
        // cajas en un solo contorno y esas juntas dejan de existir.
        TilemapCollider2D collider = obj.AddComponent<TilemapCollider2D>();

        Rigidbody2D body = obj.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Static;

        CompositeCollider2D composite = obj.AddComponent<CompositeCollider2D>();
        composite.geometryType = CompositeCollider2D.GeometryType.Polygons;

        collider.usedByComposite = true;

        return map;
    }

    /// <summary>Qué versión del tile le toca a esta celda.
    ///
    /// UN REVOLTIJO BARATO Y ESTABLE. Hace falta que dos celdas vecinas casi
    /// nunca saquen la misma variante —si no, las manchas se alinean y se ve
    /// el patrón, que es peor que no tener textura— y que la misma celda saque
    /// siempre la misma, porque el mapa se vuelve a dibujar igual al retomar
    /// un desafío pausado.
    ///
    /// Los dos primos mezclan las coordenadas lo suficiente para que las
    /// variantes no formen bandas ni diagonales. No es azar: es determinista y
    /// no toca el `Random` de nadie.</summary>
    private static int VariantFor(int x, int y)
    {
        int hash = x * 73856093 ^ y * 19349663;

        return Mathf.Abs(hash) % AbilityBookTileFactory.Variants;
    }

    // ============================================================ el recorrido

    /// <summary>El recorrido: UN PASILLO, no un laberinto.
    ///
    /// ================ POR QUÉ SE TIRÓ EL GENERADOR DE SALAS ================
    ///
    /// Lo que había antes repartía salas y las unía con un árbol de expansión:
    /// un laberinto con cruces y rutas alternativas. Funcionaba, y resolvía el
    /// problema equivocado. Este minijuego enseña UNA cosa —mover el Centro a
    /// golpes de daga— y un laberinto le agrega una segunda, que es acordarse
    /// por dónde iba. La dificultad terminaba viniendo de no entender el mapa
    /// en vez de no dominar el golpe.
    ///
    /// Un pasillo serpenteante deja la dificultad donde tiene que estar: el
    /// jugador siempre sabe adónde va, y lo único que puede salir mal es la
    /// ejecución.
    ///
    /// SERPENTINA Y NO ESPIRAL, pudiendo ser cualquiera de las dos. La
    /// serpentina da giros de 180 grados —que es la maniobra difícil de verdad
    /// con una bola que se mueve a empujones— y llena el rectángulo sin
    /// desperdiciar nada. Una espiral da curvas más suaves y deja el centro del
    /// mapa para el final, lo que obliga a un pasillo de salida cruzando todo
    /// lo ya recorrido: ahí reaparecen los cruces que justamente se querían
    /// sacar.
    ///
    /// NO HAY BIFURCACIONES, Y NO ES POR SUERTE: solo se tallan los carriles y
    /// los codos que los unen. Todo lo demás queda macizo, así que no existe
    /// una segunda ruta ni un callejón sin salida que probar.
    ///
    /// LO QUE SÍ SE CONSERVA son los peligros y el recorrido de llave, candado
    /// y portal: lo que cambia es la forma del suelo, no las reglas. Los huecos
    /// y la lava se siguen tallando con la misma comprobación de siempre (ver
    /// `CarveHoles`), que acá además trabaja más fina — en un pasillo de tres
    /// de ancho, un peligro que lo cruce entero lo corta, y la comprobación lo
    /// rechaza sola.</summary>
    private void Generate()
    {
        solid = new bool[Width, Height];
        snow.Clear();

        // Todo macizo: a partir de acá solo se TALLA piso, nunca se agrega
        // pared. Así el borde queda sellado por omisión y la bola no se puede
        // ir del recorrido.
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++) solid[x, y] = true;
        }

        path = CarveSerpentine();

        BallStart = CellCenterWorld(path[0]);
        Goal = CellCenterWorld(path[path.Count - 1]);

        // LA LLAVE, PASADA LA MITAD DEL CAMINO. Con el recorrido hecho una
        // línea, "dónde va la llave" deja de ser una elección de sala y pasa a
        // ser una fracción del trayecto. A un 60% el jugador ya se peleó con la
        // mayor parte del pasillo antes de conseguirla, y todavía le queda un
        // tramo para volverlo a jugar con el candado esperando.
        keyCell = path[Mathf.Clamp(Mathf.RoundToInt(path.Count * 0.6f), 1, path.Count - 2)];
        Key = CellCenterWorld(keyCell);

        CarveHoles(path[0], path[path.Count - 1]);

        PaintSnow();

        // LOS REFUGIOS VAN ÚLTIMOS, y el orden es el mismo argumento que hizo
        // mover la llave: un refugio tiene que poder MIRAR lo que ya está
        // tallado para no caer sobre un hueco, sobre lava ni sobre nieve.
        CarveShelters();
    }

    /// <summary>Talla la serpentina y devuelve su recorrido, casilla por
    /// casilla, de la salida a la meta.
    ///
    /// EL RECORRIDO SE DEVUELVE Y NO SE RECALCULA DESPUÉS. Saber el orden del
    /// camino es lo que permite poner la llave "al 60%" y repartir los peligros
    /// por tramos en vez de por coordenadas sueltas — con un laberinto eso
    /// habría pedido un pathfinding; con un pasillo, el generador ya lo sabe
    /// mientras lo dibuja.
    ///
    /// Se recorre por el CENTRO de cada carril: el pasillo mide tres de ancho y
    /// la fila del medio es la que une un codo con el siguiente.</summary>
    private List<Vector2Int> CarveSerpentine()
    {
        List<Vector2Int> route = new List<Vector2Int>();

        int left = Margin;
        int right = Width - 1 - Margin;

        for (int lane = 0; lane < lanes; lane++)
        {
            int bottom = Margin + lane * (CorridorWidth + WallThickness);
            int middle = bottom + CorridorWidth / 2;

            // El carril entero, de punta a punta.
            CarveRect(new RectInt(left, bottom, right - left + 1, CorridorWidth));

            // Los carriles alternan sentido: ese zigzag ES el recorrido.
            bool toRight = lane % 2 == 0;

            if (toRight)
            {
                for (int x = left; x <= right; x++) route.Add(new Vector2Int(x, middle));
            }
            else
            {
                for (int x = right; x >= left; x--) route.Add(new Vector2Int(x, middle));
            }

            if (lane == lanes - 1) break;

            // EL CODO: sube al carril siguiente por la punta donde este
            // terminó. Se talla del ancho del pasillo para que el giro no sea
            // un embudo — una bola que llega lanzada tiene que poder doblar.
            int turnX = toRight ? right - CorridorWidth + 1 : left;
            int nextBottom = bottom + CorridorWidth + WallThickness;

            CarveRect(new RectInt(turnX, bottom, CorridorWidth,
                nextBottom + CorridorWidth - bottom));

            int turnMiddle = turnX + CorridorWidth / 2;
            int nextMiddle = nextBottom + CorridorWidth / 2;

            for (int y = middle + 1; y <= nextMiddle; y++)
            {
                route.Add(new Vector2Int(turnMiddle, y));
            }
        }

        return route;
    }

    private void CarveRect(RectInt rect)
    {
        for (int y = rect.yMin; y < rect.yMax; y++)
        {
            for (int x = rect.xMin; x < rect.xMax; x++) Dig(x, y);
        }
    }

    /// <summary>La nieve: TRAMOS del pasillo, no parches en salas.
    ///
    /// EL CAMBIO DE FORMA LE CAMBIA EL SENTIDO. En un laberinto, un parche
    /// ovalado en una sala era una zona que se podía rodear pegándose a la
    /// pared; en un pasillo de tres de ancho, un tramo helado hay que
    /// CRUZARLO. Eso lo convierte en lo que siempre quiso ser: un pedazo de
    /// recorrido donde la bola frena cuatro veces menos y hay que anticipar el
    /// codo que viene mucho antes de llegar.
    ///
    /// SE PINTA SOBRE EL RECORRIDO Y A LO ANCHO: para cada casilla del camino
    /// se moja también lo que tiene al lado, así el hielo ocupa el pasillo
    /// entero y no una franja por la que se puede esquivar.
    ///
    /// NUNCA EN EL ARRANQUE. Los primeros metros son donde el jugador prueba
    /// el golpe; que ahí el piso no responda como el resto es enseñar mal la
    /// mecánica.</summary>
    private void PaintSnow()
    {
        if (path == null || path.Count < 40) return;

        int patches = Random.Range(2, 5);

        for (int i = 0; i < patches; i++)
        {
            int length = Random.Range(7, 17);
            int last = path.Count - length - 3;
            if (last <= SafeStart) continue;

            int from = Random.Range(SafeStart, last);

            for (int k = 0; k < length; k++)
            {
                SpreadAcross(path[from + k], snow);
            }
        }
    }

    /// <summary>Marca una casilla del camino y todo el ancho del pasillo a su
    /// alrededor.</summary>
    private void SpreadAcross(Vector2Int at, HashSet<Vector2Int> into)
    {
        for (int dy = -CorridorWidth / 2; dy <= CorridorWidth / 2; dy++)
        {
            for (int dx = -CorridorWidth / 2; dx <= CorridorWidth / 2; dx++)
            {
                Vector2Int cell = new Vector2Int(at.x + dx, at.y + dy);

                if (cell.x <= 0 || cell.y <= 0) continue;
                if (cell.x >= Width - 1 || cell.y >= Height - 1) continue;
                if (solid[cell.x, cell.y]) continue;

                into.Add(cell);
            }
        }
    }

    /// <summary>Cuántas casillas del arranque quedan limpias de todo. Es el
    /// tramo donde el jugador se acomoda: sin peligros, sin hielo y sin
    /// sorpresas.</summary>
    private const int SafeStart = 14;

    /// <summary>Un refugio cada tanto, SOBRE el recorrido.
    ///
    /// REPARTIDOS POR DISTANCIA Y NO POR SALA, que es la traducción directa
    /// del cambio de forma: ya no hay salas. Cada tantas casillas de camino se
    /// prueba poner uno, así quedan a una distancia pareja y el jugador puede
    /// contar con que "más adelante hay otro" sin tener que buscarlo.
    ///
    /// LA CRUZ ENTRA JUSTA EN EL PASILLO: tres de ancho significa que el
    /// centro va en la fila del medio y las puntas de arriba y abajo tocan las
    /// paredes. Es una casualidad util — el refugio ocupa el pasillo a lo
    /// ancho, asi que no se puede pasar de largo por un costado sin querer.
    ///
    /// LOS QUE NO ENTRAN SE SALTAN sin drama: si en ese punto hay un hueco,
    /// lava o hielo, no hay refugio ahi y el siguiente queda un poco mas
    /// lejos. Ver `ShelterFits`, que es el mismo de antes y no cambio.</summary>
    private void CarveShelters()
    {
        if (path == null || path.Count < 40) return;

        // Uno cada tanto, con un piso: en un pasillo corto no pueden quedar
        // pegados, y en uno largo no pueden quedar a medio mapa de distancia.
        int spacing = Mathf.Clamp(path.Count / 7, 24, 60);

        for (int i = spacing; i < path.Count - CorridorWidth; i += spacing)
        {
            Vector2Int core = path[i];

            if (!ShelterFits(core)) continue;

            shelters.Add(core);
            shelters.Add(core + Vector2Int.up);
            shelters.Add(core + Vector2Int.down);
            shelters.Add(core + Vector2Int.left);
            shelters.Add(core + Vector2Int.right);

            shelterCores.Add(core);
        }
    }

    /// <summary>True si la cruz entera cae sobre piso limpio.
    ///
    /// SE PIDEN LAS CINCO CASILLAS, no solo el medio. Un refugio con una punta
    /// metida en la pared se ve cortado, y uno con una punta sobre un hueco es
    /// una trampa: el jugador apunta al verde, se pasa media casilla y se cae
    /// dentro del único lugar que creía seguro.</summary>
    private bool ShelterFits(Vector2Int core)
    {
        if (!ShelterCellFits(core)) return false;
        if (!ShelterCellFits(core + Vector2Int.up)) return false;
        if (!ShelterCellFits(core + Vector2Int.down)) return false;
        if (!ShelterCellFits(core + Vector2Int.left)) return false;
        if (!ShelterCellFits(core + Vector2Int.right)) return false;

        return true;
    }

    private bool ShelterCellFits(Vector2Int cell)
    {
        if (cell.x <= 0 || cell.y <= 0 || cell.x >= Width - 1 || cell.y >= Height - 1) return false;
        if (solid[cell.x, cell.y]) return false;

        if (holes.Contains(cell) || lava.Contains(cell)) return false;

        // NI SOBRE NIEVE. Sobre hielo el Centro no se queda quieto donde lo
        // dejaste: frena cuatro veces más despacio y se va deslizando fuera
        // del refugio. Un abrigo del que te resbalas no abriga.
        if (snow.Contains(cell)) return false;

        if (shelters.Contains(cell)) return false;

        return true;
    }

    /// <summary>Reparte los huecos, y NINGUNO puede cortar el camino a la
    /// meta.
    ///
    /// LA GARANTÍA SE COMPRUEBA, NO SE ESTIMA. Lo fácil sería repartirlos
    /// lejos del camino recto y confiar; lo correcto es que cada hueco
    /// candidato se pruebe: se lo pone, se busca si todavía se llega del
    /// inicio a la meta sin pisar huecos, y si la respuesta es no, se lo saca.
    /// Así es IMPOSIBLE generar un mapa sin solución, por mala suerte que haya
    /// en el sorteo.
    ///
    /// Cuesta un barrido por candidato —unas 2000 celdas, treinta veces, una
    /// sola vez al abrir el libro— y a cambio el criterio de aceptación
    /// "siempre existe una ruta alcanzable hasta la meta" deja de depender de
    /// la suerte.
    ///
    /// NI EN EL INICIO NI EN LA META, y con un radio de respeto alrededor de
    /// los dos: nacer al borde de un agujero o tener que frenar sobre la meta
    /// para no pasarse de largo y caer son dos formas de castigar al jugador
    /// por algo que no decidió.</summary>
    private void CarveHoles(Vector2Int start, Vector2Int goal)
    {
        const int attempts = 70;
        const int safeRadius = 4;

        int wanted = Random.Range(10, 19);
        int placed = 0;

        for (int i = 0; i < attempts && placed < wanted; i++)
        {
            int x = Random.Range(2, Width - 2);
            int y = Random.Range(2, Height - 2);

            Vector2Int cell = new Vector2Int(x, y);

            if (solid[x, y] || holes.Contains(cell)) continue;
            if ((cell - start).sqrMagnitude < safeRadius * safeRadius) continue;
            if ((cell - goal).sqrMagnitude < safeRadius * safeRadius) continue;

            holes.Add(cell);

            // Y acá se comprueba. Si este hueco deja la meta sin camino, se
            // deshace y se prueba otro lugar.
            if (!RouteIsWalkable(start, goal)) holes.Remove(cell);
            else placed++;
        }

        CarveLava(start, goal);
    }

    /// <summary>La lava: charcos de dos a cuatro celdas, con la MISMA
    /// comprobación que los huecos — ninguno puede dejar la meta sin camino.
    ///
    /// EN CHARCOS Y NO EN CELDAS SUELTAS, que es la diferencia con los huecos.
    /// Un hueco suelto es un obstáculo puntual que se esquiva de refilón; un
    /// charco es una zona que hay que rodear, y rodear en una bola con inercia
    /// es donde está el desafío. Son dos peligros con el mismo castigo y dos
    /// formas distintas de pedirte que frenes.
    ///
    /// CUÁNTA, SEGÚN LA DIFICULTAD. En suave hay poca y en bravo hay bastante,
    /// pero la comprobación de camino es la misma en los tres: subir la
    /// dificultad hace el recorrido más incómodo, nunca imposible.</summary>
    private void CarveLava(Vector2Int start, Vector2Int goal)
    {
        int pools = 3 + hazardLevel * 3;
        int safeRadius = 5;

        for (int i = 0; i < pools * 6 && pools > 0; i++)
        {
            int x = Random.Range(2, Width - 2);
            int y = Random.Range(2, Height - 2);

            Vector2Int seedCell = new Vector2Int(x, y);
            if (!IsPlainFloor(seedCell)) continue;
            if ((seedCell - start).sqrMagnitude < safeRadius * safeRadius) continue;
            if ((seedCell - goal).sqrMagnitude < safeRadius * safeRadius) continue;

            List<Vector2Int> pool = new List<Vector2Int> { seedCell };

            int extra = Random.Range(1, 4);
            for (int k = 0; k < extra; k++)
            {
                Vector2Int grown = pool[Random.Range(0, pool.Count)]
                    + new Vector2Int(Random.Range(-1, 2), Random.Range(-1, 2));

                if (IsPlainFloor(grown) && !pool.Contains(grown)) pool.Add(grown);
            }

            for (int k = 0; k < pool.Count; k++) lava.Add(pool[k]);

            if (RouteIsWalkable(start, goal))
            {
                pools--;
                continue;
            }

            // El charco entero se deshace, no una celda: sacar media lava
            // dejaría manchones de una celda que es justo lo que no se quería.
            for (int k = 0; k < pool.Count; k++) lava.Remove(pool[k]);
        }
    }

    /// <summary>Piso común: ni pared, ni hueco, ni lava ya puesta.</summary>
    private bool IsPlainFloor(Vector2Int cell)
    {
        if (cell.x <= 1 || cell.y <= 1 || cell.x >= Width - 2 || cell.y >= Height - 2) return false;
        if (solid[cell.x, cell.y]) return false;

        return !holes.Contains(cell) && !lava.Contains(cell);
    }

    /// <summary>El RECORRIDO COMPLETO es caminable: del inicio a la llave y de
    /// la llave al candado.
    ///
    /// Comprobar solo inicio -> meta no alcanza, y ese fue el bug: un hueco
    /// puede dejar la meta perfectamente accesible y encerrar la llave, y sin
    /// llave el candado no abre. El desafío queda imposible y nada lo avisa.</summary>
    private bool RouteIsWalkable(Vector2Int start, Vector2Int goal)
    {
        return PathExists(start, keyCell) && PathExists(keyCell, goal);
    }

    /// <summary>¿Se puede ir de A a B pisando solo piso, sin cruzar huecos?
    ///
    /// Los huecos cuentan como intransitables ACÁ aunque para la física sean
    /// piso: lo que esta pregunta mide es si el jugador tiene un camino, y el
    /// jugador no puede cruzar un agujero.</summary>
    private bool PathExists(Vector2Int from, Vector2Int to)
    {
        bool[,] seen = new bool[Width, Height];

        Queue<Vector2Int> pending = new Queue<Vector2Int>();
        pending.Enqueue(from);
        seen[from.x, from.y] = true;

        Vector2Int[] steps =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0),
            new Vector2Int(0, 1), new Vector2Int(0, -1),
        };

        while (pending.Count > 0)
        {
            Vector2Int at = pending.Dequeue();
            if (at == to) return true;

            for (int i = 0; i < steps.Length; i++)
            {
                int nx = at.x + steps[i].x;
                int ny = at.y + steps[i].y;

                if (nx < 0 || ny < 0 || nx >= Width || ny >= Height) continue;
                if (seen[nx, ny] || solid[nx, ny]) continue;
                Vector2Int step = new Vector2Int(nx, ny);
                if (holes.Contains(step) || lava.Contains(step)) continue;

                seen[nx, ny] = true;
                pending.Enqueue(new Vector2Int(nx, ny));
            }
        }

        return false;
    }

    private void Dig(int x, int y)
    {
        // El borde nunca se talla: el recorrido tiene que quedar cerrado o la
        // bola se va al vacío.
        if (x <= 1 || y <= 1 || x >= Width - 2 || y >= Height - 2) return;

        solid[x, y] = false;
    }

    // ============================================================== auxiliares

    /// <summary>El resplandor naranja encima de cada celda de lava.
    ///
    /// Va como sprite suelto y no como parte del tile porque LATE: un tile es
    /// un dibujo quieto, y lo que hace que la lava se lea como lava es que
    /// respire. Es el mismo recurso que usan los pozos del calabozo
    /// (`LavaSpriteFactory.Glow`), así que no hay arte nuevo.</summary>
    private void PaintLavaGlow(Transform parent)
    {
        if (lava.Count == 0) return;

        GameObject holder = new GameObject("BrilloDeLava");
        holder.transform.SetParent(parent, false);

        foreach (Vector2Int cell in lava)
        {
            GameObject glow = new GameObject("Brillo");
            glow.transform.SetParent(holder.transform, false);
            glow.transform.position = CellCenterWorld(cell);

            SpriteRenderer renderer = glow.AddComponent<SpriteRenderer>();
            renderer.sprite = LavaSpriteFactory.Glow(0);
            renderer.color = new Color(LavaGlowColor.r, LavaGlowColor.g, LavaGlowColor.b, 0.5f);
            renderer.sortingOrder = 2;
        }
    }

    /// <summary>El techo de cada refugio: una cúpula verde encima de la cruz.
    ///
    /// NO ES ADORNO, ES LA EXPLICACIÓN. El color verde del piso ya dice
    /// "seguro", pero no dice POR QUÉ, y lo que hay que entender es que el
    /// peligro de arriba —el meteorito— no entra. Una cúpula dibujada sobre
    /// las casillas es la forma de decir "esto tiene techo" sin una línea de
    /// texto, que es lo que se pidió: la mecánica se descubre mirando.
    ///
    /// Mismo recurso que el resplandor de la lava y de la meta
    /// (`GlowSpriteFactory.Halo`), así que no hay arte nuevo — y queda del
    /// mismo verde que el candado abierto.</summary>
    private void PaintShelterRoofs(Transform parent)
    {
        if (shelterCores.Count == 0) return;

        GameObject holder = new GameObject("TechosDeRefugio");
        holder.transform.SetParent(parent, false);

        for (int i = 0; i < shelterCores.Count; i++)
        {
            GameObject roof = new GameObject("Techo");
            roof.transform.SetParent(holder.transform, false);
            roof.transform.position = CellCenterWorld(shelterCores[i]);

            // Tres casillas de ancho: tapa la cruz entera y se desvanece justo
            // en su borde, así el límite de lo seguro se ve.
            roof.transform.localScale = Vector3.one * 3f;

            SpriteRenderer renderer = roof.AddComponent<SpriteRenderer>();
            renderer.sprite = GlowSpriteFactory.Halo;
            renderer.color = new Color(ShelterRoofColor.r, ShelterRoofColor.g, ShelterRoofColor.b, 0.26f);
            renderer.sortingOrder = 2;
        }
    }

    // ==================================================== los checkpoints
    //
    // Lo que sigue existe para `MiniGameCheckpoints` (ver la Tarea 2): un
    // checkpoint vive SOBRE el recorrido, y activarlo convierte en huecos las
    // losas de alrededor. Todo eso necesita poder hablar del recorrido en
    // fracciones y poder cambiar una losa sin reconstruir el mapa.
    //
    // Se expone lo MINIMO para eso. El recorrido en si no se publica: una
    // lista mutable en manos de otro sistema es la forma mas facil de que el
    // mapa deje de coincidir consigo mismo.

    /// <summary>Cuantas celdas tiene el recorrido, de principio a fin.</summary>
    public int PathLength => path != null ? path.Count : 0;

    /// <summary>La celda del recorrido que esta a esa fraccion del camino.
    /// 0 es donde nace la bola y 1 es la meta.</summary>
    public Vector2Int PathCellAt(float fraction)
    {
        if (path == null || path.Count == 0) return Vector2Int.zero;

        int index = Mathf.Clamp(Mathf.RoundToInt((path.Count - 1) * Mathf.Clamp01(fraction)),
            0, path.Count - 1);

        return path[index];
    }

    /// <summary>Y su centro en coordenadas de mundo.</summary>
    public Vector2 PathPointAt(float fraction)
    {
        return CellCenterWorld(PathCellAt(fraction));
    }

    /// <summary>Que tan avanzado esta un punto del mundo sobre el recorrido, de
    /// 0 a 1. Sirve para saber si el jugador ya paso un checkpoint.
    ///
    /// Se busca la celda del recorrido MAS CERCANA y no una coincidencia
    /// exacta: la bola se mueve en continuo y casi nunca esta justo en el
    /// centro de una celda del camino.</summary>
    public float ProgressAt(Vector2 world)
    {
        if (path == null || path.Count <= 1) return 0f;

        Vector2Int cell = ToCell(world);

        int best = 0;
        int bestDistance = int.MaxValue;

        for (int i = 0; i < path.Count; i++)
        {
            int dx = path[i].x - cell.x;
            int dy = path[i].y - cell.y;
            int d = dx * dx + dy * dy;

            if (d >= bestDistance) continue;

            bestDistance = d;
            best = i;
        }

        return best / (float)(path.Count - 1);
    }

    /// <summary>Convierte en hueco la celda del recorrido que esta a esa
    /// fraccion, y las de su ancho. Devuelve false si ya era hueco.
    ///
    /// SE HUNDE EL ANCHO ENTERO DEL PASILLO y no una sola celda: el pasillo
    /// mide tres de ancho (`CorridorWidth`), asi que hundir solo la del camino
    /// dejaria dos carriles por los que volver caminando — y lo que se pidio
    /// es que el jugador entienda que ya no puede regresar.</summary>
    public bool CarveHoleAt(float fraction)
    {
        return CarveColumn(PathCellAt(fraction), true);
    }

    /// <summary>Lo contrario: devuelve el piso donde habia hueco. Lo usa la
    /// reconstruccion del camino hacia adelante.</summary>
    public bool RestoreFloorAt(float fraction)
    {
        return CarveColumn(PathCellAt(fraction), false);
    }

    /// <summary>Hunde o devuelve la franja de pasillo que contiene a `cell`.
    ///
    /// SOLO TOCA LO QUE ERA PISO NORMAL. La lava, la nieve y sobre todo los
    /// REFUGIOS son parte del diseño del nivel: convertir un refugio en hueco
    /// le sacaria al jugador el unico lugar seguro de ese tramo, y devolverlo
    /// como piso liso le borraria el refugio para siempre. Se dejan como
    /// estan.</summary>
    private bool CarveColumn(Vector2Int cell, bool toHole)
    {
        if (floorMap == null) return false;

        bool changed = false;

        // El pasillo corre en horizontal, asi que su ancho se mide en Y.
        for (int dy = -(CorridorWidth / 2); dy <= CorridorWidth / 2; dy++)
        {
            Vector2Int at = new Vector2Int(cell.x, cell.y + dy);

            if (at.y < 0 || at.y >= Height || at.x < 0 || at.x >= Width) continue;

            // Fuera del pasillo no hay nada que hundir.
            if (lava.Contains(at) || shelters.Contains(at) || snow.Contains(at)) continue;

            if (toHole)
            {
                if (!holes.Add(at)) continue;

                floorMap.SetTile(new Vector3Int(at.x, at.y, 0), AbilityBookTileFactory.Hole());
                changed = true;
            }
            else
            {
                if (!holes.Remove(at)) continue;

                bool underWall = at.y + 1 < Height && IsSolidCell(at.x, at.y + 1);

                floorMap.SetTile(new Vector3Int(at.x, at.y, 0),
                    AbilityBookTileFactory.Floor(VariantFor(at.x, at.y), underWall));

                changed = true;
            }
        }

        return changed;
    }

    /// <summary>Si esa celda es pared. `solid` es local al armado, asi que lo
    /// que queda despues es el tilemap de paredes.</summary>
    private bool IsSolidCell(int x, int y)
    {
        return wallMap != null && wallMap.GetTile(new Vector3Int(x, y, 0)) != null;
    }

    private static Vector2 CellCenterWorld(Vector2Int cell)
    {
        return new Vector2(Origin.x + cell.x + 0.5f, Origin.y + cell.y + 0.5f);
    }

    private static Vector2Int ToCell(Vector2 world)
    {
        return new Vector2Int(
            Mathf.FloorToInt(world.x - Origin.x),
            Mathf.FloorToInt(world.y - Origin.y));
    }
}
