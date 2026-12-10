using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Orbit {
internal partial class MainWindow {
    const string ScoreMethod="每个知识点取关联记录中最高的「完成比例 × 证据系数 × 状态系数」。未学为 0，正在学习再乘 0.65，已完成乘 1。阅读、复述、独立解题、项目验证的自报证据系数依次为 0.28、0.43、0.62、0.78。按知识点难度 1–5 加权，除以该维度全部知识点的权重之和，再取 1.6 次幂并乘 100。重复书目对同一个知识点只计最强证据。\n\n100 分参照 GPT-6.2 Astra。默认分数是本软件的保守启发式估计。手工同题校准只对题集实际覆盖的知识点采用「我的成绩 ÷ Astra 成绩」，比例上限为 1。其余知识点继续按学习记录计入分母。综合分为各维度等权平均。";
    void TopicDialog(Topic t){
        var d=new FormWindow(this,"知识点详情",t.Area+"  /  "+t.Branch,600,630,"关闭");
        d.Fields.Children.Add(TopicDetails(t,()=>d.DialogResult=true));d.ShowDialog();
    }
    FrameworkElement TopicDetails(Topic t,Action close){
        var p=U.Col(U.T(t.Area+"   /   "+t.Branch,11,U.Muted),U.Margin(U.T(t.Name,19,U.Ink,true),0,6,0,8),
            U.Wrap(U.Margin(U.Pill(Difficulty(t.Level),U.Gold,"#373123"),0,0,7,0),U.Margin(U.Pill(t.StageName,U.Aqua),0,0,7,0),U.Pill(M.Status(t),U.Mint)),U.Margin(U.Line(),0,14,0,12),
            U.T("验证任务",13,U.Ink,true),U.Margin(U.T(t.Outcome,13,U.Soft),0,4,0,11),U.T("先修知识",13,U.Ink,true));
        string url=Frontier.ArticleUrl(t);
        if(url!=null){
            var source=U.Flat("arXiv "+t.PaperId+(t.Revision>0?"v"+t.Revision:"")+"   ↗",()=>OpenPath(url),U.Aqua);
            p.Children.Insert(3,U.Wrap(U.T("预印本公告 "+t.Announced,12,U.Muted),U.Margin(source,6,0,0,0)));
        }
        if(t.Needs.Count==0)p.Children.Add(U.Margin(U.T("可直接开始",12,U.Mint),0,4,0,7));
        else foreach(string id in t.Needs){var need=M.Index[id];
            var b=U.Flat(need.Name+"  ·  "+M.Status(need)+(M.Done(need)&&!M.Graph.Continuous.Contains(id)?"（前序有缺口）":""),()=>{if(close!=null)close();FocusTopic(need);},M.Done(need)?U.Mint:U.Aqua);b.HorizontalAlignment=HorizontalAlignment.Left;p.Children.Add(b);}
        var later=M.Topics.Where(n=>n.Needs.Contains(t.Id)).ToList();
        if(t.Helpful.Count>0){p.Children.Add(U.Margin(U.T("有助于学习的知识",13,U.Ink,true),0,9,0,3));p.Children.Add(U.T(U.Join(t.Helpful.Select(id=>M.Index[id].Name)),12,U.Soft));}
        if(later.Count>0){p.Children.Add(U.Margin(U.T("后续知识点",13,U.Ink,true),0,9,0,3));p.Children.Add(U.T(U.Join(later.Select(x=>x.Name)),12,U.Muted));}
        var linked=M.For(t).OrderByDescending(e=>e.State).ToList();
        if(linked.Count>0){p.Children.Add(U.Margin(U.T("关联学习记录",13,U.Ink,true),0,13,0,3));
            foreach(var e in linked){var capture=e;var b=U.Flat(e.Title+"  ·  "+Model.States[e.State],()=>{if(close!=null)close();EditEntry(capture.State,capture);},U.Aqua);b.HorizontalAlignment=HorizontalAlignment.Left;p.Children.Add(b);}}
        var add=U.Button(linked.Count==0?"加入学习计划":"添加关联记录",()=>{if(close!=null)close();EditEntry(0,null,t);},true,"\uE710");add.HorizontalAlignment=HorizontalAlignment.Left;
        var actions=U.Wrap(U.Margin(add,0,0,8,0));if(close!=null)actions.Children.Add(U.Flat("定位到思维导图",()=>{close();FocusTopic(t);},U.Aqua));if(!M.Done(t))actions.Children.Add(U.Button("设为下一步",()=>{if(close!=null)close();ChooseGoal(t);}));
        p.Children.Add(U.Margin(actions,0,14,0,0));return p;
    }
    void Assessment(){
        Heading("能力评估","从专业维度查看能力分，再下钻到分支和知识缺口。",U.Button("导出能力图",()=>Export("多维能力图",()=>Charts.Assessment(M)),false,"\uE74E"));
        if(selectedArea==null||!M.Areas.Contains(selectedArea))selectedArea=M.Areas[0];
        var details=U.Col();var selectors=new UniformGrid{Columns=4};Action<string,bool> select=null;
        var radar=new RadarView(M);var view=new Viewbox{Child=radar,Stretch=System.Windows.Media.Stretch.Uniform,MaxHeight=315};
        radar.Cursor=Cursors.Hand;radar.ToolTip="点击轴的方向查看该维度";
        radar.MouseLeftButtonUp+=(s,e)=>{var point=e.GetPosition(radar);double dx=point.X-310,dy=point.Y-175;if(dx*dx+dy*dy<200)return;
            double angle=Math.Atan2(dy,dx)+Math.PI/2;if(angle<0)angle+=2*Math.PI;
            int index=(int)Math.Round(angle*M.Areas.Length/(2*Math.PI))%M.Areas.Length;select(M.Areas[index],true);};
        var score=M.Areas.Average(a=>M.Score(a));
        var headline=U.Col(U.T("综合能力分",14,U.Soft,true),U.Margin(U.Row(U.Number(Model.Points(score),48,U.Mint),U.Margin(U.T(" / 100",13,U.Soft),4,18,0,0)),0,1,0,4),
            U.T("满分参照  ·  GPT-6.2 Astra",12,U.Soft),U.Margin(U.Line(),0,15,0,12),
            U.T("已学习知识点",12,U.Muted),U.Margin(U.Number(M.Topics.Count(M.Done)+" / "+M.Topics.Count,20),0,2,0,9),
            U.T("同题校准维度   "+M.Data.Measures.Count+" / "+M.Areas.Length,12,U.Soft));
        headline.VerticalAlignment=VerticalAlignment.Center;
        var radarBody=U.Parts(view,headline,2.45,1,14);
        radarBody.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        radarBody.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        radarBody.SizeChanged+=(s,e)=>{
            bool compact=e.NewSize.Width<655;
            Grid.SetColumnSpan(view,compact?3:1);
            Grid.SetRow(headline,compact?1:0);Grid.SetColumn(headline,compact?0:2);Grid.SetColumnSpan(headline,compact?3:1);
            headline.Margin=new Thickness(compact?14:0,0,0,0);selectors.Columns=compact?2:4;
        };
        body.Children.Add(U.Card(U.Col(U.End(U.T("多维能力图",16,U.Ink,true),U.Flat("评分口径  ↗",Sources,U.Aqua)),radarBody),16));
        var unlinked=M.Data.Entries.Count(e=>e.Topics.Count==0&&e.State!=0);
        if(unlinked>0)body.Children.Add(U.Margin(U.T(unlinked+" 条已学或在学记录尚未关联知识点，可编辑记录补充。",12,U.Gold),0,9,0,0));
        body.Children.Add(U.Margin(U.T("维度明细",17,U.Ink,true),0,19,0,9));body.Children.Add(selectors);body.Children.Add(U.Margin(details,0,8,0,0));
        select=(area,scroll)=>{
            selectedArea=area;selectors.Children.Clear();details.Children.Clear();
            foreach(var a in M.Areas){string capture=a;bool active=a==area;var btn=U.Button(a,()=>select(capture,false));
                btn.Content=U.End(U.T(a,12,active?U.Mint:U.Soft,true),U.Margin(U.Number(Model.Points(M.Score(a)),13,active?U.Mint:U.Muted),5,0,0,0));btn.HorizontalContentAlignment=HorizontalAlignment.Stretch;
                btn.Background=U.B(active?"#213B3F":U.Field);btn.BorderBrush=U.B(active?"#496F75":U.Edge);btn.Padding=new Thickness(9,8,9,8);
                selectors.Children.Add(U.Margin(btn,0,0,6,5));}
            var group=M.Topics.Where(t=>t.Area==area).ToList();var test=M.Data.Measures.FirstOrDefault(c=>c.Area==area);
            var topRow=U.End(U.Col(U.T(area,18,U.Ink,true),U.Margin(U.T("记录估分 "+Model.Points(M.Estimate(area))+"    ·    已学习 "+group.Count(M.Done)+"    ·    在学 "+group.Count(M.Active)+"    ·    待学 "+group.Count(t=>!M.Active(t)&&!M.Done(t)),12,U.Soft),0,4,0,0)),
                U.Button(test==null?"录入同题校准":"编辑同题校准",()=>Calibrate(area)));
            var panel=U.Col(topRow,U.Margin(U.T(test==null?"当前依据为学习记录估算。":"同题校准覆盖 "+test.Topics.Count+" / "+group.Count+" 个知识点  ·  我的成绩 "+test.Own+"，Astra 成绩 "+test.Reference+"。测评记录  "+test.Test,12,U.Muted),0,7,0,12),U.Line());
            foreach(var branch in group.GroupBy(t=>t.Branch)){
                var first=branch.FirstOrDefault(t=>!M.Done(t))??branch.First();
                var row=U.End(U.Col(U.T(branch.Key,13,U.Ink,true),U.Margin(U.T(branch.Count(M.Done)+" / "+branch.Count()+" 项已学    ·    记录估分 "+Model.Points(M.Estimate(branch)),12,U.Muted),0,3,0,0)),U.Flat("查看知识树  →",()=>FocusTopic(first),U.Aqua));
                panel.Children.Add(U.Margin(row,0,9,0,9));panel.Children.Add(U.Line());}
            if(group.Count==0)panel.Children.Add(U.Margin(U.T("这一维度尚无知识点，可在路线图中添加。",13,U.Muted),0,12,0,0));
            details.Children.Add(U.Card(panel,15));if(scroll)selectors.BringIntoView();
        };select(selectedArea,false);
    }
}
}
