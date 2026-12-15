using System.ComponentModel.DataAnnotations;

namespace StokSiparis.Contracts;

// Sipariş listesindeki bir satır (vw_OrderSummary view'ından gelir)
public record OrderListItemDto(
    int OrderId,
    DateTime OrderDate,
    DateTime? ShippedAt,
    int DealerId,
    string DealerName,
    string City,
    OrderStatus Status,
    string StatusName,
    int LineCount,
    int TotalQuantity,
    decimal TotalAmount);

public record OrderItemDto(
    int Id,
    int ProductId,
    string ProductCode,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal,
    int StockQuantity);

public record OrderDto(
    int Id,
    int DealerId,
    string DealerName,
    DateTime OrderDate,
    OrderStatus Status,
    string StatusName,
    DateTime? ShippedAt,
    string? Note,
    decimal TotalAmount,
    List<OrderItemDto> Items);

public class CreateOrderItemRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Ürün seçilmelidir.")]
    public int ProductId { get; set; }

    [Range(1, 100_000, ErrorMessage = "Adet 1 ile 100.000 arasında olmalıdır.")]
    public int Quantity { get; set; }
}

// Fiyat istemciden ALINMAZ: sunucu, ürünün güncel satış fiyatını kullanır.
// (İstemciden gelen fiyata güvenmek, fiyatı değiştirilmiş sipariş demektir.)
public class CreateOrderRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Bayi seçilmelidir.")]
    public int DealerId { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    public string? Note { get; set; }

    [MinLength(1, ErrorMessage = "Siparişte en az bir satır olmalıdır.")]
    public List<CreateOrderItemRequest> Items { get; set; } = [];
}

public class ChangeOrderStatusRequest
{
    [EnumDataType(typeof(OrderStatus), ErrorMessage = "Geçersiz sipariş durumu.")]
    public OrderStatus Status { get; set; }
}
