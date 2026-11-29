using System;
using System.IO;
using System.Linq;
using Phiale.Design.Typography;
using NUnit.Framework;

namespace Phiale.Design.Tests;

public class ColorGlyphTests
{
    // Hand-authored SFNT fixture: one base glyph and two layers, the second
    // uses the caller's foreground. The chosen palette starts at record one.
    private static byte[] Fixture()
    {
        var b = new byte[126];
        void W(int p, int v) { b[p]=(byte)(v>>8); b[p+1]=(byte)v; }
        void D(int p, int v) { W(p,v>>16); W(p+2,v); }
        void Table(int p,string tag,int offset,int length)
        {
            for(int i=0;i<4;i++) b[p+i]=(byte)tag[i];
            D(p+8,offset); D(p+12,length);
        }
        D(0,0x10000); W(4,3);
        Table(12,"COLR",60,28); Table(28,"CPAL",88,22); Table(44,"maxp",110,6);
        W(62,1); D(64,14); D(68,20); W(72,2); W(74,1); W(78,2);
        W(80,2); W(82,0); W(84,3); W(86,65535);
        W(90,1); W(92,1); W(94,2); D(96,14); W(100,1);
        b[106]=0x33; b[107]=0x22; b[108]=0x11; b[109]=0x44;
        W(114,4);
        return b;
    }

    [Test] public void ResolvesOrderedLayersAndPaletteAlpha()
    {
        Assert.That(ColorGlyphFont.TryRead(Fixture(),out var font));
        Assert.That(font!.TryGetLayers(1,out var layers));
        Assert.That(layers.Count,Is.EqualTo(2));
        Assert.That(layers[0].Glyph,Is.EqualTo(2));
        Assert.That(layers[0].Argb,Is.EqualTo(0x44112233u));
        Assert.That(layers[1].Glyph,Is.EqualTo(3));
        Assert.That(layers[1].Argb,Is.Null);
        Assert.That(font.TryGetLayers(9,out _),Is.False);
    }
    [TestCase(20,255)] [TestCase(27,4)] [TestCase(60,1)] [TestCase(68,255)]
    [TestCase(78,255)] [TestCase(80,255)] [TestCase(82,1)] [TestCase(100,255)] [TestCase(114,0,0)]
    public void RejectsInvalidRanges(int index,int value,int adjacent=-1)
    {
        var b=Fixture(); b[index]=(byte)value;
        if(adjacent>=0) b[index+1]=(byte)adjacent;
        Assert.That(ColorGlyphFont.TryRead(b,out var font),Is.False);
        Assert.That(font,Is.Null);
    }
    [Test] public void EveryTruncatedTableFailsBeforePublishingAnyLayer()
    {
        var b=Fixture();
        for(int length=0;length<116;length++)
            Assert.That(ColorGlyphFont.TryRead(b.Take(length).ToArray(),out _),Is.False,"Length "+length);
    }
    private static EmojiSequenceIndex Index()
    {
        ColorGlyphFont.TryRead(Fixture(),out var font);
        return new EmojiSequenceIndex(new StringReader("😀\t1\n👍🏽\t1\n❤️\t1\n🇵🇱\t1\n"),font!);
    }
    [TestCase("😀",true)] [TestCase("👍🏽",true)] [TestCase("🇵🇱",true)] [TestCase("❤️",true)]
    [TestCase("❤︎",false)] [TestCase("❤",false)] [TestCase("😀‍🦊",false)] [TestCase("😀🏽",false)]
    [TestCase("😀\u0301",false)] [TestCase("🇵🇫",false)] [TestCase("😀‍",false)]
    public void ConsumesEntireSequence(string value,bool supported)
    {
        int pos=0;
        Assert.That(Index().Read(value,ref pos,value.Length,out _),Is.EqualTo(supported));
        Assert.That(pos,Is.EqualTo(value.Length));
    }
    [Test] public void IsolatedSurrogateDoesNotConsumeNextEmoji()
    {
        string value="\uD83D😀";
        var index=Index(); int pos=0;
        Assert.That(index.Read(value,ref pos,value.Length,out _),Is.False);
        Assert.That(pos,Is.EqualTo(1));
        Assert.That(index.Read(value,ref pos,value.Length,out _));
    }
    [Test] public void MismatchedIndexIsRejected()
    {
        ColorGlyphFont.TryRead(Fixture(),out var font);
        Assert.Throws<InvalidDataException>(()=>new EmojiSequenceIndex(new StringReader("😀\t4"),font!));
    }
}
