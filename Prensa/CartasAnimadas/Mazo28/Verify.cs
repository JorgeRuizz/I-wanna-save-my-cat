using System;
using System.Drawing;
using System.IO;
using Windows.Storage;
using Windows.Media.Editing;
using Windows.Media.Transcoding;
using Windows.Media.MediaProperties;
using System.Threading.Tasks;
using System.Linq;
class MakeMovie {
 static T Finish<T>(Windows.Foundation.IAsyncOperation<T> task){
   while(task.Status==Windows.Foundation.AsyncStatus.Started) System.Threading.Thread.Sleep(10);
   return task.GetResults();
 }
 static T Finish<T,U>(Windows.Foundation.IAsyncOperationWithProgress<T,U> task){
   while(task.Status==Windows.Foundation.AsyncStatus.Started) System.Threading.Thread.Sleep(100);
   return task.GetResults();
 }
 static int[] Fingerprint(string path){
    using(var img=new Bitmap(path))
    using(var small=new Bitmap(img,54,96)){
       var fingerprint=new System.Collections.Generic.List<int>();
       for(int yy=26; yy<=40;yy++) for(int xx=11;xx<=43;xx++){
          var c=small.GetPixel(xx,yy);
          fingerprint.Add(c.R);fingerprint.Add(c.G);fingerprint.Add(c.B);
       }
       return fingerprint.ToArray();
    }
  }
  static void Encode(string lang) {
   var root=Finish(StorageFolder.GetFolderFromPathAsync(Path.GetFullPath("../..")));
   var dir=Finish(StorageFolder.GetFolderFromPathAsync(Path.GetFullPath(lang)));
   {
     var comp=new MediaComposition();
     var video=Finish(root.GetFileAsync("CartasDeLaFrame-28-"+lang+".mp4"));
     var clip=Finish(MediaClip.CreateFromFileAsync(video));
     comp.Clips.Add(clip);
     var order=File.ReadAllLines("Tiradas.txt").Select(int.Parse).ToArray();
     var refs=Enumerable.Range(0,28).Select(id=>Fingerprint(lang+"/Frame-"+(Array.IndexOf(order,id)*4)+".png")).ToArray();
     var samples=Enumerable.Range(0,84).Select(x=>x*4+1).Concat(new[]{0,111,112,223,224,335});
     var props=Finish(video.Properties.GetVideoPropertiesAsync());
     Console.WriteLine(props.Width+"x"+props.Height+" "+clip.OriginalDuration.TotalSeconds);
     int errors=0;
     foreach(int id in Enumerable.Range(0,28)) if (order.Count(n=>n==id)!=3) throw new Exception("frequency");
     foreach(int i in samples){
       using(var thumb=Finish(comp.GetThumbnailAsync(TimeSpan.FromMilliseconds(2+i*40),360,640,VideoFramePrecision.NearestFrame))){
         string name="CheckFrame-"+i+".jpg";
         var saved=Finish(dir.CreateFileAsync(name,CreationCollisionOption.ReplaceExisting));
         using(var stream=Finish(saved.OpenAsync(FileAccessMode.ReadWrite))){
            thumb.Seek(0);
            var n=Finish(Windows.Storage.Streams.RandomAccessStream.CopyAsync(thumb,stream));
            
         }
         var fp=Fingerprint(saved.Path);
         int read=Enumerable.Range(0,28).OrderBy(id=>refs[id].Zip(fp,(a,b)=>Math.Abs(a-b)).Sum()).First();
         if(read!=order[i/4]){Console.WriteLine("Mismatch "+i+" expected "+order[i/4]+" got "+read);errors++;}
       }
     }
     Console.WriteLine("Samples "+samples.Count()+", mismatches "+errors); if(errors>0)throw new Exception("check video");
   }
 }
 [MTAThread] static int Main(string[] args){
    try{Encode(args[0]);return 0;}catch(Exception ex){Console.WriteLine(ex);return 1;}
 }
}