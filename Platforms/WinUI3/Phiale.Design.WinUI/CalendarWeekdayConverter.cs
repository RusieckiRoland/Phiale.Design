using System;
using System.Globalization;
using Microsoft.UI.Xaml.Data;

namespace Phiale.Design.WinUI;

/// <summary>Uses the same localized short day names as the WPF grid calendar.</summary>
public sealed class CalendarWeekdayConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        var culture = CultureInfo.CurrentCulture;
        if (value is string name && name.Length > 0)
        {
            try { culture = CultureInfo.GetCultureInfo(name); }
            catch (CultureNotFoundException) { }
        }

        var format = culture.DateTimeFormat;
        var offset = int.Parse((string)parameter, CultureInfo.InvariantCulture);
        return format.GetShortestDayName((DayOfWeek)(((int)format.FirstDayOfWeek + offset) % 7));
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}
