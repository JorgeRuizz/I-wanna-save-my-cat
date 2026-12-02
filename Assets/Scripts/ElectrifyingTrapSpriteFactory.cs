using UnityEngine;

/// <summary>Arte pixel generada por código para el generador y el alcance de
/// preview. La zona es una guía visual; no aplica ningún efecto.</summary>
public static class ElectrifyingTrapSpriteFactory
{
    private const int Size = 32;
    private static Sprite device;
    private static Sprite areaRing;
    private static Sprite activeField;
    private static Sprite centerShield;

    public static Sprite Device => device != null ? device : (device = BuildDevice());
    public static Sprite AreaRing => areaRing != null ? areaRing : (areaRing = BuildAreaRing());
    public static Sprite ActiveField => activeField != null ? activeField : (activeField = BuildActiveField());
    public static Sprite CenterShield => centerShield != null ? centerShield : (centerShield = BuildCenterShield());

    private static Sprite BuildDevice()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);
        Color iron = new Color(0.24f, 0.25f, 0.34f);
        Color shade = new Color(0.09f, 0.1f, 0.17f);
        Color metal = new Color(0.53f, 0.57f, 0.68f);
        Color violet = new Color(0.56f, 0.25f, 0.88f);
        Color glow = new Color(0.88f, 0.72f, 1f);

        Fill(tex, 5, 3, 26, 7, shade);
        Fill(tex, 6, 4, 25, 6, metal);
        Fill(tex, 8, 8, 23, 11, iron);
        Fill(tex, 10, 11, 21, 25, shade);
        Fill(tex, 11, 12, 20, 24, violet);
        Fill(tex, 13, 14, 18, 22, iron);

        // Núcleo/descarga en zigzag para que se lea como generador eléctrico.
        Fill(tex, 16, 15, 19, 17, glow);
        Fill(tex, 14, 17, 17, 19, glow);
        Fill(tex, 15, 19, 18, 21, glow);

        // Terminales laterales y bornes superiores.
        Fill(tex, 3, 12, 7, 21, metal);
        Fill(tex, 24, 12, 28, 21, metal);
        Fill(tex, 4, 14, 6, 19, violet);
        Fill(tex, 25, 14, 27, 19, violet);
        Fill(tex, 12, 26, 19, 29, metal);
        Fill(tex, 14, 28, 17, 30, violet);

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
    }

    private static Sprite BuildAreaRing()
    {
        const int ringSize = 64;
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(ringSize);
        Vector2 center = new Vector2((ringSize - 1) * 0.5f, (ringSize - 1) * 0.5f);
        float radius = 30f;

        for (int y = 0; y < ringSize; y++)
        {
            for (int x = 0; x < ringSize; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                float alpha = distance >= radius - 1.6f && distance <= radius
                    ? 0.8f
                    : distance < radius - 1.6f ? 0.08f : 0f;
                if (alpha > 0f)
                    ProceduralSpriteUtils.SetPixelSafe(tex, ringSize, x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, ringSize, ringSize), new Vector2(0.5f, 0.5f), ringSize / 2f);
    }

    private static Sprite BuildActiveField()
    {
        const int size = 64;
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(size);
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        const float radius = 30f;

        // Borde eléctrico fragmentado para que el jugador lea el alcance sin
        // cubrir el suelo ni competir con los sprites del combate.
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center.x;
                float dy = y - center.y;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                if (Mathf.Abs(distance - radius) > 1.15f) continue;

                float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                float segment = Mathf.Repeat(angle + 360f, 48f);
                bool gap = segment > 35f && segment < 43f;
                if (!gap)
                    ProceduralSpriteUtils.SetPixelSafe(tex, size, x, y,
                        new Color(0.72f, 0.91f, 1f, 0.88f));
            }
        }

        // Cuatro pequeños pulsos en el perímetro, construidos como píxeles.
        DrawBolt(tex, size, 29, 11);
        DrawBolt(tex, size, 29, 49);
        DrawBolt(tex, size, 11, 29);
        DrawBolt(tex, size, 49, 29);

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / 2f);
    }

    private static Sprite BuildCenterShield()
    {
        const int width = 32;
        const int height = 48;
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(width, height);
        Vector2 center = new Vector2((width - 1) * 0.5f, (height - 1) * 0.5f);
        const float rx = 13.5f;
        const float ry = 21.5f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float nx = (x - center.x) / rx;
                float ny = (y - center.y) / ry;
                float edge = nx * nx + ny * ny;
                if (edge >= 0.82f && edge <= 1.12f)
                    ProceduralSpriteUtils.SetPixelSafe(tex, width, x, y,
                        new Color(0.92f, 0.97f, 1f, 0.58f));
            }
        }

        // Trazos blancos quebrados a los lados: se leen como electricidad y
        // dejan el centro transparente para conservar visible la esfera.
        Color arc = new Color(1f, 1f, 1f, 0.8f);
        FillRect(tex, width, height, 2, 30, 5, 32, arc);
        FillRect(tex, width, height, 5, 27, 7, 29, arc);
        FillRect(tex, width, height, 25, 16, 29, 18, arc);
        FillRect(tex, width, height, 23, 18, 26, 20, arc);
        FillRect(tex, width, height, 4, 12, 7, 14, arc);
        FillRect(tex, width, height, 7, 14, 9, 16, arc);

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 32f);
    }

    private static void DrawBolt(Texture2D tex, int size, int x, int y)
    {
        Color c = new Color(0.93f, 1f, 1f, 0.95f);
        FillRect(tex, size, size, x - 1, y + 2, x + 1, y + 3, c);
        FillRect(tex, size, size, x - 2, y, x, y + 1, c);
        FillRect(tex, size, size, x - 1, y - 2, x + 1, y - 1, c);
    }

    private static void FillRect(Texture2D tex, int width, int height,
        int xMin, int yMin, int xMax, int yMax, Color color)
    {
        for (int y = yMin; y <= yMax; y++)
            for (int x = xMin; x <= xMax; x++)
                ProceduralSpriteUtils.SetPixelSafe(tex, width, height, x, y, color);
    }

    private static void Fill(Texture2D tex, int xMin, int yMin, int xMax, int yMax, Color color)
    {
        for (int y = yMin; y <= yMax; y++)
            for (int x = xMin; x <= xMax; x++)
                ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y, color);
    }
}
