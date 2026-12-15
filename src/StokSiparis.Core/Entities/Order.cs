namespace StokSiparis.Core.Entities;

// Orders tablosu
public class Order
{
    public int Id { get; set; }

    public int DealerId { get; set; }
    public Dealer Dealer { get; set; } = null!;

    public DateTime OrderDate { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;   // veritabanında StatusId
    public DateTime? ShippedAt { get; set; }                         // gönderilmediyse boş
    public string? Note { get; set; }
    public byte[] RowVersion { get; set; } = [];

    // Siparişin satırları
    public List<OrderItem> Items { get; set; } = [];

    // Toplam tutar: satırların toplamı (C# tarafında hesaplanır)
    public decimal TotalAmount => Items.Sum(i => i.Quantity * i.UnitPrice);
}
