using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StokSiparis.Wpf.Services;

namespace StokSiparis.Wpf.ViewModels;

public record MonthlySalesRow(string MonthName, int OrderCount, int TotalQuantity, decimal TotalAmount);

// Raporlar sekmesi: dört rapor + her biri için Excel'e (CSV) aktar düğmesi
public partial class ReportsViewModel : ViewModelBase
{
    private readonly ApiClient _api;
    private readonly IDialogService _dialogs;

    public ReportsViewModel(ApiClient api, IDialogService dialogs)
    {
        _api = api;
        _dialogs = dialogs;
        var current = DateTime.Today.Year;
        Years = [current, current - 1, current - 2];
        Year = current;
    }

    public IReadOnlyList<int> Years { get; }

    [ObservableProperty] public partial int Year { get; set; }
    [ObservableProperty] public partial decimal YearTotal { get; set; }

    public ObservableCollection<CriticalStockDto> CriticalStock { get; } = [];
    public ObservableCollection<MonthlySalesRow> MonthlySales { get; } = [];
    public ObservableCollection<TopProductDto> TopProducts { get; } = [];
    public ObservableCollection<DealerRevenueDto> DealerRevenue { get; } = [];

    // Yıl değişince raporları yenile (kurucu metottaki ilk atamada değil, ilk yüklemeden sonra)
    private bool _loaded;
    partial void OnYearChanged(int value)
    {
        if (_loaded)
            _ = LoadAsync();
    }

    public override Task LoadAsync() => RunAsync(async () =>
    {
        _loaded = true;
        // Dört isteği aynı anda başlatıp hepsini bekliyoruz (sırayla beklemekten daha hızlı)
        var critical = _api.GetCriticalStockAsync();
        var monthly = _api.GetMonthlySalesAsync(Year);
        var top = _api.GetTopProductsAsync(Year);
        var dealers = _api.GetDealerRevenueAsync(Year);
        await Task.WhenAll(critical, monthly, top, dealers);

        var tr = CultureInfo.GetCultureInfo("tr-TR");
        ProductsViewModel.Fill(CriticalStock, critical.Result);
        ProductsViewModel.Fill(MonthlySales, monthly.Result.Select(m =>
            new MonthlySalesRow(tr.DateTimeFormat.GetMonthName(m.Month), m.OrderCount, m.TotalQuantity, m.TotalAmount)));
        ProductsViewModel.Fill(TopProducts, top.Result);
        ProductsViewModel.Fill(DealerRevenue, dealers.Result);
        YearTotal = monthly.Result.Sum(m => m.TotalAmount);
    });

    // Parametre: hangi rapor ("critical-stock", "monthly-sales", "top-products", "dealer-revenue")
    [RelayCommand]
    private Task Export(string report)
    {
        var (path, fileName) = report switch
        {
            "critical-stock" => ("critical-stock", "kritik-stok.csv"),
            "monthly-sales" => ($"monthly-sales?year={Year}", $"aylik-satis-{Year}.csv"),
            "top-products" => ($"top-products?year={Year}", $"en-cok-satanlar-{Year}.csv"),
            "dealer-revenue" => ($"dealer-revenue?year={Year}", $"bayi-cirosu-{Year}.csv"),
            _ => throw new ArgumentException($"Bilinmeyen rapor: {report}")
        };

        var target = _dialogs.SaveFile(fileName, "CSV dosyası (*.csv)|*.csv");
        if (target is null)
            return Task.CompletedTask;

        return RunAsync(async () =>
        {
            var bytes = await _api.DownloadReportCsvAsync(path);
            await File.WriteAllBytesAsync(target, bytes);
        }, $"Rapor kaydedildi: {target}");
    }
}
