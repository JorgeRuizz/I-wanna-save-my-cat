using UnityEngine;

/// <summary>
/// Los escalones de bloque que bajan por el hueco de salida (ver
/// `ProceduralLevelGenerator.CarveLevelExitHole`).
///
/// POR QUÉ HACEN FALTA. El hueco de bajada era un rectángulo negro y nada más, y
/// un rectángulo negro dice "acá te caes", no "acá se baja". Son dos mensajes
/// distintos y el juego necesita el segundo: esa es la salida del piso, no una
/// forma de morir. Con escalones, el agujero pasa a leerse como una escalera —
/// y de paso la animación del jugador puede dejar de ser una caída y pasar a ser
/// un descenso (ver `HoleFallHazard`).
///
/// CÓMO ESTÁ DIBUJADO, que es lo único que lo hace leer bien a esta escala:
///
/// - **Cada escalón son dos franjas, no una.** Arriba la huella (donde se pisa),
///   clara, de dos píxeles; abajo la contrahuella, oscura. Un escalón de un solo
///   tono es una raya; lo que lo convierte en escalón es el par claro/oscuro,
///   porque es lo que hace el ojo con una escalera real: ve la cara iluminada y
///   la sombra debajo.
/// - **El borde de la huella va más claro todavía.** Un píxel de canto. Sin eso,
///   tres escalones seguidos se leen como un degradé en vez de como tres cosas.
/// - **Y cada celda del hueco va MÁS OSCURA que la anterior** (lo aplica quien
///   los crea, tiñendo el sprite). Es lo que cuenta que la escalera se mete
///   hacia abajo: a esta escala no hay perspectiva que valga, así que la
///   profundidad la tiene que dar la luz.
///
/// LA ORIENTACIÓN IMPORTA porque el pasillo de salida puede correr en las cuatro
/// direcciones. Las franjas van SIEMPRE perpendiculares a la bajada: en un
/// pasillo vertical quedan horizontales (se baja hacia el fondo de la pantalla) y
/// en uno horizontal quedan verticales (se baja hacia un costado).
/// </summary>
public static class StairsSpriteFactory
{
    private const int Size = 32;

    /// <summary>Cuántos escalones entran por celda. Tres a 32 píxeles deja algo
    /// más de 10 por escalón, que es lo mínimo para que la huella y la
    /// contrahuella se distingan. Con cuatro, cada franja queda en 8 y el par
    /// claro/oscuro se empasta.</summary>
    private const int StepsPerCell = 3;

    private static readonly Color Tread = new Color(0.46f, 0.49f, 0.58f);
    private static readonly Color TreadEdge = new Color(0.62f, 0.66f, 0.76f);
    private static readonly Color Riser = new Color(0.17f, 0.18f, 0.25f);

    private static Sprite vertical;
    private static Sprite horizontal;

    /// <summary>El sprite de una celda de escalera. `alongY` en true para un
    /// pasillo vertical (franjas horizontales); en false para uno horizontal.
    ///
    /// Se cachean los dos y se tiñen al asignarlos: un sprite por orientación
    /// alcanza para todo el juego, porque lo que cambia de celda en celda es el
    /// color, no el dibujo.</summary>
    public static Sprite Get(bool alongY)
    {
        if (alongY) return vertical != null ? vertical : (vertical = Build(true));

        return horizontal != null ? horizontal : (horizontal = Build(false));
    }

    private static Sprite Build(bool alongY)
    {
        Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);

        int stepThickness = Size / StepsPerCell;

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                // La coordenada que avanza "hacia abajo" de la escalera. En un
                // pasillo vertical es la Y; en uno horizontal, la X.
                int along = alongY ? y : x;

                int withinStep = along % stepThickness;

                Color color;

                if (withinStep == stepThickness - 1) color = TreadEdge;
                else if (withinStep >= stepThickness - 3) color = Tread;
                else color = Riser;

                tex.SetPixel(x, y, color);
            }
        }

        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.Apply();

        return Sprite.Create(tex, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), Size);
    }

    /// <summary>Qué tan oscura va la celda número `index` de `total`.
    ///
    /// No baja hasta negro: el último escalón se sigue viendo. Si se apagara del
    /// todo, la escalera terminaría en el mismo rectángulo negro que esto vino a
    /// reemplazar, y justo en el extremo al que el jugador camina.</summary>
    public static Color DepthTint(int index, int total)
    {
        float t = total > 1 ? index / (float)(total - 1) : 0f;

        float shade = Mathf.Lerp(1f, 0.42f, t);
        return new Color(shade, shade, shade, 1f);
    }
}
