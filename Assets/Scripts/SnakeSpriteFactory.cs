using UnityEngine;

/// <summary>
/// Serpiente generada por código, sin arte propio — mismo criterio que el
/// resto de los sprites de relleno de este juego (HeartSpriteFactory,
/// TridentSpriteFactory, Barricade.BuildBarricadeSprite): unos pocos
/// segmentos cuadrados en curva de "S", con la cabeza (con un par de ojos)
/// en una punta y la cola angostándose en la otra.
///
/// Dos orientaciones — horizontal (para "Walk_Side", con la cabeza del lado
/// IZQUIERDO sin voltear, para que `GoblinAI.SetFacing` la espeje bien al
/// mirar a la derecha, mismo criterio que el resto de los sprites de
/// enemigos de este juego) y vertical (para "Walk_Down"/"Walk_Up" — se
/// reusa la misma para las dos direcciones, con la cabeza abajo; simplifica
/// la animación "simple" pedida sin perder legibilidad) — cada una con 4
/// cuadros repartidos parejo en el ciclo del wiggle (antes eran 2, en las
/// puntas opuestas de la onda, y se sentía como un parpadeo entre 2 poses en
/// vez de una serpiente moviéndose) para un movimiento bastante más fluido,
/// más un cuadro quieto y estirado para la muerte.
///
/// Cada cuadro sale con un borde negro de 1px calcado a la silueta (ver
/// `ProceduralSpriteUtils.ApplyOutline`, compartido con `RatSpriteFactory` y
/// cualquier otro enemigo "simple" que se sume después).
/// </summary>
public static class SnakeSpriteFactory
{
    private const int Size = 32;
    private const int SegmentCount = 5;
    private const float WaveAmplitude = 4f;
    private const int FrameCount = 4;

    private static readonly Color BodyColorA = new Color(0.25f, 0.55f, 0.2f);
    private static readonly Color BodyColorB = new Color(0.35f, 0.68f, 0.28f);
    private static readonly Color HeadColor = new Color(0.2f, 0.45f, 0.16f);
    /// <summary>El rojo de los enemigos, de `EnemyEyeColor`.
    ///
    /// Eran amarillos. Se homologo con los ojos que miran desde el agujero por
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

        float spacing = Size / (float)(SegmentCount + 1);
        float phase = frameIndex * (2f * Mathf.PI / FrameCount);

        for (int i = 0; i < SegmentCount; i++)
        {
            // En horizontal la cabeza va del lado de x chico (mira a la
            // izquierda sin voltear) — en vertical va del lado de y chico
            // (mira hacia abajo), reusada tal cual para "Up" también.
            bool isHead = i == 0;
            bool isTail = i == SegmentCount - 1;
            int half = isHead ? 4 : (isTail ? 2 : 3);

            float along = (i + 1) * spacing;
            float wave = WaveAmplitude * Mathf.Sin(phase + i * 1.1f);

            int cx = horizontal ? Mathf.RoundToInt(along) : Mathf.RoundToInt(Size / 2f + wave);
            int cy = horizontal ? Mathf.RoundToInt(Size / 2f + wave) : Mathf.RoundToInt(along);

            Color color = isHead ? HeadColor : (i % 2 == 0 ? BodyColorA : BodyColorB);
            ProceduralSpriteUtils.DrawSquare(tex, Size, cx, cy, half, color);

            if (isHead)
            {
                if (horizontal)
                {
                    ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx - 1, cy - 1, EyeColor);
                    ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx - 1, cy + 1, EyeColor);
                }
                else
                {
                    ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx - 1, cy - 1, EyeColor);
                    ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx + 1, cy - 1, EyeColor);
                }
            }
        }

        ProceduralSpriteUtils.ApplyOutline(tex, Size, OutlineColor);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
    }

    private static Sprite BuildDeathFrame()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        float spacing = Size / (float)(SegmentCount + 1);
        int cy = Size / 2 - 2;

        for (int i = 0; i < SegmentCount; i++)
        {
            bool isHead = i == 0;
            bool isTail = i == SegmentCount - 1;
            int half = isHead ? 4 : (isTail ? 2 : 3);
            int cx = Mathf.RoundToInt((i + 1) * spacing);

            Color color = isHead ? HeadColor : (i % 2 == 0 ? BodyColorA : BodyColorB);
            ProceduralSpriteUtils.DrawSquare(tex, Size, cx, cy, half, color);
        }

        ProceduralSpriteUtils.ApplyOutline(tex, Size, OutlineColor);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
    }
}
