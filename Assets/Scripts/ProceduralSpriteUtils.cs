using UnityEngine;

/// <summary>
/// Herramientas compartidas por los generadores de sprites 100% por código de
/// los enemigos "simples" de este juego (`SnakeSpriteFactory`,
/// `RatSpriteFactory`, y los que se vayan sumando) — dibujar sobre una
/// textura transparente a base de cuadrados, y sellarla con un borde negro
/// de 1px al final (mismo look que el resto de los objetos del juego con
/// arte "duro", como la Barricada). Antes esto estaba duplicado dentro de
/// SnakeSpriteFactory; se sacó a un lugar común apenas se supo que iban a
/// venir más tipos de enemigo con el mismo criterio (Ratas, y más goblins).
/// </summary>
public static class ProceduralSpriteUtils
{
    /// <summary>Lienzo RECTANGULAR. Casi todo en este juego es cuadrado (un
    /// sprite = una celda), pero hay dibujos que no: la tira de lava del HUD
    /// de la torre es larga y baja.</summary>
    public static Texture2D NewTransparentTexture(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        Color[] clear = new Color[width * height];
        for (int i = 0; i < clear.Length; i++) clear[i] = new Color(0f, 0f, 0f, 0f);
        tex.SetPixels(clear);

        return tex;
    }

    public static Texture2D NewTransparentTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color clear = new Color(0f, 0f, 0f, 0f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                tex.SetPixel(x, y, clear);
            }
        }

        tex.filterMode = FilterMode.Point;
        return tex;
    }

    public static void SetPixelSafe(Texture2D tex, int size, int x, int y, Color color)
    {
        SetPixelSafe(tex, size, size, x, y, color);
    }

    /// <summary>Version para texturas NO CUADRADAS.
    ///
    /// Hasta ahora todo el arte por codigo de este juego era cuadrado, asi que
    /// un solo `size` alcanzaba. El paracaidas es mas ancho que alto (ver
    /// `ParachuteSpriteFactory`) y con la version cuadrada se recortaba solo:
    /// pasandole el ancho se perdian filas de arriba, y pasandole el alto se
    /// perdian columnas de los costados.</summary>
    public static void SetPixelSafe(Texture2D tex, int width, int height, int x, int y, Color color)
    {
        if (x < 0 || x >= width || y < 0 || y >= height) return;
        tex.SetPixel(x, y, color);
    }

    public static void DrawSquare(Texture2D tex, int size, int cx, int cy, int half, Color color)
    {
        DrawRect(tex, size, cx, cy, half, half, color);
    }

    public static void DrawRect(Texture2D tex, int size, int cx, int cy, int halfW, int halfH, Color color)
    {
        for (int dx = -halfW; dx <= halfW; dx++)
        {
            for (int dy = -halfH; dy <= halfH; dy++)
            {
                SetPixelSafe(tex, size, cx + dx, cy + dy, color);
            }
        }
    }

    /// <summary>Rellena de negro cualquier pixel transparente que toque
    /// (incluso en diagonal, para que las esquinas del borde queden
    /// selladas) a un pixel ya dibujado — trabaja sobre una copia "antes" del
    /// dibujo para que el borde no se pise a sí mismo (1px de grosor
    /// siempre, no una mancha que va creciendo).</summary>
    public static void ApplyOutline(Texture2D tex, int size, Color outlineColor)
    {
        ApplyOutline(tex, size, size, outlineColor);
    }

    /// <summary>Mismo contorno, para texturas no cuadradas.</summary>
    public static void ApplyOutline(Texture2D tex, int width, int height, Color outlineColor)
    {
        Color[] body = tex.GetPixels();
        Color[] result = (Color[])body.Clone();

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int index = y * width + x;
                if (body[index].a > 0.01f) continue;

                bool touchesBody = false;
                for (int dy = -1; dy <= 1 && !touchesBody; dy++)
                {
                    for (int dx = -1; dx <= 1 && !touchesBody; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;

                        int nx = x + dx;
                        int ny = y + dy;
                        if (nx < 0 || nx >= width || ny < 0 || ny >= height) continue;

                        if (body[ny * width + nx].a > 0.01f) touchesBody = true;
                    }
                }

                if (touchesBody) result[index] = outlineColor;
            }
        }

        tex.SetPixels(result);
    }

    // Aca vivia la version cuadrada del contorno. Quedo duplicada al agregar la
    // rectangular y se elimino: la cuadrada ahora delega en la de arriba
    // pasandole el mismo numero dos veces, que da exactamente lo mismo.

}
