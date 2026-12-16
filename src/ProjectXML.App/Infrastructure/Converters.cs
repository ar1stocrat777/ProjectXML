using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using ProjectXML.Core.Models;

namespace ProjectXML.App.Infrastructure;

/// <summary>Инверсия BooleanToVisibility: true → Collapsed, false → Visible.</summary>
public sealed class InverseBooleanToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is true ? Visibility.Collapsed : Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>Непустая строка → Visible, пустая/null → Collapsed.</summary>
public sealed class StringToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return string.IsNullOrWhiteSpace(value as string) ? Visibility.Collapsed : Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>Цвет «пилюли» статуса пакета: ConverterParameter="bg" или "fg".</summary>
public sealed class PackageStatusToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var status = value is PackageStatus packageStatus ? packageStatus : PackageStatus.Processing;
        var background = string.Equals(parameter as string, "bg", StringComparison.OrdinalIgnoreCase);

        return status switch
        {
            PackageStatus.Processed => BrushCache.Get(background ? "#DCFCE7" : "#166534"),
            PackageStatus.PartiallyProcessed => BrushCache.Get(background ? "#FEF3C7" : "#92400E"),
            PackageStatus.Failed => BrushCache.Get(background ? "#FEE2E2" : "#991B1B"),
            _ => BrushCache.Get(background ? "#DBEAFE" : "#1D4ED8")
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>Цвет «пилюли» результата проверки чека: ConverterParameter="bg" или "fg".</summary>
public sealed class ValidationStatusToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var status = value is ValidationStatus validationStatus ? validationStatus : ValidationStatus.Valid;
        var background = string.Equals(parameter as string, "bg", StringComparison.OrdinalIgnoreCase);

        return status switch
        {
            ValidationStatus.Valid => BrushCache.Get(background ? "#DCFCE7" : "#166534"),
            ValidationStatus.Warning => BrushCache.Get(background ? "#FEF3C7" : "#92400E"),
            _ => BrushCache.Get(background ? "#FEE2E2" : "#991B1B")
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>Кэш замороженных кистей по HEX-цвету.</summary>
public static class BrushCache
{
    private static readonly Dictionary<string, SolidColorBrush> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static SolidColorBrush Get(string hex)
    {
        if (Cache.TryGetValue(hex, out var brush))
        {
            return brush;
        }

        brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        Cache[hex] = brush;
        return brush;
    }
}
