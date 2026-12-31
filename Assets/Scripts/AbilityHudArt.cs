using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Arte pixelado de las tiras de habilidades del HUD.</summary>
internal static class AbilityHudArt
{
    private static Sprite plate;
    private static Sprite charge;

    private static readonly Dictionary<SpecialAbilityType, Sprite> Icons =
        new Dictionary<SpecialAbilityType, Sprite>();

    internal static Sprite Plate => plate ?? (plate = Render("AbilityHudPlate", PlateArt));

    // ====================== EL ESTILO NUEVO DEL HUD, EN UN SOLO LADO ======================
    //
    // Pedido: "homologar el Timer y el boton de pantalla completa con el
    // estilo visual de los elementos ya actualizados: container de
    // habilidades con interruptores, HUD del dado, HUD de la coneja".
    //
    // Esos tres comparten esta placa y estos colores, pero los colores
    // estaban escritos adentro de `SwitchableAbilityButtons`, o sea adentro
    // de uno de los tres. Homologar desde afuera habria sido copiarlos — y
    // dos copias del mismo tono es como se desincronizan los estilos. Viven
    // aca, al lado de la placa que tiñen.

    /// <summary>La placa encendida: el dibujo tal cual, sin teñir.</summary>
    internal static readonly Color PlateOn = Color.white;

    /// <summary>Y apagada: el mismo dibujo, apenas azulado y mas oscuro.</summary>
    internal static readonly Color PlateOff = new Color(0.68f, 0.71f, 0.82f);

    /// <summary>El fondo de la tira que las agrupa.</summary>
    internal static readonly Color StripBackground = new Color(0.05f, 0.05f, 0.08f, 0.55f);

    /// <summary>Lo que va encima de la placa.</summary>
    internal static readonly Color PlateIcon = Color.white;

    /// <summary>El canal vacío de una barra dibujada SOBRE la placa, y lo que
    /// la llena.
    ///
    /// LOS DOS SALEN DE LA PALETA DE LA PLACA, no de un color nuevo: el canal
    /// es el mismo violeta oscuro del interior (`J`) y el relleno es el mismo
    /// latón del borde (`9`). Una barra pintada con tonos de afuera se lee
    /// como una etiqueta pegada encima; con los de la propia placa se lee como
    /// una ranura abierta en ella.
    ///
    /// Viven acá por el mismo motivo que los de arriba: al lado de la placa
    /// que tiñen, para que homologar algo nuevo sea leer un archivo y no
    /// copiar un valor.</summary>
    internal static readonly Color PlateTrack = new Color32(0x27, 0x22, 0x39, 255);

    internal static readonly Color PlateFill = new Color32(0xD6, 0xA0, 0x2C, 255);

    /// <summary>La misma placa, pero en nueve cortes para lo que no es
    /// cuadrado.
    ///
    /// EXISTE APARTE Y NO REEMPLAZA A `Plate` a proposito: los botones de
    /// habilidades la usan a su tamaño natural, donde cortarla o no da el
    /// mismo resultado, y no hay motivo para tocar lo que ya funciona. El
    /// Timer en cambio es un ovalo ancho: estirada entera, el borde dibujado
    /// se deformaria y dejaria de ser pixel art.</summary>
    internal static Sprite PlateStretched => plateStretched
        ?? (plateStretched = RenderSliced("AbilityHudPlateWide", PlateArt, 4f));

    private static Sprite plateStretched;
    /// <summary>Le pone a un recuadro la placa del HUD.
    ///
    /// Son cuatro lineas siempre iguales —la placa, en nueve cortes, sin
    /// deformar, con su tinte— y estaban copiadas en cada sitio que la usaba.
    /// Puestas aca, homologar una pantalla nueva es una llamada.
    ///
    /// El tinte normal es `PlateOn`, que es no teñir: la placa ya viene
    /// dibujada del color que tiene que ser.</summary>
    internal static void StylePlate(Image image, Color tint,
        float pointsPerTexel = 0f)
    {
        if (image == null) return;

        image.sprite = PlateStretched;
        image.type = Image.Type.Sliced;
        image.preserveAspect = false;
        image.color = tint;

        if (pointsPerTexel > 0f)
        {
            image.pixelsPerUnitMultiplier =
                CanvasReferencePixels / (PlateTexels * pointsPerTexel);
        }
    }

    /// <summary>Cuanto mide EN PUNTOS un pixel del arte del juego.
    ///
    /// ====================== DE DONDE SALE ======================
    ///
    /// La camara es ortografica de 8, asi que las 720 lineas de pantalla
    /// cubren 16 unidades: 45 puntos por unidad. El tileset esta a 16 pixeles
    /// por unidad, asi que cada pixel dibujado mide 45/16 = 2.8125 puntos.
    ///
    /// SIRVE PARA QUE UNA PLACA NO SE VEA DE OTRA REJILLA. Un `Image` en nueve
    /// cortes dibuja su borde a `texels / pixelsPerUnit * referencePixelsPerUnit`
    /// puntos: con la placa (24 de lado, 24 de ppu) eso da 4.17 puntos por
    /// texel, o sea un marco pintado en una cuadricula mas gruesa que el
    /// juego. Pasando esto como `pointsPerTexel`, el texel de la placa vuelve
    /// a medir lo mismo que un pixel del mapa.
    ///
    /// Esta escrito y no calculado porque los dos numeros de los que sale
    /// —la camara y el ppu del tileset— viven en la escena y en los sprites,
    /// no en el codigo. `Tools/sim_globos_motivacionales.py` los lee de ahi y
    /// verifica que este valor siga siendo el correcto.</summary>
    internal const float GamePixelPoints = 2.8125f;

    private const float CanvasReferencePixels = 100f;
    private const float PlateTexels = 24f;


    internal static Sprite Charge => charge ?? (charge = Render("AbilityHudCharge", ChargeArt));

    private static readonly Dictionary<string, Sprite> SystemIcons = new Dictionary<string, Sprite>();

    internal static Sprite SystemIcon(string name)
    {
        Sprite icon;
        if (SystemIcons.TryGetValue(name, out icon)) return icon;
        string[] art;
        switch (name)
        {
            case "Pause":
                art = new[] { "............", "...111.111..", "..1331.1331.", "..1341.1341.",
                    "..1341.1341.", "..1231.1231.", "..1341.1341.", "..1341.1341.",
                    "..1221.1221.", "...11...11..", "............", "............" };
                break;
            case "Speaker":
                art = new[] { "............", ".....oo.....", "....o4o..j..", "...o43o...b.",
                    ".oo433o.b.j.", ".o4232o.j.j.", ".o3232o.j.j.", ".oo322o.b.j.",
                    "...o32o...b.", "....o2o..j..", ".....oo.....", "............" };
                break;
            case "SpeakerMuted":
                art = new[] { "............", ".....oo.....", "....o3o.....", "...o32o.....",
                    ".oo322o.t.t.", ".o3221o..t..", ".o3221o.t.t.", ".oo221o.....",
                    "...o21o.....", "....o1o.....", ".....oo.....", "............" };
                break;
            case "Shop":
                art = new[] { "............", "....5555....", "...567765...", "...56..65...",
                    "..55555555..", "..56777765..", "..56799765..", "..56789765..",
                    "..56666665..", "..55555555..", "............", "............" };
                break;
            default:
                art = new[] { "....1..1....", ".....11.....", "..11111111..", ".1333333331.",
                    ".1344444321.", ".1342222321.", ".1342332321.", ".1322222321.",
                    ".1222222211.", "..11111111..", "...11..11...", "............" };
                break;
        }
        icon = Render("HudSystem_" + name, art);
        SystemIcons.Add(name, icon);
        return icon;
    }

    internal static Sprite Get(SpecialAbilityType type, int fallbackSize)
    {
        switch (type)
        {
            // La ruleta y el manual comparten la técnica del Centro con su equivalente del mago.
            case SpecialAbilityType.CentroDagaAutomatica: type = SpecialAbilityType.DagaAutomatica; break;
            case SpecialAbilityType.CentroVampiroGuardia: type = SpecialAbilityType.VampiroAcompanante; break;
            case SpecialAbilityType.CentroBarreraDeEspinas: type = SpecialAbilityType.AuraDeEspinas; break;
            case SpecialAbilityType.CentroGolpeCongelante: type = SpecialAbilityType.GolpeCongelante; break;
            case SpecialAbilityType.CentroContragolpeElectrico: type = SpecialAbilityType.TormentaElectrica; break;
            case SpecialAbilityType.CentroCampoDeRalentizacion: type = SpecialAbilityType.VentiscaHelada; break;
            case SpecialAbilityType.CentroYoYo: type = SpecialAbilityType.EnergiaEstatica; break;
            case SpecialAbilityType.Sombra: return YinYangSpriteFactory.Icon;
            case SpecialAbilityType.TrampasAlMorir: return ShopStatIconFactory.SpikeTrap;
        }

        if (!Glyphs.TryGetValue(type, out string[] glyph))
            return AbilityIconRegistry.Get(type, fallbackSize);

        if (!Icons.TryGetValue(type, out Sprite icon))
        {
            icon = Render("AbilityHud_" + type, glyph);
            Icons.Add(type, icon);
        }

        return icon;
    }

    /// <summary>Igual que `Render`, con bordes para los nueve cortes.</summary>
    private static Sprite RenderSliced(string name, string[] art, float border)
    {
        Sprite plain = Render(name, art);
        Texture2D texture = plain.texture;

        return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), texture.width, 0, SpriteMeshType.FullRect,
            new Vector4(border, border, border, border));
    }

    // El martillo usa el mismo dibujo para el botón y el cursor de 32 px.
    // Sólo la copia que necesita contorno para el ratón conserva los píxeles en CPU.
    internal static Sprite Render(string name, string[] art, int size = 0,
        Color? tint = null, bool readable = false, float pivotY = 0.5f, float pixelsPerUnit = 0f)
    {
        int width = size > 0 ? size : art[0].Length;
        int height = size > 0 ? size : art.Length;
        Color32[] pixels = new Color32[width * height];

        for (int y = 0; y < height; y++)
        {
            string row = art[size > 0 ? y * art.Length / height : y];
            int offset = (height - 1 - y) * width;
            for (int x = 0; x < width; x++)
            {
                char pixel = row[size > 0 ? x * row.Length / width : x];
                if (pixel == '.') continue;
                Color32 ink = Palette[pixel];
                pixels[offset + x] = tint.HasValue
                    ? (Color32)((Color)ink * tint.Value) : ink;
            }
        }

        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = name,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, !readable);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width, height),
            new Vector2(0.5f, pivotY), pixelsPerUnit > 0 ? pixelsPerUnit : width, 0, SpriteMeshType.FullRect);
        sprite.name = name;
        return sprite;
    }

    private static readonly Dictionary<char, Color32> Palette =
        new Dictionary<char, Color32>
        {
            { '1', new Color32(62, 68, 86, 255) },
            { '2', new Color32(108, 118, 140, 255) },
            { '3', new Color32(168, 178, 198, 255) },
            { '4', new Color32(228, 236, 248, 255) },
            { '5', new Color32(66, 42, 24, 255) },
            { '6', new Color32(116, 76, 40, 255) },
            { '7', new Color32(164, 116, 66, 255) },
            { '8', new Color32(142, 96, 18, 255) },
            { '9', new Color32(214, 160, 44, 255) },
            { 'B', new Color32(20, 70, 124, 255) },
            { 'C', new Color32(16, 72, 96, 255) },
            { 'F', new Color32(132, 48, 10, 255) },
            { 'G', new Color32(20, 86, 42, 255) },
            { 'I', new Color32(55, 52, 72, 255) },
            { 'J', new Color32(39, 34, 57, 255) },
            { 'K', new Color32(33, 28, 47, 255) },
            { 'L', new Color32(94, 80, 111, 255) },
            { 'N', new Color32(60, 49, 83, 255) },
            { 'O', new Color32(53, 43, 73, 255) },
            { 'P', new Color32(70, 36, 106, 255) },
            { 'R', new Color32(112, 32, 28, 255) },
            { 'Y', new Color32(170, 124, 14, 255) },
            { 'Z', new Color32(141, 42, 100, 255) },
            { 'a', new Color32(250, 214, 110, 255) },
            { 'b', new Color32(56, 150, 230, 255) },
            { 'c', new Color32(38, 166, 199, 255) },
            { 'd', new Color32(223, 203, 171, 255) },
            { 'e', new Color32(171, 154, 134, 255) },
            { 'f', new Color32(228, 110, 24, 255) },
            { 'g', new Color32(46, 164, 72, 255) },
            { 'h', new Color32(128, 226, 136, 255) },
            { 'i', new Color32(245, 232, 203, 255) },
            { 'j', new Color32(152, 216, 255, 255) },
            { 'k', new Color32(252, 188, 90, 255) },
            { 'n', new Color32(150, 232, 248, 255) },
            { 'o', new Color32(11, 6, 19, 255) },
            { 'p', new Color32(148, 72, 199, 255) },
            { 'q', new Color32(208, 154, 255, 255) },
            { 'r', new Color32(187, 53, 35, 255) },
            { 's', new Color32(33, 27, 64, 255) },
            { 't', new Color32(240, 108, 69, 255) },
            { 'v', new Color32(191, 232, 221, 255) },
            { 'w', new Color32(248, 240, 252, 255) },
            { 'x', new Color32(255, 176, 214, 255) },
            { 'y', new Color32(249, 206, 46, 255) },
            { 'z', new Color32(231, 65, 146, 255) },
        };

    private static readonly string[] PlateArt =
    {
        "..oooooooooooooooooooo..",
        ".o77772222222222227777o.",
        "o7IIIIIIIIIIIIIIIIIIII7o",
        "o7IJJJJJJJJJJJJJJJJJJs7o",
        "o7IJJJJJJJJJJJJJJJJJJs7o",
        "o7IJJJJJJJJJJJJJJJJJJs7o",
        "o2IJJJJJJJJJJJJJJJJJJs1o",
        "o2IJJJJJJJJJJJJJJJJJJs1o",
        "o2IJJJJJJJJJJJJJJJJJJs1o",
        "o2IJJJJJJJJJJJJJJJJJJs1o",
        "o2IJJJJJJJJJJJJJJJJJJs1o",
        "o2IJJJJJJJJJJJJJJJJJJs1o",
        "o2IKKKKKKKKKKKKKKKKKKs1o",
        "o2IKKKKKKKKKKKKKKKKKKs1o",
        "o2IKKKKKKKKKKKKKKKKKKs1o",
        "o2IKKKKKKKKKKKKKKKKKKs1o",
        "o2IKKKKKKKKKKKKKKKKKKs1o",
        "o2IKKKKKKKKKKKKKKKKKKs1o",
        "o5IKKKKKKKKKKKKKKKKKKs5o",
        "o5IKKKKKKKKKKKKKKKKKKs5o",
        "o5IKKKKKKKKKKKKKKKKKKs5o",
        "o5Isssssssssssssssssss5o",
        ".o55551111111111115555o.",
        "..oooooooooooooooooooo..",
    };

    private static readonly string[] ChargeArt =
    {
        "........................",
        "........................",
        "........................",
        "...LLLLLLLLLLLLLLLLLL...",
        "...LNNNNNNNNNNNNNNNNL...",
        "...LNNNNNNNNNNNNNNNNL...",
        "...LNNNNNNNNNNNNNNNNL...",
        "...LNNNNNNNNNNNNNNNNL...",
        "...LNNNNNNNNNNNNNNNNL...",
        "...LNNNNNNNNNNNNNNNNL...",
        "...LNNNNNNNNNNNNNNNNL...",
        "...LNNNNNNNNNNNNNNNNL...",
        "...LOOOOOOOOOOOOOOOOL...",
        "...LOOOOOOOOOOOOOOOOL...",
        "...LOOOOOOOOOOOOOOOOL...",
        "...LOOOOOOOOOOOOOOOOL...",
        "...LOOOOOOOOOOOOOOOOL...",
        "...LOOOOOOOOOOOOOOOOL...",
        "...LOOOOOOOOOOOOOOOOL...",
        "...LOOOOOOOOOOOOOOOOL...",
        "...LLLLLLLLLLLLLLLLLL...",
        "........................",
        "........................",
        "........................",
    };

    private static readonly Dictionary<SpecialAbilityType, string[]> Glyphs =
        new Dictionary<SpecialAbilityType, string[]>
        {
            {
                // ====================== LA DAGA DOBLE ======================
                //
                // La MISMA daga dos veces, y por eso el molde es uno solo
                // repetido: la de arriba en acero y laton, la de abajo en el
                // morado de la magia oscura, girada media vuelta. Lo que la
                // habilidad hace —tu golpe hacia un lado, el de tu sombra
                // hacia el otro— se lee sin texto.
                //
                // EL MORADO Y NO EL NEGRO, aunque sea una sombra: el interior
                // de la placa del HUD ya es casi negro (ver `Palette`, 'J'), y
                // una daga negra sobre eso desaparece. El morado es el color
                // con el que este juego dice "magia oscura" en todos lados —
                // las Grietas, el estallido del espejo, la tension del Lazo—
                // asi que dice lo mismo y ademas se ve.
                SpecialAbilityType.DagaDoble, new[]
                {
                    ".....o................",
                    "....o4o...............",
                    "....o34o..............",
                    "...o334o..............",
                    "...o334o..............",
                    "...o334o..............",
                    "...o334o..............",
                    "..o99994o.............",
                    "..o9aaa9o.......o.....",
                    "....o6o........oNo....",
                    "....o6o........oOo....",
                    "....o6o........oOo....",
                    "....o9o........oOo....",
                    ".....o.......oNqqqNo..",
                    ".............oNNNNqo..",
                    "..............oppqo...",
                    "..............oppqo...",
                    "..............oppqo...",
                    "..............oppqo...",
                    "...............opqo...",
                    "...............oqo....",
                    "................o.....",
                }
            },
            {
                SpecialAbilityType.DagaAutomatica, new[]
                {
                    "......................",
                    "......................",
                    "........oooo.......o..",
                    "......oo8888oo....o3o.",
                    ".....o88oaaaa8o..o41o.",
                    "....o8oaaooooo..o41o..",
                    "...o8aaoo.....oo411o..",
                    "..o8aoo......o14111o..",
                    "..o8ao......o14111o...",
                    "..o8ao.....o441111o...",
                    "..o8oo....o413111o....",
                    "..o8o8o.oo413111o.....",
                    "..o88a8o1413111o......",
                    "..o8aa91413111o.......",
                    "...o891413111o...o....",
                    "....o911311oo...oao...",
                    "....o16311o....o.o....",
                    "...o16391o....o9o.....",
                    "...o61119o.....o......",
                    "..o111ooo9o...........",
                    "..o9oo...o............",
                    "...o..................",
                }
            },
            {
                SpecialAbilityType.Boomerang, new[]
                {
                    "......................",
                    ".............ooo......",
                    "...........ooPPPooo...",
                    ".........ooPPpppPPPo..",
                    "........oPPpppqqqqpPo.",
                    ".......oPPppqqpppppPo.",
                    "......oPPppqppPPPPPPPo",
                    "......oPPpqppPPPoooPPo",
                    ".....oPPppqpPPoo...oo.",
                    "....oPPppqpPPo........",
                    "....oPPpqpPPo.........",
                    "...oPPppqpPPo...o.....",
                    "...oPPpqpPPo...oqo....",
                    "...oPppqpPPo..oqwqo...",
                    "..oPPpqppPo....oqo....",
                    "..oPppqpPPo.....o.....",
                    "..oPpappPPo...........",
                    "...oPpapPPo...........",
                    "...oPpaaao............",
                    "....oPPPPo............",
                    ".....oooo.............",
                    "......................",
                }
            },
            {
                SpecialAbilityType.LluviaDeMeteoros, new[]
                {
                    "......................",
                    ".....o.......o........",
                    "....ofo.....oko.......",
                    "....ofo.....oko....o..",
                    ".....ofo....oko...ofo.",
                    ".....ofo....oko...ofo.",
                    ".....ofo....oko..ofo..",
                    ".....ofo....oko..ofo..",
                    "....oRRoo..oRRoo.ofo..",
                    "...oRkrrrooRkrrroofo..",
                    "...okrrrrRokrrrrRofo..",
                    "..oRrtrrrRRrtrrrRofo..",
                    "..oRrrttRoRrrttRooo...",
                    "...oRRrrRooRRrrRRRoo..",
                    "....oRRRo..oRRRRkrrro.",
                    ".....ooo....oookrrrrRo",
                    "....o......o.oRrtrrrRo",
                    "...oko....ofooRrrttRo.",
                    "....o......o..oRRrrRo.",
                    "...............oRRRo..",
                    "................ooo...",
                    "......................",
                }
            },
            {
                SpecialAbilityType.MeteorosDirigidos, new[]
                {
                    "......................",
                    "......................",
                    "..ooo.................",
                    ".oFFFoooo.............",
                    "..oFffFFFo............",
                    "...oFffffFoo..........",
                    "....oFfkfffFo.........",
                    ".....oFfkkfffoo.......",
                    "......oFffkkfffoo.....",
                    ".....o.oFfffkkfffoo...",
                    "....oto.oFffffkRRfFo..",
                    ".....o...oFfffRkrrrFo.",
                    "..........oFFRkrrrrRo.",
                    "...........oFkrrrrrrFo",
                    "...........oRrrtrrrrRo",
                    "...........oRRrrttrRo.",
                    "............oRRRrrRkko",
                    "............okRRRRRoko",
                    "............okRRRRooko",
                    "............okkkoo..o.",
                    ".............ooo......",
                    "......................",
                }
            },
            {
                SpecialAbilityType.HachaVoladora, new[]
                {
                    "......................",
                    "...............ooo....",
                    "............ooo111oo..",
                    "...........o11134411o.",
                    "..........o1133333441o",
                    ".........o11333333341o",
                    "........o111113333341o",
                    ".........o91111133341o",
                    "..........o9o11133411o",
                    ".....oo....o97133341o.",
                    "....o33o..o57113341o..",
                    "...o3oo..o576111111o..",
                    "..o3o....o56oooo11o...",
                    ".o3o....o576o...oo....",
                    "..o....o576o..........",
                    "...o..o576o...........",
                    "..o2o.o56o............",
                    "...o.o576o............",
                    "....o576o.............",
                    ".....o6o..............",
                    "......o...............",
                    "......................",
                }
            },
            {
                SpecialAbilityType.DagasArrojadizas, new[]
                {
                    "......................",
                    "......................",
                    "......................",
                    "..............o.......",
                    ".............o3o......",
                    "............on1o......",
                    "..........oon1o.....o.",
                    "......o..o1n11o....o3o",
                    ".....ocoonn111o...o41o",
                    "....ocoon1311o..oo41o.",
                    "...oco1n13111o.o1411o.",
                    "..oco1n13111o.o44111o.",
                    "...oc113111ooo41311oo.",
                    "...o163111oo1413111ono",
                    "..o163c1ooo1413111o.o.",
                    "..o6111coo9113111o....",
                    ".o111oooco163111o.....",
                    ".ocoo...o16391co......",
                    "..o.....o6111co.......",
                    ".......o111oco9o......",
                    ".......o9oo.o.o.......",
                    "........o.............",
                }
            },
            {
                SpecialAbilityType.DisparoTriple, new[]
                {
                    "......................",
                    "......................",
                    "...........o..........",
                    "..........oho.........",
                    "..........ovo.........",
                    ".....o...ohvho...o....",
                    "....oho..ovhho..oho...",
                    "....ovo.ohvhhho.ovo...",
                    "...ohvhooho7hhoohvho..",
                    "...ovhho.oo76o.ovhho..",
                    "..ohvhhho.o76oohvhhho.",
                    "..oho7hho.o76ooho7hho.",
                    "...oo76o..o76o.oo76o..",
                    "....o76o.oGGGGo.o76o..",
                    "....o76o..og6o..o76o..",
                    "....o76o..o7o...o76o..",
                    "...oGGGGo..o...oGGGGo.",
                    "....og6o........og6o..",
                    "....o7o.........o7o...",
                    ".....o...........o....",
                    "......................",
                    "......................",
                }
            },
            {
                SpecialAbilityType.CrossbowAutomatico, new[]
                {
                    "......................",
                    "......................",
                    "......ooooo...........",
                    "....oo11111oo..oooo...",
                    "...o133333311oo5aaao..",
                    "..oe3oooooo3311559o...",
                    "...oeo.....oo33119o...",
                    "....oeo.....o55391o...",
                    ".....oeo....o579o31o..",
                    "......oeo..o5579oo3o..",
                    ".......oeo.o5795oo31o.",
                    "........oeo5595o..o3o.",
                    ".........oe5795o..o3o.",
                    ".........o5e95o..o31o.",
                    ".........o57a5o..o31o.",
                    "........o5575eeooo3o..",
                    ".....o..o5755ooee31o..",
                    "....o7oo5575o..ooeo...",
                    ".....o.o5755o....o....",
                    ".......o555o..........",
                    ".......o55o...........",
                    "........oo............",
                }
            },
            {
                SpecialAbilityType.VentiscaHelada, new[]
                {
                    "......................",
                    "...........oo.........",
                    "..........ocjo........",
                    "........o.ocjoo.......",
                    ".......onoocjono......",
                    "....oo..onocjno...oo..",
                    "...ocjoo.oncno..oojjo.",
                    "....ocjjo.oBo.oojjoo..",
                    "...o.oocjoBjBojjoo....",
                    "..oco..ooBjbbBoo...o..",
                    ".ocwco.oBjbjbbBo..obo.",
                    "..oco...oBBbbBo..obwbo",
                    "...o...ocjBBBojoo.obo.",
                    ".....oojjooBo.ojjooo..",
                    "....ocjoo.ono..ocjjo..",
                    "...ocjo..oncno..oocjo.",
                    "....oo..onocjno...oo..",
                    ".......onoocjono......",
                    "........o.ocjoo.......",
                    "..........ocjo........",
                    "...........oo.........",
                    "......................",
                }
            },
            {
                SpecialAbilityType.Dash, new[]
                {
                    "......................",
                    "......................",
                    "......................",
                    "........ooo...........",
                    ".......oCCCooo..o.....",
                    ".......oCccccCooco....",
                    "..ooooooCnnnnCocwco...",
                    ".ojjjjjoCcccncCoco....",
                    "..ooojooCcccncCoo.....",
                    "...ojjjjocccncCo......",
                    "....oooooccncCo.......",
                    "........occncCoo......",
                    "..ooooooCcccnncCooooo.",
                    ".obbbbbCCcccccnncCCCCo",
                    "..oooboCCcccccccnnnnCo",
                    "...obbbbCCCccccccccCCo",
                    "....ooooooCCCccccccCCo",
                    "..........oooCCccCCCo.",
                    ".............ooCCCoo..",
                    "...............ooo....",
                    "......................",
                    "......................",
                }
            },
            {
                SpecialAbilityType.HuesoRebotante, new[]
                {
                    "......................",
                    "......................",
                    ".......oooooo.........",
                    "......oppppppoo.......",
                    ".....opooooooppoo.....",
                    "....opo.....odoppo....",
                    "...opo.....odddoopo...",
                    "....o.....oddiddoopo..",
                    "..........oddedo.opo..",
                    ".........odeeeeeooopo.",
                    ".....o.oodeooeoooqopqo",
                    "....ododdeo..o..oqoqo.",
                    "...odddeeo.......oqqo.",
                    "..oddiddo........oqo..",
                    "...odedo......o...o...",
                    "..oeeeeeo....oao......",
                    "...ooeoo....oawao.....",
                    ".....o.......oao......",
                    "....odo.......o.......",
                    ".....o................",
                    "......................",
                    "......................",
                }
            },
            {
                SpecialAbilityType.RafagaDeHuesos, new[]
                {
                    "......................",
                    "......................",
                    ".......o..............",
                    "......odo.....o..o....",
                    ".....odddo...odoo9o...",
                    "....oddiddo.oddd9w9o..",
                    ".....odedo.oddidd9o...",
                    "....oeeeeeo.odedoo....",
                    "...o9ooeoedoeeeeeo....",
                    "..o9w9oo.oedeoeoo.....",
                    "...o9o..odddo.o.......",
                    "....o..odeeddo.o......",
                    "....o.odeoodedodo.....",
                    "...ododeo.odoedddo....",
                    "..odddeo..ododdiddo...",
                    ".oddiddo..odoodedoo...",
                    "..odedo...odoeeeeeao..",
                    ".oeeeeeo..odoooeooo...",
                    "..ooeoo..odio..o......",
                    "....o.....odo.........",
                    "...........o..........",
                    "......................",
                }
            },
            {
                SpecialAbilityType.TormentaElectrica, new[]
                {
                    "......................",
                    "......................",
                    ".........ooooo........",
                    "........oPPPPPo.......",
                    ".....ooooPqqqqPooo....",
                    "....oPPPPqPPPPqPPPo...",
                    "...oPqqqqPPPPPPqqqPo..",
                    "..oPqPPPPPPPPPPPPPPPo.",
                    "...oPPPPPPPyyyyyPPPo..",
                    "...oPPPPPPyywyyPPPPo..",
                    "....oPPPPPywyyPPPPo...",
                    ".....ooooyywyyoooopo..",
                    "....oco.oywwwyyyopo...",
                    "...oco.oyyywyyyoopo...",
                    "..occco.ooywyyoopppo..",
                    "...ooco..owyyo..oopo..",
                    "...oco..oyyyo...opo...",
                    "...oco..oyyo....opo...",
                    "....o...oyo..o...o....",
                    ".........o..oqo.......",
                    ".............o........",
                    "......................",
                }
            },
            {
                SpecialAbilityType.AuraDeEspinas, new[]
                {
                    "......................",
                    "...........o..........",
                    "....o.....oho.........",
                    "...oho..oooho......o..",
                    "...ohhooGGGhhooo..oho.",
                    "....ohGGogghhGGGooho..",
                    "....ohhggooohgggGhho..",
                    "....oGhoo..ooooohho...",
                    "....oGgho.oGo..ogho...",
                    "...oGgoo.oGvGo..ogGo..",
                    "...oGo..oGvggGo.ogGo..",
                    "..ooGo.oGvgvggGoogGoo.",
                    ".ohhhgo.oGGggGo.ohhhho",
                    "..oohho..oGGGo..oghho.",
                    "....oGgo..oGo..ogGoo..",
                    "....oGggoo.o.oogGo....",
                    ".....oGhggoooghoGo....",
                    ".....ohhhGgggoGho.....",
                    ".....ohhooGGGGoho.....",
                    "....ohoo..oooo.oho....",
                    ".....o..........o.....",
                    "......................",
                }
            },
            {
                SpecialAbilityType.OrbeOrbital, new[]
                {
                    "......................",
                    "......................",
                    "......................",
                    ".................o....",
                    "................oBo...",
                    "..........o.ooooBjBo..",
                    "........ooCoCCCBjjbBo.",
                    "......ooCCnCnnnnBbBCo.",
                    "....ooCCCnccCooooBonno",
                    "...oCCoCnccccCo..o.oCo",
                    "..oConCnccccccCo..oCo.",
                    "..oCnCncccnccccCoocCo.",
                    ".oCnooCCCccccCCoccCo..",
                    ".oCo..oCCCCCCCocCCo...",
                    ".oCo...oCCCCCccCoo....",
                    ".oCcoooooCCccCCo......",
                    "..oCwccccccCCoo.......",
                    "...oCCCCCCCoo.........",
                    "....ooooooo...........",
                    "......................",
                    "......................",
                    "......................",
                }
            },
            {
                SpecialAbilityType.GolpeCongelante, new[]
                {
                    "......................",
                    "......................",
                    "......................",
                    ".....o................",
                    "....ojo....ooo........",
                    "...ojwjo..oCCCooo.....",
                    "....ojo...oCCCCCCo....",
                    ".....o.o.oCCbCCCCCo...",
                    "......oCooCbjbCbbCCo..",
                    ".....oCCCCCbjjbjjbCo..",
                    ".....oCCCCbjbbjbbbCo..",
                    "....oCCbbbbCbbbbbCCo..",
                    "....oCCbjjCnCbbbCCo...",
                    "....oCCjbCnccCbCooo...",
                    "...oCCjbCncnccCCooco..",
                    "...oCCbbbjCccCCoocwco.",
                    "...oCCCbjbCCCbCo.oco..",
                    "....oCCjbbbCbCCo..o...",
                    ".....ooCCbbCCoo.......",
                    ".......ooCCoo.........",
                    ".........oo...........",
                    "......................",
                }
            },
            {
                SpecialAbilityType.Desvio, new[]
                {
                    "......................",
                    "......................",
                    "..........ooo......oo.",
                    "........oo111ooo.oonno",
                    ".......o11122111onnnno",
                    "......o112244221oonno.",
                    "......o124422221ojnno.",
                    ".....o1124222222joono.",
                    ".....o1242222cjj1o.o..",
                    ".....o1cc222cwc21o....",
                    "...oocc222222c211o....",
                    "..occo1222222221o.....",
                    "...ooo1222222221o.....",
                    ".....o1222222211o.....",
                    ".....o112222211o......",
                    "......o1222221o.......",
                    "......o112221o........",
                    ".......o1111o.........",
                    "........oooo..........",
                    "......................",
                    "......................",
                    "......................",
                }
            },
            {
                SpecialAbilityType.Cetro, new[]
                {
                    "......................",
                    "...............ooo....",
                    ".............ooPPPoo..",
                    "............oPPPPPPPo.",
                    ".......o...oPPPqPPPPPo",
                    "......opo..oPPqppPPPPo",
                    ".....opwpooPPqppppPPPo",
                    "......opo.oPqppqpppP9o",
                    ".......o..oPPPpppPP9Po",
                    "..........oPPPPPPPP9o.",
                    "..........oP9PPP999Po.",
                    "..........o5a999PPPo..",
                    ".........o59oaPPPPPo..",
                    "........o59o.oaPPoo...",
                    "........o97o..ooo.....",
                    ".......o97o...........",
                    "......o97o............",
                    ".....o97o.............",
                    "....o97o..............",
                    "...o57o...............",
                    "....oo................",
                    "......................",
                }
            },
            {
                SpecialAbilityType.VaritaDeCuracion, new[]
                {
                    "......................",
                    "......................",
                    "......................",
                    "............ooo..ooo..",
                    "...........oZZZooZZZo.",
                    "..........oZzzZZZzzzZo",
                    ".....o...oZzxxzZzzzzZo",
                    "....oxo..oZzxzxzzzzzZo",
                    "...oxwxo.oZZzzzzzzzzZo",
                    "....oxo...oZzzzzzzzZo.",
                    ".....o....oZZzzzzzZZo.",
                    "...........oZZzzzZZo..",
                    "..........oa9ZZzZZo...",
                    ".........oa9ooZZZozo..",
                    "........oa9o..oZozwzo.",
                    ".......oa9o....o.ozo..",
                    "......oa9o........o...",
                    ".....oa9o.............",
                    "....o59o..............",
                    "...o59o...............",
                    "....oo................",
                    "......................",
                }
            },
            {
                SpecialAbilityType.Latigo, new[]
                {
                    "......................",
                    "......................",
                    "......................",
                    "...............o......",
                    "........ooooooo7o.....",
                    ".......o5555555oo.....",
                    "......o5777777755o....",
                    ".....o57ooooooo775o...",
                    "....o57o.oa55o.oo7o...",
                    "....o57oo55o75o.o75o..",
                    "....o57o.ooo75o..o7o..",
                    "....o5o7oo775o...o75o.",
                    ".....o5577555o...o75o.",
                    "......oo55ooo....o75o.",
                    "....oo77oooo....o75o..",
                    "...o87567777oooo775o..",
                    "..o8a86o5555777755o...",
                    ".o8aa98ooooo5555oo....",
                    "..o898o.....oooo......",
                    "..o68o................",
                    "...oo.................",
                    "......................",
                }
            },
            {
                SpecialAbilityType.Escudo, new[]
                {
                    "......................",
                    "...........o..........",
                    "..........o1oo........",
                    ".......ooo1a11oo......",
                    "....ooo111a3aa11ooo...",
                    "...o111aaa3322aa111o..",
                    "...o1aa333332222aa1o..",
                    "...o1a3333382222221o..",
                    "...o1a33338a8222221o..",
                    "...o1a3338a99822221o..",
                    "...o12338a9a9982221o..",
                    "...o123338899822221o..",
                    "...o123333888222221o..",
                    "...o11243338222321o...",
                    "....o1233333222221o...",
                    "....o112333322221o....",
                    ".....o11223322211o....",
                    "......o111232211o.....",
                    ".......o1112111o......",
                    "........oo111oo.......",
                    "..........o1o.........",
                    "...........o..........",
                }
            },
            {
                SpecialAbilityType.EnergiaEstatica, new[]
                {
                    "......................",
                    "......................",
                    ".....o................",
                    "....oBo...............",
                    "...oBjBo.o............",
                    "..oBjbbBojo...........",
                    ".oBjbjbbBo...o........",
                    "..oBBbcBo...onoo......",
                    "...oBBcooo..onnco.....",
                    "....oBonnnoonBBBco....",
                    "....oBoccononoooco....",
                    ".....oBcoBonBo..oco...",
                    ".....oBBBoBBo...oco...",
                    ".....oBoo.oBo..oCcCo..",
                    "......o....o..oCnccCo.",
                    ".............oCncnccCo",
                    ".............ocCCccCo.",
                    "..............ooCCCo..",
                    "................oCo...",
                    ".................o....",
                    "......................",
                    "......................",
                }
            },
            {
                SpecialAbilityType.ImanDeLoot, new[]
                {
                    "......................",
                    "......................",
                    "......................",
                    "...ooooo....ooooo.....",
                    "..oRRRRRo..oRRRRRo....",
                    "..oR444Ro..o4444Ro....",
                    "..o33333o..o33333o....",
                    "..oRrrrRo..oRRrrRo....",
                    "..oRrrrRo..oRRrrRo....",
                    "..oRtrrRo..oRRrrRo.o..",
                    "..oRtrrRo..oRRrrRoo9o.",
                    "..oRtrrRRoooRRrrRo.o..",
                    "..oRtrrrRRRRRrrroo....",
                    "..oRrtrrRRRRRrrRo9oo..",
                    "...oRrttrrrrrrR8a998o.",
                    "....oRrrttrrrrR99999o.",
                    ".....oRRrrrrrR8899a88o",
                    "......oooRRRooo88988o.",
                    ".........ooo..o88888o.",
                    "...............oo8oo..",
                    ".................o....",
                    "......................",
                }
            },
            {
                SpecialAbilityType.RenacerAutomatico, new[]
                {
                    "......................",
                    "...........o..........",
                    "..........o9o.........",
                    ".........o9w9oo.......",
                    ".......oo889888oo.....",
                    "......o88oaaaaaa8o....",
                    ".....o8oaaooooooa8o...",
                    "....o8aaoo......oa8o..",
                    "...o8aPo.......oPoao..",
                    "...o8PPPo.....oPPPo8o.",
                    "...o8P2PPoooooPP2Po8o.",
                    "...oaP222PPPPP222Po8o.",
                    "...oaP22222222222Po8o.",
                    "...o8P2aaa222aaa2Po8o.",
                    "....oP22222222222Poo..",
                    "....oP22222x22222Po...",
                    ".....oP222323222Po....",
                    ".....oPP2222222PPo....",
                    "......oPPPPPPPPPo.....",
                    ".......ooooooooo......",
                    "......................",
                    "......................",
                }
            },
            {
                SpecialAbilityType.DadosDeLaSuerte, new[]
                {
                    "......................",
                    "......................",
                    "...o......ooo.........",
                    "..oao...oo888oo.......",
                    "...o..oo88iii88oo.....",
                    "....oo8iiiaaaiii8oo...",
                    "...o8iiaaaa5aaaaii8o..",
                    "...o8aaaaaaaa5aaaa8o..",
                    "...o899aaaaaaaaaYY8o..",
                    "...o89999aaaaYYYYY8o..",
                    "...o8955999aYYYYYY8o..",
                    "...o8955999aYYY5YY8o..",
                    "...o8999999aY5YYYY8o..",
                    "...o8999999aYYYYYY8o..",
                    "...o8999559aYYY5YY8o..",
                    "...o8899559aY5YYY88o..",
                    "....o888999aYYY888oo..",
                    ".....oo8889aYY88oooao.",
                    ".......oo88a88oo...o..",
                    ".........oo8oo........",
                    "...........o..........",
                    "......................",
                }
            },
            {
                SpecialAbilityType.FlechasTridente, new[]
                {
                    "..........o...........",
                    ".........oao..........",
                    ".........owo..........",
                    "........oiyao.........",
                    "...o....oa99o....o....",
                    "..ono..oay9Y8o..ono...",
                    "..o4o..ooa8oo...o4o...",
                    ".o4jco..oa8o...o4jco..",
                    ".ooBoo..oa8o...ooBoo..",
                    "..oco...oa8o....oco...",
                    "..oboo..oa8o...oobo...",
                    "...oncoooy8oooonco....",
                    "....ojcca99acccjo.....",
                    ".....ooo8nB8oooo......",
                    "........o9Yo..........",
                    ".........o6o.....o....",
                    ".........o7o....ono...",
                    ".........o6o.....o....",
                    ".........o9o..........",
                    "........oaj8o.........",
                    ".........ooo..........",
                    "......................",
                }
            },
            {
                SpecialAbilityType.CentroEsquiva, new[]
                {
                    "......................",
                    "................o.....",
                    "...............ojo....",
                    ".............ooono....",
                    ".....ooooooooo4joo....",
                    "....onjcccoo4jcco.....",
                    ".....ooooo4nnnccBo....",
                    "...ooooooo4jhghjco....",
                    "..ojcccoojnhgggjco....",
                    "...ooo.ojbhgGbccBo....",
                    "......oojcggBbcco.....",
                    ".oooooojbBCgbbco.o....",
                    ".onjcboocbbBBoo.ono...",
                    "..oooooobBBoo....o....",
                    "......ojcoo..oooo.....",
                    "...ooojoooooocjno.....",
                    "..ojcbo..ooooooo......",
                    "...ooo................",
                    ".......oooo...........",
                    "......ojjco...........",
                    ".......ooo............",
                    "......................",
                }
            },
            {
                SpecialAbilityType.CentroEclipseLunar, new[]
                {
                    "......................",
                    "..........o...........",
                    ".........oao..........",
                    ".......ooryroo........",
                    ".....ooywwwayyoo......",
                    "....oaqoossoowaao.....",
                    "...oaqosJJJssooqao....",
                    "...oqosJJJIJJsoowo....",
                    "..oqpsJJJJJJJJsoqpo...",
                    "..owpsJIJJJJJJsoapo...",
                    ".oyaysJJJJJJJJsoayyo..",
                    "..oqpsJJJJJJJJsoqpo...",
                    "..opqosJJJJIJsoopPo...",
                    "...opqosJJJssooppo....",
                    "...oPpqoosssooqpPo....",
                    "....oPpqwwwwwqpPo.....",
                    ".....ooppqqqppoo......",
                    ".......oooaooo...o....",
                    ".........owo....oqo...",
                    "..........o......o....",
                    "......................",
                    "......................",
                }
            },
            {
                SpecialAbilityType.CentroEcoLunar, new[]
                {
                    "......................",
                    "........o.............",
                    "......oo4o.....oo.....",
                    "....oo4joo....oj4o....",
                    "...oj4jBo..oo..ojjo...",
                    "...o4jCo..ono...oco...",
                    "..oj4cBo...oo.o.opo...",
                    "..o4jcBo.....ojo.opo..",
                    "..o4jjco..o..opo.opo..",
                    "..ojbnco.owo.oqo.oqo..",
                    "..ojnbco..o..opo.opo..",
                    "..ojbbcco....ojo.opo..",
                    "..ocjnbcoo....o..opo..",
                    "...ocjnjcbbo..o.oqo...",
                    "...oBbbjjnncoo.ojjo...",
                    "....oBcbbbbbbo.ooo....",
                    ".....ooBBBBoo.........",
                    ".......oooo....o......",
                    "..............ono.....",
                    "...............o......",
                    "......................",
                    "......................",
                }
            },
            {
                SpecialAbilityType.VampiroAcompanante, new[]
                {
                    "......................",
                    "......................",
                    "........oooooo........",
                    "....o..onjjjjbo.......",
                    "...onoow4nbbbjco......",
                    "....oowjoohhooco..o...",
                    ".....ojohhvhggCo.ono..",
                    ".....obhhgggggGo..o...",
                    ".....ocgooggoggCo.....",
                    "....oobgvohhovgCoo....",
                    "...o4oCBGggggGCBo3o...",
                    "..o432oBBBBBBCoo332o..",
                    ".o44j322oooooo322211o.",
                    "o3322112233332211122oo",
                    "o12ao1jjo1221ojjo1ao1o",
                    ".oo8ooBBo1111oBBoo8oo.",
                    "...ooo11ooppoo11ooo...",
                    "......oooopqoooo......",
                    "........oqwpo.........",
                    ".......onoqooo........",
                    "........o.o...........",
                    "......................",
                }
            },
            {
                SpecialAbilityType.Cobra, new[]
                {
                    "........oooooo........",
                    ".......ohhhhggoo......",
                    ".....oohvhhggggGo.....",
                    "....oahhhgggggggGoo...",
                    "...o9hggGoooooGggh9o..",
                    "...oaggohhhggGoggkao..",
                    "...o9GohvhggggGoGg9o..",
                    "...oGgoorraarrooGgGo..",
                    "....oGgoaoGGaooGgGo...",
                    ".....oGgoiRRiogGGo....",
                    "......ooGoRroGGoo.....",
                    "........ooaoGGo.......",
                    ".....oo..orogGo.......",
                    "...oohhoororgGo.ooo...",
                    "..ohvhgGok9ggGoohhgo..",
                    ".ohgGooooy9ggGohggGo..",
                    ".ogGGoohgkka9ghgGGo...",
                    "..oohhvhggggggGGoo....",
                    "...ogggGGGGGGGgoo.....",
                    "....ooooooooooo.......",
                    "......................",
                    "......................",
                }
            },
            {
                SpecialAbilityType.NinjaDelSol, new[]
                {
                    "............oo........",
                    "...........oao...o....",
                    "...o......owao..oao...",
                    "..oao....owayo...o....",
                    "...o...ooway9o........",
                    "..oooooaiy99Yooo......",
                    "..oawaiay9FFY89ooooo..",
                    "...o9yy9F8aooo9yawio..",
                    "....o89F9aoooF98yyo...",
                    "....oYF9aoooqoy9oo....",
                    "...o9yao8opooya9o.....",
                    "..o9ya8oookoy9F8o.....",
                    ".oawiyF8oaa89FY9o.....",
                    ".oooy98FF899yyay9o....",
                    "....o8F89ya99yyawoo...",
                    ".....oooo9a9oooowao...",
                    "........o9ao....ooo...",
                    "...o....oao...o.......",
                    "..oao...oo...oao......",
                    "...o..........o.......",
                    "......................",
                    "......................",
                }
            },
        };
}
