using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Phiale.Design.Wpf;

/// <summary>Replace only ink in validated emoji slots of an already formatted native line.</summary>
internal sealed class EmojiLine
{
    private readonly DrawingGroup original, replacement;
    private EmojiLine(DrawingGroup original, DrawingGroup replacement) { this.original = original; this.replacement = replacement; }

    internal bool IsCurrent(DrawingVisual line)
    {
        var content = line.Drawing;
        return ReferenceEquals(content, replacement) ||
            (content.Children.Count == 1 && ReferenceEquals(content.Children[0], replacement));
    }
    internal void Restore(DrawingVisual line)
    {
        // WPF can recycle or redraw a line during editing. Never restore an obsolete line.
        if (!IsCurrent(line)) return;
        using var dc = line.RenderOpen();
        foreach (var child in original.Children) dc.DrawDrawing(child);
    }

    internal static EmojiLine? TryCreate(DrawingVisual visual, TextBox editor, List<EmojiSlot> slots, EmojiArtwork font)
    {
        var native = visual.Drawing;
        if (native.Children.Count == 0) return null;
        var mapping = editor.TransformToDescendant(visual);
        if (mapping == null) return null;
        // Leave unfamiliar drawing structures entirely to WPF. Native editor lines use
        // flat glyph and decoration drawings. No private WPF types or fields are accessed.
        var content = native;
        var wrappers = new Stack<DrawingGroup>();
        while (content.Children.Count == 1 && content.Children[0] is DrawingGroup nested)
        {
            if (nested.Transform != null && !nested.Transform.Value.IsIdentity) return null;
            wrappers.Push(nested);
            content = nested;
        }
        foreach (var child in content.Children) if (child is DrawingGroup) return null;
        double top = double.PositiveInfinity, bottom = double.NegativeInfinity;
        foreach (var item in content.Children)
        {
            if (item is GlyphRunDrawing ink && ink.GlyphRun != null)
            {
                top = Math.Min(top,ink.GlyphRun.BaselineOrigin.Y);
                bottom = Math.Max(bottom,ink.GlyphRun.BaselineOrigin.Y);
            }
        }
        var local = new List<EmojiSlot>();
        foreach (var slot in slots)
        {
            var box = mapping.TransformBounds(slot.Box);
            if (box.Top <= bottom && box.Bottom > top) local.Add(new EmojiSlot(box,slot.Glyph));
        }
        if (local.Count == 0) return null;
        var painted = new DrawingGroup();
        var inserts = new Dictionary<int,Drawing>();
        using (var dc = painted.Open())
        {
            foreach (var child in content.Children)
            {
                if (!(child is GlyphRunDrawing ink) || ink.GlyphRun == null)
                {
                    dc.DrawDrawing(child);
                    continue;
                }
                var run = ink.GlyphRun;
                double total = 0;
                foreach (double width in run.AdvanceWidths) total += width;
                bool rtl = (run.BidiLevel & 1) != 0;
                double left = rtl ? run.BaselineOrigin.X - total : run.BaselineOrigin.X;
                double right = left + total;
                Geometry? visible = null;
                bool fullyCovered = false;
                for (int i = 0; i < local.Count; i++)
                {
                    var slot = local[i];
                    var box = slot.Box;
                    if (run.IsSideways || run.BaselineOrigin.Y < box.Top || run.BaselineOrigin.Y >= box.Bottom
                        || right <= box.Left + 0.05 || left >= box.Right - 0.05) continue;
                    if (!inserts.ContainsKey(i))
                    {
                        var art = font.Get(slot.Glyph, ink.ForegroundBrush);
                        if (art == null) continue;
                        var shape = art.Bounds;
                        double scale = Math.Min(run.FontRenderingEmSize/100, Math.Min(box.Width/shape.Width, box.Height/shape.Height));
                        double x = box.Left + (box.Width - shape.Width*scale)/2 - shape.Left*scale;
                        double y = Math.Max(box.Top - shape.Top*scale, Math.Min(box.Bottom - shape.Bottom*scale, run.BaselineOrigin.Y));
                        var placed = new DrawingGroup { Transform = new MatrixTransform(scale,0,0,scale,x,y) };
                        placed.Children.Add(art.Drawing);
                        inserts.Add(i, placed);
                    }
                    // Clip the original run only. Selection backgrounds, decorations and
                    // the native caret are separate drawings and retain their own brushes.
                    if (left >= box.Left-0.05 && right <= box.Right+0.05)
                    {
                        fullyCovered = true;
                        break;
                    }
                    visible = new CombinedGeometry(GeometryCombineMode.Exclude,
                        visible ?? new RectangleGeometry(ink.Bounds), new RectangleGeometry(box));
                }
                if (fullyCovered) continue;
                if (visible != null) dc.PushClip(visible);
                dc.DrawDrawing(ink);
                if (visible != null) dc.Pop();
            }
            foreach (var entry in inserts) dc.DrawDrawing(entry.Value);
        }
        if (inserts.Count == 0) return null;
        while (wrappers.Count > 0)
        {
            var source = wrappers.Pop();
            var wrapper = new DrawingGroup();
            var values = source.GetLocalValueEnumerator();
            while (values.MoveNext())
            {
                var property = values.Current.Property;
                if (property != DrawingGroup.ChildrenProperty && !property.ReadOnly)
                    wrapper.SetValue(property,source.GetValue(property));
            }
            wrapper.Children = new DrawingCollection { painted };
            painted = wrapper;
        }
        using (var dc = visual.RenderOpen()) dc.DrawDrawing(painted);
        return new EmojiLine(native, painted);
    }
}
