using System.Globalization;
using System.Net.Http;
using System.Windows;
using System.Windows.Markup;
using StokSiparis.Wpf.Services;
using StokSiparis.Wpf.ViewModels;

namespace StokSiparis.Wpf;

public partial class App : Application
{
    // API adresi. Farklı bir adres için STOKSIPARIS_API_URL ortam değişkeni verilebilir.
    private const string DefaultApiUrl = "http://localhost:5080/";

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // WPF, sayı ve tarihleri Windows ayarından değil varsayılan olarak İNGİLİZCE biçimler (1,249.90).
        // Türkçe gösterim (1.249,90 ve 15.12.2026) için dili açıkça Türkçe yapıyoruz.
        var turkish = CultureInfo.GetCultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = turkish;
        CultureInfo.DefaultThreadCurrentUICulture = turkish;
        var language = XmlLanguage.GetLanguage(turkish.IetfLanguageTag);
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(language));
        // <Run> gibi metin parçaları FrameworkElement değil, FrameworkContentElement: onlara da ayrıca söylüyoruz
        FrameworkContentElement.LanguageProperty.OverrideMetadata(typeof(System.Windows.Documents.TextElement),
            new FrameworkPropertyMetadata(language));

        // Yakalanmamış bir hata olursa uygulama sessizce kapanmasın, kullanıcıya gösterilsin
        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(args.Exception.Message, "Beklenmeyen hata", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        // Uygulama boyunca TEK HttpClient
        var apiUrl = Environment.GetEnvironmentVariable("STOKSIPARIS_API_URL") ?? DefaultApiUrl;
        var http = new HttpClient { BaseAddress = new Uri(apiUrl), Timeout = TimeSpan.FromSeconds(30) };

        var viewModel = new MainViewModel(new ApiClient(http), new DialogService());
        var window = new MainWindow { DataContext = viewModel };
        window.Show();

        await viewModel.InitializeAsync();
    }
}
