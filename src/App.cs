using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Threading;

namespace Orbit {
internal static class Program {
    internal static void Theme(Application app){
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("theme"))
            app.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(stream));
    }
    [STAThread] public static void Main(){
        bool owner;
        using(var mutex=new Mutex(true,@"Local\SCIpower.Orbit.Desktop",out owner)){
            if(!owner){MessageBox.Show("星序已在运行，可以从任务栏返回学习工作台。","星序");return;}
            try {var app=new Application();Theme(app);app.Run(new MainWindow(Repository.Folder));}
            catch(Exception ex){MessageBox.Show("无法打开学习工作台。\n"+ex.GetBaseException().Message+"\n\n数据目录  "+Repository.Folder,"星序",MessageBoxButton.OK,MessageBoxImage.Error);}
        }
    }
}
internal class Profile {
    public string Path;
    public Model M;
}
internal partial class MainWindow:Window {
    readonly string dataDir;
    readonly string chartDir;
    readonly List<Profile> profiles=new List<Profile>();
    Profile subject;
    internal Model M {get{return subject.M;}}
    string page="模板库";
    readonly string[] pages={"已学习","未学习","正在学习","路线图","能力评估","知识点"};
    readonly string[] symbols={"\uE8F1","\uE8B7","\uE768","\uE8D4","\uE9F9","\uE82D"};
    Grid shell;StackPanel side,body;Grid top;ScrollViewer scroller;Border note;ColumnDefinition sideWidth;
    DispatcherTimer toastTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(7)};
    bool poolMode;
    string selectedTopic,selectedArea,librarySearch="",libraryCategory="全部分类",libraryOrder="难度从低到高",poolSearch="",poolArea="全部维度",treeSearch="";
    int poolPage,levelFilter;
    public MainWindow(string directory):this(directory,true){}
    internal MainWindow(string directory,bool autoRefresh){
        dataDir=directory;Directory.CreateDirectory(directory);
        string pictures=Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        chartDir=Path.Combine(string.IsNullOrWhiteSpace(pictures)?directory:pictures,"星序图表");
        string primary=Path.Combine(directory,"library.xml");
        foreach(string path in new[]{primary}.Concat(Directory.GetFiles(directory,"subject-*.xml").OrderBy(p=>p))){
            try {profiles.Add(new Profile{Path=path,M=new Model(Repository.Load(path))});}
            catch(Exception ex){throw new InvalidDataException("读取 "+Path.GetFileName(path)+" 失败。可检查同目录的 .bak 备份。\n"+ex.Message,ex);}
        }
        subject=profiles[0];InitializeFrontier(autoRefresh);Title="星序 · 科学学习工作台  "+ReleaseInfo.Tag;
        U.SetWindow(this,1240,820,770,525);
        shell=new Grid{Background=U.B(U.Bg)};sideWidth=new ColumnDefinition{Width=new GridLength(203)};
        shell.ColumnDefinitions.Add(sideWidth);shell.ColumnDefinitions.Add(new ColumnDefinition());
        var left=new DockPanel{Background=U.B(U.Side)};
        var footer=U.Col(U.Line(),U.Margin(U.Flat("来源与评分口径",Sources),0,10,0,2),
            U.Flat("打开本地数据目录",()=>OpenPath(dataDir)),U.Flat("GitHub 更新  ·  "+ReleaseInfo.Tag,Updates,U.Aqua));
        DockPanel.SetDock(footer,Dock.Bottom);left.Children.Add(U.Margin(footer,15,8,15,17));
        side=new StackPanel();left.Children.Add(new ScrollViewer{Content=side,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        shell.Children.Add(new Border{Child=left,BorderThickness=new Thickness(0,0,1,0),BorderBrush=U.B(U.Edge)});
        var main=new DockPanel();
        top=new Grid{Height=55};var topBorder=new Border{Child=top,BorderBrush=U.B(U.Edge),BorderThickness=new Thickness(0,0,0,1),Padding=new Thickness(27,0,27,0)};
        DockPanel.SetDock(topBorder,Dock.Top);main.Children.Add(topBorder);
        body=new StackPanel();scroller=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        main.Children.Add(scroller);Grid.SetColumn(main,1);shell.Children.Add(main);
        note=new Border{Visibility=Visibility.Collapsed,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom,
            Background=U.B("#244248"),BorderBrush=U.B("#709BA2"),BorderThickness=new Thickness(1),Padding=new Thickness(15,8,15,8),CornerRadius=new CornerRadius(7),Margin=new Thickness(16)};
        Grid.SetColumn(note,1);shell.Children.Add(note);toastTimer.Tick+=(s,e)=>{note.Visibility=Visibility.Collapsed;toastTimer.Stop();};
        Content=shell;SizeChanged+=(s,e)=>Resize();PreviewKeyDown+=BackKey;Resize();Render();
    }
    void Resize(){double w=ActualWidth>0?ActualWidth:Width;sideWidth.Width=new GridLength(w<1000?155:203);
        double gap=w<1000?20:32;body.Margin=new Thickness(gap,24,gap,28);}
    void Toast(string message,Action action=null){
        var label=U.T(message,12,U.Ink);note.Child=action==null?(UIElement)label:U.End(label,U.Margin(U.Flat("打开位置",action,U.Mint),12,0,0,0));
        note.Visibility=Visibility.Visible;toastTimer.Stop();toastTimer.Start();
    }
    void OpenPath(string path){
        try{Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}
        catch(Exception ex){MessageBox.Show(this,ex.Message,"无法打开",MessageBoxButton.OK,MessageBoxImage.Information);}
    }
    internal void Navigate(string name){
        if(page!=name)Remember();
        NavigateCore(name);
    }
    void NavigateCore(string name){
        page=name;librarySearch="";libraryCategory="全部分类";levelFilter=0;libraryOrder=name=="已学习"?"按分类":"难度从低到高";
        poolMode=false;poolPage=0;poolSearch="";poolArea="全部维度";treeSearch="";
        note.Visibility=Visibility.Collapsed;Render();scroller.ScrollToTop();
    }
    void OpenSubject(Profile p,string tab="正在学习"){
        Remember();subject=p;mapArea=mapBranch=selectedTopic=selectedArea=null;roadTab=2;mapZoom=1;mapFitAll=false;mapBack=null;routeArea=null;routeLayer=-1;routeOverview=true;routeAllLinks=false;routeSupport=true;ResetCatalog();NavigateCore(tab);
    }
    bool Commit(Action<Library> change,string message){
        try {
            var next=M.Data.Copy();change(next);M.KeepReferencedPapers(next);var candidate=new Model(next,frontierTopics);
            Repository.Save(next,subject.Path);subject.M=candidate;
        } catch(Exception ex){MessageBox.Show(this,"无法保存本次修改。\n"+ex.Message,"本地存储",MessageBoxButton.OK,MessageBoxImage.Error);return false;}
        Render();Toast(message);return true;
    }
    Button Nav(string text,string glyph,Action go,bool active=false,string count=null){
        string color=active?U.Mint:U.Soft;
        var wrap=new DockPanel();
        if(count!=null){var n=U.Number(count,13,active?U.Mint:U.Muted);DockPanel.SetDock(n,Dock.Right);wrap.Children.Add(n);}
        var icon=U.Margin(U.Icon(glyph,16,color),0,0,11,0);DockPanel.SetDock(icon,Dock.Left);wrap.Children.Add(icon);
        wrap.Children.Add(U.T(text=="计算机科学与人工智能"?"计算机科学\n与人工智能":text,13,color,active));
        var b=U.Button(text,go);b.Content=wrap;b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        b.Background=active?U.B("#213A3E"):Brushes.Transparent;b.BorderBrush=active?U.B("#345358"):Brushes.Transparent;
        b.Padding=new Thickness(12,10,12,10);return U.Margin(b,0,1,0,1);
    }
    void Render(){
        currentMap=currentRoute=null;refreshFeedLabel=null;side.Children.Clear();body.Children.Clear();top.Children.Clear();
        var brand=U.Row(new OrbitMark(),U.Margin(U.Col(U.T("星序",23,U.Ink,true),U.Number("ORBIT ATLAS",10,U.Muted)),11,0,0,0));
        side.Children.Add(U.Margin(brand,19,25,8,27));var nav=U.Col();nav.Margin=new Thickness(12,0,12,0);side.Children.Add(nav);
        nav.Children.Add(U.Margin(U.T("工作空间",11,U.Muted,true),12,0,0,7));
        nav.Children.Add(Nav("模板库","\uE80A",()=>Navigate("模板库"),page=="模板库"));
        if(page=="模板库"){
            nav.Children.Add(U.Margin(U.T("我的学科",11,U.Muted,true),12,23,0,7));
            foreach(var item in profiles){var capture=item;nav.Children.Add(Nav(item.M.Data.Name,"\uE81E",()=>OpenSubject(capture)));}
        } else {
            nav.Children.Add(U.Margin(U.T("学科模块",11,U.Muted,true),12,24,0,6));
            for(int i=0;i<pages.Length;i++){string name=pages[i];int state=Array.IndexOf(Model.States,name);
                nav.Children.Add(Nav(name,symbols[i],()=>Navigate(name),page==name,state<0?null:M.Data.Entries.Count(b=>b.State==state).ToString()));}
        }
        var crumbs=U.T(page=="模板库"?"个人工作空间    /    模板库":M.Data.Name+"    /    "+page,12,U.Soft);
        var back=U.Flat("← 返回",GoBack,U.Aqua);back.IsEnabled=backStack.Count>0;back.ToolTip="返回上一视图（Alt + ←）";
        top.Children.Add(U.End(U.Row(U.Margin(back,0,0,10,0),crumbs),U.Row(U.T("●",10,U.Mint),U.Margin(U.T("本地存储",11,U.Muted),7,0,0,0))));
        if(page=="模板库")Templates();
        else if(page=="路线图")Roadmap();
        else if(page=="能力评估")Assessment();
        else if(page=="知识点")CatalogPage();
        else LibraryPage(Array.IndexOf(Model.States,page));
        Motion.Arrive(body);
    }
    void Heading(string title,string intro,FrameworkElement action=null){
        var titleBlock=U.Col(U.T(title,29,U.Ink,true),U.Margin(U.T(intro,13,U.Soft),0,6,0,0));
        body.Children.Add(U.Margin(action==null?(FrameworkElement)titleBlock:U.End(titleBlock,U.Margin(action,12,0,0,0)),0,0,0,22));
    }
    void Templates(){
        Heading("选择学科模板","每个学科独立保存书目、知识路线和能力记录。");
        var primary=profiles[0];var atlas=primary.M;
        var hero=new Grid{Height=266,ClipToBounds=true};
        hero.SizeChanged+=(s,e)=>hero.Clip=new RectangleGeometry(new Rect(e.NewSize),8,8);
        hero.Background=new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#0D303C"),(Color)ColorConverter.ConvertFromString("#0E2D32"),0);
        hero.Children.Add(new AtlasArt{IsHitTestVisible=false});
        Motion.Scan(hero);
        var shade=new System.Windows.Shapes.Rectangle{IsHitTestVisible=false};
        var fade=new LinearGradientBrush();fade.StartPoint=new Point(0,0);fade.EndPoint=new Point(1,0);
        fade.GradientStops.Add(new GradientStop(U.B("#0B2934").Color,0));fade.GradientStops.Add(new GradientStop(Color.FromArgb(240,11,41,52),.34));fade.GradientStops.Add(new GradientStop(Color.FromArgb(0,11,41,52),.67));
        shade.Fill=fade;hero.Children.Add(shade);
        var enter=U.Button("打开学习模块",()=>OpenSubject(primary),true,"\uE76C");enter.HorizontalAlignment=HorizontalAlignment.Left;
        var heroContent=U.Col(U.Number("COMPUTER SCIENCE  /  AI",12,U.Mint),U.Margin(U.T("计算机科学\n与人工智能",32,U.Ink,true),0,9,0,7),
            U.T(atlas.Areas.Length+" 个维度   ·   "+atlas.Topics.Select(t=>t.Area+t.Branch).Distinct().Count()+" 个分支   ·   "+atlas.Topics.Count+" 个知识点",13,U.Soft),U.Margin(enter,0,18,0,0));
        heroContent.VerticalAlignment=VerticalAlignment.Center;heroContent.HorizontalAlignment=HorizontalAlignment.Left;heroContent.Margin=new Thickness(26,0,0,0);hero.Children.Add(heroContent);
        body.Children.Add(U.Card(hero,0,"#0B2934","#37565B",9));
        body.Children.Add(U.Margin(U.T("学习记录",17,U.Ink,true),0,23,0,11));
        var stats=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};string[] names={"已学习","正在学习","未学习"};string[] tones={U.Mint,U.Aqua,U.Gold};
        for(int i=0;i<3;i++){string name=names[i];int state=Array.IndexOf(Model.States,name);
            var b=U.Button(name,()=>OpenSubject(primary,name));b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Background=U.B(U.Surface);b.BorderBrush=U.B(U.Edge);
            b.Content=U.Col(U.End(U.T(name,13,U.Soft),U.Icon("\uE72A",12,U.Muted)),U.Margin(U.Number(atlas.Data.Entries.Count(x=>x.State==state).ToString("00"),29,tones[i]),0,9,0,0));
            b.Padding=new Thickness(15,12,15,12);stats.Children.Add(U.Margin(b,0,0,i==2?0:10,0));}
        body.Children.Add(stats);
        body.Children.Add(U.Margin(U.T("自定义学科",17,U.Ink,true),0,22,0,11));
        foreach(var custom in profiles.Skip(1)){var p=custom;body.Children.Add(U.Margin(U.Card(U.End(U.Col(U.T(p.M.Data.Name,16,U.Ink,true),U.T(p.M.Areas.Length+" 个维度  ·  "+p.M.Topics.Count+" 个知识点",12,U.Soft)),U.Button("进入学科",()=>OpenSubject(p))),15),0,0,0,8));}
        body.Children.Add(U.Card(U.End(U.Col(U.T("空白学科模板",15,U.Ink,true),U.Margin(U.T("自定义能力维度，再添加知识分支和验证任务。",12,U.Soft),0,4,0,0)),U.Button("创建学科",CreateProfile,false,"\uE710")),15));
    }
    void Export(string title,Func<Plot> create){
        try{string folder=chartDir;Directory.CreateDirectory(folder);
            string filename=title+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,4)+".svg";
            create().Save(Path.Combine(folder,filename));Toast("已导出 "+title+"  ·  "+folder,()=>OpenPath(folder));
        }catch(Exception ex){MessageBox.Show(this,"导出失败。\n"+ex.Message,"导出图表",MessageBoxButton.OK,MessageBoxImage.Error);}
    }
}
}
