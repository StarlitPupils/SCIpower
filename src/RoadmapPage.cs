using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Orbit {
internal partial class MainWindow {
    int roadTab;
    string mapArea,mapBranch;
    double mapZoom=1;

    void Roadmap(){
        Heading("专业路线图","探索知识之间的联系，选择下一步学习方向。",U.Button("添加知识点",NewTopic,true,"\uE710"));
        var tabs=U.Wrap(Switch("思维导图",roadTab==0,()=>ShowRoadTab(0)),
            Switch("下一步推荐",roadTab==1,()=>ShowRoadTab(1)),Switch("完整路线",roadTab==2,()=>ShowRoadTab(2)));
        body.Children.Add(U.Margin(tabs,0,0,0,16));
        if(M.Topics.Count==0&&roadTab!=0){
            body.Children.Add(Empty("\uE8D4","这个学科还没有知识点","先在导图中添加知识点和先修关系，系统即可生成学习方向。","添加知识点",NewTopic));return;
        }
        if(roadTab==0)ShowMap();
        else if(roadTab==1)ShowRecommendations();
        else ShowRoute();
    }
    void ShowRoadTab(int tab){
        if(roadTab==tab)return;
        Remember();roadTab=tab;Render();scroller.ScrollToTop();
    }
    void MapTo(string area,string branch,string id){
        Remember();mapArea=area;mapBranch=branch;selectedTopic=id;treeSearch="";mapZoom=1;roadTab=0;
        NavigateCore("路线图");
    }
    void FocusTopic(Topic topic){MapTo(topic.Area,topic.Branch,topic.Id);}
    void ShowMap(){
        var scene=MindMap.Around(M,mapArea,mapBranch,selectedTopic);
        var q=U.Input(treeSearch);var results=U.Col();
        body.Children.Add(U.Search(q,"搜索知识点并定位到导图"));body.Children.Add(results);
        Action find=()=>{
            treeSearch=q.Text;results.Children.Clear();string key=treeSearch.Trim();if(key.Length==0)return;
            var matched=M.Topics.Where(t=>Match(t,key)).ToList();
            results.Children.Add(U.Margin(U.T("匹配 "+matched.Count+" 项"+(matched.Count>24?"，显示前 24 项。可继续细化关键词。":""),12,U.Soft),0,6,0,4));
            var picks=U.Wrap();foreach(var t in matched.Take(24))picks.Children.Add(U.Flat(t.Name,()=>FocusTopic(t),U.Aqua));results.Children.Add(picks);
        };q.TextChanged+=(s,e)=>find();find();
        var bread=U.Wrap(U.Flat("学科全景",()=>MapTo(null,null,null),U.Aqua));
        if(mapArea!=null)bread.Children.Add(U.Flat("›  "+mapArea,()=>MapTo(mapArea,null,null),U.Aqua));
        if(mapBranch!=null)bread.Children.Add(U.Flat("›  "+mapBranch,()=>MapTo(mapArea,mapBranch,null),U.Aqua));
        body.Children.Add(U.Margin(bread,0,8,0,6));
        var canvas=scene.Draw(n=>MapTo(n.Area,n.Branch,n.Id));
        var viewport=new ScrollViewer{Content=canvas,Height=360,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalContentAlignment=HorizontalAlignment.Center,Background=U.B("#0A1B25")};
        var scale=new ScaleTransform(1,1);canvas.LayoutTransform=scale;
        Action resize=()=>{
            double available=Math.Max(100,viewport.ActualWidth-14);
            double fitted=Math.Max(.67,Math.Min(1.25,available/scene.Width));
            double height=Math.Min(510,Math.Max(290,scene.Height*fitted+5));
            if(viewport.ActualWidth>1 && Math.Abs(viewport.Height-height)>1)viewport.Height=height;
            double factor=fitted*mapZoom;
            if(Math.Abs(scale.ScaleX-factor)>.001){scale.ScaleX=factor;scale.ScaleY=factor;}
        };
        viewport.SizeChanged+=(s,e)=>resize();
        var tools=U.Wrap(U.Flat("缩小",()=>{mapZoom=Math.Max(.65,mapZoom/1.2);resize();}),U.Flat("放大",()=>{mapZoom=Math.Min(2.5,mapZoom*1.2);resize();}),
            U.Flat("适宽",()=>{mapZoom=1;resize();}),U.Flat("导出此图",()=>Export("当前思维导图",()=>scene.Export("知识思维导图",M.Data.Name)),U.Aqua),
            U.Flat("导出全图",()=>Export("完整思维导图",()=>Charts.Tree(M)),U.Aqua));
        var hint=selectedTopic==null?"点击分支逐层展开":"实线为必要先修或后续应用，虚线为辅助知识";
        body.Children.Add(U.Card(U.Col(U.Margin(U.End(U.T(hint,12,U.Soft),tools),8,2,8,4),viewport),4,U.Field));
        if(selectedTopic!=null&&M.Index.ContainsKey(selectedTopic)){
            var t=M.Index[selectedTopic];body.Children.Add(U.Margin(U.Card(TopicDetails(t,null),15),0,10,0,0));
        }else if(M.Topics.Count==0)body.Children.Add(U.Margin(U.T("选择维度后可添加第一个知识点。",13,U.Soft),0,10,0,0));
    }
    void ShowRoute(){
        var route=M.Route();
        body.Children.Add(U.Margin(U.End(U.T("优先安排目标所需的先修，再考虑在读进度与综合匹配度。",12,U.Soft),
            U.Flat("导出完整路线",()=>Export("推荐学习路线",()=>Charts.Route(M,route,"推荐学习路线")),U.Aqua)),0,0,0,10));
        if(route.Count==0){body.Children.Add(Empty("\uE73E","当前目录已全部学完","可以补充新专题，或在能力评估中查看掌握证据。"));return;}
        routePage=Math.Min(routePage,(route.Count-1)/14);
        for(int i=routePage*14;i<Math.Min(route.Count,(routePage+1)*14);i++)body.Children.Add(TopicRow(route[i],i+1));
        if(route.Count>14)body.Children.Add(Pager(route.Count,routePage,14,n=>{routePage=n;Render();scroller.ScrollToTop();}));
    }
    void ChooseGoal(Topic t){
        if(M.Done(t))return;
        if(page!="路线图"||roadTab!=1)Remember();
        roadTab=1;page="路线图";
        if(Commit(lib=>lib.FocusTopicId=t.Id,"下一步目标与推荐占比已保存到本机"))scroller.ScrollToTop();
    }
    void ShowRecommendations(){
        var planner=M.Planner;var board=planner.Board();
        if(board.Count==0){body.Children.Add(Empty("\uE73E","已完成当前知识目录","新增知识点后可以继续规划。"));return;}
        var goal=planner.FocusId==null?null:M.Index[planner.FocusId];
        var head=U.Col(U.T(goal==null?"选择下一步计划":"我的下一步  ·  "+goal.Name,18,U.Ink,true),
            U.Margin(U.T(goal==null?"将某个方向设为目标，即可比较选择前后的推荐占比。":"下表在同一组候选中比较基础占比和目标加权后的占比。",12,U.Soft),0,4,0,0));
        var buttons=U.Wrap(U.Flat("从全部知识点选择",ChooseAnyGoal,U.Aqua));
        if(goal!=null)buttons.Children.Add(U.Flat("清除目标",()=>Commit(lib=>lib.FocusTopicId="","已恢复基础推荐"),U.Soft));
        body.Children.Add(U.Margin(U.Card(U.End(head,buttons),15,"#10303C","#285666"),0,0,0,12));
        var summary=U.T((board.Count<5?"当前仅余 "+board.Count+" 项待学内容":"本组 "+board.Count+" 个方向")+"   ·   推荐占比合计 100%",12,U.Soft);
        body.Children.Add(U.Margin(U.End(summary,U.Flat("计算依据",()=>Explain(null),U.Aqua)),0,0,0,7));
        foreach(var d in board){
            var t=d.Target;bool selected=t.Id==planner.FocusId;
            var label=U.Col(U.T(t.Name,16,U.Ink,true),U.Margin(U.T(t.Area+" / "+t.Branch+"    ·    "+Difficulty(t.Level),12,U.Soft),0,3,0,0));
            var pct=U.Col(U.Number(d.After,23,U.Mint),U.T(goal==null?"推荐占比":"基础 "+d.Before,11,U.Muted));
            var need=t.Needs.Count==0?"必要先修  ·  可直接开始":"必要先修  ·  "+U.Join(t.Needs.Select(id=>M.Index[id].Name+(M.Done(M.Index[id])?" ✓":"")));
            var block=U.Col(U.End(label,pct),U.Margin(U.T(need,12,d.Ready?U.Soft:U.Gold),0,8,0,3));
            if(!d.Ready&&d.FirstStep!=null)block.Children.Add(U.T("先学「"+d.FirstStep.Name+"」，这条路径还有 "+d.Missing.Count+" 项必要先修待完成。",12,U.Gold));
            if(t.Helpful.Count>0)block.Children.Add(U.T("有助于学习  ·  "+U.Join(t.Helpful.Select(id=>M.Index[id].Name)),12,U.Muted));
            var choose=U.Button(selected?"当前目标":"设为下一步",()=>ChooseGoal(t),!selected);choose.IsEnabled=!selected;
            block.Children.Add(U.Margin(U.End(U.Flat("查看各因素与先修路径",()=>Explain(d),U.Aqua),choose),0,8,0,0));
            body.Children.Add(U.Margin(U.Card(block,14,selected?"#10303C":U.Surface,selected?"#38808B":U.Edge),0,0,0,9));
        }
    }
    void ChooseAnyGoal(){
        var d=new FormWindow(this,"选择下一步计划","可选择任一待学知识点。选择高级目标后，将优先推荐其尚缺的先修。",620,580,"采用目标");
        var q=U.Input();var area=U.Select(new[]{"全部维度"}.Concat(M.Areas));
        var choices=new ListBox{Height=270,Background=U.B(U.Field),Foreground=U.B(U.Ink),BorderThickness=new Thickness(0)};
        d.Fields.Children.Add(U.Parts(U.Search(q,"搜索下一步目标"),area,2,1));d.Fields.Children.Add(U.Margin(choices,0,10,0,0));
        Action filter=()=>{
            choices.Items.Clear();foreach(var t in M.Topics.Where(n=>!M.Done(n)&&Match(n,q.Text.Trim())&&(area.SelectedIndex==0||n.Area==Choice(area))).OrderBy(n=>n.Level)){
                var row=new ListBoxItem{Content=U.T(t.Name+"    ·    "+Difficulty(t.Level),13,U.Soft),Tag=t,Padding=new Thickness(6)};choices.Items.Add(row);
                if(t.Id==M.Planner.FocusId)choices.SelectedItem=row;
            }};
        q.TextChanged+=(s,e)=>filter();area.SelectionChanged+=(s,e)=>filter();filter();
        Topic picked=null;d.Submit=()=>{var row=choices.SelectedItem as ListBoxItem;if(row==null)return d.Fail("请选择一个目标知识点。");picked=(Topic)row.Tag;return true;};
        if(d.ShowDialog()==true&&picked!=null)ChooseGoal(picked);
    }
    void Explain(Direction item){
        var d=new FormWindow(this,"推荐依据",item==null?"知识关系与推荐份额":item.Target.Name,680,620,"关闭");
        d.Fields.Children.Add(U.T("本组推荐占比按 exp(匹配分 ÷ 16) 归一化，并保留一位小数。它表示候选间的相对优先级，学习成功率需要另行测量。",13,U.Soft));
        string[] labels={"必要先修就绪度","个人难度适配","学习进度与近期活动","已学内容关联度","路径紧凑度","辅助知识覆盖","后续解锁价值"};
        int[] weights={26,16,14,14,12,8,10};
        string[] info={"直接必要先修的完成和部分进度","当前难度与已学水平的距离，同分支学习权重更高","当前进度、最近一次进度更新时间与既有计划","图中相邻知识点和同分支知识点的已学比例","到已有学习记录的最短图距离，以及缺失先修链的长度","已覆盖的辅助知识比例，无指定辅助项时取中性值","尚未完成的直接后续数量，按对数缩放"};
        double[] values=item==null?null:new[]{item.Readiness,item.LevelFit,item.Momentum,item.Relatedness,item.Compactness,item.Support,item.Unlock};
        for(int i=0;i<labels.Length;i++)d.Fields.Children.Add(U.Margin(U.Col(U.T(labels[i]+"   ·   权重 "+weights[i]+"%"+(values==null?"":"   ·   当前 "+Model.Percent(values[i])),13,U.Ink,true),U.T(info[i],12,U.Muted)),0,9,0,0));
        d.Fields.Children.Add(U.Margin(U.T("未满足必要先修时，匹配分折减并封顶 56。选择目标后，基础因素占 76%，目标及其先修链的关联度占 24%，先修折减仍然生效。完整路线始终遵循必要先修顺序。",13,U.Soft),0,14,0,8));
        if(item!=null){d.Fields.Children.Add(U.T("基础匹配 "+item.BaseFit.ToString("0.0")+" / 100    ·    当前匹配 "+item.PlanFit.ToString("0.0")+" / 100",14,U.Aqua,true));
            d.Fields.Children.Add(U.Margin(U.T(item.Missing.Count==0?"当前必要先修已就绪。":"全部待补必要先修  ·  "+U.Join(item.Missing.Select(t=>t.Name)),13,U.Soft),0,10,0,0));}
        d.ShowDialog();
    }
}

}
