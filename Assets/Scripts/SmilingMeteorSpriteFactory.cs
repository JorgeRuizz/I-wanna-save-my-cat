using UnityEngine;

/// <summary>
/// El meteorito sonriente del final del tutorial y el hueco que deja en el
/// techo. Dibujados por código como el resto del arte de estas sesiones.
///
/// LA CARA ES EL PUNTO. El meteorito de combate (`MeteorVisualFactory.Rock`) es
/// una piedra y tiene que leerse como una amenaza. Este es el mismo objeto con
/// una sonrisa, y esa diferencia hace todo el trabajo narrativo: el tutorial lo
/// cuenta un gato con cara feliz que cae en paracaídas, y este meteorito cierra
/// ese tono justo antes de que el juego se ponga serio. Es lo último amable que
/// el jugador ve antes de bajar.
///
/// Por eso no se reusa el sprite de combate con un tinte: la cara no es un
/// detalle de color, es lo único que distingue "esto te va a ayudar" de "esto te
/// va a matar", y los dos aparecen en el mismo juego.
/// </summary>
public static class SmilingMeteorSpriteFactory
{
    private const int MeteorSize = 20;
    private const int HoleSize = 24;

    private static Sprite meteor;
    private static Sprite hole;

    public static Sprite Meteor => meteor != null ? meteor : (meteor = BuildMeteor());
    public static Sprite Hole => hole != null ? hole : (hole = BuildHole());

    private static Sprite BuildMeteor()
    {
        Color rock = new Color(0.42f, 0.36f, 0.36f);
        Color lit = new Color(0.58f, 0.5f, 0.47f);
        Color ember = new Color(1f, 0.55f, 0.2f);
        Color face = new Color(0.12f, 0.1f, 0.1f);

        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(MeteorSize);

        int center = MeteorSize / 2;
        int radius = 8;

        // El cuerpo: un disco con el lado de arriba a la izquierda más claro,
        // que es de donde se entiende que viene la luz en todo el juego.
        for (int y = 0; y < MeteorSize; y++)
        {
            for (int x = 0; x < MeteorSize; x++)
            {
                float dx = x - center + 0.5f;
                float dy = y - center + 0.5f;
                if (dx * dx + dy * dy > radius * radius) continue;

                bool highlight = dx + dy < -radius * 0.35f;
                ProceduralSpriteUtils.SetPixelSafe(tex, MeteorSize, x, y, highlight ? lit : rock);
            }
        }

        // Brasas en el borde de abajo: viene cayendo y entrando en calor.
        for (int x = center - 5; x <= center + 5; x++)
        {
            int y = center - radius + Mathf.Abs(x - center) / 2;
            ProceduralSpriteUtils.SetPixelSafe(tex, MeteorSize, x, y, ember);
            ProceduralSpriteUtils.SetPixelSafe(tex, MeteorSize, x, y + 1, ember);
        }

        // LA CARA. Dos ojos y una sonrisa curva de cinco píxeles: a este tamaño
        // una boca más grande se come el cuerpo y una más chica no se lee.
        ProceduralSpriteUtils.DrawRect(tex, MeteorSize, center - 3, center + 2, 1, 1, face);
        ProceduralSpriteUtils.DrawRect(tex, MeteorSize, center + 3, center + 2, 1, 1, face);

        ProceduralSpriteUtils.SetPixelSafe(tex, MeteorSize, center - 3, center - 2, face);
        ProceduralSpriteUtils.SetPixelSafe(tex, MeteorSize, center - 2, center - 3, face);
        ProceduralSpriteUtils.SetPixelSafe(tex, MeteorSize, center - 1, center - 3, face);
        ProceduralSpriteUtils.SetPixelSafe(tex, MeteorSize, center, center - 3, face);
        ProceduralSpriteUtils.SetPixelSafe(tex, MeteorSize, center + 1, center - 3, face);
        ProceduralSpriteUtils.SetPixelSafe(tex, MeteorSize, center + 2, center - 2, face);

        ProceduralSpriteUtils.ApplyOutline(tex, MeteorSize, new Color(0f, 0f, 0f, 1f));
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, MeteorSize, MeteorSize), new Vector2(0.5f, 0.5f), 16f);
    }

    /// <summary>El agujero: un óvalo negro con el borde de escombros.
    ///
    /// Óvalo y no círculo porque el juego se ve desde arriba en perspectiva
    /// achatada — es la misma proporción que usan las sombras del piso (ver las
    /// de los goblins y el Centro), así que un círculo perfecto se leería como
    /// una pelota apoyada en el suelo en vez de como un hueco.</summary>
    private static Sprite BuildHole()
    {
        Color dark = new Color(0.04f, 0.04f, 0.07f);
        Color rubble = new Color(0.3f, 0.27f, 0.27f);

        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(HoleSize);

        int center = HoleSize / 2;
        float radiusX = 10f;
        float radiusY = 6.5f;

        for (int y = 0; y < HoleSize; y++)
        {
            for (int x = 0; x < HoleSize; x++)
            {
                float dx = (x - center + 0.5f) / radiusX;
                float dy = (y - center + 0.5f) / radiusY;
                float d = dx * dx + dy * dy;

                if (d > 1f) continue;

                // El anillo exterior son los escombros del borde; lo de adentro
                // es el vacío.
                ProceduralSpriteUtils.SetPixelSafe(tex, HoleSize, x, y, d > 0.72f ? rubble : dark);
            }
        }

        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, HoleSize, HoleSize), new Vector2(0.5f, 0.5f), 16f);
    }
}
