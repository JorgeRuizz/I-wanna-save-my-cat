// Cuadros del guardián lunar, coordenadas desde la esquina superior izquierda.
internal static partial class Guardian
{
    // Contorno, cuero, tela violeta, piel, pelo, destellos y pantalla.
    const string Keys = "#X12345678abcdehmgoYFW*A";
    static readonly int[] Colors = {
        0x10071c,0x200d29,0x271132,0x391542,0x501e60,0x66257b,0x85289e,0xaf43c3,0xd673e4,0xf9c7fc,
        0x371320,0x55222a,0x80372d,0x9b4931,0xbf6540,
        0x542121,0x984220,0xcb701e,0xe69921,0xffbe33,0xffdd69,0xffefad,0xfffbed,0x4ce5f0
    };
    static void Stamp(Pixel p, int x, int y, params string[] rows)
    {
        p.Stamp(x,y,rows,Keys,Colors);
    }

    // El fleco y los mechones se leen igual en las tres orientaciones.
    static readonly string[] FrontHead = {
        ".........########.........",
        "......###mggggggm###......",
        ".....#mgooooooooooog#.....",
        "....#goYYYYYYYYYYYYog#....",
        "...#goYYFFFFYYYYFFFFoo#...",
        "..#goYFWFFYYYYYYYYFFYYg#..",
        "..#oYFWYYYYYYYYYYYYYYYg#..",
        ".#goYFYoYYYYYYYYYYYooYog#.",
        ".#oYYFoogYFFFFFFYYoYgYYo#.",
        ".#oYFYooYFWWWFFFFFYogYYo#.",
        ".#gYYogYYFFFFFYYYYYogYog#.",
        ".#gYogmYYYgoYYYYgYYomYog#.",
        ".#gYogmoggmggoooggogmYog#.",
        ".#oYoh##############hoYo#.",
        "#gYYoh##############hoYYg#",
        "#oFYgh#Yo########oY#hgYFo#",
        "#YFYghb#YFF#bb#FFY#bhgYFY#",
        "#oYYghbc###bccb###cchgYYo#",
        "#gooohbccccddccdcccbhoogg#",
        ".#mmmh#bccccaaccccb#hmmm#.",
        "..#####abccccccccba#####..",
        ".......##abbbbbba##.......",
        ".........########........."
    };

    static readonly string[] SideHead = {
        ".........########.........",
        "......###mggggggm###......",
        ".....#mgoooooooooooo#.....",
        "....#ggoYYYYYYYYYYYoo#....",
        "...#goYYYYFFYYYYYFFFYo#...",
        "..#goYFFFFYYYYYYYYFFYYg#..",
        "..#oYFWFYYYYYYYYYYYYYYg#..",
        ".#goYFYooYYYYYYYYYYoYYog#.",
        ".#oYYFYoYgYFFFFFFYYoYYYo#.",
        ".#oFFFYYogYFWWWFFFYogYYo#.",
        ".#oYYoYYogYYFFFFFYYogYog#.",
        ".#gYooYYgmYYYgYYYYYogYog#.",
        ".#ggooYYomogggmgooogmggh#.",
        ".#oYYoYYoh#############o#.",
        "#gYYFYFYoh#############Yg#",
        "#oFYFWFYoh#Yo#######Yo#Yo#",
        "#YFFYFFYohb#YFF#bb#FY#hYo#",
        "#oYYYFYYohbc###bcc#cachog#",
        "#goooYYoghbbcccddcdccbhm#.",
        ".#mmgooogh#bcccccaaacb##..",
        "..##hmmmh##abcccccccb#....",
        "....######.##abbbbbh#.....",
        ".............#######......"
    };

    static readonly string[] BackHead = {
        ".........########.........",
        "......###mggggggm###......",
        ".....#mgooooooooooog#.....",
        "....#goYYYYYYYYYYYYog#....",
        "...#goYYYFFFFFFFFYYYog#...",
        "..#goYYFFFFYYYYFFFFYYog#..",
        "..#oYFFFFYYYYYYYYFFFFYo#..",
        ".#goYFWYYYYYYYYYYYYWFYog#.",
        ".#oYYWFFYYFFFFFFYYFFWYYo#.",
        ".#oYFFFFYFFWWWWFFYFFFFYo#.",
        ".#goYYYYYYFFFFFFYYYYYYog#.",
        ".#ggoooYYYYYYYYYYYYooogg#.",
        ".#ogggoggooooooooggogggo#.",
        ".#YYoYogooggggggoogoYoYY#.",
        "#gYYFYYooYYYYYYYYooYYFYYg#",
        "#oFYFFYoFFFFYYFFFFoYFFYFo#",
        "#YFWFFoFWWFFWWFFWWFoFFWFY#",
        "#oFFYYoYFFFYFFYFFFYoYYFFo#",
        "#gYYYoogYYYYoYYYYogooYYYg#",
        ".#gooYgoYYYoYYoYYYogYoog#.",
        "..#mggmgoooooooooogmggm#..",
        "...####hmmggggggmmh####...",
        ".......############......."
    };

    static void Head(Pixel p, int dir, int cx, int y, int spark, bool closed = false)
    {
        int x = cx - 13;
        Stamp(p,x,y,dir==0 ? FrontHead : dir==1 ? SideHead : BackHead);
        // El brillo recorre una sola mecha. El parpadeo afecta al ojo y no al fleco.
        int sx = cx + (dir==1 ? 6 : 5);
        if (spark == 1) Stamp(p,sx-1,y+4,".*.","***",".*.");
        if (spark == 2) Stamp(p,sx-2,y+3,"..*..",".F*F.","*****",".F*F.","..*..");
        if (spark == 0) Stamp(p,sx,y+5,"W");
        if (closed && dir == 0)
            Stamp(p,cx-6,y+14,"XXXXXXXXXXXX","bXXXXbbXXXXb","cc##bbbb##cc");
        if (closed && dir == 1)
            Stamp(p,cx-2,y+14,"XXXXXXXXXXX","bXXXXbbXXXb","cc##bbbb##c");
    }
}
