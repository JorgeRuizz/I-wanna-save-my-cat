using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

/// <summary>Emojis de píxeles dibujados para los comentarios. Los índices
/// corresponden a los puntos Unicode de Codepoints.</summary>
internal static class ReviewEmojiArt
{
    internal static readonly int[] Codepoints = {
        0x1F92A, 0x270C, 0x1F914, 0x262F, 0x1F91E, 0x1F92D, 0x1F92B,
        0x2764, 0x1F60E, 0x1F420, 0x1F498, 0x1F607, 0x1F479, 0x1F31E, 0x1F407
    };

    private const int Cell = 20;
    private const int Columns = 8;
    private static readonly Color32 Ink = new Color32(55, 28, 69, 255);
    private static readonly Color32 Gold = new Color32(255, 195, 65, 255);
    private static readonly Color32 Shine = new Color32(255, 233, 140, 255);
    private static readonly Color32 Skin = new Color32(247, 174, 103, 255);
    private static readonly Color32 Red = new Color32(237, 64, 96, 255);
    private static readonly Color32 White = new Color32(255, 246, 226, 255);
    private static readonly Color32 Blue = new Color32(70, 176, 221, 255);

    internal static int IndexOf(int code)
    {
        for (int i = 0; i < Codepoints.Length; i++)
            if (Codepoints[i] == code) return i;
        return -1;
    }

    internal static TMP_SpriteAsset Create()
    {
        Texture2D atlas = new Texture2D(Columns * Cell, 2 * Cell, TextureFormat.RGBA32, false);
        atlas.name = "ReviewPixelEmoji";
        atlas.filterMode = FilterMode.Point;
        atlas.wrapMode = TextureWrapMode.Clamp;
        atlas.SetPixels32(new Color32[atlas.width * atlas.height]);

        TMP_SpriteAsset asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
        asset.name = "ReviewPixelEmoji";
        TMP_SpriteAsset sample = Resources.Load<TMP_SpriteAsset>("Sprite Assets/EmojiOne");
        Shader shader = Shader.Find("TextMeshPro/Sprite");
        if (sample != null && sample.material != null)
            asset.material = new Material(sample.material);
        else if (shader != null)
            asset.material = new Material(shader);
        if (asset.material == null)
        {
            Object.Destroy(atlas);
            Object.Destroy(asset);
            return null;
        }
        asset.material.mainTexture = atlas;
        asset.spriteSheet = atlas;

        // TMP 2.0.1 upgrades new assets on the first lookup. Initialize its legacy
        // list before that upgrade, then populate the modern glyph tables.
        asset.spriteInfoList = new System.Collections.Generic.List<TMP_Sprite>();
        asset.UpdateLookupTables();

        for (int i = 0; i < Codepoints.Length; i++)
        {
            int x = (i % Columns) * Cell;
            int y = (1 - i / Columns) * Cell;
            Painter p = new Painter(atlas, x, y);
            p.Draw(i);
            TMP_SpriteGlyph glyph = new TMP_SpriteGlyph((uint)i,
                new GlyphMetrics(Cell, Cell, 0, 17, Cell),
                new GlyphRect(x, y, Cell, Cell), 1f, 0);
            asset.spriteGlyphTable.Add(glyph);
            TMP_SpriteCharacter character = new TMP_SpriteCharacter((uint)Codepoints[i], glyph);
            character.name = Codepoints[i].ToString("x");
            asset.spriteCharacterTable.Add(character);
        }
        atlas.Apply(false, true);
        asset.UpdateLookupTables();
        return asset;
    }

    private sealed class Painter
    {
        private readonly Texture2D tex;
        private readonly int ox, oy;
        internal Painter(Texture2D tex, int x, int y) { this.tex = tex; ox = x; oy = y; }

        private void Pixel(int x, int y, Color32 c)
        {
            if (x >= 0 && x < Cell && y >= 0 && y < Cell)
                tex.SetPixel(ox + x, oy + Cell - 1 - y, c);
        }

        private void Box(int x, int y, int w, int h, Color32 c)
        {
            for (int j = y; j < y + h; j++)
                for (int i = x; i < x + w; i++) Pixel(i, j, c);
        }

        private void Oval(int x, int y, int rx, int ry, Color32 c)
        {
            for (int j = -ry; j <= ry; j++)
                for (int i = -rx; i <= rx; i++)
                    if (i * i * ry * ry + j * j * rx * rx <= rx * rx * ry * ry)
                        Pixel(x + i, y + j, c);
        }

        private void Line(int x, int y, int ex, int ey, Color32 c)
        {
            int dx = Mathf.Abs(ex - x), dy = -Mathf.Abs(ey - y);
            int sx = x < ex ? 1 : -1, sy = y < ey ? 1 : -1, e = dx + dy;
            while (true)
            {
                Pixel(x, y, c);
                if (x == ex && y == ey) return;
                int t = 2 * e;
                if (t >= dy) { e += dy; x += sx; }
                if (t <= dx) { e += dx; y += sy; }
            }
        }

        private void Face()
        {
            Oval(9, 10, 8, 8, Ink);
            Oval(9, 10, 7, 7, Gold);
            Line(5, 5, 10, 4, Shine);
        }

        private void Smile()
        {
            Line(5, 12, 8, 15, Ink);
            Line(8, 15, 12, 14, Ink);
            Line(12, 14, 14, 11, Ink);
        }

        private void Heart(Color32 color)
        {
            Oval(5, 7, 4, 4, Ink);
            Oval(13, 7, 4, 4, Ink);
            for (int y = 7; y <= 17; y++)
            {
                int d = (17 - y) * 4 / 5;
                for (int x = 9 - d; x <= 9 + d; x++) Pixel(x, y, Ink);
            }
            Oval(5, 7, 3, 3, color);
            Oval(13, 7, 3, 3, color);
            for (int y = 8; y <= 15; y++)
            {
                int d = (16 - y) * 4 / 5;
                for (int x = 9 - d; x <= 9 + d; x++) Pixel(x, y, color);
            }
            Line(3, 6, 5, 5, White);
        }

        private void Hand(bool crossed)
        {
            Box(5, 9, 10, 8, Ink);
            Box(6, 10, 8, 6, Skin);
            Line(6, 10, 3, 6, Ink);
            Line(7, 10, 4, 6, Skin);
            for (int i = 0; i < 3; i++)
            {
                Line(10 + i * 2, 10, 10 + i * 2, 8, Ink);
                Pixel(10 + i * 2, 10, Skin);
            }
            Line(7, 10, 5, 2, Ink);
            Line(8, 10, 6, 2, Skin);
            Line(10, 10, crossed ? 6 : 13, 1, Ink);
            Line(11, 10, crossed ? 7 : 14, 1, Skin);
        }

        internal void Draw(int index)
        {
            switch (index)
            {
                case 0: // cara alocada
                    Face(); Oval(6, 8, 2, 2, White); Pixel(6, 8, Ink);
                    Line(11, 8, 14, 9, Ink); Smile(); Box(10, 14, 3, 3, Red); break;
                case 1: Hand(false); break;
                case 2: // pensando
                    Face(); Line(5, 8, 8, 7, Ink); Pixel(12, 8, Ink);
                    Line(7, 13, 11, 13, Ink); Box(11, 15, 5, 3, Skin); break;
                case 3: // yin y yang
                    Oval(9, 10, 8, 8, Ink); Oval(9, 10, 7, 7, White);
                    Oval(6, 10, 4, 7, Ink); Oval(9, 6, 4, 3, Ink);
                    Oval(10, 13, 4, 3, White); Oval(9, 6, 1, 1, White);
                    Oval(10, 13, 1, 1, Ink); break;
                case 4: Hand(true); break;
                case 5: // mano sobre la boca
                    Face(); Pixel(6, 8, Ink); Pixel(12, 8, Ink);
                    Box(7, 12, 9, 5, Ink); Box(8, 12, 7, 4, Skin);
                    Line(8, 12, 13, 11, Skin); break;
                case 6: // silencio
                    Face(); Pixel(6, 8, Ink); Pixel(12, 8, Ink);
                    Line(6, 13, 12, 13, Ink); Box(9, 10, 3, 7, Skin);
                    Line(9, 10, 9, 16, Ink); break;
                case 7: Heart(Red); break;
                case 8: // gafas
                    Face(); Box(3, 7, 6, 4, Ink); Box(10, 7, 6, 4, Ink);
                    Line(8, 8, 11, 8, Ink); Line(5, 8, 7, 8, Blue);
                    Line(12, 8, 14, 8, Blue); Smile(); break;
                case 9: // pez tropical
                    Line(13, 10, 18, 5, Ink); Line(18, 5, 18, 15, Ink);
                    Line(18, 15, 13, 10, Ink); Box(15, 8, 3, 5, Gold);
                    Oval(8, 10, 7, 5, Ink); Oval(8, 10, 6, 4, Blue);
                    Box(8, 6, 2, 8, Gold); Pixel(4, 9, Ink); break;
                case 10:
                    Heart(Red); Line(2, 17, 17, 3, Ink);
                    Line(2, 16, 16, 3, Gold); Line(14, 3, 18, 3, Gold);
                    Line(18, 3, 18, 7, Gold); break;
                case 11:
                    Face(); Line(3, 3, 15, 3, Blue); Line(4, 2, 14, 2, Blue);
                    Line(5, 8, 7, 9, Ink); Line(11, 9, 14, 8, Ink); Smile(); break;
                case 12: // máscara de ogro
                    Oval(9, 10, 8, 8, Ink); Oval(9, 10, 7, 7, Red);
                    Line(3, 5, 3, 1, Ink); Line(3, 1, 7, 5, Gold);
                    Line(12, 5, 16, 1, Gold); Line(16, 1, 16, 6, Ink);
                    Line(4, 8, 8, 10, Ink); Line(11, 10, 15, 8, Ink);
                    Box(6, 13, 8, 3, Ink); Pixel(7, 13, White); Pixel(12, 13, White); break;
                case 13: // sol con rostro
                    for (int ray = 0; ray < 12; ray++)
                    {
                        float angle = ray * Mathf.PI / 6f;
                        int x1 = 9 + Mathf.RoundToInt(Mathf.Cos(angle) * 6f);
                        int y1 = 9 + Mathf.RoundToInt(Mathf.Sin(angle) * 6f);
                        int x2 = 9 + Mathf.RoundToInt(Mathf.Cos(angle) * 9f);
                        int y2 = 9 + Mathf.RoundToInt(Mathf.Sin(angle) * 9f);
                        Line(x1, y1, x2, y2, Ink);
                        Pixel(x2, y2, Gold);
                    }
                    Oval(9, 9, 6, 6, Ink); Oval(9, 9, 5, 5, Gold);
                    Pixel(7, 8, Ink); Pixel(11, 8, Ink);
                    Line(7, 11, 9, 12, Ink); Line(9, 12, 11, 11, Ink);
                    Pixel(6, 6, Shine); break;
                case 14: // coneja blanca
                    Oval(6, 5, 2, 5, Ink); Oval(6, 5, 1, 4, White);
                    Line(6, 3, 6, 7, Red);
                    Oval(10, 5, 2, 5, Ink); Oval(10, 5, 1, 4, White);
                    Line(10, 3, 10, 7, Red);
                    Oval(17, 13, 2, 3, Ink); Oval(17, 13, 1, 2, White);
                    Oval(11, 14, 6, 4, Ink); Oval(11, 13, 5, 4, White);
                    Oval(6, 11, 4, 4, Ink); Oval(6, 11, 3, 3, White);
                    Pixel(5, 10, Ink); Pixel(2, 12, Red);
                    Line(10, 17, 15, 17, Ink); break;
            }
        }
    }
}

