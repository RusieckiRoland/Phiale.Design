using System;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;

namespace Phiale.Design.WinUI;

internal static class CalendarPopupShadow
{
    internal static void Attach(object? sender, object args)
    {
        if (sender is not Flyout { Content: CalendarView calendar }) return;
        var surface = FindSurface(calendar);
        if (surface?.Parent is not Grid container ||
            container.Children[0] is not Grid { Name: "CalendarPopupShadowHost" } host ||
            ElementCompositionPreview.GetElementChildVisual(host) != null)
            return;

        var compositor = ElementCompositionPreview.GetElementVisual(host).Compositor;
        var geometry = compositor.CreateRoundedRectangleGeometry();
        var shadow = compositor.CreateDropShadow();
        var brush = compositor.CreateColorBrush(shadow.Color);
        var silhouette = compositor.CreateSpriteShape(geometry);
        silhouette.FillBrush = brush;
        var shape = compositor.CreateShapeVisual();
        shape.Shapes.Add(silhouette);
        var layer = compositor.CreateLayerVisual();
        layer.Children.InsertAtBottom(shape);

        var radians = DesignResources.FindDouble(surface, "Phiale.Design.Angle.Grid.Calendar.Popup.Shadow") * Math.PI / 180;
        var depth = DesignResources.FindDouble(surface, "Phiale.Design.Size.Grid.Calendar.Popup.ShadowDepth");
        shadow.SourcePolicy = CompositionDropShadowSourcePolicy.InheritFromVisualContent;
        shadow.BlurRadius = (float)DesignResources.FindDouble(surface, "Phiale.Design.Size.Grid.Calendar.Popup.ShadowBlur");
        shadow.Opacity = (float)DesignResources.FindDouble(surface, "Phiale.Design.Opacity.Grid.Calendar.Popup.Shadow");
        shadow.Offset = new Vector3((float)(depth * Math.Cos(radians)), (float)(-depth * Math.Sin(radians)), 0);
        layer.Shadow = shadow;

        void UpdateSize()
        {
            var size = new Vector2((float)surface.ActualWidth, (float)surface.ActualHeight);
            layer.Size = shape.Size = geometry.Size = size;
            geometry.CornerRadius = new Vector2((float)surface.CornerRadius.TopLeft);
        }

        void SizeChanged(object _, SizeChangedEventArgs args) => UpdateSize();

        void Unloaded(object _, RoutedEventArgs args)
        {
            surface.SizeChanged -= SizeChanged;
            surface.Unloaded -= Unloaded;
            ElementCompositionPreview.SetElementChildVisual(host, null);
            layer.Dispose();
            shape.Dispose();
            silhouette.Dispose();
            geometry.Dispose();
            brush.Dispose();
            shadow.Dispose();
        }

        UpdateSize();
        ElementCompositionPreview.SetElementChildVisual(host, layer);
        surface.SizeChanged += SizeChanged;
        surface.Unloaded += Unloaded;
    }

    private static Border? FindSurface(CalendarView calendar)
    {
        for (DependencyObject? owner = calendar; owner != null; owner = VisualTreeHelper.GetParent(owner))
            if (owner is Border { Name: "CalendarPopupSurface" } surface) return surface;
        return null;
    }
}
