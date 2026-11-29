using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using NUnit.Framework;
using Phiale.Design.Avalonia;
namespace Design.Avalonia.Tests;
public class ScrollBarParityTests
{
    [AvaloniaTest, TestCase(Orientation.Vertical), TestCase(Orientation.Horizontal)]
    public void TrackPagesDragsAndUsesWpfGeometryAcrossThemes(Orientation orientation)
    {
        using var window=new TestWindow();window.Width=800;window.Height=800;
        window.TryFindResource("Phiale.Design.Style.ScrollBar",window.ActualThemeVariant,out var theme);
        var bar=new ScrollBar { Theme=(ControlTheme)theme!,Orientation=orientation,Minimum=0,Maximum=1000,Value=500,ViewportSize=100,LargeChange=100,AllowAutoHide=false,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top };
        if(orientation==Orientation.Vertical)bar.Height=600;else bar.Width=600;
        window.Content=bar;
        foreach(var mode in new[]{ThemeVariant.Light,ThemeVariant.Dark,DesignThemeVariants.HighContrast})
        {
            window.RequestedThemeVariant=mode;bar.Value=500;TestWindow.Flush();window.UpdateLayout();
            var track=bar.GetVisualDescendants().OfType<Track>().Single();var thumb=track.Thumb!;
            Assert.That(orientation==Orientation.Vertical?bar.Bounds.Width:bar.Bounds.Height,Is.EqualTo(14));
            Assert.That(track.DecreaseButton,Is.Not.Null);Assert.That(track.IncreaseButton,Is.Not.Null);
            Click(window,track.DecreaseButton!);Assert.That(bar.Value,Is.EqualTo(400));
            Click(window,track.IncreaseButton!);Assert.That(bar.Value,Is.EqualTo(500));
            var start=thumb.TranslatePoint(new Point(thumb.Bounds.Width/2,thumb.Bounds.Height/2),window)!.Value;
            window.MouseDown(start,MouseButton.Left);window.MouseMove(start+(orientation==Orientation.Vertical?new Vector(0,30):new Vector(30,0)));window.MouseUp(start,MouseButton.Left);TestWindow.Flush();
            Assert.That(bar.Value,Is.GreaterThan(500),"Dragging toward the end increases the offset.");
            bar.Value=bar.Maximum;Click(window,track.DecreaseButton!);Assert.That(bar.Value,Is.EqualTo(900));
            bar.Value=0;Click(window,track.IncreaseButton!);Assert.That(bar.Value,Is.EqualTo(100));
            bar.Maximum=30000000;bar.ViewportSize=600;bar.Value=bar.Maximum/2;TestWindow.Flush();window.UpdateLayout();
            Assert.That(orientation==Orientation.Vertical?thumb.Bounds.Height:thumb.Bounds.Width,Is.EqualTo(8).Within(.1),"WPF reference minimum at a very large extent.");
            bar.Maximum=1000;bar.ViewportSize=100;
        }
    }
    private static void Click(TestWindow window,Control target)
    {
        TestWindow.Flush();window.UpdateLayout();var p=target.TranslatePoint(new Point(target.Bounds.Width/2,target.Bounds.Height/2),window)!.Value;
        window.MouseMove(p);window.MouseDown(p,MouseButton.Left);window.MouseUp(p,MouseButton.Left);TestWindow.Flush();
    }
}
