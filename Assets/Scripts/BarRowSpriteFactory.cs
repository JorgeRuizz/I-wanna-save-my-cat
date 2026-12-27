using UnityEngine;

/// <summary>Relieves de las barras del jugador. La hilera encendida se
/// recorta sobre la de metal apagado. El hilo de luz inferior es continuo
/// para distinguir incluso fracciones de una muesca.</summary>
internal static class BarRowSpriteFactory
{
    internal enum Stat { Health, Core, Round, Ammo }

    private static readonly Sprite[,] Cache = new Sprite[4, 2];

    // Cada sello ocupa diez puntos. Los corazones comparten el contorno,
    // pero la piedra del Centro tiene aristas en vez del brillo del rubí.
    private static readonly string[][] Seals =
    {
        new[] {
            ".ooo..ooo.", "otttoottro", "otwtrrtrro",
            "ottrrrrrRo", ".orrrrrRo.", "..orrrRo..",
            "...orRo...", "....oo....", "..........",
            "tttttttttt", "rrrrrrrrrr", "RRRRRRRRRR"
        },
        new[] {
            ".ooo..ooo.", "onnnooncco", "onwnncccCo",
            "onnnnccCCo", ".onnncCCo.", "..onncCo..",
            "...onCo...", "....oo....", "..........",
            "nnnnnnnnnn", "cccccccccc", "CCCCCCCCCC"
        },
        new[] {
            "...oooo...", "..oqqqpo..", ".oqwwppPo.",
            "oqwqpppPPo", "oqqpppPPPo", ".opppPPPo.",
            "..opPPPo..", "...oooo...", "..........",
            "qqqqqqqqqq", "pppppppppp", "PPPPPPPPPP"
        },
        new[] {
            "....oo....", "...oiao...", "..oia99o..",
            ".oaa9998o.", "o998a9888o", ".o.oa9o.o.",
            "..o9a98o..", "...o98o...", "..........",
            "aaaaaaaaaa", "9999999999", "8888888888"
        }
    };

    internal static Sprite Row(Stat stat, bool lit)
    {
        int index = (int)stat;
        int layer = lit ? 1 : 0;
        Sprite sprite = Cache[index, layer];
        if (sprite != null) return sprite;

        string[] seal = Seals[index];
        string[] rows = new string[seal.Length];
        // La ronda deja veinte puntos más para su nombre, en ambos idiomas.
        int count = stat == Stat.Round ? 3 : 5;
        for (int y = 0; y < rows.Length; y++)
        {
            string line = seal[y];
            if (!lit)
            {
                char[] metal = line.ToCharArray();
                for (int x = 0; x < metal.Length; x++)
                    if (metal[x] != 'o' && metal[x] != '.')
                        metal[x] = y == 1 || y == 9 ? 'L' : y == 11 ? 'J' : 'I';
                line = new string(metal);
            }
            for (int i = 0; i < count; i++) rows[y] += line;
        }
        sprite = AbilityHudArt.Render("HudMeter_" + stat + (lit ? "_Lit" : "_Empty"), rows);
        Cache[index, layer] = sprite;
        return sprite;
    }
}
