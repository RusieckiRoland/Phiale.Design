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

## Compact icon button

Use `Phiale.Design.Style.Button.CompactIcon` for compact buttons whose content is an icon. The WPF style and Avalonia theme use a 34 × 30 DIP surface with centered content. They inherit the keyboard-focus and interaction states of the secondary button. Provide an accessible name and tooltip at the call site.

Use `Phiale.Design.Style.Button.InlineAction` for compact secondary actions in a toolbar or dialog header. Its surface and outline are transparent at rest and when disabled. Hover, press and keyboard focus use the existing Design interaction states.

The platform dictionaries live in Themes/CompactIconButton.xaml and Themes/CompactIconButton.axaml. Phiale.Design.ActionStyles packages the same dictionaries as source assets for applications that use a pinned Phiale.Design runtime.

## Text button

Use `Phiale.Design.Style.Button.Text` for text actions that should sit below the main action in the visual hierarchy, such as cancelling a draft. The resting state has a transparent background and border. Hover, pressed, disabled and keyboard-focus states follow the secondary button. The WPF and Avalonia dictionaries are also included in Phiale.Design.ActionStyles.
