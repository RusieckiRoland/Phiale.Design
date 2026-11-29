using System;
using System.Collections.Generic;
using System.IO;

namespace Phiale.Design.Typography;

/// <summary>Validated COLRv0 layers and the default CPAL palette of a single SFNT face.</summary>
public sealed class ColorGlyphFont
{
    public readonly struct Layer
    {
        internal Layer(ushort glyph, uint? color) { Glyph = glyph; Argb = color; }
        public ushort Glyph { get; }
        /// <summary>Null uses the foreground of the text run.</summary>
        public uint? Argb { get; }
    }

    private readonly struct Table
    {
        private readonly byte[] data;
        private readonly int start;
        internal readonly int Length;
        internal Table(byte[] data, int start, int length) { this.data = data; this.start = start; Length = length; }
        internal void Require(int offset, int length)
        {
            if (offset < 0 || length < 0 || offset > Length - length) throw new InvalidDataException("Invalid font table range.");
        }
        internal Table Slice(int offset, int length) { Require(offset, length); return new Table(data, start + offset, length); }
        internal ushort U16(int p) { Require(p, 2); return (ushort)((data[start+p] << 8) | data[start+p+1]); }
        internal uint U32(int p) => ((uint)U16(p) << 16) | U16(p+2);
        internal int Offset(int p)
        {
            uint value = U32(p);
            if (value > int.MaxValue) throw new InvalidDataException("Invalid font offset.");
            return (int)value;
        }
    }

    public readonly struct Layers
    {
        private readonly ArraySegment<Layer> range;
        internal Layers(Layer[] values, int first, int count) { range = new ArraySegment<Layer>(values, first, count); }
        public int Count => range.Count;
        public Layer this[int index] => (uint)index < (uint)Count ? range.Array![range.Offset + index] : throw new ArgumentOutOfRangeException(nameof(index));
    }

    private readonly Dictionary<ushort, Layers> glyphs = new();
    private ColorGlyphFont() { }

    public bool TryGetLayers(ushort glyph, out Layers layers) => glyphs.TryGetValue(glyph, out layers);

    public static bool TryRead(byte[] bytes, out ColorGlyphFont? font)
    {
        font = null;
        if (bytes == null) return false;
        try
        {
            var file = new Table(bytes, 0, bytes.Length);
            int count = file.U16(4);
            file.Require(12, count * 16);
            var tables = new Dictionary<uint,Table>();
            for (int i = 0; i < count; i++)
            {
                int record = 12 + 16*i;
                uint tag = file.U32(record);
                if (tables.ContainsKey(tag)) return false;
                tables.Add(tag, file.Slice(file.Offset(record+8), file.Offset(record+12)));
            }
            if (!tables.TryGetValue(0x434F4C52, out var colr) || !tables.TryGetValue(0x4350414C, out var cpal)
                || !tables.TryGetValue(0x6D617870, out var maxp) || colr.U16(0) != 0 || cpal.U16(0) > 1) return false;
            int glyphCount = maxp.U16(4);
            int paletteCount = cpal.U16(4), entries = cpal.U16(2), colors = cpal.U16(6);
            cpal.Require(12, 2*paletteCount);
            if (paletteCount == 0 || cpal.U16(12) + entries > colors) return false;
            int palette = cpal.Offset(8);
            cpal.Require(palette, 4*colors);
            int baseCount = colr.U16(2), layerCount = colr.U16(12);
            int bases = colr.Offset(4), records = colr.Offset(8);
            colr.Require(bases, 6*baseCount);
            colr.Require(records, 4*layerCount);
            var layers = new Layer[layerCount];
            for (int i = 0; i < layers.Length; i++)
            {
                int p = records + 4*i;
                ushort glyph = colr.U16(p), index = colr.U16(p+2);
                if (glyph >= glyphCount || (index != ushort.MaxValue && index >= entries)) return false;
                uint? argb = null;
                if (index != ushort.MaxValue)
                {
                    uint bgra = cpal.U32(palette + 4*(cpal.U16(12) + index));
                    argb = (bgra << 24) | ((bgra & 0xff00) << 8) | ((bgra >> 8) & 0xff00) | (bgra >> 24);
                }
                layers[i] = new Layer(glyph, argb);
            }
            var result = new ColorGlyphFont();
            for (int i = 0; i < baseCount; i++)
            {
                int p = bases + 6*i;
                ushort glyph = colr.U16(p), first = colr.U16(p+2), length = colr.U16(p+4);
                if (glyph >= glyphCount || length == 0 || first + length > layerCount || result.glyphs.ContainsKey(glyph)) return false;
                result.glyphs.Add(glyph, new Layers(layers, first, length));
            }
            font = result;
            return true;
        }
        catch (InvalidDataException) { return false; }
    }
}
