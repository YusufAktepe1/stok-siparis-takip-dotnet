namespace StokSiparis.Core.Entities;

// Veritabanındaki Categories tablosunun C# karşılığı
public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    // Bu kategorideki ürünler (bire-çok ilişkinin "çok" tarafı)
    public List<Product> Products { get; set; } = [];
}
