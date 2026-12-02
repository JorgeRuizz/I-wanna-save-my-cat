using UnityEngine;

/// <summary>
/// El arco de madera del mago y una flecha de respaldo, dibujados por código.
/// En juego, la cuerda reutiliza directamente el sprite del proyectil para
/// conservar la misma silueta.
///
/// ====================== POR QUÉ UN ARCO Y NO UNA BARRA ======================
///
/// La fuerza del tiro se mostraba rellenando de color la propia curva del
/// apuntado (ver `PlayerAttack.UpdateArcFillColor`): una barra de progreso
/// doblada. Funcionaba, pero contaba la mecánica en el idioma equivocado — el
/// jugador no está llenando una barra, está tensando un arco. Un arco con la
/// cuerda estirándose dice lo mismo sin tener que aprender nada.
///
/// ====================== APUNTA HACIA +X ======================
///
/// El arco se dibuja mirando a la derecha y quien lo use lo rota desde ahí.
/// Hacia +X y no hacia +Y —al revés que el Cañón— porque acá el ángulo sale de
/// `Mathf.Atan2(aim.y, aim.x)`, que mide desde +X: con el dibujo en ese eje, el
/// ángulo se aplica tal cual y no hay desfase que recordar.
///
/// La CURVA mira hacia adelante y la CUERDA hacia atrás, que es como se sostiene
/// un arco de verdad: la madera va del lado del blanco.
/// </summary>
public static class BowSpriteFactory
{
    private const int Size = 32;

    private static readonly Color Wood = new Color(0.45f, 0.29f, 0.15f);
    private static readonly Color WoodLight = new Color(0.62f, 0.42f, 0.23f);
    private static readonly Color WoodDark = new Color(0.30f, 0.18f, 0.09f);
    private static readonly Color Grip = new Color(0.25f, 0.16f, 0.11f);
    private static readonly Color Outline = new Color(0f, 0f, 0f, 1f);

    private static readonly Color ArrowOutline = new Color32(24, 20, 37, 255);
    private static readonly Color ArrowShaft = new Color32(184, 111, 80, 255);
    private static readonly Color ArrowTip = new Color32(234, 212, 170, 255);

    private static Sprite bow;
    private static Sprite arrow;

    public static Sprite Bow => bow != null ? bow : (bow = BuildBow());

    /// <summary>Flecha de respaldo con la misma silueta compacta del proyectil.
    /// En juego normalmente se usa el propio sprite del prefab de flecha.</summary>
    public static Sprite NockedArrow => arrow != null ? arrow : (arrow = BuildArrow());

    private static Sprite BuildBow()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        const int cy = Size / 2;

        // LA PALA, UN ARCO DE CÍRCULO. Se barre el eje vertical y para cada
        // altura se calcula cuánto se adelanta la madera: máximo en el medio
        // (la empuñadura) y cero en las puntas, que es la forma de un arco en
        // reposo.
        //
        // Dibujado punto a punto y no con una fórmula de curva bonita: a 32
        // píxeles lo que decide si se lee como arco es el GROSOR, no la
        // exactitud de la curva.
        const int halfSpan = 12;         // de la punta de arriba a la de abajo
        const float depth = 7f;          // cuánto se adelanta el centro

        for (int dy = -halfSpan; dy <= halfSpan; dy++)
        {
            float t = dy / (float)halfSpan;

            // Una parábola: 1 en el medio, 0 en las puntas.
            int x = Mathf.RoundToInt(depth * (1f - t * t)) + 8;

            int y = cy + dy;

            ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, y, Wood);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, x + 1, y, WoodLight);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, x - 1, y, WoodDark);
        }

        // LA EMPUÑADURA, más oscura y más gruesa, en el centro. Es lo que
        // parte el arco en dos palas y lo que dice dónde lo agarra la mano.
        for (int dy = -3; dy <= 3; dy++)
        {
            int y = cy + dy;

            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 14, y, Grip);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 15, y, Grip);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 16, y, WoodDark);
        }

        ProceduralSpriteUtils.ApplyOutline(tex, Size, Outline);
        tex.Apply();

        // El pivote en el centro: el arco gira alrededor de su empuñadura.
        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 32);
    }

    private static Sprite BuildArrow()
    {
        // Misma silueta compacta de Arrow.png: outline oscuro, cuerpo de
        // madera rojiza y punta clara. Se usa solo como respaldo si falta el
        // sprite del prefab del proyectil.
        const int w = 11;
        const int h = 3;

        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(w, h);
        for (int x = 0; x <= 9; x++) tex.SetPixel(x, 2, ArrowOutline);
        tex.SetPixel(0, 1, ArrowOutline);
        for (int x = 1; x <= 7; x++) tex.SetPixel(x, 1, ArrowShaft);
        tex.SetPixel(8, 1, ArrowTip);
        tex.SetPixel(9, 1, ArrowTip);
        tex.SetPixel(10, 1, ArrowOutline);
        for (int x = 1; x <= 10; x++) tex.SetPixel(x, 0, ArrowOutline);

        tex.Apply();

        // Mismo pivote centrado que el sprite del proyectil.
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 20);
    }
}
