using UnityEngine;

/// <summary>Qué objetivo es cada fila de la lista del piso.</summary>
public enum ObjectiveIcon
{
    Book,
    MiniGame,
    Rift,
    Key,
}

/// <summary>
/// Los iconos miniatura de la lista de objetivos, y su versión apagada.
///
/// ====================== EL PEDIDO ======================
///
/// "En lugar de mostrar únicamente un contador (ej. 0/3), mostrar desde el
/// inicio 3 iconos miniatura que representen visualmente el objeto que el
/// jugador debe conseguir. Los iconos que todavía no se hayan conseguido
/// deben aparecer en escala de grises oscuros, con apariencia desaturada y
/// apagada. Cada vez que el jugador consiga uno, su icono debe cambiar a su
/// apariencia normal."
///
/// ====================== POR QUE NO SE REUSAN LOS SPRITES GRANDES ======================
///
/// La regla del proyecto es reusar, y acá no se puede: el librero, el
/// candado y la Grieta existen como sprites, pero son dibujos de 32 y 48
/// píxeles pensados para el mundo. Metidos en doce píxeles con filtro de
/// punto —que es el único filtro que este juego usa— no se achican: se
/// rompen. Un dibujo de doce píxeles se dibuja a doce píxeles.
///
/// Lo que sí se reusa es la TECNICA, que es la misma de
/// `ShopStatIconFactory`: la figura escrita como texto, una letra por color,
/// y una paleta al lado. Así se lee el dibujo leyendo el código.
///
/// ====================== LA VERSION APAGADA SE CALCULA ======================
///
/// Y no se dibuja aparte. Teñir la `Image` no alcanza: el tinte MULTIPLICA,
/// así que un icono rojo teñido de gris queda rojo oscuro, no gris —y lo
/// que se pidió es escala de grises—. Acá se saca la luminancia de cada
/// píxel y se la oscurece, que es la única forma de que los cuatro iconos
/// apagados se vean del mismo color apagado.
/// </summary>
public static class ObjectiveIconFactory
{
    private const int Side = 12;

    /// <summary>Cuánto queda del brillo original en la versión apagada.
    /// Suficiente para reconocer la silueta sobre el papel caqui, poco como
    /// para que nadie lo confunda con uno ya conseguido.</summary>
    private const float DimmedLight = 0.34f;

    private static readonly Color32 Clear = new Color32(0, 0, 0, 0);
    private static readonly Color32 Ink = new Color32(0x1A, 0x14, 0x12, 0xFF);

    // ====================== LOS DIBUJOS ======================
    //
    // Doce por doce, con un píxel de aire alrededor para que el icono no
    // toque al de al lado. Las letras: k = contorno, a = color propio,
    // b = su sombra, w = luz.

    private static readonly string[] BookArt =
    {
        "            ",
        "  kkkkkkkk  ",
        " kaaaaaaawk ",
        " kaaaaaaawk ",
        " kabbbbbawk ",
        " kaaaaaaawk ",
        " kabbbbbawk ",
        " kaaaaaaawk ",
        " kaaaaaaawk ",
        " kkkkkkkkkk ",
        "            ",
        "            ",
    };

    private static readonly string[] MiniGameArt =
    {
        "            ",
        "  kkkkkkkk  ",
        " kkaaaaaakk ",
        " kakwwwwkak ",
        " kakaaaakak ",
        " kkkaaaakkk ",
        "   kaaaak   ",
        "    kaak    ",
        "   kkaakk   ",
        "  kaaaaaak  ",
        "  kkkkkkkk  ",
        "            ",
    };

    private static readonly string[] RiftArt =
    {
        "            ",
        "     kk     ",
        "    kaak    ",
        "   kawwak   ",
        "  kawwwwak  ",
        "  kawwwwak  ",
        "  kawwwwak  ",
        "   kawwak   ",
        "    kaak    ",
        "     kk     ",
        "            ",
        "            ",
    };

    private static readonly string[] KeyArt =
    {
        "            ",
        "    kkkk    ",
        "   kawwak   ",
        "   kwkkwk   ",
        "   kawwak   ",
        "    kaak    ",
        "    kaak    ",
        "    kaaak   ",
        "    kaakk   ",
        "    kaaak   ",
        "    kkkkk   ",
        "            ",
    };

    private static Sprite book, miniGame, rift, key;
    private static Sprite bookOff, miniGameOff, riftOff, keyOff;

    /// <summary>El icono a color, como se ve ya conseguido.</summary>
    public static Sprite Lit(ObjectiveIcon kind)
    {
        switch (kind)
        {
            case ObjectiveIcon.Book:
                return book ?? (book = Build(BookArt, Rgb(0x9A, 0x43, 0x2C), Rgb(0xF2, 0xE3, 0xC0)));
            case ObjectiveIcon.MiniGame:
                return miniGame ?? (miniGame = Build(MiniGameArt, Rgb(0xE0, 0xB0, 0x3A), Rgb(0xFF, 0xF4, 0xD2)));
            case ObjectiveIcon.Rift:
                return rift ?? (rift = Build(RiftArt, Rgb(0x85, 0x47, 0xC6), Rgb(0xE2, 0xC9, 0xFF)));
            default:
                return key ?? (key = Build(KeyArt, Rgb(0xB9, 0xC3, 0xD0), Rgb(0xEF, 0xF4, 0xFA)));
        }
    }

    /// <summary>El mismo icono, apagado: lo que se ve antes de conseguirlo.</summary>
    public static Sprite Dimmed(ObjectiveIcon kind)
    {
        switch (kind)
        {
            case ObjectiveIcon.Book:
                return bookOff ?? (bookOff = Dim(Lit(kind)));
            case ObjectiveIcon.MiniGame:
                return miniGameOff ?? (miniGameOff = Dim(Lit(kind)));
            case ObjectiveIcon.Rift:
                return riftOff ?? (riftOff = Dim(Lit(kind)));
            default:
                return keyOff ?? (keyOff = Dim(Lit(kind)));
        }
    }

    private static Color32 Rgb(int r, int g, int b)
    {
        return new Color32((byte)r, (byte)g, (byte)b, 0xFF);
    }

    private static Sprite Build(string[] art, Color32 tone, Color32 light)
    {
        Color32 shade = Mix(tone, Ink, 0.35f);
        Color32[] pixels = new Color32[Side * Side];

        for (int y = 0; y < Side; y++)
        {
            // La fila 0 del dibujo es la de ARRIBA, y la fila 0 de una
            // textura es la de abajo: se lee al revés a propósito.
            string row = art[Side - 1 - y];

            for (int x = 0; x < Side; x++)
            {
                char c = x < row.Length ? row[x] : ' ';
                pixels[y * Side + x] =
                    c == 'k' ? Ink :
                    c == 'a' ? tone :
                    c == 'b' ? shade :
                    c == 'w' ? light : Clear;
            }
        }

        return Finish(pixels, "Objetivo");
    }

    /// <summary>La copia apagada: a gris por luminancia y después oscurecida.
    /// Los transparentes siguen transparentes.</summary>
    private static Sprite Dim(Sprite source)
    {
        Color32[] pixels = source.texture.GetPixels32();

        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 p = pixels[i];
            if (p.a == 0) continue;

            // Luminancia percibida, la misma cuenta que usa el contraste.
            byte gray = (byte)Mathf.RoundToInt(
                (0.2126f * p.r + 0.7152f * p.g + 0.0722f * p.b) * DimmedLight);

            pixels[i] = new Color32(gray, gray, gray, p.a);
        }

        return Finish(pixels, source.name + "Apagado");
    }

    private static Color32 Mix(Color32 a, Color32 b, float t)
    {
        return Color32.Lerp(a, b, t);
    }

    private static Sprite Finish(Color32[] pixels, string name)
    {
        Texture2D texture = new Texture2D(Side, Side, TextureFormat.RGBA32, false)
        {
            name = name,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, false);

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, Side, Side),
            new Vector2(0.5f, 0.5f), Side, 0, SpriteMeshType.FullRect);
        sprite.name = name;
        return sprite;
    }
}
