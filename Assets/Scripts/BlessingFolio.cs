using UnityEngine;
using Page = BalanceBookArt.Canvas;

/// <summary>Las ilustraciones se sortean independientemente de la mejora temporal.</summary>
internal static class BlessingFolio
{
    private const int Ink = 0x240f27, Plum = 0x50213c, Wine = 0x952950, Red = 0xd64872,
        Pink = 0xff82a5, Rose = 0xffbacb, Silk = 0xffebdc, Gold = 0xffbf54, Beam = 0xffed97,
        Bronze = 0xaa5834, Jade = 0x4eb69f, Pine = 0x23536a, Sky = 0x93efdb;

    private static readonly Sprite[] gems = new Sprite[3];
    private static Sprite frame, timeBar;
    internal static Sprite TimeBar
    {
        get
        {
            if (timeBar != null) return timeBar;
            Page p = new Page(106,13);
            p.Box(0,0,106,13,Ink);
            p.Frame(0,2,Gold,Bronze);
            p.Box(2,2,102,9,Wine);
            p.Box(2,2,102,6,Red);
            p.Box(2,3,102,4,Pink);
            p.Box(2,3,102,1,Rose);
            for (int x=6; x<102; x+=14)
                p.Line(x,7,x+4,3,Rose);
            return timeBar = p.Finish("RelojDeBendicion");
        }
    }
    internal static int Count => scenes.Length;
    internal static Sprite Frame => frame != null ? frame : (frame = PaintFrame());

    private static readonly string[,] Texts =
    {
        { "Pluma de esperanza", "Feather of Hope", "La esperanza es esa cosa con plumas.", "Hope is the thing with feathers." },
        { "La pequeña vela", "The Little Candle", "Así brilla una buena acción en un mundo travieso.", "So shines a good deed in a naughty world." },
        { "La vela entre tormentas", "Sail Through the Storm", "No temo a las tormentas, porque estoy aprendiendo a navegar mi barco.", "I'm not afraid of storms, for I'm learning how to sail my ship." },
        { "Un nuevo día", "A New Day", "Mañana es un día nuevo, todavía sin errores.", "Tomorrow is a new day with no mistakes in it yet." },
        { "Cuida una rosa", "Tend a Rose", "Donde cuidas una rosa, muchacho, no puede crecer un cardo.", "Where you tend a rose, my lad, a thistle cannot grow." },
        { "Amistad pequeña", "A Little Friend", "Los amigos pequeños pueden resultar grandes amigos.", "Little friends may prove great friends." },
        { "El don de la libertad", "The Gift of Freedom", "La libertad, Sancho, es uno de los más preciosos dones que a los hombres dieron los cielos.", "Freedom, Sancho, is one of the most precious gifts heaven gave to humankind." },
        { "Estrella de Margarita", "Margarita's Star", "Pues ya tiene el prendedor, en que lucen, con la estrella, verso, perla, pluma y flor.", "Now she has her brooch, where verse, pearl, feather and flower shine beside the star." },

        // Láminas 9 a 16
        //
        // Cada una es una lectura de un texto viejo —el Tao, Tagore, Gibran,
        // el Dhammapada, San Juan de la Cruz, el Gita, Eclesiastes, Marco
        // Aurelio— dicha en una linea. La mejora que dan sigue siendo al azar:
        // la carta es lo que te queda, no lo que te toco.
        { "El cuenco de la luna", "The Moon's Bowl", "La noche que dejaste el cuenco vacío, la luna bajó a beber.", "The night you left the bowl empty, the moon came down to drink." },
        { "La puerta de regreso", "The Door Back Home", "Después de llamar a mil puertas, reconocí la mía por los rasguños del otro lado.", "After knocking on a thousand doors, I knew mine by the scratching on the other side." },
        { "La melodía de la herida", "The Wound's Melody", "Por la herida del árbol salió la primera nota del laúd.", "From the wound in the tree came the first note of the lute." },
        { "El loto del abismo", "Lotus of the Abyss", "Con todo lo que arrojaron al fondo, el loto construyó su camino hacia el sol.", "From all they cast into the depths, the lotus built a path to the sun." },
        { "La antorcha invisible", "The Unseen Torch", "Se apagó la última antorcha. Por fin pude ver la luz que venía conmigo.", "The last torch went out. At last I saw the light I'd carried all along." },
        { "El secreto de la primavera", "Spring's Secret", "A ti te toca sembrar. Deja que la primavera guarde su secreto.", "Yours is the sowing. Let spring keep its secret." },
        { "La tercera hebra", "The Third Strand", "Vi dos hilos en nuestro lazo. Al acercar el oído, el tercero ronroneaba.", "I saw two strands in our bond. When I leaned in, a third was purring." },
        { "El primer peldaño", "The First Step", "La torre comenzó con aquella piedra que no te dejaba pasar.", "The tower began with the very stone that blocked your path." },

        // Láminas 17 a 36. Los índices existentes conservan su ilustración.
        { "La colmena del corazón", "The Hive Within", "Mientras dormías, las abejas de tu pecho hicieron miel con las penas de ayer.", "While you slept, the bees in your heart turned yesterday's sorrows into honey." },
        { "La estrella diminuta", "The Tiny Star", "Una estrella bajó a hacerte compañía. Para caber en tu mano se hizo luciérnaga.", "A star came down to keep you company. To fit in your hand, it became a firefly." },
        { "El mapa de los abrazos", "A Map of Hugs", "Donde el conejo perdió el terciopelo, todavía se le notan los abrazos.", "Where the rabbit's velvet wore away, you can still see every hug." },
        { "El oro del príncipe", "The Prince's Gold", "El oro que le faltaba al príncipe apareció en las mejillas de los niños.", "The gold that vanished from the prince turned up in the children's cheeks." },
        { "El jardín que esperaba", "The Waiting Garden", "Me agaché a escuchar a un pájaro y encontré la llave de un jardín que me esperaba.", "I knelt to hear a bird and found the key to a garden that was waiting for me." },
        { "El idioma del agua", "The Language of Water", "En una mano me cayó el agua. En la otra, alguien me escribió su nombre.", "Water fell into one hand. In the other, someone spelled its name." },
        { "El plato del lobo", "A Place for the Wolf", "El pueblo dejó de contar los colmillos del lobo cuando empezó a contar su plato en la mesa.", "The village stopped counting the wolf's teeth when it set a place for him at the table." },
        { "Los zapatos viajeros", "The Traveling Shoes", "Aquella tarde, mis zapatos dieron sus primeros pasos en otros pies.", "That afternoon, my shoes took their first steps on someone else's feet." },
        { "El reino de la almohada", "The Pillow Kingdom", "El día que no pude levantarme de la cama, las montañas vinieron a verme.", "The day I couldn't get out of bed, the mountains came to visit me." },
        { "El país del recuerdo", "The Land of Memory", "Cada vez que pronuncias mi nombre, despierto un ratito y vuelvo a ronronear.", "Every time you say my name, I wake for a little while and purr again." },
        { "El descanso del arquero", "The Archer's Rest", "Le aflojé la cuerda al arco y, sin saber cómo, también se me deshizo un nudo en el pecho.", "I loosened my bowstring and somehow a knot in my chest came undone too." },
        { "La orilla más pequeña", "The Tiniest Shore", "Para la paloma era una ramita. Para la hormiga, una orilla en mitad del río.", "To the dove it was a twig. To the ant, a shore in the middle of the river." },
        { "La canción dormida", "The Sleeping Song", "Pasaron cien inviernos. Bastó una caricia para que el arpa recordara su voz.", "A hundred winters passed. One gentle touch and the harp remembered its voice." },
        { "La sopa de los vecinos", "A Village of Spoons", "Puse tres piedras a hervir. Cuando volví con mi cuchara, ya éramos todo el pueblo.", "I put three stones on to boil. By the time I brought my spoon, the whole village was there." },
        { "Las alas de la risa", "Wings of Laughter", "Se te escapó una carcajada. Todavía nacen hadas donde cayó.", "A laugh slipped out of you. Fairies are still being born where it landed." },
        { "El guardián del verano", "Summer's Keeper", "Al verano se le olvidó una canción. El grillo la guardó para el invierno.", "Summer left a song behind. The cricket saved it for winter." },
        { "Dos tironcitos", "Two Little Tugs", "Cuando dudé en el laberinto, sentí dos tironcitos del otro lado del hilo.", "When I faltered in the maze, I felt two little tugs at the other end of the thread." },
        { "Las tres respuestas", "Three Answers", "Salí a buscar tres respuestas. Volví con tierra en las manos y un enemigo que ahora me llama amigo.", "I went looking for three answers. I came home with muddy hands and an enemy who calls me friend." },
        { "Las mil lunas", "A Thousand Moons", "Se me rompió el espejo. Corrí a salvar la luna y la encontré entera en cada pedacito.", "My mirror broke. I rushed to save the moon and found her whole in every shard." },
        { "La memoria del corazón", "The Heart Remembers", "Veinte años cambiaron mi cara y mi voz. En la puerta, una colita empezó a barrer el polvo.", "Twenty years changed my face and voice. At the door, a little tail began to sweep the dust." },
    };

    // Declarar la caché después del catálogo para que ya esté inicializado.
    private static readonly Sprite[] scenes = new Sprite[Texts.GetLength(0)];
    internal static string Title(int index) => Texts[index, GameLanguage.IsEnglish ? 1 : 0];
    internal static string Quote(int index) => Texts[index, GameLanguage.IsEnglish ? 3 : 2];

    internal static Sprite Illustration(int index)
    {
        if (scenes[index] != null) return scenes[index];
        Page p = new Page(66, 32);
        for (int y = 0; y < 32; ++y)
        for (int x = 0; x < 66; ++x)
        {
            int d = (x - 32) * (x - 32) + (y - 18) * (y - 18);
            p.Point(x, y, d < 172 ? 0xa64065 : d < 298 ? 0x773057 : d < 555 ? 0x532046 : 0x341934);
        }
        var stars = new System.Random(228 + index);
        for (int i = 0; i < 45; i++)
            p.Point(stars.Next(2, 64), stars.Next(1, 31), i % 4 == 0 ? Gold : 0xba5f83);
        for (int i = 0; i < 2; i++)
        {
            int s = i == 0 ? 1 : -1, start = i * 65;
            p.Box(start, 0, 1, 32, Bronze);
            for (int n = 0; n < 3; n++)
            {
                p.Line(start + s * 2, 8 + n * 8, start + s * 6, 4 + n * 8, Bronze);
                p.Line(start + s * 6, 4 + n * 8, start + s * 2, n * 8, Gold);
                p.Point(start + s * 3, 4 + n * 8, Rose);
            }
            Spark(p, start + s * 12, 10 + i * 9);
        }
        switch (index)
        {
            case 0: Feather(p); break;
            case 1: Candle(p); break;
            case 2: Sail(p); break;
            case 3: Dawn(p); break;
            case 4: Flower(p); break;
            case 5: Friend(p); break;
            case 6: FreeBird(p); break;
            case 7: Brooch(p); break;

            default:
                if (index < 16) NewLight.Paint(p, index);
                else HeartDeck.Paint(p, index);
                break;
        }
        return scenes[index] = p.Finish("Bendicion_" + index);
    }

    private static Sprite PaintFrame()
    {
        Page p = new Page(76,116);
        for (int i = 0; i < 76; i++)
        {
            int y = Mathf.Max(0, 6 - Mathf.Min(i, 75-i));
            p.Box(i,y,1,116-2*y,Ink);
        }
        p.Frame(1,5,Gold,Bronze);
        p.Frame(2,5,Plum,Ink);
        p.Frame(3,4,Rose,Wine);
        p.Box(4,5,68,106,Plum);
        p.Box(5,5,66,7,0x691f45);
        p.Box(5,12,66,1,Bronze);
        p.Box(4,45,68,1,Gold);
        p.Box(5,46,66,12,0x6e2144);
        p.Box(5,58,66,1,Gold);
        p.Box(5,59,66,31,0xffdacc);
        p.Box(5,59,66,1,0xffb9bd);
        p.Box(5,89,66,1,0xe99198);
        p.Box(5,90,66,1,Bronze);
        p.Box(5,91,66,20,0x30152d);
        for (int i = 0; i < 2; i++)
        {
            int x = i == 0 ? 5 : 70, sign = i == 0 ? 1 : -1;
            p.Gem(x,5,4);
            p.Gem(x,110,4);
            p.Gem(x,45,3);
            p.Line(x,64,x+sign*4,60,0xc36676);
            p.Line(x,84,x+sign*4,88,0xc36676);
            p.Point(x+sign*2,64,0xc36676);
            p.Point(x+sign*2,84,0xc36676);
            p.Box(x+sign*5,8,1,1,Beam);
            p.Box(x+sign*7,8,1,1,Pink);
        }
        return p.Finish("FiligranaDeBendicion");
    }

    // El destello de las gemas prestadas se distingue incluso a escala de HUD.
    internal static Sprite Pip(int kind)
    {
        if (gems[kind] != null) return gems[kind];
        Page p = new Page(9,11);
        p.Box(1,1,7,9,Ink);
        p.Box(2,0,5,11,Ink);
        p.Box(2,1,5,9,kind == 2 ? Bronze : kind == 1 ? Wine : 0x8b5470);
        p.Box(1,2,7,7,kind == 2 ? Bronze : kind == 1 ? Wine : 0x8b5470);
        p.Box(2,2,5,7,kind == 2 ? Gold : kind == 1 ? Pink : Ink);
        if (kind != 0)
        {
            p.Box(2,2,5,2,kind == 2 ? Beam : Rose);
            p.Box(3,2,2,1,Silk);
            p.Box(2,4,1,3,kind == 2 ? Beam : Rose);
        }
        return gems[kind] = p.Finish("Engaste_" + kind);
    }

    private static void Spark(Page p, int x, int y)
    {
        p.Box(x-2,y,5,1,Gold);
        p.Box(x,y-3,1,7,Gold);
        p.Box(x-1,y-1,3,3,Beam);
        p.Point(x,y,Silk);
    }

    private static void Feather(Page p)
    {
        // Dibujar primero el borde completo evita que una fila tape las barbas de la anterior.
        for (int pass = 0; pass < 2; ++pass)
        for (int i = 0; i < 20; ++i)
        {
            int x = 44-i, y = 4+i;
            int left = Mathf.Min(9, Mathf.Min(1+i*2, 21-i));
            int right = Mathf.Min(6, Mathf.Min(i+1, 20-i));
            if (i == 8 || i == 14) left -= 4;
            if (i == 10 || i == 16) right -= 3;
            if (pass == 0) { p.Box(x-left-1,y-1,left+right+3,3,Ink); continue; }
            p.Box(x-left,y,left,1,i<7 ? Rose : Pink);
            p.Box(x,y,right+1,1,i<7 ? Pink : Red);
            p.Point(x-left,y,Silk);
            p.Point(x+right,y,Wine);
        }
        for (int i = 0; i < 4; i++)
        {
            p.Line(33-4*i,8+4*i,37-4*i,10+4*i,Rose);
            p.Line(44-4*i,9+4*i,38-4*i,11+4*i,Wine);
        }
        p.Line(20,28,43,5,Bronze);
        p.Line(20,27,43,4,Beam);
        p.Line(23,25,20,26,Silk);
        Spark(p,19,27); Spark(p,48,15);
    }

    private static void Candle(Page p)
    {
        p.Oval(32,27,13,4,Ink); p.Oval(32,26,11,3,Bronze); p.Oval(32,25,10,2,Gold);
        p.Box(26,13,13,14,Ink); p.Box(27,14,11,12,Red); p.Box(27,14,7,12,Pink);
        p.Box(28,15,2,10,Rose); p.Box(27,14,11,2,Silk);
        p.Box(31,15,2,5,Rose); p.Point(31,19,Silk); p.Box(35,15,2,3,Rose);
        p.Oval(32,9,4,5,Wine); p.Oval(32,9,3,4,Gold);
        p.Line(32,7,34,2,Gold); p.Line(31,7,33,3,Beam);
        p.Oval(32,10,2,3,Beam); p.Box(32,8,1,4,Silk); p.Box(32,12,1,3,Ink);
        Spark(p,21,11); Spark(p,42,6); Spark(p,46,22);
    }

    private static void Sail(Page p)
    {
        p.Box(32,3,2,21,Ink); p.Box(32,2,1,21,Gold);
        p.Box(33,3,6,2,Red); p.Point(39,3,Pink);
        for (int i = 0; i < 15; i++)
        {
            int x = 31-i*4/5;
            p.Box(x,5+i,32-x,1,Ink); p.Box(x+1,5+i,31-x,1,i<12 ? Pink : Wine);
            p.Line(x+1,5+i,x+2,5+i,Rose);
            if (i>4) p.Box(34,5+i,i-4,1,i<13 ? Silk : Pink);
        }
        p.Box(16,21,34,2,Ink); p.Box(17,21,31,1,Beam);
        p.Box(19,22,27,2,Gold); p.Box(21,24,23,3,Bronze);
        for (int x=24;x<43;x+=5) p.Box(x,23,2,2,Ink);
        for (int x=1;x<65;x++)
        {
            int y=25+Mathf.Abs(x%10-5)/2;
            p.Box(x,y,1,7,Pine); p.Point(x,y,Jade);
            p.Point(x,y+3,Sky); if (x%10<3) p.Point(x,y-1,Silk);
        }
        Spark(p,45,8);
    }

    private static void Dawn(Page p)
    {
        for (int i=0;i<=10;i++)
        {
            float a = i*Mathf.PI/10f;
            int u=(int)(Mathf.Cos(a)*14),v=(int)(Mathf.Sin(a)*14);
            p.Line(33+u,17-v,33+u/2,17-v/2,Gold);
        }
        p.Oval(33,17,10,10,Beam); p.Oval(33,17,9,9,Pink); p.Oval(33,17,7,7,Rose);
        p.Box(22,14,9,1,Silk); p.Box(36,11,9,1,Silk);
        for(int x=1;x<65;x++)
        {
            int y=13+Mathf.Abs(x-(x<32 ? 13 : 52))/3;
            p.Box(x,y,1,20,0x543052); p.Point(x,y,Pink);
            int h=18+Mathf.Abs(x-(x<32 ? 7 : 58))/4;
            p.Box(x,h,1,18,Pine); p.Point(x,h,Jade);
        }
        for(int y=0;y<12;y++)
            p.Box(32+Mathf.RoundToInt(Mathf.Sin(y*0.52f)*4)-y/4,20+y,1+y/2,1,y<8 ? Beam : Gold);
    }

    private static void Flower(Page p)
    {
        p.Box(31,12,3,18,Pine); p.Box(32,15,1,14,Jade);
        for(int i=0;i<10;i++)
        {
            int h = Mathf.Min(i+1,10-i);
            p.Box(21+i,18+i/2,1,h,Jade); p.Point(21+i,18+i/2,Sky);
            p.Box(43-i,20+i/2,1,h,Jade); p.Point(43-i,20+i/2,Sky);
        }
        p.Oval(32,11,10,9,Ink); p.Oval(32,11,9,8,Wine);
        p.Oval(26,10,5,5,Red); p.Oval(37,9,6,5,Red);
        p.Oval(31,7,6,5,Pink); p.Oval(32,7,4,3,Wine);
        p.Box(30,6,4,1,Rose); p.Point(33,7,Rose);
        p.Line(23,8,33,13,Rose); p.Line(24,10,33,14,Pink);
        p.Line(28,16,41,7,Silk); p.Line(30,16,42,8,Pink); p.Line(31,17,41,10,Red);
        p.Oval(45,22,2,3,Sky); p.Box(45,18,1,5,Sky); p.Point(44,21,Silk);
        Spark(p,19,11);
    }

    private static void Friend(Page p)
    {
        for (int i=0;i<3;i++)
        {
            p.Oval(17+5*i,9-(i%2)*2,2,3,Bronze);
            p.Point(17+5*i,7-(i%2)*2,Gold);
        }
        p.Oval(22,14,5,3,Bronze);
        p.Oval(33,26,16,3,Ink);
        p.Oval(47,21,6,4,Pink); p.Oval(47,21,5,3,Plum);
        p.Box(47,21,7,4,Plum); p.Box(46,24,4,1,Rose);
        p.Oval(37,20,9,7,Ink); p.Oval(37,19,8,6,Red);
        p.Oval(30,18,8,7,Ink); p.Oval(29,18,8,6,Pink);
        p.Oval(28,20,7,3,Rose); p.Box(20,19,3,2,Ink);
        p.Oval(35,12,6,6,Ink); p.Oval(35,12,5,5,Rose); p.Oval(35,12,3,3,Red);
        p.Box(27,16,3,4,Ink); p.Point(28,16,Silk);
        p.Box(27,24,5,2,Rose); p.Box(38,24,5,2,Rose);
        p.Line(9,26,18,23,Gold); p.Line(19,23,21,25,Beam);
        p.Line(22,27,25,29,Beam); p.Line(25,29,36,28,Gold);
        Spark(p,46,6);
    }

    private static void FreeBird(Page p)
    {
        for (int i=0; i<2; i++)
        {
            int x=i==0 ? 14 : 43;
            for (int d=0; d<9; d++)
            {
                int u=x+d, y=5+(i==0 ? d : 8-d)/2;
                p.Box(u,y,1,3,Bronze); p.Point(u,y,Beam);
                p.Box(u,31-y/2,1,2,Gold);
                if(d%4==0) { p.Box(u,y+1,2,26-y,Bronze); p.Box(u,y+1,1,26-y,Gold); }
            }
        }
        p.Oval(33,17,7,4,Wine); p.Oval(33,16,7,4,Pink);
        p.Oval(39,13,4,4,Silk); p.Box(40,12,2,2,Ink); p.Box(43,14,3,1,Gold);
        p.Line(29,17,23,20,Rose); p.Line(29,18,25,21,Pink);
        for (int i=0;i<9;i++)
        {
            p.Box(26+i,4+i/2,1,3+i, i%3==0 ? Rose : Silk);
            p.Box(34+i,18,1,6-i/2, i%3==1 ? Pink : Rose);
        }
        Spark(p,36,5);
    }

    private static void Brooch(Page p)
    {
        for(int i=0;i<11;i++)
        {
            p.Line(40+i,18-i,43+i,18-i,i%3==0 ? Rose : Silk);
            p.Line(41+i,21-i,44+i,21-i,Red);
        }
        p.Line(38,23,54,7,Gold);
        p.Oval(30,15,12,12,Bronze); p.Oval(30,15,11,11,Beam); p.Oval(30,15,10,10,Plum);
        for(int i=0;i<5;i++)
        {
            float a=2*i*Mathf.PI/5f;
            for(int r=0;r<14;r++)
            {
                int x=30+Mathf.RoundToInt(r*Mathf.Sin(a)), y=15-Mathf.RoundToInt(r*Mathf.Cos(a));
                int w=4-r*3/10;
                p.Box(x-w,y-w,2*w+1,2*w+1,Gold);
            }
        }
        p.Oval(30,15,7,7,Wine); p.Oval(30,15,6,6,Red);
        p.Oval(29,14,4,4,Pink); Spark(p,28,13);
        p.Oval(46,24,4,4,Bronze); p.Oval(46,24,3,3,Rose); p.Oval(45,23,2,2,Silk);
        p.Oval(18,24,2,5,Pink); p.Oval(18,24,5,2,Pink); p.Oval(18,24,2,2,Gold);
    }
}
