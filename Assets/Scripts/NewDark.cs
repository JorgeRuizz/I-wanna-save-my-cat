using System;
using UnityEngine;
using P=BalanceBookArt.Canvas;
internal static class NewDark{
 const int K=0x110b21,Z=0x22152f,S=0x433858,H=0x77608c,E=0xb9a4d5,V=0x59247f,D=0x8437d7,M=0xc969fa,L=0xf3bbff,
 W=0xfff0ed,G=0xffb744,Y=0xffe789,B=0xab5231,F=0x742c2b,R=0xb01441,Red=0xff344d,T=0xff817b;
 static void Star(P p,int x,int y,int c=L) {p.Box(x-1,y,3,1,c);p.Box(x,y-2,1,5,c);p.Point(x,y,W);}
 static void Art(P p,int x,int y,params string[] rows){
    int[] palette={K,Z,S,H,E,V,D,M,L,W,G,Y,B,F,R,Red,T};
    for(int j=0;j<rows.Length;j++)for(int i=0;i<rows[j].Length;i++){
      int a="kzshevdmlwgybfrat".IndexOf(rows[j][i]);if(a>=0)p.Point(x+i,y+j,palette[a]);
    }
 }
 internal static void Paint(P p,int i){if(i==9)Orpheus(p);else if(i==10)Midas(p);else Heart(p);}
 static void Print(P p,int x,int y,bool magic){
    int c=magic?M:G;
    p.Box(x-1,y,3,3,magic?D:B);p.Box(x-1,y,2,2,c);p.Box(x-1,y+4,2,1,c);p.Point(x,y,magic?L:Y);
 }
 static void Orpheus(P p){
    for(int n=0;n<2;n++){
      int x=n==0?8:55;p.Box(x-1,0,5,29,K);p.Box(x,2,3,27,S);p.Box(x+n*2,2,1,27,H);
      for(int j=0;j<3;j++){p.Box(x-2,8+j*9,7,2,K);p.Box(x-1,8+j*9,5,1,n==0?M:H);}
    }
    p.Oval(38,10,12,10,V);p.Oval(38,10,9,9,K);p.Box(29,10,19,5,K);
    p.Oval(38,10,7,8,H);p.Box(31,9,15,6,H);
    p.Oval(38,10,6,7,Z);p.Box(32,9,13,6,Z);
    p.Oval(38,10,5,6,G);p.Box(33,9,11,6,G);p.Oval(38,10,4,5,Y);p.Box(34,9,9,6,Y);p.Box(36,8,5,7,W);
    p.Box(37,0,3,4,Y);
    for(int j=0;j<17;j++){
      int x=39-j/2-j*j/42,w=7+j;
      p.Box(x-w,15+j,2*w,1,K);p.Box(x-w+2,15+j,2*w-4,1,j%6==1?H:Z);
      p.Point(x-w,15+j,M);p.Point(x+w,15+j,M);
      if(j<7)p.Box(x-5+j/2,15+j,9-j,1,j<2?Y:B);
    }
    p.Line(31,20,24,31,V);p.Line(38,20,45,31,V);
    Print(p,38,15,false);Print(p,32,18,false);Print(p,34,23,false);
    Print(p,25,22,true);Print(p,28,27,true);Print(p,18,27,true);
    p.Box(16,12,9,7,K);p.Oval(20,12,4,4,K);
    p.Line(16,12,18,14,M);p.Line(24,12,22,14,M);p.Point(18,14,W);p.Point(22,14,W);
    p.Point(20,19,K);p.Point(19,20,K);Star(p,49,11);Star(p,14,22,M);
 }
 static void Midas(P p){
   p.Oval(33,26,20,5,K);p.Oval(33,25,19,5,B);p.Oval(33,24,19,5,Y);p.Oval(33,24,17,4,G);p.Oval(33,23,15,3,F);
   p.Box(26,28,12,1,W);p.Box(19,26,4,1,W);
   for(int j=0;j<2;j++){
     int x=j==0?19:47;
     for(int i=0;i<11;i++){
       int dx=(int)Math.Round(Math.Sin(i*.7)*2);
       p.Box(x+dx,21-i,2,1,i<6?D:V);p.Point(x+dx,21-i,M);
     }
   }
   for(int i=-11;i<=11;i++){
     int d=Math.Abs(i),h=d<=4?2+d:d<=7?10-d:14-d;
     if(d==7)h=7;
     int x=33+i;
     p.Box(x,h,1,11-h,K);p.Box(x,h+1,1,9-h,d>7?G:B);
     if(d<10)p.Box(x,h+1,1,8-h,d<4?Y:G);
     p.Point(x,h+1,Y);
   }
   p.Box(24,9,19,3,K);p.Box(24,10,19,1,Y);p.Gem(33,8,3);
   p.Oval(33,1,1,1,L);p.Oval(22,2,1,1,Y);p.Oval(44,2,1,1,Y);
   Art(p,24,11,
     ".........kk.......",
     "......ggkbk.kkk...",
     ".......gbkkkgyk...",
     "....kkkk.kkygk....",
     "..kkyygykkgkkk....",
     ".kyywwyygggggbkk..",
     ".kywwyygkgbyyggk..",
     "kywwyyggmkgggggbk.",
     "kyyygggglmmkgggbk.",
     "kyygggggkdmgggbbk.",
     ".kygggggkdgggbbk..",
     ".kgggggkmlkggbbk..",
     "..kgggbkdmbbbbk...",
     "...kbbbkdbbbbk....",
     "....kkkk.kkkk.....");
   Star(p,15,8);Star(p,51,16,Y);Star(p,17,25);p.Point(46,7,M);p.Point(34,26,M);
 }
 static void Brick(P p,int x,int y,int w){
    p.Box(x-1,y,w+2,6,K);p.Box(x,y+1,w,4,S);p.Box(x+1,y,w-2,1,H);
    p.Box(x+2,y,3,1,E);p.Box(x+2,y+3,w-2,2,Z);
    p.Point(x+5,y+2,H);p.Point(x+w-3,y+3,H);p.Point(x+1,y+5,D);
 }
 static void Heart(P p){
   p.Oval(33,16,18,14,V);p.Oval(33,16,14,11,D);p.Oval(33,16,12,10,Z);
   for(int s=-1;s<=1;s+=2){
     for(int r=0;r<3;r++){
       int x=33+s*(14+r*4);
       p.Line(x,11-r,x+3*s,14-r,M);p.Box(x+3*s,14-r,1,5+2*r,r==0?L:M);p.Line(x+3*s,18+r,x,21+r,M);
     }
   }
   Brick(p,16,3,12);Brick(p,29,1,11);Brick(p,41,4,9);Brick(p,10,23,9);Brick(p,20,25,12);Brick(p,33,26,10);Brick(p,44,23,12);
   p.Line(33,5,36,3,M);p.Line(36,3,34,0,L);p.Line(33,22,28,27,M);p.Line(28,27,31,31,L);p.Line(35,22,41,27,D);
   Art(p,22,8,
    "...kkkkkk....kkkkkk...",
    "..ktttttak..kaaaaark..",
    ".ktwwwtttakkaaaaaarrk.",
    "ktwwtaaaaamlaaaaarrrrk",
    "ktwtaaaaaadmdaaarrrrfk",
    "ktaaaaaaaaakdmdrrrfffk",
    "kaaaaaaaakldrrmddffffk",
    ".kaaaaaaaddrraardfffk.",
    "..kaaarkmdarrrrafffk..",
    "...karmlrvrrrrrfffk...",
    "....krdrrrdrrrfffk....",
    ".....krrrmlrrfffk.....",
    "......krrrmdfffk......",
    ".......krrldffk.......",
    "........krrffk........",
    ".........kffk.........",
    "..........kk..........");
   Star(p,13,8);Star(p,51,22);Star(p,35,15);
 }
 internal static Sprite Seal(int i){
    P p=new P(16,16);
    if(i==9){
      Art(p,1,0,"........llll.",".......lmmmd.",".......mdddv.","..lll..mddv..",".lmmmd.mddv..",".lmmmd.......",".dddm..mmv...",".vddd..vdv...","..vdd........",".............","..dmm........","..vdd........");
      Star(p,12,12,Y);
    } else if(i==10){
      p.Oval(8,8,6,7,D);p.Oval(8,8,5,6,L);p.Oval(8,8,4,5,B);p.Oval(8,8,3,4,G);p.Box(7,5,2,6,Y);p.Point(7,5,W);
      p.Line(2,12,12,2,V);p.Line(3,12,13,2,M);p.Line(3,13,13,3,L);
    }else{
      Art(p,0,2,"..tttt....aaaa..",".twwtta..aaarrr.","twaaaataaaaarrfr","taaaaaaaaarrrrfr","aaaaaaalaaarrrff","raalaalalaarrrff",".lllllllllllllf.","..raalarrlrrff..","...rrlrraarff...","....rarrrfff....",".....rrrfff.....","......rfff......",".......ff.......");
    }
    return p.Finish("Seal"+i);
 }
}
