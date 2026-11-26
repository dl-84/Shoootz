using System;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SettingsStore;
using Shoootz.Bridge.TCP.Models.Settings;
using Shoootz.Bridge.TCP.Services.Bridge;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Language;
using Shoootz.Common.Services.Localization;
using Shoootz.Common.ViewModels;
using Shoootz.Common.ViewModels.Base;
using Shoootz.Common.ViewModels.Interface;
using Shoootz.Common.ViewModels.Settings;

namespace Shoootz.Bridge.TCP.ViewModels.Settings;

internal partial class AppSettingsViewModel : ViewModelBase, IDisposable, IHasUnsavedChanges
{
    private readonly ISettingsStore<SettingsModel> _settingsStore;

    public AppSettingsViewModel(
        IBridgeService bridgeService,
        ILanguageService languageService,
        ILocalizationService localizationService,
        ISettingsStore<SettingsModel> settingsStore
    )
    {
        _settingsStore = settingsStore;

        Bridge = bridgeService;
        Bridge.PropertyChanged += OnBridgePropertyChanged;

        AutoConnect = _settingsStore.Current.AutoConnect;

        DangerZone = new DangerZoneCardViewModel<SettingsModel>(settingsStore);
        Language = new LanguageCardViewModel<SettingsModel>(languageService, localizationService, settingsStore);
    }

    [ObservableProperty]
    public partial bool AutoConnect { get; set; }

    public IBridgeService Bridge { get; }

    public DangerZoneCardViewModel<SettingsModel> DangerZone { get; }

    public bool IsSaveEnabled => CanSave();

    public LanguageCardViewModel<SettingsModel> Language { get; }

    public string PortErrorHint =>
        Bridge switch
        {
            { IsUdpPortValid: false } => LocalizationService.Instance[nameof(Messages.UdpPortRangeHint)],
            { IsTcpPortValid: false } => LocalizationService.Instance[nameof(Messages.TcpPortRangeHint)],
            _ => string.Empty,
        };

    public void Dispose()
    {
        Bridge.PropertyChanged -= OnBridgePropertyChanged;
    }

    private bool CanSave() =>
        Bridge is { IsTcpPortValid: true, IsUdpPortValid: true }
        && (
            int.Parse(Bridge.TcpPort) != _settingsStore.Current.TcpPort
            || int.Parse(Bridge.UdpPort) != _settingsStore.Current.UdpPort
            || AutoConnect != _settingsStore.Current.AutoConnect
        );

    private void NotifySaveStateChanged()
    {
        SaveCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(IsSaveEnabled));
        OnPropertyChanged(nameof(PortErrorHint));
    }

    private void OnBridgePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(IBridgeService.TcpPort) or nameof(IBridgeService.UdpPort))
        {
            NotifySaveStateChanged();
        }
    }

    partial void OnAutoConnectChanged(bool value) => NotifySaveStateChanged();

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save()
    {
        _settingsStore.Current.AutoConnect = AutoConnect;
        _settingsStore.Current.TcpPort = int.Parse(Bridge.TcpPort);
        _settingsStore.Current.UdpPort = int.Parse(Bridge.UdpPort);
        _settingsStore.Save();

        NotifySaveStateChanged();
    }
}
