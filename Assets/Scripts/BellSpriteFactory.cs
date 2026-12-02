using UnityEngine;

/// <summary>
/// La campana de adelantar ronda, dibujada una sola vez.
///
/// ====================== POR QUE SALIO DE RoundManager ======================
///
/// El dibujo vivía adentro de `RoundManager.CreatePixelBellSprite`, privado,
/// y se destruía en su `OnDestroy`. Mientras el único que la usaba era el
/// botón, eso estaba bien.
///
/// Ahora también la usa el estallido (`BellBurst`): veintiséis campanitas que
/// nacen cuando se toca el botón y le sobreviven. Con el sprite colgando del
/// `RoundManager`, cambiar de ronda podía destruir la textura con las
/// campanitas todavía volando — y una `Image` con el sprite destruido se
/// dibuja como un cuadro blanco.
///
/// Acá es estático y compartido: se arma la primera vez que alguien lo pide y
/// no se destruye nunca. Son 16x16 píxeles; no hay nada que liberar.
/// </summary>
public static class BellSpriteFactory
{
    private const int Size = 16;

    private static Sprite icon;

    /// <summary>La silueta: corona, campana y badajo. En BLANCO a propósito —
    /// quien la use le pone el color con el tint de su `Image`, que es como
    /// el botón la quiere dorada y el estallido semitransparente sin dos
    /// texturas.</summary>
    public static Sprite Icon => icon != null ? icon : (icon = Build());

    private static Sprite Build()
    {
        Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[Size * Size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(0f, 0f, 0f, 0f);

        Color white = Color.white;

        // El cuerpo, que se va ensanchando hacia abajo.
        for (int y = 4; y <= 11; y++)
        {
            int halfWidth = y <= 5 ? 2 : (y <= 9 ? 4 : 5);
            for (int x = 8 - halfWidth; x <= 8 + halfWidth; x++)
                pixels[y * Size + x] = white;
        }

        // La boca.
        for (int x = 5; x <= 10; x++) pixels[12 * Size + x] = white;

        // El badajo y la corona.
        pixels[3 * Size + 7] = white;
        pixels[3 * Size + 8] = white;
        pixels[2 * Size + 8] = white;

        texture.SetPixels(pixels);
        texture.Apply(false, true);

        return Sprite.Create(texture, new Rect(0f, 0f, Size, Size),
            new Vector2(0.5f, 0.5f), 16f);
    }
}
