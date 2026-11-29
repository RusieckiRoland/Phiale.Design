using System;
using System.IO;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;

namespace Phiale.Design.WinUI;

/// <summary>Prepares the shared calendar chrome after the native editor receives focus.</summary>
public static class CalendarPopup
{
    public static readonly DependencyProperty PrepareOnFocusProperty = DependencyProperty.RegisterAttached(
        "PrepareOnFocus", typeof(bool), typeof(CalendarPopup), new PropertyMetadata(false, PrepareOnFocusChanged));

    public static bool GetPrepareOnFocus(DependencyObject owner) => (bool)owner.GetValue(PrepareOnFocusProperty);
    public static void SetPrepareOnFocus(DependencyObject owner, bool value) => owner.SetValue(PrepareOnFocusProperty, value);

    private static readonly Lazy<string> StyleMarkup = new(() =>
    {
        using var stream = typeof(CalendarPopup).Assembly.GetManifestResourceStream("Phiale.Design.WinUI.Themes.CalendarPopup.xaml")
            ?? throw new InvalidOperationException("The Design calendar popup style is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    });

    private static void PrepareOnFocusChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        if (owner is not FrameworkElement picker) return;
        picker.GotFocus -= PickerFocused;
        if ((bool)args.NewValue) picker.GotFocus += PickerFocused;
    }

    private static void PickerFocused(object sender, RoutedEventArgs args)
    {
        if (sender is not FrameworkElement picker || picker is CalendarDatePicker { IsCalendarOpen: true }) return;
        if (picker is Control control) control.ApplyTemplate();
        if (FindCalendarFlyout(picker) is { } flyout)
        {
            ApplyStyle(flyout);
            picker.GotFocus -= PickerFocused;
        }
    }

    private static void ApplyStyle(Flyout flyout)
    {
        flyout.FlyoutPresenterStyle = (Style)XamlReader.Load(StyleMarkup.Value);
        flyout.Opened += CalendarPopupShadow.Attach;
    }

    private static Flyout? FindCalendarFlyout(DependencyObject owner)
    {
        if (owner is FrameworkElement element && FlyoutBase.GetAttachedFlyout(element) is Flyout { Content: CalendarView } flyout)
            return flyout;
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(owner); index++)
        {
            if (FindCalendarFlyout(VisualTreeHelper.GetChild(owner, index)) is { } childFlyout)
                return childFlyout;
        }
        return null;
    }
}
