using static Palette;

// Paleta de Tiled de 10 columnas. Las coordenadas se expresan en losas,
// incluyendo los espacios de las piezas grandes que se colocan juntas.
internal static class TiledProps
{
    private static void Place(Pixel sheet, int x, int y, Pixel sprite, int cols = 1, int rows = 1)
    {
        sheet.Blit(sprite, x * 16 + (cols * 16 - sprite.W) / 2, y * 16 + (rows * 16 - sprite.H) / 2);
    }

    private static Pixel Item(string name)
    {
        return Pixel.Sheets["2 Objects/" + name + ".png"];
    }

    public static void Draw()
    {
        var sheet = new Pixel(160, 512);
        Hardware(sheet);
        Supplies(sheet);
        Tables(sheet);
        Library(sheet);
        sheet.Save("5Tiled_files/Objects.png");
    }

    private static void Hardware(Pixel p)
    {
        // Portones, barrotes y montantes.
        Place(p, 0, 0, Panel(32, 14, false, false), 2);
        Place(p, 2, 0, Panel(14, 14, false, true));
        Place(p, 3, 0, Panel(12, 14, false, false));
        Place(p, 1, 1, Panel(16, 12, false, false));
        Place(p, 2, 1, Panel(5, 15, false, false));
        Place(p, 3, 1, Item("Blockage/1"));
        Place(p, 4, 1, Panel(29, 15, false, false), 2);
        Place(p, 0, 1, Panel(6, 40, false, false), 1, 3);
        Place(p, 1, 2, Panel(7, 24, false, false), 1, 2);
        Place(p, 2, 2, Item("Trapdoors/1"), 1, 2);
        Place(p, 3, 2, Panel(13, 15, true, true));
        for (int i = 0; i < 4; i++)
        {
            p.Rect(145 + i * 4, 32, 2, 15, Ink);
            p.Rect(145 + i * 4, 32, 1, 13, Stone);
            p.Rect(144, 34 + i * 4, 15, 1, Slate);
        }
        Place(p, 9, 3, Item("Other/12"));
        p.Rect(144, 68, 15, 3, Ink);
        p.Rect(145, 69, 13, 1, Steel);
        for (int i = 0; i < 4; i++)
        {
            p.Rect(145 + 4 * i, 64, 2, 12, Slate);
            p.Rect(145 + 4 * i, 64, 1, 12, Steel);
            p.Dot(145 + 4 * i, 64, Ice);
        }
    }

    private static void Supplies(Pixel p)
    {
        for (int n = 0; n < 4; n++)
        {
            Place(p, n, 4, Jug(n));
            Place(p, 4 + n, 4, Item("Blockage/" + (5 + n)));
        }
        Place(p, 0, 5, Item("Other/27"));
        Place(p, 1, 5, Jug(4));
        Place(p, 2, 5, Item("Boxes/14"));
        Place(p, 3, 5, Jug(5));
        Place(p, 4, 5, Jug(6));
        Place(p, 5, 5, Item("Other/32"));
        Place(p, 6, 5, Jug(7));
        Place(p, 7, 5, Item("Other/33"), 2);
        Place(p, 9, 5, Item("Other/34"));

        string[] stages = { "1", "3", "2", "4", "6" };
        for (int i = 0; i < stages.Length; i++)
            Place(p, i, 6, Item("Boxes/" + stages[i]), 1, 2);
        Place(p, 5, 6, Panel(14, 19, true, true), 1, 2);
        Place(p, 6, 6, Item("Blockage/1"), 1, 2);
        for (int n = 0; n < 3; n++)
        {
            var splinters = new Pixel(16, 19);
            for (int j = 0; j < 2 + n; j++)
            {
                int a = (j * 6 + 2) % 13;
                int b = 12 - a;
                int y = 2 + (j % 2) * 3;
                for (int k = 0; k < 4; k++)
                    splinters.Line(a + k, y, b + k, 18 - j, k == 1 ? Oak3 : k == 2 ? Oak1 : Ink);
                splinters.Dot(a + 1, y, Oak4);
            }
            Place(p, 7 + n, 6, splinters, 1, 2);
        }
    }

    private static Pixel Jug(int variant)
    {
        var p = new Pixel(14, 14);
        bool large = variant >= 4;
        int tone = variant % 2 == 0 ? Teal : Oak2;
        int rim = variant % 2 == 0 ? Cyan : Oak4;
        for (int y = 3; y <= 13; y++)
        {
            int half = (large ? 7 : 5) - System.Math.Abs(y - 8) / 2;
            p.Rect(7 - half, y, 2 * half, 1, Ink);
            if (y == 13) break;
            p.Rect(8 - half, y, 2 * half - 2, 1, y >= 11 ? Oak0 : Oak1);
            p.Rect(8 - half, y, half, 1, y == 8 ? Brass : tone);
            if (y == 8) p.Rect(8 - half, y, 2 * half - 2, 1, Gold);
            if (y < 7) p.Dot(8 - half, y, rim);
        }
        int lip = large ? 5 : 4;
        p.Rect(7 - lip, 1, 2 * lip, 4, Ink);
        p.Rect(8 - lip, 1, 2 * lip - 2, 1, rim);
        p.Rect(8 - lip, 4, 2 * lip - 2, 1, tone);
        if (variant == 2 || variant == 3 || variant >= 5)
        {
            p.Rect(0, 0, variant == 2 ? 8 : 14, 5, Clear);
            p.Line(3, 5, 9, 7, Ink);
            p.Line(9, 7, 6, 10, Ink);
            p.Line(6, 10, 8, 13, Ink);
            if (variant == 3 || variant == 6) p.Rect(8, 0, 6, 10, Clear);
            if (variant == 7) p.Rect(0, 0, 14, 8, Clear);
        }
        return p;
    }

    private static void Tables(Pixel p)
    {
        Place(p, 0, 8, Item("Tables/1"), 2, 2);
        Place(p, 2, 8, Item("Chairs/12"), 2, 2);
        Place(p, 4, 8, Item("Tables/2"), 2, 2);
        Place(p, 6, 8, Panel(30, 20, true, true), 2, 2);
        Place(p, 8, 8, Item("Tables/5"), 2, 2);
        Place(p, 0, 10, Item("Tables/4"), 1, 3);
        Place(p, 1, 10, Item("Tables/3"), 1, 3);
        Place(p, 2, 10, Panel(15, 30, false, false), 1, 3);
        Place(p, 3, 10, Panel(15, 30, true, false), 1, 3);
        Place(p, 4, 10, Item("Tables/7"), 1, 3);
        Place(p, 5, 10, Item("Tables/8"), 2, 3);
        Place(p, 7, 10, Item("Tables/6"), 2, 2);

        // Asientos de taberna, respaldos y sillas de lectura tapizadas.
        foreach (int n in new[] { 109, 127, 129, 131, 132, 133, 134, 135, 136, 137, 138, 149,
                150, 151, 152, 153, 156, 157, 158, 159, 166, 167, 168, 169, 176, 177, 178, 179 })
            Place(p, n % 10, n / 10, Chair(n, false));
        for (int i = 0; i < 3; i++)
        {
            Place(p, i * 2, 16, i == 2 ? Item("Chairs/12") : Panel(24, 17, i == 1, true), 2, 2);
        }
        for (int i = 0; i < 3; i++)
        {
            Place(p, i == 1 ? 3 : i * 2, 18, Chair(i, true), 1, 2);
            Place(p, i * 2 + 1, 20, Chair(i + 2, true), 1, 2);
        }
        Place(p, 1, 18, Chair(2, true), 2, 2);
        Place(p, 6, 18, Chair(4, true), 1, 2);
        Place(p, 7, 18, Chair(5, true), 2, 2);
        Place(p, 9, 18, Chair(7, true), 1, 2);
    }

    private static Pixel Chair(int id, bool velvet)
    {
        int side = id % 3;
        int back = side == 0 ? 0 : side == 1 ? 9 : 1;
        var p = new Pixel(13, velvet ? 20 : 16);
        int seat = p.H - 10;
        p.Rect(1, seat + 5, 3, 5, Ink);
        p.Rect(9, seat + 5, 3, 5, Ink);
        p.Rect(2, seat + 6, 1, 3, Oak2);
        p.Rect(10, seat + 6, 1, 3, Oak1);
        p.Rect(1, seat, 11, 7, Ink);
        p.Rect(2, seat + 1, 9, 5, velvet ? 0x791F47 : Oak1);
        p.Rect(2, seat + 1, 9, 3, velvet ? Ruby : Oak2);
        p.Rect(3, seat + 1, 7, 1, velvet ? 0xff8676 : Oak3);
        int width = side == 2 ? 11 : 4;
        p.Rect(back, 0, width, seat + 3, Ink);
        p.Rect(back + 1, 1, width - 2, seat, Oak2);
        p.Rect(back + 1, 1, width - 2, 1, velvet ? Gold : Oak4);
        if (side == 2)
        {
            p.Rect(3, 3, 7, seat - 3, velvet ? 0x791F47 : Oak0);
            p.Rect(6, 3, 1, seat - 3, Oak3);
        }
        if (id % 4 == 3)
        {
            p.Rect(back, 0, width, 3, Clear);
            p.Line(back, 3, back + width - 1, 6, Ink);
            p.Dot(back + 1, 4, Oak4);
        }
        return p;
    }

    private static void Library(Pixel p)
    {
        for (int i = 0; i < 4; i++)
            Place(p, 6 + i, 20, Panel(13, 27, i % 2 == 1, false), 1, 2);
        for (int row = 0; row < 3; row++)
        {
            int y = 22 + row * 2;
            for (int x = 0; x < 10; x++)
            {
                bool doubleWidth = row == 0 ? x == 7
                    : row == 1 ? x == 4 || x == 7 : x == 0 || x == 3;
                bool torn = (x + row) % 3 == 2;
                Pixel piece = doubleWidth
                    ? Item(torn ? "Bookshelf/10" : "Bookshelf/9")
                    : (x + row) % 2 == 0 ? Cabinet(torn, x + row)
                    : Panel(16, 27, torn, false);
                Place(p, x, y, piece, doubleWidth ? 2 : 1, 2);
                if (doubleWidth) x++;
            }
        }
        for (int x = 0; x < 8; x++)
        {
            int rows = x == 1 || x == 2 ? 3 : 2;
            Place(p, x, 28, x == 4 ? Item("Bookshelf/4")
                : Panel(12, rows * 16 - 6, x % 2 == 0, false), 1, rows);
        }
        Place(p, 8, 28, Panel(29, 14, false, true), 2);
        Place(p, 8, 29, Panel(29, 14, true, true), 2);
        Place(p, 0, 31, Panel(29, 14, false, false), 2);
        for (int x = 2; x <= 9; x++)
            Place(p, x, x == 9 ? 30 : 31, Panel(11, x == 9 ? 24 : 14, x % 2 == 1, false), 1, x == 9 ? 2 : 1);
    }

    private static Pixel Cabinet(bool broken, int variant)
    {
        var p = new Pixel(16, 28);
        p.Rect(0, 0, 16, 27, Ink);
        p.Rect(1, 2, 14, 22, Oak2);
        p.Rect(3, 3, 10, 20, Oak0);
        for (int i = 0; i < 4; i++)
        {
            int y = 1 + i * 7;
            p.Rect(1, y, 14, 3, Ink);
            p.Rect(1, y, 14, 1, i == 0 ? Oak4 : Oak3);
            p.Rect(1, y + 1, 14, 1, Oak1);
            if (i < 3 && (variant + i) % 3 != 0)
            {
                int x = 4 + (variant + i) % 4;
                p.Rect(x, y + 4, 2, 3, i == 1 ? Teal : Oak2);
                p.Dot(x, y + 4, i == 1 ? Cyan : Oak4);
                p.Rect(x + 3, y + 5, 2, 2, Ruby);
            }
        }
        p.Rect(4, 25, 8, 2, Clear);
        p.Dot(1, 23, Gold);
        p.Dot(14, 23, Gold);
        if (broken)
        {
            for (int x = 0; x < 14; x++)
            {
                int cut = 14 - x;
                p.Rect(x, 0, 1, cut, Clear);
                p.Dot(x, cut, Ink);
                p.Dot(x, cut + 1, Oak3);
            }
        }
        return p;
    }

    // Módulos de nogal con travesaños metálicos y herrajes.
    private static Pixel Panel(int w, int h, bool damaged, bool horizontal)
    {
        var p = new Pixel(w, h);
        p.Rect(0, 0, w, h, Ink);
        p.Rect(1, 1, w - 2, h - 2, Oak1);
        int size = horizontal ? h : w;
        int length = horizontal ? w : h;
        for (int i = 1; i < size - 1; i++)
        {
            int rgb = i % 5 == 0 ? Oak0 : i % 5 == 1 ? Oak3 : i % 5 == 4 ? Oak1 : Oak2;
            if (horizontal) p.Rect(1, i, length - 2, 1, rgb);
            else p.Rect(i, 1, 1, length - 2, rgb);
        }
        for (int y = 2; y < h - 2; y += 9)
        {
            p.Rect(1, y, w - 2, 3, Oak0);
            p.Rect(1, y, w - 2, 1, Oak3);
            p.Rect(1, y + 1, w - 2, 1, Oak1);
            p.Dot(2, y + 1, Gold);
            p.Dot(w - 3, y + 1, Brass);
        }
        if (damaged)
        {
            for (int i = 0; i < w; i++)
            {
                int cut = 1 + i * (h / 3) / w + (i % 5 == 0 ? 2 : 0);
                p.Rect(i, 0, 1, cut, Clear);
                p.Dot(i, cut, Ink);
                if (i > 0 && i < w - 1) p.Dot(i, cut + 1, Oak4);
            }
            p.Line(w - 2, h / 2, w / 3, h - 2, Ink);
        }
        return p;
    }
}
