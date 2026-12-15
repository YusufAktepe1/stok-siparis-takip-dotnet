using System.Windows;
using Microsoft.Win32;

namespace StokSiparis.Wpf.Services;

// ViewModel'ler doğrudan MessageBox veya dosya penceresi açmaz; bu arayüzü kullanır.
// Böylece ViewModel'de WPF'e özgü kod kalmaz ve istenirse testte sahte bir sürüm verilebilir.
public interface IDialogService
{
    bool Confirm(string message, string title = "Onay");
    string? OpenFile(string filter);
    string? SaveFile(string defaultFileName, string filter);
}

public class DialogService : IDialogService
{
    public bool Confirm(string message, string title = "Onay") =>
        MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    public string? OpenFile(string filter)
    {
        var dialog = new OpenFileDialog { Filter = filter };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? SaveFile(string defaultFileName, string filter)
    {
        var dialog = new SaveFileDialog { FileName = defaultFileName, Filter = filter };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
