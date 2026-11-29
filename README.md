# Phiale.Design

Phiale.Design is a shared library of design tokens, themes, and control styles for WPF, Avalonia, and WinUI 3. It provides a consistent set of colors, typography, and spacing across the three frameworks.

## Install

| Framework | NuGet package | Targets and requirements |
| --- | --- | --- |
| WPF | `Phiale.Design.Wpf` | .NET Framework 4.8 or `net8.0-windows10.0.19041.0` |
| Avalonia | `Phiale.Design.Avalonia` | .NET 8 and Avalonia 11.3.7 |
| WinUI 3 | `Phiale.Design.WinUI` | `net8.0-windows10.0.19041.0` and Windows App SDK 1.8 |

## Use a style

Add the following imports to `ResourceDictionary.MergedDictionaries` in `Application.Resources`. Import the palette before the controls. Apply the button style explicitly.

### WPF

```xml
<ResourceDictionary Source="pack://application:,,,/Phiale.Design.Wpf;component/Themes/Palette.xaml" />
<ResourceDictionary Source="pack://application:,,,/Phiale.Design.Wpf;component/Themes/Controls.xaml" />
```

```xml
<Button Content="Save" Style="{StaticResource Phiale.Design.Style.Button.Primary}" />
```

### Avalonia

Load `FluentTheme` in `Application.Styles`.

```xml
<ResourceInclude Source="avares://Phiale.Design.Avalonia/Themes/Palette.axaml" />
<ResourceInclude Source="avares://Phiale.Design.Avalonia/Themes/Controls.axaml" />
```

```xml
<Button Content="Save" Theme="{StaticResource Phiale.Design.Style.Button.Primary}" />
```

### WinUI 3

Add the Design dictionaries after `XamlControlsResources`.

```xml
<ResourceDictionary Source="ms-appx:///Phiale.Design.WinUI/Themes/Palette.xaml" />
<ResourceDictionary Source="ms-appx:///Phiale.Design.WinUI/Themes/Controls.xaml" />
```

```xml
<Button Content="Save" Style="{StaticResource Phiale.Design.Style.Button.Primary}" />
```

See [LICENSE.md](LICENSE.md) for the license terms.
