using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace Phiale.Design.WinUI;

/// <summary>Sizes rail tab chrome from the final bounds of its label and padding.</summary>
public sealed class RailTabChromePanel : Panel
{
    protected override Size MeasureOverride(Size availableSize)
    {
        if (Children.Count == 0) return new Size();
        var content = Children[Children.Count - 1];
        content.Measure(availableSize);
        var size = content.DesiredSize;
        for (var index = 0; index < Children.Count - 1; index++)
            Children[index].Measure(size);
        return size;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var bounds = new Rect(0, 0, finalSize.Width, finalSize.Height);
        foreach (var child in Children)
            child.Arrange(bounds);
        return finalSize;
    }
}
