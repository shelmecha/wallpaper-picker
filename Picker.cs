using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Windows.Interop;

partial class Picker : Library {
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool SystemParametersInfo(int action,int length,System.Text.StringBuilder path,int flags);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window,int attribute,ref int value,int size);
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int process);
    static string Current() {
        var buf=new System.Text.StringBuilder(1024);
        SystemParametersInfo(115,buf.Capacity,buf,0); return buf.ToString();
    }
    Window win;
    WrapPanel gallery;
    TextBlock status;
    Button[] filters;
    List<Photo> photos=new List<Photo>();
    Library library=new Library();
    string active;
    int filter;
    bool busy,again;
    List<string> pending=new List<string>();
    Random random=new Random();
    DispatcherTimer timer=new DispatcherTimer();
    FileSystemWatcher watcher;
    static Brush Color(string hex){return (Brush)new BrushConverter().ConvertFromString(hex);}
    T Find<T>(string n) where T:class {return win.FindName(n) as T;}
    public Picker() {
        using(var stream=typeof(Picker).Assembly.GetManifestResourceStream("Picker.xaml"))
            win=(Window)System.Windows.Markup.XamlReader.Load(stream);
        gallery=Find<WrapPanel>("Gallery");status=Find<TextBlock>("Status");
        filters=Find<StackPanel>("Filters").Children.Cast<Button>().ToArray();
        for(int i=0;i<3;i++){int index=i;filters[i].Click+=delegate{filter=index;Draw();};}
        Find<Button>("Folder").Click+=delegate{if(!Directory.Exists(Root)){Scan();return;}Process.Start("explorer.exe","\""+Root+"\"");};
        Find<Button>("Add").Click+=delegate{
            var d=new Microsoft.Win32.OpenFileDialog{Multiselect=true,Filter="Pictures|*.png;*.jpg;*.jpeg;*.bmp"};
            if(d.ShowDialog(win)==true){pending.AddRange(d.FileNames);filter=0;Scan();}
        };
        Find<Button>("Shuffle").Click+=delegate{Shuffle();};
        gallery.SizeChanged+=(s,e)=>{if(e.WidthChanged) Resize();};
        win.PreviewKeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape)win.Close();};
        win.SourceInitialized+=delegate{
            // 20 = dark title bar, 35 = its color as BGR, matching the window background.
            var handle=new WindowInteropHelper(win).Handle; int dark=1,color=0x191514;
            DwmSetWindowAttribute(handle,20,ref dark,4); DwmSetWindowAttribute(handle,35,ref color,4);
        };
        timer.Interval=TimeSpan.FromSeconds(3);
        timer.Tick+=delegate{timer.Stop();Scan();};
        Application.Current.Exit+=delegate{if(watcher!=null)watcher.Dispose();};
    }
    void Changed(object s,FileSystemEventArgs e) {
        if(!System.Text.RegularExpressions.Regex.IsMatch(e.Name??"",@"(?i)\.(png|jpe?g|bmp)$"))return;
        win.Dispatcher.BeginInvoke(new Action(()=>{timer.Stop();timer.Start();}));
    }
    void Show(){win.Show();if(win.WindowState==WindowState.Minimized)win.WindowState=WindowState.Normal;win.Activate();Scan();}
    void Scan(){
        if(busy){again=true;return;}
        try{
            if(!Directory.Exists(Drive))throw new IOException();
            Directory.CreateDirectory(Root);
        }catch(Exception){
            status.Text="Waiting for Google Drive  ·  "+Root;
            timer.Interval=TimeSpan.FromSeconds(20);timer.Start();return;
        }
        timer.Interval=TimeSpan.FromSeconds(3);
        busy=true;
        string current=Current();
        string[] extra=pending.ToArray();pending.Clear();
        var worker=new Thread(()=>{
            library.CurrentKey=null;
            List<Photo> list;
            try {list=library.Scan(extra,current);}
            catch(Exception){win.Dispatcher.BeginInvoke(new Action(()=>{busy=false;pending.InsertRange(0,extra);status.Text="Could not read Google Drive. Retrying…";timer.Start();}));return;}
            win.Dispatcher.BeginInvoke(new Action(()=>{
                photos=list;
                var path=Current();
                if(path==current)active=library.CurrentKey;
                else active=photos.Where(p=>String.Equals(p.Path,path,StringComparison.OrdinalIgnoreCase)).Select(p=>p.Key).FirstOrDefault();
                foreach(var p in list){string saved=Read(p.Key);if(saved=="Light"||saved=="Dark")p.Tone=saved;}
                Draw();
            }));
            try {library.Tidy(current);} catch(Exception) {}
            bool renamed=false;
            try {renamed=Rename(Current);} catch(Exception) {}
            win.Dispatcher.BeginInvoke(new Action(()=>{
                busy=false;
                if(again||renamed){again=false;Scan();}
            }));
        });
        worker.IsBackground=true;worker.Priority=ThreadPriority.BelowNormal;worker.SetApartmentState(ApartmentState.STA);worker.Start();
    }
    IEnumerable<Photo> Visible(){return photos.Where(p=>filter==0||p.Tone==(filter==1?"Light":"Dark"));}
    bool Shuffle(){
        var options=Visible().Where(p=>p.Key!=active).ToList();
        if(options.Count==0){status.Text="Choose a collection with another wallpaper to shuffle.";return false;}
        return Apply(options[random.Next(options.Count)]);
    }
    bool Apply(Photo p){
        if(!File.Exists(p.Path)||!SystemParametersInfo(20,0,new System.Text.StringBuilder(p.Path),3)){
            status.Text="Windows could not apply this image. Check that the file is available.";return false;
        }
        active=p.Key;Draw();status.Text="Applied  ·  "+p.Title; return true;
    }
    void Resize(){
        double width=gallery.ActualWidth;
        int columns=Math.Max(1,(int)((width+12)/310));
        foreach(FrameworkElement card in gallery.Children)card.Width=Math.Max(100,Math.Floor(width/columns)-12);
    }
    void Draw(){
        gallery.Children.Clear();
        for(int i=0;i<3;i++)filters[i].Background=Color(i==filter?"#554A82":"#292B32");
        foreach(var p in Visible()){
            var card=new StackPanel{Margin=new Thickness(0,0,12,16)};
            var art=new Border{Height=142,CornerRadius=new CornerRadius(10),Background=new ImageBrush(p.Preview){Stretch=Stretch.UniformToFill},BorderBrush=Color("#C7BCFF"),BorderThickness=new Thickness(active==p.Key?3:0)};
            if(active==p.Key) art.Child=new Border{Background=Color("#DE18181D"),CornerRadius=new CornerRadius(6),Padding=new Thickness(9,4,9,4),VerticalAlignment=VerticalAlignment.Top,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(8),Child=new TextBlock{Text="✓  Current",FontSize=12}};
            var button=new Button{Content=art,Padding=new Thickness(0),Margin=new Thickness(0),ToolTip="Use "+p.Title};
            System.Windows.Automation.AutomationProperties.SetName(button,"Use "+p.Title);
            button.FocusVisualStyle=(Style)win.FindResource("Focus");
            button.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><ContentPresenter/></ControlTemplate>");
            button.Click+=delegate{Apply(p);};card.Children.Add(button);
            var line=new DockPanel{Margin=new Thickness(1,7,0,0)};
            var tone=new Button{Content=p.Tone=="Light"?"☀  Light":"☾  Dark",FontSize=12,Padding=new Thickness(9,4,9,4),Margin=new Thickness(6,0,0,0),ToolTip="Switch to "+(p.Tone=="Light"?"Dark":"Light")};
            tone.Click+=delegate{p.Tone=p.Tone=="Light"?"Dark":"Light";Save(p.Key,p.Tone);Draw();};
            DockPanel.SetDock(tone,Dock.Right);line.Children.Add(tone);
            line.Children.Add(new TextBlock{Text=p.Title,ToolTip=p.Path,TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center});
            card.Children.Add(line);gallery.Children.Add(card);
        }
        Resize();
        if(photos.Count==0) status.Text="No pictures yet. Choose Add images to start.";
        else if(gallery.Children.Count==0) status.Text="No "+(filter==1?"light":"dark")+" pictures yet.";
        else status.Text=gallery.Children.Count+(gallery.Children.Count==1?" picture":" pictures")+"    ·    Click a picture to use it. Click Light or Dark under it to fix a wrong label.";
        status.Text+=(library.Errors>0?"    ·    "+library.Errors+" could not be read":"")+(library.Fallback>0?"    ·    "+library.Fallback+" waiting for a name":"");
    }
    static EventWaitHandle signal,syncSignal;
    [STAThread] static void Main(string[] args){
        Directory.CreateDirectory(Data);
        ServicePointManagerSetup();
        bool owner;
        signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\ShelviWallpaperPicker",out owner);
        bool sync=args.Contains("--sync"),first;
        syncSignal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\ShelviWallpaperPickerSync",out first);
        if(!owner){AllowSetForegroundWindow(-1);(sync?syncSignal:signal).Set();return;}
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        if(sync && !Sync()) return;
        app.ShutdownMode=ShutdownMode.OnMainWindowClose;
        var picker=new Picker();
        ThreadPool.RegisterWaitForSingleObject(signal,(s,t)=>app.Dispatcher.BeginInvoke(new Action(picker.Show)),null,-1,false);
        ThreadPool.RegisterWaitForSingleObject(syncSignal,(s,t)=>app.Dispatcher.BeginInvoke(new Action(picker.Show)),null,-1,false);
        app.MainWindow=picker.win;
        if(Directory.Exists(Downloads)){
            picker.watcher=new FileSystemWatcher(Downloads);
            picker.watcher.Created+=picker.Changed;picker.watcher.Renamed+=picker.Changed;picker.watcher.Changed+=picker.Changed;
            picker.watcher.EnableRaisingEvents=true;
        }
        picker.Show();
        app.Run();
    }
    public static void ServicePointManagerSetup(){System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;}
}
