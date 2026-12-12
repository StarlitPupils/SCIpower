using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Orbit {
// Static geometry is rendered only on layout changes. Small, separate WPF
// layers animate the stars and satellites without repainting the entire sky.
internal sealed class StarField:FrameworkElement {
    readonly bool chamber;
    readonly int seed;
    public StarField(bool compact=false,int seed=1274){this.seed=seed;IsHitTestVisible=false;ClipToBounds=true;chamber=compact;}
    static RadialGradientBrush Halo(string color){
        var c=U.B(color).Color;
        return new RadialGradientBrush(c,Color.FromArgb(0,c.R,c.G,c.B));
    }
    protected override void OnRender(DrawingContext dc){
        double w=ActualWidth,h=ActualHeight;if(w<=0||h<=0)return;
        var random=new Random(seed);
        var blue=Halo(chamber?"#6024548C":"#4A174575");var violet=Halo("#463A307E");
        dc.DrawEllipse(blue,null,new Point(w*.8,h*.14),w*.68,Math.Max(h*.5,150));
        dc.DrawEllipse(violet,null,new Point(w*.19,h*.83),w*.62,h*.56);
        double r=Math.Max(1.35*w,1.5*h);
        var planet=new Point(w*.68,h*.91+r);
        if(!chamber){
            // A grazing, backlit horizon below the subject cards.
            dc.DrawEllipse(Halo("#452D9AD7"),null,new Point(w*.68,h*.96),w*.5,h*.3);
            var shadow=new RadialGradientBrush(U.B("#030919").Color,U.B("#0A2040").Color);
            for(int j=8;j>=1;j--)dc.DrawEllipse(null,new Pen(U.B("#09287FCB"),j*j*1.4),planet,r,r);
            dc.DrawEllipse(shadow,new Pen(U.B("#815BB9E7"),1.3),planet,r,r);
        }
        int count=(int)Math.Min(1900,w*h/(chamber?520:1950));
        var shine=Halo("#9A68D7FF");var ray=new Pen(U.B("#887BCBFF"),.65);
        for(int i=0;i<count;i++){
            double x=random.NextDouble()*w,y=random.NextDouble()*h;
            var pos=new Point(x,y);if(!chamber&&(pos-planet).LengthSquared<r*r)continue;
            var light=random.NextDouble();
            if(light>.979){
                dc.DrawEllipse(shine,null,pos,8,8);
                dc.DrawLine(ray,new Point(x-4,y),new Point(x+4,y));
                dc.DrawLine(ray,new Point(x,y-4),new Point(x,y+4));
            }
            var dot=light>.86?"#B6C4F7FF":light>.55?"#737AC7F8":"#43589FBF";
            double radius=light>.98?1.4:light>.6?.86:.57;
            dc.DrawEllipse(U.B(dot),null,pos,radius,radius);
        }
        if(chamber||w<785)return;
        var constellation=new[]{new Point(.50,87),new Point(.565,77),new Point(.598,104),new Point(.652,86),
            new Point(.693,113),new Point(.724,106),new Point(.756,73)};
        var line=new Pen(U.B("#484B9AD8"),.8);
        for(int i=0;i<constellation.Length;i++){
            var a=constellation[i];a.X*=w;
            if(i>0){var b=constellation[i-1];b.X*=w;dc.DrawLine(line,b,a);}
            dc.DrawEllipse(shine,null,a,6,6);dc.DrawEllipse(U.B("#ACBCEDFF"),null,a,1.5,1.5);
        }
    }
}
#if !SETUP
// Subject emblems share an orbital grid and the animated scan path.
internal sealed class AtlasArt : FrameworkElement {
    public bool Mathematics,Physics;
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
        double x=w*(w<390?.80:.762),y=h*.42,r=Math.Min(h*.315,w*.172);
        var grid=P(30,84,202,224,.65);var cross=P(80,93,213,234,.8);
        for(double i=x%100;i<w;i+=100)for(double j=y%75;j<h;j+=75){
            dc.DrawLine(cross,new Point(i-3,j),new Point(i+3,j));dc.DrawLine(cross,new Point(i,j-3),new Point(i,j+3));}
        var haze=new RadialGradientBrush(U.B(Mathematics?"#AE4C5DCD":"#AE147EA9").Color,Color.FromArgb(0,26,102,139));
        dc.DrawEllipse(haze,null,new Point(x,y),r*1.9,r*1.55);
        if(Physics){DrawAccretion(dc,x,y,r);dc.Pop();return;}
        Ring(dc,x,y,r*1.68,r*.54,-24,P(166,89,221,237,.85));
        Ring(dc,x,y,r*1.54,r*.71,28,P(90,87,173,209,.7));
        Ring(dc,x,y,r*1.22,r*1.15,-8,grid);
        if(Mathematics){
            DrawMobius(dc,x,y,r*.91);dc.Pop();return;
        }
        dc.DrawEllipse(new RadialGradientBrush(Color.FromRgb(9,42,87),Color.FromRgb(8,71,91)),new Pen(U.B("#4F7D85"),.8),new Point(x,y),r*.99,r*.99);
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
    static void DrawAccretion(DrawingContext dc,double x,double y,double r){
        var center=new Point(x,y);
        var halo=new RadialGradientBrush(Color.FromRgb(57,235,235),Color.FromArgb(0,30,163,180));
        dc.DrawEllipse(halo,null,center,1.65*r,1.65*r);
        dc.PushTransform(new RotateTransform(-22,x,y));
        var rng=new Random(413);
        for(int i=0;i<22;i++){
            double t=i/21d;
            Ring(dc,x,y,(.88+t*.85)*r,(.18+t*.19)*r,0,P((byte)(155-125*t),93,230,236,.6));
        }
        for(int i=0;i<13;i++)Ring(dc,x,y,r*(.72+.018*i),r*(.72+.018*i),0,P((byte)(158-11*i),105,250,235,1.4));
        dc.DrawEllipse(U.B("#040C20"),P(245,202,255,249,1.8),center,r*.705,r*.705);
        var ice=U.B("#BAFFED");var cyan=U.B("#54DEE0");var gold=U.B("#EABB70");
        // Foreground disk with a brighter inner rim and a lensed upper arc.
        for(int i=0;i<19;i++){
            double t=i/18d;
            var rim=P((byte)(134-116*t),255,207,123,.86);
            var curve=new StreamGeometry();
            using(var g=curve.Open()){
                g.BeginFigure(new Point(x-1.55*r,y+.01*r),false,false);
                g.BezierTo(new Point(x-.85*r,y+.03*r),new Point(x-1.12*r,y-(1+.24*t)*r),new Point(x,y-(.76+.19*t)*r),true,true);
                g.BezierTo(new Point(x+1.12*r,y-(1+.24*t)*r),new Point(x+.85*r,y+.03*r),new Point(x+1.55*r,y+.01*r),true,true);
            }
            dc.DrawGeometry(null,rim,curve);
        }
        for(int i=0;i<2100;i++){
            double t=rng.NextDouble(),a=rng.NextDouble()*Math.PI;
            double u=(.59+1.14*t)*r*Math.Cos(a),v=r*((.14+.20*t)*Math.Sin(a)+.04*(rng.NextDouble()-.5));
            var brush=i%5==0?ice:i%3==0?cyan:gold;
            dc.DrawEllipse(brush,null,new Point(x+u,y+v),(.4+r/100)*(1-.6*t),.46);
        }
        dc.Pop();
    }
    static void DrawMobius(DrawingContext dc,double x,double y,double r){
        dc.PushTransform(new RotateTransform(24,x,y));
        Func<double,double,Point> point=(t,v)=>{
            double rho=1+v*Math.Cos(t/2);
            return new Point(x+r*rho*Math.Cos(t),y+r*(.58*rho*Math.Sin(t)+.815*v*Math.Sin(t/2)));
        };
        const int slices=144;
        foreach(int i in Enumerable.Range(0,slices).OrderBy(k=>Math.Sin(k*Tau/slices))){
            double t=i*Tau/slices,next=(i+1)*Tau/slices,light=.5+.5*Math.Sin(t);
            var line=P((byte)(110+108*light),(byte)(125+53*light),(byte)(160+60*light),255,.82);
            var rim=P((byte)(155+100*light),180,251,255,1.75);
            dc.DrawLine(line,point(t,-.38),point(t,.38));
            for(int j=-6;j<=6;j++){
                double v=.38*j/6;
                dc.DrawLine(Math.Abs(j)==6?rim:line,point(t,v),point(next,v));
            }
            if(i%24==0)dc.DrawEllipse(U.B("#D9F8FF"),null,point(t,.38),2.5,2.5);
        }
        dc.Pop();
    }
}
#endif
}
