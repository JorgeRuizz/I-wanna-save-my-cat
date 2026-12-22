using UnityEngine;

/// <summary>La flor de loto del confeti, dibujada por código.
///
/// ====================== BLANCA A PROPOSITO ======================
///
/// Igual que la cabecita de gato que reemplaza (ver
/// `CatSpriteFactory.HeadIcon`): el dibujo es blanco y el color se lo pone
/// cada partícula desde sus vértices. Una sola textura alcanza para las flores
/// de todos los colores, sin generar una por tono.
///
/// ====================== Y ES UNA SILUETA, NO UN DIBUJO ======================
///
/// A unos quince píxeles de pantalla —que es lo que mide una partícula del
/// confeti— los detalles internos se vuelven ruido. Lo que tiene que leerse es
/// la FORMA: un pétalo central alto, dos que se abren a los lados, y todo
/// cerrándose en una base redonda. Las junturas son el único hueco, y están
/// porque sin ellas la flor se lee como una mancha.
public static class LotusSpriteFactory
{
    private const int Size = 16;

    private static readonly string[] Art =
    {
        "................",
        ".......##.......",
        "......####......",
        "......####......",
        "..#...####...#..",
        ".###..####..###.",
        "####..####..####",
        "####.######.####",
        ".####.####.####.",
        "..############..",
        "...##########...",
        "....########....",
        ".....######.....",
        "......####......",
        "................",
        "................",
    };

    private static Sprite flower;

    public static Sprite Flower => flower != null ? flower : (flower = Build());

    private static Sprite Build()
    {
        Texture2D texture = ProceduralSpriteUtils.NewTransparentTexture(Size);

        for (int y = 0; y < Size; y++)
        {
            string row = Art[Size - 1 - y];

            for (int x = 0; x < Size; x++)
            {
                if (row[x] == '.') continue;
                texture.SetPixel(x, y, Color.white);
            }
        }

        // SE QUEDA LEGIBLE (`Apply()` a secas y no `Apply(false, true)`):
        // `EggConfetti` copia este dibujo a su atlas con `GetPixels`, y una
        // textura marcada como no legible ahi tira excepcion — la casilla
        // quedaria vacia y esta forma no saldria nunca.
        texture.Apply();

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, Size, Size),
            new Vector2(0.5f, 0.5f), Size, 0, SpriteMeshType.FullRect);
        sprite.name = "FlorDeLoto";

        return sprite;
    }
}
