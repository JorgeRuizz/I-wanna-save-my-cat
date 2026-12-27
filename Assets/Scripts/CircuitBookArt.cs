using UnityEngine;
using Page = BalanceBookArt.Canvas;

/// <summary>Tercer candado. El latón del marco y las pistas doradas comparten
/// la escala del tablero. La decoración siempre queda fuera de las 36 casillas.</summary>
internal static class CircuitBookArt
{
    private const int Deep = 0x100e20, Rock = 0x28253e, Steel = 0x454360, Light = 0x676284;
    private const int Dark = 0x4a2840, Brass = 0x985127, Gold = 0xffba43, Gleam = 0xffedab;
    private static Sprite board, path, amber;
    internal static Sprite Board => board != null ? board : (board = DrawBoard());
    internal static Sprite Path => path != null ? path : (path = DrawPath());
    internal static Sprite Amber => amber != null ? amber : (amber = DrawAmber());

    private static Sprite DrawAmber()
    {
        Page p = new Page(13,13);
        Seal(p,6,6);
        return p.Finish("AmbarDelCircuito");
    }

    internal static void Seal(Page p, int x, int y)
    {
        for (int i=-6;i<=6;++i)
        for (int j=-6;j<=6;++j)
        {
            int d = Mathf.Abs(i)+Mathf.Abs(j);
            if (d<=6) p.Point(x+i, y+j, d==6 ? Deep : d==5 ? Gold : d==4 ? Dark :
                d<2 ? Gleam : j <= 0 ? Gold : 0xed6723);
        }
        p.Point(x-1,y-2,0xfffcea);
    }

    private static Sprite DrawPath()
    {
        var p = new Page(32,6);
        p.Box(0,0,32,6,Deep);
        p.Box(0,1,32,4,Brass);
        p.Box(0,1,32,3,Gold);
        p.Box(0,2,32,1,Gleam);
        for (int y=0;y<6;y++)
        {
            int x = 17 - Mathf.Abs(y-3);
            p.Box(x-2,y,5,1,Dark);
            p.Box(x,y,2,1,Gleam);
        }
        return p.Finish("SenderoDeAmbar",32f);
    }

    private static Sprite DrawBoard()
    {
        // El centro del tablero 6x6 queda en (176,176). La cámara abarca 11 losetas.
        Page p = new Page(352,352);
        var rng = new System.Random(704);
        p.Box(0,0,352,352,Deep);
        for (int y = 0; y < 352; y += 16)
        for (int x = -y%32; x < 352; x += 32)
        {
            p.Box(x+1,y+1,31,15,0x201c34);
            p.Box(x+1,y+1,31,2,Rock);
            p.Box(x+2,y+13,30,3,0x18162a);
            p.Box(x+rng.Next(3,24),y+rng.Next(4,12),4,2,Rock);
        }
        p.Frame(77,0,Brass,Gold);
        p.Frame(78,0,Gold,Brass);
        p.Frame(79,0,Deep,Deep);
        for(int i=0;i<12;i++)
        {
            int pos=80+i*16;
            for(int side=0;side<2;side++)
            {
                int edge=side==0 ? 64 : 272;
                Stone(p,pos,edge);
                Stone(p,edge,pos);
                // Conductores inactivos sobre el muro, fuera de la ruta jugable.
                int outer=side==0 ? 59 : 292;
                p.Box(pos,outer,16,2,Dark);
                p.Box(outer,pos,2,16,Dark);
                if(i%2==0) { p.Point(pos+7,outer,Gold); p.Point(outer,pos+7,Gold); }
            }
        }
        foreach (int x in new[]{72,279})
        foreach (int y in new[]{72,279})
        {
            Stone(p,x-8,y-8); Seal(p,x,y);
        }
        foreach (int x in new[]{42,310})
        {
            int edge=x<176 ? 64 : 287;
            for(int j=0;j<3;j++)
            {
                int y=111+64*j;
                p.Line(x,y,edge,y,Brass);
                p.Line(x,y+1,edge,y+1,Dark);
                p.Line(x,y-20,x,y+20,Dark);
                p.Line(x+1,y-20,x+1,y+20,Brass);
                p.Gem(x,y-19,3);
                p.Gem(x,y+19,3);
                Seal(p,x,y);
            }
        }
        return p.Finish("SalaDelTercerSello",32f);
    }

    private static void Stone(Page p, int x, int y)
    {
        p.Box(x,y,16,16,Deep); p.Box(x+1,y+1,14,14,Rock);
        p.Box(x+1,y+1,14,11,Steel); p.Box(x+1,y+1,14,2,Light);
        p.Box(x+3,y+4,2,2,Rock); p.Box(x+11,y+7,2,1,Rock);
        p.Box(x+5,y+10,5,1,Light);
    }

    /// <summary>Una pieza del circuito: un numero (una o dos cifras) o uno
    /// de los cuatro signos.
    ///
    /// ====================== LOS CUATRO SIGNOS ======================
    ///
    /// Van por valores negativos, que es como el minijuego los distingue de
    /// un numero: -1 menos, -2 igual, -3 por, -4 entre. Antes alcanzaba con
    /// dibujar `-value` barras —una el menos, dos el igual— pero el por y el
    /// entre no son barras apiladas, asi que cada uno tiene su trazo.
    ///
    /// ====================== Y DOS CIFRAS ENTRAN ======================
    ///
    /// Con multiplicaciones y divisiones los resultados se pasan del nueve
    /// (7x8 son 56), asi que la pieza tiene que poder decirlo. Las cifras se
    /// dibujan a dos pixeles por celda en vez de tres y entran las dos en el
    /// mismo recuadro, con un pixel de aire en el medio. Con una sola cifra
    /// la cuenta da exactamente lo de antes — 3 por celda, arrancando en 8 —
    /// asi que las piezas de un digito se ven igual que siempre.</summary>
    internal static Sprite Symbol(int value, int index, string[][] digits)
    {
        const int size = 24;
        Page p = new Page(size,size);
        int rim = index == 1 ? 0x63ceff : index == 3 ? 0xd698ff : index == 4 ? 0x75ffc0 : Gold;
        int shade = index == 1 ? 0x214578 : index == 3 ? 0x5a286b : index == 4 ? 0x145652 : 0x763e24;
        for(int x=0;x<size;x++)
        {
            int inset=Mathf.Max(0,5-Mathf.Min(x,23-x));
            p.Box(x,inset,1,size-inset*2,Deep);
        }
        p.Frame(1,4,rim,shade); p.Frame(2,4,rim,rim); p.Frame(3,4,shade,shade);
        p.Box(5,5,14,14,0x231c32);
        p.Box(5,5,14,2,shade);
        foreach(int x in new[]{4,19})
        foreach(int y in new[]{4,19}) p.Point(x,y,Gleam);
        if(value == -1 || value == -2)
        {
            // Menos: una barra. Igual: dos.
            int y = value == -1 ? 10 : 7;
            for(int i=0;i< -value;i++,y+=6)
            {
                p.Box(6,y+1,12,3,shade); p.Box(6,y,12,3,rim); p.Box(6,y,12,1,0xffffdd);
            }
        }
        else if(value == -3)
        {
            // Por: dos diagonales que se cruzan en el medio del recuadro.
            for(int t=0;t<10;t++)
            {
                p.Box(7+t,6+t,2,2,shade); p.Box(7+t,7+t,2,2,rim);
                p.Box(7+t,15-t,2,2,shade); p.Box(7+t,16-t,2,2,rim);
            }
        }
        else if(value == -4)
        {
            // Entre: la barra del medio con un punto arriba y otro abajo.
            p.Box(6,12,12,3,shade); p.Box(6,11,12,3,rim); p.Box(6,11,12,1,0xffffdd);
            foreach(int y in new[]{6,16})
            {
                p.Box(10,y,4,4,shade); p.Box(10,y+1,4,3,rim);
            }
        }
        else
        {
            int cell = digits.Length > 1 ? 2 : 3;
            int glyph = 3*cell;
            int total = glyph*digits.Length + (digits.Length-1);
            int x0 = 12 - total/2;
            int y0 = 12 - (5*cell)/2;
            for (int d=0;d<digits.Length;d++)
            for (int y=0;y<5;y++)
            for (int x=0;x<3;x++)
            {
                if(digits[d][y][x]!='1') continue;
                int px = x0 + d*(glyph+1) + x*cell;
                int py = y0 + y*cell;
                p.Box(px,py,cell,cell,y<2 ? 0xffffe0 : rim);
                if(y==4 || digits[d][y+1][x]=='0') p.Box(px,py+cell,cell,1,shade);
            }
        }
        return p.Finish("PiezaDelCircuito_" + value + "_" + index,size);
    }
}
