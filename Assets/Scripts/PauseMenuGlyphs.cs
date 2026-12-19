using UnityEngine;

/// <summary>Glifos del menú dibujados a tamaño de píxel.</summary>
internal static class PauseMenuGlyphs
{
    private static Sprite play;
    internal static Sprite Play => play ?? (play = Draw("MenuPlay",
        new[]
        {
            ".............",
            "..oo.........",
            "..oco........",
            "..ocbo.......",
            "..ocbbo......",
            "..ocbbbo.....",
            "..ocbbbbo....",
            "..ocbbbo.....",
            "..ocbbo......",
            "..ocbo.......",
            "..obo........",
            "..oo.........",
            ".............",
        }));

    private static Sprite restart;
    internal static Sprite Restart => restart ?? (restart = Draw("MenuRestart",
        new[]
        {
            ".............",
            ".....oooo....",
            "..ooogggoo...",
            "..ogggggsgo..",
            "..ogoo...sgo.",
            "..og......go.",
            "..ogg.....go.",
            "..oog....gso.",
            "....o..oggoo.",
            "..oooggggo...",
            "...oooooo....",
            ".............",
            ".............",
        }));

    private static Sprite shop;
    internal static Sprite Shop => shop ?? (shop = Draw("MenuShop",
        new[]
        {
            ".............",
            "...ooooooo...",
            "..owwwwwbwo..",
            ".owgggggbbwo.",
            ".ogwywwygbwo.",
            ".oooogggoooo.",
            ".owwoyygowwo.",
            ".owwoyygowwo.",
            ".owwwoooowwo.",
            ".owbwwwwwbwo.",
            ".oowwwwwwoo..",
            "..oooooooo...",
            ".............",
        }));

    private static Sprite exit;
    internal static Sprite Exit => exit ?? (exit = Draw("MenuExit",
        new[]
        {
            ".............",
            ".............",
            "..oo.....oo..",
            "..oro...oro..",
            "...oro.oro...",
            "....ororo....",
            ".....oro.....",
            "....ororo....",
            "...oro.oro...",
            "..oro...oro..",
            "..oo.....oo..",
            ".............",
            ".............",
        }));

    private static Sprite coin;
    internal static Sprite Coin => coin ?? (coin = Draw("MenuCoin",
        new[]
        {
            ".............",
            "....ooooo....",
            "...ogyyygo...",
            "..ogygggygo..",
            "..oyggoogygo.",
            "..oygogggygo.",
            "..oyggogygo..",
            "..oyogggygo..",
            "..ogyygggso..",
            "...ogggsso...",
            "....ooooo....",
            ".............",
            ".............",
        }));

    private static Sprite round;
    internal static Sprite Round => round ?? (round = Draw("MenuRound",
        new[]
        {
            ".............",
            ".....ooo.....",
            "....ocbo.....",
            "...ocbbbo....",
            "..ocbbbbbo...",
            "..ooooooo....",
            "....obbo.....",
            "....obbo.....",
            "....obso.....",
            "....oooo.....",
            ".............",
            ".............",
            ".............",
        }));

    private static Sprite peak;
    internal static Sprite Peak => peak ?? (peak = Draw("MenuPeak",
        new[]
        {
            ".............",
            "..oo.......o.",
            "..ogooooooog.",
            "..ogyyyyyygo.",
            "..ogyooyyygo.",
            "..ogyyyyogoo.",
            "..ogooogoo...",
            "..obo........",
            "..obo........",
            "..obo........",
            "..ooo........",
            ".............",
            ".............",
        }));

    private static Sprite Draw(string name, string[] rows)
    {
        int width = rows[0].Length;
        int height = rows.Length;
        Color32[] pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++) pixels[(height - 1 - y) * width + x] = Pixel(rows[y][x]);
        }

        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = name,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.5f), width, 0, SpriteMeshType.FullRect);
        sprite.name = name;
        return sprite;
    }

    private static Color32 Pixel(char value)
    {
        switch (value)
        {
            case 'o': return new Color32(11, 8, 18, 255);
            case 'b': return new Color32(109, 168, 184, 255);
            case 'c': return new Color32(192, 248, 229, 255);
            case 'g': return new Color32(194, 135, 61, 255);
            case 'r': return new Color32(247, 161, 147, 255);
            case 's': return new Color32(111, 76, 46, 255);
            case 'w': return new Color32(129, 90, 64, 255);
            case 'y': return new Color32(252, 216, 134, 255);
            default: return default(Color32);
        }
    }
}
