using System;

internal static partial class Guardian
{
    private static void Band(Pixel p, int x, int y, int length, char key)
    {
        p.Rect(x,y,length,1,Colors[Keys.IndexOf(key)]);
    }

    // La parte baja se mueve con retraso respecto al giro de los hombros.
    static void Cape(Pixel p, int cx, int y, int dir, int drift, int billow, int lift, int pleat)
    {
        int len = (dir==2 ? 27:25) - lift;
        bool side = dir == 1;
        int extra = side ? 3 : 0;
        for (int j=0; j<=len+4; j++)
        {
            int step = Math.Min(j,len);
            int spread = (int)Math.Round(Math.Sqrt(step * (2.0 * len - step)) * (11 + billow)/len);
            int x = cx + (int)Math.Round((double)drift*step*step/(len*len));
            int l = x - 9 - spread - extra, r = x + (side ? 8+spread/2 : 8+spread);
            l = Math.Max(l,1); r = Math.Min(r,50);
            for (int u=l;u<=r;u++)
            {
                int a=u-l, b=r-u, d=Math.Min(a,b);
                int hem = dir==2 ? -Math.Max(0,9-d)/2 : Math.Max(0,8-d)/3;
                int end=len+hem+(u<x ? -pleat:pleat);
                if(j>end) continue;
                int row=y+j;
                char c = '2';
                if (d<2 || j==end) c='#';
                else if (dir!=2 && d>3+j/6 && (side ? u > l+7+j/6 : true)) c='X';
                else if (d<4) c='4';
                else if (d<7) c='3';
                else if (dir==2) c=(u<x-4 && j>11 || u>x+10 && j>15) ? '2' : '3';
                if (dir==2 && d>=7 && d<10 && j>10+d/2 && (u<x || d<9)) c='2';
                if (dir!=2 && d>6+j/8 && (!side || u>l+7+j/6)) c='1';
                if (d>=2 && j>end-5 && j<end && (dir==2 || d<7+j/7))
                    c=j==end-2 || j==end-4 ? (d<=3 ? '7':'6') : '3';
                if (d==1 && j<end-4 && j>3) c=a<b?'5':'4';
                if (dir==2 && d>5 && d<10 && j<end-5 && j>15) c='2';
                if (d==1 && j>=end-4 && j<end) c='3';
                if (d==0 || j==end) c='#';
                p.Dot(u,row,Colors[Keys.IndexOf(c)]);
            }
        }
    }

    // Luna que protege al gato. Solo se borda en la cara exterior de la capa.
    static void Emblem(Pixel p, int x,int y)
    {
        Stamp(p,x-8,y,
            ".....oYYYYYo.....",
            "...oYFFFF..oY....",
            "..YFFF...........",
            ".oYFF...Y....Y...",
            ".YFF....YY..YY...",
            "oYF....YXYYYYXY..",
            "oYF....YXXXXXXY..",
            ".YF....YXXXXXXY..",
            ".YYF....YXXXXY..Y",
            "..YF....YXXXXY.YF",
            "..oYF..YXXXXXXYF.",
            "...oYY.YXXXXXYF..",
            "....oYYYYYYYYo...",
            "......ooooo......");
        Stamp(p,x-12,y+5,".8.","787",".8.");
        Stamp(p,x+8,y-1,".8.","8*8",".8.");
    }

    static void Cowl(Pixel p,int x,int y,int dir)
    {
        if(dir==1)
        {
            Stamp(p,x-14,y,
                "....#####################...",
                "..##455555644444444555555#..",
                ".#45666666554444444455445#..",
                "#455444445566655555555445#..",
                "##33333334445556666554554#..",
                "..##22233334445555554554#...",
                "....###2223333444445554#....",
                ".......####22233333444#.....",
                "...........############.....");
        }
        else
        {
            Stamp(p,x-13,y,
                "...####################...",
                "..#44555555555555555544#..",
                ".#4655555444444445555564#.",
                "#454445556666666655544445#",
                "#344333445555555544333443#",
                ".#3455544433333344455543#.",
                "..#33445556666555554433#..",
                "...##3334555555554333##...",
                ".....####33333333####.....",
                ".........########.........");
        }
        if(dir!=2) Stamp(p,x-3+(dir==1?6:0),y+5,
            ".#...#.","#F#.#F#","#YY#YY#","#YFFFY#","#FYFYY#","#oYYYo#",".#goo#.");
    }

    static void Coat(Pixel p,int x,int y,int dir)
    {
        // Torso y faldón. La hebilla y la radio están sujetas a la cadera.
        int side=dir==1 ? 1:0;
        for(int j=0;j<23;j++)
        {
            int hw=j<5 ? 11 : j<15 ? 9 : 9+(j-15)/2;
            int l=x-hw, r=x+hw-1;
            Band(p,l,y+j,2*hw,'#');
            if(j==22) continue;
            Band(p,l+1,y+j,2*hw-2,'2');
            Band(p,l+3+side*2,y+j,2*hw-5-side*2,'3');
            if(j<=8) Band(p,l+1,y+j,2*hw-2,'1');
            if(j>=16){
                int cut=l+4;
                Band(p,cut,y+j,1,'1');
                Band(p,r-3,y+j,1,'2');
                if (j>=18 && j<20) Band(p,cut+1,y+j,1,'4');
                if(j==20) Band(p,l+1,y+j,2*hw-2,'5');
                if(j==21) Band(p,l+5,y+j,2*hw-9,'6');
            }
        }
        p.Rect(x-10,y+12,20,5,Colors[0]);
        p.Rect(x-9,y+13,18,3,0x29142f);
        p.Rect(x-7,y+13,6,1,0x532653);
        int buckle=x-2+side*4;
        Stamp(p,buckle,y+12,"FFFFY","Y###o","Y###o","oYYoo","#####");
        // La antena queda por detrás del brazo al atacar, al igual que la hebilla.
        Stamp(p,x+(side==1?7:4),y+9,
            ".##..",".#2#.",".#2#.","#####","#4X2#","#211#","#1A1#","#1A1#","#X11#","#####");
    }

    static void Boot(Pixel p,int x,int ground,int dir,int sign,int reach,bool lifted)
    {
        int h=ground-11;
        p.Rect(x-4,h,8,9,Colors[0]);
        p.Rect(x-3,h+1,6,8,Colors[2]);
        p.Rect(x-2,h+3,5,3,Colors[3]);
        if(dir==1)
        {
            int dx=reach>0?1:reach<0?-1:0;
            Stamp(p,x-4+dx,h+5,".######....","#322221#...","#231112##..","#22233332#.","#123333332#","#112222211#",".#########.");
            if(lifted) Stamp(p,x-4+dx,h+8,"#X2.....","#XX2222.","###XXX11");
        }
        else
        {
            int shift=sign<0?-1:0;
            Stamp(p,x-4+shift,h+5,
                ".#######.","#2332222#","#3222111#","#2233332#","#2333322#","#1222221#",".#######.");
            if(dir==2) Stamp(p,x-3+shift,h+8,"2222222","3333333","2222222");
            if(lifted) Stamp(p,x-3+shift,h+8,"2211122","1XXXXX1","XXXXXXX");
        }
    }

    // Se interpolan las articulaciones, siempre en la cuadrícula nativa.
    static void Sleeve(Pixel p,int x,int y,int tx,int ty)
    {
        int count=Math.Max(1,Math.Max(Math.Abs(tx-x),Math.Abs(ty-y)));
        for(int pass=0;pass<2;pass++)
        for(int i=0;i<=count;i++)
        {
            int u=x+(tx-x)*i/count, v=y+(ty-y)*i/count;
            int r=pass==0?4:3;
            for(int j=-r;j<=r;j++)
            {
                int w=r-Math.Max(0,Math.Abs(j)-(r-2));
                Band(p,u-w,v+j,2*w+1, pass==0?'#':i==count?'1':j==-r?'4':j>1?'2':'3');
            }
        }
        Stamp(p,tx-4,ty-2,".3444443.","477777764","3XXXXXXX3");
    }

    static void Fist(Pixel p,int x,int y,int side)
    {
        string[] hand=side==1
          ? new[]{"..####..",".#eedc#.","#eddddc#","#dddccb#","#ddcc#b#","#bccc##.",".#bbb#..","..###..."}
          : new[]{"..####..",".#cdee#.","#cdddde#","#bccddd#","#b#ccdd#",".##cccb#","..#bbb#.","...###.."};
        Stamp(p,x-4,y-3,hand);
    }

    static void Arm(Pixel p,int sx,int sy,int handX,int handY,int side)
    {
        Sleeve(p,sx,sy,handX+(sx-handX)/3,handY-4);
        Fist(p,handX,handY,side);
    }
}
