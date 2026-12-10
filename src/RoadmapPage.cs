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
    int roadTab=2;
    Action mapBack;
    ScrollViewer currentMap,currentRoute;
    string routeArea;
    int routeLayer=-1;
    bool routeSupport=true, routeOverview=true,routeAllLinks;
    string mapArea,mapBranch;
    double mapZoom=1;
    bool mapFitAll;

    void Roadmap(){
        Heading("专业路线图","探索知识之间的联系，选择下一步学习方向。",U.Button("添加知识点",NewTopic,true,"\uE710"));
        var tabs=U.Wrap(Switch("完整路线",roadTab==2,()=>ShowRoadTab(2)),Switch("思维导图",roadTab==0,()=>ShowRoadTab(0)),
            Switch("下一步推荐",roadTab==1,()=>ShowRoadTab(1)));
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
        if(page=="路线图"&&roadTab==0&&area==mapArea&&branch==mapBranch&&id==selectedTopic&&treeSearch.Length==0)return;
        Remember();mapBack=backStack.Peek();
        mapArea=area;mapBranch=branch;selectedTopic=id;treeSearch="";mapZoom=1;mapFitAll=false;roadTab=0;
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
        var viewport=GraphViewport(218);currentMap=viewport;
        double oldW=-1,oldH=-1,oldZoom=-1;
        Action resize=()=>{
            double w=viewport.ActualWidth-18,h=viewport.ActualHeight-18;
            if(w<50||h<50||Math.Abs(w-oldW)<1&&Math.Abs(h-oldH)<1&&Math.Abs(oldZoom-mapZoom)<.001)return;
            oldW=w;oldH=h;oldZoom=mapZoom;
            double widthUnit=Math.Min(w/510,Math.Max(.82,Math.Min(1.7,w/990)));
            double heightUnit=h/scene.MinHeight;
            double unit=Math.Min(widthUnit,mapFitAll?heightUnit:Math.Max(.74,heightUnit));
            scene.Arrange(w/unit,h/unit);
            var canvas=scene.Draw(n=>MapTo(n.Area,n.Branch,n.Id));
            canvas.LayoutTransform=new ScaleTransform(unit*mapZoom,unit*mapZoom);
            viewport.Content=canvas;
        };
        viewport.SizeChanged+=(s,e)=>resize();
        var back=U.Button("返回上一步",()=>{
            if(mapBack==null)return;
            var restore=mapBack;
            if(backStack.Count>0&&backStack.Peek()==restore)GoBack();else{Remember();restore();}
        },false,"\uE72B");back.IsEnabled=mapBack!=null;
        var tools=U.Wrap(U.Margin(back,0,0,8,0),U.Flat("缩小",()=>{mapZoom=Math.Max(.6,mapZoom/1.2);resize();}),U.Flat("放大",()=>{mapZoom=Math.Min(3,mapZoom*1.2);resize();}),
            U.Flat("适应窗口",()=>{mapZoom=1;mapFitAll=true;oldZoom=-1;resize();}),U.Flat("导出此图",()=>Export("当前思维导图",()=>scene.Export("知识思维导图",M.Data.Name)),U.Aqua),
            U.Flat("导出全图",()=>Export("完整思维导图",()=>Charts.Tree(M)),U.Aqua));
        var hint=selectedTopic==null?"点击节点查看下一层":"实线为必要先修或后续应用，虚线为辅助知识";
        body.Children.Add(U.Card(U.Col(U.Margin(tools,8,3,8,2),U.Margin(U.T(hint,11,U.Muted),12,0,8,4),viewport),4,U.Field));
        if(selectedTopic!=null&&M.Index.ContainsKey(selectedTopic)){
            var t=M.Index[selectedTopic];body.Children.Add(U.Margin(U.Card(TopicDetails(t,null),15),0,10,0,0));
        }else if(M.Topics.Count==0)body.Children.Add(U.Margin(U.T("选择维度后可添加第一个知识点。",13,U.Soft),0,10,0,0));
    }
    ScrollViewer GraphViewport(double minimum=185){
        var view=new ScrollViewer{Height=280,Background=U.B("#091B25"),HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalContentAlignment=HorizontalAlignment.Stretch};
        EventHandler fit=null;
        fit=(s,e)=>{
            if(!view.IsVisible||view.ActualWidth<1||!body.IsAncestorOf(view))return;
            double top=view.TranslatePoint(new Point(0,0),body).Y+body.Margin.Top;
            double available=Math.Max(minimum,Math.Floor(scroller.ActualHeight-top-body.Margin.Bottom-7));
            if(Math.Abs(available-view.Height)>1)view.Height=available;
        };
        view.Loaded+=(s,e)=>{view.LayoutUpdated+=fit;fit(s,e);};view.Unloaded+=(s,e)=>view.LayoutUpdated-=fit;
        return view;
    }
    void ShowRoute(){
        var model=M;var graph=model.Graph;
        var diagram=new RouteDiagram(model,graph,routeArea,routeLayer,routeSupport,routeOverview,routeAllLinks);
        var options=new[]{"学科并行总览","全部知识点"}.Concat(model.Areas).ToArray();
        var scope=U.Select(options,routeArea==null?(routeOverview?0:1):Array.IndexOf(options,routeArea));
        scope.ToolTip="选择并行总览、全部知识点或某个专业维度";
        scope.SelectionChanged+=(s,e)=>{
            Remember();routeOverview=scope.SelectedIndex==0;routeArea=scope.SelectedIndex<2?null:Choice(scope);routeLayer=-1;Render();
        };
        var support=new CheckBox{Content="辅助关联",IsChecked=routeSupport,Foreground=U.B(U.Soft),VerticalAlignment=VerticalAlignment.Center};
        support.Click+=(s,e)=>{routeSupport=support.IsChecked==true;Render();};
        var full=new CheckBox{Content="全部连线",IsChecked=routeAllLinks,Foreground=U.B(U.Soft),VerticalAlignment=VerticalAlignment.Center};
        full.Click+=(s,e)=>{routeAllLinks=full.IsChecked==true;Render();};
        var viewport=GraphViewport();currentRoute=viewport;viewport.Content=diagram.Draw(n=>{
            if(!diagram.Overview){TopicDialog(n.Topics[0]);return;}
            Remember();routeOverview=false;routeArea=n.Area;routeLayer=n.Layer;Render();scroller.ScrollToTop();
        });
        var controls=U.Wrap(U.Margin(scope,0,0,12,0),U.Margin(support,0,0,12,0),U.Margin(full,0,0,12,0));
        if(!routeOverview)controls.Children.Add(U.Flat("返回学科总览",()=>{Remember();routeOverview=true;routeArea=null;routeLayer=-1;Render();},U.Aqua));
        controls.Children.Add(U.Flat("向左",()=>viewport.ScrollToHorizontalOffset(Math.Max(0,viewport.HorizontalOffset-viewport.ViewportWidth*.8))));
        controls.Children.Add(U.Flat("向右",()=>viewport.ScrollToHorizontalOffset(viewport.HorizontalOffset+viewport.ViewportWidth*.8)));
        controls.Children.Add(U.Flat("导出此图",()=>Export("横向学习路线",()=>diagram.Export(model.Data.Name)),U.Aqua));
        controls.Children.Add(U.Flat("导出知识点全图",()=>Export("完整知识点路线",()=>new RouteDiagram(model,graph,null,-1,true,false,true).Export(model.Data.Name)),U.Aqua));
        string hint=routeOverview?"同列方向可并行。悬停查看关联，点击维度展开该层知识点。":
            routeArea==null?"全部知识点按必要先修深度从左向右排列。":routeArea+(routeLayer<0?"":" · 先修层 "+routeLayer)+"，含直接相连的其他方向。";
        var legend=U.Wrap(U.Margin(U.T("━  必要先修",12,U.Soft),0,0,16,0),U.Margin(U.T("┄  辅助关联",12,"#BAAFDD"),0,0,16,0),
            U.Margin(U.T("━  连续完成",12,U.Mint,true),0,0,16,0),U.T("◇  已学但前序有缺口",12,U.Gold));
        body.Children.Add(U.Card(U.Col(U.Margin(controls,8,5,8,6),U.Margin(U.T(hint,12,U.Soft),10,0,10,5),
            U.Margin(legend,10,0,10,9),viewport),4,U.Field));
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
            var need=t.Needs.Count==0?"必要先修  ·  可直接开始":"必要先修  ·  "+U.Join(t.Needs.Select(id=>M.Index[id].Name+(M.Graph.Continuous.Contains(id)?" ✓":M.Done(M.Index[id])?"（前序有缺口）":"")));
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
