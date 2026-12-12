using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;

namespace Orbit {
public sealed class Paper {
    public string Number, Title, Category;
    public int Version;
    public DateTime DateUtc;
}
public sealed class FrontierSnapshot {
    public DateTime CheckedUtc, BulletinUtc;
    public List<Paper> Items=new List<Paper>();
}
public static class Frontier {
    const int PerCategory=6;
    static readonly Dictionary<string,string> Anchors=new Dictionary<string,string>{
        {"cs.DS","alg"},{"cs.AR","cpu"},{"cs.DC","par"},{"cs.PL","types"},
        {"cs.DB","sql"},{"cs.LG","ml"},{"cs.LO","logic"},{"cs.HC","ux"}
    };
    static readonly Dictionary<string,string> MathAnchors=new Dictionary<string,string>{
        {"math.LO","m_syntax"},{"math.RT","m_rep"},{"math.NT","m_prime"},{"math.CA","m_series"},
        {"math.DG","m_manifold"},{"math.PR","m_probmeasure"},{"math.CO","m_count"},{"math.NA","m_conditioning"}
    };
    static readonly Dictionary<string,string> PhysicsAnchors=new Dictionary<string,string>{
        {"physics.class-ph","p_lagrange"},{"physics.optics","p_interf"},{"cond-mat.stat-mech","p_partition"},
        {"quant-ph","p_operator"},{"cond-mat.str-el","p_bloch"},{"hep-th","p_field"},
        {"gr-qc","p_metric"},{"physics.comp-ph","p_simulation"}
    };
    static Dictionary<string,string> Categories(CurriculumKind kind){
        return kind==CurriculumKind.Physics?PhysicsAnchors:kind==CurriculumKind.Mathematics?MathAnchors:Anchors;
    }
    static readonly Regex Number=new Regex(@"^\d{4}\.\d{4,5}$",RegexOptions.CultureInvariant);
    static readonly Regex ArxivGuid=new Regex(@"^oai:arXiv\.org:(\d{4}\.\d{4,5})(?:v(\d+))?$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    static readonly XmlSerializer Serializer=new XmlSerializer(typeof(FrontierSnapshot));
    static XmlReaderSettings Settings(){return new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=16000000};}
    public static string ArticleUrl(Topic t){
        return t.PaperId!=null&&Number.IsMatch(t.PaperId)?"https://arxiv.org/abs/"+t.PaperId+(t.Revision>0?"v"+t.Revision:""):null;
    }
    public static IEnumerable<Topic> Topics(FrontierSnapshot snapshot,Model core){
        if(core.Data.Custom)yield break;
        var anchors=Categories(core.Data.Curriculum);
        foreach(var paper in snapshot.Items){
            string anchor; if(!anchors.TryGetValue(paper.Category,out anchor)||!Number.IsMatch(paper.Number??""))continue;
            if(paper.Category=="cs.LO"&&Regex.IsMatch(paper.Title,@"model check|temporal logic|formal verification",RegexOptions.IgnoreCase))anchor="temporal";
            Topic basis;if(!core.Index.TryGetValue(anchor,out basis))continue;
            yield return new Topic{Id="arxiv-"+paper.Number,PaperId=paper.Number,Revision=paper.Version,Name=paper.Title,
                Announced=paper.DateUtc.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),Area=basis.Area,Branch="前沿研读 · "+paper.Category,
                Level=5,Stage="研究选读",Needs=new List<string>{basis.Id,core.Data.IsPhysics?"p_research":core.Data.IsMath?"m_research":"research"},
                Outcome=core.Data.IsPhysics?"注明预印本版本、物理假设与可观测量。检查量纲和极限，复算一项预测或重建图表并分析误差来源。":
                    core.Data.IsMath?"写明主结论和适用条件，重建一个关键引理的证明或复算一个数值例子，核对边界情形并标注论文版本。":
                    "对照原文记录研究问题、关键假设、证据和局限，核对一项推导或公开评测，并标明所读版本。"};
        }
    }
    public static FrontierSnapshot Parse(Stream stream,FrontierSnapshot previous,DateTime now,CurriculumKind kind=CurriculumKind.Computing){
        XElement channel;
        using(var reader=XmlReader.Create(stream,Settings()))channel=XDocument.Load(reader).Root.Element("channel");
        if(channel==null || channel.Element("lastBuildDate")==null)throw new InvalidDataException("未收到 arXiv 公告。");
        var stamp=Utc((string)channel.Element("lastBuildDate"));
        var anchors=Categories(kind);
        var items=previous.Items.Where(p=>anchors.ContainsKey(p.Category)).ToList();
        foreach(var item in channel.Elements("item")){
            var key=ArxivGuid.Match((string)item.Element("guid")??"");
            string category=(string)item.Elements("category").FirstOrDefault(),title=Regex.Replace((string)item.Element("title")??"",@"\s+"," ").Trim();
            if(!key.Success||title.Length==0||category==null||!anchors.ContainsKey(category))continue;
            int version;int.TryParse(key.Groups[2].Value,out version);
            items.Add(new Paper{Number=key.Groups[1].Value,Version=version,Title=title.Length>450?title.Substring(0,449)+"…":title,
                Category=category,DateUtc=Utc((string)item.Element("pubDate")??(string)channel.Element("lastBuildDate"))});
        }
        return new FrontierSnapshot{CheckedUtc=now,BulletinUtc=stamp>previous.BulletinUtc?stamp:previous.BulletinUtc,
            Items=items.GroupBy(p=>p.Number).Select(g=>g.Reverse().OrderByDescending(p=>p.Version).ThenByDescending(p=>p.DateUtc).First())
                .GroupBy(p=>p.Category).SelectMany(g=>g.OrderByDescending(p=>p.DateUtc).ThenByDescending(p=>p.Number,StringComparer.Ordinal).Take(PerCategory))
                .OrderByDescending(p=>p.DateUtc).ThenByDescending(p=>p.Number,StringComparer.Ordinal).ToList()};
    }
    static DateTime Utc(string value){
        return DateTimeOffset.Parse(value,CultureInfo.InvariantCulture,DateTimeStyles.AllowWhiteSpaces).UtcDateTime;
    }
    public static async Task<FrontierSnapshot> Fetch(FrontierSnapshot previous,CurriculumKind kind=CurriculumKind.Computing){
        string feed="https://rss.arxiv.org/rss/"+string.Join("+",Categories(kind).Keys);
        ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
        using(var handler=new HttpClientHandler{AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate})
        using(var client=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(25),MaxResponseContentBufferSize=16000000}){
            client.DefaultRequestHeaders.UserAgent.ParseAdd("OrbitAtlas/"+ReleaseInfo.Current.ToString(3));
            using(var response=await client.GetAsync(feed).ConfigureAwait(false)){
                response.EnsureSuccessStatusCode();
                using(var data=await response.Content.ReadAsStreamAsync().ConfigureAwait(false))return Parse(data,previous,DateTime.UtcNow,kind);
            }
        }
    }
    public static FrontierSnapshot Load(string path){
        foreach(string candidate in new[]{path,path+".bak"}){
            if(!File.Exists(candidate))continue;
            try{using(var reader=XmlReader.Create(candidate,Settings()))return (FrontierSnapshot)Serializer.Deserialize(reader);}
            catch(InvalidOperationException){} catch(IOException){} catch(XmlException){} catch(UnauthorizedAccessException){}
        }
        return new FrontierSnapshot();
    }
    public static void Save(string path,FrontierSnapshot data){
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                Serializer.Serialize(stream,data);stream.Flush(true);
            }
            if(File.Exists(path))File.Replace(tmp,path,path+".bak");else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
}
}
