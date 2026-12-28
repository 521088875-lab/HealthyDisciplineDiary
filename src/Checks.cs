#if QA
using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls.Primitives;
using static HealthyDiary.Art;
using System.Windows.Threading;

namespace HealthyDiary{
public partial class Main {
    static void Assert(bool ok,string msg){if(!ok)throw new Exception("Failed: "+msg);Console.WriteLine("PASS "+msg);}
    static void Click(Button b){b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));}
    static System.Collections.Generic.IEnumerable<T> FindElements<T>(DependencyObject root) where T:DependencyObject {
        if(root is T)yield return (T)root;
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
            foreach(var child in FindElements<T>(VisualTreeHelper.GetChild(root,i)))yield return child;
    }
    void TestOptions(string test,bool hasEntry,bool hasUpdate=false){
        string before=body.Text;
        for(int i=0;i<3;i++){
            Click(optionsButton);
            if(i==0)Shot("menu-"+test);
            shell.UpdateLayout();
            var labels=FindElements<TextBlock>(modal).Select(t=>t.Text).ToArray();
            if(!Showing||!labels.Contains("日记选项")||labels.Contains("删除这一天的记录")!=hasEntry||labels.Contains("恢复上次保存的版本")!=hasUpdate)
                throw new Exception("Unexpected menu for "+test+": "+string.Join(", ",labels));
            Click(FindElements<Button>(modal).First(b=>Equals(b.ToolTip,"关闭")));
            if(Showing||!layout.IsEnabled||body.Text!=before)throw new Exception("Menu failed to return to editor");
        }
        Assert(true,"three-dot button and dialog close x3: "+test);
    }
    static byte[] Png(FrameworkElement c,int w,int h){
        c.Measure(new Size(w,h));c.Arrange(new Rect(0,0,w,h));c.UpdateLayout();
        var r=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        r.Render(c);
        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(r));
        var m=new MemoryStream();enc.Save(m);return m.ToArray();
    }
    void Shot(string name,int w=1236,int h=850){
        Png(shell,w,h);
        Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);
        File.WriteAllBytes(Path.Combine(baseTest,name+".png"),Png(shell,w,h));
    }
    static void MakeIcon(){
        var sizes=new int[]{16,24,32,48,64,128,256};int offset=6+16*sizes.Length;
        using(var mem=new MemoryStream())using(var f=new BinaryWriter(mem)){
            f.Write((short)0);f.Write((short)1);f.Write((short)sizes.Length);
            var pics=sizes.Select(sz=>Png(Img(Face(8),sz,sz),sz,sz)).ToList();
            foreach(int s in sizes){
                byte[] block=pics[Array.IndexOf(sizes,s)];
                f.Write((byte)s);f.Write((byte)s);f.Write((short)0);f.Write((short)1);f.Write((short)32);f.Write(block.Length);f.Write(offset);offset+=block.Length;
            }
            foreach(var p in pics)f.Write(p);
            File.WriteAllBytes(Path.Combine(baseTest,"Diary.ico"),mem.ToArray());
        }
    }
    static string baseTest;
    const string sample="傍晚下班的时候，街口那家面包店刚好烤好了一盘黄油小面包。我挑了一个还热着的，沿着河边的小路慢慢走回家。路灯一盏一盏亮起来，桥上有个戴黄色帽子的小朋友，踮着脚给爸爸指天边最后一点粉色的云。今天没有发生什么大事，可是想到那个画面，心里就觉得很暖。\r\n明天如果天气好，想把相机带上，再去走一遍这段路。";
    const string sampleYesterday="早上推开窗的时候下了一场很轻的春雨，阳台上那盆薄荷冒出了好几片嫩绿的新叶。中午在厨房煮了一碗番茄鸡蛋面，听着窗外淅淅沥沥的雨声把书桌收拾干净，找出了去年夹在笔记本里的车票与明信片。下午泡了一杯热红茶慢慢读完了剩下的两章小说，整个人都踏实而安静。";
    public static int Test(string[] args){
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        baseTest=AppDomain.CurrentDomain.BaseDirectory;
        string root=Path.Combine(baseTest,"Sample-"+Guid.NewGuid().ToString("N").Substring(0,6));
        MakeIcon();
        File.WriteAllText(Path.Combine(Directory.CreateDirectory(root).FullName,"Settings.json"),"{\"Interval\":15,\"Remind\":true,\"TextSize\":18,\"obsoleteSetting\":true}");
        var normal=new string(sample.Where(char.IsLetterOrDigit).ToArray());
        Assert(!new Check(normal.Substring(0,99)+"，\r\n ! ⭐").OK,"99 letters");
        Assert(new Check(normal.Substring(0,100)).OK,"100 letters exactly");
        Assert(new Check(sample).OK,"full text");
        Assert(!new Check(new string('熊',120)).OK,"single char");
        Assert(!new Check(string.Concat(Enumerable.Repeat("一二三四五六七八九十",11))).OK,"repeated sequence");
        Assert(!new Check(normal+normal).OK,"long duplicated paragraph");
        Assert(!new Check(normal.Substring(0,60)+new string('啊',45)).OK,"half real plus single-key hold padding");
        Assert(!new Check(normal.Substring(0,62)+string.Concat(Enumerable.Repeat("今天开心",11))).OK,"half real plus short phrase loop");
        Assert(!new Check("asdfghjklqwertyuiopzxcvbnm asdfjkl qweruiop zxcvmnb lkjhgfds poiuy trewq mnbvcxz asdfgh jklqwer tyuiop zxcvbnm").OK,"keyboard mashing rejected");
        Assert(!new Check("今天记录一下编号"+string.Concat(Enumerable.Range(10000,18).Select(x=>x.ToString()))+"顺便写几个汉字凑满一百个字符看看能不能过").OK,"excessive digits rejected");
        Assert(new Check("Today I walked past the quiet river after finishing my afternoon work, bought a warm loaf of bread from the corner bakery, and watched the soft orange clouds fade behind the old stone bridge.").OK,"genuine English diary accepted");
        Assert(new Check("😀❤️！\n ...\u200b").Count==0,"emoji whitespace");
        var win=new Main(root);win.Shot("editor");win.Shot("compact",1040,726);
        Assert(win.db.Options.Interval==15&&!win.db.Options.FocusOnOpen,"previous preferences still load");
        Assert(Guard.ShouldShutdown(root,false,false),"guard triggers shutdown when today is incomplete");
        Assert(!Guard.ShouldShutdown(root,true,false),"guard skips shutdown when legitimately unlocked");
        Assert(!Guard.ShouldShutdown(root,false,true),"guard skips shutdown when OS is already shutting down");
        win.TestOptions("empty",false);
        win.body.Text="第一行正在编辑";
        win.TestOptions("typing",true);
        Assert(new Library(root).Drafts[DateTime.Today].Body==win.body.Text,"draft persisted when opening menu");
        win.body.Text="";win.Flush(true);
        win.Shot("tall",1430,944);
        win.month=new DateTime(2026,3,1);win.DrawCalendar();win.Shot("six",1040,726);win.OpenDay(DateTime.Today);
        win.PickSticker();win.Shot("stickers");win.Dismiss();
        win.PickWeather();win.Shot("weather");win.Dismiss();
        win.Close();
        var exitLabels=FindElements<TextBlock>(win.modal).Select(t=>t.Text).ToArray();
        Assert(win.Showing&&!exitLabels.Contains("仍然退出程序")&&!exitLabels.Any(x=>x.Contains("最小化到托盘")),"strict lock blocks close and removes bypass buttons");
        win.Shot("exit");win.Dismiss();
        win.body.Text=new string('猫',103);Click(win.saveBtn);
        DateTime today=DateTime.Today;Assert(!win.db.Done(today),"reject false completion");
        Assert(Guard.ShouldShutdown(root,false,false),"slacking draft still triggers shutdown if force-killed");
        Assert(new Library(root).Drafts[today].Body.Length==103,"draft reopened after simulated force close");
        win.titleBox.Text="藏在暮色里的小事";win.body.Text=sample;Click(win.faces[3]);
        string file=Path.Combine(baseTest,"test.png");
        File.WriteAllBytes(file,Png(Img(Sticker(4),390,260),390,260));
        win.ImportImages(new[]{file});
        win.entry.Stickers.Add(8);
        win.entry.StickerLayout.Add(new StickerPos{X=230,Y=8});
        win.MediaChanged();
        Click(win.saveBtn);win.toast.Visibility=Visibility.Collapsed;win.Shot("filled");
        Assert(win.ActiveWrapView!=null&&win.ActiveWrapView.Segments.Count>=4,"wrapped text segments built around in-text sticker");
        var obsBox=new Rect(230-6,8+5,StickerW+12,StickerH-10);
        string reconstructed="";
        foreach(var seg in win.ActiveWrapView.Segments){
            if(seg.Length>0){
                reconstructed+=win.body.Text.Substring(seg.StartIndex,seg.Length);
                var segBox=new Rect(seg.X,seg.Row*PaperLineH+6,seg.UsedWidth,PaperLineH-12);
                Assert(!segBox.IntersectsWith(obsBox),"text segment avoids sticker occlusion at row "+seg.Row);
            }
            if(seg.EndsWithNewline)reconstructed+="\r\n";
        }
        Assert(reconstructed.Replace("\r\n","\n")==sample.Replace("\r\n","\n"),"all diary characters preserved across obstacle wrap");
        // Verify dragging sticker to a new position dynamically reflows text and persists coordinates
        win.entry.StickerLayout[0].X=36;win.entry.StickerLayout[0].Y=42;
        win.RefreshStickerMode(false);win.Changed();win.Save();
        win.Shot("filled-dragged");
        var obsBox2=new Rect(36-6,42+5,StickerW+12,StickerH-10);
        foreach(var seg in win.ActiveWrapView.Segments){
            if(seg.Length>0){
                var segBox=new Rect(seg.X,seg.Row*PaperLineH+6,seg.UsedWidth,PaperLineH-12);
                Assert(!segBox.IntersectsWith(obsBox2),"dragged sticker position also avoided by text at row "+seg.Row);
            }
        }
        Assert(win.IsTodayDone()&&!Guard.ShouldShutdown(root,false,false),"guard disarmed on disk once today passes 100-word check");
        win.TestOptions("saved",true);
        var reload=new Library(root);
        Assert(reload.Done(today)&&!reload.Drafts.ContainsKey(today)&&reload.Get(today).Mood==3,"official entry with mood");
        Assert(reload.Get(today).Stickers.Single()==8&&Math.Abs(reload.Get(today).StickerLayout.Single().X-36)<1&&Math.Abs(reload.Get(today).StickerLayout.Single().Y-42)<1&&File.Exists(reload.PhotoPath(reload.Get(today).Photos.Single())),"photo and dragged sticker position persisted");
        var secondBoot=new Main(root);
        Assert(secondBoot.IsTodayDone(),"second boot on same day recognizes today completion");
        secondBoot.Close();
        Assert(!secondBoot.IsVisible,"second boot on same day closes normally without re-writing");
        win.body.Text="尚未写完";win.TestOptions("revised",true,true);win.Flush(true);
        Assert(win.db.Drafts[today].Body=="尚未写完","edited draft saved");
        reload=new Library(root);
        Assert(reload.Done(today)&&reload.Drafts.ContainsKey(today)&&reload.Get(today,false).Body==sample,"draft separated from committed entry");
        win.db.RemoveVersion(today,true);win.OpenDay(today);
        win.OpenDay(today.AddDays(-1));win.body.Text=sampleYesterday;win.Save();win.OpenDay(today);
        Assert(win.db.Streak(today)==2,"streak");
        Assert(!win.db.Validate(today.AddDays(-2),sampleYesterday).OK,"copying previous day diary rejected");
        win.today=today.AddDays(-1);win.onDay=win.today;win.entry=new Entry();win.Tick();
        Assert(win.onDay==today&&win.entry.Title=="藏在暮色里的小事","midnight check");
        win.toast.Visibility=Visibility.Collapsed;
        win.Go("日记本");win.Shot("list");win.Go("相册");win.Shot("album");
        win.View(win.db.Get(today).Photos.Select(n=>new Pic{Name=n,Day=today}).ToList(),0);
        win.Shot("preview");win.Dismiss();win.Go("小窝");win.Shot("settings",1040,726);
        bool value=false;
        var toggle=win.Switch(value,v=>{value=v;win.db.Options.Remind=!v;win.db.StorePrefs();});
        Click(toggle);Assert(value&&!new Library(root).Options.Remind,"settings switch off");
        Click(toggle);Assert(!value&&new Library(root).Options.Remind,"settings switch back on");
        win.Go("写日记");win.focus=true;win.Build();win.Shot("focus");
        win.TestOptions("focus",true);
        win.db.Backup(root+".zip");
        using(var zip=ZipFile.OpenRead(root+".zip"))Assert(zip.Entries.Count==5,"backup all versions and media");
        string photo=win.db.PhotoPath(win.db.Get(today).Photos[0]);
        win.db.RemoveVersion(today,false);
        Assert(!File.Exists(photo)&&File.Exists(file)&&!new Library(root).Done(today),"delete local copy only");
        string escRoot=Path.Combine(baseTest,"Sample-esc-"+Guid.NewGuid().ToString("N").Substring(0,6));
        var escWin=new Main(escRoot);
        escWin.body.Text="临时有急事还没写够字";
        foreach(string wrong in new[]{"强制关","强制关闭 "," 强制关闭","强制关闭。","强制关闭1","ES","ESC "," ESC","ESC1","esc "}){
            escWin.titleBox.Text=wrong;
            Click(escWin.saveBtn);
            Assert(!escWin.exiting,"near-miss title rejected: ["+wrong+"]");
        }
        escWin.titleBox.Text="强制关闭";
        Click(escWin.saveBtn);
        Assert(escWin.exiting,"exact emergency title closes immediately on save");
        var escReload=new Library(escRoot);
        Assert(!escReload.Done(today)&&escReload.Drafts.ContainsKey(today)&&escReload.Drafts[today].Title==""&&escReload.Drafts[today].Body=="临时有急事还没写够字","emergency close preserves body draft without persisting trigger title");
        var escAsciiWin=new Main(Path.Combine(baseTest,"Sample-esca-"+Guid.NewGuid().ToString("N").Substring(0,6)));
        escAsciiWin.body.Text="英文输入法应急测试";
        escAsciiWin.titleBox.Text="eSc";
        Click(escAsciiWin.saveBtn);
        Assert(escAsciiWin.exiting,"case-insensitive ESC title closes immediately on save");
        // Verify hidden runtime copy auto-start registration and exact "强制卸载" complete cleanup
        string unRoot=Path.Combine(baseTest,"Sample-un-"+Guid.NewGuid().ToString("N").Substring(0,6));
        string selfExe=System.Reflection.Assembly.GetExecutingAssembly().Location;
        string copiedRuntime=EnsureAutoStart(selfExe,unRoot,"HealthyDisciplineDiary_TestRun");
        Assert(!string.IsNullOrEmpty(copiedRuntime)&&File.Exists(RuntimeExeFor(unRoot)),"runtime exe copy created in AppData root");
        using(var rk=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKeyPath,false)){
            string rv=rk!=null?(rk.GetValue("HealthyDisciplineDiary_TestRun") as string):null;
            Assert(rv!=null&&rv.IndexOf(RuntimeExeFor(unRoot),StringComparison.OrdinalIgnoreCase)>=0,"registry startup points to AppData runtime copy");
        }
        var unWin=new Main(unRoot);
        unWin.body.Text="卸载前留下的两句草稿";
        foreach(string wrong in new[]{"强制卸","强制卸载 "," 强制卸载","强制卸载。","强制卸载1","ESCES","ESCESC "," ESCESC","ESCESC1","escesc!"}){
            unWin.titleBox.Text=wrong;
            Click(unWin.saveBtn);
            Assert(!unWin.exiting,"near-miss uninstall title rejected: ["+wrong+"]");
        }
        Assert(File.Exists(RuntimeExeFor(unRoot)),"near-miss did not remove runtime copy");
        unWin.titleBox.Text="强制卸载";
        Click(unWin.saveBtn);
        Assert(unWin.exiting,"exact force-uninstall title closes immediately on save");
        Assert(!Directory.Exists(RuntimeDirFor(unRoot)),"force-uninstall deleted hidden runtime directory");
        using(var rk=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKeyPath,false)){
            Assert(rk==null||rk.GetValue("HealthyDisciplineDiary_TestRun")==null,"force-uninstall cleared registry startup value");
        }
        var unReload=new Library(unRoot);
        Assert(unReload.Drafts.ContainsKey(today)&&unReload.Drafts[today].Title==""&&unReload.Drafts[today].Body=="卸载前留下的两句草稿","force-uninstall preserves diary draft while clearing trigger title");
        string unRoot2=Path.Combine(baseTest,"Sample-un2-"+Guid.NewGuid().ToString("N").Substring(0,6));
        EnsureAutoStart(selfExe,unRoot2,"HealthyDisciplineDiary_TestRun");
        var unWin2=new Main(unRoot2);
        unWin2.titleBox.Text="EscEsc";
        Click(unWin2.saveBtn);
        Assert(unWin2.exiting&&!Directory.Exists(RuntimeDirFor(unRoot2)),"case-insensitive ESCESC uninstalls runtime copy and closes");
        win.exiting=true;win.Close();
        app.Shutdown();
        return 0;
    }
}
}
#endif
