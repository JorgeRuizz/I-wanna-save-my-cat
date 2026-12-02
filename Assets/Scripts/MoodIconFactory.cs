using UnityEngine;

/// <summary>
/// Los íconos que van pegados a la izquierda de las barras del mundo, para
/// que se entienda de un vistazo qué mide cada una.
///
/// ====================== POR QUE HACEN FALTA ======================
///
/// Con una sola barra encima de la cabeza no hay confusión posible: es la
/// vida. Pero el Lazo Eléctrico le agrega al jugador dos barras apiladas
/// (ver `LassoStatusBars`) y la Grieta ya tenía dos propias — vida y
/// tensión— sin nada que las distinga más que el color. Dos rectángulos de
/// colores distintos apilados no dicen qué son; un ícono sí.
///
/// ====================== LOS DOS QUE EXISTEN ======================
///
/// - EL DEMONIO MORADO, para la tensión. Es la misma idea en los dos lados
///   que la usan: la del jugador sube cuando se le rompe el Lazo y la de la
///   Grieta sube cuando la golpean, y las dos terminan en algo saliendo mal.
///   Cuernos, ojos entrecerrados y sonrisa con colmillos — enojo y
///   frustración, no susto.
///
/// - EL CORAZON ROSA, para el enfriamiento de la curación del Lazo. Rosa
///   porque es el color de la curación en todo el juego, y corazón porque la
///   barra no mide daño sino cuánto falta para el próximo golpe de vida.
///
/// Mismo idioma que el resto de las fábricas: masas sólidas, un bloque de
/// sombra, y `ProceduralSpriteUtils.ApplyOutline` al final para que se
/// despeguen del fondo (ver `RiftScarabSpriteFactory`).
/// </summary>
public static class MoodIconFactory
{
    private const int Size = 16;

    private static readonly Color Outline = new Color(0.10f, 0.04f, 0.16f);
    private static readonly Color Skin = new Color(0.62f, 0.28f, 0.82f);
    private static readonly Color SkinDark = new Color(0.42f, 0.16f, 0.60f);
    private static readonly Color Horn = new Color(0.30f, 0.12f, 0.44f);
    private static readonly Color Eye = new Color(1f, 0.86f, 0.30f);
    private static readonly Color Mouth = new Color(0.16f, 0.05f, 0.22f);
    private static readonly Color Fang = new Color(1f, 0.97f, 0.90f);

    private static readonly Color Pink = new Color(1f, 0.44f, 0.66f);
    private static readonly Color PinkDark = new Color(0.78f, 0.24f, 0.46f);
    private static readonly Color Shine = new Color(1f, 0.80f, 0.88f);

    /// <summary>Las filas de la cara: ancha arriba, en punta abajo. Es el
    /// mentón lo que la separa de una carita redonda cualquiera.</summary>
    private static readonly int[,] FaceRows =
    {
        { 12, 5, 10 }, { 11, 4, 11 }, { 10, 3, 12 }, { 9, 3, 12 },
        { 8, 3, 12 }, { 7, 4, 11 }, { 6, 4, 11 }, { 5, 5, 10 },
        { 4, 6, 9 }, { 3, 7, 8 },
    };

    /// <summary>Las del corazón.</summary>
    private static readonly int[,] HeartRows =
    {
        { 11, 3, 12 }, { 10, 3, 12 }, { 9, 3, 12 }, { 8, 4, 11 },
        { 7, 5, 10 }, { 6, 6, 9 }, { 5, 7, 8 },
    };

    private static Sprite demon;
    private static Sprite heart;

    public static Sprite Demon => demon != null ? demon : (demon = BuildDemon());
    public static Sprite Heart => heart != null ? heart : (heart = BuildHeart());

    private static Sprite BuildDemon()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        Fill(tex, FaceRows, Skin);

        // La sombra del lado derecho: sin ella la cara es una mancha plana.
        for (int y = 8; y <= 10; y++)
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 12, y, SkinDark);
        for (int y = 6; y <= 7; y++)
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 11, y, SkinDark);

        // Los cuernos, pegados a las esquinas de la cabeza.
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 4, 13, Horn);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 3, 14, Horn);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 11, 13, Horn);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 12, 14, Horn);

        // LOS OJOS, ENTRECERRADOS. Dos téxeles por ojo con la sombra abajo:
        // es lo que los hace leer como ceño fruncido en vez de como dos
        // puntos sorprendidos.
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 5, 9, Eye);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 6, 9, Eye);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 9, 9, Eye);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 10, 9, Eye);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 5, 10, Outline);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 10, 10, Outline);

        // La sonrisa ancha, con dos colmillos.
        for (int x = 5; x <= 10; x++)
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, 6, Mouth);

        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 4, 7, Mouth);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 11, 7, Mouth);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 6, 7, Fang);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 9, 7, Fang);

        return Finish(tex, "IconoTension_Demonio");
    }

    private static Sprite BuildHeart()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        // Los dos bultos de arriba, que son lo que lo vuelve un corazón.
        for (int x = 4; x <= 6; x++)
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, 12, Pink);
        for (int x = 9; x <= 11; x++)
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, 12, Pink);

        Fill(tex, HeartRows, Pink);

        for (int y = 9; y <= 11; y++)
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 11, y, PinkDark);

        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 10, 8, PinkDark);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 9, 7, PinkDark);

        // El brillo arriba a la izquierda, como el resto de los íconos.
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 5, 11, Shine);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 6, 11, Shine);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 5, 10, Shine);

        return Finish(tex, "IconoCuracion_Corazon");
    }

    private static void Fill(Texture2D tex, int[,] rows, Color color)
    {
        for (int i = 0; i < rows.GetLength(0); i++)
        {
            int y = rows[i, 0];

            for (int x = rows[i, 1]; x <= rows[i, 2]; x++)
            {
                ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y, color);
            }
        }
    }

    private static Sprite Finish(Texture2D tex, string name)
    {
        ProceduralSpriteUtils.ApplyOutline(tex, Size, Outline);

        tex.wrapMode = TextureWrapMode.Clamp;
        tex.name = name;
        tex.Apply(false, false);

        Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, Size, Size),
            new Vector2(0.5f, 0.5f), Size);
        sprite.name = name;

        return sprite;
    }
}
