using UnityEngine;

/// <summary>
/// Arte procedural para el cofre gratuito que aparece al superar una ronda
/// máxima. Su lienzo es exactamente una losa (32x32 px a 32 PPU) y el dibujo
/// llena casi toda esa superficie. La cubierta de cuero, las páginas claras y
/// los filetes dorados retoman la paleta de los libros de conocimiento; el
/// cuerpo ancho, la tapa separada y la cerradura conservan una silueta clara
/// de cofre.
/// </summary>
public static class ArcaneChestSpriteFactory
{
    private const int W = 32;
    private const int H = 32;
    private const float PixelsPerUnit = 32f;
    private const int FrameCount = 4;

    private static readonly Color Outline = new Color(0.07f, 0.05f, 0.06f);
    private static readonly Color Leather = new Color(0.21f, 0.13f, 0.09f);
    private static readonly Color LeatherDark = new Color(0.13f, 0.08f, 0.06f);
    private static readonly Color LeatherLight = new Color(0.34f, 0.22f, 0.14f);
    private static readonly Color Gilt = new Color(0.62f, 0.47f, 0.18f);
    private static readonly Color GiltBright = new Color(0.82f, 0.66f, 0.28f);
    private static readonly Color Paper = new Color(0.90f, 0.85f, 0.72f);
    private static readonly Color PaperShade = new Color(0.72f, 0.66f, 0.54f);
    private static readonly Color Rune = new Color(0.38f, 0.78f, 0.82f);
    private static readonly Color LockDark = new Color(0.12f, 0.10f, 0.10f);

    private static Sprite[] frames;

    public static Sprite[] Frames => frames ?? (frames = BuildFrames());

    private static Sprite[] BuildFrames()
    {
        Sprite[] result = new Sprite[FrameCount];
        for (int i = 0; i < result.Length; i++)
            result[i] = BuildFrame(i / (float)(result.Length - 1));
        return result;
    }

    private static Sprite BuildFrame(float openness)
    {
        Color[] pixels = new Color[W * H];

        // Caja profunda y ancha: ocupa casi el ancho completo de la losa.
        DrawBox(pixels);

        // La tapa se separa hacia arriba al abrirse, sin salir del lienzo.
        int lidOffset = Mathf.RoundToInt(openness * 4f);
        DrawLid(pixels, lidOffset);
        DrawLock(pixels, openness);
        DrawOutline(pixels);

        Texture2D texture = new Texture2D(W, H, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, W, H),
            new Vector2(0.5f, 0.5f), PixelsPerUnit);
    }

    private static void DrawBox(Color[] pixels)
    {
        // Frente del arcón, del suelo hasta la unión con la tapa.
        for (int y = 2; y <= 17; y++)
        {
            for (int x = 2; x <= 29; x++)
            {
                Color color = Leather;
                if (x <= 4 || x >= 27) color = LeatherDark;
                else if (y <= 4) color = LeatherDark;
                else if (y >= 15) color = LeatherLight;
                Put(pixels, x, y, color);
            }
        }

        // Cantos de hojas visibles bajo la tapa, como un guiño al diseño de
        // los libros, encajados en el arcón en lugar de flotar sobre él.
        for (int y = 7; y <= 13; y++)
        {
            Put(pixels, 5, y, PaperShade);
            Put(pixels, 6, y, Paper);
            if (y % 3 == 0) Put(pixels, 5, y, Paper);
            Put(pixels, 25, y, Paper);
            Put(pixels, 26, y, PaperShade);
            if (y % 3 == 0) Put(pixels, 26, y, Paper);
        }

        // Panel central de cuero y remaches.
        for (int x = 8; x <= 23; x++)
        {
            Put(pixels, x, 4, Gilt);
            Put(pixels, x, 5, LeatherDark);
            Put(pixels, x, 14, LeatherDark);
            Put(pixels, x, 15, Gilt);
        }
        Put(pixels, 4, 9, GiltBright);
        Put(pixels, 27, 9, GiltBright);
        Put(pixels, 4, 12, Gilt);
        Put(pixels, 27, 12, Gilt);

        // Patas cortas para apoyar visualmente el arcón en el piso.
        for (int x = 4; x <= 7; x++) Put(pixels, x, 1, LeatherDark);
        for (int x = 24; x <= 27; x++) Put(pixels, x, 1, LeatherDark);
    }

    private static void DrawLid(Color[] pixels, int offset)
    {
        int bottom = 15 + offset;
        int top = 26 + offset;

        // Tapa escalonada, con borde metálico dorado y centro de cuero.
        for (int y = bottom; y <= top; y++)
        {
            int inset = y >= top - 1 ? 5 : (y >= top - 3 ? 3 : 2);
            for (int x = inset; x < W - inset; x++)
            {
                bool trim = y == bottom || y == top || x == inset || x == W - inset - 1;
                Color color = trim ? Gilt : Leather;
                if (!trim && (x == 5 || x == 26)) color = LeatherLight;
                Put(pixels, x, y, color);
            }
        }

        // Lomo central y pequeñas runas grabadas en la cubierta.
        for (int y = bottom + 2; y <= top - 2; y++) Put(pixels, 15, y, LeatherDark);
        for (int y = bottom + 2; y <= top - 2; y++) Put(pixels, 16, y, GiltBright);
        Put(pixels, 9, bottom + 5, Rune);
        Put(pixels, 10, bottom + 6, Rune);
        Put(pixels, 11, bottom + 7, GiltBright);
        Put(pixels, 21, bottom + 5, Rune);
        Put(pixels, 20, bottom + 6, Rune);
        Put(pixels, 19, bottom + 7, GiltBright);
    }

    private static void DrawLock(Color[] pixels, float openness)
    {
        // Broche al centro de la unión; al abrirse deja ver el resplandor de
        // las páginas guardadas dentro.
        Color inset = openness > 0.01f ? Rune : LockDark;
        for (int y = 11; y <= 18; y++)
        {
            for (int x = 13; x <= 18; x++) Put(pixels, x, y, Gilt);
        }
        for (int y = 12; y <= 17; y++)
        {
            for (int x = 14; x <= 17; x++) Put(pixels, x, y, inset);
        }

        if (openness > 0.01f)
        {
            Put(pixels, 15, 14, Paper);
            Put(pixels, 16, 14, Paper);
            Put(pixels, 15, 15, PaperShade);
            Put(pixels, 16, 15, PaperShade);
        }
        else
        {
            Put(pixels, 15, 15, GiltBright);
            Put(pixels, 16, 15, GiltBright);
            Put(pixels, 15, 13, GiltBright);
            Put(pixels, 16, 13, GiltBright);
        }
    }

    private static void DrawOutline(Color[] pixels)
    {
        Color[] source = (Color[])pixels.Clone();
        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                if (source[y * W + x].a > 0f) continue;
                if (Solid(source, x + 1, y) || Solid(source, x - 1, y)
                    || Solid(source, x, y + 1) || Solid(source, x, y - 1))
                    Put(pixels, x, y, Outline);
            }
        }
    }

    private static bool Solid(Color[] pixels, int x, int y)
    {
        return x >= 0 && x < W && y >= 0 && y < H && pixels[y * W + x].a > 0f;
    }

    private static void Put(Color[] pixels, int x, int y, Color color)
    {
        if (x < 0 || x >= W || y < 0 || y >= H) return;
        pixels[y * W + x] = color;
    }
}
