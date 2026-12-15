namespace StokSiparis.Core.Entities;

// OrderItems tablosu (sipariş satırı)
public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }      // satış anındaki fiyat

    // Veritabanının hesapladığı sütun: biz yazmayız, sadece okuruz ("private set")
    public decimal LineTotal { get; private set; }
}
