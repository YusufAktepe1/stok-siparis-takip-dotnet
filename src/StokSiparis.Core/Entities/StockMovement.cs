namespace StokSiparis.Core.Entities;

// StockMovements tablosu (stok giriş/çıkış kaydı)
public class StockMovement
{
    public int Id { get; set; }

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public StockMovementType MovementType { get; set; }
    public int Quantity { get; set; }

    // Siparişten doğan çıkışta dolu, elle yapılan girişte boş
    public int? OrderId { get; set; }
    public Order? Order { get; set; }

    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
}
