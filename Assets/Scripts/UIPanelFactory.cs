using UnityEngine;

/// <summary>
/// Paneles/recuadros con esquinas redondeadas generados por código, para
/// que la UI nueva de esta sesión no se vea tan "plana" como un
/// `Image.color` liso — a pedido del usuario, que quería algo con más
/// estilo tipo la del HUD (`QuickShopBar`/`TopHud`). Genera un sprite
/// chico ÚNICO en blanco con 9-slice (`border`) y lo reusa en todos lados,
/// tiñendo cada instancia con `Image.color` — así no hay que regenerar una
/// textura por cada fila/panel, y el sprite escala bien a cualquier tamaño
/// (`Image.type = Sliced`) sin deformar las esquinas.
/// </summary>
public static class UIPanelFactory
{
    private static Sprite cachedRoundedWhite;

    /// <summary>Sprite blanco 9-slice compartido — asignalo a cualquier
    /// `Image` con `type = Sliced` y usá `Image.color` para el color real.</summary>
    public static Sprite RoundedWhite()
    {
        if (cachedRoundedWhite == null)
        {
            cachedRoundedWhite = RoundedRect(48, Color.white, 12);
        }

        return cachedRoundedWhite;
    }

    public static Sprite RoundedRect(int size, Color color, int cornerRadius)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        int r = Mathf.Clamp(cornerRadius, 1, size / 2);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                tex.SetPixel(x, y, InsideRoundedRect(x, y, size, r) ? color : new Color(0f, 0f, 0f, 0f));
            }
        }

        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();

        Vector4 border = new Vector4(r, r, r, r);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    private static bool InsideRoundedRect(int x, int y, int size, int r)
    {
        bool inLeft = x < r;
        bool inRight = x >= size - r;
        bool inBottom = y < r;
        bool inTop = y >= size - r;

        if ((inLeft || inRight) && (inBottom || inTop))
        {
            float cx = inLeft ? r - 0.5f : size - r + 0.5f;
            float cy = inBottom ? r - 0.5f : size - r + 0.5f;
            float dx = x + 0.5f - cx;
            float dy = y + 0.5f - cy;
            return dx * dx + dy * dy <= r * r;
        }

        return true;
    }
}
