using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Phiale.Design.WinUI;

/// <summary>Projects native calendar selection onto the day background.</summary>
public static class CalendarSelectionFill
{
    public static readonly DependencyProperty BrushProperty = DependencyProperty.RegisterAttached(
        "Brush", typeof(Brush), typeof(CalendarSelectionFill), new PropertyMetadata(null, OnBrushChanged));

    public static readonly DependencyProperty TodayBorderProperty = DependencyProperty.RegisterAttached(
        "TodayBorder", typeof(Brush), typeof(CalendarSelectionFill), new PropertyMetadata(null, OnTodayBorderChanged));

    public static Brush? GetTodayBorder(DependencyObject owner) => (Brush?)owner.GetValue(TodayBorderProperty);

    public static void SetTodayBorder(DependencyObject owner, Brush? brush) => owner.SetValue(TodayBorderProperty, brush);

    public static Brush? GetBrush(DependencyObject owner) => (Brush?)owner.GetValue(BrushProperty);

    public static void SetBrush(DependencyObject owner, Brush? brush) => owner.SetValue(BrushProperty, brush);

    private static void OnBrushChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        if (owner is not CalendarView calendar) return;
        if (args.OldValue is Brush)
        {
            calendar.CalendarViewDayItemChanging -= DayItemChanging;
            calendar.SelectedDatesChanged -= SelectedDatesChanged;
        }

        if (args.NewValue is Brush)
        {
            calendar.CalendarViewDayItemChanging += DayItemChanging;
            calendar.SelectedDatesChanged += SelectedDatesChanged;
        }

        RefreshDays(calendar, calendar);
    }

    private static void OnTodayBorderChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        if (owner is CalendarView calendar) RefreshDays(calendar, calendar);
    }

    private static void DayItemChanging(CalendarView calendar, CalendarViewDayItemChangingEventArgs args) =>
        ApplyDay(calendar, args.Item, args.InRecycleQueue);

    private static void SelectedDatesChanged(CalendarView calendar, CalendarViewSelectedDatesChangedEventArgs args) =>
        RefreshDays(calendar, calendar);

    private static void RefreshDays(CalendarView calendar, DependencyObject parent)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is CalendarViewDayItem day)
                ApplyDay(calendar, day, false);
            else
                RefreshDays(calendar, child);
        }
    }

    private static void ApplyDay(CalendarView calendar, CalendarViewDayItem day, bool recycled)
    {
        day.ClearValue(TodayBorderProperty);
        if (!recycled && GetBrush(calendar) is { } brush)
        {
            foreach (var date in calendar.SelectedDates)
            {
                if (date.Date != day.Date.Date) continue;
                day.Background = brush;
                return;
            }
        }

        day.ClearValue(Control.BackgroundProperty);
        if (!recycled && calendar.IsTodayHighlighted && day.Date.Date == DateTime.Today &&
            GetTodayBorder(calendar) is { } border)
            SetTodayBorder(day, border);
    }
}
