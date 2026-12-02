using UnityEngine;

/// <summary>
/// El ícono de la Sombra: un yin-yang.
///
/// POR QUÉ ESTE DIBUJO Y NO OTRO. La Sombra es un segundo tú pegado a tu
/// espalda que copia tus golpes — dos mitades de lo mismo, cada una cubriendo
/// lo que la otra no ve. El yin-yang dice exactamente eso con una forma que
/// todo el mundo ya sabe leer, y además se reconoce a tamaño de HUD, que es
/// donde el ícono anterior (dos siluetas espalda con espalda) se convertía en
/// una mancha simétrica sin información.
///
/// NO USA `AbilityIconFactory.Render` porque ese ayudante pinta UNA forma de UN
/// color con su contorno, y acá el dibujo son dos colores que se persiguen: la
/// mitad clara y la oscura no son figura y fondo, son las dos la figura.
/// </summary>
public static class YinYangSpriteFactory
{
    private const int Size = 32;

    private static readonly Color Light = new Color(0.93f, 0.94f, 0.98f);
    private static readonly Color Dark = new Color(0.14f, 0.13f, 0.18f);
    private static readonly Color Outline = new Color(0f, 0f, 0f, 1f);

    private static Sprite icon;

    public static Sprite Icon => icon != null ? icon : (icon = Build());

    private static Sprite Build()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        float radius = Size * 0.46f;
        Vector2 center = new Vector2(Size * 0.5f, Size * 0.5f);

        // Los dos círculos que forman la ese. Cada uno tiene la mitad del radio
        // grande y está centrado a media altura: de ahí sale la curva, sin
        // tener que dibujarla a mano.
        Vector2 top = center + new Vector2(0f, radius * 0.5f);
        Vector2 bottom = center - new Vector2(0f, radius * 0.5f);

        float halfRadius = radius * 0.5f;
        float dotRadius = radius * 0.16f;

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);

                float distToCenter = Vector2.Distance(p, center);
                if (distToCenter > radius) continue;

                float distTop = Vector2.Distance(p, top);
                float distBottom = Vector2.Distance(p, bottom);

                Color c;

                if (distTop < halfRadius) c = Light;
                else if (distBottom < halfRadius) c = Dark;
                else c = p.y > center.y ? Dark : Light;

                // Los puntos: cada mitad lleva una gota de la otra. Son lo que
                // hace que el dibujo se lea como yin-yang y no como dos gajos.
                if (distTop < dotRadius) c = Dark;
                else if (distBottom < dotRadius) c = Light;

                tex.SetPixel(x, y, c);
            }
        }

        ProceduralSpriteUtils.ApplyOutline(tex, Size, Outline);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
    }
}
