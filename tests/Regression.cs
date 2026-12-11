using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Orbit;

class Regression {
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
    static void ValidateRoute(Model model){
        var visited=new HashSet<string>(model.Topics.Where(model.Done).Select(t=>t.Id));
        foreach(var t in model.Route()){
            Check(t.Needs.All(visited.Contains),"Route violates prerequisites for "+t.Id);
            Check(visited.Add(t.Id),"Duplicate route topic");
        }
        Check(visited.Count==model.Topics.Count,"Incomplete route");
    }
    static List<Direction> Board(Model model){
        var board=model.Planner.Board();
        Check(board.Count==Math.Min(6,model.Topics.Count(t=>!model.Done(t))),"Candidate count");
        Check(board.Select(d=>d.Target.Id).Distinct().Count()==board.Count,"Duplicate candidates");
        if(board.Count>0)Check(board.Sum(d=>d.BeforeTenths)==1000&&board.Sum(d=>d.AfterTenths)==1000,"Shares must sum to 100%");
        foreach(var d in model.Planner.Scores){
            Check(d.FirstStep!=null&&!model.Done(d.FirstStep)&&model.Missing(d.FirstStep).Count==0,"Unreachable first step");
            Check(d.BaseFit>=0&&d.BaseFit<=100&&d.PlanFit>=0&&d.PlanFit<=100,"Fit range");
            if(!d.Ready)Check(d.PlanFit<=56&&d.Missing.Contains(d.FirstStep),"Unmet prerequisite gate");
        }
        return board;
    }
    static void VerifyLight(){
        var data=new Library{Custom=true,Dimensions=new List<string>{"A","B","C"}};
        Action<string,string[]> add=(id,needs)=>data.Extra.Add(new Topic{Id=id,Area="A",Branch="chain",Level=1,Name=id,Needs=needs.ToList()});
        add("a",new string[0]);add("b",new[]{"a"});add("c",new[]{"b"});add("x",new string[0]);add("y",new[]{"x"});add("join",new[]{"c","y"});
        data.Extra[2].Helpful.Add("y");
        Check(new Model(data).Graph.Continuous.Count==0,"Cold graph");
        var progress=new Entry{State=2,Total=1,Page=1,Topics=new List<string>{"a","c","x","y","join"}};data.Entries.Add(progress);
        var gap=new Model(data);
        Check(gap.Graph.Depth["join"]==3&&gap.Graph.Depth["x"]==0,"Horizontal layers");
        Check(gap.Graph.Continuous.SetEquals(new[]{"a","x","y"}),"Laser crossed a gap, a support link or a missing join input");
        progress.Topics.Remove("join");var missing=new Model(data).Planner.Get(data.Extra.Last());
        Check(!missing.Ready&&missing.FirstStep.Id=="b","Plan cannot cross an out-of-order completion");
        progress.Topics.Add("join");progress.Topics.Add("b");
        Check(new Model(data).Graph.Continuous.Count==6,"Closed gap should illuminate complete paths");
    }
    static FrontierSnapshot Feed(string items,FrontierSnapshot prior,CurriculumKind kind=CurriculumKind.Computing){
        string rss="<rss><channel><lastBuildDate>Thu, 10 Dec 2026 17:55:45 +0000</lastBuildDate>"+items+"</channel></rss>";
        using(var stream=new MemoryStream(Encoding.UTF8.GetBytes(rss)))return Frontier.Parse(stream,prior,DateTime.UtcNow,kind);
    }
    static string Item(string id,string title,string category){
        return "<item><guid>oai:arXiv.org:"+id+"</guid><category>"+category+"</category><title>"+title+"</title><pubDate>Thu, 10 Dec 2026 00:00:00 -0500</pubDate></item>";
    }
    static void VerifyFeed(Model core){
        var f=Feed(Item("2612.00001v1","A &amp; B","cs.DB")+Item("2612.00002v1","Unmapped","misc"),new FrontierSnapshot());
        Check(f.Items.Count==1&&f.Items[0].Title=="A & B","Feed parsing");
        f=Feed(Item("2612.00001v2","Revised","cs.DB"),f);
        Check(f.Items.Single().Version==2&&f.Items[0].DateUtc.Hour==5,"Revision dedupe / source time");
        var t=Frontier.Topics(f,core).Single();var lib=new Library{FocusTopicId=t.Id};var m=new Model(lib,new[]{t});
        Check(m.Graph.Depth[t.Id]>m.Graph.Depth["sql"]&&Frontier.ArticleUrl(t)=="https://arxiv.org/abs/2612.00001v2","Research integration");
        m.KeepReferencedPapers(lib);Check(new Model(lib).Index.ContainsKey(t.Id)&&lib.Extra.Count==1,"Pinned after cache rotation");
        foreach(var other in new[]{new Library{Entries=new List<Entry>{new Entry{Topics=new List<string>{t.Id}}}},
            new Library{Measures=new List<Measure>{new Measure{Topics=new List<string>{t.Id}}}},
            new Library{Extra=new List<Topic>{new Topic{Id="personal",Area=t.Area,Branch="test",Needs=new List<string>{t.Id}}}}}){
            m.KeepReferencedPapers(other);Check(new Model(other).Index.ContainsKey(t.Id),"Linked research survives without a feed file");
        }
        var legacyMeasure=new Measure{Area="人工智能",Own=1,Reference=1};
        var legacyData=new Library{Measures=new List<Measure>{legacyMeasure}};
        new Model(legacyData,new[]{t});Check(legacyMeasure.Topics.Contains("ml")&&!legacyMeasure.Topics.Contains("modelaudit"),"Legacy measurements cannot cover new curriculum automatically");
        var userOnly=new Library{Custom=true};Check(new Model(userOnly,new[]{t}).Topics.Count==0,"Isolated subjects");
        var emptyFeed=Feed("",f);Check(emptyFeed.Items.Count==1,"Empty announcement keeps previous readings");
        string dir=Path.Combine(Path.GetTempPath(),"scipower-feed-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
        try{
            string path=Path.Combine(dir,"frontier.xml");Frontier.Save(path,f);Frontier.Save(path,f);
            Check(Frontier.Load(path).Items.Single().Version==2,"Offline cache");
            File.WriteAllText(path,"<broken>");Check(Frontier.Load(path).Items.Count==1,"Cache backup recovery");
        }finally{foreach(var file in Directory.GetFiles(dir))File.Delete(file);Directory.Delete(dir);}
    }
    static void VerifyAbilities(Model core){
        var main=core.AbilityAxes();
        Check(main.Select(a=>a.Name).SequenceEqual(core.Areas),"Overview order");
        foreach(var a in main){
            var children=core.AbilityAxes(a.Name);
            Check(children.Count>=3&&children.Sum(b=>b.Total)==a.Total,"Every topic belongs to a branch");
            Check(children.All(b=>b.Score==0&&b.Estimate==0),"Unstudied branches start at zero");
        }
        var lib=new Library{Custom=true,Dimensions=new List<string>{"A","B","C"}};
        lib.Extra.Add(new Topic{Id="a",Area="A",Branch="shared",Level=1});
        lib.Extra.Add(new Topic{Id="b",Area="A",Branch="shared",Level=3});
        lib.Extra.Add(new Topic{Id="c",Area="A",Branch="partial",Level=5});
        lib.Extra.Add(new Topic{Id="d",Area="B",Branch="shared",Level=1});
        lib.Entries.Add(new Entry{State=2,Total=10,Page=10,Evidence=3,Topics=new List<string>{"b"}});
        lib.Entries.Add(new Entry{State=1,Total=10,Page=5,Topics=new List<string>{"c"}});
        lib.Measures.Add(new Measure{Area="A",Own=70,Reference=80,Topics=new List<string>{"a"}});
        lib.Measures.Add(new Measure{Area="B",Own=90,Reference=60,Topics=new List<string>{"d"}});
        var m=new Model(lib);var branches=m.AbilityAxes("A");var first=branches[0];
        Check(first.Calibrated==1&&first.Completed==1&&first.Total==2&&first.Next.Id=="a","Scoped calibration and study counts");
        Check(Math.Abs(first.Score-100*Math.Pow((.875+3*.78)/4,1.6))<1e-8,"Weighted branch score");
        Check(Math.Abs(first.Estimate-100*Math.Pow(3*.78/4,1.6))<1e-8,"Independent record estimate");
        Check(Math.Abs(branches[1].Score-100*Math.Pow(.5*.28*.65,1.6))<1e-8,"Partial evidence in an uncalibrated branch");
        Check(m.AbilityAxes("B").Single().Score==100&&m.AbilityAxes("C").Count==0,"Same names in separate dimensions, cap and empty area");
        Check(m.AbilityAxes().All(a=>a.Score==m.Score(a.Name)),"Overview keeps the original score");
    }
    static void VerifyMath(Model computing){
        var data=Library.Mathematics();var math=new Model(data);
        Check(data.Copy().IsMath&&!data.Custom&&math.Areas.Length==8&&math.Topics.Count==342,"Built-in mathematics");
        Check(math.Topics.GroupBy(t=>new{t.Area,t.Branch}).Count()==57,"Math branches");
        Check(math.Topics.All(t=>!computing.Index.ContainsKey(t.Id)&&!string.IsNullOrWhiteSpace(t.Outcome)&&t.Level>=1&&t.Level<=5),"Independent math evidence tasks");
        Check(math.Areas.All(a=>Model.Stages.All(stage=>math.Topics.Any(t=>t.Area==a&&t.Stage==stage))),"Math stages by area");
        Check(math.Topics.Sum(t=>t.Needs.Count)==803&&math.Topics.Sum(t=>t.Helpful.Count)==335,"Math edges");
        foreach(var t in math.Topics){
            var links=t.Needs.Concat(t.Helpful).ToList();
            Check(links.Distinct().Count()==links.Count&&links.All(id=>id!=t.Id&&math.Index.ContainsKey(id)),"Invalid math edge "+t.Id);
        }
        VerifyAbilities(math);ValidateRoute(math);Board(math);
        data.FocusTopicId="m_galois";var focused=new Model(data);
        var focus=Board(focused).Single(d=>d.Target.Id==data.FocusTopicId);
        Check(!focus.Ready&&focus.AfterTenths>focus.BeforeTenths&&focused.Planner.OnFocusPath(focused.Route()[0]),"Math goal and reachable prerequisite");
        var book=new Entry{Title="初等数论",State=1,Total=120,Page=30,Topics=new List<string>{"m_integers","m_prime","m_proof","m_logic"}};
        book.RecordChange(null);data.Entries.Add(book.WithProgress(120));
        Check(!new Model(data).Graph.Continuous.Contains("m_prime"),"Math path stops at gap");
        data.Entries[0].Topics.Add("m_division");
        Check(new Model(data).Graph.Continuous.Contains("m_prime"),"Math path resumes");
        data.Measures.Add(new Measure{Area=math.Index["m_matrix"].Area,Topics=new List<string>{"m_matrix"},Own=3,Reference=4});
        var categories=new[]{"math.LO","math.RT","math.NT","math.CA","math.DG","math.PR","math.CO","math.NA"};
        string mixed=Item("2612.10000v1","Computing","cs.DB")+string.Concat(categories.Select((c,i)=>Item("2612.1100"+i+"v1",c,c)));
        var csFeed=Feed(mixed,new FrontierSnapshot());var mathFeed=Feed(mixed,csFeed,CurriculumKind.Mathematics);
        var papers=Frontier.Topics(mathFeed,math).ToList();
        Check(csFeed.Items.Count==1&&papers.Count==8&&papers.Select(t=>t.Area).Distinct().Count()==8,"Separate RSS categories");
        Check(papers.All(p=>p.Needs.Contains("m_research")&&p.Needs.All(math.Index.ContainsKey)),"Math paper prerequisites");
        Check(!Frontier.Topics(mathFeed,computing).Any()&&!Frontier.Topics(csFeed,math).Any()&&new Model(data,Frontier.Topics(csFeed,computing)).Topics.Count==342,"No mixed paper topics");
        var live=new Model(data,papers);ValidateRoute(live);Board(live);
        data.FocusTopicId=papers[0].Id;live.KeepReferencedPapers(data);
        var dir=Path.Combine(Path.GetTempPath(),"scipower-math-"+Guid.NewGuid().ToString("N"));
        string path=Path.Combine(dir,"mathematics.xml"),csPath=Path.Combine(dir,"library.xml");
        try{
            Repository.Save(computing.Data,csPath);var before=File.ReadAllBytes(csPath);
            Repository.Save(data.Copy(),path);var loaded=new Model(Repository.Load(path));
            Check(loaded.Data.IsMath&&loaded.Data.Entries.Single().History.Count==2&&loaded.Data.Measures.Single().Own==3,"Math persistence");
            Check(loaded.Index[loaded.Data.FocusTopicId].PaperId==papers[0].PaperId&&loaded.Topics.Count==343,"Offline math reading");
            Check(before.SequenceEqual(File.ReadAllBytes(csPath))&&!Repository.Load(csPath).IsMath,"Computing file remains separate");
            var custom=new Model(new Library{Custom=true,Name="数学"});Check(!custom.Data.IsMath&&custom.Topics.Count==0,"Same-name custom course");
        }finally{File.Delete(path);File.Delete(csPath);Directory.Delete(dir);}
    }
    static void Main(){
        var data=new Library();var empty=new Model(data);
        Check(empty.Areas.Length==8&&empty.Topics.Count==306,"Curriculum size");
        Check(empty.Topics.Sum(t=>t.Needs.Count)==599&&empty.Topics.Sum(t=>t.Helpful.Count)==178,"Edge coverage");
        Check(empty.Topics.All(t=>t.Helpful.All(id=>empty.Index.ContainsKey(id)&&id!=t.Id&&!t.Needs.Contains(id))),"Support links");
        Check(empty.Areas.All(a=>Model.Stages.All(stage=>empty.Topics.Any(t=>t.Area==a&&t.Stage==stage))),"Four stages in each dimension");
        Check(empty.Topics.Select(t=>t.Area+"|"+t.Branch).Distinct().Count()==55,"Branch coverage");
        VerifyLight();VerifyFeed(empty);VerifyAbilities(empty);VerifyMath(empty);
        ValidateRoute(empty);var baseline=Board(empty);
        Check(baseline.All(d=>d.BeforeTenths==d.AfterTenths),"Cold baseline");
        data.FocusTopicId=baseline[2].Target.Id;
        var picked=new Model(data);var focus=Board(picked).Single(d=>d.Target.Id==data.FocusTopicId);
        Check(focus.AfterTenths>focus.BeforeTenths,"Goal should gain share on the comparable board");
        data.FocusTopicId="pretrain";var advanced=new Model(data);
        Check(Board(advanced).Any(d=>d.Target.Id=="pretrain"&&!d.Ready),"Advanced choice retained with missing prerequisites");
        Check(advanced.Planner.OnFocusPath(advanced.Route()[0]),"Target path ordering");ValidateRoute(advanced);

        var book=new Entry{Title="Test",State=2,Total=300,Page=75,Topics=new List<string>{"code"}};
        book.RecordChange(null);data.Entries.Add(book);var partial=new Model(data);
        Check(book.Progress==.25&&book.History.Count==1&&!partial.Done(partial.Index["code"]),"Partial archived reading");
        var edit=book.WithProgress(90);Check(edit.State==2&&edit.History.Count==2&&book.History.Count==1,"Append-only edit");
        Check(edit.History[0].Page==75&&edit.History[1].Page==90&&edit.History[1].Utc.Kind==DateTimeKind.Utc,"Time and page snapshot");
        Check(edit.WithProgress(90).History.Count==2,"No duplicate unchanged page");
        var active=new Entry{Title="Active",State=1,Total=300,Page=299};
        var finished=active.WithProgress(300);Check(finished.State==2&&finished.Progress==1,"Automatic archive");
        data.Entries[0]=book.WithProgress(300);var done=new Model(data);
        Check(done.Done(done.Index["code"])&&!done.Route().Any(t=>t.Id=="code"),"Completed topic removal");
        ValidateRoute(done);Board(done);
        string dir=Path.Combine(Path.GetTempPath(),"scipower-check-"+Guid.NewGuid().ToString("N"));
        string path=Path.Combine(dir,"library.xml");
        try{
            Repository.Save(data,path);var saved=Repository.Load(path);
            Check(saved.FocusTopicId=="pretrain"&&saved.Entries[0].History.Count==2,"Persisted plan and history");
            File.WriteAllText(path,"<Library><Entries><Entry><State>2</State><Page>120</Page><Total>120</Total></Entry></Entries></Library>");
            var legacy=new Model(Repository.Load(path));
            Check(!legacy.Data.IsMath&&legacy.Index.ContainsKey("code")&&legacy.Data.Entries[0].Progress==1&&legacy.Data.Entries[0].History.Count==0,"Legacy history must not be invented");
            var custom=new Library{Custom=true,Dimensions=new List<string>{"A","B","C"}};
            Check(Board(new Model(custom)).Count==0,"Empty subject");
            custom.Extra.Add(new Topic{Id="one",Name="One",Area="A",Branch="First",Level=1});
            Check(Board(new Model(custom)).Single().AfterTenths==1000,"Single remaining direction");
        }finally{if(File.Exists(path))File.Delete(path);if(Directory.Exists(dir))Directory.Delete(dir);}
        Console.WriteLine("PASS independent mathematics and computing curricula, isolated RSS and study records, hierarchical assessment, scoped calibration, four academic stages, continuous and broken paths, parallel joins, frontier revisions and offline cache, routes, recommendations, history and legacy XML.");
    }
}
