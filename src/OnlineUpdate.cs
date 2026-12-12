using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Orbit {
#pragma warning disable 0649 // Populated by JavaScriptSerializer.
internal sealed class ReleaseAsset {
    public string name, browser_download_url, digest, state;
    public long size;
}
internal sealed class PublishedRelease {
    public string tag_name, body;
    public bool? draft, prerelease;
    public ReleaseAsset[] assets;
}
#pragma warning restore 0649
internal sealed class OnlineUpdate {
    internal const long Limit=64*1024*1024;
    internal Version Version;
    internal string Notes,Tag;
    internal ReleaseAsset Package;
    internal bool Newer {get{return Version>new Version(ReleaseInfo.Current.ToString(3));}}

    internal static OnlineUpdate Parse(string json){
        var release=new JavaScriptSerializer().Deserialize<PublishedRelease>(json);
        Version version;
        if(release==null||release.draft!=false||release.prerelease!=false||
            string.IsNullOrEmpty(release.tag_name)||!Version.TryParse(release.tag_name.Substring(1),out version)||
            version.Build<0||version.Revision!=-1||release.tag_name!="v"+version.ToString(3))
            throw new InvalidDataException("未找到有效的正式版本。");
        var info=new OnlineUpdate{Tag=release.tag_name,Version=version,Notes=release.body??""};
        string expected="OrbitAtlas-"+info.Tag+"-Setup.exe";
        var asset=(release.assets??new ReleaseAsset[0]).SingleOrDefault(a=>a!=null&&a.name==expected);
        // Never use a URL taken from release notes, a different repo, or an
        // unverified attachment. A release without a digest remains view-only.
        if(asset!=null&&asset.state=="uploaded"&&asset.size>0&&asset.size<=Limit&&
           asset.browser_download_url==ReleaseInfo.Releases+"/download/"+info.Tag+"/"+expected&&
           asset.digest!=null&&asset.digest.Length==71&&asset.digest.StartsWith("sha256:",StringComparison.Ordinal)&&
           asset.digest.Skip(7).All(Uri.IsHexDigit))info.Package=asset;
        return info;
    }
    static HttpClient Client(){
        ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
        var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){
            Timeout=TimeSpan.FromSeconds(25),MaxResponseContentBufferSize=1024*1024};
        client.DefaultRequestHeaders.UserAgent.ParseAdd("OrbitAtlas/"+ReleaseInfo.Current.ToString(3));
        return client;
    }
    internal static async Task<OnlineUpdate> Check(CancellationToken cancel){
        using(var client=Client())
        using(var response=await client.GetAsync(ReleaseInfo.LatestApi,cancel)){
            response.EnsureSuccessStatusCode();
            return Parse(await response.Content.ReadAsStringAsync());
        }
    }
    internal static bool TrustedRedirect(Uri uri){
        return uri!=null&&uri.IsAbsoluteUri&&uri.Scheme=="https"&&uri.IsDefaultPort&&uri.UserInfo==""&&
            (uri.Host=="release-assets.githubusercontent.com"||uri.Host=="objects.githubusercontent.com"||
             uri.Host=="github-releases.githubusercontent.com");
    }
    internal async Task Download(Stream output,IProgress<double> progress,CancellationToken cancel){
        if(!Newer||Package==null)throw new InvalidOperationException("没有可安装的新版。");
        using(var client=Client()){
            Uri url=new Uri(Package.browser_download_url);
            for(int i=0;i<4;i++){
                using(var response=await client.GetAsync(url,HttpCompletionOption.ResponseHeadersRead,cancel).ConfigureAwait(false)){
                    if((int)response.StatusCode>=300&&(int)response.StatusCode<400){
                        url=response.Headers.Location;
                        if(!TrustedRedirect(url))throw new InvalidDataException("更新下载地址无效。");
                        continue;
                    }
                    response.EnsureSuccessStatusCode();
                    var length=response.Content.Headers.ContentLength;
                    if(length.HasValue&&length.Value!=Package.size)throw new InvalidDataException("安装包大小不符。");
                    using(var stream=await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                        await CopyChecked(stream,output,progress,cancel).ConfigureAwait(false);
                    return;
                }
            }
        }
        throw new InvalidDataException("无法获取安装包。");
    }
    internal async Task CopyChecked(Stream source,Stream output,IProgress<double> progress,CancellationToken cancel){
        long count=0;var buffer=new byte[65536];
        while(true){
            int n=await source.ReadAsync(buffer,0,buffer.Length,cancel).ConfigureAwait(false);
            if(n==0)break;
            count+=n;
            if(count>Package.size)throw new InvalidDataException("安装包超出预期大小。");
            await output.WriteAsync(buffer,0,n,cancel).ConfigureAwait(false);
            if(progress!=null)progress.Report((double)count/Package.size);
        }
        cancel.ThrowIfCancellationRequested();
        output.Flush();output.Position=0;
        if(count!=Package.size||!string.Equals("sha256:"+Desktop.Digest(output),Package.digest,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("下载不完整或 SHA-256 校验失败。");
    }
    internal void VerifyInstaller(string path){
        var setup=AssemblyName.GetAssemblyName(path);
        if(!Newer||setup.Name!="OrbitAtlas-Setup"||setup.Version!=new Version(Version.Major,Version.Minor,Version.Build,0)
            ||FileVersionInfo.GetVersionInfo(path).ProductName!="OrbitAtlas")
            throw new InvalidDataException("安装程序与发布版本不匹配。");
    }
    internal static bool PrepareRestart(string token){
        using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,Desktop.EventName(token)))
        using(var self=Process.GetCurrentProcess())
        using(var setup=Process.Start(new ProcessStartInfo(Desktop.TempFile(token),"--update "+self.Id+" "+token){
            UseShellExecute=false,WorkingDirectory=Path.GetTempPath()})){
            // The installer signals only after staging succeeds. Until then the
            // user can keep this instance and its original program untouched.
            for(int i=0;setup!=null&&i<300;i++){
                if(ready.WaitOne(100))return true;
                if(setup.HasExited)break;
            }
            return false;
        }
    }
}
}
