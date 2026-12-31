using System.Collections.Generic;
using UnityEngine;
using InkCanvas = BalanceBookArt.Canvas;

/// <summary>Miniaturas y lámina del manual. Las fichas de inventario usan el
/// mismo dibujo que el HUD. El fondo se pinta una vez sin consumir el azar de la partida.</summary>
internal static class CatManualArt
{
    private static Sprite library, familiar, compass, coins, shelf, back, next, crate;
    // Algunas habilidades generan una textura al pedir el icono de reserva.
    // Las páginas se reconstruyen con cada cambio de capítulo.
    private static readonly Dictionary<SpecialAbilityType, Sprite> abilities =
        new Dictionary<SpecialAbilityType, Sprite>();

    internal static Sprite Ability(SpecialAbilityType type)
    {
        if (!abilities.TryGetValue(type, out Sprite sprite) || sprite == null)
            abilities[type] = sprite = AbilityHudArt.Get(type, 32);
        return sprite;
    }

    internal static Sprite Crate => crate ?? (crate = AbilityHudArt.Render("Cajón", new[]
    {
        "................",".oooooooooooooo.",".oiaaaaaaaaaa9o.",".oa76666666679o.",
        ".o77a756557a77o.",".o767a7567a767o.",".o7657a77a7557o.",".o76657a976657o.",
        ".o766579976657o.",".o7657a77a7557o.",".o767a7567a767o.",".o77a756557a77o.",
        ".o766666666667o.",".o998888888899o.",".oooooooooooooo.","................"
    }));
    internal static Sprite Library => library != null ? library : (library = PaintLibrary());
    internal static Sprite Familiar => familiar != null ? familiar : (familiar = PaintCat());
    internal static Sprite Compass => compass ?? (compass = AbilityHudArt.Render("Brújula", new[]
    {
        ".......oo.......", "......oiao......", "....oooa9ooo....", "...oiaa99997o...",
        "..oa97oooo798o..", "..oa7oKIKwo78o..", ".oa7oIIIwtoK78o.", "oiaoKKKatroKK79o",
        "o99oKKon9KKKK78o", ".o97oonbIIIK78o.", "..o97obKKKo78o..", "..o87KooooK78o..",
        "...o89999987o...", "....ooo78ooo....", "......o8ao......", ".......oo......."
    }));
    internal static Sprite Coins => coins ?? (coins = AbilityHudArt.Render("Energía", new[]
    {
        "................","................","........oooooo..",".......oiaaaa9o.",
        ".......o998887o.",".......oi999a9o.","..oooooo988887o.",".oiaaaw9oaaa99o.",
        "o9a9999a9o8887o.","o89988987oa999o.","oi999aa97o8877o.","o88999887o9999o.",
        "oa99aa997o7776o.","o78888886ooooo..",".ooooooo........","................"
    }));
    internal static Sprite Shelf => shelf ?? (shelf = AbilityHudArt.Render("Estante", new[]
    {
        "..oooooooooooo..",".o7iaaaaaaaaa7o.",".o667777777766o.",".o7oartobopKo7o.",
        ".o7o9rKcbopqo7o.",".o7o9rKcboPpo7o.",".oa7aaaaaaaa79o.",".o666666666666o.",
        ".o7oKgnKo9tKo7o.",".o7ohGnbK9rro7o.",".o7ogGcbKoRro7o.",".oa7aaaaaaaa79o.",
        ".o666777777766o.",".o76oooooooo67o.",".ooo........ooo.","................"
    }));
    internal static Sprite Arrow(bool left)
    {
        if (left) return back ?? (back = AbilityHudArt.Render("Volver", new[]
        {
            "....oo..", "...oiao.", "..oiao..", ".oiao...", ".o99o...", "..o89o..", "...o88o.", "....oo.."
        }));
        return next ?? (next = AbilityHudArt.Render("Abrir", new[]
        {
            "..oo....", ".oaio...", "..oaio..", "...oaio.", "...o99o.", "..o98o..", ".o88o...", "..oo...."
        }));
    }

    private static Sprite PaintCat()
    {
        // Silueta negra de ojos dorados. Las dos alas tienen un borde frío
        // y comparten un único contorno eléctrico, como las del compañero.
        string[] left = FamiliarRows;
        return Assemble(left, 1f, "GuíaAlada");
    }

    private static readonly string[] FamiliarRows =
        {
            "........................", "................k.......", "...............kJk......",
            "....n..........kJIk.....", "..nncnnn.......kJNIk....", ".ncbbbcjn......kJJOIkkkk",
            ".nbjccbBcn....kIIJJJKJJJ", ".jcBJcbBcbn...kIJJKJKJKJ", "..ncBBcbBcbn.kJJKJJJKJKJ",
            "..jnccBcbBcbnkKKiaKKKKKK", "....jnccBcbBnkJK99KKKKKK", "......jnnccBnkKKKKKKKKKx",
            "...jnnccbbcnkkJKKKKKKKKK", "..ncbbBBcnn.kIJJKKKKJJJJ", "..nbBBccn..kIJJKKKKKJJJJ",
            "...nccjn..kIIJJKKKKKK799", "....nn...kIIJJKKKKKKKKa9", ".........kIJJKKKJKKKKKKK",
            ".........kJJKKKJKKKKKKKK", "..........kKKKKKKKKKKKKK", "...........kKKKJKKKKKKJJ",
            "............kkkJJkkkkkkJ", "...............kk......k", "........................"
        };

    // ====================== Y LAS ALAS ALETEAN ======================
    //
    // Reporte: "cuando se gire la ruleta el gato debe animar sus alas también:
    // actualmente solo se mueve hacia arriba y hacia abajo lo que no da buen
    // feeling pues parece que no está usando sus alas para flotar".
    //
    // Y era cierto: la ruleta le movía la Y y nada más, así que el gato subía
    // y bajaba con las alas clavadas — un adorno, no un vuelo.
    //
    // ====================== NO SE REDIBUJAN: SE PLIEGAN ======================
    //
    // Dibujar cuatro alas nuevas a mano sería cuatro oportunidades de que una
    // no case con las otras. En vez de eso se pliega la que ya hay: las plumas
    // se acercan al cuerpo y vuelven, que es LO MISMO que hacen las alas de
    // verdad del juego (ver `CatElectricWings`, donde `span` va de 1 a 0,65
    // siguiendo un coseno). Mismo gesto, mismo recorrido, una sola fuente.
    //
    // Se puede separar por columnas porque el dibujo lo permite: en la mitad
    // izquierda el ala ocupa las columnas 1 a 12 —los azules `n c b B j`— y el
    // cuerpo empieza en la 13. El espejado arma la otra mitad sola.

    /// <summary>Cuántas posturas tiene el aleteo. Seis alcanzan: a la
    /// velocidad a la que la ruleta las pasa, más cuadros no se distinguen y
    /// menos se leen como un parpadeo.</summary>
    internal const int FlapFrames = 6;

    private static readonly Sprite[] flaps = new Sprite[FlapFrames];

    /// <summary>Una postura del aleteo. El cuadro se repite solo.</summary>
    internal static Sprite FamiliarFlap(int frame)
    {
        int i = ((frame % FlapFrames) + FlapFrames) % FlapFrames;
        if (flaps[i] != null) return flaps[i];

        // El mismo coseno que las alas del juego: lento en los extremos del
        // recorrido y rápido en el medio, que es como bate un ala de verdad.
        float folded = 0.5f - 0.5f * Mathf.Cos(i / (float)FlapFrames * 2f * Mathf.PI);

        return flaps[i] = Assemble(FamiliarRows, Mathf.Lerp(1f, 0.65f, folded),
            "GuíaAlada_" + i);
    }

    /// <summary>Los colores del ala. El resto del dibujo —cuerpo, contorno y
    /// ojos— se queda donde está.</summary>
    private const string WingInk = "ncbBj";

    private static Sprite Assemble(string[] left, float span, string name)
    {
        string[] rows = new string[left.Length];
        for (int i = 0; i < left.Length; i++)
        {
            string half = span >= 0.999f ? left[i] : Fold(left[i], span);
            char[] mirrored = half.ToCharArray();
            System.Array.Reverse(mirrored);
            rows[i] = half + new string(mirrored);
        }
        return AbilityHudArt.Render(name, rows);
    }

    /// <summary>Acerca las plumas de una fila al cuerpo.
    ///
    /// EL ANCLA ES EL BORDE INTERIOR, no el centro del ala: el ala está pegada
    /// al lomo y lo que se mueve es la punta. Plegando desde el medio, el ala
    /// se despegaría del cuerpo y dejaría un hueco entre los dos.
    ///
    /// Y DESPUES SE TAPAN LOS AGUJEROS: al juntar columnas, dos plumas caen en
    /// el mismo sitio y la de atrás se pierde, lo que abre huecos de un pixel
    /// en mitad del ala. Rellenarlos con el vecino deja la silueta entera, que
    /// a este tamaño es lo único que se ve.</summary>
    private static string Fold(string row, float span)
    {
        int first = -1, last = -1;
        for (int i = 0; i < row.Length; i++)
        {
            if (WingInk.IndexOf(row[i]) < 0) continue;
            if (first < 0) first = i;
            last = i;
        }

        if (first < 0) return row;

        char[] result = row.ToCharArray();
        for (int i = first; i <= last; i++)
            if (WingInk.IndexOf(row[i]) >= 0) result[i] = '.';

        int anchor = last + 1;
        for (int i = first; i <= last; i++)
        {
            if (WingInk.IndexOf(row[i]) < 0) continue;

            int moved = Mathf.RoundToInt(anchor - (anchor - i) * span);
            if (moved >= 0 && moved < result.Length && result[moved] == '.')
                result[moved] = row[i];
        }

        // Los agujeros que dejó el apretón.
        for (int i = first + 1; i < last; i++)
        {
            if (result[i] != '.') continue;
            if (WingInk.IndexOf(result[i - 1]) < 0) continue;
            if (i + 1 >= result.Length || WingInk.IndexOf(result[i + 1]) < 0) continue;

            result[i] = result[i - 1];
        }

        return new string(result);
    }

    private static Sprite PaintLibrary()
    {
        const int w = 208, h = 78, ink = 0x100e20;
        var p = new InkCanvas(w, h);
        var rng = new System.Random(162);
        int[] sky = { 0x13152e, 0x191e3f, 0x22284d, 0x30335e, 0x424471, 0x69527a, 0xb16b76 };
        int[] leather = { 0x953d3e, 0x665483, 0x216071, 0x8b5332, 0x34577d, 0x663452 };
        for (int y = 0; y < h; y++) p.Box(0, y, w, 1, sky[Mathf.Min(6, y / 9)]);
        for (int i = 0; i < 92; i++)
        {
            int x = rng.Next(42, 166), y = rng.Next(6, 53);
            if (i % 13 == 0)
            {
                p.Box(x - 1, y, 3, 1, 0x717fb0);
                p.Box(x, y - 1, 1, 3, 0x717fb0);
            }
            p.Point(x, y, i % 5 == 0 ? 0xffe69c : 0xb7ccff);
        }
        for (int x = 37; x < 171; x++)
        {
            int d = Mathf.Min(Mathf.Abs(59-x), Mathf.Abs(151-x));
            int y = 37 + Mathf.Min(d, 19) + rng.Next(3);
            p.Box(x, y, 1, 68-y, 0x303159);
            if (d < 6) p.Box(x, y, 1, rng.Next(1, 4), 0x8698bc);
            int ridge = 51 + (x * 7 % 9) / 2 + rng.Next(5);
            p.Box(x, ridge, 1, 65-ridge, 0x1c1b39);
        }

        for (int side = 0; side <= 1; side++)
        {
            int x0 = side == 0 ? 3 : 167;
            p.Box(x0, 2, 38, 65, ink);
            for (int row = 0; row < 3; row++)
            {
                int y = 20 + row * 20;
                for (int x = x0 + 2; x < x0 + 34;)
                {
                    int width = rng.Next(3, 6), height = rng.Next(9, 16);
                    p.Box(x, y - height, width, height, leather[rng.Next(leather.Length)]);
                    p.Box(x, y - height, 1, height, 0x402136);
                    p.Box(x + 1, y - height + 2, width - 1, 1, 0xce9256);
                    p.Box(x + 1, y - 3, width - 1, 1, 0x9b694a);
                    x += width + 1;
                }
                p.Box(x0, y, 38, 3, 0x4f2e38);
                p.Box(x0, y, 38, 1, 0x9b6248);
            }
            int edge = side == 0 ? 41 : 166;
            int dir = side == 0 ? 1 : -1;
            for (int u = 0; u < 63; u++)
            {
                int y = u < 5 ? 66 : 4 + (62-u) * (62-u) / 142;
                p.Box(edge + dir * u, 0, 1, y, ink);
                p.Point(edge + dir * u, y - 1, 0x83513f);
                p.Point(edge + dir * u, y - 3, 0xcf8845);
            }
            for (int i = 0; i < 3; i++)
            {
                int x = edge + dir * (13 + i * 5), y = i == 1 ? 47 : 52;
                p.Box(x - 2, y, 5, 66 - y, ink);
                p.Box(x - 1, y, 3, 64 - y, 0xc58654);
                p.Box(x - 1, y, 1, 64 - y, 0xffebad);
                p.Box(x - 1, y - 5, 3, 4, 0xea662f);
                p.Box(x, y - 7, 1, 6, 0xffcb57);
                p.Point(x, y - 3, 0xfff6cf);
            }
        }
        p.Box(0, 65, w, 13, 0x432534);
        p.Box(0, 65, w, 1, 0xa66545);
        for (int i = 0; i < 40; i++) p.Box(rng.Next(5, 194), rng.Next(66, 72), rng.Next(2, 8), 1, 0x66373b);
        for (int x = -23; x < 24; x++)
        {
            int y = 58 + Mathf.Abs(Mathf.Abs(x) - 13) / 4;
            p.Box(104 + x, y, 1, 12, ink);
            p.Box(104 + x, y + 1, 1, 7, 0xffe6ad);
            p.Box(104 + x, y + 8, 1, 2, 0xbf8c54);
            p.Point(104 + x, y + 10, 0x8a3b37);
            if (Mathf.Abs(x) < 20 && Mathf.Abs(x) > 4)
                for (int dy = 3; dy <= 6; dy += 2) p.Point(104 + x, y + dy, 0xb08059);
        }
        p.Box(103, 61, 2, 12, 0x965c39);
        p.Box(115, 63, 3, 9, 0xa4233d);
        p.Frame(0, 2, ink, ink);
        p.Frame(1, 3, 0xd99348, 0x714034);
        p.Frame(2, 3, 0x673940, 0xffcc74);
        foreach (int x in new[] { 5, w - 6 })
        foreach (int y in new[] { 5, h - 6 }) p.Gem(x, y, 5);
        return p.Finish("BibliotecaDeLaTorre");
    }
}
