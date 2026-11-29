using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;

namespace Phiale.Design.WinUI;

/// <summary>Instantiates a Design glyph per Path or PathIcon.</summary>
public static class InputGlyph
{
    public static readonly DependencyProperty KeyProperty = DependencyProperty.RegisterAttached("Key", typeof(string), typeof(InputGlyph), new PropertyMetadata(null, Changed));
    public static string? GetKey(DependencyObject owner) => (string?)owner.GetValue(KeyProperty);
    public static void SetKey(DependencyObject owner, string? key) => owner.SetValue(KeyProperty, key);

    /// <summary>Instantiates a stroked glyph whose Path has no fill; includes every figure in native layout bounds.</summary>
    public static readonly DependencyProperty StrokeKeyProperty = DependencyProperty.RegisterAttached("StrokeKey", typeof(string), typeof(InputGlyph), new PropertyMetadata(null, StrokeChanged));
    public static string? GetStrokeKey(DependencyObject owner) => (string?)owner.GetValue(StrokeKeyProperty);
    public static void SetStrokeKey(DependencyObject owner, string? key) => owner.SetValue(StrokeKeyProperty, key);

    private static void StrokeChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        if (owner is not Path path || args.NewValue is not string key) return;
        if (Application.Current.Resources[key] is not Geometry source) throw new InvalidOperationException("Design glyph not found: " + key);
        var copy = CopyGeometry(source);
        IncludeStrokeBounds(copy);
        path.Data = copy;
    }

    private static void IncludeStrokeBounds(Geometry geometry)
    {
        // WinUI excludes unfilled figures from Geometry.Bounds. A fill-free Path still
        // strokes them, so populate bounds on its private copy before assigning Data.
        if (geometry is PathGeometry path)
            foreach (var figure in path.Figures) figure.IsFilled = true;
        else if (geometry is GeometryGroup group)
            foreach (var child in group.Children) IncludeStrokeBounds(child);
    }
    private static void Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        if (owner is not (Path or PathIcon) || args.NewValue is not string key) return;
        if (Application.Current.Resources[key] is not Geometry source) throw new InvalidOperationException("Design glyph not found: " + key);
        if (owner is Path path) path.Data = CopyGeometry(source);
        else ((PathIcon)owner).Data = CopyGeometry(source, fillClosedFigures: true);
    }

    public static Geometry CopyGeometry(Geometry source, bool fillClosedFigures = false)
    {
        Geometry copy = source switch
        {
            PathGeometry path => CopyPath(path, fillClosedFigures),
            EllipseGeometry ellipse => new EllipseGeometry { Center = ellipse.Center, RadiusX = ellipse.RadiusX, RadiusY = ellipse.RadiusY },
            RectangleGeometry rectangle => new RectangleGeometry { Rect = rectangle.Rect },
            GeometryGroup group => CopyGroup(group, fillClosedFigures),
            _ => throw new NotSupportedException("Unsupported input geometry: " + source.GetType().Name)
        };
        if (source.Transform is { } transform)
        {
            Point origin = transform.TransformPoint(default);
            Point x = transform.TransformPoint(new Point(1, 0));
            Point y = transform.TransformPoint(new Point(0, 1));
            copy.Transform = new MatrixTransform
            {
                Matrix = new Matrix(x.X - origin.X, x.Y - origin.Y, y.X - origin.X, y.Y - origin.Y, origin.X, origin.Y)
            };
        }
        return copy;
    }

    private static GeometryGroup CopyGroup(GeometryGroup source, bool fillClosedFigures)
    {
        var copy = new GeometryGroup { FillRule = source.FillRule };
        foreach (var child in source.Children) copy.Children.Add(CopyGeometry(child, fillClosedFigures));
        return copy;
    }

    private static PathGeometry CopyPath(PathGeometry source, bool fillClosedFigures)
    {
        var copy = new PathGeometry { FillRule = source.FillRule };
        foreach (var figure in source.Figures)
        {
            var clone = new PathFigure
            {
                StartPoint = figure.StartPoint, IsClosed = figure.IsClosed,
                IsFilled = figure.IsFilled || (fillClosedFigures && figure.IsClosed)
            };
            foreach (var segment in figure.Segments) clone.Segments.Add(CopySegment(segment));
            copy.Figures.Add(clone);
        }
        return copy;
    }

    private static PathSegment CopySegment(PathSegment segment) => segment switch
    {
        LineSegment line => new LineSegment { Point = line.Point },
        BezierSegment bezier => new BezierSegment { Point1 = bezier.Point1, Point2 = bezier.Point2, Point3 = bezier.Point3 },
        QuadraticBezierSegment quadratic => new QuadraticBezierSegment { Point1 = quadratic.Point1, Point2 = quadratic.Point2 },
        ArcSegment arc => new ArcSegment { Point = arc.Point, Size = arc.Size, RotationAngle = arc.RotationAngle, SweepDirection = arc.SweepDirection, IsLargeArc = arc.IsLargeArc },
        PolyLineSegment poly => new PolyLineSegment { Points = CopyPoints(poly.Points) },
        PolyBezierSegment poly => new PolyBezierSegment { Points = CopyPoints(poly.Points) },
        PolyQuadraticBezierSegment poly => new PolyQuadraticBezierSegment { Points = CopyPoints(poly.Points) },
        _ => throw new NotSupportedException("Unsupported input glyph segment: " + segment.GetType().Name)
    };

    private static PointCollection CopyPoints(PointCollection source)
    {
        var copy = new PointCollection();
        foreach (var point in source) copy.Add(point);
        return copy;
    }
}
