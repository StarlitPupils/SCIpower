using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Orbit {
internal partial class MainWindow {
    // Each row links a curriculum field to representative nodes in the same
    // underlying catalog used by both the roadmap and the assessment.
    static readonly string[][] Coverage={
        new[]{
            "计算机工程|cpu,vlsi,fpga,codesign","计算机科学|theory,alg,os,ml","网络安全|cryptobasic,sec,ir,privacy",
            "信息系统|is,enterprise,decision,itgov","信息技术|net,itops,infra,cloud",
            "软件工程|req,arch,testing,maint","数据科学|eda,stat,mine,eval"},
        new[]{
            "AI · 人工智能|know,ml,plan,agent","AL · 算法基础|alg,dp,galg,theory","AR · 体系结构与组织|cpu,pipe,mem",
            "DM · 数据管理|sql,txn,warehouse,ddb","FPL · 程序设计语言基础|paradigm,types,comp","GIT · 图形与交互技术|geom,render,anim",
            "HCI · 人机交互|ui,ux,access,hai","MSF · 数学与统计基础|proof,linear,prob,stat","NC · 网络与通信|net,transport,rout",
            "OS · 操作系统|os,concur,vm,file","PDC · 并行与分布式计算|par,hpc,dist,cons","SDF · 软件开发基础|code,abstract,debug",
            "SE · 软件工程|req,arch,testing,proj","SEC · 安全|sec,auth,secure","SEP · 社会、伦理与职业|ethic,gov,comm",
            "SF · 系统基础|binary,mem,perf,virt","SPD · 专用平台开发|web,mobile,mcu,xr"},
        new[]{
            "APP · 应用领域|aisci,edu,bioinfo","AUD · 音频与语音|signal,audio,asr","CMS · 认知建模与认知系统|cog,know",
            "CSO · 约束满足与优化|solver,integer,opt","CV · 计算机视觉|vision,vision3d,multi","DMKM · 数据挖掘与知识管理|mine,kg,reco",
            "GTEP · 博弈与经济机制|game,mas","HAI · 人与人工智能|hai,fair,align","KRR · 知识表示与推理|know,kg,neurosym",
            "MAS · 多智能体系统|mas,agent,selfimprove","ML · 机器学习|ml,learnth,nn,pretrain","NLP · 自然语言处理|nlp,att,langtask",
            "PEAI · 人工智能哲学与伦理|ethic,fair,align","PRS · 规划、路径与调度|plan,galg,sched","ROB · 智能机器人|robot,slam,embodied",
            "RU · 不确定性推理|pgm,bayes,prob","SO · 搜索与优化|search,heur,evol"}
    };
    FrameworkElement CoveragePanel(FormWindow dialog,Profile profile){
        var catalog=profile.M;
        bool byArea=catalog.Data.IsMath||catalog.Data.IsPhysics;
        var frameworks=U.Select(byArea?catalog.Areas:new[]{"CC2020 · 7 个计算学科","CS2023 · 17 个知识领域","AAAI-27 · 17 个研究方向"});
        var rows=U.Col();var content=U.Col(frameworks,rows);content.Visibility=Visibility.Collapsed;
        Action rebuild=()=>{
            rows.Children.Clear();
            Action<string,Topic[]> row=(name,topics)=>{
                var first=topics[0];
                var label=U.Col(U.T(name,13,U.Ink,true),U.Margin(U.T(U.Join(topics.Select(t=>t.Name)),12,U.Soft),0,3,0,0));
                var go=U.Flat("定位  →",()=>{
                    dialog.DialogResult=true;
                    if(page=="模板库"||page=="跨学科同步")OpenSubject(profile,"路线图",first);
                    else FocusTopic(first);
                },U.Aqua);
                rows.Children.Add(U.Margin(U.End(label,go),0,7,0,7));rows.Children.Add(U.Line());
            };
            if(byArea){
                string area=catalog.Areas[frameworks.SelectedIndex];
                foreach(var branch in catalog.Topics.Where(t=>t.Area==area&&t.Id.StartsWith(catalog.Data.IsMath?"m_":"p_",StringComparison.Ordinal)).GroupBy(t=>t.Branch))
                    row(branch.Key,branch.ToArray());
            }else foreach(string item in Coverage[frameworks.SelectedIndex]){
                var cells=item.Split('|');row(cells[0],cells[1].Split(',').Select(id=>catalog.Index[id]).ToArray());
            }
        };
        frameworks.SelectionChanged+=(s,e)=>rebuild();rebuild();
        var toggle=U.Button(byArea?"查看"+profile.DisplayName+"分支索引":"查看领域覆盖索引",()=>content.Visibility=content.Visibility==Visibility.Visible?Visibility.Collapsed:Visibility.Visible);
        toggle.HorizontalAlignment=HorizontalAlignment.Left;
        return U.Col(U.Margin(toggle,0,4,0,8),content);
    }
}
}
