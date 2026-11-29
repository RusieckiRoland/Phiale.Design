using System;
using System.IO;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.Storage;
namespace Foundation.WinUI;
public sealed partial class MainWindow
{
    private async Task CheckTypography()
    {
        var family=(FontFamily)Application.Current.Resources["Phiale.Design.Text.Default.FontFamily"];
        Require(family.Source=="ms-appx:///Phiale.Design.WinUI/Assets/Fonts/Inter/Inter.ttc#Inter","Default font references the bundled Design family.");
        var assetPath=Path.Combine(AppContext.BaseDirectory,"Phiale.Design.WinUI","Assets","Fonts","Inter","Inter.ttc");
        var bytes=await File.ReadAllBytesAsync(assetPath);
        Require(bytes.Length>12 && bytes[0]=='t' && bytes[1]=='t' && bytes[2]=='c' && bytes[3]=='f' && bytes[11]==6,"Bundled collection contains six real faces.");
        string reference=Path.Combine(Output,"inter-widths.csv");
        var widths=new System.Collections.Generic.List<string>();
        foreach(var weight in new[]{FontWeights.Normal,FontWeights.SemiBold,FontWeights.Bold})
        {
            var sample=new TextBlock { Text="IIIIIIIIII", FontFamily=family, FontWeight=weight, FontSize=100 };
            sample.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
            Require(sample.DesiredSize.Width>0,"Inter sample is measurable.");
            widths.Add(weight.Weight+";"+sample.DesiredSize.Width.ToString(CultureInfo.InvariantCulture));
            if(File.Exists(reference)) foreach(var line in File.ReadAllLines(reference)) {
                var fields=line.Split(';');if(fields[0]!=weight.Weight.ToString(CultureInfo.InvariantCulture))continue;
                double expected=double.Parse(fields[1],CultureInfo.InvariantCulture);
                Require(Math.Abs(sample.DesiredSize.Width-expected)<1,"WinUI resolves the same real Inter weight as WPF: "+weight.Weight+" expected="+expected+" actual="+sample.DesiredSize.Width);
            }
        }
        Directory.CreateDirectory(Output);File.WriteAllLines(Path.Combine(Output,"inter-winui-widths.csv"),widths);
    }
}
