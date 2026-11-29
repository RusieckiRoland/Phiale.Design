using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Xps.Packaging;
using Phiale.Design.Wpf;

namespace Phiale.Design.Wpf.EmojiTests;

internal static class RendererTests
{
    internal static void Run(TextBox editor,string output)
    {
        BrokenOutlineUsesNativeInk(editor);
        var timer=Stopwatch.StartNew();
        var art=EmojiArtwork.Load() ?? throw new InvalidOperationException("Missing font");
        double load=timer.Elapsed.TotalMilliseconds;
        var uri=new Uri("pack://application:,,,/Phiale.Design.Wpf;component/Assets/Fonts/Twemoji/sequences.tsv");
        using var reader=new StreamReader(Application.GetResourceStream(uri).Stream);
        var times=new List<double>(); var ids=new HashSet<ushort>(); string? line;
        int rows=0;
        while((line=reader.ReadLine())!=null)
        {
            int tab=line.IndexOf('\t');int pos=0;
            ushort expected=ushort.Parse(line.Substring(tab+1),CultureInfo.InvariantCulture);
            if(!art.Sequences.Read(line,ref pos,tab,out ushort glyph) || glyph!=expected || pos!=tab)
                throw new InvalidOperationException("Incomplete packaged sequence "+expected);
            timer.Restart();
            var drawing=art.Get(glyph,Brushes.Black);
            times.Add(timer.Elapsed.TotalMilliseconds);
            if(drawing==null || !drawing.Drawing.IsFrozen || drawing.Bounds.IsEmpty || art.CachedCount>EmojiArtwork.CacheLimit)
                throw new InvalidOperationException("Missing artwork or cache overflow at "+glyph);
            ids.Add(glyph); rows++;
        }
        Program.Check(rows==3944 && ids.Count>128,"complete packaged Unicode Emoji 17 corpus and bounded cache");
        times.Sort();
        int offset=0;
        art.Sequences.Read("😀",ref offset,2,out var smile);
        var first=art.Get(smile,Brushes.Black);
        var counter=typeof(GC).GetMethod("GetAllocatedBytesForCurrentThread",Type.EmptyTypes);
        var allocated=counter==null?null:(Func<long>)Delegate.CreateDelegate(typeof(Func<long>),counter);
        long before=allocated?.Invoke()??0;
        timer.Restart();
        for(int i=0;i<10000;i++)
            if(!ReferenceEquals(first,art.Get(smile,Brushes.Black))) throw new InvalidOperationException("cache miss");
        timer.Stop();
        long? delta=allocated==null?null:allocated()-before;
        Console.WriteLine($"PERF font load={load:F2}ms, glyph median={times[times.Count/2]:F3}ms p95={times[(int)(times.Count*0.95)]:F3}ms; 10k warm hits={timer.Elapsed.TotalMilliseconds:F3}ms allocated={delta?.ToString()??"unavailable"} B, cache={art.CachedCount}");
        Program.Check(delta==null || delta==0,"warm lookups allocate no managed objects on measured runtimes");
    }

    private static void BrokenOutlineUsesNativeInk(TextBox editor)
    {
        WpfEmojiRendering.ColorEmojiEnabled=false;
        editor.Text="A😀B"; editor.Select(0,0);
        void Pump() { editor.UpdateLayout(); editor.Dispatcher.Invoke(()=>{},System.Windows.Threading.DispatcherPriority.ApplicationIdle); }
        byte[] Pixels()
        {
            var b=new RenderTargetBitmap((int)editor.ActualWidth,(int)editor.ActualHeight,96,96,PixelFormats.Pbgra32);
            b.Render(editor); var pixels=new byte[b.PixelWidth*b.PixelHeight*4]; b.CopyPixels(pixels,b.PixelWidth*4,0); return pixels;
        }
        Pump(); var original=Pixels();
        const string folder="pack://application:,,,/Phiale.Design.Wpf;component/Assets/Fonts/Twemoji/";
        using var stream=Application.GetResourceStream(new Uri(folder+"TwemojiMozilla.ttf")).Stream;
        using var bytes=new MemoryStream(); stream.CopyTo(bytes);
        if(!Phiale.Design.Typography.ColorGlyphFont.TryRead(bytes.ToArray(),out var font) || font==null) throw new InvalidDataException();
        using var reader=new StreamReader(Application.GetResourceStream(new Uri(folder+"sequences.tsv")).Stream);
        var index=new Phiale.Design.Typography.EmojiSequenceIndex(reader,font);
        int calls=0;
        var fault=new EmojiArtwork(glyph=>
        {
            if(++calls==2) throw new FileFormatException("Deliberately invalid second layer");
            return new RectangleGeometry(new Rect(0,0,10,10));
        },font,index);
        using var adapter=new EmojiEditor(editor,()=>fault); Pump();
        Program.Check(calls==2 && original.SequenceEqual(Pixels()),"invalid second outline retains the entire original native glyph");
        editor.Select(0,1); editor.Select(0,0); Pump();
        Program.Check(calls==2 && fault.CachedCount==0,"failed face is not retried on each edit");
    }

    internal static void Export(Visual editor,string output)
    {
        var path=Path.Combine(output,"field.xps");
        using(var xps=new XpsDocument(path,FileAccess.ReadWrite))
            XpsDocument.CreateXpsDocumentWriter(xps).Write(editor);
        using var saved=new XpsDocument(path,FileAccess.Read);
        var paginator=((IDocumentPaginatorSource)saved.GetFixedDocumentSequence()).DocumentPaginator;
        var page=paginator.GetPage(0);
        var bitmap=new RenderTargetBitmap((int)Math.Ceiling(page.Size.Width),(int)Math.Ceiling(page.Size.Height),96,96,PixelFormats.Pbgra32);
        bitmap.Render(page.Visual);
        var bytes=new byte[bitmap.PixelWidth*bitmap.PixelHeight*4];
        bitmap.CopyPixels(bytes,bitmap.PixelWidth*4,0);
        int yellows=0, black=0;
        for(int i=0;i<bytes.Length;i+=4)
        {
            if(bytes[i+3]>230 && bytes[i+2]>210 && bytes[i+1]>120 && bytes[i+1]<235 && bytes[i]<110) yellows++;
            if(bytes[i+3]>230 && bytes[i]<16 && bytes[i+1]<16 && bytes[i+2]<16) black++;
        }
        Program.Check(yellows>10 && black>15,"XPS round trip retains yellow emoji ink and ordinary text");
    }
}
