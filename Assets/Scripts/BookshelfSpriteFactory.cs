using UnityEngine;

/// <summary>
/// El librero: un mueble de madera lleno de libros, con tres huecos vacíos
/// esperando los tomos de los minijuegos.
///
/// ====================== TRES MATERIALES, Y POR QUÉ ESTE ======================
///
/// El mueble ya pasó por tres dibujos, y la historia importa porque cada
/// cambio arregló algo distinto:
///
/// 1. CUERO Y ORO, con remaches, cresta arqueada y un emblema de libro en el
///    remate. Un relicario medieval muy trabajado: se veía bien y se veía de
///    otro juego.
/// 2. PIEDRA, igual que las paredes. Resolvió lo de arriba — se quitó el
///    degradado de veinte pasos, el oro y los remaches — pero resolvió de
///    más: el mueble terminó siendo del mismo color que el muro de atrás, y
///    un librero que se confunde con la pared no invita a acercarse.
/// 3. MADERA, que es este. Se pidió con captura: madera con BORDES NEGROS.
///
/// Lo que se conservó de la etapa de piedra es la disciplina, no el material:
/// tres o cuatro tonos planos, bordes duros, cero degradados. Madera no
/// significa volver al relicario, y el simulador lo vigila — la lista de
/// nombres muertos (`Gold`, `Rivet`, `BuildCrest`) sigue puesta en
/// `sim_librero.py`.
///
/// SIGUE LEYÉNDOSE COMO ALGO QUE NO SE ROMPE: el librero es la puerta a los
/// desafíos que enseñan habilidades (ver `AbilityBookWindow`) y no puede
/// parecer una caja de loot más. Lo que lo distingue ahora no es el material
/// sino que está LLENO — las cajas del calabozo están vacías por dentro.
///
/// ====================== LOS HUECOS SON EL MENSAJE ======================
///
/// El mueble estaba vacío salvo los tres nichos, y por eso los nichos no se
/// leían como huecos: en un estante donde no hay nada, no hay espacios
/// libres, hay aire. Tres rectángulos flotando parecían tres cuadros
/// colgados.
///
/// Con los dos estantes de abajo llenos de libros y un cofre, y el de arriba
/// con su maceta, los tres nichos pasan a ser LO ÚNICO QUE FALTA. Eso explica
/// el mueble sin una palabra: lo que el jugador gana en los minijuegos es lo
/// que lo completa.
///
/// Y el de arriba va casi pelado a propósito: con los tres estantes llenos el
/// ojo no sabe dónde posarse, y el mueble se vuelve una textura repetida tres
/// veces en vez de tener un arriba y un abajo.
///
/// ====================== MUEBLE Y CONTENIDO SEPARADOS ======================
///
/// El mueble (con su decorado horneado), los nichos vacíos y las carátulas
/// entregadas son capas aparte. La estructura queda quieta; los nichos
/// conservan el latido del aura (ver `BookshelfAura`) y cada libro aprendido
/// mantiene su portada propia.
///
/// MIDE 1.25 x 1.5 CASILLAS. El sprite es de 40x48 píxeles a 32 por unidad.
/// Era de 40x35, o sea 1.25 x 1.09: más ancho que alto, que para una
/// estantería es la proporción equivocada. Creció SOLO a lo alto, y eso es
/// deliberado: el ancho es el que decide si el jugador puede pasar al lado, y
/// no se tocó para no mover nada de la colisión ni del espacio libre que ya
/// estaban probados.
///
/// PARA MIRARLO SIN UNIR UNITY: `Tools/render_librero.py` lo redibuja leyendo
/// las medidas, las tablas y los colores de este archivo, y lo saca en PNG al
/// tamaño real y a escala 8.
///
/// NO SE DIBUJA UNA VERSIÓN ROTA, y la ausencia es deliberada: el librero es
/// indestructible (ver `Bookshelf`). Un sprite roto guardado "por las dudas"
/// es una invitación a que alguien vuelva a conectarlo.
/// </summary>
public static class BookshelfSpriteFactory
{
    private const int W = 40;
    private const int H = 48;

    /// <summary>32 píxeles por unidad, los mismos que el resto del arte del
    /// juego: el píxel del librero mide igual que el del piso.</summary>
    private const float PixelsPerUnit = 32f;

    // ------------------------------------------------------------- la madera

    /// <summary>El contorno. NEGRO, no un gris oscuro teniido: es lo que se
    /// pidio con la captura y es como esta dibujado el resto del mobiliario.</summary>
    private static readonly Color Outline = new Color(0.04f, 0.03f, 0.04f);

    /// <summary>La tabla del fondo, en sombra.
    ///
    /// Era un azul casi negro, heredado de cuando el mueble era de piedra. En
    /// madera eso no se leia como el fondo del estante: se leia como un
    /// AGUJERO, y el estante de arriba —que va casi vacio— parecia un hueco
    /// en la pared. Madera oscura y el problema se va solo.</summary>
    private static readonly Color Hollow = new Color(0.16f, 0.10f, 0.07f);

    private static readonly Color WoodDark = new Color(0.27f, 0.17f, 0.10f);
    private static readonly Color Wood = new Color(0.40f, 0.26f, 0.15f);
    private static readonly Color WoodLight = new Color(0.54f, 0.37f, 0.22f);

    /// <summary>La base, más oscura: es lo que apoya el mueble en el suelo en
    /// vez de dejarlo flotando.</summary>
    private static readonly Color Plinth = new Color(0.18f, 0.11f, 0.07f);

    private static readonly Color Board = new Color(0.33f, 0.21f, 0.12f);
    private static readonly Color BoardLight = new Color(0.60f, 0.42f, 0.25f);

    // -------------------------------------------------------------- la magia

    private static readonly Color Rune = new Color(0.38f, 0.78f, 0.82f);

    /// <summary>El mismo turquesa apagado. Los tres lados en sombra del nicho
    /// lo usan para que el borde se lea sin convertirse en un cartel.</summary>
    private static readonly Color RuneDim = new Color(0.22f, 0.46f, 0.50f);

    /// <summary>El fondo del nicho: LA MISMA madera del fondo del mueble.
    ///
    /// Era casi negro, para que el turquesa saltara. Con los estantes llenos
    /// eso dejo de funcionar: tres rectangulos negros en un mueble de madera
    /// se leian como tres agujeros, o como pantallas. Y el hueco no tiene que
    /// parecer otra cosa — tiene que parecer EXACTAMENTE lo que es, un lugar
    /// vacio del estante, igual que el pedazo libre de arriba.
    ///
    /// Lo que dice "aca va algo" es el marco turquesa, no el fondo.</summary>
    private static readonly Color Niche = Hollow;

    private static Sprite frame;
    private static Sprite backPanel;
    private static Sprite sidePanel;
    private static Sprite books;

    /// <summary>El mueble entero con su decorado horneado (vista de frente: la
    /// espalda del mueble contra una pared de ARRIBA).</summary>
    public static Sprite Frame => frame != null ? frame : (frame = BuildFrame());

    /// <summary>La espalda del mueble, para cuando la pared esta ABAJO.
    ///
    /// ====================== POR QUE HAY UNA ESPALDA ======================
    ///
    /// El generador apoya el librero contra cualquier pared que encuentre
    /// (ver `TryFindBookshelfExitCell`), pero el dibujo era siempre el frente
    /// — que solo tiene sentido con la pared ARRIBA. Con la pared abajo, el
    /// frente dibujado encima del muro se leia como un mueble parado SOBRE la
    /// pared, que es el defecto reportado con captura.
    ///
    /// La espalda es madera lisa: un mueble visto por detras no ensenia sus
    /// nichos. Los libros entregados tampoco se dibujan en esta vista (ver
    /// `Bookshelf.SetFacing`).</summary>
    public static Sprite BackPanel => backPanel != null ? backPanel : (backPanel = BuildBackPanel());

    /// <summary>El canto del mueble, para pared a la IZQUIERDA o DERECHA. Es
    /// un solo dibujo: `Bookshelf` lo espeja con `flipX` para el otro lado.</summary>
    public static Sprite SidePanel => sidePanel != null ? sidePanel : (sidePanel = BuildSidePanel());

    /// <summary>Los tres nichos vacíos, sobre fondo transparente, para
    /// dibujar encima del mueble.</summary>
    public static Sprite Books => books != null ? books : (books = BuildBooks());

    // ---------------------------------------------------------- las medidas

    private const int FrameSide = 4;

    /// <summary>El plinto: la franja oscura de abajo.</summary>
    private const int FrameBottom = 7;

    /// <summary>La cornisa. Era una CRESTA arqueada con un emblema encima;
    /// ahora es un remate recto con una línea de acento. Ese cambio es la
    /// mitad del rediseño: lo que daba el aire medieval era el remate.</summary>
    private const int CrestHeight = 6;

    private static int InteriorBottom => FrameBottom;
    private static int InteriorTop => H - CrestHeight;

    /// <summary>Los dos entrepaños, de abajo hacia arriba. Están repartidos
    /// para que los tres nichos queden del mismo alto: con el mueble más alto
    /// hay sitio para que los tres respiren igual, que antes no lo había.</summary>
    private static readonly int[] BoardY = { 18, 30 };
    private const int BoardThickness = 2;

    /// <summary>El ancho del nicho. Es par A PROPÓSITO: el pivote del sprite
    /// cae en el borde entre las columnas W/2-1 y W/2, así que solo un ancho
    /// par queda centrado de verdad sobre el punto donde después aterriza la
    /// carátula (ver `BookSlotLocalPosition`).</summary>
    private const int SlotWidth = 10;

    // ============================================================== el mueble

    private static Sprite BuildFrame()
    {
        Color[] px = new Color[W * H];

        // ====================== PIEDRA PLANA, SIN DEGRADADO ======================
        //
        // El cuerpo era un degradado cálido de cuero, de oscuro abajo a claro
        // arriba. Un degradado suave en un sprite de 40 píxeles se come la
        // legibilidad del pixel art: lo que define la forma son los bordes
        // duros entre tres o cuatro tonos, no una rampa de veinte.
        //
        // Tres tonos planos y listo: la cara, el filo de luz y el filo de
        // sombra. Es como está dibujado el tileset del calabozo.
        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++) px[y * W + x] = Wood;
        }

        // EL PLINTO, la franja oscura de abajo. Es lo que apoya el mueble en
        // el suelo: sin él, un rectángulo recto flota.
        for (int y = 0; y < FrameBottom; y++)
        {
            for (int x = 0; x < W; x++) px[y * W + x] = Plinth;
        }

        for (int x = 0; x < W; x++) Put(px, x, FrameBottom, WoodDark);

        // La luz pega desde arriba y desde la izquierda. Una fila y una
        // columna: lo justo para que el bloque tenga espesor. La fila de más
        // arriba y la columna de más a la izquierda no se pintan porque las
        // tapa el contorno.
        for (int x = 0; x < W; x++) Put(px, x, H - 2, WoodLight);

        for (int y = 0; y < H; y++)
        {
            Put(px, 1, y, WoodLight);
            Put(px, W - 2, y, WoodDark);
        }

        // El hueco oscuro de adentro, que arranca una fila arriba del plinto
        // para no comerse la junta.
        for (int y = InteriorBottom + 1; y < InteriorTop; y++)
        {
            for (int x = FrameSide; x < W - FrameSide; x++) px[y * W + x] = Hollow;
        }

        // Los entrepaños: la tabla y un filo claro arriba, que hace que
        // cada libro parezca APOYADO sobre algo. Antes el filo era dorado;
        // ahora es la misma madera iluminada, y eso solo es lo que lo saca del
        // registro de relicario.
        for (int b = 0; b < BoardY.Length; b++)
        {
            for (int t = 0; t < BoardThickness; t++)
            {
                int y = BoardY[b] + t;
                Color color = t == BoardThickness - 1 ? BoardLight : Board;

                for (int x = FrameSide; x < W - FrameSide; x++) Put(px, x, y, color);
            }
        }

        // ====================== UNA SOLA LÍNEA DE ACENTO ======================
        //
        // La runa, en la cornisa, de lado a lado. Es lo único de color del
        // mueble entero y por eso funciona: dice "esto es mágico" sin
        // competir con los nichos, que son lo que el jugador tiene que mirar.
        //
        // Probé además una fila de puntos bajo cada entrepaño y una versión
        // punteada de esta misma línea: las dos se leían como una dentadura.
        // Minimalista es MENOS marcas, no marcas más chicas.
        for (int x = FrameSide; x < W - FrameSide; x++) Put(px, x, H - 4, Rune);

        // Y lo que hay en los estantes, antes del contorno.
        DrawDecor(px);

        // El contorno, al final, para que nada lo pise.
        for (int x = 0; x < W; x++)
        {
            Put(px, x, 0, Outline);
            Put(px, x, H - 1, Outline);
        }

        for (int y = 0; y < H; y++)
        {
            Put(px, 0, y, Outline);
            Put(px, W - 1, y, Outline);
        }

        return ToSprite(px);
    }

    /// <summary>La espalda: el mismo bloque de madera del frente, sin hueco y
    /// sin nichos. Dos costuras horizontales marcan por fuera donde estan los
    /// entrepanios — es lo que hace que frente y espalda se lean como EL MISMO
    /// mueble girado y no como dos objetos distintos.</summary>
    private static Sprite BuildBackPanel()
    {
        Color[] px = new Color[W * H];

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++) px[y * W + x] = Wood;
        }

        for (int y = 0; y < FrameBottom; y++)
        {
            for (int x = 0; x < W; x++) px[y * W + x] = Plinth;
        }

        for (int x = 0; x < W; x++) Put(px, x, FrameBottom, WoodDark);
        for (int x = 0; x < W; x++) Put(px, x, H - 2, WoodLight);

        for (int y = 0; y < H; y++)
        {
            Put(px, 1, y, WoodLight);
            Put(px, W - 2, y, WoodDark);
        }

        // Las costuras de los entrepanios, vistas por detras.
        for (int b = 0; b < BoardY.Length; b++)
        {
            for (int x = 2; x < W - 2; x++)
            {
                Put(px, x, BoardY[b] + BoardThickness - 1, WoodDark);
            }
        }

        // La misma linea de acento de la cornisa: es la firma del mueble y se
        // ve desde cualquier lado.
        for (int x = FrameSide; x < W - FrameSide; x++) Put(px, x, H - 4, Rune);

        OutlineEdges(px, W, H);

        return ToSprite(px, W, H);
    }

    /// <summary>El ancho del canto. Un librero es hondo como media casilla:
    /// visto de lado tiene que ser angosto, o pareceria otra cosa.</summary>
    private const int SideW = 18;

    private static Sprite BuildSidePanel()
    {
        Color[] px = new Color[SideW * H];

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < SideW; x++) px[y * SideW + x] = Wood;
        }

        for (int y = 0; y < FrameBottom; y++)
        {
            for (int x = 0; x < SideW; x++) px[y * SideW + x] = Plinth;
        }

        for (int x = 0; x < SideW; x++) PutAt(px, SideW, x, FrameBottom, WoodDark);
        for (int x = 0; x < SideW; x++) PutAt(px, SideW, x, H - 2, WoodLight);

        for (int y = 0; y < H; y++)
        {
            PutAt(px, SideW, 1, y, WoodLight);
            PutAt(px, SideW, SideW - 2, y, WoodDark);
        }

        // Las costuras de los entrepanios tambien asoman por el canto.
        for (int b = 0; b < BoardY.Length; b++)
        {
            for (int x = 2; x < SideW - 2; x++)
            {
                PutAt(px, SideW, x, BoardY[b] + BoardThickness - 1, WoodDark);
            }
        }

        for (int x = 2; x < SideW - 2; x++) PutAt(px, SideW, x, H - 4, Rune);

        OutlineEdges(px, SideW, H);

        return ToSprite(px, SideW, H);
    }

    private static void OutlineEdges(Color[] px, int width, int height)
    {
        for (int x = 0; x < width; x++)
        {
            PutAt(px, width, x, 0, Outline);
            PutAt(px, width, x, height - 1, Outline);
        }

        for (int y = 0; y < height; y++)
        {
            PutAt(px, width, 0, y, Outline);
            PutAt(px, width, width - 1, y, Outline);
        }
    }

    // ====================== LO QUE HAY EN LOS ESTANTES ======================
    //
    // El mueble estaba VACIO salvo los tres nichos, y por eso los nichos no
    // se leian como huecos: un estante donde no hay nada no tiene espacios
    // libres, tiene aire. Tres rectangulos flotando en un mueble vacio
    // parecian tres cuadros colgados.
    //
    // Con los estantes llenos, los tres nichos pasan a ser lo unico que
    // falta — y eso los explica sin una palabra: lo que el jugador gana en
    // los minijuegos es lo que completa el mueble.
    //
    // ====================== Y EL DE ARRIBA NO LLEVA LIBROS ======================
    //
    // A proposito, y es la mitad del dibujo: con los tres estantes llenos el
    // ojo no sabe donde posarse. El de arriba va casi pelado — solo la maceta
    // — y eso hace que el mueble tenga un arriba y un abajo en vez de ser una
    // textura repetida tres veces.
    //
    // ====================== LAS FORMAS SON TABLAS ======================
    //
    // Como las filas del escarabajo (`RiftScarabSpriteFactory`): el dibujo
    // esta en los datos y el codigo solo los recorre. Mover un libro un pixel
    // es cambiar un numero, y de un vistazo se ve que ninguno pisa el nicho.

    /// <summary>Los lomos. Apagados a proposito: el turquesa de los nichos
    /// tiene que seguir siendo lo mas llamativo del mueble, asi que los
    /// libros de adorno son tierras y verdes sucios.</summary>
    private static readonly Color[] Spines =
    {
        new Color(0.56f, 0.21f, 0.19f),   // rojo ladrillo
        new Color(0.26f, 0.40f, 0.30f),   // verde musgo
        new Color(0.30f, 0.34f, 0.52f),   // azul tinta
        new Color(0.62f, 0.49f, 0.24f),   // ocre
        new Color(0.42f, 0.27f, 0.42f),   // violeta polvo
        new Color(0.34f, 0.44f, 0.47f),   // gris verdoso
    };

    /// <summary>El canto de papel, arriba de cada lomo. Un pixel claro es lo
    /// que convierte una barra de color en un libro cerrado.</summary>
    private static readonly Color Pages = new Color(0.82f, 0.76f, 0.62f);

    private static readonly Color ChestBody = new Color(0.45f, 0.29f, 0.16f);
    private static readonly Color ChestLid = new Color(0.56f, 0.37f, 0.20f);
    private static readonly Color ChestIron = new Color(0.24f, 0.22f, 0.24f);

    private static readonly Color PotClay = new Color(0.60f, 0.33f, 0.22f);
    private static readonly Color PotDark = new Color(0.44f, 0.23f, 0.15f);
    private static readonly Color LeafDark = new Color(0.20f, 0.38f, 0.24f);
    private static readonly Color Leaf = new Color(0.33f, 0.56f, 0.31f);

    /// <summary>Un libro de adorno: en que columna arranca, cuantas columnas
    /// ocupa, cuanto se levanta del estante, de que color, y si esta derecho,
    /// recostado o acostado.</summary>
    private struct Tome
    {
        public int X;
        public int Width;
        public int Height;
        public int Color;
        public Lean Lean;

        public Tome(int x, int width, int height, int color, Lean lean)
        {
            X = x;
            Width = width;
            Height = height;
            Color = color;
            Lean = lean;
        }
    }

    /// <summary>Las tres formas. `Tilted` le come una esquina al lomo, que a
    /// esta escala es todo lo que hace falta para que se lea inclinado;
    /// `Flat` son volumenes acostados uno encima del otro.</summary>
    private enum Lean
    {
        Upright,
        Tilted,
        Flat,
    }

    /// <summary>El estante de abajo: el cofre a la izquierda y libros a la
    /// derecha, con el nicho en el medio.</summary>
    private static readonly Tome[] BottomShelf =
    {
        new Tome(25, 4, 10, 0, Lean.Upright),
        new Tome(29, 3, 6, 3, Lean.Flat),
        new Tome(32, 2, 9, 2, Lean.Upright),
        new Tome(34, 2, 10, 4, Lean.Tilted),
    };

    /// <summary>El del medio, lleno de los dos lados: es el que da la
    /// sensacion de biblioteca usada.</summary>
    private static readonly Tome[] MiddleShelf =
    {
        new Tome(4, 3, 9, 1, Lean.Upright),
        new Tome(7, 2, 8, 5, Lean.Upright),
        new Tome(9, 3, 9, 0, Lean.Tilted),
        new Tome(12, 3, 6, 3, Lean.Flat),

        new Tome(25, 3, 9, 2, Lean.Upright),
        new Tome(28, 2, 6, 4, Lean.Upright),
        new Tome(30, 3, 9, 5, Lean.Upright),
        new Tome(33, 3, 8, 1, Lean.Tilted),
    };

    private static void DrawDecor(Color[] px)
    {
        int[] rowBottom = RowBottoms();

        DrawShelf(px, BottomShelf, rowBottom[0] + 1);
        DrawShelf(px, MiddleShelf, rowBottom[1] + 1);

        // Arriba, nada de libros: solo la maceta.
        DrawPlant(px, rowBottom[2] + 1);

        DrawChest(px, 4, rowBottom[0] + 1);
    }

    private static void DrawShelf(Color[] px, Tome[] shelf, int floorY)
    {
        for (int i = 0; i < shelf.Length; i++)
        {
            Tome tome = shelf[i];

            if (tome.Lean == Lean.Flat)
            {
                DrawFlatStack(px, tome, floorY);
                continue;
            }

            Color spine = Spines[tome.Color % Spines.Length];

            // ====================== EL RECOSTADO SE TIENE QUE NOTAR ======================
            //
            // El primer intento le comia UN pixel a la esquina de arriba. En
            // el render a tamanio real no se veia nada: los cuatro libros del
            // estante parecian el mismo libro repetido.
            //
            // Ahora el lomo entero sube un pixel por columna. El de la
            // izquierda apoya en la tabla y los otros quedan en el aire, que
            // es exactamente como se ve un libro apoyado contra el de al
            // lado — y el hueco debajo es lo que lo cuenta.
            int rise = tome.Lean == Lean.Tilted ? 1 : 0;

            for (int column = 0; column < tome.Width; column++)
            {
                int x = tome.X + column;
                int bottom = floorY + column * rise;
                int top = bottom + tome.Height - 1 - (tome.Width - 1) * rise;

                for (int y = bottom; y <= top; y++)
                {
                    // La columna de la derecha, un tono mas oscura: es la
                    // junta con el libro de al lado. Sin ella, cuatro libros
                    // pegados son una sola mancha de colores.
                    bool seam = column == tome.Width - 1;
                    Put(px, x, y, seam ? spine * 0.62f : spine);
                }

                // El canto de papel arriba.
                if (column < tome.Width - 1) Put(px, x, top, Pages);
            }
        }
    }

    /// <summary>Los acostados: volumenes planos apilados. Dos pixeles de alto
    /// cada uno, con el de arriba mas claro — un tomo visto de canto es casi
    /// todo papel.</summary>
    private static void DrawFlatStack(Color[] px, Tome tome, int floorY)
    {
        int layers = Mathf.Max(1, tome.Height / 2);

        for (int layer = 0; layer < layers; layer++)
        {
            Color spine = Spines[(tome.Color + layer) % Spines.Length];
            int y = floorY + layer * 2;

            for (int x = tome.X; x < tome.X + tome.Width; x++)
            {
                Put(px, x, y, spine);
                Put(px, x, y + 1, Pages);
            }

            // El canto delantero, oscuro, para que las capas se separen.
            Put(px, tome.X + tome.Width - 1, y, spine * 0.6f);
            Put(px, tome.X + tome.Width - 1, y + 1, spine * 0.6f);
        }
    }

    /// <summary>El cofre de adorno del estante de abajo. Es DECORADO y nada
    /// mas: no se abre, no suelta nada y no tiene colision propia. Esta
    /// porque un estante con un cofre encajado entre los libros cuenta que
    /// alguien guardo cosas ahi, que es lo que hace que el mueble parezca de
    /// alguien.</summary>
    private static void DrawChest(Color[] px, int x0, int floorY)
    {
        const int ChestW = 10;
        const int BodyH = 4;
        const int LidH = 3;

        for (int y = floorY; y < floorY + BodyH; y++)
        {
            for (int x = x0; x < x0 + ChestW; x++) Put(px, x, y, ChestBody);
        }

        for (int y = floorY + BodyH; y < floorY + BodyH + LidH; y++)
        {
            for (int x = x0; x < x0 + ChestW; x++) Put(px, x, y, ChestLid);
        }

        // La tapa se redondea comiendole las dos esquinas de arriba.
        Put(px, x0, floorY + BodyH + LidH - 1, Wood);
        Put(px, x0 + ChestW - 1, floorY + BodyH + LidH - 1, Wood);

        // Los herrajes: los dos flejes verticales y el cerrojo al centro.
        for (int y = floorY; y < floorY + BodyH + LidH - 1; y++)
        {
            Put(px, x0 + 2, y, ChestIron);
            Put(px, x0 + ChestW - 3, y, ChestIron);
        }

        Put(px, x0 + ChestW / 2 - 1, floorY + BodyH, ChestIron);
        Put(px, x0 + ChestW / 2, floorY + BodyH, ChestIron);

        // Y la juntura entre tapa y cuerpo, que es lo que lo vuelve un cofre
        // y no una caja.
        for (int x = x0; x < x0 + ChestW; x++) Put(px, x, floorY + BodyH - 1, ChestIron);
    }

    /// <summary>La maceta del estante de arriba: lo unico que hay ahi.</summary>
    private static void DrawPlant(Color[] px, int floorY)
    {
        const int PotX = 28;
        const int PotW = 7;
        const int PotH = 4;

        for (int y = floorY; y < floorY + PotH; y++)
        {
            // La maceta se angosta hacia abajo, que es lo que la hace maceta
            // y no un cubo.
            int inset = y == floorY ? 1 : 0;

            for (int x = PotX + inset; x < PotX + PotW - inset; x++)
                Put(px, x, y, y >= floorY + PotH - 1 ? PotClay : PotDark);
        }

        // El reborde, un pixel mas ancho a cada lado.
        for (int x = PotX - 1; x < PotX + PotW + 1; x++)
            Put(px, x, floorY + PotH - 1, PotClay);

        // Las hojas: un matorral con dos brotes asomando, que es lo que le da
        // silueta. Una masa verde maciza se lee como una esponja.
        int leafBase = floorY + PotH;

        int[] spread = { 2, 3, 3, 2, 1 };
        for (int row = 0; row < spread.Length; row++)
        {
            int y = leafBase + row;
            int half = spread[row];
            int center = PotX + PotW / 2;

            for (int x = center - half; x <= center + half; x++)
                Put(px, x, y, row >= spread.Length - 2 ? Leaf : LeafDark);
        }

        Put(px, PotX + 1, leafBase + 1, Leaf);
        Put(px, PotX + PotW - 2, leafBase + 2, Leaf);
    }

    // ============================================================= los nichos

    /// <summary>Las tres ranuras vacías.
    ///
    /// SON NICHOS, NO MARCOS. Cada una es un rectángulo del tamaño de una
    /// carátula con el borde turquesa: el filo de arriba encendido y los otros
    /// tres apagados, como si la luz entrara desde el entrepaño de encima. Eso
    /// las hace leerse como huecos del estante y no como cuadros colgados.
    ///
    /// SE DIBUJAN AUNQUE ESTÉN VACÍAS, y esa es toda su función: tres huecos
    /// visiblemente vacíos son una promesa de tres libros. Cuando el Centro
    /// entrega uno, la carátula aterriza encima y deja apenas el filo turquesa
    /// asomando alrededor.</summary>
    /// <summary>El piso de cada estante y su techo, de abajo hacia arriba.
    ///
    /// Esta cuenta estaba escrita CUATRO veces —los nichos vacios, el centro
    /// de cada nicho, el alto libre y el decorado—, o sea cuatro lugares
    /// donde podia quedar vieja. Ahora sale de un solo lado.</summary>
    private static int[] RowBottoms()
    {
        return new[] { InteriorBottom, BoardY[0] + BoardThickness, BoardY[1] + BoardThickness };
    }

    private static int[] RowTops()
    {
        return new[] { BoardY[0], BoardY[1], InteriorTop };
    }

    private static Sprite BuildBooks()
    {
        Color[] px = new Color[W * H];
        for (int i = 0; i < px.Length; i++) px[i] = Color.clear;

        int[] rowBottom = RowBottoms();
        int[] rowTop = RowTops();

        int left = W / 2 - SlotWidth / 2;
        int right = left + SlotWidth - 1;

        for (int row = 0; row < rowBottom.Length; row++)
        {
            int bottom = rowBottom[row] + 1;
            int top = rowTop[row] - 1;

            for (int y = bottom; y <= top; y++)
            {
                for (int x = left; x <= right; x++) Put(px, x, y, Niche);
            }

            for (int x = left; x <= right; x++)
            {
                Put(px, x, bottom, RuneDim);
                Put(px, x, top, Rune);
            }

            for (int y = bottom; y <= top; y++)
            {
                Put(px, left, y, RuneDim);
                Put(px, right, y, RuneDim);
            }
        }

        return ToSprite(px);
    }

    /// <summary>Centro local del nicho fijo de cada uno de los tres
    /// minijuegos. El índice 0 queda abajo, 1 al centro y 2 arriba.</summary>
    public static Vector3 BookSlotLocalPosition(int gameIndex)
    {
        int index = Mathf.Clamp(gameIndex, 0, 2);
        int[] rowBottom = RowBottoms();
        int[] rowTop = RowTops();
        float pixelY = (rowBottom[index] + rowTop[index]) * 0.5f;
        return new Vector3(0f, (pixelY - H * 0.5f) / PixelsPerUnit, -0.02f);
    }

    /// <summary>Alto libre de un nicho, en unidades de mundo. Lo usa
    /// `Bookshelf` para escalar la carátula entregada: así el libro crece con
    /// el mueble en vez de quedarse con un número suelto que nadie vuelve a
    /// mirar cuando el dibujo cambia de tamaño.</summary>
    public static float SlotHeightWorld
    {
        get
        {
            // El nicho más chico manda: si la carátula entra en ese, entra en
            // los tres.
            int shortest = int.MaxValue;
            int[] rowBottom = RowBottoms();
            int[] rowTop = RowTops();

            for (int i = 0; i < rowBottom.Length; i++)
            {
                int height = (rowTop[i] - 1) - (rowBottom[i] + 1) + 1;
                if (height < shortest) shortest = height;
            }

            return shortest / PixelsPerUnit;
        }
    }

    // ============================================================= utilería

    private static void Put(Color[] px, int x, int y, Color color)
    {
        PutAt(px, W, x, y, color);
    }

    private static void PutAt(Color[] px, int width, int x, int y, Color color)
    {
        if (x < 0 || y < 0 || x >= width) return;
        if (y * width + x >= px.Length) return;

        px[y * width + x] = color;
    }

    private static Sprite ToSprite(Color[] px)
    {
        return ToSprite(px, W, H);
    }

    private static Sprite ToSprite(Color[] px, int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

        tex.SetPixels(px);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, width, height),
            new Vector2(0.5f, 0.5f), PixelsPerUnit);
    }
}
