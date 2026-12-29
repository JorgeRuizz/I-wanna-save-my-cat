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
 canvas=new B(S*688,S*820);
 g=D.Graphics.FromImage(canvas);g.InterpolationMode=D2.InterpolationMode.NearestNeighbor;g.PixelOffsetMode=D2.PixelOffsetMode.Half;
 g.TextRenderingHint=D.Text.TextRenderingHint.AntiAliasGridFit;
 g.Clear(S==2?Hex(0x120f20):C.Transparent);
 for(int i=0;i<12;i++){
 int x=15+i%4*169,y=16+i/4*269;
 var kind=(RiftCurseKind)i;
 var t=CurseFolio.TextFor(kind);
 Draw(CurseFolio.Frame,x,y,152,232);
 Draw(CurseIconFactory.Backdrop,x+10,y+26,132,64);
 Draw(CurseFolio.Illustration(kind),x+10,y+26,132,64);
 Label(l==0?"MALDICIÓN":"CURSE",x,y+9,11,0xffdc82,true,0,152);
 Center(t.title,x,y+92,24,11,0xffecff,true,131);
 Center(t.story,x,y+120,58,11,0x241534,false,118);
 Draw(i<9?CurseIconFactory.For(kind):NewDark.Seal(i),x+14,y+186,32,32);
 Label(t.attribute,x+49,y+188,10,0xe5b9ff,true,0,92);
 Label(t.value,x+49,y+206,10,0xffdc82,true,0,92);
 using(var b=new D.SolidBrush(Hex(0x0e091a))) g.FillRectangle(b,S*(x+2),S*(y+232),S*148,S*13);
 int visible=144-15*(i%9);
 float k=Mathf.Clamp01((visible/148f-.2f)/.25f);
 g.SetClip(new D.Rectangle(S*(x+2),S*(y+232),S*visible,S*13));Draw(CurseFolio.TimeBar,x+2,y+232,148,13,false,0,Color.Lerp(new Color(1,.72f,.44f),Color.white,k));g.ResetClip();
 using(var b=new D.SolidBrush(Hex(0xf2e0ff))) g.FillRectangle(b,S*(x+visible),S*(y+232),S*2,S*13);
 for(int j=1;j<=4;j++)using(var b=new D.SolidBrush(Hex(0x0e091a))) g.FillRectangle(b,S*(x+2+30*j),S*(y+234),S,S*9);
 for(int j=0;j<i%3;j++) Draw(CurseFolio.WaitingMark,x+138-16*j,y+246,11,11);
 if(S==5){
 using(var card=canvas.Clone(new D.Rectangle(S*x,S*y,152*S,232*S),D.Imaging.PixelFormat.Format32bppArgb)){
 card.Save((l==0?"ES":"EN")+"_Curse"+i+".png",D.Imaging.ImageFormat.Png);
 }}
 }
 if(S==2)canvas.Save("Maldiciones"+(l==1?"EN":"")+S+"x.png",D.Imaging.ImageFormat.Png);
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
