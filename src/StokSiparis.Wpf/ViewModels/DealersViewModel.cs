using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StokSiparis.Wpf.Services;

namespace StokSiparis.Wpf.ViewModels;

// Bayiler sekmesi: ürün ekranıyla aynı düzen (liste + form)
public partial class DealersViewModel : ViewModelBase
{
    private readonly ApiClient _api;
    private readonly IDialogService _dialogs;

    public DealersViewModel(ApiClient api, IDialogService dialogs)
    {
        _api = api;
        _dialogs = dialogs;
        ClearEditor();
    }

    public ObservableCollection<DealerDto> Dealers { get; } = [];

    [ObservableProperty] public partial string? SearchText { get; set; }
    [ObservableProperty] public partial bool IncludeInactive { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    public partial DealerDto? SelectedDealer { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EditorTitle))]
    public partial int? EditId { get; set; }

    [ObservableProperty] public partial string Name { get; set; }
    [ObservableProperty] public partial string City { get; set; }
    [ObservableProperty] public partial string? Phone { get; set; }
    [ObservableProperty] public partial string TaxNumber { get; set; }
    [ObservableProperty] public partial bool IsActive { get; set; }

    public string EditorTitle => EditId is null ? "Yeni Bayi" : $"Bayiyi Düzenle (#{EditId})";

    public override Task LoadAsync() => RunAsync(() => ReloadAsync(SelectedDealer?.Id));

    [RelayCommand]
    private Task Search() => RunAsync(() => ReloadAsync(null));

    private async Task ReloadAsync(int? selectId)
    {
        ProductsViewModel.Fill(Dealers, await _api.GetDealersAsync(SearchText, IncludeInactive));
        SelectedDealer = Dealers.FirstOrDefault(d => d.Id == selectId);
    }

    partial void OnSelectedDealerChanged(DealerDto? value)
    {
        if (value is null)
        {
            ClearEditor();
            return;
        }

        EditId = value.Id;
        Name = value.Name;
        City = value.City;
        Phone = value.Phone;
        TaxNumber = value.TaxNumber;
        IsActive = value.IsActive;
    }

    [RelayCommand]
    private void NewDealer()
    {
        SelectedDealer = null;
        ClearEditor();
    }

    [RelayCommand]
    private Task Save() => RunAsync(async () =>
    {
        var request = new DealerSaveRequest
        {
            Name = Name,
            City = City,
            Phone = Phone,
            TaxNumber = TaxNumber,
            IsActive = IsActive
        };

        var saved = EditId is null
            ? await _api.CreateDealerAsync(request)
            : await _api.UpdateDealerAsync(EditId.Value, request);

        IncludeInactive |= !saved.IsActive;
        await ReloadAsync(saved.Id);
    }, "Bayi kaydedildi.");

    private bool HasSelection() => SelectedDealer is not null;

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private Task Delete()
    {
        var dealer = SelectedDealer!;
        if (!_dialogs.Confirm($"'{dealer.Name}' silinsin mi?"))
            return Task.CompletedTask;

        return RunAsync(async () =>
        {
            await _api.DeleteDealerAsync(dealer.Id);
            await ReloadAsync(null);
        }, "Bayi silindi.");
    }

    private void ClearEditor()
    {
        EditId = null;
        Name = string.Empty;
        City = string.Empty;
        Phone = null;
        TaxNumber = string.Empty;
        IsActive = true;
    }
}
