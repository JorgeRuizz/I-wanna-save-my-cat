using UnityEngine;

/// <summary>
/// Rejas pixel art generadas por código para las prisiones de gatos. La celda
/// visible mide 1 x 2 unidades: lienzo vertical de 32 x 64 a 32 PPU. Los
/// barrotes oscuros y gruesos conservan transparencia para que el gato siga
/// leyéndose detrás de ellos.
/// </summary>
public static class CageSpriteFactory
{
    private const int Width = 32;
    private const int Height = 64;

    private static readonly Color BarColor = new Color(0.24f, 0.22f, 0.34f);
    private static readonly Color BarShade = new Color(0.10f, 0.09f, 0.18f);
    private static readonly Color BarHighlight = new Color(0.38f, 0.31f, 0.50f);
    private static readonly Color SpellColor = new Color(0.68f, 0.34f, 1f, 0.82f);
    private static readonly Color SpellShade = new Color(0.33f, 0.12f, 0.58f, 0.9f);

    private static Sprite[] damageStates;
    private static Sprite barPieceSprite;

    public static Sprite[] DamageStates => damageStates ?? (damageStates = new[] { Build(0), Build(1), Build(2) });
    public static Sprite BarPieceSprite => barPieceSprite != null ? barPieceSprite : (barPieceSprite = BuildBarPiece());

    private static Sprite Build(int damageStage)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Width, Height);

        // Marcos horizontales arriba, abajo y a media altura que hacen que la
        // silueta siga pareciendo una prisión aunque tenga el doble de alto.
        DrawRail(tex, 3, 3, 28);
        DrawRail(tex, 19, 3, 28);
        DrawRail(tex, 43, 3, 28);
        DrawRail(tex, 59, 3, 28);

        DrawBar(tex, 3, 4, 59);
        DrawBar(tex, 27, 4, 59);

        if (damageStage >= 1) DrawBentBar(tex, 15, 5, 58);
        else DrawBar(tex, 15, 4, 59);

        if (damageStage >= 2)
        {
            // Rejas laterales partidas, dejando una abertura visible al final.
            DrawBar(tex, 8, 4, 23);
            DrawBar(tex, 8, 38, 59);
            DrawBar(tex, 21, 4, 14);
            DrawBar(tex, 21, 31, 59);
        }
        else
        {
            DrawBar(tex, 8, 4, 59);
            DrawBar(tex, 21, 4, 59);
        }

        // Marcas luminosas integradas a las barras: glifos ficticios de
        // aspecto escrito, con variación para que el sello no parezca un
        // patrón mecánico repetido.
        DrawGlyphMark(tex, 4, 12, 0);
        DrawGlyphMark(tex, 28, 25, 1);
        DrawGlyphMark(tex, 9, 47, 2);
        DrawGlyphMark(tex, 22, 8, 3);

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, Width, Height), new Vector2(0.5f, 0.5f), 32);
    }

    private static void DrawGlyphMark(Texture2D tex, int x, int y, int style)
    {
        // Pequeñas runas pixeladas, como letras incompletas grabadas en el
        // metal. El sello animado añade además glifos grandes por encima.
        Color c = (style & 1) == 0 ? SpellColor : SpellShade;
        ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x, y, c);
        ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x, y + 1, c);
        ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x + 1, y + 2, c);
        ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x, y + 3, c);
        if ((style & 2) == 0)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x + 1, y, c);
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x + 1, y + 3, c);
        }
    }

    private static void DrawBar(Texture2D tex, int x, int yFrom, int yTo)
    {
        for (int y = yFrom; y <= yTo; y++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x, y, BarHighlight);
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x + 1, y, BarColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x + 2, y, BarShade);
        }
    }

    private static void DrawBentBar(Texture2D tex, int x, int yFrom, int yTo)
    {
        int mid = (yFrom + yTo) / 2;
        int span = Mathf.Max(1, (yTo - yFrom) / 2);
        for (int y = yFrom; y <= yTo; y++)
        {
            int bend = Mathf.RoundToInt(3f * (1f - Mathf.Abs(y - mid) / (float)span));
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x + bend, y, BarHighlight);
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x + bend + 1, y, BarColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x + bend + 2, y, BarShade);
        }
    }

    private static void DrawRail(Texture2D tex, int y, int xFrom, int xTo)
    {
        for (int x = xFrom; x <= xTo; x++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x, y, BarHighlight);
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x, y + 1, BarColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x, y + 2, BarShade);
        }
    }

    private static Sprite BuildBarPiece()
    {
        const int pieceSize = 8;
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(pieceSize);
        for (int y = 1; y <= 6; y++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, pieceSize, 2, y, BarHighlight);
            ProceduralSpriteUtils.SetPixelSafe(tex, pieceSize, 3, y, BarColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, pieceSize, 4, y, BarShade);
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, pieceSize, pieceSize), new Vector2(0.5f, 0.5f), 32);
    }
}
