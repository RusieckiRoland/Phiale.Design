using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Phiale.Design.Avalonia;

/// <summary>Reads token roles from the resources that apply to an element, for the theme variant of that element.</summary>
public static class DesignResources
{
    public const string RolePrefix = "Phiale.Design.";

    /// <summary>Light, Dark or HighContrast.</summary>
    public static string GetThemeVariant(StyledElement element)
    {
        var variant = element.ActualThemeVariant;
        if (variant == DesignThemeVariants.HighContrast) return "HighContrast";
        return variant == global::Avalonia.Styling.ThemeVariant.Dark ? "Dark" : "Light";
    }

    /// <summary>The brush of a brush role, for example <c>Border.Input</c>, in the theme variant that applies to <paramref name="element"/>.</summary>
    public static IBrush FindBrush(StyledElement element, string role)
    {
        var key = RolePrefix + "Brush." + role;
        return TryFind(element, key, out var value) && value is IBrush brush
            ? brush
            : throw new InvalidOperationException("Design token not found: " + key + ". Include Phiale.Design.Avalonia Themes/Palette.axaml in the application resources.");
    }

    /// <summary>A numeric token by its full key, for example <c>Phiale.Design.Size.Field.Height.Normal</c>.</summary>
    public static double FindDouble(StyledElement element, string key) =>
        TryFind(element, key, out var value) && value is double number
            ? number
            : throw new InvalidOperationException("Design token not found: " + key + ". Include Phiale.Design.Avalonia Themes/Palette.axaml in the application resources.");
    private static bool TryFind(StyledElement element, string key, out object? value)
    {
        if (element.TryFindResource(key, element.ActualThemeVariant, out value)) return true;
        // Theme inheritance can change while an element is being detached. Its application tokens remain valid.
        return Application.Current != null && Application.Current.Resources.TryGetResource(key, GetThemeVariant(element) == "Dark" ? global::Avalonia.Styling.ThemeVariant.Dark : GetThemeVariant(element) == "HighContrast" ? DesignThemeVariants.HighContrast : global::Avalonia.Styling.ThemeVariant.Light, out value);
    }
    public static FontWeight FindFontWeight(StyledElement element,string key) => TryFind(element,key,out var value) && value is FontWeight weight ? weight : throw new InvalidOperationException("Design font weight not found: "+key);
}
