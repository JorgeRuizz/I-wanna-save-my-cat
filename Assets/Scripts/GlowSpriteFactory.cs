using UnityEngine;

/// <summary>
/// Las tres piezas de luz que rodean al gatito rescatado (ver `TrappedCat`):
/// el halo redondo, los rayos de sol que giran detrás, y la chispa que sale
/// disparada hacia afuera.
///
/// Es la ÚNICA fábrica de sprites del proyecto que usa `FilterMode.Bilinear`
/// en vez de `Point`, y es a propósito: esto no es pixel art, es luz. Un
/// degradado radial con filtrado Point se ve como anillos escalonados. Como
/// todas estas piezas se dibujan DETRÁS o ENCIMA del gato y nunca tocan su
/// textura, el pixel art del gato queda intacto — que era justo el pedido:
/// que brille sin cambiarle el color ni el diseño.
///
/// Todas se dibujan en BLANCO. El color se lo pone el tinte del
/// SpriteRenderer que las muestra, así un solo sprite sirve para el amarillo
/// de sol del baile y para el blanco incandescente de la carga final.
/// </summary>
public static class GlowSpriteFactory
{
    private const int GlowSize = 64;
    private const int SparkSize = 8;

    private static Sprite halo;
    private static Sprite rays;
    private static Sprite spark;

    /// <summary>Degradado radial suave — el resplandor de alrededor.</summary>
    public static Sprite Halo => halo != null ? halo : (halo = BuildHalo());

    /// <summary>Estrella de rayos para girar lento detrás del gato.</summary>
    public static Sprite Rays => rays != null ? rays : (rays = BuildRays());

    /// <summary>Punto de luz chiquito para las partículas que salen
    /// disparadas.</summary>
    public static Sprite Spark => spark != null ? spark : (spark = BuildSpark());

    private static Sprite BuildHalo()
    {
        Texture2D tex = NewGlowTexture(GlowSize);

        float radius = GlowSize * 0.5f;
        Vector2 center = new Vector2(radius - 0.5f, radius - 0.5f);

        for (int y = 0; y < GlowSize; y++)
        {
            for (int x = 0; x < GlowSize; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center) / radius;

                // Caída al cuadrado: el centro queda bien sólido y el borde se
                // desvanece de a poco. Lineal se ve como un disco con borde
                // duro, no como luz.
                float alpha = Mathf.Clamp01(1f - distance);
                alpha *= alpha;

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        return Create(tex, GlowSize);
    }

    private static Sprite BuildRays()
    {
        const int rayCount = 12;

        Texture2D tex = NewGlowTexture(GlowSize);

        float radius = GlowSize * 0.5f;
        Vector2 center = new Vector2(radius - 0.5f, radius - 0.5f);

        for (int y = 0; y < GlowSize; y++)
        {
            for (int x = 0; x < GlowSize; x++)
            {
                Vector2 offset = new Vector2(x, y) - center;
                float distance = offset.magnitude / radius;
                if (distance > 1f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                // Un coseno sobre el ángulo da los rayos: vale 1 en el eje de
                // cada rayo y 0 justo entre dos. Elevarlo a la cuarta los
                // afina, para que se lean como rayos y no como un sol
                // ondulado.
                float angle = Mathf.Atan2(offset.y, offset.x);
                float wave = Mathf.Cos(angle * rayCount) * 0.5f + 0.5f;
                wave = wave * wave * wave * wave;

                // Hueco en el centro (los rayos salen de atrás del gato, no de
                // encima) y desvanecido hacia la punta.
                float radial = Mathf.Clamp01(distance * 3f) * Mathf.Clamp01(1f - distance);

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, wave * radial * 1.6f));
            }
        }

        tex.Apply();
        return Create(tex, GlowSize);
    }

    private static Sprite BuildSpark()
    {
        Texture2D tex = NewGlowTexture(SparkSize);

        float radius = SparkSize * 0.5f;
        Vector2 center = new Vector2(radius - 0.5f, radius - 0.5f);

        for (int y = 0; y < SparkSize; y++)
        {
            for (int x = 0; x < SparkSize; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center) / radius;
                float alpha = Mathf.Clamp01(1f - distance);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
            }
        }

        tex.Apply();
        return Create(tex, SparkSize);
    }

    private static Texture2D NewGlowTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    /// <summary>Pixels Per Unit igual al lado del lienzo, así el sprite mide
    /// exactamente 1 unidad de mundo y el tamaño real lo decide la escala del
    /// transform — mismo criterio que las sombras.</summary>
    private static Sprite Create(Texture2D tex, int size)
    {
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
