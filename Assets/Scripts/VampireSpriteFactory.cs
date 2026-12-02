using UnityEngine;

/// <summary>
/// El Vampiro, dibujado por código. Un murciélago visto desde arriba.
///
/// POR QUÉ SE REDIBUJÓ. El anterior era una elipse oscura con dos alas del
/// mismo color y dos puntos rojos: a la distancia a la que se lo ve jugando no
/// se distinguía de una mancha, y el aleteo —que era un cambio de tamaño muy
/// chico— no se notaba. Era el enemigo peor dibujado del juego al lado de
/// vecinos como la Rata o la Cobra.
///
/// LAS TRES COSAS QUE LO HACEN LEGIBLE, y las tres son la misma idea: que cada
/// parte se distinga de la de al lado.
///
/// - **Las alas son membranas con nervaduras**, no bloques. Una franja más
///   clara cada tres columnas hace de hueso de dedo, y el borde de fuga va
///   festoneado como el de un murciélago de verdad. Sin eso, un ala es un
///   rectángulo.
/// - **Tres tonos en el cuerpo** con la luz entrando de arriba a la izquierda,
///   igual que en todo el resto de los sprites del juego. Un cuerpo de un solo
///   tono es una silueta, no un bicho.
/// - **La cara existe**: ojos rojos, orejas puntiagudas y dos colmillos
///   blancos. Los colmillos son dos píxeles y hacen más por la lectura que
///   cualquier otra cosa del dibujo — son lo único que dice "vampiro" en vez
///   de "pájaro".
///
/// EL ALETEO MUEVE LAS PUNTAS, no el tamaño. Las puntas suben y bajan mientras
/// la parte pegada al cuerpo casi no se mueve, que es como aletea un ala de
/// verdad. Escalar el ala entera —lo que hacía antes— se lee como que el bicho
/// se acerca y se aleja, no como que vuela.
///
/// LA SILUETA ES SIMÉTRICA a propósito, así que el mismo set de cuadros sirve
/// para las tres direcciones de caminar: lo que anima es el aleteo, no un
/// cambio de silueta por dirección.
/// </summary>
public static class VampireSpriteFactory
{
    private const int Size = 32;
    private const int FrameCount = 4;

    /// <summary>Centro horizontal. Entero a propósito: las columnas del ala se
    /// calculan sumándole enteros, y con un centro fraccionario dos columnas
    /// seguidas pueden redondear al mismo píxel y dejar el ala rayada.</summary>
    private const int CenterX = 16;

    /// <summary>Cuántas columnas mide cada ala. Once deja la punta en el píxel
    /// 29 de 32: ancho de sobra sin tocar el borde, donde el contorno negro se
    /// cortaría.</summary>
    private const int WingSpan = 11;

    private static readonly Color FurLit = new Color(0.42f, 0.30f, 0.47f);
    private static readonly Color FurMid = new Color(0.29f, 0.19f, 0.33f);
    private static readonly Color FurDark = new Color(0.18f, 0.11f, 0.21f);

    private static readonly Color WingLit = new Color(0.47f, 0.27f, 0.43f);
    private static readonly Color WingMid = new Color(0.33f, 0.18f, 0.31f);
    private static readonly Color WingDark = new Color(0.21f, 0.11f, 0.20f);

    /// <summary>El rojo de los enemigos, de `EnemyEyeColor`.
    ///
    /// Era un rojo propio y no coincidia con el de los ojos que miran
    /// desde el agujero por donde salen los enemigos: puestos uno al lado
    /// del otro parecian bichos distintos. Ahora hay un solo color.</summary>
    private static readonly Color EyeColor = EnemyEyeColor.Red;
    private static readonly Color FangColor = new Color(0.96f, 0.96f, 0.92f);
    private static readonly Color OutlineColor = new Color(0f, 0f, 0f, 1f);

    private static Sprite[] frames;
    private static Sprite deathSprite;

    public static Sprite[] Frames => frames ?? (frames = BuildFrameSet());
    public static Sprite DeathSprite => deathSprite != null ? deathSprite : (deathSprite = BuildDeathFrame());

    private static Sprite[] BuildFrameSet()
    {
        Sprite[] result = new Sprite[FrameCount];
        for (int i = 0; i < FrameCount; i++) result[i] = BuildFrame(i);

        return result;
    }

    private static Sprite BuildFrame(int frameIndex)
    {
        float phase = frameIndex * (2f * Mathf.PI / FrameCount);

        // De 0 (alas abajo) a 1 (alas arriba).
        float flap = 0.5f + 0.5f * Mathf.Sin(phase);

        return Build(flap);
    }

    /// <summary>La muerte: alas bien abiertas y quietas, en vez de congelarla a
    /// mitad de aleteo.</summary>
    private static Sprite BuildDeathFrame()
    {
        return Build(0.5f);
    }

    private static Sprite Build(float flap)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        DrawWings(tex, flap);
        DrawBody(tex);
        DrawHead(tex);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, OutlineColor);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
    }

    /// <summary>Las dos alas, columna por columna.
    ///
    /// Cada columna tiene su propio centro vertical y su propio alto: el centro
    /// sube o baja con el aleteo MULTIPLICADO POR LO LEJOS QUE ESTÉ DEL CUERPO
    /// (de ahí que las puntas se muevan y la base casi no), y el alto se achica
    /// hacia la punta para que el ala termine en pico y no cortada.</summary>
    private static void DrawWings(Texture2D tex, float flap)
    {
        float lift = -3.5f + 7.5f * flap;

        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 1; i <= WingSpan; i++)
            {
                float u = i / (float)WingSpan;

                int x = CenterX + side * (2 + i);

                float centerY = 15f + lift * u;
                float half = 6f * (1f - u * 0.72f);

                // El borde de fuga festoneado: sin esto el ala termina en una
                // curva lisa y se ve como una aleta de pez.
                float scallop = 1.3f * Mathf.Abs(Mathf.Sin(i * 1.15f));

                int top = Mathf.FloorToInt(centerY + half);
                int bottom = Mathf.CeilToInt(centerY - half + scallop);

                bool isRib = i % 3 == 1;

                for (int y = bottom; y <= top; y++)
                {
                    float f = top > bottom ? (y - bottom) / (float)(top - bottom) : 1f;

                    Color color = isRib ? WingLit : (f > 0.45f ? WingMid : WingDark);

                    ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y, color);
                }
            }
        }
    }

    private static void DrawBody(Texture2D tex)
    {
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                // SIN EL +0.5 EN X, y no es un descuido: con el, el pixel
                // CenterX-1 queda a -0.5 del centro y el CenterX+1 a +1.5. O
                // sea que la elipse no es simetrica alrededor de CenterX, y
                // todo lo que se coloque en CenterX±algo —los ojos, los
                // colmillos— sale corrido. Se comia el colmillo izquierdo.
                //
                // Midiendo en indices de pixel, CenterX es el centro exacto y
                // los ±1 caen iguales de los dos lados.
                float dx = (x - CenterX) / 3.4f;
                float dy = (y + 0.5f - 14.5f) / 5f;

                float d = dx * dx + dy * dy;
                if (d > 1f) continue;

                // La luz entra de arriba a la izquierda, como en todo el juego.
                Color color = (dx - dy) < -0.3f ? FurLit : (d < 0.6f ? FurMid : FurDark);

                ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y, color);
            }
        }

    }

    private static void DrawHead(Texture2D tex)
    {
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                float dx = (x - CenterX) / 2.9f;
                float dy = (y + 0.5f - 20f) / 2.7f;

                if (dx * dx + dy * dy > 1f) continue;

                ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y,
                    (dx - dy) < -0.3f ? FurLit : FurMid);
            }
        }

        // Orejas puntiagudas: anchas en la base y de un pixel en la punta.
        for (int side = -1; side <= 1; side += 2)
        {
            for (int k = 0; k < 4; k++)
            {
                int width = k < 2 ? 1 : 0;

                for (int o = -width; o <= width; o++)
                {
                    ProceduralSpriteUtils.SetPixelSafe(tex, Size,
                        CenterX + side * 2 + o, 22 + k, k < 2 ? FurMid : FurDark);
                }
            }

            ProceduralSpriteUtils.SetPixelSafe(tex, Size, CenterX + side * 2, 20, EyeColor);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, CenterX + side * 2, 19, EyeColor);
        }

        // LOS COLMILLOS VAN AL FINAL DE TODO, y es la segunda vez que hubo que
        // moverlos. Dibujados con el cuerpo, el craneo que se dibuja despues
        // los tapaba — primero uno (cuando la elipse estaba corrida) y despues
        // los dos (al centrarla). Lo ultimo que se pinta es lo que se ve.
        //
        // Son dos pixeles y hacen mas por la lectura que cualquier otra cosa
        // del dibujo: son lo unico que dice "vampiro" en vez de "pajaro".
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, CenterX - 1, 17, FangColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, CenterX + 1, 17, FangColor);
    }
}
