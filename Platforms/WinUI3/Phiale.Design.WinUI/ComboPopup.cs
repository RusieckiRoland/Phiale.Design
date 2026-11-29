using Microsoft.UI.Xaml;

namespace Phiale.Design.WinUI;

/// <summary>Insets for the list surface of a Design ComboBox.</summary>
public static class ComboPopup
{
    public static readonly DependencyProperty PaddingProperty = DependencyProperty.RegisterAttached(
        "Padding", typeof(Thickness), typeof(ComboPopup), new PropertyMetadata(default(Thickness)));

    public static Thickness GetPadding(DependencyObject element) => (Thickness)element.GetValue(PaddingProperty);
    public static void SetPadding(DependencyObject element, Thickness value) => element.SetValue(PaddingProperty, value);
}
