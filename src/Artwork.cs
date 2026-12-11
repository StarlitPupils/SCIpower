using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Orbit {
internal sealed class OrbitMark : FrameworkElement {
    public OrbitMark(double size=37){Width=Height=size;IsHitTestVisible=false;}
    protected override void OnRender(DrawingContext dc){
        double k=ActualWidth/40;dc.PushTransform(new ScaleTransform(k,k));
        dc.DrawRoundedRectangle(U.B("#1F373B"),null,new Rect(0,0,40,40),10,10);
        var p=new Pen(U.B(U.Mint),1.6);
        dc.PushTransform(new RotateTransform(-40,20,20));dc.DrawEllipse(null,p,new Point(20,20),14,6);dc.Pop();
        dc.PushTransform(new RotateTransform(55,20,20));dc.DrawEllipse(null,new Pen(U.B("#6FBCC9"),1.0),new Point(20,20),12,5);dc.Pop();
        dc.DrawEllipse(U.B(U.Mint),null,new Point(20,20),3,3);dc.Pop();
    }
}
// Subject emblems share an orbital grid and the animated scan path.
internal sealed class AtlasArt : FrameworkElement {
    public bool Mathematics;
    struct Vertex {public Point P; public double Depth;}
    const double Tau=2*Math.PI;
    static Vertex Project(double lat,double lon,double radius,double x,double y) {
        double ripple=1+.035*Math.Cos(3*lon+2*lat)*Math.Cos(lat)+.025*Math.Sin(5*lat);
        double a=Math.Cos(lat)*Math.Cos(lon)*ripple, b=Math.Sin(lat)*ripple, c=Math.Cos(lat)*Math.Sin(lon)*ripple;
        double h=b*.94-c*.342,z=b*.342+c*.94;
        return new Vertex{P=new Point(x+(a*.94-h*.342)*radius,y+(a*.342+h*.94)*radius),Depth=z};
    }
    static Pen P(byte alpha,byte r,byte g,byte b,double width){
        var brush=new SolidColorBrush(Color.FromArgb(alpha,r,g,b));brush.Freeze();var pen=new Pen(brush,width);pen.Freeze();return pen;
    }
    static void Ring(DrawingContext dc,double x,double y,double rx,double ry,double angle,Pen p){
        dc.PushTransform(new RotateTransform(angle,x,y));dc.DrawEllipse(null,p,new Point(x,y),rx,ry);dc.Pop();
    }
    protected override void OnRender(DrawingContext dc){
        double w=ActualWidth,h=ActualHeight;if(w<10||h<10)return;
        dc.PushClip(new RectangleGeometry(new Rect(0,0,w,h)));
        double x=w*.77,y=h*.48,r=Math.Min(h*.34,w*.18);
        var grid=P(30,84,202,224,.65);var cross=P(80,93,213,234,.8);
        for(double i=w%25;i<w;i+=25)for(double j=15;j<h;j+=25)
            dc.DrawEllipse(U.B("#2C4F55"),null,new Point(i,j),.68,.68);
        for(double i=x%100;i<w;i+=100)for(double j=y%75;j<h;j+=75){
            dc.DrawLine(cross,new Point(i-3,j),new Point(i+3,j));dc.DrawLine(cross,new Point(i,j-3),new Point(i,j+3));}
        var haze=new RadialGradientBrush(Color.FromArgb(92,32,159,198),Color.FromArgb(0,26,102,139));
        dc.DrawEllipse(haze,null,new Point(x,y),r*1.9,r*1.55);
        Ring(dc,x,y,r*1.68,r*.54,-24,P(136,89,221,237,.85));
        Ring(dc,x,y,r*1.54,r*.71,28,P(90,87,173,209,.7));
        Ring(dc,x,y,r*1.22,r*1.15,-8,grid);
        if(Mathematics){
            DrawMobius(dc,x,y,r*.91);dc.Pop();return;
        }
        dc.DrawEllipse(new RadialGradientBrush(Color.FromRgb(20,85,105),Color.FromRgb(11,45,62)),new Pen(U.B("#4F7D85"),.8),new Point(x,y),r*.99,r*.99);
        const int rings=24,cols=60;
        var points=new Vertex[rings+1,cols];
        for(int i=0;i<=rings;i++)for(int j=0;j<cols;j++)
            points[i,j]=Project(-Math.PI/2+i*Math.PI/rings,(j+(i%2)*.5)*Tau/cols+.45,r,x,y);
        for(int i=1;i<rings;i++)for(int j=0;j<cols;j++){
            var a=points[i,j];if(a.Depth<-.02)continue;
            double lit=Math.Min(1,Math.Max(0,a.Depth*.64+.33*(1-(a.P.Y-y)/r)));
            var p=P((byte)(68+130*lit),(byte)(78+54*lit),(byte)(199+47*lit),(byte)(210+45*lit),.67);
            var right=points[i,(j+1)%cols];var down=points[i+1,j];var diagonal=points[i+1,(j+(i%2==0?-1:1)+cols)%cols];
            if(right.Depth>-.03)dc.DrawLine(p,a.P,right.P);
            if(down.Depth>-.03)dc.DrawLine(p,a.P,down.P);
            if(diagonal.Depth>-.03)dc.DrawLine(p,a.P,diagonal.P);
            if((i+j)%4==0)dc.DrawEllipse(U.B("#ACE6EF"),null,a.P,1.1,1.1);
        }
        // Visible near half of the inclined orbit, including its two satellites.
        dc.PushTransform(new RotateTransform(-24,x,y));
        Point last=new Point(x+r*1.68,y);
        var orbit=P(225,127,235,250,1.25);
        for(int i=1;i<=90;i++){
            double a=Math.PI*i/90;var next=new Point(x+r*1.68*Math.Cos(a),y+r*.54*Math.Sin(a));
            dc.DrawLine(orbit,last,next);last=next;
            if(i==21||i==79){dc.DrawEllipse(U.B("#DCF7FC"),null,next,2.8,2.8);dc.DrawEllipse(null,P(100,98,227,238,.8),next,5,5);}
        }
        dc.Pop();
        var tick=P(125,100,175,202,.75);
        for(int i=0;i<83;i++){double a=i*Tau/100+1;
            dc.DrawLine(tick,new Point(x+Math.Cos(a)*r*1.29,y+Math.Sin(a)*r*1.29),new Point(x+Math.Cos(a)*r*(i%5==0?1.34:1.31),y+Math.Sin(a)*r*(i%5==0?1.34:1.31)));}
        dc.Pop();
    }
    // Project a single half-twisted strip. Draw the rear cross sections first.
    static void DrawMobius(DrawingContext dc,double x,double y,double r){
        dc.PushTransform(new RotateTransform(24,x,y));
        Func<double,double,Point> point=(t,v)=>{
            double rho=1+v*Math.Cos(t/2);
            return new Point(x+r*rho*Math.Cos(t),y+r*(.58*rho*Math.Sin(t)+.815*v*Math.Sin(t/2)));
        };
        const int slices=144;
        foreach(int i in Enumerable.Range(0,slices).OrderBy(k=>Math.Sin(k*Tau/slices))){
            double t=i*Tau/slices,next=(i+1)*Tau/slices,light=.5+.5*Math.Sin(t);
            var line=P((byte)(75+100*light),84,222,223,.72);
            var rim=P((byte)(150+100*light),133,255,237,1.55);
            dc.DrawLine(line,point(t,-.38),point(t,.38));
            for(int j=-6;j<=6;j++){
                double v=.38*j/6;
                dc.DrawLine(Math.Abs(j)==6?rim:line,point(t,v),point(next,v));
            }
            if(i%24==0)dc.DrawEllipse(U.B("#C2FFFA"),null,point(t,.38),2.5,2.5);
        }
        dc.Pop();
    }
}
}
