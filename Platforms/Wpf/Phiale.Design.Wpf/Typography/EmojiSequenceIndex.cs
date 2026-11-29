using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Phiale.Design.Typography;

/// <summary>Exact UTF-16 sequence-to-glyph mapping for one specific color font.</summary>
public sealed class EmojiSequenceIndex
{
    private sealed class Node
    {
        internal Dictionary<char, Node>? Children;
        internal ushort Glyph;
    }
    private readonly Node root = new();
    public EmojiSequenceIndex(TextReader source, ColorGlyphFont font)
    {
        string? row;
        while ((row = source.ReadLine()) != null)
        {
            int tab = row.IndexOf('\t');
            if (tab <= 0 || !ushort.TryParse(row.Substring(tab+1), NumberStyles.None, CultureInfo.InvariantCulture, out ushort glyph)
                || !font.TryGetLayers(glyph, out _)) throw new InvalidDataException("Sequence index does not match the font.");
            var node = root;
            for (int i = 0; i < tab; i++)
            {
                var children = node.Children ??= new Dictionary<char,Node>();
                if (!children.TryGetValue(row[i], out var next)) children.Add(row[i], next = new Node());
                node = next;
            }
            if (node.Glyph != 0 || glyph == 0) throw new InvalidDataException("Duplicate or missing color glyph.");
            node.Glyph = glyph;
        }
    }

    /// <summary>Allocation-free prefilter for the packaged Unicode 17 index, before opening the font.</summary>
    public static bool MayContainEmoji(string text, int start, int end)
    {
        for (int i=start; i<end; i++)
        {
            char c=text[i];
            if (char.IsHighSurrogate(c) || (c >= '\u203C' && c <= '\u3299')) return true;
            // Keycap digits, #, *, copyright and registered marks require emoji presentation.
            if (i+1 < end && text[i+1] == '\uFE0F') return true;
        }
        return false;
    }

    /// <summary>Returns a complete supported emoji, or advances past the native text element.</summary>
    public bool Read(string text, ref int offset, int end, out ushort glyph)
    {
        if (offset < 0 || offset >= end || end > text.Length) throw new ArgumentOutOfRangeException(nameof(offset));
        int start = offset;
        int first = Scalar(text, ref offset, end);
        glyph = 0;
        if (first < 0x80 && (root.Children == null || !root.Children.ContainsKey(text[start]))) return false;
        if (Regional(first) && offset < end)
        {
            int next = offset;
            if (Regional(Scalar(text, ref next, end))) offset = next;
        }
        while (offset < end)
        {
            int next = offset, cp = Scalar(text, ref next, end);
            if (cp == 0x200D)
            {
                offset = next;
                if (offset < end) Scalar(text, ref offset, end);
                continue;
            }
            if (cp < 0x300) break;
            var category = CharUnicodeInfo.GetUnicodeCategory(text, offset);
            if (cp < 0x1F3FB || cp > 0x1F3FF)
                if ((cp < 0xE0020 || cp > 0xE007F) && category != UnicodeCategory.NonSpacingMark
                    && category != UnicodeCategory.SpacingCombiningMark && category != UnicodeCategory.EnclosingMark) break;
            offset = next;
        }
        var node = root;
        for (int i = start; i < offset; i++)
        {
            if (node.Children == null || !node.Children.TryGetValue(text[i], out var next)) return false;
            node = next;
        }
        glyph = node.Glyph;
        return glyph != 0;
    }

    private static bool Regional(int value) => value >= 0x1F1E6 && value <= 0x1F1FF;
    private static int Scalar(string text, ref int index, int end)
    {
        char first = text[index++];
        if (char.IsHighSurrogate(first) && index < end && char.IsLowSurrogate(text[index]))
            return char.ConvertToUtf32(first, text[index++]);
        return first;
    }
}
