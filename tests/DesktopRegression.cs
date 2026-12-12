using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Orbit;

// Exercise the shipping WPF tree with a temporary library and no feed requests.
// Test realized row counts rather than a timing threshold tied to one computer.
static class DesktopRegression {
    const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly;
    static Window window;
    static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
    static object Field(string key){return window.GetType().GetField(key,Flags).GetValue(window);}
    static object Call(string name,params object[] args){return window.GetType().GetMethod(name,Flags).Invoke(window,args);}
    static IEnumerable<T> Find<T>(DependencyObject root) where T:DependencyObject {
        if(root is T)yield return (T)root;
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
            foreach(var match in Find<T>(VisualTreeHelper.GetChild(root,i)))yield return match;
    }
    static List<T> Body<T>() where T:DependencyObject {
        window.UpdateLayout();return Find<T>((DependencyObject)Field("body")).ToList();
    }
    static Button Button(string text){return Body<Button>().First(b=>AutomationProperties.GetName(b)==text);}
    static void Click(string text){
        var button=Button(text);
        Check(button.IsEnabled,"Disabled "+text);
        button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
    }
    static async Task Idle(){
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        window.UpdateLayout();
    }
    static async Task CheckPages(){
        Call("Navigate","跨学科同步");
        await Idle();
        var all=((SubjectSharing)Field("sharing")).Connections.OrderBy(c=>c.Kind).ToList();
        Check(all.Count>16,"Missing built-in connections");
        for(int start=0;start<all.Count;start+=8){
            var page=all.Skip(start).Take(8).ToList();
            var labels=Body<Button>().Select(AutomationProperties.GetName).ToList();
            Check(labels.Count(n=>n=="停用此方向")==page.Count,"Only the current page may have cards");
            var names=labels.Where(n=>n.EndsWith("  ↗",StringComparison.Ordinal)).ToList();
            var topics=page.SelectMany(c=>c.Inputs.Concat(new[]{c.Target})).ToList();
            Check(names.Count==topics.Count&&topics.Select((t,i)=>names[i].StartsWith(t.Name+"   ·   ",StringComparison.Ordinal)).All(v=>v),
                "Wrong connection order at "+start);
            Check(Button("← 上一页").IsEnabled==(start>0),"Previous button");
            Check(Button("下一页 →").IsEnabled==(start+8<all.Count),"Next button");
            if(start+8<all.Count)Click("下一页 →");
        }
        var query=Body<TextBox>().Single();
        query.Text="invalid";query.Text=all.Last().Target.Id;
        await Idle();
        Check(Body<Button>().Any(b=>AutomationProperties.GetName(b).StartsWith(all.Last().Target.Name+"   ·   ")),"Search outside first page");
        Check(!Button("← 上一页").IsEnabled,"Reset page on query");
        query.Text="no-match-132";
        await Idle();
        Check(!Body<Button>().Any(b=>AutomationProperties.GetName(b)=="停用此方向"),"Empty search");
        query.Text="";
        Body<ComboBox>()[1].SelectedIndex=4;
        await Idle();
        Check(!Body<Button>().Any(b=>AutomationProperties.GetName(b)=="停用此方向"),"Latest filter wins");
        Body<ComboBox>()[1].SelectedIndex=0;
        Click("下一页 →");Click("停用此方向");
        for(int n=0;n<500&&(bool)Field("writing");n++)await Task.Delay(10);
        await Idle();
        Check(Button("← 上一页").IsEnabled&&Button("启用此方向").IsEnabled,"Keep page after an edit");
        Check(((SubjectSharing)Field("sharing")).Connections.Single(c=>c.Disabled).Rule==all[8].Rule,"Wrong rule saved");
        Console.WriteLine("PASS "+all.Count+" connections, all pages, search, filters and direction toggles.");
    }
    static async Task CheckSaves(string file){
        Action<string> fail=text=>{throw new Exception(text);};
        using(var gate=new ManualResetEventSlim()){
            var pending=(Task<bool>)Call("WriteLocalAsync",window,(Action)(()=>{if(!gate.Wait(5000))throw new TimeoutException();}),fail);
            try{
                await Idle();
                Check(!pending.IsCompleted&&!((UIElement)window.Content).IsEnabled,"Editor must wait for the worker");
                var duplicate=(Task<bool>)Call("WriteLocalAsync",window,(Action)(()=>{throw new Exception("Concurrent write");}),fail);
                Check(!await duplicate,"Duplicate save");
                window.Close();
                Check(window.IsVisible,"Do not close during replacement");
            }finally{gate.Set();}
            Check(await pending&&((UIElement)window.Content).IsEnabled,"Re-enable the editor");
        }
        var profile=(Model)window.GetType().GetProperty("M",Flags).GetValue(window,null);
        Action<Library> change=l=>l.Entries.Add(new Entry{Title="唯一记录",Total=30,Page=10,State=1});
        using(var blocked=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.None)){
            Check(!await (Task<bool>)Call("CommitAsync",change,"failed",null),"Failed write must not commit");
        }
        Check(profile.Data.Entries.Count==0&&Repository.Load(file).Entries.Count==0,"Rollback in memory and on disk");
        Check(await (Task<bool>)Call("CommitAsync",change,"saved",null),"Retry");
        Check(Repository.Load(file).Entries.Single().Page==10&&Repository.Load(file+".bak").Entries.Count==0,"Backup and retry");
        Console.WriteLine("PASS responsive dispatcher, duplicate and close guards, failed write, retry and backup.");
    }
    [STAThread] static int Main(){
        var folder=Path.Combine(Path.GetTempPath(),"OrbitAtlas-ui-"+Guid.NewGuid().ToString("N"));
        try{
            var file=Path.Combine(folder,"library.xml");
            Repository.Save(new Library(),file);
            var assembly=typeof(Model).Assembly;
            var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            assembly.GetType("Orbit.Program").GetMethod("Theme",Flags).Invoke(null,new object[]{app});
            window=(Window)Activator.CreateInstance(assembly.GetType("Orbit.MainWindow"),Flags,null,new object[]{folder,false},null);
            window.Opacity=0;window.ShowActivated=false;window.ShowInTaskbar=false;
            app.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(async ()=>{
                try{await CheckPages();await CheckSaves(file);app.Shutdown(0);}
                catch(Exception error){Console.Error.WriteLine(error);app.Shutdown(1);}
            }));
            return app.Run(window);
        }finally{
            foreach(var name in new[]{"library.xml","library.xml.bak","cross-subject.xml","cross-subject.xml.bak"})
                File.Delete(Path.Combine(folder,name));
            if(Directory.Exists(folder))Directory.Delete(folder,false);
        }
    }
}
