using Microsoft.AspNetCore.Mvc;
using StokSiparis.Contracts;
using StokSiparis.Core.Csv;
using StokSiparis.Core.Services;

namespace StokSiparis.Api.Controllers;

// Her raporun iki hâli var: JSON (ekranda göstermek için) ve /csv (Excel'e aktarmak için)
[ApiController]
[Route("api/[controller]")]
public class ReportsController(ReportService reports) : ControllerBase
{
    private const string CsvContentType = "text/csv; charset=utf-8";

    // ---------- Kritik stok (SQL VIEW) ----------
    [HttpGet("critical-stock")]
    public Task<List<CriticalStockDto>> CriticalStock(CancellationToken ct) => reports.GetCriticalStockAsync(ct);

    [HttpGet("critical-stock/csv")]
    public async Task<FileContentResult> CriticalStockCsv(CancellationToken ct)
    {
        var rows = await reports.GetCriticalStockAsync(ct);
        var bytes = CsvExport.ToCsvBytes(rows,
            new CsvColumn<CriticalStockDto>("Kod", r => r.Code),
            new CsvColumn<CriticalStockDto>("Ürün", r => r.Name),
            new CsvColumn<CriticalStockDto>("Kategori", r => r.CategoryName),
            new CsvColumn<CriticalStockDto>("Marka", r => r.Brand),
            new CsvColumn<CriticalStockDto>("Stok", r => r.StockQuantity),
            new CsvColumn<CriticalStockDto>("Kritik Seviye", r => r.CriticalStockLevel),
            new CsvColumn<CriticalStockDto>("Eksik", r => r.MissingQuantity));
        return File(bytes, CsvContentType, "kritik-stok.csv");
    }

    // ---------- Aylık satış (STORED PROCEDURE) ----------
    [HttpGet("monthly-sales")]
    public Task<List<MonthlySalesDto>> MonthlySales(int year, CancellationToken ct) =>
        reports.GetMonthlySalesAsync(year, ct);

    [HttpGet("monthly-sales/csv")]
    public async Task<FileContentResult> MonthlySalesCsv(int year, CancellationToken ct)
    {
        var rows = await reports.GetMonthlySalesAsync(year, ct);
        var bytes = CsvExport.ToCsvBytes(rows,
            new CsvColumn<MonthlySalesDto>("Yıl", _ => year),
            new CsvColumn<MonthlySalesDto>("Ay", r => CsvExport.Culture.DateTimeFormat.GetMonthName(r.Month)),
            new CsvColumn<MonthlySalesDto>("Sipariş Sayısı", r => r.OrderCount),
            new CsvColumn<MonthlySalesDto>("Satılan Adet", r => r.TotalQuantity),
            new CsvColumn<MonthlySalesDto>("Tutar (TL)", r => r.TotalAmount));
        return File(bytes, CsvContentType, $"aylik-satis-{year}.csv");
    }

    // ---------- En çok satan 10 ürün (LINQ) ----------
    [HttpGet("top-products")]
    public Task<List<TopProductDto>> TopProducts(int? year, int take = 10, CancellationToken ct = default) =>
        reports.GetTopProductsAsync(year, Math.Clamp(take, 1, 100), ct);

    [HttpGet("top-products/csv")]
    public async Task<FileContentResult> TopProductsCsv(int? year, int take = 10, CancellationToken ct = default)
    {
        var rows = await reports.GetTopProductsAsync(year, Math.Clamp(take, 1, 100), ct);
        var rank = 0;
        var bytes = CsvExport.ToCsvBytes(rows,
            new CsvColumn<TopProductDto>("Sıra", _ => ++rank),
            new CsvColumn<TopProductDto>("Kod", r => r.Code),
            new CsvColumn<TopProductDto>("Ürün", r => r.Name),
            new CsvColumn<TopProductDto>("Satılan Adet", r => r.TotalQuantity),
            new CsvColumn<TopProductDto>("Tutar (TL)", r => r.TotalAmount));
        return File(bytes, CsvContentType, "en-cok-satanlar.csv");
    }

    // ---------- Bayi bazında ciro (LINQ + VIEW) ----------
    [HttpGet("dealer-revenue")]
    public Task<List<DealerRevenueDto>> DealerRevenue(int? year, CancellationToken ct) =>
        reports.GetDealerRevenueAsync(year, ct);

    [HttpGet("dealer-revenue/csv")]
    public async Task<FileContentResult> DealerRevenueCsv(int? year, CancellationToken ct)
    {
        var rows = await reports.GetDealerRevenueAsync(year, ct);
        var bytes = CsvExport.ToCsvBytes(rows,
            new CsvColumn<DealerRevenueDto>("Bayi", r => r.DealerName),
            new CsvColumn<DealerRevenueDto>("Şehir", r => r.City),
            new CsvColumn<DealerRevenueDto>("Sipariş Sayısı", r => r.OrderCount),
            new CsvColumn<DealerRevenueDto>("Ciro (TL)", r => r.TotalAmount));
        return File(bytes, CsvContentType, "bayi-cirosu.csv");
    }
}
