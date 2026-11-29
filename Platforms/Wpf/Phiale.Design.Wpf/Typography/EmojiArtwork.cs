using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using Phiale.Design.Typography;

namespace Phiale.Design.Wpf;

/// <summary>Per-activation assets. Glyph outlines are cached in em units, independent of DPI.</summary>
internal sealed class EmojiPicture
{
    internal EmojiPicture(DrawingGroup drawing, Rect bounds) { Drawing = drawing; Bounds = bounds; }
    internal DrawingGroup Drawing { get; }
    internal Rect Bounds { get; }
}

internal sealed class EmojiArtwork
{
    private const string Folder = "pack://application:,,,/Phiale.Design.Wpf;component/Assets/Fonts/Twemoji/";
    private readonly Func<ushort, Geometry> readOutline;
    private bool unreadable;
    private readonly ColorGlyphFont font;
    internal EmojiSequenceIndex Sequences { get; }
    private readonly Dictionary<ushort, EmojiPicture> drawings = new();
    private readonly Queue<ushort> insertionOrder = new();
    internal const int CacheLimit = 128;
    internal int CachedCount => drawings.Count;

    internal EmojiArtwork(Func<ushort, Geometry> readOutline, ColorGlyphFont font, EmojiSequenceIndex sequences)
    {
        this.readOutline = readOutline; this.font = font; Sequences = sequences;
    }

    internal static EmojiArtwork? Load()
    {
        try
        {
            var uri = new Uri(Folder + "TwemojiMozilla.ttf");
            using var stream = Application.GetResourceStream(uri)?.Stream;
            if (stream == null) return null;
            using var bytes = new MemoryStream();
            stream.CopyTo(bytes);
            if (!ColorGlyphFont.TryRead(bytes.ToArray(), out var font) || font == null) return null;
            using var index = Application.GetResourceStream(new Uri(Folder + "sequences.tsv"))?.Stream;
            if (index == null) return null;
            using var reader = new StreamReader(index);
            var face = new GlyphTypeface(uri);
            return new EmojiArtwork(glyph => face.GetGlyphOutline(glyph, 100, 100), font, new EmojiSequenceIndex(reader, font));
        }
        catch (Exception ex) when (FontDataError(ex)) { return null; }
    }

    private static bool FontDataError(Exception ex) =>
        ex is IOException || ex is InvalidDataException || ex is ArgumentException || ex is FormatException ||
        ex is NotSupportedException || ex is System.Runtime.InteropServices.COMException;

    internal EmojiPicture? Get(ushort glyph, Brush foreground)
    {
        if (unreadable) return null;
        if (drawings.TryGetValue(glyph, out var cached)) return cached;
        if (!font.TryGetLayers(glyph, out var layers)) return null;
        var result = new DrawingGroup();
        bool cacheable = true;
        for (int i = 0; i < layers.Count; i++)
        {
            var layer = layers[i];
            Brush ink = foreground;
            if (layer.Argb is uint color)
            {
                ink = new SolidColorBrush(Color.FromArgb((byte)(color >> 24), (byte)(color >> 16), (byte)(color >> 8), (byte)color));
                ink.Freeze();
            }
            else cacheable = false;
            // Larger design-space outlines preserve small details at any eventual scale.
            Geometry outline;
            try { outline = readOutline(layer.Glyph); }
            catch (Exception ex) when (FontDataError(ex))
            {
                // Outlines are lazily decoded by WPF. Keep the complete native glyph
                // if even one layer of the packaged face cannot be materialized.
                unreadable = true;
                drawings.Clear();
                insertionOrder.Clear();
                return null;
            }
            result.Children.Add(new GeometryDrawing(ink, null, outline));
        }
        var bounds = result.Bounds;
        if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0) return null;
        var picture = new EmojiPicture(result,bounds);
        if (cacheable)
        {
            result.Freeze();
            if (drawings.Count == CacheLimit) drawings.Remove(insertionOrder.Dequeue());
            drawings.Add(glyph, picture);
            insertionOrder.Enqueue(glyph);
        }
        return picture;
    }
}
