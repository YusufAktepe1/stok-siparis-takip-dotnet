namespace StokSiparis.Contracts;

// Sipariş durumu. Sayılar veritabanındaki OrderStatuses tablosuyla aynı olmalı.
// ": byte" -> veritabanındaki TINYINT sütununa denk gelir.
public enum OrderStatus : byte
{
    Pending = 1,     // Bekliyor
    Preparing = 2,   // Hazırlanıyor
    Shipped = 3,     // Gönderildi
    Cancelled = 4    // İptal
}

// Stok hareketi türü (StockMovements.MovementType)
public enum StockMovementType : byte
{
    In = 1,   // Giriş
    Out = 2   // Çıkış
}

// Enum'ların ekranda gösterilecek Türkçe adları
public static class EnumNames
{
    public static string ToTurkish(this OrderStatus status) => status switch
    {
        OrderStatus.Pending => "Bekliyor",
        OrderStatus.Preparing => "Hazırlanıyor",
        OrderStatus.Shipped => "Gönderildi",
        OrderStatus.Cancelled => "İptal",
        _ => status.ToString()
    };

    public static string ToTurkish(this StockMovementType type) => type switch
    {
        StockMovementType.In => "Giriş",
        StockMovementType.Out => "Çıkış",
        _ => type.ToString()
    };
}
