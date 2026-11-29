using System;
using System.Collections.Generic;
using System.ComponentModel;
using Phiale.Design.Typography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Phiale.Design.Wpf;

internal sealed class EmojiEditor : IDisposable
{
    private readonly TextBox editor;
    private readonly Func<EmojiArtwork?> artwork;
    private readonly Dictionary<DrawingVisual, EmojiLine> lines = new();
    private DispatcherOperation? pending;
    private bool attached, composing, refreshing;

    internal EmojiEditor(TextBox editor, Func<EmojiArtwork?> artwork)
    {
        this.editor = editor; this.artwork = artwork;
        editor.Loaded += Loaded;
        editor.Unloaded += Unloaded;
        if (editor.IsLoaded) Attach();
    }

    private void Loaded(object sender, RoutedEventArgs args) => Attach();
    private void Unloaded(object sender, RoutedEventArgs args) => Detach();
    private void Attach()
    {
        if (attached) return;
        attached = true;
        editor.TextChanged += Changed;
        editor.SelectionChanged += Changed;
        editor.SizeChanged += Changed;
        editor.GotKeyboardFocus += Changed;
        editor.LostKeyboardFocus += FocusLost;
        editor.LayoutUpdated += LayoutUpdated;
        editor.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(Changed), true);
        editor.AddHandler(Keyboard.KeyUpEvent, new KeyEventHandler(CompositionKeyUp), true);
        editor.AddHandler(TextCompositionManager.PreviewTextInputUpdateEvent, new TextCompositionEventHandler(CompositionStart), true);
        editor.AddHandler(TextCompositionManager.PreviewTextInputStartEvent, new TextCompositionEventHandler(CompositionStart), true);
        editor.AddHandler(TextCompositionManager.PreviewTextInputEvent, new TextCompositionEventHandler(CompositionEnd), true);
        SystemParameters.StaticPropertyChanged += SystemChanged;
        Schedule();
    }
    private void Detach()
    {
        if (!attached) return;
        attached = false;
        pending?.Abort();
        pending = null;
        editor.TextChanged -= Changed;
        editor.SelectionChanged -= Changed;
        editor.SizeChanged -= Changed;
        editor.GotKeyboardFocus -= Changed;
        editor.LostKeyboardFocus -= FocusLost;
        editor.LayoutUpdated -= LayoutUpdated;
        editor.RemoveHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(Changed));
        editor.RemoveHandler(Keyboard.KeyUpEvent, new KeyEventHandler(CompositionKeyUp));
        editor.RemoveHandler(TextCompositionManager.PreviewTextInputUpdateEvent, new TextCompositionEventHandler(CompositionStart));
        editor.RemoveHandler(TextCompositionManager.PreviewTextInputStartEvent, new TextCompositionEventHandler(CompositionStart));
        editor.RemoveHandler(TextCompositionManager.PreviewTextInputEvent, new TextCompositionEventHandler(CompositionEnd));
        SystemParameters.StaticPropertyChanged -= SystemChanged;
        Restore();
        composing = false;
    }
    public void Dispose()
    {
        Detach();
        editor.Loaded -= Loaded;
        editor.Unloaded -= Unloaded;
    }
    private void SystemChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SystemParameters.HighContrast)) Schedule();
    }
    private void CompositionStart(object sender, TextCompositionEventArgs args) { composing = true; Restore(); }
    private void CompositionKeyUp(object sender, KeyEventArgs args)
    {
        if (composing && (args.Key == Key.Escape || args.ImeProcessedKey == Key.Escape))
        {
            composing = false;
            Schedule();
        }
    }
    private void CompositionEnd(object sender, TextCompositionEventArgs args) { composing = false; Schedule(); }
    private void FocusLost(object sender, KeyboardFocusChangedEventArgs args) { composing = false; Schedule(); }
    private void Changed(object sender, RoutedEventArgs args) => Schedule();

    private void LayoutUpdated(object? sender, EventArgs args)
    {
        if (refreshing || !attached) return;
        if (pending == null)
        {
            bool needsRefresh = false;
            foreach (var entry in lines)
            {
                if (VisualTreeHelper.GetParent(entry.Key) != null && entry.Value.IsCurrent(entry.Key)) continue;
                needsRefresh = true;
                break;
            }
            if (!needsRefresh) return;
        }

        // WPF can recreate its line visuals during layout. Recolor them before
        // this layout is presented, rather than waiting for the Loaded queue.
        pending?.Abort();
        Refresh();
    }
    private void Schedule()
    {
        if (attached && pending == null)
            pending = editor.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(Refresh));
    }
    private void Restore()
    {
        foreach (var entry in lines) entry.Value.Restore(entry.Key);
        lines.Clear();
    }

    private void Refresh()
    {
        pending = null;
        if (refreshing) return;
        refreshing = true;
        try { RefreshLines(); }
        finally { refreshing = false; }
    }

    private void RefreshLines()
    {
        Restore();
        if (!attached || composing || SystemParameters.HighContrast || !editor.IsVisible || editor.LineCount <= 0) return;
        string text = editor.Text;
        if (text.Length == 0) return;
        int first = editor.GetFirstVisibleLineIndex(), last = editor.GetLastVisibleLineIndex();
        if (first < 0 || last < first) return;
        int start = editor.GetCharacterIndexFromLineIndex(first);
        int end = last + 1 < editor.LineCount ? editor.GetCharacterIndexFromLineIndex(last+1) : text.Length;
        if (start < 0 || end <= start || end > text.Length) return;
        if (!EmojiSequenceIndex.MayContainEmoji(text,start,end) || artwork() is not EmojiArtwork assets) return;

        var slots = new List<EmojiSlot>();
        for (int line = first; line <= last; line++)
        {
            int from = editor.GetCharacterIndexFromLineIndex(line);
            int until = line == last ? end : editor.GetCharacterIndexFromLineIndex(line+1);
            if (from < 0 || until <= from) continue;
            if (until-from > 2048 && editor.TextWrapping == TextWrapping.NoWrap)
            {
                // Long unwrapped lines can contain thousands of off-screen emoji. Hit-test
                // the viewport, including intermediate columns for bidirectional text.
                var origin = editor.GetRectFromCharacterIndex(from);
                if (origin.IsEmpty) continue;
                int min = until, max = from;
                double y = origin.Top + origin.Height/2;
                int columns = Math.Max(1,(int)Math.Ceiling(editor.ActualWidth/24));
                for (int column=0; column<=columns; column++)
                {
                    double x = Math.Min(editor.ActualWidth-1, column*editor.ActualWidth/columns);
                    int hit = editor.GetCharacterIndexFromPoint(new Point(x,y),true);
                    if (hit >= from && hit <= until) { min=Math.Min(min,hit); max=Math.Max(max,hit); }
                }
                if (min > max) continue;
                // Padding exceeds the maximum UTF-16 length of a packaged sequence.
                from = Math.Max(from,min-64); until = Math.Min(until,max+65);
            }
            AddSlots(slots,assets,text,from,until);
        }
        if (slots.Count == 0) return;
        var scroll = editor.Template?.FindName("PART_ContentHost", editor) as ScrollViewer;
        if (scroll?.Content is Visual content) Visit(content, slots, assets);
    }

    private void AddSlots(List<EmojiSlot> slots, EmojiArtwork assets, string text, int start, int end)
    {
        for (int pos = start; pos < end;)
        {
            int before = pos;
            if (!assets.Sequences.Read(text, ref pos, end, out ushort glyph)) continue;
            var leading = editor.GetRectFromCharacterIndex(before, false);
            var trailing = editor.GetRectFromCharacterIndex(pos-1, true);
            if (leading.IsEmpty || trailing.IsEmpty || Math.Abs(leading.Top - trailing.Top) > 0.5) continue;
            double width = Math.Abs(trailing.X - leading.X);
            if (width <= 0) continue;
            var box = new Rect(Math.Min(leading.X, trailing.X), leading.Y, width, leading.Height);
            if (box.Right <= 0 || box.Left >= editor.ActualWidth) continue;
            slots.Add(new EmojiSlot(box, glyph));
        }
    }

    private void Visit(Visual visual, List<EmojiSlot> slots, EmojiArtwork assets)
    {
        if (visual is DrawingVisual line)
        {
            var replacement = EmojiLine.TryCreate(line, editor, slots, assets);
            if (replacement != null) lines.Add(line, replacement);
        }
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(visual); i++)
            if (VisualTreeHelper.GetChild(visual,i) is Visual child) Visit(child, slots, assets);
    }
}

internal readonly struct EmojiSlot
{
    internal EmojiSlot(Rect box, ushort glyph) { Box = box; Glyph = glyph; }
    internal Rect Box { get; }
    internal ushort Glyph { get; }
}
