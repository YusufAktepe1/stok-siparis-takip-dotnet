using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StokSiparis.Wpf.Services;

namespace StokSiparis.Wpf.ViewModels;

// ERP İçe Aktarma sekmesi: CSV seç -> yükle -> sonucu ve hatalı satırları göster
public partial class ImportViewModel : ViewModelBase
{
    private readonly ApiClient _api;
    private readonly IDialogService _dialogs;

    public ImportViewModel(ApiClient api, IDialogService dialogs)
    {
        _api = api;
        _dialogs = dialogs;
    }

    public string ExpectedFormat => "Kod;Ad;Kategori;Marka;AlisFiyati;SatisFiyati;KritikStok";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ImportCommand))]
    public partial string? FilePath { get; set; }

    [ObservableProperty] public partial ImportResultDto? Result { get; set; }

    public ObservableCollection<ImportErrorDto> Errors { get; } = [];

    public override Task LoadAsync() => Task.CompletedTask;   // bu sekmede yüklenecek liste yok

    [RelayCommand]
    private void Browse()
    {
        var path = _dialogs.OpenFile("CSV dosyası (*.csv)|*.csv");
        if (path is not null)
            FilePath = path;
    }

    private bool CanImport() => !string.IsNullOrWhiteSpace(FilePath);

    [RelayCommand(CanExecute = nameof(CanImport))]
    private Task Import() => RunAsync(async () =>
    {
        Result = null;
        Errors.Clear();

        var result = await _api.ImportProductsAsync(FilePath!);
        Result = result;
        ProductsViewModel.Fill(Errors, result.Errors);

        InfoMessage = $"{result.TotalRows} satır okundu: {result.Added} ürün eklendi, {result.Updated} ürün güncellendi, " +
                      $"{result.Errors.Count} satır hatalı.";
    });
}
