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

public class PanelSplitterTests
{
    [AvaloniaTest]
    public void SharedPanelThemeSupportsBothOrientationsAndAccessibleStates()
    {
        using var window = new TestWindow();
        Assert.That(window.TryFindResource("Phiale.Design.Style.Panel.Splitter", out var value), Is.True);
        var splitter = new Thumb { Theme = (ControlTheme)value!, Height = 200 };
        window.Content = new Grid { Children = { splitter } };
        foreach (var mode in new[] { ThemeVariant.Light, ThemeVariant.Dark, DesignThemeVariants.HighContrast })
        {
            window.RequestedThemeVariant = mode;
            TestWindow.Flush(); window.UpdateLayout();
            var track = splitter.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "Track");
            var grip = splitter.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "Grip");
            Assert.That(splitter.Width, Is.EqualTo(8));
            Assert.That(track.Width, Is.EqualTo(2));
            Assert.That(track.Opacity, Is.EqualTo(mode == DesignThemeVariants.HighContrast ? 1 : 0));
            Assert.That(grip.Bounds.Size, Is.EqualTo(new Size(4, 18)));
            Assert.That(grip.GetVisualDescendants().OfType<global::Avalonia.Controls.Shapes.Ellipse>().Count(), Is.EqualTo(3));
            splitter.Classes.Add("horizontal");
            TestWindow.Flush(); window.UpdateLayout();
            Assert.That(double.IsNaN(track.Width), Is.True);
            Assert.That(track.Height, Is.EqualTo(2));
            Assert.That(((RotateTransform)grip.RenderTransform!).Angle, Is.EqualTo(90));
            splitter.Classes.Remove("horizontal");
        }
        window.RequestedThemeVariant = ThemeVariant.Light;
        TestWindow.Flush(); window.UpdateLayout();
        var indicator = splitter.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "Track");
        splitter.Focus(NavigationMethod.Tab);
        TestWindow.Flush();
        Assert.That(splitter.IsFocused, Is.True);
        Assert.That(indicator.Opacity, Is.EqualTo(1), "keyboard focus must reveal the separator");
        splitter.Classes.Add("resizing");
        TestWindow.Flush();
        Assert.That(indicator.Opacity, Is.EqualTo(1));
    }
}
