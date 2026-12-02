using UnityEngine;

/// <summary>
/// Ballesta rígida del mago, dibujada por código con el mismo contorno y la
/// misma paleta de madera que el arco. Mira hacia +X para compartir el ángulo
/// de apuntado de `PlayerBowVisual`.
/// </summary>
public static class CrossbowSpriteFactory
{
    private const int Width = 48;
    private const int Height = 32;

    private static readonly Color Stock = new Color(0.45f, 0.29f, 0.15f);
    private static readonly Color StockLight = new Color(0.62f, 0.42f, 0.23f);
    private static readonly Color StockDark = new Color(0.30f, 0.18f, 0.09f);
    private static readonly Color Grip = new Color(0.25f, 0.16f, 0.11f);
    private static readonly Color MetalDark = new Color(0.28f, 0.30f, 0.32f);
    private static readonly Color Metal = new Color(0.55f, 0.57f, 0.60f);
    private static readonly Color MetalLight = new Color(0.78f, 0.80f, 0.83f);
    private static readonly Color String = new Color(0.92f, 0.90f, 0.84f);
    private static readonly Color Outline = new Color(0f, 0f, 0f, 1f);

    private static Sprite crossbow;

    public static Sprite Crossbow => crossbow != null ? crossbow : (crossbow = Build());

    private static Sprite Build()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Width, Height);
        const int cy = Height / 2;

        // Culata y cuerpo central: piezas rectas y gruesas para que se lean
        // como una estructura rígida, distinta de las palas curvas del arco.
        for (int x = 1; x <= 19; x++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x, cy - 2, StockDark);
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x, cy - 1, Stock);
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x, cy, StockLight);
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x, cy + 1, Stock);
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x, cy + 2, StockDark);
        }

        // El carril rígido sigue desde el estribo hacia la punta, debajo del
        // proyectil que dibuja PlayerBowVisual.
        for (int x = 17; x <= 37; x++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x, cy + 3, StockDark);
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x, cy + 2, Stock);
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x, cy + 1, StockLight);
        }

        // Talón de la culata y su placa trasera.
        FillRect(tex, 3, cy, 2, 4, StockDark);
        FillRect(tex, 5, cy, 1, 2, StockLight);

        // Empuñadura y gatillo bajo el cuerpo.
        FillRect(tex, 11, 10, 2, 5, Grip);
        ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, 12, 5, StockDark);
        ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, 13, 6, StockDark);
        ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, 14, 8, MetalLight);
        ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, 15, 9, Metal);
        ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, 16, 10, Metal);

        // Las palas transversales convergen en el estribo y se abren arriba y
        // abajo. Son bandas angulares, no una segunda curva de arco.
        for (int d = 0; d <= 12; d++)
        {
            int x = 18 - Mathf.RoundToInt(d * 2f / 12f);
            int topY = cy + d;
            int bottomY = cy - d;

            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x, topY, StockDark);
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x + 1, topY, StockLight);
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x, bottomY, StockDark);
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x + 1, bottomY, StockLight);
        }

        // Placa del estribo que sujeta las palas al cuerpo.
        FillRect(tex, 17, cy, 2, 3, Metal);
        ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, 17, cy + 2, MetalLight);
        ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, 17, cy - 2, MetalLight);

        // Cuerda fija entre las puntas. En plena recámara coincide con la cola
        // de la flecha que ya posiciona el sistema actual.
        for (int y = 3; y <= 28; y++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, 16, y, String);
        }

        // Una mira sencilla en la parte superior del carril.
        ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, 28, cy + 4, MetalDark);
        ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, 29, cy + 5, MetalLight);

        ProceduralSpriteUtils.ApplyOutline(tex, Width, Height, Outline);
        tex.Apply();

        // El pivote en x=32 hace coincidir el estribo (x=16) con la cola de la
        // flecha cargada; así el origen y la posición del proyectil no cambian.
        return UnityEngine.Sprite.Create(tex, new Rect(0, 0, Width, Height),
            new Vector2(32f / Width, 0.5f), 32);
    }

    private static void FillRect(Texture2D tex, int cx, int cy, int halfWidth,
        int halfHeight, Color color)
    {
        for (int x = -halfWidth; x <= halfWidth; x++)
        {
            for (int y = -halfHeight; y <= halfHeight; y++)
            {
                ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, cx + x, cy + y, color);
            }
        }
    }
}
