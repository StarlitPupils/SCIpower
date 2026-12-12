using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml;
using System.Xml.Serialization;

namespace Orbit {
// Store only stable file names and topic IDs. Never open a path from this file.
public sealed class SubjectLink {
    public string From, FromId, To, ToId;
    public bool Equivalent;
}
public sealed class SharingSettings {
    public bool Paused;
    public List<string> Disabled=new List<string>();
    public List<SubjectLink> Links=new List<SubjectLink>();
    static readonly XmlSerializer Codec=new XmlSerializer(typeof(SharingSettings));
    public static SharingSettings Load(string path){
        if(!File.Exists(path))return new SharingSettings();
        using(var reader=XmlReader.Create(path,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null}))
            return (SharingSettings)Codec.Deserialize(reader)??new SharingSettings{Paused=true};
    }
    public void Save(string path){Repository.WriteXml(Codec,this,path);}
    public SharingSettings Copy(){return new SharingSettings{Paused=Paused,Disabled=Disabled.ToList(),Links=Links.ToList()};}
}
public enum TransferKind { Equivalent, Bundle, Overview, Foundation }
public sealed class Connection {
    public Model Source, Destination;
    public Topic[] Inputs;
    public Topic Target;
    public TransferKind Kind;
    public SubjectLink Manual;
    public bool Disabled;
    // Built-in topics have disjoint IDs. Store a whole direction so that ignoring
    // a bundle cannot silently change the denominator of its completion test.
    public string Rule {get{return Kind+"|"+Target.Id+"|"+string.Join(",",Inputs.Select(t=>t.Id));}}
    public double Coverage, Evidence, Familiarity;
    public bool Completed;
    public string Label {get{
        switch(Kind){
            case TransferKind.Equivalent:return "同一知识";
            case TransferKind.Bundle:return "组合覆盖";
            case TransferKind.Overview:return "概览参考";
            default:return "辅助基础";
        }
    }}
}
public sealed class SharedCredit {
    public double Progress {get;internal set;}
    public bool Completed {get;internal set;}
    public double Evidence {get;internal set;}
    public double Foundation {get;internal set;}
    public double Demand {get;internal set;}
    public Connection Goal {get;internal set;}
}
public partial class Model {
    readonly Dictionary<string,SharedCredit> transfers=new Dictionary<string,SharedCredit>();
    static readonly SharedCredit None=new SharedCredit();
    public SharedCredit Shared(Topic topic){
        SharedCredit credit;
        return transfers.TryGetValue(topic.Id,out credit)?credit:None;
    }
    internal SharedCredit Credit(string id){
        SharedCredit value;
        if(!transfers.TryGetValue(id,out value))transfers[id]=value=new SharedCredit();
        return value;
    }
    internal void ResetSharing(){
        transfers.Clear();graph=null;planner=null;evidenceCache.Clear();
    }
}

// A projection over the original records. Even when A, B and C form a cycle,
// B can never relay a result from A to C, or send it back as fresh evidence.
public sealed class SubjectSharing {
    public int BuiltInPairs {get;private set;}
    public readonly List<Connection> Connections=new List<Connection>();
    public readonly List<SubjectLink> Unavailable=new List<SubjectLink>();
    readonly Dictionary<Topic,double> estimates=new Dictionary<Topic,double>();
    public SubjectSharing(IDictionary<string,Model> subjects,SharingSettings settings){
        foreach(var model in subjects.Values)model.ResetSharing();
        Model cs,math;
        if(subjects.TryGetValue("library.xml",out cs)&&subjects.TryGetValue("mathematics.xml",out math)
            &&!cs.Data.Custom&&!cs.Data.IsMath&&math.Data.IsMath)BuiltIn(cs,math);
        var disabled=new HashSet<string>(settings.Disabled);
        foreach(var row in Connections)row.Disabled=disabled.Contains(row.Rule);
        foreach(var link in settings.Links){
            Model a,b;Topic t,u;
            if(link==null||string.IsNullOrEmpty(link.From)||string.IsNullOrEmpty(link.To)
                ||string.IsNullOrEmpty(link.FromId)||string.IsNullOrEmpty(link.ToId)
                ||!subjects.TryGetValue(link.From,out a)||!subjects.TryGetValue(link.To,out b)||a==b
                ||!a.Index.TryGetValue(link.FromId,out t)||!b.Index.TryGetValue(link.ToId,out u)
                ||Linked(a,t,b,u)){
                Unavailable.Add(link);continue;
            }
            Add(a,new[]{t},b,u,link.Equivalent?TransferKind.Equivalent:TransferKind.Foundation,link);
            if(link.Equivalent)Add(b,new[]{u},a,t,TransferKind.Equivalent,link);
        }
        if(settings.Paused)return;
        var enabled=Connections.Where(c=>!c.Disabled);
        foreach(var group in enabled.GroupBy(c=>c.Destination)){
            foreach(var target in group.GroupBy(c=>c.Target.Id)){
                var credit=group.Key.Credit(target.Key);
                foreach(var c in target.Where(x=>x.Kind!=TransferKind.Foundation)){
                    credit.Progress=Math.Max(credit.Progress,c.Coverage);
                    credit.Completed|=c.Completed;
                    credit.Evidence=Math.Max(credit.Evidence,c.Evidence);
                }
                // Average over individual foundations, independent of how they were grouped.
                var foundations=target.Where(c=>c.Kind==TransferKind.Foundation).ToList();
                int n=foundations.Sum(c=>c.Inputs.Length);
                if(n>0)credit.Foundation=foundations.Sum(c=>c.Familiarity*c.Inputs.Length)/n;
            }
        }
        // Apply only after all completion states are stable.
        foreach(var c in enabled.Where(c=>c.Target.Id==c.Destination.Data.FocusTopicId&&!c.Destination.Done(c.Target)))
            GoalDemand(c);
    }
    public bool Linked(Model a,Topic t,Model b,Topic u){
        return Connections.Any(c=>c.Source==a&&c.Destination==b&&c.Target==u&&c.Inputs.Contains(t)
            ||c.Source==b&&c.Destination==a&&c.Target==t&&c.Inputs.Contains(u));
    }
    void BuiltIn(Model cs,Model math){
        using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("bridges"))){
            string line;
            while((line=reader.ReadLine())!=null){
                if(line.Length==0||line[0]=='#')continue;
                var fields=line.Split('|');
                var target=cs.Index[fields[1]];
                var parts=fields[2].Split(',').Select(id=>math.Index[id]).ToArray();
                BuiltInPairs+=parts.Length;
                switch(fields[0]){
                    case "=":
                        Add(math,parts,cs,target,parts.Length==1?TransferKind.Equivalent:TransferKind.Bundle);
                        foreach(var part in parts)Add(cs,new[]{target},math,part,parts.Length==1?TransferKind.Equivalent:TransferKind.Overview);
                        break;
                    case "<":Add(math,parts,cs,target,TransferKind.Foundation);break;
                    case ">":
                        foreach(var part in parts)Add(cs,new[]{target},math,part,TransferKind.Foundation);
                        break;
                    default:throw new InvalidDataException("未知的跨学科关系。");
                }
            }
        }
    }
    double LocalEstimate(Model model,Topic t){
        double value;
        if(!estimates.TryGetValue(t,out value))estimates[t]=value=model.EstimateEvidence(t,0).Estimate;
        return value;
    }
    void Add(Model from,Topic[] inputs,Model to,Topic target,TransferKind kind,SubjectLink manual=null){
        double progress=inputs.Average(t=>from.LocalProgress(t));
        double estimate=inputs.Average(t=>LocalEstimate(from,t));
        double scale=kind==TransferKind.Overview?.5:1;
        Connections.Add(new Connection{Source=from,Inputs=inputs,Destination=to,Target=target,Kind=kind,Manual=manual,
            Coverage=progress*scale,Evidence=kind==TransferKind.Foundation?0:estimate*.8*scale,
            Completed=(kind==TransferKind.Equivalent||kind==TransferKind.Bundle)&&inputs.All(from.LocalDone),
            Familiarity=.45*progress+.55*estimate});
    }
    static void GoalDemand(Connection connection){
        var model=connection.Source;
        var queue=new Queue<KeyValuePair<Topic,int>>();
        var visited=new HashSet<string>();
        foreach(var input in connection.Inputs)queue.Enqueue(new KeyValuePair<Topic,int>(input,0));
        while(queue.Count>0){
            var pair=queue.Dequeue();var topic=pair.Key;
            if(!visited.Add(topic.Id)||model.Graph.Continuous.Contains(topic.Id))continue;
            double weight=1.0/(1+pair.Value);
            var credit=model.Credit(topic.Id);
            if(weight>credit.Demand){credit.Demand=weight;credit.Goal=connection;}
            foreach(var id in topic.Needs)queue.Enqueue(new KeyValuePair<Topic,int>(model.Index[id],pair.Value+1));
        }
    }
}
}
