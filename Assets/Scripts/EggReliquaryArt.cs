using UnityEngine;
using Plate = BalanceBookArt.Canvas;

/// <summary>El retablo de Pascua. Un píxel del dibujo ocupa dos puntos de la interfaz.</summary>
internal static class EggReliquaryArt
{
    private const int Ink = 0x0d0918, Iron = 0x251a32, Violet = 0x452a61,
        Patina = 0x52313a, Copper = 0x995936, Brass = 0xd2924d,
        Gold = 0xffcd72, Glint = 0xffedb5, Amethyst = 0x925cb4, Lilac = 0xe8acff;

    private static Sprite panel, spinning, revealed;
    internal static Sprite Panel => panel != null ? panel : (panel = BuildPanel());
    internal static Sprite Frame(bool settled)
    {
        if (settled) return revealed != null ? revealed : (revealed = BuildCard(true));
        return spinning != null ? spinning : (spinning = BuildCard(false));
    }

    private static void Star(Plate p, int x, int y, int color, int r = 1)
    {
        p.Box(x - r, y, r * 2 + 1, 1, color);
        p.Box(x, y - r - 1, 1, 2 * r + 3, color);
        p.Point(x, y, Glint);
    }

    private static void Jewel(Plate p, int x, int y, int r, int light, int dark)
    {
        for (int dx = -r; dx <= r; ++dx)
        for (int dy = -r; dy <= r; ++dy)
        {
            int d = Mathf.Abs(dx) + Mathf.Abs(dy);
            if (d > r) continue;
            p.Point(x + dx, y + dy, d == r ? Ink : d == r - 1 ? (dy < 0 ? Gold : Copper)
                : d == r - 2 ? Patina : dx + dy < 0 ? light : dark);
        }
        p.Point(x, y - 1, Glint);
    }

    private static void Fillet(Plate p, int left, int right, int y, int bright, int shadow)
    {
        p.Box(left, y - 1, right - left + 1, 4, Ink);
        p.Box(left, y, right - left + 1, 1, bright);
        p.Box(left, y + 1, right - left + 1, 1, shadow);
    }

    // El huevo se engasta en una montura de bronce con plumas azules, como las del gato.
    private static void Egg(Plate p, int x, int y, bool blue)
    {
        for (int s = -1; s <= 1; s += 2)
        for (int i = 0; i < 3; ++i)
        {
            int length = 17 - i * 2;
            for (int u = 5; u <= length; ++u)
            {
                int v = y - 2 + i * 4 - (u - 5) * (3 - i) / 5;
                int w = u == length ? 0 : u == length - 1 ? 1 : 2;
                p.Box(x + s * u, v - 1, 1, w + 3, Ink);
                p.Point(x + s * u, v, u % 5 == 0 ? 0xd7ffff : 0x75e2ff);
                if (w > 0) p.Point(x + s * u, v + 1, 0x3a96db);
                if (w > 1) p.Point(x + s * u, v + 2, 0x3c4b98);
            }
        }
        int[] widths = { 2, 4, 5, 6, 6, 7, 7, 8, 8, 8, 8, 8, 8, 8, 8, 7, 7, 6, 5, 3 };
        for (int v = 0; v < widths.Length; ++v)
        {
            int w = widths[v];
            for (int u = -w; u <= w; ++u)
            {
                int rim = w - Mathf.Abs(u);
                int band = (Mathf.Abs(u) + 1) % 6;
                int c = blue ? 0x277992 : 0x9045ac;
                if (u < -1 && v < 14) c = blue ? 0x56d0d5 : 0xe884bd;
                if (u > 3 || v > 15) c = blue ? 0x293e74 : 0x522f72;
                if (v == 6 + Mathf.Abs(band - 3) || v == 12) c = u < 2 ? Glint : Brass;
                if (v == 13) c = Copper;
                if (rim == 1 || v == 1 || v == 18) c = u + v < 11 ? Gold : Copper;
                if (v == 0 || v == 19 || rim == 0) c = Ink;
                p.Point(x + u, y + v - 10, c);
            }
        }
        p.Box(x - 3, y - 6, 2, 2, 0xfff7fb);
        p.Point(x - 4, y - 4, Glint);
        p.Box(x - 5, y + 9, 11, 2, Ink);
        p.Box(x - 4, y + 9, 9, 1, Brass);
        Jewel(p, x, y + 10, 3, Lilac, Violet);
    }

    private static Sprite BuildPanel()
    {
        const int w = 350, h = 220;
        var p = new Plate(w, h);
        // Las luces se distribuyen sin tomar números del generador de premios.
        for (int y = 0; y < h; ++y)
        for (int x = 0; x < w; ++x)
        {
            int dx = Mathf.Min(x, w - 1 - x), dy = Mathf.Min(y, h - 1 - y);
            if (dx + dy < 7) continue;
            int c = 0x191126;
            if (y < 32) c = y < 12 ? 0x35203f : 0x40254e;
            else if (y < 46 || y > 175) c = 0x271832;
            else if ((x / 4 + y / 4) % 2 == 0) c = 0x1d142b;
            if (dx < 7 || dy < 7) c = Ink;
            p.Point(x, y, c);
        }
        p.Frame(1, 6, Copper, Patina);
        p.Frame(2, 6, Gold, Copper);
        p.Frame(3, 6, Patina, 0x3c2434);
        p.Frame(5, 5, Amethyst, 0x533365);
        Fillet(p, 7, 342, 31, Brass, Patina);
        Fillet(p, 7, 342, 176, Brass, Patina);
        for (int side = 0; side < 2; ++side)
        {
            int x = side == 0 ? 25 : 324;
            for (int n = 0; n < 3; ++n)
            {
                int cx = x + (n - 1) * 6;
                int end = n == 1 ? 86 : 71;
                p.Box(cx - 1, 33, 3, end - 33, Ink);
                for (int t = 33; t < end; ++t)
                    p.Point(cx, t, (t % 4) == 0 ? Brass : Patina);
                Jewel(p, cx, end, n == 1 ? 5 : 3, Lilac, Amethyst);
            }
            Star(p, x - 10, 94, Gold);
            Star(p, x + 9, 83, Lilac);
            Egg(p, x, 109, side == 1);
            Star(p, x + 8, 130, Gold);
            Star(p, x - 9, 141, Lilac);
            p.Box(x, 125, 1, 49, Patina);
            Jewel(p, x, 143, 4, Lilac, Amethyst);
            for (int s = -1; s <= 1; s += 2)
            {
                p.Line(x, 158, x + s * 11, 169, Copper);
                p.Line(x, 154, x + s * 8, 162, Brass);
                p.Line(x + s * 11, 169, x + s * 11, 175, Brass);
                p.Box(x + s * 8, 157, 1, 5, Brass);
            }
            Jewel(p, x, 176, 6, Lilac, 0x7c38a6);
            // Herrajes en las esquinas, con incrustaciones en forma de estrella.
            for (int bottom = 0; bottom < 2; ++bottom)
            {
                int cx = side == 0 ? 10 : 339, cy = bottom == 0 ? 10 : 209;
                int sx = side == 0 ? 1 : -1, sy = bottom == 0 ? 1 : -1;
                for (int i = 0; i < 13; ++i)
                {
                    p.Point(cx + sx * i, cy - sy * 3, Brass);
                    p.Point(cx - sx * 3, cy + sy * i, Brass);
                    p.Point(cx + sx * i, cy + sy * (8 - i), i % 3 == 0 ? Gold : Copper);
                }
                Jewel(p, cx, cy, 6, 0x80f3ef, 0x3371aa);
            }
            int top = side == 0 ? 37 : 312;
            Star(p, top, 18, Gold, 3);
            Star(p, top - 10, 21, Lilac);
            Star(p, top + 10, 14, Lilac);
            int foot = side == 0 ? 31 : 318;
            Fillet(p, foot - 12, foot + 12, 194, Copper, Patina);
            Jewel(p, foot, 194, 6, Gold, 0xa74b4c);
        }
        Jewel(p, 175, 176, 5, 0xbefaff, 0x2a91bc);
        return p.Finish("RetabloDePascua");
    }

    // El naipe activo es violeta. Una vez detenido se encienden el arco y el sello.
    private static Sprite BuildCard(bool settled)
    {
        var p = new Plate(76, 116);
        int rim = settled ? Gold : 0xa179c3;
        int shade = settled ? Copper : 0x583677;
        int light = settled ? Glint : Lilac;
        for (int y = 0; y < 116; ++y)
        for (int x = 0; x < 76; ++x)
        {
            int dx = Mathf.Min(x, 75 - x), dy = Mathf.Min(y, 115 - y);
            if (dx + dy < 5) continue;
            int c = y < 16 ? 0x392045 : y >= 71 && y < 91 ? 0x392036 : 0x20142e;
            p.Point(x, y, dx < 4 || dy < 4 ? Ink : c);
        }
        p.Frame(1, 4, rim, shade);
        p.Frame(2, 4, shade, Patina);
        p.Frame(4, 3, Patina, shade);
        p.Oval(38, 43, 31, 31, Ink);
        p.Oval(38, 43, 30, 30, shade);
        p.Oval(38, 43, 29, 29, Ink);
        p.Oval(38, 43, 28, 28, 0x302042);
        for (int i = 0; i < 24; ++i)
        {
            float a = Mathf.PI * i / 12f;
            int dx = Mathf.RoundToInt(27 * Mathf.Cos(a)), dy = Mathf.RoundToInt(27 * Mathf.Sin(a));
            p.Line(38, 43, 38 + dx, 43 + dy, 0x432958);
            if ((i & 1) == 0) p.Point(38 + dx, 43 + dy, rim);
        }
        p.Oval(38, 43, 23, 23, 0x4b305e);
        p.Oval(38, 43, 22, 22, 0x1b102b);
        p.Oval(38, 43, 21, 21, 0x271833);
        p.Oval(38, 43, 19, 19, 0x30203f);
        for (int side = 0; side < 2; ++side)
        {
            int s = side == 0 ? 1 : -1;
            int x = side == 0 ? 8 : 67;
            Star(p, x + s * 3, 25, light);
            Star(p, x + s * 4, 60, rim);
            p.Point(x + s * 9, 21, Lilac);
            p.Point(x + s * 5, 30, Gold);
            Jewel(p, x, 43, 4, light, shade);
            Jewel(p, x, 8, 3, light, shade);
            Jewel(p, x, 107, 3, light, shade);
        }
        p.Box(22, 13, 32, 2, 0x392045);
        p.Box(22, 73, 32, 2, 0x392036);
        Fillet(p, 5, 70, 16, shade, Patina);
        Fillet(p, 5, 70, 70, rim, shade);
        Fillet(p, 5, 70, 90, shade, Patina);
        p.Box(13, 107, 50, 1, shade);
        Jewel(p, 38, 107, 5, light, settled ? 0x38c9da : Amethyst);
        if (settled)
        {
            Star(p, 23, 107, Gold);
            Star(p, 53, 107, Gold);
        }
        return p.Finish(settled ? "PremioSellado" : "PremioGirando");
    }

    private static Sprite collect, bet;
    internal static Sprite Action(bool take)
    {
        if (take && collect != null) return collect;
        if (!take && bet != null) return bet;

        var p = new Plate(117, 24);
        int edge = take ? 0x68b49c : 0xbe82e1;
        int baseColor = take ? 0x1a463e : 0x482655;
        int upper = take ? 0x235248 : 0x572c66;
        for (int y = 1; y < 23; ++y)
        for (int x = 1; x < 116; ++x)
        {
            if (Mathf.Min(x, 116 - x) + Mathf.Min(y, 23 - y) < 4) continue;
            p.Point(x, y, y < 11 ? upper : baseColor);
        }
        p.Frame(0, 4, Ink, Ink);
        p.Frame(1, 3, edge, Patina);
        p.Frame(2, 3, baseColor, Ink);
        p.Box(21, 5, 1, 14, Ink);
        p.Box(22, 6, 1, 12, upper);
        for (int i = 0; i < 2; i++)
        {
            int y = i == 0 ? 2 : 21;
            p.Box(5, y, 3, 1, i == 0 ? Glint : Brass);
            p.Box(109, y, 3, 1, i == 0 ? Glint : Brass);
            p.Point(4, i == 0 ? 3 : 20, Brass);
            p.Point(112, i == 0 ? 3 : 20, Brass);
        }
        Sprite sprite = p.Finish(take ? "RecogerPremios" : "ApostarPremios");
        if (take) collect = sprite;
        else bet = sprite;
        return sprite;
    }
}
