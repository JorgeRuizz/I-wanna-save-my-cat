using System.Collections.Generic;
using UnityEngine;

/// <summary>Sprites del selector de flechas. Dibujados a escala del HUD
/// con el contorno, el acero y los tonos de la tienda de habilidades.</summary>
internal static class ArrowSelectorIconFactory
{
    private const int Size = 22;
    private static readonly Dictionary<ArrowType, Sprite> Icons = new Dictionary<ArrowType, Sprite>();

    public static Sprite Get(ArrowType type)
    {
        if (Icons.TryGetValue(type, out Sprite sprite) && sprite != null) return sprite;

        string[] art;
        switch (type)
        {
            case ArrowType.Fuego: art = Fuego; break;
            case ArrowType.Veneno: art = Veneno; break;
            case ArrowType.Explosiva: art = Explosiva; break;
            case ArrowType.Rayo: art = Rayo; break;
            case ArrowType.Hielo: art = Hielo; break;
            case ArrowType.Perforante: art = Perforante; break;
            case ArrowType.Viento: art = Viento; break;
            case ArrowType.Vortice: art = Vortice; break;
            case ArrowType.Luz: art = Luz; break;
            case ArrowType.Telarana: art = Telarana; break;
            case ArrowType.Espejismo: art = Espejismo; break;
            case ArrowType.Normal: art = Normal; break;
            default: return Get(ArrowType.Normal);
        }

        Color32[] pixels = new Color32[Size * Size];
        for (int row = 0; row < Size; row++)
        {
            int offset = (Size - 1 - row) * Size;
            for (int column = 0; column < Size; column++)
                pixels[offset + column] = Ink(art[row][column]);
        }

        Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            name = "ArrowSelector_" + type,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);

        sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f),
            Size, 0, SpriteMeshType.FullRect);
        sprite.name = texture.name;
        Icons[type] = sprite;
        return sprite;
    }

    private static Color32 Ink(char pixel)
    {
        switch (pixel)
        {
            case '1': return new Color32(62, 68, 86, 255);
            case '2': return new Color32(108, 118, 140, 255);
            case '3': return new Color32(168, 178, 198, 255);
            case '4': return new Color32(228, 236, 248, 255);
            case '5': return new Color32(66, 42, 24, 255);
            case '6': return new Color32(116, 76, 40, 255);
            case '7': return new Color32(164, 116, 66, 255);
            case '8': return new Color32(142, 96, 18, 255);
            case '9': return new Color32(214, 160, 44, 255);
            case 'o': return new Color32(11, 6, 19, 255);
            case 's': return new Color32(33, 27, 64, 255);
            case 'a': return new Color32(250, 214, 110, 255);
            case 'R': return new Color32(112, 32, 28, 255);
            case 'r': return new Color32(187, 53, 35, 255);
            case 't': return new Color32(240, 108, 69, 255);
            case 'F': return new Color32(132, 48, 10, 255);
            case 'f': return new Color32(228, 110, 24, 255);
            case 'k': return new Color32(252, 188, 90, 255);
            case 'G': return new Color32(20, 86, 42, 255);
            case 'g': return new Color32(46, 164, 72, 255);
            case 'h': return new Color32(128, 226, 136, 255);
            case 'n': return new Color32(150, 232, 248, 255);
            case 'B': return new Color32(20, 70, 124, 255);
            case 'b': return new Color32(56, 150, 230, 255);
            case 'j': return new Color32(152, 216, 255, 255);
            case 'P': return new Color32(70, 36, 106, 255);
            case 'p': return new Color32(148, 72, 199, 255);
            case 'q': return new Color32(208, 154, 255, 255);
            case 'd': return new Color32(85, 61, 104, 255);
            case 'i': return new Color32(178, 131, 168, 255);
            case 'D': return new Color32(155, 60, 107, 255);
            case 'I': return new Color32(226, 101, 153, 255);
            case 'A': return new Color32(252, 169, 207, 255);
            case 'M': return new Color32(35, 88, 87, 255);
            case 'm': return new Color32(87, 170, 140, 255);
            case 'v': return new Color32(191, 237, 209, 255);
            case 'Y': return new Color32(170, 124, 14, 255);
            case 'y': return new Color32(249, 206, 46, 255);
            case 'w': return new Color32(255, 244, 208, 255);
            default: return new Color32(0, 0, 0, 0);
        }
    }

    private static readonly string[] Normal =
    {
        "......................",
        "...................oo.",
        "................ooo11o",
        ".............ooo11341o",
        "...........oo1113441o.",
        "..........o111344331o.",
        "..........o134433311o.",
        ".........o134333331o..",
        ".........o133333311o..",
        "........o1331333111o..",
        ".........oo9a31221o...",
        ".........o76922111o...",
        ".....oooo76oo9111o....",
        "...oo88888o.o11oo.....",
        "..o88aaaao...oo.......",
        ".o8aaaaa8oo...........",
        ".o8aaa7ao88o..........",
        ".o8aa788888o..........",
        ".o8a788aa8o...........",
        ".o878aa888o...........",
        ".o688888oo............",
        "..oooooo..............",
    };

    private static readonly string[] Fuego =
    {
        ".................o....",
        "................oFo...",
        "...............oFFo.o.",
        "..............oFfFooFo",
        ".........o...oFFfFFFFo",
        "........ofo..oFffFFfFo",
        "........oo..oFFfkfffo.",
        ".......oFoo.oFffkkfFo.",
        ".....o.oFFfoFFfkkkfFo.",
        "....oko.oFffffkwkkFoo.",
        "....oko.oFFffkwkkfFofo",
        "....oko.oFffkwkkkFo.o.",
        "...okoooFFfkkkkkFo....",
        "...ooFFFFfffFFFoo.....",
        "..oFFffFFFFFFoo.......",
        ".oFfffffFoooo.........",
        ".oFfff7foFFo..........",
        ".oFff7FFFFFo..........",
        ".oFf7FFffFo...........",
        ".oF7FffFFFo...........",
        ".o6FFFFFoo............",
        "..oooooo..............",
    };

    private static readonly string[] Veneno =
    {
        "......................",
        "...................oo.",
        "...............oooo43o",
        ".............ooaGG3oo.",
        "............oG9gagGo..",
        "...........oGgh9gagGo.",
        "..........oGghgg9gaGo.",
        "..........oGghggg9GGo.",
        ".........oGGhhghgGGo..",
        ".........oGghgghgGo...",
        "........oGG9ggggGGgo..",
        "........oG9G8gGGGgggo.",
        ".....ooo6778GGGooghgGo",
        "...ooGGG7GGGooo..ohggo",
        "..oGGggggoGo...o.ogoo.",
        ".oGgggggGoo...oho.o...",
        ".oGggg7goGGo...o......",
        ".oGgg7GGGGGo..........",
        ".oGg7GGggGo...........",
        ".oG7GggGGGo...........",
        ".o6GGGGGoo............",
        "..oooooo..............",
    };

    private static readonly string[] Explosiva =
    {
        "...................o..",
        ".................ooko.",
        "................o99kwo",
        "...............oaooko.",
        "............ooo9o..oko",
        "..........ooRRR9oo..o.",
        ".........oRRRrr9RRo...",
        ".........oRrrrrrrRRo..",
        "........oRrrtttrrrRo..",
        "........oRrtkrrr22rRo.",
        ".....o.oRrtrrr2211rRo.",
        "....otooRrrr2a11rrRo..",
        ".....ooooR2211rrrrRo..",
        "...ooRRRRR11rrrrrRRo..",
        "..oRRtttt6RRrrrRRRo...",
        ".oRtttttRoooRRRRRo....",
        ".oRttt7toRRoooooo.....",
        ".oRtt7RRRRRo..........",
        ".oRt7RRttRo...........",
        ".oR7RttRRRo...........",
        ".o6RRRRRoo............",
        "..oooooo..............",
    };

    private static readonly string[] Rayo =
    {
        "......................",
        ".............oooooooo.",
        "............oYyyyyyyYo",
        "...........oYyyyywyYo.",
        ".......o...oYyyywyYo..",
        "......oyo.oYyyywyYYo..",
        ".....oyo..oYyywyyYooo.",
        "....oyyyooYyywyyYYYYYo",
        ".....oyooYYyywyyyyyYo.",
        ".....oyooYyyyyyyyyYo..",
        "....oyooYYYYYYyyyYo...",
        ".....o..ooo3YyyyYo..o.",
        ".....ooooo3YYyYYo..o9o",
        "...ooYYYYY1YyYoo..o9o.",
        "..oYYyyyy1oYYo...o999o",
        ".oYyyyyyYoYYo.....o9o.",
        ".oYyyy3yoYYo.....o9o..",
        ".oYyy3YYYYYo......o...",
        ".oYy3YYyyYo...........",
        ".oY3YyyYYYo...........",
        ".o1YYYYYoo............",
        "..oooooo..............",
    };

    private static readonly string[] Hielo =
    {
        "...................oo.",
        "................oooBBo",
        "..............ooBBbjBo",
        "....o........oBBbb4bBo",
        "..oojoo......oBbb4jBo.",
        ".ojojojo...ooBbb4jbBo.",
        "..oj4jo..ooBBBb4jjBBo.",
        "..ojjjo.oBBBbj4jjbBo..",
        ".ojojojooBbbjjjjbBo...",
        "..oojoo.oBbbjjnBBBo...",
        "....o..oBBbjbnbBBBo...",
        ".......oBBbbnBBBBBo...",
        ".....oooBBBnBooooo....",
        "...ooBBBBBBBo......o..",
        "..oBBjjjjoBo......obo.",
        ".oBjjjjjBoo......o.o..",
        ".oBjjj3joBBo....ojo...",
        ".oBjj3BBBBBo.....o....",
        ".oBj3BBjjBo...........",
        ".oB3BjjBBBo...........",
        ".o2BBBBBoo............",
        "..oooooo..............",
    };

    private static readonly string[] Perforante =
    {
        "....................o.",
        "...................o1o",
        ".................oo41o",
        "................o142o.",
        "...............o1431o.",
        "..............o14321o.",
        ".............o14332o..",
        "............o143321o..",
        "......o....o143332o...",
        ".....o3o.oo113332oo...",
        "......o.o11233321o3o..",
        ".......o12233321o3o...",
        ".....oo9aa33221o3o....",
        "...oo22222aa22o.o.....",
        "..o223333oo921o.......",
        ".o2333332ooo9o........",
        ".o233373o22o1o........",
        ".o233722222oo.........",
        ".o23722332o...........",
        ".o27233222o...........",
        ".o522222oo............",
        "..oooooo..............",
    };

    private static readonly string[] Viento =
    {
        "......................",
        "......................",
        "...............oooooo.",
        ".....oooo....ooMMMMMMo",
        "....ommmmo..oMMMMmvvo.",
        "...omooomo.oMMmmvvmMo.",
        "...ovvvmo.oMmmvvmmMo..",
        "..ovoooo.oMmmvmmmMMo..",
        ".ovo....oMMmvmmmMMo...",
        "..o.....oMmvmmMMMoo...",
        "........oMvmMMMooovo..",
        "........oMMMMMo..ooo..",
        ".....oooo32Moo..ommmo.",
        "...ooMMMMMoo.....ooomo",
        "..oMMvvvvo...ooooovvo.",
        ".oMvvvvvMoo.ovvvvvoo..",
        ".oMvvv3voMMomooooo....",
        ".oMvv3MMMMMmo.........",
        ".oMv3MMvvMoo..........",
        ".oM3MvvMMMo...........",
        ".o2MMMMMoo............",
        "..oooooo..............",
    };

    private static readonly string[] Vortice =
    {
        "......................",
        "..............ooo.....",
        "...........ooosssoo.o.",
        ".........ooqqqqqqssopo",
        "........oqqpsssssqqso.",
        ".......opossssssssspo.",
        "......oPosssPPPPssspso",
        ".......oossPqqqpPsspPo",
        "........osPsqsPspPspPo",
        ".......ossPqsswpPsspPo",
        ".......ossPqssPPPspPo.",
        "........osPsqpsssppPo.",
        ".....oooo2sPPspppPPo..",
        "...ooPPPPPossPPPPso...",
        "..oPPqqqqo.ooossooo...",
        ".oPqqqqqPoo...oo.oqo..",
        ".oPqqq2qoPPo......o...",
        ".oPqq2PPPPPo..........",
        ".oPq2PPqqPo...........",
        ".oP2PqqPPPo...........",
        ".o1PPPPPoo............",
        "..oooooo..............",
    };

    private static readonly string[] Luz =
    {
        "..............o.......",
        ".............o8o......",
        ".............o9o......",
        ".....o......o8a8o.....",
        "....o9o.....o8a8o.....",
        "...oo9oo...o89a98o....",
        "..oaawaaooo889w98oo...",
        "...oo9ooo88999w9988oo.",
        "....o9o889aawwwwwaa98o",
        ".....o.oo88899w99988o.",
        ".........oo889w988oo..",
        "..........oa89a88o.o..",
        ".....oooooa888a8o.o9o.",
        "...oo999998oo898ooo9o.",
        "..o99aaaa8o..o8ooaawao",
        ".o9aaaaa9oo..o8o.oo9o.",
        ".o9aaaaao99o..o...o9o.",
        ".o9aaa99999o.......o..",
        ".o9aa99aa9o...........",
        ".o9a9aa999o...........",
        ".o899999oo............",
        "..oooooo..............",
    };

    private static readonly string[] Telarana =
    {
        "......................",
        "......................",
        ".............ooooo....",
        "...........oo32224o...",
        "..........o223oo3o2o..",
        ".........o2oo4334oo2o.",
        "........o33o3223o3o33o",
        "........o2342o3223432o",
        "........o2o32343o23o2o",
        "........o234323323432o",
        "........o43o433324o33o",
        ".........o2224334oo2o.",
        ".....ooooo3223oo3o2o..",
        "...oosssss2oo32223o...",
        "..oss33332o..ooooo....",
        ".os33333soo...........",
        ".os33333osso..........",
        ".os333ssssso..........",
        ".os33ss33so...........",
        ".os3s33ssso...........",
        ".o2sssssoo............",
        "..oooooo..............",
    };

    private static readonly string[] Espejismo =
    {
        "......................",
        "...........ooo.....oo.",
        ".........oodiAo..ooDDo",
        "....o..oodiido.ooDDADo",
        "...oiooddiddo.oDDIAIo.",
        "..oiAiddidddooDDIAwDo.",
        "...oiodiddddDDIIAwIDo.",
        "....odiddddDDIAAwAIo..",
        "....oidddddDIAAwAIDo..",
        "...odiddddDDAAwAIIoo..",
        "...oiddddoDIAwAIIDoio.",
        "....ooddoDDAwIIIDo.o..",
        ".....ooo75DDIIIDDoo...",
        "...ooPPPPo9DDIDDooIo..",
        "..oPPDDDPooaDDooooIoo.",
        ".oPDDDD7oooo9o.oIIAIIo",
        ".oPDDD7PoPPoo...ooIoo.",
        ".oPDD7PPPPPo.....oIo..",
        ".oPD7PPDDPo.......o...",
        ".oP7PDDPPPo...........",
        "..oPPPPPoo............",
        "...ooooo..............",
    };
}
