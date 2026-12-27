using System;

internal static partial class Guardian
{
    // La daga se representa aparte. Aquí solo se anima el cuerpo que la impulsa.
    static readonly int[] Lean = { -1,-2,0,2,3,2,1,0 };
    static readonly int[] Bend = { 1,0,1,3,4,3,2,1 };
    static readonly int[] Drag = { 0,1,1,-1,-4,-4,-2,0 };
    static readonly int[] PunchX = { 11,6,7,14,26,36,24,14 };
    static readonly int[] PunchY = { 34,28,29,34,35,31,35,37 };
    static readonly int[] BackX = { 39,44,45,42,20,9,11,38 };
    static readonly int[] BackY = { 35,31,22,15,13,19,28,36 };

    static void Strike(Pixel p, bool back, int k)
    {
        int x=26+Lean[k], y=18+Bend[k], dir=back ? 2:0;
        int power=k>=2 && k<=5 ? 3:0;
        if(back)
        {
            Boot(p,19-power,50,dir,-1,0,false);
            Boot(p,33+power,51,dir,1,0,false);
            if(k<=4 || k==7)
                Arm(p,x+9,y+8,BackX[k],BackY[k],-1);
            else
                Arm(p,x-9,y+6,BackX[k],BackY[k],1);
            Arm(p,x-10,y+9,x-13-power,y+16,1);
        }
        Cape(p,x,y,dir,Drag[k],power,Bend[k],Wind[k]);
        if(back)
        {
            Emblem(p,x+Drag[k]/2,y+8);
        }
        else
        {
            Boot(p,19-power,51,dir,-1,0,false);
            Boot(p,33+power,50,dir,1,0,false);
            Coat(p,x,y,dir);
            Arm(p,x+9,y+8,x+12+power,y+18-power,-1);
        }
        Cowl(p,x,y,dir);
        Head(p,dir,x,Bend[k],k==3 ? 2:1);
        if(!back)
        {
            int u=PunchX[k], v=PunchY[k];
            int elbow=k<=2 ? u+3 : k<=5 ? u-6 : u-4;
            Sleeve(p,x-10,y+9,elbow,Math.Min(39,v+2));
            Sleeve(p,elbow,Math.Min(39,v+2),u-Math.Sign(u-elbow)*3,v+1);
            Fist(p,u,v,1);
        }
    }

    static void Fall(Pixel p, bool back, int k)
    {
        if(k==0) { Standing(p,back?2:1,0,false); return; }
        if(k>=4) { if(back) Prone(p,k); else OnSide(p,k); return; }

        int x=back ? 26-k : 26+(k==1?-2:k==2?-1:3);
        int top=k==1 ? 0:k==2 ? 4:10;
        int dir=back ? 2:1;
        int y=18+top-Math.Max(0,k-1);
        Boot(p,x-8,51,dir,-1,0,k>=2);
        Boot(p,x+6,49,dir,1,0,k==3);
        Arm(p,x+9,y+7,Math.Min(47,x+11+3*k),y+12-3*k,-1);
        if(back) Arm(p,x-9,y+7,x-11-2*k,y+12-4*k,1);
        Cape(p,x,y,dir,k==3?-3:0,2,top,0);
        if(back)
        {
            if(k==1) Emblem(p,x,y+8);
            else SmallCrest(p,x-6,y+10);
        }
        else
        {
            Coat(p,x,y,dir);
            Arm(p,x-9,y+9,x-9-3*k,y+19-5*k,1);
        }
        Cowl(p,x,y,dir);
        Head(p,dir,x+(back ? 0:k+1),top,k==1?2:0,true);
    }

    // La caída de perfil se apoya primero en una rodilla y después en el
    // antebrazo. El pelo cae hacia el suelo mientras se pliega la capa.
    static void OnSide(Pixel p,int k)
    {
        int bounce=k==6?1:0;
        int y=k==4?43:45;
        y-=bounce;
        FootOnSide(p,3,y-9,0);
        FootOnSide(p,1,y+2,2);
        Stamp(p,6,y-11,
            ".......#############......",
            "....###3255544333344####..",
            "..##23544333333334434555##",
            ".#335523333332222344335654",
            "#3445233333322222443333554",
            "#3543333333222335433334442",
            "#3532222233436664333444322",
            "#3522113356655543333443222",
            "#4421345654333333334333222",
            "#4522355333333222234433332",
            "#5321111112222223334433332",
            "#321XXXXXXXXX1111113333222",
            "#1XX2333211111111222322222",
            ".#233344422222223333443322",
            ".#123455533333335566655333",
            "..#13444555555666554433322",
            "...##2223334444433333222XX",
            ".....#####################");
        if(k==4)
        {
            Stamp(p,14,28,
                "....######....","..##566664#...","##455444455##.",
                "#454333333455#","#433332222335#","#222222233333#",
                "#111222222222#","##############");
            Arm(p,19,37,13,36,1);
            Fist(p,46,34,-1);
            Head(p,1,33,20,0,true);
            return;
        }

        Stamp(p,21,y-10,
            "...#####","..#45553",".#455543","#3455433","#3444333",
            "#3444333","#3443333","#3444333","#3445433","#3344533",
            ".#334433","..#23333","...####.");
        Sleeve(p,21,y-3,16,y-1);
        Fist(p,19,y+2,1);
        // El perfil queda de costado con el fleco cubriéndole los ojos.
        var face=new Pixel(26,23);
        Head(face,1,13,0,-1,true);
        for(int j=0;j<23;j++)
        for(int i=0;i<26;i++)
        {
            int c=face.At(i,j);
            if(c>=0) p.Dot(49-j,25+i-bounce,c);
        }
        Stamp(p,39,47-bounce,".#oYFYog#",".#goYog#.","..#####..");
    }

    static void FootOnSide(Pixel p,int x,int y,int offset)
    {
        Stamp(p,x+offset,y-3,
            "..#######.",".#321123##","#332212221","#322212221",
            "#322212211","#22221111X",".#111111##","..######..");
    }

    static void Prone(Pixel p,int k)
    {
        int bounce=k==4?6:k==6?1:0;
        Head(p,2,26,21-bounce,0);
        Boot(p,18,51,2,-1,0,true);
        Boot(p,34,51,2,1,0,true);
        Fist(p,6,39-bounce,1);
        Fist(p,46,39-bounce,-1);
        int y=34-bounce;
        Cape(p,26,y,2,0,1,14-bounce,0);
        Stamp(p,16,y,
            "....############....",
            ".###445555555544###.",
            "#455666666666666554#",
            ".##33344444444333##.",
            "...##############...");
        SmallCrest(p,20,y+5);
    }

    static void SmallCrest(Pixel p, int x,int y)
    {
        Stamp(p,x,y,
            "..oYYY......",
            ".oY....Y.Y..",
            ".YY...YXXXY.",
            ".oYY..YXXXYo",
            "..oYFYYXXYY.",
            "....oYYYYo..");
    }
}
