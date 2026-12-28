using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Threading;

static class Smoke{
    static Type type;
    static Window win;
    static object Field(string name){return type.GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(win);}
    static object Call(string name,params object[] args){return type.GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.DeclaredOnly).Invoke(win,args);}
    static void Verify(bool b,string name){if(!b)throw new Exception(name);Console.WriteLine("PASS "+name);}
    [STAThread] public static int Main(string[] args){
        try{
            var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            var file=Path.GetFullPath(args[0]);
            var exe=Assembly.LoadFrom(file);
            type=exe.GetType("HealthyDiary.Main",true);
            var root=Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),"Smoke-"+Guid.NewGuid().ToString("N"));
            win=(Window)Activator.CreateInstance(type,root);
            var helper=new WindowInteropHelper(win);
            Verify(helper.EnsureHandle()!=IntPtr.Zero,"native handle created from release exe");
            using(var ic=System.Drawing.Icon.ExtractAssociatedIcon(file)){Verify(ic!=null&&ic.Width>0,"icon");}
            Call("ApplyOpeningPreference");
            Verify(!(bool)Field("focus"),"normal desktop launch");
            Action options=()=>{
                var menu=(Button)Field("optionsButton");
                menu.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Verify(((Grid)Field("modal")).Visibility==Visibility.Visible&&helper.Handle!=IntPtr.Zero,"options opened, window alive");
                Call("Dismiss");
            };
            options();
            var db=Field("db");var prefs=db.GetType().GetField("Options").GetValue(db);
            prefs.GetType().GetField("FocusOnOpen").SetValue(prefs,true);
            Call("ApplyOpeningPreference");
            Verify((bool)Field("openingFocus")&&(bool)Field("focus"),"opt-in writing mode");
            options();
            ((TextBox)Field("body")).Text="只写几个字";
            var frame=new DispatcherFrame();
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(930)};
            timer.Tick+=(s,e)=>{timer.Stop();frame.Continue=false;};
            timer.Start();Dispatcher.PushFrame(frame);
            Verify(Directory.GetFiles(Path.Combine(root,"Drafts")).Length==1,"timed draft saved");
            options();
            win.Close();
            Verify(((Grid)Field("modal")).Visibility==Visibility.Visible&&helper.Handle!=IntPtr.Zero,"unfinished close blocked");
            Call("Dismiss");
            ((TextBox)Field("body")).Text=new string('哈',110);
            win.Close();
            Verify(((Grid)Field("modal")).Visibility==Visibility.Visible&&helper.Handle!=IntPtr.Zero,"slacking repeated chars blocked from closing");
            Call("Dismiss");
            ((TextBox)Field("titleBox")).Text="强制关闭 ";
            ((Button)Field("saveBtn")).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Verify(helper.Handle!=IntPtr.Zero,"trailing space in title does not trigger emergency close");
            ((TextBox)Field("titleBox")).Text="";
            string img;
            if(args.Length>=2){img=Path.GetFullPath(args[1]);}
            else{
                img=Path.Combine(root,"smoke-sample.png");
                Directory.CreateDirectory(root);
                using(var bmp=new System.Drawing.Bitmap(64,64)){
                    using(var gr=System.Drawing.Graphics.FromImage(bmp))gr.Clear(System.Drawing.Color.LightPink);
                    bmp.Save(img,System.Drawing.Imaging.ImageFormat.Png);
                }
            }
            Call("ImportImages",(object)new string[]{img});
            Verify(Directory.GetFiles(Path.Combine(root,"Photos")).Length==1,"sample image imported");
            ((TextBox)Field("body")).Text=new string(Enumerable.Range(0,100).Select(i=>(char)(0x4e00+i)).ToArray());
            var save=(Button)Field("saveBtn");save.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Verify(!(bool)Field("focus")&&Directory.GetFiles(Path.Combine(root,"Entries")).Length==1,"100 valid characters saved and focus exited");
            options();
            win.Close();Verify(helper.Handle==IntPtr.Zero,"normal close after saving");
            var win2=(Window)Activator.CreateInstance(type,root);
            var helper2=new WindowInteropHelper(win2);
            Verify(helper2.EnsureHandle()!=IntPtr.Zero,"second launch on same day handle created");
            win2.Close();
            Verify(helper2.Handle==IntPtr.Zero,"second launch on same day closes immediately without rewriting");
            var root3=Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),"Smoke-"+Guid.NewGuid().ToString("N"));
            var win3=(Window)Activator.CreateInstance(type,root3);
            var helper3=new WindowInteropHelper(win3);
            Verify(helper3.EnsureHandle()!=IntPtr.Zero,"third window created for exact title close check");
            ((TextBox)type.GetField("titleBox",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(win3)).Text="强制关闭";
            ((Button)type.GetField("saveBtn",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(win3)).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Verify(helper3.Handle==IntPtr.Zero,"exact title save closes immediately");
            var root4=Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),"Smoke-"+Guid.NewGuid().ToString("N"));
            type.GetMethod("EnsureAutoStart",BindingFlags.Public|BindingFlags.Static).Invoke(null,new object[]{file,root4,"HealthyDisciplineDiary_TestRun"});
            Verify(Directory.Exists(Path.Combine(root4,"Runtime")),"runtime copy provisioned before uninstall check");
            var win4=(Window)Activator.CreateInstance(type,root4);
            var helper4=new WindowInteropHelper(win4);
            Verify(helper4.EnsureHandle()!=IntPtr.Zero,"fourth window created for uninstall check");
            ((TextBox)type.GetField("titleBox",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(win4)).Text="强制卸载 ";
            ((Button)type.GetField("saveBtn",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(win4)).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Verify(helper4.Handle!=IntPtr.Zero&&Directory.Exists(Path.Combine(root4,"Runtime")),"trailing space does not trigger uninstall");
            ((TextBox)type.GetField("titleBox",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(win4)).Text="强制卸载";
            ((Button)type.GetField("saveBtn",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(win4)).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Verify(helper4.Handle==IntPtr.Zero&&!Directory.Exists(Path.Combine(root4,"Runtime")),"exact uninstall clears runtime copy and closes immediately");
            app.Shutdown();return 0;
        }catch(Exception ex){Console.WriteLine(ex);return 1;}
    }
}
