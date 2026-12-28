using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Controls.Primitives;
using static HealthyDiary.Art;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;
namespace HealthyDiary {
public partial class Main{
    void DrawCalendar(){
        if(focus||cal==null)return;
        cal.Children.Clear();
        var g=Add(cal,M(GridOf("48 31 * 12 43"),17,15,17,5));
        var heading=Add(g,GridOf("*","* a"));
        Add(heading,Row(Art.Icon("calendar",22,Ink,"#FFDCDF"),M(T(month.ToString("yyyy 年 M 月"),18,Ink,true),9)));
        var arr=Add(heading,Row(),0,1);
        var prev=Add(arr,IBtn("left",()=>{month=month.AddMonths(-1);DrawCalendar();},"上个月",31,16));
        prev.IsEnabled=month.Year>1||month.Month>1;
        var nextMonth=Add(arr,IBtn("right",()=>{month=month.AddMonths(1);DrawCalendar();},"下个月",31,16));
        nextMonth.IsEnabled=month.Year<today.Year||month.Month<today.Month;
        var wd=Add(g,new UniformGrid{Columns=7,Rows=1},1);
        for(int i=0;i<7;i++)Add(wd,Align(T("一二三四五六日"[i].ToString(),13,i>=5?Rose:Sub,true)));
        int start=((int)month.DayOfWeek+6)%7,len=DateTime.DaysInMonth(month.Year,month.Month);
        int nr=Math.Max(5,(len+start+6)/7);
        var cells=Add(g,new UniformGrid{Rows=nr,Columns=7},2);
        for(int i=0;i<nr*7;i++){
            int n=i-start;
            if((month==DateTime.MinValue&&n<0)||(month.Year==9999&&month.Month==12&&n>=len)){Add(cells,new Border());continue;}
            DateTime d=month.AddDays(n);
            bool outside=n<0||n>=len,selected=d==onDay,isToday=d==today;
            var text=T(d.Day.ToString(),14.5,selected?"#773C49":outside||d>today?"#C2AEA3":isToday?Rose:Ink,selected||isToday);
            var item=GridOf();item.Width=28;item.Height=28;
            Add(item,Align(text));
            bool marked=db.Saved.ContainsKey(d),draft=db.Drafts.ContainsKey(d);
            if(marked||draft)Add(item,Align(Dot(marked?"#DF6C85":"#DEA44D",4.5),H.Center,V.Bottom));
            var btn=Btn(item,()=>OpenDay(d),32,32,selected?"#FFB7C7":"Transparent",isToday?"#E88C9E":null,"#FFDFE8",17,
                d.ToString("M 月 d 日")+(isToday?" · 今天":"")+(marked?" · 已打卡":"")+(draft?" · 有草稿":""));
            btn.IsEnabled=d<=today;
            Add(cells,new Viewbox{Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,Child=btn,Margin=new Thickness(1)});
        }
        Add(g,Dash(),3);
        int total=db.Saved.Keys.Count(d=>d.Year==month.Year&&d.Month==month.Month);
        var stats=Add(g,GridOf("*","* 1 *"),4);
        Add(stats,Align(Row(T("连续",13,Sub),M(T(db.Streak(today).ToString(),17,Rose,true),5,0,4),T("天",13,Sub))));
        Add(stats,new Border{Height=16,Background=B(BorderColor)},0,1);
        Add(stats,Align(Row(T("本月",13,Sub),M(T(total.ToString(),17,Rose,true),5,0,4),T("篇",13,Sub))),0,2);
    }
}
}
