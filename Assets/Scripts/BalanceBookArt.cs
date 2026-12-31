using UnityEngine;

/// <summary>Encuadernación de los desafíos y del manual del gato.
/// Los libros comparten el cuero, el papel, los herrajes y los adornos.</summary>
internal static class BalanceBookArt
{
    private static Sprite cover, folio, inlet, spine, sky, rule, progress, clasp, heading;
    private static Sprite circuitHeading, circuitSky;
    internal static Sprite CircuitHeading => circuitHeading != null ? circuitHeading : (circuitHeading = Ribbon(false,true));
    internal static Sprite CircuitSky => circuitSky != null ? circuitSky : (circuitSky = Night(false,true));
    private static Sprite bridgeHeading, bridgeSky, sapphire, emptyGem;
    internal static Sprite BridgeHeading => bridgeHeading != null ? bridgeHeading : (bridgeHeading = Ribbon(true));
    internal static Sprite BridgeSky => bridgeSky != null ? bridgeSky : (bridgeSky = Night(true));
    internal static Sprite Sapphire => sapphire ?? (sapphire = AbilityHudArt.Render("ZafiroDeCeniza", new[]
    {
        "...ooo...", "..oiaao..", ".oannn9o.", "o99iwcc7o", "oa9ncB97o", "o79cBB97o", ".o67776o.", "..o766o..", "...ooo..."
    }));
    internal static Sprite EmptyGem => emptyGem ?? (emptyGem = AbilityHudArt.Render("AlvéoloDeCeniza", new[]
    {
        "...ooo...", "..o776o..", ".o7KKK6o.", "o76KooK5o", "o76KoJK5o", "o66KJJK5o", ".o56665o.", "..o555o..", "...ooo..."
    }));
    internal static Sprite Cover => cover != null ? cover : (cover = Binding());
    internal static Sprite Folio => folio != null ? folio : (folio = Paper());
    internal static Sprite Inlet => inlet != null ? inlet : (inlet = Portal());
    internal static Sprite Spine => spine != null ? spine : (spine = Hinges());
    internal static Sprite Sky => sky != null ? sky : (sky = Night());
    internal static Sprite Heading => heading != null ? heading : (heading = Ribbon());

    internal static Sprite Rule => rule != null ? rule : (rule = AbilityHudArt.Render("Filete", new[]
    {
        "...................5...................",
        "..55..............595..............55..",
        ".599555555555555559a955555555555555995.",
        "..55..............595..............55..",
        "...................5..................."
    }));
    internal static Sprite Progress => progress != null ? progress : (progress = AbilityHudArt.Render("OroDeRuta", new[]
    {
        "9999999999999999", "iaaiaaaaaaaaaaaa", "aaaaaaaaaaaaaaak", "9999999999999999", "8888888888888888"
    }));
    internal static Sprite Clasp => clasp != null ? clasp : (clasp = AbilityHudArt.Render("RubíDeRuta", new[]
    {
        "...ooo...", "..oiaao..", ".oa9999o.", "o99itr97o", "oa9trR97o", "o79rRR97o", ".o67776o.", "..o766o..", "...ooo..."
    }));

    // Negro de tinta, cuero de ciruela, bronce y rubí de la primera cerradura.
    private const int Ink = 0x0d0917, Hide = 0x29182a, Grape = 0x46253b,
        Edge = 0x67394b, Brass = 0xb47a43, Gold = 0xf2bc65, Glint = 0xffebaa,
        Umber = 0x623533, Garnet = 0x8d243e, Red = 0xe94d47;

    // Se escribe de arriba abajo. Las texturas se generan una sola vez.
    internal sealed class Canvas
    {
        private readonly int w, h;
        private readonly Color32[] pixels;
        internal Canvas(int width, int height)
        {
            w = width;
            h = height;
            pixels = new Color32[w * h];
        }

        internal void Point(int x, int y, int rgb)
        {
            if (x < 0 || x >= w || y < 0 || y >= h) return;
            pixels[(h - 1 - y) * w + x] = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }

        internal void Box(int x, int y, int width, int height, int rgb)
        {
            for (int i = 0; i < height; i++)
                for (int j = 0; j < width; j++) Point(x + j, y + i, rgb);
        }

        internal void Frame(int inset, int chamfer, int light, int shadow)
        {
            int lastX = w - inset - 1, lastY = h - inset - 1;
            Box(inset + chamfer, inset, w - 2 * (inset + chamfer), 1, light);
            Box(inset + chamfer, lastY, w - 2 * (inset + chamfer), 1, shadow);
            Box(inset, inset + chamfer, 1, h - 2 * (inset + chamfer), light);
            Box(lastX, inset + chamfer, 1, h - 2 * (inset + chamfer), shadow);
            for (int i = 1; i <= chamfer; i++)
            {
                Point(inset + i, inset + chamfer - i, light);
                Point(lastX - i, inset + chamfer - i, light);
                Point(inset + i, lastY - chamfer + i, shadow);
                Point(lastX - i, lastY - chamfer + i, shadow);
            }
        }

        internal void Gem(int x, int y, int radius, bool blue = false)
        {
            for (int dx = -radius; dx <= radius; dx++)
            for (int dy = -radius; dy <= radius; dy++)
            {
                int d = Mathf.Abs(dx) + Mathf.Abs(dy);
                if (d > radius) continue;
                int c = d == radius ? Ink : d == radius - 1 ? (dy <= 0 ? Gold : Brass)
                    : d == radius - 2 && radius >= 5 ? Umber : dy < 0 ? Red : Garnet;
                if (blue && (c == Red || c == Garnet)) c = c == Red ? 0x47dffa : 0x245991;
                Point(x + dx, y + dy, c);
            }
            Point(x, y - 1, Glint);
            Point(x - 1, y, blue ? 0x57e7ff : Red);
        }

        internal void Line(int x, int y, int endX, int endY, int rgb)
        {
            int dx = Mathf.Abs(endX - x), dy = -Mathf.Abs(endY - y);
            int stepX = x < endX ? 1 : -1, stepY = y < endY ? 1 : -1;
            int error = dx + dy;
            for (;;)
            {
                Point(x, y, rgb);
                if (x == endX && y == endY) break;
                int twice = 2 * error;
                if (twice >= dy) { error += dy; x += stepX; }
                if (twice <= dx) { error += dx; y += stepY; }
            }
        }

        internal void Oval(int x, int y, int rx, int ry, int rgb)
        {
            for (int v = -ry; v <= ry; v++)
            for (int u = -rx; u <= rx; u++)
                if (u * u * ry * ry + v * v * rx * rx <= rx * rx * ry * ry)
                    Point(x + u, y + v, rgb);
        }

        internal Sprite Finish(string name, float pixelsPerUnit = 50f, float border = 0f)
        {
            Texture2D texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, w, h),
                new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
            sprite.name = name;
            return sprite;
        }
    }

    private static Sprite Binding()
    {
        const int w = 512, h = 296;
        Canvas p = new Canvas(w, h);
        p.Box(1, 5, w - 2, h - 10, Hide);
        p.Box(5, 1, w - 10, h - 2, Hide);
        p.Frame(0, 5, Ink, Ink);
        p.Frame(1, 4, Edge, 0x1b0f21);
        p.Frame(2, 4, Grape, Grape);
        p.Frame(3, 4, 0x86523e, 0x663735);
        p.Frame(4, 4, Ink, Ink);
        p.Frame(5, 4, Edge, 0x522839);
        for (int x = 22; x < w - 22; x += 5)
        {
            p.Box(x, 3, 2, 1, Brass);
            p.Box(x, h - 4, 2, 1, 0x9a5e38);
        }
        for (int sx = 0; sx < 2; sx++)
        for (int sy = 0; sy < 2; sy++)
        {
            // Cantoneras remachadas en L con pasador de latón.
            for (int i = 0; i < 23; i++)
            for (int j = 0; j < 23; j++)
            {
                int d = Mathf.Min(i, j), length = Mathf.Max(i, j);
                if (i + j < 5 || d > 6 || length + d > 24) continue;
                int c = d == 0 || i + j == 5 ? Ink :
                    d == 1 || d == 5 ? Gold : d == 2 ? Brass : d == 6 ? Ink : Umber;
                p.Point(sx == 0 ? i : w - 1 - i, sy == 0 ? j : h - 1 - j, c);
            }
            p.Gem(sx == 0 ? 9 : w - 10, sy == 0 ? 3 : h - 4, 3);
            p.Gem(sx == 0 ? 3 : w - 4, sy == 0 ? 9 : h - 10, 3);
        }
        return p.Finish("CueroDeGranate");
    }

    private static Sprite Hinges()
    {
        Canvas p = new Canvas(17, 276);
        int[] ribs = { Ink, Umber, Brass, Hide, Grape, Edge, Grape, Hide, Ink, Hide, Grape, Edge, Grape, Hide, Brass, Umber, Ink };
        for (int x = 0; x < ribs.Length; x++) p.Box(x, 0, 1, 276, ribs[x]);
        for (int y = 8; y < 270; y += 5)
        {
            p.Box(4, y, 1, 2, 0x9c5a4b);
            p.Box(12, y, 1, 2, 0x9c5a4b);
        }
        foreach (int y in new[] { 17, 77, 138, 199, 259 })
        {
            p.Box(0, y - 4, 17, 10, Ink);
            p.Box(0, y - 3, 17, 7, Umber);
            p.Box(1, y - 3, 15, 1, Gold);
            p.Box(1, y - 1, 15, 3, Brass);
            p.Box(1, y + 3, 15, 1, Brass);
            p.Box(2, y - 1, 2, 2, Glint);
            p.Box(13, y - 1, 2, 2, Umber);
            p.Gem(8, y, y == 138 ? 8 : 5);
        }
        p.Box(5, 0, 7, 12, Garnet);
        p.Box(6, 0, 1, 12, Red);
        return p.Finish("BisagrasDelMundo");
    }
    private static Sprite Paper()
    {
        const int w = 232, h = 272;
        Canvas p = new Canvas(w, h);
        var rng = new System.Random(243);
        int[] paper = { 0xa97549, 0xc39860, 0xdec08a, 0xedd299, 0xf0d9a6, 0xf3ddad, 0xf5e1b6 };
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            int border = Mathf.Min(Mathf.Min(x / 2, w - 1 - x), Mathf.Min(y, h - 1 - y));
            int level = border < 2 ? 0 : border < 4 ? 1 : border < 6 ? 2 : border < 9 ? 3 : 5;
            // Relieve muy tenue en el centro para que no compita con la tinta.
            if (rng.Next(9) == 0) level += rng.Next(2) == 0 ? -1 : 1;
            p.Point(x, y, paper[Mathf.Clamp(level, 0, paper.Length - 1)]);
        }
        p.Frame(0, 1, 0x704433, Ink);
        p.Frame(1, 1, 0xf4db9b, 0x945e3e);
        p.Frame(2, 1, 0x956446, 0xffdf9d);
        p.Frame(3, 2, 0xeaca90, 0x865238);
        p.Frame(6, 2, 0xc39860, 0xc19562);
        for (int i = 0; i < 44; i++)
        {
            int x = rng.Next(10, w - 16);
            p.Box(x, rng.Next(2, 6), rng.Next(2, 7), 1, 0xc79865);
            p.Box(x, h - rng.Next(2, 6), rng.Next(2, 7), 1, 0xad754c);
        }
        for (int y = 12; y < h - 11; y += 8)
        {
            p.Box(4, y, 2, 3, 0x8d5638);
            p.Box(3, y, 4, 1, 0xf2d48d);
        }
        return p.Finish("PergaminoDeRuta");
    }

    private static Sprite Portal()
    {
        Canvas p = new Canvas(232, 272);
        p.Box(0, 0, 232, 272, Ink);
        p.Frame(1, 3, Gold, Umber);
        p.Frame(2, 3, Brass, Brass);
        p.Frame(3, 2, Hide, Edge);
        p.Frame(4, 2, Edge, Grape);
        p.Frame(5, 2, Brass, Gold);
        for (int y = 11; y < 263; y += 9)
        {
            p.Box(3, y, 2, 3, Ink);
            p.Box(3, y, 1, 2, Brass);
            p.Box(227, y, 2, 3, Ink);
            p.Box(227, y, 1, 2, Brass);
        }
        foreach (int x in new[] { 5, 226 })
        foreach (int y in new[] { 5, 266 }) p.Gem(x, y, 5);
        return p.Finish("MarcoDeLaMazmorra");
    }

    private static Sprite Ribbon(bool bridge = false, bool circuit = false)
    {
        const int w = 216, h = 31;
        Canvas p = new Canvas(w, h);
        for (int x = 0; x < w; x++)
        {
            int cut = Mathf.Max(0, 5 - Mathf.Min(x, w - 1 - x));
            p.Box(x, cut, 1, h - cut * 2, Hide);
            p.Box(x, cut + 2, 1, h - cut * 2 - 5, circuit ? 0x47302d : bridge ? 0x203652 : Grape);
            p.Box(x, cut + 3, 1, 4, circuit ? 0x654330 : bridge ? 0x2a4765 : 0x522c43);
        }
        p.Frame(0, 4, Ink, Ink);
        p.Frame(1, 4, Brass, Umber);
        p.Frame(2, 4, Gold, Brass);
        for (int i = 0; i < 5; i++)
        {
            p.Box(w - 22 + i * 2, 3 + i, 2, 1, Brass);
            p.Box(w - 22 + i * 2, h - 4 - i, 2, 1, Brass);
        }
        if (circuit) CircuitBookArt.Seal(p,w-10,15);
        else p.Gem(w - 10, 15, 6, bridge);
        return p.Finish(circuit ? "TituloDelCircuito" : bridge ? "TituloDelPuente" : "TituloDelMundo");
    }

    // El cielo queda bajo el menú de dificultad, pausa y resultado. La zona
    // central oscura mantiene el contraste con los textos de ambos idiomas.
    private static Sprite Night(bool bridge = false, bool circuit = false)
    {
        const int w = 208, h = 246;
        var rng = new System.Random(528);
        Canvas p = new Canvas(w, h);
        for (int y = 0; y < h; y++)
        {
            int c = y < 17 ? 0x121328 : y < 38 ? 0x191a37 : y < 61 ? 0x21203e :
                y < 183 ? 0x211c35 : y < 207 ? 0x342749 : y < 221 ? 0x543550 : 0xa0524b;
            p.Box(0, y, w, 1, c);
        }
        for (int i = 0; i < 168; i++)
        {
            int x = rng.Next(7, w - 7), y = rng.Next(5, h - 8);
            if (y > 48 && y < 196 && x > 18 && x < w - 18) continue;
            p.Point(x, y, i % 7 == 0 ? 0xffe6b2 : 0x7173a8);
            if (i % 12 == 0)
            {
                p.Box(x - 1, y, 3, 1, 0x90a7d9);
                p.Box(x, y - 1, 1, 3, 0x90a7d9);
                p.Point(x, y, 0xfff4d9);
            }
        }
        // Media luna de ámbar.
        for (int y = -9; y <= 9; y++)
        for (int x = -9; x <= 9; x++)
        {
            int d = x * x + y * y;
            if (d <= 76 && (x - 4) * (x - 4) + (y + 3) * (y + 3) > 64)
                p.Point(164 + x, 24 + y, d > 49 ? Gold : Glint);
        }
        // Dos planos de riscos, seguidos por las almenas de la primera grieta.
        for (int x = 2; x < w - 2; x++)
        {
            int dx = Mathf.Min(Mathf.Abs(x - 37), Mathf.Abs(x - 184));
            int top = Mathf.Min(224, 198 + dx) + rng.Next(3);
            int cap = 206 + rng.Next(-2, 3);
            for (int y = top; y < h; y++)
            {
                bool lit = x < 37 || (x > 100 && x < 184);
                int color = y < cap ? (lit ? 0x999bd1 : 0x65618d) : (lit ? 0x484669 : 0x312f54);
                if (y > top + 7 + x % 8) color = 0x24233c;
                if (y > 226 - Mathf.Abs(x - w / 2) / 7 + rng.Next(2)) color = 0x131024;
                p.Point(x, y, color);
            }
        }
        for (int i = 0; i < 5; i++)
        {
            int x = 64 + 20 * i, top = i == 2 ? 206 : 216 + Mathf.Abs(i - 2) * 3;
            p.Box(x - 8, top, 17, h - top, Ink);
            for (int j = -8; j <= 8; j += 4) p.Box(x + j, top - 3, 2, 4, Ink);
            p.Box(x - 8, top + 1, 17, 1, 0x443047);
            p.Box(x - 1, top + 6, 3, 6, 0xb34c35);
            p.Box(x, top + 5, 1, 6, Gold);
            if (i != 4) p.Box(x + 7, top + 9, 6, 15, Ink);
        }
        if (bridge) DrawBridge(p, rng);
        p.Frame(0, 0, Ink, Ink);
        p.Frame(1, 2, Umber, Brass);
        p.Frame(3, 4, Brass, Umber);
        foreach (int x in new[] { 6, w - 7 })
        foreach (int y in new[] { 6, h - 7 }) p.Gem(x, y, 5, bridge);
        if (circuit)
        {
            // Constelación de pistas encendidas junto a las torres del tercer candado.
            for (int side=0;side<2;side++)
            {
                int x = side == 0 ? 13 : w-14;
                int inner = side == 0 ? 24 : w-25;
                p.Line(x,34,x,195,Brass);
                p.Line(x,34,inner,26,Gold);
                p.Line(inner,26,inner,16,Gold);
                p.Line(x,195,inner,208,Gold);
                p.Line(inner,208,inner,222,Gold);
                CircuitBookArt.Seal(p,inner,16);
                CircuitBookArt.Seal(p,inner,222);
                for (int i=0;i<5;i++) p.Gem(x,46+i*34,3);
            }
        }
        return p.Finish(circuit ? "ConstelacionDelCircuito" : bridge ? "BóvedaDeCeniza" : "NocheSobreLaTorre");
    }

    // Dos torres, arco de dovelas y reflejos en la lava. El dibujo se
    // concentra en las orillas para no tapar las opciones al traducirlas.
    private static void DrawBridge(Canvas p, System.Random rng)
    {
        const int w = 208;
        for (int y = 199; y < 246; y++)
            p.Box(0, y, w, 1, y < 207 ? 0x342749 : y < 215 ? 0x633247 :
                y < 223 ? 0xa13d35 : y < 232 ? 0xed662b : 0x782032);
        for (int i = 0; i < 120; i++)
            p.Box(rng.Next(5, w - 10), rng.Next(231, 244), rng.Next(2, 10), 1,
                i % 4 == 0 ? 0xffc154 : 0xd7401f);
        for (int i = 0; i < 64; i++)
            p.Point(rng.Next(9, w - 9), rng.Next(196, 230), i % 4 == 0 ? 0xffdd86 : 0xf07c38);

        for (int x = 0; x < w; x++)
        {
            int dx = Mathf.Abs(x - w / 2);
            int y = dx < 53 ? 218 + dx * dx / 114 : 246;
            p.Box(x, 211, 1, y - 211, Ink);
            if (dx < 53 && dx % 6 != 0) p.Box(x, y - 3, 1, 2, 0x71516a);
            if (dx >= 53 && dx % 14 < 11) p.Box(x, 218, 1, 13, 0x25213a);
        }
        p.Box(0, 210, w, 1, 0x97708b);
        for (int i = 7; i < w; i += 6) p.Box(i, 208, 3, 2, Ink);
        foreach (int x in new[] { 39, 169 })
        {
            p.Box(x - 7, 200, 15, 43, Ink);
            for (int k = -7; k < 8; k += 4) p.Box(x + k, 196, 3, 5, Ink);
            p.Box(x - 8, 201, 17, 2, 0x775476);
            p.Box(x - 1, 205, 3, 6, 0x3084af);
            p.Box(x, 205, 1, 4, 0x9cf9ff);
        }
        for (int i = 0; i < 5; i++)
        {
            int x = 25 + i * 18, y = 18 + rng.Next(14);
            p.Box(x - 1, y + 1, 3, 2, Ink);
            foreach (int side in new[] { -1, 1 })
                for (int d = 1; d <= 5; d++) p.Box(x + side*d, y - d/3, 1, 3 - d/2, Ink);
        }
    }
}
