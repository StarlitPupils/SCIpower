using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Orbit {
internal sealed class CatalogFilter {
    public string Query="",Area="",Stage="",Order="难度从低到高";
    public int Page;
    public bool PapersOnly;
    public CatalogFilter Copy(){return (CatalogFilter)MemberwiseClone();}
}
internal partial class MainWindow {
    CatalogFilter catalogView=new CatalogFilter();
    FrontierSnapshot bulletin=new FrontierSnapshot(),pendingBulletin;
    List<Topic> frontierTopics=new List<Topic>();
    bool fetching,closed;
    string feedProblem;
    Action refreshFeedLabel;
    DispatcherTimer feedTimer;
    void ResetCatalog(){catalogView=new CatalogFilter();}
    string FeedPath {get{return Path.Combine(dataDir,"frontier.xml");}}
    void InitializeFrontier(bool autoRefresh){
        bulletin=Frontier.Load(FeedPath);SetFrontierModel(bulletin);
        feedTimer=new DispatcherTimer{Interval=TimeSpan.FromMinutes(15)};
        feedTimer.Tick+=async(s,e)=>await RefreshFrontier(false);
        if(autoRefresh)Loaded+=async(s,e)=>{feedTimer.Start();await RefreshFrontier(false);};
        Activated+=(s,e)=>Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(ApplyPendingFrontier));
        Closed+=(s,e)=>{closed=true;feedTimer.Stop();};
    }
    void SetFrontierModel(FrontierSnapshot next){
        var primary=profiles[0];
        frontierTopics=Frontier.Topics(next,primary.M).ToList();
        primary.M=new Model(primary.M.Data,frontierTopics);
    }
    void ApplyPendingFrontier(){
        if(closed||pendingBulletin==null||OwnedWindows.OfType<Window>().Any(w=>w.IsVisible))return;
        var next=pendingBulletin;pendingBulletin=null;
        bool changed=!bulletin.Items.Select(Fingerprint).SequenceEqual(next.Items.Select(Fingerprint));
        bulletin=next;
        if(changed){
            SetFrontierModel(next);
            if(page=="模板库"||!M.Data.Custom && (page=="路线图"||page=="知识点"||page=="能力评估"||page=="未学习"&&poolMode))Render();
        }
        if(refreshFeedLabel!=null)refreshFeedLabel();
    }
    static string Fingerprint(Paper p){return p.Number+"|"+p.Version+"|"+p.Title+"|"+p.Category+"|"+p.DateUtc.Ticks;}
    async Task RefreshFrontier(bool manual){
        if(closed||fetching||!manual&&DateTime.UtcNow-bulletin.CheckedUtc<TimeSpan.FromMinutes(15))return;
        fetching=true;feedProblem=null;if(refreshFeedLabel!=null)refreshFeedLabel();
        try{
            var next=await Frontier.Fetch(bulletin);
            if(closed)return;
            Frontier.Save(FeedPath,next);pendingBulletin=next;ApplyPendingFrontier();
        }catch(Exception ex){feedProblem=ex.GetBaseException().Message;}
        finally{fetching=false;if(!closed&&refreshFeedLabel!=null)refreshFeedLabel();}
    }
    void CatalogPage(){
        Heading("知识点","按专业维度、研修阶段和难度查看知识点，打开条目可核对先修和验证任务。",U.Button("添加知识点",NewTopic,true,"\uE710"));
        var f=catalogView;
        if(!M.Data.Custom){
            var all=Switch("全部知识点",!f.PapersOnly,()=>{f.PapersOnly=false;f.Page=0;Render();});
            var papers=Switch("前沿研读",f.PapersOnly,()=>{f.PapersOnly=true;f.Stage="";f.Order="最近公告优先";f.Page=0;Render();});
            var status=U.T("",12,U.Muted);
            var sync=U.Flat("刷新前沿",async()=>await RefreshFrontier(true),U.Aqua);
            refreshFeedLabel=()=>{
                sync.IsEnabled=!fetching;
                string last=bulletin.CheckedUtc==default(DateTime)?"尚无同步记录":"上次检查 "+bulletin.CheckedUtc.ToLocalTime().ToString("MM-dd HH:mm");
                status.Text=(fetching?"正在检查 arXiv 公告…":feedProblem!=null?"同步失败，已保留本地目录":"arXiv 自动更新 · 每 15 分钟检查")+"    "+last;
                status.ToolTip=feedProblem??(bulletin.BulletinUtc==default(DateTime)?"首次联网后载入论文":"来源公告 "+bulletin.BulletinUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"));
            };refreshFeedLabel();
            body.Children.Add(U.Margin(U.Wrap(all,papers,U.Margin(sync,4,0,8,0),status),0,0,0,13));
        }
        var q=U.Input(f.Query);
        body.Children.Add(U.Margin(U.Search(q,"搜索知识点、分支、验证任务或论文编号"),0,0,0,7));
        var areas=new[]{"全部维度"}.Concat(M.Areas).ToArray();
        var stages=new[]{"全部阶段"}.Concat(Model.Stages).Concat(new[]{"研究选读","未分级"}).ToArray();
        var orders=new[]{"难度从低到高","难度从高到低","先修层级","最近公告优先"};
        var area=U.Select(areas,Array.IndexOf(areas,f.Area));var stage=U.Select(stages,Array.IndexOf(stages,f.Stage));
        var order=U.Select(orders,Array.IndexOf(orders,f.Order));
        var count=U.T("",12,U.Soft);var rows=U.Col();var filtered=new List<Topic>();
        body.Children.Add(U.Margin(U.Wrap(U.Margin(area,0,0,7,3),U.Margin(stage,0,0,7,3),U.Margin(order,0,0,7,3),
            U.Flat("导出当前清单",()=>Export("知识点清单",()=>Charts.Route(M,filtered,"知识点 · "+f.Order)),U.Aqua)),0,0,0,6));
        body.Children.Add(U.Margin(count,0,0,0,8));body.Children.Add(rows);
        Action draw=null;draw=()=>{
            var key=q.Text.Trim();f.Query=q.Text;f.Area=area.SelectedIndex==0?"":Choice(area);f.Stage=stage.SelectedIndex==0?"":Choice(stage);f.Order=Choice(order);
            var pool=M.Topics.Where(t=>(!f.PapersOnly||t.PaperId!=null)&&(f.Area.Length==0||t.Area==f.Area)&&
                (f.Stage.Length==0||t.StageName==f.Stage)&&(Match(t,key)||(t.PaperId??"").Contains(key)));
            IOrderedEnumerable<Topic> sorted;
            if(f.Order==orders[2]){var graph=M.Graph;sorted=pool.OrderBy(t=>graph.Depth[t.Id]);}
            else if(f.Order==orders[3])sorted=pool.OrderByDescending(t=>t.Announced,StringComparer.Ordinal).ThenByDescending(t=>t.PaperId,StringComparer.Ordinal);
            else sorted=pool.OrderBy(t=>f.Order==orders[1]?-t.Level:t.Level);
            filtered=sorted.ThenBy(t=>t.Area).ThenBy(t=>t.Branch).ThenBy(t=>t.Name).ToList();
            f.Page=Math.Min(f.Page,Math.Max(0,(filtered.Count-1)/14));
            count.Text=filtered.Count+" 个知识点    ·    已学习 "+filtered.Count(M.Done)+"    ·    正在学习 "+filtered.Count(M.Active);
            rows.Children.Clear();
            foreach(var t in filtered.Skip(f.Page*14).Take(14))rows.Children.Add(TopicRow(t,null));
            if(filtered.Count==0)rows.Children.Add(Empty("\uE721",f.PapersOnly?"当前没有匹配的前沿研读":"当前没有匹配的知识点",
                f.PapersOnly?"可刷新 arXiv 公告或调整筛选条件。":"可调整关键词、维度或研修阶段。"));
            if(filtered.Count>14)rows.Children.Add(Pager(filtered.Count,f.Page,14,n=>{f.Page=n;draw();scroller.ScrollToTop();}));
        };
        Action filter=()=>{f.Page=0;draw();};
        q.TextChanged+=(s,e)=>filter();area.SelectionChanged+=(s,e)=>filter();stage.SelectionChanged+=(s,e)=>filter();order.SelectionChanged+=(s,e)=>filter();draw();
    }
}
}
