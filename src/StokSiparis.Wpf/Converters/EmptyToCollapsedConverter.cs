using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace StokSiparis.Wpf.Converters;

// Metin boşsa (veya nesne null ise) öğeyi gizler, doluysa gösterir
public class EmptyToCollapsedConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is null || (value is string s && string.IsNullOrWhiteSpace(s))
            ? Visibility.Collapsed
            : Visibility.Visible;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
