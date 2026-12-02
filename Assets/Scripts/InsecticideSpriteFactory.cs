using UnityEngine;

/// <summary>Sprites pixel generados para la nube azul del Insecticida.</summary>
public static class InsecticideSpriteFactory
{
    private static Sprite cloud;
    private static Sprite device;
    private static Sprite sparkle;

    public static Sprite Cloud => cloud != null ? cloud : (cloud = BuildCloud());
    public static Sprite Device => device != null ? device : (device = BuildDevice());
    public static Sprite Sparkle => sparkle != null ? sparkle : (sparkle = BuildSparkle());

    private static Sprite BuildCloud()
    {
        const int size = 32;
        Texture2D texture = ProceduralSpriteUtils.NewTransparentTexture(size);
        Vector2 center = new Vector2(15.5f, 15.5f);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (x - center.x) / 15f;
            float dy = (y - center.y) / 14f;
            float d = dx * dx + dy * dy;
            float pixelNoise = ((x * 17 + y * 31) % 7) * 0.012f;
            float alpha = Mathf.Clamp01((1.06f - d) * 0.17f + pixelNoise);
            if (alpha <= 0.015f) continue;
            ProceduralSpriteUtils.SetPixelSafe(texture, size, x, y,
                new Color(0.34f, 0.72f, 1f, alpha));
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private static Sprite BuildDevice()
    {
        const int size = 32;
        Texture2D texture = ProceduralSpriteUtils.NewTransparentTexture(size);
        Color dark = new Color(0.08f, 0.14f, 0.25f);
        Color blue = new Color(0.18f, 0.52f, 0.78f);
        Color cyan = new Color(0.57f, 0.91f, 1f);
        Fill(texture, size, 5, 4, 26, 8, dark);
        Fill(texture, size, 7, 8, 24, 23, dark);
        Fill(texture, size, 9, 10, 22, 21, blue);
        Fill(texture, size, 13, 12, 18, 18, cyan);
        Fill(texture, size, 3, 12, 7, 21, blue);
        Fill(texture, size, 24, 12, 28, 21, blue);
        Fill(texture, size, 12, 24, 19, 28, dark);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private static Sprite BuildSparkle()
    {
        const int size = 9;
        Texture2D texture = ProceduralSpriteUtils.NewTransparentTexture(size);
        Color c = new Color(0.62f, 0.92f, 1f, 1f);
        Fill(texture, size, 4, 1, 4, 7, c);
        Fill(texture, size, 1, 4, 7, 4, c);
        Fill(texture, size, 3, 3, 5, 5, Color.white);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private static void Fill(Texture2D texture, int size, int x0, int y0, int x1, int y1, Color color)
    {
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
            ProceduralSpriteUtils.SetPixelSafe(texture, size, x, y, color);
    }
}
