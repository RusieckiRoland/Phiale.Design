using Avalonia;
using Avalonia.Media;
namespace Phiale.Design.Avalonia;
public static class InputBrushes
{
    public static IBrush CreateCylinderFade(StyledElement owner, bool top)
    {
        var surface = ((ISolidColorBrush)DesignResources.FindBrush(owner, "Surface.Base")).Color;
        var clear = Color.FromArgb(0, 255, 255, 255);
        double N(string role) => DesignResources.FindDouble(owner, "Phiale.Design.Ratio.Cylinder.Fade." + role);
        return new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops = top ? new GradientStops { new GradientStop(surface, 0), new GradientStop(surface, N("TopOpaque")), new GradientStop(clear, N("TopClear")), new GradientStop(clear, 1) }
                : new GradientStops { new GradientStop(clear, 0), new GradientStop(clear, N("BottomClear")), new GradientStop(surface, N("BottomOpaque")), new GradientStop(surface, 1) }
        };
    }
}
