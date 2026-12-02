using UnityEngine;

/// <summary>
/// Los dibujos de los huevos secretos: cinco colores y cinco diseños, todos
/// generados por código como el resto del arte del proyecto.
///
/// CINCO DISTINTOS Y NO CINCO IGUALES, y es la mitad del easter egg. Nada le
/// dice al jugador que estos huevos son un conjunto; lo único que se lo puede
/// sugerir es haber visto uno rayado en un rincón y encontrar después uno con
/// lunares. Si fueran todos iguales se leerían como decoración repetida, que
/// es justamente lo que nadie mira dos veces.
///
/// Y NINGUNO BRILLA NI PULSA. La tentación obvia es ponerle un halo para que
/// se note, pero un objeto con halo en este juego significa "esto es un
/// premio" (ver `TrappedCat`, `AbilityPickup`): un huevo con halo delataría la
/// recompensa, que es exactamente lo que se pidió no hacer. El huevo tiene que
/// parecer un adorno del piso.
///
/// También se dibuja la versión PARTIDA EN DOS del último, que es el momento
/// en que el secreto deja de serlo (ver `SecretEgg`).
/// </summary>
public static class EggSpriteFactory
{
    /// <summary>EL HUEVO MEDÍA UNA CASILLA ENTERA y por eso se veía mal.
    ///
    /// Eran 24 píxeles dibujados a 24 por unidad, o sea 1.0 de mundo: lo mismo
    /// que ocupa una celda del piso y casi lo mismo que el mago. Un huevo
    /// escondido no puede ser del tamaño de quien lo busca — se leía como un
    /// objeto de escenario puesto ahí, no como algo que alguien dejó oculto.
    ///
    /// Ahora son 20 píxeles a 32 por unidad: 0.625 de casilla. El 32 además es
    /// la densidad de píxel del resto del arte (los tiles del minijuego, el
    /// librero), así que el huevo tiene el píxel del mismo tamaño que todo lo
    /// que lo rodea en vez de verse más grueso.</summary>
    private const int Size = 20;

    private const float PixelsPerUnit = 32f;

    /// <summary>Las cinco paletas.
    ///
    /// SE LES SUBIÓ EL COLOR. Estaban elegidas apagadas a propósito —cerámica
    /// vieja— para que un huevo no gritara "soy especial", y el resultado fue
    /// que no se leían como nada: cinco grises con un tinte. Un huevo de
    /// Pascua escondido tiene que ser bonito cuando por fin lo encontrás.
    ///
    /// Siguen sin ser neón: son colores de cáscara pintada, no de plástico.
    /// Lo que los salva de gritar ya no es la falta de color sino el TAMAÑO —
    /// ahora miden media casilla y se esconden solos.</summary>
    private static readonly Color[] Shells =
    {
        new Color(0.95f, 0.86f, 0.52f),   // amarillo cáscara
        new Color(0.56f, 0.80f, 0.93f),   // celeste
        new Color(0.94f, 0.64f, 0.72f),   // rosa
        new Color(0.62f, 0.87f, 0.66f),   // verde menta
        new Color(0.78f, 0.68f, 0.95f),   // lila
    };

    /// <summary>La marca de cada diseño, en el tono complementario de su
    /// cáscara: se tiene que ver el dibujo, no adivinar.</summary>
    private static readonly Color[] Marks =
    {
        new Color(0.88f, 0.42f, 0.28f),
        new Color(0.22f, 0.40f, 0.72f),
        new Color(0.72f, 0.26f, 0.46f),
        new Color(0.20f, 0.56f, 0.40f),
        new Color(0.44f, 0.28f, 0.70f),
    };

    private static readonly Sprite[] cache = new Sprite[5];
    private static readonly Sprite[] halves = new Sprite[2];

    public static int DesignCount => Shells.Length;

    public static Sprite Get(int design)
    {
        int index = ((design % Shells.Length) + Shells.Length) % Shells.Length;

        if (cache[index] != null) return cache[index];

        cache[index] = Build(index);
        return cache[index];
    }

    /// <summary>Las dos mitades del cascarón, para la rotura del último. 0 es
    /// la de arriba y 1 la de abajo.</summary>
    public static Sprite Half(int which)
    {
        int index = which == 0 ? 0 : 1;
        if (halves[index] != null) return halves[index];

        halves[index] = BuildHalf(index == 0);
        return halves[index];
    }

    private static Sprite Build(int index)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        Color shell = Shells[index];
        Color mark = Marks[index];

        // EL RELLENO PLANO ERA LA OTRA MITAD DEL PROBLEMA. Un óvalo de un
        // solo color con un dibujito encima se lee como una pegatina; lo que
        // hace que parezca un objeto es que tenga un lado iluminado y otro en
        // sombra, igual que el resto del arte del juego.
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                if (!InsideEgg(x, y)) continue;

                Color baseColor = HasMark(index, x, y) ? mark : shell;

                tex.SetPixel(x, y, Shade(baseColor, x, y));
            }
        }

        AddHighlight(tex);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, new Color(0.12f, 0.1f, 0.1f, 1f));
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, Size, Size),
            new Vector2(0.5f, 0.5f), PixelsPerUnit);
    }

    /// <summary>Aclara hacia arriba y a la izquierda, oscurece hacia abajo y
    /// a la derecha.
    ///
    /// LA LUZ VIENE DE ARRIBA A LA IZQUIERDA, que es de donde viene en todo el
    /// arte de este juego. Es un solo gradiente diagonal y alcanza: sobre una
    /// silueta curva, un degradado lineal ya se lee como una superficie
    /// redonda.</summary>
    private static Color Shade(Color color, int x, int y)
    {
        float nx = (x - (Size - 1) * 0.5f) / (Size * 0.5f);
        float ny = (y - (Size - 1) * 0.5f) / (Size * 0.5f);

        // -1 abajo a la derecha, +1 arriba a la izquierda.
        float light = Mathf.Clamp(ny * 0.6f - nx * 0.5f, -1f, 1f);

        if (light >= 0f)
        {
            return new Color(
                Mathf.Clamp01(color.r + (1f - color.r) * light * 0.28f),
                Mathf.Clamp01(color.g + (1f - color.g) * light * 0.28f),
                Mathf.Clamp01(color.b + (1f - color.b) * light * 0.28f));
        }

        float keep = 1f + light * 0.42f;

        return new Color(color.r * keep, color.g * keep, color.b * keep);
    }

    /// <summary>El brillo: tres píxeles casi blancos arriba a la izquierda.
    ///
    /// ES EL DETALLE QUE CONVIERTE EL ÓVALO EN ALGO LUSTROSO. Sin él, el
    /// degradado solo dice "redondo"; con él, dice "cáscara". Va después del
    /// relleno y antes del contorno para que no lo pise ninguno de los
    /// dos.</summary>
    private static void AddHighlight(Texture2D tex)
    {
        Color glow = new Color(1f, 0.99f, 0.95f, 0.92f);

        int hx = Size / 2 - 3;
        int hy = Size / 2 + 3;

        ProceduralSpriteUtils.SetPixelSafe(tex, Size, hx, hy, glow);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, hx + 1, hy, glow);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, hx, hy - 1, glow);
    }

    /// <summary>La silueta: un óvalo más angosto arriba que abajo. Es lo que
    /// hace que se lea "huevo" y no "piedra redonda".</summary>
    private static bool InsideEgg(int x, int y)
    {
        float nx = (x - (Size - 1) * 0.5f) / (Size * 0.5f);
        float ny = (y - (Size - 1) * 0.5f) / (Size * 0.5f);

        // El radio horizontal se achica hacia arriba.
        float width = 0.72f - Mathf.Max(0f, ny) * 0.22f;

        return (nx * nx) / (width * width) + (ny * ny) / (0.94f * 0.94f) <= 1f;
    }

    /// <summary>Un diseño distinto por paleta: rayas horizontales, lunares,
    /// zigzag, banda ancha y salpicado.</summary>
    private static bool HasMark(int design, int x, int y)
    {
        switch (design)
        {
            // LOS NÚMEROS BAJARON CON EL TAMAÑO. Estaban elegidos para 24
            // píxeles de ancho; dejados igual en 20, las rayas quedaban tan
            // juntas que el huevo se veía sucio y los lunares caían casi todos
            // fuera de la silueta.
            case 0: return y % 4 == 1;                                   // rayas
            case 1: return (x % 5 == 2 && y % 5 == 2);                   // lunares
            case 2: return Mathf.Abs((x + y) % 6 - 3) <= 1;              // zigzag
            case 3: return y >= Size / 2 - 2 && y <= Size / 2 + 1;       // banda
            default: return ((x * 7 + y * 13) % 9) == 0;                 // salpicado
        }
    }

    private static Sprite BuildHalf(bool top)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);
        Color shell = new Color(0.92f, 0.9f, 0.84f);

        int middle = Size / 2;

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                if (!InsideEgg(x, y)) continue;
                if (top && y < middle) continue;
                if (!top && y >= middle) continue;

                // El borde del quiebre, dentado: una línea recta se lee como
                // un corte de tijera y no como algo que se rompió.
                int distance = top ? y - middle : middle - 1 - y;
                if (distance < ((x * 5) % 3)) continue;

                tex.SetPixel(x, y, shell);
            }
        }

        ProceduralSpriteUtils.ApplyOutline(tex, Size, new Color(0.12f, 0.1f, 0.1f, 1f));
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), PixelsPerUnit);
    }
}
