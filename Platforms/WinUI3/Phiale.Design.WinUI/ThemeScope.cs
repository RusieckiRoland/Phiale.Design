using System;
using Microsoft.UI.Xaml;
namespace Phiale.Design.WinUI;
/// <summary>Selects declarative token dictionaries. Never creates brushes or assigns control styles.</summary>
public static class ThemeScope
{
    public static readonly DependencyProperty ModeProperty = DependencyProperty.RegisterAttached("Mode", typeof(string), typeof(ThemeScope), new PropertyMetadata("System", Changed));
    private static readonly DependencyProperty DictionaryProperty = DependencyProperty.RegisterAttached("Dictionary", typeof(ResourceDictionary), typeof(ThemeScope), new PropertyMetadata(null));
    public static string GetMode(DependencyObject element) => (string)element.GetValue(ModeProperty);
    public static void SetMode(DependencyObject element, string mode) => element.SetValue(ModeProperty, mode);
    private static void Changed(DependencyObject value, DependencyPropertyChangedEventArgs args)
    {
        if (value is not FrameworkElement root) throw new ArgumentException("A native FrameworkElement scope is required.");
        var hadScope=root.GetValue(DictionaryProperty) is ResourceDictionary;
        if (root.GetValue(DictionaryProperty) is ResourceDictionary old) root.Resources.MergedDictionaries.Remove(old);
        root.ClearValue(DictionaryProperty);
        var mode = args.NewValue as string;
        if (mode == "HighContrastBlack") {
            var dictionary = new ResourceDictionary { Source = new Uri("ms-appx:///Phiale.Design.WinUI/Themes/HighContrastBlack.Scope.xaml") };
            root.Resources.MergedDictionaries.Add(dictionary); root.SetValue(DictionaryProperty, dictionary);
        }
        var requested=mode == "Dark" ? ElementTheme.Dark : mode is "Light" or "HighContrastBlack" ? ElementTheme.Light : ElementTheme.Default;
        // WinUI caches ThemeResource values when the native theme stays Light.
        // Invalidate that cache after changing the owned fixed-palette dictionary.
        if ((hadScope || mode=="HighContrastBlack") && root.RequestedTheme==requested)
            root.RequestedTheme=root.ActualTheme==ElementTheme.Dark ? ElementTheme.Light : ElementTheme.Dark;
        root.RequestedTheme=requested;
    }
}
