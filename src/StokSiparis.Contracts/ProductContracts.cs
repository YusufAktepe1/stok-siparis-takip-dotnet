using System.ComponentModel.DataAnnotations;

namespace StokSiparis.Contracts;

// DTO (Data Transfer Object): API'nin dışarıya verdiği/aldığı veri şekli.
// Entity'yi doğrudan dışarı vermiyoruz: hangi alanların gideceğine biz karar veriyoruz.

public record CategoryDto(int Id, string Name);

public record ProductDto(
    int Id,
    string Code,
    string Name,
    int CategoryId,
    string CategoryName,
    string Brand,
    decimal PurchasePrice,
    decimal SalePrice,
    int StockQuantity,
    int CriticalStockLevel,
    bool IsActive,
    bool IsCritical,
    string RowVersion);   // Base64; güncellemede geri gönderilir (eşzamanlılık kontrolü)

// Ürün ekleme / güncelleme isteği. Doğrulama kuralları attribute'larla yazılır;
// [ApiController] bu kurallara uymayan isteği otomatik 400 ile geri çevirir.
public class ProductSaveRequest : IValidatableObject
{
    [Required(ErrorMessage = "Ürün kodu zorunludur.")]
    [StringLength(30, ErrorMessage = "Ürün kodu en fazla 30 karakter olabilir.")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ürün adı zorunludur.")]
    [StringLength(200, ErrorMessage = "Ürün adı en fazla 200 karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Kategori seçilmelidir.")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Marka zorunludur.")]
    [StringLength(100, ErrorMessage = "Marka en fazla 100 karakter olabilir.")]
    public string Brand { get; set; } = string.Empty;

    [Range(0, 10_000_000, ErrorMessage = "Alış fiyatı 0 ile 10.000.000 arasında olmalıdır.")]
    public decimal PurchasePrice { get; set; }

    [Range(0, 10_000_000, ErrorMessage = "Satış fiyatı 0 ile 10.000.000 arasında olmalıdır.")]
    public decimal SalePrice { get; set; }

    [Range(0, 1_000_000, ErrorMessage = "Kritik stok seviyesi 0 veya daha büyük olmalıdır.")]
    public int CriticalStockLevel { get; set; } = 5;

    public bool IsActive { get; set; } = true;

    // Güncellemede zorunlu: kaydı okuduğumuz andaki sürüm
    public string? RowVersion { get; set; }

    // Birden çok alanı birlikte kontrol eden özel kural
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SalePrice < PurchasePrice)
            yield return new ValidationResult(
                "Satış fiyatı alış fiyatından düşük olamaz.",
                [nameof(SalePrice)]);
    }
}

public class StockEntryRequest
{
    [Range(1, 1_000_000, ErrorMessage = "Giriş miktarı en az 1 olmalıdır.")]
    public int Quantity { get; set; }

    [StringLength(250, ErrorMessage = "Açıklama en fazla 250 karakter olabilir.")]
    public string? Description { get; set; }
}

public record StockMovementDto(
    int Id,
    DateTime CreatedAt,
    StockMovementType MovementType,
    int Quantity,
    int? OrderId,
    string? Description);
