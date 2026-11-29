using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

namespace Phiale.Design.Avalonia;

/// <summary>
/// Inherited design scope: density, interaction mode and touch preference. Same contract as the WPF scope; it only selects,
/// the values are token roles declared in AXAML and read through <see cref="DesignResources"/>.
/// </summary>
public sealed class DesignScope
{
    private DesignScope() { }

    public static readonly AttachedProperty<DesignDensity> DensityProperty =
        AvaloniaProperty.RegisterAttached<DesignScope, StyledElement, DesignDensity>("Density", DesignDensity.Normal, inherits: true);

    public static readonly AttachedProperty<DesignInteractionMode> InteractionModeProperty =
        AvaloniaProperty.RegisterAttached<DesignScope, StyledElement, DesignInteractionMode>("InteractionMode", DesignInteractionMode.Classic, inherits: true);

    /// <summary>Set by the host when touch or pen is the primary input; makes <see cref="DesignInteractionMode.Auto"/> resolve to Touch.</summary>
    public static readonly AttachedProperty<bool> PrefersTouchProperty =
        AvaloniaProperty.RegisterAttached<DesignScope, StyledElement, bool>("PrefersTouch", false, inherits: true);

    public static DesignDensity GetDensity(StyledElement target) => target.GetValue(DensityProperty);
    public static void SetDensity(StyledElement target, DesignDensity value) => target.SetValue(DensityProperty, value);
    public static DesignInteractionMode GetInteractionMode(StyledElement target) => target.GetValue(InteractionModeProperty);
    public static void SetInteractionMode(StyledElement target, DesignInteractionMode value) => target.SetValue(InteractionModeProperty, value);
    public static bool GetPrefersTouch(StyledElement target) => target.GetValue(PrefersTouchProperty);
    public static void SetPrefersTouch(StyledElement target, bool value) => target.SetValue(PrefersTouchProperty, value);

    /// <summary>Field metrics for the scope that applies to <paramref name="element"/>.</summary>
    public static FieldMetrics ResolveFieldMetrics(StyledElement element) =>
        DesignMetricResolver.ResolveField(GetDensity(element), GetInteractionMode(element), GetPrefersTouch(element),
            key => DesignResources.FindDouble(element, key));

    /// <summary>Calls <paramref name="changed"/> when density, interaction mode, touch preference or theme variant change for <paramref name="element"/>.</summary>
    public static IDisposable Observe(StyledElement element, Action changed)
    {
        if (element == null) throw new ArgumentNullException(nameof(element));
        if (changed == null) throw new ArgumentNullException(nameof(changed));
        void OnProperty(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == DensityProperty || e.Property == InteractionModeProperty || e.Property == PrefersTouchProperty) changed();
        }
        void OnTheme(object? sender, EventArgs e) => changed();
        element.PropertyChanged += OnProperty;
        element.ActualThemeVariantChanged += OnTheme;
        return new Subscription(() =>
        {
            element.PropertyChanged -= OnProperty;
            element.ActualThemeVariantChanged -= OnTheme;
        });
    }

    private sealed class Subscription : IDisposable
    {
        private Action? _dispose;
        public Subscription(Action dispose) => _dispose = dispose;
        public void Dispose() { _dispose?.Invoke(); _dispose = null; }
    }
}
