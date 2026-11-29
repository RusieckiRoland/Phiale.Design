using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;

namespace Phiale.Design.WinUI;

/// <summary>Clips a template element to its composition bounds as it is arranged.</summary>
public static class LayoutClip
{
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(LayoutClip), new PropertyMetadata(false, Apply));

    public static bool GetIsEnabled(DependencyObject element) => (bool)element.GetValue(IsEnabledProperty);
    public static void SetIsEnabled(DependencyObject element, bool value) => element.SetValue(IsEnabledProperty, value);

    private static void Apply(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is not UIElement element) return;

        var visual = ElementCompositionPreview.GetElementVisual(element);
        visual.Clip = args.NewValue is true ? visual.Compositor.CreateInsetClip() : null;
    }
}
