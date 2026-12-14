using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Result;
using Result.Types;
using SettingsStore;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.Common.ViewModels.Base;
using Shoootz.Models.Database;
using Shoootz.Models.Settings;
using Shoootz.Models.Settings.Incoming;
using Shoootz.Services.Receiver;
using Shoootz.Services.Store;
using Shoootz.Store;
using Shoootz.Store.Services;
using Shoootz.ViewModels.Data.Clubs;
using Shoootz.ViewModels.Data.Shooters;
using Shoootz.ViewModels.Data.Shots;
using Shoootz.ViewModels.Evaluation.ClubResult;
using Shoootz.ViewModels.Evaluation.ShooterResult;
using Shoootz.ViewModels.Info;
using Shoootz.ViewModels.Settings;
using Shoootz.Views.Types;

namespace Shoootz.ViewModels;

internal partial class MainWindowViewModel : MainWindowViewModelBase<NavigationPageType, SettingsModel>
{
    private readonly IConnectionTester _connectionTester;

    private readonly ILocalizationService _localizationService;

    private readonly IServiceProvider _serviceProvider;

    private readonly ISettingsStore<SettingsModel> _settingsStore;

    private readonly IStoreService _storeService;

    private readonly IReceiverService _tcpListenerService;

    private readonly IReceiverService _udpListenerService;

    private bool _isDisconnectedByConnectionCheck;

    public MainWindowViewModel(
        IConnectionTester connectionTester,
        ILocalizationService localizationService,
        IServiceProvider serviceProvider,
        ISettingsStore<SettingsModel> settingsStore,
        IStoreService storeService,
        [FromKeyedServices(ReceiverType.Tcp)] IReceiverService tcpListenerService,
        [FromKeyedServices(ReceiverType.Udp)] IReceiverService udpListenerService
    )
        : base(settingsStore)
    {
        _connectionTester = connectionTester;
        _localizationService = localizationService;
        _serviceProvider = serviceProvider;

        UpdateConnectionDetails(settingsStore.Current);

        _settingsStore = settingsStore;
        _settingsStore.Saved += settingsModel =>
        {
            UpdateConnectionDetails(settingsModel);
            _ = CheckDbConnectionAsync();
        };

        _tcpListenerService = tcpListenerService;
        _udpListenerService = udpListenerService;

        _tcpListenerService.IsListeningChanged += (_, isListening) => IsReceiverConnected = isListening;
        _udpListenerService.IsListeningChanged += (_, isListening) => IsReceiverConnected = isListening;

        _storeService = storeService;
        IsDbConnected = _storeService.IsConnected;
        _storeService.ConnectionChanged += (_, _) =>
        {
            _isDisconnectedByConnectionCheck = false;
            IsDbConnected = _storeService.IsConnected;
        };

        CurrentPage = CreateView(NavigationPageType.ShooterResult)!;
        CurrentNavigationPageType = NavigationPageType.ShooterResult;
    }

    public event Action<bool>? DbStatusDialogRequested;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReceiverTypeText))]
    public partial ReceiverType ConfiguredReceiverType { get; set; }

    public string DbBadgeText
    {
        get
        {
            string connectionType = _localizationService[nameof(Messages.Database)];

            string connectionState = _localizationService[
                IsDbConnected ? nameof(Messages.StatusConnected) : nameof(Messages.StatusDisconnected)
            ];
            return $"{connectionType} {connectionState}";
        }
    }

    [ObservableProperty]
    public partial string DbProviderText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DbBadgeText))]
    public partial bool IsDbConnected { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReceiverBadgeText))]
    public partial bool IsReceiverConnected { get; set; }

    public string ReceiverBadgeText
    {
        get
        {
            string connectionType = _localizationService[nameof(Messages.Receiver)];

            string connectionState = _localizationService[
                IsReceiverConnected ? nameof(Messages.StatusConnected) : nameof(Messages.StatusDisconnected)
            ];

            return $"{connectionType} {connectionState}";
        }
    }

    [ObservableProperty]
    public partial string ReceiverDetailText { get; set; } = string.Empty;

    public string ReceiverTypeText => ConfiguredReceiverType.ToString().ToUpperInvariant();

    public Task<string?> ApplyDbUpdateAsync() => _storeService.InitializeAndConnectAsync();

    public async Task CheckDbConnectionAsync()
    {
        Result<Unit, DbConnectionError> result = await _connectionTester.Run(
            _settingsStore.Current.DatabaseConnection.Provider,
            _settingsStore.Current.DatabaseConnection.ConnectionString
        );

        result.Match(
            _ =>
            {
                if (_isDisconnectedByConnectionCheck)
                {
                    _storeService.Connect();
                }
            },
            _ =>
            {
                if (_storeService.IsConnected)
                {
                    _storeService.Disconnect();
                    _isDisconnectedByConnectionCheck = true;
                }
            }
        );
    }

    public async Task CheckPendingMigrationsAsync()
    {
        DbStatusType statusType = await _storeService.GetDbStatusAsync();

        if (statusType is DbStatusType.NotInitialized or DbStatusType.UpdateAvailable)
        {
            _storeService.Disconnect();
            DbStatusDialogRequested?.Invoke(statusType == DbStatusType.UpdateAvailable);
        }
    }

    protected sealed override ViewModelBase? CreateView(NavigationPageType pageType)
    {
        return pageType switch
        {
            NavigationPageType.About => ActivatorUtilities.CreateInstance<AboutViewModel>(_serviceProvider),
            NavigationPageType.App => ActivatorUtilities.CreateInstance<AppSettingsViewModel>(_serviceProvider),
            NavigationPageType.ClubResult => ActivatorUtilities.CreateInstance<ClubResultViewModel>(_serviceProvider),
            NavigationPageType.Clubs => ActivatorUtilities.CreateInstance<ClubsViewModel>(_serviceProvider),
            NavigationPageType.Groups => ActivatorUtilities.CreateInstance<GroupsViewModel>(_serviceProvider),
            NavigationPageType.Monitoring => ActivatorUtilities.CreateInstance<MonitoringViewModel>(_serviceProvider),
            NavigationPageType.ShooterResult => ActivatorUtilities.CreateInstance<ShooterResultViewModel>(
                _serviceProvider
            ),
            NavigationPageType.Shooters => ActivatorUtilities.CreateInstance<ShootersViewModel>(_serviceProvider),
            NavigationPageType.Shots => ActivatorUtilities.CreateInstance<ShotsViewModel>(_serviceProvider),
            _ => null,
        };
    }

    private void UpdateConnectionDetails(SettingsModel settingsModel)
    {
        ConfiguredReceiverType = settingsModel.Receiver.Type;
        DbProviderText = settingsModel.DatabaseConnection.Provider.ToString();
        ReceiverDetailText =
            settingsModel.Receiver.Type == ReceiverType.Tcp
                ? $"{settingsModel.Receiver.Host}:{settingsModel.Receiver.Port}"
                : $"{_localizationService[nameof(Messages.Port)]} {settingsModel.Receiver.Port}";
    }
}
