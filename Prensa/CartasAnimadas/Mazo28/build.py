from pathlib import Path
import os,subprocess,sys
base=Path(__file__).resolve().parent
os.chdir(base)
z=Path(r'Z:\Escritorio\Catito\Space Cat\wizards vs goblins\Assets')
font=str(z/'Resources/PixelifySans-Regular.ttf')
compiler='C:/Program Files/Unity/Hub/Editor/2019.2.17f1/Editor/Data/Tools/Roslyn/csc.exe'
def compile(name, files, win=False):
 args=[compiler,'/nologo','/warn:0','/langversion:latest','/optimize+','/platform:x64','/lib:C:/Windows/Microsoft.NET/Framework64/v4.0.30319','/r:mscorlib.dll','/r:System.dll','/r:System.Core.dll','/r:System.Drawing.dll','/out:'+name+'.exe']
 if win: args+=['/r:System.Runtime.WindowsRuntime.dll','/r:System.Runtime.dll']+['/r:C:/Windows/System32/WinMetadata/Windows.'+i+'.winmd' for i in ['Foundation','Media','Storage','Graphics','System','UI','ApplicationModel']]
 subprocess.run(args+files,check=True)
def run(exe,*args): subprocess.run([str(base/(exe+'.exe')),*args],check=True)
def text(file): return Path(file).read_text('utf-8-sig')
def write(file,src):Path(file).write_text(src,'utf-8-sig')
def cards(b):
 name='Blessing' if b else 'Curse'
 temp=Path(os.environ['TEMP'])/(name+'QA')
 src=text(z/'Scripts'/(name+'Folio.cs'))
 if b:
  src=src.replace('new Sprite[8]', 'new Sprite[16]').replace('    };\n    internal static string Title',text('blessings.txt')+'\n    };\n    internal static string Title').replace('case 7: Brooch(p); break;', 'case 7: Brooch(p); break;\n            default: NewLight.Paint(p,index);break;')
 else:
  src=src.replace('            default:\n                throw',text('curses.txt')+'\n            default:\n                throw',1).replace('case RiftCurseKind.SombraPropia: Doppelganger(p); break;', 'case RiftCurseKind.SombraPropia: Doppelganger(p); break;\n            default: NewDark.Paint(p,i);break;')
  write('Types.cs',text(temp/'Types.cs').replace('SombraPropia = 8,','SombraPropia = 8, Orfeo=9,Midas=10,Delator=11,'))
 write(name+'Folio.cs',src)
 qa=text(temp/'Test.cs')
 qa=qa.replace('for(S=1;S<=2;S++)','for(S=2;S<=5;S+=3)').replace('S*550','S*1088').replace('S*519,S*820','S*688,S*820').replace('i<8;i++','i<16;i++').replace('i<9;i++','i<12;i++').replace('x=15+i%3*169,y=16+i/3*269','x=15+i%4*169,y=16+i/4*269')
 qa=qa.replace('98-9*i','98-9*(i%8)').replace('113-10*i','113-10*(i%8)').replace('144-15*i','144-15*(i%9)')
 qa=qa.replace('Draw(CurseIconFactory.For(kind),','Draw(i<9?CurseIconFactory.For(kind):NewDark.Seal(i),')
 qa=qa.replace('g.Clear(Hex(0x120f20));','g.Clear(S==2?Hex(0x120f20):C.Transparent);').replace('l*S+1,y*S','l*S+S/2f,y*S')
 qa=qa.replace('g.TextRenderingHint=D.Text.TextRenderingHint.AntiAliasGridFit;','g.TextRenderingHint=D.Text.TextRenderingHint.AntiAliasGridFit;')
 qa=qa.replace('  if(rows*(size+1)<=h||size<=8)break;', '  if(rows*(size+1)<=h||size<=8)break;')
 qa=qa.replace(' Label(t,x,y+(h-rows*(size+1))/2,size,c,bold,w,152,size+1);',''' if(rows*(size+1)>h) throw new Exception(t);
 int gap=(h>30?Math.Min(3,(h-rows*size)/rows):1);
 int bottom=Label(t,x,y+(h-rows*(size+gap))/2-1,size,c,bold,w,152,size+gap);
 if(bottom>y+h+1)Console.WriteLine("CHECK "+t);''')
 qa=qa.replace('x,y+120,58,10','x,y+120,58,11').replace('false,131);','false,118);').replace('false,125);','false,118);')
 qa=qa.replace('ShopStatIconFactory.Dagger};','ShopStatIconFactory.Dagger,ShopStatIconFactory.Clover,ShopStatIconFactory.Heart,ShopStatIconFactory.Quiver,ShopStatIconFactory.CritStar};').replace('icons[i%4]','icons[(i%4)+(i>=8?4:0)]').replace('"Daño de daga"}','"Daño de daga","Suerte","Vida máxima","Carcaj","Crítico"}').replace('"Dagger damage"}','"Dagger damage","Luck","Max health","Quiver","Crit chance"}').replace('labels[i%4]','labels[(i%4)+(i>=8?4:0)]')
 qa=qa.replace(' }\n canvas.Save(',''' if(S==5){
 using(var card=canvas.Clone(new D.Rectangle(S*x,S*y,152*S,232*S),D.Imaging.PixelFormat.Format32bppArgb)){
 card.Save((l==0?"ES":"EN")+"_'''+name+'''"+i+".png",D.Imaging.ImageFormat.Png);
 }}
 }
 if(S==2)canvas.Save(''')
 qa=qa.replace('D.Imaging.ImageFormat.Png);\n }\n}', 'D.Imaging.ImageFormat.Png);\n g.Dispose();canvas.Dispose();\n }\n}')
 write(name+'Preview.cs',qa)
 files=[str(temp/(s+'.cs')) for s in ['Stub','Art']]+[str(z/'Scripts'/(s+'.cs')) for s in ['BalanceBookArt','CircuitBookArt','ProceduralSpriteUtils','ShopStatIconFactory' if b else 'CurseIconFactory']]+[name+'Folio.cs',name+'Preview.cs','NewLight.cs' if b else 'NewDark.cs']
 if not b:files.append('Types.cs')
 if b:files=[i for i in files if not i.endswith('ProceduralSpriteUtils.cs')]
 compile(name,files)
 run(name,font)
if __name__=='__main__':
 for action in sys.argv[1:]:
  if action in ['b','c']:cards(action=='b')
  elif action=='init':
   for f in ['MixedMovie','VerifyMixed']:compile(f,['../'+f+'.cs'],True)
  elif action=='encode':
   compile('Render',['Reel.cs'])
   compile('Movie',['Movie.cs'],True)
   compile('Verify',['Verify.cs'],True)
  elif action in ['ES','EN']:
   run('Render',font,action)
   run('Movie',action)
   run('Verify',action)



