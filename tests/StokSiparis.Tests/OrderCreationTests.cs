namespace StokSiparis.Tests;

public class OrderCreationTests
{
    [Fact]
    public void Create_UsesCurrentSalePrice_AndStartsAsPending()
    {
        var product = TestData.Product(1, "SSD", stock: 10, salePrice: 1249.90m);

        var order = Order.Create(TestData.Dealer(), [(product, 3)], "  acil  ", TestData.Now);

        var item = Assert.Single(order.Items);
        Assert.Equal(1249.90m, item.UnitPrice);
        Assert.Equal(3749.70m, order.TotalAmount);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal("acil", order.Note);               // baştaki/sondaki boşluklar silinir
        Assert.Equal(10, product.StockQuantity);        // sipariş açmak stoğu düşürmez
    }

    [Fact]
    public void Create_WithoutLines_Throws()
    {
        Assert.Throws<BusinessRuleException>(
            () => Order.Create(TestData.Dealer(), [], null, TestData.Now));
    }

    [Fact]
    public void Create_ForInactiveDealer_Throws()
    {
        var product = TestData.Product(1, "SSD", stock: 10);

        Assert.Throws<BusinessRuleException>(
            () => Order.Create(TestData.Dealer(isActive: false), [(product, 1)], null, TestData.Now));
    }

    [Fact]
    public void Create_WithInactiveProduct_Throws()
    {
        var product = TestData.Product(1, "SSD", stock: 10, isActive: false);

        Assert.Throws<BusinessRuleException>(
            () => Order.Create(TestData.Dealer(), [(product, 1)], null, TestData.Now));
    }

    [Fact]
    public void Create_WithSameProductTwice_Throws()
    {
        var product = TestData.Product(1, "SSD", stock: 10);

        Assert.Throws<BusinessRuleException>(
            () => Order.Create(TestData.Dealer(), [(product, 1), (product, 2)], null, TestData.Now));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Create_WithZeroOrNegativeQuantity_Throws(int quantity)
    {
        var product = TestData.Product(1, "SSD", stock: 10);

        Assert.Throws<BusinessRuleException>(
            () => Order.Create(TestData.Dealer(), [(product, quantity)], null, TestData.Now));
    }

    [Fact]
    public void AddStock_IncreasesStock_AndCreatesInMovement()
    {
        var product = TestData.Product(1, "SSD", stock: 2);

        var movement = product.AddStock(8, null, TestData.Now);

        Assert.Equal(10, product.StockQuantity);
        Assert.Equal(StockMovementType.In, movement.MovementType);
        Assert.Equal(8, movement.Quantity);
        Assert.Equal("Stok girişi", movement.Description);
    }

    [Fact]
    public void AddStock_WithZero_Throws()
    {
        var product = TestData.Product(1, "SSD", stock: 2);

        Assert.Throws<BusinessRuleException>(() => product.AddStock(0, null, TestData.Now));
        Assert.Equal(2, product.StockQuantity);
    }
}
