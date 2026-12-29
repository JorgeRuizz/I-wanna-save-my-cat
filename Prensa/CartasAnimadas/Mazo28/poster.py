from build import *
s=text('Reel.cs')
s=s[:s.index('    static void Main')]+'''    static void Main(string[] args){
        fonts.AddFontFile(args[0]);
        foreach(string lang in new[]{"ES","EN"}){
        using(Bitmap back=Back(632,538))
        using(Bitmap full=new Bitmap(2528,2152))
        using(Graphics g=Graphics.FromImage(full)){
            g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
            g.DrawImage(back,new Rectangle(0,0,2528,2152),0,0,632,538,GraphicsUnit.Pixel);
            g.TranslateTransform(724,0);
            Caption(g,lang=="ES"?"Las 28 cartas de la suerte":"All 28 Fortune Cards",25,69,1200,0xffda89,0x934a37,2);
            g.ResetTransform();
            for(int id=0;id<28;id++){
                int x=80+id%7*344,y=134+id/7*488;
                using(var card=new Bitmap(lang+"_"+(id<16?"Blessing"+id:"Curse"+(id-16))+".png")){
                    using(var b=new SolidBrush(Color.FromArgb(110,7,5,20))) g.FillRectangle(b,x+6,y+12,296,460);
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.Half;
                    g.DrawImage(card,new Rectangle(x,y,304,464),0,0,760,1160,GraphicsUnit.Pixel);
                }
            }
            g.TranslateTransform(724,0);Caption(g,"I WANNA SAVE MY CAT",2082,39,880,0xffda89,0x934a37,1);
            full.Save("../../Mazo-28-"+lang+".png",ImageFormat.Png);
         }
       }
    }
}
'''
write('Poster.cs',s)
compile('Poster',['Poster.cs'])
run('Poster',font)
