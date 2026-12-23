using static Palette;

// Catálogo de elementos pequeños del editor Tiled. Los huecos se respetan
// porque el mapa asigna sus GID a partir de 1023 en orden de lectura.
internal static class TiledDetails
{
    static readonly string[] Slots =
    {
        "xxxxxx..x.xx.xxxxxxxxxxxxxxxxxxxxxxx",
        "xxxxxxx.x.xx.xxxxxxxxxxxxxxxxxxxxxxx",
        "xxxxxxx.x.xxxxxxxxxxxxxxxxxxxxxxxxxx",
        "xxxxxx.xx.xxxxxxxxxxxxxxxxxxxxxxxxxx",
        "xxxxx.xxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
        "xxxxx.x.x.x.xxxxxxxxxxxxxxxxxxxxxxxx",
        "xxxxxxx.x.x.xxxxxxxxxxxxxxxxxxxxxxxx",
        "xxxxxxx.x.xxxxxxxxxxxxxxxxxxxxxxxxxx",
        "xxxxxxxxx.xxxxxxxxxxxxxxxx.xxxxxxxxx",
        "xxxxxxxxxxxxxxxxxxxxxxxxx.xxxxxxxxxx",
        "xxxxxxxxxxxxxxxxxxxxxxx.xxxxxxxxxxxx",
        "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
        "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
        "xxxxxxx..xxxxxxxxxxxxxxxxxxxxxxxxxxx"
    };

    public static void Draw()
    {
        var sheet = new Pixel(576, 224);
        for (int y = 0; y < 14; y++)
        for (int x = 0; x < 36; x++)
        {
            if (Slots[y][x] == '.') continue;
            var p = new Pixel(16, 16);
            Detail(p, x, y);
            // Orientaciones de los objetos caídos, sin invertir velas ni llamas.
            int turn = (x < 6 || x == 13 || x == 14 && y < 6 || x > 33 && y < 12)
                ? 0 : (5 * x + 3 * y + x * y) % 4;
            for (int j = 0; j < 16; j++)
            for (int i = 0; i < 16; i++)
            {
                int a = turn == 1 ? j : turn == 2 ? 15 - i : turn == 3 ? 15 - j : i;
                int b = turn == 1 ? 15 - i : turn == 2 ? 15 - j : turn == 3 ? i : j;
                sheet.Dot(16 * x + a, 16 * y + b, p.At(i, j));
            }
        }
        sheet.Save("5Tiled_files/Objects_small_details.png");
    }

    static void Detail(Pixel p, int x, int y)
    {
        int key = 7 * x + 13 * y + x * y;
        int u = 1 + key % 6, v = 3 + (2 * x + y * 3) % 5;
        int color = new[] { Ruby, Teal, 0x85BE5C, 0x9558AD, Steel, Gold }[(x * 5 + 3 * y + y / 2) % 6];
        if (x < 6 && y < 6)
        {
            // Puñados de monedas y destellos.
            for (int i = 0; i < 1 + key % 4; i++)
                p.Stamp(1 + (x * 3 + i * 5) % 11, 2 + (y * 2 + i * 7) % 10,
                    new[] { ".h.", "hgo", ".o." }, "hgo", Shine, Gold, Brass);
        }
        else if (x < 6)
        {
            for (int i = 0; i < 2 + x % 3; i++)
            {
                int a = 1 + i * 3 + (key % 3), height = (i + key) % 3 + 4;
                p.Rect(a, 11 - height, 3, height, Ink);
                p.Rect(a, 11 - height, 2, height - 1, i % 2 == 0 ? color : Oak2);
                p.Dot(a, 12 - height, i % 2 == 0 ? Shine : Oak4);
            }
        }
        else if (x < 13 && y < 9)
        {
            int trim = x > 8 ? Steel : Oak3;
            if (y % 3 == 1)
            {
                p.Stamp(u, v, new[] { "..tt..", ".toot.", ".t..t.", "..tt..", "...too", "...t.." },
                    "to", x > 8 ? Steel : Gold, Ink);
                return;
            }
            p.Stamp(u, v, new[] { ".tttt.", "tcccco", "tcooco", ".oooo." },
                "tco", trim, x < 8 ? Oak1 : Slate, Ink);
        }
        else if (x < 13 || (x == 13 && y >= 10))
        {
            p.Stamp(u, v, new[] { ".hh......", "h..t.....", "h..tttttt", ".tt..t.t.", ".......t." },
                "ht", x % 2 == 0 ? Ice : Shine, x % 2 == 0 ? Steel : Brass);
        }
        else if (x == 13 || x == 14 && y < 6)
        {
            p.Stamp(u + 2, v - 2, new[] { "..g..", ".gh..", "..o..", ".hhh.", ".htb.", ".hbb.", "ttttt" },
                "ghotb", Gold, Shine, Ink, Brass, Oak4);
        }
        else if ((x < 21 && y < 9) || ((x == 15 || x == 16) && y >= 9))
        {
            p.Stamp(u, v, new[] { ".oooooo.", "occcccto", "occcggto", "occcccto", "obhhhhbo", ".tttttt." },
                "octgbh", Ink, color, Oak1, Gold, Oak4, Shine);
        }
        else if ((x < 21 && y < 12) || (x >= 21 && x < 27 && y > 5 && y < 12))
        {
            p.Stamp(u, v, new[] { ".ttt.ttt.", "thhhtbhht", "thbhtbhbt", "thhhtbhht", "tbhhtbhht", ".tttottt." },
                "tbho", Oak2, Oak4, Shine, Ink);
        }
        else if (x < 23)
        {
            p.Stamp(u + 2, v, new[] { "..h.", ".hg.", "tg..", "ot.." }, "hgto", Shine, Steel, Stone, Ink);
        }
        else if (x < 31)
        {
            if (x < 27 && (x + y) % 2 == 0)
            {
                p.Stamp(u, v, new[] { ".gghgg.", "hhhhhho", "ohbbbh.", ".hhhhh.", ".hhbbh.", ".hhhhho", ".ggggg." },
                    "ghbo", Oak3, Shine, Oak4, Oak1);
            }
            else if ((x + y) % 3 == 0)
                p.Stamp(u, v, new[] { ".ggggg.", "gbbbbhg", "gbrRbhg", "gbrRbhg", ".ggggg." },
                    "gbhrR", Brass, Oak4, Shine, Ruby, Oak0);
            else
                p.Stamp(u, v, new[] { "..ghhg.", ".ghhhh.", "ghbbhg.", "ghhhhg.", ".ghgg..", "..rR...", "..r...." },
                    "ghbrR", Brass, Shine, Oak4, Ruby, Oak1);
        }
        else if ((x < 34 && y < 3) || y >= 12)
        {
            // Dagas, varas y arcos de caza.
            if (x % 3 == 0)
                p.Stamp(u, v, new[] { "......t", "....th.", "..th.s.", ".th.s..", ".t.s...", "t.s....", "ts....." },
                    "ths", Oak3, Oak4, Stone);
            else
                p.Stamp(u, v, new[] { "......ii", ".....is.", "....is..", ".g.is...", "..gs....", ".tog....", "to..g..." },
                    "isgto", Ice, Steel, Gold, Oak3, Ink);
        }
        else if (x == 35 && y < 8)
        {
            for (int i = 0; i < 4; i++)
                p.Line(8, v - 1, 1 + 4 * i, v + 5, Steel);
            p.Line(4, v + 2, 11, v + 2, Stone);
            p.Dot(8, v - 1, Ice);
        }
        else if (x == 34 && y >= 8)
        {
            p.Stamp(u, 1, new[] { "...g..", "..gg..", ".gghg.", "rghhg.", ".rrr..", "..t...", "..t...", "..o...", "..t...", "..o..." },
                "ghrto", Gold, Shine, Ruby, Oak2, Ink);
        }
        else
        {
            if (y % 2 == 0)
                p.Stamp(u, v, new[] { ".h....", "ht...h", ".tt.h.", "..tt..", ".h.tt.", "h...ht" },
                    "ht", Ice, x < 33 ? Steel : Stone);
            else
                p.Stamp(u, v, new[] { "...s.", ".h.s.", "hhs..", ".s.h.", "s..hh", "...s." },
                    "hs", Steel, Stone);
        }
    }
}
