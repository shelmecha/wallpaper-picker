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
        // Several saves can run at once. Each message takes the first free place, going up the screen.
        int slot; Mutex place;
        void Take() {
            for(slot=0;slot<5;slot++) {
                place=new Mutex(false,@"Local\WallpaperPickerMessage"+slot);
                try {if(place.WaitOne(0)) return;} catch(AbandonedMutexException) {return;}
                place.Dispose(); place=null;
            }
            slot=0;
        }
        public TextBlock Head=new TextBlock{FontSize=14,FontWeight=FontWeights.Medium,Foreground=Color("#F3F3F5"),TextWrapping=TextWrapping.Wrap};
        public TextBlock Body=new TextBlock{FontSize=13,Foreground=Color("#9A9CA6"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,0)};
        public Popup() {
            Take(); Closed+=delegate{if(place!=null){place.ReleaseMutex();place.Dispose();place=null;}};
            Title="Wallpaper Picker"; Width=340; SizeToContent=SizeToContent.Height;
            WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.NoResize; AllowsTransparency=true; Background=Brushes.Transparent;
            Topmost=true; ShowInTaskbar=false; ShowActivated=false; FontFamily=Font("./fonts/#Geist, Segoe UI");
            var text=new StackPanel(); text.Children.Add(Head); text.Children.Add(Body);
            Content=new Border{Background=Color("#101113"),BorderBrush=Color("#33353C"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),Padding=new Thickness(18,14,18,16),Child=text};
            System.Windows.Automation.AutomationProperties.SetLiveSetting(Head,System.Windows.Automation.AutomationLiveSetting.Polite);
            SizeChanged+=delegate{var area=SystemParameters.WorkArea;Left=area.Right-ActualWidth-16;Top=area.Bottom-ActualHeight-16-slot*104;};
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
    static string[] SaveOnce(string code) {
        try {
            if(!Ready()) return new[]{"Library folder isn't available","Check that "+Path.GetPathRoot(Root)+" is connected, then save again."};
            Directory.CreateDirectory(Root);
            bool added; string title=new Library().Import(code,Current(),out added).Replace(" - ",", ");
            EventWaitHandle open;
            if(added && EventWaitHandle.TryOpenExisting(RefreshName,out open)) using(open) open.Set();
            return new[]{added?"Wallpaper saved":"Already in your library",title};
        } catch(System.Net.WebException ex) {
            var reply=ex.Response as System.Net.HttpWebResponse; int status=reply==null?0:(int)reply.StatusCode;
            if(status==401||status==403||status==404) return new[]{"Wallhaven won't share this one","It may be private, deleted, or need you to sign in. Download it in your browser instead."};
            if(status==429) return new[]{"Wallhaven is busy","Wait a minute, then save again."};
            return new[]{"Could not save it","Check your internet connection, then save again."};
        } catch(Exception) {return new[]{"Could not save it","Try again, or download it in your browser instead."};}
    }
    const string RefreshName=@"Local\WallpaperPickerRefresh";
    // Returns true when the full app was asked for while the message was showing.
    static bool Sync(Func<string[]> job,string[] first) {
        bool working=false,open=false; DateTime done=DateTime.MaxValue;
        var popup=new Popup(); var frame=new DispatcherFrame();
        Action start=()=>{
            working=true; popup.Say(first);
            var worker=new Thread(()=>{
                var result=job();
                popup.Dispatcher.BeginInvoke(new Action(()=>{popup.Say(result);working=false;done=DateTime.UtcNow;if(!popup.IsLoaded)frame.Continue=false;}));
            });
            worker.SetApartmentState(ApartmentState.STA); worker.Start();
        };
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(200)};
        timer.Tick+=delegate{
            if(working) return;
            if(signal!=null && signal.WaitOne(0)) {open=true;popup.Close();}
            else if(syncSignal!=null && syncSignal.WaitOne(0)) start();
            else if(!popup.IsMouseOver && DateTime.UtcNow-done>TimeSpan.FromSeconds(5)) popup.Close();
        };
        // Clicking the message away never interrupts a copy.
        popup.Closed+=delegate{timer.Stop();if(!working)frame.Continue=false;};
        start(); popup.Show(); timer.Start();
        Dispatcher.PushFrame(frame);
        return open || signal!=null && signal.WaitOne(0);
    }
}
