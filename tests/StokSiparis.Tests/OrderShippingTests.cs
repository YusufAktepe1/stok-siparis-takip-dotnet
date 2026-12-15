namespace StokSiparis.Tests;

// Projenin en önemli iş kuralı: sipariş "Gönderildi" olunca stok düşer,
// stok yetmiyorsa gönderim engellenir.
// Test yapısı: Arrange (hazırla) - Act (çalıştır) - Assert (doğrula)
public class OrderShippingTests
{
    [Fact]
    public void Ship_WhenStockIsEnough_DecreasesStockAndCreatesMovements()
    {
        // Arrange
        var ssd = TestData.Product(1, "SSD", stock: 10);
        var ram = TestData.Product(2, "RAM", stock: 5);
        var order = TestData.Order((ssd, 3), (ram, 5));

        // Act
        var movements = order.ChangeStatus(OrderStatus.Shipped, TestData.Now);

        // Assert
        Assert.Equal(7, ssd.StockQuantity);
        Assert.Equal(0, ram.StockQuantity);                    // tam stok kadar gönderilebilir
        Assert.Equal(OrderStatus.Shipped, order.Status);
        Assert.Equal(TestData.Now, order.ShippedAt);
        Assert.Equal(2, movements.Count);
        Assert.All(movements, m => Assert.Equal(StockMovementType.Out, m.MovementType));
        Assert.All(movements, m => Assert.Equal(order.Id, m.OrderId));
    }

    [Fact]
    public void Ship_WhenStockIsNotEnough_ThrowsAndChangesNothing()
    {
        var ssd = TestData.Product(1, "SSD", stock: 10);
        var gpu = TestData.Product(2, "GPU", stock: 3);
        var order = TestData.Order((ssd, 2), (gpu, 5));        // GPU: 5 isteniyor, 3 var

        var ex = Assert.Throws<InsufficientStockException>(
            () => order.ChangeStatus(OrderStatus.Shipped, TestData.Now));

        // Hata mesajı eksik ürünü söylüyor
        var shortage = Assert.Single(ex.Shortages);
        Assert.Equal("GPU", shortage.ProductCode);
        Assert.Equal(5, shortage.Requested);
        Assert.Equal(3, shortage.InStock);

        // Hiçbir stok değişmedi: SSD yeterliydi ama o da düşülmedi (ya hep ya hiç)
        Assert.Equal(10, ssd.StockQuantity);
        Assert.Equal(3, gpu.StockQuantity);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Null(order.ShippedAt);
    }

    [Fact]
    public void Ship_ReportsAllMissingProducts_NotOnlyTheFirst()
    {
        var a = TestData.Product(1, "A", stock: 1);
        var b = TestData.Product(2, "B", stock: 0);
        var order = TestData.Order((a, 2), (b, 1));

        var ex = Assert.Throws<InsufficientStockException>(
            () => order.ChangeStatus(OrderStatus.Shipped, TestData.Now));

        Assert.Equal(2, ex.Shortages.Count);
    }

    [Theory]
    [InlineData(OrderStatus.Shipped)]
    [InlineData(OrderStatus.Cancelled)]
    public void FinalStatuses_CannotBeChanged(OrderStatus finalStatus)
    {
        var product = TestData.Product(1, "SSD", stock: 10);
        var order = TestData.Order((product, 1));
        order.ChangeStatus(finalStatus, TestData.Now);

        Assert.Throws<BusinessRuleException>(
            () => order.ChangeStatus(OrderStatus.Pending, TestData.Now));
    }

    [Fact]
    public void ShippedOrder_CannotBeShippedTwice_StockIsDecreasedOnce()
    {
        var product = TestData.Product(1, "SSD", stock: 10);
        var order = TestData.Order((product, 4));
        order.ChangeStatus(OrderStatus.Shipped, TestData.Now);

        Assert.Throws<BusinessRuleException>(
            () => order.ChangeStatus(OrderStatus.Shipped, TestData.Now));
        Assert.Equal(6, product.StockQuantity);
    }

    [Fact]
    public void Cancel_DoesNotTouchStock()
    {
        var product = TestData.Product(1, "SSD", stock: 10);
        var order = TestData.Order((product, 4));

        var movements = order.ChangeStatus(OrderStatus.Cancelled, TestData.Now);

        Assert.Empty(movements);
        Assert.Equal(10, product.StockQuantity);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }

    [Fact]
    public void Preparing_ThenShipped_Works()
    {
        var product = TestData.Product(1, "SSD", stock: 10);
        var order = TestData.Order((product, 4));

        order.ChangeStatus(OrderStatus.Preparing, TestData.Now);
        order.ChangeStatus(OrderStatus.Shipped, TestData.Now);

        Assert.Equal(OrderStatus.Shipped, order.Status);
        Assert.Equal(6, product.StockQuantity);
    }
}
