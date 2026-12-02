using UnityEngine;

/// <summary>
/// Las figuras geométricas de las plataformas de La torre de los números, y
/// lo que cada una pesa a la hora de volcarse.
///
/// ====================== LA FORMA NO ES DECORACIÓN ======================
///
/// Son figuras distintas porque la torre enseña matemáticas, sí — pero sobre
/// todo porque **cada forma se vuelca distinto**. Un triángulo apoyado en una
/// punta se da vuelta con nada; un hexágono es casi una rueda y aguanta. Esa
/// diferencia la lleva `Inertia`, y es lo que convierte "elegí dónde pisar"
/// en una decisión con información a la vista.
///
/// Si fueran todas el mismo rectángulo pintado distinto, la figura sería un
/// adorno y el jugador aprendería a ignorarla. Con la inercia atada a la
/// forma, mirarla paga.
///
/// ====================== Y SE DIBUJAN POR CÓDIGO ======================
///
/// Como todo el arte de este proyecto. Cada una entra en un cuadro de 32x16
/// —anchas y chatas, que es lo que se pisa— y lleva su contorno oscuro para
/// recortarse contra el fondo de la torre.
/// </summary>
public static class AscentPlatformShapes
{
    public enum Shape
    {
        Rectangle,
        Triangle,
        Diamond,
        Hexagon,
        Trapezoid,
    }

    public const int Count = 5;

    /// <summary>Cuánto le cuesta volcarse, relativo al rectángulo.
    ///
    /// NO SON NÚMEROS DE FÍSICA DE VERDAD: son la lectura intuitiva de cada
    /// figura, que es lo que el jugador va a predecir. Un triángulo se ve
    /// inestable y se comporta como se ve; un hexágono se ve macizo y aguanta.
    /// Acertarle a la intuición importa más que acertarle al momento de
    /// inercia real, porque nadie va a calcularlo — lo va a mirar.</summary>
    public static float InertiaOf(Shape shape)
    {
        switch (shape)
        {
            // EL ABANICO ES ESTRECHO A PROPOSITO. Con 0.55 el triángulo se
            // volcaba en 0.11 segundos en Difícil pisándolo al borde —
            // menos que el tiempo de reacción de una persona. Las figuras
            // tienen que diferenciarse, no decidir la partida solas.
            case Shape.Triangle: return 0.75f;      // la más volcable
            case Shape.Diamond: return 0.85f;
            case Shape.Rectangle: return 1f;        // la referencia
            case Shape.Trapezoid: return 1.2f;      // base ancha, aguanta
            case Shape.Hexagon: return 1.45f;       // casi una rueda
            default: return 1f;
        }
    }

    /// <summary>El nombre que se le muestra al jugador. Decirlo en palabras
    /// es la mitad de la clase de geometría.</summary>
    public static string NameOf(Shape shape)
    {
        switch (shape)
        {
            case Shape.Triangle: return "triángulo";
            case Shape.Diamond: return "rombo";
            case Shape.Hexagon: return "hexágono";
            case Shape.Trapezoid: return "trapecio";
            default: return "cuadrado";
        }
    }

    private const int Width = 32;
    private const int Height = 16;

    private static readonly Sprite[] cache = new Sprite[Count];

    private static readonly Color Stone = new Color(0.62f, 0.64f, 0.72f);
    private static readonly Color StoneDark = new Color(0.38f, 0.40f, 0.48f);
    private static readonly Color Edge = new Color(0.14f, 0.14f, 0.20f);

    public static Sprite Get(Shape shape)
    {
        int index = (int)shape;
        if (index < 0 || index >= Count) index = 0;

        if (cache[index] != null) return cache[index];

        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Width, Height);

        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                if (!Inside(shape, x, y)) continue;

                // La mitad de abajo más oscura: le da volumen sin dibujar
                // nada, y de paso marca cuál es el lado que se apoya.
                bool lower = y < Height * 0.42f;
                bool rim = !Inside(shape, x - 1, y) || !Inside(shape, x + 1, y)
                    || !Inside(shape, x, y - 1) || !Inside(shape, x, y + 1);

                ProceduralSpriteUtils.SetPixelSafe(tex, Width, Height, x, y,
                    rim ? Edge : (lower ? StoneDark : Stone));
            }
        }

        tex.Apply();

        cache[index] = Sprite.Create(tex, new Rect(0, 0, Width, Height),
            new Vector2(0.5f, 0.5f), Height);

        return cache[index];
    }

    /// <summary>Si ese píxel cae dentro de la figura. Todo en coordenadas
    /// normalizadas de −1 a 1 para que la cuenta sea la de la geometría y no
    /// la del tamaño del cuadro.</summary>
    private static bool Inside(Shape shape, int px, int py)
    {
        if (px < 0 || px >= Width || py < 0 || py >= Height) return false;

        float x = (px + 0.5f) / Width * 2f - 1f;
        float y = (py + 0.5f) / Height * 2f - 1f;

        switch (shape)
        {
            case Shape.Triangle:
                // Apoyada en la base, con la punta arriba.
                return y <= 1f - Mathf.Abs(x) * 2f + 1f && Mathf.Abs(x) <= (1f - y) * 0.5f;

            case Shape.Diamond:
                return Mathf.Abs(x) + Mathf.Abs(y) <= 1f;

            case Shape.Hexagon:
                // Un rectángulo con las dos puntas comidas en diagonal.
                return Mathf.Abs(y) <= 1f && Mathf.Abs(x) <= 1f
                    && Mathf.Abs(x) <= 1f - Mathf.Max(0f, Mathf.Abs(y) - 0.35f) * 0.45f;

            case Shape.Trapezoid:
                // Base ancha abajo, techo angosto: la más estable a la vista.
                return Mathf.Abs(x) <= 1f - (y + 1f) * 0.22f;

            default:
                return true;
        }
    }
}
