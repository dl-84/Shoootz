using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Result;
using SettingsStore;
using SettingsStore.Types;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Dialog;
using Shoootz.Common.Services.Localization;
using Shoootz.Common.ViewModels;
using Shoootz.Common.ViewModels.Info;
using Shoootz.Models.Database;
using Shoootz.Models.Settings;
using Shoootz.Models.Settings.Incoming;
using Shoootz.Services.Receiver;
using Shoootz.Services.Store;
using Shoootz.Store;
using Shoootz.Store.Services;
using Shoootz.ViewModels.Competition;
using Shoootz.ViewModels.Info;
using Shoootz.ViewModels.Settings;
using Shoootz.Views.Types;

namespace Shoootz.ViewModels;

internal partial class MainWindowViewModel : ViewModelBase, IDialogHost, INavigationHost
{
    private readonly IConnectionTester _connectionTester;

    private readonly ILocalizationService _localizationService;

    private readonly IServiceProvider _serviceProvider;

    private readonly ISettingsStore<SettingsModel> _settingsStore;

    private readonly IStoreService _storeService;

    private readonly IReceiverService _tcpListenerService;

    private readonly IReceiverService _udpListenerService;

    public MainWindowViewModel(
        IConnectionTester connectionTester,
        ILocalizationService localizationService,
        IServiceProvider serviceProvider,
        ISettingsStore<SettingsModel> settingsStore,
        IStoreService storeService,
        [FromKeyedServices(ReceiverType.Tcp)] IReceiverService tcpListenerService,
        [FromKeyedServices(ReceiverType.Udp)] IReceiverService udpListenerService
    )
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

        _tcpListenerService.IsListeningChanged += (_, isListening) =>
            Dispatcher.UIThread.Post(() => IsReceiverConnected = isListening);
        _udpListenerService.IsListeningChanged += (_, isListening) =>
            Dispatcher.UIThread.Post(() => IsReceiverConnected = isListening);

        _storeService = storeService;
        IsDbConnected = _storeService.IsConnected;
        _storeService.ConnectionChanged += (_, _) => IsDbConnected = _storeService.IsConnected;

        CurrentPage = CreateView(NavigationPageType.Evaluate)!;
        CurrentNavigationPageType = NavigationPageType.Evaluate;
    }

    public event Action<bool>? DbStatusDialogRequested;

    Enum INavigationHost.CurrentNavigationPageType => CurrentNavigationPageType;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReceiverTypeText))]
    public partial ReceiverType ConfiguredReceiverType { get; set; }

    [ObservableProperty]
    public partial NavigationPageType CurrentNavigationPageType { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNavbarEnabled))]
    public partial ViewModelBase CurrentPage { get; set; }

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
    public partial bool IsDialogOpen { get; set; }

    public bool IsNavbarEnabled => CurrentPage is not Common.ViewModels.Error.SettingsErrorViewModel<SettingsModel>;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReceiverBadgeText))]
    public partial bool IsReceiverConnected { get; set; }

    public string ReceiverBadgeText
    {
        get
        {
            string connectionType = _localizationService[nameof(Messages.UdpBroadcast)];

            string connectionState = _localizationService[
                IsReceiverConnected ? nameof(Messages.StatusConnected) : nameof(Messages.StatusDisconnected)
            ];

            return $"{connectionType} {connectionState}";
        }
    }

    [ObservableProperty]
    public partial string ReceiverDetailText { get; set; } = string.Empty;

    public string ReceiverTypeText => ConfiguredReceiverType.ToString().ToUpperInvariant();

    public async Task<string?> ApplyDbUpdateAsync()
    {
        try
        {
            await _storeService.InitializeAsync();
            _storeService.Connect();

            return null;
        }
        catch (Exception exception)
        {
            return exception.Message;
        }
    }

    public async Task CheckDbConnectionAsync()
    {
        Result<bool, DbConnectionError> result = await _connectionTester.Run(
            _settingsStore.Current.DatabaseConnection.Provider,
            _settingsStore.Current.DatabaseConnection.ConnectionString
        );

        result.Match(_ => { }, _ => _storeService.Disconnect());
    }

    public async Task CheckPendingMigrationsAsync()
    {
        DbStatusType statusType = await _storeService.GetDbStatusAsync();

        if (statusType != DbStatusType.UpToDate)
        {
            DbStatusDialogRequested?.Invoke(statusType == DbStatusType.UpdateAvailable);
        }
    }

    public void NavigateTo(NavigationPageType pageType)
    {
        ViewModelBase? next = CreateView(pageType);

        if (next is null)
        {
            return;
        }

        ViewModelBase previous = CurrentPage;
        CurrentPage = next;
        CurrentNavigationPageType = pageType;

        if (!ReferenceEquals(previous, CurrentPage) && previous is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }

    void INavigationHost.NavigateTo(Enum pageType) => NavigateTo((NavigationPageType)pageType);

    public void RedirectToSettingsError(List<SettingsError> settingsErrors, string settings)
    {
        CurrentPage = new Common.ViewModels.Error.SettingsErrorViewModel<SettingsModel>(_settingsStore)
        {
            EditorContent = settings,
            ErrorMessages = settingsErrors.Select(settingsError => settingsError.Message).ToList(),
        };
    }

    private ViewModelBase? CreateView(NavigationPageType pageType)
    {
        return pageType switch
        {
            NavigationPageType.About => _serviceProvider.GetRequiredService<AboutViewModel>(),
            NavigationPageType.App => _serviceProvider.GetRequiredService<AppSettingsViewModel>(),
            NavigationPageType.Clubs => _serviceProvider.GetRequiredService<ClubsViewModel>(),
            NavigationPageType.Evaluate => _serviceProvider.GetRequiredService<EvaluationViewModel>(),
            NavigationPageType.Groups => _serviceProvider.GetRequiredService<GroupsViewModel>(),
            NavigationPageType.Licenses => _serviceProvider.GetRequiredService<LicensesViewModel>(),
            NavigationPageType.Logging => _serviceProvider.GetRequiredService<LoggingViewModel>(),
            NavigationPageType.Shooters => _serviceProvider.GetRequiredService<ShootersViewModel>(),
            NavigationPageType.Shots => _serviceProvider.GetRequiredService<ShotsViewModel>(),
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
