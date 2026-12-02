using UnityEngine;

/// <summary>
/// Generador de un sprite de "planeta Tierra" por código — reemplaza al
/// corazón como núcleo visual del Centro de Energía (ver
/// `EnergyCenterEffects`) a pedido del usuario: una esfera azul (océano)
/// con una masa de tierra verde con la silueta de América — ancha arriba
/// (Norteamérica), angosta al medio (el istmo centroamericano) y ancha de
/// nuevo abajo (Sudamérica) terminando en punta (la Patagonia). No busca
/// ser un mapa preciso, solo que se lea como "la Tierra" de un vistazo, sin
/// necesitar arte propio.
///
/// Mismo truco de "brillo" que `HeartSpriteFactory` (reflejo claro arriba a
/// la izquierda + borde más oscuro, más un sombreado suave hacia abajo para
/// vender la curva de la esfera) para que se sienta de la misma familia
/// visual que el resto de los íconos "gomosos" de este juego — pero es una
/// clase totalmente separada: `HeartSpriteFactory` sigue existiendo tal
/// cual para el Orbe Orbital del jugador, que no cambia.
/// </summary>
public static class EarthSpriteFactory
{
    /// <summary>Qué tan grande queda el planeta dibujado respecto al tamaño
    /// nativo del sprite (a escala 1, en unidades del mundo) — pública por
    /// el mismo motivo que `HeartSpriteFactory.DomainScale` (EnergyCenterEffects
    /// necesita saber hasta dónde llega el borde de verdad para las chispas
    /// de electricidad).</summary>
    public const float DomainScale = 0.42f;

    // ====================== NO ES UNA BOLA, ES UN POLIEDRO ======================
    //
    // Pedido: bordes planos de muchas caras, "como dos hexágonos
    // combinados". Dos hexágonos girados 30° uno respecto del otro dan un
    // DODECAGONO, doce caras.
    //
    // PERO SON DIEZ, Y ES A PROPOSITO. El Centro se dibuja a unos 60 píxeles
    // de pantalla, y renderizado a ese tamaño el dodecágono vuelve a leerse
    // casi redondo — o sea que cumplía la figura descrita y fallaba en lo que
    // se pedía, que era que NO pareciera una canica lisa. Con diez las caras
    // se distinguen de un vistazo y sigue siendo "muchas caras".
    //
    // Cambiarlo es esta sola constante: 12 para los dos hexágonos exactos,
    // 8 si se lo quiere todavía más facetado.
    private const int FaceCount = 10;

    /// <summary>La apotema de un polígono regular de circunradio 1: a qué
    /// distancia del centro queda el MEDIO de cada cara.
    ///
    /// Se conserva el CIRCUNRADIO —no la apotema— igual a `GlobeRadius` para
    /// que el sprite siga midiendo lo mismo: `VisibleRadiusFraction` lo leen
    /// otros cuerpos y las chispas de `EnergyCenterEffects` para saber dónde
    /// termina el planeta, y encogerlo los habría desalineado a todos.</summary>
    private static readonly float ApothemFactor = Mathf.Cos(Mathf.PI / FaceCount);

    private const float GlobeRadius = 0.95f;
    /// <summary>Radio visible real del planeta, relativo al tamaño del sprite.
    /// Otros cuerpos generados usan este valor para compartir exactamente sus
    /// bounds sin depender de la cantidad de píxeles transparentes.</summary>
    public const float VisibleRadiusFraction = GlobeRadius * DomainScale;
    private const float OutlineInsetFactor = 0.93f;
    private static readonly Vector2 HighlightCenter = new Vector2(-0.35f, 0.4f);
    private const float HighlightRadius = 0.55f;
    private const float HighlightStrength = 0.6f;
    private const float ShadeStartY = -0.25f;
    private const float ShadeStrength = 0.35f;

    private const float LandTopY = 0.72f;
    private const float LandBottomY = -0.80f;

    private struct LandPoint
    {
        public readonly float T, Left, Right;
        public LandPoint(float t, float left, float right) { T = t; Left = left; Right = right; }
    }

    // Perfil de la masa de tierra de arriba (t=0, "Norteamérica") a abajo
    // (t=1, la punta de "Patagonia") — izquierda/derecha en el mismo
    // espacio normalizado -1..1 que el resto del dibujo. El angostamiento
    // fuerte alrededor de t=0.36 es el "istmo" centroamericano entre los
    // dos bultos anchos (Norte y Sudamérica); verificado antes de escribir
    // esto con una previsualización en ASCII para confirmar que de verdad
    // se lee como dos masas conectadas por un cuello angosto, no como un
    // triángulo liso.
    private static readonly LandPoint[] LandProfile =
    {
        new LandPoint(0.00f, -0.50f, 0.35f),
        new LandPoint(0.10f, -0.60f, 0.50f),
        new LandPoint(0.22f, -0.35f, 0.30f),
        new LandPoint(0.30f, -0.15f, 0.10f),
        new LandPoint(0.36f, -0.08f, 0.02f),
        new LandPoint(0.42f, -0.10f, 0.18f),
        new LandPoint(0.50f, -0.20f, 0.45f),
        new LandPoint(0.58f, -0.30f, 0.38f),
        new LandPoint(0.66f, -0.28f, 0.25f),
        new LandPoint(0.76f, -0.18f, 0.14f),
        new LandPoint(0.88f, -0.07f, 0.05f),
        new LandPoint(1.00f, 0.00f, 0.00f),
    };

    public static Sprite Build(int size, Color oceanColor, Color landColor)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

        Color outlineColor = oceanColor * 0.45f;
        outlineColor.a = 1f;

        float apothem = GlobeRadius * ApothemFactor;
        float outlineApothem = apothem * OutlineInsetFactor;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f - size / 2f) / (size * DomainScale);
                float ny = (y + 0.5f - size / 2f) / (size * DomainScale);
                // Cuánto se aleja del centro medido CONTRA LAS CARAS, no en
                // línea recta: es lo que convierte el círculo en polígono.
                float reach = FaceReach(nx, ny);

                Color c;
                if (reach > apothem)
                {
                    c = new Color(0f, 0f, 0f, 0f);
                }
                else if (reach > outlineApothem)
                {
                    c = outlineColor;
                }
                else
                {
                    Color baseColor = IsLand(nx, ny) ? landColor : oceanColor;

                    if (ny < ShadeStartY)
                    {
                        float shadeT = Mathf.Clamp01((ShadeStartY - ny) / (GlobeRadius + ShadeStartY));
                        baseColor = Color.Lerp(baseColor, baseColor * (1f - ShadeStrength), shadeT);
                    }

                    float highlightDist = Vector2.Distance(new Vector2(nx, ny), HighlightCenter);
                    float highlightT = Mathf.Clamp01(1f - highlightDist / HighlightRadius);
                    c = Color.Lerp(baseColor, Color.white, highlightT * highlightT * HighlightStrength);
                    c.a = 1f;
                }

                tex.SetPixel(x, y, c);
            }
        }

        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    /// <summary>La proyección más grande del punto sobre las normales de las
    /// caras. Comparada contra la apotema dice si está adentro del polígono:
    /// es la misma cuenta que `d2 > r²` para un círculo, pero con doce
    /// direcciones en vez de todas.</summary>
    private static float FaceReach(float nx, float ny)
    {
        float worst = 0f;

        for (int k = 0; k < FaceCount; k++)
        {
            float angle = k * (2f * Mathf.PI / FaceCount);
            float projected = nx * Mathf.Cos(angle) + ny * Mathf.Sin(angle);

            if (projected > worst) worst = projected;
        }

        return worst;
    }

    private static bool IsLand(float nx, float ny)
    {
        if (ny > LandTopY || ny < LandBottomY) return false;

        float t = (LandTopY - ny) / (LandTopY - LandBottomY);

        for (int i = 0; i < LandProfile.Length - 1; i++)
        {
            LandPoint a = LandProfile[i];
            LandPoint b = LandProfile[i + 1];
            if (t < a.T || t > b.T) continue;

            float f = Mathf.Approximately(b.T, a.T) ? 0f : (t - a.T) / (b.T - a.T);
            float left = Mathf.Lerp(a.Left, b.Left, f);
            float right = Mathf.Lerp(a.Right, b.Right, f);
            return nx >= left && nx <= right;
        }

        return false;
    }
}
