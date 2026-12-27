using UnityEngine;

/// <summary>Qué objetivo es cada fila de la lista del piso.</summary>
public enum ObjectiveIcon
{
    Book,
    MiniGame,
    Rift,
    Key,
}

/// <summary>Miniaturas del manuscrito. El dibujo de cada pieza se lee a
/// 14 píxeles, sin reducir el sprite de mundo ni depender de glifos de la fuente.</summary>
public static class ObjectiveIconFactory
{
    private const float DimmedLight = 0.42f;
    private static readonly Sprite[] Art = new Sprite[4];
    private static readonly Sprite[] Shadows = new Sprite[4];
    private static Sprite pending, done, openEye, closedEye;

    // Los mismos tonos del HUD de habilidades. Los detalles claros permiten
    // reconocer el lomo, las asas, la grieta y los dientes aun en gris.
    private static readonly string[][] Drawings =
    {
        new[]  // Libro de cuero con una gema en la cubierta y cinta roja.
        {
            "...ooooooooo..", "..oiaaaa9988o.",
            ".o9oRrrrRrR6o.", ".o8oRrr9rRR6o.",
            ".o6oRr9n9RR6o.", ".o8oRRr9RRR6o.",
            ".o8oRRRRRRR6o.", ".o6o99999986o.",
            ".o8oooooooooo.", ".o6ididddde5o.",
            ".o6ddRrRddd5o.", "..o88RrR8866o.",
            "...ooR.Roooo..", ".............."
        },
        new[]  // Copa de bronce con rubí.
        {
            "...oooooooo...", "..oiaaaaaa9o..",
            ".oo99999988oo.", "o9oiak99888o9o",
            "o7oia9rr988o7o", "o8o9a9rR988o8o",
            ".o9899998889o.", "..oo988888oo..",
            "....oo99oo....", ".....oi8o.....",
            "....oia98o....", "...o999998o...",
            "..o65555556o..", "..oooooooooo.."
        },
        new[]  // Portal desgarrado con un relámpago violeta.
        {
            ".......oo.....", ".....ooppo....",
            "...oopqqpo....", "..opqqwPppo...",
            "..opqwPPpPoo..", ".opqwqPppPpo..",
            ".opqPwwqPqqpo.", ".oPppPqwqqqpo.",
            "..oPpPqwqPPo..", "..opPqwqqPo...",
            "...oPqwqpo....", "....oqpoo.....",
            "....opo.......", "....oo........"
        },
        new[]  // La llave de los libros, con esmalte turquesa.
        {
            "........oooo..", ".......oia99o.",
            "......oaiio98o", "......oaowco8o",
            "......o9ono98o", ".....oia9998o.",
            "....oia8oooo..", "...oia8o......",
            "..oia8o.......", ".oia89o.......",
            "oia8o8o.......", "oa89ooo.......",
            ".oo8o.........", "...oo........."
        }
    };

    public static Sprite Lit(ObjectiveIcon kind)
    {
        int i = (int)kind;
        if (Art[i] == null)
            Art[i] = AbilityHudArt.Render("Objetivo_" + kind, Drawings[i], readable: true);
        return Art[i];
    }

    public static Sprite Dimmed(ObjectiveIcon kind)
    {
        int i = (int)kind;
        if (Shadows[i] != null) return Shadows[i];
        Sprite source = Lit(kind);
        Color32[] pixels = source.texture.GetPixels32();
        for (int j = 0; j < pixels.Length; j++)
        {
            Color32 p = pixels[j];
            if (p.a == 0) continue;
            byte gray = (byte)Mathf.RoundToInt(
                (0.2126f * p.r + 0.7152f * p.g + 0.0722f * p.b) * DimmedLight);
            pixels[j] = new Color32(gray, gray, gray, p.a);
        }

        int side = source.texture.width;
        Texture2D texture = new Texture2D(side, side, TextureFormat.RGBA32, false)
        {
            name = source.name + "_Apagado", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, side, side),
            new Vector2(0.5f, 0.5f), side, 0, SpriteMeshType.FullRect);
        sprite.name = texture.name;
        return Shadows[i] = sprite;
    }

    internal static Sprite Mark(bool complete)
    {
        if (complete)
            return done != null ? done : (done = AbilityHudArt.Render("SelloVerde", new[]
            {
                "..............", "...55555555...",
                "..5iaa9999955.", ".59GGGGGGGoh5.",
                ".59GggggGohG5.", ".58GgggGoiG85.",
                ".58GoigoiGg85.", ".58GGoiiGgg85.",
                ".58GgGoGggG85.", ".58GGGGGGGG85.",
                "..5888888885..", "...55555555...",
                "..............", ".............."
            }));
        return pending != null ? pending : (pending = AbilityHudArt.Render("CasillaDeBronce", new[]
        {
            "..............", "....666666....",
            "...6a999986...", "..6966666686..",
            "..69e.....86..", "..69......86..",
            "..68......86..", "..68......86..",
            "..68......86..", "...68888886...",
            "....666666....", "..............",
            "..............", ".............."
        }));
    }

    internal static Sprite Eye(bool closed)
    {
        if (closed)
            return closedEye != null ? closedEye : (closedEye = AbilityHudArt.Render("OjoCerrado", new[]
            {
                "..................", "..................",
                ".oo............oo.", ".o9o..........o9o.",
                "..oaao......oaao..", "...oiaooooooaio...",
                "...o8iaaaaaai8o...", "..o9oo999999oo9o..",
                "..oo.oo9oo9oo.oo..", ".....o9o..o9o.....",
                ".....oo....oo.....", ".................."
            }));
        return openEye != null ? openEye : (openEye = AbilityHudArt.Render("OjoDeZafiro", new[]
        {
            "......oooooo......", "....ooiaaa99oo....",
            "...oaaoooooo99o...", "..oaoinnccnnio9o..",
            ".oaoidnwwoocdio9o.", "oaoiidcwooccdii88o",
            "o9oiddcoooccoido8o", ".o8oedccccccdeo8o.",
            "..o88oennnneo88o..", "...oo9oooooo9oo...",
            ".....o899998o.....", "......oooooo......"
        }));
    }
}
