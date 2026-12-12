using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Xml.Linq;

namespace Orbit {
internal sealed class RouteStation {
    public List<Topic> Topics;
    public int Layer, Lit, Done;
    public string Title, Caption, Area, Sample;
    public double X,Y;
}
internal sealed class RouteLink {
    public RouteStation From,To;
    public bool Helpful,Preview;
    public int Count,Lit;
    Geometry curve;
    public Geometry Curve {
        get{
            if(curve==null){curve=Geometry.Parse(PathData(0));curve.Freeze();}
            return curve;
        }
    }
    public string Color {get{return Lit>0?"#4FF5FF":Helpful?"#968EBF":"#517787";}}
    // A returning support link travels through the gutter above the destination.
    public string PathData(double offset){
        bool forward=From.Layer<To.Layer;
        double sx=From.X+(forward?RouteDiagram.CardWidth:0), ex=To.X+(forward?0:RouteDiagram.CardWidth);
        double sy=From.Y+RouteDiagram.CardHeight/2+offset,ey=To.Y+RouteDiagram.CardHeight/2+offset;
        double mid=(sx+ex)/2;
        if(forward)return string.Format(CultureInfo.InvariantCulture,"M {0} {1} C {2} {1} {2} {3} {4} {3}",sx,sy,mid,ey,ex);
        double ridge=To.Y-12+offset;
        return string.Format(CultureInfo.InvariantCulture,"M {0} {1} C {2} {1} {2} {3} {0} {3} L {4} {3} C {5} {3} {5} {6} {4} {6}",sx,sy,sx-24,ridge,ex,ex+24,ey);
    }
}
internal sealed class RouteDiagram {
    public const double CardWidth=172,CardHeight=64;
    const int Column=244,Row=89;
    const string Background="#091B25",Laser="#4FF5FF";
    readonly List<RouteStation> stations=new List<RouteStation>();
    readonly List<RouteLink> links=new List<RouteLink>();
    readonly SortedDictionary<int,double> columns=new SortedDictionary<int,double>();
    public double Width,Height;
    public bool Overview;
    readonly bool allLinks;
    public RouteDiagram(Model model,LearningGraph graph,string area,int layer,bool support,bool overview,bool showAll=false){
        Overview=overview;allLinks=showAll;
        var topics=model.Topics;
        if(area!=null){
            var members=topics.Where(t=>t.Area==area&&(layer<0||graph.Depth[t.Id]==layer)).ToList();
            var selected=new HashSet<string>(members.Select(t=>t.Id));
            var neighbors=new HashSet<string>(members.SelectMany(t=>t.Needs.Concat(support?t.Helpful:Enumerable.Empty<string>())));
            neighbors.UnionWith(topics.Where(t=>t.Needs.Any(selected.Contains)||(support&&t.Helpful.Any(selected.Contains))).Select(t=>t.Id));
            topics=topics.Where(t=>selected.Contains(t.Id)||neighbors.Contains(t.Id)).ToList();
        }
        foreach(var d in topics.Select(t=>graph.Depth[t.Id]).Distinct().OrderBy(i=>i))columns[d]=24+columns.Count*Column;
        var byTopic=new Dictionary<string,RouteStation>();
        double y=52;
        foreach(var a in model.Areas){
            var areaTopics=topics.Where(t=>t.Area==a).ToList();int rows=0;
            foreach(var level in areaTopics.GroupBy(t=>graph.Depth[t.Id])){
                var groups=overview?new[]{level.ToList()}.AsEnumerable():level.OrderBy(t=>t.Branch).ThenBy(t=>t.Name).Select(t=>new List<Topic>{t});
                int pos=0;
                foreach(var g in groups){
                    var t=g[0];int lit=g.Count(topic=>graph.Continuous.Contains(topic.Id)), done=g.Count(model.Done);
                    string state=lit==1?"路径已贯通":done==1?"已学 · 前序有缺口":model.Status(t);
                    var n=new RouteStation{Topics=g,Area=a,Layer=level.Key,X=columns[level.Key],Y=y+pos*Row,
                        Title=overview?a:t.Name,Sample=overview?g[0].Name:null,Caption=overview?g.Count+" 项  ·  贯通 "+lit+(done>lit?"  ·  断点后已学 "+(done-lit):""):state+"  ·  L"+t.Level,
                        Lit=lit,Done=done};
                    stations.Add(n);foreach(var topic in g)byTopic[topic.Id]=n;pos++;
                }
                rows=Math.Max(rows,pos);
            }
            y+=rows*Row;
        }
        Width=Math.Max(300,columns.Count*Column-Column+CardWidth+48);Height=Math.Max(150,y+6);
        var grouped=new Dictionary<Tuple<RouteStation,RouteStation,bool>,RouteLink>();
        foreach(var t in topics){
            foreach(string id in t.Needs.Concat(support?t.Helpful:Enumerable.Empty<string>())){
                RouteStation source;if(!byTopic.TryGetValue(id,out source))continue;
                var target=byTopic[t.Id];if(source==target)continue;
                bool helpful=!t.Needs.Contains(id);
                var key=Tuple.Create(source,target,helpful);RouteLink link;
                if(!grouped.TryGetValue(key,out link)){link=new RouteLink{From=source,To=target,Helpful=helpful};grouped.Add(key,link);}
                link.Count++;
                if(!helpful&&graph.Continuous.Contains(t.Id))link.Lit++;
            }
        }
        // Use adjacent layers for the overview. Every full relation stays available on focus.
        foreach(var incoming in grouped.Values.Where(e=>!e.Helpful&&e.From.Layer+1==e.To.Layer).GroupBy(e=>e.To)){
            foreach(var best in incoming.GroupBy(e=>e.From.Area==e.To.Area).Select(g=>g.OrderByDescending(e=>e.Count).ThenBy(e=>e.From.Area).First()))
                best.Preview=true;
        }
        foreach(var sameLayer in grouped.Values.Where(e=>e.Helpful&&e.From.Layer==e.To.Layer).GroupBy(e=>e.To)){
            sameLayer.OrderByDescending(e=>e.From.Area!=e.To.Area).ThenBy(e=>Math.Abs(e.From.Y-e.To.Y)).First().Preview=true;
        }
        if(!overview)foreach(var link in grouped.Values.Where(e=>!e.Helpful))link.Preview=true;
        links.AddRange(grouped.Values.OrderBy(e=>e.Lit>0?2:e.Helpful?0:1));
    }
    static string StageTitle(int depth){return depth==0?"起点":"先修层 "+depth.ToString("00");}
    static string BorderColor(RouteStation n){return n.Lit==n.Topics.Count?Laser:n.Lit>0?"#468F9B":n.Done>0?U.Gold:"#365563";}
    // Connections share a small number of drawing layers. Keep each curve as
    // a separate figure so dash patterns still start at each source.
    static void WireLayer(Canvas layer,IEnumerable<RouteLink> links,AnimationClock clock){
        foreach(var group in links.GroupBy(link=>link.Lit==0?(link.Helpful?0:1):link.Lit<link.Count?2:3)){
            var sample=group.First();
            var paths=new GeometryGroup();
            foreach(var link in group)paths.Children.Add(link.Curve);
            paths.Freeze();
            Func<string,double,double,Path> stroke=(color,width,alpha)=>{
                var p=new Path{Data=paths,Stroke=U.B(color),StrokeThickness=width,Opacity=alpha,IsHitTestVisible=false};
                layer.Children.Add(p);return p;
            };
            bool lit=sample.Lit>0;
            if(lit&&sample.Lit<sample.Count)stroke("#517787",1.4,.8).RenderTransform=new TranslateTransform(0,4);
            if(lit)stroke(Laser,sample.Lit==sample.Count?8:4,.14);
            var line=stroke(sample.Color,lit?2.4:1.2,lit?.9:sample.Helpful?.48:.68);
            if(sample.Helpful)line.StrokeDashArray=new DoubleCollection{4,4};
            if(lit&&clock!=null){
                var pulse=stroke("#DBFEFF",2.6,1);pulse.StrokeDashArray=new DoubleCollection{3,17};
                pulse.ApplyAnimationClock(Shape.StrokeDashOffsetProperty,clock);
                pulse.Unloaded+=(s,e)=>pulse.BeginAnimation(Shape.StrokeDashOffsetProperty,null);
            }
        }
    }
    public Canvas Draw(Action<RouteStation> open){
        var canvas=new Canvas{Width=Width,Height=Height,Background=U.B(Background)};
        foreach(var col in columns){
            var label=U.T(StageTitle(col.Key),12,U.Muted,true);Canvas.SetLeft(label,col.Value);Canvas.SetTop(label,10);canvas.Children.Add(label);
            canvas.Children.Add(new Line{X1=col.Value,Y1=35,X2=col.Value+CardWidth,Y2=35,Stroke=U.B(U.Edge),IsHitTestVisible=false});
        }
        var animation=new DoubleAnimation(20,0,TimeSpan.FromSeconds(.30)){RepeatBehavior=RepeatBehavior.Forever};
        var clock=Motion.Enabled?animation.CreateClock():null;
        var wires=new Canvas{IsHitTestVisible=false};var completed=new Canvas{IsHitTestVisible=false};
        var highlight=new Canvas{IsHitTestVisible=false};
        canvas.Children.Add(wires);canvas.Children.Add(completed);canvas.Children.Add(highlight);
        WireLayer(wires,links.Where(link=>link.Lit==0&&Visible(link)),null);
        WireLayer(completed,links.Where(link=>link.Lit>0),clock);
        var incident=links.SelectMany(link=>new[]{link.From,link.To},(link,node)=>new{link,node}).ToLookup(x=>x.node,x=>x.link);
        var cards=new Dictionary<RouteStation,Button>();
        RouteStation active=null;
        Action<RouteStation> focus=node=>{
            if(active==node)return;
            active=node;
            wires.Opacity=node==null?1:.09;completed.Opacity=node==null?1:.55;
            highlight.Children.Clear();
            if(node==null){
                foreach(var card in cards.Values)card.Opacity=1;
                return;
            }
            WireLayer(highlight,incident[node],clock);
            var adjacent=new HashSet<RouteStation>{node};
            foreach(var link in incident[node]){adjacent.Add(link.From);adjacent.Add(link.To);}
            foreach(var pair in cards)pair.Value.Opacity=adjacent.Contains(pair.Key)?1:.4;
        };
        foreach(var node in stations){
            var b=U.Button(node.Title,()=>open(node));var title=U.T(node.Title,13,U.Ink,true);
            title.TextWrapping=TextWrapping.NoWrap;title.TextTrimming=TextTrimming.CharacterEllipsis;
            var caption=U.T(node.Caption,10,node.Lit>0?U.Aqua:node.Done>0?U.Gold:U.Soft);
            var labels=U.Col(title);
            if(node.Sample!=null){
                var sample=U.T(node.Sample,11,U.Soft);sample.TextWrapping=TextWrapping.NoWrap;sample.TextTrimming=TextTrimming.CharacterEllipsis;labels.Children.Add(sample);
            }
            labels.Children.Add(U.Margin(caption,0,2,0,0));b.Content=labels;b.Padding=new Thickness(9,4,9,4);b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            if(Overview){
                string preview=string.Join("、",node.Topics.Take(3).Select(t=>U.Short(t.Name,21)));
                b.ToolTip=node.Area+" · "+StageTitle(node.Layer)+"\n"+preview+(node.Topics.Count>3?" 等 "+node.Topics.Count+" 项":"");
            }else b.ToolTip=node.Title+"\n"+node.Area+" · "+node.Caption;
            b.Width=CardWidth;b.Height=CardHeight;b.Background=U.B(node.Lit>0?"#123840":"#102731");b.BorderBrush=U.B(BorderColor(node));
            cards.Add(node,b);b.MouseEnter+=(s,e)=>focus(node);b.MouseLeave+=(s,e)=>focus(null);
            b.GotKeyboardFocus+=(s,e)=>focus(node);b.LostKeyboardFocus+=(s,e)=>focus(null);
            Canvas.SetLeft(b,node.X);Canvas.SetTop(b,node.Y);canvas.Children.Add(b);
        }
        return canvas;
    }
    bool Visible(RouteLink link){return allLinks||link.Lit>0||link.Preview;}
    public Plot Export(string subject){
        const int offset=130;var p=new Plot(Width,Height+offset);p.Rect(0,0,Width,Height+offset,Background);p.Header("横向专业路线图",subject,Width);
        p.Text(24,99,"实线 · 必要先修     虚线 · 辅助关联     青色激光 · 连续完成     金色 · 已学但前序有缺口",12,U.Soft);
        XNamespace ns=p.Svg.Name.Namespace;
        p.Svg.Add(new XElement(ns+"style","@keyframes laser{to{stroke-dashoffset:-20}} .pulse{animation:laser .30s linear infinite} @media(prefers-reduced-motion:reduce){.pulse{animation:none}}"));
        foreach(var col in columns)p.Text(col.Value,offset+9,StageTitle(col.Key),12,U.Muted);
        foreach(var link in links.Where(Visible)){
            string data=link.PathData(offset);bool lit=link.Lit>0;
            Func<string,double,double,XElement> stroke=(color,w,alpha)=>new XElement(ns+"path",new XAttribute("d",data),
                new XAttribute("stroke",color),new XAttribute("stroke-width",w),new XAttribute("opacity",alpha),new XAttribute("fill","none"));
            if(lit&&link.Lit<link.Count){
                var pending=stroke("#517787",1.4,.8);pending.Add(new XAttribute("transform","translate(0 4)"));p.Svg.Add(pending);
            }
            if(lit)p.Svg.Add(stroke(Laser,link.Lit==link.Count?8:4,.14));
            var line=stroke(link.Color,lit?2.4:1.2,lit?.9:.68);if(link.Helpful)line.Add(new XAttribute("stroke-dasharray","5 5"));
            line.Add(new XElement(ns+"title",link.From.Title+" → "+link.To.Title+" · "+link.Lit+"/"+link.Count+" 条贯通"));p.Svg.Add(line);
            if(lit){var pulse=stroke("#DBFEFF",2.6,1);pulse.Add(new XAttribute("class","pulse"),new XAttribute("stroke-dasharray","4 16"));p.Svg.Add(pulse);}
        }
        foreach(var n in stations){
            double y=n.Y+offset;p.Rect(n.X,y,CardWidth,CardHeight,BorderColor(n),6);p.Rect(n.X+1,y+1,CardWidth-2,CardHeight-2,"#102731",5);
            var label=new XElement(ns+"title",n.Title+" · "+n.Caption);
            p.Text(n.X+9,y+7,U.Short(n.Title,11),13,U.Ink,"start",true);p.Svg.Elements().Last().Add(label);
            if(n.Sample!=null)p.Text(n.X+9,y+25,U.Short(n.Sample,13),11,U.Soft);
            p.Text(n.X+9,y+(n.Sample==null?36:43),n.Caption,10,n.Lit>0?U.Aqua:U.Soft);
        }
        return p;
    }
}
}
