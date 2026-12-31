using UnityEngine;
using UnityEngine.UI;

/// <summary>Placas de píxel cortado para el menú y la tienda. El borde
/// conserva el tamaño de sus píxeles cuando el contenido se acomoda.</summary>
internal static class MedievalMenuArt
{
    private const int Size = 24;
    private const float PixelsPerUnit = 50f;
    private static readonly Vector4 Border = new Vector4(8f, 8f, 8f, 8f);

    internal static readonly Color Text = new Color32(245, 232, 211, 255);
    internal static readonly Color Muted = new Color32(199, 194, 209, 255);
    internal static readonly Color Gold = new Color32(250, 211, 131, 255);
    internal static readonly Color Neutral = new Color32(215, 210, 222, 255);
    internal static readonly Color Primary = new Color32(154, 216, 222, 255);
    internal static readonly Color Success = new Color32(158, 222, 167, 255);
    internal static readonly Color Danger = new Color32(244, 161, 151, 255);
    internal static readonly Color Magic = new Color32(211, 174, 245, 255);

    private static Sprite shopFrame, shopBanner, shopShelf, shopOffer, shopMastered, shopWell;
    private static Sprite satchel, jewel, journal, playRune, levelGem, socket, crown, ward;
    private static Sprite panel;
    private static Sprite header;
    private static Sprite button;
    private static Sprite slot;
    private static Sprite magicPanel;
    private static Sprite repairActive;
    private static Sprite magicHeader;
    private static Sprite speech;
    private static Sprite radioPanel;
    private static Sprite radioHeader;

    // La tienda y los libros comparten el metal envejecido y el esmalte de amatista.
    internal static Sprite ShopFrame => shopFrame ?? (shopFrame = Frame("TiendaAmatista",
        0x0C0717, 0x592B50, 0xD48B62, 0x342034, 0x815184, 0x21172F, 0xFFE4A6));
    internal static Sprite ShopBanner => shopBanner ?? (shopBanner = Frame("BrocadoRosa",
        0x160B20, 0x6A3455, 0xE29980, 0x492242, 0x995580, 0x552342, 0xFFE8AB));
    internal static Sprite ShopShelf => shopShelf ?? (shopShelf = Frame("Estante",
        0x110B1A, 0x382945, 0x775578, 0x221931, 0x4A3558, 0x2A203C, 0xBD8BA9));
    internal static Sprite ShopOffer => shopOffer ?? (shopOffer = Frame("MejoraDisponible",
        0x10091D, 0x783C5E, 0xF9BC73, 0x502848, 0x905278, 0x442442, 0xFFF1B1));
    internal static Sprite ShopMastered => shopMastered ?? (shopMastered = Frame("MejoraCompleta",
        0x0C1020, 0x25364F, 0x639FA8, 0x17233B, 0x37546C, 0x21243B, 0xB0F5F6));
    internal static Sprite ShopWell => shopWell ?? (shopWell = Frame("Engaste",
        0x0D0818, 0x281B33, 0x614367, 0x291936, 0x342244, 0x160F23, 0xAC7C8A));

    internal static Sprite Satchel => satchel ?? (satchel = AbilityHudArt.Render("BolsaReal", new[]
    {
        "......oooo......","...oooi99aooo...","...oaqpPPpqao...","....o9pxxp9o....",
        "..w..oia99o..x..",".wxwopZZZZpo.xw.","..xoaxzpppz9o...", "..opxzpPPppzo9o.",
        ".o9xzpPoaoPpzao.",".oapzPoia9oPz9o.",".o9zpPoax9oPp8o.",".o8PpPPo9oPPp7o.",
        ".o79PpPPPPPp97o.","..o8a999999a8o..","...oo877778oo...",".....oooooo....."
    }));

    internal static Sprite Jewel => jewel ?? (jewel = AbilityHudArt.Render("SelloDeMagia", new[]
    {
        ".......oo.......","......oiao......","..w..oaxz9o..x..",".xwx.oxwzZo.xwx.",
        "..x.oixxzZPo.x..","..oo9xxzzZP9oo..",".o9oazzZPPpao9o.","oia9o9zPPq9o9aio",
        "o89poo9pp9oopo8o",".o88opo99opo88o.","..ooPoqxxqopoo..","...oPo9aa9oPo...",
        "....o9o99o9o....",".....ooaaoo.....","......o99o......",".......oo......."
    }));

    internal static Sprite Journal => journal ?? (journal = AbilityHudArt.Render("LibroDelReto", new[]
    {
        ".......w........","...a..xwx...x...","..aaa..x...xwx..","...a........x...",
        ".oooooo..oooooo.","oiiiiiaooadiiido","oaiiiddooddiiiao","oaxeeddoodaaidao",
        "oaiidddoodddiiao","oaddeedoodaeedao","oadiiddoodeiddao","o999iadOOdai999o",
        "oppp99aooa99pZPo","oZZZpp9aa9ppZZPo",".ooooozxxzooooo.","......oooo......"
    }));

    internal static Sprite PlayRune => playRune ?? (playRune = AbilityHudArt.Render("RunaDeReanudar", new[]
    {
        "...oo...........","..oiao.....x....","..owiao...xwx...","..owia9o...x....",
        "..owiaa9oo......","..owiaaaa9oo....","..owiaa999a9oo..","..owia999999a9o.",
        "..oiia99999a98o.","..oia9999aa8oo..","..oa99aaa8oo....","..o99aa8oo......",
        "..o9a98o...x....","..oa98o...xwx...","..o98o.....x....","...oo..........."
    }));

    internal static Sprite LevelGem => levelGem ?? (levelGem = AbilityHudArt.Render("Nivel", new[]
    { "..oo..", ".oiao.", "oiyaao", "oaa99o", ".o98o.", "..oo.." }));
    internal static Sprite Socket => socket ?? (socket = AbilityHudArt.Render("EngasteVacio", new[]
    { "..LL..", ".LKKL.", "LKKKKL", "LKKKKL", ".LKKL.", "..LL.." }));
    internal static Sprite Crown => crown ?? (crown = AbilityHudArt.Render("Dominada", new[]
    { "....n....", "n..nwn..n", "cn.njn.nc", "cjnnbnnjc", "bcjjwjjcb", ".bcnnncb.", ".nnjjjnn.", ".cbbbbbc." }));
    internal static Sprite Ward => ward ?? (ward = AbilityHudArt.Render("Cerradura", new[]
    { "..ooooo..", ".o34443o.", ".o2ooo2o.", ".o2o.o2o.", "oLLLLLLLo", "oLqqqppLo", "oLppoppLo", "oLppoppLo", "oLPPPPPLo", ".ooooooo." }));

    internal static Sprite Panel => panel ?? (panel = Frame("MedievalPanel",
        0x0B0812, 0x382934, 0x99734E, 0x211723, 0x51414F, 0x211B2C, 0xE0AD69));

    internal static Sprite Header => header ?? (header = Frame("MedievalHeader",
        0x110A14, 0x502F28, 0xAF7D49, 0x322129, 0x654635, 0x392832, 0xF2BE75));

    internal static Sprite Button => button ?? (button = Frame("MedievalButton",
        0x0D0B12, 0x443944, 0x9D8C8B, 0x241C2B, 0x605363, 0x403343, 0xD6BD99));

    internal static Sprite Slot => slot ?? (slot = Frame("MedievalSlot",
        0x0C0A15, 0x342932, 0x6D5357, 0x15121E, 0x453B50, 0x2A2338, 0x9F7F74));

    internal static Sprite MagicPanel => magicPanel ?? (magicPanel = Frame("MedievalMagicPanel",
        0x090612, 0x372248, 0x9063B3, 0x241631, 0x4B3260, 0x1B1227, 0xCDADF0));

    internal static Sprite RepairActive => repairActive ?? (repairActive = Frame("RepairActive",
        0x170D20, 0x925430, 0xFFD05A, 0x663928, 0x80536F, 0x452154, 0xFFF6C2));

    internal static Sprite MagicHeader => magicHeader ?? (magicHeader = Frame("MedievalMagicHeader",
        0x10091B, 0x442857, 0x9D6BC9, 0x2C1A39, 0x684084, 0x3C2350, 0xDFB7FA));

    internal static Sprite RadioPanel => radioPanel ?? (radioPanel = Frame("WalkieTalkiePanel",
        0x100D1F, 0x514164, 0xAE9BCB, 0x342846, 0x705980, 0x302642, 0xEADAF9));

    internal static Sprite RadioHeader => radioHeader ?? (radioHeader = Frame("WalkieTalkieHeader",
        0x1C142A, 0x6A527D, 0xCBB5E3, 0x4E3A62, 0x9A7CB1, 0x5E4B78, 0xF2E7FC));

    internal static Sprite Speech => speech ?? (speech = BuildSpeechFrame());

    internal static void Style(Image image, Sprite sprite, Color color)
    {
        if (image == null) return;
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.preserveAspect = false;
        image.color = color;
    }

    private static Sprite Frame(string name, int outline, int rim, int metal,
        int bevelShadow, int bevelLight, int face, int stud)
    {
        Color32[] pixels = new Color32[Size * Size];
        Inset(pixels, 0, 4, Rgb(outline));
        Inset(pixels, 1, 3, Rgb(rim));
        Inset(pixels, 2, 2, Rgb(metal));
        Inset(pixels, 3, 1, Rgb(bevelShadow));
        Inset(pixels, 4, 1, Rgb(bevelLight));
        Inset(pixels, 5, 1, Rgb(face));

        // Los remaches y la primera luz del bisel quedan dentro de cada esquina.
        Color32 highlight = Rgb(stud);
        Plot(pixels, 4, 4, highlight);
        Plot(pixels, Size - 5, 4, highlight);
        Plot(pixels, 4, Size - 5, highlight);
        Plot(pixels, Size - 5, Size - 5, highlight);

        Color32 lower = Rgb(bevelShadow);
        for (int x = 6; x < Size - 6; x++) Plot(pixels, x, 4, lower);

        return CreateSprite(name, pixels, PixelsPerUnit);
    }

    // ====================== EL MARCO DEL GLOBO, APARTE DEL RESTO ======================
    //
    // Reporte: "esta exagerado el sprite y no concuerda con el estilo del
    // tamaño de pixel que usamos en el juego, es muy grande la ventana para
    // tan poquito dialogo".
    //
    // Eran dos cosas distintas y conviene separarlas, porque una de las dos
    // casi no era cierta:
    //
    // EL TAMAÑO DE PIXEL YA ESTABA CERCA. El marco se creaba a 40 de
    // `pixelsPerUnit`, y en un Canvas eso hace que cada texel mida
    // `referencePixelsPerUnit / ppu` = 100/40 = 2.5 puntos. El pixel del arte
    // del juego mide 2.81: la camara es ortografica de 8 (16 unidades de
    // alto), sobre 720 de pantalla dan 45 puntos por unidad, y el tileset se
    // importa a 16 pixeles por unidad — 45/16 = 2.81. O sea que estaba a un
    // 11% de distancia. Ahora cae exacto (ver `SpeechPixelsPerUnit`).
    //
    // LO QUE SI SOBRABA ERA EL MARCO. Era un anillo de SIETE texels sobre una
    // textura de 24, con nueve cortes de borde 8: a 2.5 puntos el texel, eso
    // son 20 puntos de marco en cada lado — 40 de ancho y 40 de alto que no
    // son texto. Para dos renglones cortos, el adorno medía más que el
    // mensaje.
    //
    // El anillo nuevo tiene CUATRO texels y conserva las mismas cuatro bandas
    // de color, una por texel: contorno oscuro, sombra, luz y sombra interna.
    // Con el texel al tamaño del juego son 11 puntos de marco por lado en vez
    // de 20.

    // ====================== ACA VIVIA LA PLACA DE LA MINIATURA DE LA RADIO ======================
    //
    // Un recuadro blanco con anillo morado, pedido en su momento como
    // "la interfaz sera blanca pero manteniendo siempre el estilo pixel
    // magico morado". Era la unica pieza clara del HUD.
    //
    // Y ese blanco fue justamente lo que se reporto despues: entre un HUD
    // de placas rusticas oscuras, la miniatura se leia como una ventana de
    // otro juego pegada arriba de este. Ahora usa la misma placa que el
    // resto (ver `AbilityHudArt.PlateStretched`).
    //
    // Se borra en vez de dejarlo sin dueño: un sprite que ya no dibuja
    // nada igual se genera en cuanto alguien toque su propiedad, y el
    // proximo que busque "el fondo de la radio" lo encontraria y volveria
    // a poner el blanco.

    /// <summary>Lado de la textura del globo y ancho de sus nueve cortes.</summary>
    private const int SpeechSize = 12;
    private static readonly Vector4 SpeechBorder = new Vector4(4f, 4f, 4f, 4f);

    /// <summary>Lo que hace que un texel de este marco mida lo mismo que un
    /// pixel del arte del juego: 100 (el `referencePixelsPerUnit` del Canvas)
    /// dividido por los 2.8125 puntos que mide ese pixel.
    ///
    /// La cuenta vale mientras el Canvas no escale — en el celular escala
    /// contra 1280x720, que es la misma proporción, así que también vale
    /// allá.</summary>
    private const float SpeechPixelsPerUnit = 35.56f;

    private static Sprite BuildSpeechFrame()
    {
        Color32[] pixels = new Color32[SpeechSize * SpeechSize];
        InsetIn(pixels, SpeechSize, 0, 1, Rgb(0x080611));
        InsetIn(pixels, SpeechSize, 1, 1, Rgb(0x4A3D50));
        InsetIn(pixels, SpeechSize, 2, 1, Rgb(0xC8BAC9));
        InsetIn(pixels, SpeechSize, 3, 1, Rgb(0x4A3656));
        InsetIn(pixels, SpeechSize, 4, SpeechSize / 2, Rgb(0x20172B));

        // Un solo pixel de brillo en cada esquina, adentro de la parte fija
        // del corte. El remache de dos por dos que había antes, a este
        // tamaño, era una mancha.
        Color32 shine = Rgb(0xFFF2DB);
        PlotIn(pixels, SpeechSize, 2, 2, shine);
        PlotIn(pixels, SpeechSize, SpeechSize - 3, 2, shine);
        PlotIn(pixels, SpeechSize, 2, SpeechSize - 3, shine);
        PlotIn(pixels, SpeechSize, SpeechSize - 3, SpeechSize - 3, shine);

        return CreateSized("MedievalSpeech", pixels, SpeechSize, SpeechBorder,
            SpeechPixelsPerUnit);
    }

    /// <summary>Un anillo de `thickness` texels a `inset` del borde, sobre una
    /// textura cuadrada de lado `side`. Es el `Inset` de siempre, con el lado
    /// como parámetro en vez de tomarlo de la constante compartida.</summary>
    private static void InsetIn(Color32[] pixels, int side, int inset,
        int thickness, Color32 color)
    {
        for (int ring = 0; ring < thickness; ring++)
        {
            int low = inset + ring;
            int high = side - 1 - low;
            if (low > high) break;

            for (int x = low; x <= high; x++)
            {
                PlotIn(pixels, side, x, low, color);
                PlotIn(pixels, side, x, high, color);
            }
            for (int y = low; y <= high; y++)
            {
                PlotIn(pixels, side, low, y, color);
                PlotIn(pixels, side, high, y, color);
            }
        }
    }

    private static void PlotIn(Color32[] pixels, int side, int x, int y, Color32 color)
    {
        if (x < 0 || y < 0 || x >= side || y >= side) return;
        pixels[y * side + x] = color;
    }

    private static Sprite CreateSized(string name, Color32[] pixels, int side,
        Vector4 border, float pixelsPerUnit)
    {
        Texture2D texture = new Texture2D(side, side, TextureFormat.RGBA32, false)
        {
            name = name,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, side, side),
            new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect, border);
        sprite.name = name;
        return sprite;
    }

    private static Sprite CreateSprite(string name, Color32[] pixels, float pixelsPerUnit)
    {
        Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            name = name,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, Size, Size),
            new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect, Border);
        sprite.name = name;
        return sprite;
    }

    private static void Inset(Color32[] pixels, int offset, int corner, Color32 color)
    {
        int end = Size - 1 - offset;
        for (int y = offset; y <= end; y++)
        {
            int dy = Mathf.Min(y - offset, end - y);
            for (int x = offset; x <= end; x++)
            {
                int dx = Mathf.Min(x - offset, end - x);
                if (dx + dy >= corner) Plot(pixels, x, y, color);
            }
        }
    }

    private static void Plot(Color32[] pixels, int x, int y, Color32 color)
    {
        pixels[y * Size + x] = color;
    }

    private static Color32 Rgb(int value)
    {
        return new Color32((byte)(value >> 16), (byte)(value >> 8), (byte)value, 255);
    }
}
