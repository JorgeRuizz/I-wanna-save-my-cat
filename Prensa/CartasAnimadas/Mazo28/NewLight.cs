using System;
using P=BalanceBookArt.Canvas;
internal static class NewLight {
 const int K=0x200e24,Z=0x3b1a3d,V=0x72234c,R=0xc63266,M=0xf4568a,Pink=0xff92ad,L=0xffc1c7,W=0xfff3e2,
 G=0xffbb43,Y=0xffed89,B=0xb45a32,F=0x79323a,Blue=0x4bcaff,Aqua=0xa4fff3,Teal=0x209b9a;
 static void Star(P p,int x,int y,int c=Y) {p.Box(x-1,y,3,1,c);p.Box(x,y-2,1,5,c);p.Point(x,y,W);}
 static void Art(P p,int x,int y,params string[] mat){
   int[] colors={K,Z,V,R,M,Pink,L,W,G,Y,B,F,Blue,Aqua,Teal,0x593577,0x9261be,0x392250,0x713324,0x351828,0x502d20,0xca8041};
   for(int j=0;j<mat.Length;j++)for(int i=0;i<mat[j].Length;i++){
     int a="kzvrmplwg ybfcdetuhnosq".Replace(" ","").IndexOf(mat[j][i]);
     if(a>=0)p.Point(x+i,y+j,colors[a]);
   }
 }
 internal static void Paint(P p,int index){
  switch(index){
    case 8:Bowl(p);break;
    case 9:Door(p);break;
    case 10:Lute(p);break;
    case 11:Lotus(p);break;
    case 12:Torch(p);break;
    case 13:Spring(p);break;
    case 14:Bond(p);break;
    case 15:Steps(p);break;
  }
 }
 static void Bowl(P p){
   for(int i=0;i<8;i++) {
     p.Box(1,24+i,64,1,i%3==0?V:0x5e2147);
     for(int j=0;j<4;j++)p.Box(4+(j*15+i*7)%53,24+i,2+(i+j)%5,1,(i+j)%3==0?M:R);
     p.Box(25+(i*5)%9,24+i,13-i,1,i%2==0?G:Pink);
   }
   p.Oval(33,23,9,1,Z);p.Box(27,21,12,2,K);p.Box(28,21,10,1,G);
   for(int i=0;i<9;i++){
     int r=14-i*(i+1)/8;
     p.Box(33-r,12+i,r*2+1,1,K);p.Box(34-r,12+i,r*2-1,1,i<3?F:B);
     p.Box(35-r,12+i,r*2-6,1,i<3?B:G);
     p.Box(36-r,12+i,3,1,i<4?G:Y);
     if(i==5)p.Box(34-r,17,r*2-1,1,B);
   }
   p.Oval(33,12,16,4,K);p.Oval(33,12,15,3,G);p.Oval(33,12,13,2,V);
   p.Box(24,12,19,2,M);p.Box(28,13,11,1,L);
   for(int i=-6;i<=6;i++) for(int j=-6;j<=6;j++){
     if(i*i+j*j<=35&&(i-2)*(i-2)+(j+2)*(j+2)>23)p.Point(33+i,8+j,j>=4?G:i<-3?W:Y);
   }
   p.Box(28,12,7,1,W);p.Box(21,14,6,1,W);p.Box(38,14,7,1,Y);
   p.Gem(33,17,3,true);Star(p,39,6);Star(p,21,6,Pink);Star(p,46,24);
   p.Point(32,27,W);p.Point(34,29,L);
 }
 static void Door(P p){
  int x=33;
  p.Oval(x,12,12,11,K);p.Box(21,12,25,16,K);p.Oval(x,12,11,10,B);p.Box(22,12,23,15,B);
  p.Oval(x,12,10,9,G);p.Box(23,12,21,15,G);
  p.Oval(x,12,9,8,K);p.Box(24,12,19,15,K);
  p.Oval(x,12,8,7,Y);p.Box(25,12,17,15,Y);p.Box(34,10,7,17,W);
  for(int d=-1;d<=1;d+=2){
    p.Box(33+10*d,11,1,16,Y);for(int k=11;k<27;k+=5)p.Box(32+10*d,k,3,1,F);
    for(int i=0;i<3;i++)p.Line(33+d*(4+i*2),3+i*2,33+d*(3+i*2),5+i*2,F);
  }
  p.Gem(x,4,3,true);
  for(int i=0;i<12;i++){
    int t=12-Math.Min(5,(i+2)/2)-i/5;
    p.Box(24+i,t,1,27+i/5-t,K);
    if(i>0&&i!=11)p.Box(24+i,t+1,1,25+i/5-t,i%3==1?F:i%3==2?0xae5634:0x76302d);
  }
  p.Line(25,13,34,11,G);p.Line(25,22,34,23,B);p.Box(32,16,3,3,K);p.Box(32,16,2,2,G);p.Point(32,16,W);
  p.Line(38,14,37,16,B);p.Line(40,14,39,16,B);p.Line(42,14,41,16,B);
  p.Box(17,28,33,2,K);p.Box(18,28,31,1,B);p.Box(34,28,10,1,Y);p.Box(31,30,16,1,G);
  Art(p,34,19,"...kkkk..","..klllwk.","..klplwk.",".kllwlwk.","kwppwllk.","kwrwwrwk.","kwlmmlwk.",".kwwwlk..","..kkkk...");
  Star(p,46,9);Star(p,18,19,Pink);
 }
 static void Lute(P p){
   for(int d=-1;d<=1;d+=2) {
    p.Line(28,24,28+d*7,29,F);p.Line(28+d*7,29,28+d*13,29,B);
    p.Line(28+d*10,29,28+d*13,26,G);p.Line(28,26,28+d*3,31,B);
   }
   p.Oval(28,19,10,9,K);p.Oval(28,19,9,8,F);p.Oval(28,18,8,7,B);
   p.Oval(29,18,7,7,G);p.Oval(27,17,5,5,0xffd478);
   for(int i=0;i<15;i++){
     int x=31+i,y=16-i*4/5;
     p.Box(x,y-3,1,7,K);p.Box(x,y-2,1,5,F);p.Point(x,y-2,G);
   }
   p.Oval(30,17,4,4,F);p.Oval(30,17,3,3,K);
   for(int i=-1;i<=1;i++)p.Line(25+i,20+i,44+i,5+i,i==0?W:Y);
   p.Line(23,19,27,23,K);p.Line(23,20,26,23,B);
   p.Box(42,3,6,5,K);p.Box(43,4,4,3,G);p.Box(44,3,2,2,Y);
   for(int i=0;i<3;i++){p.Box(39+2*i,5-i*2,2,2,Y);p.Box(44+2*i,10-i*2,2,2,B);}
   for(int j=0;j<3;j++){
      int x=j==0?18:j==1?42:25,y=j==0?11:j==1?23:7;
      p.Oval(x,y,2,1,j==1?Pink:Y);p.Box(x+1,y-5,1,5,G);p.Line(x+1,y-5,x+4,y-4,W);
   }
   Star(p,47,15);Star(p,16,23,Pink);
 }
 static void Lotus(P p){
   p.Oval(33,11,12,10,G);p.Oval(33,11,10,9,Y);p.Oval(33,10,8,7,W);
   for(int i=0;i<8;i++){int x=7+i*7,y=25+(i*3)%4;p.Box(x-2,y,9,9,K);p.Box(x-1,y,7,2,0x884163);p.Box(x,y+2,6,3,Z);}
   p.Line(30,31,34,26,Pink);p.Line(34,26,33,19,Teal);p.Line(33,25,32,20,Aqua);
   for(int s=-1;s<=1;s+=2){
     for(int i=0;i<12;i++) {
       int x=33+s*i,y=24-i/3;
       p.Box(x,y,1,3,K);p.Box(x,y,1,2,Teal);p.Point(x,y,Aqua);
     }
   }
   // Five overlapping petals, cup and inner faces.
   for(int a=0;a<3;a++) for(int s=-1;s<=1;s+=2){
     int h= a==0?8:a==1?13:16;
     int dx=a==0?16:a==1?10:0;
     for(int t=0;t<h;t++){
       int center=33+s*((h-t)*dx/h);
       int r=(int)Math.Round(4.5*Math.Sin(Math.PI*t/h));
       int y=22-h+t;
       p.Box(center-r-1,y,2*r+3,1,V);
       p.Box(center-r,y,2*r+1,1,t<h/4?L:t<h/2?Pink:t<h*3/4?M:R);
       p.Point(center-r,y,t<h/2?W:L);
       if(t>5)p.Point(center,y,Pink);
     }
   }
   p.Oval(33,22,6,1,R);p.Oval(33,21,4,1,M);Star(p,33,17);Star(p,17,10);Star(p,47,8);
 }

 static void Torch(P p){
   for(int j=0;j<2;j++){
     for(int i=0;i<14;i++){
       int side=j==0?1:-1,x=j==0?2+i:63-i;
       int h=Math.Max(1,18-i+(i%4)*2);
       p.Box(x,0,1,h,Z);p.Box(x,0,1,h-2,K);
       p.Box(x,29-i%3,1,4,K);
       if(i%4==0)p.Point(x,h-1,M);
     }
   }
   p.Oval(33,29,15,2,Z);p.Oval(33,29,8,1,K);
   for(int i=0;i<16;i++){
     var a=Math.PI*i/8;int x=33+(int)Math.Round(Math.Cos(a)*15),y=17+(int)Math.Round(Math.Sin(a)*13);
     p.Line(x,y,(x+33)/2,(y+17)/2,i%2==0?G:R);
   }
   Art(p,22,3,
     ".........ggggg........",
     ".......ggyyyyygg......",
     "......gywwyyggbbg.....",
     ".....gyyyggbbbgbbg....",
     ".....gyggbbggggbbg....",
     ".....ggkkbbggkkbbg....",
     ".....gbnkkkkkkknbg....",
     ".....ggnnyknkynngg....",
     "......gfnnnnnnnfg.....",
     ".......ktnnnnntk......",
     ".....kkuutttttuukk....",
     "....kuthtuuttutthtk...",
     "...kutthhtyyythhtttk..",
     "...kttthyyyyyyyhtthk..",
     "..kutthgywwywwyghthhk.",
     "..kttnngywwwwwygnnthk.",
     "..kthfnbgywwwygbnfthk.",
     ".kuthhhtbgyyygbthhhtk.",
     ".ktthhhhtbgygbthhhthhk",
     ".kthhhhttubgbtuthhthhk",
     "kuthhttutttutttutttthk",
     "kttttuuthhhhhhhhtuuttk",
     "kttuhhhkkhhhkkhhhhuuuk",
     "kkkhhkkzkzkkzkzkkhhkkk",
     "..kkk.kzzzk.kzzzk.kkk.",
     "......kkkkk.kkkkk.....");
   Star(p,18,19);Star(p,49,17);
 }
 static void Spring(P p){
   p.Oval(33,12,10,10,Z);p.Oval(33,12,9,9,0x4d2a73);p.Oval(32,10,7,7,0x814199);
   for(int i=0;i<=45;i++){
    double t=2*i*Math.PI/45;int x=33+(int)Math.Round(15*Math.Cos(t)),y=12+(int)Math.Round(3*Math.Sin(t))-((x-33)/3);
    if(x<25||x>41||i<23)p.Point(x,y,(i%5==0)?W:G);
   }
   p.Oval(33,15,3,4,B);p.Oval(33,15,2,3,G);p.Oval(32,14,1,2,Y);
   p.Line(33,13,33,7,Aqua);p.Oval(30,8,3,1,Teal);p.Line(27,7,32,9,Aqua);p.Oval(36,6,3,1,Teal);p.Line(34,7,38,5,Aqua);
   Star(p,39,13);Star(p,27,12,Pink);Star(p,45,5);Star(p,17,16,Pink);
   for(int s=-1;s<=1;s+=2)for(int i=0;i<18;i++){
    int x=33+s*(i+1),y=22+i/7-(i>9?(i-9):0),r=Math.Min(6,1+Math.Min(i,17-i));
    p.Box(x,y,1,r+2,K);p.Box(x,y,1,r,0x924360);p.Point(x,y,L);
    if(r>2)p.Box(x,y+1,1,r-2,Pink);
    if(i>6){p.Box(x,y+r+1,1,8,K);p.Box(x,y+r+2,1,6,i<10?G:0x552465);}
    if(i>4&&i<11){p.Box(x,y-2,1,3,M);p.Point(x,y-2,L);}
   }
   p.Point(33,20,W);p.Point(31,19,G);
 }
 static void Bond(P p){
   // Each luminous filament has a separate phase and its own dark outline.
   for(int pass=0;pass<3;pass++)for(int n=0;n<3;n++)for(int i=0;i<176;i++){
    double a=i*Math.PI/88;
    int x=33+(int)Math.Round(17*Math.Cos(a)),y=16+(int)Math.Round(8*Math.Sin(2*a)+2.1*Math.Cos(6*a+2*Math.PI*n/3));
    int c=n==0?Blue:n==1?G:M;
    if(pass==0)p.Box(x-1,y-1,3,3,K);
    if(pass==1)p.Box(x,y-1,1,3,c);
    if(pass==2 && i%5<3)p.Point(x,y,n==0?Aqua:n==1?Y:L);
   }
   Art(p,27,9,"g..........g","gyg......gyg","gkgyggggygkg","gkkkzzzzkkkg","gkzzzzzzzzkg","gzkkykkkykkg","gzkkykkkykkg",".gkkkppkkkg.",".gkkkkkkkkg.","..ggkkkkgg..","....gggg....");
   Star(p,20,8);Star(p,46,24);Star(p,23,22,Pink);Star(p,44,9,Aqua);
   p.Line(31,24,33,26,Pink);p.Line(33,26,35,24,Pink);p.Point(33,29,Y);
 }
 static void Steps(P p){
   p.Oval(40,11,11,10,G);p.Oval(40,11,10,9,Y);p.Oval(41,10,8,8,W);
   p.Box(32,14,16,3,K);p.Box(34,6,12,10,K);p.Box(35,7,10,8,0x674465);
   for(int i=0;i<3;i++)p.Box(35+i*3,6,1,9,0x935979);
   p.Box(32,5,16,3,K);for(int j=0;j<4;j++)p.Box(32+4*j,3,3,3,K);
   p.Box(33,6,14,1,Pink);p.Box(37,11,5,5,Z);p.Box(38,11,3,5,G);p.Box(39,10,1,6,Y);
   p.Box(33,15,13,1,L);p.Box(40,0,1,6,K);p.Box(41,0,5,2,M);
   for(int i=0;i<5;i++){
     int x=38-i*5,y=16+3*i,w=7+i*2;
     p.Box(x-1,y-1,w+2,5,K);p.Box(x,y,w,3,Z);p.Box(x,y,w,1,G);p.Box(x,y+1,w-2,1,B);p.Box(x+1,y,3,1,W);
     p.Point(x+w-3,y+2,R);
     p.Point(x+w+4,y+1,G);
   }
   Star(p,19,19);Star(p,24,10,Pink);Star(p,43,24);
 }
}

