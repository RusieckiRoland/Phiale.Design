using System;
using System.Windows;
using System.Windows.Media;

namespace Phiale.Design.Wpf;

/// <summary>Reads token roles from the resources that apply to an element, for the theme selected by <see cref="ThemeScope"/>.</summary>
public static class DesignResources
{
    public const string RolePrefix = "Phiale.Design.";

    /// <summary>Light, Dark or HighContrast: the variant that <see cref="ThemeScope.Mode"/> selects for <paramref name="element"/>.</summary>
    public static string GetThemeVariant(DependencyObject element)
    {
        var mode = ThemeScope.GetMode(element);
        return mode is "Dark" or "HighContrast" ? mode : "Light";
    }

    /// <summary>The brush of a brush role, for example <c>Border.Input</c>, in the theme that applies to <paramref name="element"/>.</summary>
    public static Brush FindBrush(FrameworkElement element, string role)
    {
        var key = RolePrefix + "Brush." + role + "." + GetThemeVariant(element);
        return element.TryFindResource(key) as Brush
            ?? throw new InvalidOperationException("Design token not found: " + key + ". Merge Phiale.Design.Wpf Themes/Palette.xaml into the application resources.");
    }

    /// <summary>A numeric token by its full key, for example <c>Phiale.Design.Size.Field.Height.Normal</c>.</summary>
    public static double FindDouble(FrameworkElement element, string key) =>
        element.TryFindResource(key) is double value
            ? value
            : throw new InvalidOperationException("Design token not found: " + key + ". Merge Phiale.Design.Wpf Themes/Palette.xaml into the application resources.");
    public static FontWeight FindFontWeight(FrameworkElement element,string key) => element.TryFindResource(key) is FontWeight value ? value : throw new InvalidOperationException("Design font weight not found: "+key);
}
