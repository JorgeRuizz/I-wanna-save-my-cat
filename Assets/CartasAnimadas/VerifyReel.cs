using System;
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
 static void Encode() {
   var root=Finish(StorageFolder.GetFolderFromPathAsync(Directory.GetCurrentDirectory()));
   var dir=Finish(root.GetFolderAsync("CartasAnimadas"));
   for(int k=0;k<=1;k++){
     var comp=new MediaComposition();
     var video=Finish(root.GetFileAsync("Maldiciones-"+(k==0?"ES":"EN")+".mp4"));
     var clip=Finish(MediaClip.CreateFromFileAsync(video));
     comp.Clips.Add(clip);
     int[] samples={0,1,4,8,9,62};
     foreach(int i in samples){
       using(var thumb=Finish(comp.GetThumbnailAsync(TimeSpan.FromMilliseconds(80+i*160),360,640,VideoFramePrecision.NearestFrame))){
         string name="Capture-"+k+"-"+i+".jpg";
         var saved=Finish(dir.CreateFileAsync(name,CreationCollisionOption.ReplaceExisting));
         using(var stream=Finish(saved.OpenAsync(FileAccessMode.ReadWrite))){
            thumb.Seek(0);
            var n=Finish(Windows.Storage.Streams.RandomAccessStream.CopyAsync(thumb,stream));
            Console.WriteLine(name+" bytes "+n);
         }
       }
     }
   }
 }
 [MTAThread] static int Main(){
    try{Encode();return 0;}catch(Exception ex){Console.WriteLine(ex);return 1;}
 }
}