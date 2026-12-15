using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StokSiparis.Wpf.Services;

namespace StokSiparis.Wpf.ViewModels;

public record StatusOption(OrderStatus? Value, string Name);

// Sipariş detayındaki bir satır: stok yetmiyorsa ekranda kırmızı gösterilir
public record OrderLineView(OrderItemDto Item, bool IsShort);

// Siparişler sekmesi: liste (sol) + seçili siparişin detayı ve durum düğmeleri (sağ)
public partial class OrdersViewModel : ViewModelBase
{
    private readonly ApiClient _api;
    private readonly IDialogService _dialogs;

    public OrdersViewModel(ApiClient api, IDialogService dialogs)
    {
        _api = api;
        _dialogs = dialogs;
        SelectedStatus = StatusOptions[0];
    }

    public IReadOnlyList<StatusOption> StatusOptions { get; } =
    [
        new(null, "Tümü"),
        new(OrderStatus.Pending, OrderStatus.Pending.ToTurkish()),
        new(OrderStatus.Preparing, OrderStatus.Preparing.ToTurkish()),
        new(OrderStatus.Shipped, OrderStatus.Shipped.ToTurkish()),
        new(OrderStatus.Cancelled, OrderStatus.Cancelled.ToTurkish())
    ];

    public ObservableCollection<OrderListItemDto> Orders { get; } = [];
    public ObservableCollection<OrderLineView> DetailLines { get; } = [];

    [ObservableProperty] public partial StatusOption SelectedStatus { get; set; }

    [ObservableProperty] public partial OrderListItemDto? SelectedOrder { get; set; }

    // Seçili siparişin tam detayı. Değişince bütün durum düğmelerinin aktifliği yeniden hesaplanır.
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SetPreparingCommand))]
    [NotifyCanExecuteChangedFor(nameof(SetPendingCommand))]
    [NotifyCanExecuteChangedFor(nameof(ShipCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    public partial OrderDto? Detail { get; set; }

    // Yeni sipariş oluşturulunca o siparişi seçili göstermek için
    public int? PendingSelectId { get; set; }

    public override Task LoadAsync() => RunAsync(() => ReloadAsync(PendingSelectId ?? SelectedOrder?.OrderId));

    // Filtre değişince listeyi yenile (kurucu metottaki ilk atamada değil, ilk yüklemeden sonra)
    private bool _loaded;
    partial void OnSelectedStatusChanged(StatusOption value)
    {
        if (_loaded)
            _ = RunAsync(() => ReloadAsync(null));
    }

    private async Task ReloadAsync(int? selectId)
    {
        _loaded = true;
        PendingSelectId = null;
        ProductsViewModel.Fill(Orders, await _api.GetOrdersAsync(SelectedStatus.Value));
        SelectedOrder = Orders.FirstOrDefault(o => o.OrderId == selectId) ?? Orders.FirstOrDefault();
    }

    partial void OnSelectedOrderChanged(OrderListItemDto? value)
    {
        if (value is null)
        {
            SetDetail(null);
            return;
        }
        _ = RunAsync(async () => SetDetail(await _api.GetOrderAsync(value.OrderId)));
    }

    private void SetDetail(OrderDto? order)
    {
        Detail = order;
        var open = order is { Status: OrderStatus.Pending or OrderStatus.Preparing };
        ProductsViewModel.Fill(DetailLines, order?.Items.Select(i => new OrderLineView(i, open && i.Quantity > i.StockQuantity)) ?? []);
    }

    // ---------- Durum düğmeleri (aktiflik kuralları API'deki kurallarla aynı) ----------
    private bool IsOpen() => Detail is { Status: OrderStatus.Pending or OrderStatus.Preparing };
    private bool IsPending() => Detail is { Status: OrderStatus.Pending };
    private bool IsPreparing() => Detail is { Status: OrderStatus.Preparing };
    private bool CanDelete() => Detail is not null && Detail.Status != OrderStatus.Shipped;

    [RelayCommand(CanExecute = nameof(IsPending))]
    private Task SetPreparing() => ChangeStatusAsync(OrderStatus.Preparing);

    [RelayCommand(CanExecute = nameof(IsPreparing))]
    private Task SetPending() => ChangeStatusAsync(OrderStatus.Pending);

    [RelayCommand(CanExecute = nameof(IsOpen))]
    private Task Ship()
    {
        if (!_dialogs.Confirm($"Sipariş #{Detail!.Id} gönderilsin mi? Ürünler stoktan düşülecek.", "Siparişi Gönder"))
            return Task.CompletedTask;
        return ChangeStatusAsync(OrderStatus.Shipped);
    }

    [RelayCommand(CanExecute = nameof(IsOpen))]
    private Task Cancel()
    {
        if (!_dialogs.Confirm($"Sipariş #{Detail!.Id} iptal edilsin mi? Bu işlem geri alınamaz.", "Siparişi İptal Et"))
            return Task.CompletedTask;
        return ChangeStatusAsync(OrderStatus.Cancelled);
    }

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private Task Delete()
    {
        var id = Detail!.Id;
        if (!_dialogs.Confirm($"Sipariş #{id} silinsin mi?"))
            return Task.CompletedTask;

        return RunAsync(async () =>
        {
            await _api.DeleteOrderAsync(id);
            await ReloadAsync(null);
        }, $"Sipariş #{id} silindi.");
    }

    private Task ChangeStatusAsync(OrderStatus status)
    {
        var id = Detail!.Id;
        return RunAsync(async () =>
        {
            var updated = await _api.ChangeOrderStatusAsync(id, status);
            await ReloadAsync(id);
            SetDetail(updated);
        }, status == OrderStatus.Shipped
            ? $"Sipariş #{id} gönderildi, ürünler stoktan düşüldü."
            : $"Sipariş #{id} durumu '{status.ToTurkish()}' yapıldı.");
    }
}
