using UnityEngine;

/// <summary>
/// Generador compartido de un sprite de corazón por código — lo usan
/// `OrbitalOrbsAbility` (los orbes) y `EnergyCenterEffects` (el núcleo del
/// Centro de Energía), para que ambos se vean exactamente iguales.
///
/// Geometría simple (dos círculos arriba + un triángulo abajo, como se
/// dibuja un corazón de toda la vida) en vez de la curva algebraica clásica
/// ((x²+y²-1)³ ≤ x²y³) que se probó primero: esa curva es matemáticamente un
/// corazón, pero a los tamaños chicos con los que se ve en este juego el
/// hueco entre los dos lóbulos queda tan sutil que se termina leyendo como
/// una gota redonda en vez de un corazón reconocible. La versión geométrica
/// no tiene ese problema a ninguna escala.
///
/// Con un poco de "brillo" de ícono (a pedido del usuario, para acercarse a
/// una imagen de referencia): un borde más oscuro alrededor de todo el
/// contorno, y un reflejo claro arriba a la izquierda — el mismo truco que
/// cualquier ícono de corazón "gomoso"/brillante de un juego.
/// </summary>
public static class HeartSpriteFactory
{
    private const float LobeRadius = 0.5f;
    private const float LobeCenterY = 0.28f;

    /// <summary>Qué tan ancho (radio, no diámetro) queda el corazón dibujado
    /// respecto al tamaño nativo del sprite (a escala 1, en unidades del
    /// mundo) — pública para que otros scripts (ver `EnergyCenterEffects`,
    /// que necesita saber hasta dónde llega el borde de verdad para las
    /// chispas de electricidad) no tengan que adivinar/duplicar este número
    /// a mano.</summary>
    public const float DomainScale = 0.32f;

    private const float VerticalOffsetFraction = 0.42f;

    private const float OutlineInsetFactor = 0.85f;
    private static readonly Vector2 HighlightCenter = new Vector2(-0.32f, 0.58f);
    private const float HighlightRadius = 0.42f;
    private const float HighlightStrength = 0.65f;

    private static readonly Vector2 TriA = new Vector2(-1f, LobeCenterY);
    private static readonly Vector2 TriB = new Vector2(1f, LobeCenterY);
    private static readonly Vector2 TriC = new Vector2(0f, -1.15f);

    public static Sprite Build(int size, Color mainColor, Color shadeColor)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

        Color outlineColor = mainColor * 0.5f;
        outlineColor.a = 1f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f - size / 2f) / (size * DomainScale);
                float ny = (y + 0.5f - size * VerticalOffsetFraction) / (size * DomainScale);

                Color c;
                if (!InsideHeartUnit(nx, ny))
                {
                    c = new Color(0f, 0f, 0f, 0f);
                }
                else if (!InsideHeartUnit(nx / OutlineInsetFactor, ny / OutlineInsetFactor))
                {
                    // Anillo entre el contorno de verdad y una copia achicada
                    // del mismo corazón — un borde parejo de ancho constante
                    // sin tener que trazar la silueta a mano.
                    c = outlineColor;
                }
                else
                {
                    Color baseColor = ny < -0.5f ? shadeColor : mainColor;

                    float highlightDist = Vector2.Distance(new Vector2(nx, ny), HighlightCenter);
                    float highlightT = Mathf.Clamp01(1f - highlightDist / HighlightRadius);
                    c = Color.Lerp(baseColor, Color.white, highlightT * highlightT * HighlightStrength);
                }

                tex.SetPixel(x, y, c);
            }
        }

        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private static bool InsideHeartUnit(float nx, float ny)
    {
        bool inLeftLobe = (nx + LobeRadius) * (nx + LobeRadius) + (ny - LobeCenterY) * (ny - LobeCenterY) <= LobeRadius * LobeRadius;
        bool inRightLobe = (nx - LobeRadius) * (nx - LobeRadius) + (ny - LobeCenterY) * (ny - LobeCenterY) <= LobeRadius * LobeRadius;
        bool inTriangle = PointInTriangle(nx, ny, TriA, TriB, TriC);

        return inLeftLobe || inRightLobe || inTriangle;
    }

    private static bool PointInTriangle(float px, float py, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Sign(px, py, a, b);
        float d2 = Sign(px, py, b, c);
        float d3 = Sign(px, py, c, a);

        bool hasNeg = d1 < 0f || d2 < 0f || d3 < 0f;
        bool hasPos = d1 > 0f || d2 > 0f || d3 > 0f;

        return !(hasNeg && hasPos);
    }

    private static float Sign(float px, float py, Vector2 a, Vector2 b)
    {
        return (px - b.x) * (a.y - b.y) - (a.x - b.x) * (py - b.y);
    }
}
