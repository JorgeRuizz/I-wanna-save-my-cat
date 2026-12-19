using UnityEngine;
using UnityEngine.UI;

/// <summary>Placas de píxel cortado para el menú y la tienda. El borde
/// conserva el tamaño de sus píxeles cuando el contenido se acomoda.</summary>
internal static class MedievalMenuArt
{
    private const int Size = 24;
    private const float PixelsPerUnit = 50f;
    private static readonly Vector4 Border = new Vector4(8f, 8f, 8f, 8f);

    internal static readonly Color Text = new Color32(245, 232, 211, 255);
    internal static readonly Color Muted = new Color32(199, 194, 209, 255);
    internal static readonly Color Gold = new Color32(250, 211, 131, 255);
    internal static readonly Color Neutral = new Color32(215, 210, 222, 255);
    internal static readonly Color Primary = new Color32(154, 216, 222, 255);
    internal static readonly Color Success = new Color32(158, 222, 167, 255);
    internal static readonly Color Danger = new Color32(244, 161, 151, 255);
    internal static readonly Color Magic = new Color32(211, 174, 245, 255);

    private static Sprite panel;
    private static Sprite header;
    private static Sprite button;
    private static Sprite slot;
    private static Sprite magicPanel;
    private static Sprite magicHeader;
    private static Sprite speech;

    internal static Sprite Panel => panel ?? (panel = Frame("MedievalPanel",
        0x0B0812, 0x382934, 0x99734E, 0x211723, 0x51414F, 0x211B2C, 0xE0AD69));

    internal static Sprite Header => header ?? (header = Frame("MedievalHeader",
        0x110A14, 0x502F28, 0xAF7D49, 0x322129, 0x654635, 0x392832, 0xF2BE75));

    internal static Sprite Button => button ?? (button = Frame("MedievalButton",
        0x0D0B12, 0x443944, 0x9D8C8B, 0x241C2B, 0x605363, 0x403343, 0xD6BD99));

    internal static Sprite Slot => slot ?? (slot = Frame("MedievalSlot",
        0x0C0A15, 0x342932, 0x6D5357, 0x15121E, 0x453B50, 0x2A2338, 0x9F7F74));

    internal static Sprite MagicPanel => magicPanel ?? (magicPanel = Frame("MedievalMagicPanel",
        0x090612, 0x372248, 0x9063B3, 0x241631, 0x4B3260, 0x1B1227, 0xCDADF0));

    internal static Sprite MagicHeader => magicHeader ?? (magicHeader = Frame("MedievalMagicHeader",
        0x10091B, 0x442857, 0x9D6BC9, 0x2C1A39, 0x684084, 0x3C2350, 0xDFB7FA));

    internal static Sprite Speech => speech ?? (speech = BuildSpeechFrame());

    internal static void Style(Image image, Sprite sprite, Color color)
    {
        if (image == null) return;
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.preserveAspect = false;
        image.color = color;
    }

    private static Sprite Frame(string name, int outline, int rim, int metal,
        int bevelShadow, int bevelLight, int face, int stud)
    {
        Color32[] pixels = new Color32[Size * Size];
        Inset(pixels, 0, 4, Rgb(outline));
        Inset(pixels, 1, 3, Rgb(rim));
        Inset(pixels, 2, 2, Rgb(metal));
        Inset(pixels, 3, 1, Rgb(bevelShadow));
        Inset(pixels, 4, 1, Rgb(bevelLight));
        Inset(pixels, 5, 1, Rgb(face));

        // Los remaches y la primera luz del bisel quedan dentro de cada esquina.
        Color32 highlight = Rgb(stud);
        Plot(pixels, 4, 4, highlight);
        Plot(pixels, Size - 5, 4, highlight);
        Plot(pixels, 4, Size - 5, highlight);
        Plot(pixels, Size - 5, Size - 5, highlight);

        Color32 lower = Rgb(bevelShadow);
        for (int x = 6; x < Size - 6; x++) Plot(pixels, x, 4, lower);

        return CreateSprite(name, pixels, PixelsPerUnit);
    }

    private static Sprite BuildSpeechFrame()
    {
        Color32[] pixels = new Color32[Size * Size];
        Inset(pixels, 0, 7, Rgb(0x080611));
        Inset(pixels, 2, 5, Rgb(0x4A3D50));
        Inset(pixels, 3, 3, Rgb(0xC8BAC9));
        Inset(pixels, 5, 2, Rgb(0x4A3656));
        Inset(pixels, 6, 1, Rgb(0x20172B));

        // Piezas de dos píxeles dentro de la parte fija de cada esquina.
        int near = 5;
        int far = Size - 7;
        DrawSpeechRivet(pixels, near, near);
        DrawSpeechRivet(pixels, far, near);
        DrawSpeechRivet(pixels, near, far);
        DrawSpeechRivet(pixels, far, far);

        return CreateSprite("MedievalSpeech", pixels, 40f);
    }

    private static void DrawSpeechRivet(Color32[] pixels, int x, int y)
    {
        Color32 baseTint = Rgb(0x756684);
        Color32 shine = Rgb(0xFFF2DB);
        Plot(pixels, x, y, baseTint);
        Plot(pixels, x + 1, y, baseTint);
        Plot(pixels, x, y + 1, shine);
        Plot(pixels, x + 1, y + 1, shine);
    }

    private static Sprite CreateSprite(string name, Color32[] pixels, float pixelsPerUnit)
    {
        Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            name = name,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, Size, Size),
            new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect, Border);
        sprite.name = name;
        return sprite;
    }

    private static void Inset(Color32[] pixels, int offset, int corner, Color32 color)
    {
        int end = Size - 1 - offset;
        for (int y = offset; y <= end; y++)
        {
            int dy = Mathf.Min(y - offset, end - y);
            for (int x = offset; x <= end; x++)
            {
                int dx = Mathf.Min(x - offset, end - x);
                if (dx + dy >= corner) Plot(pixels, x, y, color);
            }
        }
    }

    private static void Plot(Color32[] pixels, int x, int y, Color32 color)
    {
        pixels[y * Size + x] = color;
    }

    private static Color32 Rgb(int value)
    {
        return new Color32((byte)(value >> 16), (byte)(value >> 8), (byte)value, 255);
    }
}
