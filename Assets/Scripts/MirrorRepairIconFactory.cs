using UnityEngine;

/// <summary>
/// El ícono del cartelito de cada pedazo roto: una moneda delante de un
/// espejo rajado.
///
/// ====================== TIENE QUE DECIRLO SIN TEXTO ======================
///
/// El dibujo carga con la frase entera: "dar dinero" + "arreglar el espejo".
/// Ninguna de las dos mitades sirve sola — una moneda a secas se confunde con
/// comprar cualquier cosa, y un espejo a secas no dice que cuesta.
///
/// ====================== DOS FORMAS GRANDES, NO TRES CHICAS ======================
///
/// El primer intento fue moneda + flecha + espejo, leído como una oración de
/// izquierda a derecha. Renderizado, no funcionaba nada de eso:
///
/// - LA FLECHA ERA UNA CRUZ. Tres píxeles horizontales con uno arriba y otro
///   abajo del medio es un signo más; una punta de flecha necesita esos dos
///   píxeles DETRÁS de la punta. A 16 de ancho no entra una que se lea.
/// - LA RAJA ERAN MANCHAS. Los píxeles no se tocaban entre sí, así que no se
///   leía una línea: se leían cinco cuadraditos oscuros sobre el vidrio.
/// - NINGUNO TENÍA TAMAÑO. Tres cosas en 16x16 dejan unos 5 píxeles para cada
///   una, y con 5 píxeles no hay forma.
///
/// Con dos formas solas, cada una tiene el doble de espacio y las dos se
/// reconocen. La moneda al frente y el espejo detrás, superpuestos: eso ya
/// cuenta la relación entre las dos sin necesidad de una flecha que las una.
///
/// ====================== Y LA RAJA VA EN UN SOLO SENTIDO ======================
///
/// Bajando y hacia el mismo lado, de borde a borde, con UNA rama que se
/// desprende. En zigzag de ida y vuelta se lee como una "W" dibujada encima
/// del vidrio; monótona se lee como algo que se partió. La rama es lo que la
/// separa de una simple rayadura.
/// </summary>
public static class MirrorRepairIconFactory
{
    private static readonly Color Gold = new Color(1f, 0.84f, 0.32f);
    private static readonly Color GoldDark = new Color(0.74f, 0.56f, 0.16f);
    private static readonly Color Glass = new Color(0.68f, 0.82f, 0.96f);
    private static readonly Color GlassDark = new Color(0.47f, 0.62f, 0.78f);
    private static readonly Color Frame = new Color(0.56f, 0.50f, 0.67f);
    private static readonly Color Crack = new Color(0.14f, 0.12f, 0.20f);

    /// <summary>Se dibuja siempre en una grilla de 16 y se escala con
    /// `pixelsPerUnit`: así el dibujo se piensa una sola vez, en píxeles
    /// enteros, y no hay nada que redondear por tamaño.</summary>
    private const int Grid = 16;

    private static Sprite cached;

    public static Sprite Build()
    {
        if (cached != null) return cached;

        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Grid);

        DrawMirror(tex);
        DrawCoin(tex);

        tex.Apply();

        cached = Sprite.Create(tex, new Rect(0, 0, Grid, Grid),
            new Vector2(0.5f, 0.5f), Grid);

        return cached;
    }

    private static void DrawMirror(Texture2D tex)
    {
        const int left = 5;
        const int right = 14;
        const int bottom = 5;
        const int top = 15;

        for (int y = bottom; y <= top; y++)
        {
            for (int x = left; x <= right; x++)
            {
                bool edge = x == left || x == right || y == bottom || y == top;
                ProceduralSpriteUtils.SetPixelSafe(tex, Grid, x, y, edge ? Frame : Glass);
            }
        }

        // Una banda más oscura al pie del cristal: sin ella el vidrio es un
        // bloque celeste plano y no se lee que tiene profundidad.
        for (int x = left + 1; x < right; x++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Grid, x, bottom + 1, GlassDark);
        }

        // La raja, de arriba abajo y siempre hacia el mismo lado.
        int[,] crack =
        {
            { 7, 14 }, { 8, 13 }, { 8, 12 }, { 9, 11 }, { 9, 10 },
            { 10, 9 }, { 10, 8 }, { 11, 7 }, { 11, 6 },
        };

        for (int i = 0; i < crack.GetLength(0); i++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Grid, crack[i, 0], crack[i, 1], Crack);
        }

        // La rama que se desprende hacia el otro lado.
        int[,] branch = { { 8, 10 }, { 7, 9 }, { 6, 8 } };

        for (int i = 0; i < branch.GetLength(0); i++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Grid, branch[i, 0], branch[i, 1], Crack);
        }
    }

    /// <summary>La moneda, al frente y pisando la esquina del espejo: la
    /// superposición es lo que cuenta que una cosa paga la otra.</summary>
    private static void DrawCoin(Texture2D tex)
    {
        const float cx = 4f;
        const float cy = 4f;
        const float radius = 3.6f;

        for (int y = 0; y <= 8; y++)
        {
            for (int x = 0; x <= 8; x++)
            {
                float distance = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                if (distance > radius) continue;

                ProceduralSpriteUtils.SetPixelSafe(tex, Grid, x, y,
                    distance > radius - 1.1f ? GoldDark : Gold);
            }
        }

        // La ranura del centro. Un disco dorado liso se confunde con una
        // pelota; la marca es lo que lo vuelve una moneda.
        for (int y = 3; y <= 5; y++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Grid, 4, y, GoldDark);
        }
    }
}
