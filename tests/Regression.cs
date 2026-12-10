using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    static void Main(){
        var data=new Library();var empty=new Model(data);
        Check(empty.Areas.Length==8&&empty.Topics.Count==242,"Curriculum size");
        Check(empty.Topics.Sum(t=>t.Needs.Count)==450&&empty.Topics.Sum(t=>t.Helpful.Count)==173,"Edge coverage");
        Check(empty.Topics.All(t=>t.Helpful.All(id=>empty.Index.ContainsKey(id)&&id!=t.Id&&!t.Needs.Contains(id))),"Support links");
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
            Check(legacy.Data.Entries[0].Progress==1&&legacy.Data.Entries[0].History.Count==0,"Legacy history must not be invented");
            var custom=new Library{Custom=true,Dimensions=new List<string>{"A","B","C"}};
            Check(Board(new Model(custom)).Count==0,"Empty subject");
            custom.Extra.Add(new Topic{Id="one",Name="One",Area="A",Branch="First",Level=1});
            Check(Board(new Model(custom)).Single().AfterTenths==1000,"Single remaining direction");
        }finally{if(File.Exists(path))File.Delete(path);if(Directory.Exists(dir))Directory.Delete(dir);}
        Console.WriteLine("PASS curriculum, routes, six-way shares, selected goals, readiness, page history and legacy XML.");
    }
}
