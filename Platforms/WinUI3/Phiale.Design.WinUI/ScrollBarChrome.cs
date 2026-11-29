using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace Phiale.Design.WinUI;

/// <summary>Geometry and native scrolling for the Design scrollbar template. Brushes and dimensions stay in XAML tokens.</summary>
public static class ScrollBarChrome
{
    public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached(
        "Enabled", typeof(bool), typeof(ScrollBarChrome), new PropertyMetadata(false, OnEnabledChanged));
    public static bool GetEnabled(DependencyObject target) => (bool)target.GetValue(EnabledProperty);
    public static void SetEnabled(DependencyObject target, bool value) => target.SetValue(EnabledProperty, value);
    public static readonly DependencyProperty MinimumThumbLengthProperty = DependencyProperty.RegisterAttached(
        "MinimumThumbLength", typeof(double), typeof(ScrollBarChrome), new PropertyMetadata(double.NaN));

    public static double GetMinimumThumbLength(DependencyObject target) => (double)target.GetValue(MinimumThumbLengthProperty);
    public static void SetMinimumThumbLength(DependencyObject target, double value) => target.SetValue(MinimumThumbLengthProperty, value);

    private static readonly ConditionalWeakTable<ScrollBar, Subscription> Subscriptions = new();
    /// <summary>Apply a thumb/track interaction. Viewer-driven value synchronization only redraws the thumb.</summary>
    public static void ScrollTo(ScrollBar bar, double value)
    {
        value = Math.Max(bar.Minimum, Math.Min(bar.Maximum, value));
        bar.Value = value;
        for (DependencyObject? parent = VisualTreeHelper.GetParent(bar); parent != null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is not ScrollViewer viewer) continue;
            bool horizontal = bar.Orientation == Orientation.Horizontal;
            viewer.ChangeView(horizontal ? value : null, horizontal ? null : value, null, true);
            break;
        }
    }


    private static void OnEnabledChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not ScrollBar bar) return;
        bar.Loaded -= OnLoaded;
        bar.Unloaded -= OnUnloaded;
        Remove(bar);
        if (!(bool)args.NewValue) return;
        bar.Loaded += OnLoaded;
        bar.Unloaded += OnUnloaded;
        if (bar.IsLoaded) bar.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () => { if (bar.IsLoaded && GetEnabled(bar)) Attach(bar); });
    }
    private static void OnLoaded(object sender, RoutedEventArgs args) => Attach((ScrollBar)sender);
    private static void OnUnloaded(object sender, RoutedEventArgs args) => Remove((ScrollBar)sender);
    private static void Remove(ScrollBar bar)
    {
        if (Subscriptions.TryGetValue(bar, out var state)) state.Dispose();
        Subscriptions.Remove(bar);
    }
    private static void Attach(ScrollBar bar)
    {
        Remove(bar);
        bar.ApplyTemplate();
        var track = Find<Canvas>(bar, "PART_DesignTrack");
        var thumb = Find<Thumb>(bar, "PART_DesignThumb");
        if (track != null && thumb != null) Subscriptions.Add(bar, new Subscription(bar, track, thumb));
    }
    private static T? Find<T>(DependencyObject parent, string name) where T : FrameworkElement
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T element && element.Name == name) return element;
            var nested = Find<T>(child, name);
            if (nested != null) return nested;
        }
        return null;
    }

    private sealed class Subscription : IDisposable
    {
        private readonly ScrollBar _bar;
        private readonly Canvas _track;
        private readonly Thumb _thumb;
        private readonly List<(DependencyProperty Property, long Token)> _tokens = new();
        private readonly TranslateTransform _translation = new();
        private double _travel, _dragValue, _minimum, _range, _inset, _position;
        private bool _horizontal;

        public Subscription(ScrollBar bar, Canvas track, Thumb thumb)
        {
            _bar = bar; _track = track; _thumb = thumb;
            _thumb.RenderTransform = _translation;
            bar.SizeChanged += OnSizeChanged;
            bar.ValueChanged += OnValueChanged;
            thumb.DragStarted += OnDragStarted;
            thumb.DragDelta += OnDragDelta;
            track.PointerPressed += OnTrackPressed;
            foreach (var property in new[] { RangeBase.MinimumProperty, RangeBase.MaximumProperty, ScrollBar.ViewportSizeProperty, ScrollBar.OrientationProperty, Control.PaddingProperty, MinimumThumbLengthProperty })
                _tokens.Add((property, bar.RegisterPropertyChangedCallback(property, (_, _) => Layout())));
            Layout();
        }
        private bool Horizontal => _bar.Orientation == Orientation.Horizontal;
        private void OnSizeChanged(object sender, SizeChangedEventArgs args) => Layout();
        private void Layout()
        {
            _horizontal = Horizontal;
            var padding = _bar.Padding;
            var width = _bar.ActualWidth;
            var height = _bar.ActualHeight;
            _inset = _horizontal ? padding.Left : padding.Top;
            double length = Math.Max(0, (_horizontal ? width : height) - 2 * _inset);
            _minimum = _bar.Minimum;
            _range = Math.Max(0, _bar.Maximum - _minimum);
            double viewport = Math.Max(0, _bar.ViewportSize);
            double minimum = GetMinimumThumbLength(_bar);
            if (double.IsNaN(minimum))
                minimum = DesignResources.FindDouble(_bar, "Phiale.Design.Internal.Size.ScrollBar.Thumb.Minimum");
            double thumb = _range <= 0 ? length : Math.Min(length, Math.Max(minimum, length * viewport / (_range + viewport)));
            _travel = Math.Max(0, length - thumb);
            _thumb.Width = _horizontal ? thumb : Math.Max(0, width - padding.Left - padding.Right);
            _thumb.Height = _horizontal ? Math.Max(0, height - padding.Top - padding.Bottom) : thumb;
            Canvas.SetLeft(_thumb, padding.Left);
            Canvas.SetTop(_thumb, padding.Top);
            if (_horizontal) _translation.Y = 0;
            else _translation.X = 0;
            MoveThumb(_bar.Value);
        }

        private void MoveThumb(double value)
        {
            _position = _range > 0 ? _travel * Math.Max(0, Math.Min(1, (value - _minimum) / _range)) : 0;
            if (_horizontal) _translation.X = _position;
            else _translation.Y = _position;
        }

        private void OnDragStarted(object sender, DragStartedEventArgs args) => _dragValue = _bar.Value;
        private void OnDragDelta(object sender, DragDeltaEventArgs args)
        {
            if (_travel <= 0 || !_bar.IsEnabled) return;
            _dragValue += (Horizontal ? args.HorizontalChange : args.VerticalChange) * (_bar.Maximum - _bar.Minimum) / _travel;
            _dragValue = Math.Max(_bar.Minimum, Math.Min(_bar.Maximum, _dragValue));
            ScrollTo(_bar, _dragValue);
        }
        private void OnTrackPressed(object sender, PointerRoutedEventArgs args)
        {
            var point = args.GetCurrentPoint(_track).Position;
            double p = Horizontal ? point.X : point.Y;
            double start = _inset + _position;
            double end = start + (Horizontal ? _thumb.ActualWidth : _thumb.ActualHeight);
            if (p >= start && p <= end) return; // Thumb owns its drag gesture.
            double step = _bar.ViewportSize > 0 ? _bar.ViewportSize : _bar.LargeChange;
            ScrollTo(_bar, _bar.Value + (p < start ? -step : step));
            args.Handled = true;
        }
        private void OnValueChanged(object sender, RangeBaseValueChangedEventArgs args) => MoveThumb(args.NewValue);
        public void Dispose()
        {
            _bar.SizeChanged -= OnSizeChanged;
            _bar.ValueChanged -= OnValueChanged;
            _thumb.DragStarted -= OnDragStarted;
            _thumb.DragDelta -= OnDragDelta;
            _track.PointerPressed -= OnTrackPressed;
            foreach (var token in _tokens) _bar.UnregisterPropertyChangedCallback(token.Property, token.Token);
        }
    }
}
