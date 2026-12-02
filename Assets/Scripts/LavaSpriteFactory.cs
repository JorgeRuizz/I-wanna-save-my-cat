using UnityEngine;

/// <summary>
/// El dibujo de la lava del fondo de los pozos (ver `LavaPit`).
///
/// ES A PROPÓSITO POBRE EN DETALLE. La primera versión generaba la lava con
/// ruido Perlin sobre un atlas continuo: quedaba una superficie rica, con
/// degradados y vetas serpenteando, y se veía MAL — porque no se parecía en
/// nada al resto del juego. El tileset del calabozo son cuadrados planos de
/// dos o tres tonos con alguna manchita suelta, y los sprites generados por
/// código siguen esa misma regla. Una textura con cien tonos metida entre
/// ellos no se lee como "más linda": se lee como de otro juego.
///
/// Así que acá no hay ruido, ni degradados, ni continuidad entre celdas: hay
/// un fondo rojo oscuro plano y un puñado de manchitas de uno o dos píxeles
/// puestas a dedo. El modelo es el parche de nieve de las tormentas
/// (`StormSpriteFactory.PatchStates`), que es justamente el que quedó bien.
///
/// TRES CAPAS, cada una muy simple, porque el movimiento tiene que salir de
/// combinarlas y no de que cada una sea complicada:
///
/// 1. `Surface` — el fondo plano con sus manchitas. Hay varias variantes y
///    cada celda se queda con UNA, fija. No se anima: es roca, y una roca que
///    hierve entera se ve como estática de televisor.
/// 2. `Glow` — tres o cuatro píxeles incandescentes sueltos sobre fondo
///    transparente. Esta sí cambia de cuadro, y cada celda lleva su propio
///    ritmo: es todo el "está hirviendo".
/// 3. Las burbujas que aparecen y revientan, que las pone `LavaPit` aparte.
///
/// Las variantes se arman con un `System.Random` de semilla fija y NO con el
/// `Random` de Unity. Dos motivos: salen siempre iguales (así la lava no
/// cambia de dibujo entre partidas) y, sobre todo, no le tocan la secuencia
/// global de Unity — que es la que el generador de niveles está usando para
/// decidir el mapa en ese mismo momento.
/// </summary>
public static class LavaSpriteFactory
{
    private const int Size = 16;

    /// <summary>Cuántos fondos distintos hay. Cada celda del pozo elige uno al
    /// azar, y con cuatro ya no se nota la repetición a simple vista.</summary>
    public const int SurfaceVariants = 4;

    /// <summary>Cuadros de la capa incandescente.</summary>
    public const int GlowFrames = 4;

    // Cuatro tonos y nada más, igual que un tile del calabozo.
    private static readonly Color LavaDeep = new Color(0.29f, 0.07f, 0.05f);
    private static readonly Color LavaDark = new Color(0.40f, 0.11f, 0.05f);
    private static readonly Color LavaMid = new Color(0.56f, 0.16f, 0.05f);
    private static readonly Color LavaHot = new Color(0.80f, 0.28f, 0.06f);
    private static readonly Color LavaGlow = new Color(0.97f, 0.57f, 0.12f);

    /// <summary>Más oscuro que el fondo: para el borde de abajo de la tira del
    /// HUD, que no tiene piso debajo y tiene que perderse hacia la
    /// profundidad en vez de cortarse en seco.</summary>
    private static readonly Color LavaSink = new Color(0.17f, 0.04f, 0.03f);

    private static Sprite[] surfaces;
    private static Sprite[] glows;
    private static Sprite[] bubbles;

    /// <summary>El fondo plano de una celda. `variant` se repite solo con el
    /// módulo, así que quien llama puede pasar cualquier número.</summary>
    public static Sprite Surface(int variant)
    {
        if (surfaces == null)
        {
            surfaces = new Sprite[SurfaceVariants];
            for (int i = 0; i < SurfaceVariants; i++) surfaces[i] = BuildSurface(i);
        }

        return surfaces[((variant % SurfaceVariants) + SurfaceVariants) % SurfaceVariants];
    }

    /// <summary>Los píxeles incandescentes. Transparente salvo en ellos, así
    /// que va encima del fondo sin taparlo.</summary>
    public static Sprite Glow(int frame)
    {
        if (glows == null)
        {
            glows = new Sprite[GlowFrames];
            for (int i = 0; i < GlowFrames; i++) glows[i] = BuildGlow(i);
        }

        return glows[((frame % GlowFrames) + GlowFrames) % GlowFrames];
    }

    /// <summary>La burbuja que se infla y revienta: cuatro cuadros creciendo y
    /// dos de reventón. Cuadrada y de dos tonos, como todo lo demás.</summary>
    public static Sprite[] BubbleFrames
    {
        get
        {
            if (bubbles == null) BuildBubbles();
            return bubbles;
        }
    }

    /// <summary>En qué cuadro revienta la burbuja — lo necesita `LavaPit` para
    /// saber cuándo soltar la erupción, y tiene que vivir en un solo lado.</summary>
    public const int BubbleBurstFrame = 4;

    // ------------------------------------------------------------- TIRA HUD
    //
    // Lo mismo pero para el HUD: una tira de lava larga y baja, en vez de una
    // celda cuadrada del mapa. La usa la base de la torre de progreso (ver
    // `TowerGround`), donde la torre se apoya directamente sobre la lava.
    //
    // Se pide acá y no se dibuja allá para que haya UN SOLO lugar donde vive
    // el aspecto de la lava: si mañana se cambia un color o la densidad de las
    // manchitas, la del mapa y la del HUD siguen pareciéndose. Lo único que
    // cambia es el tamaño del lienzo y los Pixels Per Unit.

    /// <summary>La tira de roca derretida, plana y con sus manchitas.
    ///
    /// Las dos filas de ABAJO van en el tono más oscuro: la tira no tiene piso
    /// debajo, así que sin eso su borde inferior se vería como un corte limpio
    /// —como si alguien hubiera recortado un rectángulo— en vez de como lava
    /// que sigue hacia abajo y se pierde.
    ///
    /// No se cachea a propósito: el tamaño es un parámetro, y un caché que
    /// ignorara el tamaño devolvería la tira equivocada al segundo que la
    /// pidiera distinta. Quien la usa la pide una vez y se la guarda.</summary>
    public static Sprite Strip(int width, int height)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(width, height);

        for (int y = 0; y < height; y++)
        {
            Color baseColor = y < 2 ? LavaSink : LavaDeep;
            for (int x = 0; x < width; x++) tex.SetPixel(x, y, baseColor);
        }

        System.Random rng = new System.Random(7777);

        // La misma densidad de manchitas que una celda del mapa, reescalada al
        // área de la tira — así las dos se ven igual de "sucias" por más que
        // una sea mucho más grande que la otra.
        float scale = width * height / 256f;

        ScatterIn(tex, width, height, rng, Mathf.RoundToInt(9 * scale), LavaDark, 2);
        ScatterIn(tex, width, height, rng, Mathf.RoundToInt(5 * scale), LavaMid, 1);
        ScatterIn(tex, width, height, rng, Mathf.RoundToInt(2 * scale), LavaHot, 1);

        tex.Apply();

        // Pixels Per Unit = 1: en un Canvas el tamaño final lo decide el
        // RectTransform, no el sprite (misma convención que `TowerSpriteFactory`).
        return Sprite.Create(tex, new Rect(0f, 0f, width, height), new Vector2(0.5f, 1f), 1f);
    }

    /// <summary>Un cuadro de brasas para la tira. Mismo criterio que `Glow`:
    /// pocos píxeles encendidos, repartidos distinto en cada cuadro.</summary>
    public static Sprite StripGlow(int width, int height, int frame)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(width, height);
        System.Random rng = new System.Random(8800 + frame);

        float scale = width * height / 256f;
        int embers = Mathf.Max(2, Mathf.RoundToInt((3 + frame % 2) * scale));

        for (int i = 0; i < embers; i++)
        {
            int x = rng.Next(0, width);

            // Nunca en las dos filas de abajo: ahí la tira se está apagando
            // hacia la profundidad, y una brasa viva en el borde inferior
            // rompería justamente esa lectura.
            int y = rng.Next(2, Mathf.Max(3, height));

            SetPixelInTex(tex, width, height, x, y, LavaGlow);

            if (rng.Next(0, 2) == 0) SetPixelInTex(tex, width, height, x + 1, y, LavaHot);
        }

        tex.Apply();

        return Sprite.Create(tex, new Rect(0f, 0f, width, height), new Vector2(0.5f, 1f), 1f);
    }

    private static void ScatterIn(Texture2D tex, int width, int height, System.Random rng,
        int count, Color color, int maxRun)
    {
        for (int i = 0; i < count; i++)
        {
            int x = rng.Next(0, width);
            int y = rng.Next(2, Mathf.Max(3, height));
            int run = rng.Next(1, maxRun + 1);

            for (int d = 0; d < run; d++) SetPixelInTex(tex, width, height, x + d, y, color);
        }
    }

    private static void SetPixelInTex(Texture2D tex, int width, int height, int x, int y, Color color)
    {
        if (x < 0 || x >= width || y < 0 || y >= height) return;
        tex.SetPixel(x, y, color);
    }

    private static Sprite BuildSurface(int variant)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++) tex.SetPixel(x, y, LavaDeep);
        }

        System.Random rng = new System.Random(1000 + variant);

        // Manchas apenas más claras, de uno o dos píxeles. Son la mayoría:
        // dan textura sin romper el plano.
        Scatter(tex, rng, 9, LavaDark, 2);

        // Unas pocas más vivas.
        Scatter(tex, rng, 5, LavaMid, 1);

        // Y un par calientes, que son el único acento fuerte del fondo.
        Scatter(tex, rng, 2, LavaHot, 1);

        tex.Apply();
        return Create(tex);
    }

    /// <summary>Tira "count" manchitas al azar. `maxRun` es cuántos píxeles
    /// seguidos puede medir cada una en horizontal — con 1 son puntos y con 2
    /// salen rayitas cortas, que es lo que evita que el conjunto se vea como
    /// ruido parejo.</summary>
    private static void Scatter(Texture2D tex, System.Random rng, int count, Color color, int maxRun)
    {
        for (int i = 0; i < count; i++)
        {
            int x = rng.Next(1, Size - 1);
            int y = rng.Next(1, Size - 1);
            int run = rng.Next(1, maxRun + 1);

            for (int d = 0; d < run; d++) ProceduralSpriteUtils.SetPixelSafe(tex, Size, x + d, y, color);
        }
    }

    private static Sprite BuildGlow(int frame)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);
        System.Random rng = new System.Random(2000 + frame);

        // Tres o cuatro brasas sueltas por cuadro. Pocas a propósito: son el
        // acento que se mueve, y si fueran muchas la celda entera titilaría.
        int count = 3 + (frame % 2);

        for (int i = 0; i < count; i++)
        {
            int x = rng.Next(1, Size - 1);
            int y = rng.Next(1, Size - 1);

            ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y, LavaGlow);

            // La mitad lleva un píxel de acompañamiento más apagado al lado,
            // así no son todos puntos idénticos.
            if (rng.Next(0, 2) == 0) ProceduralSpriteUtils.SetPixelSafe(tex, Size, x + 1, y, LavaHot);
        }

        tex.Apply();
        return Create(tex);
    }

    private const int BubbleSize = 12;

    private static void BuildBubbles()
    {
        bubbles = new Sprite[6];

        for (int i = 0; i < 4; i++) bubbles[i] = BuildGrowingBubble(i);

        bubbles[4] = BuildBurst(0);
        bubbles[5] = BuildBurst(1);
    }

    /// <summary>La cúpula creciendo: un cuadrado con las esquinas comidas (que
    /// a esta escala es lo que se lee como redondo) de borde oscuro y panza
    /// clara.</summary>
    private static Sprite BuildGrowingBubble(int step)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(BubbleSize);

        int half = 1 + step;
        int center = BubbleSize / 2;

        for (int dy = -half; dy <= half; dy++)
        {
            for (int dx = -half; dx <= half; dx++)
            {
                bool corner = Mathf.Abs(dx) == half && Mathf.Abs(dy) == half;
                if (corner && half > 1) continue;

                bool edge = Mathf.Abs(dx) == half || Mathf.Abs(dy) == half;
                ProceduralSpriteUtils.SetPixelSafe(tex, BubbleSize, center + dx, center + dy,
                    edge ? LavaHot : LavaGlow);
            }
        }

        tex.Apply();
        return CreateBubble(tex);
    }

    /// <summary>El reventón: cuatro píxeles saliendo en cruz, y después más
    /// lejos y más apagados. Nada de anillos — a 12 píxeles un anillo se ve
    /// como un borrón.</summary>
    private static Sprite BuildBurst(int step)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(BubbleSize);

        int center = BubbleSize / 2;
        int distance = 3 + step * 2;
        Color color = step == 0 ? LavaGlow : LavaHot;

        ProceduralSpriteUtils.SetPixelSafe(tex, BubbleSize, center + distance, center, color);
        ProceduralSpriteUtils.SetPixelSafe(tex, BubbleSize, center - distance, center, color);
        ProceduralSpriteUtils.SetPixelSafe(tex, BubbleSize, center, center + distance, color);
        ProceduralSpriteUtils.SetPixelSafe(tex, BubbleSize, center, center - distance, color);

        int diagonal = Mathf.Max(1, distance - 1);
        ProceduralSpriteUtils.SetPixelSafe(tex, BubbleSize, center + diagonal, center + diagonal, color);
        ProceduralSpriteUtils.SetPixelSafe(tex, BubbleSize, center - diagonal, center + diagonal, color);
        ProceduralSpriteUtils.SetPixelSafe(tex, BubbleSize, center + diagonal, center - diagonal, color);
        ProceduralSpriteUtils.SetPixelSafe(tex, BubbleSize, center - diagonal, center - diagonal, color);

        tex.Apply();
        return CreateBubble(tex);
    }

    /// <summary>Pixels Per Unit igual al lado: el sprite mide exactamente una
    /// celda de mundo, misma convención que los parches de nieve y de fuego.</summary>
    private static Sprite Create(Texture2D tex)
    {
        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
    }

    /// <summary>La burbuja va a la misma escala de píxel que la superficie (16
    /// píxeles = 1 celda), así que con 12 de lado mide tres cuartos de celda.</summary>
    private static Sprite CreateBubble(Texture2D tex)
    {
        return Sprite.Create(tex, new Rect(0, 0, BubbleSize, BubbleSize), new Vector2(0.5f, 0.5f), Size);
    }
}
