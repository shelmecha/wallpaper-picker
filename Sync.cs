using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

// "Sync new wallpaper downloads": one scan, a short message in the corner, then exit.
partial class Picker {
    class Popup : Window {
        public TextBlock Head=new TextBlock{FontSize=15,FontWeight=FontWeights.SemiBold,Foreground=Color("#F5F5FA"),TextWrapping=TextWrapping.Wrap};
        public TextBlock Body=new TextBlock{FontSize=13,Foreground=Color("#BEBCCB"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,0)};
        public Popup() {
            Title="Wallpaper Picker"; Width=340; SizeToContent=SizeToContent.Height;
            WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.NoResize; AllowsTransparency=true; Background=Brushes.Transparent;
            Topmost=true; ShowInTaskbar=false; ShowActivated=false; FontFamily=new FontFamily("Segoe UI");
            var text=new StackPanel(); text.Children.Add(Head); text.Children.Add(Body);
            Content=new Border{Background=Color("#141519"),BorderBrush=Color("#3A3C46"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),Padding=new Thickness(18,14,18,16),Child=text};
            System.Windows.Automation.AutomationProperties.SetLiveSetting(Head,System.Windows.Automation.AutomationLiveSetting.Polite);
            SizeChanged+=delegate{var area=SystemParameters.WorkArea;Left=area.Right-ActualWidth-16;Top=area.Bottom-ActualHeight-16;};
            MouseLeftButtonUp+=delegate{Close();};
            if(SystemParameters.ClientAreaAnimation) Loaded+=delegate{BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(150)));};
        }
        public void Say(string[] message){Head.Text=message[0];Body.Text=message[1];}
    }
    static string Count(int n){return n==1?"1 wallpaper":n+" wallpapers";}
    public static string[] Report(int added,int moved,int errors) {
        string failed=errors==0?"":(errors==1?"1 picture":errors+" pictures")+" could not be read. If a download is still running, sync again when it finishes.";
        if(added>0) return new[]{Count(added)+" added",failed!=""?failed:moved>=added?"Saved to your library and cleared from Downloads.":"Saved to your library. Some originals are still in Downloads."};
        if(moved>0) return new[]{"Downloads cleared",failed!=""?failed:Count(moved)+(moved==1?" was":" were")+" already in your library."};
        if(errors>0) return new[]{"Sync could not finish",failed};
        return new[]{"No new wallpapers","Nothing new from Wallhaven in Downloads."};
    }
    static string[] SyncOnce() {
        try {
            if(!Ready()) return new[]{"Library folder isn't available","Check that "+Path.GetPathRoot(Root)+" is connected, then sync again."};
            Directory.CreateDirectory(Root);
            var library=new Library(); string current=Current();
            library.Scan(new string[0],current);
            int moved=library.Tidy(current);
            try {Rename(Current);} catch(Exception) {}
            return Report(library.Added,moved,library.Errors);
        } catch(Exception) {return new[]{"Sync could not finish","Check that your library folder opens, then sync again."};}
    }
    // Returns true when the full app was asked for while the message was showing.
    static bool Sync() {
        bool working=false,open=false; DateTime done=DateTime.MaxValue;
        var popup=new Popup(); var frame=new DispatcherFrame();
        Action start=()=>{
            working=true; popup.Say(new[]{"Checking Downloads…","Looking for new Wallhaven pictures."});
            var worker=new Thread(()=>{
                var result=SyncOnce();
                popup.Dispatcher.BeginInvoke(new Action(()=>{popup.Say(result);working=false;done=DateTime.UtcNow;if(!popup.IsLoaded)frame.Continue=false;}));
            });
            worker.SetApartmentState(ApartmentState.STA); worker.Start();
        };
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(200)};
        timer.Tick+=delegate{
            if(working) return;
            if(signal.WaitOne(0)) {open=true;popup.Close();}
            else if(syncSignal.WaitOne(0)) start();
            else if(!popup.IsMouseOver && DateTime.UtcNow-done>TimeSpan.FromSeconds(5)) popup.Close();
        };
        // Clicking the message away never interrupts a copy.
        popup.Closed+=delegate{timer.Stop();if(!working)frame.Continue=false;};
        start(); popup.Show(); timer.Start();
        Dispatcher.PushFrame(frame);
        return open || signal.WaitOne(0);
    }
}
