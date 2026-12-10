using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;

[assembly: AssemblyTitle("SCIpower · Orbit Atlas")]
[assembly: AssemblyProduct("SCIpower")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
[assembly: AssemblyInformationalVersion("v1.0.0")]

namespace Orbit {
internal static class ReleaseInfo {
    public static readonly Version Current=typeof(ReleaseInfo).Assembly.GetName().Version;
    public static readonly string Tag="v"+Current.ToString(3);
    public const string Releases="https://github.com/StarlitPupils/SCIpower/releases";
    public const string LatestApi="https://api.github.com/repos/StarlitPupils/SCIpower/releases/latest";
}
internal partial class MainWindow {
    void Updates(){
        var d=new FormWindow(this,"版本与更新","SCIpower · Orbit Atlas",615,490,"关闭");
        var status=U.T("当前版本  "+ReleaseInfo.Tag,16,U.Aqua,true);
        var notes=U.T("学习档案保存在本机。更新软件时，退出旧版并替换可执行文件即可。",13,U.Soft);
        var check=U.Button("检查新版本",()=>{});var open=U.Button("打开 GitHub Releases",()=>OpenPath(ReleaseInfo.Releases));
        check.Click+=async(s,e)=>{
            check.IsEnabled=false;status.Text="正在读取 GitHub 发布信息…";
            try{
                ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
                using(var client=new HttpClient{Timeout=TimeSpan.FromSeconds(12)}){
                    client.DefaultRequestHeaders.UserAgent.ParseAdd("SCIpower/"+ReleaseInfo.Current.ToString(3));
                    string json=await client.GetStringAsync(ReleaseInfo.LatestApi);
                    var release=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json);
                    string tag=Convert.ToString(release["tag_name"]);Version version;
                    if(!Version.TryParse(tag.TrimStart('v','V'),out version))throw new FormatException();
                    Version current=new Version(ReleaseInfo.Current.ToString(3));
                    status.Text=version>current?"可更新至 "+tag:"当前已是最新版本  "+ReleaseInfo.Tag;
                    notes.Text=release.ContainsKey("body")?Convert.ToString(release["body"]):"请打开 GitHub Releases 查看更新说明。";
                }
            }catch(Exception){status.Text="暂时无法读取发布信息";notes.Text="可以稍后重试，或直接打开 GitHub Releases 查看版本。";}
            finally{check.IsEnabled=true;}
        };
        d.Fields.Children.Add(U.Margin(status,0,4,0,12));d.Fields.Children.Add(U.Wrap(U.Margin(check,0,0,8,0),open));d.Fields.Children.Add(U.Margin(notes,0,18,0,0));d.ShowDialog();
    }
}

}
