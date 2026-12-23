using System;
using System.IO;
using System.Text.RegularExpressions;
using static Palette;

// Índices de sprites de Unity. Los Tile assets 83..209 son alias de estas piezas.
internal static class Atlas
{
    internal static readonly Pixel[] Tiles = new Pixel[83];
    private const int North = 1, East = 2, South = 4, West = 8;
    private const int Grout = 0x292740, Ash = 0x444666, Light = 0x54577A,
        Shade = 0x393B5F, Edge = 0x63698D, Split = 0x2B2B4C, Void = 0x0B091B;

    internal static void Draw(string assets)
    {
        // El mapa de cortes pertenece al proyecto. Se conserva la disposición de
        // Unity y Tiled, incluidos los espacios transparentes entre grupos.
        string index = File.ReadAllText(Path.Combine(assets,"2 Dungeon Tileset/1 Tiles/tileset_index.json"));
        var sheet = new Pixel(304, 176);
        foreach (Match m in Regex.Matches(index, @"""idx"":(\d+),""x"":(\d+),""y"":(\d+)"))
        {
            int id = int.Parse(m.Groups[1].Value);
            var tile = new Pixel(16, 16);
            int variant = Array.IndexOf(Floors, id);
            if (variant >= 0) Floor(tile, variant);
            else if (Array.IndexOf(Pits, id) >= 0) Pit(tile, id);
            else Wall(tile, id);
            Tiles[id] = tile;
            sheet.Blit(tile, int.Parse(m.Groups[2].Value), 160 - int.Parse(m.Groups[3].Value));
        }
        if (Array.Exists(Tiles, p => p == null)) throw new InvalidDataException("Faltan recortes del atlas");
        sheet.Save("1 Tiles/Tileset.png");
        sheet.Save("5Tiled_files/Tileset.png");
    }

    // Las piezas salen sueltas y en cualquier orden, también en el Puente de Ceniza.
    // Todos los grabados caben en una losa, sin exigir un vecino en particular.
    internal static readonly int[] Floors = {
        12, 13,14,24,25,26,33,34,35, 52,53,54,61,62,63,71,72,73,80,81,82
    };
    private static readonly int[] Pits = { 8,9,10,20,21,22,29,30,31,41,42,43 };

    private static void Floor(Pixel p, int v)
    {
        p.Rect(0,0,16,16,Grout);
        p.Rect(0,0,15,15,Shade);
        p.Rect(0,0,15,14,Light);
        p.Rect(1,1,13,13,Ash);
        p.Rect(14,1,1,13,0x3E4162);
        p.Rect(0,1,1,12,0x4A4D70);
        p.Dot(0,0,Grout); p.Dot(14,0,Shade);
        p.Dot(14,14,Grout); p.Dot(0,14,Grout);
        p.Rect(2,1,5,1,0x494D70);
        p.Rect(8,13,6,1,0x404364);
        if (v == 0) return;

        // Cambios de valor en grupos de varios píxeles para evitar ruido al mover la cámara.
        int x = 1 + v * 7 % 9, y = 2 + v * 3 % 8;
        p.Rect(x,y,4,2,0x404162);
        p.Rect(x+2,y-1,3,2,0x404162);
        p.Dot(x-1,y+1,Shade);
        p.Rect(2+v%6,11-v%4,2,1,Light);
        switch (v)
        {
            case 1: Crack(p, 15,4, 12,5, 11,8, 8,10); break;
            case 2: Crack(p, 2,0, 2,3, 5,5, 4,7); break;
            case 3: Crack(p, 0,10, 4,9, 6,11, 9,10); Crack(p, 6,11, 7,15); break;
            case 4: Chip(p,3,3); Chip(p,10,10); break;
            case 5: Crack(p, 8,0, 7,2, 9,5, 9,8, 11,9); Crack(p, 9,5, 6,6); break;
            case 6: Chip(p,9,6); p.Rect(0,6,2,4,Shade); break;
            case 7: Crack(p, 14,14, 10,11, 10,8, 6,6, 6,4); break;
            case 8: p.Line(1,7,5,3,Shade); p.Line(2,9,5,6,Light); Chip(p,11,3); break;
            case 9: case 10: case 11: case 12:
                // Cuatro piedras de orientación, con un único remache de latón.
                p.Stamp(3,3,new[]{
                    "....+....","...+o+...","..+...+..",".+..*..+.",
                    "+o.*#*.o+","....*..+.","..+...+..","...+o+...","....+...."
                }, "+o*#", Shade,Light,Edge,0xB88C60);
                if (v==9 || v==10) Crack(p,0,5,3,7,5,7);
                if (v==10 || v==11) Crack(p,7,15,8,12,11,11);
                if (v==12) Chip(p,10,3);
                break;
            case 13: case 14:
                // Luna menguante incrustada en la piedra.
                p.Stamp(v==13?2:5,3,new[]{
                    "...ss...","..sh....",".sh.....","shh....+",
                    "shh.....","shhh....",".shhhhhs","..sssss."
                },"sh+",Split,Edge,0x8C83A3);
                Crack(p,14,12,11,11,9,13);
                break;
            case 15: case 16: case 17:
                Crack(p,0,13,4,10,8,9,9,6,12,4,12,0);
                Crack(p,8,9,10,11,13,11);
                Chip(p,4,6);
                if (v==16) Chip(p,11,12);
                if (v==17) Crack(p,0,1,4,4,8,4,9,6);
                break;
            case 18: case 19:
                // Pequeñas piezas de mampostería suelta a ras del piso.
                Chip(p,2,8); Chip(p,8,9); Chip(p,6,4);
                if (v==19) Crack(p,10,0,9,3,5,5,5,7);
                break;
            case 20:
                p.Stamp(3,3,new[]{
                    "..oo.oo..","..ss.ss..","o.......o","s..ooo..s",
                    "..osso...","..ssssso.",".osssss..","..oo.oo.."
                },"os",Split,Light);
                break;
        }
    }

    private static void Chip(Pixel p,int x,int y)
    {
        p.Stamp(x,y,new[]{".hh.","lsso",".oo."},"hsol",Edge,Stone,Split,Light);
    }

    private static void Crack(Pixel p, params int[] path)
    {
        for (int i = 2; i < path.Length; i += 2)
        {
            int x = path[i-2], y = path[i-1], u = path[i], v = path[i+1];
            p.Line(x+1,y+1,u+1,v+1,Light);
            p.Line(x,y,u,v,Split);
        }
    }

    private static void Pit(Pixel p, int id)
    {
        p.Rect(0,0,16,16,Void);
        if (id == 20) return;
        bool top = id == 8 || id == 9 || id == 10 || id == 21 || id == 22;
        bool left = id == 8 || id == 29 || id == 41;
        bool right = id == 31 || id == 43;
        if (top)
        {
            p.Rect(0,0,16,1,Ink);
            for (int row=0;row<3;row++)
            for (int x=-8+(row*4+id*3)%8; x<16; x+=8)
            {
                int y = 1+row*3;
                p.Rect(x,y,7,2,row==0?0x302B4B:row==1?0x201C36:0x120F26);
                p.Rect(x,y,5,1,row==0?0x4D4A6B:row==1?0x292443:0x18132C);
            }
        }
        if (left || right)
        for (int i = 0; i < 4; i++)
        {
            int x = left?0:14;
            p.Rect(x,i*4,2,3,Deep);
            p.Rect(left?0:15,i*4,1,3,0x493850);
        }
        if (id == 10)
        {
            // Dos postes y tres travesaños distinguen el punto de aparición.
            for (int y=3; y<=13; y+=5)
            {
                p.Rect(3,y,10,3,Ink);
                p.Rect(4,y,8,1,y==3?Oak4:y==8?Oak3:Oak2);
                p.Rect(4,y+1,8,1,y==3?Oak2:Oak1);
            }
            foreach(int x in new[]{2,11})
            {
                p.Rect(x,0,3,16,Oak0);
                p.Rect(x,0,2,11,Oak2);
                p.Rect(x,0,1,9,Oak3);
                p.Rect(x,0,2,1,Gold);
                p.Dot(x,3,Shine); p.Dot(x,8,Oak4); p.Dot(x,13,Oak2);
            }
        }
        if (id == 22 || id == 30 || id == 42)
        {
            for (int x=0;x<16;x++)
            {
                int y = 1+x/2;
                p.Rect(x,y,1,3,Oak0); p.Dot(x,y,Oak2);
            }
            p.Line(1,10,14,1,Oak1);
            p.Line(1,11,14,2,Oak0);
            p.Dot(7,6,Oak3);
        }
        if (id >= 41) p.Rect(0,15,16,1,Oak0);
    }

    // Direcciones en las que continúa el muro. Los remates también se
    // usan en el mapa del editor, fuera del generador procedural.
    private static int Links(int id)
    {
        switch (id)
        {
            case 0: return East|South;
            case 4: return West|South;
            case 44: return North|East;
            case 48: return North|West;
            case 5: case 7: case 58: case 59: case 60: return South;
            case 49: case 51: case 77: case 78: case 79: return North;
            case 17: case 38: case 55: case 64: case 68: case 74: return East;
            case 19: case 40: case 57: case 67: case 70: case 76: return West;
            case 18: return North|East|West;
            case 39: return South|East|West;
            case 65: return North|South|West;
            case 66: return North|South|East;
            case 69: return North|East|South|West;
            case 6: case 28: case 50: return 0;
            case 11: case 15: case 16: case 23: case 27: case 32: case 36: case 37:
                return North|South;
            default: return East|West;
        }
    }

    private static void Wall(Pixel p, int id)
    {
        int links = Links(id);
        bool n = (links & North) != 0, e = (links & East) != 0;
        bool s = (links & South) != 0, w = (links & West) != 0;
        bool vertical = links == (North|South);
        bool node = !vertical && links != (East|West);
        const int top = 0x818DB4, rim = 0xAFCCDF, bevel = 0x66739D;
        p.Rect(0,0,16,16,Ink);

        // Ladrillos de fachada bajo una cornisa iluminada desde arriba.
        for (int row = 0; row < 2; row++)
        for (int x = row==0 ? 0 : -4; x < 16; x+=8)
        {
            int y = 10 + row*3;
            p.Rect(x,y,7,2,row==0?0x46476D:0x33345A);
            p.Rect(x,y,5,1,row==0?0x62698E:0x474A71);
            p.Dot(x+6,y+1,Deep);
        }

        int left = w ? 0 : 1, right = e ? 15 : 14;
        int y0 = n ? 0 : 1, h = s ? 16 : 9;
        p.Rect(left,y0,right-left+1,h-y0,top);
        if (!n)
        {
            p.Rect(left,1,right-left+1,1,rim);
            p.Rect(left+1,2,6,1,0x919FC3);
        }
        if (!s)
        {
            p.Rect(left,7,right-left+1,2,bevel);
            p.Rect(left,8,right-left+1,1,0x505878);
            p.Rect(left,6,5,1,0x98ACCD);
        }
        if (!w)
        {
            p.Rect(1,y0,1,h-y0,rim);
            p.Rect(2,y0,1,h-y0,0x98A7CC);
            if (!s) p.Rect(0,9,1,7,Ink);
        }
        if (!e)
        {
            p.Rect(13,y0,1,h-y0,bevel);
            p.Rect(14,y0,1,h-y0,0x505878);
            if (!s) p.Rect(15,9,1,7,Ink);
        }

        // Los sillares se encuentran con una junta común, aun cuando el
        // generador alterna variantes de un mismo borde.
        if (vertical)
        {
            p.Rect(1,0,14,1,Slate);
            p.Rect(2,1,11,1,0xA5B9D8);
            p.Rect(3,14,10,2,bevel);
            p.Rect(5,3,3,1,0x919FC3);
            p.Rect(9,12,3,1,0x727EA4);
        }
        else if (!node)
        {
            p.Rect(0,1,1,8,Slate);
            p.Rect(1,2,1,4,0xA4B6D4);
            p.Rect(12,5,3,1,0x7481A9);
        }

        if (node)
        {
            // Abrazadera de bronce en los cruces y esquinas.
            int y = s ? 3 : 0;
            p.Stamp(3,y,new[]{
                ".oooooooo.","ohhhhhhhbo","ohssssssbo","ohsddddsbo","ohsdggdsbo",
                "ohsdgadsbo","ohsddddsbo","ohssssssbo","obbbbbbbbo",".oooooooo."
            }, "ohbsdga",Deep,0xACB7D0,0x4F5877,0x69759B,Slate,Brass,Gold);
        }
        else if (id==3 || id==46 || id==32 || id==27 || id==37 || id==56)
        {
            p.Line(8,1,6,4,0x4A4D70);
            p.Line(6,4,7,5,0x4A4D70);
            p.Rect(8,1,3,1,bevel);
            p.Dot(8,4,0xACBEDE);
            if (vertical) p.Line(7,5,5,9,0x626A90);
        }
        else if (id==2 || id==47 || id==23 || id==36 || id==75)
        {
            p.Rect(10,3,2,1,bevel);
            p.Dot(9,4,bevel); p.Dot(7,4,0x99AAC7);
            if (vertical) p.Rect(2,10,3,1,bevel);
        }
    }
}
