using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static HealthyDiary.Art;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;
namespace HealthyDiary{
public partial class Main{
    Action<int> viewer;
    void ChooseImages(){
        var dlg=new Microsoft.Win32.OpenFileDialog{Title="把照片贴进日记",Multiselect=true,Filter="图片|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff"};
        if(dlg.ShowDialog(this)==true)ImportImages(dlg.FileNames);
    }
    void ImportImages(string[] files){
        if(files==null||files.Length==0)return;
        int success=0;string why="";
        foreach(string file in files){
            if(entry.Photos.Count>=24){why="每篇最多添加 24 张照片";break;}
            try{entry.Photos.Add(db.Import(file));success++;}catch(Exception ex){why=Path.GetFileName(file)+" · "+ex.Message;}
        }
        if(success>0)MediaChanged();
        if(why!="")Message("添加了 "+success+" 张，部分未导入。"+why);
    }
    void MediaChanged(){RefreshStickerMode(false);DrawAttachments();Changed();Flush(true);}
    void PastePicture(){
        if(entry.Photos.Count>=24){Message("每篇最多添加 24 张照片");return;}
        var b=Clipboard.GetImage();if(b!=null){entry.Photos.Add(db.Paste(b));MediaChanged();}
    }
    void PickSticker(){
        if(entry.Stickers.Count>=8){Message("每篇最多贴 8 张贴纸");return;}
        var g=new UniformGrid{Rows=4,Columns=6};
        for(int i=0;i<StickerCount;i++){
            int ix=i;
            Add(g,M(Btn(Img(Sticker(ix),79,70),()=>{
                Dismiss();
                double w=stickerSurface!=null&&stickerSurface.ActualWidth>160?stickerSurface.ActualWidth:(body!=null&&body.ActualWidth>160?body.ActualWidth:640);
                double top=stickerScroll!=null?stickerScroll.VerticalOffset:0;
                EnsureStickerLayoutList(w,top);
                int idx=entry.Stickers.Count;
                entry.Stickers.Add(ix);
                entry.StickerLayout.Add(new StickerPos{
                    X=Math.Round(Math.Max(16,w-StickerW-28-(idx%3)*34),1),
                    Y=Math.Round(Math.Max(4,top+10+(idx%4)*PaperLineH),1)
                });
                MediaChanged();
                Message("贴纸已放入正文，按住可自由拖动，文字会自动让路");
            },87,97,"White","#F5E4DA","#FFE6EE",14,"添加这张贴纸"),4,4,4,4));
        }
        ShowBox("挑一张简约贴纸",g,706);
    }
    FrameworkElement Thumbnail(string file,double w,double h,int dim=200){
        try{
            var pic=Library.Decode(db.PhotoPath(file),dim);
            return new Border{Width=w,Height=h,Background=new ImageBrush(pic){Stretch=Stretch.UniformToFill},CornerRadius=new CornerRadius(9)};
        }catch{return Align(T("图片丢失",12,Sub));}
    }
    int photoOffset=0;
    void DrawAttachments(){
        attachments.Children.Clear();
        int n=entry.Photos.Count;
        if(n==0){photoOffset=0;return;}
        const int max=7;
        photoOffset=Math.Min(Math.Max(0,n-max),Math.Max(0,photoOffset));
        var row=Add(attachments,M(Row(),0,0,0,9));
        if(n>max){
            var prev=Add(row,IBtn("left",()=>{photoOffset-=max;DrawAttachments();},"上一组",28,15));prev.IsEnabled=photoOffset>0;
        }
        for(int i=photoOffset;i<Math.Min(photoOffset+max,n);i++){
            int ix=i;
            var cell=Add(row,M(GridOf(),0,0,8,0));
            UIElement thumb=Thumbnail(entry.Photos[i],59,55);
            Add(cell,Btn(thumb,()=>View(entry.Photos.Select(s=>new Pic{Day=onDay,Name=s}).ToList(),ix),62,66,"White",BorderColor,tip:"查看大图"));
            Add(cell,M(Align(Btn(Art.Icon("close",11,Ink,null,2.5),()=>{
                entry.Photos.RemoveAt(ix);
                MediaChanged();
            },20,20,Paper,BorderColor,Blush,10,"移除"),H.Right,V.Top),0,-2,-3));
        }
        if(n>max){var nextBtn=Add(row,IBtn("right",()=>{photoOffset+=max;DrawAttachments();},"下一组",28,15));nextBtn.IsEnabled=photoOffset+max<n;}
    }
    class Pic{public string Name;public DateTime Day;}
    void View(List<Pic> list,int index){
        if(list.Count==0)return;
        var p=list[index];
        double w=Math.Min(shell.ActualWidth-90,975),h=Math.Min(shell.ActualHeight-265,645);
        var box=GridOf("* a","50 * 50");
        try{
            var im=Img(Library.Decode(db.PhotoPath(p.Name),2000),w-168,h);
            Add(box,im,0,1);
        }catch{Add(box,Align(T("照片文件已移走或无法读取")),0,1);}
        if(list.Count>1){
            Add(box,IBtn("left",()=>viewer(-1),"上一张",43,24));
            Add(box,IBtn("right",()=>viewer(1),"下一张",43,24),0,2);
        }
        Add(box,M(Align(Row(T((index+1)+" / "+list.Count,14,Sub,true),M(Cmd("打开当天日记",()=>{Dismiss();OpenDay(p.Day);},true,150),20))),0,18),1,1);
        ShowBox(p.Day.ToString("yyyy 年 M 月 d 日")+"  ·  照片",box,w,()=>viewer=null);
        viewer=(step)=>View(list,(index+step+list.Count)%list.Count);
    }
    Grid FullPage(string heading,string caption,out Grid head){
        var inner=M(GridOf("72 1 *"),32,14,32,22);
        var card=Add(page,Card(inner,true));
        head=Add(inner,GridOf("*","* a"));
        Add(head,Row(T(heading,23,Ink,true),M(T(caption,14,Sub),14,5)));
        Add(inner,Dash(),1);return inner;
    }
    UIElement EmptyPage(string title,string subtitle){
        return Align(Col(Align(Img(Mascot(),285,125)),M(Align(T(title,20,Ink,true)),0,24),M(Align(T(subtitle,15,Sub)),0,12),M(Align(Cmd("去写今天",()=>OpenDay(DateTime.Today),true,142)),0,25)));
    }
    void Album(){
        var photos=db.Days.SelectMany(d=>db.Get(d).Photos.Select(n=>new Pic{Name=n,Day=d})).ToList();
        Grid head;var inner=FullPage("照片相册","共 "+photos.Count+" 张照片",out head);
        if(photos.Count==0){Add(inner,EmptyPage("第一张照片会是什么呢？","在日记里点「添加图片」，也可以直接拖入照片。"),2);return;}
        var wp=new UniformGrid{Columns=5,VerticalAlignment=V.Top};
        var scroll=Add(inner,Scroll(M(wp,0,16)),2);
        int loaded=0;
        Action more=()=>{
            int end=Math.Min(loaded+30,photos.Count);
            for(;loaded<end;loaded++){
                int ix=loaded;var item=photos[ix];
                var frame=Col(Thumbnail(item.Name,152,118,340),M(Align(T(item.Day.ToString("yyyy.MM.dd"),13,Sub,true)),0,7));
                Add(wp,M(Btn(frame,()=>View(photos,ix),165,double.NaN,"#FFFDFA",BorderColor),5,5,5,5));
            }
        };more();scroll.ScrollChanged+=(s,e)=>{if(scroll.ScrollableHeight-scroll.VerticalOffset<75&&loaded<photos.Count)more();};
    }
}
}
