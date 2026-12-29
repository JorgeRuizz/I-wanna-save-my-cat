using UnityEngine;
using Page = BalanceBookArt.Canvas;

/// <summary>La baraja de las grietas. La escena va sobre el cielo de CurseIconFactory
/// y el sello pequeño de esa misma fábrica identifica el efecto al pie.</summary>
internal static class CurseFolio
{
    private const int Ink = 0x100c20, Night = 0x211630, Slate = 0x3b3155, Steel = 0x685982,
        Edge = 0xb6a2cf, Plum = 0x442060, Hex = 0x7036aa, Violet = 0xa658ef,
        Orchid = 0xe9a0ff, White = 0xffecff, Brass = 0x945138, Amber = 0xf49b43,
        Gold = 0xffdc82, Red = 0xd73a39, Cyan = 0x7adfe1;

    private static readonly Sprite[] scenes = new Sprite[System.Enum.GetValues(typeof(RiftCurseKind)).Length];
    private static Sprite frame, bar, mark;
    internal static Sprite Frame => frame != null ? frame : (frame = PaintFrame());
    internal static Sprite TimeBar => bar != null ? bar : (bar = PaintBar());
    internal static Sprite WaitingMark => mark != null ? mark : (mark = PaintMark());

    internal struct Inscription
    {
        internal readonly string title, story, attribute, value;

        internal Inscription(string title, string story, string attribute, string value)
        {
            this.title = title;
            this.story = story;
            this.attribute = attribute;
            this.value = value;
        }
    }

    internal static string Percent(float factor) => Mathf.RoundToInt(100f * factor) + "%";

    internal static Inscription TextFor(RiftCurseKind kind)
    {
        bool en = GameLanguage.IsEnglish;
        switch (kind)
        {
            case RiftCurseKind.CamaraInvertida:
                return en
                    ? new Inscription("World Upside Down", "The ceiling is under your feet. Your controls still work as usual.", "Camera", "180° turn")
                    : new Inscription("Mundo al revés", "El techo quedó bajo tus pies. Tus controles siguen igual.", "Cámara", "Giro de 180°");
            case RiftCurseKind.ControlesInvertidos:
                return en
                    ? new Inscription("Puppet Strings", "The rift pulls your strings. Move left to walk right.", "Movement", "Reversed")
                    : new Inscription("Hilos de la grieta", "Intentas ir a la izquierda y caminas a la derecha. La grieta tira de tus hilos.", "Movimiento", "Invertido");
            case RiftCurseKind.SinMejoras:
                return en
                    ? new Inscription("Sealed Tome", "Your upgrades lie dormant. They return when the seal breaks.", "Stats", "Base values")
                    : new Inscription("Grimorio sellado", "Tus mejoras duermen bajo el sello. Volverán cuando se rompa.", "Atributos", "Valores base");
            case RiftCurseKind.PasoBorracho:
                return en
                    ? new Inscription("Dizzy Steps", "Your steps veer from side to side. Make small corrections near pits.", "Course", "Unsteady")
                    : new Inscription("Paso incierto", "Tus pasos se desvían de lado a lado. Corrige el rumbo cerca de los huecos.", "Rumbo", "Inestable");
            case RiftCurseKind.Empequenecido:
                string speed = Percent(RiftCurse.SpeedMultiplier);
                return en
                    ? new Inscription("Tiny Wizard", "Even a key towers over you. Your legs are shorter and you walk more slowly.", "Move speed", speed)
                    : new Inscription("Mago diminuto", "Hasta una llave te hace sombra. Tus piernas se acortan y caminas más lento.", "Velocidad", speed);
            case RiftCurseKind.LavaCreciente:
                return en
                    ? new Inscription("Rising Lava", "The pits breathe fire. Dodge the fireballs and keep away from the edges.", "Pits", "Active lava")
                    : new Inscription("Lava creciente", "Los huecos escupen bolas de fuego. Esquívalas y aléjate del borde.", "Huecos", "Lava activa");
            case RiftCurseKind.FantasmasLadrones:
                return en
                    ? new Inscription("Phantom Thieves", "Ghosts steal floor tiles. Step away before the stone vanishes.", "Floor", "Missing tiles")
                    : new Inscription("Fantasmas ladrones", "Los fantasmas roban losetas. Apártate antes de que desaparezca la piedra.", "Suelo", "Nuevos huecos");
            case RiftCurseKind.LenguaDesatada:
                string cost = "-" + Percent(LooseTongueCurse.FractionPerWord);
                return en
                    ? new Inscription("Loose Tongue", "Cursed words slip out. Each costs you health and can hurt nearby allies.", "Per word", cost + " max HP")
                    : new Inscription("Lengua suelta", "Cada palabrota te quita vida y puede herir a tus aliados cercanos.", "Por palabra", cost + " vida máx.");
            case RiftCurseKind.SombraPropia:
                string damage = Percent(ShadowFormCurse.DamageMultiplier);
                return en
                    ? new Inscription("Living Shadow", "You become your own shadow. Upgrade Shadow to strike harder in this form.", "Damage dealt", damage)
                    : new Inscription("Sombra viva", "Te vuelves tu sombra. Sube su nivel para golpear más fuerte en esta forma.", "Daño infligido", damage);
            case RiftCurseKind.Orfeo:
                return en
                    ? new Inscription("Orpheus' Footsteps", "The first time you looked back, something learned the way.", "Retrace steps", "-5% max HP")
                    : new Inscription("Los pasos de Orfeo", "La primera vez que miraste atrás, algo aprendió el camino.", "Al volver", "-5% vida máx.");
            case RiftCurseKind.Midas:
                return en
                    ? new Inscription("The Hunger of Midas", "Even the last crumb gleamed. And the king went to bed hungry.", "Coins", "Sealed")
                    : new Inscription("El hambre de Midas", "Hasta la última migaja brillaba. Y el rey se fue a dormir con hambre.", "Monedas", "Selladas");
            case RiftCurseKind.Delator:
                return en
                    ? new Inscription("The Tell-Tale Heart", "You buried it beneath seven stones. Now the whole tower hears it beat.", "Detection", "Every 4 s")
                    : new Inscription("El corazón delator", "Lo enterraste bajo siete piedras. Ahora toda la torre escucha sus latidos.", "Detección", "Cada 4 s");
            default:
                throw new System.ArgumentOutOfRangeException(nameof(kind));
        }
    }

    private static Sprite PaintFrame()
    {
        Page p = new Page(76,116);
        for (int x = 0; x < 76; ++x)
        {
            int cut = Mathf.Max(0, 6 - Mathf.Min(x,75-x));
            p.Box(x,cut,1,116-2*cut,Ink);
        }
        p.Frame(1,5,Edge,Steel);
        p.Frame(2,5,Slate,Night);
        p.Frame(3,4,Amber,Brass);
        p.Box(4,5,68,106,Night);
        p.Box(5,5,66,7,Plum);
        p.Box(5,12,66,1,Violet);
        p.Box(5,45,66,1,Orchid);
        p.Box(5,46,66,12,0x311942);
        p.Box(5,58,66,1,Amber);
        p.Box(5,59,66,31,0xe1d5ed);
        p.Box(5,59,66,1,Edge);
        p.Box(5,89,66,1,Edge);
        p.Box(5,90,66,1,Brass);
        p.Box(5,91,66,20,0x1e142e);
        p.Box(5,111,66,1,Hex);
        // El sello del efecto encaja en una hornacina a la izquierda.
        p.Box(6,92,18,18,Slate);
        p.Box(7,93,16,16,Night);
        p.Oval(14,100,7,7,0x382151);
        p.Box(26,101,42,1,Plum);
        for (int side=0; side<2; side++)
        {
            int x=side==0 ? 5 : 70, d=side==0 ? 1 : -1;
            for (int j=0; j<2; ++j)
            {
                int y=j==0 ? 5 : 110, v=j==0 ? 1 : -1;
                if (j==0)
                {
                    p.Line(x,y+4,x+8*d,y+4,Brass);
                    p.Line(x+8*d,y+4,x+10*d,y+2,Amber);
                    p.Point(x+12*d,y+3,Gold);
                }
                Jewel(p,x,y);
                int corner=j==0 ? 59 : 89;
                p.Line(x,corner+4*v,x+4*d,corner,Steel);
                p.Point(x+1*d,corner+v,Hex);
            }
            for(int n=0;n<3;n++)
            {
                int y=17+12*n;
                p.Box(x-2*d,y,1,6,Ink);
                p.Point(x-2*d,y+2,Orchid);
                p.Point(x-2*d,y+3,Violet);
            }
        }
        return p.Finish("NaipeDeLaGrieta");
    }

    private static void Jewel(Page p,int x,int y)
    {
        for(int i=-4;i<=4;++i)
        {
            int h=4-Mathf.Abs(i);
            p.Box(x+i,y-h,1,2*h+1,Ink);
            if(h>0) p.Box(x+i,y-h+1,1,2*h-1,i<=0 ? Gold : Brass);
            if(h>1) p.Box(x+i,y-h+2,1,2*h-3,i<0 ? Violet : Hex);
        }
        p.Box(x,y-2,1,3,Orchid);
        p.Point(x-1,y,White);
    }

    private static Sprite PaintMark()
    {
        Page p = new Page(11,11);
        Jewel(p,5,5);
        return p.Finish("MarcaDeGrieta");
    }

    private static Sprite PaintBar()
    {
        Page p = new Page(148,13);
        p.Box(0,0,148,13,Ink);
        p.Frame(0,2,Edge,Steel);
        p.Box(2,2,144,9,Plum);
        p.Box(2,2,144,7,Hex);
        p.Box(2,3,144,4,Violet);
        p.Box(2,3,144,1,Orchid);
        for(int x=6;x<140;x+=15)
        {
            p.Line(x,8,x+5,3,Orchid);
            p.Line(x+3,7,x+7,3,Hex);
            p.Point(x+5,3,White);
        }
        return p.Finish("RelojDeGrieta");
    }

    internal static Sprite Illustration(RiftCurseKind kind)
    {
        int i = (int)kind;
        if (scenes[i] != null) return scenes[i];
        Page p = new Page(66,32);
        // Los huecos transparentes dejan ver las estrellas de la grieta.
        var dust = new System.Random(701+i);
        for (int n=0; n<28; ++n)
            p.Point(dust.Next(2,64),dust.Next(2,30),n%4==0 ? Orchid : Hex);

        switch (kind)
        {
            case RiftCurseKind.CamaraInvertida: Inversion(p); break;
            case RiftCurseKind.ControlesInvertidos: Marionette(p); break;
            case RiftCurseKind.SinMejoras: Grimoire(p); break;
            case RiftCurseKind.PasoBorracho: Labyrinth(p); break;
            case RiftCurseKind.Empequenecido: Key(p); break;
            case RiftCurseKind.LavaCreciente: Eruption(p); break;
            case RiftCurseKind.FantasmasLadrones: Thief(p); break;
            case RiftCurseKind.LenguaDesatada: Outburst(p); break;
            case RiftCurseKind.SombraPropia: Doppelganger(p); break;

            // Las tres nuevas viven en `NewDark`, por el mismo motivo que las
            // bendiciones nuevas viven en `NewLight`.
            default: NewDark.Paint(p, i); break;
        }
        return scenes[i] = p.Finish("Grieta_" + kind);
    }

    private static void Star(Page p,int x,int y,int color)
    {
        p.Box(x-1,y,3,1,color);
        p.Box(x,y-2,1,5,color);
        p.Point(x,y,White);
    }

    private static void Moon(Page p,int x,int y,int radius)
    {
        p.Oval(x,y,radius+2,radius+2,Plum);
        p.Oval(x,y,radius,radius,Hex);
        p.Oval(x,y,radius-1,radius-1,Violet);
        p.Oval(x-1,y-1,radius-2,radius-2,Orchid);
        p.Box(x-radius+1,y-2,2,1,White);
        p.Point(x-radius+2,y-3,White);
    }

    private static void Tile(Page p,int x,int y,int w)
    {
        p.Box(x-1,y-1,w+2,6,Ink);
        p.Box(x,y,w,4,Slate);
        p.Box(x,y,w,2,Steel);
        p.Box(x,y,w-2,1,Edge);
        p.Box(x+1,y+2,1,2,Night);
        p.Point(x+w-2,y+2,Hex);
    }

    private static void Mage(Page p,int x,int y,bool shadow=false)
    {
        // El pelo de oro y la capa del jugador a escala de la carta.
        p.Oval(x,y+5,7,1,Ink);
        p.Box(x-4,y,9,6,Ink);
        p.Box(x-2,y+5,5,1,Slate);
        p.Box(x-5,y+1,11,3,Ink);
        p.Box(x-4,y+1,9,2,shadow ? Plum : Hex);
        p.Box(x-2,y,5,4,shadow ? Night : Plum);
        p.Box(x-2,y+1,5,1,shadow ? Hex : Violet);
        p.Point(x,y+2,shadow ? Orchid : Gold);
        p.Box(x-5,y-5,11,5,Ink);
        p.Box(x-4,y-6,9,7,Ink);
        p.Box(x-3,y-7,7,1,Ink);
        p.Box(x-4,y-4,9,4,shadow ? Ink : Brass);
        p.Box(x-3,y-6,7,3,shadow ? Plum : Amber);
        p.Box(x-2,y-6,4,1,shadow ? Hex : Gold);
        p.Box(x-4,y-5,1,5,shadow ? Hex : Gold);
        p.Box(x+4,y-5,1,5,shadow ? Plum : Amber);
        p.Box(x-3,y-3,7,3,shadow ? Ink : 0x52213a);
        p.Point(x-2,y-2,shadow ? Orchid : Gold);
        p.Point(x+2,y-2,shadow ? Orchid : Gold);
    }

    private static void Spire(Page p,int x,int y,int d)
    {
        p.Box(x-3,d>0 ? 0 : y,7,d>0 ? y : 32-y,Ink);
        p.Box(x-2,d>0 ? 0 : y,4,d>0 ? y : 32-y,Slate);
        p.Box(x-4,y,9,1,Steel);
        for(int h=1;h<=7;++h)
        {
            int w=(8-h)/2;
            p.Box(x-w,y+h*d,2*w+1,1,Ink);
            p.Point(x-w,y+h*d,Violet);
        }
        p.Box(x-1,d>0 ? y-4 : y+2,2,3,Amber);
        p.Point(x-1,y-2*d,Gold);
    }

    // Dos ciudades de torres enfrentadas alrededor del ojo que invierte el mundo.
    private static void Inversion(Page p)
    {
        Moon(p,32,15,12);
        for(int i=0;i<2;++i)
        {
            int d=i==0 ? 1 : -1, x=i*65, y=i*31;
            Spire(p,x+4*d,y+9*d,d);
            Spire(p,x+13*d,y+14*d,d);
            Spire(p,x+21*d,y+5*d,d);
            Star(p,x+12*d,y+5*d,Orchid);
            p.Line(x+3*d,y+24*d,x+15*d,y+24*d,Hex);
            p.Line(x+14*d,y+26*d,x+22*d,y+26*d,Violet);
        }
        for (int dy=-6;dy<=6;++dy)
        {
            int w=14-Mathf.Abs(dy)-dy*dy/5;
            p.Box(32-w,15+dy,2*w+1,1,Ink);
            if (w>=4) p.Box(34-w,15+dy,2*w-3,1,White);
        }
        p.Oval(32,15,5,5,Plum);
        p.Oval(32,15,4,4,Violet);
        p.Oval(32,15,1,5,Ink);
        p.Box(29,13,2,2,White);
        p.Point(34,17,Orchid);
        for(int k=-1;k<=1;k++)
        {
            int x=32+k*6;
            p.Line(x,9+Mathf.Abs(k),x+2*k,6+Mathf.Abs(k),Ink);
            p.Line(x,21-Mathf.Abs(k),x+2*k,24-Mathf.Abs(k),Ink);
        }
    }

    private static void Arrow(Page p,int x,int y,int d,int color,int gleam)
    {
        for(int i=0;i<7;i++)
        {
            p.Box(x-d*i,y-i,1,2*i+1,Ink);
            if(i>1) p.Box(x-d*i,y-i+2,1,2*i-3,color);
            if(i>1) p.Point(x-d*i,y-i+2,gleam);
        }
        int start=d>0 ? x-14 : x+6;
        p.Box(start,y-2,9,5,Ink);
        p.Box(start+1,y-1,8,3,color);
        p.Box(start+1,y-1,8,1,gleam);
    }

    private static void Marionette(Page p)
    {
        p.Oval(32,18,14,12,Plum);
        p.Oval(32,18,11,10,Hex);
        for (int s=-1;s<=1;s+=2)
        {
            int x=32+11*s;
            p.Line(x,4,32-6*s,21,Violet);
            p.Line(x,4,32+5*s,21,Orchid);
            p.Line(x,4,32+17*s,17,Amber);
            Star(p,32+25*s,8,Orchid);
        }
        p.Box(18,2,29,5,Ink);
        p.Box(19,3,27,3,Brass);
        p.Box(19,3,27,1,Gold);
        Jewel(p,32,4);
        Arrow(p,4,19,-1,Violet,White);
        Arrow(p,60,19,1,Amber,Gold);
        Mage(p,32,22);
        p.Box(25,21,2,2,Gold);
        p.Box(38,21,2,2,Gold);
    }

    private static void Grimoire(Page p)
    {
        Moon(p,32,16,13);
        p.Box(18,5,30,23,Ink);
        p.Box(19,6,28,21,Brass);
        p.Box(20,7,26,19,Plum);
        p.Box(20,23,25,3,Edge);
        p.Box(21,24,23,1,Steel);
        p.Box(19,6,4,21,Hex);
        p.Box(20,6,1,21,Violet);
        p.Box(24,8,21,13,Amber);
        p.Box(25,9,19,11,Night);
        p.Box(38,25,4,5,Red);
        p.Point(39,29,Ink);
        p.Line(3,8,63,23,Ink);
        p.Line(3,22,63,7,Ink);
        for(int i=0;i<15;++i)
        {
            int x=3+i*4, y=15+(i-7);
            for(int j=0;j<2;++j)
            {
                int yy=j==0 ? y : 30-y;
                p.Box(x-1,yy-2,7,5,Ink);
                p.Box(x,yy-1,5,3,Steel);
                p.Box(x,yy-1,4,1,Edge);
                p.Box(x+1,yy,3,1,Ink);
                p.Box(x-1,yy,3,1,Edge);
            }
        }
        p.Oval(33,13,5,6,Ink);
        p.Oval(33,13,4,5,Gold);
        p.Oval(33,13,2,3,Plum);
        p.Box(26,12,15,12,Ink);
        p.Box(27,13,13,10,Brass);
        p.Box(28,13,11,8,Amber);
        p.Box(28,13,11,1,Gold);
        p.Oval(33,17,2,2,Ink);
        p.Box(32,17,3,4,Ink);
        Star(p,12,5,Orchid);
        Star(p,54,26,Orchid);
    }

    private static void Labyrinth(Page p)
    {
        // El camino se tuerce hacia la espiral.
        for(int arm=0;arm<3;arm++)
        for(int n=0;n<130;n++)
        {
            float a=arm*2.0944f+n*0.066f;
            float r=1+n*0.113f;
            int x=33+Mathf.RoundToInt(Mathf.Cos(a)*r*1.92f);
            int y=13+Mathf.RoundToInt(Mathf.Sin(a)*r);
            p.Box(x-1,y-1,3,3,Hex);
            p.Point(x,y,n<60 ? White : Orchid);
        }
        Tile(p,30,8,6);
        Tile(p,37,11,8);
        Tile(p,42,15,10);
        Tile(p,31,19,12);
        Tile(p,18,23,14);
        Tile(p,27,28,16);
        Star(p,8,18,Cyan);
        Star(p,50,7,Cyan);
        Star(p,56,25,Cyan);
    }

    private static void Key(Page p)
    {
        Moon(p,27,15,13);
        for(int i=0;i<7;i++) Tile(p,i*10-2,29,9);
        p.Box(7,11,37,9,Ink);
        p.Box(8,12,35,7,Brass);
        p.Box(8,12,36,4,Amber);
        p.Box(9,12,32,1,Gold);
        p.Box(9,18,6,7,Ink);
        p.Box(17,18,5,5,Ink);
        p.Box(10,16,4,8,Brass);
        p.Box(18,17,3,5,Brass);
        p.Box(10,16,2,7,Amber);
        p.Box(18,16,2,5,Amber);
        p.Oval(39,14,11,11,Ink);
        p.Oval(39,14,10,10,Brass);
        p.Oval(39,13,10,9,Amber);
        p.Oval(38,12,9,8,Gold);
        p.Oval(39,14,7,7,Brass);
        p.Oval(39,14,6,6,Ink);
        p.Oval(39,14,5,5,Plum);
        p.Box(25,10,4,11,Ink);
        p.Box(26,11,2,9,Gold);
        Jewel(p,39,14);
        Mage(p,56,22);
        Star(p,11,8,Gold);
        Star(p,55,9,Orchid);
    }

    private static void Eruption(Page p)
    {
        p.Oval(32,24,35,16,0x521d37);
        p.Oval(32,26,28,13,0x942634);
        p.Box(0,21,66,11,Red);
        for(int y=21;y<32;y++)
        for(int x=0;x<66;x++)
        {
            int wave = (x+3*y+x*x/44)%17;
            if(wave<5) p.Point(x,y,0xff6623);
            if(wave==0) p.Point(x,y,Gold);
        }
        for(int i=0;i<4;i++)
        {
            int x=i<2 ? i*9-3 : 49+(i-2)*9;
            int y=i==0 || i==3 ? 17 : 22;
            p.Box(x,y,11,16,Ink);
            Tile(p,x,y,10);
            p.Box(x+2,y+4,1,4,Brass);
            p.Box(x,y,10,1,Amber);
        }
        // Chorros irregulares y gotas separadas, como en los pozos del mapa.
        int[] heights = {5,4,6,12,9,8,5,6,11,15,16,19,20,16,12,9,7,8,6,11,13,9,6,4,5};
        for(int i=0;i<heights.Length;++i)
        {
            int h=heights[i], x=20+i;
            p.Box(x,24-h,1,h,Red);
            p.Box(x,26-h,1,h,0xff7125);
            p.Box(x,25-h*2/3,1,h*2/3,Amber);
            p.Box(x,27-h/2,1,h/2,Gold);
        }
        p.Box(27,5,2,3,Amber);
        p.Box(36,8,2,2,Red);
        p.Point(24,10,Gold);
        p.Point(33,2,Amber);
        p.Point(42,9,Gold);
        for(int i=0;i<3;++i)
        {
            int x=i==0 ? 9 : i==1 ? 49 : 57;
            int y=i==0 ? 9 : i==1 ? 7 : 13;
            int d=i==0 ? 1 : -1;
            p.Line(x,y,x+d*9,y-4,Red);
            p.Line(x,y+2,x+d*7,y-2,Amber);
            p.Oval(x,y,3,3,Red);
            p.Oval(x,y,2,2,Amber);
            p.Point(x-d,y+1,White);
        }
        Star(p,18,15,Gold);
        Star(p,43,8,Gold);
    }

    private static void Thief(Page p)
    {
        Moon(p,41,12,9);
        for(int i=0;i<6;i++)
            if(i!=2 && i!=3) Tile(p,i*12-3,27,11);
        // La cola se pierde entre las losetas que van quedando en el aire.
        p.Oval(26,12,10,10,Ink);
        p.Oval(26,12,9,9,0x5780aa);
        p.Oval(27,11,8,8,Cyan);
        p.Oval(27,10,7,6,0xcafafa);
        for(int n=0;n<19;++n)
        {
            int y=14+n/3, h=(18-n)/2;
            p.Box(25-n,y,1,h+2,Ink);
            p.Box(25-n,y,1,h,0x5780aa);
            p.Box(25-n,y,1,h/2,Cyan);
        }
        p.Box(23,9,3,5,Ink);
        p.Box(30,9,3,5,Ink);
        p.Box(26,14,4,1,Ink);
        p.Point(24,10,White);
        p.Point(31,10,White);
        Tile(p,24,18,18);
        p.Box(25,18,16,1,Orchid);
        p.Oval(26,18,2,2,Cyan);
        p.Oval(38,18,2,2,Cyan);
        p.Box(39,24,2,2,Steel);
        p.Point(33,26,Edge);
        p.Box(29,28,2,3,Slate);
        Star(p,53,14,Cyan);
        Star(p,10,7,Orchid);
    }

    private static void Outburst(Page p)
    {
        Mage(p,14,22);
        p.Box(20,3,36,16,Ink);
        p.Box(17,6,42,10,Ink);
        p.Box(21,4,34,14,Hex);
        p.Box(18,7,40,8,Hex);
        p.Box(22,5,32,12,White);
        p.Box(19,8,38,6,White);
        for(int j=0;j<6;j++) p.Line(22+j,15,19,20,j==5 ? Hex : White);
        p.Oval(26,10,4,4,Plum);
        p.Oval(26,10,3,3,White);
        p.Box(25,9,3,3,Plum);
        p.Box(28,9,1,4,Plum);
        p.Box(29,13,2,2,White);
        p.Box(34,7,2,8,Hex);
        p.Box(38,7,2,8,Hex);
        p.Box(32,8,10,2,Hex);
        p.Box(32,12,10,2,Hex);
        p.Line(43,8,48,13,Plum);
        p.Line(43,13,48,8,Plum);
        p.Box(45,7,2,8,Plum);
        p.Box(51,7,2,5,Red);
        p.Box(51,13,2,2,Red);
        // Corazón roto por las palabras.
        for(int i=0;i<2;++i) p.Oval(41+i*6,23,4,3,Red);
        for(int y=0;y<6;y++) p.Box(38+y,24+y,13-2*y,1,Red);
        p.Box(39,22,3,1,Gold);
        p.Line(45,21,42,24,Ink);
        p.Line(42,24,45,25,Ink);
        p.Line(45,25,43,29,Ink);
        Star(p,56,25,Orchid);
        Star(p,9,9,Amber);
    }

    private static void Doppelganger(Page p)
    {
        Moon(p,36,14,13);
        p.Oval(33,28,27,3,Ink);
        // La silueta de la capa se abre sobre el mago y se une a sus pies.
        for(int i=0;i<15;++i)
        {
            int w=6+i/2;
            p.Box(39-w,14+i,2*w+1,1,Ink);
            p.Point(39+w,14+i,Violet);
            p.Point(38+w,14+i,Plum);
        }
        p.Oval(39,11,10,9,Ink);
        p.Oval(39,10,9,7,Plum);
        p.Oval(40,12,8,6,Ink);
        p.Line(33,6,38,4,Violet);
        p.Line(34,10,37,12,Orchid);
        p.Line(45,10,42,12,Orchid);
        p.Point(36,12,White);
        p.Point(43,12,White);
        p.Line(33,17,39,20,Hex);
        p.Line(45,17,39,20,Hex);
        p.Box(38,20,3,2,Violet);
        p.Point(39,21,White);
        for(int i=0;i<4;i++)
        {
            p.Box(24+i*2,14+i*3,1+i,2,Violet);
            p.Point(27+i*2,12+i*3,Orchid);
        }
        Mage(p,19,23,true);
        Star(p,13,10,Orchid);
        Star(p,55,17,Violet);
    }
}
