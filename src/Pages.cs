using System;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using static HealthyDiary.Art;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;

namespace HealthyDiary {
public partial class Main {
    void History(){
        Grid head;
        var inner=FullPage("日记本",db.Saved.Count+" 篇日记  ·  "+db.Drafts.Count+" 份草稿",out head);
        var box=Field(15);box.Width=220;
        var search=Box(Row(Art.Icon("search",18,Sub),M(Hint(box,"搜索日期、心情、标题或正文",14),8)),"#FFF9F6",16,BorderColor);
        search.VerticalAlignment=V.Center;search.Padding=Pad(14,9);
        Add(head,search,0,1);
        var items=Col();
        var sc=Add(inner,Scroll(items),2);
        if(!db.Days.Any()){
            Add(inner,EmptyPage("这里会收藏你的每一天","从 100 个字开始，慢慢积攒回忆吧。"),2);return;
        }
        var days=db.Days.ToList();int loaded=0;
        Action more=()=>{
            int end=Math.Min(loaded+30,days.Count);
            for(;loaded<end;loaded++){
                var day=days[loaded];var e=db.Get(day);bool pending=db.Drafts.ContainsKey(day);
                var row=GridOf("*","a * a");
                var meta=Row(T(day.ToString("yyyy 年 M 月 d 日"),14,Sub,true),M(T(Strings.Moods[e.Mood]+"  ·  "+Strings.Weather[e.Weather],13,Sub),16));
                Add(meta,M(Badge(pending?(db.Saved.ContainsKey(day)?"修改中":"草稿"):"已打卡",pending?"#FFF1D8":"#E4F2E7",pending?"#986139":"#588468",12),14));
                string text=e.Body.Trim().Replace("\n"," ").Replace("\r"," ");
                var center=GridOf("30 32 25");
                string heading=e.Heading;
                if(string.IsNullOrWhiteSpace(e.Title)&&text.Length>0){
                    int cut=text.IndexOfAny(new[]{'。','？','！','，','.',',','!','?'});
                    cut=cut>=0&&cut<32?cut+1:Math.Min(28,text.Length);
                    if(char.IsHighSurrogate(text[cut-1])&&cut<text.Length)cut++;
                    heading=text.Substring(0,cut);text=text.Substring(cut).Trim();
                }
                Add(center,meta);Add(center,T(heading,18,Ink,true),1);Add(center,T(text,14,Sub),2);
                var click=GridOf("*","90 * a");
                Add(click,Align(Img(Face(e.Mood),59,52)));Add(click,M(center,8,0,18),0,1);
                if(e.Photos.Count>0)Add(click,M(Thumbnail(e.Photos[0],98,72),0,0,14),0,2);
                var read=Btn(click,()=>OpenDay(day),111,double.NaN,"#FFFCF8","#F2DED3","#FFF0F1",15);
                read.HorizontalContentAlignment=H.Stretch;Add(row,read,0,1);
                Add(row,M(IBtn("trash",()=>AskDelete(day),"删除这篇日记"),10),0,2);
                Add(items,M(row,1,14,6));
            }
        };
        Action filter=()=>{
            items.Children.Clear();string q=box.Text.Trim();loaded=0;
            days=db.Days.Where(d=>{
                var e=db.Get(d);return (Library.Day(d)+" "+d.ToString("M月d日")+" "+e.Title+" "+e.Body+" "+Strings.Moods[e.Mood]+" "+Strings.Weather[e.Weather]).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0;
            }).ToList();
            if(days.Count==0)Add(items,M(Align(T("没有找到匹配的日记",16,Sub)),0,70));
            sc.ScrollToHome();more();
        };
        box.TextChanged+=(s,e)=>filter();sc.ScrollChanged+=(s,e)=>{if(sc.ScrollableHeight-sc.VerticalOffset<90&&loaded<days.Count)more();};filter();
    }
    void Settings(){
        Grid head;
        var inner=FullPage("我的小窝","自律守护与写作设置",out head);
        Add(head,Row(Img(Face(1),42,38),M(T("健康自律日记本   1.2 自律版",14,Sub,true),9)),0,1);
        var scroll=Col();
        Add(inner,Scroll(scroll),2);
        Action<string,string,FrameworkElement> line=(name,desc,tool)=>{
            var g=GridOf("*","* a");var descP=Para(desc,13.5,Sub);
            Add(g,M(Col(T(name,16,Ink,true),M(descP,0,4)),0,0,22));
            Add(g,Align(tool,H.Right),0,1);
            Add(scroll,M(g,3,11,12,11));Add(scroll,Dash("#F3E2D7"));
        };
        line("强制自律规则","开机自动全屏启动且禁止切换后台。自动检测当日日期与日记内容（满 100 个有效字且通过防重复、防乱敲、防照搬旧日记检查）：当日达标后可正常关闭；未达标禁止关闭，强行结束进程将直接关机。",Badge("强制生效中",Blush,Rose,13));
        line("打开时极简版面","启动后如果当天尚未打卡，自动隐藏侧边月历进入极简纸张版面。按 Esc 切换完整全屏版面。",Switch(db.Options.FocusOnOpen,v=>{db.Options.FocusOnOpen=v;db.StorePrefs();}));
        line("未打卡时提醒","本本运行期间，每隔一段时间提醒一次。今日保存达标后自动暂停。",Row(
            Choices(new[]{15,30,60,120},db.Options.Interval,x=>x>=60?(x/60)+" 小时":x+" 分钟",x=>{db.Options.Interval=x;db.StorePrefs();ResetReminder();}),
            M(Switch(db.Options.Remind,v=>{db.Options.Remind=v;db.StorePrefs();ResetReminder();}),13)));
        line("正文字号","按 F11 切换极简纸张版面，按 Ctrl + S 保存并打卡。",Choices(new[]{16,18,20,22},db.Options.TextSize,x=>x+" px",x=>{db.Options.TextSize=x;db.StorePrefs();}));
        line("本机数据与备份","日记和照片仅保存在本机，未加密。导出包含正文、草稿和照片的 ZIP 备份。今日达标后可打开数据目录。",Row(
            Cmd(enforcedRun?"退出并看目录":"数据文件夹",()=>{
                if(!CanCloseWithAutoSave()){Message("请先完成今日 100 字有效日记打卡后再打开外部目录");return;}
                try{Process.Start(new ProcessStartInfo(db.Root){UseShellExecute=true});if(enforcedRun)ExitNow();}catch(Exception e){Problem(e);}
            },false,134),M(Cmd("导出备份",Backup,true,122),12)));

    }
    Button Switch(bool val,Action<bool> action){
        var btn=Btn(null,()=>{},35,78,r:17);
        Action refresh=()=>{
            btn.Background=B(val?"#FFE0E7":"#F6EEE7");btn.BorderBrush=B(val?"#F3A7B7":"#DECFC3");
            btn.Content=val?Row(T("开启",13,Rose,true),M(Dot("#E47D98",16),8)):Row(M(Dot("#BAA195",16),0,0,8),T("关闭",13,Sub,true));
        };
        refresh();
        btn.Click+=(s,e)=>{try{action(!val);val=!val;refresh();}catch(Exception ex){Problem(ex);}};
        return btn;
    }
    StackPanel Choices(int[] options,int value,Func<int,string> name,Action<int> action){
        var p=Row();
        Action draw=null;
        draw=()=>{
            p.Children.Clear();
            foreach(int n in options){
                bool sel=n==value;
                Add(p,M(Btn(T(name(n),13,sel?Rose:Sub,true),()=>{try{action(n);value=n;draw();}catch(Exception ex){Problem(ex);}},35,72,sel?Blush:"#FFFBF7",sel?"#EEA5B2":BorderColor),5));
            }
        };
        draw();return p;
    }
    async void Backup(){
        var dlg=new Microsoft.Win32.SaveFileDialog{Title="导出本本与照片",FileName="健康自律日记本-"+DateTime.Now.ToString("yyyyMMdd-HHmm")+".zip",Filter="ZIP 备份|*.zip"};
        if(dlg.ShowDialog(this)!=true)return;
        string path=dlg.FileName;layout.IsEnabled=false;Message("正在打包本本和照片…");
        try{await System.Threading.Tasks.Task.Run(()=>db.Backup(path));Message("备份已导出到 "+path);}
        catch(Exception e){Problem(e);}finally{if(!Showing)layout.IsEnabled=true;}
    }
}
}
