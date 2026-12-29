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
   {
     var comp=new MediaComposition();
     for(int i=0;i<272;i++){
        var file=Finish(dir.GetFileAsync("Suerte-"+i+".png"));
        var frame=Finish(MediaClip.CreateFromImageFileAsync(file,TimeSpan.FromMilliseconds(40)));
        comp.Clips.Add(frame);
     }
     Console.WriteLine("Duration "+comp.Duration+" for "+comp.Clips.Count+" frames");
     var outFile=Finish(root.CreateFileAsync("CartasDeLaSuerte.mp4",CreationCollisionOption.ReplaceExisting));
     var profile=MediaEncodingProfile.CreateMp4(VideoEncodingQuality.HD1080p);
     profile.Video.Width=1080;
     profile.Video.Height=1920;
     profile.Video.FrameRate.Numerator=25;profile.Video.FrameRate.Denominator=1;
     profile.Video.PixelAspectRatio.Numerator=1;profile.Video.PixelAspectRatio.Denominator=1;
     profile.Video.Bitrate=14500000;
     profile.Audio=null;
     var result=Finish(comp.RenderToFileAsync(outFile,MediaTrimmingPreference.Precise,profile));
     Console.WriteLine(result);
     if(result!=TranscodeFailureReason.None)throw new Exception("Render failed");
     var video=Finish(outFile.Properties.GetVideoPropertiesAsync());
     var basic=Finish(outFile.GetBasicPropertiesAsync());
     Console.WriteLine(outFile.Name+" "+video.Width+"x"+video.Height+" "+video.Duration.TotalSeconds+" seconds, "+basic.Size+" bytes");
   }
 }
 [MTAThread] static int Main(){
    try{Encode();return 0;}catch(Exception ex){Console.WriteLine(ex);return 1;}
 }
}