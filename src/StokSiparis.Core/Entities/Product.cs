using StokSiparis.Core.Exceptions;

namespace StokSiparis.Core.Entities;

// Products tablosu
public class Product
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    // Foreign key: hangi kategoriye ait
    public int CategoryId { get; set; }
    // Navigation property: Category nesnesinin kendisi (EF doldurur).
    // "null!" -> "EF bunu dolduracak, derleyici null uyarısı verme" demek.
    public Category Category { get; set; } = null!;

    public string Brand { get; set; } = string.Empty;
    public decimal PurchasePrice { get; set; }
    public decimal SalePrice { get; set; }
    public int StockQuantity { get; set; }
    public int CriticalStockLevel { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    // Eşzamanlılık damgası: SQL Server her güncellemede değiştirir.
    // Başka biri bu satırı biz okuduktan sonra değiştirdiyse kaydederken hata alırız.
    public byte[] RowVersion { get; set; } = [];

    // Hesaplanan özellik: veritabanında sütunu yok, C# tarafında hesaplanır
    public bool IsCritical => StockQuantity <= CriticalStockLevel;

    // Stok girişi: stok yalnızca hareket kaydıyla birlikte değişir (iz bırakmadan değişmez)
    public StockMovement AddStock(int quantity, string? description, DateTime now)
    {
        if (quantity <= 0)
            throw new BusinessRuleException("Giriş miktarı sıfırdan büyük olmalıdır.");

        StockQuantity += quantity;
        return new StockMovement
        {
            ProductId = Id,
            Product = this,
            MovementType = StockMovementType.In,
            Quantity = quantity,
            Description = string.IsNullOrWhiteSpace(description) ? "Stok girişi" : description.Trim(),
            CreatedAt = now
        };
    }
}
