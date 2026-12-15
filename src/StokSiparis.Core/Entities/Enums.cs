namespace StokSiparis.Core.Entities;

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
