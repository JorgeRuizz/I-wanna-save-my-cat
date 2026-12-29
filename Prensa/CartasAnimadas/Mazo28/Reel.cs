using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Linq;
using System.Text;

class CardReel {
    static Color Hex(int x)=>Color.FromArgb(unchecked((int)0xff000000)|x);
    static Bitmap surface;
    static void Pixel(int x,int y,int rgb) {
        if(x>=0&&y>=0&&x<surface.Width&&y<surface.Height)surface.SetPixel(x,y,Hex(rgb));
    }
    static void Rect(int x,int y,int w,int h,int rgb){
        for(int i=x;i<x+w;i++)for(int j=y;j<y+h;j++)Pixel(i,j,rgb);
    }
    static void Star(int x,int y,int k,int c){
        Rect(x-k,y,2*k+1,1,c);
        Rect(x,y-k-1,1,k*2+3,c);
        Pixel(x,y,0xffecc1);
    }
    static void Gem(int x,int y,int r){
        for(int u=-r;u<=r;u++)
        for(int v=-r;v<=r;v++){
            int w=Math.Abs(u)+Math.Abs(v);
            if(w>r)continue;
            Pixel(x+u,y+v,w==r?0x301d44:w==r-1?(v<=0?0xe9ae62:0x99503a):w==r-2?0x120d23:
                v<=0?(u<=0?0xf2baff:0xaf6aeb):(u<=0?0x953bd8:0x533284));
        }
        Pixel(x-1,y-1,0xffecff);
    }
    static Bitmap Back(int w,int h){
        surface=new Bitmap(w,h,PixelFormat.Format32bppArgb);
        var rng=new Random(1752);
        int[] colors={0x0b0919,0x100d21,0x18102d,0x221437,0x29183f,0x311952,0x422364,0x572c77,0x69378d,0x8544a3};
        for(int x=0;x<w;x++) for(int y=0;y<h;y++){
            double a=(x-w/2.0)/(w*.5),b=(y-h/2.0)/(h*.5);
            double theta=Math.Atan2(b,a);
            double radial=Math.Sqrt(a*a+b*b);
            double wave=Math.Cos(28*theta+0.7*Math.Sin(theta*11)+radial*.6)+.4*Math.Cos(37*theta);
            double q=10.5-8.3*radial+.9*wave+((x+y)%2)*.28;
            Pixel(x,y,colors[Math.Max(0,Math.Min(colors.Length-1,(int)q))]);
        }
        for(int i=0;i<w*h/140;i++){
            int x=rng.Next(2,w-2),y=rng.Next(2,h-2);
            Pixel(x,y,i%13==0?0xf4b873:i%7==0?0xbc89e2:i%3==0?0x644693:0x482868);
        }
        for(int side=0;side<2;side++){
            int s=side==0?1:-1,x0=side==0?0:w-1;
            for(int j=0;j<2;j++){
                int d=j==0?1:-1, y0=j==0?0:h-1;
                for(int i=0;i<18;i++){
                    Pixel(x0+4*s,y0+(4+i)*d,0x845033);
                    Pixel(x0+(4+i)*s,y0+4*d,0x845033);
                }
                for(int i=0;i<9;i++){
                    Pixel(x0+(7+i)*s,y0+(15-i)*d,0xa26a3e);
                    Pixel(x0+(6+i)*s,y0+6*d,0x43294e);
                    Pixel(x0+6*s,y0+(6+i)*d,0x43294e);
                }
                Gem(x0+7*s,y0+7*d,5);
                Pixel(x0+24*s,y0+4*d,0xffcb70);
                Pixel(x0+4*s,y0+24*d,0xffcb70);
                Star(x0+15*s,y0+d*(side==j?39:65),1,0xdb9fff);
                Star(x0+8*s,y0+d*(side==j?80:47),1,0x9164ce);
            }
            Gem(x0+10*s,h/2,6);
            for(int i=0;i<2;i++){
                int d=i==0?1:-1;
                Rect(x0+10*s,h/2+8*d,1,1,0xffca80);
                for(int a=0;a<14;a++)Pixel(x0+10*s,h/2+(11+a)*d,0x8a608b);
                Pixel(x0+10*s,h/2+26*d,0xd09974);
            }
        }
        return surface;
    }
    static PrivateFontCollection fonts=new PrivateFontCollection();
    static void Caption(Graphics g,string text,int y,int fontSize,int maxw,int color,int shadow,int weight=2){
        g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        for(int size=fontSize;size>=26;size-=2){
            using(var font=new Font(fonts.Families[0],size,FontStyle.Regular,GraphicsUnit.Pixel)){
                int w=(int)Math.Ceiling(g.MeasureString(text,font,2000,StringFormat.GenericTypographic).Width);
                if(w>maxw)continue;
                int x=(1080-w)/2;
                using(var br=new SolidBrush(Hex(0x100b20)))
                for(int a=-4;a<=4;a+=4)for(int b=-4;b<=12;b+=4)
                g.DrawString(text,font,br,x+a,y+b,StringFormat.GenericTypographic);
                using(var br=new SolidBrush(Hex(shadow)))
                for(int a=-weight;a<=weight;a++)g.DrawString(text,font,br,x+a,y+5,StringFormat.GenericTypographic);
                using(var br=new SolidBrush(Hex(color)))
                for(int a=-weight;a<=weight;a++)g.DrawString(text,font,br,x+a,y,StringFormat.GenericTypographic);
                return;
            }
        }
    }

    const int Frames=336;
    const double Tau=2*Math.PI;
    static int Round(double n)=>(int)Math.Round(n);
    static void Wings(int f){
        double a=f*Tau/Frames;
        double flap=Math.Cos(30*a);
        int cx=108+Round(2*Math.Sin(5*a));
        int cy=26+Round(1.7*Math.Sin(10*a)+.8*Math.Sin(30*a+.5));
        int span=Round(16.7+1.8*Math.Sin(30*a-.45));
        int open=Round(6.5+6*flap);
        for(int side=-1;side<=1;side+=2){
            int spark=(f*2+(side>0?0:4))%16;
            for(int u=0;u<=span;u++){
                double n=u/(double)span;
                int y=Round(Math.Sin(n*Math.PI)*(4.8+.45*flap));
                int v=cy+2-Round(n*open);
                int x=cx+side*(u+3);
                Rect(x,v-y,1,2*y+1,0x164487);
                Pixel(x,v-y,0x76edff); Pixel(x,v+y,0x3fabed);
                if(y>0)Pixel(x,v-y+1,0x188ad7);
                Pixel(x,v+Round(Math.Sin(n*Math.PI)*2),0x83ffff);
                if((u+spark)%6==0)Pixel(x,v-y-2,0x1c90dd);
                if(u==spark)Pixel(x,v-y,0xecffff);
            }
            int lower=Round(10+1.6*flap);
            for(int u=0;u<=lower;u++){
                double n=u/(double)lower;
                int x=cx+side*(u+3);
                int r=cy+3+Round(n*(8.5-1.9*flap));
                int dy=Round(Math.Sin(Math.PI*n)*(3.2+.45*flap));
                Rect(x,r-dy,1,2*dy+1,0x164487);
                Pixel(x,r-dy,0x309cee); Pixel(x,r+dy,0x76edff);
                if(u==spark)Pixel(x,r+dy,0xffffff);
            }
            for(int i=0;i<4;i++){
                int age=(f+i*4+(side>0?0:7))%16;
                int x=cx+side*(16+age/2+(i%2)*2);
                int y=cy-9+i*3+age/2;
                Pixel(x,y,age<4?0xbfefff:age<9?0x4bb3ff:0x3052a1);
            }
        }
        Rect(cx-6,cy-4,13,10,0xffc865);
        Rect(cx-5,cy-5,11,12,0xffc865);
        Rect(cx-6,cy-8,3,5,0xffc865);Rect(cx+4,cy-8,3,5,0xffc865);
        Rect(cx-3,cy-6,7,2,0xffc865);
        Rect(cx-5,cy-4,11,9,0x120e21);
        Rect(cx-4,cy-5,9,11,0x120e21);
        Rect(cx-5,cy-7,1,3,0x120e21);Rect(cx+5,cy-7,1,3,0x120e21);
        bool blink=(f==73||f==74||f==194||f==195||f==309||f==310);
        Rect(cx-3,cy-1,2,blink?1:2,0xffe19e);Rect(cx+2,cy-1,2,blink?1:2,0xffe19e);
        Pixel(cx,cy+2,0xee9af8);
    }
    static void Main(string[] args){
        fonts.AddFontFile(args[0]);
        using(var field=Back(216,384)){
            for(int j=0;j<2;j++){
                int dir=j==0?-1:1;
                for(int i=0;i<35;i++)Pixel(108+dir*(29+i),26,i<13?0xda9959:0x79456c);
                Gem(108+dir*65,26,4);
                Star(108+dir*76,23,1,0xc691ff);
                Star(108+dir*55,17,1,0xf9ca76);
                Star(108+dir*70,341,2,0xc691ff);
                Star(108+dir*46,357,1,0xf9ca76);
                Gem(108+dir*64,326,4);
                for(int i=0;i<20;i++)Pixel(108+dir*(70+i),326,i<5?0xda9959:0x79456c);
            }

            var cards=new Bitmap[28];
            var lang=args[1];
            bool en=lang=="EN";
            using(var backdrop=new Bitmap(1080,1920,PixelFormat.Format32bppArgb)){
                using(var g=Graphics.FromImage(backdrop)){
                    g.PixelOffsetMode=PixelOffsetMode.Half;
                    g.InterpolationMode=InterpolationMode.NearestNeighbor;
                    g.DrawImage(field,new Rectangle(0,0,1080,1920),0,0,216,384,GraphicsUnit.Pixel);
                    using(var pen=new SolidBrush(Color.FromArgb(150,8,5,20))){
                       g.FillRectangle(pen,175,390,730,1170);
                       g.FillRectangle(pen,155,415,770,1125);
                    }
                    Caption(g,en?"Which card did you get?":"¿Qué carta te tocó?",205,85,930,0xffda89,0x934a37,2);
                    Caption(g,en?"Pause to try your luck":"Pausa y prueba tu suerte",305,48,870,0xeddeff,0x512574,1);
                    Caption(g,"I WANNA SAVE MY CAT",1602,50,578,0xffda89,0x823849,1);
                }
                for(int i=0;i<28;i++){
                    string source=lang+"_"+(i<12?"Curse"+i:"Blessing"+(i-12))+".png";
                    cards[i]=(Bitmap)backdrop.Clone();
                    using(var card=new Bitmap(source))
                    using(var g=Graphics.FromImage(cards[i])) g.DrawImageUnscaled(card,160,380);
                }
            }
            var ids=File.ReadAllLines("Tiradas.txt").Select(int.Parse).ToArray();
            if(ids.Length!=84 || Enumerable.Range(0,3).Any(i=>ids.Skip(28*i).Take(28).Distinct().Count()!=28))throw new Exception("deck");
            Directory.CreateDirectory(lang);
            for(int f=0;f<Frames;f++){
                using(var one=(Bitmap)cards[ids[f/4]].Clone())
                using(var movement=new Bitmap(216,384,PixelFormat.Format32bppArgb)){
                    surface=movement;
                    Wings(f);
                    for(int j=0;j<2;j++){
                        int side=j==0?1:-1;
                        for(int k=0;k<8;k++){
                            int x=108+side*(84+(k*13+3*j)%19);
                            int y=76+((k*29+j*77)%226);
                            int stage=(f+(k*27+j*17))%84;
                            if(stage>15)continue;
                            if(stage>=5 && stage<=9)Star(x,y,1,k%2==0?0x9970d5:0xf9be6c);
                            else Pixel(x,y,stage<3||stage>12?0x7a478b:0xd59fe8);
                        }
                    }
                    using(var g=Graphics.FromImage(one)){
                        g.PixelOffsetMode=PixelOffsetMode.Half;
                        g.InterpolationMode=InterpolationMode.NearestNeighbor;
                        g.DrawImage(movement,new Rectangle(0,0,1080,1920),0,0,216,384,GraphicsUnit.Pixel);
                    }
                    one.Save(lang+"/Frame-"+f+".png",ImageFormat.Png);
                    if (f==0) one.Save("Portada-"+lang+".png",ImageFormat.Png);
                    if (f%112==111) Console.WriteLine(lang+" rendered "+(f+1)+" frames.");
                }
            }
            foreach(var b in cards)b.Dispose();
        }
    }
}
