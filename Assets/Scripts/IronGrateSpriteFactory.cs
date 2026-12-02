using UnityEngine;

/// <summary>
/// La Reja de Hierro y su palanca, dibujadas por código.
///
/// EL PROBLEMA DE DIBUJAR ALGO ALTO EN UN JUEGO VISTO DESDE ARRIBA. Una reja es
/// una pared de barrotes: lo que la hace peligrosa es que es ALTA, y desde
/// arriba la altura no se ve. Si se dibujara el tramo de reja como ocupa en el
/// piso —una celda— se leería como una alfombra con rayas.
///
/// Se resuelve con tres cosas, y las tres son la misma idea:
///
/// - **El sprite es MÁS ALTO que su celda** y se apoya por abajo (pivote en la
///   base). Los barrotes se dibujan hacia arriba, invadiendo lo que hay detrás,
///   igual que haría una pared de verdad.
/// - **Sombreado de abajo hacia arriba**: la base oscura y la punta clara. Es la
///   pista que el ojo usa para leer que algo se levanta hacia la luz, y sin ella
///   los barrotes se ven planos por altos que sean.
/// - **Las puntas se afinan**: los dos renglones de arriba quedan de un píxel.
///   Una reja termina en punta, no cortada al ras, y eso de paso dice "por
///   encima tampoco".
///
/// POR QUÉ DOS BARROTES POR CELDA Y NO TRES. Se probó con tres y el dibujo
/// quedaba casi macizo: cada barrote se lleva su ancho MÁS un píxel de contorno
/// negro de cada lado, así que con tres apenas sobraba un píxel de aire entre
/// uno y otro. Y que se vea A TRAVÉS no es un adorno — es lo que deja al jugador
/// mirar lo que se le viene encima mientras está protegido; una reja opaca sería
/// una pared.
///
/// Con dos por celda los barrotes caen cada 8 píxeles, o sea media unidad de
/// mundo, y el espaciado queda PAREJO TAMBIÉN EN EL EMPALME entre celda y celda
/// (centros en 3 y 11: ocho de separación adentro y ocho cruzando a la celda de
/// al lado). Un tramo de ocho celdas se lee como una sola reja y no como ocho
/// pedazos pegados, que es justo lo que delata una repetición mal espaciada.
///
/// El hueco del piso va aparte (`FloorSlot`) porque no se levanta ni se
/// esconde: una vez instalada la trampa, esas ranuras se quedan ahí para
/// siempre — es lo que le dice al jugador dónde hay una reja aunque esté baja.
/// </summary>
public static class IronGrateSpriteFactory
{
    private const int CellSize = 16;

    /// <summary>Cuánto más alto que su celda es el tramo de reja. Tres veces:
    /// menos no se lee como alto, más tapa media pantalla.</summary>
    private const int BarHeight = CellSize * 3;

    /// <summary>En qué píxel arranca cada barrote, y cuánto mide de ancho. Ver
    /// la explicación de por qué son dos y no tres en el resumen de la
    /// clase.</summary>
    private static readonly int[] BarColumns = { 2, 10 };
    private const int BarWidth = 3;

    private static readonly Color IronDark = new Color(0.22f, 0.24f, 0.29f);
    private static readonly Color IronMid = new Color(0.38f, 0.41f, 0.47f);
    private static readonly Color IronLit = new Color(0.58f, 0.62f, 0.69f);
    private static readonly Color SlotDark = new Color(0.07f, 0.07f, 0.1f);
    private static readonly Color SlotRim = new Color(0.3f, 0.32f, 0.36f);
    private static readonly Color LeverGrip = new Color(0.85f, 0.3f, 0.25f);
    private static readonly Color Outline = new Color(0f, 0f, 0f, 1f);

    private static Sprite bars;
    private static Sprite floorSlot;
    private static Sprite lever;
    private static Sprite leverPulled;

    /// <summary>Un tramo de reja de UNA celda de ancho, alto de tres.</summary>
    public static Sprite Bars => bars != null ? bars : (bars = BuildBars());

    /// <summary>La ranura del piso por donde salen los barrotes.</summary>
    public static Sprite FloorSlot => floorSlot != null ? floorSlot : (floorSlot = BuildFloorSlot());

    public static Sprite Lever => lever != null ? lever : (lever = BuildLever(false));
    public static Sprite LeverPulled => leverPulled != null ? leverPulled : (leverPulled = BuildLever(true));

    private static Sprite BuildBars()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(CellSize, BarHeight);

        foreach (int x in BarColumns)
        {
            for (int y = 0; y < BarHeight; y++)
            {
                // El sombreado de abajo hacia arriba: oscuro en la base, claro
                // en la punta. Es lo que hace que se lea como algo levantado y
                // no como una raya pintada en el piso.
                float t = (float)y / BarHeight;
                Color color = t < 0.35f ? IronDark : (t < 0.75f ? IronMid : IronLit);

                // Los dos renglones de arriba se afinan a un píxel: ahí está la
                // punta.
                bool isTip = y >= BarHeight - 2;
                int width = isTip ? 1 : BarWidth;
                int startX = isTip ? x + BarWidth / 2 : x;

                for (int i = 0; i < width; i++)
                {
                    ProceduralSpriteUtils.SetPixelSafe(tex, CellSize, BarHeight, startX + i, y, color);
                }
            }
        }

        // Dos travesaños horizontales que atan los barrotes. Además de verse
        // bien, son lo que hace que el tramo se lea como UNA reja: cruzan de
        // lado a lado de la celda, así que al repetirse se encadenan de celda a
        // celda en una sola línea continua.
        int[] crossRows = { BarHeight / 3, (BarHeight * 2) / 3 };

        foreach (int y in crossRows)
        {
            for (int x = 1; x < CellSize - 1; x++)
            {
                ProceduralSpriteUtils.SetPixelSafe(tex, CellSize, BarHeight, x, y, IronMid);
            }
        }

        ProceduralSpriteUtils.ApplyOutline(tex, CellSize, BarHeight, Outline);
        tex.Apply();

        // Pivote en la BASE: colocarla es poner su pie en la celda, y lo alto
        // sobresale hacia arriba solo.
        return Sprite.Create(tex, new Rect(0, 0, CellSize, BarHeight), new Vector2(0.5f, 0f), CellSize);
    }

    /// <summary>Las ranuras del piso, alineadas con los barrotes.
    ///
    /// Van sin contorno negro a propósito: es un agujero en el piso, no un
    /// objeto encima del piso. Un contorno lo levantaría.</summary>
    private static Sprite BuildFloorSlot()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(CellSize);

        foreach (int x in BarColumns)
        {
            for (int y = 6; y <= 9; y++)
            {
                for (int i = 0; i < BarWidth; i++)
                {
                    ProceduralSpriteUtils.SetPixelSafe(tex, CellSize, x + i, y, SlotDark);
                }
            }

            // Un reborde claro arriba del agujero: el labio de la ranura, que
            // es lo que la hace leer como hundida y no como una mancha.
            for (int i = 0; i < BarWidth; i++)
            {
                ProceduralSpriteUtils.SetPixelSafe(tex, CellSize, x + i, 10, SlotRim);
            }
        }

        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, CellSize, CellSize), new Vector2(0.5f, 0.5f), CellSize);
    }

    /// <summary>La palanca de la pared. Dos estados.
    ///
    /// SE INCLINA A UN LADO O AL OTRO, no arriba y abajo. Lo primero que se
    /// probó fue lo obvio —brazo arriba contra brazo abajo— y no funcionó: el
    /// brazo hacia abajo termina encima de su propia placa y los dos se fusionan
    /// en una manchita. Inclinándose a los costados los dos estados salen
    /// limpios y, sobre todo, se distinguen de un vistazo, que es lo único que
    /// se le pide a un interruptor.
    ///
    /// El puño va ROJO solo en el estado "reja baja", o sea el estado en que
    /// apretar hace algo. El rojo acá no es peligro: es el color de "esto se
    /// usa".
    ///
    /// Y el brazo es de tres píxeles de ancho porque uno no sobrevive: el
    /// contorno negro lo rodea de los dos lados y deja una linea negra con un
    /// punto de metal adentro.</summary>
    private static Sprite BuildLever(bool pulled)
    {
        const int size = 16;
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(size);

        // La placa de la base, abajo y ancha.
        ProceduralSpriteUtils.DrawRect(tex, size, 8, 2, 4, 1, IronDark);
        ProceduralSpriteUtils.DrawRect(tex, size, 8, 2, 3, 0, IronMid);

        int pivotX = 8;
        int pivotY = 3;
        int tipX = pulled ? 3 : 13;
        int tipY = 12;

        // Paso a paso por el lado más largo, así el brazo sale CONTINUO. Con un
        // paso fijo quedaban huecos en diagonal y el brazo se veía cortado.
        int steps = Mathf.Max(Mathf.Abs(tipX - pivotX), Mathf.Abs(tipY - pivotY));

        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            int x = Mathf.RoundToInt(Mathf.Lerp(pivotX, tipX, t));
            int y = Mathf.RoundToInt(Mathf.Lerp(pivotY, tipY, t));

            ProceduralSpriteUtils.DrawRect(tex, size, x, y, 1, 0, IronLit);
        }

        // El puño, para que se vea agarrable.
        ProceduralSpriteUtils.DrawRect(tex, size, tipX, tipY, 1, 1, pulled ? IronMid : LeverGrip);

        ProceduralSpriteUtils.ApplyOutline(tex, size, Outline);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
