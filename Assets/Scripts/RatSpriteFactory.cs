using UnityEngine;

/// <summary>
/// Rata generada por código, sin arte propio — mismo criterio que
/// `SnakeSpriteFactory` (cuadrados/rectángulos sobre una textura
/// transparente, borde negro de 1px al final vía `ProceduralSpriteUtils`),
/// pero con su propia silueta: cuerpo chico + cabeza con orejas/hocico/ojo +
/// cola fina que "late" de lado a lado. Lienzo más chico que el de la
/// Serpiente (24 en vez de 32) y ADEMÁS con más Pixels Per Unit que su
/// propio tamaño (ver `Sprite.Create` más abajo) a propósito, para que la
/// Rata se vea notoriamente más chica que el resto de los enemigos en el
/// mundo — es la más débil, tiene que leerse así de un vistazo.
///
/// Dos orientaciones — horizontal (para "Walk_Side", cabeza del lado
/// IZQUIERDO sin voltear, mismo criterio que toda esta familia de sprites) y
/// vertical (para "Walk_Down"/"Walk_Up", cabeza abajo, reusada para las dos
/// direcciones — ver `ProceduralSpriteAnimator.Play`, que la espeja en
/// vertical para "Up") — 4 cuadros parejos en el ciclo por orientación (la
/// cola "late" de lado a lado, no solo el cuerpo), más un cuadro quieto para
/// la muerte.
/// </summary>
public static class RatSpriteFactory
{
    private const int Size = 24;
    private const int FrameCount = 4;
    private const float TailWaveAmplitude = 1.6f;

    private static readonly Color BodyColor = new Color(0.4f, 0.35f, 0.31f);
    private static readonly Color HeadColor = new Color(0.47f, 0.41f, 0.37f);
    private static readonly Color EarColor = new Color(0.6f, 0.44f, 0.44f);
    private static readonly Color SnoutColor = new Color(0.72f, 0.45f, 0.48f);
    private static readonly Color TailColor = new Color(0.68f, 0.48f, 0.48f);
    /// <summary>El rojo de los enemigos, de `EnemyEyeColor`.
    ///
    /// Eran casi negros y a este tamanio no se leian como ojos. Se homologo con los ojos que miran desde el agujero por
    /// donde salen los enemigos: puestos uno al lado del otro parecian
    /// bichos distintos.</summary>
    private static readonly Color EyeColor = EnemyEyeColor.Red;
    private static readonly Color OutlineColor = new Color(0f, 0f, 0f, 1f);

    private static Sprite[] horizontalFrames;
    private static Sprite[] verticalFrames;
    private static Sprite deathSprite;

    public static Sprite[] HorizontalFrames => horizontalFrames ?? (horizontalFrames = BuildFrameSet(true));
    public static Sprite[] VerticalFrames => verticalFrames ?? (verticalFrames = BuildFrameSet(false));
    public static Sprite DeathSprite => deathSprite != null ? deathSprite : (deathSprite = BuildDeathFrame());

    private static Sprite[] BuildFrameSet(bool horizontal)
    {
        Sprite[] frames = new Sprite[FrameCount];
        for (int i = 0; i < FrameCount; i++) frames[i] = BuildFrame(horizontal, i);
        return frames;
    }

    private static Sprite BuildFrame(bool horizontal, int frameIndex)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        float phase = frameIndex * (2f * Mathf.PI / FrameCount);
        int wave = Mathf.RoundToInt(TailWaveAmplitude * Mathf.Sin(phase));

        if (horizontal)
        {
            // Cuerpo atrás (x grande), cabeza adelante (x chico, sin
            // voltear) — mismo criterio que la Serpiente.
            ProceduralSpriteUtils.DrawRect(tex, Size, 15, 12, 4, 3, BodyColor);
            ProceduralSpriteUtils.DrawSquare(tex, Size, 8, 12, 2, HeadColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 5, 12, SnoutColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 6, 12, SnoutColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 7, 15, EarColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 9, 15, EarColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 8, 13, EyeColor);

            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 19, 12, TailColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 20, 12, TailColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 21, 12 + wave, TailColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 22, 12 + wave, TailColor);
        }
        else
        {
            // Cabeza abajo (y chico = "Down"), cuerpo arriba — reusada tal
            // cual para "Up" (ver ProceduralSpriteAnimator.Play, que espeja
            // en vertical para esa dirección).
            ProceduralSpriteUtils.DrawRect(tex, Size, 12, 15, 3, 4, BodyColor);
            ProceduralSpriteUtils.DrawSquare(tex, Size, 12, 7, 2, HeadColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 12, 3, SnoutColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 12, 4, SnoutColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 10, 9, EarColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 14, 9, EarColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 11, 7, EyeColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 13, 7, EyeColor);

            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 12, 19, TailColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 12, 20, TailColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 12 + wave, 21, TailColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 12 + wave, 22, TailColor);
        }

        ProceduralSpriteUtils.ApplyOutline(tex, Size, OutlineColor);
        tex.Apply();

        // Ver el comentario de arriba de la clase: Pixels Per Unit (32) más
        // grande que el lienzo (24) a propósito, así la Rata renderiza a
        // 0.75 unidades de mundo en vez de 1 — notoriamente más chica que
        // Goblin/Serpiente.
        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 32);
    }

    private static Sprite BuildDeathFrame()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        ProceduralSpriteUtils.DrawRect(tex, Size, 15, 9, 4, 3, BodyColor);
        ProceduralSpriteUtils.DrawSquare(tex, Size, 8, 9, 2, HeadColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 5, 9, SnoutColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 6, 9, SnoutColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 19, 9, TailColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 20, 9, TailColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 21, 9, TailColor);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, OutlineColor);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 32);
    }
}
