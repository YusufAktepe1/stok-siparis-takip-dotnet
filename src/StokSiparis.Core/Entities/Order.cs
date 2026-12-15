using StokSiparis.Core.Exceptions;

namespace StokSiparis.Core.Entities;

// Orders tablosu + siparişle ilgili iş kuralları.
// Kurallar veritabanından bağımsız, saf C#: bu sayede birim testle kolayca denenir.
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

    // Hangi durumdan hangisine geçilebilir?
    // Gönderildi ve İptal son durumlardır: oradan başka yere gidilmez.
    private static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedTransitions = new()
    {
        [OrderStatus.Pending] = [OrderStatus.Preparing, OrderStatus.Shipped, OrderStatus.Cancelled],
        [OrderStatus.Preparing] = [OrderStatus.Pending, OrderStatus.Shipped, OrderStatus.Cancelled],
        [OrderStatus.Shipped] = [],
        [OrderStatus.Cancelled] = []
    };

    public bool CanChangeTo(OrderStatus newStatus) =>
        AllowedTransitions[Status].Contains(newStatus);

    // ---------- Yeni sipariş oluşturma ----------
    public static Order Create(Dealer dealer, IReadOnlyList<(Product Product, int Quantity)> lines,
                               string? note, DateTime now)
    {
        if (!dealer.IsActive)
            throw new BusinessRuleException($"'{dealer.Name}' pasif bir bayi, sipariş açılamaz.");
        if (lines.Count == 0)
            throw new BusinessRuleException("Siparişte en az bir satır olmalıdır.");

        var duplicate = lines.GroupBy(l => l.Product.Id).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
            throw new BusinessRuleException($"'{duplicate.First().Product.Code}' ürünü siparişe iki kez eklenmiş.");

        var order = new Order
        {
            DealerId = dealer.Id,
            Dealer = dealer,
            OrderDate = now,
            Status = OrderStatus.Pending,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim()
        };

        foreach (var (product, quantity) in lines)
        {
            if (quantity <= 0)
                throw new BusinessRuleException($"'{product.Code}' için adet sıfırdan büyük olmalıdır.");
            if (!product.IsActive)
                throw new BusinessRuleException($"'{product.Code}' pasif bir ürün, siparişe eklenemez.");

            order.Items.Add(new OrderItem
            {
                ProductId = product.Id,
                Product = product,
                Quantity = quantity,
                UnitPrice = product.SalePrice   // fiyat her zaman sunucudaki güncel fiyattan
            });
        }

        return order;
    }

    // ---------- Durum değiştirme ----------
    // "Gönderildi"ye geçişte stok düşülür ve oluşan stok hareketleri geri döndürülür.
    public IReadOnlyList<StockMovement> ChangeStatus(OrderStatus newStatus, DateTime now)
    {
        if (newStatus == Status)
            throw new BusinessRuleException($"Sipariş zaten '{Status.ToTurkish()}' durumunda.");
        if (!CanChangeTo(newStatus))
            throw new BusinessRuleException(
                $"'{Status.ToTurkish()}' durumundaki sipariş '{newStatus.ToTurkish()}' yapılamaz.");

        if (newStatus == OrderStatus.Shipped)
            return Ship(now);

        Status = newStatus;
        return [];
    }

    private List<StockMovement> Ship(DateTime now)
    {
        if (Items.Count == 0)
            throw new BusinessRuleException("Satırı olmayan sipariş gönderilemez.");
        if (Items.Any(i => i.Product is null))
            throw new InvalidOperationException("Sipariş satırlarının ürünleri yüklenmemiş (Include unutulmuş).");

        // 1) ÖNCE bütün satırları kontrol et. Biri bile yetmiyorsa HİÇBİR stoğa dokunma.
        //    (Yarısını düşüp sonra hata vermek stoğu bozardı.)
        var shortages = Items
            .Where(i => i.Product.StockQuantity < i.Quantity)
            .Select(i => new StockShortage(i.Product.Code, i.Product.Name, i.Quantity, i.Product.StockQuantity))
            .ToList();

        if (shortages.Count > 0)
            throw new InsufficientStockException(Id, shortages);

        // 2) Hepsi yeterli: stoktan düş ve her satır için çıkış hareketi oluştur
        var movements = new List<StockMovement>();
        foreach (var item in Items)
        {
            item.Product.StockQuantity -= item.Quantity;
            movements.Add(new StockMovement
            {
                ProductId = item.ProductId,
                Product = item.Product,
                MovementType = StockMovementType.Out,
                Quantity = item.Quantity,
                OrderId = Id,
                Order = this,
                Description = $"Sipariş #{Id} gönderildi",
                CreatedAt = now
            });
        }

        Status = OrderStatus.Shipped;
        ShippedAt = now;
        return movements;
    }
}
