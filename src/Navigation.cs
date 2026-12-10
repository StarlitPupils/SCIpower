using System;
using System.Collections.Generic;
using System.Windows.Input;
using System.Windows.Threading;

namespace Orbit {
internal partial class MainWindow {
    readonly Stack<Action> backStack=new Stack<Action>();
    void Remember(){
        var previous=subject;string tab=page,topic=selectedTopic,axis=selectedArea,area=mapArea,branch=mapBranch;
        string search=librarySearch,category=libraryCategory,sort=libraryOrder,poolQ=poolSearch,poolA=poolArea,mapQ=treeSearch;
        int roadmap=roadTab, poolN=poolPage, routeN=routePage,level=levelFilter;
        double zoom=mapZoom,scroll=scroller.VerticalOffset;bool pool=poolMode;
        backStack.Push(()=>{
            subject=previous;page=tab;selectedTopic=topic;selectedArea=axis;mapArea=area;mapBranch=branch;
            librarySearch=search;libraryCategory=category;libraryOrder=sort;poolSearch=poolQ;poolArea=poolA;treeSearch=mapQ;
            roadTab=roadmap;poolPage=poolN;routePage=routeN;levelFilter=level;mapZoom=zoom;poolMode=pool;
            Render();Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>scroller.ScrollToVerticalOffset(scroll)));
        });
    }
    void GoBack(){if(backStack.Count>0){note.Visibility=System.Windows.Visibility.Collapsed;backStack.Pop()();}}
    void BackKey(object sender,KeyEventArgs e){
        if(e.Key==Key.System&&e.SystemKey==Key.Left&&Keyboard.Modifiers==ModifierKeys.Alt){GoBack();e.Handled=true;}
    }
}
}
