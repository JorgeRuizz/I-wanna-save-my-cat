using UnityEngine;

/// <summary>
/// El marcianito verde en su platillo: el acompañante del jugador (ver
/// `VampireCompanionAbility`, que conserva el nombre viejo por dentro).
///
/// ERA UN MURCIÉLAGO. El cambio es solo de dibujo y de cómo vuela — lo que
/// hace, su daño y su cooldown no se tocan. Conservar el nombre interno
/// `Vampiro` es deliberado: está en el enum de habilidades, en el progreso
/// guardado y en la tienda, y renombrarlo solo para que coincida con el nuevo
/// dibujo rompería partidas guardadas a cambio de nada.
///
/// CÓMO ESTÁ ARMADO, y por qué así:
///
/// - **Cúpula arriba, platillo abajo, marcianito adentro.** Tres formas y
///   nada más. A 24 píxeles cualquier detalle extra se convierte en ruido —
///   es el mismo criterio con el que están hechos la rata y la serpiente.
/// - **La cúpula es translúcida**: el verde del marciano se ve a través de
///   ella. Sin eso, la cúpula sería una tapa y el bicho desaparecería adentro.
/// - **Las luces del borde se mueven por cuadro.** Son el único elemento
///   animado, y alcanzan: un platillo con luces corriendo se lee como una
///   máquina encendida, mientras que uno quieto parece un sombrero.
///
/// Las partículas de luz que lo envuelven NO están acá: las pone
/// `VampireCompanionAbility` en el mundo, porque son un efecto que se desprende
/// del objeto y no parte de su dibujo.
/// </summary>
public static class UfoSpriteFactory
{
    private const int Size = 24;
    private const int FrameCount = 4;

    private static readonly Color HullDark = new Color(0.32f, 0.35f, 0.42f);
    private static readonly Color HullLit = new Color(0.56f, 0.6f, 0.68f);
    private static readonly Color DomeGlass = new Color(0.55f, 0.85f, 0.95f, 0.55f);
    private static readonly Color AlienSkin = new Color(0.35f, 0.85f, 0.35f);
    private static readonly Color AlienDark = new Color(0.2f, 0.6f, 0.25f);
    private static readonly Color EyeColor = new Color(0.08f, 0.1f, 0.12f);
    private static readonly Color LampOn = new Color(1f, 0.95f, 0.5f);
    private static readonly Color LampOff = new Color(0.5f, 0.45f, 0.3f);
    private static readonly Color OutlineColor = new Color(0f, 0f, 0f, 1f);

    private static Sprite[] frames;

    public static Sprite[] Frames => frames != null ? frames : (frames = BuildFrames());

    /// <summary>Un cuadro cualquiera, para quien solo necesite una imagen
    /// quieta (el ícono de la tienda, por ejemplo).</summary>
    public static Sprite Still => Frames[0];

    private static Sprite[] BuildFrames()
    {
        Sprite[] result = new Sprite[FrameCount];
        for (int i = 0; i < FrameCount; i++) result[i] = BuildFrame(i);
        return result;
    }

    private static Sprite BuildFrame(int frameIndex)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        int cx = Size / 2;
        int hullY = 10;

        // --- El plato: una elipse achatada. Ancho y bajo, que es lo que lo
        // hace leerse como platillo y no como pelota.
        for (int y = hullY - 3; y <= hullY + 2; y++)
        {
            float dy = (y - hullY) / 3.2f;
            int halfWidth = Mathf.RoundToInt(10f * Mathf.Sqrt(Mathf.Max(0f, 1f - dy * dy)));

            for (int x = cx - halfWidth; x <= cx + halfWidth; x++)
            {
                // La mitad de arriba del casco va más clara: la luz en este
                // juego siempre viene de arriba.
                ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y, y >= hullY ? HullLit : HullDark);
            }
        }

        // --- Las luces del borde, corriendo. Cuatro posiciones y una prendida
        // por cuadro: es toda la animación que el platillo necesita.
        int[] lampX = { cx - 7, cx - 3, cx + 3, cx + 7 };
        for (int i = 0; i < lampX.Length; i++)
        {
            bool on = i == frameIndex % lampX.Length;
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, lampX[i], hullY - 3, on ? LampOn : LampOff);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, lampX[i], hullY - 2, on ? LampOn : LampOff);
        }

        // --- La cúpula: media elipse de vidrio por encima del plato.
        for (int y = hullY + 2; y <= hullY + 8; y++)
        {
            float dy = (y - hullY - 2) / 6.5f;
            int halfWidth = Mathf.RoundToInt(5f * Mathf.Sqrt(Mathf.Max(0f, 1f - dy * dy)));

            for (int x = cx - halfWidth; x <= cx + halfWidth; x++)
            {
                ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y, DomeGlass);
            }
        }

        // --- El marcianito, dentro de la cúpula. Cabeza grande y dos ojos
        // negros: a este tamaño eso YA es "marciano", y agregarle cuerpo o
        // antenas solo lo ensuciaría.
        ProceduralSpriteUtils.DrawRect(tex, Size, cx, hullY + 5, 2, 2, AlienSkin);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx - 2, hullY + 3, AlienDark);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx + 2, hullY + 3, AlienDark);

        ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx - 1, hullY + 5, EyeColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx + 1, hullY + 5, EyeColor);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, OutlineColor);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 16f);
    }
}
