using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Shell;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Interop;
using static HealthyDiary.Art;
using Forms=System.Windows.Forms;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;
[assembly: AssemblyTitle("健康自律日记本")]
[assembly: AssemblyProduct("健康自律日记本")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]
namespace HealthyDiary {
public partial class Main {
    Library db;
    DateTime today=DateTime.Today, onDay=DateTime.Today, month;
    Entry entry;
    bool dirty,focus,exiting;
    string tab="写日记";
    Grid contentArea;
    Forms.NotifyIcon tray;
    DispatcherTimer auto,clock;
    DateTime next;
    System.Drawing.Icon trayIcon;
#if !QA
    static EventWaitHandle activate;
#endif
    [STAThread] public static int MainEntry(string[] args){
        try {
            if(args!=null&&args.Length>=4&&args[0]=="--guard")return Guard.Run(args);
#if QA
            return Test(args);
#else
            bool main;
            using(var gate=new Mutex(true,@"Local\HealthyDisciplineDiary.Main",out main)){
                if(!main){try{EventWaitHandle.OpenExisting(@"Local\HealthyDisciplineDiary.Show").Set();}catch{}return 0;}
                using(activate=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\HealthyDisciplineDiary.Show")){
                    enforcedRun=true;
                    var app=new Application();
                    var win=new Main(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HealthyDisciplineDiary"));
                    app.DispatcherUnhandledException+=(s,e)=>{try{win.Flush(false);win.Problem(e.Exception);e.Handled=true;}catch{}};
                    var wait=ThreadPool.RegisterWaitForSingleObject(activate,(s,t)=>win.Dispatcher.BeginInvoke(new Action(win.Reveal)),null,-1,false);
                    win.Loaded+=(s,e)=>win.Started();
                    app.Run(win);wait.Unregister(null);gate.ReleaseMutex();
                }
            }
            return 0;
#endif
        } catch(Exception ex){
#if QA
            Console.WriteLine(ex);return 1;
#else
            MessageBox.Show("无法打开健康自律日记本。\n"+ex.Message,"健康自律日记本");return 1;
#endif
        }
    }
    public Main(string path){
        db=new Library(path);month=new DateTime(today.Year,today.Month,1);entry=(db.Get(today)??new Entry()).Copy();
        Title="健康自律日记本  ·  Healthy Discipline Diary";FontFamily=new FontFamily("Microsoft YaHei UI");Foreground=B(Ink);
        Background=B("#FFF5F6");WindowStartupLocation=WindowStartupLocation.CenterScreen;
        if(enforcedRun){
            SetupEnforcementWindow();
        }else{
            var screen=SystemParameters.WorkArea;
            Width=Math.Min(1236,screen.Width*.96);Height=Math.Min(850,screen.Height*.95);
            MinWidth=Math.Min(screen.Width*.9,900);MinHeight=Math.Min(screen.Height*.9,600);
            WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=0,GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(0),ResizeBorderThickness=new Thickness(6),UseAeroCaptionButtons=false});
            WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.CanResize;
        }
        UseLayoutRounding=true;TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
        shell=GridOf();Content=shell;shell.Background=Pattern(0);
        layout=Add(shell,GridOf("a *"));
        top=Add(layout,GridOf("12 74 1"));
        top.Background=B("#FFFDFA");
        Add(top,new Border{Background=Pattern(1)});
        Add(top,new Border{Background=B("#EBD5CC")},2);
        top.MouseLeftButtonDown+=(s,e)=>{
            if(enforcedRun)return;
            if(e.ClickCount==2){Maximize();return;}
            if(e.LeftButton==MouseButtonState.Pressed)try{DragMove();}catch{}
        };
        contentArea=Add(layout,GridOf(),1);contentArea.MaxWidth=1440;
        modal=Add(shell,new Grid{Background=B("#63573739"),Visibility=Visibility.Collapsed});
        modal.MouseLeftButtonDown+=(s,e)=>{if(e.OriginalSource==modal)Dismiss();};
        toastText=T("",14,"White",true);
        toast=Add(shell,Align(M(Box(toastText,"#F47A5545",19),0,0,0,27),H.Center,V.Bottom));
        toast.Padding=Pad(21,11);toast.IsHitTestVisible=false;toast.Visibility=Visibility.Collapsed;
        toastClock=Timer(3200,()=>{toast.Visibility=Visibility.Collapsed;toastClock.Stop();});
        auto=Timer(550,()=>{auto.Stop();Flush(false);});
        clock=Timer(15000,Tick);ResetReminder();
        SizeChanged+=(s,e)=>Scale();
        PreviewKeyDown+=Keys;
        Closing+=(s,e)=>{
            auto.Stop();
            if(exiting||sessionEnding)return;
            if(!CanCloseWithAutoSave()){
                Flush(false);
                e.Cancel=true;
                AskLeave();
                return;
            }
            if(!Flush(false)){e.Cancel=true;AllowEmergencyExit();return;}
            DisarmGuard();
            exiting=true;
        };
        Closed+=(s,e)=>{StopEnforcement();clock.Stop();auto.Stop();toastClock.Stop();if(tray!=null){tray.Visible=false;tray.Dispose();}if(trayIcon!=null)trayIcon.Dispose();};
        if(Application.Current!=null)Application.Current.SessionEnding+=(s,e)=>{sessionEnding=true;Flush(false);DisarmGuard();exiting=true;};
        Build();
    }
    void Scale(){
        var scale=Math.Min(1,Math.Min(ActualWidth/1040,ActualHeight/726));
        if(scale>0)shell.LayoutTransform=scale<1?new ScaleTransform(scale,scale):Transform.Identity;
    }
    static DispatcherTimer Timer(int ms,Action f){
        var t=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};t.Tick+=(s,e)=>f();return t;
    }
    void Started(){
        if(clock.IsEnabled)return;
        try{
            trayIcon=System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
            tray=new Forms.NotifyIcon{Icon=trayIcon,Visible=true,Text="健康自律日记本"};
            var menu=new Forms.ContextMenuStrip();
            menu.Items.Add("打开今天的日记",null,(s,e)=>{Reveal();OpenDay(DateTime.Today);});
            menu.Items.Add("提醒设置",null,(s,e)=>{Reveal();Go("小窝");});
            menu.Items.Add("退出程序",null,(s,e)=>{Reveal();if(CanCloseWithAutoSave())ExitNow();else AskLeave();});
            tray.ContextMenuStrip=menu;tray.DoubleClick+=(s,e)=>Reveal();tray.BalloonTipClicked+=(s,e)=>{Reveal();OpenDay(DateTime.Today);};
        }catch{tray=null;}
        if(enforcedRun)StartEnforcement();
        clock.Start();Tick();
        if(db.ReadErrors>0)Message("有 "+db.ReadErrors+" 个文件未能读取，原文件已保留，请先备份");
        else if(!enforcedRun)ApplyOpeningPreference();
        else if(db.Options.FocusOnOpen&&!IsTodayDone()&&!focus){ToggleFocus();openingFocus=true;}
    }
    void ApplyOpeningPreference(){
        if(!db.Done(today)&&db.Options.FocusOnOpen&&db.ReadErrors==0){
            if(!focus)ToggleFocus();openingFocus=true;
            Message("今天还没打卡，写够 100 字后保存。按 Esc 可退出专注。");
        }
    }
    void Reveal(){
        Show();
        if(enforcedRun){WindowState=WindowState.Maximized;Topmost=true;ActivateMain();}
        else if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
        Activate();Tick();
    }
    void ResetReminder(){next=DateTime.Now.AddMinutes(db.Options.Interval);}
    void HideInTray(bool remind){
        ResetReminder();
        if(tray==null){WindowState=WindowState.Minimized;return;}
        Hide();
        if(remind)tray.ShowBalloonTip(4000,"健康自律日记本",db.Options.Remind?db.Options.Interval+" 分钟后再提醒你。双击托盘图标就能继续写。":"双击托盘图标，随时回来写。",Forms.ToolTipIcon.Info);
    }
    void Tick(){
        var now=DateTime.Today;
        if(today!=now){
            bool wasToday=onDay==today;
            if(!Flush(false))return;
            today=now;
            if(wasToday&&entry.Empty&&!Showing&&tab=="写日记")OpenDay(now);
            else if(tab=="写日记"){UpdateStatus();DrawCalendar();}
            SyncEnforcementState();
            next=DateTime.Now;Message("新的一天开始了，点「写日记」回到今天");
        }
        bool done=IsTodayDone();
        SyncEnforcementState();
        if(tray!=null)tray.Text=done?"健康自律日记本 · 今日已打卡":"健康自律日记本 · 今日待完成";
        if(!done&&db.Options.Remind&&DateTime.Now>=next){
            if(!IsActive&&tray!=null)tray.ShowBalloonTip(9000,"今天还没写完哦","点击继续写日记，写满 100 字并保存就能打卡。",Forms.ToolTipIcon.Info);
            else if(!Showing)Message("今天还没打卡，写满 100 字后记得保存哦");
            ResetReminder();
        }
    }
    void AskLeave(){
        if(Showing)Dismiss();
        string todayBody=onDay==DateTime.Today&&entry!=null?entry.Body:(db.Get(DateTime.Today)??new Entry()).Body;
        var ck=db.Validate(DateTime.Today,todayBody);
        string why=ck.Count<Check.Goal
            ?"今天已经写了 "+ck.Count+" 个有效字，还差 "+(Check.Goal-ck.Count)+" 个字才能打卡解锁。"
            :(!ck.OK?"字数已够，但未通过内容检测："+ck.Reason:"请点击「保存日记」完成打卡后再关闭。");
        var p=Col(
            Align(Img(Mascot(),227,96)),
            M(Align(T(why,15,Ink,true)),0,15),
            M(Para("强制自律规则生效中：未完成当天 100 字有效日记（防重复/防乱敲划水）前，不能关闭本本或切换后台；强行结束进程将直接触发电脑关机。",13.5,Sub),0,9),
            M(Align(Cmd("继续写今天",()=>{Dismiss();if(tab!="写日记"||onDay!=DateTime.Today)OpenDay(DateTime.Today);if(body!=null)body.Focus();},true,186)),0,22));
        ShowBox("今天还没完成打卡",p,476);
    }
    void AllowEmergencyExit(){
        if(!IsTodayDone()){AskLeave();return;}
        Confirm("这次草稿没能保存","今日已打卡，但刚修改的草稿未能写入磁盘。直接退出会丢失未保存的修改。","放弃修改退出",()=>{DisarmGuard();exiting=true;Close();});
    }
    void ExitNow(){
        if(!CanCloseWithAutoSave()){AskLeave();return;}
        if(!Flush(false)){AllowEmergencyExit();return;}
        DisarmGuard();exiting=true;Close();
    }
    void Maximize(){if(enforcedRun)return;WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;}
    void Keys(object sender,KeyEventArgs e){
        if(Showing){
            if(e.Key==Key.Escape){Dismiss();e.Handled=true;}
            if(viewer!=null&&(e.Key==Key.Left||e.Key==Key.Right)){viewer(e.Key==Key.Left?-1:1);e.Handled=true;}
            return;
        }
        if(tab!="写日记")return;
        if(e.Key==Key.F11||(focus&&e.Key==Key.Escape)){ToggleFocus();e.Handled=true;}
        if(Keyboard.Modifiers==ModifierKeys.Control){
            if(e.Key==Key.S){Save();e.Handled=true;}
            if(e.Key==Key.V)try{if(Clipboard.ContainsImage()&&!Clipboard.ContainsText()){e.Handled=true;PastePicture();}else if(Clipboard.ContainsFileDropList()){e.Handled=true;ImportImages(Clipboard.GetFileDropList().Cast<string>().ToArray());}}catch(Exception ex){Problem(ex);}
        }
    }
    void Go(string name){
        if(!Flush(true))return;
        if(Showing)Dismiss();
        tab=name;focus=false;openingFocus=false;
        if(name=="写日记"){OpenDay(DateTime.Today);return;}
        Build();
    }
    void OpenDay(DateTime d){
        if(!Flush(true))return;
        if(Showing)Dismiss();
        today=DateTime.Today;
        if(d>today)return;
        tab="写日记";onDay=d;month=new DateTime(d.Year,d.Month,1);entry=(db.Get(d)??new Entry()).Copy();dirty=false;Build();
    }
    void Build(){
        top.Visibility=focus?Visibility.Collapsed:Visibility.Visible;
        if(top.Children.Count>2)top.Children.RemoveAt(2);
        var header=Add(top,M(GridOf("*","* a *"),31,0,18,0),1);
        var title=Col(T("健康自律日记本",23,Ink,true),M(T("H E A L T H Y   D I A R Y",10.5,Sub,true),1,1));
        Add(header,Row(Img(Face(8),51,47),M(title,11)));
        var nav=Add(header,Row(),0,1);
        string[] labels={"写日记","日记本","相册","小窝"};string[] glyphs={"pen","book","photo","home"};
        for(int i=0;i<labels.Length;i++){
            string name=labels[i];bool active=tab==name;
            var b=Btn(Label(glyphs[i],name,active?"#A4485D":Sub,16,active?"#FFFAF4":null),()=>Go(name),42,name.Length==3?116:97,active?"#FFE2E9":"Transparent",active?"#F7B7C6":null,"#FFEEF1",20);
            Add(nav,M(b,3,0,3));
        }
        var win=Add(header,Align(Row(),H.Right),0,2);
        bool doneNow=IsTodayDone();
        lockBadge=Badge(doneNow?"✓ 今日已达标":"未达标禁退 · 强退关机",doneNow?"#E4F2E7":"#FFE2E9",doneNow?"#4B7A5C":Rose,12);
        Add(win,M(lockBadge,0,0,8,0));
        quickExitBtn=Btn(T("关闭退出",13,"#4B7A5C",true),ExitNow,34,80,"#EDF7EF","#B7D8C0","#DCEFE0",14,"今日已打卡，正常关闭本本");
        quickExitBtn.Visibility=doneNow?Visibility.Visible:Visibility.Collapsed;
        Add(win,M(quickExitBtn,0,0,6,0));
        Add(win,IBtn("close",Close,"关闭",38,19));
        contentArea.Children.Clear();
        page=Add(contentArea,M(GridOf(),34,28,34,32));
        if(tab=="写日记")Editor();
        else if(tab=="日记本")History();
        else if(tab=="相册")Album();
        else Settings();
    }
}
static class Program {
    [STAThread] public static int Main(string[] args){ return HealthyDiary.Main.MainEntry(args); }
}
}
