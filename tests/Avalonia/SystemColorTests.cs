using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Media;
using Phiale.Design.Avalonia;
using NUnit.Framework;
namespace Design.Avalonia.Tests;
public class SystemColorTests
{
    [DllImport("user32.dll",ExactSpelling=true)] private static extern uint GetSysColor(int index);
    [AvaloniaTest]
    public void HighContrastUsesTheSameNativeRolesAsWpfOnWindowsAndFallbackElsewhere()
    {
        using var window=new TestWindow();window.Scope.RequestedThemeVariant=DesignThemeVariants.HighContrast;TestWindow.Flush();
        foreach(var item in new[]{("Surface.Base",5,Colors.Black),("Text.Primary",8,Colors.White),("Focus.Ring",13,Colors.Yellow),("Disabled.Text",17,Colors.White)})
        {
            var expected=item.Item3;
            if(OperatingSystem.IsWindows()){var c=GetSysColor(item.Item2);expected=Color.FromRgb((byte)c,(byte)(c>>8),(byte)(c>>16));}
            Assert.That(window.Scope.TryFindResource("Phiale.Design.Brush."+item.Item1,DesignThemeVariants.HighContrast,out var value),Is.True);
            Assert.That(((ISolidColorBrush)value!).Color,Is.EqualTo(expected),item.Item1);
        }
    }
}
