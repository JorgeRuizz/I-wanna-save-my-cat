using UnityEngine;

using System;
using System.Collections.Generic;
using D=System.Drawing;
using D2=System.Drawing.Drawing2D;
using B=System.Drawing.Bitmap;
using C=System.Drawing.Color;
using A=BalanceBookArt;




static class QA {
  static int S=2;
  static B canvas;
  static D.Graphics g;
  static D.Text.PrivateFontCollection faces;
  static D.FontFamily face;
  static C ColorOf(Color c)=> C.FromArgb((int)Math.Round(c.a*255),(int)Math.Round(c.r*255),(int)Math.Round(c.g*255),(int)Math.Round(c.b*255));
  static C Hex(int c)=>C.FromArgb((c>>16)&255,(c>>8)&255,c&255);
  static void Draw(Sprite sp,int x,int y,int w,int h,bool flip=false,int edge=0,Color? tint=null){
   var t=sp.texture;
   using(var img=new B(w,h)){
    for(int j=0;j<h;j++)for(int i=0;i<w;i++){
       int u=map(i,w,t.width,edge),v=map(j,h,t.height,edge);
       if(flip)u=t.width-1-u;
       var c=t.p[(t.height-1-v)*t.width+u];
       img.SetPixel(i,j,ColorOf(tint.HasValue?c*tint.Value:c));
    }
    g.DrawImage(img,new D.Rectangle(S*x,S*y,S*w,S*h),0,0,img.Width,img.Height,D.GraphicsUnit.Pixel);
   }
  }
  static int map(int i,int len,int span,int edge){
    if(edge==0)return (int)((i+.5)*span/len);
    if(i<edge)return (int)((i+.5)*8/edge);
    if(i>=len-edge)return span-8+(int)((i-len+edge+.5)*8/edge);
    return 8+(int)((i-edge+.5)*(span-16)/(len-edge*2));
  }
  static float width(string str,D.Font f)=>g.MeasureString(str,f,2000,D.StringFormat.GenericTypographic).Width/S;
  static float maxLeft=0;
  static float measure(string s,float pt){
     using(var f=new D.Font(face,S*pt,D.FontStyle.Regular,D.GraphicsUnit.Pixel)){
         return width(s,f)+1;
     }
  }
  static int Label(string txt,int x,int y,float pt,int ink,bool bold=false,int wrap=0,int center=0,int dy=14){
    using(var f=new D.Font(face,S*pt,D.FontStyle.Regular,D.GraphicsUnit.Pixel))
    using(var br=new D.SolidBrush(Hex(ink))){
      string line="";
      foreach(string word in txt.Split(' ')){
         string test=line.Length==0?word:line+" "+word;
         if(wrap>0&&width(test,f)>wrap){write(line);line=word;}else line=test;
      }
      write(line);return y;
      void write(string t){
        float measureWidth=width(t,f)+(bold?1:0);
        if(x==92)maxLeft=Math.Max(maxLeft,measureWidth);
        if(center>0&&measureWidth>center)Console.WriteLine("CENTER OVERFLOW: "+t+" "+measureWidth+"/"+center);
        if(wrap>0&&measureWidth>wrap+1)Console.WriteLine("WRAP OVERFLOW: "+t+" "+measureWidth+"/"+wrap);
        float l=x+(center>0?(center-width(t,f))/2:0);
        g.DrawString(t,f,br,l*S,y*S,D.StringFormat.GenericTypographic);
        if(bold)g.DrawString(t,f,br,l*S+S/2f,y*S,D.StringFormat.GenericTypographic);
        y+=dy;
      }
    }
  }

public static void Main(string[] args){
 faces=new D.Text.PrivateFontCollection();faces.AddFontFile(args[0]);face=faces.Families[0];
 for(S=2;S<=5;S+=3) for(int l=0;l<2;l++){
 GameLanguage.IsEnglish=l==1;
 canvas=new B(S*688,S*1088);
 g=D.Graphics.FromImage(canvas);g.InterpolationMode=D2.InterpolationMode.NearestNeighbor;g.PixelOffsetMode=D2.PixelOffsetMode.Half;
 g.TextRenderingHint=D.Text.TextRenderingHint.AntiAliasGridFit;
 g.Clear(S==2?Hex(0x120f20):C.Transparent);
 for(int i=0;i<16;i++){
 int x=15+i%4*169,y=16+i/4*269;
 Draw(BlessingFolio.Frame,x,y,152,232);
 Draw(BlessingFolio.Illustration(i),x+10,y+26,132,64);
 Label(l==0?"BENDICIÓN":"BLESSING",x,y+9,11,0xffd67e,true,0,152);
 Center(BlessingFolio.Title(i),x,y+92,24,11,0xffedda,true,131);
 Center(BlessingFolio.Quote(i),x,y+120,58,11,0x3f1730,false,118);
 Sprite[] icons={ShopStatIconFactory.WingedBoot,ShopStatIconFactory.Broadhead,ShopStatIconFactory.Hourglass,ShopStatIconFactory.Dagger,ShopStatIconFactory.Clover,ShopStatIconFactory.Heart,ShopStatIconFactory.Quiver,ShopStatIconFactory.CritStar};
 Draw(icons[(i%4)+(i>=8?4:0)],x+13,y+188,28,28);
 string[] labels=l==0?new[]{"Velocidad","Daño de flecha","Carga del arco","Daño de daga","Suerte","Vida máxima","Carcaj","Crítico"}:new[]{"Speed","Arrow damage","Draw speed","Dagger damage","Luck","Max health","Quiver","Crit chance"};
 int n=1+i%4;
 Label(labels[(i%4)+(i>=8?4:0)]+"  +"+n,x+43,y+188,10,0xffedda,true,0,97);
 for(int j=0;j<10;j++)Draw(BlessingFolio.Pip(j<3?1:j<3+n?2:0),x+42+10*j,y+206,9,11);
 using(var b=new D.SolidBrush(Hex(0x42152b))) g.FillRectangle(b,S*(x+2),S*(y+232),S*106,S*13);
 g.SetClip(new D.Rectangle(S*(x+2),S*(y+232),S*(98-9*(i%8)),S*13));Draw(BlessingFolio.TimeBar,x+2,y+232,106,13); g.ResetClip();
 for(int j=1;j<=4;j++)using(var b=new D.SolidBrush(Hex(0x1f1228))) g.FillRectangle(b,S*(x+2+21*j),S*(y+234),S,S*9);
 Label(TimeSpan.FromSeconds(113-10*(i%8)).ToString(@"m\:ss"),x+112,y+232,10,0xffedda,true,0,40);
 if(S==5){
 using(var card=canvas.Clone(new D.Rectangle(S*x,S*y,152*S,232*S),D.Imaging.PixelFormat.Format32bppArgb)){
 card.Save((l==0?"ES":"EN")+"_Blessing"+i+".png",D.Imaging.ImageFormat.Png);
 }}
 }
 if(S==2)canvas.Save("Cartas"+(l==1?"EN":"")+S+"x.png",D.Imaging.ImageFormat.Png);
 g.Dispose();canvas.Dispose();
 }
}
static void Center(string t,int x,int y,int h,int size,int c,bool bold,int w){
 int rows;
 do{
  string line="";rows=1;
  foreach(string word in t.Split(' ')){
  string next=line==""?word:line+" "+word;
  if(measure(next,size)>w){rows++;line=word;}else line=next;
  }
  if(rows*(size+1)<=h||size<=8)break;
  size--;
 }while(true);
 if(rows*(size+1)>h) throw new Exception(t);
 int gap=(h>30?Math.Min(3,(h-rows*size)/rows):1);
 int bottom=Label(t,x,y+(h-rows*(size+gap))/2-1,size,c,bold,w,152,size+gap);
 if(bottom>y+h+1)Console.WriteLine("CHECK "+t);
}
}
