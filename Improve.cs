using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// "Improve for my screen": makes a larger, sharper copy of a small picture. Everything runs on this computer.
class Improve : Library {
    public const int Most=8300000;
    // The app comes with this program. It needs a graphics card that supports Vulkan, which most do.
    public static string Engine=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ai","realesrgan-ncnn-vulkan.exe");
    static string Work {get{return Path.Combine(Data,"improve");}}
    // Large enough to cover every screen, in the picture's own shape. Past 4 times there is no detail left to find.
    public static Size Target(Size picture,IEnumerable<Size> screens) {
        double zoom=screens.Select(s=>Math.Max(s.Width/picture.Width,s.Height/picture.Height)).DefaultIfEmpty(1).Max();
        zoom=Math.Max(1,Math.Min(4,zoom));
        return new Size(Math.Ceiling(picture.Width*zoom-.001),Math.Ceiling(picture.Height*zoom-.001));
    }
    public static BitmapSource Load(string file,int width,int height) {
        using(var stream=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)) {
            var image=new BitmapImage();
            image.BeginInit(); image.CacheOption=BitmapCacheOption.OnLoad;
            image.DecodePixelWidth=width; image.DecodePixelHeight=height; image.StreamSource=stream; image.EndInit();
            var plain=new FormatConvertedBitmap(image,PixelFormats.Bgr24,null,0); plain.Freeze(); return plain;
        }
    }
    static byte[] Pixels(BitmapSource image) {
        var plain=new FormatConvertedBitmap(image,PixelFormats.Bgr24,null,0);
        var all=new byte[plain.PixelWidth*3*plain.PixelHeight]; plain.CopyPixels(all,plain.PixelWidth*3,0); return all;
    }
    // For each new pixel: the old one it starts in, and how much of it reaches into the next.
    static void Steps(int from,int to,out int[] at,out double[] next) {
        at=new int[to]; next=new double[to];
        for(int i=0;i<to;i++) {
            double start=(double)i*from/to,end=(double)(i+1)*from/to;
            at[i]=Math.Min(from-1,(int)(start+1e-9));
            if(at[i]+1<from && end>at[i]+1+1e-9) next[i]=(end-at[i]-1)/(end-start);
        }
    }
    // Enlarges without smoothing, so the squares in pixel art stay square.
    public static BitmapSource Sharp(BitmapSource image,int width,int height) {
        int w=image.PixelWidth; byte[] old=Pixels(image),made=new byte[width*3*height];
        int[] col,row; double[] colNext,rowNext;
        Steps(w,width,out col,out colNext); Steps(image.PixelHeight,height,out row,out rowNext);
        for(int y=0,n=0;y<height;y++) {
            int top=row[y]*w*3,under=rowNext[y]>0?w*3:0; double v=rowNext[y];
            for(int x=0;x<width;x++) {
                int at=top+col[x]*3,right=colNext[x]>0?3:0; double u=colNext[x];
                for(int c=0;c<3;c++,at++) {
                    double a=old[at]+(old[at+right]-old[at])*u,b=old[at+under]+(old[at+under+right]-old[at+under])*u;
                    made[n++]=(byte)(a+(b-a)*v+.5);
                }
            }
        }
        var result=BitmapSource.Create(width,height,96,96,PixelFormats.Bgr24,null,made,width*3); result.Freeze(); return result;
    }
    public static void Write(BitmapSource image,string file) {
        var png=new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(image));
        using(var f=new FileStream(file,FileMode.Create,FileAccess.Write)) png.Save(f);
    }
    // A struggling graphics card can hand back black areas and still report success, so compare small versions of both.
    public static bool Alike(BitmapSource a,BitmapSource b) {
        byte[] x=Pixels(a),y=Pixels(b); if(x.Length!=y.Length) return false;
        int far=0; for(int i=0;i<x.Length;i++) if(Math.Abs(x[i]-y[i])>64) far++;
        return far<x.Length*.03;
    }
    // Returns null when the graphics card cannot do it, or when stopped.
    public static BitmapSource Ai(BitmapSource image,int width,int height,Action<int> progress,Func<bool> stopped) {
        if(!File.Exists(Engine)) return null;
        try {if(Directory.Exists(Work)) Directory.Delete(Work,true);} catch(IOException) {} catch(UnauthorizedAccessException) {}
        string folder=Path.Combine(Work,Guid.NewGuid().ToString()),from=Path.Combine(folder,"in.png"),to=Path.Combine(folder,"out.png");
        try {
            Directory.CreateDirectory(folder); Write(image,from);
            // Smaller pieces need less graphics memory. Slower, so only the second try uses them.
            foreach(int piece in new[]{0,100}) {
                if(stopped()) return null;
                if(!Run(folder,piece,progress,stopped) || !File.Exists(to)) continue;
                if(!Alike(Load(from,64,64),Load(to,64,64))) continue;
                return Load(to,width,height);
            }
            return null;
        } finally {try {Directory.Delete(folder,true);} catch(IOException) {} catch(UnauthorizedAccessException) {}}
    }
    static bool Run(string folder,int piece,Action<int> progress,Func<bool> stopped) {
        bool failed=false; var clock=Stopwatch.StartNew();
        var info=new ProcessStartInfo(Engine,"-i in.png -o out.png -n realesrgan-x4plus-anime -s 4 -t "+piece+" -m \""+Path.Combine(Path.GetDirectoryName(Engine),"models")+"\"");
        info.UseShellExecute=false; info.CreateNoWindow=true; info.RedirectStandardError=true; info.WorkingDirectory=folder;
        using(var engine=new Process{StartInfo=info}) {
            engine.ErrorDataReceived+=(s,e)=>{
                string line=(e.Data??"").Trim(); double done;
                if(line.EndsWith("%") && Double.TryParse(line.TrimEnd('%').Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out done)) progress((int)done);
                else if(line.IndexOf("failed",StringComparison.OrdinalIgnoreCase)>=0) failed=true;
            };
            engine.Start(); engine.BeginErrorReadLine();
            try {engine.PriorityClass=ProcessPriorityClass.BelowNormal;} catch(Exception) {}
            while(!engine.WaitForExit(100)) if(failed || stopped() || clock.Elapsed>TimeSpan.FromMinutes(10)) {
                try {engine.Kill();} catch(Exception) {}
                engine.WaitForExit(5000); return false;
            }
            engine.WaitForExit(); return engine.ExitCode==0 && !failed;
        }
    }
}
// The before and after view. It takes the gallery's place, and its buttons take the toolbar's.
partial class Picker {
    class Look {
        public Photo Photo; public Size Target; public bool Stopped,Chosen,Saving; public int Done; public bool NoAi;
        public string Shown="BEFORE"; public Point Middle=new Point(.5,.5);
        public Dictionary<string,BitmapSource> Ready=new Dictionary<string,BitmapSource>();
    }
    static readonly string[] looks={"BEFORE","AI","SHARP PIXELS"};
    Look look; Border view; Button[] choices; Button keep;
    void LookSetup() {
        view=Find<Border>("View"); keep=Find<Button>("Keep");
        choices=Find<StackPanel>("Looks").Children.Cast<Button>().ToArray();
        for(int i=0;i<3;i++) {string name=looks[i];choices[i].Click+=delegate{look.Chosen=true;look.Shown=name;DrawLook();};}
        Find<Button>("Leave").Click+=delegate{CloseLook();};
        keep.Click+=delegate{Keep();};
        view.SizeChanged+=delegate{Place();};
        Point last=new Point();
        view.MouseLeftButtonDown+=(s,e)=>{last=e.GetPosition(view);view.CaptureMouse();view.Focus();};
        view.MouseLeftButtonUp+=delegate{view.ReleaseMouseCapture();};
        view.MouseMove+=(s,e)=>{if(!view.IsMouseCaptured)return;var now=e.GetPosition(view);Pan(last.X-now.X,last.Y-now.Y);last=now;};
        view.KeyDown+=(s,e)=>{
            int x=e.Key==Key.Left?-1:e.Key==Key.Right?1:0,y=e.Key==Key.Up?-1:e.Key==Key.Down?1:0;
            if(x!=0||y!=0){e.Handled=true;Pan(x*80,y*80);}
        };
        Application.Current.Exit+=delegate{if(look!=null)look.Stopped=true;};
    }
    void OpenLook(Photo p) {
        Size size;
        try {
            using(var file=File.Open(p.Path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)) {
                var frame=BitmapDecoder.Create(file,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None).Frames[0];
                size=new Size(frame.PixelWidth,frame.PixelHeight);
            }
        } catch(Exception) {Say("Could not open this picture. Check that the file is available.",false);return;}
        var screens=Screens();
        if(TooSmall(size,screens)==null) {Say("This picture is already sharp enough for your screen"+(screens.Count==1?".":"s."),false);return;}
        if(size.Width*size.Height>Improve.Most) {Say("This picture is too long to improve.",false);return;}
        var mine=new Look{Photo=p,Target=Improve.Target(size,screens)};
        mine.Ready["BEFORE"]=p.Preview; ShowLook(mine);
        var big=screens.OrderByDescending(s=>s.Width*s.Height).First();
        Say("Shown as it will look on your "+big.Width+" × "+big.Height+" screen. Drag to look around.",false);
        int w=(int)mine.Target.Width,h=(int)mine.Target.Height;
        Action<string,BitmapSource> ready=(name,image)=>win.Dispatcher.BeginInvoke(new Action(()=>{
            if(look!=mine)return;
            if(image!=null)mine.Ready[name]=image;
            else{mine.NoAi=true;Say("AI needs a newer graphics card or driver. Sharp pixels still works.",false);}
            // Show the result as it lands, unless another view was picked meanwhile.
            if(!mine.Chosen && (name=="AI" || image==null))mine.Shown=image==null?"SHARP PIXELS":name;
            DrawLook();
        }));
        var worker=new Thread(()=>{
            try {
                var original=Improve.Load(p.Path,0,0); ready("BEFORE",original);
                ready("SHARP PIXELS",Improve.Sharp(original,w,h));
                BitmapSource made=null;
                try {made=Improve.Ai(original,w,h,n=>win.Dispatcher.BeginInvoke(new Action(()=>{if(look==mine){mine.Done=n;DrawLook();}})),()=>mine.Stopped);} catch(Exception) {}
                if(!mine.Stopped)ready("AI",made);
            } catch(Exception) {
                win.Dispatcher.BeginInvoke(new Action(()=>{if(look==mine){CloseLook();Say("Could not open this picture. Check that the file is available.",false);}}));
            }
        });
        // Not a background thread: closing the app waits a moment for the AI to stop, so it never keeps running alone.
        worker.Priority=ThreadPriority.BelowNormal;worker.SetApartmentState(ApartmentState.STA);worker.Start();
    }
    void Swap(bool on) {
        Visibility a=on?Visibility.Collapsed:Visibility.Visible,b=on?Visibility.Visible:Visibility.Collapsed;
        foreach(string n in new[]{"Filters","Tools","Scroll"})Find<FrameworkElement>(n).Visibility=a;
        foreach(string n in new[]{"Looks","Choice","View"})Find<FrameworkElement>(n).Visibility=b;
    }
    void ShowLook(Look one) {look=one;Swap(true);DrawLook();view.Focus();}
    // Once saving starts it finishes, so Cancel waits for it.
    void CloseLook() {
        if(look==null||look.Saving)return;
        look.Stopped=true;look=null;view.Background=null;Swap(false);Draw();
    }
    void DrawLook() {
        for(int i=0;i<3;i++) {
            bool on=looks[i]==look.Shown,ready=look.Ready.ContainsKey(looks[i]);
            string extra=i==1 && !ready?(look.NoAi?"–":look.Done+"%"):"";
            Label(choices[i],looks[i],extra,on);
            choices[i].IsEnabled=ready;
            System.Windows.Automation.AutomationProperties.SetName(choices[i],looks[i]+(look.NoAi && i==1?", not available":extra!=""?", "+extra+" done":on?", showing":""));
        }
        keep.IsEnabled=look.Shown!="BEFORE" && look.Ready.ContainsKey(look.Shown);
        Place();
    }
    // One picture pixel per screen pixel, because a shrunken preview would hide the difference.
    void Place() {
        if(look==null||view.ActualWidth<1||view.ActualHeight<1||!look.Ready.ContainsKey(look.Shown))return;
        var source=PresentationSource.FromVisual(view);
        double dpi=source==null?1:source.CompositionTarget.TransformToDevice.M11;
        double w=look.Target.Width/dpi,h=look.Target.Height/dpi,grow=Math.Max(1,Math.Max(view.ActualWidth/w,view.ActualHeight/h));
        w*=grow;h*=grow;
        double x=Math.Max(0,Math.Min(w-view.ActualWidth,look.Middle.X*w-view.ActualWidth/2)),y=Math.Max(0,Math.Min(h-view.ActualHeight,look.Middle.Y*h-view.ActualHeight/2));
        look.Middle=new Point((x+view.ActualWidth/2)/w,(y+view.ActualHeight/2)/h);
        x=Math.Round(x*dpi)/dpi;y=Math.Round(y*dpi)/dpi;
        var brush=new ImageBrush(look.Ready[look.Shown]){Stretch=Stretch.Fill,Viewbox=new Rect(x/w,y/h,view.ActualWidth/w,view.ActualHeight/h)};
        RenderOptions.SetBitmapScalingMode(brush,BitmapScalingMode.HighQuality);
        view.Background=brush;view.Tag=new Size(w,h);
    }
    void Pan(double x,double y) {
        if(look==null||!(view.Tag is Size))return;
        var size=(Size)view.Tag;look.Middle=new Point(look.Middle.X+x/size.Width,look.Middle.Y+y/size.Height);Place();
    }
    void Keep() {
        var done=look;var image=done.Ready[done.Shown];bool ai=done.Shown=="AI";
        keep.IsEnabled=false;done.Saving=done.Stopped=true;Say("Saving…",true);
        var worker=new Thread(()=>{
            Photo made=null;
            try {made=SaveCopy(done.Photo,ai?"improved":"sharp",f=>Improve.Write(image,f));} catch(Exception) {}
            win.Dispatcher.BeginInvoke(new Action(()=>{
                done.Saving=false;
                if(made==null){done.NoAi=!done.Ready.ContainsKey("AI");Say("Could not save it. Check that your library folder opens, then try again.",false);if(look==done)DrawLook();return;}
                photos=new[]{made}.Concat(photos).ToList();
                if(look==done)CloseLook();
                if(Apply(made))Say("Saved as a new picture and set as your background. The original is still here.",false);
                Scan();
            }));
        });
        worker.SetApartmentState(ApartmentState.STA);worker.Start();
    }
}
