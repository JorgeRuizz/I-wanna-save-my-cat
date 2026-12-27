using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Una losa de 16×16 por celda. El sombreado, las juntas y los
/// adornos viven dentro del dibujo. Solo las paredes tienen colisión.</summary>
public static class AbilityBookTileFactory
{
    private const int Size = 16;
    public const int Variants = 12;
    internal const int LavaFrames = 16;

    private static Tile[] floorPlain, floorShaded, shelterPlain, shelterShaded;
    private static Tile[] snowPlain, snowShaded, wallPlain, wallFace, lavaPlain;
    private static Tile hole;
    private static readonly Sprite[] currents = new Sprite[LavaFrames];

    // Las mismas familias de color del calabozo: pizarra, granito claro,
    // cobre envejecido, escarcha y roca volcánica.
    private static readonly Color32[] Palette = BuildPalette();

    private static Color32[] BuildPalette()
    {
        var ink = new Color32[128];
        const string keys = "o0123456789abcdefijklmnpqrstuvw";
        int[] rgb = {
            0x090718, 0x131022, 0x1b1a32, 0x262641, 0x333354, 0x414263,
            0x4a4d70, 0x585d81, 0x6c769d, 0x8492b8, 0x9eadcd,
            0xc0d4ea, 0x472a2d, 0x815039, 0xbb7842, 0xe9ac55, 0xffe3a0,
            0x152039, 0x203256, 0x2d4972, 0x416d96, 0x649cbf, 0x88d4e9, 0xe0fbff,
            0x261121, 0x461828, 0x782125, 0xb6361f, 0xe45b21, 0xff952c, 0xffdb64
        };
        for (int i = 0; i < keys.Length; i++)
        {
            int c = rgb[i];
            ink[keys[i]] = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
        }
        return ink;
    }

    public static Tile Floor(int variant, bool shadedTop)
    {
        if (shadedTop) return Pick(ref floorShaded, variant, v => BuildSlab(v, true));
        return Pick(ref floorPlain, variant, v => BuildSlab(v, false));
    }

    public static Tile Shelter(int variant, bool shadedTop)
    {
        if (shadedTop) return Pick(ref shelterShaded, variant, v => BuildShelter(v == 1, true));
        return Pick(ref shelterPlain, variant, v => BuildShelter(v == 1, false));
    }

    public static Tile Snow(int variant, bool shadedTop)
    {
        if (shadedTop) return Pick(ref snowShaded, variant, v => BuildSnow(v, true));
        return Pick(ref snowPlain, variant, v => BuildSnow(v, false));
    }

    public static Tile Lava(int variant) => Pick(ref lavaPlain, variant, v => BuildLava(v));

    public static Tile Wall(int variant, bool facingFloor)
    {
        if (facingFloor) return Pick(ref wallFace, variant, v => BuildWall(v, true));
        return Pick(ref wallPlain, variant, v => BuildWall(v, false));
    }

    public static Tile Hole()
    {
        if (hole != null) return hole;
        // Al fondo solo queda vacío. El borde derrumbado marca el desnivel.
        var px = new Color32[Size * Size];
        Stamp(px, 0, 0,
            "3101100111100013",
            "0213322131332210",
            "0122211021221120",
            "0101100010110010",
            "000ooooooo0ooo10",
            "0oooooooooooooo0",
            "1oooooooooooooo0",
            "0oooooooooooooo0",
            "0oooooooooooooo1",
            "0oooooooooooooo0",
            "1ooooooooooooooo",
            "0oooooooooooooo0",
            "00oooooooooooo01",
            "10oooooooooo0oo0",
            "10000o0000000100",
            "3211001121100023");
        return hole = MakeTile(px, false);
    }

    // Pequeñas roturas colocadas a mano. Predominan las piezas lisas para
    // que la pelota conserve su silueta al rodar rápido.
    private static Tile BuildSlab(int v, bool shaded)
    {
        var px = new Color32[Size * Size];
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            char c = '4';
            if (x == 0 || y == 0) c = '5';
            if (x == 14 || y == 14) c = '3';
            if (x == 15 || y == 15) c = '2';
            if (x + y < 2 || x + y > 26 && x < 15 && y < 15) c = '3';
            Put(px, x, y, c);
        }
        if (v == 3)
            Stamp(px, 0, 5, "2.......", ".23.....", "..22.3..", "...323..", "....232.", "....23.3", ".....2..", "......3.");
        else if (v == 10)
            Stamp(px, 9, 7, ".....32", ".3..225", "..225..", ".25....", "3......");
        else if (v == 7)
            Stamp(px, 7, 0, "...2....", "...32...", "....25..", "...232..", "...3..22", "..25....", "223.....", ".3......");
        else if (v == 5)
            Stamp(px, 3, 4, "....33...", "...3553..", "..354453.", "...3553..", "....33...");
        else if (v == 9)
            Stamp(px, 2, 8, "....33..", "..33235.", ".32555..", "..5...33");
        if ((v & 1) == 0) Stamp(px, 2 + v % 7, 3 + v % 5, "33...", ".5..3");
        if (v % 3 == 1) Stamp(px, 9, 10, "33..", "5..3");
        if (shaded) DropShadow(px);
        return MakeTile(px, false);
    }

    // La tapa clara y las dos hiladas de piedra dibujan un muro grueso.
    // En el borde del corredor la última hilada cae en sombra.
    private static Tile BuildWall(int v, bool facingFloor)
    {
        var px = new Color32[Size * Size];
        int joint = 4 + (v * 5 % 8);
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            char c;
            if (y < 8)
            {
                c = y == 0 ? 'a' : y == 1 ? '9' : y == 6 ? '7' : y == 7 ? '5' : '8';
                if (x == 0) c = y == 7 ? '4' : '6';
                else if (x == 1 && y < 6) c = '9';
            }
            else
            {
                int course = (y - 8) % 4;
                int stone = (x + joint + (y >= 12 ? 8 : 0)) % Size;
                c = stone == 0 || course == 3 ? '1' : course == 0 ? '5' : course == 1 ? '4' : '3';
                if (facingFloor && y >= 12) c = c == '1' ? 'o' : course == 0 ? '4' : '2';
                if (y == 15) c = facingFloor ? 'o' : '2';
            }
            Put(px, x, y, c);
        }
        if (v == 4 || v == 8)
            Stamp(px, 3, 0, ".6......", ".76.....", "..67....", "..7.66..", ".6...76.", "6......6");
        else if (v == 2 || v == 7)
            Stamp(px, 3, 2, "...77....", "..6769.7.", "...9....9", "77.......");
        else if (v % 3 == 0)
            Stamp(px, 3, 3, "99.....7", ".....77.");
        if (facingFloor && v == 9)
            Stamp(px, 3, 1,
                "..112211..", ".1cdddc91.", "1d500005c1", "1d10ee01c1", "1c10ed01b1",
                "1c500005b1", ".1bbccbb1.", "..111111..");
        return MakeTile(px, true);
    }

    private static Tile BuildSnow(int v, bool shaded)
    {
        var px = new Color32[Size * Size];
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            int seam = (x + y + v * 4) % 23;
            char c = seam < 9 ? 'k' : seam < 12 ? 'l' : 'j';
            if (seam == 9 || seam == 14) c = 'm';
            if (x == 0 || y == 0) c = 'l';
            if (x == 15 || y == 15) c = 'i';
            Put(px, x, y, c);
        }
        if ((v & 1) == 0)
            Stamp(px, 1 + v % 7, 2, "..n..", "..p..", "npppn", "..p..", "..n..");
        else
            Stamp(px, 9, 9, "...p", "..nn", ".nm.", "n...");
        if (shaded) DropShadow(px);
        return MakeTile(px, false);
    }

    // Marca solo las cinco casillas bajo el techo. El escudo ocupa el centro
    // y cada losa periférica conserva la misma cenefa de metal y turquesa.
    private static Tile BuildShelter(bool core, bool shaded)
    {
        var px = new Color32[Size * Size];
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            int edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(15 - x, 15 - y));
            char c = edge == 0 ? 'j' : edge == 1 ? 'm' : edge == 2 ? 'k' : 'l';
            if ((x < 3 || x > 12) && (y < 3 || y > 12)) c = edge == 0 ? 'b' : edge == 1 ? 'e' : 'c';
            Put(px, x, y, c);
        }
        if (core)
            Stamp(px, 2, 2,
                "....1111....", "..11effe11..", "11eecccdde11", "1ecdppppcde1",
                "1ecpkmmkpdc1", "1edpkmmkpdc1", "1edpkmmkpdc1", ".1dpnmmnpd1.",
                ".1cdpnnpdc1.", "..1cdppdc1..", "...1cddc1...", "....1111....");
        else
            Stamp(px, 4, 4, "...mm...", "..m..m..", ".m....m.", "m..nn..m",
                "m..nn..m", ".m....m.", "..m..m..", "...mm...");
        if (shaded) DropShadow(px);
        return MakeTile(px, false);
    }

    private static Tile BuildLava(int v)
    {
        var px = new Color32[Size * Size];
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            int cross = (x + y / 2 + v * 3) % 9;
            char c = cross == 1 ? 's' : cross < 6 ? 'r' : 's';
            if (y == 0 || x == 0 || x == 15 || y == 15) c = 'q';
            else if (y == 1 || x == 1 || x == 14 || y == 14) c = 't';
            Put(px, x, y, c);
        }
        Stamp(px, 2, 2 + v % 4, "tsst...", "rqqrt..", "qqqrru.", ".rrtt..", "..u....");
        Stamp(px, 7 + v % 3, 10, ".sttt.", "srqqrs", "rqqqqr", "tsrrst");
        return MakeTile(px, false);
    }

    // Dieciséis transparencias compartidas. Las vetas se desplazan en dos
    // sentidos y la burbuja se abre en chispas. La base de roca sigue fija.
    internal static Sprite Current(int frame)
    {
        int i = frame % LavaFrames;
        if (currents[i] != null) return currents[i];
        var px = new Color32[Size * Size];
        for (int x = 1; x < 15; x++)
        {
            int a = (x + i) % LavaFrames;
            int b = (x + LavaFrames - i) % LavaFrames;
            int wave = a < 5 ? 0 : a < 9 ? 1 : a < 14 ? 0 : -1;
            Put(px, x, 8 + wave, a < 4 ? 'w' : a <= 9 ? 'v' : 'u');
            Put(px, x, 9 + wave, a < 6 ? 'u' : 't');
            if (b <= 7) Put(px, x, 13 - b / 4, b < 3 ? 'v' : 'u');
            if (b > 8) Put(px, x, 2 + b % 3 / 2, b < 13 ? 'u' : 'v');
        }
        if (i == 5) Stamp(px, 9, 6, "vv");
        if (i == 6) Stamp(px, 8, 5, ".wv.", "vuut");
        if (i == 7 || i == 8) Stamp(px, 7, 4, "..ww..", ".wvuv.", "vusstu");
        if (i == 9) Stamp(px, 6, 3, "w......v", "..v..w..");
        if (i == 10) Stamp(px, 5, 2, "v........u", "...u..v...");
        return currents[i] = MakeSprite(px);
    }

    private static void DropShadow(Color32[] px)
    {
        // Escalones de sombra bajo el canto de la pared.
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < Size; x++)
        {
            int at = (Size - 1 - y) * Size + x;
            px[at] = Color.Lerp(px[at], Palette['o'], (4 - y) * 0.12f);
        }
    }

    private static void Stamp(Color32[] px, int left, int top, params string[] art)
    {
        for (int y = 0; y < art.Length; y++)
        for (int x = 0; x < art[y].Length; x++)
            if (art[y][x] != '.') Put(px, x + left, y + top, art[y][x]);
    }

    private static void Put(Color32[] px, int x, int y, char c)
    {
        px[(Size - 1 - y) * Size + x] = Palette[c];
    }

    public static void Clear()
    {
        floorPlain = floorShaded = shelterPlain = shelterShaded = null;
        snowPlain = snowShaded = wallPlain = wallFace = lavaPlain = null;
        hole = null;
        System.Array.Clear(currents, 0, currents.Length);
    }

    private static Tile Pick(ref Tile[] cache, int variant, System.Func<int, Tile> make)
    {
        if (cache == null) cache = new Tile[Variants];
        int index = ((variant % Variants) + Variants) % Variants;
        if (cache[index] == null) cache[index] = make(index);
        return cache[index];
    }

    private static Tile MakeTile(Color32[] px, bool wall)
    {
        Tile tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = MakeSprite(px);
        tile.color = Color.white;
        tile.colliderType = wall ? Tile.ColliderType.Grid : Tile.ColliderType.None;
        return tile;
    }

    private static Sprite MakeSprite(Color32[] px)
    {
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            name = "PiedraDelLibro", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
        };
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size,
            0, SpriteMeshType.FullRect);
    }
}
