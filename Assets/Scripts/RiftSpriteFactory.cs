using UnityEngine;

/// <summary>
/// Grieta de invocación generada por código, sin arte propio — mismo
/// criterio que `SnakeSpriteFactory`/`TurtleSpriteFactory` (cuadrados sobre
/// `ProceduralSpriteUtils`, borde negro de 1px al final), pero acá el objeto
/// es estático (no camina, no necesita ciclo de cuadros) así que en vez de
/// una animación esto genera los ESTADOS de daño que ya consume
/// `BreakableLootObjectBase.damageStateSprites` — un vacío negro vertical,
/// angosto y picudo en las puntas de arriba y abajo pero bien ancho al
/// medio (ovalado puntiagudo, "raya gorda" — no un pozo redondo: a pedido
/// del usuario, para que se lea como grieta/fisura y no como agujero), con
/// un aro violeta brillante alrededor y algunas chispas adentro, cada vez
/// más chico y apagado a medida que pierde vida.
/// </summary>
public static class RiftSpriteFactory
{
    private const int Size = 32;

    private static readonly Color VoidColor = new Color(0.03f, 0f, 0.06f);
    private static readonly Color RimBright = new Color(0.55f, 0.15f, 0.85f);
    private static readonly Color RimDim = new Color(0.38f, 0.12f, 0.58f);
    private static readonly Color RimFaint = new Color(0.32f, 0.3f, 0.34f);
    private static readonly Color SparkColor = new Color(0.85f, 0.7f, 1f);
    private static readonly Color OutlineColor = new Color(0f, 0f, 0f, 1f);

    private static Sprite[] damageStates;

    /// <summary>Element 0 = sana, el último = a punto de romperse — mismo
    /// contrato que `BreakableLootObjectBase.damageStateSprites`.</summary>
    public static Sprite[] DamageStates => damageStates ?? (damageStates = BuildDamageStates());

    // Medio-ancho de la grieta fila por fila, desde el centro (dy=0, lo más
    // ancho — "gorda del medio") hacia arriba/abajo hasta cerrar en punta
    // (hw=0, una sola columna de pixeles). Se refleja en espejo para la
    // mitad de abajo. Tres perfiles — sana, dañada, a punto de romperse —
    // todos la MISMA forma de ovalado puntiagudo, solo más chicos, en vez
    // del cuadrado+picos tipo estrella de antes (que a esa resolución se
    // leía más como un agujero redondo que como una grieta).
    private static readonly int[] HalfWidthHealthy = { 7, 7, 7, 6, 6, 5, 4, 3, 2, 1, 0 };
    private static readonly int[] HalfWidthDamaged = { 6, 6, 5, 5, 4, 3, 2, 1, 0 };
    private static readonly int[] HalfWidthCritical = { 4, 4, 3, 3, 2, 1, 0 };

    private static Sprite[] BuildDamageStates()
    {
        return new[]
        {
            BuildFrame(HalfWidthHealthy, sparkCount: 5, rimColor: RimBright),
            BuildFrame(HalfWidthDamaged, sparkCount: 2, rimColor: RimDim),
            BuildFrame(HalfWidthCritical, sparkCount: 0, rimColor: RimFaint),
        };
    }

    private static Sprite BuildFrame(int[] halfWidthProfile, int sparkCount, Color rimColor)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);
        const int cx = 16;
        const int cy = 16;

        for (int dy = 0; dy < halfWidthProfile.Length; dy++)
        {
            int hw = halfWidthProfile[dy];
            ProceduralSpriteUtils.DrawRect(tex, Size, cx, cy + dy, hw, 0, VoidColor);
            if (dy > 0) ProceduralSpriteUtils.DrawRect(tex, Size, cx, cy - dy, hw, 0, VoidColor);
        }

        // Chispas adentro del vacío — puntitos brillantes a distintas
        // distancias del centro, nunca los mismos para no verse en fila.
        int[,] sparkOffsets = { { -3, 1 }, { 3, -1 }, { 0, 4 }, { -1, -3 }, { 2, 2 } };
        for (int i = 0; i < sparkCount && i < sparkOffsets.GetLength(0); i++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx + sparkOffsets[i, 0], cy + sparkOffsets[i, 1], SparkColor);
        }

        ProceduralSpriteUtils.ApplyOutline(tex, Size, rimColor);
        ProceduralSpriteUtils.ApplyOutline(tex, Size, OutlineColor);

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
    }
}
