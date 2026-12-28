using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.IO.Compression;
using System.Web.Script.Serialization;
using System.Windows.Media.Imaging;

namespace HealthyDiary {
public class StickerPos {
    public double X = -1, Y = -1;
}
public class Entry {
    public string Title = "", Body = "", Modified = "";
    public int Mood = 1, Weather = 0;
    public List<string> Photos = new List<string>();
    public List<int> Stickers = new List<int>();
    public List<StickerPos> StickerLayout = new List<StickerPos>();
    [ScriptIgnore]
    public bool Empty { get { return string.IsNullOrWhiteSpace(Title+Body) && Photos.Count==0 && Stickers.Count==0 && Mood==1 && Weather==0; } }
    public Entry Copy(){
        var e=(Entry)MemberwiseClone();
        e.Photos=Photos.ToList();
        e.Stickers=Stickers.ToList();
        e.StickerLayout=(StickerLayout??new List<StickerPos>()).Select(p=>p==null?new StickerPos():new StickerPos{X=p.X,Y=p.Y}).ToList();
        return e;
    }
    static bool SameLayout(List<StickerPos> a, List<StickerPos> b, int count){
        int ac=a==null?0:a.Count, bc=b==null?0:b.Count;
        if(ac==0&&bc==0)return true;
        if(ac<count||bc<count)return ac==bc;
        for(int i=0;i<count;i++){
            var pa=a[i]??new StickerPos(); var pb=b[i]??new StickerPos();
            if(Math.Abs(pa.X-pb.X)>=1.0||Math.Abs(pa.Y-pb.Y)>=1.0)return false;
        }
        return true;
    }
    public bool Same(Entry b){return b!=null && Title==b.Title && Body==b.Body && Mood==b.Mood && Weather==b.Weather && Photos.SequenceEqual(b.Photos) && Stickers.SequenceEqual(b.Stickers) && SameLayout(StickerLayout,b.StickerLayout,Stickers.Count);}
    [ScriptIgnore]
    public string Heading { get { return string.IsNullOrWhiteSpace(Title) ? (string.IsNullOrWhiteSpace(Body) ? "无标题日记" : Body.Trim().Split('\r','\n')[0]) : Title; } }
}
public class Prefs {
    public int Interval=30;
    public bool Remind=true, Stay=false, FocusOnOpen=false;
    public int TextSize=18;
}
public class Check {
    public int Count;
    public string Reason="";
    public bool OK { get { return Reason==""; } }
    public const int Goal=100;
    static readonly int[] QwertyRow, QwertyCol;
    static Check() {
        QwertyRow = new int[128]; QwertyCol = new int[128];
        for (int i = 0; i < 128; i++) { QwertyRow[i] = -1; QwertyCol[i] = -1; }
        string[] rows = { "1234567890", "qwertyuiop", "asdfghjkl", "zxcvbnm" };
        for (int r = 0; r < rows.Length; r++)
            for (int c = 0; c < rows[r].Length; c++) {
                int ch = rows[r][c];
                QwertyRow[ch] = r; QwertyCol[ch] = c;
            }
    }
    static List<int> ExtractLetters(string raw, out int maxAsciiToken) {
        var list = new List<int>();
        maxAsciiToken = 0;
        if (string.IsNullOrEmpty(raw)) return list;
        string s;
        try { s = raw.Normalize(NormalizationForm.FormC).ToLowerInvariant(); }
        catch (ArgumentException) { s = raw.ToLowerInvariant(); }
        int curAscii = 0;
        for (int i = 0; i < s.Length; i++) {
            if (char.IsLetterOrDigit(s, i)) {
                int n = char.ConvertToUtf32(s, i);
                if (n >= 0xff01 && n <= 0xff5e) n -= 0xfee0;
                if (n == 0x3164 || n == 0x115f || n == 0x1160 || n == 0xffa0) {
                    curAscii = 0;
                } else {
                    list.Add(n);
                    if (n < 128 && ((n >= 'a' && n <= 'z') || (n >= '0' && n <= '9'))) {
                        curAscii++;
                        if (curAscii > maxAsciiToken) maxAsciiToken = curAscii;
                    } else curAscii = 0;
                }
            } else curAscii = 0;
            if (char.IsSurrogatePair(s, i)) i++;
        }
        return list;
    }
    static HashSet<long> FourGrams(List<int> seq) {
        var set = new HashSet<long>();
        for (int i = 3; i < seq.Count; i++) {
            long h = ((long)(seq[i - 3] & 0xFFFF) << 48)
                   | ((long)(seq[i - 2] & 0xFFFF) << 32)
                   | ((long)(seq[i - 1] & 0xFFFF) << 16)
                   | (uint)(seq[i] & 0xFFFF);
            set.Add(h);
        }
        return set;
    }
    public Check(string input) : this(input, null) { }
    public Check(string input, IEnumerable<string> previousBodies) {
        int maxAsciiToken;
        var letters = ExtractLetters(input ?? "", out maxAsciiToken);
        var freq = new Dictionary<int, int>();
        int digits = 0, asciiCount = 0, maxRun = 0, curRun = 0, longRunTotal = 0;
        for (int i = 0; i < letters.Count; i++) {
            int n = letters[i];
            int t; freq.TryGetValue(n, out t); freq[n] = t + 1;
            if (n >= '0' && n <= '9') digits++;
            if (n < 128) asciiCount++;
            if (i > 0 && letters[i - 1] == n) curRun++;
            else {
                if (curRun >= 4) longRunTotal += curRun;
                curRun = 1;
            }
            if (curRun > maxRun) maxRun = curRun;
        }
        if (curRun >= 4) longRunTotal += curRun;
        Count = letters.Count;
        if (Count < Goal) { Reason = "还差 " + (Goal - Count) + " 个字"; return; }
        if (maxRun >= 8 || longRunTotal > Count * 0.16) { Reason = "有连续重复字符在凑字数，换些话认真写写吧"; return; }
        if (freq.Count < 15 || freq.Values.Max() > Count * 0.28) { Reason = "相同的字太多了，换些话写写吧"; return; }
        if (digits > Count * 0.40) { Reason = "数字太多啦，请用文字认真记录今天吧"; return; }
        int asciiPairs = 0, mashPairs = 0;
        var parts = new HashSet<long>();
        int unique = 0, window = Math.Min(Count - 1, 64);
        for (int i = 1; i < Count; i++) {
            int a = letters[i - 1], b = letters[i];
            if (parts.Add(((long)a << 21) + b)) unique++;
            if (a < 128 && b < 128 && QwertyRow[a] >= 0 && QwertyRow[b] >= 0) {
                asciiPairs++;
                if (QwertyRow[a] == QwertyRow[b] && Math.Abs(QwertyCol[a] - QwertyCol[b]) <= 1) mashPairs++;
            }
        }
        if (maxAsciiToken >= 36 || (asciiCount >= 30 && asciiPairs >= 20 && mashPairs > asciiPairs * 0.48)) {
            Reason = "检测到无意义乱敲字符，请认真写写今天吧"; return;
        }
        if (unique < window * 0.50 || (Count < 2000 && unique < Count * 0.30)) {
            Reason = "有太多重复的句子，试着写点细节吧"; return;
        }
        for (int st = 0; st <= Count - 40; st += 5) {
            var wc = new HashSet<int>();
            var wb = new HashSet<long>();
            wc.Add(letters[st]);
            for (int j = st + 1; j < st + 40; j++) {
                wc.Add(letters[j]);
                wb.Add(((long)letters[j - 1] << 21) + letters[j]);
            }
            if (wc.Count < 10 || wb.Count < 16) {
                Reason = "部分段落重复划水太多，再写点真实细节吧"; return;
            }
        }
        // Even long paragraphs with padding or slight edits should be detected.
        for (int k = 1; k <= Math.Min(Count / 2, 512); k++) {
            int same = 0, need = (int)Math.Ceiling((Count - k) * 0.78);
            for (int i = k; i < Count; i++) {
                if (letters[i] == letters[i - k]) same++;
                if (same + Count - i - 1 < need) break;
            }
            if (same >= need) { Reason = "有大段内容在循环，换个角度写写吧"; return; }
        }
        if (previousBodies != null && Count >= 20) {
            int totalGrams = Count - 3;
            foreach (var prev in previousBodies) {
                if (string.IsNullOrWhiteSpace(prev)) continue;
                int dummy;
                var prevLetters = ExtractLetters(prev, out dummy);
                if (prevLetters.Count < 40) continue;
                var prevSet = FourGrams(prevLetters);
                int hit = 0;
                for (int i = 3; i < Count; i++) {
                    long h = ((long)(letters[i - 3] & 0xFFFF) << 48)
                           | ((long)(letters[i - 2] & 0xFFFF) << 32)
                           | ((long)(letters[i - 1] & 0xFFFF) << 16)
                           | (uint)(letters[i] & 0xFFFF);
                    if (prevSet.Contains(h)) hit++;
                }
                if (hit >= totalGrams * 0.60) {
                    Reason = "和以前的日记内容太相似啦，写写今天的新鲜事吧"; return;
                }
            }
        }
    }
}
public class Library {
    public string Root,Images;
    public Dictionary<DateTime,Entry> Saved=new Dictionary<DateTime,Entry>(),Drafts=new Dictionary<DateTime,Entry>();
    public Prefs Options;
    public int ReadErrors;
    public HashSet<string> Unreadable=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    static JavaScriptSerializer Json=new JavaScriptSerializer{MaxJsonLength=8000000};
    public static string Day(DateTime d){return d.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);}
    string FileFor(DateTime d,bool draft){return Path.Combine(Root,draft?"Drafts":"Entries",Day(d)+".json");}
    public Library(string root){
        Root=root; Images=Path.Combine(root,"Photos"); Directory.CreateDirectory(Images);
        foreach(bool draft in new[]{false,true}){
            var dir=Path.GetDirectoryName(FileFor(DateTime.Today,draft)); Directory.CreateDirectory(dir);
            foreach(string f in Directory.GetFiles(dir,"*.json")){
                DateTime day;
                if(!DateTime.TryParseExact(Path.GetFileNameWithoutExtension(f),"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out day))continue;
                try {
                    var e=Json.Deserialize<Entry>(File.ReadAllText(f));
                    if(e.StickerLayout==null)e.StickerLayout=new List<StickerPos>();
                    if(e.Title==null||e.Body==null||e.Modified==null||e.Stickers==null||e.Photos==null||e.Mood<0||e.Mood>=8||e.Weather<0||e.Weather>=6||e.Photos.Any(p=>!GoodPhotoName(p)))throw new InvalidDataException();
                    (draft?Drafts:Saved)[day]=e;
                }catch{ReadErrors++; Unreadable.Add(f);}
            }
        }
        foreach(var d in Drafts.Keys.ToList())if(Drafts[d].Same(Get(d,false)))Drafts.Remove(d);
        try{Options=Json.Deserialize<Prefs>(File.ReadAllText(Path.Combine(root,"Settings.json")));}catch{}
        if(Options==null)Options=new Prefs();
        if(!new[]{15,30,60,120}.Contains(Options.Interval))Options.Interval=30;
        if(!new[]{16,18,20,22}.Contains(Options.TextSize))Options.TextSize=18;
    }
    static bool GoodPhotoName(string n){
        Guid g; return n!=null && n==Path.GetFileName(n) && Guid.TryParseExact(Path.GetFileNameWithoutExtension(n),"N",out g) && ValidType(n);
    }
    public static bool ValidType(string n){return new[]{".jpg",".jpeg",".png",".bmp",".gif",".tif",".tiff"}.Contains(Path.GetExtension(n).ToLowerInvariant());}
    public Entry Get(DateTime day,bool draft=true){
        Entry e;
        if(draft&&Drafts.TryGetValue(day,out e))return e;
        return Saved.TryGetValue(day,out e)?e:null;
    }
    public Check Validate(DateTime d,string body){
        return new Check(body,Saved.Where(kv=>kv.Key!=d).Select(kv=>kv.Value.Body));
    }
    public IEnumerable<DateTime> Days {get{return Saved.Keys.Union(Drafts.Keys).OrderByDescending(d=>d);}}
    public bool Done(DateTime d){var e=Get(d,false);return e!=null && Validate(d,e.Body).OK;}
    public int Streak(DateTime today){
        int n=0; DateTime d=Done(today)?today:today.AddDays(-1);
        while(Done(d)&&d>DateTime.MinValue){n++;d=d.AddDays(-1);}return n;
    }
    void Write(string path,object obj){
        if(Unreadable.Contains(path))throw new IOException("这个日期有无法读取的文件，已保留原文件。请先备份数据。");
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllText(tmp,Json.Serialize(obj),new UTF8Encoding(false));
            if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    public void StorePrefs(){Write(Path.Combine(Root,"Settings.json"),Options);}
    public void Store(DateTime d,Entry e,bool draft){
        if(d>DateTime.Today)throw new IOException("还不能记录未来的日期。");
        if(!draft){var ck=Validate(d,e.Body); if(!ck.OK)throw new InvalidOperationException(ck.Reason);}
        var prev=(draft?Drafts:Saved);
        Entry old; prev.TryGetValue(d,out old);
        if(draft && (e.Same(Get(d,false)) || (e.Empty&&!Saved.ContainsKey(d)))){
            RemoveVersion(d,true);return;
        }
        e.Modified=DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        Write(FileFor(d,draft),e); prev[d]=e.Copy();
        if(!draft)RemoveVersion(d,true);
        Cleanup(old);
    }
    public void RemoveVersion(DateTime d,bool draft){
        var map=draft?Drafts:Saved;Entry e;map.TryGetValue(d,out e);
        string f=FileFor(d,draft); if(Unreadable.Contains(f))throw new IOException("已保护无法读取的记录。");
        if(File.Exists(f))File.Delete(f);
        map.Remove(d);Cleanup(e);
    }
    public void Cleanup(Entry e){
        if(e==null||ReadErrors!=0)return;
        foreach(var p in e.Photos){
            if(!Saved.Values.Concat(Drafts.Values).Any(v=>v.Photos.Contains(p)))try{File.Delete(PhotoPath(p));}catch{}
        }
    }
    public string PhotoPath(string p){if(!GoodPhotoName(p))throw new ArgumentException("照片文件名无效");return Path.Combine(Images,p);}
    public string Import(string file){
        if(!ValidType(file))throw new InvalidDataException("不支持此格式");
        if(new FileInfo(file).Length>60*1024*1024)throw new InvalidDataException("单张照片需在 60 MB 以内");
        Decode(file,140);
        string name=Guid.NewGuid().ToString("N")+Path.GetExtension(file).ToLowerInvariant();
        File.Copy(file,PhotoPath(name));return name;
    }
    public string Paste(BitmapSource pic){
        var n=Guid.NewGuid().ToString("N")+".png";
        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(pic));
        using(var f=File.Create(PhotoPath(n)))enc.Save(f);return n;
    }
    public static BitmapSource Decode(string path,int size){
        using(var stream=File.OpenRead(path)){
            var decoder=BitmapDecoder.Create(stream,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);
            var frame=decoder.Frames[0];
            int w=frame.PixelWidth,h=frame.PixelHeight;
            if((long)w*h>120000000||w<1||h<1)throw new InvalidDataException("图片尺寸过大或无效");
            Rotation rot=Rotation.Rotate0;
            try{var m=(BitmapMetadata)frame.Metadata; int orientation=Convert.ToInt32(m.GetQuery("/app1/ifd/{ushort=274}"));
                if(orientation==6)rot=Rotation.Rotate90; if(orientation==3)rot=Rotation.Rotate180;if(orientation==8)rot=Rotation.Rotate270;}catch{}
            stream.Position=0;
            var b=new BitmapImage();b.BeginInit();b.StreamSource=stream;b.CacheOption=BitmapCacheOption.OnLoad;
            b.Rotation=rot;if(w>h)b.DecodePixelWidth=Math.Min(w,size);else b.DecodePixelHeight=Math.Min(h,size);
            b.EndInit();b.Freeze();return b;
        }
    }
    public void Backup(string name){
        string full=Path.GetFullPath(name);
        if(full.StartsWith(Path.GetFullPath(Root).TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase))throw new IOException("请把备份保存在日记数据目录以外。");
        string temp=full+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            using(var zip=ZipFile.Open(temp,ZipArchiveMode.Create)){
                foreach(var dir in new[]{"Entries","Drafts","Photos"})
                    foreach(var f in Directory.GetFiles(Path.Combine(Root,dir)))
                        if(f.EndsWith(".json")||ValidType(f))zip.CreateEntryFromFile(f,dir+"/"+Path.GetFileName(f),CompressionLevel.Fastest);
                foreach(var d in Days){
                    var e=Get(d);
                    var txt=zip.CreateEntry("阅读版/"+Day(d)+(Drafts.ContainsKey(d)?" 草稿":"")+".txt");
                    using(var writer=new StreamWriter(txt.Open(),Encoding.UTF8)){
                        writer.WriteLine(Day(d)+"    "+Strings.Moods[e.Mood]+"    "+Strings.Weather[e.Weather]);
                        writer.WriteLine(e.Title+Environment.NewLine);writer.WriteLine(e.Body);
                        foreach(var p in e.Photos)writer.WriteLine("../Photos/"+p);
                    }
                }
            }
            if(File.Exists(full))File.Replace(temp,full,null);else File.Move(temp,full);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
}
static class Strings {
    public static string[] Moods={"元气满满","开开心心","安安静静","心动心动","呆呆放空","有点累了","有点难过","气鼓鼓"};
    public static string[] Hints={"今天的能量，分一点给明天吧！","嘴角忍不住翘起来啦 ♪","慢慢呼吸，听听自己的声音","怦怦，记住这份小心动","发会儿呆，也很好呀","辛苦啦，记得早点休息","先给自己一个大大的拥抱","把气写出来，让它慢慢飘走吧"};
    public static string[] Weather={"晴天","多云","阴天","下雨","下雪","有风"};
    public static string[] Days={"周一","周二","周三","周四","周五","周六","周日"};
}
}
