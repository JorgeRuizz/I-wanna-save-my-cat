using UnityEngine;

/// <summary>
/// Los dibujos del sello: glifos mágicos y la "Z" del sueño.
///
/// POR QUE RUNAS INVENTADAS Y NO SIMBOLOS CONOCIDOS. Un símbolo que el jugador
/// reconoce —una estrella, una cruz, una letra— le dice algo que no queremos
/// decir. Estos glifos no significan nada en ningún idioma: están hechos de
/// trazos rectos y quiebres en ángulo, que es lo que el ojo lee como "escritura
/// de otra cosa". Que no se puedan leer ES el efecto.
///
/// SON CINCO Y SE REPITEN POCO. Con uno solo, cuatro copias alrededor de la
/// jaula se leen como un patrón decorativo; con cinco distintos, como una
/// inscripción. Tampoco hacen falta más: a doce píxeles, el sexto ya no se
/// distingue del tercero.
///
/// SE DIBUJAN POR TRAZOS, no pixel por pixel, porque una runa es un conjunto de
/// líneas rectas y escribirla como mapa de bits sería anotar a mano lo que una
/// lista de segmentos dice sola.
/// </summary>
public static class SealSpriteFactory
{
    private const int RuneSize = 12;
    private const int ZSize = 10;

    /// <summary>Cada runa, como una lista de segmentos en coordenadas de 0 a 1.
    /// Trazos rectos y quiebres duros: nada de curvas, que leerían como dibujo
    /// y no como escritura.</summary>
    private static readonly float[][] RuneStrokes =
    {
        // Un tridente quebrado
        new[] { 0.5f,0.1f, 0.5f,0.9f,   0.2f,0.35f, 0.5f,0.55f,   0.8f,0.35f, 0.5f,0.55f },
        // Un rombo partido al medio
        new[] { 0.5f,0.1f, 0.15f,0.5f,  0.15f,0.5f, 0.5f,0.9f,    0.5f,0.1f, 0.85f,0.5f,  0.85f,0.5f, 0.5f,0.9f,  0.3f,0.5f, 0.7f,0.5f },
        // Un gancho con travesaño
        new[] { 0.25f,0.1f, 0.25f,0.75f, 0.25f,0.75f, 0.7f,0.9f,  0.1f,0.4f, 0.6f,0.4f },
        // Una flecha hacia abajo con barras
        new[] { 0.5f,0.15f, 0.5f,0.85f,  0.25f,0.6f, 0.5f,0.85f,  0.75f,0.6f, 0.5f,0.85f,  0.2f,0.25f, 0.8f,0.25f },
        // Un zigzag encerrado
        new[] { 0.2f,0.15f, 0.8f,0.15f,  0.8f,0.15f, 0.2f,0.55f,  0.2f,0.55f, 0.8f,0.85f },
    };

    private static Sprite[] runes;
    private static Sprite sleepZ;

    public static int RuneCount
    {
        get { return RuneStrokes.Length; }
    }

    public static Sprite Rune(int index)
    {
        if (runes == null) runes = new Sprite[RuneStrokes.Length];

        int i = ((index % RuneStrokes.Length) + RuneStrokes.Length) % RuneStrokes.Length;
        if (runes[i] == null) runes[i] = BuildRune(RuneStrokes[i]);

        return runes[i];
    }

    /// <summary>La "Z" del sueño. Estilizada: los tres trazos clásicos, pero
    /// con las puntas rectas y el palo del medio bien inclinado, que es lo que
    /// la hace leer como letra dibujada y no como texto.</summary>
    public static Sprite SleepZ
    {
        get { return sleepZ != null ? sleepZ : (sleepZ = BuildZ()); }
    }

    private static Sprite BuildRune(float[] strokes)
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(RuneSize);

        for (int i = 0; i + 3 < strokes.Length; i += 4)
        {
            DrawLine(tex, RuneSize,
                strokes[i] * (RuneSize - 1), strokes[i + 1] * (RuneSize - 1),
                strokes[i + 2] * (RuneSize - 1), strokes[i + 3] * (RuneSize - 1));
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, RuneSize, RuneSize), new Vector2(0.5f, 0.5f), 32);
    }

    private static Sprite BuildZ()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(ZSize);

        float max = ZSize - 1;

        DrawLine(tex, ZSize, max * 0.15f, max * 0.85f, max * 0.85f, max * 0.85f);
        DrawLine(tex, ZSize, max * 0.85f, max * 0.85f, max * 0.15f, max * 0.15f);
        DrawLine(tex, ZSize, max * 0.15f, max * 0.15f, max * 0.85f, max * 0.15f);

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, ZSize, ZSize), new Vector2(0.5f, 0.5f), 32);
    }

    /// <summary>Un trazo recto, pixel a pixel.
    ///
    /// Sale BLANCO a propósito: el color lo pone quien lo usa, tiñendo el
    /// `SpriteRenderer`. Así el mismo glifo puede tomar el tono violeta del
    /// hechizo sin hornear una copia por color.</summary>
    private static void DrawLine(Texture2D tex, int size, float x0, float y0, float x1, float y1)
    {
        float dx = x1 - x0;
        float dy = y1 - y0;

        int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy))));

        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;

            ProceduralSpriteUtils.SetPixelSafe(tex, size,
                Mathf.RoundToInt(x0 + dx * t),
                Mathf.RoundToInt(y0 + dy * t),
                Color.white);
        }
    }
}
