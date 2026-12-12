using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Orbit {
public sealed class Textbook {
    public string Id, Title, Subject, Authors, Source, Url;
    public bool Course;
    public int Level;
    public string[] TopicIds;
    public string Citation {get{return Title+"  ·  "+Authors;}}
    public string SearchText {get{return Subject+" "+Citation+" "+Source+(Id=="mitcs"?" CLRS":Id=="cmusys"?" CSAPP CS:APP":Id=="notes"?" SICP":"");}}
    public string Origin {get{return Course?"高校课程书目":Url!=null?"专业参考资料":"专业书目";}}
    public string Link {get{return Url??"https://search.worldcat.org/search?q="+Uri.EscapeDataString(Title+" "+Authors.Split(',')[0]);}}
    public Entry Record(Model model){return model.Data.Entries.FirstOrDefault(e=>e.TextbookId==Id);}
    public List<Topic> Coverage(Model model){
        return TopicIds.Where(model.Index.ContainsKey).Select(id=>model.Index[id]).ToList();
    }
    public Entry NewEntry(Model model,int state){
        var scope=Coverage(model);
        return new Entry{Title=Title,TextbookId=Id,State=state,Topics=scope.Select(t=>t.Id).ToList(),
            Level=Level,ManualLevel=true,Category=BookAdvisor.Category(scope)};
    }
}
public static class ReadingList {
    static readonly Dictionary<string,Textbook> byId=new Dictionary<string,Textbook>();
    static readonly ILookup<string,Textbook> byTopic;
    public static IEnumerable<Textbook> Books {get{return byId.Values;}}
    static IEnumerable<string[]> Rows(string name){
        using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(name))){
            string line;
            while((line=reader.ReadLine())!=null){
                if(line.Length==0||line[0]=='#')continue;
                yield return line.Split('|');
            }
        }
    }
    static ReadingList(){
        foreach(var v in Rows("textbooks")){
            var b=new Textbook{Id=v[0],Level=int.Parse(v[1]),Subject=v[2],Title=v[3],Authors=v[4],TopicIds=v[5].Split(',')};
            byId.Add(b.Id,b);
        }
        foreach(var v in Rows("book-sources")){
            var b=byId[v[0]];
            if(b.Url!=null||new Uri(v[3]).Scheme!="https")throw new InvalidDataException("教材来源无效："+b.Id);
            b.Course=v[1]=="course";b.Source=v[2];b.Url=v[3];
        }
        byTopic=Books.SelectMany(b=>b.TopicIds.Select(id=>new{id,b})).ToLookup(p=>p.id,p=>p.b);
    }
    public static Textbook Find(string id){
        Textbook b;
        return id!=null&&byId.TryGetValue(id,out b)?b:null;
    }
    public static List<Textbook> For(Model m,Topic t){
        var candidates=byTopic[t.Id].ToList();
        if(candidates.Count==0){
            // For custom topics and newly announced papers suggest background,
            // without treating the book as evidence of having read a paper.
            candidates.AddRange(t.Needs.Concat(t.Helpful).SelectMany(id=>byTopic[id]));
            if(candidates.Count==0)candidates.AddRange(m.Topics.Where(n=>n.Branch==t.Branch&&n.Area==t.Area).SelectMany(n=>byTopic[n.Id]));
            if(candidates.Count==0)candidates.Add(byId["method"]);
        }
        var owned=m.For(t).Where(e=>e.IsTextbook).Select(e=>Find(e.TextbookId)).Where(b=>b!=null);
        return owned.Concat(candidates).Distinct()
            .OrderByDescending(b=>m.For(t).Any(e=>e.TextbookId==b.Id&&e.State==1))
            .ThenByDescending(b=>m.For(t).Any(e=>e.TextbookId==b.Id))
            .ThenByDescending(b=>b.Course).ThenBy(b=>Math.Abs(b.Level-t.Level))
            .ThenBy(b=>b.Level).ThenBy(b=>b.Id,StringComparer.Ordinal).ToList();
    }
    public static string Label(Textbook b,Topic t){
        return !b.TopicIds.Contains(t.Id)?"背景读物":t.Level==5?"研究基础":"推荐教材";
    }
}
}
