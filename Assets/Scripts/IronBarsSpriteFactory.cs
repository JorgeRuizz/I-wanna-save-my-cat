using UnityEngine;

/// <summary>
/// La reja de barrotes que cierra el pasillo de salida, dibujada por código.
///
/// POR QUE DEJO DE SER UNA PUERTA DE MADERA. Una puerta se abre: gira, y sigue
/// ahí al costado. Eso contaba mal lo que pasa — el Centro no abre una puerta,
/// FUERZA UN CIERRE, y lo que tiene que quedar después es el paso libre. Una
/// reja que sale del piso y vuelve a meterse en él es exactamente esa idea: no
/// queda nada en el camino, solo los agujeros por donde salía.
///
/// Y ADEMAS RESUELVE EL PROBLEMA DE LECTURA. Con la puerta de madera el jugador
/// no tenía forma de ver si estaba abierta o cerrada salvo intentando pasar;
/// con los barrotes, el estado ES la imagen — están o no están.
///
/// DOS DIBUJOS Y NADA MAS: la reja entera y el piso agujereado. La bajada no es
/// una animación de fotogramas sino el sprite de la reja corriéndose hacia
/// abajo detrás de una máscara (ver `LevelExitDoor`), que a esta escala se ve
/// igual y no obliga a hornear diez estados intermedios.
/// </summary>
public static class IronBarsSpriteFactory
{
    private const int Size = 32;
    private const int BarCount = 4;

    private static readonly Color Iron = new Color(0.46f, 0.49f, 0.55f);
    private static readonly Color IronLight = new Color(0.68f, 0.72f, 0.78f);
    private static readonly Color IronDark = new Color(0.24f, 0.26f, 0.31f);
    private static readonly Color Hole = new Color(0.05f, 0.05f, 0.07f);
    private static readonly Color HoleRim = new Color(0.16f, 0.17f, 0.2f);

    private static Sprite bars;
    private static Sprite sockets;

    /// <summary>La reja arriba: los barrotes cerrando el paso.</summary>
    public static Sprite Bars
    {
        get { return bars != null ? bars : (bars = BuildBars()); }
    }

    /// <summary>Y el piso cuando ya se metieron: solo los agujeros.</summary>
    public static Sprite Sockets
    {
        get { return sockets != null ? sockets : (sockets = BuildSockets()); }
    }

    private static Sprite BuildBars()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        // Los barrotes, repartidos a lo ancho. Cada uno con su brillo a la
        // izquierda y su sombra a la derecha: a 32 píxeles eso es TODO el
        // volumen que hay, y sin ello se ven como rayas pintadas.
        for (int i = 0; i < BarCount; i++)
        {
            int cx = Mathf.RoundToInt((i + 0.5f) * Size / BarCount);

            for (int y = 3; y < Size - 2; y++)
            {
                ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx - 1, y, IronLight);
                ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx, y, Iron);
                ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx + 1, y, IronDark);
            }

            // La punta, redondeada: un barrote cortado en seco se ve como un
            // rectángulo, y con la punta se lee como algo que SALIO de abajo.
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, cx, Size - 2, IronLight);
        }

        // Dos travesaños que los unen. Son lo que convierte cuatro barras
        // sueltas en UNA reja: sin ellos el ojo ve una cerca endeble, con ellos
        // ve una sola pieza de hierro.
        DrawCrossbar(tex, Size - 7);
        DrawCrossbar(tex, 7);

        // Y el zócalo del que salen, abajo de todo.
        for (int x = 0; x < Size; x++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, 2, IronDark);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, 1, HoleRim);
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 32);
    }

    private static void DrawCrossbar(Texture2D tex, int y)
    {
        for (int x = 1; x < Size - 1; x++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y, Iron);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y + 1, IronDark);
        }
    }

    private static Sprite BuildSockets()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        // Solo las ranuras por donde se metieron. Oscuras y con un borde apenas
        // más claro arriba: ese borde es lo que las hace leer como AGUJEROS y
        // no como manchas pintadas en el piso — es la misma lógica con la que
        // el tileset dibuja la ceja de un hueco.
        for (int i = 0; i < BarCount; i++)
        {
            int cx = Mathf.RoundToInt((i + 0.5f) * Size / BarCount);

            for (int x = cx - 2; x <= cx + 2; x++)
            {
                ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, 2, Hole);
                ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, 3, Hole);
                ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, 4, HoleRim);
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 32);
    }
}
