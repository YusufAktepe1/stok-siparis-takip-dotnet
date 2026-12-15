using System.Globalization;
using System.Windows.Data;

namespace StokSiparis.Wpf.Converters;

// XAML'da enum'u Türkçe göstermek için: Shipped -> "Gönderildi", In -> "Giriş"
public class EnumToTurkishConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        OrderStatus status => status.ToTurkish(),
        StockMovementType type => type.ToTurkish(),
        _ => value
    };

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
