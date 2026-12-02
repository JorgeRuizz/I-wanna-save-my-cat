using UnityEngine;

/// <summary>
/// El paracaídas de la caída al techo (ver `RooftopArrival`), dibujado por
/// código como el resto del arte de estas sesiones.
///
/// QUÉ CAMBIÓ RESPECTO DEL PRIMERO, porque las tres cosas eran el mismo error:
/// dibujarlo como si fuera un bicho más.
///
/// - **Las cuerdas se dibujan DESPUÉS del contorno.** Antes iban antes, así que
///   el pase de contorno les pintaba un borde negro a cada una y cuatro líneas
///   de un píxel se convertían en cuatro barras negras gruesas. Eso es lo que se
///   veía en pantalla: no eran cuerdas, era un pulpo.
/// - **La cúpula es más ancha que alta y tiene el borde festoneado.** Una
///   semicircunferencia lisa se lee como una burbuja; los gajos con el borde
///   ondulado son lo que dice "paracaídas" de un vistazo.
/// - **El pivote está abajo, donde las cuerdas convergen.** Ese punto es el
///   arnés, o sea donde se engancha el que cuelga. Con el pivote al centro había
///   que compensar a mano cada vez que se colocaba, y ahí es donde se
///   desacomodaba respecto del jugador y del gato.
/// </summary>
public static class ParachuteSpriteFactory
{
    private const int Width = 26;
    // 20 y no 24: con la cupula mas alta, su punta se adelgazaba hasta quedar
    // en una columna de un pixel — un pico, no un domo. Medido dibujandolo en
    // ASCII antes de compilar, que es como se vio que estaba mal.
    private const int Height = 20;

    /// <summary>Dónde termina la cúpula y empiezan las cuerdas.</summary>
    private const int CordTop = 10;

    private static readonly Color Warm = new Color(0.9f, 0.33f, 0.3f);
    private static readonly Color Pale = new Color(0.96f, 0.93f, 0.88f);
    private static readonly Color Cord = new Color(0.82f, 0.78f, 0.7f);
    private static readonly Color Outline = new Color(0f, 0f, 0f, 1f);

    private static Sprite canopy;

    public static Sprite Canopy => canopy != null ? canopy : (canopy = Build());

    private static Sprite Build()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Width, Height);

        int centerX = Width / 2;

        // --- La cúpula: media elipse ANCHA. El ancho mayor que el alto es lo
        // que la separa de una burbuja.
        // El radio vertical es MAYOR que las filas que de verdad se dibujan, a
        // proposito: asi la elipse se corta antes de cerrarse y el domo termina
        // redondo y ancho en vez de en punta.
        float radiusX = 12.5f;
        float radiusY = 12f;

        for (int y = CordTop; y < Height; y++)
        {
            float dy = (y - CordTop) / radiusY;
            float halfWidth = radiusX * Mathf.Sqrt(Mathf.Max(0f, 1f - dy * dy));

            int half = Mathf.RoundToInt(halfWidth);

            for (int x = centerX - half; x <= centerX + half; x++)
            {
                // Gajos de cuatro píxeles. Más finos se mezclan en una textura
                // gris; más anchos y se ven dos colores pegados en vez de un
                // paracaídas.
                bool stripe = ((x - centerX + 40) / 4) % 2 == 0;

                // El festón: en la fila de abajo de cada gajo par se come un
                // píxel, y eso basta para que el borde deje de ser una línea
                // recta.
                if (y == CordTop && stripe) continue;

                ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x, y, stripe ? Warm : Pale);
            }
        }

        // El contorno va ACÁ, con la cúpula sola. Las cuerdas vienen después
        // justamente para que no se las coma.
        ProceduralSpriteUtils.ApplyOutline(tex, Width, Height, Outline);

        // --- Las cuerdas: cuatro líneas de un píxel que convergen en el arnés.
        int harnessX = centerX;
        int[] anchors = { centerX - 9, centerX - 4, centerX + 4, centerX + 9 };

        foreach (int anchor in anchors)
        {
            for (int y = 0; y < CordTop; y++)
            {
                float t = (float)y / CordTop;
                int x = Mathf.RoundToInt(Mathf.Lerp(harnessX, anchor, t));

                ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x, y, Cord);
            }
        }

        tex.Apply();

        // Pivote abajo al centro: el arnés. Colocarlo es poner ese punto en la
        // cabeza de quien cuelga, sin compensar nada.
        return Sprite.Create(tex, new Rect(0, 0, Width, Height), new Vector2(0.5f, 0f), 16f);
    }
}
