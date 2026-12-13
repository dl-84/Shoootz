using System;
using Microsoft.Extensions.DependencyInjection;
using SettingsStore;
using Shoootz.Bridge.TCP.Models.Settings;
using Shoootz.Bridge.TCP.ViewModels.General;
using Shoootz.Bridge.TCP.ViewModels.Info;
using Shoootz.Bridge.TCP.ViewModels.Settings;
using Shoootz.Bridge.TCP.Views.Types;
using Shoootz.Common.ViewModels.Base;

namespace Shoootz.Bridge.TCP.ViewModels;

internal class MainWindowViewModel : MainWindowViewModelBase<NavigationPageType, SettingsModel>
{
    private readonly IServiceProvider _serviceProvider;

    public MainWindowViewModel(IServiceProvider serviceProvider, ISettingsStore<SettingsModel> settingsStore)
        : base(settingsStore)
    {
        _serviceProvider = serviceProvider;

        CurrentPage = CreateView(NavigationPageType.General)!;
        CurrentNavigationPageType = NavigationPageType.General;
    }

    protected sealed override ViewModelBase? CreateView(NavigationPageType pageType)
    {
        return pageType switch
        {
            NavigationPageType.About => ActivatorUtilities.CreateInstance<AboutViewModel>(_serviceProvider),
            NavigationPageType.App => ActivatorUtilities.CreateInstance<AppSettingsViewModel>(_serviceProvider),
            NavigationPageType.General => ActivatorUtilities.CreateInstance<GeneralViewModel>(_serviceProvider),
            _ => null,
        };
    }
}
