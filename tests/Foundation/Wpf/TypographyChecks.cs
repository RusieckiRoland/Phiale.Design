using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
namespace Foundation.Wpf;
public partial class MainWindow
{
    private void CheckTypography()
    {
        var widths=new System.Collections.Generic.List<string>();
        var family=(FontFamily)FindResource("Phiale.Design.Text.Default.FontFamily");
        Require(family.Source.Contains("Phiale.Design.Wpf;component/Assets/Fonts/Inter"),"Default font must load from Design assets.");
        Require(((FontFamily)FindResource("Phiale.Design.Text.Body.FontFamily")).Source==family.Source,"Body compatibility role follows Default.");
        foreach(var weight in new[]{FontWeights.Thin,FontWeights.Light,FontWeights.Normal,FontWeights.Medium,FontWeights.SemiBold,FontWeights.Bold})
        {
            var typeface=new Typeface(family,FontStyles.Normal,weight,FontStretches.Normal);
            Require(typeface.TryGetGlyphTypeface(out var glyph),"Bundled typeface resolves: "+weight);
            Require(glyph.FamilyNames.Values.Any(n=>n.StartsWith("Inter")),"Resolved face is Inter: "+weight);
            Require(glyph.Weight==weight && !typeface.IsBoldSimulated,"Real bundled weight: "+weight);
            Require(glyph.FontUri.OriginalString.Contains("Phiale.Design.Wpf"),"Installed fonts must not hide missing resources.");
            var sample=new System.Windows.Controls.TextBlock { Text="IIIIIIIIII", FontFamily=family, FontWeight=weight, FontSize=100 };
            sample.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
            widths.Add(weight.ToOpenTypeWeight()+";"+sample.DesiredSize.Width.ToString(System.Globalization.CultureInfo.InvariantCulture));
            foreach(char c in "Zażółć gęślą jaźń ĄĆĘŁŃÓŚŹŻ") Require(glyph.CharacterToGlyphMap.ContainsKey(c),"Polish glyph: "+c);
        }
        System.IO.Directory.CreateDirectory(Output);
        System.IO.File.WriteAllLines(System.IO.Path.Combine(Output,"inter-widths.csv"),widths);
    }
}
