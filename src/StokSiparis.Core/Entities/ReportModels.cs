namespace StokSiparis.Core.Entities;

// View ve stored procedure sonuçları için sınıflar.
// Bunların birincil anahtarı yok; EF bunları sadece OKUR, kaydetmez.

// vw_CriticalStock view'ının bir satırı
public class CriticalStockItem
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public int StockQuantity { get; set; }
    public int CriticalStockLevel { get; set; }
    public int MissingQuantity { get; set; }
}

// vw_OrderSummary view'ının bir satırı
public class OrderSummary
{
    public int OrderId { get; set; }
    public DateTime OrderDate { get; set; }
    public DateTime? ShippedAt { get; set; }
    public int DealerId { get; set; }
    public string DealerName { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public OrderStatus StatusId { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public int LineCount { get; set; }
    public int TotalQuantity { get; set; }
    public decimal TotalAmount { get; set; }
}

// sp_MonthlySalesReport sonucunun bir satırı
public class MonthlySales
{
    public int Month { get; set; }
    public int OrderCount { get; set; }
    public int TotalQuantity { get; set; }
    public decimal TotalAmount { get; set; }
}
