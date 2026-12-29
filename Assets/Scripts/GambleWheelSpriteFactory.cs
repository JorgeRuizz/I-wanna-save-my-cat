using UnityEngine;

/// <summary>
/// Los dibujos de la ruleta de apuestas: el disco macizo y el anillo con sus
/// marcas.
///
/// ====================== POR QUÉ UN DISCO Y NO EL ANILLO DE SIEMPRE ======================
///
/// `MeteorVisualFactory.Ring` ya existe y es un aro, pero un aro no sirve para
/// esto: el arco de probabilidad se dibuja con `Image.Type.Filled` en modo
/// `Radial360`, y ese modo recorta el sprite por ángulo. Recortando un aro por
/// ángulo sale un trozo de aro, que es justo lo que hace falta — pero el aro de
/// los meteoritos es fino y naranja, pensado para marcar el suelo.
///
/// Así que acá hay dos dibujos propios, los dos en blanco para poder teñirlos:
/// un ANILLO GRUESO (el arco que muestra la probabilidad) y un DISCO (el fondo
/// oscuro de la ruleta). Generados por código como todo el arte de este juego.
///
/// ====================== LAS MARCAS SON PARTE DEL DIBUJO ======================
///
/// El anillo lleva muescas cada pocos grados, como una ruleta de verdad. No
/// cuentan nada —no son una escala— pero son lo que hace que un círculo de
/// color se lea como un instrumento y no como una barra de progreso doblada.
/// </summary>
public static class GambleWheelSpriteFactory
{
    private const int Size = 256;

    /// <summary>Grosor del anillo, como fracción del radio.</summary>
    private const float RingThickness = 0.26f;

    /// <summary>Cada cuántos grados va una muesca, y cuánto sobresale.</summary>
    private const int TickEverySteps = 5;
    private const float TickLength = 0.07f;

    private static Sprite ring;
    private static Sprite disc;
    private static Sprite pointer;

    /// <summary>La pluma que marca dónde está la ruleta.
    ///
    /// ====================== POR QUÉ UNA PLUMA Y NO UNA BARRA ======================
    ///
    /// El giro se mostraba rellenando el arco de 0 a 100% y volviendo a 0, una
    /// y otra vez: una barra de progreso dando vueltas. Decía "está pasando
    /// algo" y nada más — no se podía mirar DÓNDE estaba la rueda, que es lo
    /// único que a uno le importa de una ruleta.
    ///
    /// Una pluma apunta a un sitio. Y como las casillas de esta rueda están
    /// repartidas según sus probabilidades reales (ver
    /// `LuckyDiceOdds.SlotStart`), la pluma cayendo dentro del arco de color
    /// ES haber ganado: el dibujo y la cuenta son la misma cosa.
    ///
    /// Apunta hacia ARRIBA en reposo, que es donde `Image.Origin360.Top` pone
    /// el principio del arco — así el ángulo cero significa lo mismo para las
    /// dos piezas.</summary>
    public static Sprite Pointer => pointer != null ? pointer : (pointer = BuildPointer());

    private static Sprite BuildPointer()
    {
        const int w = 24;
        const int h = 64;

        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        Color[] pixels = new Color[w * h];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(0f, 0f, 0f, 0f);
        tex.SetPixels(pixels);

        const int cx = w / 2;

        // EL RAQUIS, la vena central de la pluma: de la base a la punta.
        for (int y = 4; y < h - 6; y++)
        {
            tex.SetPixel(cx, y, Color.white);
            tex.SetPixel(cx - 1, y, new Color(1f, 1f, 1f, 0.8f));
        }

        // Las BARBAS, que se abren hacia la base y se cierran hacia la punta.
        // Es lo que la hace leer como pluma y no como una aguja.
        for (int y = 6; y < h - 10; y++)
        {
            float t = 1f - (y - 6) / (float)(h - 16);
            int span = Mathf.RoundToInt(1f + t * 7f);

            for (int dx = 2; dx <= span; dx++)
            {
                float fade = 0.75f - (dx / (float)span) * 0.35f;

                tex.SetPixel(cx + dx, y, new Color(1f, 1f, 1f, fade));
                tex.SetPixel(cx - 1 - dx, y, new Color(1f, 1f, 1f, fade));
            }
        }

        // LA PUNTA, maciza: es la que señala, y tiene que verse sólida contra
        // el arco de color que hay debajo.
        for (int y = h - 8; y < h - 1; y++)
        {
            int half = (h - 1 - y) / 2;

            for (int dx = -half; dx <= half; dx++) tex.SetPixel(cx + dx, y, Color.white);
        }

        tex.Apply();

        // EL PIVOTE EN LA BASE: la pluma gira alrededor del centro de la
        // rueda, no de sí misma.
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 100f);
    }

    /// <summary>El anillo grueso con muescas. Blanco: se tiñe desde el
    /// `Image`.</summary>
    public static Sprite Ring => ring != null ? ring : (ring = BuildRing());

    /// <summary>El disco macizo del fondo.</summary>
    public static Sprite Disc => disc != null ? disc : (disc = BuildDisc());

    // Filete de bronce para el dado. Va encima del arco de color, nunca
    // sobre las cartas, que tienen otra cantidad de sectores en cada piso.
    private static Sprite lootTrim;
    internal static Sprite LootTrim => lootTrim != null ? lootTrim : (lootTrim = BuildLootTrim());

    private static Sprite BuildLootTrim()
    {
        const int side = 168;
        const float center = (side - 1) * 0.5f;
        var tex = ProceduralSpriteUtils.NewTransparentTexture(side);
        Color ink = new Color32(19, 12, 31, 255);
        Color bronze = new Color32(142, 88, 61, 255);
        Color edge = new Color32(234, 179, 98, 255);
        Color gold = new Color32(255, 229, 153, 255);
        Color dusk = new Color32(98, 65, 119, 255);
        for (int y = 0; y < side; ++y)
        for (int x = 0; x < side; ++x)
        {
            float dx = x - center, dy = y - center;
            float radius = Mathf.Sqrt(dx * dx + dy * dy);
            if (radius > 84f) continue;
            if (radius >= 83f) tex.SetPixel(x, y, ink);
            else if (radius >= 82f) tex.SetPixel(x, y, dy > dx ? edge : bronze);
            else if (radius >= 81f) tex.SetPixel(x, y, ink);
            else if (radius >= 62f) continue;
            else if (radius >= 61f) tex.SetPixel(x, y, ink);
            else if (radius >= 60f) tex.SetPixel(x, y, dusk);
            else if (radius >= 50f && radius < 51f) tex.SetPixel(x, y, dusk);
        }

        for (int sum = LuckyDiceOdds.MinSum; sum <= LuckyDiceOdds.MaxSum; ++sum)
        {
            float angle = LuckyDiceOdds.SlotStart(sum) * 2f * Mathf.PI;
            float dx = Mathf.Sin(angle), dy = Mathf.Cos(angle);
            for (float r = 61f; r <= 81f; r += 0.5f)
                tex.SetPixel(Mathf.RoundToInt(center + r * dx), Mathf.RoundToInt(center + r * dy), ink);

            int cx = Mathf.RoundToInt(center + dx * 81f);
            int cy = Mathf.RoundToInt(center + dy * 81f);
            for (int y = -2; y <= 2; ++y)
            for (int x = -2; x <= 2; ++x)
            {
                int distance = Mathf.Abs(x) + Mathf.Abs(y);
                if (distance <= 2)
                    ProceduralSpriteUtils.SetPixelSafe(tex, side, cx+x, cy+y,
                        distance == 0 ? gold : distance == 1 ? bronze : ink);
            }
        }
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, side, side), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite BuildRing()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        float half = Size * 0.5f;
        float outer = half - 2f;
        float inner = outer * (1f - RingThickness);

        for (int x = 0; x < Size; x++)
        {
            for (int y = 0; y < Size; y++)
            {
                float dx = x - half + 0.5f;
                float dy = y - half + 0.5f;

                float distance = Mathf.Sqrt(dx * dx + dy * dy);

                // El anillo propiamente dicho.
                bool onRing = distance <= outer && distance >= inner;

                // Y las muescas, que salen hacia adentro desde el borde
                // interno. Hacia adentro y no hacia afuera para que el arco no
                // cambie de diámetro al rellenarse: un arco que engorda mientras
                // crece se lee como dos animaciones a la vez.
                bool onTick = false;

                if (!onRing && distance < inner && distance >= inner * (1f - TickLength))
                {
                    float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    if (angle < 0f) angle += 360f;

                    int step = Mathf.RoundToInt(angle);
                    onTick = step % TickEverySteps == 0;
                }

                if (!onRing && !onTick) continue;

                ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y,
                    onTick ? new Color(1f, 1f, 1f, 0.55f) : Color.white);
            }
        }

        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite BuildDisc()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        float half = Size * 0.5f;
        float radius = half - 2f;

        for (int x = 0; x < Size; x++)
        {
            for (int y = 0; y < Size; y++)
            {
                float dx = x - half + 0.5f;
                float dy = y - half + 0.5f;

                if (dx * dx + dy * dy > radius * radius) continue;

                ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y, Color.white);
            }
        }

        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
    }
}
