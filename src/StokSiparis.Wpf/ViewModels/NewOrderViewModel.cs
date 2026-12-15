using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StokSiparis.Wpf.Services;

namespace StokSiparis.Wpf.ViewModels;

// Oluşturulmakta olan siparişin bir satırı
public partial class NewOrderLine : ObservableObject
{
    public NewOrderLine(ProductDto product, int quantity)
    {
        Product = product;
        Quantity = quantity;
    }

    public ProductDto Product { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LineTotal))]
    [NotifyPropertyChangedFor(nameof(IsOverStock))]
    public partial int Quantity { get; set; }

    public decimal LineTotal => Quantity * Product.SalePrice;

    // Uyarı: sipariş açılabilir ama bu stokla gönderilemez
    public bool IsOverStock => Quantity > Product.StockQuantity;
}

// Yeni Sipariş sekmesi
public partial class NewOrderViewModel : ViewModelBase
{
    private readonly ApiClient _api;

    public NewOrderViewModel(ApiClient api)
    {
        _api = api;
        Quantity = 1;
        Lines.CollectionChanged += OnLinesChanged;
    }

    // Sipariş kaydedilince ana ekrana haber verir (Siparişler sekmesine geçmek için)
    public event EventHandler<int>? OrderCreated;

    public ObservableCollection<DealerDto> Dealers { get; } = [];
    public ObservableCollection<ProductDto> Products { get; } = [];
    public ObservableCollection<NewOrderLine> Lines { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial DealerDto? SelectedDealer { get; set; }

    [ObservableProperty] public partial ProductDto? SelectedProduct { get; set; }
    [ObservableProperty] public partial int Quantity { get; set; }
    [ObservableProperty] public partial string? Note { get; set; }

    public decimal Total => Lines.Sum(l => l.LineTotal);
    public bool HasOverStockLine => Lines.Any(l => l.IsOverStock);

    public override Task LoadAsync() => RunAsync(async () =>
    {
        var dealerId = SelectedDealer?.Id;
        var productId = SelectedProduct?.Id;
        ProductsViewModel.Fill(Dealers, await _api.GetDealersAsync(null, includeInactive: false));
        ProductsViewModel.Fill(Products, await _api.GetProductsAsync(null, includeInactive: false));
        SelectedDealer = Dealers.FirstOrDefault(d => d.Id == dealerId);
        SelectedProduct = Products.FirstOrDefault(p => p.Id == productId);
    });

    [RelayCommand]
    private void AddLine()
    {
        ErrorMessage = null;
        if (SelectedProduct is null) { ErrorMessage = "Önce bir ürün seçin."; return; }
        if (Quantity < 1) { ErrorMessage = "Adet en az 1 olmalıdır."; return; }

        // Aynı ürün zaten varsa yeni satır açma, adedi artır
        var existing = Lines.FirstOrDefault(l => l.Product.Id == SelectedProduct.Id);
        if (existing is not null)
            existing.Quantity += Quantity;
        else
            Lines.Add(new NewOrderLine(SelectedProduct, Quantity));

        Quantity = 1;
    }

    [RelayCommand]
    private void RemoveLine(NewOrderLine line) => Lines.Remove(line);

    private bool CanSave() => SelectedDealer is not null && Lines.Count > 0;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private Task Save() => RunAsync(async () =>
    {
        var request = new CreateOrderRequest
        {
            DealerId = SelectedDealer!.Id,
            Note = Note,
            Items = Lines.Select(l => new CreateOrderItemRequest { ProductId = l.Product.Id, Quantity = l.Quantity }).ToList()
        };

        var created = await _api.CreateOrderAsync(request);
        Lines.Clear();
        Note = null;
        InfoMessage = $"Sipariş #{created.Id} oluşturuldu. Toplam: {created.TotalAmount:N2} TL";
        OrderCreated?.Invoke(this, created.Id);
    });

    [RelayCommand]
    private void Clear()
    {
        Lines.Clear();
        Note = null;
        ErrorMessage = null;
        InfoMessage = null;
    }

    // Satır eklenince/çıkınca veya bir satırın adedi değişince toplamı yeniden hesaplat
    private void OnLinesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (NewOrderLine line in e.NewItems ?? Array.Empty<NewOrderLine>())
            line.PropertyChanged += OnLineChanged;
        foreach (NewOrderLine line in e.OldItems ?? Array.Empty<NewOrderLine>())
            line.PropertyChanged -= OnLineChanged;
        RefreshTotals();
        SaveCommand.NotifyCanExecuteChanged();
    }

    private void OnLineChanged(object? sender, PropertyChangedEventArgs e) => RefreshTotals();

    private void RefreshTotals()
    {
        OnPropertyChanged(nameof(Total));
        OnPropertyChanged(nameof(HasOverStockLine));
    }
}
