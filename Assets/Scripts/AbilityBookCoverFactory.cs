using System.Collections.Generic;
using UnityEngine;

/// <summary>Carátulas pixel art de los tres desafíos del libro. La primera
/// usa el sprite real del Centro de Energía junto a un pozo de lava dibujado
/// con la paleta de LavaSpriteFactory. Las otras dos son conceptos temporales
/// hasta que se definan sus minijuegos.</summary>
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
    private static readonly Color Leather = new Color(0.27f, 0.15f, 0.10f);
    private static readonly Color LeatherLight = new Color(0.39f, 0.22f, 0.13f);
    private static readonly Color Gold = new Color(0.78f, 0.58f, 0.22f);
    private static readonly Color Page = new Color(0.85f, 0.77f, 0.60f);
    private static readonly Color Void = new Color(0.06f, 0.07f, 0.12f);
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

    private static Sprite BuildCenterAndLava(Sprite centerSprite)
    {
        Texture2D tex = NewCover(Leather, LeatherLight);

        // El planeta sale del mismo sprite que usa el Centro de Energía en
        // este piso, no de una ilustración aproximada.
        DrawSprite(tex, centerSprite, 17, 48, 30, 30);

        // Un hueco oscuro con borde de roca y brillo incandescente, colocado
        // cerca del Centro como en la escena solicitada.
        DrawLavaHole(tex, 51, 28, 12, 15);

        // Dos chispas separan visualmente el pozo del borde de la carátula.
        Plot(tex, 46, 44, LavaGlow);
        Plot(tex, 47, 57, Gold);

        return Finish(tex);
    }

    private static Sprite BuildAshBridge()
    {
        Texture2D tex = NewCover(new Color(0.22f, 0.23f, 0.27f), new Color(0.43f, 0.45f, 0.48f));

        // Canal de lava y sus grietas.
        Rect(tex, 17, 34, 42, 15, LavaDeep);
        Rect(tex, 19, 35, 38, 3, LavaMid);
        for (int x = 20; x < 57; x += 8)
        {
            Plot(tex, x, 39 + (x % 3), LavaHot);
            Plot(tex, x + 2, 43 - (x % 2), LavaGlow);
        }

        // Losas del puente, con juntas desplazadas para que se lean como una
        // pasarela frágil y no como una barra lisa.
        Rect(tex, 19, 48, 38, 7, new Color(0.53f, 0.55f, 0.57f));
        Rect(tex, 22, 55, 32, 3, new Color(0.33f, 0.35f, 0.38f));
        Rect(tex, 24, 51, 1, 4, LeatherDark);
        Rect(tex, 38, 48, 1, 7, LeatherDark);
        Rect(tex, 50, 51, 1, 4, LeatherDark);
        Plot(tex, 34, 60, Gold);
        Plot(tex, 39, 62, LavaGlow);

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
        Texture2D tex = NewCover(new Color(0.16f, 0.18f, 0.27f),
            new Color(0.34f, 0.37f, 0.52f));
        Color stone = new Color(0.45f, 0.50f, 0.61f);
        Color line = new Color(1f, 0.78f, 0.31f);

        // Tablero de losas y circuito pixelado, siguiendo la paleta del
        // calabozo. El trazo dobla por celdas y visita cinco nodos.
        for (int x = 21; x <= 53; x += 8)
            Rect(tex, x, 31, 1, 36, stone);
        for (int y = 31; y <= 67; y += 8)
            Rect(tex, 21, y, 33, 1, stone);
        Rect(tex, 25, 58, 1, 1, line);
        Rect(tex, 25, 42, 13, 1, line);
        Rect(tex, 37, 42, 1, 17, line);
        Rect(tex, 37, 58, 9, 1, line);
        Rect(tex, 45, 42, 1, 17, line);
        Rect(tex, 45, 42, 5, 1, line);
        Plot(tex, 25, 58, new Color(1f, 0.94f, 0.66f));
        Plot(tex, 25, 42, new Color(1f, 0.94f, 0.66f));
        Plot(tex, 37, 42, new Color(1f, 0.94f, 0.66f));
        Plot(tex, 45, 58, new Color(1f, 0.94f, 0.66f));
        Plot(tex, 49, 42, new Color(1f, 0.94f, 0.66f));
        return Finish(tex);
    }

    private static void DrawLavaHole(Texture2D tex, int cx, int cy, int rx, int ry)
    {
        for (int y = cy - ry; y <= cy + ry; y++)
        {
            for (int x = cx - rx; x <= cx + rx; x++)
            {
                float nx = (x - cx) / (float)rx;
                float ny = (y - cy) / (float)ry;
                float distance = nx * nx + ny * ny;
                float roughness = Mathf.Abs((x * 17 + y * 31) % 7) * 0.015f;

                if (distance > 1f + roughness) continue;
                if (distance > 0.72f) Plot(tex, x, y, LeatherDark);
                else if (distance > 0.48f) Plot(tex, x, y, LavaMid);
                else Plot(tex, x, y, LavaDeep);
            }
        }

        // Grietas cálidas hacia el centro: a este tamaño el borde naranja por
        // sí solo podría parecer una insignia; las vetas lo convierten en lava.
        for (int i = 0; i < 5; i++)
        {
            int x = cx - 5 + i * 2;
            int y = cy + (i % 2 == 0 ? 1 : -1);
            Plot(tex, x, y, i % 2 == 0 ? LavaHot : LavaGlow);
            Plot(tex, x + 1, y - 2, LavaMid);
        }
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
            int sourceY = Mathf.Clamp(Mathf.FloorToInt(y / (float)height * sourceHeight), 0, sourceHeight - 1);
            for (int x = 0; x < width; x++)
            {
                int sourceX = Mathf.Clamp(Mathf.FloorToInt(x / (float)width * sourceWidth), 0, sourceWidth - 1);
                Color color = pixels[sourceY * sourceWidth + sourceX];
                if (color.a > 0.05f) Plot(target, left + x, bottom + y, color);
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
