using System;
using P=BalanceBookArt.Canvas;

// Each illustration occupies a 66 x 32 window on an existing illuminated folio.
internal static class HeartDeck {
 const int K=0x210f26, Plum=0x4e2044, Wine=0x89234e, Carmine=0xc93564, Rose=0xf55888,
   Pink=0xff91ae, Petal=0xffbed0, Ivory=0xfff7e5, Sun=0xffea91, Gold=0xffb64a, Rust=0xb76237,
   Brown=0x703438, Sky=0x9af5ed, Sea=0x46c8ba, Pine=0x206674, Blue=0x428ee3, Deep=0x164785,
   Grey=0x857498, Lilac=0xbca9d4, Silver=0xe6dcef, Grape=0x73428d, Amethyst=0xb070ca;
 const string Keys="kzvrmplwygbfactdusheiq";
 static readonly int[] Palette={K,Plum,Wine,Carmine,Rose,Pink,Petal,Ivory,Sun,Gold,Rust,Brown,Sky,Sea,Pine,Blue,Deep,Grey,Lilac,Silver,Grape,Amethyst};
 static void Stamp(P p,int x,int y,params string[] mask){
    for(int j=0;j<mask.Length;j++) for(int i=0;i<mask[j].Length;i++){
        char ch=mask[j][i];if(ch=='.')continue;
        int n=Keys.IndexOf(ch);if(n<0)throw new ArgumentException(ch.ToString());
        p.Point(x+i,y+j,Palette[n]);
    }
 }
 static void Star(P p,int x,int y,int c=Sun){
    p.Box(x-1,y,3,1,c);p.Box(x,y-2,1,5,c);p.Point(x,y,Ivory);
 }
 static void Bloom(P p,int x,int y,int c=Pink){
    p.Box(x-2,y-1,5,3,Wine);p.Box(x-1,y-2,3,5,Wine);
    p.Box(x-2,y,5,1,c);p.Box(x,y-2,1,5,c);
    p.Point(x-1,y-1,Petal);p.Point(x+1,y+1,Rose);
    p.Point(x,y,Gold);
 }
 static void Leaf(P p,int x,int y,int dx){
    for(int i=0;i<6;i++){
       int l=x+i*dx,h=y-i/2,w=i==0||i==5?0:1;
       p.Box(l,h-w,1,w*2+2,Pine);p.Box(l,h-w,1,w+1,Sea);if(i>1&&i<5)p.Point(l,h-w,Sky);
    }
 }
 internal static void Paint(P p,int index){
    switch(index){
      case 16:Honey(p);break;
      case 17:Firefly(p);break;
      case 18:Rabbit(p);break;
      case 19:Crown(p);break;
      case 20:Key(p);break;
      case 21:River(p);break;
      case 22:Wolf(p);break;
      case 23:Shoes(p);break;
      case 24:Pillow(p);break;
      case 25:Memory(p);break;
      case 26: Archer(p); break;
      case 27: Shore(p); break;
      case 28: Harp(p); break;
      case 29: Soup(p); break;
      case 30: Laughter(p); break;
      case 31: Summer(p); break;
      case 32: Thread(p); break;
      case 33: Answers(p); break;
      case 34: ThousandMoons(p); break;
      case 35: Welcome(p); break;
      default:throw new ArgumentOutOfRangeException(nameof(index));
    }
 }
 static void Bee(P p,int x,int y,int side){
    for(int i=0;i<2;i++){
       int a=x+side*(2*i-1);p.Oval(a,y-2,1,1,i==0?Sky:Ivory);
    }
    p.Box(x-3,y,7,1,K);p.Box(x-2,y-1,5,3,K);
    p.Box(x,y-1,1,3,Gold);p.Box(x-2*side,y-1,1,2,Sun);p.Point(x+2*side,y-1,Ivory);
    p.Point(x+side,y-1,K);p.Point(x+side,y+1,K);p.Point(x-side*5,y+1,Gold);p.Point(x-side*7,y+1,Sun);
 }
 static void Honey(P p){
   // Stained glass rim, transparent rose facets around a gilded honeycomb.
   for(int j=0;j<25;j++){
     int r=j<2?9+j*2:j<5?12+(j-2)/2:j<11?14:24-j;
     int notch=j==0?5:j==1?3:j==2?2:j==3?1:0;
     for(int x=-r;x<=r;x++){
       int a=Math.Abs(x);if(a<notch)continue;
       int edge=r-a;int c=edge==0||j==0||notch!=0&&a==notch?K:
         edge==1||j==1||notch!=0&&a==notch+1?x<0?Sun:Gold:
         edge<4?j<10?Pink:Rose:j>=17?Wine:j<6?Rose:Carmine;
       p.Point(33+x,4+j,c);
     }
   }
   for(int r=0;r<3;r++)for(int c=0;c<(r==1?3:2);c++) {
       int x=33+7*c-(r==1?7:3),y=10+r*5;
       p.Oval(x,y,3,3,Brown);p.Box(x-3,y-1,7,3,Gold);p.Box(x-2,y-2,5,5,Gold);
       p.Box(x-1,y-3,3,7,Gold);p.Box(x-1,y-2,3,5,Rust);p.Box(x-2,y-1,5,3,Rust);
       p.Box(x-1,y+1,3,1,Gold);p.Box(x-1,y-2,3,1,Sun);p.Point(x-1,y-1,Ivory);
   }
   p.Box(32,22,2,4,Sun);p.Point(33,26,Gold);p.Oval(33,29,1,1,Gold);p.Point(33,28,Ivory);
   p.Box(24,7,3,1,Ivory);p.Line(22,10,24,8,Ivory);p.Line(41,17,44,14,Petal);
   Bee(p,16,21,1);Bee(p,49,6,-1);Star(p,25,5);Star(p,43,23,Petal);
 }
 // Las manos recogen el río en dos alturas distintas.
 static void Hand(P p,int outer,int y,int d){
    string[] rows={
      "...kkk..............",
      "..klplkk............",
      "..kpppllk...........",
      "..krmppllk....kkkk..",
      "kkkrrmpplkkkkkllplk.",
      "kiikrrmppplllppmmrk.",
      "kqikvrmmpppmmmrrkk..",
      "kiemkvrrmmmmmrrk....",
      "kiegkkvrrrrrvkk.....",
      ".kqygkkkkkkkk.......",
      "..kiyggkk...........",
      "...kkiikk...........",
      ".....kk............."};
    for(int j=0;j<rows.Length;j++)for(int i=0;i<rows[j].Length;i++){
      int n=Keys.IndexOf(rows[j][i]);if(n>=0)p.Point(outer+i*d,y+j,Palette[n]);
    }
    p.Point(outer+3*d,y+7,Ivory);p.Line(outer+7*d,y+4,outer+10*d,y+6,Petal);
 }
 static void Firefly(P p){
    for(int i=0;i<2;i++){
      int x=i==0?15:50;int d=i==0?1:-1;
      p.Line(x,6,x+4*d,3,Grape);p.Line(x+4*d,3,x+8*d,8,Grape);
      p.Point(x,6,Petal);p.Point(x+4*d,3,Ivory);p.Point(x+8*d,8,Gold);
    }
    p.Oval(34,14,8,8,0xc4576a);p.Oval(34,14,6,6,0xec8954);p.Oval(34,14,4,4,Gold);
    Stamp(p,23,2,
    ".....cc.......kk......",
    "....cwwac..k.k........",
    "....cwwaac..k..kk.....",
    ".....cwaackkkk........",
    "......cacckykbkkkk....",
    ".ttt...ctkgkgkkcaack..",
    "cwwaaactkggkkkcaawwac.",
    "caaaaactkgggk...caaac.",
    ".ccctttkyyyygk...ctt..",
    ".......gywwyyg........",
    "......gywwwwyg........",
    ".......gywwyg.........",
    "........gyyg..........");
    Star(p,33,14);Star(p,45,15);Star(p,18,12,Sky);
    // One longer open hand supporting a speck of light.
    Stamp(p,15,17,
     ".......................kkk...kkk....",
     "...........kkkkk......klllk.klllk...",
     "..........kllpllk....klppmkkppmmk...",
     ".....kkkk.kmpplllkkkkppmmmppmmrk....",
     "....kikgkkrmppplllllpppmmmmmrrk.....",
     "...kqikygkrmmppppppppmmmmrrrkk......",
     "..kqiikkgkvrmmmppppmmmmrrrkk........",
     ".kittikkegkvrrmmmmmmmrrrkk...........",
     "kiqqiikgyykvvrrrrrrrrkkk............",
     "kqiiikkkggkzzvvvvvkkk...............",
     "kiiikk..kkkkkkkkkk..................",
     "kkk.................................");
    p.Point(33,18,Ivory);p.Box(31,21,5,1,Sun);
 }
 static void Rabbit(P p){
   p.Oval(33,29,15,2,Plum);p.Oval(33,28,12,2,K);
   Stamp(p,21,1,
    ".....kkkk...............",
    "....kwwwek..............",
    "....kwplwk.......kkkk...",
    "....kwpmwk.....kkwwwwk..",
    "....kwpmwek...kwwpllwk..",
    "....kwpmwehkkkwwpmmwek..",
    "....kwplwwwwwwwwplehk...",
    "....kewwwwwwwwweeehk....",
    "....kwwwwwwwwwwwehk.....",
    "...kwwwwwwwwwwwwwek.....",
    "...kwwewwwwwwwwewek.....",
    "...kwwkkwwwwwkkwwek.....",
    "...kwwkkwwwwwkkwwek.....",
    "...kwplwwpmpwwplwek.....",
    "....kwewwwwwwwwehk......",
    ".....kheewwwweehk.......",
    "......krrrrrrrrk........",
    ".....kmpgggygpmrk.......",
    "....kwwhwwgwwhewk.......",
    "...kwwwehwwwhwewek......",
    "...kweehmmpmmhewek......",
    "...khhehmmmmmheehk......",
    "....kkewwmmmwwehk.......",
    "...kkkewwwmwweehkkk.....",
    "..kwwwekwwwweehkewwk....",
    "..kwppwkewweehkwppwk....",
    "..kweeehkheeehkweehk....",
    "...kkkkkkkkkkkkkkkk.....");
   p.Box(27,5,3,3,0xe8a277);p.Line(27,5,29,7,Brown);p.Line(29,5,27,7,Brown);
   p.Box(31,21,2,1,Petal);p.Box(35,21,1,1,Petal);
   Bloom(p,18,25);Leaf(p,18,27,-1);Bloom(p,46,26);Leaf(p,46,28,1);
   Star(p,20,11,Petal);Star(p,47,8);
 }
 static void Butterfly(P p,int x,int y){
    Stamp(p,x-3,y-2,"yy...wy","gyg.yyg",".gbkbg.",".yykgy.",".g.k.g.");
 }
 static void Crown(P p){
    for(int i=0;i<3;i++){
      int x=36+i*8,y=23-i%2*3;
      p.Box(x,y,8,6+i%2*3,K);p.Box(x+1,y+1,6,5+i%2*3,Plum);
      p.Box(x+2,y+2,2,2,Sun);p.Box(x+5,y+2,1,2,Gold);
      for(int a=0;a<5;a++)p.Box(x+a,y-a,9-2*a,1,a==4?Pink:Carmine);
      p.Line(x,y,x+4,y-4,Petal);
    }
    p.Box(36,29,24,1,Wine);
    Stamp(p,12,4,
      "...........y...........",
      "..........gyg..........",
      "...........g...........",
      ".y........gyg........y.",
      "ygy......gywyg......ygy",
      ".g..gg...gyyyg...gg..g.",
      ".yg.gyg.gyypyyg.gyg.gy.",
      ".bygygggyymrmyygggygyb.",
      "..byybyyggmrmgbyybyyb..",
      "..bgmbgggbbgbbgggbmgb..",
      "...bgggbbbbbbbbbgggb...",
      "...kyyyyyyyyyyyyyyyk...",
      "...kgbbgmmgggmmbbggk...",
      "....byyyygggggggggb....",
      ".....kkkkkkkkkkkkk.....");
    p.Box(29,17,7,4,0x943354);p.Point(29,17,Sun);
    p.Box(28,18,2,2,Gold);p.Box(33,16,2,1,Sun);
    for(int n=0;n<12;n++){int x=29+n,y=19+(n*5)%6;p.Point(x,y,n%2==0?Gold:Sun);}
    Butterfly(p,36,14);Butterfly(p,44,10);Butterfly(p,51,5);
    Star(p,18,20);Star(p,30,4,Petal);
 }
 static void Key(P p){
   for(int i=0;i<3;i++){
     int x=14+14*i,y=i==1?26:22;
     p.Line(x,y,x+5,y+4,Pine);p.Line(x+5,y+4,x+10,y-2,Sea);
     Leaf(p,x+4,y+4,-1);Leaf(p,x+8,y+2,1);
   }
   p.Oval(23,16,9,9,K);p.Oval(23,16,8,8,Rust);p.Oval(23,15,7,7,Gold);
   p.Oval(23,16,5,5,Sun);p.Oval(23,16,4,4,Brown);p.Oval(23,16,3,3,Wine);p.Box(22,14,3,4,Sun);p.Box(21,15,5,2,Gold);p.Point(23,15,Ivory);
   p.Box(29,14,22,5,K);p.Box(30,15,20,3,Rust);p.Box(30,15,20,2,Gold);p.Box(31,15,18,1,Sun);
   for(int x=42;x<=48;x+=6){p.Box(x-1,18,5,5,K);p.Box(x,17,3,5,Rust);p.Box(x,17,2,4,Gold);p.Point(x,21,Sun);}
   p.Line(21,10,18,13,Ivory);p.Gem(30,16,3,true);p.Line(33,18,37,14,Sea);p.Line(37,14,41,18,Pine);
   Stamp(p,32,3,
      "......kkkkk.....",
      "....kkshhssk....",
      "....kbgkkhhsk...",
      "..gggggwkssssk..",
      "....kggbbbsssk..",
      "....kggbbbhhssk.",
      "....krmgggbshssk",
      ".....krraaggsssk",
      "......kpleek.ksk",
      ".......kkkk...kk",
      ".......b..b.....",
      "......bg..bg....");
   Bloom(p,16,20);Bloom(p,28,23);Bloom(p,44,24);Star(p,27,7);
 }
 static void River(P p){
    // The water bends like a ribbon from the high palm to the low palm.
    Hand(p,10,7,1);Hand(p,55,18,-1);
    for(int j=0;j<2;j++){
      int cx=j==0?23:43,cy=j==0?4:12;
      for(int r=1;r<=4;r++){
        p.Box(cx-r/2,cy+r,r+1,1,r==1?Sky:Blue);
        p.Point(cx-r/2,cy+r,Sky);
      }
      p.Oval(cx,cy+5,2,2,Blue);p.Box(cx-1,cy+4,2,2,Sky);p.Point(cx-1,cy+4,Ivory);
    }
    for(int i=0;i<=28;i++){
      double a=i/28.0;
      int y=10+(int)Math.Round(11*a-2.9*Math.Sin(6.283*a));
      int x=19+i,h=i<3||i>25?1:2;
      p.Box(x,y-h,1,2*h+1,Deep);
      p.Box(x,y-h,1,2*h,Blue);p.Box(x,y-h,1,h,Sky);
      p.Point(x,y-h,i%6<3?Ivory:Sea);
      if(i%6<4)p.Point(x,y+1,Sea);
    }
    p.Line(30,3,33,1,Gold);p.Line(33,1,36,3,Gold);
    p.Line(30,3,33,5,Gold);p.Line(36,3,33,5,Gold);p.Point(33,3,Ivory);
    p.Line(27,22,30,25,Gold);p.Line(30,25,33,22,Gold);p.Box(30,24,1,5,Sun);
    Star(p,20,10);Star(p,34,15,Sky);Star(p,44,21);Star(p,48,6,Sky);
    p.Point(28,17,Sky);p.Point(39,9,Sky);p.Point(38,12,Ivory);p.Point(34,27,Gold);
 }
 static void Wolf(P p){
   p.Oval(32,27,23,3,Plum);p.Oval(29,27,17,2,K);
   // A little fire behind his back and a dish of warm bread by his nose.
   Stamp(p,40,4,
     "......m.....",
     ".....rm.....",
     "....rmg.....",
     "....rggm....",
     "..m.rgggm...",
     "..mrggygm.m.",
     ".rmgwwyygmr.",
     ".rggwwwwgmr.",
     "..mgwwyygr..",
     "...rggggm...",
     "..fbbbbbbf..",
     ".bbffbbffbb.",
     ".kfbbbbbbfk.");
   Stamp(p,14,7,
     "......kk........k................",
     "......khk......khk...............",
     "......kshk...kkshk...............",
     "......ksphkkkhhphk...............",
     "......kshhhhhhhshkk..............",
     ".....kshhehhhehhshhkkkkkk........",
     ".....kshhhhshhhhesheeeeehkkk.....",
     "....khhwwhhshhwwhhshhhhhhhhhk....",
     "....khekkkehekkkehsshhhhhhhhhk...",
     "...khewwwwhewwwwwehsesssshhshsk..",
     "...kheeeeeekeeeeeesshssshhhsssk..",
     "....kshewkkkkweehshhssshhhsssskk.",
     ".....khewwkkwweehshhhsshhssshsek.",
     "......khhewwweeeeehhssshssshheek.",
     ".......ksheeehssshhhhhssseeeehk..",
     "......kkhheeeehhhhhhhhhheeeehk...",
     ".....kewwweeeeeeeeeeeeeeeeehk....",
     ".....keheeheeeeeeeeeehhhhhhk.....",
     "......kkkkkkkkkkkkkkkkkkkkk......");
   p.Oval(18,27,9,2,Brown);p.Oval(18,26,9,2,Gold);p.Oval(18,26,7,1,Sun);
   p.Oval(18,25,6,3,Rust);p.Oval(18,24,5,2,Gold);p.Line(14,24,16,22,Sun);p.Line(17,24,19,22,Sun);p.Line(20,24,22,22,Sun);
   p.Line(14,21,13,19,Petal);p.Point(14,18,Ivory);Star(p,33,6);
 }
 static void Shoes(P p){
    for(int i=0;i<2;i++){
     int x=14+i*12,y=13+i*5;
     Stamp(p,x,y,
       ".........kkkkk..",
       "........kplllmk.",
       "........kpkrrmk.",
       ".....kkkmkkrvmk.",
       "...kkpplmkkrvmk.",
       "..kplwlpmmkvmpk.",
       ".kpwllpppmmpmpk.",
       "kpllpplppmmmmrk.",
       "kmmpppmmmmrrrvk.",
       ".krmmmmrrrrvvk..",
       "..kyggggbbbbk...",
       "...kkkkkkkkk....");
     p.Oval(x+8,y+4,2,1,Carmine);p.Oval(x+11,y+4,2,1,Carmine);p.Box(x+9,y+3,2,2,Sun);
     p.Point(x+6,y+3,Petal);p.Point(x+12,y+3,Petal);
    }
    for(int i=0;i<3;i++){
      int x=34+i*5,y=14-i*4+(i%2)*4;
      p.Box(x,y,2,3,Gold);p.Point(x,y+4,Gold);p.Point(x,y,Ivory);
    }
    Leaf(p,45,9,1);Bloom(p,45,8);Bloom(p,52,5,Petal);Bloom(p,28,7);
    p.Line(28,10,27,13,Sea);Leaf(p,28,13,1);Star(p,18,8);Star(p,44,22);
 }
 static void Pillow(P p){
   p.Oval(34,14,18,12,0x392147);
   p.Oval(26,9,6,6,Gold);p.Oval(26,9,5,5,Sun);p.Oval(28,7,5,5,0x392147);
   Star(p,32,5,Petal);Star(p,21,12);Star(p,47,12);
   // The peaks meet the pillow along the line of its top seam.
   for(int q=0;q<3;q++){
     int cx=q==0?26:q==1?42:33,h=q==0?9:q==1?8:15;
     for(int j=0;j<=h;j++){
       int y=21-h+j,w=j*4/5;
       for(int x=-w;x<=w;x++){
          int c=x<0?Amethyst:Grape;
          if(x<-w+2)c=Lilac;if(x>0&&x<j/3)c=Plum;if(x<0&&j>=7&&((x+j)%5==0))c=Grape;
          if(j<4+(x+24)%4 || (x<=0&&x>-w+1&&x<-w+4))c=x<0?Ivory:Silver;
          if(x==0&&j<4)c=Ivory;
          p.Point(cx+x,y,c);
       }
     }
   }
   Stamp(p,36,3,
    ".....rmm..",
    ".....g....",
    "..p.gyg.p.",
    ".rp.ggg.pr",
    "rppgbbbgpp",
    ".eekhehkee",
    ".gehyehyeg",
    ".eeheehhee",
    ".eehggghee",
    ".ehhygyhhe",
    "khhhygyhhk");
   for(int x=-19;x<=19;x++){
     int y=20+(int)Math.Round(1.7*Math.Cos(x/6.0));
     int h=7-Math.Abs(x)/6;
     p.Box(33+x,y,1,h+2,Plum);
     p.Box(33+x,y,1,h,Amethyst);
     p.Box(33+x,y,1,h-1,Lilac);p.Box(33+x,y,1,h-3,Silver);
     p.Point(33+x,y,Ivory);
     if(x%3==0)p.Point(33+x,y+h-2,Petal);
   }
   for(int s=-1;s<=1;s+=2){
      p.Oval(33+s*18,19,2,2,Ivory);p.Oval(33+s*18,25,2,2,Lilac);
      p.Point(33+s*18,25,Ivory);p.Line(33+s*19,25,33+s*20,28,Gold);
   }
 }
 static void Memory(P p){
    // Uneven cloud lobes with pools of rose-coloured light.
    p.Oval(33,26,17,5,Carmine);
    for(int i=0;i<7;i++){
       int x=14+6*i,y=22+Math.Abs(3-i)+i%2,r=4+i%3;
       p.Oval(x,y,r+1,r,Rose);p.Oval(x,y-1,r,r-1,Pink);
       p.Oval(x-1,y-2,r-1,r-2,Petal);
    }
    p.Oval(33,25,14,3,Pink);p.Oval(33,24,13,2,Wine);
    // Blue electric wings with a clear central spine.
    for(int sign=-1;sign<=1;sign+=2){
       for(int lobe=0;lobe<2;lobe++)for(int i=0;i<=14;i++){
          double t=i/14.0;
          int x=33+sign*(8+i-lobe*i/4);
          int y=lobe==0 ? 17-i*5/7 : 17+i/3;
          int r=(int)Math.Round(Math.Sin(Math.PI*t)*(lobe==0?4:3));
          p.Box(x,y-r-1,1,2*r+3,Deep);p.Box(x,y-r,1,2*r+1,Blue);
          p.Point(x,y-r,Sky);p.Point(x,y+r,Sky);if(r>0)p.Point(x,y+r/2,i%3==0?Ivory:Sky);if(r>=3)p.Point(x,y-1,Deep);
       }
    }
    // A curled, sleeping black cat outlined in gold.
    Stamp(p,20,9,
     ".g............g............",
     ".gy..........yg............",
     ".gbg........gbg............",
     ".gkbg.gggg.gbkg..gggggg....",
     ".gkkggzzzzggkkgggzzzzzzgg..",
     ".gkzzzzzzzzzzkgzzzzizzzzzg.",
     ".gzzkkkkkkkkzzkkkkkkkkkkzg.",
     "gkkkkkkkkkkkkkzkkkkkkkkkkkg",
     "gkykkykkkkykkygkkkkkkkzzkkg",
     "gkkgykkpmkkgykgkkkkkzzkkkzg",
     ".gkkkkkkkkkkkgkkkkkzkkkzzgb",
     "..ggkkkkkkkggzkkkkzkkzzggb.",
     "...gzzgggggzzggggggggggb...",
     "...gyyzgzyygzkkkkkkkzgb....",
     "....gbggbgbyggggggggb......");
    for(int i=0;i<92;i++){
       double t=i*2*Math.PI/92;
       int x=33+(int)Math.Round(Math.Cos(t)*8),y=5+(int)Math.Round(Math.Sin(2*t)*3);
       p.Point(x,y,i%7==0?Ivory:Gold);p.Point(x,y-1,Sun);
    }
    Star(p,25,5);Star(p,41,5);Star(p,54,15,Sky);Star(p,14,23);p.Box(23,18,2,1,Gold);p.Box(31,18,2,1,Gold);
 }

    static void Meadow(P p)
    {
        for(int x=3;x<63;x++){
            int y=26+((x*7)%5)/2;
            p.Box(x,y,1,32-y,Pine); p.Point(x,y,Sea);
            if(x%4==0)p.Line(x,y+1,x+2,y-2,Sea);
        }
        for(int i=0;i<4;i++){
            int x=11+14*i,y=23+i%3;
            p.Box(x,y,1,5,Sea); Leaf(p,x,28,i%2==0?1:-1);
            Bloom(p,x,y,i%2==0?Pink:Ivory);
        }
    }

    static void Archer(P p)
    {
        Meadow(p);
        for(int i=0;i<=36;i++){
            int x=15+i,y=9+(int)Math.Round(12*Math.Sin(i*Math.PI/36));
            int cy=8+(int)Math.Round(3*Math.Sin(i*Math.PI/36));
            p.Point(x,cy,Sun);
            p.Box(x,y-1,1,6,K);p.Box(x,y,1,4,Rust);p.Box(x,y,1,2,Gold);p.Point(x,y,Sun);
            if(i>13&&i<23)p.Box(x,y,1,4,i%2==0?Brown:Carmine);
        }
        p.Gem(33,23,3,true);
        for(int x=15;x<=51;x+=36){p.Oval(x,8,2,2,Gold);p.Point(x,7,Ivory);}
        Stamp(p,26,2,
          "aa..........aa","awac..k..k.cwa","caadc..kk.cdaa","ucaddckkkcddcu",
          ".udddckykcdddu","...uuckykcuu..","..caaqkykqaac.",".cwwaikgkiawwc",
          "..cai.kgk.iac.","...c...k...c..");
        Star(p,22,13);Star(p,45,5);Bloom(p,39,27,Sun);
    }

    static void Shore(P p)
    {
        for(int y=22;y<32;y++){
            p.Box(1,y,64,1,y%3==0?Blue:Deep);
            for(int k=0;k<4;k++)p.Box(2+(y*7+k*13)%55,y,2+y%5,1,k%2==0?Sea:Sky);
        }
        for(int i=0;i<4;i++)p.Line(17,21+i,46,23+i,i==0?Gold:i<3?Rust:K);
        p.Line(42,23,49,17,Brown);p.Line(42,22,48,17,Gold);Leaf(p,46,18,1);
        p.Box(34,4,1,18,Brown);p.Box(35,4,1,18,Sun);
        for(int i=0;i<15;i++){
            int w=2+Math.Min(9,1+i*2/3);
            p.Box(36,4+i,w,1,Carmine);p.Box(36,4+i,w-1,1,i>11?Pink:Petal);
            p.Point(35+w,4+i,Ivory);
        }
        p.Line(36,4,44,1,Gold);p.Line(36,5,42,4,Sun);
        Stamp(p,20,11,".......k..k.","........kk..","......kkkk..",".....kkkykkg",
          ".kkk..kkkk..","kzzkk.kkk...","kkkkkkk.....",".kk.k.kk....","k...k..k....","k...kk..k...");
        Star(p,18,8);Star(p,48,13);Star(p,31,28,Ivory);
    }

    static void Note(P p,int x,int y,int c)
    {
        p.Oval(x,y,2,1,c);p.Box(x+1,y-5,1,6,c);p.Line(x+1,y-5,x+4,y-4,c);p.Point(x-1,y,Ivory);
    }

    static void Harp(P p)
    {
        for(int i=0;i<6;i++){
            int x=25+3*i;
            p.Box(x,7+i%3,1,17-i%3,i==3?Ivory:i%2==0?Pink:Gold);
        }
        for(int k=0;k<5;k++){
            int c=k==0||k==4?K:k==1?Sun:k==2?Gold:Rust;
            p.Line(17+k,6,30+k,26,c);p.Line(41+k,5,41+k,26,c);
            for(int i=0;i<24;i++)p.Point(19+i,4+k+(int)Math.Round(2*Math.Sin(i*.23)),c);
        }
        p.Box(26,25,21,4,K);p.Box(27,25,19,3,Rust);p.Box(27,25,19,1,Sun);
        p.Gem(43,5,4,true);p.Gem(31,25,3);
        for(int i=0;i<3;i++){int y=9+6*i;p.Line(41,y+3,45,y,Sea);Leaf(p,44,y,1);}
        Bloom(p,43,16);Star(p,34,14);Note(p,15,19,Petal);Note(p,49,10,Sun);
    }

    static void Soup(P p)
    {
        for(int i=0;i<3;i++){
            int x=24+i*9;
            for(int y=1;y<10;y++)p.Point(x+(int)Math.Round(1.6*Math.Sin(y*.8+i)),y,Petal);
        }
        p.Oval(33,28,15,2,Plum);
        for(int x=17;x<50;x+=32){p.Oval(x,16,4,4,K);p.Oval(x,16,3,3,Gold);p.Oval(x,16,2,2,Plum);}
        for(int x=25;x<43;x+=16){p.Box(x-2,24,5,5,K);p.Box(x-1,25,3,3,Rust);}
        p.Oval(33,17,15,11,K);p.Oval(33,17,14,10,Wine);p.Oval(32,16,13,9,Carmine);
        p.Oval(31,16,11,7,Rose);p.Box(22,17,2,4,Petal);
        p.Oval(33,13,16,5,K);p.Oval(33,13,15,4,Gold);p.Oval(33,12,14,3,Rust);
        p.Oval(33,13,12,2,Sun);p.Line(38,13,49,3,Brown);p.Line(37,13,48,3,Gold);
        p.Oval(49,3,2,2,Rust);p.Oval(49,2,1,1,Sun);
        for(int i=0;i<3;i++){p.Oval(26+i*6,12+i%2,2,1,Grey);p.Point(26+i*6,11+i%2,Silver);}
        Leaf(p,31,13,-1);p.Box(35,12,2,2,Rose);
        Stamp(p,30,19,".yy.yy.","yywywyy","yyyyyyy",".yyyyy.","..ygy..","...g...");
        Star(p,15,23);Star(p,46,21,Petal);
    }

    static void Fairy(P p,int x,int y,int r,int c)
    {
        p.Oval(x,y,r+1,r+1,Plum);p.Oval(x,y,r,r,c);p.Oval(x,y,r-1,r-1,Grape);
        p.Box(x-2,y-r,4,1,Ivory);p.Point(x-r+1,y-2,Ivory);
        Stamp(p,x-5,y-4,
          "....yyy....","aw..ywy..wa","cwa.gpg.awc",".ac..p..ca.",
          "...ppppp...","..aqmpmqa..",".ca.mpm.ac.","...plllp...","....y.y....");
    }

    static void Laughter(P p)
    {
        Fairy(p,17,19,7,Sky);Fairy(p,47,17,7,Pink);Fairy(p,32,11,10,Sun);
        for(int i=0;i<3;i++){int x=27+i*5,y=26+i%2*2;p.Oval(x,y,2,2,Petal);p.Oval(x,y,1,1,Carmine);p.Point(x-1,y-1,Ivory);}
        Star(p,43,5);Star(p,20,6,Petal);Star(p,43,26);
    }

    static void Summer(P p)
    {
        p.Box(11,3,13,19,K);p.Box(12,4,11,17,Deep);
        for(int i=0;i<15;i++)p.Point(12+(7*i)%11,4+(9*i)%17,Ivory);
        p.Box(17,4,1,17,Rust);p.Box(12,12,11,1,Rust);p.Box(10,21,15,2,Gold);
        p.Box(40,11,17,17,K);p.Box(41,12,15,15,Plum);p.Box(39,10,19,2,Rust);p.Box(40,10,17,1,Gold);
        for(int x=42;x<=54;x++){
           int h=3+(6-Math.Abs(x-48))+(x*5)%4;
           p.Box(x,26-h,1,h,Carmine);p.Box(x,28-h,1,h-2,Gold);p.Box(x,30-h,1,h-4,Sun);
        }
        p.Box(39,26,20,2,Brown);
        Stamp(p,20,4,
          "..a.......a......","...c.....c.......","....t...t........","....kkkkk........",
          "...kccaaack......","..kcacccewkk.....","..kctcccywkk.....","..ktccccttck.....",
          "...kttcaaaak.....","....kkttkk.......",".....kcck........","....kccck........",
          "..kkkccctkk......",".kccktcttck......","katcktctcck......","kctcttttck.......",
          ".ktctttck........","..kkkkkk.........","..kc..kc.........",".kc....kc........",
          ".kc.....kc.......","kcttt..kcttt.....");
        p.Line(34,15,43,6,Brown);p.Line(34,16,43,7,Gold);p.Oval(34,17,4,5,K);p.Oval(34,17,3,4,Rust);
        p.Oval(34,18,3,2,Gold);p.Box(33,16,2,3,Brown);p.Line(29,11,42,21,Petal);
        Note(p,45,6,Sun);Note(p,14,27,Petal);Star(p,36,4);
    }

    static void Thread(P p)
    {
        p.Box(9,4,45,24,K);
        for(int pass=0;pass<2;pass++){
            int c=pass==0?Grape:Lilac;
            p.Line(10,5+pass,49,5+pass,c);p.Line(10,26+pass,52,26+pass,c);
            p.Line(10,6,10,18,c);p.Line(15,11+pass,15,26,c);
            p.Line(20,6,20,16,c);p.Line(20,21+pass,30,21+pass,c);
            p.Line(30,11,30,21,c);p.Line(26,11+pass,35,11+pass,c);
            p.Line(35,16+pass,42,16+pass,c);p.Line(39,6,39,11,c);
        }
        int[] xs={9,12,12,17,17,24,24,26,26,33,33,46,46,54};
        int[] ys={22,22,8,8,18,18,14,14,24,24,13,13,16,16};
        for(int i=1;i<xs.Length;i++){
            int a=xs[i-1],b=ys[i-1],x=xs[i],y=ys[i];
            p.Line(a,b,x,y,Sun);p.Line(a+1,b+1,x+1,y+1,Gold);
        }
        Stamp(p,44,8,
          "...kk...kk...","..kwwk.kwwk..","kkkwpk.kpwkkk","kwkwwkkwwwkwk",
          "kpwwwwwwwwwpk","kwwwwpppwwwwk",".kwwpppppwwk.",".kwwpppppwwk.",
          "..kwwwppwwwk.","...kewwwwwehk","...kheeeehhhk","....khheeehhk");
        Star(p,12,12);Star(p,26,22);Star(p,40,13);Star(p,52,22);
    }

    static void Answers(P p)
    {
        Meadow(p);
        p.Line(13,8,25,24,K);p.Line(14,8,26,24,Gold);
        p.Oval(13,7,3,3,Rust);p.Oval(13,7,2,2,Plum);p.Box(11,4,5,1,Sun);
        Stamp(p,19,18,"...kkk.....","..kewhkk...","..kweeehkk.",".keeehhssk.",
              ".khehhsssk.",".khhsssskk.","..ksssssk..","...kkkkk...");
        for(int d=-2;d<=2;d++)
            p.Line(41+d,25,55+d,8,d==-2||d==2?K:d==-1?Ivory:d==0?Silver:Grey);
        p.Line(39,16,48,23,Gold);p.Line(39,17,48,24,Rust);
        p.Line(43,20,39,26,Brown);p.Gem(39,26,2,true);
        p.Box(31,12,4,17,Brown);p.Box(32,12,1,15,Gold);p.Line(32,17,26,10,Rust);p.Line(33,18,41,11,Rust);
        for(int i=0;i<3;i++){
            int x=24+i*9,y=i==1?7:11;
            p.Oval(x,y,7,5,Pine);p.Oval(x,y-1,6,4,Sea);p.Oval(x-2,y-2,3,2,Sky);
            Bloom(p,x+2,y,Pink);
        }
        Star(p,34,10);Star(p,45,5);
    }

    static void ThousandMoons(P p)
    {
        p.Oval(33,15,23,15,K);
        p.Oval(33,15,22,14,Rust);
        p.Oval(33,15,21,13,Gold);
        p.Oval(33,15,20,12,Sun);
        p.Oval(33,15,19,12,Deep);
        for(int i=0;i<4;i++){
            int x=22+6*i;
            p.Line(x,9,x+3,6,Blue);p.Line(x+4,24,x+8,20,Blue);
        }
        int[] edgeX={13,20,30,46,52,44,29,21},edgeY={16,4,1,4,14,26,29,26};
        for(int i=0;i<8;i++){
            int x=edgeX[i],y=edgeY[i],u=(x+33)/2+(i%2==0?2:-2),v=(y+15)/2+(i%2==0?2:-2);
            for(int j=-1;j<=1;j++){
                int c=j==1?Sky:K;
                p.Line(33+j,15-j,u+j,v-j,c);p.Line(u+j,v-j,x+j,y-j,c);
            }
        }
        int[] xs={23,34,45,40,27,19},ys={12,7,11,21,23,19};
        for(int i=0;i<xs.Length;i++){
            int x=xs[i],y=ys[i],r=i%2==0?3:2;
            p.Oval(x,y,r+1,r+1,Deep);p.Oval(x,y,r,r,Sun);
            p.Oval(x-1,y-1,r-1,r-1,Ivory);p.Point(x+1,y+1,Gold);
        }
        p.Gem(33,15,3,true);
        Star(p,14,8);Star(p,49,6);Star(p,49,23,Sky);Star(p,18,25);
    }

    static void Welcome(P p)
    {
        p.Oval(34,11,13,11,K);p.Box(21,11,27,18,K);p.Oval(34,11,12,10,Rust);p.Box(22,11,25,17,Rust);
        p.Oval(34,11,10,9,Gold);p.Box(24,11,21,17,Gold);p.Oval(34,11,8,7,Sun);p.Box(26,11,17,17,Sun);
        p.Box(27,10,14,17,Ivory);p.Box(13,28,40,2,Brown);p.Box(19,28,31,1,Gold);
        p.Box(25,30,17,1,Sun);p.Line(24,9,31,6,Brown);p.Box(24,10,8,17,Brown);
        for(int x=24;x<32;x++)p.Box(x,9-(x-24)/3,1,18+(x-24)/3,x%2==0?Rust:Brown);
        p.Box(29,17,2,2,Sun);
        Stamp(p,16,10,
          "..........kk.................",
          ".........kygkkkkk...kk.......",
          ".........kgbggyyggkkbgk......",
          "........kgbgggyyyggbbbk......",
          "........kbfgggyyyggbfkk......",
          "........kbfkkggykkgbbk.......",
          "........kbeyywwwyygebk.......",
          ".........kewwkkkwwwek........",
          "..........keewkwweek.........",
          "......kkkkkheeeeekk..........",
          ".....kgbbbrmggggmrk..........",
          "..kkkgggbgggbgyggbk..........",
          ".kggbgggbgggbgeeggbk.........",
          "kehbbbbbggggbeeeegbk.........",
          "kwehhbbgggbggbeeggbk.........",
          ".kweehhhbbbeehhheekk.........",
          "..kkkkkkkkkkkkkkkkk..........");
        p.Line(13,24,16,23,Gold);p.Line(15,19,17,21,Petal);
        Star(p,14,27);Star(p,50,22);Star(p,37,7,Gold);
        Stamp(p,42,8,"pp.pp","pplpp",".pmp.","..m..");
    }
}
