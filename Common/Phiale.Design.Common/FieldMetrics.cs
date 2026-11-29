namespace Phiale.Design;

/// <summary>Metrics of an input field resolved from the design tokens for one density and interaction mode. All values are DIP.</summary>
public sealed class FieldMetrics
{
    public FieldMetrics(DesignDensity density, bool isTouch, double height, double fontSize, double labelGap,
        double iconTarget, double paddingStart, double paddingEnd, double targetGap, double messageRowHeight, double captionFontSize,
        double labelLineHeight, double captionLineHeight, double valueLineHeight = 0, double floatingTextInset = 0, double messageGap = 0, double floatingMessageGap = 0)
    {
        Density = density;
        IsTouch = isTouch;
        Height = height;
        FontSize = fontSize;
        LabelGap = labelGap;
        IconTarget = iconTarget;
        PaddingStart = paddingStart;
        PaddingEnd = paddingEnd;
        TargetGap = targetGap;
        MessageRowHeight = messageRowHeight;
        CaptionFontSize = captionFontSize;
        LabelLineHeight = labelLineHeight;
        CaptionLineHeight = captionLineHeight;
        ValueLineHeight = valueLineHeight;
        FloatingTextInset = floatingTextInset;
        MessageGap = messageGap;
        FloatingMessageGap = floatingMessageGap;
    }

    public DesignDensity Density { get; }
    /// <summary>True when the effective interaction mode is Touch.</summary>
    public bool IsTouch { get; }
    public double Height { get; }
    public double FontSize { get; }
    public double LabelGap { get; }
    /// <summary>Hit target of icon buttons inside the field.</summary>
    public double IconTarget { get; }
    public double PaddingStart { get; }
    public double PaddingEnd { get; }
    /// <summary>Minimum gap between neighbouring targets (Touch only, otherwise 0).</summary>
    public double TargetGap { get; }
    public double MessageRowHeight { get; }
    public double CaptionFontSize { get; }
    /// <summary>Line height of the label (13/16).</summary>
    public double LabelLineHeight { get; }
    /// <summary>Line height of hint, message and counter (12/14).</summary>
    public double CaptionLineHeight { get; }
    public double ValueLineHeight { get; }
    /// <summary>Top inset of the content line when the floating label is raised.</summary>
    public double FloatingTextInset { get; }
    /// <summary>Space between the field border and its message row.</summary>
    public double MessageGap { get; }
    public double FloatingMessageGap { get; }

    public override bool Equals(object? obj) => obj is FieldMetrics o && Density == o.Density && IsTouch == o.IsTouch &&
        Height == o.Height && FontSize == o.FontSize && LabelGap == o.LabelGap && IconTarget == o.IconTarget &&
        PaddingStart == o.PaddingStart && PaddingEnd == o.PaddingEnd && TargetGap == o.TargetGap &&
        MessageRowHeight == o.MessageRowHeight && CaptionFontSize == o.CaptionFontSize &&
        LabelLineHeight == o.LabelLineHeight && CaptionLineHeight == o.CaptionLineHeight &&
        ValueLineHeight == o.ValueLineHeight && FloatingTextInset == o.FloatingTextInset && MessageGap == o.MessageGap && FloatingMessageGap == o.FloatingMessageGap;

    public override int GetHashCode() => ((int)Density * 397) ^ (int)(Height * 8) ^ (IsTouch ? 1 : 0);

    public override string ToString() => $"{Density}{(IsTouch ? "+Touch" : "")} h={Height} icon={IconTarget} gap={LabelGap}";
}
