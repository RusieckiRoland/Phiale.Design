using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Phiale.Design.WinUI;

/// <summary>Passes disclosure direction to the declarative Design visual states.</summary>
public sealed class DirectionalChevron : Control
{
    public static readonly DependencyProperty DirectionProperty = DependencyProperty.Register(
        nameof(Direction), typeof(string), typeof(DirectionalChevron),
        new PropertyMetadata(">", Changed));
    public string Direction
    {
        get => (string)GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateDirection();
    }
    private static void Changed(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((DirectionalChevron)sender).UpdateDirection();
    private void UpdateDirection() => VisualStateManager.GoToState(this, Direction switch
    {
        "<" => "Left", "˄" => "Up", "˅" => "Down", _ => "Right"
    }, false);
}
