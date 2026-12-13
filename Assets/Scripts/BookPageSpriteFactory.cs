using UnityEngine;

/// <summary>
/// El papel y el cuero del libro de habilidades, dibujados por código como
/// todo el arte de este proyecto.
///
/// SON LAS ÚNICAS PIEZAS NUEVAS DE LA VENTANA. Todo lo demás —la tipografía,
/// los íconos de habilidad, el dorado de los títulos— ya existía y se reusa
/// (ver `AbilityBookWindow`). Un libro antiguo es lo único que el juego no
/// tenía dibujado en ninguna parte.
///
/// VAN COMO SPRITE DE 9 CORTES (`Sprite.Create` con `border`), y eso es lo que
/// permite que una misma textura chica sirva para una tapa de 760x440 sin
/// estirarse como un chicle: Unity repite el centro y deja las esquinas
/// intactas. Dibujarlas al tamaño final habría significado una textura por
/// cada tamaño de ventana que se nos ocurra mañana.
///
/// EL PERGAMINO TIENE GRANO, Y NO ES ADORNO. Un relleno plano se lee como un
/// panel de interfaz; el ruido suave es lo que lo vuelve papel. Es ruido
/// determinista (sale de una función de la posición, no de `Random`) para que
/// la hoja se vea igual en todas las partidas y no cambie al recargar.
/// </summary>
public static class BookPageSpriteFactory
{
    private static Sprite cover;
    private static Sprite page;
    private static Sprite looseSheet;
    private static Sprite spine;
    private static Sprite playFrame;
    private static Sprite closedBook;
    private static Sprite openBook;

    /// <summary>La tapa de cuero oscuro con su filo dorado.</summary>
    public static Sprite Cover => cover != null ? cover : (cover = BuildCover());

    /// <summary>Una hoja de pergamino, con la sombra del lomo a la
    /// izquierda.</summary>
    public static Sprite Page => page != null ? page : (page = BuildPage());

    /// <summary>Una hoja SUELTA, arrancada de un cuaderno viejo.
    ///
    /// ====================== EN QUE SE DIFERENCIA DE `Page` ======================
    ///
    /// `Page` es media hoja de un libro abierto: lleva la sombra del lomo
    /// pegada al borde izquierdo, que es lo que la hace ver curvada hacia
    /// adentro. Pegada en un panel suelto, esa sombra se lee como una franja
    /// oscura sin motivo — hay media hoja de un libro que no está.
    ///
    /// Esta no tiene lomo: tiene los cuatro cantos gastados por igual, que es
    /// como se ve una hoja que anduvo dando vueltas sola. Y es más caqui que
    /// el papel del libro —más verde, menos crema— porque es más vieja: el
    /// papel del libro está guardado, éste no.
    ///
    /// LAS RAYAS NO ESTAN ACA, y es a propósito. Un sprite de 9 cortes repite
    /// su centro para estirarse, así que unas rayas dibujadas en la textura
    /// saldrían a una distancia que depende de cuánto se estiró la hoja — y
    /// nunca coincidirían con los renglones del texto. Las pone quien sabe
    /// dónde cae cada renglón (ver `LevelObjectivesPanel`).</summary>
    public static Sprite LooseSheet =>
        looseSheet != null ? looseSheet : (looseSheet = BuildLooseSheet());

    /// <summary>El lomo: la banda de cuero del medio.</summary>
    public static Sprite Spine => spine != null ? spine : (spine = BuildSpine());

    /// <summary>El recuadro punteado del área de juego, mientras no haya
    /// minijuego adentro.</summary>
    public static Sprite PlayFrame => playFrame != null ? playFrame : (playFrame = BuildPlayFrame());

    /// <summary>El libro CERRADO, de frente, para usar como ícono.
    ///
    /// NO SE PUDO REUSAR NINGUNO. `Cover` es la tapa en 9 cortes: a 35 píxeles
    /// se ve un cuadrado marrón con un filo dorado, porque es una superficie
    /// para estirar detrás de la ventana, no un dibujo de un libro. Y los
    /// lomos de `BookshelfSpriteFactory.Books` son una fila de libros
    /// apretados en un estante, que a tamaño de ícono se lee como rayas.
    ///
    /// Así que se dibuja, pero CON EL MISMO CUERO Y EL MISMO ORO que la tapa
    /// —las tres constantes salen de `BuildCover`— para que el ícono y la
    /// ventana que abre se vean de la misma madera.</summary>
    public static Sprite ClosedBook => closedBook != null ? closedBook : (closedBook = BuildClosedBook());

    /// <summary>Libro abierto sobre el piso, usado mientras el Centro lo lee.</summary>
    public static Sprite OpenBook => openBook != null ? openBook : (openBook = BuildOpenBook());

    // ------------------------------------------------------------- la tapa

    private const int CoverSize = 48;

    private static Sprite BuildCover()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(CoverSize);

        Color leather = new Color(0.21f, 0.13f, 0.09f);
        Color leatherDark = new Color(0.13f, 0.08f, 0.06f);
        Color gilt = new Color(0.62f, 0.47f, 0.18f);

        for (int y = 0; y < CoverSize; y++)
        {
            for (int x = 0; x < CoverSize; x++)
            {
                int edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(CoverSize - 1 - x, CoverSize - 1 - y));

                Color color;

                if (edge == 0) color = leatherDark;
                else if (edge <= 2) color = leather;
                else if (edge == 3 || edge == 4) color = gilt;          // el filo dorado
                else color = Mix(leather, leatherDark, Grain(x, y) * 0.5f);

                tex.SetPixel(x, y, color);
            }
        }

        return Finish(tex, CoverSize, 8);
    }

    // ----------------------------------------------------------- la página

    private const int PageSize = 64;

    private static Sprite BuildPage()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(PageSize);

        Color parchment = new Color(0.90f, 0.84f, 0.70f);
        Color parchmentDark = new Color(0.80f, 0.72f, 0.57f);
        Color edge = new Color(0.66f, 0.57f, 0.42f);

        for (int y = 0; y < PageSize; y++)
        {
            for (int x = 0; x < PageSize; x++)
            {
                Color color = Mix(parchment, parchmentDark, Grain(x, y));

                // LA SOMBRA DEL LOMO, en el borde izquierdo. Es lo que hace
                // que la hoja se lea curvada hacia adentro del libro en vez de
                // plana. La página derecha usa este sprite tal cual y la
                // izquierda lo espeja (ver `AbilityBookWindow.BuildPage`), así
                // que una sola textura sirve para las dos.
                float gutter = 1f - Mathf.Clamp01(x / 10f);
                color = Mix(color, edge, gutter * 0.75f);

                int border = Mathf.Min(Mathf.Min(x, y), Mathf.Min(PageSize - 1 - x, PageSize - 1 - y));
                if (border == 0) color = edge;

                tex.SetPixel(x, y, color);
            }
        }

        return Finish(tex, PageSize, 14);
    }

    // --------------------------------------------------------- la hoja suelta

    private static Sprite BuildLooseSheet()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(PageSize);

        // El caqui: el mismo papel del libro, corrido hacia el verde y
        // bajado de brillo. Son el mismo material con otra edad, y eso es lo
        // que los deja verse como del mismo juego.
        Color khaki = new Color(0.82f, 0.76f, 0.56f);
        Color khakiDark = new Color(0.71f, 0.65f, 0.46f);
        Color edge = new Color(0.52f, 0.45f, 0.30f);
        Color stain = new Color(0.64f, 0.56f, 0.38f);

        for (int y = 0; y < PageSize; y++)
        {
            for (int x = 0; x < PageSize; x++)
            {
                Color color = Mix(khaki, khakiDark, Grain(x, y));

                // LAS MANCHAS DE LA EDAD. Una mancha grande y suave en cada
                // esquina, con el mismo ruido determinista del grano: sin
                // ellas el papel es parejo, y un papel parejo se lee como
                // cartulina nueva. Van por debajo del canto para que el borde
                // siga siendo lo más oscuro.
                float toCorner = Mathf.Min(
                    Mathf.Min(x, PageSize - 1 - x),
                    Mathf.Min(y, PageSize - 1 - y)) / (PageSize * 0.5f);
                color = Mix(color, stain, (1f - toCorner) * 0.45f);

                int border = Mathf.Min(Mathf.Min(x, y),
                    Mathf.Min(PageSize - 1 - x, PageSize - 1 - y));

                // DOS PIXELES DE CANTO Y NO UNO. Con uno, el borde de la hoja
                // se pierde contra cualquier fondo claro y el panel parece
                // flotar sin recorte. Con dos se lee el filo del papel.
                if (border == 0) color = edge;
                else if (border == 1) color = Mix(color, edge, 0.55f);

                tex.SetPixel(x, y, color);
            }
        }

        return Finish(tex, PageSize, 14);
    }

    // ------------------------------------------------------------- el lomo

    private static Sprite BuildSpine()
    {
        const int size = 16;
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(size);

        Color dark = new Color(0.10f, 0.06f, 0.05f);
        Color mid = new Color(0.18f, 0.11f, 0.08f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Más oscuro en el centro: es el pliegue.
                float toMiddle = 1f - Mathf.Abs(x - (size - 1) * 0.5f) / ((size - 1) * 0.5f);
                tex.SetPixel(x, y, Mix(mid, dark, toMiddle));
            }
        }

        return Finish(tex, size, 4);
    }

    // ------------------------------------------------- el marco de juego

    private static Sprite BuildPlayFrame()
    {
        const int size = 32;
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(size);

        Color ink = new Color(0.45f, 0.36f, 0.25f, 0.9f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int border = Mathf.Min(Mathf.Min(x, y), Mathf.Min(size - 1 - x, size - 1 - y));
                if (border > 1) continue;

                // Punteado: dos píxeles sí, dos no. Dice "acá va algo que
                // todavía no está" sin necesidad de escribirlo.
                if (((x + y) / 2) % 2 == 0) tex.SetPixel(x, y, ink);
            }
        }

        return Finish(tex, size, 6);
    }

    // ---------------------------------------------------------- auxiliares

    /// <summary>Ruido suave y DETERMINISTA: la misma posición da siempre el
    /// mismo valor, así que el papel no cambia entre partidas ni parpadea al
    /// recargar la escena.</summary>
    private static float Grain(int x, int y)
    {
        float n = Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f;
        return Mathf.Abs(n - Mathf.Floor(n));
    }

    private static Color Mix(Color a, Color b, float t)
    {
        return Color.Lerp(a, b, Mathf.Clamp01(t));
    }

    // ------------------------------------------------------ el libro cerrado

    private const int BookSize = 32;

    /// <summary>Un libro cerrado visto de frente, con el lomo a la izquierda.
    ///
    /// LAS TRES SEÑAS QUE LO VUELVEN UN LIBRO y no un rectángulo marrón, a 32
    /// píxeles de lado:
    ///
    /// - **El canto de hojas a la derecha.** Dos columnas de color hueso con
    ///   rayitas horizontales. Es la única parte que dice "esto está hecho de
    ///   papel", y por eso va del lado ancho y no en el borde de arriba, donde
    ///   a este tamaño se perdería.
    /// - **El lomo oscuro con dos nervios dorados.** Lo que separa un libro
    ///   cerrado de una caja: el canto cosido.
    /// - **El rombo dorado en la tapa.** Centro de atención y, sobre todo,
    ///   asimetría: sin él las dos mitades del ícono son iguales y el ojo no
    ///   sabe de qué lado se abre.
    ///
    /// Se dibuja a 32 como el yin-yang de la Sombra (ver
    /// `YinYangSpriteFactory`), que es el ícono al que va pegado en el HUD:
    /// mismo tamaño de textura, misma densidad de pixel.</summary>
    private static Sprite BuildClosedBook()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(BookSize);

        Color leather = new Color(0.21f, 0.13f, 0.09f);
        Color leatherDark = new Color(0.13f, 0.08f, 0.06f);
        Color gilt = new Color(0.62f, 0.47f, 0.18f);
        Color giltBright = new Color(0.82f, 0.66f, 0.28f);
        Color paper = new Color(0.90f, 0.85f, 0.72f);
        Color paperShade = new Color(0.72f, 0.66f, 0.54f);

        // El cuerpo del libro. Alto y angosto: un libro de pie, que es como se
        // dibuja un libro cuando hay que reconocerlo de un vistazo.
        const int left = 7;
        const int right = 24;
        const int bottom = 3;
        const int top = 28;

        const int spineRight = 10;      // hasta donde llega el lomo
        const int pagesLeft = 22;       // desde donde empieza el canto de hojas

        for (int y = bottom; y <= top; y++)
        {
            for (int x = left; x <= right; x++)
            {
                Color color;

                if (x <= spineRight)
                {
                    // ------------------------------------------------- lomo
                    color = leatherDark;

                    // Los dos nervios, arriba y abajo.
                    bool nervio = (y >= top - 6 && y <= top - 5) || (y >= bottom + 5 && y <= bottom + 6);
                    if (nervio) color = gilt;

                    // La bisagra: la raya que separa el lomo de la tapa.
                    if (x == spineRight) color = Mix(leatherDark, Color.black, 0.45f);
                }
                else if (x >= pagesLeft)
                {
                    // --------------------------------- el canto de las hojas
                    color = paper;

                    // Una rayita cada tres filas: las hojas sueltas.
                    if (y % 3 == 0) color = paperShade;

                    // La tapa sobresale del canto, arriba y abajo, como en
                    // cualquier libro de tapa dura.
                    if (y <= bottom + 1 || y >= top - 1) color = leather;
                }
                else
                {
                    // ------------------------------------------------- tapa
                    color = Mix(leather, leatherDark, Grain(x, y) * 0.5f);

                    // El filo dorado, un recuadro adentro de la tapa.
                    bool marcoX = x == spineRight + 2 || x == pagesLeft - 2;
                    bool marcoY = y == bottom + 2 || y == top - 2;

                    bool dentro = x >= spineRight + 2 && x <= pagesLeft - 2
                        && y >= bottom + 2 && y <= top - 2;

                    if (dentro && (marcoX || marcoY)) color = gilt;
                }

                tex.SetPixel(x, y, color);
            }
        }

        // El rombo del medio, encima de todo lo anterior.
        int cx = (spineRight + pagesLeft) / 2 + 1;
        int cy = (bottom + top) / 2;

        for (int dy = -3; dy <= 3; dy++)
        {
            int ancho = 3 - Mathf.Abs(dy);

            for (int dx = -ancho; dx <= ancho; dx++)
            {
                Color color = (dx == 0 && dy == 0) ? giltBright : gilt;
                ProceduralSpriteUtils.SetPixelSafe(tex, BookSize, cx + dx, cy + dy, color);
            }
        }

        ProceduralSpriteUtils.ApplyOutline(tex, BookSize, new Color(0f, 0f, 0f, 1f));

        // Sin borde de 9 cortes: este no se estira, se muestra a tamaño de
        // ícono y nada más.
        return Finish(tex, BookSize, 0);
    }

    private static Sprite BuildOpenBook()
    {
        const int width = 48;
        const int height = 30;
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(width);
        Color outline = new Color(0.10f, 0.06f, 0.04f);
        Color leather = new Color(0.24f, 0.14f, 0.09f);
        Color paper = new Color(0.91f, 0.84f, 0.68f);
        Color shade = new Color(0.74f, 0.65f, 0.49f);

        for (int y = 3; y < height - 3; y++)
        {
            for (int x = 3; x < width - 3; x++)
            {
                bool edge = y == 3 || y == height - 4 || x == 3 || x == width - 4;
                bool spine = x == width / 2 || x == width / 2 - 1;
                Color color = edge ? leather : spine ? outline : paper;
                if (!edge && !spine && ((x + y * 2) % 9 == 0)) color = shade;
                tex.SetPixel(x, y, color);
            }
        }

        // Dos hojas separadas por el lomo, con líneas cortas que dan lectura
        // de páginas sin perder el tamaño pixel del libro cerrado.
        for (int y = 7; y < height - 7; y += 4)
        {
            for (int x = 7; x < width / 2 - 3; x++) tex.SetPixel(x, y, shade);
            for (int x = width / 2 + 3; x < width - 7; x++) tex.SetPixel(x, y, shade);
        }

        ProceduralSpriteUtils.ApplyOutline(tex, width, height, outline);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height),
            new Vector2(0.5f, 0.5f), width, 0, SpriteMeshType.FullRect);
    }

    private static Sprite Finish(Texture2D tex, int size, int border)
    {
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size,
            0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
    }
}
