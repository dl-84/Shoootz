using System;
using Microsoft.Extensions.DependencyInjection;
using SettingsStore;
using Shoootz.Bridge.TCP.Models.Settings;
using Shoootz.Bridge.TCP.ViewModels.General;
using Shoootz.Bridge.TCP.ViewModels.Info;
using Shoootz.Bridge.TCP.ViewModels.Settings;
using Shoootz.Bridge.TCP.Views.Types;
using Shoootz.Common.ViewModels;
using Shoootz.Common.ViewModels.Base;
using Shoootz.Common.ViewModels.Info;

namespace Shoootz.Bridge.TCP.ViewModels;

internal partial class MainWindowViewModel : Common.ViewModels.Base.MainWindowViewModelBase<NavigationPageType, SettingsModel>
{
    private readonly IServiceProvider _serviceProvider;

    public MainWindowViewModel(IServiceProvider serviceProvider, ISettingsStore<SettingsModel> settingsStore)
        : base(settingsStore)
    {
        _serviceProvider = serviceProvider;

        CurrentPage = CreateView(NavigationPageType.General)!;
        CurrentNavigationPageType = NavigationPageType.General;
    }

    protected override ViewModelBase? CreateView(NavigationPageType pageType)
    {
        return pageType switch
        {
            NavigationPageType.About => _serviceProvider.GetRequiredService<AboutViewModel>(),
            NavigationPageType.App => _serviceProvider.GetRequiredService<AppSettingsViewModel>(),
            NavigationPageType.General => _serviceProvider.GetRequiredService<GeneralViewModel>(),
            NavigationPageType.Licenses => _serviceProvider.GetRequiredService<LicensesViewModel>(),
            _ => null,
        };
    }
}
