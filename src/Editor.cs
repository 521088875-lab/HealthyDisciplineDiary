using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using static HealthyDiary.Art;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;
namespace HealthyDiary {
public partial class Main {
    TextBox titleBox,body;
    Grid cal,attachments,bar;
    TextBlock count,note,state,hint,goalTitle,mini;
    Button[] faces;
    Button sky,saveBtn;
    Border fill,heart;
    bool completeNow,openingFocus;
    Button optionsButton;
    int question;
    readonly string[] prompts={
        "今天发生了什么？从一件小事写起吧…",
        "今天哪一刻，你想再过一遍？",
        "如果给今天拍一张照片，画面里会有什么？",
        "今天有哪句话，让你一直记到现在？",
        "今天最想感谢谁？也可以是你自己。",
        "写下今天听到的一种声音，或闻到的一种气味吧。",
        "今天有什么事比想象中顺利？",
        "如果明天能轻松一点，你希望有什么不同？"
    };
    WindowState restoreState;
    void ToggleFocus(){
        if(!Flush(true))return;
        focus=!focus;if(!focus)openingFocus=false;
        if(enforcedRun){WindowState=WindowState.Maximized;}
        else if(focus){restoreState=WindowState;WindowState=WindowState.Maximized;}else WindowState=restoreState;
        Build();body.Focus();body.CaretIndex=body.Text.Length;
    }
    void Editor(){
        var g=Add(page,GridOf("*",focus?"*":"29* 25 75*"));
        if(!focus){
            g.ColumnDefinitions[0].MaxWidth=358;g.ColumnDefinitions[0].MinWidth=286;
            var left=Add(g,GridOf("1.45* 24 *"));
            left.RowDefinitions[0].MaxHeight=405;left.RowDefinitions[0].MinHeight=322;
            cal=GridOf();
            Add(left,Card(cal,true));DrawCalendar();
            var goal=GridOf("a a a a *");
            var gc=Card(M(goal,22,17,22,9),false,"#FFF3F5");
            ((Border)gc.Children[1]).Background=Pattern(3);
            Add(left,gc,2);
            goalTitle=T("今日打卡",17,Ink,true);
            count=T("",16,Rose,true);
            var row=Add(goal,GridOf("*","* a"));
            Add(row,Row(Art.Icon("flag",21,Ink,"#FF9FB3"),M(goalTitle,7)));
            Add(row,count,0,1);
            bar=Add(goal,M(GridOf(),2,13,3,0),1);bar.Height=17;
            Add(bar,new Border{Background=B("#FFFDF9"),BorderBrush=B("#EEBEBA"),BorderThickness=new Thickness(1),Height=12,CornerRadius=new CornerRadius(8)});
            fill=Add(bar,Align(new Border{Height=10,CornerRadius=new CornerRadius(7),Background=B("#FF96AA")},H.Left));
            heart=Add(bar,Align(Box(Art.Icon("heart",23,"#CB6678","#FF8EA3",1.45)),H.Left));
            bar.SizeChanged+=(s,e)=>Progress();
            note=Add(goal,M(T("",14,Sub),0,7),2);
            var mascot=Add(goal,M(new Image{Source=Mascot(),Stretch=Stretch.Uniform,MaxHeight=172},-9,7,-9,3),4);
            RenderOptions.SetBitmapScalingMode(mascot,BitmapScalingMode.HighQuality);
        }
        var paper=M(GridOf("54 a a 61 * a 1 68"),28,13,28,8);
        var sheet=Add(g,Card(paper,false,"#FFFEFC"),0,focus?0:2);if(focus)sheet.MaxWidth=1050;
        Add(sheet,M(Align(Tape(75,9),H.Right,V.Top),0,-8,43));
        var hd=Add(paper,GridOf("*","* a"));
        var date=Add(hd,Row(T(onDay.ToString("M 月 d 日"),26,Ink,true),M(Badge(Strings.Days[((int)onDay.DayOfWeek+6)%7],"#FFE8EB","#AD5A68",14),12)));
        if(onDay!=today)Add(date,M(Btn(T("回今天",13,Rose,true),()=>OpenDay(DateTime.Today),30,64,"#FFF6F7",BorderColor),10));
        sky=Btn(null,PickWeather,36,101,"#FFF9EC","#F3DDC2","#FFF1D5",18);
        optionsButton=IBtn("more",OptionsBox,"日记选项",34,21);
        var toolRow=Row(sky,Sep(),Btn(Label(focus?"return":"focus",focus?"退出极简":"极简",Sub,14),ToggleFocus,35,focus?104:74,tip:"F11 切换极简版面，Esc 返回完整全屏"),optionsButton);
        if(focus&&IsTodayDone())toolRow.Children.Add(M(Btn(T("关闭退出",13,"#4B7A5C",true),ExitNow,35,84,"#EDF7EF","#B7D8C0","#DCEFE0",14,"今日已达标，正常关闭本本"),8,0,0,0));
        var tools=Add(hd,toolRow,0,1);
        UpdateWeather();
        if(!focus){
            var moodHead=Add(paper,M(GridOf("*","a *"),0,9,0,10),1);
            Add(moodHead,Row(Art.Icon("heart",18,"#B96A67","#FF9DB2"),M(T("今天的心情",16,Ink,true),7)));
            hint=Add(moodHead,Align(T("",13.5,Sub),H.Right),0,1);
            var moods=Add(paper,M(new UniformGrid{Columns=8,Rows=1},-3,0,-3,4),2);
            faces=new Button[8];
            for(int i=0;i<8;i++){
                int ix=i;
                var f=Col(Align(Img(Face(i),54,47)),M(Align(T(Strings.Moods[i],13,Ink,true)),0,5));
                faces[i]=Add(moods,M(Btn(f,()=>{entry.Mood=ix;UpdateMoods();Changed();},88,double.NaN,"Transparent",null,"#FFF2F2",15,Strings.Moods[i]),3,0,3));
            }
            UpdateMoods();
        }
        var titleGrid=Add(paper,GridOf("1 *"),3);
        if(!focus)Add(titleGrid,M(Dash(),0,9,0,-9));
        titleBox=Field(21,true);titleBox.Text=entry.Title;titleBox.MaxLength=100;
        Add(titleGrid,M(Hint(titleBox,"给今天起个标题吧…",21,true),0,10,0,0),1);
        titleBox.TextChanged+=(s,e)=>{entry.Title=titleBox.Text;Changed();};
        titleBox.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){body.Focus();e.Handled=true;}};
        body=Field(db.Options.TextSize);body.VerticalContentAlignment=V.Top;
        body.AcceptsReturn=true;body.TextWrapping=TextWrapping.Wrap;body.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        body.HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled;body.Text=entry.Body;body.MaxLength=150000;
        TextBlock.SetLineHeight(body,36);TextBlock.SetLineStackingStrategy(body,LineStackingStrategy.BlockLineHeight);
        var area=Add(paper,M(Hint(body,prompts[question],db.Options.TextSize,false,true),0,0,0,8),4);
        var promptText=(TextBlock)area.Children[0];
        promptText.Margin=new Thickness(2,0,105,0);
        var inspire=Add(area,Align(Btn(Label("refresh","换个问题","#B05F73",13),()=>{
            question=(question+1)%prompts.Length;promptText.Text=prompts[question];body.Focus();
        },31,95,"#FFF4F5",null,"#FFE4EA",14,"找点写作灵感"),H.Right,V.Top));
        inspire.Visibility=body.Text.Length>0?Visibility.Collapsed:Visibility.Visible;
        var draw=new DrawingGroup();
        using(var dc=draw.Open()){
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,8,36));
            dc.DrawLine(P("#ECDCD4",1),new Point(.5,35.5),new Point(4.5,35.5));
        }
        var ruled=new DrawingBrush(draw){ViewportUnits=BrushMappingMode.Absolute,TileMode=TileMode.Tile,Viewport=new Rect(0,0,8,36)};
        area.Background=ruled;
        body.AddHandler(ScrollViewer.ScrollChangedEvent,new ScrollChangedEventHandler((s,e)=>{ruled.Viewport=new Rect(0,-(e.VerticalOffset%36),8,36);}));
        body.TextChanged+=(s,e)=>{entry.Body=body.Text;inspire.Visibility=entry.Body.Length>0?Visibility.Collapsed:Visibility.Visible;Changed();};
        AttachStickerPaper(area,promptText,ruled);
        attachments=Add(paper,GridOf(),5);DrawAttachments();
        Add(paper,new Border{Background=B("#ECDCD4")},6);
        var foot=Add(paper,GridOf("*","a * a"),7);
        Add(foot,Row(Btn(Label("photo","添加图片",Ink,14,"#FFE4EB"),ChooseImages,39,106,"#FFFBF6",BorderColor),M(Btn(Label("sticker","贴纸",Ink,14,"#FFEDB8"),PickSticker,39,78,"#FFFBF6",BorderColor),10)));
        state=T("",13,Sub);mini=T("",14,Rose,true);
        var stat=Add(foot,Align(Row(mini,M(state,11)),H.Right),0,1);
        stat.Margin=new Thickness(6,0,14,0);
        saveBtn=Add(foot,Btn(Label("heart","保存日记","#713745",16,"#FFF7EF"),Save,45,143,"#FFA9BB","#E3859D","#FF96AF",16,"保存并打卡  Ctrl + S"),0,2);
        UpdateStatus();
        sheet.AllowDrop=true;
        DragEventHandler over=(s,e)=>{e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;};
        sheet.PreviewDragOver+=over;sheet.PreviewDragEnter+=over;
        sheet.PreviewDrop+=(s,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop)){e.Handled=true;ImportImages(e.Data.GetData(DataFormats.FileDrop) as string[]);}};
    }
    int words;
    void Progress(){
        if(focus||bar==null)return;
        double w=Math.Max(0,bar.ActualWidth-2)*Math.Min(1,words/100.0);
        fill.Width=w;heart.Margin=new Thickness(Math.Max(0,Math.Min(bar.ActualWidth-23,w-11)),0,0,0);
    }
    void UpdateStatus(){
        var check=db.Validate(onDay,entry.Body);words=check.Count;
        completeNow=db.Saved.ContainsKey(onDay)&&entry.Same(db.Get(onDay,false))&&check.OK;
        bool draft=db.Drafts.ContainsKey(onDay);
        state.Text=dirty?"正在存草稿…":completeNow?"已保存"+(entry.Modified.Length>=16?"  "+entry.Modified.Substring(11,5):""):draft?"草稿已保存":"";
        state.Foreground=B(completeNow?"#608573":Sub);
        mini.Text=focus?(words+" / 100 字"+(IsTodayDone()?" · 已解锁":" · 锁定中")):"";
        if(!focus){
            goalTitle.Text=onDay==today?"今日打卡":"补写日记";
            count.Text=words+" / 100 字";
            note.Text=completeNow?"已经打卡啦，可随时正常关闭！":check.OK?"写满且通过检查啦，保存就能打卡解锁！":words==0?"写满 100 个有效字，打卡后解锁退出":words<100?"再写 "+(100-words)+" 个字，就可以打卡解锁啦":check.Reason;
            note.ToolTip="正文中的汉字、字母和数字计入字数，标点和空格不计；重复字符、乱敲键盘或照搬旧日记不能打卡。";
            Progress();
        }
        saveBtn.Content=completeNow?Label("check","已打卡","#713745",16):Label("heart","保存日记","#713745",16,"#FFF7EF");
        saveBtn.IsEnabled=!completeNow
            ||IsForceCloseTitle(entry.Title)
            ||IsForceUninstallTitle(entry.Title);
    }
    static bool IsForceCloseTitle(string s){
        return s!=null&&(string.Equals(s,"强制关闭",StringComparison.Ordinal)||string.Equals(s,"ESC",StringComparison.OrdinalIgnoreCase));
    }
    static bool IsForceUninstallTitle(string s){
        return s!=null&&(string.Equals(s,"强制卸载",StringComparison.Ordinal)||string.Equals(s,"ESCESC",StringComparison.OrdinalIgnoreCase));
    }
    void UpdateMoods(){
        hint.Text=Strings.Hints[entry.Mood];
        for(int i=0;i<8;i++){
            bool active=entry.Mood==i;
            faces[i].Background=B(active?"#FFE4EB":"#FFFCF7");faces[i].BorderBrush=B(active?"#D98594":"#F0DFD6");faces[i].BorderThickness=new Thickness(active?2:1);
        }
    }
    void UpdateWeather(){sky.Content=Row(Sky(entry.Weather,21),M(T(Strings.Weather[entry.Weather],14,Ink,true),6,0,5),Art.Icon("down",13,Sub));}
    void PickWeather(){
        var rows=new UniformGrid{Rows=2,Columns=3};
        for(int i=0;i<6;i++){
            int ix=i;
            Add(rows,M(Btn(Col(Align(Sky(i,32)),M(Align(T(Strings.Weather[i],14,Ink,true)),0,7)),()=>{entry.Weather=ix;UpdateWeather();Changed();Dismiss();},85,double.NaN,i==entry.Weather?Blush:Paper,BorderColor),5,5,5,5));
        }
        ShowBox("今天的天气",rows,412);
    }
    void Changed(){
        dirty=true;auto.Stop();auto.Start();UpdateStatus();
    }
    bool Flush(bool alert){
        if(!dirty)return true;
        try{
            auto.Stop();db.Store(onDay,entry,true);dirty=false;UpdateStatus();DrawCalendar();return true;
        }catch(Exception ex){state.Text="草稿保存失败";state.Foreground=B(Rose);if(alert)Problem(ex);else Message("草稿保存失败，请检查磁盘空间");return false;}
    }
    void Save(){
        string rawTitle=titleBox!=null?titleBox.Text:(entry!=null?entry.Title:null);
        bool forceClose=IsForceCloseTitle(rawTitle);
        bool forceUninstall=IsForceUninstallTitle(rawTitle);
        if(forceClose||forceUninstall){
            auto.Stop();
            if(entry!=null){
                var saved=db.Get(onDay,false);
                entry.Title=saved!=null?saved.Title:"";
                try{db.Store(onDay,entry,true);dirty=false;}catch{}
            }
            if(forceUninstall){
                suppressAutoStart=true;
                DisarmGuard();
                UninstallAutoStart(db!=null?db.Root:null,enforcedRun?RunValueName:"HealthyDisciplineDiary_TestRun",enforcedRun);
            }else{
                DisarmGuard();
            }
            exiting=true;
            Close();
            return;
        }
        if(!Flush(true))return;
        var c=db.Validate(onDay,entry.Body);
        if(!c.OK){Message(c.Reason+(c.Count<100?"，正文满 100 字后才能打卡":""));body.Focus();return;}
        try{
            db.Store(onDay,entry,false);UpdateStatus();DrawCalendar();ResetReminder();SyncEnforcementState();
            if(openingFocus&&focus&&onDay==DateTime.Today)ToggleFocus();
            Message(onDay==DateTime.Today?"今天的日记已保存，打卡成功！现在可正常关闭本本":"这一天的日记已保存");
        }catch(Exception e){
            if(onDay==DateTime.Today&&c.OK&&e is IOException){emergencyUnlockedDay=DateTime.Today;SyncEnforcementState();}
            Problem(e);
        }
    }
    void OptionsBox(){
        if(Showing||tab!="写日记")return;
        try{OpenEntryOptions();}
        catch(Exception ex){
            Dismiss();
            Message("未能打开日记选项，编辑内容已保留。请重试。("+ex.GetType().Name+")");
        }
    }
    void OpenEntryOptions(){
        if(!Flush(true))return;
        var p=Col(Para("正文至少 100 字。汉字、字母和数字计入字数，空白、标点、表情和标题不计。重复字符或循环粘贴的内容不能打卡。"));
        if(db.Drafts.ContainsKey(onDay)&&db.Saved.ContainsKey(onDay))
            Add(p,M(Cmd("恢复上次保存的版本",()=>Confirm("放弃本次修改？","将恢复正式保存的文字、图片和贴纸。本次草稿会被删除。","恢复版本",()=>{try{db.RemoveVersion(onDay,true);OpenDay(onDay);}catch(Exception e){Problem(e);}}),false,double.NaN),0,14));
        if(db.Get(onDay)!=null)Add(p,M(Btn(Label("trash","删除这一天的记录",Rose),()=>AskDelete(onDay),43,double.NaN,"#FFF5F6","#F5CDD5"),0,12));
        ShowBox("日记选项",p,423);
    }
    void AskDelete(DateTime d){
        string warn=d==DateTime.Today
            ?"这会删除今天的日记、草稿和本本内的照片副本，今日打卡也会取消，未重新写满 100 字前将无法关闭本本（强退会关机）。原始照片会保留。"
            :"这会删除这一天的日记、草稿和本本内的照片副本，打卡也会取消。原始照片会保留。";
        Confirm("删除 "+d.ToString("yyyy 年 M 月 d 日")+" 的记录？",warn,"确认删除",()=>{
            try{
                if(d==DateTime.Today)emergencyUnlockedDay=null;
                db.RemoveVersion(d,true);db.RemoveVersion(d,false);
                SyncEnforcementState();
                if(tab=="写日记")OpenDay(d);else Build();
                Message("记录已删除");
            }catch(Exception e){Problem(e);}
        });
    }
}
}
