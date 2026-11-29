using System;

namespace Phiale.Design;

/// <summary>
/// Resolves token roles into metrics. The values live in the design tokens (XAML or AXAML of the platform packages);
/// this class only knows the role names and the rule that Touch sets floors. One implementation serves all platforms.
/// </summary>
public static class DesignMetricResolver
{
    public const string RolePrefix = "Phiale.Design.";

    /// <summary>Effective interaction: Auto is Touch only when the host reports that touch is the primary input.</summary>
    public static bool IsTouch(DesignInteractionMode mode, bool prefersTouch) =>
        mode == DesignInteractionMode.Touch || (mode == DesignInteractionMode.Auto && prefersTouch);

    /// <param name="role">Returns the numeric token with the given full key, for example <c>Phiale.Design.Size.Field.Height.Compact</c>.</param>
    public static FieldMetrics ResolveField(DesignDensity density, DesignInteractionMode mode, bool prefersTouch, Func<string, double> role)
    {
        if (role == null) throw new ArgumentNullException(nameof(role));
        if (!Enum.IsDefined(typeof(DesignDensity), density)) throw new ArgumentOutOfRangeException(nameof(density));
        double N(string name) => role(RolePrefix + name);
        string d = density.ToString();

        double height = N("Size.Field.Height." + d);
        double labelGap = N("Size.Field.LabelGap." + d);
        double icon = N("Size.Field.IconTarget." + d);
        double paddingEnd = N("Size.Field.Padding.End");
        double gap = 0;
        bool touch = IsTouch(mode, prefersTouch);
        if (touch)
        {
            height = Math.Max(height, N("Size.Touch.Field.MinHeight"));
            labelGap = Math.Max(labelGap, N("Size.Touch.Field.LabelGap"));
            icon = Math.Max(icon, N("Size.Touch.Target.Min"));
            paddingEnd = Math.Min(paddingEnd, N("Size.Touch.Field.Padding.End"));
            gap = N("Size.Touch.Target.Gap");
        }
        return new FieldMetrics(density, touch, height, N("Text.Field.FontSize." + d), labelGap, icon,
            N("Size.Field.Padding.Start." + d), paddingEnd, gap, N("Size.Field.MessageRow.Height"), N("Text.Caption.FontSize"),
            N("Text.BodySmall.LineHeight"), N("Text.Caption.LineHeight"), N("Text.Field.LineHeight." + d),
            N("Size.Field.Floating.TextInset"), N("Size.Field.MessageGap"), N("Size.Field.Floating.MessageGap"));
    }
}
