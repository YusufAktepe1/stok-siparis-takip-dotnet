using StokSiparis.Core.Entities;

namespace StokSiparis.Core.Services;

// Entity -> DTO dönüşümleri ("extension method": product.ToDto() şeklinde çağrılır)
public static class DtoMapping
{
    public static ProductDto ToDto(this Product p) => new(
        p.Id, p.Code, p.Name, p.CategoryId, p.Category?.Name ?? string.Empty, p.Brand,
        p.PurchasePrice, p.SalePrice, p.StockQuantity, p.CriticalStockLevel,
        p.IsActive, p.IsCritical, Convert.ToBase64String(p.RowVersion));

    public static DealerDto ToDto(this Dealer d) =>
        new(d.Id, d.Name, d.City, d.Phone, d.TaxNumber, d.IsActive);

    public static OrderDto ToDto(this Order o) => new(
        o.Id, o.DealerId, o.Dealer?.Name ?? string.Empty, o.OrderDate, o.Status, o.Status.ToTurkish(),
        o.ShippedAt, o.Note, o.TotalAmount,
        o.Items
            .OrderBy(i => i.Id)
            .Select(i => new OrderItemDto(
                i.Id, i.ProductId, i.Product?.Code ?? string.Empty, i.Product?.Name ?? string.Empty,
                i.Quantity, i.UnitPrice, i.Quantity * i.UnitPrice, i.Product?.StockQuantity ?? 0))
            .ToList());
}
