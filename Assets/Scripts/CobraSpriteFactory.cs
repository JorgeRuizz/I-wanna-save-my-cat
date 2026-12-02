using UnityEngine;

/// <summary>
/// La Cobra: la serpiente domada que acompaña al jugador (ver `CobraCompanion`).
///
/// ====================== SE ARRASTRA COMO LAS DEMÁS ======================
///
/// La primera versión andaba ERGUIDA todo el tiempo: un tótem de 1.5 celdas
/// dando saltos, el doble de grande que las serpientes del mapa y moviéndose
/// como ninguna de ellas. El rediseño pedido la devuelve al piso: EN JUEGO usa
/// exactamente la geometría de la serpiente enemiga (`SnakeSpriteFactory` —
/// mismos 32 píxeles, mismos 5 segmentos en "S", mismo pivote), así que mide y
/// repta IGUAL que sus hermanas. Lo que la distingue es la CABEZA: la capucha
/// abierta con sus marcas amarillas y los ojos rojos, visible de lejos.
///
/// La pose erguida no se tiró: quedó como el ÍCONO (`Still`, el de la tienda y
/// el pickup), donde una silueta de cobra parada dice "cobra" mejor que una
/// viborita en S.
///
/// LA SILUETA ESTÁ EN TABLAS, NO EN FÓRMULAS. Cada fila tiene su medio ancho
/// escrito a mano. La primera versión la calculaba con elipses y senos, y salió
/// un tótem: la capucha quedaba más angosta que la cabeza y las marcas se le
/// salían por los costados. Con la silueta escrita, lo que se dibuja es lo que
/// se diseñó — y se puede revisar leyendo los números, que es como se encontró
/// que estaba mal.
///
/// La capucha abre y cierra en los cuatro cuadros. No es decoración: una cobra
/// quieta con la capucha fija se lee como un dibujo, y ese latido la mantiene
/// viva sin tener que moverla de sitio.
/// </summary>
public static class CobraSpriteFactory
{
    private const int Size = 24;
    private const int FrameCount = 4;

    /// <summary>Medio ancho de la cola enroscada, de abajo hacia arriba.</summary>
    private static readonly int[] TailHalfWidths = { 4, 7, 6, 3 };

    /// <summary>Medio ancho de la capucha, de abajo hacia arriba. Se multiplica
    /// por cuánto está abierta.</summary>
    private static readonly int[] HoodHalfWidths = { 3, 5, 6, 6, 5, 3 };

    /// <summary>Medio ancho de la cabeza.</summary>
    private static readonly int[] HeadHalfWidths = { 2, 2, 1 };

    private const int BodyBottom = 4;
    private const int BodyTop = 11;
    private const int HoodBottom = 12;
    private const int HeadBottom = 18;

    private static readonly Color Body = new Color(0.27f, 0.62f, 0.3f);
    private static readonly Color BodyLit = new Color(0.42f, 0.8f, 0.42f);
    private static readonly Color Belly = new Color(0.86f, 0.9f, 0.62f);
    private static readonly Color HoodMark = new Color(0.97f, 0.86f, 0.33f);
    /// <summary>El rojo propio de la Cobra, que NO es el de los enemigos.
    ///
    /// ESTA COBRA ES ALIADA: la dibuja `CobraCompanion`, la serpiente que
    /// la habilidad encanta con musica para que pelee de tu lado. Llego a
    /// leer `EnemyEyeColor.Red` por error, y el rojo de los enemigos en
    /// algo que pelea con vos es justo lo que ese color no tiene que
    /// decir. Tirando a sangre y no a naranja, sigue siendo una serpiente
    /// sin confundirse con las del agujero.</summary>
    private static readonly Color EyeColor = new Color(0.95f, 0.25f, 0.2f);
    private static readonly Color VenomColor = new Color(0.55f, 0.95f, 0.35f);
    private static readonly Color Outline = new Color(0f, 0f, 0f, 1f);

    private static Sprite[] frames;
    private static Sprite venom;

    private static Sprite[] crawlHorizontal;
    private static Sprite[] crawlVertical;

    /// <summary>La pose erguida, SOLO para íconos (tienda, pickup). En juego
    /// la Cobra repta con `HorizontalFrames`/`VerticalFrames`.</summary>
    public static Sprite Still => ErectFrames[0];

    private static Sprite[] ErectFrames => frames != null ? frames : (frames = BuildFrames());

    /// <summary>Los cuadros de arrastre, con la geometría de la serpiente
    /// enemiga: cabeza a la IZQUIERDA (se espeja con flipX para la derecha).</summary>
    public static Sprite[] HorizontalFrames =>
        crawlHorizontal ?? (crawlHorizontal = BuildCrawlSet(true));

    /// <summary>Cabeza hacia ABAJO; se reusa para subir, igual que la enemiga.</summary>
    public static Sprite[] VerticalFrames =>
        crawlVertical ?? (crawlVertical = BuildCrawlSet(false));

    public static Sprite Venom => venom != null ? venom : (venom = BuildVenom());

    // ====================== el arrastre ======================

    private const int CrawlSize = 32;
    private const int CrawlSegments = 5;
    private const float CrawlWave = 4f;

    private static Sprite[] BuildCrawlSet(bool horizontal)
    {
        Sprite[] result = new Sprite[FrameCount];
        for (int i = 0; i < FrameCount; i++) result[i] = BuildCrawlFrame(horizontal, i);
        return result;
    }

    /// <summary>Un cuadro reptando. Es la receta de `SnakeSpriteFactory` con
    /// la identidad de la cobra encima: paleta más viva, ojos rojos y — lo que
    /// la define — la CAPUCHA: dos aletas pegadas a la cabeza con una marca
    /// amarilla cada una. En 32 píxeles, dos aletas y dos marcas alcanzan y
    /// sobran; más detalle se volvería ruido.</summary>
    private static Sprite BuildCrawlFrame(bool horizontal, int frameIndex)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(CrawlSize);

        float spacing = CrawlSize / (float)(CrawlSegments + 1);
        float phase = frameIndex * (2f * Mathf.PI / FrameCount);

        for (int i = 0; i < CrawlSegments; i++)
        {
            bool isHead = i == 0;
            bool isTail = i == CrawlSegments - 1;
            int half = isHead ? 4 : (isTail ? 2 : 3);

            float along = (i + 1) * spacing;
            float wave = CrawlWave * Mathf.Sin(phase + i * 1.1f);

            int cx = horizontal ? Mathf.RoundToInt(along) : Mathf.RoundToInt(CrawlSize / 2f + wave);
            int cy = horizontal ? Mathf.RoundToInt(CrawlSize / 2f + wave) : Mathf.RoundToInt(along);

            Color color = isHead ? Body : (i % 2 == 0 ? Body : BodyLit);
            ProceduralSpriteUtils.DrawSquare(tex, CrawlSize, cx, cy, half, color);

            if (!isHead) continue;

            // La capucha: una aleta a cada costado de la cabeza, con su marca.
            int fx = horizontal ? cx + 1 : cx;
            int fy = horizontal ? cy : cy + 1;

            if (horizontal)
            {
                ProceduralSpriteUtils.DrawSquare(tex, CrawlSize, fx, cy - 4, 1, BodyLit);
                ProceduralSpriteUtils.DrawSquare(tex, CrawlSize, fx, cy + 4, 1, BodyLit);
                ProceduralSpriteUtils.SetPixelSafe(tex, CrawlSize, fx, cy - 4, HoodMark);
                ProceduralSpriteUtils.SetPixelSafe(tex, CrawlSize, fx, cy + 4, HoodMark);

                ProceduralSpriteUtils.SetPixelSafe(tex, CrawlSize, cx - 2, cy - 1, EyeColor);
                ProceduralSpriteUtils.SetPixelSafe(tex, CrawlSize, cx - 2, cy + 1, EyeColor);
            }
            else
            {
                ProceduralSpriteUtils.DrawSquare(tex, CrawlSize, cx - 4, fy, 1, BodyLit);
                ProceduralSpriteUtils.DrawSquare(tex, CrawlSize, cx + 4, fy, 1, BodyLit);
                ProceduralSpriteUtils.SetPixelSafe(tex, CrawlSize, cx - 4, fy, HoodMark);
                ProceduralSpriteUtils.SetPixelSafe(tex, CrawlSize, cx + 4, fy, HoodMark);

                ProceduralSpriteUtils.SetPixelSafe(tex, CrawlSize, cx - 1, cy - 2, EyeColor);
                ProceduralSpriteUtils.SetPixelSafe(tex, CrawlSize, cx + 1, cy - 2, EyeColor);
            }
        }

        ProceduralSpriteUtils.ApplyOutline(tex, CrawlSize, Outline);
        tex.Apply();

        // Mismo pivote y mismos pixeles-por-unidad que la serpiente enemiga:
        // la Cobra MIDE lo que miden sus hermanas, que era el pedido.
        return Sprite.Create(tex, new Rect(0, 0, CrawlSize, CrawlSize),
            new Vector2(0.5f, 0.5f), CrawlSize);
    }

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

        // Cuánto está abierta la capucha: va y viene con un seno, así el ciclo
        // no da un salto entre el último cuadro y el primero.
        float open = Mathf.Lerp(0.35f, 1f, 0.5f + 0.5f * Mathf.Sin(frameIndex * Mathf.PI * 2f / FrameCount));

        for (int i = 0; i < TailHalfWidths.Length; i++)
        {
            DrawRow(tex, cx, i, TailHalfWidths[i], false);
        }

        for (int y = BodyBottom; y <= BodyTop; y++)
        {
            DrawRow(tex, cx, y, 1, true);
        }

        for (int i = 0; i < HoodHalfWidths.Length; i++)
        {
            int half = Mathf.Max(1, Mathf.RoundToInt(HoodHalfWidths[i] * open));
            DrawRow(tex, cx, HoodBottom + i, half, true);
        }

        // Las marcas de la capucha: UN píxel por lado, y solo con la capucha
        // bien abierta. Más grandes se comían la capucha entera.
        if (open > 0.7f)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx - 3, HoodBottom + 2, HoodMark);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx + 3, HoodBottom + 2, HoodMark);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx - 3, HoodBottom + 3, HoodMark);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx + 3, HoodBottom + 3, HoodMark);
        }

        for (int i = 0; i < HeadHalfWidths.Length; i++)
        {
            DrawRow(tex, cx, HeadBottom + i, HeadHalfWidths[i], false);
        }

        ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx - 1, HeadBottom + 1, EyeColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx + 1, HeadBottom + 1, EyeColor);

        // La lengua, un cuadro sí y uno no: afuera todo el tiempo la deja con
        // cara de boba.
        if (frameIndex % 2 == 0)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx, HeadBottom + 3, EyeColor);
        }

        ProceduralSpriteUtils.ApplyOutline(tex, Size, Outline);
        tex.Apply();

        // Pivote abajo: la cobra se apoya en el piso, así que colocarla es poner
        // su cola donde va, no su centro.
        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.08f), 16f);
    }

    /// <summary>Una fila del cuerpo: oscuro a la izquierda, claro a la derecha,
    /// y la panza más clara por el medio. Ese sombreado de tres tonos es lo que
    /// le da volumen a una silueta plana.</summary>
    private static void DrawRow(Texture2D tex, int cx, int y, int half, bool withBelly)
    {
        for (int x = cx - half; x <= cx + half; x++)
        {
            Color color = x < cx ? Body : BodyLit;
            if (withBelly && x == cx) color = Belly;

            ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y, color);
        }
    }

    /// <summary>El escupitajo de veneno. Una gota con la punta adelante: dice
    /// hacia dónde va sin tener que rotarla.</summary>
    private static Sprite BuildVenom()
    {
        const int size = 10;
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(size);

        int cx = size / 2;
        int[] halves = { 1, 2, 2, 2, 1, 0 };

        for (int i = 0; i < halves.Length; i++)
        {
            for (int x = cx - halves[i]; x <= cx + halves[i]; x++)
            {
                ProceduralSpriteUtils.SetPixelSafe(tex, size, x, 2 + i, VenomColor);
            }
        }

        ProceduralSpriteUtils.ApplyOutline(tex, size, Outline);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
    }
}
