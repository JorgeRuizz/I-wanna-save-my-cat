using static Palette;

// Hojas para Chest y Spike. El origen de cada dibujo es el vértice superior
// izquierdo del recorte. Se mantienen el orden de los cuadros y el apoyo del pie.
internal static class Mechanisms
{
    public static void Draw()
    {
        var front = new Pixel(64, 24);
        var side = new Pixel(64, 24);
        for (int i = 0; i < 4; i++)
        {
            front.Blit(Chest(i, false), 16 * i, 0);
            side.Blit(Chest(i, true), 16 * i, 0);
        }
        front.Save("3 Animated objects/Chest2_D.png");
        side.Save("3 Animated objects/Chest2_S.png");

        var spikes = new Pixel(102, 17);
        for (int i = 0; i < 6; i++)
            spikes.Blit(Trap(i), 17 * i, 0);
        spikes.Save("3 Animated objects/Spikes.png");
    }

    private static void Wood(Pixel p, int y, params string[] rows)
    {
        p.Stamp(0, y, rows, "#01234bgstc*", Ink, Oak0, Oak1, Oak2, Oak3, Oak4,
            Brass, Gold, Shine, Teal, Cyan, 0xffffff);
    }

    private static Pixel Chest(int frame, bool side)
    {
        var p = new Pixel(16, 24);
        // Borde trasero y fondo del arcón, visibles al levantarse la tapa.
        int left = side ? 2 : 0;
        int width = side ? 12 : 16;
        p.Rect(left, 10, width, 8, Ink);
        p.Rect(left + 1, 11, width - 2, 5, Oak1);
        p.Rect(left + 2, 12, width - 4, 4, Ink);
        p.Line(left + 2, 15, left + width - 3, 15, Oak0);
        if (side) Side(p, frame);
        else Front(p, frame);

        // El destello acompaña la salida del botín y desaparece antes
        // del último cuadro. Los cofres agotados se quedan vacíos.
        if (frame == 1)
        {
            p.Line(5, 15, 11, 15, Gold);
            p.Line(7, 15, 9, 15, Shine);
        }
        else if (frame == 2)
        {
            p.Rect(5, 14, 6, 2, Gold);
            p.Dot(6, 14, Shine);
            p.Dot(11, 15, Shine);
            p.Rect(7, 13, 3, 3, Shine);
            int x = side ? 10 : 8;
            p.Line(x - 1, 11, x + 1, 11, Shine);
            p.Line(x, 9, x, 13, Shine);
            p.Dot(x, 11, 0xffffff);
            p.Dot(x - 4, 12, Cyan);
            p.Dot(x + 3, 7, Cyan);
            p.Dot(x + 2, 13, Gold);
        }
        return p;
    }

    private static void Front(Pixel p, int frame)
    {
        Wood(p, 16,
            "#s3g33333333g3g#",
            "#b0b00000000b0b#",
            "#g1g22211122g1b#",
            "#b1b11111111b1b#",
            "#sgg33322333ggg#",
            "#bbg11111111bbb#",
            ".##############.",
            "..###......###..");
        if (frame < 2)
        {
            Wood(p, 9 - 2 * frame,
                "..############..",
                ".#3gs4443344sg#.",
                "#32sg3332333gs2#",
                "#21gb2222222bg1#",
                "#11gb1111111bg1#",
                "#ggsggggggggggb#",
                "################");
        }
        else
        {
            Wood(p, 6 - frame,
                "..############..",
                ".#sggggggggggg#.",
                "#g000000000000b#",
                "#b011111111110b#",
                "#b011220022110b#",
                "#b011111111110b#",
                "#b000000000000b#",
                ".#bb########bb#.");
        }
        if (frame == 0)
        {
            Wood(p, 14,
                "......####......",
                ".....#gssg#.....",
                ".....#gc*t#.....",
                ".....#btct#.....",
                "......#bb#......",
                ".......##.......");
        }
    }

    // El prefab invierte esta vista horizontalmente para mirar a la izquierda.
    private static void Side(Pixel p, int frame)
    {
        Wood(p, 16,
            "..#sg333333ggb#.",
            "..#bb000000bbb#.",
            "..#gb22bb22bgb#.",
            "..#bb11gg11bbb#.",
            "..#gg332233ggb#.",
            "..#bb111111bbb#.",
            "..#############.",
            "...##......##...");
        switch (frame)
        {
            case 0:
                Wood(p, 9,
                    ".....######.....",
                    "...##sggggg##...",
                    "..#sg4333322g#..",
                    ".#gb33333332bg#.",
                    ".#b2222222111b#.",
                    ".#b1111111111b#.",
                    ".##############.",
                    "............#sg#",
                    "............#gc#",
                    "............#bt#",
                    ".............##.");
                break;
            case 1:
                Wood(p, 6,
                    ".....######.....",
                    "...##sggggg#....",
                    "..#sg433332g#...",
                    ".#gb3333332bg#..",
                    ".#b22222111b##..",
                    ".#b11111####0#..",
                    ".#b11###b####...",
                    ".#b##b###.......",
                    ".#####..........");
                break;
            case 2:
                Wood(p, 3,
                    "...#####........",
                    "..#sggsg#.......",
                    ".#g4333bg#......",
                    ".#g3332b##......",
                    "#g32211#0#......",
                    "#b2211#0#.......",
                    "#b211#0#........",
                    "#b11#0#.........",
                    ".#1#0#..........",
                    ".##0#...........",
                    ".###............");
                break;
            default:
                Wood(p, 2,
                    "..####..........",
                    ".#sggb#.........",
                    ".#g32b#.........",
                    "#g32b##.........",
                    "#b32b#..........",
                    "#b22b#..........",
                    "#b21b#..........",
                    "#b11b#..........",
                    ".#11b#..........",
                    ".#11b#..........",
                    "..#b#...........",
                    "..###...........");
                break;
        }
    }

    private static Pixel Trap(int frame)
    {
        var p = new Pixel(17, 17);
        p.Stamp(0, 2, new[]
        {
            "..#############..",
            ".#hhhhhhhhhhhhm#.",
            "#hgmsssssssssmgm#",
            "#hmdddddddddddsm#",
            "#hsdddddddddddsm#",
            "#hsdddddddddddsm#",
            "#hsssssssssssssm#",
            "#hmmmmmmmmmmmmms#",
            "#hsdddddddddddsm#",
            "#hsdddddddddddsm#",
            "#hsdddddddddddsm#",
            "#mgmsssssssssmgs#",
            ".#mmmmmmmmmmmms#.",
            ".#ddddddddddddd#.",
            "..#############.."
        }, "#dsmhg", Ink, Deep, Slate, Stone, Steel, Gold);

        // En Spike los únicos cuadros peligrosos son 3 y 4. La placa
        // avisa en ámbar antes de que asomen las puntas de acero.
        bool danger = frame == 3 || frame == 4;
        int signal = danger ? Ruby : frame == 1 || frame == 2 ? Gold : Brass;
        p.Rect(7, 3, 3, 1, signal);
        p.Rect(7, 14, 3, 1, signal);
        int rise = frame == 3 ? 7 : frame == 4 ? 6 : frame == 2 || frame == 5 ? 2 : 0;
        for (int row = 0; row < 2; row++)
        for (int column = 0; column < 3 - row; column++)
        {
            int x = row == 0 ? 3 + column * 5 : 5 + column * 6;
            int y = 7 + row * 5;
            p.Rect(x - 1, y - 1, 3, 2, Ink);
            p.Line(x - 1, y + 1, x + 1, y + 1, danger ? Ruby : Stone);
            if (rise == 0) continue;

            // Dos hileras al tresbolillo para leer cada punta por separado.
            int apex = y - rise + (danger && row == 0 ? 1 : 0);
            for (int iy = apex; iy <= y; iy++)
            {
                int j = iy - apex;
                bool wide = j >= 3;
                int half = wide ? 2 : 1;
                p.Line(x - half, iy, x + half, iy, Ink);
                p.Dot(x, iy, j == 0 ? 0xffffff : wide ? Steel : Ice);
                if (wide)
                {
                    p.Dot(x - 1, iy, iy == y ? Steel : Ice);
                    p.Dot(x + 1, iy, iy == y ? Slate : Stone);
                }
            }
        }
        return p;
    }
}
