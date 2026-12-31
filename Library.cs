using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

class Photo {
    public string Path, Key, Title, Tone;
    public BitmapSource Preview;
}
class Library {
    public static string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    public static string Data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Wallpaper Picker");
    // library.txt is written by install.ps1 -Library. Without it, pictures go to Pictures\Wallpapers.
    public static string Folder() {
        try {
            string saved=File.ReadAllText(Path.Combine(Data,"library.txt")).Trim();
            if(Path.IsPathRooted(saved)) {
                saved=Path.GetFullPath(saved).TrimEnd('\\');
                if(Path.GetDirectoryName(saved)!=null) return saved;
            }
        } catch(Exception) {}
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),"Wallpapers");
    }
    public static string Root = Folder();
    // A missing parent means a cloud or removable drive is not connected yet, so never create the path blindly.
    public static bool Ready() {return Directory.Exists(Path.GetDirectoryName(Root));}
    public static string Downloads = (string)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders","{374DE290-123F-4565-9164-39C4925E467B}",null) ?? Path.Combine(Home,"Downloads");
    static Regex format = new Regex(@"\.(png|jpe?g|bmp)$",RegexOptions.IgnoreCase);
    static Regex name = new Regex(@"^wallhaven-([a-z0-9]{6})(?=[^a-z0-9]|$)",RegexOptions.IgnoreCase);
    static Regex url = new Regex(@"(?im)^(?:HostUrl|ReferrerUrl)=https?://(?:[a-z0-9-]+\.)*wallhaven\.cc/([^\r\n\0]*)");
    static Regex id = new Regex(@"(?:^w/|wallhaven-)([a-z0-9]{6})(?![a-z0-9])",RegexOptions.IgnoreCase);
    public static string Source(string file,string zone) {
        Match m=name.Match(Path.GetFileName(file));
        if(m.Success) return m.Groups[1].Value.ToLowerInvariant();
        var links=url.Matches(zone);
        foreach(Match link in links) {
            m=id.Match(link.Groups[1].Value);
            if(m.Success) return m.Groups[1].Value.ToLowerInvariant();
        }
        return links.Count>0 ? "" : null;
    }
    [System.Runtime.InteropServices.DllImport("kernel32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,SetLastError=true)]
    static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr security,uint mode,uint flags,IntPtr template);
    static string Zone(string file) {
        using(var h=CreateFile(file+":Zone.Identifier",0x80000000,7,IntPtr.Zero,3,0,IntPtr.Zero)) {
            if(h.IsInvalid) return "";
            using(var reader=new StreamReader(new FileStream(h,FileAccess.Read))) {
                char[] buf=new char[8192]; return new string(buf,0,reader.Read(buf,0,buf.Length));
            }
        }
    }
    public static string Describe(IEnumerable<string> tags) {
        var skip=new Regex(@"^(pixel art|animals|landscape|nature|outdoors|environment|wide screen|digital art|artwork|illustration|digital painting|pixelated|pixels|video games?|video game art|screen shot|ultrawide|game cg|ai art|ai-generated|wallpaper|4k|hd|simple background)$",RegexOptions.IgnoreCase);
        var words=tags.Select(t=>Regex.Replace(t,@"[^\p{L}\p{N} '()-]"," ").Trim()).Where(t=>t.Length>0 && t.Length<42 && !skip.IsMatch(t)).Distinct(StringComparer.OrdinalIgnoreCase).Take(3);
        return String.Join(" - ",words.Select(t=>Char.ToUpperInvariant(t[0])+t.Substring(1)));
    }
    public class Tag { public string category {get;set;} public string name {get;set;} }
    public class Detail { public string path {get;set;} public long file_size {get;set;} public Tag[] tags {get;set;} }
    public class Response { public Detail data {get;set;} }
    // Tests replace Fetch so they never touch the network.
    public static Func<string,string> Fetch=Download;
    public static DateTime Retry;
    static HashSet<string> untitled=new HashSet<string>();
    static string Download(string code) {
        var req=(HttpWebRequest)WebRequest.Create("https://wallhaven.cc/api/v1/w/"+code);
        req.Timeout=req.ReadWriteTimeout=5500;
        req.UserAgent="WallpaperPicker/1.0"; req.AllowAutoRedirect=false;
        using(var res=req.GetResponse())
        using(var reader=new StreamReader(res.GetResponseStream())) return reader.ReadToEnd();
    }
    // Any website can offer a wallpaperpicker: link, so only a six-character Wallhaven ID is ever taken from it.
    public static string Requested(string link) {
        Match m=Regex.Match(link??"",@"^wallpaperpicker:(?://)?save/([a-z0-9]{6})/?$",RegexOptions.IgnoreCase);
        return m.Success?m.Groups[1].Value.ToLowerInvariant():null;
    }
    public static bool Trusted(string address,string code) {
        return Regex.IsMatch(address??"",@"^https://w\.wallhaven\.cc/full/[a-z0-9]{2}/wallhaven-"+code+@"\.(png|jpe?g)$");
    }
    // Tests replace Get so they never touch the network.
    public static Action<string,string> Get=(address,file)=>{
        var req=(HttpWebRequest)WebRequest.Create(address);
        req.Timeout=15000; req.ReadWriteTimeout=30000; req.UserAgent="WallpaperPicker/1.0"; req.AllowAutoRedirect=false;
        using(var res=(HttpWebResponse)req.GetResponse())
        using(var from=res.GetResponseStream())
        using(var to=File.Create(file)) {
            if(res.StatusCode!=HttpStatusCode.OK) throw new IOException("Unexpected reply");
            byte[] part=new byte[81920]; long total=0; int n;
            while((n=from.Read(part,0,part.Length))>0) {
                if((total+=n)>200000000) throw new IOException("Too large");
                to.Write(part,0,n);
            }
        }
    };
    // Returns the picture's title, and whether it is new.
    public string Import(string code,string current,out bool added) {
        var info=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Response>(Fetch(code)).data;
        if(!Trusted(info.path,code)) throw new IOException("Unexpected address");
        // A cropped or resized copy of the same wallpaper counts too.
        string found=Directory.GetFiles(Root).FirstOrDefault(f=>format.IsMatch(f) && f.Contains("[wh-"+code+"]")); added=false;
        if(found==null) {
            string incoming=Path.Combine(Data,"incoming"),folder=Path.Combine(incoming,Guid.NewGuid().ToString());
            // A shutdown mid-download can strand one of these. Anything recent may still be in use.
            if(Directory.Exists(incoming)) foreach(string left in Directory.GetDirectories(incoming))
                try {if(DateTime.UtcNow-Directory.GetCreationTimeUtc(left)>TimeSpan.FromDays(1)) Directory.Delete(left,true);} catch(IOException) {} catch(UnauthorizedAccessException) {}
            Directory.CreateDirectory(folder);
            try {
                string file=Path.Combine(folder,Path.GetFileName(info.path));
                Get(info.path,file);
                if(new FileInfo(file).Length!=info.file_size) throw new IOException("Incomplete download");
                string key; using(var stream=File.OpenRead(file)) key=Hash(stream);
                var before=new HashSet<string>(Directory.GetFiles(Root),StringComparer.OrdinalIgnoreCase);
                // Matched by content, so a copy that was renamed or added by hand still counts.
                var saved=Scan(new[]{file},current).FirstOrDefault(p=>p.Key==key);
                if(saved!=null) {found=saved.Path; added=!before.Contains(found);}
            } finally {try {Directory.Delete(folder,true);} catch(IOException) {} catch(UnauthorizedAccessException) {}}
            if(found==null) throw new IOException("Not saved");
        }
        return Title(found);
    }
    static string Lookup(string code) {
        string cache=Path.Combine(Data,code+".subject");
        if(File.Exists(cache)) return File.ReadAllText(cache);
        if(DateTime.UtcNow<Retry || untitled.Contains(code)) return "";
        try {
            var info=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Response>(Fetch(code));
            string title=Describe(info.data.tags.Where(t=>t.category!="Artists").OrderBy(t=>t.category=="Animals"?0:1).Select(t=>t.name));
            if(title!="") File.WriteAllText(cache,title); else untitled.Add(code);
            return title;
        } catch(Exception ex) {
            var web=ex as WebException;
            var r=web==null?null:web.Response as HttpWebResponse;
            int status=r==null?0:(int)r.StatusCode;
            if(r!=null) r.Dispose();
            // Private or deleted picture: skip only this one. Anything else: the site is unwell, pause.
            if(status==401||status==403||status==404) untitled.Add(code);
            else Retry=DateTime.UtcNow.AddMinutes(5);
            return "";
        }
    }
    static Regex generic=new Regex(@"^(?:Light|Dark) wallpaper \[wh-([a-z0-9]{6})\](?: \(\d+\))?$");
    static string Free(string title,string extension) {
        string target=Path.Combine(Root,title+extension);
        for(int n=2;File.Exists(target);n++) target=Path.Combine(Root,title+" ("+n+")"+extension);
        return target;
    }
    // Gives pictures imported while Wallhaven was unreachable their real name.
    public static bool Rename(Func<string> current) {
        bool any=false;
        foreach(string file in Directory.GetFiles(Root)) {
            Match m=generic.Match(Path.GetFileNameWithoutExtension(file));
            if(!m.Success) continue;
            string code=m.Groups[1].Value, title=Lookup(code);
            // Windows remembers the active wallpaper by path, so leave that file alone.
            if(title=="" || String.Equals(file,current(),StringComparison.OrdinalIgnoreCase)) continue;
            try {File.Move(file,Free(title+" [wh-"+code+"]",Path.GetExtension(file)));any=true;}
            catch(IOException) {} catch(UnauthorizedAccessException) {}
        }
        return any;
    }
    // Says why a typed name cannot be used, or returns null when it can.
    public static string BadName(string title) {
        if(title=="") return "Type a name first.";
        if(title.IndexOfAny(Path.GetInvalidFileNameChars())>=0) return "A name can't use \\ / : * ? \" < > |";
        if(title.Length>145) return "That name is too long.";
        if(Regex.IsMatch(title,@"^(con|prn|aux|nul|com\d|lpt\d)\s*(\.|$)",RegexOptions.IgnoreCase)) return "Windows keeps that name for itself. Try another.";
        return null;
    }
    // Windows drops spaces and dots at the end of a name. The ID part is ours to add.
    public static string CleanName(string typed) {return Regex.Replace(typed,@"\s*\[wh-[^\]]*\]","").Trim().TrimEnd('.',' ');}
    // Keeps the Wallhaven ID in the file name, so the browser button still knows this picture is saved.
    public static string Retitle(string file,string title) {
        string target=Path.Combine(Path.GetDirectoryName(file),title+Regex.Match(Path.GetFileName(file),@" \[wh-[^\]]+\]").Value+Path.GetExtension(file));
        if(!String.Equals(target,file,StringComparison.OrdinalIgnoreCase)) target=Free(Path.GetFileNameWithoutExtension(target),Path.GetExtension(file));
        File.Move(file,target);
        return target;
    }
    // Adds a new version of a picture beside the original, which is never touched.
    public static Photo SaveCopy(Photo from,string what,Action<string> write) {
        return Alone(()=>{
            string tag=Regex.Match(Path.GetFileName(from.Path),@" \[wh-[^\]]+\]").Value,title=Title(from.Path)+" ("+what+")"+tag;
            string staging=Path.Combine(Root,Guid.NewGuid()+".partial"),key;
            try {
                write(staging);
                using(var made=File.OpenRead(staging)) key=Hash(made);
                string target=Free(title,".png"); File.Move(staging,target);
                // A Light or Dark choice made by hand carries over.
                if(Read(from.Key)!="") Save(key,Read(from.Key));
                return new Photo{Key=key,Path=target,Title=Title(target),Tone=from.Tone,Preview=from.Preview};
            } finally {if(File.Exists(staging)) File.Delete(staging);}
        });
    }
    public static string Hash(Stream stream) {
        using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
    }
    public static string Tone(BitmapSource image) {
        var bmp=new FormatConvertedBitmap(image,PixelFormats.Bgr32,null,0);
        byte[] pixels=new byte[bmp.PixelWidth*bmp.PixelHeight*4];
        bmp.CopyPixels(pixels,bmp.PixelWidth*4,0);
        double sum=0;
        for(int i=0;i<pixels.Length;i+=4) sum+=.2126*pixels[i+2]+.7152*pixels[i+1]+.0722*pixels[i];
        return sum>=112*(pixels.Length/4) ? "Light" : "Dark";
    }
    static BitmapSource Preview(Stream stream) {
        stream.Position=0;
        var bmp=new BitmapImage();
        bmp.BeginInit(); bmp.CacheOption=BitmapCacheOption.OnLoad;
        bmp.DecodePixelWidth=512; bmp.StreamSource=stream; bmp.EndInit(); bmp.Freeze();
        return bmp;
    }
    public static string Setting(string key) {return Path.Combine(Data,key+".txt");}
    public static string Read(string key) {return File.Exists(Setting(key)) ? File.ReadAllText(Setting(key)) : "";}
    public static void Save(string key,string value) {File.WriteAllText(Setting(key),value);}
    Dictionary<string,Photo> known=new Dictionary<string,Photo>();
    Dictionary<string,string> seen=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
    public int Errors, Fallback, Opened, Added;
    bool loaded;
    static string Index {get{return Path.Combine(Data,"index.txt");}}
    static string Thumb(string key) {return Path.Combine(Data,"thumbs",key+".jpg");}
    Dictionary<string,string> tones=new Dictionary<string,string>();
    // The index and thumbnails let a launch skip rereading every full picture, which is slow on a cloud drive.
    void LoadIndex() {
        loaded=true;
        try {
            if(!File.Exists(Index)) return;
            foreach(string line in File.ReadAllLines(Index)) {
                var part=line.Split('\t');
                if(part.Length!=3 || part[0].Length!=64 || (part[1]!="Light" && part[1]!="Dark")) continue;
                seen[part[2]]=part[0]; tones[part[0]]=part[1];
            }
        } catch(IOException) {}
    }
    void SaveIndex(IEnumerable<string> stamps) {
        try {
            File.WriteAllLines(Index,stamps.Where(s=>seen.ContainsKey(s) && seen[s]!="" && tones.ContainsKey(seen[s])).Select(s=>seen[s]+"\t"+tones[seen[s]]+"\t"+s));
        } catch(IOException) {} catch(UnauthorizedAccessException) {}
    }
    static void SaveThumb(string key,BitmapSource image) {
        try {
            Directory.CreateDirectory(Path.Combine(Data,"thumbs"));
            var jpg=new JpegBitmapEncoder{QualityLevel=90}; jpg.Frames.Add(BitmapFrame.Create(image));
            using(var f=File.Create(Thumb(key))) jpg.Save(f);
        } catch(IOException) {} catch(UnauthorizedAccessException) {}
    }
    Photo Restore(string key,string file) {
        try {
            string tone;
            if(!tones.TryGetValue(key,out tone) || !File.Exists(Thumb(key))) return null;
            using(var f=File.OpenRead(Thumb(key))) return new Photo{Key=key,Path=file,Title=Title(file),Preview=Preview(f),Tone=tone};
        } catch(Exception) {return null;}
    }
    public static string Title(string file) {return Regex.Replace(Path.GetFileNameWithoutExtension(file),@" \[wh-[^\]]+\]","");}
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential,CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
    struct FileOperation {public IntPtr Window; public uint Action; public string From, To; public ushort Flags; public bool Aborted; public IntPtr Names; public string Title;}
    [System.Runtime.InteropServices.DllImport("shell32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int SHFileOperation(ref FileOperation operation);
    // Tests replace Recycle so they never fill the real Recycle Bin.
    public static Action<string> Recycle=file=>{
        // Network and removable drives have no Recycle Bin, so originals there stay put.
        string drive=Path.GetPathRoot(file);
        if(drive.StartsWith(@"\\") || new DriveInfo(drive).DriveType!=DriveType.Fixed) return;
        Discard(file,IntPtr.Zero);
    };
    // Deletes through Windows, so it can be undone where there is a Recycle Bin. True when the person said no to a permanent delete.
    public static Func<string,IntPtr,bool> Discard=(file,window)=>{
        // 3 = delete. Flags: undo through the Recycle Bin, silent, no error window, ask before a permanent delete.
        // Adding "no confirmation" (0x10) would also silence that last question.
        var op=new FileOperation{Window=window,Action=3,From=file+"\0",Flags=0x40|0x4|0x400|0x4000};
        SHFileOperation(ref op); return op.Aborted;
    };
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    struct FileIdentity {public uint Attributes; public long Created, Accessed, Written; public uint Volume, SizeHigh, SizeLow, Links, IndexHigh, IndexLow;}
    [System.Runtime.InteropServices.DllImport("kernel32.dll",SetLastError=true)]
    static extern bool GetFileInformationByHandle(Microsoft.Win32.SafeHandles.SafeFileHandle file,out FileIdentity identity);
    // Two paths can lead to one file, for example through a junction. Unknown counts as the same, to be safe.
    static bool MaybeSame(FileStream a,FileStream b) {
        FileIdentity x,y;
        if(!GetFileInformationByHandle(a.SafeFileHandle,out x) || !GetFileInformationByHandle(b.SafeFileHandle,out y)) return true;
        return x.Volume==y.Volume && x.IndexHigh==y.IndexHigh && x.IndexLow==y.IndexLow;
    }
    // Clears a Wallhaven download only after rereading both files and finding the library copy identical.
    public int Tidy(string current) {
        int moved=0;
        if(!Directory.Exists(Downloads) || String.Equals(Root,Downloads,StringComparison.OrdinalIgnoreCase)) return 0;
        foreach(string file in Directory.GetFiles(Downloads).Where(f=>format.IsMatch(f))) {
            try {
                var fi=new FileInfo(file);
                string key; Photo copy;
                if(!seen.TryGetValue(file+"|"+fi.Length+"|"+fi.LastWriteTimeUtc.Ticks,out key) || key=="" || !known.TryGetValue(key,out copy)) continue;
                // Pictures from elsewhere can be in the library through Add images. Those downloads stay.
                if(Source(file,name.IsMatch(fi.Name)?"":Zone(file))==null || String.Equals(file,current,StringComparison.OrdinalIgnoreCase)) continue;
                if(!copy.Path.StartsWith(Root+"\\",StringComparison.OrdinalIgnoreCase)) continue;
                using(var a=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read))
                using(var b=File.OpenRead(copy.Path)) if(MaybeSame(a,b) || Hash(a)!=key || Hash(b)!=key) continue;
                Recycle(file);
                if(!File.Exists(file)) moved++;
            } catch(IOException) {} catch(UnauthorizedAccessException) {}
        }
        return moved;
    }
    public string CurrentKey;
    // A save from the browser and the open app can overlap. One at a time keeps them from touching each other's copies.
    static System.Threading.Mutex turn=new System.Threading.Mutex(false,@"Local\WallpaperPickerLibrary");
    static T Alone<T>(Func<T> work) {
        try {turn.WaitOne();} catch(System.Threading.AbandonedMutexException) {}
        try {return work();} finally {turn.ReleaseMutex();}
    }
    public List<Photo> Scan(string[] extra,string current) {return Alone(()=>ScanNow(extra,current));}
    List<Photo> ScanNow(string[] extra,string current) {
        Errors=Fallback=Opened=Added=0;
        if(!loaded) LoadIndex();
        var used=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // Closing the app mid-copy can strand one of our own temporary files.
        try {
            Guid ours;
            foreach(string left in Directory.GetFiles(Root,"*.partial")) if(Guid.TryParse(Path.GetFileNameWithoutExtension(left),out ours)) File.Delete(left);
        } catch(IOException) {} catch(UnauthorizedAccessException) {}
        var result=new List<Photo>();
        var hashes=new HashSet<string>();
        if(!String.IsNullOrEmpty(current) && File.Exists(current) && !current.StartsWith(Root,StringComparison.OrdinalIgnoreCase)) {
            try {using(var f=File.OpenRead(current)) CurrentKey=Hash(f);} catch(IOException) {}
        }
        var dirs=new[]{Root,Downloads}.Distinct(StringComparer.OrdinalIgnoreCase);
        foreach(string dir in dirs.Concat(new[]{""})) {
            string[] files;
            try {files=dir==""?extra:Directory.Exists(dir)?Directory.GetFiles(dir):new string[0];}
            catch(Exception){Errors++;continue;}
            foreach(string file in files.Where(f=>format.IsMatch(f))) {
                try {
                    var fi=new FileInfo(file);
                    string stamp=file+"|"+fi.Length+"|"+fi.LastWriteTimeUtc.Ticks;
                    used.Add(stamp);
                    string key;
                    bool local=dir==Root;
                    bool cached=seen.TryGetValue(stamp,out key);
                    if(cached && key=="") {if(dir==Downloads)continue;cached=false;}
                    if(cached && hashes.Contains(key)) {
                        if(dir==Downloads && Read("import-"+key)!="done")Save("import-"+key,"done");
                        if(String.Equals(file,current,StringComparison.OrdinalIgnoreCase)) CurrentKey=key;
                        continue;
                    }
                    if(cached && dir==Downloads && Read("import-"+key)=="done") continue;
                    if(cached && local && !known.ContainsKey(key)) {var restored=Restore(key,file);if(restored!=null)known[key]=restored;}
                    string code=local?null:Source(file,name.IsMatch(fi.Name)?"":Zone(file));
                    if(dir==Downloads && code==null){seen[stamp]="";continue;}
                    Photo p;
                    if(!cached || !known.TryGetValue(key,out p) || !File.Exists(p.Path)) {
                        using(var stream=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read)) {
                            Opened++;
                            key=Hash(stream); seen[stamp]=key;
                            if(String.Equals(file,current,StringComparison.OrdinalIgnoreCase)) CurrentKey=key;
                            if(hashes.Contains(key)){if(dir==Downloads)Save("import-"+key,"done");continue;}
                            if(dir==Downloads && Read("import-"+key)=="done"){seen[stamp]="";continue;}
                            var image=Preview(stream);
                            string tone=Tone(image);
                            tones[key]=tone; SaveThumb(key,image);
                            string target=file;
                            if(!local) {
                                string title=Path.GetFileNameWithoutExtension(file);
                                if(code!=null) {
                                    string desc=code==""?"":Lookup(code);
                                    if(desc==""){desc=tone+" wallpaper";}
                                    title=desc+" [wh-"+(code==""?key.Substring(0,8):code)+"]";
                                }
                                if(title.Length>145) title=title.Substring(0,145);
                                target=Free(title,fi.Extension);
                                string staging=Path.Combine(Root,Guid.NewGuid()+".partial");
                                try {
                                    using(var output=new FileStream(staging,FileMode.CreateNew,FileAccess.Write)) {
                                        stream.Position=0; stream.CopyTo(output);
                                    }
                                    File.Move(staging,target);
                                } finally {if(File.Exists(staging))File.Delete(staging);}
                                if(dir==Downloads){Save("import-"+key,"done");Added++;}
                                var dest=new FileInfo(target);
                                string copied=target+"|"+dest.Length+"|"+dest.LastWriteTimeUtc.Ticks;
                                seen[copied]=key; used.Add(copied);
                            }
                            p=new Photo{Key=key,Path=target,Title=Title(target),Preview=image,Tone=tone};
                            known[key]=p;
                        }
                    }
                    if(String.Equals(file,current,StringComparison.OrdinalIgnoreCase)) CurrentKey=key;
                    if(hashes.Add(key)) {result.Add(p);if(p.Title=="Light wallpaper"||p.Title=="Dark wallpaper")Fallback++;}
                } catch(Exception ex){Errors++; System.Diagnostics.Trace.WriteLine(ex.Message);}
            }
        }
        foreach(var removed in known.Keys.Except(hashes).ToArray()) known.Remove(removed);
        SaveIndex(used);
        return result.OrderByDescending(p=>File.GetCreationTimeUtc(p.Path)).ToList();
    }
}
