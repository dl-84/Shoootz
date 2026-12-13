using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Result;
using Result.Types;
using SettingsStore;
using Shoootz.Common.Extensions;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Language;
using Shoootz.Common.Services.Localization;
using Shoootz.Common.ViewModels.Base;
using Shoootz.Common.ViewModels.Interface;
using Shoootz.Common.ViewModels.Settings;
using Shoootz.Models.Database;
using Shoootz.Models.Error;
using Shoootz.Models.Settings;
using Shoootz.Models.Settings.Database;
using Shoootz.Models.Settings.Incoming;
using Shoootz.Services.Data;
using Shoootz.Services.Receiver;
using Shoootz.Services.Store;
using Shoootz.Store;
using Shoootz.Store.Services;
using Shoootz.Store.Types;

namespace Shoootz.ViewModels.Settings;

internal partial class AppSettingsViewModel : ViewModelBase, IDisposable, IHasUnsavedChanges
{
    private readonly IConnectionTester _connectionTester;

    private readonly IDataProcessor _dataProcessor;

    private readonly ISettingsStore<SettingsModel> _settingsStore;

    private readonly IStoreService _storeService;

    private readonly IReceiverService _tcpReceiverService;

    private readonly IReceiverService _udpReceiverService;

    public AppSettingsViewModel(
        IConnectionTester connectionTester,
        IDataProcessor dataProcessor,
        ILanguageService languageService,
        ILocalizationService localizationService,
        ISettingsStore<SettingsModel> settingsStore,
        IStoreService storeService,
        [FromKeyedServices(ReceiverType.Tcp)] IReceiverService tcpReceiverService,
        [FromKeyedServices(ReceiverType.Udp)] IReceiverService udpReceiverService
    )
    {
        _connectionTester = connectionTester;
        _dataProcessor = dataProcessor;
        _settingsStore = settingsStore;
        _storeService = storeService;
        _tcpReceiverService = tcpReceiverService;
        _udpReceiverService = udpReceiverService;

        DangerZone = new DangerZoneCardViewModel<SettingsModel>(
            settingsStore,
            additionalDeleteFolderCleanup: async () =>
            {
                Result<Unit, StoreSaveErrorModel> result = await _storeService.DeleteDatabaseAsync();

                return result.Match(
                    _ => null!,
                    error =>
                        string.Join(
                            Environment.NewLine + Environment.NewLine,
                            LocalizationService.Instance[nameof(Messages.DeleteDatabaseFailedHint)],
                            error.Value.Message
                        )
                );
            }
        );

        Language = new LanguageCardViewModel<SettingsModel>(languageService, localizationService, settingsStore);

        AutoConnect = _settingsStore.Current.Receiver.AutoConnect;
        Host = _settingsStore.Current.Receiver.Host;
        IsUdpListening = udpReceiverService.IsListening || tcpReceiverService.IsListening;
        Port = _settingsStore.Current.Receiver.Port.ToString();
        SelectedProvider = _settingsStore.Current.DatabaseConnection.Provider;
        SelectedReceiverType = _settingsStore.Current.Receiver.Type;
        ConnectionString = _settingsStore.Current.DatabaseConnection.ConnectionString;

        _tcpReceiverService.IsListeningChanged += OnUdpListeningChanged;
        _udpReceiverService.IsListeningChanged += OnUdpListeningChanged;

        IsDbConnected = _storeService.IsConnected;
        _storeService.ConnectionChanged += OnStoreConnectionChanged;
    }

    public event Action<string>? DbConnectionFailed;

    public event Action? DbInitializeRequested;

    public event Action? DbStatusDialogRequested;

    public event Action? ReceiverConnectRequested;

    [ObservableProperty]
    public partial bool AutoConnect { get; set; }

    public string ConnectionErrorHint => !IsHostValid ? HostErrorHint : PortErrorHint;

    [ObservableProperty]
    public partial string ConnectionString { get; set; }

    public DangerZoneCardViewModel<SettingsModel> DangerZone { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDbNotInitialized))]
    [NotifyPropertyChangedFor(nameof(IsDbUnreachable))]
    [NotifyPropertyChangedFor(nameof(IsDbUpdateAvailable))]
    [NotifyPropertyChangedFor(nameof(IsDbUpToDate))]
    [NotifyPropertyChangedFor(nameof(IsInitializeDbEnabled))]
    public partial DbStatusType DbStatusType { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ConnectionErrorHint))]
    [NotifyPropertyChangedFor(nameof(HostErrorHint))]
    [NotifyPropertyChangedFor(nameof(IsHostValid))]
    public partial string Host { get; set; }

    public string HostErrorHint =>
        IsHostValid ? string.Empty : LocalizationService.Instance[nameof(Messages.HostInvalidHint)];

    public bool IsConnectReceiverEnabled => IsPortValid && !IsSaveEnabled;

    [ObservableProperty]
    public partial bool IsDbConnected { get; set; }

    public bool IsDbNotInitialized => DbStatusType == DbStatusType.NotInitialized;

    public bool IsDbUnreachable => DbStatusType == DbStatusType.Unreachable;

    public bool IsDbUpdateAvailable => DbStatusType == DbStatusType.UpdateAvailable;

    public bool IsDbUpToDate => DbStatusType == DbStatusType.UpToDate;

    public bool IsHostEditable => IsTcpSelected && !IsUdpListening;

    public bool IsHostValid => !IsTcpSelected || Host.IsValidIPv4();

    public bool IsInitializeDbEnabled => DbStatusType is DbStatusType.NotInitialized or DbStatusType.UpdateAvailable;

    public bool IsPortValid => Port.IsValidPort();

    public bool IsSaveEnabled =>
        IsPortValid
        && IsHostValid
        && (
            AutoConnect != _settingsStore.Current.Receiver.AutoConnect
            || ConnectionString != _settingsStore.Current.DatabaseConnection.ConnectionString
            || (SelectedReceiverType == ReceiverType.Tcp && Host != _settingsStore.Current.Receiver.Host)
            || Port != _settingsStore.Current.Receiver.Port.ToString()
            || SelectedProvider != _settingsStore.Current.DatabaseConnection.Provider
            || SelectedReceiverType != _settingsStore.Current.Receiver.Type
        );

    public bool IsTcpSelected => SelectedReceiverType == ReceiverType.Tcp;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsHostEditable))]
    [NotifyPropertyChangedFor(nameof(UdpStatusLabel))]
    public partial bool IsUdpListening { get; set; }

    public LanguageCardViewModel<SettingsModel> Language { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ConnectionErrorHint))]
    [NotifyPropertyChangedFor(nameof(IsConnectReceiverEnabled))]
    [NotifyPropertyChangedFor(nameof(IsPortValid))]
    [NotifyPropertyChangedFor(nameof(PortErrorHint))]
    public partial string Port { get; set; }

    public string PortErrorHint =>
        IsPortValid ? string.Empty : LocalizationService.Instance[nameof(Messages.PortRangeHint)];

    public IEnumerable<ProviderType> ProviderOptions { get; } = Enum.GetValues<ProviderType>();

    public IEnumerable<ReceiverType> ReceiverTypeOptions { get; } = Enum.GetValues<ReceiverType>();

    [ObservableProperty]
    public partial ProviderType SelectedProvider { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ConnectionErrorHint))]
    [NotifyPropertyChangedFor(nameof(HostErrorHint))]
    [NotifyPropertyChangedFor(nameof(IsHostEditable))]
    [NotifyPropertyChangedFor(nameof(IsHostValid))]
    [NotifyPropertyChangedFor(nameof(IsTcpSelected))]
    public partial ReceiverType SelectedReceiverType { get; set; }

    public string UdpStatusLabel =>
        LocalizationService.Instance[IsUdpListening ? nameof(Messages.Connected) : nameof(Messages.NotConnected)];

    private IReceiverService CurrentReceiver =>
        _settingsStore.Current.Receiver.Type == ReceiverType.Tcp ? _tcpReceiverService : _udpReceiverService;

    public async Task<string?> ConnectReceiverAsync()
    {
        _dataProcessor.Start();

        Result<Unit, ReceiverConnectionErrorModel> result = await CurrentReceiver.ConnectAsync();

        return result.Match<string?>(_ => null, error => error.Value.Message);
    }

    public void Dispose()
    {
        _tcpReceiverService.IsListeningChanged -= OnUdpListeningChanged;
        _udpReceiverService.IsListeningChanged -= OnUdpListeningChanged;
        _storeService.ConnectionChanged -= OnStoreConnectionChanged;
    }

    public async Task<string?> InitializeDatabaseAsync()
    {
        string? error = await _storeService.InitializeAndConnectAsync();

        // Don't delete, keeps the waiting dialog visible.
        await Task.Delay(2000);

        await RefreshDbStatusAsync();

        return error;
    }

    public async Task InitializePageAsync()
    {
        await RefreshDbStatusAsync();

        if (IsInitializeDbEnabled)
        {
            DbStatusDialogRequested?.Invoke();
        }
    }

    private static string GetErrorMessage(DbConnectionError error)
    {
        return error.Type switch
        {
            DbConnectionErrorType.ConnectionFailed => LocalizationService.Instance[nameof(Messages.ConnectionFailed)],
            DbConnectionErrorType.DatabaseFileNotFound => string.Format(
                LocalizationService.Instance[nameof(Messages.DatabaseFileNotFound)],
                error.Detail
            ),
            _ => error.Detail ?? string.Empty,
        };
    }

    [RelayCommand]
    private async Task ConnectDb()
    {
        ProviderType provider = SelectedProvider;
        string connectionString = ConnectionString;

        Result<Unit, DbConnectionError> result = await _connectionTester.Run(provider, connectionString);

        await result.Match(
            async _ =>
            {
                _settingsStore.Current.DatabaseConnection.ConnectionString = connectionString;
                _settingsStore.Current.DatabaseConnection.Provider = provider;
                _settingsStore.Save();
                NotifySaveStateChanged();

                await RefreshDbStatusAsync();

                if (DbStatusType is DbStatusType.UpToDate)
                {
                    _storeService.Connect();
                }
            },
            error =>
            {
                DbConnectionFailed?.Invoke(GetErrorMessage(error.Value));
                return Task.CompletedTask;
            }
        );
    }

    [RelayCommand]
    private void ConnectReceiver() => ReceiverConnectRequested?.Invoke();

    [RelayCommand]
    private void DisconnectDb() => _storeService.Disconnect();

    [RelayCommand]
    private void DisconnectReceiver() => CurrentReceiver.Disconnect();

    [RelayCommand(CanExecute = nameof(IsInitializeDbEnabled))]
    private void InitializeDb() => DbInitializeRequested?.Invoke();

    private void NotifySaveStateChanged()
    {
        SaveCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(IsSaveEnabled));
        OnPropertyChanged(nameof(IsConnectReceiverEnabled));
    }

    partial void OnAutoConnectChanged(bool value) => NotifySaveStateChanged();

    partial void OnConnectionStringChanged(string value) => NotifySaveStateChanged();

    partial void OnHostChanged(string value) => NotifySaveStateChanged();

    partial void OnPortChanged(string value) => NotifySaveStateChanged();

    partial void OnSelectedProviderChanged(ProviderType value)
    {
        ConnectionString = value switch
        {
#if DEBUG
            ProviderType.PostgreSql =>
                "Host=192.168.10.9;Port=5433;Database=Shoootz;Username=shoootz_user;Password=shoootz_passwort",
#else
            ProviderType.PostgreSql =>
                "Host=<Host IP-Address>;Port=5432;Database=Shoootz;Username=<Username>;Password=<Password>",
#endif
            _ => $"Data Source={DatabaseConnection.DefaultDbFile}",
        };

        NotifySaveStateChanged();
    }

    partial void OnSelectedReceiverTypeChanged(ReceiverType value)
    {
        Host = value == ReceiverType.Tcp ? _settingsStore.Current.Receiver.Host : string.Empty;

        NotifySaveStateChanged();
    }

    private void OnStoreConnectionChanged(object? sender, EventArgs e) => IsDbConnected = _storeService.IsConnected;

    private void OnUdpListeningChanged(object? sender, bool isListening) => IsUdpListening = isListening;

    private async Task RefreshDbStatusAsync()
    {
        DbStatusType = await _storeService.GetDbStatusAsync();
        InitializeDbCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(IsSaveEnabled))]
    private void Save()
    {
        if (
            SelectedReceiverType != _settingsStore.Current.Receiver.Type
            || int.Parse(Port) != _settingsStore.Current.Receiver.Port
            || (SelectedReceiverType == ReceiverType.Tcp && Host != _settingsStore.Current.Receiver.Host)
        )
        {
            CurrentReceiver.Disconnect();
        }

        _settingsStore.Current.DatabaseConnection.ConnectionString = ConnectionString;
        _settingsStore.Current.DatabaseConnection.Provider = SelectedProvider;
        _settingsStore.Current.Receiver.AutoConnect = AutoConnect;

        if (SelectedReceiverType == ReceiverType.Tcp)
        {
            _settingsStore.Current.Receiver.Host = Host;
        }

        _settingsStore.Current.Receiver.Port = int.Parse(Port);

        _settingsStore.Current.Receiver.Type = SelectedReceiverType;
        _settingsStore.Save();

        NotifySaveStateChanged();
    }
}
