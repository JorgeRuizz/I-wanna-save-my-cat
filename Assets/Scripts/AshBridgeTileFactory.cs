using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Pequeñas piezas pixel art propias del Puente de Ceniza. La piedra
/// base sigue usando la fábrica del minijuego existente; esta fábrica aporta
/// grietas, una losa hundiéndose, placas de clave y marcadores.</summary>
public static class AshBridgeTileFactory
{
    private const int Size = 16;

    /// <summary>Cuántos dibujos distintos de rotura hay.
    ///
    /// ====================== POR QUÉ HACEN FALTA VARIOS ======================
    ///
    /// Había UNO solo, cacheado en un estático y puesto en cada celda que se
    /// agrietaba. El resultado era un puente donde las veinte losas que el
    /// jugador acababa de pisar mostraban exactamente la misma grieta, en la
    /// misma posición, con el mismo brazo lateral — y un patrón repetido veinte
    /// veces no se lee como piedra partiéndose, se lee como un sello estampado.
    ///
    /// Seis alcanzan: con un camino que rara vez tiene más de cinco o seis
    /// losas agrietadas a la vista al mismo tiempo, seis dibujos distintos
    /// hacen que casi nunca se vean dos iguales juntas. Más serían más texturas
    /// en memoria para una diferencia que ya no se nota.</summary>
    private const int Variants = 6;

    private static readonly Tile[] crackOverlays = new Tile[Variants];
    private static readonly Tile[] sinkingOverlays = new Tile[Variants];
    private static Sprite exit;
    private static readonly Sprite[,] digits = new Sprite[3, 10];

    /// <summary>Qué dibujo le toca a esa celda.
    ///
    /// SALE DE LA CELDA Y NO DE UN SORTEO. Una losa tiene que mostrar SIEMPRE
    /// la misma grieta: sorteándola en cada cuadro, el dibujo cambiaría sesenta
    /// veces por segundo y la piedra parecería hervir. Sorteándola al agrietar
    /// y guardándola haría falta un diccionario más que mantener; sacándola de
    /// las coordenadas es gratis y además sobrevive a que el tablero se
    /// reconstruya.
    ///
    /// Los dos números primos son para que celdas vecinas no caigan en el
    /// mismo dibujo: con un `(x + y) % 6` las diagonales saldrían todas
    /// iguales, que es justo donde más se nota.</summary>
    public static int VariantFor(Vector2Int cell)
    {
        int hash = cell.x * 73856093 ^ cell.y * 19349663;

        return Mathf.Abs(hash) % Variants;
    }

    public static Tile CrackOverlay(int variant)
    {
        int i = Mathf.Abs(variant) % Variants;

        if (crackOverlays[i] == null) crackOverlays[i] = MakeTile(MakeCracks(i, false));

        return crackOverlays[i];
    }

    public static Tile SinkingOverlay(int variant)
    {
        int i = Mathf.Abs(variant) % Variants;

        if (sinkingOverlays[i] == null) sinkingOverlays[i] = MakeTile(MakeCracks(i, true));

        return sinkingOverlays[i];
    }

    // EL SPRITE DE CHECKPOINT SE FUE. El Puente de Ceniza no tiene
    // checkpoints: se quitaron a pedido, porque este minijuego es de MEMORIZAR
    // tres cifras y un punto de retorno intermedio le quitaba justamente lo
    // que lo hace un desafio — que haya un solo intento para juntarlas.
    //
    // El dibujo quedaba vivo y sin usar: nadie lo pedia ya. Ver tambien
    // `MakeCheckpoint`, borrado por el mismo motivo.

    public static Sprite Exit
    {
        get
        {
            if (exit == null) exit = MakeSprite(MakeExit());
            return exit;
        }
    }

    public static Sprite CodeDigit(int value, int order)
    {
        value = Mathf.Clamp(value, 0, 9);
        order = Mathf.Clamp(order, 0, 2);
        if (digits[order, value] == null)
            digits[order, value] = MakeSprite(MakeCodeDigit(value, order));
        return digits[order, value];
    }

    private static Tile MakeTile(Color[] pixels)
    {
        Tile tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = MakeSprite(pixels);
        tile.colliderType = Tile.ColliderType.None;
        return tile;
    }

    private static Sprite MakeSprite(Color[] pixels)
    {
        Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "PixelCeniza",
        };
        texture.SetPixels(pixels);
        texture.Apply(false, false);

        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size),
            new Vector2(0.5f, 0.5f), Size);
        sprite.name = "PixelCenizaSprite";
        return sprite;
    }

    /// <summary>Dibuja una losa partiéndose.
    ///
    /// ====================== UNA FISURA QUE CAMINA, NO UNA LÍNEA ======================
    ///
    /// La versión anterior era una recta con dos codos escritos a mano
    /// (`x = 4 + (i > 8 ? 1 : 0) ...`): servía, pero era literalmente la misma
    /// grieta siempre y se notaba.
    ///
    /// Ahora la fisura es un RECORRIDO: entra por un borde, avanza hacia el
    /// opuesto y en cada paso se desvía un píxel a un lado o al otro. Eso es lo
    /// que hace una grieta de verdad en la piedra, y como el azar viene de una
    /// semilla fija por variante, cada una sale distinta y siempre igual a sí
    /// misma.
    ///
    /// LAS RAMAS SALEN DE LA FISURA y no de coordenadas sueltas, así que
    /// siempre nacen pegadas a ella. Antes eran dos diagonales fijas que a
    /// veces quedaban flotando sin tocar la grieta principal.
    ///
    /// ====================== Y EL HUNDIMIENTO SE VE DISTINTO ======================
    ///
    /// Agrietada es un aviso: líneas oscuras y un par de píxeles cálidos
    /// asomando. Hundiéndose ya es piedra cediendo: la fisura se ABRE (dos
    /// píxeles de ancho), el brillo de la lava sube por ella, y el borde de
    /// abajo se come la losa. Dos estados que el jugador tiene que poder
    /// distinguir de reojo mientras corre, porque uno todavía se puede pisar y
    /// el otro no.</summary>
    private static Color[] MakeCracks(int variant, bool sinking)
    {
        Color[] px = new Color[Size * Size];

        Color dark = sinking ? new Color(0.10f, 0.07f, 0.09f, 0.85f)
            : new Color(0.045f, 0.065f, 0.095f, 0.95f);
        Color glow = new Color(1f, 0.43f, 0.12f, sinking ? 0.9f : 0.75f);
        Color ember = new Color(1f, 0.66f, 0.22f, sinking ? 0.95f : 0.5f);

        // Semilla fija por variante: misma variante, mismo dibujo, siempre.
        System.Random rng = new System.Random(variant * 7919 + 13);

        // POR DÓNDE ENTRA. Alternar entre vertical y horizontal duplica la
        // variedad percibida sin un solo píxel más de código: dos losas con la
        // fisura en ejes distintos se leen como muy diferentes aunque el
        // recorrido sea el mismo.
        bool vertical = variant % 2 == 0;

        int cross = 4 + rng.Next(0, 8);     // por dónde cruza
        int[] spine = new int[Size];

        for (int i = 0; i < Size; i++)
        {
            spine[i] = cross;

            // El paso al costado. Dos de cada tres veces se desvía, y eso es
            // lo que la hace ver quebrada en vez de dibujada con regla.
            int step = rng.Next(0, 3) - 1;
            cross = Mathf.Clamp(cross + step, 2, Size - 3);
        }

        for (int i = 1; i < Size - 1; i++)
        {
            int a = vertical ? spine[i] : i;
            int b = vertical ? i : spine[i];

            Set(px, a, b, dark);

            // Hundiéndose la fisura se abre: un segundo píxel al lado, con el
            // naranja de la lava asomando por debajo.
            if (sinking)
            {
                int wa = vertical ? a + 1 : a;
                int wb = vertical ? b : b + 1;

                Set(px, wa, wb, glow);
            }
        }

        // DOS O TRES RAMAS, nacidas de la fisura.
        int branches = 2 + rng.Next(0, 2);

        for (int n = 0; n < branches; n++)
        {
            int at = 3 + rng.Next(0, Size - 6);
            int dir = rng.Next(0, 2) == 0 ? 1 : -1;
            int length = 2 + rng.Next(0, 3);

            for (int k = 1; k <= length; k++)
            {
                int a = vertical ? spine[at] + dir * k : at + dir * k;
                int b = vertical ? at + k / 2 : spine[at] + k / 2;

                Set(px, a, b, k == length ? ember : dark);
            }
        }

        if (!sinking) return px;

        // EL BORDE DE ABAJO SE DESMORONA. Es lo que dice "esto ya se está
        // yendo" sin depender del movimiento de la losa, que el jugador puede
        // no llegar a ver si está mirando a otro lado.
        for (int x = 0; x < Size; x++)
        {
            int depth = 1 + rng.Next(0, 3);

            for (int y = 0; y < depth; y++)
            {
                Set(px, x, y, y == depth - 1
                    ? new Color(1f, 0.28f, 0.06f, 0.8f)
                    : new Color(0.04f, 0.04f, 0.06f, 0.95f));
            }
        }

        return px;
    }

    private static Color[] MakeExit()
    {
        Color[] px = new Color[Size * Size];
        Color dark = new Color(0.04f, 0.08f, 0.14f, 1f);
        Color blue = new Color(0.33f, 0.72f, 0.92f, 1f);
        Color gold = new Color(1f, 0.73f, 0.23f, 1f);
        for (int x = 2; x <= 13; x++)
        {
            Set(px, x, 2, dark); Set(px, x, 3, blue);
            Set(px, x, 12, blue); Set(px, x, 13, dark);
        }
        for (int y = 3; y <= 12; y++)
        {
            Set(px, 2, y, dark); Set(px, 3, y, blue);
            Set(px, 12, y, blue); Set(px, 13, y, dark);
        }
        Set(px, 7, 7, gold); Set(px, 8, 7, gold);
        Set(px, 7, 8, gold); Set(px, 8, 8, gold);
        return px;
    }

    private static Color[] MakeCodeDigit(int value, int order)
    {
        Color[] px = new Color[Size * Size];
        Color shadow = new Color(0.035f, 0.045f, 0.075f, 1f);
        Color frame = new Color(0.32f, 0.24f, 0.13f, 1f);
        Color gold = new Color(1f, 0.78f, 0.3f, 1f);
        Color glow = new Color(1f, 0.94f, 0.62f, 1f);

        for (int y = 1; y <= 14; y++)
        {
            for (int x = 2; x <= 13; x++)
            {
                bool border = x == 2 || x == 13 || y == 1 || y == 14;
                Set(px, x, y, border ? frame : shadow);
            }
        }

        // Numeral pixelada de 3x5, ampliada al centro de la placa.
        string[] glyph = DigitGlyph(value);
        for (int row = 0; row < glyph.Length; row++)
        {
            for (int col = 0; col < glyph[row].Length; col++)
            {
                if (glyph[row][col] != '1') continue;
                int x = 5 + col * 2;
                int y = 4 + (4 - row) * 2;
                Set(px, x, y, gold);
                Set(px, x + 1, y, gold);
                Set(px, x, y + 1, glow);
                Set(px, x + 1, y + 1, gold);
            }
        }

        // Uno, dos o tres puntos marcan el orden del dígito en la clave.
        for (int i = 0; i <= order; i++)
        {
            int x = 7 + i * 2;
            Set(px, x, 2, gold);
        }

        return px;
    }

    private static string[] DigitGlyph(int value)
    {
        switch (value)
        {
            case 0: return new[] { "111", "101", "101", "101", "111" };
            case 1: return new[] { "010", "110", "010", "010", "111" };
            case 2: return new[] { "111", "001", "111", "100", "111" };
            case 3: return new[] { "111", "001", "111", "001", "111" };
            case 4: return new[] { "101", "101", "111", "001", "001" };
            case 5: return new[] { "111", "100", "111", "001", "111" };
            case 6: return new[] { "111", "100", "111", "101", "111" };
            case 7: return new[] { "111", "001", "010", "010", "010" };
            case 8: return new[] { "111", "101", "111", "101", "111" };
            default: return new[] { "111", "101", "111", "001", "111" };
        }
    }

    private static void Set(Color[] px, int x, int y, Color color)
    {
        if (x < 0 || y < 0 || x >= Size || y >= Size) return;
        px[y * Size + x] = color;
    }

    public static void Clear()
    {
        for (int i = 0; i < Variants; i++)
        {
            DestroyTile(crackOverlays[i]);
            DestroyTile(sinkingOverlays[i]);
            crackOverlays[i] = null;
            sinkingOverlays[i] = null;
        }

        DestroySprite(exit);
        for (int order = 0; order < 3; order++)
            for (int digit = 0; digit < 10; digit++)
            {
                DestroySprite(digits[order, digit]);
                digits[order, digit] = null;
            }
        exit = null;
    }

    private static void DestroyTile(Tile tile)
    {
        if (tile == null) return;
        if (tile.sprite != null) DestroySprite(tile.sprite);
        if (Application.isPlaying) Object.Destroy(tile); else Object.DestroyImmediate(tile);
    }

    private static void DestroySprite(Sprite sprite)
    {
        if (sprite == null) return;
        Texture2D texture = sprite.texture;
        if (Application.isPlaying)
        {
            Object.Destroy(sprite);
            if (texture != null) Object.Destroy(texture);
        }
        else
        {
            Object.DestroyImmediate(sprite);
            if (texture != null) Object.DestroyImmediate(texture);
        }
    }
}
