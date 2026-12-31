namespace Phiale.Design;

/// <summary>Semantic typography shared by controls that use a floating label.</summary>
public static class FloatingLabelTypography
{
    public static string LabelForegroundRole(bool raised, bool enabled) =>
        enabled ? raised ? "Text.Primary" : "Text.Secondary" : "Disabled.Text";

    public static string ValueForegroundRole(bool enabled) =>
        enabled ? "Text.Primary" : "Disabled.Text";

    public static string LabelFontWeightToken(bool raised) =>
        DesignMetricResolver.RolePrefix + (raised ? "Text.Field.Label.FontWeight" : "Text.Body.FontWeight");

    public static double LabelFontSize(bool raised, FieldMetrics metrics) =>
        raised ? metrics.CaptionFontSize : metrics.FontSize;
}
