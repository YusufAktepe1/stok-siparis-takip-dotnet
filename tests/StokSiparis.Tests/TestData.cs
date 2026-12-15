namespace StokSiparis.Tests;

// Testlerde tekrar tekrar kullanılan örnek nesneler
internal static class TestData
{
    public static readonly DateTime Now = new(2026, 12, 15, 10, 0, 0);

    public static Dealer Dealer(bool isActive = true) =>
        new() { Id = 1, Name = "Test Bayi", City = "Ankara", TaxNumber = "9990000099", IsActive = isActive };

    public static Product Product(int id, string code, int stock, decimal salePrice = 100m, bool isActive = true) =>
        new()
        {
            Id = id,
            Code = code,
            Name = $"{code} ürünü",
            Brand = "Test",
            PurchasePrice = salePrice * 0.8m,
            SalePrice = salePrice,
            StockQuantity = stock,
            CriticalStockLevel = 2,
            IsActive = isActive
        };

    // Verilen satırlarla "Bekliyor" durumunda bir sipariş
    public static Order Order(params (Product Product, int Quantity)[] lines)
    {
        var order = StokSiparis.Core.Entities.Order.Create(Dealer(), lines, null, Now);
        order.Id = 100;
        return order;
    }
}
