using UnityEngine;

/// <summary>
/// La Luna: el segundo Centro de Energía, el que espera dormido detrás de la
/// puerta de salida (ver `DormantEnergyCenter`).
///
/// POR QUÉ UNA LUNA Y NO OTRA COPIA DE LA TIERRA. Antes el Centro dormido
/// **copiaba el sprite del Centro vivo** y lo pintaba gris. Era práctico —
/// garantizaba que el jugador reconociera qué estaba viendo— pero el resultado
/// era el mismo planeta otra vez, con un filtro encima: se leía como un
/// marcador de programador, no como un objeto.
///
/// La Luna resuelve las dos cosas a la vez. Sigue siendo obviamente de la misma
/// familia que la Tierra (un cuerpo celeste redondo del mismo tamaño), así que
/// el jugador entiende qué es sin que nadie se lo diga; y **la Luna no brilla
/// con luz propia**, que es exactamente lo que hay que contar de un Centro
/// apagado. El objeto y su estado dicen lo mismo.
///
/// CÓMO SE DIBUJA UNA LUNA QUE SE LEA COMO APAGADA. Tres cosas, y las tres son
/// la misma idea:
///
/// - **Gris ceniza, no gris claro.** Una luna de postal es casi blanca, y lo
///   blanco se lee como encendido. Esta va apagada de base.
/// - **Los cráteres son el dibujo entero.** Sin ellos un círculo gris es una
///   moneda. Van con el borde iluminado arriba y la sombra abajo, que es lo que
///   los hunde en vez de pegarlos encima.
/// - **La luz entra desde arriba a la izquierda**, igual que en todo el resto
///   de los sprites de este juego (ver `SmilingMeteorSpriteFactory`), y el
///   borde de abajo a la derecha cae a un gris casi negro. Esa caída es lo que
///   la vuelve una esfera y no un disco.
/// </summary>
public static class MoonSpriteFactory
{
    private static readonly Color Lit = new Color(0.62f, 0.63f, 0.68f);
    private static readonly Color Mid = new Color(0.46f, 0.47f, 0.53f);
    private static readonly Color Dark = new Color(0.31f, 0.32f, 0.38f);
    private static readonly Color Deep = new Color(0.19f, 0.20f, 0.25f);

    private static readonly Color CraterFloor = new Color(0.36f, 0.37f, 0.43f);
    private static readonly Color CraterRim = new Color(0.58f, 0.59f, 0.65f);
    private static readonly Color CraterShade = new Color(0.24f, 0.25f, 0.31f);

    // ---- la Luna despierta: el nucleo del Centro del piso 2 ----
    //
    // Misma paleta corrida hacia la luz: la Luna viva es la misma Luna, pero
    // encendida. Y usa EXACTAMENTE la geometria de la Tierra (DomainScale y
    // radio de globo) para que todo lo que mide el borde del planeta — las
    // chispas, la sombra, el radio de rodado — siga dando bien sin preguntar
    // de que piso es la bola (ver `EnergyCenterEffects.PlanetEdgeRadius`).
    private static readonly Color AliveLit = new Color(0.80f, 0.81f, 0.87f);
    private static readonly Color AliveMid = new Color(0.64f, 0.66f, 0.73f);
    private static readonly Color AliveDark = new Color(0.47f, 0.49f, 0.57f);
    private static readonly Color AliveDeep = new Color(0.33f, 0.35f, 0.43f);

    private static Sprite dormant;
    private static Sprite alive;

    /// <summary>La Luna apagada, al tamaño con el que se dibuja la Tierra
    /// (128, ver `EnergyCenterEffects`).</summary>
    public static Sprite Dormant => dormant != null ? dormant : (dormant = Build(128));

    /// <summary>La Luna DESPIERTA: el nucleo del Centro de Energia del piso 2
    /// (ver `EnergyCenterBallLibrary` y `EnergyCenterEffects`). Mas clara que
    /// la dormida — un Centro vivo brilla — y dibujada dentro del mismo globo
    /// que la Tierra (`EarthSpriteFactory.DomainScale`).</summary>
    public static Sprite Alive(int size)
    {
        if (alive != null && size == 128) return alive;

        Sprite built = BuildAlive(size);
        if (size == 128) alive = built;

        return built;
    }

    private static Sprite BuildAlive(int size)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(size);

        float center = size / 2f;

        // El mismo radio visible que la Tierra, para que las dos bolas midan
        // identico en el mundo.
        float radius = size * EarthSpriteFactory.VisibleRadiusFraction;

        Vector2 light = new Vector2(-0.55f, 0.55f).normalized;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - center;
                float dy = y + 0.5f - center;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                if (dist > radius) continue;

                Vector2 normal = new Vector2(dx, dy) / radius;
                float facing = Vector2.Dot(normal, light);

                Color shade = facing > 0.35f ? AliveLit
                    : facing > -0.1f ? AliveMid
                    : facing > -0.6f ? AliveDark
                    : AliveDeep;

                ProceduralSpriteUtils.SetPixelSafe(tex, size, x, y, shade);
            }
        }

        // Los mismos crateres, en los mismos lugares: la Luna viva y la
        // dormida son LA MISMA Luna, y la cara identica es lo que lo cuenta.
        DrawCrater(tex, size, center, radius, -0.34f, 0.26f, 0.22f);
        DrawCrater(tex, size, center, radius, 0.21f, 0.41f, 0.14f);
        DrawCrater(tex, size, center, radius, 0.38f, -0.18f, 0.19f);
        DrawCrater(tex, size, center, radius, -0.12f, -0.42f, 0.16f);
        DrawCrater(tex, size, center, radius, -0.48f, -0.14f, 0.11f);
        DrawCrater(tex, size, center, radius, 0.05f, 0.02f, 0.09f);

        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    public static Sprite Build(int size)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(size);

        float center = size / 2f;
        float radius = size * 0.46f;

        // La dirección de la que viene la luz, normalizada: arriba a la
        // izquierda.
        Vector2 light = new Vector2(-0.55f, 0.55f).normalized;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - center;
                float dy = y + 0.5f - center;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                if (dist > radius) continue;

                // Cuánto mira este píxel hacia la luz, de -1 (de espaldas) a
                // 1 (de frente). Es lo que convierte el disco en esfera.
                Vector2 normal = new Vector2(dx, dy) / radius;
                float facing = Vector2.Dot(normal, light);

                Color shade = facing > 0.35f ? Lit
                    : facing > -0.1f ? Mid
                    : facing > -0.6f ? Dark
                    : Deep;

                ProceduralSpriteUtils.SetPixelSafe(tex, size, x, y, shade);
            }
        }

        // Los cráteres, en porcentaje del radio para que escalen con el tamaño.
        // Puestos a mano y no al azar: una luna que cambia de cara en cada
        // partida no es un objeto, es ruido.
        DrawCrater(tex, size, center, radius, -0.34f, 0.26f, 0.22f);
        DrawCrater(tex, size, center, radius, 0.21f, 0.41f, 0.14f);
        DrawCrater(tex, size, center, radius, 0.38f, -0.18f, 0.19f);
        DrawCrater(tex, size, center, radius, -0.12f, -0.42f, 0.16f);
        DrawCrater(tex, size, center, radius, -0.48f, -0.14f, 0.11f);
        DrawCrater(tex, size, center, radius, 0.05f, 0.02f, 0.09f);

        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    /// <summary>Un cráter: el piso hundido, el borde iluminado del lado de la
    /// luz y la sombra del lado opuesto.
    ///
    /// Sin esos dos bordes el cráter es una mancha más clara pegada encima. Con
    /// ellos se hunde, y hundirse es lo único que un cráter tiene que
    /// hacer.</summary>
    private static void DrawCrater(Texture2D tex, int size, float center, float radius,
        float offsetX, float offsetY, float sizeFraction)
    {
        float cx = center + offsetX * radius;
        float cy = center + offsetY * radius;
        float r = sizeFraction * radius;

        for (int y = Mathf.FloorToInt(cy - r - 1); y <= Mathf.CeilToInt(cy + r + 1); y++)
        {
            for (int x = Mathf.FloorToInt(cx - r - 1); x <= Mathf.CeilToInt(cx + r + 1); x++)
            {
                float dx = x + 0.5f - cx;
                float dy = y + 0.5f - cy;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                if (dist > r) continue;

                // Que no se salga de la Luna.
                float fromCenterX = x + 0.5f - center;
                float fromCenterY = y + 0.5f - center;
                if (fromCenterX * fromCenterX + fromCenterY * fromCenterY > radius * radius) continue;

                Color color = CraterFloor;

                // El anillo del borde: claro arriba-izquierda, oscuro
                // abajo-derecha. Al revés que una pelota, porque un cráter es
                // un hueco y no un bulto.
                if (dist > r * 0.62f)
                {
                    color = (dx - dy) < 0f ? CraterRim : CraterShade;
                }

                ProceduralSpriteUtils.SetPixelSafe(tex, size, x, y, color);
            }
        }
    }
}
