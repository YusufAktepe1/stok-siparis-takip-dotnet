using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StokSiparis.Wpf.Services;

namespace StokSiparis.Wpf.ViewModels;

// Ürünler sekmesi: liste + arama (sol), düzenleme formu + stok girişi + hareketler (sağ)
public partial class ProductsViewModel : ViewModelBase
{
    private readonly ApiClient _api;
    private readonly IDialogService _dialogs;

    public ProductsViewModel(ApiClient api, IDialogService dialogs)
    {
        _api = api;
        _dialogs = dialogs;
        ClearEditor();
    }

    // ObservableCollection: eleman eklenip çıkarılınca listeyi gösteren DataGrid kendiliğinden güncellenir
    public ObservableCollection<ProductDto> Products { get; } = [];
    public ObservableCollection<CategoryDto> Categories { get; } = [];
    public ObservableCollection<StockMovementDto> Movements { get; } = [];

    [ObservableProperty]
    public partial string? SearchText { get; set; }

    [ObservableProperty]
    public partial bool IncludeInactive { get; set; }

    // Listede seçili ürün. Değişince formu doldururuz (OnSelectedProductChanged).
    // NotifyCanExecuteChangedFor: seçim değişince "Sil" ve "Stok Ekle" düğmelerinin aktifliği yeniden hesaplanır.
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    [NotifyCanExecuteChangedFor(nameof(AddStockCommand))]
    public partial ProductDto? SelectedProduct { get; set; }

    // ---------- Düzenleme formu ----------
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EditorTitle))]
    public partial int? EditId { get; set; }

    [ObservableProperty] public partial string Code { get; set; }
    [ObservableProperty] public partial string Name { get; set; }
    [ObservableProperty] public partial int CategoryId { get; set; }
    [ObservableProperty] public partial string Brand { get; set; }
    [ObservableProperty] public partial decimal PurchasePrice { get; set; }
    [ObservableProperty] public partial decimal SalePrice { get; set; }
    [ObservableProperty] public partial int CriticalStockLevel { get; set; }
    [ObservableProperty] public partial bool IsActive { get; set; }
    private string? _rowVersion;

    [ObservableProperty] public partial int StockEntryQuantity { get; set; }
    [ObservableProperty] public partial string? StockEntryDescription { get; set; }

    public string EditorTitle => EditId is null ? "Yeni Ürün" : $"Ürünü Düzenle (#{EditId})";

    // ---------- Yükleme ----------
    public override Task LoadAsync() => RunAsync(async () =>
    {
        if (Categories.Count == 0)
        {
            Fill(Categories, await _api.GetCategoriesAsync());
            if (EditId is null)
                CategoryId = Categories.FirstOrDefault()?.Id ?? 0;   // yeni ürün formunda ilk kategori seçili gelsin
        }
        await ReloadProductsAsync(SelectedProduct?.Id);
    });

    [RelayCommand]
    private Task Search() => RunAsync(() => ReloadProductsAsync(null));

    private async Task ReloadProductsAsync(int? selectId)
    {
        Fill(Products, await _api.GetProductsAsync(SearchText, IncludeInactive));
        SelectedProduct = Products.FirstOrDefault(p => p.Id == selectId);
    }

    partial void OnSelectedProductChanged(ProductDto? value)
    {
        if (value is null)
        {
            ClearEditor();
            Movements.Clear();
            return;
        }

        EditId = value.Id;
        Code = value.Code;
        Name = value.Name;
        CategoryId = value.CategoryId;
        Brand = value.Brand;
        PurchasePrice = value.PurchasePrice;
        SalePrice = value.SalePrice;
        CriticalStockLevel = value.CriticalStockLevel;
        IsActive = value.IsActive;
        _rowVersion = value.RowVersion;

        _ = RunAsync(async () => Fill(Movements, await _api.GetMovementsAsync(value.Id)));
    }

    // ---------- Komutlar ----------
    [RelayCommand]
    private void NewProduct()
    {
        SelectedProduct = null;   // OnSelectedProductChanged formu temizler
        ClearEditor();
    }

    [RelayCommand]
    private Task Save() => RunAsync(async () =>
    {
        var request = new ProductSaveRequest
        {
            Code = Code,
            Name = Name,
            CategoryId = CategoryId,
            Brand = Brand,
            PurchasePrice = PurchasePrice,
            SalePrice = SalePrice,
            CriticalStockLevel = CriticalStockLevel,
            IsActive = IsActive,
            RowVersion = _rowVersion
        };

        var saved = EditId is null
            ? await _api.CreateProductAsync(request)
            : await _api.UpdateProductAsync(EditId.Value, request);

        IncludeInactive |= !saved.IsActive;   // pasif yapılan ürün listeden kaybolmasın
        await ReloadProductsAsync(saved.Id);
    }, "Ürün kaydedildi.");

    private bool HasSelection() => SelectedProduct is not null;

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private Task Delete()
    {
        var product = SelectedProduct!;
        if (!_dialogs.Confirm($"'{product.Code} - {product.Name}' silinsin mi?"))
            return Task.CompletedTask;

        return RunAsync(async () =>
        {
            await _api.DeleteProductAsync(product.Id);
            await ReloadProductsAsync(null);
        }, "Ürün silindi.");
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private Task AddStock() => RunAsync(async () =>
    {
        var updated = await _api.AddStockAsync(SelectedProduct!.Id,
            new StockEntryRequest { Quantity = StockEntryQuantity, Description = StockEntryDescription });
        StockEntryDescription = null;
        await ReloadProductsAsync(updated.Id);
    }, "Stok girişi yapıldı.");

    private void ClearEditor()
    {
        EditId = null;
        Code = string.Empty;
        Name = string.Empty;
        CategoryId = Categories.FirstOrDefault()?.Id ?? 0;
        Brand = string.Empty;
        PurchasePrice = 0;
        SalePrice = 0;
        CriticalStockLevel = 5;
        IsActive = true;
        _rowVersion = null;
        StockEntryQuantity = 10;
    }

    internal static void Fill<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var item in items)
            target.Add(item);
    }
}
