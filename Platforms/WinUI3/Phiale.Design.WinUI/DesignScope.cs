using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace Phiale.Design.WinUI;

/// <summary>
/// Design scope: density, interaction mode and touch preference. Same contract as the WPF scope. WinUI does not inherit custom
/// attached properties, so the effective value is the nearest local value up the visual tree and observers are notified
/// when a scope above them changes. Values are token roles declared in XAML and read through <see cref="DesignResources"/>.
/// </summary>
public static class DesignScope
{
    public static readonly DependencyProperty DensityProperty = DependencyProperty.RegisterAttached(
        "Density", typeof(DesignDensity), typeof(DesignScope), new PropertyMetadata(DesignDensity.Normal, OnScopeChanged));

    public static readonly DependencyProperty InteractionModeProperty = DependencyProperty.RegisterAttached(
        "InteractionMode", typeof(DesignInteractionMode), typeof(DesignScope), new PropertyMetadata(DesignInteractionMode.Classic, OnScopeChanged));

    /// <summary>Set by the host when touch or pen is the primary input; makes <see cref="DesignInteractionMode.Auto"/> resolve to Touch.</summary>
    public static readonly DependencyProperty PrefersTouchProperty = DependencyProperty.RegisterAttached(
        "PrefersTouch", typeof(bool), typeof(DesignScope), new PropertyMetadata(false, OnScopeChanged));

    public static void SetDensity(DependencyObject target, DesignDensity value) => target.SetValue(DensityProperty, value);
    public static void SetInteractionMode(DependencyObject target, DesignInteractionMode value) => target.SetValue(InteractionModeProperty, value);
    public static void SetPrefersTouch(DependencyObject target, bool value) => target.SetValue(PrefersTouchProperty, value);

    /// <summary>Effective density: the nearest value set on the element or its ancestors, otherwise Normal.</summary>
    public static DesignDensity GetDensity(DependencyObject target) => Effective(target, DensityProperty, DesignDensity.Normal);
    public static DesignInteractionMode GetInteractionMode(DependencyObject target) => Effective(target, InteractionModeProperty, DesignInteractionMode.Classic);
    public static bool GetPrefersTouch(DependencyObject target) => Effective(target, PrefersTouchProperty, false);

    private static T Effective<T>(DependencyObject? target, DependencyProperty property, T fallback)
    {
        for (var current = target; current != null; current = VisualTreeHelper.GetParent(current))
        {
            var local = current.ReadLocalValue(property);
            if (local != DependencyProperty.UnsetValue) return (T)local;
        }
        return fallback;
    }

    /// <summary>Field metrics for the scope that applies to <paramref name="element"/>.</summary>
    public static FieldMetrics ResolveFieldMetrics(FrameworkElement element) =>
        DesignMetricResolver.ResolveField(GetDensity(element), GetInteractionMode(element), GetPrefersTouch(element),
            key => DesignResources.FindDouble(element, key));

    private sealed class Entry
    {
        public Entry(FrameworkElement element, Action changed) { Element = new WeakReference<FrameworkElement>(element); Changed = changed; }
        public WeakReference<FrameworkElement> Element { get; }
        public Action Changed { get; }
    }

    private static readonly List<Entry> Entries = new();

    /// <summary>Calls <paramref name="changed"/> when density, interaction mode, touch preference or theme change for <paramref name="element"/>.</summary>
    public static IDisposable Observe(FrameworkElement element, Action changed)
    {
        if (element == null) throw new ArgumentNullException(nameof(element));
        if (changed == null) throw new ArgumentNullException(nameof(changed));
        var entry = new Entry(element, changed);
        lock (Entries) Entries.Add(entry);
        void OnTheme(FrameworkElement sender, object args) => changed();
        element.ActualThemeChanged += OnTheme;
        return new Subscription(() =>
        {
            lock (Entries) Entries.Remove(entry);
            element.ActualThemeChanged -= OnTheme;
        });
    }

    private static void OnScopeChanged(DependencyObject scope, DependencyPropertyChangedEventArgs args)
    {
        List<Entry> snapshot;
        lock (Entries) { Entries.RemoveAll(e => !e.Element.TryGetTarget(out _)); snapshot = new List<Entry>(Entries); }
        foreach (var entry in snapshot)
            if (entry.Element.TryGetTarget(out var element) && IsSelfOrDescendantOf(element, scope)) entry.Changed();
    }

    private static bool IsSelfOrDescendantOf(DependencyObject element, DependencyObject scope)
    {
        for (DependencyObject? current = element; current != null; current = VisualTreeHelper.GetParent(current))
            if (ReferenceEquals(current, scope)) return true;
        return false;
    }

    private sealed class Subscription : IDisposable
    {
        private Action? _dispose;
        public Subscription(Action dispose) => _dispose = dispose;
        public void Dispose() { _dispose?.Invoke(); _dispose = null; }
    }
}
