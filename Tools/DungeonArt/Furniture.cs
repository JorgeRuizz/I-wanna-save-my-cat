using static Palette;

// Muebles de nogal de la biblioteca. Los números corresponden a la paleta de
// Unity. En la escena la hilera de libros se superpone al centro del estante.
internal static class Furniture
{
    const int Wine = 0x571D42, Red = 0x942748, Rose = 0xFF765C;

    public static void Draw()
    {
        Shelf(false).Save("2 Objects/Bookshelf/9.png");
        Shelf(true).Save("2 Objects/Bookshelf/10.png");
        FallenShelf().Save("2 Objects/Bookshelf/4.png");
        ShelfDetails();
        BrokenBench().Save("2 Objects/Chairs/12.png");
        for (int i = 1; i <= 8; i++)
        {
            bool vertical = (i - 1) % 4 >= 2;
            Pixel table = (i % 2 == 1) ? Table(vertical) : Barricade(vertical, i == 8);
            if (i >= 5) Runner(table, vertical, i % 2 == 0);
            table.Save("2 Objects/Tables/" + i + ".png");
        }
    }

    static Pixel Shelf(bool broken)
    {
        var p = new Pixel(18, 22);
        p.Stamp(0, 0, new[] {
            "..##############..",
            ".#hggggggggggggg#.",
            "#g333333333333332#",
            "#2111111111111111#",
            "##################",
            ".#3#oooooo#ooo#2#.",
            ".#2#ohhhoocooo#1#.",
            ".#1#RrrrrTTToo#1#.",
            ".#32222222222221#.",
            ".#2############1#.",
            ".#2#oooooooooo#1#.",
            ".#2#oooooooooo#1#.",
            ".#2#oooooooooo#1#.",
            ".#32222222222221#.",
            ".#1############1#.",
            ".#2#oooo#ooooo#1#.",
            ".#2#ocTo#oRroo#1#.",
            ".#2#oTTo#orrhh#1#.",
            "##################",
            "#g33322222222222g#",
            "#2111111111111111#",
            ".###..........###."
        }, "#o123ghcTrR", Ink, Oak0, Oak1, Oak2, Oak3, Brass, Gold, Cyan, Teal, Red, Rose);
        if (broken)
        {
            p.Rect(5, 0, 13, 4, Clear);
            p.Rect(9, 4, 9, 7, Clear);
            p.Rect(6, 4, 3, 5, Clear);
            p.Stamp(5, 0, new[] {
                "#..........",
                "3#.........",
                "32#........",
                "32#.......#",
                "##.......#2",
                "#......##32",
                ".....##3211",
                "....#3211##",
                "..##32###..",
                ".#311#.....",
                "#####......"
            }, "#123", Ink, Oak1, Oak2, Oak3);
            p.Stamp(9, 10, new[] {
                ".....#g#",
                "....#31#",
                "...#21#.",
                "..#21#..",
                ".#21#...",
                "#11#....",
                "###.....",
            }, "#123g", Ink, Oak1, Oak2, Oak3, Gold);
        }
        return p;
    }

    static Pixel FallenShelf()
    {
        var p = new Pixel(13, 31);
        // Estante lateral astillado, con una bisagra todavía clavada.
        p.Rect(2, 4, 10, 25, Ink);
        p.Rect(3, 5, 8, 23, Oak0);
        p.Rect(7, 5, 1, 23, Ink);
        p.Rect(4, 6, 2, 19, Oak1);
        p.Rect(8, 10, 1, 14, Oak1);
        for (int y = 4; y < 27; y += 8)
        {
            p.Rect(2, y, 9, 2, Ink);
            p.Rect(3, y, 7, 1, Oak2);
            p.Dot(3, y, Oak3);
        }
        p.Stamp(2, 0, new[] {
            ".......###.",
            "...####3g#.",
            "..#332211#.",
            "##21#######",
            "#11#.....#.",
            "###......#."
        }, "#123g", Ink, Oak1, Oak2, Oak3, Gold);
        for (int y = 6; y < p.H; y++)
        {
            int x = (p.H - 1 - y) / 6;
            p.Rect(x, y, 4, 1, Ink);
            if (y > 6 && y < p.H - 1)
            {
                p.Dot(x + 1, y, y % 7 == 0 ? Oak3 : Oak2);
                p.Dot(x + 2, y, Oak1);
            }
        }
        p.Rect(7, 23, 6, 4, Ink);
        p.Rect(8, 24, 4, 2, Slate);
        p.Dot(9, 24, Gold);
        p.Dot(11, 24, Steel);
        p.Rect(8, 29, 4, 1, Ink);
        return p;
    }

    static void ShelfDetails()
    {
        var web = new Pixel(16, 9);
        web.Stamp(0, 0, new[] {
            ".......o........",
            "......oso.......",
            ".....s.s.s......",
            "....s.oho.o.....",
            "...s.s.s.s.s....",
            "..ooo..s..oss...",
            ".s..s.sos..s.s..",
            "o..ssss.ssss..o.",
            "...o...s....o..o",
        }, "soh", Stone, Steel, Ice);
        web.Save("2 Objects/Bookshelf decor/5.png");

        var books = new Pixel(12, 4);
        books.Stamp(0, 0, new[] {
            ".R..g..t..b.",
            ".rh.G..T.bB.",
            ".gh.Gt.T.bB.",
            ".ro.gT.g.oB."
        }, "RrhgGtTbBo", Rose, Ruby, Gold, Brass, Oak4, Cyan, Teal, Steel, Stone, Oak1);
        books.Save("2 Objects/Bookshelf decor/6.png");

        var scroll = new Pixel(9, 10);
        scroll.Stamp(0, 0, new[] {
            "...####..",
            "..#hhhH#.",
            ".#haaaah#",
            ".#Haaha#.",
            ".#ahaaH#.",
            "#HaaRRh#.",
            "#hhRrR#..",
            ".##rhr#..",
            "...#.#...",
            "...#....."
        }, "#HhaRr", Ink, Shine, Oak3, Oak4, Ruby, Red);
        scroll.Save("2 Objects/Bookshelf decor/39.png");
    }

    static Pixel BrokenBench()
    {
        var p = new Pixel(27, 14);
        for (int i = 0; i < 4; i++)
        {
            int x = 3 + 6 * i;
            p.Rect(x, 2, 3, 11, Ink);
            p.Rect(x + 1, 3, 1, 9, Oak1);
        }
        for (int x = 0; x < p.W; x++)
        {
            int y = 4 - x / 6;
            p.Rect(x, y, 1, 6, Ink);
            if (x == 0 || x == p.W - 1) continue;
            p.Dot(x, y + 1, Oak3);
            p.Rect(x, y + 2, 1, 2, Oak2);
            p.Dot(x, y + 4, Oak1);
            if (x == 3 || x == 23) p.Dot(x, y + 2, Gold);
        }
        p.Stamp(5, 6, new[] {
            "###...................",
            "#33####...............",
            "#212333#####..........",
            ".###22233333#####.....",
            "....####12222g233####.",
            "........#####11122221#",
            ".............#####111#",
            "..................###."
        }, "#123g", Ink, Oak1, Oak2, Oak3, Gold);
        return p;
    }

    static Pixel Table(bool vertical)
    {
        var p = vertical ? new Pixel(13, 32) : new Pixel(29, 18);
        int top = p.H - 4;
        foreach (int x in new[] { 1, p.W - 5 })
        {
            p.Rect(x, top, 4, 4, Ink);
            p.Rect(x + 1, top, 2, 3, Oak0);
            p.Rect(x + 1, top + 1, 1, 2, Oak2);
        }
        p.Rect(1, 0, p.W - 2, top + 1, Ink);
        p.Rect(0, 1, p.W, top - 1, Ink);
        p.Rect(1, 1, p.W - 2, top - 2, Oak1);
        p.Rect(1, 1, p.W - 2, top - 5, Oak2);

        // Las junturas de los tablones siguen el largo de la mesa.
        if (vertical)
        {
            p.Rect(4, 1, 1, top - 5, Oak1);
            p.Rect(8, 1, 1, top - 5, Oak1);
            p.Rect(5, 6, 1, 9, Oak3);
            p.Rect(9, 17, 1, 3, Oak3);
            p.Rect(2, 10, 1, 4, Oak1);
            p.Rect(6, 19, 1, 2, Oak1);
        }
        else
        {
            p.Rect(1, 4, p.W - 2, 1, Oak1);
            p.Rect(1, 7, p.W - 2, 1, Oak1);
            p.Rect(3, 5, 10, 1, Oak3);
            p.Rect(20, 8, 6, 1, Oak3);
            p.Rect(8, 2, 4, 1, Oak1);
            p.Rect(17, 5, 3, 1, Oak1);
        }
        p.Rect(2, 1, p.W - 4, 1, Oak3);
        p.Rect(1, 2, 1, top - 6, Oak3);
        p.Rect(1, top - 4, p.W - 2, 1, Oak0);
        p.Rect(2, top - 3, p.W - 4, 1, Oak2);
        foreach (int x in new[] { 1, p.W - 4 })
        {
            p.Rect(x, top - 4, 3, 4, Ink);
            p.Rect(x + 1, top - 4, 1, 3, Slate);
            p.Dot(x + 1, top - 3, Gold);
            p.Dot(x + 1, 2, Oak4);
        }
        return p;
    }

    // Mesa volcada. La horizontal también sirve de barricada durante la ronda.
    static Pixel Barricade(bool vertical, bool torn)
    {
        var p = vertical ? new Pixel(torn ? 19 : 16, 31) : new Pixel(29, 18);
        int length = vertical ? p.H : p.W;
        int span = vertical ? p.W : p.H;
        for (int post = 0; post < 2; post++)
        {
            int start = post == 0 ? 3 : length - 8;
            for (int i = 0; i < span; i++)
            {
                for (int j = 0; j < 5; j++)
                {
                    int color = (i == 0 || i == span - 1 || j == 0 || j == 4) ? Ink
                        : i == 1 ? Steel : i == 2 ? Slate : j == 1 ? Oak2 : Oak0;
                    At(p, vertical, start + j, i, color);
                }
            }
        }
        for (int board = 0; board < 2; board++)
        {
            for (int i = 0; i < length; i++)
            {
                int y = board == 0 ? 1 + i / 5 : span - 7 - i / 5;
                bool cap = i == 0 || i == length - 1;
                bool band = i == 3 || i == length - 5;
                for (int j = 0; j < 7; j++)
                {
                    int c = j == 1 ? Oak3 : j < 4 ? Oak2 : j == 4 ? Oak1 : Oak0;
                    if (i % 9 < 3 && j == 3) c = Oak1;
                    if (band || i == 4 || i == length - 4)
                        c = j == 1 ? Steel : j == 3 && band ? Gold : j < 4 ? Stone : Slate;
                    if (cap || j == 0 || j == 6) c = Ink;
                    At(p, vertical, i, y + j, c);
                }
            }
        }
        return p;
    }

    static void At(Pixel p, bool vertical, int x, int y, int rgb)
    {
        if (vertical) p.Dot(y, x, rgb);
        else p.Dot(x, y, rgb);
    }

    static void Runner(Pixel p, bool vertical, bool torn)
    {
        int x = (p.W - 9) / 2;
        int hem = torn ? p.H - 1 : p.H - 3;
        for (int i = 0; i < 9; i++)
        {
            int end = torn ? hem - (i * 3 % 7) : hem;
            int a = torn ? (i + 2) / 4 : 0;
            p.Rect(x + i, a, 1, end - a + 1, Ink);
            if (i == 0 || i == 8) continue;
            int dye = (i == 1 || i == 7) ? Wine : i == 2 ? Ruby : Red;
            p.Rect(x + i, a + 1, 1, end - a - 1, dye);
            p.Dot(x + i, a + 1, Rose);
            if (torn) continue;
            p.Dot(x + i, end - 4, Wine);
            p.Dot(x + i, end - 3, Ruby);
            p.Dot(x + i, end - 2, Gold);
            p.Dot(x + i, end - 1, Wine);
        }
        p.Stamp(x + 2, vertical ? 10 : 4, new[] {
            "..g..",
            ".ghg.",
            "ghhhg",
            ".ghg.",
            "..g.."
        }, "gh", Gold, Shine);
        if (torn)
        {
            p.Dot(x + 4, 2, Ink);
            p.Dot(x + 3, 3, Ink);
            p.Dot(x + 3, 4, Wine);
            p.Dot(x + 5, hem - 6, Ink);
        }
    }
}
