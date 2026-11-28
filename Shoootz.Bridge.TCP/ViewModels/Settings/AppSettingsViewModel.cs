using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SettingsStore;
using Shoootz.Bridge.TCP.Models.Settings;
using Shoootz.Bridge.TCP.Services.Bridge;
using Shoootz.Common.Extensions;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Language;
using Shoootz.Common.Services.Localization;
using Shoootz.Common.ViewModels.Base;
using Shoootz.Common.ViewModels.Interface;
using Shoootz.Common.ViewModels.Settings;

namespace Shoootz.Bridge.TCP.ViewModels.Settings;

internal partial class AppSettingsViewModel : ViewModelBase, IHasUnsavedChanges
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

        AutoConnect = _settingsStore.Current.AutoConnect;
        TcpPort = _settingsStore.Current.TcpPort.ToString();
        UdpPort = _settingsStore.Current.UdpPort.ToString();

        DangerZone = new DangerZoneCardViewModel<SettingsModel>(settingsStore);
        Language = new LanguageCardViewModel<SettingsModel>(languageService, localizationService, settingsStore);
    }

    [ObservableProperty]
    public partial bool AutoConnect { get; set; }

    public IBridgeService Bridge { get; }

    public DangerZoneCardViewModel<SettingsModel> DangerZone { get; }

    public bool IsSaveEnabled => CanSave();

    public bool IsTcpPortValid => TcpPort.IsValidPort();

    public bool IsUdpPortValid => UdpPort.IsValidPort();

    public LanguageCardViewModel<SettingsModel> Language { get; }

    public string PortErrorHint =>
        this switch
        {
            { IsUdpPortValid: false } => LocalizationService.Instance[nameof(Messages.UdpPortRangeHint)],
            { IsTcpPortValid: false } => LocalizationService.Instance[nameof(Messages.TcpPortRangeHint)],
            _ => string.Empty,
        };

    [ObservableProperty]
    public partial string TcpPort { get; set; }

    [ObservableProperty]
    public partial string UdpPort { get; set; }

    private bool CanSave() =>
        IsTcpPortValid
        && IsUdpPortValid
        && (
            int.Parse(TcpPort) != _settingsStore.Current.TcpPort
            || int.Parse(UdpPort) != _settingsStore.Current.UdpPort
            || AutoConnect != _settingsStore.Current.AutoConnect
        );

    private void NotifySaveStateChanged()
    {
        SaveCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(IsSaveEnabled));
        OnPropertyChanged(nameof(PortErrorHint));
    }

    partial void OnAutoConnectChanged(bool value) => NotifySaveStateChanged();

    partial void OnTcpPortChanged(string value) => NotifySaveStateChanged();

    partial void OnUdpPortChanged(string value) => NotifySaveStateChanged();

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save()
    {
        _settingsStore.Current.AutoConnect = AutoConnect;
        _settingsStore.Current.TcpPort = int.Parse(TcpPort);
        _settingsStore.Current.UdpPort = int.Parse(UdpPort);
        _settingsStore.Save();

        NotifySaveStateChanged();
    }
}
