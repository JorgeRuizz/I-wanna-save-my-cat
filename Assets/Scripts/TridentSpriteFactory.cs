using UnityEngine;

/// <summary>
/// Tridente generado por código, sin arte propio — mismo criterio que el
/// resto de los sprites de relleno de este juego (HeartSpriteFactory,
/// Barricade.BuildBarricadeSprite). Dos formas separadas:
/// - `BuildProjectileSprite`: horizontal, apunta hacia la derecha — mismo
///   sentido que usa Arrow.cs al rotar según la dirección del disparo.
///   Reemplaza el sprite normal de la flecha mientras la habilidad
///   "Flechas Tridente" esté desbloqueada (ver Arrow.cs).
/// - `BuildIconSprite`: vertical, apuntando hacia arriba — para el ícono
///   del pickup que sueltan los cofres/cajas (ver AbilityPickup.cs).
/// </summary>
public static class TridentSpriteFactory
{
    private static readonly Color MetalColor = new Color(0.78f, 0.8f, 0.85f);
    private static readonly Color MetalShade = new Color(0.5f, 0.53f, 0.58f);
    private static readonly Color ShaftColor = new Color(0.5f, 0.35f, 0.18f);

    private static Sprite projectileSprite;
    private static Sprite iconSprite;

    public static Sprite BuildProjectileSprite()
    {
        if (projectileSprite != null) return projectileSprite;

        const int width = 96;
        const int height = 32;
        const int shaftBottom = 13;
        const int shaftTop = 18;
        const int forkX = 62;
        const int forkWidth = 4;

        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Color c = Color.clear;

                if (x < forkX)
                {
                    if (y >= shaftBottom && y <= shaftTop) c = ShaftColor;
                }
                else if (x < forkX + forkWidth)
                {
                    // Travesaño metálico donde arrancan las 3 puntas.
                    if (y >= 4 && y <= height - 5) c = MetalShade;
                }
                else
                {
                    c = GetProngColor(x, y, forkX + forkWidth, width);
                }

                tex.SetPixel(x, y, c);
            }
        }

        tex.filterMode = FilterMode.Point;
        tex.Apply();

        projectileSprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), width);
        return projectileSprite;
    }

    /// <summary>3 puntas horizontales que arrancan en "startX" y se afinan
    /// hasta terminar en punta justo en el borde derecho del lienzo.</summary>
    private static Color GetProngColor(int x, int y, int startX, int width)
    {
        int[] centersY = { 8, 16, 24 };

        foreach (int centerY in centersY)
        {
            float taper = Mathf.InverseLerp(startX, width - 1, x);
            float halfWidth = Mathf.Lerp(2.2f, 0.4f, taper);
            if (Mathf.Abs(y - centerY) <= halfWidth) return MetalColor;
        }

        return Color.clear;
    }

    public static Sprite BuildIconSprite()
    {
        if (iconSprite != null) return iconSprite;

        const int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                tex.SetPixel(x, y, GetIconColor(x, y, size));
            }
        }

        tex.filterMode = FilterMode.Point;
        tex.Apply();

        iconSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return iconSprite;
    }

    /// <summary>Mango de madera vertical + travesaño + 3 puntas que se afinan
    /// hacia arriba hasta terminar en punta.</summary>
    private static Color GetIconColor(int x, int y, int size)
    {
        if (x >= 14 && x <= 17 && y >= 1 && y <= 19) return ShaftColor;
        if (y >= 19 && y <= 22 && x >= 7 && x <= 24) return MetalShade;

        if (y > 22)
        {
            int[] centersX = { 10, 16, 22 };
            float taper = Mathf.InverseLerp(23, size - 1, y);
            float halfWidth = Mathf.Lerp(2f, 0.4f, taper);

            foreach (int centerX in centersX)
            {
                if (Mathf.Abs(x - centerX) <= halfWidth) return MetalColor;
            }
        }

        return Color.clear;
    }
}
