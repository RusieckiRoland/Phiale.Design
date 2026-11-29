using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.NUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.VisualTree;
using NUnit.Framework;
using Phiale.Design.Avalonia;
namespace Design.Avalonia.Tests;
public class PortedWorkspaceTests
{
    private static readonly ThemeVariant[] Modes={ThemeVariant.Light,ThemeVariant.Dark,DesignThemeVariants.HighContrast};
    private static T Resource<T>(Control control,string key)
    {
        Assert.That(control.TryFindResource("Phiale.Design."+key,control.ActualThemeVariant,out var value),Is.True,key);
        return (T)value!;
    }
    private static Color ColorOf(IBrush? brush) => ((ISolidColorBrush)brush!).Color;
    [AvaloniaTest]
    public void PortedSurfacesSegmentsAndButtonsUseSharedTokensInEveryTheme()
    {
        using var window=new TestWindow();
        var panel=new Border { Theme=Resource<ControlTheme>(window,"Style.Panel.Surface"),Width=350,Height=150 };
        var header=new Border {Theme=Resource<ControlTheme>(window,"Style.Panel.Header"),Height=34};
        var primary=new Button {Theme=Resource<ControlTheme>(window,"Style.Button.Primary"),Content="Save"};
        var secondary=new Button {Theme=Resource<ControlTheme>(window,"Style.Button.Secondary"),Content="Cancel"};
        var first=new ToggleButton {Theme=Resource<ControlTheme>(window,"Style.SegmentedChoice"),Content="First",IsChecked=true,Classes={"first"}};
        var last=new ToggleButton {Theme=Resource<ControlTheme>(window,"Style.SegmentedChoice"),Content="Last",Classes={"last"}};
        var success=new Border {Theme=Resource<ControlTheme>(window,"Style.Notification.Success"),Height=50};
        var warning=new Border {Theme=Resource<ControlTheme>(window,"Style.Notification.Warning"),Height=50};
        window.Content=new StackPanel {Children={panel,header,primary,secondary,new StackPanel{Orientation=global::Avalonia.Layout.Orientation.Horizontal,Children={first,last}},success,warning}};
        foreach(var mode in Modes)
        {
            window.RequestedThemeVariant=mode;TestWindow.Flush();window.UpdateLayout();
            Assert.That(panel.CornerRadius,Is.EqualTo(Resource<CornerRadius>(panel,"Radius.Panel.Surface")));
            Assert.That(ColorOf(panel.Background),Is.EqualTo(ColorOf(Resource<IBrush>(panel,"Brush.Surface.Workspace"))));
            Assert.That(ColorOf(header.Background),Is.EqualTo(ColorOf(Resource<IBrush>(header,"Brush.Surface.Header"))));
            Assert.That(primary.CornerRadius,Is.EqualTo(new CornerRadius(5)));
            Assert.That(ColorOf(primary.Background),Is.EqualTo(ColorOf(Resource<IBrush>(primary,"Brush.Action.Primary.Fill"))));
            var selected=first.GetVisualDescendants().OfType<ContentPresenter>().Single(c=>c.Name=="PART_ContentPresenter");
            Assert.That(ColorOf(selected.Background),Is.EqualTo(ColorOf(Resource<IBrush>(first,"Brush.Action.Primary.Fill"))));
            Assert.That(ColorOf(selected.Foreground),Is.EqualTo(ColorOf(Resource<IBrush>(first,"Brush.Action.Primary.Text"))));
            Assert.That(first.CornerRadius,Is.EqualTo(Resource<CornerRadius>(first,"Radius.Segmented.First")));
            Assert.That(last.CornerRadius,Is.EqualTo(Resource<CornerRadius>(last,"Radius.Segmented.Last")));
            Assert.That(ColorOf(success.Background),Is.EqualTo(ColorOf(Resource<IBrush>(success,"Brush.Success.Fill"))));
            Assert.That(ColorOf(warning.Background),Is.EqualTo(ColorOf(Resource<IBrush>(warning,"Brush.Notification.Warning.Fill"))));
            primary.IsEnabled=false;TestWindow.Flush();
            Assert.That(ColorOf(primary.Foreground),Is.EqualTo(ColorOf(Resource<IBrush>(primary,"Brush.Disabled.Text"))));
            primary.IsEnabled=true;
            foreach(var scale in new[]{1.0,1.5})
            {
                using var bitmap=new RenderTargetBitmap(new PixelSize((int)(window.ClientSize.Width*scale),(int)(window.ClientSize.Height*scale)),new Vector(96*scale,96*scale));
                bitmap.Render(window);
                var dir=System.IO.Path.Combine(TestContext.CurrentContext.WorkDirectory,"port-workspace");System.IO.Directory.CreateDirectory(dir);
                bitmap.Save(System.IO.Path.Combine(dir,mode.Key+"-"+(int)(scale*100)+".png"));
            }
        }
    }
}
