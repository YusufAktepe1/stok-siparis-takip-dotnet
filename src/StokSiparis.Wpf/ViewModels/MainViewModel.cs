using CommunityToolkit.Mvvm.ComponentModel;
using StokSiparis.Wpf.Services;

namespace StokSiparis.Wpf.ViewModels;

// Ana pencerenin ViewModel'i: her sekmenin ViewModel'ini tutar.
public partial class MainViewModel : ObservableObject
{
    // Sekme sırası MainWindow.xaml'daki TabItem sırasıyla aynı
    private const int OrdersTabIndex = 3;
    private readonly ViewModelBase[] _tabs;

    public MainViewModel(ApiClient api, IDialogService dialogs)
    {
        ApiAddress = api.BaseAddress;
        Products = new ProductsViewModel(api, dialogs);
        Dealers = new DealersViewModel(api, dialogs);
        NewOrder = new NewOrderViewModel(api);
        Orders = new OrdersViewModel(api, dialogs);
        Reports = new ReportsViewModel(api, dialogs);
        Import = new ImportViewModel(api, dialogs);
        _tabs = [Products, Dealers, NewOrder, Orders, Reports, Import];

        // Yeni sipariş kaydedilince Siparişler sekmesine geç ve o siparişi seç
        NewOrder.OrderCreated += (_, orderId) =>
        {
            Orders.PendingSelectId = orderId;
            SelectedTabIndex = OrdersTabIndex;
        };
    }

    public string ApiAddress { get; }

    public ProductsViewModel Products { get; }
    public DealersViewModel Dealers { get; }
    public NewOrderViewModel NewOrder { get; }
    public OrdersViewModel Orders { get; }
    public ReportsViewModel Reports { get; }
    public ImportViewModel Import { get; }

    [ObservableProperty]
    public partial int SelectedTabIndex { get; set; }

    // Sekme değişince o sekmenin verisini tazele (başka sekmedeki değişiklikler görünsün)
    partial void OnSelectedTabIndexChanged(int value) => _ = _tabs[value].LoadAsync();

    public Task InitializeAsync() => _tabs[SelectedTabIndex].LoadAsync();
}
