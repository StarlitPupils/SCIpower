using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Orbit {
internal static class Motion {
    public static void Arrive(FrameworkElement element){
        if(!SystemParameters.ClientAreaAnimation)return;
        var lift=new TranslateTransform();element.RenderTransform=lift;
        lift.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(5,0,TimeSpan.FromMilliseconds(180)){FillBehavior=FillBehavior.Stop});
        element.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.84,1,TimeSpan.FromMilliseconds(180)){FillBehavior=FillBehavior.Stop});
    }
    public static void Scan(Grid hero){
        if(!SystemParameters.ClientAreaAnimation)return;
        var overlay=new Canvas{IsHitTestVisible=false,ClipToBounds=true};hero.Children.Add(overlay);
        var sweep=new Rectangle{Height=28,Fill=new LinearGradientBrush(Color.FromArgb(0,45,217,243),Color.FromArgb(32,45,217,243),90)};
        overlay.Children.Add(sweep);var travel=new TranslateTransform();sweep.RenderTransform=travel;
        var dot=new Ellipse{Width=7,Height=7,Fill=U.B("#9BFBFF"),Stroke=U.B("#37C5E8"),StrokeThickness=2};
        var motion=new TranslateTransform();dot.RenderTransform=motion;overlay.Children.Add(dot);
        Action run=()=>{
            double w=hero.ActualWidth,h=hero.ActualHeight;if(w<1||h<1)return;
            sweep.Width=w*.45;Canvas.SetLeft(sweep,w*.55);
            travel.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(-30,h,TimeSpan.FromSeconds(6)){RepeatBehavior=RepeatBehavior.Forever});
            double r=Math.Min(h*.34,w*.18);double cx=w*.77,cy=h*.48;
            var geometry=new StreamGeometry();
            using(var ctx=geometry.Open()){
                for(int i=0;i<=100;i++){
                    double a=2*Math.PI*i/100,px=r*1.68*Math.Cos(a),py=r*.54*Math.Sin(a),tilt=-24*Math.PI/180;
                    var p=new Point(cx+px*Math.Cos(tilt)-py*Math.Sin(tilt)-3.5,cy+px*Math.Sin(tilt)+py*Math.Cos(tilt)-3.5);
                    if(i==0)ctx.BeginFigure(p,false,false);else ctx.LineTo(p,true,false);
                }
            }
            var path=geometry.GetFlattenedPathGeometry();path.Freeze();
            motion.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimationUsingPath{PathGeometry=path,Source=PathAnimationSource.X,Duration=TimeSpan.FromSeconds(12),RepeatBehavior=RepeatBehavior.Forever});
            motion.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimationUsingPath{PathGeometry=path,Source=PathAnimationSource.Y,Duration=TimeSpan.FromSeconds(12),RepeatBehavior=RepeatBehavior.Forever});
        };
        hero.SizeChanged+=(s,e)=>run();hero.Loaded+=(s,e)=>run();
        hero.Unloaded+=(s,e)=>{travel.BeginAnimation(TranslateTransform.YProperty,null);motion.BeginAnimation(TranslateTransform.XProperty,null);motion.BeginAnimation(TranslateTransform.YProperty,null);};
    }
}
}
