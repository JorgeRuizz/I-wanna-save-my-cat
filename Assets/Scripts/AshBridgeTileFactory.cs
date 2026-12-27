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

    private static readonly Tile[] rims = new Tile[32];
    private static readonly Tile[] crackOverlays = new Tile[Variants];
    private static readonly Tile[] hotOverlays = new Tile[Variants];
    private static readonly Tile[] sinkingOverlays = new Tile[Variants];
    private static readonly Sprite[] exits = new Sprite[8];
    private static Sprite[] vampires;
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

    // La máscara comparte las cuatro direcciones de AshBridgeMiniMap. Los
    // tramos protegidos llevan grapas de bronce en vez de grietas.
    internal static Tile Rim(bool east, bool north, bool west, bool south, bool reinforced)
    {
        int mask = (east ? 1 : 0) | (north ? 2 : 0) | (west ? 4 : 0)
            | (south ? 8 : 0) | (reinforced ? 16 : 0);
        if (mask == 0) return null;
        if (rims[mask] != null) return rims[mask];

        Color[] px = new Color[Size * Size];
        Color ink = new Color32(17, 12, 29, 255);
        Color edge = new Color32(120, 128, 163, 255);
        Color face = new Color32(55, 54, 83, 255);
        Color reflected = new Color32(123, 54, 53, 255);
        for (int i = 0; i < Size; i++)
        {
            if (east) { Set(px, 14, i, face); Set(px, 15, i, ink); }
            if (west) { Set(px, 0, i, ink); Set(px, 1, i, edge); }
            if (north) { Set(px, i, 15, ink); Set(px, i, 14, edge); }
            if (south)
            {
                Set(px, i, 3, i == 0 ? ink : edge);
                Set(px, i, 2, i % 8 == 0 ? ink : face);
                Set(px, i, 1, i % 8 == 0 ? ink : reflected);
                Set(px, i, 0, ink);
            }
        }
        if (reinforced)
        {
            Color bronze = new Color32(180, 122, 67, 255);
            Color gold = new Color32(255, 224, 153, 255);
            for (int k = 0; k < 4; k++)
            {
                int dx = k % 2 == 0 ? 1 : -1, dy = k < 2 ? 1 : -1;
                int x = dx > 0 ? 1 : 14, y = dy > 0 ? 1 : 14;
                for (int i = 0; i < 4; i++)
                {
                    Set(px, x + i * dx, y, bronze);
                    Set(px, x, y + i * dy, bronze);
                }
                Set(px, x + dx, y + dy, ink);
                Set(px, x, y, gold);
            }
        }
        return rims[mask] = MakeTile(px);
    }

    public static Tile CrackOverlay(int variant, bool hot = false)
    {
        int i = Mathf.Abs(variant) % Variants;
        Tile[] cache = hot ? hotOverlays : crackOverlays;
        if (cache[i] == null) cache[i] = MakeTile(MakeCracks(i, hot ? 1 : 0));
        return cache[i];
    }

    public static Tile SinkingOverlay(int variant)
    {
        int i = Mathf.Abs(variant) % Variants;

        if (sinkingOverlays[i] == null) sinkingOverlays[i] = MakeTile(MakeCracks(i, 2));

        return sinkingOverlays[i];
    }

    // EL SPRITE DE CHECKPOINT SE FUE. El Puente de Ceniza no tiene
    // checkpoints: se quitaron a pedido, porque este minijuego es de MEMORIZAR
    // tres cifras y un punto de retorno intermedio le quitaba justamente lo
    // que lo hace un desafio — que haya un solo intento para juntarlas.
    //
    // El dibujo quedaba vivo y sin usar: nadie lo pedia ya. Ver tambien
    // `MakeCheckpoint`, borrado por el mismo motivo.

    // Un terminal por cada estado visible de la combinación, sin mostrar
    // de nuevo los números una vez recogidos.
    internal static Sprite Terminal(int digitMask)
    {
        // El mismo orden que en la banda superior, incluso si la tercera
        // cifra fue la primera que se encontró.
        int mask = digitMask & 7;
        return exits[mask] != null ? exits[mask] : (exits[mask] = MakeExit(mask));
    }

    internal static Sprite[] Vampires
    {
        get
        {
            if (vampires == null)
            {
                Sprite level = Bat(0);
                vampires = new[] { level, Bat(1), level, Bat(-1) };
            }
            return vampires;
        }
    }

    public static Sprite CodeDigit(int value, int order)
    {
        value = Mathf.Clamp(value, 0, 9);
        order = Mathf.Clamp(order, 0, 2);
        if (digits[order, value] == null)
            digits[order, value] = MakeCodeDigit(value, order);
        return digits[order, value];
    }

    private static Tile MakeTile(Color[] pixels)
    {
        Tile tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = MakeSprite(pixels);
        tile.colliderType = Tile.ColliderType.None;
        tile.flags = TileFlags.None;
        tile.color = Color.white;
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

    // Tres lecturas de la MISMA rotura. Primero astillas frías, después
    // un filo encendido y por último un boquete que se llena de magma.
    private static Color[] MakeCracks(int variant, int stage)
    {
        Color[] px = new Color[Size * Size];
        Color ink = new Color32(14, 8, 25, 255);
        Color chip = new Color32(132, 136, 170, 255);
        Color coal = new Color32(113, 34, 41, 255);
        Color lava = new Color32(239, 89, 33, 255);
        Color sun = new Color32(255, 210, 93, 255);

        System.Random rng = new System.Random(variant * 7919 + 13);
        bool vertical = variant % 2 == 0;
        int[] spine = new int[Size];
        int cross = 4 + rng.Next(8);
        for (int i = 0; i < Size; i++)
        {
            spine[i] = cross;
            cross = Mathf.Clamp(cross + rng.Next(3) - 1, 3, Size - 4);
        }

        for (int i = 0; i < Size; i++)
        {
            int x = vertical ? spine[i] : i;
            int y = vertical ? i : spine[i];
            int dx = vertical ? 1 : 0, dy = 1 - dx;
            if (i % 4 < 2) Set(px, x - dx, y - dy, stage == 2 ? coal : chip);
            Set(px, x, y, ink);
            Set(px, x + dx, y + dy, stage == 0 ? ink : i % 4 == 0 ? sun : lava);
            if (stage == 2)
            {
                Set(px, x + 2 * dx, y + 2 * dy, i % 3 == 0 ? lava : sun);
                Set(px, x + 3 * dx, y + 3 * dy, ink);
            }
        }
        for (int fork = 0; fork < 3; fork++)
        {
            int at = 2 + 4 * fork + rng.Next(3);
            int dir = (fork + variant) % 2 == 0 ? 1 : -1;
            int len = 3 + rng.Next(3);
            for (int i = 1; i <= len; i++)
            {
                int side = spine[at] + dir * i;
                int along = at + (i + 1) / 2;
                int x = vertical ? side : along;
                int y = vertical ? along : side;
                Set(px, x, y, stage == 2 ? lava : ink);
                if (i == len) Set(px, x, y, stage == 0 ? lava : sun);
            }
        }
        if (stage == 2)
        {
            // Al desaparecer la piedra, un canto de brasas la separa del lago.
            for (int x = 0; x < Size; x++)
            {
                int depth = 2 + rng.Next(3);
                for (int y = 0; y < depth; y++)
                    Set(px, x, y, y == depth - 1 ? lava : y == 0 ? ink : coal);
            }
        }
        return px;
    }

    // Los números se mantienen en sus casillas. El esmalte de abajo indica
    // la posición en la clave aun si el jugador encuentra la tercera primero.
    private static Sprite MakeCodeDigit(int value, int order)
    {
        string[] plate =
        {
            "...oooooooooooo...", "..oa99999999998o..",
            ".oa6KKKKKKKKKK68o.", ".o8KKKKKKKKKKKK8o.",
            ".o8KKKKKKKKKKKK8o.", ".o8KKKKKKKKKKKK8o.",
            ".o9KKKKKKKKKKKK9o.", "oiaKKKKKKKKKKKKa9o",
            "o98KKKKKKKKKKKK88o", ".o6KKKKKKKKKKKK6o.",
            ".o8KKKKKKKKKKKK8o.", ".o8KKKKKKKKKKKK8o.",
            ".o86KKKKKKKKKK66o.", ".oa9655555555698o.",
            "..o86oooooooo68o..", "..o686666666686o..",
            "...o6899999986o...", "....oooooooooo...."
        };

        string[] glyph = DigitGlyph(value);
        for (int row = 0; row < glyph.Length; row++)
        {
            int y = 3 + row * 2;
            char[] top = plate[y].ToCharArray();
            char[] bottom = plate[y + 1].ToCharArray();
            for (int col = 0; col < 3; col++)
            {
                if (glyph[row][col] != '1') continue;
                int x = 6 + col * 2;
                top[x + 1] = top[x] = row == 0 ? 'w' : 'i';
                bottom[x] = bottom[x + 1] = 'a';
            }
            plate[y] = new string(top);
            plate[y + 1] = new string(bottom);
        }
        for (int i = 0; i <= order; i++)
            Inlay(plate, 8 - order * 2 + i * 4, 14, true);
        return AbilityHudArt.Render("CifraDeCeniza_" + order + "_" + value, plate);
    }

    // El segundo candado es cian. Al completarlo también se levanta el
    // grillete para que no sea necesario distinguir el cambio de color.
    private static Sprite MakeExit(int mask)
    {
        bool open = mask == 7;
        string[] lockArt =
        {
            ".......oooooo.......", ".....oo44ii22oo.....",
            "....o4woooooo32o....", "....o42o....o32o....",
            open ? "....o42o....oooo...." : "....o42o....o32o....",
            open ? "....o32o............" : "....o32o....o22o....",
            "...oooooooooooooo...", "..oia999999999998o..",
            ".oa6nnnnnnnnnnnn68o.", ".o9nncCcKooKccCcc8o.",
            ".o9ncCCooiiooCCCc8o.", ".o8ncCCooiiooCCCc8o.",
            ".o8ccCCCo99oCCCCB8o.", ".o8cBCBoo88ooCBBB8o.",
            ".o9BBBBBooooBBBBB9o.", ".oa896555555556898o.",
            "..o886oooooooo688o..", "..o68666666666668o..",
            "...o688888888886o...", "....oooooooooooo...."
        };
        if (open)
            for (int row = 8; row <= 14; row++)
                lockArt[row] = lockArt[row].Replace('n', 'h').Replace('c', 'g')
                    .Replace('C', 'G').Replace('B', 'G');
        for (int i = 0; i < 3; i++) Inlay(lockArt, 5 + i * 4, 16, (mask & (1 << i)) != 0);
        return AbilityHudArt.Render("CandadoDeCeniza_" + mask, lockArt);
    }

    private static void Inlay(string[] plate, int x, int y, bool lit)
    {
        plate[y] = plate[y].Remove(x, 2).Insert(x, lit ? "wn" : "21");
        plate[y + 1] = plate[y + 1].Remove(x, 2).Insert(x, lit ? "nc" : "1K");
    }

    // El cuerpo ocupa los mismos píxeles en los cuatro tiempos del vuelo.
    // Solo cambian los dedos y la membrana de las alas.
    private static Sprite Bat(int pose)
    {
        string[] wing = pose > 0 ? new[]
        {
            ".ooo...", ".oqpoo.", ".opPqpo", ".oPpPqp", "oPpoPpq", "oPpoPpP",
            "oPooPpP", "oo.oPpo", "...ooo.", ".......", ".......", "......."
        } : pose < 0 ? new[]
        {
            ".......", ".......", ".......", ".......", ".....oo", "...oopq",
            "..opqpP", ".opqPpP", "oPpPpPP", "oppPOoP", "opPoo.o", "oopO..."
        } : new[]
        {
            ".......", ".......", ".......", "..oooo.", "ooqppqo", "opPqpPq",
            "oPPpPpP", "oPopPPo", "oo.ooo.", ".......", ".......", "......."
        };
        string[] body =
        {
            "...", "...", "o..", "poo", "PNL", "oNN",
            "tRo", "oKo", "owo", ".oK", "..o", "..."
        };
        string[] art = new string[wing.Length];
        for (int i = 0; i < art.Length; i++)
        {
            string half = wing[i] + body[i];
            char[] other = half.ToCharArray();
            System.Array.Reverse(other);
            art[i] = half + new string(other);
        }
        return AbilityHudArt.Render("VampiroDeCeniza_" + pose, art);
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
        for (int i = 0; i < rims.Length; i++)
        {
            DestroyTile(rims[i]);
            rims[i] = null;
        }

        for (int i = 0; i < Variants; i++)
        {
            DestroyTile(hotOverlays[i]);
            hotOverlays[i] = null;
            DestroyTile(crackOverlays[i]);
            DestroyTile(sinkingOverlays[i]);
            crackOverlays[i] = null;
            sinkingOverlays[i] = null;
        }

        for (int i = 0; i < exits.Length; i++)
        {
            DestroySprite(exits[i]);
            exits[i] = null;
        }
        if (vampires != null)
        {
            // El primer y tercer fotograma comparten la pose horizontal.
            DestroySprite(vampires[0]);
            DestroySprite(vampires[1]);
            DestroySprite(vampires[3]);
            vampires = null;
        }
        for (int order = 0; order < 3; order++)
            for (int digit = 0; digit < 10; digit++)
            {
                DestroySprite(digits[order, digit]);
                digits[order, digit] = null;
            }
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
