using System;
using System.ComponentModel;
using System.Windows;

namespace Phiale.Design.Wpf;

/// <summary>
/// Inherited design scope: density, interaction mode and touch preference. Like <see cref="ThemeScope"/> it only selects;
/// the values are token roles declared in XAML and read through <see cref="DesignResources"/>.
/// </summary>
public static class DesignScope
{
    public static readonly DependencyProperty DensityProperty = DependencyProperty.RegisterAttached(
        "Density", typeof(DesignDensity), typeof(DesignScope),
        new FrameworkPropertyMetadata(DesignDensity.Normal, FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty InteractionModeProperty = DependencyProperty.RegisterAttached(
        "InteractionMode", typeof(DesignInteractionMode), typeof(DesignScope),
        new FrameworkPropertyMetadata(DesignInteractionMode.Classic, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Set by the host when touch or pen is the primary input; makes <see cref="DesignInteractionMode.Auto"/> resolve to Touch.</summary>
    public static readonly DependencyProperty PrefersTouchProperty = DependencyProperty.RegisterAttached(
        "PrefersTouch", typeof(bool), typeof(DesignScope),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    public static DesignDensity GetDensity(DependencyObject target) => (DesignDensity)target.GetValue(DensityProperty);
    public static void SetDensity(DependencyObject target, DesignDensity value) => target.SetValue(DensityProperty, value);
    public static DesignInteractionMode GetInteractionMode(DependencyObject target) => (DesignInteractionMode)target.GetValue(InteractionModeProperty);
    public static void SetInteractionMode(DependencyObject target, DesignInteractionMode value) => target.SetValue(InteractionModeProperty, value);
    public static bool GetPrefersTouch(DependencyObject target) => (bool)target.GetValue(PrefersTouchProperty);
    public static void SetPrefersTouch(DependencyObject target, bool value) => target.SetValue(PrefersTouchProperty, value);

    /// <summary>Field metrics for the scope that applies to <paramref name="element"/>.</summary>
    public static FieldMetrics ResolveFieldMetrics(FrameworkElement element) =>
        DesignMetricResolver.ResolveField(GetDensity(element), GetInteractionMode(element), GetPrefersTouch(element),
            key => DesignResources.FindDouble(element, key));

    /// <summary>Calls <paramref name="changed"/> when density, interaction mode, touch preference or theme mode change for <paramref name="element"/>.</summary>
    public static IDisposable Observe(FrameworkElement element, Action changed)
    {
        if (element == null) throw new ArgumentNullException(nameof(element));
        if (changed == null) throw new ArgumentNullException(nameof(changed));
        var subscriptions = new (DependencyPropertyDescriptor Descriptor, EventHandler Handler)[4];
        var properties = new[] { DensityProperty, InteractionModeProperty, PrefersTouchProperty, ThemeScope.ModeProperty };
        for (int i = 0; i < properties.Length; i++)
        {
            var descriptor = DependencyPropertyDescriptor.FromProperty(properties[i], typeof(FrameworkElement));
            EventHandler handler = (_, __) => changed();
            descriptor.AddValueChanged(element, handler);
            subscriptions[i] = (descriptor, handler);
        }
        return new Subscription(() =>
        {
            foreach (var (descriptor, handler) in subscriptions) descriptor.RemoveValueChanged(element, handler);
        });
    }

    private sealed class Subscription : IDisposable
    {
        private Action? _dispose;
        public Subscription(Action dispose) => _dispose = dispose;
        public void Dispose() { _dispose?.Invoke(); _dispose = null; }
    }
}
