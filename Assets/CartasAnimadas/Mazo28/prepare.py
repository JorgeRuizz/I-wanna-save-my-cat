from build import *
s=text('../MixedFrames.cs')
s=s[:s.index('    static Bitmap Render(')]+s[s.index('    static PrivateFontCollection'):]
s=s.replace('Frames=272','Frames=336').replace('24*a','30*a').replace('4*a)','5*a)').replace('8*a)','10*a)').replace('f*2+(side>0?0:4))%17','f*2+(side>0?0:4))%16').replace('f==195','f==195||f==309||f==310').replace('%68;','%84;')
s=s[:s.index('            var cards=')]+'''            var cards=new Bitmap[28];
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
''' +s[s.index('            for(int f=0;f<Frames;f++){'):]
s=s.replace('ids[f/2]', 'ids[f/4]').replace('one.Save("CartasAnimadas/Suerte-"+f+".png",ImageFormat.Png);','''one.Save(lang+"/Frame-"+f+".png",ImageFormat.Png);
                    if (f==0) one.Save("Portada-"+lang+".png",ImageFormat.Png);
                    if (f%112==111) Console.WriteLine(lang+" rendered "+(f+1)+" frames.");''')
s=s[:s.index('    static bool Valid(')]+'}\n'
write('Reel.cs',s)
for name,src in [('Movie','MixedMovie'),('Verify','VerifyMixed')]:
 s=text('../'+src+'.cs')
 s=s.replace('static void Encode()', 'static void Encode(string lang)').replace('int Main()', 'int Main(string[] args)').replace('try{Encode();','try{Encode(args[0]);')
 s=s.replace('var root=Finish(StorageFolder.GetFolderFromPathAsync(Directory.GetCurrentDirectory()));','var root=Finish(StorageFolder.GetFolderFromPathAsync(Path.GetFullPath("../..")));')
 s=s.replace('var dir=Finish(root.GetFolderAsync("CartasAnimadas"));','var dir=Finish(StorageFolder.GetFolderFromPathAsync(Path.GetFullPath(lang)));')
 s=s.replace('"CartasDeLaSuerte.mp4"','"CartasDeLaSuerte-28-"+lang+".mp4"').replace('i<272','i<336').replace('Suerte-','Frame-').replace('14500000','17500000')
 s=s.replace('"CartasAnimadas/Tiradas.txt"','"Tiradas.txt"').replace('"CartasAnimadas/Frame-"','lang+"/Frame-"').replace('Array.IndexOf(order,id)*2','Array.IndexOf(order,id)*4').replace('Range(0,17)','Range(0,28)').replace('n==id)!=8','n==id)!=3').replace('order[i/2]','order[i/4]')
 s=s.replace('Enumerable.Range(0,34).Concat(new[]{34,35,68,103,136,171,204,239,270,271})','Enumerable.Range(0,84).Select(x=>x*4+1).Concat(new[]{0,111,112,223,224,335})')
 s=s.replace('Console.WriteLine("Samples "+samples.Count()+", mismatches "+errors);','Console.WriteLine("Samples "+samples.Count()+", mismatches "+errors); if(errors>0)throw new Exception("check video");')
 write(name+'.cs',s)
