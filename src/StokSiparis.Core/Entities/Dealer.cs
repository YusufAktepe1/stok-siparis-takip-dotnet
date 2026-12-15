namespace StokSiparis.Core.Entities;

// Dealers tablosu (bayiler = müşterilerimiz)
public class Dealer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string? Phone { get; set; }          // "?" -> boş olabilir (NULL)
    public string TaxNumber { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public List<Order> Orders { get; set; } = [];
}
