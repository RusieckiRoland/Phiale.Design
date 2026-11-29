using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI.ViewManagement;

namespace Phiale.Design.WinUI;

/// <summary>Reads token roles from the resources that apply to an element, for the theme of that element.</summary>
public static class DesignResources
{
    public const string RolePrefix = "Phiale.Design.";
    private static readonly AccessibilitySettings Accessibility = new();

    /// <summary>Light, Dark or HighContrast (system high contrast).</summary>
    public static string GetThemeVariant(FrameworkElement element) =>
        Accessibility.HighContrast ? "HighContrast" : element.ActualTheme == ElementTheme.Dark ? "Dark" : "Light";

    /// <summary>The brush of a brush role, for example <c>Border.Input</c>, in the theme that applies to <paramref name="element"/>.</summary>
    public static Brush FindBrush(FrameworkElement element, string role)
    {
        var key = RolePrefix + "Brush." + role;
        return Find(element, key) as Brush
            ?? throw new InvalidOperationException("Design token not found: " + key + ". Merge Phiale.Design.WinUI Themes/Palette.xaml into the application resources.");
    }

    /// <summary>A numeric token by its full key, for example <c>Phiale.Design.Size.Field.Height.Normal</c>.</summary>
    public static double FindDouble(FrameworkElement element, string key) =>
        Find(element, key) is double value
            ? value
            : throw new InvalidOperationException("Design token not found: " + key + ". Merge Phiale.Design.WinUI Themes/Palette.xaml into the application resources.");

    // ResourceDictionary lookups in code ignore the element theme, so the theme dictionaries are walked explicitly:
    // the element and its ancestors first (a scope may carry its own dictionary), then the application.
    private static object? Find(FrameworkElement element, string key)
    {
        var variant = GetThemeVariant(element);
        for (DependencyObject? current = element; current != null; current = VisualTreeHelper.GetParent(current))
            if (current is FrameworkElement fe && TryGet(fe.Resources, key, variant, out var found)) return found;
        return Application.Current != null && TryGet(Application.Current.Resources, key, variant, out var app) ? app : null;
    }

    private static bool TryGet(ResourceDictionary dictionary, string key, string variant, out object? value)
    {
        // ResourceDictionary.TryGetValue resolves theme dictionaries itself, but for the theme of the application and also through
        // the merged dictionaries, not for the theme of the element that asks. So the explicit theme dictionary goes first, then the
        // merged dictionaries (the last one wins, as in XAML), and the plain lookup is the last resort.
        if (dictionary.ThemeDictionaries.TryGetValue(variant, out var themed) && themed is ResourceDictionary theme && TryGet(theme, key, variant, out value))
            return true;
        for (int i = dictionary.MergedDictionaries.Count - 1; i >= 0; i--)
            if (TryGet(dictionary.MergedDictionaries[i], key, variant, out value)) return true;
        return dictionary.TryGetValue(key, out value);
    }
    public static Windows.UI.Text.FontWeight FindFontWeight(FrameworkElement element,string key) => Find(element,key) is Windows.UI.Text.FontWeight value ? value : throw new InvalidOperationException("Design font weight not found: "+key);
}
