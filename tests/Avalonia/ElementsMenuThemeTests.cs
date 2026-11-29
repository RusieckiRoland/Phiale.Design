using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using NUnit.Framework;
using Phiale.Design.Avalonia;
namespace Design.Avalonia.Tests;
public class ElementsMenuThemeTests
{
    [AvaloniaTest]
    public void MenuCheckboxMatchesWpfMarkAndDisabledRolesAcrossThemes()
    {
        using var window = new TestWindow();
        window.TryFindResource("Phiale.Design.Style.CheckBox.Menu", out var theme);
        var check = new CheckBox { Theme=(ControlTheme)theme!, Content="Filter", Padding=new Thickness(8,7), IsChecked=true, HorizontalAlignment=global::Avalonia.Layout.HorizontalAlignment.Left };
        window.Content=check;
        foreach(var mode in new[] {ThemeVariant.Light,ThemeVariant.Dark,DesignThemeVariants.HighContrast})
        {
            window.RequestedThemeVariant=mode; TestWindow.Flush();window.UpdateLayout();
            var box=check.GetVisualDescendants().OfType<Border>().Single(item=>item.Name=="Box");
            var mark=check.GetVisualDescendants().OfType<global::Avalonia.Controls.Shapes.Path>().Single(item=>item.Name=="Mark");
            Assert.That(box.Bounds.Size,Is.EqualTo(new Size(16,16)));
            Assert.That(mark.StrokeThickness,Is.EqualTo(2));Assert.That(mark.IsVisible,Is.True);
            check.IsEnabled=false;TestWindow.Flush();
            window.TryFindResource("Phiale.Design.Brush.Disabled.Text",mode,out var disabled);
            Assert.That(check.Foreground,Is.EqualTo(disabled));Assert.That(mark.Stroke,Is.EqualTo(disabled));
            check.IsEnabled=true;check.IsChecked=false;TestWindow.Flush();Assert.That(mark.IsVisible,Is.False);
            check.IsChecked=true;
        }
    }
    [AvaloniaTest]
    public void OptionsGlyphUsesTheSameThreeHorizontalDotsAsWpf()
    {
        using var window=new TestWindow();window.TryFindResource("Phiale.Design.Style.OptionsGlyph",out var theme);
        var glyph=new ContentControl {Theme=(ControlTheme)theme!};window.Content=glyph;TestWindow.Flush();window.UpdateLayout();
        Assert.That(glyph.Width,Is.EqualTo(14));Assert.That(glyph.Height,Is.EqualTo(14));
        var path=glyph.GetVisualDescendants().OfType<global::Avalonia.Controls.Shapes.Path>().Single(item=>item.Name=="OptionsDots");
        var dots=((GeometryGroup)path.Data!).Children.Cast<EllipseGeometry>().ToArray();
        Assert.That(dots.Select(dot=>dot.Center),Is.EqualTo(new[]{new Point(3,7),new Point(7,7),new Point(11,7)}));
        Assert.That(dots.All(dot=>dot.RadiusX==1&&dot.RadiusY==1),Is.True);
    }
}
