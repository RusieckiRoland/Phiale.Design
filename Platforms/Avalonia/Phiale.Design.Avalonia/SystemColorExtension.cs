using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Data;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;

namespace Phiale.Design.Avalonia;

/// <summary>Resolves a declared system color role on Windows and its token fallback elsewhere.</summary>
public sealed class SystemColorExtension : MarkupExtension
{
    public string Role { get; set; } = "Window";
    public string Fallback { get; set; } = "#000000";

    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(SystemColorSource))]
    public override object ProvideValue(IServiceProvider serviceProvider) =>
        new Binding(nameof(SystemColorSource.Value))
        {
            Source = SystemColorSource.Get(Role, Color.Parse(Fallback)),
            Mode = BindingMode.OneWay
        };
}

internal sealed class SystemColorSource : INotifyPropertyChanged
{
    private static readonly Dictionary<(string, Color), SystemColorSource> Sources = new();
    private readonly int _index;
    private readonly Color _fallback;
    private SystemColorSource(string role, Color fallback)
    {
        _index = role switch
        {
            "Window" => 5, "WindowText" => 8, "Highlight" => 13, "HighlightText" => 14,
            "Control" => 15, "ControlDark" => 16, "GrayText" => 17, "ControlText" => 18,
            "ControlDarkDark" => 21, "ControlLight" => 22, "HotTrack" => 26,
            _ => throw new ArgumentException("Unknown system color role: " + role, nameof(role))
        };
        _fallback = fallback;
        if (OperatingSystem.IsWindows() && Application.Current?.PlatformSettings is { } settings)
            settings.ColorValuesChanged += (_, _) => Dispatcher.UIThread.Post(() =>
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value))));
    }
    public static SystemColorSource Get(string role, Color fallback)
    {
        lock (Sources)
        {
            var key = (role, fallback);
            if (!Sources.TryGetValue(key, out var source)) Sources.Add(key, source = new SystemColorSource(role, fallback));
            return source;
        }
    }
    public Color Value
    {
        get
        {
            if (!OperatingSystem.IsWindows()) return _fallback;
            var native = GetSysColor(_index);
            return Color.FromRgb((byte)native, (byte)(native >> 8), (byte)(native >> 16));
        }
    }
    public event PropertyChangedEventHandler? PropertyChanged;
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern uint GetSysColor(int index);
}
