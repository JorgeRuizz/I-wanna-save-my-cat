using UnityEngine;
using PixelCanvas = BalanceBookArt.Canvas;

/// <summary>Receptor de cristal. Texturas compartidas por el botón del HUD, el aparato y la lista.</summary>
internal static class WalkieRadioArt
{
    internal enum Skin { Case, Well, Key, Active, Play, Close }
    internal enum Glyph { Receiver, Play, Pause, Previous, Next, Shuffle, Cross, Disc, Live, Knob, Wire, Plug, Spark, Wing }

    private static readonly Sprite[] skins = new Sprite[(int)Skin.Close + 1];
    private static readonly Sprite[] glyphs = new Sprite[(int)Glyph.Wing + 1];
    private const int Ink = 0x0d091a, Brass = 0xb66a3b, Gold = 0xffc469, Light = 0xffefd0;
    private const int Ocean = 0x214273, Ice = 0x67e5ff, White = 0xd6ffff;

    internal static Sprite Plate(Skin skin)
    {
        int k = (int)skin;
        if (skins[k] != null) return skins[k];
        bool big = skin == Skin.Case;
        int n = big ? 40 : 16;
        PixelCanvas p = new PixelCanvas(n, n);
        int face, top, bottom, edge;
        switch (skin)
        {
            case Skin.Case:   face = 0x20172f; top = 0x50305a; bottom = 0x33213f; edge = Gold; break;
            case Skin.Well:   face = 0x110f23; top = 0x17142b; bottom = 0x281c37; edge = 0x644663; break;
            case Skin.Active: face = 0x3e2c51; top = 0x513665; bottom = 0x332041; edge = Gold; break;
            case Skin.Play:   face = 0x17414c; top = 0x235661; bottom = 0x102c40; edge = Ice; break;
            case Skin.Close:  face = 0x692d43; top = 0x85394a; bottom = 0x4d233d; edge = 0xf79870; break;
            default:          face = 0x312540; top = 0x433054; bottom = 0x281d39; edge = 0x936890; break;
        }
        int cut = big ? 6 : 3;
        for (int y = 0; y < n; y++)
        {
            int x = Mathf.Max(0, cut - Mathf.Min(y, n - 1 - y));
            p.Box(x, y, n - 2 * x, 1, y < cut + 2 ? top : y >= n - cut - 1 ? bottom : face);
        }
        p.Frame(0, cut, Ink, Ink);
        p.Frame(1, cut - 1, big ? 0x794442 : edge, big ? 0x522f39 : bottom);
        if (!big)
        {
            p.Frame(2, 2, top, skin == Skin.Well ? 0x17142b : 0x130c21);
            if (skin != Skin.Well)
            {
                p.Box(3, 1, 2, 1, skin == Skin.Key ? 0xdca997 : Light);
                p.Box(n - 5, n - 2, 2, 1, edge);
            }
        }
        else
        {
            p.Frame(2, 5, Gold, Brass);
            p.Frame(3, 4, 0x80403a, 0x60313b);
            p.Frame(4, 4, Ink, Ink);
            p.Frame(5, 3, 0x604170, 0x513050);
            for (int i = 0; i < 4; i++)
            {
                int dx = (i & 1) == 0 ? 1 : -1, dy = i < 2 ? 1 : -1;
                int x = dx > 0 ? 0 : n - 1, y = dy > 0 ? 0 : n - 1;
                for (int j = 8; j < 16; j++)
                {
                    p.Line(x + 4 * dx, y + (j - 4) * dy, x + (j - 4) * dx, y + 4 * dy,
                        j == 15 ? Ink : j == 14 ? Brass : 0x4a2b42);
                }
                p.Gem(x + 6 * dx, y + 6 * dy, 5, true);
                p.Point(x + 12 * dx, y + 2 * dy, Light);
                p.Point(x + 2 * dx, y + 12 * dy, Light);
            }
        }
        return skins[k] = p.Finish("Radio_" + skin, 50f, big ? 15 : 6);
    }

    internal static Sprite Icon(Glyph glyph)
    {
        int k = (int)glyph;
        if (glyphs[k] != null) return glyphs[k];
        if (glyph == Glyph.Receiver) return glyphs[k] = Receiver();
        if (glyph == Glyph.Wing) return glyphs[k] = Wing();
        PixelCanvas p = new PixelCanvas(13, 13);
        switch (glyph)
        {
            case Glyph.Play:
            case Glyph.Next:
            case Glyph.Previous:
                bool prev = glyph == Glyph.Previous;
                int start = glyph == Glyph.Play ? 3 : 1;
                for (int j = 0; j < 8; j++)
                {
                    int h = 5 - (j * 5 + 2) / 7;
                    int x = prev ? 12 - start - j : start + j;
                    p.Box(x, 6 - h, 1, h * 2 + 2, Ink);
                    p.Box(x, 6 - h, 1, h * 2 + 1, j < 2 ? Light : Gold);
                    p.Box(x, 7, 1, h, j < 2 ? Gold : Brass);
                }
                if (glyph != Glyph.Play) p.Box(prev ? 0 : 11, 1, 2, 11, Gold);
                break;
            case Glyph.Pause:
                for (int x = 2; x <= 8; x += 6)
                {
                    p.Box(x, 2, 4, 11, Ink);
                    p.Box(x, 1, 3, 10, Gold);
                    p.Box(x, 1, 3, 2, Light);
                    p.Box(x, 8, 3, 3, Brass);
                }
                break;
            case Glyph.Shuffle:
                for (int i = 0; i < 2; i++)
                {
                    int y = i == 0 ? 2 : 9, end = 11 - y;
                    int c = i == 0 ? Gold : Ice;
                    for (int t = 0; t < 2; t++)
                    {
                        p.Line(0, y + t, 3, y + t, c);
                        p.Line(3, y + t, 8, end + t, c);
                        p.Line(8, end + t, 10, end + t, c);
                        p.Line(10, end - 2 + t, 12, end + t, c);
                        p.Line(10, end + 2 + t, 12, end + t, c);
                    }
                }
                break;
            case Glyph.Cross:
                for (int t = -1; t <= 1; t++)
                {
                    p.Line(2, 2 + t, 10, 10 + t, Light);
                    p.Line(2, 10 + t, 10, 2 + t, Light);
                }
                break;
            case Glyph.Disc:
            case Glyph.Live:
                bool live = glyph == Glyph.Live;
                p.Oval(6, 6, 6, 6, Ink);
                p.Oval(6, 6, 5, 5, live ? Brass : 0x775581);
                p.Oval(6, 6, 4, 4, live ? 0x23416c : 0x382849);
                p.Line(3, 4, 5, 2, live ? Light : 0xcca7d6);
                p.Line(7, 10, 9, 8, live ? Gold : 0x97729d);
                p.Oval(6, 6, 2, 2, live ? Ice : 0xad88bd);
                p.Point(6, 6, live ? White : Ink);
                break;
            case Glyph.Knob:
                p.Gem(6, 6, 6, true);
                break;
            case Glyph.Wire:
                p.Box(0, 2, 13, 9, Ink);
                p.Box(0, 3, 13, 1, Brass);
                p.Box(0, 9, 13, 1, 0x7a4439);
                p.Box(0, 4, 13, 5, Ocean);
                p.Box(0, 6, 13, 1, Ice);
                break;
            case Glyph.Plug:
                p.Box(1, 1, 11, 11, Ink);
                p.Box(2, 2, 9, 9, Brass);
                p.Box(2, 2, 9, 2, Gold);
                p.Box(3, 5, 8, 5, 0x603344);
                p.Gem(6, 6, 5, true);
                break;
            case Glyph.Spark:
                p.Line(6, 2, 6, 10, Ice);
                p.Line(0, 6, 12, 6, Ice);
                p.Oval(6, 6, 3, 2, White);
                break;
        }
        return glyphs[k] = p.Finish("Radio_" + glyph);
    }

    // El cristal del Centro hace de dial. La antena dorada y las bandas del altavoz
    // siguen siendo reconocibles en el botón pequeño de las habilidades.
    private static Sprite Receiver()
    {
        PixelCanvas p = new PixelCanvas(24, 24);
        p.Box(4, 1, 4, 10, Ink);
        p.Box(5, 1, 2, 8, Brass);
        p.Box(5, 1, 1, 6, Gold);
        p.Box(4, 1, 4, 2, Gold);
        p.Point(5, 1, Light);
        p.Box(13, 5, 5, 5, Ink);
        p.Box(14, 6, 3, 2, Brass);
        p.Box(14, 6, 2, 1, Light);
        p.Box(3, 9, 17, 13, Ink);
        p.Box(5, 7, 13, 17, Ink);
        p.Box(4, 8, 15, 15, Ink);
        p.Box(5, 9, 13, 13, 0x8f5744);
        p.Box(6, 8, 11, 14, 0xd58b4a);
        p.Box(5, 9, 12, 1, Gold);
        p.Box(6, 10, 11, 12, 0x352348);
        p.Box(7, 11, 9, 5, Ink);
        p.Box(8, 12, 7, 3, Ocean);
        p.Line(8, 14, 10, 12, Ice);
        p.Line(10, 12, 12, 14, White);
        p.Line(12, 14, 14, 12, Ice);
        for (int i = 0; i < 3; i++) p.Box(7, 17 + 2 * i, 5, 1, i == 0 ? 0xce9ae3 : 0x80558b);
        p.Gem(15, 19, 4, true);
        p.Box(4, 13, 1, 3, Gold);
        p.Point(6, 9, Light);
        for (int j = 0; j < 2; j++)
        {
            int a = 9 + j * 4;
            p.Line(a, 1, a + 2, 3, j == 0 ? White : Ice);
            p.Point(a + 2, 4, Ice);
        }
        p.Line(19, 4, 23, 4, Gold);
        p.Line(21, 2, 21, 6, Gold);
        p.Point(21, 4, Light);
        return p.Finish("Radio_Cristal");
    }

    private static Sprite Wing()
    {
        PixelCanvas p = new PixelCanvas(23, 13);
        for (int i = 0; i < 3; i++)
        {
            int x = 2 + i * 3, y = 1 + i * 4;
            p.Line(x, y, x + 4, y + 3, Ocean);
            p.Line(x, y - 1, x + 4, y + 2, i == 0 ? White : Ice);
            p.Box(x + 4, y + 2, 10 - i * 3, 1, i == 0 ? Ice : 0x5ea2ed);
            p.Box(x + 4, y + 3, 10 - i * 3, 1, Ocean);
        }
        p.Gem(17, 6, 5, true);
        p.Point(3, 9, Gold);
        p.Point(10, 1, Light);
        return p.Finish("Radio_Ala");
    }
}
