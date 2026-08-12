using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using PortSentinel.Models;

namespace PortSentinel.Converters;

public class PortStatusBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            PortStatus.New => new SolidColorBrush(Color.FromRgb(0xFB, 0xBF, 0x24)),
            PortStatus.Closed => new SolidColorBrush(Color.FromRgb(0x9C, 0xA3, 0xAF)),
            _ => new SolidColorBrush(Color.FromRgb(0x9C, 0xA3, 0xAF))
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public class PortStatusDisplayConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not PortStatus status)
        {
            return string.Empty;
        }

        return status switch
        {
            PortStatus.Baseline => "Unchanged",
            PortStatus.New => "New",
            PortStatus.Closed => "Closed",
            _ => status.ToString()
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public class NullableIntConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is int i ? i.ToString(culture) : "—";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public class UtcToLocalDateTimeConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is DateTime dt)
        {
            return dt.Kind == DateTimeKind.Utc ? dt.ToLocalTime().ToString("g", culture) : dt.ToString("g", culture);
        }

        return string.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public class BoolToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var flag = value is true;
        if (Invert)
        {
            flag = !flag;
        }

        return flag ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public class StatusPillBackgroundConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            // New: rgba(245, 158, 11, 0.2)
            PortStatus.New => new SolidColorBrush(Color.FromArgb(0x33, 0xF5, 0x9E, 0x0B)),
            // Closed: soft muted
            PortStatus.Closed => new SolidColorBrush(Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF)),
            // Unchanged: rgba(255, 255, 255, 0.05)
            _ => new SolidColorBrush(Color.FromArgb(0x0D, 0xFF, 0xFF, 0xFF))
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public class StatusPillBorderConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            // New: rgba(245, 158, 11, 0.4)
            PortStatus.New => new SolidColorBrush(Color.FromArgb(0x66, 0xF5, 0x9E, 0x0B)),
            PortStatus.Closed => new SolidColorBrush(Color.FromArgb(0x1A, 0xFF, 0xFF, 0xFF)),
            _ => new SolidColorBrush(Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF))
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
