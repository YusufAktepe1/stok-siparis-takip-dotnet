using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using StokSiparis.Wpf.Services;

namespace StokSiparis.Wpf.ViewModels;

// MVVM'de ViewModel: ekranın verisini ve komutlarını tutar, ekranın kendisini (XAML) bilmez.
// ObservableObject: bir özellik değişince ekrana "güncellen" haberi verir (INotifyPropertyChanged).
// [ObservableProperty]: bu bildirim kodunu bizim yerimize üretir.
public abstract partial class ViewModelBase : ObservableObject
{
    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    [ObservableProperty]
    public partial string? InfoMessage { get; set; }

    // Bütün API çağrıları buradan geçer: meşgul göstergesi, hata yakalama ve mesaj tek yerde.
    // Hata uygulamayı çökertmez, ekranın üstünde kırmızı bir mesaj olarak görünür.
    protected async Task RunAsync(Func<Task> action, string? successMessage = null)
    {
        IsBusy = true;
        ErrorMessage = null;
        InfoMessage = null;
        try
        {
            await action();
            if (successMessage is not null)
                InfoMessage = successMessage;
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (HttpRequestException)
        {
            ErrorMessage = "API'ye bağlanılamadı. StokSiparis.Api projesinin çalıştığından emin olun.";
        }
        catch (TaskCanceledException)
        {
            ErrorMessage = "API zamanında cevap vermedi. Lütfen tekrar deneyin.";
        }
        catch (IOException ex)
        {
            ErrorMessage = $"Dosya işlemi başarısız: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Sekme açıldığında verileri yükler
    public abstract Task LoadAsync();
}
