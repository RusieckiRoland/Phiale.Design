using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Phiale.Design.Wpf;

namespace Phiale.Design.Wpf.EmojiTests;

internal static class Program
{
    private const string Sample = "Zażółć gęślą! A😀B 🙂 👍🏽 🇵🇱 👨‍👩‍👧‍👦 ❤️ ♥ #️⃣\r\nאבג 😀 123";
    private static int checks;
    private static TextBox native = null!, candidate = null!;
    private static Window host = null!;
    private static string output = "";

    [MTAThread] private static int Main(string[] args)
    {
        PrivateStation.CaptureKeyboardLayout();
        PrivateStation.Enter();
        int code = 1;
        var thread = new System.Threading.Thread(()=>code = Run(args));
        thread.SetApartmentState(System.Threading.ApartmentState.STA);
        thread.Start(); thread.Join();
        return code;
    }

    private static int Run(string[] args)
    {
        try
        {
            output = Path.GetFullPath(args[0]);
            Directory.CreateDirectory(output);

            var app = new Application();
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Phiale.Design.Wpf;component/Themes/Palette.xaml") });
            native = MakeEditor(); candidate = MakeEditor();
            var panel = new Grid(); panel.Children.Add(native); panel.Children.Add(candidate);
            host = new Window { Content=panel, SizeToContent=SizeToContent.WidthAndHeight, ShowInTaskbar=false, ShowActivated=false };
            host.Show(); Pump();
            Check(!WpfEmojiRendering.ColorEmojiEnabled,"default native");
            var reference = Pixels(candidate);
            WpfEmojiRendering.RegisterEditor(candidate); Pump();
            Check(reference.SequenceEqual(Pixels(candidate)),"default image identical to unregistered editor");
            Save(candidate,"native");
            var rects = Enumerable.Range(0,Sample.Length).Select(i=>candidate.GetRectFromCharacterIndex(i)).ToArray();
            WpfEmojiRendering.ColorEmojiEnabled = true; Pump();
            Save(candidate,"color");
            Check(HasColor(candidate),"colored ink in element-only bitmap");
            Check(rects.SequenceEqual(Enumerable.Range(0,Sample.Length).Select(i=>candidate.GetRectFromCharacterIndex(i))),"native caret geometry, wrapping and bidi");
            foreach (string s in new[]{"😀","🙂","👍🏽","🇵🇱","👨‍👩‍👧‍👦","❤️","#️⃣"})
            {
                int index=Sample.IndexOf(s,StringComparison.Ordinal);
                Check(SlotHasColor(candidate,index,s.Length),"colored slot "+s);
            }
            Check(!SlotHasColor(candidate,Sample.IndexOf('♥'),1),"text-presentation heart remains native");
            for(int i=0;i<3;i++)
            {
                WpfEmojiRendering.ColorEmojiEnabled=false; Pump();
                Check(reference.SequenceEqual(Pixels(candidate)),"pixel-identical after disable "+i);
                WpfEmojiRendering.ColorEmojiEnabled=true; Pump();
                Check(HasColor(candidate),"color after re-enable "+i);
            }
            EditTests();
            ViewTests(); ResizeFrames();
            RendererTests.Run(candidate,output);
            Perf();
            Console.WriteLine("PASS "+checks+" assertions");
            host.Close();
            return 0;
        }
        catch(Exception e) { Console.Error.WriteLine(e); return 1; }
    }
    private static void ResizeFrames()
    {
        candidate.Text = "Tekst w pierwszym wierszu\n😀";
        candidate.TextWrapping = TextWrapping.Wrap;
        WpfEmojiRendering.ColorEmojiEnabled = true;
        Pump();
        var width = candidate.Width;
        var height = candidate.Height;
        for (int frame = 0; frame < 8; frame++)
        {
            candidate.Width = width - frame * 25;
            candidate.Height = height + frame * 10;
            host.UpdateLayout();
            Check(HasColor(candidate), "emoji remains colored before the dispatcher resumes after resize " + frame);
        }
        candidate.Width = width;
        candidate.Height = height;
        Pump();
    }

    private static TextBox MakeEditor() => new TextBox
    {
        Text=Sample, FontFamily=(FontFamily)Application.Current.FindResource("Phiale.Design.Text.Default.FontFamily"),
        HorizontalAlignment=HorizontalAlignment.Left, FontSize=20, Width=640, Height=120, AcceptsReturn=true, Background=Brushes.White, Foreground=Brushes.Black
    };
    private static void Pump()
    {
        host.UpdateLayout();
        host.Dispatcher.Invoke(()=>{}, DispatcherPriority.ApplicationIdle);
    }
    internal static void Check(bool condition,string label)
    {
        if(!condition) throw new InvalidOperationException(label);
        checks++;
        Console.WriteLine("PASS "+label);
    }
    private static RenderTargetBitmap Image(FrameworkElement element,double scale=1)
    {
        var b=new RenderTargetBitmap((int)Math.Ceiling(element.ActualWidth*scale),(int)Math.Ceiling(element.ActualHeight*scale),96*scale,96*scale,PixelFormats.Pbgra32);
        b.Render(element); return b;
    }
    private static byte[] Pixels(FrameworkElement element)
    {
        var b=Image(element); var bytes=new byte[b.PixelWidth*b.PixelHeight*4];
        b.CopyPixels(bytes,b.PixelWidth*4,0); return bytes;
    }
    private static bool Vivid(byte[] p,int i) => Math.Max(p[i],Math.Max(p[i+1],p[i+2]))-Math.Min(p[i],Math.Min(p[i+1],p[i+2]))>75;
    private static bool HasColor(TextBox box)
    {
        var p=Pixels(box);
        for(int i=0;i<p.Length;i+=4) if(Vivid(p,i)) return true;
        return false;
    }
    private static bool SlotHasColor(TextBox box,int index,int length)
    {
        var a=box.GetRectFromCharacterIndex(index); var b=box.GetRectFromCharacterIndex(index+length-1,true);
        var data=Pixels(box); int stride=(int)box.ActualWidth;
        for(int y=Math.Max(0,(int)Math.Ceiling(a.Y));y<Math.Min(box.ActualHeight,a.Bottom);y++)
            for(int x=Math.Max(0,(int)Math.Ceiling(Math.Min(a.X,b.X)));x<Math.Min(stride,Math.Max(a.X,b.X));x++)
                if(Vivid(data,(y*stride+x)*4)) return true;
        return false;
    }
    private static void Save(FrameworkElement e,string name,double scale=1)
    {
        var png=new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(Image(e,scale)));
        using var f=File.Create(Path.Combine(output,name+".png")); png.Save(f);
    }
    private static void Reset(TextBox e,string text,int start,int length)
    {
        e.IsReadOnly=false; e.IsUndoEnabled=false; e.Text=text; e.IsUndoEnabled=true; e.Select(start,length); Pump();
    }
    private static void Type(TextBox e,string value)
    {
        var composition=new TextComposition(InputManager.Current,e,value);
        e.RaiseEvent(new TextCompositionEventArgs(Keyboard.PrimaryDevice,composition){RoutedEvent=TextCompositionManager.TextInputEvent});
    }
    private static void Compare(string name,string initial,int start,int length,Action<TextBox> edit,Func<TextBox,bool>? expected=null)
    {
        foreach(var box in new[]{native,candidate})
        {
            Reset(box,initial,start,length);
            edit(box); Pump();
        }
        Check(native.Text==candidate.Text && native.SelectionStart==candidate.SelectionStart && native.SelectionLength==candidate.SelectionLength
            && native.CanUndo==candidate.CanUndo && native.CanRedo==candidate.CanRedo, name+" native parity");
        if(expected!=null && !expected(candidate))
            throw new InvalidOperationException(name+" unexpected native text: "+candidate.Text.Replace("\r","<CR>").Replace("\n","<LF>"));
        if(expected!=null) Check(true,name+" expected effect");
    }
    private static void EditTests()
    {
        foreach (var emoji in new[]{"😀","👍🏽","🇵🇱","👨‍👩‍👧‍👦","1️⃣","❤️"})
        {
            string initial="A"+emoji+"B";
            Compare("Backspace "+emoji,initial,1+emoji.Length,0,e=>EditingCommands.Backspace.Execute(null,e),e=>e.Text!=initial);
            Compare("Delete "+emoji,initial,1,0,e=>EditingCommands.Delete.Execute(null,e),e=>e.Text!=initial);
            Compare("replace selection "+emoji,initial,1,emoji.Length,e=>Type(e,"Ś"),e=>e.Text=="AŚB");
            Compare("delete selection "+emoji,initial,1,emoji.Length,e=>EditingCommands.Delete.Execute(null,e),e=>e.Text=="AB");
            Compare("partial UTF16 selection "+emoji,initial,2,1,e=>EditingCommands.Backspace.Execute(null,e));
            Compare("extend right "+emoji,initial,1,0,e=>EditingCommands.SelectRightByCharacter.Execute(null,e),e=>e.SelectionLength>0);
        }
        Compare("Backspace at start","😀",0,0,e=>EditingCommands.Backspace.Execute(null,e),e=>e.Text=="😀");
        Compare("Delete at end","😀",2,0,e=>EditingCommands.Delete.Execute(null,e),e=>e.Text=="😀");
        Compare("multiline join","abc\r\n😀",5,0,e=>EditingCommands.Backspace.Execute(null,e),e=>e.Text=="abc😀");
        Compare("Ctrl+Backspace","one 😀 two",10,0,e=>EditingCommands.DeletePreviousWord.Execute(null,e),e=>!e.Text.EndsWith("two"));
        Compare("Ctrl+Delete","one 😀 two",0,0,e=>EditingCommands.DeleteNextWord.Execute(null,e),e=>!e.Text.StartsWith("one"));
        Compare("mixed replace / undo / redo","A😀B",1,2,e=>{Type(e,"🇵🇱"); e.Undo(); e.Redo();},e=>e.Text=="A🇵🇱B");
        Compare("read only","A😀B",1,2,e=>{e.IsReadOnly=true;EditingCommands.Delete.Execute(null,e);Type(e,"X");},e=>e.Text=="A😀B");
        foreach(bool caps in new[]{false,true}) foreach(bool shift in new[]{false,true})
        {
            string letter=PrivateStation.TranslateLetter(caps,shift);
            Compare($"CapsLock={caps} Shift={shift}","😀",2,0,e=>Type(e,letter),e=>e.Text=="😀"+(caps^shift?"A":"a"));
        }
        var polish=PrivateStation.TranslateLetter(false,false,true);
        Compare("Polish AltGr+O","😀",0,0,e=>Type(e,polish),e=>e.Text=="ó😀");
        const string clipboard="👨‍👩‍👧‍👦 🇵🇱";
        Compare("copy/cut/paste Unicode","X"+clipboard+"Y",1,clipboard.Length,e=>
        {
            e.Copy(); Check(Clipboard.GetText()==clipboard,"private Unicode clipboard copy");
            e.Cut(); Check(e.Text=="XY" && Clipboard.GetText()==clipboard,"cut preserves complete sequence");
            e.Paste();
        },e=>e.Text=="X"+clipboard+"Y");
        Compare("paste multiline","😀",0,2,e=>{Clipboard.SetText("ł\r\n👍🏽");e.Paste();},e=>e.Text=="ł\r\n👍🏽");
        Compare("word selection","Ilość 😀 test",0,0,e=>EditingCommands.SelectRightByWord.Execute(null,e),e=>e.SelectionLength>=5);
        Compare("Home / shift+End","Ilość 😀 test",3,0,e=>{EditingCommands.MoveToLineStart.Execute(null,e);EditingCommands.SelectToLineEnd.Execute(null,e);},e=>e.SelectedText=="Ilość 😀 test");
        Compare("select all and clear","😀\r\nł",2,0,e=>{e.SelectAll();EditingCommands.Delete.Execute(null,e);},e=>e.Text=="");
        Compare("read-only copy","A🇵🇱B",1,4,e=>{e.IsReadOnly=true;e.Copy();},e=>Clipboard.GetText()=="🇵🇱" && e.Text=="A🇵🇱B");
        Compare("paste into read-only editor","A😀B",1,2,e=>{e.IsReadOnly=true;Clipboard.SetText("ż");if(ApplicationCommands.Paste.CanExecute(null,e)) ApplicationCommands.Paste.Execute(null,e);},e=>e.Text=="A😀B");
        Compare("enter at emoji boundary","A😀B",3,0,e=>
        {
            e.Focus();
            e.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(e),Environment.TickCount,Key.Return){RoutedEvent=Keyboard.KeyDownEvent});
        },e=>e.Text=="A😀\r\nB");
        Compare("maximum UTF16 length","ABC😀",5,0,e=>{e.MaxLength=5;Type(e,"Z");e.MaxLength=0;},e=>e.Text=="ABC😀");
        var peer=new TextBoxAutomationPeer(candidate);
        var provider=(IValueProvider)peer.GetPattern(PatternInterface.Value);
        Check(provider.Value==candidate.Text,"UI Automation exposes original Unicode");
    }

    private static void ViewTests()
    {
        Reset(native,Sample,0,0); Reset(candidate,Sample,0,0);
        Check(Enumerable.Range(0,100).All(i=>native.GetCharacterIndexFromPoint(new Point(i*4,12),true)==candidate.GetCharacterIndexFromPoint(new Point(i*4,12),true)),"mouse hit-testing agrees across native glyph boundaries");
        Reset(candidate,"A😀B",1,2);
        Check(SlotHasColor(candidate,1,2),"selected emoji retains visible ink");
        candidate.Select(3,0);
        var comp=new TextComposition(InputManager.Current,candidate,"");
        candidate.RaiseEvent(new TextCompositionEventArgs(Keyboard.PrimaryDevice,comp){RoutedEvent=TextCompositionManager.PreviewTextInputStartEvent});
        Pump(); Check(!HasColor(candidate),"native rendering during IME preedit");
        candidate.RaiseEvent(new TextCompositionEventArgs(Keyboard.PrimaryDevice,comp){RoutedEvent=TextCompositionManager.PreviewTextInputEvent});
        Pump(); Check(HasColor(candidate),"color resumes after composition");
        candidate.RaiseEvent(new TextCompositionEventArgs(Keyboard.PrimaryDevice,comp){RoutedEvent=TextCompositionManager.PreviewTextInputUpdateEvent});
        Pump(); Check(!HasColor(candidate),"preedit update renders natively");
        candidate.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(candidate),Environment.TickCount,Key.Escape){RoutedEvent=Keyboard.KeyUpEvent});
        Pump(); Check(HasColor(candidate),"Escape restores color after canceled preedit without typing");
        Reset(candidate,string.Join("\r\n",Enumerable.Repeat("Polski 😀",80)),0,0);
        candidate.ScrollToEnd(); Pump();
        Check(candidate.VerticalOffset>0 && HasColor(candidate),"scroll to last line");
        int index=candidate.Text.Length-2;
        candidate.Select(index,2); candidate.SelectedText="🦊"; Pump();
        var saved=candidate.Text; var caret=candidate.CaretIndex; var offset=candidate.VerticalOffset;
        WpfEmojiRendering.ColorEmojiEnabled=false; Pump();
        Check(candidate.Text==saved && candidate.CaretIndex==caret && candidate.VerticalOffset==offset && candidate.CanUndo,"switch off mid-edit retains view, selection and undo");
        candidate.Undo(); Check(candidate.Text.EndsWith("😀"),"undo survives switch");
        WpfEmojiRendering.ColorEmojiEnabled=true;
        Reset(candidate,Sample,0,0); candidate.ScrollToHome(); Pump();
        foreach(double scale in new[]{1.0,1.25,1.5,2.0}) Save(candidate,"scale-"+(scale*100),scale);
        candidate.Width=135; candidate.TextWrapping=TextWrapping.Wrap; Pump();
        Check(candidate.LineCount>2 && HasColor(candidate),"narrow wrapped editor");
        candidate.Width=640; candidate.TextWrapping=TextWrapping.NoWrap;
        Reset(candidate,Sample,0,0);
        RendererTests.Export(candidate,output);
        Reset(candidate,string.Concat(Enumerable.Repeat("abc 😀 ",600)),0,0);
        candidate.ScrollToHorizontalOffset(10000); Pump();
        Check(candidate.HorizontalOffset>0 && HasColor(candidate),"long horizontal scroll retains visible emoji");
        candidate.ScrollToHorizontalOffset(0);
        Reset(candidate,"bez emoji: Ilość uwag",0,0); Pump();
        var plain=Pixels(candidate); WpfEmojiRendering.ColorEmojiEnabled=false; Pump();
        Check(plain.SequenceEqual(Pixels(candidate)),"plain Polish text unchanged when enabled");
        Reset(candidate,Sample,0,0);
        var before=Pixels(candidate);
        WpfEmojiRendering.ColorEmojiEnabled=true; Pump();
        WpfEmojiRendering.UnregisterEditor(candidate); Pump();
        Check(before.SequenceEqual(Pixels(candidate)),"unregister restores native line drawings");
        WpfEmojiRendering.RegisterEditor(candidate); Pump();
        Check(HasColor(candidate),"re-register active editor");
        var popupEditor=MakeEditor();
        WpfEmojiRendering.RegisterEditor(popupEditor);
        var popup=new System.Windows.Controls.Primitives.Popup { Child=popupEditor, PlacementTarget=candidate, IsOpen=true };
        Pump(); Check(HasColor(popupEditor),"separate popup observes application opt-in");
        WpfEmojiRendering.ColorEmojiEnabled=false; Pump();
        Check(!HasColor(popupEditor),"open popup observes global switch off");
        popup.IsOpen=false;
        var content=(Grid)host.Content;
        WpfEmojiRendering.ColorEmojiEnabled=true; Pump();
        candidate.Text="nowa 🦊"; content.Children.Remove(candidate);
        WpfEmojiRendering.ColorEmojiEnabled=false; Pump(); content.Children.Add(candidate); Pump();
        Check(candidate.Text=="nowa 🦊" && !HasColor(candidate),"unload with pending edit and reattach while disabled");
    }
    private static void Perf()
    {
        foreach(bool active in new[]{false,true})
        {
            WpfEmojiRendering.ColorEmojiEnabled=active;
            foreach(string text in new[]{"Zażółć gęślą jaźń","A😀B 👍🏽 ❤️ 🇵🇱","😀 😍 👍🏽 🇵🇱 👨‍👩‍👧‍👦"})
            {
                var samples=new List<double>(); var timer=new Stopwatch();
                for(int i=0;i<31;i++)
                {
                    timer.Restart(); candidate.Text=text+i; Pump(); timer.Stop(); samples.Add(timer.Elapsed.TotalMilliseconds);
                }
                double cold=samples[0];samples.RemoveAt(0);samples.Sort();
                Console.WriteLine($"PERF editor refresh enabled={active} text={text} first={cold:F3}ms median={samples[15]:F3}ms p95={samples[28]:F3}ms");
            }
        }
    }
}
