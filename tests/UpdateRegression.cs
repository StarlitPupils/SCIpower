using System;
using System.IO;
using System.Reflection;
using System.Threading;
using Orbit;

class UpdateRegression {
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Reject(Action call,string message){
        try{call();}catch(Exception){return;}throw new Exception(message);
    }
    static OnlineUpdate Metadata(string digest){
        return OnlineUpdate.Parse("{\"draft\":false,\"prerelease\":false,\"tag_name\":\"v100.0.1\",\"assets\":[{"+
            "\"name\":\"OrbitAtlas-v100.0.1-Setup.exe\",\"state\":\"uploaded\",\"size\":3,\"digest\":\""+digest+"\","+
            "\"browser_download_url\":\""+ReleaseInfo.Releases+"/download/v100.0.1/OrbitAtlas-v100.0.1-Setup.exe\"}]}");
    }
    static void Download(OnlineUpdate info,byte[] data,CancellationToken stop){
        using(var source=new MemoryStream(data))
        using(var output=new MemoryStream())info.CopyChecked(source,output,null,stop).GetAwaiter().GetResult();
    }
    static void MetadataTests(){
        byte[] data={1,2,3};
        var info=Metadata("sha256:"+Desktop.Digest(new MemoryStream(data)));
        Check(info.Newer&&info.Package!=null,"newer verified attachment");
        Check(Metadata("").Package==null&&Metadata("sha256:"+new string('z',64)).Package==null,"reject missing/invalid digest");
        Download(info,data,CancellationToken.None);
        Reject(()=>Download(info,new byte[]{1,1,3},CancellationToken.None),"wrong hash");
        Reject(()=>Download(info,new byte[]{1,2},CancellationToken.None),"short download");
        Reject(()=>Download(info,new byte[]{1,2,3,4},CancellationToken.None),"overlong download");
        Reject(()=>Download(info,data,new CancellationToken(true)),"canceled download");
        Reject(()=>info.VerifyInstaller(@"dist\OrbitAtlas-Setup.exe"),"tag disagrees with file version");
        Reject(()=>OnlineUpdate.Parse("{\"tag_name\":\"v1.0.0\",\"draft\":false,\"prerelease\":true}"),"prerelease");
        Reject(()=>OnlineUpdate.Parse("{\"tag_name\":\"v1.3.1-beta\",\"draft\":false,\"prerelease\":false}"),"invalid tag");
        Check(!OnlineUpdate.Parse("{\"tag_name\":\""+ReleaseInfo.Tag+"\",\"draft\":false,\"prerelease\":false}").Newer,"same release");
        Check(!OnlineUpdate.Parse("{\"tag_name\":\"v1.2.0\",\"draft\":false,\"prerelease\":false}").Newer,"no downgrade");
        Check(OnlineUpdate.TrustedRedirect(new Uri("https://release-assets.githubusercontent.com/a")),"GitHub redirect");
        Check(!OnlineUpdate.TrustedRedirect(new Uri("https://release-assets.githubusercontent.com.example.org/a"))&&
            !OnlineUpdate.TrustedRedirect(new Uri("http://github.com/a"))&&!OnlineUpdate.TrustedRedirect(new Uri("file:///a")),"redirect boundaries");
    }
    static void Files(){
        var root=Path.Combine(Path.GetTempPath(),"OrbitAtlas-test-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var path=Path.Combine(root,"OrbitAtlas 便携版.exe");
        Check(Desktop.ResolveTarget(root)==Path.Combine(root,"OrbitAtlas.exe"),"user-selected folder");
        Reject(()=>Desktop.ResolveTarget("relative"),"relative folder");
        Reject(()=>Desktop.ResolveTarget(@"\\example.org\apps"),"network share");
        var record=Path.Combine(root,"library.xml");File.WriteAllText(record,"kept");
        Reject(()=>Desktop.ResolveTarget(record),"file instead of folder");
        using(var install=new Deployment(path,false))install.Apply(p=>{});
        Check(Desktop.Digest(path)==Desktop.Digest(@"dist\OrbitAtlas.exe")&&Desktop.CheckApplication(path)==ReleaseInfo.Current,"installed bytes");
        Reject(()=>{using(var invalid=new Deployment(path,true)){}}, "no online reinstall of same version");
        // A different but still loadable image makes rollback observable.
        using(var append=File.Open(path,FileMode.Append))append.WriteByte(1);
        var before=Desktop.Digest(path);
        using(var install=new Deployment(path,false))Reject(()=>install.Apply(p=>{throw new IOException("test");}),"failed launch");
        Check(Desktop.Digest(path)==before,"rollback on failed launch");
        using(var install=new Deployment(path,false)){
            File.WriteAllText(path,"unrelated");
            Reject(()=>install.Apply(p=>{}),"changed destination");
        }
        Reject(()=>{using(var bad=new Deployment(path,false)){}}, "reject non-application destination");
        Check(File.ReadAllText(record)=="kept"&&File.ReadAllText(path)=="unrelated"&&Directory.GetFiles(root).Length==2,"preserve data and clean staging");
        File.Delete(record);File.Delete(path);Directory.Delete(root);
    }
    static int Main(){
        try{
            MetadataTests();Files();
            Console.WriteLine("PASS stable releases, hash, size, cancellation, trusted redirects, offline installation, rollback and data preservation.");
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
