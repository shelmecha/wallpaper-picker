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
    Border note;
    DispatcherTimer hide=new DispatcherTimer{Interval=TimeSpan.FromSeconds(3)};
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
        gallery=Find<WrapPanel>("Gallery");status=Find<TextBlock>("Status");note=Find<Border>("Note");
        hide.Tick+=delegate{hide.Stop();note.Visibility=Visibility.Collapsed;};
        filters=Find<StackPanel>("Filters").Children.Cast<Button>().ToArray();
        for(int i=0;i<3;i++){int index=i;filters[i].Click+=delegate{filter=index;Draw();};}
        Find<Button>("Folder").Click+=delegate{if(!Directory.Exists(Root)){Scan();return;}Process.Start("explorer.exe","\""+Root+"\"");};
        Find<Button>("Add").Click+=delegate{
            var d=new Microsoft.Win32.OpenFileDialog{Multiselect=true,Filter="Pictures|*.png;*.jpg;*.jpeg;*.bmp"};
            if(d.ShowDialog(win)==true){pending.AddRange(d.FileNames);filter=0;Scan();}
        };
        Find<Button>("Shuffle").Click+=delegate{Shuffle();};
        LookSetup();
        gallery.SizeChanged+=(s,e)=>{if(e.WidthChanged) Resize();};
        win.PreviewKeyDown+=(s,e)=>{if(e.Key!=System.Windows.Input.Key.Escape||editing)return;if(open!=null)open.IsOpen=false;else if(look!=null)CloseLook();else win.Close();};
        using(var icon=typeof(Picker).Assembly.GetManifestResourceStream("picker.ico"))
            Find<Image>("Mark").Source=System.Windows.Media.Imaging.BitmapDecoder.Create(icon,System.Windows.Media.Imaging.BitmapCreateOptions.None,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad).Frames.First(x=>x.PixelWidth==64);
        big=Find<Button>("Big");
        Find<Button>("Small").Click+=delegate{win.WindowState=WindowState.Minimized;};
        Find<Button>("Shut").Click+=delegate{win.Close();};
        big.Click+=delegate{Maximize();};
        win.StateChanged+=delegate{Fit();};Fit();
        win.SourceInitialized+=delegate{
            // 20 = dark title bar, 35 = its color as BGR, matching the window background.
            var handle=new WindowInteropHelper(win).Handle; HwndSource.FromHwnd(handle).AddHook(Hook); int dark=1,color=0x131110;
            DwmSetWindowAttribute(handle,20,ref dark,4); DwmSetWindowAttribute(handle,35,ref color,4);
        };
        timer.Interval=TimeSpan.FromSeconds(3);
        timer.Tick+=delegate{timer.Stop();Scan();};
        Application.Current.Exit+=delegate{if(watcher!=null)watcher.Dispose();};
    }
    Button big;
    void Maximize(){win.WindowState=win.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;}
    void Fit(){
        bool full=win.WindowState==WindowState.Maximized;
        // Windows pushes a maximized window past the screen edge by its frame.
        double edge=SystemParameters.WindowResizeBorderThickness.Left;
        win.BorderThickness=new Thickness(full?edge:0);
        Find<System.Windows.Shapes.Path>("BigIcon").Data=Geometry.Parse(full?"M9,9 H18 A2,2 0 0 1 20,11 V18 A2,2 0 0 1 18,20 H11 A2,2 0 0 1 9,18 Z M5,15 A1.5,1.5 0 0 1 4,13.5 V6 A2,2 0 0 1 6,4 H13.5 A1.5,1.5 0 0 1 15,5":"M7,5 H17 A2,2 0 0 1 19,7 V17 A2,2 0 0 1 17,19 H7 A2,2 0 0 1 5,17 V7 A2,2 0 0 1 7,5 Z");
    }
    // Telling Windows where the maximize button is keeps its snap layouts on hover. It then sends the mouse to us as window messages.
    IntPtr Hook(IntPtr window,int message,IntPtr w,IntPtr l,ref bool handled){
        const int hit=0x84,move=0xA0,down=0xA1,up=0xA2,leave=0x2A2,maximize=9;
        if(message==hit && big.IsVisible){
            long at=l.ToInt64();
            var p=big.PointFromScreen(new Point((short)(at&0xFFFF),(short)((at>>16)&0xFFFF)));
            if(p.X>=0 && p.Y>=0 && p.X<big.ActualWidth && p.Y<big.ActualHeight){handled=true;return new IntPtr(maximize);}
            big.Tag=null;
        }
        else if(message==move) big.Tag=w.ToInt32()==maximize?"hot":null;
        else if(message==leave) big.Tag=null;
        else if((message==down || message==up) && w.ToInt32()==maximize){handled=true;if(message==up){big.Tag=null;Maximize();}}
        return IntPtr.Zero;
    }
    void Changed(object s,FileSystemEventArgs e) {
        if(!System.Text.RegularExpressions.Regex.IsMatch(e.Name??"",@"(?i)\.(png|jpe?g|bmp)$"))return;
        win.Dispatcher.BeginInvoke(new Action(()=>{timer.Stop();timer.Start();}));
    }
    void Show(){win.Show();if(win.WindowState==WindowState.Minimized)win.WindowState=WindowState.Normal;win.Activate();Scan();}
    void Scan(){
        if(busy){again=true;return;}
        try{
            if(!Ready())throw new IOException();
            Directory.CreateDirectory(Root);
        }catch(Exception){
            Say("Waiting for the library folder: "+Root,true);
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
            catch(Exception){win.Dispatcher.BeginInvoke(new Action(()=>{busy=false;pending.InsertRange(0,extra);Say("Could not read the library folder. Retrying…",true);timer.Start();}));return;}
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
        if(options.Count==0){Say("There is no other picture here to shuffle to.",false);return false;}
        return Apply(options[random.Next(options.Count)]);
    }
    bool Apply(Photo p){
        if(File.Exists(p.Path)) FitScreens();
        if(!File.Exists(p.Path)||!SystemParametersInfo(20,0,new System.Text.StringBuilder(p.Path),3)){
            Say("Windows could not use this picture. Check that the file is available.",false);return false;
        }
        active=p.Key;Draw();
        string soft=Soft(p.Path); if(soft!=null) Say(soft,false);
        return true;
    }
    // Windows sizes the picture for each screen. Fill, Fit and Span keep its shape. The others can stretch it or leave gaps, so they become Fill.
    public static bool Shaped(string style,string tile){return tile!="1" && (style=="10"||style=="6"||style=="22");}
    static void FitScreens(){
        try{
            using(var desk=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop",true)){
                if(Shaped(Convert.ToString(desk.GetValue("WallpaperStyle")),Convert.ToString(desk.GetValue("TileWallpaper")))) return;
                desk.SetValue("WallpaperStyle","10"); desk.SetValue("TileWallpaper","0");
            }
        }catch(Exception){}
    }
    [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
    static extern bool EnumDisplaySettingsW(string device,int mode,byte[] settings);
    public static List<Size> Screens(){
        var found=new List<Size>();
        for(int i=1;i<=16;i++){
            // A DEVMODEW: its own size is at byte 68, width at 172 and height at 176.
            var mode=new byte[220]; mode[68]=220;
            if(EnumDisplaySettingsW(@"\\.\DISPLAY"+i,-1,mode)) found.Add(new Size(BitConverter.ToInt32(mode,172),BitConverter.ToInt32(mode,176)));
        }
        return found.Where(s=>s.Width>0 && s.Height>0).ToList();
    }
    // Says so when a picture has to be enlarged enough to look soft.
    public static string TooSmall(Size picture,IEnumerable<Size> screens){
        var worst=screens.Where(s=>Math.Max(s.Width/picture.Width,s.Height/picture.Height)>1.25).OrderByDescending(s=>s.Width*s.Height).ToList();
        return worst.Count==0?null:"This picture is small for your "+worst[0].Width+" × "+worst[0].Height+" screen, so it may look soft there. Right-click it to improve it.";
    }
    static string Soft(string path){
        try{
            using(var file=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)){
                var frame=System.Windows.Media.Imaging.BitmapDecoder.Create(file,System.Windows.Media.Imaging.BitmapCreateOptions.DelayCreation,System.Windows.Media.Imaging.BitmapCacheOption.None).Frames[0];
                return TooSmall(new Size(frame.PixelWidth,frame.PixelHeight),Screens());
            }
        }catch(Exception){return null;}
    }
    // Messages float over the gallery and leave by themselves, unless something needs attention.
    void Say(string text,bool stay){
        status.Text=text;note.Visibility=text==""?Visibility.Collapsed:Visibility.Visible;
        hide.Stop();if(!stay)hide.Start();
    }
    void Resize(){
        double width=gallery.ActualWidth;
        int columns=Math.Max(1,Math.Min(7,(int)Math.Round(width/320)));
        foreach(StackPanel card in gallery.Children){
            card.Width=Math.Max(100,Math.Floor(width/columns)-Gap);
            ((FrameworkElement)((Button)card.Children[0]).Content).Height=Math.Round(card.Width/2);
        }
    }
    const double Gap=12;
    public static FontFamily Font(string names){return new FontFamily(new Uri("pack://application:,,,/"),names);}
    FontFamily mono=Font("./fonts/#Geist Mono, Consolas");
    FrameworkElement Icon(string name,double size){
        var path=new System.Windows.Shapes.Path{Data=(Geometry)win.FindResource(name),Style=(Style)win.FindResource("Icon")};
        return new Viewbox{Width=size,Height=size,Child=path};
    }
    bool editing;
    ContextMenu open;
    ContextMenu Menu(Photo p){
        var menu=new ContextMenu{Style=(Style)win.FindResource("Menu"),FontFamily=win.FontFamily};
        menu.Opened+=delegate{open=menu;};menu.Closed+=delegate{open=null;};
        // Closing the menu gives focus back to the picture, so wait for that before starting.
        Action<string,Action<Photo>> add=(text,work)=>{
            var item=new MenuItem{Header=text,Style=(Style)win.FindResource("MenuRow")};
            item.Click+=delegate{win.Dispatcher.BeginInvoke(new Action(()=>{var now=photos.FirstOrDefault(x=>x.Key==p.Key);if(now!=null)work(now);}),DispatcherPriority.Background);};
            menu.Items.Add(item);
        };
        add("Improve for my screen",OpenLook);add("Rename",Edit);add("Delete",Delete);
        return menu;
    }
    // The title turns into a text box. Enter or clicking away saves, Esc cancels.
    void Edit(Photo p){
        var card=gallery.Children.Cast<StackPanel>().FirstOrDefault(c=>(string)c.Tag==p.Key);
        if(card==null||editing)return;
        var line=(DockPanel)card.Children[1];
        string shown=p.Title.Replace(" - ",", ");
        var box=new TextBox{Text=shown,MaxLength=145,Style=(Style)win.FindResource("Name")};
        System.Windows.Automation.AutomationProperties.SetName(box,"New name for "+shown);
        line.Children.RemoveAt(line.Children.Count-1);line.Children.Add(box);
        editing=true;
        Action<bool,bool> finish=(save,leaving)=>{
            if(!editing)return;
            string title=CleanName(box.Text),problem=null;
            if(save && title!=shown){
                problem=BadName(title);
                if(problem!=null && !leaving){Say(problem,false);return;}
                if(problem==null) problem=Move(p,title);
            }
            editing=false;Draw();
            if(problem!=null)Say(problem,false);
            Scan();
        };
        box.PreviewKeyDown+=(s,e)=>{
            if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;finish(true,false);}
            else if(e.Key==System.Windows.Input.Key.Escape){e.Handled=true;finish(false,false);}
        };
        box.LostKeyboardFocus+=(s,e)=>{if(!(e.NewFocus is ContextMenu))finish(true,true);};
        box.Focus();box.SelectAll();box.BringIntoView();
    }
    string Move(Photo p,string title){
        bool on=String.Equals(p.Path,Current(),StringComparison.OrdinalIgnoreCase);
        try{p.Path=Retitle(p.Path,title);p.Title=Title(p.Path);}
        catch(Exception){return "Could not rename it. The file may be busy, so try again in a moment.";}
        // Windows remembers the background by its path, so point it at the new one.
        if(on && !SystemParametersInfo(20,0,new System.Text.StringBuilder(p.Path),3)) return "Renamed. Click the picture to use it as your background again.";
        return null;
    }
    void Delete(Photo p){
        if(p.Key==active||String.Equals(p.Path,Current(),StringComparison.OrdinalIgnoreCase)){Say("This is your background right now. Use another picture first, then delete this one.",false);return;}
        bool no=false;
        try{no=Discard(p.Path,new WindowInteropHelper(win).Handle);}catch(Exception){}
        if(File.Exists(p.Path)){if(!no)Say("Could not delete it. The file may be busy, so try again in a moment.",false);return;}
        photos=photos.Where(x=>x.Key!=p.Key).ToList();Draw();
        Say("Deleted "+p.Title.Replace(" - ",", ")+".",false);
        Scan();
    }
    // A toolbar choice: its name, a quieter number, and a filled background on the one showing.
    void Label(Button button,string name,string extra,bool on){
        var label=new TextBlock{FontFamily=mono,FontSize=12,FontWeight=FontWeights.Medium};
        label.Inlines.Add(name);
        if(extra!="")label.Inlines.Add(new System.Windows.Documents.Run("  "+extra){Foreground=Color(on?"#9A9CA6":"#7F818C")});
        button.Content=label;
        if(on){button.Background=Color("#222429");button.Foreground=Color("#F3F3F5");}
        else{button.ClearValue(Control.BackgroundProperty);button.ClearValue(Control.ForegroundProperty);}
    }
    void Draw(){
        // A finished scan must not wipe a name that is being typed. The edit draws again when it ends.
        if(editing)return;
        gallery.Children.Clear();
        var names=new[]{"ALL","LIGHT","DARK"};
        for(int i=0;i<3;i++){
            int count=i==0?photos.Count:photos.Count(p=>p.Tone==(i==1?"Light":"Dark"));
            Label(filters[i],names[i],count.ToString(),i==filter);
            System.Windows.Automation.AutomationProperties.SetName(filters[i],names[i].Substring(0,1)+names[i].Substring(1).ToLowerInvariant()+", "+count+(i==filter?", showing":""));
        }
        foreach(var p in Visible()){
            string title=p.Title.Replace(" - ",", ");
            var card=new StackPanel{Tag=p.Key,ContextMenu=Menu(p),Background=Brushes.Transparent,Margin=new Thickness(0,0,Gap,18)};
            bool on=active==p.Key;
            var picture=new Border{CornerRadius=new CornerRadius(on?6:8),Background=new ImageBrush(p.Preview){Stretch=Stretch.UniformToFill}};
            // The dark gap keeps the ring visible on pictures of the same colour.
            var art=new Border{CornerRadius=new CornerRadius(11),BorderBrush=Color("#C7BCFF"),BorderThickness=new Thickness(on?2:0),Padding=new Thickness(on?3:0),Child=picture};
            var button=new Button{Content=art,ToolTip="Use this picture"};
            System.Windows.Automation.AutomationProperties.SetName(button,(on?"Current: ":"Use ")+title);
            button.Height=Double.NaN;
            button.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'><Grid><ContentPresenter/><Border x:Name='shine' CornerRadius='8' Background='#FFFFFF' Opacity='0' IsHitTestVisible='False'/></Grid><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='shine' Property='Opacity' Value='.1'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
            button.Click+=delegate{Apply(p);};card.Children.Add(button);
            var line=new DockPanel{Margin=new Thickness(1,6,0,0)};
            var tone=new Button{Content=Icon(p.Tone,15),Width=28,Height=28,Padding=new Thickness(0),ToolTip=p.Tone+". Click to move it to "+(p.Tone=="Light"?"Dark":"Light")};
            System.Windows.Automation.AutomationProperties.SetName(tone,title+" is "+p.Tone+". Move it to "+(p.Tone=="Light"?"Dark":"Light"));
            tone.Click+=delegate{p.Tone=p.Tone=="Light"?"Dark":"Light";Save(p.Key,p.Tone);Draw();};
            DockPanel.SetDock(tone,Dock.Right);line.Children.Add(tone);
            if(on){var mark=new TextBlock{Text="IN USE",FontFamily=mono,FontSize=11,FontWeight=FontWeights.Medium,Foreground=Color("#C7BCFF"),VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(10,0,6,0)};DockPanel.SetDock(mark,Dock.Right);line.Children.Add(mark);}
            line.Children.Add(new TextBlock{Text=title,ToolTip=p.Path,TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center});
            card.Children.Add(line);gallery.Children.Add(card);
        }
        Resize();
        if(look!=null)return;
        if(photos.Count==0) Say("No pictures yet. Use + to add some.",true);
        else if(gallery.Children.Count==0) Say("No "+(filter==1?"light":"dark")+" pictures yet.",true);
        else if(library.Errors>0) Say(library.Errors+(library.Errors==1?" picture":" pictures")+" could not be read.",false);
        else if(!hide.IsEnabled) Say("",false);
    }
    static EventWaitHandle signal,syncSignal;
    [STAThread] static void Main(string[] args){
        Directory.CreateDirectory(Data);
        ServicePointManagerSetup();
        // Links from the browser extension arrive as wallpaperpicker:save/<id>. They run beside the open app.
        if(args.Length>0 && args[0].StartsWith("wallpaperpicker:",StringComparison.OrdinalIgnoreCase)){
            string code=Requested(args[0]);
            if(code==null)return;
            new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            Sync(()=>SaveOnce(code),new[]{"Saving wallpaper…","Getting it from Wallhaven."});
            return;
        }
        bool owner;
        signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\WallpaperPicker",out owner);
        bool sync=args.Contains("--sync"),first;
        syncSignal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\WallpaperPickerSync",out first);
        if(!owner){AllowSetForegroundWindow(-1);(sync?syncSignal:signal).Set();return;}
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        if(sync && !Sync(SyncOnce,new[]{"Checking Downloads…","Looking for new Wallhaven pictures."})) return;
        app.ShutdownMode=ShutdownMode.OnMainWindowClose;
        var picker=new Picker();
        ThreadPool.RegisterWaitForSingleObject(signal,(s,t)=>app.Dispatcher.BeginInvoke(new Action(picker.Show)),null,-1,false);
        ThreadPool.RegisterWaitForSingleObject(syncSignal,(s,t)=>app.Dispatcher.BeginInvoke(new Action(picker.Show)),null,-1,false);
        var refresh=new EventWaitHandle(false,EventResetMode.AutoReset,RefreshName);
        ThreadPool.RegisterWaitForSingleObject(refresh,(s,t)=>app.Dispatcher.BeginInvoke(new Action(picker.Scan)),null,-1,false);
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
