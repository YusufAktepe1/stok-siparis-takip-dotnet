namespace StokSiparis.Core.Exceptions;

// Kendi hata türlerimiz. API bunları yakalayıp uygun HTTP koduna çevirir:
//   NotFoundException      -> 404 Not Found
//   BusinessRuleException  -> 400 Bad Request (iş kuralı ihlali)
//   ConflictException      -> 409 Conflict (çakışma: aynı kod, başkası değiştirdi vb.)

public class NotFoundException(string message) : Exception(message);

public class BusinessRuleException(string message) : Exception(message);

public class ConflictException(string message) : Exception(message);

// Stok yetersizliği: hangi ürünlerde ne kadar eksik olduğunu da taşır
public record StockShortage(string ProductCode, string ProductName, int Requested, int InStock);

public class InsufficientStockException(int orderId, IReadOnlyList<StockShortage> shortages)
    : BusinessRuleException(BuildMessage(orderId, shortages))
{
    public IReadOnlyList<StockShortage> Shortages { get; } = shortages;

    private static string BuildMessage(int orderId, IReadOnlyList<StockShortage> shortages) =>
        $"Sipariş #{orderId} gönderilemez, stok yetersiz: " +
        string.Join(", ", shortages.Select(s => $"{s.ProductCode} (istenen {s.Requested}, stokta {s.InStock})"));
}
