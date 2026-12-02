using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Convierte un ícono suelto en una FILA de ese ícono, del tamaño exacto de una
/// barra del HUD.
///
/// POR QUE TODAS LAS BARRAS SE DIBUJAN ASI. Una barra lisa dice cuánto queda
/// pero no de QUE: morada, amarilla y roja son tres rectángulos distintos y
/// nada más. Repitiendo el ícono de lo que mide —corazones para la vida,
/// flechas para la munición, bloques para las rondas— la barra dice las dos
/// cosas de un vistazo, sin leer el número.
///
/// Y SIGUEN SIENDO BARRAS DE 0 A 100%. No se pierden íconos de a uno: la fila
/// entera está siempre dibujada y lo único que cambia es cuánto está pintado.
/// Con íconos que desaparecen enteros, 95% y 80% se verían igual.
///
/// EL ICONO SE LE PIDE PRESTADO A QUIEN YA LO DIBUJA, nunca se redibuja acá.
/// Esa es toda la gracia: si cada barra dibujara su propia versión, serían
/// corazones distintos del corazón del ícono de al lado — que es exactamente lo
/// que pasaba antes de que esto existiera.
///
/// SALE BLANCO porque lo usan DOS imágenes: el fondo (teñido oscuro, los
/// íconos "vacíos") y el relleno (del color de la barra). El tinte lo decide
/// quien lo usa.
/// </summary>
public static class BarRowSpriteFactory
{
    /// <summary>El ancho del riel de una barra del HUD, en píxeles.
    ///
    /// Sale de `TopHud`: el panel mide 125, el ícono se lleva 20 y quedan 6 de
    /// separación. Se escribe acá para que la fila se genere con la MISMA
    /// proporción que el rectángulo donde va a terminar — si no, Unity la
    /// estira al colocarla y los íconos salen ovalados.</summary>
    public const int TrackWidth = 99;
    public const int TrackHeight = 18;

    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    /// <summary>Una fila hecha de `stamp` repetido. `key` identifica el dibujo
    /// para no rehacerlo cada vez que alguien lo pide.</summary>
    public static Sprite Row(string key, Sprite stamp, int stampSize)
    {
        if (stamp == null) return null;

        Sprite cached;
        if (cache.TryGetValue(key, out cached) && cached != null) return cached;

        Sprite built = Build(stamp, stampSize);
        cache[key] = built;

        return built;
    }

    private static Sprite Build(Sprite stamp, int stampSize)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(TrackWidth, TrackHeight);

        Color[] pixels = stamp.texture.GetPixels();

        int count = Mathf.Max(1, TrackWidth / stampSize);
        int margin = (TrackWidth - count * stampSize) / 2;
        int offsetY = (TrackHeight - stampSize) / 2;

        for (int i = 0; i < count; i++)
        {
            int baseX = margin + i * stampSize;

            for (int y = 0; y < stampSize; y++)
            {
                for (int x = 0; x < stampSize; x++)
                {
                    Color c = pixels[y * stampSize + x];
                    if (c.a <= 0.01f) continue;

                    ProceduralSpriteUtils.SetPixelSafe(tex, TrackWidth, TrackHeight,
                        baseX + x, offsetY + y, c);
                }
            }
        }

        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, TrackWidth, TrackHeight), new Vector2(0.5f, 0.5f), 32);
    }
}
