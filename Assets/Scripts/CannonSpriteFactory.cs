using UnityEngine;

/// <summary>
/// El Cañón de Meteoritos, dibujado por código — mismo criterio que el resto
/// del arte de este juego.
///
/// ====================== VISTO DESDE ARRIBA, Y APUNTANDO ======================
///
/// El juego es cenital, así que un cañón se ve como lo que es desde arriba: un
/// tubo largo saliendo de una base ancha sobre dos ruedas. Lo único que de
/// verdad importa del dibujo es que se LEA hacia dónde dispara, porque esa es
/// la mecánica entera — el cañón no gira solo, así que si el jugador no puede
/// ver su dirección de un vistazo no puede colocarlo bien.
///
/// Tres cosas lo dicen a la vez, y las tres son deliberadas:
///   - El TUBO sale claramente de un lado y es más largo que ancho.
///   - La BOCA es más clara que el tubo, con un punto oscuro en el centro: es
///     el agujero por donde sale el meteorito.
///   - La CULATA del lado opuesto es ancha y oscura, así que los dos extremos
///     no se confunden ni mirando de reojo.
///
/// ====================== APUNTA HACIA ARRIBA A ESCALA CERO ======================
///
/// El dibujo mira hacia +Y, y quien lo coloque lo rota desde ahí. Hacia arriba
/// y no hacia la derecha porque las rotaciones del juego se cuentan desde Y
/// (ver `CannonPlacer`), así que con el dibujo apuntando a Y un ángulo de 0
/// significa "como está dibujado" y no hay que acordarse de un desfase de 90
/// grados en ningún lado.
/// </summary>
public static class CannonSpriteFactory
{
    private const int Size = 32;

    private static readonly Color Barrel = new Color(0.27f, 0.29f, 0.33f);
    private static readonly Color BarrelLight = new Color(0.40f, 0.43f, 0.48f);
    private static readonly Color Muzzle = new Color(0.56f, 0.59f, 0.64f);
    private static readonly Color Bore = new Color(0.07f, 0.07f, 0.09f);
    private static readonly Color Wood = new Color(0.40f, 0.26f, 0.15f);
    private static readonly Color WoodDark = new Color(0.28f, 0.17f, 0.09f);
    private static readonly Color Iron = new Color(0.19f, 0.20f, 0.23f);
    private static readonly Color Outline = new Color(0f, 0f, 0f, 1f);

    private static Sprite cannon;

    public static Sprite Cannon => cannon != null ? cannon : (cannon = Build());

    private static Sprite Build()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        const int cx = Size / 2;

        // LA CUREÑA DE MADERA, abajo: es la parte ancha, y lo que hace que el
        // extremo de atrás se distinga del de adelante sin mirar dos veces.
        ProceduralSpriteUtils.DrawRect(tex, Size, cx, 9, 6, 5, Wood);
        ProceduralSpriteUtils.DrawRect(tex, Size, cx, 6, 7, 2, WoodDark);

        // Las dos ruedas, una a cada lado de la cureña.
        foreach (int side in new[] { -1, 1 })
        {
            ProceduralSpriteUtils.DrawRect(tex, Size, cx + side * 7, 9, 1, 3, Iron);
        }

        // EL TUBO, largo y hacia arriba. Más estrecho que la cureña: es lo que
        // convierte el bulto en un arma con una punta.
        ProceduralSpriteUtils.DrawRect(tex, Size, cx, 18, 3, 8, Barrel);

        // Un reflejo a la izquierda del tubo, para que se lea como cilindro y
        // no como una barra plana.
        for (int y = 11; y <= 25; y++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx - 2, y, BarrelLight);
        }

        // Los dos aros de refuerzo del cañón antiguo.
        ProceduralSpriteUtils.DrawRect(tex, Size, cx, 15, 4, 0, Iron);
        ProceduralSpriteUtils.DrawRect(tex, Size, cx, 21, 4, 0, Iron);

        // LA BOCA: un bloque claro más ancho que el tubo, con el ánima oscura
        // hundida en el medio. Es el detalle que más trabaja de todo el dibujo
        // — un agujero negro en la punta se lee como "por acá sale".
        //
        // EL ÁNIMA VA EN LA FILA DEL MEDIO Y NO EN LA DE LA PUNTA, y eso costó
        // tres intentos de render antes de abrir Unity:
        //   - Con el ánima de 3x3 pisando la boca entera, lo que quedaba eran
        //     DOS BULTOS CLAROS con un hueco entre medio: parecía un cañón con
        //     orejas, no una boca.
        //   - Poniéndola en la fila de la punta pasaba lo mismo más fino: le
        //     partía el borde claro al medio y seguían leyéndose dos puntas.
        // Hundida una fila, en cambio, el borde claro queda entero alrededor y
        // el negro se lee como lo que es: un agujero adentro de la boca.
        ProceduralSpriteUtils.DrawRect(tex, Size, cx, 26, 4, 1, Muzzle);
        ProceduralSpriteUtils.DrawRect(tex, Size, cx, 26, 1, 0, Bore);

        // El muñón, donde el tubo se apoya en la cureña.
        ProceduralSpriteUtils.DrawRect(tex, Size, cx, 13, 5, 1, Iron);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, Outline);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 32);
    }
}
