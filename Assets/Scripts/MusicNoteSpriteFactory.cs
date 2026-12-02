using UnityEngine;

/// <summary>
/// La nota musical del encantamiento de la Cobra (ver `MusicNote`).
///
/// Una corchea: cabeza ovalada, plica a la derecha y el corchete arriba. Es la
/// forma de nota que más se reconoce de un vistazo, y a 12 píxeles eso importa
/// más que el rigor — una redonda o una blanca a este tamaño son una mancha
/// redonda y podrían ser cualquier cosa.
/// </summary>
public static class MusicNoteSpriteFactory
{
    private const int Size = 12;

    private static readonly Color NoteColor = new Color(1f, 0.92f, 0.55f);
    private static readonly Color Outline = new Color(0.25f, 0.18f, 0.05f, 1f);

    private static Sprite note;

    public static Sprite Note => note != null ? note : (note = Build());

    private static Sprite Build()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        // La cabeza: un óvalo inclinado abajo a la izquierda.
        ProceduralSpriteUtils.DrawRect(tex, Size, 3, 2, 2, 1, NoteColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 1, 3, NoteColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 5, 1, NoteColor);

        // La plica, a la derecha de la cabeza y hacia arriba.
        for (int y = 3; y <= 9; y++)
        {
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, 5, y, NoteColor);
        }

        // El corchete: la banderita.
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 6, 9, NoteColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 7, 8, NoteColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 7, 7, NoteColor);
        ProceduralSpriteUtils.SetPixelSafe(tex, Size, 6, 6, NoteColor);

        ProceduralSpriteUtils.ApplyOutline(tex, Size, Outline);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 16f);
    }
}
