using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gatito generado por código, sin arte propio — mismo criterio que
/// `RatSpriteFactory`/`SnakeSpriteFactory` (cuadrados y rectángulos sobre una
/// textura transparente, borde negro de 1px al final vía
/// `ProceduralSpriteUtils`), pero con tres piezas distintas porque el gato
/// vive dos vidas en la mecánica (ver `TrappedCat`):
///
/// - SENTADO (`GetSittingFrames`): la pose de cuando está atrapado en la
///   jaula. Casi no se mueve — cambia la cabeza y la cola un pixel de lado a
///   lado, justo para que se lea que está vivo y que QUIERE salir, no que es
///   un adorno.
/// - FLOTANDO (`GetFloatingSprite`): la pose de "pan", acostado con las patas
///   dobladas, de cuando ya lo rescataron y levita girando sobre sí mismo. Es
///   un solo sprite y no una animación, porque el movimiento se lo da la
///   rotación del transform.
/// - CABECITA (`HeadIcon`): el confeti de la lluvia de pantalla (ver
///   `CatRainOverlay`), en blanco para que se tiña de cualquier color.
///
/// A diferencia del resto de las fábricas, acá los sprites se piden por
/// ÍNDICE DE PALETA (`PaletteCount`) y se cachean por índice: cada gato que
/// sale en el mapa elige una al azar, así no son todos clones, y la lluvia de
/// gatitos puede mezclar las cinco. Se cachea por índice (int) y no por Color
/// a propósito: un Dictionary con Color de clave compara floats, y un redondeo
/// distinto generaría la textura de nuevo cada vez sin que se note.
/// </summary>
public static class CatSpriteFactory
{
    private const int Size = 24;
    private const int FrameCount = 4;

    /// <summary>Cuántas paletas distintas hay — cada gato del mapa elige una
    /// al azar en `TrappedCat`, y la lluvia de pantalla las mezcla todas.</summary>
    public const int PaletteCount = 5;

    private static readonly Color[] BodyColors =
    {
        new Color(0.88f, 0.55f, 0.25f),   // naranja atigrado
        new Color(0.55f, 0.57f, 0.62f),   // gris
        new Color(0.22f, 0.21f, 0.27f),   // negro
        new Color(0.93f, 0.93f, 0.95f),   // blanco
        new Color(0.95f, 0.82f, 0.6f)     // crema
    };

    private static readonly Color[] BellyColors =
    {
        new Color(0.98f, 0.85f, 0.7f),
        new Color(0.82f, 0.84f, 0.88f),
        new Color(0.34f, 0.33f, 0.4f),
        new Color(1f, 1f, 1f),
        new Color(1f, 0.96f, 0.88f)
    };

    private static readonly Color[] StripeColors =
    {
        new Color(0.72f, 0.38f, 0.14f),
        new Color(0.38f, 0.4f, 0.45f),
        new Color(0.13f, 0.12f, 0.16f),
        new Color(0.78f, 0.78f, 0.82f),
        new Color(0.8f, 0.45f, 0.3f)
    };

    private static readonly Color EyeColor = new Color(0.45f, 0.95f, 0.55f);
    private static readonly Color NoseColor = new Color(0.95f, 0.55f, 0.6f);
    private static readonly Color OutlineColor = new Color(0f, 0f, 0f, 1f);

    private static readonly Dictionary<int, Sprite[]> sittingCache = new Dictionary<int, Sprite[]>();
    private static readonly Dictionary<int, Sprite> floatCache = new Dictionary<int, Sprite>();
    private static readonly Dictionary<int, Sprite> floatBackCache = new Dictionary<int, Sprite>();

    /// <summary>Pose de "pan": acostado con las patitas dobladas debajo, visto
    /// desde arriba. Es la pose del gato ya rescatado, que no camina sino que
    /// flota girando sobre sí mismo (ver `TrappedCat`).
    ///
    /// Es UN solo sprite y no una animación, a propósito: el movimiento se lo
    /// da el giro del transform, así que animar cuadros encima solo agregaría
    /// ruido. Y por eso mismo está dibujado SIMÉTRICO a lo ancho y compacto —
    /// tiene que leerse como gato en cualquier ángulo de giro, no solo
    /// derecho.</summary>
    public static Sprite GetFloatingSprite(int palette)
    {
        palette = Clamp(palette);
        if (!floatCache.TryGetValue(palette, out Sprite sprite))
        {
            sprite = BuildFloating(palette, back: false);
            floatCache[palette] = sprite;
        }
        return sprite;
    }

    /// <summary>La MISMA pose de pan pero vista por el otro lado: el lomo, sin
    /// carita. Existe por una sola razón, y es el giro del gato rescatado.
    ///
    /// `TrappedCat` no lo hace girar en Z (eso se veía como una calcomanía
    /// dando vueltas): lo hace girar como una MONEDA, achicando y estirando el
    /// ancho con la escala del transform. Pero una moneda que gira muestra sus
    /// dos caras, y espejar la cara de adelante no alcanza — con los ojos y el
    /// hocico siempre a la vista, el cerebro lee "gato aplastándose" en vez de
    /// "gato dando vueltas". Con esta segunda cara, cuando el giro pasa de
    /// perfil el gato aparece de espaldas, y ahí sí se lee volumen.
    ///
    /// Dibuja el lomo de verdad y no una cara en blanco: rayas marcadas,
    /// orejas vistas por detrás (rellenas del color de la raya, no del
    /// interior rosa) y la cola enroscada para el otro lado, que es la pista
    /// que confirma que el bicho se dio vuelta.</summary>
    public static Sprite GetFloatingBackSprite(int palette)
    {
        palette = Clamp(palette);
        if (!floatBackCache.TryGetValue(palette, out Sprite sprite))
        {
            sprite = BuildFloating(palette, back: true);
            floatBackCache[palette] = sprite;
        }
        return sprite;
    }

    /// <summary>El gato DEL JUGADOR: el que cae con el en paracaidas y lo
    /// acompana todo el tutorial (ver `TutorialCat`).
    ///
    /// Es la paleta negra (indice 2) pero con el contorno DORADO en vez de
    /// negro. Esa es toda la diferencia, y alcanza: un gato negro sobre el piso
    /// oscuro de la torre seria una mancha sin silueta, y el borde dorado lo
    /// recorta ademas de decir, sin una palabra, que no es un gato cualquiera —
    /// el dorado es el color que este juego usa para la energia y para lo
    /// valioso.
    ///
    /// Se cachea aparte de `floatCache` porque es el mismo indice de paleta con
    /// otro contorno: meterlo en la misma cache lo haria pisarse con el gato
    /// negro comun.</summary>
    public static Sprite PlayerCat => playerCat != null ? playerCat : (playerCat = BuildFloating(PlayerCatPalette, false, PlayerCatOutline));

    public static Sprite PlayerCatBack => playerCatBack != null ? playerCatBack : (playerCatBack = BuildFloating(PlayerCatPalette, true, PlayerCatOutline));

    private const int PlayerCatPalette = 2;
    private static readonly Color PlayerCatOutline = new Color(1f, 0.85f, 0.3f);

    private static Sprite playerCat;
    private static Sprite playerCatBack;

    private static Sprite BuildFloating(int palette, bool back)
    {
        return BuildFloating(palette, back, OutlineColor);
    }

    private static Sprite BuildFloating(int palette, bool back, Color outline)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        Color body = BodyColors[palette];
        Color belly = BellyColors[palette];
        Color stripe = StripeColors[palette];

        // Cuerpo ovalado acostado. Se dibuja fila por fila con el ancho
        // sacado de la ecuación de la elipse, que a 24px da una curva mucho
        // más limpia que apilar rectángulos a ojo.
        DrawEllipse(tex, 12, 10, 6.5f, 4.5f, body);

        // Panza más clara al frente, donde se apoyan las patas.
        DrawEllipse(tex, 12, 8, 4f, 2f, belly);

        // Patitas dobladas asomando apenas por debajo — lo que hace que se
        // lea "acostado con las patas metidas" y no "flotando de panza".
        ProceduralSpriteUtils.DrawRect(tex, Size, 9, 6, 1, 0, belly);
        ProceduralSpriteUtils.DrawRect(tex, Size, 15, 6, 1, 0, belly);

        // Rayas del lomo.
        ProceduralSpriteUtils.DrawRect(tex, Size, 8, 12, 0, 1, stripe);
        ProceduralSpriteUtils.DrawRect(tex, Size, 12, 13, 0, 1, stripe);
        ProceduralSpriteUtils.DrawRect(tex, Size, 16, 12, 0, 1, stripe);

        // Cabeza arriba del óvalo, con orejas.
        DrawEllipse(tex, 12, 16, 3.5f, 3f, body);

        if (back)
        {
            // DE ESPALDAS. Las orejas se ven por detrás, o sea rellenas del
            // color oscuro de la raya en vez del interior claro, y el lomo
            // lleva su propio rayado que sube por la nuca. Nada de ojos ni
            // hocico: eso es justamente lo que delata el lado.
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 9, 18, stripe);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 9, 19, stripe);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 15, 18, stripe);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 15, 19, stripe);

            // Nuca rayada: dos rayitas que bajan por el medio de la cabeza y
            // se juntan en una. Suaves a propósito — lo que delata el lado es
            // que NO hay ojos ni hocico, y un dibujo fuerte acá competiría
            // con eso y volvería a parecer una cara.
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 11, 15, stripe);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 11, 16, stripe);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 13, 15, stripe);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 13, 16, stripe);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 12, 17, stripe);

            // Dos rayas más sobre el lomo: de espaldas se ve el espinazo
            // entero, así que el rayado es más tupido que de frente.
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 10, 13, stripe);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 14, 13, stripe);

            // La cola cruza para el OTRO costado. Es la pista que confirma el
            // giro: el ojo la sigue pasar de un lado al otro y ahí entiende
            // que el gato dio media vuelta, no que se aplastó.
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 5, 8, stripe);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 4, 9, stripe);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 4, 11, stripe);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 5, 12, stripe);
        }
        else
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 9, 18, body);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 9, 19, stripe);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 15, 18, body);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 15, 19, stripe);

            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 10, 16, EyeColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 14, 16, EyeColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 12, 15, NoseColor);

            // Cola enroscada contra el costado, como duerme un gato.
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 19, 8, stripe);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 20, 9, stripe);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 20, 11, stripe);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 19, 12, stripe);
        }

        ProceduralSpriteUtils.ApplyOutline(tex, Size, outline);
        tex.Apply();

        return Create(tex);
    }

    /// <summary>Elipse rellena centrada en (cx, cy). Vive acá y no en
    /// `ProceduralSpriteUtils` porque es la única pose de toda la familia que
    /// necesita curvas: el resto se arma con cuadrados y rectángulos.</summary>
    private static void DrawEllipse(Texture2D tex, int cx, int cy, float radiusX, float radiusY, Color color)
    {
        int stepsY = Mathf.CeilToInt(radiusY);

        for (int dy = -stepsY; dy <= stepsY; dy++)
        {
            float normalized = dy / radiusY;
            if (Mathf.Abs(normalized) > 1f) continue;

            int halfWidth = Mathf.RoundToInt(radiusX * Mathf.Sqrt(1f - normalized * normalized));
            for (int dx = -halfWidth; dx <= halfWidth; dx++)
            {
                ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx + dx, cy + dy, color);
            }
        }
    }

    /// <summary>Paleta al azar — la elige cada gato al nacer.</summary>
    public static int RandomPalette()
    {
        return Random.Range(0, PaletteCount);
    }

    public static Sprite[] GetSittingFrames(int palette)
    {
        palette = Clamp(palette);
        if (!sittingCache.TryGetValue(palette, out Sprite[] frames))
        {
            frames = new Sprite[FrameCount];
            for (int i = 0; i < FrameCount; i++) frames[i] = BuildSitting(palette, i);
            sittingCache[palette] = frames;
        }
        return frames;
    }

    /// <summary>Cabecita de gato suelta, para la lluvia de confeti de
    /// pantalla (ver `CatRainOverlay`). Es un caso aparte del resto de esta
    /// fábrica por dos motivos:
    ///
    /// Primero, se dibuja TODA EN BLANCO: no tiene paleta propia porque el
    /// color se lo pone el tinte del `Image` que la muestra, y así un solo
    /// sprite sirve para confeti de cualquier color sin generar una textura
    /// por color.
    ///
    /// Segundo, los ojos y el hocico son AGUJEROS transparentes en vez de
    /// pixeles de color. Con un tinte plano encima, un ojo dibujado se teñiría
    /// igual que la cara y desaparecería; el agujero sigue leyéndose como ojo
    /// sea cual sea el color, que es lo que mantiene la silueta de gato
    /// reconocible al tamaño de un confeti.</summary>
    public static Sprite HeadIcon => headIcon != null ? headIcon : (headIcon = BuildHeadIcon());

    private static Sprite headIcon;

    private static Sprite BuildHeadIcon()
    {
        const int size = 16;
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(size);

        // Cara: un bloque con las cuatro esquinas comidas, que a este tamaño
        // es lo que lee como cabeza redonda.
        for (int y = 2; y <= 10; y++)
        {
            for (int x = 3; x <= 12; x++)
            {
                bool corner = (x == 3 || x == 12) && (y == 2 || y == 10);
                if (!corner) ProceduralSpriteUtils.SetPixelSafe(tex, size, x, y, Color.white);
            }
        }

        // Orejas en triángulo, apoyadas arriba de la cara.
        for (int x = 3; x <= 5; x++) ProceduralSpriteUtils.SetPixelSafe(tex, size, x, 11, Color.white);
        ProceduralSpriteUtils.SetPixelSafe(tex, size, 4, 12, Color.white);
        ProceduralSpriteUtils.SetPixelSafe(tex, size, 5, 12, Color.white);
        ProceduralSpriteUtils.SetPixelSafe(tex, size, 5, 13, Color.white);

        for (int x = 10; x <= 12; x++) ProceduralSpriteUtils.SetPixelSafe(tex, size, x, 11, Color.white);
        ProceduralSpriteUtils.SetPixelSafe(tex, size, 10, 12, Color.white);
        ProceduralSpriteUtils.SetPixelSafe(tex, size, 11, 12, Color.white);
        ProceduralSpriteUtils.SetPixelSafe(tex, size, 10, 13, Color.white);

        // Ojos y hocico calados (ver el comentario de arriba).
        Color hole = new Color(0f, 0f, 0f, 0f);
        ProceduralSpriteUtils.SetPixelSafe(tex, size, 6, 7, hole);
        ProceduralSpriteUtils.SetPixelSafe(tex, size, 9, 7, hole);
        ProceduralSpriteUtils.SetPixelSafe(tex, size, 7, 4, hole);
        ProceduralSpriteUtils.SetPixelSafe(tex, size, 8, 4, hole);

        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private static int Clamp(int palette)
    {
        return Mathf.Clamp(palette, 0, PaletteCount - 1);
    }

    /// <summary>Pose sentada, de frente. El "frameIndex" solo mueve la cabeza
    /// y la cola un pixel: dentro de la jaula el gato tiene que verse
    /// inquieto, no caminando.</summary>
    private static Sprite BuildSitting(int palette, int frameIndex)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        Color body = BodyColors[palette];
        Color belly = BellyColors[palette];
        Color stripe = StripeColors[palette];

        // Un pixel de lado a lado para la cabeza, y la cola flickeando con el
        // doble de recorrido (es lo que más se nota desde lejos).
        int headShift = frameIndex == 1 ? 1 : (frameIndex == 3 ? -1 : 0);
        int tailShift = frameIndex % 2 == 0 ? 0 : 1;

        // Ancas abajo (ancho), pecho arriba (angosto) — la silueta clásica de
        // gato sentado visto de frente.
        ProceduralSpriteUtils.DrawRect(tex, Size, 12, 7, 3, 2, body);
        ProceduralSpriteUtils.DrawRect(tex, Size, 12, 10, 2, 2, body);
        ProceduralSpriteUtils.DrawRect(tex, Size, 12, 9, 1, 2, belly);

        // Patitas delanteras apoyadas.
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 10, 5, belly);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 14, 5, belly);

        int hx = 12 + headShift;
        ProceduralSpriteUtils.DrawSquare(tex, Size, hx, 15, 2, body);

        // Orejas en triángulo (base de 1px y punta de 1px, lo mínimo que se
        // lee como oreja de gato a este tamaño).
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, hx - 2, 18, body);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, hx - 2, 19, stripe);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, hx + 2, 18, body);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, hx + 2, 19, stripe);

        // Hocico claro + ojos + naricita.
        ProceduralSpriteUtils.DrawRect(tex, Size, hx, 14, 1, 0, belly);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, hx - 1, 16, EyeColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, hx + 1, 16, EyeColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, hx, 14, NoseColor);

        // Cola curvada al costado derecho.
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 16, 6, stripe);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 17, 7 + tailShift, stripe);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 17, 8 + tailShift, stripe);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 16, 9 + tailShift, stripe);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, OutlineColor);
        tex.Apply();

        return Create(tex);
    }

    /// <summary>Pixels Per Unit (32) más grande que el lienzo (24) a propósito,
    /// mismo truco que la Rata: el gato renderiza a 0.75 unidades de mundo en
    /// vez de 1, así se lee chiquito al lado del jugador y de los goblins.</summary>
    private static Sprite Create(Texture2D tex)
    {
        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 32);
    }
}
