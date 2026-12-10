using System;
using System.Linq;
using System.Collections.Generic;

namespace Orbit {
public class Direction {
    public Topic Target, FirstStep;
    public List<Topic> Missing;
    public double Readiness, LevelFit, Momentum, Relatedness, Compactness, Support, Unlock;
    public double BaseFit, PlanFit, Affinity;
    public int BeforeTenths, AfterTenths;
    public bool Ready { get { return Missing.Count==0; } }
    public string Before { get { return (BeforeTenths/10.0).ToString("0.0")+"%"; } }
    public string After { get { return (AfterTenths/10.0).ToString("0.0")+"%"; } }
}

// A deterministic graph heuristic. All scores use local evidence from one subject.
public sealed class StudyPlanner {
    readonly Model model;
    readonly Dictionary<string,double> progress;
    readonly Dictionary<string,List<string>> neighbors;
    readonly Dictionary<string,int> distanceFromLearning;
    readonly ILookup<string,Topic> children;
    readonly Dictionary<string,Direction> scores=new Dictionary<string,Direction>();
    readonly Dictionary<string,int> focusPath;
    public readonly string FocusId;
    public IEnumerable<Direction> Scores { get { return scores.Values; } }

    public StudyPlanner(Model m) {
        model=m;
        progress=m.Topics.ToDictionary(t=>t.Id,m.Progress);
        children=m.Topics.SelectMany(t=>t.Needs.Select(id=>new {id,t})).ToLookup(p=>p.id,p=>p.t);
        neighbors=m.Topics.ToDictionary(t=>t.Id,t=>new List<string>());
        foreach(var t in m.Topics){
            foreach(var id in t.Needs.Concat(t.Helpful).Distinct()){
                if(!neighbors.ContainsKey(id))continue;
                neighbors[t.Id].Add(id);
                neighbors[id].Add(t.Id);
            }
        }
        distanceFromLearning=Distances(progress.Where(p=>p.Value>0).Select(p=>p.Key),id=>neighbors[id]);
        Topic goal;
        FocusId=m.Data.FocusTopicId!=null&&m.Index.TryGetValue(m.Data.FocusTopicId,out goal)&&!m.Done(goal)?goal.Id:null;
        focusPath=FocusId==null?new Dictionary<string,int>():UnmetChain(FocusId);
        var dates=DateTime.UtcNow;
        int maxChildren=Math.Max(1,m.Topics.Select(t=>children[t.Id].Count()).DefaultIfEmpty(0).Max());
        foreach(var t in m.Topics.Where(t=>!m.Done(t))){
            var d=Evaluate(t,maxChildren,dates);
            scores.Add(t.Id,d);
        }
        foreach(var d in scores.Values){
            d.FirstStep=d.Ready?d.Target:d.Missing.Select(t=>scores[t.Id]).Where(a=>a.Ready)
                .OrderByDescending(a=>a.PlanFit).ThenBy(a=>a.Target.Level).ThenBy(a=>a.Target.Id,StringComparer.Ordinal)
                .Select(a=>a.Target).FirstOrDefault();
        }
    }

    static Dictionary<string,int> Distances(IEnumerable<string> starts,Func<string,IEnumerable<string>> edges){
        var result=new Dictionary<string,int>();
        var queue=new Queue<string>();
        foreach(var id in starts.Distinct()){queue.Enqueue(id);result[id]=0;}
        while(queue.Count>0){
            string current=queue.Dequeue();
            foreach(var next in edges(current)){
                if(result.ContainsKey(next))continue;
                result[next]=result[current]+1;queue.Enqueue(next);
            }
        }
        return result;
    }

    Dictionary<string,int> UnmetChain(string id){
        return Distances(new[]{id},v=>model.Index[v].Needs.Where(p=>!model.Graph.Continuous.Contains(p)));
    }
    double TypicalLevel(Topic target){
        double numerator=1, denominator=1;
        foreach(var other in model.Topics.Where(t=>t.Id!=target.Id && progress[t.Id]>0)){
            double weight=progress[other.Id]*(other.Area==target.Area?(other.Branch==target.Branch?3:1):.18);
            numerator+=weight*other.Level;denominator+=weight;
        }
        return Math.Min(5,numerator/denominator+(denominator>1?.5:0));
    }
    static double Gated(double fit, Direction d){
        return d.Ready?fit:Math.Min(56,fit*(.48+.27*d.Readiness));
    }
    Direction Evaluate(Topic t,int maxChildren,DateTime now){
        var chain=UnmetChain(t.Id);
        var missing=chain.Keys.Where(id=>id!=t.Id&&!model.Done(model.Index[id])).Select(id=>model.Index[id]).OrderBy(n=>n.Level).ThenBy(n=>n.Name).ToList();
        var d=new Direction{Target=t,Missing=missing};
        d.Readiness=t.Needs.Count==0?1:t.Needs.Average(id=>model.Graph.Continuous.Contains(id)?1:.8*progress[id]);
        double diff=t.Level-TypicalLevel(t);
        d.LevelFit=Math.Exp(-Math.Abs(diff)*(diff>0?.66:.22));
        DateTime last=model.For(t).SelectMany(e=>e.History).Select(h=>h.Utc).DefaultIfEmpty(DateTime.MinValue).Max();
        double recency=last==DateTime.MinValue?0:Math.Pow(.5,Math.Max(0,(now-last.ToUniversalTime()).TotalDays)/30);
        d.Momentum=.7*progress[t.Id]+.2*recency+.1*(model.For(t).Any()?1:0);
        var near=neighbors[t.Id].Distinct().ToList();
        double edges=near.Count==0?0:near.Average(id=>progress[id]);
        double branch=model.Topics.Where(n=>n.Branch==t.Branch&&n.Area==t.Area&&n.Id!=t.Id).Select(n=>progress[n.Id]).DefaultIfEmpty(0).Average();
        d.Relatedness=.7*edges+.3*branch;
        int distance;
        double proximity=distanceFromLearning.TryGetValue(t.Id,out distance)?1.0/(1+distance*.55):0;
        d.Compactness=.55*proximity+.45/(1+missing.Count);
        d.Support=t.Helpful.Count==0?.5:t.Helpful.Average(id=>progress[id]);
        d.Unlock=Math.Log(1+children[t.Id].Count(n=>!model.Done(n)))/Math.Log(1+maxChildren);
        double raw=26*d.Readiness+16*d.LevelFit+14*d.Momentum+14*d.Relatedness+12*d.Compactness+8*d.Support+10*d.Unlock;
        d.BaseFit=Gated(raw,d);
        d.PlanFit=d.BaseFit;
        if(FocusId!=null){
            var focus=model.Index[FocusId];
            int steps;
            if(focusPath.TryGetValue(t.Id,out steps))d.Affinity=1.0/(1+.10*steps);
            else if(focus.Helpful.Contains(t.Id))d.Affinity=.7;
            else if(t.Area==focus.Area)d.Affinity=t.Branch==focus.Branch?.45:.18;
            d.PlanFit=Gated(.76*raw+24*d.Affinity,d);
        }
        return d;
    }
    public Direction Get(Topic t){Direction d;return scores.TryGetValue(t.Id,out d)?d:null;}
    public bool OnFocusPath(Topic t){return focusPath.ContainsKey(t.Id);}
    public List<Direction> Board(int limit=6){
        var pool=scores.Values.OrderByDescending(d=>d.Ready).ThenByDescending(d=>d.PlanFit)
            .ThenBy(d=>d.Target.Id,StringComparer.Ordinal).ToList();
        var result=new List<Direction>();
        if(FocusId!=null){
            var focus=scores[FocusId];result.Add(focus);
            if(!focus.Ready&&focus.FirstStep!=null&&limit>1)result.Add(scores[focus.FirstStep.Id]);
        }
        // Fill with actionable topics first. Within each tier, spread options across fields and branches.
        foreach(var tier in new[]{true,false}){
            var eligible=pool.Where(d=>d.Ready==tier).ToList();
            foreach(var d in eligible){
                if(result.Count>=limit)break;
                if(result.All(r=>r.Target.Area!=d.Target.Area))result.Add(d);
            }
            foreach(var d in eligible){
                if(result.Count>=limit)break;
                if(result.All(r=>r.Target.Area!=d.Target.Area||r.Target.Branch!=d.Target.Branch))result.Add(d);
            }
            foreach(var d in eligible){
                if(result.Count>=limit)break;
                if(!result.Contains(d))result.Add(d);
            }
        }
        Normalize(result,false);Normalize(result,true);
        return result.OrderByDescending(d=>d.AfterTenths).ThenBy(d=>d.Target.Id,StringComparer.Ordinal).ToList();
    }
    // Largest-remainder allocation keeps each displayed column at exactly 100.0%.
    static void Normalize(List<Direction> board,bool selected){
        if(board.Count==0)return;
        var weights=board.Select(d=>Math.Exp((selected?d.PlanFit:d.BaseFit)/16.0)).ToArray();
        double sum=weights.Sum();
        var exact=weights.Select(x=>1000*x/sum).ToArray();
        var rounded=exact.Select(x=>(int)Math.Floor(x)).ToArray();
        foreach(var i in Enumerable.Range(0,rounded.Length).OrderByDescending(i=>exact[i]-rounded[i]).Take(1000-rounded.Sum()))rounded[i]++;
        for(int i=0;i<board.Count;i++){
            if(selected)board[i].AfterTenths=rounded[i];else board[i].BeforeTenths=rounded[i];
        }
    }
}
}
