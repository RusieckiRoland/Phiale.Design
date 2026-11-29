using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Phiale.Design.Common.Tests;

[TestFixture]
public class MetricResolverTests
{
    // The token values of Tokens/design.candidate.json; the resolver reads them only through this lookup.
    private static readonly Dictionary<string, double> Tokens = new()
    {
        ["Size.Field.Height.Compact"] = 28, ["Size.Field.Height.Normal"] = 32, ["Size.Field.Height.Comfortable"] = 44,
        ["Text.Field.FontSize.Compact"] = 13, ["Text.Field.FontSize.Normal"] = 14, ["Text.Field.FontSize.Comfortable"] = 14,
        ["Size.Field.LabelGap.Compact"] = 2, ["Size.Field.LabelGap.Normal"] = 2, ["Size.Field.LabelGap.Comfortable"] = 8,
        ["Size.Field.IconTarget.Compact"] = 24, ["Size.Field.IconTarget.Normal"] = 24, ["Size.Field.IconTarget.Comfortable"] = 32,
        ["Size.Field.Padding.Start.Compact"] = 8, ["Size.Field.Padding.Start.Normal"] = 10, ["Size.Field.Padding.Start.Comfortable"] = 10,
        ["Size.Field.Padding.End"] = 3, ["Size.Field.MessageRow.Height"] = 14, ["Text.Caption.FontSize"] = 12,
        ["Text.BodySmall.LineHeight"] = 16, ["Text.Caption.LineHeight"] = 14,
        ["Size.Touch.Field.MinHeight"] = 44, ["Size.Touch.Field.LabelGap"] = 6, ["Size.Touch.Field.Padding.End"] = 1,
        ["Size.Field.MessageGap"] = 2, ["Size.Field.Floating.MessageGap"] = 6, ["Size.Field.Floating.TextInset"] = 8,
        ["Text.Field.LineHeight.Compact"] = 18, ["Text.Field.LineHeight.Normal"] = 20, ["Text.Field.LineHeight.Comfortable"] = 20,
        ["Size.Touch.Target.Min"] = 40, ["Size.Touch.Target.Gap"] = 8,
    };

    private static double Lookup(string key) =>
        Tokens.TryGetValue(key.Substring(DesignMetricResolver.RolePrefix.Length), out var v) ? v : throw new KeyNotFoundException(key);

    [TestCase(DesignDensity.Compact, 28, 24, 13)]
    [TestCase(DesignDensity.Normal, 32, 24, 14)]
    [TestCase(DesignDensity.Comfortable, 44, 32, 14)]
    public void Density_selects_the_profile_roles(DesignDensity density, double height, double icon, double font)
    {
        var m = DesignMetricResolver.ResolveField(density, DesignInteractionMode.Classic, false, Lookup);
        Assert.That(new[] { m.Height, m.IconTarget, m.FontSize }, Is.EqualTo(new[] { height, icon, font }));
        Assert.That(m.MessageGap, Is.EqualTo(2));
        Assert.That(m.FloatingMessageGap, Is.EqualTo(6));
        Assert.That(m.FloatingTextInset, Is.EqualTo(8));
        Assert.That(m.ValueLineHeight, Is.EqualTo(density == DesignDensity.Compact ? 18 : 20));
        Assert.That(m.IsTouch, Is.False);
        Assert.That(m.TargetGap, Is.EqualTo(0));
    }

    [TestCase(DesignDensity.Compact, 44, 40)]
    [TestCase(DesignDensity.Normal, 44, 40)]
    [TestCase(DesignDensity.Comfortable, 44, 40)]
    public void Touch_sets_floors_and_never_lowers_a_value(DesignDensity density, double height, double target)
    {
        var m = DesignMetricResolver.ResolveField(density, DesignInteractionMode.Touch, false, Lookup);
        Assert.That(m.Height, Is.EqualTo(height));
        Assert.That(m.IconTarget, Is.EqualTo(target));
        Assert.That(m.TargetGap, Is.EqualTo(8));
        Assert.That(m.PaddingEnd, Is.EqualTo(1));
        Assert.That(m.LabelGap, Is.GreaterThanOrEqualTo(6), "Comfortable keeps its larger 8 DIP gap");
    }

    [Test]
    public void Auto_is_touch_only_when_the_host_prefers_touch()
    {
        Assert.That(DesignMetricResolver.ResolveField(DesignDensity.Normal, DesignInteractionMode.Auto, false, Lookup).IsTouch, Is.False);
        Assert.That(DesignMetricResolver.ResolveField(DesignDensity.Normal, DesignInteractionMode.Auto, true, Lookup).IsTouch, Is.True);
        Assert.That(DesignMetricResolver.IsTouch(DesignInteractionMode.Classic, true), Is.False);
    }

    [Test]
    public void A_missing_token_fails_loudly_and_an_unknown_density_is_rejected()
    {
        Assert.Throws<KeyNotFoundException>(() => DesignMetricResolver.ResolveField(DesignDensity.Normal, DesignInteractionMode.Classic, false, _ => throw new KeyNotFoundException("x")));
        Assert.Throws<ArgumentOutOfRangeException>(() => DesignMetricResolver.ResolveField((DesignDensity)99, DesignInteractionMode.Classic, false, Lookup));
    }

    [Test]
    public void The_catalogue_declares_every_role_the_resolver_reads()
    {
        // Resolve against the real catalogue so a renamed or removed role cannot go unnoticed.
        var path = FindCatalogue();
        var text = System.IO.File.ReadAllText(path);
        foreach (var key in Tokens.Keys)
            Assert.That(text, Does.Contain("\"Phiale.Design." + key + "\""), key);
    }

    private static string FindCatalogue()
    {
        var dir = new System.IO.DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !System.IO.File.Exists(System.IO.Path.Combine(dir.FullName, "Tokens", "design.candidate.json"))) dir = dir.Parent;
        return dir == null ? throw new System.IO.FileNotFoundException("Tokens/design.candidate.json") : System.IO.Path.Combine(dir.FullName, "Tokens", "design.candidate.json");
    }
}
