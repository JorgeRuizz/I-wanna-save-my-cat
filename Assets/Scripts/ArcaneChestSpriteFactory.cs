using UnityEngine;

/// <summary>Cofre de récord. Cuatro posturas en una losa, con el mismo pie y pivote.
/// Cada línea describe media pieza, reflejada alrededor del cristal central.</summary>
public static class ArcaneChestSpriteFactory
{
    private static readonly string[] Lid =
    {
        ".....ooooooooooo",
        "...ooiaaaaaaaaaa",
        "..oia99ppqqqqqpx",
        ".oia98pxxzzzzzzZ",
        ".oa9o9xzpPPPPPPP",
        ".o99oapPssppPPPP",
        ".o98o9PppPPsPPPP",
        ".o98o8PssPPPPPoo",
        ".oa9999999999oia",
        ".o8777777777oiaz",
        "..oooooooooooooo"
    };

    private static readonly string[] Body =
    {
        ".ooooooooooooooo",
        ".oiaaaaaa9999999",
        ".oa7899oPPpppppp",
        ".o98oa9ozZZZZZZZ",
        ".o98o98oZPPPPPpp",
        ".o9ao98oPsssssPP",
        ".o98o98oPppPPPPs",
        ".o78o98oPPsssssP",
        ".o99oa9osPPppppP",
        ".oa9o98oPPPPPPPP",
        ".o99999999999999",
        ".o87777888888777",
        "..oo99oooooooooo",
        "...oooo........."
    };

    private static readonly string[] Seal =
    {
        "......oo......",
        ".....oiao.....",
        "....oia99o....",
        "...oiaxxz9o...",
        "..oiaxwxzZ9o..",
        ".oiaxwxzzZP9o.",
        "..o9xxzzZP9o..",
        "...o9zZPP8o...",
        "....o9PP8o....",
        ".....o98o.....",
        "......oo......"
    };

    private static Sprite[] frames;
    public static Sprite[] Frames => frames ?? (frames = BuildFrames());

    private static Sprite[] BuildFrames()
    {
        Sprite[] result = new Sprite[4];
        for (int i = 0; i < result.Length; i++)
        {
            char[][] canvas = new char[32][];
            for (int y = 0; y < 32; y++) canvas[y] = new string('.', 32).ToCharArray();
            int top = 7 - i * 2;
            Half(canvas, top, Lid);
            if (i > 0)
            {
                // La luz nace detrás del borde del cofre y alcanza la tapa al abrirse.
                for (int y = top + 9; y < 17; y++)
                {
                    string inner = y == 16 ? "..o9awwiiiawwiia" :
                        y == 15 ? "..o9axxxxwxxawxx" :
                        y == 14 ? "..o89Zzzzxxzzxxx" : "...o8PPZZzzzZZzz";
                    Pair(canvas[y], inner);
                }
            }
            Half(canvas, 17, Body);
            for (int y = 0; y < Seal.Length; y++)
            for (int x = 0; x < Seal[y].Length; x++)
                if (Seal[y][x] != '.') canvas[12 + i + y][9 + x] = Seal[y][x];
            if (i > 0)
            {
                Spark(canvas, 8, 15 - i, 'x');
                Spark(canvas, 22, 14 - 2 * i, 'a');
                if (i == 3)
                {
                    Spark(canvas, 15, 6, 'x');
                    canvas[10][12] = 'w';
                    canvas[12][25] = 'a';
                    canvas[11][18] = 'i';
                }
            }
            else Spark(canvas, 7, 10, 'a');

            string[] lines = new string[32];
            for (int y = 0; y < 32; y++) lines[y] = new string(canvas[y]);
            result[i] = AbilityHudArt.Render("CofreDeRecord" + i, lines, pixelsPerUnit: 32f);
        }
        return result;
    }

    private static void Half(char[][] canvas, int top, string[] rows)
    {
        for (int y = 0; y < rows.Length; y++) Pair(canvas[top + y], rows[y]);
    }

    private static void Pair(char[] line, string half)
    {
        for (int x = 0; x < half.Length; x++)
            if (half[x] != '.') line[x] = line[31 - x] = half[x];
    }

    private static void Spark(char[][] canvas, int x, int y, char color)
    {
        canvas[y - 1][x] = canvas[y + 1][x] = color;
        canvas[y][x - 1] = canvas[y][x + 1] = color;
        canvas[y][x] = 'w';
    }
}
