using UnityEngine;

/// <summary>El corazón con ala del confeti, en dos piezas.
///
/// ====================== POR QUE DOS SPRITES Y NO UNO ======================
///
/// Pedido: "un tercer tipo de icono (...) el corazon seria el que cambia de
/// color, el ala blanca no (...) que sea el puro corazon y el ala, no la bola
/// morada de fondo".
///
/// El confeti pinta cada particula con UN color, que multiplica su dibujo
/// (ver `EggConfetti`). Con las dos cosas en la misma imagen, el ala se
/// teñiria junto con el corazon y no hay color que arregle eso: lo que se
/// pide son DOS tintes distintos sobre la misma particula.
///
/// Por eso son dos dibujos del mismo tamaño y YA ALINEADOS entre si: el
/// confeti los dibuja uno encima del otro con la misma posicion, el mismo
/// giro y el mismo tamaño, y lo unico que cambia entre los dos es el color.
/// Alineados aca, el que los dibuja no tiene que saber nada de como encaja
/// un ala sobre un corazon.
///
/// ====================== Y LA BOLA MORADA NO ESTA ======================
///
/// En la imagen de referencia los dos van adentro de un circulo morado. El
/// pedido lo descarta explicitamente, y ademas no sobreviviria al confeti: un
/// disco relleno teñido de ocho colores distintos taparia las dos siluetas
/// que son el punto del icono.
public static class HeartWingSpriteFactory
{
    private const int Size = 16;

    /// <summary>El corazón, lleno. Es el que se tiñe.</summary>
    private static readonly string[] HeartArt =
    {
        "................",
        "................",
        "..###......###..",
        ".#####....#####.",
        ".##############.",
        ".##############.",
        ".##############.",
        "..############..",
        "..############..",
        "...##########...",
        "....########....",
        ".....######.....",
        "......####......",
        ".......##.......",
        "................",
        "................",
    };

    /// <summary>El ala: un trazo curvo que cruza el corazón en diagonal y se
    /// afina en las dos puntas.
    ///
    /// ES UN TRAZO Y NO UNA MEDIA LUNA LLENA. Probadas las dos formas sobre
    /// el corazón, la media luna se comía la mitad del dibujo de abajo y lo
    /// que quedaba no se leía como corazón ni como ala. El trazo cruza y deja
    /// ver las dos cosas, que es lo que hace el ala de la imagen.</summary>
    private static readonly string[] WingArt =
    {
        "................",
        "................",
        "................",
        "................",
        "................",
        "..##............",
        "..###...........",
        "..####..........",
        "..####..........",
        "...#####........",
        "....#####.......",
        ".....######.....",
        "......#####.....",
        "................",
        "................",
        "................",
    };

    private static Sprite heart;
    private static Sprite wing;

    public static Sprite Heart => heart != null ? heart : (heart = Build(HeartArt, "CorazonDeConfeti"));

    public static Sprite Wing => wing != null ? wing : (wing = Build(WingArt, "AlaDeConfeti"));

    private static Sprite Build(string[] art, string name)
    {
        Texture2D texture = ProceduralSpriteUtils.NewTransparentTexture(Size);

        for (int y = 0; y < Size; y++)
        {
            string row = art[Size - 1 - y];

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
        sprite.name = name;

        return sprite;
    }
}
