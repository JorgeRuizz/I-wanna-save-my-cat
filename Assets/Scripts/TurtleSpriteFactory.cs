using UnityEngine;

/// <summary>
/// Tortuga generada por código, sin arte propio — mismo criterio que
/// `SnakeSpriteFactory`/`RatSpriteFactory` (rectángulos sobre una textura
/// transparente, borde negro de 1px al final vía `ProceduralSpriteUtils`),
/// pero con caparazón (bloque grande) + picos alrededor del borde (los
/// "spikes" pedidos) + cabeza y patitas chicas asomando. Lienzo chico (28,
/// entre el de la Rata -24- y el de la Serpiente -32-) — "chica" pero no
/// tan diminuta como la Rata, para que el caparazón se lea bien.
///
/// Dos orientaciones — horizontal (para "Walk_Side", cabeza del lado
/// IZQUIERDO sin voltear, mismo criterio que toda esta familia de sprites) y
/// vertical (para "Walk_Down"/"Walk_Up", cabeza abajo, reusada para las dos
/// direcciones — ver `ProceduralSpriteAnimator.Play`, que la espeja en
/// vertical para "Up") — 4 cuadros por orientación, con las patitas
/// moviéndose de a poquito (fase opuesta entre las dos, como un paso lento)
/// en vez de la cola que "late" de la Serpiente/Rata.
/// </summary>
public static class TurtleSpriteFactory
{
    private const int Size = 28;
    private const int FrameCount = 4;
    private const float LegWaveAmplitude = 1.2f;

    private static readonly Color ShellColor = new Color(0.24f, 0.42f, 0.22f);
    private static readonly Color ShellPatternColor = new Color(0.16f, 0.3f, 0.15f);
    private static readonly Color SpikeColor = new Color(0.58f, 0.52f, 0.34f);
    private static readonly Color HeadColor = new Color(0.36f, 0.5f, 0.24f);
    private static readonly Color SnoutColor = new Color(0.42f, 0.55f, 0.3f);
    private static readonly Color TailColor = new Color(0.34f, 0.46f, 0.22f);
    private static readonly Color LegColor = new Color(0.36f, 0.5f, 0.24f);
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
        int wave = Mathf.RoundToInt(LegWaveAmplitude * Mathf.Sin(phase));

        if (horizontal)
        {
            // Caparazón (bloque grande) con cabeza chica adelante (x chico,
            // sin voltear) y colita atrás — mismo criterio que Serpiente/Rata.
            ProceduralSpriteUtils.DrawRect(tex, Size, 16, 14, 7, 5, ShellColor);

            // Picos sobre el borde superior del caparazón — más altos al
            // medio, más bajos a los costados, para que se lean como picos
            // de verdad y no una fila pareja.
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 10, 20, SpikeColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 13, 21, SpikeColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 16, 21, SpikeColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 19, 21, SpikeColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 22, 20, SpikeColor);

            // Marcas del caparazón (gajos), solo textura.
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 13, 16, ShellPatternColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 16, 17, ShellPatternColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 19, 16, ShellPatternColor);

            ProceduralSpriteUtils.DrawSquare(tex, Size, 6, 14, 2, HeadColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 2, 14, SnoutColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 3, 14, SnoutColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 5, 15, EyeColor);

            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 24, 14, TailColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 25, 14, TailColor);

            // Patitas asomando por debajo del caparazón — paso lento, en fase
            // opuesta entre las dos (una sube mientras la otra baja).
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 12, 8 + wave, LegColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 20, 8 - wave, LegColor);
        }
        else
        {
            // Cabeza abajo (y chico = "Down"), caparazón arriba — reusada tal
            // cual para "Up" (ver ProceduralSpriteAnimator.Play, que espeja
            // en vertical para esa dirección). Mismos números que arriba con
            // x/y intercambiados.
            ProceduralSpriteUtils.DrawRect(tex, Size, 14, 16, 5, 7, ShellColor);

            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 20, 10, SpikeColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 21, 13, SpikeColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 21, 16, SpikeColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 21, 19, SpikeColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 20, 22, SpikeColor);

            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 16, 13, ShellPatternColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 17, 16, ShellPatternColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 16, 19, ShellPatternColor);

            ProceduralSpriteUtils.DrawSquare(tex, Size, 14, 6, 2, HeadColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 14, 2, SnoutColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 14, 3, SnoutColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 13, 7, EyeColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 15, 7, EyeColor);

            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 14, 24, TailColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 14, 25, TailColor);

            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 8 + wave, 12, LegColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 8 - wave, 20, LegColor);
        }

        ProceduralSpriteUtils.ApplyOutline(tex, Size, OutlineColor);
        tex.Apply();

        // Pixels Per Unit (32) un poco más grande que el lienzo (28) para que
        // renderice a 0.875 unidades de mundo — chica, pero notoriamente más
        // grande/pesada que la Rata (0.75), acorde a que aguanta mucho más.
        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 32);
    }

    private static Sprite BuildDeathFrame()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        ProceduralSpriteUtils.DrawRect(tex, Size, 16, 11, 7, 5, ShellColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 13, 13, ShellPatternColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 16, 14, ShellPatternColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 19, 13, ShellPatternColor);
        ProceduralSpriteUtils.DrawSquare(tex, Size, 6, 11, 2, HeadColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 2, 11, SnoutColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 3, 11, SnoutColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 24, 11, TailColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 25, 11, TailColor);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, OutlineColor);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 32);
    }
}
