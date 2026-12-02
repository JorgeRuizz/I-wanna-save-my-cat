using UnityEngine;

/// <summary>El martillo que reemplaza al puntero mientras el espejo roto está
/// en modo reparación.
///
/// ====================== ES EL MISMO MARTILLO DEL BOTON ======================
///
/// No se dibuja uno nuevo: sale de `QuickShopIconFactory.Repair`, que es
/// exactamente el icono con el que el botón de la esquina enciende y apaga el
/// modo. Si alguien rediseña ese martillo, el puntero lo sigue solo. Dos
/// martillos distintos para la misma cosa serían dos cosas distintas para el
/// jugador.
///
/// Lo único que se le agrega es un CONTORNO oscuro alrededor. El icono del
/// botón vive sobre un fondo que ya conocemos; el puntero pasa por encima de
/// cristal, de piso, de muros y de la pantalla blanca de un cartel, así que
/// sin contorno desaparece sobre la mitad de ellos.
///
/// ====================== DONDE APUNTA ======================
///
/// En la CABEZA del martillo, no en el centro del dibujo: es donde el jugador
/// cree que está golpeando. El mango queda colgando abajo a la izquierda,
/// como si lo tuviera agarrado. Mismo criterio que `HandCursorFactory`, que
/// apunta con la punta del dedo y no con el puño.
///
/// Se pone y se saca en `MirrorRepairHud.SetRepairMode`, que es el único
/// lugar donde el modo cambia, y se devuelve con `GameCursor.Apply`.</summary>
public static class RepairCursorFactory
{
    /// <summary>Lado del dibujo. El mismo que usa `GameCursor`: a 24 el
    /// martillo pierde la cabeza y se lee como un palo.</summary>
    private const int Size = 32;

    private static readonly Color Steel = new Color(0.78f, 0.80f, 0.86f);
    private static readonly Color Ink = new Color(0.05f, 0.03f, 0.04f);

    private static Texture2D texture;

    /// <summary>El punto activo: la cabeza del martillo.
    ///
    /// En píxeles desde la esquina SUPERIOR izquierda, que es como los cuenta
    /// `Cursor.SetCursor`. La cabeza que dibuja `QuickShopIconFactory.Repair`
    /// está arriba a la derecha del cuadro.</summary>
    public static readonly Vector2 Hotspot = new Vector2(Size * 0.63f, Size * 0.30f);

    public static Texture2D Texture => texture != null ? texture : (texture = Build());

    private static Texture2D Build()
    {
        Sprite martillo = QuickShopIconFactory.Repair(Size, Steel);
        if (martillo == null || martillo.texture == null) return null;

        Color[] origen = martillo.texture.GetPixels();
        Color[] salida = new Color[origen.Length];

        // Primero el contorno, para que el martillo quede dibujado encima y
        // no se le coma los bordes.
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                if (origen[y * Size + x].a > 0.05f) continue;
                if (!TieneVecinoOpaco(origen, x, y)) continue;

                salida[y * Size + x] = Ink;
            }
        }

        for (int i = 0; i < origen.Length; i++)
        {
            if (origen[i].a > 0.05f) salida[i] = origen[i];
        }

        Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels(salida);
        tex.Apply();

        return tex;
    }

    private static bool TieneVecinoOpaco(Color[] pixeles, int x, int y)
    {
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0) continue;

                int nx = x + dx;
                int ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= Size || ny >= Size) continue;

                if (pixeles[ny * Size + nx].a > 0.05f) return true;
            }
        }

        return false;
    }
}
