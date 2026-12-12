using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Threading.Tasks;

namespace Orbit {
internal sealed class SharingFilter {
    public int Page, Mode, Destination;
    public string Search="";
    public SharingFilter Copy(){return (SharingFilter)MemberwiseClone();}
}
internal partial class MainWindow {
    SharingSettings sharingSettings;
    SubjectSharing sharing;
    SharingFilter sharingView=new SharingFilter();
    string sharingError;
    string SharingPath {get{return Path.Combine(dataDir,"cross-subject.xml");}}
    void InitializeSharing(){
        try{sharingSettings=SharingSettings.Load(SharingPath);}
        catch(Exception ex){
            sharingError="无法读取 cross-subject.xml，已暂停同步并保留原文件。请检查本地数据目录和 .bak 备份后重启。"+ex.Message;
            sharingSettings=new SharingSettings{Paused=true};
        }
        RefreshSharing();
    }
    void RefreshSharing(){
        sharing=new SubjectSharing(profiles.ToDictionary(p=>p.Key,p=>p.M),sharingSettings);
    }
    async Task<bool> StoreSharingAsync(SharingSettings next,FormWindow editor=null){
        Action<string> report=text=>{if(editor!=null)editor.Fail(text);else Toast(text);};
        if(sharingError!=null){report(sharingError);return false;}
        string path=SharingPath;
        if(!await WriteLocalAsync(editor??(Window)this,()=>next.Save(path),report))return false;
        sharingSettings=next;RefreshSharing();return true;
    }
    Profile OwnerOf(Model m){return profiles.First(p=>p.M==m);}
    async void RemoveLink(SubjectLink link){
        var next=sharingSettings.Copy();next.Links.Remove(link);
        if(!await StoreSharingAsync(next))return;
        Render();Toast("已解除关联，学习记录保留在原学科。");
    }
    async void ToggleConnection(Connection connection){
        var next=sharingSettings.Copy();
        if(connection.Disabled)next.Disabled.RemoveAll(id=>id==connection.Rule);
        else next.Disabled.Add(connection.Rule);
        if(!await StoreSharingAsync(next))return;
        Render();Toast(connection.Disabled?"已启用此方向。":"已停用此方向，其他关联保持不变。");
    }
    string SharingReason(Topic t){
        var s=M.Shared(t);var parts=new List<string>();
        if(s.Progress>M.LocalProgress(t)||s.Completed&&!M.LocalDone(t))
            parts.Add("同步进度 "+Model.Percent(s.Progress));
        if(s.Foundation>0)parts.Add("跨学科基础 "+Model.Percent(s.Foundation));
        if(s.Goal!=null)parts.Add("有助于"+OwnerOf(s.Goal.Destination).DisplayName+"目标「"+s.Goal.Target.Name+"」");
        if(M.EvidenceFor(t).Shared&&!M.EvidenceFor(t).Calibrated)parts.Add("已采用跨学科证据");
        return string.Join("   ·   ",parts);
    }
    Button Visit(Model model,Topic topic,string label,Action close=null){
        var owner=OwnerOf(model);
        var b=U.Flat(label+"  ↗",()=>{
            if(close!=null)close();
            OpenSubject(owner,"路线图",topic);
        },U.Aqua);
        b.HorizontalAlignment=HorizontalAlignment.Left;
        return b;
    }
    static string LocalLabel(Model model,Topic topic){
        if(model.LocalDone(topic))return "已学";
        double progress=model.LocalProgress(topic);
        return progress>0?Model.Percent(progress):model.PracticesFor(topic).Any()?"有自测":"未学";
    }
    static string TransferText(Connection c){
        switch(c.Kind){
            case TransferKind.Foundation:return "基础熟悉度 "+Model.Percent(c.Familiarity)+"，仅用于推荐";
            case TransferKind.Overview:return "概览折算 "+Model.Percent(c.Coverage)+"，最多 50%";
            case TransferKind.Bundle:return "已学 "+c.Inputs.Count(c.Source.LocalDone)+" / "+c.Inputs.Length+" 项，平均进度 "+Model.Percent(c.Coverage);
            default:return "同一知识，来源进度 "+Model.Percent(c.Coverage);
        }
    }
    static void SourceRecords(Panel content,IEnumerable<Connection> incoming,int limit){
        var records=incoming.SelectMany(c=>c.Inputs.SelectMany(t=>c.Source.For(t).Where(e=>e.TopicProgress(t.Id)>0)))
            .Distinct().OrderByDescending(e=>e.Progress).ToList();
        foreach(var entry in records.Take(limit)){
            var last=entry.History.LastOrDefault();
            string amount=entry.Total>0?entry.Page+" / "+entry.Total+" "+entry.Unit:"已学";
            content.Children.Add(U.Margin(U.T("来源记录   "+U.Short(entry.Title,32)+"   ·   "+amount+
                (last==null?"":"   ·   "+last.LocalTime),12,U.Soft),0,3,0,5));
        }
        if(records.Count>limit)content.Children.Add(U.T("另有 "+(records.Count-limit)+" 条来源记录",11,U.Muted));
    }
    void AddSubjectDetails(Panel panel,Topic topic,Action close){
        if(sharingSettings.Paused)return;
        var s=M.Shared(topic);
        var incoming=sharing.Connections.Where(c=>!c.Disabled&&c.Destination==M&&c.Target==topic).ToList();
        if(incoming.Count==0&&s.Goal==null)return;
        var content=U.Col(U.T("跨学科同步",13,U.Ink,true));
        string reason=SharingReason(topic);
        if(reason.Length>0)content.Children.Add(U.Margin(U.T(reason,12,U.Mint),0,5,0,2));
        if(s.Goal!=null)content.Children.Add(Visit(s.Goal.Destination,s.Goal.Target,"查看关联目标",close));
        foreach(var c in incoming){
            content.Children.Add(U.Margin(U.T(OwnerOf(c.Source).DisplayName+"   ·   "+TransferText(c),12,U.Soft),0,7,0,3));
            foreach(var t in c.Inputs)
                content.Children.Add(Visit(c.Source,t,t.Name+"   ·   "+LocalLabel(c.Source,t),close));
        }
        SourceRecords(content,incoming,3);
        if(s.Evidence>0){
            string taken=M.EvidenceFor(topic).Calibrated?"同题校准优先":M.EvidenceFor(topic).Shared?"已用于本学科自测前的估分":"保留本学科更强或相等的阅读证据";
            content.Children.Add(U.T("跨学科证据 "+Model.Percent(s.Evidence)+"   ·   "+taken,12,U.Muted));
        }
        panel.Children.Add(U.Margin(U.Card(content,12,"#0C2134","#25495F"),0,12,0,5));
    }
    void SharingPage(){
        bool paused=sharingSettings.Paused;
        var toggle=U.Button(paused?"恢复同步":"暂停同步",async ()=>{
            var next=sharingSettings.Copy();next.Paused=!paused;
            if(await StoreSharingAsync(next)){Render();Toast(next.Paused?"已恢复各学科独立计算。":"已按各学科当前记录重新计算。");}
        });
        var create=U.Button("添加关联",NewSubjectLink,true,"\uE710");
        create.IsEnabled=toggle.IsEnabled=sharingError==null;
        Heading("跨学科同步","共享知识点的进度与证据。书籍、页码、笔记和自测明细留在原学科。",U.Row(toggle,U.Margin(create,8,0,0,0)));
        if(sharingError!=null)body.Children.Add(U.Margin(U.T(sharingError,13,U.Gold),0,0,0,12));
        var banner=U.Col(U.Wrap(U.Pill(paused?"同步已暂停":"本机同步中",paused?U.Gold:U.Mint),
            U.Margin(U.T(profiles.Count+" 门学科    ·    "+sharing.BuiltInPairs+" 对内置关联    ·    "+sharingSettings.Links.Count+" 条自定义关联",12,U.Soft),10,1,0,0)));
        banner.Children.Add(U.Margin(U.T(paused?"下方仅预览来源记录。恢复同步后重新计算进度、能力与推荐。":
            "同一知识取两侧较高进度。组合要学完全部细项，反向最多计 50%。辅助基础只影响推荐。",13,U.Soft),0,10,0,4));
        foreach(var p in profiles){
            int count=p.M.Topics.Count(t=>p.M.Shared(t).Progress>p.M.LocalProgress(t)||p.M.Shared(t).Completed&&!p.M.LocalDone(t));
            int learned=p.M.Topics.Count(t=>p.M.Done(t)&&!p.M.LocalDone(t));
            int adopted=p.M.Topics.Count(t=>p.M.EvidenceFor(t).Shared&&!p.M.EvidenceFor(t).Calibrated);
            var line=U.Wrap(U.T(p.DisplayName,13,U.Ink,true),U.Margin(U.T("进度提升 "+count+" 项    ·    其中已学 "+learned+" 项    ·    跨学科计分 "+adopted+" 项",12,U.Aqua),12,1,0,0));
            banner.Children.Add(U.Margin(U.End(line,U.Flat("查看评估  →",()=>OpenSubject(p,"能力评估"),U.Aqua)),0,5,0,0));
        }
        body.Children.Add(U.Margin(U.Card(banner,16,"#102638","#24536B"),0,0,0,16));
        foreach(var unavailable in sharing.Unavailable){
            var label=unavailable==null?"无效记录":unavailable.FromId+" → "+unavailable.ToId;
            body.Children.Add(U.End(U.T("无法应用的关联  ·  "+label,12,U.Gold),U.Flat("移除",()=>RemoveLink(unavailable),U.Gold)));
        }
        ConnectionList();
    }
    void ConnectionList(){
        var view=sharingView;
        var query=U.Input(view.Search);
        var scope=U.Select(new[]{"全部接收学科"}.Concat(profiles.Select(p=>p.DisplayName)),view.Destination);
        var mode=U.Select(new[]{"全部关联","有学习证据","可同步进度","仅辅助推荐","自定义关联","已停用方向"},view.Mode);
        body.Children.Add(U.Parts(U.Search(query,"搜索两端的知识点"),U.Parts(scope,mode,1.3,1,8),1,1.2,8));
        // The connection snapshot belongs to this render. A change to a rule,
        // a subject or its progress builds a new snapshot and ordering.
        var ordered=sharing.Connections.OrderByDescending(c=>c.Familiarity>0)
            .ThenByDescending(c=>c.Manual!=null).ThenBy(c=>c.Kind).ToList();
        var cards=U.Col();
        const int size=8;
        List<Connection> rows=ordered;
        var count=U.T("",12,U.Muted);var position=U.T("",12,U.Soft);
        Action showPage=null;
        var prev=U.Flat("← 上一页",()=>{view.Page--;showPage();},U.Aqua);
        var next=U.Flat("下一页 →",()=>{view.Page++;showPage();},U.Aqua);
        body.Children.Add(U.Margin(U.End(count,U.Row(prev,position,next)),0,9,0,8));
        body.Children.Add(cards);
        showPage=()=>{
            int pages=Math.Max(1,(rows.Count+size-1)/size);
            view.Page=Math.Max(0,Math.Min(view.Page,pages-1));
            prev.IsEnabled=view.Page>0;next.IsEnabled=view.Page+1<pages;
            position.Text=(view.Page+1)+" / "+pages;
            count.Text=rows.Count+" 组关联   ·   按接收知识点和方向展示";
            cards.Children.Clear();
            if(rows.Count==0)cards.Children.Add(U.T("没有匹配的关联。可调整筛选，或添加学科之间的连接。",13,U.Soft));
            foreach(var row in rows.Skip(view.Page*size).Take(size))cards.Children.Add(ConnectionCard(row));
        };
        DispatcherOperation pending=null;
        Action filter=()=>{
            if(pending!=null){pending.Abort();pending=null;}
            string key=view.Search.Trim();
            var destination=view.Destination==0?null:profiles[view.Destination-1].M;
            // A topic may occur in many connections. Match it only once per search.
            var hits=key.Length==0?null:new HashSet<Topic>(profiles.SelectMany(p=>p.M.Topics).Where(t=>Match(t,key)));
            rows=ordered.Where(c=>(destination==null||c.Destination==destination)
                &&(view.Mode==0||view.Mode==1&&c.Familiarity>0||view.Mode==2&&c.Kind!=TransferKind.Foundation
                ||view.Mode==3&&c.Kind==TransferKind.Foundation||view.Mode==4&&c.Manual!=null||view.Mode==5&&c.Disabled)
                &&(hits==null||hits.Contains(c.Target)||c.Inputs.Any(hits.Contains))).ToList();
            showPage();
        };
        query.TextChanged+=(s,e)=>{
            view.Search=query.Text;view.Page=0;
            if(pending!=null)return;
            pending=Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>{
                pending=null;
                if(body.IsAncestorOf(cards))filter();
            }));
        };
        scope.SelectionChanged+=(s,e)=>{view.Destination=scope.SelectedIndex;view.Page=0;filter();};
        mode.SelectionChanged+=(s,e)=>{view.Mode=mode.SelectedIndex;view.Page=0;filter();};
        filter();
    }
    FrameworkElement ConnectionCard(Connection c){
        var from=U.Col(U.T(OwnerOf(c.Source).DisplayName,12,U.Muted));
        foreach(var t in c.Inputs)from.Children.Add(Visit(c.Source,t,t.Name+"   ·   "+LocalLabel(c.Source,t)));
        var to=U.Col(U.T("→   "+OwnerOf(c.Destination).DisplayName,12,U.Muted),Visit(c.Destination,c.Target,c.Target.Name+"   ·   "+c.Destination.Status(c.Target)));
        if(c.Inputs.Length>1||c.Familiarity>0){
            if(c.Kind==TransferKind.Bundle)to.Children.Add(U.Margin(U.T("各项进度取平均，全部完成才算已学。",12,U.Soft),6,4,0,4));
            if(c.Kind==TransferKind.Foundation)to.Children.Add(U.Margin(U.T("进度占 45%，学习证据占 55%。",12,U.Soft),6,4,0,4));
            var detail=U.Col();SourceRecords(detail,new[]{c},1);
            if(c.Evidence>0)detail.Children.Add(U.T("折算证据 "+Model.Percent(c.Evidence)+"，与本学科阅读证据取较高值。",12,U.Soft));
            to.Children.Add(U.Margin(detail,6,2,0,2));
        }
        var color=c.Kind==TransferKind.Foundation?U.Lilac:U.Mint;
        var meta=U.Wrap(U.Pill(c.Label,color),U.Margin(U.T(TransferText(c),12,U.Soft),10,1,0,0));
        var action=c.Manual!=null?U.Flat("解除关联",()=>RemoveLink(c.Manual),U.Gold):
            U.Flat(c.Disabled?"启用此方向":"停用此方向",()=>ToggleConnection(c),c.Disabled?U.Aqua:U.Muted);
        action.IsEnabled=sharingError==null;
        if(c.Disabled)meta.Children.Add(U.Margin(U.Pill("已停用",U.Gold),9,0,0,0));
        double value=c.Kind==TransferKind.Foundation?c.Familiarity:c.Coverage;
        return U.Margin(U.Card(U.Col(U.End(meta,action),U.Margin(U.Parts(from,to),0,7,0,4),U.Bar(value,c.Disabled?U.Muted:color,3)),14),0,0,0,10);
    }
    void NewSubjectLink(){
        var d=new FormWindow(this,"添加跨学科关联","选择两门不同学科中的知识点。可关联内置课程和自建知识点。",800,625,"保存关联");
        var names=profiles.Select(p=>p.DisplayName).ToList();
        int current=profiles.IndexOf(subject);
        var left=U.Select(names,current);var right=U.Select(names,current==0?1:0);
        var kind=U.Select(new[]{"辅助基础  ·  左侧帮助右侧","同一知识  ·  双向同步"});
        d.Fields.Children.Add(U.FieldBox("关联方式",kind));
        var tip=U.T("",12,U.Soft);
        Action describe=()=>tip.Text=kind.SelectedIndex==0?"基础只影响推荐。选择右侧为目标时，也会提高左侧及其先修的推荐优先级。":
            "两侧验证任务相当时才选择。完整学习任一侧会同步完成另一侧，并将折算后的证据用于能力评估。";
        kind.SelectionChanged+=(s,e)=>describe();describe();
        d.Fields.Children.Add(U.Margin(tip,0,6,0,12));
        ListBox a,b;
        d.Fields.Children.Add(U.Parts(LinkChoices(left,out a),LinkChoices(right,out b)));
        d.SubmitAsync=async ()=>{
            if(left.SelectedIndex==right.SelectedIndex)return d.Fail("请选择两门不同的学科。");
            var t=a.SelectedItem as Topic;var u=b.SelectedItem as Topic;
            if(t==null||u==null)return d.Fail("请在左右两侧各选择一个知识点。");
            var p=profiles[left.SelectedIndex];var q=profiles[right.SelectedIndex];
            if(sharing.Linked(p.M,t,q.M,u))return d.Fail("两项已有对应关系，请在跨学科同步页查看。");
            var next=sharingSettings.Copy();
            next.Links.Add(new SubjectLink{From=p.Key,To=q.Key,FromId=t.Id,ToId=u.Id,Equivalent=kind.SelectedIndex==1});
            return await StoreSharingAsync(next,d);
        };
        if(d.ShowDialog()==true){
            sharingView=new SharingFilter{Mode=4};Render();scroller.ScrollToTop();
            Toast(sharingSettings.Paused?"已保存关联，恢复同步后生效。":"已按新关联重新计算。");
        }
    }
    FrameworkElement LinkChoices(ComboBox subjectBox,out ListBox output){
        var query=U.Input();
        var choices=new TopicList(275,t=>U.Margin(U.Col(U.T(t.Name,13,U.Ink),U.T(t.Area+"  /  "+t.Branch,11,U.Soft)),6,6,6,6));
        output=choices;
        var empty=U.Margin(U.T("无匹配知识点，可先到学科内添加。",12,U.Soft),8,10,8,0);
        empty.VerticalAlignment=VerticalAlignment.Top;empty.IsHitTestVisible=false;
        var results=new Grid();results.Children.Add(choices);results.Children.Add(empty);
        Action filter=()=>{
            var model=profiles[subjectBox.SelectedIndex].M;
            string key=query.Text.Trim();
            choices.ItemsSource=model.Topics.Where(t=>t.PaperId==null&&Match(t,key)).ToList();
            empty.Visibility=choices.Items.Count==0?Visibility.Visible:Visibility.Collapsed;
        };
        query.TextChanged+=(s,e)=>filter();subjectBox.SelectionChanged+=(s,e)=>filter();filter();
        return U.Col(subjectBox,U.Margin(U.Search(query,"搜索知识点"),0,8,0,8),results);
    }
}
}
