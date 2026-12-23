using static Palette;

// Sprites de un píxel por texel. El origen de los patrones es la esquina
// superior izquierda y los puntos son transparentes.
internal static class Props
{
    private const string Key = "#dvmbwsroahpgytcR";
    private static readonly int[] Colors = {
        Ink, Deep, Slate, Stone, Steel, Ice, Oak0, Oak1, Oak2, Oak3, Oak4,
        Brass, Gold, Shine, Teal, Cyan, Ruby
    };

    private static void ObjectSprite(string path, params string[] art)
    {
        var p = new Pixel(art[0].Length, art.Length);
        p.Stamp(0, 0, art, Key, Colors);
        p.Save("2 Objects/" + path + ".png");
    }

    public static void Draw()
    {
        Rocks();
        Crates();
        Supplies();
        Fixtures();
    }

    // Roca partida, basalto alto, derrumbe de laja y geoda de cuarzo.
    private static void Rocks()
    {
        ObjectSprite("Blockage/5",
            ".....####.....",
            "...##bbbm#....",
            "..#bwbbmvv##..",
            ".#bbmmvvmmbb#.",
            ".#bmmmv#vmmm#.",
            "#bmmmvvdvmmvv#",
            "#mmvvvd#vmvvd#",
            "#mvbbmvddvvvd#",
            "#mbmmvvd#vdd#.",
            ".#mvvd##dddv#.",
            ".#vvd#bm#d#v#.",
            "..###mvv##dd#.",
            "...##ddddd##..",
            ".....#####....");

        ObjectSprite("Blockage/6",
            "......####......",
            ".....#bwwb##....",
            "....#bbbbmmm#...",
            "...#bbmmmvvd#...",
            "...#bmmvvvvd#...",
            "..#bmmvvvvdvd#..",
            "..#mmvvvdvdvd#..",
            "..#mvvdvdvdvdd#.",
            ".##vvvdvdd#ddd#.",
            "#wb#vddvd#mb#d#.",
            "#bmv#dvd#bmmv##.",
            "#mmvd#dd#mvvd#b#",
            ".#vvd#d#vdvd#mv#",
            "..##dd##ddd#vd#.",
            "....##dddddd##..",
            "......######....");

        ObjectSprite("Blockage/7",
            ".........###....",
            ".......##bwm#...",
            "....###bbmmvd#..",
            "...#wbmbmvvdd#..",
            "..#bbmmvvddvd##.",
            "..#mmvvd##dd#bm#",
            "##vvd###mb##mmv#",
            "#bm##wbbmmv#vvd#",
            "#mvd#bbmmvvd#dd#",
            ".#vd#mmvvvdvd##.",
            "..##vvdvddddd#..",
            "...#ddd###dd#...",
            "....###vdd##....",
            ".......###......");

        ObjectSprite("Blockage/8",
            "......####......",
            "....##bwwm##....",
            "...#mbbbmmm#....",
            "..#bmmvmmvvm#...",
            ".#bmmvvmvvdvm#..",
            ".#mmvdvdd#dvv#..",
            "#mmvvd#d#b#dvd#.",
            "#mvvd#b#bw#dvd#.",
            "#vvv#mwbmb#ddv#.",
            "#vdv#mbmvvdd#d#.",
            ".#dd#vvdd##mb##.",
            ".#vmvdd##bmmvv#.",
            "..#vvdd#mvvdvd#.",
            "...##dd#vvddd#..",
            ".....##dddd##...",
            "......#####.....");
    }

    // Los prefabs BreakableCrate y BreakableCrate Is Ephemeral comparten el
    // orden 1, 3, 2, 4, 6. La estructura y los remaches sirven de registro.
    private static void Crates()
    {
        string[] planks = {
            ".###########.",
            "#hhhaaaaooag#",
            "#aorsoorsora#",
            "#ahaaaaaaaao#",
            "#aooraorooro#",
            "#ggahhhhaagg#",
            "#yprrrrrrrgp#",
            "#asorooroasr#",
            "#asororoaosr#",
            "#asorroaorsr#",
            "#asoroaorrsr#",
            "#asroaorrssr#",
            "#gpaaoooorgp#",
            "#prrrrrrrrpp#",
            ".###########."
        };
        string[] paths = { "1", "3", "2", "4", "6" };
        for (int stage = 0; stage < paths.Length; stage++)
        {
            int width = stage % 2 == 0 && stage < 4 ? 13 : 14;
            int height = stage == 4 ? 18 : width + 2;
            var p = new Pixel(width, height);
            int top = stage == 4 ? 1 : 0;
            p.Stamp(0, top, planks, Key, Colors);
            if (stage >= 1)
                p.Stamp(3, top + 1, new[] {
                    "..#...", "..##..", ".##h..", ".#o...", "#h...."
                }, Key, Colors);
            if (stage >= 2)
                p.Stamp(2, top + 5, new[] {
                    ".##a....", "..##....", ".h#r....", "...##...", "...h##..",
                    "..##ro..", ".#h.....", ".#......"
                }, Key, Colors);
            if (stage >= 3)
                p.Stamp(6, top + 4, new[] {
                    "....#..", "...#g..", "..##r..", ".a#....", ".##....",
                    "##s#...", "##h#...", "r##....", "..#h...", "...#..."
                }, Key, Colors);
            if (stage == 4)
            {
                p.Rect(4, top, 5, 2, Clear);
                p.Stamp(3, top + 1, new[] {
                    "#....##", ".####or", "####ho.", ".##a#..", "#h#s...",
                    ".###a..", "s#####.", "#d#d###", "#######", "h#####a",
                    "a##s##r", "#a##r##", ".#r#h.."
                }, Key, Colors);
                p.Stamp(8, 15, new[] { ".#h##.", ".#ro#.", "..##.." }, Key, Colors);
            }
            p.Save("2 Objects/Boxes/" + paths[stage] + ".png");
        }
        // Barril de almacenaje abierto, parte del decorado.
        ObjectSprite("Boxes/14",
            "...#######...",
            ".##haaahao##.",
            "#haossssroao#",
            "#as######sao#",
            "#os#dddd#sor#",
            "#raossssraor#",
            "#bmhaaaaormv#",
            "#vmbmmmmmvvv#",
            ".#aorsorroo#.",
            ".#aorosrorv#.",
            ".#bmmmmmmvv#.",
            "..#vvvvvvd#..",
            "...#######...");
    }

    private static void Supplies()
    {
        // Vaso de barro esmaltado.
        ObjectSprite("Other/27",
            "..######..",
            ".#hggggo#.",
            ".#ossssr#.",
            "..#aaar#..",
            ".#aaoorr#.",
            "#ahaooorr#",
            "#agggggpr#",
            "#ottctttr#",
            ".#rooorv#.",
            "..#rssr#..",
            "...####...");

        // Sacos con sello de lacre y nudo de cuerda.
        ObjectSprite("Other/32",
            "...##.##...",
            "..#ha#ao#..",
            "...#oor#...",
            "...#ggp#...",
            "..#haaoo#..",
            ".#ahaaoro#.",
            ".#haaooror#",
            "#ahaaaoorr#",
            "#haaaaoorr#",
            "#aaaooorrr#",
            "#rooooorrs#",
            ".#rrrssss#.",
            "..#######..");

        ObjectSprite("Other/33",
            "........##.##....",
            ".......#ha#ao#...",
            "........#oor#....",
            "...###..#ggg#....",
            "..#hao##haaoo#...",
            "...#gp#haaaoro#..",
            "..#aaao#aaaoor#..",
            ".#haaoor#aoooor#.",
            ".#aaooor#aoororr#",
            "#haaoorr#aooorrr#",
            "#aooorrs#ooorrrs#",
            ".#rrrss#rrrssss#.",
            "..#############..");

        ObjectSprite("Other/34",
            "..###.##...",
            "..#ah#ao#..",
            "...#oao#...",
            "...#ygp#...",
            "..#ao#ro#..",
            ".#haoR#or#.",
            ".#aa#RR#r#.",
            ".#ho#Rr#r#.",
            "#ahaorrorr#",
            "#haaaaoorr#",
            "#aaaoororr#",
            "#roooorrss#",
            ".#rrssssr#.",
            "..#######..");
    }

    private static void Fixtures()
    {
        // Fragmentos de las dos traviesas y el herraje de la barricada.
        ObjectSprite("Blockage/1",
            ".##..........##.",
            "#ha#...#....#ao#",
            "#aoo#.#a#..#apr#",
            ".#bmo##r#.#aor#.",
            ".#mgoo##.#hrr#..",
            "..##aor##aor#...",
            "..#r##r##rr##...",
            ".#ao#####ooro#..",
            "#aor#..#rbrra#..",
            "#rr#..#.#gm##r#.",
            ".##..#o#.##..#..",
            "......#.........");

        // Trampas al morir. Tres púas sobre una placa de bronce.
        ObjectSprite("Other/12",
            "......#......",
            ".....#w#.....",
            "..#..#b#..#..",
            ".#w#.#b#.#w#.",
            ".#b#.#bm##b#.",
            ".#bm#wbm#bm#.",
            "#wbm#bmv#bm#.",
            "#bmv#bmv#bmv#",
            "#mvv#vvv#mvv#",
            "#ddddddddddd#",
            "#ygppgggppgg#",
            "#prrrooorrrp#",
            ".###########.");

        // Acceso al siguiente piso. El centro queda libre para los iconos
        // de cerradura que añade LevelExitDoor.
        ObjectSprite("Trapdoors/1",
            "..#############..",
            ".#bbbmbbbbmbbbm#.",
            "#bvvvvmvvvmvvvvm#",
            "#m#############v#",
            "#v#aaoaoooaoor#v#",
            "#v#gpmssossmpg#v#",
            "#m#mvvsrooovvm#m#",
            "#v#aoroororoar#v#",
            "#v#oosorrorsor#v#",
            "#v#aosoororoar#v#",
            "#m#pasttssttap#m#",
            "#v#gvvtcctvvvg#v#",
            "#v#rsssttssssr#v#",
            "#v#############v#",
            "#mvvvvmvvvmvvvvv#",
            ".#ddddddddddddd#.",
            "..#############..");
    }
}
