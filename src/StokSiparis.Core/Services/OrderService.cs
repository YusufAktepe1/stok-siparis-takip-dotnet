using Microsoft.EntityFrameworkCore;
using StokSiparis.Core.Data;
using StokSiparis.Core.Entities;
using StokSiparis.Core.Exceptions;

namespace StokSiparis.Core.Services;

public class OrderService(AppDbContext db, TimeProvider clock)
{
    // Liste: vw_OrderSummary view'ından (toplamları SQL Server hesaplar)
    public async Task<List<OrderListItemDto>> GetAllAsync(OrderStatus? status, int? dealerId, CancellationToken ct = default)
    {
        var query = db.OrderSummaries.AsNoTracking().AsQueryable();

        if (status is not null)
            query = query.Where(o => o.StatusId == status);
        if (dealerId is not null)
            query = query.Where(o => o.DealerId == dealerId);

        return await query
            .OrderByDescending(o => o.OrderId)
            .Select(o => new OrderListItemDto(
                o.OrderId, o.OrderDate, o.ShippedAt, o.DealerId, o.DealerName, o.City,
                o.StatusId, o.StatusName, o.LineCount, o.TotalQuantity, o.TotalAmount))
            .ToListAsync(ct);
    }

    public async Task<OrderDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var order = await LoadOrderAsync(id, tracking: false, ct);
        return order.ToDto();
    }

    public async Task<OrderDto> CreateAsync(CreateOrderRequest request, CancellationToken ct = default)
    {
        var dealer = await db.Dealers.SingleOrDefaultAsync(d => d.Id == request.DealerId, ct)
                     ?? throw new BusinessRuleException($"{request.DealerId} numaralı bayi bulunamadı.");

        // Bütün ürünleri TEK sorguda getir (her satır için ayrı sorgu = N+1 problemi)
        var productIds = request.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await db.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        var lines = new List<(Product, int)>();
        foreach (var item in request.Items)
        {
            if (!products.TryGetValue(item.ProductId, out var product))
                throw new BusinessRuleException($"{item.ProductId} numaralı ürün bulunamadı.");
            lines.Add((product, item.Quantity));
        }

        // İş kuralları Order.Create içinde (test edilmiş halde)
        var order = Order.Create(dealer, lines, request.Note, clock.GetLocalNow().DateTime);
        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);

        return await GetByIdAsync(order.Id, ct);
    }

    public async Task<OrderDto> ChangeStatusAsync(int id, OrderStatus newStatus, CancellationToken ct = default)
    {
        var order = await LoadOrderAsync(id, tracking: true, ct);

        // Stok kontrolü ve düşme Order.ChangeStatus içinde
        var movements = order.ChangeStatus(newStatus, clock.GetLocalNow().DateTime);
        db.StockMovements.AddRange(movements);

        // Sipariş, ürün stokları ve hareketler TEK transaction'da kaydedilir.
        // Aynı anda başka bir gönderim aynı ürünün stoğunu değiştirdiyse
        // RowVersion sayesinde DbUpdateConcurrencyException alınır (-> 409), stok eksiye düşmez.
        await db.SaveChangesAsync(ct);

        return order.ToDto();
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var order = await db.Orders.SingleOrDefaultAsync(o => o.Id == id, ct)
                    ?? throw new NotFoundException($"{id} numaralı sipariş bulunamadı.");

        if (order.Status == OrderStatus.Shipped)
            throw new BusinessRuleException("Gönderilmiş sipariş silinemez.");

        db.Orders.Remove(order);   // satırlar ON DELETE CASCADE ile silinir
        await db.SaveChangesAsync(ct);
    }

    private async Task<Order> LoadOrderAsync(int id, bool tracking, CancellationToken ct)
    {
        var query = db.Orders
            .Include(o => o.Dealer)
            .Include(o => o.Items).ThenInclude(i => i.Product)   // satırlar + ürünleri tek seferde
            .AsSplitQuery();

        if (!tracking)
            query = query.AsNoTracking();

        return await query.SingleOrDefaultAsync(o => o.Id == id, ct)
               ?? throw new NotFoundException($"{id} numaralı sipariş bulunamadı.");
    }
}
