using Microsoft.EntityFrameworkCore;
using StokSiparis.Core.Data;

namespace StokSiparis.Core.Services;

// Raporlar: bilerek üç farklı yöntem kullanıyoruz (mülakatta karşılaştırmak için):
//   - Kritik stok      -> SQL VIEW
//   - Aylık satış      -> STORED PROCEDURE
//   - En çok satanlar,
//     bayi cirosu      -> LINQ (EF Core SQL'i kendisi üretir)
public class ReportService(AppDbContext db)
{
    public async Task<List<CriticalStockDto>> GetCriticalStockAsync(CancellationToken ct = default) =>
        await db.CriticalStockItems.AsNoTracking()
            .OrderByDescending(x => x.MissingQuantity).ThenBy(x => x.Code)
            .Select(x => new CriticalStockDto(x.Id, x.Code, x.Name, x.CategoryName, x.Brand,
                                              x.StockQuantity, x.CriticalStockLevel, x.MissingQuantity))
            .ToListAsync(ct);

    public async Task<List<MonthlySalesDto>> GetMonthlySalesAsync(int year, CancellationToken ct = default)
    {
        var rows = await db.GetMonthlySalesAsync(year, ct);
        return rows.Select(r => new MonthlySalesDto(r.Month, r.OrderCount, r.TotalQuantity, r.TotalAmount)).ToList();
    }

    // En çok satan ürünler (gönderilmiş siparişlere göre, adet sırasıyla)
    public async Task<List<TopProductDto>> GetTopProductsAsync(int? year, int take = 10, CancellationToken ct = default)
    {
        var items = db.OrderItems.AsNoTracking().Where(i => i.Order.Status == OrderStatus.Shipped);

        if (year is not null)
        {
            var (start, end) = YearRange(year.Value);
            items = items.Where(i => i.Order.ShippedAt >= start && i.Order.ShippedAt < end);
        }

        // SQL karşılığı: SELECT ... GROUP BY ProductId ... ORDER BY SUM(Quantity) DESC OFFSET 0 ROWS FETCH NEXT 10
        return await items
            .GroupBy(i => new { i.ProductId, i.Product.Code, i.Product.Name })
            .OrderByDescending(g => g.Sum(i => i.Quantity))
            .ThenByDescending(g => g.Sum(i => i.LineTotal))
            .Take(take)
            .Select(g => new TopProductDto(g.Key.ProductId, g.Key.Code, g.Key.Name,
                                           g.Sum(i => i.Quantity), g.Sum(i => i.LineTotal)))
            .ToListAsync(ct);
    }

    // Bayi bazında ciro (sipariş özet view'ı üzerinden LINQ gruplama)
    public async Task<List<DealerRevenueDto>> GetDealerRevenueAsync(int? year, CancellationToken ct = default)
    {
        var orders = db.OrderSummaries.AsNoTracking().Where(o => o.StatusId == OrderStatus.Shipped);

        if (year is not null)
        {
            var (start, end) = YearRange(year.Value);
            orders = orders.Where(o => o.ShippedAt >= start && o.ShippedAt < end);
        }

        return await orders
            .GroupBy(o => new { o.DealerId, o.DealerName, o.City })
            .OrderByDescending(g => g.Sum(o => o.TotalAmount))
            .Select(g => new DealerRevenueDto(g.Key.DealerId, g.Key.DealerName, g.Key.City,
                                              g.Count(), g.Sum(o => o.TotalAmount)))
            .ToListAsync(ct);
    }

    private static (DateTime Start, DateTime End) YearRange(int year) =>
        (new DateTime(year, 1, 1), new DateTime(year + 1, 1, 1));
}
