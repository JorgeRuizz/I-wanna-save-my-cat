using UnityEngine;

/// <summary>La torre en el desfiladero. La fachada es estática. Las luces, el
/// medallón de piso y el río de lava se superponen en TowerProgressHud.</summary>
public static class TowerSpriteFactory
{
    public const int FloorCount = FloorProgression.TowerFloors;
    public const int CanvasWidth = 71;
    public const int CanvasHeight = 76;
    public const int WindowWidth = 5;
    public const int WindowHeight = 6;
    public const int MarkerWidth = 41;
    public const int MarkerHeight = 11;
    private const int CenterX = CanvasWidth / 2;
    private const int FloorHeight = 8;
    private const int BaseHeight = 3;

    private static Sprite tower, glass, brokenGlass;
    private static readonly Sprite[] markers = new Sprite[FloorCount];
    public static Sprite Tower => tower != null ? tower : (tower = Build());
    public static Sprite Glass => glass != null ? glass : (glass = AbilityHudArt.Render(
        "Vidriera", new[] { "..w..", ".4w4.", "3w4w3", "34343", "34243", "23232" }));
    public static Sprite BrokenGlass => brokenGlass != null ? brokenGlass :
        (brokenGlass = AbilityHudArt.Render("VidrieraRota",
            new[] { "..I..", ".K2K.", "3I1Ko", "o2oI1", "I1o2K", "2KKI1" }));

    public static Vector2 GetWindowCenterPixels(int index)
    {
        int floor = Mathf.Clamp(index, 0, FloorCount - 1);
        return new Vector2(CenterX + 0.5f, BaseHeight + floor * FloorHeight + 1 + WindowHeight * 0.5f);
    }

    // Número en relieve a la derecha. Las dos puntas doradas señalan el arco
    // incluso cuando el color de la luz no se distingue.
    private static readonly string[] Numbers = {
        ".#.##..#..#.###", "###..#####..###", "###..####..####",
        "#.##.####..#..#", "####..###..####", "####..####.####", "###..#..#.#..#."
    };

    public static Sprite Marker(int floor)
    {
        int index = Mathf.Clamp(floor - 1, 0, FloorCount - 1);
        if (markers[index] != null) return markers[index];
        // El centro del arco queda en la columna 9, y el número en la 35.
        string[] art = {
            "................................ooooooo..",
            "...............................o7aaaa97o.",
            "ooo.............ooo...........o9o55555o7o",
            ".o9oo.........oo9o............oao55555o7o",
            "..oiao.......oaio.ooooooooooooo9o55555o6o",
            "...oiao.....oaioo999a9999999999ao55555o6o",
            "..o99o.......o99o.ooooooooooooo9o55555o6o",
            ".o6oo.........oo6o............o9o55555o6o",
            "ooo.............ooo...........o7o55555o6o",
            "...............................o6777776o.",
            "................................ooooooo.."
        };
        for (int y = 0; y < 5; y++)
        {
            char[] row = art[y + 3].ToCharArray();
            for (int x = 0; x < 3; x++)
                if (Numbers[index][y * 3 + x] == '#') row[34 + x] = 'i';
            art[y + 3] = new string(row);
        }
        return markers[index] = AbilityHudArt.Render("Piso" + (index + 1), art);
    }

    // Tinta, piedra de pizarra a la luz de la luna, cobre, nieve y brasas.
    private static readonly Color32[] Palette = MakePalette();
    private static Color32[] MakePalette()
    {
        var colors = new Color32[128];
        const string keys = "o0123456789awdijklmhnpqrsuvxyzt";
        int[] rgb = {
            0x0b0817, 0x131122, 0x211e38, 0x302d4e, 0x454262, 0x5e6284, 0x9198b6,
            0x4a2926, 0x955334, 0xc88546, 0xf5b555, 0xffdf8b, 0xfff3d3, 0xaddaff,
            0x11112a, 0x191b39, 0x25284f, 0x363966, 0x535185, 0x88688a, 0x7cabe6,
            0x4a2466, 0x8c4aab, 0xb7421e, 0xfe7827, 0x2c1c37, 0x643039, 0x5b86c3,
            0xffb43c, 0xffebb0, 0x321941
        };
        for (int i = 0; i < keys.Length; i++)
        {
            int c = rgb[i];
            colors[keys[i]] = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
        }
        return colors;
    }

    private static Sprite Build()
    {
        var pixels = new Color32[CanvasWidth * CanvasHeight];
        DrawValley(pixels);
        DrawBastions(pixels);
        for (int i = 0; i < FloorCount; i++) DrawFloor(pixels, i);
        DrawCrown(pixels);
        DrawFoot(pixels);

        Texture2D tex = new Texture2D(CanvasWidth, CanvasHeight, TextureFormat.RGBA32, false)
        {
            name = "TorreDelDesfiladero", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
        };
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, CanvasWidth, CanvasHeight),
            new Vector2(0.5f, 0), 1f, 0, SpriteMeshType.FullRect);
    }

    private static void Dot(Color32[] pixels, int x, int y, char ink)
    {
        if ((uint)x < CanvasWidth && (uint)y < CanvasHeight)
            pixels[y * CanvasWidth + x] = Palette[ink];
    }

    private static void Stamp(Color32[] pixels, int cx, int top, params string[] rows)
    {
        for (int y = 0; y < rows.Length; y++)
        {
            string row = rows[y];
            for (int x = 0; x < row.Length; x++)
                if (row[x] != '.') Dot(pixels, cx + x - row.Length / 2, top - y, row[x]);
        }
    }

    // Cielo recortado en arco, como una ventana abierta al mismo macizo del pulso.
    private static void DrawValley(Color32[] pixels)
    {
        var rng = new System.Random(713);
        for (int x = 0; x < CanvasWidth; x++)
        {
            int dx = x - CenterX;
            int top = 37 + (int)Mathf.Sqrt(35 * 35 - dx * dx);
            int peak = Mathf.Max(38 - Mathf.Abs(x - 8), 45 - Mathf.Abs(x - 60));
            int ridge = peak - (x % 5 == 1 ? 1 : 0);
            int foreground = 1 + (int)(0.46f * Mathf.Abs(dx)) + rng.Next(3);
            for (int y = 2; y <= top; y++)
            {
                char c = y > 60 ? 'i' : y > 50 ? 'j' : y > 42 ? 'k' : y > 37 ? 'l' : 'm';
                if (y == top || x == 0 || x == CanvasWidth - 1) c = 'o';
                else if (y == top - 1) c = dx < -8 ? '3' : '2';
                else if (y > ridge && rng.Next(40) == 0) c = rng.Next(4) == 0 ? 'd' : '4';
                if (y <= ridge)
                {
                    bool lit = x < 8 || (x > 36 && x < 60);
                    int snow = (x > 36 ? 39 : 33) + rng.Next(-2, 2);
                    c = y > snow ? (lit ? 'd' : 'n') : lit ? 'l' : 'k';
                    if (y > snow && y == ridge) c = 'w';
                    if (y < ridge - 9) c = 'j';
                }
                if (y <= foreground) c = y < 7 ? 'u' : 'i';
                Dot(pixels, x, y, c);
            }
        }
        Stamp(pixels, 13, 60, "...aa..", "..aw...", ".aww...", ".awa...", ".awaa..", "..aaa9a", "...999.");
        Stamp(pixels, 9, 48, ".n.", "dwd", ".n.");
        Stamp(pixels, 54, 61, ".n.", "dwd", ".n.");
        Stamp(pixels, 58, 49, ".5.", "5d5", ".5.");
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 4; i++)
            {
                int x = CenterX + side * (20 + i * 4);
                int top = 13 + i * 2 + rng.Next(1, 7);
                Stamp(pixels, x, top, "...0...", "...0...", "..01...", "..100..",
                    "...0...", "..100..", ".01000.", "..000..", ".01000.", "0110000", "...0...");
            }
        }
    }

    private static void DrawBastions(Color32[] pixels)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            int x = CenterX + side * 15;
            for (int y = 2; y < 50; y++)
            {
                int width = y < 9 ? 7 : y < 14 ? 6 : y < 28 ? 5 : 4;
                for (int dx = -width; dx <= width; dx++)
                {
                    bool seam = y % 4 == 0 || (dx + 15 + y / 4 * 3) % 6 == 0;
                    char c = seam ? '1' : dx < -1 ? '3' : dx > 0 ? '1' : '2';
                    if (Mathf.Abs(dx) == width) c = 'o';
                    else if (dx == 1 - width) c = y % 4 == 0 ? '2' : '4';
                    if (y < 7 && c != 'o') c = y == 2 ? 'r' : seam ? 'u' : 'v';
                    Dot(pixels, x + dx, y, c);
                }
            }
            Stamp(pixels, x, 58,
                "....o....", "...oao...", "....7....", "...o3o...", "...o42o..",
                "..o531o..", "..o432o..", ".o54321o.", ".o43211o.", "o5543221o",
                "o9877876o", ".o21110o.", ".o43221o.");
            Stamp(pixels, x, 43, ".o...o.", "o87776o", ".oqppo.", ".optpo.", ".optpo.",
                ".opapo.", ".op8po.", ".optpo.", ".optpo.", ".optpo.", ".opopo.", ".oo.oo.");
            Stamp(pixels, x, 29, "o55543332o", "o33222211o", ".oo00000o.");
            Stamp(pixels, x, 21, ".ooo.", "oo6oo", "o0y0o", "o0s0o", "o0r0o", "o111o");
            Stamp(pixels, x, 14, "o777877776o", ".o2111100o.");
        }
    }

    private static void DrawFloor(Color32[] pixels, int floor)
    {
        int half = 10 + (FloorCount - 1 - floor) / 2;
        int bottom = BaseHeight + floor * FloorHeight;
        for (int y = 0; y < FloorHeight; y++)
        {
            for (int dx = -half; dx <= half; dx++)
            {
                int column = (dx + 30 + (y / 3 + floor) * 3) % 6;
                int edge = half - Mathf.Abs(dx);
                char c = dx < 0 ? '3' : '2';
                if (y == 0 || y == 4 || column == 0) c = '1';
                else if (y == 1 || y == 5) c = dx < 0 ? '4' : '3';
                if (edge == 0) c = 'o';
                if (edge == 1) c = y == 0 ? '1' : dx < 0 ? '5' : '3';
                if (edge == 2) c = y == 0 ? '0' : dx < 0 ? '3' : '1';
                if (edge == 3) c = '0';
                if (y == 0 && edge > 0) c = edge <= 3 ? '7' : '1';
                if (floor == 0 && y < 3 && c != 'o') c = y == 0 ? '7' : c == '1' ? 'u' : 'v';
                Dot(pixels, CenterX + dx, bottom + y, c);
            }
        }
        Stamp(pixels, CenterX, bottom + 7,
            "...487...", "..70o06..", ".70ooo06.", ".4ooooo2.", ".3ooooo2.", ".3ooooo2.",
            ".2ooooo1.", "o5777766o");
    }

    private static void DrawCrown(Color32[] pixels)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            int x = CenterX + side * 10;
            Stamp(pixels, x, 71,
                "...o...", "..o9o..", "...7...", "..o4o..", "..o3o..", ".o532o.",
                ".o431o.", "o54321o", "o87876o", ".o310o.", ".o410o.", ".o321o.", ".o210o.");
        }
        Stamp(pixels, CenterX, 75,
            ".......o.......", "......oao......", ".......7oooooo.", ".......7qptpo..",
            ".......7ptppo..", ".......7pptppo.", ".......7.ooooo.", ".......7.......",
            "..oooo.o.oooo..", "..o54o.o.o53o..", "ooo43oo9oo32ooo", "o54443a8a33322o",
            "o33228zay82211o", "o1111198911110o", "o5544437333322o", "o8877777777766o",
            ".ooooooooooooo.");
    }

    private static void DrawFoot(Color32[] pixels)
    {
        for (int x = -24; x <= 24; x++)
        {
            int height = Mathf.Abs(x) > 20 ? 2 : 3;
            for (int y = 0; y < height; y++)
            {
                bool split = (x + 25) % 7 == 0;
                char c = y == 2 ? (split ? '0' : 'v') : y == 1 ? 'u' : 'r';
                if (y == 0 && (x + 26) % 9 < 3) c = 's';
                Dot(pixels, CenterX + x, y, c);
            }
        }
    }
}
