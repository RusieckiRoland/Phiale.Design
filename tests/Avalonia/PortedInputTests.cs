using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Headless.NUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using NUnit.Framework;
using Phiale.Design.Avalonia;
namespace Design.Avalonia.Tests;
public class PortedInputTests
{
    private static ControlTheme Theme(Control control, string name) { Assert.That(control.TryFindResource("Phiale.Design.Style."+name,control.ActualThemeVariant,out var value),Is.True); return (ControlTheme)value!; }
    [AvaloniaTest]
    public void ComboBoxRetainsObjectLabelsAndUsesTokenPopupAndVectorChevronAcrossThemes()
    {
        using var window = new TestWindow();
        var box = new ComboBox { Width=250, ItemsSource=new[]{"First","Second"}, SelectedIndex=1 };
        box.Theme=Theme(window,"ComboBox"); window.Content=box;
        foreach(var mode in new[]{ThemeVariant.Light,ThemeVariant.Dark,DesignThemeVariants.HighContrast}) {
            window.RequestedThemeVariant=mode; TestWindow.Flush();window.UpdateLayout();
            var surface=box.GetVisualDescendants().OfType<Border>().Single(b=>b.Name=="PART_Surface");
            Assert.That(surface.CornerRadius,Is.EqualTo(new CornerRadius(5)));
            var chevron=box.GetVisualDescendants().OfType<global::Avalonia.Controls.Shapes.Path>().Single();
            Assert.That(chevron.Data,Is.Not.Null); Assert.That(chevron.StrokeThickness,Is.EqualTo(1.5));
            box.IsDropDownOpen=true;TestWindow.Flush();
            var popup=box.GetVisualDescendants().OfType<Popup>().Single();
            Assert.That(popup.Child,Is.TypeOf<Border>());var border=(Border)popup.Child!;
            Assert.That(border.CornerRadius,Is.EqualTo(surface.CornerRadius));
            Assert.That(box.SelectedItem,Is.EqualTo("Second"));
            box.IsDropDownOpen=false;TestWindow.Flush();
        }
    }
    [AvaloniaTest]
    public void PasswordAndScrollingUseDeclaredThemesWithoutNativeArrowButtons()
    {
        using var window=new TestWindow();
        var password=new TextBox{Theme=Theme(window,"Form.PasswordBox"),Text="sensitive"};
        var bar=new ScrollBar{Theme=Theme(window,"ScrollBar"),Orientation=global::Avalonia.Layout.Orientation.Vertical,Minimum=0,Maximum=100,Value=20,ViewportSize=10,Height=180};
        window.Content=new StackPanel{Children={password,bar}};TestWindow.Flush();window.UpdateLayout();
        Assert.That(password.PasswordChar,Is.Not.EqualTo('\0'));Assert.That(password.MinHeight,Is.EqualTo(44));
        var thumb=bar.GetVisualDescendants().OfType<Thumb>().Single();
        Assert.That(thumb.GetVisualDescendants().OfType<Border>().Single().CornerRadius,Is.EqualTo(new CornerRadius(5)));
        Assert.That(bar.GetVisualDescendants().OfType<RepeatButton>().Select(button=>button.Name),Is.EquivalentTo(new[]{"PART_PageUpButton","PART_PageDownButton"}));
        bar.Value=75;TestWindow.Flush();Assert.That(bar.Value,Is.EqualTo(75));
    }
}
