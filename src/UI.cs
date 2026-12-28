using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Shapes;
using System.Windows.Markup;
using static HealthyDiary.Art;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;
namespace HealthyDiary {
public partial class Main : Window {
    const string Ink="#684633",Sub="#957462",Light="#AE9284",Rose="#BE506B",Blush="#FFE4EB",BorderColor="#EFD7C9",Paper="#FFFEFA";
    static Thickness Pad(double x,double y=0){return new Thickness(x,y,x,y);}
    static T M<T>(T o,double l,double t=0,double r=0,double b=0) where T:FrameworkElement {o.Margin=new Thickness(l,t,r,b);return o;}
    static T Align<T>(T o,H h=H.Center,V v=V.Center) where T:FrameworkElement{o.HorizontalAlignment=h;o.VerticalAlignment=v;return o;}
    static T Add<T>(Panel p,T el,int row=0,int col=0)where T:UIElement{Grid.SetRow(el,row);Grid.SetColumn(el,col);p.Children.Add(el);return el;}
    static Grid GridOf(string rows="*",string cols="*"){
        var g=new Grid();
        Func<string,GridLength> len=s=>s=="a"?GridLength.Auto:s.EndsWith("*")?new GridLength(s=="*"?1:double.Parse(s.TrimEnd('*'),System.Globalization.CultureInfo.InvariantCulture),GridUnitType.Star):new GridLength(int.Parse(s));
        foreach(var n in rows.Split(' '))g.RowDefinitions.Add(new RowDefinition{Height=len(n)});
        foreach(var n in cols.Split(' '))g.ColumnDefinitions.Add(new ColumnDefinition{Width=len(n)});
        return g;
    }
    static StackPanel Row(params UIElement[] items){
        var p=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=V.Center};
        foreach(var item in items)p.Children.Add(item);return p;
    }
    static StackPanel Col(params UIElement[] items){
        var p=new StackPanel();foreach(var item in items)p.Children.Add(item);return p;
    }
    static TextBlock T(string s,double size=15,string color=Ink,bool bold=false){
        return new TextBlock{Text=s,FontSize=size,Foreground=B(color),FontWeight=bold?FontWeights.Bold:FontWeights.Normal,VerticalAlignment=V.Center,TextTrimming=TextTrimming.CharacterEllipsis};
    }
    static TextBlock Para(string s,double size=14,string color=Sub){
        var t=T(s,size,color);t.TextWrapping=TextWrapping.Wrap;t.LineHeight=size*1.75;t.TextTrimming=TextTrimming.None;return t;
    }
    static Border Box(UIElement el,string fill=null,double radius=0,string edge=null,double width=1){
        return new Border{Child=el,CornerRadius=new CornerRadius(radius),BorderBrush=B(edge),BorderThickness=new Thickness(edge==null?0:width),Background=B(fill)};
    }
    static Border Badge(string text,string bg=Blush,string fg=Rose,int sz=13){
        var b=Box(T(text,sz,fg,true),bg,10);b.Padding=Pad(10,4);b.VerticalAlignment=V.Center;return b;
    }
    static Border Tape(double width=87,double angle=-6){
        var b=Box(null,null,2,"#24D4A582");b.Width=width;b.Height=21;b.Background=Pattern(2);b.Opacity=.93;
        b.RenderTransformOrigin=new Point(.5,.5);b.RenderTransform=new RotateTransform(angle);
        b.IsHitTestVisible=false;return b;
    }
    static Grid Card(UIElement inner,bool tape=false,string bg=Paper){
        var g=GridOf();
        var shadow=Add(g,M(Box(null,"#EFD9D1",23),1,4,0,-4));
        shadow.Effect=new DropShadowEffect{BlurRadius=14,ShadowDepth=3,Color=Color.FromRgb(178,112,95),Opacity=.10};
        Add(g,Box(inner,bg,23,BorderColor,1.6));
        if(tape)Add(g,M(Align(Tape(),H.Center,V.Top),0,-11));
        return g;
    }
    static Rectangle Dash(string c="#EAD8CB"){
        return new Rectangle{Height=1,StrokeThickness=1.3,Stroke=B(c),StrokeDashArray=new DoubleCollection{4,4},VerticalAlignment=V.Center};
    }
    static Border Sep(){return M(new Border{Width=1,Height=21,Background=B("#EED9CD")},10,0,10);}
    const string X="<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'><Border x:Name='b' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='RADIUS' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='HOVER'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.68'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.43'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#D36B85'/></Trigger></ControlTemplate.Triggers></ControlTemplate>";
    static System.Collections.Generic.Dictionary<string,ControlTemplate> templates=new System.Collections.Generic.Dictionary<string,ControlTemplate>();
    static Button Btn(UIElement el,Action click,double height=38,double width=double.NaN,string bg="Transparent",string edge=null,string hover="#FFEBEF",int r=12,string tip=null){
        var k=r+"-"+hover;
        if(!templates.ContainsKey(k))templates[k]=(ControlTemplate)XamlReader.Parse(X.Replace("RADIUS",r.ToString()).Replace("HOVER",hover));
        var b=new Button{Content=el,Height=height,Width=width,Template=templates[k],Background=B(bg),BorderBrush=B(edge??"Transparent"),BorderThickness=new Thickness(1.3),Cursor=Cursors.Hand,VerticalContentAlignment=V.Center,HorizontalContentAlignment=H.Center,ToolTip=tip,Padding=new Thickness(0)};
        if(tip!=null)System.Windows.Automation.AutomationProperties.SetName(b,tip);
        b.Click+=(s,e)=>click();return b;
    }
    static Button IBtn(string icon,Action click,string tip,double size=34,double ic=17){
        return Btn(Icon(icon,ic,Sub),click,size,size,tip:tip);
    }
    static StackPanel Label(string icon,string title,string color=Ink,int size=15,string fill=null){
        return Row(Icon(icon,size+4,color,fill),M(T(title,size,color,true),7));
    }
    static Button Cmd(string label,Action click,bool primary=false,double width=118,int height=42){
        return Btn(T(label,15,primary?"#75374A":Ink,true),click,height,width,primary?"#FFAFBE":"#FFFDF8",primary?"#E58C9E":BorderColor,primary?"#FF9FB3":"#FFEEEE",14);
    }
    static ScrollViewer Scroll(UIElement el){
        var s=new ScrollViewer{Content=el,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Focusable=false};
        return s;
    }
    static TextBox Field(int size=16,bool bold=false){
        var x=new TextBox{Foreground=B(Ink),Background=Brushes.Transparent,BorderThickness=new Thickness(0),Padding=new Thickness(0),FontSize=size,FontWeight=bold?FontWeights.Bold:FontWeights.Normal,CaretBrush=B(Rose),SelectionBrush=B("#FFB2CA"),SelectionOpacity=.6,VerticalContentAlignment=V.Center,FontFamily=new FontFamily("Microsoft YaHei UI")};
        return x;
    }
    static Grid Hint(TextBox box,string hint,int size,bool bold=false,bool multi=false){
        var grid=GridOf();var t=Add(grid,M(T(hint,size,"#B59E91",bold),2));
        if(multi){t.VerticalAlignment=V.Top;t.LineHeight=36;t.LineStackingStrategy=LineStackingStrategy.BlockLineHeight;t.TextWrapping=TextWrapping.Wrap;}
        t.IsHitTestVisible=false;
        Action refresh=()=>t.Visibility=box.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
        box.TextChanged+=(s,e)=>refresh();refresh();Add(grid,box);return grid;
    }
    static Border Dot(string c,double n=8){return new Border{Width=n,Height=n,CornerRadius=new CornerRadius(n),Background=B(c)};}
    static Border Titled(UIElement content){return new Border{BorderThickness=new Thickness(1.2),BorderBrush=B(BorderColor),CornerRadius=new CornerRadius(14),Padding=Pad(14,9),Background=B(Paper),Child=content};}
    Grid modal, top, page, shell, layout;
    Border toast;
    TextBlock toastText;
    System.Windows.Threading.DispatcherTimer toastClock;
    Action onDismiss;
    bool Showing {get{return modal.Visibility==Visibility.Visible;}}
    void Message(string text){
        toastText.Text=text;toast.Visibility=Visibility.Visible;toastClock.Stop();toastClock.Start();
    }
    void Dismiss(){
        modal.Children.Clear();modal.Visibility=Visibility.Collapsed;layout.IsEnabled=true;
        var a=onDismiss;onDismiss=null;if(a!=null)a();
    }
    void ShowBox(string title,FrameworkElement content,double width=462,Action onClose=null){
        if(Showing)Dismiss();onDismiss=onClose;
        var grid=GridOf("46 *");
        Add(grid,T(title,20,Ink,true));var close=Add(grid,Align(IBtn("close",Dismiss,"关闭"),H.Right));
        Add(grid,M(content,0,9,0,0),1);
        var outer=Box(M(grid,24,15,24,24),Paper,23,BorderColor,2);
        outer.Width=width;outer.MaxHeight=Math.Max(530,shell.ActualHeight-62);outer.VerticalAlignment=V.Center;outer.HorizontalAlignment=H.Center;
        modal.Children.Add(outer);modal.Visibility=Visibility.Visible;layout.IsEnabled=false;close.Focus();
    }
    void Confirm(string title,string note,string yes,Action accept){
        ShowBox(title,Col(Para(note,15),M(Align(Row(Cmd("取消",Dismiss),M(Cmd(yes,()=>{Dismiss();accept();},true,135),12)),H.Right),0,24)));
    }
    void Problem(Exception ex){
        ShowBox("这一步没能完成",Col(Para(ex.Message+"\n请检查文件位置和可用空间后重试。",15),M(Align(Cmd("知道了",Dismiss,true),H.Right),0,22)));
    }
}
}
