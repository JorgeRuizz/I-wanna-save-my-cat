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
    static Bitmap Render(Bitmap sheet, int which, Bitmap field, int scale){
        int w=field.Width*scale,h=field.Height*scale;
        int cw=152*scale,ch=232*scale;
        int x=(w-cw)/2,y=(h-ch)/2;
        Bitmap b=new Bitmap(w,h,PixelFormat.Format32bppArgb);
        int sx=30+which%3*338,sy=32+which/3*538;
        using(Graphics g=Graphics.FromImage(b)){
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.InterpolationMode=InterpolationMode.NearestNeighbor;
            g.DrawImage(field,new Rectangle(0,0,w,h),0,0,field.Width,field.Height,GraphicsUnit.Pixel);
            using(var pen=new SolidBrush(Color.FromArgb(150,8,5,20))){
                g.FillRectangle(pen,x+scale*3,y+2*scale,cw-6*scale,ch+2*scale);
                g.FillRectangle(pen,x-scale,y+7*scale,cw+scale*2,ch-7*scale);
            }
            // Draw the complete unmodified frame, skipping only the transparent corner bevels.
            for(int row=0;row<232;row++){
                int trim=Math.Max(0,6-Math.Min(row/2,(231-row)/2))*2;
                if(trim>0){
                    int count=0;
                    while(count<trim&&sheet.GetPixel(sx+count,sy+row*2).ToArgb()==Hex(0x120f20).ToArgb())count++;
                    trim=count/2;
                }
                g.DrawImage(sheet,new Rectangle(x+trim*scale,y+row*scale,cw-2*trim*scale,scale),
                    new Rectangle(sx+trim*2,sy+row*2,304-4*trim,2),GraphicsUnit.Pixel);
            }
        }
        return b;
    }
    static int[] Pixels(Bitmap img){
        int[] result=new int[img.Width*img.Height];
        var bd=img.LockBits(new Rectangle(0,0,img.Width,img.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
        Marshal.Copy(bd.Scan0,result,0,result.Length);
        img.UnlockBits(bd);
        return result;
    }
    static int Dist(int a,int b){
        int r=((a>>16)&255)-((b>>16)&255),g=((a>>8)&255)-((b>>8)&255),k=(a&255)-(b&255);
        return r*r*3+g*g*4+k*k*2;
    }
    static Dictionary<int,byte> colors=new Dictionary<int,byte>();
    static int[] palette;
    static void PreparePalette(Bitmap[] frames){
        var histogram=new Dictionary<int,int>();
        foreach(Bitmap f in frames){
            foreach(int v in Pixels(f)){
                int count;
                histogram.TryGetValue(v,out count);
                histogram[v]=count+1;
            }
        }
        var ranked=histogram.OrderByDescending(p=>p.Value).Select(p=>p.Key).ToArray();
        var picks=ranked.Take(96).ToList();
        var scores=ranked.Select(c=>picks.Min(p=>Dist(c,p))).ToArray();
        while(picks.Count<256 && picks.Count<ranked.Length){
            int pos=0; double best=-1;
            for(int i=0;i<ranked.Length;i++){
                double v=scores[i]*Math.Log(histogram[ranked[i]]+1);
                if(v>best){best=v;pos=i;}
            }
            int t=ranked[pos]; picks.Add(t);
            for(int i=0;i<ranked.Length;i++)scores[i]=Math.Min(scores[i],Dist(ranked[i],t));
        }
        while(picks.Count<256)picks.Add(0);
        palette=picks.ToArray();
        foreach(int v in ranked){
            int index=0,delta=int.MaxValue;
            for(int i=0;i<256;i++){
                int diff=Dist(v,palette[i]);
                if(diff<delta){index=i;delta=diff;}
            }
            colors[v]=(byte)index;
        }
        Console.WriteLine("Source colors "+ranked.Length+" / palette 256");
    }
    static byte[] EncodeFrame(Bitmap frame){
        int w=frame.Width,h=frame.Height;
        using(var ix=new Bitmap(w,h,PixelFormat.Format8bppIndexed)){
            var pal=ix.Palette;
            for(int i=0;i<256;i++)pal.Entries[i]=Color.FromArgb(palette[i]);
            ix.Palette=pal;
            var bd=ix.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,PixelFormat.Format8bppIndexed);
            byte[] buffer=new byte[bd.Stride*h];
            int[] rgba=Pixels(frame);
            for(int j=0;j<h;j++)for(int k=0;k<w;k++)buffer[j*bd.Stride+k]=colors[rgba[j*w+k]];
            Marshal.Copy(buffer,0,bd.Scan0,buffer.Length);
            ix.UnlockBits(bd);
            using(var mem=new MemoryStream()){
                ix.Save(mem,ImageFormat.Gif);
                byte[] data=mem.ToArray();
                int skip=13+((data[10]&128)==0?0:3*(2<<(data[10]&7)));
                while(data[skip]==33){
                    skip+=2;
                    while(data[skip]!=0)skip+=data[skip]+1;
                    skip++;
                }
                if(data[skip]!=44 || data[data.Length-1]!=59)throw new Exception("GIF frame");
                using(var dst=new MemoryStream()){
                    using(var wr=new BinaryWriter(dst)){
                        wr.Write(data,skip,9);
                        if((data[skip+9]&128)==0){
                            wr.Write((byte)(128|(data[skip+9]&64)|(data[10]&7)));
                            wr.Write(data,13,3*(2<<(data[10]&7)));
                        }else wr.Write(data[skip+9]);
                        wr.Write(data,skip+10,data.Length-1-skip-10);
                    }
                    return dst.ToArray();
                }
            }
        }
    }
    static void WriteGif(string path, int[] ids, byte[][] frames){
        using(var wr=new BinaryWriter(File.Create(path))){
            wr.Write(Encoding.ASCII.GetBytes("GIF89a"));
            wr.Write((ushort)800);wr.Write((ushort)1000);
            wr.Write(new byte[]{0x70,0,0,0x21,0xff,11});
            wr.Write(Encoding.ASCII.GetBytes("NETSCAPE2.0"));
            wr.Write(new byte[]{3,1,0,0,0});
            foreach(int i in ids){
                wr.Write(new byte[]{0x21,0xf9,4,4,16,0,0,0});
                wr.Write(frames[i]);
            }
            wr.Write((byte)0x3b);
        }
        using(var pic=Image.FromFile(path)){
            var dim=FrameDimension.Time;
            int len=pic.GetFrameCount(dim);
            if(len!=ids.Length)throw new Exception("frame count");
            var delays=pic.GetPropertyItem(0x5100).Value;
            for(int n=0;n<len;n++){
                pic.SelectActiveFrame(dim,n);
                if(BitConverter.ToInt32(delays,n*4)!=16)throw new Exception("delay");
                if(n==0||n==3||n==len-1)pic.Save("CartasAnimadas/Check-"+Path.GetFileNameWithoutExtension(path)+n+".png",ImageFormat.Png);
            }
            Console.WriteLine(path+" "+pic.Width+" x "+pic.Height+" / "+len+" frames / "+(16*len)+" cs.");
        }
    }
    static void Main(string[] args){
        Bitmap[] cards=new Bitmap[18];
        using(var field=Back(200,250)){
            for(int lang=0;lang<2;lang++)
            using(var source=new Bitmap(lang==0?"Maldiciones.png":"MaldicionesEN.png"))
            for(int i=0;i<9;i++)cards[i+lang*9]=Render(source,i,field,4);
        }
        PreparePalette(cards);
        var frames=cards.Select(EncodeFrame).ToArray();
        var order=new[]{6,2,4,0,7,3,8,5,1};
        WriteGif("Maldiciones-ES.gif",order,frames);
        WriteGif("Maldiciones-EN.gif",order.Select(i=>i+9).ToArray(),frames);
        WriteGif("Maldiciones-ES-EN.gif",Enumerable.Range(0,18).Select(i=>order[i%9]+9*(i%2)).ToArray(),frames);
        foreach(var card in cards)card.Dispose();
    }
}