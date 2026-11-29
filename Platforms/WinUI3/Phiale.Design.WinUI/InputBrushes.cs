using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
namespace Phiale.Design.WinUI;
public static class InputBrushes
{
    public static Brush CreateCylinderFade(FrameworkElement owner,bool top)
    {
        var surface=((SolidColorBrush)DesignResources.FindBrush(owner,"Surface.Base")).Color;
        var clear=Windows.UI.Color.FromArgb(0,255,255,255);
        double N(string role)=>DesignResources.FindDouble(owner,"Phiale.Design.Ratio.Cylinder.Fade."+role);
        var brush=new LinearGradientBrush { StartPoint=new Point(0,0),EndPoint=new Point(0,1) };
        void Stop(Windows.UI.Color color,double offset)=>brush.GradientStops.Add(new GradientStop { Color=color,Offset=offset });
        if(top){Stop(surface,0);Stop(surface,N("TopOpaque"));Stop(clear,N("TopClear"));Stop(clear,1);}
        else{Stop(clear,0);Stop(clear,N("BottomClear"));Stop(surface,N("BottomOpaque"));Stop(surface,1);}
        return brush;
    }
}
