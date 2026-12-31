using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using System.Text.RegularExpressions;
partial class Picker {
    public void Render(List<Photo> items,string currentKey){
        photos=items;active=currentKey;
        var panel=(System.Windows.Controls.DockPanel)win.Content;panel.Background=win.Background;
        Draw();
        panel.Measure(new Size(1068,716)); panel.Arrange(new Rect(0,0,1068,716)); panel.UpdateLayout();
        var img=new RenderTargetBitmap(1068,716,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        img.Render(panel);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(img));
        using(var f=File.Create("bin/gallery.png"))encoder.Save(f);
        filter=1;Draw();
        if(gallery.Children.Count!=items.Count(p=>p.Tone=="Light"))throw new Exception("filter");
    }
    // Draws the before and after view while the AI works, when it is done, and when it is not available.
    public void RenderLook(Photo p){
        var panel=(System.Windows.Controls.DockPanel)win.Content;panel.Background=win.Background;
        int n=0;
        foreach(int wide in new[]{660,1068}) foreach(string state in new[]{"working","done","none"}){
            var one=new Look{Photo=p,Target=new Size(3440,1935),Done=40};
            one.Ready["BEFORE"]=p.Preview;one.Ready["SHARP PIXELS"]=p.Preview;
            if(state=="done"){one.Ready["AI"]=p.Preview;one.Shown="AI";}
            if(state=="none"){one.NoAi=true;one.Shown="SHARP PIXELS";}
            ShowLook(one);
            panel.Measure(new Size(wide,716));panel.Arrange(new Rect(0,0,wide,716));panel.UpdateLayout();
            if(keep.IsEnabled!=(state!="working")||choices[1].IsEnabled!=(state=="done"))throw new Exception("look buttons");
            var left=Find<FrameworkElement>("Looks");var right=Find<FrameworkElement>("Choice");
            double gap=right.TranslatePoint(new Point(),panel).X-left.TranslatePoint(new Point(left.ActualWidth,0),panel).X;
            if(gap<8)throw new Exception("toolbar overlaps at "+wide+": "+gap);
            Pan(99999,99999);if(look.Middle.X>1||look.Middle.Y>1)throw new Exception("panned off the picture");
            var img=new RenderTargetBitmap(wide,716,96,96,System.Windows.Media.PixelFormats.Pbgra32);img.Render(panel);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(img));
            using(var f=File.Create("bin/look"+(++n)+".png"))encoder.Save(f);
            CloseLook();
            if(!one.Stopped||view.Visibility==Visibility.Visible||Find<FrameworkElement>("Scroll").Visibility!=Visibility.Visible)throw new Exception("look closes");
        }
    }
    public static void RenderPopup(){
        int n=0;
        foreach(var message in new[]{Report(3,3,0),Report(1,1,2)}){
            var popup=new Popup();popup.Say(message);
            var body=(FrameworkElement)popup.Content;popup.Content=null;
            System.Windows.Documents.TextElement.SetFontFamily(body,popup.FontFamily);
            body.Measure(new Size(340,1000));body.Arrange(new Rect(0,0,340,body.DesiredSize.Height));body.UpdateLayout();
            var img=new RenderTargetBitmap(680,(int)body.ActualHeight*2,192,192,System.Windows.Media.PixelFormats.Pbgra32);img.Render(body);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(img));
            using(var f=File.Create("bin/popup"+(++n)+".png"))encoder.Save(f);
        }
    }
    public static string Wallpaper(){return Current();}
}
class Checks : Library {
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);Console.WriteLine("PASS "+message);}
    [STAThread] static void Main(){
        int calls=0;
        Fetch=code=>{calls++;throw new System.Net.WebException("offline");};
        Check(Source("wallhaven-7pzyko_3440x1440.png","")=="7pzyko","ultrawide");
        Check(Source("test.jpg","HostUrl=https://w.wallhaven.cc/full/ab/wallhaven-abc123.jpg")=="abc123","source metadata");
        Check(Source("test.jpg","HostUrl=https://wallhaven.cc.example.com/")==null,"unrelated file");
        Data=Path.GetFullPath("bin/check-data");
        Root=Path.GetFullPath("bin/check-library");
        Downloads=Path.GetFullPath("bin/check-inbox");
        Data=Path.GetFullPath("bin/check-settings");
        if(Directory.Exists(Data))Directory.Delete(Data,true);
        string standard=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),"Wallpapers");
        Check(Folder()==standard,"library defaults to Pictures");
        Directory.CreateDirectory(Data);
        File.WriteAllText(Path.Combine(Data,"library.txt"),"D:\\My Walls\\\r\n");
        Check(Folder()=="D:\\My Walls","chosen library folder is used");
        foreach(string bad in new[]{"D:\\","walls","<>|"}){File.WriteAllText(Path.Combine(Data,"library.txt"),bad);Check(Folder()==standard,"unusable library setting is ignored: "+bad);}
        Data=Path.GetFullPath("bin/check-data");
        Root=Path.GetFullPath("bin/absent/walls");
        Check(!Ready(),"disconnected library is noticed");
        Root=Path.GetFullPath("bin/check-library");
        // Leftovers from an earlier run could hide a broken import.
        foreach(string dir in new[]{Data,Root,Downloads}){if(Directory.Exists(dir))Directory.Delete(dir,true);Directory.CreateDirectory(dir);}
        File.WriteAllText(Path.Combine(Data,"abc123.subject"),"Night sky");
        var testImage=BitmapSource.Create(2,1,96,96,System.Windows.Media.PixelFormats.Bgr32,null,new byte[]{10,10,10,0,20,20,20,0},8);
        var png=new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(testImage));
        using(var f=File.Create(Path.Combine(Downloads,"wallhaven-abc123_3440x1440.png")))png.Save(f);
        File.Copy(Path.Combine(Downloads,"wallhaven-abc123_3440x1440.png"),Path.Combine(Downloads,"unrelated.png"),true);
        var lib=new Library();
        string current=Picker.Wallpaper();
        var items=lib.Scan(new string[0],current);
        Check(items.Count==1 && items[0].Title=="Night sky" && items[0].Tone=="Dark","automatic naming and tone");
        Check(Directory.GetFiles(Root).Length==1,"only one file");
        Console.WriteLine("Errors "+lib.Errors+" fallback "+lib.Fallback);
        foreach(var p in items) Console.WriteLine(p.Tone+" "+p.Title);
        Check(items.Count>0 && items.Count==lib.Scan(new string[0],current).Count,"repeat import");
        Check(items.Select(p=>p.Key).Distinct().Count()==items.Count,"unique images");
        var fresh=new Library();
        Check(fresh.Scan(new string[0],current).Count==1 && fresh.Opened==0,"next launch rereads no full pictures");
        File.WriteAllText(Path.Combine(Root,Guid.NewGuid()+".partial"),"x");

        testImage=BitmapSource.Create(2,1,96,96,System.Windows.Media.PixelFormats.Bgr32,null,new byte[]{250,250,250,0,240,240,240,0},8);
        png=new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(testImage));
        using(var f=File.Create(Path.Combine(Downloads,"wallhaven-def456.png")))png.Save(f);
        items=lib.Scan(new string[0],current);
        Check(Directory.GetFiles(Root,"*.partial").Length==0,"stranded partial copy removed");
        Check(items.Count==2 && lib.Fallback==1 && calls==1,"offline import gets a temporary name");
        string temporary=Path.Combine(Root,"Light wallpaper [wh-def456].png");
        Check(File.Exists(temporary) && !Rename(()=>""),"stays temporary while offline");
        Check(calls==1,"offline pause prevents repeat requests");
        Retry=DateTime.MinValue; Fetch=code=>"{\"data\":{}}";
        Check(!Rename(()=>"") && File.Exists(temporary),"broken reply is harmless");
        Retry=DateTime.MinValue; Fetch=code=>"{\"data\":{\"tags\":[{\"category\":\"Nature\",\"name\":\"snow\"}]}}";
        Check(!Rename(()=>temporary) && File.Exists(temporary),"active wallpaper is not renamed");
        Check(Rename(()=>"") && File.Exists(Path.Combine(Root,"Snow [wh-def456].png")),"real name applied once online");
        items=lib.Scan(new string[0],current);
        Check(items.Count==2 && lib.Fallback==0 && items.Any(p=>p.Title=="Snow"),"renamed picture shown once");
        File.Delete(Path.Combine(Root,"Snow [wh-def456].png"));
        Check(new Library().Scan(new string[0],current).Count==1,"deleted picture is not imported again");
        items=lib.Scan(new string[0],current);
        Recycle=File.Delete;
        string original=Path.Combine(Downloads,"wallhaven-abc123_3440x1440.png"), kept=items[0].Path;
        lib.Scan(new string[0],current);
        byte[] good=File.ReadAllBytes(kept);
        File.WriteAllText(kept,"damaged");
        Check(lib.Tidy("")==0 && File.Exists(original),"download stays when the library copy is damaged");
        File.WriteAllBytes(kept,good);
        items=lib.Scan(new string[0],current);
        Check(lib.Tidy(original)==0 && File.Exists(original),"download in use as wallpaper stays");
        testImage=BitmapSource.Create(2,1,96,96,System.Windows.Media.PixelFormats.Bgr32,null,new byte[]{90,10,10,0,10,90,10,0},8);
        png=new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(testImage));
        string other=Path.Combine(Downloads,"family.png");
        using(var f=File.Create(other))png.Save(f);
        lib.Scan(new[]{other},current); lib.Scan(new string[0],current);
        Check(lib.Tidy("")==1 && !File.Exists(original) && File.Exists(kept),"saved download is cleared");
        Check(File.Exists(other),"other pictures in Downloads stay");
        Check(File.Exists(Path.Combine(Downloads,"wallhaven-def456.png")),"download stays when its library copy was deleted");
        items=lib.Scan(new string[0],current);
        Check(items.Any(p=>p.Path==kept),"library keeps the picture afterwards");
        string junction=Path.GetFullPath("bin/check-junction"), folder=Root;
        if(Directory.Exists(junction))Directory.Delete(junction);
        using(var link=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe","/c mklink /J \""+junction+"\" \""+Downloads+"\""){UseShellExecute=false,CreateNoWindow=true}))link.WaitForExit();
        Check(Directory.Exists(junction),"junction made for the next check");
        string only=Path.Combine(Downloads,"wallhaven-def456.png");
        Root=junction;
        var twin=new Library(); twin.Scan(new string[0],"");
        Check(twin.Tidy("")==0 && File.Exists(only),"library that is really Downloads loses nothing");
        Root=folder; Directory.Delete(junction);
        items=lib.Scan(new string[0],current);
        var app=new Application();
        foreach(string face in new[]{"Geist","Geist Mono"}){
            System.Windows.Media.GlyphTypeface glyphs;
            var type=new System.Windows.Media.Typeface(Picker.Font("./fonts/#"+face),FontStyles.Normal,FontWeights.Medium,FontStretches.Normal);
            Check(type.TryGetGlyphTypeface(out glyphs) && glyphs.FamilyNames.Values.Any(n=>n.StartsWith(face)) && glyphs.Weight==FontWeights.Medium,face+" is built in");
        }
        new Picker().Render(items,lib.CurrentKey);
        new Picker().RenderLook(items[0]);
        Console.WriteLine("PASS before and after view");
        Check(lib.Added==0 && new Library().Added==0,"nothing counted as new on a repeat scan");
        File.WriteAllBytes(Path.Combine(Downloads,"wallhaven-fed321.png"),new byte[0]);
        testImage=BitmapSource.Create(2,1,96,96,System.Windows.Media.PixelFormats.Bgr32,null,new byte[]{0,0,90,0,0,0,80,0},8);
        png=new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(testImage));
        using(var f=File.Create(Path.Combine(Downloads,"wallhaven-aaa111.png")))png.Save(f);
        lib.Scan(new string[0],current);
        Check(lib.Added==1 && lib.Errors==1,"sync counts new and unreadable pictures");
        Check(Picker.Report(1,1,0)[0]=="1 wallpaper added" && Picker.Report(3,3,0)[0]=="3 wallpapers added","sync message for new pictures");
        Check(Picker.Report(0,0,0)[0]=="No new wallpapers" && Picker.Report(0,0,1)[0]=="Sync could not finish" && Picker.Report(2,2,1)[1].Contains("could not be read"),"sync message for none and failed");
        Check(Picker.Shaped("10","0") && Picker.Shaped("6","0") && Picker.Shaped("22","0") && !Picker.Shaped("2","0") && !Picker.Shaped("0","0") && !Picker.Shaped("0","1"),"only stretched, centered and tiled backgrounds are changed to Fill");
        var both=new[]{new Size(1920,1080),new Size(3440,1440)};
        Check(Picker.TooSmall(new Size(1920,1080),both).Contains("3440 × 1440") && Picker.TooSmall(new Size(3440,1440),both)==null && Picker.TooSmall(new Size(3000,2000),both)==null && Picker.TooSmall(new Size(1920,1080),both.Take(1))==null,"small pictures are pointed out for the right screen");
        Check(Improve.Target(new Size(1920,1080),both)==new Size(3440,1935) && Improve.Target(new Size(1080,1920),both.Take(1))==new Size(1920,3414),"improved size covers every screen in the same shape");
        Check(Improve.Target(new Size(320,200),both)==new Size(1280,800) && Improve.Target(new Size(5000,3000),both)==new Size(5000,3000),"enlarging stops at 4 times, and never shrinks");
        var dots=BitmapSource.Create(2,2,96,96,System.Windows.Media.PixelFormats.Bgr24,null,new byte[]{0,0,0,200,200,200,100,100,100,40,40,40},6);
        Func<BitmapSource,string> reds=image=>{var all=new byte[image.PixelWidth*image.PixelHeight*3];image.CopyPixels(all,image.PixelWidth*3,0);return String.Join(" ",all.Where((b,i)=>i%3==0));};
        Check(reds(Improve.Sharp(dots,4,4))=="0 0 200 200 0 0 200 200 100 100 40 40 100 100 40 40","sharp pixels stay square");
        Check(reds(Improve.Sharp(dots,3,2))=="0 100 200 100 70 40","an uneven size blends only the pixel in between");
        var black=BitmapSource.Create(2,2,96,96,System.Windows.Media.PixelFormats.Bgr24,null,new byte[12],6);
        Check(Improve.Alike(dots,dots) && !Improve.Alike(dots,black),"a black result from the AI is noticed");
        Improve.Engine=Path.GetFullPath("bin/absent.exe");
        Check(Improve.Ai(dots,4,4,n=>{},()=>false)==null,"a missing AI program is harmless");
        string plain=items[0].Path; byte[] untouched=File.ReadAllBytes(plain); Save(items[0].Key,"Light");
        var copy=SaveCopy(items[0],"sharp",f=>Improve.Write(dots,f)); var again=SaveCopy(items[0],"sharp",f=>Improve.Write(dots,f));
        Check(File.Exists(copy.Path) && again.Path!=copy.Path && File.ReadAllBytes(plain).SequenceEqual(untouched),"improved copy is new, and the original stays as it was");
        Check(Path.GetFileName(copy.Path).Contains(" (sharp)") && Regex.Match(copy.Path,@"\[wh-[^\]]+\]").Value==Regex.Match(plain,@"\[wh-[^\]]+\]").Value && Read(copy.Key)=="Light","improved copy keeps the ID and the Light or Dark choice");
        File.Delete(copy.Path);File.Delete(again.Path);File.Delete(Setting(items[0].Key));File.Delete(Setting(copy.Key));
        try{SaveCopy(items[0],"sharp",f=>{File.WriteAllText(f,"half");throw new IOException();});}catch(IOException){}
        Check(Directory.GetFiles(Root,"*.partial").Length==0,"a failed save leaves nothing behind");
        Console.WriteLine("Screens: "+String.Join(", ",Picker.Screens()));
        Check(Requested("wallpaperpicker:save/YQQrwd")=="yqqrwd" && Requested("wallpaperpicker://save/yqqrwd/")=="yqqrwd","save link is understood");
        foreach(string bad in new[]{"wallpaperpicker:save/../../x","wallpaperpicker:save/yqqrwd1","wallpaperpicker:save/yqqrwd\" --sync","wallpaperpicker:open/yqqrwd","https://wallhaven.cc/w/yqqrwd"})Check(Requested(bad)==null,"odd link is refused: "+bad);
        foreach(string bad in new[]{"http://w.wallhaven.cc/full/yq/wallhaven-yqqrwd.png","https://w.wallhaven.cc.example.com/full/yq/wallhaven-yqqrwd.png","https://w.wallhaven.cc/full/yq/wallhaven-yqqrwd.exe","https://w.wallhaven.cc/full/yq/wallhaven-aaaaaa.png"})Check(!Trusted(bad,"yqqrwd"),"odd address is refused: "+bad);
        testImage=BitmapSource.Create(2,1,96,96,System.Windows.Media.PixelFormats.Bgr32,null,new byte[]{0,200,0,0,0,220,0,0},8);
        png=new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(testImage));
        var memory=new MemoryStream();png.Save(memory);byte[] served=memory.ToArray();int gets=0;
        Fetch=code=>"{\"data\":{\"path\":\"https://w.wallhaven.cc/full/yq/wallhaven-yqqrwd.png\",\"file_size\":"+served.Length+",\"tags\":[{\"category\":\"Nature\",\"name\":\"clouds\"}]}}";
        Get=(address,file)=>{gets++;File.WriteAllBytes(file,new byte[]{1,2,3});};
        bool added=false,failed=false;
        try{new Library().Import("yqqrwd",current,out added);}catch(IOException){failed=true;}
        Check(failed && !Directory.GetFiles(Root).Any(f=>f.Contains("yqqrwd")),"cut-off download is not kept");
        Get=(address,file)=>{gets++;File.WriteAllBytes(file,served);};
        Check(new Library().Import("yqqrwd",current,out added)=="Clouds" && added && File.Exists(Path.Combine(Root,"Clouds [wh-yqqrwd].png")),"saved from the browser with its real name");
        Check(new Library().Import("yqqrwd",current,out added)=="Clouds" && !added && gets==2,"saving twice downloads once");
        byte[] cropped=new byte[served.Length+1];served.CopyTo(cropped,0);File.WriteAllBytes(Path.Combine(Root,"Clouds [wh-yqqrwd].png"),cropped);
        Check(new Library().Import("yqqrwd",current,out added)=="Clouds" && !added && gets==2,"a cropped copy already in the library is not saved twice");
        File.Delete(Path.Combine(Root,"Clouds [wh-yqqrwd].png"));
        new Library().Import("yqqrwd",current,out added);
        Check(added,"a deleted picture can be saved again");
        File.Move(Path.Combine(Root,"Clouds [wh-yqqrwd].png"),Path.Combine(Root,"My clouds.png"));
        string stale=Path.Combine(Data,"incoming","stale");Directory.CreateDirectory(stale);Directory.SetCreationTimeUtc(stale,DateTime.UtcNow.AddDays(-2));
        Check(new Library().Import("yqqrwd",current,out added)=="My clouds" && !added,"a renamed picture still counts as saved");
        Check(!Directory.GetFiles(Root).Any(f=>f.Contains("yqqrwd")),"and is not copied again");
        Check(Directory.GetDirectories(Path.Combine(Data,"incoming")).Length==0,"no temporary downloads left");
        Check(CleanName("  Red temple [wh-zzz999] . ")=="Red temple" && BadName("Red temple")==null,"typed names are tidied");
        foreach(string bad in new[]{"","a/b","a:b","what?","CON","nul.txt",new string('x',146)})Check(BadName(bad)!=null,"unusable name is refused: "+(bad.Length>20?"too long":bad));
        new Library().Import("yqqrwd",current,out added);
        string before=Path.Combine(Root,"My clouds.png"),tagged=Path.Combine(Root,"Clouds [wh-yqqrwd].png"),taken=Path.Combine(Root,"Taken [wh-yqqrwd].png");
        File.Move(before,tagged);File.WriteAllText(taken,"another file");
        string moved=Retitle(tagged,"Taken");
        Check(Path.GetFileName(moved)=="Taken [wh-yqqrwd] (2).png" && File.ReadAllText(taken)=="another file" && Title(moved)=="Taken (2)","renaming never replaces another picture");
        File.Delete(taken);
        moved=Retitle(moved,"Red temple");moved=Retitle(moved,"red Temple");
        Check(Directory.GetFiles(Root).Any(f=>Path.GetFileName(f)=="red Temple [wh-yqqrwd].png"),"renaming keeps the ID, and can change only capitals");
        Check(new Library().Scan(new string[0],current).Any(p=>p.Title=="red Temple"),"new name shows in the gallery");
        Check(new Library().Import("yqqrwd",current,out added)=="red Temple" && !added,"a picture renamed in the app still counts as saved");
        Picker.RenderPopup();
        Check(current==Picker.Wallpaper(),"unchanged background");
    }
}
