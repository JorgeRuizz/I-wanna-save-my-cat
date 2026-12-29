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
     var rng=new Random(1853);
     int last=-1;
     int first=-1;
     var library=new MediaClip[9];
     for(int i=0;i<9;i++) library[i]=Finish(MediaClip.CreateFromImageFileAsync(Finish(dir.GetFileAsync("Video-"+k+"-"+i+".png")),TimeSpan.FromMilliseconds(160)));
     for(int round=0;round<7;round++){
        int[] row;
        do{row=Enumerable.Range(0,9).OrderBy(i=>rng.Next()).ToArray();}while(row[0]==last || (round==6&&row[8]==first) || (round==0&&row[0]!=6));
        if(round==0)first=row[0];
        last=row[8];
        foreach(int i in row)comp.Clips.Add(library[i].Clone());
        Console.WriteLine("Pass "+round+" "+string.Join(".",row));
     }
     var outFile=Finish(root.CreateFileAsync("Maldiciones-"+(k==0?"ES":"EN")+".mp4",CreationCollisionOption.ReplaceExisting));
     var profile=MediaEncodingProfile.CreateMp4(VideoEncodingQuality.HD1080p);
     profile.Video.Width=1080;
     profile.Video.Height=1920;
     profile.Video.FrameRate.Numerator=25;profile.Video.FrameRate.Denominator=1;
     profile.Video.PixelAspectRatio.Numerator=1;profile.Video.PixelAspectRatio.Denominator=1;
     profile.Video.Bitrate=11000000;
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