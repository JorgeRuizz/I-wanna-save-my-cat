using System.Collections.Generic;
using UnityEngine;

/// <summary>Carátulas del librero, del objeto en el suelo y de las fichas
/// del archivo. Todas conservan el mismo tamaño, pivote y escala.</summary>
public static class AbilityBookCoverFactory
{
    private const int Width = 72;
    private const int Height = 96;

    private static readonly Dictionary<int, Sprite> CenterLavaCovers = new Dictionary<int, Sprite>();
    private static Sprite ashBridgeCover;
    private static Sprite medkitCover;
    private static Sprite orbitCover;
    private static Sprite circuitCover;

    private static readonly Color LeatherDark = new Color(0.12f, 0.07f, 0.06f);
    private static readonly Color Gold = new Color(0.78f, 0.58f, 0.22f);
    private static readonly Color LavaDeep = new Color(0.29f, 0.07f, 0.05f);
    private static readonly Color LavaMid = new Color(0.56f, 0.16f, 0.05f);
    private static readonly Color LavaHot = new Color(0.94f, 0.42f, 0.09f);
    private static readonly Color LavaGlow = new Color(1f, 0.66f, 0.20f);

    public static Sprite ForGame(int index, int floor, Sprite centerSprite)
    {
        switch (index)
        {
            case 0:
                Sprite cached;
                if (!CenterLavaCovers.TryGetValue(floor, out cached))
                {
                    cached = BuildCenterAndLava(centerSprite);
                    CenterLavaCovers[floor] = cached;
                }
                return cached;

            case 1:
                if (ashBridgeCover == null) ashBridgeCover = BuildAshBridge();
                return ashBridgeCover;

            case 3:
                if (medkitCover == null) medkitCover = BuildMedkit();
                return medkitCover;

            case 2:
                if (circuitCover == null) circuitCover = BuildCircuit();
                return circuitCover;

            default:
                if (orbitCover == null) orbitCover = BuildOrbit();
                return orbitCover;
        }
    }

    private static Texture2D NewCover(Color leather, Color light)
    {
        Texture2D tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int y = 3; y < Height - 3; y++)
        {
            for (int x = 5; x < Width - 3; x++)
            {
                bool spine = x < 13;
                int edge = Mathf.Min(Mathf.Min(x - 5, y - 3), Mathf.Min(Width - 4 - x, Height - 4 - y));
                Color color = spine ? LeatherDark : leather;
                if (edge == 0) color = LeatherDark;
                else if (edge == 1 || edge == 2) color = Gold;
                else if (!spine && x == 14) color = light;

                tex.SetPixel(x, y, color);
            }
        }

        // Costura corta en el lomo: una marca de libro visible incluso en
        // la miniatura que aparece en la ficha.
        for (int y = 14; y < Height - 12; y += 12)
            for (int x = 8; x <= 10; x++) tex.SetPixel(x, y, Gold);

        return tex;
    }

    // Latón sobre cuero berenjena. Cada punto de la tapa ocupa 2×2 píxeles
    // en el sprite final. El círculo negro aloja el Centro que corresponde
    // al piso y el candado rojo identifica el primer desafío.
    private static Sprite worldBinding;
    private static readonly string[] WorldArt =
    {
        "....................................",
        "...oooooooooooooooooooooooooooooo...",
        "..o57777aaaaa57o777777777o75aaaaao..",
        "..o7976oa7a657oOOooOoOooOOo756a77o..",
        "..o8765oa9o57o66o76oao67o66o75o97o..",
        "..o5555oa657oooo7559a9557oooo7567o..",
        "..oLNIoNa57oJJJJJo9iwiaoJJNJJo756o..",
        "..oLNIoN57oJJJJJo669a966oJNJJJo75o..",
        "..oLNIoN7ooJJJJJJoo8a8ooJJNJJJoo7o..",
        "..oLNIoNo6oJ3JJooaaao999ooNJ3Jo6oo..",
        "..o7976oO6o4w3oaa555555599o4w3o6Ko..",
        "..o8765oO6oJ3oa55ooooooo559o3Jo6Ko..",
        "..o5555oO6oooa5ooooooooooo57ooo6Ko..",
        "..oLNIoNO6ooa5ooooooooooooo57oo6Ko..",
        "..oLLIoNO6oa5ooooooooooooooo57o6Ko..",
        "..oLNIoNO6oa5ooooooooooooooo57o6Ko..",
        "..oLNIoNOoa5ooooooooooooooooo57oKo..",
        "..oLIIoNOoo5ooooooooooooooooo5ooKo..",
        "..oLNIoNOo7ooooooooooooooooooo7oKo..",
        "..oLNIoNOoaoooooooooooooooooooaoKo..",
        "..oLNIoNOo7ooooooooooooooooooo7oKo..",
        "..oLNIoNOoo5ooooooooooooooooo5ooKo..",
        "..o7976oOo95ooooooooooooooooo56oKo..",
        "..o8765oO6o95ooooooooooooooo56o6Ko..",
        "..o5555oO6o95ooooooooooooooo56o6Ko..",
        "..oLNIoNO6oo95ooooooooooooo56oo6Ko..",
        "..oLLIoNO6ooo75ooooooooooo56ooo6Ko..",
        "..oLNIoNO6oJoo755ooooooo556ooJo6Ko..",
        "..oLNIoNO6oJJoo77oiia97o66ooJJo6Ko..",
        "..oLIIoNO6oNNNNooiao6o87ooNNNNo6Ko..",
        "..oLNIoNO6oJJ5JJoa7ooo76oJ5JJJo6Ko..",
        "..oLNIoNO6oJJJJJoa7oJo76oJNJJ5o6Ko..",
        "..oLNIoNO6oJJ9JoaaaaaaaaaoNfJJo6Ko..",
        "..oLNIoNO6oJJJfoattttttt9oNrJJo6Ko..",
        "..o7976oO6orJ7ro9ttrorrt7oNrJro6Ko..",
        "..o8765oO6ofrrfo9rtooorr7offrfo6Ko..",
        "..o5555oO6o9ff9o9rrooorr7oftffo6Ko..",
        "..oLNIoNo6ofaaao7rrrorrr7oa9aao6oo..",
        "..oLNIoN7oorttfo7RrrotrR7otrffoo7o..",
        "..oLNIoN57oJJrRo776666667oRrJJo75o..",
        "..oLNIoNa57oJJRRooo9a9oooRRJJo756o..",
        "..oLNIoNa657ooooooooaoooooooo7567o..",
        "..o7976oa9o57o6666667666666o75o97o..",
        "..o8765oa7a657oOOOOOOOOOOOo756a77o..",
        "..o5555oa777657oKKKKKKKKKo7567777o..",
        "..o555555555555555555555555555555o..",
        "...oooooooooooooooooooooooooooooo...",
        "....................................",
    };

    private static Sprite BuildCenterAndLava(Sprite centerSprite)
    {
        if (worldBinding == null)
            worldBinding = AbilityHudArt.Render("PesoDelMundo", WorldArt, readable: true);

        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Width, Height);
        tex.wrapMode = TextureWrapMode.Clamp;
        DrawSprite(tex, worldBinding, 0, 0, Width / 2, Height / 2);
        DrawSprite(tex, centerSprite, 10, 18, 21, 21);
        return Finish(tex);
    }

    // El mismo cuero y los mismos cantos que el primer tomo. En el lugar
    // del planeta, un puente de piedra sobre lava y los tres sellos de la clave.
    private static Sprite BuildAshBridge()
    {
        string[] bridge =
        {
            "JJJJJJJ", "JcJJnJJcJ", "JnwJJwjJJwn", "JcJJnJJnJJcJJ",
            "1J1JJJJJJJJJ1J1", "333JJJJJJJJJ333", "121JJJJJJJJJ121",
            "1n13333333331n1", "1B13222222231B1", "1O11111111111O1",
            "J11111ooroo11111J", "J111oRrftfRRo111J", "J11oRrfkafrRo11J",
            "o11rRfkaaafRr11o", "RfrrftkfftkfrrR", "ffkaafttrfaaf",
            "9aatf9ffa99", "rfaaaaafr", "rffrRrf"
        };
        return BuildInlay(bridge, false);
    }

    private static Sprite BuildInlay(string[] motif, bool circuit)
    {
        string[] binding = (string[])WorldArt.Clone();
        for (int row = 0; row < motif.Length; row++)
        {
            string inlay = motif[row];
            int x = 20 - inlay.Length / 2;
            binding[row + 11] = binding[row + 11].Remove(x, inlay.Length).Insert(x, inlay);
        }
        for (int y = 33; y <= 38; y++)
        {
            string enamel = binding[y].Substring(17, 7);
            enamel = circuit ? enamel.Replace('t', 'i').Replace('r', 'a').Replace('R', '8')
                : enamel.Replace('t', 'n').Replace('r', 'c').Replace('R', 'B');
            binding[y] = binding[y].Remove(17, 7).Insert(17, enamel);
        }
        Sprite stamp = AbilityHudArt.Render(circuit ? "CircuitoDeLaClave" : "PuenteDeCeniza", binding, readable: true);
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Width, Height);
        tex.wrapMode = TextureWrapMode.Clamp;
        DrawSprite(tex, stamp, 0, 0, Width / 2, Height / 2);
        return Finish(tex);
    }

    /// <summary>La portada del cuarto minijuego: una cruz blanca sobre
    /// cuero rojo.
    ///
    /// DELIBERADAMENTE SIMPLE. El cuarto libro está de paso —no pertenece a
    /// este piso— y una portada tan trabajada como las otras tres le daría
    /// un peso que todavía no tiene. Lo único que hace falta es que NO se
    /// confunda con las demás: antes caía en el `default` y salía con la
    /// portada de la torre, o sea dos libros idénticos en el mismo piso.</summary>
    private static Sprite BuildMedkit()
    {
        Texture2D tex = NewCover(new Color(0.34f, 0.10f, 0.12f),
            new Color(0.62f, 0.20f, 0.22f));

        Color white = new Color(0.96f, 0.96f, 0.98f);

        // La misma cruz griega del botiquín: brazos iguales, que es lo que
        // la vuelve reconocible (ver `MedkitSpriteFactory`).
        for (int y = 40; y <= 58; y++)
        {
            for (int x = 30; x <= 44; x++)
            {
                bool vertical = x >= 34 && x <= 40;
                bool horizontal = y >= 45 && y <= 53;
                if (!vertical && !horizontal) continue;

                tex.SetPixel(x, y, white);
            }
        }

        return Finish(tex);
    }

    private static Sprite BuildOrbit()
    {
        Texture2D tex = NewCover(new Color(0.16f, 0.13f, 0.27f), new Color(0.34f, 0.25f, 0.48f));

        // Órbita elíptica pixelada alrededor del núcleo.
        DrawEllipseRing(tex, 37, 49, 20, 25, new Color(0.57f, 0.43f, 0.81f), 2);
        DrawEllipseRing(tex, 37, 49, 14, 19, Gold, 1);
        DrawOrb(tex, 37, 49, 9, new Color(0.16f, 0.58f, 0.88f), new Color(0.42f, 0.88f, 1f));

        // Tres fragmentos orbitando el núcleo.
        DrawDiamond(tex, 20, 62, 3, new Color(0.85f, 0.72f, 1f));
        DrawDiamond(tex, 54, 54, 3, LavaGlow);
        DrawDiamond(tex, 44, 29, 3, new Color(0.72f, 0.89f, 1f));

        return Finish(tex);
    }

    private static Sprite BuildCircuit()
    {
        return BuildInlay(new[]
        {
            "JJ9a9JJ", "JJ9aia9JJ", "JJJJ9a9JJJJ", "JJJJJJiJJJJJJ",
            "JJJJJJ9a9JJJJJJ", "J9a999aia999a9J", "JaiJJJJJJJJJiaJ",
            "J9aJJ9aaaa9Ja9J", "JJiJJaJJJJaJiJJ", "J9a9JaJwJJa9a9J",
            "JaiaJaJJJJaia9J", "J9a9JaJJJa9JaJJ", "JJaJJaJJJJJJaJJ",
            "JJa9ai9JJJ9aiJJ", "JJJJ9a9JJJ9a9JJ", "JJJJJ9aaaaJJJ",
            "JJJJ9aiJJJJ", "JJJ9a9JJJ", "JJ9a9JJ"
        }, true);
    }

    private static void DrawSprite(Texture2D target, Sprite sprite, int left, int bottom, int width, int height)
    {
        if (sprite == null || sprite.texture == null) return;

        Rect rect = sprite.textureRect;
        int sourceWidth = Mathf.RoundToInt(rect.width);
        int sourceHeight = Mathf.RoundToInt(rect.height);
        Color[] pixels = sprite.texture.GetPixels(
            Mathf.RoundToInt(rect.x), Mathf.RoundToInt(rect.y), sourceWidth, sourceHeight);

        for (int y = 0; y < height; y++)
        {
            int sourceY = Mathf.Clamp(Mathf.FloorToInt((y + 0.5f) * sourceHeight / height), 0, sourceHeight - 1);
            for (int x = 0; x < width; x++)
            {
                int sourceX = Mathf.Clamp(Mathf.FloorToInt((x + 0.5f) * sourceWidth / width), 0, sourceWidth - 1);
                Color color = pixels[sourceY * sourceWidth + sourceX];
                if (color.a > 0.05f) Rect(target, 2 * (left + x), 2 * (bottom + y), 2, 2, color);
            }
        }
    }

    private static void DrawEllipseRing(Texture2D tex, int cx, int cy, int rx, int ry, Color color, int thickness)
    {
        for (int y = cy - ry; y <= cy + ry; y++)
        {
            for (int x = cx - rx; x <= cx + rx; x++)
            {
                float nx = (x - cx) / (float)rx;
                float ny = (y - cy) / (float)ry;
                float outer = nx * nx + ny * ny;
                if (outer > 1f) continue;

                float innerX = Mathf.Max(1, rx - thickness);
                float innerY = Mathf.Max(1, ry - thickness);
                float ix = (x - cx) / innerX;
                float iy = (y - cy) / innerY;
                if (ix * ix + iy * iy >= 1f) Plot(tex, x, y, color);
            }
        }
    }

    private static void DrawOrb(Texture2D tex, int cx, int cy, int radius, Color baseColor, Color highlight)
    {
        for (int y = cy - radius; y <= cy + radius; y++)
        {
            for (int x = cx - radius; x <= cx + radius; x++)
            {
                int dx = x - cx;
                int dy = y - cy;
                int d2 = dx * dx + dy * dy;
                if (d2 > radius * radius) continue;

                Plot(tex, x, y, d2 > (radius - 2) * (radius - 2) ? LeatherDark : baseColor);
            }
        }

        Rect(tex, cx - 4, cy + 3, 4, 2, highlight);
        Plot(tex, cx - 5, cy + 2, highlight);
    }

    private static void DrawDiamond(Texture2D tex, int cx, int cy, int radius, Color color)
    {
        for (int y = -radius; y <= radius; y++)
        {
            int width = radius - Mathf.Abs(y);
            for (int x = -width; x <= width; x++) Plot(tex, cx + x, cy + y, color);
        }
    }

    private static void Rect(Texture2D tex, int x, int y, int width, int height, Color color)
    {
        for (int py = y; py < y + height; py++)
            for (int px = x; px < x + width; px++) Plot(tex, px, py, color);
    }

    private static void Plot(Texture2D tex, int x, int y, Color color)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height) return;
        tex.SetPixel(x, y, color);
    }

    private static Sprite Finish(Texture2D tex)
    {
        tex.Apply(false, false);
        return Sprite.Create(tex, new Rect(0, 0, Width, Height), new Vector2(0.5f, 0.5f), 16f);
    }
}
