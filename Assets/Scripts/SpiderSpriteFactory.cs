using UnityEngine;

/// <summary>
/// El NUCLEO de la Araña: una bola chica de la que salen las ocho patas.
///
/// POR QUE DEJO DE HABER UN CUERPO. La primera versión dibujaba una araña
/// completa —abdomen gordo, cefalotórax, brillo— y se veía peor, no mejor: a
/// este tamaño el bulto tapaba las patas, que son lo único que de verdad dice
/// "araña". El dato llegó solo, mirando el bug de la caída al hueco: el cuerpo
/// desaparecía primero y quedaban las patas moviéndose, y esas patas solas se
/// leían mejor que todo lo anterior junto.
///
/// Así que se invirtió la proporción. Las patas son la criatura; esto es
/// apenas el punto del que nacen.
///
/// Y ALGO SOLIDO TIENE QUE HABER. Ocho líneas que convergen en un punto vacío
/// se leen como un agujero en el medio del bicho — el ojo busca de dónde salen
/// y no encuentra nada. La bola no está para que se vea el cuerpo: está para
/// que las patas tengan de dónde salir.
///
/// SIGUE SIENDO ROJA Y CON OJOS porque es lo único que queda para decir que
/// está viva y que es peligrosa. Sin eso sería una tuerca con patas.
/// </summary>
public static class SpiderSpriteFactory
{
    private const int Size = 20;
    private const int FrameCount = 4;

    /// <summary>Cuánto late el núcleo al caminar, en píxeles.
    ///
    /// Casi nada. El cuerpo de una araña apenas se mueve: lo que se mueve son
    /// las patas. Un núcleo que rebota se ve como un bicho de dibujito; uno que
    /// apenas respira mientras ocho patas trabajan debajo se ve como una araña.
    /// </summary>
    private const float BobAmplitude = 0.6f;

    private static readonly Color Shell = new Color(0.8f, 0.1f, 0.07f);
    private static readonly Color ShellDark = new Color(0.42f, 0.04f, 0.03f);
    private static readonly Color Highlight = new Color(1f, 0.74f, 0.58f);
    /// <summary>El rojo de los enemigos, de `EnemyEyeColor`.
    ///
    /// Eran ambar. Se homologo con los ojos que miran desde el agujero por
    /// donde salen los enemigos: puestos uno al lado del otro parecian
    /// bichos distintos.</summary>
    private static readonly Color EyeGlow = EnemyEyeColor.Red;
    private static readonly Color Outline = new Color(0.1f, 0.02f, 0.02f);

    private static Sprite[] frames;
    private static Sprite deathSprite;

    /// <summary>Los fotogramas del núcleo. Son los mismos mire hacia donde
    /// mire: una bola vista desde arriba es simétrica, y lo que cuenta la
    /// dirección son las patas.</summary>
    public static Sprite[] Frames
    {
        get { return frames ?? (frames = BuildFrames()); }
    }

    public static Sprite DeathSprite
    {
        get { return deathSprite != null ? deathSprite : (deathSprite = BuildCore(0f, true)); }
    }

    private static Sprite[] BuildFrames()
    {
        Sprite[] result = new Sprite[FrameCount];

        for (int i = 0; i < FrameCount; i++)
        {
            float phase = i / (float)FrameCount * Mathf.PI * 2f;
            result[i] = BuildCore(Mathf.Sin(phase) * BobAmplitude, false);
        }

        return result;
    }

    private static Sprite BuildCore(float bob, bool dead)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        float cx = (Size - 1) * 0.5f;
        float cy = (Size - 1) * 0.5f + bob;

        Color shell = dead ? ShellDark : Shell;

        // La bola. Apenas más ancha que alta, para que no se lea como una
        // canica perfecta: un óvalo mínimo ya sugiere un cuerpo.
        DrawEllipse(tex, cx, cy, 6.2f, 5.4f, shell);

        if (!dead)
        {
            // El brillo arriba a la izquierda, donde pegaría una luz cenital.
            // Es lo único que separa un círculo rojo de algo con volumen.
            DrawEllipse(tex, cx - 2f, cy + 1.6f, 2f, 1.5f, Highlight);
            DrawEllipse(tex, cx - 1.8f, cy + 1.8f, 1f, 0.8f, Color.white);

            // Dos ojos adelante. A esta escala ocho puntitos son ruido; dos
            // leen como mirada, y una mirada es lo que vuelve amenazante a una
            // bola.
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, Mathf.RoundToInt(cx - 2f), Mathf.RoundToInt(cy - 2.6f), EyeGlow);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, Mathf.RoundToInt(cx + 2f), Mathf.RoundToInt(cy - 2.6f), EyeGlow);
        }

        ProceduralSpriteUtils.ApplyOutline(tex, Size, Outline);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 32);
    }

    /// <summary>Una elipse rellena. No hay helper para esto en
    /// `ProceduralSpriteUtils` —ahí todo es cuadrado, porque los enemigos que
    /// había eran cuadrados— y una bola dibujada con rectángulos se ve
    /// exactamente como lo que es.</summary>
    private static void DrawEllipse(Texture2D tex, float cx, float cy, float rx, float ry, Color color)
    {
        int minX = Mathf.FloorToInt(cx - rx);
        int maxX = Mathf.CeilToInt(cx + rx);
        int minY = Mathf.FloorToInt(cy - ry);
        int maxY = Mathf.CeilToInt(cy + ry);

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                float dx = (x - cx) / rx;
                float dy = (y - cy) / ry;

                if (dx * dx + dy * dy > 1f) continue;

                ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y, color);
            }
        }
    }
}
